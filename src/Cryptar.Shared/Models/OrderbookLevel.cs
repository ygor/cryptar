namespace Cryptar.Shared.Models;

/// <summary>
/// Represents a single price level in the orderbook.
/// </summary>
public record OrderbookLevel
{
    /// <summary>
    /// Price at this level (e.g., €58,200.50)
    /// </summary>
    public required decimal Price { get; init; }
    
    /// <summary>
    /// Volume available at this price level (e.g., 1.5 BTC)
    /// </summary>
    public required decimal Volume { get; init; }
}







