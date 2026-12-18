# 2026-12-18: the three picks are saved (field-tonight)

Owner, 2026-12-18, answering the Rule 47 question in the relay CC-CMD: "the point is that all three must be saved somewhere for later retrieval, computation should follow Claude's best recommendations."

## The recommendation, and why (stated so it can be overruled)

The page computes (one implementation: `src/Scout.fs`, `src/DeepCuts.fs`); a runner loads the DEPLOYED page in Chromium, reads which game each tier named, and commits `outbox/picks/<day>.json`. Rejected: porting Scout to the relay (a second implementation that drifts, and Rule 47); a worker write route for the page to post to (an unauthenticated write path anyone could overwrite); computing in Node on the runner (the page's inputs, the My services signal and the feed assembly in `Program.fs`, are not a library). The relay is untouched: nothing is written to it, and the relay CC-CMD's Part 3 is superseded.

## Built

- `src/PickView.fs`: `data-pick-tier` and `data-pick-game-id` on the leader element of each pick (Field's Pick, Scout's Pick, each Deep Cuts window that chose). The text is for people; these are for the recorder.
- `scripts/picks-record.mjs`: pure logic (`namedIds`, `duplicates`, `buildRecord`, `judge`, `appendRecord`, `etDay`) with a `--self-test` (16 cases plus 3 deliberately wrong expectations that must be refused), and the browser half. A record: day, capturedAt, asOf, clockSimulated, site, version, the three tiers with their panel text, `duplicates` (a game named by two picks), `tiersNamed`. The run is PASS only when all three panels were read and no game is named twice; its output names its coverage.
- `scripts/mutate-picks-record.mjs`: Rule 90, 18 mutants of the pure logic, 18 caught. The first run had one survivor ("an unread Scout's Pick tolerated"): no self-test case left only that panel unread. A case was added; 18 of 18.
- `.github/workflows/picks-record.yml`: daily 10:20 UTC (after the relay's 09:00 UTC cron wrote Field's Pick, before the first window), and `workflow_dispatch` with `day` and `at` for a later snapshot or a past day. Lands the record with `scripts/commit-record.sh`, and the job fails if the recorder did not PASS.
- `outbox/picks/README.md`: the record's shape and how to retrieve it.
- `scripts/render-check.mjs` (scenario R): the three panels carry the ids of the games they name. Broken on purpose (the Scout attribute removed): that check, and only that check, went red (372 of 373); restored, 373 of 373.

## Limits, stated

- A record is what the page said at capture time. For a PAST day recorded with `--at`, the finished games read as not yet played, but the standings-based gates (B, C, F) read the feeds as they are now: the record says `clockSimulated: true` and claims no more. Standings as of a past date is the relay CC-CMD's Parts 1 and 2 (facts the relay may serve), not built.
- The browser half has not run on a runner yet; its first run is the next step (below).
- Reading a saved past-day pick back into the page is not built.

Gate on this commit: 15 of 15 (100%), full mode with Chromium.
