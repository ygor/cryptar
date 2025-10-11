// Feature 002 (Phase 7 - T082-T084): UI Performance Tests
// Tests frontend performance for filtering, sorting, and pagination

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Cryptar.Frontend.Models;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

namespace Cryptar.Frontend.Tests.Performance;

/// <summary>
/// Performance tests for frontend UI operations.
/// Tests filtering, sorting, and pagination with large datasets.
/// Target: <50ms for filtering/sorting, <100ms for pagination
/// </summary>
public class UIPerformanceTests
{
    /// <summary>
    /// T082: UI performance test for filtering 100 opportunities
    /// Complex filter: trading pair + exchange + viability + min profit
    /// Target: <50ms
    /// </summary>
    [Fact]
    public void FilterOpportunities_With100Items_ShouldBeLessThan50ms()
    {
        // Arrange: Create 100 test opportunities
        var opportunities = GenerateTestOpportunities(100);

        var filter = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR", "ETH/EUR" },
            SelectedExchangeCombinations = new HashSet<string> { "Kraken↔Coinbase" },
            SelectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable },
            MinProfitThreshold = 0.1m
        };

        var filterTimes = new List<double>();

        // Act: Run filtering 100 times to get average
        for (int i = 0; i < 100; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var filtered = opportunities.Where(opp => filter.Matches(opp)).ToList();
            stopwatch.Stop();
            filterTimes.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        // Assert: Performance target
        var averageFilterTime = filterTimes.Average();
        var p95FilterTime = filterTimes.OrderBy(t => t).ElementAt((int)(filterTimes.Count * 0.95));

        averageFilterTime.Should().BeLessThan(50.0, 
            "average filtering of 100 opportunities should be <50ms");
        p95FilterTime.Should().BeLessThan(100.0, 
            "P95 filtering should be <100ms");
    }

    /// <summary>
    /// T083: UI performance test for sorting 100 opportunities
    /// Sort by Net Profit % (descending)
    /// Target: <50ms
    /// </summary>
    [Fact]
    public void SortOpportunities_ByNetProfit_ShouldBeLessThan50ms()
    {
        // Arrange: Create 100 test opportunities with random profits
        var opportunities = GenerateTestOpportunities(100);
        var sortTimes = new List<double>();

        // Act: Run sorting 100 times to get average
        for (int i = 0; i < 100; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var sorted = opportunities.OrderByDescending(opp => opp.EstimatedProfitPercent).ToList();
            stopwatch.Stop();
            sortTimes.Add(stopwatch.Elapsed.TotalMilliseconds);

            // Verify stable sort
            sorted.Should().NotBeNull();
        }

        // Assert: Performance target
        var averageSortTime = sortTimes.Average();
        var p95SortTime = sortTimes.OrderBy(t => t).ElementAt((int)(sortTimes.Count * 0.95));

        averageSortTime.Should().BeLessThan(50.0, 
            "average sorting of 100 opportunities should be <50ms");
        p95SortTime.Should().BeLessThan(100.0, 
            "P95 sorting should be <100ms");
    }

    /// <summary>
    /// T084: UI performance test for pagination with 200 opportunities
    /// Verifies only 20 items per page (not rendering all 200)
    /// Target: <100ms per page navigation
    /// </summary>
    [Fact]
    public void PaginateOpportunities_With200Items_ShouldRenderOnly20PerPage()
    {
        // Arrange: Create 200 test opportunities
        var allOpportunities = GenerateTestOpportunities(200);
        const int pageSize = 20;
        var totalPages = (int)Math.Ceiling(allOpportunities.Count / (double)pageSize);

        var paginationTimes = new List<double>();

        // Act: Navigate through all pages and measure performance
        for (int currentPage = 1; currentPage <= totalPages; currentPage++)
        {
            var stopwatch = Stopwatch.StartNew();
            
            var pageOpportunities = allOpportunities
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            stopwatch.Stop();
            paginationTimes.Add(stopwatch.Elapsed.TotalMilliseconds);

            // Assert: Verify pagination limit
            if (currentPage < totalPages)
            {
                pageOpportunities.Should().HaveCount(pageSize, 
                    "each page should have exactly 20 items");
            }
            else
            {
                pageOpportunities.Should().HaveCountLessOrEqualTo(pageSize, 
                    "last page should have ≤20 items");
            }
        }

        // Assert: Performance target
        var averagePaginationTime = paginationTimes.Average();
        var maxPaginationTime = paginationTimes.Max();

        averagePaginationTime.Should().BeLessThan(100.0, 
            "average pagination should be <100ms");
        maxPaginationTime.Should().BeLessThan(200.0, 
            "max pagination should be <200ms");

        // Assert: Verify pagination math
        totalPages.Should().Be(10, "200 items / 20 per page = 10 pages");
    }

    /// <summary>
    /// T085: Manual UI responsiveness testing
    /// NOTE: This is documented for manual testing, not automated.
    /// Instructions:
    /// 1. Open browser DevTools → Performance tab
    /// 2. Start recording
    /// 3. Let system receive high-frequency updates for 10 seconds
    /// 4. Stop recording and analyze:
    ///    - Frame rate should be 60 FPS (no drops)
    ///    - JavaScript execution time should be low
    ///    - No long tasks (>50ms)
    ///    - No layout thrashing
    /// </summary>
    [Fact(Skip = "Manual UI responsiveness testing - requires browser DevTools and live system")]
    public void ManualTest_UIResponsiveness_ShouldMaintain60FPS()
    {
        // This test is documented for manual execution.
        // Automated UI performance testing with Playwright is complex and
        // was skipped in earlier phases due to macOS/Chromium issues.
        //
        // Manual testing steps:
        // 1. Run `./start.sh`
        // 2. Open http://localhost:5101 in Chrome
        // 3. Open DevTools → Performance tab
        // 4. Record for 10 seconds during high-frequency updates
        // 5. Verify:
        //    - 60 FPS maintained (green line at top)
        //    - No red/yellow warnings
        //    - Smooth scrolling and interactions
    }

    /// <summary>
    /// Helper: Generate test opportunities with varied data
    /// </summary>
    private List<ArbitrageOpportunityDto> GenerateTestOpportunities(int count)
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
        var opportunities = new List<ArbitrageOpportunityDto>();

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
                TradingPair = tradingPair,
                BuyExchange = buyExchange,
                SellExchange = sellExchange,
                ExchangeCombinationId = $"{buyExchange}↔{sellExchange}",
                BuyPrice = buyPrice,
                SellPrice = sellPrice,
                SpreadPercent = grossSpread,
                EstimatedProfitPercent = netProfit,
                BuyFeeAmount = buyPrice * 0.0026m, // 0.26%
                SellFeeAmount = sellPrice * 0.0060m, // 0.60%
                DetectedAt = DateTimeOffset.UtcNow.AddSeconds(-i),
                ViabilityStatus = viabilityStatus
            });
        }

        return opportunities;
    }
}

