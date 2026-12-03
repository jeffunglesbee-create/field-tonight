# Session 2026-12-03: the section-1 consumers, from the dossier prototype

Owner, 2026-12-03: "build the consumers in field-tonight from the dossier prototype". The spec is section 1 of the owner's Cross-Sport Stats & Dossier Plan (NFL, EPL, other soccer, CBB, CFB: season matchup, recent form and availability, recent head-to-head, and the surfaces Gate C, Gate F, Dossier, Stats tab, Standings, Cards). The guide is `docs/prototypes/field_tonight_desk_prototype.html` (the Standings table's `L5` form column, the Stats tab's per-game matchup rows, the Dossier's "Unavailable / Injury Watch" block) and `outbox/cc-session-2026-12-01-phase-d-dossier.md` (hide empty sub-blocks; a status per row).

## Premises, each with the one command that tried to refute it

| premise | command | result |
|---|---|---|
| the plan's section 1 ("Wired in `field-tonight` (Ready & Verified)") is on `main` | `ls src` and `grep -il 'nflverse\|fpl\|espn-summary' src/*.fs` | REFUTED for the consumers. No `Nfl`, `Fpl` or `EspnSummary` module exists; the only hits are comments in `Standings.fs` and `Forecast.fs` and the EPL forecast's FPL fixture read. It is a target, and the owner confirmed it ("build the consumers"). |
| CBB net rating and AP rank are already on the page | read `src/Cbb.fs` head | CONFIRMED: `Cbb.Overlay` carries conference, net rating, net rank and poll rank (CC-CMD-2026-12-02-cbb-client-step-2). The CBB slice adds only what is missing: offensive and defensive rating, PPG, vs Top 25, streak, seasonseries. |
| a game carries the id `/espn-summary` takes | `grep -n EspnEventId src/Desk.fs` | CONFIRMED: `Game.EspnEventId`, wire name `espn_event_id` (`Desk.fs:834`, `:1226`). A Dossier can pull its own game's summary. |
| the relay serves the routes the plan names | `espnSummaryAllowed` / `espnStandingsAllowed` / the `/nflverse/` handler in relay `src/index.js` | CONFIRMED by source: `/espn-summary/sports/<sport>/<league>/summary`, `/espn-standings/<sport>/<league>/standings`, `/nflverse/<file>` R2-first. The SHAPES are not yet probed; slice 0 does that. |

## Order of work

0. `scripts/capture-feeds.mjs` + `capture-feeds.yml` (dispatch only): every feed the consumers read, verbatim, with a shape manifest, on a runner (the sandbox cannot reach `*.workers.dev`). The decoders are written against these.
1. NFL: strict decoders for `team_epa.json`, `team_epa_recent.json`, `ngs-*.json`, `nfl-injuries.json`; Gate C EPA clash; Stats and Dossier rows.
2. ESPN summary on Dossier open: last 5, head-to-head, `seasonseries`; the Standings `L5` column.
3. FPL: squad xG, top threat and creator, availability; the other leagues' goals per game.
4. CBB and CFB.

Each slice is its own governed commit: decoder, view, suite rows, mutations, render-check, gate at 14 of 14.

## Slice 0: what was built and what it does not prove

Built: the capture script and its workflow. NOT verified: any response shape (the run has not happened). Rule 91 coverage is printed by the script itself in its manifest (`requested N routes`, the days scanned, the sports with no summary).
