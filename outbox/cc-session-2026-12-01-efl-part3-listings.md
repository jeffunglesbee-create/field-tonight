# Session 2026-12-01: EFL part 3, the pure listings overlay (`src/EflListings.fs`)

Spec: CC-CMD-2026-12-01-efl-streaming-listings Part 3. Pure (no DOM, fetch or clock; `decode now json`); not wired yet (Part 4 is the next commit).

- `decode`: the snapshot's seven sources into `(home, away, ET day, outlet)` facts. WST (Championship, L1, L2): "CBS Sports Network" -> CBSSN, "Paramount+" -> Paramount+, every other service ignored (Fubo, DirecTV Stream, Hulu + Live TV: `Broadcast.bundleCovers` derives those from CBSSN; the real WST rows also carry page-scrape junk in `services`, which exact matching ignores). Paramount+ -> Paramount+. CBS Sports -> Paramount+ only when `tv` is set. Roku and Pluto programmes with a home and away -> Golazo. A source with `ok: false` contributes nothing. A snapshot that is malformed, has no `capturedAt`, is older than 48 h, or is more than an hour in the future is an EMPTY overlay (never an error).
- `canonicalClub`: ONE explicit alias table (Rule 50), the spellings read from the real capture and the slate (Wolves / Wolverhampton / Wolverhampton Wanderers, Queens Park, Wrexham, Barnet F.C., ...); a name it does not hold matches only itself.
- `channelsFor` / `withStreams`: EFL competitions only; the same fixture (home first) on its day or the day either side (`Game.StartTime` is read for the DAY only, and never replaced); outlets ordered CBSSN, Paramount+, Golazo, appended AFTER what the relay served, none repeated; a game no source lists is returned as the SAME record (never defaulted to Paramount+).

## Verified
- Suite 843 -> 862 (19 rows), literals read from the REAL capture of 2026-12-01 17:22Z (copied whole to `test/fixtures/`, registered in `Fixtures.paths`): Bristol City v Swansea City -> [CBSSN; Paramount+]; Middlesbrough v Derby County -> [Paramount+]; Watford v Millwall -> []; Wolves v Southampton joins three sources on one canonical pair; Wrexham and Queens Park likewise; the freshness edges; synthetic snapshots (each a real item's shape with one thing changed) for `ok: false`, CBS `tv: null`, the vMVPD services, a Roku programme. One row first had NO TEETH (its counterexample was also unlisted) and was rebuilt.
- 14 mutation entries, 14 of 14 CAUGHT locally.

## Not verified
- The Golazo EFL title format (no EFL programme on Roku or Pluto in the 2026-12-01 capture): the CC-CMD gates it on the 2026-12-03 and 2026-12-05 captures. The Roku/Pluto path is tested on a synthetic programme with the real shape's fields.
- Club spellings the relay's EFL slate carries that are in none of the captures: a miss is "no outlet added", never a wrong one.
