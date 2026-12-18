# 2026-12-18: the three picks are saved (field-tonight)

Owner, 2026-12-18, answering the Rule 47 question in the relay CC-CMD: "the point is that all three must be saved somewhere for later retrieval, computation should follow Claude's best recommendations."

## The recommendation, and why (stated so it can be overruled)

The page computes (one implementation: `src/Scout.fs`, `src/DeepCuts.fs`); a runner loads the DEPLOYED page in Chromium, reads which game each tier named, and commits `outbox/picks/<day>.json`. Rejected: porting Scout to the relay (a second implementation that drifts, and Rule 47); a worker write route for the page to post to (an unauthenticated write path anyone could overwrite); computing in Node on the runner (the page's inputs, the My services signal and the feed assembly in `Program.fs`, are not a library). The relay is untouched: nothing is written to it, and the relay CC-CMD's Part 3 is superseded.

## Built

- `src/PickView.fs`: `data-pick-tier` and `data-pick-game-id` on the leader element of each pick (Field's Pick, Scout's Pick, each Deep Cuts window that chose). The text is for people; these are for the recorder.
- `scripts/picks-record.mjs`: pure logic (`namedIds`, `duplicates`, `buildRecord`, `judge`, `appendRecord`, `etDay`) with a `--self-test` (18 cases plus 3 deliberately wrong expectations that must be refused), and the browser half. A record: day, capturedAt, asOf, clockSimulated, site, version, the three tiers with their panel text, `duplicates` (a game named by two picks), `tiersNamed`. The run is PASS only when all three panels were read and no game is named twice; its output names its coverage.
- `scripts/mutate-picks-record.mjs`: Rule 90, 20 mutants of the pure logic, 20 caught. The first run had one survivor ("an unread Scout's Pick tolerated"): no self-test case left only that panel unread. A case was added.
- `.github/workflows/picks-record.yml`: daily 10:20 UTC (after the relay's 09:00 UTC cron wrote Field's Pick, before the first window), and `workflow_dispatch` with `day` for a later snapshot of today. Lands the record with `scripts/commit-record.sh`, and the job fails if the recorder did not PASS.
- `outbox/picks/README.md`: the record's shape and how to retrieve it.
- `scripts/render-check.mjs` (scenario R): the three panels carry the ids of the games they name. Broken on purpose (the Scout attribute removed): that check, and only that check, went red (372 of 373); restored, 373 of 373.

## First runs on a runner, and the two defects they found

- **Run 50307841135 (today, default): PASS.** Committed `69b64e7`, `outbox/picks/2026-12-18.json`, build `967a784` as the deployed version: Field's Pick `null` (the page said "Passed on tonight - no game cleared the bar", five games level as the closest), Scout's Pick `NBA_2026-12-18_e401910135` (Knicks @ Wizards), Deep Cuts 4 of 5 windows chose (`Serie A_2026-12-18_e401875016`, `Serie A_2026-12-18_e401874996`, `EFL Championship_2026-12-18_e401880078`, `NBA_2026-12-18_e401910136`), no duplicates.
- **Run 50308008960 (2026-12-12 with the page clock held at that morning): FAIL, and two defects.** (1) My claim, written into the script header and the workflow, that a held clock makes a past day's finished games read as not yet played was WRONG: the page said every Deep Cuts window "has finished" and chose no Scout's Pick, because the page drops a finished game whatever the clock says. The claim was published before it was tested (Rule 100). The `--at` option and the workflow's `at` input are removed, the claims corrected, and the bad record (`outbox/picks/2026-12-12.json`) deleted from the repository. (2) The recorder read a panel the page had collapsed to one line as "not read" (a display: none panel has an empty `innerText`): a collapsed panel with a stated reason is now a read panel, with the reason recorded; the text falls back to `textContent`. Both covered by new self-test cases and mutants.

## Limits, stated

- A past day cannot be recorded after the fact (above). Pre-slate records exist only for days a run was made. A pre-slate reconstruction of a past day would mean blanking the archived scores and reading standings as of that date: a design of its own (the relay CC-CMD's Parts 1 and 2 supply standings as of a date, facts the relay may serve), not built.
- The standings-based gates (B, C, F) read the feeds as they are at capture time.
- Reading a saved past-day pick back into the page is not built.
- `outcome` (picked, passed, unavailable) is not a field: Field's Pick passing is `gameId: null` with its text.

Gate on this commit: 15 of 15 (100%), full mode with Chromium.
