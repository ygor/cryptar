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

            // Wire up price feed updates to opportunity detection (Feature 002: multi-exchange, multi-pair)
            _priceAggregation.OnPriceFeedUpdated += async (globalFeed, tradingPair) =>
            {
                _logger.LogInformation("📢 PriceFeedUpdated event received for {TradingPair}", tradingPair);
                
                // Get prices for this specific trading pair across all exchanges
                var pricesForPair = globalFeed.GetPricesForPair(tradingPair);
                _logger.LogInformation("Found {Count} exchanges with prices for {TradingPair}", pricesForPair.Count, tradingPair);

                if (pricesForPair.Count < 2)
                {
                    _logger.LogInformation("⏭️ Skipping opportunity detection - need at least 2 exchanges for {TradingPair}", tradingPair);
                    return;
                }

                // Create a filtered feed view containing only this trading pair
                // This is required because DetectOpportunityAsync expects a feed with a single trading pair
                _logger.LogInformation("Creating filtered feed for {TradingPair}", tradingPair);
                var filteredFeed = _priceAggregation.GetPriceFeed(tradingPair);
                if (filteredFeed == null)
                {
                    _logger.LogWarning("⚠️ Could not create filtered feed for {TradingPair}", tradingPair);
                    return;
                }

                _logger.LogInformation("✅ Filtered feed created for {TradingPair}, detecting opportunities...", tradingPair);
                
                // Detect opportunities - broadcast immediately for lowest latency
                var opportunities = await _opportunityDetection.DetectOpportunityAsync(filteredFeed);
                
                _logger.LogInformation("🔍 Detected {Count} opportunities for {TradingPair}", opportunities.Count, tradingPair);
                
                // ALWAYS broadcast, even if 0 opportunities (frontend needs to know there are comparisons)
                await _hubContext.Clients.All.SendAsync(
                    "ReceiveOpportunityBatch",
                    opportunities,
                    stoppingToken);

                if (opportunities.Any())
                {
                    foreach (var opportunity in opportunities)
                    {
                        // Add to history
                        _opportunityHistory.Add(opportunity);

                        _logger.LogDebug(
                            "Opportunity: {ExchangeCombination} {Pair} Profit={Profit}%",
                            opportunity.ExchangeCombinationId,
                            opportunity.TradingPair,
                            opportunity.EstimatedProfitPercent);
                    }
                }

                _logger.LogInformation("📤 Broadcasted {Count} opportunities for {TradingPair}", opportunities.Count, tradingPair);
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

