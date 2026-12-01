# Claude Code Handoff — EFL US Streaming Listings Integration (`2026-12-01`)

**Governing spec:** [docs/CC-CMD-2026-12-01-efl-streaming-listings.md](../docs/CC-CMD-2026-12-01-efl-streaming-listings.md)
**Upstream capture repo:** `jeffunglesbee-create/field-laboratory` (landed in `a7be1b1`, first live snapshot `3eb210f`)

## 1. What is already built and verified live

1. **Scheduled capture in `field-laboratory`:**
   - Script: `field-laboratory/scripts/capture-efl-listings.mjs`
   - Workflow: `field-laboratory/.github/workflows/capture-efl-listings.yml`
   - Schedule: daily at `09:00 UTC` (4:00 AM EST / 5:00 AM EDT) for midweek & weekend matches, plus `10:30 UTC` on Thursday and Saturday (5:30 AM EST / 6:30 AM EDT) before ~7:00 AM ET weekend kickoffs.
   - Verified live on Actions run `46696907309` (22s, all 5 sources `ok`); `guards` (`46696907727`) and `verify` (`46696907615`) green on `a7be1b1`.
2. **Live JSON endpoint to consume:**
   - URL: `https://raw.githubusercontent.com/jeffunglesbee-create/field-laboratory/main/data/efl-listings/latest.json`
   - Verified `HTTP/2 200`, `access-control-allow-origin: *`, `cache-control: max-age=300`, 41 KB.
   - **Gotcha:** Do **not** fetch from `field-laboratory.jeffunglesbee.workers.dev/data/efl-listings/latest.json` — daily capture commits do not redeploy the Worker (verified `HTTP 404` on Worker).
3. **Snapshot JSON shape (`2026-12-01-1655Z.json`):**
   ```json
   {
     "capturedAt": "2026-12-01T16:55:...",
     "sources": {
       "paramount": { "ok": true, "declaredTotal": 56, "events": [{ "title": "...", "home": "Sheffield United", "away": "West Ham United", "streamStart": "2026-12-04T19:20:00.000Z", "upcoming": true }] },
       "wst":       { "ok": true, "events": [{ "month": "December", "day": 5, "year": 2026, "timeEt": "07:30 AM", "home": "Bristol City", "away": "Swansea City", "services": ["CBS Sports Network", "Paramount+", "Fubo", "DirecTV Stream", "Hulu + Live TV"] }] },
       "wst_l1":    { "ok": true, "events": [{ "month": "December", "day": 10, "year": 2026, "timeEt": "03:00 PM", "home": "Leicester City", "away": "Sheffield Wednesday", "services": ["Paramount+"] }] },
       "wst_l2":    { "ok": true, "events": [{ "month": "December", "day": 5, "year": 2026, "timeEt": "10:00 AM", "home": "Walsall", "away": "Crawley Town", "services": ["Paramount+"] }] },
       "cbs":       { "ok": true, "days": 8, "events": [{ "date": "Saturday, December 5, 2026", "home": "Watford", "away": "Millwall", "time": null, "tv": null }] },
       "roku":      { "ok": true, "programmes": [{ "start": "2026-12-01T20:00:00Z", "stop": "...", "title": "Coppa Italia Frecciarossa: Internazionale vs Genoa", "desc": "Round of 16.", "competition": "...", "home": "Internazionale", "away": "Genoa" }] },
       "pluto":     { "ok": true, "programmes": [{ "start": "2026-12-01T20:00:00.000Z", "stop": "...", "title": "Coppa Italia", "episode": "Internazionale vs. Genoa", "desc": "Round of 16.", "competition": "Coppa Italia", "home": "Internazionale", "away": "Genoa" }] }
     }
   }
   ```

## 2. Exact starting state in `field-tonight` (probed at `a4ccf5c`)

- **`src/Desk.fs`:** Has `EFLCup` and `EFLTrophy` only. Does **not** yet have `EFLChampionship`, `EFLLeagueOne`, `EFLLeagueTwo` (those landed in `field-laboratory` `16df12a` with relay keys `eflchamp`, `eflone`, `efltwo`). Live on 2026-12-01 this caused `EFL LEAGUE ONE · 12 · UNMODELLED SPORT`, `EFL LEAGUE TWO · 11 · UNMODELLED SPORT`, `vs` separators, and Deep Cuts `Not placed in a window: 23 unmodelled sport` leaving `2pm · 0 games`.
- **`src/TeamColours.fs`:** Has `0` rows for `"EFL Championship"`, `"EFL League One"`, `"EFL League Two"` (exact-league match; all 72 clubs are currently under `"EFL Cup"` only), so EFL league cards render without club colour bars.
- **`src/Broadcast.fs`:**
  - `ParamountPlus` and `CBSSN` **already exist** (`Key = "paramount"` and `"cbssn"`), and `YouTubeTV` / `HuluLive` / `Fubo` already cover `CBSSN`.
  - **`Golazo` does not exist yet.** Model it in the free tier alongside `Tubi` / `Fandango` (`IsFreeOTA = true`, `MonthlyUsd = None`, `Selectable = false`, `WatchUrl = "https://www.cbs.com/live-tv/stream/golazo/"`).
  - Add `"CBS Sports Network", CBSSN`, `"CBS Sports Golazo", Golazo`, and `"Golazo", Golazo` to `exactServiceOutlets`.
- **`src/Scout.fs` & `src/DeepCuts.fs`:** `"CBSSN"` is already in the national-TV disqualifier list (`src/Scout.fs:117`). `"Paramount+"` and `"Golazo"` are **not** national TV, so overlaying them onto EFL matches unblocks those matches from `AllHeldOnBroadcast` in Scout's Pick and Deep Cuts. Weekend `7:30am` / `10am` and weekday `2pm` windows already exist in `DeepCuts.fs`. Note: to be *picked* (not just placed in a window), a match still needs a qualifying Scout gate (e.g. tight odds — today's 23 L1/L2 games showed `no odds`).

## 3. Non-negotiable rules for the build

1. **Never default an unlisted EFL match to `Paramount+`.** Watford v Millwall, Cardiff v Lincoln, and Portsmouth v West Brom on Dec 5 have `tv: null` on CBS and are absent from Paramount+ and WST — absence means CBS is not streaming them.
2. **Never overwrite `Game.StartTime` with `paramount.streamStart`.** Paramount+'s timestamp is ~40 minutes before kickoff (pre-match stream open). Use it only for ±1-day date matching.
3. **Rule 50 (no substring heuristics):** Club-name reconciliation (`Wolves` / `Wolverhampton` / `Wolverhampton Wanderers`, `Queens Park` / `Queens Park Rangers`, `Wrexham` / `Wrexham AFC`, `Barnet F.C.` / `Barnet`, etc.) must be an explicit map.
4. **Ignore vMVPD strings from `wst`/`wst_l1`/`wst_l2` services** (`Fubo`, `DirecTV Stream`, `Hulu + Live TV`): emit `"CBSSN"` and `"Paramount+"` only, and let `Broadcast.bundleCovers` derive vMVPD coverage consistently with every other sport.
5. **Freshness & failure handling:** If `latest.json` fails to fetch, times out, fails to parse, or has `capturedAt` > 48h old, return an empty overlay silently (no error banner, no placeholder text).

## 4. Suggested commit sequence

1. **Commit 1:** Port `EFLChampionship`, `EFLLeagueOne`, `EFLLeagueTwo` from `field-laboratory` `16df12a` (`Desk.fs`, `LiveScore.fs`, `Scout.fs`, `DeepCuts.fs` comment, `TeamColours.fs` for the 3 EFL leagues, `Suite.fs`, `mutations.mjs`).
2. **Commit 2:** Add `Golazo` + `"CBS Sports Network"` alias to `Broadcast.fs`, add pure `src/EflListings.fs` decoder/overlay, wire non-blocking fetch + signal redraw in `Program.fs`, add `Suite.fs` + `mutations.mjs` + `render-check.mjs` coverage.
3. **Follow-up (after Thu 2026-12-03 / Sat 2026-12-05 captures):** Check `field-laboratory/data/efl-listings/2026-12-03-*.json` and `2026-12-05-*.json` for real EFL entries on Roku/Pluto Golazo, confirm title parsing, and pin a real snapshot in `test/fixtures/`.
