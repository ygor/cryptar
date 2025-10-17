namespace Cryptar.Frontend.Services;

using static Cryptar.Frontend.Components.EventRail;

/// <summary>
/// Tracks threshold crossing events with severity levels and TTL
/// </summary>
public class ThresholdEventService
{
    private readonly List<ThresholdEvent> _events = new();
    private readonly Dictionary<string, bool> _lastState = new();
    private readonly TimeSpan _eventTtl = TimeSpan.FromSeconds(20);
    
    public IReadOnlyList<ThresholdEvent> Events => _events.AsReadOnly();
    
    public event Action? OnEventsChanged;
    
    /// <summary>
    /// Checks if a spread crosses the threshold and creates an event
    /// </summary>
    public void CheckThreshold(
        string symbol,
        string buyExchange,
        string sellExchange,
        decimal netPercent,
        decimal threshold)
    {
        var key = $"{symbol}:{buyExchange}->{sellExchange}";
        var above = netPercent >= threshold;
        var wasAbove = _lastState.GetValueOrDefault(key, false);
        
        // Trigger event on crossing (not above -> above)
        if (above && !wasAbove)
        {
            var severity = netPercent >= threshold * 2 ? "strong" : "moderate";
            var now = DateTimeOffset.UtcNow;
            
            _events.Insert(0, new ThresholdEvent
            {
                Id = $"{key}:{now.ToUnixTimeMilliseconds()}",
                Timestamp = now,
                Symbol = symbol,
                BuyExchange = buyExchange,
                SellExchange = sellExchange,
                NetPercent = netPercent,
                Severity = severity,
                ExpiresAt = now + _eventTtl,
                Pinned = false
            });
            
            // Keep only last 100 events
            if (_events.Count > 100)
            {
                _events.RemoveRange(100, _events.Count - 100);
            }
            
            OnEventsChanged?.Invoke();
        }
        
        _lastState[key] = above;
    }
    
    /// <summary>
    /// Purges expired events (except pinned)
    /// </summary>
    public void PurgeExpired()
    {
        var now = DateTimeOffset.UtcNow;
        var countBefore = _events.Count;
        
        _events.RemoveAll(e => !e.Pinned && e.ExpiresAt <= now);
        
        if (_events.Count != countBefore)
        {
            OnEventsChanged?.Invoke();
        }
    }
    
    /// <summary>
    /// Dismisses an event by ID
    /// </summary>
    public void DismissEvent(string id)
    {
        _events.RemoveAll(e => e.Id == id);
        OnEventsChanged?.Invoke();
    }
    
    /// <summary>
    /// Toggles pin status of an event
    /// </summary>
    public void TogglePin(string id)
    {
        var evt = _events.FirstOrDefault(e => e.Id == id);
        if (evt != null)
        {
            evt.Pinned = !evt.Pinned;
            OnEventsChanged?.Invoke();
        }
    }
    
    /// <summary>
    /// Clears all events
    /// </summary>
    public void Clear()
    {
        _events.Clear();
        _lastState.Clear();
        OnEventsChanged?.Invoke();
    }
}

