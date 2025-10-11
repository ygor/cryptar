namespace Cryptar.Backend.Services;

using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;

public class OpportunityDetectionService
{
    private readonly ILogger<OpportunityDetectionService> _logger;
    private decimal _spreadThreshold = 0.30m; // Default 0.3% from spec

    public decimal SpreadThreshold => _spreadThreshold;

    public event Action<ArbitrageOpportunityDto>? OnOpportunityDetected;

    public OpportunityDetectionService(ILogger<OpportunityDetectionService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void SetSpreadThreshold(decimal thresholdPercent)
    {
        _spreadThreshold = thresholdPercent;
        _logger.LogInformation("Spread threshold updated to {Threshold}%", thresholdPercent);
    }

    public async Task<ArbitrageOpportunityDto?> DetectOpportunityAsync(PriceFeed feed)
    {
        // Feature 002: Get all exchanges with prices for this feed
        var exchanges = feed.GetAvailableExchanges().ToList();
        
        if (exchanges.Count < 2)
        {
            _logger.LogDebug("Cannot detect opportunity - need at least 2 exchanges, found {Count}", exchanges.Count);
            return null;
        }

        // Get trading pair from first price update (all should have same pair)
        var tradingPair = feed.GetAvailablePairs().FirstOrDefault();
        if (string.IsNullOrEmpty(tradingPair))
        {
            return null;
        }

        // CRITICAL: Capture snapshot of all exchange prices atomically
        // If any price changes during calculation, the opportunity is invalid
        var priceSnapshot = new Dictionary<string, PriceUpdateDto>();
        foreach (var exchange in exchanges)
        {
            var price = feed.GetPrice(exchange, tradingPair);
            if (price != null)
            {
                priceSnapshot[exchange] = price;
            }
        }

        if (priceSnapshot.Count < 2)
        {
            return null;
        }

        // Feature 002: Calculate opportunities for all N×N exchange combinations
        ArbitrageOpportunityDto? bestOpportunity = null;
        
        foreach (var buyExchange in priceSnapshot.Keys)
        {
            foreach (var sellExchange in priceSnapshot.Keys)
            {
                if (buyExchange == sellExchange)
                    continue; // Skip same exchange

                var buyPrice = priceSnapshot[buyExchange].AskPrice;
                var sellPrice = priceSnapshot[sellExchange].BidPrice;

                var opportunity = CalculateOpportunity(
                    buyExchange,
                    sellExchange,
                    buyPrice,
                    sellPrice,
                    tradingPair,
                    _spreadThreshold
                );

                // Select best opportunity (highest spread)
                if (bestOpportunity == null || opportunity.SpreadPercent > bestOpportunity.SpreadPercent)
                {
                    bestOpportunity = opportunity;
                }
            }
        }

        if (bestOpportunity == null)
        {
            return null;
        }

        // CRITICAL: Validate snapshot is still current
        // If any price has been updated since we captured the snapshot, this comparison is stale
        foreach (var exchange in priceSnapshot.Keys)
        {
            var currentPrice = feed.GetPrice(exchange, tradingPair);
            if (currentPrice != priceSnapshot[exchange])
            {
                _logger.LogWarning("⚠️ Price comparison invalidated - {Exchange} price changed during calculation", exchange);
                return null;
            }
        }

        // Phase 3.7 + Feature 002: Log best comparison with viability status
        _logger.LogInformation("Best opportunity: Buy {BuyEx} @ {BuyPrice}, Sell {SellEx} @ {SellPrice}, Spread={Spread}%, Profit={Profit}%, Status={Status}",
            bestOpportunity.BuyExchange, bestOpportunity.BuyPrice,
            bestOpportunity.SellExchange, bestOpportunity.SellPrice,
            bestOpportunity.SpreadPercent, bestOpportunity.EstimatedProfitPercent,
            bestOpportunity.ViabilityStatus);

        // Emit event for ALL comparisons (not just viable)
        OnOpportunityDetected?.Invoke(bestOpportunity);

        return await Task.FromResult(bestOpportunity);
    }

    private static ArbitrageOpportunityDto CalculateOpportunity(
        string buyExchange,
        string sellExchange,
        decimal buyPrice,
        decimal sellPrice,
        string tradingPair,
        decimal spreadThreshold)
    {
        var spread = ArbitrageOpportunityDto.CalculateSpreadPercent(buyPrice, sellPrice);

        // Feature 002: Get fees dynamically based on exchange
        var buyFees = GetExchangeFees(buyExchange);
        var sellFees = GetExchangeFees(sellExchange);

        // Calculate fee amounts (assuming 1 BTC trade)
        var buyFeeAmount = buyPrice * (buyFees.TakerFeePercent / 100m);
        var sellFeeAmount = sellPrice * (sellFees.TakerFeePercent / 100m);

        var netProfit = ArbitrageOpportunityDto.CalculateNetProfitPercent(
            spread,
            buyFees.TakerFeePercent,
            sellFees.TakerFeePercent
        );

        // Calculate profit per BTC
        var grossProfit = sellPrice - buyPrice;
        var profitPerBtc = grossProfit - buyFeeAmount - sellFeeAmount;

        // Phase 3.7: Calculate viability status
        var viabilityStatus = ArbitrageOpportunityDto.CalculateViabilityStatus(
            spread,
            netProfit,
            spreadThreshold
        );

        // Feature 002: Create ExchangeCombinationId (alphabetically sorted)
        var exchangeCombinationId = CreateExchangeCombinationId(buyExchange, sellExchange);

        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = buyExchange,
            SellExchange = sellExchange,
            TradingPair = tradingPair,
            ExchangeCombinationId = exchangeCombinationId, // Feature 002
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            SpreadPercent = spread,
            EstimatedProfitPercent = netProfit,
            ProfitPerBtc = profitPerBtc,
            BuyFeeAmount = buyFeeAmount,
            SellFeeAmount = sellFeeAmount,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = viabilityStatus
        };
    }

    /// <summary>
    /// Feature 002: Get fees for an exchange dynamically
    /// </summary>
    private static ExchangeFees GetExchangeFees(string exchangeName)
    {
        return exchangeName switch
        {
            "Kraken" => ExchangeFees.Kraken,
            "Coinbase" => ExchangeFees.Coinbase,
            "Bitvavo" => ExchangeFees.Bitvavo,
            _ => throw new ArgumentException($"Unknown exchange: {exchangeName}", nameof(exchangeName))
        };
    }

    /// <summary>
    /// Feature 002 (T018): Create exchange combination ID (alphabetically sorted)
    /// </summary>
    private static string CreateExchangeCombinationId(string exchange1, string exchange2)
    {
        // Always alphabetically sorted for consistency
        if (string.Compare(exchange1, exchange2, StringComparison.Ordinal) < 0)
        {
            return $"{exchange1}↔{exchange2}";
        }
        else
        {
            return $"{exchange2}↔{exchange1}";
        }
    }
}

