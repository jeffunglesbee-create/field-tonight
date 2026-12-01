module EditionView

open Browser
open Browser.Types
open Desk

// THE EDITION (Lens 2; owner 2026-11-30, handoff 3.4). The heading with its five section pills and the LEAD STORY, the continuous reader of every game's brief, and the post-game
// debriefs. The three picks, the desk briefs and the Night Owl keep their own panels (`PickView`, `Scoreboard.renderDeskBriefs`); the pills here only decide which of them show.
//
// Owner rules kept by construction, and asserted in the browser: NO diagnostic eyebrow on this surface (no briefs-anchored count, no model name, no timestamp: those live in the Dossier's
// Provenance tab); no "Tonight's Sports Front Page"; no "Post-game debrief (Amnesty): " prefix in the prose (the section header already says it); a debrief and its drama trace appear only
// for a FINAL game (the `AmnestyZone` witness `DebriefView` demands), and the Spoiler Shield hides them.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let mutable private filter : Edition.Filter = Edition.Full
let mutable private readerSport : string option = None

/// Show the sections the filter names and hide the rest (by a class of its own, so the lens's hiding is not disturbed); mark the pill.
let applyFilter () =
    let shown = Edition.shownSections filter
    for id in Edition.sections do
        match document.getElementById id with
        | null -> ()
        | node -> if List.contains id shown then node.classList.remove "ed-off" else node.classList.add "ed-off"
    (match document.getElementById "edition-hero" with
     | null -> ()
     | hero -> if Edition.heroShown filter then hero.classList.remove "ed-off" else hero.classList.add "ed-off")
    let pills = document.querySelectorAll "#panel-edition .ed-pill"
    for i in 0 .. int pills.length - 1 do
        let p = pills.[i] :?> HTMLElement
        p.setAttribute ("aria-pressed", if p.getAttribute "data-edition" = Edition.filterKey filter then "true" else "false")

let private inspectButton (g: Game) (label: string) : HTMLElement =
    let b = el "button" "ed-inspect" label
    b.setAttribute ("type", "button")
    b.setAttribute ("data-inspect-game", g.Id)
    b.addEventListener ("click", fun _ -> Scoreboard.inspectHook g.Id)
    b

let private statusLine (g: Game) (state: GameState) =
    Scoreboard.displayStatusText false (startTimePassed g) g state

let private hero (c: Edition.Candidate) (reason: Edition.Reason) (brief: Brief option) (services: Set<Broadcast.Service>) (named: string list) : HTMLElement =
    let g = c.Game
    let sec = el "article" (if Edition.phaseLabel c.State = "Final" then "ed-hero ed-hero--final" else "ed-hero") ""
    sec.id <- "edition-hero"
    sec.setAttribute ("data-testid", "edition-lead")
    sec.setAttribute ("data-lead-game", g.Id)
    let dateline = (sportMeta g.Sport).Label + (match g.Venue with Some v when v.Trim() <> "" -> " · " + v.Trim() | _ -> "")
    sec.appendChild (el "div" "ed-hero__dateline" dateline) |> ignore
    let badges = el "div" "ed-hero__badges" ""
    badges.appendChild (el "span" "ed-badge" (Edition.phaseLabel c.State)) |> ignore
    badges.appendChild (el "span" "ed-hero__reason" (Edition.reasonText reason + (if named.IsEmpty then "" else ": " + String.concat ", " named))) |> ignore
    let target = Broadcast.resolveGame services g
    if target.IsFreeOTA then badges.appendChild (el "span" "ed-badge ed-badge--free" "FREE OTA") |> ignore
    else
        match target.Access with
        | Broadcast.CoveredBy _ -> badges.appendChild (el "span" "ed-badge ed-badge--covered" ("✓ Included · " + target.Label)) |> ignore
        | _ -> if target.Label <> "" then badges.appendChild (el "span" "ed-badge" target.Label) |> ignore
    sec.appendChild badges |> ignore
    sec.appendChild (el "h2" "ed-hero__headline" (Dossier.title g)) |> ignore
    let deck = el "p" "ed-hero__deck" (statusLine g c.State)
    sec.appendChild deck |> ignore
    (match brief |> Option.bind (fun b -> b.Text) with
     | Some t when t.Trim() <> "" -> sec.appendChild (el "p" "ed-hero__dispatch" t) |> ignore
     | _ -> ())
    sec.appendChild (inspectButton g "Inspect Lead Game ⤢") |> ignore
    sec

/// The heading, the five pills and the lead story.
let private renderHead (mount: HTMLElement) (games: Game list) (briefs: Brief list) (snaps: Attention.LiveSnapshot list) (services: Set<Broadcast.Service>) =
    mount.innerHTML <- ""
    mount.removeAttribute "data-collapse"
    mount.appendChild (el "h2" "ed-title" "The Edition") |> ignore
    let pills = el "div" "ed-pills" ""
    for f in Edition.allFilters do
        let b = el "button" "ed-pill" (Edition.filterLabel f)
        b.setAttribute ("type", "button")
        b.setAttribute ("data-edition", Edition.filterKey f)
        b.addEventListener ("click", fun _ ->
            filter <- f
            applyFilter ())
        pills.appendChild b |> ignore
    mount.appendChild pills |> ignore
    let byGame = briefsByGame games briefs
    let snapOf (g: Game) = snaps |> List.tryFind (fun s -> s.Game.Id = g.Id)
    let candidates =
        games
        |> List.map (fun g ->
            let snap = snapOf g
            let state = snap |> Option.map (fun s -> s.State) |> Option.defaultValue (gameState g)
            let named = snap |> Option.map (fun s -> Attention.conditionsFor s) |> Option.defaultValue []
            { Edition.Candidate.Game = g
              Edition.State = state
              Edition.NamedCondition = not named.IsEmpty
              Edition.FreeOta = (Broadcast.resolveGame services g).IsFreeOTA
              Edition.NationalTv = Scoreboard.isNationalTv g
              Edition.HasDebrief =
                (match amnestyZone state with
                 | Some zone -> not (List.isEmpty (Debrief.build zone g (Map.tryFind g.Id byGame)))
                 | None -> false) })
    match Edition.chooseLead candidates with
    | Some(c, reason) ->
        let named = snapOf c.Game |> Option.map (fun s -> Attention.conditionsFor s |> List.map Attention.conditionLabel) |> Option.defaultValue []
        mount.appendChild (hero c reason (Map.tryFind c.Game.Id byGame) services named) |> ignore
    | None -> ()

/// Every game's brief, one after another like a print sports section, with a sport filter.
let rec private renderReader (mount: HTMLElement) (items: Edition.ReaderItem list) =
    mount.innerHTML <- ""
    if List.isEmpty items then mount.setAttribute ("data-collapse", "no game briefs on this slate")
    else
        mount.removeAttribute "data-collapse"
        mount.appendChild (el "h2" "ed-section-title" "Every Game Brief") |> ignore
        let sports = Edition.readerSports items
        if readerSport |> Option.exists (fun s -> not (List.contains s sports)) then readerSport <- None
        let pills = el "div" "ed-pills ed-pills--sports" ""
        for (label, value) in ("All", None) :: (sports |> List.map (fun s -> (s, Some s))) do
            let b = el "button" "ed-pill" label
            b.setAttribute ("type", "button")
            b.setAttribute ("data-reader-sport", (match value with Some v -> v | None -> ""))
            b.setAttribute ("aria-pressed", if value = readerSport then "true" else "false")
            b.addEventListener ("click", fun _ ->
                readerSport <- value
                renderReader mount items)
            pills.appendChild b |> ignore
        mount.appendChild pills |> ignore
        for item in Edition.readerFilter readerSport (Edition.readerOrder items) do
            let g = item.Game
            let art = el "article" (if item.State |> Edition.phaseLabel = "Final" then "ed-brief ed-brief--final" else "ed-brief") ""
            art.setAttribute ("data-brief-game", g.Id)
            art.appendChild (el "div" "ed-brief__kicker" (sprintf "%s · %s" (sportMeta g.Sport).Label (Edition.phaseLabel item.State))) |> ignore
            art.appendChild (el "h3" "ed-brief__head" (Dossier.title g)) |> ignore
            let text = defaultArg item.Brief.Text ""
            art.appendChild (el "p" "ed-brief__text" text) |> ignore
            (match Scoreline.verdictFor (Scoreline.final g.HomeScore g.AwayScore) text with
             | Some Scoreline.Impossible -> art.appendChild (el "span" "desk-card__verdict desk-card__verdict--bad" "scoreline exceeds the final") |> ignore
             | Some _ -> art.appendChild (el "span" "desk-card__verdict desk-card__verdict--ok" "scoreline checks out") |> ignore
             | None -> ())
            art.appendChild (inspectButton g "Inspect ⤢") |> ignore
            mount.appendChild art |> ignore

/// The post-game debriefs: FINAL games only (the witness `DebriefView` demands), each opened, none with a prefix in its prose.
let private renderDebriefs (mount: HTMLElement) (finals: (Game * GameState * Brief option) list) =
    mount.innerHTML <- ""
    let drawn =
        finals
        |> List.choose (fun (g, state, brief) ->
            match amnestyZone state with
            | Some zone -> DebriefView.renderDebrief zone g brief |> Option.map (fun d -> (g, d))
            | None -> None)
    if List.isEmpty drawn then mount.setAttribute ("data-collapse", "no game on this slate is final yet")
    else
        mount.removeAttribute "data-collapse"
        mount.appendChild (el "h2" "ed-section-title" "Post-Game Debriefs") |> ignore
        for (g, d) in drawn do
            let wrap = el "article" "ed-debrief" ""
            wrap.setAttribute ("data-debrief-game", g.Id)
            wrap.appendChild (el "h3" "ed-brief__head" (Dossier.title g)) |> ignore
            d.setAttribute ("open", "")
            wrap.appendChild d |> ignore
            wrap.appendChild (inspectButton g "Inspect ⤢") |> ignore
            mount.appendChild wrap |> ignore

/// Draw the whole Edition for a slate. Called from a reactive effect, so it redraws when a score, a condition or the viewer's services change.
let render
    (head: HTMLElement)
    (briefsMount: HTMLElement)
    (debriefsMount: HTMLElement)
    (games: Game list)
    (briefs: Brief list)
    (snaps: Attention.LiveSnapshot list)
    (services: Set<Broadcast.Service>) =
    renderHead head games briefs snaps services
    let byGame = briefsByGame games briefs
    let stateOf (g: Game) = snaps |> List.tryFind (fun s -> s.Game.Id = g.Id) |> Option.map (fun s -> s.State) |> Option.defaultValue (gameState g)
    let items =
        games
        |> List.choose (fun g -> Map.tryFind g.Id byGame |> Option.map (fun b -> ({ Game = g; State = stateOf g; Brief = b } : Edition.ReaderItem)))
    renderReader briefsMount items
    renderDebriefs debriefsMount (games |> List.map (fun g -> (g, stateOf g, Map.tryFind g.Id byGame)))
    applyFilter ()
