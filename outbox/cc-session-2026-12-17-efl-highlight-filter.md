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
