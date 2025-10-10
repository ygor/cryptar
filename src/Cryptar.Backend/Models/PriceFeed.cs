namespace Cryptar.Backend.Models;

using Cryptar.Shared.DTOs;

public class PriceFeed
{
    public string TradingPair { get; set; } = string.Empty;
    public PriceUpdateDto? KrakenPrice { get; set; }
    public PriceUpdateDto? CoinbasePrice { get; set; }
    public DateTimeOffset LastUpdate { get; set; }

    public bool HasBothPrices()
    {
        return KrakenPrice != null && CoinbasePrice != null;
    }

    public bool AreFresh(DateTimeOffset now, TimeSpan maxAge)
    {
        if (!HasBothPrices()) return false;
        
        var krakenAge = now - KrakenPrice!.Timestamp;
        var coinbaseAge = now - CoinbasePrice!.Timestamp;
        
        return krakenAge <= maxAge && coinbaseAge <= maxAge;
    }

    public bool IsValid(DateTimeOffset now, TimeSpan maxAge)
    {
        return HasBothPrices() && AreFresh(now, maxAge);
    }
}

