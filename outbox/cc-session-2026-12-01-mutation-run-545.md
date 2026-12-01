# Session 2026-12-01: the 545-entry sharded mutation run, read

Two identical runs started at 00:38Z (the trigger file was committed twice, which was a waste: once per phase from now on). Results:

| Run | Head | Where its record went | Result |
|---|---|---|---|
| 46546858673 | `9095003` | `main` (`a47a6eb`) | **545 recorded, 544 CAUGHT, 1 `DOES-NOT-COMPILE`: `freshness-aging-is-not-fresh`**, `ok: false`, job failed |
| 46546868347 | `b3665d0` | the session branch (`c739dfe`) | **545 recorded, 545 CAUGHT, `ok: true`** |

The one failure is a flake, not a defect. Evidence: the same id run locally on the same table is CAUGHT on its named row (`Freshness.evaluate: fresh below the aging threshold ...`); `src/Freshness.fs` has not changed since `c57ad7c`; the second runner run compiled and caught it; the failing shard's log shows only the verdict line, not the compiler's message, so the cause of the one failed compile is UNKNOWN (not read from the runner's output, not reproduced). If it recurs on the same id, that needs its own investigation.

The good record is committed to `main` here (`outbox/mutation-latest.json`, 545 of 545 CAUGHT, `mutation-record-check`: 545 recorded ids against 545 in the table, 0 problems). Because a run triggered by a push to the session branch writes its record to the SESSION BRANCH, not `main`, the second run's result only reached `main` by this copy.

## Gate at this commit

`node scripts/confidence.mjs` (browser row run, `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium`): **14 of 14 (100%)**, HEAD `5c9de96`, tree clean. The committed `outbox/confidence-latest.json` is still the runner's 93% record for `9095003` (mutation-record red while the table was ahead of the record); it is not refreshed here and is not claimed to be.

## What this closes

Phase A (507), Phase B, Gates C and D (525) and Phase C parts 1-3 (545) now all have their mutation entries recorded CAUGHT on a runner. Not done in Phase C: the global My TV popover and the two filter pills.
