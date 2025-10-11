namespace Cryptar.Shared.DTOs;

/// <summary>
/// Connection status for exchange WebSocket connections
/// Feature 002 (Phase 5): Moved from Backend.Models to Shared for Blazor WASM compatibility
/// </summary>
public enum ConnectionStatus
{
    Connected,
    Disconnected,
    Reconnecting,
    Error
}

/// <summary>
/// Real-time health metrics for exchange WebSocket connections.
/// Tracks connection status, latency, errors, and calculates overall health score.
/// Feature 002 (Phase 5): Moved from Backend.Models to Shared for Blazor WASM compatibility
/// </summary>
public class ExchangeHealthDto
{
    /// <summary>
    /// Exchange name
    /// </summary>
    public string ExchangeName { get; init; } = string.Empty;

    /// <summary>
    /// Current connection status
    /// </summary>
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Disconnected;

    /// <summary>
    /// Timestamp of last successful price update received
    /// </summary>
    public DateTimeOffset? LastUpdateTimestamp { get; set; }

    /// <summary>
    /// Average latency in milliseconds (sliding window of last 100 updates)
    /// </summary>
    public double AverageLatencyMs { get; set; }

    /// <summary>
    /// Number of reconnection attempts since last successful connection
    /// </summary>
    public int ReconnectionAttempts { get; set; }

    /// <summary>
    /// Last error message (if any)
    /// Sanitized to remove sensitive details
    /// </summary>
    public string? LastErrorMessage { get; set; }

    /// <summary>
    /// Health score (0-100)
    /// 100 = perfect (connected, low latency, no errors)
    /// 0 = critical (disconnected, high reconnection attempts)
    /// </summary>
    public int HealthScore { get; set; } = 100;

    /// <summary>
    /// List of trading pairs this exchange is subscribed to
    /// </summary>
    public List<string> SubscribedPairs { get; set; } = new();

    /// <summary>
    /// Calculates the health score based on connection status, latency, and staleness
    /// </summary>
    /// <param name="health">Exchange health object</param>
    /// <returns>Health score (0-100)</returns>
    public static int CalculateHealthScore(ExchangeHealthDto health)
    {
        if (health.Status == ConnectionStatus.Disconnected) return 0;
        if (health.Status == ConnectionStatus.Error) return 10;

        int score = 100;

        // Deduct for reconnection attempts (max -30 points)
        score -= Math.Min(health.ReconnectionAttempts * 10, 30);

        // Deduct for high latency (max -40 points)
        if (health.AverageLatencyMs > 500) score -= 40;
        else if (health.AverageLatencyMs > 200) score -= 20;
        else if (health.AverageLatencyMs > 100) score -= 10;

        // Deduct for stale data (max -30 points)
        if (health.LastUpdateTimestamp.HasValue)
        {
            var staleness = DateTimeOffset.UtcNow - health.LastUpdateTimestamp.Value;
            if (staleness.TotalSeconds > 10) score -= 30;
            else if (staleness.TotalSeconds > 5) score -= 15;
        }

        return Math.Max(score, 0);
    }

    /// <summary>
    /// Validates the ExchangeHealth entity
    /// </summary>
    /// <returns>True if valid, false otherwise</returns>
    public bool IsValid()
    {
        // ExchangeName must be non-empty
        if (string.IsNullOrWhiteSpace(ExchangeName)) return false;

        // LastUpdateTimestamp must be in the past (not future)
        if (LastUpdateTimestamp.HasValue && LastUpdateTimestamp.Value > DateTimeOffset.UtcNow)
            return false;

        // AverageLatencyMs must be non-negative
        if (AverageLatencyMs < 0) return false;

        // ReconnectionAttempts must be non-negative
        if (ReconnectionAttempts < 0) return false;

        // HealthScore must be in range [0, 100]
        if (HealthScore < 0 || HealthScore > 100) return false;

        return true;
    }
}

