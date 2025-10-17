// Feature 003 (Phase 2 - T018): Slippage-Adjusted Profit Tests (TDD)
// Tests written FIRST - implementation will follow in T019

namespace Cryptar.Backend.Tests.Services;

using System;
using System.Collections.Generic;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// TDD tests for slippage-adjusted profit calculations.
/// Tests the ability to recalculate arbitrage profit for custom trade sizes with slippage.
/// </summary>
public class SlippageCalculationService_ProfitTests
{
    private readonly Mock<ILogger<SlippageCalculationService>> _loggerMock;

    public SlippageCalculationService_ProfitTests()
    {
        _loggerMock = new Mock<ILogger<SlippageCalculationService>>();
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeWithinTopLevel_ShouldHaveNoSlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 5.0m, 58205m, 5.0m);
        var sellOrderbook = CreateOrderbook(58800m, 5.0m, 58805m, 5.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58800m);
        
        var tradeSize = 2.0m; // Within top level (5.0m available)

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.Should().NotBeNull();
        result.ActualBuyPrice.Should().Be(58205m, "because no slippage within top level");
        result.ActualSellPrice.Should().Be(58800m, "because no slippage within top level");
        result.BuySlippageApplied.Should().BeFalse();
        result.SellSlippageApplied.Should().BeFalse();
        result.NetProfitPercent.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeExceedsBuyTopLevel_ShouldApplyBuySlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 1.0m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58210m, Volume = 2.0m }
            });
        
        var sellOrderbook = CreateOrderbook(58300m, 5.0m, 58305m, 5.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 2.0m; // Exceeds buy top level (1.0m), spans to 58210

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.BuySlippageApplied.Should().BeTrue();
        result.ActualBuyPrice.Should().BeGreaterThan(58205m, "because slippage increases buy price");
        result.ActualBuyPrice.Should().Be((1.0m * 58205m + 1.0m * 58210m) / 2.0m);
        result.SellSlippageApplied.Should().BeFalse();
        result.ActualSellPrice.Should().Be(58300m);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeExceedsSellTopLevel_ShouldApplySellSlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 5.0m, 58205m, 5.0m);
        
        var sellOrderbook = CreateOrderbook(
            topBid: 58300m, topBidVolume: 1.0m,
            topAsk: 58305m, topAskVolume: 2.0m,
            bidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58295m, Volume = 2.0m }
            });
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 2.0m; // Exceeds sell top level (1.0m)

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.SellSlippageApplied.Should().BeTrue();
        result.ActualSellPrice.Should().BeLessThan(58300m, "because slippage decreases sell price");
        result.ActualSellPrice.Should().Be((1.0m * 58300m + 1.0m * 58295m) / 2.0m);
        result.BuySlippageApplied.Should().BeFalse();
        result.ActualBuyPrice.Should().Be(58205m);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_BothSidesExceedTopLevel_ShouldApplyDoubleSlippage()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 1.0m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58210m, Volume = 2.0m }
            });
        
        var sellOrderbook = CreateOrderbook(
            topBid: 58300m, topBidVolume: 1.0m,
            topAsk: 58305m, topAskVolume: 2.0m,
            bidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58295m, Volume = 2.0m }
            });
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 2.0m;

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.BuySlippageApplied.Should().BeTrue();
        result.SellSlippageApplied.Should().BeTrue();
        result.ActualBuyPrice.Should().BeGreaterThan(58205m);
        result.ActualSellPrice.Should().BeLessThan(58300m);
        
        // Net profit should be reduced due to double slippage
        var originalSpread = 58300m - 58205m;
        var slippageAdjustedSpread = result.ActualSellPrice - result.ActualBuyPrice;
        slippageAdjustedSpread.Should().BeLessThan(originalSpread);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_ShouldIncludeFees()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 5.0m, 58205m, 5.0m);
        var sellOrderbook = CreateOrderbook(58300m, 5.0m, 58305m, 5.0m);
        
        // Kraken: 0.26% taker, Coinbase: 0.60% taker
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m,
            buyFeePercent: 0.26m,
            sellFeePercent: 0.60m);
        
        var tradeSize = 1.0m;

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        var expectedBuyFee = 58205m * 1.0m * 0.0026m;
        var expectedSellFee = 58300m * 1.0m * 0.0060m;
        
        result.BuyFeeAmount.Should().BeApproximately(expectedBuyFee, 0.01m);
        result.SellFeeAmount.Should().BeApproximately(expectedSellFee, 0.01m);
        result.TotalFees.Should().BeApproximately(expectedBuyFee + expectedSellFee, 0.01m);
        
        // Net profit = (sell - buy) * volume - fees
        var expectedGrossProfit = (58300m - 58205m) * 1.0m;
        var expectedNetProfit = expectedGrossProfit - expectedBuyFee - expectedSellFee;
        result.NetProfitAmount.Should().BeApproximately(expectedNetProfit, 0.01m);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_ExactlyAtTopLevel_ShouldUseTopLevelPrices()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 2.0m, 58205m, 2.0m);
        var sellOrderbook = CreateOrderbook(58300m, 2.0m, 58305m, 2.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 2.0m; // Exactly at top level

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.ActualBuyPrice.Should().Be(58205m);
        result.ActualSellPrice.Should().Be(58300m);
        result.BuySlippageApplied.Should().BeFalse();
        result.SellSlippageApplied.Should().BeFalse();
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_InsufficientLiquidity_ShouldThrowException()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 2.0m, 58205m, 1.0m); // Only 1 BTC available
        var sellOrderbook = CreateOrderbook(58300m, 5.0m, 58305m, 5.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 5.0m; // Exceeds available liquidity

        // Act & Assert
        var act = () => service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);
        
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*insufficient liquidity*");
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_WithSlippage_ShouldReturnLevelsUsed()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(
            topBid: 58200m, topBidVolume: 2.0m,
            topAsk: 58205m, topAskVolume: 0.5m,
            askLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58210m, Volume = 1.0m },
                new OrderbookLevel { Price = 58215m, Volume = 1.0m }
            });
        
        var sellOrderbook = CreateOrderbook(58300m, 5.0m, 58305m, 5.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58300m);
        
        var tradeSize = 2.0m; // Spans 3 levels

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.BuySlippageApplied.Should().BeTrue();
        result.BuyLevelsUsed.Should().Be(3);
        result.SellLevelsUsed.Should().Be(1);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_SmallTradeSize_ShouldStillCalculateCorrectly()
    {
        // Arrange
        var service = new SlippageCalculationService(_loggerMock.Object);
        
        var buyOrderbook = CreateOrderbook(58200m, 5.0m, 58205m, 5.0m);
        var sellOrderbook = CreateOrderbook(58800m, 5.0m, 58805m, 5.0m);
        
        var opportunity = CreateOpportunity(
            buyExchange: "Kraken",
            sellExchange: "Coinbase",
            buyPrice: 58205m,
            sellPrice: 58800m);
        
        var tradeSize = 0.1m; // Small trade

        // Act
        var result = service.CalculateSlippageAdjustedProfit(
            opportunity, buyOrderbook, sellOrderbook, tradeSize);

        // Assert
        result.Should().NotBeNull();
        result.TradeSize.Should().Be(0.1m);
        result.NetProfitAmount.Should().BeGreaterThan(0);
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
            Exchange = "TestExchange",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = topBid, Volume = topBidVolume },
            TopAsk = new OrderbookLevel { Price = topAsk, Volume = topAskVolume },
            BidLevels = bidLevels ?? new List<OrderbookLevel>(),
            AskLevels = askLevels ?? new List<OrderbookLevel>()
        };
    }

    private ArbitrageOpportunityDto CreateOpportunity(
        string buyExchange,
        string sellExchange,
        decimal buyPrice,
        decimal sellPrice,
        decimal buyFeePercent = 0.26m,
        decimal sellFeePercent = 0.60m)
    {
        var spread = ((sellPrice - buyPrice) / buyPrice) * 100m;
        var netProfit = spread - buyFeePercent - sellFeePercent;
        
        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = buyExchange,
            SellExchange = sellExchange,
            TradingPair = "BTC/EUR",
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            SpreadPercent = spread,
            EstimatedProfitPercent = netProfit,
            DetectedAt = DateTimeOffset.UtcNow
        };
    }
}

