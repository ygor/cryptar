namespace Cryptar.Shared.Models;

/// <summary>
/// Result of slippage-adjusted profit calculation for a custom trade size.
/// Recalculates arbitrage opportunity profit considering orderbook depth and slippage.
/// Feature 003 (Phase 2 - T019).
/// </summary>
public class SlippageAdjustedProfitResult
{
    /// <summary>
    /// The trade size used for this calculation.
    /// </summary>
    public decimal TradeSize { get; set; }

    /// <summary>
    /// Actual buy price after slippage (weighted average if slippage applied).
    /// </summary>
    public decimal ActualBuyPrice { get; set; }

    /// <summary>
    /// Actual sell price after slippage (weighted average if slippage applied).
    /// </summary>
    public decimal ActualSellPrice { get; set; }

    /// <summary>
    /// Whether slippage was applied to the buy side (trade size exceeded top level).
    /// </summary>
    public bool BuySlippageApplied { get; set; }

    /// <summary>
    /// Whether slippage was applied to the sell side (trade size exceeded top level).
    /// </summary>
    public bool SellSlippageApplied { get; set; }

    /// <summary>
    /// Number of orderbook levels used on buy side.
    /// </summary>
    public int BuyLevelsUsed { get; set; }

    /// <summary>
    /// Number of orderbook levels used on sell side.
    /// </summary>
    public int SellLevelsUsed { get; set; }

    /// <summary>
    /// Total buy fee amount in quote currency (EUR).
    /// </summary>
    public decimal BuyFeeAmount { get; set; }

    /// <summary>
    /// Total sell fee amount in quote currency (EUR).
    /// </summary>
    public decimal SellFeeAmount { get; set; }

    /// <summary>
    /// Total fees (buy + sell).
    /// </summary>
    public decimal TotalFees => BuyFeeAmount + SellFeeAmount;

    /// <summary>
    /// Gross profit amount in quote currency before fees.
    /// </summary>
    public decimal GrossProfitAmount { get; set; }

    /// <summary>
    /// Net profit amount in quote currency after fees.
    /// </summary>
    public decimal NetProfitAmount { get; set; }

    /// <summary>
    /// Net profit percentage (relative to buy price).
    /// </summary>
    public decimal NetProfitPercent { get; set; }

    /// <summary>
    /// Spread percentage after slippage adjustments.
    /// </summary>
    public decimal SpreadPercent { get; set; }
}







