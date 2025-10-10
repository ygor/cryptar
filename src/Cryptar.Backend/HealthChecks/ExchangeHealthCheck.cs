namespace Cryptar.Backend.HealthChecks;

using Cryptar.Backend.Exchanges;
using Microsoft.Extensions.Diagnostics.HealthChecks;

public class ExchangeHealthCheck : IHealthCheck
{
    private readonly KrakenWebSocketClient _krakenClient;
    private readonly CoinbaseWebSocketClient _coinbaseClient;

    public ExchangeHealthCheck(
        KrakenWebSocketClient krakenClient,
        CoinbaseWebSocketClient coinbaseClient)
    {
        _krakenClient = krakenClient ?? throw new ArgumentNullException(nameof(krakenClient));
        _coinbaseClient = coinbaseClient ?? throw new ArgumentNullException(nameof(coinbaseClient));
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var krakenConnected = _krakenClient.IsConnected;
        var coinbaseConnected = _coinbaseClient.IsConnected;

        if (krakenConnected && coinbaseConnected)
        {
            return Task.FromResult(HealthCheckResult.Healthy(
                "Both Kraken and Coinbase exchanges are connected"));
        }

        if (!krakenConnected && !coinbaseConnected)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "Both Kraken and Coinbase exchanges are disconnected"));
        }

        // One exchange connected, one disconnected
        var message = krakenConnected
            ? "Kraken connected, Coinbase disconnected"
            : "Coinbase connected, Kraken disconnected";

        return Task.FromResult(HealthCheckResult.Degraded(message));
    }
}

