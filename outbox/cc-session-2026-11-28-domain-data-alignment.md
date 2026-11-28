# Session 2026-11-28: domain and data alignment (5 fixes, 1 refuted premise)

## What changed

1. **Matchup-ordered moneylines, spread pricing, and win probabilities (`src/Scoreboard.fs`, `src/Desk.fs`):**
   - `Scoreboard.priceText`, two-sided pairs in `Scoreboard.linesText` (`Unbalanced`, `BothPriced`), and `Desk.winProbabilityText` (`TwoWayWP`, `ThreeWayWP`) now order their two sides through `Desk.presentByMatchup` (and return `"no moneyline"` / `""` on `Event _`).
   - Previously `teamsNode` and `scoreText` rendered `Away @ Home` and `Away–Home` on North American sports while `priceText` printed `(h)(a)` (`Home / Away`) and `winProbabilityText` printed `Home · Away` (observed live on `2026-11-28`: `Notre Dame @ Syracuse`, `52–17`, `draftkings ML +1300 / -2800`, `win prob — Syracuse 7% · Notre Dame 93%`). Balanced spreads keep their explicit `H` prefix (`· H -10.5`).

2. **Date-gated live Open-Meteo weather + in-session `Weather.Cache` (`src/Weather.fs`, `src/WeatherView.fs`, `src/Program.fs`):**
   - Added `Weather.SlateEligibility` (`CurrentApplies | NotTodaysSlate`), `Weather.eligibilityFor`, and `Weather.collapseReasonFor`. `Program.start` now fetches Open-Meteo's `current=` endpoint only when `payload.Date` equals today's FIELD day (`Desk.fieldDayIso (Desk.fieldToday ())`); past and future slates call `WeatherView.renderNotToday` and set `data-collapse="live conditions apply to today (<today>), not <slate>"` rather than stamping tonight's live temperatures onto another day's cards.
   - Wired `Weather.Cache` (`CACHE_TTL_MS = 7,200,000` ms) into `WeatherView.fetchSlate` via pure `WeatherView.partitionCached` and `Weather.storeReadings`, keyed by `Weather.coordKey` so venue aliases (`Minute Maid Park` / `Daikin Park`) share cached readings and failures remain unrepresentable in the cache.

3. **`DeepCuts.NotPlacedReason`: `UnmodelledSport` separated from `NotAContestHere` (`src/DeepCuts.fs`):**
   - `placeable` previously folded `not meta.Modelled` into `NotAContestHere` (`"not a two-sided contest"`), causing the `2026-11-28` slate to print `33 not a two-sided contest` for 33 two-sided EFL Championship / League One / League Two club fixtures. `not meta.Modelled` now yields `UnmodelledSport` (`"unmodelled sport"`), while `NotAContestHere` is reserved for modelled non-contests (`Matchup = NotAContest _`, e.g. golf).

4. **BSD soccer `"notstarted"` status word (`src/LiveSources.fs`, `outbox/soccer-words-latest.json`):**
   - Probed `/bsd/events/live` via `node scripts/soccer-words-probe.mjs` on `2026-11-28T21:26:14Z`: 2 of 18 rows carried `status: "notstarted"` (`MLS: Philadelphia Union v New England Revolution, minute null`), which the live page rendered as `1 with a status word not seen before (notstarted)`.
   - Added `Liveness.NotStarted`, decoded `"notstarted" -> NotStarted` in `soccerDecoder`, excluded it from unknown-word branches in `drawLiveness`, and formatted `", %d not started"` in `feedText`.

5. **Broadcast outlet `"MNMT2"` (`src/Scout.fs`):**
   - Probed `/context/date/2026-11-28` across all 132 games (53 distinct stream tokens): `"MNMT2"` (Monumental Sports Network 2, Wizards/Capitals overflow RSN, served beside `"MNMT"` on `Capitals @ Blues` and solo on `Magic @ Wizards`) was the sole unrecognised outlet. Added `"MNMT2"` to `localOutlets`.

## Premise refuted (not changed)

- **Stopping `startLivePoll` via `LiveScore.liveWorkAheadAt` and adding a `visibilitychange` listener:** refuted by reading `src/Program.fs:259-266`. The owner's `2026-11-26` amendment (`"we should always know when anything is live"`, `docs/CC-CMD-2026-11-26-single-page-composition.md`, Task 6b) deliberately keeps the 60 s poll running on unpinned pages so `bsdFeeds` report global tennis and soccer liveness even when no card has a live window, and explicitly states `"no socket, no event source, no visibility listener: a tab that becomes visible waits for the next tick"`. Left untouched.

## Verified (commands run)

- `node scripts/soccer-words-probe.mjs` -> recorded `outbox/soccer-words-latest.json` (`18` rows, `2` `"notstarted / (no period)"`).
- `npm run build` and `dotnet build src/Tonight.fsproj --no-restore` -> `0 Warning(s), 0 Error(s)`.
- `node scripts/proof-fs0025.mjs --self-test && node scripts/proof-fs0025.mjs` -> `REFUSED` (`error FS0025` on unhandled `Liveness` case).
- `node build/VerifyMain.js` -> `438/438 checks held` (+9 new rows in `Live sources` and `Domain alignment`, each with a counterexample).
- `node scripts/mutation-check.mjs --anchors` -> `213 of 213 anchors: 0 not exactly once`.
- `node scripts/mutation-check.mjs --ids ...` across all 8 new `field-tonight` mutations -> **8/8 `CAUGHT`** on their exact `caughtBy` rows, all `restoredClean: true`; merged via `node scripts/mutation-merge.mjs` into `outbox/mutation-latest.json` (`213 of 213 CAUGHT`, `mutation-record-check.mjs` 0 problems).
- `node scripts/render-check.mjs --self-test && node scripts/render-check.mjs` -> **`20/20 checks passed`**. Rule 90 deliberate breaks on `public/build/Program.js`:
  1. Forcing `CurrentApplies` on all dates -> exit `1` (`19/20`, `FAIL a historical date (2026-10-10) does not ask Open-Meteo for right-now weather and names why`).
  2. Forcing `NotTodaysSlate` on all dates -> exit `1` (`19/20`, `FAIL today's slate asks Open-Meteo and names an unmocked failure instead of collapsing`).
  3. Restored -> exit `0` (`20/20`).
- `node scripts/confidence.mjs --record` -> `100% (11 of 11 rows) — PASS` (full mode, browser included).

## Not verified / limits

- The 205 pre-existing mutation entries in `outbox/mutation-latest.json` were merged from run `46082982975` rather than re-executed locally (~25 min sharded on `mutation-run.yml`); all 205 anchors were verified unique against the updated sources and the 8 new entries were executed end-to-end.
- `render-check.mjs` aborts Open-Meteo requests on purpose, so browser-level `200` weather chip population on today's date is covered in `Suite.fs` (`decodeReading`, `cardChip`, `partitionCached`, `storeReadings`) rather than mocked over HTTP.
- Post-deploy live Worker check (`verify.yml` -> `deploy.yml` -> `tonight-deployed-probe.mjs`) runs after push to `main`.
