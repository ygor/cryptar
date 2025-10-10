namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class ExchangeConnectionStatusTests
{
    [Fact]
    public void ExchangeConnectionStatus_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange
        var exchange = "Kraken";
        var isConnected = true;
        var lastUpdate = DateTimeOffset.UtcNow;
        var errorMessage = string.Empty;

        // Act
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = exchange,
            IsConnected = isConnected,
            LastUpdate = lastUpdate,
            ErrorMessage = errorMessage
        };

        // Assert
        status.Exchange.Should().Be(exchange);
        status.IsConnected.Should().Be(isConnected);
        status.LastUpdate.Should().Be(lastUpdate);
        status.ErrorMessage.Should().Be(errorMessage);
    }

    [Fact]
    public void IsHealthy_ShouldReturnTrue_WhenConnectedAndRecentUpdate()
    {
        // Arrange
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = true,
            LastUpdate = DateTimeOffset.UtcNow.AddSeconds(-5),
            ErrorMessage = string.Empty
        };

        // Act
        var isHealthy = status.IsHealthy(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));

        // Assert
        isHealthy.Should().BeTrue("connection is active and last update is within threshold");
    }

    [Fact]
    public void IsHealthy_ShouldReturnFalse_WhenDisconnected()
    {
        // Arrange
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = false,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = "WebSocket connection lost"
        };

        // Act
        var isHealthy = status.IsHealthy(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));

        // Assert
        isHealthy.Should().BeFalse("connection is not active");
    }

    [Fact]
    public void IsHealthy_ShouldReturnFalse_WhenLastUpdateTooOld()
    {
        // Arrange
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = true,
            LastUpdate = DateTimeOffset.UtcNow.AddSeconds(-15),
            ErrorMessage = string.Empty
        };

        // Act
        var isHealthy = status.IsHealthy(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));

        // Assert
        isHealthy.Should().BeFalse("last update exceeds the threshold");
    }

    [Fact]
    public void HasError_ShouldReturnTrue_WhenErrorMessageIsNotEmpty()
    {
        // Arrange
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = false,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = "Connection timeout"
        };

        // Act
        var hasError = status.HasError();

        // Assert
        hasError.Should().BeTrue("error message is not empty");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void HasError_ShouldReturnFalse_WhenErrorMessageIsNullOrWhitespace(string? errorMessage)
    {
        // Arrange
        var status = new ExchangeConnectionStatusDto
        {
            Exchange = "Kraken",
            IsConnected = true,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = errorMessage
        };

        // Act
        var hasError = status.HasError();

        // Assert
        hasError.Should().BeFalse("error message is null or whitespace");
    }

    [Fact]
    public void CreateConnected_ShouldReturnConnectedStatus()
    {
        // Arrange
        var exchange = "Kraken";

        // Act
        var status = ExchangeConnectionStatusDto.CreateConnected(exchange);

        // Assert
        status.Exchange.Should().Be(exchange);
        status.IsConnected.Should().BeTrue();
        status.LastUpdate.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));
        status.ErrorMessage.Should().BeNullOrEmpty();
    }

    [Fact]
    public void CreateDisconnected_ShouldReturnDisconnectedStatus()
    {
        // Arrange
        var exchange = "Kraken";
        var errorMessage = "Connection failed";

        // Act
        var status = ExchangeConnectionStatusDto.CreateDisconnected(exchange, errorMessage);

        // Assert
        status.Exchange.Should().Be(exchange);
        status.IsConnected.Should().BeFalse();
        status.LastUpdate.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));
        status.ErrorMessage.Should().Be(errorMessage);
    }
}

