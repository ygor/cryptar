namespace Cryptar.Frontend.Services;

using Cryptar.Shared.DTOs;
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

    public HubConnectionState ConnectionState => _connection?.State ?? HubConnectionState.Disconnected;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public ArbitrageHubConnection(ILogger<ArbitrageHubConnection> logger, IConfiguration configuration)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hubUrl = configuration["BackendUrl"] ?? "http://localhost:5000";
    }

    public async Task StartAsync()
    {
        _logger.LogInformation("Connecting to SignalR hub at {HubUrl}...", _hubUrl);

        _connection = new HubConnectionBuilder()
            .WithUrl($"{_hubUrl}/arbitrageHub")
            .WithAutomaticReconnect(new CustomRetryPolicy())
            .Build();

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
            _logger.LogInformation("{Exchange} connection status: {IsConnected}", 
                status.Exchange, status.IsConnected);
            OnConnectionStatusReceived?.Invoke(status);
        });

        _connection.On<IEnumerable<ArbitrageOpportunityDto>>("ReceiveOpportunityHistory", history =>
        {
            _logger.LogInformation("Opportunity history received: {Count} opportunities", 
                history.Count());
            OnOpportunityHistoryReceived?.Invoke(history);
        });

        _connection.On<string>("ReceiveError", error =>
        {
            _logger.LogError("Error received from hub: {Error}", error);
            OnErrorReceived?.Invoke(error);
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
            await _connection.StartAsync();
            _logger.LogInformation("Connected to SignalR hub");
            OnConnectionStateChanged?.Invoke("Connected");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to SignalR hub");
            OnConnectionStateChanged?.Invoke("Failed");
            throw;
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

