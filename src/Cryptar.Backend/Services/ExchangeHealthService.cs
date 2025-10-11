namespace Cryptar.Backend.Services;

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

/// <summary>
/// Feature 002: Tracks health metrics for all exchanges.
/// Monitors connection status, latency, reconnection attempts, and calculates health scores.
/// Broadcasts health updates to UI via SignalR.
/// </summary>
public class ExchangeHealthService
{
    private readonly ILogger<ExchangeHealthService> _logger;
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly ConcurrentDictionary<string, ExchangeHealth> _exchangeHealth = new();
    private readonly ConcurrentDictionary<string, LatencyTracker> _latencyTrackers = new();

    public ExchangeHealthService(
        ILogger<ExchangeHealthService> logger,
        IHubContext<ArbitrageHub> hubContext)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
    }

    /// <summary>
    /// Gets health status for a specific exchange.
    /// </summary>
    public ExchangeHealth? GetHealth(string exchange)
    {
        _exchangeHealth.TryGetValue(exchange, out var health);
        return health;
    }

    /// <summary>
    /// Gets health status for all tracked exchanges.
    /// </summary>
    public List<ExchangeHealth> GetAllHealth()
    {
        return _exchangeHealth.Values.ToList();
    }

    /// <summary>
    /// Updates connection status for an exchange.
    /// Broadcasts health update to all clients via SignalR.
    /// </summary>
    public async Task UpdateStatusAsync(string exchange, bool isConnected, string? errorMessage = null)
    {
        var health = _exchangeHealth.GetOrAdd(exchange, _ => new ExchangeHealth 
        { 
            ExchangeName = exchange,
            Status = ConnectionStatus.Disconnected 
        });
        
        // Update connection status
        health.Status = isConnected ? ConnectionStatus.Connected : ConnectionStatus.Disconnected;
        health.LastUpdateTimestamp = DateTimeOffset.UtcNow;
        health.LastErrorMessage = errorMessage ?? string.Empty;
        
        // Reset reconnection attempts on successful connection
        if (isConnected)
        {
            health.ReconnectionAttempts = 0;
        }
        
        // Recalculate health score
        health.HealthScore = ExchangeHealth.CalculateHealthScore(health);
        
        _logger.LogInformation("📊 {Exchange} health: Status={Status}, Score={Score}, Latency={Latency}ms",
            exchange, health.Status, health.HealthScore, health.AverageLatencyMs);

        await BroadcastHealthAsync(health);
    }

    /// <summary>
    /// Updates latency for an exchange using sliding window average.
    /// </summary>
    public async Task UpdateLatencyAsync(string exchange, TimeSpan latency)
    {
        var tracker = _latencyTrackers.GetOrAdd(exchange, _ => new LatencyTracker(maxSamples: 100));
        tracker.AddSample(latency);

        if (_exchangeHealth.TryGetValue(exchange, out var health))
        {
            health.AverageLatencyMs = tracker.GetAverage().TotalMilliseconds;
            health.HealthScore = ExchangeHealth.CalculateHealthScore(health);
            await BroadcastHealthAsync(health);
        }
    }

    /// <summary>
    /// Increments reconnection attempt counter for an exchange.
    /// </summary>
    public async Task IncrementReconnectionAttemptsAsync(string exchange)
    {
        if (_exchangeHealth.TryGetValue(exchange, out var health))
        {
            health.ReconnectionAttempts++;
            health.HealthScore = ExchangeHealth.CalculateHealthScore(health);
            _logger.LogWarning("🔁 {Exchange} reconnection attempt #{Attempts}", exchange, health.ReconnectionAttempts);
            await BroadcastHealthAsync(health);
        }
    }

    /// <summary>
    /// Broadcasts health update to all SignalR clients.
    /// </summary>
    private async Task BroadcastHealthAsync(ExchangeHealth health)
    {
        try
        {
            await _hubContext.Clients.All.SendAsync("ReceiveExchangeHealth", health);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to broadcast health for {Exchange}", health.ExchangeName);
        }
    }

    /// <summary>
    /// Helper class to track latency with sliding window average.
    /// </summary>
    private class LatencyTracker
    {
        private readonly Queue<TimeSpan> _samples;
        private readonly int _maxSamples;
        private readonly object _lock = new();

        public LatencyTracker(int maxSamples)
        {
            _maxSamples = maxSamples;
            _samples = new Queue<TimeSpan>(maxSamples);
        }

        public void AddSample(TimeSpan latency)
        {
            lock (_lock)
            {
                if (_samples.Count >= _maxSamples)
                {
                    _samples.Dequeue();
                }
                _samples.Enqueue(latency);
            }
        }

        public TimeSpan GetAverage()
        {
            lock (_lock)
            {
                if (_samples.Count == 0)
                    return TimeSpan.Zero;

                var avgMs = _samples.Average(s => s.TotalMilliseconds);
                return TimeSpan.FromMilliseconds(avgMs);
            }
        }
    }
}

