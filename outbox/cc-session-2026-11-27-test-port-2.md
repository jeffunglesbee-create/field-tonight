# Session 2026-11-27: test port, batch 2

**What:** five more laboratory suite groups, whole: Tennis scorelines, Tennis draws, Lineups, Lineup cards, Card forecasts. Suite 191 -> 302 rows (301 ported + 1 added here). Needed the laboratory's `Fixtures.fs` (trimmed to the three captures these groups read: tennis live, tennis draw, EPL table; copied to `test/data/`) and `FixturesNode.fs` (reads `test/<path>`). Neither ships: `build-site.mjs` `ships()` and `deploy.yml` now exclude Fixtures and FixturesNode as well as Suite.

**Verified (commands run):** build compiles; `node build/VerifyMain.js` 302/302 (plus the expected-red `broken` harness row); `dotnet build` 0 F# warnings; `check-scaffold` 6 properties none violated.
Mutations (Rule 90, anchor asserted unique, each restored): `Draw.isComplete` drop winner test CAUGHT; `CardForecast.decide` away club names the home club CAUGHT; `Lineups.tryPlayerName` blank-name guard CAUGHT; `Lineups.markFor` swap Predicted/Confirmed marks **NOT CAUGHT** by the ported rows.

**Finding (laboratory suite gap, reproduced here, not yet filed there):** the laboratory's "the mark is a property of the row" rows compare the two marks with each other and with the words, so swapping which standing gets which mark passes. Added one row here pinning the direction; broken on purpose: caught (301/302). The same gap exists in field-laboratory's `Suite.fs` (its `lineups-mark-says-one-thing` mutation covers the word, not the direction). Not verified: that the laboratory's full mutation table lacks it (grep of `markFor` in `scripts/mutation-check.mjs` found only that one id; not run there).

**Not verified:** browser render check not run locally (sandbox Chromium); `verify` runs it. Laboratory mutation table not ported.

**Still unported groups:** zone, matchups, grading, units, game state, weather, stats, routing, team colours. Excluded (modules not shipped): Tactical Lock, Flow, Gravity Well, Second Wind, BDB scout.
