namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using System.Linq;
using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class PriceFeedTests
{
    [Fact]
    public void GetPrice_ShouldReturnNull_WhenPriceDoesNotExist()
    {
        // Arrange
        var feed = new PriceFeed();

        // Act
        var result = feed.GetPrice("Kraken", "BTC/EUR");

        // Assert
        result.Should().BeNull("price should not exist for non-existent exchange/pair");
    }

    [Fact]
    public void GetPrice_ShouldReturnPrice_WhenPriceExists()
    {
        // Arrange
        var feed = new PriceFeed();
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000m,
            AskPrice = 50050m,
            Timestamp = DateTimeOffset.UtcNow
        };

        feed.UpdatePrice(priceUpdate);

        // Act
        var result = feed.GetPrice("Kraken", "BTC/EUR");

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Kraken");
        result.TradingPair.Should().Be("BTC/EUR");
        result.BidPrice.Should().Be(50000m);
        result.AskPrice.Should().Be(50050m);
    }

    [Fact]
    public void UpdatePrice_ShouldAddNewPrice()
    {
        // Arrange
        var feed = new PriceFeed();
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "ETH/USD",
            BidPrice = 3000m,
            AskPrice = 3010m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        feed.UpdatePrice(priceUpdate);

        // Assert
        feed.Count.Should().Be(1);
        feed.GetPrice("Coinbase", "ETH/USD").Should().NotBeNull();
    }

    [Fact]
    public void UpdatePrice_ShouldOverwriteExistingPrice()
    {
        // Arrange
        var feed = new PriceFeed();
        var initialPrice = new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 49000m,
            AskPrice = 49050m,
            Timestamp = DateTimeOffset.UtcNow.AddMinutes(-1)
        };

        var updatedPrice = new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 50000m,
            AskPrice = 50050m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        feed.UpdatePrice(initialPrice);
        feed.UpdatePrice(updatedPrice);

        // Assert
        feed.Count.Should().Be(1, "should overwrite, not add");
        var result = feed.GetPrice("Bitvavo", "BTC/EUR");
        result!.BidPrice.Should().Be(50000m, "should have updated price");
    }

    [Fact]
    public void GetPricesForPair_ShouldReturnAllExchangesForPair()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000m,
            AskPrice = 50050m,
            Timestamp = DateTimeOffset.UtcNow
        });

        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50100m,
            AskPrice = 50150m,
            Timestamp = DateTimeOffset.UtcNow
        });

        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            BidPrice = 50050m,
            AskPrice = 50100m,
            Timestamp = DateTimeOffset.UtcNow
        });

        feed.UpdatePrice(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "ETH/USD",
            BidPrice = 3000m,
            AskPrice = 3010m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var btcPrices = feed.GetPricesForPair("BTC/EUR");

        // Assert
        btcPrices.Should().HaveCount(3, "BTC/EUR should have 3 exchange prices");
        btcPrices.Should().ContainKey("Kraken");
        btcPrices.Should().ContainKey("Coinbase");
        btcPrices.Should().ContainKey("Bitvavo");
        btcPrices.Should().NotContainKey("ETH/USD", "should not include other pairs");
    }

    [Fact]
    public void HasPricesForExchanges_ShouldReturnTrue_WhenAllExchangesHavePrices()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Bitvavo", TradingPair = "BTC/EUR", BidPrice = 50050m, AskPrice = 50100m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var hasAll = feed.HasPricesForExchanges("BTC/EUR", new[] { "Kraken", "Coinbase", "Bitvavo" });

        // Assert
        hasAll.Should().BeTrue("all three exchanges have prices for BTC/EUR");
    }

    [Fact]
    public void HasPricesForExchanges_ShouldReturnFalse_WhenOneExchangeMissing()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow });
        // Bitvavo missing

        // Act
        var hasAll = feed.HasPricesForExchanges("BTC/EUR", new[] { "Kraken", "Coinbase", "Bitvavo" });

        // Assert
        hasAll.Should().BeFalse("Bitvavo is missing");
    }

    [Fact]
    public void ArePricesFresh_ShouldReturnTrue_WhenAllPricesAreFresh()
    {
        // Arrange
        var feed = new PriceFeed();
        var now = DateTimeOffset.UtcNow;
        var maxAge = TimeSpan.FromSeconds(5);
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = now.AddSeconds(-2) });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = now.AddSeconds(-3) });

        // Act
        var areFresh = feed.ArePricesFresh("BTC/EUR", new[] { "Kraken", "Coinbase" }, now, maxAge);

        // Assert
        areFresh.Should().BeTrue("both prices are within 5-second threshold");
    }

    [Fact]
    public void ArePricesFresh_ShouldReturnFalse_WhenOnePriceIsStale()
    {
        // Arrange
        var feed = new PriceFeed();
        var now = DateTimeOffset.UtcNow;
        var maxAge = TimeSpan.FromSeconds(5);
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = now.AddSeconds(-2) });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = now.AddSeconds(-6) }); // Stale

        // Act
        var areFresh = feed.ArePricesFresh("BTC/EUR", new[] { "Kraken", "Coinbase" }, now, maxAge);

        // Assert
        areFresh.Should().BeFalse("Coinbase price is >5 seconds old");
    }

    [Fact]
    public void GetAvailablePairs_ShouldReturnDistinctPairs()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "ETH/USD", BidPrice = 3000m, AskPrice = 3010m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var pairs = feed.GetAvailablePairs().ToList();

        // Assert
        pairs.Should().HaveCount(2);
        pairs.Should().Contain("BTC/EUR");
        pairs.Should().Contain("ETH/USD");
    }

    [Fact]
    public void GetAvailableExchanges_ShouldReturnDistinctExchanges()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "ETH/USD", BidPrice = 3000m, AskPrice = 3010m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Bitvavo", TradingPair = "BTC/EUR", BidPrice = 50050m, AskPrice = 50100m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var exchanges = feed.GetAvailableExchanges().ToList();

        // Assert
        exchanges.Should().HaveCount(3);
        exchanges.Should().Contain("Kraken");
        exchanges.Should().Contain("Coinbase");
        exchanges.Should().Contain("Bitvavo");
    }

    [Fact]
    public void Clear_ShouldRemoveAllPrices()
    {
        // Arrange
        var feed = new PriceFeed();
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "ETH/USD", BidPrice = 3000m, AskPrice = 3010m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        feed.Clear();

        // Assert
        feed.Count.Should().Be(0);
        feed.GetAvailablePairs().Should().BeEmpty();
        feed.GetAvailableExchanges().Should().BeEmpty();
    }

    #region Legacy Compatibility Tests (Feature 001)

    [Fact]
    public void Legacy_TradingPair_ShouldReturnPair_WhenOnlyOnePairExists()
    {
        // Arrange
        var feed = new PriceFeed();
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var pair = feed.TradingPair;

        // Assert
        pair.Should().Be("BTC/EUR", "legacy property should return the single tracked pair");
    }

    [Fact]
    public void Legacy_KrakenPrice_ShouldReturnPrice_WhenKrakenPriceExists()
    {
        // Arrange
        var feed = new PriceFeed();
        var krakenPrice = new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow };
        feed.UpdatePrice(krakenPrice);

        // Act
        var result = feed.KrakenPrice;

        // Assert
        result.Should().NotBeNull();
        result!.BidPrice.Should().Be(50000m);
    }

    [Fact]
    public void Legacy_CoinbasePrice_ShouldReturnPrice_WhenCoinbasePriceExists()
    {
        // Arrange
        var feed = new PriceFeed();
        var coinbasePrice = new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow };
        feed.UpdatePrice(coinbasePrice);

        // Act
        var result = feed.CoinbasePrice;

        // Assert
        result.Should().NotBeNull();
        result!.BidPrice.Should().Be(50100m);
    }

    [Fact]
    public void Legacy_HasBothPrices_ShouldReturnTrue_WhenBothKrakenAndCoinbaseExist()
    {
        // Arrange
        var feed = new PriceFeed();
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = DateTimeOffset.UtcNow });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = DateTimeOffset.UtcNow });

        // Act
        var hasBoth = feed.HasBothPrices();

        // Assert
        hasBoth.Should().BeTrue();
    }

    [Fact]
    public void Legacy_AreFresh_ShouldReturnTrue_WhenBothPricesAreFresh()
    {
        // Arrange
        var feed = new PriceFeed();
        var now = DateTimeOffset.UtcNow;
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = now.AddSeconds(-2) });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = now.AddSeconds(-3) });

        // Act
        var areFresh = feed.AreFresh(now, TimeSpan.FromSeconds(5));

        // Assert
        areFresh.Should().BeTrue();
    }

    [Fact]
    public void Legacy_IsValid_ShouldReturnTrue_WhenBothPricesExistAndAreFresh()
    {
        // Arrange
        var feed = new PriceFeed();
        var now = DateTimeOffset.UtcNow;
        
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Kraken", TradingPair = "BTC/EUR", BidPrice = 50000m, AskPrice = 50050m, Timestamp = now.AddSeconds(-2) });
        feed.UpdatePrice(new PriceUpdateDto { Exchange = "Coinbase", TradingPair = "BTC/EUR", BidPrice = 50100m, AskPrice = 50150m, Timestamp = now.AddSeconds(-3) });

        // Act
        var isValid = feed.IsValid(now, TimeSpan.FromSeconds(5));

        // Assert
        isValid.Should().BeTrue();
    }

    #endregion
}
