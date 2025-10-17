namespace Cryptar.Backend.Models;

/// <summary>
/// Configuration for an exchange adapter loaded from appsettings.json.
/// Enables config-driven exchange management without code changes.
/// </summary>
public class ExchangeConfiguration
{
    /// <summary>
    /// Exchange name (e.g., "Kraken", "Coinbase", "Bitvavo")
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// WebSocket endpoint URL (must be wss:// for security)
    /// </summary>
    public string WebSocketUrl { get; init; } = string.Empty;

    /// <summary>
    /// Whether this exchange is enabled in the system
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Whether orderbook depth streaming is enabled for this exchange (Feature 003 - T032)
    /// </summary>
    public bool OrderbookEnabled { get; init; } = true;

    /// <summary>
    /// Number of orderbook levels to fetch (1-10) (Feature 003 - T032)
    /// Default: 5
    /// </summary>
    public int OrderbookDepth { get; init; } = 5;

    /// <summary>
    /// Maker fee percentage (order adds liquidity)
    /// Range: [0, 100]
    /// </summary>
    public decimal MakerFee { get; init; }

    /// <summary>
    /// Taker fee percentage (order removes liquidity)
    /// Used for arbitrage profit calculations
    /// Range: [0, 100]
    /// </summary>
    public decimal TakerFee { get; init; }

    /// <summary>
    /// Trading pair name mappings
    /// Key: Normalized format (e.g., "BTC/EUR")
    /// Value: Exchange-specific format (e.g., "BTC-EUR")
    /// </summary>
    public Dictionary<string, string> PairMappings { get; init; } = new();

    /// <summary>
    /// Gets the exchange-specific format for a normalized trading pair
    /// </summary>
    /// <param name="normalizedPair">Normalized pair name (e.g., "BTC/EUR")</param>
    /// <returns>Exchange-specific format, or normalizedPair if no mapping exists</returns>
    public string GetPairFormat(string normalizedPair)
    {
        return PairMappings.TryGetValue(normalizedPair, out var format)
            ? format
            : normalizedPair;
    }

    /// <summary>
    /// Validates the ExchangeConfiguration entity
    /// </summary>
    /// <returns>True if valid, false otherwise</returns>
    public bool IsValid()
    {
        // Name must be non-empty
        if (string.IsNullOrWhiteSpace(Name)) return false;

        // WebSocketUrl must start with "wss://" (secure WebSocket)
        if (string.IsNullOrWhiteSpace(WebSocketUrl)) return false;
        if (!WebSocketUrl.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
            return false;

        // MakerFee and TakerFee must be in range [0, 100] (percentage)
        if (MakerFee < 0 || MakerFee > 100) return false;
        if (TakerFee < 0 || TakerFee > 100) return false;

        // TakerFee >= MakerFee (market convention)
        if (TakerFee < MakerFee) return false;

        // PairMappings must contain at least one entry if Enabled is true
        if (Enabled && !PairMappings.Any()) return false;

        return true;
    }
}

