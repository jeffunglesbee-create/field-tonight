# Session 2026-12-03: the section-1 consumers, from the dossier prototype

Owner, 2026-12-03: "build the consumers in field-tonight from the dossier prototype". The spec is section 1 of the owner's Cross-Sport Stats & Dossier Plan (NFL, EPL, other soccer, CBB, CFB: season matchup, recent form and availability, recent head-to-head, and the surfaces Gate C, Gate F, Dossier, Stats tab, Standings, Cards). The guide is `docs/prototypes/field_tonight_desk_prototype.html` (the Standings table's `L5` form column, the Stats tab's per-game matchup rows, the Dossier's "Unavailable / Injury Watch" block) and `outbox/cc-session-2026-12-01-phase-d-dossier.md` (hide empty sub-blocks; a status per row).

## Premises, each with the one command that tried to refute it

| premise | command | result |
|---|---|---|
| the plan's section 1 ("Wired in `field-tonight` (Ready & Verified)") is on `main` | `ls src` and `grep -il 'nflverse\|fpl\|espn-summary' src/*.fs` | REFUTED for the consumers. No `Nfl`, `Fpl` or `EspnSummary` module exists; the only hits are comments in `Standings.fs` and `Forecast.fs` and the EPL forecast's FPL fixture read. It is a target, and the owner confirmed it ("build the consumers"). |
| CBB net rating and AP rank are already on the page | read `src/Cbb.fs` head | CONFIRMED: `Cbb.Overlay` carries conference, net rating, net rank and poll rank (CC-CMD-2026-12-02-cbb-client-step-2). The CBB slice adds only what is missing: offensive and defensive rating, PPG, vs Top 25, streak, seasonseries. |
| a game carries the id `/espn-summary` takes | `grep -n EspnEventId src/Desk.fs` | CONFIRMED: `Game.EspnEventId`, wire name `espn_event_id` (`Desk.fs:834`, `:1226`). A Dossier can pull its own game's summary. |
| the relay serves the routes the plan names | `espnSummaryAllowed` / `espnStandingsAllowed` / the `/nflverse/` handler in relay `src/index.js` | CONFIRMED by source: `/espn-summary/sports/<sport>/<league>/summary`, `/espn-standings/<sport>/<league>/standings`, `/nflverse/<file>` R2-first. The SHAPES are not yet probed; slice 0 does that. |

## Order of work

0. `scripts/capture-feeds.mjs` + `capture-feeds.yml` (dispatch only): every feed the consumers read, verbatim, with a shape manifest, on a runner (the sandbox cannot reach `*.workers.dev`). The decoders are written against these.
1. NFL: strict decoders for `team_epa.json`, `team_epa_recent.json`, `ngs-*.json`, `nfl-injuries.json`; Gate C EPA clash; Stats and Dossier rows.
2. ESPN summary on Dossier open: last 5, head-to-head, `seasonseries`; the Standings `L5` column.
3. FPL: squad xG, top threat and creator, availability; the other leagues' goals per game.
4. CBB and CFB.

Each slice is its own governed commit: decoder, view, suite rows, mutations, render-check, gate at 14 of 14.

## Slice 0: the capture (runner, `capture-feeds.yml` run 47203030698, commit `a848bb2`)

`scripts/capture-feeds.mjs` requested 46 routes: 41 answered 2xx, 5 did not. Everything the consumers read is committed verbatim under `outbox/captures/20261203T2106Z/` with a shape manifest. Rule 91 coverage, from the manifest: 566 slate rows over 2026-11-27..2026-12-06, 17 summaries across 10 sport labels, no player-level route requested. `AFLW`, `NBA`, `NHL`, `EFL League One` and `EFL League Two` have no league mapping in the script (the first three are out of scope; the two EFL divisions would be `eng.3` and `eng.4`, which the plan's Table Stakes row names and slice 3 must capture itself). The `context-*.json` files (about 2.7 MB) are noise and can be deleted.

What the probe refuted or measured:

| premise | what the capture says |
|---|---|
| `/espn-summary` serves every sport the plan lists | REFUTED for CFB and CBB: 5 of 5 requests answered 403 (29 bytes). The relay's `espnSummaryAllowed` pattern is `[a-z0-9.]+`, and `college-football` and `mens-college-basketball` have hyphens; `espnStandingsAllowed` allows them (`[a-z0-9.-]+`). The NFL and the nine soccer summaries answered 200 (138 to 579 KB each). The relay fix is one character class, but whether ESPN's CFB and CBB summaries carry `seasonseries` is NOT yet probed; slice 4 probes it on a runner before the relay changes. |
| the three nflverse team vocabularies agree | REFUTED: ESPN's standings say `LAR` and `WSH`; the team EPA files and injuries say `LA` and `WAS`; the NGS files say `LAR` and `WAS`. `Nfl.canonicalCode` maps all of them to ESPN's, and the decoders refuse a code that is none of the 32. |
| the per-slate standings feeds are small | REFUTED for CBB: `/espn-standings/basketball/mens-college-basketball/standings` is 6,138,720 bytes decoded (not written to the repo; 3 MB cap); CFB is 2,590,530; NFL 158,128; each soccer league 63 to 89 KB. A CBB pull on every slate needs a decision first. |
| the five NFL files are R2-served | CONFIRMED: `x-source: r2` on all eight `/nflverse/*` files, including `team_epa_recent.json` (11,433 bytes). |

## Slice 1a: the NFL's three Dossier blocks (Overview tab)

Built, all in the working tree of this commit:

- `src/Nfl.fs`: strict decoders for `team_epa.json`, `team_epa_recent.json`, `ngs-passing.json`, `ngs-rushing.json`, `ngs-receiving.json`. Each row is decoded under its own key, so a null in one of 32 clubs names the club (`$.data.ARI.offEpaPerPlay`; the stock `keyValuePairs` path dropped the key, which the first run of the null-refusal row showed). A club that is none of the 32, one club under two spellings, a row whose own `team` differs from its key, 31 clubs, a window that ends before it starts or covers no games, a null, a value that is not finite, a count that is not whole or is negative, and an empty player list are each a named `Error`. Each file is decoded on its own and fails on its own.
- `src/Splits.fs`: `nflSeasonFor` (EPA per play, defense EPA allowed, success rate, each with its rank of 32; defense ranks on the LOWEST allowed), `nflRecentFor` (the last four weeks beside the season, the builder's own delta, the window by weeks and games), `nflPlayersFor` (lead passer, rusher, receiver from Next Gen Stats; "not on the NGS list" for absence; a failed file named beside the rows that loaded; neither club on any list is a named `Cannot`, not an empty block).
- `src/DossierView.fs`, `src/Program.fs`: three blocks in the Overview; one pull of the five files per slate load, only when the slate holds an NFL game, all five in flight at once, no timer and no retry (ADR-002 Rule A: the next date navigation is a reader's action). A page pinned with `?data=` reads nothing and says so in every source.
- Real captures as fixtures: `test/fixtures/nfl-*-2026-12-03.json`, `standings-nfl-2026-12-03.json`, `context-2026-12-03-nfl-subset.json` (the capture's own Chiefs-at-Rams row, cut with `scripts/subset-fixture.mjs`).

Verified, with the command that shows it:

- Suite: 963 of 963 (`node build/VerifyMain.js`); the NFL group is 51 rows, each with a counterexample. Every pinned display string was read from the capture files by a one-off script, not through the decoder.
- Rule 90, suite: 40 mutation entries (`tonight-nfl-*`, `scripts/mutations.mjs`), anchors unique and applied (`node scripts/mutation-check.mjs --anchors`: 729 of 729). All 40 are CAUGHT, each on a named row, and the record covers 729 of 729. The first local run gave 38 CAUGHT and 2 CRASHED: the two `LA` alias mutations made `okOf`, a suite helper that threw on a failed decode, kill the whole suite instead of turning a row red. The helper is gone (a failed decode is now a red row), the 2 and the 9 others caught by the edited rows were run again, and all 11 are CAUGHT. The 29 not re-run were caught by rows this edit did not touch.
- Browser: `scripts/render-check.mjs` section AI, six checks over the mocked relay answered from the same captures: 248 of 248. Rule 90, browser: four breaks applied together (the season block not drawn; the pull made on every slate; one file asked for twice; the partial-failure line reworded) turned exactly the checks that name each red, and the sources were restored byte for byte (`md5sum -c`) before the clean re-run.
- One defect found by the checks while writing them, not by reading: the first suite row for a rank tie had a wrong expected value of mine (4 for a tied last place; the tie rule gives 3), caught because the row went red on the real function.

NOT verified: the deployed page (nothing is deployed from this commit; `tonight-deployed-probe.mjs` is the check that reads the live page), the live relay from this sandbox (it cannot reach `*.workers.dev`; the captures were taken on a runner), and a full 729-entry mutation run on a runner (the 689 older entries are the runner's verdicts of run 47195075596, which ran on `9f2b7d1` and was recorded by `6b15a26`; the 40 new ones were run in this container). A full runner run re-records all of them.

## Slice 1b: the NFL injury report (Lineups & Venue tab, "Unavailable / Injury Watch")

Probes first (each one command against `nfl-injuries.json`, the runner capture of 2026-12-03):

- "The latest week is the report's week" is refuted: the file is a season of rows with a different latest week per club (Chiefs 13, Rams 13, Ravens 12). `availabilityOf` takes the club's OWN maximum week and reads only the rows at that week.
- "A row on the report is an injury designation" is refuted: most rows carry no game designation (practice-only). The block lists Out, Doubtful and Questionable by name and cause, and counts the rest (`Others on the report`, "N, no game designation") instead of listing them.
- "Every status is Out, Doubtful or Questionable" is not assumed: an empty status is no designation, and any other status string fails the decode naming it.
- The real file has no Doubtful at any club's latest week and no designated row with an empty cause, so the rows for those two cases are exercised with hand-built reports, labelled so in the suite.

Built:

- `src/Nfl.fs`: `Designation`, `Listed`, `InjuryReport`, `injuriesFromString` (an empty report is `nfl-injuries has no players`), `Availability`, `availabilityOf`; `Sources.Injuries` and a sixth argument to `ofBodies`; `pinned` sets it.
- `src/Splits.fs`: `nflAvailabilityFor` builds the `Report`, `Out`, `Doubtful`, `Questionable` and `Others on the report` rows for the two clubs; a club that is not in the report is a named `Cannot`.
- `src/Dossier.fs`, `src/DossierView.fs`: `Facts.HasAvailability` makes the Lineups & Venue tab exist for an NFL game; the block sits between Lineups and Venue, as in the prototype.
- `src/Program.fs`: the injury file is the sixth of the NFL slate pull (still once per slate load, only when the slate has an NFL game, no timer, no retry).
- Fixture: `test/fixtures/nfl-injuries-2026-12-03.json` (the capture, 178,885 bytes, unedited).

Verified, with the command that shows it:

- Suite: 987 of 987 (`node build/VerifyMain.js`); the NFL group grew by 24 rows, each with a counterexample (a status outside the three, week 0, a blank name, an empty report, the club's earliest week, older rows kept, file order deciding, the designated count, each list reading the wrong designation, empty rows always drawn, no "none" row, week hidden, wrong "others" count, cause dropped, dangling separator, either club's names on the other side). Pinned values were read from the capture by a one-off script, not through the decoder: Chiefs week 13 (Out Jalen Royals, Jaylon Moore, Omarr Norman-Lott, Trey Smith; Questionable Joshua Ezeudu, Peter Woods; 7 others), Rams week 13 (Out Coleman Shelton; 9 others), Ravens week 12, an older Cardinals row (Blake Gillikin, week 6) that must not appear.
- Rule 90, suite: 23 new entries (`tonight-nfl-inj-*`) and 3 older ones re-anchored by the same edit. Anchors unique and applied (`node scripts/mutation-check.mjs --anchors`: 752 of 752). All 26 run locally and CAUGHT, each on a named row (`outbox/mutation-latest.json`: 752 of 752 CAUGHT, one row per id; `node scripts/mutation-record-check.mjs`: 0 problems).
- Browser: `scripts/render-check.mjs` section AI grew from 6 checks to 9 (the Lineups & Venue block with the real rows and source, six files each asked once, all-fail names the injury file too, the injury file failing alone leaves the other blocks drawn, and an NFL game with no venue keeps its tab): 251 of 251.
- Rule 90, browser: two breaks, one at a time, sources restored byte for byte (`md5sum -c`) and recompiled before each clean run. Pulling the wrong file for the injuries turned the injury-block check and the "six files asked once" check red (248 of 250). Setting `HasAvailability = false` did NOT turn anything red the first time (250 of 250): the Rams-Chiefs row has a venue, so the tab exists without the fact. That is a gap in the check, found by the break, not by reading. The check that closes it (the same game with its venue removed) was added and the break repeated: exactly that check went red (250 of 251), clean 251 of 251.
- One slip, caught at once: after the second break I restored the source but ran the browser check against the build of the break, which showed three red checks on clean source. `build-site.mjs` assembles from `build/`, so a restored source needs a recompile first (the same lesson as `CLAUDE.md`'s fifth instance).

NOT verified: the deployed page (nothing is deployed from this commit), the live relay (the captures were taken on a runner), a full 752-entry mutation run on a runner (the 26 new/re-anchored records were run in this container; a full runner run re-records all of them).

## Still to do in slice 1 (NFL)

1c NFL standings (seed, home, road, PF, PA, streak, from the ESPN capture already in `test/fixtures`) in the Standings tab and "In the standings"; 1d Gate C EPA clash in `Clash.fs` (needs games played from ESPN standings for the 10-game floor); 1e Stats-tab rows. Slices 2 to 4 are unchanged above.
