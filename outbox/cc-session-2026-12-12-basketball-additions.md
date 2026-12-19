# Session 2026-12-12: Additive Basketball Features (No Diagnostics / No Chrome)

## What changed

1. **NBA Matchup Splits & Season Leaders in Lens 3 Stats ([`StatsView.fs`](../src/StatsView.fs), [`Program.fs`](../src/Program.fs)):**
   - Added `TeamStats: Clash.Feed` and `NbaLeaders: Milestones.SeasonFeed` to `StatsView.Matchup` (defaulting to `Clash.NotRead` / `Milestones.SeasonNotRead` in `noMatchup`).
   - Added `StatsView.nbaMatchup` and wired it into `StatsView.reportWith`, so NBA cards on Lens 3 Stats render `Record`, `Last 10`, `PPG`, `PPG allowed`, `Point diff` (ESPN) and `Scoring leader`, `Rebounding leader`, `Assists leader` (NBA.com) — zero new network calls.
   - Wired `onStatsSync` to refresh Stats when `clashFeed` or `nbaSeasonFeed` lands.

2. **NBA & WNBA in ESPN Match Summary ([`EspnSummary.fs`](../src/EspnSummary.fs)):**
   - Added `Sport.NBA -> Some "basketball/nba"` and `Sport.WNBA -> Some "basketball/wnba"` to `EspnSummary.leagueOf`, enabling Last 5 Games and Head-to-Head in the Dossier for NBA and WNBA.

3. **Period Linescores, Box Score Leaders & Officials in Dossier ([`EspnSummary.fs`](../src/EspnSummary.fs), [`DossierView.fs`](../src/DossierView.fs)):**
   - Decoded optional `Linescores` (`header.competitions[0].competitors[].linescores`), `Leaders` (`boxscore.players` top 4 per side sorted by `PTS`, excluding `didNotPlay`), and `Officials` (`gameInfo.officials`) on the existing single `/espn-summary` pull.
   - Rendered `Scoring by period` (`Q1..Q4/OT` or `1H/2H/OT`), `Box score leaders`, and `Officials` inside the Dossier Overview and Lineups & Venue tabs without adding new chrome or diagnostics.

4. **NBA Season Leaders from Existing `leagueLeaders` Fetch ([`Milestones.fs`](../src/Milestones.fs), [`Splits.fs`](../src/Splits.fs), [`DossierView.fs`](../src/DossierView.fs)):**
   - Added `Milestones.seasonPlayersOf` and `Milestones.teamLeader` (using the `GP`, `PTS`, `REB`, `AST` columns already present in the season `leagueLeaders` response) and `Splits.nbaLeadersFor` with `"NBA.com"` attribution (ADR-003).

5. **Suite coverage ([`Suite.fs`](../src/Suite.fs)):**
   - Added 5 `Verify.check` rows (each with counterexamples) covering `EspnSummary.leagueOf` (NBA/WNBA), `EspnSummary.ofBody` (linescores, boxscore leaders, officials), `StatsView.nbaMatchup`, and `Splits.nbaLeadersFor` against real `Fixtures.nbaLeadersSeason ()` and `Fixtures.standingsNba ()`.

## Verification

- `npm run check`: `1338/1338 checks held` (`VerifyMain.js`), `check-scaffold` passed, `proof-fs0025` passed.
- `confidence.mjs`: all 14 non-browser rows passed (`tree-not-mutated`, `no-session-overlap`, `build`, `no-warnings`, `scaffold`, `poll-governance`, `forecast-pull-only`, `suite`, `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors` 1201/1201, `mutation-record`, `outbox-pairing`).
- `PW_CHROMIUM_EXECUTABLE=/opt/ms-playwright/chromium-1255/chrome-linux64/chrome node scripts/render-check.mjs`: `371/371 checks passed` in Chromium across 4 viewports (1000, 390, 360, 320 px).
- Not verified live against a deployed Worker in this sandbox.
