module College

open Desk
open Standings

// COLLEGE FOOTBALL AND BASKETBALL: THE TABLES THE SLATE'S TEAMS ARE PLACED IN (consumers slice 4, 2026-12-04).
//
// One typed table per sport (`Standings.cfbFromString`, `Standings.cbbFromString`), read ONCE PER SLATE and only when that sport has a game on it (`Program.fs`; owner, 2026-12-04: "Once per slate for
// CBB standings"). The college basketball table is 6,139,108 bytes (365 teams) and the football one 2,590,530 (138), so a pull is not free: the page asks for neither unless a game of that sport is on the
// slate, asks once, and keeps the answer for the page's life. What reads it: the Dossier's standings and points-per-game blocks (`Splits.collegeStandingsFor`, `Splits.collegePointsFor`), Scout's Gate C
// (`Clash.collegeClashFor`) and the Stats card.
//
// THE JOIN IS BY ESPN TEAM ID, as the soccer tables (`Soccer.fs`): a row with no ids is `Cannot`, saying so, and is NOT retried by name. Measured on a runner over the 15-day slate window (probe-college run 4):
// CFB rows with both ids find both teams 18 of 18; CBB 270 of 307, and in all 37 misses it is the AWAY team the table does not hold (a visitor outside the 365). That team is named, never guessed.
//
// THE RATE IS PER GAME PLAYED, and a rank is over the teams that have played (every team in both tables has: 138 of 138 and 365 of 365). Rank 1 is best: the MOST points for per game, the FEWEST points
// against per game. A tie shares a rank (the strictly better count plus one, as `Soccer`, `Nfl.rankOf` and `Clash`). The denominator printed with a rank is the number of teams in the table the page read.

/// Which table a sport's games are placed in: "cfb" or "cbb", or None for a sport this reads nothing for.
let tableKeyOf (sport: Sport) : string option =
    match sport with
    | Sport.CFB -> Some "cfb"
    | Sport.CBB -> Some "cbb"
    | _ -> None

/// The relay route of a sport's table (no query string: the capture the decoders were read against was taken without one).
let route (key: string) : string =
    match key with
    | "cfb" -> "/espn-standings/football/college-football/standings"
    | "cbb" -> "/espn-standings/basketball/mens-college-basketball/standings"
    | other -> invalidArg "key" (sprintf "no college table route for %s" other)

/// A table that was read, or why it was not.
type Table =
    | Loaded of CollegeRow list
    | Failed of string

/// What the page has read so far: nothing yet, or each table (or its failure) by key.
type Feed =
    | NotRead
    | Answered of Map<string, Table>

/// Decode a table's body into a Table. A body that does not decode is `Failed` with the decoder's own reason, never an empty table.
let tableOf (key: string) (body: Result<string, string>) : Table =
    match body with
    | Error why -> Failed why
    | Ok text ->
        let decoded = if key = "cfb" then cfbFromString text else cbbFromString text
        match decoded with
        | Ok rows -> Loaded rows
        | Error why -> Failed why

/// The table a sport's games are placed in, or why there is none.
let rowsFor (feed: Feed) (sport: Sport) : Result<CollegeRow list, string> =
    match tableKeyOf sport with
    | None -> Error "no college table is read for this competition"
    | Some key ->
        match feed with
        | NotRead -> Error(sprintf "the %s standings (not read yet)" (key.ToUpperInvariant()))
        | Answered tables ->
            match Map.tryFind key tables with
            | None -> Error(sprintf "the %s standings (not asked for)" (key.ToUpperInvariant()))
            | Some(Failed why) -> Error(sprintf "the %s standings (%s)" (key.ToUpperInvariant()) why)
            | Some(Loaded rows) -> Ok rows

/// Said when the slate row has no team ids.
let noTeamIds = "the slate row carries no team ids to match the table's teams against"

/// The two teams a game's team ids name in the table (home first), or why not. A team the table does not hold is named by the slate's own name for it (the table has no row to name it by).
let teamsOf (rows: CollegeRow list) (g: Game) : Result<CollegeRow * CollegeRow, string> =
    match g.HomeTeamId, g.AwayTeamId with
    | Some h, Some a when h = a -> Error(sprintf "the slate row names team id %s on both sides" h)
    | Some h, Some a ->
        let find (id: string) (name: string) =
            match rows |> List.filter (fun r -> r.Id = id) with
            | [ one ] -> Ok one
            | [] -> Error(sprintf "%s (team id %s) is not in the table" name id)
            | _ -> Error(sprintf "team id %s names more than one row of the table" id)
        match find h g.Home, find a g.Away with
        | Ok hr, Ok ar -> Ok(hr, ar)
        | Error why, _
        | _, Error why -> Error why
    | _ -> Error noTeamIds

/// One team's points per game and where it ranks among the table's teams.
type Rates =
    { Team: CollegeRow
      ForPerGame: float
      AgainstPerGame: float
      /// 1 is the most points for per game.
      ForRank: int
      /// 1 is the fewest points against per game.
      AgainstRank: int
      /// How many teams are ranked.
      Of: int }

let private perGame (points: int) (r: CollegeRow) : float = float points / float r.Played

/// A team's points per game and its ranks, or why it has none (no games played: the decoder refuses such a team, so this guards a row built another way).
let ratesOf (rows: CollegeRow list) (team: CollegeRow) : Result<Rates, string> =
    if team.Played = 0 then
        Error(sprintf "%s has played no games, so it has no points per game" team.Team)
    else
        let played = rows |> List.filter (fun r -> r.Played > 0)
        let forOf (r: CollegeRow) = perGame r.PointsFor r
        let againstOf (r: CollegeRow) = perGame r.PointsAgainst r
        Ok
            { Team = team
              ForPerGame = forOf team
              AgainstPerGame = againstOf team
              ForRank = 1 + (played |> List.filter (fun r -> forOf r > forOf team) |> List.length)
              AgainstRank = 1 + (played |> List.filter (fun r -> againstOf r < againstOf team) |> List.length)
              Of = List.length played }
