# Feature 003 — Enhanced Arbitrage Dashboard (Plan)

Status: Active
Date: 2025-10-17

## Objective
Build a fast, legible trading dashboard that surfaces true, actionable arbitrage signals using NAI (Net‑After‑All‑In) and execution‑aware visuals. Prioritize signal quality, scannability, and responsiveness under continuous streaming.

## Scope
- Exchange × Exchange matrix (route overview)
- Pair trellis (per‑route symbol distribution)
- Concrete opportunities table (actionable rows)
- Event rail (threshold crossings)
- Lightweight performance protections (predictable frame time)

Out of scope
- Trade execution and order management
- Real balance/latency/fees beyond current mocks

## Current state (implemented)
- End‑to‑end NAI calculations (backend → frontend)
- Exchange × Exchange matrix (Aurora Night):
  - Gradient sticky headers (10px title, 9px sub), blur
  - Route label with colored dot + short exchange codes
  - NAI value (colorized), inline “med • count”, 8 hit dots
  - Hover overlay: top 3 symbols with diverging bars (± break‑even)
  - Click to focus: dim others and apply brand focus ring; Tradebook filtered
- KPI Row: 4 cards, centered icons, values colored to match icons
- Tradebook: ranked by score (NAI, capacity, hit%, dwell, latency)
- Threshold Crossings and Trader Tape present
- Perf: matrix cache ~900ms; histories bounded; lightweight rendering
- Cleanup: removed unused components and non‑essential docs; build verified

## UX principles
- Single‑glance route health (matrix)
- Drill‑down by route (trellis) with per‑symbol clarity
- Conservative visual anchors (fees for break‑even markers)
- Remove redundant data ink (avoid duplicate percentages)

## Risks
- Fee/latency/liquidity partly mocked
- Many symbols/exchanges can pressure layout density

## Guardrails & performance targets
- Matrix recompute ≤ once per ~1s
- Route sparkline: last 30 samples
- Spread history retention: 180s, max 180 points per series
- Hit history: last 24 ticks

## Milestones
1) Matrix/trellis refinements — done
2) Perf pass and caching — done
3) Redundant code/docs purge — done
4) Optional polish (tooltips, color scale tuning) — pending

## Success criteria
- Build remains clean during sustained runtime
- Matrix interactions responsive under continuous updates
- Traders can identify and act on routes in <3 seconds from first glance
