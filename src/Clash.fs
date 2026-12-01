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
//
// QUALIFYING: the attacking side is in the top 5 of the league on its measure, and the defending side is either in the top 5 on ITS measure (strength against
// strength) or in the bottom 5 (strength against weakness). Both directions are tried. No score, no sum, no threshold on a composite: ranks and averages, each
// printed with its source (ESPN for NBA, NHL.com for NHL; ADR-003). Pull only, like every Scout gate.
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

/// The gate's answer for one game (`sport`, the two team names as the slate says them).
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
    | _ -> NoClash "stat clashes are measured for NBA and NHL only"
