# 2026-12-18: Field's Pick, Scout's Pick, Deep Cuts: a game in a higher tier is not in a lower one (field-tonight, Parts 1 and 2)

Executed from `docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md` (filed by another session; both copies were pushed on 2026-12-18, the first "Retry" found them). Owner's order, quoted in both: "the priority level is field, scout, deep, if a game is in a higher level, it can't be in a lower level." The owner said "yes to all, for all" and to start with one of the two files; this is the tonight file's Parts 1 and 2, which need nothing from the relay.

## Premises checked before building (Rule 100)

- The Field's Pick id and the slate's game id are the same id (`src/PickView.fs`: `games |> List.tryFind (fun g -> g.Id = board.Leader.GameId)`), so excluding by id is sound.
- Probe of the doc's claim "no exclusion exists": `Scout.chooseScoutAtWith` and `DeepCuts.boardAtWith` took no excluded set; `Program.fs` rendered the Scout and Deep Cuts panels before the Field's Pick fetch resolved. Confirmed.
- The doc's "every game is in exactly one window or named in NotPlaced" invariant (`DeepCuts.fs` header) would break if an excluded game were removed from placement; the exclusion is therefore applied to each window's CHOICE and the game keeps its window.

## Built

- `src/Scout.fs`: `chooseScoutExcludingAtWith (excluded) feeds now games seriesEntries` (an excluded game is not a candidate, and is not counted as finished or held); `chooseScoutAtWith` delegates with `Set.empty`; `chooseScoutExcludingWith` at the wall clock.
- `src/DeepCuts.fs`: `boardExcludingAtWith` (each window's choice leaves out the excluded ids; placement unchanged), `boardAtWith` delegates with `Set.empty`; `boardExcludingWith`.
- `src/PickView.fs`: `renderScoutPickWith` and `renderDeepCutsWith` take the excluded ids; the Deep Cuts line "Its own list: Field's Pick, Scout's Pick and Pick'em are unchanged." now says a game already chosen as Field's Pick or Scout's Pick is not repeated there.
- `src/Program.fs`: a signal `fieldPickId`, set when the Field's Pick route resolves (`Picked board` gives `board.Leader.GameId`; unavailable or no pick gives None). The Scout panel excludes it; the Deep Cuts effect chooses Scout's Pick the same way (same feeds, same exclusion) and excludes both ids. Until the route answers, or if it fails, nothing is excluded above Scout's Pick (the doc's "graceful degradation"); the panels redraw when it answers.

## Verified

- Suite 1372 of 1372 (5 new rows, each with a counterexample): Scout skips an excluded game and takes the next; excluding every qualifier is `NoneQualify`; `chooseScoutAtWith` keeps its meaning; a Deep Cuts window keeps all three games placed and chooses the next; the three tiers are disjoint (s1, s2, s3).
- Mutation (Rule 90): 5 new entries, 5 of 5 CAUGHT on their named rows (exclusion removed, inverted, `chooseScoutAtWith` excluding something, Deep Cuts ignoring the exclusion, Deep Cuts un-placing an excluded game); the one older entry that sits in the changed functions re-run CAUGHT. Record merged locally (owner ruling 2026-12-11): see the gate line below.
- Browser: `render-check` 372 of 372 on a fresh `public/` (`build-site.mjs` run after the Fable build: an earlier run of a stale `public/` showed the old Deep Cuts text and a false red). New check R: three crafted games in one window, Field's Pick = Reds v Phillies, Scout's Pick = Canucks @ Devils, Deep Cuts = Ducks v Sharks, none repeated. Broken on purpose (the Scout panel given `Set.empty`): R went red and was the only check that did; restored.
- Two page checks encoded the old overlap and were updated, not loosened: scenario Q (My services reaches the pick panels) gets a third crafted game so Deep Cuts still has a pick of its own; scenario AF (a streaming-only EFL game on its table stakes) now asserts the game is offered ONCE, in Scout's Pick, and not repeated in Deep Cuts.

## Not done, and why

- **Tonight Part 3** (read persisted `scout_pick` / `deep_cuts` from `/analytics/newspaper/{date}`) needs the relay to write them: the producer doc's Part 3. Held, below.
- **Tonight Section 4** (a `PickTier` chip on cards, Dossier, Briefs, Edition): not built in this commit; it is a separate concern (single-concern commits) and the owner's design for what the chip says is not in the doc beyond "a factual chip/label".
- **The relay CC-CMD** (`field-relay-nba/docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md`): not built. Its Part 3 computes `scout_pick` and `deep_cuts` in the relay by porting Scout's gates and Deep Cuts' windows to JavaScript and persists them. The relay's CLAUDE.md names Rule 47 (RELAY-IS-DUMB) "the single most important rule in this repo": the relay may not compute a value where receiving it answers "should I watch this game?" and may not store interest levels in any binding; a scout pick is exactly such a value. `runPhase9FieldPick` already runs in the relay (probed `src/analytics-engine.js:744`), and I found no written exemption for it in the relay's docs (grep of `CONTRACTS.md`, `HANDOFF.md`, the newspaper CC-CMD: none). Whether the owner has ruled that picks may live on the relay is not in the repo. It is the owner's to decide; see the chat report.

Gate on this commit: 15 of 15 (100%), `confidence.mjs` full mode with Chromium. Record: 1223 of 1223 CAUGHT, `mutation-record-check` 0 problems.
