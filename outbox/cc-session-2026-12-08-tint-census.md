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
