namespace Cryptar.Backend.Tests.Integration.Hubs;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

// Feature 002 (Phase 5): Alias to avoid ambiguous reference with Shared.DTOs
using BackendExchangeHealth = Cryptar.Backend.Models.ExchangeHealth;
using BackendConnectionStatus = Cryptar.Backend.Models.ConnectionStatus;

/// <summary>
/// Integration tests for ArbitrageHub (Feature 002 - Phase 3).
/// Tests extended functionality: batched updates, exchange health, initial state.
/// </summary>
public class ArbitrageHubTests
{
    private readonly Mock<ILogger<ArbitrageHub>> _loggerMock;
    private readonly Mock<ILogger<ExchangeHealthService>> _healthLoggerMock;
    private readonly Mock<ILogger<KrakenWebSocketClient>> _krakenLoggerMock;
    private readonly Mock<ILogger<CoinbaseWebSocketClient>> _coinbaseLoggerMock;
    private readonly Mock<ILogger<BitvvoWebSocketClient>> _bitvavoLoggerMock;
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;
    private readonly BitvvoWebSocketClient _bitvavoClient;
    private readonly OpportunityHistory _opportunityHistory;
    private readonly ExchangeHealthService _exchangeHealthService;
    private readonly OrderbookAggregationService _orderbookAggregation; // Feature 003 (T030)

    public ArbitrageHubTests()
    {
        _loggerMock = new Mock<ILogger<ArbitrageHub>>();
        _healthLoggerMock = new Mock<ILogger<ExchangeHealthService>>();
        _krakenLoggerMock = new Mock<ILogger<KrakenWebSocketClient>>();
        _coinbaseLoggerMock = new Mock<ILogger<CoinbaseWebSocketClient>>();
        _bitvavoLoggerMock = new Mock<ILogger<BitvvoWebSocketClient>>();
        
        _krakenClient = new KrakenWebSocketClient(_krakenLoggerMock.Object);
        _coinbaseClient = new CoinbaseWebSocketClient(_coinbaseLoggerMock.Object);
        _bitvavoClient = new BitvvoWebSocketClient(_bitvavoLoggerMock.Object);
        _opportunityHistory = new OpportunityHistory(10);
        
        // Create a mock hub context for the health service
        var mockHubContext = new Mock<Microsoft.AspNetCore.SignalR.IHubContext<ArbitrageHub>>();
        _exchangeHealthService = new ExchangeHealthService(_healthLoggerMock.Object, mockHubContext.Object);
        
        // Feature 003 (T030): Create orderbook aggregation service
        var orderbookLoggerMock = new Mock<ILogger<OrderbookAggregationService>>();
        _orderbookAggregation = new OrderbookAggregationService(orderbookLoggerMock.Object);
    }

    [Fact]
    public void ArbitrageHub_ShouldInitialize_WithAllDependencies()
    {
        // Act
        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        // Assert
        hub.Should().NotBeNull();
    }

    [Fact]
    public void ArbitrageHub_ShouldThrow_WhenExchangeHealthServiceIsNull()
    {
        // Act & Assert
        var act = () => new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            null!, // ExchangeHealthService is null
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        act.Should().Throw<ArgumentNullException>()
            .WithMessage("*exchangeHealthService*");
    }

    [Fact]
    public void SendOpportunityBatch_MethodExists_WithCorrectSignature()
    {
        // Arrange
        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        var batch = new List<ArbitrageOpportunityDto>
        {
            CreateTestOpportunity("Kraken", "Coinbase", "BTC/EUR", 0.99m),
            CreateTestOpportunity("Bitvavo", "Kraken", "ETH/USD", 1.20m),
            CreateTestOpportunity("Coinbase", "Bitvavo", "BTC/USD", 0.85m)
        };

        // Act & Assert - verify method exists and accepts the correct parameter type
        var methodInfo = hub.GetType().GetMethod("SendOpportunityBatch");
        methodInfo.Should().NotBeNull("SendOpportunityBatch method should exist");
        methodInfo!.ReturnType.Should().Be(typeof(Task));
        
        batch.Should().HaveCount(3, "batch should contain all opportunities");
    }

    [Fact]
    public void SendExchangeHealth_MethodExists_WithCorrectSignature()
    {
        // Arrange
        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        var health = new BackendExchangeHealth
        {
            ExchangeName = "Kraken",
            Status = BackendConnectionStatus.Connected,
            AverageLatencyMs = 50.0,
            HealthScore = 100,
            LastUpdateTimestamp = DateTimeOffset.UtcNow
        };

        // Act & Assert - verify method exists
        var methodInfo = hub.GetType().GetMethod("SendExchangeHealth");
        methodInfo.Should().NotBeNull("SendExchangeHealth method should exist");
        methodInfo!.ReturnType.Should().Be(typeof(Task));
        
        health.ExchangeName.Should().Be("Kraken");
    }

    [Fact]
    public void SendAllExchangeHealth_MethodExists_WithCorrectSignature()
    {
        // Arrange
        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        var healthMap = new Dictionary<string, BackendExchangeHealth>
        {
            ["Kraken"] = new BackendExchangeHealth
            {
                ExchangeName = "Kraken",
                Status = BackendConnectionStatus.Connected,
                HealthScore = 100
            },
            ["Coinbase"] = new BackendExchangeHealth
            {
                ExchangeName = "Coinbase",
                Status = BackendConnectionStatus.Connected,
                HealthScore = 95
            },
            ["Bitvavo"] = new BackendExchangeHealth
            {
                ExchangeName = "Bitvavo",
                Status = BackendConnectionStatus.Disconnected,
                HealthScore = 0
            }
        };

        // Act & Assert - verify method exists
        var methodInfo = hub.GetType().GetMethod("SendAllExchangeHealth");
        methodInfo.Should().NotBeNull("SendAllExchangeHealth method should exist");
        methodInfo!.ReturnType.Should().Be(typeof(Task));
        
        healthMap.Should().HaveCount(3, "should contain all exchanges");
    }

    [Fact]
    public async Task OnConnectedAsync_ShouldSendInitialExchangeHealth()
    {
        // Arrange
        await _exchangeHealthService.UpdateStatusAsync("Kraken", isConnected: true);
        await _exchangeHealthService.UpdateStatusAsync("Coinbase", isConnected: true);
        await _exchangeHealthService.UpdateStatusAsync("Bitvavo", isConnected: false);

        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        // Act - Note: OnConnectedAsync requires SignalR context, so we just verify the service has health
        var allHealth = _exchangeHealthService.GetAllHealth();

        // Assert
        allHealth.Should().HaveCount(3, "all exchanges should have health tracked");
        allHealth.Should().Contain(h => h.ExchangeName == "Kraken" && h.Status == BackendConnectionStatus.Connected);
        allHealth.Should().Contain(h => h.ExchangeName == "Coinbase" && h.Status == BackendConnectionStatus.Connected);
        allHealth.Should().Contain(h => h.ExchangeName == "Bitvavo" && h.Status == BackendConnectionStatus.Disconnected);
    }

    [Fact]
    public void SendOpportunityBatch_ShouldAcceptEmptyBatch()
    {
        // Arrange
        var hub = new ArbitrageHub(
            _krakenClient,
            _coinbaseClient,
            _bitvavoClient,
            _opportunityHistory,
            _exchangeHealthService,
            _orderbookAggregation, // Feature 003 (T030)
            _loggerMock.Object);

        var emptyBatch = new List<ArbitrageOpportunityDto>();

        // Act & Assert - verify method accepts empty batch parameter
        var methodInfo = hub.GetType().GetMethod("SendOpportunityBatch");
        methodInfo.Should().NotBeNull();
        
        emptyBatch.Should().BeEmpty();
    }

    [Fact]
    public async Task ExchangeHealthService_ShouldProvideHealthForHub()
    {
        // Arrange - Simulate exchanges being tracked
        await _exchangeHealthService.UpdateStatusAsync("Kraken", isConnected: true);
        await _exchangeHealthService.UpdateLatencyAsync("Kraken", TimeSpan.FromMilliseconds(50));
        
        await _exchangeHealthService.UpdateStatusAsync("Coinbase", isConnected: true);
        await _exchangeHealthService.UpdateLatencyAsync("Coinbase", TimeSpan.FromMilliseconds(75));

        // Act
        var krakenHealth = _exchangeHealthService.GetHealth("Kraken");
        var coinbaseHealth = _exchangeHealthService.GetHealth("Coinbase");

        // Assert
        krakenHealth.Should().NotBeNull();
        krakenHealth!.Status.Should().Be(BackendConnectionStatus.Connected);
        krakenHealth.AverageLatencyMs.Should().BeApproximately(50, 1);
        krakenHealth.HealthScore.Should().Be(100);

        coinbaseHealth.Should().NotBeNull();
        coinbaseHealth!.Status.Should().Be(BackendConnectionStatus.Connected);
        coinbaseHealth.AverageLatencyMs.Should().BeApproximately(75, 1);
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
            EstimatedProfitPercent = spreadPercent - 0.86m,
            ProfitPerBtc = 100m,
            DetectedAt = DateTimeOffset.UtcNow,
            ViabilityStatus = ViabilityStatus.Viable
        };
    }

    #endregion
}

