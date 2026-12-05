# Session 2026-12-04 — Step 5: UEFA League Phase Tabs (`Ucl`, `Uel`, `Uecl`) & Projection Wiring

## What changed
- Added `Uel` (`Europa League`) and `Uecl` (`Conference League`) to `Tables.League`, `Tables.all`, `key`, `label`, `sportOf`, `route`, and `Tables.build`, and renamed `Ucl` from `"UEFA Table v1"` to `"Champions League"`.
- Committed real Step 1 runner captures `test/fixtures/standings-uel-2026-12-05.json` and `test/fixtures/standings-uecl-2026-12-05.json` (each 36 clubs, `[8; 16; 24]` feed zones) and exposed them in `Fixtures.fs`.
- Added `Tables.uefaBerthsFromZones` and `Tables.withUefaProjection` (generic over `8` matches for UCL/UEL, `6` for UECL).
- Wired `TablesView.fs` to attach the honest `ProjectionRefused` note (`"Season projection unavailable: remaining UEFA schedule route not on relay"`) on `Ucl`, `Uel`, and `Uecl` until a relay UEFA schedule route is cleared/added (Rule 45).
- Updated `Suite.fs` (`Tables.all` order + `withUefaProjection` test) and `scripts/render-check.mjs` (mocking UEL/UECL standings and verifying 36 clubs + `[8, 16, 24]` cutlines on both tabs).

## Verified
- `confidence.mjs --record` (14 of 14 rows).
