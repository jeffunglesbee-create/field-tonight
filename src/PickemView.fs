module PickemView

open Browser.Types
open Browser
open Desk
open Pickem

// The Pick'em panel: sport sub-tabs, one row per game, two side buttons.
//
// Rendered from the production screen. Two things there are treated as findings
// rather than copied.
//
// THE WRAP. On that screen the "Rockies @ Diamondbacks" row pushes its PENDING
// chip onto a second line, while every other row keeps it inline — the two long
// team names overflow the row and the chip is what gives way. The rows here are
// a CSS grid with fixed tracks, so the chip column cannot be squeezed by a long
// name. A layout that degrades on the longest real value is the kind of thing
// that only shows up on the one night the fixture list is unkind.
//
// THE TWO NUMBERS. Chips count games; the banner counts picks. On the
// production screen those were 18 and 12, both correct, with nothing saying
// which was which. Both come from one `Summary` here and each is labelled.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private child (parent: HTMLElement) (node: HTMLElement) =
    parent.appendChild node |> ignore
    node

let private statusChip (status: PickStatus) =
    // Every case named. Adding a sixth PickStatus must fail here rather than
    // render as a blank chip.
    let label, className =
        match status with
        | NotPicked -> "NO PICK", "pk-chip pk-chip--none"
        | Pending _ -> "PENDING", "pk-chip pk-chip--pending"
        | Live _ -> "LIVE", "pk-chip pk-chip--live"
        | Undecidable _ -> "DRAWN", "pk-chip pk-chip--drawn"
        | Decided(_, verdict) ->
            if verdictIsCorrect verdict then "CORRECT", "pk-chip pk-chip--right"
            else "WRONG", "pk-chip pk-chip--wrong"
    el "span" className label

let private pickedSide (status: PickStatus) =
    match status with
    | NotPicked -> None
    | Pending side | Live side | Undecidable side | Decided(side, _) -> Some side

/// The served moneyline for one side, closing preferred over opening
/// (`Desk.bestOdds`). The market's own number, not a derived one.
let private lineFor (game: Game) (side: Side) : (string * string) option =
    match bestOdds game with
    | None -> None
    | Some o ->
        let snapshot =
            match game.ClosingOdds with
            | Decoded _ -> "closing moneyline"
            | _ -> "opening moneyline"
        match side with
        | Home -> o.MoneylineHome
        | Away -> o.MoneylineAway
        |> Option.map (fun ml -> moneylineText ml, snapshot)

/// One game row. `onPick` is called with the chosen side, and only while the
/// pick is open.
let private renderRow (mount: HTMLElement) (game: Game) (status: PickStatus) (isOpen: bool) (onPick: Side -> unit) =
    let row = child mount (el "div" "pk-row" "")
    row.setAttribute ("data-game", game.Id)

    let m = child row (el "div" "pk-row__matchup" "")
    child m (Scoreboard.gameJumpLink game.Id (matchupText game.Sport game.Home game.Away)) |> ignore

    let sides = child row (el "div" "pk-row__sides" "")
    // The buttons go through the SAME ordering function as the label, carrying
    // the side along with the name, so the two cannot disagree.
    //
    // The first version re-derived the order with its own `if`, and got it
    // backwards: the label read "Rockies @ Diamondbacks" while the left button
    // was Diamondbacks. That is precisely the failure `presentByMatchup`'s own
    // comment was written about — "names in one order, numbers in the other ...
    // internally consistent before the fix and transposed after it" — reached
    // from a third direction. Anything ordered beside a matchup has to come
    // from this function, not from a rule that agrees with it today.
    match presentByMatchup game.Sport (Home, game.Home) (Away, game.Away) with
    | Contest(firstSide, secondSide) ->
        for side, name in [ firstSide; secondSide ] do
            let button = child sides (el "button" "pk-side" name)
            button.setAttribute ("type", "button")
            match lineFor game side with
            | Some(text, snapshot) ->
                let line = child button (el "span" "pk-side__line" text)
                line.setAttribute ("title", snapshot)
                button.setAttribute ("aria-label", sprintf "%s, %s %s" name snapshot text)
            | None -> ()
            // Locked once the game is under way: a side picked with the score
            // in view is not a pick. Disabled, so it is neither clickable nor
            // announced as actionable.
            if not isOpen then button.setAttribute ("disabled", "")
            let chosen = pickedSide status = Some side
            if chosen then button.classList.add "pk-side--chosen"
            // The pressed state is the whole meaning of this control, so it is
            // announced rather than only coloured.
            button.setAttribute ("aria-pressed", (if chosen then "true" else "false"))
            button.addEventListener ("click", fun _ -> if isOpen then onPick side)
    | Event _ ->
        // No buttons, and the reason stated rather than an empty cell. A pick
        // is a choice between two sides; an event has none, so there is nothing
        // here that could be picked and no `Side` value that would mean
        // anything. Rendering two disabled buttons would be worse — it would
        // draw the contest this case exists to deny.
        child sides (el "span" "pk-side--none" "no sides to pick — this is an event") |> ignore

    child row (statusChip status) |> ignore

/// Re-focus the current chip after a re-render.
///
/// `render` rebuilds the panel, which destroys the focused element — so a
/// second arrow key went to `body` and did nothing. The chips passed a
/// one-arrow-press test and were unusable on the second, which is the sharper
/// version of the bug they were meant to fix: keyboard support that works once
/// is not keyboard support.
let private refocusSelectedChip (mount: HTMLElement) =
    match mount.querySelector ".pk-sport[aria-selected=\"true\"]" with
    | null -> ()
    | node -> (node :?> HTMLElement).focus ()

/// The whole panel. Re-rendered on every pick, which is cheap at slate size and
/// keeps the banner, the chip counts and the rows from ever disagreeing.
let mutable private selectedSport : Sport option = None
let mutable private memoryPicks : Map<string, Map<string, Side>> = Map.empty

/// The sport tab currently selected in Pick'em, preserved across live-poll refreshes.
let currentSport () : Sport option = selectedSport

/// Toggle one side of one game and save it (to storage, with the session copy as the fallback). The ONE place a pick changes: the panel and the Dossier both come here, so they cannot
/// disagree. Returns the storage error, if any.
let private applyPick (date: string) (picks: Map<string, Side>) (game: Game) (side: Side) : string option =
    let current = Map.tryFind game.Id picks
    let next =
        if current = Some side then Map.remove game.Id picks
        else Map.add game.Id side picks
    memoryPicks <- Map.add date next memoryPicks
    match trySavePicks date next with
    | Ok () -> None
    | Error why -> Some(sprintf "Could not save pick to browser storage (%s) — kept for this session only." why)

/// The Dossier's Quick Pick'em: the same row the Pick'em panel draws, for ONE game, on the same storage and the same lock (`pickOpen`). None for an event with no two sides to pick.
let quickPick (date: string) (game: Game) (state: GameState) (kickoffPassed: bool) (onChanged: unit -> unit) : HTMLElement option =
    match presentByMatchup game.Sport (Home, game.Home) (Away, game.Away) with
    | Event _ -> None
    | Contest _ ->
        let picks = match tryLoadPicks date with Ok m -> m | Error _ -> Map.tryFind date memoryPicks |> Option.defaultValue Map.empty
        let holder = el "div" "pk-quick" ""
        holder.setAttribute ("data-testid", "dossier-quickpick")
        renderRow holder game (statusOf state (Map.tryFind game.Id picks)) (pickOpen kickoffPassed state) (fun side ->
            applyPick date picks game side |> ignore
            onChanged ())
        Some holder

let rec private renderInner
    (mount: HTMLElement)
    (date: string)
    (games: Game list)
    (activeSport: Sport option)
    (states: Map<string, GameState>)
    (storageNotice: string option) =
    mount.innerHTML <- ""
    let panel = child mount (el "div" "pick-panel" "")
    child panel (el "h2" "" "Pick'em") |> ignore
    child panel (el "p" "pick-panel__what"
                    ("Your own pick, one side per game. Not an editorial recommendation — "
                     + "Field's Pick and Scout's Pick are FIELD's opinions; this one is yours.")) |> ignore

    let picks, loadNotice =
        match tryLoadPicks date with
        | Ok m -> m, None
        | Error why ->
            let fallback = Map.tryFind date memoryPicks |> Option.defaultValue Map.empty
            fallback, Some(sprintf "Browser storage unavailable (%s) — picks kept for this session only." why)

    match storageNotice |> Option.orElse loadNotice with
    | Some msg ->
        let notice = child panel (el "p" "pk-storage-err" msg)
        notice.setAttribute ("role", "status")
    | None -> ()

    let stateFor (g: Game) = Map.tryFind g.Id states |> Option.defaultWith (fun () -> gameState g)
    let statusFor (g: Game) = statusOf (stateFor g) (Map.tryFind g.Id picks)

    // The banner counts EVERY game on the slate, not the selected sport's. The
    // production line says "your real picks" without qualification, and scoping
    // it to one tab would make the number change as you browse.
    let summary = summarise (games |> List.map statusFor)
    child panel (el "div" "pk-banner" (summaryLine summary)) |> ignore

    let bySport =
        games
        |> List.groupBy (fun g -> g.Sport)
        |> List.sortBy (fun (sport, _) -> (sportMeta sport).Label)

    let selected =
        match activeSport with
        | Some sport when bySport |> List.exists (fun (s, _) -> s = sport) -> Some sport
        | _ -> bySport |> List.tryHead |> Option.map fst
    selectedSport <- selected

    // Sport chips. A count sits on each, and the banner above says what IT
    // counts, so the two numbers are never presented as the same population.
    let chips = child panel (el "div" "pk-sports" "")
    chips.setAttribute ("role", "tablist")
    chips.setAttribute ("aria-label", "Sport")
    for sport, sportGames in bySport do
        let meta = sportMeta sport
        let chip = child chips (el "button" "pk-sport" "")
        chip.setAttribute ("type", "button")
        chip.setAttribute ("role", "tab")
        let isSelected = selected = Some sport
        chip.setAttribute ("aria-selected", (if isSelected then "true" else "false"))
        chip.setAttribute ("tabindex", (if isSelected then "0" else "-1"))
        if isSelected then chip.classList.add "pk-sport--on"
        // An unmodelled sport is said, not silently rendered under a guess —
        // the same rule the slate follows.
        let label = if meta.Modelled then meta.Label else meta.Label + " (unmodelled)"
        child chip (el "span" "" label) |> ignore
        child chip (el "span" "pk-sport__count" (string (List.length sportGames))) |> ignore
        chip.addEventListener ("click", fun _ -> renderInner mount date games (Some sport) states None)
        // Arrow keys, like the top-level tablist. These chips carried role and
        // aria-selected from the start but responded to clicks only, which is a
        // tablist in appearance and a row of buttons in use — the exact gap
        // tab-check exists to close one level up. Wraps rather than clamps, so
        // the last arrow press does something.
        chip.addEventListener ("keydown", fun ev ->
            let sports = bySport |> List.map fst
            let index = sports |> List.findIndex (fun s -> s = sport)
            let count = List.length sports
            let go target =
                ev.preventDefault ()
                renderInner mount date games (Some target) states None
                refocusSelectedChip mount
            let move delta = go sports.[((index + delta) % count + count) % count]
            match (ev :?> Browser.Types.KeyboardEvent).key with
            | "ArrowRight" -> move 1
            | "ArrowLeft" -> move -1
            | "Home" -> go (List.head sports)
            | "End" -> go (List.last sports)
            | _ -> ())

    child panel (el "p" "pk-legend"
                    (sprintf "Chips count games in each sport (%d total). The line above counts picks (%d)."
                             summary.Games summary.Picked)) |> ignore

    let rows = child panel (el "div" "pk-rows" "")
    match selected with
    | None -> child panel (el "p" "pick-empty" "No games on this slate to pick.") |> ignore
    | Some sport ->
        let sportGames = bySport |> List.tryFind (fun (s, _) -> s = sport)
        match sportGames with
        | None -> ()
        | Some(_, gs) ->
            // Three groups, in the order a slate runs: open, under way, settled.
            // Each says how many it holds, so an empty group is visible as 0
            // rather than missing.
            let kickoffPassed (g: Game) = startTimePassed g
            let grouped =
                gs |> List.groupBy (fun g -> groupOf (kickoffPassed g) (stateFor g)) |> Map.ofList
            for group in [ Open; UnderWay; Settled ] do
              let members = grouped |> Map.tryFind group |> Option.defaultValue []
              if not members.IsEmpty then
                let heading = child rows (el "h3" "pick-panel__what pk-group" (sprintf "%s · %d" (groupLabel group) (List.length members)))
                heading.setAttribute ("data-group", (match group with Open -> "open" | UnderWay -> "under-way" | Settled -> "settled"))
              for game in members |> List.sortBy (fun g -> g.Id) do
                let isOpen = pickOpen (kickoffPassed game) (stateFor game)
                renderRow rows game (statusFor game) isOpen (fun side ->
                    // Clicking the chosen side again clears it. Without that,
                    // a misclick is permanent, and "no pick" is a state the
                    // model already has.
                    let saveErr = applyPick date picks game side
                    renderInner mount date games (Some sport) states saveErr)

    // Season Ledger: aggregates all saved localStorage pick dates with export/import.
    let ledger = child panel (el "details" "pk-ledger" "")
    match tryLoadSeasonLedger () with
    | Error why ->
        child ledger (el "summary" "pk-ledger__summary" "Season ledger (storage unavailable)") |> ignore
        child ledger (el "p" "pk-storage-err" why) |> ignore
    | Ok entries ->
        let totalPicks = entries |> List.sumBy (fun (_, m) -> Map.count m)
        child ledger (el "summary" "pk-ledger__summary" (sprintf "Season ledger · %d date(s) · %d pick(s)" (List.length entries) totalPicks)) |> ignore
        let body = child ledger (el "div" "pk-ledger__body" "")
        for (d, m) in entries |> List.truncate 14 do
            child body (el "div" "pk-ledger__row" (sprintf "%s — %d pick(s)" d (Map.count m))) |> ignore
        let actions = child body (el "div" "pk-ledger__actions" "")
        let ioArea = child body (el "textarea" "pk-ledger__io" "") :?> Browser.Types.HTMLTextAreaElement
        ioArea.placeholder <- "Exported picks appear here; paste backup lines here to import."
        ioArea.rows <- 3
        let expBtn = child actions (el "button" "sb-toggle" "Export picks")
        expBtn.setAttribute ("type", "button")
        expBtn.addEventListener ("click", fun _ -> ioArea.value <- serializeLedger entries)
        let impBtn = child actions (el "button" "sb-toggle" "Import picks")
        impBtn.setAttribute ("type", "button")
        impBtn.addEventListener ("click", fun _ ->
            let parsed = parseLedger ioArea.value
            for (d, m) in parsed do
                trySavePicks d m |> ignore
            renderInner mount date games activeSport states None)

let renderWithStates (mount: HTMLElement) (day: FieldDay.FieldDay) (games: Game list) (activeSport: Sport option) (states: Map<string, GameState>) =
    renderInner mount (FieldDay.iso day) games activeSport states None

let render (mount: HTMLElement) (day: FieldDay.FieldDay) (games: Game list) (activeSport: Sport option) =
    renderInner mount (FieldDay.iso day) games activeSport Map.empty None
