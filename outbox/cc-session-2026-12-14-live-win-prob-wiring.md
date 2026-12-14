# Session: Live Win Probability Wiring from `/v2/games`

- **Date:** 2026-12-14
- **Command:** `docs/CC-CMD-2026-12-14-live-win-prob-wiring.md`
- **Commit:** `b5f281f`
- **Summary of Changes:**
  - `src/LiveFeed.fs` & `src/Desk.fs`: Added `LiveWinProb`, `decodeWinProbs`, `winProbFor`, and `formatLiveWinProb`.
  - `src/Scoreboard.fs`, `src/DossierView.fs`, `src/Program.fs`: Wired live `winProb` from the existing 60-second `/v2/games` poll into `CardHandle`, reactive `desk-card__winprob`, and `DossierView.probBar` with zero extra network requests.
  - `src/Suite.fs`: Added `Verify.check` row with counterexample covering three-way soccer live WP decoding and formatting.
- **Verification:**
  - `GATE_NO_BROWSER=1 node scripts/confidence.mjs`: 14/14 non-browser rows passed (`VerifyMain.js` 1327/1327, `dotnet build` 0 warnings/0 errors, `no-session-overlap`, `mutation-anchors`, `mutation-record`, `outbox-pairing`).
  - `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs --self-test && PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs`: passed (371/371 checks).
  - **Not verified:** live `/v2/games` poll updates in a real browser session on `field-tonight.jeffunglesbee.workers.dev` (mocked in `render-check.mjs`).
