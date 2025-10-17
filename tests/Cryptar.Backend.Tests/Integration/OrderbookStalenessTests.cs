// Feature 003 (Phase 7 - T036): Orderbook Staleness Detection Integration Tests
// Tests that stale orderbooks correctly hide opportunities

namespace Cryptar.Backend.Tests.Integration;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cryptar.Backend.Services;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

/// <summary>
/// Integration tests for orderbook staleness detection.
/// Tests that stale orderbooks (>1 second old) are correctly handled.
/// </summary>
public class OrderbookStalenessTests
{
    private readonly OrderbookAggregationService _aggregationService;

    public OrderbookStalenessTests()
    {
        _aggregationService = new OrderbookAggregationService(NullLogger<OrderbookAggregationService>.Instance);
    }

    [Fact]
    public void FreshOrderbook_WithinOneSecond_ShouldBeAvailable()
    {
        // Arrange: Orderbook is 0.5 seconds old (fresh)
        var orderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-0.5),
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(orderbook);

        // Act
        var retrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");

        // Assert
        retrieved.Should().NotBeNull(); // Fresh orderbook is available
        retrieved!.Timestamp.Should().Be(orderbook.Timestamp);
    }

    [Fact]
    public void StaleOrderbook_OlderThanOneSecond_ShouldBeNull()
    {
        // Arrange: Orderbook is 1.5 seconds old (stale)
        var orderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-1.5),
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(orderbook);

        // Act
        var retrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");

        // Assert
        retrieved.Should().BeNull(); // Stale orderbook returns null
    }

    [Fact]
    public void OrderbookBecomeStale_AfterOneSecond_ShouldTransitionToNull()
    {
        // Arrange: Orderbook starts fresh
        var orderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(orderbook);

        // Act & Assert: Fresh orderbook is available
        var initialRetrieve = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        initialRetrieve.Should().NotBeNull();

        // Simulate passage of time by creating a new orderbook 1.5 seconds in the past
        var staleOrderbook = orderbook with { Timestamp = DateTimeOffset.UtcNow.AddSeconds(-1.5) };
        _aggregationService.UpdateOrderbook(staleOrderbook);

        // Act & Assert: Stale orderbook is now null
        var staleRetrieve = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        staleRetrieve.Should().BeNull();
    }

    [Fact]
    public async Task CleanupStaleOrderbooks_ShouldRemoveOnlyStaleData()
    {
        // Arrange: One fresh, one stale orderbook
        var freshOrderbook = new OrderbookSnapshot
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-0.5), // Fresh
            TopBid = new OrderbookLevel { Price = 58180.00m, Volume = 1.8m },
            TopAsk = new OrderbookLevel { Price = 58185.00m, Volume = 1.2m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var staleOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2), // Stale
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(freshOrderbook);
        _aggregationService.UpdateOrderbook(staleOrderbook);

        _aggregationService.GetCacheSize().Should().Be(2); // Both in cache

        // Act
        await _aggregationService.CleanupStaleOrderbooksAsync(default);

        // Assert
        _aggregationService.GetCacheSize().Should().Be(1); // Only fresh one remains
        _aggregationService.GetOrderbook("Coinbase", "BTC/EUR").Should().NotBeNull(); // Fresh remains
        _aggregationService.GetOrderbook("Kraken", "BTC/EUR").Should().BeNull(); // Stale removed
    }

    [Fact]
    public void HasOrderbook_WithFreshData_ShouldReturnTrue()
    {
        // Arrange
        var orderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-0.3), // Fresh
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(orderbook);

        // Act
        var hasOrderbook = _aggregationService.HasOrderbook("Kraken", "BTC/EUR");

        // Assert
        hasOrderbook.Should().BeTrue(); // Fresh orderbook exists
    }

    [Fact]
    public void HasOrderbook_WithStaleData_ShouldReturnFalse()
    {
        // Arrange
        var orderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2), // Stale
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(orderbook);

        // Act
        var hasOrderbook = _aggregationService.HasOrderbook("Kraken", "BTC/EUR");

        // Assert
        hasOrderbook.Should().BeFalse(); // Stale orderbook is not available
    }

    [Fact]
    public void UpdateOrderbook_WithFreshData_ShouldOverrideStale()
    {
        // Arrange: Start with stale orderbook
        var staleOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2), // Stale
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(staleOrderbook);
        _aggregationService.GetOrderbook("Kraken", "BTC/EUR").Should().BeNull(); // Stale

        // Act: Update with fresh orderbook
        var freshOrderbook = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow, // Fresh
            TopBid = new OrderbookLevel { Price = 58210.00m, Volume = 2.5m },
            TopAsk = new OrderbookLevel { Price = 58215.00m, Volume = 1.8m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(freshOrderbook);

        // Assert
        var retrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        retrieved.Should().NotBeNull(); // Fresh orderbook is now available
        retrieved!.TopBid.Price.Should().Be(58210.00m); // Updated price
    }

    [Fact]
    public void GetAllOrderbooks_ShouldOnlyReturnFreshOrderbooks()
    {
        // Arrange: Mix of fresh and stale orderbooks
        var fresh1 = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-0.3),
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var fresh2 = new OrderbookSnapshot
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-0.7),
            TopBid = new OrderbookLevel { Price = 58180.00m, Volume = 1.8m },
            TopAsk = new OrderbookLevel { Price = 58185.00m, Volume = 1.2m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var stale = new OrderbookSnapshot
        {
            Exchange = "Bitvavo",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2),
            TopBid = new OrderbookLevel { Price = 58170.00m, Volume = 1.5m },
            TopAsk = new OrderbookLevel { Price = 58175.00m, Volume = 1.0m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        _aggregationService.UpdateOrderbook(fresh1);
        _aggregationService.UpdateOrderbook(fresh2);
        _aggregationService.UpdateOrderbook(stale);

        // Act
        var allOrderbooks = _aggregationService.GetAllOrderbooks();

        // Assert
        allOrderbooks.Should().HaveCount(2); // Only 2 fresh orderbooks
        allOrderbooks.Should().Contain(o => o.Exchange == "Kraken");
        allOrderbooks.Should().Contain(o => o.Exchange == "Coinbase");
        allOrderbooks.Should().NotContain(o => o.Exchange == "Bitvavo"); // Stale excluded
    }
}







