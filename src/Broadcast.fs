module Broadcast

open System
open Browser
open Desk

// Broadcast routing, Watch deep-links, and "Watch Free Tonight" arbitrage.
//
// Ported and upgraded from jubilant-bassoon's Pipeline B (`resolveGameBroadcast`,
// `buildArbitrageReport`, `SR`, `SERVICE_COST`). Instead of stringly-typed keys
// and mutable globals, every known service is a closed discriminated union so
// FS0025 guarantees exhaustive metadata, URLs, and bundle coverage.

/// Known national broadcast, streaming, and vMVPD services.
type Service =
    // Free over-the-air / free national streaming (no subscription required)
    | ABC
    | CBS
    | NBC
    | FOX
    | CW
    | Tubi
    | Fandango
    /// CBS Sports Golazo: the free streaming channel (Roku, Pluto) that carries some EFL matches. Filed with the free services like Tubi and Fandango (`IsFreeOTA` is the registry's "no subscription" flag, the convention those two set).
    | Golazo
    // Standalone streaming subscriptions
    | Peacock
    | ParamountPlus
    | AppleTV
    | PrimeVideo
    | ESPNPlus
    | Max
    | Netflix
    | DisneyPlus
    | MLBTV
    | NBALeaguePass
    | DAZN
    // Linear national cable channels
    | ESPN
    | FS1
    | TNT
    | TBS
    | USANet
    | NBCSN
    | CBSSN
    | NFLNet
    | NBATV
    | NHLNet
    | MLBNet
    // vMVPD bundles (selectable in "My Services")
    | YouTubeTV
    | Sling
    | HuluLive
    | Fubo

type ServiceInfo =
    { Key: string
      Label: string
      WatchUrl: string
      IsFreeOTA: bool
      MonthlyUsd: float option
      Selectable: bool }

let serviceInfo (svc: Service) : ServiceInfo =
    match svc with
    | ABC -> { Key = "abc"; Label = "ABC"; WatchUrl = "https://abc.com/sports"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | CBS -> { Key = "cbs"; Label = "CBS"; WatchUrl = "https://www.cbssports.com/live"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | NBC -> { Key = "nbc"; Label = "NBC"; WatchUrl = "https://www.nbc.com/sports"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | FOX -> { Key = "fox"; Label = "FOX"; WatchUrl = "https://www.foxsports.com"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | CW -> { Key = "cw"; Label = "The CW"; WatchUrl = "https://www.cwtv.com/sports/"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | Tubi -> { Key = "tubi"; Label = "Tubi"; WatchUrl = "https://tubitv.com/live"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | Fandango -> { Key = "fandango"; Label = "Fandango"; WatchUrl = "https://www.fandango.com/"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | Golazo -> { Key = "golazo"; Label = "CBS Sports Golazo"; WatchUrl = "https://www.cbs.com/live-tv/stream/golazo/"; IsFreeOTA = true; MonthlyUsd = None; Selectable = false }
    | Peacock -> { Key = "peacock"; Label = "Peacock"; WatchUrl = "https://www.peacocktv.com/sports"; IsFreeOTA = false; MonthlyUsd = Some 7.99; Selectable = true }
    | ParamountPlus -> { Key = "paramount"; Label = "Paramount+"; WatchUrl = "https://www.paramountplus.com/live-tv/"; IsFreeOTA = false; MonthlyUsd = Some 7.99; Selectable = true }
    | AppleTV -> { Key = "appletv"; Label = "Apple TV+"; WatchUrl = "https://tv.apple.com/channel/tvs.sbd.4000"; IsFreeOTA = false; MonthlyUsd = Some 9.99; Selectable = true }
    | PrimeVideo -> { Key = "prime"; Label = "Prime Video"; WatchUrl = "https://www.amazon.com/gp/video/storefront/sports"; IsFreeOTA = false; MonthlyUsd = Some 14.99; Selectable = true }
    | ESPNPlus -> { Key = "espnplus"; Label = "ESPN+"; WatchUrl = "https://plus.espn.com/"; IsFreeOTA = false; MonthlyUsd = Some 11.99; Selectable = true }
    | Max -> { Key = "max"; Label = "Max"; WatchUrl = "https://www.hbomax.com/sports"; IsFreeOTA = false; MonthlyUsd = Some 9.99; Selectable = true }
    | Netflix -> { Key = "netflix"; Label = "Netflix"; WatchUrl = "https://www.netflix.com/browse/genre/81545700"; IsFreeOTA = false; MonthlyUsd = Some 7.99; Selectable = true }
    | DisneyPlus -> { Key = "disney"; Label = "Disney+"; WatchUrl = "https://www.disneyplus.com/"; IsFreeOTA = false; MonthlyUsd = Some 9.99; Selectable = true }
    | MLBTV -> { Key = "mlbtv"; Label = "MLB.TV"; WatchUrl = "https://plus.espn.com/mlb"; IsFreeOTA = false; MonthlyUsd = Some 24.99; Selectable = true }
    | NBALeaguePass -> { Key = "nbalp"; Label = "NBA League Pass"; WatchUrl = "https://www.nba.com/watch/league-pass-stream"; IsFreeOTA = false; MonthlyUsd = Some 16.99; Selectable = true }
    | DAZN -> { Key = "dazn"; Label = "DAZN"; WatchUrl = "https://www.dazn.com/"; IsFreeOTA = false; MonthlyUsd = Some 19.99; Selectable = true }
    | ESPN -> { Key = "espn"; Label = "ESPN"; WatchUrl = "https://www.espn.com/watch/"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | FS1 -> { Key = "fs1"; Label = "FS1"; WatchUrl = "https://www.foxsports.com/live"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | TNT -> { Key = "tnt"; Label = "TNT"; WatchUrl = "https://www.tntdrama.com/watchtnt"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | TBS -> { Key = "tbs"; Label = "TBS"; WatchUrl = "https://www.tbs.com/watchtbs"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | USANet -> { Key = "usa"; Label = "USA Network"; WatchUrl = "https://www.usanetwork.com/live"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | NBCSN -> { Key = "nbcsn"; Label = "NBCSN"; WatchUrl = "https://www.nbcsports.com/live"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | CBSSN -> { Key = "cbssn"; Label = "CBS Sports Net"; WatchUrl = "https://www.cbssports.com/cbs-sports-network/"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | NFLNet -> { Key = "nfln"; Label = "NFL Network"; WatchUrl = "https://www.nfl.com/network/watch/nfl-network-live"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | NBATV -> { Key = "nbatv"; Label = "NBA TV"; WatchUrl = "https://www.nba.com/watch/nba-tv"; IsFreeOTA = false; MonthlyUsd = Some 14.99; Selectable = false }
    | NHLNet -> { Key = "nhlnet"; Label = "NHL Network"; WatchUrl = "https://www.nhl.com/info/nhl-network"; IsFreeOTA = false; MonthlyUsd = None; Selectable = false }
    | MLBNet -> { Key = "mlbn"; Label = "MLB Network"; WatchUrl = "https://www.mlb.com/network"; IsFreeOTA = false; MonthlyUsd = Some 5.99; Selectable = false }
    | YouTubeTV -> { Key = "youtubetv"; Label = "YouTube TV"; WatchUrl = "https://tv.youtube.com/"; IsFreeOTA = false; MonthlyUsd = Some 72.99; Selectable = true }
    | Sling -> { Key = "sling"; Label = "Sling TV"; WatchUrl = "https://watch.sling.com/"; IsFreeOTA = false; MonthlyUsd = Some 40.99; Selectable = true }
    | HuluLive -> { Key = "hulu"; Label = "Hulu + Live TV"; WatchUrl = "https://www.hulu.com/live-tv"; IsFreeOTA = false; MonthlyUsd = Some 82.99; Selectable = true }
    | Fubo -> { Key = "fubo"; Label = "FuboTV"; WatchUrl = "https://www.fubo.tv/live-tv"; IsFreeOTA = false; MonthlyUsd = Some 82.99; Selectable = true }

/// User-selectable subscription services shown in "My Services".
let allSelectableServices : Service list =
    [ Peacock; ParamountPlus; AppleTV; PrimeVideo; ESPNPlus; Max; Netflix; DisneyPlus
      MLBTV; NBALeaguePass; DAZN; Sling; YouTubeTV; Fubo; HuluLive ]

let private serviceByKey : Map<string, Service> =
    allSelectableServices
    |> List.map (fun s -> (serviceInfo s).Key, s)
    |> Map.ofList

/// Does holding `held` grant live access to `needed`?
/// Exact verified carriage rules (no NBCSN-on-NBC-OTA conflation, no Peacock-on-USA-Net).
let bundleCovers (held: Service) (needed: Service) : bool =
    if held = needed then true
    else
        match held, needed with
        // Streaming simulcasts
        | Peacock, NBC -> true
        | Peacock, NBCSN -> true
        | ParamountPlus, CBS -> true
        | Max, TNT | Max, TBS -> true
        // vMVPD channel lineups
        | YouTubeTV, (ABC | CBS | NBC | FOX | CW | ESPN | FS1 | TNT | TBS | USANet | NBCSN | CBSSN | NFLNet | NBATV) -> true
        | Sling, (ESPN | FS1 | TNT | TBS | USANet) -> true
        | HuluLive, (ABC | CBS | NBC | FOX | ESPN | FS1 | TNT | TBS | USANet | CBSSN | NFLNet | MLBNet) -> true
        | Fubo, (ABC | CBS | NBC | FOX | ESPN | FS1 | USANet | CBSSN | NFLNet | NHLNet) -> true
        | _ -> false

/// One parsed outlet from the relay's comma-separated `streams` column.
type Outlet =
    | Known of service: Service * raw: string
    | Regional of raw: string
    | Unmapped of raw: string

/// Exact-match outlet registry (FIELD Rule 50: no substring heuristics).
let private exactServiceOutlets : Map<string, Service> =
    Map.ofList
        [ "ABC", ABC
          "CBS", CBS
          "NBC", NBC
          "FOX", FOX
          "Fox", FOX
          "CW", CW
          "Tubi", Tubi
          "Fandango", Fandango
          "CBS Sports Golazo", Golazo
          "Golazo", Golazo
          "Peacock", Peacock
          "Paramount+", ParamountPlus
          "Apple TV+", AppleTV
          "Apple TV", AppleTV
          "Prime Video", PrimeVideo
          "ESPN+", ESPNPlus
          "Max", Max
          "Netflix", Netflix
          "Disney+", DisneyPlus
          "MLB.TV", MLBTV
          "NBA League Pass", NBALeaguePass
          "ESPN", ESPN
          "ESPN2", ESPN
          "ESPNU", ESPN
          "ESPN Deportes", ESPN
          "FS1", FS1
          "FOX Deportes", FS1
          "TNT", TNT
          "truTV", TNT
          "TBS", TBS
          "USA Net", USANet
          "Universo", USANet
          "NBCSN", NBCSN
          "CBSSN", CBSSN
          "CBS Sports Network", CBSSN
          "NFL Net", NFLNet
          "NBA TV", NBATV
          "NHL Net", NHLNet
          "MLB Network", MLBNet
          "Hulu", HuluLive ]

/// Known regional / team-owned / conference outlets (aligned with Scout.fs).
let private regionalOutlets : Set<string> =
    Set.ofList
        [ "YES"; "NESN"; "MASN"; "SNY"; "MSG"; "MSG2"; "MSGB"; "MSGSN"; "CHSN"; "CHSN+"
          "BravesVision"; "CLEGuardians.TV"; "Marquee"; "SportsNet"; "Bally"; "FanDuel Sports"
          "BTN"; "SEC Network"; "ACC Network"; "MW+"
          "DAZN (YES)"; "DAZN MEM"; "DAZN MIN"; "DAZN CLE"; "DAZN IND"; "DAZN SAS"
          "Prime Video (Local)"; "Altitude Sports"; "Altitude 2 Sports"; "ALT2/KTVD"
          "MNMT"; "MNMT2"; "NBC Sports Phil"; "NBC Sports Phil +"; "NBC Sports BA"
          "GCSEN"; "DSN"; "The Spot - MTN"; "Scripps Sports"
          "KFAA-TV"; "KTVD-TV (My20)"; "KCOP"; "KONG"; "Utah 16"
          "Pelicans.com"; "MavsTV"; "CARNHL"; "MINNHL"; "CBJNHL"; "Blues App"
          "BN+"; "Mammoth+"; "ABTV"; "KUNP 16"; "BlazerVision"
          "Suns Live"; "Arizona's Family 3TV"; "Arizona's Family CBS5"
          "MyMi"; "Bucks App"; "KJZZ-TV"; "Jazz+"; "Spectrum Sports Net"; "Spectrum Sports Net +"
          "KSBI"; "Thunder App"; "ClipperVision"; "KHN"; "Fox 11 Plus"
          "KTLA"; "KTTV"; "KSTP"; "KING 5"; "KDFW 4"; "KDFI"; "WWHO"; "KUSA-TV (9NEWS)"
          "beIn Sports"; "Tele"; "CNBC"; "E!"; "SYFY" ]

let parseOutlet (raw: string) : Outlet =
    let s = raw.Trim()
    match Map.tryFind s exactServiceOutlets with
    | Some svc -> Known(svc, s)
    | None ->
        if Set.contains s regionalOutlets then Regional s
        else Unmapped s

let parseStreams (streams: string option) : Outlet list =
    match streams with
    | None -> []
    | Some raw ->
        raw.Split(',')
        |> Array.map (fun s -> s.Trim())
        |> Array.filter (fun s -> s <> "")
        |> Array.map parseOutlet
        |> Array.toList

type Access =
    | FreeOTA of Service
    | CoveredBy of userService: Service * outlet: Service
    | RequiresAddOn of Service
    | RegionalOnly of string
    | UnmappedOnly of string
    | NoBroadcast

type WatchTarget =
    { Label: string
      Url: string option
      IsFreeOTA: bool
      Access: Access
      Outlets: string list }

let private outletRaw = function
    | Known(_, r) | Regional r | Unmapped r -> r

/// Resolves the best watch option for a game given the viewer's subscriptions.
/// Priority: (1) Free OTA / free stream, (2) a service the viewer already has,
/// (3) cheapest known paid service, (4) regional RSN, (5) unmapped outlet.
let resolveGame (userServices: Set<Service>) (game: Game) : WatchTarget =
    let outlets = parseStreams game.Streams
    let rawNames = outlets |> List.map outletRaw
    if List.isEmpty outlets then
        { Label = ""; Url = None; IsFreeOTA = false; Access = NoBroadcast; Outlets = [] }
    else
        let knowns =
            outlets
            |> List.choose (function Known(svc, _) -> Some svc | _ -> None)
        // Pass 1: Free OTA / free national stream
        match knowns |> List.tryFind (fun s -> (serviceInfo s).IsFreeOTA) with
        | Some freeSvc ->
            let info = serviceInfo freeSvc
            { Label = info.Label; Url = Some info.WatchUrl; IsFreeOTA = true; Access = FreeOTA freeSvc; Outlets = rawNames }
        | None ->
            // Pass 2: Covered by a service the viewer already subscribes to
            let covered =
                knowns
                |> List.tryPick (fun needed ->
                    userServices
                    |> Set.toList
                    |> List.tryFind (fun held -> bundleCovers held needed)
                    |> Option.map (fun held -> held, needed))
            match covered with
            | Some(held, needed) ->
                let heldInfo = serviceInfo held
                let neededInfo = serviceInfo needed
                let label =
                    if held = needed then neededInfo.Label
                    else sprintf "%s via %s" neededInfo.Label heldInfo.Label
                { Label = label; Url = Some heldInfo.WatchUrl; IsFreeOTA = false; Access = CoveredBy(held, needed); Outlets = rawNames }
            | None ->
                // Pass 3: Cheapest known standalone/national service
                match knowns with
                | _ :: _ ->
                    let best =
                        knowns
                        |> List.sortBy (fun s ->
                            match (serviceInfo s).MonthlyUsd with
                            | Some usd -> (0, usd)
                            | None -> (1, 999.0))
                        |> List.head
                    let info = serviceInfo best
                    { Label = info.Label; Url = Some info.WatchUrl; IsFreeOTA = false; Access = RequiresAddOn best; Outlets = rawNames }
                | [] ->
                    // Pass 4: Regional only
                    match outlets |> List.tryPick (function Regional r -> Some r | _ -> None) with
                    | Some r -> { Label = r; Url = None; IsFreeOTA = false; Access = RegionalOnly r; Outlets = rawNames }
                    | None ->
                        // Pass 5: Unmapped only
                        let u = rawNames |> List.head
                        { Label = u; Url = None; IsFreeOTA = false; Access = UnmappedOnly u; Outlets = rawNames }

type ServiceRecommendation =
    { Service: Service
      Label: string
      MonthlyUsd: float
      GamesCovered: int
      Url: string }

type ArbitrageReport =
    { FreeGames: (Game * WatchTarget) list
      CoveredGames: (Game * WatchTarget) list
      MissedGames: (Game * WatchTarget) list
      RegionalGames: (Game * WatchTarget) list
      UnmappedGames: (Game * WatchTarget) list
      BestServiceToAdd: ServiceRecommendation option
      TotalWithBroadcast: int }

/// Computes tonight's "Watch Free Tonight" + "Best Service to Add" arbitrage report.
let arbitrageReport (userServices: Set<Service>) (games: Game list) : ArbitrageReport =
    let resolved =
        games
        |> List.map (fun g -> g, resolveGame userServices g)
        |> List.filter (fun (_, t) -> t.Access <> NoBroadcast)

    let freeGames = resolved |> List.filter (fun (_, t) -> match t.Access with FreeOTA _ -> true | _ -> false)
    let coveredGames = resolved |> List.filter (fun (_, t) -> match t.Access with CoveredBy _ -> true | _ -> false)
    let missedGames = resolved |> List.filter (fun (_, t) -> match t.Access with RequiresAddOn _ -> true | _ -> false)
    let regionalGames = resolved |> List.filter (fun (_, t) -> match t.Access with RegionalOnly _ -> true | _ -> false)
    let unmappedGames = resolved |> List.filter (fun (_, t) -> match t.Access with UnmappedOnly _ -> true | _ -> false)

    let bestAdd =
        if List.isEmpty missedGames then None
        else
            let missedOutlets =
                missedGames
                |> List.map (fun (g, _) ->
                    parseStreams g.Streams
                    |> List.choose (function Known(svc, _) -> Some svc | _ -> None))
            allSelectableServices
            |> List.filter (fun s -> not (Set.contains s userServices))
            |> List.choose (fun candidate ->
                let info = serviceInfo candidate
                match info.MonthlyUsd with
                | Some usd when usd > 0.0 ->
                    let count =
                        missedOutlets
                        |> List.filter (fun svcs -> svcs |> List.exists (fun needed -> bundleCovers candidate needed))
                        |> List.length
                    if count > 0 then
                        Some
                            { Service = candidate
                              Label = info.Label
                              MonthlyUsd = usd
                              GamesCovered = count
                              Url = info.WatchUrl }
                    else None
                | _ -> None)
            |> List.sortByDescending (fun r -> (float r.GamesCovered / r.MonthlyUsd, r.GamesCovered, -r.MonthlyUsd))
            |> List.tryHead

    { FreeGames = freeGames
      CoveredGames = coveredGames
      MissedGames = missedGames
      RegionalGames = regionalGames
      UnmappedGames = unmappedGames
      BestServiceToAdd = bestAdd
      TotalWithBroadcast = List.length resolved }

// ---------------------------------------------------------------------------
// Safe localStorage persistence (same flat encoding pattern as Pickem.fs)
// ---------------------------------------------------------------------------

let private storageKey = "ft_services_v1"

let parseStoredServices (raw: string) : Set<Service> =
    if String.IsNullOrEmpty raw then Set.empty
    else
        raw.Split(';')
        |> Array.choose (fun tok -> Map.tryFind (tok.Trim()) serviceByKey)
        |> Set.ofArray

let encodeStoredServices (services: Set<Service>) : string =
    services
    |> Set.toList
    |> List.map (fun s -> (serviceInfo s).Key)
    |> List.sort
    |> String.concat ";"

let tryLoadServices () : Result<Set<Service>, string> =
    try
        match window.localStorage.getItem storageKey with
        | null -> Ok Set.empty
        | raw -> Ok(parseStoredServices raw)
    with e ->
        Error e.Message

let trySaveServices (services: Set<Service>) : Result<unit, string> =
    try
        window.localStorage.setItem (storageKey, encodeStoredServices services)
        Ok()
    with e ->
        Error e.Message
