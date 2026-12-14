# CC-CMD: ESPN-Free Additive Soccer Analytics & League Intelligence

- **Date:** 2026-12-14
- **Repo:** `field-tonight`
- **Status:** Implemented & Verified (`VerifyMain.js` 1326/1326, `render-check.mjs` 371/371, 0 F# warnings)

## Objective
Add 100% ESPN-free, pull-only, zero-chrome, zero-diagnostic soccer analytics and league intelligence to `field-tonight` without touching any existing ESPN operations.

## Modules & Changes
1. **`src/SoccerMatch.fs`** — Per-match BSD shotmap & incident analytics:
   - Decoders for `/bsd/events/{id}/shotmap` (`decodeBsdShotmap`) and `/bsd/events/{id}/incidents` (`decodeBsdIncidents`).
   - Pure analytics (`computeTeamAnalytics`, `flowRunsSummary`) deriving Shots vs. SoT, Chance Quality (`xG/shot`, `xGOT/SoT`, `Big chances`), Starting XI vs. Substitutes (`SoT`, `Goals`, `xG`, `% of team xG`, sub names/minutes), Shooters by Position Unit (`FWD/MID/DEF`), Top Shooters, Defending/Keeper/Box Control (`clearances`, `interceptions`, `recoveries`, `errors_lead_to_a_goal`, `goals_prevented`, `touches_in_penalty_area`, `final_third_entries`), Outcome Conversion breakdown, Situation breakdown (`Open-play pass`, `Corner`, `Fast break`, `Unassisted / rebound`, `Throw-in`), and Unopposed 3+ shot Flow runs.
2. **`src/SoccerIntel.fs`** — League & squad intelligence:
   - MLS Attack Profile (`/mls/stats/team-metrics` -> `mlsProfileFor`).
   - EPL Set-Piece Takers (`/fpl/set-piece-notes` -> `setPiecesFor`) & EPL Creation by Position Unit (`eplUnitCreationFor` from `Fpl.Bootstrap`).
   - Reusable Tournament Group & FIFA Ranking context (`/wc/standings` + `/fifa-rankings/{team}` -> `tournamentContextFor`).
   - Official Bundesliga BAPI broadcast decoders (`/bundesliga-bapi/*`).
3. **`src/DossierView.fs` & `site/index.html`** — Zero-chrome Dossier rendering:
   - `renderSoccerMatchBlock` (per-team analytics, Starting XI vs. Subs, outcome bar, situations, compact inline SVG pitch shot map) + `SoccerIntel` `splitsBlock` calls inside `overviewTab`.
4. **`src/StatsView.fs` & `src/Program.fs`** — Pull-only wiring:
   - `StatsView.soccerMatchup` includes `SoccerIntel.eplUnitCreationFor` and `SoccerIntel.mlsProfileFor`.
   - `Program.fs` pulls `/mls/stats/team-metrics`, `/fpl/set-piece-notes`, and `/wc/standings` once per slate when relevant sports are present, and `/bsd/events/{id}/shotmap`, `/bsd/events/{id}/incidents`, and `/fifa-rankings/{team}` once per game on Dossier open (`wantSummary`).
5. **`test/fixtures/` & `src/Fixtures.fs` & `src/Suite.fs`** — Verification:
   - Added real BSD 41-shot FC Augsburg 2-2 Bayern Munich fixtures (`bsd-flow-finished-stats.json`, `bsd-flow-finished-incidents.json`) and 6 `Verify.check` rows with counterexamples.
