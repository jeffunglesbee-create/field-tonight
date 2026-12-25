module CfbMapView

// The zone map as a card disclosure and as a Dossier block (`CfbMap.fs` holds the numbers and words). The card's is drawn when first opened, so a closed card's text is unchanged.
// Pull only: the maps arrived with the slate; opening asks for nothing.

open Browser.Dom
open Browser.Types

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private row (label: string) (className: string) (cells: CfbMap.Cell list) (got: float list option) : HTMLElement =
    let tr = el "tr" className ""
    let th = el "th" "" label
    th.setAttribute ("scope", "row")
    tr.appendChild th |> ignore
    for i, c in List.indexed cells do
        let td = el "td" (CfbMap.tint c.Points) ""
        td.setAttribute ("data-zone", c.Zone)
        td.appendChild (el "b" "" (CfbMap.percent c.Share)) |> ignore
        td.appendChild (el "small" "" (CfbMap.signed c.Points)) |> ignore
        match got with
        | Some shares -> td.appendChild (el "span" "zm-got" (CfbMap.gotCell (List.item i shares))) |> ignore
        | None -> ()
        tr.appendChild td |> ignore
    tr

/// One offense as a field seen from behind it: deep passes on top, short passes under them, runs below the line.
let private teamBlock (m: CfbMap.GameMap) (t: CfbMap.Team) : HTMLElement =
    let block = el "div" "zm-team" ""
    block.setAttribute ("data-team", t.Name)
    block.appendChild (el "h4" "" (t.Name + " offense")) |> ignore
    block.appendChild (el "p" "zm-lead" (CfbMap.headline m t)) |> ignore
    let table = el "table" "zm-grid" ""
    let head = el "tr" "" ""
    head.appendChild (el "td" "zm-corner" "") |> ignore
    for side in [ "Left"; "Middle"; "Right" ] do
        let th = el "th" "" side
        th.setAttribute ("scope", "col")
        head.appendChild th |> ignore
    table.appendChild head |> ignore
    let passes = CfbMap.passCells m t
    let got = m.Actual |> Option.bind (fun a -> Map.tryFind t.Name a.Teams)
    table.appendChild (row "Deep pass" "" (List.skip 3 passes) (got |> Option.map (fun g -> List.skip 3 g.Pass))) |> ignore
    table.appendChild (row "Short pass" "" (List.take 3 passes) (got |> Option.map (fun g -> List.take 3 g.Pass))) |> ignore
    table.appendChild (row "Run" "zm-run" (CfbMap.runCells m t) (got |> Option.map (fun g -> g.Run))) |> ignore
    block.appendChild table |> ignore
    block.appendChild (el "p" "zm-n" (CfbMap.playsLine t)) |> ignore
    match got with
    | Some g -> block.appendChild (el "p" "zm-n zm-got-n" (CfbMap.gotLine g)) |> ignore
    | None -> ()
    block

/// The key, each offense's block and the note: what both places draw.
let private fill (body: HTMLElement) (m: CfbMap.GameMap) : unit =
    body.appendChild (el "p" "zm-key" (CfbMap.key m)) |> ignore
    for t in m.Teams do
        body.appendChild (teamBlock m t) |> ignore
    body.appendChild (el "p" "zm-note" (CfbMap.note m)) |> ignore

/// The Dossier's zone map block, or none. Drawn open, not as a disclosure: the Dossier is rebuilt whenever a live reading lands, which would close one.
let dossierBlock (map: CfbMap.GameMap option) : HTMLElement option =
    match map with
    | None -> None
    | Some m ->
        let block = el "div" "dossier__block dossier__zonemap" ""
        block.setAttribute ("data-testid", "dossier-zonemap")
        block.appendChild (el "h3" "dossier__h" "Zone map") |> ignore
        fill block m
        Some block

/// The card's zone map element, or none when no map was made for this game (nothing is drawn in its place).
let affordance (map: CfbMap.GameMap option) : HTMLElement option =
    match map with
    | None -> None
    | Some m ->
        let details = el "details" "desk-card__zonemap" ""
        details.setAttribute ("data-zonemap", m.GameId)
        let summary = el "summary" "desk-card__zonemap-summary" "Show zone map"
        details.appendChild summary |> ignore
        let body = el "div" "desk-card__zonemap-body" ""
        details.appendChild body |> ignore
        let drawn = ref false
        details.addEventListener("toggle", fun _ ->
            let isOpen = details.hasAttribute "open"
            summary.textContent <- if isOpen then "Hide zone map" else "Show zone map"
            if isOpen && not drawn.Value then
                drawn.Value <- true
                fill body m)
        // No stopPropagation: the card's own tap handlers already ignore anything inside a `details` (Scoreboard's `isInteractiveTarget`), and the page's keys (lenses, Escape) keep working here.
        Some details
