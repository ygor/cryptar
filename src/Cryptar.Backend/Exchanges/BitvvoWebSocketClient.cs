namespace Cryptar.Backend.Exchanges;

using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

public class BitvvoWebSocketClient : IExchangeWebSocketClient, IDisposable
{
    private readonly ILogger<BitvvoWebSocketClient> _logger;
    private readonly ConcurrentDictionary<string, bool> _subscriptions = new();
    private readonly AsyncRetryPolicy _reconnectionPolicy;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _receiveCts;
    private bool _isConnected;
    private int _reconnectAttempts = 0;

    public string Exchange => "Bitvavo";
    public bool IsConnected => _isConnected;
    public string WebSocketUrl { get; }

    public event Action<PriceUpdateDto>? OnPriceUpdate;
    public event Action<ExchangeConnectionStatusDto>? OnConnectionStatusChanged;
    public event Action? OnReconnecting;

    public BitvvoWebSocketClient(ILogger<BitvvoWebSocketClient> logger, string? webSocketUrl = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        WebSocketUrl = webSocketUrl ?? "wss://ws.bitvavo.com/v2/";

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
            _logger.LogInformation("🟠 Bitvavo: Starting connection to {Url}...", WebSocketUrl);

            _webSocket = new ClientWebSocket();
            
            try
            {
                await _webSocket.ConnectAsync(new Uri(WebSocketUrl), cancellationToken);
                _logger.LogInformation("🟠 Bitvavo: WebSocket connection established (State: {State})", _webSocket.State);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "🟠 Bitvavo: Failed to connect to WebSocket");
                throw;
            }

            _isConnected = true;
            _reconnectAttempts = 0;

            var status = ExchangeConnectionStatusDto.CreateConnected(Exchange);
            OnConnectionStatusChanged?.Invoke(status);

            _logger.LogInformation("🟠 Bitvavo: Connection complete, marked as connected");

            // Start receiving messages
            _receiveCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _ = ReceiveMessagesAsync(_receiveCts.Token);
            _logger.LogInformation("🟠 Bitvavo: Message receiving task started");
        });
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Disconnecting from Bitvavo WebSocket...");

        _receiveCts?.Cancel();
        
        if (_webSocket?.State == WebSocketState.Open)
        {
            try
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error during Bitvavo WebSocket close");
            }
        }

        _isConnected = false;
        var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, "Client disconnect");
        OnConnectionStatusChanged?.Invoke(status);
    }

    public async Task SubscribeAsync(string tradingPair, CancellationToken cancellationToken)
    {
        _logger.LogInformation("🟠 Bitvavo: SubscribeAsync called for {TradingPair}", tradingPair);

        // Delegate to internal subscription method
        await SubscribeToTickerAsync(tradingPair, cancellationToken);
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

            if (!root.TryGetProperty("event", out var eventElement) || eventElement.GetString() != "ticker")
                return null;

            if (TryParseTickerMessage(root, out var priceUpdate))
                return priceUpdate;

            return null;
        }
        catch
        {
            return null;
        }
    }

    public TimeSpan GetMaxReconnectBackoff()
    {
        return TimeSpan.FromSeconds(32);
    }

    private async Task SubscribeToTickerAsync(string tradingPair, CancellationToken cancellationToken)
    {
        if (_webSocket?.State != WebSocketState.Open)
        {
            _logger.LogWarning("Cannot subscribe to {Pair} - WebSocket is not open", tradingPair);
            return;
        }

        // Bitvavo uses hyphen-separated format: BTC/EUR → BTC-EUR
        var bitvavoMarket = tradingPair.Replace("/", "-");

        // Bitvavo subscription message format
        var subscribeMessage = new
        {
            action = "subscribe",
            channels = new[]
            {
                new
                {
                    name = "ticker",
                    markets = new[] { bitvavoMarket }
                }
            }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        var bytes = Encoding.UTF8.GetBytes(json);

        _logger.LogInformation("🟠 Bitvavo: Subscribing to {Market} (normalized: {Pair})...", bitvavoMarket, tradingPair);
        _logger.LogDebug("🟠 Bitvavo subscription message: {Message}", json);

        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
        _subscriptions.TryAdd(tradingPair, true);

        _logger.LogInformation("🟠 Bitvavo: Subscription request sent for {Market}", bitvavoMarket);
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];

        try
        {
            while (_webSocket?.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogWarning("🟠 Bitvavo: Received close message from server");
                    _isConnected = false;
                    var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, "Server closed connection");
                    OnConnectionStatusChanged?.Invoke(status);
                    break;
                }

                var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                ProcessMessage(message);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("🟠 Bitvavo: Message receiving cancelled");
        }
        catch (WebSocketException ex)
        {
            _logger.LogError(ex, "🟠 Bitvavo: WebSocket error during message receive");
            _isConnected = false;
            var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, ex.Message);
            OnConnectionStatusChanged?.Invoke(status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🟠 Bitvavo: Unexpected error during message receive");
        }
    }

    private void ProcessMessage(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;

            // Check if this is a ticker message
            if (!root.TryGetProperty("event", out var eventElement))
            {
                _logger.LogDebug("🟠 Bitvavo: Received non-ticker message: {Message}", message);
                return;
            }

            var eventType = eventElement.GetString();

            if (eventType == "subscribed")
            {
                // Subscription confirmation
                _logger.LogInformation("🟠 Bitvavo subscription confirmed: {Message}", message);
                return;
            }

            if (eventType != "ticker")
            {
                _logger.LogDebug("🟠 Bitvavo: Ignoring event type '{EventType}'", eventType);
                return;
            }

            // Parse ticker message
            _logger.LogTrace("🟠 Bitvavo ticker message: {Message}", message);

            if (!TryParseTickerMessage(root, out var priceUpdate))
            {
                _logger.LogWarning("⚠️ Bitvavo message could not be parsed: {Message}", message);
                return;
            }

            // Validate timestamp staleness (backend-side check)
            if (priceUpdate.IsStale(DateTimeOffset.UtcNow))
            {
                _logger.LogWarning("⚠️ Bitvavo price update is stale: {Exchange} {Pair} {Age}s old",
                    priceUpdate.Exchange, priceUpdate.TradingPair,
                    (DateTimeOffset.UtcNow - priceUpdate.Timestamp).TotalSeconds);
                return;
            }

            // Emit price update event
            OnPriceUpdate?.Invoke(priceUpdate);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "⚠️ Failed to parse Bitvavo JSON message: {Message}", message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🟠 Error processing Bitvavo message: {Message}", message);
        }
    }

    private bool TryParseTickerMessage(JsonElement root, out PriceUpdateDto priceUpdate)
    {
        priceUpdate = new PriceUpdateDto();

        try
        {
            // Required fields per Bitvavo contract
            if (!root.TryGetProperty("market", out var marketElement))
                return false;

            if (!root.TryGetProperty("bestBid", out var bidElement))
                return false;

            if (!root.TryGetProperty("bestAsk", out var askElement))
                return false;

            if (!root.TryGetProperty("timestamp", out var timestampElement))
                return false;

            // Parse values
            var market = marketElement.GetString();
            if (string.IsNullOrEmpty(market))
                return false;

            // Convert Bitvavo format (BTC-EUR) to normalized format (BTC/EUR)
            var normalizedPair = market.Replace("-", "/");

            // Parse bid/ask (Bitvavo uses string format)
            decimal bid = ParseDecimal(bidElement);
            decimal ask = ParseDecimal(askElement);

            // Parse Unix timestamp in milliseconds
            long timestampMs = timestampElement.GetInt64();
            var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(timestampMs);

            // Validate contract invariants
            if (bid <= 0 || ask <= 0 || ask < bid)
                return false;

            priceUpdate = new PriceUpdateDto
            {
                Exchange = Exchange,
                TradingPair = normalizedPair,
                BidPrice = bid,
                AskPrice = ask,
                Timestamp = timestamp
            };

            return true;
        }
        catch
        {
            return false;
        }
    }

    private decimal ParseDecimal(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
            return element.GetDecimal();
        if (element.ValueKind == JsonValueKind.String)
            return decimal.Parse(element.GetString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        return 0;
    }

    public async Task SimulateDisconnect()
    {
        _logger.LogWarning("Simulating disconnect...");
        
        if (_webSocket?.State == WebSocketState.Open)
        {
            await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Simulated disconnect", CancellationToken.None);
        }

        _isConnected = false;
        var status = ExchangeConnectionStatusDto.CreateDisconnected(Exchange, "Simulated disconnect");
        OnConnectionStatusChanged?.Invoke(status);
    }

    public void Dispose()
    {
        _receiveCts?.Cancel();
        _receiveCts?.Dispose();
        _webSocket?.Dispose();
    }
}

