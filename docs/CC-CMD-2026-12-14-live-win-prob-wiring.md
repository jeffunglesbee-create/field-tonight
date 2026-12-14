# CC-CMD: Live Win Probability Wiring from `/v2/games`

- **Date:** 2026-12-14
- **Repo:** `field-tonight`
- **Commit:** `b5f281f`
- **Status:** Implemented & Verified (`VerifyMain.js` 1327/1327, `render-check.mjs` 371/371, 0 F# warnings)

## Objective
Surface live-updating win probability (`winProb`) from the existing 60-second `/v2/games` poll on scoreboard cards and in the Dossier (`probBar`) with zero additional network requests.

## Changes
1. **`src/LiveFeed.fs`** — Added `LiveWinProb`, `decodeWinProbs` (safely ignoring games without `winProb`), and `winProbFor` (joining by `espnEventId` first, then `sameTeam` when `espnEventId` is absent).
2. **`src/Desk.fs`** — Added `formatLiveWinProb` respecting `presentByMatchup` ordering (`Contest` vs `Event`) and two-way / three-way formatting.
3. **`src/Scoreboard.fs`** — Added `SetWinProb` and `LiveWinProb` to `CardHandle` and converted `desk-card__winprob` to a reactive `stateNode` reading `liveWp` (falling back to pre-game `winProbabilityText` when `None`).
4. **`src/DossierView.fs`** — Added `LiveWinProbOf` to `Context` / `emptyContext` and updated `probBar` to render live `winProb` segments and text when present.
5. **`src/Program.fs`** — Decoded `LiveFeed.decodeWinProbs` inside `startLivePoll` on each `/v2/games` response, updated `h.SetWinProb`, called `DossierView.refresh ()` when any WP updated, and wired `LiveWinProbOf` into `DossierView.setContext`.
6. **`src/Suite.fs`** — Added `Verify.check` row with counterexample for `LiveFeed.decodeWinProbs`, `LiveFeed.winProbFor`, and `Desk.formatLiveWinProb`.
