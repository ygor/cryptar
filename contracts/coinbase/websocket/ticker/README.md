# Coinbase WebSocket Ticker Contract

**API**: Coinbase WebSocket Feed  
**Channel**: ticker  
**URL**: `wss://ws-feed.exchange.coinbase.com`  
**Documentation**: https://docs.cloud.coinbase.com/exchange/docs/websocket-overview

---

## 📋 **Message Format**

### Ticker Update Message

**Direction**: Server → Client

**Format**:
```json
{
  "type": "ticker",
  "product_id": "BTC-EUR",
  "price": "50000.50",
  "best_bid": "50000.00",
  "best_ask": "50005.00",
  "time": "2025-10-10T12:00:00.000000Z"
}
```

**Fields** (only fields we use are listed):
- `type` (string, required): Must be `"ticker"`
- `product_id` (string, required): Trading pair in Coinbase format (e.g., `"BTC-EUR"` with hyphen)
- `best_bid` (string, required): Best bid price as string
- `best_ask` (string, required): Best ask price as string

**Data Types**:
- Prices: JSON **string** (not number) - must convert to decimal
- Product ID: string with hyphen separator (e.g., `"BTC-EUR"`, not `"BTC/EUR"`)

---

## 📂 **Contract Examples**

**Purpose**: These examples are the **SINGLE SOURCE OF TRUTH** for contract tests.

### Valid Examples

| File | Description | Expected Behavior |
|------|-------------|-------------------|
| [`valid-ticker-minimal.json`](./valid-ticker-minimal.json) | Minimal valid ticker with BTC-EUR | ✅ Parse success, returns `TradingPair="BTC/EUR"` |

### Invalid Examples

| File | Violation | Expected Behavior |
|------|-----------|-------------------|
| [`invalid-wrong-type.json`](./invalid-wrong-type.json) | `type` != "ticker" | ❌ Parse returns null |
| [`invalid-empty-product-id.json`](./invalid-empty-product-id.json) | Empty `product_id` field | ❌ Parse returns null |
| [`invalid-bid-zero.json`](./invalid-bid-zero.json) | `best_bid` = "0" (must be positive) | ❌ Parse returns null |
| [`invalid-ask-less-than-bid.json`](./invalid-ask-less-than-bid.json) | `best_ask` < `best_bid` (market invariant) | ❌ Parse returns null |

---

## ✅ **Contract Rules**

### 1. Message Structure
- `type` field must equal `"ticker"`
- `product_id` field must be non-empty string
- `best_bid` and `best_ask` must be present

### 2. Data Type Validation
- Prices are strings (e.g., `"50000.00"`)
- Must convert to decimal for calculations
- Product ID uses hyphen separator

### 3. Business Rules
- `best_bid` must be positive (> 0)
- `best_ask` must be positive (> 0)
- `best_ask` must be >= `best_bid` (market invariant)
- `product_id` must not be empty

### 4. Symbol Format Conversion
- Coinbase uses hyphen: `"BTC-EUR"`
- Internal format uses slash: `"BTC/EUR"`
- Parser must convert on ingestion

---

## 🔗 **Related**

- [Kraken Ticker Contract](../../kraken/v2/websocket/ticker/README.md)
- [Contract Testing Approach](../../../../CONTRACT_TESTING_APPROACH.md)
- Implementation: `src/Cryptar.Backend/Exchanges/CoinbaseWebSocketClient.cs`
- Tests: `tests/Cryptar.Backend.Tests/Contract/CoinbaseWebSocketContractTests.cs`

