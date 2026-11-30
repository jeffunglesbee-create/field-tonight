# Session 2026-11-30: Scout's Gate B built on stats.nba.com leagueLeaders (handoff section 4)

**The handoff's claims were re-measured, not trusted (Rule 72).** A runner read both calls (`scripts/nba-stats-milestone-probe.mjs`, `outbox/nba-stats-milestone-probe-latest.json`): season `2026-27` totals HTTP 200, 484 rows, the 28 headers listed; career (`Season=All+Time&ActiveFlag=Yes`) HTTP 200, 566 rows, no TEAM column; joined 484 of 484 on PLAYER_ID. Candidates: season Maxey 498/500, Tatum 480/500, Mitchell 477/500 (points); career eight, including Harden 8,992/9,000 assists (gap 8) and P.J. Washington 997/1,000 (gap 3). Identical to the handoff. The raw bodies were kept as real fixtures (`test/fixtures/nba-stats-leaders-*-20261130.json`; 30 teams, no null cell).

**Built (field-tonight only):** `src/Milestones.fs` (decode, both rules, team matching for the 30 teams, sentences); `Scout.gateMilestoneFor feed game` replaces the constant Unanswerable gate; `gatesWith`/`scoutVerdictWith`/`chooseScoutAtWith`/`chooseScoutWith` (and `DeepCuts.boardAtWith`/`boardWith`) take the feed, the old names delegate with `NotRead` so no existing row changed; `PickView.renderScoutPickWith`/`renderDeepCutsWith` take it; `Program.fs` pulls the two calls ONCE per slate load (only when the slate has an NBA game; a pinned capture says "not fetched on a pinned capture"), holds them in a signal, and the Scout and Deep Cuts effects redraw when it lands. The pull-only and poll governance checks still hold (6/6 and 20/20 claims).

**Named failure, never an empty list.** The BDL gate died as `200 {data: []}` read as "nobody near a milestone". Here an answer with no rows, a missing column, a body that does not decode, or a join that matches nobody is `Failed` with its reason; one scope failing makes the gate `Unanswerable` ("cannot say no"), not a NO. A non-NBA game gets a defined NO ("milestones are measured for NBA players only"). A game with no listed broadcast is still held back as `BroadcastUnknown` (the 2026-11-17 ruling is not overridden; a row says so). Every sentence carries `(NBA.com)` (ADR-003, which records the owner's accept-the-risk; no legal assessment is made here, Rule 45).

**THE THRESHOLDS ARE A PROPOSAL, NOT A RULING.** The owner ruled that BOTH scopes count. The career thresholds, 98.5% and per-stat gap caps (PTS 60, AST 18, REB 22) are the handoff's "e.g." values, and the season rule is the client's own 5%. They are constants in `Milestones.fs` (one place to change on a ruling).

**Verified (commands run):**
- Suite 575 -> 606 rows (31 new: decoding the REAL captures, the exact BDL-shaped refusal, the join, all 30 abbreviations present, the edges 475/474 and 985/984 in integer arithmetic, the season-of-a-date rule, the sentences, the gate in each state, the away side, the points cap).
- Render check 62 -> 64: Scout's Pick shows `James Harden is 8 assists from 9,000 career assists (NBA.com)` for a crafted Cavaliers v Hawks game when the leaders feed answers, and nothing invented when it cannot be read. Broken on purpose: dropping NBA.com from the sentence turned that check AND two F# rows red; never setting the fetched feed turned the page check red.
- 17 new mutation entries (table 284 -> 301) run locally: 14 CAUGHT, 3 SURVIVED (the points cap, a nickname-ending match, the away side). The three were gaps in my rows; each got a row and was run again: CAUGHT. Mutation record: NOT yet re-recorded on the runner for the 17 (the commit's trigger starts it).

**Not verified / not done:**
- The 2026-11-30 handoff's workstreams A-D (jubilant-bassoon: replacing BDL in the client, roster quality, recent form, injuries) are NOT touched; they are another repository's work.
- Gates C and D. Gate D has no World Cup fixtures to read this month; Gate C's inputs were not probed.
- The page against the REAL relay on the deployed site (the deployed probe has not been extended to Scout's Pick).
- Whether `stats.nba.com` answers reliably from the relay over time (one read on one day; the relay caches it for 15 minutes).

## Result (added after the runs)

- **Mutation run over the 301-entry table** (`mutation-run.yml`, commit `4226a46`): `ok: true`, **301 of 301 CAUGHT**, 0 missing, no build retried (`outbox/mutation-latest.json`). The 17 Gate B entries are in it. The gate's `mutation-record` row, red between `435679e` and this run, is green again (checked: 301 recorded ids against 301 in the table, 0 problems).
- **verify and deploy:** green on `4226a46`. The `verify` of `435679e` shows `cancelled`: the next push superseded it (concurrency), and `4226a46` contains that commit, so the later green run covers it. Not read: the live page's `version.txt` for this commit from the sandbox (the deploy job's own confirmation step passed).
- **A full gate run at HEAD** is triggered by this entry's commit (`outbox/.trigger-gate-run`), recorded in `outbox/confidence-latest.json`.
