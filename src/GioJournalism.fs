/// Pull-only decoder for `GET /v2/gio/journalism` (`field.gio.journalism.v1`):
/// archive-backed analyses, nimble editorial clauses, beat notebook threads, and click-for-claim receipts.
module GioJournalism

open Thoth.Json
open Intelligence
open ArchiveBrief

type Feed =
    | NotRead
    | Pending
    | Read of TraceableBrief
    | Failed of string

let route (sport: string) (date: FieldDay.FieldDay) (eventId: string) : string =
    sprintf "/v2/gio/journalism?sport=%s&date=%s&event=%s"
        (Fable.Core.JS.encodeURIComponent sport)
        (FieldDay.iso date)
        (Fable.Core.JS.encodeURIComponent eventId)

/// The `sport` parameter of the archive-brief ask for a game, or None where the page does not ask.
/// The seven US team sports go by the relay's keys, as they did. A soccer competition goes by the archive's own label (built on the owner's
/// yes of 2026-12-31; the exchange is in outbox/cc-session-2026-12-31-soccer-archive-brief-ask.md): until then no soccer match was asked for, so its brief and its player notes
/// (`actorMemory`, which the relay fills for soccer only) never reached this page. The relay finds the row by its ESPN event id and its day
/// and needs only a sport that is not empty (`handleV2GioJournalismRoute`, field-relay-nba `src/gio-journalism.js`), so this does not go
/// through `Gio.relayKey`, which also decides who asks `/v2/gio` and stays as it is.
let askSport (sport: Desk.Sport) : string option =
    match Gio.relayKey sport with
    | Some key -> Some key
    | None ->
        let meta = Desk.sportMeta sport
        if meta.IsSoccer then Some meta.Label else None

let private shapeOfKey (k: string) : StoryShape =
    match k.Trim().ToLowerInvariant() with
    | "wire_to_wire" -> WireToWire
    | "late_heist" -> LateHeist
    | "second_half_separation" -> SecondHalfSeparation
    | "rematch_flip" -> RematchFlip
    | "quiet_crack" -> QuietCrack
    | "level_finish" -> LevelFinish
    | _ -> RoutineHold

let private roleOfString (s: string) : ClauseRole =
    match s.Trim().ToLowerInvariant() with
    | "lead" -> Lead
    | "callback" -> Callback
    | "evidence" -> Evidence
    | "caveat" -> Caveat
    | "beat_thread" -> BeatThreadRole
    | _ -> Evidence

let private claimKindDecoder : Decoder<ClaimKind> =
    Decode.string
    |> Decode.andThen (function
        | "measured" -> Decode.succeed MeasuredClaim
        | "inferred" -> Decode.succeed InferredClaim
        | other -> Decode.fail (sprintf "unknown claimKind: %s" other))

let private verdictOfString (s: string) : ThreadVerdict =
    match s.Trim().ToLowerInvariant() with
    | "confirmed" -> Confirmed
    | "broken" -> Broken
    | _ -> LeftOpen

let private sourceRefDecoder : Decoder<SourceRef> =
    Decode.object (fun get ->
        { Provider = get.Required.Field "provider" Decode.string
          From = get.Required.Field "from" Decode.string
          Field = get.Required.Field "field" Decode.string
          FetchedAt = get.Required.Field "fetchedAt" Decode.string })

let private receiptFactDecoder : Decoder<ReceiptFact> =
    Decode.object (fun get ->
        { Statement = get.Required.Field "statement" Decode.string
          Sources = get.Optional.Field "sources" (Decode.list sourceRefDecoder) |> Option.defaultValue [] })

let private receiptAltDecoder : Decoder<ReceiptAlternative> =
    Decode.object (fun get ->
        { Explanation = get.Required.Field "explanation" Decode.string
          Status = get.Required.Field "status" Decode.string
          Evidence = get.Optional.Field "evidence" Decode.string })

let private receiptDecoder : Decoder<ClaimReceipt> =
    Decode.object (fun get ->
        { ClaimKind = get.Required.Field "claimKind" claimKindDecoder
          Standing = get.Required.Field "standing" Decode.string
          MethodName = get.Required.At [ "method"; "name" ] Decode.string
          MethodVersion = get.Required.At [ "method"; "version" ] Decode.int
          Sample = get.Required.Field "sample" Decode.int
          Window = get.Required.Field "window" Decode.string
          Facts = get.Required.Field "facts" (Decode.list receiptFactDecoder)
          Alternatives = get.Optional.Field "alternatives" (Decode.list receiptAltDecoder) |> Option.defaultValue []
          AsOf = get.Required.Field "asOf" Decode.string
          Limits = get.Optional.Field "limits" (Decode.list Decode.string) |> Option.defaultValue [] })

let private clauseDecoder : Decoder<TraceableClause> =
    Decode.object (fun get ->
        { Id = get.Required.Field "id" Decode.string
          Text = get.Required.Field "text" Decode.string
          Role = get.Required.Field "role" Decode.string |> roleOfString
          Receipt = get.Required.Field "receipt" receiptDecoder })

let private threadDecoder : Decoder<BeatThread> =
    Decode.object (fun get ->
        { Team = get.Required.Field "team" Decode.string
          Topic = get.Required.Field "topic" Decode.string
          Summary = get.Required.Field "summary" Decode.string
          Verdict = get.Required.Field "verdict" Decode.string |> verdictOfString
          Sample = get.Required.Field "sample" Decode.int
          Window = get.Required.Field "window" Decode.string
          AsOf = get.Required.Field "asOf" Decode.string })

let private callbackDecoder : Decoder<PriorCallback> =
    Decode.object (fun get ->
        let fetchedAt = get.Required.Field "fetchedAt" Decode.string
        { GameId = get.Required.Field "gameId" Decode.string
          Date = get.Required.Field "date" Decode.string
          BriefType = get.Required.Field "briefType" Decode.string
          Text = get.Required.Field "excerpt" Decode.string
          Source =
            { Provider = "field_archive"
              From = "D1 briefs"
              Field = "brief_text"
              FetchedAt = fetchedAt } })

let private teamCallbackDecoder : Decoder<TeamCallback> =
    Decode.object (fun get ->
        let fetchedAt = get.Required.Field "fetchedAt" Decode.string
        { Team = get.Required.Field "team" Decode.string
          GameId = get.Required.Field "gameId" Decode.string
          Date = get.Required.Field "date" Decode.string
          Opponent = get.Required.Field "opponent" Decode.string
          BriefType = get.Required.Field "briefType" Decode.string
          Text = get.Required.Field "excerpt" Decode.string
          Source =
            { Provider = "field_archive"
              From = "D1 briefs"
              Field = "brief_text"
              FetchedAt = fetchedAt } })

// The player notes of a finished soccer match, as the relay's player reader writes them (field-relay-nba `src/gio-r2-depth.js`, 2026-12-30:
// playerId, playerName, team, trigger, window, text, clauses); the suite row holds the decoder to these keys.
let private actorMemoryDecoder : Decoder<ActorMemoryNote> =
    Decode.object (fun get ->
        { PlayerId = get.Required.Field "playerId" Decode.int
          PlayerName = get.Required.Field "playerName" Decode.string
          Team = get.Required.Field "team" Decode.string
          Trigger = get.Required.Field "trigger" Decode.string
          Window = get.Required.Field "window" Decode.string
          Text = get.Required.Field "text" Decode.string
          Clauses = get.Required.Field "clauses" (Decode.list clauseDecoder) })

let decoder : Decoder<TraceableBrief> =
    Decode.object (fun get ->
        let schema = get.Required.Field "schema" Decode.string
        if schema <> "field.gio.journalism.v1" then
            failwith (sprintf "unexpected GIO journalism schema: %s" schema)
        let shapeKey = get.Required.At [ "storyShape"; "key" ] Decode.string
        let shapeLbl = get.Required.At [ "storyShape"; "label" ] Decode.string
        { Shape = shapeOfKey shapeKey
          ShapeLabel = shapeLbl
          ArchiveWindow = get.Required.At [ "archiveWindow"; "label" ] Decode.string
          Clauses = get.Required.At [ "brief"; "clauses" ] (Decode.list clauseDecoder)
          Threads = get.Optional.Field "beatNotebook" (Decode.list threadDecoder) |> Option.defaultValue []
          Callback = get.Optional.Field "callback" callbackDecoder
          TeamCallbacks = get.Optional.Field "teamCallbacks" (Decode.list teamCallbackDecoder) |> Option.defaultValue []
          ActorMemory = get.Optional.Field "actorMemory" (Decode.list actorMemoryDecoder) |> Option.defaultValue [] })

let fromString (raw: string) : Result<TraceableBrief, string> =
    try
        Decode.fromString decoder raw
    with ex ->
        Error ex.Message
