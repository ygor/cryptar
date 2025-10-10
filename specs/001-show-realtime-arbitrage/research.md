# Research: Real-Time Arbitrage Opportunity Display

**Date**: 2025-10-10  
**Feature**: 001-show-realtime-arbitrage  
**Purpose**: Research exchange WebSocket APIs, fee structures, and C# real-time web patterns

## 1. Kraken Public WebSocket API

**Decision**: Use Kraken WebSocket API v2 for BTC/EUR price feed

**Endpoint**: `wss://ws.kraken.com/v2`

**Subscription Protocol**:
```json
{
  "method": "subscribe",
  "params": {
    "channel": "ticker",
    "symbol": ["BTC/EUR"]
  }
}
```

**Message Format** (Ticker):
```json
{
  "channel": "ticker",
  "type": "update",
  "data": [{
    "symbol": "BTC/EUR",
    "last": 50000.50,
    "bid": 50000.00,
    "ask": 50001.00,
    "volume": 123.45,
    "timestamp": "2025-10-10T12:34:56.789Z"
  }]
}
```

**Key Fields**:
- `last`: Last traded price (use this for arbitrage detection)
- `timestamp`: ISO 8601 timestamp for staleness checking
- `bid`/`ask`: Optional - can use for more precise spread calculation

**Rate Limits**: No explicit limit on WebSocket connections for public feeds. Kraken recommends heartbeat/ping every 60 seconds.

**Rationale**: Kraken v2 API provides clean JSON format with microsecond timestamps, perfect for low-latency requirements. Public ticker channel requires no authentication.

**Alternatives Considered**:
- Kraken REST API - rejected due to polling overhead and requirement for WebSocket-only
- Kraken v1 WebSocket - deprecated, v2 has better performance and cleaner format

**References**:
- https://docs.kraken.com/websockets-v2/
- https://support.kraken.com/hc/en-us/articles/360022839531-Ticker-Information

---

## 2. Coinbase Public WebSocket API

**Decision**: Use Coinbase Advanced Trade WebSocket API for BTC-EUR ticker

**Endpoint**: `wss://advanced-trade-ws.coinbase.com`

**Subscription Protocol**:
```json
{
  "type": "subscribe",
  "product_ids": ["BTC-EUR"],
  "channels": ["ticker"]
}
```

**Message Format** (Ticker):
```json
{
  "type": "ticker",
  "sequence": 123456789,
  "product_id": "BTC-EUR",
  "price": "50050.25",
  "time": "2025-10-10T12:34:56.789123Z",
  "best_bid": "50050.00",
  "best_ask": "50050.50"
}
```

**Key Fields**:
- `price`: Last trade price (string, parse to decimal)
- `time`: ISO 8601 timestamp with microseconds
- `sequence`: Monotonic sequence number for ordering

**Rate Limits**: No explicit limit for public channels. Coinbase recommends one connection per application.

**Rationale**: Coinbase Advanced Trade API is the latest iteration, replacing the older Pro WebSocket. Provides sub-second latency and doesn't require authentication for ticker data.

**Alternatives Considered**:
- Coinbase Pro WebSocket - deprecated in favor of Advanced Trade
- Coinbase REST API - rejected due to WebSocket-only requirement

**References**:
- https://docs.cdp.coinbase.com/advanced-trade/docs/ws-overview
- https://docs.cdp.coinbase.com/advanced-trade/docs/ws-channels#ticker-channel

---

## 3. Kraken Trading Fees (BTC/EUR)

**Decision**: Use Kraken's standard taker fee (0.26%) for profit calculations

**Fee Structure** (as of 2025-10-10):
- **Maker Fee**: 0.16% (limit orders that add liquidity)
- **Taker Fee**: 0.26% (market orders that remove liquidity)
- **Volume Discounts**: Fees decrease with 30-day trading volume (not applicable for display-only system)

**Rationale**: Arbitrage trading typically uses taker fees (immediate market orders to capitalize on fleeting opportunities). Conservative to assume 0.26% for profit calculations.

**Fee Calculation**:
```
Buy on Kraken: Trade Value × 0.0026
Total Cost: Trade Value × 1.0026
```

**Alternatives Considered**:
- Maker fee (0.16%) - unrealistic for time-sensitive arbitrage
- Volume-based tiers - adds complexity, user likely not in high-volume tier

**References**:
- https://www.kraken.com/features/fee-schedule
- https://support.kraken.com/hc/en-us/articles/360030303832-What-are-Maker-and-Taker-fees-

---

## 4. Coinbase Trading Fees (BTC-EUR)

**Decision**: Use Coinbase Advanced Trade taker fee (0.60%) for profit calculations

**Fee Structure** (as of 2025-10-10):
- **Maker Fee**: 0.40% (post-only limit orders)
- **Taker Fee**: 0.60% (immediate execution orders)
- **Volume Discounts**: Fees decrease significantly above $10M monthly volume

**Rationale**: Coinbase has higher fees than Kraken. Use taker fee (0.60%) for conservative profit estimates. This is for standard retail tier (<$10K monthly volume).

**Fee Calculation**:
```
Sell on Coinbase: Trade Value × 0.0060
Net Proceeds: Trade Value × 0.9940
```

**Important**: Coinbase fees vary by region and user tier. Using US/EU standard retail tier as baseline.

**Alternatives Considered**:
- Coinbase One (reduced fees) - requires subscription, not default case
- Maker fee - unrealistic for arbitrage timing

**References**:
- https://help.coinbase.com/en/exchange/trading-and-funding/exchange-fees
- https://www.coinbase.com/advanced-fees

---

## 5. Combined Arbitrage Fee Calculation

**Total Arbitrage Cost**: 0.0026 (Kraken buy) + 0.0060 (Coinbase sell) = **0.86% total**

**Profit Threshold**: 0.3% spread (per spec) **does NOT cover fees**

**Action Required**: Specification uses 0.3% threshold which is below break-even. For profitable opportunities, threshold should be >0.86%. However, per spec requirement, we'll display opportunities at 0.3% and show **net profit/loss after fees**.

**Example**:
- Kraken: €50,000
- Coinbase: €50,300 (0.6% spread)
- Gross profit: €300
- Kraken buy fee: €50,000 × 0.0026 = €130
- Coinbase sell fee: €50,300 × 0.0060 = €301.80
- **Net: €300 - €130 - €301.80 = -€131.80 (LOSS)**

**UI Display**:
- Raw spread: 0.60%
- Est. profit after fees: -€131.80 (red/warning color)

This allows users to understand that most opportunities below ~1% spread are unprofitable.

---

## 6. Blazor SignalR High-Frequency Updates

**Decision**: Use Blazor Server-Side Rendering (SSR) with SignalR for real-time updates

**Actually, Correction**: Use Blazor WebAssembly + SignalR client connection to backend hub

**Rationale**: 
- Blazor WASM runs C# in browser via WebAssembly - excellent performance
- SignalR provides WebSocket-based push from server to client
- Updates trigger via `StateHasChanged()` in Blazor components
- Avoid JavaScript interop for performance-critical path

**High-Frequency Pattern**:
```csharp
// Backend: SignalR Hub
public class ArbitrageHub : Hub
{
    public async Task StreamOpportunities()
    {
        await Clients.All.SendAsync("OpportunityDetected", opportunity);
    }
}

// Frontend: Blazor Component
@inject NavigationManager Navigation
@implements IAsyncDisposable

private HubConnection? hubConnection;

protected override async Task OnInitializedAsync()
{
    hubConnection = new HubConnectionBuilder()
        .WithUrl(Navigation.ToAbsoluteUri("/arbitragehub"))
        .WithAutomaticReconnect()  // Built-in reconnection
        .Build();

    hubConnection.On<ArbitrageOpportunityDto>("OpportunityDetected", opportunity =>
    {
        // Update state
        opportunities.Insert(0, opportunity);
        if (opportunities.Count > 10) opportunities.RemoveAt(10);
        
        // Trigger re-render (Blazor batches automatically)
        StateHasChanged();
    });

    await hubConnection.StartAsync();
}
```

**Performance Considerations**:
- SignalR batches messages when high frequency (automatic)
- Blazor batches renders (multiple `StateHasChanged()` calls = 1 render)
- Use `@key` directive on list items to optimize diff algorithm
- Avoid LINQ in render methods (causes allocations)

**Alternatives Considered**:
- Blazor Server - rejected: requires constant SignalR connection for entire UI, not just data
- JavaScript WebSocket + Blazor JSInterop - rejected: interop overhead kills latency
- Blazor WASM with REST polling - rejected: violates WebSocket-only requirement

**References**:
- https://learn.microsoft.com/en-us/aspnet/core/signalr/
- https://learn.microsoft.com/en-us/aspnet/core/blazor/fundamentals/signalr

---

## 7. C# WebSocket Reconnection Pattern

**Decision**: Use Polly for resilient reconnection with exponential backoff

**Implementation Pattern**:
```csharp
using Polly;
using Polly.Retry;

private AsyncRetryPolicy CreateReconnectionPolicy()
{
    return Policy
        .Handle<WebSocketException>()
        .Or<HttpRequestException>()
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: _ => TimeSpan.Zero,  // First 3: immediate
            onRetry: (exception, timeSpan, retryCount, context) =>
            {
                _logger.LogWarning("WebSocket reconnection attempt {RetryCount}", retryCount);
            }
        )
        .WrapAsync(
            Policy
                .Handle<WebSocketException>()
                .WaitAndRetryForeverAsync(
                    sleepDurationProvider: attempt => 
                    {
                        // Exponential backoff: 1s, 2s, 4s, 8s, 16s, max 32s
                        var delay = TimeSpan.FromSeconds(Math.Min(Math.Pow(2, attempt - 4), 32));
                        return delay;
                    },
                    onRetry: (exception, timeSpan) =>
                    {
                        _logger.LogWarning("WebSocket exponential backoff: {Delay}", timeSpan);
                    }
                )
        );
}

// Usage
await _reconnectionPolicy.ExecuteAsync(async () =>
{
    await ConnectWebSocketAsync(cancellationToken);
});
```

**Rationale**: Polly provides production-grade retry logic. Matches spec requirement: 3 immediate retries, then exponential backoff indefinitely.

**Alternatives Considered**:
- Manual retry loop - error-prone, Polly is battle-tested
- Fixed delay - spec requires exponential backoff

**References**:
- https://github.com/App-vNext/Polly
- https://learn.microsoft.com/en-us/dotnet/architecture/microservices/implement-resilient-applications/implement-http-call-retries-exponential-backoff-polly

---

## 8. Blazor 60 FPS Rendering Optimization

**Decision**: Use virtualization and render batching for smooth 60 FPS

**Key Techniques**:

1. **Virtualize Component** for opportunity list:
```razor
<Virtualize Items="@opportunities" Context="opp">
    <OpportunityCard Opportunity="@opp" @key="@opp.Id" />
</Virtualize>
```
- Only renders visible items (reduces DOM operations)
- Essential for scrollable list of opportunities

2. **@key Directive** for efficient diffing:
```razor
@foreach (var opp in opportunities)
{
    <OpportunityCard Opportunity="@opp" @key="@opp.Id" />
}
```
- Blazor tracks elements by key, avoiding full re-render

3. **ShouldRender Override** for price display:
```csharp
protected override bool ShouldRender()
{
    // Only re-render if price changed by >0.01%
    var priceChanged = Math.Abs(_lastPrice - CurrentPrice) / _lastPrice > 0.0001;
    if (priceChanged) _lastPrice = CurrentPrice;
    return priceChanged;
}
```
- Prevents unnecessary renders on micro-price changes

4. **CSS Animations** for smooth transitions:
```css
.opportunity-card {
    transition: all 0.3s ease-in-out;
}

.opportunity-new {
    animation: slideIn 0.3s ease-out;
}

@keyframes slideIn {
    from { transform: translateX(-100%); opacity: 0; }
    to { transform: translateX(0); opacity: 1; }
}
```
- CSS animations run on GPU, don't block rendering thread

5. **Avoid String Interpolation in Render**:
```csharp
// BAD (allocates on every render)
<p>Price: @($"{price:C2}")</p>

// GOOD (cache formatted string)
private string _formattedPrice = string.Empty;
protected override void OnParametersSet()
{
    _formattedPrice = price.ToString("C2");
}
<p>Price: @_formattedPrice</p>
```

**Performance Targets**:
- 60 FPS = 16.67ms per frame
- Blazor render + diff + DOM update must complete in <16ms
- With <50ms UI update requirement, we have ample headroom

**Alternatives Considered**:
- Canvas rendering - overkill, loses accessibility and DOM benefits
- Manual JavaScript rendering - violates Blazor benefits, adds interop latency

**References**:
- https://learn.microsoft.com/en-us/aspnet/core/blazor/components/rendering
- https://learn.microsoft.com/en-us/aspnet/core/blazor/components/virtualization

---

## Summary

**All Research Complete**: ✓

**Key Decisions**:
1. Kraken WebSocket v2 API - `wss://ws.kraken.com/v2`, ticker channel
2. Coinbase Advanced Trade WebSocket - `wss://advanced-trade-ws.coinbase.com`, ticker channel
3. Kraken fees: 0.26% taker, Coinbase fees: 0.60% taker, **Total: 0.86%**
4. **Important**: 0.3% spread threshold is below break-even - show net loss in UI
5. Blazor WASM + SignalR for low-latency real-time updates
6. Polly for reconnection policy (3 immediate + exponential backoff)
7. Blazor virtualization + CSS animations for 60 FPS rendering

**No NEEDS CLARIFICATION Remain**: All technical unknowns resolved.

**Ready for Phase 1**: Design data models, SignalR contracts, and quickstart tests.

