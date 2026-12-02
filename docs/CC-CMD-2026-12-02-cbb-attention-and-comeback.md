# CC-CMD-2026-12-02 — College basketball in the live-attention and comeback words (field-tonight)

**Status:** READY TO BUILD, NOT BUILT. Filed 2026-12-02 as the second CC-CMD for what the CBB build deferred (Rule 87.4); the first is `CC-CMD-2026-12-02-cbb-team-colours.md`.
**Target:** `jeffunglesbee-create/field-tonight` only (`src/Attention.fs`, `src/Stats.fs`, `src/Suite.fs`, `scripts/mutations.mjs`, `scripts/render-check.mjs`).
**Governance:** field-tonight CLAUDE.md; BUILD-ON-A (the owner's 2026-12-02 CBB plan is cards, ESPN poll rank, conference and net rating, credit line; picks, odds, debriefs and logos are deferred by the owner, and this is none of those).

## 1. What is true now (measured 2026-12-02 at HEAD, by reading the two functions the CBB build did not touch)

| Claim | Evidence |
|---|---|
| A live CBB game is never offered as a close game. | `Attention.fs` (the close-live-game rule, the `match sport with` after the soccer branch): `Sport.NBA \| Sport.WNBA` read `Q4` or overtime within five points, `Sport.NFL \| Sport.CFB \| ...` read `Q4` within eight, and `\| _ -> false`. A CBB game, whose live label is `H2`, `OT`, `OT2` (field-relay-nba `adaptESPNBasketball`, asserted on real events), falls to `_`. |
| A CBB game's margin reads "Margin of N". | `Stats.comebackTextFor`: NBA and WNBA have basketball wording ("Within 5 pts — 1-2 possessions"), the rest fall to `\| _ -> sprintf "Margin of %d" d`. True, plain, and not wrong; only less specific than the NBA's. |

Neither is a defect that shows a false value: both are a game the page says less about than it could. They were left alone because the owner's 2026-12-02 plan names neither, and Rule 69 forbids the "while I'm here" change.

## 2. Tasks (each its own artifact; Rules 87 and 89)

0. **Probe block, first.** At HEAD: `grep -n "Sport.NBA | Sport.WNBA" src/Attention.fs src/Stats.fs` and read both matches. Write what differs from section 1 back into this document.
1. **Decide with evidence, not by analogy.** The thresholds are a CHOICE: five points and a fourth quarter for the NBA is a statement about a 48-minute game. A college game is two 20-minute halves, so "the last few minutes of the second half, or overtime" is the analogue, and the margin is not measured here. Before writing a number, read the margins of the CBB finals the archive holds by then (`/context/date/<day>` rows labelled `CBB` with both scores, at least a week of them) and state the distribution. If fewer than 30 finals exist, say so and use the NBA's five points as a labelled choice, not a finding.
2. **Build.** `Attention.fs`: a `Sport.CBB` branch (`H2` or overtime, within the chosen margin). `Stats.fs`: a `Sport.CBB` branch using basketball wording. Suite rows each with a counterexample; mutation entries each caught; a render-check check that a live CBB card inside the margin appears in the attention strip and one outside it does not.
3. **Outbox manifest last:** commits, the suite and mutation counts, the render-check output, the margin distribution of task 1.

## 3. Done condition (an artifact)

`node scripts/render-check.mjs` passes its new CBB attention check; `node build/VerifyMain.js` holds with the new rows; `outbox/mutation-latest.json` records the new entries CAUGHT from a sharded run; and `outbox/` holds the margin distribution that the chosen number rests on.
