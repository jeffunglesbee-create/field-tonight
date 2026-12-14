# Session — 2026-12-14 — Soccer Intervals & Scoring by Period Improvements

## Changes
- `src/SoccerMatch.fs`: Added `IntervalRow`, `IntervalSummary`, and `intervalBreakdown` computing 15-minute buckets (`1–15'`, `16–30'`, `31–45'`, `45+'`, `46–60'`, `61–75'`, `76–90'`, `90+'`, `ET`) and specialized half-boundary windows (`1H First 5' (1–5')`, `1H Last 5' (41–45')`, `1H Stoppage (45+')`, `2H First 5' (46–50')`, `2H Last 5' (86–90')`, `2H Stoppage (90+')`) for goals, shots, shots on target, and xG.
- `src/DossierView.fs`: Fixed `periodHeads` for NHL (`P1`, `P2`, `P3`, `OT`, `SO`) and MLB (innings `1..N`), added a `T` total column to `linescoresBlock`, and rendered the 15-minute and half-boundary interval tables inside `renderSoccerMatchBlock`.
- `src/Suite.fs`: Added `Verify.check` coverage for `SoccerMatch.intervalBreakdown` verifying stoppage-time separation and half-boundary bucketing.

## Verified
- `GATE_NO_BROWSER=1 node scripts/confidence.mjs`: 14/14 non-browser rows passed.
- `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs --self-test && PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs`: 371/371 checks passed.

## Not Verified
- Live production relay visual check on an active soccer match after deploy.
