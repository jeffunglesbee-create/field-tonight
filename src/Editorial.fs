module Editorial

open System
open Desk
open Attention

// Deterministic editorial companions: "The Skim", "Stay Up" signal, and
// cup/playoff round & two-legged aggregate badges.
//
// Ported and upgraded from jubilant-bassoon (`buildTheSkim`, `buildStayUpSignal`,
// `buildRoundBadge`) into pure, ADR-002-clean F# with ZERO client-side LLM calls
// and ZERO composite drama/watch-value scores.

type SkimUrgency =
    | High
    | Moderate
    | Quiet

type SkimReport =
    { Text: string
      Urgency: SkimUrgency
      TotalGames: int
      SportCount: int
      FreeOtaCount: int
      LiveCount: int
      PlayoffCount: int }

type StayUpVerdict =
    | StayUpYes
    | StayUpMaybe
    | StayUpNo

type StayUpSignal =
    { Verdict: StayUpVerdict
      VerdictLabel: string
      Reason: string }

let private isPlayoffOrCup (g: Game) : bool =
    let hay = (g.League + " " + defaultArg g.Note "").ToLowerInvariant()
    hay.Contains "playoff"
    || hay.Contains "final"
    || hay.Contains "semifinal"
    || hay.Contains "quarterfinal"
    || hay.Contains "wild card"
    || hay.Contains "1st leg"
    || hay.Contains "2nd leg"
    || hay.Contains "elimination"

let private plural (n: int) (one: string) (many: string) =
    if n = 1 then sprintf "1 %s" one else sprintf "%d %s" n many

/// Deterministic one-line summary of the viewed slate ("The Skim").
let buildSkim (games: Game list) (liveCount: int) : SkimReport =
    let total = List.length games
    if total = 0 then
        { Text = "No games on the schedule for this date."
          Urgency = Quiet
          TotalGames = 0
          SportCount = 0
          FreeOtaCount = 0
          LiveCount = 0
          PlayoffCount = 0 }
    else
        let sports = games |> List.map (fun g -> (sportMeta g.Sport).Label) |> List.distinct
        let sportCount = List.length sports
        let freeOtaCount =
            games
            |> List.filter (fun g -> (Broadcast.resolveGame Set.empty g).IsFreeOTA)
            |> List.length
        let playoffCount = games |> List.filter isPlayoffOrCup |> List.length

        let parts =
            [ if playoffCount > 0 then
                  sprintf "%s with playoff/cup stakes" (plural playoffCount "game" "games")
              if sportCount = 1 then
                  sprintf "%s slate — %s" sports.Head (plural total "game" "games")
              else
                  sprintf "%s across %d sports" (plural total "game" "games") sportCount
              if freeOtaCount > 0 then
                  sprintf "%d free OTA" freeOtaCount
              if liveCount > 0 then
                  sprintf "%d live now" liveCount ]

        let urgency =
            if playoffCount > 0 || liveCount >= 3 then High
            elif liveCount > 0 || total >= 6 then Moderate
            else Quiet

        { Text = String.concat " · " parts
          Urgency = urgency
          TotalGames = total
          SportCount = sportCount
          FreeOtaCount = freeOtaCount
          LiveCount = liveCount
          PlayoffCount = playoffCount }

let private hasCoinFlipMarket (g: Game) : bool =
    match Scout.gateCoinFlip g with
    | { Answer = Scout.Qualifies _ } -> true
    | _ -> false

let private formatMatchup (g: Game) : string =
    match matchupParts g.Sport g.Home g.Away with
    | SingleLine text -> text
    | TwoSides(first, sep, second) -> first + sep + second

// ET HOUR BOUNDARIES, ONE SOURCE (owner ruling 2026-11-30, `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` 3e).
// They were literals in two places that meant the same evening: `Scoreboard.timeWindowOf` (the `By Window` buckets) and the Stay Up gate below. Hour-granular:
// the prototype's "9:30 PM ET" is not representable here and is not adopted. The Stay Up upper bound (4 AM) is not a window boundary and stays a literal.

/// First hour of "Early Evening" (5 PM ET); the Afternoon bucket ends here.
let [<Literal>] EARLY_EVENING_ET_HOUR = 17
/// First hour of Prime Time (7 PM ET), and the hour the Stay Up gate opens.
let [<Literal>] PRIME_START_ET_HOUR = 19
/// First hour of the Night Owl / Late Night bucket (9 PM ET).
let [<Literal>] NIGHT_OWL_ET_HOUR = 21

/// Evening/late-night "Stay Up" signal (`etHour >= PRIME_START_ET_HOUR || etHour < 4`).
/// Pure function of `nowUtc` and `etHour` (America/New_York hour 0..23) so it
/// is 100% testable at fixed instants. Driven strictly by named binary
/// conditions (`Attention.conditionsFor`) and coin-flip market shape — zero
/// composite watch-value scores.
let buildStayUpSignal (nowUtc: DateTimeOffset) (etHour: int) (snaps: LiveSnapshot list) : StayUpSignal option =
    if etHour < PRIME_START_ET_HOUR && etHour >= 4 then None
    elif List.isEmpty snaps then
        Some { Verdict = StayUpNo; VerdictLabel = "NO"; Reason = "Nothing left tonight." }
    else
        let remaining =
            snaps
            |> List.filter (fun s ->
                match s.State with
                | InProgress _ | Scheduled -> true
                | Final _ -> false)
        if List.isEmpty remaining then
            Some { Verdict = StayUpNo; VerdictLabel = "NO"; Reason = "All games are final. Get some sleep." }
        else
            // Check active FIRE named conditions first
            let fireGame =
                remaining
                |> List.tryPick (fun s ->
                    match Attention.conditionsFor s with
                    | [] -> None
                    | conds -> Some(s.Game, conds))
            match fireGame with
            | Some(g, conds) ->
                let labels = conds |> List.map Attention.conditionLabel |> String.concat " · "
                Some
                    { Verdict = StayUpYes
                      VerdictLabel = "YES"
                      Reason = sprintf "%s — %s." labels (formatMatchup g) }
            | None ->
                // Check coin-flip market among remaining games (live or tipping within 3h)
                let coinFlipRemaining =
                    remaining
                    |> List.filter (fun s ->
                        hasCoinFlipMarket s.Game
                        && (match s.State, s.Game.StartTime with
                            | InProgress _, _ -> true
                            | Scheduled, Some st -> (st - nowUtc).TotalHours <= 3.0
                            | _ -> true))
                match coinFlipRemaining with
                | top :: _ ->
                    Some
                        { Verdict = StayUpYes
                          VerdictLabel = "YES"
                          Reason = sprintf "Coin-flip market still ahead — %s." (formatMatchup top.Game) }
                | [] ->
                    let freeOrNational =
                        remaining
                        |> List.filter (fun s ->
                            (Broadcast.resolveGame Set.empty s.Game).IsFreeOTA
                            || (match Scout.broadcastOf s.Game.Sport s.Game.Streams with Scout.NationalOnly _ -> true | _ -> false))
                    if not (List.isEmpty freeOrNational) then
                        let top = freeOrNational.Head.Game
                        Some
                            { Verdict = StayUpMaybe
                              VerdictLabel = "MAYBE"
                              Reason = sprintf "%s still on the board (%s)." (plural (List.length remaining) "game" "games") (formatMatchup top) }
                    else
                        Some
                            { Verdict = StayUpNo
                              VerdictLabel = "NO"
                              Reason = sprintf "%s left with no active late-game or coin-flip signal." (plural (List.length remaining) "game" "games") }

/// Factual cup/playoff round & two-legged aggregate badge extracted from
/// `game.Note` / `game.League`. Returns None on ordinary regular-season games.
let roundBadgeText (g: Game) : string option =
    let note = (defaultArg g.Note "").Trim()
    let league = g.League.Trim()
    let combined = (note + " " + league).ToLowerInvariant()
    let roundLabel =
        if combined.Contains "2nd leg" then Some "2nd Leg"
        elif combined.Contains "1st leg" then Some "1st Leg"
        elif combined.Contains "conference final" then Some "Conference Finals"
        elif combined.Contains "semifinal" || combined.Contains "semi-final" then Some "Semifinal"
        elif combined.Contains "quarterfinal" || combined.Contains "quarter-final" then Some "Quarterfinal"
        elif combined.Contains "wild card" then Some "Wild Card"
        elif combined.Contains "playoff" then Some "Playoffs"
        elif combined.Contains "final" && not (combined.Contains "finalized") then Some "Final"
        else None
    // Preserve any explicit "Agg: X-Y" suffix already carried in `note`
    let aggIdx = note.IndexOf("Agg:", StringComparison.OrdinalIgnoreCase)
    let aggPart =
        if aggIdx >= 0 then
            let slice = note.Substring(aggIdx).Trim()
            let cut = slice.IndexOfAny([| '·'; '|'; ';' |])
            Some(if cut > 0 then slice.Substring(0, cut).Trim() else slice)
        else None
    match roundLabel, aggPart with
    | Some r, Some a -> Some(sprintf "%s · %s" r a)
    | Some r, None -> Some r
    | None, Some a -> Some a
    | None, None -> None
