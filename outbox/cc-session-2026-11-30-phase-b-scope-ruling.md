# Session 2026-11-30: Phase B scope ruling recorded; two premises refuted before building

Ruling and probes are in `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` section 3c. No src, scripts or site change.

Probed: the drawer contents and ids in `site/index.html`; `Scoreboard.timeWindowOf` (lines ~575-583); the view-mode code (`renderAltView`, ~1472-1520, and the mode list at 1545); `rg -i owl src/*.fs`.
Refuted: no Night Owl hour constant exists. Conflicting: `By Time` already is the chronological window view; `TV Guide` groups by network.
Open: what `By Window` should be (see the question put to the owner).

**Update:** the owner chose Option 1 (By Sport | By Window | By Network; labels only, no grouping change). Recorded in the CC-CMD section 3d. Still not building.

**Update 2:** owner clarification re-probed and confirmed (Editorial.fs:107-113, Scoreboard.fs:575-587, callers at Scoreboard.fs:1826 and AmbientView.fs:137; Editorial compiles before both). Recorded in CC-CMD 3e. Still not building.

**Update 3:** owner rulings for Phases A, C, D, E and the cross-phase rules recorded in CC-CMD 3f, with the checks run (ADR-002 Defense 4 present; Standings.fs present; espn-standings referenced for eng.1 only in Program.fs:29; My Slate persistence not read). Still not building.

**Update 4:** handoff reread end to end; findings in CC-CMD 3g. Main new fact: the matchup-splits stats have no live source (Gate C probe, 520 and 403), so that Phase E component is blocked pending an owner decision. Still not building.

**Update 5:** handoff addendum (section 7) verified against the repo and relay source; CC-CMD 3h. Relay deploy state of `/nhl-stats/team/summary` unverified (sandbox cannot reach the relay). Still not building.

**Update 6:** `c277cf5` reviewed (files, decoders, fixture sizes, verify and deploy success checked; suite and gate counts not independently re-run). CC-CMD 3j makes mutation entries for its four decoders a Phase E done condition.
