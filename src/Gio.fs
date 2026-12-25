module Gio

open Thoth.Json

// Pull-only Game Intelligence Object (`field.gio.v1`) decoder for `GET /v2/gio`.
// Contract: field-relay-nba `CONTRACTS.md` ("Game Intelligence Object (GIO v1)").
// ADR-002 / Rule F compliant: factual & statistical intelligence only.

type SourceState =
    | SourceOk
    | NotArchived
    | SourceUnavailable

type Venue =
    { Name: string option
      City: string option
      State: string option
      Indoor: bool option }

/// One figure of a side's box score, as ESPN words it: the value is text and stays text.
type TeamFigure =
    { Name: string
      Label: string option
      Value: string
      /// Baseball only: `batting`, `pitching` or `fielding`. A name repeats across them.
      Group: string option
      /// Baseball only: served after the basic figures, and hidden on the page until asked for.
      Advanced: bool }

type Side =
    { Name: string option
      Abbr: string option
      Score: int option
      /// null before the start.
      Statistics: TeamFigure list option }

type Status =
    { Detail: string option
      Clock: string option
      Period: int option }

/// Served only while a game is in play, and only the keys of its sport.
type Situation =
    { DownDistanceText: string option
      Outs: int option
      Balls: int option
      Strikes: int option
      OnFirst: bool option
      OnSecond: bool option
      OnThird: bool option
      LastPlay: string option }

type PerSide =
    { Away: int
      Home: int }

type ImpliedWinProb =
    { Away: float
      Home: float
      Draw: float option }

type Market =
    { Provider: string option
      Details: string option
      OverUnder: float option
      ImpliedWinProb: ImpliedWinProb option }

type Provenance =
    { AssembledAt: string
      Slate: SourceState
      Context: SourceState
      Summary: SourceState }

type GioV1 =
    { Schema: string
      /// The relay sends null for any of these four the slate lacks (`src/gio-v1.js`: `g.sport || null`), so none is required.
      Id: string option
      ArchiveId: string option
      EspnEventId: string option
      Sport: string option
      League: string option
      State: string option
      Venue: Venue
      HasOta: bool
      Away: Side
      Home: Side
      Market: Market option
      Brief: string option
      SeasonSeriesSummary: string option
      Status: Status option
      Situation: Situation option
      /// Injured players per side, as ESPN's summary lists them (BSD's for soccer).
      InjuriesCount: PerSide option
      Provenance: Provenance }

let gioRoute (sport: string) (date: FieldDay.FieldDay) (eventId: string) : string =
    sprintf "/v2/gio?sport=%s&date=%s&event=%s"
        (Fable.Core.JS.encodeURIComponent sport)
        (FieldDay.iso date)
        (Fable.Core.JS.encodeURIComponent eventId)

let private sourceStateDecoder : Decoder<SourceState> =
    Decode.string
    |> Decode.andThen (function
        | "ok" -> Decode.succeed SourceOk
        | "not_archived" -> Decode.succeed NotArchived
        | "unavailable" -> Decode.succeed SourceUnavailable
        | other -> Decode.fail (sprintf "unknown GIO provenance source state: %s" other))

let private venueDecoder : Decoder<Venue> =
    Decode.object (fun get ->
        { Name = get.Optional.Field "name" Decode.string
          City = get.Optional.Field "city" Decode.string
          State = get.Optional.Field "state" Decode.string
          Indoor = get.Optional.Field "indoor" Decode.bool })

let private teamFigureDecoder : Decoder<TeamFigure> =
    Decode.object (fun get ->
        { Name = get.Required.Field "name" Decode.string
          Label = get.Optional.Field "label" Decode.string
          Value = get.Required.Field "value" Decode.string
          Group = get.Optional.Field "group" Decode.string
          Advanced = get.Optional.Field "advanced" Decode.bool |> Option.defaultValue false })

let private sideDecoder : Decoder<Side> =
    Decode.object (fun get ->
        { Name = get.Optional.Field "name" Decode.string
          Abbr = get.Optional.Field "abbr" Decode.string
          Score = get.Optional.Field "score" Decode.int
          Statistics = get.Optional.Field "statistics" (Decode.list teamFigureDecoder) })

let private statusDecoder : Decoder<Status> =
    Decode.object (fun get ->
        { Detail = get.Optional.Field "detail" Decode.string
          Clock = get.Optional.Field "clock" Decode.string
          Period = get.Optional.Field "period" Decode.int })

let private situationDecoder : Decoder<Situation> =
    Decode.object (fun get ->
        { DownDistanceText = get.Optional.Field "downDistanceText" Decode.string
          Outs = get.Optional.Field "outs" Decode.int
          Balls = get.Optional.Field "balls" Decode.int
          Strikes = get.Optional.Field "strikes" Decode.int
          OnFirst = get.Optional.Field "onFirst" Decode.bool
          OnSecond = get.Optional.Field "onSecond" Decode.bool
          OnThird = get.Optional.Field "onThird" Decode.bool
          LastPlay = get.Optional.Field "lastPlay" Decode.string })

let private perSideDecoder : Decoder<PerSide> =
    Decode.object (fun get ->
        { Away = get.Required.Field "away" Decode.int
          Home = get.Required.Field "home" Decode.int })

let private wpDecoder : Decoder<ImpliedWinProb> =
    Decode.object (fun get ->
        { Away = get.Required.Field "away" Decode.float
          Home = get.Required.Field "home" Decode.float
          Draw = get.Optional.Field "draw" Decode.float })

let private marketDecoder : Decoder<Market> =
    Decode.object (fun get ->
        { Provider = get.Optional.Field "provider" Decode.string
          Details = get.Optional.Field "details" Decode.string
          OverUnder = get.Optional.Field "overUnder" Decode.float
          ImpliedWinProb = get.Optional.Field "impliedWinProb" wpDecoder })

let private provenanceDecoder : Decoder<Provenance> =
    Decode.object (fun get ->
        { AssembledAt = get.Required.Field "assembledAt" Decode.string
          Slate = get.Required.At [ "sources"; "slate" ] sourceStateDecoder
          Context = get.Required.At [ "sources"; "context" ] sourceStateDecoder
          Summary = get.Required.At [ "sources"; "summary" ] sourceStateDecoder })

let decoder : Decoder<GioV1> =
    Decode.object (fun get ->
        let schema = get.Required.Field "schema" Decode.string
        if schema <> "field.gio.v1" then
            failwith (sprintf "unexpected GIO schema: %s" schema)
        { Schema = schema
          Id = get.Optional.Field "id" Decode.string
          ArchiveId = get.Optional.Field "archiveId" Decode.string
          EspnEventId = get.Optional.Field "espnEventId" Decode.string
          Sport = get.Optional.Field "sport" Decode.string
          League = get.Optional.Field "league" Decode.string
          State = get.Optional.Field "state" Decode.string
          Venue = get.Required.Field "venue" venueDecoder
          HasOta = get.Required.At [ "broadcast"; "hasOta" ] Decode.bool
          Away = get.Required.At [ "competitors"; "away" ] sideDecoder
          Home = get.Required.At [ "competitors"; "home" ] sideDecoder
          Market = get.Optional.Field "market" marketDecoder
          Brief = get.Optional.At [ "context"; "brief" ] Decode.string
          SeasonSeriesSummary = get.Optional.At [ "context"; "seasonSeriesSummary" ] Decode.string
          Status = get.Optional.Field "status" statusDecoder
          Situation = get.Optional.Field "situation" situationDecoder
          InjuriesCount = get.Optional.At [ "context"; "injuriesCount" ] perSideDecoder
          Provenance = get.Required.Field "provenance" provenanceDecoder })

let fromString (raw: string) : Result<GioV1, string> =
    try
        Decode.fromString decoder raw
    with ex ->
        Error ex.Message

let formatSummaryLine (g: GioV1) : string =
    let awayLabel = g.Away.Abbr |> Option.defaultValue (g.Away.Name |> Option.defaultValue "Away")
    let homeLabel = g.Home.Abbr |> Option.defaultValue (g.Home.Name |> Option.defaultValue "Home")
    let venuePart = g.Venue.Name |> Option.map (sprintf " · %s") |> Option.defaultValue ""
    let otaPart = if g.HasOta then " · OTA" else ""
    let leaguePart = g.League |> Option.map (sprintf " (%s)") |> Option.defaultValue ""
    sprintf "%s @ %s%s%s%s" awayLabel homeLabel leaguePart venuePart otaPart

// ── the Dossier's one block ────────────────────────────────────────────
// Owner, 2026-12-24 ("Option 1 please", step 5 of the GIO migration): one block in the Dossier with only what the page does not already show: the live
// down and distance or outs and the last play, the game's team box score, and ESPN's injury counts. Soccer is not asked (BSD already gives the page those).

/// The page's copy of one game's read.
type Feed =
    | NotRead
    | Pending
    | Read of GioV1
    | Failed of string

/// One row of the team box score.
type FigureRow =
    { Label: string
      Home: string
      Away: string
      /// Baseball only, so the page can head each group; `Hits` alone does not say whose.
      Group: string option }

/// What the block draws. `None` from `shown` means there is nothing to draw.
type Shown =
    { Lines: string list
      Figures: FigureRow list
      /// Baseball's advanced figures: drawn closed, under their own heading.
      Advanced: FigureRow list
      HomeName: string
      AwayName: string
      AsOf: string option }

/// The relay's sport key for a game this block asks about, or None.
let relayKey (sport: Desk.Sport) : string option =
    match sport with
    | Desk.Sport.NBA -> Some "nba"
    | Desk.Sport.WNBA -> Some "wnba"
    | Desk.Sport.NHL -> Some "nhl"
    | Desk.Sport.NFL -> Some "nfl"
    | Desk.Sport.CFB -> Some "cfb"
    | Desk.Sport.CBB -> Some "cbb"
    | Desk.Sport.MLB -> Some "mlb"
    | _ -> None

/// The NFL's injured players are already listed by the page (nflverse), so ESPN's count is not drawn for it.
let private countsInjuries (sport: Desk.Sport) : bool = sport <> Desk.Sport.NFL

/// Whether a read can show anything. Before the start only the injury count can be present.
let worthAsking (sport: Desk.Sport) (started: bool) : bool =
    (relayKey sport).IsSome && (started || countsInjuries sport)

/// A live game is read again once the relay's own live cache (30 seconds) has expired; anything else is read once per slate.
let shouldRead (live: bool) (askedAtMs: float option) (nowMs: float) : bool =
    match askedAtMs with
    | None -> true
    | Some asked -> live && nowMs - asked >= 30000.0

/// Down and distance (not at halftime, when ESPN still sends the last one), outs, count and runners, and the last play.
let private liveLines (g: GioV1) : string list =
    match g.Situation with
    | None -> []
    | Some s ->
        let halftime = (g.Status |> Option.bind (fun status -> status.Detail)) = Some "Halftime"
        let down = if halftime then None else s.DownDistanceText |> Option.map (sprintf "Down and distance: %s")
        let runners =
            match s.OnFirst, s.OnSecond, s.OnThird with
            | Some true, Some true, Some true -> Some "bases loaded"
            | Some first, Some second, Some third ->
                match [ if first then "1st"
                        if second then "2nd"
                        if third then "3rd" ] with
                | [] -> Some "bases empty"
                | [ one ] -> Some("runner on " + one)
                | many -> Some("runners on " + String.concat " and " many)
            | _ -> None
        let count =
            match s.Balls, s.Strikes with
            | Some balls, Some strikes -> Some(sprintf "count %d-%d" balls strikes)
            | _ -> None
        let atBat =
            match List.choose id [ s.Outs |> Option.map (sprintf "Outs: %d"); count; runners ] with
            | [] -> None
            | parts -> Some(String.concat " · " parts)
        List.choose id [ down; atBat; s.LastPlay |> Option.map (sprintf "Last play: %s") ]

/// Each figure keyed by its group, its name and how many times that pair came before it: the NFL lists `interceptions` twice, and baseball has `hits` under both batting and pitching.
let private keyed (figures: TeamFigure list) : ((string option * string * int) * TeamFigure) list =
    figures
    |> List.mapi (fun i f -> (f.Group, f.Name, figures |> List.take i |> List.filter (fun p -> p.Group = f.Group && p.Name = f.Name) |> List.length), f)

/// One row per figure, each side's value under that side. A figure one side lacks leaves that cell empty.
let private figureRows (advanced: bool) (g: GioV1) : FigureRow list =
    let tier (side: Side) = defaultArg side.Statistics [] |> List.filter (fun f -> f.Advanced = advanced) |> keyed
    let home = tier g.Home
    let away = tier g.Away
    let valueIn side key = side |> List.tryFind (fun (k, _) -> k = key) |> Option.map (fun (_, f: TeamFigure) -> f.Value) |> Option.defaultValue ""
    let onlyAway = away |> List.filter (fun (k, _) -> not (home |> List.exists (fun (h, _) -> h = k)))
    (home @ onlyAway)
    |> List.map (fun (key, f) ->
        { Label = defaultArg f.Label f.Name
          Home = valueIn home key
          Away = valueIn away key
          Group = f.Group })
    // a figure only the away side has (a ratio the other side had nothing to divide by) stays with its group
    |> List.groupBy (fun r -> r.Group)
    |> List.collect snd

let private nameOf (fallback: string) (side: Side) : string =
    side.Name |> Option.orElse side.Abbr |> Option.defaultValue fallback

/// `pageFinal`: the page already holds a final score, so nothing is drawn as live however old the read is.
let shown (sport: Desk.Sport) (pageFinal: bool) (g: GioV1) : Shown option =
    if (relayKey sport).IsNone then
        None
    else
        let live = if g.State = Some "live" && not pageFinal then liveLines g else []
        let injuries =
            match g.InjuriesCount with
            | Some n when countsInjuries sport ->
                [ sprintf "Players on ESPN's injury list: %s %d, %s %d" (nameOf "Away" g.Away) n.Away (nameOf "Home" g.Home) n.Home ]
            | _ -> []
        let lines = live @ injuries
        let figures = figureRows false g
        let advanced = figureRows true g
        if List.isEmpty lines && List.isEmpty figures && List.isEmpty advanced then
            None
        else
            Some
                { Lines = lines
                  Figures = figures
                  Advanced = advanced
                  HomeName = nameOf "Home" g.Home
                  AwayName = nameOf "Away" g.Away
                  AsOf =
                    match System.DateTimeOffset.TryParse g.Provenance.AssembledAt with
                    | true, at -> Some(BriefAge.etClock at)
                    | _ -> None }
