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
