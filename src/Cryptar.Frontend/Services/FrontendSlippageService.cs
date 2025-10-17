// Feature 003 (Phase 4 - T022): FrontendSlippageService Implementation
// Frontend mirror of backend slippage calculation for real-time UI updates

namespace Cryptar.Frontend.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models;

/// <summary>
/// Frontend service for calculating slippage-adjusted profits.
/// Mirrors backend SlippageCalculationService for real-time UI updates.
/// Feature 003 (Phase 4 - T022).
/// </summary>
public class FrontendSlippageService
{
    /// <summary>
    /// Calculates slippage-adjusted profit for an arbitrage opportunity with a custom trade size.
    /// Used for real-time profit recalculation in UI when user changes trade size.
    /// </summary>
    public SlippageAdjustedProfitResult CalculateSlippageAdjustedProfit(
        ArbitrageOpportunityDto opportunity,
        decimal tradeSize)
    {
        if (opportunity == null)
            throw new ArgumentNullException(nameof(opportunity));
        if (tradeSize <= 0)
            throw new ArgumentException("Trade size must be greater than zero", nameof(tradeSize));

        // Validate orderbooks are attached
        if (opportunity.BuyOrderbook == null || opportunity.SellOrderbook == null)
        {
            throw new InvalidOperationException(
                "Opportunity must include orderbook snapshots for slippage calculation. " +
                "Ensure BuyOrderbook and SellOrderbook are populated.");
        }

        var buyOrderbook = opportunity.BuyOrderbook;
        var sellOrderbook = opportunity.SellOrderbook;

        // Calculate buy slippage if trade size exceeds top level
        bool buySlippageApplied = tradeSize > buyOrderbook.TopAsk.Volume;
        SlippageResult buySlippage;
        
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
        bool sellSlippageApplied = tradeSize > sellOrderbook.TopBid.Volume;
        SlippageResult sellSlippage;
        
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
        
        // Use standard fee percentages (matching backend)
        var buyFeePercent = 0.26m / 100m; // 0.26% (Kraken taker)
        var sellFeePercent = 0.60m / 100m; // 0.60% (Coinbase taker)
        
        var buyFeeAmount = buyAmount * buyFeePercent;
        var sellFeeAmount = sellAmount * sellFeePercent;

        // Calculate profit
        var grossProfit = sellAmount - buyAmount;
        var netProfit = grossProfit - buyFeeAmount - sellFeeAmount;
        var netProfitPercent = (netProfit / buyAmount) * 100m;
        var spreadPercent = ((sellSlippage.WeightedAveragePrice - buySlippage.WeightedAveragePrice) 
            / buySlippage.WeightedAveragePrice) * 100m;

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

    /// <summary>
    /// Calculates slippage for buying (consuming ask side of orderbook).
    /// </summary>
    private SlippageResult CalculateBuySlippage(OrderbookSnapshot orderbook, decimal volume)
    {
        if (orderbook == null)
            throw new ArgumentNullException(nameof(orderbook));
        if (volume <= 0)
            throw new ArgumentException("Volume must be greater than zero", nameof(volume));

        var topOfBookPrice = orderbook.TopAsk.Price;

        // Collect all unique ask levels
        var allAsks = new List<OrderbookLevel> { orderbook.TopAsk };
        
        // Add additional levels (skip duplicates of TopAsk)
        foreach (var level in orderbook.AskLevels.Where(l => l.Price > 0 && l.Volume > 0))
        {
            if (Math.Abs(level.Price - orderbook.TopAsk.Price) < 0.0001m && 
                Math.Abs(level.Volume - orderbook.TopAsk.Volume) < 0.0001m)
                continue;
            allAsks.Add(level);
        }
        
        allAsks = allAsks.OrderBy(l => l.Price).ToList();

        return CalculateWeightedAverage(allAsks, volume, topOfBookPrice, isBuy: true);
    }

    /// <summary>
    /// Calculates slippage for selling (consuming bid side of orderbook).
    /// </summary>
    private SlippageResult CalculateSellSlippage(OrderbookSnapshot orderbook, decimal volume)
    {
        if (orderbook == null)
            throw new ArgumentNullException(nameof(orderbook));
        if (volume <= 0)
            throw new ArgumentException("Volume must be greater than zero", nameof(volume));

        var topOfBookPrice = orderbook.TopBid.Price;

        // Collect all unique bid levels
        var allBids = new List<OrderbookLevel> { orderbook.TopBid };
        
        // Add additional levels (skip duplicates of TopBid)
        foreach (var level in orderbook.BidLevels.Where(l => l.Price > 0 && l.Volume > 0))
        {
            if (Math.Abs(level.Price - orderbook.TopBid.Price) < 0.0001m && 
                Math.Abs(level.Volume - orderbook.TopBid.Volume) < 0.0001m)
                continue;
            allBids.Add(level);
        }
        
        allBids = allBids.OrderByDescending(l => l.Price).ToList();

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
        }

        var insufficientLiquidity = remainingVolume > 0.0001m;
        var weightedAveragePrice = executableVolume > 0 ? totalAmount / executableVolume : 0m;

        // Calculate slippage percentage
        decimal slippagePercent;
        if (isBuy)
        {
            slippagePercent = ((weightedAveragePrice - topOfBookPrice) / topOfBookPrice) * 100m;
        }
        else
        {
            slippagePercent = ((topOfBookPrice - weightedAveragePrice) / topOfBookPrice) * 100m;
        }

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
}







