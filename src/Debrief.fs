module Debrief

open System
open Desk
open Units

// Post-game 6-layer Debrief domain — ported and upgraded from jubilant-bassoon
// (`src/debrief/index.ts`).
//
// COMPILE-TIME ADR-002 ENFORCEMENT:
// In jubilant-bassoon, post-game-only gating relies on a CI grep script
// (`check-debrief-postgame-only.mjs`) because dead code in `renderCard` reaches
// `buildDebrief` ungated. Here, every builder requires `Desk.AmnestyZone` — a
// private witness that `Desk.amnestyZone` yields ONLY for `Final`. A scheduled
// or live card literally cannot construct or render a debrief layer.

/// Outcome of the opening market against the final score.
/// Four distinct cases: a draw is never folded into UPSET or SWEAT.
type OddsScenario =
    | Upset
    | Sweat
    | Draw
    | Chalk

type DramaSummary =
    { PeakPct: int
      TierLabel: string
      HighTensionMins: int option }

type OddsStorySummary =
    { Scenario: OddsScenario
      ScenarioLabel: string
      FavTeam: string
      FavMl: int
      DogTeam: string
      DogMl: int }

/// Honest state machine for open -> close home moneyline movement.
/// Refuses late-captured openings and non-sequential / untimestamped pairs.
type OddsMovementSummary =
    | OpenedOnly of openMl: int * openImpliedPct: int
    | Unchanged of openMl: int * openImpliedPct: int
    | Shifted of openMl: int * closeMl: int * deltaPts: float * towardHome: bool
    | OpeningCapturedLate
    | NonSequential
    | NoOdds

type SeriesGameDot =
    { HomeWon: bool option
      Margin: int option }

type SeriesSummary =
    { Title: string option
      Dots: SeriesGameDot list }

type BracketMover =
    { Name: string
      ChampDeltaPp: float
      ChampAfterPct: float }

type BracketShiftSummary =
    { Significant: bool
      Movers: BracketMover list }

type DebriefLayer =
    | DramaUnsealed of DramaSummary
    | FieldWasWatching of excerpt: string
    | OddsStory of OddsStorySummary
    | SeriesArc of SeriesSummary
    | BracketDelta of BracketShiftSummary
    | OddsMovement of OddsMovementSummary

let scenarioLabel (s: OddsScenario) : string =
    match s with
    | Upset -> "UPSET"
    | Sweat -> "SWEAT"
    | Draw -> "DRAW"
    | Chalk -> "CHALK"

let fmtAmerican (n: int) : string =
    if n > 0 then sprintf "+%d" n else string n

/// Was this "opening" line captured after kickoff?
/// Matches `field-relay-nba` `knownLateOpening`: a finite `_kickoff.late_minutes`.
let openingCapturedLate (o: Odds) : bool =
    match o.KickoffLateMinutes with
    | Some n when not (Double.IsNaN n) && not (Double.IsInfinity n) -> true
    | _ -> false

/// Layer 1: Drama Unsealed — peak drama bar, tier, and high-tension minutes.
let buildDramaUnsealed (zone: AmnestyZone) (g: Game) : DramaSummary option =
    match g.DramaPeak with
    | Some(Scored peak) ->
        let pct = dramaPeakPct zone peak
        let tier = dramaTier zone peak
        let highMins =
            match g.DramaArc with
            | Decoded arc ->
                let m = highTensionMinutes zone arc
                if m >= 1 then Some m else None
            | NotPresent | Malformed _ -> None
        Some { PeakPct = pct; TierLabel = tier; HighTensionMins = highMins }
    | Some NotScored | None -> None

/// Layer 2: FIELD Was Watching: the game's brief prose, WHOLE. It was cut to 300 characters with an ellipsis ("compact excerpt"), which left a half sentence on the card and in the Dossier (owner,
/// 2026-12-19: "Post game brief cuts off in all places"). The debrief sits in a collapsible block, so the length costs the page nothing, and a brief the relay wrote in full is shown in full.
let buildFieldWasWatching (_zone: AmnestyZone) (briefOpt: Brief option) : string option =
    match briefOpt with
    | Some b ->
        match b.Text with
        | Some raw ->
            let trimmed = raw.Trim()
            if trimmed = "" then None else Some trimmed
        | None -> None
    | None -> None

/// Layer 3: The Odds Story — UPSET / SWEAT / DRAW / CHALK from opening ML + final score.
/// Refuses late-captured openings and absent scores (never treats null as 0-0).
let buildOddsStory (_zone: AmnestyZone) (g: Game) : OddsStorySummary option =
    match g.OpeningOdds, g.HomeScore, g.AwayScore with
    | Decoded o, Some hs, Some as_ when not (openingCapturedLate o) ->
        match o.MoneylineHome, o.MoneylineAway with
        | Some hml, Some aml ->
            let homeFav = hml < aml
            let favTeam, favMl, dogTeam, dogMl =
                if homeFav then g.Home, hml, g.Away, aml
                else g.Away, aml, g.Home, hml
            let scenario =
                if hs = as_ then Draw
                else
                    let homeWon = hs > as_
                    let favWon = homeFav = homeWon
                    let margin = abs (hs - as_)
                    if not favWon then Upset
                    elif margin <= 1 || g.Overtime = WentToOvertime then Sweat
                    else Chalk
            Some
                { Scenario = scenario
                  ScenarioLabel = scenarioLabel scenario
                  FavTeam = favTeam
                  FavMl = favMl
                  DogTeam = dogTeam
                  DogMl = dogMl }
        | _ -> None
    | _ -> None

let private impliedPctRound (ml: int) : int option =
    impliedOfMoneyline ml
    |> Option.map (fun p -> int (Math.Round(float p * 100.0)))

/// Layer 6: Home moneyline movement from opening to closing snapshot.
/// Plain factual market data (ADR-002 Rule F clean).
let buildOddsMovement (_zone: AmnestyZone) (g: Game) : OddsMovementSummary =
    match g.OpeningOdds with
    | Decoded o when openingCapturedLate o -> OpeningCapturedLate
    | _ ->
        match oddsStory g.OpeningOdds g.ClosingOdds with
        | NoPrices -> NoOdds
        | SingleSnapshot o ->
            match o.MoneylineHome with
            | Some oh ->
                match impliedPctRound oh with
                | Some pct -> OpenedOnly(oh, pct)
                | None -> NoOdds
            | None -> NoOdds
        | NotASequence(o, _) ->
            // Non-sequential or untimestamped pair: report the opening price only,
            // never invent a movement or "unchanged" claim.
            match o.MoneylineHome with
            | Some oh ->
                match impliedPctRound oh with
                | Some pct -> OpenedOnly(oh, pct)
                | None -> NonSequential
            | None -> NonSequential
        | Unmoved c ->
            match c.MoneylineHome with
            | Some ch ->
                match impliedPctRound ch with
                | Some pct -> Unchanged(ch, pct)
                | None -> NoOdds
            | None -> NoOdds
        | Moved(o, c, shift) ->
            match o.MoneylineHome, c.MoneylineHome with
            | Some oh, Some ch ->
                let deltaPts = abs (float shift * 100.0)
                Shifted(oh, ch, deltaPts, float shift > 0.0)
            | _ -> NoOdds

let movementText (m: OddsMovementSummary) : string option =
    match m with
    | OpenedOnly(oh, pct) ->
        Some(sprintf "Home line opened %s (%d%% implied)" (fmtAmerican oh) pct)
    | Unchanged(oh, pct) ->
        Some(sprintf "Home moneyline %s (%d%% implied), unchanged from open" (fmtAmerican oh) pct)
    | Shifted(oh, ch, deltaPts, towardHome) ->
        let dir = if towardHome then "toward home" else "toward away"
        Some(sprintf "Home moneyline %s → %s, %.1f pts %s" (fmtAmerican oh) (fmtAmerican ch) deltaPts dir)
    | OpeningCapturedLate
    | NonSequential
    | NoOdds -> None

/// Assembles all populated post-game debrief layers for a finalized game.
let build (zone: AmnestyZone) (g: Game) (briefOpt: Brief option) : DebriefLayer list =
    [ match buildDramaUnsealed zone g with
      | Some d -> yield DramaUnsealed d
      | None -> ()
      match buildOddsStory zone g with
      | Some o -> yield OddsStory o
      | None -> ()
      let mv = buildOddsMovement zone g
      if (movementText mv).IsSome then
          yield OddsMovement mv
      match buildFieldWasWatching zone briefOpt with
      | Some txt -> yield FieldWasWatching txt
      | None -> () ]
