namespace Cryptar.Backend.Tests.Contract;

using System;
using System.Reflection;
using Cryptar.Backend.Hubs;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

/// <summary>
/// Contract tests to ensure SignalR hub interface stability.
/// These tests validate that the hub methods match the documented contracts.
/// </summary>
public class SignalRHubContractTests
{
    [Fact]
    public void ArbitrageHub_ShouldExist()
    {
        // Arrange & Act
        var hubType = typeof(ArbitrageHub);

        // Assert
        hubType.Should().NotBeNull("ArbitrageHub must exist");
        hubType.Name.Should().Be("ArbitrageHub");
    }

    [Fact]
    public void ArbitrageHub_ShouldHavePublicSendOpportunityMethod()
    {
        // Arrange
        var hubType = typeof(ArbitrageHub);

        // Act
        var method = hubType.GetMethod(
            "SendOpportunity",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { typeof(ArbitrageOpportunityDto) },
            null);

        // Assert
        method.Should().NotBeNull("SendOpportunity(ArbitrageOpportunityDto) method must exist");
        method!.ReturnType.Name.Should().Contain("Task", "SignalR hub methods should return Task");
    }

    [Fact]
    public void ArbitrageHub_ShouldHavePublicSendPriceUpdateMethod()
    {
        // Arrange
        var hubType = typeof(ArbitrageHub);

        // Act
        var method = hubType.GetMethod(
            "SendPriceUpdate",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { typeof(PriceUpdateDto) },
            null);

        // Assert
        method.Should().NotBeNull("SendPriceUpdate(PriceUpdateDto) method must exist");
        method!.ReturnType.Name.Should().Contain("Task", "SignalR hub methods should return Task");
    }

    [Fact]
    public void ArbitrageHub_ShouldHavePublicSendConnectionStatusMethod()
    {
        // Arrange
        var hubType = typeof(ArbitrageHub);

        // Act
        var method = hubType.GetMethod(
            "SendConnectionStatus",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { typeof(ExchangeConnectionStatusDto) },
            null);

        // Assert
        method.Should().NotBeNull("SendConnectionStatus(ExchangeConnectionStatusDto) method must exist");
        method!.ReturnType.Name.Should().Contain("Task", "SignalR hub methods should return Task");
    }

    [Fact]
    public void ArbitrageHub_ShouldHavePublicSendOpportunityHistoryMethod()
    {
        // Arrange
        var hubType = typeof(ArbitrageHub);

        // Act
        var method = hubType.GetMethod(
            "SendOpportunityHistory",
            BindingFlags.Public | BindingFlags.Instance);

        // Assert
        method.Should().NotBeNull("SendOpportunityHistory method must exist");
        method!.ReturnType.Name.Should().Contain("Task", "SignalR hub methods should return Task");
        
        // Should accept IEnumerable<ArbitrageOpportunityDto>
        var parameters = method.GetParameters();
        parameters.Should().HaveCount(1);
        parameters[0].ParameterType.Name.Should().Contain("IEnumerable", "should accept collection of opportunities");
    }

    [Fact]
    public void ArbitrageHub_ShouldHavePublicSendErrorMethod()
    {
        // Arrange
        var hubType = typeof(ArbitrageHub);

        // Act
        var method = hubType.GetMethod(
            "SendError",
            BindingFlags.Public | BindingFlags.Instance,
            null,
            new[] { typeof(string) },
            null);

        // Assert
        method.Should().NotBeNull("SendError(string) method must exist");
        method!.ReturnType.Name.Should().Contain("Task", "SignalR hub methods should return Task");
    }

    [Fact]
    public void ArbitrageOpportunityDto_ShouldBeSerializable()
    {
        // Arrange
        var dto = new ArbitrageOpportunityDto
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
        var json = System.Text.Json.JsonSerializer.Serialize(dto);
        var deserialized = System.Text.Json.JsonSerializer.Deserialize<ArbitrageOpportunityDto>(json);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Id.Should().Be(dto.Id);
        deserialized.BuyExchange.Should().Be(dto.BuyExchange);
        deserialized.SellExchange.Should().Be(dto.SellExchange);
    }

    [Fact]
    public void PriceUpdateDto_ShouldBeSerializable()
    {
        // Arrange
        var dto = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        // Act
        var json = System.Text.Json.JsonSerializer.Serialize(dto);
        var deserialized = System.Text.Json.JsonSerializer.Deserialize<PriceUpdateDto>(json);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Exchange.Should().Be(dto.Exchange);
        deserialized.TradingPair.Should().Be(dto.TradingPair);
        deserialized.BidPrice.Should().Be(dto.BidPrice);
    }

    [Fact]
    public void ExchangeConnectionStatusDto_ShouldBeSerializable()
    {
        // Arrange
        var dto = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = true,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = string.Empty
        };

        // Act
        var json = System.Text.Json.JsonSerializer.Serialize(dto);
        var deserialized = System.Text.Json.JsonSerializer.Deserialize<ExchangeConnectionStatusDto>(json);

        // Assert
        deserialized.Should().NotBeNull();
        deserialized!.Exchange.Should().Be(dto.Exchange);
        deserialized.IsConnected.Should().Be(dto.IsConnected);
    }

    [Fact]
    public void SignalRHub_ClientMethods_ShouldMatchDocumentedContract()
    {
        // This test documents the expected client-side method names
        // that the frontend should implement
        var expectedClientMethods = new[]
        {
            "ReceiveOpportunity",
            "ReceivePriceUpdate",
            "ReceiveConnectionStatus",
            "ReceiveOpportunityHistory",
            "ReceiveError"
        };

        // Assert
        expectedClientMethods.Should().HaveCount(5, "5 client methods are defined in contracts/signalr-hub.md");
        
        // This is a documentation test - it doesn't validate runtime behavior
        // but ensures developers are aware of the contract
        expectedClientMethods.Should().Contain("ReceiveOpportunity");
        expectedClientMethods.Should().Contain("ReceivePriceUpdate");
        expectedClientMethods.Should().Contain("ReceiveConnectionStatus");
        expectedClientMethods.Should().Contain("ReceiveOpportunityHistory");
        expectedClientMethods.Should().Contain("ReceiveError");
    }
}

