# Session 2026-12-04 — Step 4: Port EPL Phase 2 Season Forecast to `field-tonight`

## What changed
- Ported `src/SeasonForecast.fs` from `field-laboratory` (byte-identical) and registered it in `src/Tonight.fsproj` after `Forecast.fs`.
- Added strict `/fpl/fixtures` decoder (`Fpl.RawFixture`, `Fpl.fixturesFromString`) and club join (`Fpl.remainingForTable`) in `src/Fpl.fs`, using `Fpl.clubOfAbbrev` (`MNC -> MCI`, `MAN -> MUN`).
- Committed `test/fixtures/fpl-fixtures-2026-12-05.json` (from `outbox/season-probes-20261205T0432Z/fpl-fixtures.json`) and exposed `Fixtures.fplFixtures ()` in `src/Fixtures.fs`.
- Added `Tables.berthsFromZones` (deriving UCL/UEL/Relegation berths from `eng.1` zone notes) and `Tables.withEplProjection` in `src/Tables.fs`.
- Wired `TablesView.fs` (`load` for `Tables.Epl`) to pull `/fpl/bootstrap-static` and `/fpl/fixtures` once on tab load, rendering method-tagged (`data-method="scoreline-poisson-v1"`) projection columns (`Proj`, `Title`, `UCL`, `UEL`, `Rel`) or a named refusal (`data-proj-refused="true"`).
- Added 6 `Season forecasts` checks in `src/Suite.fs` and browser checks in `scripts/render-check.mjs` (both refused and active EPL projection).

## Verified
- `check-forecast-pull-only.mjs`: automatically scans `src/SeasonForecast.fs`, `src/Tables.fs`, `src/TablesView.fs`, and all `src/*.fs`.
- Full 14-row `confidence.mjs --record` gate run (including `page-in-a-browser` with `/usr/bin/google-chrome`).
