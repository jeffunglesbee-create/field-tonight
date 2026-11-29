module CanonicalFeed

open System
open FieldDay
open Desk
open LiveScore

/// Upstream feed identity, named explicitly so every unrecognized status word
/// or join outcome carries its exact provenance.
type FeedSource =
    | EspnV2 of sportKey: string
    | NhleV2
    | AflwV2
    | BsdTennis
    | BsdSoccer

let feedSourceName (src: FeedSource) : string =
    match src with
    | EspnV2 key -> sprintf "ESPN /v2/games (%s)" key
    | NhleV2 -> "NHLE /v2/games (nhl)"
    | AflwV2 -> "AFLW /v2/games (aflw)"
    | BsdTennis -> "BSD tennis"
    | BsdSoccer -> "BSD soccer"

type BreakKind =
    | Halftime
    | Intermission
    | WeatherDelay
    | Suspended

type FinishKind =
    | Regulation
    | ExtraTime
    | Penalties
    | Retired
    | Walkover

/// Single closed-world match phase algebra.
/// Every upstream vendor adapter translates raw wire strings into this union.
/// `FS0025` (warnings-as-errors) guarantees every consumer handles every case;
/// any unseen wire word lands in `Unrecognized`, never coerced to live or not-live.
type MatchPhase =
    | Pre
    | InPlay of clock: string option
    | Break of BreakKind
    | Finished of FinishKind
    | Postponed
    | Cancelled
    | Unrecognized of source: FeedSource * rawWord: string

/// Pure adapter: translate `/v2/games` state + halftone flag + clock into `MatchPhase`.
let phaseOfV2 (source: FeedSource) (rawState: string) (isHalftime: bool) (clock: string option) : MatchPhase =
    match rawState with
    | "pre" -> Pre
    | "live" ->
        if isHalftime then Break Halftime
        else InPlay clock
    | "final"
    | "post" -> Finished Regulation
    | "delayed" -> Break WeatherDelay
    | "suspended" -> Break Suspended
    | "postponed" -> Postponed
    | "cancelled"
    | "canceled" -> Cancelled
    | other -> Unrecognized(source, other)

/// Pure adapter: translate BSD tennis status into `MatchPhase`.
let phaseOfBsdTennis (rawStatus: string) : MatchPhase =
    match rawStatus with
    | "live" -> InPlay None
    | "finished" -> Finished Regulation
    | "notstarted" -> Pre
    | "retired" -> Finished Retired
    | "walkover" -> Finished Walkover
    | "postponed" -> Postponed
    | "cancelled"
    | "canceled" -> Cancelled
    | other -> Unrecognized(BsdTennis, other)

/// Pure adapter: translate BSD soccer status into `MatchPhase`.
let phaseOfBsdSoccer (rawStatus: string) (period: string option) : MatchPhase =
    match rawStatus with
    | "inprogress" ->
        match period with
        | Some "halftime" -> Break Halftime
        | _ -> InPlay None
    | "finished" -> Finished Regulation
    | "notstarted" -> Pre
    | "postponed" -> Postponed
    | "cancelled"
    | "canceled" -> Cancelled
    | "interrupted"
    | "suspended" -> Break Suspended
    | other -> Unrecognized(BsdSoccer, other)

/// Project a canonical `MatchPhase` + optional scores into `LiveScore.LiveReading`.
let toLiveReading (sport: Sport) (phase: MatchPhase) (homeScore: int option) (awayScore: int option) : LiveReading =
    match phase with
    | Pre -> NoReading
    | InPlay clock ->
        match homeScore, awayScore with
        | Some h, Some a -> LiveNow(h, a, clock)
        | _ -> LiveUnavailable "the feed says live and carries no score"
    | Break Halftime ->
        match homeScore, awayScore with
        | Some h, Some a -> HalfTime(h, a)
        | _ -> LiveUnavailable "the feed says halftime and carries no score"
    | Break Intermission ->
        match homeScore, awayScore with
        | Some h, Some a -> LiveNow(h, a, Some "Intermission")
        | _ -> LiveUnavailable "the feed says intermission and carries no score"
    | Break WeatherDelay ->
        match homeScore, awayScore with
        | Some h, Some a -> LiveNow(h, a, Some "Delayed")
        | _ -> LiveUnavailable "the game is delayed"
    | Break Suspended ->
        match homeScore, awayScore with
        | Some h, Some a -> LiveStopped(h, a)
        | _ -> LiveUnavailable "the game is suspended"
    | Finished _ ->
        match homeScore, awayScore with
        | Some h, Some a -> if (sportMeta sport).IsSoccer then FullTime(h, a) else GameOver(h, a)
        | _ -> LiveUnavailable "the feed says final and carries no score"
    | Postponed -> LiveUnavailable "the feed says postponed"
    | Cancelled -> LiveUnavailable "the feed says cancelled"
    | Unrecognized(_, rawWord) -> LiveUnavailable(sprintf "the feed says %s, a state this page does not read" rawWord)

/// Collect all unrecognized `(source, rawWord)` pairs from a sequence of phases
/// so diagnostic surfaces and CI probes surface upstream vocabulary drift immediately.
let unrecognizedWords (phases: MatchPhase list) : (FeedSource * string) list =
    phases
    |> List.choose (function
        | Unrecognized(src, word) -> Some(src, word)
        | Pre | InPlay _ | Break _ | Finished _ | Postponed | Cancelled -> None)
    |> List.distinct

// ── Typed join identity & canonical club normalization ───────────────────────

type CanonicalClub = private CanonicalClub of string

let private clubAliases : Map<string, string> =
    Map.ofList
        [ ("man utd", "manchester united")
          ("man united", "manchester united")
          ("man city", "manchester city")
          ("wolves", "wolverhampton wanderers")
          ("spurs", "tottenham hotspur")
          ("psg", "paris saint germain")
          ("lafc", "los angeles")
          ("nycfc", "new york city")
          ("nyc", "new york city")
          ("inter miami", "inter miami")
          ("nottm forest", "nottingham forest")
          ("brighton", "brighton hove albion") ]

[<Fable.Core.Emit("$0.normalize('NFD').replace(/[\\u0300-\\u036f]/g, '')")>]
let private stripAccents (s: string) : string = Fable.Core.Util.jsNative

let private droppedSuffixes = set [ "fc"; "sc"; "afc"; "cf"; "ac"; "bc"; "fk"; "sk"; "sv" ]

/// Normalize a vendor club name into a canonical comparable token.
let canonicalClub (raw: string) : CanonicalClub =
    let cleaned =
        stripAccents raw
        |> fun s -> s.ToLowerInvariant()
        |> Seq.map (fun c -> if Char.IsLetterOrDigit c then c else ' ')
        |> Seq.toArray
        |> String
    let tokens =
        cleaned.Split([| ' ' |], StringSplitOptions.RemoveEmptyEntries)
        |> Array.filter (fun t -> not (Set.contains t droppedSuffixes))
    let joined = String.concat " " tokens
    let resolved = Map.tryFind joined clubAliases |> Option.defaultValue joined
    CanonicalClub resolved

let canonicalClubValue (CanonicalClub s) : string = s

/// Ranked join identity for matching a feed entry to a scoreboard card.
type MatchKey =
    | EspnId of string
    | ClubPair of FieldDay * CanonicalClub * CanonicalClub

/// Explicit join provenance: weak club-pair joins are distinguishable from exact ID joins.
type JoinOutcome<'T> =
    | JoinedById of 'T
    | JoinedByClubPair of 'T
    | Ambiguous of count: int
    | Unmatched of why: string

/// Join a card against candidate feed entries with explicit provenance.
let joinCard
    (espnIdOf: 'T -> string option)
    (namesOf: 'T -> (string * string) option)
    (card: Game)
    (candidates: 'T list)
    : JoinOutcome<'T> =
    match card.EspnEventId with
    | Some id ->
        match candidates |> List.tryFind (fun c -> espnIdOf c = Some id) with
        | Some hit -> JoinedById hit
        | None -> Unmatched "the feed has no game for this card"
    | None ->
        let wantHome = canonicalClub card.Home
        let wantAway = canonicalClub card.Away
        let matches =
            candidates
            |> List.filter (fun c ->
                (espnIdOf c).IsNone
                && (match namesOf c with
                    | Some(h, a) ->
                        (canonicalClub h = wantHome && canonicalClub a = wantAway)
                        || (sameTeam card.Home h && sameTeam card.Away a)
                    | None -> false))
        match matches with
        | [ single ] -> JoinedByClubPair single
        | many when many.Length > 1 -> Ambiguous many.Length
        | _ -> Unmatched "the card carries no ESPN event id to join the feed on"
