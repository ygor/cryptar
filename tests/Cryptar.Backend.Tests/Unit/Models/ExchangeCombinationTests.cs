namespace Cryptar.Backend.Tests.Unit.Models;

using Cryptar.Backend.Models;
using FluentAssertions;
using Xunit;

public class ExchangeCombinationTests
{
    [Fact]
    public void ExchangeCombination_ShouldStoreAllValues_WhenCreated()
    {
        // Arrange & Act
        var combination = new ExchangeCombination
        {
            Id = "Bitvavo↔Kraken",
            Exchange1 = "Bitvavo",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Assert
        combination.Id.Should().Be("Bitvavo↔Kraken");
        combination.Exchange1.Should().Be("Bitvavo");
        combination.Exchange2.Should().Be("Kraken");
        combination.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void GetExchanges_ShouldReturnTuple()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Bitvavo↔Kraken",
            Exchange1 = "Bitvavo",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Act
        var (exchange1, exchange2) = combination.GetExchanges();

        // Assert
        exchange1.Should().Be("Bitvavo");
        exchange2.Should().Be("Kraken");
    }

    [Theory]
    [InlineData("Kraken", "Coinbase", "Coinbase↔Kraken")]
    [InlineData("Coinbase", "Kraken", "Coinbase↔Kraken")] // Order-independent
    [InlineData("Bitvavo", "Kraken", "Bitvavo↔Kraken")]
    [InlineData("Kraken", "Bitvavo", "Bitvavo↔Kraken")] // Order-independent
    public void CreateId_ShouldReturnAlphabeticallySortedId(string exchange1, string exchange2, string expectedId)
    {
        // Act
        var id = ExchangeCombination.CreateId(exchange1, exchange2);

        // Assert
        id.Should().Be(expectedId, "ID should be alphabetically sorted");
    }

    [Fact]
    public void IsValid_ShouldReturnTrue_WhenAllFieldsAreValid()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Bitvavo↔Kraken",
            Exchange1 = "Bitvavo",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeTrue("all fields are valid");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchange1IsEmpty()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "↔Kraken",
            Exchange1 = "",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Exchange1 cannot be empty");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchange2IsEmpty()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Bitvavo↔",
            Exchange1 = "Bitvavo",
            Exchange2 = "",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Exchange2 cannot be empty");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchange1EqualsExchange2()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Kraken↔Kraken",
            Exchange1 = "Kraken",
            Exchange2 = "Kraken", // Invalid: self-comparison
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Exchange1 cannot equal Exchange2 (no self-comparisons)");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenIdDoesNotMatchPattern()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Bitvavo-Kraken", // Invalid: should use ↔ not -
            Exchange1 = "Bitvavo",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Id must match pattern ^[A-Za-z]+↔[A-Za-z]+$");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenExchange1IsNotAlphabeticallyFirst()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Kraken↔Bitvavo",
            Exchange1 = "Kraken", // Invalid: should be Bitvavo (alphabetically first)
            Exchange2 = "Bitvavo",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Exchange1 must be alphabetically before Exchange2");
    }

    [Fact]
    public void IsValid_ShouldReturnFalse_WhenIdDoesNotMatchCreateId()
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = "Wrong↔Id",
            Exchange1 = "Bitvavo",
            Exchange2 = "Kraken",
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeFalse("Id must equal CreateId(Exchange1, Exchange2)");
    }

    [Theory]
    [InlineData("Bitvavo", "Coinbase", "Bitvavo↔Coinbase")]
    [InlineData("Bitvavo", "Kraken", "Bitvavo↔Kraken")]
    [InlineData("Coinbase", "Kraken", "Coinbase↔Kraken")]
    public void IsValid_ShouldReturnTrue_ForVariousCombinations(string exchange1, string exchange2, string id)
    {
        // Arrange
        var combination = new ExchangeCombination
        {
            Id = id,
            Exchange1 = exchange1,
            Exchange2 = exchange2,
            IsAvailable = true
        };

        // Act
        var isValid = combination.IsValid();

        // Assert
        isValid.Should().BeTrue($"{id} should be valid");
    }
}

