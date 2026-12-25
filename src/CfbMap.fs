module CfbMap

// The zone map of one college football game: where each offense has passed and run this season, as shares by depth and direction, beside the college average.
//
// The numbers are made in field-laboratory (scripts/cfb-map-run.mjs, on a runner; the CFBD play rows never leave it) and shipped with this site as
// site/cfb-map/<ESPN event id>.json, byte for byte as the run printed them. build-site joins them into public/cfb-map.json. A map is frozen before its game by
// construction (the game's own plays are left out). Nothing here ranks games or recommends one.

open Thoth.Json
open Desk

/// The six passing zones and three run directions, in the order every share list is in. A file that states another order is refused.
let passZones = [ "short left"; "short middle"; "short right"; "deep left"; "deep middle"; "deep right" ]
let runZones = [ "run left"; "run middle"; "run right" ]

type Team =
    { Name: string
      Home: bool
      PassPlays: int
      Pass: float list
      RunPlays: int
      Run: float list }

/// What one offense then did in the game the map was made for: shares of that game's passes and runs with a recorded zone.
type Got =
    { PassPlays: int
      Pass: float list
      RunPlays: int
      Run: float list }

/// The laboratory's comparison of one completed game with its map (site/cfb-actual/, joined on by build-site only to the map it was compared against).
type Actual =
    { GameId: string
      Teams: Map<string, Got>
      /// How much more (or less) often this stadium's records put a run left, middle, right. The map has it taken out; the game's own numbers do not.
      StadiumRun: float list option }

type GameMap =
    { GameId: string
      LeaguePass: float list
      LeagueRun: float list
      /// Air yards from which a pass is deep, stated only when that is true of at least 99% of the passes with a recorded distance.
      DeepFrom: int option
      /// The visitor first, then the home side: the order the card names them.
      Teams: Team list
      /// `None` until the game has been compared.
      Actual: Actual option }

type Maps = Map<string, GameMap>

/// One zone of one team: its share, the college average's, and the difference in points.
type Cell =
    { Zone: string
      Share: float
      League: float
      Points: float }

let private parts (expected: int) (xs: float list) : Decoder<float list> =
    if List.length xs <> expected then Decode.fail (sprintf "Expecting %d shares but got %d" expected (List.length xs))
    elif xs |> List.exists (fun x -> x < 0.0 || x > 1.0) || abs (List.sum xs - 1.0) > 0.001 then Decode.fail "Expecting shares that are parts of one whole"
    else Decode.succeed xs

let private shares (expected: int) : Decoder<float list> = Decode.list Decode.float |> Decode.andThen (parts expected)

let private plays: Decoder<int> =
    Decode.int |> Decode.andThen (fun n -> if n > 0 then Decode.succeed n else Decode.fail "Expecting a team with plays")

let private team: Decoder<Team> =
    Decode.object (fun get ->
        { Name = get.Required.Field "name" Decode.string
          Home = get.Required.Field "home" Decode.bool
          PassPlays = get.Required.At [ "pass"; "plays" ] plays
          Pass = get.Required.At [ "pass"; "share" ] (shares 6)
          RunPlays = get.Required.At [ "run"; "plays" ] plays
          Run = get.Required.At [ "run"; "share" ] (shares 3) })

let private sides: Decoder<Team list> =
    Decode.list team
    |> Decode.andThen (fun teams ->
        match teams |> List.partition (fun t -> t.Home) with
        | [ home ], [ visitor ] -> Decode.succeed [ visitor; home ]
        | _ -> Decode.fail "Expecting one home team and one visitor")

let private stated (path: string list) (expected: string list) : Decoder<unit> =
    Decode.at path (Decode.list Decode.string)
    |> Decode.andThen (fun names -> if names = expected then Decode.succeed () else Decode.fail "Expecting the zones in the order this page draws them")

/// A run over synthetic plays (the laboratory's self-test) is never shown.
let private real: Decoder<unit> =
    Decode.at [ "meta"; "synthetic" ] Decode.bool
    |> Decode.andThen (fun synthetic -> if synthetic then Decode.fail "Expecting real plays but this map is synthetic" else Decode.succeed ())

let private got: Decoder<string * Got> =
    Decode.object (fun get ->
        get.Required.Field "name" Decode.string,
        { PassPlays = get.Required.At [ "pass"; "n" ] plays
          Pass = get.Required.At [ "pass"; "share" ] (shares 6)
          RunPlays = get.Required.At [ "run"; "n" ] plays
          Run = get.Required.At [ "run"; "share" ] (shares 3) })

let private stadium: Decoder<float list> =
    Decode.list Decode.float
    |> Decode.andThen (fun xs -> if List.length xs = 3 then Decode.succeed xs else Decode.fail "Expecting a stadium figure for each of the three run directions")

let private completed: Decoder<unit> =
    Decode.field "status" Decode.string
    |> Decode.andThen (fun status -> if status = "COMPARED" then Decode.succeed () else Decode.fail "Expecting a comparison of a completed game")

let private comparison: Decoder<Actual> =
    completed
    |> Decode.andThen (fun () ->
        // Nothing is computed inside the object builder: a field that fails to decode is null there, and working on it throws instead of refusing.
        Decode.object (fun get ->
            get.Required.At [ "game"; "id" ] Decode.int,
            get.Required.Field "teams" (Decode.list got),
            get.Required.Field "teams" (Decode.list (Decode.object (fun t -> t.Optional.At [ "run"; "venue"; "effect" ] stadium)))))
    |> Decode.map (fun (gameId, teams, venues) ->
        { GameId = string gameId
          Teams = Map.ofList teams
          StadiumRun = venues |> List.tryPick id })

let private body: Decoder<GameMap> =
    Decode.object (fun get ->
        let deep =
            get.Optional.Field
                "depth"
                (Decode.object (fun d -> d.Required.Field "yards" Decode.int, d.Required.Field "holds" Decode.float))
        { GameId = string (get.Required.At [ "game"; "id" ] Decode.int)
          LeaguePass = get.Required.At [ "league"; "pass" ] (shares 6)
          LeagueRun = get.Required.At [ "league"; "run" ] (shares 3)
          DeepFrom = deep |> Option.bind (fun (yards, holds) -> if holds >= 0.99 then Some yards else None)
          Teams = get.Required.Field "teams" sides
          Actual = get.Optional.Field "actual" comparison })

/// A comparison of another game, or of other teams, is refused: its numbers would sit beside the wrong map.
let private matched (m: GameMap) : Decoder<GameMap> =
    match m.Actual with
    | Some a when a.GameId <> m.GameId -> Decode.fail "Expecting the comparison of this game"
    | Some a when (a.Teams |> Map.toList |> List.map fst) <> (m.Teams |> List.map (fun t -> t.Name) |> List.sort) -> Decode.fail "Expecting the comparison of this map's two teams"
    | _ -> Decode.succeed m

let private gameMap: Decoder<GameMap> =
    real
    |> Decode.andThen (fun () -> stated [ "zones"; "pass" ] passZones)
    |> Decode.andThen (fun () -> stated [ "zones"; "run" ] runZones)
    |> Decode.andThen (fun () -> body)
    |> Decode.andThen matched

/// One file as the run printed it.
let decodeGame (text: string) : Result<GameMap, string> = Decode.fromString gameMap text

/// The shipped file: `{ "games": { "<ESPN event id>": <map> } }`. A map filed under another game's id is refused.
let decodeAll (text: string) : Result<Maps, string> =
    match Decode.fromString (Decode.field "games" (Decode.keyValuePairs gameMap)) text with
    | Error why -> Error why
    | Ok pairs ->
        match pairs |> List.tryFind (fun (id, m) -> id <> m.GameId) with
        | Some(id, m) -> Error(sprintf "the map under %s is for game %s" id m.GameId)
        | None -> Ok(Map.ofList pairs)

/// The map of one card's game, or `None`: not a college football game, no ESPN event id, or no map was made for it.
let mapFor (maps: Maps) (game: Game) : GameMap option =
    if game.Sport <> Sport.CFB then None
    else game.EspnEventId |> Option.bind (fun id -> Map.tryFind id maps)

let private cells (zones: string list) (shares: float list) (league: float list) : Cell list =
    List.map3 (fun zone share average -> { Zone = zone; Share = share; League = average; Points = 100.0 * (share - average) }) zones shares league

let passCells (m: GameMap) (t: Team) : Cell list = cells passZones t.Pass m.LeaguePass
let runCells (m: GameMap) (t: Team) : Cell list = cells runZones t.Run m.LeagueRun

let percent (share: float) : string = sprintf "%.0f%%" (100.0 * share)

let signed (points: float) : string =
    if points > 0.05 then sprintf "+%.1f" points
    elif points < -0.05 then sprintf "-%.1f" (abs points)
    else "0.0"

/// How strong a cell's tint is, 0 to 4: nothing within a point of the average, full from seven points, the same scale in every game.
let level (points: float) : int =
    if abs points < 1.0 then 0 else min 4 (int ((abs points + 1.0) / 2.0))

let tint (points: float) : string =
    match level points with
    | 0 -> ""
    | n -> sprintf "zm-%s%d" (if points > 0.0 then "more" else "less") n

/// The two biggest differences of at least a point, in one sentence.
let headline (m: GameMap) (t: Team) : string =
    let passes = passCells m t |> List.map (fun c -> c.Zone + " passes", c.Points)
    let runs = runCells m t |> List.map (fun c -> "runs " + c.Zone.Replace("run ", ""), c.Points)
    let top =
        passes @ runs
        |> List.filter (fun (_, points) -> abs points >= 1.0)
        |> List.sortByDescending (fun (_, points) -> abs points)
        |> List.truncate 2
    match top with
    | [] -> "Within a point of the college average everywhere."
    | _ ->
        let said =
            top
            |> List.map (fun (words, points) -> sprintf "%s %.1f points %s often" words (abs points) (if points > 0.0 then "more" else "less"))
            |> String.concat "; "
        said.Substring(0, 1).ToUpper() + said.Substring 1 + " than average."

let playsLine (t: Team) : string = sprintf "%d passes and %d runs with a recorded zone." t.PassPlays t.RunPlays

let gotLine (g: Got) : string = sprintf "In this game: %d passes and %d runs with a recorded zone." g.PassPlays g.RunPlays

/// The line of a cell that says what the offense did in the game.
let gotCell (share: float) : string = "game " + percent share

let key (m: GameMap) : string =
    let season =
        "Each big number is the share of that offense's passes, or of its runs. The small number is points above or below the college average: teal more often, amber less often."
    match m.Actual with
    | None -> season
    | Some _ -> season + " The line marked game is what the offense then did in this game."

/// What this stadium's records do to run direction, in one sentence, when it is five points or more; otherwise nothing.
let stadiumLine (run: float list) : string option =
    let side, effect = List.zip [ "to the left"; "in the middle"; "to the right" ] run |> List.maxBy (fun (_, x) -> abs x)
    if abs effect < 0.05 then None
    else
        Some(
            sprintf "This stadium's records put about %.0f points %s of the runs %s than usual: the map takes that out, the game numbers do not."
                (100.0 * abs effect)
                (if effect > 0.0 then "more" else "fewer")
                side
        )

let note (m: GameMap) : string =
    let depth =
        match m.DeepFrom with
        | Some yards -> sprintf "A deep pass is %d or more yards in the air." yards
        | None -> "The feed marks each pass short or deep; where it draws the line is not stated."
    let played =
        match m.Actual with
        | None -> ""
        | Some a ->
            " One game is too few plays to judge the map."
            + (a.StadiumRun |> Option.bind stadiumLine |> Option.map (fun said -> " " + said) |> Option.defaultValue "")
    depth
    + " Shares are pulled toward the college average, because part of a season is a noisy sample, and run direction has the stadium's effect taken out. Left and right are from the offense's side (the usual convention, not confirmed for this feed). These are season tendencies before this game: opt-outs and new play callers are not reflected."
    + played
    + " Data provided by CollegeFootballData.com."
