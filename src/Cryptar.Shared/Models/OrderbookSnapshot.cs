namespace Cryptar.Shared.Models;

/// <summary>
/// Represents a snapshot of the orderbook at a specific point in time.
/// Contains 3-5 levels of bid/ask depth for slippage calculations.
/// </summary>
public record OrderbookSnapshot
{
    /// <summary>
    /// Exchange name (Kraken, Coinbase, Bitvavo)
    /// </summary>
    public required string Exchange { get; init; }
    
    /// <summary>
    /// Trading pair (e.g., "BTC/EUR")
    /// </summary>
    public required string TradingPair { get; init; }
    
    /// <summary>
    /// Timestamp when this snapshot was captured by the exchange
    /// </summary>
    public required DateTimeOffset Timestamp { get; init; }
    
    /// <summary>
    /// Best bid price and volume (top of book)
    /// </summary>
    public required OrderbookLevel TopBid { get; init; }
    
    /// <summary>
    /// Best ask price and volume (top of book)
    /// </summary>
    public required OrderbookLevel TopAsk { get; init; }
    
    /// <summary>
    /// Additional bid levels (2-5 deeper levels).
    /// Sorted by price descending (highest bid first).
    /// </summary>
    public List<OrderbookLevel> BidLevels { get; init; } = new();
    
    /// <summary>
    /// Additional ask levels (2-5 deeper levels).
    /// Sorted by price ascending (lowest ask first).
    /// </summary>
    public List<OrderbookLevel> AskLevels { get; init; } = new();
    
    /// <summary>
    /// Checks if orderbook data is stale (>1 second old)
    /// </summary>
    public bool IsStale(DateTimeOffset now) => 
        (now - Timestamp).TotalSeconds > 1.0;
    
    /// <summary>
    /// Calculates total available volume across all levels up to a given depth.
    /// </summary>
    public decimal GetTotalBidVolume() => 
        TopBid.Volume + BidLevels.Sum(l => l.Volume);
    
    /// <summary>
    /// Calculates total available volume across all levels.
    /// </summary>
    public decimal GetTotalAskVolume() => 
        TopAsk.Volume + AskLevels.Sum(l => l.Volume);
}







