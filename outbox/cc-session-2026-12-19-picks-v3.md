# 2026-12-19: pre-slate-v3, the picks over the archive after the relay's streams backfill (task D)

Owner, 2026-12-19: after the relay's follow-ups, "start task D". `docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md`, task D (BUILD-ON-A: added there, no new CC-CMD).

## Built
- `src/PicksReconstruct.fs`: `METHOD_V3 = "pre-slate-v3"`, `reconstructV3` = v1's computation, no fill of its own. The archive now holds the broadcasts (field-relay-nba backfilled 768 blank `streams` by 2026-12-19, MLB's null rows included), so no derived verdict is added; v3 differs from v1 only in its method and in the games the archive now has streams for. A suite row proves the two records differ in the method and nothing else.
- `src/PicksReconstructMain.fs`: `--method v3` (refuses `--fill`, and any other method name). `scripts/picks-reconstruct.mjs` passes it through. `.github/workflows/picks-reconstruct-v3.yml` writes `outbox/picks/reconstructed-v3/<day>.json`, first write wins, beside v1, v2 and the recorded picks.
- Page: reads recorded, then v3, then v2, then v1 (`src/Program.fs`); `PicksArchive.Method`; a v3 note says the archive was backfilled (`PickView.savedNote`); `build-site.mjs` ships `picks/reconstructed-v3/`. `scripts/picks-saved-view-probe.mjs` oracle follows the same order.
- `scripts/archive-streams-ledger.mjs` (ids, dates and tiers of the rows the relay's backfill filled, rebuilt from that repository's apply artifacts) and `scripts/picks-v3-compare.mjs` (per day: games gained, whether Scout's Pick and the Deep Cuts windows changed against v2 else v1, held to chosen, a change with no game gained set apart). Both with self-tests; `scripts/mutate-picks-v3.mjs` 12 of 12.

## Verified here
- Suite 1422 of 1422 (5 new rows). Mutation table 1268 of 1268 CAUGHT: 6 new entries and the 24 existing entries on the changed files re-run (30 of 30), merged locally, `mutation-record-check` 0 problems. One earlier entry's anchor moved with my edit (`tonight-picksarchive-filled-defaults-to-one`) and was re-anchored.
- render-check 401 of 401 with a new scenario that serves v2 and v3 for one day beside the repository's v1; breaking the order (v2 before v3) turned that row red (400 of 401), restored.

## The run (picks-reconstruct-v3, run 50432147656, after the relay's backfill finished)
- 231 past days reconstructed into `outbox/picks/reconstructed-v3/`, 0 kept, 0 failed. Ledger: 800 filled rows (espn-board 618, espn-summary 3, cfl-fixtures 53, bsd 88, nhl-landing 38).
- Comparison against v2 where one exists, else v1 (`outbox/picks-v3-compare-latest.json`, 231 of 231 days compared): games gained on 130 days; Scout's Pick changed on 8 days (held to chosen 3, chosen to another game 5), chosen to held 0; a Deep Cuts window changed on 9 days; Field's Pick on 0; changes on days with no game gained: 0.
- Deployed page: picks-saved-view-probe run 50432588095, 5 days MATCH against an oracle that prefers v3 (2026-05-01, 05-07, 08-07, 11-06, 12-12); on 05-07 and 08-07 v3 differs from the earlier record, so the match means the page showed v3.

## Not verified
The recorded read-back on the deployed site (2026-12-18 is not yet past in ET at the time of writing).
