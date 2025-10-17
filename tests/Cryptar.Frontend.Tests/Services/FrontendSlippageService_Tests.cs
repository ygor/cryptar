// Feature 003 (Phase 4 - T023): FrontendSlippageService Tests (TDD)
// Frontend mirror of backend slippage calculation for real-time UI updates

namespace Cryptar.Frontend.Tests.Services;

using System;
using System.Collections.Generic;
using Cryptar.Frontend.Services;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;
using FluentAssertions;
using Xunit;

/// <summary>
/// Tests for FrontendSlippageService - mirrors backend T018 tests.
/// Ensures frontend calculations match backend to 4 decimal places.
/// </summary>
public class FrontendSlippageService_Tests
{
    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeWithinTopLevel_ShouldHaveNoSlippage()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 5.0m,
            sellTopBidVolume: 5.0m);
        
        var tradeSize = 2.0m; // Within top level

        // Act
        var result = service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);

        // Assert
        result.Should().NotBeNull();
        result.ActualBuyPrice.Should().Be(58205m);
        result.ActualSellPrice.Should().Be(58800m);
        result.BuySlippageApplied.Should().BeFalse();
        result.SellSlippageApplied.Should().BeFalse();
        result.NetProfitPercent.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeExceedsBuyTopLevel_ShouldApplyBuySlippage()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 1.0m,
            sellTopBidVolume: 5.0m,
            buyAdditionalAskLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58210m, Volume = 2.0m }
            });
        
        var tradeSize = 2.0m; // Exceeds buy top level

        // Act
        var result = service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);

        // Assert
        result.BuySlippageApplied.Should().BeTrue();
        result.ActualBuyPrice.Should().BeGreaterThan(58205m);
        result.ActualBuyPrice.Should().Be((1.0m * 58205m + 1.0m * 58210m) / 2.0m);
        result.SellSlippageApplied.Should().BeFalse();
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_TradeSizeExceedsSellTopLevel_ShouldApplySellSlippage()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 5.0m,
            sellTopBidVolume: 1.0m,
            sellAdditionalBidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58795m, Volume = 2.0m }
            });
        
        var tradeSize = 2.0m; // Exceeds sell top level

        // Act
        var result = service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);

        // Assert
        result.SellSlippageApplied.Should().BeTrue();
        result.ActualSellPrice.Should().BeLessThan(58800m);
        result.ActualSellPrice.Should().Be((1.0m * 58800m + 1.0m * 58795m) / 2.0m);
        result.BuySlippageApplied.Should().BeFalse();
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_BothSidesExceedTopLevel_ShouldApplyDoubleSlippage()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 1.0m,
            sellTopBidVolume: 1.0m,
            buyAdditionalAskLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58210m, Volume = 2.0m }
            },
            sellAdditionalBidLevels: new List<OrderbookLevel>
            {
                new OrderbookLevel { Price = 58795m, Volume = 2.0m }
            });
        
        var tradeSize = 2.0m;

        // Act
        var result = service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);

        // Assert
        result.BuySlippageApplied.Should().BeTrue();
        result.SellSlippageApplied.Should().BeTrue();
        result.ActualBuyPrice.Should().BeGreaterThan(58205m);
        result.ActualSellPrice.Should().BeLessThan(58800m);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_ShouldIncludeFees()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 5.0m,
            sellTopBidVolume: 5.0m);
        
        var tradeSize = 1.0m;

        // Act
        var result = service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);

        // Assert
        var expectedBuyFee = 58205m * 1.0m * 0.0026m; // 0.26%
        var expectedSellFee = 58800m * 1.0m * 0.0060m; // 0.60%
        
        result.BuyFeeAmount.Should().BeApproximately(expectedBuyFee, 0.01m);
        result.SellFeeAmount.Should().BeApproximately(expectedSellFee, 0.01m);
        result.TotalFees.Should().BeApproximately(expectedBuyFee + expectedSellFee, 0.01m);
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_WithMissingOrderbooks_ShouldThrowException()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 58205m,
            SellPrice = 58800m,
            BuyOrderbook = null, // Missing orderbook
            SellOrderbook = null
        };

        // Act & Assert
        var act = () => service.CalculateSlippageAdjustedProfit(opportunity, 1.0m);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*orderbook*");
    }

    [Fact]
    public void CalculateSlippageAdjustedProfit_WithInsufficientLiquidity_ShouldThrowException()
    {
        // Arrange
        var service = new FrontendSlippageService();
        
        var opportunity = CreateOpportunityWithOrderbooks(
            buyPrice: 58205m,
            sellPrice: 58800m,
            buyTopAskVolume: 1.0m, // Only 1 BTC available
            sellTopBidVolume: 5.0m);
        
        var tradeSize = 5.0m; // Exceeds available liquidity

        // Act & Assert
        var act = () => service.CalculateSlippageAdjustedProfit(opportunity, tradeSize);
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*insufficient liquidity*");
    }

    // ==================== Helper Methods ====================

    private ArbitrageOpportunityDto CreateOpportunityWithOrderbooks(
        decimal buyPrice,
        decimal sellPrice,
        decimal buyTopAskVolume,
        decimal sellTopBidVolume,
        List<OrderbookLevel>? buyAdditionalAskLevels = null,
        List<OrderbookLevel>? sellAdditionalBidLevels = null)
    {
        var buyOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = buyPrice - 5m, Volume = 10m },
            TopAsk = new OrderbookLevel { Price = buyPrice, Volume = buyTopAskVolume },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = buyAdditionalAskLevels ?? new List<OrderbookLevel>()
        };

        var sellOrderbook = new OrderbookSnapshot
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = sellPrice, Volume = sellTopBidVolume },
            TopAsk = new OrderbookLevel { Price = sellPrice + 5m, Volume = 10m },
            BidLevels = sellAdditionalBidLevels ?? new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var spread = ((sellPrice - buyPrice) / buyPrice) * 100m;
        var netProfit = spread - 0.26m - 0.60m; // Kraken 0.26%, Coinbase 0.60%

        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            ExchangeCombinationId = "Coinbase↔Kraken",
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            SpreadPercent = spread,
            EstimatedProfitPercent = netProfit,
            DetectedAt = DateTimeOffset.UtcNow,
            BuyVolumeAvailable = buyTopAskVolume,
            SellVolumeAvailable = sellTopBidVolume,
            MaxExecutableVolume = Math.Min(buyTopAskVolume, sellTopBidVolume),
            OrderbookTimestamp = DateTimeOffset.UtcNow,
            BuyOrderbook = buyOrderbook,
            SellOrderbook = sellOrderbook
        };
    }
}







