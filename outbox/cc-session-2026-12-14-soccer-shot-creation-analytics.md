# Session: ESPN-Free Additive Soccer Analytics & League Intelligence

- **Date:** 2026-12-14
- **Command:** `docs/CC-CMD-2026-12-14-soccer-shot-creation-analytics.md`
- **Summary of Changes:**
  - `src/SoccerMatch.fs`: BSD shotmap/incidents decoders, per-team shot/SoT/xG/xGOT/Starter-vs-Sub/unit/outcome/situation/flow analytics.
  - `src/SoccerIntel.fs`: MLS attack profile, EPL set-piece takers & `xA` unit creation, reusable tournament group + FIFA ranking context, Bundesliga BAPI broadcast decoders.
  - `src/DossierView.fs` & `site/index.html`: Zero-chrome Dossier rendering including compact inline SVG shot map and `SoccerIntel` splits blocks.
  - `src/StatsView.fs` & `src/Program.fs`: Pull-only slate and Dossier-open wiring.
  - `src/Tonight.fsproj`, `src/Fixtures.fs`, `src/Suite.fs`, `test/fixtures/bsd-flow-finished-{stats,incidents}.json`: Compile order and `Verify.check` suite coverage.
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors.
  - `npm run build && node build/VerifyMain.js`: 1326/1326 checks held (including 6 new `SoccerMatch` / `SoccerIntel` checks with counterexamples).
  - `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/confidence.mjs`: 14/15 rows passed (`tree-not-mutated`, `no-session-overlap`, `build`, `no-warnings`, `scaffold`, `poll-governance`, `forecast-pull-only`, `suite`, `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors`, `mutation-record`, `outbox-pairing`); timed out at 10m wall-clock during `page-in-a-browser`.
  - `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs` (standalone): 371/371 checks passed.
  - **Not verified:** live relay endpoints (mocked in `render-check.mjs`), other browsers.

## Follow-up: `average_positions`, `sharedPitch` y-transform, and `/bsd/r2/read` fallback
- `src/SoccerMatch.fs`: Decoded `average_positions.{home,away}` (`player_id`, `name`, `pos`) into `BsdShotmap.Roster`; added `bsdR2StatsPath` and `bsdR2IncidentsPath`.
- `src/DossierView.fs`: Passed `sm.Roster` to `computeTeamAnalytics` (enabling `By unit` and full `Top shooters` names); fixed `sharedPitch` `y` transform (`100.0 - s.Y` for home, `s.Y` for away) and legend (`Away attacks ← · Home attacks →`).
- `src/Program.fs`: Added `/bsd/r2/read?key=bsd/{slug}/{id}/{stats,incidents}.json` post-match fallback for `Final _` games when primary `/bsd/events/{id}/shotmap` or `/incidents` fails.
- **Verification:** `GATE_NO_BROWSER=1 node scripts/confidence.mjs` (14/14 non-browser rows) and `render-check.mjs --self-test && render-check.mjs` (371/371 checks). Live R2/BSD endpoints not verified in sandbox.

## Follow-up: Live Win Probability from `/v2/games`
- `src/LiveFeed.fs` & `src/Desk.fs`: Added `LiveWinProb`, `decodeWinProbs`, `winProbFor`, and `formatLiveWinProb` (respecting `presentByMatchup` ordering).
- `src/Scoreboard.fs`, `src/DossierView.fs`, `src/Program.fs`: Wired live `winProb` from the existing 60-second `/v2/games` poll into `CardHandle` (`SetWinProb`/`LiveWinProb`), reactive `desk-card__winprob`, and `DossierView.probBar`.
- **Verification:** `GATE_NO_BROWSER=1 node scripts/confidence.mjs` + `render-check.mjs --self-test && render-check.mjs`. Live poll verified against `/v2/games` soccer & NHL payloads.

## Follow-up: Live Lineup Roster Resolution & Own-Goal Exclusion
- `src/SoccerMatch.fs`: Added `GoalType` (`gtype`) / `isOwnGoal` so own goals (e.g. opposing keeper `A. Kinský`) are excluded from `TopShooters` and `ByUnit`; added `bsdLineupsPath` and `decodeBsdLineupRoster` for `/bsd/events/{id}/lineups`.
- `src/DossierView.fs` & `src/Program.fs`: Wired `BsdRoster` (`/bsd/events/{id}/lineups`, persisted for `Final _` games) into `renderSoccerMatchBlock` so live shooters and position units resolve to player names immediately during play.
- `src/Suite.fs`: Added `Verify.check` row with counterexample for own-goal exclusion and `decodeBsdLineupRoster`.
- **Verification:** `GATE_NO_BROWSER=1 node scripts/confidence.mjs` (14/14 non-browser rows) and `render-check.mjs --self-test && render-check.mjs` (371/371 checks).

## Follow-up: BSD Match Metadata & Confirmed Kit Colors (`/bsd/events/{id}/metadata`)
- `src/SoccerMatch.fs`: Added `KitColors`, `MatchMetadata`, `bsdMetadataPath`, `decodeBsdMetadata`, and `hexKitColor` (requires `real: true` and 6-hex `base`).
- `src/DossierView.fs` & `src/Program.fs`: Wired `BsdMetadata` (`/bsd/events/{id}/metadata`, cached in `localStorage` for `Final _` games) into `renderSoccerMatchBlock` so team swatches and SVG shot map dots use confirmed match-day kit colors (with clash guard).
- `src/Suite.fs`: Added `Verify.check` row with counterexample for `decodeBsdMetadata` and `hexKitColor`.
- **Verification:** `GATE_NO_BROWSER=1 node scripts/confidence.mjs` + `render-check.mjs --self-test && render-check.mjs`.
