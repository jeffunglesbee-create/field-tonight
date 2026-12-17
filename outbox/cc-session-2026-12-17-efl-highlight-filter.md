# 2026-12-17: the EFL listings decoder no longer reads highlight shows as match airings

Owner approved the recommendations ("Recommendations approved", 2026-12-17) for `docs/CC-CMD-2026-12-13-efl-listings-highlight-show-filter.md`: D1 the decoder here, D2 a slot-length rule, D3 no rule for full-length replays.

## What was built (tasks 1 to 6)

1. **Pinned real rows.** `test/fixtures/efl-listings-2026-12-13-0041Z.json` and `-0209Z.json`, copied from field-laboratory `data/efl-listings/`; `cmp` of each against its source prints nothing. Accessors `Fixtures.eflListingsHighlights0041` and `0209`, and both in `Fixtures.paths`.
2. **Rows first, each with a counterexample** (`eflHighlightRows`, 8 rows, new group "EFL listings: a highlight show is not a match airing"): Arsenal v Real Madrid (60 and 15 minute shows only) is not a Golazo listing while Hibernian v Rangers (120 minutes) is; Wolves v Millwall (live) still is; 90 minutes listed, 89 not; 120 listed, 60 not; no readable `stop` is not a listing; an EFL pairing as a 15-minute Pluto highlight does not put the game on Golazo, as a 120-minute slot it does; `slotCounts` is (13, 3) on the 02:09Z capture and not on the 00:41Z one ((12, 3)); an unreadable snapshot counts (0, 0).
3. **The change** (`src/EflListings.fs`): `MIN_MATCH_MINUTES = 90.0`; `slotMinutes` from `start` and `stop`; `isMatchSlot` (at least 90, a slot whose length cannot be read is not); the Roku and Pluto loop in `decode` takes only match slots. Everything downstream (`channelsFor`, `withStreams`, the canonical-club table, the plus or minus one day window) is untouched.
4. **Rule 90, 7 mutation entries** (table 1201 to 1208; `--anchors`: 1208 of 1208 exactly once): filter removed, bound exclusive, bound 61, bound 121, an unreadable slot counted as a match, slot computed as start minus stop, the census count made 0. First run: all 7 CAUGHT-WRONG-ROW, because my `caughtBy` labels were not substrings of the failing row names (the suite did go red on every one). Labels corrected to the rows' own text; second run: **7 of 7 CAUGHT**, each on its named row, `restoredClean` true.
5. **The exclusion is visible.** `src/EflCensusMain.fs` prints under COVERAGE the Roku and Pluto rows with both teams across the captures and how many the decoder leaves out as not a match slot, and writes `teamedRows`, `leftOutNotAMatchSlot` and `minMatchMinutes` in its record. Computed by `EflListings.slotCounts`, which uses the decoder's own `programmes` reader and `isMatchSlot`. Over the 18 captures in field-laboratory at build time: 235 teamed rows counted, 38 left out (a row repeated in several captures counts in each).
6. **Gate and record.** Suite 1358 of 1358. Mutation record merged locally with `mutation-merge.mjs` (the base record plus the 7 new verdicts; owner ruling 2026-12-11: no runner record): `checked 1208 of 1208`, tally 1208 CAUGHT, `mutation-record-check` 0 problems.

## Three things the change broke, found by the checks and fixed

- Two existing suite rows described the old behaviour: "a Roku or Pluto programme for the fixture adds Golazo" used a synthetic row with no `stop` (given a 120-minute `stop`, as every real row has), and "the real capture's Golazo guides name 17 fixtures" now reads 15 (the 12-05 capture holds two "90 in 60" Concacaf W rows, 60 minutes, which are left out); its counterexample is the old 17.
- The browser check `a Golazo match is free and reaches Watch Free` failed (370 of 371): `scripts/render-check.mjs` mocks a Roku row with no `stop`. Given a 120-minute `stop`; 371 of 371.
- The gate run before that fix scored 93% (14 of 15, only `page-in-a-browser`); not committed on it.

## Not verified

The deployed page: no EFL game is on a slate today that a highlight show names, so there is no before-and-after on the page itself. The census re-run (task 7) is below once run.

## Task 7: the census re-run on the pushed filter

`efl-listings-join-census.yml` run 50161050974 on `1a51ded` (record `a4baf33`, step "Fail if the census did not pass" red because needsAction is not 0).

Coverage first: 22 captures, 129 distinct listings, 1807 across captures, 35 slate days; **Roku and Pluto rows with both teams across the captures: 235; left out as not a match slot (under 90 minutes): 38** (a row repeated in several captures counts in each).

**The filter's effect:** the Golazo `neither-known` set is 26. None of the 26 is a highlight show: the five Champions League highlight rows ("90 in 60", "UCL Extended Highlights") and every "90 in 60" Concacaf row are gone. (The earlier count was 37 on 16 captures; the two are not the same denominator, so the difference is not a measure of the filter.)

**needsAction is 3, none caused by the filter** (each is a row a match slot kept, or a row the filter does not touch):

1. **Crystal Palace v Sunderland, 2026-12-16, Golazo: `one-name-unknown`, name `Crystal Palace`.** An alias lead. The relay's slate holds the EFL Cup quarterfinal as "C Palace" v Sunderland at Selhurst Park (`outbox/efl-join-census-slates-efl.json`, day 2026-12-16); Roku and Pluto spell it "Crystal Palace" (real rows, capture 2026-12-16 19:11Z, 120 minutes). Fixed in this commit: `"C Palace", "Crystal Palace"` in the alias table (Rule 50, exact), a suite row with the counterexample "Palace" (1359 of 1359), 2 mutants CAUGHT (`tonight-efl-alias-c-palace-removed`, `-misspelt`), record 1210 of 1210.
2. **Walsall v Crawley Town, 2026-12-15, Paramount+: `day-outside`.** The relay's slate holds the same two clubs on 2026-12-05 only. Reported, no fix guessed: the listing may be a rescheduled fixture, another competition, or a game the relay does not hold. What changed since the 2026-12-08 run (where this was `no-slate-for-day`): the slate now has EFL games on 12-15 (5) and 12-16 (2), so the slate "reaches" the day, and the pair is not among them.
3. **Everton v Arsenal, 2026-12-11, Golazo: `one-name-unknown`, name `Arsenal`.** Not an EFL fixture: the Roku row is "Barclays WSL: Everton vs Arsenal" (competition "Barclays WSL", Goodison Park). It reads as one name unknown only because "Everton" is now on the slate through the EFL Cup (Fleetwood Town v Everton, 2026-12-17), so one of the two clubs is known. The census classifier judges by club names alone and does not read the row's competition. A decision for the owner (whether the census should exclude rows whose competition is not an EFL competition, which would be a change to the classifier and to the decoder's output); nothing changed.

The census stays red until items 2 and 3 are decided, by design.

## Owner rulings on the census's two open findings, 2026-12-17, and what was built

Owner: "walsall vs Crawley town was only 12-5, for WSL, don't skip but label differently".

1. **Walsall v Crawley Town (Paramount+, 2026-12-15) is a repeat airing.** The relay's slate holds that game once, 2026-12-05 at Bescot, final 0-2 (`outbox/efl-join-census-slates-efl.json`). New verdict `RepeatAiring <day played>` (label `repeat-airing`, not for action): the same two clubs, the same way round, on a day the slate holds with a final score, BEFORE the listing's day. A played game on a LATER day than the listing, or an unplayed game on another day, stays `DayOutside` (a date that disagrees). Direction and the score are both required, each with a mutant.
2. **Everton v Arsenal (Roku, "Barclays WSL") is labelled, not skipped.** `Listing` carries `Competition: string option` (Roku's and Pluto's `competition`; None for Paramount+, WST and CBS, which list EFL fixtures only). `EflListings.EFL_COMPETITIONS` is an exact registry of the spellings seen in the 22 captures: "Sky Bet Championship", "Carabao Cup", "EFL Cup" (no League One, League Two or Trophy match has been on Golazo, so none is invented). New verdict `OtherCompetition <name>` (label `other-competition`, not for action) for a listing that joins no EFL game and whose competition is any other name. A listing that joins an EFL game stays `Joined` whatever its competition: the page's join is by club and day, and the label only describes what joins nothing. The overlay itself is unchanged: no row is dropped.
3. **Limit, stated:** a League One or League Two listing under a spelling not in the registry would be labelled `other-competition` and not flagged. The census prints every other-competition name with its count (COVERAGE block), so a new EFL-looking name is visible there; nothing else catches it.

Built: `src/EflListings.fs` (`Listing.Competition`, `EFL_COMPETITIONS`, `Prog.Competition`), `src/EflCensus.fs` (the two verdicts, labels, describe, tally labels, precedence: Joined, then OtherSport, then OtherCompetition, then the day and name verdicts), `src/EflCensusMain.fs` (the other-competition names block), 8 suite rows (suite 1367 of 1367), 8 mutation entries, all 8 CAUGHT on their named rows; two older entries whose anchors my edits moved (`tonight-census-no-slate-needs-action`, `tonight-efl-highlight-filter-removed`) re-anchored (anchors 1218 of 1218).

Verification of this build: suite 1367 of 1367; the 8 new mutants CAUGHT on their named rows; the 26 older mutants on `EflListings.fs` and `EflCensus.fs` and my 9 earlier ones re-run against the new code (35 in one run): 34 CAUGHT and 1 CAUGHT-WRONG-ROW, `tonight-efl-golazo-pluto-dropped`, whose `caughtBy` still quoted the old wording of a row I had reworded ("17 fixtures with both teams", now "17 rows"); label corrected, re-run CAUGHT. Record merged locally without duplicate ids (owner ruling 2026-12-11): 1218 of 1218, all CAUGHT, `mutation-record-check` 0 problems. Gate 15 of 15. The census re-run on the pushed code is the next step; its numbers go below.


## Census on the pushed rulings (`b2f50db`)

`efl-listings-join-census.yml` run 50178637218: **success**, needsAction 0, problems none (the first census of this session to pass).

Coverage first: 22 captures, 140 distinct listings, 1807 across captures; Roku and Pluto rows with both teams 235, left out as not a match slot 38.

Tally over the 140 distinct listings, all outlets: joined 37, no-slate-for-day 53, other-competition 37, other-sport 10, both-known-not-paired 2, repeat-airing 1, and 0 each of day-outside, swapped, one-name-unknown, neither-known.

- **Walsall v Crawley Town (Paramount+, 2026-12-15): `repeat-airing`**, "the same fixture was played on 2026-12-05 (a final score on the slate)".
- **Crystal Palace v Sunderland (Golazo, 2026-12-16): joined** (the `C Palace` alias).
- **The 37 other-competition listings** are the former `neither-known` Golazo set (the highlight rows already gone) plus Everton v Arsenal; the 21 names with their counts are in the record's `otherCompetitions`: Serie A 4, "2026 CONCACAF W Championship" 3, Barclays WSL 3, Coppa Italia Frecciarossa 3, Women's World Cup Qualification UEFA 3, then 2s and 1s (UEFA Champions League 2, Liga BBVA MX 1, Scottish League Cup Soccer 1, FA Women's Super League 1, and others). **None is an EFL spelling**: nothing in the list names a League One, League Two or Trophy competition, so the limit stated above did not bite on these captures.
- Not changed by this run: `no-slate-for-day` 53 are listings past the slate's reach, `both-known-not-paired` 2 and `other-sport` 10 as before in kind.

Not verified: the deployed page against a real EFL game with a highlight show (none exists in the captures).
