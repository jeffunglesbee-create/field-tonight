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

## The run (picks-reconstruct-v2, run 50362273352, commit 363b7c1, 2026-05-01 to 2026-12-17)

Its own coverage lines: 231 past days asked; 200 had no MLB game without streams; **v2 written for 30 days**, kept 0, nothing fillable 1, failed 0. 295 MLB games without streams on the days that had any; **filled 292** (24 national, 268 regional); 3 unmatched to MLB's feed; 0 matched but without a TV broadcast; **124 MLB games MLB's feed lists that the archive lacks (counted, not added)**. `outbox/picks/reconstructed-v2/` holds 30 files; none names a broadcaster (grep for ESPN, FS1, MLB.TV, NBC, Sportsnet, YES, Apple, Peacock in them: none), every one says `pre-slate-v2`, none names a game twice.

## What it changed against v1 (read from the 30 file pairs)

- **Scout's Pick: 20 of the 30 days went from "held on broadcast" to a chosen game.** 10 days did not change. No day went from "none qualify" to chosen, and no day's Scout's Pick moved from one chosen game to another.
- Deep Cuts: the window choices changed on 14 days.
- Against the census: MLB had held games on 26 of the 57 held days; the fill turned 20 days from held to chosen. Intersected with the census (`outbox/picks-census-latest.json`, per-day verdicts): all 20 changed days are among the 26 days on which MLB had held games and Scout's Pick was held, so the fill resolved 20 of those 26. The census line "the only sport with held games on 2" meant no other sport was held on those 2 days; it was not a bound on what a fill can resolve, because a filled MLB game that qualifies can be chosen on a day other sports are still held. 57 stays the v1 number; v2 does not replace it.
- Days before 2026-05-25 have no MLB rows in the archive, so there was nothing to fill; the archive's missing MLB games (124 in the MLB feed on these days) are not recoverable by a fill.

## The deployed page (picks-saved-view-probe, run 50363906846, after the deploy of 6ca53cc)

PASS on 4 past days, 0 problems: 2026-05-25 and 2026-06-20 (v2 changed Scout's Pick from held to chosen, so a match to the v2 oracle means the page showed v2, not v1), 2026-06-21 (v2 file, Scout's Pick unchanged), 2026-12-12 (v1 only). Coverage as the probe prints it: 4 days read, chips seen on 3, the recorded read-back not exercised (no recorded day was past).

## Not verified

The recorded read-back on the deployed site: 2026-12-18 is still today; it becomes past after midnight ET, then dispatch `picks-saved-view-probe.yml`. Other sports' missing `streams` (task B) is a relay backfill and needs its own CC-CMD in field-relay-nba; not built.
