# Session 2026-12-01: Phase C part 3, the command palette (Cmd/Ctrl-K)

Spec: CC-CMD 3f (owner, 2026-11-30): decoded games by team, sport, venue, network and `OTA`; the four lenses; live tennis draws; the Spoiler Shield. No brief or standings full-text.

## What changed
- `src/Finder.fs` (new, pure): `Finder.search query isFreeOta games draws shieldOn`. Every whitespace-separated word of the query must appear in an item's words (`heat ota` is the free Heat game; `ducks ota` is nothing). A game is searchable by home, away, league, sport label, venue and streams, and by `ota` / `free` / `antenna` when `Broadcast.resolveGame` says its best way to watch is free over the air (passed in as a predicate, so the module holds no viewer state). The four lenses are found by name and by key number, a live draw by tournament name, the shield as a settings row that says which way it will flip. Order means something: lenses, shield, draws, games by kickoff; at most 12 rows.
- `src/Program.fs`: `wireFinder` is the dialog only. Cmd/Ctrl-K opens from anywhere (even from a field) and toggles; the masthead button opens it; arrows move, Enter chooses, Escape and a click on the backdrop close, focus returns; choosing a game switches to the Board and jumps to its card, a lens switches lens, a draw opens in place, the shield row flips the shield. The digit keys are left alone while it is open. The games it offers are the slate that decoded (empty after a failed load: it cannot offer a game that is not there).
- `site/index.html`: `#cmd-modal` inside `<body>` (so the theme variables reach it, and `[hidden]` hides it), `#cmd-open` in the lens row.

## Verified
- Suite 736 -> 750 (14 Finder rows, each with a counterexample; two first had no teeth and were rewritten) and 8 mutation entries, run locally (result below).
- render-check 106 -> 122: closed on load; Cmd/Ctrl-K opens, focuses the box, lenses first; a sport lists only its games; `ota` lists the free-OTA games; a draw is found by tournament name; nothing matching says so; Escape closes; choosing a game, a lens, the shield; ArrowDown; digits type into the box without switching lens; the button and the backdrop; Meta-K toggles; it opens from inside a field; no page error. Broken on purpose in the built page: empty-state words changed (caught), Escape misspelled (caught), ArrowDown misspelled (caught), palette open on load and the open button's id mistyped (both crash the run with a click timeout, which is a red run but not a named failing check). One break, the backdrop handler, could not be applied to the minified bundle, so "a click on the backdrop closes it" is proved by the browser check alone, not by a mutation.

## Not verified / not done
- The row ranking when several games match is kickoff order only (no relevance score, by design: nothing here is a recommendation).
- The "Watchable on My TV" and "My Slate" scoreboard filter pills from the handoff, and the global My TV control, are NOT built yet (next in Phase C); the palette uses the viewer-independent free-OTA test (`Set.empty` services), so "OTA" means free over the air for everyone, which is also what the pill will mean.
- Mutation entries are not on a runner yet (end-of-phase run); `mutation-record` stays red until then (BELOW THE BAR BY DESIGN, precedent `4226a46`).

## Mutation result (8 entries, 537 -> 545)

First local run: 6 CAUGHT, 1 CAUGHT-WRONG-ROW (`any-word-matches` went red on the empty-query row, not the every-word row it names), 1 SURVIVED (`max-results-raised`: the truncation row compared against `Finder.MAX_RESULTS` itself, so mutating the constant moved both sides). Both rows rewritten (the every-word row now states the empty result for `ducks ota`; the truncation row states the literal 12); rerun of those two: both CAUGHT on their named rows. Anchors 545 of 545.

## Runner runs (end of the Phase C core)

`.trigger-mutation-run` (table 545) and `.trigger-gate-run` are committed with this note: the sharded run is the done condition for the Phase C mutation entries (lens 8, shield 4, finder 8), and `outbox/mutation-latest.json` with `ok: true` over 545 is how it is read. The 525-entry run's record (Phase A 507 is recorded; the 18 of Phase B and Gates C/D were in a run that had not finished when this was written) is superseded by this one, which covers them all.
