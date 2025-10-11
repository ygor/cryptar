# Quickstart: Multi-Exchange & Multi-Trading-Pair Support

**Feature**: 002-multi-exchange-multi-pair  
**Date**: 2025-10-11

## Overview

This guide demonstrates how to integrate and use the multi-exchange, multi-trading-pair arbitrage monitoring system. After implementing this feature, the system will support 3 exchanges (Kraken, Coinbase, Bitvavo) with 4-6 trading pairs, displaying opportunities across all combinations in a responsive multi-view dashboard.

---

## Prerequisites

- Feature 001 (Real-Time Arbitrage Opportunity Display) fully implemented and working
- .NET 8.0 SDK installed
- Node.js installed (for Tailwind CSS compilation)
- Basic understanding of WebSocket connections and SignalR

---

## Quick Start (5 minutes)

### 1. Update Configuration

Edit `appsettings.json` to add Bitvavo and trading pairs:

```json
{
  "Exchanges": {
    "Kraken": {
      "Enabled": true,
      "WebSocketUrl": "wss://ws.kraken.com/v2",
      "MakerFee": 0.16,
      "TakerFee": 0.26,
      "PairMappings": {
        "BTC/EUR": "BTC/EUR",
        "ETH/EUR": "ETH/EUR",
        "BTC/USD": "BTC/USD",
        "ETH/USD": "ETH/USD"
      }
    },
    "Coinbase": {
      "Enabled": true,
      "WebSocketUrl": "wss://ws-feed.exchange.coinbase.com",
      "MakerFee": 0.40,
      "TakerFee": 0.60,
      "PairMappings": {
        "BTC/EUR": "BTC-EUR",
        "ETH/EUR": "ETH-EUR",
        "BTC/USD": "BTC-USD",
        "ETH/USD": "ETH-USD"
      }
    },
    "Bitvavo": {
      "Enabled": true,
      "WebSocketUrl": "wss://ws.bitvavo.com/v2/",
      "MakerFee": 0.15,
      "TakerFee": 0.25,
      "PairMappings": {
        "BTC/EUR": "BTC-EUR",
        "ETH/EUR": "ETH-EUR",
        "BTC/USD": "BTC-USD",
        "ETH/USD": "ETH-USD"
      }
    }
  },
  "TradingPairs": ["BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD"]
}
```

### 2. Build and Run

```bash
# Build backend and frontend
./start.sh

# Or manually:
cd src/Cryptar.Backend && dotnet run &
cd src/Cryptar.Frontend && dotnet run
```

### 3. Open Browser

Navigate to `http://localhost:5101` (or configured port)

You should see:
- 3 exchanges in Exchange Health section (Kraken, Coinbase, Bitvavo)
- 12 opportunity streams (3 exchange combinations × 4 trading pairs)
- Multi-view dashboard with "Best Opportunities", "By Trading Pair", "By Exchange" tabs
- Filtering and sorting controls
- Responsive layout adapting to screen size

---

## Integration Scenarios

### Scenario 1: Adding a New Exchange

**Use Case**: Add a new exchange (e.g., Binance) to the system.

**Steps**:

1. **Create Exchange Adapter** (`src/Cryptar.Backend/Exchanges/BinanceWebSocketClient.cs`):
```csharp
public class BinanceWebSocketClient : IExchangeWebSocketClient
{
    public string Exchange => "Binance";
    
    public async Task ConnectAsync(string url)
    {
        // Implement Binance WebSocket connection logic
    }
    
    public async Task SubscribeAsync(string tradingPair)
    {
        // Implement Binance subscription logic
        // Convert normalized "BTC/EUR" to Binance format "btceur"
    }
    
    private PriceUpdateDto? ParseMessage(string message)
    {
        // Implement Binance message parsing logic
        // Extract: market, bid, ask, timestamp
    }
}
```

2. **Add Configuration** (appsettings.json):
```json
{
  "Exchanges": {
    "Binance": {
      "Enabled": true,
      "WebSocketUrl": "wss://stream.binance.com:9443/ws",
      "MakerFee": 0.10,
      "TakerFee": 0.10,
      "PairMappings": {
        "BTC/EUR": "btceur",
        "ETH/EUR": "etheur",
        "BTC/USD": "btcusd",
        "ETH/USD": "ethusd"
      }
    }
  }
}
```

3. **Register Service** (Program.cs):
```csharp
// Exchange adapters are registered automatically based on configuration
// No code changes needed - configuration-driven!
```

4. **Create Contract Tests** (`tests/Cryptar.Backend.Tests/Contract/BinanceWebSocketContractTests.cs`):
```csharp
[Fact]
public void Contract_BinanceTickerMessage_MustHaveRequiredFields()
{
    // Load contract example from contracts/binance/websocket/ticker/
    var json = ContractExamples.LoadBinance("websocket/ticker", "valid-ticker-btc-eur");
    
    // Parse message
    var result = _client.ParseMessage(json);
    
    // Assert contract compliance
    result.Should().NotBeNull();
    result.Exchange.Should().Be("Binance");
    result.BidPrice.Should().BeGreaterThan(0);
    result.AskPrice.Should().BeGreaterThan(result.BidPrice);
}
```

**Result**: Binance opportunities appear in UI alongside Kraken, Coinbase, Bitvavo. No hardcoded exchange logic in UI.

---

### Scenario 2: Adding a New Trading Pair

**Use Case**: Add BTC/GBP trading pair to all exchanges that support it.

**Steps**:

1. **Verify Exchange Support**:
   - Kraken: ✅ BTC/GBP supported (`BTC/GBP`)
   - Coinbase: ✅ BTC/GBP supported (`BTC-GBP`)
   - Bitvavo: ❌ BTC/GBP not supported (skip)

2. **Update Configuration** (appsettings.json):
```json
{
  "TradingPairs": ["BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD", "BTC/GBP"],
  "Exchanges": {
    "Kraken": {
      "PairMappings": {
        "BTC/GBP": "BTC/GBP"  // Add mapping
      }
    },
    "Coinbase": {
      "PairMappings": {
        "BTC/GBP": "BTC-GBP"  // Add mapping
      }
    },
    "Bitvavo": {
      "PairMappings": {
        // BTC/GBP not supported, omit
      }
    }
  }
}
```

3. **Restart Application**:
```bash
./stop.sh && ./start.sh
```

**Result**:
- BTC/GBP opportunities appear for Kraken↔Coinbase exchange combination only
- UI shows "BTC/GBP" in trading pair filter dropdown
- Exchange Health shows warning: "Bitvavo does not support BTC/GBP"

---

### Scenario 3: Filtering Opportunities

**Use Case**: Trader wants to see only BTC pairs with viable opportunities (≥0.3% spread), sorted by highest profit.

**Steps**:

1. **Open Filters Panel** (click "Filters" button or expand on mobile)

2. **Apply Filters**:
   - Trading Pairs: Select "BTC/EUR", "BTC/USD"
   - Viability: Select "Viable" only
   - Min Profit: Set to 0.3%

3. **Apply Sorting**:
   - Sort by: "Net Profit %"
   - Direction: "Descending"

**Result**:
- Opportunity list shows only BTC pairs with ≥0.3% spread
- Best opportunities appear first
- ETH pairs hidden
- Non-viable and loss opportunities hidden

**Code Example** (OpportunityFilter usage):
```csharp
var filter = new OpportunityFilter
{
    SelectedPairs = new() { "BTC/EUR", "BTC/USD" },
    SelectedStatuses = new() { ViabilityStatus.Viable },
    MinProfitThreshold = 0.3m,
    SortBy = SortField.NetProfitPercent,
    SortDirection = SortDirection.Descending
};

var filteredOpportunities = allOpportunities
    .Where(opp => filter.Matches(opp))
    .OrderByDescending(opp => opp.NetProfitPercent)
    .ToList();
```

---

### Scenario 4: Switching Between Views

**Use Case**: Trader wants to compare opportunities for a specific trading pair (BTC/EUR) across all exchange combinations.

**Steps**:

1. **Click "By Trading Pair" Tab**

2. **Select "BTC/EUR" from Dropdown**

**Result**:
- UI shows BTC/EUR opportunities grouped by exchange combination:
  - Kraken↔Coinbase: 0.25% net profit
  - Kraken↔Bitvavo: **0.45% net profit** (highlighted as best)
  - Coinbase↔Bitvavo: 0.35% net profit
- Best combination (Kraken↔Bitvavo) highlighted with border and larger card

**Code Example** (View state management):
```csharp
// User clicks "By Trading Pair" tab
ViewState.SetActiveView(DashboardView.ByTradingPair);

// User selects "BTC/EUR"
ViewState.SetSelectedTradingPair("BTC/EUR");

// Component subscribes to state changes
ViewState.OnStateChanged += (newState) =>
{
    if (newState.ActiveView == DashboardView.ByTradingPair)
    {
        var pairOpportunities = allOpportunities
            .Where(opp => opp.TradingPair == newState.SelectedTradingPair)
            .GroupBy(opp => opp.ExchangeCombinationId)
            .ToList();
        
        RenderPairView(pairOpportunities);
    }
};
```

---

### Scenario 5: Mobile Experience

**Use Case**: Trader accesses the dashboard on an iPhone to check opportunities while away from desk.

**Expected Behavior**:

**Portrait Mode** (<768px width):
1. **Exchange Health**: Collapsed by default (tap to expand)
2. **View Selector**: Horizontal tabs with scroll if needed
3. **Filters**: Collapsed dropdown (tap to expand)
4. **Best Opportunity**: Full-width card at top
5. **Opportunity List**: Single-column, vertically scrollable
6. **Touch Targets**: Min 44px tap areas for all buttons

**Landscape Mode** (tablet, 768-1199px):
1. **Exchange Health**: Sidebar on left
2. **Main Content**: Opportunity cards in 2-column grid
3. **Filters**: Header row (not collapsed)

**Responsive Breakpoints** (Tailwind CSS):
```css
/* Mobile default */
.opportunity-grid {
  @apply grid grid-cols-1 gap-4;
}

/* Tablet */
@media (min-width: 768px) {
  .opportunity-grid {
    @apply grid-cols-2 gap-6;
  }
}

/* Desktop */
@media (min-width: 1200px) {
  .opportunity-grid {
    @apply grid-cols-3 gap-8;
  }
}
```

---

### Scenario 6: Exchange Disconnection

**Use Case**: Bitvavo WebSocket connection drops due to network issue.

**Expected Behavior**:

1. **Exchange Health Section**:
   - Bitvavo status: "Disconnected" (red indicator)
   - Reconnection attempts: "Attempt 1 of 3" (then exponential backoff)
   - Last error: "Connection lost: Network unreachable"

2. **Opportunity List**:
   - Opportunities involving Bitvavo marked as "Unavailable"
   - Kraken↔Bitvavo: Grayed out, shows "Bitvavo disconnected"
   - Coinbase↔Bitvavo: Grayed out, shows "Bitvavo disconnected"
   - Kraken↔Coinbase: Still active (unaffected)

3. **Automatic Reconnection**:
   - System attempts 3 immediate reconnections
   - Then exponential backoff: 1s, 2s, 4s, 8s, 16s, 32s
   - Retries indefinitely until connection restored

4. **After Reconnection**:
   - Bitvavo status: "Connected" (green indicator)
   - Opportunities involving Bitvavo resume immediately
   - No data loss (all opportunities recalculated from fresh prices)

**Code Example** (Health monitoring):
```csharp
// ExchangeHealthService tracks connection status
public class ExchangeHealthService
{
    private readonly ConcurrentDictionary<string, ExchangeHealth> _health = new();
    
    public void UpdateStatus(string exchange, ConnectionStatus status, string? errorMessage = null)
    {
        var health = _health.GetOrAdd(exchange, new ExchangeHealth { ExchangeName = exchange });
        health.Status = status;
        health.LastErrorMessage = errorMessage;
        
        if (status == ConnectionStatus.Disconnected || status == ConnectionStatus.Error)
        {
            health.ReconnectionAttempts++;
        }
        else if (status == ConnectionStatus.Connected)
        {
            health.ReconnectionAttempts = 0;  // Reset on successful connection
        }
        
        health.HealthScore = ExchangeHealth.CalculateHealthScore(health);
        
        // Broadcast health update to frontend
        _hubContext.Clients.All.SendAsync("ExchangeHealthUpdate", _health.Values);
    }
}
```

---

### Scenario 7: High-Frequency Updates

**Use Case**: During high volatility, all 3 exchanges send 100 updates/second per trading pair (1200 updates/sec total).

**Expected Behavior**:

1. **Backend Processing**:
   - All 1200 updates/sec processed immediately (<5ms per update)
   - Opportunities calculated in real-time (<3ms per calculation)
   - No throttling at ingestion layer (Constitution I: Performance-First)

2. **Batching Layer**:
   - `OpportunityBatchingService` buffers opportunities in 100ms windows
   - Sends batched updates to SignalR (max 10 batches/second)
   - Each batch contains ~120 opportunities (1200 updates/sec ÷ 10 batches/sec)

3. **Frontend Rendering**:
   - Receives 10 batched updates/second (digestible rate)
   - UI re-renders once per batch (not per individual opportunity)
   - Smooth 60 FPS maintained (100ms batch << 16ms frame budget)

4. **Performance Metrics**:
   - Backend CPU: <30% (normal), <60% (burst)
   - Frontend CPU: <20% (smooth rendering)
   - Memory: <750MB
   - UI frame rate: 60 FPS
   - Data freshness: Max 100ms staleness (acceptable)

**Code Example** (Batching service):
```csharp
public class OpportunityBatchingService : BackgroundService
{
    private readonly ConcurrentQueue<ArbitrageOpportunityDto> _buffer = new();
    private readonly TimeSpan _batchInterval = TimeSpan.FromMilliseconds(100);
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_batchInterval);
        
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (_buffer.IsEmpty) continue;
            
            // Drain buffer (atomic operation)
            var batch = new List<ArbitrageOpportunityDto>();
            while (_buffer.TryDequeue(out var opp))
            {
                batch.Add(opp);
            }
            
            // Send batched update (10/second max)
            await _hubContext.Clients.All.SendAsync(
                "OpportunityBatchUpdate", 
                batch, 
                stoppingToken);
            
            _logger.LogDebug("Sent batch of {Count} opportunities", batch.Count);
        }
    }
    
    public void Enqueue(ArbitrageOpportunityDto opportunity)
    {
        _buffer.Enqueue(opportunity);
    }
}
```

---

## Testing Integration

### Unit Test Example (TradingPair Normalization)

```csharp
[Fact]
public void TradingPair_GetExchangeFormat_ShouldReturnCorrectFormatPerExchange()
{
    // Arrange
    var pair = new TradingPair
    {
        NormalizedName = "BTC/EUR",
        BaseCurrency = "BTC",
        QuoteCurrency = "EUR",
        ExchangeMappings = new()
        {
            ["Kraken"] = "BTC/EUR",
            ["Coinbase"] = "BTC-EUR",
            ["Bitvavo"] = "BTC-EUR"
        }
    };
    
    // Act & Assert
    pair.GetExchangeFormat("Kraken").Should().Be("BTC/EUR");
    pair.GetExchangeFormat("Coinbase").Should().Be("BTC-EUR");
    pair.GetExchangeFormat("Bitvavo").Should().Be("BTC-EUR");
}
```

### Contract Test Example (Bitvavo)

```csharp
[Theory]
[InlineData("valid-ticker-btc-eur")]
[InlineData("valid-ticker-eth-usd")]
[InlineData("valid-ticker-minimal")]
public void Contract_BitvavaValidMessages_MustParseSuccessfully(string contractFile)
{
    // Arrange
    var json = ContractExamples.LoadBitvavo("websocket/ticker", contractFile);
    var client = new BitvvoWebSocketClient(_loggerMock.Object);
    
    // Act
    var result = client.ParseMessage(json);
    
    // Assert
    result.Should().NotBeNull();
    result.Exchange.Should().Be("Bitvavo");
    result.TradingPair.Should().MatchRegex(@"^[A-Z]{3,4}/[A-Z]{3}$");
    result.BidPrice.Should().BeGreaterThan(0);
    result.AskPrice.Should().BeGreaterThan(result.BidPrice);
    result.Timestamp.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));
}

[Theory]
[InlineData("invalid-missing-timestamp")]
[InlineData("invalid-bid-zero")]
[InlineData("invalid-ask-less-than-bid")]
public void Contract_BitvavaInvalidMessages_MustBeRejected(string contractFile)
{
    // Arrange
    var json = ContractExamples.LoadBitvavo("websocket/ticker", contractFile);
    var client = new BitvvoWebSocketClient(_loggerMock.Object);
    
    // Act
    var result = client.ParseMessage(json);
    
    // Assert
    result.Should().BeNull("invalid messages must be rejected");
}
```

### Integration Test Example (Multi-Exchange Concurrency)

```csharp
[Fact]
public async Task MultiExchange_12ConcurrentFeeds_ShouldMaintainPerformance()
{
    // Arrange
    var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
    var pairs = new[] { "BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD" };
    var clients = new List<IExchangeWebSocketClient>();
    
    foreach (var exchange in exchanges)
    {
        foreach (var pair in pairs)
        {
            var client = CreateMockClient(exchange, pair);
            clients.Add(client);
        }
    }
    // 12 clients total (3 exchanges × 4 pairs)
    
    // Act - Simulate 100 updates/sec per client for 5 seconds
    var stopwatch = Stopwatch.StartNew();
    await SimulateHighFrequencyUpdates(clients, updateRate: 100, duration: TimeSpan.FromSeconds(5));
    stopwatch.Stop();
    
    // Assert
    stopwatch.ElapsedMilliseconds.Should().BeLessThan(5500, "overhead should be <10%");
    _opportunityDetectionService.OpportunitiesDetected.Should().BeGreaterThan(5000, "should detect many opportunities");
    _memoryUsage.Should().BeLessThan(750 * 1024 * 1024, "memory should stay under 750MB");
}
```

---

## Troubleshooting

### Issue: Bitvavo Not Connecting

**Symptoms**: Exchange Health shows "Bitvavo: Disconnected", no price updates

**Diagnosis**:
```bash
# Check Bitvavo configuration
cat appsettings.json | grep -A10 "Bitvavo"

# Check logs for connection attempts
tail -f logs/cryptar-backend.log | grep "Bitvavo"
```

**Common Causes**:
1. ❌ Incorrect WebSocket URL → Should be `wss://ws.bitvavo.com/v2/`
2. ❌ Firewall blocking WebSocket connections → Check corporate firewall
3. ❌ Rate limit exceeded → Wait 1 minute, reduce update frequency

**Fix**:
```json
{
  "Exchanges": {
    "Bitvavo": {
      "Enabled": true,
      "WebSocketUrl": "wss://ws.bitvavo.com/v2/",  // Ensure correct URL
      "MakerFee": 0.15,
      "TakerFee": 0.25
    }
  }
}
```

---

### Issue: No Opportunities Detected

**Symptoms**: Exchange Health shows all exchanges connected, but opportunity list is empty

**Diagnosis**:
```bash
# Check if opportunities are being detected but filtered out
tail -f logs/cryptar-backend.log | grep "OpportunityDetected"

# Check filter state
# Open browser DevTools → Console → Check ViewStateService filter settings
```

**Common Causes**:
1. ❌ Filters too restrictive → Clear filters and retry
2. ❌ Spread threshold too high → Reduce minimum profit threshold
3. ❌ All opportunities are non-viable (spread <0.3%) → Markets may be efficient

**Fix**:
```typescript
// In browser console
ViewState.ClearFilters();  // Reset filters
ViewState.SetMinProfitThreshold(0);  // Show all opportunities
```

---

### Issue: UI Performance Degradation

**Symptoms**: Browser feels laggy, frame rate drops below 60 FPS

**Diagnosis**:
```javascript
// In browser DevTools → Performance
// Start recording → Wait 10 seconds → Stop
// Check frame rate (should be 60 FPS)

// Check SignalR message rate
console.log("SignalR messages/sec:", signalRMessagesReceived / elapsedSeconds);
// Should be ≤10 messages/sec
```

**Common Causes**:
1. ❌ Batching not working → Check `OpportunityBatchingService` logs
2. ❌ Too many opportunities rendered → Enable pagination/virtual scrolling
3. ❌ Browser DevTools open → Close DevTools (adds overhead)

**Fix**:
```csharp
// Verify batching service is running
services.AddHostedService<OpportunityBatchingService>();

// Increase batch interval if needed (reduce UI update frequency)
private readonly TimeSpan _batchInterval = TimeSpan.FromMilliseconds(200);  // Was 100ms
```

---

## Next Steps

1. **Implement `/tasks` command** to generate detailed task breakdown
2. **Review tasks.md** for TDD compliance
3. **Begin Phase 1** (Backend Foundation) - Bitvavo adapter, extended DTOs
4. **Parallel work**: Frontend multi-view dashboard while backend progresses
5. **Integration testing**: Verify all 12 feeds working correctly
6. **Performance tuning**: Benchmark and optimize based on real metrics

---

**Quickstart Status**: ✅ COMPLETE  
**Ready for Implementation**: ✅ YES

