namespace Cryptar.Backend.Exchanges;

using Cryptar.Shared.DTOs;
using Cryptar.Shared.Models; // Feature 003 (T015)

public interface IExchangeWebSocketClient
{
    string Exchange { get; }
    bool IsConnected { get; }
    string WebSocketUrl { get; }

    event Action<PriceUpdateDto> OnPriceUpdate;
    event Action<ExchangeConnectionStatusDto> OnConnectionStatusChanged;
    event Action OnReconnecting;
    event Action<OrderbookSnapshot>? OnOrderbookUpdate; // Feature 003 (T015)

    Task ConnectAsync(CancellationToken cancellationToken);
    Task DisconnectAsync(CancellationToken cancellationToken);
    Task SubscribeAsync(string tradingPair, CancellationToken cancellationToken);
    // Note: SubscribeToOrderbook is not in interface as each exchange has different signatures
    // Use pattern matching (is KrakenWebSocketClient, etc.) to call exchange-specific methods
    bool IsSubscribed(string tradingPair);
    PriceUpdateDto? ParseMessage(string message);
    TimeSpan GetMaxReconnectBackoff();
    Task SimulateDisconnect();
}

