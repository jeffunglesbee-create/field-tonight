module PickView

open Browser.Types
open Browser
open Desk
open Pick
open Scout

// Rendering for the two pick surfaces.
//
// They live in one module because the single most important thing about them is
// the contrast, and splitting them into two files would make it easy to render
// one and forget the other's caption. Each panel states what it is FOR before
// it states what it chose:
//
//   Field's Pick  ranks the whole slate. "national broadcast" is a POSITIVE
//                 reason in the live data. It is the marquee game.
//   Scout's Pick  disqualifies national games outright. It is the hidden one.
//
// Show both without captions and the page is presenting two contradictory
// recommendations as one opinion.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    // No downcast: Fable.Browser.Dom types createElement as HTMLElement
    // already, and `:?>` here is warning FS0067 ("this type test will always
    // hold") — which the zero-warning gate treats as a build failure.
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private child (parent: HTMLElement) (node: HTMLElement) =
    parent.appendChild node |> ignore
    node

let private reasonChips (reasons: string list) =
    let row = el "div" "pick-reasons" ""
    // The reasons are the displayable half. Each is a single-dimension
    // statement — "tight line (1.5)", "prime time" — which is exactly what
    // ADR-002 permits: the evidence, not the composite that weighs it.
    for reason in reasons do
        child row (el "span" "pick-reason" reason) |> ignore
    row

/// Compact 1-line scouting & watch-action footer shared across Field's Pick,
/// Scout's Pick, and Deep Cuts. Single-dimension factual chips only (ADR-002 clean):
/// Stakes, Market Tilt, Park/Venue, and direct Watch link from Broadcast.resolveGame.
let private scoutingFooter (userServices: Set<Broadcast.Service>) (g: Game) : HTMLElement option =
    let chips = ResizeArray<HTMLElement>()
    match Editorial.roundBadgeText g with
    | Some badge -> chips.Add (el "span" "pick-reason pick-reason--stakes" badge)
    | None -> ()
    match winProbability g with
    | TwoWayWP tw ->
        let hp = float (Units.toPct (Market.twoWayHome tw))
        let ap = float (Units.toPct (Market.twoWayAway tw))
        let favPct = max hp ap
        let favName = if hp >= ap then g.Home else g.Away
        let txt =
            if favPct <= 53.0 then sprintf "Coin-flip (%.0f/%.0f)" hp ap
            elif favPct >= 70.0 then sprintf "%s %.0f%%" favName favPct
            else sprintf "%s %.0f%%" favName favPct
        chips.Add (el "span" "pick-reason" txt)
    | ThreeWayWP tw ->
        let hp = float (Units.toPct (Market.threeWayHome tw))
        let dp = float (Units.toPct (Market.threeWayDraw tw))
        let ap = float (Units.toPct (Market.threeWayAway tw))
        let favPct = max hp ap
        let favName = if hp >= ap then g.Home else g.Away
        chips.Add (el "span" "pick-reason" (sprintf "%s %.0f%% · Draw %.0f%%" favName favPct dp))
    | ThreeWayDrawMissing | NoWinProbability -> ()
    match g.Venue |> Option.bind Scouting.tryParkByVenue with
    | Some pf ->
        let dev = Scouting.runsDeviation pf
        let sign = if dev = 0 then "0%" else sprintf "%+d%%" dev
        chips.Add (el "span" "pick-reason" (sprintf "%s (%s runs)" (Scouting.venueOf pf) sign))
    | None ->
        match g.Venue |> Option.bind Venues.tryFind with
        | Some v ->
            let cover =
                match Weather.roofState v.Roof with
                | Weather.PlayedInTheOpen -> "open air"
                | Weather.Covered -> "fixed roof"
                | Weather.UnknownRoofState -> "retractable"
            chips.Add (el "span" "pick-reason" (sprintf "%s · %s" v.Name cover))
        | None -> ()
    let target = Broadcast.resolveGame userServices g
    match target.Url with
    | Some url ->
        let a = document.createElement "a"
        a.className <- if target.IsFreeOTA then "pick-watch-link pick-watch-link--free" else "pick-watch-link"
        a.setAttribute ("href", url)
        a.setAttribute ("target", "_blank")
        a.setAttribute ("rel", "noopener noreferrer")
        a.textContent <- if target.IsFreeOTA then sprintf "Watch free (%s)" target.Label else sprintf "Watch (%s)" target.Label
        chips.Add a
    | None when target.Label <> "" ->
        chips.Add (el "span" "pick-reason" target.Label)
    | _ -> ()
    if chips.Count = 0 then None
    else
        let row = el "div" "pick-scouting" ""
        row.setAttribute ("data-testid", "pick-scouting")
        for c in chips do row.appendChild c |> ignore
        Some row

// ---------------------------------------------------------------------------
// Field's Pick
// ---------------------------------------------------------------------------

let renderFieldPickWith (mount: HTMLElement) (games: Game list) (userServices: Set<Broadcast.Service>) (outcome: PickOutcome) =
    mount.innerHTML <- ""
    // The one-page view collapses a section with nothing to show to one line that says why (index.html, `data-collapse`). Set from the
    // outcome, never from the rendered prose.
    mount.removeAttribute "data-collapse"
    let panel = child mount (el "div" "pick-panel" "")
    child panel (el "h2" "" "Field's Pick") |> ignore
    child panel (el "p" "pick-panel__what"
                    ("The marquee game, ranked across the whole slate. A national broadcast "
                     + "counts IN ITS FAVOUR here — this is the opposite of Scout's Pick.")) |> ignore

    match outcome with
    | NoPickSection ->
        mount.setAttribute ("data-collapse", "no pick section in this payload")
        // Deliberately not "no pick tonight". An absent section means the
        // analytics run has not produced one, which is a pipeline fact, not an
        // editorial one.
        child panel (el "p" "pick-empty"
                        "No pick section in this payload. The analytics bundle either has not run for this date or predates the ranked field.") |> ignore
    | PickUnavailable why ->
        // Outage or unreadable payload: NOT collapsed, and named explicitly.
        let box = child panel (el "p" "pick-error" (sprintf "Field's Pick is unavailable: %s" why))
        box.setAttribute ("role", "status")
    | Passed(reason, board) ->
        // `passReasonText`, never the relay's sentence. The live route returned
        // "top game scored 1.0 — under the 3.0 watch-bar" on 2026-08-10, and
        // this line rendered it verbatim until live-tabs-check caught it.
        child panel (el "p" "pick-empty" (passReasonText reason)) |> ignore

        // The refusal stands; what came closest is still shown. Same rules as
        // "Also ranked" on a pick night: matchup and reasons, never the rank.
        // The tie is named, because on 2026-11-14 all five were level.
        if not board.Closest.IsEmpty then
            child panel (el "h3" "pick-panel__what" "Closest on the board") |> ignore
            match leadershipNote board.Leadership with
            | Some note -> child panel (el "div" "pick-leader__tie" note) |> ignore
            | None -> ()
            for entry in board.Closest do
                let row = child panel (el "div" "pick-chaser" "")
                child row (el "span" "" (entryMatchup entry)) |> ignore
                child row (el "span" "pick-chaser__reasons" (String.concat " · " entry.Reasons)) |> ignore
    | Picked board ->
        let leader = child panel (el "div" "pick-leader" "")
        // machine-readable, so a runner can record which game each tier named (scripts/picks-record.mjs); the text is for people
        leader.setAttribute ("data-pick-tier", "field")
        leader.setAttribute ("data-pick-game-id", board.Leader.GameId)
        let m = child leader (el "div" "pick-leader__matchup" "")
        child m (Scoreboard.gameJumpLink board.Leader.GameId (entryMatchup board.Leader)) |> ignore

        // The tie is stated where someone will read it, not buried. Three games
        // scored identically on 2026-07-07 and production's `scored[0]` picked
        // by sort stability; calling that "tonight's pick" without qualification
        // is a claim the data does not support.
        match leadershipNote board.Leadership with
        | Some note -> child leader (el "div" "pick-leader__tie" note) |> ignore
        | None -> ()

        child leader (reasonChips board.Leader.Reasons) |> ignore
        match games |> List.tryFind (fun g -> g.Id = board.Leader.GameId) |> Option.bind (scoutingFooter userServices) with
        | Some foot -> leader.appendChild foot |> ignore
        | None -> ()

        match board.Brief with
        | Some brief -> child leader (el "p" "pick-brief" brief) |> ignore
        | None -> ()

        if not board.Chasers.IsEmpty then
            child panel (el "h3" "pick-panel__what" "Also ranked") |> ignore
            for chaser in board.Chasers do
                let row = child panel (el "div" "pick-chaser" "")
                child row (el "span" "" (entryMatchup chaser)) |> ignore
                // Reasons, never the score. There is no code path from a
                // SealedRank to a string, so this is not a discipline the
                // renderer has to remember.
                child row (el "span" "pick-chaser__reasons" (String.concat " · " chaser.Reasons)) |> ignore

let renderFieldPick (mount: HTMLElement) (outcome: PickOutcome) =
    renderFieldPickWith mount [] Set.empty outcome

// ---------------------------------------------------------------------------
// Scout's Pick
// ---------------------------------------------------------------------------

let private gateClass (answer: GateAnswer) =
    match answer with
    | Qualifies _ -> "gate gate--qualifies"
    | Unanswerable _ -> "gate gate--unanswerable"
    | DoesNotQualify _ -> "gate"

let private gateAnswerText (answer: GateAnswer) =
    match answer with
    | Qualifies because -> sprintf "qualifies — %s" because
    | DoesNotQualify because -> sprintf "no — %s" because
    | Unanswerable missing -> sprintf "cannot tell — needs %s" missing

/// `excluded`: the ids Field's Pick has taken (a game in a higher tier cannot be here).
let renderScoutPickWith (mount: HTMLElement) (userServices: Set<Broadcast.Service>) (feeds: Scout.Feeds) (excluded: Set<string>) (games: Game list) (seriesEntries: int) =
    mount.innerHTML <- ""
    mount.removeAttribute "data-collapse"
    let panel = child mount (el "div" "pick-panel" "")
    child panel (el "h2" "" "Scout's Pick") |> ignore
    child panel (el "p" "pick-panel__what"
                    ("\"The one game tonight you'd never find on your own, but definitely should watch.\" "
                     + "A national broadcast DISQUALIFIES a game here — the opposite of Field's Pick.")) |> ignore

    // `chooseScout`, not the first qualifier in slate order: precedence by gate,
    // then nearest to even, and whatever is still level is named, not hidden.
    // No gate names in this text: tab-check reads gate lines by splitting on them.
    match chooseScoutExcludingWith excluded feeds games seriesEntries with
    | AllFinished qualified ->
        mount.setAttribute ("data-collapse", "every qualifying game has finished")
        child panel (el "p" "pick-empty"
                        (sprintf "Every game that qualified on this slate has finished (%d). "
                                 qualified
                         + "The pick moves on as games end, and none is left to watch.")) |> ignore
    | Chosen choice ->
        let leader = child panel (el "div" "pick-leader" "")
        leader.setAttribute ("data-pick-tier", "scout")
        leader.setAttribute ("data-pick-game-id", choice.Choice.Id)
        let m = child leader (el "div" "pick-leader__matchup" "")
        child m (Scoreboard.gameJumpLink choice.Choice.Id (matchupText choice.Choice.Sport choice.Choice.Home choice.Choice.Away)) |> ignore
        match choice.Level with
        | [] -> ()
        | level ->
            child leader (el "div" "pick-leader__tie"
                            (sprintf "level with %d other%s on the same signals: %s"
                                     (List.length level) (if List.length level = 1 then "" else "s")
                                     (level |> List.map (fun g -> matchupText g.Sport g.Home g.Away) |> String.concat "; "))) |> ignore
        child leader (el "div" "pick-brief" (verdictSummary (Qualifying choice.Gates))) |> ignore
        child leader (el "div" "pick-chaser__reasons" (sprintf "Chosen as %s." choice.Basis)) |> ignore
        match scoutingFooter userServices choice.Choice with
        | Some foot -> leader.appendChild foot |> ignore
        | None -> ()
        if choice.Finished > 0 then
            child leader (el "div" "pick-chaser__reasons"
                            (sprintf "%d qualifier%s already finished, so the pick has moved on."
                                     choice.Finished (if choice.Finished = 1 then "" else "s"))) |> ignore
    | AllHeldOnBroadcast held ->
        mount.setAttribute ("data-collapse", "held: broadcast cannot be told from this payload")
        child panel (el "p" "pick-empty"
                        (sprintf "No pick: %d game%s would qualify, but %s broadcast cannot be told from this payload, "
                                 held (if held = 1 then "" else "s") (if held = 1 then "its" else "their")
                         + "so whether it is on national TV is not known.")) |> ignore
    | NoneQualify ->
        mount.setAttribute ("data-collapse", "no game qualifies on this slate")
        // The honest result on this payload, and the whole point of the
        // exercise. Production's gates are JS booleans, so a gate with no input
        // returns false and reads as "does not qualify". Here it reports what
        // it needed.
        child panel (el "p" "pick-empty"
                        ("No game qualifies from this payload — and for most gates that is because "
                         + "the data is not here, not because the answer is no. The gates are listed "
                         + "below for the first game on the slate, with what each would need.")) |> ignore

    match games with
    | [] -> ()
    | first :: _ ->
        child panel (el "h3" "pick-panel__what"
                        (sprintf "Gates — %s" (matchupText first.Sport first.Home first.Away))) |> ignore
        for gate in gatesWith feeds first seriesEntries do
            let row = child panel (el "div" (gateClass gate.Answer) "")
            child row (el "div" "gate__name" gate.Name) |> ignore
            child row (el "div" "gate__answer" (gateAnswerText gate.Answer)) |> ignore

        // Named, never counted. A count says a problem exists and nothing else.
        //
        // Carries `pick-outlets` as well as `pick-empty`. The extra class is not
        // styling — it marks this paragraph as the one place in the panel whose
        // text is VERBATIM THIRD-PARTY DATA rather than anything laboratory
        // computed. Outlet names legitimately contain numbers: on 2026-08-15 the
        // slate carried "KFMB 8.1 (CBS)", a real ATSC channel number, and
        // live-tabs-check's bare-decimal scan for a leaked composite score
        // matched it and turned main red.
        //
        // The scan is narrowed by PROVENANCE — exclude the element that renders
        // data we did not compute — rather than by loosening the pattern, which
        // would let a genuine 8.1 through everywhere else.
        let unmodelled = games |> List.collect (fun g -> unmodelledOutlets g.Streams) |> List.distinct
        if not unmodelled.IsEmpty then
            child panel (el "p" "pick-empty pick-outlets"
                            (sprintf "Broadcast outlets not in the registry: %s"
                                     (String.concat ", " unmodelled))) |> ignore

let renderScoutPick (mount: HTMLElement) (games: Game list) (seriesEntries: int) =
    renderScoutPickWith mount Set.empty Scout.noFeeds Set.empty games seriesEntries

// ---------------------------------------------------------------------------
// Deep Cuts
// ---------------------------------------------------------------------------
//
// One hidden game per window of the day, by Scout's rules (DeepCuts.fs). Every window
// of the day is listed, empty or not, and every game the board could not place is
// counted by reason at the foot, so the panel never reads as more complete than it is.
// No gate names in this text, for the same reason as Scout's leader line.

/// `excluded`: the ids Field's Pick and Scout's Pick have taken (a game in a higher tier cannot be here).
let renderDeepCutsWith (mount: HTMLElement) (userServices: Set<Broadcast.Service>) (feeds: Scout.Feeds) (excluded: Set<string>) (slateDate: string) (games: Game list) (seriesEntries: int) =
    mount.innerHTML <- ""
    let panel = child mount (el "div" "pick-panel" "")
    child panel (el "h2" "" "Deep Cuts") |> ignore
    child panel (el "p" "pick-panel__what"
                    ("One hidden game for each part of the day, chosen by Scout's Pick's rules. "
                     + "A game belongs to the window it kicks off in (ET). A game "
                     + "already chosen as Field's Pick or Scout's Pick is not repeated here.")) |> ignore
    let b = DeepCuts.boardExcludingWith excluded feeds slateDate games seriesEntries
    mount.removeAttribute "data-collapse"
    if not (b.Windows |> List.exists (fun r -> match r.Outcome with Chosen _ -> true | _ -> false)) then
        mount.setAttribute ("data-collapse", "no deep cut on this slate")
    for r in b.Windows do
        let section = child panel (el "div" "deep-cut" "")
        section.setAttribute ("data-window", r.Window.Id)
        let n = List.length r.Games
        child section (el "h3" "pick-panel__what"
                          (sprintf "%s · %d game%s" r.Window.Label n (if n = 1 then "" else "s"))) |> ignore
        match r.Outcome with
        | Chosen choice ->
            let leader = child section (el "div" "pick-leader" "")
            leader.setAttribute ("data-pick-tier", "deep")
            leader.setAttribute ("data-pick-game-id", choice.Choice.Id)
            let m = child leader (el "div" "pick-leader__matchup" "")
            child m (Scoreboard.gameJumpLink choice.Choice.Id (matchupText choice.Choice.Sport choice.Choice.Home choice.Choice.Away)) |> ignore
            match choice.Level with
            | [] -> ()
            | level ->
                child leader (el "div" "pick-leader__tie"
                                (sprintf "level with %d other%s on the same signals: %s"
                                         (List.length level) (if List.length level = 1 then "" else "s")
                                         (level |> List.map (fun g -> matchupText g.Sport g.Home g.Away) |> String.concat "; "))) |> ignore
            child leader (el "div" "pick-brief" (verdictSummary (Qualifying choice.Gates))) |> ignore
            child leader (el "div" "pick-chaser__reasons" (sprintf "Chosen as %s." choice.Basis)) |> ignore
            match scoutingFooter userServices choice.Choice with
            | Some foot -> leader.appendChild foot |> ignore
            | None -> ()
            if choice.Finished > 0 then
                child leader (el "div" "pick-chaser__reasons"
                                (sprintf "%d qualifier%s already finished in this window."
                                         choice.Finished (if choice.Finished = 1 then "" else "s"))) |> ignore
        | AllFinished qualified ->
            child section (el "p" "pick-empty"
                              (sprintf "Every game that qualified in this window has finished (%d)." qualified)) |> ignore
        | AllHeldOnBroadcast held ->
            child section (el "p" "pick-empty"
                              (sprintf "No deep cut in this window: %d game%s would qualify, but %s broadcast cannot be told."
                                       held (if held = 1 then "" else "s") (if held = 1 then "its" else "their"))) |> ignore
        | NoneQualify ->
            child section (el "p" "pick-empty"
                              (if n = 0 then "No games kick off in this window."
                               else sprintf "No deep cut in this window: none of its %d game%s qualifies." n (if n = 1 then "" else "s"))) |> ignore
    match b.NotPlaced with
    | [] -> ()
    | notPlaced ->
        let counts =
            notPlaced
            |> List.countBy (fun (_, why) -> DeepCuts.notPlacedText why)
            |> List.map (fun (why, k) -> sprintf "%d %s" k why)
            |> String.concat ", "
        child panel (el "p" "pick-empty deep-cuts__unplaced" (sprintf "Not placed in a window: %s." counts)) |> ignore

let renderDeepCuts (mount: HTMLElement) (slateDate: string) (games: Game list) (seriesEntries: int) =
    renderDeepCutsWith mount Set.empty Scout.noFeeds Set.empty slateDate games seriesEntries

// ---------------------------------------------------------------------------
// Which tier a game is on, on its card (owner, 2026-12-18)
// ---------------------------------------------------------------------------

/// Puts a chip with the tier's name on every card whose game is on a pick tier, and takes the chip off every card whose game is not. Idempotent: the page calls it whenever the tiers change.
let applyTierChips (tiers: Map<string, PickTier.PickTier>) =
    PickTier.current <- tiers
    let cards = document.querySelectorAll "#desk .desk-card[data-game-id]"
    for i in 0 .. int cards.length - 1 do
        let card = cards.[i] :?> HTMLElement
        match card.querySelector ".pick-tier-chip" with
        | null -> ()
        | old -> old.remove ()
        match Map.tryFind (card.getAttribute "data-game-id") tiers with
        | Some tier ->
            let chip = el "span" "pick-tier-chip" (PickTier.label tier)
            chip.setAttribute ("data-pick-tier", PickTier.key tier)
            // after the venue line, before the teams
            match card.querySelector ".desk-card__header" with
            | null -> card.insertBefore (chip, card.firstChild) |> ignore
            | header -> header.parentNode.insertBefore (chip, header.nextSibling) |> ignore
        | None -> ()

// ---------------------------------------------------------------------------
// A saved day's picks (a day that is over: the page drops finished games, so it cannot compute them)
// ---------------------------------------------------------------------------

let private matchupOf (games: Game list) (id: string) : string =
    match games |> List.tryFind (fun g -> g.Id = id) with
    | Some g -> matchupText g.Sport g.Home g.Away
    | None -> id + " (not on this slate)"

/// What a saved day is, in words: whose it is, and what it could not be made with.
let savedNote (a: PicksArchive.Archived) : string =
    match a.Kind with
    | PicksArchive.Recorded -> sprintf "Recorded %s from the deployed page: what the page said then." a.At
    | PicksArchive.Reconstructed ->
        let basis =
            sprintf "Reconstructed (as of %s): the picks the games' broadcast, series, tournament-stakes and coin-flip gates make from the archive. Not asked, because they read standings as they are now: %s."
                a.At (String.concat "; " a.FeedsUnavailable)
        let basis =
            if a.Filled > 0 then
                basis + sprintf " %d MLB game(s) the archive held without a broadcast listing were given a national or regional verdict from MLB's schedule." a.Filled
            else basis
        if a.Method = "pre-slate-v3" then basis + " Built from the archive after its blank broadcast listings were backfilled." else basis

let private savedFrame (mount: HTMLElement) (title: string) (a: PicksArchive.Archived option) : HTMLElement =
    mount.innerHTML <- ""
    mount.removeAttribute "data-collapse"
    let panel = child mount (el "div" "pick-panel" "")
    child panel (el "h2" "" title) |> ignore
    match a with
    | Some saved -> child panel (el "p" "pick-saved-note" (savedNote saved)) |> ignore
    | None ->
        mount.setAttribute ("data-collapse", "no picks were saved for this day")
        child panel (el "p" "pick-empty" "No picks were saved for this day, and the page cannot compute them after the games are over.") |> ignore
    panel

let renderSavedScoutPick (mount: HTMLElement) (games: Game list) (a: PicksArchive.Archived option) =
    let panel = savedFrame mount "Scout's Pick" a
    match a with
    | Some saved ->
        match saved.Scout with
        | Some id ->
            let leader = child panel (el "div" "pick-leader" "")
            leader.setAttribute ("data-pick-tier", "scout")
            leader.setAttribute ("data-pick-game-id", id)
            child (child leader (el "div" "pick-leader__matchup" "")) (Scoreboard.gameJumpLink id (matchupOf games id)) |> ignore
        | None ->
            mount.setAttribute ("data-collapse", "no Scout's Pick was made for this day")
            child panel (el "p" "pick-empty" "No game was Scout's Pick that day.") |> ignore
    | None -> ()

let renderSavedDeepCuts (mount: HTMLElement) (games: Game list) (a: PicksArchive.Archived option) =
    let panel = savedFrame mount "Deep Cuts" a
    match a with
    | Some saved ->
        if saved.Deep |> List.forall (fun (_, id) -> id.IsNone) then mount.setAttribute ("data-collapse", "no deep cut was made for this day")
        for (window, id) in saved.Deep do
            let section = child panel (el "div" "deep-cut" "")
            section.setAttribute ("data-window", window)
            child section (el "h3" "pick-panel__what" (PickTier.windowLabel window)) |> ignore
            match id with
            | Some g ->
                let leader = child section (el "div" "pick-leader" "")
                leader.setAttribute ("data-pick-tier", "deep")
                leader.setAttribute ("data-pick-game-id", g)
                child (child leader (el "div" "pick-leader__matchup" "")) (Scoreboard.gameJumpLink g (matchupOf games g)) |> ignore
            | None -> child section (el "p" "pick-empty" "No deep cut in this window.") |> ignore
    | None -> ()

