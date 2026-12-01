# Session 2026-12-01: Phase E part 2a, the Edition (Lens 2)

Spec: CC-CMD `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` 3f ruling 12 (lead-story order) and 13 (debrief Final-only, masked by the Shield); handoff 3.4.

## What changed

- **`src/Edition.fs` (new, pure).** `Filter` (Full, Lead & Picks, Desk & Night Owl, All Game Briefs, Post-Game Debriefs) with keys and labels; `shownSections`, `heroShown`; `chooseLead`; `phaseLabel`; the reader's order, sport list and sport filter. The lead is chosen by facts only: (1) a live game with a named late-game condition, (2) any live game, (3) an upcoming game, (4) the most recent final that has a debrief; inside a tier free over the air first, then a national network, then the earliest kickoff, then the game id (finals: latest finish first). No drama figure, win probability or rank is read (ADR-002). No qualifying game is no lead, nothing is invented.
- **`src/EditionView.fs` (new).** `#panel-edition` (heading "The Edition", five pills, the lead story with dateline, phase badge, stated reason, FREE OTA / Included badge, headline, status line, the brief as a dispatch, `Inspect Lead Game ⤢`), `#panel-briefs` (every game's brief, grouped by sport, sport pills, phase in each kicker, scoreline verdict, `Inspect ⤢`), `#panel-debriefs` (Final games only: the `AmnestyZone` witness `DebriefView.renderDebrief` already demands, opened, no prefix). The pills filter by an `ed-off` class, separate from the lens's own hiding.
- **`src/Program.fs`.** One Solid effect over the same live handles as the rail and the desk note (own root, disposed with the epoch); `panel-edition/briefs/debriefs` added to the failure-clear list.
- **`src/Lens.fs`, `site/index.html`.** Edition lens = edition, the three picks (now side by side in `.edition-picks`, one column under 900 px), desk note, briefs, debriefs. Georgia on the Edition's headings (the page had no serif until now: font-family is declared on those rules only, and is the system serif if Georgia is absent; availability on target devices not measured). Shield CSS: debriefs section gone, after-the-whistle brief text gone, the lead's status line (it carries the score) blurred.
- **Retired and absent, asserted in the browser:** "Tonight's Sports Front Page", any "Post-game debrief (Amnesty):" prefix, the diagnostic eyebrows ("J-Architecture", "Anchored"), model names. The check scans page chrome and debrief summaries, NOT the briefs' own prose (a brief may say "anchored": it did, in the real capture).

## Verified

- Suite 784 -> 800 (`The Edition` group, 16 rows, each with a counterexample): filter keys, per-filter sections, hero visibility, every lead tier and tie-break (including the id tie-break and the finals order), no lead with nothing to say, the reason, phase labels, reader order, filter, sport list.
- render-check 164 -> 175 (section AB): heading and pills; lead story fields and its badge equals the phase of the reason; the retired strings absent; the reader's briefs each labelled; three pills hide exactly the other sections (painted display); the reader's sport filter; at least two debriefs, each for a Final game; Inspect Lead Game opens the Dossier; Shield removes debriefs, after-the-whistle text and blurs the lead's status.
- **Rule 90, built page broken on purpose, each caught (8 of 8):** E1 `.ed-off` neutralised (3 filter checks), E2 shield no longer hides debriefs, E3 no blur, E4 a pill renamed, E5 the front-page title back (2 checks), E6 the phase word changed (first run NOT CAUGHT: the reader's briefs on the fixture are all Final, so only the hero badge shows "Upcoming"; the hero check was strengthened and the break re-run: caught), E7 Inspect hook removed, E8 shield no longer hides after-the-whistle text. Two other checks were wrong on first run and fixed: the section-order check counts `[data-stack]` sections only (the new sections are not, like the desk note), and the banned-word scan matched real brief prose.
- **Mutations: 14 added (574 -> 588)**, anchors 588 of 588 exactly once; local run on exactly those ids: **14 of 14 CAUGHT**, each on the named row.

## Not done, and why

- Tonight's Matchup Splits (part 2b): own task, decoders exist, no view. NOT BUILT, status table says so.
- Mutation-record: the table is 588 against a recorded 557, so the gate's `mutation-record` row is red until the single sharded run for Phase E is triggered (BELOW THE BAR BY DESIGN, precedent `4226a46`).
- The live site after deploy and phone viewports: not checked from this sandbox.
