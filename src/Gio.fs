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

type Side =
    { Name: string option
      Abbr: string option
      Score: int option }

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
      Id: string
      ArchiveId: string option
      EspnEventId: string option
      Sport: string
      League: string
      State: string
      Venue: Venue
      HasOta: bool
      Away: Side
      Home: Side
      Market: Market option
      Brief: string option
      SeasonSeriesSummary: string option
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

let private sideDecoder : Decoder<Side> =
    Decode.object (fun get ->
        { Name = get.Optional.Field "name" Decode.string
          Abbr = get.Optional.Field "abbr" Decode.string
          Score = get.Optional.Field "score" Decode.int })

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
          Id = get.Required.Field "id" Decode.string
          ArchiveId = get.Optional.Field "archiveId" Decode.string
          EspnEventId = get.Optional.Field "espnEventId" Decode.string
          Sport = get.Required.Field "sport" Decode.string
          League = get.Required.Field "league" Decode.string
          State = get.Required.Field "state" Decode.string
          Venue = get.Required.Field "venue" venueDecoder
          HasOta = get.Required.At [ "broadcast"; "hasOta" ] Decode.bool
          Away = get.Required.At [ "competitors"; "away" ] sideDecoder
          Home = get.Required.At [ "competitors"; "home" ] sideDecoder
          Market = get.Optional.Field "market" marketDecoder
          Brief = get.Optional.At [ "context"; "brief" ] Decode.string
          SeasonSeriesSummary = get.Optional.At [ "context"; "seasonSeriesSummary" ] Decode.string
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
    sprintf "%s @ %s (%s)%s%s" awayLabel homeLabel g.League venuePart otaPart
