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

/// College basketball rows are in a table of their own on the relay and are served on `/context/date/<day>` ONLY to a caller that asks (field-relay-nba CONTRACTS.md, "cbb rows on `/context/date?include=cbb`"):
/// every other row of the response is as it was. Sent on every slate load, because the page cannot know before it reads the slate whether the day has a college game.
let private CBB_INCLUDE = "?include=cbb"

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
let private viewedDay () : FieldDay.FieldDay =
    queryParam "date"
    |> Option.bind FieldDay.ofIso
    |> Option.defaultValue (FieldDay.today ())

let private viewedDate () : string = FieldDay.iso (viewedDay ())

/// Which payload to render. The viewed date's live slate by default;
/// `?data=<name>` pins to a committed capture in data/, which is what the
/// render checks use so their assertions stay deterministic.
let private dataUrl () =
    match queryParam "data" with
    | Some name -> sprintf "./data/%s.json" name
    | None -> RELAY_DATE + FieldDay.iso (viewedDay ()) + CBB_INCLUDE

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

let private standingsUrlFor (sport: Sport) : string option =
    match sport with
    | Sport.EPL -> Some(standingsUrl ())
    | Sport.UEFAChampionsLeague ->
        match queryParam "data" with
        | Some _ -> None
        | None -> Some "https://field-relay-nba.jeffunglesbee.workers.dev/espn-standings/soccer/uefa.champions/standings"
    | Sport.UEFAEuropaLeague ->
        match queryParam "data" with
        | Some _ -> None
        | None -> Some "https://field-relay-nba.jeffunglesbee.workers.dev/espn-standings/soccer/uefa.europa/standings"
    | Sport.UEFAEuropaConferenceLeague ->
        match queryParam "data" with
        | Some _ -> None
        | None -> Some "https://field-relay-nba.jeffunglesbee.workers.dev/espn-standings/soccer/uefa.europa.conf/standings"
    | _ -> None

let private FETCH_TIMEOUT_MS = 15000

let mutable private slateEpoch : Epoch.Epoch option = None
let mutable private drawEpoch : (string * Epoch.Epoch) option = None

let private disposeSlateEpoch () =
    match slateEpoch with
    | Some prev ->
        Epoch.dispose prev
        slateEpoch <- None
    | None -> ()

let private replaceSlateEpoch () : Epoch.Epoch =
    disposeSlateEpoch ()
    let next = Epoch.create ()
    slateEpoch <- Some next
    next

let private disposeDrawEpoch () =
    match drawEpoch with
    | Some(_, prev) ->
        Epoch.dispose prev
        drawEpoch <- None
    | None -> ()

/// The slate's venue names, recorded at render time and read when the Weather
/// section loads for today's slate.
let mutable private weatherVenues : string list = []
let mutable private weatherLoaded = false

/// Fetch the weather once for the current slate epoch.
let private loadWeatherOnce (epoch: Epoch.Epoch) =
    if not weatherLoaded then
        weatherLoaded <- true
        match document.getElementById "panel-weather" with
        | null -> ()
        | mount ->
            // A pinned page marked this section "not fetched" for the one-page view; opening it fetches, so the mark goes.
            mount.removeAttribute "data-collapse"
            WeatherView.renderIdle mount
            WeatherView.fetchSlate epoch weatherVenues
            |> Promise.iter (fun (outcome, unlocated) ->
                Epoch.commit epoch (fun () ->
                    WeatherView.render mount outcome unlocated
                    // The same readings, affixed to the scoreboard cards. One fetch
                    // serves both surfaces; the panel explains, the chip glances.
                    WeatherView.fillCards outcome
                    // an open Dossier shows the venue's reading as soon as it exists
                    DossierView.refresh ()))
            |> ignore

/// The relay's draw route. THE PARAMETER IS `tournament`, NOT `tournament_id`: measured on the relay side 2026-09-06 with a control, `tournament`
/// filters (400 rows, one tournament) while `tournament_id` and `tournament_ids` are ACCEPTED, silently dropped, and return 366 rows from every
/// tournament at once. Written here because a draw built on the dropped spelling looks like a draw. Season is optional here and load-bearing at
/// the other end: a BSD tournament id is a SERIES, so an unscoped id joins every year at once, and the relay handles that.
let private RELAY_DRAW = "https://field-relay-nba.jeffunglesbee.workers.dev/bsd/tennis/draw"

/// What each BSD live feed last said, by source. Written by the poll (the region below), read by the Live now line and by the draw panel.
let mutable private liveSourceStates : Map<LiveSources.Source, LiveSources.FeedState> = Map.empty
/// The slate's decoded games, for the command palette (set when a slate decodes; empty on a failed load, so the palette cannot offer a game that is not there).
let mutable private finderGames : Game list = []
/// The game whose Dossier was last opened: the rail's Inspector Preview shows it. A signal so the rail redraws when it changes.
let private selectedGame, private setSelectedGame = Solid.createSignal (None: string option)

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

/// Sync #panel-draw with the current URL's `?draw=` parameter. Opens and fetches inside its own `drawEpoch`
/// so rapid draw switching or closing aborts superseded fetches; a pinned capture never fetches.
let private syncDraw () =
    match drawTournamentId (), document.getElementById "panel-draw" with
    | Some tid, mount when not (isNull mount) && (queryParam "data").IsNone ->
        let url = drawUrl tid
        mount.removeAttribute "hidden"
        match drawEpoch with
        | Some(existingUrl, _) when existingUrl = url -> ()
        | _ ->
            disposeDrawEpoch ()
            let ep = Epoch.create ()
            drawEpoch <- Some(url, ep)
            DrawView.load ep mount url
            |> Promise.iter (fun () ->
                Epoch.commit ep (fun () ->
                    if drawTournamentId () = Some tid then applyDrawLiveness ()))
    | _, mount when not (isNull mount) ->
        disposeDrawEpoch ()
        mount.setAttribute ("hidden", "")
        mount.removeAttribute "data-collapse"
        mount.removeAttribute "data-live"
        mount.removeAttribute "data-finished"
        mount.innerHTML <- ""
    | _ -> ()

// ── the four lenses ────────────────────────────────────────────────────
// `Lens.fs` says which section belongs to which lens. Here is only the DOM: a section outside the current lens gets `lens-off` (display none), its renderer keeps writing
// into it, and the nav buttons say which lens is on. `?lens=` is the state (shareable, back/forward aware); a live game never changes it.

/// Show one lens: hide every section that is not in it, mark the nav.
let private applyLens (lens: Lens.Lens) =
    for id in Lens.allSectionIds do
        match document.getElementById id with
        | null -> ()
        | node -> if Lens.lensOfSection id = Some lens then node.classList.remove "lens-off" else node.classList.add "lens-off"
    document.documentElement.setAttribute ("data-lens", Lens.key lens)
    let buttons = document.querySelectorAll "#lens-nav [data-lens]"
    for i in 0 .. int buttons.length - 1 do
        let b = buttons.[i] :?> Browser.Types.HTMLElement
        b.setAttribute ("aria-pressed", if b.getAttribute "data-lens" = Lens.key lens then "true" else "false")

let private currentLens () = Lens.ofQuery (queryParam "lens")

/// Switch lens as a viewer's action: the URL carries it (a new history entry, so Back returns to the lens before).
let private setLens (lens: Lens.Lens) =
    if queryParam "lens" <> Some(Lens.key lens) then
        let query = Desk.withQueryParam window.location.search "lens" (Lens.key lens)
        window.history.pushState (null, "", window.location.pathname + query)
    applyLens lens

/// Open a live tournament draw in place without reloading the slate, preserving `?date=` and other query params.
let private openDraw (tid: int) =
    let query = Desk.withQueryParam window.location.search "draw" (string tid)
    window.history.pushState (null, "", window.location.pathname + query)
    // The draw is a Board section: a link in the ticker works from every lens.
    applyLens Lens.Board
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

let mutable private statusGameCount : int option = None
let mutable private statusLiveCards : int = 0
let mutable private statusDecodeState : string = "ok"

// ── the `Live now` line ─────────────────────────────────────────────────
// What the page says about anything being in play, by SOURCE (docs/CC-CMD-2026-11-26-single-page-composition.md, Task 6b). A count of the
// scoreboard cards whose reading is live, and each BSD live feed's own state. Nothing here fetches; the poll below fills `liveSourceStates`.
let private liveNowText (cardsLive: int) (states: Map<LiveSources.Source, LiveSources.FeedState>) : string =
    statusLiveCards <- cardsLive
    let part (source: LiveSources.Source) =
        match Map.tryFind source states with
        | None -> sprintf "%s: not read yet" (LiveSources.sourceName source)
        | Some state -> LiveSources.feedText source state
    "Live now — " + String.concat " · " [ sprintf "scoreboard cards: %d live" cardsLive; part LiveSources.BsdTennis; part LiveSources.BsdSoccer ]

/// Keep the compact masthead `#status-drawer` pill aligned with current slate count, live feeds,
/// and draw links. Any `failed` or `warn` decode state auto-opens the drawer so failures are never hidden.
let private syncStatusPill () =
    let drawer = document.getElementById "status-drawer"
    let pill = document.getElementById "status-pill-text"
    // THE LOUD COPY. `#decode-status` sits in the quiet footer; a failed or warned slate is mirrored in the banner directly beneath the header
    // (first in visual and tab order), and a healthy page empties and hides it. The footer line stays the source: the banner only repeats it.
    match document.getElementById "failure-banner", document.getElementById "decode-status" with
    | null, _ | _, null -> ()
    | banner, status ->
        if statusDecodeState = "failed" || statusDecodeState = "warn" then
            banner.textContent <- status.textContent
            banner.setAttribute ("data-state", statusDecodeState)
            banner.removeAttribute "hidden"
        else
            banner.textContent <- ""
            banner.removeAttribute "data-state"
            banner.setAttribute ("hidden", "")
    if not (isNull drawer) then
        if statusDecodeState = "failed" || statusDecodeState = "warn" then
            drawer.setAttribute ("data-state", statusDecodeState)
            drawer.setAttribute ("open", "")
        else
            drawer.removeAttribute "data-state"
    if not (isNull pill) then
        if statusDecodeState = "failed" then
            pill.textContent <- "Status: Fetch failed"
        else
            let bsdLive =
                [ LiveSources.BsdTennis; LiveSources.BsdSoccer ]
                |> List.sumBy (fun src ->
                    match Map.tryFind src liveSourceStates with
                    | Some st -> List.length (LiveSources.liveItems st)
                    | None -> 0)
            let drawCount =
                match Map.tryFind LiveSources.BsdTennis liveSourceStates with
                | Some st -> List.length (LiveSources.liveTournaments st)
                | None -> 0
            let totalLive = statusLiveCards + bsdLive
            // The ticker's dot pulses only while something is live (CSS guards the animation with prefers-reduced-motion).
            match document.getElementById "live-ticker" with
            | null -> ()
            | ticker -> ticker.setAttribute ("data-live", if totalLive > 0 then "true" else "false")
            let parts =
                [ if totalLive > 0 then yield sprintf "%d live" totalLive
                  match statusGameCount with
                  | Some n -> yield sprintf "%d games" n
                  | None -> ()
                  if drawCount > 0 then
                      yield sprintf "%d draw%s" drawCount (if drawCount = 1 then "" else "s") ]
            pill.textContent <-
                if parts.IsEmpty then "Status & Draws"
                else String.concat " · " parts

/// Write the line, only when it changed: the element is a polite live region, and re-writing the same words every minute would be announced every minute.
let private showLiveNow (text: string) (kind: string) =
    match document.getElementById "live-now" with
    | null -> ()
    | el ->
        if el.textContent <> text then el.textContent <- text
        el.setAttribute ("data-kind", kind)
    syncStatusPill ()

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
    match document.getElementById "tennis-draw-picker", document.getElementById "tennis-draw-picker-summary", document.getElementById "tennis-draw-picker-list" with
    | picker, summary, list when not (isNull picker) && not (isNull summary) && not (isNull list) ->
        let allTourneys =
            match Map.tryFind LiveSources.BsdTennis liveSourceStates with
            | Some state -> LiveSources.allTournaments state
            | None -> []
        if allTourneys.IsEmpty then
            picker.setAttribute ("hidden", "")
            picker.setAttribute ("data-key", "")
        else
            picker.removeAttribute "hidden"
            let key = allTourneys |> List.map (fun t -> sprintf "%d:%d/%d" t.Id t.LiveCount t.TotalCount) |> String.concat ","
            if picker.getAttribute "data-key" <> key then
                picker.setAttribute ("data-key", key)
                summary.textContent <- sprintf "Browse tennis draws (%d tournament%s)" (List.length allTourneys) (if List.length allTourneys = 1 then "" else "s")
                list.innerHTML <- ""
                for t in allTourneys do
                    let btn = document.createElement "button"
                    btn.className <- "draw-picker__btn"
                    btn.setAttribute ("type", "button")
                    btn.setAttribute ("data-draw-id", string t.Id)
                    btn.textContent <-
                        if t.LiveCount > 0 then sprintf "%s (%d live)" t.Name t.LiveCount
                        else sprintf "%s (%d match%s)" t.Name t.TotalCount (if t.TotalCount = 1 then "" else "es")
                    btn.addEventListener ("click", fun _ -> openDraw t.Id)
                    list.appendChild btn |> ignore
    | _ -> ()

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

/// Render `briefs: X / Y games` so brief coverage is always visible.
let private renderBriefCoverage (games: Game list) (briefs: Brief list) =
    match document.getElementById "brief-coverage" with
    | null -> ()
    | el ->
        let briefed, total = Scoreboard.briefCoverage games briefs
        el.textContent <- sprintf "briefs: %d / %d games" briefed total

let mutable private triggerLiveTick : (unit -> unit) option = None
let mutable private onLivePanelsSync : (unit -> unit) option = None
/// Redraws the Stats panel alone (a feed landed: the NFL files, the NFL table). The Pick'em panel is not touched, so a feed arriving never resets it.
let mutable private onStatsSync : (unit -> unit) option = None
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

let private tryFetchTextWithin (epoch: Epoch.Epoch) (ms: int) (etag: string option) (url: string) =
    Epoch.fetchConditional epoch ms etag url

let private stopLivePoll () =
    triggerLiveTick <- None
    setRefreshButtonVisible false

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
// `CardHandle.MergeReading` (monotonic lattice); a failed or unreadable answer is said on the card ("live score unavailable", the reason as `data-why`), never a silent blank.
let private RELAY_BASE = "https://field-relay-nba.jeffunglesbee.workers.dev"

/// The two BSD live feeds the tick asks besides the cards' sport keys. The key is the in-flight key and cannot be a `/v2/games` sport key (it has a colon).
let private bsdFeeds : (string * LiveSources.Source * string) list =
    [ ("bsd:tennis", LiveSources.BsdTennis, "/bsd/tennis/matches/live")
      ("bsd:soccer", LiveSources.BsdSoccer, "/bsd/events/live") ]

let private startLivePoll (epoch: Epoch.Epoch) (handles: ResizeArray<Scoreboard.CardHandle>) (etDay: FieldDay.FieldDay) =
    let inFlight = System.Collections.Generic.HashSet<string>()
    let etags = System.Collections.Generic.Dictionary<string, string>()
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
        if not (Epoch.isDisposed epoch) then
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
                        let existingEtag =
                            match etags.TryGetValue key with
                            | true, tag -> Some tag
                            | false, _ -> None
                        tryFetchTextWithin epoch LiveScore.LivePollTimeoutMs existingEtag url
                        |> Promise.iter (fun result ->
                            inFlight.Remove key |> ignore
                            Epoch.commit epoch (fun () ->
                                let arrived = System.DateTimeOffset.UtcNow
                                match result with
                                | Epoch.NotModified _ ->
                                    // 304 Not Modified confirms current state is fresh without re-decoding or churning DOM.
                                    ()
                                | Epoch.FetchFailed why ->
                                    match bsdFeeds |> List.tryFind (fun (k, _, _) -> k = key) with
                                    | Some (_, source, _) ->
                                        liveSourceStates <- Map.add source (LiveSources.Unavailable(sprintf "the feed did not answer: %s" why)) liveSourceStates
                                        refreshLiveNow ()
                                    | None ->
                                        let cards =
                                            handles
                                            |> Seq.filter (fun h -> not (h.IsSettled()) && LiveScore.answersTo key arrived h.Game)
                                            |> List.ofSeq
                                        for h in cards do
                                            let reading = LiveScore.LiveUnavailable(sprintf "the feed did not answer: %s" why)
                                            h.MergeReading(Freshness.stamp arrived None None reading)
                                        refreshLiveNow ()
                                | Epoch.Modified http ->
                                    match http.ETag with
                                    | Some tag -> etags.[key] <- tag
                                    | None -> ()
                                    match bsdFeeds |> List.tryFind (fun (k, _, _) -> k = key) with
                                    | Some (_, source, _) ->
                                        let state =
                                            match source with
                                            | LiveSources.BsdTennis -> LiveSources.stateOf (LiveSources.decodeTennis http.Body)
                                            | LiveSources.BsdSoccer -> LiveSources.stateOf (LiveSources.decodeSoccer http.Body)
                                        liveSourceStates <- Map.add source state liveSourceStates
                                        refreshLiveNow ()
                                    | None ->
                                        let cards =
                                            handles
                                            |> Seq.filter (fun h -> not (h.IsSettled()) && LiveScore.answersTo key arrived h.Game)
                                            |> List.ofSeq
                                        match LiveFeed.decodeFeed http.Body with
                                        | Error why ->
                                            for h in cards do
                                                let reading = LiveScore.LiveUnavailable("unreadable — " + why)
                                                h.MergeReading(Freshness.stamp http.ReceivedAt http.SourceTime http.ETag reading)
                                        | Ok feed ->
                                            let wps = LiveFeed.decodeWinProbs http.Body
                                            let mutable wpChanged = false
                                            for h in cards do
                                                let reading = LiveFeed.readingFor feed h.Game
                                                h.MergeReading(Freshness.stamp http.ReceivedAt http.SourceTime http.ETag reading)
                                                match LiveFeed.winProbFor wps h.Game with
                                                | Some wp ->
                                                    h.SetWinProb (Some wp)
                                                    wpChanged <- true
                                                | None -> ()
                                            if wpChanged then DossierView.refresh ()
                                        refreshLiveNow ()))

    triggerLiveTick <- Some tick
    setRefreshButtonVisible true
    tick ()
    let timerId = window.setInterval ((fun () -> tick ()), LiveScore.LivePollMs)
    Epoch.onDispose epoch (fun () ->
        window.clearInterval timerId
        stopLivePoll ())
// ── live score poll: end ────────────────────────────────────────────────

let private disposePrevious () =
    stopLivePoll ()
    disposeSlateEpoch ()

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
    if id = "decode-status" then
        statusDecodeState <- state
        syncStatusPill ()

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
    onLivePanelsSync <- None
    onStatsSync <- None
    triggerLiveTick <- None
    statusGameCount <- None
    finderGames <- []
    statusLiveCards <- 0
    setRefreshButtonVisible false
    for id in [ "desk"; "desk-alt"; "my-slate"; "jump-bar"; "sb-controls"; "ambient-rail"; "panel-edition"; "panel-briefs"; "panel-debriefs"; "panel-desk-note"; "panel-watch-free"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-pickem"; "panel-tables"; "panel-stats"; "panel-weather" ] do
        match document.getElementById id with
        | null -> ()
        | el ->
            el.removeAttribute "data-collapse"
            el.innerHTML <- ""
    match document.getElementById "panel-attention" with
    | null -> ()
    | el ->
        el.innerHTML <- ""
        el.setAttribute ("hidden", "")
    for id in [ "schedule"; "brief-coverage" ] do
        match document.getElementById id with
        | null -> ()
        | el -> el.textContent <- ""

/// field-laboratory's daily capture of where the EFL's matches can be watched in the US (CC-CMD-2026-12-01-efl-streaming-listings). The raw.githubusercontent URL, NOT the laboratory's
/// Worker: its capture commits carry the CI-skip directive, so the Worker never redeploys on them (verified 404 there, 200 with `access-control-allow-origin: *` here, 2026-12-01).
let private EFL_LISTINGS_URL = "https://raw.githubusercontent.com/jeffunglesbee-create/field-laboratory/main/data/efl-listings/latest.json"
/// The listings are pulled IN PARALLEL with the slate and given this long; past it, or on any failure, the slate is drawn with the relay's own outlets, silently (no banner, no placeholder).
let private EFL_LISTINGS_TIMEOUT_MS = 2500

/// The college basketball board (`/v2/games?sport=cbb`): read once per slate load, and only for a slate with a CBB card. The relay answers from caches (its own KV join, ESPN's board cached at the edge), so a normal
/// answer is fast; the bound is the page's own, longer than the EFL overlay's because without these values no CBB card is drawn at all.
let private CBB_TIMEOUT_MS = 8000
let private CFB_TIMEOUT_MS = 8000

let private start () =
    promise {
        let epoch = replaceSlateEpoch ()

        // The listings only matter for a slate that is today's or later (they name upcoming matches), and never for a page pinned to a capture (which reads nothing).
        let wantListings =
            (queryParam "data").IsNone
            && (FieldDay.ofIso (viewedDate ()) |> Option.exists (fun d -> not (FieldDay.isBefore d (FieldDay.shift -1 (FieldDay.today ())))))
        let listingsP : Fable.Core.JS.Promise<EflListings.Overlay> =
            if not wantListings then Promise.lift EflListings.empty
            else
                promise {
                    let! r = Epoch.fetchText epoch EFL_LISTINGS_TIMEOUT_MS EFL_LISTINGS_URL
                    return (match r with
                            | Ok http -> EflListings.decode System.DateTimeOffset.UtcNow http.Body
                            | Error _ -> EflListings.empty)
                }

        if (queryParam "data").IsNone then
            syncDatePicker (viewedDate ())

        let primaryUrl = dataUrl ()
        let! primary = Epoch.fetchText epoch FETCH_TIMEOUT_MS primaryUrl
        if Epoch.isDisposed epoch then return ()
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
        | Ok http ->

        match decodePayload http.Body with
        | Error err ->
            clearSlateOnFailure ()
            if (queryParam "data").IsNone then
                report "viewed-date" (viewedDate ())
            syncTitle ()
            reportFailed "decode-status" (sprintf "DECODE FAILED: %s" err)
            syncDraw ()
        | Ok payload ->
            let! listings = listingsP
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
            // The EFL's US outlets, added to `Streams` BEFORE anything is drawn, so the cards, Watch Free, the picks and the Dossier all read the same outlets. An empty overlay changes nothing.
            let games = games |> List.map (EflListings.withStreams listings)

            // College basketball (docs/CC-CMD-2026-12-02-cbb-client-step-2.md): the board's vendor values, read ONCE per slate load and ONLY when the slate has a CBB card (a day with none reads nothing), BEFORE anything
            // is drawn, because the page draws only the games with a side in the owner's conference set (`Cbb.applyToSlate`). When the values cannot be read no CBB card is drawn and the status line says why: there is
            // no fallback slate (owner rule), and drawing every game would be drawing the set the owner did not choose. A page pinned to a capture reads nothing.
            let cbbWanted = games |> List.exists (fun g -> g.Sport = Sport.CBB)
            let! cbbResult =
                if not cbbWanted || (queryParam "data").IsSome then Promise.lift (Ok Cbb.notServed)
                else
                    promise {
                        match FieldDay.ofIso (viewedDate ()) with
                        | None -> return Error "the viewed date is not a day"
                        | Some day ->
                            let! r = Epoch.fetchText epoch CBB_TIMEOUT_MS (RELAY_BASE + LiveFeed.feedPath "cbb" day)
                            return
                                (match r with
                                 | Ok http -> Cbb.decode http.Body
                                 | Error why -> Error why)
                    }
            let games, cbbNote = Cbb.applyToSlate cbbResult games
            let cbbOverlay =
                match cbbResult with
                | Ok overlay -> overlay
                | Error _ -> Cbb.notServed

            // College football (item 4 of field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md): the board's vendor values (Elo, SP+, FPI), read ONCE per slate load and ONLY when the slate has a CFB card.
            // Unlike the CBB board nothing here filters the slate: every CFB game is drawn whatever happens, and the Dossier and Stats rows say why they have no values (a board that did not load is a named reason there).
            // A page pinned to a capture reads nothing.
            let cfbWanted = games |> List.exists (fun g -> g.Sport = Sport.CFB)
            let! cfbResult =
                if not cfbWanted || (queryParam "data").IsSome then Promise.lift (Ok Cfb.notServed)
                else
                    promise {
                        match FieldDay.ofIso (viewedDate ()) with
                        | None -> return Error "the viewed date is not a day"
                        | Some day ->
                            let! r = Epoch.fetchText epoch CFB_TIMEOUT_MS (RELAY_BASE + LiveFeed.feedPath "cfb" day)
                            return
                                (match r with
                                 | Ok http -> Cfb.decode http.Body
                                 | Error why -> Error why)
                    }
            let cfbOverlay: Cfb.Overlay =
                match cfbResult with
                | Ok overlay -> overlay
                | Error why -> { Cfb.notServed with Block = Cfb.NotLoaded why }

            // The college football zone maps this site ships (`cfb-map.json`, `CfbMap.fs`): read once per slate load, only when the slate has a CFB game, from the page's own
            // origin. A file that does not read is named on the status line and no card draws a map. A page pinned to a capture reads nothing.
            let! zoneMapsResult =
                if not cfbWanted || (queryParam "data").IsSome then Promise.lift (Ok Map.empty)
                else
                    promise {
                        let! r = Epoch.fetchText epoch CFB_TIMEOUT_MS "./cfb-map.json"
                        return
                            (match r with
                             | Ok http -> CfbMap.decodeAll http.Body
                             | Error why -> Error why)
                    }
            let zoneMaps, zoneMapsNote =
                match zoneMapsResult with
                | Ok maps -> maps, ""
                | Error why -> Map.empty, sprintf " · college zone maps not read: %s" why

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
            statusGameCount <- Some (List.length games)
            finderGames <- games
            report
                "decode-status"
                (sprintf "decoded %d game(s) for %s%s%s%s%s" (List.length games) payload.Date unnamed twinsNote cbbNote zoneMapsNote)
            if (queryParam "data").IsNone then
                report "viewed-date" (viewedDate ())
                // A live region announcing an unparseable string is half a fix.
                // `datetime` is what makes the visible text a DATE to anything
                // that is not a person reading pixels.
                match document.getElementById "viewed-date" with
                | null -> ()
                | node -> node.setAttribute ("datetime", viewedDate ())
            syncTitle ()

            // `My services` is ONE signal for the whole page, created here (outside the desk arm and outside every root: a signal owns no effect) so the watch panel, the cards,
            // the attention strip, the ambient rail and the pick panels all read the same value and follow a toggle together.
            let initialServices, initialSvcErr =
                match Broadcast.tryLoadServices () with
                | Ok svcs -> svcs, None
                | Error err -> Set.empty, Some err
            let userServices, setUserServices = Solid.createSignal initialServices
            // Scout's Gate B input (stats.nba.com leagueLeaders through the relay): read ONCE per slate load, below, and held here so the Scout panels redraw when it lands.
            let milestoneFeed, setMilestoneFeed = Solid.createSignal Milestones.NotRead
            let nbaSeasonFeed, setNbaSeasonFeed = Solid.createSignal Milestones.SeasonNotRead
            // Scout's Gate C reads two more feeds (below); the gates take both as ONE record.
            // The rail's pinned list redraws when a pin changes (a card's button, the Dossier's, My Slate's): a signal the pin code bumps, read by the rail's effect below.
            let pinTick, setPinTick = Solid.createSignal 0
            Scoreboard.onPinsChanged <- fun () -> setPinTick (pinTick () + 1)
            // What has been read of each league's table (the Standings tab's decoded tables), for the Dossier's "In the standings" block.
            let standingsState, setStandingsState = Solid.createSignal (Map.empty : Map<Tables.League, Splits.StandingsState>)
            let clashFeed, setClashFeed = Solid.createSignal Clash.NotRead
            // The NFL's Dossier blocks read six nflverse files (`Nfl.fs`); `Nfl.NotRead` until the slate has an NFL game and the pulls land.
            let nflFeed, setNflFeed = Solid.createSignal Nfl.NotRead
            // Scout's Gate F reads the English league tables (the zones ESPN states); the Scout panels redraw as each one lands.
            let stakesFeed, setStakesFeed = Solid.createSignal Stakes.NotRead
            // The soccer league tables as typed rows (`Soccer.fs`), which place a game's clubs by their ESPN team ids: read for each league with a game on the slate, from the same memoised pull as the
            // Standings tab and Gate F. Fantasy Premier League's squad numbers (`Fpl.fs`) are one more pull, only for a slate with a Premier League game.
            let soccerFeed, setSoccerFeed = Solid.createSignal Soccer.NotRead
            let fplFeed, setFplFeed = Solid.createSignal Fpl.NotRead
            // The college football and basketball standings as typed rows (`College.fs`), each read ONCE per slate and only when a game of that sport is on it (owner, 2026-12-04): the basketball table is 6.1 MB.
            let collegeFeed, setCollegeFeed = Solid.createSignal College.NotRead
            // ESPN's match summary, one per game, read when that game's Dossier is shown (`EspnSummary.fs`: the last five games and the head-to-head). Pull only, memoised by ESPN event id for this slate: a
            // second look at the same game asks nothing. A pinned capture reads nothing and says so. A sport with no probed summary route asks nothing.
            let summaries, setSummaries = Solid.createSignal (Map.empty : Map<string, EspnSummary.Feed>)
            let bsdShotmaps, setBsdShotmaps = Solid.createSignal (Map.empty : Map<string, SoccerMatch.FeedState<SoccerMatch.BsdShotmap>>)
            let bsdIncidents, setBsdIncidents = Solid.createSignal (Map.empty : Map<string, SoccerMatch.FeedState<SoccerMatch.Incident list>>)
            // Where and when each shot and incident body was read, for the finding made from them (`MatchChange.fs`).
            // Keyed "shots:<bsd id>" and "incidents:<bsd id>". Set before the feed is, so a redraw finds both.
            let mutable bsdReads : Map<string, Intelligence.SourceRef> = Map.empty
            let noteRead (part: string) (bid: string) (from: string) (at: string) =
                bsdReads <-
                    Map.add
                        (part + ":" + bid)
                        ({ Provider = "bsd"; From = from; Field = part; FetchedAt = at } : Intelligence.SourceRef)
                        bsdReads
            let nowIso () : string = emitJsExpr () "new Date().toISOString().slice(0, 19) + 'Z'"
            /// A final match's body kept in this browser, with where and when it was read. A body without that record is
            /// not used: it is read again.
            let keptRead (key: string) (part: string) (bid: string) : string option =
                try
                    match window.localStorage.getItem key, window.localStorage.getItem (key + ":read") with
                    | (null | ""), _
                    | _, (null | "") -> None
                    | body, read ->
                        match read.Split '|' with
                        | [| at; from |] ->
                            noteRead part bid from at
                            Some body
                        | _ -> None
                with _ -> None
            let bsdRosters, setBsdRosters = Solid.createSignal (Map.empty : Map<string, SoccerMatch.FeedState<Map<int, string * string option>>>)
            let mlsMetricsFeed, setMlsMetricsFeed = Solid.createSignal SoccerIntel.MlsNotRead
            let fplSetPieceFeed, setFplSetPieceFeed = Solid.createSignal SoccerIntel.SetPieceNotRead
            let tournamentFeed, setTournamentFeed = Solid.createSignal SoccerIntel.TournamentNotRead
            let fifaRankings, setFifaRankings = Solid.createSignal (Map.empty : Map<string, SoccerIntel.FifaFeed>)
            let summaryOf (g: Game) : EspnSummary.Feed =
                match g.EspnEventId with
                | Some id -> summaries () |> Map.tryFind id |> Option.defaultValue EspnSummary.NotRead
                | None -> EspnSummary.Failed "the slate row carries no ESPN event id"
            // The Game Intelligence Object (`Gio.fs`), one per game, read when that game's Dossier is shown. Pull only. A live game is read again once 30 seconds have
            // passed and the Dossier is redrawn; any other game is read once for this slate. `gioAskedAt` is when each was last asked for.
            let gioFeeds, setGioFeeds = Solid.createSignal (Map.empty : Map<string, Gio.Feed>)
            let mutable gioAskedAt : Map<string, float> = Map.empty
            let gioOf (g: Game) : Gio.Feed = gioFeeds () |> Map.tryFind g.Id |> Option.defaultValue Gio.NotRead
            let wantGio (state: GameState) (passed: bool) (g: Game) =
                match Gio.relayKey g.Sport, g.EspnEventId, g.Day, queryParam "data" with
                | Some sport, Some eventId, Some day, None ->
                    let held = gioOf g
                    let live =
                        match state, held with
                        | InProgress _, _ -> true
                        | _, Gio.Read gio -> gio.State = Some "live"
                        | _ -> false
                    let now = float (System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                    let started = passed || state <> Scheduled
                    if Gio.worthAsking g.Sport started && Gio.shouldRead live (Map.tryFind g.Id gioAskedAt) now then
                        gioAskedAt <- Map.add g.Id now gioAskedAt
                        // a re-read keeps what is on screen until the new body lands
                        if held = Gio.NotRead then setGioFeeds (Map.add g.Id Gio.Pending (gioFeeds ()))
                        promise {
                            let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + Gio.gioRoute sport day eventId)
                            Epoch.commit epoch (fun () ->
                                let feed =
                                    match r with
                                    | Error why -> Gio.Failed why
                                    | Ok resp ->
                                        match Gio.fromString resp.Body with
                                        | Ok gio -> Gio.Read gio
                                        | Error why -> Gio.Failed why
                                setGioFeeds (Map.add g.Id feed (gioFeeds ()))
                                DossierView.refresh ())
                        }
                        |> ignore
                | _ -> ()
            // Archive-backed nimble journalism (`GioJournalism.fs`), read once per finished game when its Dossier opens. Pull only.
            // Which games are asked for, and under which `sport`, is `GioJournalism.askSport`: the seven US team sports by the relay's keys and, since
            // 2026-12-31, every soccer competition by the archive's own label. `Gio.relayKey` still decides who asks `/v2/gio` (above); it no longer decides this.
            let gioJournalismFeeds, setGioJournalismFeeds = Solid.createSignal (Map.empty : Map<string, GioJournalism.Feed>)
            let gioJournalismOf (g: Game) : GioJournalism.Feed =
                gioJournalismFeeds () |> Map.tryFind g.Id |> Option.defaultValue GioJournalism.NotRead
            let wantGioJournalism (state: GameState) (g: Game) =
                match state, GioJournalism.askSport g.Sport, g.EspnEventId, g.Day, queryParam "data" with
                | Final _, Some sport, Some eventId, Some day, None when gioJournalismOf g = GioJournalism.NotRead ->
                    setGioJournalismFeeds (Map.add g.Id GioJournalism.Pending (gioJournalismFeeds ()))
                    promise {
                        let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + GioJournalism.route sport day eventId)
                        Epoch.commit epoch (fun () ->
                            let feed =
                                match r with
                                | Error why -> GioJournalism.Failed why
                                | Ok resp ->
                                    match GioJournalism.fromString resp.Body with
                                    | Ok brief -> GioJournalism.Read brief
                                    | Error why -> GioJournalism.Failed why
                            setGioJournalismFeeds (Map.add g.Id feed (gioJournalismFeeds ()))
                            DossierView.refresh ())
                    }
                    |> ignore
                | _ -> ()
            let bsdShotmapOf (g: Game) : SoccerMatch.FeedState<SoccerMatch.BsdShotmap> =
                match g.BsdEventId with
                | Some id -> bsdShotmaps () |> Map.tryFind id |> Option.defaultValue SoccerMatch.NotRead
                | None -> SoccerMatch.NotRead
            let bsdIncidentsOf (g: Game) : SoccerMatch.FeedState<SoccerMatch.Incident list> =
                match g.BsdEventId with
                | Some id -> bsdIncidents () |> Map.tryFind id |> Option.defaultValue SoccerMatch.NotRead
                | None -> SoccerMatch.NotRead
            let bsdRosterOf (g: Game) : SoccerMatch.FeedState<Map<int, string * string option>> =
                match g.BsdEventId with
                | Some id -> bsdRosters () |> Map.tryFind id |> Option.defaultValue SoccerMatch.NotRead
                | None -> SoccerMatch.NotRead
            let bsdMetadata, setBsdMetadata = Solid.createSignal (Map.empty : Map<string, SoccerMatch.FeedState<SoccerMatch.MatchMetadata>>)
            let bsdReadsOf (g: Game) : MatchChange.Reads option =
                g.BsdEventId
                |> Option.bind (fun bid ->
                    match Map.tryFind ("shots:" + bid) bsdReads, Map.tryFind ("incidents:" + bid) bsdReads with
                    | Some shots, Some incidents -> Some { MatchChange.Shots = shots; MatchChange.Incidents = incidents }
                    | _ -> None)
            let bsdMetadataOf (g: Game) : SoccerMatch.FeedState<SoccerMatch.MatchMetadata> =
                match g.BsdEventId with
                | Some id -> bsdMetadata () |> Map.tryFind id |> Option.defaultValue SoccerMatch.NotRead
                | None -> SoccerMatch.NotRead
            let fifaRankingOf (team: string) : SoccerIntel.FifaFeed =
                fifaRankings () |> Map.tryFind team |> Option.defaultValue SoccerIntel.FifaNotRead
            let wantSummary (g: Game) =
                match EspnSummary.routeFor g.Sport (defaultArg g.EspnEventId ""), g.EspnEventId with
                | Some route, Some id when not (Map.containsKey id (summaries ())) ->
                    match queryParam "data", g.HomeTeamId, g.AwayTeamId with
                    | Some _, _, _ -> setSummaries (Map.add id EspnSummary.pinned (summaries ()))
                    | None, None, _
                    | None, _, None -> setSummaries (Map.add id (EspnSummary.Failed EspnSummary.noTeamIds) (summaries ()))
                    | None, _, _ ->
                        setSummaries (Map.add id EspnSummary.Pending (summaries ()))
                        promise {
                            let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + route)
                            Epoch.commit epoch (fun () ->
                                let feed =
                                    match r with
                                    | Error why -> EspnSummary.Failed why
                                    | Ok resp ->
                                        match EspnSummary.forGame g.HomeTeamId g.AwayTeamId resp.Body with
                                        | Ok summary -> EspnSummary.Read summary
                                        | Error why -> EspnSummary.Failed why
                                setSummaries (Map.add id feed (summaries ()))
                                DossierView.refresh ())
                        }
                        |> ignore
                | _ -> ()
                let bsdR2SlugOf (game: Game) : string option =
                    match game.Sport with
                    | Sport.EPL -> Some "epl"
                    | Sport.MLS -> Some "mls"
                    | Sport.LaLiga -> Some "laliga"
                    | Sport.SerieA -> Some "seriea"
                    | Sport.Bundesliga -> Some "bundesliga"
                    | Sport.Ligue1 -> Some "ligue1"
                    | Sport.EFLChampionship -> Some "eflchamp"
                    | Sport.EFLCup -> Some "eflcup"
                    | Sport.UEFAChampionsLeague -> Some "ucl"
                    | Sport.FIFAWorldCup -> Some "wc26"
                    | _ ->
                        match game.League with
                        | "uefa.europa" | "uefa.europa_qual" -> Some "europa"
                        | "uefa.europa.conf" | "uefa.europa.conf_qual" -> Some "conference"
                        | _ -> None
                match g.BsdEventId with
                | Some bid ->
                    let isFinal = match gameState g with Final _ -> true | _ -> false
                    let smKey = "field-tonight:bsd-shotmap:" + bid
                    let incKey = "field-tonight:bsd-incidents:" + bid
                    let r2Slug = bsdR2SlugOf g
                    match SoccerMatch.bsdShotmapPath bid with
                    | Some route when not (Map.containsKey bid (bsdShotmaps ())) ->
                        match queryParam "data" with
                        | Some _ -> setBsdShotmaps (Map.add bid SoccerMatch.pinned (bsdShotmaps ()))
                        | None ->
                            let cached =
                                if isFinal then
                                    keptRead smKey "shots" bid
                                    |> Option.bind (fun raw ->
                                        match SoccerMatch.decodeBsdShotmap raw with
                                        | Ok sm -> Some sm
                                        | Error _ -> None)
                                else None
                            match cached with
                            | Some sm ->
                                setBsdShotmaps (Map.add bid (SoccerMatch.Read sm) (bsdShotmaps ()))
                            | None ->
                                setBsdShotmaps (Map.add bid SoccerMatch.Pending (bsdShotmaps ()))
                                promise {
                                    let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + route)
                                    let answered =
                                        match r with
                                        | Error why -> Error why
                                        | Ok resp ->
                                            SoccerMatch.decodeBsdShotmap resp.Body |> Result.map (fun sm -> resp.Body, sm)
                                    let primary =
                                        match answered with
                                        | Ok(body, sm) when not (List.isEmpty sm.Shots) -> Ok(route, body, sm)
                                        | Ok _ -> Error "empty shotmap"
                                        | Error why -> Error why
                                    let! finalRes =
                                        match primary, isFinal, r2Slug |> Option.bind (fun s -> SoccerMatch.bsdR2StatsPath s bid) with
                                        | Ok(from, body, sm), _, _ -> Promise.lift (Ok(from, body, sm))
                                        | Error _, true, Some r2Route ->
                                            promise {
                                                let! r2 = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + r2Route)
                                                return
                                                    match r2 with
                                                    | Error why -> Error why
                                                    | Ok resp ->
                                                        match SoccerMatch.decodeBsdShotmap resp.Body with
                                                        | Ok sm -> Ok(r2Route, resp.Body, sm)
                                                        | Error why -> Error why
                                            }
                                        | Error why, _, _ -> Promise.lift (Error why)
                                    // A finished match the relay answers for with no shot is read, where no stored copy has more.
                                    let finalRes =
                                        match finalRes, answered with
                                        | Error _, Ok(body, sm) when isFinal && SoccerMatch.answersWithNoShot bid sm ->
                                            Ok(route, body, sm)
                                        | _ -> finalRes
                                    Epoch.commit epoch (fun () ->
                                        let feed =
                                            match finalRes with
                                            | Error why -> SoccerMatch.Failed why
                                            | Ok(from, body, sm) ->
                                                let at = nowIso ()
                                                noteRead "shots" bid from at
                                                if isFinal && not (List.isEmpty sm.Shots) then
                                                    (try
                                                        window.localStorage.setItem (smKey, body)
                                                        window.localStorage.setItem (smKey + ":read", at + "|" + from)
                                                     with _ -> ())
                                                SoccerMatch.Read sm
                                        setBsdShotmaps (Map.add bid feed (bsdShotmaps ()))
                                        DossierView.refresh ())
                                }
                                |> ignore
                    | _ -> ()
                    match SoccerMatch.bsdIncidentsPath bid with
                    | Some route when not (Map.containsKey bid (bsdIncidents ())) ->
                        match queryParam "data" with
                        | Some _ -> setBsdIncidents (Map.add bid SoccerMatch.pinned (bsdIncidents ()))
                        | None ->
                            let cached =
                                if isFinal then
                                    keptRead incKey "incidents" bid
                                    |> Option.bind (fun raw ->
                                        match SoccerMatch.decodeBsdIncidents raw with
                                        | Ok inc -> Some inc
                                        | Error _ -> None)
                                else None
                            match cached with
                            | Some inc ->
                                setBsdIncidents (Map.add bid (SoccerMatch.Read inc) (bsdIncidents ()))
                            | None ->
                                setBsdIncidents (Map.add bid SoccerMatch.Pending (bsdIncidents ()))
                                promise {
                                    let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + route)
                                    let primary =
                                        match r with
                                        | Error why -> Error why
                                        | Ok resp ->
                                            match SoccerMatch.decodeBsdIncidents resp.Body with
                                            | Ok inc when not (List.isEmpty inc) -> Ok(route, resp.Body, inc)
                                            | Ok _ -> Error "empty incidents"
                                            | Error why -> Error why
                                    let! finalRes =
                                        match primary, isFinal, r2Slug |> Option.bind (fun s -> SoccerMatch.bsdR2IncidentsPath s bid) with
                                        | Ok(from, body, inc), _, _ -> Promise.lift (Ok(from, body, inc))
                                        | Error _, true, Some r2Route ->
                                            promise {
                                                let! r2 = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + r2Route)
                                                return
                                                    match r2 with
                                                    | Error why -> Error why
                                                    | Ok resp ->
                                                        match SoccerMatch.decodeBsdIncidents resp.Body with
                                                        | Ok inc -> Ok(r2Route, resp.Body, inc)
                                                        | Error why -> Error why
                                            }
                                        | Error why, _, _ -> Promise.lift (Error why)
                                    Epoch.commit epoch (fun () ->
                                        let feed =
                                            match finalRes with
                                            | Error why -> SoccerMatch.Failed why
                                            | Ok(from, body, inc) ->
                                                let at = nowIso ()
                                                noteRead "incidents" bid from at
                                                if isFinal && not (List.isEmpty inc) then
                                                    (try
                                                        window.localStorage.setItem (incKey, body)
                                                        window.localStorage.setItem (incKey + ":read", at + "|" + from)
                                                     with _ -> ())
                                                SoccerMatch.Read inc
                                        setBsdIncidents (Map.add bid feed (bsdIncidents ()))
                                        DossierView.refresh ())
                                }
                                |> ignore
                    | _ -> ()
                    match SoccerMatch.bsdLineupsPath bid with
                    | Some route when not (Map.containsKey bid (bsdRosters ())) ->
                        match queryParam "data" with
                        | Some _ -> setBsdRosters (Map.add bid SoccerMatch.pinned (bsdRosters ()))
                        | None ->
                            let rosterKey = "field-tonight:bsd-roster:" + bid
                            let cached =
                                if isFinal then
                                    try
                                        match window.localStorage.getItem rosterKey with
                                        | null | "" -> None
                                        | raw ->
                                            match SoccerMatch.decodeBsdLineupRoster raw with
                                            | Ok m when not (Map.isEmpty m) -> Some m
                                            | _ -> None
                                    with _ -> None
                                else None
                            match cached with
                            | Some m ->
                                setBsdRosters (Map.add bid (SoccerMatch.Read m) (bsdRosters ()))
                            | None ->
                                setBsdRosters (Map.add bid SoccerMatch.Pending (bsdRosters ()))
                                promise {
                                    let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + route)
                                    Epoch.commit epoch (fun () ->
                                        let feed =
                                            match r with
                                            | Error why -> SoccerMatch.Failed why
                                            | Ok resp ->
                                                match SoccerMatch.decodeBsdLineupRoster resp.Body with
                                                | Ok m ->
                                                    if isFinal && not (Map.isEmpty m) then
                                                        (try window.localStorage.setItem (rosterKey, resp.Body) with _ -> ())
                                                    SoccerMatch.Read m
                                                | Error why -> SoccerMatch.Failed why
                                        setBsdRosters (Map.add bid feed (bsdRosters ()))
                                        DossierView.refresh ())
                                }
                                |> ignore
                    | _ -> ()
                    match SoccerMatch.bsdMetadataPath bid with
                    | Some route when not (Map.containsKey bid (bsdMetadata ())) ->
                        match queryParam "data" with
                        | Some _ -> setBsdMetadata (Map.add bid SoccerMatch.pinned (bsdMetadata ()))
                        | None ->
                            let metaKey = "field-tonight:bsd-metadata:" + bid
                            let cached =
                                if isFinal then
                                    try
                                        match window.localStorage.getItem metaKey with
                                        | null | "" -> None
                                        | raw ->
                                            match SoccerMatch.decodeBsdMetadata raw with
                                            | Ok m -> Some m
                                            | Error _ -> None
                                    with _ -> None
                                else None
                            match cached with
                            | Some m ->
                                setBsdMetadata (Map.add bid (SoccerMatch.Read m) (bsdMetadata ()))
                            | None ->
                                setBsdMetadata (Map.add bid SoccerMatch.Pending (bsdMetadata ()))
                                promise {
                                    let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + route)
                                    Epoch.commit epoch (fun () ->
                                        let feed =
                                            match r with
                                            | Error why -> SoccerMatch.Failed why
                                            | Ok resp ->
                                                match SoccerMatch.decodeBsdMetadata resp.Body with
                                                | Ok m ->
                                                    if isFinal then
                                                        (try window.localStorage.setItem (metaKey, resp.Body) with _ -> ())
                                                    SoccerMatch.Read m
                                                | Error why -> SoccerMatch.Failed why
                                        setBsdMetadata (Map.add bid feed (bsdMetadata ()))
                                        DossierView.refresh ())
                                }
                                |> ignore
                    | _ -> ()
                | None -> ()
                if g.Sport = Sport.FIFAWorldCup then
                    for team in [ g.Home; g.Away ] do
                        if team <> "" && not (Map.containsKey team (fifaRankings ())) then
                            match queryParam "data" with
                            | Some _ -> setFifaRankings (Map.add team SoccerIntel.fifaPinned (fifaRankings ()))
                            | None ->
                                setFifaRankings (Map.add team SoccerIntel.FifaNotRead (fifaRankings ()))
                                promise {
                                    let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + "/fifa-rankings/" + Fable.Core.JS.encodeURIComponent team)
                                    Epoch.commit epoch (fun () ->
                                        let feed =
                                            match r with
                                            | Error why -> SoccerIntel.FifaAnswered(Error why)
                                            | Ok resp -> SoccerIntel.FifaAnswered(SoccerIntel.decodeFifaRanking resp.Body)
                                        setFifaRankings (Map.add team feed (fifaRankings ()))
                                        DossierView.refresh ())
                                }
                                |> ignore
            // The NFL's games played (ESPN standings, typed rows), for Gate C's early-season guard; `None` until the table has been asked for and has answered or failed.
            let nflStandings, setNflStandings = Solid.createSignal (None : Result<Standings.NflRow list, string> option)
            let nflClashFeed () : Clash.NflFeed =
                match nflFeed (), nflStandings () with
                | Nfl.Answered s, Some st -> Clash.NflAnswered(Clash.tableOf s.SeasonEpa, Clash.tableOf st)
                | _ -> Clash.NflNotRead
            let scoutFeeds () : Scout.Feeds = { Milestones = milestoneFeed (); Clash = clashFeed (); NflClash = nflClashFeed (); Soccer = soccerFeed (); College = collegeFeed (); Stakes = stakesFeed () }
            let svcStorageErr, setSvcStorageErr = Solid.createSignal initialSvcErr

            let toggleService (svc: Broadcast.Service) =
                let current = userServices ()
                let next =
                    if Set.contains svc current then Set.remove svc current
                    else Set.add svc current
                setUserServices next
                match Broadcast.trySaveServices next with
                | Ok () -> setSvcStorageErr None
                | Error err -> setSvcStorageErr (Some err)

            // One pull per relay path per slate, whoever asks first: Lens 3 tabs, Dossier, and FPL bootstrap read the SAME body.
            let pulled = System.Collections.Generic.Dictionary<string, Fable.Core.JS.Promise<Result<string, string>>>()
            let fetchTable (path: string) : Fable.Core.JS.Promise<Result<string, string>> =
                match queryParam "data" with
                | Some _ -> Promise.lift (Error "not fetched on a pinned capture")
                | None ->
                    match pulled.TryGetValue path with
                    | true, p -> p
                    | _ ->
                        let p =
                            promise {
                                let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + path)
                                return r |> Result.map (fun resp -> resp.Body)
                            }
                        pulled.[path] <- p
                        p

            match document.getElementById "desk" with
            | null -> ()
            | mount ->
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
                // The standings, as ONE signal for the whole slate, keyed by
                // competition. Created here rather than per card so thirty EPL
                // or UEFA cards are one request per competition, and outside the
                // root because a signal owns no effect: the cards' effects, made
                // inside it, are what the root disposes.
                let tables, setTables = Solid.createSignal Map.empty<Sport, CardForecast.TableState>
                let tableFor (sport: Sport) =
                    tables () |> Map.tryFind sport |> Option.defaultValue CardForecast.Pending
                let setTableFor (sport: Sport) (state: CardForecast.TableState) =
                    setTables (Map.add sport state (tables ()))

                let cardHandles = ref (ResizeArray<Scoreboard.CardHandle>())

                Solid.createRoot (fun dispose ->
                    Epoch.onDispose epoch (fun () -> dispose.Invoke())
                    let handles = Scoreboard.renderSlate mount games briefs tableFor userServices cbbOverlay zoneMaps
                    cardHandles.Value <- handles
                    // The Dossier reads the SAME live readings, services and tables the board does.
                    let briefMap = briefsByGame games briefs
                    let dossierStateOf (g: Game) =
                        handles |> Seq.tryFind (fun h -> h.Game.Id = g.Id) |> Option.map (fun h -> h.EffectiveState ()) |> Option.defaultValue (gameState g)
                    DossierView.setContext
                        { Games = games
                          BriefOf = fun g -> Map.tryFind g.Id briefMap
                          StateOf = dossierStateOf
                          Services = userServices
                          TableOf = fun sport -> tableFor sport
                          TeamStats = clashFeed
                          NbaLeaders = nbaSeasonFeed
                          Nfl = nflFeed
                          Standings = fun l -> standingsState () |> Map.tryFind l |> Option.defaultValue Splits.StandingsNotRead
                          Soccer = soccerFeed
                          College = collegeFeed
                          Cbb = fun () -> cbbOverlay
                          Cfb = fun () -> cfbOverlay
                          ZoneMapOf = CfbMap.mapFor zoneMaps
                          Fpl = fplFeed
                          BsdShotmap = bsdShotmapOf
                          BsdIncidents = bsdIncidentsOf
                          BsdRoster = bsdRosterOf
                          BsdMetadata = bsdMetadataOf
                          BsdReads = bsdReadsOf
                          MlsMetrics = mlsMetricsFeed
                          FplSetPieces = fplSetPieceFeed
                          Tournament = tournamentFeed
                          FifaRanking = fifaRankingOf
                          LiveWinProbOf = fun g -> handles |> Seq.tryFind (fun h -> h.Game.Id = g.Id) |> Option.bind (fun h -> h.LiveWinProb ())
                          Summary = summaryOf
                          Gio = gioOf
                          GioJournalism = gioJournalismOf
                          Want = fun g ->
                            wantSummary g
                            wantGio (dossierStateOf g) (startTimePassed g) g
                            wantGioJournalism (dossierStateOf g) g
                          PickemDay = fun () -> FieldDay.iso (FieldDay.ofIso payload.Date |> Option.defaultWith viewedDay)
                          OnPick = fun () ->
                            DossierView.refresh ()
                            onLivePanelsSync |> Option.iter (fun f -> f ()) }
                    match document.getElementById "panel-watch-free" with
                    | null -> ()
                    | wfMount ->
                        Solid.createEffect (fun () ->
                            BroadcastView.render wfMount games (userServices ()) (svcStorageErr ()) toggleService)
                    // The global My TV bar and the scoreboard's service-dependent pill follow the SAME signal as the Watch Free lens.
                    match document.getElementById "mytv-bar" with
                    | null -> ()
                    | barMount ->
                        Solid.createEffect (fun () ->
                            BroadcastView.renderMyTvBar barMount (userServices ()) (svcStorageErr ()) toggleService)
                    Solid.createEffect (fun () ->
                        userServices () |> ignore
                        Scoreboard.refilter ())
                    match document.getElementById "panel-attention" with
                    | null -> ()
                    | attnMount ->
                        Solid.createEffect (fun () ->
                            let snaps : Attention.LiveSnapshot list =
                                handles
                                |> Seq.map (fun h ->
                                    { Attention.Game = h.Game
                                      Attention.State = h.EffectiveState ()
                                      Attention.Reading = h.CurrentReading () })
                                |> Seq.toList
                            AttentionView.render attnMount snaps (userServices ()) Scoreboard.jumpToGame)
                    match document.getElementById "ambient-rail" with
                    | null -> ()
                    | ambMount ->
                        Solid.createEffect (fun () ->
                            pinTick () |> ignore
                            let snaps : Attention.LiveSnapshot list =
                                handles
                                |> Seq.map (fun h ->
                                    { Attention.Game = h.Game
                                      Attention.State = h.EffectiveState ()
                                      Attention.Reading = h.CurrentReading () })
                                |> Seq.toList
                            let preview =
                                selectedGame ()
                                |> Option.bind (fun id -> games |> List.tryFind (fun g -> g.Id = id))
                                |> Option.map (fun g ->
                                    let state = handles |> Seq.tryFind (fun h -> h.Game.Id = g.Id) |> Option.map (fun h -> h.EffectiveState ()) |> Option.defaultValue (gameState g)
                                    DossierView.previewCard g (userServices ()) state (briefsByGame games briefs |> Map.tryFind g.Id))
                            AmbientView.render ambMount games snaps (userServices ()) Scoreboard.jumpToGame preview)
                    if window.location.search.Contains "simulate=1" then
                        exposeForTesting handles)

                Scoreboard.setSlateDate payload.Date
                match document.getElementById "panel-desk-note" with
                | null -> ()
                | dn ->
                    Scoreboard.renderDeskBriefs dn games briefs
                    // The Skim and Stay Up follow the cards' live readings the way the ambient rail does: an effect over the same handles, so a close late game
                    // that flips the rail to "Stay up: YES" flips this strip too. Its own root, disposed with the epoch, because the briefs above are drawn once.
                    Solid.createRoot (fun dispose ->
                        Epoch.onDispose epoch (fun () -> dispose.Invoke())
                        Solid.createEffect (fun () ->
                            let snaps : Attention.LiveSnapshot list =
                                cardHandles.Value
                                |> Seq.map (fun h ->
                                    { Attention.Game = h.Game
                                      Attention.State = h.EffectiveState ()
                                      Attention.Reading = h.CurrentReading () })
                                |> Seq.toList
                            Scoreboard.appendEditorialSignals dn games snaps))
                    Scoreboard.appendMorningAfter dn games
                // The Edition (Lens 2): lead story, reader, debriefs. Follows the cards' live readings and the viewer's services like the rail does: its own root, disposed with the epoch.
                match document.getElementById "panel-edition", document.getElementById "panel-briefs", document.getElementById "panel-debriefs" with
                 | null, _, _ | _, null, _ | _, _, null -> ()
                 | edMount, brMount, dbMount ->
                    Solid.createRoot (fun dispose ->
                        Epoch.onDispose epoch (fun () -> dispose.Invoke())
                        Solid.createEffect (fun () ->
                            let snaps : Attention.LiveSnapshot list =
                                cardHandles.Value
                                |> Seq.map (fun h ->
                                    { Attention.Game = h.Game
                                      Attention.State = h.EffectiveState ()
                                      Attention.Reading = h.CurrentReading () })
                                |> Seq.toList
                            EditionView.render edMount brMount dbMount games briefs snaps (userServices ())))
                renderBriefCoverage games briefs
                match document.getElementById "my-slate" with
                | null -> ()
                | ms -> Scoreboard.renderMySlate ms games
                match document.getElementById "jump-bar" with
                | null -> ()
                | jb -> Scoreboard.renderJumpBar jb games
                match document.getElementById "sb-controls" with
                | null -> ()
                | sb -> Scoreboard.renderControls sb mount cardHandles.Value briefs
                match queryParam "game" with
                | Some gid ->
                    Scoreboard.jumpToGame gid
                    // `?game=` opens that game's Dossier (closing it clears the parameter).
                    DossierView.openGame gid
                | None -> ()

                // Keep Pick'em and Stats aligned with live CardHandle readings while preserving
                // ADR-002 (EffectiveState folds live readings without ever promoting a game to Final).
                let liveStates () =
                    cardHandles.Value
                    |> Seq.map (fun h -> h.Game.Id, h.EffectiveState ())
                    |> Map.ofSeq
                let payloadDay = FieldDay.ofIso payload.Date
                let pickemDay = payloadDay |> Option.defaultWith viewedDay

                // the NFL and soccer scouting rows read the same feeds and standings state the Dossier reads (consumers slices 1e and 3e)
                let statsMatchup () : StatsView.Matchup =
                    { Nfl = nflFeed ()
                      Soccer = soccerFeed ()
                      College = collegeFeed ()
                      Cbb = cbbOverlay
                      Cfb = cfbOverlay
                      Fpl = fplFeed ()
                      TeamStats = clashFeed ()
                      NbaLeaders = nbaSeasonFeed ()
                      MlsMetrics = mlsMetricsFeed ()
                      Standings = fun l -> standingsState () |> Map.tryFind l |> Option.defaultValue Splits.StandingsNotRead }
                let syncStats () =
                    match document.getElementById "panel-stats" with
                    | null -> ()
                    | sm -> StatsView.renderWithStates sm currentSchedule games (liveStates ()) (statsMatchup ())
                let syncPickemAndStats () =
                    let st = liveStates ()
                    match document.getElementById "panel-pickem" with
                    | null -> ()
                    | pm -> PickemView.renderWithStates pm pickemDay games (PickemView.currentSport ()) st
                    syncStats ()
                onLivePanelsSync <- Some syncPickemAndStats
                onStatsSync <- Some syncStats

                // The standings switcher (Lens 3): one pull per league, when its tab is shown or pressed, through the relay and this slate's epoch. A pinned capture reads nothing and says so.
                match document.getElementById "panel-tables" with
                | null -> ()
                | tm ->
                    TablesView.render tm games fetchTable
                    // The Dossier's "In the standings" reads the tables of the leagues that have a game on this slate (NBA's rows are already in its matchup block).
                    for league in Tables.all |> List.filter (fun l -> l <> Tables.Nba) do
                        if games |> List.exists (fun g -> g.Sport = Tables.sportOf league) then
                            fetchTable (Tables.route league)
                            |> Promise.iter (fun body ->
                                Epoch.commit epoch (fun () ->
                                    let state =
                                        match body |> Result.bind (Tables.build league games) with
                                        | Ok sections -> Splits.StandingsLoaded sections
                                        | Error why -> Splits.StandingsFailed why
                                    setStandingsState (Map.add league state (standingsState ()))
                                    // the NFL's games played, for Scout's Gate C, from the same memoised body (decoded again into typed rows: the Standings tab's sections hold text)
                                    if league = Tables.Nfl then
                                        setNflStandings (Some(body |> Result.bind Standings.nflFromString))
                                        onStatsSync |> Option.iter (fun sync -> sync ())
                                    DossierView.refresh ()))
                    // The soccer tables as typed rows, for each league with a game on this slate (`Soccer.leagueOf`), from the SAME memoised pull (`Soccer.route` is spelled as `Tables.route` and Gate F's pull are).
                    for key in games |> List.choose (fun g -> Soccer.leagueOf g.Sport) |> List.distinct do
                        fetchTable (Soccer.route key)
                        |> Promise.iter (fun body ->
                            Epoch.commit epoch (fun () ->
                                let known = match soccerFeed () with Soccer.Answered m -> m | Soccer.NotRead -> Map.empty
                                setSoccerFeed (Soccer.Answered(Map.add key (Soccer.tableOf body) known))
                                onStatsSync |> Option.iter (fun sync -> sync ())
                                DossierView.refresh ()))
                    // The college football and basketball tables as typed rows, ONCE per slate and only for a sport with a game on it (`College.tableKeyOf`); the basketball table is 6.1 MB. `fetchTable` is memoised
                    // by route, so a second look asks nothing, and a pinned capture reads nothing (its Error becomes a named `Failed`, never an empty table).
                    for key in games |> List.choose (fun g -> College.tableKeyOf g.Sport) |> List.distinct do
                        fetchTable (College.route key)
                        |> Promise.iter (fun body ->
                            Epoch.commit epoch (fun () ->
                                let known = match collegeFeed () with College.Answered m -> m | College.NotRead -> Map.empty
                                setCollegeFeed (College.Answered(Map.add key (College.tableOf key body) known))
                                onStatsSync |> Option.iter (fun sync -> sync ())
                                DossierView.refresh ()))
                    // Scout's Gate F: the tables of the English leagues with a game on this slate, from the SAME memoised pull the tab and the Dossier use (one request per table per slate).
                    for key in games |> List.choose (fun g -> Stakes.leagueOf g.Sport) |> List.distinct do
                        fetchTable (sprintf "/espn-standings/soccer/%s/standings" key)
                        |> Promise.iter (fun body ->
                            Epoch.commit epoch (fun () ->
                                let known = match stakesFeed () with Stakes.Answered m -> m | Stakes.NotRead -> Map.empty
                                setStakesFeed (Stakes.Answered(Map.add key (Stakes.tableOf body) known))))

                // The live score. A page pinned to a capture never polls: it must not reach the network.
                // The day asked is the day of the cards just drawn (`payloadDay`), not the URL's.
                match queryParam "data", payloadDay with
                | None, Some day -> startLivePoll epoch cardHandles.Value day
                | _ -> ()
                if (queryParam "data").IsSome then
                    setRefreshButtonVisible false
                    showLiveNow "Live now — not read on a pinned capture (a capture must not reach the network)" "pinned"

                // The model's forecast needs the table; nothing else on the page
                // does, so a slate with no modelled card spends no request. ONE
                // request per modelled competition on the slate, made now,
                // answered once. No timer and no retry: a failure is drawn on
                // the card and the next date navigation asks again, which is a
                // reader's action and not a clock's (ADR-002 Rule A).
                for sport in games |> List.map (fun g -> g.Sport) |> List.distinct |> List.filter CardForecast.isModelledSport do
                    match standingsUrlFor sport with
                    | None -> setTableFor sport (CardForecast.Unavailable "pinned capture has no table for this competition")
                    | Some url ->
                        Epoch.fetchText epoch FETCH_TIMEOUT_MS url
                        |> Promise.iter (fun result ->
                            Epoch.commit epoch (fun () ->
                                match result with
                                | Error why -> setTableFor sport (CardForecast.Unavailable why)
                                | Ok resp ->
                                    match Standings.fromString resp.Body with
                                    | Ok rows -> setTableFor sport (CardForecast.Loaded rows)
                                    | Error why -> setTableFor sport (CardForecast.Unavailable("unreadable — " + why))))
                // ── end standings request ───────────────────────────────────────

            // Scout's Gate B: the NBA's season totals and career totals (stats.nba.com via the relay, ADR-003), two pulls, once per slate load, only when the slate has an
            // NBA game. A pinned capture reads nothing and says so. A failure is a named `Failed`, never an empty list.
            if games |> List.exists (fun g -> g.Sport = Sport.NBA) then
                match queryParam "data", Milestones.seasonOf payload.Date with
                | Some _, _ ->
                    let pinned = Milestones.Failed "not fetched on a pinned capture"
                    setMilestoneFeed (Milestones.Answered(pinned, pinned))
                    setNbaSeasonFeed (Milestones.SeasonFailed "not fetched on a pinned capture")
                | None, None ->
                    let bad = Milestones.Failed(sprintf "the slate date %s is not an ISO date, so the season is unknown" payload.Date)
                    setMilestoneFeed (Milestones.Answered(bad, bad))
                    setNbaSeasonFeed (Milestones.SeasonFailed(sprintf "the slate date %s is not an ISO date, so the season is unknown" payload.Date))
                | None, Some season ->
                    let leaders = RELAY_BASE + "/nba-stats/leagueLeaders?LeagueID=00&PerMode=Totals&Scope=S&SeasonType=Regular+Season&StatCategory=PTS"
                    Epoch.fetchText epoch FETCH_TIMEOUT_MS (leaders + "&Season=" + season)
                    |> Promise.iter (fun seasonResult ->
                        let seasonBody = seasonResult |> Result.map (fun r -> r.Body)
                        Epoch.commit epoch (fun () ->
                            setNbaSeasonFeed (Milestones.seasonPlayersOf seasonBody)
                            DossierView.refresh ()
                            onStatsSync |> Option.iter (fun sync -> sync ()))
                        Epoch.fetchText epoch FETCH_TIMEOUT_MS (leaders + "&Season=All+Time&ActiveFlag=Yes")
                        |> Promise.iter (fun careerResult ->
                            Epoch.commit epoch (fun () ->
                                setMilestoneFeed (
                                    Milestones.ofBodies
                                        seasonBody
                                        (careerResult |> Result.map (fun r -> r.Body))))))

            // Scout's Gate C (a matchup clash): the NBA's standings with points for and against (ESPN) and the NHL's team summary with power-play and penalty-kill (NHL.com), both
            // through the relay, once per slate load and only when the slate has a game of that sport. A pinned capture reads nothing and says so; a failure is a named `Failed`.
            // Each table is read on its own and fails on its own.
            if games |> List.exists (fun g -> g.Sport = Sport.NBA || g.Sport = Sport.NHL) then
                let wantNba = games |> List.exists (fun g -> g.Sport = Sport.NBA)
                let wantNhl = games |> List.exists (fun g -> g.Sport = Sport.NHL)
                match queryParam "data", Clash.nhlSeasonIdOf payload.Date with
                | Some _, _ ->
                    let pinned = Clash.Failed "not fetched on a pinned capture"
                    setClashFeed (Clash.Answered(pinned, pinned))
                | None, seasonId ->
                    let notWanted = Error "not needed: no game of this sport on the slate"
                    let nbaPull =
                        if wantNba then Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + "/espn-standings/basketball/nba/standings")
                        else Promise.lift notWanted
                    let nhlPull =
                        match wantNhl, seasonId with
                        | false, _ -> Promise.lift notWanted
                        | true, None -> Promise.lift (Error(sprintf "the slate date %s is not an ISO date, so the season is unknown" payload.Date))
                        | true, Some id ->
                            Epoch.fetchText epoch FETCH_TIMEOUT_MS
                                (RELAY_BASE
                                 + "/nhl-stats/team/summary?isAggregate=false&isGame=false&sort="
                                 + Fable.Core.JS.encodeURIComponent """[{"property":"points","direction":"DESC"},{"property":"wins","direction":"DESC"},{"property":"teamId","direction":"ASC"}]"""
                                 + "&start=0&limit=50&cayenneExp="
                                 + Fable.Core.JS.encodeURIComponent (sprintf "gameTypeId=2 and seasonId<=%s and seasonId>=%s" id id))
                    nbaPull
                    |> Promise.iter (fun nbaResult ->
                        nhlPull
                        |> Promise.iter (fun nhlResult ->
                            Epoch.commit epoch (fun () ->
                                setClashFeed (
                                    Clash.ofBodies
                                        (nbaResult |> Result.map (fun r -> r.Body))
                                        (nhlResult |> Result.map (fun r -> r.Body)))
                                // a Dossier opened before the stats arrived (`?game=` on load) shows them now
                                DossierView.refresh ()
                                onStatsSync |> Option.iter (fun sync -> sync ()))))

            // The NFL's Dossier blocks (`Nfl.fs`): the six nflverse files through the relay, once per slate load and only when the slate has an NFL game; the other sports spend nothing. A pinned
            // capture reads nothing and says so in every source; each file fails on its own, named. No timer and no retry: the next date navigation asks again, which is a reader's action (ADR-002 Rule A).
            if games |> List.exists (fun g -> g.Sport = Sport.NFL) then
                match queryParam "data" with
                | Some _ -> setNflFeed Nfl.pinned
                | None ->
                    let pull (file: string) =
                        promise {
                            let! r = Epoch.fetchText epoch FETCH_TIMEOUT_MS (RELAY_BASE + "/nflverse/" + file)
                            return r |> Result.map (fun resp -> resp.Body)
                        }
                    // all six requests are in flight before the first is awaited
                    let season = pull "team_epa.json"
                    let recent = pull "team_epa_recent.json"
                    let passing = pull "ngs-passing.json"
                    let rushing = pull "ngs-rushing.json"
                    let receiving = pull "ngs-receiving.json"
                    let injuries = pull "nfl-injuries.json"
                    promise {
                        let! a = season
                        let! b = recent
                        let! c = passing
                        let! d = rushing
                        let! e = receiving
                        let! f = injuries
                        Epoch.commit epoch (fun () ->
                            setNflFeed (Nfl.ofBodies a b c d e f)
                            onStatsSync |> Option.iter (fun sync -> sync ())
                            DossierView.refresh ())
                    }
                    |> ignore

            // Fantasy Premier League's squad numbers (`Fpl.fs`): one pull of `/fpl/bootstrap-static` through the relay, once per slate load and only when the slate has a Premier League game; the other
            // sports spend nothing. A pinned capture reads nothing and says so. A failure is a named `Answered(Error ...)`. No timer and no retry: the next date navigation asks again (ADR-002 Rule A).
            if games |> List.exists (fun g -> g.Sport = Sport.EPL) then
                match queryParam "data" with
                | Some _ ->
                    setFplFeed Fpl.pinned
                    setFplSetPieceFeed SoccerIntel.setPiecePinned
                | None ->
                    fetchTable "/fpl/bootstrap-static"
                    |> Promise.iter (fun r ->
                        Epoch.commit epoch (fun () ->
                            setFplFeed (Fpl.Answered(r |> Result.bind Fpl.ofString))
                            onStatsSync |> Option.iter (fun sync -> sync ())
                            DossierView.refresh ()))
                    fetchTable "/fpl/set-piece-notes"
                    |> Promise.iter (fun r ->
                        Epoch.commit epoch (fun () ->
                            setFplSetPieceFeed (SoccerIntel.SetPieceAnswered(r |> Result.bind SoccerIntel.decodeSetPieceNotes))
                            DossierView.refresh ()))

            if games |> List.exists (fun g -> g.Sport = Sport.MLS) then
                match queryParam "data" with
                | Some _ -> setMlsMetricsFeed SoccerIntel.mlsPinned
                | None ->
                    fetchTable "/mls/stats/team-metrics"
                    |> Promise.iter (fun r ->
                        Epoch.commit epoch (fun () ->
                            setMlsMetricsFeed (SoccerIntel.MlsAnswered(r |> Result.bind SoccerIntel.decodeMlsMetrics))
                            onStatsSync |> Option.iter (fun sync -> sync ())
                            DossierView.refresh ()))

            if games |> List.exists (fun g -> g.Sport = Sport.FIFAWorldCup) then
                match queryParam "data" with
                | Some _ -> setTournamentFeed SoccerIntel.tournamentPinned
                | None ->
                    fetchTable "/wc/standings"
                    |> Promise.iter (fun r ->
                        Epoch.commit epoch (fun () ->
                            setTournamentFeed (SoccerIntel.TournamentAnswered(r |> Result.bind SoccerIntel.decodeGroupStandings))
                            DossierView.refresh ()))

            let payloadDay = FieldDay.ofIso payload.Date
            let pickemDay = payloadDay |> Option.defaultWith viewedDay

            // The order of the three pick panels (owner, 2026-12-17): Field's Pick, then Scout's Pick, then Deep Cuts, and a game in a higher one cannot be in a lower one.
            // Field's Pick arrives from its own route below; until it does (or if it never does: the route failed, or no pick that day) nothing is excluded above Scout's Pick.
            let fieldPickId, setFieldPickId = Solid.createSignal (None: string option)
            let fieldExcluded () : Set<string> = fieldPickId () |> Option.toList |> Set.ofList
            let seriesEntries =
                match payload.Series with
                | Present rows -> List.length rows
                | Absent | EmptyOrFailed -> 0

            // A day that is OVER cannot have its picks computed by the page: it drops every finished game. For such a day Scout's Pick and Deep Cuts show the picks SAVED for it (outbox/picks, copied
            // into the site by build-site.mjs): the one recorded from the page that morning, else the v2 reconstruction (MLB's missing broadcasts filled), else the v1 reconstruction. None = not read yet, Some None = nothing was saved for the day.
            let isPastDay = payloadDay |> Option.exists (fun d -> FieldDay.isBefore d (FieldDay.today ()))
            let savedDay, setSavedDay = Solid.createSignal (None: PicksArchive.Archived option option)
            if isPastDay then
                let dayIso = payloadDay |> Option.map FieldDay.iso |> Option.defaultValue payload.Date
                // recorded (what the page said that morning), else the v3 reconstruction (the archive after the relay's streams backfill), else v2 (MLB's missing broadcasts filled), else v1
                let fetchReconstructed (path: string) (onMiss: unit -> unit) =
                    Epoch.fetchText epoch FETCH_TIMEOUT_MS path
                    |> Promise.iter (fun reconstructedResult ->
                        Epoch.commit epoch (fun () ->
                            match reconstructedResult |> Result.bind (fun r -> PicksArchive.decodeReconstructed r.Body) with
                            | Ok a -> setSavedDay (Some(Some a))
                            | Error _ -> onMiss ()))
                Epoch.fetchText epoch FETCH_TIMEOUT_MS (sprintf "./picks/%s.json" dayIso)
                |> Promise.iter (fun recordedResult ->
                    Epoch.commit epoch (fun () ->
                        match recordedResult |> Result.bind (fun r -> PicksArchive.decodeRecorded r.Body) with
                        | Ok a -> setSavedDay (Some(Some a))
                        | Error _ ->
                            fetchReconstructed (sprintf "./picks/reconstructed-v3/%s.json" dayIso) (fun () ->
                                fetchReconstructed (sprintf "./picks/reconstructed-v2/%s.json" dayIso) (fun () ->
                                    fetchReconstructed (sprintf "./picks/reconstructed/%s.json" dayIso) (fun () -> setSavedDay (Some None))))))

            // Which tier each game is on, chipped on its card and in its Dossier (owner, 2026-12-18). Today's are the page's own choices, in the owner's order; a past day's are the saved ones.
            Solid.createRoot (fun dispose ->
                Epoch.onDispose epoch (fun () -> dispose.Invoke())
                Solid.createEffect (fun () ->
                    let tiers =
                        if isPastDay then
                            match savedDay () with
                            | Some(Some a) -> PicksArchive.tiersOf a
                            | _ -> Map.empty
                        else
                            let feeds = scoutFeeds ()
                            let fieldEx = fieldExcluded ()
                            let scoutId = match Scout.chooseScoutExcludingWith fieldEx feeds games seriesEntries with Scout.Chosen c -> Some c.Choice.Id | _ -> None
                            let board = DeepCuts.boardExcludingWith (Set.union fieldEx (scoutId |> Option.toList |> Set.ofList)) feeds payload.Date games seriesEntries
                            let deep = [ for r in board.Windows do match r.Outcome with Scout.Chosen c -> yield r.Window.Label, c.Choice.Id | _ -> () ]
                            PickTier.assign (fieldPickId ()) scoutId deep
                    PickView.applyTierChips tiers
                    DossierView.refresh ()))

            // Scout's Pick runs on the SAME payload the slate came from — its
            // gates read game fields, not a separate endpoint.
            match document.getElementById "panel-scout-pick" with
            | null -> ()
            | mount ->
                // The watch links follow `My services` the way the cards and the ambient rail do: an effect over the same signal, its own root disposed with the epoch.
                Solid.createRoot (fun dispose ->
                    Epoch.onDispose epoch (fun () -> dispose.Invoke())
                    if isPastDay then
                        Solid.createEffect (fun () -> match savedDay () with Some saved -> PickView.renderSavedScoutPick mount games saved | None -> ())
                    else
                        Solid.createEffect (fun () -> PickView.renderScoutPickWith mount (userServices ()) (scoutFeeds ()) (fieldExcluded ()) games seriesEntries))

            // Deep Cuts: the same payload, one Scout's choice per window of the day.
            match document.getElementById "panel-deep-cuts" with
            | null -> ()
            | mount ->
                Solid.createRoot (fun dispose ->
                    Epoch.onDispose epoch (fun () -> dispose.Invoke())
                    if isPastDay then
                        Solid.createEffect (fun () -> match savedDay () with Some saved -> PickView.renderSavedDeepCuts mount games saved | None -> ())
                    else
                        Solid.createEffect (fun () ->
                            // Scout's Pick is chosen the same way the Scout panel chooses it (same feeds, same exclusion), so the game it names is the one Deep Cuts leaves out.
                            let feeds = scoutFeeds ()
                            let scoutId =
                                match Scout.chooseScoutExcludingWith (fieldExcluded ()) feeds games seriesEntries with
                                | Scout.Chosen c -> Some c.Choice.Id
                                | _ -> None
                            let excluded = Set.union (fieldExcluded ()) (scoutId |> Option.toList |> Set.ofList)
                            PickView.renderDeepCutsWith mount (userServices ()) feeds excluded payload.Date games seriesEntries))

            // Field's Pick comes from a DIFFERENT route — the analytics
            // newspaper bundle, not /context/date — so it is fetched separately
            // and its failure must not take the slate down with it.
            match document.getElementById "panel-field-pick" with
            | null -> ()
            | mount ->
                let pickUrl =
                    match queryParam "data" with
                    | Some _ -> "./data/pick-2026-07-07.json"
                    | None -> RELAY_PICK + (payloadDay |> Option.map FieldDay.iso |> Option.defaultValue payload.Date)
                Epoch.fetchText epoch FETCH_TIMEOUT_MS pickUrl
                |> Promise.iter (fun result ->
                    Epoch.commit epoch (fun () ->
                        let textResult = result |> Result.map (fun r -> r.Body)
                        let outcome = Pick.resolveFetchOutcome textResult
                        setFieldPickId (match outcome with Pick.Picked board -> Some board.Leader.GameId | _ -> None)
                        Solid.createRoot (fun dispose ->
                            Epoch.onDispose epoch (fun () -> dispose.Invoke())
                            Solid.createEffect (fun () -> PickView.renderFieldPickWith mount games (userServices ()) outcome))))

            // Pick'em runs on the same slate, and needs the date for storage
            // keying — the viewer's picks belong to the day they were made.
            match document.getElementById "panel-pickem" with
            | null -> ()
            | mount -> PickemView.render mount pickemDay games None

            let renderStats (schedule: Schedule.ScheduledGame list) =
                currentSchedule <- schedule
                match onLivePanelsSync with
                | Some sync -> sync ()
                | None ->
                    match document.getElementById "panel-stats" with
                    | null -> ()
                    | mount -> StatsView.render mount schedule games

            renderStats []

            match queryParam "data", payloadDay with
            | None, Some day ->
                if Desk.hasSport Sport.MLB games then
                    Schedule.fetchSlate epoch day
                    |> Promise.iter (fun outcome ->
                        Epoch.commit epoch (fun () ->
                            match outcome with
                            | Ok [] -> report "schedule" "no MLB games scheduled for this date"
                            | Ok scheduled ->
                                report "schedule" (sprintf "%d scheduled game(s) decoded" (List.length scheduled))
                                renderStats scheduled
                            | Error e -> reportFailed "schedule" (sprintf "schedule unavailable — %s" e)))
                else
                    report "schedule" "no MLB games on this slate"
            | _ -> ()

            weatherVenues <- games |> List.choose (fun g -> g.Venue) |> List.distinct
            weatherLoaded <- false

            if (queryParam "data").IsSome then
                match document.getElementById "panel-weather" with
                | null -> ()
                | mount when not weatherLoaded -> mount.setAttribute ("data-collapse", "not fetched on a pinned capture")
                | _ -> ()
            else
                match Weather.eligibilityFor (FieldDay.today ()) payloadDay with
                | Weather.CurrentApplies -> loadWeatherOnce epoch
                | Weather.NotTodaysSlate(slateIso, today) ->
                    match document.getElementById "panel-weather" with
                    | null -> ()
                    | mount -> WeatherView.renderNotToday mount slateIso today

            syncDraw ()
    }


let private wireDateNav () =
    let pinned = (queryParam "data").IsSome

    let goTo (day: FieldDay.FieldDay) =
        let query = Desk.withQueryParam window.location.search "date" (FieldDay.iso day)
        window.history.pushState (null, "", window.location.pathname + query)
        window.scrollTo (0.0, 0.0)
        start () |> Promise.start

    let bind (id: string) (handler: unit -> unit) =
        match document.getElementById id with
        | null -> ()
        | node ->
            if pinned then node.setAttribute("disabled", "true")
            else node.addEventListener ("click", fun _ -> handler ())

    bind "prev-day" (fun () -> goTo (FieldDay.shift -1 (viewedDay ())))
    bind "next-day" (fun () -> goTo (FieldDay.shift 1 (viewedDay ())))
    bind "today" (fun () -> goTo (FieldDay.today ()))

    match document.getElementById "date-picker" with
    | null -> ()
    | picker ->
        if pinned then
            picker.setAttribute ("disabled", "true")
        else
            picker?value <- viewedDate ()
            picker.addEventListener ("change", fun _ ->
                let picked = string picker?value
                match FieldDay.ofIso picked with
                | Some day when day <> viewedDay () -> goTo day
                | _ -> ())

    DrawView.setOnClose closeDraw

    window.addEventListener ("popstate", fun _ -> start () |> Promise.start)

    if pinned then
        report "viewed-date" "pinned to a committed capture"
    else
        report "viewed-date" (viewedDate ())

/// The masthead `My TV (N)` button opens and closes the bar (the popover's contents and the count are `BroadcastView.renderMyTvBar`, drawn per slate); Escape closes it.
let private wireMyTv () =
    match document.getElementById "mytv-toggle", document.getElementById "mytv-bar" with
    | null, _ | _, null -> ()
    | btn, bar ->
        let setOpen (o: bool) =
            if o then bar.removeAttribute "hidden" else bar.setAttribute ("hidden", "")
            btn.setAttribute ("aria-expanded", if o then "true" else "false")
        btn.addEventListener ("click", fun _ -> setOpen (bar.hasAttribute "hidden"))
        document.addEventListener ("keydown", fun ev -> if string ev?key = "Escape" && not (bar.hasAttribute "hidden") then setOpen false)

/// THE SPOILER SHIELD (masthead `#shield-toggle`, the scoreboard's own "Hide scores", the ribbon). One state, `html[data-shield]`, which the stylesheet masks every score surface
/// by; `#desk.is-spoiler-free` is kept in step so the per-card Reveal that already exists keeps working. Defaults OFF, remembered in localStorage (a reload mid tape-delay
/// must not spoil), and a storage that refuses is not an error: the switch works for the session.
let private applyShield (on: bool) =
    let root = document.documentElement
    root.setAttribute ("data-shield", if on then "on" else "off")
    match document.getElementById "desk" with
    | null -> ()
    | desk -> if on then desk.classList.add "is-spoiler-free" else desk.classList.remove "is-spoiler-free"
    for id in [ "shield-toggle"; "sb-spoiler-toggle" ] do
        match document.getElementById id with
        | null -> ()
        | btn ->
            btn.setAttribute ("aria-pressed", if on then "true" else "false")
            if id = "shield-toggle" then btn.textContent <- Shield.buttonText on
            else btn.textContent <- if on then "Scores: Hidden" else "Hide scores"
    match document.getElementById "shield-ribbon" with
    | null -> ()
    | ribbon ->
        ribbon.textContent <- (if on then Shield.ribbonText else "")
        if on then ribbon.removeAttribute "hidden" else ribbon.setAttribute ("hidden", "")

let private setShield (on: bool) =
    applyShield on
    (try window.localStorage.setItem (Shield.STORAGE_KEY, Shield.encode on) with _ -> ())

let private wireShield () =
    let stored = try Shield.parseStored (window.localStorage.getItem Shield.STORAGE_KEY) with _ -> false
    applyShield stored
    Scoreboard.shieldHook <- setShield
    match document.getElementById "shield-toggle" with
    | null -> ()
    | btn -> btn.addEventListener ("click", fun _ -> setShield (document.documentElement.getAttribute "data-shield" <> "on"))

/// THE COMMAND PALETTE (Cmd/Ctrl-K, or the masthead button). `Finder.search` decides the rows; this is the dialog: arrow keys move, Enter chooses, Escape and a click
/// on the backdrop close, and focus goes back to where it was. Choosing a game switches to the Board and jumps to its card; a lens switches lens; a draw opens in place
/// (the Board); the shield row flips the Spoiler Shield. The digit keys are left alone while it is open (`Lens.shortcutLens`' drawer rule) and it opens from anywhere,
/// even from a field.
let private wireFinder () =
    let modal = document.getElementById "cmd-modal"
    let input = document.getElementById "cmd-input" :?> Browser.Types.HTMLInputElement
    let list = document.getElementById "cmd-list"
    if not (isNull modal) && not (isNull input) && not (isNull list) then
        let mutable rows : Finder.Item list = []
        let mutable active = 0
        let mutable opener : Browser.Types.HTMLElement = null
        let isFreeOta (g: Game) = (Broadcast.resolveGame Set.empty g).IsFreeOTA
        let draws () =
            match Map.tryFind LiveSources.BsdTennis liveSourceStates with
            | Some st -> LiveSources.allTournaments st |> List.map (fun t -> (t.Id, t.Name))
            | None -> []
        let isOpen () = not (modal.hasAttribute "hidden")
        let close () =
            modal.setAttribute ("hidden", "")
            if not (isNull opener) then opener.focus ()
        let choose (item: Finder.Item) =
            close ()
            match item with
            | Finder.GameItem g ->
                // A game chosen from the palette opens its Dossier (owner 2026-11-30); the board behind it is switched to and scrolled to the card.
                setLens Lens.Board
                Scoreboard.jumpToGame g.Id
                Scoreboard.inspectHook g.Id
            | Finder.LensItem l -> setLens l
            | Finder.DrawItem(id, _) -> openDraw id
            | Finder.ShieldItem on -> setShield (not on)
        let paint () =
            list.innerHTML <- ""
            if rows.IsEmpty then
                let li = document.createElement "li"
                li.className <- "cmd__empty"
                li.textContent <- "Nothing matches. Try a team, a sport, a network, or OTA."
                list.appendChild li |> ignore
            rows |> List.iteri (fun i item ->
                let li = document.createElement "li"
                li.setAttribute ("role", "option")
                li.setAttribute ("aria-selected", if i = active then "true" else "false")
                li.className <- if i = active then "cmd__row cmd__row--on" else "cmd__row"
                let chip = document.createElement "span"
                chip.className <- "cmd__kind"
                chip.textContent <- Finder.kind item
                let text = document.createElement "span"
                text.textContent <- Finder.label item
                li.appendChild chip |> ignore
                li.appendChild text |> ignore
                li.addEventListener ("click", fun _ -> choose item)
                list.appendChild li |> ignore)
        let refresh () =
            rows <- Finder.search input.value isFreeOta finderGames (draws ()) (document.documentElement.getAttribute "data-shield" = "on")
            active <- 0
            paint ()
        let openIt () =
            opener <- document.activeElement :?> Browser.Types.HTMLElement
            modal.removeAttribute "hidden"
            input.value <- ""
            refresh ()
            input.focus ()
        input.addEventListener ("input", fun _ -> refresh ())
        input.addEventListener ("keydown", fun ev ->
            match string ev?key with
            | "ArrowDown" -> ev?preventDefault (); (if not rows.IsEmpty then active <- (active + 1) % rows.Length); paint ()
            | "ArrowUp" -> ev?preventDefault (); (if not rows.IsEmpty then active <- (active + rows.Length - 1) % rows.Length); paint ()
            | "Enter" -> ev?preventDefault (); (if not rows.IsEmpty then choose (List.item active rows))
            | _ -> ())
        modal.addEventListener ("click", fun ev -> if obj.ReferenceEquals(ev?target, modal) then close ())
        document.addEventListener ("keydown", fun ev ->
            let key = (string ev?key).ToLowerInvariant()
            if (unbox<bool> ev?metaKey || unbox<bool> ev?ctrlKey) && key = "k" then
                ev?preventDefault ()
                if isOpen () then close () else openIt ()
            elif key = "escape" && isOpen () then close ())
        match document.getElementById "cmd-open" with
        | null -> ()
        | btn -> btn.addEventListener ("click", fun _ -> openIt ())

/// The theme toggle (masthead `#theme-toggle`). The first paint is already right: CSS follows `prefers-color-scheme`, and an
/// inline script from `scripts/build-site.mjs` applies a stored choice before the page paints. This only flips and stores the
/// choice; storage that refuses (private mode, blocked) leaves the toggle working for the session and is not an error.
let private wireThemeToggle () =
    let root = document.documentElement
    let effective () : Palette.Theme =
        match Palette.parseStoredTheme (root.getAttribute "data-theme") with
        | Some t -> t
        | None ->
            if unbox<bool> (window?matchMedia("(prefers-color-scheme: dark)")?matches) then Palette.Evening
            else Palette.Daylight
    match document.getElementById "theme-toggle" with
    | null -> ()
    | btn ->
        let paint () =
            match effective () with
            | Palette.Daylight ->
                btn.textContent <- "☾ Dark"
                btn.setAttribute ("aria-label", "Switch to the dark theme")
            | Palette.Evening ->
                btn.textContent <- "☀ Light"
                btn.setAttribute ("aria-label", "Switch to the light theme")
        paint ()
        // The OS can change while the page is open; the label must not go on offering the theme the page is already in.
        window?matchMedia("(prefers-color-scheme: dark)")?addEventListener("change", fun _ -> paint ()) |> ignore
        btn.addEventListener ("click", fun _ ->
            let next = match effective () with | Palette.Daylight -> Palette.Evening | Palette.Evening -> Palette.Daylight
            root.setAttribute ("data-theme", Palette.themeAttr next)
            (try window.localStorage.setItem (Palette.themeStorageKey, Palette.themeAttr next) with _ -> ())
            paint ())

/// The lens nav, the 1-4 keys, and in-page links into another lens's section. The keys are left alone while typing, with a modifier held, and while the game drawer is
/// open (`Lens.shortcutLens`); the drawer is Phase D, so until it exists that is a check for an element that is not there yet.
let private wireLenses () =
    let nav = document.querySelectorAll "#lens-nav [data-lens]"
    for i in 0 .. int nav.length - 1 do
        let b = nav.[i] :?> Browser.Types.HTMLElement
        b.addEventListener ("click", fun _ ->
            match Lens.ofKey (b.getAttribute "data-lens") with
            | Some l -> setLens l
            | None -> ())
    document.addEventListener ("keydown", fun ev ->
        let target = ev?target
        let tag = (string target?tagName).ToLowerInvariant()
        let inField = tag = "input" || tag = "textarea" || tag = "select" || unbox<bool> target?isContentEditable
        let modifier = unbox<bool> ev?metaKey || unbox<bool> ev?ctrlKey || unbox<bool> ev?altKey
        let drawer = document.getElementById "inspector-drawer"
        let palette = document.getElementById "cmd-modal"
        let drawerOpen =
            (not (isNull drawer) && not (drawer.hasAttribute "hidden")) || (not (isNull palette) && not (palette.hasAttribute "hidden"))
        match Lens.shortcutLens (string ev?key) inField modifier drawerOpen with
        | Some l -> setLens l
        | None -> ())
    // An in-page link (#panel-..., a sport anchor, a card) to something in another lens switches to that lens first, then the browser scrolls to it. The lens of the target
    // is the lens of its nearest section ancestor, so a sport group or a card on the board needs no table of its own.
    document.addEventListener ("click", fun ev ->
        let anchor = (ev?target : Browser.Types.HTMLElement)?closest "a[href^='#']"
        if not (isNull anchor) then
            let id = (string (anchor?getAttribute "href")).Substring 1
            let mutable node = document.getElementById id
            let mutable found : Lens.Lens option = None
            while found.IsNone && not (isNull node) do
                found <- Lens.lensOfSection node.id
                node <- node.parentElement
            match found with
            | Some l when Lens.key l <> document.documentElement.getAttribute "data-lens" -> setLens l
            | _ -> ())
    Scoreboard.beforeJump <- fun () -> if currentLens () <> Lens.Board then setLens Lens.Board
    window.addEventListener ("popstate", fun _ -> applyLens (currentLens ()))
    applyLens (currentLens ())

wireDateNav ()
wireLenses ()
Scoreboard.inspectHook <- DossierView.openGame
DossierView.onSelected <- setSelectedGame
DossierView.wireKeys ()
wireMyTv ()
wireShield ()
wireFinder ()
wireThemeToggle ()
wireLiveRefresh ()
start () |> Promise.start
