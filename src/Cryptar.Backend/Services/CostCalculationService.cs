namespace Cryptar.Backend.Services;

using Cryptar.Shared.Models;

/// <summary>
/// Service for calculating comprehensive arbitrage costs (NAI model)
/// </summary>
public class CostCalculationService
{
    private readonly ILogger<CostCalculationService> _logger;
    
    public CostCalculationService(ILogger<CostCalculationService> logger)
    {
        _logger = logger;
    }
    
    /// <summary>
    /// Estimate slippage based on notional size and liquidity score
    /// </summary>
    public decimal EstimateSlippagePct(decimal notional, decimal liquidity)
    {
        // base = log10(notional) / 100; liquidity adjustment
        var baseSlippage = Math.Log10((double)Math.Max(1, notional)) / 100.0;
        var liquidityAdjustment = 1.0 / (1.0 + (double)liquidity);
        var slippage = baseSlippage * liquidityAdjustment;
        
        // Clamp between 0.005% and 1%
        return (decimal)Math.Clamp(slippage, 0.00005, 0.01);
    }
    
    /// <summary>
    /// Calculate comprehensive costs for an opportunity
    /// </summary>
    /// <param name="grossSpread">Gross spread percentage (e.g., 0.005 for 0.5%)</param>
    /// <param name="takerFee">Fee per leg (e.g., 0.0007 for 0.07%)</param>
    /// <param name="isMaker">True if using maker orders</param>
    /// <param name="notional">Trade size in quote currency</param>
    /// <param name="liquidity">Liquidity score (0.5-2.5)</param>
    public OpportunityCosts CalculateCosts(
        decimal grossSpread,
        decimal takerFee,
        bool isMaker,
        decimal notional,
        decimal liquidity)
    {
        // Fees: taker uses full fee, maker uses ~50% (typical maker rebate)
        var feePerLeg = isMaker ? takerFee * 0.5m : takerFee;
        var fees = feePerLeg * 2m; // Two legs (buy + sell)
        
        // Slippage: depends on size and liquidity
        var slippage = EstimateSlippagePct(notional, liquidity);
        
        // Other costs (placeholder - wire to real data in production)
        var funding = 0m;   // Funding rate for perpetuals
        var transfer = 0m;  // Withdrawal/deposit costs
        var fx = 0m;        // FX conversion if cross-currency
        var borrow = 0m;    // Margin/borrow costs
        
        return new OpportunityCosts
        {
            Fees = fees,
            Slippage = slippage,
            Funding = funding,
            Transfer = transfer,
            Fx = fx,
            Borrow = borrow
        };
    }
    
    /// <summary>
    /// Calculate NAI (Net-After-All-In) percentage
    /// </summary>
    public decimal CalculateNaiPercent(decimal grossSpread, OpportunityCosts costs)
    {
        return grossSpread - costs.Total;
    }
    
    /// <summary>
    /// Estimate liquidity score from orderbook data
    /// Returns a score between 0.5 (poor) and 2.5 (excellent)
    /// </summary>
    public decimal EstimateLiquidity(decimal? buyVolumeAvailable, decimal? sellVolumeAvailable)
    {
        if (!buyVolumeAvailable.HasValue || !sellVolumeAvailable.HasValue)
        {
            return 0.5m; // Default poor liquidity if no data
        }
        
        var minVolume = Math.Min(buyVolumeAvailable.Value, sellVolumeAvailable.Value);
        
        // Map volume to liquidity score
        // < 0.1 BTC: 0.5-1.0
        // 0.1-1 BTC: 1.0-1.5
        // 1-5 BTC: 1.5-2.0
        // > 5 BTC: 2.0-2.5
        if (minVolume < 0.1m) return 0.5m + (minVolume / 0.1m) * 0.5m;
        if (minVolume < 1m) return 1.0m + ((minVolume - 0.1m) / 0.9m) * 0.5m;
        if (minVolume < 5m) return 1.5m + ((minVolume - 1m) / 4m) * 0.5m;
        return Math.Min(2.5m, 2.0m + ((minVolume - 5m) / 10m) * 0.5m);
    }
    
    /// <summary>
    /// Mock readiness checks (replace with real implementation)
    /// </summary>
    public OperationalReadiness EstimateReadiness(
        string buyExchange,
        string sellExchange,
        string tradingPair,
        decimal liquidity)
    {
        // In production, check actual API status, balances, KYC status, etc.
        var random = new Random(HashCode.Combine(buyExchange, sellExchange, tradingPair));
        
        return new OperationalReadiness
        {
            Balance = random.NextDouble() > 0.1,  // 90% chance
            Api = random.NextDouble() > 0.05,     // 95% chance
            Kyc = random.NextDouble() > 0.15,     // 85% chance
            Route = true,                         // Always assume route exists
            Depth = liquidity > 0.8m,            // Good depth if liquidity is decent
            Hedge = random.NextDouble() > 0.2     // 80% chance
        };
    }
    
    /// <summary>
    /// Estimate latency for an exchange pair (mock - replace with real measurements)
    /// </summary>
    public int EstimateLatencyMs(string buyExchange, string sellExchange)
    {
        // In production, track actual API response times
        var random = new Random(HashCode.Combine(buyExchange, sellExchange));
        return 30 + random.Next(40); // 30-70ms range
    }
}

