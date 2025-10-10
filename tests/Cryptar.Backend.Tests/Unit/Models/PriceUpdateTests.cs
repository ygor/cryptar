namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class PriceUpdateTests
{
    [Fact]
    public void PriceUpdate_ShouldBeImmutable_WhenCreated()
    {
        // Arrange
        var exchange = "Kraken";
        var tradingPair = "BTC/EUR";
        var bidPrice = 50000.00m;
        var askPrice = 50005.00m;
        var timestamp = DateTimeOffset.UtcNow;

        // Act
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = exchange,
            TradingPair = tradingPair,
            BidPrice = bidPrice,
            AskPrice = askPrice,
            Timestamp = timestamp
        };

        // Assert
        priceUpdate.Exchange.Should().Be(exchange);
        priceUpdate.TradingPair.Should().Be(tradingPair);
        priceUpdate.BidPrice.Should().Be(bidPrice);
        priceUpdate.AskPrice.Should().Be(askPrice);
        priceUpdate.Timestamp.Should().Be(timestamp);
    }

    [Fact]
    public void IsStale_ShouldReturnTrue_WhenDataIsOlderThan5Seconds()
    {
        // Arrange
        var timestamp = DateTimeOffset.UtcNow.AddSeconds(-6);
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = timestamp
        };

        // Act
        var isStale = priceUpdate.IsStale(DateTimeOffset.UtcNow);

        // Assert
        isStale.Should().BeTrue("price data older than 5 seconds should be considered stale");
    }

    [Fact]
    public void IsStale_ShouldReturnFalse_WhenDataIsWithin5Seconds()
    {
        // Arrange
        var timestamp = DateTimeOffset.UtcNow.AddSeconds(-4);
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = timestamp
        };

        // Act
        var isStale = priceUpdate.IsStale(DateTimeOffset.UtcNow);

        // Assert
        isStale.Should().BeFalse("price data within 5 seconds should not be considered stale");
    }

    [Fact]
    public void IsStale_ShouldReturnFalse_WhenExactly2SecondsOld()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var timestamp = now.AddSeconds(-2);
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = timestamp
        };

        // Act
        var isStale = priceUpdate.IsStale(now);

        // Assert
        isStale.Should().BeFalse("price data exactly 2 seconds old should not be considered stale (boundary condition)");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void BidPrice_ShouldNotBeValid_WhenZeroOrNegative(decimal invalidBidPrice)
    {
        // Arrange & Act
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = invalidBidPrice,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        priceUpdate.IsValid().Should().BeFalse($"bid price {invalidBidPrice} is invalid");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void AskPrice_ShouldNotBeValid_WhenZeroOrNegative(decimal invalidAskPrice)
    {
        // Arrange & Act
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = invalidAskPrice,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        priceUpdate.IsValid().Should().BeFalse($"ask price {invalidAskPrice} is invalid");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Exchange_ShouldNotBeValid_WhenNullOrWhitespace(string? invalidExchange)
    {
        // Arrange & Act
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = invalidExchange!,
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        priceUpdate.IsValid().Should().BeFalse("exchange cannot be null or whitespace");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TradingPair_ShouldNotBeValid_WhenNullOrWhitespace(string? invalidTradingPair)
    {
        // Arrange & Act
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = invalidTradingPair!,
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Assert
        priceUpdate.IsValid().Should().BeFalse("trading pair cannot be null or whitespace");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        var isValid = priceUpdate.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }

    [Fact]
    public void AskPrice_ShouldBeGreaterThanOrEqualTo_BidPrice()
    {
        // Arrange
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50005.00m,
            AskPrice = 50000.00m, // Ask < Bid (invalid market condition)
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        var isValid = priceUpdate.IsValid();

        // Assert
        isValid.Should().BeFalse("ask price should be greater than or equal to bid price");
    }
}

