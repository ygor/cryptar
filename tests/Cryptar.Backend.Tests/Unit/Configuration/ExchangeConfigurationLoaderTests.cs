namespace Cryptar.Backend.Tests.Unit.Configuration;

using System;
using System.Collections.Generic;
using Cryptar.Backend.Configuration;
using Cryptar.Backend.Models;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

/// <summary>
/// Unit tests for ExchangeConfigurationLoader.
/// Tests loading exchange configurations from appsettings.json with validation.
/// Feature 002: Phase 3 - Configuration & Startup
/// </summary>
public class ExchangeConfigurationLoaderTests
{
    [Fact]
    public void LoadExchangeConfigurations_ShouldLoadAllExchanges()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR",
            ["Exchanges:Coinbase:WebSocketUrl"] = "wss://ws-feed.exchange.coinbase.com",
            ["Exchanges:Coinbase:TakerFee"] = "0.60",
            ["Exchanges:Coinbase:MakerFee"] = "0.40",
            ["Exchanges:Coinbase:PairMappings:BTC/EUR"] = "BTC-EUR",
            ["Exchanges:Bitvavo:WebSocketUrl"] = "wss://ws.bitvavo.com/v2",
            ["Exchanges:Bitvavo:TakerFee"] = "0.25",
            ["Exchanges:Bitvavo:MakerFee"] = "0.15",
            ["Exchanges:Bitvavo:PairMappings:BTC/EUR"] = "BTC-EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act
        var exchanges = loader.LoadExchangeConfigurations();

        // Assert
        exchanges.Should().HaveCount(3);
        exchanges.Should().ContainKey("Kraken");
        exchanges.Should().ContainKey("Coinbase");
        exchanges.Should().ContainKey("Bitvavo");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldParseWebSocketUrls()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act
        var exchanges = loader.LoadExchangeConfigurations();

        // Assert
        exchanges["Kraken"].WebSocketUrl.Should().Be("wss://ws.kraken.com");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldParseFeePercentages()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act
        var exchanges = loader.LoadExchangeConfigurations();

        // Assert
        exchanges["Kraken"].TakerFee.Should().Be(0.26m);
        exchanges["Kraken"].MakerFee.Should().Be(0.16m);
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldParsePairMappings()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR",
            ["Exchanges:Kraken:PairMappings:ETH/USD"] = "ETH/USD",
            ["Exchanges:Kraken:PairMappings:BTC/GBP"] = "XBT/GBP"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act
        var exchanges = loader.LoadExchangeConfigurations();

        // Assert
        exchanges["Kraken"].PairMappings.Should().HaveCount(3);
        exchanges["Kraken"].PairMappings.Should().ContainKey("BTC/EUR");
        exchanges["Kraken"].PairMappings.Should().ContainKey("ETH/USD");
        exchanges["Kraken"].PairMappings.Should().ContainKey("BTC/GBP");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldThrow_WhenWebSocketUrlIsNotWss()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "ws://insecure.com", // Not wss://
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act & Assert
        var act = () => loader.LoadExchangeConfigurations();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*WebSocket URL must start with wss://*");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldThrow_WhenTakerFeeIsNegative()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "-0.26", // Negative
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act & Assert
        var act = () => loader.LoadExchangeConfigurations();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Fee percentages must be between 0 and 100*");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldThrow_WhenTakerFeeExceeds100()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "101", // > 100
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act & Assert
        var act = () => loader.LoadExchangeConfigurations();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Fee percentages must be between 0 and 100*");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldThrow_WhenMakerFeeGreaterThanTakerFee()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.16",
            ["Exchanges:Kraken:MakerFee"] = "0.26", // Maker > Taker (invalid)
            ["Exchanges:Kraken:PairMappings:BTC/EUR"] = "XBT/EUR"
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act & Assert
        var act = () => loader.LoadExchangeConfigurations();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Maker fee must be less than or equal to taker fee*");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldThrow_WhenNoPairMappings()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>
        {
            ["Exchanges:Kraken:WebSocketUrl"] = "wss://ws.kraken.com",
            ["Exchanges:Kraken:TakerFee"] = "0.26",
            ["Exchanges:Kraken:MakerFee"] = "0.16",
            ["Exchanges:Kraken:Enabled"] = "true"
            // No pair mappings
        });

        var loader = new ExchangeConfigurationLoader(config);

        // Act & Assert
        var act = () => loader.LoadExchangeConfigurations();
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*must have at least one trading pair*");
    }

    [Fact]
    public void LoadExchangeConfigurations_ShouldReturnEmptyDictionary_WhenNoExchangesConfigured()
    {
        // Arrange
        var config = BuildConfiguration(new Dictionary<string, string>());
        var loader = new ExchangeConfigurationLoader(config);

        // Act
        var exchanges = loader.LoadExchangeConfigurations();

        // Assert
        exchanges.Should().BeEmpty();
    }

    #region Helper Methods

    private static IConfiguration BuildConfiguration(Dictionary<string, string> configValues)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(configValues!)
            .Build();
    }

    #endregion
}

