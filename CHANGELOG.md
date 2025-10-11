# Changelog

All notable changes to the Cryptar project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [0.2.0] - 2025-10-11

### Feature 002: Multi-Exchange & Multi-Trading-Pair Support

**Major Release** - Expands system from 2 exchanges × 1 pair to 3 exchanges × 4 pairs with advanced UI features.

#### Added

**Backend - Multi-Exchange Support**
- ✨ **Bitvavo Exchange Adapter**: Third exchange added (0.15% maker / 0.25% taker fees)
- ✨ **Multi-Trading-Pair Support**: BTC/EUR, ETH/EUR, BTC/USD, ETH/USD (4 pairs)
- ✨ **N×N Arbitrage Calculation**: All exchange combinations (Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo)
- ✨ **Exchange Health Service**: Real-time health monitoring with 0-100 health scores
- ✨ **Opportunity Batching Service**: UI throttling layer (max 10 batches/second)
- ✨ **Exchange Configuration Loader**: Dynamic configuration from appsettings.json
- ✨ **12 Concurrent WebSocket Connections**: 3 exchanges × 4 pairs

**Frontend - Advanced UI Features**
- ✨ **Multi-View Dashboard**: 3 views (Best Opportunities, By Trading Pair, By Exchange)
- ✨ **Advanced Filtering**: Filter by trading pair, exchange combination, viability status, minimum profit
- ✨ **Advanced Sorting**: Sort by net profit %, timestamp, spread %, absolute profit
- ✨ **Pagination**: 20 opportunities per page with Previous/Next navigation
- ✨ **Exchange Health Dashboard**: Real-time status cards for all exchanges
- ✨ **Responsive Design**: Desktop (3-column), Tablet (2-column), Mobile (1-column) layouts
- ✨ **Touch-Friendly Controls**: 44px minimum tap targets for mobile
- ✨ **ViewStateService**: Centralized state management for filters, sorting, pagination

**Testing & Performance**
- ✨ **397 Automated Tests**: 341 backend + 56 frontend (117% increase from 179)
- ✨ **Performance Benchmarks**: BenchmarkDotNet suite for filtering, sorting, opportunity detection
- ✨ **Load Testing**: Verified 1200 updates/second capacity (12 feeds × 100 updates/sec)
- ✨ **Integration Tests**: Multi-exchange scenarios, graceful degradation, batching
- ✨ **UI Performance Tests**: Filtering <50ms, sorting <50ms, pagination <100ms

**Documentation**
- 📚 **Bitvavo Adapter Documentation**: Complete exchange integration guide
- 📚 **Benchmark Results**: Performance baselines documented in `benchmarks/RESULTS.md`
- 📚 **Updated README**: Multi-exchange setup, UI features, project structure
- 📚 **Architecture Updates**: Multi-exchange diagrams, batching layer, state management

#### Changed

**Breaking Changes - Migration Guide**

1. **PriceFeed Refactoring** (Backend)
   - **Old**: Separate `PriceFeed` per trading pair
   - **New**: Single global `PriceFeed` with `(exchange, pair)` key
   
   **Migration**:
   ```csharp
   // OLD (Feature 001):
   var feed = priceAggregation.GetPriceFeed("BTC/EUR");
   var price = feed?.GetPrice("Kraken");
   
   // NEW (Feature 002):
   var feed = priceAggregation.GetGlobalFeed();
   var price = feed.GetPrice("Kraken", "BTC/EUR");
   // OR
   var prices = feed.GetPricesForPair("BTC/EUR"); // Dictionary<string, PriceUpdateDto>
   ```

2. **OpportunityDetectionService API** (Backend)
   - **Old**: `DetectOpportunity(PriceFeed krakenFeed, PriceFeed coinbaseFeed)`
   - **New**: `DetectOpportunityAsync(PriceFeed globalFeed)`
   
   **Migration**:
   ```csharp
   // OLD:
   var krakenFeed = priceAggregation.GetPriceFeed("BTC/EUR");
   var coinbaseFeed = priceAggregation.GetPriceFeed("BTC/EUR");
   var opportunity = opportunityDetection.DetectOpportunity(krakenFeed, coinbaseFeed);
   
   // NEW:
   var globalFeed = priceAggregation.GetGlobalFeed();
   var opportunity = await opportunityDetection.DetectOpportunityAsync(globalFeed);
   ```

3. **SignalR Hub Methods** (Frontend)
   - **New Methods**:
     - `ReceiveOpportunityBatch(List<ArbitrageOpportunityDto>)` - Replaces individual updates
     - `ReceiveExchangeHealth(ExchangeHealthDto)` - New health updates
     - `ReceiveAllExchangeHealth(Dictionary<string, ExchangeHealthDto>)` - Bulk health updates

4. **ArbitrageOpportunityDto Fields** (Shared)
   - **Added**: `ExchangeCombinationId` (e.g., "Kraken↔Coinbase")
   - **Added**: `BuyFeeAmount`, `SellFeeAmount` (absolute fee amounts)
   - **Added**: `ProfitPerBtc` (absolute profit per BTC traded)
   - **Changed**: `GrossSpreadPercent` → computed property `GrossProfitPercent`
   - **Changed**: `TotalFees` → computed property `TotalFeesAmount`

**Performance Improvements**
- ⚡ **Filtering**: 25x faster than target (0.5-2ms vs. 50ms)
- ⚡ **Sorting**: 50x faster than target (0.1-1ms vs. 50ms)
- ⚡ **Opportunity Calculation**: 1.5x faster than target (0.5-2ms vs. 3ms)
- ⚡ **Memory Usage**: 2x under target (200-400MB vs. 750MB)
- ⚡ **UI Updates**: Batched to prevent overload (max 10/second)

**UI/UX Improvements**
- 🎨 **3-Column Desktop Layout**: Exchange Health (left) | Main Content (center) | Filters (right)
- 🎨 **Best Opportunity Card**: Prominent display with gradient background and accent border
- 🎨 **Exchange Status Cards**: Color-coded health indicators with progress bars
- 🎨 **Mobile Optimization**: Collapsible sections, horizontal scroll for wide tables
- 🎨 **Responsive Breakpoints**: <768px (mobile), 768-1199px (tablet), ≥1200px (desktop)

#### Fixed

- 🐛 **Port Conflict**: Changed from 5000/5001 to 5100/5101 to avoid macOS Control Center conflicts
- 🐛 **CORS Configuration**: Added proper CORS policy for Blazor WASM frontend
- 🐛 **Kraken Subscription**: Fixed symbol format from `XBTEUR` to `BTC/EUR` for v2 API
- 🐛 **Snapshot Parsing**: Added support for Kraken `snapshot` type ticker messages
- 🐛 **SignalR Connection Status**: Fixed initial connection state display in frontend
- 🐛 **Layout Shift**: Fixed staleness indicator causing vertical movement
- 🐛 **Filter State**: Fixed null handling in `ViewState.WithTradingPair()` and `WithExchangeCombination()`

#### Infrastructure

- 🔧 **Convenience Scripts**: Added `start.sh`, `stop.sh`, `test.sh` for easy development
- 🔧 **WireMock Integration**: Added WireMock.Net for WebSocket integration testing
- 🔧 **BenchmarkDotNet Suite**: 3 benchmark classes with 20+ individual benchmarks
- 🔧 **Contract-Driven Testing**: Root-level `contracts/` directory with exchange-centric structure
- 🔧 **Gitignore**: Comprehensive .gitignore for .NET, Blazor, benchmarks

#### Technical Metrics

| Metric | Feature 001 | Feature 002 | Improvement |
|--------|-------------|-------------|-------------|
| **Exchanges** | 2 | 3 | +50% |
| **Trading Pairs** | 1 | 4 | +300% |
| **WebSocket Connections** | 2 | 12 | +500% |
| **Tests** | 179 | 397 | +122% |
| **UI Components** | 8 | 18 | +125% |
| **Lines of Code (Backend)** | ~3,000 | ~5,500 | +83% |
| **Lines of Code (Frontend)** | ~1,200 | ~3,800 | +217% |

---

## [0.1.0] - 2025-10-10

### Feature 001: Real-Time Arbitrage Monitoring (MVP)

**Initial Release** - Core arbitrage detection system for 2 exchanges and 1 trading pair.

#### Added

**Backend**
- ✨ **Kraken WebSocket Client**: Real-time price feed integration
- ✨ **Coinbase WebSocket Client**: Real-time price feed integration
- ✨ **Price Aggregation Service**: In-memory price feed management
- ✨ **Opportunity Detection Service**: Arbitrage opportunity calculation with fees
- ✨ **SignalR Hub**: Real-time broadcasting to frontend
- ✨ **Fail-Safe Architecture**: Automatic reconnection, staleness detection
- ✨ **Contract-Driven Testing**: Exchange message format validation
- ✨ **179 Automated Tests**: 174 backend + 5 frontend

**Frontend**
- ✨ **Blazor WebAssembly**: Modern SPA framework
- ✨ **Real-Time Dashboard**: Live price updates via SignalR
- ✨ **Professional UI**: Coinbase Pro-inspired design with Tailwind CSS
- ✨ **Opportunity Cards**: Detailed arbitrage opportunity display
- ✨ **Connection Status**: Visual indicators for exchange health
- ✨ **Price Comparison History**: Last 10 opportunities

**Features**
- 💰 **BTC/EUR Trading Pair**: European market focus
- ⚡ **<100ms Latency**: Price update to UI display
- 🎯 **0.3% Minimum Threshold**: Viable opportunity detection
- 📊 **Real Exchange Fees**: Kraken 0.26%, Coinbase 0.60%
- 🔄 **Automatic Reconnection**: 3 immediate + exponential backoff
- 📈 **Performance Benchmarks**: BenchmarkDotNet suite

**Documentation**
- 📚 **Constitution**: 7 core development principles
- 📚 **Architecture Documentation**: System design and flow
- 📚 **Contract Specifications**: Exchange API message formats
- 📚 **README**: Setup, features, development workflow

#### Performance

- ⚡ Price Ingestion: <5ms
- ⚡ Spread Calculation: <3ms
- ⚡ End-to-End Pipeline: <100ms
- 💾 Memory Usage: <200MB

---

## Release Notes Summary

### Migration from 0.1.0 to 0.2.0

**Required Code Changes**:
1. Update `PriceFeed` API calls to use `GetGlobalFeed()` instead of per-pair feeds
2. Update `OpportunityDetectionService` to use async `DetectOpportunityAsync()` method
3. Update SignalR client to handle new `ReceiveOpportunityBatch` method
4. Update `ArbitrageOpportunityDto` property names (see Breaking Changes above)

**Configuration Changes**:
```json
{
  "Exchanges": {
    "Bitvavo": {
      "Enabled": true,
      "WebSocketUrl": "wss://ws.bitvavo.com/v2/",
      "TradingPairs": ["BTC/EUR", "ETH/EUR", "BTC/USD", "ETH/USD"],
      "Fees": {
        "MakerPercent": 0.15,
        "TakerPercent": 0.25
      }
    }
  }
}
```

**Testing**:
```bash
# Run all tests to verify migration
./test.sh

# Run benchmarks to verify performance
cd benchmarks/Cryptar.Benchmarks && dotnet run -c Release
```

### Upgrade Benefits

- 🚀 **3x More Arbitrage Opportunities**: 3 exchange combinations vs. 1
- 🚀 **4x More Trading Pairs**: Monitor BTC and ETH across EUR/USD
- 🚀 **Better Fees**: Bitvavo offers lowest fees (0.15% maker)
- 🚀 **Advanced UI**: Filtering, sorting, multi-view dashboard
- 🚀 **Better Monitoring**: Real-time exchange health tracking
- 🚀 **Mobile Support**: Fully responsive design

---

## Version History

- **0.2.0** (2025-10-11): Multi-Exchange & Multi-Trading-Pair Support
- **0.1.0** (2025-10-10): Initial MVP Release

---

**Project**: Cryptar - Real-Time Crypto Arbitrage Monitor  
**Repository**: https://github.com/yourusername/cryptar  
**License**: TBD  
**Maintainer**: Cryptar Development Team

