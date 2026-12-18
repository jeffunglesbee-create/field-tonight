module PicksReconstruct

open System
open Thoth.Json
open Desk

// A PAST day's three picks, reconstructed (owner, 2026-12-18: "Past day picks, we want them reconstructed in a way that doesn't overwrite anything"). The page cannot answer for a past day after the fact:
// it drops every finished game, and an archived past game is finished whatever the clock says (picks-record run 50308008960). So the day's games are taken from the relay's archive
// (`/context/date/<day>`) and put back as they stood BEFORE they began (`preSlate`), and the same Scout and Deep Cuts code the page runs is asked at an instant before the day's first window, with Field's
// Pick as the relay stored it that day (`/analytics/newspaper/<day>`) and excluded from the lower tiers (the owner's order: field, then scout, then deep).
//
// What this is NOT, and the record says so: a copy of what the page showed. Gates B (milestones), C (clash) and F (table stakes) read standings and statistics as they are NOW; for a past day they are
// not available, so they are not asked (`Scout.noFeeds`: each answers "cannot tell", never an invented yes or no). The pick is the one the broadcast, series, tournament-stakes and coin-flip gates make.
// A reconstructed pick can therefore differ from the one the page made that morning, and it lives in its own file, beside the recorded one and never in place of it.
//
// Only ids and gate NAMES are written: no panel text and no market value (Rule 45: the terms of the data sources are for a human to read, and nothing here mirrors a source).

let METHOD = "pre-slate-v1"

/// The feeds a past date cannot give, named in every record.
let FEEDS_UNAVAILABLE = [ "milestones (Gate B)"; "clash (Gate C)"; "table stakes (Gate F)" ]

/// The game as it stood before it began: no score, not finalised, no overtime, no closing line (the closing line is written at kickoff).
let preSlate (g: Game) : Game =
    { g with HomeScore = None; AwayScore = None; FinalizedAt = None; Overtime = RegulationOnly; ClosingOdds = NotPresent }

let private outcomeLabel (o: Scout.ScoutOutcome) : string =
    match o with
    | Scout.Chosen _ -> "chosen"
    | Scout.AllFinished _ -> "all-finished"
    | Scout.NoneQualify -> "none-qualify"
    | Scout.AllHeldOnBroadcast _ -> "held-on-broadcast"

let chosenId (o: Scout.ScoutOutcome) : string option =
    match o with
    | Scout.Chosen c -> Some c.Choice.Id
    | _ -> None

let private choiceJson (o: Scout.ScoutOutcome) : JsonValue =
    match o with
    | Scout.Chosen c ->
        Encode.object
            [ "gameId", Encode.string c.Choice.Id
              "outcome", Encode.string "chosen"
              "gates", Encode.list (c.Gates |> List.map (fun g -> Encode.string g.Name))
              "basis", Encode.string c.Basis
              "levelWith", Encode.list (c.Level |> List.map (fun g -> Encode.string g.Id)) ]
    | other -> Encode.object [ "gameId", Encode.nil; "outcome", Encode.string (outcomeLabel other) ]

/// The game ids named by more than one pick (should be none: each tier excludes the ones above it).
let duplicates (ids: string list) : string list =
    ids |> List.countBy id |> List.filter (fun (_, n) -> n > 1) |> List.map fst

/// The reconstruction of `day` as of `asOf`. `fieldId` is Field's Pick as the relay stored it (None: it passed, or there is no pick for the day), `fieldNote` says which. Pure.
let reconstruct (day: string) (asOf: DateTimeOffset) (builtAt: string) (fieldId: string option) (fieldNote: string) (seriesEntries: int) (games: Game list) : JsonValue =
    let slate = games |> List.map preSlate
    let fieldExcluded = fieldId |> Option.toList |> Set.ofList
    let scout = Scout.chooseScoutExcludingAtWith fieldExcluded Scout.noFeeds asOf slate seriesEntries
    let deepExcluded = Set.union fieldExcluded (chosenId scout |> Option.toList |> Set.ofList)
    let board = DeepCuts.boardExcludingAtWith deepExcluded Scout.noFeeds asOf day slate seriesEntries
    let deep = board.Windows |> List.map (fun r -> r.Window.Id, r.Outcome)
    let named = (fieldId |> Option.toList) @ (chosenId scout |> Option.toList) @ (deep |> List.choose (fun (_, o) -> chosenId o))
    Encode.object
        [ "day", Encode.string day
          "method", Encode.string METHOD
          "reconstructed", Encode.bool true
          "asOf", Encode.string (asOf.ToString("yyyy-MM-ddTHH:mm:ssZ"))
          "builtAt", Encode.string builtAt
          "field", Encode.object [ "gameId", (match fieldId with Some id -> Encode.string id | None -> Encode.nil); "note", Encode.string fieldNote ]
          "scout", choiceJson scout
          "deep", Encode.list (deep |> List.map (fun (w, o) -> Encode.object [ "window", Encode.string w; "pick", choiceJson o ]))
          "feedsUnavailable", Encode.list (FEEDS_UNAVAILABLE |> List.map Encode.string)
          "inputs", Encode.object [ "games", Encode.int (List.length games); "seriesEntries", Encode.int seriesEntries ]
          "duplicates", Encode.list (duplicates named |> List.map Encode.string) ]
