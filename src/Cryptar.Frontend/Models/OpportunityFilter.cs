namespace Cryptar.Frontend.Models;

using Cryptar.Shared.DTOs;

/// <summary>
/// Feature 002 (Phase 4 - T037): Filter criteria for arbitrage opportunities.
/// Supports filtering by trading pair, exchange combination, viability status, and profit threshold.
/// </summary>
public record OpportunityFilter
{
    /// <summary>
    /// Selected trading pairs (empty = all pairs)
    /// </summary>
    public HashSet<string> SelectedPairs { get; init; } = new();

    /// <summary>
    /// Selected exchange combinations (empty = all combinations)
    /// e.g., "Kraken↔Coinbase", "Bitvavo↔Kraken"
    /// </summary>
    public HashSet<string> SelectedExchangeCombinations { get; init; } = new();

    /// <summary>
    /// Selected viability statuses (empty = all statuses)
    /// </summary>
    public HashSet<ViabilityStatus> SelectedStatuses { get; init; } = new();

    /// <summary>
    /// Minimum profit threshold percentage (e.g., 0.5 = 0.5%)
    /// Default: -100 (show all opportunities including losses)
    /// </summary>
    public decimal MinProfitThreshold { get; init; } = -100m;

    /// <summary>
    /// Sort criteria: "NetProfit", "Timestamp", "Spread", "AbsoluteProfit"
    /// </summary>
    public string SortBy { get; init; } = "NetProfit";

    /// <summary>
    /// Sort direction: "Asc" or "Desc"
    /// </summary>
    public string SortDirection { get; init; } = "Desc";

    /// <summary>
    /// Checks if an opportunity matches the current filter criteria
    /// </summary>
    public bool Matches(ArbitrageOpportunityDto opportunity)
    {
        // Filter by trading pair
        if (SelectedPairs.Any() && !SelectedPairs.Contains(opportunity.TradingPair))
            return false;

        // Filter by exchange combination
        if (SelectedExchangeCombinations.Any() && !SelectedExchangeCombinations.Contains(opportunity.ExchangeCombinationId))
            return false;

        // Filter by viability status
        if (SelectedStatuses.Any() && !SelectedStatuses.Contains(opportunity.ViabilityStatus))
            return false;

        // Filter by minimum profit threshold
        if (opportunity.EstimatedProfitPercent < MinProfitThreshold)
            return false;

        return true;
    }

    /// <summary>
    /// Counts the number of active filters
    /// </summary>
    public int ActiveFilterCount()
    {
        int count = 0;
        if (SelectedPairs.Any()) count++;
        if (SelectedExchangeCombinations.Any()) count++;
        if (SelectedStatuses.Any()) count++;
        if (MinProfitThreshold > 0) count++;
        return count;
    }

    /// <summary>
    /// Creates a new filter with all filters cleared
    /// </summary>
    public OpportunityFilter Clear() => new();

    /// <summary>
    /// Creates a new filter with updated trading pairs
    /// </summary>
    public OpportunityFilter WithPairs(HashSet<string> pairs) => this with { SelectedPairs = pairs };

    /// <summary>
    /// Creates a new filter with updated exchange combinations
    /// </summary>
    public OpportunityFilter WithExchangeCombinations(HashSet<string> combinations) => 
        this with { SelectedExchangeCombinations = combinations };

    /// <summary>
    /// Creates a new filter with updated viability statuses
    /// </summary>
    public OpportunityFilter WithStatuses(HashSet<ViabilityStatus> statuses) => 
        this with { SelectedStatuses = statuses };

    /// <summary>
    /// Creates a new filter with updated profit threshold
    /// </summary>
    public OpportunityFilter WithProfitThreshold(decimal threshold) => 
        this with { MinProfitThreshold = threshold };

    /// <summary>
    /// Creates a new filter with updated sorting
    /// </summary>
    public OpportunityFilter WithSorting(string sortBy, string sortDirection) => 
        this with { SortBy = sortBy, SortDirection = sortDirection };
}

