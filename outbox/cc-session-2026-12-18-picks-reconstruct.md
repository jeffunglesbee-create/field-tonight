# 2026-12-18: the picks of a past day, reconstructed beside the recorded ones (field-tonight)

Owner, 2026-12-18: "Past day picks, we want them reconstructed in a way that doesn't overwrite anything, otherwise other processes will get stuck on rule 45 and won't let go."

## What Rule 45 is here (probed, not assumed)

grep over the three repos: Rule 45 is "no legal verdicts": whether a data source's terms allow a copy is for a human, and a process that finds data it cannot clear stops and waits (`src/cbbd.js`, `scripts/capture-cfb-board.mjs`, `scripts/make-synthetic-ratings-rows.mjs`). So the reconstruction (a) overwrites nothing, so a recorded file never changes under a reader, and (b) writes no source value: ids and gate NAMES only, no panel text, no market value.

## What was built

- `src/PicksReconstruct.fs`: `preSlate` puts a finished game back as it stood before it began (no score, not finalised, no overtime, no closing line); `reconstruct` asks the same `Scout.chooseScoutExcludingAtWith` and `DeepCuts.boardExcludingAtWith` the page runs, at 10:00 UTC of the day, Field's Pick (as the relay stored it that day) excluded from Scout's Pick, both excluded from Deep Cuts. The record: day, method `pre-slate-v1`, `reconstructed: true`, asOf, builtAt, field/scout/deep (ids, outcome, qualifying gate names, basis, the ids it was level with), `feedsUnavailable`, `inputs`, `duplicates`.
- `src/PicksReconstructMain.fs`: `node build/PicksReconstructMain.js --day D --context <file> [--pick <file>] --out <file>`. FIRST WRITE WINS: an existing `--out` is left exactly as it is (it says EXISTS, exit 0). Proven on the real capture of 2026-10-10 by running it twice.
- `scripts/picks-reconstruct.mjs`: reads the relay's archive on pull for each past day (a day that is not before today in ET is refused: today is recorded by `picks-record`), calls the F#, and prints coverage (days asked, reconstructed, kept as they were, failed). A day whose archive does not answer HTTP 200 with JSON is a FAILED day, named, with nothing written; the run exits 1 after the others.
- `.github/workflows/picks-reconstruct.yml`: dispatch only (`from`, `to`); builds the F# on the runner; commits `outbox/picks/reconstructed/<day>.json`.
- Where it lives: `outbox/picks/reconstructed/`, a different directory from the recorded `outbox/picks/<day>.json`, which no reconstruction step opens for writing.

## What a reconstruction is NOT (stated in every record)

It is not what the page showed. Gates B (milestones), C (clash) and F (table stakes) read standings and statistics as they are now; for a past day they are not asked (`Scout.noFeeds`: each answers "cannot tell", never an invented yes or no, and the record names them in `feedsUnavailable`). The pick is the one the broadcast, series, tournament-stakes and coin-flip gates make from the archived streams, notes and opening line. So it can differ from the pick the page made that morning; where both exist, both are kept.

## Verified

- Suite 1377 of 1377 (5 new rows, each with a counterexample): `preSlate` turns a Final game Scheduled; a day that is over is reconstructed (Field's Pick s1, Scout's Pick s2, Deep Cuts s3; with no Field's Pick, Scout's is s1); the record says reconstructed, the method and the three unavailable feeds, with no duplicate; no panel text or market value in the record; `duplicates`.
- Mutation (Rule 90): 8 new entries, 8 of 8 CAUGHT on their named rows (the result kept, the finalised stamp kept, the closing line kept, Field's Pick not excluded, Scout's Pick not excluded from Deep Cuts, not marked reconstructed, a feed left unnamed, duplicates miscounted). Two of my first rows compared a constant with itself (`METHOD`, `FEEDS_UNAVAILABLE`) and could not have caught a change to it: rewritten against the literal values before the mutants were run.
- `scripts/picks-reconstruct.mjs --self-test`: ok, with wrong expectations refused.

Gate on this commit: 15 of 15 (100%), full mode with Chromium. Record 1231 of 1231 CAUGHT, `mutation-record-check` 0 problems.

## First run on a runner

`picks-reconstruct.yml` run 50317961802, 2026-12-01 to 2026-12-17: `coverage: 17 past day(s) asked; reconstructed 17, kept as they were 0, failed 0`, PASS. Records `outbox/picks/reconstructed/2026-12-01.json` to `2026-12-17.json`. The recorded `outbox/picks/2026-12-18.json` is untouched (not opened by the run).

What they say (read from the committed files): Field's Pick as the relay stored it passed on 14 of the 17 days and the relay held no pick section on 3 (12-09, 12-14, 12-17); on no day in this range is there a Field's Pick to exclude. Scout's Pick chose on all 17 days (NHL or NBA on 6, FA Cup on 3, the Champions League or Europa League on 3, the EFL Cup on 3, and two more NBA days); Deep Cuts chose 0 to 6 windows a day; no record names a game twice.

Not claimed: that these are the picks the page made on those mornings (gates B, C, F were not asked), nor that the high pass rate of Field's Pick is correct: it is what the relay stored, and not examined here.

Re-running the same range is a no-op: every day is EXISTS and kept (the F# was exercised on a second run against a real capture; the workflow was not re-run).

## Second run: 2026-05-01 to 2026-11-30 (owner: "Picks From 5-1-26 to 11-30-26 please")

`picks-reconstruct.yml` run 50333034989 (dispatched once; the interrupted tool call had already started it, so no second dispatch was made): `coverage: 214 past day(s) asked (2026-05-01 to 2026-11-30); reconstructed 214, kept as they were 0, failed 0`, PASS. Commit `8cbd7cf`; `outbox/picks/reconstructed/` now holds 231 files (2026-05-01 to 2026-12-17). The recorded `outbox/picks/2026-12-18.json` is untouched.

Read from the 214 committed files: 3 days had no games in the archive. Field's Pick as the relay stored it existed on 7 days, passed on 146, and the relay held no pick section on 61 (read as "none", never guessed). Scout's Pick chose on 130 days, none qualified on 27, and on 57 it was held because a qualifying game's broadcast cannot be told from the archive (the 2026-11-17 ruling: unknown is not "not national"), so those days have no Scout's Pick and no Deep Cut for those games. Deep Cuts chose 236 windows in all. No record names a game twice.

Not claimed: that the 57 held days would have had a pick on the morning (the streams the page saw may have been richer than the archive's); the reconstruction does not ask gates B, C and F (every record says so).
