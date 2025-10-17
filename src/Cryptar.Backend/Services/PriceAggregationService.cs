namespace Cryptar.Backend.Services;

using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.SignalR;
using Cryptar.Backend.Hubs;

/// <summary>
/// Aggregates price updates from multiple exchanges for multiple trading pairs.
/// Refactored for Feature 002 to support N exchanges × M trading pairs.
/// </summary>
public class PriceAggregationService
{
    private readonly ILogger<PriceAggregationService> _logger;
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly PriceFeed _globalFeed = new();
    private readonly TimeSpan _stalenessThreshold = TimeSpan.FromSeconds(5);

    public event Action<PriceFeed, string>? OnPriceFeedUpdated; // (feed, tradingPair)

    public PriceAggregationService(
        ILogger<PriceAggregationService> logger,
        IHubContext<ArbitrageHub> hubContext)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
    }

    /// <summary>
    /// Updates the global price feed with a new price from an exchange.
    /// Feature 002: Now uses (exchange, pair) key instead of per-pair feeds.
    /// </summary>
    public async Task UpdatePriceAsync(PriceUpdateDto priceUpdate)
    {
        var volumeInfo = priceUpdate.BidVolume.HasValue && priceUpdate.AskVolume.HasValue 
            ? $" BidVol={priceUpdate.BidVolume:F4} AskVol={priceUpdate.AskVolume:F4}"
            : "";
        _logger.LogInformation("📥 Received price update from {Exchange}: {TradingPair} Bid={Bid} Ask={Ask}{VolumeInfo}",
            priceUpdate.Exchange, priceUpdate.TradingPair, priceUpdate.BidPrice, priceUpdate.AskPrice, volumeInfo);

        // Validate price update
        if (!priceUpdate.IsValid())
        {
            _logger.LogWarning("❌ Invalid price update received from {Exchange} for {TradingPair}",
                priceUpdate.Exchange, priceUpdate.TradingPair);
            return;
        }

        // Check for staleness (backend-side check)
        if (priceUpdate.IsStale(DateTimeOffset.UtcNow))
        {
            _logger.LogWarning("⏱️ Stale price update rejected from {Exchange} for {TradingPair} (age: {Age}s)",
                priceUpdate.Exchange,
                priceUpdate.TradingPair,
                (DateTimeOffset.UtcNow - priceUpdate.Timestamp).TotalSeconds);
            return;
        }

        // Update price in global feed using (exchange, pair) key
        _globalFeed.UpdatePrice(priceUpdate);

        _logger.LogInformation("✅ {Exchange} price updated for {TradingPair}",
            priceUpdate.Exchange, priceUpdate.TradingPair);

        // Broadcast price update directly to all connected clients via SignalR
        await _hubContext.Clients.All.SendAsync("ReceivePriceUpdate", priceUpdate);
        _logger.LogDebug("📤 Price update broadcasted via SignalR: {Exchange} {TradingPair}",
            priceUpdate.Exchange, priceUpdate.TradingPair);

        // Emit event with trading pair for opportunity detection
        _logger.LogInformation("📢 Emitting PriceFeedUpdated event for {Exchange}/{TradingPair}",
            priceUpdate.Exchange, priceUpdate.TradingPair);
        OnPriceFeedUpdated?.Invoke(_globalFeed, priceUpdate.TradingPair);
    }

    /// <summary>
    /// Gets the global price feed containing all exchanges × all pairs.
    /// Feature 002: Replaces per-pair feeds with single global feed.
    /// </summary>
    public PriceFeed GetGlobalFeed()
    {
        return _globalFeed;
    }

    /// <summary>
    /// Gets all prices for a specific trading pair across all exchanges.
    /// Feature 002: Simplified API for multi-exchange comparison.
    /// </summary>
    public Dictionary<string, PriceUpdateDto> GetPricesForPair(string tradingPair)
    {
        return _globalFeed.GetPricesForPair(tradingPair);
    }

    /// <summary>
    /// Legacy method for backward compatibility with Feature 001.
    /// Returns a view of the global feed filtered by trading pair.
    /// </summary>
    public PriceFeed? GetPriceFeed(string tradingPair)
    {
        // Check if any prices exist for this pair
        var prices = _globalFeed.GetPricesForPair(tradingPair);
        if (!prices.Any())
            return null;

        // Return the global feed (legacy code can access via .GetPrice(exchange, pair))
        return _globalFeed;
    }

    /// <summary>
    /// Legacy method for backward compatibility with Feature 001.
    /// Returns the global feed for all trading pairs.
    /// </summary>
    public IEnumerable<PriceFeed> GetAllPriceFeeds()
    {
        // Return single global feed (legacy code expects collection)
        return new[] { _globalFeed };
    }
}

