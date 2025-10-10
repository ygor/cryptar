namespace Cryptar.Shared.DTOs;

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

    public static decimal CalculateSpreadPercent(decimal buyPrice, decimal sellPrice)
    {
        if (buyPrice == 0) return 0;
        return ((sellPrice - buyPrice) / buyPrice) * 100m;
    }

    public static decimal CalculateNetProfitPercent(decimal spreadPercent, decimal buyFeePercent, decimal sellFeePercent)
    {
        return spreadPercent - buyFeePercent - sellFeePercent;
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
        if (BuyPrice <= 0) return false;
        if (SellPrice <= 0) return false;
        if (SellPrice <= BuyPrice) return false;
        return true;
    }
}

