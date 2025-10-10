# SignalR Hub Contract: Arbitrage Hub

**Date**: 2025-10-10  
**Feature**: 001-show-realtime-arbitrage  
**Purpose**: Define the SignalR contract between backend and Blazor frontend

## Overview

The `ArbitrageHub` provides real-time push notifications from the backend to all connected Blazor WASM clients when arbitrage opportunities are detected or exchange connection status changes.

---

## Hub Definition

**Endpoint**: `/arbitragehub`

**C# Server Implementation**:
```csharp
using Microsoft.AspNetCore.SignalR;
using Cryptar.Shared.Models;

namespace Cryptar.Backend.Hubs;

public class ArbitrageHub : Hub
{
    private readonly OpportunityHistory _opportunityHistory;
    private readonly ILogger<ArbitrageHub> _logger;
    
    public ArbitrageHub(
        OpportunityHistory opportunityHistory,
        ILogger<ArbitrageHub> logger)
    {
        _opportunityHistory = opportunityHistory;
        _logger = logger;
    }
    
    // Called when client connects
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        
        // Send current opportunity history to new client
        var recentOpportunities = _opportunityHistory.GetRecent();
        await Clients.Caller.SendAsync("ReceiveOpportunityHistory", recentOpportunities);
        
        await base.OnConnectedAsync();
    }
    
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
```

**Registration** (Program.cs):
```csharp
builder.Services.AddSignalR();

app.MapHub<ArbitrageHub>("/arbitragehub");
```

---

## Server-to-Client Methods

These methods are called by the backend to push data to connected clients.

### 1. OpportunityDetected

**Purpose**: Notify all clients when a new arbitrage opportunity is detected.

**Signature**:
```csharp
await Clients.All.SendAsync("OpportunityDetected", opportunity);
```

**Parameters**:
- `opportunity`: `ArbitrageOpportunity` - The detected opportunity with all fields populated

**Frequency**: Variable - depends on market conditions. Could be 0-100 times per minute.

**Client Handling** (Blazor):
```csharp
hubConnection.On<ArbitrageOpportunity>("OpportunityDetected", opportunity =>
{
    // Add to display list
    opportunities.Insert(0, opportunity);
    
    // Keep only last 10
    if (opportunities.Count > 10)
    {
        opportunities.RemoveAt(10);
    }
    
    StateHasChanged();
});
```

---

### 2. OpportunityClosed

**Purpose**: Notify clients when an opportunity is no longer valid (spread dropped below threshold).

**Signature**:
```csharp
await Clients.All.SendAsync("OpportunityClosed", opportunityId);
```

**Parameters**:
- `opportunityId`: `Guid` - The ID of the opportunity that closed

**Client Handling** (Blazor):
```csharp
hubConnection.On<Guid>("OpportunityClosed", opportunityId =>
{
    var opp = opportunities.FirstOrDefault(o => o.Id == opportunityId);
    if (opp != null)
    {
        opportunities.Remove(opp);
        StateHasChanged();
    }
});
```

---

### 3. PriceUpdated

**Purpose**: Push latest prices from both exchanges (for real-time price ticker display).

**Signature**:
```csharp
await Clients.All.SendAsync("PriceUpdated", priceUpdateDto);
```

**Parameters**:
- `priceUpdateDto`: `PriceUpdateDto` - Current prices from both exchanges

**DTO Definition**:
```csharp
public record PriceUpdateDto(
    decimal? KrakenPrice,
    decimal? CoinbasePrice,
    DateTimeOffset? KrakenTimestamp,
    DateTimeOffset? CoinbaseTimestamp,
    decimal? CurrentSpread
);
```

**Frequency**: Throttled to max 10 updates/second to avoid overwhelming clients

**Client Handling** (Blazor):
```csharp
hubConnection.On<PriceUpdateDto>("PriceUpdated", priceUpdate =>
{
    currentKrakenPrice = priceUpdate.KrakenPrice;
    currentCoinbasePrice = priceUpdate.CoinbasePrice;
    currentSpread = priceUpdate.CurrentSpread;
    
    StateHasChanged();
});
```

---

### 4. ConnectionStatusChanged

**Purpose**: Notify clients when an exchange WebSocket connection status changes.

**Signature**:
```csharp
await Clients.All.SendAsync("ConnectionStatusChanged", statusDto);
```

**Parameters**:
- `statusDto`: `ConnectionStatusDto` - Updated connection status

**DTO Definition**:
```csharp
public record ConnectionStatusDto(
    string ExchangeName,
    string State,  // "Connected" | "Disconnected" | "Reconnecting"
    int ReconnectionAttemptCount,
    string? LastErrorMessage
);
```

**Client Handling** (Blazor):
```csharp
hubConnection.On<ConnectionStatusDto>("ConnectionStatusChanged", status =>
{
    if (status.ExchangeName == "Kraken")
    {
        krakenStatus = status;
    }
    else if (status.ExchangeName == "Coinbase")
    {
        coinbaseStatus = status;
    }
    
    StateHasChanged();
});
```

---

### 5. ReceiveOpportunityHistory

**Purpose**: Send initial state to newly connected clients.

**Signature**:
```csharp
await Clients.Caller.SendAsync("ReceiveOpportunityHistory", opportunities);
```

**Parameters**:
- `opportunities`: `List<ArbitrageOpportunity>` - Last 10 opportunities from history

**When Called**: Automatically in `OnConnectedAsync()` when client first connects

**Client Handling** (Blazor):
```csharp
hubConnection.On<List<ArbitrageOpportunity>>("ReceiveOpportunityHistory", history =>
{
    opportunities = history;
    StateHasChanged();
});
```

---

## Client-to-Server Methods

These methods can be called by clients (currently none required, but reserved for future use).

### Reserved for Future Use

Potential future methods:
- `SubscribeToExchange(string exchangeName)` - Subscribe to specific exchange only
- `SetSpreadThreshold(decimal threshold)` - Per-client custom threshold
- `RequestHistoricalData(int count)` - Request more than 10 historical opportunities

**Current Implementation**: Not needed - all clients receive all updates (broadcast model).

---

## Blazor Client Connection Setup

**HubConnection Initialization**:
```csharp
@using Microsoft.AspNetCore.SignalR.Client
@inject NavigationManager Navigation
@implements IAsyncDisposable

private HubConnection? _hubConnection;

protected override async Task OnInitializedAsync()
{
    _hubConnection = new HubConnectionBuilder()
        .WithUrl(Navigation.ToAbsoluteUri("/arbitragehub"))
        .WithAutomaticReconnect(new[] 
        { 
            TimeSpan.Zero,        // First retry: immediate
            TimeSpan.Zero,        // Second retry: immediate  
            TimeSpan.Zero,        // Third retry: immediate
            TimeSpan.FromSeconds(1),   // Then exponential backoff
            TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(4),
            TimeSpan.FromSeconds(8),
            TimeSpan.FromSeconds(16),
            TimeSpan.FromSeconds(32)   // Max 32 seconds
        })
        .ConfigureLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Information);
        })
        .Build();
    
    // Register event handlers (see above)
    RegisterEventHandlers();
    
    // Start connection
    await _hubConnection.StartAsync();
}

public async ValueTask DisposeAsync()
{
    if (_hubConnection is not null)
    {
        await _hubConnection.DisposeAsync();
    }
}
```

---

## Error Handling

**Connection Failures**:
```csharp
_hubConnection.Reconnecting += error =>
{
    Console.WriteLine($"SignalR reconnecting: {error?.Message}");
    isConnected = false;
    StateHasChanged();
    return Task.CompletedTask;
};

_hubConnection.Reconnected += connectionId =>
{
    Console.WriteLine($"SignalR reconnected: {connectionId}");
    isConnected = true;
    StateHasChanged();
    return Task.CompletedTask;
};

_hubConnection.Closed += error =>
{
    Console.WriteLine($"SignalR connection closed: {error?.Message}");
    isConnected = false;
    StateHasChanged();
    return Task.CompletedTask;
};
```

**Message Handling Errors**:
```csharp
hubConnection.On<ArbitrageOpportunity>("OpportunityDetected", opportunity =>
{
    try
    {
        // Handle opportunity
        opportunities.Insert(0, opportunity);
        StateHasChanged();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error handling opportunity: {ex.Message}");
    }
});
```

---

## Performance Considerations

**Message Throttling**:
- `PriceUpdated`: Throttled to 10/second server-side (avoid flooding clients)
- `OpportunityDetected`: No throttling (rare events, all should be sent)

**Batching** (future optimization):
```csharp
// Instead of sending each price update individually:
// Send batch every 100ms with latest prices
```

**Connection Limits**:
- SignalR supports thousands of concurrent connections
- For this feature: Expected <100 concurrent users initially
- No additional scaling needed at launch

---

## Testing

**Unit Tests**:
```csharp
[Fact]
public async Task OpportunityDetected_ShouldBroadcastToAllClients()
{
    // Arrange
    var mockClients = new Mock<IHubCallerClients>();
    var mockClientProxy = new Mock<IClientProxy>();
    mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);
    
    var hub = new ArbitrageHub(opportunityHistory, logger)
    {
        Clients = mockClients.Object
    };
    
    var opportunity = CreateTestOpportunity();
    
    // Act
    await hub.Clients.All.SendAsync("OpportunityDetected", opportunity);
    
    // Assert
    mockClientProxy.Verify(
        c => c.SendCoreAsync(
            "OpportunityDetected",
            It.Is<object[]>(o => o[0] == opportunity),
            default),
        Times.Once);
}
```

**Integration Tests**:
- Start test SignalR hub
- Connect test client
- Trigger opportunity detection
- Verify client receives message within 50ms

---

## Summary

**5 Server-to-Client Methods**:
1. ✅ `OpportunityDetected` - New arbitrage opportunity
2. ✅ `OpportunityClosed` - Opportunity no longer valid
3. ✅ `PriceUpdated` - Real-time price ticker (throttled 10/sec)
4. ✅ `ConnectionStatusChanged` - Exchange connection status
5. ✅ `ReceiveOpportunityHistory` - Initial state for new clients

**0 Client-to-Server Methods** (broadcast-only model, reserved for future)

**Performance**: Designed for <50ms push latency, 1000+ updates/second backend throughput

**Ready for**: Contract test generation and implementation tasks

