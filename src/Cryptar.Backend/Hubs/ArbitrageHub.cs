namespace Cryptar.Backend.Hubs;

using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;

public class ArbitrageHub : Hub
{
    public async Task SendOpportunity(ArbitrageOpportunityDto opportunity)
    {
        await Clients.All.SendAsync("ReceiveOpportunity", opportunity);
    }

    public async Task SendPriceUpdate(PriceUpdateDto priceUpdate)
    {
        await Clients.All.SendAsync("ReceivePriceUpdate", priceUpdate);
    }

    public async Task SendConnectionStatus(ExchangeConnectionStatusDto status)
    {
        await Clients.All.SendAsync("ReceiveConnectionStatus", status);
    }

    public async Task SendOpportunityHistory(IEnumerable<ArbitrageOpportunityDto> opportunities)
    {
        await Clients.All.SendAsync("ReceiveOpportunityHistory", opportunities);
    }

    public async Task SendError(string errorMessage)
    {
        await Clients.All.SendAsync("ReceiveError", errorMessage);
    }
}

