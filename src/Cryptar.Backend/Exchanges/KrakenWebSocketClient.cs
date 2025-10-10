namespace Cryptar.Backend.Exchanges;

using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

public class KrakenWebSocketClient : IExchangeWebSocketClient, IDisposable
{
    private readonly ILogger<KrakenWebSocketClient> _logger;
    private readonly ConcurrentDictionary<string, bool> _subscriptions = new();
    private readonly AsyncRetryPolicy _reconnectionPolicy;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _receiveCts;
    private bool _isConnected;
    private int _reconnectAttempts = 0;

    public string Exchange => "Kraken";
    public bool IsConnected => _isConnected;
    public string WebSocketUrl { get; }

    public event Action<PriceUpdateDto>? OnPriceUpdate;
    public event Action<ExchangeConnectionStatusDto>? OnConnectionStatusChanged;
    public event Action? OnReconnecting;

    public KrakenWebSocketClient(ILogger<KrakenWebSocketClient> logger, string? webSocketUrl = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        WebSocketUrl = webSocketUrl ?? "wss://ws.kraken.com/v2";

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
            _logger.LogInformation("🔵 Kraken: Starting connection to {Url}...", WebSocketUrl);

            _webSocket = new ClientWebSocket();
            
            try
            {
                await _webSocket.ConnectAsync(new Uri(WebSocketUrl), cancellationToken);
                _logger.LogInformation("🔵 Kraken: WebSocket connection established (State: {State})", _webSocket.State);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🔵 Kraken: Failed to connect to WebSocket");
                throw;
            }

            _isConnected = true;
            _reconnectAttempts = 0;

            var status = ExchangeConnectionStatusDto.CreateConnected(Exchange);
            OnConnectionStatusChanged?.Invoke(status);

            _logger.LogInformation("🔵 Kraken: Connection complete, marked as connected");

            // Start receiving messages
            _receiveCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _ = ReceiveMessagesAsync(_receiveCts.Token);
            _logger.LogInformation("🔵 Kraken: Message receiving task started");
        });
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Disconnecting from Kraken WebSocket...");

        _receiveCts?.Cancel();
        
        if (_webSocket?.State == WebSocketState.Open)
        {
            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", cancellationToken);
        }

        _isConnected = false;
        _subscriptions.Clear();

        var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, "User disconnected");
        OnConnectionStatusChanged?.Invoke(status);

        _logger.LogInformation("Disconnected from Kraken WebSocket");
    }

    public async Task SubscribeAsync(string tradingPair, CancellationToken cancellationToken)
    {
        _logger.LogInformation("🔵 Kraken: SubscribeAsync called for {TradingPair}", tradingPair);
        
        if (!_isConnected || _webSocket == null)
        {
            _logger.LogError("🔵 Kraken: Cannot subscribe - not connected (IsConnected: {IsConnected}, WebSocket: {WebSocketNull})", 
                _isConnected, _webSocket == null ? "null" : "not null");
            throw new InvalidOperationException("Cannot subscribe when not connected");
        }

        _logger.LogInformation("🔵 Kraken: Connection check passed, preparing subscription");

        // Kraken v2 uses BTC (not XBT) with slash separator
        // Note: Kraken v1 used XBT (ISO 4217), but v2 appears to use BTC
        var krakenSymbol = tradingPair; // Keep as-is: BTC/EUR

        // Kraken v2 subscription message format
        var subscribeMessage = new
        {
            method = "subscribe",
            @params = new
            {
                channel = "ticker",
                symbol = new[] { krakenSymbol }
            }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        _logger.LogInformation("🔵 Kraken: Sending subscription message: {Message}", json);
        
        try
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
            _logger.LogInformation("🔵 Kraken: Subscription message sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🔵 Kraken: Failed to send subscription message");
            throw;
        }

        _subscriptions[tradingPair] = true;
        _logger.LogInformation("🔵 Kraken: Successfully subscribed to {TradingPair} (sent as {KrakenSymbol})", tradingPair, krakenSymbol);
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

            // Kraken v2 format: {"channel":"ticker","type":"snapshot"|"update","data":[...]}
            if (root.TryGetProperty("channel", out var channel) && 
                channel.GetString() == "ticker" &&
                root.TryGetProperty("type", out var type) &&
                (type.GetString() == "update" || type.GetString() == "snapshot") &&
                root.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in data.EnumerateArray())
                {
                    var symbol = item.GetProperty("symbol").GetString();
                    var bid = item.GetProperty("bid").GetDecimal();
                    var ask = item.GetProperty("ask").GetDecimal();

                    // Contract validation: Prices must be positive
                    if (bid <= 0)
                    {
                        _logger.LogWarning("Kraken message rejected: bid price must be positive (got {Bid})", bid);
                        return null;
                    }
                    if (ask <= 0)
                    {
                        _logger.LogWarning("Kraken message rejected: ask price must be positive (got {Ask})", ask);
                        return null;
                    }

                    // Contract validation: Market invariant (ask >= bid)
                    if (ask < bid)
                    {
                        _logger.LogWarning("Kraken message rejected: ask ({Ask}) must be >= bid ({Bid})", ask, bid);
                        return null;
                    }

                    // Kraken v2 uses BTC (not XBT), so no conversion needed
                    var tradingPair = symbol!;

                    return new PriceUpdateDto
                    {
                        Exchange = Exchange,
                        TradingPair = tradingPair,
                        BidPrice = bid,
                        AskPrice = ask,
                        Timestamp = DateTimeOffset.UtcNow
                    };
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to parse Kraken message: {Error}", ex.Message);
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
                
                // Log all messages from Kraken for debugging
                if (message.Contains("ticker"))
                {
                    _logger.LogInformation("🔵 Kraken ticker message: {Message}", message);
                }
                else if (message.Contains("subscribe"))
                {
                    _logger.LogInformation("🔵 Kraken subscription response: {Message}", message);
                }
                else if (message.Contains("heartbeat"))
                {
                    _logger.LogDebug("💓 Kraken heartbeat");
                }
                else
                {
                    _logger.LogInformation("🔵 Kraken other message: {Message}", message);
                }
                
                var priceUpdate = ParseMessage(message);

                if (priceUpdate != null)
                {
                    _logger.LogInformation("✅ Kraken price parsed successfully, invoking OnPriceUpdate event");
                    OnPriceUpdate?.Invoke(priceUpdate);
                }
                else if (!message.Contains("heartbeat") && !message.Contains("status") && !message.Contains("subscribe"))
                {
                    _logger.LogWarning("⚠️ Kraken message could not be parsed: {Message}", message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Message receiving cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error receiving messages from Kraken");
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


