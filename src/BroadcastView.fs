module BroadcastView

open Browser
open Browser.Types
open Desk
open Broadcast

// "Watch Free Tonight" arbitrage panel + inline "My Services" selector.
//
// Follows field-tonight's collapse contract: if no game on the viewed slate
// carries a broadcast outlet, sets `data-collapse` with the reason rather than
// leaving a blank container.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private formatMatchup (g: Game) : string =
    match matchupParts g.Sport g.Home g.Away with
    | SingleLine text -> text
    | TwoSides(first, sep, second) -> first + sep + second

let private plural (n: int) (one: string) (many: string) =
    if n = 1 then sprintf "1 %s" one else sprintf "%d %s" n many

/// Renders the Watch Free Tonight panel. Reactive callers re-invoke this inside
/// a Solid effect whenever `userServices` changes, keeping the summary, free
/// game links, best-add recommendation, and card Watch links in lockstep.
let render
    (mount: HTMLElement)
    (games: Game list)
    (userServices: Set<Service>)
    (storageErr: string option)
    (onToggle: Service -> unit) =

    let report = arbitrageReport userServices games
    // This panel is redrawn whole on every toggle. Read what the viewer was in the middle of BEFORE the mount is cleared, and put it back after: whether
    // `My services` was open (switching on a second service must not mean opening it again) and which checkbox had the keyboard focus (a redraw drops it).
    let wasOpen =
        match mount.querySelector "details.wf-services" with
        | null -> false
        | d -> d.hasAttribute "open"
    let focusedService =
        match document.activeElement with
        | null -> None
        | a ->
            if mount.contains a then
                match a.getAttribute "data-service" with
                | null -> None
                | key -> Some key
            else None
    mount.innerHTML <- ""

    if report.TotalWithBroadcast = 0 then
        mount.setAttribute ("data-collapse", "no broadcast outlets listed on this slate")
    else
        mount.removeAttribute "data-collapse"

        let head = el "div" "wf-head" ""
        head.appendChild (el "h2" "wf-title" "Watch Free Tonight") |> ignore

        let summaryParts =
            [ if not (List.isEmpty report.FreeGames) then
                  sprintf "%s free OTA" (plural (List.length report.FreeGames) "game" "games")
              if not (List.isEmpty report.CoveredGames) then
                  sprintf "%s in your services" (plural (List.length report.CoveredGames) "game" "games")
              if not (List.isEmpty report.MissedGames) then
                  sprintf "%s on other services" (plural (List.length report.MissedGames) "game" "games")
              if not (List.isEmpty report.RegionalGames) then
                  sprintf "%s regional only" (plural (List.length report.RegionalGames) "game" "games") ]

        let summaryText =
            if List.isEmpty summaryParts then
                sprintf "%s with unmapped outlets" (plural report.TotalWithBroadcast "game" "games")
            else
                String.concat " · " summaryParts

        let summary = el "div" "wf-summary" summaryText
        summary.setAttribute ("data-testid", "watch-free-summary")
        head.appendChild summary |> ignore
        mount.appendChild head |> ignore

        match storageErr with
        | Some err ->
            let note = el "div" "pk-storage-err" (sprintf "Service preferences not saved (%s) — keeping for this session only." err)
            mount.appendChild note |> ignore
        | None -> ()

        // Free OTA game chips with direct watch links
        if not (List.isEmpty report.FreeGames) then
            let freeRow = el "div" "wf-free-list" ""
            freeRow.setAttribute ("data-testid", "watch-free-games")
            for (g, target) in report.FreeGames do
                let item =
                    match target.Url with
                    | Some url ->
                        let a = document.createElement "a"
                        a.className <- "wf-free-chip"
                        a.setAttribute ("href", url)
                        a.setAttribute ("target", "_blank")
                        a.setAttribute ("rel", "noopener noreferrer")
                        a
                    | None ->
                        el "span" "wf-free-chip" ""
                item.appendChild (el "span" "wf-free-badge" "FREE OTA") |> ignore
                item.appendChild (el "span" "wf-free-matchup" (formatMatchup g)) |> ignore
                item.appendChild (el "span" "wf-free-net" target.Label) |> ignore
                freeRow.appendChild item |> ignore
            mount.appendChild freeRow |> ignore

        // THE TWO OTHER BUCKETS (owner 2026-11-30: Lens 4 groups the slate into Free over the air, Included with your services, Requires additional service). The free
        // games are the chips above; these list the games the viewer's services cover and the ones that need another service, by name, so a service switched on or off
        // moves games between them on the spot.
        let bucket (title: string) (testId: string) (items: (Game * WatchTarget) list) =
            if not (List.isEmpty items) then
                let sec = el "div" "wf-bucket" ""
                sec.setAttribute ("data-testid", testId)
                sec.appendChild (el "h3" "wf-bucket__title" (sprintf "%s · %d" title (List.length items))) |> ignore
                let ul = el "ul" "wf-bucket__list" ""
                for (g, target) in items do
                    ul.appendChild (el "li" "wf-bucket__item" (sprintf "%s · %s" (formatMatchup g) target.Label)) |> ignore
                sec.appendChild ul |> ignore
                mount.appendChild sec |> ignore
        bucket "Included with your services" "watch-bucket-included" report.CoveredGames
        bucket "Requires an additional service" "watch-bucket-additional" report.MissedGames

        // Best single service to add for uncovered games
        match report.BestServiceToAdd with
        | Some recSvc ->
            let recRow = el "div" "wf-best-add" ""
            recRow.setAttribute ("data-testid", "watch-best-add")
            let text =
                sprintf "Best add tonight: %s ($%.2f/mo) — covers %s"
                    recSvc.Label
                    recSvc.MonthlyUsd
                    (plural recSvc.GamesCovered "uncovered game" "uncovered games")
            let link = document.createElement "a"
            link.className <- "wf-best-add__link"
            link.setAttribute ("href", recSvc.Url)
            link.setAttribute ("target", "_blank")
            link.setAttribute ("rel", "noopener noreferrer")
            link.textContent <- text
            recRow.appendChild link |> ignore
            mount.appendChild recRow |> ignore
        | None -> ()

        // Inline collapsible "My Services" selector (keeps single-page flow)
        let details = document.createElement "details"
        details.className <- "wf-services"
        let selectedCount = Set.count userServices
        let sumLabel =
            if selectedCount = 0 then "My services (none selected)"
            else sprintf "My services (%d selected)" selectedCount
        details.appendChild (el "summary" "wf-services__summary" sumLabel) |> ignore

        let grid = el "div" "wf-services__grid" ""
        for svc in allSelectableServices do
            let info = serviceInfo svc
            let lbl = document.createElement "label"
            lbl.className <- "wf-svc-opt"
            let cb = document.createElement "input" :?> HTMLInputElement
            cb.``type`` <- "checkbox"
            cb.``checked`` <- Set.contains svc userServices
            cb.setAttribute ("data-service", info.Key)
            cb.addEventListener ("change", fun _ -> onToggle svc)
            lbl.appendChild cb |> ignore
            let priceText =
                match info.MonthlyUsd with
                | Some usd -> sprintf "%s ($%.2f)" info.Label usd
                | None -> info.Label
            lbl.appendChild (document.createTextNode (" " + priceText)) |> ignore
            grid.appendChild lbl |> ignore

        details.appendChild grid |> ignore
        if wasOpen then details.setAttribute ("open", "")
        mount.appendChild details |> ignore
        match focusedService with
        | Some key ->
            match mount.querySelector (sprintf "input[data-service=\"%s\"]" key) with
            | null -> ()
            | input -> (input :?> HTMLElement).focus ()
        | None -> ()

/// THE GLOBAL MY TV BAR (masthead `My TV (N)` button -> this popover). The same services as the `My services` card in the Watch Free lens, one compact row of checkboxes,
/// wired to the same toggle and the same storage, so switching one on here moves games between buckets, badges and watch links everywhere at once. Redrawn whole on every change,
/// so it puts the keyboard focus back where it was.
let renderMyTvBar (mount: HTMLElement) (userServices: Set<Service>) (storageErr: string option) (onToggle: Service -> unit) =
    let focused =
        match document.activeElement with
        | null -> None
        | a -> if mount.contains a then (match a.getAttribute "data-service" with | null -> None | key -> Some key) else None
    mount.innerHTML <- ""
    mount.appendChild (el "span" "mytv__note" "Free over-the-air is always included.") |> ignore
    for svc in allSelectableServices do
        let info = serviceInfo svc
        let lbl = document.createElement "label"
        lbl.className <- "wf-svc-opt"
        let cb = document.createElement "input" :?> HTMLInputElement
        cb.``type`` <- "checkbox"
        cb.``checked`` <- Set.contains svc userServices
        cb.setAttribute ("data-service", info.Key)
        cb.addEventListener ("change", fun _ -> onToggle svc)
        lbl.appendChild cb |> ignore
        lbl.appendChild (document.createTextNode (" " + info.Label)) |> ignore
        mount.appendChild lbl |> ignore
    match storageErr with
    | Some err -> mount.appendChild (el "span" "pk-storage-err" (sprintf "Not saved (%s): kept for this session only." err)) |> ignore
    | None -> ()
    match document.getElementById "mytv-toggle" with
    | null -> ()
    | btn -> btn.textContent <- sprintf "My TV (%d)" (Set.count userServices)
    match focused with
    | Some key ->
        match mount.querySelector (sprintf "input[data-service=\"%s\"]" key) with
        | null -> ()
        | input -> (input :?> HTMLElement).focus ()
    | None -> ()
