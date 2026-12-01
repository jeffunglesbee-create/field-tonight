module Finder

open Desk

// THE COMMAND PALETTE's brain (owner 2026-11-30, CC-CMD 3f: decoded games by team, sport, venue, network and "OTA"; the four lenses; live tennis draws; the Spoiler Shield).
// Pure: what matches a query and in what order. The DOM (the dialog, arrow keys, focus) is Program.fs. Nothing here fetches, and nothing here reads brief or
// standings text (ruled out of scope for now).

type Item =
    | GameItem of Game
    | LensItem of Lens.Lens
    | DrawItem of id: int * name: string
    | ShieldItem of on: bool

/// What the row says.
let label (item: Item) : string =
    match item with
    | GameItem g -> matchupText g.Sport g.Home g.Away
    | LensItem l -> Lens.label l
    | DrawItem(_, name) -> name + " draw"
    | ShieldItem on -> if on then "Turn the Spoiler Shield off" else "Turn the Spoiler Shield on"

/// The chip on the row.
let kind (item: Item) : string =
    match item with
    | GameItem _ -> "Game"
    | LensItem _ -> "Lens"
    | DrawItem _ -> "Tennis draw"
    | ShieldItem _ -> "Setting"

/// The searchable words of an item, lower-cased. A game is findable by team, league, sport, venue and network, and by "ota" / "free" when its best way to watch is free
/// over the air (`isFreeOta` is `Broadcast.resolveGame ...`'s answer, passed in so this module needs no viewer state).
let private haystack (isFreeOta: Game -> bool) (item: Item) : string =
    let words =
        match item with
        | GameItem g ->
            [ g.Home; g.Away; g.League; (sportMeta g.Sport).Label; defaultArg g.Venue ""; defaultArg g.Streams "" ]
            @ (if isFreeOta g then [ "ota"; "free"; "free ota"; "antenna" ] else [])
        | LensItem l -> [ Lens.label l; "lens"; "view"; Lens.shortcut l ]
        | DrawItem(_, name) -> [ name; "tennis"; "draw" ]
        | ShieldItem _ -> [ "spoiler"; "shield"; "hide scores"; "scores" ]
    words |> String.concat " " |> fun t -> t.ToLowerInvariant()

/// How many rows the palette shows.
let [<Literal>] MAX_RESULTS = 12

/// The rows for a query. Every whitespace-separated word of the query must appear in an item's words (so "heat ota" finds a free-OTA Heat game and "nhl fox" an NHL game
/// on FOX). An empty query lists everything the palette can do. Order is stable and means something: the lenses, the shield, the draws, then games by kickoff.
let search (query: string) (isFreeOta: Game -> bool) (games: Game list) (draws: (int * string) list) (shieldOn: bool) : Item list =
    let everything =
        [ for l in Lens.all -> LensItem l
          yield ShieldItem shieldOn
          for (id, name) in draws -> DrawItem(id, name)
          yield!
              games
              |> List.sortBy (fun g -> g.StartTime |> Option.defaultValue System.DateTimeOffset.MaxValue)
              |> List.map GameItem ]
    let words = query.Trim().ToLowerInvariant().Split([| ' '; '\t' |], System.StringSplitOptions.RemoveEmptyEntries) |> Array.toList
    everything
    |> List.filter (fun item ->
        let hay = haystack isFreeOta item
        words |> List.forall (fun w -> hay.Contains w))
    |> List.truncate MAX_RESULTS
