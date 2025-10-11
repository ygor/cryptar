namespace Cryptar.Backend.Tests.Unit.Models;

using Cryptar.Backend.Models;
using FluentAssertions;
using Xunit;

public class ExchangeConfigurationTests
{
    [Fact]
    public void ExchangeConfiguration_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange & Act
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new()
            {
                ["BTC/EUR"] = "BTC-EUR",
                ["ETH/USD"] = "ETH-USD"
            }
        };

        // Assert
        config.Name.Should().Be("Bitvavo");
        config.WebSocketUrl.Should().Be("wss://ws.bitvavo.com/v2/");
        config.Enabled.Should().BeTrue();
        config.MakerFee.Should().Be(0.15m);
        config.TakerFee.Should().Be(0.25m);
        config.PairMappings.Should().ContainKey("BTC/EUR");
        config.PairMappings.Should().ContainKey("ETH/USD");
    }

    [Fact]
    public void GetPairFormat_ShouldReturnMappedFormat_WhenMappingExists()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new()
            {
                ["BTC/EUR"] = "BTC-EUR",
                ["ETH/USD"] = "ETH-USD"
            }
        };

        // Act & Assert
        config.GetPairFormat("BTC/EUR").Should().Be("BTC-EUR");
        config.GetPairFormat("ETH/USD").Should().Be("ETH-USD");
    }

    [Fact]
    public void GetPairFormat_ShouldReturnNormalizedPair_WhenMappingDoesNotExist()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new()
            {
                ["BTC/EUR"] = "BTC-EUR"
            }
        };

        // Act
        var format = config.GetPairFormat("ETH/USD");

        // Assert
        format.Should().Be("ETH/USD", "should fallback to normalized pair when no mapping exists");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenNameIsEmpty()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeFalse("Name cannot be empty");
    }

    [Theory]
    [InlineData("http://ws.bitvavo.com/v2/")] // http instead of wss
    [InlineData("ws://ws.bitvavo.com/v2/")] // ws instead of wss
    [InlineData("https://ws.bitvavo.com/v2/")] // https instead of wss
    public void IsValid_ShouldReturnFalse_WhenWebSocketUrlDoesNotStartWithWss(string url)
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = url,
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeFalse("WebSocketUrl must start with wss://");
    }

    [Theory]
    [InlineData(-0.1, 0.25)] // Negative maker fee
    [InlineData(0.15, -0.1)] // Negative taker fee
    [InlineData(101, 0.25)] // Maker fee > 100
    [InlineData(0.15, 101)] // Taker fee > 100
    public void IsValid_ShouldReturnFalse_WhenFeesAreOutOfRange(decimal makerFee, decimal takerFee)
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = makerFee,
            TakerFee = takerFee,
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeFalse("Fees must be in range [0, 100]");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenTakerFeeLessThanMakerFee()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.30m,
            TakerFee = 0.15m, // Invalid: taker < maker
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeFalse("TakerFee must be >= MakerFee (market convention)");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenEnabledAndPairMappingsIsEmpty()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = true,
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new() // Empty
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeFalse("PairMappings must contain at least one entry when Enabled is true");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenDisabledAndPairMappingsIsEmpty()
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = "Bitvavo",
            WebSocketUrl = "wss://ws.bitvavo.com/v2/",
            Enabled = false, // Disabled
            MakerFee = 0.15m,
            TakerFee = 0.25m,
            PairMappings = new() // Empty, but OK because disabled
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeTrue("Empty PairMappings is allowed when Enabled is false");
    }

    [Theory]
    [InlineData("Kraken", "wss://ws.kraken.com/v2", 0.16, 0.26)]
    [InlineData("Coinbase", "wss://ws-feed.exchange.coinbase.com", 0.40, 0.60)]
    [InlineData("Bitvavo", "wss://ws.bitvavo.com/v2/", 0.15, 0.25)]
    public void IsValid_ShouldReturnTrue_ForVariousExchanges(string name, string url, decimal makerFee, decimal takerFee)
    {
        // Arrange
        var config = new ExchangeConfiguration
        {
            Name = name,
            WebSocketUrl = url,
            Enabled = true,
            MakerFee = makerFee,
            TakerFee = takerFee,
            PairMappings = new() { ["BTC/EUR"] = "BTC-EUR" }
        };

        // Act
        var isValid = config.IsValid();

        // Assert
        isValid.Should().BeTrue($"{name} configuration should be valid");
    }
}

