# Promotion — Candidate U (`uefa-table-v1`) on UEFA league-phase cards

- **Promoted from `field-laboratory` commit `ef59fee`:**
  - `src/Forecast.fs`: added `KnockoutTie` and `FewerThanMinMatches of minRequired: int` to `NoForecastReason`, frozen constants (`UEFA_METHOD_TAG = "uefa-table-v1"`, `home +1.34`, `scale 1.97`, `draw 0.18`, `K = 3`), `uefaForecastFor`, and `uefaModelOf`.
  - `src/CardForecast.fs`: added `KnockoutTie` and `TooFewLeaguePhaseMatches of string list` refusals, `uefaLeaguePhaseMatches` (`8` for UCL/UEL, `6` for UECL, qualifying rounds excluded), `isUefaLeaguePhaseSport`, `isModelledSport`, knockout note/match-count guards, and per-competition method tag formatting.
- **Per-competition standings in `field-tonight` (`src/Scoreboard.fs`, `src/Program.fs`):**
  - Updated `Scoreboard.render` to gate `forecastNode` on `CardForecast.isModelledSport` and `Scoreboard.renderSlate` to accept `tableFor: Sport -> CardForecast.TableState`.
  - Added `standingsUrlFor` in `src/Program.fs` for EPL, UEFA Champions League, UEFA Europa League, and UEFA Europa Conference League, backed by a single `Map<Sport, CardForecast.TableState>` SolidJS signal defaulting to `CardForecast.Pending` and fetched once per modelled competition through `Epoch.fetchText` / `Epoch.commit`. Preserved all `field-tonight`-specific features (`Epoch`, `Broadcast.Service` / `userServices`, `PickemView`, `StatsView`, `FieldDay`).
- **Verification & governance (`src/Suite.fs`, `scripts/check-forecast-pull-only.mjs`, `scripts/mutations.mjs`):**
  - Added 10 counterexample-backed UEFA checks to `src/Suite.fs` (5 in `forecast ()`, 5 in `cardForecast ()`); `node build/VerifyMain.js` holds 492/492.
  - Updated `scripts/check-forecast-pull-only.mjs` to enforce the `CardForecast.isModelledSport` + `Map<Sport, CardForecast.TableState>` pull-only gate and updated affected `CardForecast.fs` anchors in `scripts/mutations.mjs` (219/219 exact-once).
  - Local `verify.yml` checks passed: `npm run build`, `dotnet build src/Tonight.fsproj --no-restore` (0 warnings), `check-scaffold`, `check-live-score-poll`, `check-forecast-pull-only`, `VerifyMain.js` (492/492), `proof-fs0025`, `mutation-check`/`mutation-merge`/`--anchors` (219/219), `staged-outbox-check --self-test`, `subset-fixture --self-test`, and `render-check` (38/38 in Chromium).
