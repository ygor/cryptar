namespace Cryptar.Frontend.Models;

/// <summary>
/// Feature 002 (Phase 4 - T036): Represents the current state of the dashboard view.
/// Manages active view, filters, pagination, and selections.
/// </summary>
public record ViewState
{
    /// <summary>
    /// Currently active view: "Best", "ByPair", or "ByExchange"
    /// </summary>
    public string ActiveView { get; init; } = "Best";

    /// <summary>
    /// Active opportunity filters
    /// </summary>
    public OpportunityFilter Filters { get; init; } = new();

    /// <summary>
    /// Current page number (1-based)
    /// </summary>
    public int PageNumber { get; init; } = 1;

    /// <summary>
    /// Number of opportunities per page
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// Selected trading pair for filtering (null = all pairs)
    /// </summary>
    public string? SelectedTradingPair { get; init; }

    /// <summary>
    /// Selected exchange combination for filtering (null = all combinations)
    /// </summary>
    public string? SelectedExchangeCombination { get; init; }

    /// <summary>
    /// Creates a new ViewState with updated active view
    /// </summary>
    public ViewState WithActiveView(string activeView) => this with { ActiveView = activeView, PageNumber = 1 };

    /// <summary>
    /// Creates a new ViewState with updated filters
    /// </summary>
    public ViewState WithFilters(OpportunityFilter filters) => this with { Filters = filters, PageNumber = 1 };

    /// <summary>
    /// Creates a new ViewState with updated pagination
    /// </summary>
    public ViewState WithPagination(int pageNumber, int? pageSize = null) => 
        this with { PageNumber = pageNumber, PageSize = pageSize ?? PageSize };

    /// <summary>
    /// Creates a new ViewState with updated trading pair selection
    /// </summary>
    public ViewState WithTradingPair(string? tradingPair) => this with { SelectedTradingPair = tradingPair };

    /// <summary>
    /// Creates a new ViewState with updated exchange combination selection
    /// </summary>
    public ViewState WithExchangeCombination(string? exchangeCombination) => 
        this with { SelectedExchangeCombination = exchangeCombination };
}

