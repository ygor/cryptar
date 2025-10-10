namespace Cryptar.Shared.DTOs;

public class ArbitrageOpportunityDto
{
    public Guid Id { get; set; }
    public string BuyExchange { get; set; } = string.Empty;
    public string SellExchange { get; set; } = string.Empty;
    public string TradingPair { get; set; } = string.Empty;
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
    public decimal SpreadPercent { get; set; }
    public decimal EstimatedProfitPercent { get; set; }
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

