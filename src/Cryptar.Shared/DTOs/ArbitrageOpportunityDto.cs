namespace Cryptar.Shared.DTOs;

/// <summary>
/// Viability status for price comparisons based on spread and profitability
/// </summary>
public enum ViabilityStatus
{
    /// <summary>
    /// Spread ≥0.3% with positive net profit - actionable opportunity
    /// </summary>
    Viable,
    
    /// <summary>
    /// Spread <0.3% but still positive profit - below threshold but not a loss
    /// </summary>
    NonViable,
    
    /// <summary>
    /// Negative net profit (fees exceed spread) - would result in loss
    /// </summary>
    Loss
}

public class ArbitrageOpportunityDto
{
    public Guid Id { get; set; }
    
    // Exchange information
    public string BuyExchange { get; set; } = string.Empty;
    public string SellExchange { get; set; } = string.Empty;
    
    // Friendly aliases for UI
    public string BuyFrom => BuyExchange;
    public string SellTo => SellExchange;
    
    public string TradingPair { get; set; } = string.Empty;
    
    /// <summary>
    /// Exchange combination identifier (e.g., "Bitvavo↔Kraken", "Coinbase↔Kraken")
    /// Format: "{Exchange1}↔{Exchange2}" (alphabetically sorted)
    /// Added in Feature 002 for multi-exchange support
    /// </summary>
    public string ExchangeCombinationId { get; set; } = string.Empty;
    
    // Prices
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
    
    // Profit metrics
    public decimal SpreadPercent { get; set; }
    public decimal EstimatedProfitPercent { get; set; }
    
    // Detailed profit metrics for professional UI
    public decimal GrossProfitPercent => SpreadPercent;
    public decimal NetProfitPercent => EstimatedProfitPercent;
    public decimal ProfitPerBtc { get; set; }
    
    // Fee breakdown
    public decimal BuyFeeAmount { get; set; }
    public decimal SellFeeAmount { get; set; }
    public decimal TotalFeesAmount => BuyFeeAmount + SellFeeAmount;
    
    // Fee percentages (per-exchange specific)
    public decimal BuyFeePercent { get; set; }
    public decimal SellFeePercent { get; set; }
    
    public DateTimeOffset DetectedAt { get; set; }
    
    // Viability status (Phase 3.7: continuous stream enhancement)
    public ViabilityStatus ViabilityStatus { get; set; }

    // Feature 003 (Phase 3 - T020): Volume and orderbook depth fields
    
    /// <summary>
    /// Available volume on the buy side (top ask level) in base currency (e.g., BTC).
    /// </summary>
    public decimal BuyVolumeAvailable { get; init; }
    
    /// <summary>
    /// Available volume on the sell side (top bid level) in base currency (e.g., BTC).
    /// </summary>
    public decimal SellVolumeAvailable { get; init; }
    
    /// <summary>
    /// Maximum executable volume for this opportunity without slippage.
    /// Equal to Min(BuyVolumeAvailable, SellVolumeAvailable).
    /// </summary>
    public decimal MaxExecutableVolume { get; init; }
    
    /// <summary>
    /// Timestamp of the oldest orderbook used in this opportunity.
    /// Used for staleness detection (opportunities based on stale orderbooks should be discarded).
    /// </summary>
    public DateTimeOffset OrderbookTimestamp { get; init; }
    
    /// <summary>
    /// Optional: Full orderbook snapshot for the buy exchange.
    /// Used for frontend orderbook depth expansion and slippage calculation.
    /// </summary>
    public Cryptar.Shared.Models.OrderbookSnapshot? BuyOrderbook { get; init; }
    
    /// <summary>
    /// Optional: Full orderbook snapshot for the sell exchange.
    /// Used for frontend orderbook depth expansion and slippage calculation.
    /// </summary>
    public Cryptar.Shared.Models.OrderbookSnapshot? SellOrderbook { get; init; }
    
    // Enhanced metrics for comprehensive dashboard
    
    /// <summary>
    /// NAI (Net-After-All-In) percentage - gross spread minus all costs
    /// </summary>
    public decimal NaiPercent { get; set; }
    
    /// <summary>
    /// Detailed cost breakdown
    /// </summary>
    public Cryptar.Shared.Models.OpportunityCosts? Costs { get; set; }
    
    /// <summary>
    /// Operational readiness status
    /// </summary>
    public Cryptar.Shared.Models.OperationalReadiness? Readiness { get; set; }
    
    /// <summary>
    /// Estimated latency in milliseconds
    /// </summary>
    public int? LatencyMs { get; set; }
    
    /// <summary>
    /// Liquidity score (0.5 - 2.5, higher is better)
    /// </summary>
    public decimal LiquidityScore { get; set; }

    public static decimal CalculateSpreadPercent(decimal buyPrice, decimal sellPrice)
    {
        if (buyPrice == 0) return 0;
        return ((sellPrice - buyPrice) / buyPrice) * 100m;
    }

    public static decimal CalculateNetProfitPercent(decimal spreadPercent, decimal buyFeePercent, decimal sellFeePercent)
    {
        return spreadPercent - buyFeePercent - sellFeePercent;
    }

    /// <summary>
    /// Calculate viability status based on spread, profit, and threshold
    /// </summary>
    /// <param name="spreadPercent">Raw spread percentage</param>
    /// <param name="netProfitPercent">Net profit after fees</param>
    /// <param name="threshold">Minimum spread threshold (e.g., 0.3%)</param>
    /// <returns>Viability status: Viable, NonViable, or Loss</returns>
    public static ViabilityStatus CalculateViabilityStatus(decimal spreadPercent, decimal netProfitPercent, decimal threshold)
    {
        // Loss takes precedence - any negative profit is a loss regardless of spread
        if (netProfitPercent < 0)
        {
            return ViabilityStatus.Loss;
        }
        
        // Viable: meets threshold AND has positive profit
        if (spreadPercent >= threshold && netProfitPercent > 0)
        {
            return ViabilityStatus.Viable;
        }
        
        // NonViable: below threshold but non-negative profit (including zero)
        return ViabilityStatus.NonViable;
    }

    public bool IsProfitable()
    {
        return EstimatedProfitPercent > 0;
    }

    public bool MeetsThreshold(decimal thresholdPercent)
    {
        return SpreadPercent >= thresholdPercent;
    }

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(BuyExchange)) return false;
        if (string.IsNullOrWhiteSpace(SellExchange)) return false;
        if (string.IsNullOrWhiteSpace(TradingPair)) return false;
        if (string.IsNullOrWhiteSpace(ExchangeCombinationId)) return false; // Feature 002
        if (BuyPrice <= 0) return false;
        if (SellPrice <= 0) return false;
        if (SellPrice <= BuyPrice) return false;
        return true;
    }
}

