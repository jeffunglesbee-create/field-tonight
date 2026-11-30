# Session 2026-11-30: Phase B scope ruling recorded; two premises refuted before building

Ruling and probes are in `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` section 3c. No src, scripts or site change.

Probed: the drawer contents and ids in `site/index.html`; `Scoreboard.timeWindowOf` (lines ~575-583); the view-mode code (`renderAltView`, ~1472-1520, and the mode list at 1545); `rg -i owl src/*.fs`.
Refuted: no Night Owl hour constant exists. Conflicting: `By Time` already is the chronological window view; `TV Guide` groups by network.
Open: what `By Window` should be (see the question put to the owner).

**Update:** the owner chose Option 1 (By Sport | By Window | By Network; labels only, no grouping change). Recorded in the CC-CMD section 3d. Still not building.

**Update 2:** owner clarification re-probed and confirmed (Editorial.fs:107-113, Scoreboard.fs:575-587, callers at Scoreboard.fs:1826 and AmbientView.fs:137; Editorial compiles before both). Recorded in CC-CMD 3e. Still not building.
