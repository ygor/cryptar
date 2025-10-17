namespace Cryptar.Backend.Hubs;

using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services; // Feature 002 (T034)
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models; // Feature 003 (T030)
using Microsoft.AspNetCore.SignalR;

public class ArbitrageHub : Hub
{
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;
    private readonly BitvvoWebSocketClient _bitvavoClient;
    private readonly OpportunityHistory _opportunityHistory;
    private readonly ExchangeHealthService _exchangeHealthService; // Feature 002 (T034)
    private readonly OrderbookAggregationService _orderbookAggregation; // Feature 003 (T030)
    private readonly ILogger<ArbitrageHub> _logger;

    public ArbitrageHub(
        KrakenWebSocketClient krakenClient,
        CoinbaseWebSocketClient coinbaseClient,
        BitvvoWebSocketClient bitvavoClient,
        OpportunityHistory opportunityHistory,
        ExchangeHealthService exchangeHealthService, // Feature 002 (T034)
        OrderbookAggregationService orderbookAggregation, // Feature 003 (T030)
        ILogger<ArbitrageHub> logger)
    {
        _krakenClient = krakenClient ?? throw new ArgumentNullException(nameof(krakenClient));
        _coinbaseClient = coinbaseClient ?? throw new ArgumentNullException(nameof(coinbaseClient));
        _bitvavoClient = bitvavoClient ?? throw new ArgumentNullException(nameof(bitvavoClient));
        _opportunityHistory = opportunityHistory ?? throw new ArgumentNullException(nameof(opportunityHistory));
        _exchangeHealthService = exchangeHealthService ?? throw new ArgumentNullException(nameof(exchangeHealthService));
        _orderbookAggregation = orderbookAggregation ?? throw new ArgumentNullException(nameof(orderbookAggregation));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected to SignalR hub: {ConnectionId}", Context.ConnectionId);

        // Send current connection status for all exchanges
        var krakenStatus = _krakenClient.IsConnected
            ? ExchangeConnectionStatusDto.CreateConnected("Kraken")
            : ExchangeConnectionStatusDto.CreateDisconnected("Kraken", "Not connected");

        var coinbaseStatus = _coinbaseClient.IsConnected
            ? ExchangeConnectionStatusDto.CreateConnected("Coinbase")
            : ExchangeConnectionStatusDto.CreateDisconnected("Coinbase", "Not connected");

        var bitvavoStatus = _bitvavoClient.IsConnected
            ? ExchangeConnectionStatusDto.CreateConnected("Bitvavo")
            : ExchangeConnectionStatusDto.CreateDisconnected("Bitvavo", "Not connected");

        await Clients.Caller.SendAsync("ReceiveConnectionStatus", krakenStatus);
        await Clients.Caller.SendAsync("ReceiveConnectionStatus", coinbaseStatus);
        await Clients.Caller.SendAsync("ReceiveConnectionStatus", bitvavoStatus);

        // Feature 002 (T034): Send initial exchange health for all exchanges
        var allHealth = _exchangeHealthService.GetAllHealth();
        _logger.LogInformation("Sending exchange health: {Count} exchanges", allHealth.Count);
        foreach (var health in allHealth)
        {
            var healthDto = new ExchangeHealthDto
            {
                ExchangeName = health.ExchangeName,
                Status = (Cryptar.Shared.DTOs.ConnectionStatus)health.Status,
                LastUpdateTimestamp = health.LastUpdateTimestamp,
                AverageLatencyMs = health.AverageLatencyMs,
                ReconnectionAttempts = health.ReconnectionAttempts,
                LastErrorMessage = health.LastErrorMessage,
                HealthScore = health.HealthScore,
                SubscribedPairs = health.SubscribedPairs
            };
            _logger.LogInformation("Sending health for {Exchange}: Status={Status}, Score={Score}", 
                healthDto.ExchangeName, healthDto.Status, healthDto.HealthScore);
            await Clients.Caller.SendAsync("ReceiveExchangeHealth", healthDto);
        }
        _logger.LogInformation("All exchange health sent");

        // Send current opportunity history
        var history = _opportunityHistory.GetAll();

        await Clients.Caller.SendAsync("ReceiveOpportunityHistory", history);

        _logger.LogInformation("Initial state sent to client: {ConnectionId}", Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public async Task SendOpportunity(ArbitrageOpportunityDto opportunity)
    {
        await Clients.All.SendAsync("ReceiveOpportunity", opportunity);
    }

    public async Task SendPriceUpdate(PriceUpdateDto priceUpdate)
    {
        await Clients.All.SendAsync("ReceivePriceUpdate", priceUpdate);
    }

    public async Task SendConnectionStatus(ExchangeConnectionStatusDto status)
    {
        await Clients.All.SendAsync("ReceiveConnectionStatus", status);
    }

    public async Task SendOpportunityHistory(IEnumerable<ArbitrageOpportunityDto> opportunities)
    {
        await Clients.All.SendAsync("ReceiveOpportunityHistory", opportunities);
    }

    public async Task SendError(string errorMessage)
    {
        await Clients.All.SendAsync("ReceiveError", errorMessage);
    }

    // Feature 002 (T034): Batched opportunity updates
    /// <summary>
    /// Sends a batch of opportunities to all clients.
    /// Used by OpportunityBatchingService for throttled updates.
    /// </summary>
    public async Task SendOpportunityBatch(List<ArbitrageOpportunityDto> opportunities)
    {
        await Clients.All.SendAsync("ReceiveOpportunityBatch", opportunities);
    }

    // Feature 002 (T034): Exchange health updates
    /// <summary>
    /// Sends exchange health status to all clients.
    /// Called by ExchangeHealthService when health changes.
    /// </summary>
    public async Task SendExchangeHealth(ExchangeHealth health)
    {
        await Clients.All.SendAsync("ReceiveExchangeHealth", health);
    }

    // Feature 002 (T034): Batch health updates
    /// <summary>
    /// Sends health status for all exchanges to all clients.
    /// </summary>
    public async Task SendAllExchangeHealth(Dictionary<string, ExchangeHealth> healthMap)
    {
        await Clients.All.SendAsync("ReceiveAllExchangeHealth", healthMap);
    }

    // Feature 003 (T030): Request orderbook snapshot
    /// <summary>
    /// Retrieves the current orderbook snapshot for a specific exchange and trading pair.
    /// Called by the frontend when the user expands the orderbook depth view.
    /// </summary>
    /// <param name="exchange">Exchange name (e.g., "Kraken", "Coinbase")</param>
    /// <param name="tradingPair">Trading pair (e.g., "BTC/EUR")</param>
    public async Task RequestOrderbookSnapshot(string exchange, string tradingPair)
    {
        _logger.LogInformation("Orderbook snapshot requested: {Exchange} {TradingPair} by {ConnectionId}", 
            exchange, tradingPair, Context.ConnectionId);

        try
        {
            var orderbook = _orderbookAggregation.GetOrderbook(exchange, tradingPair);

            if (orderbook == null)
            {
                _logger.LogWarning("Orderbook not available: {Exchange} {TradingPair}", exchange, tradingPair);
                await Clients.Caller.SendAsync("ReceiveOrderbookError", 
                    exchange, tradingPair, "Orderbook not available or stale");
                return;
            }

            _logger.LogInformation("Sending orderbook snapshot: {Exchange} {TradingPair} with {BidLevels} bid levels and {AskLevels} ask levels", 
                exchange, tradingPair, orderbook.BidLevels.Count, orderbook.AskLevels.Count);

            await Clients.Caller.SendAsync("ReceiveOrderbookSnapshot", orderbook);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving orderbook: {Exchange} {TradingPair}", exchange, tradingPair);
            await Clients.Caller.SendAsync("ReceiveOrderbookError", 
                exchange, tradingPair, $"Error: {ex.Message}");
        }
    }
}

