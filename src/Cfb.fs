module Cfb

open Thoth.Json
open Desk

// Item 4 of field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md: college football on this page, the owner's options A, B and C ("Option A, B and C for item 4", 2026-12-03).
//
// WHAT THIS READS. The relay's `GET /v2/games?sport=cfb&date=<ET day>` (field-relay-nba CONTRACTS.md, "GET /v2/games?sport=cfb — the vendor's values on each side"): per side the vendor's
// (CollegeFootballData.com) Elo, SP+ rating, SP+ rank and FPI, forwarded AS SENT by the relay, which does the join; and an envelope block `cfbd` saying whether the values were attached and the
// credit line the vendor's terms ask to be shown beside them. Since 2026-12-12 (the owner: "every field in /ratings/adjusted and the CFBD ratings files. we want it all.") the side also carries the team table's
// conference and the six rating files' rows whole (`ratings`), which `VendorTree` walks to leaves and the Dossier shows. This page never reads the vendor and never holds a key. It is `Cbb.fs`'s sibling and is written the
// same way on purpose (so the two boards fail the same way), with ONE difference: the page DRAWS every CFB game, so there is no `applyToSlate` here and nothing in this module can hide a card.
//
// WHAT IT DECIDES, all in pure code the Suite exercises:
//   - `decode`: the board into an `Overlay`. A shape the relay's contract does not allow is an ERROR that says so, never a game quietly without values. A side's `cfbd` is `null` (the vendor has no
//     team for it: an FCS side, shown as "not in the vendor's ratings", never guessed) or an object of the four nullable numbers, the conference and the six rows (each null or an object).
//   - `valuesFor` / `creditOf`: which values belong to a card, and the credit line, which exists only when the relay says it attached them.
//   - `elo`, `signed`: how a number is PRINTED (display only: the value is the vendor's, as sent). No rank is computed here: SP+ carries the vendor's own rank; Elo and FPI carry none and none is made up.

/// The vendor's six rating files' rows for one team, as the relay sent them (2026-12-12): each is `None` when the vendor's file holds no row for the team (the relay sends null: SRS has none for Charlotte and
/// Troy, because the vendor repeats both names), else every leaf of the row by path. The identity the join used (`year`, `team`, `teamId`) is not in them.
type Ratings =
    { Elo: VendorTree.Leaves option
      Srs: VendorTree.Leaves option
      Sp: VendorTree.Leaves option
      Fpi: VendorTree.Leaves option
      Core: VendorTree.Leaves option
      Wepa: VendorTree.Leaves option }

/// One side's four vendor numbers, as the relay sent them, the team table's conference and the six rating rows. Any number may be `None`: the relay sends null for a value the vendor did not send or sent as a
/// non-number. `Conference` is the TEAM TABLE's; `Ratings.Wepa`'s own `conference` leaf is an abbreviation (`MWC`, `B12`) and is never compared with it.
type SideValues =
    { Elo: float option
      SpRating: float option
      SpRank: int option
      Fpi: float option
      Conference: string option
      Ratings: Ratings }

/// Both sides of a board game: `None` for a side the vendor has no team for (the relay sends `cfbd: null`).
type GameValues =
    { Home: SideValues option
      Away: SideValues option }

/// What the board's envelope says about the values.
type Block =
    /// The relay attached them: the credit line to show beside them, and when the relay read the ratings from the vendor (the oldest of the three ratings reads).
    | Attached of credit: string * at: string option
    /// The relay says it attached nothing, with its reason (`building`, `elo-429`, `cache-missing`, `not-the-current-season` ...).
    | NotAttached of why: string
    /// The body had no `cfbd` block at all (a board with no games, or a relay older than the change).
    | NotServed
    /// The page could not read the board at all (the request failed, or the body did not decode), with what it said. `decode` never returns this: the page makes it.
    | NotLoaded of why: string

/// The board's values by ESPN event id (the join key a card carries as `EspnEventId`), and what the envelope said.
type Overlay =
    { Block: Block
      ByEventId: Map<string, GameValues> }

/// Nothing read: no values and no block. What a slate with no CFB card, or a pinned capture, carries.
let notServed: Overlay = { Block = NotServed; ByEventId = Map.empty }

/// A non-empty string: the credit line and a stated reason are words, and an empty one would render as nothing.
let private words: Decoder<string> =
    Decode.string
    |> Decode.andThen (fun s ->
        if System.String.IsNullOrWhiteSpace s then Decode.fail "Expecting a non-empty string but instead got an empty one"
        else Decode.succeed s)

let private ratings: Decoder<Ratings> =
    Decode.object (fun get ->
        { Elo = get.Required.Field "elo" (Decode.option VendorTree.decode)
          Srs = get.Required.Field "srs" (Decode.option VendorTree.decode)
          Sp = get.Required.Field "sp" (Decode.option VendorTree.decode)
          Fpi = get.Required.Field "fpi" (Decode.option VendorTree.decode)
          Core = get.Required.Field "core" (Decode.option VendorTree.decode)
          Wepa = get.Required.Field "wepa" (Decode.option VendorTree.decode) })

let private sideValues: Decoder<SideValues> =
    Decode.object (fun get ->
        { Elo = get.Required.Field "elo" (Decode.option Decode.float)
          SpRating = get.Required.Field "spRating" (Decode.option Decode.float)
          SpRank = get.Required.Field "spRank" (Decode.option LiveFeed.wholeScore)
          Fpi = get.Required.Field "fpi" (Decode.option Decode.float)
          Conference = get.Required.Field "conference" (Decode.option words)
          Ratings = get.Required.Field "ratings" ratings })

/// `attached`: the envelope said the values were attached, so EVERY side must carry the `cfbd` key (null or an object): a missing key then means the relay's shape changed, and it is named.
let private side (attached: bool) : Decoder<SideValues option> =
    Decode.object (fun get ->
        if attached then get.Required.Field "cfbd" (Decode.option sideValues)
        else get.Optional.Field "cfbd" sideValues)

let private gameValues (attached: bool) : Decoder<string * GameValues> =
    Decode.object (fun get ->
        let id = get.Required.Field "espnEventId" Decode.string
        id,
        { Home = get.Required.Field "home" (side attached)
          Away = get.Required.Field "away" (side attached) })

let private blockOf: Decoder<Block> =
    Decode.object (fun get ->
        if get.Required.Field "ok" Decode.bool then
            Attached(get.Required.Field "credit" words, get.Optional.Field "at" Decode.string)
        else
            NotAttached(get.Required.Field "why" words))

/// The board into an `Overlay`. An error says what was wrong: no `games` list, a game with no `espnEventId`, a block that says `ok` without a credit line, a side with no `cfbd` key when the block says
/// the values were attached, a value of the wrong kind, or one event listed twice (the second would silently replace the first).
let decode (text: string) : Result<Overlay, string> =
    match Decode.fromString (Decode.field "games" (Decode.list (Decode.succeed ()))) text with
    | Error why -> Error why
    | Ok _ ->
        match Decode.fromString (Decode.optional "cfbd" blockOf) text with
        | Error why -> Error(sprintf "the cfbd block: %s" why)
        | Ok block ->
            let block = defaultArg block NotServed
            let attached =
                match block with
                | Attached _ -> true
                | NotAttached _ | NotServed | NotLoaded _ -> false
            match Decode.fromString (Decode.field "games" (Decode.list (gameValues attached))) text with
            | Error why -> Error why
            | Ok games ->
                let ids = games |> List.map fst
                if List.length (List.distinct ids) <> List.length ids then
                    Error "the board lists the same espnEventId twice"
                else
                    Ok { Block = block; ByEventId = Map.ofList games }

/// The values of one card's game, or `None`: the card has no ESPN event id, or the board does not list the event.
let valuesFor (overlay: Overlay) (game: Game) : GameValues option =
    game.EspnEventId |> Option.bind (fun id -> Map.tryFind id overlay.ByEventId)

/// The credit line the vendor's terms ask to be shown with its data, as the relay served it; `None` unless the values were attached.
let creditOf (overlay: Overlay) : string option =
    match overlay.Block with
    | Attached(credit, _) -> Some credit
    | NotAttached _ | NotServed | NotLoaded _ -> None

/// An Elo as the Dossier shows it: a whole number (display only; the value is the vendor's, as sent).
let elo (n: float) : string = n.ToString("F0")

/// An SP+ rating or an FPI as the Dossier shows it: signed, one decimal (display only; the value is the vendor's, as sent).
let signed (n: float) : string = (if n >= 0.0 then "+" else "") + n.ToString("F1")
