namespace Cryptar.Shared.DTOs;

public class ExchangeConnectionStatusDto
{
    public string Exchange { get; set; } = string.Empty;
    public bool IsConnected { get; set; }
    public DateTimeOffset LastUpdate { get; set; }
    public string? ErrorMessage { get; set; }

    public bool IsHealthy(DateTimeOffset now, TimeSpan maxAge)
    {
        if (!IsConnected) return false;
        var age = now - LastUpdate;
        return age <= maxAge;
    }

    public bool HasError()
    {
        return !string.IsNullOrWhiteSpace(ErrorMessage);
    }

    public static ExchangeConnectionStatusDto CreateConnected(string exchange)
    {
        return new ExchangeConnectionStatusDto
        {
            Exchange = exchange,
            IsConnected = true,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = string.Empty
        };
    }

    public static ExchangeConnectionStatusDto CreateDisconnected(string exchange, string errorMessage)
    {
        return new ExchangeConnectionStatusDto
        {
            Exchange = exchange,
            IsConnected = false,
            LastUpdate = DateTimeOffset.UtcNow,
            ErrorMessage = errorMessage
        };
    }
}

