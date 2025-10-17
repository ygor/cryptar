namespace Cryptar.Backend.Exchanges;

using System.Collections.Concurrent;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;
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
    public event Action<OrderbookSnapshot>? OnOrderbookUpdate;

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

    /// <summary>
    /// T009: Subscribe to Coinbase level2 orderbook channel.
    /// </summary>
    public async Task SubscribeToOrderbook(string tradingPair, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("🟢 Coinbase: SubscribeToOrderbook called for {TradingPair}", tradingPair);
        
        if (!_isConnected || _webSocket == null)
        {
            _logger.LogError("🟢 Coinbase: Cannot subscribe to orderbook - not connected");
            throw new InvalidOperationException("Cannot subscribe when not connected");
        }

        // Coinbase uses hyphen notation: BTC-EUR
        var coinbaseSymbol = tradingPair.Replace("/", "-");

        // Coinbase level2 subscription
        var subscribeMessage = new
        {
            type = "subscribe",
            product_ids = new[] { coinbaseSymbol },
            channels = new[] { "level2" }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        _logger.LogInformation("🟢 Coinbase: Sending orderbook subscription: {Message}", json);
        
        try
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
            _logger.LogInformation("🟢 Coinbase: Orderbook subscription sent successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "🟢 Coinbase: Failed to send orderbook subscription");
            throw;
        }

        _subscriptions[$"{tradingPair}_orderbook"] = true;
        _logger.LogInformation("🟢 Coinbase: Successfully subscribed to orderbook for {TradingPair}", tradingPair);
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

    /// <summary>
    /// T009: Parse Coinbase level2 orderbook messages.
    /// </summary>
    public OrderbookSnapshot? ParseOrderbookMessage(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;

            // Coinbase level2 format: {"type":"snapshot"|"l2update","product_id":"BTC-EUR",...}
            if (!root.TryGetProperty("type", out var typeElement))
                return null;

            var messageType = typeElement.GetString();
            
            if (messageType == "snapshot")
            {
                // Snapshot: {"type":"snapshot","product_id":"BTC-EUR","bids":[[price,size],...],"asks":[[price,size],...]}
                if (!root.TryGetProperty("product_id", out var productId))
                    return null;

                var tradingPair = productId.GetString()?.Replace("-", "/");
                if (string.IsNullOrEmpty(tradingPair))
                    return null;

                var bidsArray = root.GetProperty("bids");
                var asksArray = root.GetProperty("asks");

                var bids = ParseCoinbaseOrderbookLevels(bidsArray).ToList();
                var asks = ParseCoinbaseOrderbookLevels(asksArray).ToList();

                if (bids.Count == 0 || asks.Count == 0)
                {
                    _logger.LogWarning("Coinbase orderbook snapshot rejected: empty bids or asks");
                    return null;
                }

                var topBid = bids[0];
                var topAsk = asks[0];

                // Contract validation
                if (topBid.Price <= 0 || topAsk.Price <= 0)
                {
                    _logger.LogWarning("Coinbase orderbook rejected: prices must be positive");
                    return null;
                }

                if (topAsk.Price < topBid.Price)
                {
                    _logger.LogWarning("Coinbase orderbook rejected: ask ({Ask}) must be >= bid ({Bid})", 
                        topAsk.Price, topBid.Price);
                    return null;
                }

                var timestamp = root.TryGetProperty("time", out var ts) 
                    ? DateTimeOffset.Parse(ts.GetString()!) 
                    : DateTimeOffset.UtcNow;

                return new OrderbookSnapshot
                {
                    Exchange = Exchange,
                    TradingPair = tradingPair,
                    Timestamp = timestamp,
                    TopBid = topBid,
                    TopAsk = topAsk,
                    BidLevels = bids.Skip(1).Take(4).ToList(),
                    AskLevels = asks.Skip(1).Take(4).ToList()
                };
            }
            else if (messageType == "l2update")
            {
                // Update: {"type":"l2update","product_id":"BTC-EUR","changes":[["buy"|"sell",price,size],...]}
                if (!root.TryGetProperty("product_id", out var productId))
                    return null;

                var tradingPair = productId.GetString()?.Replace("-", "/");
                if (string.IsNullOrEmpty(tradingPair))
                    return null;

                var changesArray = root.GetProperty("changes");
                
                var bids = new List<OrderbookLevel>();
                var asks = new List<OrderbookLevel>();

                foreach (var change in changesArray.EnumerateArray())
                {
                    // Contract validation: changes must have exactly 3 elements [side, price, size]
                    if (change.GetArrayLength() != 3)
                    {
                        _logger.LogWarning("Coinbase l2update rejected: invalid change format (expected 3 elements, got {Count})", 
                            change.GetArrayLength());
                        return null;
                    }

                    var side = change[0].GetString();
                    var price = decimal.Parse(change[1].GetString()!, CultureInfo.InvariantCulture);
                    var size = decimal.Parse(change[2].GetString()!, CultureInfo.InvariantCulture);

                    var level = new OrderbookLevel { Price = price, Volume = size };

                    if (side == "buy")
                        bids.Add(level);
                    else if (side == "sell")
                        asks.Add(level);
                }

                // Contract validation: l2update must have at least one change
                if (bids.Count == 0 && asks.Count == 0)
                {
                    _logger.LogWarning("Coinbase l2update rejected: no valid changes");
                    return null;
                }

                var timestamp = root.TryGetProperty("time", out var ts) 
                    ? DateTimeOffset.Parse(ts.GetString()!) 
                    : DateTimeOffset.UtcNow;

                // For updates, use first available as top (or empty placeholder)
                var topBid = bids.Count > 0 ? bids[0] : new OrderbookLevel { Price = 0, Volume = 0 };
                var topAsk = asks.Count > 0 ? asks[0] : new OrderbookLevel { Price = 0, Volume = 0 };

                return new OrderbookSnapshot
                {
                    Exchange = Exchange,
                    TradingPair = tradingPair,
                    Timestamp = timestamp,
                    TopBid = topBid,
                    TopAsk = topAsk,
                    BidLevels = bids,
                    AskLevels = asks
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to parse Coinbase orderbook message: {Error}", ex.Message);
            return null;
        }
    }

    private IEnumerable<OrderbookLevel> ParseCoinbaseOrderbookLevels(JsonElement levelsArray)
    {
        foreach (var level in levelsArray.EnumerateArray())
        {
            if (level.GetArrayLength() != 2)
                continue;

            var price = decimal.Parse(level[0].GetString()!, CultureInfo.InvariantCulture);
            var size = decimal.Parse(level[1].GetString()!, CultureInfo.InvariantCulture);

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
                
                // Log all messages for debugging
                if (message.Contains("ticker"))
                {
                    _logger.LogDebug("🟢 Coinbase ticker message: {Message}", message.Length > 300 ? message.Substring(0, 300) + "..." : message);
                }
                else if (message.Contains("snapshot"))
                {
                    _logger.LogInformation("🟢 Coinbase orderbook SNAPSHOT: {Message}", message.Length > 500 ? message.Substring(0, 500) + "..." : message);
                }
                else if (message.Contains("l2update"))
                {
                    _logger.LogDebug("🟢 Coinbase orderbook L2UPDATE: {Message}", message.Length > 300 ? message.Substring(0, 300) + "..." : message);
                }
                else if (message.Contains("subscriptions"))
                {
                    _logger.LogInformation("🟢 Coinbase subscriptions response: {Message}", message);
                }
                else
                {
                    _logger.LogInformation("🟢 Coinbase OTHER message: {Message}", message);
                }
                
                // Try parsing as price update
                var priceUpdate = ParseMessage(message);
                if (priceUpdate != null)
                {
                    OnPriceUpdate?.Invoke(priceUpdate);
                    continue;
                }

                // Try parsing as orderbook update (T009)
                var orderbookSnapshot = ParseOrderbookMessage(message);
                if (orderbookSnapshot != null)
                {
                    _logger.LogInformation("✅ Coinbase orderbook parsed successfully, invoking OnOrderbookUpdate event");
                    OnOrderbookUpdate?.Invoke(orderbookSnapshot);
                    
                    // Also emit a price update with volumes from the orderbook top-of-book
                    // This ensures Coinbase prices have volume data even though ticker doesn't include it
                    if (orderbookSnapshot.TopBid.Price > 0 && orderbookSnapshot.TopAsk.Price > 0)
                    {
                        var priceWithVolume = new PriceUpdateDto
                        {
                            Exchange = Exchange,
                            TradingPair = orderbookSnapshot.TradingPair,
                            BidPrice = orderbookSnapshot.TopBid.Price,
                            AskPrice = orderbookSnapshot.TopAsk.Price,
                            BidVolume = orderbookSnapshot.TopBid.Volume,
                            AskVolume = orderbookSnapshot.TopAsk.Volume,
                            Timestamp = orderbookSnapshot.Timestamp
                        };
                        _logger.LogDebug("📊 Coinbase: Emitting price update with volumes from orderbook");
                        OnPriceUpdate?.Invoke(priceWithVolume);
                    }
                    
                    continue;
                }
                else if (message.Contains("snapshot") || message.Contains("l2update"))
                {
                    _logger.LogWarning("⚠️ Coinbase orderbook message could not be parsed!");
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


