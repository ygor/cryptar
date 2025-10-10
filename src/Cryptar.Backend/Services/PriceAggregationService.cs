namespace Cryptar.Backend.Services;

using System.Collections.Concurrent;
using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;

public class PriceAggregationService
{
    private readonly ILogger<PriceAggregationService> _logger;
    private readonly ConcurrentDictionary<string, PriceFeed> _priceFeeds = new();
    private readonly TimeSpan _stalenessThreshold = TimeSpan.FromSeconds(2);

    public event Action<PriceFeed>? OnPriceFeedUpdated;

    public PriceAggregationService(ILogger<PriceAggregationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task UpdatePriceAsync(PriceUpdateDto priceUpdate)
    {
        // Validate price update
        if (!priceUpdate.IsValid())
        {
            _logger.LogWarning("Invalid price update received from {Exchange}", priceUpdate.Exchange);
            return;
        }

        // Check for staleness
        if (priceUpdate.IsStale(DateTimeOffset.UtcNow))
        {
            _logger.LogWarning("Stale price update rejected from {Exchange} (age: {Age}s)",
                priceUpdate.Exchange,
                (DateTimeOffset.UtcNow - priceUpdate.Timestamp).TotalSeconds);
            return;
        }

        // Get or create price feed
        var feed = _priceFeeds.GetOrAdd(priceUpdate.TradingPair, _ => new PriceFeed
        {
            TradingPair = priceUpdate.TradingPair
        });

        // Update price based on exchange
        if (priceUpdate.Exchange == "Kraken")
        {
            feed.KrakenPrice = priceUpdate;
        }
        else if (priceUpdate.Exchange == "Coinbase")
        {
            feed.CoinbasePrice = priceUpdate;
        }

        feed.LastUpdate = DateTimeOffset.UtcNow;

        _logger.LogDebug("Price updated: {Exchange} {TradingPair} Bid={Bid} Ask={Ask}",
            priceUpdate.Exchange, priceUpdate.TradingPair, priceUpdate.BidPrice, priceUpdate.AskPrice);

        // Emit event
        OnPriceFeedUpdated?.Invoke(feed);

        await Task.CompletedTask;
    }

    public PriceFeed? GetPriceFeed(string tradingPair)
    {
        _priceFeeds.TryGetValue(tradingPair, out var feed);
        return feed;
    }

    public IEnumerable<PriceFeed> GetAllPriceFeeds()
    {
        return _priceFeeds.Values.ToList();
    }
}

