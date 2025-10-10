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
        // Validate price feed
        if (!feed.HasBothPrices())
        {
            return null;
        }

        // CRITICAL: Capture snapshot of both prices atomically
        // If either price changes during calculation, the opportunity is invalid
        var krakenSnapshot = feed.KrakenPrice!;
        var coinbaseSnapshot = feed.CoinbasePrice!;

        // Calculate both directions using the snapshot
        var krakenToCoinbase = CalculateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: krakenSnapshot.AskPrice,
            sellPrice: coinbaseSnapshot.BidPrice,
            feed.TradingPair
        );

        var coinbaseToKraken = CalculateOpportunity(
            buyExchange: "Coinbase",
            sellExchange: "Kraken",
            buyPrice: coinbaseSnapshot.AskPrice,
            sellPrice: krakenSnapshot.BidPrice,
            feed.TradingPair
        );

        // Select the opportunity with higher spread
        var bestOpportunity = krakenToCoinbase.SpreadPercent > coinbaseToKraken.SpreadPercent
            ? krakenToCoinbase
            : coinbaseToKraken;

        // Check if meets threshold
        if (!bestOpportunity.MeetsThreshold(_spreadThreshold))
        {
            return null;
        }

        // CRITICAL: Validate snapshot is still current
        // If either price has been updated since we captured the snapshot, this opportunity is stale
        if (feed.KrakenPrice != krakenSnapshot || feed.CoinbasePrice != coinbaseSnapshot)
        {
            _logger.LogWarning("⚠️ Opportunity invalidated - prices changed during calculation");
            return null;
        }

        _logger.LogInformation("Opportunity detected: Buy {BuyEx} @ {BuyPrice}, Sell {SellEx} @ {SellPrice}, Spread={Spread}%, Profit={Profit}%",
            bestOpportunity.BuyExchange, bestOpportunity.BuyPrice,
            bestOpportunity.SellExchange, bestOpportunity.SellPrice,
            bestOpportunity.SpreadPercent, bestOpportunity.EstimatedProfitPercent);

        // Emit event
        OnOpportunityDetected?.Invoke(bestOpportunity);

        return await Task.FromResult(bestOpportunity);
    }

    private static ArbitrageOpportunityDto CalculateOpportunity(
        string buyExchange,
        string sellExchange,
        decimal buyPrice,
        decimal sellPrice,
        string tradingPair)
    {
        var spread = ArbitrageOpportunityDto.CalculateSpreadPercent(buyPrice, sellPrice);

        // Get fees
        var buyFees = buyExchange == "Kraken" ? ExchangeFees.Kraken : ExchangeFees.Coinbase;
        var sellFees = sellExchange == "Kraken" ? ExchangeFees.Kraken : ExchangeFees.Coinbase;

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

        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = buyExchange,
            SellExchange = sellExchange,
            TradingPair = tradingPair,
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            SpreadPercent = spread,
            EstimatedProfitPercent = netProfit,
            ProfitPerBtc = profitPerBtc,
            BuyFeeAmount = buyFeeAmount,
            SellFeeAmount = sellFeeAmount,
            DetectedAt = DateTimeOffset.UtcNow
        };
    }
}

