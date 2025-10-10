# Exchange WebSocket Contract Specifications - Added ✅

**Date**: October 10, 2025  
**Status**: Complete  
**Purpose**: Document 3rd-party exchange message formats for contract testing

---

## Summary

Created comprehensive documentation of Kraken and Coinbase WebSocket message formats that can be explicitly verified by integration tests. This ensures API contract stability and provides a reference for future maintenance.

---

## 📦 What Was Added

### 1. Exchange WebSocket Format Specification

**File**: `specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md` (680 lines)

**Contents**:
- ✅ **Kraken WebSocket v2 API** - Complete message format documentation
  - Connection details
  - Subscription request format
  - Subscription confirmation format
  - Ticker update message format (our primary use case)
  - Heartbeat message format
  - Error message format
  - Example real messages
  
- ✅ **Coinbase WebSocket API** - Complete message format documentation
  - Connection details
  - Subscription request format
  - Subscription confirmation format
  - Ticker update message format (our primary use case)
  - Heartbeat message format
  - Error message format
  - Example real messages

- ✅ **Contract Test Requirements** - Explicit test validation rules
  - Kraken test examples with exact JSON
  - Coinbase test examples with exact JSON
  - Field type validation requirements
  
- ✅ **Key Differences Table** - Side-by-side comparison
  - Subscription methods
  - Trading pair formats
  - Price data types (Kraken: number, Coinbase: string)
  - Update identifiers
  - Data structures

- ✅ **Maintenance Guidelines**
  - How to update when APIs change
  - How to add new exchanges
  - Version history

---

## 🔧 Integration Test Updates

### Kraken Contract Test

**File**: `tests/Cryptar.Backend.Tests/Integration/Exchanges/KrakenWebSocketClientTests.cs`

**Changes**:
- Added XML documentation referencing contract spec
- Added detailed comments explaining message format
- Enhanced assertions with explanatory messages
- Added validation: `ask >= bid`

**Test Example**:
```csharp
/// <summary>
/// Contract test: Verifies parsing of Kraken WebSocket v2 ticker update message.
/// Message format documented in: specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
/// </summary>
[Fact]
public async Task ParseMessage_ShouldHandleTickerMessage()
{
    // Kraken v2 ticker format (as per contract spec):
    // - channel: "ticker"
    // - type: "update"
    // - data: array with symbol, bid (number), ask (number)
    // - symbol uses slash separator: "BTC/EUR"
    var krakenTickerMessage = @"{...}";
    
    // Assert - Verify against contract specification
    update.Should().NotBeNull("message should be parseable");
    update!.Exchange.Should().Be("Kraken", "exchange name must match");
    update.TradingPair.Should().Be("BTC/EUR", "trading pair must use slash separator");
    update.BidPrice.Should().Be(50000.00m, "bid price must be parsed as decimal");
    update.AskPrice.Should().Be(50005.00m, "ask price must be parsed as decimal");
    update.AskPrice.Should().BeGreaterThanOrEqualTo(update.BidPrice, "ask must be >= bid");
}
```

### Coinbase Contract Test

**File**: `tests/Cryptar.Backend.Tests/Integration/Exchanges/CoinbaseWebSocketClientTests.cs`

**Changes**:
- Added XML documentation referencing contract spec
- Added detailed comments explaining message format
- Emphasized STRING price parsing requirement
- Enhanced assertions with explanatory messages
- Added validation: `ask >= bid`

**Test Example**:
```csharp
/// <summary>
/// Contract test: Verifies parsing of Coinbase WebSocket ticker update message.
/// Message format documented in: specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
/// </summary>
[Fact]
public async Task ParseMessage_ShouldHandleTickerMessage()
{
    // Coinbase ticker format (as per contract spec):
    // - type: "ticker"
    // - product_id: hyphen separator "BTC-EUR"
    // - best_bid: STRING (must parse with InvariantCulture)
    // - best_ask: STRING (must parse with InvariantCulture)
    // - time: ISO 8601 timestamp
    var coinbaseTickerMessage = @"{...}";
    
    // Assert - Verify against contract specification
    update.Should().NotBeNull("message should be parseable");
    update!.Exchange.Should().Be("Coinbase", "exchange name must match");
    update.TradingPair.Should().Be("BTC/EUR", "product_id hyphen must be converted to slash");
    update.BidPrice.Should().Be(50100.00m, "best_bid string must be parsed as decimal");
    update.AskPrice.Should().Be(50105.00m, "best_ask string must be parsed as decimal");
    update.AskPrice.Should().BeGreaterThanOrEqualTo(update.BidPrice, "ask must be >= bid");
}
```

---

## 📊 Architecture Documentation Updates

**File**: `specs/001-show-realtime-arbitrage/architecture.md`

**Changes**:
- Added references to contract specification in Exchange Clients section
- Added note about price data type differences (Kraken: number, Coinbase: string)
- Cross-referenced exact message formats

**Example**:
```markdown
#### **KrakenWebSocketClient**
- **API**: Kraken WebSocket v2 (`wss://ws.kraken.com/v2`)
- **Contract Spec**: See `contracts/exchange-websocket-formats.md` for exact message formats

#### **CoinbaseWebSocketClient**
- **API**: Coinbase WebSocket (`wss://ws-feed.exchange.coinbase.com`)
- **Contract Spec**: See `contracts/exchange-websocket-formats.md` for exact message formats

**Important**: Kraken sends prices as JSON numbers, Coinbase sends prices as JSON strings. 
See contract specification for parsing requirements.
```

---

## 📚 README Updates

**File**: `README.md`

**Changes**:
- Added `exchange-websocket-formats.md` to project structure
- Shows contract specifications are part of the documentation

---

## 🎯 Benefits

### 1. **Explicit API Contract Documentation**
- Exact message formats documented in one place
- Easy to reference during development
- Serves as single source of truth

### 2. **Integration Test Verification**
- Tests explicitly verify against documented contracts
- XML documentation links tests to specification
- Clear failure messages reference contract requirements

### 3. **Future Maintenance**
- When exchange APIs change, update spec first
- Tests will fail if implementation doesn't match spec
- Version history tracks API changes over time

### 4. **Developer Onboarding**
- New developers can see exact message formats
- Side-by-side comparison shows key differences
- Examples provide copy-paste templates

### 5. **Adding New Exchanges**
- Template for documenting new exchange formats
- Consistent structure for all exchanges
- Easy to compare with existing exchanges

---

## 🔍 Key Differences Documented

The specification clearly identifies critical differences:

| Aspect | Kraken | Coinbase |
|--------|--------|----------|
| **Subscription Method** | `method: "subscribe"` | `type: "subscribe"` |
| **Trading Pair (Subscribe)** | No separator: `BTCEUR` | Hyphen: `BTC-EUR` |
| **Trading Pair (Updates)** | Slash: `BTC/EUR` | Hyphen: `BTC-EUR` |
| **Price Data Type** | JSON number: `50000.00` | JSON string: `"50000.00"` |
| **Update Identifier** | `channel: "ticker"`, `type: "update"` | `type: "ticker"` |
| **Data Structure** | Array: `data: [...]` | Flat object |
| **Bid Field** | `bid` | `best_bid` |
| **Ask Field** | `ask` | `best_ask` |
| **Decimal Parsing** | Direct (JSON number) | Required (`InvariantCulture`) |

---

## ✅ Validation

### Build Status
```bash
dotnet build tests/Cryptar.Backend.Tests/
# → Success (0 errors)
```

### Contract Test Status
```bash
dotnet test --filter "FullyQualifiedName~ParseMessage"
# → 2/2 tests passed
# ✅ KrakenWebSocketClientTests.ParseMessage_ShouldHandleTickerMessage
# ✅ CoinbaseWebSocketClientTests.ParseMessage_ShouldHandleTickerMessage
```

---

## 📖 How to Use

### For Developers

**Reading the Spec**:
```bash
# View exchange contract specification
cat specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
```

**Running Contract Tests**:
```bash
# Run all contract tests
dotnet test --filter "FullyQualifiedName~ParseMessage"

# Run Kraken contract test only
dotnet test --filter "FullyQualifiedName~Kraken.ParseMessage"

# Run Coinbase contract test only
dotnet test --filter "FullyQualifiedName~Coinbase.ParseMessage"
```

### For QA/Testing

**Verify Message Formats**:
1. Capture real WebSocket message from exchange (e.g., via browser dev tools)
2. Compare to specification in `exchange-websocket-formats.md`
3. If format differs, update specification and tests
4. Ensure implementation matches updated spec

### When Exchange API Changes

**Process**:
1. **Update Spec**: Modify `exchange-websocket-formats.md` with new format
2. **Update Test**: Modify integration test to use new format
3. **Update Implementation**: Update exchange client parsing logic
4. **Run Tests**: Verify all tests pass
5. **Version Bump**: Update version history in spec (major version for breaking changes)

---

## 🎓 Example: Adding Binance

When adding Binance in the future:

1. **Research Binance WebSocket API**
2. **Add Binance Section** to `exchange-websocket-formats.md`
   - Connection details
   - Subscription format
   - Ticker update format
   - Error formats
3. **Add to Key Differences Table**
4. **Create Contract Test** in `BinanceWebSocketClientTests.cs`
5. **Implement Client** in `BinanceWebSocketClient.cs`
6. **Verify Tests Pass**

---

## 📋 Files Modified/Created

### Created (1 new file)
- ✅ `specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md` (680 lines)

### Modified (3 files)
- ✅ `tests/Cryptar.Backend.Tests/Integration/Exchanges/KrakenWebSocketClientTests.cs`
  - Added contract test documentation
  - Enhanced assertions with explanatory messages
  
- ✅ `tests/Cryptar.Backend.Tests/Integration/Exchanges/CoinbaseWebSocketClientTests.cs`
  - Added contract test documentation
  - Enhanced assertions with explanatory messages
  
- ✅ `specs/001-show-realtime-arbitrage/architecture.md`
  - Added contract spec references
  - Added price data type warning
  
- ✅ `README.md`
  - Updated project structure

---

## 🎉 Result

**Contract specifications are now:**
- ✅ **Documented** in a single, authoritative source
- ✅ **Verified** by integration tests
- ✅ **Referenced** in architecture documentation
- ✅ **Maintainable** with clear version history
- ✅ **Extensible** with template for new exchanges

**All tests passing:** 2/2 contract tests ✅

---

**Document Created**: October 10, 2025  
**Status**: ✅ **COMPLETE**  
**Maintained By**: Cryptar Development Team

