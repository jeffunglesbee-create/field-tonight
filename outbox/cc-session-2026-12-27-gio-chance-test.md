# GIO: "What changed" needs a swing that passes a chance test (2026-12-27)

Built in field-laboratory first (`b20d0913` there; its record is `outbox/cc-session-2026-12-27-gio-swing-chance-test.md`).
Owner: "Yes" to "add the chance test in the laboratory and field-tonight and push both to main, which changes what the
public field-tonight page shows for those 54 matches".

## What the page does now
- A move of twenty points is shown only when a split that uneven comes up by chance less than 1 time in 20 (Fisher's exact
  test, two-sided). Otherwise one line: "The red card's effect on the shots: not read, ... which chance can do on counts
  like these." Chelsea v Aston Villa (2026-12-21) now reads this way.
- A spell has to pass the same test before it rules an explanation out.
- Every block that is shown names chance as still possible, so it no longer says the other explanations are ruled out.

Over the 260 matches with a sending-off that the relay held on 2026-12-26, the block is reported for 29 instead of 83.
8 of the 29 change a "Ruled out" to "Still possible". Figures and limits are in the laboratory's record.

## Changed
- `src/DismissalSwing.fs`: byte-identical to the laboratory's, method version 3.
- `src/Suite.fs`: the laboratory's rows, and two rows over the relay's real bytes: as played (withheld), and with three
  shots given to the other side (the paragraph).
- `scripts/render-check.mjs`: both states in the browser, on the same two inputs. The "What changed" checks had been
  running after the printed tally, which left them out of its count; the tally now prints after them.
- `scripts/mutations.mjs`: the laboratory's 23 entries for this module in place of 17; one `caughtBy` renamed.
- `outbox/mutation-latest.json`: 1352 of 1352 CAUGHT. 28 run today (this module and `MatchChange.fs`), 1,324 carried over
  from the previous record and not re-run; one entry that left the table was dropped.

## Checked here
- Build: no F# warnings. `VerifyMain`: 1510 of 1510.
- `scripts/render-check.mjs` in Chromium: the five "What changed" checks passed.
- 28 breaks (this module and `MatchChange.fs`), each applied and caught. Anchors: 1352 of 1352.
- `scripts/confidence.mjs` in this container: 100%, 15 of 15 rows, run on the uncommitted tree over `1e2afe7`.
- Not checked here: the deployed page. That follows the push.
