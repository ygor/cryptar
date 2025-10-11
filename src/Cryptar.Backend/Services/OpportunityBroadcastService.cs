namespace Cryptar.Backend.Services;

using Cryptar.Backend.Configuration;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

/// <summary>
/// Background service that monitors price feeds, detects opportunities,
/// and broadcasts them via SignalR.
/// </summary>
public class OpportunityBroadcastService : BackgroundService
{
    private readonly PriceAggregationService _priceAggregation;
    private readonly OpportunityDetectionService _opportunityDetection;
    private readonly OpportunityHistory _opportunityHistory;
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly SignalRThrottleService _throttleService;
    private readonly ExchangeSettings _settings;
    private readonly ILogger<OpportunityBroadcastService> _logger;

    public OpportunityBroadcastService(
        PriceAggregationService priceAggregation,
        OpportunityDetectionService opportunityDetection,
        OpportunityHistory opportunityHistory,
        IHubContext<ArbitrageHub> hubContext,
        SignalRThrottleService throttleService,
        IOptions<ExchangeSettings> settings,
        ILogger<OpportunityBroadcastService> logger)
    {
        _priceAggregation = priceAggregation ?? throw new ArgumentNullException(nameof(priceAggregation));
        _opportunityDetection = opportunityDetection ?? throw new ArgumentNullException(nameof(opportunityDetection));
        _opportunityHistory = opportunityHistory ?? throw new ArgumentNullException(nameof(opportunityHistory));
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        _throttleService = throttleService ?? throw new ArgumentNullException(nameof(throttleService));
        _settings = settings.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Opportunity Broadcast Service starting...");

        try
        {
            // Set threshold from configuration
            _opportunityDetection.SetSpreadThreshold(_settings.SpreadThresholdPercent);

            // Wire up price feed updates to opportunity detection AND price broadcasts
            _priceAggregation.OnPriceFeedUpdated += async (feed, tradingPair) =>
            {
                _logger.LogDebug("📢 PriceFeedUpdated event received for {TradingPair}", tradingPair);
                
                // Broadcast price updates (with throttling)
                if (feed.KrakenPrice != null && _throttleService.TryAcquire("PriceUpdate"))
                {
                    _logger.LogInformation("📤 Broadcasting Kraken price via SignalR: {TradingPair} Bid={Bid} Ask={Ask}",
                        feed.KrakenPrice.TradingPair, feed.KrakenPrice.BidPrice, feed.KrakenPrice.AskPrice);
                    await _hubContext.Clients.All.SendAsync(
                        "ReceivePriceUpdate",
                        feed.KrakenPrice,
                        stoppingToken);
                }
                else if (feed.KrakenPrice != null)
                {
                    _logger.LogDebug("⏭️ Kraken price update throttled");
                }

                if (feed.CoinbasePrice != null && _throttleService.TryAcquire("PriceUpdate"))
                {
                    _logger.LogInformation("📤 Broadcasting Coinbase price via SignalR: {TradingPair} Bid={Bid} Ask={Ask}",
                        feed.CoinbasePrice.TradingPair, feed.CoinbasePrice.BidPrice, feed.CoinbasePrice.AskPrice);
                    await _hubContext.Clients.All.SendAsync(
                        "ReceivePriceUpdate",
                        feed.CoinbasePrice,
                        stoppingToken);
                }
                else if (feed.CoinbasePrice != null)
                {
                    _logger.LogDebug("⏭️ Coinbase price update throttled");
                }

                // Detect opportunities (no throttling - always broadcast)
                var opportunity = await _opportunityDetection.DetectOpportunityAsync(feed);
                if (opportunity != null)
                {
                    // Add to history
                    _opportunityHistory.Add(opportunity);

                    // Broadcast to all connected clients
                    await _hubContext.Clients.All.SendAsync(
                        "ReceiveOpportunity",
                        opportunity,
                        stoppingToken);

                    _logger.LogInformation(
                        "Opportunity broadcast: Buy {BuyEx} @ {BuyPrice}, Sell {SellEx} @ {SellPrice}, Profit: {Profit}%",
                        opportunity.BuyExchange,
                        opportunity.BuyPrice,
                        opportunity.SellExchange,
                        opportunity.SellPrice,
                        opportunity.EstimatedProfitPercent);
                }
            };

            // Wire up opportunity detection events
            _opportunityDetection.OnOpportunityDetected += (opportunity) =>
            {
                // Already handled in PriceFeedUpdated, but kept for extensibility
                _logger.LogDebug("Opportunity detected: {OpportunityId}", opportunity.Id);
            };

            _logger.LogInformation("Opportunity Broadcast Service started successfully");

            // Keep service alive
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Opportunity Broadcast Service stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in Opportunity Broadcast Service");
            throw;
        }
    }
}

