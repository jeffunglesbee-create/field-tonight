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

