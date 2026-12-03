# cc-session 2026-12-03: the NFL recent-EPA builder, ported from jubilant-bassoon

Owner, 2026-12-03: "all of this should have been on tonight not jubilant bassoon" and "port ... everything built in jubilant bassoon to field-tonight". Reference plan:
the pasted "Cross-Sport Stats & Dossier Plan", section 2 item 2 (NFL last-4-weeks vs season EPA), tracked in field-relay-nba `docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md`
(BUILD-ON-A: added to that CC-CMD, not filed again). This entry covers the first of the three things built in jubilant-bassoon: the producer of `team_epa_recent.json`.

## What was ported

| from jubilant-bassoon | to field-tonight |
|---|---|
| `scripts/build-ngs-data.py` section 7b (`aggregate_team_epa_recent`, `build_team_epa_recent`, `RECENT_WEEKS = 4`) | `scripts/build-team-epa-recent.py` |
| `scripts/test-team-epa-recent.py` (12 checks, 13 mutants) | `scripts/test-team-epa-recent.py` (30 checks, 31 mutants) |
| the self-test step and the schedule in `nfl-ngs-update.yml` | `.github/workflows/nfl-team-epa-recent.yml` (Monday 07:30Z and dispatch) |

`aggregate_team_epa_recent` is the same code: `diff` of the two files over `RECENT_WEEKS = 4` through the end of the function printed nothing.

## What changed on purpose

jubilant's `upload_to_r2` printed an error and went on, and `write_outbox` kept a copy that the relay's raw-GitHub fallback served. This builder has ONE sink, R2, and no copy.
So a missing credential, a refused write, an answer without `success: true`, an empty table, or a read-back that differs from what was written all RAISE and the job goes red.
New checks and mutants cover each of those, the envelope (`season` is the data's, `targetYear` is the run's), the season-year rule and the walk-back.

## Verified, and how

- `python3 scripts/test-team-epa-recent.py`: 30/30 checks, 31/31 mutants caught, 0 harness errors (each mutant's anchor asserted unique and applied before it counts).
  Added to `verify.yml` and to the `harness-self-tests` row of `scripts/confidence.mjs`.
- The envelope and row shape the relay serves for this file were read from the live route on 2026-12-03 (field-relay-nba run 47187360785, 8 of 8 assertions), and the row
  shape this builder writes is the one that run asserted.

## NOT verified (Rule 91: coverage)

COVERAGE: the aggregation, season-year rule, walk-back, build, publish, `r2_put`, `r2_get` and `main`, with the network and R2 replaced by stand-ins.
NOT exercised: a real R2 write, a real nflverse download, the parquet reader.

## Premises, and the one command that refutes each (Rule 100)

1. **This repo's `CLOUDFLARE_API_TOKEN` may write to the `field-relay-data` R2 bucket.** UNTESTED. It is the deploy token; nothing read so far says it carries R2 write.
   Refutation: dispatch `nfl-team-epa-recent.yml`. A 403 fails the job with Cloudflare's own error and writes nothing. If that happens the fix is a token with R2 write
   (the owner's to issue), not a fallback.
2. **The relay serves `/nflverse/team_epa_recent.json` from R2 first.** Read: `src/index.js` line 20335 lists it in the route's R2 files. Refutation, after the first dispatch:
   the live route's `updated` must equal the new job's stamp.

## Sequence, and what is not done yet

1. Commit this and dispatch `nfl-team-epa-recent.yml` (this entry's commit).
2. Confirm the live route serves the new job's object (`updated` newer than jubilant's).
3. Only then remove the section 7b builder, its test, its workflow step and `outbox/nfl/team_epa_recent.json` from jubilant-bassoon; remove the entry from the relay's
   `NFLVERSE_OUT_ALLOWED`; update the relay's CONTRACTS producer line; relax the relay's live verifier's `same-run` check (two producers existed for a while, one after).

Not part of this commit: the field-tonight consumers (NFL decoder and Dossier rows, the EPL FPL decoder, CBB ratings). The plan's section 1 describes them as wired; the pushed
`main` of this repo has no `Fpl.fs`, no `EspnSummary.fs` and no NFL EPA decoder.
