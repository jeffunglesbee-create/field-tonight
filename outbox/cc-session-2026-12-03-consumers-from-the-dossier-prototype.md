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

## Slice 1c: NFL standings (the Standings tab and the Dossier's "In the standings")

Probes first (each one command against `standings-nfl-2026-12-03.json`, the runner capture, read by a one-off script and not through the decoder):

- "The feed is one table" is refuted: two conferences of 16 (`children[0]` AFC, `children[1]` NFC), each seeded 1 to 16 and unique within the conference. Rank is the seed within the conference, and the decoder refuses a conference whose seeds are not exactly 1 to its size.
- "A club's record is wins-losses" is refuted: the Giants are 7-3-1 and the Commanders 5-5-1, and ESPN's own home and road text carries the tie ("3-1-1"). Games played is wins + losses + ties (11 for both), which is what Gate C's games-played floor (1d) will read.
- "The point difference is points for minus points against" held for all 32 clubs and `streak` text agreed with its signed value for all 32; neither is enforced by the decoder (the feed's own `pointDifferential` and `streak` text are shown), only pinned in rows.
- The stats `Home` and `Road` are named with a capital letter (their `type` is lower case): the decoder reads the name, and a feed that names it `home` is a named refusal, not an empty cell.
- The club is read by `shortDisplayName` ("Rams", "Chiefs"), which is what the slate says; the 32 are unique and none is a whole-word suffix of another, so `Tables.teamMatches` places each without a guess.
- NOT probed: what the route serves without its query parameters. The capture was taken with them and the page asks the same route, so the route carries them and a browser check asks for them.

Built:

- `src/Standings.fs`: `NflRow` and `nflFromString`. Refused by name: a stat that is missing, blank or not whole, a count below zero, no entries, one club under two rows, a table that is not 32 clubs, and a conference whose seeds are not 1 to its size.
- `src/Tables.fs`: `Nfl` is a sixth league, after the NHL and before MLS (the US leagues together; the owner's 2026-11-30 order for the other five is unchanged), with the route including the capture's query parameters, `ofNfl` (record shown with the tie only when there is one, ESPN's own text for percentage, home, road and streak, signed difference) and no cutline (the seven playoff places are not in the feed and were not ruled).
- `src/Splits.fs`: the block's labels for the new columns (`Win pct`, `Home`, `Road`, `Points for`, `Points against`, `Point diff`, and `W-L-T` as `Record`). `standingsFor` needed no new case: it finds the league by sport, so NFL games get "In the standings" from the same decoded table as the tab.
- `src/Program.fs`: `Tables.Nfl` joins the Dossier's pull of the tables of leagues that have a game on the slate. The tab and the Dossier share the memoised request: one request per table per slate.

Verified, with the command that shows it:

- Suite: 1020 of 1020 (`node build/VerifyMain.js`); 33 new rows in the group "NFL standings", each with a counterexample. One row had no teeth when first written (both inputs held, `NO TEETH`, found by the harness's own guard, not by reading) and was given a real counterexample.
- Rule 90, suite: 24 new entries (`tonight-nfl-std-*`) and 1 re-anchored (`tonight-tables-nba-sorted-backwards`, whose find string the NFL builder now repeats). Anchors unique and applied (`node scripts/mutation-check.mjs --anchors`: 776 of 776). First local run: 22 CAUGHT and 3 CRASHED. The 3 crashes were my own helper, `sections ()`, which called `failwith` when a mutation made the real capture stop decoding, so the suite died instead of a row going red: the same defect recorded under 1a ("never use a throwing helper in suite rows") and repeated here. The helper now returns no sections; the 3 were run again and are CAUGHT. Record `outbox/mutation-latest.json`: 776 of 776 CAUGHT, one row per id (`node scripts/mutation-record-check.mjs`: 0 problems).
- Browser: `scripts/render-check.mjs` 260 of 260 (9 new checks: the NFL tab on a slate with no NFL game, the Dossier block with real rows and source, the route and its query parameters asked once, no request on a slate with no NFL game, the Standings tab opening on the NFL with headings, columns, 16 rows a conference, no cutline and a pill on exactly the two clubs playing, the seed-1 rows and the Giants' tie, one request for tab and Dossier together, and both failure surfaces named).
- Rule 90, browser: two breaks, one at a time, sources restored byte for byte (`md5sum -c`) and recompiled before each clean run. Dropping `Tables.Nfl` from the Dossier's pull turned the Dossier block check and the "one request" check red (258 of 260); removing `sort=playoffseed:asc` from the route turned the query-parameter check red (259 of 260).

NOT verified: the deployed page (nothing is deployed from this commit); the live relay (the capture was taken on a runner); what the route returns without its query parameters; a full 776-entry mutation run on a runner (the 25 new/re-anchored records were run in this container).

## Slice 1d: Gate C for the NFL (offense EPA per play against the other club's defense EPA allowed)

Probes first (each a one-off script over the raw capture files, not through the decoder; `clash-probe` re-implemented the rule independently of `Clash.fs`):

- "Rank 1 on defense is the highest value" is refuted by direction: the defense's measure is the EPA it ALLOWS per play, so rank 1 is the LOWEST value (the direction `Splits.nflSeasonFor` already ranks it). The shared `direction` helper is called with `attackHigher = true`, `defenceHigher = false`; ties share a rank (the strictly better are counted).
- "The two feeds name clubs the same way" is refuted: ESPN's standings say LAR and WSH, the EPA file LA and WAS. Both are joined on `Nfl.canonicalCode`; a standings abbreviation that is none of the 32, two standings rows for one club, a club missing from either table are each a named `Cannot`, never a row of zeros.
- Games played comes from the typed standings row (wins + losses + ties, 1c), not parsed from table text.
- All 32 clubs have played 11 or 12 games in the capture, so on the real data the 10-game floor and the outlier guard never engage. They are tested on edited records only (see NOT verified).
- Expected values for the suite rows, from that script: Chiefs at Rams is the Chiefs' #5 offense (+0.115) against the Rams' #2 defense (-0.079); Cowboys v Cardinals the Cowboys' #3 (+0.143) against the Cardinals' #30 (+0.107); Cowboys v Chiefs qualifies in both directions and strength against strength is reported (Cowboys #3 against the Chiefs' #3 defense, -0.078); Cowboys v Lions qualifies in both as strength against weakness and the lower rank sum is reported (Cowboys #3 against the Lions' #28); Cardinals v Chargers has no clash.
- A premise found only by the first browser run: the capture's one game is on Prime Video, a NATIONAL outlet, so Gate 0 vetoes it before any other gate is read (`verdictOf`; Prime Video is in the national list, MSG in the local one). My first browser check left it national, the panel was empty, the positive check failed, and the two failure checks passed for the wrong reason (an empty panel). The checks now craft the game onto a local outlet, as the NBA and NHL Scout checks do, and a fifth check pins that the real national game is still not picked.

Built:

- `src/Clash.fs`: `NflFeed` (`NflNotRead` | `NflAnswered of EPA table * standings table`), `tableOf`, `nflTeams` (the join), `nflClash`, `nflClashFor`. The copy is `<club>'s #5 offense (+0.115 EPA/play) against <club>'s #2 defense (-0.079 EPA/play allowed) (nflverse)`; the no-clash line names nflverse. `NflNotRead` and every failed input is `Cannot` with its reason (EPA, standings, or both), never a no.
- `src/Scout.fs`: `gateClashFor feed nfl game` dispatches an NFL game to `Clash.nflClashFor` and every other sport to `Clash.clashFor`; `Feeds` gained `NflClash` (`noFeeds` reads `NflNotRead`).
- `src/Program.fs`: a signal for the typed NFL standings, set in the Dossier-table loop from the SAME memoised body the Standings tab and the Dossier read; `nflClashFeed ()` is `NflAnswered` only once the nflverse files and the standings have both landed. No new request: the EPA file and the standings are each asked once per slate, only when the slate has an NFL game.

Verified, with the command that shows it:

- Suite: 1046 of 1046 (`node build/VerifyMain.js`); 26 new rows, each with a counterexample (the rows for the games floor break both sides of its `and`, and the two `tableOf` branches each have their own row because a single negative counterexample let a mutant through).
- Rule 90, suite: 24 new entries (`tonight-nfl-clash-*`) and 1 re-anchored (`tonight-clash-one-direction-only`, whose anchor ended at a string the NFL clash now repeats). Anchors 800 of 800 unique and applied (`node scripts/mutation-check.mjs --anchors`; the first anchor run, before I re-anchored, found the one that was no longer unique). All 25 CAUGHT, none CRASHED. A run of the 25th was killed by a worker restart before it applied anything (exit 137); the engine's backup was byte-identical to `src/Clash.fs`, anchors and suite were clean, and it was run again. Record `outbox/mutation-latest.json`: 800 of 800 CAUGHT, one row per id (`node scripts/mutation-record-check.mjs`: 0 problems).
- Browser: `scripts/render-check.mjs` 265 of 265 (5 new checks: the clash text in Scout's Pick on the real captures, the EPA file and the standings each asked once, Gate 0 still vetoing the national game, no clash when the EPA file fails, no clash when the standings fail).
- Rule 90, browser: two breaks, one at a time, `src/Program.fs` restored byte for byte after each (same md5, `cmp` clean) and recompiled before each run. Dropping the `setNflStandings` call turned the Scout check red (264 of 265); passing `NflClash = Clash.NflNotRead` into the feeds turned the same check red (264 of 265). Both breaks land on the one check that has a positive clash; the two failure checks are meaningful only because the same crafted game IS picked when the feeds answer.

NOT verified: the deployed page (nothing is deployed from this commit); the live relay (the captures were taken on a runner); the 10-game floor and the outlier guard against real early-season data (all 32 clubs have 11 or 12 games in the capture, so those branches ran on edited records only); a full 800-entry mutation run on a runner (the 25 new and re-anchored records were run in this container).

## Slice 1e: the NFL rows on the Stats tab's scouting card

Probes first (one-off scripts over the raw captures and over the compiled suite, not by reading):

- "The Stats card can be built from the Dossier's rows" is refuted by compile order: `Stats.fs` compiles BEFORE `Splits.fs`, so the card's NFL code cannot live next to the NBA/NHL rows. It lives in `StatsView.fs`, which compiles after `Splits`. `reportWith` is the one place that joins them.
- "Every standings column belongs on a card" is refuted by the card's own shape: Win pct and Point diff are derivable from Record and Points for/against, so the card keeps seven of the nine (`standingsKept`: Table, Record, Home, Road, Points for, Points against, Streak). The Dossier keeps all nine.
- "The card names the home club first, like the Dossier's columns" is refuted by `Desk.presentByMatchup`: NFL is away-at-home, so the card names the VISITOR first (`Chiefs: ... | Rams: ...`) while the Dossier columns are Rams then Chiefs. Each figure stays with its own club in both.
- "A failed feed can simply draw no row" is refuted by the rule this repo already follows (no silent absence): each failed feed is a `st-card__note` saying `Unavailable: <feed> (<reason>)`, and the rows of the feeds that did answer still draw.
- The card existed before the feeds landed, so a card drawn once would stay empty. `onStatsSync` re-renders the Stats tab after the nflverse files land and after the NFL table lands; the feeds are the SAME memoised pulls the Dossier, Scout and the Standings tab use, so no request is added.

Built:

- `src/Stats.fs`: a `MatchupRow of label * text * source` case with its label (upper case), value, source and `sourceTag` (the publisher's first word without a trailing comma).
- `src/Splits.fs`: `nflInjuryCountsFor` (one `Injuries` row: `4 out · 0 doubtful · 2 questionable (week 13)` per club, credited `nflverse injury reports, updated <day>`); names stay in the Dossier.
- `src/StatsView.fs`: `Matchup` (the NFL feed and the standings reader), `matchupRows`, `nflMatchup`, `reportWith`, `renderWithStates`; each row draws a `st-row__source` tag whose title is the full source text; notes draw as `st-card__note`.
- `src/Program.fs`: `onStatsSync`, called from the two places the NFL feeds land, cleared when a slate fails.
- `site/index.html`: the two small CSS rules.

Pull-only, commodity statistics only (EPA, success rate, Next Gen Stats, records, injury counts): nothing here ranks games or advises a viewer what to watch.

Verified, with the command that shows it:

- Suite: 1063 of 1063 (`node build/VerifyMain.js`); 17 new rows (`nflStatsRows`), each with a counterexample. The card's literal values are the Dossier's own from the captures (Chiefs +0.115 (#5) | Rams +0.075 (#8) on offense; Chiefs 4 out, 0 doubtful, 2 questionable and Rams 1 out in week 13; the seven kept standings rows).
- Rule 90, suite: 23 new entries (`tonight-nfl-stats-*`) and 2 re-anchored (`tonight-nfl-inj-splits-missing-home-names-away`, `tonight-nfl-inj-splits-missing-away-names-home`: their one-line anchor is repeated by the new injury-count function, found by `--anchors`, extended with the preceding lines of `nflAvailabilityFor`). Anchors 823 of 823 unique and applied. All 25 CAUGHT, none CRASHED, no mutation left applied (`.mutation-state/active.json` absent after the run). Record `outbox/mutation-latest.json`: 823 of 823 CAUGHT, one row per id (`node scripts/mutation-record-check.mjs`: 0 problems).
- Browser: `scripts/render-check.mjs` 273 of 273 (8 new checks: the fourteen rows in order with the four older rows (venue, market, broadcast, tilt) still ahead of them; each row's publisher tag and full source title; each file and the table asked once; every nflverse file failing; the table failing; one Next Gen Stats file failing; the table arriving after the files; a slate with no NFL game).
- A premise the first browser run refuted: my checks assumed the card held only the matchup rows. It also holds VENUE, MARKET, BROADCAST and TILT above them (the product was right, the expectation was wrong), so the checks take the rows with a publisher tag as the matchup rows and pin the four older labels separately.
- Rule 90, browser: three breaks of `src/Program.fs`, one at a time, restored byte for byte after each (`cmp` against the saved copy, same md5 `febe0218…`) and recompiled before each run. Dropping the redraw after the nflverse files land: 268 of 272, four checks red. Passing `Nfl.NotRead` into the card's matchup: 268 of 272, the same four red. Dropping the redraw after the NFL table lands: 272 of 272, SURVIVED. Cause: in the mock the table lands before the files, so the files' own redraw covers the standings and the standings redraw is never what shows them. Fix: `mockRelay`'s `tableDelay` now also delays the NFL table, and a new check draws the card with the table landing 2.5 s after the files. With the redraw dropped that check alone goes red (272 of 273); on the real tree 273 of 273.

NOT verified: the deployed page (nothing is deployed from this commit until CI deploys it); the live relay (the captures were taken on a runner); the card's behaviour on a phone viewport (the card is checked at 1000 px); a full 823-entry mutation run on a runner (the 25 new and re-anchored records were run in this container).

## Slice 2: ESPN match summary on Dossier open (probes, 2026-12-04)

Probes first, each a one-off script over the 12 captured summaries (`outbox/captures/20261203T2106Z/summary-*.json`), not through a decoder:

| premise | command | result |
|---|---|---|
| a game's `score` ("2-0") is that club's score first | derived each club's result from `homeTeamId`, `awayTeamId`, `homeTeamScore`, `awayTeamScore` over all 100 recent games | REFUTED. `score` is the WINNER'S score first on 100 of 100 (only 66 of 100 also read club-first). Tottenham lost 0-1 at Leeds and the field says "1-0" beside an `L`. The decoder derives for and against from the home and away fields. The derived result equals ESPN's `gameResult` on 100 of 100, `atVs` agrees with the home and away ids on 100 of 100, and the opponent id agrees on 100 of 100 |
| the header's `team.form` string is the same list as `lastFiveGames` | compared the two for all 8 soccer games that have both | REFUTED. They match for 2 of 8 (TOT, FUL) and differ for 6, and not by a reversal. `form` names no games, so it is not read |
| the NFL carries `seasonseries` | listed the keys of the three captured NFL summaries | REFUTED for those three (Chiefs at Rams scheduled; Panthers at Buccaneers and Raiders at Browns final). All nine soccer summaries carry it, five meetings each, `type` "head-to-head", newest first. The NFL block says "ESPN's summary carries no seasonseries" when it is absent. Whether a divisional rematch carries one is NOT yet probed: `probe-summary-series.yml` asks for every NFL slate game of today to +6 days |
| `lastFiveGames` is in every summary | same listing | REFUTED for the NFL's two finished games (it is on the scheduled game; ESPN drops it once the game starts, as the in-progress Rams game of the first runner probe shows). Each of the nine soccer summaries has it, both clubs, five games, oldest first |
| `lastFiveGames[0]` is the home club | read `displayOrder` and the header's `homeAway` | REFUTED. The Rams (home) are `displayOrder` 2. The clubs are matched to the header's home and away by team id |
| the slate's home and away are the summary's | compared the 12 slate rows with the summary headers | WITHDRAWN 2026-12-04. Re-run over the 13 captured context days: only 6 of the 12 summaries have a slate row (all 6 match, by id and by name); the other 6 have none in those captures, so nothing was compared for them. The earlier "12 of 12" cannot be reproduced. See the guard below |
| the Standings tab can have the prototype's `L5` column for every club | listed every stat name in the ESPN standings captures (soccer: 14, NFL: 21) | REFUTED. No standings feed carries a form sequence; the only last-five data is per game, for the two clubs in it. The column is not built ove`scripts/probe-summary-series.mjs` and `.github/workflows/probe-summary-series.yml` (dispatch only) are committed first, so the NFL question is answered on a runner before the NFL half of the block is written.

First runner run of that probe (2026-12-04T02:35Z, `outbox/probe-summary-series-latest.json`, run commit `9d015f5`): 1 NFL slate row over `-1..+6` days (the relay serves no slate for days ahead yet), the Rams game, `STATUS_IN_PROGRESS`, 200 OK, 368 KB, neither `seasonseries` nor `lastFiveGames`. So `lastFiveGames` is dropped once a game STARTS, not only after it ends, and the divisional question is still open: the window is now `-8..+6` so last week's finished divisional games are in it, and the probe is dispatched again after this commit.

Built (all compile clean, no warning):

- `src/EspnSummary.fs` (new, after `Nfl.fs`): strict decoders. Each section stands or fails on its own: `Form` (lastFiveGames), `Series` (seasonseries, the entry typed `head-to-head`), and a bad body or a header without one home and one away club fails the whole summary. A key that is absent says so in ESPN's words (`ESPN's summary carries no lastFiveGames`); a key that is present and wrong names the event and the field. `forGame` matches the summary to the slate row by team id.
- `src/Desk.fs`: `HomeTeamId` / `AwayTeamId` on `Game` (`home_team_id`, `away_team_id`; null or absent is None). 27 record literals in `src/Suite.fs` extended; the compiler found none left.
- `src/Splits.fs`: `recentGamesFor` (results oldest first, record, scored-conceded, latest game) and `headToHeadFor` (ESPN's own sentence and its meetings, newest first, one line each).
- `src/DossierView.fs`: `Summary` and `Want` on the context; `Want` is called when a Dossier is painted, so the pull is on open and nowhere else. Two blocks on the Overview tab after "In the standings".
- `src/Program.fs`: one summary per ESPN event id, memoised for the page's life (`summaries`, `summaryOf`, `wantSummary`); a pinned `?data=` capture reads nothing; a row with no team ids asks nothing; a summary that is not this game's clubs the same way round is refused with both pairs named.
- `src/Fixtures.fs`, `test/fixtures/summary-*-subset.json` (12 captures cut to `header`, `lastFiveGames`, `seasonseries`, each verbatim) and two one-row context subsets (Spurs v Fulham, Chiefs at Rams); `scripts/render-check.mjs` (`/espn-summary` mock, `summaryDelay`), `site/index.html` (two CSS rules), `scripts/mutations.mjs`, `outbox/mutation-latest.json`, `scripts/probe-summary-series.mjs` (window -8..6 days).

Premises tried and refuted while building (one command each):

- "ESPN's summary has the same home and away as the slate row" had NO guard, and the "12 of 12" behind it could not be reproduced (above). One command (a cross-tab of every captured slate row by `espn_event_id` against `home_team_id` / `away_team_id`) showed the slate carries ESPN's own team ids on every row that has an event id (306 of 306, all strings, never numbers; MLS rows with no event id have neither), so the guard costs no coverage. It matches by id, not by name: the slate says "Spurs" and "Rams" where the summary says "Tottenham Hotspur" and "Los Angeles Rams".
- "Sorting a club's games inside the decoder is harmless" is refuted by the suite's first run: inside `Decode.object` a field that failed is a null placeholder, and `List.sortBy` on it threw instead of naming the game. The sort is now a separate step after a successful decode.
- "A mutation run can use parallel copies of the tree" is refuted by the engine's own verdict: all 14 mutations in each copy returned NOT-IN-BUILD, because Fable's cached project options point at the ORIGINAL tree's files. With `--noCache` in each copy's engine the copies compile their own source. (The copies' engines are edited copies; the committed engine is unchanged.)
- "Every real capture exercises the results order" is refuted by a survivor: both soccer sequences and both NFL ones are palindromes (W W L W W, L D D D L, W W W W W, L W W W L), so reversing them changed nothing. A crafted row (L then W) now defends it.

Verified, with the command that shows it:

- Suite: 1121 of 1121 (`node build/VerifyMain.js`, was 1063); 58 new rows, each with a counterexample. The literals are from the captures (Tottenham 4-0-1 and 8-1 against Fulham 0-3-2 and 4-6; Rams 5-0 and 139-62 against Chiefs 3-2 and 138-73; `FUL leads series 4-0-1` and five meetings) and from crafted bodies for every refusal: result letter against scores, `atVs`, opponent id, a sixth game, a negative or decimal score, a four-digit score, a third club, a third competitor, no head-to-head entry, two of them, a meeting with a third side, a date that is not a day, the guard in both directions, no team ids.
- Rule 90, suite: 50 entries (`tonight-espn-summary-*`), anchors 873 of 873 unique and applied, merged record 873 of 873 CAUGHT (`node scripts/mutation-record-check.mjs`: 0 problems). The first pass gave 47 CAUGHT, 1 SURVIVED (results order, the palindromes) and 1 CRASHED (a non-digit reached `int`; replaced by two entries the suite can grade); the changed entries were then run on the real tree: CAUGHT, CAUGHT, and CAUGHT-WRONG-ROW once for a `caughtBy` that named a row it no longer needs (corrected, then CAUGHT).
- Browser: `scripts/render-check.mjs` 286 of 286 (13 new checks: the NFL and EPL blocks with their values and source, the NFL's missing seasonseries in ESPN's words, one request per game with the league and event in the path, a second look asking nothing, a finished game with neither key, a summary the other way round refused, a row with no team ids asking nothing, an NBA game asking nothing and drawing nothing, a slate with no Dossier opened asking nothing, a failed summary named in both blocks, and a Dossier open before a late summary).
- Rule 90, browser: six breaks, one at a time, restored byte for byte (`md5sum` against the saved copies, `88ccaf9d…` and `20b5ea13…`) and recompiled before each run. Dropping the `Want` call: 276 of 285, nine red. Not passing the summary into the context: 278 of 285, seven red. Taking the guard out of the pull: the swapped-clubs check red. Taking the no-team-ids stop out: that check red. Dropping the redraw after the pull: 285 of 285, SURVIVED, because the other feeds landing redraw the Dossier first (the same masking found in 1e); a late-summary mock (`summaryDelay`) and a check were added, and the same break then gave 285 of 286 with that check red. Dropping the memo: the run did not complete (exit status 1, a TimeoutError), because every redraw asked again.
- A premise the first run of the new late check refuted: it read too early. `open()` waits for network idle, which includes the delayed answer, so the "reading it now" state was gone before it was read. The check opens with `waitUntil: 'domcontentloaded'`, as the older late-table check does.
- A defect of my own, caught by a count: removing the crash-only mutation from `scripts/mutations.mjs` with an index search matched the wrong closing brace and deleted every entry after it (848 of the 873 left). `MUTATIONS.length` showed it at once; the file was restored from git and the 50 entries regenerated from the saved generator.

NOT verified: the NFL `seasonseries` shape (no divisional rematch with a slate row yet; `probe-summary-series` is widened to 8 days back and re-dispatched after this commit); a penalty shootout or an aggregate score (none in the 100 recent games); an NFL tie (ESPN's letter for it is unknown, so anything but W, D or L is an Error); the pinned `?data=` path in a browser (that route reads `./data/<name>.json`, which this site does not ship, so no slate loads to open a Dossier on: unreachable here, the stop is one line in `wantSummary`); a comparison of the other 6 captured summaries with their slate rows (none in the captures); college football and basketball (the relay answered 403, slice 4); the deployed page; the live relay; a phone viewport; a full 873-entry mutation run on a runner (the 50 new records were run in this container).

Owner decision, unchanged from the probe table: the Standings tab's `L5` column has no slate-wide source. Reading each tonight club's summary for it is one request per game on every slate.

## Slice 3: the soccer rows, 3a to 3e (2026-12-04)

What the plan's EPL and "Other Soccer" rows asked for, and where each landed (all pull-only, commodity figures, no pick or ranking of games):

| plan row | where it is now |
|---|---|
| EPL squad xG, squad goals, top threat (xG + xA), top creator (xA), in-form player, injury and suspension availability, from FPL | Dossier (Overview and Lineups & Venue tabs) and Stats tab: `Fpl.fs`, `Splits.eplSquadFor` / `eplPlayersFor` / `eplAvailabilityFor`, and `eplAvailabilityCountsFor` for the card (a count per FPL status, names stay in the Dossier) |
| attack goals per game against defense conceded per game, every soccer league with a table | Dossier "Goals per game", Stats tab, Scout Gate C: `Soccer.fs`, `Splits.soccerGoalsFor`, `Clash.soccerClashFor` |
| Table, goal difference, points, goals for-against | the five new Standings tabs (EFL Championship, La Liga, Bundesliga, Serie A, Ligue 1), the Dossier's "In the standings" (existing) and the Stats card (`soccerStandingsKept`) |
| last five games and head-to-head | slice 2, unchanged |
| Gate F for eng.1 to eng.4 | existing, unchanged |

Not built here: the Standings tab's `L5` column (no slate-wide source, slice 2), college basketball and football (slice 4).

Premises tried first, each with the one command that refuted or confirmed it:

| premise | command | result |
|---|---|---|
| the slate's team ids place every soccer club | cross-tab of every captured soccer slate row against the table's `team.id` | the id join places 69 of the 69 rows that carry ids; the name join places 161 of 172 rows (header of `Standings.fs`). Slate rows carry ids only from the 2026-11-29 captures on, so a row without them says so and is not retried by name |
| the name join places the clubs of the five new leagues | `Tables.teamMatches` over the 12-03 captures | 102 of 104 placed; the two misses are Serie A's "Milan" and "Inter Milan", which are ambiguous (settled 2026-12-04 without ids: see "Milan and Inter Milan (slice 4f)"). The Dossier's "In the standings" block and the Stats card's table rows still use the name join, so those two clubs get a named note and the id-joined rows (goals per game, FPL) still draw |
| FPL's player goals add up to the table's goals for | summed `goals_scored` per club against `pointsFor` | REFUTED for 11 of 20 clubs (cause not investigated). The row is labelled "Players' goals", not "goals" |
| a club's rank is its place in the file | compared `rank` with the feed position | for MLS the Standings tab shows ESPN's `rank` stat, not the position (Houston is 7th in the file and "#5"). For Spurs and Fulham the two are equal on both eng.1 captures (11 and 17 on 12-03, 8 and 17 on 12-01) |
| every club has played the same number of games | read `gamesPlayed` | REFUTED: Tottenham and Fulham 12, the rest of the Premier League 13 on the 12-03 capture. Goals are per game played; a club with no game played is left out of the ranking and says so |
| rank ties are rare | counted strictly-better clubs | REFUTED: Manchester City and Brighton are both #1 on goals for per game (2.00). A tie shares a rank, the same rule `Clash` and `Nfl.rankOf` use |
| the Stats card's source tag is the publisher | read `Stats.sourceTag` (the first word of the source) | REFUTED for FPL: the source began "Fantasy", so the card would have printed "Fantasy". The source now begins "FPL (Fantasy Premier League), season to date" |
| the EPL table is asked for once | counted requests in the browser | REFUTED: twice on a Premier League slate (the page's own memoised pull, and the older `CardForecast` pull). A La Liga slate asks once. The new checks pin 2 and 1, so the Stats card is shown to add none |
| the render-check mock serves the 12-03 EPL table | read the mock | REFUTED: it serves the 12-01 capture for the English tables (Spurs 8th there, 11th on 12-03; Fulham's goals against #8 there, #10 on 12-03). The first browser run caught the expectation; an oracle script over the 12-01 file matched the page exactly. The suite pins the 12-03 capture, the browser checks the 12-01 one |
| the mock's `tableStatus` fails every league | read the mock | REFUTED: the English route ignored it. It honours it now; the whole browser suite stayed green, so nothing relied on the old behaviour |
| the Stats tab needs a redraw after every standings pull | removed the call and ran the browser suite | REFUTED: the soccer feed pull registers after the standings pull on the same memoised body and redraws the card. The change was reverted (a redraw no check can turn red does not stay in the code) |

Built:

- `src/Standings.fs`: `SoccerRow` and `soccerFromString`, a strict decoder over every child of the body (conferences and groups together, so a rank is over the whole league): a stat that is missing, blank, not whole or below zero is an error naming the club and the stat, a blank or repeated team id is an error, and an empty table is an error.
- `src/Soccer.fs` (new): the league key for a sport (`leagueOf`), the relay route (`route`, spelled as `Tables.route` and Gate F's pull spell it, so one request serves the tab, the Dossier and the card), `Feed`/`Table`, `clubsOf` (by ESPN team id, no name fallback), `ratesOf` (per game, rank = strictly better + 1, over clubs with games played).
- `src/Fpl.fs` (new): strict decoder for `/fpl/bootstrap-static` (status letter, position, club and player ids unique, non-negative decimals, a body that is not whole is refused naming the player), the club join (ESPN abbreviation to FPL `short_name`, with only MNC to MCI and MAN to MUN), `squadFor` (xG and goals with rank of 20, top threat, top creator, in form, unavailable).
- `src/Splits.fs`: the five EPL and soccer outcome functions above; `src/DossierView.fs`: the four blocks; `src/Tables.fs`: the five league tabs (no cutline).
- `src/Clash.fs` and `src/Scout.fs`: Gate C for soccer (a top-5 attack against a top-5 or bottom-5 defense, `MIN_GAMES` 10, the existing `direction`, `best` and `possessive`), `Feeds.Soccer`.
- `src/StatsView.fs`: `Matchup` gained the soccer and FPL feeds, `soccerMatchup`, notes joined in `reportWith`. `src/Program.fs`: the FPL pull (only for a slate with a Premier League game, `Fpl.pinned` for `?data=`), the soccer table loop, `statsMatchup`.
- `test/fixtures/`: the 12-03 captures of eng.1, esp.1, ger.1, ita.1, fra.1, the FPL bootstrap cut to the twelve fields read, a one-row EPL context.

Verified, with the command that shows it:

- Suite: 1190 of 1190 (`node build/VerifyMain.js`, was 1121): 69 new rows, each with a counterexample (the harness refuses one without). Expected figures come from a one-off script over the raw captures, not the decoders (Spurs 11th on 18 points, +3 and 14-11 after 12 games; Fulham 17th on 11; FPL squad xG 16.70 #16 and 17.58 #13; Hull 5 injured, 5 doubtful, 1 suspended against Ipswich with none; Barcelona 3.87 goals a game #1 against Osasuna 1.00; MLS Chicago #4 and Columbus #7 of the Eastern Conference).
- Rule 90, suite: 120 new entries (`tonight-soccer-*` 39, `tonight-fpl-*` 46, `tonight-goals-*` 14, `tonight-statssoccer-*` 21) and 7 older entries re-anchored because my edits changed their anchor text (`tonight-nfl-std-tables-tab-last` after the Tables list grew, two Scout entries after `Feeds` gained a field, four NFL Stats entries after `Matchup` and `reportWith` changed). Anchors 993 of 993 unique and applied. All 127 were run again on the FINAL tree after the earlier per-slice runs, because the earlier runs were against trees that predate later edits; see the record's provenance for the result. Defects of my own the earlier runs found: one entry CRASHED (`float "abc"` threw; replaced by an exponent case the suite can grade) and two DID NOT COMPILE (an or-pattern mutated on one arm only; a method call as a bare argument), all three corrected and run again.
- Browser: `scripts/render-check.mjs` 317 of 317 (was 286): the FPL Dossier blocks with source, one request, late FPL, refused FPL, no team ids, another sport (section AL); the five new tabs, goals per game, the League One and no-ids notes, EPL asked twice and La Liga once (AM); Scout's Pick naming the La Liga clash and no clash invented when the table fails (AM); the Stats card's thirteen rows in order with their tags, one request each, FPL refused, table failed, FPL late, table late (AN).
- Rule 90, browser: eight breaks, each in its own fresh copy of the tree, each turned the run red where it should. The card's redraw after FPL lands dropped: 314 of 317, three red. The card handed `Fpl.NotRead`: 313 of 317. The card handed `Soccer.NotRead`: 312 of 317. The soccer table's redraw dropped: 316 of 317 (one red: the late-table check written for exactly this). Scout handed `Soccer.NotRead`: 316 of 317 (the Gate C check). The FPL pull's Premier League guard removed: 316 of 317. The FPL pull's Dossier refresh dropped: 313 of 317. The goals block dropped from the Dossier: 314 of 317. Leaving a field out of the card's record is a compile error (`FS0764`, seen when the suite's own literal lacked the new field), so that wiring is proved by the compiler and needs no break.
- A process defect, caught by a count: a wait loop read the PREVIOUS run's log and reported 316 of 316 for a run that had not started yet. The new run had one more check, so the count (317 expected) showed it.
- A caveat on the breaks: the copies have no `.git`, so `build-site.mjs`'s commit stamp failed at its last step, after `public/` was assembled. The red results show the broken bundle was what was served; `version.txt` in those copies is stale and was not used.

NOT verified: the deployed page (nothing deploys until CI does it for this commit); the live relay (every feed is a capture from a runner); the Stats card for MLS, the UEFA league phase, the Bundesliga, Serie A, Ligue 1 and the Championship in a browser (La Liga and MLS in the suite on real captures, the Premier League in both, the others by the same code path only); EFL League One and Two on the Stats card (their table route is read, but no capture of a game of theirs on a slate); a phone viewport for the new rows; the full 993-entry mutation run on a runner (the record holds 127 fresh local verdicts and 866 from earlier runs, named in its provenance).

Owner decisions this slice leaves open, each with what it costs:

1. (SETTLED 2026-12-04 by an exact-name rule instead; see "Milan and Inter Milan (slice 4f)". What follows is the option as it was put.) Serie A's "Milan" and "Inter Milan" cannot be placed by name. Carrying the ESPN team id in the standings `Section` rows would fix it for the table rows and the Stats card (a change to `Tables.fs` and the Dossier's standings block).
2. The Standings `L5` column has no slate-wide source (slice 2 note, unchanged).
3. College basketball's standings payload is 6.1 MB (slice 4); the relay's `espnSummaryAllowed` needs hyphenated sport names after a runner probe (slice 4).
4. Whether to spend the runner minutes on a full 993-entry mutation run to re-record every verdict (`mutation-run.yml`, 14 shards).

## Slice 4: college football and basketball, premises before building (2026-12-04)

Owner, 2026-12-04: "Once per slate for CBB standings, go for CFB probe." So the CBB standings feed (6.1 MB) is pulled once per slate, only when a CBB game is on it, memoised like the soccer tables; that closes the decision that blocked slice 4.

Plan rows (the owner's Cross-Sport Stats & Dossier Plan, section 1). CFB: PF/PA/Diff, Home/Away, vs Conf., vs Top 25 (ESPN standings), Streak (ESPN), `seasonseries` via `/espn-summary` on Dossier open, surfaces Gate C (PPG clash), Dossier, Stats tab. CBB: Net Rating and Net Rank (CollegeBasketballData.com, already on the page as `Cbb.Overlay`), PPG, PPG allowed, vs Top 25 (ESPN), Streak (ESPN), AP poll (`curatedRank`, already on the page), `seasonseries`, surfaces Gate C (PPG clash), Dossier, Stats tab, Cards.

Premises, each with the ONE command that would refute it (Rule 100). Run before any code:

| premise | the command that tries to refute it | state |
|---|---|---|
| CFB standings carry PF, PA, Diff, Home, Away, vs Conf., vs AP Top 25 and Streak as stats findable BY TYPE (the name `pointsFor` repeats under seven types) | read `outbox/captures/20261203T2106Z/standings-cfb.json` (a copy, from yesterday): 138 teams, 91 stat types, every type on every entry; overall PF is type `pointsfor`, home PF `homerecord_pointsfor`, `total` is the record string "10-2", `vsaprankedteams` is "0-1". Refuted-or-confirmed LIVE by `probe-college` (the `typesOnEveryEntry` field) | confirmed on the copy; live read is the probe |
| CFB slate rows carry team ids, so the id join works | a node one-liner over the captured slates: 0 of 13 rows on 2026-11-27 carry both ids, 13 of 53 on 2026-11-28 | REFUTED for those days. Whether today's and tomorrow's rows carry them is the probe's `perDay` block; if they do not, the fix is the relay's (Rule 60), not a name join here |
| CBB slate rows carry team ids | the same one-liner: 186 of 186 rows, 2026-12-01 to 2026-12-04 | confirmed |
| ESPN's CFB and CBB summaries carry `seasonseries` and `lastFiveGames` | the relay answers 403 for both (the class `[a-z0-9.]+` in `espnSummaryAllowed` excludes the hyphen: read in the relay's source); `probe-college` reads ESPN directly from a runner, the host the relay uses | UNKNOWN until the probe runs; the relay is not changed before the answer is yes |
| the CBB standings payload carries PPG, PPG allowed, vs Top 25 and Streak | not captured (6,138,720 bytes, over the 3 MB write cap); `probe-college` records every stat type and its coverage on every team | UNKNOWN until the probe runs |
| the probe's own logic is right | run on this machine with `fetch` answered from the 2026-12-03 captures: CFB 138 teams, 138 unique ids, 91 types all on every entry, join 13 of 13 by id, a 12-team subset of 228 KB, the CBB 500 and the 404 days named and not counted | dry run passed; the live run is the dispatch |

### What the first `probe-college` run found (run 47334025853, record commit `4413cbb`, 2026-12-04 12:25Z)

Coverage, as the record prints it: slate window 2026-11-26 to 2026-12-10 (15 days), CFB 72 rows (18 with both team ids), CBB 307 rows (307 with both team ids); 8 summaries per sport read from ESPN directly, all of them FINALS.

| question | answer |
|---|---|
| CFB slate rows carry team ids | Today's 5 rows (2026-12-04) carry both, 18 of 18 rows that carry ids join by id; the rows WITHOUT ids are all from 2026-11-26 to 11-28 (54 rows), before the relay stamped them. The id join needs no name fallback for any row a viewer can open today. |
| CFB standings stat types | 138 teams, 138 unique ids, 91 stat types, every type on every team. Needed ones by type: `pointsfor`, `pointsagainst`, `pointdifferential`, `streak`, `total` ("10-2"), `homerecord`, `awayrecord`, `vsconf`, `vsaprankedteams` ("vs AP Top 25"). There is NO per-game average and NO `losses` stat: games played is the sum of the record string's numbers, and PPG is `pointsfor` / games. |
| CBB standings payload | 6,139,108 bytes, 365 teams, 84 stat types, every type on every team. Season 2026-27. Needed ones: `avgpointsfor` (PPG), `avgpointsagainst` (OPP PPG), `streak`, `total`, `home`, `road` (the away record is `road`, not `away`), `vsaprankedteams`, `vsconf`. |
| CBB slate rows join to the standings by id | 270 of 307 rows have both teams in the table. For the 37 that do not, a team is not in the table by id. Several of the names (`Loras`, `Waldorf`, `Haskell`, `Eastern Oregon`) look like schools outside Division I: that is a reading of the names, not a measurement, and which SIDE is missing in each row is NOT in the record, so neither is claimed. A missing side is a named `Unavailable: <team> is not in the standings`, never a name guess. |
| ESPN's CFB and CBB summaries carry `seasonseries` / `lastFiveGames` | 0 of 8 CFB and 0 of 8 CBB carried either key. ALL 16 were finals (2026-11-26 to 12-01). That cannot answer the question for a scheduled game, so it is NOT concluded: the probe now reads up to 8 games not yet finalized, nearest day first, and 2 finals, and is re-dispatched. The relay's 403 body is "ESPN Summary path not allowed" (29 bytes), as read in its source. |

### The second run (run 47335131932, record commit `c05247c`, run from `05cd2c6`; scheduled games first)

Coverage, as the record prints it: per sport up to 8 not-yet-finalized slate rows (nearest day first) and up to 2 finals; CFB 7 read (5 scheduled, 2 final), CBB 10 read (8 scheduled, 2 final); all answered 200 from ESPN directly; the relay still answers 403 "ESPN Summary path not allowed" for both sports.

| question | answer |
|---|---|
| `lastFiveGames` on a scheduled game | CFB 5 of 5, CBB 8 of 8 carry it. On the 4 finals it is absent (0 of 4): the key is state-dependent, as the NFL probe's in-progress game had suggested. The first run's "0 of 16" was finals only and said nothing about scheduled games. |
| `seasonseries` | 0 of 17 summaries (12 of them scheduled). None of the 12 scheduled games is a rematch of an earlier meeting this season (the CFB rows are first-round conference games and non-conference games; the CBB rows are December non-conference games), so this is NOT read as "ESPN never carries it for college games": it is unobserved, and the Dossier shows what it can read, with the named gap. A conference-championship rematch (2026-12-05 onward) is the case to probe next. |
| the relay needs a change before the page can read either summary | yes: `espnSummaryAllowed` is `^/sports/[a-z]+/[a-z0-9.]+/summary$` and `college-football` and `mens-college-basketball` contain a hyphen (the 403 body is the relay's own). One character class in field-relay-nba; not made here yet. |

### The third run measures what the decoders will enforce (probe change, before any decoder)

A strict decoder that refuses a legitimate value blanks the whole feed for every game, so each rule it will enforce is measured over EVERY team first, not assumed from the 12-team subset or from the one captured CFB table. `probe-college` now records, per sport: how many teams match the expected format of each record string (`total`, home, away or road, `vsconf`, `vsaprankedteams`) and of the streak (`W3`, `L1`); how many entries carry one stat `type` twice (the decoder reads BY TYPE, because the name `pointsFor` repeats under seven types and the existing name-based reader would take the first by accident of order); how many teams have no games, no record string, a blank short name or abbreviation, or a point differential that is not PF minus PA; and, for CBB only, how many teams' ESPN `avgpointsfor` and `avgpointsagainst` differ from PF and PA over games by more than 0.05, and how many have `wins`-`losses` different from the record string. Dry-run here on the CFB capture (138 teams): every format matches 138 of 138 and every invariant counts 0; against a CFB-shaped body standing in for CBB the CBB-only checks count 138, so they can fail. The live result is entered below when read.

**Run 3's result (run 47337579949, record commit `361f54e`), every team of both tables:** CFB 138 of 138 and CBB 365 of 365 teams match every format (each record string `W-L`, the streak `W3` or `L1`); no entry carries a stat `type` twice; no team has no games or no record string; no blank short name or abbreviation; `pointdifferential` equals `pointsfor` minus `pointsagainst` for all 503; for CBB, ESPN's `avgpointsfor` and `avgpointsagainst` equal PF and PA over games (wins plus losses) within 0.05 for all 365, and `wins`-`losses` equals the record string for all 365. So the decoders enforce each of these strictly, and compute points per game as PF over games played for both sports (for CBB that is ESPN's own average).

Run 4 (the probe change this paragraph is committed with) also writes the fixtures the render check needs: the verbatim slate rows of one fixture day (the latest day with a CFB row carrying both ids; the first six per sport) and a standings subset holding THOSE rows' teams (not the newest-rows-first subset the earlier runs wrote, which would not hold the teams of the slate fixture).

## Slice 4: college football and basketball, built and checked (2026-12-04)

### What the page now does for a CFB or CBB game

| surface | CFB | CBB |
|---|---|---|
| Dossier "In the standings" | record, home, away, vs conference, vs AP Top 25, streak (ESPN standings) | the same six rows; every conference record reads 0-0 as ESPN has it this early in the season |
| Dossier "Points per game" | points for, points against, point diff, and per-game for and against, each rate with its rank of the table | per-game for and against with rank |
| Dossier "Ratings and poll" | none | conference, net rating (signed), net rank and AP poll place or "unranked" (CollegeBasketballData.com board, already on the page as `Cbb.Overlay`; `Cbb.rating` is now public so the Dossier prints the card's own text) |
| Dossier "Last five games" and "Head to head" | from ESPN's match summary, through `/espn-summary/sports/football/college-football/summary` | the same, through `.../basketball/mens-college-basketball/summary` |
| Gate C (Scout) | points-per-game clash: a top-5 offense against a top-5 or bottom-5 defense, the rule every other sport uses (MIN_GAMES 10, outlier SIGMA 1.5), the two teams placed by the slate row's ESPN team ids | the same; early in the season a college basketball team has played under ten games, so only an outlier clashes |
| Stats tab | the standings and points rows, the visitor first, each tagged ESPN | the ratings rows tagged `CollegeBasketballData.com` (the full credit in the tag's title), then the same standings and points rows |

Both tables are pulled ONCE per slate and only for a sport with a game on it (owner, 2026-12-04; the basketball table is 6.1 MB), through the same memoised pull the soccer tables use, and a Dossier open before the table lands redraws when it does. A team the table does not hold is named in words (Jarvis Chrstn, id 2299, is not in the 12-team fixture, and 37 of 307 live CBB slate rows had a team missing from the live table), never guessed. Ranks are of the table the page read: "of 138" and "of 365" live, "of 12" against the fixtures. No card code was changed in this slice.

Files: `src/College.fs` (new: the feed, `tableKeyOf`, `route`, `teamsOf`, `ratesOf`, `rowsFor`), `src/Standings.fs` (the typed college decoders, reading each stat by its `type` because the name repeats under seven types), `src/Splits.fs` (`cbbValuesFor`, `collegePointsFor`, `collegeStandingsFor`), `src/Clash.fs` (`collegeClashFor`), `src/Scout.fs`, `src/DossierView.fs`, `src/StatsView.fs`, `src/Program.fs`, `src/EspnSummary.fs` (two league routes), `src/Stats.fs` (`sourceTag`), `src/Fixtures.fs`, six new fixtures under `test/fixtures/` (two standings subsets, two slate subsets, two summaries).

### The relay half (field-relay-nba, `a83179e` and `b8abc80`, ahead of this commit per ATOMIC-A)

`espnSummaryAllowed` excluded the hyphen, so `/espn-summary/.../college-football/summary` answered 403 for both sports. The class is now `[a-z0-9.-]+`; `scripts/check-espn-summary-allow-list.mjs` (19 assertions, 10 mutations, each broken and caught) runs in the relay's `deploy.yml`; live, both routes answered 200 with a 200 control. Manifest: the relay's `outbox/cc-session-2026-12-04-espn-summary-college-allow-list.md`. The relay's deploy run later concluded `failure` at an unrelated STRUCTURAL 6 step (curl exit 28, a timeout); its cause is NOT established and nothing was re-run.

### Checked how

| check | result | the artifact |
|---|---|---|
| F# suite (`node build/VerifyMain.js`) | 1222 of 1222 held (1216 before the summary work; +6 rows, 4 existing rows changed) | the harness self-test's own red rows are the harness proving it can tell the difference |
| render-check (`scripts/render-check.mjs`) | 339 of 339 on the unbroken tree (334 before the summary checks; +5) | `scripts/render-check.mjs` section AO |
| mutation table | 1065 entries, 1065 of 1065 CAUGHT, record check 0 problems | `outbox/mutation-latest.json` (its provenance paragraph states which trees the 93 new records ran on) |
| anchors | 1065 of 1065 unique | `node scripts/mutation-check.mjs --anchors` |

Browser breaks (Rule 90 for the render-check checks themselves). One change each, on a copy of the tree (or on the tree with a byte-for-byte restore, checked with sha256), the render-check run against it, the red set read:

| break | red of 339 |
|---|---|
| the two college routes removed from `EspnSummary.leagueOf` | 5 (exactly the five summary checks) |
| the Dossier reads the college feed as not read | 7 |
| the college table pull dropped | 14 |
| the Dossier redraw after the table lands dropped | 5 |
| the Stats-tab sync after the table lands dropped | 1 |
| the Stats tab reads the college feed as not read | 4 |
| Scout reads the college feed as not read | 1 |
| both tables pulled whatever the slate holds | 4 |
| the Dossier's CBB overlay not served | 2 |

Each log shows `Node.js v22.23.4`: `build-site.mjs` refuses to stamp a commit in a copy with no `.git`. That the page the render-check loaded carried the break is INFERRED from the red sets (each matches its break; the clean tree has none), not observed in `version.txt`. The same line is in the slice-3 break logs.

### Defects the checks found in this slice's own work

1. The Stats tab tagged the CBB ratings rows `Data` (the first word of "Data provided by CollegeBasketballData.com."): render-check 333 of 334; `Stats.sourceTag` now reads the vendor out of a credit sentence; 4 mutations pin it.
2. The relay's hyphen (above).
3. In the suite, on the first run of the new rows: a `mustFail` I had written equal to its `mustHold` (the harness said NO TEETH) and a head-to-head row that used `Sport.CBB` as "a sport with no route", which stopped being true (FAIL). Both fixed. Two more rows that used `Sport.CFB` the same way, or kept a `mustFail` that had become true, were corrected by reading before that run.
4. One mutation went stale: `tonight-espn-summary-college-football-has-a-route` claimed that a CFB route added to `leagueOf` is caught; the route is real now, so it would add a duplicate match arm. Retired, and five entries that REMOVE or MISPELL the real routes replace it.

### Not verified, and what would settle each

- (SETTLED by the live runs below: the relay-served college basketball body decodes once the `atVs` guard is right, and carries a `header`.) The relay-served body of a college summary has a `header` key. `probe_relay_route` returned 200 and 124,848 bytes for the CFB game but shows only the first ~12 KB (`boxscore`, `format`, `gameInfo`, `lastFiveGames`); `header` was not in that window. The fixtures are ESPN-direct captures by `probe-college` (the host the relay reads), and the decoder decodes them. Settled by: a CFB or CBB Dossier open on the live page after deploy shows "Last five games" (done condition below).
- `seasonseries` for a college REMATCH. 0 of 17 summaries carried it and none of the 12 scheduled games was a rematch, so the block says "ESPN's summary carries no seasonseries" and nothing is concluded about ESPN. The conference championship games of 2026-12-05 are the case to look at.
- Why Jarvis Christian's `lastFiveGames` entry lists no games in the capture. The block says "none listed"; the reason is unknown.
- Full runner mutation re-record: 88 of the 93 new records ran on trees that predate the summary routes (stated in the record's provenance).
- The page's own deploy of this commit: deployed and read live, in the done condition below (deploy 47358998846 for `8f9ebf7`; the follow-up fix `07783e5` deployed as run 47372108364). SETTLED, with one defect found on the way and fixed (slice 4e).

A change you may not have expected: the Last-five and Head-to-head blocks now appear on every CFB and CBB Dossier, because the relay admits the routes now. A scheduled game carries `lastFiveGames`; a finished one does not, and says so in ESPN's words.

### Done condition (Rule 87.2)

Deployed first: `verify` run 47357921993 passed and the `workflow_run` deploy 47358998846 succeeded; the live `version.txt` read `8f9ebf7f34e280eb80e26f6dd014f758e7a2aaa2`, the commit. (A `schedule` deploy run at 14:49 also shows success; it finished in 8 seconds, before `verify` ended, and is not the deploy of this commit.)

The proof the page itself needs: on the live page, a CFB and a CBB Dossier show "Last five games" WITH ROWS, or say in words why they have none. The authoring sandbox cannot open `*.workers.dev`, so `.github/workflows/tonight-college-dossier-probe.yml` (dispatch only) runs `scripts/tonight-college-dossier-probe.mjs` in a real Chromium: it takes, for each sport, the first row of the relay's slate (today, then tomorrow) that has an ESPN event id and both team ids AND a card on the page, opens each Dossier, and writes `outbox/tonight-college-dossier-probe-latest.json` (verdict, a `coverage` line that says it opened two games, the block or the note each Dossier drew, and every `/espn-summary` and `/espn-standings` request with its status). Verdicts: PASS only when both Dossiers drew the block with its four rows; NAMED when a reason was drawn instead (exit 1, read by a person); NO-GAME; FAIL. Its own logic has a self-test with a deliberately wrong expectation, and twelve mutations of that logic were each caught (the pending notes counted as an answer, the row order unchecked, an empty cell allowed, a block and a note both allowed, NAMED counted as PASS, the drawer ignored, NO-GAME dropped, a row picked without ids, every row picked, a row picked without a card, drawn rows miscounted, an unreadable page treated as drawing everything). The self-test runs in the gate's `harness-self-tests` row. **First live run** (workflow run 47360828052, probe at `3ce00cc`, live page `8f9ebf7`, record `e1071b0`): verdict FAIL, for a reason that is the probe's own.

- CFB, Liberty v Jax State: `ROWS`. The relay-served body decoded on the page: Liberty W W W W W, 5-0, 204-90, latest "W 52-29 @ Missouri State Bears (2026-11-28, NCAAF)"; Jax State W W L W W, 4-1, 148-82, latest "W 28-14 @ Delaware Blue Hens (2026-11-28, NCAAF)". Equal to the oracle values summed from the capture. One `/espn-summary/sports/football/college-football/summary?event=401869535` request, status 200, 124,334 bytes. Head to head named the missing seasonseries in ESPN's words. The standings block drew 7 rows and the points block 6, from `/espn-standings/football/college-football/standings` (200, 2,590,530 bytes); the 6.1 MB basketball table was also requested once, because the day's slate holds CBB games (the pull is once per slate and only when a game of that sport is on it).
- CBB, Prairie View v Jarvis Chrstn: `NEITHER`, the drawer never opened and no summary request was made. The probe had picked the first askable row of the relay's slate, and the page draws college basketball cards only for the owner's conference set: `tonight-slate-probe` (run 47361279752, the same day) read 8 CBB cards against 21 relay rows. A flaw in the probe, not in the page: a Dossier opens from a card. The probe now picks only a game the page drew a card for, and its self-test and mutations cover that.

So at this point the `header` premise is SETTLED for college football (the live body decodes) and still OPEN for college basketball; the second run below settles it or does not.


### The third live run (probe run 47372435108, probe at `07783e5`, live page `07783e5680c9ed8e02dc677cf845a11d2f6352b7`, record `d9beed4`): PASS

Deployed first: `verify` run 47370959306 passed and the `workflow_run` deploy 47372108364 succeeded; the live `version.txt` read `07783e5680c9ed8e02dc677cf845a11d2f6352b7`, the commit, and the manifest's `siteVersion` is the same string. Verdict PASS (workflow conclusion success). The coverage line, as printed: `opened 2 of 147 college rows on the relay's slate for 2026-12-04 and 2026-12-05 (the first pickable row of each sport only; pickable = askable AND a card on the page: CFB 5 pickable, 5 drawn, 5 askable of 5 rows; CBB 62 pickable, 62 drawn, 142 askable of 142 rows). NOT checked: every other college game, live or finished games, other browsers.`

- CFB, Liberty v Jax State: `ROWS`, no note, no page error. Results W W W W W against W W L W W, record 5-0 against 4-1, scored-conceded 204-90 against 148-82, latest games "W 52-29 @ Missouri State Bears (2026-11-28, NCAAF)" and "W 28-14 @ Delaware Blue Hens (2026-11-28, NCAAF)". Same values as the first run and the suite oracle.
- CBB, Duke v Harvard (the game that failed the second run): `ROWS`, no note, no page error. Duke W L W W W, 4-1, 397-346, latest "W 74-63 @ Florida Gators (2026-12-02, NCAAM)"; Harvard L W L L L, 1-4, 326-338, latest "L 48-55 @ New Hampshire Wildcats (2026-12-02, NCAAM)". Every value equals the oracle in the suite row, which was summed from the raw capture outside the decoder. One summary request, `/espn-summary/sports/basketball/mens-college-basketball/summary?event=401909569`, status 200, 123,155 bytes.

So the done condition (Rule 87.2) is met for both sports on the deployed page. What it does not cover is stated above and not repeated as a claim: 2 of 147 games, no live or finished college game, no rematch with a `seasonseries`, and the unread `vs`/home games. The probe has PASSed once and FAILed once on this page before the fix; the `NEITHER` it printed for the multi-line note on the second run was a flaw in the probe (fixed in `07783e5`).

### The second live run (probe run 47362794747, probe `84e4aa1`, live page `949727155b887d94f8ea357ec85bf35cfbfef944`, record `da3766a`): FAIL, and a real defect

Coverage line from the record: `opened 2 of 147 college rows`. CFB (Liberty v Jax State) `ROWS` again, summary request 200, 124,848 bytes. CBB (Duke v Harvard, event 401909569, a card the page drew): the drawer opened, the ratings block drew 5 rows, standings 7, points 3, head to head named the missing seasonseries, the summary request was 200 and 123,156 bytes, and the Last-five block was replaced by this note: `Last five games unavailable: ESPN match summary (Error at: $.lastFiveGames.[0].events.[3] ... event 401909568: atVs is "vs" but team 150 is the away side)`. The page said so in words, which is the design; but a Dossier that cannot show its last five on a real game is a product defect, and the probe returned `NEITHER`, not `NAMED`, because its regular expression for a named reason does not match a note that spans two lines (a second flaw, in the probe).

What was read, not assumed. The relay served the body for event 401909569 (read through `probe_relay_route` this session, first 12 KB). Duke's `lastFiveGames` entry 4 is event 401909568 (Duke v UConn, 2026-11-26, a 77-63 win): `atVs:"vs"`, `homeTeamId:"41"`, `awayTeamId:"150"`, `homeTeamScore:"63"`, `awayTeamScore:"77"`, `gameResult:"W"`. Duke is the side ESPN lists as AWAY, and ESPN writes "vs". The decoder's guard (`played = AtHome` against `atVs = "vs"`) therefore rejects the whole summary, so the Dossier loses all ten events for one. The other four Duke entries agree with the guard (three `vs` with Duke at home, one `@` with Duke away).

Why the guard was wrong, from the captures: the 14 committed summaries hold 115 `lastFiveGames` events, 53 `vs`/home, 62 `@`/away, and NO `vs`/away and NO `@`/home (`scripts/` scan this session). The guard was written from an absence, and one live game on the second day of use falsified it.

NOT yet known, and not claimed: why ESPN writes "vs" for a nominal away side (a neutral-site game is the obvious reading and is a HYPOTHESIS: the summary's own `header.competitions[0].neutralSite` is the field that would say so, and the lastFiveGames entry does not carry it). The browser tool cannot read espn.com (Access Denied), so `capture-summary` (dispatch only, `scripts/capture-summary.mjs`, self-test with four mutations that each turn it red, in the gate's `harness-self-tests` row) reads the summaries through the relay on a runner: it writes the named events verbatim (the fixture source for a real Duke v Harvard capture), tallies every lastFiveGames entry's `atVs` against the side the club was across today's and tomorrow's CBB slate (the denominator is printed beside the answer), and reads `neutralSite` on each past game that breaks the guard. The fix is written from its record, not from this paragraph.

(Settled by the record, in the next section.)


### The record, and the fix (slice 4e)

`capture-summary` ran as workflow run 47364956190 (tool at `2588357`). Coverage, as its own printed line says it: scanned 25 of 25 requested CBB summaries (2 named, 142 slate rows over 2026-12-04 and 12-05, capped at 25), 213 distinct `lastFiveGames` events, and `neutralSite` read on 41 of the 213 past games looked up. Every `lastFiveGames` entry in those 25 summaries (225 in all), by `atVs` against the side the club was:

| pairing | entries | distinct past games | past games whose own header was read | `neutralSite` in ESPN's own header |
|---|---|---|---|---|
| `vs` / club listed home | 113 | 106 | 8 | false 7, true 1 (Duke v Washington State, Acrisure Arena) |
| `vs` / club listed AWAY | 25 | 25 | 25 | **true 25 of 25** |
| `@` / club listed away | 87 | 82 | 8 | false 8 of 8 |
| `@` / club listed home | 0 | 0 | 0 | none seen |

In all 41 past games read, the entry's home id equals the home team of that game's own header, so the entry's home and away ids are ESPN's nominal sides, and a neutral-site game still has a nominal home and away side. The hypothesis written above is now measured for the `vs`/away case: it is a neutral-site game. What the table does NOT show: whether the 98 unread `vs`/home games include more neutral ones (1 of the 8 read did), and nothing here covers any sport but college basketball.

The decoder's guard `(played = AtHome) <> (atVs = "vs")` was therefore wrong for `vs` and right for `@`. Now (`src/EspnSummary.fs`): `@` is accepted only for the away side (an `@` for the home side is still the Error it was); `vs` is accepted on either side; and `Played` has a third case, `NeutralSite`, for `vs` with the club listed away. The page shows ESPN's own word, `vs`, for it (`src/Splits.fs`), never `@`. One more change that the old expression hid: an `atVs` word that is neither `vs` nor `@` was accepted silently for an away club (`false <> false`); it is now an Error naming the word. No live occurrence of an unknown word is known.

Checked how:

- Suite 1222 to 1227. Added: the live shape (a `vs` game with the club listed away decodes, club's score first, as `NeutralSite`); `vs`/home stays `AtHome` and `@`/away stays `OnRoad`; an unknown word is an Error; the real Duke v Harvard capture's four rows summed outside the decoder (Duke W L W W W, 4-1, 397-346; Harvard L W L L L, 1-4, 326-338, with the neutral game counted); and the latest-game word. Changed: the "every real capture decodes" row (15 captures now) and the slate-id join row (Duke 150 at home to Harvard 108). Fixture `test/fixtures/summary-mens-college-basketball-401909569-subset.json` (26,499 bytes) is the third college capture, cut to `header` and `lastFiveGames` (the capture has no `seasonseries`) verbatim from `outbox/captures/capture-summary/`.
- Render check 340 of 340 (was 339). One check added (Duke's Dossier draws the five rows). One check REWRITTEN: "a college game whose summary cannot be read" used Duke v Harvard as its game with no capture, which stopped being true the moment Duke had one; it now has the mock answer Duke's summary with a 500. A browser break on a copy of the tree with the old refusal restored: 339 of 340, and the one red check is the new Duke check.
- Mutations: 9 run, 9 CAUGHT, each restored byte-identical (3 re-anchored: the guard, the opponent check, the venue word; 6 new). The record is 1071 of 1071.
- Probe (`scripts/tonight-college-dossier-probe.mjs`): a named reason that spans two lines now classifies `NAMED`, not `NEITHER` (the regular expression's `.` stopped at the newline in Thoth's error text). Self-test row added; with the flag removed the self-test fails.
- `capture-summary`'s own self-test: the first draft's test data counted every pairing once, so a mutation that stopped accumulating counts was NOT caught; the data now repeats one pairing and that mutation goes red (four mutations, all red).

Not checked, and what would settle each: the deployed page (the done condition below, re-run after the deploy); `NeutralSite` for the other sports sharing this decoder (an NFL game abroad, a soccer cup final): the guard now accepts `vs` on either side for them too, and no live capture of such a game has been read; the unread `vs`/home games; the render check cannot see a `vs`-while-away game as the LATEST game (Duke's latest is `@`), so the display word for that case is held by the suite row and its mutation, not by a browser check.


## Milan and Inter Milan (slice 4f, 2026-12-04)

Owner: "quickly decide how to differentiate Inter Milan (Often referred to as Inter) and AC Milan (often referred to as Milan)".

**Decision: an exact name beats the whole-word rule.** A slate name that equals a table row's name (trimmed, any case) belongs to that row alone. Only a name equal to none of them falls back to `Tables.teamMatches`, with the ambiguity that rule always had. No club table, no alias list, no ids needed.

**Measured first (probe, not reading).** ESPN's Serie A table (`standings-ita1-2026-12-03.json`) names the two clubs `shortDisplayName` "Inter Milan" (id 110, #3, 13 played, +19, 32 points, 36-17) and "Milan" (id 103, #4, +15, 30 points, 29-14). The slate says "Inter Milan" (2026-11-28, that row carries NO team ids) and "Milan" (2026-11-30, id 103). On the real table, through the compiled `Tables.teamMatches`: "Milan" matches `["Inter Milan","Milan"]` and "Inter Milan" matches `["Inter Milan","Milan"]`, so `Splits.standingsFor` refused both clubs ("names more than one row of the table"). The id join (`Soccer.fs`) was never ambiguous, but it would not have helped the Inter Milan row of 11-28, which has no ids.

**The same defect the other way round.** `Tables.tonightGame` asks, for each table row, which slate game names it. Row "Milan" matches a game that says "Inter Milan", so with only Inter Milan playing, Milan's row would carry Inter's game as its `Tonight` pill. `tonightGame` now takes the table's team list and a row claims a slate side only if that side places on it (`placeAmong`), so "Inter Milan" is Inter's row, not Milan's.

**Premise attempts.** (1) "Exact-first changes no other club": by construction it equals the old rule on any table with no two row names where one is a whole-word piece of the other. Counted over 16 of the 17 standings captures in `test/fixtures` (360 names; the NHL capture is a different shape and gave 0 names under that count): exactly one such pair, Inter Milan ~ Milan. Not measured: the NHL table, and any table not yet captured. (2) "The reverse direction was also wrong": the new Serie A pill row was red on the code before the fix (the run printed the row as failed, not which of its three cases), and the two joins were read, not stepped, to see why.

**Scope.** Changed: `Tables.placeAmong` (new), `Tables.tonightGame` (signature: the table's team list) and its five call sites, and `Splits.standingsFor`'s row finder. Not changed: `Clash.findRow`, which has the same whole-word predicate and serves the NBA, NHL, NFL and English-stakes joins; no table it reads has a pair (the count above), so a change there would be unprompted (Rule 69). If a pair appears in one of those tables, the fix is the same function.

**Checked how.**

- Suite 1227 to 1230. Three rows added, each red before the fix and green after: `Splits.standingsFor` Serie A (Milan v Inter Milan placed #4 and #3, every number read from the raw JSON), the Serie A tab's pills (three slates: Inter only, Milan only, both; the mustFail row is Milan given Inter's game), and `Tables.placeAmong` (seven cases: exact, trimmed and case-folded, suffix fallback "AC Milan", prefix fallback "Inter", still ambiguous when nothing is exact, empty name places nowhere). Three older `tonightGame` rows changed only to pass the table's team list.
- Mutations: 8 run, 8 CAUGHT, each by the row its `caughtBy` names, each restored byte-identical (2 re-anchored because the filter line and the call text changed: `tonight-tables-tonight-ignores-league`, `tonight-nfl-std-tables-tonight-wrong-league`; 6 new: exact ignored, comparison not case-folded, empty name places, pill claimed by the whole-word rule again, soccer row sees only itself, standings block back on the whole-word rule). The record is 1077 of 1077, anchors 1077 of 1077 exactly once.

**Not verified (at the time; settled by the probe below, run 47386164187).** In a browser, and on the deployed page: no probe reads a Serie A Dossier, and the suite holds the logic against the real capture, not the rendered page. The `teams` list in the NBA, NHL, NFL and MLS builders: no real table of those has a pair, so a mutation giving them `[ r.Team ]` would survive, and none was added (a check that cannot fail does not go in). It is the same call the soccer builder makes, which is checked.

## The Serie A Dossier probe (slice 4g, 2026-12-04)

Owner: "yes, write the Serie A probe" (after the Milan fix, whose "Not verified" above named exactly this gap).

**What it reads.** `scripts/tonight-seriea-dossier-probe.mjs`, run by `.github/workflows/tonight-seriea-dossier-probe.yml` (dispatch only, 15 minutes, record `outbox/tonight-seriea-dossier-probe-latest.json`). Against the DEPLOYED page it picks the first drawn Milan row, the first drawn Inter Milan row and one control Serie A row, opens each Dossier, and checks (1) the standings block's `Table` row against an oracle read from the relay's own Serie A table, by team id and else by exact name, (2) the goals block, (3) on the Standings tab's Serie A table, that the Tonight pill on the Milan row and on the Inter Milan row each point at their own game. Days searched: tomorrow, today, then back `PROBE_LOOKBACK` days (default 10), because the relay may hold no Serie A game for today or tomorrow (the 2026-12-03 capture had none for 12-01..12-06). Verdicts: `NO-GAME`, `FAIL`, `NO-MILAN-GAME` (opened games, none naming either club: the fix was not exercised), `NAMED` (every block either shows rows or says why, but something is unexplained), `PASS`. Exit 0 only on `PASS`. A goals block saying the slate row "carries no team ids" on a pick that really lacks an id is `NAMED-NO-IDS` and does not withhold `PASS` (the 2026-11-28 Inter Milan v Genoa row has none, so without this every run that picked it would be `NAMED`).

**Checked how.**

- Pure logic: `--self-test` (in the gate's `harness-self-tests` row), with three MUST-FAIL rows that assert the self-test refuses deliberately wrong expectations. 23 breaks of the probe's own functions, each made on a copy with the anchor asserted unique: 23 of 23 turned the self-test red, by assertion not by crash (two first went red by crashing on `null`, which proves nothing; the assertions were changed to `?.` and the breaks rerun).
- Browser half, on the page this repo builds (`scripts/seriea-probe-dryrun.mjs`, the relay mocked from the real captures of 2026-12-03 and the real Serie A table): **PASS** on the current build (Milan `#4`/Inter Milan `#3` equal the oracle, both pills right in both directions, control Lecce v Atalanta `#15`/`#10`). **FAIL** on a build of `4057b19`, the commit before the fix: Milan's standings block said "Standings unavailable: Serie A standings (Milan names more than one row of the table)", Inter Milan's said the same, and the pills were WRONG both ways (the Inter Milan row carried the Milan game id and the reverse). So the browser half can fail on the original defect, not only pass on the fixed one.

**A defect the probe's own run found, not fixed here: a `?game=<id>` deep link whose id contains a space does not open the Dossier.** `Desk.queryParamFrom` returns the value percent-encoded and `Program.fs` (the `queryParam "game"` read) hands it to `Scoreboard.jumpToGame` / `DossierView.openGame` undecoded, so `Serie A_2026-11-30_e401875095` arrives as `Serie%20A_...` and matches no card. Measured on the built page, same mocked day, drawer open or not after 20 s (artifact: the four lines below, from `node deeplink-probe.mjs` run in the session scratchpad, not committed):

    Serie A (id has a space)  link   opened false   ?date=2026-11-30&game=Serie%20A_2026-11-30_e401875095
    Serie A (id has a space)  click  opened true    (same URL; the page writes the encoded id itself)
    MLS (id has none)         link   opened true    ?date=2026-12-02&game=MLS_2026-12-02_e401933719
    MLS (id has none)         click  opened true

It reaches every sport label with a space (Serie A, La Liga, Ligue 1, and any other such label) and a reload or share of the URL the page itself writes when a Dossier opens. The probe opens each pick by deep link first and records `deepLinkOpened`, then falls back to clicking the card, so the run records the defect each time without being blocked by it. Fix and done condition: slice 4h below.

**Not verified, and what would settle each.**

- ~~Whether the LIVE relay still serves a past day's Serie A rows.~~ Settled by the first runner run (below): it does, for 5 of the 12 days searched.
- ~~Whether the deployed page is this build.~~ Settled: the record's `siteVersion` is `a938d8d628ac11916f6810dfcc83d9aeccead529`, the Milan fix.
- Live ESPN behaviour the captures do not show (a table fetch that fails, a table whose names differ from the 2026-12-03 capture). The dry run mocks one real table.
- Other browsers and widths: one Chromium, 1280 px wide.
- The 23 breaks cover the pure functions. The browser half's selectors are checked by the pre-fix FAIL, which breaks the page rather than the probe, not by breaking each selector.

### The first live run (probe run 47386164187, probe at `9b7240e`, live page `a938d8d628ac11916f6810dfcc83d9aeccead529`, record `abe8868`): PASS

Dispatched from `9b7240e`, the day the probe landed (2026-12-04). Every step green, the probe step exited 0, and the manifest says `verdict: PASS`. Coverage as the manifest prints it: opened 3 of 11 Serie A rows on the relay's slate over 12 days (2026-11-24 to 2026-12-05); rows naming Milan 1, naming Inter Milan 1, both drawn.

| game | day | standings | `Table` cells vs the relay-table oracle | goals block | pills (Milan / Inter Milan rows) |
|---|---|---|---|---|---|
| Cagliari v Milan | 11-30 | ROWS | `#12`, `#4` = oracle `12`, `4`: OK | ROWS | OK: Milan's row carries this game, Inter Milan's carries none |
| Inter Milan v Genoa | 11-28 | ROWS | `#3`, `#11` = oracle `3`, `11`: OK | NAMED-NO-IDS ("the slate row carries no team ids", as predicted) | OK: Inter Milan's row carries this game, Milan's carries none |
| Bologna v AS Roma (control) | 12-04 | ROWS | `#9`, `#2` = oracle `9`, `2`: OK | ROWS | not applicable |

That is the Milan fix read on the deployed page: each club places on its own row (`#4` and `#3`, the numbers the 2026-12-03 capture gives), and each pill points at its own game in both directions. Days with a Serie A row on the relay's slate: 11-27 (1), 11-28 (3), 11-29 (4), 11-30 (2), 12-04 (1); the other seven days the relay's slate held none (123, 55, 111, 114, 41, 46 and 37 rows in all, none Serie A). I do not know whether Serie A played on those days, only that the slate held no row for it.

**The deep-link defect, now measured live:** `deepLinks` in the record has `opened: false` for all three picks (ids `Serie A_2026-11-30_e401875019`, `Serie A_2026-11-28_e401874977`, `Serie A_2026-12-04_e401874984`), and every Dossier was then opened by clicking the card. The live page has the defect the built page has. Fixed in slice 4h below.

**Still not verified:** other browsers and widths (one Chromium, 1280 px); any day outside the window; Serie A rows on a day the relay holds more than two Milan-named games (here: one each); a live table fetch that fails (the run's table read was fine).

## The `?game=` deep link opens ids with a space (slice 4h, 2026-12-04)

Owner: "formulate a plan and close this out fully ASAP", after the report above offered this fix ("Say 'fix the deep link' to start").

**Cause (measured, then read).** The page writes `game=Serie A_2026-11-30_e401875095` (`Desk.withQueryParam` writes the raw id); the browser stores it as `game=Serie%20A_...`; `Desk.queryParamFrom` returned that stored value still encoded, so `Scoreboard.jumpToGame` and `DossierView.openGame` were handed an id no card carries. Ids of 15 sport labels exist in the 600 captured ids; the labels with a space are Serie A, La Liga, Ligue 1, EFL Championship, EFL League One and EFL League Two, so the defect reached every one of them. No captured id carries a character outside letters, digits, space, `_`, `.` and `-`.

**Change: one reader.** `Desk.queryParamFrom` returns the value through `decodeURIComponent`. `parseQueryPairs` stays raw, because `withQueryParam` and `withoutQueryParam` write the pairs back and decoding there would corrupt a value holding `&` or `=`. A malformed escape (`%zz`) cannot be decoded and comes back as written, which is what the reader returned for every value before this change: the caller's own check names it (a bad `?date=` is a named error), where dropping it would silently show today's slate. That is a choice, recorded as one: the alternative is a named error from the reader itself. Callers of `queryParamFrom`: the `queryParam` helper (`date`, `data`, `draw`, `season`, `lens`, `game`) and `Scoreboard`'s `sport`; a value with no `%` comes back unchanged, so none of them changes unless its value carries an escape.

**Checked how.**

- Suite 1230 to 1235. Five rows, two red before the fix and green after (the decoded value, and the id `Dossier.openedSearch` writes read back after the browser's `%20`, which is modelled by a replace, not run), and three that hold both ways and guard the edges: no escape stays as written, a malformed escape stays as written, and the value is decoded once (`%2520` reads `%20`).
- Mutations: 4 run, 4 CAUGHT (3 new: decode removed, malformed escape drops the parameter, decoded twice; and `tonight-query-exact-key-substring` re-anchored on the changed line). A fourth new variant, a malformed escape that throws, CRASHED the whole suite instead of failing a named row, which the checker does not count as a catch (a crash with no failing row), so it is not in the table. The record is 1080 of 1080, anchors 1080 of 1080 exactly once.
- The probe now enforces the link: a pick whose `?game=` link opened nothing is a FAIL (it was only recorded). Self-test with two new rows; 24 breaks of the probe's own functions, 24 of 24 caught. On the built page with the fix: PASS, `deepLinkOpened` true on all three picks. On a build with the decode removed (the mutation applied, built, restored byte-identical): FAIL, `deepLinkOpened` false on all three while standings, placement and pills still read OK, so the FAIL is this clause alone.

**Live (probe run 47393321629, probe at `f463336`, live page `f46333690048980f98d043c765a14a84dc4c9e2e`, record `bf8f15d`): PASS, and the done condition holds.** `deepLinks` in the record: `opened: true` for all three picks (`Serie A_2026-11-30_e401875019`, `Serie A_2026-11-28_e401874977`, `Serie A_2026-12-04_e401874984`), where run 47386164187 had `false` for the same three. Standings ROWS and placement OK on all three, pills OK on both Milan games, goals ROWS, NAMED-NO-IDS and ROWS as before. The deploy of `f463336` is `deploy.yml` completed/success, and the record's `siteVersion` is that commit.

**Not verified at all:** a malformed escape in a browser (the suite holds it, no probe loads such a URL); other browsers (one Chromium, 1280 px); a deep link to a sport label other than Serie A on the live page (La Liga, Ligue 1, the EFL labels share the cause and the fix, the probe reads only Serie A).

## Slice 5: college football ratings from the relay's CFB board (relay plan item 4, 2026-12-04)

**Task.** The owner chose options A, B and C for item 4 (2026-12-03: "Option A, B and C for item 4"; "#3 yes all three") and said "all of this should have been on tonight not jubilant bassoon". The relay half is field-relay-nba `d33d90c` (`GET /v2/games?sport=cfb&date=` now carries, per side, `teamId` and `cfbd {elo, spRating, spRank, fpi} | null`, and an envelope `cfbd` block with the vendor's credit line; the shape is in that repo's `CONTRACTS.md`). This page is the consumer, built second (ATOMIC-A) and committed only after the relay's live check.

**What was built.** `src/Cfb.fs` (new; `Cbb.fs`'s sibling, written the same way so the two boards fail the same way, with one difference: every CFB game is drawn, so there is no `applyToSlate` and nothing in the module can hide a card). Its `decode` is strict: a side without a `cfbd` key when the envelope says the values were attached, a value of the wrong kind, an `ok` block with no credit line, or one event listed twice is an ERROR that says so. `Block` is `Attached of credit * at | NotAttached of why | NotServed | NotLoaded of why`; `NotLoaded` is made by the page (the request failed, or the body did not decode) and is never returned by `decode`. Consumers: `Splits.cfbValuesFor` (Dossier "Ratings" block: Elo as a whole number, SP+ rating and FPI signed with one decimal, the vendor's own SP+ rank as `#n`; no rank is computed here, none made up), `DossierView.fs`, `StatsView.fs` (four ratings rows before the ESPN rows, tagged `CollegeFootballData.com`, the full credit in the tag's title), `Program.fs` (one board read per viewed day when the slate holds a CFB game; none otherwise). A side the vendor has no team for says "not in the vendor's ratings"; a value the vendor did not send says "not sent". A board that cannot be read says so in words on both surfaces (`the board did not load: <why>`); it is never reported as "the relay attached none".

**Checked, each to fail first (Rule 90).**

- Suite: 1242 of 1242. The CFB groups cover decode (every shape the relay's contract refuses, and what it allows), `valuesFor`, `creditOf`, the printing, `cfbValuesFor`'s four block cases, and the Stats rows.
- Mutations: 12 new `tonight-cfb-*` entries and 4 existing entries re-anchored where the Stats card's CFB lines moved; all 16 CAUGHT in a Claude Code container on the uncommitted tree (`outbox/mutation-latest.json`: 1092 of 1092 recorded, `scripts/mutation-record-check.mjs`: 0 problems). This is a local record, not a full 14-shard run: the owner-only decision on re-recording all shards (Actions budget) stands.
- Browser (`scripts/render-check.mjs`, against a mocked relay answered from real captures; as first written the CFB board was SYNTHETIC (four invented numbers per side) and the count 343. SUPERSEDED later the same day: the gate serves the relay's REAL board of 2026-12-04 and has 346 checks, see `outbox/cc-session-2026-12-04-cfb-board-capture.md`; the figures in this bullet's last sentence are the older run's): the Stats card (four ratings rows, then eleven ESPN rows), the Dossier "Ratings" block, one board read per viewed day, the board down (HTTP 502) on both surfaces, and a slate with no CFB game asking no cfb board. Broke on purpose: with the board-did-not-load case reported as "attached none" and the home and away values swapped, exactly four checks went red (339 of 343), the source restored byte-identical and the page rebuilt.
- Gate: `confidence 100% (14 of 14 rows) PASS` on the uncommitted tree, with `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium`.
- The deployed page: `scripts/tonight-cfb-dossier-probe.mjs` (dispatch-only workflow `tonight-cfb-dossier-probe.yml`; 13 breaks of its own functions in `scripts/mutate-tonight-cfb-dossier-probe.mjs`). It reads the live relay's board for the day, opens the Dossier of CFB games on the deployed page and compares what it shows with the board's own values.

**Not verified at all (kept here, not argued away).** (CORRECTED 2026-12-04, after probing `test/fixtures/`: this sentence first said no real CFB capture exists there, which is false. Real captures of 2026-12-04 exist for the relay's `/context/date` (`context-2026-12-04-cfb-subset.json`: five games, among them Jax State @ Liberty, Louisiana Tech @ GA Southern and Texas Tech @ Utah), for ESPN's CFB standings (`standings-cfb-2026-12-04-subset.json`) and for the Liberty summary (`summary-college-football-401869535-subset.json`), and the browser gate renders them.) What did NOT exist, when this was first written, was a capture of the relay's CFB BOARD, `GET /v2/games?sport=cfb`, the endpoint that carries the vendor values: no fixture held a `cfbd` key, so the board the browser gate served was synthetic. (CLOSED later the same day: the board for 2026-12-04 is captured, `outbox/captures/cfb-board-2026-12-04.json`, `capture-cfb-board.yml` run 47433044523, under the owner's ruling "the board snapshot qualifies, decide from there", and the browser gate serves it: `outbox/cc-session-2026-12-04-cfb-board-capture.md`.) The relay's `cfbdBoardValues` rejection handler is not exercised by any check. The relay's three vendor questions (Decision 3 of `outbox/cfbd-terms-read-20261203.md` there) are unanswered by CollegeFootballData.com, and whether four numbers per team are "reasonable portions" under the vendor's Terms is Rule 45: a human.

**Relay half, live (2026-12-04): `cfb-live-verify.yml` run 47418358296 on the relay's deployed `main` (deploy run 47411989396, success on every step, including the STRUCTURAL 6 step that timed out in run 47342490571): 7 of 7 PASS** (`outbox/cfb-live-verify-latest.txt` in field-relay-nba): 53 games on 2026-11-28, 106 of 106 sides carrying a `teamId`, `cfbd` attached on all 106 sides with all four numbers (the four FCS sides measured earlier were not on that day's board), a second read identical, the NFL board untouched, the vendor key in no response. Coverage as the artifact prints it: one day, three relay responses, no judgment of the vendor's own numbers. The first deploy of `d33d90c` (run 47406254681) failed at the absence-collapse ratchet on `scripts/cfbd-source-probe.mjs` (an earlier commit of the same session; script-only pushes do not deploy, so the site had never been scanned); fixed in `2c606b6` and the ratchet re-run green. 
**Page half, live (2026-12-04): `tonight-cfb-dossier-probe.yml` run 47419780187, probe at `ffa5ef0`, deployed page `ffa5ef0c62fd950bbc7dba5c342da0494dd8b248` (deploy run 47419488127; record `outbox/tonight-cfb-dossier-probe-latest.json`, commit `9602409`): verdict PASS.** The probe read the relay's own board for each day first, then opened the Dossier on the deployed page by `?game=` link: Liberty v Jax State and GA Southern v Louisiana Tech (2026-12-04; real games, the relay's board `ok:true`, 10 of 10 sides joined) each drew the Ratings block with four rows for both sides, the credit line `Data provided by CollegeFootballData.com.` and no note, and `ratings: ROWS-MATCH` against the board's values (Liberty Elo 1819 against Jax State 1497, SP+ +19.7 and +5.1, ranks #14 and #49, FPI +4.4 and -5.1; GA Southern 1723 against Louisiana Tech 1549). Coverage as the record prints it: 2 of 74 CFB rows over 12 days (2026-11-24 to 2026-12-05); all 74 had a card on the page. NOT checked: every other CFB game, the Stats card's rows on the live page, other sports, other browsers, phone widths, and a side the vendor has no team for (0 of 74 rows had one in the window, so that branch is held by the suite and the browser gate only). **Update 2026-12-04 (later): the Stats card's four ratings rows ARE now checked on the live page**, by the same probe extended in `ae270ef`: run 47446803782, verdict PASS, `stats: STATS-MATCH` for both games (record commit `fcfaff1`; detail in `outbox/cc-session-2026-12-04-cfb-board-capture.md`, Slice 3). Still NOT checked live: the Stats card's standings and points rows and the no-vendor-team side.

## Still to do

Slices 1 (NFL), 2 (ESPN match summary), 3 (soccer), 4 (college football and basketball) and 5 (college football ratings) are built. The relay items 2 to 6 are built and live-verified (items 2, 3, 5 on 2026-12-03, item 6 and item 4 on 2026-12-04). Open, and not this session's to close: (1) time-gated: the armed tasks for 2026-12-06 14:00 UTC (the CFB seeder note) and 2026-12-07 09:00 UTC (the first Monday recent-EPA run is 2026-12-07 07:30 UTC); (2) owner decisions: a Standings `L5` column (no slate-wide source), whether to spend runner minutes on a full 14-shard mutation re-record, and CollegeFootballData.com's three vendor questions plus whether four numbers per team are "reasonable portions" under its Terms (Rule 45: a human).
