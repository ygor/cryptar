// Feature 003 (Phase 1.2 - T010): Coinbase Level2 WebSocket Tests
// Unit tests for Coinbase level2 subscription and parsing

namespace Cryptar.Backend.Tests.Integration.Exchanges;

using System;
using System.Threading.Tasks;
using Cryptar.Backend.Exchanges;
using Cryptar.Shared.Models;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

/// <summary>
/// Unit tests for CoinbaseWebSocketClient level2 functionality.
/// Tests parsing logic and event emission.
/// </summary>
public class CoinbaseWebSocketClient_Level2Tests
{
    private readonly Mock<ILogger<CoinbaseWebSocketClient>> _loggerMock;

    public CoinbaseWebSocketClient_Level2Tests()
    {
        _loggerMock = new Mock<ILogger<CoinbaseWebSocketClient>>();
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidSnapshot_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var snapshotJson = @"{
            ""type"": ""snapshot"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [
                [""58199.00"", ""2.00""],
                [""58198.00"", ""1.10""]
            ],
            ""asks"": [
                [""58200.00"", ""1.50""],
                [""58201.00"", ""0.80""]
            ],
            ""time"": ""2025-10-11T12:00:00.123456Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(snapshotJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Coinbase");
        result.TradingPair.Should().Be("BTC/EUR");
        result.TopBid.Price.Should().Be(58199.00m);
        result.TopBid.Volume.Should().Be(2.00m);
        result.TopAsk.Price.Should().Be(58200.00m);
        result.TopAsk.Volume.Should().Be(1.50m);
        result.BidLevels.Should().HaveCount(1); // Additional levels (excluding top)
        result.AskLevels.Should().HaveCount(1);
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidL2Update_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var updateJson = @"{
            ""type"": ""l2update"",
            ""product_id"": ""BTC-EUR"",
            ""changes"": [
                [""buy"", ""58197.00"", ""0.85""],
                [""buy"", ""58190.00"", ""0.00""],
                [""sell"", ""58222.50"", ""1.15""]
            ],
            ""time"": ""2025-10-11T10:15:24.123Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(updateJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Coinbase");
        result.TradingPair.Should().Be("BTC/EUR");
        result.BidLevels.Should().HaveCount(2); // All changes included
        result.AskLevels.Should().HaveCount(1);
        result.BidLevels.Should().Contain(l => l.Price == 58197.00m && l.Volume == 0.85m);
        result.BidLevels.Should().Contain(l => l.Price == 58190.00m && l.Volume == 0.00m);
        result.AskLevels.Should().Contain(l => l.Price == 58222.50m && l.Volume == 1.15m);
    }

    [Fact]
    public void ParseOrderbookMessage_WithInvalidJson_ShouldReturnNull()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var invalidJson = "{\"invalid\": json}";

        // Act
        var result = client.ParseOrderbookMessage(invalidJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithWrongType_ShouldReturnNull()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var wrongTypeJson = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [],
            ""asks"": []
        }";

        // Act
        var result = client.ParseOrderbookMessage(wrongTypeJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithInvalidChangeFormat_ShouldReturnNull()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var invalidFormatJson = @"{
            ""type"": ""l2update"",
            ""product_id"": ""BTC-EUR"",
            ""changes"": [[""100.0"", ""1.0""]],
            ""time"": ""2025-10-11T10:15:24.123Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(invalidFormatJson);

        // Assert
        result.Should().BeNull("because changes must have 3 elements [side, price, size]");
    }

    [Fact]
    public void ParseOrderbookMessage_WithNegativePrices_ShouldReturnNull()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var negativePriceJson = @"{
            ""type"": ""snapshot"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [[""-58199.00"", ""2.00""]],
            ""asks"": [[""58200.00"", ""1.50""]],
            ""time"": ""2025-10-11T12:00:00.123456Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(negativePriceJson);

        // Assert
        result.Should().BeNull("because prices must be positive");
    }

    [Fact]
    public void ParseOrderbookMessage_WithAskLowerThanBid_ShouldReturnNull()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var crossedBookJson = @"{
            ""type"": ""snapshot"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [[""58200.00"", ""2.00""]],
            ""asks"": [[""58199.00"", ""1.50""]],
            ""time"": ""2025-10-11T12:00:00.123456Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(crossedBookJson);

        // Assert
        result.Should().BeNull("because ask must be >= bid");
    }

    [Fact]
    public void ParseOrderbookMessage_WithMultipleLevels_ShouldParseAllCorrectly()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var multiLevelJson = @"{
            ""type"": ""snapshot"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [
                [""58199.00"", ""2.00""],
                [""58198.00"", ""1.10""],
                [""58197.00"", ""0.70""],
                [""58196.00"", ""1.80""],
                [""58195.00"", ""0.90""]
            ],
            ""asks"": [
                [""58200.00"", ""1.50""],
                [""58201.00"", ""0.80""],
                [""58202.00"", ""2.10""],
                [""58203.00"", ""0.50""],
                [""58204.00"", ""1.20""]
            ],
            ""time"": ""2025-10-11T12:00:00.123456Z""
        }";

        // Act
        var result = client.ParseOrderbookMessage(multiLevelJson);

        // Assert
        result.Should().NotBeNull();
        result!.TopBid.Price.Should().Be(58199.00m);
        result.TopAsk.Price.Should().Be(58200.00m);
        result.BidLevels.Should().HaveCount(4); // 5 total - 1 top = 4 additional
        result.AskLevels.Should().HaveCount(4);
        result.BidLevels.Should().Contain(l => l.Price == 58195.00m && l.Volume == 0.90m);
        result.AskLevels.Should().Contain(l => l.Price == 58204.00m && l.Volume == 1.20m);
    }

    [Fact]
    public void OnOrderbookUpdate_EventShouldExist()
    {
        // Arrange
        var client = new CoinbaseWebSocketClient(_loggerMock.Object);
        var eventFired = false;
        OrderbookSnapshot? captured = null;

        // Act - Subscribe to event
        client.OnOrderbookUpdate += (snapshot) =>
        {
            eventFired = true;
            captured = snapshot;
        };

        // Assert - Event should exist and be subscribable (event subscription succeeded above)
        eventFired.Should().BeFalse("because no message has been received yet");
    }
}

