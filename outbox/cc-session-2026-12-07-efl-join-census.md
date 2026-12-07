# 2026-12-07: the join census, built (CC-CMD-2026-12-01-efl-streaming-listings, plan step 3)

BUILD-ON-A: step 3 of the plan recorded in `outbox/cc-session-2026-12-07-efl-golazo-real-capture.md` ("Next"), for section 3 of the CC-CMD. Not a new CC-CMD. The run of it, and what it found (and the one thing it changed), is a second doc (`cc-session-2026-12-07-efl-join-census-run.md`) once the workflow has run on a runner: this one is the build and what was verified BEFORE that run.

## What was built

| file | what |
|---|---|
| `src/EflCensus.fs` | the pure classifier. A listing's fate against the relay's slate, in the order that says what to do: `Joined`, `OtherSport`, `DayOutside`, `NoSlateForDay`, `Swapped`, `OneNameUnknown`, `BothKnownNotPaired`, `NeitherKnown`; `needsAction`, `census` (distinct listings), `tally` (every verdict for every outlet, zeros included), `clubs` (the clubs by name, apart from the days: informational). |
| `src/EflCensusMain.fs` | node entry (`node build/EflCensusMain.js --captures <dir> --slates <dir> --out <file>`): reads, prints the COVERAGE block and a CLUB NAMES block (informational, not a gate), writes the record. Exit 1 on any listing that needs action, any unreadable capture or slate file, or nothing to look at. |
| `scripts/efl-census-fetch.mjs` | fetches `/context/date/<day>` for the window (day before the first capture to 21 days after the last); a day not answered HTTP 200 fails the run; `--record` keeps the EFL rows verbatim; `--from-record` rebuilds a slate directory with no network; `--self-test`. |
| `.github/workflows/efl-listings-join-census.yml` | dispatch, or push `outbox/.trigger-efl-join-census`; commits the record with `scripts/commit-record.sh`. |
| `src/Suite.fs`, `src/Tonight.fsproj` | 15 rows (`eflCensusRows`, group "EFL join census"); suite 1277 -> 1292. |

**It asks the page's own join.** A listing "joins" a game exactly when `EflListings.channelsFor` returns an outlet for that game from an overlay of that one listing. `OtherSport` asks the same function with the game treated as EFL; `Swapped` with home and away exchanged; the day rule is never re-implemented here. No existing product code changed to make this possible (TOUCH-ONLY): `EflListings.fs` is untouched; `Suite.fs` gained rows and `Tonight.fsproj` two entries.

## Verified, and how (all locally)

- Suite 1292/1292, exit 0 (after `dotnet fable ... --outDir build`, so the output is the current source). Counterexamples: every row carries one that must fail.
- Ten mutants, each CAUGHT on the row named for it (`node scripts/mutation-check.mjs --ids ...`, tree restored clean after each; run on the FINAL code, after the reorder in the run doc): `swapped-never-named`, `no-slate-day-judged`, `other-sport-is-joined`, `listings-counted-per-capture`, `one-name-names-the-wrong-club`, `no-slate-needs-action`, `rematch-is-a-reschedule`, and for the club block `clubs-golazo-counted`, `clubs-not-on-relay-inverted`, `clubs-never-listed-wrong-side`. STAGED, below.
- The fetch script: `--self-test` ok, with a deliberately wrong expectation refused; two breaks on purpose (the window loses its day-before; the EFL label match becomes a prefix test) each turned it red, and the temporary files were removed.
- A rehearsal of the whole path, on the REAL captures (all 8 of `field-laboratory/data/efl-listings/`, 763 listings, 89 distinct) against a SYNTHETIC slate: five rows in the relay's real row shape (cloned from the committed EPL fixture row, club names and day changed by me), one deliberately mis-spelled (`Preston NE` for Preston). Result: exit 1, exactly 2 listings flagged (Burnley v Preston North End on Paramount+ and on Golazo), none others. The same slate with the spelling the alias table holds (`Preston`): exit 0, 0 flagged, and Burnley v Preston joins on both outlets (3 joined each, from 2). That is the seeded miss, red and green, through the compiled page code. It is NOT a reading of the relay.
- A premise the workflow rests on, refuted-or-held by one command (Rule 100): the laboratory is readable without a token. `gh api repos/jeffunglesbee-create/field-laboratory --jq .private` -> `false`; `curl` of its raw `latest.json` unauthenticated -> HTTP 200.

## What the rehearsal changed (found by running it, not by reading)

The first version had no `NoSlateForDay`. On a four-game slate it flagged 18 listings, 16 of them for days (Dec 8 to Dec 29) the slate does not reach: every club on them was "unknown" only because the slate held no game that day. Those would have been false alias leads on the real run too (the relay seeds days only so far ahead; the 12-03 capture's window reached 12-06). A listing with no EFL game on the slate within a day of it is now `NoSlateForDay`, not a miss, and the name checks run only when the slate reaches the day. Row: "a day the slate does not reach is NoSlateForDay"; mutant `tonight-census-no-slate-day-judged`.

## NOT verified (Rule 91: coverage)

COVERAGE: the classifier and the club block on 15 rows; the whole path on a 5-row synthetic slate and the real captures.
NOT exercised: the workflow on a runner (its YAML parses; it has never run); the relay's real `/context/date/<day>` through `Desk.decodePayload` at EFL rows (every real row shape the suite holds is EPL, NFL, CBB or CFB: whether `EFL Championship` rows decode to `Sport.EFLChampionship` with the relay's real `sport` string is read from `capture-feeds.mjs` `LEAGUE_OF` and the 12-03 manifest's `sportLabelsSeen` ("EFL Championship": 12, "EFL League One": 23, "EFL League Two": 23), not run); whether the relay answers HTTP 200 for days three weeks ahead (a day that does not fails the run, by design); the page in a browser (nothing the page runs changed).

Known limit: the tally is per OUTLET (CBSSN, Paramount+, Golazo), not per source (paramount, wst, cbs, roku, pluto), because `EflListings.Listing` carries no source and changing it is out of scope.

## STAGED (STAGED-GATE-A): ten mutation entries

- **Staged:** the ten entries below for `scripts/mutations.mjs` (after `tonight-efl-relay-outlets-dropped`), each run locally above.
- **Blocked by:** the gate's `mutation-record` row (the table may not hold ids the record lacks), exactly as for the two entries in `cc-session-2026-12-07-efl-golazo-real-capture.md`. A reminder is scheduled for 2026-12-08 13:00 ET (`trig_019yw5CQJ1Ank66TCyBuYBQ4`) to add all twelve (these ten and the two of the golazo doc) and dispatch ONE full `mutation-run.yml`.
- **Unblocked when:** the entries are in the table in the same commit that dispatches that run, and the run lands its record.
- **Verify:** `node scripts/mutation-check.mjs --anchors` prints `checked 1151 of 1151 anchors: 0 not exactly once` (1139 + 2 + 10), and `node scripts/mutation-record-check.mjs` exits 0 after the record lands.

```json
 {
  "id": "tonight-census-swapped-never-named",
  "file": "src/EflCensus.fs",
  "claim": "home and away exchanged is never named: it falls through to the name checks",
  "find": "elif efl |> List.exists (joins { l with Home = l.Away; Away = l.Home }) then",
  "replace": "elif false then",
  "caughtBy": "home and away exchanged is Swapped",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-no-slate-day-judged",
  "file": "src/EflCensus.fs",
  "claim": "a day the slate does not reach is judged as a miss",
  "find": "if not reaches then",
  "replace": "if false then",
  "caughtBy": "a day the slate does not reach is NoSlateForDay",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-other-sport-is-joined",
  "file": "src/EflCensus.fs",
  "claim": "a Serie A programme with the same clubs counts as an EFL join",
  "find": "| Some g -> OtherSport g.Sport",
  "replace": "| Some g -> Joined g.Sport",
  "caughtBy": "is OtherSport, left alone",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-listings-counted-per-capture",
  "file": "src/EflCensus.fs",
  "claim": "the same fixture in every capture is counted again",
  "find": "listings |> List.distinct |> List.map (fun l -> { Listing = l; Outcome = classify games l })",
  "replace": "listings |> List.map (fun l -> { Listing = l; Outcome = classify games l })",
  "caughtBy": "is ONE listing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-one-name-names-the-wrong-club",
  "file": "src/EflCensus.fs",
  "claim": "the unknown name reported is the other club's",
  "find": "| true, false -> OneNameUnknown l.Away",
  "replace": "| true, false -> OneNameUnknown l.Home",
  "caughtBy": "is OneNameUnknown and names the listing's spelling",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-no-slate-needs-action",
  "file": "src/EflCensus.fs",
  "claim": "a day past the slate counts as needing action",
  "find": "| Joined _ | OtherSport _ | NoSlateForDay | BothKnownNotPaired | NeitherKnown -> false",
  "replace": "| NoSlateForDay -> true\n    | Joined _ | OtherSport _ | BothKnownNotPaired | NeitherKnown -> false",
  "caughtBy": "a day, an orientation or a name that disagrees needs action",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-rematch-is-a-reschedule",
  "file": "src/EflCensus.fs",
  "claim": "the same two clubs on another day count as a date that disagrees even where the slate does not reach the listing's day",
  "find": "let reaches = efl |> List.exists (fun g -> joins { l with Home = EflListings.canonicalClub g.Home; Away = EflListings.canonicalClub g.Away } g)",
  "replace": "let reaches = efl |> List.exists (fun g -> joins { l with Home = EflListings.canonicalClub g.Home; Away = EflListings.canonicalClub g.Away } g) || not (List.isEmpty samePair)",
  "caughtBy": "REAL (Walsall v Crawley Town",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-golazo-counted",
  "file": "src/EflCensus.fs",
  "claim": "Golazo's Roku and Pluto guides (every sport) count as clubs the listings name",
  "find": "|> List.filter (fun l -> l.Channel = EflListings.PARAMOUNT || l.Channel = EflListings.CBSSN)",
  "replace": "|> List.filter (fun _ -> true)",
  "caughtBy": "Golazo's guides carry every sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-not-on-relay-inverted",
  "file": "src/EflCensus.fs",
  "claim": "NotOnRelay lists the listed clubs the relay HAS",
  "find": "NotOnRelay = listed |> List.filter (fun c -> not (List.contains c relay))",
  "replace": "NotOnRelay = listed |> List.filter (fun c -> List.contains c relay)",
  "caughtBy": "a club a Paramount+ listing names and no EFL game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-never-listed-wrong-side",
  "file": "src/EflCensus.fs",
  "claim": "NeverListed is the listed clubs that are not on the relay, not the relay clubs nobody lists",
  "find": "NeverListed = relay |> List.filter (fun c -> not (List.contains c listed))",
  "replace": "NeverListed = listed |> List.filter (fun c -> not (List.contains c relay))",
  "caughtBy": "is NeverListed",
  "origin": "field-tonight"
 },
```

## Next (a second CC-CMD is not needed: it is the same one)

1. Push this, dispatch `efl-listings-join-census.yml`, read `outbox/efl-join-census-latest.json` and write the run doc with the real numbers (the COVERAGE block first).
2. Aliases the run names go to `EflListings.fs` with a suite row and a mutation entry each (plan step 4), then the one full mutation run (the scheduled reminder).
