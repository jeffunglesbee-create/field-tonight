# Session 2026-11-28: Phase 1 — Navigation, Request Race Guards & Honest Failures

## What changed

1. **Query preservation & exact-key lookup (`src/Desk.fs`, `src/Program.fs`):**
   - Added pure `Desk.queryParamFrom`, `Desk.withQueryParam`, and `Desk.withoutQueryParam` so `queryParam` matches exact parameter keys (rejecting substring collisions like `?update=` for `date`) and `goTo` updates `?date=` without clobbering `?draw=`, `?season=`, or `?simulate=1`.
   - Added `<input id="date-picker" type="date">` inside `<nav class="datenav">` (`site/index.html`) synced with `#viewed-date` and `?date=`, disabled when pinned to `?data=`.

2. **In-place live tennis draws (`site/index.html`, `src/Program.fs`, `src/DrawView.fs`):**
   - Moved `<section id="panel-draw" hidden>` to the top of `<main>` immediately beneath `#live-now-draws` so opening a live draw is immediate instead of 76k px down on mobile.
   - Intercepted `#live-now-draws a` clicks (unmodified clicks) with `pushState` preserving `?date=`, opening `#panel-draw` in place without reloading the slate, and added a `Close draw` button (`DrawView.setOnClose`) that hides `#panel-draw` and strips `?draw=` / `?season=`.
   - Replaced `drawLoaded: bool` with `loadedDrawKey: string option` + `syncDraw ()` so `popstate` (Back/Forward) opens, switches, or hides `#panel-draw` cleanly.

3. **`start()` race guard, timeouts & honest failure clearing (`src/Program.fs`, `src/Schedule.fs`, `src/DrawView.fs`):**
   - Added a `navGen` generation counter + `AbortController` combined with `AbortSignal.timeout(15000)` (`tryFetchTextControlled`) so rapid date clicks abort superseded fetches and late responses cannot overwrite the active slate.
   - Added `clearSlateOnFailure ()` on fetch/decode failures so a failed date navigation stops the live poll and clears previous-day cards instead of leaving them visible under `FETCH FAILED`.
   - Added `15000` ms `AbortSignal.timeout` deadlines to `Schedule.fetchSlate` and `DrawView.fetchText`.

4. **Honest Field's Pick outages & MLB schedule gating (`src/Pick.fs`, `src/PickView.fs`, `src/Desk.fs`, `src/Program.fs`):**
   - Added `Pick.PickUnavailable of why: string` and pure `Pick.resolveFetchOutcome` so Field's Pick network/decode errors render `.pick-error` (`role="status"`) without `data-collapse`, instead of silently collapsing into `NoPickSection`.
   - Added `Desk.hasSport` and gated `Schedule.fetchSlate` on `Desk.hasSport Sport.MLB games`, avoiding off-season `statsapi.mlb.com` requests when a slate has no MLB games.

## Verified (commands run)

- `npm run build` and `dotnet build src/Tonight.fsproj --no-restore` -> `0 Warning(s), 0 Error(s)`.
- `node build/VerifyMain.js` -> `444/444 checks held` (+6 new rows in `Navigation and honest failures`, each with a counterexample).
- `node scripts/mutation-check.mjs --anchors` -> `219 of 219 anchors: 0 not exactly once`.
- `node scripts/mutation-check.mjs --ids ...` across all 6 new Phase 1 mutations -> **6/6 `CAUGHT`** on their exact `caughtBy` rows, all `restoredClean: true`; merged via `node scripts/mutation-merge.mjs` into `outbox/mutation-latest.json` (`219 of 219 CAUGHT`, `mutation-record-check.mjs` 0 problems).
- `node scripts/render-check.mjs --self-test && node scripts/render-check.mjs` -> **`25/25 checks passed`** (+5 new assertions covering MLB schedule gating, in-place live draw open/close, failed date-nav clearing, and `PickUnavailable` rendering).
- `node scripts/confidence.mjs --record` -> `100% (11 of 11 rows) — PASS` (full mode, browser included).

## Not verified / limits

- The 213 pre-existing mutation entries in `outbox/mutation-latest.json` were merged from prior verified runs rather than re-executed locally; all 219 anchors were verified unique against the updated sources and all 6 new Phase 1 entries were executed end-to-end.
- Post-deploy live Worker verification (`verify.yml` -> `deploy.yml` -> `tonight-deployed-probe.mjs`) runs on GitHub Actions after push to `main`.
