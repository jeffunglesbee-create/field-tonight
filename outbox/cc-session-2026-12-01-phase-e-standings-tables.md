# Session 2026-12-01: Phase E part 1, the standings switcher in Lens 3

Spec: handoff 3.5, CC-CMD 3f/3i/3j (owner, 2026-11-30): a league table switcher over REAL decoded feeds only, no placeholder tabs, the one cutline the owner stated, `Tonight ⤢` pills that open the Dossier, and mutation entries for the four standings decoders added in `c277cf5` as a Phase E done condition.

## What was built
- `src/Tables.fs` (new, pure): five leagues with a decoded source and strict decoder (NBA, NHL, MLS, Premier League, UEFA league phase), the relay route for each, and a builder per league from the already-decoded rows into sections (heading, columns, ranked rows). A row carries `Tonight`: the slate game its team is in, only when exactly ONE game of THAT league names it (a pill that opened one of two games would be a guess). `defaultLeague`: the first league in tab order with a game on the slate, else the first.
- `src/TablesView.fs` (new): the tabs and the table. The default tab's table is read at slate load; the others when pressed; once per slate, never on a timer. A loading table says it is being read; a table that did not load says why in the decoder's or the network's own words (`role="status"`) and nothing is drawn in its place; a decoded one is drawn with tabular numerals. A wide table scrolls inside itself (found at 320 px: it made the page 6 px wider).
- `Lens.fs`, `site/index.html`, `Program.fs`: a new section `#panel-tables` in the Pick'em & Intel lens before Stats; cleared with the other panels on a failed slate; a pinned capture reads nothing and says so.
- **Cutlines:** only the UEFA one (after ranks 8 and 24), as the owner stated it. The NBA play-in, the NHL wildcard and MLS playoff places are NOT drawn: no feed carries them and no ruling supplies them (a line the page asserts and no source supplies is what this project refuses). Said in the module header.

## Verified
- Suite 769 -> 782 -> 783: real-capture rows for every league's section and row counts (NBA 2 x 15 by seed, NHL 32 ordered by points, MLS 30 ranked within conference, UEFA 36 with `[8; 24]` and no other league with a line, EPL 20), a body that does not decode is an Error with the decoder's reason, an NHL body does not decode as the NBA's, the pill rules (whole-word match, league-scoped, never for a team two games name), `defaultLeague`, a signed goal-difference column.
- render-check 153 -> 164: the five tabs and the NBA default; two conferences of 15 and no cutline; four Tonight pills on the 2026-10-10 slate and a pill opens that game's Dossier; the NHL (32), UEFA (36 with exactly two dashed rows, at ranks 8 and 24), MLS (30) and Premier League (20) tabs each from its own route; nothing says "check back later"; a failed read says so and draws nothing. Broken on purpose in the source and rebuilt: UEFA cutlines removed, the pill wired to nothing, a failed read drawn as an empty table, the UEFA tab pointed at the wrong route, the table's scroll container removed (the 320 px check), the default tab fixed to UEFA: **all six caught**.
- Mutation entries: 17 added (8 for `Tables.fs`, 9 for the standings decoders' strictness: an empty table and a duplicate team accepted for NBA, NHL, the NHL summary and MLS, and a missing stat read as zero in the original decoder). Local result below.

## Not done / not verified
- The NBA standings route is read twice per slate (once for Scout's Gate C, once for this tab): the two readers do not share a cache. Harmless to correctness, a wasted request.
- `L5` form badges and the `Tonight` pill's styling were not given a rendered contrast check beyond the page-wide text-contrast scan.
- Phase E parts still open: the Edition (lead story hero, three-column picks, Desk & Night Owl split, continuous brief reader, section filter pills) and the matchup splits (NHL PP%/PK% and NBA PPG from decoded feeds).

## Mutation result (17 entries, 557 -> 574)

Local run: 16 CAUGHT, 1 SURVIVED. The survivor, `tonight-standings-mls-empty-accepted`, was a real gap: the `c277cf5` rows covered an MLS table with a missing stat and with duplicate names, but not an MLS table with NO entries (the NBA, NHL and NHL-summary decoders each had one). A row was added ("MLS standings refuses a table with no entries"); the entry re-ran CAUGHT. Suite 784/784. This closes the Phase E done condition that the four `c277cf5` decoders have mutation entries caught (CC-CMD 3j): NBA, NHL, NHL summary and MLS each have empty-accepted and duplicates-accepted entries, plus a missing-stat entry on the original decoder; the sharded run records them.

## Phase D's run, read

The Phase D sharded run (46563944990, table 557) finished `success`: `outbox/mutation-latest.json` on `main` has 557 recorded, all CAUGHT, `ok: true` (started 02:49Z, finished about 03:30Z: 41 minutes, a little over the estimate of 35-40). Phase D is therefore fully recorded; this commit's 17 new entries wait for Phase E's end-of-phase run (BELOW THE BAR BY DESIGN until then, precedent `4226a46`).
