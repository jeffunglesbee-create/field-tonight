module Scoreboard

open Fable.Core
open Browser
open Browser.Types
open Desk
open Units

// One desk card. Island-sized on purpose: it owns a single mount point and
// touches nothing around it, per FIELD's Solid island rubric.
//
// Reactive state uses Solid's own primitives (`Solid.createSignal`,
// `Solid.createMemo` — note `Fable.Solid` declares `namespace global`, so there
// is deliberately no `open` for it). The markup is plain typed DOM from
// Fable.Browser.Dom rather than JSX: the JSX view layer needs Feliz.JSX.Solid,
// a 2022 beta, and one card does not justify moving the whole compilation to
// JSX mode for it.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

/// The scoreline, in the same order as the team names. Both come from
/// `presentByMatchup`, so they cannot drift apart — see the note there.
///
/// Takes the whole row rather than its sport, because an event's score line is
/// not built from the two side-columns. `Game` was already in scope here.
let scoreText (g: Game) (state: GameState) =
    // `Desk.eventScoreText`, not a second copy: the rule for reading these two
    // columns belongs beside `matchupText`, which makes the same decision about
    // the other two.
    let event () = eventScoreText g.Note g.HomeScore
    let line h a =
        match presentByMatchup g.Sport h a with
        | Contest(first, second) -> sprintf "%d–%d" first second
        // The state's two integers are a home/away pair, and for an event they
        // are not one: golf's `away_score` is null and `home_score` belongs to
        // a single player. So they are dropped here and the line is built from
        // the row instead.
        | Event LeaderboardSnapshot -> event ()
    match state with
    | Scheduled ->
        // An event with no score yet is still "—", but a FINALIZED event whose
        // scores never reached `GameState` must not be: golf's `away_score` is
        // null, so `gameState` cannot produce `Final` for it and every golf row
        // arrives here.
        (match (sportMeta g.Sport).Matchup with
         | NotAContest _ -> event ()
         | _ -> "—")
    | InProgress(h, a) -> line h a
    | Final(h, a, _) -> line h a

/// The status line, with "has the start time passed" given rather than read, so a test can say which.
///
/// `Scheduled` is what `gameStateAt` answers for any row with no score, INCLUDING a match that kicked off an hour ago
/// (CC-CMD fact 1, 2026-11-11: a hand-made row of that shape, start 16:30Z and no score, read `Scheduled` at a fixed 17:15Z, 45 minutes in, in a scratch Fable
/// build driven in Playwright; the archive's own row for Man Utd v Aston Villa got its score at `finalized_at` 18:45:25Z, CC-CMD fact 3). So a
/// `Scheduled` row whose start time has passed says that, in the words of what is known: the start time passed and no score
/// was served. It does not say the match kicked off (a postponed fixture is also a row whose start time has passed), and it
/// is not `Scheduled <time>`, which reads as a promise about the future.
///
/// Every other status string is unchanged byte for byte. The 2026-11-21 forecast probe parses `^Scheduled (\S+)` on a card
/// that is `Scheduled` with its kickoff AHEAD, and that text does not move.
/// docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 4.
let statusTextWith (startTimePassed: bool) (g: Game) (state: GameState) =
    match (sportMeta g.Sport).Matchup with
    // Before the contest state machine, not after it: that machine reports
    // every event as `Scheduled`, so reading `state` first would render a
    // finished round as scheduled. See `Desk.eventStatusText`.
    | NotAContest _ -> eventStatusText g.FinalizedAt
    | _ ->
    match state with
    | Scheduled when startTimePassed -> "Start time passed, no score served"
    | Scheduled ->
        match g.RawStartTime, g.StartTime with
        | Some raw, Some parsed -> sprintf "Scheduled %s (parsed %s)" raw (parsed.ToString "HH:mm")
        | Some raw, None -> sprintf "Scheduled %s (UNPARSED)" raw
        | None, _ -> "Scheduled — no start time"
    | InProgress _ -> "In progress"
    | Final(_, _, true) -> "Final / OT"
    | Final(_, _, false) -> "Final"

let private statusText (g: Game) (state: GameState) = statusTextWith (startTimePassed g) g state

[<Emit("new Intl.DateTimeFormat('en-US', { hour: 'numeric', minute: '2-digit', timeZone: $0 ? undefined : 'America/New_York', timeZoneName: 'short' }).format(new Date($1))")>]
let private formatKickoffJs (useLocal: bool) (iso: string) : string = jsNative

/// Human-readable kickoff time for upcoming cards (`Scheduled 7:30 PM EST` or local time),
/// keeping `statusTextWith` untouched for automated probes and placing the raw ISO on `<time datetime>`.
let displayStatusText (useLocal: bool) (passed: bool) (g: Game) (state: GameState) : string =
    match (sportMeta g.Sport).Matchup, state with
    | NotAContest _, _ -> statusTextWith passed g state
    | _, Scheduled when not passed ->
        match g.RawStartTime, g.StartTime with
        | Some raw, Some _ -> sprintf "Scheduled %s" (formatKickoffJs useLocal raw)
        | _ -> statusTextWith passed g state
    | _ -> statusTextWith passed g state

let private tzUseLocal, setTzUseLocal = Solid.createSignal false

[<Emit("(window.getSelection && window.getSelection().toString().length > 0)")>]
let private hasTextSelection () : bool = jsNative

[<Emit("Boolean($0 && $0.closest && $0.closest('button, a, details, summary, input'))")>]
let private isInteractiveTarget (target: obj) : bool = jsNative

/// A decode failure in the arc field. Reportable in any game state: this says
/// the payload was broken, which is a fact about the data, not a drama score.
let private arcFault (err: string) =
    sprintf "ARC MALFORMED: %s" (err.Substring(0, min 60 err.Length))

/// Post-game only, enforced by the compiler.
///
/// This function cannot be called for a live game. It needs an `AmnestyZone`,
/// and `Desk.amnestyZone` yields one for `Final` and nothing else — so there is
/// no live-state call site, and there cannot accidentally become one. That is
/// ADR-002's Defense 4 requirement ("a dedicated function with no live-state
/// call site, not a shared live+post function with a runtime conditional")
/// expressed as a type rather than as a review checklist.
///
/// The arc *length* is a count of samples, not a score, so it is factual and
/// not gated. The peak is the composite number, so it goes through
/// `formatDramaPeak`, which is the only thing that can unseal it.
let private postGameDramaText (zone: AmnestyZone) (g: Game) =
    match g.DramaArc with
    | NotPresent -> ""
    | Malformed err -> arcFault err
    | Decoded arc ->
        match g.DramaPeak with
        | Some(Scored peak) -> sprintf "arc %d pts, peak %s" (arcLength arc) (formatDramaPeak zone peak)
        | Some NotScored | None -> sprintf "arc %d pts" (arcLength arc)

/// The 30-bar sparkline. Post-game only, for the same reason the peak is.
///
/// `barHeightStyle` needs an `AmnestyZone`, so this cannot be called for a live
/// game. Deleting the guard in `dramaText` would not leak a chart of a live
/// composite; it would stop compiling.
let private SPARK_BUCKETS = 30

let renderSparkline (zone: AmnestyZone) (g: Game) : HTMLElement option =
    match g.DramaArc with
    | NotPresent | Malformed _ -> None
    | Decoded arc ->
        let bars = sparklineBars SPARK_BUCKETS arc
        if List.isEmpty bars then None
        else
            let wrap = el "div" "spark" ""
            let caption =
                match g.DramaPeak with
                | Some(Scored peak) -> sprintf "drama over time (peak %s)" (formatDramaPeak zone peak)
                | Some NotScored | None -> "drama over time"
            let row = el "div" "spark__row" ""
            // The chart is decorative on top of a caption that already states
            // the peak, so it is hidden from assistive tech rather than read out
            // as thirty unlabelled boxes.
            let capEl = el "div" "spark__caption" caption
            row.setAttribute ("role", "group")
            row.setAttribute ("aria-label", caption)
            let totalBars = List.length bars
            bars |> List.iteri (fun idx bar ->
                let style = barHeightStyle zone bar
                let b = el "div" "spark__bar" ""
                b.setAttribute ("style", style)
                b.setAttribute ("tabindex", "0")
                let pct = style.Replace("height:", "").Replace(";", "").Trim()
                let label = sprintf "sample %d/%d · %s" (idx + 1) totalBars pct
                b.setAttribute ("title", label)
                b.addEventListener("mouseenter", fun _ -> capEl.textContent <- label)
                b.addEventListener("focus", fun _ -> capEl.textContent <- label)
                b.addEventListener("mouseleave", fun _ -> capEl.textContent <- caption)
                b.addEventListener("blur", fun _ -> capEl.textContent <- caption)
                row.appendChild b |> ignore)
            wrap.appendChild row |> ignore
            wrap.appendChild capEl |> ignore
            // Named, never counted — and never silently clamped away. A sample
            // outside the stated 0-100 domain is upstream drift, and
            // `arcOutOfDomain` existed for a full day computing that answer with
            // nothing reading it: a value set without proof, which is exactly
            // what `unused-check` was written to find.
            match arcOutOfDomain arc with
            | [] -> ()
            | rogue ->
                let listed = rogue |> List.map string |> String.concat ", "
                wrap.appendChild (el "div" "spark__caption"
                                     (sprintf "outside the 0-100 domain: %s" listed)) |> ignore
            Some wrap

/// The drama slot, for whatever state the game is currently in.
///
/// Live and scheduled games get no drama number — not by a conditional that
/// could be flipped, but because this branch holds no `AmnestyZone` and so
/// literally cannot reach `postGameDramaText`. Deleting the guard does not
/// leak the number; it stops compiling.
let private dramaText (g: Game) (state: GameState) =
    match amnestyZone state with
    | Some zone -> postGameDramaText zone g
    | None ->
        match g.DramaArc with
        | Malformed err -> arcFault err
        | NotPresent
        | Decoded _ -> ""

/// The moneyline pair, ordered by `presentByMatchup` so the two unnamed prices
/// align left-to-right with the matchup and score above them rather than printing
/// Home / Away beneath Away @ Home.
let priceText (sport: Sport) (o: Odds) =
    match o.MoneylineHome, o.MoneylineAway with
    | Some h, Some a ->
        match presentByMatchup sport h a with
        | Contest(first, second) -> sprintf "%+d / %+d" first second
        | Event _ -> "no moneyline"
    | _ -> "no moneyline"

/// The handicap and the total, with any shape anomaly stated rather than
/// smoothed over. Every branch here corresponds to a real modelled case; the
/// two "should not happen" ones say so on the card if they ever do.
let linesText (sport: Sport) (o: Odds) =
    let spread =
        match spreadOf o with
        | None -> ""
        // "H" for the home handicap. Not sport-labelled (runline / spread /
        // handicap) because nothing in this repo evidences what FIELD calls
        // them per sport, and inventing a vocabulary is how the sport registry
        // got five disagreeing copies in production.
        | Some (Balanced h) -> sprintf " · H %+.1f" h
        | Some (Unbalanced(h, a)) ->
            match presentByMatchup sport h a with
            | Contest(first, second) -> sprintf " · SPREAD UNBALANCED (%+.1f / %+.1f)" first second
            | Event _ -> ""
        // PICK'EM, stated rather than printed as "H +0.0". A zero handicap
        // reads on a card as a handicap of nothing, which is not what it means.
        | Some PickEm -> " · PICK'EM"
        // ONE SIDE ONLY. Named, because the alternative is a card showing half
        // a handicap as though it were a whole one.
        | Some (OneSidedSpread(Some h, None)) -> sprintf " · SPREAD HOME ONLY (%+.1f)" h
        | Some (OneSidedSpread(None, Some a)) -> sprintf " · SPREAD AWAY ONLY (%+.1f)" a
        | Some (OneSidedSpread(_, _)) -> " · SPREAD MALFORMED"
        // THE KEY WAS SERVED EMPTY. Not the same card as no spread at all
        // (which is the `None` above and prints nothing), because the relay
        // sending `{"home":null,"away":null}` is a fact about the relay.
        | Some EmptySpread -> " · SPREAD KEY EMPTY"
    let total =
        match totalOf o with
        | None -> ""
        | Some (OneLine line) -> sprintf " · O/U %.1f" line
        | Some (TwoNumbers(over, under)) -> sprintf " · TOTAL SPLIT (%.1f / %.1f)" over under
        | Some (OneSidedTotal(Some over, None)) -> sprintf " · TOTAL OVER ONLY (%.1f)" over
        | Some (OneSidedTotal(None, Some under)) -> sprintf " · TOTAL UNDER ONLY (%.1f)" under
        | Some (OneSidedTotal(_, _)) -> " · TOTAL MALFORMED"
        | Some EmptyTotal -> " · TOTAL KEY EMPTY"
    // THE PRICE BESIDE THE HANDICAP, and only where there IS a handicap: a
    // price with no line to price is not a market, and `NeitherPriced` is the
    // ordinary older shape (5 of 36 in the committed captures — corrected from
    // 6 on 2026-09-21: the sixth is the `{"home":null,"away":null}` row, which
    // is `EmptySpread` and reaches the branch above, not this one), not an
    // anomaly to shout about.
    let pricing =
        match spreadOf o, spreadPricingOf o with
        | None, _ -> ""
        // AN EMPTY KEY IS NOT A HANDICAP EITHER. `NeitherPriced` would print
        // nothing here anyway on today's data; this branch is what makes that
        // silence a decision rather than an accident of the observed shape.
        | Some EmptySpread, _ -> ""
        | Some _, BothPriced(h, a) ->
            match presentByMatchup sport h a with
            | Contest(first, second) -> sprintf " (%+.0f / %+.0f)" first second
            | Event _ -> ""
        | Some _, NeitherPriced -> ""
        | Some _, OnlyOnePriced(_, _) -> " · SPREAD PRICED ONE SIDE"
    let agreement =
        match favouriteAgreement o with
        | Agrees
        | NotComparable -> ""
        | Disagrees(mlHome, spHome) ->
            sprintf " · FAVOURITE MISMATCH (ML says %s, handicap says %s)"
                (if mlHome then "home" else "away") (if spHome then "home" else "away")
    spread + pricing + total + agreement

/// The desk slot: the four editorial fields.
///
/// Every one of them is null in every game of every capture taken so far, so
/// this renders nothing on the committed data. It is built anyway because the
/// fields are real columns with documented meanings, and because a field that
/// only ever appears in production is exactly the kind that gets rendered wrong
/// the first time it does.
///
/// `crew` follows production's own pattern — conditional on the value being
/// present, never a placeholder. Its execution log notes crew is populated on
/// postseason objects (NBA Finals, Stanley Cup Final), which is why neither
/// capture here carries one.
///
/// ADR-002 CLEAN: the archive spec's own status records these as "factual game
/// results, scores, teams, dates, editorial notes". No score, no threshold, no
/// recommendation.
let private deskText (g: Game) =
    let parts =
        [ match g.Crew with
          | Some crew -> yield sprintf "crew: %s" crew
          | None -> ()
          match g.Note with
          | Some note -> yield note
          | None -> ()
          match g.LocalNote with
          | Some note -> yield sprintf "local: %s" note
          | None -> ()
          match g.Tags with
          | NotPresent -> ()
          // The tag values themselves, which is the whole content of the field.
          | Decoded tags when not (List.isEmpty tags) -> yield String.concat " · " tags
          | Decoded _ -> ()
          | Malformed err ->
              yield sprintf "TAGS MALFORMED: %s" (err.Substring(0, min 40 err.Length)) ]
    String.concat "  |  " parts

/// The Odds Story slot.
///
/// Factual market description only. ADR-002's Rule F permits anything "a
/// neutral data vendor could plausibly publish" — a bookmaker's price is the
/// textbook case — and this renders no threshold, no tier and no
/// recommendation, so it is nowhere near the composite-interest-score line the
/// drama gate exists to hold.
let oddsText (g: Game) =
    match g.OpeningOdds, g.ClosingOdds with
    | Malformed err, _
    | _, Malformed err -> sprintf "ODDS MALFORMED: %s" (err.Substring(0, min 60 err.Length))
    | _ ->
        match oddsStory g.OpeningOdds g.ClosingOdds with
        | NoPrices -> "no odds"
        // One capture only, so there is no pair to compare — but the price still
        // states WHEN it was taken, the same context the NOT SEQUENCED line
        // carries. A bare moneyline with no timestamp reads as a live or settled
        // price; on a finished game it is a single pre-kickoff capture, and the
        // timestamp is what says so. No open/close label is claimed, because with
        // one snapshot there is no sequence to name.
        | SingleSnapshot o ->
            sprintf "%s ML %s%s (one snapshot, %s)"
                o.Source (priceText g.Sport o) (linesText g.Sport o) (defaultArg o.RawCapturedAt "?")
        // Stated on the card, not swallowed. The relay labels these open and
        // close; the timestamps say they are not.
        | NotASequence(o, c) ->
            sprintf "%s ML %s%s"
                o.Source (priceText g.Sport c) (linesText g.Sport c)
        | Unmoved c -> sprintf "%s ML %s%s (line unmoved)" c.Source (priceText g.Sport c) (linesText g.Sport c)
        | Moved(o, c, shift) ->
            sprintf "%s ML %s -> %s (home %+.1f%% implied)"
                c.Source (priceText g.Sport o) (priceText g.Sport c) (float shift * 100.0)

/// A node whose text is a function of the game's live state. Creating it also
/// wires the effect that keeps it current — the two cannot be separated, which
/// is the point.
///
/// The previous version created each node with its text baked in and then wired
/// an effect for the score only. That shipped a real bug: a game reaching Final
/// updated its score and kept rendering the word "Scheduled" beside it, because
/// nothing drove the status node. Same mechanism as the ambient-panel skeleton
/// overlap — under fine-grained rendering, anything the reactive system does not
/// explicitly own is simply never updated again.
let private stateNode (className: string) (testId: string) (compute: unit -> string) =
    let node = el "div" className (compute ())
    node.setAttribute("data-testid", testId)
    Solid.createEffect (fun () -> node.textContent <- compute ())
    node

/// A node whose text comes from the immutable game record. Safe to set once,
/// because there is no state it could fall behind.
/// The matchup line, with each side in its club's tint where that is honest.
///
/// BOTH SIDES OR NEITHER, and never one. A coloured name beside a plain one
/// reads as EMPHASIS — it says this team matters more — which is a claim the
/// desk is not making. The coverage probe measured zero one-sided rows on a real
/// slate anyway, because resolution is per league; this rule is here for the
/// case that measurement did not contain.
///
/// PAIRWISE, NOT GLOBAL. Two clubs sharing a colour only confuse a reader when
/// they appear together, and `Palette.distinguishable` asks exactly that. The
/// alternative — dropping a club from every matchup — cost roughly a hundred
/// clubs their colour permanently to fix collisions most of them never had.
///
/// `SingleLine` is never tinted: "BMW Championship · R4" has no two clubs, and
/// colouring either half would invent a rivalry.
let private teamsNode (game: Game) (cbbValues: Cbb.GameValues option) =
    let node = el "div" "desk-card__teams" ""
    node.setAttribute ("data-testid", "teams")
    // LEAGUE FIRST, SPORT AS THE FALLBACK — and this is not defensive coding.
    // `league` is NULL on exactly the dash-scheme MLS rows, which are the whole
    // top of the desk, while `sport` carries "MLS" on all of them. Keying on
    // `League` alone rendered every MLS card plain and looked like a data gap.
    // The coverage probe already handled this and the handling was not carried
    // across — the third time in this session that reading the right field in
    // one place and the wrong one in another has cost a measurement.
    let league =
        if game.League <> "" && game.League <> null then game.League
        else (sportMeta game.Sport).Label
    let plain (t: string) = node.appendChild (document.createTextNode t) |> ignore
    let side (name: string) (tint: Palette.TeamTint option) =
        match tint with
        | None -> plain name
        | Some t ->
            let span = document.createElement "span"
            span.className <- "desk-card__team"
            span.textContent <- name
            // BOTH themes' tints ride on the node as custom properties and the
            // stylesheet picks one by `[data-theme]` (`.desk-card__team` in
            // site/index.html), so the toggle needs no re-render. They escape as
            // CSS values and nowhere else: the seal on Palette.Token means this
            // is the only shape a colour can take here.
            span.setAttribute ("style", sprintf "--team-light:%s;--team-dark:%s" (Palette.cssValue t.Light) (Palette.cssValue t.Dark))
            // The hexes are on the node so a check can read what actually
            // rendered rather than trust that it did.
            span.setAttribute ("data-tint-light", Palette.cssValue t.Light)
            span.setAttribute ("data-tint-dark", Palette.cssValue t.Dark)
            node.appendChild span |> ignore
    match matchupParts game.Sport game.Home game.Away with
    | SingleLine text -> plain text
    | TwoSides(first, sep, second) ->
        let firstCols, secondCols =
            match game.Sport, cbbValues with
            | Sport.CBB, Some gv ->
                // AwayAtHome: first is away, second is home.
                Cbb.sideColours gv.Away, Cbb.sideColours gv.Home
            | _ ->
                // Ordered by the same decision as the names above, with each side's id carried alongside its name (`Desk.gameContestColours`).
                gameContestColours league game |> Option.defaultValue ([], [])
        let both = Palette.choosePair firstCols secondCols
        match both with
        | Some(a, b) -> side first (Some a); plain sep; side second (Some b)
        | None -> plain (first + sep + second)
    node

let private staticNode (className: string) (testId: string) (text: string) =
    let node = el "div" className text
    if testId <> "" then node.setAttribute("data-testid", testId)
    node

// ── Forecast line ───────────────────────────────────────────────────────────
// docs/CC-CMD-2026-09-11-epl-forecaster-phase1.md. An EPL card carries the
// model's three-way under the market line. What is drawn, and when, is decided
// by `CardForecast.lineFor` and by nothing in this file: one decision, so the
// line and its refusals are worded in one place.
//
// PULL ONLY (ADR-002 Rule A). The line is a function of the card's own state and
// of one standings request made when the slate rendered. No timer, no interval,
// no event source, no notification. `scripts/check-forecast-pull-only.mjs` reads
// this region by its markers and fails if one appears.

/// The card's forecast line. A function of TWO signals, the game's state and the
/// standings, so it is a node that owns its effect — created together and never
/// apart, as `stateNode` is. A baked-in text would repeat the bug the status
/// node once had: a change the reactive system does not own is a change nothing
/// ever draws.
///
/// `data-forecast` is the line's state in the DOM and `data-method` the full
/// statement of the model that produced a number, so a check reads what
/// rendered instead of matching prose.
let private forecastNode (game: Game) (state: unit -> GameState) (table: unit -> CardForecast.TableState) =
    let node = el "div" "desk-card__forecast" ""
    node.setAttribute("data-testid", "forecast")
    let apply () =
        let line = CardForecast.lineFor System.DateTimeOffset.UtcNow game (state ()) (table ())
        node.textContent <- CardForecast.text game line
        node.setAttribute("data-forecast", CardForecast.kind line)
        match line with
        | CardForecast.ModelLine m -> node.setAttribute("data-method", m.Method)
        | CardForecast.NoLine -> node.removeAttribute "data-method"
        | CardForecast.NoModelLine _ -> node.removeAttribute "data-method"
    apply ()
    Solid.createEffect apply
    node
// ── end forecast line ───────────────────────────────────────────────────────

// ── Lineup disclosure ───────────────────────────────────────────────────────
// docs/CC-CMD-2026-10-27-lineups-on-game-cards.md. A soccer card can open its own
// game's lineup. The sheet is drawn by `LineupsView.loadEvent` and by nothing in
// this file: one renderer, so the per-row mark and the five non-answers are
// drawn in one place.
//
// PULL ONLY. The lineup is requested when a reader opens the disclosure, once,
// and never again: no timer, no interval, no event source, no effect on this
// path. `scripts/check-lineups-pull-only.mjs` reads this region by its markers
// and fails if one appears.

/// Which of the card's three lineup states a game is in. `NotJoined` is a real
/// state with its own sentence, never an empty grid and never a guess: the relay
/// joins a game to a BSD event only when exactly one event fits.
type LineupState =
    /// A soccer game the relay joined to a BSD event.
    | Joined of eventId: string
    /// A soccer game with no joined event (a null, a missing field, a blank, or a
    /// competition the relay does not join). Nothing is fetched for it.
    | NotJoined
    /// Not a soccer game. No affordance and no attribute at all.
    | NotSoccer

let lineupStateOf (game: Game) : LineupState =
    if not (sportMeta game.Sport).IsSoccer then NotSoccer
    else
        match game.BsdEventId with
        | Some id when id.Trim() <> "" -> Joined(id.Trim())
        | _ -> NotJoined

/// The card's lineup element, or none. `data-lineup` is its state in the DOM, so
/// a check can read it without matching prose.
let private lineupAffordance (game: Game) : HTMLElement option =
    match lineupStateOf game with
    | NotSoccer -> None
    | NotJoined -> None
    | Joined eventId ->
        let details = document.createElement "details"
        details.className <- "desk-card__lineup"
        details.setAttribute("data-lineup", "joined")
        details.setAttribute("data-lineup-event", eventId)
        let summary = el "summary" "desk-card__lineup-summary" "Show lineup"
        details.appendChild summary |> ignore
        let body = el "div" "desk-card__lineup-body" ""
        details.appendChild body |> ignore
        // Asked once. A second open, or a close and a re-open, is not a second
        // request.
        let asked = ref false
        details.addEventListener("toggle", fun _ ->
            let isOpen = details.hasAttribute "open"
            summary.textContent <- if isOpen then "Hide lineup" else "Show lineup"
            if isOpen && not asked.Value then
                asked.Value <- true
                LineupsView.loadEvent body eventId |> Promise.start)
        // The card around this may itself be a disclosure (the brief flip), and a
        // click or a key on the lineup is not a click on the card.
        details.addEventListener("click", fun e -> e.stopPropagation())
        details.addEventListener("keydown", fun e -> e.stopPropagation())
        Some details
// ── end lineup disclosure ───────────────────────────────────────────────────

/// What the page can do to ONE card after it is drawn. The poll finds a card by what the feed says (its ESPN event id, joined to the
/// `Game` the handle holds) and not by where it sits in a list.

/// Client-side quick filters for the scoreboard toolbar.

/// Opening -> Closing market movement delta chip, computed only when both snapshots
/// decoded and at least one price/line actually moved.
let lineMovementText (g: Game) : string option =
    match g.OpeningOdds, g.ClosingOdds with
    | Decoded o, Decoded c ->
        let fmtSpread (v: float) = if v > 0.0 then sprintf "+%.1f" v else sprintf "%.1f" v
        let fmtMl (v: int) = if v > 0 then sprintf "+%d" v else sprintf "%d" v
        let parts =
            [ match o.SpreadHome, c.SpreadHome with
              | Some a, Some b when System.Math.Abs(a - b) >= 0.25 ->
                  yield sprintf "Spread %s → %s" (fmtSpread a) (fmtSpread b)
              | _ -> ()
              match o.TotalOver, c.TotalOver with
              | Some a, Some b when System.Math.Abs(a - b) >= 0.25 ->
                  yield sprintf "O/U %.1f → %.1f" a b
              | _ -> ()
              match o.MoneylineHome, c.MoneylineHome with
              | Some a, Some b when a <> b ->
                  yield sprintf "ML %s → %s" (fmtMl a) (fmtMl b)
              | _ -> () ]
        if parts.IsEmpty then None
        else Some("Move: " + String.concat " · " parts)
    | _ -> None

[<Emit("Number(new Intl.DateTimeFormat('en-US', { hour: 'numeric', hour12: false, timeZone: 'America/New_York' }).format(new Date($0)))")>]
let private etHourJs (iso: string) : int = jsNative

/// The 12-hour clock number of an evening ET hour (17 -> 5). Labels are BUILT from the boundary constants so a bucket's name cannot say 7 while its cut says 8.
let private pm (hour: int) = hour - 12

let private afternoonLabel = sprintf "Afternoon (before %d PM ET)" (pm Editorial.EARLY_EVENING_ET_HOUR)
let private earlyEveningLabel = sprintf "Early Evening (%d–%d PM ET)" (pm Editorial.EARLY_EVENING_ET_HOUR) (pm Editorial.PRIME_START_ET_HOUR)
let private primeLabel = sprintf "Prime Time (%d–%d PM ET)" (pm Editorial.PRIME_START_ET_HOUR) (pm Editorial.NIGHT_OWL_ET_HOUR)
let private lateNightLabel = sprintf "Late Night (%d PM+ ET)" (pm Editorial.NIGHT_OWL_ET_HOUR)
let private noKickoffLabel = "No Kickoff Time"

/// The `By Window` buckets, earliest first. The order list the view sorts by, kept beside the labels so the two cannot drift.
let timeWindowOrder = [ afternoonLabel; earlyEveningLabel; primeLabel; lateNightLabel; noKickoffLabel ]

/// Chronological ET time window for the `By Window` planning view. Hour-granular; cuts come from `Editorial` (see its boundary constants).
let timeWindowOf (g: Game) : string =
    match g.RawStartTime, g.StartTime with
    | Some raw, Some _ ->
        let h = etHourJs raw
        if h < Editorial.EARLY_EVENING_ET_HOUR then afternoonLabel
        elif h < Editorial.PRIME_START_ET_HOUR then earlyEveningLabel
        elif h < Editorial.NIGHT_OWL_ET_HOUR then primeLabel
        else lateNightLabel
    | _ -> noKickoffLabel

/// Broadcast networks on a game for the `By Network` planning view (mode key `"tv"`).
let tvNetworksOf (g: Game) : string list =
    match g.Streams with
    | None -> [ "Unlisted / Local" ]
    | Some raw ->
        let parts =
            raw.Split([| ','; '/' |], System.StringSplitOptions.RemoveEmptyEntries)
            |> Array.map (fun x -> x.Trim())
            |> Array.filter (fun x -> x <> "")
            |> Array.distinct
            |> Array.toList
        if parts.IsEmpty then [ "Unlisted / Local" ] else parts

let private PINS_KEY = "field_tonight_pins"
let private FAVS_KEY = "field_tonight_favs"

let private loadSetKey (key: string) : Set<string> =
    try
        match window.localStorage.getItem key with
        | null | "" -> Set.empty
        | raw -> raw.Split(';') |> Array.filter (fun x -> x <> "") |> Set.ofArray
    with _ -> Set.empty

let private saveSetKey (key: string) (values: Set<string>) =
    try
        window.localStorage.setItem (key, values |> Set.toSeq |> String.concat ";")
    with _ -> ()

let mutable private pinnedGames : Set<string> = Set.empty
let mutable private favoriteTeams : Set<string> = Set.empty
let mutable private onMySlateChanged : (unit -> unit) option = None
let mutable private currentSlateDate : string = ""

/// Copy text and say whether it worked. `navigator.clipboard.writeText` REJECTS when the page may not write (no permission, a non-secure page, a browser that refuses), and a promise nobody
/// handles is a page error AND a button that says "Copied" for a copy that never happened. The result goes to `onDone`: true when it was written, false when it was not.
[<Emit("(navigator.clipboard && navigator.clipboard.writeText ? navigator.clipboard.writeText($0).then(function () { $1(true) }, function () { $1(false) }) : $1(false))")>]
let copyText (_text: string) (_onDone: bool -> unit) : unit = jsNative

let private initPersonalization () =
    pinnedGames <- loadSetKey PINS_KEY
    favoriteTeams <- loadSetKey FAVS_KEY

/// Re-apply the scoreboard's filters. `renderControls` sets it to its own `apply`; Program.fs calls it when the viewer's services change, and a pin calls it too: the
/// `Watchable on My TV` and `My Slate` pills depend on state that changes without the pill being pressed. `ignore` until the controls exist.
let mutable refilter : unit -> unit = ignore

/// The viewer's services, as the filters read them. Set by `renderSlate` (which is handed the signal); empty until then.
let mutable private servicesNow : unit -> Set<Broadcast.Service> = fun () -> Set.empty

/// Called after any pin changes (the rail's pinned list redraws from it). Set by Program.fs; `ignore` until then.
let mutable onPinsChanged : unit -> unit = ignore

let private togglePin (gameId: string) =
    if Set.contains gameId pinnedGames then pinnedGames <- Set.remove gameId pinnedGames
    else pinnedGames <- Set.add gameId pinnedGames
    saveSetKey PINS_KEY pinnedGames
    // EVERY pin button for this game says the same thing, whichever one (the card's, the Dossier's) was pressed.
    let buttons = document.querySelectorAll (sprintf "[data-pin-btn=\"%s\"]" gameId)
    for i in 0 .. int buttons.length - 1 do
        (buttons.[i] :?> HTMLElement).textContent <- if Set.contains gameId pinnedGames then "★ Pinned" else "☆ Pin"
    onMySlateChanged |> Option.iter (fun f -> f ())
    refilter ()
    onPinsChanged ()

/// Is this game pinned to My Slate? (The Dossier's pin toggle reads it; the card's own button keeps its state in the same set.)
let isPinned (gameId: string) : bool = Set.contains gameId pinnedGames

/// Pin or unpin from outside the card (the Dossier's header). Same set, same storage, same redraw of My Slate and the pills as the card's own button.
let togglePinned (gameId: string) = togglePin gameId

/// Open the game Dossier for a game. Set by Program.fs (the drawer lives after this module in the compile order); `ignore` until then. Every Inspect affordance, the card's, the
/// rail's, One to Watch's and the palette's, calls it.
let mutable inspectHook : string -> unit = ignore

/// The slate's date as the page last rendered it, for the deep link.
let slateDate () : string = currentSlateDate

let private addFavoriteTeam (name: string) =
    let clean = name.Trim()
    if clean <> "" then
        favoriteTeams <- Set.add clean favoriteTeams
        saveSetKey FAVS_KEY favoriteTeams
        onMySlateChanged |> Option.iter (fun f -> f ())

let private removeFavoriteTeam (name: string) =
    favoriteTeams <- Set.remove name favoriteTeams
    saveSetKey FAVS_KEY favoriteTeams
    onMySlateChanged |> Option.iter (fun f -> f ())


type ScoreFilter =
    | FilterAll
    | FilterLive
    | FilterUpcoming
    | FilterFinal
    | FilterHasBrief
    | FilterNationalTv
    /// Free over the air, or on a service the viewer has: what they can actually watch (owner 2026-11-30, `Watchable on My TV`).
    | FilterWatchable
    /// The games pinned to My Slate.
    | FilterMySlate

/// What two of the filters need to know about the viewer, passed in so `matchesFilter` stays a pure function of its arguments.
type FilterContext =
    { Services: Set<Broadcast.Service>
      Pinned: Set<string> }

/// No services and nothing pinned: what the callers that predate these two filters, and most of the suite, pass.
let noFilterContext : FilterContext = { Services = Set.empty; Pinned = Set.empty }

let isNationalTv (g: Game) : bool =
    match Scout.broadcastOf g.Sport g.Streams with
    | Scout.NationalOnly _ -> true
    | _ -> false

/// Pure predicate used by the scoreboard toolbar so filter counts and visible cards never disagree.
let matchesFilter (ctx: FilterContext) (filter: ScoreFilter) (query: string) (hasBrief: bool) (state: GameState) (g: Game) : bool =
    let filterOk =
        match filter with
        | FilterAll -> true
        | FilterLive -> match state with InProgress _ -> true | _ -> false
        | FilterUpcoming -> match state with Scheduled -> true | _ -> false
        | FilterFinal -> match state with Final _ -> true | _ -> false
        | FilterHasBrief -> hasBrief
        | FilterNationalTv -> isNationalTv g
        | FilterWatchable ->
            match (Broadcast.resolveGame ctx.Services g).Access with
            | Broadcast.FreeOTA _ | Broadcast.CoveredBy _ -> true
            | Broadcast.RequiresAddOn _ | Broadcast.RegionalOnly _ | Broadcast.UnmappedOnly _ | Broadcast.NoBroadcast -> false
        | FilterMySlate -> Set.contains g.Id ctx.Pinned
    if not filterOk then false
    else
        let q = query.Trim().ToLowerInvariant()
        if q = "" then true
        else
            let hay =
                [ g.Home; g.Away; g.League; (sportMeta g.Sport).Label; defaultArg g.Streams ""; defaultArg g.Venue "" ]
                |> String.concat " "
                |> fun t -> t.ToLowerInvariant()
            hay.Contains q

let private sanitizeToken (raw: string) : string =
    raw
    |> Seq.map (fun c -> if System.Char.IsLetterOrDigit c then System.Char.ToLowerInvariant c else '-')
    |> Seq.toArray
    |> System.String

let safeCardDomId (gameId: string) : string = "card-" + sanitizeToken gameId

let sportAnchorId (sport: Sport) : string = "sport-" + sanitizeToken ((sportMeta sport).Label)

let mutable private resetActiveFilter : (unit -> unit) option = None

let private highlightCard (el: HTMLElement) =
    if el.hasAttribute "hidden" then
        resetActiveFilter |> Option.iter (fun f -> f ())
    el.scrollIntoView ()
    el.classList.remove "desk-card--flash"
    ignore el.offsetWidth
    el.classList.add "desk-card--flash"
    window.setTimeout ((fun () -> el.classList.remove "desk-card--flash"), 1600) |> ignore

/// Called before any jump to a scoreboard card: the card lives in the Board lens, so a jump from another lens must switch to it first. Program.fs sets it
/// (this module compiles before the code that owns the lens); `ignore` until then.
let mutable beforeJump : unit -> unit = ignore

/// The Spoiler Shield is one switch for the whole page, owned by Program.fs (it persists it and masks every surface). The scoreboard's own "Hide scores" button asks it
/// to flip; `ignore` until Program.fs sets it.
let mutable shieldHook : bool -> unit = ignore

/// Jump from another panel (Field's Pick, Scout's Pick, Deep Cuts, Pick'em) directly to a scoreboard card.
let jumpToGame (gameId: string) =
    beforeJump ()
    match document.getElementById (safeCardDomId gameId) with
    | null -> ()
    | el -> highlightCard el

/// Jump from a Weather venue row to the first scoreboard card at that venue.
let jumpToVenue (venueName: string) =
    beforeJump ()
    let cards = document.querySelectorAll "#desk .desk-card"
    let mutable found : HTMLElement option = None
    for i in 0 .. int cards.length - 1 do
        if found.IsNone then
            let node = cards.[i] :?> HTMLElement
            if node.getAttribute "data-venue" = venueName then found <- Some node
    match found with
    | Some el -> highlightCard el
    | None -> ()

/// Cross-panel link that jumps directly to a game's scoreboard card.
let gameJumpLink (gameId: string) (label: string) : HTMLElement =
    let a = el "a" "game-jump" label
    a.setAttribute ("href", "#" + safeCardDomId gameId)
    a.setAttribute ("data-jump-game", gameId)
    a.addEventListener ("click", fun ev ->
        ev.preventDefault ()
        jumpToGame gameId)
    a

/// Cross-panel link that jumps directly to the first scoreboard card at a venue.
let venueJumpLink (venueName: string) : HTMLElement =
    let a = el "a" "game-jump" venueName
    a.setAttribute ("href", "#panel-scoreboard")
    a.setAttribute ("data-jump-venue", venueName)
    a.addEventListener ("click", fun ev ->
        ev.preventDefault ()
        jumpToVenue venueName)
    a

type CardHandle =
    { Game: Game
      /// The archive's answer, set from outside the page's data (the test affordance).
      SetState: GameState -> unit
      /// What the live feed said about this game. `NoReading` puts the card back as the archive leaves it.
      SetReading: LiveScore.LiveReading -> unit
      /// Monotonic live poll update: merges a stamped reading through `LiveScore.mergeStampedReading` so stale/out-of-order responses cannot regress a card.
      MergeReading: Freshness.Stamped<LiveScore.LiveReading> -> unit
      /// Has the feed said this game is over (`FullTime`, `GameOver`)? The poll does not ask about a settled card.
      IsSettled: unit -> bool
      /// Is the feed's reading for this game in play right now (`LiveNow`, `HalfTime`)? The page's `Live now` line counts these.
      IsLive: unit -> bool
      /// The game's effective state (archive state with any live reading folded over it; never promotes a game to Final).
      EffectiveState: unit -> GameState
      /// The current live feed reading signal (for named-condition attention evaluation).
      CurrentReading: unit -> LiveScore.LiveReading
      /// The card's window has ended: a live answer it holds becomes `LiveStopped` (`LiveScore.stoppedFrom`). Any other reading, and no reading, is left alone, so calling it again changes nothing.
      MarkStopped: unit -> unit
      /// Live win probability from `/v2/games` (`None` until a live reading arrives).
      SetWinProb: LiveFeed.LiveWinProb option -> unit
      LiveWinProb: unit -> LiveFeed.LiveWinProb option }

let private watchNode (game: Game) (userServices: unit -> Set<Broadcast.Service>) : HTMLElement =
    let wrap = el "div" "desk-card__watch" ""
    wrap.setAttribute ("data-testid", "watch")
    let apply () =
        wrap.innerHTML <- ""
        let target = Broadcast.resolveGame (userServices ()) game
        match target.Access with
        | Broadcast.NoBroadcast ->
            wrap.removeAttribute "data-watch-access"
        | _ ->
            let accessKind =
                match target.Access with
                | Broadcast.FreeOTA _ -> "free-ota"
                | Broadcast.CoveredBy _ -> "covered"
                | Broadcast.RequiresAddOn _ -> "addon"
                | Broadcast.RegionalOnly _ -> "regional"
                | Broadcast.UnmappedOnly _ -> "unmapped"
                | Broadcast.NoBroadcast -> ""
            wrap.setAttribute ("data-watch-access", accessKind)
            if target.IsFreeOTA then
                wrap.appendChild (el "span" "desk-card__watch-badge desk-card__watch-badge--free" "FREE OTA") |> ignore
            elif accessKind = "covered" then
                wrap.appendChild (el "span" "desk-card__watch-badge desk-card__watch-badge--have" "IN YOUR SERVICES") |> ignore
            match target.Url with
            | Some url ->
                let a = document.createElement "a"
                a.className <- "desk-card__watch-link"
                a.setAttribute ("href", url)
                a.setAttribute ("target", "_blank")
                a.setAttribute ("rel", "noopener noreferrer")
                a.textContent <- sprintf "Watch on %s" target.Label
                a.addEventListener ("click", fun e -> e.stopPropagation())
                a.addEventListener ("keydown", fun e -> e.stopPropagation())
                wrap.appendChild a |> ignore
            | None ->
                wrap.appendChild (el "span" "desk-card__watch-text" target.Label) |> ignore
    apply ()
    Solid.createEffect apply
    wrap

/// Builds the card and mounts it. Returns its handle so scores can be pushed
/// reactively without re-rendering the card — the whole point of an island.
let render (mount: HTMLElement) (game: Game) (briefOpt: Brief option) (table: unit -> CardForecast.TableState) (userServices: unit -> Set<Broadcast.Service>) (cbbValues: Cbb.GameValues option) (zoneMap: CfbMap.GameMap option) : CardHandle =
    let state, setState = Solid.createSignal (gameState game)
    // The feed's reading, and what the card SHOWS: the archive's state with the reading folded over it. The archive's `Final`
    // always wins and a reading never makes a game Final (LiveScore.foldReading), so the amnesty zone stays closed until the
    // archive says the game is over.
    let reading, setReading = Solid.createSignal LiveScore.NoReading
    let liveWp, setLiveWp = Solid.createSignal (None : LiveFeed.LiveWinProb option)
    let shown = Solid.createMemo (fun () -> LiveScore.foldReading (state ()) (reading ()))
    // A count of how many times the page has been told anything about this game. The card's text depends on the WALL CLOCK (a started
    // row with no score reads `Start time passed`; the forecast is drawn only before kickoff), and a reading that leaves the state as
    // the archive has it (`NoReading`, `LiveUnavailable`) makes `shown` return the very same object, which a memo does not announce.
    // So a card drawn before kickoff kept `Scheduled <iso>` and its forecast after kickoff, beside a note saying the score was
    // unavailable (review 2026-11-11, semantics F1; reproduced against the compiled card). Everything that reads the clock reads
    // `shownNow`, which also reads this, so every answer from the feed re-reads it. Pull only: this is a count, not a timer.
    let heard, setHeard = Solid.createSignal 0
    let shownNow () =
        heard () |> ignore
        shown ()

    // Derived values that recompute reactively rather than being baked in at
    // render time.
    let display = Solid.createMemo (fun () -> scoreText game (shownNow ()))
    let status = Solid.createMemo (fun () -> displayStatusText (tzUseLocal ()) (startTimePassed game) game (shownNow ()))
    // Drama is state-derived now, not immutable: the number is permitted only
    // once the game is final, so the slot has to appear at the moment the game
    // ends and must never be present before it.
    let drama = Solid.createMemo (fun () -> dramaText game (shownNow ()))

    let card = el "div" "desk-card" ""
    card.id <- safeCardDomId game.Id
    card.setAttribute("data-game-id", game.Id)
    // The join key for weather. The card already shows the venue; this makes it
    // machine-readable so the weather fill does not have to parse the header.
    match game.Venue with
    | Some v -> card.setAttribute("data-venue", v)
    | None -> ()

    let children =
        // The sport is the group heading now, so the card header carries the
        // venue alone rather than repeating it on every card in the section.
        [ staticNode "desk-card__header" "" (defaultArg game.Venue "—")
          teamsNode game cbbValues
          stateNode "desk-card__score" "score" display
          (let n = el "time" "desk-card__status" ""
           n.setAttribute("data-slot", "status")
           match game.RawStartTime with
           | Some raw ->
               n.setAttribute("datetime", raw)
               n.setAttribute("data-raw-start", raw)
           | None -> ()
           Solid.createEffect (fun () -> n.textContent <- status ())
           n)
          // The feed's clock, `Full time`, or why there is no score. Only a card of a sport the feed is asked about has the node,
          // so every other card keeps its structure byte for byte.
          if (LiveScore.liveSportKey game.Sport).IsSome then
              let liveNode = stateNode "desk-card__live" "live" (fun () -> LiveScore.liveNoteFor (state ()) (reading ()))
              // The reason behind `live score unavailable`, as an attribute: the words on the card stay the same (CC-CMD: a named state).
              Solid.createEffect (fun () ->
                  match LiveScore.liveWhyFor (state ()) (reading ()) with
                  | "" -> liveNode.removeAttribute "data-why"
                  | why -> liveNode.setAttribute("data-why", why))
              liveNode
          stateNode "desk-card__drama" "drama" drama
          // Empty at render. Weather is asynchronous and the card is not, so
          // this is a slot rather than a value — filled by WeatherView.fillCards
          // when a reading arrives, and left empty when none does. An empty slot
          // is the honest state for "not asked yet" and "no reading", and the
          // panel is where the difference between those is stated.
          staticNode "desk-card__wx" "weather" ""
          staticNode "desk-card__odds" "odds" (oddsText game)
          match lineMovementText game with
          | Some mv -> staticNode "desk-card__move" "move" mv
          | None -> ()
          // Win probability in the shape the market actually has, through
          // Market.fs — two-way for most sports, three-way for soccer, and an
          // explicit "no draw price served" rather than a two-way complement
          // when a soccer market lacks the draw.
          stateNode "desk-card__winprob" "winprob" (fun () ->
              match liveWp () with
              | Some wp -> formatLiveWinProb game wp.HomeWin wp.Draw wp.AwayWin
              | None -> winProbabilityText game)
          // The model's line, under the market's and in its layout. Only modelled
          // cards (EPL and the three UEFA league-phase competitions) carry the
          // node, so every other card keeps its old structure byte for byte.
          if CardForecast.isModelledSport game.Sport then
              forecastNode game shownNow table
          staticNode "desk-card__desk" "desk" (deskText game)
          // College basketball: the vendor's conference and net rating per side, ESPN's poll rank where a side is ranked (`Cbb.valuesLine`; the relay forwards them as sent). Only a CBB card whose board
          // gave it something to say has the node, so every other card keeps its structure byte for byte.
          match cbbValues |> Option.bind (Cbb.valuesLine game) with
          | Some line -> staticNode "desk-card__cbb" "cbb" line
          | None -> ()
          if not (List.isEmpty (Broadcast.parseStreams game.Streams)) then
              watchNode game userServices
          // Where an AFLW card's data came from (Desk.sourceLineFor). Only an AFLW card has the node, so every other card keeps its structure byte for byte.
          match sourceLineFor game.Sport with
          | Some line -> staticNode "desk-card__source" "source" line
          | None -> () ]

    // Where the front-face children are hosted. For a card with no brief this is
    // the card itself, byte-for-byte the old structure so nothing that queries a
    // `.desk-card__*` descendant changes. For a flippable card it is the front
    // face of a flip container, one level deeper — still a descendant of
    // `.desk-card`, so those same queries, the weather fill, and the score
    // setters all keep resolving.
    // The join is the single authority on "is there a brief to show": `briefsByGame`
    // only ever yields a brief with non-whitespace text, so a `Some` here already
    // means there is prose to reveal. Re-checking the text at this layer would be
    // a second guard defending the same claim, which lets a mutation break one
    // and survive on the other — exactly what the gate caught when this had two.
    let flippable = briefOpt.IsSome

    let contentHost =
        if flippable then el "div" "desk-card__front" "" else card

    // odds is a staticNode deliberately, not by omission: it derives from the
    // immutable Game record, not from GameState, so it cannot go stale.
    // Anything that reads `state ()` must be a stateNode — which now includes
    // drama, because ADR-002 makes its visibility a function of game state.
    for child in children do
        contentHost.appendChild child |> ignore

    // The sparkline is appended only when the game is already final AT RENDER
    // TIME, which is deliberately narrower than the text drama slot.
    //
    // The text slot is a `stateNode`: it recomputes when the state signal
    // changes, so a game finishing while the page is open starts showing its
    // peak. The chart does not do that yet — a game that goes final in front of
    // you gets its caption and no bars until the next render. Stated because it
    // is a real gap, not a design: the honest fix is a reactive chart node, and
    // that is more machinery than one row of divs deserves until someone has
    // watched a game end on this page.
    match amnestyZone (gameState game) with
    | Some zone ->
        match DebriefView.renderFrontChip zone game with
        | Some chip -> contentHost.appendChild chip |> ignore
        | None -> ()
        match renderSparkline zone game with
        | Some spark -> contentHost.appendChild spark |> ignore
        | None -> ()
        match DebriefView.renderDebrief zone game briefOpt with
        | Some debrief -> contentHost.appendChild debrief |> ignore
        | None -> ()
    | None -> ()

    // The flip. A card with a joined brief becomes a disclosure that turns to
    // reveal the prose production wrote for this game — the first place any of
    // the journalism work is visible, and it renders text the desk was already
    // decoding and throwing away (`payload.Briefs`, read once, in the decoder).
    //
    // Semantically this is the WAI-ARIA disclosure pattern, not a decorative
    // effect: the card is a `button` with `aria-expanded`, the brief a region it
    // controls. The rotateY is how it looks; `aria-expanded` is what it means,
    // so a screen reader announces "expanded/collapsed" rather than "flipped".
    //
    // Nothing is generated. The desk shows the brief that arrived or no brief at
    // all — a card with no joined prose is not a button and offers no affordance,
    // which is the honest state, not a disabled-looking one.
    match briefOpt with
    | Some brief when flippable ->
        let text = (defaultArg brief.Text "").Trim()
        // id must be a valid token and must match aria-controls exactly. game.Id
        // can carry spaces ("La Liga_…"), so both sides read from one sanitised
        // value rather than two that could drift.
        let safeId =
            game.Id
            |> Seq.map (fun c -> if System.Char.IsLetterOrDigit c then c else '-')
            |> Seq.toArray
            |> System.String
        let panelId = "brief-" + safeId

        let front = contentHost
        // Real <button> disclosure trigger on the front face so the card itself carries
        // no outer role="button" (keeping nested <details> lineups/provenance valid ARIA
        // and letting readers select brief prose cleanly).
        let flipBtnFront = el "button" "desk-card__flip-btn desk-card__flip-hint" "Brief ›"
        flipBtnFront.setAttribute("type", "button")
        flipBtnFront.setAttribute("aria-expanded", "false")
        flipBtnFront.setAttribute("aria-controls", panelId)
        front.appendChild flipBtnFront |> ignore

        let back = el "div" "desk-card__brief" ""
        back.id <- panelId
        (match brief.BriefType with
         | Some t when t.Trim() <> "" ->
             back.appendChild (el "div" "desk-card__brief-kind" (t.Trim())) |> ignore
         | _ -> ())
        // A5: when the brief is from, only if it is older than the next cron tick
        // (the owner's ruling, 2026-12-18). The clock is read here, once, at the draw:
        // the page is pull only, so the label is the age at the pull and does not tick.
        (match BriefAge.asOfText System.DateTimeOffset.UtcNow brief.BriefType brief.UpdatedAt with
         | Some label -> back.appendChild (el "div" "desk-card__brief-asof" label) |> ignore
         | None -> ())
        back.appendChild (el "p" "desk-card__brief-text" text) |> ignore

        // Stage 2: the scoreline verdict, on the brief that made the claim.
        //
        // A scoreline in the prose is checked against the one fact the game row
        // settles — the final — by dominance, not equality: a mid-game "leads
        // 4-2" is CONSISTENT with a final of 8-6 because scores do not decrease.
        // The whole relation and the extractor are in `Scoreline.fs`; this reads
        // its verdict and says nothing when the brief makes no scoreline claim.
        //
        // `Unsettled` is the honest state for a game with no final yet — the
        // common case on a live scheduled slate — and it is NOT dressed up as a
        // pass. `verdictFor` uses the immutable final from the game row, so the
        // badge does not depend on the reactive score signal.
        // Hard integrity warnings stay ALWAYS visible right under the prose;
        // routine audit metadata (model provenance, anchoring, non-failing scoreline status)
        // is tucked into a collapsible Provenance disclosure so prose leads cleanly.
        let scorelineVerdict = Scoreline.verdictFor (Scoreline.final game.HomeScore game.AwayScore) text
        match scorelineVerdict with
        | Some Scoreline.Impossible ->
            back.appendChild (el "div" "desk-card__verdict desk-card__verdict--bad" "scoreline exceeds the final") |> ignore
        | _ -> ()

        // Stage 4: cross-sport contamination (always visible).
        match Journalism.crossSportTokens (sportMeta game.Sport).IsSoccer text with
        | [] -> ()
        | tokens ->
            let label =
                sprintf "cross-sport reference — this soccer brief names %s"
                    (String.concat ", " tokens)
            back.appendChild (el "div" "desk-card__verdict desk-card__verdict--bad" label)
            |> ignore

        // Stage 5: internal contradiction (always visible).
        match Scoreline.contradictoryLevelClaim text with
        | [] -> ()
        | words ->
            let label =
                sprintf "contradiction — states a lead yet calls the game a %s"
                    (String.concat ", " words)
            back.appendChild (el "div" "desk-card__verdict desk-card__verdict--bad" label)
            |> ignore

        // Routine audit metadata in a compact disclosure; clicking it must not flip the card.
        let provDetails = el "details" "desk-card__prov-details" ""
        provDetails.addEventListener("click", fun e -> e.stopPropagation ())
        provDetails.addEventListener("keydown", fun e -> e.stopPropagation ())
        provDetails.appendChild (el "summary" "desk-card__prov-summary" "Provenance ›") |> ignore

        match scorelineVerdict with
        | Some Scoreline.Consistent ->
            provDetails.appendChild (el "div" "desk-card__verdict desk-card__verdict--ok" "scoreline checks out") |> ignore
        | Some Scoreline.Unsettled ->
            provDetails.appendChild (el "div" "desk-card__verdict desk-card__verdict--wait" "scoreline — final not in yet") |> ignore
        | Some Scoreline.Impossible | None -> ()

        let provenance =
            Journalism.answeredFrom
                (Journalism.fallbackModel (defaultArg brief.Model "unknown"))
                None
                None
        let provText =
            match provenance with
            | Journalism.ProxySilent -> "answering model not recorded (proxy silent)"
            | Journalism.By m -> "answered by " + Journalism.answeringName m
            | Journalism.Unexpected(_, m) -> "answered by an unexpected model: " + Journalism.answeringName m
            | Journalism.Unusable(_, detail) -> "provenance unusable: " + detail
        provDetails.appendChild (el "div" "desk-card__brief-prov" provText) |> ignore
        (match brief.Model with
         | Some m when m.Trim() <> "" ->
             provDetails.appendChild (el "div" "desk-card__brief-fallback" ("declared fallback: " + m.Trim())) |> ignore
         | _ -> ())

        let stat, anchored = Journalism.anchoring text
        let anchorText =
            if stat = 0 then "no stat sentences to anchor"
            else sprintf "%d of %d stat sentence(s) carry a time window" anchored stat
        provDetails.appendChild (el "div" "desk-card__brief-anchor" anchorText) |> ignore
        back.appendChild provDetails |> ignore

        let flipBtnBack = el "button" "desk-card__flip-btn desk-card__flip-btn--back" "‹ Score"
        flipBtnBack.setAttribute("type", "button")
        flipBtnBack.setAttribute("aria-expanded", "true")
        flipBtnBack.setAttribute("aria-controls", panelId)
        back.appendChild flipBtnBack |> ignore

        let flip = el "div" "desk-card__flip" ""
        flip.appendChild front |> ignore
        flip.appendChild back |> ignore
        card.appendChild flip |> ignore

        card.classList.add "desk-card--flippable"

        let toggle () =
            let open_ = card.classList.contains "is-flipped"
            let nextOpen = not open_
            if nextOpen then card.classList.add "is-flipped"
            else card.classList.remove "is-flipped"
            let expanded = if nextOpen then "true" else "false"
            flipBtnFront.setAttribute("aria-expanded", expanded)
            flipBtnBack.setAttribute("aria-expanded", expanded)

        flipBtnFront.addEventListener("click", fun e -> e.stopPropagation (); toggle ())
        flipBtnBack.addEventListener("click", fun e -> e.stopPropagation (); toggle ())
        // A tap on the card's body turns it over on a wide viewport. Below 1024 px that same tap opens the Dossier (which carries the brief), and the "Brief ›" button turns the card.
        card.addEventListener("click", fun e ->
            if not (hasTextSelection ()) && not (isInteractiveTarget e.target) && window.innerWidth >= Dossier.TAP_OPENS_BELOW_PX then
                toggle ())
    | _ -> ()

    // The lineup disclosure sits below both faces of a flippable card, so it is
    // there whichever face is showing.
    (match lineupAffordance game with
     | Some node -> card.appendChild node |> ignore
     | None -> ())

    // The college football zone map, on the two games a map was made for (`CfbMapView.fs`); nothing on any other card.
    (match CfbMapView.affordance zoneMap with
     | Some node -> card.appendChild node |> ignore
     | None -> ())

    // Compact card actions: Pin to My Slate + Copy direct ?date=&game= link + Reveal (in spoiler-free mode).
    let actions = el "div" "desk-card__actions" ""
    let pinBtn = el "button" "desk-card__act" (if Set.contains game.Id pinnedGames then "★ Pinned" else "☆ Pin")
    pinBtn.setAttribute("type", "button")
    pinBtn.setAttribute("data-pin-btn", game.Id)
    pinBtn.addEventListener("click", fun e ->
        e.stopPropagation ()
        togglePin game.Id
        let on = Set.contains game.Id pinnedGames
        pinBtn.textContent <- if on then "★ Pinned" else "☆ Pin")
    // INSPECT ⤢ opens the game's Dossier (slide-over). A real button, so the card itself still carries no role="button".
    let inspectBtn = el "button" "desk-card__act desk-card__inspect" "Inspect ⤢"
    inspectBtn.setAttribute("type", "button")
    inspectBtn.setAttribute("data-inspect-btn", game.Id)
    inspectBtn.setAttribute("aria-label", sprintf "Open the dossier for %s" (matchupText game.Sport game.Home game.Away))
    inspectBtn.addEventListener("click", fun e ->
        e.stopPropagation ()
        inspectHook game.Id)
    actions.appendChild inspectBtn |> ignore
    actions.appendChild pinBtn |> ignore
    // TAP A CARD (owner: below 1024 px): the card's own body opens its Dossier. Anything that already has a job (links, buttons, the brief's disclosure, fields) keeps it.
    card.addEventListener("click", fun e ->
        if Dossier.tapOpens window.innerWidth (isInteractiveTarget e.target) (hasTextSelection ()) then inspectHook game.Id)

    let linkBtn = el "button" "desk-card__act" "Link"
    linkBtn.setAttribute("type", "button")
    linkBtn.addEventListener("click", fun e ->
        e.stopPropagation ()
        let q =
            Desk.withQueryParam (if currentSlateDate <> "" then "?date=" + currentSlateDate else window.location.search) "game" game.Id
        let fullUrl = window.location.origin + window.location.pathname + q
        copyText fullUrl (fun ok ->
            linkBtn.textContent <- (if ok then "Copied" else "Copy failed")
            window.setTimeout ((fun () -> linkBtn.textContent <- "Link"), 1400) |> ignore))
    actions.appendChild linkBtn |> ignore

    if game.StartTime.IsSome then
        let icsBtn = el "button" "desk-card__act" ".ics"
        icsBtn.setAttribute("type", "button")
        icsBtn.setAttribute("data-ics-btn", game.Id)
        icsBtn.setAttribute("title", "Add to calendar (.ics)")
        icsBtn.addEventListener("click", fun e ->
            e.stopPropagation ()
            Calendar.downloadEvent (userServices ()) game)
        actions.appendChild icsBtn |> ignore

    let revealBtn = el "button" "desk-card__act desk-card__reveal" "Reveal score"
    revealBtn.setAttribute("type", "button")
    revealBtn.addEventListener("click", fun e ->
        e.stopPropagation ()
        let rev = card.getAttribute "data-revealed" = "true"
        if rev then
            card.removeAttribute "data-revealed"
            revealBtn.textContent <- "Reveal score"
        else
            card.setAttribute("data-revealed", "true")
            revealBtn.textContent <- "Hide score")
    actions.appendChild revealBtn |> ignore
    card.appendChild actions |> ignore

    mount.appendChild card |> ignore

    let mutable lastStamped : Freshness.Stamped<LiveScore.LiveReading> option = None

    { Game = game
      SetState = setState
      SetReading =
        fun r ->
            lastStamped <- None
            setReading r
            setHeard (heard () + 1)
      MergeReading =
        fun incoming ->
            let merged = LiveScore.mergeStampedReading lastStamped incoming
            lastStamped <- Some merged
            setReading merged.Value
            setHeard (heard () + 1)
      IsSettled = fun () -> LiveScore.isSettled (reading ())
      IsLive =
        fun () ->
            match reading () with
            | LiveScore.LiveNow _
            | LiveScore.HalfTime _ -> true
            | _ -> false
      EffectiveState = fun () -> shown ()
      CurrentReading = fun () -> reading ()
      MarkStopped =
        fun () ->
            match reading () with
            | LiveScore.LiveNow _
            | LiveScore.HalfTime _ ->
                setReading (LiveScore.stoppedFrom (reading ()))
                setHeard (heard () + 1)
            | _ -> ()
      SetWinProb = setLiveWp
      LiveWinProb = liveWp }

/// Renders the whole slate, grouped by sport, and returns the card handles in
/// DOM order so index 0 always addresses the first card on screen.
///
/// Groups are ordered by size descending then name, so a 20-game MLB slate leads
/// and a single cup tie does not. Deterministic either way — no reliance on the
/// order the relay happened to return.
///
/// Cards keep their `.desk-card` class and are merely nested one level deeper,
/// so every existing check that counts or queries cards is unaffected by the
/// grouping.
///
/// `table` is the standings, ONE accessor for the whole slate. A card reads it
/// and never fetches: the request is made once by the caller, so thirty cards
/// cannot become thirty requests.
/// Slate-level briefs (`slate`, `night_owl`, `bracket_delta`) with non-empty prose.
let slateBriefs (briefs: Brief list) : Brief list =
    briefs
    |> List.filter (fun b ->
        Journalism.isSlateLevelBrief b.BriefType
        && not (System.String.IsNullOrWhiteSpace(defaultArg b.Text "")))

type SlateBriefGroups =
    { Slate: Brief list
      NightOwl: Brief list
      BracketDelta: Brief list }

/// Separate slate-wide briefs, Night Owl briefs, and Bracket Delta briefs into
/// their own groups so they are never dumped together in one flat list.
let groupSlateBriefs (briefs: Brief list) : SlateBriefGroups =
    let valid = slateBriefs briefs
    let ofKind target =
        valid
        |> List.filter (fun b ->
            match b.BriefType |> Option.map Journalism.briefTypeOfString with
            | Some k -> k = target
            | None -> false)
    { Slate = ofKind Journalism.Slate
      NightOwl = ofKind Journalism.NightOwl
      BracketDelta = ofKind Journalism.BracketDelta }

/// Count of games on the slate that have a joined non-empty brief, out of total games.
let briefCoverage (games: Game list) (briefs: Brief list) : int * int =
    let byGame = briefsByGame games briefs
    let briefed =
        games
        |> List.filter (fun g ->
            match Map.tryFind g.Id byGame with
            | Some b -> not (System.String.IsNullOrWhiteSpace(defaultArg b.Text ""))
            | None -> false)
        |> List.length
    briefed, List.length games

let renderSlate (mount: HTMLElement) (games: Game list) (briefs: Brief list) (tableFor: Sport -> CardForecast.TableState) (userServices: unit -> Set<Broadcast.Service>) (cbb: Cbb.Overlay) (zoneMaps: CfbMap.Maps) =
    initPersonalization ()
    servicesNow <- userServices
    let handles = ResizeArray<CardHandle>()

    // game.Id -> its brief, resolved once for the whole slate. Empty when the
    // payload carried no briefs, which is the common case on a scheduled slate
    // and leaves every card in its old flat form.
    let byGame = briefsByGame games briefs

    // Ordering is by the registry's label, not by the raw relay string, so it
    // stays stable even if the relay renames a competition it already serves.
    let groups =
        games
        |> List.groupBy (fun g -> g.Sport)
        |> List.sortBy (fun (sport, gs) -> (-(List.length gs), (sportMeta sport).Label))

    for (sport, gs) in groups do
        let meta = sportMeta sport
        let section = el "section" "sport-group" ""
        section.id <- sportAnchorId sport
        section.setAttribute("data-sport", meta.Label)

        // An unmodelled sport is stated on the page rather than rendered as
        // though it were understood. The convention for its fixtures is unknown,
        // so saying nothing would be claiming knowledge the registry lacks.
        if not meta.Modelled then
            section.setAttribute("data-unmodelled", "true")

        let heading =
            if meta.Modelled then sprintf "%s · %d" meta.Label (List.length gs)
            else sprintf "%s · %d · UNMODELLED SPORT" meta.Label (List.length gs)

        let title = el "h2" "sport-group__title" heading
        section.appendChild title |> ignore

        // The credit line the vendor's terms ask to be shown beside its data, as the relay served it: on the college basketball group, and only when the values were attached.
        if sport = Sport.CBB then
            match Cbb.creditOf cbb with
            | Some credit ->
                let line = el "p" "sport-group__credit" credit
                line.setAttribute("data-testid", "cbb-credit")
                section.appendChild line |> ignore
            | None -> ()

        let grid = el "div" "sport-group__grid" ""
        for game in gs do
            handles.Add(render grid game (Map.tryFind game.Id byGame) (fun () -> tableFor sport) userServices (Cbb.valuesFor cbb game) (CfbMap.mapFor zoneMaps game))
        section.appendChild grid |> ignore

        mount.appendChild section |> ignore

    handles

/// Populate the sticky jump bar with links to every `[data-stack]` section and sport pills with counts.
let renderJumpBar (mount: HTMLElement) (games: Game list) =
    mount.innerHTML <- ""
    let sections =
        [ ("#panel-scoreboard", "Scoreboard")
          ("#panel-field-pick", "Field's Pick")
          ("#panel-scout-pick", "Scout's Pick")
          ("#panel-deep-cuts", "Deep Cuts")
          ("#panel-desk-note", "Desk Briefs")
          ("#panel-pickem", "Pick'em")
          ("#panel-stats", "Stats")
          ("#panel-weather", "Weather")
          ("#panel-watch-free", "Watch Free") ]
    let secGroup = el "div" "jump-bar__group" ""
    for (href, label) in sections do
        let a = el "a" "jump-bar__link" label
        a.setAttribute("href", href)
        secGroup.appendChild a |> ignore
    mount.appendChild secGroup |> ignore

    let sportGroups =
        games
        |> List.groupBy (fun g -> g.Sport)
        |> List.sortBy (fun (sp, gs) -> (-(List.length gs), (sportMeta sp).Label))
    if not sportGroups.IsEmpty then
        let spGroup = el "div" "jump-bar__group jump-bar__sports" ""
        for (sp, gs) in sportGroups do
            let label = sprintf "%s %d" (sportMeta sp).Label (List.length gs)
            let a = el "a" "jump-bar__pill" label
            a.setAttribute("href", "#" + sportAnchorId sp)
            spGroup.appendChild a |> ignore
        mount.appendChild spGroup |> ignore

/// Render the scoreboard quick-filter chips, team/network search, ET/Local toggle,
/// and Compact/Detailed density toggle. Always shows `Showing X of Y games`.
let renderControls
    (mount: HTMLElement)
    (deskMount: HTMLElement)
    (handles: ResizeArray<CardHandle>)
    (briefs: Brief list) =
    mount.innerHTML <- ""
    let games = handles |> Seq.map (fun h -> h.Game) |> List.ofSeq
    let byGame = briefsByGame games briefs
    let briefedIds =
        byGame
        |> Map.filter (fun _ b -> not (System.String.IsNullOrWhiteSpace(defaultArg b.Text "")))
        |> Map.keys
        |> Set.ofSeq

    let mutable activeFilter = FilterAll
    let mutable searchQuery = ""
    let mutable compact = deskMount.classList.contains "is-compact"

    let sportSlugsPresent =
        games
        |> List.groupBy (fun g -> g.Sport)
        |> List.sortBy (fun (sp, gs) -> (-(List.length gs), (sportMeta sp).Label))
        |> List.map (fun (sp, gs) -> sanitizeToken ((sportMeta sp).Label), (sportMeta sp).Label, List.length gs)

    let initialSport =
        match Desk.queryParamFrom window.location.search "sport" with
        | Some raw ->
            let slug = sanitizeToken raw
            if sportSlugsPresent |> List.exists (fun (s, _, _) -> s = slug) then slug else ""
        | None -> ""
    let mutable selectedSportSlug = initialSport

    let countEl = el "span" "sb-count" ""
    countEl.id <- "sb-filter-count"
    countEl.setAttribute("role", "status")

    let chipBtns = ResizeArray<ScoreFilter * HTMLElement>()
    let searchInput = el "input" "sb-search" "" :?> HTMLInputElement
    searchInput.id <- "sb-search"
    searchInput.``type`` <- "search"
    searchInput.placeholder <- "Filter teams, leagues, TV…"
    searchInput.setAttribute("aria-label", "Filter scoreboard games")

    let sportSelect = document.createElement "select" :?> HTMLSelectElement
    sportSelect.id <- "sb-sport-select"
    sportSelect.className <- "sb-toggle"
    sportSelect.setAttribute("aria-label", "Filter by sport")
    let allOpt = document.createElement "option" :?> HTMLOptionElement
    allOpt.value <- ""
    allOpt.textContent <- "All sports"
    sportSelect.appendChild allOpt |> ignore
    for (slug, label, n) in sportSlugsPresent do
        let opt = document.createElement "option" :?> HTMLOptionElement
        opt.value <- slug
        opt.textContent <- sprintf "%s (%d)" label n
        sportSelect.appendChild opt |> ignore
    sportSelect.value <- selectedSportSlug

    let syncSportUrl (slug: string) =
        let nextSearch =
            if slug = "" then Desk.withoutQueryParam window.location.search "sport"
            else Desk.withQueryParam window.location.search "sport" slug
        if nextSearch <> window.location.search then
            window.history.replaceState (null, "", window.location.pathname + nextSearch + window.location.hash)

    let apply () =
        let total = handles.Count
        let mutable shownCount = 0
        for h in handles do
            let hasBrief = Set.contains h.Game.Id briefedIds
            let sportOk = selectedSportSlug = "" || sanitizeToken ((sportMeta h.Game.Sport).Label) = selectedSportSlug
            let keep = sportOk && matchesFilter { Services = servicesNow (); Pinned = pinnedGames } activeFilter searchQuery hasBrief (h.EffectiveState ()) h.Game
            match document.getElementById (safeCardDomId h.Game.Id) with
            | null -> ()
            | card ->
                if keep then
                    card.removeAttribute "hidden"
                    shownCount <- shownCount + 1
                else
                    card.setAttribute("hidden", "")
        // Hide sport-group wrappers whose cards are all filtered out so empty headings don't linger.
        let groups = deskMount.querySelectorAll ".sport-group"
        for i in 0 .. int groups.length - 1 do
            let sec = groups.[i] :?> HTMLElement
            let visibleInGroup = sec.querySelectorAll ".desk-card:not([hidden])"
            if int visibleInGroup.length = 0 then sec.setAttribute("hidden", "")
            else sec.removeAttribute "hidden"
        countEl.textContent <- sprintf "Showing %d of %d games" shownCount total
        for (f, btn) in chipBtns do
            let on = (f = activeFilter)
            btn.setAttribute("aria-pressed", if on then "true" else "false")
            if on then btn.classList.add "sb-chip--on" else btn.classList.remove "sb-chip--on"

    // The Watchable and My Slate pills read state that changes elsewhere (the viewer's services, a pin): those changes call this.
    refilter <- apply

    sportSelect.addEventListener("change", fun _ ->
        selectedSportSlug <- sportSelect.value
        syncSportUrl selectedSportSlug
        apply ())

    resetActiveFilter <- Some (fun () ->
        activeFilter <- FilterAll
        searchQuery <- ""
        searchInput.value <- ""
        selectedSportSlug <- ""
        sportSelect.value <- ""
        syncSportUrl ""
        apply ())

    let chipsRow = el "div" "sb-chips" ""
    let filters =
        [ (FilterAll, "All")
          (FilterLive, "Live")
          (FilterUpcoming, "Upcoming")
          (FilterFinal, "Final")
          (FilterHasBrief, "Has brief")
          (FilterNationalTv, "National TV")
          (FilterWatchable, "Watchable on My TV")
          (FilterMySlate, "My Slate") ]
    for (f, label) in filters do
        let btn = el "button" "sb-chip" label
        btn.setAttribute("type", "button")
        btn.setAttribute("data-filter", label.ToLowerInvariant().Replace(" ", "-"))
        btn.addEventListener("click", fun _ ->
            activeFilter <- f
            apply ())
        chipBtns.Add(f, btn)
        chipsRow.appendChild btn |> ignore

    searchInput.addEventListener("input", fun _ ->
        searchQuery <- searchInput.value
        apply ())

    let tzBtn = el "button" "sb-toggle" (if tzUseLocal () then "Times: Local" else "Times: ET")
    tzBtn.id <- "sb-tz-toggle"
    tzBtn.setAttribute("type", "button")
    tzBtn.addEventListener("click", fun _ ->
        let next = not (tzUseLocal ())
        setTzUseLocal next
        tzBtn.textContent <- if next then "Times: Local" else "Times: ET")

    let densityBtn = el "button" "sb-toggle" (if compact then "View: Compact" else "View: Detailed")
    densityBtn.id <- "sb-density-toggle"
    densityBtn.setAttribute("type", "button")
    densityBtn.setAttribute("aria-pressed", if compact then "true" else "false")
    densityBtn.addEventListener("click", fun _ ->
        compact <- not compact
        if compact then deskMount.classList.add "is-compact"
        else deskMount.classList.remove "is-compact"
        densityBtn.textContent <- if compact then "View: Compact" else "View: Detailed"
        densityBtn.setAttribute("aria-pressed", if compact then "true" else "false"))

    let mutable spoilerFree = deskMount.classList.contains "is-spoiler-free"
    let spoilerBtn = el "button" "sb-toggle" (if spoilerFree then "Scores: Hidden" else "Hide scores")
    spoilerBtn.id <- "sb-spoiler-toggle"
    spoilerBtn.setAttribute("type", "button")
    spoilerBtn.setAttribute("aria-pressed", if spoilerFree then "true" else "false")
    spoilerBtn.addEventListener("click", fun _ ->
        // The page-wide Shield owns the state (and the label, via `applyShield` in Program.fs); this button only asks it to flip.
        shieldHook (not (deskMount.classList.contains "is-spoiler-free"))
        spoilerFree <- deskMount.classList.contains "is-spoiler-free"
        spoilerBtn.textContent <- if spoilerFree then "Scores: Hidden" else "Hide scores"
        spoilerBtn.setAttribute("aria-pressed", if spoilerFree then "true" else "false"))

    // Planning view switcher: By Sport (default #desk) | By Window (time of day) | By Network (broadcast outlet). Labels only changed 2026-11-30 (owner, Option 1): the mode keys "time" and "tv" and both groupings are as they were.
    let altMount = document.getElementById "desk-alt"
    let viewBtns = ResizeArray<string * HTMLElement>()
    let renderAltView (mode: string) =
        match altMount with
        | null -> ()
        | am ->
            am.innerHTML <- ""
            if mode = "sport" then
                am.setAttribute("hidden", "")
                deskMount.removeAttribute "hidden"
            else
                deskMount.setAttribute("hidden", "")
                am.removeAttribute "hidden"
                let buckets =
                    if mode = "time" then
                        games
                        |> List.groupBy timeWindowOf
                        |> List.sortBy (fun (k, _) -> timeWindowOrder |> List.tryFindIndex ((=) k) |> Option.defaultValue 99)
                    else
                        games
                        |> List.collect (fun g -> tvNetworksOf g |> List.map (fun net -> net, g))
                        |> List.groupBy fst
                        |> List.map (fun (net, pairs) -> net, pairs |> List.map snd)
                        |> List.sortBy (fun (net, gs) -> (-(List.length gs), net))
                for (heading, gs) in buckets do
                    let sec = el "section" "alt-group" ""
                    sec.appendChild (el "h3" "alt-group__title" (sprintf "%s · %d" heading (List.length gs))) |> ignore
                    let ul = el "ul" "alt-group__list" ""
                    for g in gs |> List.sortBy (fun x -> x.StartTime |> Option.defaultValue System.DateTimeOffset.MaxValue) do
                        let li = el "li" "alt-group__item" ""
                        let a = gameJumpLink g.Id (matchupText g.Sport g.Home g.Away)
                        a.addEventListener("click", fun _ ->
                            // Switch back to By Sport so the target card is visible when jumped to
                            for (m, b) in viewBtns do
                                let on = (m = "sport")
                                b.setAttribute("aria-pressed", if on then "true" else "false")
                                if on then b.classList.add "sb-chip--on" else b.classList.remove "sb-chip--on"
                            am.setAttribute("hidden", "")
                            deskMount.removeAttribute "hidden"
                            jumpToGame g.Id)
                        li.appendChild a |> ignore
                        let meta =
                            sprintf " · %s · %s" (sportMeta g.Sport).Label (displayStatusText (tzUseLocal ()) (startTimePassed g) g (gameState g))
                        li.appendChild (el "span" "alt-group__meta" meta) |> ignore
                        ul.appendChild li |> ignore
                    sec.appendChild ul |> ignore
                    am.appendChild sec |> ignore

    let mutable activeViewMode = "sport"
    let moreDetails = el "details" "sb-more" ""
    moreDetails.id <- "sb-more-controls"
    let moreSummary = el "summary" "sb-more__summary" "Filters & View"
    moreSummary.id <- "sb-more-controls-summary"
    let syncMoreSummary () =
        let activeCount =
            (if activeFilter <> FilterAll then 1 else 0)
            + (if activeViewMode <> "sport" then 1 else 0)
            + (if compact then 1 else 0)
            + (if spoilerFree then 1 else 0)
            + (if tzUseLocal () then 1 else 0)
        if activeCount > 0 then
            moreSummary.textContent <- sprintf "Filters & View (%d)" activeCount
            moreDetails.setAttribute("data-active", "true")
        else
            moreSummary.textContent <- "Filters & View"
            moreDetails.removeAttribute "data-active"

    tzBtn.addEventListener("click", fun _ -> syncMoreSummary ())
    densityBtn.addEventListener("click", fun _ -> syncMoreSummary ())
    spoilerBtn.addEventListener("click", fun _ -> syncMoreSummary ())
    for (_, btn) in chipBtns do
        btn.addEventListener("click", fun _ -> syncMoreSummary ())

    let viewRow = el "div" "sb-views" ""
    for (mode, label) in [ ("sport", "By Sport"); ("time", "By Window"); ("tv", "By Network") ] do
        let b = el "button" (if mode = "sport" then "sb-chip sb-chip--on" else "sb-chip") label
        b.setAttribute("type", "button")
        b.setAttribute("data-view", mode)
        b.setAttribute("aria-pressed", if mode = "sport" then "true" else "false")
        b.addEventListener("click", fun _ ->
            activeViewMode <- mode
            for (m, btn) in viewBtns do
                let on = (m = mode)
                btn.setAttribute("aria-pressed", if on then "true" else "false")
                if on then btn.classList.add "sb-chip--on" else btn.classList.remove "sb-chip--on"
            renderAltView mode
            syncMoreSummary ())
        viewBtns.Add(mode, b)
        viewRow.appendChild b |> ignore

    let togglesRow = el "div" "sb-more__row" ""
    togglesRow.appendChild tzBtn |> ignore
    togglesRow.appendChild densityBtn |> ignore
    togglesRow.appendChild spoilerBtn |> ignore

    let moreBody = el "div" "sb-more__body" ""
    moreBody.appendChild viewRow |> ignore
    moreBody.appendChild chipsRow |> ignore
    moreBody.appendChild togglesRow |> ignore
    moreDetails.appendChild moreSummary |> ignore
    moreDetails.appendChild moreBody |> ignore

    let toolsRow = el "div" "sb-tools" ""
    toolsRow.appendChild searchInput |> ignore
    toolsRow.appendChild sportSelect |> ignore
    toolsRow.appendChild moreDetails |> ignore
    toolsRow.appendChild countEl |> ignore

    mount.appendChild toolsRow |> ignore
    syncMoreSummary ()
    apply ()

/// Match a brief to its game on the slate (for Night Owl sport grouping and jump links).
let private findGameForBrief (games: Game list) (b: Brief) : Game option =
    match b.GameId with
    | None -> None
    | Some rawId ->
        let trimmed = rawId.Trim()
        let espnStripped =
            if trimmed.StartsWith "espn:" then trimmed.Substring 5 else trimmed
        games
        |> List.tryFind (fun g ->
            g.Id = trimmed
            || g.EspnEventId = Some trimmed
            || g.EspnEventId = Some espnStripped)

/// Render Desk Briefs in its own dedicated section, grouped into Slate Briefs,
/// Night Owl (sub-grouped by sport with jump links to each game), and Bracket Delta.
let renderDeskBriefs (mount: HTMLElement) (games: Game list) (briefs: Brief list) =
    mount.innerHTML <- ""
    let groups = groupSlateBriefs briefs
    if groups.Slate.IsEmpty && groups.NightOwl.IsEmpty && groups.BracketDelta.IsEmpty then
        mount.setAttribute("data-collapse", "no slate or night owl briefs in this payload")
    else
        mount.removeAttribute "data-collapse"
        let wrap = el "div" "desk-note__panel" ""
        let h2 = el "h2" "" "Desk Briefs"
        wrap.appendChild h2 |> ignore
        let sub = el "p" "pick-panel__what" "Slate overviews and Night Owl recaps, grouped separately from the scoreboard."
        wrap.appendChild sub |> ignore

        let renderFlatGroup (key: string) (title: string) (items: Brief list) =
            if not items.IsEmpty then
                let grp = el "div" "desk-note__group" ""
                grp.setAttribute("data-brief-group", key)
                let h3 = el "h3" "desk-note__group-title" (sprintf "%s · %d" title (List.length items))
                grp.appendChild h3 |> ignore
                let list = el "div" "desk-note__list" ""
                for b in items do
                    let card = el "article" "desk-note__card" ""
                    match b.Id with
                    | Some id when not (System.String.IsNullOrWhiteSpace id) ->
                        let meta = el "div" "desk-note__meta" id
                        card.appendChild meta |> ignore
                    | _ -> ()
                    let p = el "p" "desk-note__text" ((defaultArg b.Text "").Trim())
                    card.appendChild p |> ignore
                    list.appendChild card |> ignore
                grp.appendChild list |> ignore
                wrap.appendChild grp |> ignore

        renderFlatGroup "slate" "Slate Briefs" groups.Slate

        if not groups.NightOwl.IsEmpty then
            let grp = el "div" "desk-note__group" ""
            grp.setAttribute("data-brief-group", "night_owl")
            let h3 = el "h3" "desk-note__group-title" (sprintf "Night Owl · %d" (List.length groups.NightOwl))
            grp.appendChild h3 |> ignore
            let bySport =
                groups.NightOwl
                |> List.map (fun b ->
                    let gOpt = findGameForBrief games b
                    let sportLabel =
                        match gOpt with
                        | Some g -> (sportMeta g.Sport).Label
                        | None -> "Other"
                    sportLabel, gOpt, b)
                |> List.groupBy (fun (lbl, _, _) -> lbl)
                |> List.sortBy (fun (lbl, rows) -> (-(List.length rows), lbl))
            let spWrap = el "div" "desk-note__sports" ""
            for (sportLabel, rows) in bySport do
                let det = el "details" "desk-note__sport" ""
                let sum = el "summary" "desk-note__sport-summary" (sprintf "%s · %d" sportLabel (List.length rows))
                det.appendChild sum |> ignore
                let list = el "div" "desk-note__list" ""
                for (_, gOpt, b) in rows do
                    let card = el "article" "desk-note__card" ""
                    match gOpt with
                    | Some g ->
                        let head = el "div" "desk-note__meta" ""
                        head.appendChild (gameJumpLink g.Id (matchupText g.Sport g.Home g.Away)) |> ignore
                        card.appendChild head |> ignore
                    | None -> ()
                    let p = el "p" "desk-note__text" ((defaultArg b.Text "").Trim())
                    card.appendChild p |> ignore
                    list.appendChild card |> ignore
                det.appendChild list |> ignore
                spWrap.appendChild det |> ignore
            grp.appendChild spWrap |> ignore
            wrap.appendChild grp |> ignore

        renderFlatGroup "bracket_delta" "Bracket Delta" groups.BracketDelta
        mount.appendChild wrap |> ignore

let setSlateDate (iso: string) = currentSlateDate <- iso

/// Render the My Slate / Following strip (pinned games + favorite teams) above #panel-scoreboard.
/// Stays hidden when the viewer has neither pinned games nor favorite teams matching today's slate.
let renderMySlate (mount: HTMLElement) (games: Game list) =
    let draw () =
        mount.innerHTML <- ""
        let pinned = games |> List.filter (fun g -> Set.contains g.Id pinnedGames)
        let favMatches =
            if Set.isEmpty favoriteTeams then []
            else
                games
                |> List.filter (fun g ->
                    not (Set.contains g.Id pinnedGames)
                    && favoriteTeams |> Set.exists (fun fav ->
                        let fl = fav.ToLowerInvariant()
                        g.Home.ToLowerInvariant().Contains fl || g.Away.ToLowerInvariant().Contains fl))
        if pinned.IsEmpty && favMatches.IsEmpty && Set.isEmpty favoriteTeams then
            mount.setAttribute("hidden", "")
        else
            mount.removeAttribute "hidden"
            let head = el "div" "my-slate__head" ""
            head.appendChild (el "span" "my-slate__title" (sprintf "My Slate · %d pinned · %d following" (List.length pinned) (List.length favMatches))) |> ignore
            let form = el "span" "my-slate__form" ""
            let inp = el "input" "my-slate__input" "" :?> HTMLInputElement
            inp.placeholder <- "Follow team…"
            inp.setAttribute("aria-label", "Follow a team")
            let addBtn = el "button" "sb-toggle" "+ Follow"
            addBtn.setAttribute("type", "button")
            addBtn.addEventListener("click", fun _ ->
                addFavoriteTeam inp.value
                inp.value <- "")
            form.appendChild inp |> ignore
            form.appendChild addBtn |> ignore
            head.appendChild form |> ignore
            mount.appendChild head |> ignore

            if not (Set.isEmpty favoriteTeams) then
                let favRow = el "div" "my-slate__favs" ""
                for fav in favoriteTeams do
                    let chip = el "button" "sb-chip" (fav + " ×")
                    chip.setAttribute("type", "button")
                    chip.setAttribute("title", "Stop following " + fav)
                    chip.addEventListener("click", fun _ -> removeFavoriteTeam fav)
                    favRow.appendChild chip |> ignore
                mount.appendChild favRow |> ignore

            let list = el "div" "my-slate__items" ""
            for g in pinned @ favMatches do
                let a = gameJumpLink g.Id (sprintf "%s (%s)" (matchupText g.Sport g.Home g.Away) (sportMeta g.Sport).Label)
                a.classList.add "my-slate__pill"
                list.appendChild a |> ignore
            mount.appendChild list |> ignore

    onMySlateChanged <- Some draw
    draw ()

/// Strictly post-game Morning After Amnesty Digest: every game MUST produce a `Desk.amnestyZone`
/// witness (`Final` only), so live games can never enter or leak drama peaks.
type MorningAfterSummary =
    { FinalsCount: int
      OvertimeGames: Game list
      ClosingUpsets: (Game * string) list
      TopDrama: (Game * string) list }

let morningAfterSummary (games: Game list) : MorningAfterSummary =
    let finals =
        games
        |> List.choose (fun g ->
            match amnestyZone (gameState g) with
            | Some zone -> Some(zone, g)
            | None -> None)
    let ot = finals |> List.choose (fun (_, g) -> if g.Overtime = WentToOvertime then Some g else None)
    let upsets =
        finals
        |> List.choose (fun (_, g) ->
            match gameState g, g.ClosingOdds with
            | Final(h, a, _), Decoded o ->
                match o.MoneylineHome, o.MoneylineAway with
                | Some mlH, Some mlA ->
                    if h > a && mlH > 0 && mlA < 0 then Some(g, sprintf "%s +%d" g.Home mlH)
                    elif a > h && mlA > 0 && mlH < 0 then Some(g, sprintf "%s +%d" g.Away mlA)
                    else None
                | _ -> None
            | _ -> None)
    let topDrama =
        finals
        |> List.choose (fun (zone, g) ->
            match g.DramaPeak with
            | Some(Scored peak) -> Some(g, formatDramaPeak zone peak)
            | _ -> None)
        |> List.sortByDescending (fun (_, p) -> match System.Double.TryParse p with true, v -> v | _ -> 0.0)
        |> List.truncate 3
    { FinalsCount = List.length finals
      OvertimeGames = ot
      ClosingUpsets = upsets
      TopDrama = topDrama }

/// Render the Morning After Amnesty Digest inside `#panel-desk-note` when there is at least 1 final game.
let appendMorningAfter (mount: HTMLElement) (games: Game list) =
    let summary = morningAfterSummary games
    if summary.FinalsCount > 0 then
        mount.removeAttribute "data-collapse"
        let det = el "details" "morning-after" ""
        det.appendChild (el "summary" "desk-note__sport-summary" (sprintf "Morning After Digest · %d final(s) · %d OT · %d closing upset(s)" summary.FinalsCount (List.length summary.OvertimeGames) (List.length summary.ClosingUpsets))) |> ignore
        let body = el "div" "morning-after__body" ""
        if not summary.OvertimeGames.IsEmpty then
            let row = el "div" "morning-after__row" ""
            row.appendChild (el "strong" "" "Overtime: ") |> ignore
            for g in summary.OvertimeGames do
                row.appendChild (gameJumpLink g.Id (matchupText g.Sport g.Home g.Away)) |> ignore
                row.appendChild (el "span" "" "  ") |> ignore
            body.appendChild row |> ignore
        if not summary.ClosingUpsets.IsEmpty then
            let row = el "div" "morning-after__row" ""
            row.appendChild (el "strong" "" "Closing-line upsets: ") |> ignore
            for (g, tag) in summary.ClosingUpsets |> List.truncate 6 do
                row.appendChild (gameJumpLink g.Id (sprintf "%s (%s)" (matchupText g.Sport g.Home g.Away) tag)) |> ignore
                row.appendChild (el "span" "" "  ") |> ignore
            body.appendChild row |> ignore
        if not summary.TopDrama.IsEmpty then
            let row = el "div" "morning-after__row" ""
            row.appendChild (el "strong" "" "Top post-game drama: ") |> ignore
            for (g, pk) in summary.TopDrama do
                row.appendChild (gameJumpLink g.Id (sprintf "%s (peak %s)" (matchupText g.Sport g.Home g.Away) pk)) |> ignore
                row.appendChild (el "span" "" "  ") |> ignore
            body.appendChild row |> ignore
        det.appendChild body |> ignore
        mount.appendChild det |> ignore

[<Fable.Core.Emit("Number(new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York', hour: '2-digit', hour12: false }).format(new Date($0)))")>]
let private etHourAt (epochMs: float) : int = Fable.Core.Util.jsNative

/// Renders The Skim and (after 19:00 ET) the ADR-002-clean Stay Up signal inside `#panel-desk-note`. Idempotent: an existing `.editorial-strip` is replaced in place.
let appendEditorialSignals (mount: HTMLElement) (games: Game list) (snaps: Attention.LiveSnapshot list) =
    if not (List.isEmpty games) then
        mount.removeAttribute "data-collapse"
        let liveCount =
            snaps
            |> List.filter (fun s -> match s.State with InProgress _ -> true | _ -> false)
            |> List.length
        let skim = Editorial.buildSkim games liveCount
        let box = el "div" "editorial-strip" ""
        box.setAttribute ("data-testid", "editorial-skim")
        let skimRow = el "div" "editorial-skim" ""
        skimRow.appendChild (el "span" "editorial-skim__label" "The Skim") |> ignore
        skimRow.appendChild (el "span" "editorial-skim__text" skim.Text) |> ignore
        box.appendChild skimRow |> ignore

        let nowUtc = System.DateTimeOffset.UtcNow
        let hr = etHourAt (float (nowUtc.ToUnixTimeMilliseconds()))
        match Editorial.buildStayUpSignal nowUtc hr snaps with
        | Some su ->
            let suRow = el "div" "editorial-stayup" ""
            suRow.setAttribute ("data-testid", "stay-up-signal")
            let badge = el "span" (sprintf "editorial-stayup__badge editorial-stayup__badge--%s" (su.VerdictLabel.ToLowerInvariant())) (sprintf "Stay up: %s" su.VerdictLabel)
            suRow.appendChild badge |> ignore
            suRow.appendChild (el "span" "editorial-stayup__reason" su.Reason) |> ignore
            box.appendChild suRow |> ignore
        | None -> ()

        // Called again on every live tick (Program.fs drives it from an effect, as it does the ambient rail), so the strip is REPLACED where it stands, not stacked:
        // the Stay Up verdict here and the one in the rail come from the same snapshots and must not drift apart.
        match mount.querySelector ".editorial-strip" with
        | null -> mount.appendChild box |> ignore
        | old -> mount.replaceChild (box, old) |> ignore
