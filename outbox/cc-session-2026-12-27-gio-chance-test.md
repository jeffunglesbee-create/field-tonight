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

Over the 260 matches with a sending-off that the relay held on 2026-12-26, the method reports a swing for 29 instead of
83. 8 of the 29 change a "Ruled out" to "Still possible". Figures and limits are in the laboratory's record.

Those are counts from the stored data, not from this page. The page builds the block only when the match's relay row has
ESPN's match id and both team ids. Read from `/context/date` on 2026-12-27 (43 dates):

| The 83 matches the older method reported | Now withheld | Still reported |
|---|---|---|
| row has all three ids: the page can show it | 11 | 3 |
| ids missing: "not read, which match, sides or goals these records are about", before and after | 40 | 23 |
| no row on the date carries the match's BSD id | 3 | 3 |

So the change shows on 14 of the 83, not on all 54 withheld as the question that was approved said.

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

## The public page after the push (2026-12-27 01:17 UTC)
`version.txt` served `3bb8a83`; `verify` run 52036076673 and deploy run 52036832820 succeeded. Read in Chromium:
- Chelsea v Aston Villa (2026-12-21): "not read, Chelsea's share of the shots moved by 32 points, which chance can do on
  counts like these."
- Venezia v Sassuolo (2026-12-07): the block, with "Still possible: chance" and "2 other explanations are still open".
- Hamburg v Bayern (2026-11-28, a row without team ids): "not read, which match, sides or goals these records are about."

