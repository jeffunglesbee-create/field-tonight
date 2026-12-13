module Tables

open Thoth.Json
open Desk
open Standings

// STANDINGS TABLES for Lens 3 (owner 2026-11-30, CC-CMD 3f/3i): a switcher over the leagues whose tables this site decodes from a REAL, captured relay feed with a strict decoder,
// and nothing else. A league without a decoded source has no tab (no placeholder, no fallback). This module is the pure part: which leagues, which relay routes, what each table's
// columns and rows are, which rows are teams playing on tonight's slate, and where a cutline is drawn. `TablesView.fs` draws it.
//
// CUTLINES: the feed's own (owner ruling 2026-12-05, "Zones from the feed"; it replaces the 2026-11-30 ruling that allowed only the UEFA lines at 8 and 24). ESPN's standings entries carry a zone name on the places
// that mean something ("Champions League", "Relegation", "Qualifies for round of 16", ...), and a line is drawn between two adjacent places whose zones differ, by `Stakes.linesOf`: the one definition of a line this site
// has, shared with Scout's table-stakes gate. The page names no zone of its own, so a table whose feed states none has no line (the NBA, NHL and NFL captures carry no note at all). Read here for the seven single-table
// soccer leagues, and for MLS, whose feed is two conference tables: each conference draws the lines its own notes make (`Standings.zoneTablesFromString`, joined by conference name in `ofMls`). Zone notes that cannot be read
// are a named refusal, and so is a conference whose notes and rows do not name the same clubs in the same places: never a table drawn with its lines quietly missing or under the wrong clubs. A line that the page asserts
// and no source supplies is the thing this project refuses.

type League =
    | Nba
    | Nhl
    | Nfl
    | Mls
    | Epl
    | Ucl
    | Uel
    | Uecl
    | Championship
    | LaLiga
    | Bundesliga
    | SerieA
    | Ligue1

/// In the order of the tabs. The five domestic soccer leagues of consumers slice 3c come last, so the tabs that were there keep their places (and `defaultLeague` still picks the first of them with a game).
let all = [ Nba; Nhl; Nfl; Mls; Epl; Ucl; Uel; Uecl; Championship; LaLiga; Bundesliga; SerieA; Ligue1 ]

let key (l: League) =
    match l with
    | Nba -> "nba"
    | Nhl -> "nhl"
    | Nfl -> "nfl"
    | Mls -> "mls"
    | Epl -> "epl"
    | Ucl -> "ucl"
    | Uel -> "uel"
    | Uecl -> "uecl"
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
    | Ucl -> "Champions League"
    | Uel -> "Europa League"
    | Uecl -> "Conference League"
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
    | Uel -> Sport.UEFAEuropaLeague
    | Uecl -> Sport.UEFAEuropaConferenceLeague
    | Championship -> Sport.EFLChampionship
    | LaLiga -> Sport.LaLiga
    | Bundesliga -> Sport.Bundesliga
    | SerieA -> Sport.SerieA
    | Ligue1 -> Sport.Ligue1

/// The relay route a league's table is read from (the same routes the captures of 2026-11-30 and 2026-12-05 were taken from). Pulled when a tab is pressed, once per slate.
let route (l: League) : string =
    match l with
    | Nba -> "/espn-standings/basketball/nba/standings"
    | Nhl -> "/nhl/v1/standings/now"
    // The query parameters are the ones the 2026-12-03 capture was taken with (`scripts/capture-feeds.mjs`); the seed order is the table's order.
    | Nfl -> "/espn-standings/football/nfl/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc"
    | Mls -> "/espn-standings/soccer/usa.1/standings"
    | Epl -> "/espn-standings/soccer/eng.1/standings"
    | Ucl -> "/espn-standings/soccer/uefa.champions/standings"
    | Uel -> "/espn-standings/soccer/uefa.europa/standings"
    | Uecl -> "/espn-standings/soccer/uefa.europa.conf/standings"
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

/// A single-table soccer feed's rows AND the lines its own zone notes draw, or why not. The two decoders read the same entries, so the order the table is drawn in (the feed's) and the order the ranks give must name the same clubs
/// in the same places: if they do not, the lines would fall under the wrong clubs, and that is a refusal by name. Zone notes that cannot be read are a refusal too, never a table drawn with its lines quietly missing.
let private soccerBody (body: string) : Result<Forecast.TableRow list * int list, string> =
    match fromString body with
    | Error why -> Error why
    | Ok rows ->
        match zonesFromString body with
        | Error why -> Error(sprintf "zone notes: %s" why)
        | Ok zones when (zones |> List.map (fun z -> z.Team)) <> (rows |> List.map (fun r -> r.Team)) ->
            Error "the table's order and its ranks disagree, so the zone lines would fall under the wrong clubs"
        | Ok zones -> Ok(rows, Stakes.linesOf zones |> List.map (fun l -> l.Above.Rank))

/// The Premier League: 20 clubs, one table, with the lines its own notes draw (`cut`: after the four Champions League places, the Europa League place and the 17th place, on the real captures).
let ofEpl (games: Game list) (cut: int list) (rows: Forecast.TableRow list) : Section list = soccer Epl games "Premier League" cut rows

/// The UEFA league phase: 36 clubs, one table, with the lines its own notes draw (`cut`: on the real capture after 8, 16 and 24, where "Qualifies for round of 16", the seeded and the unseeded play-offs and "Eliminated" change).
let ofUcl (games: Game list) (cut: int list) (rows: Forecast.TableRow list) : Section list = soccer Ucl games "League phase" cut rows

/// A domestic league of consumers slice 3c: one table, in the feed's own order, with the lines its own notes draw (`cut`); a feed whose entries state no zone gets none.
let ofDomestic (league: League) (heading: string) (games: Game list) (cut: int list) (rows: Forecast.TableRow list) : Section list = soccer league games heading cut rows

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

/// MLS: two conference tables, each ranked within its conference, each with the lines ITS OWN notes draw (`zones`: the notes of each conference, `Stakes.linesOf` over that conference's table). The rows and the notes are
/// two readings of one feed, so a conference's clubs must come out in the same places in both; if the notes name no such conference, or other clubs in other places, the lines would fall under the wrong clubs, and
/// that is a refusal by name.
let ofMls (games: Game list) (zones: (string * ZoneRow list) list) (rows: MlsRow list) : Result<Section list, string> =
    let teams = rows |> List.map (fun r -> r.Team)
    let built =
        rows
        |> List.groupBy (fun r -> r.Conference)
        |> List.map (fun (conf, rs) ->
            let ranked = rs |> List.sortBy (fun r -> r.Rank)
            match zones |> List.tryFind (fun (name, _) -> name = conf) with
            | Some(_, zs) when (zs |> List.map (fun z -> z.Team)) = (ranked |> List.map (fun r -> r.Team)) ->
                Ok
                    { Heading = conf
                      Columns = [ "GP"; "W-D-L"; "GD"; "PTS"; "GF-GA" ]
                      CutlineAfter = Stakes.linesOf zs |> List.map (fun l -> l.Above.Rank)
                      Rows =
                        ranked
                        |> List.map (fun r ->
                            { Rank = r.Rank
                              Team = r.Team
                              Cells = [ string r.Played; sprintf "%d-%d-%d" r.Wins r.Ties r.Losses; signed r.GoalDiff; string r.Points; sprintf "%d-%d" r.GoalsFor r.GoalsAgainst ]
                              Tonight = tonightGame Mls games teams r.Team }) }
            | _ -> Error(sprintf "%s: the zone notes and the rows do not name the same clubs in the same places, so the zone lines would fall under the wrong clubs" conf))
    match built |> List.tryPick (function Error why -> Some why | Ok _ -> None) with
    | Some why -> Error why
    | None -> Ok(built |> List.choose (function Ok section -> Some section | Error _ -> None))

/// Decode a league's body and build its sections. A body that does not decode is an `Error` with the decoder's own reason, never an empty table.
let build (league: League) (games: Game list) (body: string) : Result<Section list, string> =
    match league with
    | Nba -> nbaFromString body |> Result.map (ofNba games)
    | Nhl -> nhlFromString body |> Result.map (ofNhl games)
    | Nfl -> nflFromString body |> Result.map (ofNfl games)
    | Mls ->
        match mlsFromString body with
        | Error why -> Error why
        | Ok rows ->
            match zoneTablesFromString body with
            | Error why -> Error(sprintf "zone notes: %s" why)
            | Ok zones -> ofMls games zones rows
    | Epl -> soccerBody body |> Result.map (fun (rows, cut) -> ofEpl games cut rows)
    | Ucl -> soccerBody body |> Result.map (fun (rows, cut) -> ofUcl games cut rows)
    | Uel -> soccerBody body |> Result.map (fun (rows, cut) -> soccer Uel games "League phase" cut rows)
    | Uecl -> soccerBody body |> Result.map (fun (rows, cut) -> soccer Uecl games "League phase" cut rows)
    | Championship -> soccerBody body |> Result.map (fun (rows, cut) -> ofDomestic Championship "EFL Championship" games cut rows)
    | LaLiga -> soccerBody body |> Result.map (fun (rows, cut) -> ofDomestic LaLiga "La Liga" games cut rows)
    | Bundesliga -> soccerBody body |> Result.map (fun (rows, cut) -> ofDomestic Bundesliga "Bundesliga" games cut rows)
    | SerieA -> soccerBody body |> Result.map (fun (rows, cut) -> ofDomestic SerieA "Serie A" games cut rows)
    | Ligue1 -> soccerBody body |> Result.map (fun (rows, cut) -> ofDomestic Ligue1 "Ligue 1" games cut rows)

/// The tab to show first: the first league (in tab order) with a game on tonight's slate, else the first league. A reader's own choice replaces it.
let defaultLeague (games: Game list) : League =
    all |> List.tryFind (fun l -> games |> List.exists (fun g -> g.Sport = sportOf l)) |> Option.defaultValue Nba

/// Derive EPL European and relegation berth counts directly from the feed's zone notes.
let berthsFromZones (zones: ZoneRow list) : SeasonForecast.BerthSpec =
    let countNote (needle: string) =
        zones
        |> List.filter (fun z -> z.Zone |> Option.exists (fun d -> d.ToLowerInvariant().Contains needle))
        |> List.length
    { Ucl = countNote "champions league"
      Uel = countNote "europa league"
      Uecl = 1
      Relegation = countNote "relegation"
      Source = "espn-standings:eng.1" }

type ProjectionNote =
    | ProjectionActive of MethodTag: string * Summary: string
    | ProjectionRefused of Reason: string

let private pctText (p: float) : string = sprintf "%d%%" (int (System.Math.Round(p * 100.0)))

let private envelopeText (e: SeasonForecast.Envelope) : string =
    let lo = int (System.Math.Round(e.Floor * 100.0))
    let hi = int (System.Math.Round(e.Ceiling * 100.0))
    if lo = hi then sprintf "%d%%" lo else sprintf "%d–%d%%" lo hi

let private clinchPctText (c: SeasonForecast.ClinchState) (p: float) : string =
    match c with
    | SeasonForecast.Clinched -> "100%"
    | SeasonForecast.Eliminated -> "0%"
    | SeasonForecast.Sampled -> pctText p

/// Enrich an already-decoded EPL section list with SeasonForecast columns (`Proj`, `Title`, `UCL`, `UEL`, `Rel`)
/// or return the original sections with a named refusal note.
let withEplProjection (body: string) (fplResult: Result<string, string>) (fxResult: Result<string, string>) (sections: Section list) : Section list * ProjectionNote =
    let projResult =
        match fromString body, zonesFromString body, fplResult, fxResult with
        | Error why, _, _, _ -> Error why
        | _, Error why, _, _ -> Error(sprintf "zone notes: %s" why)
        | _, _, Error why, _ -> Error(sprintf "FPL clubs unavailable (%s)" why)
        | _, _, _, Error why -> Error(sprintf "FPL fixtures unavailable (%s)" why)
        | Ok rows, Ok zones, Ok fplJson, Ok fxJson ->
            match Fpl.ofString fplJson, Fpl.fixturesFromString fxJson with
            | Error why, _ -> Error(sprintf "FPL clubs unreadable (%s)" why)
            | _, Error why -> Error(sprintf "FPL fixtures unreadable (%s)" why)
            | Ok boot, Ok rawFx ->
                match Fpl.remainingForTable rows boot rawFx with
                | Error why -> Error why
                | Ok rem ->
                    let berths = berthsFromZones zones
                    let cfg = { SeasonForecast.TotalMatches = 38; SeasonForecast.Berths = berths; SeasonForecast.Simulations = 2000; SeasonForecast.Seed = 20261204u }
                    match SeasonForecast.simulate cfg rows rem with
                    | SeasonForecast.Refused why -> Error(sprintf "%A" why)
                    | SeasonForecast.Projected(_, clubs) -> Ok(berths, clubs)
    match projResult with
    | Error why -> sections, ProjectionRefused(sprintf "Season projection unavailable: %s" why)
    | Ok(berths, clubs) ->
        let byTeam = clubs |> List.map (fun c -> c.Team, c) |> Map.ofList
        let enriched =
            sections
            |> List.map (fun s ->
                { s with
                    Columns = s.Columns @ [ "Proj"; "Title"; "UCL"; "UEL"; "Rel" ]
                    Rows =
                      s.Rows
                      |> List.map (fun r ->
                          match Map.tryFind r.Team byTeam with
                          | Some c ->
                              { r with
                                  Cells =
                                    r.Cells
                                    @ [ sprintf "%.1f" c.ProjPoints
                                        clinchPctText c.TitleClinch c.TitleProb
                                        envelopeText c.UclRange
                                        envelopeText c.UelRange
                                        clinchPctText c.RelegationClinch c.RelegationProb ] }
                          | None -> { r with Cells = r.Cells @ [ "—"; "—"; "—"; "—"; "—" ] }) })
        enriched,
        ProjectionActive(
            SeasonForecast.METHOD_TAG,
            sprintf "Season projection (%s, N=2000, berths from %s: %d UCL / %d UEL / %d UECL / %d Rel)" SeasonForecast.METHOD_TAG berths.Source berths.Ucl berths.Uel berths.Uecl berths.Relegation)

/// Derive UEFA league-phase berths (direct R16 + knockout playoffs) directly from the feed's zone notes.
let uefaBerthsFromZones (zones: ZoneRow list) : SeasonForecast.BerthSpec =
    let countNote (needle: string) =
        zones
        |> List.filter (fun z -> z.Zone |> Option.exists (fun d -> d.ToLowerInvariant().Contains needle))
        |> List.length
    { Ucl = countNote "round of 16"
      Uel = countNote "knockout phase playoffs"
      Uecl = 0
      Relegation = countNote "eliminated"
      Source = "espn-standings:uefa" }

let uefaTotalMatches (league: League) : int option =
    match league with
    | Ucl | Uel -> Some 8
    | Uecl -> Some 6
    | _ -> None

/// Enrich an already-decoded UEFA league-phase section list with SeasonForecast columns (`Proj`, `Top 8`, `Playoff`, `Out`)
/// or return the original sections with a named refusal note.
let withUefaProjection (league: League) (body: string) (fxResult: Result<SeasonForecast.Fixture list, string>) (sections: Section list) : Section list * ProjectionNote =
    let projResult =
        match uefaTotalMatches league, fromString body, zonesFromString body, fxResult with
        | None, _, _, _ -> Error "not a UEFA league-phase competition"
        | _, Error why, _, _ -> Error why
        | _, _, Error why, _ -> Error(sprintf "zone notes: %s" why)
        | _, _, _, Error why -> Error why
        | Some totalMatches, Ok rows, Ok zones, Ok rem ->
            let berths = uefaBerthsFromZones zones
            let cfg = { SeasonForecast.TotalMatches = totalMatches; SeasonForecast.Berths = berths; SeasonForecast.Simulations = 2000; SeasonForecast.Seed = 20261204u }
            match SeasonForecast.simulate cfg rows rem with
            | SeasonForecast.Refused why -> Error(sprintf "%A" why)
            | SeasonForecast.Projected(_, clubs) -> Ok(berths, totalMatches, clubs)
    match projResult with
    | Error why -> sections, ProjectionRefused(sprintf "Season projection unavailable: %s" why)
    | Ok(berths, totalMatches, clubs) ->
        let byTeam = clubs |> List.map (fun c -> c.Team, c) |> Map.ofList
        let enriched =
            sections
            |> List.map (fun s ->
                { s with
                    Columns = s.Columns @ [ "Proj"; "Top 8"; "Playoff"; "Out" ]
                    Rows =
                      s.Rows
                      |> List.map (fun r ->
                          match Map.tryFind r.Team byTeam with
                          | Some c ->
                              { r with
                                  Cells =
                                    r.Cells
                                    @ [ sprintf "%.1f" c.ProjPoints
                                        envelopeText c.UclRange
                                        envelopeText c.UelRange
                                        clinchPctText c.RelegationClinch c.RelegationProb ] }
                          | None -> { r with Cells = r.Cells @ [ "—"; "—"; "—"; "—" ] }) })
        enriched,
        ProjectionActive(
            SeasonForecast.METHOD_TAG,
            sprintf "League-phase projection (%s, %d matches, N=2000, berths from %s: %d R16 / %d Playoff / %d Out)" SeasonForecast.METHOD_TAG totalMatches berths.Source berths.Ucl berths.Uel berths.Relegation)

let uefaScheduleRoute (league: League) : string option =
    match league with
    | Ucl -> Some "/uefa/schedule/uefa.champions"
    | Uel -> Some "/uefa/schedule/uefa.europa"
    | Uecl -> Some "/uefa/schedule/uefa.europa.conf"
    | _ -> None

type private RawUefaFixture =
    { Completed: bool
      HomeId: string
      AwayId: string }

let private rawUefaFixtureDecoder : Thoth.Json.Decoder<RawUefaFixture> =
    Thoth.Json.Decode.object (fun get ->
        { Completed = get.Required.Field "completed" Thoth.Json.Decode.bool
          HomeId = get.Required.Field "homeId" Thoth.Json.Decode.string
          AwayId = get.Required.Field "awayId" Thoth.Json.Decode.string })

/// Decode `/uefa/schedule/{slug}` and join unplayed fixtures onto `standingsBody` via ESPN team IDs.
let uefaScheduleFromBody (standingsBody: string) (scheduleBody: string) : Result<SeasonForecast.Fixture list, string> =
    match teamIdsFromString standingsBody, Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "fixtures" (Thoth.Json.Decode.list rawUefaFixtureDecoder)) scheduleBody with
    | Error why, _ -> Error why
    | _, Error why -> Error(sprintf "UEFA schedule unreadable (%s)" why)
    | _, Ok [] -> Error "UEFA schedule has no fixtures"
    | Ok byId, Ok raw ->
        let unplayed = raw |> List.filter (fun f -> not f.Completed)
        let rec join acc (fs: RawUefaFixture list) =
            match fs with
            | [] -> Ok(List.rev acc)
            | f :: rest ->
                match Map.tryFind f.HomeId byId, Map.tryFind f.AwayId byId with
                | Some h, Some a -> join ({ SeasonForecast.Home = h; SeasonForecast.Away = a } :: acc) rest
                | None, _ -> Error(sprintf "UEFA fixture home team id %s is not in the standings table" f.HomeId)
                | _, None -> Error(sprintf "UEFA fixture away team id %s is not in the standings table" f.AwayId)
        join [] unplayed

/// Build the seeded 24-club UEFA knockout bracket section from an already-fetched standings body.
let withUefaKnockouts (body: string) (sections: Section list) : Section list * ProjectionNote =
    let tonightByTeam =
        sections
        |> List.collect (fun s -> s.Rows)
        |> List.map (fun r -> r.Team, r.Tonight)
        |> Map.ofList
    match fromString body with
    | Error why -> [], ProjectionRefused(sprintf "Knockout projection refused: %s" why)
    | Ok rows ->
        match SeasonForecast.simulateUefaKnockouts 2000 42u rows with
        | SeasonForecast.KnockoutRefused why -> [], ProjectionRefused(sprintf "Knockout projection refused: %s" why)
        | SeasonForecast.KnockoutProjected(_, clubs) ->
            let koRows =
                clubs
                |> List.map (fun k ->
                    { Rank = k.Seed
                      Team = k.Team
                      Cells =
                        [ string k.Seed
                          pctText k.R16Prob
                          pctText k.QfProb
                          pctText k.SfProb
                          pctText k.FinalProb
                          pctText k.ChampProb ]
                      Tonight = Map.tryFind k.Team tonightByTeam |> Option.flatten })
            let sec =
                { Heading = "Seeded Knockout Bracket"
                  Columns = [ "Seed"; "R16"; "QF"; "SF"; "Final"; "Win" ]
                  Rows = koRows
                  CutlineAfter = [ 8 ] }
            [ sec ],
            ProjectionActive(
                SeasonForecast.METHOD_TAG,
                sprintf "Knockout bracket projection (%s, N=2000, Playoff 9–24 → R16 → QF → SF two-legged + neutral Final)" SeasonForecast.METHOD_TAG)

type NflTeamProj =
    { Abbr: string
      AvgWins: float
      PlayoffProb: float
      DivisionProb: float
      ByeProb: float
      Status: string }

type NflScenarioItem =
    { Week: int
      GameLabel: string
      HomeWinner: string
      HomeProb: float
      HomeDelta: float
      AwayWinner: string
      AwayProb: float
      AwayDelta: float
      Swing: float }

let private nflTeamProjDecoder : Decoder<NflTeamProj> =
    Decode.object (fun get ->
        { Abbr = get.Required.Field "abbr" Decode.string
          AvgWins = get.Required.At [ "projected"; "avgWins" ] Decode.float
          PlayoffProb = get.Required.At [ "projected"; "playoffProb" ] Decode.float
          DivisionProb = get.Required.At [ "projected"; "divisionProb" ] Decode.float
          ByeProb = get.Required.At [ "projected"; "byeProb" ] Decode.float
          Status = get.Required.Field "status" Decode.string })

let private nflProjResponseDecoder : Decoder<string * int * NflTeamProj list> =
    Decode.object (fun get ->
        get.Required.Field "method" Decode.string,
        get.Required.Field "simulations" Decode.int,
        get.Required.Field "teams" (Decode.list nflTeamProjDecoder))

let private nflScenarioItemDecoder : Decoder<NflScenarioItem> =
    Decode.object (fun get ->
        let wk = get.Required.At [ "game"; "week" ] Decode.int
        let away = get.Required.At [ "game"; "away" ] Decode.string
        let home = get.Required.At [ "game"; "home" ] Decode.string
        { Week = wk
          GameLabel = sprintf "Wk %d: %s @ %s" wk away home
          HomeWinner = get.Required.At [ "ifHomeWins"; "winner" ] Decode.string
          HomeProb = get.Required.At [ "ifHomeWins"; "playoffProb" ] Decode.float
          HomeDelta = get.Required.At [ "ifHomeWins"; "deltaPlayoff" ] Decode.float
          AwayWinner = get.Required.At [ "ifAwayWins"; "winner" ] Decode.string
          AwayProb = get.Required.At [ "ifAwayWins"; "playoffProb" ] Decode.float
          AwayDelta = get.Required.At [ "ifAwayWins"; "deltaPlayoff" ] Decode.float
          Swing = get.Required.Field "swingPlayoff" Decode.float })

/// Decode `/nfl/scenarios?team=...` into a list of scenario items.
let nflScenariosFromString (json: string) : Result<string * int * NflScenarioItem list, string> =
    Decode.fromString
        (Decode.object (fun get ->
            get.Required.Field "targetTeam" Decode.string,
            get.Required.Field "simulations" Decode.int,
            get.Required.Field "scenarios" (Decode.list nflScenarioItemDecoder)))
        json

/// Enrich an already-decoded NFL section list with Monte Carlo playoff columns (`Avg W`, `PO%`, `Div%`, `Bye%`).
let withNflProjection (standingsBody: string) (projResult: Result<string, string>) (sections: Section list) : Section list * ProjectionNote =
    let projDecoded =
        match nflFromString standingsBody, projResult with
        | Error why, _ -> Error why
        | _, Error why -> Error(sprintf "NFL projections unavailable (%s)" why)
        | Ok nflRows, Ok projJson ->
            Decode.fromString nflProjResponseDecoder projJson
            |> Result.map (fun (methodTag, sims, teams) -> nflRows, methodTag, sims, teams)
    match projDecoded with
    | Error why -> sections, ProjectionRefused(sprintf "Playoff projection unavailable: %s" why)
    | Ok(nflRows, methodTag, sims, teams) ->
        let abbrevByName = nflRows |> List.map (fun r -> r.Team, r.Abbrev) |> Map.ofList
        let byAbbr = teams |> List.map (fun t -> t.Abbr, t) |> Map.ofList
        let enriched =
            sections
            |> List.map (fun s ->
                { s with
                    Columns = s.Columns @ [ "Avg W"; "PO%"; "Div%"; "Bye%" ]
                    Rows =
                      s.Rows
                      |> List.map (fun r ->
                          let projOpt =
                              Map.tryFind r.Team abbrevByName
                              |> Option.bind (fun ab -> Map.tryFind ab byAbbr)
                          match projOpt with
                          | Some p ->
                              { r with
                                  Cells =
                                    r.Cells
                                    @ [ sprintf "%.1f" p.AvgWins
                                        pctText p.PlayoffProb
                                        pctText p.DivisionProb
                                        pctText p.ByeProb ] }
                          | None -> { r with Cells = r.Cells @ [ "—"; "—"; "—"; "—" ] }) })
        enriched,
        ProjectionActive(
            methodTag,
            sprintf "NFL playoff projection (%s, N=%d, EPA/play Monte Carlo + NFL tiebreakers)" methodTag sims)
