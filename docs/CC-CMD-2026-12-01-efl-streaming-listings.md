# CC-CMD-2026-12-01 — EFL US Streaming Listings Overlay (`field-tonight`)

**Status:** PARTS 1-4 BUILT (their session docs in `outbox/`); section 3's Golazo gate CLOSED for what the relay's slate reaches, see "Status addendum 2026-12-07" at the end. Section 5 (sport-aware `Scout.broadcastOf`) BUILT 2026-12-07, after the commit history showed it governs (addendum, item 4).
**Target repo:** `jeffunglesbee-create/field-tonight`
**Upstream data repo:** `jeffunglesbee-create/field-laboratory` (capture live as of `a7be1b1` / `3eb210f`)
**Governance:** Direct commits to `main` (no PRs), paired `outbox/` session doc, `node scripts/confidence.mjs` ≥ 95 (conjunction), Rule 90 mutation rows, Rule 50 exact-match registries (no substring heuristics).

---

## 1. Verified Premises (probed 2026-12-01)

| Premise | Probe | Result |
|---|---|---|
| Live capture is running and committed | `gh run watch 46696907309` (`field-laboratory`) | Passed in 22s; committed `3eb210f` (`data/efl-listings/latest.json`, 41 KB; all 5 sources `ok`: `paramount`, `wst`, `cbs`, `roku`, `pluto`). `guards` and `verify` green on `a7be1b1`. |
| Browser-reachable URL for `latest.json` | `curl -sI -H "Origin: https://field-tonight.jeffunglesbee.workers.dev" https://raw.githubusercontent.com/jeffunglesbee-create/field-laboratory/main/data/efl-listings/latest.json` | `HTTP/2 200`, `access-control-allow-origin: *`, `cache-control: max-age=300`. **Do NOT use `field-laboratory.jeffunglesbee.workers.dev/data/efl-listings/latest.json`** — daily capture commits carry the CI-skip token so the Worker does not redeploy on capture runs (verified `HTTP 404` on Worker). |
| Schedule covers midweek & weekend mornings | `.github/workflows/capture-efl-listings.yml` | `0 9 * * *` (4:00 AM EST / 5:00 AM EDT daily) + `30 10 * * 4,6` (5:30 AM EST / 6:30 AM EDT Thu & Sat), well before ~7:00 AM ET weekend kickoffs. |
| EFL league `Sport` cases | `field-laboratory` `16df12a` vs `field-tonight/src/Desk.fs` | Modelled in `field-laboratory` (`EFLChampionship`, `EFLLeagueOne`, `EFLLeagueTwo`, keys `eflchamp`/`eflone`/`efltwo`), **not yet ported to `field-tonight`** (which only has `EFLCup` and `EFLTrophy`). |
| Existing `Broadcast.fs` & `Scout.fs` coverage | `src/Broadcast.fs:35–167`, `src/Scout.fs:117` | `ParamountPlus` and `CBSSN` **already exist** in `Broadcast.fs` (with `YouTubeTV`/`HuluLive`/`Fubo` covering `CBSSN`), and `"CBSSN"` is already in `Scout.fs` national TV disqualifiers. **`Golazo` does not exist yet.** |
| Unlisted match = not streamed by CBS | Dec 5 comparison (`paramount` + `wst` vs `cbs`) | Watford v Millwall, Cardiff v Lincoln, Portsmouth v West Brom have `tv: null` on CBS and are absent from Paramount+ and WST. Absence is a real signal; never default EFL matches to `Paramount+`. |

---

## 2. Scope & Implementation Plan

### Part 1 — Port the three EFL `Sport` cases from `field-laboratory` (`16df12a`)
1. `src/Desk.fs`: add `EFLChampionship`, `EFLLeagueOne`, `EFLLeagueTwo` to `Sport`, `allSports`, `sportMeta` (`HomeVersusAway`, `IsSoccer = true`, `Modelled = true`), and `sportOfString` (`"EFL Championship"`, `"EFL League One"`, `"EFL League Two"`).
2. `src/LiveScore.fs`: add `eflchamp`, `eflone`, `efltwo` to `liveSportKey`.
3. `src/Scout.fs` & `src/DeepCuts.fs`: include the three cases in the soccer/league branches alongside `EFLCup` / `EFLTrophy` where appropriate (verify with `rg "EFLCup"` across `src/`), and update `DeepCuts.fs:29` comment to remove EFL Championship/League One/League Two from the unmodelled list. (Fixes the live symptom observed 2026-12-01: `EFL LEAGUE ONE · 12 · UNMODELLED SPORT`, `EFL LEAGUE TWO · 11 · UNMODELLED SPORT`, `vs` instead of `v`, and Deep Cuts `Not placed in a window: 23 unmodelled sport` leaving `2pm · 0 games`.)
4. `src/TeamColours.fs`: add `"EFL Championship"`, `"EFL League One"`, and `"EFL League Two"` entries (today `tryColours` matches exact league string and returns `[]` for all three, leaving EFL league cards untinted even though all 72 clubs already exist under `"EFL Cup"`).
5. `src/Suite.fs` + `scripts/mutations.mjs`: port the three sport-label / `v`-separator / feed-key rows.

### Part 2 — Add `Golazo` to `src/Broadcast.fs`
1. Add `| Golazo` to `Broadcast.Service` (in the free-to-watch tier alongside `Tubi` and `Fandango`):
   - `Key = "golazo"`
   - `Label = "CBS Sports Golazo"`
   - `WatchUrl = "https://www.cbs.com/live-tv/stream/golazo/"`
   - `IsFreeOTA = true` (matches `Tubi` / `Fandango` convention so it surfaces in Lens 4 `Watch Free & TV` and gets the free badge in `EditionView` and `PickView`)
   - `MonthlyUsd = None`
   - `Selectable = false`
2. Add exact-match entries to `exactServiceOutlets`:
   - `"CBS Sports Golazo", Golazo`
   - `"Golazo", Golazo`
   - `"CBS Sports Network", CBSSN` (in addition to existing `"CBSSN", CBSSN`)
3. Confirm `Scout.fs`: `"CBSSN"` remains a national-TV disqualifier; `"Paramount+"` and `"Golazo"` do **not** disqualify a game from Scout's Pick / Deep Cuts.

### Part 3 — Pure Decoder & Overlay (`src/EflListings.fs`)
Add a pure F# module (before `Program.fs` in `Tonight.fsproj`) with zero DOM access:

1. **Input:** JSON string from `https://raw.githubusercontent.com/jeffunglesbee-create/field-laboratory/main/data/efl-listings/latest.json`.
2. **Freshness / validity gate:**
   - Parse `capturedAt` (ISO-8601) and `sources.{paramount, wst, wst_l1, wst_l2, cbs, roku, pluto}`.
   - Reject snapshot (return `Error` / empty overlay) if malformed or older than 48 hours relative to `now`.
   - Tolerate individual sources having `ok: false` by reading whichever sources succeeded.
3. **Exact club-name normalisation (Rule 50 — explicit map, no substring matching):**
   - Normalise observed variants across Paramount+, WST (Championship/L1/L2), CBS Sports, Roku, Pluto, and the relay feed (e.g. `"Wolves"` / `"Wolverhampton"` → `"Wolverhampton Wanderers"`, `"Queens Park"` → `"Queens Park Rangers"`, `"Wrexham"` → `"Wrexham AFC"`, `"Sheffield Wed"` → `"Sheffield Wednesday"`, `"West Brom"` → `"West Bromwich Albion"`, `"Barnet F.C."` → `"Barnet"`, etc.).
   - Keep the alias table in one place and test every observed mismatch from the real snapshot.
4. **Fixture matching & channel resolution:**
   - Apply only to `EFLChampionship | EFLLeagueOne | EFLLeagueTwo | EFLCup | EFLTrophy`.
   - Match by `(canonicalHome, canonicalAway)` and date within ±1 calendar day of `Game.StartTime`.
   - **Timestamp rule:** `paramount.events[].streamStart` is ~40 minutes before kickoff (measured: 14:20 ET for a 15:00 ET kickoff). Use it only for date proximity; **never** overwrite `Game.StartTime`.
   - **Channel union (never default to Paramount+):**
     - `wst`, `wst_l1`, `wst_l2`: map `"CBS Sports Network"` → `"CBSSN"`, `"Paramount+"` → `"Paramount+"` (ignore vMVPD rows like Fubo/Hulu/DirecTV Stream because `Broadcast.bundleCovers` already derives vMVPD carriage from `CBSSN`).
     - `paramount`: if matched → add `"Paramount+"`.
     - `cbs`: if matched **and** `tv` is non-null/non-empty → add `"Paramount+"`. (`tv: null` adds nothing.)
     - `roku` / `pluto`: if matched (`home` & `away` non-null and match the fixture) → add `"Golazo"`.
     - If no source matched → return `Game.Streams` unchanged.
   - Deduplicate and append to `Game.Streams` without dropping any existing relay outlets.

### Part 4 — Wiring in `src/Program.fs`
1. Fetch `https://raw.githubusercontent.com/jeffunglesbee-create/field-laboratory/main/data/efl-listings/latest.json` via `Epoch.fetchText` (non-blocking, with the existing `FETCH_TIMEOUT_MS`; failure is silent and leaves `Game.Streams` untouched).
2. Store the decoded overlay in a signal (same pattern as standings/stats arrival in `0358cec`) so when it arrives, `Scoreboard`, `BroadcastView` (Watch Free), `PickView` (Scout's Pick & Deep Cuts), `EditionView`, and `DossierView` see the overlaid `Streams`.
3. **Why this fills weekday-afternoon and weekend-morning picks:** `Scout.fs` holds games whose broadcast is unknown (`AllHeldOnBroadcast`). Giving Paramount+-only and Golazo EFL matches verified `Streams` unblocks them for the Saturday 7:30/10:00 AM ET and midweek 2:45/3:00 PM ET windows in Deep Cuts and Scout's Pick, while CBSSN matches remain properly disqualified as national TV.

---

## 3. Thursday / Saturday Golazo Verification Gate (Deferred Check)

Today's Tuesday snapshot (`2026-12-01-1655Z.json`) had 0 EFL matches on Golazo (only Coppa Italia, Concacaf W, and Central American Cup).
- After the **Thursday 2026-12-03** (`10:30 UTC`) and **Saturday 2026-12-05** (`09:00 UTC` & `10:30 UTC`) runs in `field-laboratory`:
  1. Inspect `data/efl-listings/2026-12-03-*.json` and `2026-12-05-*.json` for any EFL entries in `sources.roku.programmes` and `sources.pluto.programmes`.
  2. Verify whether Roku/Pluto title them `"EFL Championship: Home vs Away"` or another format; adjust `decodeRoku` / `decodePluto` if needed.
  3. Copy one real snapshot containing EFL entries into `field-tonight/test/fixtures/` for permanent regression tests.

---

## 4. Verification & Acceptance Criteria

- [ ] `Suite.fs` rows + `scripts/mutations.mjs` anchors for:
  - Unlisted EFL match gets **no** added streams (never defaults to `Paramount+`).
  - CBSSN + Paramount+ match (e.g. Bristol City v Swansea City from Dec 5) overlays both `"CBSSN"` and `"Paramount+"` and is disqualified by Scout's Pick as national TV.
  - Paramount+-only match (e.g. Middlesbrough v Derby County) overlays `"Paramount+"` only and is eligible for Scout's Pick / Deep Cuts.
  - Golazo match overlays `"Golazo"`, resolves as `IsFreeOTA = true` in `Broadcast.resolveGame`, and appears in Watch Free.
  - `paramount.streamStart` never overwrites `Game.StartTime`.
  - Club-name aliases (`Wolves` / `Wolverhampton` / `Wolverhampton Wanderers`, `Queens Park` / `Queens Park Rangers`, `Wrexham` / `Wrexham AFC`) join cleanly.
  - Snapshot > 48h old or malformed JSON produces an empty overlay without throwing.
- [ ] `scripts/render-check.mjs`: verify an EFL fixture renders with `v` separator, Watch/Free badge, and populates a morning/afternoon Deep Cuts window.
- [ ] `node scripts/confidence.mjs` passes (≥ 95 conjunction); full mutation run recorded in `outbox/`.

---

## 5. Owner Ruling (2026-12-01) — Sport-Aware Streaming vs. National Classification

Settles the open conflict flagged in `src/Scout.fs:121–127` and `outbox/cc-session-2026-12-01-efl-part2-golazo.md`.

`Scout.broadcastOf` must classify **`(sport: Sport, streams: string)`** (explicit Rule 50 tables, no substring heuristics) instead of a flat outlet-only string list:

1. **Always National / Marquee (any sport):** Linear national broadcast & cable networks (`ABC`, `CBS`, `NBC`, `FOX`/`Fox`, `CW`, `ESPN`, `ESPN2`, `ESPNU`, `TNT`, `TBS`, `truTV`, `FS1`, `USA Net`, `NBCSN`, `CBSSN`, `NFL Net`, `NBA TV`, `NHL Net`, `MLB Network`, `ESPN Deportes`, `FOX Deportes`, `Universo`, `Tele`, `CNBC`, `E!`, `SYFY`).
2. **National / Marquee Streaming (US major pro leagues only — `NFL`, `NBA`, `WNBA`, `MLB`, `NHL`):** Exclusive streaming packages (`Prime Video`, `Netflix`, `Peacock`, `Paramount+`, `Apple TV+` / `Apple TV`, `Max`, and the `ESPN+` + `Disney+` + `Hulu` trio).
3. **Discoverable / Scout-Eligible Streaming (all soccer — including `EPL`, `UEFA` competitions, `EFL Championship` / `League One` / `League Two` / `EFL Cup` / `EFL Trophy`, `Serie A`, `Bundesliga`, `La Liga`, `Ligue 1`, `FA Cup`, `MLS`):**
   - Streaming-only soccer outlets (`Paramount+`, `Peacock`, `Golazo` / `CBS Sports Golazo`, `ESPN+`, `Fandango`, `Apple TV` / `Apple TV+`, `beIn Sports`) are **Discoverable** (non-marquee, eligible for Scout's Pick & Deep Cuts).
   - **Linear simulcast still wins:** if a soccer match is also on a linear national network (e.g. `"CBS, Paramount+"`, `"NBC, Peacock"`, `"USA Net, Peacock"`, `"CBSSN, Paramount+"`, `"FOX, Apple TV"`), the linear network classifies it as **National / Marquee**.
4. **`Broadcast.fs` unchanged in meaning:** `My TV` and `Watch Free` stay strictly about **viewer access** (so `Golazo` remains `IsFreeOTA = true` in Watch Free regardless of Scout's discoverability bucket).
5. **`Scoreboard.isNationalTv` and `Edition.chooseLead`:** pass `g.Sport` into the sport-aware predicate so NFL on Prime Video/Netflix still counts as national TV, while streaming-only EFL/EPL/UCL does not falsely outrank a linear national broadcast.

---

## Status addendum 2026-12-07 (BUILD-ON-A: added here, not filed again)

Read from the repo and the runs named, 2026-12-07.

1. **Parts 1-4 are built**: `outbox/cc-session-2026-12-01-efl-part1-leagues.md`, `-part2-golazo.md`, `-part3-listings.md`, `-part4-wiring.md`; `src/EflListings.fs` and the overlay in `src/Program.fs` exist. The "READY TO BUILD" status above was stale.
2. **Section 3 (the Golazo gate): done for the captures.** The real capture of 2026-12-05 17:34Z is pinned (`test/fixtures/efl-listings-2026-12-05-1734Z.json`, commit `b458d4b`, 5 suite rows). Roku titles the matches `Sky Bet Championship: Home vs Away`, not `EFL ...`; `decodeRoku` needs no change (3 distinct fixtures across the captures of 12-03 to 12-06, all with `home` and `away`). Session doc: `outbox/cc-session-2026-12-07-efl-golazo-real-capture.md`.
3. **The join census ran** (`.github/workflows/efl-listings-join-census.yml`, run 47785765388 on `a08708c`: success; record `outbox/efl-join-census-latest.json`). COVERAGE: 8 captures, 763 listings, 89 distinct; the relay's slate fetched for 28 days (2026-11-30 to 2026-12-27, every one HTTP 200), 290 games, 38 EFL, and those on four days only (12-01: 23, 12-04: 1, 12-05: 13, 12-06: 1; none on 12-02, 12-03 or from 12-07 on). Result: CBSSN joined 2 of 2; Golazo 3 of 31 (all 3 real Roku EFL fixtures; the other 28 are not EFL fixtures: Serie A, UEFA, Concacaf, NWSL and national-team programmes, read row by row); Paramount+ 10 of 56 (46 are on days the slate does not reach). **0 listings need action: no alias is missing for any fixture the relay's slate reaches.** What that does not say: the 46 Paramount+ listings on 12-08 to 12-29 are UNJUDGED by the join, not clean (the relay seeds EFL games only a few days ahead; a later census run is the next check of the dates). Their NAMES are judged apart from the days: the relay's 72 club spellings map to 72 canonical names, and the 40 clubs Paramount+ and CBSSN listings name are all clubs the relay has (`NotOnRelay` empty). 32 clubs are never named by a listing in these captures, so the alias table is measured for 40 of 72 clubs and not for the other 32. Session docs: `outbox/cc-session-2026-12-07-efl-join-census.md` (the build) and `-run.md` (the run).
4. **Section 5 (the owner ruling of 2026-12-01) is BUILT, and it governs.** Two same-day rulings: `2af52b9` (19:51Z, Claude: `StreamingOnly` for Paramount+ and Golazo in every sport, from the owner's quoted sentences) and `fa740b1` (23:19Z, the owner's own commit: section 5, which says it "settles the open conflict flagged in `src/Scout.fs:121-127`", lines that in the file before `2af52b9` are the comment "that conflict is the owner's to settle"). The later, explicit, owner-authored one extends the earlier and does not contradict it; it governs. `Scout.broadcastOf` and `gateBroadcast` now take the sport: in the NFL, NBA, WNBA, MLB and NHL Paramount+ and Max are national; in soccer Peacock, Apple TV, Fandango, beIn Sports and ESPN+ join Paramount+ and Golazo as streaming-only, and a linear network beside one still wins; any other sport is unchanged. Session doc: `outbox/cc-session-2026-12-07-sport-aware-broadcast.md` (the commit evidence, what changed per outlet, 8 rows, 8 staged mutants). Not measured: how many real cards change class (no committed slate holds an affected game).
5. **Findings carried, none built:** World Soccer Talk names `CBS Sports Golazo Network` for the Dec 5 Championship fixtures and the decoder does not read it (and it is not a complete second source: Burnley v Preston is on Roku's Golazo guide and WST names only `Paramount+`); Pluto's team names carry the show prefix on 4 of its 5 teamed rows (harmless: they cannot equal a club). Both are in the first session doc.
6. **Added 2026-12-13 (pointer, not a new ruling):** the decoder reads highlight shows on Golazo's Roku and Pluto guides as match airings (14 of 62 distinct teamed rows in 16 captures; none yet names an EFL club). Filed as `docs/CC-CMD-2026-12-13-efl-listings-highlight-show-filter.md` (OPEN, held on the owner's D1 and D2). Nothing in this file's rulings changes.
7. **Added 2026-12-17 (owner rulings, from census run 50161050974):** Walsall v Crawley Town was played 2026-12-05 only, so its 2026-12-15 Paramount+ listing is a repeat airing (verdict `RepeatAiring`, not for action); a Roku or Pluto listing the guide gives a non-EFL competition (Everton v Arsenal, "Barclays WSL") is labelled `OtherCompetition`, not skipped. Built the same day; `Listing` gained `Competition`. Details and the stated limit: `outbox/cc-session-2026-12-17-efl-highlight-filter.md`. Nothing in this file's rulings changes.
