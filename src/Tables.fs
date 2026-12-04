module Tables

open Desk
open Standings

// STANDINGS TABLES for Lens 3 (owner 2026-11-30, CC-CMD 3f/3i): a switcher over the leagues whose tables this site decodes from a REAL, captured relay feed with a strict decoder,
// and nothing else. A league without a decoded source has no tab (no placeholder, no fallback). This module is the pure part: which leagues, which relay routes, what each table's
// columns and rows are, which rows are teams playing on tonight's slate, and where a cutline is drawn. `TablesView.fs` draws it.
//
// CUTLINES: only the one the owner stated. The UEFA league phase is 36 clubs and the first 8 go straight to the round of 16, 9 to 24 play the knockout play-offs (handoff 3.5). The other
// leagues' qualification lines (the NBA's play-in, the NHL's wildcard, the NFL's seven places a conference, MLS's playoff places) are not in any of the five feeds and were not ruled, so no line is drawn for them: a
// line that the page asserts and no source supplies is the thing this project refuses.

type League =
    | Nba
    | Nhl
    | Nfl
    | Mls
    | Epl
    | Ucl
    | Championship
    | LaLiga
    | Bundesliga
    | SerieA
    | Ligue1

/// In the order of the tabs. The five domestic soccer leagues of consumers slice 3c come last, so the tabs that were there keep their places (and `defaultLeague` still picks the first of them with a game).
let all = [ Nba; Nhl; Nfl; Mls; Epl; Ucl; Championship; LaLiga; Bundesliga; SerieA; Ligue1 ]

let key (l: League) =
    match l with
    | Nba -> "nba"
    | Nhl -> "nhl"
    | Nfl -> "nfl"
    | Mls -> "mls"
    | Epl -> "epl"
    | Ucl -> "ucl"
    | Championship -> "championship"
    | LaLiga -> "laliga"
    | Bundesliga -> "bundesliga"
    | SerieA -> "seriea"
    | Ligue1 -> "ligue1"

let label (l: League) =
    match l with
    | Nba -> "NBA"
    | Nhl -> "NHL"
    | Nfl -> "NFL"
    | Mls -> "MLS"
    | Epl -> "Premier League"
    | Ucl -> "UEFA Table v1"
    | Championship -> "EFL Championship"
    | LaLiga -> "La Liga"
    | Bundesliga -> "Bundesliga"
    | SerieA -> "Serie A"
    | Ligue1 -> "Ligue 1"

/// The sport a league's games carry on the slate.
let sportOf (l: League) : Sport =
    match l with
    | Nba -> Sport.NBA
    | Nhl -> Sport.NHL
    | Nfl -> Sport.NFL
    | Mls -> Sport.MLS
    | Epl -> Sport.EPL
    | Ucl -> Sport.UEFAChampionsLeague
    | Championship -> Sport.EFLChampionship
    | LaLiga -> Sport.LaLiga
    | Bundesliga -> Sport.Bundesliga
    | SerieA -> Sport.SerieA
    | Ligue1 -> Sport.Ligue1

/// The relay route a league's table is read from (the same routes the captures of 2026-11-30 were taken from). Pulled when a tab is pressed, once per slate.
let route (l: League) : string =
    match l with
    | Nba -> "/espn-standings/basketball/nba/standings"
    | Nhl -> "/nhl/v1/standings/now"
    // The query parameters are the ones the 2026-12-03 capture was taken with (`scripts/capture-feeds.mjs`); the seed order is the table's order.
    | Nfl -> "/espn-standings/football/nfl/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc"
    | Mls -> "/espn-standings/soccer/usa.1/standings"
    | Epl -> "/espn-standings/soccer/eng.1/standings"
    | Ucl -> "/espn-standings/soccer/uefa.champions/standings"
    | Championship -> "/espn-standings/soccer/eng.2/standings"
    | LaLiga -> "/espn-standings/soccer/esp.1/standings"
    | Bundesliga -> "/espn-standings/soccer/ger.1/standings"
    | SerieA -> "/espn-standings/soccer/ita.1/standings"
    | Ligue1 -> "/espn-standings/soccer/fra.1/standings"

type Row =
    { Rank: int
      Team: string
      Cells: string list
      /// The game on tonight's slate this team is in, if any: the row's `Tonight ⤢` pill opens its Dossier.
      Tonight: string option }

type Section =
    { Heading: string
      Columns: string list
      Rows: Row list
      /// A dashed line is drawn after each of these ranks (1-based, within the section).
      CutlineAfter: int list }

/// Does a slate team name ("Heat", "Boston Celtics", "Minnesota United FC") name this table row's team ("Miami Heat", "Minnesota")? Equal, or one is a whole-word suffix OR whole-word
/// prefix of the other; nothing fuzzier. The prefix case is real: ESPN's table carries `shortDisplayName` ("Minnesota", "Houston", "Bayern") while the slate carries the club's full name
/// ("Minnesota United FC"), and the suffix rule alone never matched them (found 2026-12-01 when the Dossier's standings block said "not in the table" for both MLS clubs).
let teamMatches (gameTeam: string) (rowTeam: string) : bool =
    let g = gameTeam.Trim().ToLowerInvariant()
    let r = rowTeam.Trim().ToLowerInvariant()
    g <> "" && r <> "" && (g = r || r.EndsWith(" " + g) || g.EndsWith(" " + r) || r.StartsWith(g + " ") || g.StartsWith(r + " "))

/// Which of a table's candidates a slate team name names. A name that EQUALS a candidate's (trimmed, case-insensitive) belongs to that candidate alone; only a name equal to none falls back to
/// `teamMatches`, and is as ambiguous as that rule leaves it (nothing fuzzier). ESPN's Serie A table has a row "Milan" (AC Milan) and a row "Inter Milan", and each is a whole-word suffix of the
/// other's name, so before this the slate's "Milan" and its "Inter Milan" each matched BOTH rows (measured 2026-12-04 on the real capture): the standings block refused both clubs as
/// "names more than one row", and a Tonight pill could land on the other club's game. Of 16 real table captures (360 names) that one pair is the only name pair where either is a whole-word piece of the other,
/// so for every other table this gives the answer `teamMatches` alone did.
let placeAmong (nameOf: 'a -> string) (candidates: 'a list) (slateName: string) : 'a list =
    let g = slateName.Trim().ToLowerInvariant()
    match candidates |> List.filter (fun c -> g <> "" && g = (nameOf c).Trim().ToLowerInvariant()) with
    | [] -> candidates |> List.filter (fun c -> teamMatches slateName (nameOf c))
    | exact -> exact

/// The slate game a table row's team plays in tonight, if exactly one of this league's games names it. `tableTeams` is every team of the table: a slate side that is exactly ANOTHER row's name is
/// that row's, so Milan's row does not claim "Inter Milan"'s game.
let tonightGame (league: League) (games: Game list) (tableTeams: string list) (team: string) : string option =
    let names (side: string) = placeAmong id tableTeams side |> List.contains team
    match games |> List.filter (fun g -> g.Sport = sportOf league && (names g.Home || names g.Away)) with
    | [ g ] -> Some g.Id
    | _ -> None

let private signed (n: int) = if n > 0 then sprintf "+%d" n else string n

/// A soccer league table (the EPL or a UEFA league phase) in the feed's own order (ESPN serves it ranked).
let private soccer (league: League) (games: Game list) (heading: string) (cut: int list) (rows: Forecast.TableRow list) : Section list =
    let teams = rows |> List.map (fun r -> r.Team)
    [ { Heading = heading
        Columns = [ "P"; "GD"; "PTS"; "GF-GA" ]
        CutlineAfter = cut
        Rows =
          rows
          |> List.mapi (fun i r ->
              { Rank = i + 1
                Team = r.Team
                Cells = [ string r.Played; signed (r.GoalsFor - r.GoalsAgainst); string r.Points; sprintf "%d-%d" r.GoalsFor r.GoalsAgainst ]
                Tonight = tonightGame league games teams r.Team }) } ]

let ofEpl (games: Game list) (rows: Forecast.TableRow list) : Section list = soccer Epl games "Premier League" [] rows

/// The UEFA league phase: 36 clubs, one table; the first 8 qualify directly for the round of 16 and 9 to 24 play the knockout play-offs (owner, handoff 3.5).
let ofUcl (games: Game list) (rows: Forecast.TableRow list) : Section list = soccer Ucl games "League phase" [ 8; 24 ] rows

/// A domestic league of consumers slice 3c: one table, in the feed's own order, NO cutline (no feed here names the promotion, relegation or European places, and none was ruled: a line the page asserts and no source supplies is what this project refuses).
let ofDomestic (league: League) (heading: string) (games: Game list) (rows: Forecast.TableRow list) : Section list = soccer league games heading [] rows

let ofNba (games: Game list) (rows: NbaRow list) : Section list =
    let teams = rows |> List.map (fun r -> r.Team)
    rows
    |> List.groupBy (fun r -> r.Conference)
    |> List.map (fun (conf, rs) ->
        { Heading = conf
          Columns = [ "W-L"; "PCT"; "GB"; "DIFF"; "L10" ]
          CutlineAfter = []
          Rows =
            rs
            |> List.sortBy (fun r -> r.Seed)
            |> List.map (fun r ->
                { Rank = r.Seed
                  Team = r.Team
                  Cells = [ sprintf "%d-%d" r.Wins r.Losses; sprintf "%.3f" r.WinPct; sprintf "%g" r.GamesBehind; sprintf "%+.1f" r.Diff; r.LastTen ]
                  Tonight = tonightGame Nba games teams r.Team }) })

let ofNhl (games: Game list) (rows: NhlRow list) : Section list =
    let teams = rows |> List.map (fun r -> r.Team)
    rows
    |> List.groupBy (fun r -> r.Conference)
    |> List.map (fun (conf, rs) ->
        { Heading = conf
          Columns = [ "GP"; "W-L-OT"; "PTS"; "GD"; "L10"; "STRK" ]
          CutlineAfter = []
          Rows =
            rs
            |> List.sortBy (fun r -> (-r.Points, r.GamesPlayed, r.Team))
            |> List.mapi (fun i r ->
                { Rank = i + 1
                  Team = r.Team
                  Cells = [ string r.GamesPlayed; sprintf "%d-%d-%d" r.Wins r.Losses r.OtLosses; string r.Points; signed r.GoalDiff; r.LastTen; r.Streak ]
                  Tonight = tonightGame Nhl games teams r.Team }) })

/// The NFL: two conferences of 16, in playoff-seed order (the seed IS the rank). The record carries the tie count only when there is one ("7-3-1"); home, road, win percentage and streak are
/// ESPN's own text. No cutline: the seven playoff places are not in the feed and were not ruled.
let ofNfl (games: Game list) (rows: NflRow list) : Section list =
    let teams = rows |> List.map (fun r -> r.Team)
    rows
    |> List.groupBy (fun r -> r.Conference)
    |> List.map (fun (conf, rs) ->
        { Heading = conf
          Columns = [ "W-L-T"; "PCT"; "HOME"; "ROAD"; "PF"; "PA"; "DIFF"; "STRK" ]
          CutlineAfter = []
          Rows =
            rs
            |> List.sortBy (fun r -> r.Seed)
            |> List.map (fun r ->
                let record = if r.Ties = 0 then sprintf "%d-%d" r.Wins r.Losses else sprintf "%d-%d-%d" r.Wins r.Losses r.Ties
                { Rank = r.Seed
                  Team = r.Team
                  Cells = [ record; r.WinPct; r.Home; r.Road; string r.PointsFor; string r.PointsAgainst; signed r.Diff; r.Streak ]
                  Tonight = tonightGame Nfl games teams r.Team }) })

let ofMls (games: Game list) (rows: MlsRow list) : Section list =
    let teams = rows |> List.map (fun r -> r.Team)
    rows
    |> List.groupBy (fun r -> r.Conference)
    |> List.map (fun (conf, rs) ->
        { Heading = conf
          Columns = [ "GP"; "W-D-L"; "GD"; "PTS"; "GF-GA" ]
          CutlineAfter = []
          Rows =
            rs
            |> List.sortBy (fun r -> r.Rank)
            |> List.map (fun r ->
                { Rank = r.Rank
                  Team = r.Team
                  Cells = [ string r.Played; sprintf "%d-%d-%d" r.Wins r.Ties r.Losses; signed r.GoalDiff; string r.Points; sprintf "%d-%d" r.GoalsFor r.GoalsAgainst ]
                  Tonight = tonightGame Mls games teams r.Team }) })

/// Decode a league's body and build its sections. A body that does not decode is an `Error` with the decoder's own reason, never an empty table.
let build (league: League) (games: Game list) (body: string) : Result<Section list, string> =
    match league with
    | Nba -> nbaFromString body |> Result.map (ofNba games)
    | Nhl -> nhlFromString body |> Result.map (ofNhl games)
    | Nfl -> nflFromString body |> Result.map (ofNfl games)
    | Mls -> mlsFromString body |> Result.map (ofMls games)
    | Epl -> fromString body |> Result.map (ofEpl games)
    | Ucl -> fromString body |> Result.map (ofUcl games)
    | Championship -> fromString body |> Result.map (ofDomestic Championship "EFL Championship" games)
    | LaLiga -> fromString body |> Result.map (ofDomestic LaLiga "La Liga" games)
    | Bundesliga -> fromString body |> Result.map (ofDomestic Bundesliga "Bundesliga" games)
    | SerieA -> fromString body |> Result.map (ofDomestic SerieA "Serie A" games)
    | Ligue1 -> fromString body |> Result.map (ofDomestic Ligue1 "Ligue 1" games)

/// The tab to show first: the first league (in tab order) with a game on tonight's slate, else the first league. A reader's own choice replaces it.
let defaultLeague (games: Game list) : League =
    all |> List.tryFind (fun l -> games |> List.exists (fun g -> g.Sport = sportOf l)) |> Option.defaultValue Nba
