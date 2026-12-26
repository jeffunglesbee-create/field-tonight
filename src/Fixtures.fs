module Fixtures

// PORTED from field-laboratory's src/Fixtures.fs, trimmed to the captures the ported suite groups read (statsapi schedule, tennis live, tennis draw, the EPL table). The
// NHL and BSD-flow captures are not here because no module that reads them is. The files are copied from the laboratory's `data/` into `test/data/`.

open Fable.Core

// Real captures, read at run time rather than embedded as literals.
//
// An embedded copy is a second source of truth that drifts silently: the file
// on disk is what every other check decodes, and a literal pasted in here would
// go on passing after that file changed. `generate-scouting.mjs --check` exists
// because generated source can be hand-edited; this is the same hazard with the
// direction reversed.
//
// WHY THE BYTES ARE HANDED IN RATHER THAN READ HERE
//
// This module used to call `readFileSync` from `node:fs` directly, which made it
// node-only, which made `Suite.fs` node-only, which is why the suite compiled
// BELOW `Program.fs` and could never appear on the page. 146 checks, each
// carrying a counterexample, ran in a terminal and landed in an outbox file; a
// visitor to the laboratory saw a scoreboard.
//
// The import is the only thing that was node-specific. Everything else here is
// string arithmetic. So the read is inverted: a host LOADS the bytes and this
// module reads them from the registry below. `FixturesNode.fs` fills it with
// `readFileSync` for `VerifyMain`; `SuiteView.fs` fills it with `fetch` for the
// browser — the SAME files either way, `data/*.json`, which `build-site.mjs`
// copies to `public/data/`. The principle in the paragraph above is unchanged:
// still read at run time, still one source of truth, still no literal here.
//
// The fixtures are FUNCTIONS rather than values for the same reason. A
// module-level `let x = read "..."` evaluates when the module is imported, and
// in a browser that is before any fetch has resolved.

/// The captures, by path. Empty until a host fills it.
let mutable private loaded : Map<string, string> = Map.empty

/// Every file this module needs. A host loads these and no others; naming them
/// here rather than at each call site means a host cannot fill three of four and
/// discover the fourth only when a row throws.
let paths =
    [ "fixtures/nba-stats-leaders-season-2026-27-20261130.json"
      "fixtures/nba-stats-leaders-career-20261130.json"
      "fixtures/gio-nba-401910172-final.json"
      "fixtures/gio-cfb-401874413-live.json"
      "fixtures/gio-nhl-2026020590-final.json"
      "fixtures/gio-mlb-401908045-final.json"
      "fixtures/standings-nba-2026-11-30.json"
      "fixtures/standings-nhl-2026-11-30.json"
      "fixtures/nhl-team-summary-2026-11-30.json"
      "fixtures/standings-ucl-2026-11-30.json"
      "fixtures/standings-mls-2026-11-30.json"
      "fixtures/efl-listings-2026-12-01-1722Z.json"
      "fixtures/efl-listings-2026-12-05-1734Z.json"
      "fixtures/efl-listings-2026-12-13-0041Z.json"
      "fixtures/efl-listings-2026-12-13-0209Z.json"
      "fixtures/picks-recorded-2026-12-18.json"
      "fixtures/picks-reconstructed-2026-12-12.json"
      "fixtures/standings-eng1-2026-12-01.json"
      "fixtures/standings-eng2-2026-12-01.json"
      "fixtures/standings-eng3-2026-12-01.json"
      "fixtures/standings-eng4-2026-12-01.json"
      "fixtures/standings-eng1-2026-12-03.json"
      "fixtures/standings-esp1-2026-12-03.json"
      "fixtures/standings-ger1-2026-12-03.json"
      "fixtures/standings-ita1-2026-12-03.json"
      "fixtures/standings-fra1-2026-12-03.json"
      "fixtures/fpl-bootstrap-static-2026-12-03-subset.json"
      "fixtures/fpl-fixtures-2026-12-05.json"
      "fixtures/standings-uel-2026-12-05.json"
      "fixtures/standings-uecl-2026-12-05.json"
      "fixtures/schedule-uefa.champions.json"
      "fixtures/schedule-uefa.europa.json"
      "fixtures/schedule-uefa.europa.conf.json"
      "fixtures/nfl-team-epa-2026-12-03.json"
      "fixtures/nfl-team-epa-recent-2026-12-03.json"
      "fixtures/nfl-ngs-passing-2026-12-03.json"
      "fixtures/nfl-ngs-rushing-2026-12-03.json"
      "fixtures/nfl-ngs-receiving-2026-12-03.json"
      "fixtures/nfl-injuries-2026-12-03.json"
      "fixtures/standings-nfl-2026-12-03.json"
      "fixtures/context-2026-12-03-epl-subset.json"
      "fixtures/context-2026-12-03-nfl-subset.json"
      "fixtures/context-2026-12-04-cfb-subset.json"
      "fixtures/context-2026-12-04-cbb-subset.json"
      "fixtures/synthetic-ratings-rows.json"
      "fixtures/standings-cfb-2026-12-04-subset.json"
      "fixtures/standings-cbb-2026-12-04-subset.json"
      "fixtures/summary-college-football-401869535-subset.json"
      "fixtures/summary-eng.1-401878749-subset.json"
      "fixtures/summary-eng.1-401878750-subset.json"
      "fixtures/summary-eng.1-401879217-subset.json"
      "fixtures/summary-eng.2-401880128-subset.json"
      "fixtures/summary-mens-college-basketball-401926079-subset.json"
      "fixtures/summary-mens-college-basketball-401909569-subset.json"
      "fixtures/summary-esp.1-401882700-subset.json"
      "fixtures/summary-fra.1-401876389-subset.json"
      "fixtures/summary-ger.1-401884727-subset.json"
      "fixtures/summary-ita.1-401875019-subset.json"
      "fixtures/summary-nfl-401873086-subset.json"
      "fixtures/summary-nfl-401873094-subset.json"
      "fixtures/summary-nfl-401873096-subset.json"
      "fixtures/summary-usa.1-401933715-subset.json"
      "fixtures/bsd-flow-finished-stats.json"
      "fixtures/bsd-flow-finished-incidents.json"
      "data/statsapi-schedule-2026-06-29.json"
      "data/tennis-live.json"
      "data/tennis-draw.json"
      "data/standings-eng1-2026-11-08.json"
      // the zone maps the site SHIPS, not copies of them (site/cfb-map/, joined into public/cfb-map.json by build-site)
      "../site/cfb-map/401874415.json"
      "../site/cfb-map/401874416.json"
      "../site/cfb-actual/2026-12-24.json"
      "fixtures/bsd-209689-shotmap.json"
      "fixtures/bsd-209689-incidents.json" ]

/// Hand this module a file's bytes.
let load (path: string) (text: string) = loaded <- Map.add path text loaded

/// THROWS rather than returning "" for a file nobody loaded.
///
/// An empty string decodes to nothing, every row over it reports a clean
/// failure, and the suite would read as 146 real results about a payload that
/// was never there. This repo has shipped three blank artifacts on exactly that
/// shape. A thrown error names the file.
let private read (path: string) : string =
    match Map.tryFind path loaded with
    | Some text -> text
    | None ->
        failwithf "fixture not loaded: %s — a host must call Fixtures.load for every path in Fixtures.paths before the suite runs" path

/// The EPL table, byte for byte as the relay's
/// `/espn-standings/soccer/eng.1/standings` served it at 2026-11-08T16:33:04Z (its
/// own `x-field-served-at`; `data/PROVENANCE.md` has the rest). Twenty clubs, every
/// stat the model reads present on all of them, no deductions.
///
/// THE TABLE ALREADY CONTAINS THE FINISHED MATCHES OF THAT DAY and not Man Utd v
/// Aston Villa (kicked off 16:30Z; both clubs stand at 9 played, the other
/// eighteen at 10). A check that pairs this table with an older fixture is
/// pairing a forecast with its own hindsight, which is why the card checks below
/// build their fixtures at instants AFTER this capture's own date.
let standingsEng1 () : string = read "data/standings-eng1-2026-11-08.json"
/// One shipped zone map by its ESPN event id, byte for byte as field-laboratory's runner printed it (site/cfb-map/).
let zoneMap (gameId: string) : string = read (sprintf "../site/cfb-map/%s.json" gameId)
/// The comparison of 2026-12-24's two games with their maps, as the laboratory's runner printed it.
let zoneActual () : string = read "../site/cfb-actual/2026-12-24.json"

/// Real relay captures of 2026-11-30 for Phase E multi-league tables and Gate C matchup splits.
let standingsNba () : string = read "fixtures/standings-nba-2026-11-30.json"
let standingsNhl () : string = read "fixtures/standings-nhl-2026-11-30.json"
let nhlTeamSummary () : string = read "fixtures/nhl-team-summary-2026-11-30.json"
let standingsUcl () : string = read "fixtures/standings-ucl-2026-11-30.json"
let standingsMls () : string = read "fixtures/standings-mls-2026-11-30.json"

/// Real relay captures of 2026-12-03 for the NFL consumers (`outbox/captures/20261203T2106Z/`, taken on a runner by `capture-feeds.yml`, run 47203030698): the six `/nflverse/` files the
/// Dossier's NFL blocks read (all `x-source: r2`) and ESPN's NFL standings, whose 32 abbreviations and names `Nfl.clubs` must equal.
let nflTeamEpa () : string = read "fixtures/nfl-team-epa-2026-12-03.json"
let nflTeamEpaRecent () : string = read "fixtures/nfl-team-epa-recent-2026-12-03.json"
let nflNgsPassing () : string = read "fixtures/nfl-ngs-passing-2026-12-03.json"
let nflNgsRushing () : string = read "fixtures/nfl-ngs-rushing-2026-12-03.json"
let nflNgsReceiving () : string = read "fixtures/nfl-ngs-receiving-2026-12-03.json"
let nflInjuries () : string = read "fixtures/nfl-injuries-2026-12-03.json"
let standingsNfl () : string = read "fixtures/standings-nfl-2026-12-03.json"

/// The relay's `/context/date/2026-12-03`, cut to ONE slate row each with `scripts/subset-fixture.mjs` (the row is the capture's own, every key kept): the Spurs v Fulham row (EPL_2026-12-03_e401878749,
/// team ids 367 and 370) and the Chiefs at Rams row (NFL_2026-12-03_e401873096, team ids 14 and 12), the games two of the summaries below are about.
let contextEplSubset () : string = read "fixtures/context-2026-12-03-epl-subset.json"
let contextNflSubset () : string = read "fixtures/context-2026-12-03-nfl-subset.json"

/// The relay's `/context/date/2026-12-04?include=cbb`, cut to the slate rows of one college sport (every key of every row kept, `scripts/probe-college.mjs`): five college football games (Jax State at Liberty, Louisiana
/// Tech at GA Southern, Texas Tech at Utah, San Diego St at Boise St, N Dakota St at New Mexico) and six college basketball games (Jarvis Chrstn at Prairie View among them: its visitor is not in the table).
let contextCollegeSubset (key: string) : string =
    match key with
    | "cfb" | "cbb" -> read (sprintf "fixtures/context-2026-12-04-%s-subset.json" key)
    | other -> invalidArg "key" (sprintf "no college slate fixture for %s" other)

/// The relay's `/espn-standings/<sport>/<league>/standings` as served on 2026-12-04 (`College.route`: football 2,590,530 bytes and 138 teams, basketball 6,139,108 bytes and 365), cut by `scripts/probe-college.mjs` to
/// the entries of the teams of the fixture rows above, padded to 12 with the table's first entries in document order; every kept entry VERBATIM (all its stats, with every `type` the college tables repeat a stat
/// under) and the group structure kept, the 25-season history dropped. It is a SUBSET: a rank taken over it is "of 12", where the live table is "of 138" and "of 365". The CBB subset holds eleven of the twelve teams its rows
/// name (Jarvis Chrstn, the visitor at Prairie View, is not in the live table either). `key` is "cfb" or "cbb".
let collegeTable (key: string) : string =
    match key with
    | "cfb" | "cbb" -> read (sprintf "fixtures/standings-%s-2026-12-04-subset.json" key)
    | other -> invalidArg "key" (sprintf "no college table fixture for %s" other)

[<Emit("JSON.stringify(JSON.parse($0)[$1][$2])")>]
let private pickJson (text: string) (side: string) (part: string) : string = Fable.Core.Util.jsNative

/// The vendor's rating rows for one side of a game in the relay's shape, with INVENTED values (`scripts/make-synthetic-ratings-rows.mjs`; the file says why they are not a capture): `side` is "home" or
/// "away". `syntheticAdjusted` is the `/ratings/adjusted` row (a college basketball side's `adjusted`); `syntheticRatings` is the six college football files (a side's `ratings`). Each is JSON text.
let syntheticAdjusted (side: string) : string = pickJson (read "fixtures/synthetic-ratings-rows.json") side "adjusted"
let syntheticRatings (side: string) : string = pickJson (read "fixtures/synthetic-ratings-rows.json") side "ratings"

/// The independent oracle for those rows: every leaf of one of them as `path<TAB>printed`, found by a JavaScript walk that does not use `VendorTree` (a number printed with at most three decimals and
/// trailing zeros dropped, null as `not sent`, a string as it is), in the order the JSON gives them.
[<Emit("(function (t) { var out = []; (function w(o, p) { Object.keys(o).forEach(function (k) { var v = o[k], q = p ? p + '.' + k : k; if (v !== null && typeof v === 'object') w(v, q); else out.push(q + '\\t' + (v === null ? 'not sent' : typeof v === 'number' ? (function (s) { s = s.indexOf('.') >= 0 ? s.replace(/0+$/, '').replace(/\\.$/, '') : s; return s === '-0' ? '0' : s })(v.toFixed(3)) : String(v))) }) })(JSON.parse(t), ''); return out })($0)")>]
let leafOracle (json: string) : string[] = Fable.Core.Util.jsNative

/// ESPN's match summary for one game, as the relay served it on 2026-12-03 (`/espn-summary/sports/<sport>/<league>/summary?event=<id>`, captured on a runner, `outbox/captures/20261203T2106Z/summary-<name>.json`),
/// cut to the three top-level keys `EspnSummary` reads (`header`, `lastFiveGames`, `seasonseries`), each KEPT VERBATIM and every other key dropped; a key the capture does not have is not here either. `name` is
/// "<league>-<event>": nfl-401873096 (Chiefs at Rams, scheduled: lastFiveGames, no seasonseries), nfl-401873094 and nfl-401873086 (finished: neither), eng.1-401878749 (Spurs v Fulham) and ten more soccer games;
/// and, from 2026-12-04, the two college summaries read from ESPN by `probe-college` (`outbox/captures/probe-college/summary-cfb-401869535.json` and `summary-cbb-401926079.json`), cut the same way:
/// college-football-401869535 (Jax State at Liberty, scheduled: lastFiveGames, no seasonseries) and mens-college-basketball-401926079 (Jarvis Chrstn at Prairie View, scheduled: lastFiveGames, in which
/// Jarvis Christian's entry lists NO games in this capture, and no seasonseries); and, from the second live run of the college Dossier probe, mens-college-basketball-401909569 (Harvard at Duke, 2026-12-04, scheduled: lastFiveGames,
/// no seasonseries), read through the relay on a runner by `capture-summary` (`outbox/captures/capture-summary/summary-mens-college-basketball-401909569.json`, run 47364956190): Duke's fourth game, event 401909568 (a 77-63 win
/// over UConn at T-Mobile Arena), is listed with Duke as the AWAY side and `atVs` \"vs\", the first real `vs`-while-away the decoder met.
let espnSummary (name: string) : string = read (sprintf "fixtures/summary-%s-subset.json" name)

/// The names `espnSummary` has, in capture order.
let espnSummaryNames : string list =
    [ "eng.1-401878749"; "eng.1-401878750"; "eng.1-401879217"; "eng.2-401880128"; "esp.1-401882700"; "fra.1-401876389"; "ger.1-401884727"; "ita.1-401875019"; "nfl-401873086"; "nfl-401873094"; "nfl-401873096"; "usa.1-401933715"; "college-football-401869535"; "mens-college-basketball-401926079"; "mens-college-basketball-401909569" ]

/// The EFL US streaming listings, field-laboratory's capture of 2026-12-01 17:22Z (`data/efl-listings/2026-12-01-1722Z.json`, all seven sources `ok`), copied whole.
let eflListings () : string = read "fixtures/efl-listings-2026-12-01-1722Z.json"

/// The same capture a few days on, 2026-12-05 17:34Z (`data/efl-listings/2026-12-05-1734Z.json`, all seven sources `ok`), copied whole (sha256 24b61c48...ac03, identical to the laboratory's). The first
/// one whose Roku guide carries real EFL fixtures, titled "Sky Bet Championship: Middlesbrough vs Derby County" (not "EFL ..."): Middlesbrough v Derby County and Wolves v Southampton (Dec 5) and
/// Burnley v Preston North End (Dec 6). Roku has 12 programmes with both teams and Pluto 5 (Concacaf, UEFA women's and Serie A shows among them, with Pluto's team names carrying a show prefix).
let eflListingsGolazo () : string = read "fixtures/efl-listings-2026-12-05-1734Z.json"

/// Two captures of 2026-12-13 (`data/efl-listings/2026-12-13-0041Z.json` and `-0209Z.json` in field-laboratory, all seven sources `ok`), copied whole and byte-identical (cmp). They hold the Golazo guide's
/// HIGHLIGHT shows with both teams ("90 in 60" 60 minutes, "UCL Extended Highlights" 15 minutes) beside live matches (120 or 135): 0041Z has 12 Roku and Pluto rows with both teams, 3 of them highlight shows;
/// 0209Z has 13, 3 of them. Pinned by docs/CC-CMD-2026-12-13-efl-listings-highlight-show-filter.md.
let eflListingsHighlights0041 () : string = read "fixtures/efl-listings-2026-12-13-0041Z.json"
let eflListingsHighlights0209 () : string = read "fixtures/efl-listings-2026-12-13-0209Z.json"

/// Two saved days of picks, copied whole and byte-identical (cmp) from field-tonight's own `outbox/picks/`: the RECORDED day 2026-12-18 (written by `scripts/picks-record.mjs` from the deployed page, run
/// 50307841135; its file holds more than one record, the first is the pre-slate one) and the RECONSTRUCTED day 2026-12-12 (`src/PicksReconstruct.fs`, run 50317961802).
let picksRecorded () : string = read "fixtures/picks-recorded-2026-12-18.json"
let picksReconstructed () : string = read "fixtures/picks-reconstructed-2026-12-12.json"

/// The four English league tables as the relay served them on 2026-12-01 (`/espn-standings/soccer/eng.1..eng.4/standings`, captured on a runner by `capture-english-standings.yml`), WITH the
/// zone ESPN names on each entry. "eng.1" is the Premier League, "eng.2" the Championship, "eng.3" League One, "eng.4" League Two.
let englishTable (league: string) : string = read (sprintf "fixtures/standings-%s-2026-12-01.json" (league.Replace(".", "")))

/// A soccer league's table as the relay served it, by the ESPN league key the page reads (`Soccer.leagueOf`): the Premier League, La Liga, the Bundesliga, Serie A and Ligue 1 as captured on a runner on
/// 2026-12-03 (`outbox/captures/20261203T2106Z/standings-<key>.json`, copied whole), the other three English divisions as of 2026-12-01 (`englishTable`), and MLS and the UEFA league phase as of 2026-11-30.
let soccerTable (key: string) : string =
    match key with
    | "eng.1" | "esp.1" | "ger.1" | "ita.1" | "fra.1" -> read (sprintf "fixtures/standings-%s-2026-12-03.json" (key.Replace(".", "")))
    | "eng.2" | "eng.3" | "eng.4" -> englishTable key
    | "usa.1" -> standingsMls ()
    | "uefa.champions" -> standingsUcl ()
    | other -> invalidArg "key" (sprintf "no soccer table fixture for %s" other)

/// FPL's `bootstrap-static` as the relay served it on 2026-12-03 (`/fpl/bootstrap-static`, 1,816,842 bytes, captured on a runner: `outbox/captures/20261203T2106Z/fpl-bootstrap-static.json`), cut to the fields
/// `Fpl` reads: for each of the 20 clubs its `id`, `name` and `short_name`, and for each of the 677 players his `id`, `web_name`, `team`, `element_type`, `status`, `news`, `minutes`,
/// `goals_scored`, `expected_goals`, `expected_assists`, `expected_goal_involvements` and `form` (twelve of the 109 each player carries, and no other top-level key), every value KEPT AS THE CAPTURE HAS IT (the expected values and the form are strings there). No row is dropped.
let fplBootstrap () : string = read "fixtures/fpl-bootstrap-static-2026-12-03-subset.json"

/// FPL's `/fpl/fixtures` as the relay served it on 2026-12-05 (380 fixtures, captured on a runner: `outbox/season-probes-20261205T0432Z/fpl-fixtures.json`).
let fplFixtures () : string = read "fixtures/fpl-fixtures-2026-12-05.json"

/// UEFA Europa League and Conference League standings captured on 2026-12-05 (`outbox/season-probes-20261205T0432Z/`).
let standingsUel () : string = read "fixtures/standings-uel-2026-12-05.json"
let standingsUecl () : string = read "fixtures/standings-uecl-2026-12-05.json"

/// UEFA 2026-27 league-phase schedules from ESPN core API (`scripts/build-uefa-schedule.mjs --dry-run`).
let scheduleUcl () : string = read "fixtures/schedule-uefa.champions.json"
let scheduleUel () : string = read "fixtures/schedule-uefa.europa.json"
let scheduleUecl () : string = read "fixtures/schedule-uefa.europa.conf.json"

/// Production's recorded statsapi schedule response.
///
/// VERIFIED BYTE-IDENTICAL to the upstream blob (sha aba791bd…) rather than
/// trusted as transcribed — `git hash-object` on this file reproduces the sha
/// the relay reports for `docs/adapter-fixtures-mlb-ok.json` in
/// jubilant-bassoon. Transcription is how the Comerica timezone error got in;
/// a hash comparison is what makes it safe to do at all.
let statsapiSchedule () : string = read "data/statsapi-schedule-2026-06-29.json"

/// The same games, in the envelope the LIVE endpoint actually returns.
///
/// statsapi nests under `dates[].games`; the recorded fixture is of the
/// normalised form with `games` at the top level. Built here by re-wrapping the
/// real games array rather than by hand, so the nested test runs on the same
/// real data as the flat one and cannot quietly diverge from it.
[<Emit("JSON.stringify({ dates: [ { games: JSON.parse($0).games } ] })")>]
let private nestGames (json: string) : string = Fable.Core.Util.jsNative

let statsapiNested () : string = nestGames (statsapiSchedule ())

/// The nested envelope carrying a CHANGED record, so "these two decode to the
/// same thing" has an input for which it is false.
let statsapiNestedAltered () : string =
    nestGames ((statsapiSchedule ()).Replace("\"wins\": 39", "\"wins\": 40"))

/// stats.nba.com `leagueLeaders` through the relay, as the runner of 2026-11-30 read it (outbox/nba-stats-milestone-probe-latest.json): season 2026-27 totals (484 rows,
/// 30 teams) and career totals of the active players (566 rows), byte for byte.
let nbaLeadersSeason () : string = read "fixtures/nba-stats-leaders-season-2026-27-20261130.json"
let nbaLeadersCareer () : string = read "fixtures/nba-stats-leaders-career-20261130.json"

/// `GET /v2/gio` as the deployed relay served it on 2026-12-24: an NBA final (Pistons at Hawks) and an NHL final (nhl:2026020590), both read that day.
let gioNbaFinal () : string = read "fixtures/gio-nba-401910172-final.json"
let gioNhlFinal () : string = read "fixtures/gio-nhl-2026020590-final.json"
/// A baseball final (Brewers at Rays, 2026-10-27) with the basic and advanced team figures. NOT a deployed body: the relay's own Worker (commit 57635da61) run in Node
/// on 2026-12-24 against ESPN's real documents, with no archive bound.
let gioMlbFinal () : string = read "fixtures/gio-mlb-401908045-final.json"
/// A college football game read in play on 2026-12-23 (UTSA at Air Force, end of the third quarter), before the relay served team figures: it carries none.
let gioCfbLive () : string = read "fixtures/gio-cfb-401874413-live.json"

/// A real live tennis payload, captured 2026-09-06 from
/// `/bsd/tennis/matches/live` by `scripts/capture-tennis-fixture.mjs`.
///
/// 11 matches across US Open Men, an ATP Challenger and four UTR events; two
/// statuses (`live`, `interrupted`); two sets carrying a `tiebreak` array. The
/// capture REFUSES a payload where no match carries `sets_detail`, so this file
/// cannot become one that exercises the decoder against a shape it lacks.
let tennisLive () : string = read "data/tennis-live.json"

/// The tennis capture with one set corrupted to a score no set can hold.
///
/// DERIVED FROM THE FILE, never anchored to a value in it. The first version
/// hardcoded Mensik's 6-1 second set, which was correct for the capture taken at
/// 03:49 and meaningless by 05:55 — `capture-tennis-fixture.yml` overwrote the
/// fixture with a different eight matches and that set was gone. The row went
/// NO TEETH, which is the guard below doing its job, and the suite dropped to
/// 117/119.
///
/// The lesson is not "re-anchor it". It is that a check coupled to the CONTENTS
/// of a file some workflow rewrites will break every time that workflow runs,
/// and each break looks like a defect in the thing being tested. The mutation
/// has to be a function of whatever the file happens to contain.
///
/// So: the first `"p1"` value becomes 99. A completed set of 99-n is illegal at
/// any n, and a LIVE set is capped at 7, so this is a decode error wherever in
/// the array that set sits — no matter which matches were captured.
///
/// The guard stays. If `"p1":` is not present at all, this returns the ORIGINAL
/// string, the mutated and clean inputs become identical, and the row reports NO
/// TEETH. The harness cannot be told a mutation happened when it did not.
let tennisLiveCorrupted () : string =
    // Shadowed so the derivation below reads exactly as it did when this was a
    // value. The guard it documents is unchanged.
    let tennisLive = tennisLive ()
    let anchor = "\"p1\": "
    let i = tennisLive.IndexOf(anchor)
    if i < 0 then tennisLive
    else
        let valueStart = i + anchor.Length
        // The digits of that first p1 value, however many there are.
        let mutable j = valueStart
        while j < tennisLive.Length && System.Char.IsDigit tennisLive.[j] do j <- j + 1
        if j = valueStart then tennisLive   // no digits: not the shape we think
        else tennisLive.Substring(0, valueStart) + "99" + tennisLive.Substring(j)


/// A COMPLETE slam draw, captured 2026-09-06 from
/// `/bsd/tennis/draw?tournament=77&season=2026` by
/// `scripts/capture-tennis-draw.mjs`.
///
/// Roland Garros WTA 2026: 127 main-draw matches, 126 edges joined by winner
/// identity, champion Mirra Andreeva, zero anomalies. It was chosen because it
/// is the only one of the three editions the relay's verify run checks that is
/// canonical throughout — the capture REFUSES anything with fewer than seven
/// rounds, no champion, or no edges, so this file cannot quietly become a
/// partial draw that verifies four rounds and reads as seven.
let tennisDraw () : string = read "data/tennis-draw.json"

/// The captured draw with one match's round renamed to a qualifying round.
///
/// DERIVED FROM THE FILE, never anchored to a value in it — the same lesson
/// `tennisLiveCorrupted` records, learned the expensive way when a mutation
/// anchored to Mensik's 6-1 second set went NO TEETH the moment the capture
/// workflow ran again.
///
/// The first `"round": "` value, whatever it happens to be, becomes
/// `"Qualification Final"`. Qualifying is not part of the draw and `Draw.fs`
/// refuses it rather than dropping the row, so this is a decode error wherever
/// in the node list that match sits and whichever edition was captured.
///
/// The guard stays. If the anchor is absent this returns the ORIGINAL string,
/// the two inputs become identical, and the row reports NO TEETH. The harness
/// cannot be told a mutation happened when it did not.
/// INSIDE `nodes`, not the first match in the file. The first version anchored
/// on the first `"round": "` anywhere, which lands in the `rounds` SUMMARY
/// TABLE — a sibling of `nodes` that `decodeResponse` never reads. The payload
/// was mutated, the decode was unaffected, and the row reported NO TEETH.
///
/// That is the guard working exactly as designed, on exactly the mistake it was
/// written for: the mutation was applied and changed nothing the check could
/// see. A boolean would have said PASS.
let tennisDrawCorrupted () : string =
    let tennisDraw = tennisDraw ()
    let nodesAt = tennisDraw.IndexOf("\"nodes\":")
    if nodesAt < 0 then tennisDraw
    else
        let anchor = "\"round\": \""
        let i = tennisDraw.IndexOf(anchor, nodesAt)
        if i < 0 then tennisDraw
        else
            let valueStart = i + anchor.Length
            let close = tennisDraw.IndexOf("\"", valueStart)
            if close < 0 then tennisDraw
            else tennisDraw.Substring(0, valueStart) + "Qualification Final" + tennisDraw.Substring(close)


/// The captured draw with EVERY completed set changed to a score no set can end
/// on.
///
/// Different anchor from `tennisDrawCorrupted`, and deliberately so. That one
/// renames a round to break `Draw.decodeResponse`; this one corrupts SCORES to
/// break `Tennis.decodeDrawNodes`. One file feeds two decoders and each needs a
/// mutation its own decoder can see — a renamed round leaves every scoreline
/// intact and would go NO TEETH here.
///
/// EVERY set, not one, and the reason is a real row in the capture. The suite
/// row this falsifies asserts that MOST matches decode, not all: node 36028
/// carries `"tiebreak": [40, 15]` on a 6-4 set, and 40 and 15 are game points,
/// not a breaker. One vendor row is not a scoreline, `completedSet` refuses it
/// correctly, and a row asserting "all 127 decode" would be asserting something
/// false. So the assertion is a proportion — and a proportion cannot be
/// falsified by corrupting one set out of 127.
///
/// DERIVED FROM THE FILE. Every `"p1": n` after the `"sets"` key becomes 9: no
/// completed set ends at 9, and a live set is capped at 7, so it is illegal
/// wherever it sits. Anchored past `"sets"` so it cannot land in the `rounds`
/// summary table — the exact mistake `tennisDrawCorrupted` made and reported as
/// NO TEETH.
///
/// The guard stays. If the anchor is absent this returns the ORIGINAL string,
/// the two inputs become identical, and the row reports NO TEETH.
let tennisDrawSetCorrupted () : string =
    let tennisDraw = tennisDraw ()
    let setsAt = tennisDraw.IndexOf("\"sets\":")
    if setsAt < 0 then tennisDraw
    else
        let head = tennisDraw.Substring(0, setsAt)
        let tail = tennisDraw.Substring(setsAt)
        let anchor = "\"p1\": "
        let sb = System.Text.StringBuilder()
        let mutable i = 0
        let mutable hits = 0
        while i < tail.Length do
            if i + anchor.Length <= tail.Length && tail.Substring(i, anchor.Length) = anchor then
                let vs = i + anchor.Length
                let mutable j = vs
                while j < tail.Length && System.Char.IsDigit tail.[j] do j <- j + 1
                if j > vs then
                    sb.Append(anchor).Append("9") |> ignore
                    hits <- hits + 1
                    i <- j
                else
                    sb.Append(tail.[i]) |> ignore
                    i <- i + 1
            else
                sb.Append(tail.[i]) |> ignore
                i <- i + 1
        if hits = 0 then tennisDraw else head + sb.ToString()


/// One finished NHL regular-season game that went past regulation: its
/// play-by-play and its shift chart, captured verbatim by
/// `scripts/capture-nhl-fixture.mjs` (data/PROVENANCE.md names the game). The
/// capture workflow rewrites both files, so the rows over them are relational
/// and never anchored to a value inside them.

/// Real BSD finished-match shotmap and incidents capture (FC Augsburg 2-2 Bayern Munich, 41 shots).
let bsdShotmap () : string = read "fixtures/bsd-flow-finished-stats.json"
let bsdIncidents () : string = read "fixtures/bsd-flow-finished-incidents.json"

/// Chelsea 0-2 Aston Villa, 2026-12-21, with a red card at 55': `/bsd/events/209689/shotmap` and `/incidents` as the
/// relay served them at 2026-12-26T05:40:35Z, byte for byte.
let dismissalShotmap () : string = read "fixtures/bsd-209689-shotmap.json"
let dismissalIncidents () : string = read "fixtures/bsd-209689-incidents.json"
