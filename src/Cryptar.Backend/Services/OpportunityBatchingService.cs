namespace Cryptar.Backend.Services;

using System.Collections.Concurrent;
using Cryptar.Backend.Hubs;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Feature 002: Batches arbitrage opportunities to throttle UI updates.
/// Drains buffer every 100ms, max 10 batches/second to prevent frontend overload.
/// Runs as a BackgroundService for continuous processing.
/// </summary>
public class OpportunityBatchingService : BackgroundService
{
    private readonly ILogger<OpportunityBatchingService> _logger;
    private readonly IHubContext<ArbitrageHub> _hubContext;
    private readonly ConcurrentQueue<ArbitrageOpportunityDto> _buffer = new();
    private readonly TimeSpan _batchInterval = TimeSpan.FromMilliseconds(100);

    public OpportunityBatchingService(
        ILogger<OpportunityBatchingService> logger,
        IHubContext<ArbitrageHub> hubContext)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hubContext = hubContext ?? throw new ArgumentNullException(nameof(hubContext));
    }

    /// <summary>
    /// Enqueues an opportunity for batched broadcasting.
    /// Thread-safe for concurrent calls from multiple exchanges.
    /// </summary>
    public void EnqueueOpportunity(ArbitrageOpportunityDto opportunity)
    {
        _buffer.Enqueue(opportunity);
        _logger.LogDebug("✅ Opportunity enqueued: {BuyEx}→{SellEx} {Pair} {Spread}%",
            opportunity.BuyExchange, opportunity.SellExchange, opportunity.TradingPair, opportunity.SpreadPercent);
    }

    /// <summary>
    /// Background task that drains buffer every 100ms and broadcasts batches.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🔄 OpportunityBatchingService started (100ms interval, max 10 batches/sec)");

        using var timer = new PeriodicTimer(_batchInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessBatchAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("🔄 OpportunityBatchingService stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ OpportunityBatchingService error");
        }

        _logger.LogInformation("🔄 OpportunityBatchingService stopped");
    }

    /// <summary>
    /// Drains the buffer and broadcasts all opportunities in a single batch.
    /// </summary>
    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        if (_buffer.IsEmpty)
        {
            return; // Skip empty batches
        }

        var batch = new List<ArbitrageOpportunityDto>();

        // Drain all opportunities from buffer
        while (_buffer.TryDequeue(out var opportunity))
        {
            batch.Add(opportunity);
        }

        if (batch.Count == 0)
        {
            return;
        }

        try
        {
            // Broadcast batch via SignalR
            _logger.LogInformation("📤 Broadcasting batch of {Count} opportunities", batch.Count);
            
            await _hubContext.Clients.All.SendAsync(
                "ReceiveOpportunityBatch",
                batch,
                cancellationToken);

            _logger.LogTrace("✅ Batch broadcast complete ({Count} opportunities)", batch.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to broadcast opportunity batch");
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("🔄 OpportunityBatchingService graceful shutdown initiated");
        return base.StopAsync(cancellationToken);
    }
}

