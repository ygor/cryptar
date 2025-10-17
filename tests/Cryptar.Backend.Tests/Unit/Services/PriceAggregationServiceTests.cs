namespace Cryptar.Backend.Tests.Unit.Services;

using System;
using System.Threading.Tasks;
using Bogus;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for PriceAggregationService.
/// Tests price update handling, PriceFeed updates, and staleness rejection.
/// </summary>
public class PriceAggregationServiceTests
{
    private readonly Mock<ILogger<PriceAggregationService>> _loggerMock;
    private readonly Mock<IHubContext<ArbitrageHub>> _hubContextMock;
    private readonly Mock<IHubClients> _mockClients;
    private readonly Mock<IClientProxy> _mockClientProxy;
    private readonly Faker _faker;

    public PriceAggregationServiceTests()
    {
        _loggerMock = new Mock<ILogger<PriceAggregationService>>();
        _mockClients = new Mock<IHubClients>();
        _mockClientProxy = new Mock<IClientProxy>();
        _hubContextMock = new Mock<IHubContext<ArbitrageHub>>();
        
        // Setup hub context mock to avoid NullReferenceException
        _mockClients.Setup(c => c.All).Returns(_mockClientProxy.Object);
        _hubContextMock.Setup(h => h.Clients).Returns(_mockClients.Object);
        
        _faker = new Faker();
    }

    [Fact]
    public void Constructor_ShouldInitializeService()
    {
        // Arrange & Act
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdatePrice_ShouldStorePriceUpdate_FromKraken()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(priceUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().NotBeNull();
        feed!.KrakenPrice.Should().NotBeNull();
        feed.KrakenPrice!.BidPrice.Should().Be(50000.00m);
        feed.KrakenPrice.AskPrice.Should().Be(50005.00m);
    }

    [Fact]
    public async Task UpdatePrice_ShouldStorePriceUpdate_FromCoinbase()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50100.00m,
            AskPrice = 50105.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(priceUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().NotBeNull();
        feed!.CoinbasePrice.Should().NotBeNull();
        feed.CoinbasePrice!.BidPrice.Should().Be(50100.00m);
        feed.CoinbasePrice.AskPrice.Should().Be(50105.00m);
    }

    [Fact]
    public async Task UpdatePrice_ShouldUpdateLastUpdate_WhenPriceUpdated()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var beforeUpdate = DateTimeOffset.UtcNow;
        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(priceUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed!.LastUpdate.Should().BeOnOrAfter(beforeUpdate);
    }

    [Fact]
    public async Task UpdatePrice_ShouldRejectStaleData_OlderThan5Seconds()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var staleUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-6) // Stale
        };

        // Act
        await service.UpdatePriceAsync(staleUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().BeNull("stale price data should be rejected");
    }

    [Fact]
    public async Task UpdatePrice_ShouldAcceptFreshData_Within5Seconds()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var freshUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-1) // Fresh
        };

        // Act
        await service.UpdatePriceAsync(freshUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().NotBeNull("fresh price data should be accepted");
    }

    [Fact]
    public async Task UpdatePrice_ShouldEmitPriceUpdateEvent_WhenPriceUpdated()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        PriceFeed? emittedFeed = null;
        string? emittedPair = null;
        service.OnPriceFeedUpdated += (feed, pair) => { emittedFeed = feed; emittedPair = pair; };

        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(priceUpdate);

        // Assert
        emittedFeed.Should().NotBeNull("event should be emitted when price is updated");
        emittedFeed!.TradingPair.Should().Be("BTC/EUR");
    }

    [Fact]
    public void GetPriceFeed_ShouldReturnNull_WhenTradingPairNotTracked()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);

        // Act
        var feed = service.GetPriceFeed("ETH/USD");

        // Assert
        feed.Should().BeNull("should return null for untracked trading pair");
    }

    [Fact]
    public async Task UpdatePrice_ShouldHandleBothExchanges_ForSameTradingPair()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var krakenUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };
        var coinbaseUpdate = new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50100.00m,
            AskPrice = 50105.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(krakenUpdate);
        await service.UpdatePriceAsync(coinbaseUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().NotBeNull();
        feed!.HasBothPrices().Should().BeTrue("should have prices from both exchanges");
        feed.KrakenPrice!.BidPrice.Should().Be(50000.00m);
        feed.CoinbasePrice!.BidPrice.Should().Be(50100.00m);
    }

    [Fact]
    public async Task UpdatePrice_ShouldOverwritePreviousPrice_FromSameExchange()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var firstUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };
        var secondUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50050.00m,
            AskPrice = 50055.00m,
            Timestamp = DateTimeOffset.UtcNow.AddMilliseconds(100)
        };

        // Act
        await service.UpdatePriceAsync(firstUpdate);
        await service.UpdatePriceAsync(secondUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed!.KrakenPrice!.BidPrice.Should().Be(50050.00m, "should use latest price");
    }

    [Fact]
    public async Task UpdatePrice_ShouldBeThreadSafe()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var tasks = new List<Task>();

        // Act
        for (int i = 0; i < 100; i++)
        {
            var price = 50000.00m + i;
            var task = service.UpdatePriceAsync(new PriceUpdateDto
            {
                Exchange = i % 2 == 0 ? "Kraken" : "Coinbase",
                TradingPair = "BTC/EUR",
                BidPrice = price,
                AskPrice = price + 5,
                Timestamp = DateTimeOffset.UtcNow
            });
            tasks.Add(task);
        }

        await Task.WhenAll(tasks);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().NotBeNull("should handle concurrent updates");
    }

    [Fact]
    public async Task UpdatePrice_ShouldRejectInvalidPriceUpdate()
    {
        // Arrange
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        var invalidUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = -100.00m, // Invalid
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await service.UpdatePriceAsync(invalidUpdate);

        // Assert
        var feed = service.GetPriceFeed("BTC/EUR");
        feed.Should().BeNull("invalid price data should be rejected");
    }

    [Fact]
    public async Task GetAllPriceFeeds_ShouldReturnGlobalFeed_WithAllPairs()
    {
        // Arrange - Feature 002: Single global feed replaces per-pair feeds
        var service = new PriceAggregationService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdatePriceAsync(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });
        await service.UpdatePriceAsync(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "ETH/EUR",
            BidPrice = 3000.00m,
            AskPrice = 3005.00m,
            Timestamp = DateTimeOffset.UtcNow
        });

        // Act
        var allFeeds = service.GetAllPriceFeeds();
        var globalFeed = service.GetGlobalFeed();

        // Assert - Feature 002: Returns single global feed (legacy compatibility)
        allFeeds.Should().HaveCount(1, "Feature 002 uses single global feed");
        globalFeed.GetAvailablePairs().Should().Contain(new[] { "BTC/EUR", "ETH/EUR" });
        globalFeed.GetPrice("Kraken", "BTC/EUR").Should().NotBeNull();
        globalFeed.GetPrice("Kraken", "ETH/EUR").Should().NotBeNull();
    }
}

