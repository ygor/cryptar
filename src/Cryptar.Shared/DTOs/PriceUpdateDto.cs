namespace Cryptar.Shared.DTOs;

public class PriceUpdateDto
{
    public string Exchange { get; set; } = string.Empty;
    public string TradingPair { get; set; } = string.Empty;
    public decimal BidPrice { get; set; }
    public decimal AskPrice { get; set; }
    public DateTimeOffset Timestamp { get; set; }

    public bool IsStale(DateTimeOffset now)
    {
        var age = now - Timestamp;
        return age.TotalSeconds > 2;
    }

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(Exchange)) return false;
        if (string.IsNullOrWhiteSpace(TradingPair)) return false;
        if (BidPrice <= 0) return false;
        if (AskPrice <= 0) return false;
        if (AskPrice < BidPrice) return false;
        return true;
    }
}

