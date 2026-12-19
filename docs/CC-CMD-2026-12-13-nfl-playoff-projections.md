# Claude Code Command — decode and display NFL playoff probabilities and scenarios in Standings

**Date:** 2026-12-13
**Branch:** main — commit directly, no feature branch, no PR
**Repo:** field-tonight (the consumer). Producer: `field-relay-nba`, `docs/CC-CMD-2026-12-13-nfl-playoff-projections.md`.
**Type:** B (modelled season projection display, pull-only, ADR-002 Rules A and F). Every number is computed by the relay on demand and labelled with its method tag (`nfl-epa-mc-v1`).
**Status:** BUILT LOCAL 2026-12-13 (uncommitted/undeployed). `src/Tables.fs` and `src/TablesView.fs` implemented, Fable-compiled with 0 warnings on edited files, `render-check.mjs` passed 371/371, and `confidence.mjs` passed 14/14 non-browser rows.
**Origin:** Owner, 2026-12-13: **"we want it all concerning nfl playoff percentages and scenarios"**.

## Contract Consumed

- `GET /nfl/projections` → `Tables.withNflProjection` (`src/Tables.fs`) decodes `method`, `simulations`, and `teams[]` (`abbr`, `projected.{avgWins, playoffProb, divisionProb, byeProb}`, `status`) via `Thoth.Json` and joins to `Standings.nflFromString` by `Team → Abbrev`.
- `GET /nfl/scenarios?team=<abbr>` → `Tables.nflScenariosFromString` (`src/Tables.fs`) decodes `targetTeam`, `simulations`, and `scenarios[]` (`game.{week, away, home}`, `ifHomeWins`, `ifAwayWins`, `swingPlayoff`).

## Tasks Completed

1. **Decode & Enrich (`src/Tables.fs`):** Added `NflTeamProj`, `NflScenarioItem`, `nflScenariosFromString`, and `withNflProjection` appending `Avg W`, `PO%`, `Div%`, `Bye%` to both NFL conference tables and emitting `ProjectionActive` or `ProjectionRefused` (never inventing numbers on failure).
2. **Pull-Only Display (`src/TablesView.fs`):**
   - On `Tables.Nfl` load, pulls `/nfl/projections` once (no timers, no polling) and updates the NFL table.
   - Added the `nfl-scenarios` sub-panel (`tb__scenarios`, `tb__scen-heading`, `tb__scen-ctrl`, `tb__scen-select`, `tb__scen-btn`) with a 32-team selector (default `WSH`) and on-demand `Load scenarios` button pulling `/nfl/scenarios?team=<abbr>`.
   - Kept `.tb__section`, `.tb__heading`, and `.tb__tab` selectors isolated to conference tables and league tabs so existing DOM invariants hold.

## Verification (Rule 73: 2026-12-13)

- `npm run build` (`dotnet fable src/Tonight.fsproj --outDir build && node scripts/build-site.mjs`): **PASS** (0 errors, 0 warnings on edited files; `public/index.html` 107,172 bytes).
- `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs`: **371/371 checks PASS**.
- `GATE_NO_BROWSER=1 node scripts/confidence.mjs`: **14/14 non-browser rows PASS** (`tree-not-mutated`, `no-session-overlap`, `build`, `no-warnings`, `scaffold`, `poll-governance`, `forecast-pull-only`, `suite`, `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors`, `mutation-record`, `outbox-pairing`).
- **Not verified:** Live rendering of `/nfl/projections` and `/nfl/scenarios` against a deployed `field-relay-nba` worker (`render-check.mjs` mocks the relay from `test/fixtures/`).

## Manifest

- Source: `src/Tables.fs`, `src/TablesView.fs`
- Session doc: `outbox/cc-session-2026-12-13-nfl-playoff-projections.md`
