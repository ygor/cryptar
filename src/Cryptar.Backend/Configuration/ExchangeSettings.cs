namespace Cryptar.Backend.Configuration;

public class ExchangeSettings
{
    public const string SectionName = "ExchangeSettings";

    public string KrakenWebSocketUrl { get; set; } = "wss://ws.kraken.com/v2";
    public string CoinbaseWebSocketUrl { get; set; } = "wss://ws-feed.exchange.coinbase.com";
    public string TradingPair { get; set; } = "BTC/EUR";
    public decimal SpreadThresholdPercent { get; set; } = 0.30m;
    public FeeSettings Fees { get; set; } = new();
}

public class FeeSettings
{
    public ExchangeFee Kraken { get; set; } = new() { MakerFeePercent = 0.16m, TakerFeePercent = 0.26m };
    public ExchangeFee Coinbase { get; set; } = new() { MakerFeePercent = 0.40m, TakerFeePercent = 0.60m };
}

public class ExchangeFee
{
    public decimal MakerFeePercent { get; set; }
    public decimal TakerFeePercent { get; set; }
}

