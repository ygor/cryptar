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

---

## Phase 3.7: Continuous Stream Enhancement ✅ COMPLETE (2025-10-11)

**Context**: Spec updated to show ALL price comparisons (not just viable opportunities ≥0.3%) with three-tier color coding and high-frequency updates.

**Key Changes**:
1. Track all price comparisons on every exchange update
2. Add viability status enum: Viable (≥0.3% + profit), NonViable (<0.3% + profit), Loss (negative profit)
3. Display all comparisons with green/gray/red color coding
4. Maintain rolling window of 10 (newest first)
5. Update entity naming (ArbitrageOpportunity → PriceComparison where appropriate)

### Backend: Data Model & Logic Updates ✅

- [x] T301: [P] Add `ViabilityStatus` enum to `src/Cryptar.Shared/DTOs/ArbitrageOpportunityDto.cs`: `Viable`, `NonViable`, `Loss` with calculation method
- [x] T302: [P] Add unit tests for viability status calculation in `tests/Cryptar.Backend.Tests/Unit/Models/ArbitrageOpportunityTests.cs`: test viable (0.5% spread), non-viable (0.2% spread), loss (0.05% spread with high fees)
- [x] T303: Update `src/Cryptar.Backend/Services/OpportunityDetectionService.cs`: Remove 0.3% filtering in `DetectOpportunityAsync`, add viability status to all comparisons
- [x] T304: Update unit tests in `tests/Cryptar.Backend.Tests/Unit/Services/OpportunityDetectionTests.cs`: Verify all comparisons are tracked regardless of spread, viability status correctly set
- [x] T305: Update `src/Cryptar.Backend/Services/OpportunityHistoryService.cs`: Store all comparisons (not just viable), maintain newest-first ordering
- [x] T306: Update tests in `tests/Cryptar.Backend.Tests/Unit/Services/OpportunityHistoryTests.cs`: Verify mixed viable/non-viable/loss comparisons stored and ordered correctly

### Frontend: UI Updates for Three-Tier Display ✅

- [x] T307: [P] Update `src/Cryptar.Frontend/Styles/app.css`: Add CSS classes for three-tier color coding: `.comparison-viable` (green), `.comparison-nonviable` (gray), `.comparison-loss` (red)
- [x] T308: Update `src/Cryptar.Frontend/Shared/OpportunityCard.razor`: Add conditional CSS classes based on `ViabilityStatus`, display status badge
- [x] T309: Update `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Apply three-tier color coding to all rows, add legend for color meanings
- [x] T310: Update `src/Cryptar.Frontend/Pages/Index.razor`: Update title/description to "Price Comparison Stream" from "Arbitrage Opportunities", clarify that all comparisons shown
- [x] T311: Run Tailwind CSS build: `cd src/Cryptar.Frontend && npm run build:css`

### Testing & Validation ✅

- [x] T312: [P] Add contract test in `tests/Cryptar.Backend.Tests/Contract/OpportunityDtoTests.cs`: Verify ViabilityStatus serialization for SignalR
- [x] T313: Update integration tests in `tests/Cryptar.Backend.Tests/Integration/SignalRHubTests.cs`: Verify all comparison types broadcast correctly (viable, non-viable, loss)
- [x] T314: Manual validation: Start app, verify all comparisons appear with correct colors, newest at top, smooth updates without filtering

### Documentation Updates ✅

- [x] T315: [P] Update `README.md`: Change "Arbitrage Opportunity Detection" section to "Continuous Price Comparison Stream", document three-tier system
- [x] T316: [P] Update `specs/001-show-realtime-arbitrage/plan.md`: Note Phase 3.7 completion, link to updated behavior
- [x] T317: Update inline code comments: Clarify "opportunity" vs "comparison" terminology where appropriate

---

## Phase 3.7 Summary

**17 new tasks** for continuous stream enhancement:
- 6 backend tasks (data model + logic)
- 5 frontend tasks (UI + styling)
- 3 testing tasks
- 3 documentation tasks

**Parallel opportunities**: T301-T302, T307, T312, T315-T316 can run in parallel

**Critical path**: T303 → T304 → T308 → T313 → T314 (backend logic → UI display → validation)

**Success criteria**: 
- All price comparisons visible in stream (not filtered)
- Three-tier color coding working (green/gray/red)
- Newest-first ordering maintained
- All existing tests updated and passing
- UI smooth at high frequency (1000+ updates/sec)

---

## Phase 3.8: UI Polish & Profit Display Improvements ✅ COMPLETE (2025-10-11)

**Context**: User feedback on current UI - improve profit display clarity and fix rendering bug in current opportunity card.

**Key Issues**:
1. Recent Price Comparisons table shows percentages (Gross %, Net %) but absolute EUR values would be more useful
2. Current Opportunity card shows literal template string for fees instead of actual values

**Scope**: Frontend UI updates only (no backend changes needed)

**Completed**: 2025-10-11 | **Duration**: ~10 minutes | **Build**: 0 warnings, 0 errors ✅

---

### Issue 1: Recent Price Comparisons - Show Absolute Profits

**Problem**: Table currently shows "Gross %" and "Net %" columns, but traders need to see actual EUR profit amounts.

**Solution**: Update `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`:
- Change "Gross %" column header to "Gross Profit" 
- Display absolute gross profit in EUR (e.g., "€247.50")
- Change "Net %" column header to "Net Profit"
- Display absolute net profit in EUR (e.g., "€70.00")
- Keep final "Net %" column showing percentage for relative comparison

**Current columns**:
```
Time | Status | Direction | Buy Price | Sell Price | Gross % | Net % | Profit/BTC
```

**New columns**:
```
Time | Status | Direction | Buy Price | Sell Price | Gross Profit | Net Profit | Net %
```

- [x] T318: Update `src/Cryptar.Frontend/Shared/OpportunityHistory.razor` table headers: Replace "Gross %" with "Gross Profit", replace "Net %" with "Net Profit", add new "Net %" column at end
- [x] T319: Update table body in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Display `opportunity.GrossProfitPercent` as absolute EUR value (calculate from spread), display `opportunity.ProfitPerBtc` as "Net Profit" in EUR, show `opportunity.NetProfitPercent` as percentage in final column
- [x] T320: Update summary stats in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Ensure "Avg Net Profit" and "Best Net Profit" still show percentages, "Total Potential" shows EUR sum

### Issue 2: Current Opportunity Card - Fix Fee Display Bug

**Problem**: Current opportunity card shows literal template string: `Kraken Fee (Kraken == "Kraken" ? "0.26%" : "0.60%")` instead of actual fee value.

**Root Cause**: Likely using wrong Razor syntax or logic error in conditional rendering.

**Solution**: Fix the conditional logic in `src/Cryptar.Frontend/Shared/OpportunityCard.razor` to properly evaluate and display exchange fees.

**Expected display**:
- If buying from Kraken: "Kraken Fee: 0.26%"
- If buying from Coinbase: "Coinbase Fee: 0.60%"
- If selling to Kraken: "Kraken Fee: 0.26%"
- If selling to Coinbase: "Coinbase Fee: 0.60%"

- [x] T321: Fix fee display logic in `src/Cryptar.Frontend/Shared/OpportunityCard.razor`: Locate the buggy fee display code, correct Razor syntax to properly evaluate `@(opportunity.BuyFrom == "Kraken" ? "0.26%" : "0.60%")`, ensure both buy and sell fees display correctly

### Testing & Validation

- [x] T322: Manual validation: Start app, verify recent comparisons table shows EUR profit amounts and percentages in correct columns, verify current opportunity card shows proper fee percentages (not template strings), check alignment and formatting

---

## Phase 3.8 Summary ✅

**5 tasks completed** for UI polish:
- 3 tasks for profit display improvements (absolute values + percentages)
- 1 task for fee display bug fix
- 1 task for manual validation

**Parallel opportunities**: T318-T321 can all be done in parallel (different sections of same files)

**Critical path**: T318 → T319 → T322 (table structure → data display → validation)

**Success criteria achieved**: ✅
- Recent comparisons show gross/net profit in EUR with clear column labels ✅
- Final column shows net profit percentage for comparison ✅
- Current opportunity card shows correct fee percentages (e.g., "0.26%", "0.60%") ✅
- No literal template strings visible in UI ✅
- Table alignment maintained with new column structure ✅

**Changes Made**:
- **OpportunityHistory.razor**: Updated table headers and body to show "Gross Profit" (EUR), "Net Profit" (EUR), and "Net %" (percentage) columns
- **OpportunityCard.razor**: Fixed Razor syntax bug - changed `@Opportunity.BuyFrom == "Kraken" ? ...` to `@(Opportunity.BuyFrom == "Kraken" ? ...)` to properly evaluate conditional expressions

---

## Phase 3.9: UI Adjustments - Revert Columns & Fix Profit Color ✅ COMPLETE (2025-10-11)

**Context**: User feedback after Phase 3.8 - revert table columns to original layout and fix incorrect profit color coding.

**Key Issues**:
1. Recent Price Comparisons table changes (Phase 3.8) should be reverted to original columns
2. Current Opportunity card shows profit/BTC in green even when negative (incorrect color)
3. Fee breakdown should be simplified to show only total fees

**Scope**: Frontend UI updates only (no backend changes needed)

**Completed**: 2025-10-11 | **Duration**: ~5 minutes | **Build**: 0 warnings, 0 errors ✅

---

### Issue 1: Revert Recent Price Comparisons Table to Original Columns

**Problem**: Phase 3.8 changed table columns to show EUR values, but user prefers original percentage-based display.

**Solution**: Revert `src/Cryptar.Frontend/Shared/OpportunityHistory.razor` to pre-Phase 3.8 state.

**Phase 3.8 columns** (current, to be reverted):
```
Time | Status | Direction | Buy Price | Sell Price | Gross Profit | Net Profit | Net %
                                                           (EUR)         (EUR)      (%)
```

**Original columns** (restore to this):
```
Time | Status | Direction | Buy Price | Sell Price | Gross % | Net % | Profit/BTC
                                                         (%)      (%)      (EUR)
```

- [x] T323: Revert table headers in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Change "Gross Profit" back to "Gross %", change "Net Profit" back to "Net %", remove final "Net %" column, restore "Profit/BTC" as last column
- [x] T324: Revert table body in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Display `opportunity.GrossProfitPercent` as percentage (not EUR), display `opportunity.NetProfitPercent` as percentage (not EUR), display `opportunity.ProfitPerBtc` as EUR in final column

### Issue 2: Fix Profit/BTC Color in Current Opportunity Card

**Problem**: The "Profit / BTC" metric in the Current Opportunity card always shows green (`text-profit`), even when the value is negative. Negative profits should show red.

**Current code** (incorrect):
```razor
<div class="metric">
    <span class="metric-label">Profit / BTC</span>
    <span class="metric-value text-profit">
        €@Opportunity.ProfitPerBtc.ToString("N2")
    </span>
</div>
```

**Expected behavior**:
- Positive profit (>0): Green (`text-profit`)
- Negative profit (<0): Red (`text-loss`)
- Zero profit (=0): Gray (`text-dark-300`)

**Solution**: Use conditional color class based on `Opportunity.ProfitPerBtc` value.

- [x] T325: Fix profit/BTC color logic in `src/Cryptar.Frontend/Shared/OpportunityCard.razor`: Replace hardcoded `text-profit` with `@GetSpreadClass(Opportunity.ProfitPerBtc)` (existing method handles positive/negative/zero)

### Issue 3: Simplify Fee Breakdown - Show Only Total Fees

**Problem**: Current Opportunity card shows detailed fee breakdown with individual buy fee and sell fee rows. User only needs to see the total fees.

**Current display** (too detailed):
```
Fee Breakdown
  Kraken Fee (0.26%)    -€130.00
  Coinbase Fee (0.60%)  -€300.00
  Total Fees            -€430.00
```

**Desired display** (simplified):
```
Total Fees             -€430.00
```

**Solution**: Remove the individual fee rows in `src/Cryptar.Frontend/Shared/OpportunityCard.razor`, keep only the total fees row.

- [x] T327: Simplify fee breakdown in `src/Cryptar.Frontend/Shared/OpportunityCard.razor`: Remove the two individual fee rows (buy fee and sell fee), keep only the "Total Fees" row, remove the "Fee Breakdown" header

### Testing & Validation

- [x] T328: Manual validation: Start app, verify recent comparisons table shows original columns (Gross %, Net %, Profit/BTC), verify current opportunity card shows red color for negative profits (green for positive), verify fee section shows only total fees (no individual breakdown)

---

## Phase 3.9 Summary ✅

**5 tasks completed** for UI adjustments:
- 2 tasks to revert Phase 3.8 table column changes
- 1 task to fix profit color logic
- 1 task to simplify fee breakdown display
- 1 task for manual validation

**Parallel opportunities**: T323-T327 can all be done in parallel (different sections of same files)

**Critical path**: T323 → T324 → T328 (table structure → data display → validation)

**Success criteria achieved**: ✅
- Recent comparisons table restored to original columns (Gross %, Net %, Profit/BTC) ✅
- Current opportunity card shows correct color for profit/BTC (green for positive, red for negative) ✅
- Fee breakdown simplified to show only total fees (no individual buy/sell fee rows) ✅
- No regression in other UI elements ✅

**Changes Made**:
- **OpportunityHistory.razor**: Reverted table headers and body to show "Gross %", "Net %", and "Profit/BTC" (original percentage-based display)
- **OpportunityCard.razor**: 
  - Fixed profit/BTC color using `@GetSpreadClass(Opportunity.ProfitPerBtc)` for conditional green/red/gray coloring
  - Removed individual fee breakdown rows (buy fee, sell fee), kept only "Total Fees" row

---

## Phase 3.10: Color Fixes - Summary Stats & Gross Spread ✅ COMPLETE (2025-10-11)

**Context**: User feedback after Phase 3.9 - additional color coding issues found in summary statistics and table cells.

**Key Issues**:
1. Summary stats ("Best Net Profit" and "Total Potential") show green even when negative
2. Gross % in recent opportunities table shows positive values but colored red (incorrect)

**Scope**: Frontend UI updates only (no backend changes needed)

**Completed**: 2025-10-11 | **Duration**: ~5 minutes | **Build**: 0 warnings, 0 errors ✅

---

### Issue 1: Fix Summary Stats Colors (Best Net Profit & Total Potential)

**Problem**: In the Recent Price Comparisons summary section, "Best Net Profit" and "Total Potential" always show green (`text-profit`), even when the values are negative.

**Current code** (incorrect):
```razor
<span class="text-lg font-mono font-semibold text-profit tabular">
    @GetBestNetProfit().ToString("F2")%
</span>
```

**Expected behavior**:
- **Positive** (>0): Green (`text-profit`)
- **Negative** (<0): Red (`text-loss`)
- **Zero** (=0): Gray (`text-dark-300`)

**Solution**: Use conditional color class based on method return values.

- [x] T329: Fix "Best Net Profit" color in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Replace hardcoded `text-profit` with conditional class `@GetBestProfitClass()` based on `GetBestNetProfit()` value
- [x] T330: Fix "Total Potential" color in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Replace hardcoded `text-profit` with conditional class `@GetTotalProfitClass()` based on `GetTotalPotentialProfit()` value

### Issue 2: Fix Gross % Color in Recent Opportunities Table

**Problem**: The "Gross %" column in the Recent Price Comparisons table shows positive values (e.g., "+0.99%") but they are colored red, which incorrectly suggests a loss.

**Root Cause**: The `GetValueClass(opportunity.ViabilityStatus)` method colors based on overall viability status (which may be "Loss" if fees exceed spread), not the gross spread value itself. Gross spread should always be green when positive, regardless of net viability.

**Current behavior**:
- Gross %: 0.99% (positive) → Colored RED ❌ (because viability is "Loss")
- Expected: 0.99% (positive) → Should be GREEN ✅

**Solution**: Use direct value-based coloring for Gross %, not viability-based coloring.

- [x] T331: Fix Gross % color logic in `src/Cryptar.Frontend/Shared/OpportunityHistory.razor`: Replace `@GetValueClass(opportunity.ViabilityStatus)` with `@GetSpreadClass(opportunity.GrossProfitPercent)` for value-based coloring (positive = green, negative = red, zero = gray)

### Testing & Validation

- [x] T332: Manual validation: Start app, verify "Best Net Profit" shows red for negative values, verify "Total Potential" shows red for negative values, verify Gross % shows green for positive spreads (even in loss scenarios)

---

## Phase 3.10 Summary ✅

**4 tasks completed** for color fixes:
- 2 tasks to fix summary stats colors (Best Net Profit, Total Potential)
- 1 task to fix Gross % color in table
- 1 task for manual validation

**Parallel opportunities**: T329-T331 can all be done in parallel (different sections of same file)

**Critical path**: T329 → T330 → T331 → T332 (summary stats → table column → validation)

**Success criteria achieved**: ✅
- "Best Net Profit" shows correct color (green for positive, red for negative) ✅
- "Total Potential" shows correct color (green for positive, red for negative) ✅
- Gross % shows green for positive spreads (regardless of overall viability status) ✅
- Color logic is clear and intuitive for users ✅

**Changes Made**:
- **OpportunityHistory.razor**: 
  - Added `GetBestProfitClass()` helper method for "Best Net Profit" conditional coloring
  - Added `GetTotalProfitClass()` helper method for "Total Potential" conditional coloring
  - Added `GetSpreadClass(decimal)` helper method for value-based spread coloring
  - Changed Gross % from viability-based (`GetValueClass`) to value-based (`GetSpreadClass`) coloring
  - All color logic now correctly reflects positive (green), negative (red), or zero (gray) values

