# Bitvavo WebSocket v2 Ticker Contract

**Exchange**: Bitvavo  
**Protocol**: WebSocket v2  
**Endpoint**: `wss://ws.bitvavo.com/v2/`  
**Authentication**: Not required (public feed)  
**Documentation**: https://docs.bitvavo.com/#tag/Websocket

---

## Connection

### Establishing Connection

```javascript
const ws = new WebSocket('wss://ws.bitvavo.com/v2/');
```

No authentication required for public ticker feeds.

---

## Subscription

### Subscribe to Ticker Channel

**Client → Server**:
```json
{
  "action": "subscribe",
  "channels": [
    {
      "name": "ticker",
      "markets": ["BTC-EUR", "ETH-EUR", "BTC-USD", "ETH-USD"]
    }
  ]
}
```

**Required Fields**:
- `action`: Must be "subscribe"
- `channels`: Array of channel subscriptions
- `channels[].name`: Must be "ticker"
- `channels[].markets`: Array of trading pairs in hyphenated format (e.g., "BTC-EUR")

### Subscription Success Response

**Server → Client**:
```json
{
  "event": "subscribed",
  "subscriptions": {
    "ticker": ["BTC-EUR", "ETH-EUR", "BTC-USD", "ETH-USD"]
  }
}
```

### Subscription Error Response

**Server → Client**:
```json
{
  "event": "error",
  "errorCode": 301,
  "message": "Market BTC-GBP does not exist"
}
```

**Common Error Codes**:
- `301`: Invalid market (trading pair not found)
- `302`: Invalid channel (subscription type not supported)
- `400`: Rate limit exceeded (90 messages/minute per connection)

---

## Ticker Messages

### Message Structure

**Server → Client**:
```json
{
  "event": "ticker",
  "market": "BTC-EUR",
  "timestamp": 1638360123456,
  "bestBid": "50000.00",
  "bestBidSize": "0.5",
  "bestAsk": "50050.00",
  "bestAskSize": "0.3",
  "lastPrice": "50025.00",
  "volume": "123.45",
  "volumeQuote": "6172500.00",
  "open": "49000.00",
  "high": "51000.00",
  "low": "48500.00"
}
```

### Contract Requirements

**MUST have** (Required for arbitrage):
- ✅ `event`: String, must equal "ticker"
- ✅ `market`: String, trading pair in hyphenated format (e.g., "BTC-EUR", "ETH-USD")
- ✅ `timestamp`: Integer, Unix timestamp in milliseconds (e.g., 1638360123456)
- ✅ `bestBid`: String decimal, highest buy price (e.g., "50000.00")
- ✅ `bestAsk`: String decimal, lowest sell price (e.g., "50050.00")

**MAY have** (Optional, not used for arbitrage):
- `bestBidSize`: String decimal, size at best bid
- `bestAskSize`: String decimal, size at best ask
- `lastPrice`: String decimal, last traded price
- `volume`: String decimal, 24h base currency volume
- `volumeQuote`: String decimal, 24h quote currency volume
- `open`: String decimal, 24h opening price
- `high`: String decimal, 24h high price
- `low`: String decimal, 24h low price

### Data Types

- `event`: String literal "ticker"
- `market`: String (trading pair identifier, hyphenated format)
- `timestamp`: JSON number (integer, milliseconds since Unix epoch)
- `bestBid`: JSON string (decimal with up to 8 decimal places, e.g., "50000.00")
- `bestAsk`: JSON string (decimal with up to 8 decimal places, e.g., "50050.00")

### Invariants

1. **Spread is Non-Negative**: `parseFloat(bestAsk) >= parseFloat(bestBid)`
   - If violated, message is malformed (reject)

2. **Prices are Positive**: `parseFloat(bestBid) > 0 && parseFloat(bestAsk) > 0`
   - Zero prices indicate no liquidity (reject)

3. **Timestamp is Recent**: `timestamp` should be within ±5 seconds of current time
   - Accounts for clock skew and network latency
   - Messages >5 seconds old are rejected as stale

4. **Market Format**: `market` must match pattern `^[A-Z]{3,4}-[A-Z]{3}$`
   - Examples: BTC-EUR, ETH-USD, USDT-USD
   - No spaces, lowercase, or other separators

---

## Trading Pair Format

**Bitvavo Format**: Hyphenated, standard symbols (e.g., "BTC-EUR", "ETH-USD")

**Differences from Other Exchanges**:
- ✅ Same as Coinbase: "BTC-EUR" (hyphenated)
- ❌ Different from Kraken v2: "BTC/EUR" (slash separator)
- ✅ Uses "BTC" (not "XBT" like old Kraken format)

**Normalization**:
```
Bitvavo "BTC-EUR" → Internal "BTC/EUR" (replace hyphen with slash)
Bitvavo "ETH-USD" → Internal "ETH/USD"
```

---

## Update Frequency

**Rate**: Variable, based on market activity
- Typically 1-10 updates/second per trading pair during normal market conditions
- Up to 100+ updates/second during high volatility

**Latency**: ~20-100ms from exchange price change to WebSocket message delivery

---

## Heartbeat / Keep-Alive

**Bitvavo Behavior**:
- No explicit ping/pong mechanism required
- Server sends ticker updates when prices change
- Connection may drop after ~60 seconds of inactivity (no price changes)

**Recommendation**: Implement 30-second ping timer to keep connection alive during low-activity periods.

---

## Error Handling

### Connection Errors

**Disconnection Scenarios**:
1. Server closes connection (network issue, server restart)
2. Client closes connection (intentional disconnect)
3. Rate limit exceeded (90 messages/minute)

**Reconnection Strategy**:
- 3 immediate reconnection attempts
- Then exponential backoff: 1s, 2s, 4s, 8s, 16s, max 32s
- Retry indefinitely until connection restored

### Message Parsing Errors

**Invalid Message Handling**:
- Log error with message content and correlation ID
- Discard invalid message
- Continue processing subsequent messages
- Do NOT disconnect on single invalid message

---

## Contract Test Examples

**Valid Examples**:
- `valid-ticker-btc-eur.json`: Standard BTC-EUR ticker update
- `valid-ticker-eth-usd.json`: Standard ETH-USD ticker update
- `valid-ticker-minimal.json`: Minimal required fields only

**Invalid Examples** (must be rejected):
- `invalid-missing-event.json`: Missing `event` field
- `invalid-missing-market.json`: Missing `market` field
- `invalid-missing-timestamp.json`: Missing `timestamp` field
- `invalid-missing-bid.json`: Missing `bestBid` field
- `invalid-missing-ask.json`: Missing `bestAsk` field
- `invalid-bid-zero.json`: Bid price is zero (no liquidity)
- `invalid-ask-less-than-bid.json`: Ask < Bid (negative spread)
- `invalid-old-timestamp.json`: Timestamp >5 seconds old (stale data)
- `invalid-malformed-market.json`: Market format incorrect (e.g., "BTC/EUR" instead of "BTC-EUR")

---

## Bitvavo-Specific Notes

1. **Timestamp Format**: Unix timestamp in **milliseconds** (not seconds)
   - Conversion: `DateTimeOffset.FromUnixTimeMilliseconds(timestamp)`

2. **String Decimals**: Prices are JSON strings, not numbers
   - Prevents floating-point precision loss
   - Parse with `decimal.Parse(price, CultureInfo.InvariantCulture)`

3. **Hyphenated Pairs**: Uses hyphen separator (same as Coinbase)
   - Simplifies mapping (no XBT → BTC conversion needed)

4. **No Snapshot/Update Split**: All ticker messages are "updates"
   - Simpler than Kraken v2 (which has `type: "snapshot"` and `type: "update"`)

5. **Rate Limiting**: 90 messages/minute per connection
   - With 4 trading pairs × ~10 updates/sec = ~2400 messages/minute
   - **Risk**: May exceed rate limit during high volatility
   - **Mitigation**: Monitor message rate, implement throttling if needed

---

## Comparison with Other Exchanges

| Feature | Kraken v2 | Coinbase | Bitvavo |
|---------|-----------|----------|---------|
| Event Field | `channel: "ticker"` | `type: "ticker"` | `event: "ticker"` |
| Trading Pair Format | `BTC/EUR` (slash) | `BTC-EUR` (hyphen) | `BTC-EUR` (hyphen) |
| Timestamp | None (manual) | ISO 8601 string | Unix timestamp (ms) |
| Bid Field | `bid` (number) | `best_bid` (string) | `bestBid` (string) |
| Ask Field | `ask` (number) | `best_ask` (string) | `bestAsk` (string) |
| Snapshot/Update | Yes (two types) | No | No |
| Complexity | Medium | Low | Low |

**Adapter Compatibility**: Bitvavo is most similar to Coinbase (both use hyphenated pairs, string decimals, no snapshot/update split). Should be straightforward to implement using Coinbase adapter as template.

---

**Contract Version**: 1.0  
**Last Updated**: 2025-10-11  
**Exchange API Version**: Bitvavo WebSocket v2

