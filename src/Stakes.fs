module Stakes

open Desk
open Standings

// TABLE STAKES (Scout's Gate F). Owner ruling 2026-12-01: "table stakes should definitely be taken into account, as that is the hallmark of English football ... within six points to any of
// the stated lines". A game matters when a club in it is within SIX POINTS of a line the league table STATES. The lines are the feed's own: ESPN's standings entries carry a zone name
// ("Promotion", "Promotion playoffs", "Relegation", and for the Premier League "Champions League", "Europa League"), and a LINE is the boundary between two adjacent places whose zones
// differ (the page invents none: a league whose feed states no zone has no lines, and the gate cannot tell). Read from the real captures of 2026-12-01.
//
// The distance is in POINTS, to the two clubs the line runs between (the last place above it and the first place below it): a club level on points with either is 0 away. Either club in
// the game being within six points is enough (a game one side of which has a line to chase or defend matters; nothing is summed or scored: each side's distance is printed).
//
// ENGLISH LEAGUES ONLY: the four whose tables were captured and read (eng.1 to eng.4). Another league gets its own case with its own capture.

/// How close, in points, a club must be to a line.
let [<Literal>] WITHIN_POINTS = 6

/// The feed's league key for a sport, or None for a sport this gate does not read.
let leagueOf (sport: Sport) : string option =
    match sport with
    | Sport.EPL -> Some "eng.1"
    | Sport.EFLChampionship -> Some "eng.2"
    | Sport.EFLLeagueOne -> Some "eng.3"
    | Sport.EFLLeagueTwo -> Some "eng.4"
    | _ -> None

/// A table that was read, or why it was not.
type Table =
    | Loaded of ZoneRow list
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
        match zonesFromString text with
        | Ok rows -> Loaded rows
        | Error why -> Failed why

/// A line: the boundary between two adjacent places in different zones.
type Line =
    { Above: ZoneRow
      Below: ZoneRow }

let private zoneKey (r: ZoneRow) = r.Zone |> Option.map (fun z -> z.ToLowerInvariant())

/// Every line of a table, top to bottom. A table whose entries state no zone has none.
let linesOf (rows: ZoneRow list) : Line list =
    rows
    |> List.pairwise
    |> List.choose (fun (a, b) -> if zoneKey a <> zoneKey b then Some { Above = a; Below = b } else None)

let private zoneName (r: ZoneRow) = r.Zone |> Option.defaultValue "mid-table"

/// "Promotion / Promotion playoffs": the zone above and the zone below.
let lineName (l: Line) = sprintf "%s / %s" (zoneName l.Above) (zoneName l.Below)

/// A club's distance in points to a line: to the nearer of the two clubs it runs between.
let pointsFrom (l: Line) (club: ZoneRow) : int = min (abs (club.Points - l.Above.Points)) (abs (club.Points - l.Below.Points))

/// The line a club is nearest to and how far (None when the table has no lines).
let nearestLine (rows: ZoneRow list) (club: ZoneRow) : (Line * int) option =
    linesOf rows
    |> List.map (fun l -> (l, pointsFrom l club))
    |> List.sortBy (fun (l, d) -> (d, l.Above.Rank))
    |> List.tryHead

let private ordinal (n: int) =
    let suffix =
        match n % 100, n % 10 with
        | (11 | 12 | 13), _ -> "th"
        | _, 1 -> "st"
        | _, 2 -> "nd"
        | _, 3 -> "rd"
        | _ -> "th"
    sprintf "%d%s" n suffix

type Outcome =
    /// At least one club is within WITHIN_POINTS of a line: the sentence, and the smallest distance (for choosing among games).
    | Stakes of text: string * nearest: int
    | NoStakes of why: string
    /// The input is missing; names it.
    | Cannot of missing: string

let private sideText (club: ZoneRow) (line: Line) (d: int) =
    sprintf "%s (%s, %d pts) is %d point%s from the %s line" club.Team (ordinal club.Rank) club.Points d (if d = 1 then "" else "s") (lineName line)

/// The gate's answer for one game (`sport`, the two team names as the slate says them).
let stakesFor (feed: Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    match leagueOf sport with
    | None -> NoStakes "table stakes are read for the English leagues only"
    | Some league ->
        match feed with
        | NotRead -> Cannot(sprintf "the %s table (not read yet)" league)
        | Answered tables ->
            match Map.tryFind league tables with
            | None -> Cannot(sprintf "the %s table (not asked for)" league)
            | Some(Failed why) -> Cannot(sprintf "the %s table (%s)" league why)
            | Some(Loaded rows) ->
                match linesOf rows with
                | [] -> Cannot(sprintf "the %s table states no zone, so there is no line" league)
                | _ ->
                    match Clash.findRow (fun (r: ZoneRow) -> r.Team) rows home, Clash.findRow (fun (r: ZoneRow) -> r.Team) rows away with
                    | Error why, _ | _, Error why -> Cannot(sprintf "the %s table (%s)" league why)
                    | Ok h, Ok a ->
                        let near =
                            [ h; a ]
                            |> List.choose (fun club -> nearestLine rows club |> Option.map (fun (l, d) -> (club, l, d)))
                            |> List.filter (fun (_, _, d) -> d <= WITHIN_POINTS)
                        match near with
                        | [] -> NoStakes(sprintf "neither club is within %d points of a line (ESPN)" WITHIN_POINTS)
                        | _ ->
                            let text = (near |> List.map (fun (c, l, d) -> sideText c l d) |> String.concat "; ") + " (ESPN)"
                            Stakes(text, near |> List.map (fun (_, _, d) -> d) |> List.min)
