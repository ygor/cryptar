namespace Cryptar.Backend.Tests.Unit.Models;

using Cryptar.Backend.Models;
using FluentAssertions;
using Xunit;

public class ExchangeHealthTests
{
    [Fact]
    public void ExchangeHealth_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange & Act
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0,
            LastErrorMessage = null,
            HealthScore = 100,
            SubscribedPairs = new() { "BTC/EUR", "ETH/USD" }
        };

        // Assert
        health.ExchangeName.Should().Be("Bitvavo");
        health.Status.Should().Be(ConnectionStatus.Connected);
        health.LastUpdateTimestamp.Should().NotBeNull();
        health.AverageLatencyMs.Should().Be(50.0);
        health.ReconnectionAttempts.Should().Be(0);
        health.LastErrorMessage.Should().BeNull();
        health.HealthScore.Should().Be(100);
        health.SubscribedPairs.Should().Contain("BTC/EUR");
        health.SubscribedPairs.Should().Contain("ETH/USD");
    }

    [Fact]
    public void CalculateHealthScore_ShouldReturn0_WhenDisconnected()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Disconnected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(0, "Disconnected status should result in 0 health score");
    }

    [Fact]
    public void CalculateHealthScore_ShouldReturn10_WhenError()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Error,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(10, "Error status should result in 10 health score");
    }

    [Fact]
    public void CalculateHealthScore_ShouldDeductForReconnectionAttempts()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Reconnecting,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 2 // Should deduct 20 points (2 * 10)
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(80, "Should deduct 20 points for 2 reconnection attempts");
    }

    [Theory]
    [InlineData(50.0, 100)] // Low latency: no deduction
    [InlineData(150.0, 90)] // 100-200ms: -10 points
    [InlineData(300.0, 80)] // 200-500ms: -20 points
    [InlineData(600.0, 60)] // >500ms: -40 points
    public void CalculateHealthScore_ShouldDeductForHighLatency(double latencyMs, int expectedScore)
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = latencyMs,
            ReconnectionAttempts = 0
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(expectedScore, $"Latency {latencyMs}ms should result in {expectedScore} score");
    }

    [Fact]
    public void CalculateHealthScore_ShouldDeductForStaleData_5Seconds()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow.AddSeconds(-7), // 7 seconds old
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(85, "Should deduct 15 points for data >5 seconds old");
    }

    [Fact]
    public void CalculateHealthScore_ShouldDeductForStaleData_10Seconds()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow.AddSeconds(-15), // 15 seconds old
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(70, "Should deduct 30 points for data >10 seconds old");
    }

    [Fact]
    public void CalculateHealthScore_ShouldNeverGoBelowZero()
    {
        // Arrange - Multiple issues that would deduct >100 points
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Reconnecting,
            LastUpdateTimestamp = DateTimeOffset.UtcNow.AddSeconds(-15), // -30 points
            AverageLatencyMs = 600.0, // -40 points
            ReconnectionAttempts = 5 // -30 points (max)
        };

        // Act
        var score = ExchangeHealth.CalculateHealthScore(health);

        // Assert
        score.Should().Be(0, "Health score should never go below 0");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0,
            HealthScore = 100,
            SubscribedPairs = new() { "BTC/EUR" }
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchangeNameIsEmpty()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "",
            Status = ConnectionStatus.Connected,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0,
            HealthScore = 100
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeFalse("ExchangeName cannot be empty");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenLastUpdateTimestampIsInFuture()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow.AddMinutes(10), // Future
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0,
            HealthScore = 100
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeFalse("LastUpdateTimestamp must be in the past, not future");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenAverageLatencyMsIsNegative()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = -10.0, // Invalid: negative
            ReconnectionAttempts = 0,
            HealthScore = 100
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeFalse("AverageLatencyMs must be non-negative");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenReconnectionAttemptsIsNegative()
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = -1, // Invalid: negative
            HealthScore = 100
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeFalse("ReconnectionAttempts must be non-negative");
    }

    [Theory]
    [InlineData(-1)] // Below range
    [InlineData(101)] // Above range
    public void IsValid_ShouldReturnFalse_WhenHealthScoreIsOutOfRange(int healthScore)
    {
        // Arrange
        var health = new ExchangeHealth
        {
            ExchangeName = "Bitvavo",
            Status = ConnectionStatus.Connected,
            LastUpdateTimestamp = DateTimeOffset.UtcNow,
            AverageLatencyMs = 50.0,
            ReconnectionAttempts = 0,
            HealthScore = healthScore
        };

        // Act
        var isValid = health.IsValid();

        // Assert
        isValid.Should().BeFalse("HealthScore must be in range [0, 100]");
    }
}

