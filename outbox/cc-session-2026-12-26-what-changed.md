# Session 2026-12-26: "What changed", the first real-game analysis on the page

The owner's GIO development plan (field-laboratory `docs/GIO-DEVELOPMENT-PLAN-2026-12-26.md`), execution order steps 4 and 5:
one real-game analysis, shown in a feature, with a paragraph written from the same evidence.

## Built
- `src/Intelligence.fs`, `src/DismissalSwing.fs`: copied byte for byte from field-laboratory (the finding record and the analysis).
- `src/MatchChange.fs`: turns the relay's shot and incident bodies for one match into the analysis input. The match carries its
  ESPN and BSD ids, joined by the archive row that holds both; the two teams carry their ESPN ids. It refuses, with the reason,
  when the shots are for another match, a team has no id, a goal has no running score, or the record has no full-time whistle.
- `src/SoccerMatch.fs`: decodes the period whistle, which the page dropped before.
- `src/DossierView.fs`: a "What changed" block in a finished match's Dossier, only when a side had a player sent off.
- `src/Program.fs`: keeps where and when each body was read, for the "read" time under the paragraph. A kept body without that
  record is read again.
- `test/fixtures/bsd-209689-shotmap.json`, `bsd-209689-incidents.json`: the relay's bytes for Chelsea 0-2 Aston Villa,
  2026-12-21. `context-2026-12-21-epl-subset.json`: that day's slate cut to the one match.
- `src/Suite.fs`: groups "Intelligence" and "Dismissal swing" (the laboratory's rows) and "What changed" (six rows on the real match).
- `scripts/mutations.mjs`: seventeen entries copied from the laboratory and five written here for `MatchChange.fs`.
- `scripts/render-check.mjs`: section BA.

## The paragraph the page shows
"The shooting swung to Chelsea once Aston Villa were a player down. Aston Villa had a player sent off in the 55th minute. Before
it Chelsea took 8 of the 15 shots. After it Chelsea took 11 of the 13 shots. Still possible: Chelsea were two goals behind and
chasing the game. Between the last goal and the card Chelsea took 3 of the 6 shots. Still possible: the changes Chelsea made in
the 62nd minute. Between the card and those changes no shot was taken."

Under it: "A reading of the record, not a measurement: 2 other explanations are still open." and the source with its read time.

## Where this stops short of the plan's end-to-end demonstration
- It does not read `/v2/gio`. GIO serves no shot or incident stream, so the analysis reads the relay's BSD routes directly.
- One match, one analysis. The method has not been run over a population of red cards.
- The player half is built in field-laboratory (`src/PlayerRun.fs`, commit `8265a8ac`) and is not on this page: a season takes
  two reads a match, and the relay has no route that serves a player's run.
- For most past matches the stored BSD copy stops before full time, so the block says it cannot read the effect. The relay's
  full-time finaliser that rewrites those copies is built locally and not deployed.

## Checked here
- Build: 0 F# warnings. Suite 1498 of 1498.
- `render-check.mjs`: 444 of 444, section BA's four included.
- Section BA broken four ways, each turning at least one check red: no call from the Dossier; the read time not kept; a yellow
  counted as a red; any whistle taken for full time. The first break also showed the reload check passing with no block drawn
  at all; it now requires the four lines, and was seen red on that break.
- Mutations: 25 run here (the 22 new ones and the three on `src/DossierView.fs`), 25 caught. The other 1,315 entries are carried
  over from the previous record and were not re-run. `mutation-record-check`: 1340 of 1340, no problem.
- Read on 2026-12-26: the relay's live routes for event 209689 answer the fixture's bytes exactly, with the full-time whistle.
- `confidence.mjs` with the sandbox's Chromium: 15 of 15 rows.
