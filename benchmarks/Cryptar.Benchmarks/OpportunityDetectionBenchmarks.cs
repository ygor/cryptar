// Feature 002 (Phase 8 - T087): Opportunity Detection Benchmarks
// Benchmarks opportunity calculation for multi-exchange scenarios

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Cryptar.Benchmarks;

/// <summary>
/// Benchmarks for opportunity detection across multiple exchanges.
/// Tests calculation for 12 opportunities (3 combos × 4 pairs) and
/// 100 opportunities (10 combos × 10 pairs for future scalability).
/// Target: <3ms per calculation
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class OpportunityDetectionBenchmarks
{
    private PriceAggregationService _priceAggregation = null!;
    private OpportunityDetectionService _opportunityDetection = null!;
    private PriceFeed _feed12Prices = null!; // 3 exchanges × 4 pairs = 12 prices
    private PriceFeed _feed100Prices = null!; // 10 exchanges × 10 pairs = 100 prices

    [GlobalSetup]
    public async Task Setup()
    {
        // Setup mocks for services
        var mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var orderbookAggregation = new OrderbookAggregationService(NullLogger<OrderbookAggregationService>.Instance);
        var costCalc = new CostCalculationService(NullLogger<CostCalculationService>.Instance);

        _priceAggregation = new PriceAggregationService(NullLogger<PriceAggregationService>.Instance, mockHubContext.Object);
        _opportunityDetection = new OpportunityDetectionService(NullLogger<OpportunityDetectionService>.Instance, orderbookAggregation, costCalc);

        // Setup 1: 3 exchanges × 4 pairs = 12 prices (realistic current scenario)
        _feed12Prices = await SetupRealisticFeed();

        // Setup 2: 10 exchanges × 10 pairs = 100 prices (future scalability test)
        _feed100Prices = await SetupScalabilityFeed();
    }

    // ========== Realistic Scenario Benchmarks (12 prices) ==========

    [Benchmark(Description = "Detect opportunity (3 exchanges × 4 pairs = 12 prices)")]
    public async Task<int> DetectOpportunity_12Prices()
    {
        var results = await _opportunityDetection.DetectOpportunityAsync(_feed12Prices);
        return results.Count;
    }

    [Benchmark(Description = "Detect opportunity 10 times (12 prices)")]
    public async Task<int> DetectOpportunity_10Times_12Prices()
    {
        int count = 0;
        for (int i = 0; i < 10; i++)
        {
            var results = await _opportunityDetection.DetectOpportunityAsync(_feed12Prices);
            count += results.Count;
        }
        return count;
    }

    [Benchmark(Description = "Detect opportunity 100 times (12 prices)")]
    public async Task<int> DetectOpportunity_100Times_12Prices()
    {
        int count = 0;
        for (int i = 0; i < 100; i++)
        {
            var results = await _opportunityDetection.DetectOpportunityAsync(_feed12Prices);
            count += results.Count;
        }
        return count;
    }

    // ========== Scalability Benchmarks (100 prices) ==========

    [Benchmark(Description = "Detect opportunity (10 exchanges × 10 pairs = 100 prices)")]
    public async Task<int> DetectOpportunity_100Prices()
    {
        var results = await _opportunityDetection.DetectOpportunityAsync(_feed100Prices);
        return results.Count;
    }

    [Benchmark(Description = "Detect opportunity 10 times (100 prices)")]
    public async Task<int> DetectOpportunity_10Times_100Prices()
    {
        int count = 0;
        for (int i = 0; i < 10; i++)
        {
            var results = await _opportunityDetection.DetectOpportunityAsync(_feed100Prices);
            count += results.Count;
        }
        return count;
    }

    // ========== Helper Methods ==========

    /// <summary>
    /// Setup realistic feed: 3 exchanges × 4 trading pairs = 12 prices
    /// </summary>
    private async Task<PriceFeed> SetupRealisticFeed()
    {
        var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
        var tradingPairs = new[] { "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD" };

        var mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var aggregation = new PriceAggregationService(NullLogger<PriceAggregationService>.Instance, mockHubContext.Object);
        var random = new Random(42);

        foreach (var exchange in exchanges)
        {
            foreach (var pair in tradingPairs)
            {
                var basePrice = pair.StartsWith("BTC") ? 50000m : 3000m;
                var spread = (decimal)random.NextDouble() * 100;

                await aggregation.UpdatePriceAsync(new PriceUpdateDto
                {
                    Exchange = exchange,
                    TradingPair = pair,
                    BidPrice = basePrice + spread,
                    AskPrice = basePrice + spread + 50,
                    Timestamp = DateTimeOffset.UtcNow
                });
            }
        }

        return aggregation.GetGlobalFeed();
    }

    /// <summary>
    /// Setup scalability feed: 10 exchanges × 10 trading pairs = 100 prices
    /// </summary>
    private async Task<PriceFeed> SetupScalabilityFeed()
    {
        var exchanges = new[] 
        { 
            "Kraken", "Coinbase", "Bitvavo", "Binance", "Gemini", 
            "Bitfinex", "Huobi", "OKX", "KuCoin", "Gate.io" 
        };
        
        var tradingPairs = new[] 
        { 
            "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD", "BTC/GBP",
            "ETH/GBP", "XRP/EUR", "LTC/EUR", "ADA/EUR", "DOT/EUR"
        };

        var mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var aggregation = new PriceAggregationService(NullLogger<PriceAggregationService>.Instance, mockHubContext.Object);
        var random = new Random(42);

        foreach (var exchange in exchanges)
        {
            foreach (var pair in tradingPairs)
            {
                var basePrice = pair.StartsWith("BTC") ? 50000m : 
                                pair.StartsWith("ETH") ? 3000m : 
                                pair.StartsWith("XRP") ? 0.5m :
                                pair.StartsWith("LTC") ? 100m :
                                pair.StartsWith("ADA") ? 0.4m : 0.5m;
                
                var spread = (decimal)random.NextDouble() * 100;

                await aggregation.UpdatePriceAsync(new PriceUpdateDto
                {
                    Exchange = exchange,
                    TradingPair = pair,
                    BidPrice = basePrice + spread,
                    AskPrice = basePrice + spread + 50,
                    Timestamp = DateTimeOffset.UtcNow
                });
            }
        }

        return aggregation.GetGlobalFeed();
    }
}

