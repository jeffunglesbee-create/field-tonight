module DebriefView

open Browser
open Browser.Types
open Desk
open Debrief

// Post-game Debrief card renderer — compile-time gated by `Desk.AmnestyZone`.
// Every public function requires `AmnestyZone`, so no scheduled or live card
// can ever mount a debrief badge or disclosure.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private scenarioClass (s: OddsScenario) : string =
    match s with
    | Upset -> "debrief-chip debrief-chip--upset"
    | Sweat -> "debrief-chip debrief-chip--sweat"
    | Draw -> "debrief-chip debrief-chip--draw"
    | Chalk -> "debrief-chip debrief-chip--chalk"

/// Compact scenario badge (`UPSET` / `SWEAT` / `DRAW` / `CHALK`) for a finished
/// card's front face. Returns None when opening odds are absent or late-captured.
let renderFrontChip (zone: AmnestyZone) (g: Game) : HTMLElement option =
    match buildOddsStory zone g with
    | None -> None
    | Some story ->
        let chip = el "span" (scenarioClass story.Scenario) story.ScenarioLabel
        chip.setAttribute ("data-testid", "debrief-scenario")
        chip.setAttribute ("data-debrief-scenario", story.ScenarioLabel)
        chip.setAttribute ("title", sprintf "Opening market: %s %s · %s %s" story.FavTeam (fmtAmerican story.FavMl) story.DogTeam (fmtAmerican story.DogMl))
        Some chip

/// Collapsible post-game debrief disclosure (`Post-game debrief ›`) rendering
/// all populated debrief layers for a finalized card. Stops click/keydown
/// propagation so toggling the disclosure never flips a brief card.
let renderDebrief (zone: AmnestyZone) (g: Game) (briefOpt: Brief option) : HTMLElement option =
    let layers = build zone g briefOpt
    if List.isEmpty layers then None
    else
        let details = document.createElement "details"
        details.className <- "desk-card__debrief"
        details.setAttribute ("data-testid", "debrief")
        details.addEventListener ("click", fun e -> e.stopPropagation())
        details.addEventListener ("keydown", fun e -> e.stopPropagation())

        let summary = el "summary" "desk-card__debrief-summary" "Post-game debrief"
        details.appendChild summary |> ignore

        let body = el "div" "desk-card__debrief-body" ""
        for layer in layers do
            match layer with
            | DramaUnsealed d ->
                let wrap = el "div" "debrief-layer debrief-drama" ""
                let track = el "div" "debrief-drama__track" ""
                let bar = el "div" "debrief-drama__bar" ""
                bar.setAttribute ("style", sprintf "width:%d%%" d.PeakPct)
                bar.setAttribute ("data-tier", d.TierLabel)
                track.appendChild bar |> ignore
                wrap.appendChild track |> ignore
                let meta = el "div" "debrief-drama__meta" ""
                let tierChip = el "span" "debrief-chip debrief-chip--tier" (sprintf "%s · %d" d.TierLabel d.PeakPct)
                meta.appendChild tierChip |> ignore
                match d.HighTensionMins with
                | Some mins ->
                    meta.appendChild (el "span" "debrief-chip debrief-chip--tension" (sprintf "%dm high" mins)) |> ignore
                | None -> ()
                wrap.appendChild meta |> ignore
                body.appendChild wrap |> ignore
            | OddsStory o ->
                let wrap = el "div" "debrief-layer debrief-odds" ""
                let chip = el "span" (scenarioClass o.Scenario) o.ScenarioLabel
                wrap.appendChild chip |> ignore
                let line = sprintf "%s %s · %s %s" o.FavTeam (fmtAmerican o.FavMl) o.DogTeam (fmtAmerican o.DogMl)
                wrap.appendChild (el "span" "debrief-odds__line" line) |> ignore
                body.appendChild wrap |> ignore
            | OddsMovement mv ->
                match movementText mv with
                | Some txt ->
                    let row = el "div" "debrief-layer debrief-movement" txt
                    row.setAttribute ("data-testid", "debrief-movement")
                    body.appendChild row |> ignore
                | None -> ()
            | FieldWasWatching excerpt ->
                let wrap = el "div" "debrief-layer debrief-watching" ""
                wrap.appendChild (el "div" "debrief-watching__label" "FIELD was watching") |> ignore
                wrap.appendChild (el "p" "debrief-watching__text" excerpt) |> ignore
                body.appendChild wrap |> ignore
            | SeriesArc s ->
                if not (List.isEmpty s.Dots) then
                    let wrap = el "div" "debrief-layer debrief-series" ""
                    for dot in s.Dots do
                        let d = el "span" "debrief-series__dot" ""
                        match dot.HomeWon with
                        | Some true -> d.setAttribute ("data-winner", "home")
                        | Some false -> d.setAttribute ("data-winner", "away")
                        | None -> ()
                        wrap.appendChild d |> ignore
                    body.appendChild wrap |> ignore
            | BracketDelta bd ->
                if not (List.isEmpty bd.Movers) then
                    let wrap = el "div" "debrief-layer debrief-bracket" ""
                    wrap.appendChild (el "div" "debrief-bracket__label" "Bracket shift") |> ignore
                    for m in bd.Movers do
                        let sign = if m.ChampDeltaPp > 0.0 then "+" else ""
                        let txt = sprintf "%s %s%.1fpp (%.1f%%)" m.Name sign m.ChampDeltaPp m.ChampAfterPct
                        wrap.appendChild (el "div" "debrief-bracket__mover" txt) |> ignore
                    body.appendChild wrap |> ignore

        details.appendChild body |> ignore
        Some details
