// Feature 002 (Phase 8 - T086): Filtering and Sorting Benchmarks
// Benchmarks frontend filtering and sorting operations for 100, 500, 1000 opportunities

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using Cryptar.Shared.DTOs;

namespace Cryptar.Benchmarks;

/// <summary>
/// Benchmarks for opportunity filtering and sorting operations.
/// Tests performance with 100, 500, and 1000 opportunities.
/// Target: <50ms for 100 opportunities
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class OpportunityFilterBenchmarks
{
    private List<ArbitrageOpportunityDto> _opportunities100 = null!;
    private List<ArbitrageOpportunityDto> _opportunities500 = null!;
    private List<ArbitrageOpportunityDto> _opportunities1000 = null!;
    
    // Filter criteria (inline to avoid Blazor WASM dependency)
    private HashSet<string> _selectedPairs = null!;
    private HashSet<string> _selectedExchangeCombos = null!;
    private HashSet<ViabilityStatus> _selectedStatuses = null!;
    private const decimal MinProfitThreshold = 0.1m;

    [GlobalSetup]
    public void Setup()
    {
        _opportunities100 = GenerateOpportunities(100);
        _opportunities500 = GenerateOpportunities(500);
        _opportunities1000 = GenerateOpportunities(1000);

        // Complex filter: multiple criteria
        _selectedPairs = new HashSet<string> { "BTC/EUR", "ETH/EUR" };
        _selectedExchangeCombos = new HashSet<string> { "Kraken↔Coinbase", "Bitvavo↔Coinbase" };
        _selectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable };
    }

    // ========== Filtering Benchmarks ==========

    [Benchmark(Description = "Filter 100 opportunities (complex filter)")]
    public int Filter_100_Complex()
    {
        return _opportunities100.Where(o => ApplyFilter(o)).Count();
    }

    [Benchmark(Description = "Filter 500 opportunities (complex filter)")]
    public int Filter_500_Complex()
    {
        return _opportunities500.Where(o => ApplyFilter(o)).Count();
    }

    [Benchmark(Description = "Filter 1000 opportunities (complex filter)")]
    public int Filter_1000_Complex()
    {
        return _opportunities1000.Where(o => ApplyFilter(o)).Count();
    }
    
    /// <summary>
    /// Inline filter logic (matches OpportunityFilter.Matches)
    /// </summary>
    private bool ApplyFilter(ArbitrageOpportunityDto o)
    {
        if (_selectedPairs.Any() && !_selectedPairs.Contains(o.TradingPair))
            return false;
        if (_selectedExchangeCombos.Any() && !_selectedExchangeCombos.Contains(o.ExchangeCombinationId))
            return false;
        if (_selectedStatuses.Any() && !_selectedStatuses.Contains(o.ViabilityStatus))
            return false;
        if (o.EstimatedProfitPercent < MinProfitThreshold)
            return false;
        return true;
    }

    // ========== Sorting Benchmarks ==========

    [Benchmark(Description = "Sort 100 opportunities by Net Profit %")]
    public List<ArbitrageOpportunityDto> Sort_100_ByNetProfit()
    {
        return _opportunities100.OrderByDescending(o => o.EstimatedProfitPercent).ToList();
    }

    [Benchmark(Description = "Sort 500 opportunities by Net Profit %")]
    public List<ArbitrageOpportunityDto> Sort_500_ByNetProfit()
    {
        return _opportunities500.OrderByDescending(o => o.EstimatedProfitPercent).ToList();
    }

    [Benchmark(Description = "Sort 1000 opportunities by Net Profit %")]
    public List<ArbitrageOpportunityDto> Sort_1000_ByNetProfit()
    {
        return _opportunities1000.OrderByDescending(o => o.EstimatedProfitPercent).ToList();
    }

    [Benchmark(Description = "Sort 100 opportunities by Timestamp")]
    public List<ArbitrageOpportunityDto> Sort_100_ByTimestamp()
    {
        return _opportunities100.OrderByDescending(o => o.DetectedAt).ToList();
    }

    [Benchmark(Description = "Sort 500 opportunities by Timestamp")]
    public List<ArbitrageOpportunityDto> Sort_500_ByTimestamp()
    {
        return _opportunities500.OrderByDescending(o => o.DetectedAt).ToList();
    }

    // ========== Combined Filter + Sort Benchmarks ==========

    [Benchmark(Description = "Filter + Sort 100 opportunities")]
    public List<ArbitrageOpportunityDto> FilterAndSort_100()
    {
        return _opportunities100
            .Where(o => ApplyFilter(o))
            .OrderByDescending(o => o.EstimatedProfitPercent)
            .ToList();
    }

    [Benchmark(Description = "Filter + Sort 500 opportunities")]
    public List<ArbitrageOpportunityDto> FilterAndSort_500()
    {
        return _opportunities500
            .Where(o => ApplyFilter(o))
            .OrderByDescending(o => o.EstimatedProfitPercent)
            .ToList();
    }

    [Benchmark(Description = "Filter + Sort 1000 opportunities")]
    public List<ArbitrageOpportunityDto> FilterAndSort_1000()
    {
        return _opportunities1000
            .Where(o => ApplyFilter(o))
            .OrderByDescending(o => o.EstimatedProfitPercent)
            .ToList();
    }

    // ========== Helper Methods ==========

    private static List<ArbitrageOpportunityDto> GenerateOpportunities(int count)
    {
        var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
        var tradingPairs = new[] { "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD" };
        var viabilityStatuses = new[] 
        { 
            ViabilityStatus.Viable, 
            ViabilityStatus.NonViable, 
            ViabilityStatus.Loss 
        };

        var random = new Random(42); // Fixed seed for reproducibility
        var opportunities = new List<ArbitrageOpportunityDto>(count);

        for (int i = 0; i < count; i++)
        {
            var buyExchange = exchanges[random.Next(exchanges.Length)];
            var sellExchange = exchanges[(Array.IndexOf(exchanges, buyExchange) + 1) % exchanges.Length];
            var tradingPair = tradingPairs[random.Next(tradingPairs.Length)];
            var viabilityStatus = viabilityStatuses[random.Next(viabilityStatuses.Length)];

            var basePrice = tradingPair.StartsWith("BTC") ? 50000m : 3000m;
            var buyPrice = basePrice + (decimal)random.NextDouble() * 100;
            var sellPrice = buyPrice + (decimal)random.NextDouble() * 500;

            var grossSpread = ((sellPrice - buyPrice) / buyPrice) * 100;
            var totalFees = 0.26m + 0.60m; // Kraken + Coinbase
            var netProfit = grossSpread - totalFees;

            opportunities.Add(new ArbitrageOpportunityDto
            {
                Id = Guid.NewGuid(),
                TradingPair = tradingPair,
                BuyExchange = buyExchange,
                SellExchange = sellExchange,
                ExchangeCombinationId = $"{buyExchange}↔{sellExchange}",
                BuyPrice = buyPrice,
                SellPrice = sellPrice,
                SpreadPercent = grossSpread,
                EstimatedProfitPercent = netProfit,
                BuyFeeAmount = buyPrice * 0.0026m,
                SellFeeAmount = sellPrice * 0.0060m,
                ProfitPerBtc = netProfit * buyPrice / 100,
                DetectedAt = DateTimeOffset.UtcNow.AddSeconds(-i),
                ViabilityStatus = viabilityStatus
            });
        }

        return opportunities;
    }
}

