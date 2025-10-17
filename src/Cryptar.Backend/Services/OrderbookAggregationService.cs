// Feature 003 (Phase 1.3 - T014): OrderbookAggregationService Implementation
// In-memory cache of orderbook snapshots with staleness detection

namespace Cryptar.Backend.Services;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cryptar.Shared.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Aggregates and manages orderbook snapshots from multiple exchanges.
/// Provides in-memory caching with automatic staleness detection (>1 second).
/// Thread-safe for concurrent updates from multiple WebSocket clients.
/// </summary>
public class OrderbookAggregationService
{
    private readonly ILogger<OrderbookAggregationService> _logger;
    private readonly ConcurrentDictionary<(string Exchange, string TradingPair), OrderbookSnapshot> _orderbookCache;
    private const int StaleThresholdSeconds = 1;

    public OrderbookAggregationService(ILogger<OrderbookAggregationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _orderbookCache = new ConcurrentDictionary<(string, string), OrderbookSnapshot>();
    }

    /// <summary>
    /// Updates or adds an orderbook snapshot to the cache.
    /// Thread-safe for concurrent updates.
    /// </summary>
    public void UpdateOrderbook(OrderbookSnapshot snapshot)
    {
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));

        // ISSUE: Skip orderbook updates where BOTH top bid and top ask have zero volume
        // This happens with incremental updates that only contain removals (qty=0)
        // TODO: Implement proper orderbook state management (snapshot + apply incremental updates)
        if (snapshot.TopBid.Volume == 0 && snapshot.TopAsk.Volume == 0)
        {
            _logger.LogTrace("Skipping orderbook update with zero volumes: {Exchange} {TradingPair}", 
                snapshot.Exchange, snapshot.TradingPair);
            return;
        }

        var key = (snapshot.Exchange, snapshot.TradingPair);
        var isUpdate = _orderbookCache.ContainsKey(key);
        
        _orderbookCache.AddOrUpdate(
            key,
            snapshot,
            (_, _) => snapshot);

        // Feature 003 - T033: Enhanced structured logging
        _logger.LogInformation(
            "📚 {Operation} orderbook: {Exchange} {TradingPair} | TopBid: {TopBid:N2} ({TopBidVolume:F4} BTC) | TopAsk: {TopAsk:N2} ({TopAskVolume:F4} BTC) | Timestamp: {Timestamp} | AdditionalLevels: {BidLevels}/{AskLevels}",
            isUpdate ? "Updated" : "Cached",
            snapshot.Exchange,
            snapshot.TradingPair,
            snapshot.TopBid.Price,
            snapshot.TopBid.Volume,
            snapshot.TopAsk.Price,
            snapshot.TopAsk.Volume,
            snapshot.Timestamp,
            snapshot.BidLevels.Count,
            snapshot.AskLevels.Count
        );
    }

    /// <summary>
    /// Retrieves an orderbook snapshot for the given exchange and trading pair.
    /// Returns null if not found or if data is stale (>1 second old).
    /// </summary>
    public OrderbookSnapshot? GetOrderbook(string exchange, string tradingPair)
    {
        if (string.IsNullOrEmpty(exchange))
            throw new ArgumentNullException(nameof(exchange));
        if (string.IsNullOrEmpty(tradingPair))
            throw new ArgumentNullException(nameof(tradingPair));

        var key = (exchange, tradingPair);
        
        if (!_orderbookCache.TryGetValue(key, out var snapshot))
        {
            // Feature 003 - T033: Log cache miss
            _logger.LogDebug("🔍 Cache MISS: {Exchange} {TradingPair} (orderbook not found)", 
                exchange, tradingPair);
            return null;
        }

        // Check staleness
        if (IsStale(snapshot))
        {
            var age = (DateTimeOffset.UtcNow - snapshot.Timestamp).TotalSeconds;
            // Feature 003 - T033: Enhanced staleness logging
            _logger.LogWarning("⏱️ Orderbook is STALE: {Exchange} {TradingPair} | Age: {Age:F2}s (threshold: {Threshold}s)", 
                exchange, tradingPair, age, StaleThresholdSeconds);
            return null;
        }

        // Feature 003 - T033: Log cache hit
        _logger.LogDebug("🔍 Cache HIT: {Exchange} {TradingPair} | Age: {Age:F2}s", 
            exchange, tradingPair, (DateTimeOffset.UtcNow - snapshot.Timestamp).TotalSeconds);

        return snapshot;
    }

    /// <summary>
    /// Returns all non-stale orderbooks currently in the cache.
    /// </summary>
    public IReadOnlyList<OrderbookSnapshot> GetAllOrderbooks()
    {
        var currentTime = DateTimeOffset.UtcNow;
        
        return _orderbookCache.Values
            .Where(snapshot => !IsStale(snapshot))
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Checks if an orderbook exists for the given exchange and trading pair.
    /// Returns false if not found or if data is stale.
    /// </summary>
    public bool HasOrderbook(string exchange, string tradingPair)
    {
        if (string.IsNullOrEmpty(exchange))
            throw new ArgumentNullException(nameof(exchange));
        if (string.IsNullOrEmpty(tradingPair))
            throw new ArgumentNullException(nameof(tradingPair));

        var key = (exchange, tradingPair);
        
        if (!_orderbookCache.TryGetValue(key, out var snapshot))
            return false;

        return !IsStale(snapshot);
    }

    /// <summary>
    /// Removes all stale orderbooks (>1 second old) from the cache.
    /// Should be called periodically (e.g., every 5 seconds).
    /// </summary>
    public Task CleanupStaleOrderbooksAsync(CancellationToken cancellationToken)
    {
        var removedCount = 0;
        var currentTime = DateTimeOffset.UtcNow;
        var removedDetails = new List<string>();

        foreach (var kvp in _orderbookCache.ToArray()) // ToArray to avoid modification during enumeration
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            if (IsStale(kvp.Value))
            {
                if (_orderbookCache.TryRemove(kvp.Key, out var removedSnapshot))
                {
                    removedCount++;
                    var age = (currentTime - removedSnapshot.Timestamp).TotalSeconds;
                    removedDetails.Add($"{kvp.Key.Exchange}/{kvp.Key.TradingPair} (age: {age:F1}s)");
                    
                    // Feature 003 - T033: Detailed removal logging
                    _logger.LogInformation("🗑️ Removed stale orderbook: {Exchange} {TradingPair} | Age: {Age:F2}s", 
                        kvp.Key.Exchange, kvp.Key.TradingPair, age);
                }
            }
        }

        if (removedCount > 0)
        {
            // Feature 003 - T033: Summary log with details
            _logger.LogInformation("🧹 Cleanup completed: Removed {Count} stale orderbook(s) | Details: {Details}", 
                removedCount, string.Join(", ", removedDetails));
        }
        else
        {
            _logger.LogDebug("✅ Cleanup completed: No stale orderbooks found");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Determines if an orderbook snapshot is stale (>1 second old).
    /// </summary>
    private bool IsStale(OrderbookSnapshot snapshot)
    {
        var age = DateTimeOffset.UtcNow - snapshot.Timestamp;
        return age.TotalSeconds > StaleThresholdSeconds;
    }

    /// <summary>
    /// Returns the current size of the orderbook cache (for monitoring/debugging).
    /// </summary>
    public int GetCacheSize()
    {
        return _orderbookCache.Count;
    }
}

