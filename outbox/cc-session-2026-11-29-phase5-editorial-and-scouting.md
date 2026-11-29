# Phase 5 — Cross-Sport Scouting Depth & Deterministic Editorial Signals

- **Cross-sport units of measure (`src/Units.fs`):** Added `[<Measure>]` types `epa`, `gsax`, `drtg`, and `cpoe` so cross-sport analytics cannot be mixed at compile time.
- **Deterministic editorial companions (`src/Editorial.fs`, `src/Scoreboard.fs`, `src/Program.fs`, `site/index.html`):** Ported and upgraded `jubilant-bassoon`'s `buildTheSkim`, `buildStayUpSignal`, and `buildRoundBadge` into pure F# with zero client-side LLM calls and zero composite watch-value scores. `Editorial.buildStayUpSignal` activates in evening/late-night hours (`etHour >= 19 || etHour < 4`) using named binary conditions (`Attention.conditionsFor`) and coin-flip market shape (`Scout.gateCoinFlip`). Rendered cleanly inside `#panel-desk-note` ("Desk Briefs") via `Scoreboard.appendEditorialSignals` — zero clutter on the top of the homepage.
- **Sport-aware scouting rows (`src/Stats.fs`, `src/StatsView.fs`):** Added `Stats.comebackTextFor` so NBA/WNBA/NFL/CFB/NHL live comeback lines use sport-exact vocabulary (possessions, one-score, goals) instead of baseball runs/innings. Added `StakesRow` (`"STAKES"`) from `Editorial.roundBadgeText` and `MarketTiltRow` (`"TILT"`) from `Desk.winProbabilityFor` (ADR-002 Rule F commodity market shape).
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors (`FS0025` enforced).
  - `node build/VerifyMain.js`: 7 new counterexample-backed checks in `Suite.fs` under `"Cross-sport depth and editorial signals"`.
  - `node scripts/render-check.mjs`: 42/42 Chromium checks including `#panel-desk-note .editorial-skim` and `#panel-stats [data-row="tilt"]`.
  - Full 14-row conjunction gate (`node scripts/confidence.mjs`): verified before push.
