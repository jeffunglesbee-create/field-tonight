# Session 2026-11-30: Stay Up in the desk note follows live ticks (handoff task 2)

**Reproduced first (real Chromium, clock fixed to 23:30 ET so the 19:00-04:00 window is open, `?simulate=1`):** after card 0 is driven to a 24-21 Q4 1:12 reading, the ambient rail said `Stay up: YES — Close late — Indiana @ Nebraska.` while `#panel-desk-note` still said `Stay up: NO` (reason `2 games left with no active late-game or coin-flip signal`). Cause: `Program.fs` drew the desk note's editorial strip once at slate decode; the rail, the attention strip and the watch panel redraw from a Solid effect over the same card handles.

**Change:** `Scoreboard.appendEditorialSignals` is now idempotent (an existing `.editorial-strip` is replaced where it stands, so Morning After still follows it); `Program.fs` drives it from a `Solid.createEffect` over the same handles in its own root, disposed with the epoch. The briefs above it are still drawn once.

**Verified (commands run):**
- New render-check section P (3 checks: the desk note shows a signal at 23:30 ET; after the game goes live desk note and rail say the same verdict and it changed; exactly one strip survives the update). RED before the change (`desk: NO`, `rail: YES`), GREEN after. 56/56 (was 53).
- Rule 90 on the new "replaced, not stacked" check: making the strip stack (`appendChild` instead of `replaceChild`) turned two checks red (3 strips; verdicts differ); restored and rebuilt.
- Full confidence gate with the browser row, this working tree: see the commit message for the run.

**Not verified:** more than one live update in a row, or a game going back to final (the Stay Up verdict for finals is covered by the F# rows, not driven through this page); the other half of handoff task 3 (PickView watch labels reacting to `My services`) is not touched here.
