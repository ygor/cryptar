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
- Start the backend (ASP.NET Core) at http://localhost:5000
- Start the frontend (Blazor WASM) at http://localhost:5001
- Press `Ctrl+C` to stop all services

### Run All Tests
```bash
./test.sh              # Run all tests
./test.sh -v           # Verbose output
./test.sh -f 'Category=Contract'  # Run specific test category
./test.sh --help       # See all options
```

## Key Features

- **Real-Time WebSocket Feeds**: Live price data from Kraken and Coinbase
- **Low-Latency Detection**: <5ms price processing, <3ms spread calculation
- **Actual Fee Calculation**: Uses real exchange fees (Kraken 0.26%, Coinbase 0.60%)
- **Fail-Safe Architecture**: Automatic reconnection, staleness detection, graceful degradation
- **Real-Time UI**: Blazor WebAssembly with SignalR for instant updates
- **Dark Theme**: Modern developer-friendly UI (#1e1e2e background)
- **Comprehensive Testing**: 129/133 tests passing (97% pass rate)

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

- **Language**: C# 12+ (.NET 8+)
- **Async I/O**: ValueTask for hot paths, Task for cold paths
- **HTTP Client**: HttpClient with SocketsHttpHandler and connection pooling
- **WebSockets**: System.Net.WebSockets for real-time price feeds
- **Logging**: Serilog with structured logging
- **Testing**: xUnit, Moq, Bogus
- **Benchmarking**: BenchmarkDotNet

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
dotnet run
# → Backend listening on http://localhost:5000
```

**Terminal 2 - Frontend:**
```bash
cd src/Cryptar.Frontend
dotnet run
# → Frontend listening on http://localhost:5001
```

**Browser:**
```
open http://localhost:5001
```

### Health Check

```bash
curl http://localhost:5000/health
# → {"status":"Healthy"}
```

### Running Tests

```bash
# All tests
dotnet test

# Backend tests only
dotnet test tests/Cryptar.Backend.Tests/

# Watch mode
dotnet watch test
```

### Running Benchmarks

```bash
cd benchmarks/Cryptar.Benchmarks
dotnet run -c Release
```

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
│   ├── Cryptar.Backend.Tests/    # Backend tests (97% pass rate)
│   │   ├── Unit/                 # Unit tests (models, services)
│   │   ├── Integration/          # Integration tests (WebSockets, SignalR)
│   │   └── Contract/             # Contract tests (DTOs, APIs)
│   └── Cryptar.Frontend.Tests/   # Frontend tests (deferred)
├── benchmarks/
│   └── Cryptar.Benchmarks/       # BenchmarkDotNet performance tests
├── specs/
│   └── 001-show-realtime-arbitrage/  # Feature specification
│       ├── spec.md               # Requirements & acceptance criteria
│       ├── plan.md               # Technical implementation plan
│       ├── tasks.md              # Task breakdown (72 tasks)
│       ├── architecture.md       # Architecture documentation
│       ├── data-model.md         # Entity definitions
│       ├── research.md           # Exchange API research
│       └── contracts/            # API contracts
│           ├── signalr-hub.md   # SignalR hub contract
│           └── exchange-websocket-formats.md  # Exchange message formats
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

