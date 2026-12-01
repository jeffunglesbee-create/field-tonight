# Session 2026-12-01: Phase E part 2b, Tonight's Matchup Splits (in the Dossier's Overview)

Spec: CC-CMD 3i item 2 (live decoded metrics only; no placeholders). Handoff 3.5.

## What changed

- **`src/Splits.fs` (new, pure).** `Splits.splitsFor feed sport home away`: NBA = record, last 10, PPG, PPG allowed, point diff (ESPN, named PPG, never a rating); NHL = power play %, penalty kill %, goals for / against per game (NHL.com). Any other sport is `NotApplicable` (no block, no note). A feed not read, a table that failed, or a team the table cannot place is `Cannot` with the reason. It reads the `Clash.Feed` Scout's Gate C already fetches, so there is NO new request. `Clash.findRow` lost `private` (its one direct dependency).
- **`src/DossierView.fs`.** The Overview tab draws "Tonight's matchup" (a table, home then away, with `Source: ESPN|NHL.com`) or "Matchup stats unavailable: <reason>". New `Context.TeamStats` and `DossierView.refresh`: **a defect found by the browser check** — a Dossier opened on load by `?game=` was drawn before the stats arrived and stayed "not read yet"; the feed's arrival now redraws an open Dossier.
- **`src/Program.fs`**: `TeamStats = clashFeed`; `refresh` after the feed is set. **`site/index.html`**: table CSS.

## Verified

- Suite 800 -> 807 (`Matchup splits` group, 7 rows; one first shown NO TEETH, fixed). Expected values are literals read from the real 2026-11-30 captures with `node` on the JSON files, not through the decoder.
- render-check 175 -> 180 (section AC): NBA and NHL tables with the captured numbers for the fixture slate's teams (Raptors/Clippers, Bruins/Flyers), PPG never a rating, EPL has no block and no note, a failing feed says so and draws no numbers.
- **Rule 90, built bundle broken 7 ways, 7 CAUGHT**: goals-against reads goals-for, PPG label becomes "Def Rtg", the source credit, the unavailable note silenced, home/away columns swapped, the refresh removed (the defect above), power play showing the penalty kill.
- **Mutations: 8 added (588 -> 596)**, anchors 596 of 596; local run recorded in the commit message.

## Not built (named, by ruling or by source)

- NHL records, last 10 and streak: need `/nhl/v1/standings/now`, which this page reads only for the standings tab. A third fetch for the Dossier is its own decision.
- EPL / UEFA / MLS splits (table rank, PTS, GD, GF/GA) and Venue & Weather: the standings are fetched per tab, not at slate load; not built.
- NBA Off/Def Rating, NHL 5v5 xGF%: no live source (CC-CMD 3i).
- Mutation-record: table 596 against 557 recorded; the sharded run is the next step.
