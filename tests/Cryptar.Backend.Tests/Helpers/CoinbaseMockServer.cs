namespace Cryptar.Backend.Tests.Helpers;

using System;
using System.Threading.Tasks;

/// <summary>
/// Mock server that simulates Coinbase WebSocket API behavior.
/// Used for contract testing without live exchange connections.
/// 
/// Key Differences from Kraken:
/// - Prices are JSON strings, not numbers
/// - Product ID uses hyphen separator (BTC-EUR)
/// - Different message structure
/// </summary>
public class CoinbaseMockServer : MockWebSocketServer
{
    public CoinbaseMockServer(int port = 0) : base(port)
    {
    }

    /// <summary>
    /// Sends a Coinbase ticker update message with realistic data.
    /// Follows contract documented in: specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
    /// 
    /// IMPORTANT: Coinbase sends prices as STRINGS, not numbers (unlike Kraken)
    /// </summary>
    public void SendTickerUpdate(string productId = "BTC-EUR", string bestBid = "85432.10", string bestAsk = "85437.50")
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ");
        
        var message = $$"""
        {
            "type": "ticker",
            "product_id": "{{productId}}",
            "best_bid": "{{bestBid}}",
            "best_ask": "{{bestAsk}}",
            "time": "{{timestamp}}"
        }
        """;

        QueueMessage(message);
    }

    /// <summary>
    /// Sends subscription confirmation
    /// </summary>
    public void SendSubscriptionConfirmation(string productId = "BTC-EUR")
    {
        var message = $$"""
        {
            "type": "subscriptions",
            "channels": [
                {
                    "name": "ticker",
                    "product_ids": ["{{productId}}"]
                }
            ]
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
            "type": "heartbeat",
            "last_trade_id": 12345,
            "time": "2025-10-10T18:47:00.123456Z"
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

    /// <summary>
    /// Sends an error message
    /// </summary>
    public void SendError(string errorMessage = "Invalid request")
    {
        var message = $$"""
        {
            "type": "error",
            "message": "{{errorMessage}}"
        }
        """;

        QueueMessage(message);
    }
}

