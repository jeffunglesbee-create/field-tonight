# Phase 2 — 6-Layer Post-Game Debriefs (Compile-Time `AmnestyZone` Witness)

- **Sealed amnesty helpers & late-opening field (`src/Desk.fs`):** Added `KickoffLateMinutes: float option` to `Desk.Odds` (decoded from `_kickoff.late_minutes`) so post-kickoff backfill snapshots are never treated as pre-game openings. Added `AmnestyZone`-gated `dramaPeakPct`, `dramaTier` (`MUST`/`HOT`/`HEATING`/`QUIET`), and `highTensionMinutes` keeping `SealedDrama` and `SealedArc` sealed.
- **Typed Debrief domain (`src/Debrief.fs`):** Ported and upgraded `jubilant-bassoon`'s `src/debrief/index.ts` (`buildDramaUnsealed`, `buildFieldWasWatching`, `buildOddsStory`, `buildOddsMovement`, `SeriesArc`, `BracketDelta`, `build`). Every builder requires `Desk.AmnestyZone` at compile time, eliminating runtime/grep-only post-game gating. `OddsScenario` models all four outcomes (`Upset`, `Sweat`, `Draw`, `Chalk`) without coercing missing scores to `0-0` or folding draws into `Upset`/`Sweat`. `OddsMovementSummary` refuses late-captured openings and identical/non-sequential timestamps (ADR-002 Rule F plain text).
- **Debrief card UI (`src/DebriefView.fs`, `src/Scoreboard.fs`, `site/index.html`):** Mounted `DebriefView.renderFrontChip` (compact `UPSET`/`SWEAT`/`DRAW`/`CHALK` badge) and `DebriefView.renderDebrief` (collapsible `Post-game debrief` disclosure stopping click/keydown propagation) strictly inside `Scoreboard.render`'s `amnestyZone (gameState game)` branch.
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors (`FS0025` enforced).
  - `node build/VerifyMain.js`: 7 new counterexample-backed checks in `Suite.fs` under `"Post-game debriefs"`.
  - `node scripts/render-check.mjs`: 2 new Chromium checks verifying zero debriefs on Scheduled MLS cards and `SWEAT`/`DRAW` front badges + collapsible layers on Final EPL cards without flipping the card.
  - Full 14-row conjunction confidence gate (`node scripts/confidence.mjs`): verified before push.
