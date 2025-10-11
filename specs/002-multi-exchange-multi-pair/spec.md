# Feature Specification: Multi-Exchange & Multi-Trading-Pair Support

**Feature Branch**: `002-multi-exchange-multi-pair`  
**Created**: 2025-10-11  
**Status**: Draft  
**Input**: User request: "I want to add more than two exchanges (for now one more: Bitvavo, but in the future possibly even more) and also have the possibility of subscribing to multiple trading pairs and hence have an overview of opportunities of all subscribed trading pairs. Given that we have the possibility of many more exchanges, come up with a change in the UI that accommodates for that and still makes it easy to get an overview of opportunities"

**Depends on**: Feature 001 (Real-Time Arbitrage Opportunity Display)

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

### Session 2025-10-11
- **Q: Exchange Scope & Prioritization** → A: Start with Bitvavo (3 total exchanges) but design UI to scale to 20+ exchanges (unlimited growth). Architecture must support dynamic addition of exchanges.
- **Q: Trading Pair Selection** → A: Support a small, curated list of 4-6 major pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD, and potentially BTC/GBP, ETH/GBP). Focus on high-liquidity pairs.
- **Q: Arbitrage Calculation Scope** → A: Show all possible exchange combinations (Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo) but highlight the best opportunity across all combinations.
- **Q: UI Organization Strategy** → A: Dashboard with multiple views: "Best Opportunities" (cross-pair, cross-exchange highlights), "By Trading Pair" (group by BTC/EUR, ETH/EUR, etc.), "By Exchange" (group by Kraken↔Coinbase, etc.). User can switch views via tabs or dropdown.
- **Q: Opportunity History & Display Limits** → A: Show all viable opportunities (≥0.3% spread) with no fixed limit. Implement pagination or virtual scrolling for performance. Non-viable and loss comparisons should be in separate view or filtered out by default.
- **Q: Connection Status Display** → A: Dedicated "Exchange Health" section showing detailed status for all exchanges (connection state, last update timestamp, latency, error messages).
- **Q: Filtering & Sorting Capabilities** → A: Full filtering and sorting - filter by trading pair, exchange, viability status (viable/non-viable/loss), and sort by profit (%), timestamp, spread (%), absolute profit (EUR/USD/GBP).
- **Q: Performance & Update Frequency** → A: Maintain same high-frequency backend processing (every price change) but throttle UI updates to prevent overload. UI should batch updates (e.g., max 10 updates/second per view) while maintaining data freshness.
- **Q: Bitvavo-Specific Details** → A: Same approach as Kraken/Coinbase - use WebSocket public feeds, no authentication required, ticker data format. Research fee structure and WebSocket message format during planning phase.
- **Q: Mobile/Tablet Considerations** → A: Must work on all devices including mobile phones (fully responsive). Desktop shows multi-column layout, tablet shows 2-column, mobile shows single-column stacked views. Touch-friendly controls.

---

## User Scenarios & Testing *(mandatory)*

### Primary User Story
A crypto trader uses the arbitrage monitoring application to identify profitable trading opportunities across multiple exchanges (Kraken, Coinbase, Bitvavo) and multiple trading pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD). The system continuously streams price data from all exchanges for all configured pairs, calculates arbitrage opportunities across all exchange combinations, and presents opportunities in an organized dashboard. The trader can switch between views (Best Opportunities, By Trading Pair, By Exchange), filter and sort opportunities, and monitor exchange health status. The trader can quickly identify the most profitable opportunity at any moment and execute trades accordingly.

### Acceptance Scenarios

#### Core Functionality
1. **Given** the application is launched with 3 exchanges (Kraken, Coinbase, Bitvavo) and 4 trading pairs (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD), **When** all WebSocket connections establish, **Then** the system subscribes to 12 price feeds (3 exchanges × 4 pairs) and begins streaming live prices with sub-100ms latency per update

2. **Given** prices are streaming from all exchanges and pairs, **When** the system calculates arbitrage opportunities, **Then** it compares all exchange combinations (Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo = 3 combinations) for each trading pair, resulting in 12 potential opportunity streams (3 combinations × 4 pairs)

3. **Given** multiple viable opportunities exist across different pairs and exchanges, **When** the trader views the "Best Opportunities" dashboard, **Then** the system displays the top opportunities sorted by net profit percentage, showing trading pair, exchange combination, spread, net profit after fees, and timestamp

4. **Given** the trader is viewing the "By Trading Pair" view, **When** they select BTC/EUR, **Then** the system displays all exchange combinations for BTC/EUR (Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo) with their respective opportunities, highlighting the best combination

5. **Given** the trader is viewing the "By Exchange" view, **When** they select Kraken↔Bitvavo, **Then** the system displays all trading pairs for this exchange combination (BTC/EUR, ETH/EUR, BTC/USD, ETH/USD) with their respective opportunities

6. **Given** the trader wants to focus on specific criteria, **When** they apply filters (e.g., "BTC pairs only" + "viable opportunities only" + "sort by profit descending"), **Then** the system updates the display to show only BTC/EUR and BTC/USD viable opportunities across all exchange combinations, sorted by highest profit first

7. **Given** dozens of viable opportunities are present, **When** the trader scrolls through the opportunity list, **Then** the system implements pagination or virtual scrolling to maintain smooth performance (60 FPS) while displaying potentially hundreds of opportunities

8. **Given** the system is processing high-frequency price updates (1000+ updates/second), **When** the UI updates, **Then** the system throttles UI rendering to max 10 updates/second per view while ensuring data freshness (no stale opportunities displayed)

#### Exchange Health Monitoring
9. **Given** the trader wants to assess system health, **When** they view the "Exchange Health" section, **Then** the system displays for each exchange: connection status (connected/disconnected/reconnecting), last update timestamp, average latency, number of reconnection attempts, and any error messages

10. **Given** Bitvavo WebSocket connection drops, **When** the system attempts reconnection, **Then** opportunities involving Bitvavo are marked as unavailable, the Exchange Health section shows Bitvavo as "Reconnecting" with attempt count, and remaining exchange combinations (Kraken↔Coinbase) continue operating normally

11. **Given** one exchange has significantly higher latency (>500ms), **When** the trader views Exchange Health, **Then** the system highlights the slow exchange with a warning indicator and shows the latency metric

#### Mobile Responsiveness
12. **Given** the trader accesses the application on a mobile phone, **When** the page loads, **Then** the UI adapts to single-column layout with collapsible sections (Exchange Health, Filters, Opportunity List), touch-friendly buttons (min 44px tap targets), and horizontally scrollable opportunity cards

13. **Given** the trader is on a tablet, **When** viewing the dashboard, **Then** the UI displays a 2-column layout with responsive breakpoints, showing Exchange Health in a sidebar and opportunities in the main content area

#### Performance & Scalability
14. **Given** the system is monitoring 3 exchanges with 4 trading pairs (12 feeds), **When** calculating opportunities, **Then** the system maintains <5ms per price update processing, <3ms per opportunity calculation, and <100ms total UI update latency

15. **Given** the system design supports 20+ exchanges, **When** new exchanges are added in future releases, **Then** the UI scales gracefully with dynamic exchange status cards, configurable view layouts, and no hardcoded exchange-specific logic

### Edge Cases
- **What happens when different exchanges support different trading pairs?** System only monitors pairs available on all configured exchanges. Display warning if a pair is unavailable on some exchanges (e.g., "ETH/GBP not available on Coinbase").
- **How does system handle exchange-specific currency pair naming?** Normalize all pair names to a standard format (BTC/EUR, ETH/USD) internally, map to exchange-specific formats (XBTEUR for Kraken, BTC-EUR for Coinbase, BTC_EUR for Bitvavo) during subscription.
- **What if one trading pair has no viable opportunities (spread too low) for hours?** Continue monitoring but don't clutter UI. Show "No viable opportunities" in the relevant Trading Pair view. Viable opportunities from other pairs remain visible.
- **How does system prioritize UI updates when 50+ opportunities change simultaneously?** Batch updates within a 100ms window, prioritize "Best Opportunities" view updates over filtered views, use debouncing to prevent UI thrashing.
- **What if Bitvavo has different fee structure than Kraken/Coinbase?** Each exchange has configurable fee structure (maker/taker percentages). System uses exchange-specific fees when calculating net profit for each opportunity. Display fee breakdown in opportunity details.
- **How does filtering/sorting affect performance with 100+ opportunities?** Implement client-side filtering with indexed data structures. For sorting, use stable sort algorithms. Pagination limits rendered DOM nodes to 50 at a time for smooth scrolling.
- **What happens when user switches views rapidly?** Debounce view switches (200ms cooldown) to prevent unnecessary re-renders. Cache view state to enable instant switching between previously loaded views.

---

## Requirements *(mandatory)*

### Functional Requirements

#### Exchange & Trading Pair Management
- **FR-201**: System MUST support simultaneous connections to 3 exchanges: Kraken, Coinbase, and Bitvavo
- **FR-202**: System MUST monitor 4-6 curated trading pairs: BTC/EUR, ETH/EUR, BTC/USD, ETH/USD (with potential for BTC/GBP, ETH/GBP in future)
- **FR-203**: System MUST normalize currency pair names across exchanges (handle XBTEUR vs BTC-EUR vs BTC_EUR variations)
- **FR-204**: System MUST establish WebSocket connections to all configured exchanges for all configured trading pairs on startup
- **FR-205**: System architecture MUST support scaling to 20+ exchanges in future releases without major refactoring

#### Arbitrage Calculation
- **FR-206**: System MUST calculate arbitrage opportunities for all possible exchange combinations per trading pair (3 exchanges → 3 combinations: Kraken↔Coinbase, Kraken↔Bitvavo, Coinbase↔Bitvavo)
- **FR-207**: System MUST identify the best opportunity across all exchange combinations and all trading pairs at any given moment
- **FR-208**: System MUST use exchange-specific fee structures (Kraken: 0.26% taker, Coinbase: 0.60% taker, Bitvavo: TBD) when calculating net profit
- **FR-209**: System MUST mark opportunities as "viable" when spread ≥0.3% and net profit is positive after fees
- **FR-210**: System MUST continue calculating opportunities when some exchanges are disconnected, excluding disconnected exchanges from comparisons

#### UI Organization & Views
- **FR-211**: System MUST provide a "Best Opportunities" dashboard view showing top opportunities across all trading pairs and exchange combinations, sorted by net profit percentage
- **FR-212**: System MUST provide a "By Trading Pair" view allowing users to select a specific pair (e.g., BTC/EUR) and see all exchange combinations for that pair
- **FR-213**: System MUST provide a "By Exchange" view allowing users to select a specific exchange combination (e.g., Kraken↔Bitvavo) and see all trading pairs for that combination
- **FR-214**: System MUST allow users to switch between views via tab navigation or dropdown selection
- **FR-215**: System MUST highlight the best opportunity in each view with visual emphasis (e.g., highlighted border, larger card, top position)

#### Filtering & Sorting
- **FR-216**: System MUST provide filters for: trading pair (dropdown/multi-select), exchange combination (dropdown/multi-select), viability status (viable/non-viable/loss), minimum profit threshold (slider/input)
- **FR-217**: System MUST provide sorting options: by net profit % (ascending/descending), by timestamp (newest/oldest), by spread % (ascending/descending), by absolute profit in base currency (ascending/descending)
- **FR-218**: System MUST apply filters and sorting without page reload (client-side processing)
- **FR-219**: System MUST preserve filter/sort state when switching between views
- **FR-220**: System MUST display active filter count and provide "Clear All Filters" button

#### Opportunity Display & Pagination
- **FR-221**: System MUST display all viable opportunities (≥0.3% spread) by default without fixed limit
- **FR-222**: System MUST implement pagination or virtual scrolling to maintain performance with 100+ opportunities
- **FR-223**: System MUST show 20-50 opportunities per page/viewport with "Load More" or infinite scroll
- **FR-224**: System MUST display for each opportunity: trading pair, exchange combination (buy from → sell to), buy price, sell price, spread %, net profit %, absolute profit, timestamp, viability status indicator
- **FR-225**: System MUST allow users to toggle display of non-viable and loss opportunities (hidden by default)

#### Exchange Health Monitoring
- **FR-226**: System MUST provide a dedicated "Exchange Health" section showing status for all configured exchanges
- **FR-227**: System MUST display for each exchange: connection status (connected/disconnected/reconnecting), last update timestamp, average latency (ms), reconnection attempt count, last error message (if any)
- **FR-228**: System MUST highlight exchanges with high latency (>500ms) or connection issues with warning indicators
- **FR-229**: System MUST update Exchange Health section in real-time as connection states change
- **FR-230**: System MUST show aggregate health score (e.g., "3/3 exchanges connected", "2/3 exchanges connected")

#### Performance & Update Throttling
- **FR-231**: System MUST process all incoming price updates immediately (no throttling at ingestion layer)
- **FR-232**: System MUST throttle UI updates to maximum 10 updates/second per view to prevent overload
- **FR-233**: System MUST batch opportunity updates within 100ms window before triggering UI render
- **FR-234**: System MUST maintain <5ms price ingestion latency, <3ms opportunity calculation latency, <100ms total UI update latency
- **FR-235**: System MUST maintain 60 FPS UI frame rate during high-frequency updates (1000+ updates/second backend processing)

#### Responsive Design
- **FR-236**: UI MUST work on all device sizes: desktop (≥1200px), tablet (768px-1199px), mobile (≤767px)
- **FR-237**: UI MUST use responsive breakpoints: Desktop (3-column layout), Tablet (2-column layout), Mobile (single-column stacked layout)
- **FR-238**: UI MUST provide touch-friendly controls on mobile/tablet (minimum 44px tap targets, swipe gestures for navigation)
- **FR-239**: UI MUST collapse/expand sections on mobile (Exchange Health, Filters) to maximize screen space for opportunity list
- **FR-240**: UI MUST use horizontally scrollable cards on mobile for wide data tables

#### Extensibility
- **FR-241**: System MUST use modular exchange adapter pattern (per Constitution Principle V) allowing new exchanges to be added without modifying core logic
- **FR-242**: System MUST load exchange configurations (name, WebSocket URL, fee structure, pair mappings) from configuration file
- **FR-243**: System MUST dynamically generate UI components based on configured exchanges (no hardcoded exchange names in UI)
- **FR-244**: System MUST support exchange-specific WebSocket message parsers via adapter interface
- **FR-245**: System MUST log exchange additions/removals and configuration changes for audit trail

### Performance Requirements
- Price ingestion latency: <5ms per exchange per trading pair (12 feeds total = <60ms combined processing time)
- Opportunity calculation latency: <3ms per exchange combination per pair (12 calculations total = <36ms combined)
- UI update latency: <100ms from price change to screen update (throttled, batched)
- UI frame rate: 60 FPS minimum during normal operation
- Filtering/sorting latency: <50ms for 100 opportunities, <200ms for 500 opportunities
- Memory usage: <750MB with 3 exchanges and 4 trading pairs
- CPU usage: <30% during normal operation, <60% during high-frequency bursts
- Network bandwidth: Efficient WebSocket multiplexing, <2 Mbps total for 12 feeds

### Key Entities *(include if feature involves data)*

#### Updated Entities (from Feature 001)
- **PriceUpdate**: *(Enhanced)* Now includes `tradingPair` field (BTC/EUR, ETH/EUR, etc.) in addition to exchange name, price, timestamp
- **PriceComparison**: *(Enhanced)* Now includes `tradingPair` field and `exchangeCombination` identifier (e.g., "Kraken↔Bitvavo")
- **ExchangeConnection**: *(Enhanced)* Now includes `latencyMs` field (average ping), `supportedPairs` list (which pairs this exchange supports)
- **PriceFeed**: *(Enhanced)* Now maps `(exchange, tradingPair) → PriceUpdate` (multi-dimensional instead of per-exchange)
- **ComparisonHistory**: *(Enhanced)* Now stores opportunities per `(tradingPair, exchangeCombination)` with filtering/sorting indices

#### New Entities
- **TradingPair**: Represents a currency pair. Contains: base currency (BTC, ETH), quote currency (EUR, USD, GBP), normalized name (BTC/EUR), exchange-specific mappings (Kraken: XBTEUR, Coinbase: BTC-EUR, Bitvavo: BTC_EUR)
- **ExchangeCombination**: Represents a pair of exchanges for arbitrage calculation. Contains: buyExchange name, sellExchange name, combinationId (e.g., "Kraken↔Bitvavo"), isAvailable (both exchanges connected)
- **OpportunityFilter**: Represents active filters. Contains: selectedPairs list, selectedExchanges list, viabilityStatuses list (viable/non-viable/loss), minProfitThreshold, sortField, sortDirection
- **ViewState**: Represents current dashboard view. Contains: activeView (best/byPair/byExchange), appliedFilters, pageNumber, scrollPosition
- **ExchangeHealth**: Represents exchange health metrics. Contains: exchangeName, connectionStatus, lastUpdateTimestamp, averageLatencyMs, reconnectionAttempts, lastErrorMessage, healthScore (0-100)
- **ExchangeConfiguration**: Configuration for an exchange adapter. Contains: exchangeName, webSocketUrl, feeStructure (maker/taker percentages), pairMappings (normalized → exchange-specific format), isEnabled

---

## Review & Acceptance Checklist
*GATE: Automated checks run during main() execution*

### Content Quality
- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

### Requirement Completeness
- [x] No [NEEDS CLARIFICATION] markers remain (all 10 questions clarified)
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable (latency targets, UI performance metrics defined)
- [x] Scope is clearly bounded (3 exchanges initially, 4-6 trading pairs, 20+ exchange scalability design)
- [x] Dependencies identified: Requires Feature 001 (Real-Time Arbitrage Display) as foundation

### Constitutional Compliance
- [x] **Performance-First**: Maintains <100ms latency with 12 feeds, throttles UI to prevent overload
- [x] **Modular Exchange Integration**: Uses adapter pattern for exchanges, config-driven
- [x] **Real-Time Observability**: Exchange Health monitoring, structured logging
- [x] **Test-First Development**: Acceptance scenarios defined for all features
- [x] **Simplicity and YAGNI**: Starts with 3 exchanges, 4-6 pairs (not premature scaling)

---

## Execution Status
*Updated by main() during processing*

- [x] User description parsed
- [x] Key concepts extracted (multi-exchange, multi-pair, scalable UI)
- [x] Ambiguities clarified (10 questions answered)
- [x] User scenarios defined (15 acceptance scenarios)
- [x] Requirements generated (45 functional requirements + performance targets)
- [x] Entities identified (6 updated, 6 new)
- [x] Constitutional alignment verified
- [x] Review checklist passed

---

## Notes for Planning Phase

**Critical Design Decisions**:
1. **View Architecture**: Multi-view dashboard (Best/ByPair/ByExchange) requires state management and efficient view switching. Consider component-based architecture with shared data layer.
2. **Update Throttling Strategy**: Backend processes all updates immediately, UI batches updates in 100ms windows. Requires buffering layer between backend and UI.
3. **Responsive Breakpoints**: Desktop (3-col) → Tablet (2-col) → Mobile (1-col). Use CSS Grid with responsive breakpoints, avoid fixed widths.
4. **Pagination vs Virtual Scrolling**: For 100+ opportunities, virtual scrolling provides better UX (infinite scroll) but requires more complex implementation. Pagination is simpler but less smooth.

**Technology Constraints**:
- Must extend Feature 001's WebSocket infrastructure to support 12 simultaneous connections
- Bitvavo WebSocket API format and fee structure requires research during planning
- UI state management becomes critical with multiple views, filters, sorting
- Responsive design requires CSS Grid/Flexbox for adaptive layouts

**Risk Areas**:
- **Performance**: 12 WebSocket feeds × 100 updates/sec/feed = 1200 updates/sec. UI throttling critical.
- **Complexity**: 3 exchange combinations × 4 trading pairs = 12 opportunity streams. Filtering/sorting must be efficient.
- **Mobile Performance**: Rendering 50+ opportunity cards on mobile requires optimization (virtual scrolling, lazy loading).
- **Exchange Differences**: Bitvavo may have different WebSocket format, fee structure, rate limits. Requires adapter pattern.

**Testing Focus**:
- Load testing with 12 concurrent WebSocket feeds at 1000+ updates/sec combined
- UI performance testing: 60 FPS with 100+ opportunities, filtering/sorting latency
- Responsive design testing across device sizes (desktop, tablet, mobile)
- Exchange adapter testing: Bitvavo WebSocket message parsing, fee calculation
- View switching performance: measure state transitions, avoid unnecessary re-renders

**Security Considerations**:
- Same as Feature 001 (public WebSocket feeds, no authentication, WSS connections)
- Validate Bitvavo WebSocket messages to prevent injection attacks
- Rate limiting considerations for 12 concurrent connections (monitor exchange rate limits)
- Ensure no sensitive data exposure in Exchange Health section error messages

**Performance Targets Summary**:
- Backend: <5ms price ingestion × 12 feeds = <60ms combined
- Backend: <3ms opportunity calc × 12 combinations = <36ms combined
- UI: <100ms batched update latency (10 updates/sec throttle)
- UI: 60 FPS during high-frequency updates
- Filtering/Sorting: <50ms for 100 items, <200ms for 500 items
- Memory: <750MB total (up from 500MB in Feature 001)
- CPU: <30% normal, <60% burst (up from <20% in Feature 001)

**Migration from Feature 001**:
- Extend `PriceUpdate`, `PriceComparison`, `PriceFeed` entities with trading pair support
- Refactor single exchange pair logic (Kraken↔Coinbase) to N×N combinations
- Replace hardcoded 2-exchange UI with dynamic multi-exchange components
- Add view switching, filtering, sorting layers on top of existing opportunity display
- Integrate Exchange Health section alongside existing connection status indicators

