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

/// v2 is v1 plus a fill of MLB games whose archive `streams` is null (owner, 2026-12-18: "Yes, build the MLB fill from derived verdicts"). v2 lives in its own directory beside v1 and never over it.
let METHOD_V2 = "pre-slate-v2"

/// v3 is v1's computation over the archive AFTER the relay backfilled blank `streams` (field-relay-nba docs/CC-CMD-2026-12-18-archive-streams-gap.md; 768 rows filled by 2026-12-19). It carries no fill of its own:
/// the archive now holds the broadcasts, so there is no derived verdict to add. It lives in its own directory beside v1 and v2 and never over them.
let METHOD_V3 = "pre-slate-v3"

/// The two derived verdicts a fill carries, as the runner writes them. NEVER a broadcaster name (Rule 45: vendor terms are for a human to read, and a name is the vendor's own text).
let FILL_NATIONAL = "national"
let FILL_REGIONAL = "regional"

/// The stand-in `streams` strings, spelled as Scout's own registry spells them, so Gate 0 answers exactly as it would for an archive row that carried the outlets: ESPN is on Scout's national list
/// (the game is on no local feed: does not qualify), "MLB.TV" is on its local list (a viewer can find the game: qualifies). They are used in memory only; the record stores the verdict word.
let private STAND_IN_NATIONAL = "ESPN"
let private STAND_IN_REGIONAL = "MLB.TV"

let private isBlank (s: string option) = match s with None -> true | Some v -> String.IsNullOrWhiteSpace v

/// Puts a derived verdict back on a game whose archive `streams` is null or blank. A game that HAS streams is never touched (the archive's own words outrank a derived one), and only MLB games are asked for.
/// Returns the game and whether it was filled. Pure.
let applyFill (fill: Map<string, string>) (g: Game) : Game * bool =
    if g.Sport <> Sport.MLB || not (isBlank g.Streams) then g, false
    else
        match Map.tryFind g.Id fill with
        | Some v when v = FILL_NATIONAL -> { g with Streams = Some STAND_IN_NATIONAL }, true
        | Some v when v = FILL_REGIONAL -> { g with Streams = Some STAND_IN_REGIONAL }, true
        | _ -> g, false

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

/// The reconstruction of `day` as of `asOf`, with `fill` applied first (empty for v1). `fieldId` is Field's Pick as the relay stored it (None: it passed, or there is no pick for the day), `fieldNote` says which. Pure.
let private build (methodName: string) (extra: (string * JsonValue) list) (fill: Map<string, string>) (day: string) (asOf: DateTimeOffset) (builtAt: string) (fieldId: string option) (fieldNote: string) (seriesEntries: int) (games: Game list) : JsonValue =
    let slate = games |> List.map (fun g -> g |> applyFill fill |> fst |> preSlate)
    let fieldExcluded = fieldId |> Option.toList |> Set.ofList
    let scout = Scout.chooseScoutExcludingAtWith fieldExcluded Scout.noFeeds asOf slate seriesEntries
    let deepExcluded = Set.union fieldExcluded (chosenId scout |> Option.toList |> Set.ofList)
    let board = DeepCuts.boardExcludingAtWith deepExcluded Scout.noFeeds asOf day slate seriesEntries
    let deep = board.Windows |> List.map (fun r -> r.Window.Id, r.Outcome)
    let named = (fieldId |> Option.toList) @ (chosenId scout |> Option.toList) @ (deep |> List.choose (fun (_, o) -> chosenId o))
    Encode.object
        ([ "day", Encode.string day
           "method", Encode.string methodName
           "reconstructed", Encode.bool true
           "asOf", Encode.string (asOf.ToString("yyyy-MM-ddTHH:mm:ssZ"))
           "builtAt", Encode.string builtAt
           "field", Encode.object [ "gameId", (match fieldId with Some id -> Encode.string id | None -> Encode.nil); "note", Encode.string fieldNote ]
           "scout", choiceJson scout
           "deep", Encode.list (deep |> List.map (fun (w, o) -> Encode.object [ "window", Encode.string w; "pick", choiceJson o ]))
           "feedsUnavailable", Encode.list (FEEDS_UNAVAILABLE |> List.map Encode.string)
           "inputs", Encode.object [ "games", Encode.int (List.length games); "seriesEntries", Encode.int seriesEntries ]
           "duplicates", Encode.list (duplicates named |> List.map Encode.string) ]
         @ extra)

/// v1: the day as the archive holds it. Pure.
let reconstruct (day: string) (asOf: DateTimeOffset) (builtAt: string) (fieldId: string option) (fieldNote: string) (seriesEntries: int) (games: Game list) : JsonValue =
    build METHOD [] Map.empty day asOf builtAt fieldId fieldNote seriesEntries games

/// The ids of the games `fill` would change on this day, in the order they appear. Pure.
let filledIds (fill: Map<string, string>) (games: Game list) : string list =
    games |> List.choose (fun g -> match applyFill fill g with | _, true -> Some g.Id | _ -> None)

let FILL_SOURCE = "MLB's schedule feed: a game whose TV broadcasts are all flagged national is national; one with any TV broadcast not flagged national is regional. Only the verdict is kept, never a broadcaster's name."

/// v2: v1 with each MLB game the archive left without `streams` given the derived verdict in `fill` (game id -> "national" | "regional"). The record carries `broadcastFill` (id -> verdict, only for games actually filled) and
/// says where the verdict came from. Pure.
let reconstructFilled (fill: Map<string, string>) (day: string) (asOf: DateTimeOffset) (builtAt: string) (fieldId: string option) (fieldNote: string) (seriesEntries: int) (games: Game list) : JsonValue =
    let ids = filledIds fill games
    let applied = ids |> List.map (fun id -> id, Map.find id fill)
    build METHOD_V2
        [ "broadcastFill", Encode.object (applied |> List.map (fun (id, v) -> id, Encode.string v))
          "filled", Encode.int (List.length applied)
          "fillSource", Encode.string FILL_SOURCE ]
        fill day asOf builtAt fieldId fieldNote seriesEntries games

/// v3: v1's picks from the archive as it stands now. The record differs from v1 only in its method (and in the games the archive now has streams for). Pure.
let reconstructV3 (day: string) (asOf: DateTimeOffset) (builtAt: string) (fieldId: string option) (fieldNote: string) (seriesEntries: int) (games: Game list) : JsonValue =
    build METHOD_V3 [] Map.empty day asOf builtAt fieldId fieldNote seriesEntries games
