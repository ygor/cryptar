namespace Cryptar.Backend.Exchanges;

using Cryptar.Shared.DTOs;

public interface IExchangeWebSocketClient
{
    string Exchange { get; }
    bool IsConnected { get; }
    string WebSocketUrl { get; }

    event Action<PriceUpdateDto> OnPriceUpdate;
    event Action<ExchangeConnectionStatusDto> OnConnectionStatusChanged;
    event Action OnReconnecting;

    Task ConnectAsync(CancellationToken cancellationToken);
    Task DisconnectAsync(CancellationToken cancellationToken);
    Task SubscribeAsync(string tradingPair, CancellationToken cancellationToken);
    bool IsSubscribed(string tradingPair);
    PriceUpdateDto? ParseMessage(string message);
    TimeSpan GetMaxReconnectBackoff();
    Task SimulateDisconnect();
}

