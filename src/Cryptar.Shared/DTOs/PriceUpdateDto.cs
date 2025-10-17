namespace Cryptar.Shared.DTOs;

public class PriceUpdateDto
{
    public string Exchange { get; set; } = string.Empty;
    public string TradingPair { get; set; } = string.Empty;
    public decimal BidPrice { get; set; }
    public decimal AskPrice { get; set; }
    public decimal? BidVolume { get; set; }
    public decimal? AskVolume { get; set; }
    public DateTimeOffset Timestamp { get; set; }

    public bool IsStale(DateTimeOffset now)
    {
        var age = now - Timestamp;
        // 5 second threshold allows for:
        // - Network latency (50-200ms)
        // - Clock skew between servers (±100-500ms)
        // - Processing delays
        // While still rejecting truly stale data
        return age.TotalSeconds > 5;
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

