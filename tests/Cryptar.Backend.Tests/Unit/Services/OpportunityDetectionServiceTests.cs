namespace Cryptar.Backend.Tests.Unit.Services;

using System;
using System.Threading.Tasks;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for OpportunityDetectionService.
/// Tests spread calculation, threshold detection, fee application, and negative profit scenarios.
/// </summary>
public class OpportunityDetectionServiceTests
{
    private readonly Mock<ILogger<OpportunityDetectionService>> _loggerMock;
    private readonly OrderbookAggregationService _orderbookAggregation;
    private readonly CostCalculationService _costCalculation; // Feature 003 (T021)

    public OpportunityDetectionServiceTests()
    {
        _loggerMock = new Mock<ILogger<OpportunityDetectionService>>();
        
        // Feature 003 (T021): Create real OrderbookAggregationService with pre-populated data
        var orderbookLoggerMock = new Mock<ILogger<OrderbookAggregationService>>();
        _orderbookAggregation = new OrderbookAggregationService(orderbookLoggerMock.Object);
        
        // NAI calculations service
        _costCalculation = new CostCalculationService(NullLogger<CostCalculationService>.Instance);
        
        // Pre-populate with default orderbook snapshots for all exchanges/pairs
        PopulateDefaultOrderbooks();
    }
    
    /// <summary>
    /// Feature 003 (T021): Pre-populate orderbook aggregation service with default data
    /// Note: Using wide spreads (10m volume) to ensure tests don't fail due to orderbook constraints
    /// </summary>
    private void PopulateDefaultOrderbooks()
    {
        var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
        var pairs = new[] { "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD" };
        
        foreach (var exchange in exchanges)
        {
            foreach (var pair in pairs)
            {
                // Use a generic orderbook that should work for most test scenarios
                // TopBid/TopAsk with large volume to avoid insufficient liquidity issues
                _orderbookAggregation.UpdateOrderbook(new Cryptar.Shared.Models.OrderbookSnapshot
                {
                    Exchange = exchange,
                    TradingPair = pair,
                    Timestamp = DateTimeOffset.UtcNow,
                    TopBid = new Cryptar.Shared.Models.OrderbookLevel { Price = 50000m, Volume = 100m },
                    TopAsk = new Cryptar.Shared.Models.OrderbookLevel { Price = 50001m, Volume = 100m },
                    BidLevels = new System.Collections.Generic.List<Cryptar.Shared.Models.OrderbookLevel>(),
                    AskLevels = new System.Collections.Generic.List<Cryptar.Shared.Models.OrderbookLevel>()
                });
            }
        }
    }

    /// <summary>
    /// Helper method to create a PriceFeed with test data using the new Feature 002 API
    /// </summary>
    private static PriceFeed CreateTestFeed(string tradingPair, decimal krakenBid, decimal krakenAsk, decimal coinbaseBid, decimal coinbaseAsk)
    {
        var feed = new PriceFeed();
        var now = DateTimeOffset.UtcNow;

        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = tradingPair,
            BidPrice = krakenBid,
            AskPrice = krakenAsk,
            Timestamp = now
        });

        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = tradingPair,
            BidPrice = coinbaseBid,
            AskPrice = coinbaseAsk,
            Timestamp = now
        });

        return feed;
    }

    /// <summary>
    /// Helper method to create a PriceFeed with only Kraken price
    /// </summary>
    private static PriceFeed CreateTestFeedKrakenOnly(string tradingPair, decimal krakenBid, decimal krakenAsk)
    {
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = tradingPair,
            BidPrice = krakenBid,
            AskPrice = krakenAsk,
            Timestamp = DateTimeOffset.UtcNow
        });

        return feed;
    }

    [Fact]
    public void Constructor_ShouldInitializeService_WithDefaultThreshold()
    {
        // Arrange & Act
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);

        // Assert
        service.Should().NotBeNull();
        service.SpreadThreshold.Should().Be(0.30m, "default threshold from spec is 0.3%");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldCalculateSpread_Correctly()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeNull().And.NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity
        var opportunity = opportunities.FirstOrDefault(c => c.SpreadPercent > 0);
        opportunity.Should().NotBeNull("should have at least one positive spread opportunity");
        // Buy at Kraken ask (50005), sell at Coinbase bid (50500)
        // Spread = ((50500 - 50005) / 50005) * 100 = 0.99%
        opportunity!.SpreadPercent.Should().BeApproximately(0.99m, 0.01m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldApplyFees_FromBothExchanges()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeNull().And.NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity
        var opportunity = opportunities.FirstOrDefault(c => c.SpreadPercent > 0);
        opportunity.Should().NotBeNull("should have at least one positive spread opportunity");
        // Spread = 0.99%, Fees = 0.26% (Kraken) + 0.60% (Coinbase) = 0.86%
        // Net profit = 0.99% - 0.86% = 0.13%
        opportunity!.EstimatedProfitPercent.Should().BeApproximately(0.13m, 0.01m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldReturnComparison_EvenWhenLoss()
    {
        // Arrange: Phase 3.7 update - now returns ALL comparisons, even losses
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50050.00m, 50055.00m); // 0.09% spread - fees (0.86%) exceed this = Loss

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert: Phase 3.7 - all comparisons tracked, including losses
        comparisons.Should().NotBeNull("Phase 3.7: all comparisons are tracked").And.NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity (though it's still a loss after fees)
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.Loss, "fees (0.86%) exceed spread (0.09%)");
        comparison.EstimatedProfitPercent.Should().BeNegative("this would be a losing trade");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldDetectKrakenSellCoinbaseBuy()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50500.00m, 50505.00m, 50000.00m, 50005.00m); // Kraken higher, Coinbase lower

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeNull().And.NotBeEmpty();
        var opportunity = opportunities.First();
        opportunity.BuyExchange.Should().Be("Coinbase");
        opportunity.SellExchange.Should().Be("Kraken");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldHandleNegativeProfit()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50200.00m, 50205.00m); // 0.39% spread

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeNull("opportunity detected even with negative profit").And.NotBeEmpty();
        var opportunity = opportunities.First();
        // Spread = 0.39%, Fees = 0.86%, Net = -0.47%
        opportunity.EstimatedProfitPercent.Should().BeLessThan(0, "net profit is negative after fees");
        opportunity.IsProfitable().Should().BeFalse();
    }

    [Fact]
    public async Task DetectOpportunity_ShouldReturnNull_WhenPriceFeedIncomplete()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeedKrakenOnly("BTC/EUR", 50000.00m, 50005.00m); // Coinbase missing

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().BeEmpty("cannot detect opportunity without both prices");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldEmitOpportunityDetectedEvent()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        ArbitrageOpportunityDto? emittedOpportunity = null;
        service.OnOpportunityDetected += (opportunity) => { emittedOpportunity = opportunity; };

        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        await service.DetectOpportunityAsync(feed);

        // Assert
        emittedOpportunity.Should().NotBeNull("event should be emitted when opportunity detected");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetDetectedAtTimestamp()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var beforeDetection = DateTimeOffset.UtcNow;
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeEmpty();
        opportunities.First().DetectedAt.Should().BeOnOrAfter(beforeDetection);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldGenerateUniqueId_ForEachOpportunity()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        var opps1 = await service.DetectOpportunityAsync(feed);
        var opps2 = await service.DetectOpportunityAsync(feed);

        // Assert
        opps1.Should().NotBeEmpty();
        opps2.Should().NotBeEmpty();
        var opp1 = opps1.First();
        var opp2 = opps2.First();
        opp1.Id.Should().NotBe(Guid.Empty);
        opp2.Id.Should().NotBe(Guid.Empty);
        opp1.Id.Should().NotBe(opp2.Id, "each opportunity should have a unique ID");
    }

    [Fact]
    public void SetSpreadThreshold_ShouldUpdateThreshold()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);

        // Act
        service.SetSpreadThreshold(0.50m);

        // Assert
        service.SpreadThreshold.Should().Be(0.50m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldRespectCustomThreshold_ForViabilityStatus()
    {
        // Arrange: Phase 3.7 - threshold affects viability status, not whether comparison is returned
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        service.SetSpreadThreshold(1.00m); // Higher threshold

        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50455.00m, 50460.00m); // 0.90% spread - profitable (0.04% net) but below 1% threshold

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert: Phase 3.7 - comparison returned but marked as non-viable
        comparisons.Should().NotBeEmpty("all comparisons are tracked");
        // Feature 002: Filter for the positive spread opportunity
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "0.90% spread is profitable but below custom 1% threshold");
        comparison.EstimatedProfitPercent.Should().BePositive("spread exceeds fees");
    }

    #region Phase 3.7: Continuous Stream Enhancement Tests

    [Fact]
    public async Task DetectOpportunity_ShouldReturnComparison_EvenWhenBelowThreshold()
    {
        // Arrange: Phase 3.7 - ALL comparisons tracked, not just viable ones
        // Use custom 2% threshold to create NonViable scenario (profitable but below threshold)
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        service.SetSpreadThreshold(2.00m); // Set high threshold
        
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m); // 0.99% spread - profitable (0.13% net) but below 2% threshold

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert
        comparisons.Should().NotBeEmpty("all comparisons should be tracked, not just viable ones");
        // Feature 002: Service returns all N×N opportunities, filter for the positive spread (Kraken→Coinbase)
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.SpreadPercent.Should().BeApproximately(0.99m, 0.01m, "spread is below threshold");
        comparison.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below 2% threshold");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetViableStatus_WhenSpreadAboveThresholdAndProfitable()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m); // 0.99% spread, profitable after fees

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert
        comparisons.Should().NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.Viable, "spread ≥0.3% with positive profit");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetNonViableStatus_WhenSpreadBelowThresholdButProfitable()
    {
        // Arrange: Use 1.5% threshold to create NonViable scenario
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        service.SetSpreadThreshold(1.50m);
        
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m); // 0.99% spread - profitable (0.13% net) but below 1.5% threshold

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert
        comparisons.Should().NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below 1.5% threshold");
        comparison.EstimatedProfitPercent.Should().BePositive("spread exceeds fees");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetLossStatus_WhenFeesExceedSpread()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50025.00m, 50030.00m); // 0.04% spread, fees (0.86%) exceed spread

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert
        comparisons.Should().NotBeEmpty("even loss comparisons are tracked");
        // Feature 002: Filter for the positive spread opportunity (though it's still a loss after fees)
        var comparison = comparisons.FirstOrDefault(c => c.SpreadPercent > 0);
        comparison.Should().NotBeNull("should have at least one positive spread opportunity");
        comparison!.EstimatedProfitPercent.Should().BeNegative("fees exceed spread");
        comparison.ViabilityStatus.Should().Be(ViabilityStatus.Loss, "negative profit = loss");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldEmitEvent_ForAllComparisons()
    {
        // Arrange: Use 1.5% threshold to create NonViable scenario for event test
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        service.SetSpreadThreshold(1.50m);
        
        ArbitrageOpportunityDto? emittedComparison = null;
        service.OnOpportunityDetected += (comparison) => emittedComparison = comparison;

        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m); // 0.99% spread - NonViable (profitable but below 1.5% threshold)

        // Act
        var comparisons = await service.DetectOpportunityAsync(feed);

        // Assert
        comparisons.Should().NotBeEmpty();
        emittedComparison.Should().NotBeNull("event should emit for all comparisons");
        emittedComparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below threshold");
    }

    #endregion

    #region Feature 002: Multi-Exchange N×N Opportunity Detection Tests

    [Fact]
    public async Task DetectOpportunity_ShouldCalculateOpportunity_ForKrakenBitvavoCombo()
    {
        // Arrange - Feature 002: Test Kraken↔Bitvavo combination
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = new PriceFeed();
        
        // Kraken: lower ask
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        
        // Bitvavo: higher bid
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 50450.00m,
            AskPrice = 50455.00m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeEmpty();
        var opportunity = opportunities.First(o => o.BuyExchange == "Kraken" && o.SellExchange == "Bitvavo");
        opportunity.Should().NotBeNull();
        opportunity.BuyExchange.Should().Be("Kraken");
        opportunity.SellExchange.Should().Be("Bitvavo");
        opportunity.ExchangeCombinationId.Should().Be("Bitvavo↔Kraken", "should be alphabetically sorted");
        opportunity.SpreadPercent.Should().BeApproximately(0.89m, 0.01m); // (50450 - 50005) / 50005 * 100
    }

    [Fact]
    public async Task DetectOpportunity_ShouldCalculateOpportunity_ForCoinbaseBitvavoCombo()
    {
        // Arrange - Feature 002: Test Coinbase↔Bitvavo combination
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = new PriceFeed();
        
        // Coinbase: lower ask
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "ETH/USD",
            BidPrice = 3000.00m,
            AskPrice = 3005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        
        // Bitvavo: higher bid
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "ETH/USD",
            BidPrice = 3045.00m,
            AskPrice = 3050.00m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeEmpty();
        var opportunity = opportunities.First(o => o.BuyExchange == "Coinbase" && o.SellExchange == "Bitvavo");
        opportunity.Should().NotBeNull();
        opportunity.BuyExchange.Should().Be("Coinbase");
        opportunity.SellExchange.Should().Be("Bitvavo");
        opportunity.TradingPair.Should().Be("ETH/USD", "should track trading pair");
        opportunity.ExchangeCombinationId.Should().Be("Bitvavo↔Coinbase");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSelectBestOpportunity_AcrossAllExchanges()
    {
        // Arrange - Feature 002: With 3 exchanges, find best among 3 combinations
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = new PriceFeed();
        
        // Kraken: medium price
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50100.00m,
            AskPrice = 50105.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        
        // Coinbase: highest price (best to sell here)
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50500.00m, // Best bid
            AskPrice = 50505.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        
        // Bitvavo: lowest price (best to buy here)
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 49900.00m,
            AskPrice = 49905.00m, // Best ask
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert - Best opportunity: Buy at Bitvavo (49905), Sell at Coinbase (50500)
        opportunities.Should().NotBeEmpty();
        var opportunity = opportunities.OrderByDescending(o => o.SpreadPercent).First(); // Get best (highest spread)
        opportunity.BuyExchange.Should().Be("Bitvavo", "lowest ask price");
        opportunity.SellExchange.Should().Be("Coinbase", "highest bid price");
        opportunity.ExchangeCombinationId.Should().Be("Bitvavo↔Coinbase");
        opportunity.SpreadPercent.Should().BeApproximately(1.19m, 0.01m); // (50500 - 49905) / 49905 * 100
    }

    [Fact]
    public async Task DetectOpportunity_ShouldPopulateExchangeCombinationId_Correctly()
    {
        // Arrange - Feature 002: Verify ExchangeCombinationId is always alphabetically sorted
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeEmpty();
        var opportunity = opportunities.First();
        opportunity.ExchangeCombinationId.Should().NotBeNullOrEmpty();
        
        // Should be alphabetically sorted regardless of buy/sell direction
        var parts = opportunity.ExchangeCombinationId.Split('↔');
        parts.Should().HaveCount(2);
        string.Compare(parts[0], parts[1], StringComparison.Ordinal).Should().BeLessThan(0, "should be alphabetically sorted");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldReturnNull_WhenOnlyOneExchangeHasPrices()
    {
        // Arrange - Feature 002: Need at least 2 exchanges for opportunity
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        var feed = new PriceFeed();
        
        // Only Bitvavo has prices
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().BeEmpty("need at least 2 exchanges for arbitrage");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldHandleMultipleTradingPairs()
    {
        // Arrange - Feature 002: Verify each pair is processed independently
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        
        // Feed with BTC/EUR
        var btcFeed = CreateTestFeed("BTC/EUR", 50000.00m, 50005.00m, 50500.00m, 50505.00m);
        
        // Feed with ETH/USD (will be tested separately)
        var ethFeed = new PriceFeed();
        ethFeed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "ETH/USD",
            BidPrice = 3000.00m,
            AskPrice = 3005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        ethFeed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "ETH/USD",
            BidPrice = 3050.00m,
            AskPrice = 3055.00m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var btcOpp = await service.DetectOpportunityAsync(btcFeed);
        var ethOpp = await service.DetectOpportunityAsync(ethFeed);

        // Assert - Both pairs should have independent opportunities
        btcOpp.Should().NotBeEmpty();
        btcOpp.First().TradingPair.Should().Be("BTC/EUR");
        
        ethOpp.Should().NotBeEmpty();
        ethOpp.First().TradingPair.Should().Be("ETH/USD");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldCalculateViabilityStatus_ForAllCombinations()
    {
        // Arrange - Feature 002: Viability status applies to best opportunity found
        var service = new OpportunityDetectionService(_loggerMock.Object, _orderbookAggregation, _costCalculation);
        service.SetSpreadThreshold(0.50m); // 0.5% threshold
        
        var feed = new PriceFeed();
        
        // Kraken↔Coinbase: 0.99% spread (Viable)
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000.00m, AskPrice = 50005.00m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50500.00m, AskPrice = 50505.00m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var opportunities = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunities.Should().NotBeEmpty();
        // Feature 002: Filter for the positive spread opportunity
        var opportunity = opportunities.FirstOrDefault(c => c.SpreadPercent > 0);
        opportunity.Should().NotBeNull("should have at least one positive spread opportunity");
        opportunity!.SpreadPercent.Should().BeApproximately(0.99m, 0.01m);
        opportunity.ViabilityStatus.Should().Be(ViabilityStatus.Viable, "spread above 0.5% threshold and profitable");
    }

    #endregion
}

