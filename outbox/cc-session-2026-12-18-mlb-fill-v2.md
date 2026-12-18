# 2026-12-18: MLB fill for the reconstructed picks (pre-slate-v2)

Owner: "Yes, build the MLB fill from derived verdicts." Task A of `docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md` (BUILD-ON-A: added there, no new CC-CMD).

## Premise refuted before building (Rule 100)

The recommendation I put to the owner said a national TV broadcast disqualifies a game. The probe's own sample refutes that: Phillies at Cardinals, 2026-08-10, statsapi lists FS1 (isNational true) beside Cardinals.TV and NBCSP (false); the archive row for the same game reads "MLB.TV, FS1, Cardinals.TV, NBC Sports Phil" and Scout's Gate 0 qualifies it because a local outlet is listed. "Any national flag" would have disqualified it. Built instead: all TV broadcasts national means national; at least one TV broadcast not national means regional; no TV broadcast means no fill. Radio is not television.

## What was built

- `src/PicksReconstruct.fs`: `applyFill` (MLB only; only a null or blank `streams`; the archive's own value is never replaced), `filledIds`, `reconstructFilled` (method `pre-slate-v2`, fields `broadcastFill`, `filled`, `fillSource`), `reconstruct` (v1) unchanged in output. The stand-in outlets ("ESPN", "MLB.TV") are Scout's own registry spellings, held in memory only; the record stores the words "national" / "regional" per game id, never a broadcaster name (Rule 45).
- `src/PicksReconstructMain.fs`: `--fill <file>`; a verdict that is neither word fails the run.
- `scripts/picks-reconstruct-v2.mjs` (+ `mutate-picks-reconstruct-v2.mjs`, 15 of 15 mutants caught) and `.github/workflows/picks-reconstruct-v2.yml` (dispatch `from`/`to`): per past day, relay archive, then MLB's schedule only for days that have an MLB game without streams, matched by the probe's `clubKey`; writes `outbox/picks/reconstructed-v2/<day>.json` only for days with at least one game filled; first write wins; coverage line names days asked, written, nothing fillable, failed, and games filled, unmatched, with no TV broadcast, and MLB games the archive lacks (counted, never added).
- Page: reads recorded, then v2, then v1 (`src/Program.fs`); `PicksArchive.Filled`; the panel note says how many games were given a derived verdict (`PickView.savedNote`); `build-site.mjs` ships `picks/reconstructed-v2/`.
- `scripts/picks-saved-view-probe.mjs`: its oracle now prefers v2 over v1, the page's own order; a v2 day joins its default days.

## Verified

- Suite 1417 of 1417 (12 new rows, each with a counterexample that fails). Mutation table 1262 of 1262 CAUGHT: 13 new entries, and the 11 existing entries on the changed files re-run (11 of 11); merged locally, `mutation-record-check` 0 problems.
- Browser: render-check 400 of 400, with a new scenario that serves a v2 file for 2026-12-12 beside the repository's v1 file; breaking the order (v1 before v2) turned that row red (399 of 400), restored.
- Gate 100% (15 of 15) before the commit.

## Not verified here

The runner result (statsapi and the relay are unreachable from this sandbox): see the section below once the run lands. The deployed page showing a v2 day: `picks-saved-view-probe.yml` after the deploy.
