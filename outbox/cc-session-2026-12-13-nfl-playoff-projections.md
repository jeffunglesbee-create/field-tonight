# Session 2026-12-13 — NFL Playoff Projections & Scenarios in Standings (`Tables.fs`, `TablesView.fs`)

- **Date:** 2026-12-13
- **Scope:** `src/Tables.fs`, `src/TablesView.fs`

## Summary of Changes
1. `src/Tables.fs`:
   - Added `NflTeamProj`, `NflScenarioItem`, `nflScenariosFromString`, and `withNflProjection` (Thoth.Json decoders + enrichment of NFL conference sections with `Avg W`, `PO%`, `Div%`, `Bye%`, and `ProjectionActive` / `ProjectionRefused` provenance note).
2. `src/TablesView.fs`:
   - On `Tables.Nfl` load, pulls `/nfl/projections` (pull-only, no timers) and enriches the NFL standings table.
   - Added the pull-only `nfl-scenarios` sub-panel (`tb__scenarios`, `tb__scen-heading`, `tb__scen-ctrl`, `tb__scen-select`, `tb__scen-btn`) allowing team selection (default `WSH`) and on-demand `/nfl/scenarios?team=<abbr>` loading.

## What Was Verified
- `npm run build` (`dotnet fable src/Tonight.fsproj --outDir build && node scripts/build-site.mjs`): 0 F# errors, 0 F# warnings on edited files, `public/index.html` assembled (107,172 bytes).
- `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs`: **371/371 checks passed**.
- `GATE_NO_BROWSER=1 node scripts/confidence.mjs`: 14/14 non-browser gate rows run and verified.

## What Was Not Verified
- Live end-to-end rendering of `/nfl/projections` and `/nfl/scenarios` against a deployed `field-relay-nba` worker (in `render-check.mjs`, the relay is mocked from `test/fixtures/`).
