namespace Cryptar.Backend.Tests.Unit.Services;

using System;
using System.Threading.Tasks;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for OpportunityDetectionService.
/// Tests spread calculation, threshold detection, fee application, and negative profit scenarios.
/// </summary>
public class OpportunityDetectionServiceTests
{
    private readonly Mock<ILogger<OpportunityDetectionService>> _loggerMock;

    public OpportunityDetectionServiceTests()
    {
        _loggerMock = new Mock<ILogger<OpportunityDetectionService>>();
    }

    [Fact]
    public void Constructor_ShouldInitializeService_WithDefaultThreshold()
    {
        // Arrange & Act
        var service = new OpportunityDetectionService(_loggerMock.Object);

        // Assert
        service.Should().NotBeNull();
        service.SpreadThreshold.Should().Be(0.30m, "default threshold from spec is 0.3%");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldCalculateSpread_Correctly()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m,
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity.Should().NotBeNull();
        // Buy at Kraken ask (50005), sell at Coinbase bid (50500)
        // Spread = ((50500 - 50005) / 50005) * 100 = 0.99%
        opportunity!.SpreadPercent.Should().BeApproximately(0.99m, 0.01m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldApplyFees_FromBothExchanges()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m,
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity.Should().NotBeNull();
        // Spread = 0.99%, Fees = 0.26% (Kraken) + 0.60% (Coinbase) = 0.86%
        // Net profit = 0.99% - 0.86% = 0.13%
        opportunity!.EstimatedProfitPercent.Should().BeApproximately(0.13m, 0.01m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldReturnComparison_EvenWhenLoss()
    {
        // Arrange: Phase 3.7 update - now returns ALL comparisons, even losses
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50050.00m, // 0.09% spread - fees (0.86%) exceed this = Loss
                AskPrice = 50055.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert: Phase 3.7 - all comparisons tracked, including losses
        comparison.Should().NotBeNull("Phase 3.7: all comparisons are tracked");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.Loss, "fees (0.86%) exceed spread (0.09%)");
        comparison.EstimatedProfitPercent.Should().BeNegative("this would be a losing trade");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldDetectKrakenSellCoinbaseBuy()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m, // Higher on Kraken
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m, // Lower on Coinbase
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity.Should().NotBeNull();
        opportunity!.BuyExchange.Should().Be("Coinbase");
        opportunity.SellExchange.Should().Be("Kraken");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldHandleNegativeProfit()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50200.00m, // 0.39% spread
                AskPrice = 50205.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity.Should().NotBeNull("opportunity detected even with negative profit");
        // Spread = 0.39%, Fees = 0.86%, Net = -0.47%
        opportunity!.EstimatedProfitPercent.Should().BeLessThan(0, "net profit is negative after fees");
        opportunity.IsProfitable().Should().BeFalse();
    }

    [Fact]
    public async Task DetectOpportunity_ShouldReturnNull_WhenPriceFeedIncomplete()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = null, // Missing
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity.Should().BeNull("cannot detect opportunity without both prices");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldEmitOpportunityDetectedEvent()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        ArbitrageOpportunityDto? emittedOpportunity = null;
        service.OnOpportunityDetected += (opportunity) => { emittedOpportunity = opportunity; };

        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m,
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        await service.DetectOpportunityAsync(feed);

        // Assert
        emittedOpportunity.Should().NotBeNull("event should be emitted when opportunity detected");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetDetectedAtTimestamp()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var beforeDetection = DateTimeOffset.UtcNow;
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m,
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opportunity = await service.DetectOpportunityAsync(feed);

        // Assert
        opportunity!.DetectedAt.Should().BeOnOrAfter(beforeDetection);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldGenerateUniqueId_ForEachOpportunity()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m,
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var opp1 = await service.DetectOpportunityAsync(feed);
        var opp2 = await service.DetectOpportunityAsync(feed);

        // Assert
        opp1!.Id.Should().NotBe(Guid.Empty);
        opp2!.Id.Should().NotBe(Guid.Empty);
        opp1.Id.Should().NotBe(opp2.Id, "each opportunity should have a unique ID");
    }

    [Fact]
    public void SetSpreadThreshold_ShouldUpdateThreshold()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);

        // Act
        service.SetSpreadThreshold(0.50m);

        // Assert
        service.SpreadThreshold.Should().Be(0.50m);
    }

    [Fact]
    public async Task DetectOpportunity_ShouldRespectCustomThreshold_ForViabilityStatus()
    {
        // Arrange: Phase 3.7 - threshold affects viability status, not whether comparison is returned
        var service = new OpportunityDetectionService(_loggerMock.Object);
        service.SetSpreadThreshold(1.00m); // Higher threshold

        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50455.00m, // 0.90% spread - profitable (0.04% net) but below 1% threshold
                AskPrice = 50460.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert: Phase 3.7 - comparison returned but marked as non-viable
        comparison.Should().NotBeNull("all comparisons are tracked");
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "0.90% spread is profitable but below custom 1% threshold");
        comparison.EstimatedProfitPercent.Should().BePositive("spread exceeds fees");
    }

    #region Phase 3.7: Continuous Stream Enhancement Tests

    [Fact]
    public async Task DetectOpportunity_ShouldReturnComparison_EvenWhenBelowThreshold()
    {
        // Arrange: Phase 3.7 - ALL comparisons tracked, not just viable ones
        // Use custom 2% threshold to create NonViable scenario (profitable but below threshold)
        var service = new OpportunityDetectionService(_loggerMock.Object);
        service.SetSpreadThreshold(2.00m); // Set high threshold
        
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m, // 0.99% spread - profitable (0.13% net) but below 2% threshold
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert
        comparison.Should().NotBeNull("all comparisons should be tracked, not just viable ones");
        comparison!.SpreadPercent.Should().BeApproximately(0.99m, 0.01m, "spread is below threshold");
        comparison.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below 2% threshold");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetViableStatus_WhenSpreadAboveThresholdAndProfitable()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m, // 0.99% spread, profitable after fees
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert
        comparison.Should().NotBeNull();
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.Viable, "spread ≥0.3% with positive profit");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetNonViableStatus_WhenSpreadBelowThresholdButProfitable()
    {
        // Arrange: Use 1.5% threshold to create NonViable scenario
        var service = new OpportunityDetectionService(_loggerMock.Object);
        service.SetSpreadThreshold(1.50m);
        
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m, // 0.99% spread - profitable (0.13% net) but below 1.5% threshold
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert
        comparison.Should().NotBeNull();
        comparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below 1.5% threshold");
        comparison.EstimatedProfitPercent.Should().BePositive("spread exceeds fees");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldSetLossStatus_WhenFeesExceedSpread()
    {
        // Arrange
        var service = new OpportunityDetectionService(_loggerMock.Object);
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50025.00m, // 0.04% spread, fees (0.86%) exceed spread
                AskPrice = 50030.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert
        comparison.Should().NotBeNull("even loss comparisons are tracked");
        comparison!.EstimatedProfitPercent.Should().BeNegative("fees exceed spread");
        comparison.ViabilityStatus.Should().Be(ViabilityStatus.Loss, "negative profit = loss");
    }

    [Fact]
    public async Task DetectOpportunity_ShouldEmitEvent_ForAllComparisons()
    {
        // Arrange: Use 1.5% threshold to create NonViable scenario for event test
        var service = new OpportunityDetectionService(_loggerMock.Object);
        service.SetSpreadThreshold(1.50m);
        
        ArbitrageOpportunityDto? emittedComparison = null;
        service.OnOpportunityDetected += (comparison) => emittedComparison = comparison;

        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50500.00m, // 0.99% spread - NonViable (profitable but below 1.5% threshold)
                AskPrice = 50505.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var comparison = await service.DetectOpportunityAsync(feed);

        // Assert
        comparison.Should().NotBeNull();
        emittedComparison.Should().NotBeNull("event should emit for all comparisons");
        emittedComparison!.ViabilityStatus.Should().Be(ViabilityStatus.NonViable, "profitable but below threshold");
    }

    #endregion
}

