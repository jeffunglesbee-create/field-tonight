module Cbb

open Thoth.Json
open Desk

// docs/CC-CMD-2026-12-02-cbb-client-step-2.md: college basketball on this page, the owner's option C ("a CBBD value on each college-basketball card", 2026-12-02) and conference set 2.
//
// WHAT THIS READS. The relay's `GET /v2/games?sport=cbb&date=<ET day>` (field-relay-nba CONTRACTS.md, "GET /v2/games?sport=cbb" and "The vendor's values"): per side ESPN's poll rank and the
// vendor's (CollegeBasketballData.com) conference, net rating and national net rank, forwarded AS SENT by the relay, which does the join; and an envelope block `cbbd` saying whether the values
// were attached and the credit line the vendor's terms ask to be shown beside them. Since 2026-12-12 (the owner: "every field in /ratings/adjusted and the CFBD ratings files. we want it all.") the side also carries the vendor's whole
// `/ratings/adjusted` row (`adjusted`), which `VendorTree` walks to leaves and the Dossier shows. This page never reads the vendor and never holds a key.
//
// WHAT IT DECIDES, all in pure code the Suite exercises:
//   - `decode`: the board into an `Overlay`. A shape the relay's contract does not allow is an ERROR that says so, never a game quietly without values. A side's `cbbd` is `null` (the vendor has no team
//     for it: shown as nothing, never guessed) or an object of the three nullable numbers and the whole row (null or an object); a poll rank of 99 is ESPN's word for unranked and reads as no rank.
//   - `applyToSlate`: which CBB cards are DRAWN. Set 2 (the owner's): a game is drawn when EITHER side's conference is one of `shownConferences`. When the values cannot be read (the board did not load,
//     the relay says it attached nothing, a block it never served) NO CBB card is drawn and the status line says why: there is no fallback slate here either, and showing every game would be showing the
//     set the owner did not choose.
//   - `valuesLine`: the one line a card carries, e.g. `Duke: ACC · net rating +26.1 (rank 4) · No. 3  |  Florida: SEC · net rating +22.4 (rank 12)`. Rounded to one decimal for display only; a side
//     the vendor has no team for contributes nothing.

/// One side's three vendor numbers, as the relay sent them, and the vendor's whole `/ratings/adjusted` row for the team (`Adjusted`, every leaf by path, 2026-12-12). Any number may be `None`: the relay sends null
/// for a value the vendor did not send or sent as a non-number. `Adjusted` is `None` when the vendor's file holds no row for a team its table does hold (the relay sends null).
type SideValues =
    { Conference: string option
      NetRating: float option
      NetRank: int option
      Adjusted: VendorTree.Leaves option }

/// One side of a board game: ESPN's poll rank when the side is ranked (1 to 25), and the vendor's values (`None`: the vendor has no team for it).
type Side =
    { PollRank: int option
      Values: SideValues option
      Color: string option
      AlternateColor: string option }

let sideColours (s: Side) : string list =
    [ s.Color; s.AlternateColor ] |> List.choose id

let private hexColor6 (raw: string option) : string option =
    match raw with
    | Some s when s.Length = 6 && s |> Seq.forall (fun c -> (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')) ->
        Some ("#" + s.ToLowerInvariant())
    | _ -> None

type GameValues = { Home: Side; Away: Side }

/// What the board's envelope says about the values.
type Block =
    /// The relay attached them: the credit line to show beside them, and when the relay read the ratings from the vendor.
    | Attached of credit: string * at: string option
    /// The relay says it attached nothing, with its reason (`ratings-429`, `cache-missing`, `not-the-current-season` ...).
    | NotAttached of why: string
    /// The body had no `cbbd` block at all (a board with no games, or a relay older than the change).
    | NotServed

/// The board's values by ESPN event id (the join key the archive row carries as `espn_event_id`), and what the envelope said.
type Overlay =
    { Block: Block
      ByEventId: Map<string, GameValues> }

/// Nothing read: no values and no block. What a slate with no CBB card, or a pinned capture, carries.
let notServed: Overlay = { Block = NotServed; ByEventId = Map.empty }

/// A non-empty string: the credit line and a stated reason are words, and an empty one would render as nothing.
let private words: Decoder<string> =
    Decode.string
    |> Decode.andThen (fun s ->
        if System.String.IsNullOrWhiteSpace s then Decode.fail "Expecting a non-empty string but instead got an empty one"
        else Decode.succeed s)

let private sideValues: Decoder<SideValues> =
    Decode.object (fun get ->
        { Conference = get.Required.Field "conference" (Decode.option words)
          NetRating = get.Required.Field "netRating" (Decode.option Decode.float)
          NetRank = get.Required.Field "netRank" (Decode.option LiveFeed.wholeScore)
          Adjusted = get.Required.Field "adjusted" (Decode.option VendorTree.decode) })

/// `attached`: the envelope said the values were attached, so EVERY side must carry the `cbbd` key (null or an object): a missing key then means the relay's shape changed, and it is named.
let private side (attached: bool) : Decoder<Side> =
    Decode.object (fun get ->
        let poll = get.Optional.Field "curatedRank" LiveFeed.wholeScore
        { // ESPN's own word for unranked is 99; a rank outside 1 to 25 is no rank (the page names none).
          PollRank = poll |> Option.filter (fun n -> n >= 1 && n <= 25)
          Values =
            if attached then get.Required.Field "cbbd" (Decode.option sideValues)
            else get.Optional.Field "cbbd" sideValues
          Color = hexColor6 (get.Optional.Field "color" Decode.string)
          AlternateColor = hexColor6 (get.Optional.Field "alternateColor" Decode.string) })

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

/// The board into an `Overlay`. An error says what was wrong: no `games` list, a game with no `espnEventId`, a block that says `ok` without a credit line, a side with no `cbbd` key when the block says the
/// values were attached, a value of the wrong kind, or one event listed twice (the second would silently replace the first).
let decode (text: string) : Result<Overlay, string> =
    match Decode.fromString (Decode.field "games" (Decode.list (Decode.succeed ()))) text with
    | Error why -> Error why
    | Ok _ ->
        match Decode.fromString (Decode.optional "cbbd" blockOf) text with
        | Error why -> Error(sprintf "the cbbd block: %s" why)
        | Ok block ->
            let block = defaultArg block NotServed
            let attached =
                match block with
                | Attached _ -> true
                | NotAttached _ | NotServed -> false
            match Decode.fromString (Decode.field "games" (Decode.list (gameValues attached))) text with
            | Error why -> Error why
            | Ok games ->
                let ids = games |> List.map fst
                if List.length (List.distinct ids) <> List.length ids then
                    Error "the board lists the same espnEventId twice"
                else
                    Ok { Block = block; ByEventId = Map.ofList games }

/// The vendor's conferences whose games this page draws: the six major conferences and five mid-major ones, the owner's "set 2" (2026-12-02). The names are the VENDOR's, spelled exactly as its own list
/// spells them (read on a runner 2026-12-02, outbox/cbb-board-probe-latest.txt in field-relay-nba: 34 conferences, these eleven among them), and matched exactly: no case fold and no alias, so a spelling
/// the vendor changes draws nothing instead of drawing the wrong games.
let shownConferences: string list =
    [ "ACC"; "Big 12"; "Big East"; "Big Ten"; "Pac-12"; "SEC"; "A-10"; "American"; "Mountain West"; "WCC"; "MVC" ]

let private sideShown (side: Side) : bool =
    match side.Values with
    | Some { Conference = Some c } -> List.contains c shownConferences
    | Some { Conference = None } | None -> false

/// A game is drawn when EITHER side's conference is a shown one (a Big Ten team at a Division I school of a conference not listed is drawn; two unlisted conferences are not).
let isShown (v: GameValues) : bool = sideShown v.Home || sideShown v.Away

/// The values of one card's game, or `None`: the card has no ESPN event id, or the board does not list the event.
let valuesFor (overlay: Overlay) (game: Game) : GameValues option =
    game.EspnEventId |> Option.bind (fun id -> Map.tryFind id overlay.ByEventId)

/// The credit line the vendor's terms ask to be shown with its data, as the relay served it; `None` unless the values were attached.
let creditOf (overlay: Overlay) : string option =
    match overlay.Block with
    | Attached(credit, _) -> Some credit
    | NotAttached _ | NotServed -> None

/// The slate with its CBB games filtered, and the words the status line appends (empty when the slate has no CBB game). Non-CBB games are never touched.
let applyToSlate (overlay: Result<Overlay, string>) (games: Game list) : Game list * string =
    let isCbb (g: Game) = g.Sport = Sport.CBB
    let total = games |> List.filter isCbb |> List.length
    if total = 0 then games, ""
    else
        let none (why: string) =
            games |> List.filter (isCbb >> not), sprintf " · CBB: %d not drawn — %s" total why
        match overlay with
        | Error why -> none (sprintf "the board did not load (%s)" why)
        | Ok { Block = NotServed } -> none "the relay served no vendor block"
        | Ok { Block = NotAttached why } -> none (sprintf "the relay attached no conference data (%s)" why)
        | Ok({ Block = Attached _ } as o) ->
            let drawn (g: Game) =
                match valuesFor o g with
                | Some v -> isShown v
                | None -> false
            let kept = games |> List.filter (fun g -> not (isCbb g) || drawn g)
            let shown = kept |> List.filter isCbb |> List.length
            kept, sprintf " · CBB: %d of %d drawn (a side in the %s)" shown total (String.concat ", " shownConferences)

/// A net rating as the card shows it: signed, one decimal (display only; the value is the vendor's, as sent). Public so the Dossier and Stats rows (`Splits.cbbValuesFor`) print the same text the card does.
let rating (r: float) : string = (if r >= 0.0 then "+" else "") + r.ToString("F1")

/// One side's words, or `None` when the vendor has no team for it (blank, never a guess) or has nothing to say about it.
let private sideText (team: string) (side: Side) : string option =
    match side.Values with
    | None -> None
    | Some v ->
        let parts =
            List.choose id
                [ v.Conference
                  (match v.NetRating, v.NetRank with
                   | Some r, Some k -> Some(sprintf "net rating %s (rank %d)" (rating r) k)
                   | Some r, None -> Some(sprintf "net rating %s" (rating r))
                   | None, Some k -> Some(sprintf "net rank %d" k)
                   | None, None -> None)
                  side.PollRank |> Option.map (sprintf "No. %d") ]
        if List.isEmpty parts then None else Some(sprintf "%s: %s" team (String.concat " · " parts))

/// The line a CBB card carries, away side first (the card's own order, "Away at Home"), or `None` when neither side has anything to say.
let valuesLine (game: Game) (v: GameValues) : string option =
    match List.choose id [ sideText game.Away v.Away; sideText game.Home v.Home ] with
    | [] -> None
    | parts -> Some(String.concat "  |  " parts)
