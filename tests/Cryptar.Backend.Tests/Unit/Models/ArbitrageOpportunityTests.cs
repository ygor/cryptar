namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class ArbitrageOpportunityTests
{
    [Fact]
    public void ArbitrageOpportunity_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange
        var id = Guid.NewGuid();
        var buyExchange = "Kraken";
        var sellExchange = "Coinbase";
        var tradingPair = "BTC/EUR";
        var buyPrice = 50000.00m;
        var sellPrice = 50500.00m;
        var spreadPercent = 1.00m;
        var estimatedProfitPercent = 0.14m;
        var detectedAt = DateTimeOffset.UtcNow;

        // Act
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = id,
            BuyExchange = buyExchange,
            SellExchange = sellExchange,
            TradingPair = tradingPair,
            BuyPrice = buyPrice,
            SellPrice = sellPrice,
            SpreadPercent = spreadPercent,
            EstimatedProfitPercent = estimatedProfitPercent,
            DetectedAt = detectedAt
        };

        // Assert
        opportunity.Id.Should().Be(id);
        opportunity.BuyExchange.Should().Be(buyExchange);
        opportunity.SellExchange.Should().Be(sellExchange);
        opportunity.TradingPair.Should().Be(tradingPair);
        opportunity.BuyPrice.Should().Be(buyPrice);
        opportunity.SellPrice.Should().Be(sellPrice);
        opportunity.SpreadPercent.Should().Be(spreadPercent);
        opportunity.EstimatedProfitPercent.Should().Be(estimatedProfitPercent);
        opportunity.DetectedAt.Should().Be(detectedAt);
    }

    [Fact]
    public void CalculateSpreadPercent_ShouldReturnCorrectValue()
    {
        // Arrange
        var buyPrice = 50000.00m;
        var sellPrice = 50500.00m;
        var expectedSpread = ((50500.00m - 50000.00m) / 50000.00m) * 100m; // 1.00%

        // Act
        var spread = ArbitrageOpportunityDto.CalculateSpreadPercent(buyPrice, sellPrice);

        // Assert
        spread.Should().Be(expectedSpread);
    }

    [Fact]
    public void CalculateNetProfitPercent_ShouldAccountForFees()
    {
        // Arrange
        var spreadPercent = 1.00m;
        var buyFeePercent = 0.26m; // Kraken
        var sellFeePercent = 0.60m; // Coinbase
        var expectedProfit = 1.00m - 0.26m - 0.60m; // 0.14%

        // Act
        var profit = ArbitrageOpportunityDto.CalculateNetProfitPercent(spreadPercent, buyFeePercent, sellFeePercent);

        // Assert
        profit.Should().Be(expectedProfit);
    }

    [Fact]
    public void IsProfitable_ShouldReturnTrue_WhenEstimatedProfitIsPositive()
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50500.00m,
            SpreadPercent = 1.00m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Act
        var isProfitable = opportunity.IsProfitable();

        // Assert
        isProfitable.Should().BeTrue("estimated profit is positive");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-0.50)]
    public void IsProfitable_ShouldReturnFalse_WhenEstimatedProfitIsZeroOrNegative(decimal profit)
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50000.00m,
            SpreadPercent = 0.00m,
            EstimatedProfitPercent = profit,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Act
        var isProfitable = opportunity.IsProfitable();

        // Assert
        isProfitable.Should().BeFalse($"estimated profit {profit}% is not positive");
    }

    [Fact]
    public void MeetsThreshold_ShouldReturnTrue_WhenSpreadExceedsThreshold()
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50200.00m,
            SpreadPercent = 0.40m,
            EstimatedProfitPercent = -0.46m, // Not profitable after fees
            DetectedAt = DateTimeOffset.UtcNow
        };
        var threshold = 0.30m;

        // Act
        var meetsThreshold = opportunity.MeetsThreshold(threshold);

        // Assert
        meetsThreshold.Should().BeTrue($"spread {opportunity.SpreadPercent}% exceeds threshold {threshold}%");
    }

    [Fact]
    public void MeetsThreshold_ShouldReturnFalse_WhenSpreadBelowThreshold()
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50100.00m,
            SpreadPercent = 0.20m,
            EstimatedProfitPercent = -0.66m,
            DetectedAt = DateTimeOffset.UtcNow
        };
        var threshold = 0.30m;

        // Act
        var meetsThreshold = opportunity.MeetsThreshold(threshold);

        // Assert
        meetsThreshold.Should().BeFalse($"spread {opportunity.SpreadPercent}% is below threshold {threshold}%");
    }

    [Fact]
    public void SellPrice_ShouldBeGreaterThan_BuyPrice_ForValidOpportunity()
    {
        // Arrange & Act
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50500.00m,
            SellPrice = 50000.00m, // Invalid: sell < buy
            SpreadPercent = -1.00m,
            EstimatedProfitPercent = -1.86m,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Assert
        opportunity.IsValid().Should().BeFalse("sell price must be greater than buy price");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50500.00m,
            SpreadPercent = 1.00m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Act
        var isValid = opportunity.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }
}

