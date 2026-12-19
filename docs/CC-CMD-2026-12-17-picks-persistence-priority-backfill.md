# CC-CMD-2026-12-17 — Picks Priority Exclusion & Persistence Consumer (`field-tonight`)

**Date:** 2026-12-17
**Branch:** `main` — commit directly, no feature branch, no PR
**Target repo:** `jeffunglesbee-create/field-tonight` (consumer; mirror in `field-laboratory` if desired)
**Producer doc:** `field-relay-nba/docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md`
**Status:** PARTS 1 AND 2 BUILT 2026-12-18 (priority exclusion, field > scout > deep; session doc `outbox/cc-session-2026-12-18-picks-order-tonight.md`). PERSISTENCE BUILT 2026-12-18 by a different route than Part 3 below, on the owner's ruling (see "Decision, 2026-12-18"): `scripts/picks-record.mjs` + `.github/workflows/picks-record.yml` save all three picks to `outbox/picks/<day>.json`; session doc `outbox/cc-session-2026-12-18-picks-record.md`. PAST DAYS RECONSTRUCTED 2026-12-18 (`outbox/cc-session-2026-12-18-picks-reconstruct.md`). PART 3's page-side read of a saved past-day pick and SECTION 4's tier chip (cards and Dossier) BUILT 2026-12-18 (`outbox/cc-session-2026-12-18-pick-tier-and-saved-days.md`); the chip is not on the Edition lens or the Briefs yet.
**Origin:** Owner, 2026-12-17: *"Let's make sure all the picks (field picks, scout picks and deep cuts) are being saved. Also the priority level is field, scout, deep, if a game is in a higher level, it can't be in a lower level."*

---

## 1. Current State & Gaps (Verified 2026-12-17)

1. **No client-side priority exclusion (`field` > `scout` > `deep`):**
   - In `src/Program.fs` (`1647–1689`), `panel-scout-pick` and `panel-deep-cuts` render synchronously from `/context/date` before `panel-field-pick` finishes fetching `RELAY_PICK` (`/analytics/newspaper/{date}`).
   - `Scout.chooseScoutAtWith` (`src/Scout.fs:606`) does not exclude the `Field's Pick` game.
   - `DeepCuts.boardAtWith` (`src/DeepCuts.fs:142`) runs `chooseScoutAtWith` on every window without excluding `Field's Pick` or `Scout's Pick`, so `Scout's Pick` is routinely duplicated in its `Deep Cuts` kickoff window.
2. **Persistence:**
   - `PickView.renderScoutPickWith` and `PickView.renderDeepCutsWith` compute picks purely in memory and never read or save persisted `scout_pick` / `deep_cuts` records.

---

## 2. Implementation Plan (`field-tonight`)

### Part 1 — Enforce Priority Exclusion in `Scout.fs` and `DeepCuts.fs`
1. **`src/Scout.fs`:**
   - Add `chooseScoutExcludingAtWith (excludedIds: Set<string>) (feeds: Feeds) (now: DateTimeOffset) (games: Game list) (seriesEntries: int) : ScoutOutcome` (filtering `games` by `not (Set.contains g.Id excludedIds)` before gate evaluation).
   - Keep `chooseScoutAtWith` delegating with `Set.empty` so existing callers/tests remain backwards-compatible.
2. **`src/DeepCuts.fs`:**
   - Add `boardExcludingAtWith (excludedIds: Set<string>) (feeds: Feeds) (now: DateTimeOffset) (slateDate: string) (games: Game list) (seriesEntries: int) : Board` (or filter `gs` per window by `not (Set.contains g.Id excludedIds)` while still counting total placed/not-placed games accurately).
   - Keep `boardAtWith` delegating with `Set.empty`.

### Part 2 — Wire Reactive Exclusion in `src/Program.fs` & `src/PickView.fs`
1. Hold the fetched `Pick.PickOutcome` (from `RELAY_PICK`) in a Solid signal (`fieldPickOutcome`, initialized to `None` / pending or `NoPickSection` until resolved).
2. Extract `fieldPickGameId : string option`:
   - `Some (Picked board) -> Some board.Leader.GameId`
   - `_ -> None`
3. Compute `scoutExcludedIds = fieldPickGameId |> Option.toList |> Set.ofList`.
   - Pass `scoutExcludedIds` into `PickView.renderScoutPickWith` → `Scout.chooseScoutExcludingAtWith`.
4. Extract `scoutPickGameId : string option` from the resolved `ScoutOutcome` (`Chosen c -> Some c.Choice.Id | _ -> None`).
5. Compute `deepCutsExcludedIds = Set.union scoutExcludedIds (scoutPickGameId |> Option.toList |> Set.ofList)`.
   - Pass `deepCutsExcludedIds` into `PickView.renderDeepCutsWith` → `DeepCuts.boardExcludingAtWith`.
6. **Graceful degradation:** If `RELAY_PICK` fails or returns `PickUnavailable` / `NoPickSection`, `fieldPickGameId` is `None`, so `Scout's Pick` still renders and `Deep Cuts` still excludes `Scout's Pick`.

### Part 3 — Consume Persisted `scout_pick` / `deep_cuts` (When Served by Relay)
1. Update `src/Pick.fs` decoder to optionally read `scout_pick` and `deep_cuts` from `/analytics/newspaper/{date}` once `field-relay-nba` writes them.
2. When viewing a **past date** (where live client-side `chooseScoutAtWith` would drop `Final` games), render the persisted `scout_pick` and `deep_cuts` from the newspaper bundle; for **today's** live slate, continue rolling forward as games finish while honoring `field` > `scout` > `deep` exclusion.

---

## 3. Verification Plan
- Build (`npm run build` / Fable zero-warning gate) and `node scripts/confidence.mjs` ≥ 95.
- Add unit tests in `src/Suite.fs` + mutation rows in `scripts/mutations.mjs`:
  1. When `fieldPickGameId` is in `games` and qualifies for Scout, `chooseScoutExcludingAtWith` skips it and selects the next qualifying game.
  2. When `scoutPickGameId` (or `fieldPickGameId`) falls in a Deep Cuts window, `boardExcludingAtWith` skips it in that window and selects the next qualifying game (or leaves the window empty if none remain).
  3. Rendering `Program.fs` with a mock `RELAY_PICK` matching a Scout-eligible game produces disjoint `Field's Pick`, `Scout's Pick`, and `Deep Cuts` game IDs.

---

## 4. Surfacing Picks in Editorials & Features (`field-tonight`)

1. **Cards, Dossier & Briefs:**
   - Derive a single `PickTier` per game (`FieldPick | ScoutPick | DeepCut of windowLabel`) with strict `field` > `scout` > `deep` priority so no game carries multiple pick labels.
   - Surface the game's `PickTier` as a factual chip/label in `Scoreboard` cards, `DossierView`, and `BriefsView` / `EditionView` alongside existing editorial badges, so FIELD's own picks are visible wherever a game is featured.

---

## Decision, 2026-12-18 (owner: "all three must be saved somewhere for later retrieval, computation should follow Claude's best recommendations")

**Recommendation taken: the page computes, a runner records, git keeps.** Scout's gates and Deep Cuts' windows exist once, in F#, and the page runs them. The deployed page is loaded in Chromium on a runner each morning (10:20 UTC) and the game id each tier named is read from `data-pick-tier` / `data-pick-game-id` and saved with the panel's text to `outbox/picks/<day>.json` (one file per day, an appended `records` array; the pre-slate record is never rewritten). Why not the relay: a JavaScript port of Scout is a second implementation that drifts from the page's, and the relay's Rule 47 forbids it computing a "should I watch this game?" value; the relay is only read, on pull, as before. Why git and not a binding: no write route on any worker to protect, versioned, public, and `outbox/**` commits cost no verify run. Why not store from the page itself: nothing on the page may write anywhere durable without a credential, and the page's computation depends on the viewer's clock and services.

Backfill: a past day CANNOT be recorded this way (the page drops finished games whatever the clock says; tried and measured, run 50308008960, `outbox/cc-session-2026-12-18-picks-record.md`). A pre-slate reconstruction of a past day (scores blanked, standings as of the date) is a separate design, not built.

Consequence for Part 3 (above): "saved" is satisfied for every day a run is made; reading a saved past-day pick back INTO the page is not built (it would mean the page fetching a GitHub raw file, a choice for the owner). The relay's Part 3 (compute and store on the relay) is superseded and not built; see the relay CC-CMD.

---

## Census and what it unblocks, 2026-12-18 (BUILD-ON-A: added here; searched `docs/` for MLB, golf and WNBA CC-CMDs first: none covers pick inputs)

Owner, 2026-12-18: MLB (pulled into the jubilant-bassoon prototype), golf and WNBA "would factor in to picks made 5-1-26 to present". Measured on a runner (`outbox/picks-census-latest.json`, run 50346298905; `outbox/mlb-broadcast-probe-latest.json`, run 50346927422), written up in `outbox/cc-session-2026-12-18-pick-tier-and-saved-days.md`:

1. **MLB is modelled and shown, but feeds no gate.** `Schedule.fs` pulls statsapi's schedule (records, probable pitchers, linescore, officials) for the Stats panel; Scout reads only the relay's `streams`. 159 reconstructed picks were MLB, on 71 days.
2. **The missing MLB broadcast is part of why Scout's Pick was held, not most of it.** Of the 57 held days MLB had held games on 26 and was the only sport on 2; World Cup (26 days), WNBA (19), AFL (17), NBA (15) and NHL (14) were held on as many or more. My earlier "likely" reading was wrong in its weight.
3. **The archive lacks MLB rows**: none before 2026-05-25, 41 of the 150 days to 9-27 have none, and on a sampled day (2026-06-20) statsapi lists 14 games and the archive 7.
4. **statsapi does say what the archive leaves null**, for the sampled past dates: a TV broadcast for 7 of 7 (06-20) and 15 of 15 (07-04) games whose archive `streams` is null, with an `isNational` flag (e.g. "FS1 / FOX ONE", national). Its names are not the relay's (`"NBCSP"` against `"NBC Sports Phil"`, `"Twins.TV Presented by Progressive"` against `"Twins.TV"`, `"SportsNet Pittsburgh"`), so using them needs an exact name table (Rule 50) to Scout's registry. Golf: 125 games on 93 days, none with `streams`, and golf is not a two-sided contest. WNBA: 286 games on 104 days, 235 with `streams`.

**Tasks, and what blocks each:**

- **A. Fill MLB's missing broadcast in a second reconstruction (`pre-slate-v2`), beside v1, never over it. BUILT 2026-12-18** (owner: "Yes, build the MLB fill from derived verdicts"; the answer to the one blocking question was yes). `src/PicksReconstruct.fs` `reconstructFilled`, `scripts/picks-reconstruct-v2.mjs`, workflow `picks-reconstruct-v2.yml`, records in `outbox/picks/reconstructed-v2/<day>.json` (only days with at least one MLB game filled). **Premise refuted before building (Rule 100):** the recommended rule above, "a national TV broadcast disqualifies", is wrong. The probe's own sample has a Phillies game at the Cardinals with FS1 (national) beside two local feeds; the archive spells it "MLB.TV, FS1, Cardinals.TV, NBC Sports Phil" and Scout's Gate 0 qualifies it (a local outlet is listed). The rule built is: every TV broadcast flagged `isNational` means "national" (Gate 0 does not qualify); at least one TV broadcast not flagged national means "regional" (qualifies); no TV broadcast means no fill (Gate 0 stays unanswerable, as the archive left it). Radio is not television. Only the verdict word is stored per game id (`broadcastFill`), never a name (Rule 45). The fill never replaces an archive `streams` that has a value and never adds a game the archive lacks (counted in the run's coverage line). The page reads recorded, then v2, then v1 (`src/Program.fs`), and its note says how many games were given a derived verdict. **Run 50362273352 (2026-05-01 to 2026-12-17):** 30 v2 files, 292 of 295 MLB games without streams filled (24 national, 268 regional), 3 unmatched, 124 MLB games the archive lacks left alone; Scout's Pick went from held to chosen on 20 of the 30 days, unchanged on 10 (`outbox/cc-session-2026-12-18-mlb-fill-v2.md`). DONE CONDITION MET for the fill; the page showing a v2 day on the deployed site is checked by `picks-saved-view-probe.yml`.
- **B. The other sports' broadcast gaps: FILED 2026-12-18 in field-relay-nba** (`docs/CC-CMD-2026-12-18-archive-streams-gap.md`, with a read-only probe already run: run 50366162137). Of 2019 null-streams archive rows in 2026-05-01 to 2026-12-17 (17 ESPN-walked labels, both tables), ESPN's scoreboard lists a broadcast now for 509 (MLB 293, EFL Championship 127, NBA 40, WNBA 28, EFL Cup 10 and a few others), nothing for the EFL lower tiers, Trophy and Ligue 1; NHL 38 of 52 are not on ESPN's board; MLS 600 of 608 have no ESPN id (second CC-CMD `docs/CC-CMD-2026-12-18-mls-unscored-slate-rows.md`: unscored rows of another id shape; none reached a reconstructed pick). The relay writer fix and backfill (its tasks 2 and 3) are unblocked and await the owner's go-ahead.
- **D. After the relay backfill: re-reconstruct into a new directory (`reconstructed-v3`). BUILT AND RUN 2026-12-19.** `pre-slate-v3` is v1's computation with no fill of its own, because the archive now carries the broadcasts (the relay's backfill filled 800 blank `streams` rows and completed one more; ledger `outbox/archive-streams-filled-ledger.json`, ids, dates and tiers only). Run 50432147656 (2026-05-01 to 2026-12-18 ET-past): 231 days reconstructed, 0 kept, 0 failed. `scripts/picks-v3-compare.mjs` against the record the page used before (v2 where one exists, else v1), all 231 compared: games gained on 130 days (800 in all); **Scout's Pick changed on 8 days (held to chosen on 3, chosen to another game on 5), none went the other way, a Deep Cuts window changed on 9 days, Field's Pick on none, and every day that changed is a day a game gained streams (0 changes with no game gained).** The page reads recorded, then v3, then v2, then v1; the deployed page matched the v3 file on 5 probed days (picks-saved-view-probe run 50432588095, two of them days where v3 differs from v2). `outbox/cc-session-2026-12-19-picks-v3.md`.
- **C. New gates for MLB, WNBA and golf change what a pick is** and need the owner's ruling (Scout's order is the owner's). Recommendations, for a yes or no: MLB, a standings gate (a division or wild-card race within a stated number of games back, from `/mlb-stats/standings`, facts only); WNBA, a standings clash gate like the NBA's (ESPN's WNBA standings); golf, NOT a tier of the three but its own line (the leaderboard leader or a major's final round), because a leaderboard has no two sides. Any of them means old records are reconstructed again under the new rules, as new files.

