# Session 2026-12-01: a probe of the DEPLOYED slate (odds populated, Deep Cuts displayed)

Asked for the evening of 2026-12-01: odds present and Deep Cuts shown before kickoff. The sandbox cannot reach `*.workers.dev`, so `scripts/tonight-slate-probe.mjs` (workflow `tonight-slate-probe.yml`, dispatch only) loads the live page in Chromium on a runner and reads the relay's `/context/date/<today>` in the same minute: cards with an odds line vs relay rows with a price, Deep Cuts text and collapse state, the sport groups (any "unmodelled"), the EFL cards, the failure banner, page errors. Output `outbox/tonight-slate-probe-latest.json` and a Deep Cuts screenshot. Not verified by this commit: anything about the result (read it in the manifest).

## 2026-12-01 22:44Z read, and the probe's second reading

The probe after `3a1b833` (deploy 46748380851) ran when every EFL game was already Final. Finished games drop out of Scout's pick by the owner's ruling of 2026-11-15, so `2pm · 22 games · none qualifies` there is NOT evidence about Gate F either way. The probe now also records `siteVersion` (version.txt) and `englishTables` (status and bytes of each `espn-standings/soccer/eng.N` response the page made), so a run shows whether the live page read the tables. The real test is a run before a kickoff window: the next EFL slate (Wednesday 2026-12-02), before 2pm ET. Done condition: `deepCuts.text` names a Gate F reason for an English game in an upcoming window, with `englishTables` all 200.

## 2026-12-02 15:09Z read

Date 2026-12-02, siteVersion 4e8d86c, `eng.1` 200 (the only table this slate needs: 8 EPL games, no EFL). Deep Cuts 12pm 1 game, 2pm 4 games, 4pm 5 games: each `none of its N games qualifies` (the NoQualifiers wording, not the held-on-broadcast one). So Gate F did not qualify any of the 9 afternoon games. NOT yet explained: the probe did not record which games are in those windows or their outlets. The probe now also saves the page's English table bodies and the soccer cards' text, so the verdict can be recomputed offline against the same table.
