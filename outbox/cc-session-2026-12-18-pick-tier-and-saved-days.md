# 2026-12-18: the pick-tier chip, and a past day's saved picks shown on the page (field-tonight)

Owner, 2026-12-18: "2. Go with Claude's best recommendations and state what they are. 3. The chip should state which pick tier a game is on." (2 is: read a saved past-day pick back into the page.)

## The recommendations, stated (item 2)

1. **Read back from the SAME ORIGIN, not from GitHub.** `build-site.mjs` copies the per-day files of `outbox/picks/` and `outbox/picks/reconstructed/` into `public/picks/` (a few KB each; `README.md` and `latest.json` are not shipped). The page fetches `./picks/<day>.json`, and if that is not there (404 or unreadable) `./picks/reconstructed/<day>.json`. Rejected: a fetch of `raw.githubusercontent.com` from the page (a third party the page does not otherwise depend on, a rate limit, no relationship to the deployed version) and a relay route (the relay would be serving picks: Rule 47). Cost: a new day's file reaches the site with the next deploy; `deploy.yml` republishes when the live `version.txt` differs from HEAD, and a record commit changes HEAD, so within the hour.
2. **A day that is over shows its SAVED picks and does not compute them.** The page drops finished games, so a live computation for a past day is "everything has finished" (measured, picks-record run 50308008960). Scout's Pick and Deep Cuts for a past day come from the saved file; with none saved they say so, in words (never a guess).
3. **Recorded before reconstructed, and the panel says which it is.** The recorded record is what the page said that morning; the reconstruction is the fallback and names the feeds it could not ask (gates B, C, F). A saved day shows the note ("Recorded ... from the deployed page" or "Reconstructed ... Not asked: ...").
4. **Field's Pick keeps its own route.** The relay stores the day's `field_pick` and serves it for any date (it did for the 17 reconstructed days), so Field's panel is unchanged.

## The chip (item 3)

`PickTier` (`src/PickTier.fs`): `FieldPick`, `ScoutPick`, `DeepCut <window label>`, with strict priority, one tier per game (`assign`: the higher tier wins even if two inputs name the same game). The words: "Field's Pick", "Scout's Pick", "Deep Cut · 2pm". A card gets the chip after its venue line, the Dossier under its title (`data-testid="dossier-pick-tier"`); a game on no tier has none. Today's tiers are the page's own choices in the owner's order (an effect over the feeds, so they follow the same signals the panels do); a past day's are the saved ones (`PicksArchive.tiersOf`).

## Built

- `src/PickTier.fs`, `src/PicksArchive.fs` (decodes a recorded day's FIRST record and a reconstructed day), `PickView.applyTierChips`, `PickView.renderSavedScoutPick` and `renderSavedDeepCuts`, the Dossier chip, `Program.fs` (the tiers effect, the saved-day fetch, `isPastDay`), `build-site.mjs` (the copy), CSS for the chip.
- Two saved days pinned as fixtures, byte-identical (`cmp`): `picks-recorded-2026-12-18.json` and `picks-reconstructed-2026-12-12.json`.

## Verified

- Suite 1388 of 1388 (11 new rows, each with a counterexample). One row of mine had no teeth (its predicate held on its own counterexample) and was rewritten before use; a second survivor, below, added one.
- Mutation: 7 new entries, 7 of 7 CAUGHT on their named rows. The first run of the seven had one SURVIVOR (`Decode.index 0` read as `index 1`): the real recorded file's two records say the same thing. A row with two DIFFERENT records was added, and the mutant is CAUGHT on it. Record 1238 of 1238.
- Browser: `render-check` 377 of 377 on a fresh `public/` (3 new checks: the chip on each card, in the Dossier, and the two saved days; scenario S reads the repository's own saved files through the site). Broken on purpose, twice: (1) the chip application made a no-op: exactly the three chip checks went red; (2) `isPastDay` forced false: exactly the two saved-day checks went red. Both restored.
- A first build had the chip inserted with `card.insertBefore` on the venue header, which is not a direct child of the card: `NotFoundError` in every card effect, and 13 checks red. Found by the existing checks, fixed (`header.parentNode.insertBefore`).
- Scenario AF (the EFL table-stakes game) and any scenario that views 2026-10-10 under the real clock now treat that day as over: AF holds the clock on its day, as the scenarios that count requests already do.

## Not done

- The chip on the Edition lens and the Briefs (the CC-CMD lists them): not built; cards and the Dossier are.
- A past day with no saved file shows "No picks were saved for this day". The days before 2026-12-01 are not reconstructed (the owner has not asked for a range; `picks-reconstruct.yml` takes `from` and `to`).
- The first deployed run of the past-day path on the live site: the sandbox cannot reach *.workers.dev; the browser check reads the same files through a local server. The next step is a look at the deployed page for 2026-12-12 after the deploy.

Gate on this commit: 15 of 15 (100%), full mode with Chromium. Record 1238 of 1238 CAUGHT.

## The live-site check (owner: "Can it be seen using a gh runner?")

Yes: `.github/workflows/picks-saved-view-probe.yml` (dispatch only) runs `scripts/picks-saved-view-probe.mjs` in Chromium on a runner against the DEPLOYED page for several past days (default: the recorded day, 2026-06-15, 2026-12-12, and the first reconstructed day with no Scout's Pick). The oracle is this checkout's saved files, read by code written in the probe; it is read-only toward `outbox/picks/`. Per day it needs Scout's Pick and every Deep Cuts window to equal the file's, the panel's note to name the right kind of saving, and the chips to be exactly the file's named games that are on the slate, with the tier's words; a run with no chip anywhere is NAMED, not a pass. Its own logic has a self-test (25 cases, 3 deliberately wrong expectations refused) and a Rule 90 harness (15 mutants, 15 caught). Output: `outbox/picks-saved-view-probe-latest.json` and two screenshots per day. The result is appended below once it has run.

### The archive census (owner: "Please confirm this ... Then proceed with proposed next steps")

To confirm, with counts, that the archive's missing MLB broadcast held Scout's Pick on the reconstructed days, `picks-census.yml` (dispatch only; `scripts/picks-census.mjs`, `src/PicksCensus.fs`) counts per day and per sport the games the archive holds, those with `streams`, those with a start time, and Scout's own verdicts on them (the reconstruction's verdict, `noFeeds`, pre-slate). Counts only; output `outbox/picks-census-latest.json`. Result below once it has run.

#### Result of the census (run 50346298905, 2026-05-01 to 2026-12-17: 231 of 231 days decoded, 0 problems; `outbox/picks-census-latest.json`, counts only)

**My earlier claim is only partly confirmed, and its main reading is refuted.** I wrote that the null `streams` on early MLB dates were "likely" what held Scout's Pick on 57 of the 214 days. Counted against the 57 reconstructed days whose Scout outcome is `held-on-broadcast` (every one of them has at least one held game):

- MLB had held games on **26 of the 57** days, and was the **only** sport with held games on **2**. So the missing MLB broadcast is part of the cause on under half the days, and the sole cause on two.
- The held games on those 57 days come from many sports: FIFA World Cup 26 days, MLB 26, WNBA 19, AFL 17, NBA 15, NHL 14, EPL 4, MLS 3, Champions League 3 (and a few more). The archive does not hold a broadcast for a large share of games in most sports; MLB is one of them.

**Days that lack a sport entirely** (5-1 to 11-30, 214 days):
- **MLB:** rows exist from **2026-05-25** (first day) to 2026-10-28, on 133 of the 214 days. Of the 150 days from 5-1 to 9-27, **41 have no MLB game at all** (24 before 5-25, and 17 gaps between 5-25 and 7-15; from 7-16 to 9-27 every day has MLB). Of the 133 MLB days, 102 have `streams` on every game, 4 on some, **27 on none**.
- **WNBA:** 286 games on 104 days (5-19 to 10-31); 235 of them have `streams`.
- **Golf:** 125 games on 93 days (6-19 to 11-24); **none** has `streams` (and golf is not a two-sided contest, so it cannot be a pick under the current rules).
