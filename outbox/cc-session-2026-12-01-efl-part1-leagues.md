# Session 2026-12-01: EFL part 1, the three leagues modelled (CC-CMD-2026-12-01-efl-streaming-listings, Part 1)

Spec: `docs/CC-CMD-2026-12-01-efl-streaming-listings.md` Part 1; port of field-laboratory `5f881151`.

- `Desk.fs`: `EFLChampionship`, `EFLLeagueOne`, `EFLLeagueTwo` in `Sport`, `allSports`, `sportMeta` (home first, `v`, football, modelled) and `sportOfString` (the relay's labels verbatim). `LiveScore.liveSportKey`: `eflchamp`, `eflone`, `efltwo` (V2_LEAGUES keys; each answered 200 on the deployed relay 2026-12-01 per the lab's note, NOT re-probed here).
- `Scout.gateTournamentStakes` (exhaustive; the compiler named it): the three leagues are regular-season league fixtures, like the Premier League: Gate D answers no. `DeepCuts` comment: the three leagues are no longer in the "unmodelled" list; a game of theirs is now PLACED in a window instead of counted "not placed: unmodelled sport".
- **`TeamColours`: not 447 copied rows.** `registryOf` maps the three league labels to the rows filed under "EFL Cup" (one club registry: the same clubs, and a club's colours do not change with the competition it plays tonight). Any other league reads its own rows; a spelling absent from the registry is still no colour. Considered and rejected: copying the 149 rows three times (it would assert that Arsenal plays in the Championship), and hand-listing each league's 24 clubs (the lab's captures name 24 Championship clubs but only 9 and 7 of the League One and Two ones; the rest would have been recalled, not read).

## Verified
- Suite 830 -> 838 (`EFL leagues`, 8 rows, each with a counterexample). render-check 215 -> 218 (section AF: the three groups are not flagged unmodelled; "MK Dons v Notts County", not `vs`; the cards are tinted). One check first failed because Swansea City v Cardiff City did not tint: both clubs resolve, and `Palette.choosePair` correctly refuses a pair it cannot tell apart on both themes (the fixture pair was changed; the refusal is the palette's documented behaviour, not a defect).
- Rule 90: two source breaks caught in the browser (League One unrecognised; the registry mapping gone). 7 mutation entries, 7 of 7 CAUGHT locally.

## Not done in this commit
Parts 2-4 (Golazo, the pure listings overlay, the wiring) follow in their own commits; the Golazo title-format fixture waits for the 2026-12-03/05 captures, as the CC-CMD says.
