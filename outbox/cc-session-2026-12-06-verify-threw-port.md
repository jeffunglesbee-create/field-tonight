# Session Record: `Verify.run` catches a raising predicate (port of the laboratory's `7acecb69`)

- Date: 2026-12-06
- Repo: `field-tonight`
- Scope: `src/Verify.fs` (byte for byte from the laboratory's `7acecb69`, checked with `cmp`), `src/VerifyMain.fs` (the laboratory's four self-test rows, applied with `git apply`: the hunk applied clean), `scripts/mutation-lib.mjs` (`failingRows` reads a `THREW` row as failing), `scripts/mutation-check.mjs` (one engine self-test row), `scripts/mutations.mjs` (5 entries appended, `origin: "field-laboratory"`), this entry.
- Authority: the laboratory's `docs/CC-CMD-2026-12-06-verify-run-throwing-predicate.md` (Task 2) and the owner's brief for the knockout-leg port (14 of 14, push to `main`). The reason, the probe block and the premises are there and are not repeated here beyond what this repository measured.
- No ESPN request was made, no ESPN-reading workflow was dispatched by this session, and no Drive upload was dispatched.

## What this repository measured (2026-12-06, this container)

| claim | command | result |
|---|---|---|
| the engine would not have seen a `THREW` row | `node scripts/mutation-check.mjs --self-test` with the new row and the OLD regex `^(FAIL\|NO TEETH)\s` restored in `scripts/mutation-lib.mjs` (then the new regex put back) | `[]`: a suite whose only failing rows are `THREW` would have ended CRASHED again. The new engine self-test row is red on that regex (`got [] want ["a raising row"]`, run with the old regex restored) and green on the new one |
| it compiles with no warning or error code | `npm run build > log; grep -ciE "warning (FS\|NU)[0-9]+\|error FS" log` | exit 0, 0 matches |
| the F# suite holds | `node build/VerifyMain.js` | `1268/1268 checks held`, exit 0; the four new self-test rows print `PASS` by name |
| pull-only | `node scripts/check-forecast-pull-only.mjs` | `6/6 claims held (scanned 74 src/*.fs, 6 pure)` |
| **the crashing mutation is now caught** | `node scripts/mutation-check.mjs --ids forecast-standings-long-name-read,<the five>` | **6 of 6 CAUGHT**, 5 min 38 s. `forecast-standings-long-name-read`: CAUGHT on 30 rows (it was CRASHED with no failing row). Each of the five carries a `caughtBy` and each was CAUGHT, not CAUGHT-WRONG-ROW |
| anchors | `node scripts/mutation-check.mjs --anchors` | `checked 1124 of 1124 anchors: 0 not exactly once` |
| the engine self-test | `node scripts/mutation-check.mjs --self-test` | ok |

## The gate on this commit, and why it is not 14 of 14

The table now has 1124 ids and the committed record (`outbox/mutation-latest.json`, from run 47600276194) has 1119 and a CRASHED verdict, so `mutation-record` is red and is expected to be: it is the one row that only a `mutation-run` over this tree can turn green. The session branch is where that run happens; `main` receives the source, the record and the `--record` result in one push.

## Not verified, and what unblocks each (Rules 73, 74, 91)

1. **That no other mutation changes verdict** (the laboratory CC-CMD's premise P2): only a `mutation-run` over the whole table can say. Unblock: the run that follows this commit; the merged record's `notGood` must be empty and its tally `{"CAUGHT":1124}`.
2. **The 14-row gate**: not run on this commit; it is run after the record lands, with `--record`, before the push to `main`.

## HEAD progression

`c0816d9` (session branch tip on arrival: the UEFA port `b614b8f` and two record commits) -> the commit this entry is in.
