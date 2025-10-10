namespace Cryptar.Backend.Services;

using Cryptar.Backend.Configuration;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Hubs;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

/// <summary>
/// Background service that connects to exchange WebSockets on startup
/// and manages reconnections.
/// </summary>
public class ExchangeConnectionService : BackgroundService
{
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;
    private readonly PriceAggregationService _priceAggregation;
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly ExchangeSettings _settings;
    private readonly ILogger<ExchangeConnectionService> _logger;

    public ExchangeConnectionService(
        KrakenWebSocketClient krakenClient,
        CoinbaseWebSocketClient coinbaseClient,
        PriceAggregationService priceAggregation,
        IHubContext<ArbitrageHub> hubContext,
        IOptions<ExchangeSettings> settings,
        ILogger<ExchangeConnectionService> logger)
    {
        _krakenClient = krakenClient ?? throw new ArgumentNullException(nameof(krakenClient));
        _coinbaseClient = coinbaseClient ?? throw new ArgumentNullException(nameof(coinbaseClient));
        _priceAggregation = priceAggregation ?? throw new ArgumentNullException(nameof(priceAggregation));
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        _settings = settings.Value ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Exchange Connection Service starting...");

        try
        {
            // Wire up price update events to aggregation service
            _krakenClient.OnPriceUpdate += async (priceUpdate) =>
            {
                await _priceAggregation.UpdatePriceAsync(priceUpdate);
            };

            _coinbaseClient.OnPriceUpdate += async (priceUpdate) =>
            {
                await _priceAggregation.UpdatePriceAsync(priceUpdate);
            };

            // Wire up connection status events to SignalR broadcasts
            _krakenClient.OnConnectionStatusChanged += async (status) =>
            {
                _logger.LogInformation("Kraken connection status changed: {Status}", status.IsConnected ? "Connected" : "Disconnected");
                await _hubContext.Clients.All.SendAsync(
                    "ReceiveConnectionStatus",
                    status,
                    stoppingToken);
            };

            _coinbaseClient.OnConnectionStatusChanged += async (status) =>
            {
                _logger.LogInformation("Coinbase connection status changed: {Status}", status.IsConnected ? "Connected" : "Disconnected");
                await _hubContext.Clients.All.SendAsync(
                    "ReceiveConnectionStatus",
                    status,
                    stoppingToken);
            };

            // Connect to both exchanges
            var connectTasks = new[]
            {
                ConnectAndSubscribeAsync(_krakenClient, stoppingToken),
                ConnectAndSubscribeAsync(_coinbaseClient, stoppingToken)
            };

            await Task.WhenAll(connectTasks);

            _logger.LogInformation("Exchange Connection Service started successfully");

            // Keep service alive
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Exchange Connection Service stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fatal error in Exchange Connection Service");
            throw;
        }
    }

    private async Task ConnectAndSubscribeAsync(
        IExchangeWebSocketClient client,
        CancellationToken cancellationToken)
    {
        await client.ConnectAsync(cancellationToken);
        await client.SubscribeAsync(_settings.TradingPair, cancellationToken);
        _logger.LogInformation("{Exchange} connected and subscribed to {TradingPair}",
            client.Exchange, _settings.TradingPair);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Exchange Connection Service stopping...");

        await Task.WhenAll(
            _krakenClient.DisconnectAsync(cancellationToken),
            _coinbaseClient.DisconnectAsync(cancellationToken)
        );

        await base.StopAsync(cancellationToken);
    }
}

