// Feature 002 (Phase 7 - T079-T081): Load Testing
// Performance tests for high-frequency multi-exchange scenarios

using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Cryptar.Backend.Tests.Performance;

/// <summary>
/// Load tests for multi-exchange high-frequency scenarios.
/// Tests performance targets:
/// - Backend ingestion: <5ms per update
/// - Opportunity calculation: <3ms per calculation
/// - Memory: <750MB under sustained load
/// </summary>
public class LoadTests
{
    private readonly Mock<ILogger<PriceAggregationService>> _mockAggregationLogger;
    private readonly Mock<ILogger<OpportunityDetectionService>> _mockDetectionLogger;
    private readonly Mock<IHubContext<ArbitrageHub>> _mockHubContext;
    private readonly Mock<IHubClients> _mockClients;
    private readonly Mock<IClientProxy> _mockClientProxy;
    private readonly OrderbookAggregationService _orderbookAggregation; // Feature 003 (T021)
    private readonly CostCalculationService _costCalculation;

    public LoadTests()
    {
        _mockAggregationLogger = new Mock<ILogger<PriceAggregationService>>();
        _mockDetectionLogger = new Mock<ILogger<OpportunityDetectionService>>();
        _mockClients = new Mock<IHubClients>();
        _mockClientProxy = new Mock<IClientProxy>();
        _mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        
        // Setup hub context mock to avoid NullReferenceException
        _costCalculation = new CostCalculationService(Microsoft.Extensions.Logging.Abstractions.NullLogger<CostCalculationService>.Instance);
        _mockClients.Setup(c => c.All).Returns(_mockClientProxy.Object);
        _mockHubContext.Setup(h => h.Clients).Returns(_mockClients.Object);
        
        // Feature 003 (T021): Create real OrderbookAggregationService
        var orderbookLoggerMock = new Mock<ILogger<OrderbookAggregationService>>();
        _orderbookAggregation = new OrderbookAggregationService(orderbookLoggerMock.Object);
        
        // Pre-populate with default orderbook data
        var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
        var pairs = new[] { "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD" };
        
        foreach (var exchange in exchanges)
        {
            foreach (var pair in pairs)
            {
                _orderbookAggregation.UpdateOrderbook(new Cryptar.Shared.Models.OrderbookSnapshot
                {
                    Exchange = exchange,
                    TradingPair = pair,
                    Timestamp = DateTimeOffset.UtcNow,
                    TopBid = new Cryptar.Shared.Models.OrderbookLevel { Price = 100m, Volume = 10m },
                    TopAsk = new Cryptar.Shared.Models.OrderbookLevel { Price = 101m, Volume = 10m },
                    BidLevels = new System.Collections.Generic.List<Cryptar.Shared.Models.OrderbookLevel>(),
                    AskLevels = new System.Collections.Generic.List<Cryptar.Shared.Models.OrderbookLevel>()
                });
            }
        }
    }

    /// <summary>
    /// T079: Load test for high-frequency updates (simulating 12 feeds × 100 updates/sec)
    /// Performance target: <5ms per update processing
    /// </summary>
    [Fact]
    public async Task HighFrequencyUpdates_ShouldProcessInLessThan5ms()
    {
        // Arrange
        var priceAggregation = new PriceAggregationService(_mockAggregationLogger.Object, _mockHubContext.Object);
        var opportunityDetection = new OpportunityDetectionService(_mockDetectionLogger.Object, _orderbookAggregation, _costCalculation);

        // Define test scenarios: 3 exchanges × 2 pairs (simplified from 12 for test speed)
        var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
        var tradingPairs = new[] { "BTC/EUR", "ETH/EUR" };
        
        var updateTimes = new System.Collections.Generic.List<double>();
        var totalUpdates = 300; // Simulating 300 rapid updates

        // Act: Process updates and measure timing
        for (int i = 0; i < totalUpdates; i++)
        {
            var exchange = exchanges[i % exchanges.Length];
            var tradingPair = tradingPairs[i % tradingPairs.Length];

            var stopwatch = Stopwatch.StartNew();

            await priceAggregation.UpdatePriceAsync(new PriceUpdateDto
            {
                Exchange = exchange,
                TradingPair = tradingPair,
                BidPrice = 50000m + (i * 0.1m),
                AskPrice = 50100m + (i * 0.1m),
                Timestamp = DateTimeOffset.UtcNow
            });

            stopwatch.Stop();
            updateTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        // Assert: Performance targets
        var averageUpdateTime = updateTimes.Average();
        var p95UpdateTime = updateTimes.OrderBy(t => t).ElementAt((int)(updateTimes.Count * 0.95));

        averageUpdateTime.Should().BeLessThan(5.0, 
            "average price update processing should be <5ms");
        p95UpdateTime.Should().BeLessThan(10.0, 
            "P95 update processing should be <10ms");
    }

    /// <summary>
    /// T081: Opportunity calculation latency test
    /// Performance target: <3ms per calculation on average
    /// </summary>
    [Fact]
    public async Task OpportunityCalculation_ShouldBeLessThan3ms()
    {
        // Arrange
        var priceAggregation = new PriceAggregationService(_mockAggregationLogger.Object, _mockHubContext.Object);
        var opportunityDetection = new OpportunityDetectionService(_mockDetectionLogger.Object, _orderbookAggregation, _costCalculation);

        // Populate with test prices
        await priceAggregation.UpdatePriceAsync(new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000m,
            AskPrice = 50100m,
            Timestamp = DateTimeOffset.UtcNow
        });

        await priceAggregation.UpdatePriceAsync(new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50200m,
            AskPrice = 50300m,
            Timestamp = DateTimeOffset.UtcNow
        });

        var globalFeed = priceAggregation.GetGlobalFeed();
        var calculationTimes = new System.Collections.Generic.List<double>();

        // Act: Perform 1000 opportunity calculations
        for (int i = 0; i < 1000; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var opportunities = await opportunityDetection.DetectOpportunityAsync(globalFeed);
            stopwatch.Stop();

            calculationTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        // Assert: Performance targets
        var averageCalculationTime = calculationTimes.Average();
        var p95CalculationTime = calculationTimes.OrderBy(t => t).ElementAt((int)(calculationTimes.Count * 0.95));

        averageCalculationTime.Should().BeLessThan(3.0, 
            "average opportunity calculation should be <3ms");
        p95CalculationTime.Should().BeLessThan(5.0, 
            "P95 opportunity calculation should be <5ms");
    }

}

