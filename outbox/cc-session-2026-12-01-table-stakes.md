# Session 2026-12-01 — table stakes (Gate F) and the three-way level read (Gate E)

Owner order: "table stakes should defintely be taken into account, as that is the Hallmark of English football" and, on the design put to them, "approved, within six points to any of the stated lines".

## What was built
1. **Gate F, table stakes** (`src/Stakes.fs`, new). A game qualifies when EITHER club is within `WITHIN_POINTS = 6` points of any line the ESPN league table states. A line is the boundary between two adjacent rows whose `note.description` zone differs (case-insensitive). The distance is in points to the nearer of the two clubs the line runs between. English leagues read: EPL `eng.1`, Championship `eng.2`, League One `eng.3`, League Two `eng.4`. A table that was not read or states no zone is `Cannot` (Unanswerable), never a silent no.
2. **Zones decoder** (`Standings.zonesFromString`): rank, points, optional zone; refuses an empty table, ranks that are not 1..n, and a club twice.
3. **Gate E three-way** (`Scout.gateCoinFlip`): a three-way soccer market qualifies when `home/(home+away)` is within 47–53% with the draw set aside; text says the draw is set aside.
4. **Chooser**: ties between qualifying gates resolve by nearest-to-line for stakes, nearest-to-even otherwise. Gates stay independent booleans; nothing is summed (ADR-002 / RUWT).
5. `Clash.sameTeam` / `Tables.teamMatches`: whole-word prefix match so slate names ("Minnesota United FC", "Stockport County") find ESPN short names.
6. `Program.fs` fetches each needed `/espn-standings/soccer/<key>/standings` on pull only and feeds `Scout.Feeds.Stakes`.

## Verified in the session
- Suite 892 checks, render-check 228 checks, both passing locally. Gate: 13 of 14 rows; the red row is `mutation-record` (16 new ids not yet in the record), which the sharded run after this commit clears.
- Rule 90 source breaks on the browser check "Deep Cuts offers a streaming-only EFL game on its table stakes, naming the club, its place and the line (ESPN)": F1 (Program never sets the stakes feed) CAUGHT; F2 (Gate F absent from the gate list) CAUGHT.
- 16 new mutation entries (`tonight-stakes-*`, `tonight-zones-*`, `tonight-gate-f-*`, `tonight-gate-e-three-way-*`, `tonight-clash-sameteam-no-prefix`); anchors 665 of 665 unique. Local result: 16 of 16 CAUGHT after two fixes (a decoder row for skipped ranks, a corrected row label).
- Fixtures: `test/fixtures/standings-eng{1,2,3,4}-2026-12-01.json`, captured by the runner (`capture-english-standings`), not by hand.

## Not verified
- Live Deep Cuts after deploy: needs the `tonight-slate-probe` workflow after this commit deploys.
- The sharded mutation run over the whole table (665 entries) is dispatched after this commit.
- Gate F reads only the four English leagues; other leagues stay `NoStakes` by design, not by measurement.

## Done condition for the follow-up
`outbox/tonight-slate-probe-latest.json` after deploy shows at least one English league game placed in a 2pm / 4pm window with a Gate F or Gate E reason.
