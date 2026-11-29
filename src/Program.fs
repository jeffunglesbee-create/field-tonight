module Program

// field-tonight's entry point: ONE page, not a tab strip. Assembled from field-laboratory's `Program.fs` on 2026-11-27 and changed where a
// public page must differ (each change is named where it is made):
//   - no tab machinery, and none of the laboratory's diagnostic surfaces (Metrics, Verify, Briefs, Lineups panel);
//   - NO FALLBACK SLATE. The laboratory serves a committed capture, labelled, when the relay is unreachable. Owner rule "no fallbacks, only
//     fixes", and a public page must not show May's slate when today's did not load: a failed fetch is a named failure and nothing replaces it;
//   - the draw section exists only for `?draw=<tournament id>` (the Live now line links the tournaments with a match in play). The laboratory's
//     default was a committed capture of a finished tournament, which is not what a visitor to tonight's page wants.

open Browser
open Fable.Core.JsInterop
open Fetch
open Thoth.Json
open Desk
open Units

let private RELAY_DATE = "https://field-relay-nba.jeffunglesbee.workers.dev/context/date/"

/// Field's Pick lives on a different route from the slate: the analytics
/// newspaper bundle, whose `pick` field the relay side shipped on 2026-07-07.
/// Fetched separately and allowed to fail on its own.
let private RELAY_PICK = "https://field-relay-nba.jeffunglesbee.workers.dev/analytics/newspaper/"

/// The EPL table the model reads. The relay's ESPN standings route, probed
/// 2026-11-08: `access-control-allow-origin: *`, cached 15 minutes at the edge,
/// 20 entries. Read by the page directly — no hop, no relay change — and asked
/// for once per slate that has an EPL card on it.
let private RELAY_STANDINGS = "https://field-relay-nba.jeffunglesbee.workers.dev/espn-standings/soccer/eng.1/standings"

/// Reads a query parameter, or None, using Desk's pure exact-key parser.
let private queryParam (name: string) =
    Desk.queryParamFrom window.location.search name

/// The date being viewed. `?date=YYYY-MM-DD` makes any day linkable and
/// reloadable; the FIELD-zone day otherwise.
///
/// Said "today in UTC" until 2026-10-16, which was wrong twice over: this line
/// has called `fieldToday ()` (ET) since `FieldDay` replaced `todayUtc()`, and
/// the relay it claimed to match does not key in UTC either. A comment naming
/// the exact zone the code below had stopped using survived because nothing
/// reads a comment. Checked against the relay's own data, not its source: of
/// 847 archive rows whose UTC and ET days differ, all 847 carry the ET day
/// (measured 2026-10-20). Until 2026-10-19, 13 CFL rows carried the UTC day,
/// from a writer since fixed.
let private viewedDate () =
    queryParam "date" |> Option.defaultValue (Desk.fieldDayIso (Desk.fieldToday ()))

/// Shifts a YYYY-MM-DD string by whole days.
///
/// Built from the three integer parts rather than parsed, which sidesteps
/// timezone interpretation entirely: a bare `DateTime.Parse` of a date-only
/// string is read in the viewer's LOCAL zone, so stepping a day for anyone west
/// of Greenwich could land on the wrong date. Same class of bug this repo
/// already hit on the seconds-less timestamps. Whole-day arithmetic on a
/// zoneless DateTime cannot drift.
let private shiftDate (iso: string) (days: int) =
    match iso.Split('-') with
    | [| y; m; d |] ->
        match System.Int32.TryParse y, System.Int32.TryParse m, System.Int32.TryParse d with
        | (true, yy), (true, mm), (true, dd) ->
            let shifted = System.DateTime(yy, mm, dd).AddDays(float days)
            sprintf "%04d-%02d-%02d" shifted.Year shifted.Month shifted.Day
        | _ -> iso
    | _ -> iso

/// Which payload to render. The viewed date's live slate by default;
/// `?data=<name>` pins to a committed capture in data/, which is what the
/// render checks use so their assertions stay deterministic.
let private dataUrl () =
    match queryParam "data" with
    | Some name -> sprintf "./data/%s.json" name
    | None -> RELAY_DATE + viewedDate ()

/// Where the table comes from. A page pinned to `?data=` renders a committed
/// capture and must not reach the network — that is what keeps every render
/// check free of a third-party request — so it reads the committed table, taken
/// through the route above (`data/PROVENANCE.md` records when). A live page reads
/// the relay, and NEVER falls back to the committed table: a failed live request
/// is a named refusal on the card, not last week's standings under today's date.
let private standingsUrl () =
    match queryParam "data" with
    | Some _ -> "./data/standings-eng1-2026-11-08.json"
    | None -> RELAY_STANDINGS

/// The same `AbortSignal.timeout` the weather panel uses (WeatherView.fs `timeoutSignal`), kept private to each module.
[<Fable.Core.Emit("AbortSignal.timeout($0)")>]
let private timeoutSignal (ms: int) : AbortSignal = Fable.Core.Util.jsNative

[<Fable.Core.Emit("new AbortController()")>]
let private newAbortController () : obj = Fable.Core.Util.jsNative

[<Fable.Core.Emit("$0.abort()")>]
let private abortController (ctrl: obj) : unit = Fable.Core.Util.jsNative

[<Fable.Core.Emit("AbortSignal.any([$0.signal, AbortSignal.timeout($1)])")>]
let private combinedSignal (ctrl: obj) (ms: int) : AbortSignal = Fable.Core.Util.jsNative

let private FETCH_TIMEOUT_MS = 15000

/// Fetches text with both a navigation AbortController and a hard deadline so a
/// superseded date click or stalled upstream connection cannot hang or overwrite the page.
let private tryFetchTextControlled (ctrl: obj) (ms: int) (url: string) =
    promise {
        try
            let! res = fetch url [ Signal(combinedSignal ctrl ms) ]
            let! body = res.text ()
            return Ok body
        with e ->
            return Error e.Message
    }

/// `tryFetchText` with a deadline: a request that has not answered in `ms` is an `Error` ("signal timed out"), not a promise that
/// stays open for the life of the page. The live poll holds a key while its request is in flight, so without this one stalled
/// connection would stop that key being asked for good (review 2026-11-11, poll S4 and S18).
/// `fetch` is Fable.Fetch's CHECKED one: it rejects a non-2xx response itself, with a message that carries the status ("503 Service Unavailable for URL ..."), so a
/// refused answer ends up in the `with` below and there is no status branch to write. (An `if res.Ok ... else Error "HTTP %d"` here could never run: fix-review 2026-11-11,
/// poll F2 and card F15. `WeatherView.fs` records the same trap and uses `fetchUnsafe`, whose branch is live.)
let private tryFetchTextWithin (ms: int) (url: string) =
    promise {
        try
            let! res = fetch url [ Signal(timeoutSignal ms) ]
            let! body = res.text ()
            return Ok body
        with e ->
            return Error e.Message
    }

let mutable private navGen = 0
let mutable private activeController : obj option = None

/// Disposal handle for the currently-rendered slate's Solid root. Date
/// navigation re-renders into the same mount, so each pass must dispose the
/// previous one or every day viewed leaves a live set of effects behind.
/// The slate's venue names, recorded at render time and read when the Weather
/// tab is first opened. Weather is the only surface with its own network call,
/// so it is the only one that earns a lazy load.
let mutable private weatherVenues : string list = []
let mutable private weatherLoaded = false

/// Fetch the weather once for the current navigation generation.
let private loadWeatherOnce (gen: int) =
    if not weatherLoaded then
        weatherLoaded <- true
        match document.getElementById "panel-weather" with
        | null -> ()
        | mount ->
            // A pinned page marked this section "not fetched" for the one-page view; opening it fetches, so the mark goes.
            mount.removeAttribute "data-collapse"
            WeatherView.renderIdle mount
            WeatherView.fetchSlate weatherVenues
            |> Promise.iter (fun (outcome, unlocated) ->
                if gen = navGen then
                    WeatherView.render mount outcome unlocated
                    // The same readings, affixed to the scoreboard cards. One fetch
                    // serves both surfaces; the panel explains, the chip glances.
                    WeatherView.fillCards outcome)
            |> ignore

/// The relay's draw route. THE PARAMETER IS `tournament`, NOT `tournament_id`: measured on the relay side 2026-09-06 with a control, `tournament`
/// filters (400 rows, one tournament) while `tournament_id` and `tournament_ids` are ACCEPTED, silently dropped, and return 366 rows from every
/// tournament at once. Written here because a draw built on the dropped spelling looks like a draw. Season is optional here and load-bearing at
/// the other end: a BSD tournament id is a SERIES, so an unscoped id joins every year at once, and the relay handles that.
let private RELAY_DRAW = "https://field-relay-nba.jeffunglesbee.workers.dev/bsd/tennis/draw"

/// What each BSD live feed last said, by source. Written by the poll (the region below), read by the Live now line and by the draw panel.
let mutable private liveSourceStates : Map<LiveSources.Source, LiveSources.FeedState> = Map.empty

/// The tournament id `?draw=<id>` asks for, when it is a whole number. The id comes from the URL and is not read off the draw's payload.
let private drawTournamentId () : int option =
    match queryParam "draw" with
    | Some text ->
        match System.Int32.TryParse text with
        | true, n -> Some n
        | _ -> None
    | None -> None

/// Tell the draw panel whether its tournament has a match in play (Task 6c). Only for `?draw=<id>`: the panel's DEFAULT is a committed capture of a finished
/// tournament and has no live question to answer. A feed not yet heard from, or a page pinned to a capture, is UNKNOWN with that reason, never "not live".
let private applyDrawLiveness () =
    match drawTournamentId (), document.getElementById "panel-draw" with
    | Some tid, mount when not (isNull mount) ->
        let liveness =
            match Map.tryFind LiveSources.BsdTennis liveSourceStates with
            | Some state -> LiveSources.drawLiveness tid state
            | None ->
                if (queryParam "data").IsSome then LiveSources.DrawUnknown "this page is pinned to a capture and does not read the live feed"
                else LiveSources.DrawUnknown "the tennis feed has not answered yet"
        let word, text = LiveSources.drawLivenessLine liveness
        DrawView.setLiveness mount word text
    | _ -> ()

/// `?draw=<id>[&season=<YYYY>]`. There is no default draw.
let private drawUrl (tid: int) =
    match queryParam "season" with
    | Some year -> sprintf "%s?tournament=%d&season=%s" RELAY_DRAW tid year
    | None -> sprintf "%s?tournament=%d" RELAY_DRAW tid

let mutable private loadedDrawKey : string option = None

/// Sync #panel-draw with the current URL's `?draw=` parameter. Opens and fetches when asked,
/// closes and hides when absent (including on `popstate` Back/Forward). A pinned capture never fetches.
let private syncDraw () =
    match drawTournamentId (), document.getElementById "panel-draw" with
    | Some tid, mount when not (isNull mount) && (queryParam "data").IsNone ->
        let url = drawUrl tid
        mount.removeAttribute "hidden"
        if loadedDrawKey <> Some url then
            loadedDrawKey <- Some url
            DrawView.load mount url
            |> Promise.iter (fun () ->
                if drawTournamentId () = Some tid then applyDrawLiveness ())
    | _, mount when not (isNull mount) ->
        loadedDrawKey <- None
        mount.setAttribute ("hidden", "")
        mount.removeAttribute "data-collapse"
        mount.removeAttribute "data-live"
        mount.removeAttribute "data-finished"
        mount.innerHTML <- ""
    | _ -> ()

/// Open a live tournament draw in place without reloading the slate, preserving `?date=` and other query params.
let private openDraw (tid: int) =
    let query = Desk.withQueryParam window.location.search "draw" (string tid)
    window.history.pushState (null, "", window.location.pathname + query)
    syncDraw ()
    match document.getElementById "panel-draw" with
    | null -> ()
    | mount -> mount.scrollIntoView ()

/// Close the active draw panel and remove `?draw=` / `?season=` from the URL without reloading the slate.
let private closeDraw () =
    let query =
        Desk.withoutQueryParam window.location.search "draw"
        |> fun s -> Desk.withoutQueryParam s "season"
    window.history.pushState (null, "", window.location.pathname + query)
    syncDraw ()

// ── the `Live now` line ─────────────────────────────────────────────────
// What the page says about anything being in play, by SOURCE (docs/CC-CMD-2026-11-26-single-page-composition.md, Task 6b). A count of the
// scoreboard cards whose reading is live, and each BSD live feed's own state. Nothing here fetches; the poll below fills `liveSourceStates`.
let private liveNowText (cardsLive: int) (states: Map<LiveSources.Source, LiveSources.FeedState>) : string =
    let part (source: LiveSources.Source) =
        match Map.tryFind source states with
        | None -> sprintf "%s: not read yet" (LiveSources.sourceName source)
        | Some state -> LiveSources.feedText source state
    "Live now — " + String.concat " · " [ sprintf "scoreboard cards: %d live" cardsLive; part LiveSources.BsdTennis; part LiveSources.BsdSoccer ]

/// Write the line, only when it changed: the element is a polite live region, and re-writing the same words every minute would be announced every minute.
let private showLiveNow (text: string) (kind: string) =
    match document.getElementById "live-now" with
    | null -> ()
    | el ->
        if el.textContent <> text then el.textContent <- text
        el.setAttribute ("data-kind", kind)

/// The tennis tournaments with a match in play, as links to their own draw, under the Live now line. Rewritten only when the set changed: a link being
/// read or focused is not replaced every minute. Names come from the vendor feed and are set as text, never as markup.
let private showLiveDraws () =
    match document.getElementById "live-now-draws" with
    | null -> ()
    | host ->
        let tournaments =
            match Map.tryFind LiveSources.BsdTennis liveSourceStates with
            | Some state -> LiveSources.liveTournaments state
            | None -> []
        let key = tournaments |> List.map (fun (tid, _, n) -> sprintf "%d:%d" tid n) |> String.concat ","
        if host.getAttribute "data-key" <> key then
            host.setAttribute ("data-key", key)
            host.innerHTML <- ""
            if not tournaments.IsEmpty then
                let label = document.createElement "span"
                label.textContent <- "Live tennis draws: "
                host.appendChild label |> ignore
                for (tid, name, n) in tournaments do
                    let link = document.createElement "a"
                    link.setAttribute ("href", sprintf "%s?draw=%d" window.location.pathname tid)
                    link.textContent <- sprintf "%s (%d live)" name n
                    link.addEventListener ("click", fun ev ->
                        let modified =
                            (unbox<bool> ev?metaKey) || (unbox<bool> ev?ctrlKey) || (unbox<bool> ev?shiftKey) || (unbox<bool> ev?altKey)
                        if not modified then
                            ev.preventDefault ()
                            openDraw tid)
                    host.appendChild link |> ignore

/// Expandable `<details>` drawer under `#live-now` listing the already-decoded live BSD
/// tennis & soccer items, plus `LiveItem.LastUpdated` freshness. Rewritten only when `data-key`
/// changes so an open drawer is not disturbed every 60s.
let private showLiveDrawer () =
    let nowUtc = System.DateTimeOffset.UtcNow
    match document.getElementById "live-now-freshness" with
    | null -> ()
    | el ->
        match LiveSources.freshnessNote nowUtc liveSourceStates with
        | None ->
            el.textContent <- ""
            el.removeAttribute "data-stale"
        | Some note ->
            el.textContent <- note
            el.setAttribute ("data-stale", if note.Contains "stale" then "true" else "false")

    match document.getElementById "live-now-drawer", document.getElementById "live-now-drawer-summary", document.getElementById "live-now-drawer-list" with
    | drawer, summary, list when not (isNull drawer) && not (isNull summary) && not (isNull list) ->
        let items =
            [ LiveSources.BsdTennis; LiveSources.BsdSoccer ]
            |> List.collect (fun src ->
                match Map.tryFind src liveSourceStates with
                | Some st -> LiveSources.liveItems st
                | None -> [])
        if items.IsEmpty then
            drawer.setAttribute ("hidden", "")
            drawer.setAttribute ("data-key", "")
        else
            drawer.removeAttribute "hidden"
            let key = items |> List.map (fun i -> sprintf "%s:%d:%s" (LiveSources.sourceName i.Source) i.Id (defaultArg i.LastUpdated "")) |> String.concat "|"
            if drawer.getAttribute "data-key" <> key then
                drawer.setAttribute ("data-key", key)
                summary.textContent <- sprintf "Live feed details (%d live)" (List.length items)
                list.innerHTML <- ""
                for item in items do
                    let li = document.createElement "li"
                    li.className <- "live-drawer__item"
                    li.textContent <- sprintf "[%s] %s" (LiveSources.sourceName item.Source) (LiveSources.itemLine item)
                    list.appendChild li |> ignore
    | _ -> ()

/// Render Tonight's Desk Note (slate / night_owl / bracket_delta briefs) above the scoreboard,
/// collapsing via `data-collapse` when the payload carries none.
let private renderDeskNote (briefs: Brief list) =
    match document.getElementById "panel-desk-note" with
    | null -> ()
    | mount ->
        mount.innerHTML <- ""
        let notes = Scoreboard.slateBriefs briefs
        if notes.IsEmpty then
            mount.setAttribute ("data-collapse", "no slate brief in this payload")
        else
            mount.removeAttribute "data-collapse"
            let h = document.createElement "h2"
            h.className <- "desk-note__title"
            h.textContent <- "Tonight's Desk Note"
            mount.appendChild h |> ignore
            for b in notes do
                let wrap = document.createElement "div"
                wrap.className <- "desk-note__item"
                match b.BriefType with
                | Some t when not (System.String.IsNullOrWhiteSpace t) ->
                    let kind = document.createElement "div"
                    kind.className <- "desk-note__kind"
                    kind.textContent <- t.Trim()
                    wrap.appendChild kind |> ignore
                | _ -> ()
                let p = document.createElement "p"
                p.className <- "desk-note__text"
                p.textContent <- (defaultArg b.Text "").Trim()
                wrap.appendChild p |> ignore
                mount.appendChild wrap |> ignore

/// Render `briefs: X / Y games` so brief coverage is always visible.
let private renderBriefCoverage (games: Game list) (briefs: Brief list) =
    match document.getElementById "brief-coverage" with
    | null -> ()
    | el ->
        let briefed, total = Scoreboard.briefCoverage games briefs
        el.textContent <- sprintf "briefs: %d / %d games" briefed total

let mutable private triggerLiveTick : (unit -> unit) option = None
let mutable private onLivePanelsSync : (unit -> unit) option = None
let mutable private currentSchedule : Schedule.ScheduledGame list = []

let private setRefreshButtonVisible (visible: bool) =
    match document.getElementById "live-now-refresh" with
    | null -> ()
    | btn ->
        if visible then btn.removeAttribute "hidden"
        else btn.setAttribute ("hidden", "")

let private wireLiveRefresh () =
    match document.getElementById "live-now-refresh" with
    | null -> ()
    | btn ->
        btn.addEventListener ("click", fun _ ->
            match triggerLiveTick with
            | Some fn -> fn ()
            | None -> ())

// ── live score poll: begin ──────────────────────────────────────────────
// docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 6. THE LABORATORY'S ONLY TIMER, and it is here on the owner's ruling of
// 2026-11-11 ("Auto-poll while a match is live"). Its conditions are NAMED, not implied, and `scripts/check-live-score-poll.mjs`
// reads this region by its markers and fails if one is not what is written here:
//   - ONE `setInterval`, every `LiveScore.LivePollMs` (60 s);
//   - a request only while the tab is visible, and only for a sport key that has a card inside its live window
//     (`LiveScore.liveKeysAt`: kickoff to three hours after it), at most ONE request per key per tick, and none while the previous
//     request for that key is still in flight (a request unanswered after `LiveScore.LivePollTimeoutMs`, one and a half periods, is an
//     `Error`, so its key is freed and the card names the failure);
//   - AMENDED BY THE OWNER, 2026-11-26 ("we should always know when anything is live"; docs/CC-CMD-2026-11-26-single-page-composition.md,
//     Task 6b): the same tick also asks the two BSD live feeds (`bsdFeeds`: every live tennis match, every live soccer game in any league,
//     including games that are on no card), through the SAME one fetch and the SAME in-flight guard. So the timer no longer stops when no card has
//     a window: it runs while the page is unpinned, and it stops when the slate is re-rendered (`disposePrevious`). A hidden tab asks nothing.
//     The answers are the `Live now` line (`showLiveNow`), by source: an unreadable feed is said to be unknown, never zero;
//   - none at all on a page pinned to a capture (`?data=`), which must not reach the network;
//   - no socket, no event source, no visibility listener: a tab that becomes visible waits for the next tick.
// What it asks is the relay's pull route (ADR-002 Rule A: a reader's page asks; nothing is pushed). What it does with the answer is
// `CardHandle.SetReading`; a failed or unreadable answer is said on the card ("live score unavailable", the reason as `data-why`), never a silent blank.
let private RELAY_BASE = "https://field-relay-nba.jeffunglesbee.workers.dev"

let mutable private livePollTimer : float option = None

/// The two BSD live feeds the tick asks besides the cards' sport keys. The key is the in-flight key and cannot be a `/v2/games` sport key (it has a colon).
let private bsdFeeds : (string * LiveSources.Source * string) list =
    [ ("bsd:tennis", LiveSources.BsdTennis, "/bsd/tennis/matches/live")
      ("bsd:soccer", LiveSources.BsdSoccer, "/bsd/events/live") ]

let private stopLivePoll () =
    triggerLiveTick <- None
    setRefreshButtonVisible false
    match livePollTimer with
    | Some id ->
        window.clearInterval id
        livePollTimer <- None
    | None -> ()

let private startLivePoll (handles: ResizeArray<Scoreboard.CardHandle>) (etDay: string) =
    stopLivePoll ()
    let inFlight = System.Collections.Generic.HashSet<string>()
    // The cards still worth asking about: one the feed has said is over is not (`LiveScore.isSettled`), so a slate whose live games have all finished stops its timer without waiting for the archive.
    let games () = handles |> Seq.filter (fun h -> not (h.IsSettled())) |> Seq.map (fun h -> h.Game) |> List.ofSeq

    let refreshLiveNow () =
        let cardsLive = handles |> Seq.filter (fun h -> h.IsLive ()) |> Seq.length
        showLiveNow (liveNowText cardsLive liveSourceStates) "polled"
        showLiveDraws ()
        showLiveDrawer ()
        applyDrawLiveness ()
        match onLivePanelsSync with
        | Some sync -> sync ()
        | None -> ()

    let tick () =
        let now = System.DateTimeOffset.UtcNow
        // A card whose window has ended is no longer asked about and no longer told anything, so a live answer it holds is the last one it will hear: say so (CC-CMD Open question 1).
        // Outside the visibility test on purpose: a hidden tab's timer still runs and the card must not come back to a frozen clock. Pull only: this reads the clock the tick already reads.
        for h in handles do
            if LiveScore.windowEndedAt now h.Game then h.MarkStopped()
        if (string document?visibilityState) = "visible" then
            // The cards' sport keys that have a card in their window, then the two BSD live feeds: ONE list, ONE fetch below, ONE in-flight guard.
            let requests =
                [ for key in LiveScore.liveKeysAt now (games ()) -> (key, RELAY_BASE + LiveFeed.feedPath key etDay)
                  for (key, _, path) in bsdFeeds -> (key, RELAY_BASE + path) ]
            for (key, url) in requests do
                if inFlight.Add key then
                    tryFetchTextWithin LiveScore.LivePollTimeoutMs url
                    |> Promise.iter (fun result ->
                        inFlight.Remove key |> ignore
                        // Told at the instant the answer ARRIVES, not the instant the request left: a card whose window ended while the request was in flight has been marked stopped (above) and must not be told. A card the feed has finished is not told either: an answer for another game of the key (or a failed poll) must not
                        // rewrite a final score that `isSettled` stopped asking about.
                        let arrived = System.DateTimeOffset.UtcNow
                        match bsdFeeds |> List.tryFind (fun (k, _, _) -> k = key) with
                        | Some (_, source, _) ->
                            let state =
                                match result with
                                | Error why -> LiveSources.Unavailable(sprintf "the feed did not answer: %s" why)
                                | Ok body ->
                                    match source with
                                    | LiveSources.BsdTennis -> LiveSources.stateOf (LiveSources.decodeTennis body)
                                    | LiveSources.BsdSoccer -> LiveSources.stateOf (LiveSources.decodeSoccer body)
                            liveSourceStates <- Map.add source state liveSourceStates
                            refreshLiveNow ()
                        | None ->
                            let cards =
                                handles
                                |> Seq.filter (fun h -> not (h.IsSettled()) && LiveScore.answersTo key arrived h.Game)
                                |> List.ofSeq
                            match result with
                            | Error why ->
                                for h in cards do
                                    h.SetReading(LiveScore.LiveUnavailable(sprintf "the feed did not answer: %s" why))
                            | Ok body ->
                                match LiveFeed.decodeFeed body with
                                | Error why ->
                                    for h in cards do
                                        h.SetReading(LiveScore.LiveUnavailable("unreadable — " + why))
                                | Ok feed ->
                                    for h in cards do
                                        h.SetReading(LiveFeed.readingFor feed h.Game)
                            refreshLiveNow ())

    triggerLiveTick <- Some tick
    setRefreshButtonVisible true
    tick ()
    livePollTimer <- Some(window.setInterval ((fun () -> tick ()), LiveScore.LivePollMs))
// ── live score poll: end ────────────────────────────────────────────────

let mutable private disposeRoot : (unit -> unit) option = None

let private disposePrevious () =
    stopLivePoll ()
    match disposeRoot with
    | Some dispose ->
        dispose ()
        disposeRoot <- None
    | None -> ()

/// Write a status line AND say which kind it is.
///
/// THE STATE IS ALWAYS SET, NEVER ONLY ON FAILURE. A line that reaches `ok`
/// after a failure has to LOSE the failed marker, or the first error of a
/// session paints that line red for the rest of it — a stale status dressed as
/// a live one, which is the failure mode this whole page exists to catch.
///
/// `warn` is not decoration either. The fallback path currently folds "live
/// slate unreachable, showing committed capture" into the middle of an
/// otherwise successful sentence, at the same weight as the game count. That is
/// a page serving yesterday's data while looking like it is serving today's.
let private reportAs (state: string) (id: string) (text: string) =
    match document.getElementById id with
    | null -> ()
    | node ->
        node.textContent <- text
        node.setAttribute ("data-state", state)

let private report (id: string) (text: string) = reportAs "ok" id text
let private reportWarn (id: string) (text: string) = reportAs "warn" id text
let private reportFailed (id: string) (text: string) = reportAs "failed" id text

/// Test affordance, wired only when `?simulate=1` is present.
///
/// The reactive path went unverified until it was probed by hand, and that is
/// exactly how the stale-status bug survived a passing 6/6 render check: the
/// check only ever saw the initial paint. Driving a real state transition needs
/// a way in from outside the page, so the setters are exposed deliberately —
/// behind a flag, never in a normal load.
let private exposeForTesting (handles: ResizeArray<Scoreboard.CardHandle>) =
    let named name =
        match name with
        | "scheduled" -> Scheduled
        | "inprogress" -> InProgress(1, 2)
        | "final" -> Final(7, 4, true)
        | _ -> Scheduled

    // System.Func, NOT a tupled lambda. Fable compiles `fun (a, b) -> ...` to a
    // function taking ONE tuple array, so window.__labSetState(0, 'final') would
    // arrive as tupledArg = 0 with tupledArg[1] undefined — silently selecting
    // the fallback case instead of the one asked for. Verified in the emitted
    // JS; System.Func emits a genuine two-parameter function.
    window?__labSetState <- System.Func<int, string, unit>(fun index name ->
        if index >= 0 && index < handles.Count then
            handles.[index].SetState (named name)
            onLivePanelsSync |> Option.iter (fun f -> f ()))

    // The same affordance for the live feed's reading (docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 6): a render check
    // drives a card through `SetReading` without a feed. System.Func for the reason above. `kind` is live, halftime, fulltime,
    // unavailable, or anything else for no reading; `clock` is the feed's text, empty for none.
    window?__labSetReading <- System.Func<int, string, int, int, string, unit>(fun index kind home away clock ->
        let reading =
            match kind with
            | "live" -> LiveScore.LiveNow(home, away, (if clock = "" then None else Some clock))
            | "halftime" -> LiveScore.HalfTime(home, away)
            | "fulltime" -> LiveScore.FullTime(home, away)
            | "unavailable" -> LiveScore.LiveUnavailable "test"
            | _ -> LiveScore.NoReading
        if index >= 0 && index < handles.Count then
            handles.[index].SetReading reading
            onLivePanelsSync |> Option.iter (fun f -> f ()))

/// The tab title says which day and which surface.
///
/// It never changed. Every open tab read "FIELD Laboratory — desk scoreboard",
/// so three days of this page side by side were indistinguishable in the tab
/// strip — and comparing days across tabs is the thing this page is for.
///
/// The surface name is read from the selected button rather than mapped from
/// the slug, so the tab strip stays the single place a surface is named.
let private syncTitle () =
    let where =
        if (queryParam "data").IsSome then "committed capture" else viewedDate ()
    document.title <- sprintf "%s — FIELD Tonight" where

let private syncDatePicker (iso: string) =
    match document.getElementById "date-picker" with
    | null -> ()
    | el -> el?value <- iso

/// Clear all rendered slate mounts and stop any running poll when a date fetch or decode fails,
/// so a failed date navigation never leaves the previous day's cards or poll alive underneath.
let private clearSlateOnFailure () =
    disposePrevious ()
    onLivePanelsSync <- None
    for id in [ "desk"; "jump-bar"; "sb-controls"; "panel-desk-note"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-pickem"; "panel-stats"; "panel-weather" ] do
        match document.getElementById id with
        | null -> ()
        | el ->
            el.removeAttribute "data-collapse"
            el.innerHTML <- ""
    for id in [ "schedule"; "brief-coverage" ] do
        match document.getElementById id with
        | null -> ()
        | el -> el.textContent <- ""

let private start () =
    promise {
        navGen <- navGen + 1
        let gen = navGen
        match activeController with
        | Some prev -> abortController prev
        | None -> ()
        let ctrl = newAbortController ()
        activeController <- Some ctrl

        if (queryParam "data").IsNone then
            syncDatePicker (viewedDate ())

        let primaryUrl = dataUrl ()
        let! primary = tryFetchTextControlled ctrl FETCH_TIMEOUT_MS primaryUrl
        if gen <> navGen then return ()
        else

        // NO FALLBACK (owner rule: no fallbacks, only fixes). The laboratory fell back to a committed capture here, labelled; this page names
        // the failure and shows nothing in its place.
        match primary with
        | Error err ->
            clearSlateOnFailure ()
            if (queryParam "data").IsNone then
                report "viewed-date" (viewedDate ())
                match document.getElementById "viewed-date" with
                | null -> ()
                | node -> node.setAttribute ("datetime", viewedDate ())
            syncTitle ()
            reportFailed "decode-status" (sprintf "FETCH FAILED: the slate did not load (%s). Nothing is shown in its place." err)
            syncDraw ()
        | Ok body ->

        match decodePayload body with
        | Error err ->
            clearSlateOnFailure ()
            if (queryParam "data").IsNone then
                report "viewed-date" (viewedDate ())
            syncTitle ()
            reportFailed "decode-status" (sprintf "DECODE FAILED: %s" err)
            syncDraw ()
        | Ok payload ->
            // One match under two ids is one card. The archive holds some matches twice, a row with an ESPN event id and a stub in the provider's own
            // scheme with no start time and no score (Desk.withoutShadowedRows, owner ruling 2026-11-22: CC-CMD-2026-11-11-soccer-live-scores, Open
            // question 3). The stub is dropped HERE, once, so the cards, the picks, the stats, the briefs and the poll all see the same slate, and the
            // count below is of the rows drawn, which is what every check compares to the cards.
            let games, notDrawnAsTwins =
                Desk.withoutShadowedRows
                    (match payload.Briefs with
                     | Present rows -> rows
                     | Absent | EmptyOrFailed -> [])
                    (payload.Regular @ payload.Postseason)

            // The unnamed count is APPENDED, never folded into the game count.
            // `decoded N` is what every check parses, and a payload where one
            // row could not be drawn must still report the number that were —
            // otherwise the fix for a blank page becomes a wrong number, which
            // is harder to notice than the blank page was.
            let unnamed =
                if payload.Unnamed = 0 then ""
                else sprintf " · %d row(s) not drawn — sides not named" payload.Unnamed

            // The same rule for the second count: appended, never folded in. A stub is not an error, so it is said in its own words.
            let twinsNote =
                match List.length notDrawnAsTwins with
                | 0 -> ""
                | n -> sprintf " · %d row(s) not drawn — the same match is drawn from its ESPN id" n

            // `note` is non-empty ONLY on the fallback path, where the live
            // slate was unreachable and a committed capture is being served
            // instead. Same sentence, same game count, entirely different
            // claim about what the page is showing — so it gets its own state
            // rather than the same weight as a normal load.
            report
                "decode-status"
                (sprintf "decoded %d game(s) for %s%s%s" (List.length games) payload.Date unnamed twinsNote)
            if (queryParam "data").IsNone then
                report "viewed-date" (viewedDate ())
                // A live region announcing an unparseable string is half a fix.
                // `datetime` is what makes the visible text a DATE to anything
                // that is not a person reading pixels.
                match document.getElementById "viewed-date" with
                | null -> ()
                | node -> node.setAttribute ("datetime", viewedDate ())
            syncTitle ()

            match document.getElementById "desk" with
            | null -> ()
            | mount ->
                // Tear the previous slate down BEFORE building the next one.
                // Date navigation re-renders into the same mount, and leaving
                // the old cards in place is precisely the ambient-panel skeleton
                // failure: under fine-grained rendering nothing clears what the
                // reactive system does not explicitly own. Disposing the Solid
                // root first also stops the previous slate's effects, which
                // would otherwise accumulate one dead set per date viewed.
                disposePrevious ()
                mount.innerHTML <- ""

                // Briefs travel in the same payload the slate came from. A card
                // join needs the rows or nothing, and Absent / EmptyOrFailed both
                // mean "no brief to reveal here"; the Briefs tab collapses them
                // the same way, since at the tab level both read as "none".
                let briefs =
                    match payload.Briefs with
                    | Present rows -> rows
                    | Absent | EmptyOrFailed -> []

                // ── Standings request ───────────────────────────────────────────
                // docs/CC-CMD-2026-09-11-epl-forecaster-phase1.md. PULL ONLY
                // (ADR-002 Rule A): `scripts/check-forecast-pull-only.mjs` reads
                // this region by its markers and fails if a timer, a socket, a
                // listener, a second request or a push API appears in it.
                //
                // The standings, as ONE signal for the whole slate. Created here
                // rather than per card so thirty EPL cards are one request, and
                // outside the root because a signal owns no effect: the cards'
                // effects, made inside it, are what the root disposes.
                let table, setTable = Solid.createSignal CardForecast.Pending

                let cardHandles = ref (ResizeArray<Scoreboard.CardHandle>())

                Solid.createRoot (fun dispose ->
                    disposeRoot <- Some(fun () -> dispose.Invoke())
                    let handles = Scoreboard.renderSlate mount games briefs table
                    cardHandles.Value <- handles
                    if window.location.search.Contains "simulate=1" then
                        exposeForTesting handles)

                renderDeskNote briefs
                renderBriefCoverage games briefs
                match document.getElementById "jump-bar" with
                | null -> ()
                | jb -> Scoreboard.renderJumpBar jb games
                match document.getElementById "sb-controls" with
                | null -> ()
                | sb -> Scoreboard.renderControls sb mount cardHandles.Value briefs

                // Keep Pick'em and Stats aligned with live CardHandle readings while preserving
                // ADR-002 (EffectiveState folds live readings without ever promoting a game to Final).
                let liveStates () =
                    cardHandles.Value
                    |> Seq.map (fun h -> h.Game.Id, h.EffectiveState ())
                    |> Map.ofSeq
                let syncPickemAndStats () =
                    let st = liveStates ()
                    match document.getElementById "panel-pickem" with
                    | null -> ()
                    | pm -> PickemView.renderWithStates pm payload.Date games (PickemView.currentSport ()) st
                    match document.getElementById "panel-stats" with
                    | null -> ()
                    | sm -> StatsView.renderWithStates sm currentSchedule games st
                onLivePanelsSync <- Some syncPickemAndStats

                // The live score. A page pinned to a capture never polls: it must not reach the network.
                // The day asked is the day of the cards just drawn (`payload.Date`), not the URL's: `start()` has no generation guard, so two
                // overlapping navigations can render one day's slate under another's URL (review 2026-11-11, poll S5).
                if (queryParam "data").IsNone && payload.Date <> "" then startLivePoll cardHandles.Value payload.Date
                if (queryParam "data").IsSome then
                    setRefreshButtonVisible false
                    showLiveNow "Live now — not read on a pinned capture (a capture must not reach the network)" "pinned"

                // The model's forecast needs the table; nothing else on the page
                // does, so a slate with no EPL card spends no request. ONE request,
                // made now, answered once. No timer and no retry: a failure is
                // drawn on the card and the next date navigation asks again, which
                // is a reader's action and not a clock's (ADR-002 Rule A).
                if Desk.hasSport Sport.EPL games then
                    tryFetchTextControlled ctrl FETCH_TIMEOUT_MS (standingsUrl ())
                    |> Promise.iter (fun result ->
                        if gen = navGen then
                            match result with
                            | Error why -> setTable (CardForecast.Unavailable why)
                            | Ok body ->
                                match Standings.fromString body with
                                | Ok rows -> setTable (CardForecast.Loaded rows)
                                | Error why -> setTable (CardForecast.Unavailable("unreadable — " + why)))
                // ── end standings request ───────────────────────────────────────

            // Scout's Pick runs on the SAME payload the slate came from — its
            // gates read game fields, not a separate endpoint.
            match document.getElementById "panel-scout-pick" with
            | null -> ()
            | mount ->
                let seriesEntries =
                    match payload.Series with
                    | Present rows -> List.length rows
                    | Absent | EmptyOrFailed -> 0
                PickView.renderScoutPick mount games seriesEntries

            // Deep Cuts: the same payload, one Scout's choice per window of the day.
            match document.getElementById "panel-deep-cuts" with
            | null -> ()
            | mount ->
                let seriesEntries =
                    match payload.Series with
                    | Present rows -> List.length rows
                    | Absent | EmptyOrFailed -> 0
                PickView.renderDeepCuts mount payload.Date games seriesEntries

            // Field's Pick comes from a DIFFERENT route — the analytics
            // newspaper bundle, not /context/date — so it is fetched separately
            // and its failure must not take the slate down with it.
            match document.getElementById "panel-field-pick" with
            | null -> ()
            | mount ->
                let pickUrl =
                    match queryParam "data" with
                    | Some _ -> "./data/pick-2026-07-07.json"
                    | None -> RELAY_PICK + payload.Date
                tryFetchTextControlled ctrl FETCH_TIMEOUT_MS pickUrl
                |> Promise.iter (fun result ->
                    if gen = navGen then
                        PickView.renderFieldPick mount (Pick.resolveFetchOutcome result))

            // Pick'em runs on the same slate, and needs the date for storage
            // keying — the viewer's picks belong to the day they were made.
            match document.getElementById "panel-pickem" with
            | null -> ()
            | mount -> PickemView.render mount payload.Date games None

            // Weather. Its own fetch, to Open-Meteo directly — the relay's
            // /weather/today route 403s and is dead in production, so there is
            // nothing to hop through. Rendered when it resolves; the panel is
            // never left blank, because every SlateWeather case has a rendering
            // and the union has no fourth state to fall through.
            // Weather does NOT fetch here. It records the slate's venues and
            // waits for the tab to be opened.
            //
            // The first version fetched on every render. That put an
            // unconditional third-party request on page load, and every render
            // check in the repo failed on "no page or console errors" —
            // correctly, because a viewer who never opens this tab was being
            // charged 30-odd Open-Meteo requests on every date navigation.
            //
            // Playground runs its own 45s interval to prove two poll loops
            // coexist. That is a different goal; this one is the cheaper and
            // more honest behaviour, and it is why this is not a port.
            // Stats needs no fetch — every row it can fill comes from the slate
            // already decoded, and every row it cannot is named rather than
            // dropped. So it renders eagerly, unlike Weather.
            // Stats renders EAGERLY with an empty schedule, then again when the
            // schedule resolves. Not "wait for the fetch then render once": a
            // slow or dead third-party call would leave the panel blank, and a
            // blank panel is one of the three failure shapes this repo has
            // already shipped green.
            //
            // Every row that comes from the slate is there immediately; the two
            // that need the schedule appear when it lands, and never appear at
            // all if it does not. Absent, never invented.
            let renderStats (schedule: Schedule.ScheduledGame list) =
                currentSchedule <- schedule
                match onLivePanelsSync with
                | Some sync -> sync ()
                | None ->
                    match document.getElementById "panel-stats" with
                    | null -> ()
                    | mount -> StatsView.render mount schedule games

            renderStats []

            // Briefs tab: the aggregate over the same briefs the cards flip to
            // reveal. Renders eagerly from the payload — no fetch, same source as
            // the flip — and states "no briefs on this slate" when the payload
            // carried none, which is the usual live case. Re-derived from
            // `payload.Briefs` here because the desk's `briefs` binding is scoped
            // to the desk mount above.
            if (queryParam "data").IsNone && payload.Date <> "" then
                if Desk.hasSport Sport.MLB games then
                    Schedule.fetchSlate payload.Date
                    |> Promise.iter (fun outcome ->
                        if gen = navGen then
                            match outcome with
                            | Ok [] -> report "schedule" "no MLB games scheduled for this date"
                            | Ok scheduled ->
                                report "schedule" (sprintf "%d scheduled game(s) decoded" (List.length scheduled))
                                renderStats scheduled
                            // Named, not swallowed. The six undefined weather functions
                            // were invisible for three days because a try/catch ate the
                            // error; a schedule that cannot be read says so.
                            | Error e -> reportFailed "schedule" (sprintf "schedule unavailable — %s" e))
                else
                    report "schedule" "no MLB games on this slate"

            weatherVenues <- games |> List.choose (fun g -> g.Venue) |> List.distinct
            weatherLoaded <- false

            // Affixing weather to the CARD means loading it without waiting for
            // the tab — otherwise the chip appears only for viewers who happen
            // to click Weather, which is worse than not having it.
            //
            // But a page pinned to `?data=` is rendering a committed capture,
            // and a fixture render must not reach the network. That distinction
            // already exists in this file for the date controls, and it is the
            // right one here: the render checks all pin a capture, so they stay
            // free of a third-party request, while a real viewer gets the chips.
            if (queryParam "data").IsSome then
                // Said, not left blank: the one-page view would otherwise show an empty Weather section on a pinned capture, which is
                // indistinguishable from a broken one. Opening the Weather tab still fetches (loadWeatherOnce clears this).
                match document.getElementById "panel-weather" with
                | null -> ()
                | mount when not weatherLoaded -> mount.setAttribute ("data-collapse", "not fetched on a pinned capture")
                | _ -> ()
            else
                // Open-Meteo's `current=` endpoint reports conditions RIGHT NOW. Asking it on a past or future `?date=` stamps tonight's
                // weather onto another day's games; `Weather.eligibilityFor` gates the fetch to today's FIELD day and names why otherwise.
                let todayIso = Desk.fieldDayIso (Desk.fieldToday ())
                match Weather.eligibilityFor todayIso payload.Date with
                | Weather.CurrentApplies -> loadWeatherOnce gen
                | Weather.NotTodaysSlate(slateIso, today) ->
                    match document.getElementById "panel-weather" with
                    | null -> ()
                    | mount -> WeatherView.renderNotToday mount slateIso today

            // Prove the units are live, not just declared: a real probability
            // formatted through the only sanctioned conversion.
            // The draw, only when the URL asked for one.
            syncDraw ()
    }


let private wireDateNav () =
    let pinned = (queryParam "data").IsSome

    let goTo (date: string) =
        let query = Desk.withQueryParam window.location.search "date" date
        window.history.pushState (null, "", window.location.pathname + query)
        window.scrollTo (0.0, 0.0)
        start () |> Promise.start

    let bind (id: string) (handler: unit -> unit) =
        match document.getElementById id with
        | null -> ()
        | node ->
            if pinned then node.setAttribute("disabled", "true")
            else node.addEventListener ("click", fun _ -> handler ())

    bind "prev-day" (fun () -> goTo (shiftDate (viewedDate ()) -1))
    bind "next-day" (fun () -> goTo (shiftDate (viewedDate ()) 1))
    bind "today" (fun () -> goTo (Desk.fieldDayIso (Desk.fieldToday ())))

    match document.getElementById "date-picker" with
    | null -> ()
    | picker ->
        if pinned then
            picker.setAttribute ("disabled", "true")
        else
            picker?value <- viewedDate ()
            picker.addEventListener ("change", fun _ ->
                let picked = string picker?value
                if picked <> "" && picked <> viewedDate () then goTo picked)

    DrawView.setOnClose closeDraw

    window.addEventListener ("popstate", fun _ -> start () |> Promise.start)

    if pinned then
        report "viewed-date" "pinned to a committed capture"
    else
        report "viewed-date" (viewedDate ())

wireDateNav ()
wireLiveRefresh ()
start () |> Promise.start
