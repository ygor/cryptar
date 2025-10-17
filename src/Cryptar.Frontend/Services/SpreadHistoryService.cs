namespace Cryptar.Frontend.Services;

using Cryptar.Shared.DTOs;
using static Cryptar.Frontend.Components.SpreadSparkline;

/// <summary>
/// Service for tracking rolling spread history (60-180s window)
/// Enables sparkline visualization of temporal patterns
/// </summary>
public class SpreadHistoryService
{
    private readonly Dictionary<string, List<SpreadDataPoint>> _spreadHistory = new();
    private readonly TimeSpan _retentionWindow = TimeSpan.FromSeconds(180); // 3 minutes
    private readonly int _maxDataPoints = 180; // One per second max
    
    /// <summary>
    /// Updates spread history for an exchange pair and symbol
    /// </summary>
    public void UpdateSpread(string buyExchange, string sellExchange, string symbol, decimal spreadPercent)
    {
        var key = GetKey(buyExchange, sellExchange, symbol);
        
        if (!_spreadHistory.ContainsKey(key))
        {
            _spreadHistory[key] = new List<SpreadDataPoint>();
        }
        
        var history = _spreadHistory[key];
        var now = DateTimeOffset.UtcNow;
        
        // Add new data point
        history.Add(new SpreadDataPoint
        {
            Timestamp = now,
            SpreadPercent = spreadPercent
        });
        
        // Remove old data points (outside retention window)
        var cutoff = now - _retentionWindow;
        history.RemoveAll(dp => dp.Timestamp < cutoff);
        
        // Limit to max data points (keep most recent)
        if (history.Count > _maxDataPoints)
        {
            history.RemoveRange(0, history.Count - _maxDataPoints);
        }
    }
    
    /// <summary>
    /// Gets spread history for an exchange pair and symbol
    /// </summary>
    public List<SpreadDataPoint> GetSpreadHistory(string buyExchange, string sellExchange, string symbol)
    {
        var key = GetKey(buyExchange, sellExchange, symbol);
        return _spreadHistory.TryGetValue(key, out var history) 
            ? new List<SpreadDataPoint>(history) 
            : new List<SpreadDataPoint>();
    }
    
    /// <summary>
    /// Gets all unique exchange pairs that have history
    /// </summary>
    public List<(string BuyExchange, string SellExchange)> GetExchangePairs()
    {
        return _spreadHistory.Keys
            .Select(k =>
            {
                var parts = k.Split('|');
                return (parts[0], parts[1]);
            })
            .Distinct()
            .ToList();
    }
    
    /// <summary>
    /// Gets all symbols for a specific exchange pair
    /// </summary>
    public List<string> GetSymbols(string buyExchange, string sellExchange)
    {
        var prefix = $"{buyExchange}|{sellExchange}|";
        return _spreadHistory.Keys
            .Where(k => k.StartsWith(prefix))
            .Select(k => k.Substring(prefix.Length))
            .Distinct()
            .OrderBy(s => s)
            .ToList();
    }
    
    /// <summary>
    /// Clears all history (useful for reset/reconnect)
    /// </summary>
    public void Clear()
    {
        _spreadHistory.Clear();
    }
    
    private static string GetKey(string buyExchange, string sellExchange, string symbol)
    {
        return $"{buyExchange}|{sellExchange}|{symbol}";
    }
}

