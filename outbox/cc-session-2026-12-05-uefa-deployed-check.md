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
