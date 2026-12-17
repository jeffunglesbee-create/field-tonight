# CC-CMD-2026-12-13: the EFL listings overlay reads highlight shows as match airings

**Date:** 2026-12-13
**Branch:** main, direct commits, no PR (field-tonight standing instruction)
**Repo:** field-tonight (`src/EflListings.fs`). The producer of the rows is field-laboratory `scripts/capture-efl-listings.mjs` (`decodeRoku`, `decodePluto`); it is not changed here.
**Type:** B (decoder correctness; no new value shown to a viewer, nothing computed, Rule 47 untouched)
**Status:** BUILT 2026-12-17 (owner approved D1, D2, D3 the same day). Filter commit `1a51ded`; census run 50161050974 (task 7). Two census findings it surfaced, not caused by it, are in `outbox/cc-session-2026-12-17-efl-highlight-filter.md`: the Walsall v Crawley Town date disagreement and the Everton v Arsenal (WSL) classifier question are the owner's. Filed 2026-12-13 on the owner's order ("File a CC-CMD for the highlight-show filter").
**Related, not duplicated (BUILD-ON-A):** `docs/CC-CMD-2026-12-01-efl-streaming-listings.md`. Searched by content (`highlight`, `90 in 60`, `EflListings.decode`, `programmes`) in `docs/` and `outbox/*.md` before filing: that file is the only CC-CMD that touches the decoder. Its Status (PARTS 1-4 BUILT; section 3 gate CLOSED; section 5 BUILT) and its rulings (section 5, the sport-aware classifier; the 2026-12-07 addendum, items 1-5) are read and are not touched by this work: the join, the day window and the outlet order stay as they are. Its addendum item 5 ("Pluto's team names carry the show prefix ... harmless: they cannot equal a club") is the nearest earlier finding; this is a different row class (whole highlight shows, not a prefix on a live match) and is added there as a pointer, not as a second filing.

## 1. The defect, with the probe that shows it (all run 2026-12-13)

`EflListings.decode` turns EVERY Roku or Pluto programme row that has a `home` and an `away` into a Golazo listing (`src/EflListings.fs`, `programmes` decoder and the `for e in roku @ pluto` loop). It never reads `stop`, `title` or `competition`. The capture sets `home`/`away` for any Pluto row whose episode name reads "X vs Y" (`decodePluto`: `m = (e.name || '').match(/^(.+?) vs\.? (.+)$/)`), and sets `competition` to the SHOW title, so a highlight show looks like a match.

Probe 1, every Roku and Pluto row with `home` and `away` in all 16 captures (`data/efl-listings/2026-12-01-1655Z.json` to `2026-12-13-0209Z.json` in field-laboratory), deduplicated on source, start, home, away:

```
62 distinct rows
live matches (slot 120 or 135 minutes): 48
highlight shows (slot 60 or 15 minutes): 14
   "90 in 60"                    11 rows   60 min   (Pluto; episode "UEFA Champions League - Arsenal vs. Dortmund" etc.)
   "UCL Extended Highlights"      2 rows   15 min
   "Serie A Extended Highlights"  1 row    15 min
```

The 14 highlight rows are in the overlay today as Golazo airings of those fixtures (the census lists them as `neither-known`, informational). Probe 2, the five Champions League rows of the 37 Golazo `neither-known` listings, are 3 "90 in 60" and 2 "UCL Extended Highlights" (`outbox/cc-session-2026-12-13-census-after-saturday.md`, Addendum 2).

Probe 3, exposure on EFL: of the 62 rows, the only ones naming a relay EFL club are 4 Roku live matches (Sky Bet Championship: Middlesbrough v Derby County, Wolverhampton Wanderers v Southampton, Burnley v Preston North End, Wolverhampton Wanderers v Millwall), all 120 minutes. **No highlight show has named an EFL club yet.** If one did, on the game's day or the day either side, `channelsFor` would add Golazo to that game's `Streams`, as if the game were on Golazo, and `Scout.broadcastOf` would see an outlet that is not carrying the game.

Probe 4, repeat airings: of the 35 fixtures with a row of 100 minutes or more, 13 have more than one such row, and in all 13 the second is the same start time on the other source (Roku and Pluto). **No full-length replay at a different time appears in 16 captures.** So a full-length repeat is unobserved and is out of scope here (section 5, D3).

Callers of `EflListings.decode` (probed by grep): `src/Program.fs:727` (the page), `src/EflCensusMain.fs:74` (the census), and 10 lines of `src/Suite.fs` (8020 to 8177; line 8177 holds two calls). `channelsFor` and `withStreams` are downstream and unchanged.

## 2. What the data separates, and what it does not

Slot length separates the two classes with a wide gap in the 16 captures: highlights 15 and 60 minutes, matches 120 and 135, nothing between. Titles also separate them today, but the set of show titles is open ("90 in 60", "UCL Extended Highlights", "Serie A Extended Highlights" are the three seen; the next show will have a fourth), so a list of titles fails the first time Golazo adds a show. The row carries `start` and `stop` for both sources, so the length is in the row already.

## 3. Proposed change (recommended; D1 and D2 below ask the owner to confirm)

In `src/EflListings.fs`, the `programmes` decoder also reads `stop`, and a row becomes a listing only if its slot is at least `MIN_MATCH_MINUTES` long. `MIN_MATCH_MINUTES = 90` (a named constant beside `MAX_AGE_HOURS`, exact comparison, Rule 50: no substring heuristics, no title list). A row with no readable `start` or `stop` is no listing, as a row with no day already is.

Nothing else in the overlay changes: `channelsFor`, `withStreams`, `order`, the canonical-club table and the ±1 day window are untouched.

## 4. Tasks (numbered, each with the artifact that proves it; done only when all are done)

1. **Pin the real rows.** Copy `data/efl-listings/2026-12-13-0041Z.json` and `2026-12-13-0209Z.json` from field-laboratory into `test/fixtures/` byte-identical (they hold the "90 in 60" and "UCL Extended Highlights" rows and a live WSL row). Artifact: `cmp` of each against its source prints nothing; the two paths are in `src/Fixtures.fs`.
2. **Write the rows first, each with a counterexample (Verify.check).** (a) The pinned captures decode with the highlight rows absent: the Golazo listings for Arsenal v Real Madrid and Barcelona v Man. City exist before the change (counterexample = the current decoder) and not after. (b) A live row of 120 minutes is still a listing; a row of 89 minutes is not; 90 is. (c) A row with no `stop` is not a listing. (d) An EFL pairing as "UCL Extended Highlights" (synthetic, built from a pinned row with two EFL clubs substituted and the 15-minute slot kept) does not add Golazo to the game; the same row with a 120-minute slot does. Artifact: suite count before and after, the new rows named, each failing on its counterexample.
3. **Make the change in section 3.** Artifact: `node build/VerifyMain.js` all rows hold; `dotnet fable` no warnings (the gate's `no-warnings` row).
4. **Rule 90, break it on purpose.** Add mutation entries to `scripts/mutations.mjs` (anchor unique and applied, asserted by `node scripts/mutation-check.mjs --anchors`): the filter removed; `>= MIN_MATCH_MINUTES` to `>`; `MIN_MATCH_MINUTES` 90 to 61 and to 121 (the 60-minute show must be caught at 61, the 120-minute match at 121); `stop` ignored. Run each with `--ids`; every one must be CAUGHT on the named row. Artifact: the five verdict lines.
5. **Make the exclusion visible (Rule 91).** `src/EflCensusMain.fs` prints, in its COVERAGE block and in its JSON record, how many Roku or Pluto rows with teams were left out for being under `MIN_MATCH_MINUTES` (today: 14 of 62 distinct, by the probe above, counted by the census on its own fetch). The count is computed by the same function the decoder uses, not a second copy. Artifact: the census run's coverage line carries the number; a mutant that stops counting is CAUGHT.
6. **Gate and record.** `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs` is 14 of 14; the new mutation ids are merged into `outbox/mutation-latest.json` locally (owner ruling 2026-12-11: no runner-produced record) and `node scripts/mutation-record-check.mjs` prints 0 problems. Artifact: both outputs.
7. **Close out.** Re-run the census once (`efl-listings-join-census.yml`): `needsAction` stays 0, and the 14 highlight rows no longer appear among the Golazo `neither-known` listings (37 becomes 37 minus the highlight rows among them; the number is read, not predicted). Outbox entry `outbox/cc-session-<date>-efl-highlight-filter.md` with commits, run ids, the coverage line; set this file's Status to BUILT with the commit hashes; add the pointer line to the EFL CC-CMD addendum (item 6). Artifact: the census record's new numbers and the Status line.

Scope boundary (TOUCH-ONLY): only `src/EflListings.fs`, `src/EflCensusMain.fs`, `src/Suite.fs`, `src/Fixtures.fs`, `scripts/mutations.mjs`, `test/fixtures/`, `outbox/`, `docs/`. Not touched: the capture script in field-laboratory, the join, `src/Scout.fs`, the relay.

## 5. Owner decisions (the hold)

- **D1, where.** Recommended: the decoder here, so the rule also governs the 16 captures already committed and any future capture, and the capture stays a faithful record of what Roku and Pluto said (a producer that drops rows would hide what the sources publish). Alternative: change `decodePluto` in field-laboratory to leave `home` and `away` null for short slots; it would fix only captures taken afterwards (history stays unfiltered) and the decoder would still need the guard. Rule 60 would call the capture's `competition: <show title>` a producer bug; the lab change is cheap and could ride along but is not needed for the fix.
- **D2, the rule.** Recommended: slot length at least 90 minutes (a named constant). Alternative: an exact list of show titles; it needs no new field but fails on the first unseen show.
- **D3, full-length replays.** A full-length repeat of an EFL match at another time of day is unobserved (probe 4). Recommended: no rule until one appears; the census would show it as a second airing of the same fixture. If the owner wants a rule now, it needs a decision on whether "the game is on Golazo" means live only.

**Blocked by:** the owner's answer to D1 and D2 (D3 needs none). **Unblocked when:** the owner confirms the recommendation or names an alternative. **Verify at close:** the artifacts in section 4, tasks 1 to 7.

## 6. Not verified

Whether any program other than the three seen titles carries two EFL clubs; whether Golazo's real guide would show a highlight show beside an EFL match that day (the captures say no, 16 captures, 2026-12-01 to 2026-12-13); the men's or women's side of the Champions League highlight rows (no field says).
