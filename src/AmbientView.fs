module AmbientView

open System
open Browser
open Browser.Types
open Desk
open Attention

// Two-Pane Desktop Ambient Rail (>= 1160px, CSS Grid).
//
// Ported and upgraded from jubilant-bassoon's `src/solid/ambient-island.jsx`.
// Uses CSS Grid (`grid-template-columns: minmax(0, 1fr) 310px`) instead of
// jubilant-bassoon's brittle `margin-right: 390px` offsets, collapses cleanly
// to the single-column stack below 1160px, and reads existing SolidJS signals
// with zero extra network calls and zero composite drama numbers (ADR-002 clean).

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private formatMatchup (g: Game) : string =
    match matchupParts g.Sport g.Home g.Away with
    | SingleLine text -> text
    | TwoSides(first, sep, second) -> first + sep + second

let private scoreStr (g: Game) (st: GameState) : string =
    match st with
    | InProgress(h, a) ->
        match presentByMatchup g.Sport h a with
        | Contest(first, second) -> sprintf "%d–%d" first second
        | Event _ -> ""
    | _ -> ""

let private clockStr (r: LiveScore.LiveReading) : string =
    match r with
    | LiveScore.LiveNow(_, _, Some clk) -> clk
    | LiveScore.HalfTime _ -> "HT"
    | _ -> ""

[<Fable.Core.Emit("Number(new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York', hour: '2-digit', hour12: false }).format(new Date($0)))")>]
let private etHourAt (epochMs: float) : int = Fable.Core.Util.jsNative

let renderAt
    (mount: HTMLElement)
    (now: DateTimeOffset)
    (games: Game list)
    (snaps: LiveSnapshot list)
    (userServices: Set<Broadcast.Service>)
    (onJump: string -> unit)
    (preview: HTMLElement option) =

    mount.innerHTML <- ""
    // THE INSPECTOR PREVIEW sits first: the selected game in miniature and the button that opens its full Dossier.
    (match preview with Some p -> mount.appendChild p |> ignore | None -> ())
    if List.isEmpty games then ()
    else
        // MY SLATE · PINNED: the games the viewer pinned, each a jump to its card, and one calendar file for all of them.
        let pinned = games |> List.filter (fun g -> Scoreboard.isPinned g.Id)
        let slateCard = el "section" "amb-card amb-card--slate" ""
        slateCard.setAttribute ("data-testid", "ambient-pinned")
        slateCard.appendChild (el "h3" "amb-card__title" (sprintf "My Slate · Pinned · %d" (List.length pinned))) |> ignore
        if List.isEmpty pinned then
            slateCard.appendChild (el "p" "amb-card__empty" "Nothing pinned yet. Pin a game from its card or its Dossier.") |> ignore
        else
            let ul = el "ul" "amb-list" ""
            for g in pinned do
                let li = el "li" "amb-item" ""
                let btn = el "button" "amb-jump" (formatMatchup g)
                btn.setAttribute ("type", "button")
                btn.addEventListener ("click", fun _ -> onJump g.Id)
                li.appendChild btn |> ignore
                li.appendChild (el "span" "amb-meta" (Scoreboard.displayStatusText false (startTimePassed g) g (gameState g))) |> ignore
                ul.appendChild li |> ignore
            slateCard.appendChild ul |> ignore
            let dl = el "button" "amb-act" "Download .ics"
            dl.setAttribute ("type", "button")
            dl.setAttribute ("data-testid", "pinned-ics")
            let note = el "p" "amb-card__empty" ""
            dl.addEventListener ("click", fun _ ->
                let written, skipped = Calendar.downloadSlate userServices pinned
                note.textContent <-
                    if written = 0 then "None of the pinned games has a start time, so there is nothing to put in a calendar."
                    elif skipped > 0 then sprintf "%d game(s) in the file; %d left out (no start time)." written skipped
                    else sprintf "%d game(s) in the file." written)
            slateCard.appendChild dl |> ignore
            slateCard.appendChild note |> ignore
        mount.appendChild slateCard |> ignore
        let attn = evaluate now snaps
        let liveSnaps = snaps |> List.filter (fun s -> match s.State with InProgress _ -> true | _ -> false)
        let arb = Broadcast.arbitrageReport userServices games
        let skim = Editorial.buildSkim games (List.length liveSnaps)

        // Card 1: Live Now (up to 6 games)
        let liveCard = el "section" "amb-card amb-card--live" ""
        liveCard.setAttribute ("data-testid", "ambient-live")
        liveCard.appendChild (el "h3" "amb-card__title" (sprintf "Live Now · %d" (List.length liveSnaps))) |> ignore
        if List.isEmpty liveSnaps then
            liveCard.appendChild (el "p" "amb-card__empty" "No games in play right now.") |> ignore
        else
            let ul = el "ul" "amb-list" ""
            for s in liveSnaps |> List.truncate 6 do
                let li = el "li" "amb-item" ""
                let btn = el "button" "amb-jump" (formatMatchup s.Game)
                btn.setAttribute ("type", "button")
                btn.addEventListener ("click", fun _ -> onJump s.Game.Id)
                li.appendChild btn |> ignore
                let sc = scoreStr s.Game s.State
                let clk = clockStr s.Reading
                let meta = if clk <> "" then sprintf "%s · %s" sc clk else sc
                li.appendChild (el "span" "amb-meta" meta) |> ignore
                ul.appendChild li |> ignore
            liveCard.appendChild ul |> ignore
            if List.length liveSnaps > 6 then
                liveCard.appendChild (el "div" "amb-more" (sprintf "+%d more live" (List.length liveSnaps - 6))) |> ignore
        mount.appendChild liveCard |> ignore

        // Card 2: Coming Up (within 90m)
        if not (List.isEmpty attn.ComingUp) then
            let upCard = el "section" "amb-card amb-card--soon" ""
            upCard.setAttribute ("data-testid", "ambient-soon")
            upCard.appendChild (el "h3" "amb-card__title" "Coming Up") |> ignore
            let ul = el "ul" "amb-list" ""
            for (g, mins) in attn.ComingUp |> List.truncate 4 do
                let li = el "li" "amb-item" ""
                let btn = el "button" "amb-jump" (formatMatchup g)
                btn.setAttribute ("type", "button")
                btn.addEventListener ("click", fun _ -> onJump g.Id)
                li.appendChild btn |> ignore
                li.appendChild (el "span" "amb-meta" (sprintf "%dm" mins)) |> ignore
                ul.appendChild li |> ignore
            upCard.appendChild ul |> ignore
            mount.appendChild upCard |> ignore

        // Card 3: Watch Free Tonight (compact)
        if not (List.isEmpty arb.FreeGames) then
            let wfCard = el "section" "amb-card amb-card--free" ""
            wfCard.setAttribute ("data-testid", "ambient-free")
            wfCard.appendChild (el "h3" "amb-card__title" (sprintf "Watch Free · %d" (List.length arb.FreeGames))) |> ignore
            let ul = el "ul" "amb-list" ""
            for (g, target) in arb.FreeGames |> List.truncate 3 do
                let li = el "li" "amb-item" ""
                match target.Url with
                | Some url ->
                    let a = document.createElement "a"
                    a.className <- "amb-link"
                    a.setAttribute ("href", url)
                    a.setAttribute ("target", "_blank")
                    a.setAttribute ("rel", "noopener noreferrer")
                    a.textContent <- formatMatchup g
                    li.appendChild a |> ignore
                | None ->
                    li.appendChild (el "span" "" (formatMatchup g)) |> ignore
                li.appendChild (el "span" "amb-meta" target.Label) |> ignore
                ul.appendChild li |> ignore
            wfCard.appendChild ul |> ignore
            let allLink = document.createElement "a"
            allLink.className <- "amb-all"
            allLink.setAttribute ("href", "#panel-watch-free")
            allLink.textContent <- "All Watch Free & My Services ↓"
            wfCard.appendChild allLink |> ignore
            mount.appendChild wfCard |> ignore

        // Card 4: The Skim + Stay Up Signal
        let edCard = el "section" "amb-card amb-card--skim" ""
        edCard.setAttribute ("data-testid", "ambient-skim")
        edCard.appendChild (el "h3" "amb-card__title" "Tonight's Skim") |> ignore
        edCard.appendChild (el "p" "amb-skim-text" skim.Text) |> ignore
        let hr = etHourAt (float (now.ToUnixTimeMilliseconds()))
        match Editorial.buildStayUpSignal now hr snaps with
        | Some su ->
            let suRow = el "div" "amb-stayup" (sprintf "Stay up: %s — %s" su.VerdictLabel su.Reason)
            edCard.appendChild suRow |> ignore
        | None -> ()
        mount.appendChild edCard |> ignore

        // Card 5: Quick Jump (desktop rail navigation)
        let navCard = el "nav" "amb-card amb-card--jumps" ""
        navCard.setAttribute ("aria-label", "Quick jump")
        navCard.setAttribute ("data-testid", "ambient-jumps")
        navCard.appendChild (el "h3" "amb-card__title" "Jump To") |> ignore
        let jumps = el "div" "amb-jumps" ""
        for (href, label) in
            [ ("#panel-scoreboard", "Scoreboard")
              ("#panel-field-pick", "Field's Pick")
              ("#panel-scout-pick", "Scout's Pick")
              ("#panel-deep-cuts", "Deep Cuts")
              ("#panel-desk-note", "Desk Briefs")
              ("#panel-pickem", "Pick'em")
              ("#panel-stats", "Stats")
              ("#panel-weather", "Weather")
              ("#panel-watch-free", "Watch Free") ] do
            let a = el "a" "amb-jump-pill" label
            a.setAttribute ("href", href)
            jumps.appendChild a |> ignore
        navCard.appendChild jumps |> ignore
        mount.appendChild navCard |> ignore

let render
    (mount: HTMLElement)
    (games: Game list)
    (snaps: LiveSnapshot list)
    (userServices: Set<Broadcast.Service>)
    (onJump: string -> unit)
    (preview: HTMLElement option) =
    renderAt mount DateTimeOffset.UtcNow games snaps userServices onJump preview
