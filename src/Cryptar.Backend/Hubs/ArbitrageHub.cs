namespace Cryptar.Backend.Hubs;

using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services; // Feature 002 (T034)
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;

public class ArbitrageHub : Hub
{
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;
    private readonly OpportunityHistory _opportunityHistory;
    private readonly ExchangeHealthService _exchangeHealthService; // Feature 002 (T034)
    private readonly ILogger<ArbitrageHub> _logger;

    public ArbitrageHub(
        KrakenWebSocketClient krakenClient,
        CoinbaseWebSocketClient coinbaseClient,
        OpportunityHistory opportunityHistory,
        ExchangeHealthService exchangeHealthService, // Feature 002 (T034)
        ILogger<ArbitrageHub> logger)
    {
        _krakenClient = krakenClient ?? throw new ArgumentNullException(nameof(krakenClient));
        _coinbaseClient = coinbaseClient ?? throw new ArgumentNullException(nameof(coinbaseClient));
        _opportunityHistory = opportunityHistory ?? throw new ArgumentNullException(nameof(opportunityHistory));
        _exchangeHealthService = exchangeHealthService ?? throw new ArgumentNullException(nameof(exchangeHealthService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected to SignalR hub: {ConnectionId}", Context.ConnectionId);

        // Send current connection status for both exchanges
        var krakenStatus = _krakenClient.IsConnected
            ? ExchangeConnectionStatusDto.CreateConnected("Kraken")
            : ExchangeConnectionStatusDto.CreateDisconnected("Kraken", "Not connected");

        var coinbaseStatus = _coinbaseClient.IsConnected
            ? ExchangeConnectionStatusDto.CreateConnected("Coinbase")
            : ExchangeConnectionStatusDto.CreateDisconnected("Coinbase", "Not connected");

        await Clients.Caller.SendAsync("ReceiveConnectionStatus", krakenStatus);
        await Clients.Caller.SendAsync("ReceiveConnectionStatus", coinbaseStatus);

        // Feature 002 (T034): Send initial exchange health for all exchanges
        var allHealth = _exchangeHealthService.GetAllHealth();
        foreach (var health in allHealth)
        {
            await Clients.Caller.SendAsync("ReceiveExchangeHealth", health);
        }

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
}

