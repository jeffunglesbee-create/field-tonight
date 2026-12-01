module Splits

open Desk
open Standings

// TONIGHT'S MATCHUP SPLITS (CC-CMD 3i): the two teams' season numbers side by side, from the feeds the page already reads for Scout's Gate C (`Clash.Feed`), each row attributed.
//
//   NBA  record, last 10, points for / against per game, point difference            (ESPN standings; named PPG, never a "rating")
//   NHL  power play %, penalty kill %, goals for / against per game                   (NHL.com team summary)
//
// NOT here, by ruling: NBA Off/Def Rating and NHL 5v5 xGF% (no live source); NHL record, last 10 and streak (a third feed, `/nhl/v1/standings/now`, which this page reads only for the
// standings tab). A team the table cannot place, or a feed that was not read, is `Cannot` with the reason: never a row of blanks, never a number from somewhere else.

type Row = { Label: string; Home: string; Away: string }

type Outcome =
    /// `Source` is printed once under the block.
    | Splits of source: string * rows: Row list
    | NotApplicable
    | Cannot of reason: string

let private nba (rows: NbaRow list) (home: string) (away: string) : Outcome =
    match Clash.findRow (fun (r: NbaRow) -> r.Team) rows home, Clash.findRow (fun (r: NbaRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NBA standings (%s)" why)
    | Ok h, Ok a ->
        let row label (f: NbaRow -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            "ESPN",
            [ row "Record" (fun r -> sprintf "%d-%d" r.Wins r.Losses)
              row "Last 10" (fun r -> r.LastTen)
              row "PPG" (fun r -> sprintf "%.1f" r.AvgPointsFor)
              row "PPG allowed" (fun r -> sprintf "%.1f" r.AvgPointsAgainst)
              row "Point diff" (fun r -> sprintf "%+.1f" r.Diff) ]
        )

let private nhl (rows: NhlSummaryRow list) (home: string) (away: string) : Outcome =
    match Clash.findRow (fun (r: NhlSummaryRow) -> r.Team) rows home, Clash.findRow (fun (r: NhlSummaryRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NHL team summary (%s)" why)
    | Ok h, Ok a ->
        let row label (f: NhlSummaryRow -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            "NHL.com",
            [ row "Power play" (fun r -> sprintf "%.1f%%" (r.PowerPlayPct * 100.0))
              row "Penalty kill" (fun r -> sprintf "%.1f%%" (r.PenaltyKillPct * 100.0))
              row "Goals for / game" (fun r -> sprintf "%.2f" r.GoalsForPerGame)
              row "Goals against / game" (fun r -> sprintf "%.2f" r.GoalsAgainstPerGame) ]
        )

let splitsFor (feed: Clash.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    match sport with
    | Sport.NBA ->
        match feed with
        | Clash.NotRead -> Cannot "NBA team stats (not read yet)"
        | Clash.Answered(Clash.Failed why, _) -> Cannot(sprintf "NBA team stats (%s)" why)
        | Clash.Answered(Clash.Loaded rows, _) -> nba rows home away
    | Sport.NHL ->
        match feed with
        | Clash.NotRead -> Cannot "NHL team stats (not read yet)"
        | Clash.Answered(_, Clash.Failed why) -> Cannot(sprintf "NHL team stats (%s)" why)
        | Clash.Answered(_, Clash.Loaded rows) -> nhl rows home away
    | _ -> NotApplicable
