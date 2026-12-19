module EditionView

open Browser
open Browser.Types
open Desk

// THE EDITION (Lens 2; owner 2026-11-30, handoff 3.4). The heading with its five section pills and the LEAD STORY, the continuous reader of every game's brief, and the post-game
// debriefs. The three picks, the desk briefs and the Night Owl keep their own panels (`PickView`, `Scoreboard.renderDeskBriefs`); the pills here only decide which of them show.
//
// Owner rules kept by construction, and asserted in the browser: NO diagnostic eyebrow on this surface (no briefs-anchored count, no model name, no timestamp: those live in the Dossier's
// Provenance tab; the ONE exception is `as of H:MM AM/PM ET` on a live brief older than the next cron tick, owner 2026-12-18 "All three" (`BriefAge`): it is not furniture, it says the prose beside it
// is not the latest); no "Tonight's Sports Front Page"; no "Post-game debrief (Amnesty): " prefix in the prose (the section header already says it); a debrief and its drama trace appear only
// for a FINAL game (the `AmnestyZone` witness `DebriefView` demands), and the Spoiler Shield hides them.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let mutable private filter : Edition.Filter = Edition.Full
let mutable private readerSport : string option = None
/// The viewer's services at the last draw (the reader re-draws itself when a sport pill is pressed, with no services of its own to hand).
let mutable private servicesNow : Set<Broadcast.Service> = Set.empty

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

/// The scoreline in the order of the title ("Clippers @ Raptors" is away–home): the card's own rule, `Scoreboard.scoreText`. Nothing before kickoff.
let private scoreText (g: Game) (state: GameState) =
    match state with
    | Scheduled -> ""
    | InProgress _ | Final _ -> Scoreboard.scoreText g state

/// The market line in a few words ("Arsenal -240 / Leeds +700"), from the one place the card reads prices (`bestOdds`); None when either side has no price. No capture time, no source:
/// those belong to the Dossier's Market tab.
let private marketLine (g: Game) : string option =
    match bestOdds g with
    | Some o ->
        match o.MoneylineHome, o.MoneylineAway with
        | Some h, Some a ->
            match presentByMatchup g.Sport (g.Home, h) (g.Away, a) with
            | Contest((n1, p1), (n2, p2)) -> Some(sprintf "%s %s / %s %s" n1 (Pickem.moneylineText p1) n2 (Pickem.moneylineText p2))
            | _ -> None
        | _ -> None
    | None -> None

let private hero (c: Edition.Candidate) (reason: Edition.Reason) (brief: Brief option) (services: Set<Broadcast.Service>) (named: string list) : HTMLElement =
    let g = c.Game
    let sec = el "article" (if Edition.phaseLabel c.State = "Final" then "ed-hero ed-hero--final" else "ed-hero") ""
    sec.id <- "edition-hero"
    sec.setAttribute ("data-testid", "edition-lead")
    sec.setAttribute ("data-lead-game", g.Id)
    // the dateline: "Lead Story · why · sport · venue", and the phase on the right
    let top = el "div" "ed-hero__top" ""
    let venue = match g.Venue with Some v when v.Trim() <> "" -> " · " + v.Trim() | _ -> ""
    let dateline = el "span" "ed-hero__dateline" ""
    dateline.appendChild (document.createTextNode ("Lead Story · ")) |> ignore
    dateline.appendChild (el "span" "ed-hero__reason" (Edition.reasonText reason + (if named.IsEmpty then "" else ": " + String.concat ", " named))) |> ignore
    dateline.appendChild (document.createTextNode (" · " + (sportMeta g.Sport).Label + venue)) |> ignore
    top.appendChild dateline |> ignore
    let phase = Edition.phaseLabel c.State
    top.appendChild (el "span" ("ed-badge ed-badge--" + phase.ToLowerInvariant()) phase) |> ignore
    sec.appendChild top |> ignore
    sec.appendChild (el "h2" "ed-hero__headline" (Dossier.title g)) |> ignore
    // A5: when the brief is from, only if it is older than the next cron tick (owner 2026-12-18, "All three": the one timestamp on this surface, and it says the words below are not the latest)
    (match brief |> Option.bind (fun b -> BriefAge.asOfText System.DateTimeOffset.UtcNow b.BriefType b.UpdatedAt) with
     | Some label -> sec.appendChild (el "div" "ed-hero__asof" label) |> ignore
     | None -> ())
    // the brief's own words: its first sentence is the deck, the rest is the dispatch; with no brief the status line stands in (nothing is written for it)
    let lede, rest =
        match brief |> Option.bind (fun b -> b.Text) with
        | Some t when t.Trim() <> "" -> Edition.splitLede t
        | _ -> (statusLine g c.State, "")
    sec.appendChild (el "p" "ed-hero__deck" lede) |> ignore
    if rest <> "" then sec.appendChild (el "p" "ed-hero__dispatch" rest) |> ignore
    // the footer: how to watch on the left, the way into the game on the right
    let foot = el "div" "ed-hero__foot" ""
    let left = el "div" "ed-hero__access" ""
    let target = Broadcast.resolveGame services g
    if target.IsFreeOTA then left.appendChild (el "span" "ed-chip ed-chip--free" ("FREE OTA" + (if target.Label <> "" then " · " + target.Label else ""))) |> ignore
    else
        match target.Access with
        | Broadcast.CoveredBy _ -> left.appendChild (el "span" "ed-chip ed-chip--covered" ("✓ Included · " + target.Label)) |> ignore
        | _ -> if target.Label <> "" then left.appendChild (el "span" "ed-chip" target.Label) |> ignore
    foot.appendChild left |> ignore
    foot.appendChild (inspectButton g "Inspect Lead Game ⤢") |> ignore
    sec.appendChild foot |> ignore
    sec

/// The heading, the five pills and the lead story.
let private renderHead (mount: HTMLElement) (games: Game list) (briefs: Brief list) (snaps: Attention.LiveSnapshot list) (services: Set<Broadcast.Service>) =
    mount.innerHTML <- ""
    mount.removeAttribute "data-collapse"
    let masthead = el "div" "ed-masthead" ""
    mount.appendChild masthead |> ignore
    masthead.appendChild (el "h2" "ed-title" "The Edition") |> ignore
    let pills = el "div" "ed-pills" ""
    for f in Edition.allFilters do
        let b = el "button" "ed-pill" (Edition.filterLabel f)
        b.setAttribute ("type", "button")
        b.setAttribute ("data-edition", Edition.filterKey f)
        b.addEventListener ("click", fun _ ->
            filter <- f
            applyFilter ())
        pills.appendChild b |> ignore
    masthead.appendChild pills |> ignore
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
        let list = el "div" "ed-reader" ""
        for item in Edition.readerFilter readerSport (Edition.readerOrder items) do
            let g = item.Game
            let art = el "article" (if item.State |> Edition.phaseLabel = "Final" then "ed-brief ed-brief--final" else "ed-brief") ""
            art.setAttribute ("data-brief-game", g.Id)
            let head = el "div" "ed-brief__head-row" ""
            let who = el "div" "ed-brief__who" ""
            who.appendChild (el "span" "ed-brief__kicker" (sprintf "%s · %s" (sportMeta g.Sport).Label (Edition.phaseLabel item.State))) |> ignore
            who.appendChild (el "span" "ed-brief__head" (Dossier.title g)) |> ignore
            (match scoreText g item.State with
             | "" -> ()
             | sc -> who.appendChild (el "span" "ed-brief__score" sc) |> ignore)
            head.appendChild who |> ignore
            let act = el "div" "ed-brief__act" ""
            let text = defaultArg item.Brief.Text ""
            (match Scoreline.verdictFor (Scoreline.final g.HomeScore g.AwayScore) text with
             | Some Scoreline.Impossible -> act.appendChild (el "span" "desk-card__verdict desk-card__verdict--bad" "scoreline exceeds the final") |> ignore
             | Some _ -> act.appendChild (el "span" "desk-card__verdict desk-card__verdict--ok" "scoreline checks out") |> ignore
             | None -> ())
            act.appendChild (inspectButton g "Inspect ⤢") |> ignore
            head.appendChild act |> ignore
            art.appendChild head |> ignore
            // A5: as on the flip card; read once, at the draw (the page is pull only)
            (match BriefAge.asOfText System.DateTimeOffset.UtcNow item.Brief.BriefType item.Brief.UpdatedAt with
             | Some label -> art.appendChild (el "div" "ed-brief__asof" label) |> ignore
             | None -> ())
            art.appendChild (el "p" "ed-brief__text" text) |> ignore
            // venue, network and the market line, as the card carries them (each only when it exists)
            let services = servicesNow
            let network = (Broadcast.resolveGame services g).Label
            let meta =
                [ (match g.Venue with Some v when v.Trim() <> "" -> Some(v.Trim()) | _ -> None)
                  (if network <> "" then Some network else None)
                  marketLine g ]
                |> List.choose id
            if not meta.IsEmpty then art.appendChild (el "div" "ed-brief__meta" (String.concat " · " meta)) |> ignore
            list.appendChild art |> ignore
        mount.appendChild list |> ignore

/// The post-game debriefs: FINAL games only (the witness `DebriefView` demands), each opened, none with a prefix in its prose.
let private renderDebriefs (mount: HTMLElement) (finals: (Game * GameState * Brief option) list) =
    mount.innerHTML <- ""
    let drawn =
        finals
        |> List.choose (fun (g, state, brief) ->
            match amnestyZone state with
            | Some zone -> DebriefView.renderDebrief zone g brief |> Option.map (fun d -> (g, state, zone, d))
            | None -> None)
    if List.isEmpty drawn then mount.setAttribute ("data-collapse", "no game on this slate is final yet")
    else
        mount.removeAttribute "data-collapse"
        mount.appendChild (el "h2" "ed-section-title" "Post-Game Debriefs") |> ignore
        let grid = el "div" "ed-debriefs" ""
        for (g, state, zone, d) in drawn do
            let wrap = el "article" "ed-debrief" ""
            wrap.setAttribute ("data-debrief-game", g.Id)
            let head = el "div" "ed-debrief__head" ""
            head.appendChild (el "span" "ed-brief__head" (Dossier.title g)) |> ignore
            head.appendChild (el "span" "ed-brief__score" (scoreText g state)) |> ignore
            wrap.appendChild head |> ignore
            d.setAttribute ("open", "")
            wrap.appendChild d |> ignore
            (match Scoreboard.renderSparkline zone g with
             | Some spark -> wrap.appendChild spark |> ignore
             | None -> ())
            wrap.appendChild (inspectButton g "Inspect ⤢") |> ignore
            grid.appendChild wrap |> ignore
        mount.appendChild grid |> ignore

/// Draw the whole Edition for a slate. Called from a reactive effect, so it redraws when a score, a condition or the viewer's services change.
let render
    (head: HTMLElement)
    (briefsMount: HTMLElement)
    (debriefsMount: HTMLElement)
    (games: Game list)
    (briefs: Brief list)
    (snaps: Attention.LiveSnapshot list)
    (services: Set<Broadcast.Service>) =
    servicesNow <- services
    renderHead head games briefs snaps services
    let byGame = briefsByGame games briefs
    let stateOf (g: Game) = snaps |> List.tryFind (fun s -> s.Game.Id = g.Id) |> Option.map (fun s -> s.State) |> Option.defaultValue (gameState g)
    let items =
        games
        |> List.choose (fun g -> Map.tryFind g.Id byGame |> Option.map (fun b -> ({ Game = g; State = stateOf g; Brief = b } : Edition.ReaderItem)))
    renderReader briefsMount items
    renderDebriefs debriefsMount (games |> List.map (fun g -> (g, stateOf g, Map.tryFind g.Id byGame)))
    applyFilter ()
