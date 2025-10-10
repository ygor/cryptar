# Quickstart: Real-Time Arbitrage Opportunity Display

**Date**: 2025-10-10  
**Feature**: 001-show-realtime-arbitrage  
**Purpose**: Manual validation steps to verify end-to-end functionality

## Overview

This guide provides step-by-step instructions to manually test the real-time arbitrage opportunity monitoring system. Follow these steps to verify that all components work together correctly and meet the <100ms latency requirement.

---

## Prerequisites

**System Requirements**:
- .NET 8.0 SDK installed
- Modern web browser (Chrome, Edge, Firefox - latest version)
- Internet connection for WebSocket access to Kraken and Coinbase

**Build & Run**:
```bash
# From repository root
cd src/Cryptar.Backend
dotnet run

# Backend should start on https://localhost:5001
# Frontend automatically served at https://localhost:5001
```

---

## Test 1: Application Startup

**Purpose**: Verify application starts successfully and establishes exchange connections.

**Steps**:
1. Start the backend application: `dotnet run`
2. Observe console output for startup logs
3. Navigate to `https://localhost:5001` in browser
4. Wait 5 seconds for page load and WebSocket connections

**Expected Results**:
```
✅ Console Output:
   [INFO] Starting Cryptar arbitrage monitor
   [INFO] Connecting to Kraken WebSocket: wss://ws.kraken.com/v2
   [INFO] Connecting to Coinbase WebSocket: wss://advanced-trade-ws.coinbase.com
   [INFO] Kraken WebSocket connected
   [INFO] Coinbase WebSocket connected
   [INFO] Subscribed to BTC/EUR ticker on Kraken
   [INFO] Subscribed to BTC-EUR ticker on Coinbase
   [INFO] SignalR hub listening on /arbitragehub

✅ Browser UI:
   - Page loads with dark blue-gray theme (#1e1e2e background)
   - "Cryptar - Real-Time Arbitrage Monitor" header displayed
   - Connection status indicators show:
     * Kraken: 🟢 Connected
     * Coinbase: 🟢 Connected
   - Empty opportunity list with message: "Waiting for opportunities..."
```

**Failure Scenarios**:
- ❌ If Kraken shows "Disconnected": Check internet connection, verify endpoint URL
- ❌ If Coinbase shows "Disconnected": Same as above
- ❌ If UI doesn't load: Check browser console for errors, verify backend is running

---

## Test 2: Real-Time Price Updates

**Purpose**: Verify that live prices stream from both exchanges and display in UI.

**Steps**:
1. Observe the price ticker section in UI
2. Watch for price updates (should update every 1-2 seconds)
3. Open browser DevTools > Console to see SignalR messages

**Expected Results**:
```
✅ UI Price Display:
   Kraken BTC/EUR:  €49,850.50  (updates live)
   Coinbase BTC/EUR: €49,920.75  (updates live)
   Current Spread:   0.14%       (calculated automatically)
   
   Timestamps under each price showing age (e.g., "2s ago")

✅ Console Logs (Backend):
   [DEBUG] Kraken price update: €49850.50 (sequence: 12345)
   [DEBUG] Coinbase price update: €49920.75 (sequence: 67890)
   [DEBUG] Spread calculated: 0.14% (below threshold)

✅ Browser Console (SignalR messages):
   SignalR: Received "PriceUpdated"
   {
     "krakenPrice": 49850.50,
     "coinbasePrice": 49920.75,
     "currentSpread": 0.14
   }
```

**Performance Check**:
- Measure time from backend log to UI update (should be <100ms)
- Use browser's Performance tab to record timeline
- Verify smooth updates without flickering

**Failure Scenarios**:
- ❌ Prices not updating: Check exchange connection status, restart if needed
- ❌ Only one price updates: One exchange disconnected, verify reconnection logic triggers

---

## Test 3: Arbitrage Opportunity Detection

**Purpose**: Verify system detects opportunities when spread ≥0.3% and calculates fees correctly.

**Steps**:
1. Wait for market conditions where spread exceeds 0.3%
   - Alternative: Temporarily lower threshold in config to 0.1% for testing
2. Observe opportunity card appears in UI
3. Verify all displayed fields are correct

**Expected Results**:
```
✅ Console Output:
   [INFO] Opportunity detected! Spread: 0.62%
   [INFO] Buy: Kraken €50,000.00, Sell: Coinbase €50,310.00
   [INFO] Gross profit: €310.00
   [INFO] Fees: €130.00 (Kraken) + €301.86 (Coinbase) = €431.86
   [INFO] Net profit: -€121.86 (UNPROFITABLE)

✅ UI Opportunity Card:
   ┌─────────────────────────────────────────┐
   │ 🔴 Opportunity #1  |  Now              │
   │ ─────────────────────────────────────── │
   │ Kraken:    €50,000.00 ← BUY            │
   │ Coinbase:  €50,310.00 ← SELL           │
   │ ─────────────────────────────────────── │
   │ Raw Spread:     0.62%                   │
   │ Gross Profit:   +€310.00                │
   │ Trading Fees:   -€431.86                │
   │ Net Profit:     -€121.86 🔴 LOSS       │
   └─────────────────────────────────────────┘
```

**Validation**:
- ✅ Red indicator (🔴) for unprofitable opportunities
- ✅ Green indicator (🟢) for profitable opportunities (if spread >0.86%)
- ✅ Calculation accuracy: Verify fees match 0.26% + 0.60% = 0.86%

**Failure Scenarios**:
- ❌ No opportunities detected: Market may be stable, lower threshold temporarily
- ❌ Wrong calculation: Check fee configuration in appsettings.json

---

## Test 4: Opportunity History

**Purpose**: Verify last 10 opportunities are displayed and maintained correctly.

**Steps**:
1. Wait for 5+ opportunities to be detected
2. Observe opportunity list in UI
3. Verify oldest opportunity disappears when 11th is added

**Expected Results**:
```
✅ UI Opportunity List:
   - Shows up to 10 opportunities maximum
   - Most recent at top (reverse chronological order)
   - Each opportunity has:
     * Unique timestamp
     * Full price and spread details
     * Net profit calculation
   - Smooth CSS animation when new opportunity slides in

✅ Console Output:
   [DEBUG] Added opportunity to history (count: 10)
   [DEBUG] Removed oldest opportunity (ID: xxx)
```

**Failure Scenarios**:
- ❌ More than 10 displayed: Circular buffer logic broken
- ❌ Duplicates: Opportunity ID generation or list management issue

---

## Test 5: Exchange Disconnection Handling

**Purpose**: Verify graceful handling when one exchange disconnects.

**Steps**:
1. Temporarily block Kraken WebSocket (browser DevTools > Network > Block request pattern `ws.kraken.com`)
2. Observe reconnection behavior
3. Verify UI shows appropriate warning

**Expected Results**:
```
✅ Console Output:
   [WARN] Kraken WebSocket disconnected: Connection lost
   [INFO] Reconnection attempt 1 of 3 (immediate)
   [INFO] Reconnection attempt 2 of 3 (immediate)
   [INFO] Reconnection attempt 3 of 3 (immediate)
   [INFO] Switching to exponential backoff
   [INFO] Reconnection attempt 4 (delay: 1s)
   [INFO] Reconnection attempt 5 (delay: 2s)
   ...

✅ UI Display:
   - Kraken status: 🟡 Reconnecting (attempt 4)
   - Coinbase status: 🟢 Connected
   - Warning banner: "⚠️ Arbitrage detection unavailable (Kraken disconnected)"
   - Only Coinbase prices updating
   - No new opportunities detected
```

**Reconnection Test**:
1. Unblock Kraken in DevTools
2. Wait for reconnection (should succeed within 10 seconds)
3. Verify status returns to 🟢 Connected
4. Verify opportunity detection resumes

**Failure Scenarios**:
- ❌ No reconnection attempts: Check reconnection policy configuration
- ❌ Immediate max retries: Exponential backoff not working

---

## Test 6: Staleness Detection

**Purpose**: Verify system rejects price data older than 2 seconds.

**Steps**:
1. Simulate stale data scenario (pause debugger or inject old timestamp)
2. Alternative: Wait during high network latency
3. Observe staleness warning in logs

**Expected Results**:
```
✅ Console Output:
   [WARN] Rejecting stale Kraken price update (age: 3.2s)
   [DEBUG] Using last known fresh price for calculations

✅ UI Display:
   - Price timestamp shows "Stale" or "3s ago" in red
   - If both prices stale: Disable opportunity detection
   - Warning: "⚠️ Stale price data detected"
```

**Failure Scenarios**:
- ❌ Stale prices used: Timestamp validation broken
- ❌ No warning: Logging or UI update issue

---

## Test 7: Performance Validation

**Purpose**: Verify end-to-end latency meets <100ms requirement.

**Tools Needed**:
- Browser DevTools > Performance profiler
- Backend logging with timestamps

**Steps**:
1. Enable performance profiling in browser
2. Start recording
3. Wait for opportunity detection
4. Stop recording
5. Analyze timeline

**Expected Results**:
```
✅ Latency Breakdown:
   1. Exchange → Backend:        <5ms (WebSocket receive)
   2. Backend Processing:        <3ms (spread calculation)
   3. SignalR Push:              <10ms (network)
   4. Blazor Render:             <50ms (UI update)
   ─────────────────────────────────────────
   Total End-to-End:            <100ms ✅

✅ Console Logs (with timestamp correlation IDs):
   [12:34:56.100] [Correlation: abc123] Kraken price received
   [12:34:56.102] [Correlation: abc123] Spread calculated: 0.62%
   [12:34:56.103] [Correlation: abc123] Opportunity detected
   [12:34:56.105] [Correlation: abc123] SignalR push initiated
   [12:34:56.150] [Correlation: abc123] Client rendered (browser log)
   
   Total: 50ms ✅ (well under 100ms target)
```

**Performance Metrics**:
- Backend processing: <5ms (hot path optimization)
- SignalR latency: <20ms (local network)
- Blazor render: <50ms (optimized diffing)

**Failure Scenarios**:
- ❌ >100ms total: Identify bottleneck in timeline, optimize hot path
- ❌ >50ms render: Check Blazor rendering optimizations (ShouldRender override, virtualization)

---

## Test 8: Dark UI Theme

**Purpose**: Verify UI styling matches specification.

**Steps**:
1. Inspect UI colors in browser
2. Use DevTools > Elements > Computed to check CSS values

**Expected Results**:
```
✅ Color Palette:
   - Background:      #1e1e2e (dark blue-gray)
   - Text:            #d4d4d4 (light gray)
   - Opportunity Card Background: #2a2a3e (slightly lighter)
   - Profitable:      #4ade80 (green)
   - Unprofitable:    #f87171 (red)
   - Borders:         #3a3a4e (subtle blue-gray)

✅ Typography:
   - Font: System font stack (Segoe UI, -apple-system, BlinkMacSystemFont)
   - Prices: Monospace font for alignment
   - Headers: Bold, larger size
```

**Accessibility**:
- Contrast ratio ≥ 4.5:1 for text (#d4d4d4 on #1e1e2e)
- Clear visual distinction between profit/loss

**Failure Scenarios**:
- ❌ Wrong colors: Check CSS file for hex values
- ❌ Poor contrast: Adjust text color for readability

---

## Test 9: Health Check Endpoint

**Purpose**: Verify health check exposes exchange connection status.

**Steps**:
1. Navigate to `https://localhost:5001/health`
2. Observe JSON response

**Expected Results**:
```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0123456",
  "entries": {
    "kraken_connection": {
      "status": "Healthy",
      "description": "Connected",
      "data": {
        "lastHeartbeat": "2025-10-10T12:34:56.789Z",
        "reconnectionAttempts": 0
      }
    },
    "coinbase_connection": {
      "status": "Healthy",
      "description": "Connected",
      "data": {
        "lastHeartbeat": "2025-10-10T12:34:57.123Z",
        "reconnectionAttempts": 0
      }
    }
  }
}
```

**Degraded State** (one exchange down):
```json
{
  "status": "Degraded",
  "entries": {
    "kraken_connection": {
      "status": "Unhealthy",
      "description": "Reconnecting",
      "data": {
        "reconnectionAttempts": 5,
        "lastError": "WebSocket connection closed"
      }
    },
    "coinbase_connection": {
      "status": "Healthy",
      "description": "Connected"
    }
  }
}
```

**Failure Scenarios**:
- ❌ Health check unreachable: Verify endpoint registration in Program.cs
- ❌ Incorrect status: Check ExchangeHealthCheck implementation

---

## Test 10: Complete User Flow

**Purpose**: End-to-end validation of complete user journey.

**Scenario**: Trader monitors market, sees opportunity, evaluates profitability.

**Steps**:
1. Open application in browser
2. Wait for connection establishment
3. Observe live price updates
4. When opportunity appears, review details
5. Check profitability (net profit after fees)
6. See opportunity in history list
7. Continue monitoring for additional opportunities

**Success Criteria**:
```
✅ User Experience:
   1. Application loads in <2 seconds
   2. Prices update smoothly (no lag or stuttering)
   3. Opportunities appear within <100ms of detection
   4. All calculations are accurate and clearly displayed
   5. UI is responsive and professional-looking
   6. Connection status always visible
   7. No JavaScript errors in console
   8. Smooth animations when opportunities appear
   9. Ability to scroll through historical opportunities
   10. Clear visual distinction between profitable and unprofitable
```

**User Feedback Questions**:
- Is the UI intuitive and easy to understand?
- Are profit/loss calculations clear?
- Is the dark theme comfortable for extended viewing?
- Are connection status indicators helpful?

---

## Performance Benchmarks

**Target Metrics** (from specification):
- ✅ Price ingestion: <5ms
- ✅ Spread calculation: <3ms
- ✅ UI render latency: <50ms
- ✅ Total end-to-end: <100ms
- ✅ Throughput: 1000+ updates/second
- ✅ Memory: <500MB
- ✅ CPU: <20% during monitoring

**Measurement Tools**:
- Backend: Serilog with performance metrics
- Frontend: Browser DevTools Performance profiler
- Load testing: Custom script to simulate high-frequency price updates

---

## Troubleshooting

**Common Issues**:

1. **WebSocket Connection Fails**
   - Check firewall settings
   - Verify internet connection
   - Ensure WSS (secure WebSocket) support in browser

2. **Slow UI Updates**
   - Check browser console for errors
   - Verify SignalR connection active
   - Disable browser extensions that might interfere

3. **Incorrect Calculations**
   - Verify fee configuration in appsettings.json
   - Check decimal precision (should be 2 decimal places for EUR)
   - Validate spread calculation formula

4. **Memory Leaks**
   - Check OpportunityHistory circular buffer (max 10 items)
   - Verify SignalR event handlers disposed properly
   - Monitor browser memory usage over time

---

## Sign-Off Checklist

Before marking feature as complete, verify:

- [ ] All 10 tests pass successfully
- [ ] Performance metrics meet requirements (<100ms end-to-end)
- [ ] No console errors (backend or frontend)
- [ ] Dark theme renders correctly across browsers
- [ ] Exchange connection handling is robust
- [ ] Opportunity calculations are accurate
- [ ] UI is smooth and responsive (60 FPS)
- [ ] Health check endpoint functional
- [ ] Documentation is complete
- [ ] Code meets constitutional principles (TDD, performance-first, observability)

---

## Summary

**10 Manual Test Scenarios**: All must pass for feature completion

**Estimated Test Time**: 30-45 minutes for complete validation

**Next Steps After Passing**:
1. Run automated test suite (xUnit, Playwright)
2. Conduct performance benchmarking (BenchmarkDotNet)
3. Review with stakeholders
4. Deploy to staging environment
5. Monitor production metrics

**Ready for**: Task generation and implementation via `/tasks` command

