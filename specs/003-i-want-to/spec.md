# Feature 003 — Enhanced Arbitrage Dashboard (Spec)

## UI Structure
- Controls: Min NAI%, Notional (default 100, min 10), filter input (compact), focus pill with “clear” when a route is selected
- Exchange × Exchange Matrix (Market Map)
  - Headers: gradient (Aurora Night), sticky with blur; title 10px, sub 9px
  - Cells: route label with colored dot + short codes (e.g., BIN→COI), NAI value (colorized), inline “med • count”, 8 hit dots
  - Hover: full-overlay slide-in panel showing top 3 symbols with diverging bars (± break‑even markers) and net colors
  - Focus: clicking a cell dims others and applies brand focus ring/border to the selected cell; Tradebook filters to focused route
- KPI Row: 4 cards with centered icons (Zap/Layers/BarChart3/Activity equivalents), values colored to match icon accent
- Tradebook (ranked opportunities): Score, Symbol, Route, NAI%, Cap@N, Hit%, Dwell, Exp Profit
- Threshold Crossings: latest per route with current NAI, recent hits, Focus action
- Trader Tape: edge‑triggered threshold crosses with TTL

## Data & Calculations
- NAI = Gross% − (Fees + Slippage + Funding + Transfer + FX + Borrow)
- Fees: per‑exchange, per‑leg taker rates (taker), future maker/taker toggle
- Medians computed per route across current symbols; hit history tracks last 24 ticks (>=thr)
- Notional impacts slippage and capacity; Tradebook score combines NAI, capacity, hit%, dwell, latency

## Performance & Limits
- Matrix cells cached ~900ms; rebuilt on parameter/state changes
- Hit dots show last 8 ticks; hit history length 24

## Interaction
- Click matrix cell → sets route focus (filters Tradebook, applies focus ring)
- Clear pair focus pill visible when active
- Hover overlay on cells exposes per‑symbol mini‑trellis details

## Accessibility/Styling
- Aurora Night theme: bg #0A0F14, surface #0F1621, panel #121A27, key #1F2A3A, brand #20E3F0
- Matrix headers gradient with blur; small typography (10px/9px)
- Route label tiny uppercase with letter spacing and colored status dot
- Color scale for NAI: danger ≤ 0, warn < thr×0.5, success < thr×1.0, brand < thr×2.0, tertiary otherwise

## Telemetry (future)
- Measure render time per matrix redraw
- Log route selection and dwell time

## Deferred Items
- Real fee/latency/liquidity/slippage sources
- Maker/taker toggle end‑to‑end
- Advanced sorting, presets, saved filters
