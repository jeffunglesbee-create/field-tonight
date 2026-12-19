# 2026-12-18 — NHL team summary query, CBB standings isolation, ESPN absence notes, and BSD shotmap green

## Changes
- `src/Program.fs`: updated `/nhl-stats/team/summary` query to the canonical NHL Stats API parameters (`isAggregate=false&isGame=false&sort=...&start=0&limit=50&cayenneExp=gameTypeId=2 and seasonId<=... and seasonId>=...`).
- `src/Standings.fs` & `src/Suite.fs`: updated `collegeCrossChecks` to accept CBB averages agreeing on a common integer game count `n >= wins + losses` (matching ESPN's LSU feed), and updated `collegeRowsDecoder` to isolate per-entry decode failures so one bad entry does not discard sibling teams.
- `src/DossierView.fs`: rendered expected ESPN summary omissions (`lastFiveGames` once play begins, `seasonseries` when no prior meetings exist) as calm `dossier__line` notes, and styled the BSD shotmap SVG pitch natural grass green (`#3a7635` / `#3f7f3a` stripes) with crisp white markings and goal-dot outlines.

## Verified
- `npm run check`: 1422/1422 checks held (`check-scaffold`, `build`, `VerifyMain.js`, `proof-fs0025`).
- Live CBB standings probe against `build/Standings.js` (`cbbFromString`): decoded 365/365 teams (`LSU: 11-0`, `Charlotte: 11-2`, `UIC: 9-4`).
- Live `/nhl-stats/team/summary` probe through `field-relay-nba` with the canonical query: HTTP 200, 32 teams.
