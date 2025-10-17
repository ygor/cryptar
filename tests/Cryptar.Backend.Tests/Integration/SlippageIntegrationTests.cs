// Feature 003 (Phase 7 - T035): Slippage Calculation Integration Tests
// Tests slippage-adjusted profit with real-world orderbook scenarios

namespace Cryptar.Backend.Tests.Integration;

using System;
using System.Collections.Generic;
using System.Linq;
using Cryptar.Backend.Services;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

/// <summary>
/// Integration tests for slippage calculation.
/// Tests realistic orderbook scenarios and verifies accurate slippage calculations.
/// </summary>
public class SlippageIntegrationTests
{
    private readonly SlippageCalculationService _slippageService;

    public SlippageIntegrationTests()
    {
        _slippageService = new SlippageCalculationService(NullLogger<SlippageCalculationService>.Instance);
    }

    [Fact]
    public void SmallTradeSize_WithinTopLevel_ShouldHaveNoSlippage()
    {
        // Arrange: User wants to buy 0.5 BTC, top ask has 1.5 BTC available
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 0.5m;

        // Act
        var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

        // Assert
        result.WeightedAveragePrice.Should().Be(orderbook.TopAsk.Price); // No slippage
        result.LevelsUsed.Should().Be(1);
        result.ExecutableVolume.Should().Be(tradeSize);
    }

    [Fact]
    public void LargeTradeSize_SpansThreeLevels_ShouldHaveSlippage()
    {
        // Arrange: User wants to buy 3 BTC, needs to go through multiple levels
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 3.0m;

        // Act
        var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

        // Assert
        result.WeightedAveragePrice.Should().BeGreaterThan(orderbook.TopAsk.Price); // Slippage occurred
        result.LevelsUsed.Should().BeGreaterThan(1);
        result.ExecutableVolume.Should().Be(tradeSize);

        // Verify weighted average is between first and third level prices
        var level3Price = orderbook.AskLevels[1].Price; // Second additional level (third total)
        result.WeightedAveragePrice.Should().BeInRange(orderbook.TopAsk.Price, level3Price);
    }

    [Fact]
    public void BuySlippage_WithinTopLevel_ShouldMatchTopPrice()
    {
        // Arrange
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 0.5m;

        // Act
        var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

        // Calculate expected values
        var expectedAmount = orderbook.TopAsk.Price * tradeSize;

        // Assert
        result.WeightedAveragePrice.Should().Be(orderbook.TopAsk.Price);
        result.TotalAmount.Should().BeApproximately(expectedAmount, 0.01m);
        result.ExecutableVolume.Should().Be(tradeSize);
    }

    [Fact]
    public void SellSlippage_AcrossMultipleLevels_ShouldHaveLowerPrice()
    {
        // Arrange: Selling 3 BTC (needs multiple bid levels)
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 3.0m;

        // Act
        var result = _slippageService.CalculateSellSlippage(orderbook, tradeSize);

        // Assert
        result.WeightedAveragePrice.Should().BeLessThan(orderbook.TopBid.Price); // Slippage lowers sell price
        result.LevelsUsed.Should().BeGreaterThan(1);
        result.ExecutableVolume.Should().Be(tradeSize);
    }

    [Fact]
    public void MultipleTradeSize_ShouldProduceConsistentResults()
    {
        // Arrange: Test multiple scenarios to ensure consistent calculations
        var orderbook = CreateRealWorldOrderbook();
        var testSizes = new[] { 0.1m, 0.5m, 1.0m, 2.0m, 3.0m, 5.0m };

        foreach (var tradeSize in testSizes)
        {
            // Act
            var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

            // Assert: Basic sanity checks
            result.WeightedAveragePrice.Should().BeGreaterThanOrEqualTo(orderbook.TopAsk.Price,
                $"Trade size {tradeSize} should never have price below top ask");

            result.ExecutableVolume.Should().BeLessThanOrEqualTo(tradeSize,
                $"Trade size {tradeSize} should not fill more than requested");

            result.LevelsUsed.Should().BeGreaterThan(0,
                $"Trade size {tradeSize} should use at least one level");

            result.LevelsUsed.Should().BeLessThanOrEqualTo(1 + orderbook.AskLevels.Count,
                $"Trade size {tradeSize} cannot use more levels than available");
        }
    }

    [Fact]
    public void SlippageIndicator_WithMultipleLevels_ShouldShowCorrectMetadata()
    {
        // Arrange
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 3.0m;

        // Act
        var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

        // Assert: Metadata for SlippageIndicator component
        result.LevelsUsed.Should().BeGreaterThan(1); // Triggers slippage indicator
        result.LevelsUsed.Should().BeLessThanOrEqualTo(5); // Within max depth

        // Calculate slippage percentage for UI
        var slippagePercent = ((result.WeightedAveragePrice - orderbook.TopAsk.Price) / orderbook.TopAsk.Price) * 100;
        slippagePercent.Should().BeGreaterThan(0);
        slippagePercent.Should().BeLessThan(1.0m); // Reasonable slippage for adjacent levels
    }

    [Fact]
    public void ExcessiveTradeSize_ExceedingAvailableVolume_ShouldFillPartially()
    {
        // Arrange: User wants 100 BTC, but only ~7 BTC available across all levels
        var orderbook = CreateRealWorldOrderbook();
        decimal tradeSize = 100.0m;
        var totalAvailable = orderbook.GetTotalAskVolume();

        // Act
        var result = _slippageService.CalculateBuySlippage(orderbook, tradeSize);

        // Assert
        result.ExecutableVolume.Should().Be(totalAvailable); // Capped at available
        result.ExecutableVolume.Should().BeLessThan(tradeSize); // Partial fill
        result.LevelsUsed.Should().Be(1 + orderbook.AskLevels.Count); // Used all levels
    }

    // Helper method: Creates a realistic Kraken orderbook snapshot
    private OrderbookSnapshot CreateRealWorldOrderbook()
    {
        return new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            AskLevels = new List<OrderbookLevel>
            {
                new() { Price = 58201.00m, Volume = 0.8m },
                new() { Price = 58202.00m, Volume = 2.1m },
                new() { Price = 58203.00m, Volume = 0.5m },
                new() { Price = 58204.00m, Volume = 1.2m }
            },
            BidLevels = new List<OrderbookLevel>
            {
                new() { Price = 58198.00m, Volume = 1.1m },
                new() { Price = 58197.00m, Volume = 0.7m },
                new() { Price = 58196.00m, Volume = 1.8m },
                new() { Price = 58195.00m, Volume = 0.9m }
            }
        };
    }
}

