namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class PriceFeedTests
{
    [Fact]
    public void PriceFeed_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange
        var tradingPair = "BTC/EUR";
        var krakenPrice = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = tradingPair,
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };
        var coinbasePrice = new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = tradingPair,
            BidPrice = 50100.00m,
            AskPrice = 50105.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        var feed = new PriceFeed
        {
            TradingPair = tradingPair,
            KrakenPrice = krakenPrice,
            CoinbasePrice = coinbasePrice,
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Assert
        feed.TradingPair.Should().Be(tradingPair);
        feed.KrakenPrice.Should().Be(krakenPrice);
        feed.CoinbasePrice.Should().Be(coinbasePrice);
        feed.LastUpdate.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void HasBothPrices_ShouldReturnTrue_WhenBothPricesExist()
    {
        // Arrange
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
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var hasBoth = feed.HasBothPrices();

        // Assert
        hasBoth.Should().BeTrue("both Kraken and Coinbase prices exist");
    }

    [Fact]
    public void HasBothPrices_ShouldReturnFalse_WhenKrakenPriceIsMissing()
    {
        // Arrange
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = null,
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = DateTimeOffset.UtcNow
            },
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var hasBoth = feed.HasBothPrices();

        // Assert
        hasBoth.Should().BeFalse("Kraken price is missing");
    }

    [Fact]
    public void HasBothPrices_ShouldReturnFalse_WhenCoinbasePriceIsMissing()
    {
        // Arrange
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
            CoinbasePrice = null,
            LastUpdate = DateTimeOffset.UtcNow
        };

        // Act
        var hasBoth = feed.HasBothPrices();

        // Assert
        hasBoth.Should().BeFalse("Coinbase price is missing");
    }

    [Fact]
    public void AreFresh_ShouldReturnTrue_WhenBothPricesAreRecent()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = now.AddSeconds(-1)
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = now.AddSeconds(-1.5)
            },
            LastUpdate = now
        };

        // Act
        var areFresh = feed.AreFresh(now, TimeSpan.FromSeconds(2));

        // Assert
        areFresh.Should().BeTrue("both prices are within the freshness threshold");
    }

    [Fact]
    public void AreFresh_ShouldReturnFalse_WhenKrakenPriceIsStale()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = now.AddSeconds(-3) // Stale
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = now.AddSeconds(-1)
            },
            LastUpdate = now
        };

        // Act
        var areFresh = feed.AreFresh(now, TimeSpan.FromSeconds(2));

        // Assert
        areFresh.Should().BeFalse("Kraken price is stale");
    }

    [Fact]
    public void AreFresh_ShouldReturnFalse_WhenCoinbasePriceIsStale()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = now.AddSeconds(-1)
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = now.AddSeconds(-3) // Stale
            },
            LastUpdate = now
        };

        // Act
        var areFresh = feed.AreFresh(now, TimeSpan.FromSeconds(2));

        // Assert
        areFresh.Should().BeFalse("Coinbase price is stale");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenBothPricesExistAndAreFresh()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        var feed = new PriceFeed
        {
            TradingPair = "BTC/EUR",
            KrakenPrice = new PriceUpdateDto
            {
                Exchange = "Kraken",
                TradingPair = "BTC/EUR",
                BidPrice = 50000.00m,
                AskPrice = 50005.00m,
                Timestamp = now.AddSeconds(-1)
            },
            CoinbasePrice = new PriceUpdateDto
            {
                Exchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = 50100.00m,
                AskPrice = 50105.00m,
                Timestamp = now.AddSeconds(-1)
            },
            LastUpdate = now
        };

        // Act
        var isValid = feed.IsValid(now, TimeSpan.FromSeconds(2));

        // Assert
        isValid.Should().BeTrue("both prices exist and are fresh");
    }
}

