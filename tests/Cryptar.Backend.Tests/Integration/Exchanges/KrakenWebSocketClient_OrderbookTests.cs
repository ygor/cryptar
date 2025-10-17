// Feature 003 (Phase 1.2 - T008): Kraken Orderbook WebSocket Tests
// Unit tests for Kraken orderbook subscription and parsing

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
/// Unit tests for KrakenWebSocketClient orderbook functionality.
/// Tests parsing logic and event emission.
/// </summary>
public class KrakenWebSocketClient_OrderbookTests
{
    private readonly Mock<ILogger<KrakenWebSocketClient>> _loggerMock;

    public KrakenWebSocketClient_OrderbookTests()
    {
        _loggerMock = new Mock<ILogger<KrakenWebSocketClient>>();
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidSnapshot_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var snapshotJson = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [
                    {""price"": 58199.0, ""qty"": 2.0},
                    {""price"": 58198.0, ""qty"": 1.1}
                ],
                ""asks"": [
                    {""price"": 58200.0, ""qty"": 1.5},
                    {""price"": 58201.0, ""qty"": 0.8}
                ],
                ""timestamp"": ""2025-10-11T12:00:00.123456Z""
            }]
        }";

        // Act
        var result = client.ParseOrderbookMessage(snapshotJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Kraken");
        result.TradingPair.Should().Be("BTC/EUR");
        result.TopBid.Price.Should().Be(58199.0m);
        result.TopBid.Volume.Should().Be(2.0m);
        result.TopAsk.Price.Should().Be(58200.0m);
        result.TopAsk.Volume.Should().Be(1.5m);
        result.BidLevels.Should().HaveCount(1); // Additional levels (excluding top)
        result.AskLevels.Should().HaveCount(1);
    }

    [Fact]
    public void ParseOrderbookMessage_WithValidUpdate_ShouldReturnOrderbookSnapshot()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var updateJson = @"{
            ""channel"": ""book"",
            ""type"": ""update"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [
                    {""price"": 58199.0, ""qty"": 2.1},
                    {""price"": 58194.0, ""qty"": 0.6}
                ],
                ""asks"": [
                    {""price"": 58200.0, ""qty"": 1.6}
                ],
                ""timestamp"": ""2025-10-11T12:00:01.123456Z""
            }]
        }";

        // Act
        var result = client.ParseOrderbookMessage(updateJson);

        // Assert
        result.Should().NotBeNull();
        result!.Exchange.Should().Be("Kraken");
        result.TradingPair.Should().Be("BTC/EUR");
        result.BidLevels.Should().HaveCount(2); // All changes included for updates
        result.AskLevels.Should().HaveCount(1);
        result.BidLevels.Should().Contain(l => l.Price == 58199.0m && l.Volume == 2.1m);
        result.BidLevels.Should().Contain(l => l.Price == 58194.0m && l.Volume == 0.6m);
    }

    [Fact]
    public void ParseOrderbookMessage_WithInvalidJson_ShouldReturnNull()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var invalidJson = "{\"invalid\": json}";

        // Act
        var result = client.ParseOrderbookMessage(invalidJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithWrongChannel_ShouldReturnNull()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var wrongChannelJson = @"{
            ""channel"": ""ticker"",
            ""type"": ""snapshot"",
            ""data"": []
        }";

        // Act
        var result = client.ParseOrderbookMessage(wrongChannelJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ParseOrderbookMessage_WithNegativePrices_ShouldReturnNull()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var negativePriceJson = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [{""price"": -58199.0, ""qty"": 2.0}],
                ""asks"": [{""price"": 58200.0, ""qty"": 1.5}]
            }]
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
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var crossedBookJson = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [{""price"": 58200.0, ""qty"": 2.0}],
                ""asks"": [{""price"": 58199.0, ""qty"": 1.5}]
            }]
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
        var client = new KrakenWebSocketClient(_loggerMock.Object);
        var multiLevelJson = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [
                    {""price"": 58199.0, ""qty"": 2.0},
                    {""price"": 58198.0, ""qty"": 1.1},
                    {""price"": 58197.0, ""qty"": 0.7},
                    {""price"": 58196.0, ""qty"": 1.8},
                    {""price"": 58195.0, ""qty"": 0.9}
                ],
                ""asks"": [
                    {""price"": 58200.0, ""qty"": 1.5},
                    {""price"": 58201.0, ""qty"": 0.8},
                    {""price"": 58202.0, ""qty"": 2.1},
                    {""price"": 58203.0, ""qty"": 0.5},
                    {""price"": 58204.0, ""qty"": 1.2}
                ]
            }]
        }";

        // Act
        var result = client.ParseOrderbookMessage(multiLevelJson);

        // Assert
        result.Should().NotBeNull();
        result!.TopBid.Price.Should().Be(58199.0m);
        result.TopAsk.Price.Should().Be(58200.0m);
        result.BidLevels.Should().HaveCount(4); // 5 total - 1 top = 4 additional
        result.AskLevels.Should().HaveCount(4);
        result.BidLevels.Should().Contain(l => l.Price == 58195.0m && l.Volume == 0.9m);
        result.AskLevels.Should().Contain(l => l.Price == 58204.0m && l.Volume == 1.2m);
    }

    [Fact]
    public void OnOrderbookUpdate_EventShouldExist()
    {
        // Arrange
        var client = new KrakenWebSocketClient(_loggerMock.Object);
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

