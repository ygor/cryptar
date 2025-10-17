namespace Cryptar.Backend.Services;

using Cryptar.Backend.Configuration;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Feature 002 (Phase 15): Background service that connects to exchange WebSockets on startup
/// and manages reconnections. Supports dynamic multi-exchange configuration.
/// </summary>
public class ExchangeConnectionService : BackgroundService
{
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;
    private readonly BitvvoWebSocketClient _bitvavoClient;
    private readonly PriceAggregationService _priceAggregation;
    private readonly OrderbookAggregationService _orderbookAggregation; // Feature 003 (T015)
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly ExchangeConfigurationLoader _configLoader;
    private readonly ExchangeHealthService _exchangeHealthService;
    private readonly ILogger<ExchangeConnectionService> _logger;
    private readonly Dictionary<string, IExchangeWebSocketClient> _exchangeClients;

    public ExchangeConnectionService(
        KrakenWebSocketClient krakenClient,
        CoinbaseWebSocketClient coinbaseClient,
        BitvvoWebSocketClient bitvavoClient,
        PriceAggregationService priceAggregation,
        OrderbookAggregationService orderbookAggregation, // Feature 003 (T015)
        IHubContext<ArbitrageHub> hubContext,
        ExchangeConfigurationLoader configLoader,
        ExchangeHealthService exchangeHealthService,
        ILogger<ExchangeConnectionService> logger)
    {
        _krakenClient = krakenClient ?? throw new ArgumentNullException(nameof(krakenClient));
        _coinbaseClient = coinbaseClient ?? throw new ArgumentNullException(nameof(coinbaseClient));
        _bitvavoClient = bitvavoClient ?? throw new ArgumentNullException(nameof(bitvavoClient));
        _priceAggregation = priceAggregation ?? throw new ArgumentNullException(nameof(priceAggregation));
        _orderbookAggregation = orderbookAggregation ?? throw new ArgumentNullException(nameof(orderbookAggregation)); // Feature 003 (T015)
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _exchangeHealthService = exchangeHealthService ?? throw new ArgumentNullException(nameof(exchangeHealthService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Map exchange names to clients
        _exchangeClients = new Dictionary<string, IExchangeWebSocketClient>(StringComparer.OrdinalIgnoreCase)
        {
            ["Kraken"] = _krakenClient,
            ["Coinbase"] = _coinbaseClient,
            ["Bitvavo"] = _bitvavoClient
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🚀 Exchange Connection Service starting (Feature 002 - Multi-Exchange)...");

        try
        {
            // Load exchange configurations
            var exchangeConfigs = _configLoader.LoadExchangeConfigurations();
            var enabledExchanges = exchangeConfigs.Where(kvp => kvp.Value.Enabled).ToList();

            _logger.LogInformation("📋 Loaded {TotalCount} exchange configurations, {EnabledCount} enabled",
                exchangeConfigs.Count, enabledExchanges.Count);

            if (!enabledExchanges.Any())
            {
                _logger.LogWarning("⚠️ No exchanges enabled in configuration. Service will not connect to any exchanges.");
                await Task.Delay(Timeout.Infinite, stoppingToken);
                return;
            }

            // Wire up events for all enabled exchanges
            foreach (var (exchangeName, config) in enabledExchanges)
            {
                if (!_exchangeClients.TryGetValue(exchangeName, out var client))
                {
                    _logger.LogWarning("⚠️ Exchange '{Exchange}' is enabled but client not found. Skipping.", exchangeName);
                    continue;
                }

                _logger.LogInformation("🔌 Wiring up events for {Exchange}...", exchangeName);

                // Wire up price update events
                client.OnPriceUpdate += async (priceUpdate) =>
                {
                    _logger.LogDebug("💰 {Exchange} price update: {Pair} @ {Price}",
                        exchangeName, priceUpdate.TradingPair, priceUpdate.BidPrice);
                    await _priceAggregation.UpdatePriceAsync(priceUpdate);
                };

                // Feature 003 (T015): Wire up orderbook update events
                client.OnOrderbookUpdate += (orderbookSnapshot) =>
                {
                    _logger.LogDebug("📊 {Exchange} orderbook update: {Pair} (bid: {Bid}, ask: {Ask})",
                        exchangeName, orderbookSnapshot.TradingPair, 
                        orderbookSnapshot.TopBid.Price, orderbookSnapshot.TopAsk.Price);
                    _orderbookAggregation.UpdateOrderbook(orderbookSnapshot);
                };

                // Wire up connection status events
                client.OnConnectionStatusChanged += async (status) =>
                {
                    _logger.LogInformation("📊 {Exchange} connection status: {Status}",
                        exchangeName, status.IsConnected ? "Connected" : "Disconnected");
                    
                    // Update exchange health service
                    await _exchangeHealthService.UpdateStatusAsync(
                        exchangeName, 
                        status.IsConnected, 
                        status.ErrorMessage);
                    
                    await _hubContext.Clients.All.SendAsync(
                        "ReceiveConnectionStatus",
                        status,
                        stoppingToken);
                };
            }

            // Connect to all enabled exchanges
            _logger.LogInformation("🚀 Connecting to {Count} enabled exchanges: {Exchanges}...",
                enabledExchanges.Count, string.Join(", ", enabledExchanges.Select(e => e.Key)));

            var connectTasks = enabledExchanges
                .Where(kvp => _exchangeClients.ContainsKey(kvp.Key))
                .Select(kvp => ConnectAndSubscribeAsync(kvp.Key, kvp.Value, stoppingToken))
                .ToArray();

            _logger.LogInformation("⏳ Waiting for all exchanges to connect...");
            await Task.WhenAll(connectTasks);

            _logger.LogInformation("🎊 Exchange Connection Service started successfully - all enabled exchanges connected!");

            // Feature 003 (T015): Start periodic cleanup of stale orderbooks
            _ = Task.Run(async () => await RunOrderbookCleanupAsync(stoppingToken), stoppingToken);

            // Keep service alive
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Exchange Connection Service stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Fatal error in Exchange Connection Service");
            throw;
        }
    }

    private async Task ConnectAndSubscribeAsync(
        string exchangeName,
        ExchangeConfiguration config,
        CancellationToken cancellationToken)
    {
        if (!_exchangeClients.TryGetValue(exchangeName, out var client))
        {
            _logger.LogError("❌ Exchange client for '{Exchange}' not found", exchangeName);
            return;
        }

        _logger.LogInformation("🔌 Starting connection for {Exchange}...", exchangeName);
        
        try
        {
            // Connect to exchange
            _logger.LogInformation("🔌 Connecting to {Exchange}...", exchangeName);
            await client.ConnectAsync(cancellationToken);
            _logger.LogInformation("✅ {Exchange} connected successfully", exchangeName);
            
            // Subscribe to all configured trading pairs
            var tradingPairs = config.PairMappings?.Keys.ToList() ?? new List<string>();
            _logger.LogInformation("📡 Subscribing {Exchange} to {Count} trading pairs: {Pairs}",
                exchangeName, tradingPairs.Count, string.Join(", ", tradingPairs));

            foreach (var pair in tradingPairs)
            {
                try
                {
                    // Subscribe to price updates (ticker)
                    _logger.LogInformation("📡 Subscribing {Exchange} to {Pair} prices...", exchangeName, pair);
                    await client.SubscribeAsync(pair, cancellationToken);
                    _logger.LogInformation("✅ {Exchange} subscribed to {Pair} prices", exchangeName, pair);
                    
                    // Subscribe to orderbook updates (Feature 003)
                    _logger.LogInformation("📖 Subscribing {Exchange} to {Pair} orderbook...", exchangeName, pair);
                    // Type-specific subscription based on client type
                    if (client is KrakenWebSocketClient krakenClient)
                    {
                        await krakenClient.SubscribeToOrderbook(pair, 5, cancellationToken);
                    }
                    else if (client is CoinbaseWebSocketClient coinbaseClient)
                    {
                        await coinbaseClient.SubscribeToOrderbook(pair, cancellationToken);
                    }
                    else if (client is BitvvoWebSocketClient bitvavoClient)
                    {
                        await bitvavoClient.SubscribeToOrderbook(pair, cancellationToken);
                    }
                    _logger.LogInformation("✅ {Exchange} subscribed to {Pair} orderbook", exchangeName, pair);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Failed to subscribe {Exchange} to {Pair}", exchangeName, pair);
                    // Continue with other pairs even if one fails
                }
            }
            
            _logger.LogInformation("🎉 {Exchange} fully connected and subscribed to {Count} pairs (prices + orderbooks)",
                exchangeName, tradingPairs.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to connect {Exchange}", exchangeName);
            throw;
        }
    }

    /// <summary>
    /// Feature 003 (T015): Periodic background task to clean up stale orderbooks.
    /// Runs every 5 seconds.
    /// </summary>
    private async Task RunOrderbookCleanupAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🧹 Starting orderbook cleanup background task...");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                await _orderbookAggregation.CleanupStaleOrderbooksAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Orderbook cleanup task cancelled");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during orderbook cleanup");
            }
        }

        _logger.LogInformation("🧹 Orderbook cleanup task stopped");
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("🛑 Exchange Connection Service stopping...");

        // Disconnect all exchange clients
        var disconnectTasks = _exchangeClients.Values
            .Select(client => client.DisconnectAsync(cancellationToken))
            .ToArray();

        await Task.WhenAll(disconnectTasks);

        _logger.LogInformation("✅ All exchanges disconnected successfully");

        await base.StopAsync(cancellationToken);
    }
}

