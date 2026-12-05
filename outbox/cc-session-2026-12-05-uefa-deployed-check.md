# Session 2026-12-05: the deployed page's UEFA projection is read by the deployed probe

Spec: plan item 7 of the 2026-12-05 relay plan; the STAGED unblock in field-relay-nba `outbox/cc-session-2026-12-05-uefa-schedule-provenance-fix.md`. BUILD-ON-A: the existing deployed-page probe (`scripts/tonight-deployed-probe.mjs`, `tonight-deployed-probe.yml`) is extended; no second probe is filed. The render check already asserts the same three tabs against a MOCKED relay (`scripts/render-check.mjs`, check "UEL and UECL tabs each render 36 clubs ..."); what nothing read was the DEPLOYED page, whose `/uefa/schedule/{slug}` answers came from R2 and went live on 2026-12-05.

## Premise refuted before building (Rule 100)

The staged unblock command named `?lens=3` and `data-method="scoreline-poisson-v1"`. `src/Lens.fs` `key` returns `board`, `edition`, `pickem`, `watch`, and `ofQuery` sends "anything else (absent, empty, a typo)" to the board. So `?lens=3` would have opened the board, where `#panel-tables` is absent, and the check would have reported no note, not a refusal. The probe uses `?lens=pickem`. (`3` is the keyboard shortcut, not the query value.) The provenance doc is corrected in the relay.

## What changed (`scripts/tonight-deployed-probe.mjs` only)

- `uefaProjectionVerdictOf({rows, note})`: `AGREE` only for 36 clubs and a note whose `data-method` is `scoreline-poisson-v1`; otherwise `TAB-NOT-READ`, `ROWS-<n>`, `NO-NOTE`, `PROJECTION-REFUSED` (the note exists and says `data-proj-refused`) or `METHOD-<tag>`. `uefaVerdictOf` requires `ucl`, `uel` and `uecl` each `AGREE`.
- `readUefaTabs()` in `main()`: a real page load of `?lens=pickem`, each of the three tabs clicked, rows counted, the note read. Nothing is mocked. A thrown tab read becomes `TAB-NOT-READ`, never `AGREE`.
- `finalVerdictOf(verdict0, {...})`: the line that held a `PASS` to `NOT-PASS` unless the slate, brief coverage and headers agreed was inline in `main()` and no self-test reached it. It is now a pure function covering those three and the UEFA tables, with five self-test rows. (This moves existing logic; it adds the UEFA term and does not change the other three.)
- The manifest carries `uefaProjection` (per tab: `rows`, `note.method`, `note.refused`, the verdict) and the coverage string says "3 of 3 tabs".

Not changed: the workflow, the page, the render check, the relay.

## Rule 90: the self-test failed on purpose

Ten mutants of the new functions, applied one at a time with a unique anchor asserted and the original restored after each (`caught 10 of 10; file restored: true`):

| mutant | self-test |
|---|---|
| rows 36 -> 35 | caught |
| null-rows guard removed | caught |
| no-note guard removed | caught |
| refused guard removed | caught |
| method tag changed to `-v2` | caught |
| method comparison inverted | caught |
| `every` -> `some` across the three tabs | caught |
| one tab dropped from the three | caught |
| final verdict ignores the UEFA tables | caught |
| final verdict ignores the headers | caught |

These mutate the verdict functions. They do not reach `readUefaTabs` (the browser read): a wrong selector there yields `TAB-NOT-READ` or `NO-NOTE`, a named NOT-PASS, and cannot yield `AGREE` without 36 real rows and a real tagged note.

## Done condition (artifact)

A dispatch of `tonight-deployed-probe.yml` on `main` after this commit, whose committed `outbox/tonight-deployed-manifest-latest.json` has `uefaProjection.verdict` equal to `AGREE` with `ucl`, `uel` and `uecl` each `rows` 36 and `note.method` `scoreline-poisson-v1`. If it is not `AGREE`, the verdict names which tab and why; that is the finding. Result below.

## Result, 2026-12-05 (artifact: `outbox/tonight-deployed-manifest-latest.json` committed by run 47554470322)

Run 47554470322 (`tonight-deployed-probe.yml`, dispatched on `main`, head `f7cb3a3`, success; its manifest commit is `24d0ce2`). The page read was `https://field-tonight.jeffunglesbee.workers.dev/?lens=pickem` at 2026-12-05T18:35:28Z; the manifest's overall `verdict` is `PASS`.

| tab | `rows` | `note.method` | `note.refused` | verdict |
|---|---|---|---|---|
| ucl | 36 | `scoreline-poisson-v1` | false | AGREE |
| uel | 36 | `scoreline-poisson-v1` | false | AGREE |
| uecl | 36 | `scoreline-poisson-v1` | false | AGREE |

`uefaProjection.verdict` is `AGREE`; `pageErrors` on that page load is `[]`; `slateVerdict`, `headersVerdict` and `briefCoverageVerdict` are `AGREE` in the same manifest. The done condition holds: the deployed page, reading `/uefa/schedule/{slug}` through the relay, shows the league-phase projection on all three tabs rather than "UEFA schedule unavailable".

## What this does not show

- **It does not count the live fixtures.** The note says `8 matches`, `8 matches`, `6 matches`, but `uefaTotalMatches` in `src/Tables.fs` is a constant per league, so those numbers are not read from the live body. What `AGREE` proves is that the live body parsed through `uefaScheduleFromBody` into a projection, not that it holds 144 / 144 / 108 fixtures. That count stays inferred from equal byte lengths (relay `outbox/cc-session-2026-12-05-uefa-schedule-provenance-fix.md`).
- **One reading.** A single run at 18:35Z, 26 minutes after the schedule files' 06:17Z capture; the daily writer's later runs are not read.
- **The negative path of the browser read** (a refused or absent note on the real page) was not exercised on the live site; the verdict functions that name those states are proved by the 10 mutants above, and `readUefaTabs` is not.
