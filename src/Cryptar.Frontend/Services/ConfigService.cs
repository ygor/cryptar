namespace Cryptar.Frontend.Services;

using Cryptar.Shared.DTOs;
using System.Net.Http.Json;

/// <summary>
/// Service for fetching system configuration from the backend.
/// </summary>
public class ConfigService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ConfigService> _logger;
    private SystemConfigDto? _cachedConfig;

    public ConfigService(HttpClient httpClient, ILogger<ConfigService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Fetches system configuration (trading pairs, exchanges, combinations).
    /// Results are cached after the first successful fetch.
    /// </summary>
    public async Task<SystemConfigDto> GetConfigAsync()
    {
        // Return cached config if available
        if (_cachedConfig != null)
        {
            _logger.LogDebug("Returning cached system configuration");
            return _cachedConfig;
        }

        try
        {
            _logger.LogInformation("Fetching system configuration from backend...");
            
            var config = await _httpClient.GetFromJsonAsync<SystemConfigDto>("/api/config");
            
            if (config == null)
            {
                _logger.LogWarning("Backend returned null configuration, using defaults");
                return GetDefaultConfig();
            }

            _logger.LogInformation(
                "System configuration loaded: {Pairs} pairs, {Exchanges} exchanges, {Combinations} combinations",
                config.AvailableTradingPairs.Count,
                config.EnabledExchanges.Count,
                config.ExchangeCombinations.Count);

            // Cache the config
            _cachedConfig = config;
            return config;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch system configuration, using defaults");
            return GetDefaultConfig();
        }
    }

    /// <summary>
    /// Returns default configuration as fallback.
    /// </summary>
    private static SystemConfigDto GetDefaultConfig()
    {
        return new SystemConfigDto
        {
            AvailableTradingPairs = new List<string> { "BTC/EUR", "ETH/EUR" },
            EnabledExchanges = new List<string> { "Kraken", "Coinbase", "Bitvavo" },
            ExchangeCombinations = new List<string> 
            { 
                "Bitvavo↔Coinbase", 
                "Bitvavo↔Kraken", 
                "Coinbase↔Kraken" 
            }
        };
    }
}

