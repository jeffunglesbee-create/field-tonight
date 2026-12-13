module TablesView

open Browser
open Browser.Types
open Fable.Core
open Desk

// THE STANDINGS SWITCHER (Lens 3). One tab per league that has a decoded relay feed (`Tables.all`); the table is read when a tab is pressed, ONCE per slate, never on a timer (pull only).
// A table that is loading says so, a table that did not load says why in the decoder's or the network's own words, and a table that decoded is drawn; there is no state in which
// something else is drawn in its place. A team playing on tonight's slate carries a `Tonight ⤢` pill that opens its game's Dossier.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

/// Fetch a relay path and give back its body or the reason it could not be had. Bound to the slate's epoch by Program.fs.
type Fetch = string -> JS.Promise<Result<string, string>>

type private UefaStage =
    | LeaguePhase
    | Knockouts

type private State =
    | Loading
    | Loaded of Tables.Section list * Tables.ProjectionNote option
    | Failed of string

let private isUefa (l: Tables.League) =
    l = Tables.Ucl || l = Tables.Uel || l = Tables.Uecl

let mutable private games : Game list = []
let mutable private fetchPath : Fetch = fun _ -> Promise.lift (Error "no fetch bound")
let mutable private selected : Tables.League = Tables.Nba
let mutable private uefaStage : UefaStage = LeaguePhase
let mutable private cache : Map<Tables.League, State> = Map.empty
let mutable private koCache : Map<Tables.League, Tables.Section list * Tables.ProjectionNote> = Map.empty
let mutable private nflScenarioTeam : string = "WSH"
let mutable private nflScenarios : Result<string * int * Tables.NflScenarioItem list, string> option = None
let mutable private nflScenariosLoading : bool = false
let mutable private mount : HTMLElement = null
/// Bumped on every `render`: an answer for an earlier slate finds a different number and is ignored.
let mutable private generation = 0

let private sectionTable (section: Tables.Section) : HTMLElement =
    let wrap = el "div" "tb__section" ""
    wrap.setAttribute ("data-testid", "table-section")
    wrap.appendChild (el "h3" "tb__heading" section.Heading) |> ignore
    let table = el "table" "tb" ""
    let head = el "thead" "" ""
    let hr = el "tr" "" ""
    for c in "#" :: "Team" :: section.Columns do
        let th = el "th" (if c = "Team" then "tb__team" else "tb__num") c
        th.setAttribute ("scope", "col")
        hr.appendChild th |> ignore
    head.appendChild hr |> ignore
    table.appendChild head |> ignore
    let body = el "tbody" "" ""
    for row in section.Rows do
        let tr = el "tr" (if List.contains row.Rank section.CutlineAfter then "tb__row tb__row--cut" else "tb__row") ""
        tr.appendChild (el "td" "tb__num" (string row.Rank)) |> ignore
        let teamCell = el "td" "tb__team" row.Team
        (match row.Tonight with
         | Some gameId ->
             let pill = el "button" "tb__tonight" "Tonight ⤢"
             pill.setAttribute ("type", "button")
             pill.setAttribute ("data-tonight-game", gameId)
             pill.setAttribute ("aria-label", sprintf "%s play tonight: open the dossier" row.Team)
             pill.addEventListener ("click", fun _ -> Scoreboard.inspectHook gameId)
             teamCell.appendChild pill |> ignore
         | None -> ())
        tr.appendChild teamCell |> ignore
        for c in row.Cells do tr.appendChild (el "td" "tb__num" c) |> ignore
        body.appendChild tr |> ignore
    table.appendChild body |> ignore
    wrap.appendChild table |> ignore
    wrap

let rec private paint () =
    if not (isNull mount) then
        mount.innerHTML <- ""
        mount.removeAttribute "data-collapse"
        mount.appendChild (el "h2" "tb__title" "Standings") |> ignore
        let bar = el "div" "tb__tabs" ""
        bar.setAttribute ("role", "tablist")
        for l in Tables.all do
            let b = el "button" "tb__tab" (Tables.label l)
            b.setAttribute ("type", "button")
            b.setAttribute ("role", "tab")
            b.setAttribute ("data-league", Tables.key l)
            b.setAttribute ("aria-selected", if l = selected then "true" else "false")
            b.addEventListener ("click", fun _ -> choose l)
            bar.appendChild b |> ignore
        mount.appendChild bar |> ignore
        if isUefa selected then
            let stageBar = el "div" "tb__tabs tb__stages" ""
            stageBar.setAttribute ("role", "tablist")
            let mkStage (labelText: string) (testId: string) (st: UefaStage) =
                let sb = el "button" "tb__tab" labelText
                sb.setAttribute ("type", "button")
                sb.setAttribute ("role", "tab")
                sb.setAttribute ("data-testid", testId)
                sb.setAttribute ("aria-selected", if uefaStage = st then "true" else "false")
                sb.addEventListener ("click", fun _ -> uefaStage <- st; paint ())
                stageBar.appendChild sb |> ignore
            mkStage "League Phase" "uefa-stage-league" LeaguePhase
            mkStage "Knockouts" "uefa-stage-ko" Knockouts
            mount.appendChild stageBar |> ignore
        let panel = el "div" "tb__panel" ""
        panel.setAttribute ("role", "tabpanel")
        (match Map.tryFind selected cache with
         | None | Some Loading -> panel.appendChild (el "p" "tb__state" (sprintf "Reading the %s table…" (Tables.label selected))) |> ignore
         | Some(Failed why) ->
             let p = el "p" "tb__state tb__state--failed" (sprintf "The %s table did not load: %s" (Tables.label selected) why)
             p.setAttribute ("role", "status")
             panel.appendChild p |> ignore
         | Some(Loaded(sections, noteOpt)) ->
             let activeSections, activeNote =
                 if isUefa selected && uefaStage = Knockouts then
                     match Map.tryFind selected koCache with
                     | Some(koSec, koNote) -> koSec, Some koNote
                     | None -> sections, noteOpt
                 else
                     sections, noteOpt
             for s in activeSections do panel.appendChild (sectionTable s) |> ignore
             match activeNote with
             | Some(Tables.ProjectionActive(tag, summary)) ->
                 let p = el "p" "tb__proj" summary
                 p.setAttribute ("data-testid", "table-projection-note")
                 p.setAttribute ("data-method", tag)
                 panel.appendChild p |> ignore
             | Some(Tables.ProjectionRefused why) ->
                 let p = el "p" "tb__proj tb__proj--refused" why
                 p.setAttribute ("data-testid", "table-projection-note")
                 p.setAttribute ("data-proj-refused", "true")
                 panel.appendChild p |> ignore
             | None -> ())
        if selected = Tables.Nfl then
            let scenBox = el "div" "tb__scenarios" ""
            scenBox.setAttribute ("data-testid", "nfl-scenarios")
            scenBox.appendChild (el "h3" "tb__scen-heading" "NFL Playoff Scenarios & Game Leverage") |> ignore
            let ctrl = el "div" "tb__scen-ctrl" ""
            let sel = document.createElement "select" :?> HTMLSelectElement
            sel.className <- "tb__scen-select"
            sel.setAttribute ("aria-label", "Target NFL team for playoff scenarios")
            for ab in [ "WSH"; "NYG"; "SEA"; "LAR"; "GB"; "CHI"; "MIN"; "DET"; "SF"; "CAR"; "TB"; "DAL"; "PHI"; "ATL"; "NO"; "ARI"; "BUF"; "KC"; "DEN"; "JAX"; "CIN"; "PIT"; "CLE"; "NE"; "LV"; "HOU"; "BAL"; "IND"; "NYJ"; "TEN"; "LAC"; "MIA" ] do
                let opt = document.createElement "option" :?> HTMLOptionElement
                opt.value <- ab
                opt.textContent <- ab
                if ab = nflScenarioTeam then opt.selected <- true
                sel.appendChild opt |> ignore
            sel.addEventListener ("change", fun _ -> nflScenarioTeam <- sel.value)
            ctrl.appendChild sel |> ignore
            let btn = el "button" "tb__scen-btn" (if nflScenariosLoading then "Computing…" else "Load scenarios")
            btn.setAttribute ("type", "button")
            btn.setAttribute ("data-testid", "nfl-scenarios-load")
            btn.addEventListener ("click", fun _ -> loadNflScenarios nflScenarioTeam)
            ctrl.appendChild btn |> ignore
            scenBox.appendChild ctrl |> ignore
            (match nflScenarios with
             | None -> ()
             | Some(Error why) ->
                 scenBox.appendChild (el "p" "tb__state tb__state--failed" (sprintf "Scenarios unavailable: %s" why)) |> ignore
             | Some(Ok(teamAbbr, sims, items)) ->
                 let cap = el "p" "tb__proj" (sprintf "Top-leverage games for %s (N=%d)" teamAbbr sims)
                 scenBox.appendChild cap |> ignore
                 let tbl = el "table" "tb" ""
                 let hd = el "thead" "" ""
                 let hr = el "tr" "" ""
                 for h in [ "Game"; "Swing"; "If Away Wins"; "If Home Wins" ] do
                     hr.appendChild (el "th" "tb__num" h) |> ignore
                 hd.appendChild hr |> ignore
                 tbl.appendChild hd |> ignore
                 let bd = el "tbody" "" ""
                 for it in items do
                     let tr = el "tr" "tb__row" ""
                     tr.appendChild (el "td" "tb__team" it.GameLabel) |> ignore
                     tr.appendChild (el "td" "tb__num" (sprintf "%.1f pp" (it.Swing * 100.0))) |> ignore
                     tr.appendChild (el "td" "tb__num" (sprintf "%s: %.1f%% (%+.1f)" it.AwayWinner (it.AwayProb * 100.0) (it.AwayDelta * 100.0))) |> ignore
                     tr.appendChild (el "td" "tb__num" (sprintf "%s: %.1f%% (%+.1f)" it.HomeWinner (it.HomeProb * 100.0) (it.HomeDelta * 100.0))) |> ignore
                     bd.appendChild tr |> ignore
                 tbl.appendChild bd |> ignore
                 scenBox.appendChild tbl |> ignore)
            panel.appendChild scenBox |> ignore
        mount.appendChild panel |> ignore

and private loadNflScenarios (teamAbbr: string) =
    let g = generation
    nflScenariosLoading <- true
    paint ()
    fetchPath (sprintf "/nfl/scenarios?team=%s" teamAbbr)
    |> Promise.iter (fun res ->
        if g = generation then
            nflScenariosLoading <- false
            nflScenarios <-
                Some(
                    match res with
                    | Error why -> Error why
                    | Ok body -> Tables.nflScenariosFromString body)
            if selected = Tables.Nfl then paint ())

and private load (league: Tables.League) =
    let g = generation
    cache <- Map.add league Loading cache
    fetchPath (Tables.route league)
    |> Promise.iter (fun result ->
        if g = generation then
            match result with
            | Error why ->
                cache <- Map.add league (Failed why) cache
                if league = selected then paint ()
            | Ok body ->
                match Tables.build league games body with
                | Error why ->
                    cache <- Map.add league (Failed(sprintf "unreadable: %s" why)) cache
                    if league = selected then paint ()
                | Ok sections when league = Tables.Epl ->
                    cache <- Map.add league (Loaded(sections, None)) cache
                    if league = selected then paint ()
                    fetchPath "/fpl/bootstrap-static"
                    |> Promise.iter (fun fplRes ->
                        fetchPath "/fpl/fixtures"
                        |> Promise.iter (fun fxRes ->
                            if g = generation then
                                let enriched, note = Tables.withEplProjection body fplRes fxRes sections
                                cache <- Map.add league (Loaded(enriched, Some note)) cache
                                if league = selected then paint ()))
                | Ok sections when league = Tables.Nfl ->
                    cache <- Map.add league (Loaded(sections, None)) cache
                    if league = selected then paint ()
                    fetchPath "/nfl/projections"
                    |> Promise.iter (fun projRes ->
                        if g = generation then
                            let enriched, note = Tables.withNflProjection body projRes sections
                            cache <- Map.add league (Loaded(enriched, Some note)) cache
                            if league = selected then paint ())
                | Ok sections when isUefa league ->
                    koCache <- Map.add league (Tables.withUefaKnockouts body sections) koCache
                    cache <- Map.add league (Loaded(sections, None)) cache
                    if league = selected then paint ()
                    match Tables.uefaScheduleRoute league with
                    | None -> ()
                    | Some schRoute ->
                        fetchPath schRoute
                        |> Promise.iter (fun schRes ->
                            if g = generation then
                                let fxRes =
                                    match schRes with
                                    | Error why -> Error(sprintf "UEFA schedule unavailable (%s)" why)
                                    | Ok schBody -> Tables.uefaScheduleFromBody body schBody
                                let enriched, note = Tables.withUefaProjection league body fxRes sections
                                cache <- Map.add league (Loaded(enriched, Some note)) cache
                                if league = selected then paint ())
                | Ok sections ->
                    cache <- Map.add league (Loaded(sections, None)) cache
                    if league = selected then paint ())

and private choose (league: Tables.League) =
    selected <- league
    if not (Map.containsKey league cache) then load league
    paint ()

/// Draw the switcher for a slate. The default tab is the first league with a game tonight; its table is read now (a slate-load pull); the others are read when pressed.
let render (m: HTMLElement) (slate: Game list) (fetch: Fetch) =
    generation <- generation + 1
    mount <- m
    games <- slate
    fetchPath <- fetch
    uefaStage <- LeaguePhase
    cache <- Map.empty
    koCache <- Map.empty
    selected <- Tables.defaultLeague slate
    load selected
    paint ()

/// A failed slate empties the panel (nothing about last night's tables is shown beside a named failure).
let clear (m: HTMLElement) =
    generation <- generation + 1
    uefaStage <- LeaguePhase
    cache <- Map.empty
    koCache <- Map.empty
    m.innerHTML <- ""
    m.setAttribute ("data-collapse", "no slate loaded")
