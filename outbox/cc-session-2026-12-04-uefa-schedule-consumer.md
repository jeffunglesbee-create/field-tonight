# Session 2026-12-04 — UEFA Schedule R2 Producer & `field-tonight` Consumer

## What changed
- Added `scripts/build-uefa-schedule.mjs` (`--self-test`, `--dry-run`, and R2 upload + read-back verification to `uefa/2026-27/schedule-{slug}.json`) and `.github/workflows/uefa-schedule-update.yml` (daily `06:15Z` + `workflow_dispatch`).
- Added `Standings.teamIdsFromString` (`src/Standings.fs`) mapping ESPN `team.id` -> `team.shortDisplayName`.
- Added `Tables.uefaScheduleRoute` and `Tables.uefaScheduleFromBody` (`src/Tables.fs`) joining unplayed UEFA fixtures by ESPN team ID (zero name ambiguity, 0 missing across all 54 + 54 + 36 = 144 remaining fixtures).
- Wired `TablesView.fs` (`Ucl`, `Uel`, `Uecl`) to pull `/uefa/schedule/{slug}` on tab load and pass into `Tables.withUefaProjection`.
- Committed real schedule captures `test/fixtures/schedule-uefa.{champions,europa,europa.conf}.json` and updated `Fixtures.fs`, `Suite.fs`, and `render-check.mjs`.

## Verified
- `node scripts/build-uefa-schedule.mjs --self-test` & `--dry-run`: 144/144 UCL (54 unplayed), 144/144 UEL (54 unplayed), 108/108 UECL (36 unplayed), 0 missing IDs.
- Full 14-row `confidence.mjs --record` gate run.
