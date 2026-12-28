module SoccerMatch

open System
open Thoth.Json

// PER-MATCH SOCCER ANALYTICS (100% ESPN-free, pull-only, zero chrome, zero diagnostics).
//
// Reads BSD endpoints for any slate game carrying `BsdEventId`:
//   1. `/bsd/events/{bsdEventId}/shotmap`   — team stats (xG, xGOT, big chances, box touches,
//                                             defensive actions, goals prevented), per-shot
//                                             coordinates/xG/xGOT/situation/outcome/player_id,
//                                             and minute-by-minute momentum.
//   2. `/bsd/events/{bsdEventId}/incidents` — chronological goals (with assister), cards, and subs
//                                             (with player_in_id / player_out_id).
//
// Pure analytics functions derive per-team Shots vs SoT, Chance Quality, Starting XI vs Subs,
// Shooters by Position Unit, Outcome Conversion, Situation Breakdown, Flow Runs, and Sub Impact.

type ShotOutcome =
    | Goal
    | Saved
    | Missed
    | Blocked
    | ClearedOffLine
    | Post
    | Other of string

let shotOutcomeLabel (o: ShotOutcome) : string =
    match o with
    | Goal -> "Goal"
    | Saved -> "Saved"
    | Missed -> "Missed"
    | Blocked -> "Blocked"
    | ClearedOffLine -> "Cleared off line"
    | Post -> "Post"
    | Other w -> w

let isOnTarget (o: ShotOutcome) : bool =
    match o with
    // On target: a goal, a save, or a ball cleared off the line (the relay's shot definition, src/shot-figures.js).
    | Goal | Saved | ClearedOffLine -> true
    | Missed | Blocked | Post | Other _ -> false

type Shot =
    { Minute: int
      Added: int
      IsHome: bool
      Xg: float
      Xgot: float option
      Outcome: ShotOutcome
      X: float
      Y: float
      Body: string option
      Situation: string
      GoalType: string option
      PlayerId: int option }

let isOwnGoal (s: Shot) : bool = s.GoalType = Some "own"

type MomentumBin =
    { Minute: int
      Value: int }

type SideStats =
    { Xg: float option
      Xgot: float option
      Possession: int option
      TotalShots: int option
      ShotsOnTarget: int option
      BigChances: int option
      BigChancesScored: int option
      BigChancesMissed: int option
      Corners: int option
      Clearances: int option
      Interceptions: int option
      TacklesWon: int option
      Recoveries: int option
      ErrorsLeadToGoal: int option
      GoalsPrevented: float option
      TouchesInBox: int option
      FinalThirdEntries: int option }

type BsdShotmap =
    { EventId: int option
      Home: SideStats
      Away: SideStats
      Shots: Shot list
      Momentum: MomentumBin list
      Roster: Map<int, string * string option> }

type KitColors =
    { Base: string
      Sleeve: string option
      Number: string option
      KitType: string option
      Real: bool }

type MatchMetadata =
    { EventId: int option
      HomePlayer: KitColors option
      AwayPlayer: KitColors option
      HomeGk: KitColors option
      AwayGk: KitColors option
      FunFacts: string list }

type Incident =
    | GoalEvent of minute: int * added: int option * isHome: bool * player: string * playerId: int option * assist: string option * homeScore: int option * awayScore: int option
    | CardEvent of minute: int * added: int option * isHome: bool * player: string * playerId: int option * cardType: string * reason: string option
    | SubEvent of minute: int * added: int option * isHome: bool * playerIn: string * playerInId: int option * playerOut: string * playerOutId: int option
    /// A whistle: "HT", "FT", "ET", "PEN". `live` is BSD's mark for a period still being played.
    | PeriodEvent of minute: int * added: int option * text: string * live: bool

let incidentMinute (i: Incident) : int * int =
    match i with
    | GoalEvent(m, a, _, _, _, _, _, _) -> m, Option.defaultValue 0 a
    | CardEvent(m, a, _, _, _, _, _) -> m, Option.defaultValue 0 a
    | SubEvent(m, a, _, _, _, _, _) -> m, Option.defaultValue 0 a
    | PeriodEvent(m, a, _, _) -> m, Option.defaultValue 0 a

type FeedState<'a> =
    | NotRead
    | Pending
    | Failed of string
    | Read of 'a

let pinned<'a> : FeedState<'a> = Failed "not fetched on a pinned capture"

// ── Decoders ───────────────────────────────────────────────────────────────

let private optFloatField (name: string) : Decoder<float option> =
    Decode.oneOf
        [ Decode.field name (Decode.oneOf [ Decode.float |> Decode.map Some; Decode.nil None ])
          Decode.succeed None ]

let private optIntField (name: string) : Decoder<int option> =
    Decode.oneOf
        [ Decode.field name (Decode.oneOf [ Decode.int |> Decode.map Some; Decode.nil None ])
          Decode.succeed None ]

let private optStringField (name: string) : Decoder<string option> =
    Decode.oneOf
        [ Decode.field name (Decode.oneOf [ Decode.string |> Decode.map Some; Decode.nil None ])
          Decode.succeed None ]

let private sideStatsDecoder : Decoder<SideStats> =
    Decode.object (fun get ->
        { Xg = get.Required.Raw(optFloatField "expected_goals")
          Xgot = get.Required.Raw(optFloatField "expected_goals_on_target")
          Possession = get.Required.Raw(optIntField "ball_possession")
          TotalShots = get.Required.Raw(optIntField "total_shots")
          ShotsOnTarget = get.Required.Raw(optIntField "shots_on_target")
          BigChances = get.Required.Raw(optIntField "big_chances")
          BigChancesScored = get.Required.Raw(optIntField "big_chances_scored")
          BigChancesMissed = get.Required.Raw(optIntField "big_chances_missed")
          Corners = get.Required.Raw(optIntField "corner_kicks")
          Clearances = get.Required.Raw(optIntField "clearances")
          Interceptions = get.Required.Raw(optIntField "interceptions")
          TacklesWon = get.Required.Raw(optIntField "tackles_won")
          Recoveries = get.Required.Raw(optIntField "recoveries")
          ErrorsLeadToGoal = get.Required.Raw(optIntField "errors_lead_to_a_goal")
          GoalsPrevented = get.Required.Raw(optFloatField "goals_prevented")
          TouchesInBox = get.Required.Raw(optIntField "touches_in_penalty_area")
          FinalThirdEntries = get.Required.Raw(optIntField "final_third_entries") })

let private emptySideStats : SideStats =
    { Xg = None; Xgot = None; Possession = None; TotalShots = None; ShotsOnTarget = None
      BigChances = None; BigChancesScored = None; BigChancesMissed = None; Corners = None
      Clearances = None; Interceptions = None; TacklesWon = None; Recoveries = None
      ErrorsLeadToGoal = None; GoalsPrevented = None; TouchesInBox = None; FinalThirdEntries = None }

let private shotOutcomeOf (raw: string) : ShotOutcome =
    match raw.ToLowerInvariant() with
    | "goal" -> Goal
    | "save" | "saved" -> Saved
    | "miss" | "missed" -> Missed
    | "block" | "blocked" -> Blocked
    | "blocked-off-line" -> ClearedOffLine
    | "post" | "woodwork" -> Post
    | other -> Other other

let private shotDecoder : Decoder<Shot> =
    Decode.object (fun get ->
        let outcomeRaw = get.Optional.Field "type" Decode.string |> Option.defaultValue "other"
        let x = get.Optional.At [ "pos"; "x" ] Decode.float |> Option.defaultValue 0.0
        let y = get.Optional.At [ "pos"; "y" ] Decode.float |> Option.defaultValue 50.0
        { Minute = get.Required.Field "min" Decode.int
          Added = get.Required.Raw(optIntField "added") |> Option.defaultValue 0
          IsHome = get.Required.Field "home" Decode.bool
          Xg = get.Optional.Field "xg" Decode.float |> Option.defaultValue 0.0
          Xgot = get.Required.Raw(optFloatField "xgot")
          Outcome = shotOutcomeOf outcomeRaw
          X = x
          Y = y
          Body = get.Required.Raw(optStringField "body")
          Situation = get.Optional.Field "sit" Decode.string |> Option.defaultValue "regular"
          GoalType = get.Required.Raw(optStringField "gtype")
          PlayerId = get.Required.Raw(optIntField "player_id") })

let private momentumDecoder : Decoder<MomentumBin> =
    Decode.object (fun get ->
        { Minute = get.Required.Field "m" (Decode.float |> Decode.map int)
          Value = get.Required.Field "v" Decode.int })

let private avgPosEntryDecoder : Decoder<(int * (string * string option)) option> =
    Decode.object (fun get ->
        let pid = get.Required.Raw(optIntField "player_id")
        let name = get.Required.Raw(optStringField "name")
        let pos = get.Required.Raw(optStringField "pos")
        match pid, name with
        | Some id, Some nm when not (String.IsNullOrWhiteSpace nm) -> Some(id, (nm, pos))
        | _ -> None)

let private bsdShotmapDecoder : Decoder<BsdShotmap> =
    Decode.object (fun get ->
        let eid = get.Required.Raw(optIntField "event_id")
        let home =
            get.Optional.At [ "stats"; "home" ] sideStatsDecoder
            |> Option.defaultValue emptySideStats
        let away =
            get.Optional.At [ "stats"; "away" ] sideStatsDecoder
            |> Option.defaultValue emptySideStats
        let shots =
            get.Optional.Field "shotmap" (Decode.list shotDecoder)
            |> Option.defaultValue []
        let mom =
            get.Optional.Field "momentum" (Decode.list momentumDecoder)
            |> Option.defaultValue []
        let avgHome =
            get.Optional.At [ "average_positions"; "home" ] (Decode.list avgPosEntryDecoder)
            |> Option.defaultValue []
            |> List.choose id
        let avgAway =
            get.Optional.At [ "average_positions"; "away" ] (Decode.list avgPosEntryDecoder)
            |> Option.defaultValue []
            |> List.choose id
        let roster = (avgHome @ avgAway) |> Map.ofList
        { EventId = eid
          Home = home
          Away = away
          Shots = shots
          Momentum = mom |> List.sortBy (fun b -> b.Minute)
          Roster = roster })

/// Decode `/bsd/events/{id}/shotmap`.
let decodeBsdShotmap (json: string) : Result<BsdShotmap, string> =
    Decode.fromString bsdShotmapDecoder json

/// The body is this match's and its shot list is empty: an answer about the record, not a failed read. A body that
/// does not name the match also decodes with no shot in it, and says nothing about the record.
let answersWithNoShot (bsdEventId: string) (shotmap: BsdShotmap) : bool =
    List.isEmpty shotmap.Shots && shotmap.EventId |> Option.map string = Some bsdEventId

let private incidentDecoder : Decoder<Incident option> =
    Decode.field "type" Decode.string
    |> Decode.andThen (fun kind ->
        match kind with
        | "goal" ->
            Decode.object (fun get ->
                Some(
                    GoalEvent(
                        get.Required.Field "minute" Decode.int,
                        get.Required.Raw(optIntField "added_time"),
                        get.Optional.Field "is_home" Decode.bool |> Option.defaultValue true,
                        get.Optional.Field "player" Decode.string |> Option.defaultValue "Unknown",
                        get.Required.Raw(optIntField "player_id"),
                        get.Required.Raw(optStringField "assist"),
                        get.Required.Raw(optIntField "home_score"),
                        get.Required.Raw(optIntField "away_score")
                    )
                ))
        | "card" ->
            Decode.object (fun get ->
                Some(
                    CardEvent(
                        get.Required.Field "minute" Decode.int,
                        get.Required.Raw(optIntField "added_time"),
                        get.Optional.Field "is_home" Decode.bool |> Option.defaultValue true,
                        get.Optional.Field "player" Decode.string |> Option.defaultValue "Unknown",
                        get.Required.Raw(optIntField "player_id"),
                        get.Optional.Field "card_type" Decode.string |> Option.defaultValue "yellow",
                        get.Required.Raw(optStringField "reason")
                    )
                ))
        | "substitution" ->
            Decode.object (fun get ->
                Some(
                    SubEvent(
                        get.Required.Field "minute" Decode.int,
                        get.Required.Raw(optIntField "added_time"),
                        get.Optional.Field "is_home" Decode.bool |> Option.defaultValue true,
                        get.Optional.Field "player_in" Decode.string |> Option.defaultValue "Unknown",
                        get.Required.Raw(optIntField "player_in_id"),
                        get.Optional.Field "player_out" Decode.string |> Option.defaultValue "Unknown",
                        get.Required.Raw(optIntField "player_out_id")
                    )
                ))
        | "period" ->
            Decode.object (fun get ->
                Some(
                    PeriodEvent(
                        get.Optional.Field "minute" Decode.int |> Option.defaultValue 0,
                        get.Required.Raw(optIntField "added_time"),
                        get.Optional.Field "text" Decode.string |> Option.defaultValue "",
                        get.Optional.Field "is_live" Decode.bool |> Option.defaultValue false
                    )
                ))
        | _ -> Decode.succeed None)

/// Decode `/bsd/events/{id}/incidents` into chronological `Incident list`.
let decodeBsdIncidents (json: string) : Result<Incident list, string> =
    Decode.fromString (Decode.field "incidents" (Decode.list incidentDecoder)) json
    |> Result.map (fun items ->
        items
        |> List.choose id
        |> List.sortBy incidentMinute)

// ── Route & formatting helpers ─────────────────────────────────────────────

let bsdShotmapPath (bsdEventId: string) : string option =
    if bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/events/%s/shotmap" bsdEventId)
    else None

let bsdIncidentsPath (bsdEventId: string) : string option =
    if bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/events/%s/incidents" bsdEventId)
    else None

let bsdR2StatsPath (slug: string) (bsdEventId: string) : string option =
    if slug <> "" && bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/r2/read?key=bsd/%s/%s/stats.json" slug bsdEventId)
    else None

let bsdR2IncidentsPath (slug: string) (bsdEventId: string) : string option =
    if slug <> "" && bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/r2/read?key=bsd/%s/%s/incidents.json" slug bsdEventId)
    else None

let bsdLineupsPath (bsdEventId: string) : string option =
    if bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/events/%s/lineups" bsdEventId)
    else None

let private lineupPlayerDecoder : Decoder<(int * (string * string option)) option> =
    Decode.object (fun get ->
        let pid = get.Required.Raw(optIntField "id")
        let shortName = get.Required.Raw(optStringField "short_name")
        let fullName = get.Required.Raw(optStringField "name")
        let pos = get.Required.Raw(optStringField "position")
        let nm =
            match shortName with
            | Some s when not (String.IsNullOrWhiteSpace s) -> Some s
            | _ -> fullName |> Option.filter (fun s -> not (String.IsNullOrWhiteSpace s))
        match pid, nm with
        | Some id, Some n -> Some(id, (n, pos))
        | _ -> None)

let private lineupSideDecoder : Decoder<(int * (string * string option)) list> =
    Decode.object (fun get ->
        let starters =
            get.Optional.Field "players" (Decode.list lineupPlayerDecoder)
            |> Option.defaultValue []
            |> List.choose id
        let subs =
            get.Optional.Field "substitutes" (Decode.list lineupPlayerDecoder)
            |> Option.defaultValue []
            |> List.choose id
        starters @ subs)

/// Decode `/bsd/events/{id}/lineups` into `Map<playerId, (shortName, position)>` for live shooter/unit resolution.
let decodeBsdLineupRoster (json: string) : Result<Map<int, string * string option>, string> =
    let decoder =
        Decode.object (fun get ->
            let home = get.Optional.At [ "lineups"; "home" ] lineupSideDecoder |> Option.defaultValue []
            let away = get.Optional.At [ "lineups"; "away" ] lineupSideDecoder |> Option.defaultValue []
            (home @ away) |> Map.ofList)
    Decode.fromString decoder json

let bsdMetadataPath (bsdEventId: string) : string option =
    if bsdEventId <> "" && (bsdEventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then
        Some(sprintf "/bsd/events/%s/metadata" bsdEventId)
    else None

let private isHex6 (s: string) : bool =
    let t = s.Trim()
    t.Length = 6 && (t |> Seq.forall (fun c -> (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))

let hexKitColor (k: KitColors option) : string option =
    match k with
    | Some c when c.Real && isHex6 c.Base -> Some("#" + c.Base.Trim().ToLowerInvariant())
    | _ -> None

let private kitColorsDecoder : Decoder<KitColors option> =
    Decode.object (fun get ->
        let baseCol = get.Required.Raw(optStringField "base")
        match baseCol with
        | Some b when isHex6 b ->
            Some
                { Base = b.Trim().ToLowerInvariant()
                  Sleeve = get.Required.Raw(optStringField "sleeve")
                  Number = get.Required.Raw(optStringField "number")
                  KitType = get.Required.Raw(optStringField "type")
                  Real = get.Optional.Field "real" Decode.bool |> Option.defaultValue false }
        | _ -> None)

let private funFactDecoder : Decoder<string option> =
    Decode.oneOf
        [ Decode.string |> Decode.map Some
          Decode.object (fun get -> get.Required.Raw(optStringField "sentence"))
          Decode.succeed None ]

/// Decode `/bsd/events/{id}/metadata`.
let decodeBsdMetadata (json: string) : Result<MatchMetadata, string> =
    let decoder =
        Decode.object (fun get ->
            let eid = get.Required.Raw(optIntField "event_id")
            let kitAt path =
                get.Optional.At path (Decode.oneOf [ kitColorsDecoder; Decode.nil None ])
                |> Option.flatten
            let facts =
                get.Optional.Field "funfacts" (Decode.list funFactDecoder)
                |> Option.defaultValue []
                |> List.choose id
                |> List.filter (fun s -> not (String.IsNullOrWhiteSpace s))
            { EventId = eid
              HomePlayer = kitAt [ "jerseys"; "home"; "player" ]
              AwayPlayer = kitAt [ "jerseys"; "away"; "player" ]
              HomeGk = kitAt [ "jerseys"; "home"; "GK" ]
              AwayGk = kitAt [ "jerseys"; "away"; "GK" ]
              FunFacts = facts })
    Decode.fromString decoder json

let formatMinute (minute: int) (added: int option) : string =
    match added with
    | Some a when a > 0 -> sprintf "%d+%d'" minute a
    | _ -> sprintf "%d'" minute

let situationLabel (raw: string) : string =
    match raw.ToLowerInvariant() with
    | "assisted" -> "Open-play pass"
    | "regular" -> "Unassisted / rebound"
    | "corner" -> "Corner"
    | "fast-break" -> "Fast break"
    | "throw-in-set-piece" -> "Throw-in"
    | "free-kick" -> "Free kick"
    | "penalty" -> "Penalty"
    | other -> other

// ── Per-team analytics engine ──────────────────────────────────────────────

type GroupSplit =
    { Shots: int
      OnTarget: int
      Goals: int
      Xg: float
      ShareOfXgPct: int }

type UnitRow =
    { Unit: string
      Shots: int
      OnTarget: int
      Xg: float }

type ShooterRow =
    { Name: string
      Pos: string option
      IsSub: bool
      Shots: int
      OnTarget: int
      Xg: float }

type OutcomeRow =
    { Label: string
      Color: string
      Count: int
      Pct: float
      TotalXg: float
      AvgXg: float
      TotalXgot: float
      AvgDistYards: int }

type SituationRow =
    { Label: string
      Shots: int
      Xg: float
      ShareOfXgPct: int
      OnTarget: int
      Goals: int
      ConvPct: int }

type TeamAnalytics =
    { Stats: SideStats
      Shots: int
      OnTarget: int
      SotPct: int
      Goals: int
      TotalXg: float
      XgPerShot: float
      TotalXgot: float
      XgotPerSot: float
      Starters: GroupSplit
      Subs: GroupSplit
      SubNames: (string * int) list
      ByUnit: UnitRow list
      TopShooters: ShooterRow list
      Outcomes: OutcomeRow list
      Situations: SituationRow list }

let private summarizeGroup (totXg: float) (xs: Shot list) : GroupSplit =
    let n = List.length xs
    let sot = xs |> List.filter (fun s -> isOnTarget s.Outcome) |> List.length
    let g = xs |> List.filter (fun s -> s.Outcome = Goal) |> List.length
    let xg = xs |> List.sumBy (fun s -> s.Xg)
    { Shots = n
      OnTarget = sot
      Goals = g
      Xg = xg
      ShareOfXgPct = if totXg > 0.0 then int (Math.Round(xg / totXg * 100.0)) else 0 }

let computeTeamAnalytics
    (isHome: bool)
    (shotmap: BsdShotmap)
    (incidents: Incident list)
    (roster: Map<int, string * string option>)
    : TeamAnalytics =
    let st = if isHome then shotmap.Home else shotmap.Away
    let sh = shotmap.Shots |> List.filter (fun s -> s.IsHome = isHome)
    let sotShots = sh |> List.filter (fun s -> isOnTarget s.Outcome)
    let goals = sh |> List.filter (fun s -> s.Outcome = Goal) |> List.length
    let totXg = sh |> List.sumBy (fun s -> s.Xg)
    let totXgot = sotShots |> List.sumBy (fun s -> Option.defaultValue 0.0 s.Xgot)
    let n = List.length sh
    let nSot = List.length sotShots

    // Identify substitutes who entered in this match for this side
    let subsEntered =
        incidents
        |> List.choose (function
            | SubEvent(m, _, h, pIn, pInId, _, _) when h = isHome ->
                pInId |> Option.map (fun id -> id, (pIn, m))
            | _ -> None)
        |> Map.ofList

    let nameMap =
        let fromInc =
            incidents
            |> List.collect (function
                | GoalEvent(_, _, h, p, Some id, _, _, _) when h = isHome -> [ id, (p, None) ]
                | CardEvent(_, _, h, p, Some id, _, _) when h = isHome -> [ id, (p, None) ]
                | SubEvent(_, _, h, pIn, idIn, pOut, idOut) when h = isHome ->
                    [ match idIn with Some i -> yield (i, (pIn, None)) | None -> ()
                      match idOut with Some i -> yield (i, (pOut, None)) | None -> () ]
                | _ -> [])
            |> Map.ofList
        Map.fold (fun acc k v -> Map.add k v acc) fromInc roster

    let starterShots, subShots =
        sh |> List.partition (fun s ->
            match s.PlayerId with
            | Some pid -> not (Map.containsKey pid subsEntered)
            | None -> true)

    let subNames =
        subShots
        |> List.choose (fun s -> s.PlayerId |> Option.bind (fun pid -> Map.tryFind pid subsEntered))
        |> List.distinctBy fst

    let byUnit =
        sh
        |> List.filter (fun s -> not (isOwnGoal s))
        |> List.choose (fun s ->
            s.PlayerId
            |> Option.bind (fun pid -> Map.tryFind pid nameMap)
            |> Option.bind (fun (_, posOpt) -> posOpt |> Option.map (fun pos -> pos, s)))
        |> List.groupBy fst
        |> List.map (fun (pos, pairs) ->
            let xs = pairs |> List.map snd
            { Unit = pos
              Shots = List.length xs
              OnTarget = xs |> List.filter (fun s -> isOnTarget s.Outcome) |> List.length
              Xg = xs |> List.sumBy (fun s -> s.Xg) })
        |> List.sortBy (fun u ->
            match u.Unit with
            | "F" | "FWD" -> 0
            | "M" | "MID" -> 1
            | "D" | "DEF" -> 2
            | _ -> 3)

    let topShooters =
        sh
        |> List.filter (fun s -> not (isOwnGoal s))
        |> List.choose (fun s ->
            s.PlayerId |> Option.map (fun pid -> pid, s))
        |> List.groupBy fst
        |> List.map (fun (pid, pairs) ->
            let xs = pairs |> List.map snd
            let name, posOpt =
                match Map.tryFind pid nameMap with
                | Some(nm, p) -> nm, p
                | None -> sprintf "#%d" pid, None
            { Name = name
              Pos = posOpt
              IsSub = Map.containsKey pid subsEntered
              Shots = List.length xs
              OnTarget = xs |> List.filter (fun s -> isOnTarget s.Outcome) |> List.length
              Xg = xs |> List.sumBy (fun s -> s.Xg) })
        |> List.sortByDescending (fun r -> r.Xg)
        |> List.truncate 3

    let outcomeOrder =
        [ Goal, "#141413", "Goal"
          Saved, "#4a7c59", "Saved"
          ClearedOffLine, "#8aa891", "Cleared off line"
          Post, "#b85c38", "Post"
          Blocked, "#9a978e", "Blocked"
          Missed, "#d6d2c8", "Missed" ]

    let outcomes =
        outcomeOrder
        |> List.choose (fun (kind, col, lbl) ->
            let xs = sh |> List.filter (fun s -> s.Outcome = kind)
            if List.isEmpty xs then None
            else
                let cnt = List.length xs
                let sxg = xs |> List.sumBy (fun s -> s.Xg)
                let sxgot = xs |> List.sumBy (fun s -> Option.defaultValue 0.0 s.Xgot)
                let avgDist = int (Math.Round((xs |> List.sumBy (fun s -> s.X)) / float cnt))
                Some
                    { Label = lbl
                      Color = col
                      Count = cnt
                      Pct = if n > 0 then float cnt / float n * 100.0 else 0.0
                      TotalXg = sxg
                      AvgXg = sxg / float cnt
                      TotalXgot = sxgot
                      AvgDistYards = avgDist })

    let situations =
        sh
        |> List.groupBy (fun s -> situationLabel s.Situation)
        |> List.map (fun (lbl, xs) ->
            let cnt = List.length xs
            let sxg = xs |> List.sumBy (fun s -> s.Xg)
            let g = xs |> List.filter (fun s -> s.Outcome = Goal) |> List.length
            let sot = xs |> List.filter (fun s -> isOnTarget s.Outcome) |> List.length
            { Label = lbl
              Shots = cnt
              Xg = sxg
              ShareOfXgPct = if totXg > 0.0 then int (Math.Round(sxg / totXg * 100.0)) else 0
              OnTarget = sot
              Goals = g
              ConvPct = if cnt > 0 then int (Math.Round(float g / float cnt * 100.0)) else 0 })
        |> List.sortByDescending (fun r -> r.Xg)

    { Stats = st
      Shots = n
      OnTarget = nSot
      SotPct = if n > 0 then int (Math.Round(float nSot / float n * 100.0)) else 0
      Goals = goals
      TotalXg = totXg
      XgPerShot = if n > 0 then totXg / float n else 0.0
      TotalXgot = totXgot
      XgotPerSot = if nSot > 0 then totXgot / float nSot else 0.0
      Starters = summarizeGroup totXg starterShots
      Subs = summarizeGroup totXg subShots
      SubNames = subNames
      ByUnit = byUnit
      TopShooters = topShooters
      Outcomes = outcomes
      Situations = situations }

/// Period-bounded 3+ unopposed positive-xG shot runs (from Flow.fs rule).
let flowRunsSummary (homeName: string) (awayName: string) (shots: Shot list) : string list =
    let periodOf m = if m <= 45 then 1 elif m <= 90 then 2 else 3
    let byMin =
        shots
        |> List.filter (fun s -> s.Xg > 0.0)
        |> List.groupBy (fun s -> periodOf s.Minute, s.Minute, s.Added)
        |> List.sortBy fst
    let runs = ResizeArray<string>()
    let mutable curSide : bool option = None
    let mutable curPeriod = 0
    let mutable curShots : Shot list = []
    let flush () =
        if List.length curShots >= 3 then
            let first = List.head curShots
            let last = List.last curShots
            let sideName = match curSide with Some true -> homeName | _ -> awayName
            let totXg = curShots |> List.sumBy (fun s -> s.Xg)
            let fMin = formatMinute first.Minute (if first.Added > 0 then Some first.Added else None)
            let lMin = formatMinute last.Minute (if last.Added > 0 then Some last.Added else None)
            runs.Add(sprintf "%s %s–%s (%d shots, %.2f xG)" sideName fMin lMin (List.length curShots) totXg)
        curSide <- None
        curPeriod <- 0
        curShots <- []
    for (p, _, _), xs in byMin do
        let hasH = xs |> List.exists (fun s -> s.IsHome)
        let hasA = xs |> List.exists (fun s -> not s.IsHome)
        if hasH && hasA then flush ()
        else
            let side = hasH
            if curSide <> Some side || curPeriod <> p then flush ()
            curSide <- Some side
            curPeriod <- p
            curShots <- curShots @ xs
    flush ()
    Seq.toList runs

// ---------------------------------------------------------------------------
// Soccer scoring & xG intervals (15-min + first 5', last 5', stoppage time)
// ---------------------------------------------------------------------------

type IntervalRow =
    { Label: string
      HomeGoals: int
      AwayGoals: int
      HomeShots: int
      AwayShots: int
      HomeOnTarget: int
      AwayOnTarget: int
      HomeXg: float
      AwayXg: float }

type IntervalSummary =
    { FifteenMin: IntervalRow list
      Specialized: IntervalRow list }

let intervalBreakdown (shots: Shot list) (incidents: Incident list) : IntervalSummary =
    let goalEvents =
        let fromInc =
            incidents
            |> List.choose (function
                | GoalEvent(m, addOpt, isH, _, _, _, _, _) ->
                    Some(m, Option.defaultValue 0 addOpt, isH)
                | _ -> None)
        if not (List.isEmpty fromInc) then
            fromInc
        else
            shots
            |> List.choose (fun s ->
                if s.Outcome = Goal then Some(s.Minute, s.Added, s.IsHome) else None)

    let buildRow (label: string) (pred: int -> int -> bool) : IntervalRow =
        let sh = shots |> List.filter (fun s -> pred s.Minute s.Added)
        let gs = goalEvents |> List.filter (fun (m, add, _) -> pred m add)
        let hSh = sh |> List.filter (fun s -> s.IsHome)
        let aSh = sh |> List.filter (fun s -> not s.IsHome)
        let isSot s = s.Outcome = Goal || s.Outcome = Saved
        { Label = label
          HomeGoals = gs |> List.filter (fun (_, _, h) -> h) |> List.length
          AwayGoals = gs |> List.filter (fun (_, _, h) -> not h) |> List.length
          HomeShots = List.length hSh
          AwayShots = List.length aSh
          HomeOnTarget = hSh |> List.filter isSot |> List.length
          AwayOnTarget = aSh |> List.filter isSot |> List.length
          HomeXg = hSh |> List.sumBy (fun s -> s.Xg)
          AwayXg = aSh |> List.sumBy (fun s -> s.Xg) }

    let hasExtraTime =
        (shots |> List.exists (fun s -> s.Minute > 90))
        || (goalEvents |> List.exists (fun (m, _, _) -> m > 90))

    let fifteenMin =
        [ yield buildRow "1–15'" (fun m _ -> m >= 1 && m <= 15)
          yield buildRow "16–30'" (fun m _ -> m >= 16 && m <= 30)
          yield buildRow "31–45'" (fun m add -> m >= 31 && m <= 45 && add = 0)
          yield buildRow "45+'" (fun m add -> m = 45 && add > 0)
          yield buildRow "46–60'" (fun m _ -> m >= 46 && m <= 60)
          yield buildRow "61–75'" (fun m _ -> m >= 61 && m <= 75)
          yield buildRow "76–90'" (fun m add -> m >= 76 && m <= 90 && add = 0)
          yield buildRow "90+'" (fun m add -> m = 90 && add > 0)
          if hasExtraTime then
              yield buildRow "ET (91+')" (fun m _ -> m > 90) ]

    let specialized =
        [ buildRow "1H First 5' (1–5')" (fun m _ -> m >= 1 && m <= 5)
          buildRow "1H Last 5' (41–45')" (fun m add -> m >= 41 && m <= 45 && add = 0)
          buildRow "1H Stoppage (45+')" (fun m add -> m = 45 && add > 0)
          buildRow "2H First 5' (46–50')" (fun m _ -> m >= 46 && m <= 50)
          buildRow "2H Last 5' (86–90')" (fun m add -> m >= 86 && m <= 90 && add = 0)
          buildRow "2H Stoppage (90+')" (fun m add -> m = 90 && add > 0) ]

    { FifteenMin = fifteenMin
      Specialized = specialized }

