namespace Cryptar.Backend.Tests.Unit.Models;

using Cryptar.Backend.Models;
using FluentAssertions;
using Xunit;

public class ExchangeFeesTests
{
    [Fact]
    public void ExchangeFees_ShouldStoreCorrectValues_WhenCreated()
    {
        // Arrange
        var exchange = "Kraken";
        var makerFeePercent = 0.16m;
        var takerFeePercent = 0.26m;

        // Act
        var fees = new ExchangeFees
        {
            Exchange = exchange,
            MakerFeePercent = makerFeePercent,
            TakerFeePercent = takerFeePercent
        };

        // Assert
        fees.Exchange.Should().Be(exchange);
        fees.MakerFeePercent.Should().Be(makerFeePercent);
        fees.TakerFeePercent.Should().Be(takerFeePercent);
    }

    [Fact]
    public void KrakenFees_ShouldHaveCorrectValues_AsPerResearch()
    {
        // Arrange & Act
        var krakenFees = ExchangeFees.Kraken;

        // Assert
        krakenFees.Exchange.Should().Be("Kraken");
        krakenFees.TakerFeePercent.Should().Be(0.26m, "Kraken taker fee is 0.26% per research.md");
        krakenFees.MakerFeePercent.Should().BeLessThanOrEqualTo(krakenFees.TakerFeePercent);
    }

    [Fact]
    public void CoinbaseFees_ShouldHaveCorrectValues_AsPerResearch()
    {
        // Arrange & Act
        var coinbaseFees = ExchangeFees.Coinbase;

        // Assert
        coinbaseFees.Exchange.Should().Be("Coinbase");
        coinbaseFees.TakerFeePercent.Should().Be(0.60m, "Coinbase taker fee is 0.60% per research.md");
        coinbaseFees.MakerFeePercent.Should().BeLessThanOrEqualTo(coinbaseFees.TakerFeePercent);
    }

    [Fact]
    public void CalculateFee_ShouldReturnCorrectAmount_ForTakerFee()
    {
        // Arrange
        var fees = new ExchangeFees
        {
            Exchange = "TestExchange",
            MakerFeePercent = 0.10m,
            TakerFeePercent = 0.20m
        };
        var tradeAmount = 10000.00m;

        // Act
        var feeAmount = fees.CalculateTakerFee(tradeAmount);

        // Assert
        feeAmount.Should().Be(20.00m, "0.20% of 10000 is 20");
    }

    [Fact]
    public void CalculateFee_ShouldReturnCorrectAmount_ForMakerFee()
    {
        // Arrange
        var fees = new ExchangeFees
        {
            Exchange = "TestExchange",
            MakerFeePercent = 0.10m,
            TakerFeePercent = 0.20m
        };
        var tradeAmount = 10000.00m;

        // Act
        var feeAmount = fees.CalculateMakerFee(tradeAmount);

        // Assert
        feeAmount.Should().Be(10.00m, "0.10% of 10000 is 10");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void MakerFeePercent_ShouldNotBeValid_WhenNegative(decimal invalidFee)
    {
        // Arrange
        var fees = new ExchangeFees
        {
            Exchange = "TestExchange",
            MakerFeePercent = invalidFee,
            TakerFeePercent = 0.20m
        };

        // Act
        var isValid = fees.IsValid();

        // Assert
        isValid.Should().BeFalse($"maker fee {invalidFee} should be invalid");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void TakerFeePercent_ShouldNotBeValid_WhenNegative(decimal invalidFee)
    {
        // Arrange
        var fees = new ExchangeFees
        {
            Exchange = "TestExchange",
            MakerFeePercent = 0.10m,
            TakerFeePercent = invalidFee
        };

        // Act
        var isValid = fees.IsValid();

        // Assert
        isValid.Should().BeFalse($"taker fee {invalidFee} should be invalid");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var fees = new ExchangeFees
        {
            Exchange = "TestExchange",
            MakerFeePercent = 0.10m,
            TakerFeePercent = 0.20m
        };

        // Act
        var isValid = fees.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }
}

