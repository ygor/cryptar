namespace Cryptar.Shared.Models;

/// <summary>
/// Operational readiness checks for executing an arbitrage opportunity
/// </summary>
public class OperationalReadiness
{
    /// <summary>
    /// Sufficient balance available on both exchanges
    /// </summary>
    public bool Balance { get; set; }
    
    /// <summary>
    /// APIs are healthy and rate limits OK
    /// </summary>
    public bool Api { get; set; }
    
    /// <summary>
    /// KYC approved, withdrawals enabled
    /// </summary>
    public bool Kyc { get; set; }
    
    /// <summary>
    /// Asset route is feasible (networks match, etc.)
    /// </summary>
    public bool Route { get; set; }
    
    /// <summary>
    /// Orderbook depth supports the intended size
    /// </summary>
    public bool Depth { get; set; }
    
    /// <summary>
    /// Hedge/inventory management available
    /// </summary>
    public bool Hedge { get; set; }
    
    /// <summary>
    /// True if all readiness checks pass
    /// </summary>
    public bool IsFullyReady => Balance && Api && Kyc && Route && Depth && Hedge;
}

