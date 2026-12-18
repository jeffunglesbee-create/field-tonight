module PicksCensus

open System
open Thoth.Json
open Desk

// What the relay's archive holds for a day, and how Scout's own gates rule on it, counted per sport (owner, 2026-12-18: MLB, golf and WNBA "would factor in to picks made 5-1-26 to present"; the question
// behind this module: of the days whose reconstructed Scout's Pick was held, is it the archive's missing `streams` that held it, and how many days lack a sport entirely). Counts only: no id, no value.
//
// Each game is asked of `Scout.scoutVerdictWith Scout.noFeeds`, the same verdict the reconstruction used (a verdict reads the game's fields and never its state, so a finished game needs no putting back).
// `held` is the verdict BroadcastUnknown: the broadcast cannot be told from the game, so the game cannot be ruled on.

let private sportKey (g: Game) : string = (sportMeta g.Sport).Label

let private countBy (f: Game -> string) (games: Game list) : (string * int) list =
    games |> List.countBy f |> List.sortBy fst

/// One day's counts as JSON. `games`: every game of the slate. Pure.
let dayCounts (day: string) (seriesEntries: int) (games: Game list) : JsonValue =
    let slate = games
    let verdict (g: Game) = Scout.scoutVerdictWith Scout.noFeeds g seriesEntries
    let bucket (g: Game) =
        match verdict g with
        | Scout.Qualifying _ -> "qualifying"
        | Scout.BroadcastUnknown _ -> "held"
        | Scout.Disqualified _ -> "disqualified"
        | Scout.NotQualifying _ -> "notQualifying"
        | Scout.Indeterminate _ -> "indeterminate"
    let hasStreams (g: Game) = match g.Streams with Some s when s.Trim() <> "" -> true | _ -> false
    let counts (pairs: (string * int) list) = Encode.object [ for k, n in pairs -> k, Encode.int n ]
    Encode.object
        [ "day", Encode.string day
          "games", counts (countBy sportKey slate)
          "withStreams", counts (countBy sportKey (slate |> List.filter hasStreams))
          "withStartTime", counts (countBy sportKey (slate |> List.filter (fun g -> g.StartTime.IsSome)))
          "verdicts",
          Encode.object
              [ for sport, gs in slate |> List.groupBy sportKey |> List.sortBy fst ->
                    sport, counts (countBy bucket gs) ] ]
