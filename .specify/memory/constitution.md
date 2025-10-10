<!--
Sync Impact Report:
Version: 1.1.0 (Contract-Driven Testing Enhancement)
Last Amendment: 2025-10-10
Modified Principles: 
  - IV. Test-First Development: Added Contract-Driven Testing fundamental principle
Added Sections: 
  - Contract-Driven Testing subsection under Principle IV (principle-level, not implementation)
  - Quality Gates: Added contract validation requirements (no duplication, spec accuracy)
Removed Sections: None
Key Changes:
  - External API specifications must be single source of truth
  - Contract examples must be reusable artifacts (not embedded in test code)
  - Specification itself must be validated to match reality
  - Valid vs invalid examples must be clearly distinguished
  - Abstraction Level: Principles only, no implementation details (JSON files, helper classes, etc.)
Templates Requiring Updates:
  ✅ plan-template.md - Constitution Check includes contract-driven validation
  ⚠️  spec-template.md - Consider adding contract examples guidance
  ✅ tasks-template.md - Existing test categories cover contract tests
Follow-up TODOs: 
  - Implementation details documented in specs/*/contracts/CONTRACT_TESTING_APPROACH.md
  - Specific methodology (JSON files, meta-tests) remains in technical documentation

Previous Version: 1.0.0 (Initial Constitution)
Ratification: 2025-10-10
-->

# Cryptar Constitution

## Core Principles

### I. Performance-First (NON-NEGOTIABLE)
**Every component must be optimized for low latency and high throughput.**

Performance is the primary competitive advantage in crypto arbitrage. All code must:
- Target sub-10ms order placement latency from signal detection
- Use async/await patterns for all I/O operations
- Implement connection pooling and keep-alive for exchange APIs
- Profile hot paths and optimize critical trading loops
- Minimize allocations in price monitoring and order execution paths
- Use ValueTask for allocation-free async operations where applicable

**Rationale**: Arbitrage opportunities exist for milliseconds. Performance directly impacts profitability. A 50ms delay can mean the difference between profit and loss.

### II. Fail-Safe Architecture (NON-NEGOTIABLE)
**The system must fail safely and never risk uncontrolled capital loss.**

Financial safety supersedes all other concerns:
- All order placements require explicit balance checks before execution
- Circuit breakers must halt trading on anomalous conditions (>3 consecutive failures, unexpected price movements >5%, balance discrepancies)
- Position tracking must be reconciled with exchange state before each trade
- No order can exceed configured per-trade limits (amount, value, slippage)
- Startup must verify exchange connectivity and balance synchronization before trading
- All financial operations must be logged with transaction IDs for audit trails

**Rationale**: In trading systems, a single bug can result in catastrophic financial loss. Defensive programming and fail-safe defaults are mandatory.

### III. Real-Time Observability (NON-NEGOTIABLE)
**Every trading decision, order, and state change must be observable in real-time.**

Trading systems require complete visibility:
- Structured logging (Serilog) with severity levels: Debug (price ticks), Info (opportunities found), Warning (partial fills), Error (failures), Critical (circuit breakers)
- Metrics collection for: order latency (p50/p95/p99), opportunity count, fill rates, balance drift, API errors
- Health checks exposing: exchange connectivity status, last trade timestamp, current positions, circuit breaker state
- Trade journal logging: timestamp, opportunity details, order IDs, fill prices, P&L per trade
- Correlation IDs linking price signal → opportunity → order → fill

**Rationale**: Trading systems must be debuggable in production. Post-mortem analysis requires detailed telemetry. Real-time monitoring enables rapid response to issues.

### IV. Test-First Development (NON-NEGOTIABLE)
**Tests are written and approved before implementation. Red-Green-Refactor cycle strictly enforced.**

Given the financial risk, TDD is mandatory:
- Unit tests for all trading logic: opportunity detection, order sizing, slippage calculation
- Integration tests for exchange adapters with mock responses (order placement, balance queries, WebSocket feeds)
- Simulation tests using historical price data to validate arbitrage strategies
- **Contract-driven tests** verifying exchange API response formats (detecting breaking changes)
- Tests must fail initially, proving they validate intended behavior
- Minimum 85% code coverage for core trading modules

**Contract-Driven Testing**:
- **External API specifications are the single source of truth** - never duplicate between documentation and tests
- Contract examples must be reusable artifacts loaded by tests, not embedded in test code
- **The specification itself must be validated** - tests must prove the spec matches reality
- Changes to specifications must automatically affect test behavior (no manual synchronization)
- Clear distinction required between valid examples (must succeed) and invalid examples (must fail)

**Rationale**: Financial software requires extreme reliability. TDD ensures every code path is tested. Contract-driven testing ensures specifications and tests cannot diverge. This prevents scenarios where both spec and tests are incorrect yet tests pass—a critical failure mode for financial integrations where undetected API changes can cause trading failures and capital loss.

### V. Modular Exchange Integration
**Each exchange is an independent, swappable adapter behind a common interface.**

Exchange integration must be decoupled:
- Define IExchangeAdapter interface: GetOrderBook, PlaceOrder, GetBalances, CancelOrder, StreamPrices
- Each exchange implementation (Binance, Coinbase, Kraken, etc.) in separate projects
- Adapters must handle exchange-specific quirks (rate limits, nonce requirements, authentication)
- Adapter failures must not crash the main process (isolated fault domains)
- Configuration-driven exchange selection (enable/disable exchanges without code changes)
- Standardized currency pair normalization (BTC-USD vs BTC/USD vs BTCUSD)

**Rationale**: Exchanges have different APIs, rate limits, and reliability. Modular design enables adding exchanges without modifying core logic. Supports multi-exchange arbitrage strategies.

### VI. Security-First
**All secrets, API communications, and financial data must be secured.**

Security requirements:
- API keys stored in Azure Key Vault, AWS Secrets Manager, or encrypted configuration (never in source code)
- All exchange communications over TLS 1.3+ with certificate validation
- HMAC signature validation for all exchange API requests
- No logging of API keys, secrets, or complete order details (mask sensitive fields)
- Principle of least privilege: trading process runs with minimal permissions
- Secrets rotation support without application restart
- Rate limit compliance to prevent IP bans

**Rationale**: Compromised API keys enable unauthorized trading. Security breaches can result in total capital loss. Crypto trading APIs are high-value targets.

### VII. Simplicity and YAGNI
**Start with the simplest viable architecture. Add complexity only when proven necessary.**

Resist over-engineering:
- Start with spot arbitrage on 2-3 exchanges before adding futures or cross-exchange
- Use direct HTTP clients before adding message brokers
- Implement simple moving average strategies before complex ML models
- Avoid premature abstraction: patterns emerge after 2-3 exchange integrations
- No microservices until monolith performance is proven insufficient
- Document and justify every added dependency

**Rationale**: Trading systems are complex enough. Unnecessary abstractions slow development and obscure bugs. Premature optimization wastes time on non-critical paths.

## Performance Standards

**Latency Requirements**:
- Price data ingestion: <5ms from WebSocket receive to in-memory update
- Opportunity detection: <3ms from price update to arbitrage signal
- Order placement: <10ms from signal to exchange API call
- Total trade execution (signal → fill confirmation): <100ms target, <500ms maximum

**Throughput Requirements**:
- Support 1000+ price updates/second per exchange
- Process 100+ arbitrage opportunities/second (most will be unprofitable after slippage)
- Handle 10+ concurrent order placements across exchanges

**Resource Constraints**:
- <500MB memory footprint for core trading engine
- <5% CPU utilization during idle monitoring (no opportunities)
- <50% CPU utilization during active trading (10 concurrent orders)

**Measurement**:
- Profile all critical paths with BenchmarkDotNet
- Log p50/p95/p99 latency for all trading operations
- Alert if p95 latency exceeds thresholds (20ms opportunity detection, 50ms order placement)

## Risk Management

**Pre-Trade Controls**:
- Maximum position size per trade: configured % of total capital (default 2%)
- Maximum slippage tolerance: configured basis points (default 10bps)
- Minimum profit threshold: configured to exceed fees + slippage (default 0.3%)
- Daily loss limit: halt trading if losses exceed threshold (default 5% of capital)

**Runtime Safeguards**:
- Circuit breaker: pause trading after 3 consecutive failed orders
- Balance reconciliation: verify exchange balances match internal state every 60 seconds
- Staleness detection: reject price data older than 2 seconds
- Order timeout: cancel orders unfilled after 10 seconds
- Rate limit backoff: exponential retry with jitter on API rate limits

**Post-Trade Monitoring**:
- Trade journal: record every trade with P&L calculation
- Daily reconciliation report: compare starting vs ending balances with trade P&L
- Alerting: notify on circuit breaker triggers, balance discrepancies >1%, API errors

## Development Workflow

**Technology Stack**:
- Language: C# 12+ (.NET 8+)
- Async: ValueTask for hot paths, Task for cold paths
- HTTP: HttpClient with connection pooling and SocketsHttpHandler
- WebSocket: System.Net.WebSockets for real-time price feeds
- Logging: Serilog with structured logging
- Testing: xUnit, Moq, Bogus for test data generation
- Benchmarking: BenchmarkDotNet for performance testing

**Code Review Requirements**:
- All PRs must include tests (unit, integration, or simulation)
- Performance-sensitive code must include benchmark results
- Changes to order placement/sizing must be reviewed by 2+ developers
- Security-sensitive code (auth, secrets) requires security review
- No PR merges with failing tests or unresolved linter warnings

**Quality Gates**:
- All tests pass (unit, integration, contract)
- **Contract specifications validated against reality** (spec accuracy proven)
- **No duplication between specifications and test code** (single source of truth)
- Code coverage ≥85% for core trading modules
- No critical or high severity linter warnings
- Benchmark regression check: performance-sensitive paths must not regress >10%
- Manual simulation test: run against historical data and verify expected P&L

## Governance

**Constitution Authority**:
This constitution supersedes all other development practices, coding standards, and architectural decisions. When in conflict, constitutional principles take precedence.

**Amendment Process**:
1. Propose amendment with rationale and impact analysis
2. Review with all project stakeholders
3. Document migration plan for existing code if principles change
4. Update version following semantic versioning:
   - MAJOR: Principle removal or backward-incompatible change
   - MINOR: New principle or section added
   - PATCH: Clarifications, wording improvements, non-semantic changes
5. Update all dependent templates (plan, spec, tasks) to reflect changes
6. Communicate changes to all developers

**Compliance Verification**:
- All feature plans must include Constitution Check section
- Pre-implementation review: verify design aligns with principles
- Post-design review: verify no violations introduced
- PR reviews must cite constitutional principles when rejecting patterns
- Quarterly audit: review codebase for constitutional compliance

**Complexity Justification**:
Any deviation from constitutional principles must be documented in the feature plan's Complexity Tracking section:
- Specific principle violated
- Why the deviation is necessary
- What simpler alternatives were considered and why they are insufficient
- Plan to return to compliance in future (if applicable)

**Runtime Guidance**:
For day-to-day development guidance aligned with these principles, see `CLAUDE.md`, `AGENTS.md`, or your agent-specific guidance file in the repository root.

---

**Version**: 1.1.0 | **Ratified**: 2025-10-10 | **Last Amended**: 2025-10-10 (Contract-Driven Testing)
