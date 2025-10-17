namespace Cryptar.Frontend.Services;

using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models; // Feature 003 (T030)
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

public class ArbitrageHubConnection : IAsyncDisposable
{
    private readonly ILogger<ArbitrageHubConnection> _logger;
    private readonly string _hubUrl;
    private HubConnection? _connection;
    private int _reconnectAttempts = 0;

    public event Action<ArbitrageOpportunityDto>? OnOpportunityReceived;
    public event Action<PriceUpdateDto>? OnPriceUpdateReceived;
    public event Action<ExchangeConnectionStatusDto>? OnConnectionStatusReceived;
    public event Action<IEnumerable<ArbitrageOpportunityDto>>? OnOpportunityHistoryReceived;
    public event Action<string>? OnErrorReceived;
    public event Action<string>? OnConnectionStateChanged;
    
    // Feature 002 (Phase 4 - T023): Batched opportunity events
    public event Action<List<ArbitrageOpportunityDto>>? OnOpportunityBatchReceived;
    
    // Feature 002 (Phase 5 - T058): Exchange health events
    public event Action<ExchangeHealthDto>? OnExchangeHealthReceived;
    public event Action<Dictionary<string, ExchangeHealthDto>>? OnAllExchangeHealthReceived;

    // Feature 003 (T030): Orderbook events
    public event Action<OrderbookSnapshot>? OnOrderbookSnapshotReceived;
    public event Action<string, string, string>? OnOrderbookErrorReceived; // exchange, pair, error

    public HubConnectionState ConnectionState => _connection?.State ?? HubConnectionState.Disconnected;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public ArbitrageHubConnection(ILogger<ArbitrageHubConnection> logger, IConfiguration configuration)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hubUrl = configuration["BackendUrl"] ?? "http://localhost:5100";
        
        // DEBUG: Console logging to verify configuration
        Console.WriteLine($"[ArbitrageHubConnection] Constructor called");
        Console.WriteLine($"[ArbitrageHubConnection] BackendUrl from config: {configuration["BackendUrl"]}");
        Console.WriteLine($"[ArbitrageHubConnection] Final _hubUrl: {_hubUrl}");
    }

    public async Task StartAsync()
    {
        Console.WriteLine($"[ArbitrageHubConnection] StartAsync called");
        Console.WriteLine($"[ArbitrageHubConnection] Connecting to: {_hubUrl}/arbitrageHub");
        _logger.LogInformation("Connecting to SignalR hub at {HubUrl}...", _hubUrl);

        _connection = new HubConnectionBuilder()
            .WithUrl($"{_hubUrl}/arbitrageHub")
            .WithAutomaticReconnect(new CustomRetryPolicy())
            .Build();
        
        Console.WriteLine($"[ArbitrageHubConnection] HubConnection built successfully");

        // Register event handlers
        _connection.On<ArbitrageOpportunityDto>("ReceiveOpportunity", opportunity =>
        {
            _logger.LogDebug("Opportunity received: {OpportunityId}", opportunity.Id);
            OnOpportunityReceived?.Invoke(opportunity);
        });

        _connection.On<PriceUpdateDto>("ReceivePriceUpdate", priceUpdate =>
        {
            _logger.LogDebug("Price update received: {Exchange} {TradingPair}", 
                priceUpdate.Exchange, priceUpdate.TradingPair);
            OnPriceUpdateReceived?.Invoke(priceUpdate);
        });

        _connection.On<ExchangeConnectionStatusDto>("ReceiveConnectionStatus", status =>
        {
            Console.WriteLine($"[SignalR] ReceiveConnectionStatus: {status.Exchange} - Connected: {status.IsConnected}");
            _logger.LogInformation("{Exchange} connection status: {IsConnected}", 
                status.Exchange, status.IsConnected);
            OnConnectionStatusReceived?.Invoke(status);
        });

        _connection.On<IEnumerable<ArbitrageOpportunityDto>>("ReceiveOpportunityHistory", history =>
        {
            Console.WriteLine($"[SignalR] ReceiveOpportunityHistory: {history.Count()} opportunities");
            _logger.LogInformation("Opportunity history received: {Count} opportunities", 
                history.Count());
            Console.WriteLine($"[SignalR] Invoking OnOpportunityHistoryReceived event...");
            OnOpportunityHistoryReceived?.Invoke(history);
            Console.WriteLine($"[SignalR] OnOpportunityHistoryReceived event invoked");
        });

        // Feature 002 (Phase 4 - T023): Batched opportunity updates
        _connection.On<List<ArbitrageOpportunityDto>>("ReceiveOpportunityBatch", batch =>
        {
            Console.WriteLine($"[SignalR] ReceiveOpportunityBatch: {batch.Count} opportunities");
            _logger.LogDebug("Opportunity batch received: {Count} opportunities", batch.Count);
            OnOpportunityBatchReceived?.Invoke(batch);
        });

        _connection.On<string>("ReceiveError", error =>
        {
            _logger.LogError("Error received from hub: {Error}", error);
            OnErrorReceived?.Invoke(error);
        });

        // Feature 002 (Phase 5 - T058): Exchange health handlers
        _connection.On<ExchangeHealthDto>("ReceiveExchangeHealth", health =>
        {
            Console.WriteLine($"[SignalR] ReceiveExchangeHealth: {health.ExchangeName} - Status: {health.Status}, Score: {health.HealthScore}");
            _logger.LogDebug("Exchange health received: {Exchange} - Score: {Score}", 
                health.ExchangeName, health.HealthScore);
            OnExchangeHealthReceived?.Invoke(health);
        });

        _connection.On<Dictionary<string, ExchangeHealthDto>>("ReceiveAllExchangeHealth", healthMap =>
        {
            Console.WriteLine($"[SignalR] ReceiveAllExchangeHealth: {healthMap.Count} exchanges");
            foreach (var kvp in healthMap)
            {
                Console.WriteLine($"  - {kvp.Key}: Status={kvp.Value.Status}, Score={kvp.Value.HealthScore}");
            }
            _logger.LogInformation("All exchange health received: {Count} exchanges", 
                healthMap.Count);
            OnAllExchangeHealthReceived?.Invoke(healthMap);
        });

        // Feature 003 (T030): Orderbook snapshot handler
        _connection.On<OrderbookSnapshot>("ReceiveOrderbookSnapshot", orderbook =>
        {
            Console.WriteLine($"[SignalR] ReceiveOrderbookSnapshot: {orderbook.Exchange} {orderbook.TradingPair}");
            _logger.LogDebug("Orderbook snapshot received: {Exchange} {TradingPair}", 
                orderbook.Exchange, orderbook.TradingPair);
            OnOrderbookSnapshotReceived?.Invoke(orderbook);
        });

        _connection.On<string, string, string>("ReceiveOrderbookError", (exchange, pair, error) =>
        {
            Console.WriteLine($"[SignalR] ReceiveOrderbookError: {exchange} {pair} - {error}");
            _logger.LogWarning("Orderbook error: {Exchange} {TradingPair} - {Error}", 
                exchange, pair, error);
            OnOrderbookErrorReceived?.Invoke(exchange, pair, error);
        });

        _connection.Reconnecting += error =>
        {
            _reconnectAttempts++;
            _logger.LogWarning("Reconnecting to hub (attempt {Attempt}): {Error}", 
                _reconnectAttempts, error?.Message);
            OnConnectionStateChanged?.Invoke("Reconnecting");
            return Task.CompletedTask;
        };

        _connection.Reconnected += connectionId =>
        {
            _reconnectAttempts = 0;
            _logger.LogInformation("Reconnected to hub: {ConnectionId}", connectionId);
            OnConnectionStateChanged?.Invoke("Connected");
            return Task.CompletedTask;
        };

        _connection.Closed += error =>
        {
            _logger.LogWarning("Connection closed: {Error}", error?.Message);
            OnConnectionStateChanged?.Invoke("Disconnected");
            return Task.CompletedTask;
        };

        try
        {
            Console.WriteLine($"[ArbitrageHubConnection] Attempting to start connection...");
            await _connection.StartAsync();
            Console.WriteLine($"[ArbitrageHubConnection] ✅ Connected successfully! State: {_connection.State}");
            _logger.LogInformation("Connected to SignalR hub");
            OnConnectionStateChanged?.Invoke("Connected");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ArbitrageHubConnection] ❌ Connection failed: {ex.Message}");
            Console.WriteLine($"[ArbitrageHubConnection] Exception type: {ex.GetType().Name}");
            Console.WriteLine($"[ArbitrageHubConnection] Stack trace: {ex.StackTrace}");
            _logger.LogError(ex, "Failed to connect to SignalR hub");
            OnConnectionStateChanged?.Invoke("Failed");
            throw;
        }
    }

    // Feature 003 (T030): Request orderbook snapshot from backend
    /// <summary>
    /// Requests the current orderbook snapshot for a specific exchange and trading pair.
    /// The response will be received via OnOrderbookSnapshotReceived event.
    /// </summary>
    public async Task RequestOrderbookSnapshot(string exchange, string tradingPair)
    {
        if (_connection == null || _connection.State != HubConnectionState.Connected)
        {
            _logger.LogWarning("Cannot request orderbook: not connected");
            return;
        }

        try
        {
            Console.WriteLine($"[ArbitrageHubConnection] Requesting orderbook: {exchange} {tradingPair}");
            await _connection.InvokeAsync("RequestOrderbookSnapshot", exchange, tradingPair);
            _logger.LogDebug("Orderbook snapshot requested: {Exchange} {TradingPair}", exchange, tradingPair);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting orderbook: {Exchange} {TradingPair}", exchange, tradingPair);
        }
    }

    public async Task StopAsync()
    {
        if (_connection != null)
        {
            await _connection.StopAsync();
            _logger.LogInformation("Disconnected from SignalR hub");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
        {
            await _connection.DisposeAsync();
        }
    }

    /// <summary>
    /// Custom retry policy: 3 immediate attempts, then exponential backoff
    /// </summary>
    private class CustomRetryPolicy : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext retryContext)
        {
            // First 3 attempts: immediate (0ms)
            if (retryContext.PreviousRetryCount < 3)
                return TimeSpan.Zero;

            // Then exponential backoff: 1s, 2s, 4s, 8s, 16s, max 32s
            var backoffSeconds = Math.Min(Math.Pow(2, retryContext.PreviousRetryCount - 3), 32);
            return TimeSpan.FromSeconds(backoffSeconds);
        }
    }
}

