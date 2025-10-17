namespace Cryptar.Backend.Tests.Integration.Hubs;

using System;
using System.Threading.Tasks;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services; // Feature 002 (T034)
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Integration tests for ArbitrageHub.
/// Tests OpportunityDetected broadcast, PriceUpdated events, ConnectionStatusChanged,
/// and ReceiveOpportunityHistory on connect.
/// </summary>
public class ArbitrageHubIntegrationTests
{
    private readonly Mock<KrakenWebSocketClient> _mockKrakenClient;
    private readonly Mock<CoinbaseWebSocketClient> _mockCoinbaseClient;
    private readonly Mock<BitvvoWebSocketClient> _mockBitvavoClient;
    private readonly OpportunityHistory _opportunityHistory;
    private readonly ExchangeHealthService _exchangeHealthService; // Feature 002 (T034)
    private readonly Mock<ILogger<ArbitrageHub>> _mockLogger;

    public ArbitrageHubIntegrationTests()
    {
        _mockKrakenClient = new Mock<KrakenWebSocketClient>(
            Mock.Of<ILogger<KrakenWebSocketClient>>(),
            null!);
        _mockCoinbaseClient = new Mock<CoinbaseWebSocketClient>(
            Mock.Of<ILogger<CoinbaseWebSocketClient>>(),
            null!);
        _mockBitvavoClient = new Mock<BitvvoWebSocketClient>(
            Mock.Of<ILogger<BitvvoWebSocketClient>>(),
            null!);
        _opportunityHistory = new OpportunityHistory(10);
        _mockLogger = new Mock<ILogger<ArbitrageHub>>();
        
        // Feature 002 (T034): Add ExchangeHealthService
        var mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        _exchangeHealthService = new ExchangeHealthService(
            Mock.Of<ILogger<ExchangeHealthService>>(),
            mockHubContext.Object);
    }

    private ArbitrageHub CreateHub(Mock<IHubCallerClients> mockClients)
    {
        // Feature 003 (T030): Create orderbook aggregation service for tests
        var orderbookLoggerMock = new Mock<ILogger<OrderbookAggregationService>>();
        var orderbookAggregation = new OrderbookAggregationService(orderbookLoggerMock.Object);
        
        var hub = new ArbitrageHub(
            _mockKrakenClient.Object,
            _mockCoinbaseClient.Object,
            _mockBitvavoClient.Object,
            _opportunityHistory,
            _exchangeHealthService, // Feature 002 (T034)
            orderbookAggregation, // Feature 003 (T030)
            _mockLogger.Object)
        {
            Clients = mockClients.Object
        };
        return hub;
    }
    [Fact]
    public async Task SendOpportunity_ShouldBroadcastToAllClients()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var opportunity = new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = 50000.00m,
            SellPrice = 50500.00m,
            SpreadPercent = 1.00m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = DateTimeOffset.UtcNow
        };

        // Act
        await hub.SendOpportunity(opportunity);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceiveOpportunity",
                It.Is<object[]>(o => o.Length == 1 && o[0] == opportunity),
                default),
            Times.Once,
            "should broadcast opportunity to all clients");
    }

    [Fact]
    public async Task SendPriceUpdate_ShouldBroadcastToAllClients()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var priceUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        await hub.SendPriceUpdate(priceUpdate);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceivePriceUpdate",
                It.Is<object[]>(o => o.Length == 1 && o[0] == priceUpdate),
                default),
            Times.Once,
            "should broadcast price update to all clients");
    }

    [Fact]
    public async Task SendConnectionStatus_ShouldBroadcastToAllClients()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var status = ExchangeConnectionStatusDto.CreateConnected("Kraken");

        // Act
        await hub.SendConnectionStatus(status);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceiveConnectionStatus",
                It.Is<object[]>(o => o.Length == 1 && o[0] == status),
                default),
            Times.Once,
            "should broadcast connection status to all clients");
    }

    [Fact]
    public async Task SendOpportunityHistory_ShouldBroadcastToAllClients()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var opportunities = new List<ArbitrageOpportunityDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BuyExchange = "Kraken",
                SellExchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BuyPrice = 50000.00m,
                SellPrice = 50500.00m,
                SpreadPercent = 1.00m,
                EstimatedProfitPercent = 0.14m,
                DetectedAt = DateTimeOffset.UtcNow
            }
        };

        // Act
        await hub.SendOpportunityHistory(opportunities);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceiveOpportunityHistory",
                It.Is<object[]>(o => o.Length == 1),
                default),
            Times.Once,
            "should broadcast opportunity history to all clients");
    }

    [Fact]
    public async Task SendError_ShouldBroadcastToAllClients()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var errorMessage = "WebSocket connection lost";

        // Act
        await hub.SendError(errorMessage);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceiveError",
                It.Is<object[]>(o => o.Length == 1 && o[0].ToString() == errorMessage),
                default),
            Times.Once,
            "should broadcast error message to all clients");
    }

    [Fact]
    public void ArbitrageHub_ShouldInheritFromHub()
    {
        // Arrange & Act
        var hubType = typeof(ArbitrageHub);

        // Assert
        hubType.Should().BeDerivedFrom<Hub>("ArbitrageHub must inherit from SignalR Hub");
    }

    [Fact]
    public async Task SendOpportunity_ShouldHandleNullOpportunityGracefully()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        // Act - should not throw
        Func<Task> act = async () => await hub.SendOpportunity(null!);

        // Assert
        await act.Should().NotThrowAsync("hub should handle null input gracefully");
    }

    [Fact]
    public async Task Hub_ShouldSupportMultipleConcurrentBroadcasts()
    {
        // Arrange
        var mockClients = new Mock<IHubCallerClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);

        var hub = CreateHub(mockClients);

        var tasks = new List<Task>();

        // Act - Send 100 concurrent broadcasts
        for (int i = 0; i < 100; i++)
        {
            var opportunity = new ArbitrageOpportunityDto
            {
                Id = Guid.NewGuid(),
                BuyExchange = "Kraken",
                SellExchange = "Coinbase",
                TradingPair = "BTC/EUR",
                BuyPrice = 50000.00m + i,
                SellPrice = 50500.00m + i,
                SpreadPercent = 1.00m,
                EstimatedProfitPercent = 0.14m,
                DetectedAt = DateTimeOffset.UtcNow
            };
            tasks.Add(hub.SendOpportunity(opportunity));
        }

        await Task.WhenAll(tasks);

        // Assert
        mockClientProxy.Verify(
            x => x.SendCoreAsync(
                "ReceiveOpportunity",
                It.IsAny<object[]>(),
                default),
            Times.Exactly(100),
            "should handle 100 concurrent broadcasts");
    }
}

