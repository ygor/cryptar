namespace Cryptar.Backend.Tests.Unit.Models;

using Cryptar.Backend.Models;
using FluentAssertions;
using Xunit;

public class TradingPairTests
{
    [Fact]
    public void TradingPair_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange & Act
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EUR",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new()
            {
                ["Kraken"] = "BTC/EUR",
                ["Coinbase"] = "BTC-EUR",
                ["Bitvavo"] = "BTC-EUR"
            }
        };

        // Assert
        pair.NormalizedName.Should().Be("BTC/EUR");
        pair.BaseCurrency.Should().Be("BTC");
        pair.QuoteCurrency.Should().Be("EUR");
        pair.ExchangeMappings.Should().ContainKey("Kraken");
        pair.ExchangeMappings.Should().ContainKey("Coinbase");
        pair.ExchangeMappings.Should().ContainKey("Bitvavo");
    }

    [Fact]
    public void GetExchangeFormat_ShouldReturnMappedFormat_WhenMappingExists()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EUR",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new()
            {
                ["Kraken"] = "BTC/EUR",
                ["Coinbase"] = "BTC-EUR",
                ["Bitvavo"] = "BTC-EUR"
            }
        };

        // Act & Assert
        pair.GetExchangeFormat("Kraken").Should().Be("BTC/EUR");
        pair.GetExchangeFormat("Coinbase").Should().Be("BTC-EUR");
        pair.GetExchangeFormat("Bitvavo").Should().Be("BTC-EUR");
    }

    [Fact]
    public void GetExchangeFormat_ShouldReturnNormalizedName_WhenMappingDoesNotExist()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EUR",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new()
            {
                ["Kraken"] = "BTC/EUR"
            }
        };

        // Act
        var format = pair.GetExchangeFormat("UnknownExchange");

        // Assert
        format.Should().Be("BTC/EUR", "should fallback to NormalizedName when no mapping exists");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EUR",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new()
            {
                ["Kraken"] = "BTC/EUR"
            }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenNormalizedNameIsEmpty()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new() { ["Kraken"] = "BTC/EUR" }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("NormalizedName cannot be empty");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenNormalizedNameDoesNotMatchPattern()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC-EUR", // Invalid: should use slash
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new() { ["Kraken"] = "BTC/EUR" }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("NormalizedName must match pattern ^[A-Z]{3,4}/[A-Z]{3}$");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenBaseCurrencyLengthIsInvalid()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BT/EUR", // Matches pattern but BaseCurrency too short
            BaseCurrency = "BT",
            QuoteCurrency = "EUR",
            ExchangeMappings = new() { ["Kraken"] = "BT/EUR" }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("BaseCurrency must be 3-4 characters");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenQuoteCurrencyLengthIsInvalid()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EU",
            BaseCurrency = "BTC",
            QuoteCurrency = "EU", // Invalid: must be 3 characters
            ExchangeMappings = new() { ["Kraken"] = "BTC/EU" }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("QuoteCurrency must be exactly 3 characters");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenNormalizedNameDoesNotMatchBasePlusQuote()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "ETH/EUR",
            BaseCurrency = "BTC", // Mismatch
            QuoteCurrency = "EUR",
            ExchangeMappings = new() { ["Kraken"] = "BTC/EUR" }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("NormalizedName must equal BaseCurrency/QuoteCurrency");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchangeMappingsIsEmpty()
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = "BTC/EUR",
            BaseCurrency = "BTC",
            QuoteCurrency = "EUR",
            ExchangeMappings = new() // Empty
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeFalse("ExchangeMappings must contain at least one entry");
    }

    [Theory]
    [InlineData("BTC/EUR", "BTC", "EUR")]
    [InlineData("ETH/USD", "ETH", "USD")]
    [InlineData("USDT/EUR", "USDT", "EUR")] // 4-character base currency
    public void IsValid_ShouldReturnTrue_ForVariousPairs(string normalized, string baseCurrency, string quoteCurrency)
    {
        // Arrange
        var pair = new TradingPair
        {
            NormalizedName = normalized,
            BaseCurrency = baseCurrency,
            QuoteCurrency = quoteCurrency,
            ExchangeMappings = new() { ["Kraken"] = normalized }
        };

        // Act
        var isValid = pair.IsValid();

        // Assert
        isValid.Should().BeTrue($"{normalized} should be valid");
    }
}

