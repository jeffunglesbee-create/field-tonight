# 2026-12-08: team colours "as much as possible" — the census instrument

**Owner:** "We want teams colors (colours) to be displayed as much as possible." Recorded as the answer to the open decision in `docs/CC-CMD-2026-12-02-cbb-team-colours.md` (addendum 2026-12-08, with the recommendations adopted).

## What was built

`scripts/tint-census.mjs`: reads every `.desk-card` under `section[data-sport]` on the deployed page in a real browser and writes `outbox/tint-census-latest.json`: per sport, how many cards, how many are two-sided, how many TINTED, PLAIN, LONE-TINT, and every plain card by name. Workflow `.github/workflows/tint-census.yml` (trigger `outbox/.trigger-tint-census` or workflow_dispatch). A MEASUREMENT: no verdict about the page; red only when it read no card (`NO-CARDS`). The coverage (cards, sport sections, the slate date the page states, the two-sided denominator) is printed with the result.

## Verified (Rule 90)

- `node scripts/tint-census.mjs --self-test`: ok (27 cases, the padding of the printed line pinned as a literal after the first run caught my own miscount).
- `node scripts/mutate-tint-census.mjs`: **24 mutations, 24 caught, 0 not applied** (every anchor asserted unique and applied before the self-test is run on the copy).
- `node scripts/confidence.mjs --self-test` and `node scripts/check-scaffold.mjs`: ok after the census self-test was added to the gate's `harness-self-tests` row.

## Not verified

- The browser half (`main`): it needs the deployed page, which the authoring sandbox cannot reach. The first runner run is its proof; its record is appended below when it lands.
- The cause of any plain card: not in the DOM, so not read here.

## Later 2026-12-08: the census read, every plain card explained, two spelling aliases built

- Census run 48081691867 (deployed page, slate 2026-12-08): 75 cards, 63 TINTED (84.0%), 12 PLAIN, 0 LONE-TINT; `outbox/tint-census-latest.json`. `tonight-deployed-probe` run 48081975904 (same slate) gave the relay's colours behind the 5 plain CBB cards. Cause of each of the 12, and the archive spelling census (658 pairs, 4 gaps in leagues with rows), are in `docs/CC-CMD-2026-12-02-cbb-team-colours.md` "Results 2026-12-08".
- Built: `TeamColours.spellingAliases` (3 rows: "Man Utd" in EPL and Champions League, "Montréal Canadiens" in NHL), `heldAs`, `aliases`. Suite group "Team colour spelling aliases" (7 rows, each with a counterexample). Mutations: 8 entries `tonight-alias-*`, **8 of 8 CAUGHT** (`node scripts/mutation-check.mjs --ids ...`, 7 min 55 s, tree restored after). Anchors: `checked 1147 of 1147 anchors: 0 not exactly once`.
- A mutation that would have been silently missed: the first draft of the cross-league row used NBA, where the table has no Man United either, so dropping the league condition left it green. Found by reading the row against its own mutation before running the engine; now uses "Premier League".
- NOT built, with the reason: FA Cup through the EFL registry by name. The archive's team ids show "Plymouth" is two clubs in the FA Cup.
- Not verified here: the effect on the deployed page. After the deploy, `tint-census` should show the 2026-12-08 Man Utd card TINTED if Man Utd v RB Leipzig is still on the slate, otherwise the next slate with Man Utd; it is a verification that waits on a fixture.
- Record: `outbox/mutation-latest.json` was merged INCREMENTALLY (the recipe of `cc-session-2026-11-28-domain-data-alignment.md`): the 1139 committed records plus the 8 `tonight-alias-*` records from the local run, `node scripts/mutation-merge.mjs` (`1147 of 1147 CAUGHT`), `mutation-record-check.mjs` 0 problems. The 1139 older records were not re-run against this tree; a full `mutation-run.yml` would, at about 700 runner-minutes, and was not run.

## Verified live after the deploy (2026-12-08, 15:41Z)

`tint-census` run 48096491658 on the deployed page (deploy of `7682937` succeeded, run 48093877433), slate 2026-12-08, 75 cards: **64 TINTED (85.3%), 11 PLAIN**, up from 63 and 12 before the aliases. Champions League 8 of 9 (was 7 of 9): Man Utd v RB Leipzig is no longer plain. The other 11 plain cards are the same ones as before (5 CBB, Bradford v Nottm Forest U21, Kraken @ Sharks, Napoli v Club Brugge, Swansea v Bolton, Wrexham v Charlton, Spurs @ Grizzlies). The EPL and NHL aliases were not exercised on the live page (no Man Utd EPL fixture and no Canadiens fixture on that slate); they are verified on the compiled palette only (all 9 Man Utd cards and both Canadiens fixtures of the archive tint).

## Mutation record (open)

`mutation-run` 48083665837 (another session's, on `7a5d389`, 1159 ids) had, at 15:58Z, 4 shards in progress and **shard 12/22 failed with one CRASHED entry (`fieldday-ofiso-day-is-two-digits`, `{"CAUGHT":52,"CRASHED":1}`)**: the merge job refuses a run that is not all CAUGHT, so that run will not land its record as it stands. It is not this session's run and was not re-run here. The committed `outbox/mutation-latest.json` still holds 1147 ids, including this session's 8 `tonight-alias-*`; the table at `main` has 1167 (the other session's 20 are not in it), so `mutation-record` is red on `main` for those 20, not for these 8.
