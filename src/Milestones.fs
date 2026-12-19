module Milestones

open System
open Thoth.Json

// Scout's Gate B: is a player of tonight's NBA game near a milestone? Input: stats.nba.com `leagueLeaders` through the relay's `/nba-stats` (ADR-003), TWO calls
//   season  ?LeagueID=00&PerMode=Totals&Scope=S&Season=<2026-27>&SeasonType=Regular+Season&StatCategory=PTS
//   career  ?LeagueID=00&PerMode=Totals&Scope=S&Season=All+Time&SeasonType=Regular+Season&StatCategory=PTS&ActiveFlag=Yes
// joined on PLAYER_ID (the career rows carry no team; the season rows do). Measured on a runner 2026-11-30 (outbox/nba-stats-milestone-probe-latest.json): 484 season rows,
// 566 career rows, 484 of 484 joined.
//
// WHY THIS REPLACES BDL. The client's source, BallDontLie `/season_averages`, answers HTTP 200 with `data: []` and `meta.upstream_status: 401` (a refused subscription tier,
// outbox/cc-session-2026-11-30-scout-gate-b-probe.md). A consumer that cannot tell that from "no players" reports a dead gate as a gate that said no. So here an
// answer with no rows, a missing column or a body that does not decode is `Failed` with its reason, never an empty `Loaded`.
//
// THE NUMBERS BELOW ARE A PROPOSAL, NOT A RULING. The owner ruled that BOTH scopes count (season total and career total). The thresholds, the 95% of the season rule (the
// client's own) and the career imminence rule (98.5% AND a per-stat gap cap) are the 2026-11-30 handoff's "e.g." values. They are constants so a ruling changes one place.
//
// ADR-003: nba.com's terms ask for prominent attribution to NBA.com wherever this data is displayed. Every sentence `describe` builds carries it.

type Stat =
    | Points
    | Assists
    | Rebounds

type Scope =
    | SeasonTotal
    | CareerTotal

type Milestone =
    { Player: string
      Team: string
      Stat: Stat
      Scope: Scope
      Total: int
      Next: int
      Gap: int }

/// One call's result. `Loaded []` means rows were read and nobody is near a milestone; a feed that could not be read is `Failed`.
type Part =
    | Loaded of Milestone list
    | Failed of string

type Feed =
    | NotRead
    | Answered of season: Part * career: Part

/// Season rule: within 5% of the next threshold (the client's own, on exact totals).
let SEASON_THRESHOLDS = [ 500; 1000; 1500; 2000; 2500; 3000; 4000; 5000 ]
let SEASON_PERMILLE = 950

/// Career rule: 98.5% of the next threshold AND no more than a per-stat gap away.
let CAREER_PTS = [ 5000; 10000; 15000; 20000; 25000; 30000; 35000; 40000; 45000 ]
let CAREER_AST_REB = [ 1000; 2000; 3000; 4000; 5000; 6000; 7000; 8000; 9000; 10000; 12000; 15000 ]
let CAREER_PERMILLE = 985
let careerGapCap (stat: Stat) : int =
    match stat with
    | Points -> 60
    | Assists -> 18
    | Rebounds -> 22

let private careerThresholds (stat: Stat) : int list =
    match stat with
    | Points -> CAREER_PTS
    | Assists | Rebounds -> CAREER_AST_REB

/// The next threshold above `total` when `total` has reached `permille`/1000 of it, with the gap. Integer arithmetic, so a value exactly on the edge is not a float's call.
let nearest (thresholds: int list) (permille: int) (total: int) : (int * int) option =
    thresholds
    |> List.tryFind (fun t -> t > total)
    |> Option.bind (fun next -> if total * 1000 >= next * permille then Some(next, next - total) else None)

// ---- decoding -------------------------------------------------------------------------------------------------------------------------

type Cell =
    | Num of float
    | Str of string
    | Nul

type ResultSet = { Headers: string list; Rows: Cell list list }

let private cell : Decoder<Cell> =
    Decode.oneOf [ Decode.float |> Decode.map Num; Decode.string |> Decode.map Str; Decode.nil Nul ]

/// The `resultSet` of a leagueLeaders body. No rows is an ERROR with its own sentence: that is the shape of the failure this module exists to name.
let decodeResultSet (json: string) : Result<ResultSet, string> =
    Decode.fromString
        (Decode.field "resultSet"
            (Decode.object (fun get ->
                { Headers = get.Required.Field "headers" (Decode.list Decode.string)
                  Rows = get.Required.Field "rowSet" (Decode.list (Decode.list cell)) })))
        json
    |> Result.bind (fun rs -> if List.isEmpty rs.Rows then Error "the feed answered with no rows" else Ok rs)

let private indexOfCol (rs: ResultSet) (name: string) : Result<int, string> =
    match rs.Headers |> List.tryFindIndex (fun h -> h = name) with
    | Some i -> Ok i
    | None -> Error(sprintf "the feed has no %s column" name)

let private requireCols (rs: ResultSet) (names: string list) : Result<Map<string, int>, string> =
    names
    |> List.fold (fun acc n -> acc |> Result.bind (fun m -> indexOfCol rs n |> Result.map (fun i -> Map.add n i m))) (Ok Map.empty)

let private numAt (row: Cell list) (i: int) : int option =
    match List.tryItem i row with
    | Some(Num f) when not (Double.IsNaN f) -> Some(int (Math.Round f))
    | _ -> None

let private strAt (row: Cell list) (i: int) : string option =
    match List.tryItem i row with
    | Some(Str s) -> Some s
    | _ -> None

let private statColumns = [ Points, "PTS"; Assists, "AST"; Rebounds, "REB" ]

/// Season-total candidates: exact totals (not an average times games played) within `SEASON_PERMILLE` of the next threshold.
let seasonMilestones (season: ResultSet) : Result<Milestone list, string> =
    requireCols season [ "PLAYER"; "TEAM"; "PTS"; "AST"; "REB" ]
    |> Result.map (fun c ->
        [ for row in season.Rows do
            match strAt row c.["PLAYER"], strAt row c.["TEAM"] with
            | Some player, Some team ->
                for stat, col in statColumns do
                    match numAt row c.[col] with
                    | Some total ->
                        match nearest SEASON_THRESHOLDS SEASON_PERMILLE total with
                        | Some(next, gap) ->
                            yield { Player = player; Team = team; Stat = stat; Scope = SeasonTotal; Total = total; Next = next; Gap = gap }
                        | None -> ()
                    | None -> ()
            | _ -> () ])

/// Career-total candidates, the career rows joined to the season rows on PLAYER_ID (the season row names the team). A join that matches NOBODY is an error: it would
/// otherwise read as "nobody is near a milestone".
let careerMilestones (season: ResultSet) (career: ResultSet) : Result<Milestone list, string> =
    match requireCols season [ "PLAYER_ID"; "PLAYER"; "TEAM" ], requireCols career [ "PLAYER_ID"; "PTS"; "AST"; "REB" ] with
    | Error e, _ -> Error e
    | _, Error e -> Error e
    | Ok s, Ok c ->
        let careerById =
            career.Rows
            |> List.choose (fun r -> numAt r c.["PLAYER_ID"] |> Option.map (fun id -> id, r))
            |> Map.ofList
        let joined =
            season.Rows
            |> List.choose (fun r ->
                match numAt r s.["PLAYER_ID"], strAt r s.["PLAYER"], strAt r s.["TEAM"] with
                | Some id, Some player, Some team -> Map.tryFind id careerById |> Option.map (fun cr -> player, team, cr)
                | _ -> None)
        if List.isEmpty joined then
            Error "no season player matched a career row on PLAYER_ID"
        else
            Ok
                [ for player, team, cr in joined do
                    for stat, col in statColumns do
                        match numAt cr c.[col] with
                        | Some total ->
                            match nearest (careerThresholds stat) CAREER_PERMILLE total with
                            | Some(next, gap) when gap <= careerGapCap stat ->
                                yield { Player = player; Team = team; Stat = stat; Scope = CareerTotal; Total = total; Next = next; Gap = gap }
                            | _ -> ()
                        | None -> () ]

type SeasonPlayer =
    { Player: string
      Team: string
      Gp: int
      Pts: int
      Reb: int
      Ast: int }

type SeasonFeed =
    | SeasonNotRead
    | SeasonLoaded of SeasonPlayer list
    | SeasonFailed of string

let seasonPlayers (season: ResultSet) : Result<SeasonPlayer list, string> =
    requireCols season [ "PLAYER"; "TEAM"; "GP"; "PTS"; "AST"; "REB" ]
    |> Result.map (fun c ->
        [ for row in season.Rows do
            match strAt row c.["PLAYER"], strAt row c.["TEAM"], numAt row c.["GP"], numAt row c.["PTS"], numAt row c.["REB"], numAt row c.["AST"] with
            | Some player, Some team, Some gp, Some pts, Some reb, Some ast when gp > 0 ->
                yield { Player = player; Team = team; Gp = gp; Pts = pts; Reb = reb; Ast = ast }
            | _ -> () ])

let seasonPlayersOf (seasonBody: Result<string, string>) : SeasonFeed =
    match seasonBody |> Result.bind decodeResultSet |> Result.bind seasonPlayers with
    | Ok ps -> SeasonLoaded ps
    | Error e -> SeasonFailed e

/// Both parts from the two raw bodies (`Error` carries why a body could not be fetched at all).
let ofBodies (seasonBody: Result<string, string>) (careerBody: Result<string, string>) : Feed =
    let seasonRs = seasonBody |> Result.bind decodeResultSet
    let careerRs = careerBody |> Result.bind decodeResultSet
    let seasonPart =
        match seasonRs |> Result.bind seasonMilestones with
        | Ok ms -> Loaded ms
        | Error e -> Failed(sprintf "season totals: %s" e)
    let careerPart =
        match seasonRs, careerRs with
        | Ok s, Ok c ->
            match careerMilestones s c with
            | Ok ms -> Loaded ms
            | Error e -> Failed(sprintf "career totals: %s" e)
        | Error e, _ -> Failed(sprintf "career totals need the season rows for the team (season totals: %s)" e)
        | _, Error e -> Failed(sprintf "career totals: %s" e)
    Answered(seasonPart, careerPart)

/// The NBA season string leagueLeaders wants for a slate date ("2026-11-30" -> "2026-27", "2027-01-15" -> "2026-27"): October to December belong to the season that
/// starts that year, January to September to the one that started the year before. None for a string that is not an ISO date.
let seasonOf (isoDate: string) : string option =
    match isoDate.Split('-') with
    | [| y; m; _ |] ->
        match Int32.TryParse y, Int32.TryParse m with
        | (true, year), (true, month) when month >= 1 && month <= 12 ->
            let start = if month >= 10 then year else year - 1
            Some(sprintf "%d-%02d" start ((start + 1) % 100))
        | _ -> None
    | _ -> None

// ---- teams ----------------------------------------------------------------------------------------------------------------------------

/// The 30 teams: leagueLeaders' TEAM abbreviation and the nickname a game row carries (a game says "Raptors" or "Toronto Raptors"). The suite checks every abbreviation of
/// the real 2026-11-30 capture is here (30 of 30).
let teams : (string * string) list =
    [ "ATL", "Hawks"; "BKN", "Nets"; "BOS", "Celtics"; "CHA", "Hornets"; "CHI", "Bulls"; "CLE", "Cavaliers"; "DAL", "Mavericks"; "DEN", "Nuggets"
      "DET", "Pistons"; "GSW", "Warriors"; "HOU", "Rockets"; "IND", "Pacers"; "LAC", "Clippers"; "LAL", "Lakers"; "MEM", "Grizzlies"; "MIA", "Heat"
      "MIL", "Bucks"; "MIN", "Timberwolves"; "NOP", "Pelicans"; "NYK", "Knicks"; "OKC", "Thunder"; "ORL", "Magic"; "PHI", "76ers"; "PHX", "Suns"
      "POR", "Trail Blazers"; "SAC", "Kings"; "SAS", "Spurs"; "TOR", "Raptors"; "UTA", "Jazz"; "WAS", "Wizards" ]

/// Does a game's team name (`Raptors`, `Toronto Raptors`) name the team with this abbreviation? Exact on the nickname at the end of the name; nothing fuzzier.
let teamMatches (abbr: string) (gameTeam: string) : bool =
    match teams |> List.tryFind (fun (a, _) -> a = abbr) with
    | Some(_, nick) ->
        let n = gameTeam.Trim().ToLowerInvariant()
        let k = nick.ToLowerInvariant()
        n = k || n.EndsWith(" " + k)
    | None -> false

/// The milestones of a game's two teams.
let forGame (ms: Milestone list) (home: string) (away: string) : Milestone list =
    ms |> List.filter (fun m -> teamMatches m.Team home || teamMatches m.Team away)

/// The team's per-game leader in a category from the season leagueLeaders list.
let teamLeader (stat: Stat) (players: SeasonPlayer list) (teamName: string) : (string * float) option =
    let perGame (p: SeasonPlayer) =
        let total =
            match stat with
            | Points -> p.Pts
            | Assists -> p.Ast
            | Rebounds -> p.Reb
        float total / float p.Gp
    players
    |> List.filter (fun p -> p.Gp > 0 && teamMatches p.Team teamName)
    |> List.sortBy (fun p -> -(perGame p), p.Player)
    |> List.tryHead
    |> Option.map (fun p -> p.Player, perGame p)

// ---- words ----------------------------------------------------------------------------------------------------------------------------

let private commas (n: int) : string =
    let s = string (abs n)
    let rec go (s: string) =
        if s.Length <= 3 then s else go (s.Substring(0, s.Length - 3)) + "," + s.Substring(s.Length - 3)
    (if n < 0 then "-" else "") + go s

let private unitWord (stat: Stat) (n: int) : string =
    match stat, n with
    | Points, 1 -> "point"
    | Points, _ -> "points"
    | Assists, 1 -> "assist"
    | Assists, _ -> "assists"
    | Rebounds, 1 -> "rebound"
    | Rebounds, _ -> "rebounds"

/// The sentence, attribution included (ADR-003): "James Harden is 8 assists from 9,000 career assists (NBA.com)".
let describe (m: Milestone) : string =
    match m.Scope with
    | CareerTotal -> sprintf "%s is %d %s from %s career %s (NBA.com)" m.Player m.Gap (unitWord m.Stat m.Gap) (commas m.Next) (unitWord m.Stat 2)
    | SeasonTotal -> sprintf "%s is %d %s from %s %s this season (NBA.com)" m.Player m.Gap (unitWord m.Stat m.Gap) (commas m.Next) (unitWord m.Stat 2)

/// Which milestone speaks for a game: a career one before a season one (a career total is the rarer fact), then the smallest gap, then the name, so the choice is not slate order.
let best (ms: Milestone list) : Milestone option =
    ms
    |> List.sortBy (fun m -> (match m.Scope with CareerTotal -> 0 | SeasonTotal -> 1), m.Gap, m.Player)
    |> List.tryHead
