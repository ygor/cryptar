namespace Cryptar.Backend.Exchanges;

using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

public class BitvvoWebSocketClient : IExchangeWebSocketClient, IDisposable
{
    /// <summary>
    /// Feature 002 Phase 15.1: Tracks incremental ticker state for a trading pair
    /// Bitvavo sends bid/ask separately, so we cache state per trading pair
    /// </summary>
    private class TickerState
    {
        public decimal? Bid { get; set; }
        public decimal? Ask { get; set; }
        public decimal? BidVolume { get; set; }
        public decimal? AskVolume { get; set; }
        public long? Timestamp { get; set; } // Set from message or current time
    }

    private readonly ILogger<BitvvoWebSocketClient> _logger;
    private readonly ConcurrentDictionary<string, bool> _subscriptions = new();
    private readonly ConcurrentDictionary<string, TickerState> _tickerStates = new(); // Phase 15.1: Stateful price tracking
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
    public event Action<OrderbookSnapshot>? OnOrderbookUpdate;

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

    /// <summary>
    /// T011: Subscribe to Bitvavo orderbook (book) event.
    /// </summary>
    public async Task SubscribeToOrderbook(string tradingPair, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("🟠 Bitvavo: SubscribeToOrderbook called for {TradingPair}", tradingPair);
        
        if (!_isConnected || _webSocket == null)
        {
            _logger.LogError("🟠 Bitvavo: Cannot subscribe to orderbook - not connected");
            throw new InvalidOperationException("Cannot subscribe when not connected");
        }

        // Bitvavo uses hyphen notation: BTC-EUR
        var bitvavoSymbol = tradingPair.Replace("/", "-");

        // Bitvavo orderbook subscription
        var subscribeMessage = new
        {
            action = "subscribe",
            channels = new[]
            {
                new { name = "book", markets = new[] { bitvavoSymbol } }
            }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        _logger.LogInformation("🟠 Bitvavo: Sending orderbook subscription: {Message}", json);
        
        try
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
            _logger.LogInformation("🟠 Bitvavo: Orderbook subscription sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🟠 Bitvavo: Failed to send orderbook subscription");
            throw;
        }

        _subscriptions[$"{tradingPair}_orderbook"] = true;
        _logger.LogInformation("🟠 Bitvavo: Successfully subscribed to orderbook for {TradingPair}", tradingPair);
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

    /// <summary>
    /// T011: Parse Bitvavo orderbook (book) event messages.
    /// </summary>
    public OrderbookSnapshot? ParseOrderbookMessage(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;

            // Bitvavo orderbook format: {"event":"book","market":"BTC-EUR","nonce":...,"bids":[[price,size],...],"asks":[[price,size],...]}
            if (!root.TryGetProperty("event", out var eventElement) || eventElement.GetString() != "book")
                return null;

            if (!root.TryGetProperty("market", out var marketElement))
                return null;

            var tradingPair = marketElement.GetString()?.Replace("-", "/");
            if (string.IsNullOrEmpty(tradingPair))
                return null;

            if (!root.TryGetProperty("bids", out var bidsElement) || !root.TryGetProperty("asks", out var asksElement))
                return null;

            var bids = ParseBitvavoOrderbookLevels(bidsElement).ToList();
            var asks = ParseBitvavoOrderbookLevels(asksElement).ToList();

            if (bids.Count == 0 || asks.Count == 0)
            {
                _logger.LogWarning("Bitvavo orderbook rejected: empty bids or asks");
                return null;
            }

            var topBid = bids[0];
            var topAsk = asks[0];

            // Contract validation
            if (topBid.Price <= 0 || topAsk.Price <= 0)
            {
                _logger.LogWarning("Bitvavo orderbook rejected: prices must be positive");
                return null;
            }

            if (topAsk.Price < topBid.Price)
            {
                _logger.LogWarning("Bitvavo orderbook rejected: ask ({Ask}) must be >= bid ({Bid})", 
                    topAsk.Price, topBid.Price);
                return null;
            }

            // Bitvavo uses nonce as timestamp indicator, but doesn't provide actual timestamp
            // Use current time as fallback
            var timestamp = DateTimeOffset.UtcNow;

            // For Bitvavo: include ALL levels in BidLevels/AskLevels (updates contain all changes)
            // TopBid/TopAsk are set to the first level for compatibility
            return new OrderbookSnapshot
            {
                Exchange = Exchange,
                TradingPair = tradingPair,
                Timestamp = timestamp,
                TopBid = topBid,
                TopAsk = topAsk,
                BidLevels = bids.ToList(), // Include all levels (not skipping first)
                AskLevels = asks.ToList()  // Include all levels (not skipping first)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to parse Bitvavo orderbook message: {Error}", ex.Message);
            return null;
        }
    }

    private IEnumerable<OrderbookLevel> ParseBitvavoOrderbookLevels(JsonElement levelsArray)
    {
        foreach (var level in levelsArray.EnumerateArray())
        {
            if (level.GetArrayLength() != 2)
                continue;

            var price = decimal.Parse(level[0].GetString()!, System.Globalization.CultureInfo.InvariantCulture);
            var size = decimal.Parse(level[1].GetString()!, System.Globalization.CultureInfo.InvariantCulture);

            yield return new OrderbookLevel
            {
                Price = price,
                Volume = size
            };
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

            if (eventType == "book")
            {
                // T011: Parse orderbook message
                _logger.LogTrace("🟠 Bitvavo orderbook message: {Message}", message);
                var orderbookSnapshot = ParseOrderbookMessage(message);
                if (orderbookSnapshot != null)
                {
                    OnOrderbookUpdate?.Invoke(orderbookSnapshot);
                }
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

    /// <summary>
    /// Phase 15.1: Parses incremental Bitvavo ticker updates
    /// Bitvavo sends bid/ask separately, so we cache state and emit PriceUpdate when both are available
    /// </summary>
    private bool TryParseTickerMessage(JsonElement root, out PriceUpdateDto priceUpdate)
    {
        priceUpdate = new PriceUpdateDto();

        try
        {
            // Market is always required
            if (!root.TryGetProperty("market", out var marketElement))
                return false;

            var market = marketElement.GetString();
            if (string.IsNullOrEmpty(market))
                return false;

            // Convert Bitvavo format (BTC-EUR) to normalized format (BTC/EUR)
            var normalizedPair = market.Replace("-", "/");

            // Get or create ticker state for this trading pair
            var state = _tickerStates.GetOrAdd(normalizedPair, _ => new TickerState());

            // Update state with any fields present in this message
            bool stateUpdated = false;

            if (root.TryGetProperty("bestBid", out var bidElement))
            {
                decimal bid = ParseDecimal(bidElement);
                if (bid > 0)
                {
                    state.Bid = bid;
                    stateUpdated = true;
                    _logger.LogTrace("🟠 Bitvavo: Updated bid for {Pair}: {Bid}", normalizedPair, bid);
                }
            }

            if (root.TryGetProperty("bestBidSize", out var bidSizeElement))
            {
                decimal bidVolume = ParseDecimal(bidSizeElement);
                if (bidVolume > 0)
                {
                    state.BidVolume = bidVolume;
                    _logger.LogTrace("🟠 Bitvavo: Updated bid volume for {Pair}: {Volume}", normalizedPair, bidVolume);
                }
            }

            if (root.TryGetProperty("bestAsk", out var askElement))
            {
                decimal ask = ParseDecimal(askElement);
                if (ask > 0)
                {
                    state.Ask = ask;
                    stateUpdated = true;
                    _logger.LogTrace("🟠 Bitvavo: Updated ask for {Pair}: {Ask}", normalizedPair, ask);
                }
            }

            if (root.TryGetProperty("bestAskSize", out var askSizeElement))
            {
                decimal askVolume = ParseDecimal(askSizeElement);
                if (askVolume > 0)
                {
                    state.AskVolume = askVolume;
                    _logger.LogTrace("🟠 Bitvavo: Updated ask volume for {Pair}: {Volume}", normalizedPair, askVolume);
                }
            }

            // Phase 15.1: Bitvavo doesn't send timestamp in every incremental update
            // Use timestamp if provided, otherwise use current time
            if (root.TryGetProperty("timestamp", out var timestampElement))
            {
                state.Timestamp = timestampElement.GetInt64();
            }
            else if (stateUpdated)
            {
                // Use current time for incremental updates without timestamp
                state.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }

            // If no fields were updated, this isn't a useful ticker message
            if (!stateUpdated)
                return false;

            // Only emit PriceUpdate when we have complete data (bid + ask)
            // Note: Timestamp is always set (either from message or current time)
            if (!state.Bid.HasValue || !state.Ask.HasValue)
            {
                _logger.LogTrace("🟠 Bitvavo: Incomplete data for {Pair} (Bid: {Bid}, Ask: {Ask})",
                    normalizedPair, state.Bid?.ToString() ?? "null", state.Ask?.ToString() ?? "null");
                return false;
            }

            // Validate contract invariants
            if (state.Ask < state.Bid)
            {
                _logger.LogWarning("🟠 Bitvavo: Invalid spread for {Pair}: Ask ({Ask}) < Bid ({Bid})",
                    normalizedPair, state.Ask, state.Bid);
                return false;
            }

            // Emit complete price update
            // Note: We've already validated HasCompletePriceData, so these values are guaranteed to be present
            var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(state.Timestamp!.Value);

            priceUpdate = new PriceUpdateDto
            {
                Exchange = Exchange,
                TradingPair = normalizedPair,
                BidPrice = state.Bid!.Value,
                AskPrice = state.Ask!.Value,
                BidVolume = state.BidVolume,
                AskVolume = state.AskVolume,
                Timestamp = timestamp
            };

            _logger.LogDebug("💰 Bitvavo: Complete price for {Pair}: Bid={Bid} (Vol: {BidVol}), Ask={Ask} (Vol: {AskVol})",
                normalizedPair, state.Bid, state.BidVolume, state.Ask, state.AskVolume);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "🟠 Bitvavo: Error parsing ticker message");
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

