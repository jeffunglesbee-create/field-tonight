module SoccerIntel

open System
open Thoth.Json
open Desk
open Splits

// LEAGUE & SQUAD SOCCER INTELLIGENCE (100% ESPN-free, pull-only, zero chrome, zero diagnostics).
//
// 1. `/mls/stats/team-metrics` — MLS season attack profile (inside-box shot %, counters/g, 2nd-assist %, shot split).
// 2. `/fpl/set-piece-notes`    — EPL penalty, corner, and direct free-kick taker notes per club.
// 3. `eplUnitCreationFor`      — EPL season `xA` creation breakdown by position unit (`MID / DEF / FWD`) from `Fpl.Bootstrap`.
// 4. `/bundesliga-bapi/*`      — official Bundesliga matchday broadcast decoders.
// 5. `/wc/standings` & `/fifa-rankings/{team}` — reusable international tournament group & FIFA ranking context.

// ── 1. MLS Team Metrics ────────────────────────────────────────────────────

type ShotSplit =
    { RightLeg: float
      LeftLeg: float
      Head: float
      Other: float }

type MlsTeamMetric =
    { TeamId: string
      TeamName: string
      MatchesPlayed: int
      SecondAssistShare: float option
      InsideBoxShotShare: float option
      CounterAttacksPerGame: float option
      ShotBodyPartSplit: ShotSplit option }

type MlsFeed =
    | MlsNotRead
    | MlsAnswered of Result<MlsTeamMetric list, string>

let mlsPinned : MlsFeed = MlsAnswered(Error "not fetched on a pinned capture")

let private optFloat (name: string) : Decoder<float option> =
    Decode.oneOf
        [ Decode.field name (Decode.oneOf [ Decode.float |> Decode.map Some; Decode.nil None ])
          Decode.succeed None ]

let private shotSplitDecoder : Decoder<ShotSplit> =
    Decode.object (fun get ->
        { RightLeg = get.Required.Field "rightLeg" Decode.float
          LeftLeg = get.Required.Field "leftLeg" Decode.float
          Head = get.Required.Field "head" Decode.float
          Other = get.Required.Field "other" Decode.float })

let private optShotSplit : Decoder<ShotSplit option> =
    Decode.oneOf
        [ Decode.field "shotBodyPartSplit" (Decode.oneOf [ shotSplitDecoder |> Decode.map Some; Decode.nil None ])
          Decode.succeed None ]

let private mlsTeamDecoder : Decoder<MlsTeamMetric> =
    Decode.object (fun get ->
        { TeamId = get.Optional.Field "team_id" Decode.string |> Option.defaultValue ""
          TeamName = get.Required.Field "team_name" Decode.string
          MatchesPlayed = get.Optional.Field "matches_played" Decode.int |> Option.defaultValue 0
          SecondAssistShare = get.Required.Raw(optFloat "secondAssistShare")
          InsideBoxShotShare = get.Required.Raw(optFloat "insideBoxShotShare")
          CounterAttacksPerGame = get.Required.Raw(optFloat "counterAttacksPerGame")
          ShotBodyPartSplit = get.Required.Raw optShotSplit })

/// Decode `/mls/stats/team-metrics`.
let decodeMlsMetrics (json: string) : Result<MlsTeamMetric list, string> =
    Decode.fromString (Decode.field "teams" (Decode.list mlsTeamDecoder)) json
    |> Result.bind (fun xs ->
        if List.isEmpty xs then Error "MLS team-metrics returned no clubs"
        else Ok xs)

let private mlsAliases : Map<string, string> =
    Map.ofList
        [ "atlanta united", "atlanta united fc"
          "atlanta", "atlanta united fc"
          "austin", "austin fc"
          "charlotte", "charlotte fc"
          "chicago fire", "chicago fire fc"
          "colorado", "colorado rapids"
          "columbus", "columbus crew"
          "d.c. united", "d.c. united"
          "dc united", "d.c. united"
          "fc cincinnati", "fc cincinnati"
          "cincinnati", "fc cincinnati"
          "fc dallas", "fc dallas"
          "dallas", "fc dallas"
          "houston dynamo", "houston dynamo fc"
          "houston", "houston dynamo fc"
          "inter miami", "inter miami cf"
          "la galaxy", "la galaxy"
          "lafc", "los angeles football club"
          "los angeles fc", "los angeles football club"
          "minnesota united", "minnesota united fc"
          "minnesota", "minnesota united fc"
          "cf montreal", "cf montreal"
          "montreal", "cf montreal"
          "nashville", "nashville sc"
          "new england", "new england revolution"
          "nycfc", "new york city fc"
          "new york city", "new york city fc"
          "ny red bulls", "new york red bulls"
          "red bulls", "new york red bulls"
          "orlando city", "orlando city sc"
          "orlando", "orlando city sc"
          "philadelphia", "philadelphia union"
          "portland", "portland timbers"
          "real salt lake", "real salt lake"
          "san diego", "san diego fc"
          "san jose", "san jose earthquakes"
          "seattle", "seattle sounders fc"
          "sporting kc", "sporting kansas city"
          "st. louis city", "st. louis city sc"
          "st louis city", "st. louis city sc"
          "toronto", "toronto fc"
          "vancouver", "vancouver whitecaps fc" ]

let private normMls (name: string) : string =
    let t = name.Trim().ToLowerInvariant().Replace("é", "e")
    Map.tryFind t mlsAliases |> Option.defaultValue t

let private findMlsClub (teams: MlsTeamMetric list) (name: string) : Result<MlsTeamMetric, string> =
    let key = normMls name
    match teams |> List.tryFind (fun t -> normMls t.TeamName = key) with
    | Some m -> Ok m
    | None -> Error(sprintf "%s not found in MLS team metrics" name)

/// MLS Attack Profile `Splits.Outcome` for Dossier & StatsView.
let mlsProfileFor (feed: MlsFeed) (g: Game) : Outcome =
    match g.Sport with
    | Sport.MLS ->
        match feed with
        | MlsNotRead -> Cannot "MLS attack profile (not read yet)"
        | MlsAnswered(Error why) -> Cannot(sprintf "MLS attack profile (%s)" why)
        | MlsAnswered(Ok teams) ->
            match findMlsClub teams g.Home, findMlsClub teams g.Away with
            | Error why, _ | _, Error why -> Cannot(sprintf "MLS attack profile (%s)" why)
            | Ok h, Ok a ->
                let pct (v: float option) =
                    match v with
                    | Some x -> sprintf "%.1f%%" (x * 100.0)
                    | None -> "—"
                let rate (v: float option) =
                    match v with
                    | Some x -> sprintf "%.2f" x
                    | None -> "—"
                let splitText (s: ShotSplit option) =
                    match s with
                    | Some sp -> sprintf "%.0f%% R · %.0f%% L · %.0f%% Hd" sp.RightLeg sp.LeftLeg sp.Head
                    | None -> "—"
                let row label f = { Label = label; Home = f h; Away = f a }
                Splits(
                    "MLS Stats",
                    [ row "Inside-box shots" (fun t -> pct t.InsideBoxShotShare)
                      row "Counters / game" (fun t -> rate t.CounterAttacksPerGame)
                      row "2nd-assist share" (fun t -> pct t.SecondAssistShare)
                      row "Shot split" (fun t -> splitText t.ShotBodyPartSplit) ]
                )
    | _ -> NotApplicable

// ── 2. FPL Set-Piece Notes & Unit Creation ─────────────────────────────────

type SetPieceTeam =
    { Id: int
      Notes: string list }

type SetPieceFeed =
    | SetPieceNotRead
    | SetPieceAnswered of Result<SetPieceTeam list, string>

let setPiecePinned : SetPieceFeed = SetPieceAnswered(Error "not fetched on a pinned capture")

let private setPieceNoteDecoder : Decoder<string option> =
    Decode.object (fun get -> get.Optional.Field "info_message" Decode.string)

let private setPieceTeamDecoder : Decoder<SetPieceTeam> =
    Decode.object (fun get ->
        let id = get.Required.Field "id" Decode.int
        let notes =
            get.Optional.Field "notes" (Decode.list setPieceNoteDecoder)
            |> Option.defaultValue []
            |> List.choose (fun x -> x)
            |> List.filter (fun s -> not (String.IsNullOrWhiteSpace s))
        { Id = id; Notes = notes })

/// Decode `/fpl/set-piece-notes`.
let decodeSetPieceNotes (json: string) : Result<SetPieceTeam list, string> =
    Decode.fromString (Decode.field "teams" (Decode.list setPieceTeamDecoder)) json

/// Set-Piece Takers `Splits.Outcome` for EPL Dossier.
let setPiecesFor (spFeed: SetPieceFeed) (fplFeed: Fpl.Feed) (soccerFeed: Soccer.Feed) (g: Game) : Outcome =
    match g.Sport with
    | Sport.EPL ->
        match spFeed, fplFeed with
        | SetPieceNotRead, _ | _, Fpl.NotRead -> NotApplicable
        | SetPieceAnswered(Error _), _ | _, Fpl.Answered(Error _) -> NotApplicable
        | SetPieceAnswered(Ok spTeams), Fpl.Answered(Ok boot) ->
            match Soccer.rowsFor soccerFeed g.Sport |> Result.bind (fun rows -> Soccer.clubsOf rows g) with
            | Error _ -> NotApplicable
            | Ok(hRow, aRow) ->
                match Fpl.clubOfAbbrev boot hRow.Abbrev, Fpl.clubOfAbbrev boot aRow.Abbrev with
                | Ok hc, Ok ac ->
                    let notesFor (clubId: int) =
                        spTeams
                        |> List.tryFind (fun t -> t.Id = clubId)
                        |> Option.map (fun t -> t.Notes)
                        |> Option.defaultValue []
                    let hn = notesFor hc.Id
                    let an = notesFor ac.Id
                    if List.isEmpty hn && List.isEmpty an then NotApplicable
                    else
                        let fmt notes = if List.isEmpty notes then "No notes published" else String.concat " · " notes
                        Splits("FPL", [ { Label = "Set-piece notes"; Home = fmt hn; Away = fmt an } ])
                | _ -> NotApplicable
    | _ -> NotApplicable

/// Season `xA` creation breakdown by position unit (`MID / DEF / FWD`) for EPL Dossier & StatsView.
let eplUnitCreationFor (fplFeed: Fpl.Feed) (soccerFeed: Soccer.Feed) (g: Game) : Outcome =
    match g.Sport with
    | Sport.EPL ->
        match fplFeed with
        | Fpl.NotRead
        | Fpl.Answered(Error _) -> NotApplicable
        | Fpl.Answered(Ok boot) ->
            match Soccer.rowsFor soccerFeed g.Sport |> Result.bind (fun rows -> Soccer.clubsOf rows g) with
            | Error _ -> NotApplicable
            | Ok(hRow, aRow) ->
                match Fpl.clubOfAbbrev boot hRow.Abbrev, Fpl.clubOfAbbrev boot aRow.Abbrev with
                | Ok hc, Ok ac ->
                    let unitText (club: Fpl.Club) =
                        let mine = boot.Players |> List.filter (fun p -> p.Club = club.Id && p.Minutes > 0)
                        let totXa = mine |> List.sumBy (fun p -> p.Xa)
                        if totXa <= 0.0 then "0.00 xA"
                        else
                            [ Fpl.Midfielder, "MID"
                              Fpl.Defender, "DEF"
                              Fpl.Forward, "FWD" ]
                            |> List.map (fun (pos, lbl) ->
                                let v = mine |> List.filter (fun p -> p.Position = pos) |> List.sumBy (fun p -> p.Xa)
                                let pct = int (Math.Round(v / totXa * 100.0))
                                sprintf "%s %d%% (%.2f)" lbl pct v)
                            |> String.concat " · "
                    Splits("FPL", [ { Label = "Creation by unit (xA)"; Home = unitText hc; Away = unitText ac } ])
                | _ -> NotApplicable
    | _ -> NotApplicable

// ── 3. Bundesliga BAPI Broadcasts ──────────────────────────────────────────

type BundesligaDayId =
    { ComId: string
      DayId: string }

let decodeBundesligaDayId (json: string) : Result<BundesligaDayId, string> =
    Decode.fromString
        (Decode.field "ok" Decode.bool
         |> Decode.andThen (fun ok ->
             if not ok then Decode.fail "no Bundesliga matchday covers this date"
             else
                 Decode.object (fun get ->
                     { ComId = get.Required.Field "comId" Decode.string
                       DayId = get.Required.Field "dayId" Decode.string })))
        json

type BundesligaBroadcast =
    { Name: string
      Country: string option }

let private bundesligaBroadcastItemDecoder : Decoder<BundesligaBroadcast option> =
    Decode.object (fun get ->
        let name =
            [ get.Optional.Field "name" Decode.string
              get.Optional.Field "broadcasterName" Decode.string
              get.Optional.Field "channel" Decode.string ]
            |> List.choose id
            |> List.tryFind (fun s -> not (String.IsNullOrWhiteSpace s))
        let country = get.Optional.Field "country" Decode.string
        name |> Option.map (fun n -> { Name = n; Country = country }))

let decodeBundesligaBroadcasts (json: string) : Result<BundesligaBroadcast list, string> =
    Decode.fromString
        (Decode.field "available" Decode.bool
         |> Decode.andThen (fun avail ->
             if not avail then Decode.succeed []
             else
                 Decode.optionalAt [ "data"; "broadcasts" ] (Decode.list bundesligaBroadcastItemDecoder)
                 |> Decode.map (Option.defaultValue [] >> List.choose id)))
        json

let bundesligaSeasonFor (isoDate: string) : string option =
    if isoDate.Length >= 7 then
        match Int32.TryParse(isoDate.Substring(0, 4)), Int32.TryParse(isoDate.Substring(5, 2)) with
        | (true, y), (true, m) -> Some(if m >= 7 then sprintf "%d-%d" y (y + 1) else sprintf "%d-%d" (y - 1) y)
        | _ -> None
    else None

// ── 4. Reusable Tournament Group & FIFA Ranking Infrastructure ─────────────

type GroupRow =
    { Group: string
      Team: string
      Played: int
      Won: int
      Drawn: int
      Lost: int
      GoalDiff: int
      Points: int }

type TournamentFeed =
    | TournamentNotRead
    | TournamentAnswered of Result<GroupRow list, string>

let tournamentPinned : TournamentFeed = TournamentAnswered(Error "not fetched on a pinned capture")

type FifaRanking =
    { Team: string
      Rank: int
      Points: float option }

type FifaFeed =
    | FifaNotRead
    | FifaAnswered of Result<FifaRanking, string>

let fifaPinned : FifaFeed = FifaAnswered(Error "not fetched on a pinned capture")

let private groupRowDecoder (group: string) : Decoder<GroupRow> =
    Decode.object (fun get ->
        { Group = group
          Team = get.Required.Field "team" Decode.string
          Played = get.Optional.Field "played" Decode.int |> Option.defaultValue 0
          Won = get.Optional.Field "won" Decode.int |> Option.defaultValue 0
          Drawn = get.Optional.Field "drawn" Decode.int |> Option.defaultValue 0
          Lost = get.Optional.Field "lost" Decode.int |> Option.defaultValue 0
          GoalDiff = get.Optional.Field "gd" Decode.int |> Option.defaultValue 0
          Points = get.Optional.Field "points" Decode.int |> Option.defaultValue 0 })

/// Decode `/wc/standings` (reusable group-stage schema).
let decodeGroupStandings (json: string) : Result<GroupRow list, string> =
    Decode.fromString
        (Decode.field "groups" (Decode.keyValuePairs Decode.value)
         |> Decode.andThen (fun pairs ->
             let mutable rows = []
             let mutable err : string option = None
             for (grp, v) in pairs do
                 if err.IsNone then
                     match Decode.fromValue "$" (Decode.list (groupRowDecoder grp)) v with
                     | Ok xs -> rows <- rows @ xs
                     | Error e -> err <- Some e
             match err with
             | Some e -> Decode.fail e
             | None -> Decode.succeed rows))
        json

/// Decode `/fifa-rankings/{team}`.
let decodeFifaRanking (json: string) : Result<FifaRanking, string> =
    Decode.fromString
        (Decode.field "ok" Decode.bool
         |> Decode.andThen (fun ok ->
             if not ok then Decode.fail "FIFA ranking unavailable"
             else
                 Decode.object (fun get ->
                     { Team = get.Optional.Field "team" Decode.string |> Option.defaultValue ""
                       Rank = get.Required.Field "rank" Decode.int
                       Points = get.Required.Raw(optFloat "points") })))
        json

/// International tournament group standing & FIFA ranking `Splits.Outcome` for Dossier.
let tournamentContextFor (tFeed: TournamentFeed) (fifaByTeam: string -> FifaFeed) (g: Game) : Outcome =
    match g.Sport with
    | Sport.FIFAWorldCup ->
        let rows = ResizeArray<Row>()
        let norm (s: string) = s.Trim().ToLowerInvariant()
        match tFeed with
        | TournamentAnswered(Ok groupRows) ->
            let findTeam name = groupRows |> List.tryFind (fun r -> norm r.Team = norm name)
            match findTeam g.Home, findTeam g.Away with
            | Some h, Some a ->
                let fmt (r: GroupRow) = sprintf "Grp %s · %d pts (%d-%d-%d, GD %+d)" r.Group r.Points r.Won r.Drawn r.Lost r.GoalDiff
                rows.Add { Label = "Group standing"; Home = fmt h; Away = fmt a }
            | _ -> ()
        | _ -> ()
        match fifaByTeam g.Home, fifaByTeam g.Away with
        | FifaAnswered(Ok hr), FifaAnswered(Ok ar) ->
            let fmt (r: FifaRanking) =
                match r.Points with
                | Some pts -> sprintf "#%d (%.0f pts)" r.Rank pts
                | None -> sprintf "#%d" r.Rank
            rows.Add { Label = "FIFA Ranking"; Home = fmt hr; Away = fmt ar }
        | _ -> ()
        if rows.Count = 0 then NotApplicable
        else Splits("Tournament / FIFA", Seq.toList rows)
    | _ -> NotApplicable
