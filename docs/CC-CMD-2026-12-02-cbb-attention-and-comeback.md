# CC-CMD-2026-12-02 — College basketball in the live-attention and comeback words (field-tonight)

**Status:** BUILT in e86abb6, with its Rule 90 coverage added 2026-12-06 (see "Status addendum 2026-12-06" at the end; the sharded-run record is the one open item). Filed 2026-12-02 as the second CC-CMD for what the CBB build deferred (Rule 87.4); the first is `CC-CMD-2026-12-02-cbb-team-colours.md`.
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

## Status addendum 2026-12-06 (BUILD-ON-A: added here, not filed again)

| Task | State | Evidence |
|---|---|---|
| 0 probe | Done: the CBB branch sits in `Attention.fs` (`isCloseLate`) and `Stats.fs` (`comebackTextFor`) since e86abb6. | the two files |
| 1 margin distribution from the archive, at least a week | DONE 2026-12-06: the relay's archive table `cbb_games` (D1 `field-archive`, read through the Cloudflare tool, read-only, no ESPN call) holds 324 finals dated 2026-12-01 to 2026-12-07 with both scores. Margin of the final: within 5 points 76 (23.5%), within 8 points 120 (37.0%), median 11. That is the FINAL margin, not the margin at the H2 or overtime moment the rule reads, so it says how often a game ends close, not how often one is close late. The five-point margin and "H2 or overtime" stay the labelled choice the CC-CMD allows; the distribution shows five is a margin a fifth of CBB games end inside, which is the NBA's order of size. | `outbox/cc-session-2026-12-06-cbb-rule90-and-card-checks.md` has the full histogram |
| 2 build: Suite rows with counterexamples | DONE 2026-12-06: e86abb6's one row held two claims with a weak counterexample; it is now two enumerated-case rows (six clock and margin cases; four thresholds). | `src/Suite.fs` |
| 2 build: mutations, each caught | DONE 2026-12-06: `tonight-attention-cbb-branch-dropped`, `-margin-widened`, `-overtime-dropped`, `-first-half`, `tonight-stats-cbb-falls-to-the-default`, each CAUGHT on the named row in a local run of the 14 new ids. | |
| 2 build: render-check, a live CBB card inside the margin appears in the attention strip and one outside does not | DONE 2026-12-06: two checks in section AH (inside five in H2: FIRE, "Close late", Duke named; twelve apart in H2 and five apart in H1: not). Each broken on purpose (branch dropped, first half counted, margin fifteen). | |
| Done condition: `outbox/mutation-latest.json` records the new ids CAUGHT from a sharded run | OPEN until the covering `mutation-run.yml` run lands its record (named in the outbox entry). | |

