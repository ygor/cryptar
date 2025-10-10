# Data Model: Real-Time Arbitrage Opportunity Display

**Date**: 2025-10-10  
**Feature**: 001-show-realtime-arbitrage

## Overview

This document defines all entities, their C# types, validation rules, and relationships for the real-time arbitrage opportunity monitoring system.

---

## 1. Price Update

**Purpose**: Represents a single price update received from an exchange WebSocket feed.

**C# Class**:
```csharp
namespace Cryptar.Shared.Models;

public sealed record PriceUpdate
{
    public required string ExchangeName { get; init; }  // "Kraken" | "Coinbase"
    public required string TradingPair { get; init; }   // "BTC/EUR" (Kraken) or "BTC-EUR" (Coinbase)
    public required decimal Price { get; init; }        // Last traded price
    public required DateTimeOffset Timestamp { get; init; } // Exchange-provided timestamp
    public required long SequenceNumber { get; init; }  // For ordering (exchange-specific)
    
    // Computed
    public TimeSpan Age => DateTimeOffset.UtcNow - Timestamp;
    public bool IsStale => Age.TotalSeconds > 2;  // 2-second staleness threshold
}
```

**Validation Rules**:
- `ExchangeName`: Must be "Kraken" or "Coinbase"
- `TradingPair`: Normalized to "BTC/EUR" internally
- `Price`: Must be > 0, precision up to 2 decimal places (€0.01)
- `Timestamp`: Must not be in the future
- `SequenceNumber`: Monotonically increasing per exchange (used to detect/handle out-of-order messages)

**State Transitions**: Immutable - created when received, discarded if stale

**Relationships**:
- Consumed by `PriceFeed` to aggregate current prices
- Logged for observability

---

## 2. Exchange Fees

**Purpose**: Configuration of trading fees per exchange for profit calculations.

**C# Class**:
```csharp
namespace Cryptar.Backend.Models;

public sealed record ExchangeFees
{
    public required string ExchangeName { get; init; }
    public required decimal MakerFeePercentage { get; init; }  // e.g., 0.0016 for 0.16%
    public required decimal TakerFeePercentage { get; init; }  // e.g., 0.0026 for 0.26%
    
    // For display purposes
    public string MakerFeeDisplay => $"{MakerFeePercentage * 100:F2}%";
    public string TakerFeeDisplay => $"{TakerFeePercentage * 100:F2}%";
    
    // Profit calculations use taker fees
    public decimal CalculateFee(decimal tradeValue) => tradeValue * TakerFeePercentage;
}
```

**Validation Rules**:
- `ExchangeName`: Must match configured exchanges
- `MakerFeePercentage`: 0 ≤ value ≤ 0.05 (0-5%)
- `TakerFeePercentage`: 0 ≤ value ≤ 0.05, must be ≥ MakerFeePercentage

**Configuration** (appsettings.json):
```json
{
  "ExchangeFees": {
    "Kraken": {
      "MakerFee": 0.0016,
      "TakerFee": 0.0026
    },
    "Coinbase": {
      "MakerFee": 0.0040,
      "TakerFee": 0.0060
    }
  }
}
```

**Relationships**:
- Used by `OpportunityDetectionService` to calculate net profit

---

## 3. Price Feed

**Purpose**: Aggregates the most recent price data from both exchanges.

**C# Class**:
```csharp
namespace Cryptar.Backend.Models;

public sealed class PriceFeed
{
    public decimal? KrakenPrice { get; private set; }
    public DateTimeOffset? KrakenLastUpdate { get; private set; }
    
    public decimal? CoinbasePrice { get; private set; }
    public DateTimeOffset? CoinbaseLast Update { get; private set; }
    
    // Computed properties
    public bool HasBothPrices => KrakenPrice.HasValue && CoinbasePrice.HasValue;
    
    public bool AreBothFresh => 
        HasBothPrices && 
        KrakenLastUpdate?.Age().TotalSeconds <= 2 &&
        CoinbaseLastUpdate?.Age().TotalSeconds <= 2;
    
    public decimal? CurrentSpread => HasBothPrices 
        ? Math.Abs(KrakenPrice!.Value - CoinbasePrice!.Value) 
        : null;
    
    public decimal? CurrentSpreadPercentage => HasBothPrices && KrakenPrice > 0
        ? (CurrentSpread / Math.Min(KrakenPrice.Value, CoinbasePrice.Value)) * 100
        : null;
    
    // Thread-safe update methods
    public void UpdateKrakenPrice(decimal price, DateTimeOffset timestamp)
    {
        KrakenPrice = price;
        KrakenLastUpdate = timestamp;
    }
    
    public void UpdateCoinbasePrice(decimal price, DateTimeOffset timestamp)
    {
        CoinbasePrice = price;
        CoinbaseLastUpdate = timestamp;
    }
}

// Extension for age calculation
public static class DateTimeOffsetExtensions
{
    public static TimeSpan Age(this DateTimeOffset timestamp) 
        => DateTimeOffset.UtcNow - timestamp;
}
```

**Validation Rules**:
- Prices must be positive
- Timestamps must not be in future
- Spread calculations only valid when both prices present and fresh

**State Transitions**:
- Initial: No prices
- Partial: One exchange price available
- Complete: Both prices available
- Stale: One or both prices >2 seconds old

**Thread Safety**: 
- Single writer (PriceAggregationService)
- Multiple readers (OpportunityDetectionService, health checks)
- Use `lock` or `Interlocked` for updates in high-frequency scenario

**Relationships**:
- Updated by `PriceAggregationService` when `PriceUpdate` received
- Read by `OpportunityDetectionService` to detect arbitrage opportunities

---

## 4. Arbitrage Opportunity

**Purpose**: Represents a detected arbitrage spread between exchanges.

**C# Class**:
```csharp
namespace Cryptar.Shared.Models;

public sealed record ArbitrageOpportunity
{
    public required Guid Id { get; init; }  // Unique identifier
    public required DateTimeOffset DetectionTimestamp { get; init; }
    
    // Price data
    public required decimal KrakenPrice { get; init; }
    public required decimal CoinbasePrice { get; init; }
    
    // Calculated fields
    public decimal AbsoluteDifference => Math.Abs(KrakenPrice - CoinbasePrice);
    public decimal RawSpreadPercentage { get; init; }  // Pre-calculated for performance
    
    // Trade direction
    public required string BuyExchange { get; init; }   // "Kraken" | "Coinbase"
    public required string SellExchange { get; init; }  // "Coinbase" | "Kraken"
    
    // Fee calculations
    public required decimal BuyFee { get; init; }       // Fee on buy exchange
    public required decimal SellFee { get; init; }      // Fee on sell exchange
    public required decimal TotalFees { get; init; }    // BuyFee + SellFee
    
    // Net profit (can be negative if spread < fees)
    public required decimal NetProfitAfterFees { get; init; }
    public bool IsProfitable => NetProfitAfterFees > 0;
    
    // Display helpers
    public string ProfitDisplay => NetProfitAfterFees >= 0 
        ? $"+€{NetProfitAfterFees:F2}" 
        : $"-€{Math.Abs(NetProfitAfterFees):F2}";
    
    public string SpreadDisplay => $"{RawSpreadPercentage:F2}%";
}
```

**Validation Rules**:
- `Id`: Must be unique (Guid.NewGuid())
- `KrakenPrice`, `CoinbasePrice`: Must be > 0
- `RawSpreadPercentage`: Must be ≥ 0.3% (minimum threshold from spec)
- `BuyExchange` ≠ `SellExchange`
- `BuyExchange` must be the lower-priced exchange

**Calculation Logic**:
```csharp
public static ArbitrageOpportunity Create(
    PriceFeed priceFeed,
    ExchangeFees krakenFees,
    ExchangeFees coinbaseFees)
{
    var krakenPrice = priceFeed.KrakenPrice!.Value;
    var coinbasePrice = priceFeed.CoinbasePrice!.Value;
    
    var (buyExchange, buyPrice, buyFees) = krakenPrice < coinbasePrice
        ? ("Kraken", krakenPrice, krakenFees)
        : ("Coinbase", coinbasePrice, coinbaseFees);
    
    var (sellExchange, sellPrice, sellFees) = krakenPrice < coinbasePrice
        ? ("Coinbase", coinbasePrice, coinbaseFees)
        : ("Kraken", krakenPrice, krakenFees);
    
    var absoluteDiff = sellPrice - buyPrice;
    var spreadPercentage = (absoluteDiff / buyPrice) * 100;
    
    // Calculate fees assuming 1 BTC trade for simplicity
    const decimal tradeAmount = 1.0m;  // 1 BTC
    var buyFee = buyFees.CalculateFee(buyPrice * tradeAmount);
    var sellFee = sellFees.CalculateFee(sellPrice * tradeAmount);
    var totalFees = buyFee + sellFee;
    
    var grossProfit = absoluteDiff * tradeAmount;
    var netProfit = grossProfit - totalFees;
    
    return new ArbitrageOpportunity
    {
        Id = Guid.NewGuid(),
        DetectionTimestamp = DateTimeOffset.UtcNow,
        KrakenPrice = krakenPrice,
        CoinbasePrice = coinbasePrice,
        RawSpreadPercentage = spreadPercentage,
        BuyExchange = buyExchange,
        SellExchange = sellExchange,
        BuyFee = buyFee,
        SellFee = sellFee,
        TotalFees = totalFees,
        NetProfitAfterFees = netProfit
    };
}
```

**State Transitions**: Immutable - created when detected, never modified

**Relationships**:
- Created by `OpportunityDetectionService` from `PriceFeed` + `ExchangeFees`
- Pushed to frontend via `ArbitrageHub` SignalR
- Stored in `OpportunityHistory` (last 10)

---

## 5. Exchange Connection Status

**Purpose**: Tracks WebSocket connection state for each exchange.

**C# Class**:
```csharp
namespace Cryptar.Backend.Models;

public sealed class ExchangeConnectionStatus
{
    public required string ExchangeName { get; init; }
    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public DateTimeOffset? LastHeartbeat { get; private set; }
    public int ReconnectionAttemptCount { get; private set; }
    public string? LastErrorMessage { get; private set; }
    
    // Computed
    public bool IsConnected => State == ConnectionState.Connected;
    public bool IsReconnecting => State == ConnectionState.Reconnecting;
    public TimeSpan? TimeSinceLastHeartbeat => LastHeartbeat?.Age();
    
    // State mutation methods
    public void SetConnected()
    {
        State = ConnectionState.Connected;
        LastHeartbeat = DateTimeOffset.UtcNow;
        ReconnectionAttemptCount = 0;
        LastErrorMessage = null;
    }
    
    public void SetDisconnected(string? errorMessage = null)
    {
        State = ConnectionState.Disconnected;
        LastErrorMessage = errorMessage;
    }
    
    public void SetReconnecting(int attemptCount)
    {
        State = ConnectionState.Reconnecting;
        ReconnectionAttemptCount = attemptCount;
    }
    
    public void UpdateHeartbeat()
    {
        LastHeartbeat = DateTimeOffset.UtcNow;
    }
}

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}
```

**Validation Rules**:
- `ExchangeName`: Must match configured exchanges
- State transitions follow: Disconnected → Connecting → Connected ⇄ Reconnecting → Disconnected

**State Transitions**:
```
[Disconnected] --Connect()--> [Connecting] --Success()--> [Connected]
                                     |
                                  Failure()
                                     ↓
                              [Reconnecting] --Success()--> [Connected]
                                     |
                              MaxRetries Exceeded
                                     ↓
                              [Disconnected]
```

**Thread Safety**: Mutable, requires synchronization

**Relationships**:
- Maintained by `IExchangeWebSocketClient` implementations
- Exposed via health check endpoint
- Displayed in frontend `ConnectionStatus.razor` component

---

## 6. Opportunity History

**Purpose**: In-memory circular buffer of the last 10 detected opportunities.

**C# Class**:
```csharp
namespace Cryptar.Backend.Services;

public sealed class OpportunityHistory
{
    private readonly List<ArbitrageOpportunity> _opportunities = new(capacity: 10);
    private readonly object _lock = new();
    
    public void Add(ArbitrageOpportunity opportunity)
    {
        lock (_lock)
        {
            // Insert at beginning (most recent first)
            _opportunities.Insert(0, opportunity);
            
            // Keep only last 10
            if (_opportunities.Count > 10)
            {
                _opportunities.RemoveAt(10);
            }
        }
    }
    
    public IReadOnlyList<ArbitrageOpportunity> GetRecent()
    {
        lock (_lock)
        {
            return _opportunities.ToList().AsReadOnly();
        }
    }
    
    public void Clear()
    {
        lock (_lock)
        {
            _opportunities.Clear();
        }
    }
}
```

**Validation Rules**:
- Maximum capacity: 10 opportunities
- Sorted by detection timestamp descending (most recent first)

**State Transitions**:
- Empty → Accumulating (1-9 items) → Full (10 items, circular replacement)
- Cleared on application restart (in-memory only)

**Thread Safety**: Thread-safe via lock

**Relationships**:
- Updated by `OpportunityDetectionService` when opportunity detected
- Read by `ArbitrageHub` to send initial state to new clients
- Read by health check for monitoring

---

## Entity Relationship Diagram

```
┌─────────────────┐         ┌──────────────────┐
│  PriceUpdate    │────────>│   PriceFeed      │
│  (immutable)    │         │   (mutable)      │
└─────────────────┘         └──────────────────┘
                                      │
                                      │ read by
                                      ↓
┌─────────────────┐         ┌──────────────────────────┐
│ ExchangeFees    │────────>│  OpportunityDetection    │
│ (config)        │         │  Service                 │
└─────────────────┘         └──────────────────────────┘
                                      │
                                      │ creates
                                      ↓
                            ┌──────────────────────┐
                            │ ArbitrageOpportunity │
                            │ (immutable)          │
                            └──────────────────────┘
                                      │
                    ┌─────────────────┴──────────────────┐
                    │                                    │
                    ↓                                    ↓
            ┌────────────────┐              ┌─────────────────────┐
            │ ArbitrageHub   │              │ OpportunityHistory  │
            │ (SignalR)      │              │ (circular buffer)   │
            └────────────────┘              └─────────────────────┘
                    │
                    │ push to
                    ↓
            ┌────────────────┐
            │ Blazor Frontend│
            └────────────────┘

┌─────────────────────────┐
│ ExchangeConnection      │
│ Status (per exchange)   │
└─────────────────────────┘
          │
          │ monitored by
          ↓
┌─────────────────────────┐
│ Health Check Endpoint   │
└─────────────────────────┘
```

---

## Summary

**6 Core Entities Defined**:
1. ✅ `PriceUpdate` - Immutable exchange price tick
2. ✅ `ExchangeFees` - Configuration for fee calculations
3. ✅ `PriceFeed` - Mutable aggregated price state
4. ✅ `ArbitrageOpportunity` - Immutable detected opportunity with fees
5. ✅ `ExchangeConnectionStatus` - Mutable connection tracking
6. ✅ `OpportunityHistory` - Thread-safe circular buffer

**All entities include**:
- C# record/class definitions with required properties
- Validation rules
- State transitions (where applicable)
- Thread safety considerations
- Relationship mappings

**Ready for**: Contract definition and implementation tasks

