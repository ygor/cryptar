namespace Cryptar.Backend.Tests.Unit.Services;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for ExchangeHealthService.
/// Tests connection status tracking, latency calculation, health scoring, and SignalR broadcasting.
/// Feature 002: Provides detailed health metrics for all exchanges to UI.
/// </summary>
public class ExchangeHealthServiceTests
{
    private readonly Mock<ILogger<ExchangeHealthService>> _loggerMock;
    private readonly Mock<IHubContext<ArbitrageHub>> _hubContextMock;
    private readonly Mock<IClientProxy> _clientProxyMock;

    public ExchangeHealthServiceTests()
    {
        _loggerMock = new Mock<ILogger<ExchangeHealthService>>();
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
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void GetHealth_ShouldReturnNull_ForUnknownExchange()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);

        // Act
        var health = service.GetHealth("UnknownExchange");

        // Assert
        health.Should().BeNull("exchange has not been tracked yet");
    }

    [Fact]
    public async Task UpdateStatus_ShouldCreateHealthEntry_ForNewExchange()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);

        // Act
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Assert
        var health = service.GetHealth("Kraken");
        health.Should().NotBeNull();
        health!.ExchangeName.Should().Be("Kraken");
        health.Status.Should().Be(ConnectionStatus.Connected);
    }

    [Fact]
    public async Task UpdateStatus_ShouldUpdateConnectionStatus_Connected()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: false, "Initial disconnect");

        // Act
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Assert
        var health = service.GetHealth("Kraken");
        health!.Status.Should().Be(ConnectionStatus.Connected);
        health.LastErrorMessage.Should().BeEmpty("error should be cleared on successful connection");
    }

    [Fact]
    public async Task UpdateStatus_ShouldUpdateConnectionStatus_Disconnected()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Act
        await service.UpdateStatusAsync("Kraken", isConnected: false, "Connection lost");

        // Assert
        var health = service.GetHealth("Kraken");
        health!.Status.Should().Be(ConnectionStatus.Disconnected);
        health.LastErrorMessage.Should().Be("Connection lost");
    }

    [Fact]
    public async Task UpdateLatency_ShouldTrackLatency()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Act
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(50));

        // Assert
        var health = service.GetHealth("Kraken");
        health!.AverageLatencyMs.Should().BeApproximately(50, 1);
    }

    [Fact]
    public async Task UpdateLatency_ShouldCalculateSlidingWindowAverage()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Act - update latency multiple times
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(100));
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(200));
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(300));

        // Assert - average should be ~200ms
        var health = service.GetHealth("Kraken");
        health!.AverageLatencyMs.Should().BeApproximately(200, 10);
    }

    [Fact]
    public async Task IncrementReconnectionAttempts_ShouldTrackReconnections()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: false);

        // Act
        await service.IncrementReconnectionAttemptsAsync("Kraken");
        await service.IncrementReconnectionAttemptsAsync("Kraken");
        await service.IncrementReconnectionAttemptsAsync("Kraken");

        // Assert
        var health = service.GetHealth("Kraken");
        health!.ReconnectionAttempts.Should().Be(3);
    }

    [Fact]
    public async Task IncrementReconnectionAttempts_ShouldResetOnSuccessfulConnection()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: false);
        await service.IncrementReconnectionAttemptsAsync("Kraken");
        await service.IncrementReconnectionAttemptsAsync("Kraken");

        // Act - successful reconnection
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Assert
        var health = service.GetHealth("Kraken");
        health!.ReconnectionAttempts.Should().Be(0, "reconnection count resets on successful connection");
    }

    [Fact]
    public async Task HealthScore_ShouldBe100_WhenConnectedWithLowLatency()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(50));

        // Act
        var health = service.GetHealth("Kraken");

        // Assert
        health!.HealthScore.Should().Be(100, "connected with low latency should have perfect score");
    }

    [Fact]
    public async Task HealthScore_ShouldBe0_WhenDisconnected()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: false);

        // Act
        var health = service.GetHealth("Kraken");

        // Assert
        health!.HealthScore.Should().Be(0, "disconnected should have zero score");
    }

    [Fact]
    public async Task HealthScore_ShouldDecrease_WithHighLatency()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);
        await service.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(1000)); // High latency

        // Act
        var health = service.GetHealth("Kraken");

        // Assert
        health!.HealthScore.Should().BeLessThan(100, "high latency should decrease health score");
        health.HealthScore.Should().BeGreaterThan(0, "but still positive if connected");
    }

    [Fact]
    public async Task HealthScore_ShouldDecrease_WithReconnectionAttempts()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: false);
        
        // Simulate multiple reconnection attempts
        for (int i = 0; i < 5; i++)
        {
            await service.IncrementReconnectionAttemptsAsync("Kraken");
        }

        // Act
        var health = service.GetHealth("Kraken");

        // Assert - disconnected with reconnection attempts
        health!.HealthScore.Should().Be(0, "disconnected should have zero score regardless of reconnection attempts");
        health.ReconnectionAttempts.Should().Be(5);
    }

    [Fact]
    public async Task GetAllHealth_ShouldReturnAllTrackedExchanges()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        await service.UpdateStatusAsync("Kraken", isConnected: true);
        await service.UpdateStatusAsync("Coinbase", isConnected: true);
        await service.UpdateStatusAsync("Bitvavo", isConnected: false);

        // Act
        var allHealth = service.GetAllHealth();

        // Assert
        allHealth.Should().HaveCount(3);
        allHealth.Should().Contain(h => h.ExchangeName == "Kraken");
        allHealth.Should().Contain(h => h.ExchangeName == "Coinbase");
        allHealth.Should().Contain(h => h.ExchangeName == "Bitvavo");
    }

    [Fact]
    public async Task BroadcastHealth_ShouldSendToSignalRClients()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);
        ExchangeHealth? broadcastedHealth = null;
        
        _clientProxyMock
            .Setup(c => c.SendCoreAsync(
                "ReceiveExchangeHealth",
                It.IsAny<object[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object[], CancellationToken>((method, args, token) =>
            {
                if (args.Length > 0 && args[0] is ExchangeHealth health)
                {
                    broadcastedHealth = health;
                }
            })
            .Returns(Task.CompletedTask);

        // Act
        await service.UpdateStatusAsync("Kraken", isConnected: true);

        // Assert
        broadcastedHealth.Should().NotBeNull("health should be broadcast on status update");
        broadcastedHealth!.ExchangeName.Should().Be("Kraken");
    }

    [Fact]
    public async Task UpdateStatus_ShouldBeThreadSafe()
    {
        // Arrange
        var service = new ExchangeHealthService(_loggerMock.Object, _hubContextMock.Object);

        // Act - update from multiple threads simultaneously
        var tasks = Enumerable.Range(0, 100).Select(i =>
            service.UpdateStatusAsync($"Exchange{i % 3}", isConnected: i % 2 == 0)
        );

        await Task.WhenAll(tasks);

        // Assert - all exchanges should be tracked
        var allHealth = service.GetAllHealth();
        allHealth.Should().HaveCount(3, "should have 3 unique exchanges (0, 1, 2)");
    }
}

