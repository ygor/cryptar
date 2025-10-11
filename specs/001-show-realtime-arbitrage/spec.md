# Feature Specification: Real-Time Arbitrage Opportunity Display

**Feature Branch**: `001-show-realtime-arbitrage`  
**Created**: 2025-10-10  
**Status**: Draft  
**Input**: User description: "show REALTIME arbitrage opportunities from the Kraken and Coinbase exchanges. Leverage their websocket feeds. Start with BTC/EUR trading pair only. Don't implement an API-based fallback. Make sure it is low-latency and highly performant. Also include a simple, but slick, black, UI to show the opportunties in realtime."

## Execution Flow (main)
```
1. Parse user description from Input
   → If empty: ERROR "No feature description provided"
2. Extract key concepts from description
   → Identify: actors, actions, data, constraints
3. For each unclear aspect:
   → Mark with [NEEDS CLARIFICATION: specific question]
4. Fill User Scenarios & Testing section
   → If no clear user flow: ERROR "Cannot determine user scenarios"
5. Generate Functional Requirements
   → Each requirement must be testable
   → Mark ambiguous requirements
6. Identify Key Entities (if data involved)
7. Run Review Checklist
   → If any [NEEDS CLARIFICATION]: WARN "Spec has uncertainties"
   → If implementation details found: ERROR "Remove tech details"
8. Return: SUCCESS (spec ready for planning)
```

---

## ⚡ Quick Guidelines
- ✅ Focus on WHAT users need and WHY
- ❌ Avoid HOW to implement (no tech stack, APIs, code structure)
- 👥 Written for business stakeholders, not developers

---

## Clarifications

### Session 2025-10-10
- Q: What is the target platform for the real-time arbitrage UI? → A: Desktop web browser (single-page web app, responsive design)
- Q: What is the minimum spread percentage to identify an arbitrage opportunity? → A: 0.3% spread (balanced, covers typical exchange fees)
- Q: How should the system handle WebSocket disconnections and reconnection attempts? → A: Fast retry with backoff (3 immediate retries, then exponential backoff, indefinite)
- Q: What is the maximum age for price data before it should be rejected as too stale? → A: Use exchange timestamp when available (Coinbase provides it). Show info notice >2s (prices may be stable), warning >5s (connection issue). This distinguishes between stable prices vs stale data.
- Q: When one exchange's WebSocket connection fails (but the other remains connected), what should the system do? → A: Continue monitoring with single exchange (show warning, no arbitrage possible)
- Q: Should the UI show only current live opportunities, or also display historical opportunities from the past session? → A: Recent history (show last 10 opportunities from current session, keep in memory)
- Q: Do Kraken and Coinbase WebSocket price feeds require authentication, or are they public feeds? → A: Public feeds (no authentication required for price data)
- Q: Should the UI display estimated profit after exchange trading fees, or just show the raw price spread? → A: Both (show raw spread + profit after actual exchange fees, not estimates)
- Q: What specific dark color palette should the UI use? → A: Dark blue-gray (#1e1e2e background, #d4d4d4 text, modern developer theme)
- Q: What constitutes an "opportunity" in the stream of 10? → A: Every price comparison (positive, negative, zero spread) - show all
- Q: How should viable opportunities (≥0.3% spread) be visually distinguished from non-viable comparisons? → A: Color coding (green for viable, gray/muted for non-viable)
- Q: When should a new price comparison be added to the stream of 10? → A: On every price update from either exchange (high frequency)
- Q: How should negative net profit comparisons (where fees exceed the spread) be displayed? → A: Red tones to indicate loss potential (distinct from green viable and gray non-viable)
- Q: In the rolling window of 10 price comparisons, where should the newest comparison appear? → A: Top of the list (newest first, like a feed/timeline)

---

## User Scenarios & Testing *(mandatory)*

### Primary User Story
A crypto trader opens the arbitrage monitoring application to identify profitable trading opportunities in real-time. The system continuously streams price data from Kraken and Coinbase exchanges for the BTC/EUR trading pair. When prices diverge sufficiently between exchanges, the system displays the opportunity with relevant details (price difference, percentage spread, potential profit). The trader can instantly see which exchange has the lower price (buy side) and which has the higher price (sell side), enabling quick decision-making.

### Acceptance Scenarios
1. **Given** the application is launched, **When** WebSocket connections establish to both exchanges, **Then** live BTC/EUR prices stream and display with sub-100ms latency from price update to screen refresh
2. **Given** BTC/EUR prices are streaming, **When** Kraken price is €50,000 and Coinbase price is €50,300 (0.6% spread with positive profit after fees), **Then** a price comparison displays in green tones to indicate a viable opportunity
3. **Given** prices are streaming, **When** spread is 0.2% (below 0.3% threshold but still positive profit after fees), **Then** the comparison displays in gray/muted tones to indicate it is non-viable but not a loss
4. **Given** prices are streaming, **When** spread is 0.1% (fees exceed spread resulting in negative net profit), **Then** the comparison displays in red tones to indicate potential loss
5. **Given** prices are updating rapidly, **When** multiple price updates arrive within milliseconds, **Then** the UI updates smoothly without flickering or lag, showing the last 10 price comparisons with appropriate color coding (green/gray/red)
6. **Given** WebSocket connection to one exchange fails, **When** reconnection attempts continue, **Then** system continues monitoring with connected exchange, displays warning message that arbitrage detection is unavailable until both exchanges reconnect, and shows individual exchange price from connected exchange only
7. **Given** a price comparison appears, **When** the trader views it, **Then** display includes: timestamp, both exchange prices, price difference (absolute), raw percentage spread, buy/sell exchange labels, estimated net profit after deducting actual trading fees from both exchanges, and clear three-tier visual distinction (green for viable ≥0.3%, gray for non-viable but positive, red for negative profit)
8. **Given** the stream shows 10 historical comparisons, **When** a new price update occurs, **Then** the new comparison appears at the top of the list, pushing older comparisons down, and the oldest (bottom) comparison is removed, maintaining a rolling window of 10 in newest-first order

### Edge Cases
- What happens when WebSocket connection drops temporarily (network hiccup)? System performs 3 immediate reconnection attempts, then exponential backoff indefinitely
- How does system handle stale price data (e.g., no update from an exchange for >2 seconds)? Price data older than 2 seconds is rejected, UI should show warning if no fresh data available
- What if one exchange updates at 100 updates/second and another at 10 updates/second (timing mismatch)? System uses most recent available price from each exchange
- How should system behave during exchange maintenance windows? Reconnection logic continues indefinitely
- What happens if exchange sends malformed WebSocket messages? Log error and continue processing valid messages
- UI displays last 10 opportunities from current session (in-memory only, no persistence across restarts)
- When reconnecting, should system discard buffered messages during disconnection or attempt to catch up? Discard stale data (>2 seconds old), only use fresh data after reconnection

## Requirements *(mandatory)*

### Functional Requirements
- **FR-001**: System MUST establish WebSocket connections to Kraken and Coinbase exchanges on startup
- **FR-002**: System MUST subscribe to BTC/EUR trading pair price feeds from both exchanges via public WebSocket feeds (no authentication required)
- **FR-003**: System MUST process incoming price updates with <5ms latency from WebSocket message receipt to internal state update
- **FR-004**: System MUST calculate arbitrage spread whenever either exchange's BTC/EUR price updates
- **FR-005**: System MUST track all price comparisons between exchanges (positive, negative, or zero spread) and calculate spread whenever either exchange's BTC/EUR price updates
- **FR-024**: System MUST identify viable arbitrage opportunities as those with spread ≥0.3% threshold
- **FR-006**: System MUST display price comparisons in real-time with <100ms total latency from price update to UI rendering
- **FR-007**: System MUST show for each price comparison: timestamp, Kraken price, Coinbase price, absolute price difference, raw percentage spread, which exchange to buy from, which exchange to sell to, and estimated net profit after deducting trading fees from both exchanges
- **FR-025**: System MUST visually distinguish price comparisons using three-tier color coding: green tones for viable opportunities (≥0.3% spread with positive profit), gray/muted tones for non-viable comparisons (spread <0.3% but non-negative profit), red tones for negative profit comparisons (where trading fees exceed spread)
- **FR-023**: System MUST use actual Kraken and Coinbase trading fee structures (researched during planning phase) for profit calculations, not estimated or typical fees
- **FR-021**: System MUST maintain in-memory history of the last 10 price comparisons (regardless of viability) during the current session
- **FR-022**: UI MUST display the last 10 price comparisons with newest at the top (feed/timeline style), showing both current live comparison and recent historical comparisons from the current session
- **FR-008**: System MUST add a new price comparison to the stream on every price update from either exchange, maintaining the rolling window of last 10 comparisons (high-frequency updates)
- **FR-009**: System MUST NOT implement REST API polling as fallback (WebSocket-only per requirement)
- **FR-010**: System MUST display a sleek, dark-themed UI with real-time opportunity updates
- **FR-011**: System MUST handle WebSocket disconnections gracefully with reconnection strategy: 3 immediate retry attempts, then exponential backoff (1s, 2s, 4s, 8s, 16s, max 32s), retrying indefinitely until connection restored
- **FR-012**: System MUST use exchange timestamp when available (Coinbase provides it) to detect staleness. Display info notice for data >2s old (may indicate stable prices), warning for >5s old (potential connection issue). This distinguishes stable market conditions from truly stale data.
- **FR-013**: System MUST log all price updates, opportunity detections, and connection events with structured logging for observability
- **FR-014**: System MUST expose health check showing WebSocket connection status for both exchanges
- **FR-020**: System MUST continue monitoring when only one exchange is connected, display prominent warning that arbitrage detection is unavailable, show price feed from connected exchange, and suppress opportunity detection until both exchanges reconnect
- **FR-015**: UI MUST update smoothly without flickering when processing high-frequency price updates (1000+ updates/second combined)
- **FR-016**: UI MUST use a dark blue-gray color scheme with #1e1e2e background, #d4d4d4 text, and modern developer theme styling
- **FR-017**: UI MUST be a single-page web application optimized for desktop web browsers with responsive design
- **FR-018**: System MUST maintain <500MB memory footprint during continuous operation
- **FR-019**: System MUST maintain <20% CPU utilization during normal operation (continuous price monitoring)

### Performance Requirements
- Price ingestion latency: <5ms from WebSocket receive to in-memory update
- Opportunity calculation latency: <3ms from price update to spread calculation
- UI render latency: <50ms from opportunity detection to screen display
- Total end-to-end latency: <100ms from exchange price change to UI display
- Support 1000+ combined price updates per second from both exchanges
- UI frame rate: 60 FPS minimum for smooth updates
- Memory usage: <500MB
- CPU usage: <20% during monitoring, <50% during high-frequency update bursts

### Key Entities *(include if feature involves data)*
- **PriceUpdate**: Represents a single price update from an exchange. Contains: exchange name (Kraken/Coinbase), trading pair (BTC/EUR), price value, timestamp, message sequence number for ordering
- **PriceComparison**: Represents a price comparison between exchanges. Contains: comparison timestamp, Kraken price, Coinbase price, absolute difference, raw percentage spread, buy exchange (lower price), sell exchange (higher price), trading fees (buy + sell), net profit after fees, viability status (viable: spread ≥0.3% with positive profit, non-viable: spread <0.3% with non-negative profit, loss: negative profit regardless of spread), comparison ID for tracking
- **ExchangeFees**: Configuration of trading fees per exchange. Contains: exchange name, maker fee percentage, taker fee percentage, applicable fee tier based on trading volume
- **ExchangeConnection**: Represents WebSocket connection state. Contains: exchange name, connection status (connected/disconnected/reconnecting), last heartbeat timestamp, reconnection attempt count, last error message
- **PriceFeed**: Aggregates price data from both exchanges. Contains: current Kraken price, current Coinbase price, last update timestamps for each, current spread calculation
- **ComparisonHistory**: In-memory circular buffer of recent price comparisons. Contains: last 10 PriceComparison entries (viable and non-viable), sorted by comparison timestamp descending (newest first, feed/timeline style), cleared on application restart

---

## Review & Acceptance Checklist
*GATE: Automated checks run during main() execution*

### Content Quality
- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

### Requirement Completeness
- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous  
- [x] Success criteria are measurable (latency targets defined)
- [x] Scope is clearly bounded (BTC/EUR only, no API fallback, two exchanges only)
- [ ] Dependencies and assumptions identified - **Assumptions**:
  - Exchange WebSocket API stability and rate limits (defer to planning for specific limits)
  - Public WebSocket feeds used (no API key management required)
  - Network reliability assumptions (defer to planning - datacenter vs home connection)

---

## Execution Status
*Updated by main() during processing*

- [x] User description parsed
- [x] Key concepts extracted
- [x] Ambiguities marked (7 clarifications needed)
- [x] User scenarios defined
- [x] Requirements generated
- [x] Entities identified
- [ ] Review checklist passed (pending clarifications)

---

## Notes for Planning Phase

**Critical Performance Path**: WebSocket message receipt → Parse → Update state → Calculate spread → Detect opportunity → Render UI must complete in <100ms total. Each stage requires optimization.

**Technology Constraints**: 
- WebSocket-only (no REST API fallback per requirement)
- Must handle high-frequency updates (1000+/second)
- UI must be dark-themed and "slick" (requires UI/UX attention)
- Must research and configure actual Kraken and Coinbase fee structures for profit calculations

**Risk Areas**:
- WebSocket connection reliability (no fallback means single point of failure)
- Timing synchronization between exchanges (different update frequencies)
- UI performance under high update load (flickering prevention)
- Stale data handling (clock skew between exchanges)

**Testing Focus**:
- Simulation tests with historical tick data to validate latency
- Load tests with 1000+ updates/second to verify performance
- UI tests for smooth rendering without flickering
- Connection failure scenarios (graceful degradation)

**Security Considerations**:
- Ensure WebSocket connections use WSS (secure WebSocket)
- Validate exchange message formats to prevent injection
- Rate limiting to prevent abuse if publicly exposed
- No sensitive data exposure in UI (if public-facing)
- No API key management required (public feeds only)
- Monitor for exchange rate limits to prevent IP bans
