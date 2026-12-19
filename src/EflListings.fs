module EflListings

open System
open Thoth.Json
open Desk

// THE EFL'S US STREAMING LISTINGS (CC-CMD-2026-12-01-efl-streaming-listings, Part 3). field-laboratory captures, daily, where an EFL match can be watched in the US
// (Paramount+, World Soccer Talk, CBS Sports, Roku and Pluto's CBS Sports Golazo) into one JSON file; this module reads it and says which outlets to ADD to a game's `Streams`.
//
// PURE: no DOM, no fetch, no clock (the caller gives `now`). What it never does:
//   - default an EFL match to Paramount+. A match no source lists gets NOTHING added (Watford v Millwall on 2026-12-05 has `tv: null` on CBS and is on neither Paramount+ nor WST:
//     absence is a real signal).
//   - take a kickoff from the listings. Paramount+'s `streamStart` is the stream OPENING, about 40 minutes before kickoff; it is used only for which DAY a match is on, never as a time.
//   - match a club by substring. Names are reconciled by ONE explicit alias table (Rule 50); a name it does not hold matches only itself.
//   - throw. A snapshot that is malformed or older than 48 hours is an EMPTY overlay, with no error shown.
// Channels: World Soccer Talk's "CBS Sports Network" is CBSSN and its "Paramount+" is Paramount+; its other services (Fubo, DirecTV Stream, Hulu + Live TV...) are ignored, because
// `Broadcast.bundleCovers` already derives vMVPD carriage from CBSSN. Paramount+'s own list adds Paramount+; CBS's listing adds Paramount+ when its `tv` is set; a Roku or Pluto
// programme for the fixture adds Golazo.

/// One fact: this fixture (canonical home, canonical away, the ET day) is on this outlet.
type Listing =
    { Home: string
      Away: string
      Day: FieldDay.FieldDay
      Channel: string
      /// The competition the guide names, when its source says one (Roku's and Pluto's `competition`); None for the sources that list EFL fixtures only. Carried so a listing can be LABELLED, never to drop it.
      Competition: string option }

type Overlay = Listing list

let empty : Overlay = []

/// How old a snapshot may be and still be believed.
let MAX_AGE_HOURS = 48.0

/// How long a Roku or Pluto programme slot must be to count as a match airing. Measured over the 16 captures of 2026-12-01 to 2026-12-13 (62 distinct rows with both teams): live matches
/// fill 120 or 135 minutes, highlight shows ("90 in 60", "UCL Extended Highlights", "Serie A Extended Highlights") 60 or 15, nothing in between. A named constant, not a list of show titles:
/// the set of shows is open and the slot length is in the row.
let MIN_MATCH_MINUTES = 90.0

/// The EFL competitions as Golazo's guides spell them, EXACT strings (Rule 50): Roku "Sky Bet Championship" and "Carabao Cup", Pluto "Carabao Cup" and "EFL Cup" (the 22 captures of 2026-12-01 to 2026-12-17; no
/// League One, League Two or Trophy match has been on Golazo yet, so no spelling for them is known, and none is invented). A listing whose competition is another name is labelled, not dropped.
let EFL_COMPETITIONS = [ "Sky Bet Championship"; "Carabao Cup"; "EFL Cup" ]

/// The outlets, spelled as `Broadcast.parseOutlet` knows them.
let [<Literal>] CBSSN = "CBSSN"
let [<Literal>] PARAMOUNT = "Paramount+"
let [<Literal>] GOLAZO = "Golazo"

// ── club names ─────────────────────────────────────────────────────────

/// Every spelling of a club seen on the relay's slate or in a listing, to ONE canonical name. Exact strings (Rule 50): "Wolves" is the relay's and Paramount+'s, "Wolverhampton"
/// is CBS Sports', "Wolverhampton Wanderers" is World Soccer Talk's; "Queens Park" is CBS Sports', "Barnet F.C." World Soccer Talk's. A club the table does not hold is itself.
let private aliases : Map<string, string> =
    Map.ofList
        [ "Accrington", "Accrington Stanley"
          "Wimbledon", "AFC Wimbledon"
          "Barnet F.C.", "Barnet"
          "Birmingham", "Birmingham City"
          "Blackburn", "Blackburn Rovers"
          "Bolton", "Bolton Wanderers"
          "Bradford", "Bradford City"
          "Cambridge", "Cambridge United"
          "Cardiff", "Cardiff City"
          "Charlton", "Charlton Athletic"
          "Cheltenham", "Cheltenham Town"
          "Colchester", "Colchester United"
          "Coventry", "Coventry City"
          "Crawley", "Crawley Town"
          "C Palace", "Crystal Palace"
          "Crewe", "Crewe Alexandra"
          "Derby", "Derby County"
          "Doncaster", "Doncaster Rovers"
          "Exeter", "Exeter City"
          "Grimsby", "Grimsby Town"
          "Huddersfield", "Huddersfield Town"
          "Hull", "Hull City"
          "Ipswich", "Ipswich Town"
          "Leeds", "Leeds United"
          "Leicester", "Leicester City"
          "Luton", "Luton Town"
          "Mansfield", "Mansfield Town"
          "Boro", "Middlesbrough"
          "Milton Keynes Dons", "MK Dons"
          "Newport", "Newport County"
          "Northampton", "Northampton Town"
          "Norwich", "Norwich City"
          "Nottm Forest", "Nottingham Forest"
          "Oldham", "Oldham Athletic"
          "Oxford", "Oxford United"
          "Oxford Utd", "Oxford United"
          "Peterborough", "Peterborough United"
          "Plymouth", "Plymouth Argyle"
          "Preston", "Preston North End"
          "QPR", "Queens Park Rangers"
          "Queens Park", "Queens Park Rangers"
          "Rotherham", "Rotherham United"
          "Sheff Utd", "Sheffield United"
          "Sheffield Utd", "Sheffield United"
          "Sheff Wed", "Sheffield Wednesday"
          "Sheffield Wed", "Sheffield Wednesday"
          "Shrewsbury", "Shrewsbury Town"
          "Stockport", "Stockport County"
          "Stoke", "Stoke City"
          "Swansea", "Swansea City"
          "Swindon", "Swindon Town"
          "Tranmere", "Tranmere Rovers"
          "West Brom", "West Bromwich Albion"
          "West Ham", "West Ham United"
          "Wigan", "Wigan Athletic"
          "Wolves", "Wolverhampton Wanderers"
          "Wolverhampton", "Wolverhampton Wanderers"
          "Wrexham", "Wrexham AFC"
          "Wycombe", "Wycombe Wanderers" ]

/// One club, one name. Trimmed; nothing else is done to the string.
let canonicalClub (raw: string) : string =
    let t = raw.Trim()
    Map.tryFind t aliases |> Option.defaultValue t

// ── reading the snapshot ───────────────────────────────────────────────

let private months =
    [ "January", 1; "February", 2; "March", 3; "April", 4; "May", 5; "June", 6
      "July", 7; "August", 8; "September", 9; "October", 10; "November", 11; "December", 12 ]
    |> Map.ofList

let private dayOf (year: int) (month: int) (day: int) : FieldDay.FieldDay option =
    FieldDay.ofIso (sprintf "%04d-%02d-%02d" year month day)

/// "Saturday, December 5, 2026" (CBS Sports' date) as a day.
let private cbsDay (raw: string) : FieldDay.FieldDay option =
    match raw.Split([| ", " |], StringSplitOptions.None) with
    | [| _; monthDay; year |] ->
        match monthDay.Split ' ', Int32.TryParse year with
        | [| m; d |], (true, y) ->
            match Map.tryFind m months, Int32.TryParse d with
            | Some mi, (true, di) -> dayOf y mi di
            | _ -> None
        | _ -> None
    | _ -> None

/// An ISO instant as its ET day.
let private instantDay (raw: string) : FieldDay.FieldDay option =
    match DateTimeOffset.TryParse raw with
    | true, t -> Some(FieldDay.at t)
    | _ -> None

type private Fixture = { H: string option; A: string option }

let private optString (get: Decode.IGetters) (name: string) = get.Optional.Field name Decode.string

let private sourceOf (decodeEvents: Decoder<'e list>) (name: string) : Decoder<'e list> =
    // a source with `ok: false`, or one that is absent, contributes nothing
    Decode.optional "sources" (Decode.object (fun get ->
        match get.Optional.Field name (Decode.object (fun s -> (s.Optional.Field "ok" Decode.bool |> Option.defaultValue false, s.Optional.Raw decodeEvents))) with
        | Some(true, Some events) -> events
        | _ -> []))
    |> Decode.map (Option.defaultValue [])

type private Wst = { Fx: Fixture; Day: FieldDay.FieldDay option; Services: string list }

let private wstEvents : Decoder<Wst list> =
    Decode.field "events" (Decode.list (Decode.object (fun get ->
        let month = optString get "month" |> Option.bind (fun m -> Map.tryFind m months)
        let day = get.Optional.Field "day" Decode.int
        let year = get.Optional.Field "year" Decode.int
        { Fx = { H = optString get "home"; A = optString get "away" }
          Day = (match year, month, day with Some y, Some m, Some d -> dayOf y m d | _ -> None)
          Services = get.Optional.Field "services" (Decode.list Decode.string) |> Option.defaultValue [] })))

type private Para = { Fx: Fixture; Day: FieldDay.FieldDay option }

let private paramountEvents : Decoder<Para list> =
    Decode.field "events" (Decode.list (Decode.object (fun get ->
        { Fx = { H = optString get "home"; A = optString get "away" }
          Day = optString get "streamStart" |> Option.bind instantDay })))

type private Cbs = { Fx: Fixture; Day: FieldDay.FieldDay option; Tv: string option }

let private cbsEvents : Decoder<Cbs list> =
    Decode.field "events" (Decode.list (Decode.object (fun get ->
        { Fx = { H = optString get "home"; A = optString get "away" }
          Day = optString get "date" |> Option.bind cbsDay
          Tv = optString get "tv" })))

/// A programme slot's length in minutes, from its `start` and `stop`; None when either cannot be read.
let private slotMinutes (start: string option) (stop: string option) : float option =
    match start |> Option.map DateTimeOffset.TryParse, stop |> Option.map DateTimeOffset.TryParse with
    | Some(true, a), Some(true, b) -> Some (b - a).TotalMinutes
    | _ -> None

/// A slot long enough to be a match airing (at least `MIN_MATCH_MINUTES`); a slot whose length cannot be read is not.
let isMatchSlot (minutes: float option) : bool =
    match minutes with
    | Some m -> m >= MIN_MATCH_MINUTES
    | None -> false

type private Prog = { Fx: Fixture; Day: FieldDay.FieldDay option; Minutes: float option; Competition: string option }

let private programmes : Decoder<Prog list> =
    Decode.field "programmes" (Decode.list (Decode.object (fun get ->
        { Fx = { H = optString get "home"; A = optString get "away" }
          Day = optString get "start" |> Option.bind instantDay
          Minutes = slotMinutes (optString get "start") (optString get "stop")
          Competition = optString get "competition" })))

let private listing (fx: Fixture) (day: FieldDay.FieldDay option) (channel: string) (competition: string option) : Listing option =
    match fx.H, fx.A, day with
    | Some h, Some a, Some d when h.Trim() <> "" && a.Trim() <> "" -> Some { Home = canonicalClub h; Away = canonicalClub a; Day = d; Channel = channel; Competition = competition }
    | _ -> None

/// The overlay a snapshot says, or EMPTY: malformed, no `capturedAt`, older than `MAX_AGE_HOURS`, or in the future by more than an hour (a clock that cannot be believed either way).
let decode (now: DateTimeOffset) (json: string) : Overlay =
    let whole : Decoder<string * Wst list * Wst list * Wst list * Para list * Cbs list * Prog list * Prog list> =
        Decode.map8 (fun a b c d e f g h -> (a, b, c, d, e, f, g, h))
            (Decode.field "capturedAt" Decode.string)
            (sourceOf wstEvents "wst") (sourceOf wstEvents "wst_l1") (sourceOf wstEvents "wst_l2")
            (sourceOf paramountEvents "paramount") (sourceOf cbsEvents "cbs")
            (sourceOf programmes "roku") (sourceOf programmes "pluto")
    match Decode.fromString whole json with
    | Error _ -> empty
    | Ok(captured, w, w1, w2, para, cbs, roku, pluto) ->
        match DateTimeOffset.TryParse captured with
        | true, at when (now - at).TotalHours <= MAX_AGE_HOURS && (at - now).TotalHours <= 1.0 ->
            let wstChannels (services: string list) =
                [ if List.contains "CBS Sports Network" services then yield CBSSN
                  if List.contains "Paramount+" services then yield PARAMOUNT ]
            [ for e in w @ w1 @ w2 do
                  for c in wstChannels e.Services do
                      match listing e.Fx e.Day c None with Some l -> yield l | None -> ()
              for e in para do
                  match listing e.Fx e.Day PARAMOUNT None with Some l -> yield l | None -> ()
              for e in cbs do
                  if (match e.Tv with Some t -> t.Trim() <> "" | None -> false) then
                      match listing e.Fx e.Day PARAMOUNT None with Some l -> yield l | None -> ()
              for e in roku @ pluto do
                  if isMatchSlot e.Minutes then
                      match listing e.Fx e.Day GOLAZO e.Competition with Some l -> yield l | None -> () ]
        | _ -> empty

// ── applying it ────────────────────────────────────────────────────────

/// The leagues this applies to; any other sport is untouched.
let appliesTo (sport: Sport) : bool =
    match sport with
    | Sport.EFLChampionship | Sport.EFLLeagueOne | Sport.EFLLeagueTwo | Sport.EFLCup | Sport.EFLTrophy -> true
    | _ -> false

let private order = [ CBSSN; PARAMOUNT; GOLAZO ]

/// The outlets the overlay lists for a game: the same fixture (canonical home and away, home first) on its day or the day either side (a listing's day is ET or UTC-derived).
/// `Game.StartTime` is read for the DAY only. Ordered CBSSN, Paramount+, Golazo; none when no source lists it.
let channelsFor (overlay: Overlay) (g: Game) : string list =
    if not (appliesTo g.Sport) then []
    else
        match g.StartTime |> Option.map FieldDay.at |> Option.orElse g.Day with
        | None -> []
        | Some day ->
            let near = [ FieldDay.shift -1 day; day; FieldDay.shift 1 day ]
            let home, away = canonicalClub g.Home, canonicalClub g.Away
            let found =
                overlay
                |> List.filter (fun l -> l.Home = home && l.Away = away && List.contains l.Day near)
                |> List.map (fun l -> l.Channel)
            order |> List.filter (fun c -> List.contains c found)

/// The game with the overlay's outlets added to its `Streams`, after what the relay already served (nothing the relay named is dropped; an outlet already there is not repeated).
let withStreams (overlay: Overlay) (g: Game) : Game =
    match channelsFor overlay g with
    | [] -> g
    | added ->
        let existing =
            match g.Streams with
            | Some s -> s.Split(',') |> Array.map (fun x -> x.Trim()) |> Array.filter (fun x -> x <> "") |> List.ofArray
            | None -> []
        let merged = existing @ (added |> List.filter (fun a -> not (List.contains a existing)))
        { g with Streams = Some(String.concat ", " merged) }

/// How many Roku and Pluto rows in a snapshot carry both teams, and how many of those `decode` leaves out for not being a match slot (a highlight show). The same `programmes` reader and
/// the same `isMatchSlot` the decoder uses; not age-gated, because it describes the snapshot's rows, not whether the snapshot is believed. A snapshot that cannot be read counts as (0, 0).
let slotCounts (json: string) : int * int =
    let rows : Decoder<Prog list * Prog list> =
        Decode.map2 (fun a b -> (a, b)) (sourceOf programmes "roku") (sourceOf programmes "pluto")
    match Decode.fromString rows json with
    | Ok(roku, pluto) ->
        let teamed =
            roku @ pluto
            |> List.filter (fun e -> match e.Fx.H, e.Fx.A with Some h, Some a -> h.Trim() <> "" && a.Trim() <> "" | _ -> false)
        (List.length teamed, teamed |> List.filter (fun e -> not (isMatchSlot e.Minutes)) |> List.length)
    | Error _ -> (0, 0)
