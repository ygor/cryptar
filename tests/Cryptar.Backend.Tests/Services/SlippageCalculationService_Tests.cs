// Feature 003 (Phase 2 - T016): SlippageCalculationService Tests (TDD)
// Tests written FIRST - implementation will follow in T017

namespace Cryptar.Backend.Tests.Services;

using System;
using System.Collections.Generic;
using Cryptar.Backend.Services;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// TDD tests for SlippageCalculationService.
/// These tests define the expected slippage calculation behavior BEFORE implementation.
/// </summary>
public class SlippageCalculationService_Tests
{
    private readonly Mock<ILogger<SlippageCalculationService>> _loggerMock;

    public SlippageCalculationService_Tests()
    {
        _loggerMock = new Mock<ILogger<SlippageCalculationService>>();
    }

    [Fact]
    public void CalculateBuySlippage_WithinTopLevel_ShouldHaveNoSlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 2.0m);
        var tradeVolume = 1.5m; // Within top level

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        result.Should().NotBeNull();
        result.WeightedAveragePrice.Should().Be(58205m, "because all volume filled at top level");
        result.TotalAmount.Should().Be(58205m * 1.5m);
        result.LevelsUsed.Should().Be(1);
        result.InsufficientLiquidity.Should().BeFalse();
        result.ExecutableVolume.Should().Be(1.5m);
        result.SlippagePercent.Should().Be(0m);
    }

    [Fact]
    public void CalculateBuySlippage_SpanningTwoLevels_ShouldCalculateWeightedAverage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 1.0m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58205m, Volume = 1.0m }, // Top (repeated for consistency)
                new OrderbookLevel { Price = 58210m, Volume = 1.5m }
            });
        var tradeVolume = 2.0m; // Spans 2 levels: 1.0 @ 58205 + 1.0 @ 58210

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        var expectedWeightedAvg = (1.0m * 58205m + 1.0m * 58210m) / 2.0m; // = 58207.5
        result.WeightedAveragePrice.Should().Be(expectedWeightedAvg);
        result.TotalAmount.Should().Be(1.0m * 58205m + 1.0m * 58210m);
        result.LevelsUsed.Should().Be(2);
        result.InsufficientLiquidity.Should().BeFalse();
        result.ExecutableVolume.Should().Be(2.0m);
        
        var expectedSlippage = ((expectedWeightedAvg - 58205m) / 58205m) * 100m;
        result.SlippagePercent.Should().BeApproximately(expectedSlippage, 0.01m);
    }

    [Fact]
    public void CalculateBuySlippage_SpanningThreeLevels_ShouldCalculateWeightedAverage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 0.5m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58205m, Volume = 0.5m },
                new OrderbookLevel { Price = 58210m, Volume = 1.0m },
                new OrderbookLevel { Price = 58215m, Volume = 1.0m }
            });
        var tradeVolume = 2.0m; // Spans 3 levels: 0.5 @ 58205 + 1.0 @ 58210 + 0.5 @ 58215

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        var expectedWeightedAvg = (0.5m * 58205m + 1.0m * 58210m + 0.5m * 58215m) / 2.0m;
        result.WeightedAveragePrice.Should().Be(expectedWeightedAvg);
        result.LevelsUsed.Should().Be(3);
        result.InsufficientLiquidity.Should().BeFalse();
    }

    [Fact]
    public void CalculateBuySlippage_ExceedingAvailableLiquidity_ShouldFlagInsufficientLiquidity()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 1.0m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58205m, Volume = 1.0m },
                new OrderbookLevel { Price = 58210m, Volume = 0.5m }
            });
        var tradeVolume = 5.0m; // Exceeds available 1.5m

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        result.InsufficientLiquidity.Should().BeTrue();
        result.ExecutableVolume.Should().Be(1.5m, "because only 1.5 BTC available");
        result.LevelsUsed.Should().Be(2, "because all available levels used");
        result.WeightedAveragePrice.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CalculateSellSlippage_WithinTopLevel_ShouldHaveNoSlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 2.0m);
        var tradeVolume = 1.5m; // Within top level

        // Act
        var result = service.CalculateSellSlippage(orderbook, tradeVolume);

        // Assert
        result.Should().NotBeNull();
        result.WeightedAveragePrice.Should().Be(58200m, "because all volume filled at top level");
        result.TotalAmount.Should().Be(58200m * 1.5m);
        result.LevelsUsed.Should().Be(1);
        result.InsufficientLiquidity.Should().BeFalse();
        result.ExecutableVolume.Should().Be(1.5m);
        result.SlippagePercent.Should().Be(0m);
    }

    [Fact]
    public void CalculateSellSlippage_SpanningTwoLevels_ShouldCalculateWeightedAverage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 1.0m,
            topAsk: 58205m, topAskVolume: 2.0m,
            bidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58200m, Volume = 1.0m },
                new OrderbookLevel { Price = 58195m, Volume = 1.5m }
            });
        var tradeVolume = 2.0m; // Spans 2 levels: 1.0 @ 58200 + 1.0 @ 58195

        // Act
        var result = service.CalculateSellSlippage(orderbook, tradeVolume);

        // Assert
        var expectedWeightedAvg = (1.0m * 58200m + 1.0m * 58195m) / 2.0m; // = 58197.5
        result.WeightedAveragePrice.Should().Be(expectedWeightedAvg);
        result.TotalAmount.Should().Be(1.0m * 58200m + 1.0m * 58195m);
        result.LevelsUsed.Should().Be(2);
        result.InsufficientLiquidity.Should().BeFalse();
        
        var expectedSlippage = ((58200m - expectedWeightedAvg) / 58200m) * 100m;
        result.SlippagePercent.Should().BeApproximately(expectedSlippage, 0.01m);
    }

    [Fact]
    public void CalculateSellSlippage_ExceedingAvailableLiquidity_ShouldFlagInsufficientLiquidity()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 1.0m,
            topAsk: 58205m, topAskVolume: 2.0m,
            bidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58200m, Volume = 1.0m },
                new OrderbookLevel { Price = 58195m, Volume = 0.5m }
            });
        var tradeVolume = 5.0m; // Exceeds available 1.5m

        // Act
        var result = service.CalculateSellSlippage(orderbook, tradeVolume);

        // Assert
        result.InsufficientLiquidity.Should().BeTrue();
        result.ExecutableVolume.Should().Be(1.5m);
        result.LevelsUsed.Should().Be(2);
    }

    [Fact]
    public void CalculateBuySlippage_WithEmptyOrderbook_ShouldThrowException()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var emptyOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = 0m, Volume = 0m },
            TopAsk = new OrderbookLevel { Price = 0m, Volume = 0m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        // Act & Assert
        var act = () => service.CalculateBuySlippage(emptyOrderbook, 1.0m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*empty*");
    }

    [Fact]
    public void CalculateSellSlippage_WithEmptyOrderbook_ShouldThrowException()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var emptyOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = 0m, Volume = 0m },
            TopAsk = new OrderbookLevel { Price = 0m, Volume = 0m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        // Act & Assert
        var act = () => service.CalculateSellSlippage(emptyOrderbook, 1.0m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*empty*");
    }

    [Fact]
    public void CalculateBuySlippage_WithZeroVolume_ShouldThrowException()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(58200m, 2.0m, 58205m, 2.0m);

        // Act & Assert
        var act = () => service.CalculateBuySlippage(orderbook, 0m);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*volume*");
    }

    [Fact]
    public void CalculateBuySlippage_WithNegativeVolume_ShouldThrowException()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(58200m, 2.0m, 58205m, 2.0m);

        // Act & Assert
        var act = () => service.CalculateBuySlippage(orderbook, -1.0m);
        act.Should().Throw<ArgumentException>()
            .WithMessage("*volume*");
    }

    [Fact]
    public void CalculateBuySlippage_WithZeroVolumeLevels_ShouldSkipThem()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 1.0m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58205m, Volume = 1.0m },
                new OrderbookLevel { Price = 58210m, Volume = 0m }, // Zero volume - should skip
                new OrderbookLevel { Price = 58215m, Volume = 1.0m }
            });
        var tradeVolume = 1.5m;

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        // Should use 1.0 @ 58205 + 0.5 @ 58215 (skipping the zero volume level)
        var expectedWeightedAvg = (1.0m * 58205m + 0.5m * 58215m) / 1.5m;
        result.WeightedAveragePrice.Should().Be(expectedWeightedAvg);
        result.LevelsUsed.Should().Be(2, "because zero-volume level should be skipped");
    }

    [Fact]
    public void CalculateBuySlippage_ExactlyAtTopLevel_ShouldUseExactlyOneLevel()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 2.0m);
        var tradeVolume = 2.0m; // Exactly at top level

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        result.WeightedAveragePrice.Should().Be(58205m);
        result.LevelsUsed.Should().Be(1);
        result.InsufficientLiquidity.Should().BeFalse();
        result.ExecutableVolume.Should().Be(2.0m);
    }

    [Fact]
    public void WeightedAverageCalculation_ShouldBeAccurateTo4DecimalPlaces()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        var orderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205.1234m, topAskVolume: 0.3333m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58205.1234m, Volume = 0.3333m },
                new OrderbookLevel { Price = 58210.5678m, Volume = 0.6667m }
            });
        var tradeVolume = 1.0m;

        // Act
        var result = service.CalculateBuySlippage(orderbook, tradeVolume);

        // Assert
        var expectedWeightedAvg = (0.3333m * 58205.1234m + 0.6667m * 58210.5678m) / 1.0m;
        result.WeightedAveragePrice.Should().BeApproximately(expectedWeightedAvg, 0.0001m);
    }

    // ==================== Helper Methods ====================

    private OrderbookSnapshot CreateOrderbook(
        decimal topBid, 
        decimal topBidVolume, 
        decimal topAsk, 
        decimal topAskVolume,
        List<OrderbookLevel>? bidLevels = null,
        List<OrderbookLevel>? askLevels = null)
    {
        return new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = topBid, Volume = topBidVolume },
            TopAsk = new OrderbookLevel { Price = topAsk, Volume = topAskVolume },
            BidLevels = bidLevels ?? new List<OrderbookLevel>(),
            AskLevels = askLevels ?? new List<OrderbookLevel>()
        };
    }
}

