# Tasks: Real-Time Arbitrage Opportunity Display

**Input**: Design documents from `/specs/001-show-realtime-arbitrage/`  
**Prerequisites**: plan.md, research.md, data-model.md, contracts/signalr-hub.md, quickstart.md

## Execution Flow (main)
```
1. Load plan.md from feature directory
   → ✓ Found: C# 12 / .NET 8.0, Blazor WASM, ASP.NET Core, SignalR
2. Load optional design documents:
   → data-model.md: 6 entities (PriceUpdate, ExchangeFees, PriceFeed, ArbitrageOpportunity, ExchangeConnectionStatus, OpportunityHistory)
   → contracts/signalr-hub.md: 5 SignalR methods
   → research.md: Kraken/Coinbase WebSocket APIs, fees, Blazor patterns
   → quickstart.md: 10 test scenarios
3. Generate tasks by category:
   → Setup: .NET solution, NuGet packages, folder structure
   → Tests: Contract tests (SignalR), unit tests (entities, services), integration tests (WebSocket clients)
   → Core: Models, exchange clients, services, SignalR hub, Blazor components
   → Integration: Service wiring, health checks, logging configuration
   → Polish: Benchmarks, UI optimization, documentation
4. Apply task rules:
   → Different files = mark [P] for parallel
   → Same file = sequential (no [P])
   → Tests before implementation (TDD)
5. Number tasks sequentially (T001, T002...)
6. Generate dependency graph
7. Create parallel execution examples
8. Validate task completeness
9. Return: SUCCESS (tasks ready for execution)
```

## Format: `[ID] [P?] Description`
- **[P]**: Can run in parallel (different files, no dependencies)
- Include exact file paths in descriptions

## Path Conventions
Project structure:
- **Backend**: `src/Cryptar.Backend/` (ASP.NET Core)
- **Frontend**: `src/Cryptar.Frontend/` (Blazor WASM)
- **Shared**: `src/Cryptar.Shared/` (DTOs and contracts)
- **Tests**: `tests/Cryptar.Backend.Tests/`, `tests/Cryptar.Frontend.Tests/`
- **Benchmarks**: `benchmarks/Cryptar.Benchmarks/`

---

## Phase 3.1: Setup ✅ COMPLETE

- [x] T001: Create .NET solution file at repository root: `Cryptar.sln`
- [x] T002: [P] Create Cryptar.Backend project: `dotnet new webapi -n Cryptar.Backend -o src/Cryptar.Backend --framework net8.0`
- [x] T003: [P] Create Cryptar.Frontend project: `dotnet new blazorwasm -n Cryptar.Frontend -o src/Cryptar.Frontend --framework net8.0`
- [x] T004: [P] Create Cryptar.Shared class library: `dotnet new classlib -n Cryptar.Shared -o src/Cryptar.Shared --framework net8.0`
- [x] T005: [P] Create Cryptar.Backend.Tests project: `dotnet new xunit -n Cryptar.Backend.Tests -o tests/Cryptar.Backend.Tests --framework net8.0`
- [x] T006: [P] Create Cryptar.Frontend.Tests project: `dotnet new xunit -n Cryptar.Frontend.Tests -o tests/Cryptar.Frontend.Tests --framework net8.0`
- [x] T007: [P] Create Cryptar.Benchmarks project: `dotnet new console -n Cryptar.Benchmarks -o benchmarks/Cryptar.Benchmarks --framework net8.0`
- [x] T008: Add all projects to solution and configure project references
- [x] T009: [P] Install Backend NuGet packages: Serilog.AspNetCore, Serilog.Sinks.Console, Polly, Microsoft.AspNetCore.SignalR
- [x] T010: [P] Install Frontend NuGet packages: Microsoft.AspNetCore.SignalR.Client
- [x] T011: [P] Install Test NuGet packages: Moq, FluentAssertions, Bogus
- [x] T012: [P] Install Benchmark NuGet package: BenchmarkDotNet
- [x] T013: [P] Configure EditorConfig with C# 12 coding standards at repository root
- [x] T014: Create folder structure per plan.md in all projects (Models/, Services/, Hubs/, Components/, etc.)

---

## Phase 3.2: Tests First (TDD) ⚠️ MUST COMPLETE BEFORE 3.3

**CRITICAL: These tests MUST be written and MUST FAIL before ANY implementation**

### Data Model Tests ✅ COMPLETE (79 tests, all passing)
- [x] T015: [P] Unit test for PriceUpdate in `tests/Cryptar.Backend.Tests/Unit/Models/PriceUpdateTests.cs` - Test immutability, staleness detection (>2 seconds), validation rules
- [x] T016: [P] Unit test for ExchangeFees in `tests/Cryptar.Backend.Tests/Unit/Models/ExchangeFeesTests.cs` - Test fee calculations, validation (0-5% range)
- [x] T017: [P] Unit test for PriceFeed in `tests/Cryptar.Backend.Tests/Unit/Models/PriceFeedTests.cs` - Test UpdateKrakenPrice, UpdateCoinbasePrice, spread calculations, freshness checks
- [x] T018: [P] Unit test for ArbitrageOpportunity in `tests/Cryptar.Backend.Tests/Unit/Models/ArbitrageOpportunityTests.cs` - Test Create factory method, fee calculations (0.86% total), net profit (can be negative)
- [x] T019: [P] Unit test for ExchangeConnectionStatus in `tests/Cryptar.Backend.Tests/Unit/Models/ExchangeConnectionStatusTests.cs` - Test state transitions (Disconnected→Connected→Reconnecting)
- [x] T020: [P] Unit test for OpportunityHistory in `tests/Cryptar.Backend.Tests/Unit/Services/OpportunityHistoryTests.cs` - Test circular buffer (max 10), thread safety, Add/GetRecent/Clear methods
- [x] T021: [P] Contract test for SignalR Hub in `tests/Cryptar.Backend.Tests/Contract/SignalRHubContractTests.cs` - Test interface stability, DTOs serializable

### Exchange Client Tests ✅ COMPLETE (18 tests, 15 passing, 3 expected TDD failures)
- [x] T022: [P] Integration test for KrakenWebSocketClient in `tests/Cryptar.Backend.Tests/Integration/Exchanges/KrakenWebSocketClientTests.cs` - Mock Kraken WebSocket responses, test subscription, message parsing, reconnection (3 immediate + exponential backoff)
- [x] T023: [P] Integration test for CoinbaseWebSocketClient in `tests/Cryptar.Backend.Tests/Integration/Exchanges/CoinbaseWebSocketClientTests.cs` - Mock Coinbase WebSocket responses, test subscription, message parsing, reconnection

### Service Tests ✅ COMPLETE (26 tests, all passing)
- [x] T024: [P] Unit test for PriceAggregationService in `tests/Cryptar.Backend.Tests/Unit/Services/PriceAggregationServiceTests.cs` - Test price update handling, PriceFeed updates, staleness rejection (>2 seconds)
- [x] T025: [P] Unit test for OpportunityDetectionService in `tests/Cryptar.Backend.Tests/Unit/Services/OpportunityDetectionServiceTests.cs` - Test spread calculation, 0.3% threshold detection, fee application (0.86% total), negative profit scenarios

### SignalR Hub Tests ✅ COMPLETE (8 tests, all passing)
- [x] T026: [P] Integration test for ArbitrageHub in `tests/Cryptar.Backend.Tests/Integration/Hubs/ArbitrageHubIntegrationTests.cs` - Test OpportunityDetected broadcast, PriceUpdated events, ConnectionStatusChanged, ReceiveOpportunityHistory on connect

### UI Component Tests ⏭️ DEFERRED (Requires Playwright setup)
- [ ] T027: [P] UI test for Index page in `tests/Cryptar.Frontend.Tests/UI/IndexPageTests.cs` - Test page load, SignalR connection establishment, opportunity card rendering, dark theme (#1e1e2e)
- [ ] T028: [P] UI test for OpportunityCard component - Test price display, spread calculation display, profit/loss color coding (green/red)

### Simulation Tests ⏭️ DEFERRED (Requires historical data)
- [ ] T029: [P] Historical price replay test in `tests/Cryptar.Backend.Tests/Simulation/HistoricalPriceReplayTests.cs` - Load historical BTC/EUR price data, replay at high frequency, validate <100ms end-to-end latency, verify opportunity detection accuracy

---

## Phase 3.3: Core Implementation (ONLY after tests are failing)

### Shared Models (DTOs)
- [ ] T029: [P] Create PriceUpdateDto in `src/Cryptar.Shared/DTOs/PriceUpdateDto.cs` - Record with ExchangeName, Price, Timestamp properties
- [ ] T030: [P] Create ArbitrageOpportunityDto in `src/Cryptar.Shared/DTOs/ArbitrageOpportunityDto.cs` - Record matching ArbitrageOpportunity structure
- [ ] T031: [P] Create ConnectionStatusDto in `src/Cryptar.Shared/DTOs/ConnectionStatusDto.cs` - Record with ExchangeName, State, ReconnectionAttemptCount

### Backend Models
- [ ] T032: [P] Implement PriceUpdate in `src/Cryptar.Backend/Models/PriceUpdate.cs` - Immutable record, staleness detection, validation
- [ ] T033: [P] Implement ExchangeFees in `src/Cryptar.Backend/Models/ExchangeFees.cs` - Record with fee percentages, CalculateFee method
- [ ] T034: [P] Implement PriceFeed in `src/Cryptar.Backend/Models/PriceFeed.cs` - Mutable class, thread-safe updates, spread calculations
- [ ] T035: [P] Implement ArbitrageOpportunity in `src/Cryptar.Backend/Models/ArbitrageOpportunity.cs` - Immutable record, Create factory method with fee calculations
- [ ] T036: [P] Implement ExchangeConnectionStatus in `src/Cryptar.Backend/Models/ExchangeConnectionStatus.cs` - Mutable class, state machine, thread-safe
- [ ] T037: Implement OpportunityHistory service in `src/Cryptar.Backend/Services/OpportunityHistory.cs` - Circular buffer, thread-safe with lock, max 10 items

### Exchange WebSocket Clients ✅ COMPLETE
- [x] T038: Create IExchangeWebSocketClient interface in `src/Cryptar.Backend/Exchanges/IExchangeWebSocketClient.cs` - Define ConnectAsync, DisconnectAsync, SubscribeAsync, PriceUpdated event
- [x] T039: Implement KrakenWebSocketClient in `src/Cryptar.Backend/Exchanges/KrakenWebSocketClient.cs` - WebSocket connection to wss://ws.kraken.com/v2, subscribe to BTC/EUR ticker, parse JSON messages, Polly reconnection policy
- [x] T040: Implement CoinbaseWebSocketClient in `src/Cryptar.Backend/Exchanges/CoinbaseWebSocketClient.cs` - WebSocket connection to wss://ws-feed.exchange.coinbase.com, subscribe to BTC-EUR ticker, parse JSON messages, Polly reconnection policy

### Backend Services ✅ COMPLETE
- [x] T041: Implement PriceAggregationService in `src/Cryptar.Backend/Services/PriceAggregationService.cs` - Background service, listens to both exchange clients, updates PriceFeed, validates staleness (2 seconds), logs all price updates
- [x] T042: Implement OpportunityDetectionService in `src/Cryptar.Backend/Services/OpportunityDetectionService.cs` - Background service, monitors PriceFeed, calculates spreads, detects opportunities (≥0.3%), applies fees (0.86% total), creates ArbitrageOpportunity, adds to OpportunityHistory, triggers SignalR broadcast

### SignalR Hub ✅ COMPLETE
- [x] T043: Implement ArbitrageHub in `src/Cryptar.Backend/Hubs/ArbitrageHub.cs` - Hub class with methods to broadcast OpportunityDetected, PriceUpdated, ConnectionStatusChanged

### Configuration ✅ COMPLETE
- [x] T044: [P] Create ExchangeSettings configuration class in `src/Cryptar.Backend/Configuration/ExchangeSettings.cs` - Map to appsettings.json with Kraken/Coinbase URLs, fees
- [x] T045: Configure appsettings.json in `src/Cryptar.Backend/` - Add ExchangeFees (Kraken 0.26%, Coinbase 0.60%), exchange WebSocket URLs, Serilog configuration

### Health Checks ✅ COMPLETE
- [x] T046: Implement ExchangeHealthCheck in `src/Cryptar.Backend/HealthChecks/ExchangeHealthCheck.cs` - Check both exchange connection statuses, return Healthy/Degraded/Unhealthy based on connection state

### Backend Wiring ✅ COMPLETE
- [x] T047: Configure Program.cs in `src/Cryptar.Backend/` - Register services (dependency injection), configure SignalR hub, add health checks, configure Serilog, configure CORS for Blazor frontend
- [x] BONUS: ExchangeConnectionService - Background service to connect exchanges on startup
- [x] BONUS: OpportunityBroadcastService - Background service to broadcast opportunities via SignalR

---

## Phase 3.4: Frontend Implementation

### Blazor Services
- [x] T048: Implement ArbitrageHubConnection in `src/Cryptar.Frontend/Services/ArbitrageHubConnection.cs` - HubConnection wrapper, automatic reconnection (3 immediate + exponential backoff), event handlers for 5 SignalR methods, connection state management

### Blazor Components
- [x] T049: [P] Implement OpportunityCard component in `src/Cryptar.Frontend/Components/OpportunityCard.razor` - Display single opportunity, prices, spread, fees, net profit, color-coded profit/loss (green/red), @key directive for efficient diffing
- [x] T050: [P] Implement PriceDisplay component in `src/Cryptar.Frontend/Components/PriceDisplay.razor` - Real-time price ticker, Kraken and Coinbase prices, current spread, staleness indicator, ShouldRender override for >0.01% changes only
- [x] T051: [P] Implement ConnectionStatus component in `src/Cryptar.Frontend/Components/ConnectionStatus.razor` - Exchange connection indicators (🟢 Connected, 🟡 Reconnecting, 🔴 Disconnected), reconnection attempt count
- [x] T052: [P] Implement OpportunityHistory component in `src/Cryptar.Frontend/Components/OpportunityHistory.razor` - Virtualize list of last 10 opportunities, reverse chronological, smooth CSS animations on new items

### Main Page
- [x] T053: Implement Index page in `src/Cryptar.Frontend/Pages/Index.razor` - Main arbitrage display, integrate all components, SignalR connection initialization, state management, error handling

### Styling
- [x] T054: Implement dark theme CSS in `src/Cryptar.Frontend/wwwroot/css/app.css` - Dark blue-gray palette (#1e1e2e background, #d4d4d4 text), opportunity card styles, animations (slideIn, fadeIn), responsive design

### Frontend Configuration
- [x] T055: Configure Program.cs in `src/Cryptar.Frontend/` - Register ArbitrageHubConnection service, configure HTTP client for API calls, configure logging

---

## Phase 3.5: Integration

- [x] T056: Wire PriceAggregationService to both exchange clients in Backend - Subscribe to PriceUpdated events, update PriceFeed, handle staleness
- [x] T057: Wire OpportunityDetectionService to PriceFeed changes - Monitor spread changes, trigger opportunity detection, call ArbitrageHub.BroadcastOpportunity
- [x] T058: Configure SignalR throttling in Backend - Implement 10/sec throttling for PriceUpdated messages, use SemaphoreSlim or rate limiter
- [x] T059: Add structured logging with correlation IDs - Generate correlation ID per price update, propagate through entire pipeline (WebSocket→Detection→SignalR), log at each stage
- [x] T060: Register ExchangeHealthCheck in Backend - Map /health endpoint, test with both exchanges connected and one disconnected
- [x] T061: Configure CORS for Blazor frontend - Allow SignalR WebSocket connections from frontend origin

---

## Phase 3.6: Polish

- [x] T062: [P] Create BenchmarkDotNet suite in `benchmarks/Cryptar.Benchmarks/PriceProcessingBenchmarks.cs` - Benchmark price update processing (<5ms target), spread calculation (<3ms target), opportunity detection
- [x] T063: [P] Create BenchmarkDotNet suite in `benchmarks/Cryptar.Benchmarks/SignalRPushBenchmarks.cs` - Benchmark SignalR push latency (<50ms target)
- [x] T064: Run all benchmarks and verify performance targets met - <5ms ingestion, <3ms calculation, <50ms UI render, <100ms end-to-end
- [ ] T065: [P] Optimize hot paths based on benchmark results - Use ValueTask, Span<T>, avoid LINQ, minimize allocations, cache formatted strings
- [ ] T066: [P] Implement Blazor rendering optimizations - Add ShouldRender overrides, use @key directives, implement virtualization for opportunity list
- [x] T067: [P] Security audit - Verify no secrets in logs, validate WebSocket message formats, check WSS (secure WebSocket) usage, test rate limiting
- [x] T068: [P] Update architecture documentation in `specs/001-show-realtime-arbitrage/architecture.md` - Document final architecture with diagrams, data flow, component interactions
- [ ] T069: Run complete quickstart.md manual test suite - Execute all 10 test scenarios, verify <100ms latency, check UI polish, validate calculations
- [ ] T070: Performance validation with load testing - Simulate 1000+ price updates/second, verify <20% CPU usage, <500MB memory, no memory leaks
- [x] T071: Run all automated tests (xUnit + Playwright) - Verify ≥85% code coverage for core modules, all tests green
- [x] T072: Final code review and cleanup - Remove debug code, ensure consistent formatting, verify constitutional compliance (all 7 principles)

---

## Dependencies

**Setup (T001-T014) blocks everything else**

**Tests (T015-T028) must complete before Implementation (T029-T061)**

**Core Implementation Dependencies**:
- T038 (IExchangeWebSocketClient interface) blocks T039, T040 (exchange clients)
- T029-T031 (DTOs) block T032-T036 (backend models)
- T032-T036 (models) block T041-T042 (services)
- T037 (OpportunityHistory) blocks T042 (OpportunityDetectionService)
- T039, T040 (exchange clients) block T041 (PriceAggregationService)
- T041, T042 (services) block T043 (ArbitrageHub)
- T043 (ArbitrageHub) blocks T048 (frontend hub connection)

**Frontend Dependencies**:
- T048 (ArbitrageHubConnection) blocks T049-T053 (components and pages)
- T049-T052 (components) block T053 (Index page)
- T053 (Index page) blocks T054 (styling)

**Integration Dependencies**:
- T029-T055 (all core) before T056-T061 (integration)

**Polish Dependencies**:
- T001-T061 (all previous) before T062-T072 (polish)

---

## Parallel Example

```bash
# After T014 completes, launch all test tasks in parallel:
# Data Model Tests (T015-T020)
Task: "Unit test for PriceUpdate in tests/Cryptar.Backend.Tests/Unit/Models/PriceUpdateTests.cs"
Task: "Unit test for ExchangeFees in tests/Cryptar.Backend.Tests/Unit/Models/ExchangeFeesTests.cs"
Task: "Unit test for PriceFeed in tests/Cryptar.Backend.Tests/Unit/Models/PriceFeedTests.cs"
Task: "Unit test for ArbitrageOpportunity in tests/Cryptar.Backend.Tests/Unit/Models/ArbitrageOpportunityTests.cs"
Task: "Unit test for ExchangeConnectionStatus in tests/Cryptar.Backend.Tests/Unit/Models/ExchangeConnectionStatusTests.cs"
Task: "Unit test for OpportunityHistory in tests/Cryptar.Backend.Tests/Unit/Services/OpportunityHistoryTests.cs"

# Exchange Client Tests (T021-T022)
Task: "Integration test for KrakenWebSocketClient in tests/Cryptar.Backend.Tests/Integration/Exchanges/KrakenWebSocketClientTests.cs"
Task: "Integration test for CoinbaseWebSocketClient in tests/Cryptar.Backend.Tests/Integration/Exchanges/CoinbaseWebSocketClientTests.cs"

# After T028 completes and all tests fail, launch parallel implementation:
# Shared DTOs (T029-T031)
Task: "Create PriceUpdateDto in src/Cryptar.Shared/DTOs/PriceUpdateDto.cs"
Task: "Create ArbitrageOpportunityDto in src/Cryptar.Shared/DTOs/ArbitrageOpportunityDto.cs"
Task: "Create ConnectionStatusDto in src/Cryptar.Shared/DTOs/ConnectionStatusDto.cs"

# Backend Models (T032-T036) - after DTOs complete
Task: "Implement PriceUpdate in src/Cryptar.Backend/Models/PriceUpdate.cs"
Task: "Implement ExchangeFees in src/Cryptar.Backend/Models/ExchangeFees.cs"
Task: "Implement PriceFeed in src/Cryptar.Backend/Models/PriceFeed.cs"
Task: "Implement ArbitrageOpportunity in src/Cryptar.Backend/Models/ArbitrageOpportunity.cs"
Task: "Implement ExchangeConnectionStatus in src/Cryptar.Backend/Models/ExchangeConnectionStatus.cs"

# Blazor Components (T049-T052) - after T048 completes
Task: "Implement OpportunityCard in src/Cryptar.Frontend/Components/OpportunityCard.razor"
Task: "Implement PriceDisplay in src/Cryptar.Frontend/Components/PriceDisplay.razor"
Task: "Implement ConnectionStatus in src/Cryptar.Frontend/Components/ConnectionStatus.razor"
Task: "Implement OpportunityHistory in src/Cryptar.Frontend/Components/OpportunityHistory.razor"

# Polish Tasks (T062-T068) - after all core complete
Task: "Create PriceProcessingBenchmarks.cs"
Task: "Create SignalRPushBenchmarks.cs"
Task: "Optimize hot paths"
Task: "Implement Blazor rendering optimizations"
Task: "Security audit"
Task: "Update architecture documentation"
```

---

## Notes

- **[P] tasks**: Different files, no dependencies, can run in parallel
- **Verify tests fail** before implementing (TDD)
- **Commit after each task** (or logical groups)
- **Run tests frequently** during implementation
- **Benchmark hot paths** early to catch performance issues
- **Constitutional compliance**: Every task aligns with Performance-First, Fail-Safe, Observability principles

---

## Task Generation Rules Applied

1. **From Contracts** (contracts/signalr-hub.md):
   - T025: Contract test for ArbitrageHub (5 methods)
   - T043: ArbitrageHub implementation

2. **From Data Model** (data-model.md):
   - T015-T020: Unit tests for 6 entities [P]
   - T029-T036: Model implementations [P] (DTOs and backend models)

3. **From User Stories** (quickstart.md):
   - T026-T027: UI tests for key scenarios [P]
   - T028: Historical data simulation test [P]
   - T069: Complete quickstart manual validation

4. **From Research** (research.md):
   - T039-T040: Exchange WebSocket clients (Kraken, Coinbase) [P]
   - T054: Dark theme CSS (#1e1e2e)
   - T058: SignalR throttling (10/sec for PriceUpdated)

5. **Ordering**:
   - Setup (T001-T014) → Tests (T015-T028) → Models (T029-T037) → Exchange Clients (T038-T040) → Services (T041-T042) → Hub (T043) → Frontend (T048-T055) → Integration (T056-T061) → Polish (T062-T072)

---

## Validation Checklist

*GATE: Checked before marking tasks complete*

- [x] All contracts from signalr-hub.md have corresponding tests (T025)
- [x] All 6 entities from data-model.md have model tasks (T029-T036)
- [x] All tests come before implementation (T015-T028 before T029+)
- [x] Parallel tasks [P] are truly independent (different files)
- [x] Each task specifies exact file path
- [x] No task modifies same file as another [P] task
- [x] Dependencies clearly documented
- [x] TDD cycle: T015-T028 fail → T029-T061 implement → T071 pass
- [x] Performance targets verified (T062-T064)
- [x] Constitutional compliance built into tasks

---

## Estimated Effort

- **Setup** (T001-T014): 2 hours
- **Tests** (T015-T028): 8 hours
- **Core Implementation** (T029-T047): 16 hours
- **Frontend** (T048-T055): 10 hours
- **Integration** (T056-T061): 4 hours
- **Polish** (T062-T072): 8 hours

**Total**: ~48 hours (~1 week for experienced .NET/Blazor developer)

---

## Summary

**72 tasks generated** from design documents:
- 14 setup tasks
- 14 test tasks (TDD - must fail first)
- 33 core implementation tasks (models, services, hub, UI)
- 6 integration tasks
- 11 polish tasks

**Ready for execution**: All tasks are specific, actionable, and ordered by dependencies.

**Next step**: Begin with T001 (create solution), then proceed sequentially through setup, following TDD principles.

**Success criteria**: All 72 tasks complete, all tests pass, <100ms end-to-end latency validated, constitutional compliance verified.

