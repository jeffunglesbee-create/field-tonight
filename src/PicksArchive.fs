module PicksArchive

open Thoth.Json

// A SAVED day of picks, read back (field-tonight `outbox/picks/<day>.json` written by scripts/picks-record.mjs, and `outbox/picks/reconstructed/<day>.json`, `reconstructed-v2/` and `reconstructed-v3/` written by src/PicksReconstruct.fs). For a day
// that is over the page cannot compute the picks (it drops finished games), so it shows these. Two shapes, one reading. Where a day has both, the RECORDED one is what the page said that morning and is
// preferred; the reconstruction is the fallback and says so (`Kind`).

type Kind =
    | Recorded
    | Reconstructed

type Archived =
    { Kind: Kind
      Day: string
      /// when it was made: the recorder's `capturedAt`, the reconstruction's `asOf`
      At: string
      Field: string option
      /// why there is no Field's Pick, when there is none (the reconstruction's note; the recorder's `collapse` or "passed")
      FieldNote: string
      Scout: string option
      /// (Deep Cuts window id, the game it chose or None)
      Deep: (string * string option) list
      /// the feeds the pick could not be made with (a reconstruction names them; a recording has none)
      FeedsUnavailable: string list
      /// how many games were given a DERIVED broadcast verdict (a pre-slate-v2 reconstruction fills MLB games the archive left without `streams`); 0 for a recording and for v1
      Filled: int
      /// the reconstruction's `method` ("pre-slate-v1", "-v2", "-v3"); "" for a recording
      Method: string }

let private optString (name: string) (d: Decode.IGetters) = d.Optional.Field name Decode.string

/// The first record of a recorded day's file: the pre-slate one, which a later run never replaces.
let decodeRecorded (json: string) : Result<Archived, string> =
    let record : Decoder<Archived> =
        Decode.object (fun get ->
            let tier (name: string) = get.Required.Field name (Decode.object (fun t -> t.Optional.Field "gameId" Decode.string, optString "collapse" t, optString "text" t))
            let fieldId, fieldCollapse, fieldText = tier "field"
            let scoutId, _, _ = tier "scout"
            { Kind = Recorded
              Day = get.Required.Field "day" Decode.string
              At = get.Required.Field "capturedAt" Decode.string
              Field = fieldId
              FieldNote =
                match fieldCollapse, fieldText with
                | Some c, _ -> c
                | None, Some t when t.Contains "Passed on tonight" -> "Field's Pick passed"
                | _ -> ""
              Scout = scoutId
              Deep = get.Required.Field "deep" (Decode.list (Decode.object (fun w -> w.Required.Field "window" Decode.string, w.Optional.Field "gameId" Decode.string)))
              FeedsUnavailable = []
              Filled = 0
              Method = "" })
    Decode.fromString (Decode.field "records" (Decode.index 0 record)) json

/// A reconstructed day's file, v1 or v2 (v2 adds `filled`; the rest is the same shape).
let decodeReconstructed (json: string) : Result<Archived, string> =
    let pickId = Decode.field "gameId" (Decode.option Decode.string)
    Decode.fromString
        (Decode.object (fun get ->
            { Kind = Reconstructed
              Day = get.Required.Field "day" Decode.string
              At = get.Required.Field "asOf" Decode.string
              Field = get.Required.At [ "field"; "gameId" ] (Decode.option Decode.string)
              FieldNote = get.Required.At [ "field"; "note" ] Decode.string
              Scout = get.Required.At [ "scout"; "gameId" ] (Decode.option Decode.string)
              Deep = get.Required.Field "deep" (Decode.list (Decode.object (fun w -> w.Required.Field "window" Decode.string, w.Required.Field "pick" pickId)))
              FeedsUnavailable = get.Required.Field "feedsUnavailable" (Decode.list Decode.string)
              Filled = get.Optional.Field "filled" Decode.int |> Option.defaultValue 0
              Method = get.Optional.Field "method" Decode.string |> Option.defaultValue "" }))
        json

/// The tier of every game a saved day names.
let tiersOf (a: Archived) : Map<string, PickTier.PickTier> =
    PickTier.assign a.Field a.Scout [ for (w, id) in a.Deep do match id with Some g -> yield PickTier.windowLabel w, g | None -> () ]
