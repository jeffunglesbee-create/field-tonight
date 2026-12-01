# Session 2026-12-01: "In the standings" in the Dossier (NHL record/L10/streak; MLS, EPL, UEFA)

Closes the part of CC-CMD 3i's matchup splits that 2026-12-01's first splits session named as not built.

- `Splits.standingsFor` (pure): each team's row of the SAME decoded table the Standings tab draws (`Tables.build`), as a two-team table: Table position (with the conference where the table has two), Played, Record, Points, Goal diff, Last 10, Streak, Goals for-against, whichever columns that league's table prints. NHL (NHL.com), MLS, EPL, UEFA league phase (ESPN). The NBA has none (its record and last 10 are in the matchup block); every other sport none. A table not read, a failed table (with its own reason), or a team the table cannot place (none, or more than one row) is `Cannot` with the reason.
- `Tables.soccer`/`ofMls` gained a `GF-GA` column (the owner's spec lists goals for/against); the Standings tab shows it too.
- `Program.fs`: one pull per table per slate, shared (a path-keyed memo) by the tab and the Dossier; at slate load the tables of the leagues with a game tonight (NHL, MLS, EPL, UEFA) are pulled, pull-only, through the relay. A pinned capture reads nothing and the block says so. The open Dossier redraws when a table lands.
- DossierView: the matchup block and the standings block share one drawing function.

## A real defect found by building it

`Tables.teamMatches` matched only whole-word SUFFIXES (`Heat` in `Miami Heat`). ESPN's table decoder carries `shortDisplayName` ("Minnesota", "Houston", "Bayern") while the slate says "Minnesota United FC", "Bayern Munich": the suite row on the real MLS capture came back "Minnesota United FC is not in the table". The same rule feeds the Standings tab's `Tonight ⤢` pills, so those pills were silently absent for such clubs. It now also matches a whole-word PREFIX (two rows, each with a counterexample: "Minn" and "Manchester City" v "Manchester United" do not match). A name that matches more than one row is `Cannot`, never the first.

## Verified

- Suite 820 -> 830. Expected values for the real captures (NHL 2026-11-30, MLS 2026-11-30, EPL 2026-11-08, UEFA 2026-11-30) were read from the raw JSON with a script, not through the decoder.
- render-check 207 -> 213: the NHL, MLS and EPL blocks with the captured numbers; a failing table says "Standings unavailable" and the matchup block is unaffected; the NBA has no second block; a Dossier open before a table (delayed 2.5 s in the mock) says "not read yet" and then shows the standings by itself.
- Rule 90 (source breaks, rebuilt): the table is never pulled, the Dossier reads no table, no redraw on arrival (first NOT CAUGHT: another feed's arrival redrew the drawer by luck; the check was rebuilt with a delayed table and the break is now caught), the block's title (caught by the title assertion added after).
- Mutations: 8 added and 1 anchor repaired (`tonight-tables-team-match-is-substring`, its text moved with the fix): 9 of 9 CAUGHT locally. Table 616.

## Not done

- UEFA Europa / Conference League have no table route here (only the league phase of the Champions League is decoded); their games get no standings block.
- Mutation-record: table 616 vs 596 recorded; the sharded run is the last task of this batch.
