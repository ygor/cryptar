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
        var exchangeCombinationId = "Coinbase↔Kraken"; // Feature 002: Multi-exchange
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
            ExchangeCombinationId = exchangeCombinationId,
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
        opportunity.ExchangeCombinationId.Should().Be(exchangeCombinationId);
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
            ExchangeCombinationId = "Coinbase↔Kraken", // Feature 002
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

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchangeCombinationIdIsEmpty()
    {
        // Arrange - Feature 002: Test new ExchangeCombinationId validation
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            ExchangeCombinationId = "", // Invalid: empty
            BuyPrice = 50000.00m,
            SellPrice = 50500.00m,
            SpreadPercent = 1.00m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Act
        var isValid = opportunity.IsValid();

        // Assert
        isValid.Should().BeFalse("ExchangeCombinationId cannot be empty");
    }

    #region ViabilityStatus Tests (Phase 3.7)

    [Fact]
    public void CalculateViabilityStatus_ShouldReturnViable_WhenSpreadAboveThresholdAndProfitable()
    {
        // Arrange: 0.5% spread, 0.14% net profit (after 0.26% + 0.10% fees)
        var spreadPercent = 0.50m;
        var netProfitPercent = 0.14m;
        var threshold = 0.30m;

        // Act
        var status = ArbitrageOpportunityDto.CalculateViabilityStatus(spreadPercent, netProfitPercent, threshold);

        // Assert
        status.Should().Be(ViabilityStatus.Viable, "spread ≥0.3% and profit >0");
    }

    [Fact]
    public void CalculateViabilityStatus_ShouldReturnNonViable_WhenSpreadBelowThresholdButProfitable()
    {
        // Arrange: 0.2% spread, 0.05% net profit (low but positive)
        var spreadPercent = 0.20m;
        var netProfitPercent = 0.05m;
        var threshold = 0.30m;

        // Act
        var status = ArbitrageOpportunityDto.CalculateViabilityStatus(spreadPercent, netProfitPercent, threshold);

        // Assert
        status.Should().Be(ViabilityStatus.NonViable, "spread <0.3% but profit still positive");
    }

    [Fact]
    public void CalculateViabilityStatus_ShouldReturnLoss_WhenNetProfitIsNegative()
    {
        // Arrange: 0.05% spread, -0.81% net profit (fees exceed spread)
        var spreadPercent = 0.05m;
        var netProfitPercent = -0.81m; // 0.05% - 0.26% - 0.60% = -0.81%
        var threshold = 0.30m;

        // Act
        var status = ArbitrageOpportunityDto.CalculateViabilityStatus(spreadPercent, netProfitPercent, threshold);

        // Assert
        status.Should().Be(ViabilityStatus.Loss, "negative profit regardless of spread");
    }

    [Fact]
    public void CalculateViabilityStatus_ShouldReturnLoss_WhenNetProfitIsNegativeEvenWithHighSpread()
    {
        // Arrange: High spread but very high fees resulting in loss
        var spreadPercent = 0.40m;
        var netProfitPercent = -0.10m; // Hypothetical scenario with high fees
        var threshold = 0.30m;

        // Act
        var status = ArbitrageOpportunityDto.CalculateViabilityStatus(spreadPercent, netProfitPercent, threshold);

        // Assert
        status.Should().Be(ViabilityStatus.Loss, "negative profit takes precedence over spread");
    }

    [Fact]
    public void CalculateViabilityStatus_ShouldReturnNonViable_WhenNetProfitIsZero()
    {
        // Arrange: 0.2% spread, exactly 0% net profit
        var spreadPercent = 0.20m;
        var netProfitPercent = 0.00m;
        var threshold = 0.30m;

        // Act
        var status = ArbitrageOpportunityDto.CalculateViabilityStatus(spreadPercent, netProfitPercent, threshold);

        // Assert
        status.Should().Be(ViabilityStatus.NonViable, "zero profit is non-viable but not a loss");
    }

    [Fact]
    public void ViabilityStatus_PropertyShouldReflectCalculatedStatus_WhenSet()
    {
        // Arrange
        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50250.00m,
            SpreadPercent = 0.50m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = ViabilityStatus.Viable
        };

        // Act & Assert
        opportunity.ViabilityStatus.Should().Be(ViabilityStatus.Viable);
    }

    #endregion
}

