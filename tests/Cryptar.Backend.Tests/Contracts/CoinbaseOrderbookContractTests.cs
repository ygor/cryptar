namespace Cryptar.Backend.Tests.Contracts;

using System.Text.Json;
using Cryptar.Shared.Models;
using FluentAssertions;
using Xunit;

/// <summary>
/// Contract compliance tests for Coinbase level2 WebSocket messages.
/// These tests validate that Coinbase's level2 channel messages can be correctly parsed.
/// </summary>
public class CoinbaseOrderbookContractTests
{
    private const string ContractsPath = "/Users/ygeurts/Projects/Private/cryptar/contracts/coinbase";
    
    [Fact]
    public void Level2Snapshot_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "level2-snapshot.json"));
        
        // Act
        var parsed = ParseCoinbaseLevel2Snapshot(json);
        
        // Assert
        parsed.Should().NotBeNull();
        parsed.TradingPair.Should().Be("BTC/EUR");
        parsed.TopBid.Price.Should().Be(58195.50m);
        parsed.TopBid.Volume.Should().Be(1.25m);
        parsed.TopAsk.Price.Should().Be(58225.00m);
        parsed.TopAsk.Volume.Should().Be(0.75m);
        parsed.BidLevels.Should().HaveCount(4); // 5 total - 1 top = 4 additional
        parsed.AskLevels.Should().HaveCount(4);
        parsed.Timestamp.Should().BeCloseTo(DateTimeOffset.Parse("2025-10-11T10:15:23.456Z"), TimeSpan.FromMilliseconds(1));
    }
    
    [Fact]
    public void Level2Update_ShouldParseCorrectly()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(ContractsPath, "level2-update.json"));
        
        // Act
        var updates = ParseCoinbaseLevel2Update(json);
        
        // Assert
        updates.Should().NotBeNull();
        updates.Should().HaveCount(3); // 3 changes in the example
        updates.All(u => u.TradingPair == "BTC/EUR").Should().BeTrue();
        
        // Buy side updates
        updates.Should().Contain(u => u.Side == "buy" && u.Price == 58197.00m && u.Size == 0.85m);
        updates.Should().Contain(u => u.Side == "buy" && u.Price == 58190.00m && u.Size == 0.00m); // Remove
        
        // Sell side updates
        updates.Should().Contain(u => u.Side == "sell" && u.Price == 58222.50m && u.Size == 1.15m);
        
        updates.First().Timestamp.Should().BeCloseTo(DateTimeOffset.Parse("2025-10-11T10:15:24.123Z"), TimeSpan.FromMilliseconds(1));
    }
    
    [Fact]
    public void Level2Snapshot_WithInvalidJson_ShouldThrowException()
    {
        // Arrange
        var invalidJson = "{\"type\": \"snapshot\"}"; // Missing required fields
        
        // Act & Assert
        var act = () => ParseCoinbaseLevel2Snapshot(invalidJson);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void Level2Snapshot_WithWrongType_ShouldThrowException()
    {
        // Arrange
        var json = "{\"type\": \"ticker\", \"product_id\": \"BTC-EUR\", \"bids\": [], \"asks\": []}";
        
        // Act & Assert
        var act = () => ParseCoinbaseLevel2Snapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void Level2Snapshot_WithMissingProductId_ShouldThrowException()
    {
        // Arrange
        var json = "{\"type\": \"snapshot\", \"bids\": [], \"asks\": []}"; // Missing product_id
        
        // Act & Assert
        var act = () => ParseCoinbaseLevel2Snapshot(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void Level2Update_WithInvalidChangeFormat_ShouldThrowException()
    {
        // Arrange - changes should be ["side", "price", "size"], not ["price", "size"]
        var json = @"{
            ""type"": ""l2update"",
            ""product_id"": ""BTC-EUR"",
            ""changes"": [[""100.0"", ""1.0""]],
            ""time"": ""2025-10-11T10:15:24.123Z""
        }";
        
        // Act & Assert
        var act = () => ParseCoinbaseLevel2Update(json);
        act.Should().Throw<Exception>();
    }
    
    [Fact]
    public void Level2Snapshot_WithNegativePrice_ShouldThrowException()
    {
        // Arrange
        var json = @"{
            ""type"": ""snapshot"",
            ""product_id"": ""BTC-EUR"",
            ""bids"": [[""-100.0"", ""1.0""]],
            ""asks"": [[""100.0"", ""1.0""]],
            ""time"": ""2025-10-11T10:15:23.456Z""
        }";
        
        // Act & Assert
        var act = () => ParseCoinbaseLevel2Snapshot(json);
        act.Should().Throw<Exception>();
    }
    
    // ==================== Helper Methods (T009 IMPLEMENTED) ====================
    
    /// <summary>
    /// Parses Coinbase level2 snapshot message into OrderbookSnapshot.
    /// T009 IMPLEMENTED - Uses actual CoinbaseWebSocketClient.
    /// </summary>
    private OrderbookSnapshot ParseCoinbaseLevel2Snapshot(string json)
    {
        var client = new Cryptar.Backend.Exchanges.CoinbaseWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.CoinbaseWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Coinbase level2 snapshot");
        
        return result;
    }
    
    /// <summary>
    /// Parses Coinbase level2 update message.
    /// T009 IMPLEMENTED - Uses actual CoinbaseWebSocketClient.
    /// </summary>
    private List<CoinbaseLevel2Change> ParseCoinbaseLevel2Update(string json)
    {
        var client = new Cryptar.Backend.Exchanges.CoinbaseWebSocketClient(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<Cryptar.Backend.Exchanges.CoinbaseWebSocketClient>.Instance);
        
        var result = client.ParseOrderbookMessage(json);
        
        if (result == null)
            throw new Exception("Failed to parse Coinbase level2 update");
        
        // Convert OrderbookSnapshot to List<CoinbaseLevel2Change> for test validation
        var changes = new List<CoinbaseLevel2Change>();
        
        foreach (var bid in result.BidLevels)
        {
            changes.Add(new CoinbaseLevel2Change
            {
                TradingPair = result.TradingPair,
                Side = "buy",
                Price = bid.Price,
                Size = bid.Volume,
                Timestamp = result.Timestamp
            });
        }
        
        foreach (var ask in result.AskLevels)
        {
            changes.Add(new CoinbaseLevel2Change
            {
                TradingPair = result.TradingPair,
                Side = "sell",
                Price = ask.Price,
                Size = ask.Volume,
                Timestamp = result.Timestamp
            });
        }
        
        return changes;
    }
    
    // Helper class for level2 changes
    private class CoinbaseLevel2Change
    {
        public string TradingPair { get; set; } = "";
        public string Side { get; set; } = "";
        public decimal Price { get; set; }
        public decimal Size { get; set; }
        public DateTimeOffset Timestamp { get; set; }
    }
}

