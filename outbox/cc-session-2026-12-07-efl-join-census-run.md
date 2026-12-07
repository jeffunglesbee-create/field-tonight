# 2026-12-07: the join census, run on a runner (CC-CMD-2026-12-01-efl-streaming-listings, plan steps 3 and 4)

BUILD-ON-A: the run of what `cc-session-2026-12-07-efl-join-census.md` built. Findings are also in the CC-CMD's "Status addendum 2026-12-07" (added there, not filed again).

## The runs

| run | commit | result |
|---|---|---|
| `efl-listings-join-census` 47782458812 | `bc92f73` | fetch success (28 of 28 days HTTP 200); census exit 1 by design: ONE listing needed action. Record `db531e1`. |
| `efl-listings-join-census` 47785765388 | `a08708c` | success; 0 need action. Record `652e626`: `outbox/efl-join-census-latest.json`, `-slates-manifest.json`, `-slates-efl.json`. |

The first run's one flag was a false alarm and a flaw in the classifier, found by reading the row: see "What the real run changed".

## COVERAGE (Rule 91: this is the denominator of every claim below)

- Captures: 8 (`field-laboratory/data/efl-listings/`, 2026-12-01 to 2026-12-06), 763 listings, **89 distinct** (the same fixture, day and outlet in several captures is one).
- The relay's slate (`GET /context/date/<day>`): 28 days, 2026-11-30 to 2026-12-27, every one HTTP 200 (`outbox/efl-join-census-slates-manifest.json`: requested 28, problems 0). 290 games, **38 EFL, on four days only**: 12-01: 23, 12-04: 1, 12-05: 13, 12-06: 1. None on 12-02, 12-03, or any day from 12-07 on.
- Per outlet (listings, distinct):

| outlet | joined | other | total |
|---|---|---|---|
| CBSSN | 2 | none | 2 |
| Golazo | 3 | 1 other-sport (Juventus v Udinese), 2 no-slate-for-day (Viking FK v Feyenoord, Napoli v Club Brugge, 12-08: UEFA, not EFL), 25 neither-known | 31 |
| Paramount+ | 10 | 46 no-slate-for-day (12-08 to 12-29) | 56 |

**0 listings need action.**

## What it says, and what it does not

- **Said:** every listing for a fixture the relay's slate reaches joins. The relay spells its Championship games `Boro v Derby`, `Wolves v Southampton` and `Burnley v Preston` (read from `outbox/efl-join-census-slates-efl.json`), so all three real Roku EFL fixtures, and the Paramount+ and CBS listings for them, join only through aliases: the table is exercised on real spellings, not only on ones written by hand.
- **Said:** none of the 25 Golazo `neither-known` listings is an EFL fixture (read row by row: Serie A, UEFA, Concacaf, NWSL, national teams). Roku and Pluto carry those on the Golazo channel; the overlay ignores them because no EFL game of those clubs exists.
- **Not said: that the 46 Paramount+ listings on 12-08 to 12-29 are clean.** They name fixtures the relay has not seeded yet (it seeds EFL games only a few days ahead), so they are UNJUDGED by the join. The club-name block below judges their NAMES without a day. A census run on a later day, when 12-08 and 12-09 (the midweek round) are on the slate, is the next check of the dates; this workflow is built to be re-dispatched (`workflow_dispatch`, or push `outbox/.trigger-efl-join-census`).
- **Plan step 4 (aliases): none named, none added.** The census names none; nothing was added to the table.

## The clubs, by name, apart from the days (a block added after the run; `EflCensus.clubs`, informational, not a gate)

Found by asking what the join cannot judge: the relay's 38 EFL games name **72 distinct clubs**, the whole pyramid, so a club's NAME can be judged without a day. Computed twice, by a throwaway script over the compiled `canonicalClub` (probe) and by `EflCensus.clubs` on the recorded slate; they agree.

- The relay's 72 spellings map to **72 distinct canonical names**: the alias table makes no two relay clubs one, and loses none. 45 of the 72 relay spellings are aliased (differ from their canonical name) (`Boro`, `Wolves`, `Preston`, `QPR`, ...).
- Paramount+ and CBSSN listings (the two outlets that list EFL fixtures only) name **40 clubs, and all 40 are clubs the relay has**: `NotOnRelay` is empty. No alias is missing for any club a listing names in these 8 captures.
- **32 relay clubs are never named by a listing in these captures** (Barnsley, Blackpool, Luton, Wigan, Rotherham, Tranmere, and 26 more; the list is `clubs.neverListed` in the record). For those the alias table is UNMEASURED: it holds an entry for the relay's spelling (`Luton` -> `Luton Town`), but whether a listing spells them the same way is not known until a listing names them. This is the honest bound on "the table is complete": 40 of 72 clubs measured, 32 not.

## What the real run changed

The first run flagged `Walsall v Crawley Town, 2026-12-15, Paramount+` as `DayOutside`. Probed (2026-12-07): the capture of 12-06 17:31Z lists it on Paramount+'s own list with `streamStart` 2026-12-15T19:05Z; the relay's slate holds Walsall v Crawley on 12-05 only (the league game, 15:00Z) and nothing after 12-06. The same home side ten days later cannot be a second league fixture, so it is a different competition (a cup tie is the likely reading; **the capture does not name the competition, so that is inference**). The classifier checked "same two clubs on another day" before "does the slate reach this day", which turns every rematch past the slate's reach into a false reschedule alarm. Fixed: the slate must reach the listing's day first (`a08708c`). A row built from this real case, with a counterexample; a mutant that restores the old order (`tonight-census-rematch-is-a-reschedule`) is CAUGHT only by that row.

## Rule 90 on the real data

A check that has only ever passed has proven nothing. On the run's recorded EFL slate (`--from-record`, no network): with the committed alias table, `NEEDS ACTION: 0`, exit 0. With `"Boro", "Middlesbrough"` deleted from `src/EflListings.fs` in place (rebuilt): `NEEDS ACTION: 2` (`Middlesbrough v Derby County, 2026-12-05` on Paramount+ and on Golazo, "name not in the alias table, or not on the slate: Middlesbrough"), exit 1. File restored and rebuilt: 0, exit 0; `git diff --stat src/EflListings.fs` empty.

## Premises, held or refuted (Rule 100)

| premise (from the build doc's NOT-verified list) | result |
|---|---|
| the workflow runs on a runner | held: two runs, both finished every step |
| the relay answers HTTP 200 for days three weeks ahead | held: 28 of 28 days, to 2026-12-27 |
| the relay's real EFL rows decode through `Desk.decodePayload` to `Sport.EFL*` | held: 38 EFL games counted by `EflListings.appliesTo` over the decoded rows |

## NOT verified

- The page in a browser (nothing the page runs changed).
- Whether `Paramount+` listings for 12-08 onward join: the relay does not hold those games yet.
- The competition of Walsall v Crawley on 12-15.

## Next

The scheduled reminder (2026-12-08 13:00 ET) re-dispatches this census once (the midweek round will be on the slate by then), adds whatever aliases it names, adds the nine STAGED mutation entries (2 in `cc-session-2026-12-07-efl-golazo-real-capture.md`, 7 in `cc-session-2026-12-07-efl-join-census.md`) and dispatches ONE full `mutation-run.yml`.
