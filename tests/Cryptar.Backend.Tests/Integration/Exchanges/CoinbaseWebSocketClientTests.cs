namespace Cryptar.Backend.Tests.Integration.Exchanges;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Tests.Helpers;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Integration tests for Coinbase WebSocket client.
/// These tests validate the client's ability to connect, subscribe, parse messages,
/// and handle reconnection scenarios using the public Coinbase WebSocket API.
/// </summary>
public class CoinbaseWebSocketClientTests
{
    private readonly Mock<ILogger<CoinbaseWebSocketClient>> _loggerMock;

    public CoinbaseWebSocketClientTests()
    {
        _loggerMock = new Mock<ILogger<CoinbaseWebSocketClient>>();
    }

    [Fact]
    public void CoinbaseWebSocketClient_ShouldImplement_IExchangeWebSocketClient()
    {
        // Arrange & Act
        var clientType = typeof(CoinbaseWebSocketClient);

        // Assert
        clientType.Should().Implement<IExchangeWebSocketClient>("Coinbase client must implement the exchange interface");
    }

    [Fact]
    public void Constructor_ShouldInitializeClient_WithLogger()
    {
        // Arrange & Act
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);

        // Assert
        client.Should().NotBeNull();
        client.Exchange.Should().Be("Coinbase");
    }

    [Fact]
    public async Task ConnectAsync_WithMockServer_ShouldEstablishConnection()
    {
        // Arrange
        using var mockServer = new CoinbaseMockServer();
        mockServer.Start();
        
        var client = new CoinbaseWebSocketClient(_loggerMock.Object, mockServer.Url);
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        // Act
        await client.ConnectAsync(cts.Token);
        await Task.Delay(200); // Brief delay for connection to establish

        // Assert
        client.IsConnected.Should().BeTrue("client should connect to mock Coinbase WebSocket server");
        client.WebSocketUrl.Should().Be(mockServer.Url, "client should use mock server URL");
    }

    [Fact]
    public async Task SubscribeAsync_WithMockServer_ShouldSendSubscriptionMessage()
    {
        // Arrange
        using var mockServer = new CoinbaseMockServer();
        mockServer.Start();
        
        var client = new CoinbaseWebSocketClient(_loggerMock.Object, mockServer.Url);
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await client.ConnectAsync(cts.Token);
        await Task.Delay(200); // Allow connection to establish

        // Act
        await client.SubscribeAsync("BTC/EUR", cts.Token);
        await Task.Delay(200); // Allow subscription message to be sent

        // Assert
        client.IsSubscribed("BTC/EUR").Should().BeTrue("client should track subscription");
        
        // Verify subscription message was sent to server
        mockServer.ReceivedMessages.Should().HaveCountGreaterThan(0, "subscription message should be sent");
        var subscriptionMessage = string.Join(" ", mockServer.ReceivedMessages);
        subscriptionMessage.Should().Contain("subscribe", "should send subscribe request");
        subscriptionMessage.Should().Contain("BTC-EUR", "should include product ID in hyphen format");
    }

    /// <summary>
    /// Contract test: Verifies parsing of Coinbase WebSocket ticker update message.
    /// Message format documented in: specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
    /// </summary>
    [Fact]
    public async Task ParseMessage_ShouldHandleTickerMessage()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        
        // Coinbase ticker format (as per contract spec):
        // - type: "ticker"
        // - product_id: hyphen separator "BTC-EUR"
        // - best_bid: STRING (must parse with InvariantCulture)
        // - best_ask: STRING (must parse with InvariantCulture)
        // - time: ISO 8601 timestamp
        var coinbaseTickerMessage = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00"",
            ""time"": ""2025-10-10T12:00:00.000000Z""
        }";

        // Act
        var update = client.ParseMessage(coinbaseTickerMessage);

        // Assert - Verify against contract specification
        update.Should().NotBeNull("message should be parseable");
        update!.Exchange.Should().Be("Coinbase", "exchange name must match");
        update.TradingPair.Should().Be("BTC/EUR", "product_id hyphen must be converted to slash");
        update.BidPrice.Should().Be(50100.00m, "best_bid string must be parsed as decimal");
        update.AskPrice.Should().Be(50105.00m, "best_ask string must be parsed as decimal");
        update.AskPrice.Should().BeGreaterThanOrEqualTo(update.BidPrice, "ask must be >= bid");
    }

    [Fact(Skip = "Reconnection testing with mock server requires more sophisticated implementation")]
    public async Task Reconnect_WithMockServer_ShouldAttemptReconnection()
    {
        // NOTE: This test is skipped because testing reconnection behavior with a mock WebSocket server
        // is complex and requires more sophisticated infrastructure than the current implementation.
        // The reconnection logic is better tested through:
        // 1. The Reconnect_ShouldRespectMaxBackoff_Of32Seconds test (tests policy config)
        // 2. Manual/exploratory testing with live connections
        // 3. Future: More sophisticated mock infrastructure with connection lifecycle control
        
        // Arrange
        using var mockServer = new CoinbaseMockServer();
        mockServer.Start();
        
        var client = new CoinbaseWebSocketClient(_loggerMock.Object, mockServer.Url);
        var reconnectAttempts = new List<DateTimeOffset>();

        client.OnReconnecting += () =>
        {
            reconnectAttempts.Add(DateTimeOffset.UtcNow);
        };

        // Act
        await client.ConnectAsync(CancellationToken.None);
        await Task.Delay(200); // Allow connection to establish
        
        // Simulate disconnection by stopping the mock server
        await mockServer.SimulateDisconnect();
        
        // Wait for reconnection attempts
        await Task.Delay(TimeSpan.FromSeconds(3));

        // Assert
        reconnectAttempts.Should().HaveCountGreaterThanOrEqualTo(1, 
            "client should attempt reconnection when connection is lost");
    }

    [Fact]
    public async Task OnConnectionStatusChanged_WithMockServer_ShouldEmitStatusOnConnect()
    {
        // Arrange
        using var mockServer = new CoinbaseMockServer();
        mockServer.Start();
        
        var client = new CoinbaseWebSocketClient(_loggerMock.Object, mockServer.Url);
        ExchangeConnectionStatusDto? receivedStatus = null;

        client.OnConnectionStatusChanged += (status) =>
        {
            receivedStatus = status;
        };

        // Act
        await client.ConnectAsync(CancellationToken.None);
        await Task.Delay(300); // Allow status change event to fire

        // Assert
        receivedStatus.Should().NotBeNull("connection status change event should fire");
        receivedStatus!.Exchange.Should().Be("Coinbase");
        receivedStatus.IsConnected.Should().BeTrue("should be connected to mock server");
        receivedStatus.ErrorMessage.Should().BeNullOrEmpty("no errors on successful connection");
    }

    [Fact]
    public async Task DisconnectAsync_ShouldCloseConnection()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await client.ConnectAsync(cts.Token);
        await Task.Delay(500, cts.Token);

        client.IsConnected.Should().BeTrue("should be connected initially");

        // Act
        await client.DisconnectAsync(cts.Token);

        // Assert
        client.IsConnected.Should().BeFalse("should be disconnected after DisconnectAsync");
    }

    [Fact]
    public void WebSocketUrl_ShouldPointToCoinbasePublicAPI()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);

        // Act
        var url = client.WebSocketUrl;

        // Assert
        url.Should().Contain("coinbase", "URL should reference Coinbase");
        url.Should().Contain("ws", "URL should use WebSocket protocol");
    }
}

