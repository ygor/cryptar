# ⚡ Cryptar

A modern, high-performance **real-time crypto arbitrage monitoring system** written in C#.

## Overview

Cryptar is a **real-time arbitrage opportunity detection system** that monitors price differences between cryptocurrency exchanges. The system supports **3 exchanges** (Kraken, Coinbase, Bitvavo) across **4 major trading pairs** (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD), with <100ms end-to-end latency from price update to UI display.

**Current Status**: ✅ **Feature 002 Complete** - Multi-Exchange & Multi-Trading-Pair Support (October 2025)

### Supported Exchanges
- **Kraken**: WebSocket v2 API, 0.26% taker / 0.16% maker fees
- **Coinbase**: WebSocket ticker API, 0.60% taker / 0.40% maker fees
- **Bitvavo**: WebSocket ticker API, 0.25% taker / 0.15% maker fees

### Supported Trading Pairs
- **BTC/EUR**, **ETH/EUR** - Primary European market pairs
- **BTC/USD**, **ETH/USD** - Primary US market pairs

## 🚀 Quick Start

### Start the Application
```bash
./start.sh
```
This will:
- Build the solution
- Start the backend (ASP.NET Core) at http://localhost:5100
- Start the frontend (Blazor WASM) at http://localhost:5101
- Press `Ctrl+C` to stop all services

### Stop the Application
```bash
# If Ctrl+C doesn't work or you have orphaned processes:
./stop.sh
```
This will forcefully kill all Cryptar processes.

**Note**: Using ports 5100/5101 instead of 5000/5001 to avoid conflicts with macOS Control Center.

### Run Tests
```bash
# Unit, contract, and integration tests (mocked)
./test.sh              # Run all tests
./test.sh -v           # Verbose output
./test.sh -f 'Category=Contract'  # Run specific test category

# UI tests (optional - skipped by default due to Playwright/macOS issues)
# Manual UI testing recommended: ./start.sh and open http://localhost:5101
```

**Note**: UI tests require Playwright/Chromium setup on macOS which can be complex. We recommend manual testing instead.

## Key Features

### Backend
- **Multi-Exchange Support**: Simultaneous monitoring of 3 exchanges (Kraken, Coinbase, Bitvavo)
- **Multi-Trading-Pair**: 4 major pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD)
- **Real-Time WebSocket Feeds**: 12 concurrent WebSocket connections (3 exchanges × 4 pairs)
- **Low-Latency Detection**: <5ms price processing, <3ms opportunity calculation
- **Actual Fee Calculation**: Uses real exchange fees per exchange and trade type
- **Fail-Safe Architecture**: Automatic reconnection, staleness detection, graceful degradation
- **N×N Arbitrage Calculation**: All exchange combinations (Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo)
- **UI Throttling**: Batching layer (10 batches/second max) to prevent frontend overload

### Frontend
- **Professional Trading Terminal UI**: 
  - Coinbase Pro-inspired design with Tailwind CSS
  - High-contrast typography and blue accents (#3B82F6)
  - Dense data tables and metric cards
  - Smooth 150-200ms transitions
  - Responsive layout (desktop/tablet/mobile) with 8px spacing system
- **Multi-View Dashboard**:
  - **Best Opportunities**: Cross-pair, cross-exchange highlights
  - **By Trading Pair**: Filter by BTC/EUR, ETH/EUR, BTC/USD, ETH/USD
  - **By Exchange**: Filter by specific exchange combinations
- **Advanced Filtering & Sorting**:
  - Filter by trading pair, exchange combination, viability status, minimum profit
  - Sort by net profit %, timestamp, spread %, absolute profit
  - Pagination with 20 opportunities per page
- **Exchange Health Monitoring**:
  - Real-time connection status for all exchanges
  - Health scores (0-100) based on latency, staleness, reconnection attempts
  - Visual warnings for disconnected or slow exchanges
- **Real-Time Updates**: Blazor WASM with SignalR for instant UI updates
- **Fully Responsive**: Touch-friendly mobile interface with collapsible sections

### Testing & Performance
- **Comprehensive Testing**: **397 automated tests** (341 backend + 56 frontend)
- **Performance Benchmarks**: BenchmarkDotNet suite for filtering, sorting, opportunity detection
- **Load Tested**: Handles 1200 updates/second (12 feeds × 100 updates/sec)
- **Memory Efficient**: <400MB sustained usage (target: <750MB)

## Architecture Principles

This project follows a strict constitutional framework defined in `.specify/memory/constitution.md`:

1. **Performance-First**: Every component optimized for <10ms latency
2. **Fail-Safe Architecture**: No uncontrolled capital loss scenarios
3. **Real-Time Observability**: Full visibility into trading decisions and state
4. **Test-First Development**: Red-Green-Refactor cycle strictly enforced
5. **Modular Exchange Integration**: Swappable exchange adapters behind common interface
6. **Security-First**: Secrets management, secure communications, audit logging
7. **Simplicity and YAGNI**: Start simple, add complexity only when proven necessary

## Technology Stack

### Backend
- **Language**: C# 12+ (.NET 8+)
- **Framework**: ASP.NET Core with SignalR
- **Async I/O**: ValueTask for hot paths, Task for cold paths
- **HTTP Client**: HttpClient with SocketsHttpHandler and connection pooling
- **WebSockets**: System.Net.WebSockets for real-time price feeds
- **Logging**: Serilog with structured logging
- **Testing**: xUnit, Moq, FluentAssertions, Bogus
- **Benchmarking**: BenchmarkDotNet

### Frontend
- **Framework**: Blazor WebAssembly (.NET 8)
- **UI**: Tailwind CSS 3.4+ with custom design system
- **Real-Time**: SignalR Client for WebSocket communication
- **Design**: Professional trading terminal inspired by Coinbase Pro
- **Color Palette**: Dark theme with blue accents (#3B82F6)
- **Typography**: System fonts with tabular numbers for consistency

## Performance Standards

- Price data ingestion: <5ms from WebSocket receive to in-memory update
- Opportunity detection: <3ms from price update to arbitrage signal
- Order placement: <10ms from signal to exchange API call
- Total trade execution: <100ms target (signal → fill confirmation)

## Risk Management

- Per-trade position limits (default 2% of capital)
- Slippage tolerance (default 10 basis points)
- Minimum profit threshold (default 0.3% to exceed fees + slippage)
- Daily loss limit circuit breaker (default 5% of capital)
- Balance reconciliation every 60 seconds
- Order timeout and automatic cancellation after 10 seconds

## 🚀 Quick Start

### Prerequisites
- .NET 8.0 SDK or later
- Terminal (for running multiple processes)

### Running the System

**Terminal 1 - Backend:**
```bash
cd src/Cryptar.Backend
dotnet run --urls "http://localhost:5100"
# → Backend listening on http://localhost:5100
```

**Terminal 2 - Frontend:**
```bash
cd src/Cryptar.Frontend
dotnet run --urls "http://localhost:5101"
# → Frontend listening on http://localhost:5101
```

**Browser:**
```
open http://localhost:5101
```

### Health Check

```bash
curl http://localhost:5100/health
# → {"status":"Healthy"}
```

### Running Tests

```bash
# All unit/integration tests (mocked)
dotnet test

# UI tests (auto-starts app if needed)
./test-ui.sh

# Backend tests only
dotnet test tests/Cryptar.Backend.Tests/

# Frontend tests only (unit tests only, UI tests use ./test-ui.sh)
dotnet test tests/Cryptar.Frontend.Tests/ --filter "Category!=UI"

# Watch mode
dotnet watch test
```

### Running Benchmarks

```bash
cd benchmarks/Cryptar.Benchmarks
dotnet run -c Release
```

### UI Testing

**Manual testing is recommended** for the Blazor frontend:

```bash
./start.sh              # Start backend + frontend
# Open http://localhost:5101 in your browser
```

**Automated UI tests** (6 Playwright tests) are available but **skipped by default** due to Playwright/Chromium setup complexity on macOS. The tests include:
- Smoke Test, Price Display, Opportunity Cards, Connection Status, History, Dark Theme

To enable them, remove the `Skip` attributes in `tests/Cryptar.Frontend.Tests/Integration/UITests.cs`.

**Why manual testing?**
- Playwright requires Chromium with specific macOS permissions
- Frontend is visual - manual testing is faster and more reliable
- Backend tests (166 tests) cover the critical business logic

## Development Workflow

All development follows the Specify framework:

1. **Feature Specification** (`/spec` command): Define what users need
2. **Implementation Planning** (`/plan` command): Design technical approach
3. **Task Generation** (`/tasks` command): Break down into executable tasks
4. **Implementation**: Execute tasks following TDD principles
5. **Validation**: Run tests, benchmarks, and simulations

See `.specify/memory/constitution.md` for detailed development guidelines.

## Project Structure

```
cryptar/
├── src/
│   ├── Cryptar.Backend/          # ASP.NET Core backend
│   │   ├── Exchanges/            # WebSocket client implementations (Kraken, Coinbase, Bitvavo)
│   │   ├── Services/             # Price aggregation, opportunity detection, batching
│   │   ├── Models/               # Domain models (PriceFeed, OpportunityHistory, ExchangeHealth)
│   │   ├── Hubs/                 # SignalR hub for real-time broadcasts
│   │   ├── HealthChecks/         # Exchange connection health checks
│   │   ├── Middleware/           # Correlation ID middleware
│   │   └── Configuration/        # Exchange settings and configuration loader
│   ├── Cryptar.Frontend/         # Blazor WebAssembly frontend
│   │   ├── Pages/                # Main dashboard (Index.razor)
│   │   ├── Shared/               # Shared UI components (OpportunityCard, ViewSelector, etc.)
│   │   ├── Models/               # Frontend models (ViewState, OpportunityFilter)
│   │   ├── Services/             # SignalR connection wrapper, ViewStateService
│   │   └── wwwroot/              # Static assets, CSS, Tailwind config
│   └── Cryptar.Shared/           # Shared DTOs and models
│       └── DTOs/                 # Data Transfer Objects (PriceUpdateDto, ArbitrageOpportunityDto, ExchangeHealthDto)
├── tests/
│   ├── Cryptar.Backend.Tests/    # Backend tests (341 tests passing)
│   │   ├── Unit/                 # Unit tests (models, services)
│   │   ├── Integration/          # Integration tests (WebSockets, multi-exchange)
│   │   ├── Contract/             # Contract tests (exchange message formats)
│   │   └── Performance/          # Load tests (high-frequency scenarios)
│   └── Cryptar.Frontend.Tests/   # Frontend tests (56 tests: 56 unit + 7 UI skipped)
│       ├── Unit/                 # Model and service tests
│       ├── Performance/          # UI performance tests (filtering, sorting, pagination)
│       └── Integration/          # Playwright end-to-end UI tests (skipped by default)
├── benchmarks/
│   └── Cryptar.Benchmarks/       # BenchmarkDotNet performance tests
│       ├── OpportunityFilterBenchmarks.cs    # Filtering & sorting benchmarks
│       ├── OpportunityDetectionBenchmarks.cs # Opportunity calculation benchmarks
│       ├── PriceProcessingBenchmarks.cs      # Feature 001 baseline benchmarks
│       └── RESULTS.md            # Benchmark results and analysis
├── contracts/                    # Exchange API contracts (exchange-centric, version-aware)
│   ├── README.md                 # Contract philosophy and structure
│   ├── CONTRACT_TESTING_APPROACH.md  # Contract-driven testing methodology
│   ├── kraken/v2/websocket/ticker/
│   │   ├── README.md             # Full contract specification
│   │   ├── valid-*.json          # Valid examples (must parse)
│   │   └── invalid-*.json        # Invalid examples (must reject)
│   ├── coinbase/websocket/ticker/
│   │   ├── README.md             # Full contract specification
│   │   └── *.json                # Contract examples
│   └── bitvavo/websocket/ticker/  # Feature 002
│       ├── README.md             # Full contract specification
│       └── *.json                # Contract examples
├── specs/
│   ├── 001-show-realtime-arbitrage/  # Feature 001 (MVP)
│   │   ├── spec.md, plan.md, tasks.md, architecture.md, etc.
│   └── 002-multi-exchange-multi-pair/  # Feature 002
│       ├── spec.md               # Requirements & acceptance criteria
│       ├── plan.md               # Technical implementation plan
│       ├── tasks.md              # Task breakdown (98 tasks)
│       ├── data-model.md         # Extended entities
│       ├── research.md           # Bitvavo API research
│       └── quickstart.md         # Integration scenarios
├── start.sh, stop.sh, test.sh    # Convenience scripts
└── .specify/                     # Specify framework
    ├── memory/
    │   └── constitution.md       # 7 core principles
    └── templates/                # Spec, plan, task templates
```

## License

_License to be determined_

## Contributing

_Contribution guidelines to be determined_

## Disclaimer

This software is for educational and research purposes only. Cryptocurrency trading involves substantial risk of loss. Use at your own risk. The authors assume no responsibility for financial losses incurred through the use of this software.

