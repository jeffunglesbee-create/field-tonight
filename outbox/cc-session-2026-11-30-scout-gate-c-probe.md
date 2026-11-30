# Session 2026-11-30: Scout's Gate C (a stat anomaly) probed before any code

**What the client's Gate C reads (`src/legacy/field.js`, read 2026-11-30):** `getStatOfDay(game, sport)` returns the candidate with the largest deviation and the gate fires at `deviation >= 0.25`. Its three families read **hardcoded tables, not feeds**: NHL `NHL_SPECIAL_TEAMS` (PP%/PK%/SAT%, a comment says "2026 playoffs", compared with `_NHL_AVGS` playoff averages) and `NHL_GOALIE_RATINGS`; NBA `NBA_TEAM_ANALYTICS` (DRTG/ORTG/pace, "2025-26 regular season", "Wave 1: hardcoded", written 2026-05-31); MLB `PARK_FACTORS` (static, a property of the park) plus umpire and probable-pitcher caches. So today's Gate C compares a 2026-27 game with 2025-26 and playoff numbers.

**Measured (Rule 73: 2026-11-30, a GitHub runner against the live relay, `scripts/gate-c-probe.mjs`, `outbox/gate-c-probe-latest.json`; one read each):**
| route | answer |
|---|---|
| `/nba-stats/leaguedashteamstats` full params, 2026-27 | HTTP **520** after 40.8 s (`nba-stats returned 520`) |
| the same, MINIMAL params | HTTP 520 after 41.2 s |
| the same, full params, 2025-26 | HTTP 520 after 40.8 s |
| `/nhl-stats/team/powerplay?...` | HTTP **403** `path not allowed`, `allowed: ["/shiftcharts"]` (145 ms) |
| `/nhl/v1/standings/now` | HTTP 200, 32 rows, 81 fields, **none** a special-teams or possession field |
For contrast the same relay answers `/nba-stats/leagueLeaders` in ~1.2 s (the Gate B probe), so the failure is specific to the `leaguedash*` family, not the relay or the host. That matches a 2026-11-30 handoff's claim that those endpoints time out from cloud hosts; here it is measured, three ways, rather than inherited.

**MLB, from this repo's own static table (`Scouting.parkFactors`, 30 parks):** only **Coors Field (+28)** reaches the client's 0.25 deviation through the park factor; 4 of 30 parks pass the 10% candidate floor. Umpire and probable-pitcher candidates need feeds that were not probed. MLB is in its offseason, so there is no game to exercise it on until spring.

**Conclusion: nothing was built.** There is no live source for NHL special teams (the relay refuses the path) or NBA team defensive rating (the relay route fails); the MLB park branch alone would fire for one ballpark and would make the gate a partial one that cannot say "no" for the other 29 parks' pitcher and umpire signals. A gate built on any of that would either read stale tables as if they were this season or state a "no" it cannot know. `Scout.gateStatAnomaly` stays `Unanswerable`, which is the true answer.

**Decisions that are the owner's (not made here):**
1. **NHL:** adding team special-teams paths (`/team/powerplay`, `/team/penaltykill`, `/team/shotshares`) to the relay's `/nhl-stats` allow-list is a change to field-relay-nba (its comment says new paths are a deliberate change, and that relay's own deploy gate is currently red at an unrelated check). Whether the data's use needs the Rule 45 review that `/nba-stats` had is a question for a human, not a legal call made here.
2. **NBA DRTG:** the handoff's option B (a daily snapshot built by a GitHub runner and published to R2) is new infrastructure; whether a runner can reach `leaguedashteamstats` directly was NOT tested (the probe went through the relay, which is a cloud host).
3. **MLB:** wait for the season, or accept a Coors-only gate.

**Not read:** a second reading for run-to-run variation (three reads of the same route all fail identically, but all within one minute); other NHL hosts and `club-stats` routes; the umpire and probable-pitcher feeds; Gate D.
