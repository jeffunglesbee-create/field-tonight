# Session 2026-11-27: test port, batch 3

**What:** the remaining shippable laboratory suite groups: Forecasts, Time zones, Matchups, Grading, Units, Game state, Weather, Stats, Team colours. Suite 302 -> 428 rows (423 ported + 5 added here). `Fixtures.fs` regained the statsapi schedule capture (`test/data/statsapi-schedule-2026-06-29.json`) because Weather rows read it.

**Cut on purpose (modules not shipped here):** the Routing group (`Route.fs` is laboratory-only), and 303 lines / 20 rows inside Weather that test `PlayFrame` and `LaboratorySurface` (binary play frames, the laboratory's own surface). Also not ported: Tactical Lock, Flow, Gravity Well, Second Wind, BDB scout.

**Verified:** build compiles; `node build/VerifyMain.js` 428/428 (plus the harness's expected-red `broken` row); `dotnet build` 0 F# warnings; `check-scaffold` 6 properties none violated.
Mutations (Rule 90, unique anchor, restored each time): `Weather.compass` offset CAUGHT; `Desk.gameStateAt` score read CAUGHT (8 rows); `Stats.marginOf` sign flip **NOT CAUGHT** by ported rows; `TeamColours.tryColours` colour order **NOT CAUGHT** by ported rows.

**Findings (gaps in the laboratory's suite, reproduced here; the laboratory is unchanged):**
1. `comebackText` is read only at a zero margin, which a sign flip leaves unchanged. Added two rows (a 3-run lead reads "3-run gap"; a one-run game is "Within 1" whichever side leads). Both mutated: caught.
2. `tryColours` order ("PRIMARY FIRST") is asserted by no row, and `Scoreboard` feeds it to `Palette.choosePair`, which reads the list in order. Added a "Team colour order" group of three rows. Mutated: caught.
Not verified: that the laboratory's mutation table lacks both (grep for `marginOf` and `tryColours` in `scripts/mutation-check.mjs` found no entry; the table was not run).

**Not verified:** browser render check not run locally (sandbox Chromium); `verify` runs it. The laboratory's mutation table is not ported.
