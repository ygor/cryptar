namespace Cryptar.Backend.Configuration;

using System;
using System.Collections.Generic;
using System.Linq;
using Cryptar.Backend.Models;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Feature 002 (Phase 3): Loads and validates exchange configurations from appsettings.json.
/// Binds to ExchangeConfiguration objects with validation.
/// </summary>
public class ExchangeConfigurationLoader
{
    private readonly IConfiguration _configuration;

    public ExchangeConfigurationLoader(IConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Loads all exchange configurations from the "Exchanges" section.
    /// Validates each configuration and returns a dictionary of exchange name → configuration.
    /// </summary>
    /// <returns>Dictionary of exchange name to ExchangeConfiguration</returns>
    /// <exception cref="InvalidOperationException">Thrown when configuration is invalid</exception>
    public Dictionary<string, ExchangeConfiguration> LoadExchangeConfigurations()
    {
        var exchanges = new Dictionary<string, ExchangeConfiguration>();
        var exchangesSection = _configuration.GetSection("Exchanges");

        if (!exchangesSection.Exists())
        {
            return exchanges; // No exchanges configured, return empty
        }

        foreach (var exchangeSection in exchangesSection.GetChildren())
        {
            var exchangeName = exchangeSection.Key;
            var config = new ExchangeConfiguration
            {
                Name = exchangeName
            };

            // Bind configuration
            exchangeSection.Bind(config);

            // Validate configuration
            ValidateExchangeConfiguration(config);

            exchanges[exchangeName] = config;
        }

        return exchanges;
    }

    /// <summary>
    /// Validates an exchange configuration.
    /// </summary>
    private void ValidateExchangeConfiguration(ExchangeConfiguration config)
    {
        // Validate WebSocket URL
        if (string.IsNullOrWhiteSpace(config.WebSocketUrl))
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': WebSocket URL is required");
        }

        if (!config.WebSocketUrl.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': WebSocket URL must start with wss:// (secure WebSocket)");
        }

        // Validate fee percentages
        if (config.TakerFee < 0 || config.TakerFee > 100)
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': Fee percentages must be between 0 and 100");
        }

        if (config.MakerFee < 0 || config.MakerFee > 100)
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': Fee percentages must be between 0 and 100");
        }

        if (config.MakerFee > config.TakerFee)
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': Maker fee must be less than or equal to taker fee");
        }

        // Validate pair mappings
        if (config.Enabled && (config.PairMappings == null || !config.PairMappings.Any()))
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': must have at least one trading pair configured");
        }

        // Validate orderbook depth (Feature 003 - T032)
        if (config.OrderbookEnabled && (config.OrderbookDepth < 1 || config.OrderbookDepth > 10))
        {
            throw new InvalidOperationException(
                $"Exchange '{config.Name}': OrderbookDepth must be between 1 and 10 (configured: {config.OrderbookDepth})");
        }
    }
}

