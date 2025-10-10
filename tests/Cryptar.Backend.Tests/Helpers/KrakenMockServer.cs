namespace Cryptar.Backend.Tests.Helpers;

using System.Threading.Tasks;

/// <summary>
/// Mock server that simulates Kraken WebSocket v2 API behavior.
/// Used for contract testing without live exchange connections.
/// </summary>
public class KrakenMockServer : MockWebSocketServer
{
    public KrakenMockServer(int port = 0) : base(port)
    {
    }

    /// <summary>
    /// Sends a Kraken v2 ticker update message with realistic data.
    /// Follows contract documented in: specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
    /// </summary>
    public void SendTickerUpdate(string symbol = "BTC/EUR", decimal bid = 85432.10m, decimal ask = 85437.50m)
    {
        var message = $$"""
        {
            "channel": "ticker",
            "type": "update",
            "data": [
                {
                    "symbol": "{{symbol}}",
                    "bid": {{bid}},
                    "ask": {{ask}}
                }
            ]
        }
        """;

        QueueMessage(message);
    }

    /// <summary>
    /// Sends subscription confirmation (heartbeat)
    /// </summary>
    public void SendSubscriptionConfirmation()
    {
        var message = """
        {
            "method": "subscribe",
            "result": {
                "channel": "ticker",
                "snapshot": true,
                "symbol": "BTC/EUR"
            },
            "success": true
        }
        """;

        QueueMessage(message);
    }

    /// <summary>
    /// Sends a heartbeat message
    /// </summary>
    public void SendHeartbeat()
    {
        var message = """
        {
            "channel": "heartbeat"
        }
        """;

        QueueMessage(message);
    }

    /// <summary>
    /// Simulates disconnection by stopping the server
    /// </summary>
    public async Task SimulateDisconnect()
    {
        Stop();
        await Task.Delay(100); // Brief delay to ensure disconnection is processed
    }
}

