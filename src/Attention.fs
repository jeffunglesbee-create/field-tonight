module Attention

open System
open Desk
open LiveScore

// Named-Condition Live Attention Strip (One to Watch + "Coming Up" Watch Window).
//
// Ported and upgraded from jubilant-bassoon (`buildOTWStateLabel`, `fieldGameTier`,
// `_otwGetLiveTier`, `renderWatchWindow`). Unifies jubilant-bassoon's two
// competing tier functions into a single pure F# state machine driven strictly
// by factual NAMED BINARY CONDITIONS (ADR-002 Defense 3) — zero composite drama
// scores, zero hardcoded score thresholds, zero Drama Dial needed.

/// Factual binary game states cleared under ADR-002 Defense 3.
type LiveCondition =
    | Overtime
    | AddedTime
    | CloseLate
    | PlayoffElimination

type LiveSnapshot =
    { Game: Game
      State: GameState
      Reading: LiveReading }

type BannerState =
    | Fire of game: Game * conditions: LiveCondition list
    | Live of game: Game * liveCount: int
    | Soon of game: Game * minutesUntil: int
    | Tonight of game: Game * upcomingCount: int
    | Quiet

type AttentionReport =
    { Banner: BannerState
      ComingUp: (Game * int) list }

let SOON_WINDOW_MINUTES = 90.0

let conditionLabel (c: LiveCondition) : string =
    match c with
    | Overtime -> "Overtime"
    | AddedTime -> "Added time"
    | CloseLate -> "Close late"
    | PlayoffElimination -> "Elimination"

let bannerTag (b: BannerState) : string =
    match b with
    | Fire _ -> "FIRE"
    | Live _ -> "LIVE"
    | Soon _ -> "SOON"
    | Tonight _ -> "TONIGHT"
    | Quiet -> "QUIET"

let private clockOf (r: LiveReading) : string option =
    match r with
    | LiveNow(_, _, clk) -> clk
    | HalfTime _ | FullTime _ | GameOver _ | LiveStopped _ | LiveUnavailable _ | NoReading -> None

let private parseLeadingInt (s: string) : int option =
    let digits =
        s.Trim()
        |> Seq.takeWhile Char.IsDigit
        |> Seq.toArray
        |> String
    if digits = "" then None
    else
        match Int32.TryParse digits with
        | true, n -> Some n
        | _ -> None

let private parseInning (clk: string) : int option =
    let parts = clk.Trim().Split([| ' ' |], StringSplitOptions.RemoveEmptyEntries)
    if parts.Length >= 2 then
        let p0 = parts.[0].ToLowerInvariant()
        if p0 = "top" || p0 = "bot" || p0 = "mid" || p0 = "end" || p0 = "inn" then
            parseLeadingInt parts.[1]
        else None
    else None

let private isOvertimeClock (clk: string) : bool =
    let u = clk.Trim().ToUpperInvariant()
    u = "OT" || u.StartsWith "OT " || u.Contains " OT"
    || u.StartsWith "2OT" || u.StartsWith "3OT" || u.StartsWith "4OT"
    || u = "ET" || u.StartsWith "ET " || u = "SO" || u.StartsWith "SO "

let private isCloseLate (sport: Sport) (margin: int) (clkOpt: string option) : bool =
    match clkOpt with
    | None -> false
    | Some raw ->
        let clk = raw.Trim()
        let upper = clk.ToUpperInvariant()
        if (sportMeta sport).IsSoccer then
            if margin > 1 then false
            else
                match parseLeadingInt clk with
                | Some minute -> minute >= 75
                | None -> false
        else
            match sport with
            | Sport.NBA | Sport.WNBA ->
                margin <= 5 && (upper.StartsWith "Q4" || isOvertimeClock clk)
            | Sport.CBB ->
                margin <= 5 && (upper.StartsWith "H2" || isOvertimeClock clk)
            | Sport.NFL | Sport.CFB | Sport.CFL | Sport.UFL ->
                margin <= 8 && (upper.StartsWith "Q4" || isOvertimeClock clk)
            | Sport.NHL ->
                margin <= 1 && (upper.StartsWith "P3" || isOvertimeClock clk)
            | Sport.MLB ->
                if margin > 2 then false
                else
                    match parseInning clk with
                    | Some inn -> inn >= 8
                    | None -> false
            | _ -> false

let private isPlayoffElimination (g: Game) : bool =
    let tagMatch =
        match g.Tags with
        | Decoded tags ->
            tags
            |> List.exists (fun t ->
                let l = t.Trim().ToLowerInvariant()
                l = "elimination" || l = "game7" || l = "game 7" || l = "do-or-die")
        | NotPresent | Malformed _ -> false
    let noteMatch =
        match g.Note with
        | Some n ->
            let l = n.ToLowerInvariant()
            l.Contains "game 7" || l.Contains "elimination"
        | None -> false
    tagMatch || noteMatch

/// Evaluates all active named binary conditions for a live game snapshot.
/// Returns [] for Scheduled or Final games (never fires outside InProgress).
let conditionsFor (snap: LiveSnapshot) : LiveCondition list =
    match snap.State with
    | InProgress(h, a) ->
        let clkOpt = clockOf snap.Reading
        let margin = abs (h - a)
        [ if snap.Game.Overtime = WentToOvertime || (clkOpt |> Option.exists isOvertimeClock) then
              yield Overtime
          if (sportMeta snap.Game.Sport).IsSoccer && (clkOpt |> Option.exists (fun c -> c.Contains "+")) then
              yield AddedTime
          if isCloseLate snap.Game.Sport margin clkOpt then
              yield CloseLate
          if isPlayoffElimination snap.Game then
              yield PlayoffElimination ]
    | Scheduled | Final _ -> []

let private conditionRank (c: LiveCondition) : int =
    match c with
    | Overtime -> 0
    | AddedTime -> 1
    | CloseLate -> 2
    | PlayoffElimination -> 3

/// Pure 5-state OTW + Coming Up evaluator at a fixed instant `now`.
let evaluate (now: DateTimeOffset) (snaps: LiveSnapshot list) : AttentionReport =
    let liveSnaps =
        snaps
        |> List.filter (fun s -> match s.State with InProgress _ -> true | _ -> false)

    let fireSnaps =
        liveSnaps
        |> List.choose (fun s ->
            match conditionsFor s with
            | [] -> None
            | conds -> Some(s, conds))
        |> List.sortBy (fun (s, conds) ->
            (-(List.length conds),
             conds |> List.map conditionRank |> List.min,
             s.Game.Id))

    let scheduledFuture =
        snaps
        |> List.choose (fun s ->
            match s.State, s.Game.StartTime with
            | Scheduled, Some st when st > now ->
                let mins = (st - now).TotalMinutes
                Some(s.Game, mins)
            | _ -> None)
        |> List.sortBy snd

    let comingUp =
        scheduledFuture
        |> List.choose (fun (g, mins) ->
            if mins <= SOON_WINDOW_MINUTES then
                Some(g, max 1 (int (Math.Ceiling mins)))
            else None)

    let banner =
        match fireSnaps with
        | (top, conds) :: _ -> Fire(top.Game, conds)
        | [] ->
            match liveSnaps with
            | first :: _ -> Live(first.Game, List.length liveSnaps)
            | [] ->
                match comingUp with
                | (first, mins) :: _ -> Soon(first, mins)
                | [] ->
                    match scheduledFuture with
                    | (first, _) :: _ -> Tonight(first, List.length scheduledFuture)
                    | [] ->
                        let anyScheduled =
                            snaps
                            |> List.filter (fun s -> match s.State with Scheduled -> true | _ -> false)
                        match anyScheduled with
                        | first :: _ -> Tonight(first.Game, List.length anyScheduled)
                        | [] -> Quiet

    { Banner = banner; ComingUp = comingUp }
