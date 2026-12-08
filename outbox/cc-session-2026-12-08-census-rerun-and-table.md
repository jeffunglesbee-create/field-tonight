# 2026-12-08: the census re-run, and the 20 staged mutation entries into the table

BUILD-ON-A: the work the 2026-12-08 13:00 ET reminder (`trig_019yw5CQJ1Ank66TCyBuYBQ4`) was set for, done early on the owner's word ("Can it be sooner than that?"); the reminder was DISABLED before starting so a second full mutation run could not fire. The full run's result is `cc-session-2026-12-08-mutation-run.md`.

## The census, re-run (efl-listings-join-census run 48081780734, success)

COVERAGE (Rule 91, first):
- Captures: 9 (the laboratory's `data/efl-listings/`, 2026-12-01 to 2026-12-08), 847 listings, **93 distinct**.
- The relay's slate: 29 days, every one HTTP 200. **56 EFL games**, on five days: 12-01: 23, 12-04: 1, 12-05: 13, 12-06: 1, **12-08: 18** (new: the midweek round is seeded; 12-09 is not).
- Per outlet: CBSSN joined 2 of 2; Golazo joined 3 of 35 (5 other-sport, 27 neither-known); Paramount+ joined **13** of 56 (was 10 of 56), 41 no-slate-for-day, 2 both-known-not-paired.
- **0 listings need action. No alias is named, none added.**

What the new data showed (probed, not assumed):
- The relay's club count went 72 -> 76: `Brentford U21`, `Chelsea U21`, `Newcastle U21`, `Nottm Forest U21`, the Premier League U21 sides in the 12-08 EFL Trophy ties (`Huddersfield v Newcastle U21`, `MK Dons v Chelsea U21`, `Oxford Utd v Brentford U21`, `Bradford v Nottm Forest U21`). No listing names them, so they are not alias gaps; they are in the 36 relay clubs no listing names. `clubs.notOnRelay` is still empty: every club a Paramount+ or CBSSN listing names is a club the relay has.
- The two new `both-known-not-paired` listings, `Lincoln City v Stoke City` and `Southampton v Burnley` (both 2026-12-09, Paramount+): both clubs are on the EFL slate and in no game together. The relay has not seeded 12-09. The census reads a listing as "the slate reaches its day" when an EFL game is within a day either side (12-08 here), so these land in the informational bucket and not in `no-slate-for-day`: a known looseness of the reach rule, not a miss.
- The 12-08 round joined: 3 more Paramount+ listings than on 12-07, which are the first joins on a day that was not seeded at the first run.

## The table

The 20 entries STAGED in `cc-session-2026-12-07-efl-golazo-real-capture.md` (2), `-efl-join-census.md` (10) and `-sport-aware-broadcast.md` (8) are in `scripts/mutations.mjs` after `tonight-efl-relay-outlets-dropped`, taken from those docs' JSON blocks by a script and not retyped. `node scripts/mutation-check.mjs --anchors`: `checked 1159 of 1159 anchors: 0 not exactly once` (1139 + 20); 1159 unique ids. Each was run locally on the final code when written (CAUGHT on the named row).

The gate's `mutation-record` row fails until the full `mutation-run.yml` lands its record (the record covers 1139): named in the commit, and the only row expected to fail.
