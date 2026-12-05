# Session 2026-12-04 — Season Forecaster Reworks (1, 2, 4) & Step 1 Probes

## What changed

1. **Rework 1 — One zone source (`Standings.fs`, `Stakes.fs`, `Tables.fs`, `Suite.fs`):**
   - Added `Standings.zoneBoundaries` and `Standings.zoneCutlines` in `src/Standings.fs` as the single source of truth for feed-stated zone boundaries.
   - Delegated `Stakes.linesOf` in `src/Stakes.fs` to `Standings.zoneBoundaries`.
   - Updated `Tables.ofEpl` and `Tables.build` in `src/Tables.fs` to read EPL cutlines from `Standings.zonesFromString` (`[ 4; 5; 17 ]` on `eng.1`) instead of hardcoding `[]`.
   - Updated `Suite.fs` (`Tables.build UEFA & EPL`) to assert `[ 4; 5; 17 ]` for EPL alongside `[ 8; 24 ]` for UCL and `[]` for NBA/NHL/MLS.

2. **Rework 2 — Widen `check-forecast-pull-only.mjs` scan set:**
   - Derived `discoverPure()` (forecast/table modules matching `Forecast|CardForecast|Standings|SeasonForecast|Tables|TablesView`) and `discoverAllSrc()` (`src/*.fs`) dynamically instead of hardcoding a 3-file list.
   - Added Rule 90 self-test planting `Notification` in `src/SeasonForecast.fs` and verifying `claimsOf` catches it.

3. **Rework 4 — Derive `mutation-run.yml` shard count:**
   - Added a `plan` job to `.github/workflows/mutation-run.yml` that computes `n = Math.max(14, Math.ceil(MUTATIONS.length / 55))` (20 shards at 1092 entries) and feeds `fromJson(needs.plan.outputs.shards)` to `shard`.

4. **Step 1 — Pre-build season forecaster probes:**
   - Added `scripts/capture-season-probes.mjs` and `.github/workflows/capture-season-probes.yml` to capture `/fpl/fixtures`, `/espn-standings/soccer/uefa.europa/standings`, `/espn-standings/soccer/uefa.europa.conf/standings`, and probe `/espn-scoreboard/sports/soccer/uefa.champions/scoreboard?dates=20261208-20261210` on a runner.

## Verified

- `node scripts/check-forecast-pull-only.mjs --self-test && node scripts/check-forecast-pull-only.mjs`: 6/6 claims held (scanned 73 `src/*.fs`, 5 pure).
- `dotnet tool restore && npm ci && npm run build && node build/VerifyMain.js`: 1242/1242 checks held.
- `confidence.mjs` run recorded below / in `outbox/confidence-latest.json`.

## Not verified here

- `capture-season-probes.yml` runner dispatch (sandbox cannot reach `*.workers.dev`; to be dispatched after push).
- Full 1092-entry `mutation-run.yml` runner execution (to be triggered if needed; `mutation-record-check.mjs` passes on existing `outbox/mutation-latest.json`).
