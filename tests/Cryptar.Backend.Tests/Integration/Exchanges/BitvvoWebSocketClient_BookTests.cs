// Feature 003 (Phase 1.2 - T012): Bitvavo Book WebSocket Tests
// Unit tests for Bitvavo book subscription and parsing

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
/// Unit tests for BitvvoWebSocketClient book functionality.
/// Tests parsing logic and event emission.
/// </summary>
public class BitvvoWebSocketClient_BookTests
{
    private readonly Mock<ILogger<BitvvoWebSocketClient>> _loggerMock;

    public BitvvoWebSocketClient_BookTests()
    {
        _loggerMock = new Mock<ILogger<BitvvoWebSocketClient>>();
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidSnapshot_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var snapshotJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [
                [""58198.5"", ""1.35""],
                [""58193.0"", ""0.95""]
            ],
            ""asks"": [
                [""58223.5"", ""0.85""],
                [""58228.0"", ""1.55""]
            ]
        }";

        // Act
        var result = client.ParseOrderbookMessage(snapshotJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Bitvavo");
        result.TradingPair.Should().Be("BTC/EUR");
        result.TopBid.Price.Should().Be(58198.5m);
        result.TopBid.Volume.Should().Be(1.35m);
        result.TopAsk.Price.Should().Be(58223.5m);
        result.TopAsk.Volume.Should().Be(0.85m);
        result.BidLevels.Should().HaveCount(2); // Bitvavo includes all levels
        result.AskLevels.Should().HaveCount(2);
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidUpdate_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var updateJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345679,
            ""bids"": [
                [""58200.0"", ""0.75""],
                [""58193.0"", ""0""]
            ],
            ""asks"": [
                [""58221.0"", ""1.25""]
            ]
        }";

        // Act
        var result = client.ParseOrderbookMessage(updateJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Bitvavo");
        result.TradingPair.Should().Be("BTC/EUR");
        result.BidLevels.Should().HaveCount(2); // All changes included
        result.AskLevels.Should().HaveCount(1);
        result.BidLevels.Should().Contain(l => l.Price == 58200.0m && l.Volume == 0.75m);
        result.BidLevels.Should().Contain(l => l.Price == 58193.0m && l.Volume == 0.0m);
        result.AskLevels.Should().Contain(l => l.Price == 58221.0m && l.Volume == 1.25m);
    }

    [Fact]
    public void ParseOrderbookMessage_WithInvalidJson_ShouldReturnNull()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var invalidJson = "{\"invalid\": json}";

        // Act
        var result = client.ParseOrderbookMessage(invalidJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithWrongEvent_ShouldReturnNull()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var wrongEventJson = @"{
            ""event"": ""ticker"",
            ""market"": ""BTC-EUR"",
            ""bids"": [],
            ""asks"": []
        }";

        // Act
        var result = client.ParseOrderbookMessage(wrongEventJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithMissingMarket_ShouldReturnNull()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var missingMarketJson = @"{
            ""event"": ""book"",
            ""nonce"": 12345678,
            ""bids"": [],
            ""asks"": []
        }";

        // Act
        var result = client.ParseOrderbookMessage(missingMarketJson);

        // Assert
        result.Should().BeNull("because market field is required");
    }

    [Fact]
    public void ParseOrderbookMessage_WithEmptyBidsAndAsks_ShouldReturnNull()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var emptyJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [],
            ""asks"": []
        }";

        // Act
        var result = client.ParseOrderbookMessage(emptyJson);

        // Assert
        result.Should().BeNull("because bids and asks cannot both be empty");
    }

    [Fact]
    public void ParseOrderbookMessage_WithNegativePrices_ShouldReturnNull()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var negativePriceJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [[""-58198.5"", ""1.35""]],
            ""asks"": [[""58223.5"", ""0.85""]]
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
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var crossedBookJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [[""58223.5"", ""1.35""]],
            ""asks"": [[""58198.5"", ""0.85""]]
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
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
        var multiLevelJson = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [
                [""58198.5"", ""1.35""],
                [""58193.0"", ""0.95""],
                [""58188.5"", ""2.25""],
                [""58183.0"", ""0.65""],
                [""58178.5"", ""1.75""]
            ],
            ""asks"": [
                [""58223.5"", ""0.85""],
                [""58228.0"", ""1.55""],
                [""58233.5"", ""0.45""],
                [""58238.0"", ""2.15""],
                [""58243.5"", ""1.05""]
            ]
        }";

        // Act
        var result = client.ParseOrderbookMessage(multiLevelJson);

        // Assert
        result.Should().NotBeNull();
        result!.TopBid.Price.Should().Be(58198.5m);
        result.TopAsk.Price.Should().Be(58223.5m);
        result.BidLevels.Should().HaveCount(5); // Bitvavo includes all levels
        result.AskLevels.Should().HaveCount(5);
        result.BidLevels.Should().Contain(l => l.Price == 58178.5m && l.Volume == 1.75m);
        result.AskLevels.Should().Contain(l => l.Price == 58243.5m && l.Volume == 1.05m);
    }

    [Fact]
    public void OnOrderbookUpdate_EventShouldExist()
    {
        // Arrange
        var client = new BitvvoWebSocketClient(_loggerMock.Object);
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

