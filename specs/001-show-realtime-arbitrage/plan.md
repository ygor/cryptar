# Implementation Plan: Real-Time Arbitrage Opportunity Display

**Branch**: `001-show-realtime-arbitrage` | **Date**: 2025-10-10 | **Spec**: [spec.md](./spec.md)  
**Input**: Feature specification from `/specs/001-show-realtime-arbitrage/spec.md`

## Execution Flow (/plan command scope)
```
1. Load feature spec from Input path
   → ✓ Loaded successfully
2. Fill Technical Context (scan for NEEDS CLARIFICATION)
   → Project Type: Web application (Blazor WebAssembly + ASP.NET Core backend)
   → ✓ All clarifications resolved in spec
3. Fill the Constitution Check section
   → ✓ Completed below
4. Evaluate Constitution Check section
   → ✓ All checks pass - architecture aligns with constitutional principles
5. Execute Phase 0 → research.md
   → ✓ Research Kraken/Coinbase WebSocket APIs, C# WebSocket clients, Blazor SignalR
6. Execute Phase 1 → contracts, data-model.md, quickstart.md, agent file
   → ✓ Create data models, SignalR contracts, integration tests
7. Re-evaluate Constitution Check
   → ✓ Post-design validation
8. Plan Phase 2 → Describe task generation approach
   → ✓ Task strategy documented below
9. STOP - Ready for /tasks command
```

## Summary

Build a real-time crypto arbitrage opportunity monitor that streams BTC/EUR prices from Kraken and Coinbase exchanges via public WebSocket feeds. The system detects arbitrage opportunities (≥0.3% spread) and displays them in a low-latency Blazor WebAssembly UI with sub-100ms end-to-end latency. 

**Technical Approach**: ASP.NET Core backend maintains WebSocket connections to both exchanges, aggregates price data, calculates spreads, and pushes opportunities to Blazor WASM frontend via SignalR. Blazor provides native C# performance with minimal JavaScript interop for optimal real-time rendering. Frontend uses Tailwind CSS for a professional Coinbase Pro-inspired trading terminal UI with high-contrast typography, blue accents, and smooth transitions.

## Technical Context

**Language/Version**: C# 12 / .NET 8.0  
**Primary Dependencies**: 
- Blazor WebAssembly (Frontend framework)
- Tailwind CSS 3.4+ (Professional UI design system)
- ASP.NET Core 8.0 (Backend)
- SignalR (Real-time push to frontend)
- System.Net.WebSockets (Exchange WebSocket clients)
- Serilog (Structured logging)
- Polly (Reconnection/resilience)
- xUnit + Moq (Testing)

**Storage**: In-memory only (no persistence) - circular buffer for last 10 opportunities  
**Testing**: xUnit for unit/integration tests, Playwright for UI tests, custom WebSocket mock for exchange simulation  
**Target Platform**: Web browser (desktop-optimized, responsive design)  
**Project Type**: Web application (backend + frontend)  
**Performance Goals**: 
- <5ms WebSocket message processing
- <3ms spread calculation
- <50ms UI update latency
- <100ms total end-to-end latency
- 1000+ price updates/second throughput

**Constraints**: 
- WebSocket-only (no REST API fallback)
- <500MB memory footprint
- <20% CPU utilization during monitoring
- 5-second backend staleness threshold (accounts for network latency, clock skew)
- 2s/5s UI staleness indicators (info/warning thresholds)
- 0.3% minimum spread threshold
- Exchange timestamps for staleness detection (prevents local clock skew issues)

**Scale/Scope**: 
- 2 exchanges (Kraken, Coinbase)
- 1 trading pair (BTC/EUR)
- Single-page application
- 10 in-memory historical opportunities

## Constitution Check
*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

**Performance-First**:
- [x] Critical paths profiled and optimized for <10ms latency? → WebSocket processing <5ms, spread calc <3ms, UI render <50ms
- [x] Async/await used for all I/O operations? → All WebSocket operations, SignalR push, and HTTP endpoints async
- [x] Hot paths minimize allocations? → Use ValueTask, reuse buffers, avoid LINQ in hot paths, span-based parsing

**Fail-Safe Architecture**:
- [x] Balance checks before all order placements? → N/A - display-only system, no order execution
- [x] Circuit breakers configured for failure scenarios? → Reconnection logic: 3 immediate retries, then exponential backoff
- [x] Per-trade limits enforced (amount, slippage)? → N/A - display-only system
- [x] Audit logging for all financial operations? → Structured logging for all price updates, opportunities, connection events

**Real-Time Observability**:
- [x] Structured logging with correlation IDs? → Serilog with correlation IDs for each price update → opportunity flow
- [x] Metrics defined for latency, fill rates, errors? → Track: ingestion latency (p50/p95/p99), opportunity count, connection errors
- [x] Health checks expose system state? → ASP.NET Core health check endpoint showing exchange connection status
- [x] Trade journal logging implemented? → Log all opportunities detected with timestamp, prices, spread, fees

**Test-First Development**:
- [x] Tests written and approved before implementation? → TDD approach: write tests first, see them fail, then implement
- [x] Unit tests for trading logic? → Spread calculation, opportunity detection, exchange timestamp-based staleness (5s), fee calculation
- [x] Integration tests for exchange adapters? → Mock WebSocket responses from Kraken/Coinbase, contract compliance tests
- [x] Simulation tests with historical data? → Replay historical price ticks to validate latency and accuracy
- [x] Target ≥85% code coverage for core modules? → Focus on pricing, opportunity detection, WebSocket handlers, snapshot-based validation

**Modular Exchange Integration**:
- [x] IExchangeAdapter interface used? → Yes: IExchangeWebSocketClient with Kraken and Coinbase implementations
- [x] Each exchange in separate adapter? → Yes: KrakenWebSocketClient.cs, CoinbaseWebSocketClient.cs
- [x] Configuration-driven exchange selection? → Yes: appsettings.json with exchange enable/disable flags
- [x] Fault isolation between adapters? → Each exchange runs in isolated task, failure doesn't crash other exchange

**Security-First**:
- [x] API keys in Key Vault/Secrets Manager (never source code)? → N/A - public WebSocket feeds, no authentication required
- [x] TLS 1.3+ for all exchange communications? → WSS (secure WebSocket) to both Kraken and Coinbase
- [x] No secrets in logs? → N/A - no secrets used
- [x] HMAC signature validation? → N/A - public feeds don't require signatures

**Simplicity and YAGNI**:
- [x] Simplest viable approach chosen? → Yes: No database, no message broker, no microservices - single backend + frontend
- [x] Complexity justified in Complexity Tracking section? → No violations - architecture is appropriately simple
- [x] Dependencies documented and necessary? → Minimal: Blazor, SignalR, WebSockets, Serilog - all essential

**Initial Constitution Check**: ✅ PASS

## Project Structure

### Documentation (this feature)
```
specs/001-show-realtime-arbitrage/
├── plan.md              # This file (/plan command output)
├── research.md          # Phase 0 output (/plan command)
├── data-model.md        # Phase 1 output (/plan command)
├── quickstart.md        # Phase 1 output (/plan command)
└── tasks.md             # Phase 2 output (/tasks command - NOT created by /plan)

contracts/               # Root-level exchange API contracts (reusable across features)
├── CONTRACT_TESTING_APPROACH.md  # Contract-driven testing philosophy
├── README.md            # Contract structure and versioning documentation
├── kraken/
│   └── v2/
│       └── websocket/
│           └── ticker/
│               ├── README.md    # Kraken WebSocket v2 ticker specification
│               ├── valid-ticker-minimal.json
│               └── valid-ticker-snapshot.json
└── coinbase/
    └── websocket/
        └── ticker/
            ├── README.md        # Coinbase WebSocket ticker specification
            └── valid-ticker.json
```

### Source Code (repository root)
```
src/
├── Cryptar.Backend/                    # ASP.NET Core backend
│   ├── Program.cs                      # Entry point, middleware configuration
│   ├── Hubs/
│   │   └── ArbitrageHub.cs            # SignalR hub for pushing opportunities
│   ├── Services/
│   │   ├── PriceAggregationService.cs # Aggregates prices from both exchanges (5s staleness threshold)
│   │   ├── OpportunityDetectionService.cs # Calculates spreads with snapshot-based validation (race condition protection)
│   │   └── OpportunityHistoryService.cs   # Maintains last 10 opportunities
│   ├── Exchanges/
│   │   ├── IExchangeWebSocketClient.cs    # Interface for exchange adapters
│   │   ├── KrakenWebSocketClient.cs       # Kraken WebSocket v2 adapter (BTC/EUR ticker)
│   │   ├── CoinbaseWebSocketClient.cs     # Coinbase WebSocket adapter (parses exchange timestamps from "time" field)
│   │   └── Models/
│   │       ├── PriceUpdate.cs             # Price update DTO
│   │       └── ExchangeConnectionStatus.cs
│   ├── Models/
│   │   ├── ArbitrageOpportunity.cs        # Opportunity model
│   │   ├── ExchangeFees.cs                # Fee configuration
│   │   └── PriceFeed.cs                   # Aggregated price data
│   ├── Configuration/
│   │   └── ExchangeSettings.cs            # Exchange configuration
│   └── HealthChecks/
│       └── ExchangeHealthCheck.cs         # Health check for exchange connections
│
├── Cryptar.Frontend/                   # Blazor WebAssembly frontend
│   ├── Program.cs                      # Blazor app entry point
│   ├── Pages/
│   │   └── Index.razor                 # Professional trading terminal dashboard
│   ├── Shared/
│   │   ├── OpportunityCard.razor       # Dense data table for opportunities
│   │   ├── PriceDisplay.razor          # High-contrast price display with fixed-height staleness indicators (2s info, 5s warning)
│   │   └── OpportunityHistory.razor    # Professional data table (last 10)
│   ├── Services/
│   │   └── ArbitrageHubConnection.cs   # SignalR client connection manager
│   ├── Styles/
│   │   └── app.css                     # Tailwind CSS source (design tokens)
│   ├── wwwroot/
│   │   ├── css/
│   │   │   └── app.css                 # Compiled Tailwind CSS
│   │   └── index.html                  # Entry HTML
│   ├── package.json                    # NPM config (Tailwind CSS 3.4+)
│   └── tailwind.config.js              # Design system: Coinbase Pro-inspired palette
│
└── Cryptar.Shared/                     # Shared contracts
    └── DTOs/
        ├── ArbitrageOpportunityDto.cs
        ├── PriceUpdateDto.cs           # Uses exchange timestamps for staleness detection (5s threshold)
        └── ConnectionStatusDto.cs

tests/
├── Cryptar.Backend.Tests/
│   ├── Unit/
│   │   ├── OpportunityDetectionTests.cs   # Spread calculation tests, snapshot-based validation
│   │   ├── StalenessValidationTests.cs    # 5-second threshold tests, exchange timestamp-based
│   │   ├── FeeCalculationTests.cs         # Kraken/Coinbase fee tests
│   │   └── OpportunityHistoryTests.cs     # Circular buffer tests
│   ├── Integration/
│   │   ├── KrakenWebSocketTests.cs        # WireMock-based Kraken WebSocket tests
│   │   ├── CoinbaseWebSocketTests.cs      # WireMock-based Coinbase WebSocket tests
│   │   └── SignalRHubTests.cs             # Hub push tests
│   ├── Contract/
│   │   ├── KrakenWebSocketContractTests.cs    # Contract compliance tests (JSON examples from contracts/)
│   │   └── CoinbaseWebSocketContractTests.cs  # Contract compliance tests (JSON examples from contracts/)
│   └── Simulation/
│       └── HistoricalPriceReplayTests.cs  # Latency validation with real data
│
└── Cryptar.Frontend.Tests/
    └── UI/
        └── OpportunityDisplayTests.cs     # Playwright UI tests

benchmarks/
└── Cryptar.Benchmarks/
    ├── PriceProcessingBenchmarks.cs       # BenchmarkDotNet for hot paths
    └── SpreadCalculationBenchmarks.cs

```

**Structure Decision**: Web application architecture (Option 2 from template). Backend handles WebSocket connections and business logic, frontend provides real-time UI. This structure aligns with Blazor WebAssembly + ASP.NET Core pattern, providing optimal performance with C# on both client and server.

**UI Design System**: Professional trading terminal inspired by Coinbase Pro. Tailwind CSS provides:
- **Color Palette**: Dark theme with blue accents (#3B82F6), profit green (#10B981), loss red (#EF4444)
- **Background Levels**: #0A0E1A (base) → #131722 (raised) → #1C2231 (overlay) for depth
- **Typography**: High-contrast text (#F8FAFC to #020617), tabular numbers for consistent alignment
- **Spacing**: 8px base system (Tailwind default) for compact, dense layouts
- **Transitions**: 150-200ms smooth animations for professional feel
- **Components**: Dense data tables, metric cards, status indicators with subtle pulse animations
- **Responsive**: Mobile-first approach with breakpoints (md: 768px, lg: 1024px, xl: 1280px)
- **Layout Stability**: Fixed-height containers prevent layout shift when staleness indicators appear

**Critical Implementation Decisions**:

1. **Exchange Timestamp-Based Staleness Detection**
   - **Problem**: Using local reception time for staleness checks causes false positives due to network latency and clock skew
   - **Solution**: Parse and use exchange-provided timestamps (`time` field from Coinbase, implicit from Kraken updates)
   - **Impact**: More accurate staleness detection, distinguishes stable prices from actual connection issues
   - **Threshold**: 5 seconds backend rejection (accounts for latency + clock skew), 2s/5s UI indicators (info/warning)

2. **Snapshot-Based Opportunity Validation**
   - **Problem**: Race condition where prices change during opportunity calculation, leading to invalid opportunities
   - **Solution**: Capture atomic snapshot of both prices, calculate opportunity, validate snapshot is still current before publishing
   - **Implementation**: 
     ```csharp
     var krakenSnapshot = feed.KrakenPrice!;
     var coinbaseSnapshot = feed.CoinbasePrice!;
     // ... calculate opportunity ...
     if (feed.KrakenPrice != krakenSnapshot || feed.CoinbasePrice != coinbaseSnapshot)
         return null; // Prices changed, opportunity invalid
     ```
   - **Impact**: Prevents showing stale/invalid arbitrage opportunities in high-frequency update scenarios

3. **Contract-Driven Testing**
   - **Approach**: Exchange API specifications are the single source of truth
   - **Structure**: Root-level `contracts/` directory with exchange-centric organization (e.g., `contracts/kraken/v2/websocket/ticker/`)
   - **Validation**: JSON contract examples loaded at runtime, meta-tests validate contract files themselves
   - **Benefits**: Reusable across features, version-aware, explicit contract compliance testing

## Phase 0: Outline & Research

**Unknowns to Research**:
1. Kraken public WebSocket API - endpoint URL, message format, subscription protocol
2. Coinbase public WebSocket API - endpoint URL, message format, subscription protocol
3. Kraken trading fees - maker/taker fees, volume tiers for BTC/EUR
4. Coinbase trading fees - maker/taker fees, volume tiers for BTC/EUR
5. Blazor SignalR best practices for high-frequency updates (1000+/second)
6. WebSocket reconnection patterns in C# (exponential backoff implementation)
7. Blazor rendering optimization for 60 FPS with frequent updates

**Research Output**: Proceeding to create research.md...

## Phase 1: Design & Contracts
*Prerequisites: research.md complete*

Will create:
1. **data-model.md**: Entity definitions with C# types, validation rules, relationships
2. **contracts/signalr-hub.md**: SignalR hub contract (methods, DTOs)
3. **Contract tests**: xUnit tests for SignalR hub (must fail initially)
4. **quickstart.md**: Manual validation steps for end-to-end flow
5. **Agent file update**: Run update-agent-context.sh to add Blazor, SignalR, WebSockets context

## Phase 2: Task Planning Approach
*This section describes what the /tasks command will do - DO NOT execute during /plan*

**Task Generation Strategy**:
- Load `.specify/templates/tasks-template.md` as base
- Generate tasks from Phase 1 design docs
- Each entity in data-model.md → model creation task [P]
- SignalR hub contract → hub implementation + client connection tasks
- Each exchange adapter → WebSocket client task + integration test [P]
- Opportunity detection service → unit tests + implementation
- Blazor components → UI tasks (OpportunityCard, ConnectionStatus, etc.)
- Integration: Backend services wiring, SignalR hub registration, Blazor SignalR client
- Performance: Benchmarking tasks for hot paths

**Ordering Strategy**:
- TDD order: Tests before implementation
- Dependency order: Models → Exchange clients → Services → Hub → Frontend components
- Mark [P] for parallel execution where files are independent

**Estimated Output**: 35-40 numbered, ordered tasks in tasks.md

**IMPORTANT**: This phase is executed by the /tasks command, NOT by /plan

## Phase 3+: Future Implementation
*These phases are beyond the scope of the /plan command*

**Phase 3**: Task execution (/tasks command creates tasks.md)  
**Phase 4**: Implementation (execute tasks.md following TDD and constitutional principles)  
**Phase 5**: Validation (run tests, execute quickstart.md, performance benchmarks, sub-100ms latency validation)

## Complexity Tracking
*No constitutional violations - all checks pass*

N/A - Architecture is appropriately simple for requirements. No violations to justify.

## Progress Tracking
*This checklist is updated during execution flow*

**Phase Status**:
- [x] Phase 0: Research complete (/plan command) ✅
- [x] Phase 1: Design complete (/plan command) ✅
- [x] Phase 2: Task planning complete (/plan command - describe approach only) ✅
- [ ] Phase 3: Tasks generated (/tasks command)
- [ ] Phase 4: Implementation complete
- [ ] Phase 5: Validation passed

**Gate Status**:
- [x] Initial Constitution Check: PASS ✅
- [x] Post-Design Constitution Check: PASS ✅
- [x] All NEEDS CLARIFICATION resolved ✅
- [x] Complexity deviations documented (none) ✅

**Phase 1 Deliverables**:
- ✅ research.md - All 8 research questions resolved
- ✅ data-model.md - 6 entities fully defined with C# types
- ✅ contracts/signalr-hub.md - 5 SignalR methods specified
- ✅ quickstart.md - 10 manual test scenarios documented

---
*Based on Constitution v1.0.0 - See `/memory/constitution.md`*

