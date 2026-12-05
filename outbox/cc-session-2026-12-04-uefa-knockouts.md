# Session Record: UEFA Knockouts in Lens 3

- Date: 2026-12-04
- Repo: `field-tonight`
- Scope: `src/SeasonForecast.fs`, `src/Tables.fs`, `src/TablesView.fs`, `src/Suite.fs`, `scripts/render-check.mjs`

## Changes
- Ported `SeasonForecast.fs` (with `KnockoutProjection`, `KnockoutOutcome`, `simulateUefaKnockouts`) from `field-laboratory`.
- Added `Tables.withUefaKnockouts` returning `"Seeded Knockout Bracket"` (`Columns = ["Seed"; "R16"; "QF"; "SF"; "Final"; "Win"]`, `CutlineAfter = [8]`, 24 rows) and `ProjectionActive("scoreline-poisson-v1", ...)`.
- Added `League Phase` / `Knockouts` stage toggle (`uefa-stage-league`, `uefa-stage-ko`) in `TablesView.fs` on `Ucl`, `Uel`, and `Uecl` tabs, defaulting to `League Phase` so initial 36-club league-phase rendering is unchanged.
- Added `Tables.withUefaKnockouts` test in `src/Suite.fs` (against UCL, UEL, and UECL captures) and `uefa-stage-ko` toggle assertion in `scripts/render-check.mjs`.

## Verification
- `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/confidence.mjs --record` (recorded on commit).
