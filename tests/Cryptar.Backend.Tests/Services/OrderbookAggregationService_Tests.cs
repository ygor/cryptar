// Feature 003 (Phase 1.3 - T013): OrderbookAggregationService Tests (TDD)
// Tests written FIRST - implementation will follow in T014

namespace Cryptar.Backend.Tests.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Cryptar.Backend.Services;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// TDD tests for OrderbookAggregationService.
/// These tests define the expected behavior BEFORE implementation.
/// </summary>
public class OrderbookAggregationService_Tests
{
    private readonly Mock<ILogger<OrderbookAggregationService>> _loggerMock;

    public OrderbookAggregationService_Tests()
    {
        _loggerMock = new Mock<ILogger<OrderbookAggregationService>>();
    }

    [Fact]
    public void UpdateOrderbook_ShouldStoreSnapshot()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var snapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m);

        // Act
        service.UpdateOrderbook(snapshot);

        // Assert
        var retrieved = service.GetOrderbook("Kraken", "BTC/EUR");
        retrieved.Should().NotBeNull();
        retrieved!.TopBid.Price.Should().Be(58200m);
        retrieved.TopAsk.Price.Should().Be(58205m);
    }

    [Fact]
    public void GetOrderbook_WhenNotStored_ShouldReturnNull()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);

        // Act
        var result = service.GetOrderbook("Kraken", "BTC/EUR");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void UpdateOrderbook_ShouldReplaceExistingSnapshot()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var snapshot1 = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddSeconds(-2));
        var snapshot2 = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58300m, 58305m, DateTimeOffset.UtcNow);

        // Act
        service.UpdateOrderbook(snapshot1);
        service.UpdateOrderbook(snapshot2);

        // Assert
        var retrieved = service.GetOrderbook("Kraken", "BTC/EUR");
        retrieved.Should().NotBeNull();
        retrieved!.TopBid.Price.Should().Be(58300m, "because newer snapshot should replace older one");
        retrieved.TopAsk.Price.Should().Be(58305m);
    }

    [Fact]
    public void GetOrderbook_WithStaleData_ShouldReturnNull()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var staleSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddSeconds(-2));

        // Act
        service.UpdateOrderbook(staleSnapshot);
        
        // Assert
        var retrieved = service.GetOrderbook("Kraken", "BTC/EUR");
        retrieved.Should().BeNull("because data is >1 second old and should be considered stale");
    }

    [Fact]
    public void GetOrderbook_WithFreshData_ShouldReturnSnapshot()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var freshSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddMilliseconds(-500));

        // Act
        service.UpdateOrderbook(freshSnapshot);
        
        // Assert
        var retrieved = service.GetOrderbook("Kraken", "BTC/EUR");
        retrieved.Should().NotBeNull("because data is <1 second old");
        retrieved!.TopBid.Price.Should().Be(58200m);
    }

    [Fact]
    public void UpdateOrderbook_FromMultipleExchanges_ShouldStoreIndependently()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var krakenSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m);
        var coinbaseSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58210m, 58215m);

        // Act
        service.UpdateOrderbook(krakenSnapshot);
        service.UpdateOrderbook(coinbaseSnapshot);

        // Assert
        var krakenData = service.GetOrderbook("Kraken", "BTC/EUR");
        var coinbaseData = service.GetOrderbook("Coinbase", "BTC/EUR");

        krakenData.Should().NotBeNull();
        krakenData!.TopBid.Price.Should().Be(58200m);
        
        coinbaseData.Should().NotBeNull();
        coinbaseData!.TopBid.Price.Should().Be(58210m);
    }

    [Fact]
    public void UpdateOrderbook_ForMultipleTradingPairs_ShouldStoreIndependently()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var btcSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m);
        var ethSnapshot = CreateOrderbookSnapshot("Kraken", "ETH/EUR", 3200m, 3205m);

        // Act
        service.UpdateOrderbook(btcSnapshot);
        service.UpdateOrderbook(ethSnapshot);

        // Assert
        var btcData = service.GetOrderbook("Kraken", "BTC/EUR");
        var ethData = service.GetOrderbook("Kraken", "ETH/EUR");

        btcData.Should().NotBeNull();
        btcData!.TopBid.Price.Should().Be(58200m);
        
        ethData.Should().NotBeNull();
        ethData!.TopBid.Price.Should().Be(3200m);
    }

    [Fact]
    public async Task UpdateOrderbook_WithConcurrentUpdates_ShouldHandleSafely()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var tasks = new Task[10];

        // Act - Concurrent updates to same exchange/pair
        for (int i = 0; i < 10; i++)
        {
            var snapshotIndex = i;
            tasks[i] = Task.Run(() =>
            {
                var snapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m + snapshotIndex, 58205m + snapshotIndex);
                service.UpdateOrderbook(snapshot);
            });
        }

        await Task.WhenAll(tasks);

        // Assert - Should not crash, and should have some valid data
        var result = service.GetOrderbook("Kraken", "BTC/EUR");
        result.Should().NotBeNull("because at least one update should have succeeded");
        result!.TopBid.Price.Should().BeGreaterThanOrEqualTo(58200m);
    }

    [Fact]
    public async Task CleanupStaleOrderbooks_ShouldRemoveOldData()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var staleSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddSeconds(-2));
        var freshSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58210m, 58215m, DateTimeOffset.UtcNow);

        service.UpdateOrderbook(staleSnapshot);
        service.UpdateOrderbook(freshSnapshot);

        // Act
        await service.CleanupStaleOrderbooksAsync(CancellationToken.None);

        // Assert
        var staleData = service.GetOrderbook("Kraken", "BTC/EUR");
        var freshData = service.GetOrderbook("Coinbase", "BTC/EUR");

        staleData.Should().BeNull("because stale data should be removed");
        freshData.Should().NotBeNull("because fresh data should remain");
    }

    [Fact]
    public void GetAllOrderbooks_ShouldReturnAllStoredSnapshots()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var snapshot1 = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m);
        var snapshot2 = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58210m, 58215m);
        var snapshot3 = CreateOrderbookSnapshot("Bitvavo", "ETH/EUR", 3200m, 3205m);

        // Act
        service.UpdateOrderbook(snapshot1);
        service.UpdateOrderbook(snapshot2);
        service.UpdateOrderbook(snapshot3);

        var allOrderbooks = service.GetAllOrderbooks();

        // Assert
        allOrderbooks.Should().HaveCount(3);
        allOrderbooks.Should().Contain(s => s.Exchange == "Kraken" && s.TradingPair == "BTC/EUR");
        allOrderbooks.Should().Contain(s => s.Exchange == "Coinbase" && s.TradingPair == "BTC/EUR");
        allOrderbooks.Should().Contain(s => s.Exchange == "Bitvavo" && s.TradingPair == "ETH/EUR");
    }

    [Fact]
    public void GetAllOrderbooks_ShouldExcludeStaleData()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var staleSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddSeconds(-2));
        var freshSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58210m, 58215m, DateTimeOffset.UtcNow);

        // Act
        service.UpdateOrderbook(staleSnapshot);
        service.UpdateOrderbook(freshSnapshot);

        var allOrderbooks = service.GetAllOrderbooks();

        // Assert
        allOrderbooks.Should().HaveCount(1, "because only fresh data should be returned");
        allOrderbooks.Should().Contain(s => s.Exchange == "Coinbase");
        allOrderbooks.Should().NotContain(s => s.Exchange == "Kraken");
    }

    [Fact]
    public void HasOrderbook_WhenExists_ShouldReturnTrue()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var snapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m);

        // Act
        service.UpdateOrderbook(snapshot);

        // Assert
        service.HasOrderbook("Kraken", "BTC/EUR").Should().BeTrue();
    }

    [Fact]
    public void HasOrderbook_WhenNotExists_ShouldReturnFalse()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);

        // Act & Assert
        service.HasOrderbook("Kraken", "BTC/EUR").Should().BeFalse();
    }

    [Fact]
    public void HasOrderbook_WithStaleData_ShouldReturnFalse()
    {
        // Arrange
        var service = new OrderbookAggregationService(_loggerMock.Object);
        var staleSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58200m, 58205m, DateTimeOffset.UtcNow.AddSeconds(-2));

        // Act
        service.UpdateOrderbook(staleSnapshot);

        // Assert
        service.HasOrderbook("Kraken", "BTC/EUR").Should().BeFalse("because stale data should not count as available");
    }

    // ==================== Helper Methods ====================

    private OrderbookSnapshot CreateOrderbookSnapshot(
        string exchange,
        string tradingPair,
        decimal bidPrice,
        decimal askPrice,
        DateTimeOffset? timestamp = null)
    {
        return new OrderbookSnapshot
        {
            Exchange = exchange,
            TradingPair = tradingPair,
            Timestamp = timestamp ?? DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = bidPrice, Volume = 1.0m },
            TopAsk = new OrderbookLevel { Price = askPrice, Volume = 1.0m },
            BidLevels = new System.Collections.Generic.List<OrderbookLevel>(),
            AskLevels = new System.Collections.Generic.List<OrderbookLevel>()
        };
    }
}

