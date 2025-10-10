# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`
**Prerequisites**: plan.md (required), research.md, data-model.md, contracts/

## Execution Flow (main)
```
1. Load plan.md from feature directory
   → If not found: ERROR "No implementation plan found"
   → Extract: tech stack, libraries, structure
2. Load optional design documents:
   → data-model.md: Extract entities → model tasks
   → contracts/: Each file → contract test task
   → research.md: Extract decisions → setup tasks
3. Generate tasks by category:
   → Setup: project init, dependencies, linting
   → Tests: contract tests, integration tests
   → Core: models, services, CLI commands
   → Integration: DB, middleware, logging
   → Polish: unit tests, performance, docs
4. Apply task rules:
   → Different files = mark [P] for parallel
   → Same file = sequential (no [P])
   → Tests before implementation (TDD)
5. Number tasks sequentially (T001, T002...)
6. Generate dependency graph
7. Create parallel execution examples
8. Validate task completeness:
   → All contracts have tests?
   → All entities have models?
   → All endpoints implemented?
9. Return: SUCCESS (tasks ready for execution)
```

## Format: `[ID] [P?] Description`
- **[P]**: Can run in parallel (different files, no dependencies)
- Include exact file paths in descriptions

## Path Conventions
- **Single project**: `src/`, `tests/` at repository root
- **Web app**: `backend/src/`, `frontend/src/`
- **Mobile**: `api/src/`, `ios/src/` or `android/src/`
- Paths shown below assume single project - adjust based on plan.md structure

## Phase 3.1: Setup
- [ ] T001 Create project structure per implementation plan
- [ ] T002 Initialize [language] project with [framework] dependencies
- [ ] T003 [P] Configure linting and formatting tools

## Phase 3.2: Tests First (TDD) ⚠️ MUST COMPLETE BEFORE 3.3
**CRITICAL: These tests MUST be written and MUST FAIL before ANY implementation**
- [ ] T004 [P] Contract test: Exchange adapter interface in tests/contract/test_exchange_adapter.cs
- [ ] T005 [P] Unit test: Arbitrage opportunity detection in tests/unit/test_opportunity_detector.cs
- [ ] T006 [P] Unit test: Order sizing and slippage calculation in tests/unit/test_order_sizer.cs
- [ ] T007 [P] Integration test: Exchange API mock responses in tests/integration/test_exchange_integration.cs
- [ ] T008 [P] Simulation test: Historical price data replay in tests/simulation/test_arbitrage_strategy.cs

## Phase 3.3: Core Implementation (ONLY after tests are failing)
- [ ] T009 [P] IExchangeAdapter interface in src/Exchanges/IExchangeAdapter.cs
- [ ] T010 [P] Exchange adapter for [ExchangeName] in src/Exchanges/[ExchangeName]Adapter.cs
- [ ] T011 [P] Arbitrage opportunity detector in src/Strategy/OpportunityDetector.cs
- [ ] T012 [P] Order sizing service in src/Trading/OrderSizer.cs
- [ ] T013 [P] Circuit breaker implementation in src/Trading/CircuitBreaker.cs
- [ ] T014 Order placement with balance checks in src/Trading/OrderExecutor.cs
- [ ] T015 Position tracking and reconciliation in src/Trading/PositionTracker.cs
- [ ] T016 Structured logging and metrics in src/Observability/Logger.cs

## Phase 3.4: Integration
- [ ] T017 WebSocket price feed integration in src/PriceFeeds/WebSocketFeed.cs
- [ ] T018 API key management from Key Vault in src/Configuration/SecretManager.cs
- [ ] T019 Health checks and status endpoints in src/Observability/HealthCheck.cs
- [ ] T020 Trade journal persistence in src/Persistence/TradeJournal.cs

## Phase 3.5: Polish
- [ ] T021 [P] BenchmarkDotNet tests for hot paths in benchmarks/TradingBenchmarks.cs
- [ ] T022 Performance validation: <10ms order placement latency
- [ ] T023 [P] Security audit: verify no secrets in logs or source
- [ ] T024 [P] Update docs/architecture.md with system design
- [ ] T025 Code review: remove duplication and optimize allocations
- [ ] T026 Simulation run: validate P&L with historical data

## Dependencies
- Tests (T004-T008) before implementation (T009-T016)
- T009 (interface) blocks T010 (adapters)
- T011, T012, T013 (opportunity, sizing, circuit breaker) block T014 (order executor)
- T014 (order executor) blocks T015 (position tracker)
- T009-T016 (core) before T017-T020 (integration)
- Implementation before polish (T021-T026)

## Parallel Example
```
# Launch T004-T008 together (all test files):
Task: "Contract test: Exchange adapter interface in tests/contract/test_exchange_adapter.cs"
Task: "Unit test: Arbitrage opportunity detection in tests/unit/test_opportunity_detector.cs"
Task: "Unit test: Order sizing and slippage calculation in tests/unit/test_order_sizer.cs"
Task: "Integration test: Exchange API mock responses in tests/integration/test_exchange_integration.cs"
Task: "Simulation test: Historical price data replay in tests/simulation/test_arbitrage_strategy.cs"

# After T009 completes, launch T010-T013 together (independent implementations):
Task: "Exchange adapter for Binance in src/Exchanges/BinanceAdapter.cs"
Task: "Arbitrage opportunity detector in src/Strategy/OpportunityDetector.cs"
Task: "Order sizing service in src/Trading/OrderSizer.cs"
Task: "Circuit breaker implementation in src/Trading/CircuitBreaker.cs"
```

## Notes
- [P] tasks = different files, no dependencies
- Verify tests fail before implementing
- Commit after each task
- Avoid: vague tasks, same file conflicts

## Task Generation Rules
*Applied during main() execution*

1. **From Contracts**:
   - Each contract file → contract test task [P]
   - Each endpoint → implementation task
   
2. **From Data Model**:
   - Each entity → model creation task [P]
   - Relationships → service layer tasks
   
3. **From User Stories**:
   - Each story → integration test [P]
   - Quickstart scenarios → validation tasks

4. **Ordering**:
   - Setup → Tests → Models → Services → Endpoints → Polish
   - Dependencies block parallel execution

## Validation Checklist
*GATE: Checked by main() before returning*

- [ ] All contracts have corresponding tests
- [ ] All entities have model tasks
- [ ] All tests come before implementation
- [ ] Parallel tasks truly independent
- [ ] Each task specifies exact file path
- [ ] No task modifies same file as another [P] task