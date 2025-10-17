namespace Cryptar.Backend.Models;

using System.Collections.Concurrent;
using Cryptar.Shared.DTOs;

/// <summary>
/// Multi-dimensional price feed supporting N exchanges × M trading pairs.
/// Thread-safe storage for real-time price updates from multiple exchanges.
/// </summary>
public class PriceFeed
{
    // Multi-dimensional map: (exchange, pair) → PriceUpdateDto
    private readonly ConcurrentDictionary<string, PriceUpdateDto> _prices = new();

    /// <summary>
    /// Gets a price update for a specific exchange and trading pair
    /// </summary>
    /// <param name="exchange">Exchange name (e.g., "Kraken", "Coinbase", "Bitvavo")</param>
    /// <param name="pair">Trading pair (e.g., "BTC/EUR")</param>
    /// <returns>Price update, or null if not found</returns>
    public PriceUpdateDto? GetPrice(string exchange, string pair)
    {
        var key = CreateKey(exchange, pair);
        return _prices.TryGetValue(key, out var price) ? price : null;
    }

    /// <summary>
    /// Updates or adds a price for an exchange and trading pair.
    /// Preserves volume data from previous updates if new update doesn't have volumes.
    /// </summary>
    /// <param name="priceUpdate">Price update containing exchange, pair, bid, ask, timestamp</param>
    public void UpdatePrice(PriceUpdateDto priceUpdate)
    {
        var key = CreateKey(priceUpdate.Exchange, priceUpdate.TradingPair);
        
        // If the new update doesn't have volume data, try to preserve it from the existing entry
        if ((!priceUpdate.BidVolume.HasValue || !priceUpdate.AskVolume.HasValue) && 
            _prices.TryGetValue(key, out var existing))
        {
            // Create a new DTO that merges price data (new) with volume data (preserved from existing)
            priceUpdate = new PriceUpdateDto
            {
                Exchange = priceUpdate.Exchange,
                TradingPair = priceUpdate.TradingPair,
                BidPrice = priceUpdate.BidPrice,
                AskPrice = priceUpdate.AskPrice,
                BidVolume = priceUpdate.BidVolume ?? existing.BidVolume,
                AskVolume = priceUpdate.AskVolume ?? existing.AskVolume,
                Timestamp = priceUpdate.Timestamp
            };
        }
        
        _prices[key] = priceUpdate;
    }

    /// <summary>
    /// Gets all prices for a specific trading pair across all exchanges
    /// </summary>
    /// <param name="pair">Trading pair (e.g., "BTC/EUR")</param>
    /// <returns>Dictionary of exchange name → price update</returns>
    public Dictionary<string, PriceUpdateDto> GetPricesForPair(string pair)
    {
        return _prices
            .Where(kvp => kvp.Value.TradingPair == pair)
            .ToDictionary(kvp => kvp.Value.Exchange, kvp => kvp.Value);
    }

    /// <summary>
    /// Checks if prices exist for all specified exchanges for a given trading pair
    /// </summary>
    /// <param name="pair">Trading pair</param>
    /// <param name="exchanges">List of exchange names to check</param>
    /// <returns>True if all exchanges have prices for the pair</returns>
    public bool HasPricesForExchanges(string pair, IEnumerable<string> exchanges)
    {
        return exchanges.All(exchange => GetPrice(exchange, pair) != null);
    }

    /// <summary>
    /// Checks if all prices for a trading pair across specified exchanges are fresh (not stale)
    /// </summary>
    /// <param name="pair">Trading pair</param>
    /// <param name="exchanges">List of exchange names to check</param>
    /// <param name="now">Current timestamp</param>
    /// <param name="maxAge">Maximum age for price to be considered fresh</param>
    /// <returns>True if all prices exist and are fresh</returns>
    public bool ArePricesFresh(string pair, IEnumerable<string> exchanges, DateTimeOffset now, TimeSpan maxAge)
    {
        var exchangeList = exchanges.ToList();
        
        if (!HasPricesForExchanges(pair, exchangeList))
            return false;

        return exchangeList.All(exchange =>
        {
            var price = GetPrice(exchange, pair);
            return price != null && (now - price.Timestamp) <= maxAge;
        });
    }

    /// <summary>
    /// Gets all trading pairs that have at least one price update
    /// </summary>
    /// <returns>Distinct list of trading pairs</returns>
    public IEnumerable<string> GetAvailablePairs()
    {
        return _prices.Values
            .Select(p => p.TradingPair)
            .Distinct()
            .OrderBy(p => p);
    }

    /// <summary>
    /// Gets all exchanges that have at least one price update
    /// </summary>
    /// <returns>Distinct list of exchange names</returns>
    public IEnumerable<string> GetAvailableExchanges()
    {
        return _prices.Values
            .Select(p => p.Exchange)
            .Distinct()
            .OrderBy(e => e);
    }

    /// <summary>
    /// Clears all price data (useful for testing or reconnection scenarios)
    /// </summary>
    public void Clear()
    {
        _prices.Clear();
    }

    /// <summary>
    /// Gets the total number of price updates stored
    /// </summary>
    public int Count => _prices.Count;

    private static string CreateKey(string exchange, string pair)
    {
        return $"{exchange}:{pair}";
    }

    #region Legacy Compatibility (Feature 001)
    
    /// <summary>
    /// Legacy property for backward compatibility with Feature 001.
    /// Returns the trading pair if only one pair is tracked, otherwise returns empty string.
    /// </summary>
    public string TradingPair
    {
        get
        {
            var pairs = GetAvailablePairs().ToList();
            return pairs.Count == 1 ? pairs[0] : string.Empty;
        }
    }

    /// <summary>
    /// Legacy property for backward compatibility with Feature 001.
    /// Returns Kraken price for the single trading pair, or null.
    /// </summary>
    public PriceUpdateDto? KrakenPrice => GetPrice("Kraken", TradingPair);

    /// <summary>
    /// Legacy property for backward compatibility with Feature 001.
    /// Returns Coinbase price for the single trading pair, or null.
    /// </summary>
    public PriceUpdateDto? CoinbasePrice => GetPrice("Coinbase", TradingPair);

    /// <summary>
    /// Legacy property for backward compatibility with Feature 001.
    /// Returns the most recent timestamp across all prices.
    /// </summary>
    public DateTimeOffset LastUpdate =>
        _prices.Values.Any()
            ? _prices.Values.Max(p => p.Timestamp)
            : DateTimeOffset.MinValue;

    /// <summary>
    /// Legacy method for backward compatibility with Feature 001.
    /// Checks if both Kraken and Coinbase have prices for the current trading pair.
    /// </summary>
    public bool HasBothPrices()
    {
        return KrakenPrice != null && CoinbasePrice != null;
    }

    /// <summary>
    /// Legacy method for backward compatibility with Feature 001.
    /// Checks if Kraken and Coinbase prices are fresh for the current trading pair.
    /// </summary>
    public bool AreFresh(DateTimeOffset now, TimeSpan maxAge)
    {
        if (!HasBothPrices()) return false;
        
        var krakenAge = now - KrakenPrice!.Timestamp;
        var coinbaseAge = now - CoinbasePrice!.Timestamp;
        
        return krakenAge <= maxAge && coinbaseAge <= maxAge;
    }

    /// <summary>
    /// Legacy method for backward compatibility with Feature 001.
    /// Checks if both prices exist and are fresh for the current trading pair.
    /// </summary>
    public bool IsValid(DateTimeOffset now, TimeSpan maxAge)
    {
        return HasBothPrices() && AreFresh(now, maxAge);
    }

    #endregion
}

