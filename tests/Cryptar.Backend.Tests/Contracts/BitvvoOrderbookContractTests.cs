namespace Cryptar.Backend.Tests.Contracts;

using System.Text.Json;
using Cryptar.Shared.Models;
using FluentAssertions;
using Xunit;

/// <summary>
/// Contract compliance tests for Bitvavo book WebSocket messages.
/// These tests validate that Bitvavo's book event messages can be correctly parsed.
/// </summary>
public class BitvvoOrderbookContractTests
{
    private const string ContractsPath = "/Users/ygeurts/Projects/Private/cryptar/contracts/bitvavo";
    
    [Fact]
    public void BookSnapshot_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "book-snapshot.json"));
        
        // Act
        var parsed = ParseBitvvoBookSnapshot(json);
        
        // Assert
        parsed.Should().NotBeNull();
        parsed.TradingPair.Should().Be("BTC/EUR");
        parsed.TopBid.Price.Should().Be(58198.5m);
        parsed.TopBid.Volume.Should().Be(1.35m);
        parsed.TopAsk.Price.Should().Be(58223.5m);
        parsed.TopAsk.Volume.Should().Be(0.85m);
        parsed.BidLevels.Should().HaveCount(5); // Bitvavo includes all levels (including top)
        parsed.AskLevels.Should().HaveCount(5);
    }
    
    [Fact]
    public void BookUpdate_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "book-update.json"));
        
        // Act
        var parsed = ParseBitvvoBookUpdate(json);
        
        // Assert
        parsed.Should().NotBeNull();
        parsed.TradingPair.Should().Be("BTC/EUR");
        parsed.BidLevels.Should().Contain(l => l.Price == 58200.0m && l.Volume == 0.75m);
        parsed.BidLevels.Should().Contain(l => l.Price == 58193.0m && l.Volume == 0.0m); // Zero volume = remove
        parsed.AskLevels.Should().Contain(l => l.Price == 58221.0m && l.Volume == 1.25m);
    }
    
    [Fact]
    public void BookSnapshot_WithInvalidJson_ShouldThrowException()
    {
        // Arrange
        var invalidJson = "{\"event\": \"book\"}"; // Missing required fields
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(invalidJson);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookSnapshot_WithWrongEvent_ShouldThrowException()
    {
        // Arrange
        var json = "{\"event\": \"ticker\", \"market\": \"BTC-EUR\", \"bids\": [], \"asks\": []}";
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookSnapshot_WithMissingMarket_ShouldThrowException()
    {
        // Arrange
        var json = "{\"event\": \"book\", \"bids\": [], \"asks\": []}"; // Missing market
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookSnapshot_WithEmptyBidsAndAsks_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [],
            ""asks"": []
        }";
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookSnapshot_WithInvalidPriceFormat_ShouldThrowException()
    {
        // Arrange - price should be string, not number
        var json = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [[100.0, ""1.0""]],
            ""asks"": [[""100.0"", ""1.0""]]
        }";
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookUpdate_WithNegativeVolume_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345679,
            ""bids"": [[""58200.0"", ""-1.0""]],
            ""asks"": []
        }";
        
        // Act & Assert
        var act = () => ParseBitvvoBookUpdate(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void BookSnapshot_WithAskLowerThanBid_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""event"": ""book"",
            ""market"": ""BTC-EUR"",
            ""nonce"": 12345678,
            ""bids"": [[""100.0"", ""1.0""]],
            ""asks"": [[""50.0"", ""1.0""]]
        }";
        
        // Act & Assert
        var act = () => ParseBitvvoBookSnapshot(json);
        act.Should().Throw<Exception>();
    }
    
    // ==================== Helper Methods (T011 IMPLEMENTED) ====================
    
    /// <summary>
    /// Parses Bitvavo book snapshot event into OrderbookSnapshot.
    /// T011 IMPLEMENTED - Uses actual BitvvoWebSocketClient.
    /// </summary>
    private OrderbookSnapshot ParseBitvvoBookSnapshot(string json)
    {
        var client = new Cryptar.Backend.Exchanges.BitvvoWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.BitvvoWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Bitvavo book snapshot");
        
        return result;
    }
    
    /// <summary>
    /// Parses Bitvavo book update event.
    /// T011 IMPLEMENTED - Uses actual BitvvoWebSocketClient.
    /// </summary>
    private OrderbookSnapshot ParseBitvvoBookUpdate(string json)
    {
        var client = new Cryptar.Backend.Exchanges.BitvvoWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.BitvvoWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Bitvavo book update");
        
        return result;
    }
}

