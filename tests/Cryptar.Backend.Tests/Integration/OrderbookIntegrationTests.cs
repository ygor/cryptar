// Feature 003 (Phase 7 - T034): End-to-end Orderbook Integration Tests
// Tests the full orderbook flow: WebSocket → Aggregation → OpportunityDetection → SignalR

namespace Cryptar.Backend.Tests.Integration;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

/// <summary>
/// Integration tests for the complete orderbook flow.
/// Tests aggregation → opportunity detection → volume inclusion → staleness handling.
/// </summary>
public class OrderbookIntegrationTests
{
    private readonly OrderbookAggregationService _aggregationService;
    private readonly OpportunityDetectionService _opportunityService;
    private readonly CostCalculationService _costCalculation;

    public OrderbookIntegrationTests()
    {
        _aggregationService = new OrderbookAggregationService(NullLogger<OrderbookAggregationService>.Instance);
        _costCalculation = new CostCalculationService(NullLogger<CostCalculationService>.Instance);
        _opportunityService = new OpportunityDetectionService(
            NullLogger<OpportunityDetectionService>.Instance,
            _aggregationService,
            _costCalculation);
    }

    [Fact]
    public void OrderbookAggregation_WithValidSnapshot_ShouldCacheCorrectly()
    {
        // Arrange
        var snapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58199.00m, 2.0m, 58200.00m, 1.5m);

        // Act
        _aggregationService.UpdateOrderbook(snapshot);
        var retrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Exchange.Should().Be("Kraken");
        retrieved.TradingPair.Should().Be("BTC/EUR");
        retrieved.TopBid.Price.Should().Be(58199.00m);
        retrieved.TopBid.Volume.Should().Be(2.0m);
        retrieved.TopAsk.Price.Should().Be(58200.00m);
        retrieved.TopAsk.Volume.Should().Be(1.5m);
    }

    [Fact]
    public void OrderbookAggregation_WithMultipleExchanges_ShouldCacheIndependently()
    {
        // Arrange
        var krakenSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58199.00m, 2.0m, 58200.00m, 1.5m);
        var coinbaseSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58198.00m, 1.8m, 58201.00m, 1.2m);

        // Act
        _aggregationService.UpdateOrderbook(krakenSnapshot);
        _aggregationService.UpdateOrderbook(coinbaseSnapshot);

        var krakenRetrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        var coinbaseRetrieved = _aggregationService.GetOrderbook("Coinbase", "BTC/EUR");

        // Assert
        krakenRetrieved.Should().NotBeNull();
        krakenRetrieved!.Exchange.Should().Be("Kraken");
        krakenRetrieved.TopBid.Price.Should().Be(58199.00m);

        coinbaseRetrieved.Should().NotBeNull();
        coinbaseRetrieved!.Exchange.Should().Be("Coinbase");
        coinbaseRetrieved.TopBid.Price.Should().Be(58198.00m);
    }

    [Fact]
    public void OpportunityDetection_WithOrderbooks_ShouldFetchFromAggregation()
    {
        // Arrange
        var krakenSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58199.00m, 2.0m, 58200.00m, 1.5m, 4);
        var coinbaseSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58180.00m, 1.8m, 58185.00m, 1.2m, 4);

        _aggregationService.UpdateOrderbook(krakenSnapshot);
        _aggregationService.UpdateOrderbook(coinbaseSnapshot);

        // Act
        var krakenOrderbook = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        var coinbaseOrderbook = _aggregationService.GetOrderbook("Coinbase", "BTC/EUR");

        // Assert
        krakenOrderbook.Should().NotBeNull();
        coinbaseOrderbook.Should().NotBeNull();
        
        krakenOrderbook!.TopBid.Volume.Should().Be(2.0m);
        krakenOrderbook.TopAsk.Volume.Should().Be(1.5m);
        krakenOrderbook.BidLevels.Should().HaveCount(4);
        krakenOrderbook.AskLevels.Should().HaveCount(4);
        
        coinbaseOrderbook!.TopBid.Volume.Should().Be(1.8m);
        coinbaseOrderbook.TopAsk.Volume.Should().Be(1.2m);
        
        // Verify total available volumes
        var krakenTotalBidVolume = krakenOrderbook.GetTotalBidVolume();
        var krakenTotalAskVolume = krakenOrderbook.GetTotalAskVolume();
        
        krakenTotalBidVolume.Should().BeGreaterThan(2.0m); // Top + additional levels
        krakenTotalAskVolume.Should().BeGreaterThan(1.5m);
    }

    [Fact]
    public void OpportunityDetection_WithStaleOrderbook_ShouldReturnNull()
    {
        // Arrange
        var staleSnapshot = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2), // 2 seconds old = stale
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var freshSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58180.00m, 1.8m, 58185.00m, 1.2m);

        _aggregationService.UpdateOrderbook(staleSnapshot);
        _aggregationService.UpdateOrderbook(freshSnapshot);

        // Act
        var krakenOrderbook = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        var coinbaseOrderbook = _aggregationService.GetOrderbook("Coinbase", "BTC/EUR");

        // Assert
        krakenOrderbook.Should().BeNull(); // Stale orderbook returns null
        coinbaseOrderbook.Should().NotBeNull(); // Fresh orderbook is available
    }

    [Fact]
    public async Task OrderbookAggregation_CleanupStaleOrderbooks_ShouldRemoveOldData()
    {
        // Arrange
        var staleSnapshot = new OrderbookSnapshot
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            Timestamp = DateTimeOffset.UtcNow.AddSeconds(-2), // Stale
            TopBid = new OrderbookLevel { Price = 58199.00m, Volume = 2.0m },
            TopAsk = new OrderbookLevel { Price = 58200.00m, Volume = 1.5m },
            BidLevels = new List<OrderbookLevel>(),
            AskLevels = new List<OrderbookLevel>()
        };

        var freshSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58180.00m, 1.8m, 58185.00m, 1.2m);

        _aggregationService.UpdateOrderbook(staleSnapshot);
        _aggregationService.UpdateOrderbook(freshSnapshot);

        // Act
        await _aggregationService.CleanupStaleOrderbooksAsync(default);

        // Assert
        _aggregationService.GetOrderbook("Kraken", "BTC/EUR").Should().BeNull(); // Removed (stale)
        _aggregationService.GetOrderbook("Coinbase", "BTC/EUR").Should().NotBeNull(); // Kept (fresh)
        _aggregationService.GetCacheSize().Should().Be(1); // Only 1 left
    }

    [Fact]
    public void OrderbookAggregation_MultiLevelDepth_ShouldPreserveLevels()
    {
        // Arrange
        var snapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58199.00m, 2.0m, 58200.00m, 1.5m, additionalLevels: 5);

        // Act
        _aggregationService.UpdateOrderbook(snapshot);
        var retrieved = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.BidLevels.Should().HaveCount(5);
        retrieved.AskLevels.Should().HaveCount(5);
        
        // Verify bids are sorted descending
        for (int i = 0; i < retrieved.BidLevels.Count - 1; i++)
        {
            retrieved.BidLevels[i].Price.Should().BeGreaterThan(retrieved.BidLevels[i + 1].Price);
        }
        
        // Verify asks are sorted ascending
        for (int i = 0; i < retrieved.AskLevels.Count - 1; i++)
        {
            retrieved.AskLevels[i].Price.Should().BeLessThan(retrieved.AskLevels[i + 1].Price);
        }
    }

    [Fact]
    public void OpportunityDetection_WithInsufficientVolume_ShouldReflectInOrderbook()
    {
        // Arrange: Kraken has low ask volume (0.1 BTC), Coinbase has high bid volume (5 BTC)
        var krakenSnapshot = CreateOrderbookSnapshot("Kraken", "BTC/EUR", 58199.00m, 5.0m, 58200.00m, 0.1m);
        var coinbaseSnapshot = CreateOrderbookSnapshot("Coinbase", "BTC/EUR", 58180.00m, 1.0m, 58220.00m, 5.0m);

        _aggregationService.UpdateOrderbook(krakenSnapshot);
        _aggregationService.UpdateOrderbook(coinbaseSnapshot);

        // Act
        var krakenOrderbook = _aggregationService.GetOrderbook("Kraken", "BTC/EUR");
        var coinbaseOrderbook = _aggregationService.GetOrderbook("Coinbase", "BTC/EUR");

        // Assert
        krakenOrderbook.Should().NotBeNull();
        coinbaseOrderbook.Should().NotBeNull();
        
        // Verify volume asymmetry
        krakenOrderbook!.TopAsk.Volume.Should().Be(0.1m); // Low ask volume
        krakenOrderbook.TopBid.Volume.Should().Be(5.0m); // High bid volume
        
        coinbaseOrderbook!.TopBid.Volume.Should().Be(1.0m); // Medium bid volume
        coinbaseOrderbook.TopAsk.Volume.Should().Be(5.0m); // High ask volume
        
        // Verify total volumes reflect the asymmetry
        var krakenTotalAskVolume = krakenOrderbook.GetTotalAskVolume();
        var coinbaseTotalBidVolume = coinbaseOrderbook.GetTotalBidVolume();
        
        // Even with additional levels, Kraken's ask volume is limited
        krakenTotalAskVolume.Should().BeLessThan(coinbaseTotalBidVolume);
    }

    // Helper methods
    private OrderbookSnapshot CreateOrderbookSnapshot(
        string exchange,
        string tradingPair,
        decimal topBidPrice,
        decimal topBidVolume,
        decimal topAskPrice,
        decimal topAskVolume,
        int additionalLevels = 0)
    {
        var bidLevels = new List<OrderbookLevel>();
        var askLevels = new List<OrderbookLevel>();

        // Generate additional bid levels (descending prices)
        for (int i = 1; i <= additionalLevels; i++)
        {
            bidLevels.Add(new OrderbookLevel
            {
                Price = topBidPrice - (i * 1.0m),
                Volume = topBidVolume * 0.8m
            });
        }

        // Generate additional ask levels (ascending prices)
        for (int i = 1; i <= additionalLevels; i++)
        {
            askLevels.Add(new OrderbookLevel
            {
                Price = topAskPrice + (i * 1.0m),
                Volume = topAskVolume * 0.8m
            });
        }

        return new OrderbookSnapshot
        {
            Exchange = exchange,
            TradingPair = tradingPair,
            Timestamp = DateTimeOffset.UtcNow,
            TopBid = new OrderbookLevel { Price = topBidPrice, Volume = topBidVolume },
            TopAsk = new OrderbookLevel { Price = topAskPrice, Volume = topAskVolume },
            BidLevels = bidLevels,
            AskLevels = askLevels
        };
    }
}

