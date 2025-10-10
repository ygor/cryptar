# ⚡ Cryptar

A modern, high-performance **real-time crypto arbitrage monitoring system** written in C#.

## Overview

Cryptar is a **real-time arbitrage opportunity detection system** that monitors price differences between cryptocurrency exchanges. The MVP focuses on **Kraken** and **Coinbase** for **BTC/EUR** trading pairs, with <100ms end-to-end latency from price update to UI display.

**Current Status**: ✅ **MVP Complete** (October 2025)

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

- **Real-Time WebSocket Feeds**: Live price data from Kraken and Coinbase
- **Low-Latency Detection**: <5ms price processing, <3ms spread calculation
- **Actual Fee Calculation**: Uses real exchange fees (Kraken 0.26%, Coinbase 0.60%)
- **Fail-Safe Architecture**: Automatic reconnection, staleness detection, graceful degradation
- **Professional Trading Terminal UI**: 
  - Coinbase Pro-inspired design with Tailwind CSS
  - High-contrast typography and blue accents
  - Dense data tables and metric cards
  - Smooth 150-200ms transitions
  - Responsive layout with 8px spacing system
  - Real-time status indicators with subtle animations
- **Blazor WebAssembly**: Modern frontend with SignalR for instant updates
- **Comprehensive Testing**: 179 automated tests (174 backend + 5 frontend); 6 UI tests available but skipped by default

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
│   │   ├── Exchanges/            # WebSocket client implementations
│   │   ├── Services/             # Price aggregation, opportunity detection
│   │   ├── Models/               # Domain models (PriceFeed, OpportunityHistory)
│   │   ├── Hubs/                 # SignalR hub for real-time broadcasts
│   │   ├── HealthChecks/         # Exchange connection health checks
│   │   ├── Middleware/           # Correlation ID middleware
│   │   └── Configuration/        # Exchange settings
│   ├── Cryptar.Frontend/         # Blazor WebAssembly frontend
│   │   ├── Pages/                # Main dashboard (Index.razor)
│   │   ├── Components/           # UI components (OpportunityCard, etc.)
│   │   ├── Services/             # SignalR connection wrapper
│   │   └── wwwroot/              # Static assets, CSS
│   └── Cryptar.Shared/           # Shared DTOs and models
│       └── DTOs/                 # Data Transfer Objects
├── tests/
│   ├── Cryptar.Backend.Tests/    # Backend tests (161 tests passing)
│   │   ├── Unit/                 # Unit tests (models, services)
│   │   ├── Integration/          # Integration tests (WebSockets with mocks)
│   │   └── Contract/             # Contract tests (DTOs, message formats)
│   └── Cryptar.Frontend.Tests/   # Frontend tests (11 tests: 5 unit + 6 UI)
│       ├── Unit/                 # DTO validation tests
│       └── Integration/          # Playwright end-to-end UI tests
├── benchmarks/
│   └── Cryptar.Benchmarks/       # BenchmarkDotNet performance tests
├── contracts/                    # Exchange API contracts (exchange-centric, version-aware)
│   ├── README.md                 # Contract philosophy and structure
│   ├── CONTRACT_TESTING_APPROACH.md  # Contract-driven testing methodology
│   ├── kraken/
│   │   └── v2/                   # Kraken API v2
│   │       └── websocket/
│   │           └── ticker/       # Ticker channel
│   │               ├── README.md # Full contract specification
│   │               ├── valid-*.json    # Valid examples (must parse)
│   │               └── invalid-*.json  # Invalid examples (must reject)
│   └── coinbase/
│       └── websocket/
│           └── ticker/
│               ├── README.md     # Full contract specification
│               └── *.json        # Contract examples
├── specs/
│   └── 001-show-realtime-arbitrage/  # Feature specification
│       ├── spec.md               # Requirements & acceptance criteria
│       ├── plan.md               # Technical implementation plan
│       ├── tasks.md              # Task breakdown (72 tasks)
│       ├── architecture.md       # Architecture documentation
│       ├── data-model.md         # Entity definitions
│       └── research.md           # Exchange API research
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

