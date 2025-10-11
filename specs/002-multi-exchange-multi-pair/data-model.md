# Data Model: Multi-Exchange & Multi-Trading-Pair Support

**Feature**: 002-multi-exchange-multi-pair  
**Date**: 2025-10-11  
**Status**: Complete

## Overview

This document defines the data entities, their relationships, and validation rules for the multi-exchange, multi-trading-pair arbitrage monitoring system.

---

## Entity Diagram

```
TradingPair ────┬───── PriceUpdateDto (N:1 - many updates per pair)
                │
                └───── ArbitrageOpportunityDto (N:1 - many opportunities per pair)
                
ExchangeCombination ──── ArbitrageOpportunityDto (N:1 - many opportunities per combo)

ExchangeConfiguration ──┬── TradingPair (N:N - many pairs per exchange)
                        │
                        └── ExchangeHealth (1:1 - one health per exchange)

ViewState ──── OpportunityFilter (1:1 - one filter set per view state)

PriceFeed ───── PriceUpdateDto (N:N - many updates, multi-dimensional map)
```

---

## Core Entities

### TradingPair

**Purpose**: Represents a currency pair with cross-exchange name normalization.

**Properties**:
```csharp
public class TradingPair
{
    /// <summary>
    /// Normalized internal format (e.g., "BTC/EUR", "ETH/USD")
    /// Always uses slash separator and BTC (not XBT)
    /// </summary>
    public string NormalizedName { get; init; } = string.Empty;
    
    /// <summary>
    /// Base currency (e.g., "BTC", "ETH")
    /// </summary>
    public string BaseCurrency { get; init; } = string.Empty;
    
    /// <summary>
    /// Quote currency (e.g., "EUR", "USD", "GBP")
    /// </summary>
    public string QuoteCurrency { get; init; } = string.Empty;
    
    /// <summary>
    /// Exchange-specific name mappings
    /// Key: Exchange name (e.g., "Kraken", "Coinbase", "Bitvavo")
    /// Value: Exchange-specific format (e.g., "BTC/EUR", "BTC-EUR", "XBTEUR")
    /// </summary>
    public Dictionary<string, string> ExchangeMappings { get; init; } = new();
    
    /// <summary>
    /// Returns the exchange-specific format for subscribing to WebSocket feeds
    /// </summary>
    public string GetExchangeFormat(string exchangeName)
    {
        return ExchangeMappings.TryGetValue(exchangeName, out var format) 
            ? format 
            : NormalizedName;
    }
}
```

**Validation Rules**:
- `NormalizedName` must match pattern `^[A-Z]{3,4}/[A-Z]{3}$` (e.g., BTC/EUR, USDT/USD)
- `BaseCurrency` must be 3-4 uppercase letters
- `QuoteCurrency` must be 3 uppercase letters
- `ExchangeMappings` must contain at least one entry
- `BaseCurrency` + "/" + `QuoteCurrency` must equal `NormalizedName`

**Example**:
```csharp
new TradingPair
{
    NormalizedName = "BTC/EUR",
    BaseCurrency = "BTC",
    QuoteCurrency = "EUR",
    ExchangeMappings = new()
    {
        ["Kraken"] = "BTC/EUR",      // Kraken v2 format
        ["Coinbase"] = "BTC-EUR",     // Coinbase format
        ["Bitvavo"] = "BTC-EUR"       // Bitvavo format
    }
};
```

---

### ExchangeCombination

**Purpose**: Represents a pair of exchanges for arbitrage comparison (e.g., Kraken↔Bitvavo).

**Properties**:
```csharp
public class ExchangeCombination
{
    /// <summary>
    /// Unique identifier (e.g., "Kraken↔Bitvavo", "Coinbase↔Kraken")
    /// Format: "{Exchange1}↔{Exchange2}" (alphabetically sorted for consistency)
    /// </summary>
    public string Id { get; init; } = string.Empty;
    
    /// <summary>
    /// First exchange name (alphabetically)
    /// </summary>
    public string Exchange1 { get; init; } = string.Empty;
    
    /// <summary>
    /// Second exchange name (alphabetically)
    /// </summary>
    public string Exchange2 { get; init; } = string.Empty;
    
    /// <summary>
    /// Whether both exchanges are currently connected
    /// False if either exchange is disconnected
    /// </summary>
    public bool IsAvailable { get; set; }
    
    /// <summary>
    /// Returns the exchanges as a tuple for iteration
    /// </summary>
    public (string, string) GetExchanges() => (Exchange1, Exchange2);
    
    /// <summary>
    /// Creates an ExchangeCombination ID from two exchange names (order-independent)
    /// </summary>
    public static string CreateId(string exchange1, string exchange2)
    {
        var sorted = new[] { exchange1, exchange2 }.OrderBy(e => e).ToArray();
        return $"{sorted[0]}↔{sorted[1]}";
    }
}
```

**Validation Rules**:
- `Exchange1` and `Exchange2` must be different (no self-comparisons)
- `Id` must match pattern `^[A-Za-z]+↔[A-Za-z]+$`
- `Exchange1` must be alphabetically before `Exchange2` (normalized ordering)
- Both exchanges must exist in `ExchangeConfiguration`

**Example**:
```csharp
new ExchangeCombination
{
    Id = "Bitvavo↔Kraken",  // Alphabetically sorted (B before K)
    Exchange1 = "Bitvavo",
    Exchange2 = "Kraken",
    IsAvailable = true  // Both exchanges connected
};
```

**Usage**:
```csharp
// Generate all combinations from 3 exchanges
var exchanges = new[] { "Kraken", "Coinbase", "Bitvavo" };
var combinations = exchanges
    .SelectMany((e1, i) => exchanges.Skip(i + 1).Select(e2 => 
        new ExchangeCombination
        {
            Id = ExchangeCombination.CreateId(e1, e2),
            Exchange1 = e1,
            Exchange2 = e2,
            IsAvailable = true
        }))
    .ToList();
// Result: 3 combinations (Bitvavo↔Coinbase, Bitvavo↔Kraken, Coinbase↔Kraken)
```

---

### ExchangeConfiguration

**Purpose**: Config-driven exchange settings loaded from appsettings.json.

**Properties**:
```csharp
public class ExchangeConfiguration
{
    /// <summary>
    /// Exchange name (e.g., "Kraken", "Coinbase", "Bitvavo")
    /// </summary>
    public string Name { get; init; } = string.Empty;
    
    /// <summary>
    /// WebSocket endpoint URL (must be wss:// for security)
    /// </summary>
    public string WebSocketUrl { get; init; } = string.Empty;
    
    /// <summary>
    /// Whether this exchange is enabled in the system
    /// </summary>
    public bool Enabled { get; init; } = true;
    
    /// <summary>
    /// Maker fee percentage (order adds liquidity)
    /// </summary>
    public decimal MakerFee { get; init; }
    
    /// <summary>
    /// Taker fee percentage (order removes liquidity)
    /// Used for arbitrage profit calculations
    /// </summary>
    public decimal TakerFee { get; init; }
    
    /// <summary>
    /// Trading pair name mappings
    /// Key: Normalized format (e.g., "BTC/EUR")
    /// Value: Exchange-specific format (e.g., "BTC-EUR")
    /// </summary>
    public Dictionary<string, string> PairMappings { get; init; } = new();
    
    /// <summary>
    /// Gets the exchange-specific format for a normalized trading pair
    /// </summary>
    public string GetPairFormat(string normalizedPair)
    {
        return PairMappings.TryGetValue(normalizedPair, out var format)
            ? format
            : normalizedPair;
    }
}
```

**Validation Rules**:
- `Name` must be non-empty and unique across all configurations
- `WebSocketUrl` must start with "wss://" (secure WebSocket)
- `MakerFee` and `TakerFee` must be in range [0, 100] (percentage)
- `TakerFee` >= `MakerFee` (market convention)
- `PairMappings` must contain at least one entry if `Enabled` is true

**Example** (from appsettings.json):
```json
{
  "Exchanges": {
    "Bitvavo": {
      "Name": "Bitvavo",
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
  }
}
```

---

### ExchangeHealth

**Purpose**: Real-time health metrics for exchange WebSocket connections.

**Properties**:
```csharp
public class ExchangeHealth
{
    /// <summary>
    /// Exchange name
    /// </summary>
    public string ExchangeName { get; init; } = string.Empty;
    
    /// <summary>
    /// Current connection status
    /// </summary>
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Disconnected;
    
    /// <summary>
    /// Timestamp of last successful price update received
    /// </summary>
    public DateTimeOffset? LastUpdateTimestamp { get; set; }
    
    /// <summary>
    /// Average latency in milliseconds (sliding window of last 100 updates)
    /// </summary>
    public double AverageLatencyMs { get; set; }
    
    /// <summary>
    /// Number of reconnection attempts since last successful connection
    /// </summary>
    public int ReconnectionAttempts { get; set; }
    
    /// <summary>
    /// Last error message (if any)
    /// Sanitized to remove sensitive details
    /// </summary>
    public string? LastErrorMessage { get; set; }
    
    /// <summary>
    /// Health score (0-100)
    /// 100 = perfect (connected, low latency, no errors)
    /// 0 = critical (disconnected, high reconnection attempts)
    /// </summary>
    public int HealthScore { get; set; } = 100;
    
    /// <summary>
    /// List of trading pairs this exchange is subscribed to
    /// </summary>
    public List<string> SubscribedPairs { get; set; } = new();
}

public enum ConnectionStatus
{
    Connected,
    Disconnected,
    Reconnecting,
    Error
}
```

**Validation Rules**:
- `ExchangeName` must match a configured exchange
- `LastUpdateTimestamp` must be in the past (not future)
- `AverageLatencyMs` must be non-negative
- `ReconnectionAttempts` must be non-negative
- `HealthScore` must be in range [0, 100]

**Health Score Calculation**:
```csharp
public static int CalculateHealthScore(ExchangeHealth health)
{
    if (health.Status == ConnectionStatus.Disconnected) return 0;
    if (health.Status == ConnectionStatus.Error) return 10;
    
    int score = 100;
    
    // Deduct for reconnection attempts (max -30 points)
    score -= Math.Min(health.ReconnectionAttempts * 10, 30);
    
    // Deduct for high latency (max -40 points)
    if (health.AverageLatencyMs > 500) score -= 40;
    else if (health.AverageLatencyMs > 200) score -= 20;
    else if (health.AverageLatencyMs > 100) score -= 10;
    
    // Deduct for stale data (max -30 points)
    if (health.LastUpdateTimestamp.HasValue)
    {
        var staleness = DateTimeOffset.UtcNow - health.LastUpdateTimestamp.Value;
        if (staleness.TotalSeconds > 10) score -= 30;
        else if (staleness.TotalSeconds > 5) score -= 15;
    }
    
    return Math.Max(score, 0);
}
```

---

### OpportunityFilter

**Purpose**: Represents active filter and sort state for opportunity list.

**Properties**:
```csharp
public class OpportunityFilter
{
    /// <summary>
    /// Selected trading pairs (empty = all pairs)
    /// </summary>
    public List<string> SelectedPairs { get; set; } = new();
    
    /// <summary>
    /// Selected exchange combinations (empty = all combinations)
    /// </summary>
    public List<string> SelectedExchangeCombinations { get; set; } = new();
    
    /// <summary>
    /// Selected viability statuses (empty = all statuses)
    /// </summary>
    public List<ViabilityStatus> SelectedStatuses { get; set; } = new();
    
    /// <summary>
    /// Minimum net profit threshold (percentage)
    /// Null = no minimum
    /// </summary>
    public decimal? MinProfitThreshold { get; set; }
    
    /// <summary>
    /// Sort field
    /// </summary>
    public SortField SortBy { get; set; } = SortField.NetProfitPercent;
    
    /// <summary>
    /// Sort direction
    /// </summary>
    public SortDirection SortDirection { get; set; } = SortDirection.Descending;
    
    /// <summary>
    /// Checks if an opportunity matches the active filters
    /// </summary>
    public bool Matches(ArbitrageOpportunityDto opportunity)
    {
        // Filter by trading pair
        if (SelectedPairs.Any() && !SelectedPairs.Contains(opportunity.TradingPair))
            return false;
        
        // Filter by exchange combination
        if (SelectedExchangeCombinations.Any() && 
            !SelectedExchangeCombinations.Contains(opportunity.ExchangeCombinationId))
            return false;
        
        // Filter by viability status
        if (SelectedStatuses.Any() && !SelectedStatuses.Contains(opportunity.ViabilityStatus))
            return false;
        
        // Filter by minimum profit
        if (MinProfitThreshold.HasValue && opportunity.NetProfitPercent < MinProfitThreshold.Value)
            return false;
        
        return true;
    }
}

public enum SortField
{
    NetProfitPercent,
    Timestamp,
    SpreadPercent,
    AbsoluteProfitEur
}

public enum SortDirection
{
    Ascending,
    Descending
}
```

**Example**:
```csharp
var filter = new OpportunityFilter
{
    SelectedPairs = new() { "BTC/EUR", "ETH/EUR" },  // Only BTC and ETH pairs
    SelectedStatuses = new() { ViabilityStatus.Viable },  // Only viable opportunities
    MinProfitThreshold = 0.5m,  // Min 0.5% net profit
    SortBy = SortField.NetProfitPercent,
    SortDirection = SortDirection.Descending  // Best opportunities first
};
```

---

### ViewState

**Purpose**: Represents the current state of the multi-view dashboard.

**Properties**:
```csharp
public class ViewState
{
    /// <summary>
    /// Currently active view
    /// </summary>
    public DashboardView ActiveView { get; init; } = DashboardView.BestOpportunities;
    
    /// <summary>
    /// Active filters and sorting
    /// </summary>
    public OpportunityFilter Filters { get; init; } = new();
    
    /// <summary>
    /// Current page number (for pagination)
    /// </summary>
    public int PageNumber { get; init; } = 1;
    
    /// <summary>
    /// Items per page (for pagination)
    /// </summary>
    public int PageSize { get; init; } = 20;
    
    /// <summary>
    /// Scroll position (for virtual scrolling, future enhancement)
    /// </summary>
    public int ScrollOffset { get; init; } = 0;
    
    /// <summary>
    /// Selected trading pair (for "By Trading Pair" view)
    /// </summary>
    public string? SelectedTradingPair { get; init; }
    
    /// <summary>
    /// Selected exchange combination (for "By Exchange" view)
    /// </summary>
    public string? SelectedExchangeCombination { get; init; }
}

public enum DashboardView
{
    BestOpportunities,   // Show all opportunities sorted by profit
    ByTradingPair,       // Group by trading pair
    ByExchange           // Group by exchange combination
}
```

**State Transitions**:
```csharp
// Switch to "By Trading Pair" view and select BTC/EUR
var newState = currentState with 
{ 
    ActiveView = DashboardView.ByTradingPair,
    SelectedTradingPair = "BTC/EUR",
    PageNumber = 1  // Reset to first page
};

// Apply filter while keeping current view
var newState = currentState with
{
    Filters = currentState.Filters with
    {
        SelectedStatuses = new() { ViabilityStatus.Viable }
    }
};
```

---

## Extended Entities (from Feature 001)

### PriceUpdateDto (Extended)

**New Field**:
```csharp
public class PriceUpdateDto
{
    // Existing fields
    public string Exchange { get; set; } = string.Empty;
    public decimal BidPrice { get; set; }
    public decimal AskPrice { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    
    // NEW: Trading pair identifier
    public string TradingPair { get; set; } = "BTC/EUR";  // Default for backward compatibility
}
```

**Impact**: Non-breaking extension. Default value ensures existing code continues to work.

---

### ArbitrageOpportunityDto (Extended)

**New Fields**:
```csharp
public class ArbitrageOpportunityDto
{
    // Existing fields (from Feature 001)
    public Guid Id { get; set; }
    public string BuyExchange { get; set; } = string.Empty;
    public string SellExchange { get; set; } = string.Empty;
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
    public decimal SpreadPercent { get; set; }
    public decimal EstimatedProfitPercent { get; set; }
    public DateTimeOffset DetectedAt { get; set; }
    public ViabilityStatus ViabilityStatus { get; set; }
    
    // NEW: Trading pair and exchange combination
    public string TradingPair { get; set; } = "BTC/EUR";  // Default for backward compatibility
    public string ExchangeCombinationId { get; set; } = string.Empty;  // e.g., "Kraken↔Bitvavo"
}
```

**Impact**: Non-breaking extension. Default values provided.

---

### PriceFeed (Refactored)

**Before** (Feature 001):
```csharp
public class PriceFeed
{
    public PriceUpdateDto? KrakenPrice { get; set; }
    public PriceUpdateDto? CoinbasePrice { get; set; }
    public string TradingPair => "BTC/EUR";
}
```

**After** (Feature 002):
```csharp
public class PriceFeed
{
    /// <summary>
    /// Multi-dimensional price map: (exchange, tradingPair) -> PriceUpdateDto
    /// </summary>
    private readonly ConcurrentDictionary<(string Exchange, string TradingPair), PriceUpdateDto> _prices = new();
    
    /// <summary>
    /// Gets the latest price for an exchange and trading pair
    /// </summary>
    public PriceUpdateDto? GetPrice(string exchange, string tradingPair)
    {
        return _prices.TryGetValue((exchange, tradingPair), out var price) ? price : null;
    }
    
    /// <summary>
    /// Updates the price for an exchange and trading pair
    /// </summary>
    public void UpdatePrice(PriceUpdateDto priceUpdate)
    {
        _prices[(priceUpdate.Exchange, priceUpdate.TradingPair)] = priceUpdate;
    }
    
    /// <summary>
    /// Gets all prices for a specific trading pair across all exchanges
    /// </summary>
    public List<PriceUpdateDto> GetPricesForPair(string tradingPair)
    {
        return _prices
            .Where(kvp => kvp.Key.TradingPair == tradingPair)
            .Select(kvp => kvp.Value)
            .ToList();
    }
}
```

**Impact**: ⚠️ **Breaking** - Old `KrakenPrice`/`CoinbasePrice` properties removed.
- **Mitigation**: Provide compatibility wrapper or migration guide.

---

## Relationships

### One-to-Many

**TradingPair → PriceUpdateDto**
- One trading pair has many price updates (one per exchange, continuously)
- Cardinality: 1:N (1 pair : ~300 updates/second across 3 exchanges)

**TradingPair → ArbitrageOpportunityDto**
- One trading pair has many arbitrage opportunities (one per exchange combination)
- Cardinality: 1:N (1 pair : 3 opportunities for 3 exchanges)

**ExchangeCombination → ArbitrageOpportunityDto**
- One exchange combination has many opportunities (one per trading pair)
- Cardinality: 1:N (1 combo : 4-6 opportunities for 4-6 pairs)

### Many-to-Many

**ExchangeConfiguration ←→ TradingPair**
- Each exchange supports multiple trading pairs
- Each trading pair is available on multiple exchanges
- Junction: `PairMappings` dictionary in `ExchangeConfiguration`

### One-to-One

**ExchangeConfiguration ←→ ExchangeHealth**
- Each exchange has exactly one health status
- Each health status belongs to exactly one exchange

**ViewState ←→ OpportunityFilter**
- Each view state has exactly one filter configuration
- Each filter belongs to exactly one view state

---

## Data Flow

```
1. WebSocket Message (Exchange API)
   ↓
2. Parse to PriceUpdateDto (Exchange-specific adapter)
   ↓
3. Store in PriceFeed (Multi-dimensional map)
   ↓
4. Trigger OpportunityDetection (For each trading pair)
   ↓
5. Calculate ArbitrageOpportunityDto (For each exchange combination)
   ↓
6. Buffer in OpportunityBatchingService (100ms batches)
   ↓
7. Send to Frontend via SignalR (Batched updates)
   ↓
8. Apply OpportunityFilter (Client-side filtering)
   ↓
9. Render in UI (Based on ViewState and DashboardView)
```

---

## Validation Summary

| Entity | Key Validations |
|--------|-----------------|
| `TradingPair` | Pattern `[A-Z]{3,4}/[A-Z]{3}`, at least one exchange mapping |
| `ExchangeCombination` | No self-comparisons, alphabetical ordering, both exchanges exist |
| `ExchangeConfiguration` | WSS URL, fees in [0,100], taker ≥ maker |
| `ExchangeHealth` | Health score [0,100], latency ≥ 0, timestamps in past |
| `OpportunityFilter` | MinProfit ≥ 0 if set |
| `ViewState` | PageNumber ≥ 1, PageSize > 0 |

---

## Indexing Strategy (For Performance)

**Opportunity Lookup Indices** (Client-Side):
```csharp
// Index by trading pair for "By Trading Pair" view
Dictionary<string, List<ArbitrageOpportunityDto>> _byPair = new();

// Index by exchange combination for "By Exchange" view
Dictionary<string, List<ArbitrageOpportunityDto>> _byExchangeCombo = new();

// Index by viability status for filtering
Dictionary<ViabilityStatus, List<ArbitrageOpportunityDto>> _byStatus = new();
```

**Benefits**:
- O(1) lookup for filtered views instead of O(N) linear scan
- Pre-computed indices updated on opportunity ingestion
- Filtering <50ms for 100 opportunities (per performance requirements)

---

## Migration Notes

**Breaking Changes**:
1. `PriceFeed` refactored from `KrakenPrice`/`CoinbasePrice` to multi-dimensional map
2. `OpportunityDetectionService.DetectOpportunity()` returns `List<>` instead of single opportunity

**Backward Compatibility**:
1. `PriceUpdateDto.TradingPair` defaults to "BTC/EUR"
2. `ArbitrageOpportunityDto.TradingPair` defaults to "BTC/EUR"
3. Compatibility wrapper methods provided for single-opportunity scenarios

---

**Data Model Status**: ✅ COMPLETE  
**Total Entities**: 6 new + 3 extended = 9 total

