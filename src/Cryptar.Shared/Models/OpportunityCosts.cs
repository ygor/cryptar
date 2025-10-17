namespace Cryptar.Shared.Models;

/// <summary>
/// Comprehensive cost breakdown for arbitrage opportunities
/// NAI (Net-After-All-In) = Gross Spread - Total Costs
/// </summary>
public class OpportunityCosts
{
    /// <summary>
    /// Trading fees (maker/taker) - percentage
    /// </summary>
    public decimal Fees { get; set; }
    
    /// <summary>
    /// Estimated slippage impact - percentage
    /// </summary>
    public decimal Slippage { get; set; }
    
    /// <summary>
    /// Funding costs (perpetuals) - percentage
    /// </summary>
    public decimal Funding { get; set; }
    
    /// <summary>
    /// Transfer/withdrawal costs - percentage
    /// </summary>
    public decimal Transfer { get; set; }
    
    /// <summary>
    /// FX conversion costs - percentage
    /// </summary>
    public decimal Fx { get; set; }
    
    /// <summary>
    /// Borrow/margin costs - percentage
    /// </summary>
    public decimal Borrow { get; set; }
    
    /// <summary>
    /// Total cost (sum of all components) - percentage
    /// </summary>
    public decimal Total => Fees + Slippage + Funding + Transfer + Fx + Borrow;
}

