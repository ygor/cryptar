namespace Cryptar.Backend.Models;

public class ExchangeFees
{
    public string Exchange { get; set; } = string.Empty;
    public decimal MakerFeePercent { get; set; }
    public decimal TakerFeePercent { get; set; }

    public static readonly ExchangeFees Kraken = new()
    {
        Exchange = "Kraken",
        MakerFeePercent = 0.16m,
        TakerFeePercent = 0.26m
    };

    public static readonly ExchangeFees Coinbase = new()
    {
        Exchange = "Coinbase",
        MakerFeePercent = 0.40m,
        TakerFeePercent = 0.60m
    };

    public static readonly ExchangeFees Bitvavo = new()
    {
        Exchange = "Bitvavo",
        MakerFeePercent = 0.15m,
        TakerFeePercent = 0.25m
    };

    public decimal CalculateTakerFee(decimal tradeAmount)
    {
        return tradeAmount * (TakerFeePercent / 100m);
    }

    public decimal CalculateMakerFee(decimal tradeAmount)
    {
        return tradeAmount * (MakerFeePercent / 100m);
    }

    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(Exchange)) return false;
        if (MakerFeePercent <= 0) return false;
        if (TakerFeePercent <= 0) return false;
        return true;
    }
}

