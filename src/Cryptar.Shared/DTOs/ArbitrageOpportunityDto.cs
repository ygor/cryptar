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
    
    public DateTimeOffset DetectedAt { get; set; }
    
    // Viability status (Phase 3.7: continuous stream enhancement)
    public ViabilityStatus ViabilityStatus { get; set; }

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

