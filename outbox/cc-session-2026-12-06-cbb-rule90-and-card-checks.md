# Session 2026-12-06 — Rule 90 for e86abb6's CBB colours, attention and card changes

Scope: field-tonight. Another session landed `e86abb6` ("CBB team colors, H2/OT close-game attention & comeback text, card cleanup") from a sandbox that could not run the sharded mutation run or a browser. This session verified it and added the Rule 90 coverage it lacked. Nothing here reads ESPN.

## What e86abb6 is, measured (not read)

| Check | Result | Run |
|---|---|---|
| `verify` on e86abb6 | success | 47699586770 |
| `deploy` on e86abb6 | success | 47700268391 |
| `gate-run` on e86abb6 (`--record`) | success, 14 of 14, record committed as `b2b51a7` (`outbox/confidence-latest.json`, `sha` = e86abb6) | 47701126597 |

The gate's `mutation-record` row passed because it asks that every id in the table is in the record and CAUGHT, and e86abb6 added no ids. That row does not say the new code was defended: nothing in `scripts/mutations.mjs` touched `hexColor6`, `sideColours`, the CBB branch of `Attention.fs`/`Stats.fs`, or the changed `Scoreboard.fs` text. That is the gap this session closes.

## What was added

**Suite (`src/Suite.fs`).** Suite 1270 rows at e86abb6 (derived: 1271 after the replacement below, 1272 after the odds row); now 1272 of 1272 hold.
- e86abb6's two rows had one malformed example each. A single bad example cannot tell a loose hex check from a right one (its wanted value is wrong either way), and the Attention/Stats row asserted two claims at once. I predicted which mutants would survive them; I did NOT run the new mutations against the old rows, so "would have survived" is a prediction, not a measurement.
- Replaced by three rows over enumerated cases, each with a counterexample: the hex decode (8 cases: upper case lower-cased; a leading `#`, eight digits, five digits, a non-hex word, an empty string and a null all dropped; the away side's own colours read), the close-late rule (6 clock and margin cases), `Stats.comebackTextFor` for CBB (5, 6, 12, 13 points).
- New row for `Scoreboard.oddsText` (it had none): the not-a-sequence pair reads as one price with no timestamp and no NOT SEQUENCED words; a lone snapshot states when it was taken; a real sequence at the same price says unmoved. This row pins the single-snapshot text, ISO timestamp included, which the owner's ruling says should go; it changes with that task (see `docs/CC-CMD-2026-12-01-chrome-and-card-cleanup.md`).

**Mutations (`scripts/mutations.mjs`, 1124 to 1139 ids; anchors 1139 of 1139 occur exactly once).** 15 new ids, each with `caughtBy`. A local run of the 14 colour/attention/stats ids (`--ids`, `--out` a scratch file): `{"CAUGHT":14}`, each on its named row (the home/away swap on five rows, no `caughtBy`). The odds id run alone: CAUGHT. One slip, recorded: `mutation-check.mjs --only` writes `outbox/mutation-latest.json` by default and overwrote the committed record with a one-entry file; restored with `git checkout` before anything was staged. Use `--out` with any partial run.

| id | breaks |
|---|---|
| `tonight-cbb-hex-length-loosened` | length 6 to length 6 or more |
| `tonight-cbb-hex-letters-loosened` | `a-f` to `a-z` |
| `tonight-cbb-hex-uppercase-dropped` | `A-F` no longer a hex digit |
| `tonight-cbb-hex-case-kept` | not lower-cased |
| `tonight-cbb-hex-hash-dropped` | no leading `#` |
| `tonight-cbb-colours-order-swapped` | alternate before primary |
| `tonight-cbb-alternate-colour-unread` | `AlternateColor = None` |
| `tonight-cbb-colour-reads-the-alternate-key` | primary read from `alternateColor` |
| `tonight-cbb-decode-swaps-home-and-away` | the two sides read from each other's keys |
| `tonight-attention-cbb-branch-dropped` | no close-late rule for CBB |
| `tonight-attention-cbb-margin-widened` | five to eight points |
| `tonight-attention-cbb-overtime-dropped` | overtime not late |
| `tonight-attention-cbb-first-half` | `H2` to `H1` |
| `tonight-stats-cbb-falls-to-the-default` | CBB back to "Margin of N" |
| `tonight-odds-not-a-sequence-wording-restored` | timestamps and NOT SEQUENCED back on the card |

**Render-check (`scripts/render-check.mjs`, 352 to 357 checks, all pass).** The mutation engine runs only `build/VerifyMain.js`, so the DOM-level changes (`teamsNode`, `lineupAffordance`, the attention strip) cannot be caught by it; render-check is their guard, and each new check was broken on purpose through the real build (`dotnet fable`, `build-site`, `render-check`), then the tree restored and rebuilt green.

| New check (section) | Break | Result |
|---|---|---|
| a CBB card with board colours is tinted: away first and red, home second and blue, both themes (AH) | swap `Cbb.sideColours gv.Away, gv.Home` | that check red, 354 of 355 |
| a CBB card with no colour stays plain (AH) | hard-code `#bf1a2f` and `#00539b` for every CBB card | that check red, 354 of 355 |
| a soccer card the relay did not join has no lineup element and no "No lineup source" line; the joined card keeps its disclosure (AI) | restore the old `NotJoined` element | that check red, 354 of 355 |
| a live CBB game within 5 in H2 is named close late in the strip (AH) | drop the CBB branch | that check red, 356 of 357 |
| a game 12 apart in H2, and one within 5 in H1, are not (AH) | count `H` for `H2`; widen to 15 points | that check red each time, 356 of 357 |

Restored runs: 355 of 355 after the first three, 357 of 357 after the last three. The CBB board body in section AH stays SYNTHETIC (as its header says); the colours in it are Duke's own `00539b` (relay capture of 2026-12-01) and an invented `bf1a2f` for Hartford. The tint check reads hue (red against blue in both themes), not a derived hex, because `Palette` adjusts each colour per theme.

## Evidence for the five-point margin (attention CC-CMD, task 1)

Read-only query of the relay's archive: D1 `field-archive`, table `cbb_games`, rows with `finalized_at` set and both scores, `date` 2026-12-01 to 2026-12-07, through the Cloudflare tool (no ESPN request). **324 finals.**

| margin of the final | games | cumulative | share |
|---|---|---|---|
| 1 | 11 | 11 | 3.4% |
| 2 | 10 | 21 | 6.5% |
| 3 | 17 | 38 | 11.7% |
| 4 | 17 | 55 | 17.0% |
| 5 | 21 | 76 | 23.5% |
| 6 | 13 | 89 | 27.5% |
| 7 | 16 | 105 | 32.4% |
| 8 | 15 | 120 | 37.0% |
| 10 or less | | 151 | 46.6% |
| 15 or less | | 199 | 61.4% |

Median final margin 11; largest 94. This is the margin at the final whistle, not at "H2 or overtime", so it says how often a game ends close, not how often one is close late. The chosen window (H2 or overtime, within five) remains the labelled choice the CC-CMD allows; the data says five is about a fifth of CBB games, which is the NBA's order of size. Denominator: seven days of finals, one early-season week.

## Not done, and why

- **Colours task 0** (95% of competitors carry both hexes, on a day's whole board): reads ESPN, held for the owner's word. The only measurement is the relay's capture of 2026-12-01: 10 of 10 competitors in 5 events carried both. A sample of 10, not the probe.
- **`cbb-live-verify` hex shape**, **`tonight-deployed-probe` / `tonight-slate-probe` CBB tint read** (the CC-CMD's done condition b): read ESPN through the relay, held. They stay open in `docs/CC-CMD-2026-12-02-cbb-team-colours.md`.
- **Card odds** still print the bookmaker prefix, and the single-snapshot line still prints an ISO timestamp; `#live-ticker`, `SOON`, `JUMP TO`, `All sports` and the masthead date are unbuilt. All in `docs/CC-CMD-2026-12-01-chrome-and-card-cleanup.md`, status addended.
- Whether a separate "all tints legible" check enumerates CBB colours: not read.

## Status lines corrected (BUILD-ON-A)

`docs/CC-CMD-2026-12-02-cbb-team-colours.md`, `...-cbb-attention-and-comeback.md` and `docs/CC-CMD-2026-12-01-chrome-and-card-cleanup.md` said "READY TO BUILD" after e86abb6 built part of each; each now carries a status addendum with what exists and what does not.

## Covering run

The 15 new ids were not in `outbox/mutation-latest.json`, so the gate's `mutation-record` row was red on this tree until a sharded run recorded them. The commit went to the session branch first, `mutation-run.yml` was dispatched on that ref, and `main` is updated only after that run and `gate-run` are green. Both are:

- **mutation-run 47711544219** (ref `ccr-7fa7ff1c-jy4p5q`, 21 shards, all `success`, merge `success`; the record commit is `df9dd8d`): `outbox/mutation-latest.json` reads `shards 21, ok true, tally {"CAUGHT":1139}, missing [], unknown [], notGood []`, coverage `checked 1139 of 1139 mutations in the table`. The 15 ids added in `bdd89e1` are each `CAUGHT` with `restoredClean: true` (read by id from the records, 15 of 15; `tonight-cbb-decode-swaps-home-and-away` fails 5 rows, the other fourteen fail 1 row each).
- **gate-run 47720597033** (ref `ccr-7fa7ff1c-jy4p5q`, sha `df9dd8df`, mode `full`, `dirty: false`): `outbox/confidence-latest.json` reads `total 14, passed 14, failed [], notApplicable [], percent 100, pass true`. All 14 rows `pass`, including `mutation-record` and `page-in-a-browser` (280 s). The record commit is `90dbf78`.

Not covered by either run: the page against the LIVE relay. `tonight-deployed-probe` and `tonight-slate-probe` read ESPN-derived feeds and were not dispatched (the owner's hold), so the CBB tint on a deployed card is VERIFIED only against the mocked relay in `render-check` (357 checks).
