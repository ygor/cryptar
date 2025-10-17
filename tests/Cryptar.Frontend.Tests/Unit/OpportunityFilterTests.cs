namespace Cryptar.Frontend.Tests.Unit;

using System;
using System.Collections.Generic;
using Cryptar.Frontend.Models;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

/// <summary>
/// Unit tests for OpportunityFilter (Feature 002 - Phase 4 - T038).
/// Tests filtering by trading pair, exchange combination, viability status, and profit threshold.
/// </summary>
public class OpportunityFilterTests
{
    [Fact]
    public void Matches_ShouldReturnTrue_WhenNoFiltersApplied()
    {
        // Arrange
        var filter = new OpportunityFilter();
        var opportunity = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);

        // Act
        var matches = filter.Matches(opportunity);

        // Assert
        matches.Should().BeTrue("no filters applied should match all opportunities");
    }

    [Fact]
    public void Matches_ShouldFilterByTradingPair()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR", "ETH/EUR" }
        };

        var btcOpp = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var ethOpp = CreateTestOpportunity("ETH/USD", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);

        // Act & Assert
        filter.Matches(btcOpp).Should().BeTrue("BTC/EUR is in selected pairs");
        filter.Matches(ethOpp).Should().BeFalse("ETH/USD is not in selected pairs");
    }

    [Fact]
    public void Matches_ShouldFilterByExchangeCombination()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            SelectedExchangeCombinations = new HashSet<string> { "Kraken↔Coinbase" }
        };

        var krakenCoinbase = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var bitvavoKraken = CreateTestOpportunity("BTC/EUR", "Bitvavo↔Kraken", ViabilityStatus.Viable, 1.5m);

        // Act & Assert
        filter.Matches(krakenCoinbase).Should().BeTrue("Kraken↔Coinbase is selected");
        filter.Matches(bitvavoKraken).Should().BeFalse("Bitvavo↔Kraken is not selected");
    }

    [Fact]
    public void Matches_ShouldFilterByViabilityStatus()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            SelectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable }
        };

        var viable = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var nonViable = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.NonViable, 0.2m);
        var loss = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Loss, -0.5m);

        // Act & Assert
        filter.Matches(viable).Should().BeTrue("Viable status is selected");
        filter.Matches(nonViable).Should().BeFalse("NonViable status is not selected");
        filter.Matches(loss).Should().BeFalse("Loss status is not selected");
    }

    [Fact]
    public void Matches_ShouldFilterByMinimumProfitThreshold()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            MinProfitThreshold = 1.0m // 1% minimum
        };

        var highProfit = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var lowProfit = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.NonViable, 0.5m);

        // Act & Assert
        filter.Matches(highProfit).Should().BeTrue("1.5% profit is above 1.0% threshold");
        filter.Matches(lowProfit).Should().BeFalse("0.5% profit is below 1.0% threshold");
    }

    [Fact]
    public void Matches_ShouldCombineMultipleFilters()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR" },
            SelectedExchangeCombinations = new HashSet<string> { "Kraken↔Coinbase" },
            SelectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable },
            MinProfitThreshold = 1.0m
        };

        var matchesAll = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var wrongPair = CreateTestOpportunity("ETH/USD", "Kraken↔Coinbase", ViabilityStatus.Viable, 1.5m);
        var wrongExchange = CreateTestOpportunity("BTC/EUR", "Bitvavo↔Kraken", ViabilityStatus.Viable, 1.5m);
        var wrongStatus = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.NonViable, 1.5m);
        var lowProfit = CreateTestOpportunity("BTC/EUR", "Kraken↔Coinbase", ViabilityStatus.Viable, 0.5m);

        // Act & Assert
        filter.Matches(matchesAll).Should().BeTrue("matches all filter criteria");
        filter.Matches(wrongPair).Should().BeFalse("wrong trading pair");
        filter.Matches(wrongExchange).Should().BeFalse("wrong exchange combination");
        filter.Matches(wrongStatus).Should().BeFalse("wrong viability status");
        filter.Matches(lowProfit).Should().BeFalse("profit below threshold");
    }

    [Fact]
    public void ActiveFilterCount_ShouldCountActiveFilters()
    {
        // Arrange
        var noFilters = new OpportunityFilter();
        var oneFilter = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR" }
        };
        var allFilters = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR" },
            SelectedExchangeCombinations = new HashSet<string> { "Kraken↔Coinbase" },
            SelectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable },
            MinProfitThreshold = 1.0m
        };

        // Act & Assert
        noFilters.ActiveFilterCount().Should().Be(0, "no filters applied");
        oneFilter.ActiveFilterCount().Should().Be(1, "one filter applied");
        allFilters.ActiveFilterCount().Should().Be(4, "all four filter types applied");
    }

    [Fact]
    public void Clear_ShouldResetAllFilters()
    {
        // Arrange
        var filter = new OpportunityFilter
        {
            SelectedPairs = new HashSet<string> { "BTC/EUR" },
            SelectedExchangeCombinations = new HashSet<string> { "Kraken↔Coinbase" },
            SelectedStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable },
            MinProfitThreshold = 1.0m,
            SortBy = "Spread",
            SortDirection = "Asc"
        };

        // Act
        var cleared = filter.Clear();

        // Assert
        cleared.SelectedPairs.Should().BeEmpty();
        cleared.SelectedExchangeCombinations.Should().BeEmpty();
        cleared.SelectedStatuses.Should().BeEmpty();
        cleared.MinProfitThreshold.Should().Be(-2m); // Updated default
        cleared.SortBy.Should().Be("NetProfit", "default sort");
        cleared.SortDirection.Should().Be("Desc", "default direction");
    }

    [Fact]
    public void WithPairs_ShouldUpdateSelectedPairs()
    {
        // Arrange
        var filter = new OpportunityFilter();
        var newPairs = new HashSet<string> { "BTC/EUR", "ETH/EUR" };

        // Act
        var updated = filter.WithPairs(newPairs);

        // Assert
        updated.SelectedPairs.Should().BeEquivalentTo(newPairs);
        filter.SelectedPairs.Should().BeEmpty("original should be unchanged");
    }

    [Fact]
    public void WithExchangeCombinations_ShouldUpdateSelectedCombinations()
    {
        // Arrange
        var filter = new OpportunityFilter();
        var newCombinations = new HashSet<string> { "Kraken↔Coinbase", "Bitvavo↔Kraken" };

        // Act
        var updated = filter.WithExchangeCombinations(newCombinations);

        // Assert
        updated.SelectedExchangeCombinations.Should().BeEquivalentTo(newCombinations);
        filter.SelectedExchangeCombinations.Should().BeEmpty("original should be unchanged");
    }

    [Fact]
    public void WithStatuses_ShouldUpdateSelectedStatuses()
    {
        // Arrange
        var filter = new OpportunityFilter();
        var newStatuses = new HashSet<ViabilityStatus> { ViabilityStatus.Viable, ViabilityStatus.NonViable };

        // Act
        var updated = filter.WithStatuses(newStatuses);

        // Assert
        updated.SelectedStatuses.Should().BeEquivalentTo(newStatuses);
        filter.SelectedStatuses.Should().BeEmpty("original should be unchanged");
    }

    [Fact]
    public void WithProfitThreshold_ShouldUpdateThreshold()
    {
        // Arrange
        var filter = new OpportunityFilter();

        // Act
        var updated = filter.WithProfitThreshold(2.5m);

        // Assert
        updated.MinProfitThreshold.Should().Be(2.5m);
        filter.MinProfitThreshold.Should().Be(-2m, "original should be unchanged"); // Updated default
    }

    [Fact]
    public void WithSorting_ShouldUpdateSortCriteria()
    {
        // Arrange
        var filter = new OpportunityFilter();

        // Act
        var updated = filter.WithSorting("Spread", "Asc");

        // Assert
        updated.SortBy.Should().Be("Spread");
        updated.SortDirection.Should().Be("Asc");
        filter.SortBy.Should().Be("NetProfit", "original should be unchanged");
        filter.SortDirection.Should().Be("Desc", "original should be unchanged");
    }

    #region Helper Methods

    private static ArbitrageOpportunityDto CreateTestOpportunity(
        string tradingPair,
        string exchangeCombination,
        ViabilityStatus status,
        decimal profitPercent)
    {
        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            TradingPair = tradingPair,
            ExchangeCombinationId = exchangeCombination,
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            BuyPrice = 50000m,
            SellPrice = 50000m * (1 + profitPercent / 100m),
            SpreadPercent = profitPercent + 0.86m,
            EstimatedProfitPercent = profitPercent,
            ProfitPerBtc = profitPercent * 500,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = status
        };
    }

    #endregion
}

