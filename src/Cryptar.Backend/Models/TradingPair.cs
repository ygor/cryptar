namespace Cryptar.Backend.Models;

/// <summary>
/// Represents a currency pair with cross-exchange name normalization.
/// Enables trading the same pair (e.g., BTC/EUR) across multiple exchanges
/// despite different naming conventions (BTC/EUR vs BTC-EUR vs XBTEUR).
/// </summary>
public class TradingPair
{
    /// <summary>
    /// Normalized internal format (e.g., "BTC/EUR", "ETH/USD")
    /// Always uses slash separator and BTC (not XBT)
    /// </summary>
    public string NormalizedName { get; init; } = string.Empty;

    /// <summary>
    /// Base currency (e.g., "BTC", "ETH")
    /// </summary>
    public string BaseCurrency { get; init; } = string.Empty;

    /// <summary>
    /// Quote currency (e.g., "EUR", "USD", "GBP")
    /// </summary>
    public string QuoteCurrency { get; init; } = string.Empty;

    /// <summary>
    /// Exchange-specific name mappings
    /// Key: Exchange name (e.g., "Kraken", "Coinbase", "Bitvavo")
    /// Value: Exchange-specific format (e.g., "BTC/EUR", "BTC-EUR", "XBTEUR")
    /// </summary>
    public Dictionary<string, string> ExchangeMappings { get; init; } = new();

    /// <summary>
    /// Returns the exchange-specific format for subscribing to WebSocket feeds
    /// </summary>
    /// <param name="exchangeName">Name of the exchange</param>
    /// <returns>Exchange-specific pair format, or NormalizedName if no mapping exists</returns>
    public string GetExchangeFormat(string exchangeName)
    {
        return ExchangeMappings.TryGetValue(exchangeName, out var format)
            ? format
            : NormalizedName;
    }

    /// <summary>
    /// Validates the TradingPair entity
    /// </summary>
    /// <returns>True if valid, false otherwise</returns>
    public bool IsValid()
    {
        // NormalizedName must match pattern ^[A-Z]{3,4}/[A-Z]{3}$
        if (string.IsNullOrWhiteSpace(NormalizedName)) return false;
        if (!System.Text.RegularExpressions.Regex.IsMatch(NormalizedName, @"^[A-Z]{3,4}/[A-Z]{3}$"))
            return false;

        // BaseCurrency must be 3-4 uppercase letters
        if (string.IsNullOrWhiteSpace(BaseCurrency)) return false;
        if (BaseCurrency.Length < 3 || BaseCurrency.Length > 4) return false;
        if (!BaseCurrency.All(char.IsUpper)) return false;

        // QuoteCurrency must be 3 uppercase letters
        if (string.IsNullOrWhiteSpace(QuoteCurrency)) return false;
        if (QuoteCurrency.Length != 3) return false;
        if (!QuoteCurrency.All(char.IsUpper)) return false;

        // BaseCurrency + "/" + QuoteCurrency must equal NormalizedName
        if ($"{BaseCurrency}/{QuoteCurrency}" != NormalizedName) return false;

        // ExchangeMappings must contain at least one entry
        if (!ExchangeMappings.Any()) return false;

        return true;
    }
}

