namespace Cryptar.Backend.Controllers;

using Cryptar.Backend.Configuration;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Exposes system configuration to the frontend.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ConfigController : ControllerBase
{
    private readonly ExchangeConfigurationLoader _configLoader;
    private readonly ILogger<ConfigController> _logger;

    public ConfigController(
        ExchangeConfigurationLoader configLoader,
        ILogger<ConfigController> logger)
    {
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// GET /api/config
    /// Returns available trading pairs, exchanges, and their combinations.
    /// </summary>
    [HttpGet]
    public ActionResult<SystemConfigDto> GetConfig()
    {
        _logger.LogInformation("Frontend requested system configuration");

        // Load exchange configurations
        var exchangeConfigs = _configLoader.LoadExchangeConfigurations();
        
        // Extract unique trading pairs from all enabled exchanges
        var tradingPairs = new HashSet<string>();
        var enabledExchanges = new List<string>();

        foreach (var (exchangeName, config) in exchangeConfigs)
        {
            if (config.Enabled)
            {
                enabledExchanges.Add(exchangeName);
                foreach (var pair in config.PairMappings.Keys)
                {
                    tradingPairs.Add(pair);
                }
            }
        }

        // Generate all N×N exchange combinations (alphabetically sorted)
        var exchangeCombinations = new List<string>();
        for (int i = 0; i < enabledExchanges.Count; i++)
        {
            for (int j = i + 1; j < enabledExchanges.Count; j++)
            {
                var exchange1 = enabledExchanges[i];
                var exchange2 = enabledExchanges[j];
                
                // Sort alphabetically for consistent combination IDs
                if (string.Compare(exchange1, exchange2, StringComparison.Ordinal) < 0)
                {
                    exchangeCombinations.Add($"{exchange1}↔{exchange2}");
                }
                else
                {
                    exchangeCombinations.Add($"{exchange2}↔{exchange1}");
                }
            }
        }

        var result = new SystemConfigDto
        {
            AvailableTradingPairs = tradingPairs.OrderBy(p => p).ToList(),
            EnabledExchanges = enabledExchanges.OrderBy(e => e).ToList(),
            ExchangeCombinations = exchangeCombinations.OrderBy(c => c).ToList()
        };

        _logger.LogInformation(
            "Returning config: {Pairs} pairs, {Exchanges} exchanges, {Combinations} combinations",
            result.AvailableTradingPairs.Count,
            result.EnabledExchanges.Count,
            result.ExchangeCombinations.Count);

        return Ok(result);
    }
}

