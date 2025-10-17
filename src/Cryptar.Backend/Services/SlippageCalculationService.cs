// Feature 003 (Phase 2 - T017): SlippageCalculationService Implementation
// Calculate weighted average execution prices across orderbook levels

namespace Cryptar.Backend.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Cryptar.Shared.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Calculates slippage and weighted average prices when executing trades across multiple orderbook levels.
/// Provides accurate price impact calculations for custom trade sizes.
/// Feature 003 (Phase 2 - T017).
/// </summary>
public class SlippageCalculationService
{
    private readonly ILogger<SlippageCalculationService> _logger;

    public SlippageCalculationService(ILogger<SlippageCalculationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Calculates slippage for buying (consuming ask side of orderbook).
    /// </summary>
    /// <param name="orderbook">Orderbook snapshot with ask levels</param>
    /// <param name="volume">Trade size in base currency (e.g., BTC)</param>
    /// <returns>SlippageResult with weighted average price and execution details</returns>
    public SlippageResult CalculateBuySlippage(OrderbookSnapshot orderbook, decimal volume)
    {
        if (orderbook == null)
            throw new ArgumentNullException(nameof(orderbook));
        
        if (volume <= 0)
            throw new ArgumentException("Volume must be greater than zero", nameof(volume));

        // Validate orderbook is not empty
        if (orderbook.TopAsk.Price <= 0 || orderbook.TopAsk.Volume <= 0)
            throw new InvalidOperationException($"Orderbook is empty or invalid for {orderbook.Exchange} {orderbook.TradingPair}");

        var topOfBookPrice = orderbook.TopAsk.Price;

        // Collect all unique ask levels
        var allAsks = new List<OrderbookLevel>();
        
        // Add TopAsk
        allAsks.Add(orderbook.TopAsk);
        
        // Add additional levels (skip duplicates of TopAsk)
        foreach (var level in orderbook.AskLevels.Where(l => l.Price > 0 && l.Volume > 0))
        {
            // Skip if this level has the same price as TopAsk (to avoid duplicates)
            if (Math.Abs(level.Price - orderbook.TopAsk.Price) < 0.0001m && 
                Math.Abs(level.Volume - orderbook.TopAsk.Volume) < 0.0001m)
                continue;
                
            allAsks.Add(level);
        }
        
        allAsks = allAsks.OrderBy(l => l.Price).ToList(); // Sort by price (ascending for asks)

        return CalculateWeightedAverage(allAsks, volume, topOfBookPrice, isBuy: true);
    }

    /// <summary>
    /// Calculates slippage for selling (consuming bid side of orderbook).
    /// </summary>
    /// <param name="orderbook">Orderbook snapshot with bid levels</param>
    /// <param name="volume">Trade size in base currency (e.g., BTC)</param>
    /// <returns>SlippageResult with weighted average price and execution details</returns>
    public SlippageResult CalculateSellSlippage(OrderbookSnapshot orderbook, decimal volume)
    {
        if (orderbook == null)
            throw new ArgumentNullException(nameof(orderbook));
        
        if (volume <= 0)
            throw new ArgumentException("Volume must be greater than zero", nameof(volume));

        // Validate orderbook is not empty
        if (orderbook.TopBid.Price <= 0 || orderbook.TopBid.Volume <= 0)
            throw new InvalidOperationException($"Orderbook is empty or invalid for {orderbook.Exchange} {orderbook.TradingPair}");

        var topOfBookPrice = orderbook.TopBid.Price;

        // Collect all unique bid levels
        var allBids = new List<OrderbookLevel>();
        
        // Add TopBid
        allBids.Add(orderbook.TopBid);
        
        // Add additional levels (skip duplicates of TopBid)
        foreach (var level in orderbook.BidLevels.Where(l => l.Price > 0 && l.Volume > 0))
        {
            // Skip if this level has the same price as TopBid (to avoid duplicates)
            if (Math.Abs(level.Price - orderbook.TopBid.Price) < 0.0001m && 
                Math.Abs(level.Volume - orderbook.TopBid.Volume) < 0.0001m)
                continue;
                
            allBids.Add(level);
        }
        
        allBids = allBids.OrderByDescending(l => l.Price).ToList(); // Sort by price (descending for bids)

        return CalculateWeightedAverage(allBids, volume, topOfBookPrice, isBuy: false);
    }

    /// <summary>
    /// Core calculation logic for weighted average price across orderbook levels.
    /// </summary>
    private SlippageResult CalculateWeightedAverage(
        List<OrderbookLevel> levels, 
        decimal requestedVolume, 
        decimal topOfBookPrice,
        bool isBuy)
    {
        decimal remainingVolume = requestedVolume;
        decimal totalAmount = 0m;
        int levelsUsed = 0;
        decimal executableVolume = 0m;

        foreach (var level in levels)
        {
            if (remainingVolume <= 0)
                break;

            var volumeAtThisLevel = Math.Min(remainingVolume, level.Volume);
            totalAmount += volumeAtThisLevel * level.Price;
            executableVolume += volumeAtThisLevel;
            remainingVolume -= volumeAtThisLevel;
            levelsUsed++;

            _logger.LogTrace("Level {LevelNum}: {Volume} @ {Price} (remaining: {Remaining})",
                levelsUsed, volumeAtThisLevel, level.Price, remainingVolume);
        }

        var insufficientLiquidity = remainingVolume > 0.0001m; // Allow for tiny rounding errors
        var weightedAveragePrice = executableVolume > 0 ? totalAmount / executableVolume : 0m;

        // Calculate slippage percentage
        decimal slippagePercent;
        if (isBuy)
        {
            // For buys: positive slippage means paying more than top-of-book
            slippagePercent = ((weightedAveragePrice - topOfBookPrice) / topOfBookPrice) * 100m;
        }
        else
        {
            // For sells: positive slippage means receiving less than top-of-book
            slippagePercent = ((topOfBookPrice - weightedAveragePrice) / topOfBookPrice) * 100m;
        }

        _logger.LogDebug(
            "Slippage calculation: {RequestedVolume} {Direction} → {ExecutableVolume} executable, " +
            "WAP: {WAP:F4}, Slippage: {Slippage:F2}%, Levels: {Levels}, Insufficient: {Insufficient}",
            requestedVolume, isBuy ? "BUY" : "SELL", executableVolume,
            weightedAveragePrice, slippagePercent, levelsUsed, insufficientLiquidity);

        return new SlippageResult
        {
            WeightedAveragePrice = weightedAveragePrice,
            TotalAmount = totalAmount,
            LevelsUsed = levelsUsed,
            InsufficientLiquidity = insufficientLiquidity,
            ExecutableVolume = executableVolume,
            SlippagePercent = slippagePercent
        };
    }

    /// <summary>
    /// Calculates slippage-adjusted profit for an arbitrage opportunity with a custom trade size.
    /// Feature 003 (Phase 2 - T019).
    /// </summary>
    /// <param name="opportunity">Original arbitrage opportunity</param>
    /// <param name="buyOrderbook">Orderbook for the buy exchange</param>
    /// <param name="sellOrderbook">Orderbook for the sell exchange</param>
    /// <param name="tradeSize">Custom trade size in base currency (e.g., BTC)</param>
    /// <returns>SlippageAdjustedProfitResult with recalculated prices and profit</returns>
    public SlippageAdjustedProfitResult CalculateSlippageAdjustedProfit(
        Cryptar.Shared.DTOs.ArbitrageOpportunityDto opportunity,
        OrderbookSnapshot buyOrderbook,
        OrderbookSnapshot sellOrderbook,
        decimal tradeSize)
    {
        if (opportunity == null)
            throw new ArgumentNullException(nameof(opportunity));
        if (buyOrderbook == null)
            throw new ArgumentNullException(nameof(buyOrderbook));
        if (sellOrderbook == null)
            throw new ArgumentNullException(nameof(sellOrderbook));
        if (tradeSize <= 0)
            throw new ArgumentException("Trade size must be greater than zero", nameof(tradeSize));

        // Calculate buy slippage if trade size exceeds top level
        SlippageResult buySlippage;
        bool buySlippageApplied = tradeSize > buyOrderbook.TopAsk.Volume;
        
        if (buySlippageApplied)
        {
            buySlippage = CalculateBuySlippage(buyOrderbook, tradeSize);
            if (buySlippage.InsufficientLiquidity)
            {
                throw new InvalidOperationException(
                    $"Insufficient liquidity on {buyOrderbook.Exchange} to execute {tradeSize} BTC buy order. " +
                    $"Max executable: {buySlippage.ExecutableVolume} BTC");
            }
        }
        else
        {
            // No slippage - use top level
            buySlippage = new SlippageResult
            {
                WeightedAveragePrice = buyOrderbook.TopAsk.Price,
                LevelsUsed = 1,
                ExecutableVolume = tradeSize,
                InsufficientLiquidity = false,
                SlippagePercent = 0m
            };
        }

        // Calculate sell slippage if trade size exceeds top level
        SlippageResult sellSlippage;
        bool sellSlippageApplied = tradeSize > sellOrderbook.TopBid.Volume;
        
        if (sellSlippageApplied)
        {
            sellSlippage = CalculateSellSlippage(sellOrderbook, tradeSize);
            if (sellSlippage.InsufficientLiquidity)
            {
                throw new InvalidOperationException(
                    $"Insufficient liquidity on {sellOrderbook.Exchange} to execute {tradeSize} BTC sell order. " +
                    $"Max executable: {sellSlippage.ExecutableVolume} BTC");
            }
        }
        else
        {
            // No slippage - use top level
            sellSlippage = new SlippageResult
            {
                WeightedAveragePrice = sellOrderbook.TopBid.Price,
                LevelsUsed = 1,
                ExecutableVolume = tradeSize,
                InsufficientLiquidity = false,
                SlippagePercent = 0m
            };
        }

        // Calculate fees (proportional to trade size)
        var buyAmount = buySlippage.WeightedAveragePrice * tradeSize;
        var sellAmount = sellSlippage.WeightedAveragePrice * tradeSize;
        
        // Assume fee percentages from opportunity (or default to standard rates)
        var buyFeePercent = 0.26m / 100m; // 0.26% (Kraken taker default)
        var sellFeePercent = 0.60m / 100m; // 0.60% (Coinbase taker default)
        
        var buyFeeAmount = buyAmount * buyFeePercent;
        var sellFeeAmount = sellAmount * sellFeePercent;

        // Calculate profit
        var grossProfit = sellAmount - buyAmount;
        var netProfit = grossProfit - buyFeeAmount - sellFeeAmount;
        var netProfitPercent = (netProfit / buyAmount) * 100m;
        var spreadPercent = ((sellSlippage.WeightedAveragePrice - buySlippage.WeightedAveragePrice) 
            / buySlippage.WeightedAveragePrice) * 100m;

        _logger.LogDebug(
            "Slippage-adjusted profit: {TradeSize} BTC, Buy: {BuyPrice:F2} (slippage: {BuySlippage}), " +
            "Sell: {SellPrice:F2} (slippage: {SellSlippage}), Net profit: {NetProfit:F2} EUR ({NetProfitPct:F2}%)",
            tradeSize, buySlippage.WeightedAveragePrice, buySlippageApplied,
            sellSlippage.WeightedAveragePrice, sellSlippageApplied,
            netProfit, netProfitPercent);

        return new SlippageAdjustedProfitResult
        {
            TradeSize = tradeSize,
            ActualBuyPrice = buySlippage.WeightedAveragePrice,
            ActualSellPrice = sellSlippage.WeightedAveragePrice,
            BuySlippageApplied = buySlippageApplied,
            SellSlippageApplied = sellSlippageApplied,
            BuyLevelsUsed = buySlippage.LevelsUsed,
            SellLevelsUsed = sellSlippage.LevelsUsed,
            BuyFeeAmount = buyFeeAmount,
            SellFeeAmount = sellFeeAmount,
            GrossProfitAmount = grossProfit,
            NetProfitAmount = netProfit,
            NetProfitPercent = netProfitPercent,
            SpreadPercent = spreadPercent
        };
    }
}

