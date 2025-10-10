namespace Cryptar.Backend.Services;

using System.Collections.Concurrent;

/// <summary>
/// Rate-limiting service for SignalR broadcasts to prevent overwhelming clients.
/// Implements a token bucket algorithm with 10 messages/second limit.
/// </summary>
public class SignalRThrottleService
{
    private readonly ConcurrentDictionary<string, ThrottleState> _throttles = new();
    private readonly int _maxMessagesPerSecond;
    private readonly ILogger<SignalRThrottleService> _logger;

    public SignalRThrottleService(ILogger<SignalRThrottleService> logger, int maxMessagesPerSecond = 10)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _maxMessagesPerSecond = maxMessagesPerSecond;
    }

    /// <summary>
    /// Attempts to acquire permission to send a message for the given message type.
    /// </summary>
    /// <param name="messageType">The type of message (e.g., "PriceUpdate", "Opportunity")</param>
    /// <returns>True if message can be sent, false if throttled</returns>
    public bool TryAcquire(string messageType)
    {
        var state = _throttles.GetOrAdd(messageType, _ => new ThrottleState(_maxMessagesPerSecond));

        var now = DateTimeOffset.UtcNow;
        var canSend = state.TryAcquire(now);

        if (!canSend)
        {
            _logger.LogDebug("Message throttled: {MessageType} (limit: {Limit}/sec)", 
                messageType, _maxMessagesPerSecond);
        }

        return canSend;
    }

    /// <summary>
    /// Gets the current rate for a specific message type.
    /// </summary>
    public double GetCurrentRate(string messageType)
    {
        if (_throttles.TryGetValue(messageType, out var state))
        {
            return state.GetCurrentRate();
        }
        return 0;
    }

    private class ThrottleState
    {
        private readonly int _capacity;
        private readonly object _lock = new();
        private int _tokens;
        private DateTimeOffset _lastRefill;

        public ThrottleState(int capacity)
        {
            _capacity = capacity;
            _tokens = capacity;
            _lastRefill = DateTimeOffset.UtcNow;
        }

        public bool TryAcquire(DateTimeOffset now)
        {
            lock (_lock)
            {
                // Refill tokens based on elapsed time (1 token per 100ms for 10/sec)
                var elapsed = now - _lastRefill;
                if (elapsed.TotalMilliseconds >= 100)
                {
                    var tokensToAdd = (int)(elapsed.TotalMilliseconds / 100);
                    _tokens = Math.Min(_capacity, _tokens + tokensToAdd);
                    _lastRefill = now;
                }

                // Try to consume a token
                if (_tokens > 0)
                {
                    _tokens--;
                    return true;
                }

                return false;
            }
        }

        public double GetCurrentRate()
        {
            lock (_lock)
            {
                return _tokens;
            }
        }
    }
}

