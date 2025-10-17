namespace Cryptar.Backend.Services;

using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;

public class OpportunityDetectionService
{
    private readonly ILogger<OpportunityDetectionService> _logger;
    private readonly OrderbookAggregationService _orderbookAggregation; // Feature 003 (T021)
    private readonly CostCalculationService _costCalculation; // NAI calculations
    private decimal _spreadThreshold = 0.30m; // Default 0.3% from spec
    private decimal _takerFee = 0.0007m; // Default 0.07% taker fee
    private bool _useMakerOrders = false; // Default to taker
    private decimal _notional = 1000m; // Default notional for cost calculations

    public decimal SpreadThreshold => _spreadThreshold;
    public decimal TakerFee => _takerFee;
    public bool UseMakerOrders => _useMakerOrders;
    public decimal Notional => _notional;

    public event Action<ArbitrageOpportunityDto>? OnOpportunityDetected;

    public OpportunityDetectionService(
        ILogger<OpportunityDetectionService> logger,
        OrderbookAggregationService orderbookAggregation, // Feature 003 (T021)
        CostCalculationService costCalculation) // NAI calculations
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _orderbookAggregation = orderbookAggregation ?? throw new ArgumentNullException(nameof(orderbookAggregation));
        _costCalculation = costCalculation ?? throw new ArgumentNullException(nameof(costCalculation));
    }

    public void SetSpreadThreshold(decimal thresholdPercent)
    {
        _spreadThreshold = thresholdPercent;
        _logger.LogInformation("Spread threshold updated to {Threshold}%", thresholdPercent);
    }
    
    public void SetTakerFee(decimal feePercent)
    {
        _takerFee = feePercent;
        _logger.LogInformation("Taker fee updated to {Fee}%", feePercent);
    }
    
    public void SetOrderType(bool useMaker)
    {
        _useMakerOrders = useMaker;
        _logger.LogInformation("Order type updated to {Type}", useMaker ? "Maker" : "Taker");
    }
    
    public void SetNotional(decimal notionalAmount)
    {
        _notional = notionalAmount;
        _logger.LogInformation("Notional updated to {Notional}", notionalAmount);
    }

    public async Task<List<ArbitrageOpportunityDto>> DetectOpportunityAsync(PriceFeed feed)
    {
        // Feature 002: Get all exchanges with prices for this feed
        var exchanges = feed.GetAvailableExchanges().ToList();
        
        if (exchanges.Count < 2)
        {
            _logger.LogDebug("Cannot detect opportunity - need at least 2 exchanges, found {Count}", exchanges.Count);
            return new List<ArbitrageOpportunityDto>();
        }

        // Get trading pair from first price update (all should have same pair)
        var tradingPair = feed.GetAvailablePairs().FirstOrDefault();
        if (string.IsNullOrEmpty(tradingPair))
        {
            return new List<ArbitrageOpportunityDto>();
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
            return new List<ArbitrageOpportunityDto>();
        }

        // Feature 002: Calculate opportunities for all N×N exchange combinations
        var allOpportunities = new List<ArbitrageOpportunityDto>();
        
        foreach (var buyExchange in priceSnapshot.Keys)
        {
            foreach (var sellExchange in priceSnapshot.Keys)
            {
                if (buyExchange == sellExchange)
                    continue; // Skip same exchange

                var buyPrice = priceSnapshot[buyExchange].AskPrice;
                var sellPrice = priceSnapshot[sellExchange].BidPrice;

                // Feature 003 (T021): Fetch orderbooks for volume data (optional)
                var buyOrderbook = _orderbookAggregation.GetOrderbook(buyExchange, tradingPair);
                var sellOrderbook = _orderbookAggregation.GetOrderbook(sellExchange, tradingPair);

                // Note: Orderbooks are optional - we'll still calculate opportunities without them
                // Volume data will fallback to price feed volumes if orderbooks are unavailable
                if (buyOrderbook == null || sellOrderbook == null)
                {
                    _logger.LogDebug("⚠️ {BuyEx}↔{SellEx} - orderbooks not available, will use price feed volumes as fallback", buyExchange, sellExchange);
                }

                var opportunity = CalculateOpportunity(
                    buyExchange,
                    sellExchange,
                    priceSnapshot[buyExchange],
                    priceSnapshot[sellExchange],
                    buyPrice,
                    sellPrice,
                    tradingPair,
                    _spreadThreshold,
                    buyOrderbook,
                    sellOrderbook
                );

                allOpportunities.Add(opportunity);
            }
        }

        if (!allOpportunities.Any())
        {
            return new List<ArbitrageOpportunityDto>();
        }

        // CRITICAL: Validate snapshot is still current
        // If any price has been updated since we captured the snapshot, this comparison is stale
        foreach (var exchange in priceSnapshot.Keys)
        {
            var currentPrice = feed.GetPrice(exchange, tradingPair);
            if (currentPrice != priceSnapshot[exchange])
            {
                _logger.LogWarning("⚠️ Price comparison invalidated - {Exchange} price changed during calculation", exchange);
                return new List<ArbitrageOpportunityDto>();
            }
        }

        // Log all opportunities detected
        _logger.LogInformation("Detected {Count} opportunities for {TradingPair} across {Exchanges} exchanges",
            allOpportunities.Count, tradingPair, exchanges.Count);

        // Emit events for ALL comparisons
        foreach (var opportunity in allOpportunities)
        {
            OnOpportunityDetected?.Invoke(opportunity);
        }

        return await Task.FromResult(allOpportunities);
    }

    private ArbitrageOpportunityDto CalculateOpportunity(
        string buyExchange,
        string sellExchange,
        PriceUpdateDto buyPriceUpdate,
        PriceUpdateDto sellPriceUpdate,
        decimal buyPrice,
        decimal sellPrice,
        string tradingPair,
        decimal spreadThreshold,
        Cryptar.Shared.Models.OrderbookSnapshot? buyOrderbook,
        Cryptar.Shared.Models.OrderbookSnapshot? sellOrderbook)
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

        // Feature 003 (T021): Calculate volume fields with fallback to price feed volumes
        // Priority: Orderbook volumes (most accurate) > Price feed volumes (fallback) > 0 (no data)
        var buyVolumeAvailable = buyOrderbook?.TopAsk?.Volume 
            ?? buyPriceUpdate.AskVolume 
            ?? 0m;
        var sellVolumeAvailable = sellOrderbook?.TopBid?.Volume 
            ?? sellPriceUpdate.BidVolume 
            ?? 0m;
        var maxExecutableVolume = Math.Min(buyVolumeAvailable, sellVolumeAvailable);
        
        // Use orderbook timestamp if available, otherwise use price update timestamp
        var orderbookTimestamp = buyOrderbook?.Timestamp 
            ?? sellOrderbook?.Timestamp 
            ?? buyPriceUpdate.Timestamp;
        
        // NAI Calculations: Estimate liquidity and calculate comprehensive costs
        var liquidityScore = _costCalculation.EstimateLiquidity(buyVolumeAvailable, sellVolumeAvailable);
        var grossSpreadDecimal = spread / 100m; // Convert from percentage to decimal
        var costs = _costCalculation.CalculateCosts(
            grossSpreadDecimal,
            _takerFee,
            _useMakerOrders,
            _notional,
            liquidityScore);
        var naiPercent = _costCalculation.CalculateNaiPercent(grossSpreadDecimal, costs) * 100m; // Convert back to percentage
        
        // Operational readiness checks
        var readiness = _costCalculation.EstimateReadiness(buyExchange, sellExchange, tradingPair, liquidityScore);
        
        // Latency estimation
        var latencyMs = _costCalculation.EstimateLatencyMs(buyExchange, sellExchange);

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
            BuyFeePercent = buyFees.TakerFeePercent,
            SellFeePercent = sellFees.TakerFeePercent,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = viabilityStatus,
            
            // Feature 003 (T021): Volume and orderbook fields
            BuyVolumeAvailable = buyVolumeAvailable,
            SellVolumeAvailable = sellVolumeAvailable,
            MaxExecutableVolume = maxExecutableVolume,
            OrderbookTimestamp = orderbookTimestamp,
            BuyOrderbook = buyOrderbook,
            SellOrderbook = sellOrderbook,
            
            // Enhanced metrics for comprehensive dashboard
            NaiPercent = naiPercent,
            Costs = costs,
            Readiness = readiness,
            LatencyMs = latencyMs,
            LiquidityScore = liquidityScore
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

