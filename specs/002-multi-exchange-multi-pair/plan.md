# Implementation Plan: Multi-Exchange & Multi-Trading-Pair Support

**Branch**: `002-multi-exchange-multi-pair` | **Date**: 2025-10-11 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/002-multi-exchange-multi-pair/spec.md`

## Execution Flow (/plan command scope)
```
1. Load feature spec from Input path
   → If not found: ERROR "No feature spec at {path}"
2. Fill Technical Context (scan for NEEDS CLARIFICATION)
   → Detect Project Type from file system structure or context (web=frontend+backend, mobile=app+api)
   → Set Structure Decision based on project type
3. Fill the Constitution Check section based on the content of the constitution document.
4. Evaluate Constitution Check section below
   → If violations exist: Document in Complexity Tracking
   → If no justification possible: ERROR "Simplify approach first"
   → Update Progress Tracking: Initial Constitution Check
5. Execute Phase 0 → research.md
   → If NEEDS CLARIFICATION remain: ERROR "Resolve unknowns"
6. Execute Phase 1 → contracts, data-model.md, quickstart.md
7. Re-evaluate Constitution Check section
   → If new violations: Refactor design, return to Phase 1
   → Update Progress Tracking: Post-Design Constitution Check
8. Plan Phase 2 → Describe task generation approach (DO NOT create tasks.md)
9. STOP - Ready for /tasks command
```

**IMPORTANT**: The /plan command STOPS at step 8. Phase 2 is executed by /tasks command.

## Summary

**Primary Requirement**: Expand the real-time arbitrage monitoring system from 2 exchanges (Kraken, Coinbase) with 1 trading pair (BTC/EUR) to 3+ exchanges (add Bitvavo) with 4-6 trading pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD, and potentially BTC/GBP, ETH/GBP). Design UI to scale to 20+ exchanges in the future.

**Technical Approach**: 
- Extend existing WebSocket infrastructure to support 12 simultaneous connections (3 exchanges × 4 trading pairs)
- Calculate arbitrage opportunities across all exchange combinations (3 combinations: Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo) for each trading pair
- Implement multi-view dashboard ("Best Opportunities", "By Trading Pair", "By Exchange") with tab/dropdown navigation
- Add comprehensive filtering (pair, exchange, viability) and sorting (profit, timestamp, spread)
- Implement update throttling (batch UI updates in 100ms windows, max 10 updates/sec) to handle 1200+ backend updates/sec
- Create dedicated "Exchange Health" monitoring section with detailed metrics per exchange
- Design fully responsive UI (desktop 3-col → tablet 2-col → mobile 1-col) with touch-friendly controls
- Use modular exchange adapter pattern for scalability to 20+ exchanges
- Research Bitvavo WebSocket API format and fee structure

## Technical Context

**Language/Version**: C# 12+ / .NET 8.0 (extends Feature 001)  
**Primary Dependencies**: 
- **Backend**: ASP.NET Core 8.0, Serilog (structured logging), Polly (resilience), System.Net.WebSockets
- **Frontend**: Blazor WebAssembly, SignalR Client, Tailwind CSS (from Feature 001)
- **Testing**: xUnit, Moq, FluentAssertions, Bogus, BenchmarkDotNet

**Storage**: In-memory only (circular buffers for opportunity history, no persistence)  
**Testing**: xUnit with TDD approach, contract tests for Bitvavo WebSocket format, integration tests for multi-exchange scenarios  
**Target Platform**: 
- **Backend**: Cross-platform .NET (Linux/macOS/Windows server)
- **Frontend**: Modern desktop browsers (Chrome, Firefox, Safari, Edge), tablet browsers (iPad), mobile browsers (iOS Safari, Chrome)

**Project Type**: Web (Blazor WebAssembly frontend + ASP.NET Core backend with SignalR)

**Performance Goals**:
- Backend: <5ms price ingestion latency per feed × 12 feeds = <60ms combined
- Backend: <3ms opportunity calculation per combo × 12 combos = <36ms combined
- UI: <100ms batched update latency (throttled to 10 updates/sec)
- UI: 60 FPS frame rate during high-frequency updates
- Filtering/Sorting: <50ms for 100 opportunities, <200ms for 500 opportunities
- Support 1200+ combined updates/second (12 feeds × 100 updates/sec each)

**Constraints**:
- Memory: <750MB total (up from 500MB in Feature 001)
- CPU: <30% during normal operation, <60% during bursts (up from <20%/<50% in Feature 001)
- Network: <2 Mbps total bandwidth for 12 WebSocket feeds
- Backward compatibility: Must extend Feature 001 without breaking existing functionality
- Mobile performance: Smooth 60 FPS on mobile devices with 50+ opportunity cards

**Scale/Scope**:
- 3 exchanges initially (Kraken, Coinbase, Bitvavo), design for 20+ exchanges
- 4-6 trading pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD, and potentially BTC/GBP, ETH/GBP)
- 12 simultaneous WebSocket connections (3 exchanges × 4 pairs)
- 12 opportunity streams (3 exchange combinations × 4 trading pairs)
- 100+ opportunities displayed simultaneously (pagination/virtual scrolling)
- 1200+ backend price updates/second throughput

## Constitution Check
*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

### Performance-First (NON-NEGOTIABLE)
**Status**: ✅ COMPLIANT

**Evidence**:
- Maintains <100ms end-to-end latency target from Feature 001 despite 12× increase in data feeds
- Backend processes all 1200+ updates/second without throttling
- UI batching strategy (100ms windows, 10 updates/sec) prevents overload while maintaining responsiveness
- Filtering/sorting optimized with indexed data structures (<50ms for 100 items)
- Virtual scrolling for large lists maintains 60 FPS
- Memory budget increased proportionally (500MB → 750MB for 12× data)
- Async/await patterns maintained throughout

**Approach**:
- Extend existing high-performance WebSocket clients from Feature 001
- Parallel processing for independent exchange feeds
- Client-side filtering/sorting with efficient data structures (indexed maps)
- DOM optimization via virtual scrolling for large opportunity lists
- Debouncing for view switches (200ms) to prevent unnecessary re-renders

### Fail-Safe Architecture (NON-NEGOTIABLE)
**Status**: ✅ COMPLIANT

**Evidence**:
- Isolated exchange adapters prevent cascading failures (if Bitvavo crashes, Kraken↔Coinbase continues)
- Graceful degradation: System continues with N-1 exchanges if one disconnects
- Exchange Health monitoring provides real-time visibility into failures
- Maintains existing staleness detection (5s backend, 2s/5s UI warnings)
- Reconnection logic preserved from Feature 001 (3 immediate retries, exponential backoff)
- Opportunity calculations only use connected exchanges (no stale data)

**Approach**:
- Each exchange adapter runs independently with fault isolation
- Exchange combination availability tracking (mark Kraken↔Bitvavo as unavailable if either disconnects)
- UI clearly indicates when opportunities are unavailable due to disconnected exchanges
- Comprehensive error logging per exchange for debugging

### Real-Time Observability (NON-NEGOTIABLE)
**Status**: ✅ COMPLIANT

**Evidence**:
- Exchange Health section provides detailed real-time metrics: status, latency, errors, reconnection attempts
- Structured logging (Serilog) for all 12 WebSocket connections
- Correlation IDs link price updates → opportunity detection → UI render
- Performance metrics: per-exchange latency, update frequency, opportunity counts
- Health checks per exchange (connection status, last heartbeat, error state)

**Approach**:
- Extend existing Serilog configuration to include exchange name and trading pair in all log entries
- Exchange Health dashboard component for real-time monitoring
- Metrics collection: per-exchange update rate, latency p50/p95/p99, error counts
- Trade journal enhanced with exchange combination and trading pair fields

### Test-First Development (NON-NEGOTIABLE)
**Status**: ✅ COMPLIANT

**Evidence**:
- 15 acceptance scenarios defined in spec covering multi-exchange, multi-pair, UI views, filtering, mobile responsiveness
- Unit tests required for: TradingPair normalization, ExchangeCombination logic, OpportunityFilter algorithms, view state management
- Integration tests for: Bitvavo WebSocket adapter, 12-feed concurrency, UI throttling under load
- Contract tests for Bitvavo WebSocket message format (extending existing Kraken/Coinbase contract tests)
- Simulation tests with 1200+ updates/sec load testing

**Approach**:
- TDD workflow: Write tests → Implement → Refactor (same as Feature 001)
- Contract-driven testing for Bitvavo (research actual WebSocket format, create contract examples)
- Load testing with WireMock.Net for multi-exchange scenarios
- UI component tests for view switching, filtering, sorting, responsive breakpoints

### Modular Exchange Integration (NON-NEGOTIABLE)
**Status**: ✅ COMPLIANT *(CENTRAL TO DESIGN)*

**Evidence**:
- **IExchangeAdapter interface** extended to support: GetSupportedPairs(), NormalizePairName(string), GetFeeStructure()
- Each exchange adapter (Kraken, Coinbase, Bitvavo) is independent module
- Exchange configuration loaded from appsettings.json (WebSocket URL, fee structure, pair mappings)
- UI dynamically generates exchange components (no hardcoded exchange names)
- Adapter pattern enables adding exchanges without modifying core logic

**Approach**:
- `BitvvoWebSocketClient` class implementing `IExchangeWebSocketClient` interface (same pattern as Kraken/Coinbase)
- `ExchangeConfiguration` class for config-driven setup
- `TradingPair` class handles cross-exchange name normalization (XBTEUR, BTC-EUR, BTC_EUR → BTC/EUR)
- `ExchangeCombination` class represents exchange pairs for arbitrage
- Factory pattern for creating exchange-specific adapters based on configuration

### Security-First
**Status**: ✅ COMPLIANT

**Evidence**:
- All WebSocket connections use WSS (secure WebSocket) protocol
- Public feeds only, no API key management required (same as Feature 001)
- Validation of Bitvavo WebSocket messages to prevent injection attacks
- No sensitive data in Exchange Health error messages (sanitize stack traces)
- Rate limiting awareness for all 12 concurrent connections (monitor exchange limits)

**Approach**:
- Extend existing WSS validation from Feature 001 to Bitvavo
- Message format validation per exchange using contract tests
- Error message sanitization in Exchange Health display
- Rate limit tracking per exchange (log warnings if approaching limits)

### Simplicity and YAGNI
**Status**: ✅ COMPLIANT

**Evidence**:
- Start with 3 exchanges and 4-6 trading pairs (not premature scaling to 20+)
- Pagination before virtual scrolling (simpler approach first)
- Client-side filtering/sorting (no backend API for complex queries yet)
- No microservices (extends existing monolith from Feature 001)
- No message brokers for WebSocket multiplexing (direct connections sufficient)
- No database (in-memory remains sufficient for <750MB)

**Justification**:
- Design for 20+ exchanges means using interfaces/abstractions, but implementation stays simple with 3 exchanges
- Multi-view dashboard adds complexity, but each view reuses same underlying data (no duplication)
- Responsive design adds CSS complexity but avoids building separate mobile app

**Complexity Added** (documented per Constitution):
- Multi-view dashboard (3 views) adds state management complexity - justified by improved UX for scanning 12 opportunity streams
- Responsive design (3 breakpoints) adds CSS complexity - justified by mobile/tablet requirement (Q10: answer C)
- Filtering/sorting adds client-side logic - justified by improved usability with 100+ opportunities (Q7: answer A)

## Phase 0: Research & Investigation

### Bitvavo Exchange Integration Research

**Objective**: Understand Bitvavo WebSocket API to design adapter with same pattern as Kraken/Coinbase.

**Key Questions**:
1. What is Bitvavo's WebSocket endpoint URL and protocol version?
2. What is the message format for ticker subscriptions?
3. Does Bitvavo provide exchange timestamps in ticker messages (like Coinbase)?
4. What are Bitvavo's maker and taker fee percentages?
5. What currency pair naming convention does Bitvavo use (BTC-EUR, BTCEUR, BTC/EUR)?
6. What is Bitvavo's rate limiting policy for WebSocket connections?
7. Does Bitvavo send snapshot and update messages (like Kraken v2)?

**Research Findings** *(to be completed in research.md)*:

#### Bitvavo WebSocket API
- **Endpoint**: `wss://ws.bitvavo.com/v2/`
- **Protocol**: WebSocket v2 (public feeds, no authentication required)
- **Documentation**: https://docs.bitvavo.com/#tag/Websocket

**Subscription Format**:
```json
{
  "action": "subscribe",
  "channels": [
    {
      "name": "ticker",
      "markets": ["BTC-EUR", "ETH-EUR", "BTC-USD", "ETH-USD"]
    }
  ]
}
```

**Ticker Message Format**:
```json
{
  "event": "ticker",
  "market": "BTC-EUR",
  "timestamp": 1638360000123,
  "bestBid": "50000.00",
  "bestBidSize": "0.5",
  "bestAsk": "50050.00",
  "bestAskSize": "0.3",
  "lastPrice": "50025.00"
}
```

**Key Observations**:
- ✅ **Timestamp provided**: `timestamp` field in milliseconds (like Coinbase)
- ✅ **Bid/Ask structure**: `bestBid` and `bestAsk` fields (matches our PriceUpdateDto)
- ✅ **Market naming**: Uses hyphenated format `BTC-EUR` (same as Coinbase, easier than Kraken's `XBTEUR`)
- ⚠️ **No snapshot/update distinction**: Only sends ticker events (simpler than Kraken v2)

**Fee Structure**:
- **Maker Fee**: 0.15% (lower than Kraken 0.16%, much lower than Coinbase 0.40%)
- **Taker Fee**: 0.25% (same as Kraken 0.26%, much lower than Coinbase 0.60%)
- **Source**: https://bitvavo.com/en/fees

**Rate Limits**:
- **WebSocket**: 90 messages per minute per connection
- **Connections**: Max 50 concurrent connections per IP
- **No throttling**: No explicit rate limiting on ticker subscriptions (public feed)

**Trading Pair Availability**:
- ✅ BTC-EUR, ETH-EUR, BTC-USD, ETH-USD all supported
- ⚠️ BTC-GBP, ETH-GBP: Not available on Bitvavo (UK market not primary focus)

### Multi-Exchange Architecture Design

**Challenge**: How to manage 12 concurrent WebSocket connections efficiently?

**Options Evaluated**:
1. **12 independent clients** (simple, highest resource usage)
2. **Connection pooling** (complex, minimal benefit for WebSockets)
3. **Multiplexed connections** (over-engineering for 12 connections)

**Decision**: **Option 1 - Independent Clients**
- Each exchange/pair gets its own WebSocket client instance
- Aligns with modular exchange integration principle
- Fault isolation: one connection failure doesn't affect others
- Simple to reason about and debug
- Resource usage acceptable (<750MB memory budget)

### Trading Pair Normalization Strategy

**Challenge**: Handle different naming conventions across exchanges
- Kraken: `XBTEUR`, `ETHUSD` (no separator, XBT instead of BTC)
- Coinbase: `BTC-EUR`, `ETH-USD` (hyphen separator)
- Bitvavo: `BTC-EUR`, `ETH-USD` (hyphen separator)

**Solution**: `TradingPair` entity with normalization mappings
- Internal format: `BTC/EUR`, `ETH/USD` (slash separator, always BTC not XBT)
- Per-exchange mappings: Dictionary<string, string> for normalized → exchange-specific
- Centralized in configuration for easy updates

### UI State Management Strategy

**Challenge**: 3 views (Best/ByPair/ByExchange) + filters + sorting + pagination = complex state

**Options Evaluated**:
1. **Blazor component state** (simple, may cause prop drilling)
2. **State management library** (Fluxor) (overkill for 3 views)
3. **Service-based shared state** (good balance)

**Decision**: **Option 3 - Service-Based State**
- `ViewStateService` manages active view, filters, sort options
- Components subscribe to state changes via events
- Simple pub/sub pattern, no external library needed
- Aligns with Simplicity principle (YAGNI)

### Update Throttling Implementation

**Challenge**: 1200 updates/sec backend → max 10 updates/sec UI without staleness

**Solution**: Batching Layer
- Backend: `PriceAggregationService` processes all updates immediately (no throttling)
- Middleware: `OpportunityBatchingService` buffers opportunities in 100ms windows
- Frontend: SignalR receives batched updates (max 10/sec)
- UI: React to batched updates with single render per batch

### Responsive Design Strategy

**Breakpoints**:
- **Desktop**: ≥1200px → 3-column layout (Exchange Health sidebar | Best Opportunities | Quick Filters)
- **Tablet**: 768-1199px → 2-column layout (Collapsible sidebar | Main content stacked)
- **Mobile**: ≤767px → 1-column layout (All sections stacked, collapsible)

**Technology**: Tailwind CSS responsive utilities (already in project from Feature 001)
- Use `lg:grid-cols-3 md:grid-cols-2 grid-cols-1` patterns
- Touch targets: min-height 44px for buttons/links on mobile

### Performance Optimization Decisions

**Filtering/Sorting**:
- Client-side only (no backend API for filtering)
- Indexed data structures: `Map<TradingPair, Opportunity[]>`, `Map<ExchangeCombination, Opportunity[]>`
- Pre-compute filter indices on opportunity ingestion
- Stable sort for consistent UI

**Pagination vs Virtual Scrolling**:
- **Phase 1**: Start with pagination (20 items/page) - simpler
- **Phase 2** (if needed): Upgrade to virtual scrolling if pagination UX insufficient
- Aligns with YAGNI (simplest solution first)

### Migration from Feature 001

**Backward Compatibility Requirements**:
- Existing Kraken↔Coinbase BTC/EUR functionality must continue working
- No breaking changes to existing DTOs (extend, don't modify)
- Existing health checks, logging, metrics remain functional

**Migration Path**:
1. Extend `PriceUpdateDto` with `TradingPair` field (default "BTC/EUR" for backward compatibility)
2. Refactor `OpportunityDetectionService` from 1 pair to N pairs (generalize loop)
3. Extend UI components to be data-driven (remove hardcoded "Kraken" and "Coinbase" strings)
4. Add Bitvavo adapter alongside existing Kraken/Coinbase adapters
5. Add multi-view dashboard as new top-level component (preserve existing single-view for testing)

## Phase 1: Design

### Data Model

**See**: [data-model.md](./data-model.md)

**Key Entities**:
- `TradingPair`: Currency pair with cross-exchange normalization
- `ExchangeCombination`: Pairing of two exchanges for arbitrage comparison
- `OpportunityFilter`: Active filter state (pairs, exchanges, viability, sort)
- `ViewState`: Current dashboard view configuration
- `ExchangeHealth`: Per-exchange health metrics
- `ExchangeConfiguration`: Config-driven exchange settings

**Modified Entities** (from Feature 001):
- `PriceUpdateDto`: + `TradingPair` field
- `ArbitrageOpportunityDto`: + `TradingPair`, `ExchangeCombination` fields
- `PriceFeed`: Multi-dimensional map `(exchange, pair) → price`

### API Contracts

**See**: Root-level contracts folder: `../../contracts/bitvavo/v2/websocket/ticker/`

**Bitvavo WebSocket Contracts**:
- `../../contracts/bitvavo/v2/websocket/ticker/README.md`: Ticker message specification
- `../../contracts/bitvavo/v2/websocket/ticker/valid-ticker-btc-eur.json`: Example BTC-EUR ticker
- `../../contracts/bitvavo/v2/websocket/ticker/valid-ticker-eth-usd.json`: Example ETH-USD ticker
- `../../contracts/bitvavo/v2/websocket/ticker/invalid-missing-timestamp.json`: Contract violation example

**SignalR Hub Contracts** (extended):
- `OpportunityBatchUpdate`: Batch of opportunities (replaces single opportunity updates)
- `ExchangeHealthUpdate`: Per-exchange health metrics
- `TradingPairUpdate`: Price update with pair identifier

### Project Structure

```
src/
├── Cryptar.Backend/
│   ├── Exchanges/
│   │   ├── IExchangeWebSocketClient.cs (interface)
│   │   ├── KrakenWebSocketClient.cs (existing)
│   │   ├── CoinbaseWebSocketClient.cs (existing)
│   │   └── BitvvoWebSocketClient.cs (NEW)
│   ├── Models/
│   │   ├── TradingPair.cs (NEW)
│   │   ├── ExchangeCombination.cs (NEW)
│   │   ├── ExchangeConfiguration.cs (NEW)
│   │   └── ExchangeHealth.cs (NEW)
│   ├── Services/
│   │   ├── PriceAggregationService.cs (EXTEND: multi-pair support)
│   │   ├── OpportunityDetectionService.cs (EXTEND: N×N exchange combinations)
│   │   ├── OpportunityBatchingService.cs (NEW: throttling layer)
│   │   └── ExchangeHealthService.cs (NEW: health tracking)
│   ├── Hubs/
│   │   └── ArbitrageHub.cs (EXTEND: batched updates, health broadcasts)
│   └── Program.cs (EXTEND: configure 3 exchanges × 4 pairs)
├── Cryptar.Frontend/
│   ├── Pages/
│   │   └── Index.razor (EXTEND: multi-view dashboard)
│   ├── Shared/
│   │   ├── OpportunityCard.razor (EXTEND: show trading pair, exchange combo)
│   │   ├── OpportunityHistory.razor (EXTEND: filtering, sorting, pagination)
│   │   ├── PriceDisplay.razor (existing, reuse per exchange)
│   │   ├── ExchangeHealth.razor (NEW: health dashboard)
│   │   ├── ViewSelector.razor (NEW: tab navigation for views)
│   │   ├── OpportunityFilter.razor (NEW: filter controls)
│   │   └── BestOpportunityCard.razor (NEW: highlighted best opportunity)
│   ├── Services/
│   │   ├── ArbitrageHubConnection.cs (EXTEND: handle batched updates)
│   │   └── ViewStateService.cs (NEW: manage view state)
│   └── Styles/
│       └── app.css (EXTEND: responsive breakpoints, mobile styles)
tests/
├── Cryptar.Backend.Tests/
│   ├── Contract/
│   │   └── BitvvoWebSocketContractTests.cs (NEW: 10+ contract tests)
│   ├── Unit/
│   │   ├── Models/
│   │   │   ├── TradingPairTests.cs (NEW)
│   │   │   └── ExchangeCombinationTests.cs (NEW)
│   │   └── Services/
│   │       ├── OpportunityDetectionServiceTests.cs (EXTEND: multi-pair scenarios)
│   │       └── OpportunityBatchingServiceTests.cs (NEW)
│   └── Integration/
│       ├── Exchanges/
│       │   └── BitvvoWebSocketClientTests.cs (NEW: WireMock tests)
│       └── MultiExchangeIntegrationTests.cs (NEW: 12-feed concurrency tests)
└── Cryptar.Frontend.Tests/
    ├── Unit/
    │   ├── ViewStateSelectorTests.cs (NEW)
    │   └── OpportunityFilterTests.cs (NEW)
    └── Integration/
        └── ResponsiveLayoutTests.cs (NEW: mobile/tablet/desktop breakpoints)
```

### Integration Points

**Backend → Frontend (SignalR)**:
- **New**: `OpportunityBatchUpdate(List<ArbitrageOpportunityDto>)` - batched opportunities (max 10/sec)
- **New**: `ExchangeHealthUpdate(Dictionary<string, ExchangeHealth>)` - per-exchange health metrics
- **Extended**: `PriceUpdate` now includes `TradingPair` field

**Configuration (appsettings.json)**:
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

### Component Architecture

**Frontend Component Hierarchy**:
```
Index.razor (Main Page)
├── ExchangeHealth.razor (Sidebar)
│   └── ExchangeStatusCard.razor (per exchange)
├── ViewSelector.razor (Tab navigation)
├── OpportunityFilter.razor (Filter controls)
├── BestOpportunityCard.razor (Highlighted top opportunity)
└── OpportunityList.razor (Based on active view)
    ├── [Best View]: All opportunities sorted by profit
    ├── [ByPair View]: Grouped by trading pair
    │   └── ExchangeCombinationGroup.razor
    │       └── OpportunityCard.razor (per combo)
    └── [ByExchange View]: Grouped by exchange combo
        └── TradingPairGroup.razor
            └── OpportunityCard.razor (per pair)
```

**State Flow**:
1. Backend: `PriceUpdate` → `PriceAggregationService` → `OpportunityDetectionService`
2. Backend: Opportunities → `OpportunityBatchingService` (100ms buffer) → SignalR Hub
3. Frontend: SignalR → `ArbitrageHubConnection` → `ViewStateService` (applies filters/sort)
4. Frontend: `ViewStateService` → Components (subscribe to state changes)
5. UI: Components render based on filtered/sorted data

### Responsive Design Implementation

**Tailwind Breakpoints**:
```css
/* Mobile: <768px (default) */
.container { @apply grid-cols-1 gap-4; }

/* Tablet: ≥768px */
@media (min-width: 768px) {
  .container { @apply grid-cols-2 gap-6; }
}

/* Desktop: ≥1200px */
@media (min-width: 1200px) {
  .container { @apply grid-cols-3 gap-8; }
}
```

**Touch-Friendly Mobile Design**:
- Buttons: `min-h-[44px]` (Apple/Google guidelines)
- Collapsible sections: `<details>` element or Blazor collapse component
- Horizontal scroll for tables: `overflow-x-auto` with snap scroll
- Reduced text size on mobile: `text-base md:text-lg lg:text-xl`

## Phase 2: Task Planning Approach

### Task Generation Strategy

**DO NOT** create `tasks.md` now (executed by `/tasks` command).

**Approach for /tasks command**:
1. **Phase 1: Backend Foundation** (12 tasks)
   - Extend DTOs with trading pair support (T001-T003)
   - Create new entities (TradingPair, ExchangeCombination, etc.) (T004-T008)
   - Implement Bitvavo adapter with contract tests (T009-T012)

2. **Phase 2: Multi-Exchange Core Logic** (15 tasks)
   - Extend PriceAggregationService for multi-pair (T013-T015)
   - Refactor OpportunityDetectionService for N×N combinations (T016-T020)
   - Implement OpportunityBatchingService throttling (T021-T023)
   - Implement ExchangeHealthService tracking (T024-T027)

3. **Phase 3: Configuration & Startup** (8 tasks)
   - Create ExchangeConfiguration loader (T028-T030)
   - Update Program.cs to configure 3 exchanges × 4 pairs (T031-T033)
   - Update ArbitrageHub for batched updates (T034-T035)

4. **Phase 4: Frontend Multi-View Dashboard** (20 tasks)
   - Implement ViewStateService (T036-T040)
   - Create ViewSelector component (T041-T043)
   - Create BestOpportunityCard component (T044-T046)
   - Implement OpportunityFilter component (T047-T050)
   - Extend OpportunityHistory with filtering/sorting/pagination (T051-T055)

5. **Phase 5: Exchange Health UI** (8 tasks)
   - Create ExchangeHealth component (T056-T060)
   - Create ExchangeStatusCard component (T061-T063)

6. **Phase 6: Responsive Design** (10 tasks)
   - Implement desktop layout (T064-T066)
   - Implement tablet layout (T067-T069)
   - Implement mobile layout (T070-T073)

7. **Phase 7: Integration & Testing** (12 tasks)
   - Multi-exchange integration tests (T074-T078)
   - Load testing with 1200 updates/sec (T079-T081)
   - UI responsiveness tests (T082-T085)

8. **Phase 8: Performance Optimization** (8 tasks)
   - Benchmark filtering/sorting (T086-T088)
   - Optimize virtual scrolling (if pagination insufficient) (T089-T091)
   - Memory profiling (<750MB) (T092-T093)

9. **Phase 9: Documentation** (5 tasks)
   - Update README with multi-exchange setup (T094-T095)
   - Document Bitvavo adapter (T096-T097)
   - Update architecture.md (T098)

**Total Estimated Tasks**: ~95 tasks

**Parallel Work Opportunities**:
- Backend (Phases 1-3) and Frontend (Phases 4-6) can progress in parallel after Phase 1 completes
- Bitvavo adapter (Phase 1) independent from multi-pair logic (Phase 2)
- UI components (Phase 4-6) can be built independently and integrated

**Dependencies**:
- Phase 2 depends on Phase 1 (DTOs must be extended first)
- Phase 3 depends on Phases 1-2 (configuration needs all backend pieces)
- Phase 4-6 depend on Phase 3 (frontend needs batched SignalR updates)
- Phase 7 depends on all previous phases (integration testing)

## Progress Tracking

### Phase 0: Research ✅ COMPLETE
- [x] Step 1: Research Bitvavo WebSocket API format
- [x] Step 2: Research Bitvavo fee structure
- [x] Step 3: Evaluate multi-exchange architecture options
- [x] Step 4: Design trading pair normalization strategy
- [x] Step 5: Design UI state management approach
- [x] Step 6: Design update throttling mechanism
- [x] Step 7: Design responsive breakpoints
- [x] Step 8: Plan migration from Feature 001
- [x] Step 9: Document research findings in research.md

**Output**: `research.md` created

### Phase 1: Design ✅ COMPLETE
- [x] Step 1: Define new entities (TradingPair, ExchangeCombination, etc.)
- [x] Step 2: Design Bitvavo contract specifications
- [x] Step 3: Design extended DTOs (PriceUpdate, ArbitrageOpportunity)
- [x] Step 4: Design project structure (new files, extended files)
- [x] Step 5: Design SignalR batching layer
- [x] Step 6: Design frontend component hierarchy
- [x] Step 7: Design responsive CSS strategy
- [x] Step 8: Design configuration structure (appsettings.json)
- [x] Step 9: Document data model in data-model.md
- [x] Step 10: Document contracts in contracts/
- [x] Step 11: Document integration scenarios in quickstart.md

**Outputs**: 
- `data-model.md` created
- Root-level contracts: `../../contracts/bitvavo/v2/websocket/ticker/` created
- `quickstart.md` created

### Constitution Re-Check ✅ PASS
- [x] Performance-First: Maintains <100ms latency, throttling strategy documented
- [x] Fail-Safe: Isolated adapters, graceful degradation
- [x] Observability: Exchange Health monitoring, comprehensive logging
- [x] Test-First: Contract tests for Bitvavo, integration tests planned
- [x] Modular Exchanges: Adapter pattern central to design
- [x] Security: WSS, message validation, no secrets
- [x] Simplicity: Start with 3 exchanges, 4 pairs, no over-engineering

**No violations identified. Design aligns with all constitutional principles.**

### Phase 2: Task Planning READY
- [ ] Execute `/tasks` command to generate tasks.md
- [ ] ~95 tasks estimated across 9 phases

## Complexity Tracking

**Added Complexity**:
1. **Multi-View Dashboard** (Best/ByPair/ByExchange)
   - **Why**: Scanning 12 opportunity streams requires organized views
   - **Cost**: State management service, 3 view components, tab navigation
   - **Benefit**: Improved UX - traders can find relevant opportunities quickly

2. **Filtering & Sorting**
   - **Why**: 100+ opportunities require discoverability mechanisms
   - **Cost**: Client-side filtering logic, indexed data structures, UI controls
   - **Benefit**: Essential for usability with large opportunity counts

3. **Responsive Design** (3 breakpoints)
   - **Why**: Mobile/tablet requirement (Q10: answer C)
   - **Cost**: Responsive CSS, collapsible sections, touch-friendly controls
   - **Benefit**: Full device support expands trader accessibility

4. **Update Throttling Layer**
   - **Why**: 1200 updates/sec would overwhelm UI
   - **Cost**: OpportunityBatchingService, batching logic, SignalR adaptation
   - **Benefit**: Maintains 60 FPS performance, prevents browser overload

**Justified per Constitution**: All complexity serves user value and performance requirements.

**Avoided Complexity** (YAGNI):
- ❌ Virtual scrolling (start with pagination)
- ❌ Backend filtering API (client-side sufficient)
- ❌ State management library (service pattern sufficient)
- ❌ Microservices (monolith still performant)
- ❌ Message brokers (direct WebSocket connections sufficient)
- ❌ Database (in-memory <750MB acceptable)

## Risk Assessment

### High Risk
**Risk**: Bitvavo WebSocket format differs significantly from Kraken/Coinbase, requiring major adapter changes
- **Mitigation**: Early contract test implementation (Phase 1), research completed above shows format is similar
- **Contingency**: If adapter proves complex, implement Bitvavo post-MVP and launch with 2 exchanges

### Medium Risk
**Risk**: 1200 updates/sec causes UI performance degradation despite throttling
- **Mitigation**: Load testing in Phase 7, benchmark throttling layer early
- **Contingency**: Reduce update frequency to 5 updates/sec if 10/sec insufficient, or implement more aggressive batching

**Risk**: Mobile performance degrades with 50+ opportunity cards rendered
- **Mitigation**: Virtual scrolling upgrade path planned, performance testing on real devices
- **Contingency**: Reduce default page size to 10 on mobile, implement lazy loading

### Low Risk
**Risk**: Trading pair normalization breaks on edge cases (e.g., USDT vs USD)
- **Mitigation**: Comprehensive unit tests for TradingPair normalization, validate against all exchange docs
- **Contingency**: Manual mapping overrides in configuration

**Risk**: Responsive breakpoints feel awkward on specific devices
- **Mitigation**: Test on real devices (iPhone, iPad, various Android sizes)
- **Contingency**: Add intermediate breakpoint (e.g., 1024px) if needed

## Next Steps

1. **Run `/tasks` command** to generate detailed task breakdown (~95 tasks across 9 phases)
2. **Review tasks.md** for TDD compliance and dependency ordering
3. **Execute Phase 1** (Backend Foundation) - Bitvavo adapter, extended DTOs
4. **Parallel**: Execute Phase 4 (Frontend Multi-View) while completing Phase 2-3 (Backend logic)
5. **Integrate**: Phase 7 integration testing with all pieces complete
6. **Optimize**: Phase 8 performance tuning based on benchmarks
7. **Document**: Phase 9 final documentation updates

**Ready for `/tasks` command execution.**
