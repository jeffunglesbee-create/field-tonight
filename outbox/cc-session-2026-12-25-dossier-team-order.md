# 2026-12-25: Dossier tables list the away team first for every sport but soccer

Owner ruling, 2026-12-25: "Every sport but soccer", answering whether the Dossier tables should list the away team first.

## What changed

- `src/Dossier.fs`: `listed sport home away` returns `(home, away)` for soccer and `(away, home)` otherwise. It reads `sportMeta sport`'s `IsSoccer`,
  not the title's home/away convention: an AFL title reads "home v away", and AFL is not soccer. No AFL game draws a Dossier table today (read from
  source: no AFL standings table, no ESPN summary league, no `/v2/gio` key, and the other blocks are NBA, NHL, NFL, college or soccer).
- `src/DossierView.fs`: the splits, ratings, team-figure, advanced-figure, period-score and box-leader blocks take their order from it.
- `src/Suite.fs`: three rows (NBA/EPL, EPL/NFL, AFL).
- `scripts/mutations.mjs`: `dossier-tables-home-first-everywhere`, `dossier-tables-away-first-everywhere`.
- `scripts/render-check.mjs`: the browser expectations in the new order, and two new "Scoring by period" checks.

## Verified

- Browser check: 437 of 437 (Chromium, relay answered from captured bodies).
- Mutations: all 19 on `src/Dossier.fs` and `src/DossierView.fs` CAUGHT and restored clean, the 2 new ones included. `outbox/mutation-latest.json` is the
  previous record (1307) with the other 17 rerun records replaced and the 2 new ones added: 1309 of 1309 CAUGHT, `mutation-record-check` 0 problems.
  The other 1290 entries were not rerun; `src/Suite.fs` only gained rows.
- The confidence gate's result is in the commit message.

## Not verified

- The deployed page. Nothing is pushed.
