namespace Cryptar.Shared.Models;

/// <summary>
/// Result of slippage calculation for a given trade size.
/// Represents the weighted average execution price across multiple orderbook levels.
/// Feature 003 (Phase 2 - T016/T017).
/// </summary>
public class SlippageResult
{
    /// <summary>
    /// Weighted average execution price across all levels used.
    /// </summary>
    public decimal WeightedAveragePrice { get; set; }

    /// <summary>
    /// Total amount (quote currency) required to execute the trade.
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Number of orderbook levels used to fulfill the trade.
    /// </summary>
    public int LevelsUsed { get; set; }

    /// <summary>
    /// Indicates if there was insufficient liquidity to fulfill the entire trade.
    /// </summary>
    public bool InsufficientLiquidity { get; set; }

    /// <summary>
    /// The maximum volume that could be executed with available liquidity.
    /// Equal to requested volume if sufficient liquidity exists.
    /// </summary>
    public decimal ExecutableVolume { get; set; }

    /// <summary>
    /// Slippage percentage compared to top-of-book price.
    /// Positive = worse price, Negative = better price (rare).
    /// </summary>
    public decimal SlippagePercent { get; set; }
}







