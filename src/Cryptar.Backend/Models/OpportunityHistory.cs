namespace Cryptar.Backend.Models;

using System.Collections.Concurrent;
using Cryptar.Shared.DTOs;

/// <summary>
/// Circular buffer for storing price comparisons (Phase 3.7: includes viable, non-viable, and loss comparisons)
/// </summary>
public class OpportunityHistory
{
    private readonly ConcurrentQueue<ArbitrageOpportunityDto> _queue = new();
    private readonly int _capacity;

    public int Capacity => _capacity;
    public int Count => _queue.Count;

    public OpportunityHistory(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentException("Capacity must be greater than zero", nameof(capacity));
        }
        _capacity = capacity;
    }

    public void Add(ArbitrageOpportunityDto opportunity)
    {
        _queue.Enqueue(opportunity);

        // Evict oldest entries if capacity exceeded
        while (_queue.Count > _capacity)
        {
            _queue.TryDequeue(out _);
        }
    }

    public IEnumerable<ArbitrageOpportunityDto> GetAll()
    {
        // Return most recent first (newest to oldest) for UI display
        return _queue.ToArray().Reverse();
    }

    public ArbitrageOpportunityDto? GetLatest()
    {
        var all = _queue.ToArray();
        return all.Length > 0 ? all[^1] : null;
    }

    public void Clear()
    {
        _queue.Clear();
    }
}

