namespace Cryptar.Frontend.Services;

using Cryptar.Frontend.Models;

/// <summary>
/// Feature 002 (Phase 4 - T039): Service for managing dashboard view state.
/// Implements pub/sub pattern for components to subscribe to state changes.
/// </summary>
public class ViewStateService
{
    private ViewState _currentState = new();

    /// <summary>
    /// Current view state
    /// </summary>
    public ViewState CurrentState => _currentState;

    /// <summary>
    /// Event fired when view state changes
    /// </summary>
    public event Action<ViewState>? OnStateChanged;

    /// <summary>
    /// Sets the active view and notifies subscribers
    /// </summary>
    /// <param name="viewName">View name: "Best", "ByPair", or "ByExchange"</param>
    public void SetActiveView(string viewName)
    {
        if (string.IsNullOrWhiteSpace(viewName))
            throw new ArgumentException("View name cannot be null or empty", nameof(viewName));

        if (viewName != "Best" && viewName != "ByPair" && viewName != "ByExchange")
            throw new ArgumentException($"Invalid view name: {viewName}. Must be 'Best', 'ByPair', or 'ByExchange'", nameof(viewName));

        _currentState = _currentState.WithActiveView(viewName);
        NotifyStateChanged();
    }

    /// <summary>
    /// Applies opportunity filters and notifies subscribers
    /// </summary>
    /// <param name="filters">New filter configuration</param>
    public void ApplyFilters(OpportunityFilter filters)
    {
        if (filters == null)
            throw new ArgumentNullException(nameof(filters));

        _currentState = _currentState.WithFilters(filters);
        NotifyStateChanged();
    }

    /// <summary>
    /// Updates sorting criteria and notifies subscribers
    /// </summary>
    /// <param name="sortBy">Sort field: "NetProfit", "Timestamp", "Spread", or "AbsoluteProfit"</param>
    /// <param name="sortDirection">Sort direction: "Asc" or "Desc"</param>
    public void SetSorting(string sortBy, string sortDirection)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
            throw new ArgumentException("Sort field cannot be null or empty", nameof(sortBy));

        if (string.IsNullOrWhiteSpace(sortDirection))
            throw new ArgumentException("Sort direction cannot be null or empty", nameof(sortDirection));

        var updatedFilters = _currentState.Filters.WithSorting(sortBy, sortDirection);
        _currentState = _currentState.WithFilters(updatedFilters);
        NotifyStateChanged();
    }

    /// <summary>
    /// Updates pagination and notifies subscribers
    /// </summary>
    /// <param name="pageNumber">Page number (1-based)</param>
    /// <param name="pageSize">Optional page size (default: keep current)</param>
    public void SetPagination(int pageNumber, int? pageSize = null)
    {
        if (pageNumber < 1)
            throw new ArgumentException("Page number must be >= 1", nameof(pageNumber));

        if (pageSize.HasValue && pageSize.Value < 1)
            throw new ArgumentException("Page size must be >= 1", nameof(pageSize));

        _currentState = _currentState.WithPagination(pageNumber, pageSize);
        NotifyStateChanged();
    }

    /// <summary>
    /// Updates selected trading pair and notifies subscribers
    /// </summary>
    /// <param name="tradingPair">Trading pair (e.g., "BTC/EUR") or null for all</param>
    public void SetSelectedTradingPair(string? tradingPair)
    {
        _currentState = _currentState.WithTradingPair(tradingPair);
        NotifyStateChanged();
    }

    /// <summary>
    /// Updates selected exchange combination and notifies subscribers
    /// </summary>
    /// <param name="exchangeCombination">Exchange combination (e.g., "Kraken↔Coinbase") or null for all</param>
    public void SetSelectedExchangeCombination(string? exchangeCombination)
    {
        _currentState = _currentState.WithExchangeCombination(exchangeCombination);
        NotifyStateChanged();
    }

    /// <summary>
    /// Resets to default state and notifies subscribers
    /// </summary>
    public void Reset()
    {
        _currentState = new ViewState();
        NotifyStateChanged();
    }

    /// <summary>
    /// Notifies all subscribers of state change
    /// </summary>
    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke(_currentState);
    }
}

