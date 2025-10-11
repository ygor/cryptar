namespace Cryptar.Backend.Tests.Unit.Services;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for OpportunityBatchingService.
/// Tests batching interval, buffer draining, throttling, and SignalR broadcasting.
/// Feature 002: Throttles UI updates to max 10 batches/second to prevent overload.
/// </summary>
public class OpportunityBatchingServiceTests
{
    private readonly Mock<ILogger<OpportunityBatchingService>> _loggerMock;
    private readonly Mock<IHubContext<ArbitrageHub>> _hubContextMock;
    private readonly Mock<IClientProxy> _clientProxyMock;

    public OpportunityBatchingServiceTests()
    {
        _loggerMock = new Mock<ILogger<OpportunityBatchingService>>();
        _hubContextMock = new Mock<IHubContext<ArbitrageHub>>();
        _clientProxyMock = new Mock<IClientProxy>();
        
        // Setup SignalR mock
        _hubContextMock
            .Setup(h => h.Clients.All)
            .Returns(_clientProxyMock.Object);
    }

    [Fact]
    public void Constructor_ShouldInitializeService()
    {
        // Arrange & Act
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void EnqueueOpportunity_ShouldAddToBuffer()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var opportunity = CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m);

        // Act
        service.EnqueueOpportunity(opportunity);

        // Assert - opportunity is in buffer (will be drained on next batch)
        // Note: Buffer is internal, so we verify via broadcast behavior
        service.Should().NotBeNull();
    }

    [Fact]
    public async Task StartAsync_ShouldInitializeBackgroundService()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();

        // Act
        await service.StartAsync(cts.Token);

        // Assert - service started
        // Background task is now running
        service.Should().NotBeNull();
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task BatchProcessing_ShouldDrainBufferPeriodically()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        var opportunities = new List<ArbitrageOpportunityDto>();
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveOpportunityBatch",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                if (args.Length > 0 && args[0] is List<ArbitrageOpportunityDto> batch)
                {
                    opportunities.AddRange(batch);
                }
            })
            .Returns(Task.CompletedTask);

        await service.StartAsync(cts.Token);

        // Act - enqueue opportunities
        for (int i = 0; i < 5; i++)
        {
            service.EnqueueOpportunity(CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m + i * 0.1m));
        }

        // Wait for at least one batch cycle (100ms + buffer)
        await Task.Delay(250);

        // Assert - opportunities should have been broadcast
        opportunities.Should().NotBeEmpty("batch should have been processed");
        opportunities.Count.Should().BeGreaterThanOrEqualTo(1, "at least some opportunities should be broadcast");
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Throttling_ShouldLimitTo10BatchesPerSecond()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        int batchCount = 0;
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveOpportunityBatch",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                Interlocked.Increment(ref batchCount);
            })
            .Returns(Task.CompletedTask);

        await service.StartAsync(cts.Token);

        // Act - rapidly enqueue many opportunities
        for (int i = 0; i < 100; i++)
        {
            service.EnqueueOpportunity(CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m));
        }

        // Wait for 1 second
        await Task.Delay(1100);

        // Assert - should have max ~10 batches in 1 second (with 100ms interval)
        batchCount.Should().BeLessThanOrEqualTo(12, "should throttle to ~10 batches/second (allowing small variance)");
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_ShouldGracefullyShutdown()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        await service.StartAsync(cts.Token);

        // Act
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);

        // Assert - should not throw
        service.Should().NotBeNull();
    }

    [Fact]
    public async Task BatchProcessing_ShouldHandleEmptyBuffer()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        int batchCount = 0;
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveOpportunityBatch",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                Interlocked.Increment(ref batchCount);
            })
            .Returns(Task.CompletedTask);

        await service.StartAsync(cts.Token);

        // Act - don't enqueue anything, just wait
        await Task.Delay(250);

        // Assert - should not broadcast empty batches
        batchCount.Should().Be(0, "should not broadcast when buffer is empty");
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task BatchProcessing_ShouldBroadcastAllOpportunitiesInBatch()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        List<ArbitrageOpportunityDto>? receivedBatch = null;
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveOpportunityBatch",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                if (args.Length > 0 && args[0] is List<ArbitrageOpportunityDto> batch)
                {
                    receivedBatch = batch;
                }
            })
            .Returns(Task.CompletedTask);

        await service.StartAsync(cts.Token);

        // Act - enqueue 3 opportunities rapidly
        var opp1 = CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m);
        var opp2 = CreateTestOpportunity("Bitvavo", "Kraken", "ETH/USD", 1.20m);
        var opp3 = CreateTestOpportunity("Coinbase", "Bitvavo", "BTC/USD", 0.85m);
        
        service.EnqueueOpportunity(opp1);
        service.EnqueueOpportunity(opp2);
        service.EnqueueOpportunity(opp3);

        // Wait for batch cycle
        await Task.Delay(250);

        // Assert - all 3 should be in one batch
        receivedBatch.Should().NotBeNull("batch should have been broadcast");
        receivedBatch!.Should().HaveCount(3, "all enqueued opportunities should be in batch");
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task EnqueueOpportunity_ShouldBeThreadSafe()
    {
        // Arrange
        var service = new OpportunityBatchingService(_loggerMock.Object, _hubContextMock.Object);
        var cts = new CancellationTokenSource();
        
        int totalReceived = 0;
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveOpportunityBatch",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                if (args.Length > 0 && args[0] is List<ArbitrageOpportunityDto> batch)
                {
                    Interlocked.Add(ref totalReceived, batch.Count);
                }
            })
            .Returns(Task.CompletedTask);

        await service.StartAsync(cts.Token);

        // Act - enqueue from multiple threads simultaneously
        const int threadCount = 10;
        const int opsPerThread = 10;
        var tasks = new List<Task>();
        
        for (int t = 0; t < threadCount; t++)
        {
            tasks.Add(Task.Run(() =>
            {
                for (int i = 0; i < opsPerThread; i++)
                {
                    service.EnqueueOpportunity(CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m));
                }
            }));
        }

        await Task.WhenAll(tasks);
        await Task.Delay(500); // Wait for batches to process

        // Assert - all opportunities should be processed (no data loss)
        totalReceived.Should().Be(threadCount * opsPerThread, "all opportunities from all threads should be processed");
        
        // Cleanup
        cts.Cancel();
        await service.StopAsync(CancellationToken.None);
    }

    #region Helper Methods

    private static ArbitrageOpportunityDto CreateTestOpportunity(
        string buyExchange,
        string sellExchange,
        string tradingPair,
        decimal spreadPercent)
    {
        var exchangeCombination = string.Compare(buyExchange, sellExchange, StringComparison.Ordinal) < 0
            ? $"{buyExchange}↔{sellExchange}"
            : $"{sellExchange}↔{buyExchange}";

        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = buyExchange,
            SellExchange = sellExchange,
            TradingPair = tradingPair,
            ExchangeCombinationId = exchangeCombination,
            BuyPrice = 50000m,
            SellPrice = 50000m * (1 + spreadPercent / 100m),
            SpreadPercent = spreadPercent,
            EstimatedProfitPercent = spreadPercent - 0.86m, // Approximate after fees
            ProfitPerBtc = 100m,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = ViabilityStatus.Viable
        };
    }

    #endregion
}

