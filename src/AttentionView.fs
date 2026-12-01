module AttentionView

open System
open Browser
open Browser.Types
open Desk
open Attention

// Compact single-line One to Watch (OTW) + "Coming Up" watch window bar.
//
// Stays hidden (`hidden`) when the slate is `Quiet` (e.g. all-final historical
// dates) so it adds zero clutter to the top of the page. When active, renders a
// single calm bar with named binary conditions (zero composite drama numbers),
// an inline jump link to the card, a Watch link when available, and up to 4
// upcoming kickoffs within 90 minutes.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private formatMatchup (g: Game) : string =
    match matchupParts g.Sport g.Home g.Away with
    | SingleLine text -> text
    | TwoSides(first, sep, second) -> first + sep + second

let private renderWatchLink (userServices: Set<Broadcast.Service>) (g: Game) : HTMLElement option =
    let target = Broadcast.resolveGame userServices g
    match target.Url with
    | Some url ->
        let a = document.createElement "a"
        a.className <- "attn-watch"
        a.setAttribute ("href", url)
        a.setAttribute ("target", "_blank")
        a.setAttribute ("rel", "noopener noreferrer")
        a.textContent <- if target.IsFreeOTA then sprintf "Watch free (%s)" target.Label else sprintf "Watch (%s)" target.Label
        Some a
    | None -> None

/// Renders the compact attention strip into `mount` at instant `now`.
let renderAt
    (mount: HTMLElement)
    (now: DateTimeOffset)
    (snaps: LiveSnapshot list)
    (userServices: Set<Broadcast.Service>)
    (onJump: string -> unit) =

    let report = evaluate now snaps
    mount.innerHTML <- ""
    let tag = bannerTag report.Banner
    mount.setAttribute ("data-otw-state", tag.ToLowerInvariant())

    match report.Banner with
    | Quiet ->
        mount.setAttribute ("hidden", "")
    | _ ->
        mount.removeAttribute "hidden"

        let mainRow = el "div" "attn-main" ""
        let badge = el "span" (sprintf "attn-badge attn-badge--%s" (tag.ToLowerInvariant())) tag
        badge.setAttribute ("data-testid", "otw-badge")
        mainRow.appendChild badge |> ignore

        let appendGameJump (g: Game) =
            let btn = el "button" "attn-matchup" (formatMatchup g)
            btn.setAttribute ("type", "button")
            btn.addEventListener ("click", fun _ -> onJump g.Id)
            mainRow.appendChild btn |> ignore
            // Inspect game →: the One to Watch strip opens that game's Dossier (owner 2026-11-30).
            let inspect = el "button" "attn-inspect" "Inspect game →"
            inspect.setAttribute ("type", "button")
            inspect.setAttribute ("data-testid", "otw-inspect")
            inspect.addEventListener ("click", fun _ -> Scoreboard.inspectHook g.Id)
            mainRow.appendChild inspect |> ignore

        match report.Banner with
        | Fire(g, conds) ->
            appendGameJump g
            let reasonText = conds |> List.map conditionLabel |> String.concat " · "
            let why = el "span" "attn-reason" reasonText
            why.setAttribute ("data-testid", "otw-reason")
            mainRow.appendChild why |> ignore
            match renderWatchLink userServices g with
            | Some link -> mainRow.appendChild link |> ignore
            | None -> ()
        | Live(g, liveCount) ->
            appendGameJump g
            let detail =
                if liveCount = 1 then "in play"
                else sprintf "in play (+%d other live)" (liveCount - 1)
            mainRow.appendChild (el "span" "attn-reason" detail) |> ignore
            match renderWatchLink userServices g with
            | Some link -> mainRow.appendChild link |> ignore
            | None -> ()
        | Soon(g, mins) ->
            appendGameJump g
            mainRow.appendChild (el "span" "attn-reason" (sprintf "starts in %dm" mins)) |> ignore
            match renderWatchLink userServices g with
            | Some link -> mainRow.appendChild link |> ignore
            | None -> ()
        | Tonight(g, count) ->
            appendGameJump g
            let detail =
                if count = 1 then "up next"
                else sprintf "up next (%d scheduled)" count
            mainRow.appendChild (el "span" "attn-reason" detail) |> ignore
            match renderWatchLink userServices g with
            | Some link -> mainRow.appendChild link |> ignore
            | None -> ()
        | Quiet -> ()

        mount.appendChild mainRow |> ignore

        // Compact "Coming Up" strip (up to 4 games starting within 90m)
        let soonItems = report.ComingUp |> List.truncate 4
        if not (List.isEmpty soonItems) then
            let upRow = el "div" "attn-upcoming" ""
            upRow.setAttribute ("data-testid", "watch-window")
            upRow.appendChild (el "span" "attn-upcoming__label" "Coming up:") |> ignore
            for (g, mins) in soonItems do
                let btn = el "button" "attn-upcoming__item" (sprintf "%s (%dm)" (formatMatchup g) mins)
                btn.setAttribute ("type", "button")
                btn.addEventListener ("click", fun _ -> onJump g.Id)
                upRow.appendChild btn |> ignore
            mount.appendChild upRow |> ignore

let render
    (mount: HTMLElement)
    (snaps: LiveSnapshot list)
    (userServices: Set<Broadcast.Service>)
    (onJump: string -> unit) =
    renderAt mount DateTimeOffset.UtcNow snaps userServices onJump
