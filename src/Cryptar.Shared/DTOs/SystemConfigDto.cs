namespace Cryptar.Shared.DTOs;

/// <summary>
/// System configuration exposed to the frontend.
/// Contains available trading pairs, exchanges, and their combinations.
/// </summary>
public class SystemConfigDto
{
    /// <summary>
    /// List of all trading pairs being tracked (e.g., ["BTC/EUR", "ETH/EUR"])
    /// </summary>
    public List<string> AvailableTradingPairs { get; set; } = new();

    /// <summary>
    /// List of all enabled exchanges (e.g., ["Kraken", "Coinbase", "Bitvavo"])
    /// </summary>
    public List<string> EnabledExchanges { get; set; } = new();

    /// <summary>
    /// List of all possible exchange combinations (e.g., ["Bitvavo↔Coinbase", "Bitvavo↔Kraken", "Coinbase↔Kraken"])
    /// </summary>
    public List<string> ExchangeCombinations { get; set; } = new();
}

