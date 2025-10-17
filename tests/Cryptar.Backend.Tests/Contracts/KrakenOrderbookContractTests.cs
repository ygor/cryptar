namespace Cryptar.Backend.Tests.Contracts;

using System.Text.Json;
using Cryptar.Shared.Models;
using FluentAssertions;
using Xunit;

/// <summary>
/// Contract compliance tests for Kraken orderbook WebSocket messages.
/// These tests validate that Kraken's book channel messages can be correctly parsed.
/// </summary>
public class KrakenOrderbookContractTests
{
    private const string ContractsPath = "/Users/ygeurts/Projects/Private/cryptar/contracts/kraken";
    
    [Fact]
    public void OrderbookSnapshot_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "orderbook-snapshot.json"));
        
        // Act
        var parsed = ParseKrakenOrderbookSnapshot(json);
        
        // Assert
        parsed.Should().NotBeNull();
        parsed.TradingPair.Should().Be("BTC/EUR");
        parsed.TopBid.Price.Should().Be(58200.5m);
        parsed.TopBid.Volume.Should().Be(1.5m);
        parsed.TopAsk.Price.Should().Be(58220.0m);
        parsed.TopAsk.Volume.Should().Be(0.9m);
        parsed.BidLevels.Should().HaveCount(4); // 5 total - 1 top = 4 additional
        parsed.AskLevels.Should().HaveCount(4);
        parsed.Timestamp.Should().BeCloseTo(DateTimeOffset.Parse("2025-10-11T10:15:23.456789Z"), TimeSpan.FromMilliseconds(1));
    }
    
    [Fact]
    public void OrderbookUpdate_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "orderbook-update.json"));
        
        // Act
        var parsed = ParseKrakenOrderbookUpdate(json);
        
        // Assert
        parsed.Should().NotBeNull();
        parsed.TradingPair.Should().Be("BTC/EUR");
        parsed.BidLevels.Should().Contain(l => l.Price == 58202.0m && l.Volume == 0.75m);
        parsed.BidLevels.Should().Contain(l => l.Price == 58195.0m && l.Volume == 0.0m); // Zero volume = remove
        parsed.AskLevels.Should().Contain(l => l.Price == 58218.5m && l.Volume == 1.2m);
        parsed.Timestamp.Should().BeCloseTo(DateTimeOffset.Parse("2025-10-11T10:15:24.123456Z"), TimeSpan.FromMilliseconds(1));
    }
    
    [Fact]
    public void OrderbookSubscriptionResponse_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "orderbook-subscription-response.json"));
        
        // Act
        var response = ParseKrakenSubscriptionResponse(json);
        
        // Assert
        response.Should().NotBeNull();
        response.Success.Should().BeTrue();
        response.Channel.Should().Be("book");
        response.Symbol.Should().Be("BTC/EUR");
        response.Depth.Should().Be(5);
    }
    
    [Fact]
    public void OrderbookSnapshot_WithInvalidJson_ShouldThrowException()
    {
        // Arrange
        var invalidJson = "{\"channel\": \"book\", \"type\": \"snapshot\"}"; // Missing required fields
        
        // Act & Assert
        var act = () => ParseKrakenOrderbookSnapshot(invalidJson);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void OrderbookSnapshot_WithMissingChannel_ShouldThrowException()
    {
        // Arrange
        var json = "{\"type\": \"snapshot\", \"data\": []}"; // Missing channel
        
        // Act & Assert
        var act = () => ParseKrakenOrderbookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void OrderbookSnapshot_WithWrongChannel_ShouldThrowException()
    {
        // Arrange
        var json = "{\"channel\": \"ticker\", \"type\": \"snapshot\", \"data\": []}"; // Wrong channel
        
        // Act & Assert
        var act = () => ParseKrakenOrderbookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void OrderbookSnapshot_WithZeroBidPrice_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [{""price"": 0.0, ""qty"": 1.0}],
                ""asks"": [{""price"": 100.0, ""qty"": 1.0}],
                ""timestamp"": ""2025-10-11T10:15:23.456789Z""
            }]
        }";
        
        // Act & Assert
        var act = () => ParseKrakenOrderbookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void OrderbookSnapshot_WithAskLessThanBid_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""channel"": ""book"",
            ""type"": ""snapshot"",
            ""data"": [{
                ""symbol"": ""BTC/EUR"",
                ""bids"": [{""price"": 100.0, ""qty"": 1.0}],
                ""asks"": [{""price"": 50.0, ""qty"": 1.0}],
                ""timestamp"": ""2025-10-11T10:15:23.456789Z""
            }]
        }";
        
        // Act & Assert
        var act = () => ParseKrakenOrderbookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    // ==================== Helper Methods (T007 IMPLEMENTED) ====================
    
    /// <summary>
    /// Parses Kraken orderbook snapshot message into OrderbookSnapshot.
    /// T007 IMPLEMENTED - Uses actual KrakenWebSocketClient.
    /// </summary>
    private OrderbookSnapshot ParseKrakenOrderbookSnapshot(string json)
    {
        var client = new Cryptar.Backend.Exchanges.KrakenWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.KrakenWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Kraken orderbook snapshot");
        
        return result;
    }
    
    /// <summary>
    /// Parses Kraken orderbook update message.
    /// T007 IMPLEMENTED - Uses actual KrakenWebSocketClient.
    /// </summary>
    private OrderbookSnapshot ParseKrakenOrderbookUpdate(string json)
    {
        var client = new Cryptar.Backend.Exchanges.KrakenWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.KrakenWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Kraken orderbook update");
        
        return result;
    }
    
    /// <summary>
    /// Parses Kraken subscription response.
    /// T007 IMPLEMENTED - Manual parsing (subscription responses are metadata, not parsed by client).
    /// </summary>
    private KrakenSubscriptionResponse ParseKrakenSubscriptionResponse(string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        
        if (!root.TryGetProperty("method", out var method) || method.GetString() != "subscribe")
            throw new Exception("Invalid subscription response: missing or wrong 'method'");
        
        if (!root.TryGetProperty("success", out var success) || !success.GetBoolean())
            throw new Exception("Subscription was not successful");
        
        if (!root.TryGetProperty("result", out var result))
            throw new Exception("Invalid subscription response: missing 'result'");
        
        return new KrakenSubscriptionResponse
        {
            Success = true,
            Channel = result.GetProperty("channel").GetString() ?? "",
            Symbol = result.GetProperty("symbol").GetString() ?? "",
            Depth = result.GetProperty("depth").GetInt32()
        };
    }
    
    // Helper class for subscription response
    private class KrakenSubscriptionResponse
    {
        public bool Success { get; set; }
        public string Channel { get; set; } = "";
        public string Symbol { get; set; } = "";
        public int Depth { get; set; }
    }
}

