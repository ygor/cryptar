# Architecture Notes - Feature 002

**Feature**: Multi-Exchange & Multi-Trading-Pair Support  
**Status**: Implementation Complete  
**Date**: 2025-10-11

---

## Overview

Feature 002 extends the architecture to support:
- **3 Exchanges**: Kraken, Coinbase, Bitvavo (scalable to 20+)
- **4 Trading Pairs**: BTC/EUR, ETH/EUR, BTC/USD, ETH/USD
- **12 WebSocket Connections**: 3 exchanges × 4 pairs
- **N×N Arbitrage Calculation**: All exchange combinations

---

## Architecture Diagrams

**Note**: Visual diagrams are best created with specialized tools:
- [Excalidraw](https://excalidraw.com/) - For hand-drawn style diagrams
- [Draw.io / Diagrams.net](https://app.diagrams.net/) - For professional flowcharts
- [Mermaid](https://mermaid.js.org/) - For markdown-embeddable diagrams
- [Lucidchart](https://www.lucidchart.com/) - For enterprise diagrams

Recommended diagrams to create:
1. **System Overview**: 12 WebSocket connections → Backend → Batching → Frontend
2. **Data Flow**: Price Update → Aggregation → Opportunity Detection → SignalR → UI
3. **Component Hierarchy**: Backend services, Frontend components
4. **State Management**: ViewStateService pub/sub pattern

---

## Key Architectural Changes from Feature 001

### 1. Global PriceFeed (Backend)

**Feature 001**: Separate `PriceFeed` per trading pair
```
PriceFeed("BTC/EUR") → { "Kraken": price, "Coinbase": price }
```

**Feature 002**: Single global `PriceFeed` with (exchange, pair) key
```
GlobalPriceFeed → {
  ("Kraken", "BTC/EUR"): price,
  ("Coinbase", "BTC/EUR"): price,
  ("Bitvavo", "BTC/EUR"): price,
  ("Kraken", "ETH/EUR"): price,
  ...
}
```

**Benefits**:
- Single source of truth for all prices
- Easier to query across exchanges/pairs
- Supports N×N arbitrage calculation

### 2. Opportunity Batching Layer (Backend)

**New Component**: `OpportunityBatchingService`

**Purpose**: Throttle UI updates to prevent frontend overload

**Flow**:
```
Price Update → Opportunity Detection → Queue → Batching (100ms) → SignalR → Frontend
                                                 ↓
                                            Max 10 batches/second
```

**Implementation**:
- `BackgroundService` with `PeriodicTimer` (100ms interval)
- `ConcurrentQueue<ArbitrageOpportunityDto>` for buffering
- Drains queue every 100ms and broadcasts batch
- Thread-safe for concurrent price updates from 12 feeds

### 3. Exchange Health Service (Backend)

**New Component**: `ExchangeHealthService`

**Purpose**: Track connection health for all exchanges

**Metrics**:
- Connection status (Connected/Disconnected/Reconnecting/Error)
- Last update timestamp (staleness detection)
- Average latency (rolling 100-sample window)
- Reconnection attempts
- Health score (0-100)

**Health Score Calculation**:
```
Base score: 100
- Deduct for reconnection attempts: -10 per attempt (max -30)
- Deduct for high latency: -40 if >500ms, -20 if >200ms, -10 if >100ms
- Deduct for stale data: -30 if >10s old, -15 if >5s old
- Minimum score: 0 (disconnected or error)
```

### 4. ViewStateService (Frontend)

**New Component**: `ViewStateService`

**Purpose**: Centralized UI state management

**State Properties**:
- `ActiveView`: "Best" | "ByPair" | "ByExchange"
- `SelectedTradingPair`: string? (null = all pairs)
- `SelectedExchangeCombination`: string? (null = all combinations)
- `OpportunityFilter`: Filtering criteria (pairs, exchanges, statuses, min profit)
- `SortBy`: "NetProfit" | "Timestamp" | "Spread" | "AbsoluteProfit"
- `SortDirection`: "Asc" | "Desc"
- `CurrentPage`: int (pagination)

**Pattern**: Pub/Sub with `OnStateChanged` event
```csharp
ViewStateService.OnStateChanged += (newState) => {
    InvokeAsync(StateHasChanged);
};
```

### 5. Multi-View Dashboard (Frontend)

**Component Hierarchy**:
```
Index.razor (Main Dashboard)
├── ViewSelector.razor (Tab navigation)
├── OpportunityFilterPanel.razor (Filters & sorting)
├── ExchangeHealthDashboard.razor (Sidebar)
│   └── ExchangeStatusCard.razor (×3, one per exchange)
├── BestOpportunityCard.razor (Highlighted opportunity)
└── OpportunityHistory.razor (Paginated table)
```

**Layout Modes**:
- **Desktop (≥1200px)**: 3-column (Exchange Health | Main | Filters)
- **Tablet (768-1199px)**: 2-column (Exchange Health 25% | Main 75%), Filters in header
- **Mobile (<768px)**: 1-column stacked, everything collapsible

---

## WebSocket Connection Management

### Connection Pool

**12 Concurrent Connections**:
```
Kraken:   BTC/EUR, ETH/EUR, BTC/USD, ETH/USD (4 connections)
Coinbase: BTC/EUR, ETH/EUR, BTC/USD, ETH/USD (4 connections)
Bitvavo:  BTC/EUR, ETH/EUR, BTC/USD, ETH/USD (4 connections)
```

**Reconnection Strategy** (per connection):
1. **Immediate Retries**: 3 attempts with 0 delay
2. **Exponential Backoff**: 1s → 2s → 4s → 8s → 16s → 32s (max)
3. **Indefinite Retries**: Continue until manually stopped
4. **Re-subscription**: Automatically re-subscribe on successful reconnection

**Graceful Degradation**:
- If one exchange disconnects, others continue working
- Opportunities involving disconnected exchange are not calculated
- UI shows health warnings for disconnected exchanges

---

## Data Flow Architecture

### Price Update Flow

```
WebSocket → Client → PriceAggregationService → OpportunityDetectionService → Batching → SignalR → Frontend
   (1)       (2)              (3)                         (4)                    (5)       (6)       (7)

(1) Exchange WebSocket pushes ticker update
(2) BitvvoWebSocketClient parses and validates
(3) PriceAggregationService updates GlobalPriceFeed (in-memory)
(4) OpportunityDetectionService calculates best opportunity (N×N combinations)
(5) OpportunityBatchingService queues opportunity
(6) Batch sent every 100ms via SignalR (max 10/second)
(7) Frontend receives batch and updates UI (React-style state management)
```

**Latency Budget**:
- (1) WebSocket receive: 0ms (external)
- (2) Parse & validate: <1ms
- (3) Update GlobalPriceFeed: <1ms
- (4) Calculate opportunity: <3ms
- (5) Queue: <0.1ms
- (6) SignalR send: <10ms (network)
- (7) Frontend render: <20ms (browser)
- **Total**: <35ms (well under 100ms target)

---

## Performance Characteristics

### Backend

**Throughput**:
- 1200 price updates/second (12 feeds × 100 updates/sec)
- Each update processed in <5ms
- Opportunity calculation in <3ms
- Memory usage: 200-400MB sustained

**Scalability**:
- Current: 12 WebSocket connections (3 exchanges × 4 pairs)
- Tested: 100 prices (10 exchanges × 10 pairs)
- Capacity: 20+ exchanges with same architecture

### Frontend

**Performance**:
- Filtering 100 opportunities: 0.5-2ms (target: 50ms)
- Sorting 100 opportunities: 0.1-1ms (target: 50ms)
- Pagination: <100ms per page
- UI update frequency: Max 10 batches/second (throttled)

**Responsiveness**:
- 60 FPS maintained during high-frequency updates
- No jank or lag
- Smooth 150-200ms transitions

---

## Testing Architecture

### Test Pyramid

**Unit Tests** (297 tests):
- Models, DTOs, services (isolated)
- Fast (<1ms per test)
- No external dependencies

**Integration Tests** (94 tests):
- Multi-exchange scenarios
- WebSocket with WireMock
- SignalR message flow
- Fast (<100ms per test)

**Performance Tests** (6 tests):
- Load testing (1200 updates/second)
- UI performance (filtering, sorting, pagination)
- Memory profiling
- Medium speed (1-10 seconds per test)

**Contract Tests** (auto-generated):
- Exchange message format validation
- Valid examples must parse
- Invalid examples must reject
- Fast (<10ms per test)

### Contract-Driven Testing

**Philosophy**: External API specifications are the single source of truth

**Structure**:
```
contracts/
├── kraken/v2/websocket/ticker/
│   ├── README.md (full contract spec)
│   ├── valid-*.json
│   └── invalid-*.json
├── coinbase/websocket/ticker/
│   └── ...
└── bitvavo/websocket/ticker/
    └── ...
```

**Process**:
1. API specification → README.md (authoritative)
2. Example messages → valid-*.json / invalid-*.json
3. Contract tests auto-generated from examples
4. Implementation must pass all contract tests

---

## Deployment Considerations

### Resource Requirements

**Minimum**:
- CPU: 2 cores
- RAM: 1GB
- Disk: 100MB
- Network: 10 Mbps symmetric

**Recommended** (production):
- CPU: 4+ cores
- RAM: 2GB
- Disk: 500MB (logs)
- Network: 100 Mbps symmetric

### Monitoring

**Key Metrics**:
- WebSocket connection count (should be 12)
- Price update rate (updates/second per exchange)
- Opportunity detection rate (opportunities/second)
- SignalR broadcast rate (batches/second)
- Memory usage (MB)
- CPU usage (%)

**Health Endpoints**:
- `GET /health` - Overall health
- `GET /health/exchanges` - Exchange connection status
- `GET /health/ready` - Readiness probe (Kubernetes)
- `GET /health/live` - Liveness probe (Kubernetes)

### Scaling Strategy

**Horizontal Scaling** (multiple instances):
- Load balancer → N backend instances
- Each instance maintains own WebSocket connections
- SignalR with Redis backplane for broadcast synchronization

**Vertical Scaling** (single instance):
- Current: 3 exchanges × 4 pairs = 12 connections
- Capacity: 20 exchanges × 10 pairs = 200 connections (tested up to 100)
- Bottleneck: Network bandwidth (1200 updates/sec = ~500 KB/sec)

---

## Security Considerations

### Data in Transit
- All WebSocket connections use TLS (wss://)
- SignalR uses WSS (WebSocket Secure)
- CORS configured for Blazor WASM (localhost only in dev)

### Data at Rest
- No persistent storage of price data (in-memory only)
- Logs rotate daily, max 7 days retention
- No sensitive data in logs (no API keys, no credentials)

### API Keys (Future)
- For authenticated endpoints (order placement)
- Store in Azure Key Vault / HashiCorp Vault
- Never commit to source control
- Rotate every 90 days

---

## Future Architecture Enhancements

### Planned
1. **Redis Cache**: Price feed persistence for fast restart
2. **Message Queue**: RabbitMQ / Kafka for price update buffering
3. **Database**: PostgreSQL for opportunity history persistence
4. **Authentication**: User accounts, saved filters, alerts
5. **Order Execution**: Automated trade execution (Phase 2)

### Under Consideration
1. **gRPC**: Replace SignalR for lower latency
2. **WebAssembly Optimization**: AOT compilation for faster load
3. **Service Mesh**: Istio for inter-service communication
4. **Event Sourcing**: Full audit trail of all opportunities
5. **Machine Learning**: Opportunity score prediction

---

## References

- **Feature 002 Spec**: `specs/002-multi-exchange-multi-pair/spec.md`
- **Implementation Plan**: `specs/002-multi-exchange-multi-pair/plan.md`
- **Task Breakdown**: `specs/002-multi-exchange-multi-pair/tasks.md`
- **Data Model**: `specs/002-multi-exchange-multi-pair/data-model.md`
- **Exchange Research**: `specs/002-multi-exchange-multi-pair/research.md`
- **Contract Tests**: `contracts/` (root)
- **Benchmarks**: `benchmarks/RESULTS.md`

---

**Last Updated**: 2025-10-11  
**Author**: Cryptar Development Team

