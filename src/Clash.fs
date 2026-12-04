module Clash

open System
open Desk
open Standings

// Scout's Gate C: a MATCHUP CLASH. Owner ruling 2026-11-30 (`outbox/handoff-2026-11-30-spatial-desk-redesign.md` section 7.2), replacing the client's
// `deviation >= 0.25` rule. That rule was measured on this payload's real feeds (`outbox/gate-c-probe-latest.json`) to fire on 0 of 30 NBA teams
// (largest deviation 0.0852 points allowed, 0.0981 points scored) and on 0 of 32 NHL teams for penalty kill (0.2429): it could never say yes, so a gate built on
// it would have answered "no" to every game while looking like it had looked.
//
// What it asks instead is a thing a viewer can read: does one team's strength meet the other's strength or weakness, by rank?
//
//   NBA  a team's offence (points scored per game) against the other's defence (points allowed per game)
//   NHL  a team's power play against the other's penalty kill
//   NFL  a club's offense (EPA per play) against the other's defense (EPA per play allowed), nflverse, with games played from ESPN's standings (consumers slice 1d, 2026-12-04)
//   Soccer  a club's attack (goals for per game played) against the other's defense (goals against per game played), ESPN's league table, the clubs placed by the slate row's team ids (consumers slice 3d, 2026-12-04)
//
// QUALIFYING: the attacking side is in the top 5 of the league on its measure, and the defending side is either in the top 5 on ITS measure (strength against
// strength) or in the bottom 5 (strength against weakness). Both directions are tried. No score, no sum, no threshold on a composite: ranks and averages, each
// printed with its source (ESPN for NBA and soccer, NHL.com for NHL, nflverse for NFL; ADR-003). Pull only, like every Scout gate.
//
// EARLY-SEASON GUARD (not printed in the copy): a ranking over a handful of games is noise. A clash counts when BOTH teams have played at least MIN_GAMES, or when
// one of the two teams in the clash sits at least SIGMA standard deviations from the league mean on its measure (a real outlier is a clash at any game count).
//
// NOT-A-FALLBACK: "cannot tell" is its own answer. A feed that was not read, or could not be read, is `Cannot` with its reason, never a `NoClash`. A game whose
// teams are not found in the table is `Cannot` too (a spelling this module has never seen), not a "no".

/// A table that was read, or why it was not.
type Table<'a> =
    | Loaded of 'a
    | Failed of string

/// What the two relay feeds have said so far. `NotRead` until the page has asked.
type Feed =
    | NotRead
    | Answered of nba: Table<NbaRow list> * nhl: Table<NhlSummaryRow list>

/// What the NFL clash reads: the season EPA table (nflverse, `Nfl.fs`) and every club's games played (ESPN's standings, `Standings.nflFromString`: the EPA file carries plays, not games, and the
/// early-season guard is in games). Each fails on its own and is named. `NflNotRead` until BOTH have been asked for and answered (or failed): the gate says "not read yet", never "no".
type NflFeed =
    | NflNotRead
    | NflAnswered of epa: Table<Nfl.SeasonTable> * standings: Table<NflRow list>

/// A result as a table: the value, or why not.
let tableOf (r: Result<'a, string>) : Table<'a> =
    match r with
    | Ok v -> Loaded v
    | Error why -> Failed why

/// Decode the two bodies (or the reasons they were not fetched) into a Feed. Each table fails on its own: a good NBA table is not thrown away because the NHL one did not load.
let ofBodies (nba: Result<string, string>) (nhl: Result<string, string>) : Feed =
    let table (decode: string -> Result<'a, string>) (body: Result<string, string>) : Table<'a> =
        match body with
        | Error why -> Failed why
        | Ok text ->
            match decode text with
            | Ok rows -> Loaded rows
            | Error why -> Failed why
    Answered(table nbaFromString nba, table nhlSummaryFromString nhl)

/// The NHL's `seasonId` for the season a slate date belongs to ("2026-27" -> "20262027"), or None when the date is not an ISO date. Season boundaries are `Milestones.seasonOf`'s.
let nhlSeasonIdOf (isoDate: string) : string option =
    Milestones.seasonOf isoDate
    |> Option.bind (fun label ->
        match Int32.TryParse(label.Substring(0, 4)) with
        | true, start -> Some(sprintf "%d%d" start (start + 1))
        | _ -> None)

/// A rank band: the attacking side must be in the top TOP_N of the league on its measure.
let [<Literal>] TOP_N = 5
/// Games each team must have played for a rank to mean something, unless one of them is an outlier.
let [<Literal>] MIN_GAMES = 10
/// How far from the league mean (in standard deviations) a team must sit to count as an outlier at any game count.
let [<Literal>] SIGMA = 1.5

type Outcome =
    | Clash of text: string
    | NoClash of why: string
    /// The input is missing; names it.
    | Cannot of missing: string

/// Which kind of clash it is, strongest first: that order breaks a tie between two qualifying directions.
type Kind =
    | StrengthVsStrength
    | StrengthVsWeakness

/// How many rows are strictly BETTER than this one on a measure (so rank = this + 1, and ties share a rank).
let private better (higher: bool) (key: 'r -> float) (rows: 'r list) (row: 'r) =
    rows |> List.filter (fun r -> if higher then key r > key row else key r < key row) |> List.length

/// How many rows are strictly WORSE: fewer than TOP_N means "bottom 5".
let private worse (higher: bool) (key: 'r -> float) (rows: 'r list) (row: 'r) =
    rows |> List.filter (fun r -> if higher then key r < key row else key r > key row) |> List.length

let private zScore (key: 'r -> float) (rows: 'r list) (row: 'r) =
    let xs = rows |> List.map key
    let mean = List.average xs
    let sd = sqrt (xs |> List.averageBy (fun x -> (x - mean) ** 2.0))
    if sd = 0.0 then 0.0 else abs (key row - mean) / sd

/// Does a game's team name (`Raptors`, `Toronto Raptors`, `Stockport County`) name this table row (`Toronto Raptors`, `Stockport`)? Equal, or one is a whole-word suffix or whole-word PREFIX of the
/// other; nothing fuzzier. (The prefix case: ESPN's tables carry short names, "Stockport", where a slate carries "Stockport County"; `Tables.teamMatches` had the same gap, fixed 2026-12-01.)
let private sameTeam (gameTeam: string) (rowTeam: string) =
    let g = gameTeam.Trim().ToLowerInvariant()
    let r = rowTeam.Trim().ToLowerInvariant()
    g <> "" && r <> "" && (g = r || r.EndsWith(" " + g) || g.EndsWith(" " + r) || r.StartsWith(g + " ") || g.StartsWith(r + " "))

/// The single row a game's team name names, or why not. Exactly one: two matches or none is a name this module cannot place.
let findRow (teamOf: 'r -> string) (rows: 'r list) (name: string) : Result<'r, string> =
    match rows |> List.filter (fun r -> sameTeam name (teamOf r)) with
    | [ one ] -> Ok one
    | [] -> Error(sprintf "%s is not in the table" name)
    | _ -> Error(sprintf "%s names more than one row of the table" name)

/// "Miami Heat's", "Boston Celtics'": the possessive the copy needs, the ordinary way (the ruling's format `<Team>'s` does not say what to do for a plural).
let private possessive (name: string) = if name.EndsWith "s" then name + "'" else name + "'s"

/// One direction of one matchup: the attacker's strength against the defender's. None when it does not qualify.
let private direction
    (attack: 'r -> float) (defence: 'r -> float) (attackHigher: bool) (defenceHigher: bool)
    (gp: 'r -> int) (rows: 'r list) (a: 'r) (d: 'r) : (Kind * int * int) option =
    let aRank = better attackHigher attack rows a + 1
    let dRank = better defenceHigher defence rows d + 1
    let attackTop = aRank <= TOP_N
    let defenceTop = dRank <= TOP_N
    let defenceBottom = worse defenceHigher defence rows d < TOP_N
    let guard =
        (gp a >= MIN_GAMES && gp d >= MIN_GAMES)
        || zScore attack rows a >= SIGMA
        || zScore defence rows d >= SIGMA
    if not attackTop || not guard then None
    elif defenceTop then Some(StrengthVsStrength, aRank, dRank)
    elif defenceBottom then Some(StrengthVsWeakness, aRank, dRank)
    else None

/// Choose the single clash to report from the (up to two) qualifying directions: strength-vs-strength first, then the better attacker, then the home side (first-named).
let private best (found: (Kind * int * int * string) list) : string option =
    found
    |> List.mapi (fun i (k, a, d, text) -> ((k, a + d, i), text))
    |> List.sortBy fst
    |> List.tryHead
    |> Option.map snd

let private nbaClash (rows: NbaRow list) (home: string) (away: string) : Outcome =
    match findRow (fun (r: NbaRow) -> r.Team) rows home, findRow (fun (r: NbaRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NBA standings (%s)" why)
    | Ok h, Ok a ->
        let go (att: NbaRow) (def: NbaRow) =
            direction (fun (r: NbaRow) -> r.AvgPointsFor) (fun (r: NbaRow) -> r.AvgPointsAgainst) true false (fun (r: NbaRow) -> r.GamesPlayed) rows att def
            |> Option.map (fun (kind, aRank, dRank) ->
                (kind, aRank, dRank,
                 sprintf "%s #%d offense (%.1f PPG) against %s #%d defense (%.1f PPG allowed) (ESPN)" (possessive att.Team) aRank att.AvgPointsFor (possessive def.Team) dRank def.AvgPointsAgainst))
        match best (List.choose id [ go h a; go a h ]) with
        | Some text -> Clash text
        | None -> NoClash "no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)"

let private nhlClash (rows: NhlSummaryRow list) (home: string) (away: string) : Outcome =
    match findRow (fun (r: NhlSummaryRow) -> r.Team) rows home, findRow (fun (r: NhlSummaryRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NHL team summary (%s)" why)
    | Ok h, Ok a ->
        let go (att: NhlSummaryRow) (def: NhlSummaryRow) =
            direction (fun (r: NhlSummaryRow) -> r.PowerPlayPct) (fun (r: NhlSummaryRow) -> r.PenaltyKillPct) true true (fun (r: NhlSummaryRow) -> r.GamesPlayed) rows att def
            |> Option.map (fun (kind, aRank, dRank) ->
                (kind, aRank, dRank,
                 sprintf "%s #%d power play (%.1f%%) against %s #%d penalty kill (%.1f%%) (NHL.com)" (possessive att.Team) aRank (att.PowerPlayPct * 100.0) (possessive def.Team) dRank (def.PenaltyKillPct * 100.0)))
        match best (List.choose id [ go h a; go a h ]) with
        | Some text -> Clash text
        | None -> NoClash "no top-5 power play meets a top-5 or bottom-5 penalty kill in this matchup (NHL.com)"

// ── NFL ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
//
// The attacking side's measure is `offEpaPerPlay` (higher is better); the defending side's is `defEpaPerPlay`, the EPA the defense ALLOWS per play, so the best defense is rank 1 on the
// LOWEST value (the same direction `Splits.nflSeasonFor` ranks it, and `Nfl.rankOf` with higherIsBetter = false). Ranks are of the 32; ties share a rank (`better` counts the strictly better).
// Both tables are joined on the canonical club code (`Nfl.canonicalCode`: ESPN says LAR and WSH, the EPA file LA and WAS); a club missing from either, or two standings rows for one club,
// is an error naming it, never a row of zeros. Commodity statistics only (ADR-002 Rule F): ranks and averages, each printed with its source.

type private NflTeam =
    { Who: Nfl.Club
      OffEpa: float
      DefEpa: float
      /// wins + losses + ties, from the standings.
      Played: int }

let private nflTeams (epa: Nfl.SeasonTable) (standings: NflRow list) : Result<NflTeam list, string> =
    let keyed = standings |> List.map (fun r -> Nfl.canonicalCode r.Abbrev |> Result.map (fun code -> code, r.GamesPlayed))
    match keyed |> List.tryPick (function Error why -> Some why | Ok _ -> None) with
    | Some why -> Error(sprintf "the standings name a club the 32 do not (%s)" why)
    | None ->
        let pairs = keyed |> List.choose (function Ok kv -> Some kv | Error _ -> None)
        match pairs |> List.countBy fst |> List.filter (fun (_, n) -> n > 1) |> List.map fst with
        | _ :: _ as twice -> Error(sprintf "more than one standings row answers to: %s" (String.concat ", " twice))
        | [] ->
            let played = Map.ofList pairs
            let joined =
                Nfl.clubs
                |> List.map (fun c ->
                    match Map.tryFind c.Code epa.Rows, Map.tryFind c.Code played with
                    | Some e, Some g -> Ok { Who = c; OffEpa = e.OffEpaPerPlay; DefEpa = e.DefEpaPerPlay; Played = g }
                    | None, _ -> Error(sprintf "%s is not in the EPA table" c.Name)
                    | _, None -> Error(sprintf "%s is not in the standings" c.Name))
            match joined |> List.tryPick (function Error why -> Some why | Ok _ -> None) with
            | Some why -> Error why
            | None -> Ok(joined |> List.choose (function Ok t -> Some t | Error _ -> None))

let private nflClash (teams: NflTeam list) (home: string) (away: string) : Outcome =
    match findRow (fun (t: NflTeam) -> t.Who.Name) teams home, findRow (fun (t: NflTeam) -> t.Who.Name) teams away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NFL club table (%s)" why)
    | Ok h, Ok a ->
        let go (att: NflTeam) (def: NflTeam) =
            direction (fun (t: NflTeam) -> t.OffEpa) (fun (t: NflTeam) -> t.DefEpa) true false (fun (t: NflTeam) -> t.Played) teams att def
            |> Option.map (fun (kind, aRank, dRank) ->
                (kind, aRank, dRank,
                 sprintf "%s #%d offense (%+.3f EPA/play) against %s #%d defense (%+.3f EPA/play allowed) (nflverse)" (possessive att.Who.Name) aRank att.OffEpa (possessive def.Who.Name) dRank def.DefEpa))
        match best (List.choose id [ go h a; go a h ]) with
        | Some text -> Clash text
        | None -> NoClash "no top-5 offense meets a top-5 or bottom-5 defense in this matchup (nflverse)"

/// The NFL gate's answer for one game (the two team names as the slate says them). An input that was not read, or could not be read, is `Cannot` with its reason, never a `NoClash`.
let nflClashFor (feed: NflFeed) (home: string) (away: string) : Outcome =
    match feed with
    | NflNotRead -> Cannot "NFL team stats (nflverse EPA and ESPN standings via the relay; not read yet)"
    | NflAnswered(Failed e, Failed st) -> Cannot(sprintf "NFL team stats (EPA: %s; standings: %s)" e st)
    | NflAnswered(Failed e, _) -> Cannot(sprintf "NFL team EPA (%s)" e)
    | NflAnswered(_, Failed st) -> Cannot(sprintf "NFL standings, for games played (%s)" st)
    | NflAnswered(Loaded epa, Loaded standings) ->
        match nflTeams epa standings with
        | Error why -> Cannot(sprintf "NFL team stats (%s)" why)
        | Ok teams -> nflClash teams home away

// ── Soccer ───────────────────────────────────────────────────────────────────────────────
//
// The attacking side's measure is goals FOR per game played (higher is better); the defending side's is goals AGAINST per game played, so the best defense is rank 1 on the LOWEST value (the same direction
// `Soccer.ratesOf` and the Dossier's goals-per-game block rank it). Per game, because clubs have played different numbers of games; a club that has played none has no rate and is left out of the ranking, and
// a game that is one of the two is `Cannot` (never a rate of zero). Ranks are of the clubs that have played; ties share a rank. The two clubs are placed by the slate row's ESPN team ids (`Soccer.clubsOf`). The
// guard is the same as every other sport's: both clubs at MIN_GAMES, or an outlier by SIGMA. Commodity statistics only (ADR-002 Rule F): ranks and averages of the table's own counts, with the source printed.

type private SoccerTeam =
    { Club: SoccerRow
      Attack: float
      Defence: float }

let private soccerClash (teams: SoccerTeam list) (home: SoccerTeam) (away: SoccerTeam) : Outcome =
    let go (att: SoccerTeam) (def: SoccerTeam) =
        direction (fun (t: SoccerTeam) -> t.Attack) (fun (t: SoccerTeam) -> t.Defence) true false (fun (t: SoccerTeam) -> t.Club.Played) teams att def
        |> Option.map (fun (kind, aRank, dRank) ->
            (kind, aRank, dRank,
             sprintf "%s #%d attack (%.2f goals a game) against %s #%d defense (%.2f conceded a game) (ESPN)" (possessive att.Club.Team) aRank att.Attack (possessive def.Club.Team) dRank def.Defence))
    match best (List.choose id [ go home away; go away home ]) with
    | Some text -> Clash text
    | None -> NoClash "no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)"

/// The soccer gate's answer for one game: the two clubs placed by the slate row's team ids in the league's table. A table not read, or that could not be read, a row without ids, a club the table does not have and
/// a club that has played no games are each `Cannot` with the reason, never a `NoClash`.
let soccerClashFor (feed: Soccer.Feed) (game: Game) : Outcome =
    let placed =
        Soccer.rowsFor feed game.Sport
        |> Result.bind (fun rows -> Soccer.clubsOf rows game |> Result.map (fun (h, a) -> rows, h, a))
    match placed with
    | Error why -> Cannot(sprintf "soccer goals per game (%s)" why)
    | Ok(rows, h, a) ->
        match Soccer.ratesOf rows h, Soccer.ratesOf rows a with
        | Error why, _
        | _, Error why -> Cannot(sprintf "soccer goals per game (%s)" why)
        | Ok _, Ok _ ->
            let team (r: SoccerRow) = { Club = r; Attack = float r.GoalsFor / float r.Played; Defence = float r.GoalsAgainst / float r.Played }
            soccerClash (rows |> List.filter (fun r -> r.Played > 0) |> List.map team) (team h) (team a)

// ── College football and basketball ────────────────────────────────────────────────────────────────
//
// The attacking side's measure is points FOR per game played (higher is better); the defending side's is points AGAINST per game played, so the best defense is rank 1 on the LOWEST value (the same direction
// `College.ratesOf` and the Dossier's points-per-game block rank it, and the NBA's gate above). Per game, because teams have played different numbers of games. Ranks are of the table the page read (CFB 138
// teams, CBB 365); ties share a rank. The two teams are placed by the slate row's ESPN team ids (`College.teamsOf`); a team the table does not hold (a CBB visitor outside the 365: 37 of 307 slate rows) is
// `Cannot`, naming it, never a "no". The guard is every other sport's: both teams at MIN_GAMES, or an outlier by SIGMA. In early season a college basketball team has played well under ten games, so only an
// outlier clashes until then: the same rule, doing what it was written for. Commodity statistics only (ADR-002 Rule F): ranks and averages of the table's own counts, with the source printed.

type private CollegeTeam =
    { Team: CollegeRow
      Attack: float
      Defence: float }

let private collegeClash (teams: CollegeTeam list) (home: CollegeTeam) (away: CollegeTeam) : Outcome =
    let go (att: CollegeTeam) (def: CollegeTeam) =
        direction (fun (t: CollegeTeam) -> t.Attack) (fun (t: CollegeTeam) -> t.Defence) true false (fun (t: CollegeTeam) -> t.Team.Played) teams att def
        |> Option.map (fun (kind, aRank, dRank) ->
            (kind, aRank, dRank,
             sprintf "%s #%d offense (%.1f PPG) against %s #%d defense (%.1f PPG allowed) (ESPN)" (possessive att.Team.Team) aRank att.Attack (possessive def.Team.Team) dRank def.Defence))
    match best (List.choose id [ go home away; go away home ]) with
    | Some text -> Clash text
    | None -> NoClash "no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)"

/// The college gate's answer for one game: the two teams placed by the slate row's team ids in the sport's table. A table not read or failed, a row without ids and a team the table does not have are each
/// `Cannot` with the reason, never a `NoClash`.
let collegeClashFor (feed: College.Feed) (game: Game) : Outcome =
    let placed =
        College.rowsFor feed game.Sport
        |> Result.bind (fun rows -> College.teamsOf rows game |> Result.map (fun (h, a) -> rows, h, a))
    match placed with
    | Error why -> Cannot(sprintf "college points per game (%s)" why)
    | Ok(rows, h, a) ->
        match College.ratesOf rows h, College.ratesOf rows a with
        | Error why, _
        | _, Error why -> Cannot(sprintf "college points per game (%s)" why)
        | Ok _, Ok _ ->
            let team (r: CollegeRow) = { Team = r; Attack = float r.PointsFor / float r.Played; Defence = float r.PointsAgainst / float r.Played }
            collegeClash (rows |> List.filter (fun r -> r.Played > 0) |> List.map team) (team h) (team a)

/// The gate's answer for one game (`sport`, the two team names as the slate says them). The NFL has its own feed (`nflClashFor`), the soccer leagues theirs (`soccerClashFor`) and the college sports theirs (`collegeClashFor`).
let clashFor (feed: Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    match sport with
    | Sport.NBA ->
        match feed with
        | NotRead -> Cannot "NBA team stats (ESPN standings via the relay; not read yet)"
        | Answered(Failed why, _) -> Cannot(sprintf "NBA team stats (%s)" why)
        | Answered(Loaded rows, _) -> nbaClash rows home away
    | Sport.NHL ->
        match feed with
        | NotRead -> Cannot "NHL team stats (NHL.com via the relay; not read yet)"
        | Answered(_, Failed why) -> Cannot(sprintf "NHL team stats (%s)" why)
        | Answered(_, Loaded rows) -> nhlClash rows home away
    | _ -> NoClash "stat clashes are measured for the NBA, NHL, NFL and the soccer leagues with a table only"
