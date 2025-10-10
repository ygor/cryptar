namespace Cryptar.Backend.Exchanges;

using System.Collections.Concurrent;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

public class CoinbaseWebSocketClient : IExchangeWebSocketClient, IDisposable
{
    private readonly ILogger<CoinbaseWebSocketClient> _logger;
    private readonly ConcurrentDictionary<string, bool> _subscriptions = new();
    private readonly AsyncRetryPolicy _reconnectionPolicy;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _receiveCts;
    private bool _isConnected;
    private int _reconnectAttempts = 0;

    public string Exchange => "Coinbase";
    public bool IsConnected => _isConnected;
    public string WebSocketUrl { get; }

    public event Action<PriceUpdateDto>? OnPriceUpdate;
    public event Action<ExchangeConnectionStatusDto>? OnConnectionStatusChanged;
    public event Action? OnReconnecting;

    public CoinbaseWebSocketClient(ILogger<CoinbaseWebSocketClient> logger, string? webSocketUrl = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        WebSocketUrl = webSocketUrl ?? "wss://ws-feed.exchange.coinbase.com";

        // Configure Polly reconnection policy: 3 immediate + exponential backoff
        _reconnectionPolicy = Policy
            .Handle<WebSocketException>()
            .Or<OperationCanceledException>()
            .WaitAndRetryAsync(
                retryCount: int.MaxValue, // Retry indefinitely
                sleepDurationProvider: attempt =>
                {
                    // First 3 attempts: immediate (0ms)
                    if (attempt <= 3)
                        return TimeSpan.Zero;
                    
                    // Then exponential backoff: 1s, 2s, 4s, 8s, 16s, max 32s
                    var backoffSeconds = Math.Min(Math.Pow(2, attempt - 4), 32);
                    return TimeSpan.FromSeconds(backoffSeconds);
                },
                onRetry: (exception, timeSpan, attemptNumber, context) =>
                {
                    _reconnectAttempts = attemptNumber;
                    _logger.LogWarning("Reconnection attempt {Attempt} after {Delay}ms: {Error}",
                        attemptNumber, timeSpan.TotalMilliseconds, exception.Message);
                    OnReconnecting?.Invoke();
                });
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await _reconnectionPolicy.ExecuteAsync(async () =>
        {
            _logger.LogInformation("🟢 Coinbase: Starting connection to {Url}...", WebSocketUrl);

            _webSocket = new ClientWebSocket();
            await _webSocket.ConnectAsync(new Uri(WebSocketUrl), cancellationToken);
            _logger.LogInformation("🟢 Coinbase: WebSocket connection established");

            _isConnected = true;
            _reconnectAttempts = 0;

            var status = ExchangeConnectionStatusDto.CreateConnected(Exchange);
            OnConnectionStatusChanged?.Invoke(status);

            _logger.LogInformation("🟢 Coinbase: Connection complete, marked as connected");

            // Start receiving messages
            _receiveCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _ = ReceiveMessagesAsync(_receiveCts.Token);
            _logger.LogInformation("🟢 Coinbase: Message receiving task started");
        });
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Disconnecting from Coinbase WebSocket...");

        _receiveCts?.Cancel();
        
        if (_webSocket?.State == WebSocketState.Open)
        {
            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", cancellationToken);
        }

        _isConnected = false;
        _subscriptions.Clear();

        var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, "User disconnected");
        OnConnectionStatusChanged?.Invoke(status);

        _logger.LogInformation("Disconnected from Coinbase WebSocket");
    }

    public async Task SubscribeAsync(string tradingPair, CancellationToken cancellationToken)
    {
        _logger.LogInformation("🟢 Coinbase: SubscribeAsync called for {TradingPair}", tradingPair);
        
        if (!_isConnected || _webSocket == null)
        {
            _logger.LogError("🟢 Coinbase: Cannot subscribe - not connected");
            throw new InvalidOperationException("Cannot subscribe when not connected");
        }

        _logger.LogInformation("🟢 Coinbase: Connection check passed, preparing subscription");

        // Coinbase subscription message format
        var subscribeMessage = new
        {
            type = "subscribe",
            product_ids = new[] { tradingPair.Replace("/", "-") }, // BTC/EUR -> BTC-EUR
            channels = new[] { "ticker" }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        _logger.LogInformation("🟢 Coinbase: Sending subscription message: {Message}", json);
        var bytes = Encoding.UTF8.GetBytes(json);
        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        _logger.LogInformation("🟢 Coinbase: Subscription message sent successfully");

        _subscriptions[tradingPair] = true;
        _logger.LogInformation("🟢 Coinbase: Subscribed to {TradingPair}", tradingPair);
    }

    public bool IsSubscribed(string tradingPair)
    {
        return _subscriptions.ContainsKey(tradingPair);
    }

    public PriceUpdateDto? ParseMessage(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;

            // Coinbase format: {"type":"ticker","product_id":"BTC-EUR","best_bid":"...","best_ask":"...","time":"..."}
            if (root.TryGetProperty("type", out var type) && 
                type.GetString() == "ticker" &&
                root.TryGetProperty("product_id", out var productId))
            {
                var productIdStr = productId.GetString();
                
                // Contract validation: Product ID must not be empty
                if (string.IsNullOrWhiteSpace(productIdStr))
                {
                    _logger.LogWarning("Coinbase message rejected: product_id must not be empty");
                    return null;
                }

                var tradingPair = productIdStr!.Replace("-", "/"); // BTC-EUR -> BTC/EUR
                var bidStr = root.GetProperty("best_bid").GetString();
                var askStr = root.GetProperty("best_ask").GetString();

                // Parse exchange timestamp (Coinbase provides "time" field)
                DateTimeOffset timestamp = DateTimeOffset.UtcNow; // Default to now if parsing fails
                if (root.TryGetProperty("time", out var timeElement))
                {
                    var timeStr = timeElement.GetString();
                    if (!string.IsNullOrEmpty(timeStr) && DateTimeOffset.TryParse(timeStr, out var parsedTime))
                    {
                        timestamp = parsedTime;
                    }
                }

                if (decimal.TryParse(bidStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var bid) && 
                    decimal.TryParse(askStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var ask))
                {
                    // Contract validation: Prices must be positive
                    if (bid <= 0)
                    {
                        _logger.LogWarning("Coinbase message rejected: bid price must be positive (got {Bid})", bid);
                        return null;
                    }
                    if (ask <= 0)
                    {
                        _logger.LogWarning("Coinbase message rejected: ask price must be positive (got {Ask})", ask);
                        return null;
                    }

                    // Contract validation: Market invariant (ask >= bid)
                    if (ask < bid)
                    {
                        _logger.LogWarning("Coinbase message rejected: ask ({Ask}) must be >= bid ({Bid})", ask, bid);
                        return null;
                    }

                    return new PriceUpdateDto
                    {
                        Exchange = Exchange,
                        TradingPair = tradingPair,
                        BidPrice = bid,
                        AskPrice = ask,
                        Timestamp = timestamp // Use exchange timestamp
                    };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to parse Coinbase message: {Error}", ex.Message);
            return null;
        }
    }

    public TimeSpan GetMaxReconnectBackoff()
    {
        return TimeSpan.FromSeconds(32);
    }

    public async Task SimulateDisconnect()
    {
        _logger.LogWarning("Simulating disconnect...");
        await DisconnectAsync(CancellationToken.None);
        OnReconnecting?.Invoke();
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[1024 * 4];

        try
        {
            while (_webSocket != null && _webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogWarning("WebSocket closed by server");
                    break;
                }

                var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                var priceUpdate = ParseMessage(message);

                if (priceUpdate != null)
                {
                    OnPriceUpdate?.Invoke(priceUpdate);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Message receiving cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error receiving messages from Coinbase");
            _isConnected = false;
            var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, ex.Message);
            OnConnectionStatusChanged?.Invoke(status);

            // Trigger reconnection
            OnReconnecting?.Invoke();
        }
    }

    public void Dispose()
    {
        _receiveCts?.Cancel();
        _receiveCts?.Dispose();
        _webSocket?.Dispose();
    }
}


