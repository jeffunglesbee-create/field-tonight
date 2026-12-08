# 2026-12-08: FA Cup cards tinted by ESPN team id

**Owner, 2026-12-08:** "We want teams colors (colours) to be displayed as much as possible", then, on the two decisions I put to them: "Keep palette rules, user doesn't know an espn resd". Read as: the palette rules stay; no ESPN read is named, so none is authorised. This session built what needs no ESPN read. Full record: `docs/CC-CMD-2026-12-02-cbb-team-colours.md`, "Status addendum 2026-12-08 (later)".

## What was built

| Piece | Where |
|---|---|
| 92 ESPN team ids with the league label and spelling the relay writes, from the archive (the id and spelling in the same row) | `outbox/team-id-snapshot-2026-12-08.json` (all 92 re-verified against D1) |
| The generator and its drift check | `scripts/generate-team-ids.mjs` (`--self-test`, `--check`), output `src/TeamIds.fs` |
| An FA Cup side is coloured by its id alone; no id or an unknown id is no colour; other leagues unchanged | `TeamColours.cardColours`, `keyedById = [ "FA Cup" ]` |
| Each side's id travels with its own name through `presentByMatchup` | `Desk.contestColours`, `Desk.gameContestColours`; `Scoreboard.teamsNode` calls it |
| 13 suite rows, each with a counterexample | `src/Suite.fs`, group "Team colour ids in the FA Cup" (1307 to 1320 rows) |
| 11 mutations of the route | `scripts/mutations.mjs`, ids `tonight-id-*` |
| The real 20 round-two rows with their ids and an `expected` column | `test/fixtures/fa-cup-round2-ids-2026-12-08.json`, `scripts/fa-cup-ids-verify.mjs` (`--check` is in the gate's `suite` row) |
| The page in a browser: 3 hand-made FA Cup cases and the 20 real rows | `scripts/render-check.mjs` blocks AF2 and AF3 (357 to 361 checks) |

## Verified (Rule 90: each check has been made to fail on purpose)

- Suite: 1320 of 1320. The 11 `tonight-id-*` mutations: **11 of 11 CAUGHT**, each by the row it names (not-keyed, name-fallback, ids swapped, sport order ignored, event given two sides, another league keyed by id, wrong club for 307, duplicate id, decoder swaps ids, `gameContestColours` swaps ids, `gameContestColours` drops ids).
- `node scripts/mutate-team-ids.mjs`: **17 of 17 CAUGHT** (12 breaks of the generator, caught by its self-test or by `--check`; 5 breaks of the generated file or the snapshot, caught by `--check`); every anchor asserted unique and applied. Wired into the gate's `harness-self-tests` row with the generator's `--self-test` and `--check`.
- Render-check 361 of 361. The wiring broken on purpose (`Scoreboard.teamsNode` reading by name, not by ids): the two FA Cup checks that need ids went red ("0 tinted, 20 plain"), the source was restored byte for byte (`cmp`) and rebuilt. The `expected` column flipped on one card: `fa-cup-ids-verify.mjs --check` exit 1, then restored.
- Measured, 20 of 20 rows (every FA Cup row in the archive with ids, 2026-12-04..07): **11 tint by id, 9 plain; 0 before**. A name lookup over the EFL/EPL tables would have tinted 12, the extra one being Plymouth v Barnet with the non-league Plymouth (132948) painted in Plymouth Argyle's colours. 8 of the 9 plain have a side whose id the snapshot does not hold; 1 (Reading v Stockport) is refused by `choosePair`.

## A defect found and fixed on the way (not mine; named so it is not rediscovered)

`fieldday-ofiso-day-is-two-digits` was CRASHED in the other session's mutation run 48083665837 (shard 12; the run ended `failure`, its record landed as `0efcf01` with 1158 CAUGHT and that one CRASHED, and without my 8 alias ids). Cause, reproduced locally and read from the source: `eflCensusRows ()` (`src/Suite.fs`, added in `bc92f73`, 2026-12-07) built `boro = (FieldDay.ofIso "2026-12-05").Value` at GROUP-BUILD time, outside any row. With the mutant, `ofIso "2026-12-05"` returns None, `.Value` throws, and the exception ended the process before any row ran: detected only by dying, with no failing row named. Fix: `boro` is now a function (`boro ()`), called inside each predicate, where an exception is a named failing row, as the harness's own self-test requires. Re-run: **CAUGHT, 26 failing rows**. One entry, one group; no other row was touched.

## The mutation record

`outbox/mutation-latest.json` merged incrementally (the recipe of `cc-session-2026-11-28-domain-data-alignment.md`): the 1158 CAUGHT records of `0efcf01`, plus this session's 8 `tonight-alias-*` records (their run is in `cc-session-2026-12-08-tint-census.md`), 11 `tonight-id-*` and the re-run `fieldday-ofiso-day-is-two-digits`: 1178 of 1178 ids, `mutation-record-check` 0 problems. A full table run on a runner would re-derive it; it was not dispatched (Actions budget).

## NOT verified, and what unblocks it

- **The deployed page on an FA Cup day that is TODAY's slate.** Not observed: no FA Cup fixture is on a slate from 2026-12-08 on (D1, `date >= '2026-12-08'`: 0 rows), and I have not looked up the replay or third-round dates (not verified). The four past days below were read through the page's own `?date=`, which is the same code path, but they are not "today".
- **An FA Cup row on the live `/context/date` route.** Observed: the route's source (`SELECT *`), NBA rows on 2026-12-06 carrying both ids, and the archive's FA Cup rows carrying both ids. Not observed: an FA Cup row in the served JSON (the probe truncates before it).
- FA Cup clubs outside the 92 ids stay plain. Widening the snapshot is a D1 read (no ESPN read), but only for ids the archive already holds; a club the archive has never recorded cannot be coloured without an ESPN read, which was not named.

## Later: the census can read a given day (so the FA Cup is measured live now, not in January)

The page's own `?date=` reads any archived day, and the archive already holds 20 FA Cup round-two rows (2026-12-04..07). `scripts/tint-census.mjs` takes `CENSUS_DATE=YYYY-MM-DD` (`dayOf`: only a plain date is passed on, anything else reads today's slate, and the record says which: `requestedDay`); a dated read writes `outbox/tint-census-<date>.json` and leaves `tint-census-latest.json` alone. `.github/workflows/tint-census.yml` takes a `date` dispatch input, or a plain date on the first line of `outbox/.trigger-tint-census`; its commit step now requires THAT record on the branch. Self-test: 4 new cases; `mutate-tint-census.mjs`: 28 of 28 caught (4 new: text after the date, text before it, untrimmed, a non-string). The browser half is proven only by the runner (the sandbox cannot reach the deployed page): see the result appended below once the runs land.

## Verified live on the deployed page (2026-12-08, deploy of `d88ceae`, census runs 48114401400, 48114405950, 48114670766, 48114676048)

The census read each of the four FA Cup days through the page's `?date=` (`tint-census-2026-12-04.json`, `-05`, `-06`, `-07`; each `verdict READ`, `slateDate` equal to the day asked for). Compared with the fixture's `expected` column: **20 of 20 rows agree** (2 + 13 + 4 + 1 FA Cup cards read, and 2 + 13 + 4 + 1 rows in the fixture, so none is missing or extra): 11 tinted and 9 plain on the page, exactly the cards `scripts/fa-cup-ids-verify.mjs` named. The one that matters most, Plymouth v Barnet (ids 132948 and 280), is plain on the live page; Crewe v Plymouth (396, 307) is tinted. This also proves the relay serves `home_team_id` and `away_team_id` for FA Cup rows to the page (the page cannot tint an FA Cup card without them), which the 12 KB probe could not show.

## Residuals

- Other session's work in the tree at the same time: none touched. The mutation-run `48083665837` was not re-run.
