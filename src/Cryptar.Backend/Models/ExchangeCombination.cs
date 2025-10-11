namespace Cryptar.Backend.Models;

/// <summary>
/// Represents a pair of exchanges for arbitrage comparison (e.g., Kraken↔Bitvavo).
/// Maintains alphabetical ordering for consistent IDs regardless of input order.
/// </summary>
public class ExchangeCombination
{
    /// <summary>
    /// Unique identifier (e.g., "Bitvavo↔Kraken", "Coinbase↔Kraken")
    /// Format: "{Exchange1}↔{Exchange2}" (alphabetically sorted for consistency)
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// First exchange name (alphabetically first)
    /// </summary>
    public string Exchange1 { get; init; } = string.Empty;

    /// <summary>
    /// Second exchange name (alphabetically second)
    /// </summary>
    public string Exchange2 { get; init; } = string.Empty;

    /// <summary>
    /// Whether both exchanges are currently connected
    /// False if either exchange is disconnected
    /// </summary>
    public bool IsAvailable { get; set; }

    /// <summary>
    /// Returns the exchanges as a tuple for iteration
    /// </summary>
    /// <returns>Tuple of (Exchange1, Exchange2)</returns>
    public (string, string) GetExchanges() => (Exchange1, Exchange2);

    /// <summary>
    /// Creates an ExchangeCombination ID from two exchange names (order-independent)
    /// </summary>
    /// <param name="exchange1">First exchange name</param>
    /// <param name="exchange2">Second exchange name</param>
    /// <returns>Alphabetically sorted ID (e.g., "Bitvavo↔Kraken")</returns>
    public static string CreateId(string exchange1, string exchange2)
    {
        var sorted = new[] { exchange1, exchange2 }.OrderBy(e => e).ToArray();
        return $"{sorted[0]}↔{sorted[1]}";
    }

    /// <summary>
    /// Validates the ExchangeCombination entity
    /// </summary>
    /// <returns>True if valid, false otherwise</returns>
    public bool IsValid()
    {
        // Exchange1 and Exchange2 must be different (no self-comparisons)
        if (string.IsNullOrWhiteSpace(Exchange1)) return false;
        if (string.IsNullOrWhiteSpace(Exchange2)) return false;
        if (Exchange1 == Exchange2) return false;

        // Id must match pattern ^[A-Za-z]+↔[A-Za-z]+$
        if (string.IsNullOrWhiteSpace(Id)) return false;
        if (!System.Text.RegularExpressions.Regex.IsMatch(Id, @"^[A-Za-z]+↔[A-Za-z]+$"))
            return false;

        // Exchange1 must be alphabetically before Exchange2 (normalized ordering)
        if (string.Compare(Exchange1, Exchange2, StringComparison.Ordinal) >= 0)
            return false;

        // Id must equal CreateId(Exchange1, Exchange2)
        if (Id != CreateId(Exchange1, Exchange2))
            return false;

        return true;
    }
}

