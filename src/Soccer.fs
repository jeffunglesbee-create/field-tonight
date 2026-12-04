module Soccer

open Desk
open Standings

// SOCCER: THE LEAGUE TABLES THE SLATE'S CLUBS ARE PLACED IN (consumers slice 3, 2026-12-04).
//
// One typed table per league (`Standings.soccerFromString`), read once per slate for each league that has a game on it (`Program.fs`: the SAME memoised pull the Standings tab, the Dossier and
// Scout's Gate F use, one request per table). What reads it: the Dossier's goals-per-game block (`Splits.soccerGoalsFor`) and Scout's Gate C (`Clash.soccerClashFor`).
//
// THE JOIN IS BY ESPN TEAM ID. The slate row carries `home_team_id` and `away_team_id` and every table entry carries `team.id`; of the 172 captured soccer rows the id join places the 69 that
// carry ids, 69 of 69, and the name join places 161 of 172 (see the header of `Standings.fs`'s soccer section). A row with no ids is `Cannot`, saying so, and is NOT retried by name: one
// way to place a club, named when it fails. A row naming the same club on both sides, or an id the table does not have, is `Cannot` too.
//
// THE RATE IS PER GAME PLAYED. Goals for and against are season totals and clubs have played different numbers of games (Tottenham and Fulham 12, the rest of the Premier League 13 on the
// 2026-12-03 capture), so a total is not comparable between clubs and a per-game figure is. A club that has played no games has no rate and is left out of the ranking (and says so if
// it is one of the two asked about); it is never a rate of zero.
//
// RANKS: rank 1 is best, which is the MOST goals for per game and the FEWEST goals against per game. A tie shares a rank (the strictly better count plus one, as `Nfl.rankOf` and `Clash`
// do). The denominator printed with a rank is the number of clubs ranked, not the league's nominal size.

/// The ESPN league key a sport's table is read through, or None for a sport this reads nothing for. The relay's route is `route`.
let leagueOf (sport: Sport) : string option =
    match sport with
    | Sport.EPL -> Some "eng.1"
    | Sport.EFLChampionship -> Some "eng.2"
    | Sport.EFLLeagueOne -> Some "eng.3"
    | Sport.EFLLeagueTwo -> Some "eng.4"
    | Sport.LaLiga -> Some "esp.1"
    | Sport.Bundesliga -> Some "ger.1"
    | Sport.SerieA -> Some "ita.1"
    | Sport.Ligue1 -> Some "fra.1"
    | Sport.MLS -> Some "usa.1"
    | Sport.UEFAChampionsLeague -> Some "uefa.champions"
    | _ -> None

/// The relay route of a league's table. It is the route `Tables.route` and Gate F's pull already use for these leagues, spelled the same, so the page's memo makes ONE request per table.
let route (key: string) : string = sprintf "/espn-standings/soccer/%s/standings" key

/// A table that was read, or why it was not.
type Table =
    | Loaded of SoccerRow list
    | Failed of string

/// What the page has read so far: nothing yet, or each league's table (or its failure) by key.
type Feed =
    | NotRead
    | Answered of Map<string, Table>

/// Decode a league's body into a Table. A body that does not decode is `Failed` with the decoder's own reason, never an empty table.
let tableOf (body: Result<string, string>) : Table =
    match body with
    | Error why -> Failed why
    | Ok text ->
        match soccerFromString text with
        | Ok rows -> Loaded rows
        | Error why -> Failed why

/// The league table a sport's games are placed in, or why there is none.
let rowsFor (feed: Feed) (sport: Sport) : Result<SoccerRow list, string> =
    match leagueOf sport with
    | None -> Error "no league table is read for this competition"
    | Some key ->
        match feed with
        | NotRead -> Error(sprintf "the %s table (not read yet)" key)
        | Answered tables ->
            match Map.tryFind key tables with
            | None -> Error(sprintf "the %s table (not asked for)" key)
            | Some(Failed why) -> Error(sprintf "the %s table (%s)" key why)
            | Some(Loaded rows) -> Ok rows

/// Said when the slate row has no team ids.
let noTeamIds = "the slate row carries no team ids to match the table's clubs against"

/// The two clubs a game's team ids name in the table (home first), or why not.
let clubsOf (rows: SoccerRow list) (g: Game) : Result<SoccerRow * SoccerRow, string> =
    match g.HomeTeamId, g.AwayTeamId with
    | Some h, Some a when h = a -> Error(sprintf "the slate row names team id %s on both sides" h)
    | Some h, Some a ->
        let find (id: string) =
            match rows |> List.filter (fun r -> r.Id = id) with
            | [ one ] -> Ok one
            | [] -> Error(sprintf "team id %s is not in the table" id)
            | _ -> Error(sprintf "team id %s names more than one row of the table" id)
        match find h, find a with
        | Ok hr, Ok ar -> Ok(hr, ar)
        | Error why, _
        | _, Error why -> Error why
    | _ -> Error noTeamIds

/// One club's goals per game and where it ranks, of the clubs that have played.
type Rates =
    { Club: SoccerRow
      ForPerGame: float
      AgainstPerGame: float
      /// 1 is the most goals for per game.
      ForRank: int
      /// 1 is the fewest goals against per game.
      AgainstRank: int
      /// How many clubs are ranked (those with at least one game played).
      Of: int }

/// A club's goals per game and its ranks among the table's clubs that have played, or why it has none.
let ratesOf (rows: SoccerRow list) (club: SoccerRow) : Result<Rates, string> =
    if club.Played = 0 then
        Error(sprintf "%s has played no games, so it has no goals per game" club.Team)
    else
        let perGame goals (r: SoccerRow) = float goals / float r.Played
        let played = rows |> List.filter (fun r -> r.Played > 0)
        let forOf (r: SoccerRow) = perGame r.GoalsFor r
        let againstOf (r: SoccerRow) = perGame r.GoalsAgainst r
        Ok
            { Club = club
              ForPerGame = forOf club
              AgainstPerGame = againstOf club
              ForRank = 1 + (played |> List.filter (fun r -> forOf r > forOf club) |> List.length)
              AgainstRank = 1 + (played |> List.filter (fun r -> againstOf r < againstOf club) |> List.length)
              Of = List.length played }
