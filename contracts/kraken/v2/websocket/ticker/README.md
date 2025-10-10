# Exchange WebSocket Message Format Specifications

**Version**: 1.0.0  
**Date**: October 10, 2025  
**Status**: Production  
**Purpose**: Document exact 3rd-party exchange message formats for contract testing

---

## Table of Contents

1. [Kraken WebSocket v2 API](#kraken-websocket-v2-api)
2. [Coinbase WebSocket API](#coinbase-websocket-api)
3. [Contract Test Requirements](#contract-test-requirements)
4. [Version History](#version-history)

---

## Kraken WebSocket v2 API

**Base URL**: `wss://ws.kraken.com/v2`  
**Documentation**: https://docs.kraken.com/websockets-v2/

### Connection

**WebSocket URL**: `wss://ws.kraken.com/v2`

**Protocol**: WebSocket (WSS)

**Authentication**: None (public ticker channel)

---

### Subscription Request

**Direction**: Client → Server

**Format**:
```json
{
  "method": "subscribe",
  "params": {
    "channel": "ticker",
    "symbol": ["BTC/EUR"]
  }
}
```

**Fields**:
- `method` (string, required): Must be `"subscribe"`
- `params` (object, required):
  - `channel` (string, required): Must be `"ticker"` for price data
  - `symbol` (array of strings, required): Trading pairs in Kraken format (WITH slash)
    - Example: `"BTC/EUR"` → `"BTC/EUR"` (Kraken v2 uses BTC)

**Trading Pair Format**: Standard format with slash separator (e.g., `BTC/EUR`, `ETH/USD`)

**⚠️ Important**: Kraken WebSocket v2 uses `BTC` for Bitcoin (not `XBT` as in v1 REST API). The symbol format includes the slash separator.

---

### Subscription Confirmation

**Direction**: Server → Client

**Format**:
```json
{
  "method": "subscribe",
  "result": {
    "channel": "ticker",
    "snapshot": true,
    "symbol": "BTC/EUR"
  },
  "success": true,
  "time_in": "2025-10-10T12:00:00.000000Z",
  "time_out": "2025-10-10T12:00:00.000000Z"
}
```

**Fields**:
- `method` (string): `"subscribe"`
- `result` (object):
  - `channel` (string): `"ticker"`
  - `snapshot` (boolean): Whether initial snapshot is included
  - `symbol` (string): Trading pair in slash format
- `success` (boolean): `true` if subscription successful
- `time_in` (string): ISO 8601 timestamp
- `time_out` (string): ISO 8601 timestamp

---

### Ticker Update Message

**Direction**: Server → Client

**Format**:
```json
{
  "channel": "ticker",
  "type": "update",
  "data": [
    {
      "symbol": "BTC/EUR",
      "bid": 50000.00,
      "bid_qty": 1.23456789,
      "ask": 50005.00,
      "ask_qty": 2.34567890,
      "last": 50002.50,
      "volume": 123.45678901,
      "vwap": 50001.25,
      "low": 49500.00,
      "high": 50500.00,
      "change": 250.00,
      "change_pct": 0.50
    }
  ]
}
```

**⚠️ CONTRACT TEST REFERENCE**: This exact JSON format MUST be used in contract tests. Copy this example directly into test fixtures to ensure contract adherence.

**Fields** (only fields we use are listed):
- `channel` (string, required): Must be `"ticker"`
- `type` (string, required): Either `"snapshot"` (initial data) or `"update"` (subsequent updates)
- `data` (array, required): Array of ticker objects
  - `symbol` (string, required): Trading pair with slash (e.g., `"BTC/EUR"` for Bitcoin)
  - `bid` (number, required): Best bid price
  - `ask` (number, required): Best ask price
  - Other fields (not used by Cryptar): `bid_qty`, `ask_qty`, `last`, `volume`, `vwap`, `low`, `high`, `change`, `change_pct`

**Data Types**:
- Prices: JSON number (not string)
- Symbol: string with slash separator

**Validation Rules**:
1. `channel` must equal `"ticker"`
2. `type` must equal `"update"`
3. `data` must be an array (even for single update)
4. `bid` must be a positive number
5. `ask` must be a positive number
6. `ask` must be greater than or equal to `bid`

---

### Canonical Test Examples

**Purpose**: These examples are the **SINGLE SOURCE OF TRUTH** for contract tests. They are stored as separate JSON files and loaded by tests at runtime.

**Location**: `specs/001-show-realtime-arbitrage/contracts/./`

#### Valid Examples

| File | Description | Expected Behavior |
|------|-------------|-------------------|
| [`valid-ticker-minimal.json`](./valid-ticker-minimal.json) | Minimal valid ticker update with BTC/EUR | ✅ Parse success, returns `TradingPair="BTC/EUR"` |
| [`valid-ticker-snapshot.json`](./valid-ticker-snapshot.json) | Initial snapshot message with BTC/EUR | ✅ Parse success, returns `TradingPair="BTC/EUR"` |

#### Invalid Examples

| File | Violation | Expected Behavior |
|------|-----------|-------------------|
| [`invalid-missing-channel.json`](./invalid-missing-channel.json) | Missing `channel` field | ❌ Parse returns null |
| [`invalid-wrong-channel.json`](./invalid-wrong-channel.json) | `channel` != "ticker" | ❌ Parse returns null |
| [`invalid-bid-zero.json`](./invalid-bid-zero.json) | `bid` = 0 (must be positive) | ❌ Parse returns null |
| [`invalid-ask-less-than-bid.json`](./invalid-ask-less-than-bid.json) | `ask` < `bid` (market invariant) | ❌ Parse returns null |

**⚠️ CRITICAL**: Contract tests load JSON directly from these files. If you modify a JSON file, tests will automatically use the new version. See [`examples/README.md`](examples/README.md) for details.

---

### Heartbeat Message

**Direction**: Server → Client

**Format**:
```json
{
  "channel": "heartbeat"
}
```

**Purpose**: Keep-alive message, can be ignored

---

### Error Message

**Direction**: Server → Client

**Format**:
```json
{
  "method": "subscribe",
  "error": "Unknown symbol",
  "success": false,
  "time_in": "2025-10-10T12:00:00.000000Z",
  "time_out": "2025-10-10T12:00:00.000000Z"
}
```

**Fields**:
- `error` (string): Error description
- `success` (boolean): `false`

---

### Example Real Message

```json
{
  "channel": "ticker",
  "type": "update",
  "data": [
    {
      "symbol": "BTC/EUR",
      "bid": 85432.10,
      "ask": 85437.50
    }
  ]
}
```

---

## Coinbase WebSocket API

**Base URL**: `wss://ws-feed.exchange.coinbase.com`  
**Documentation**: https://docs.cloud.coinbase.com/exchange/docs/websocket-overview

---

### Canonical Test Examples

**Purpose**: These examples are the **SINGLE SOURCE OF TRUTH** for contract tests. They are stored as separate JSON files and loaded by tests at runtime.

**Location**: `specs/001-show-realtime-arbitrage/contracts/../../../../../../coinbase/websocket/ticker/`

#### Valid Examples

| File | Description | Expected Behavior |
|------|-------------|-------------------|
| [`valid-ticker-minimal.json`](../../../../../../coinbase/websocket/ticker/valid-ticker-minimal.json) | Minimal valid ticker with BTC-EUR | ✅ Parse success, returns `TradingPair="BTC/EUR"` |

#### Invalid Examples

| File | Violation | Expected Behavior |
|------|-----------|-------------------|
| [`invalid-wrong-type.json`](../../../../../../coinbase/websocket/ticker/invalid-wrong-type.json) | `type` != "ticker" | ❌ Parse returns null |
| [`invalid-empty-product-id.json`](../../../../../../coinbase/websocket/ticker/invalid-empty-product-id.json) | Empty `product_id` | ❌ Parse returns null |
| [`invalid-bid-zero.json`](../../../../../../coinbase/websocket/ticker/invalid-bid-zero.json) | `best_bid` = 0 (must be positive) | ❌ Parse returns null |
| [`invalid-ask-less-than-bid.json`](../../../../../../coinbase/websocket/ticker/invalid-ask-less-than-bid.json) | `best_ask` < `best_bid` (market invariant) | ❌ Parse returns null |

**⚠️ CRITICAL**: Contract tests load JSON directly from these files. If you modify a JSON file, tests will automatically use the new version. See [`examples/README.md`](examples/README.md) for details.

---

### Connection

**WebSocket URL**: `wss://ws-feed.exchange.coinbase.com`

**Protocol**: WebSocket (WSS)

**Authentication**: None (public ticker channel)

---

### Subscription Request

**Direction**: Client → Server

**Format**:
```json
{
  "type": "subscribe",
  "product_ids": ["BTC-EUR"],
  "channels": ["ticker"]
}
```

**Fields**:
- `type` (string, required): Must be `"subscribe"`
- `product_ids` (array of strings, required): Trading pairs in Coinbase format (hyphen separator)
  - Example: `"BTC/EUR"` → `"BTC-EUR"`
- `channels` (array of strings, required): Channels to subscribe to
  - For price data: `["ticker"]`

**Trading Pair Format**: Hyphen separator (e.g., `BTC-EUR`, `ETH-USD`)

---

### Subscription Confirmation

**Direction**: Server → Client

**Format**:
```json
{
  "type": "subscriptions",
  "channels": [
    {
      "name": "ticker",
      "product_ids": ["BTC-EUR"]
    }
  ]
}
```

**Fields**:
- `type` (string): `"subscriptions"`
- `channels` (array): Array of subscription objects
  - `name` (string): Channel name
  - `product_ids` (array): Subscribed product IDs

---

### Ticker Update Message

**Direction**: Server → Client

**Format**:
```json
{
  "type": "ticker",
  "sequence": 123456789,
  "product_id": "BTC-EUR",
  "price": "50100.00",
  "open_24h": "49500.00",
  "volume_24h": "1234.56789012",
  "low_24h": "49000.00",
  "high_24h": "50500.00",
  "volume_30d": "123456.78901234",
  "best_bid": "50100.00",
  "best_ask": "50105.00",
  "side": "buy",
  "time": "2025-10-10T12:00:00.000000Z",
  "trade_id": 12345678,
  "last_size": "0.12345678"
}
```

**Fields** (only fields we use are listed):
- `type` (string, required): Must be `"ticker"`
- `product_id` (string, required): Trading pair with hyphen (e.g., `"BTC-EUR"`)
- `best_bid` (string, required): Best bid price as string
- `best_ask` (string, required): Best ask price as string
- `time` (string, required): ISO 8601 timestamp
- Other fields (not used by Cryptar): `sequence`, `price`, `open_24h`, `volume_24h`, `low_24h`, `high_24h`, `volume_30d`, `side`, `trade_id`, `last_size`

**Data Types**:
- Prices: JSON string (not number) - requires decimal parsing
- Product ID: string with hyphen separator
- Time: ISO 8601 string

**Validation Rules**:
1. `type` must equal `"ticker"`
2. `product_id` must match expected format (BASE-QUOTE)
3. `best_bid` must be a parseable decimal string
4. `best_ask` must be a parseable decimal string
5. Parsed `best_ask` must be greater than or equal to parsed `best_bid`
6. `time` must be valid ISO 8601 timestamp

**Important**: Coinbase sends prices as **strings**, not numbers. Must use `decimal.TryParse()` with `CultureInfo.InvariantCulture`.

---

### Heartbeat Message

**Direction**: Server → Client

**Format**:
```json
{
  "type": "heartbeat",
  "sequence": 123456789,
  "last_trade_id": 12345678,
  "product_id": "BTC-EUR",
  "time": "2025-10-10T12:00:00.000000Z"
}
```

**Purpose**: Keep-alive message, can be ignored

---

### Error Message

**Direction**: Server → Client

**Format**:
```json
{
  "type": "error",
  "message": "Failed to subscribe",
  "reason": "product_id not found"
}
```

**Fields**:
- `type` (string): `"error"`
- `message` (string): Error description
- `reason` (string): Detailed reason

---

### Example Real Message

```json
{
  "type": "ticker",
  "product_id": "BTC-EUR",
  "best_bid": "85432.10",
  "best_ask": "85437.50",
  "time": "2025-10-10T18:47:00.123456Z"
}
```

---

## Contract Test Requirements

### Explicit Contract Validation

**Test Suite**: `tests/Cryptar.Backend.Tests/Contract/`

All contract tests explicitly validate implementation adherence to this specification. Each test:
1. **References this specification** in XML documentation
2. **Tests a specific contract requirement** (structure, types, validation)
3. **Uses contract terminology** ("per contract", "contract violation")
4. **Provides clear failure messages** explaining the contract breach

**Current Results**: 23/31 tests passing (see `CONTRACT_TEST_RESULTS.md` for details)

### Integration Test Validation

All integration tests MUST verify the following for each exchange:

#### Kraken Tests

1. **Subscription Message Format**:
   ```csharp
   var expectedJson = @"{
       ""method"": ""subscribe"",
       ""params"": {
           ""channel"": ""ticker"",
           ""symbol"": [""BTCEUR""]
       }
   }";
   ```

2. **Ticker Update Parsing**:
   ```csharp
   var krakenTickerMessage = @"{
       ""channel"": ""ticker"",
       ""type"": ""update"",
       ""data"": [
           {
               ""symbol"": ""BTC/EUR"",
               ""bid"": 50000.00,
               ""ask"": 50005.00
           }
       ]
   }";
   
   var update = client.ParseMessage(krakenTickerMessage);
   
   update.Should().NotBeNull();
   update.Exchange.Should().Be("Kraken");
   update.TradingPair.Should().Be("BTC/EUR");
   update.BidPrice.Should().Be(50000.00m);
   update.AskPrice.Should().Be(50005.00m);
   ```

3. **Field Type Validation**:
   - Prices must be JSON numbers (not strings)
   - Symbol must use slash separator in ticker updates
   - Channel must be "ticker"
   - Type must be "update"

#### Coinbase Tests

1. **Subscription Message Format**:
   ```csharp
   var expectedJson = @"{
       ""type"": ""subscribe"",
       ""product_ids"": [""BTC-EUR""],
       ""channels"": [""ticker""]
   }";
   ```

2. **Ticker Update Parsing**:
   ```csharp
   var coinbaseTickerMessage = @"{
       ""type"": ""ticker"",
       ""product_id"": ""BTC-EUR"",
       ""best_bid"": ""50100.00"",
       ""best_ask"": ""50105.00"",
       ""time"": ""2025-10-10T12:00:00.000000Z""
   }";
   
   var update = client.ParseMessage(coinbaseTickerMessage);
   
   update.Should().NotBeNull();
   update.Exchange.Should().Be("Coinbase");
   update.TradingPair.Should().Be("BTC/EUR");
   update.BidPrice.Should().Be(50100.00m);
   update.AskPrice.Should().Be(50105.00m);
   ```

3. **Field Type Validation**:
   - Prices must be JSON strings (require parsing)
   - Product ID must use hyphen separator
   - Type must be "ticker"
   - Must use `InvariantCulture` for decimal parsing

---

## Key Differences Between Exchanges

| Aspect | Kraken | Coinbase |
|--------|--------|----------|
| **Subscription Method** | `method: "subscribe"` | `type: "subscribe"` |
| **Trading Pair Format (Subscribe)** | No separator: `BTCEUR` | Hyphen: `BTC-EUR` |
| **Trading Pair Format (Updates)** | Slash: `BTC/EUR` | Hyphen: `BTC-EUR` |
| **Price Data Type** | JSON number: `50000.00` | JSON string: `"50000.00"` |
| **Update Identifier** | `channel: "ticker"`, `type: "update"` | `type: "ticker"` |
| **Data Structure** | Array: `data: [...]` | Flat object |
| **Bid Field Name** | `bid` | `best_bid` |
| **Ask Field Name** | `ask` | `best_ask` |
| **Decimal Parsing** | Direct (JSON number) | Required (`InvariantCulture`) |

---

## Version History

### 1.0.0 (October 10, 2025)
- Initial specification
- Documented Kraken WebSocket v2 API format
- Documented Coinbase WebSocket API format
- Added contract test requirements
- Identified key differences between exchanges

### Future Versions
- **1.1.0**: Add Binance format when implemented
- **1.2.0**: Add Bitstamp format when implemented
- **2.0.0**: Breaking changes if exchange APIs change

---

## Maintenance Guidelines

### When Exchange APIs Change

1. **Update this document** with new format
2. **Update integration tests** to match new format
3. **Update exchange client** implementation
4. **Run all tests** to verify compatibility
5. **Increment version number** (major version for breaking changes)

### Adding New Exchanges

1. **Document message format** in new section
2. **Create contract test** following existing patterns
3. **Add to Key Differences** table
4. **Update Version History**

---

## References

- **Kraken API Documentation**: https://docs.kraken.com/websockets-v2/
- **Coinbase API Documentation**: https://docs.cloud.coinbase.com/exchange/docs/websocket-overview
- **Implementation**: `src/Cryptar.Backend/Exchanges/`
- **Tests**: `tests/Cryptar.Backend.Tests/Integration/Exchanges/`

---

**Document Status**: ✅ **ACTIVE**  
**Last Updated**: October 10, 2025  
**Maintained By**: Cryptar Development Team

