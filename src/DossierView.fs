module DossierView

open System
open Browser
open Browser.Types
open Fable.Core.JsInterop
open Desk
open Units

// THE GAME DOSSIER (owner 2026-11-30): a slide-over (a full-screen sheet under 640 px) with four tabs, opened from a card's Inspect button, the rail's Full Dossier button, One to Watch,
// the command palette or `?game=`. It is an OVERLAY, so opening it moves no card on the board; `Dossier.fs` holds every rule that can be proved without a browser (which tabs a game has,
// how Prev/Next wraps, what the URL says), and this file only draws them.
//
// What it never does: show a drama figure for a game that is not final (a live or upcoming game shows `Dossier.sealedNote` where the debrief would be), invent a block for a fact that is
// absent (an empty block is not drawn and a tab with nothing to say is not offered), or fetch anything on its own (the lineup is asked for by a button, once, like the card's).

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

/// What the Dossier reads from the page. Set by Program.fs whenever a slate renders, and closed over the live signals (state, services, tables), so the Dossier shows the same reading
/// the board does.
type Context =
    { Games: Game list
      BriefOf: Game -> Brief option
      StateOf: Game -> GameState
      Services: unit -> Set<Broadcast.Service>
      TableOf: Sport -> CardForecast.TableState
      /// The team-stat feeds Scout's Gate C reads; the Matchup block draws from them.
      TeamStats: unit -> Clash.Feed
      /// NBA season player leaders (stats.nba.com leagueLeaders) for team PTS/REB/AST leaders.
      NbaLeaders: unit -> Milestones.SeasonFeed
      /// The nflverse feeds the NFL blocks of the Overview read (`Nfl.fs`); `Nfl.NotRead` until the page has asked.
      Nfl: unit -> Nfl.Feed
      /// What the page has read of each league's table (the Standings tab's own decoded tables), for the "In the standings" block.
      Standings: Tables.League -> Splits.StandingsState
      /// The soccer league tables as typed rows (`Soccer.fs`), which place a game's clubs by their ESPN team ids; `Soccer.NotRead` until the page has asked.
      Soccer: unit -> Soccer.Feed
      /// The college football and basketball tables as typed rows (`College.fs`), placed by ESPN team id; `College.NotRead` until the page has been asked (once per slate, only for a sport with a game on it).
      College: unit -> College.Feed
      /// The college basketball board's vendor values and ESPN's poll ranks (`Cbb.fs`), read once per slate before the slate is drawn; `Cbb.notServed` when there was no CBB game or the page is pinned.
      Cbb: unit -> Cbb.Overlay
      /// The college football board's vendor values (`Cfb.fs`), read once per slate; `Cfb.notServed` when there was no CFB game or the page is pinned.
      Cfb: unit -> Cfb.Overlay
      /// The zone map made for a game (`CfbMap.mapFor` over the maps the slate read), or none.
      ZoneMapOf: Game -> CfbMap.GameMap option
      /// Fantasy Premier League's squad numbers (`Fpl.fs`) for a Premier League game; `Fpl.NotRead` until the page has asked.
      Fpl: unit -> Fpl.Feed
      /// BSD match shotmap/stats/momentum for a game with `BsdEventId`.
      BsdShotmap: Game -> SoccerMatch.FeedState<SoccerMatch.BsdShotmap>
      /// BSD match incidents (goals, cards, substitutions) for a game with `BsdEventId`.
      BsdIncidents: Game -> SoccerMatch.FeedState<SoccerMatch.Incident list>
      /// BSD lineup roster (`playerId -> (shortName, position)`) for live shooter & unit resolution.
      BsdRoster: Game -> SoccerMatch.FeedState<Map<int, string * string option>>
      /// BSD match metadata (`jerseys` confirmed kit colours and `funfacts`) for a game with `BsdEventId`.
      BsdMetadata: Game -> SoccerMatch.FeedState<SoccerMatch.MatchMetadata>
      /// Where and when the shot and incident bodies were read, once both have been.
      BsdReads: Game -> MatchChange.Reads option
      /// MLS season attack profile (`/mls/stats/team-metrics`).
      MlsMetrics: unit -> SoccerIntel.MlsFeed
      /// FPL set-piece taker notes (`/fpl/set-piece-notes`).
      FplSetPieces: unit -> SoccerIntel.SetPieceFeed
      /// Reusable international tournament group standings.
      Tournament: unit -> SoccerIntel.TournamentFeed
      /// FIFA men's ranking by team name.
      FifaRanking: string -> SoccerIntel.FifaFeed
      /// Live win probability from `/v2/games` when in progress; `None` falls back to pre-game market odds.
      LiveWinProbOf: Game -> LiveFeed.LiveWinProb option
      /// What the page has read of one game's ESPN match summary (its last five games and head-to-head); `EspnSummary.NotRead` until the game's Dossier has been opened.
      Summary: Game -> EspnSummary.Feed
      /// What the page has read of one game's Game Intelligence Object (`/v2/gio`); `Gio.NotRead` until the game's Dossier has been opened.
      Gio: Game -> Gio.Feed
      /// Archive-backed nimble journalism & click-for-claim receipts (`/v2/gio/journalism`); `GioJournalism.NotRead` until opened.
      GioJournalism: Game -> GioJournalism.Feed
      /// Called when the Dossier shows a game: the page reads what that game needs (its summary), once. Idempotent: it is called again on every redraw.
      Want: Game -> unit
      /// The slate's date (ISO), the key the Pick'em panel stores this day's picks under.
      PickemDay: unit -> string
      /// Called after a pick is changed here, so the Pick'em panel and this drawer both redraw from the one storage.
      OnPick: unit -> unit }

let private emptyContext : Context =
    { Games = []
      BriefOf = fun _ -> None
      StateOf = gameState
      Services = fun () -> Set.empty
      TableOf = fun _ -> CardForecast.Unavailable "no slate yet"
      TeamStats = fun () -> Clash.NotRead
      NbaLeaders = fun () -> Milestones.SeasonNotRead
      Nfl = fun () -> Nfl.NotRead
      Standings = fun _ -> Splits.StandingsNotRead
      Soccer = fun () -> Soccer.NotRead
      College = fun () -> College.NotRead
      Cbb = fun () -> Cbb.notServed
      Cfb = fun () -> Cfb.notServed
      ZoneMapOf = fun _ -> None
      Fpl = fun () -> Fpl.NotRead
      BsdShotmap = fun _ -> SoccerMatch.NotRead
      BsdIncidents = fun _ -> SoccerMatch.NotRead
      BsdRoster = fun _ -> SoccerMatch.NotRead
      BsdMetadata = fun _ -> SoccerMatch.NotRead
      BsdReads = fun _ -> None
      MlsMetrics = fun () -> SoccerIntel.MlsNotRead
      FplSetPieces = fun () -> SoccerIntel.SetPieceNotRead
      Tournament = fun () -> SoccerIntel.TournamentNotRead
      FifaRanking = fun _ -> SoccerIntel.FifaNotRead
      LiveWinProbOf = fun _ -> None
      Summary = fun _ -> EspnSummary.NotRead
      Gio = fun _ -> Gio.NotRead
      GioJournalism = fun _ -> GioJournalism.NotRead
      Want = ignore
      PickemDay = fun () -> ""
      OnPick = ignore }

let mutable private ctx : Context = emptyContext
let setContext (c: Context) = ctx <- c

/// The game open in the drawer, if any.
let mutable private current : string option = None
let mutable private currentTab : Dossier.Tab = Dossier.Overview
/// Called after the open game changes (Program.fs re-draws the rail's preview from it).
let mutable onSelected : string option -> unit = ignore

let private gameOf (id: string) : Game option = ctx.Games |> List.tryFind (fun g -> g.Id = id)

let private forecastLine (g: Game) : CardForecast.CardLine =
    CardForecast.lineFor DateTimeOffset.UtcNow g (ctx.StateOf g) (ctx.TableOf g.Sport)

let private hasMarket (g: Game) : bool =
    (match winProbability g with NoWinProbability -> false | _ -> true)
    || (Scoreboard.oddsText g <> "no odds" && not ((Scoreboard.oddsText g).StartsWith "ODDS MALFORMED"))
    || (match forecastLine g with CardForecast.NoLine -> false | _ -> true)

let private hasOfficials (g: Game) : bool =
    match ctx.Summary g with
    | EspnSummary.Read s -> not (List.isEmpty s.Officials)
    | _ -> false

let private facts (g: Game) : Dossier.Facts =
    { HasMarket = hasMarket g
      HasLineup = (match Scoreboard.lineupStateOf g with Scoreboard.Joined _ -> true | _ -> false)
      HasVenue = (match g.Venue with Some v -> v.Trim() <> "" | None -> false) || hasOfficials g
      HasAvailability = (g.Sport = Sport.NFL) }

// ── the pieces ─────────────────────────────────────────────────────────

/// The win probability as a proportional bar (two segments, or three for a soccer market with its draw), with the same words the card prints beneath it. Nothing at all when
/// there are no prices: an empty bar would be a claim.
let probBar (g: Game) : HTMLElement option =
    let pc (p: float<prob>) = float (toPct p)
    let segments, text =
        match ctx.LiveWinProbOf g with
        | Some wp ->
            let segs =
                match wp.Draw with
                | Some d -> [ ("home", wp.HomeWin * 100.0); ("draw", d * 100.0); ("away", wp.AwayWin * 100.0) ]
                | None -> [ ("home", wp.HomeWin * 100.0); ("away", wp.AwayWin * 100.0) ]
            Some segs, formatLiveWinProb g wp.HomeWin wp.Draw wp.AwayWin
        | None ->
            let segs =
                match winProbability g with
                | TwoWayWP tw -> Some [ ("home", pc (Market.twoWayHome tw)); ("away", pc (Market.twoWayAway tw)) ]
                | ThreeWayWP m -> Some [ ("home", pc (Market.threeWayHome m)); ("draw", pc (Market.threeWayDraw m)); ("away", pc (Market.threeWayAway m)) ]
                | ThreeWayDrawMissing | NoWinProbability -> None
            segs, winProbabilityText g
    match segments with
    | None -> None
    | Some segs ->
        let wrap = el "div" "dossier__prob" ""
        wrap.setAttribute ("data-testid", "dossier-prob")
        let bar = el "div" "dossier__probbar" ""
        bar.setAttribute ("role", "img")
        bar.setAttribute ("aria-label", text)
        for (side, pct) in segs do
            let seg = el "span" (sprintf "dossier__probseg dossier__probseg--%s" side) ""
            seg.setAttribute ("style", sprintf "width:%.1f%%" pct)
            seg.setAttribute ("data-side", side)
            seg.setAttribute ("data-pct", sprintf "%.0f" pct)
            bar.appendChild seg |> ignore
        wrap.appendChild bar |> ignore
        wrap.appendChild (el "div" "dossier__probtext" text) |> ignore
        Some wrap

/// Every outlet the game lists, with what it means for THIS viewer: free over the air, covered by a service they have, or not in their services. Nothing when no outlet is listed.
let accessList (g: Game) (services: Set<Broadcast.Service>) : HTMLElement option =
    match Broadcast.parseStreams g.Streams with
    | [] -> None
    | outlets ->
        let ul = el "ul" "dossier__access" ""
        ul.setAttribute ("data-testid", "dossier-access")
        for outlet in outlets do
            let li = el "li" "dossier__access-row" ""
            let name, status, cls =
                match outlet with
                | Broadcast.Known(svc, raw) ->
                    let info = Broadcast.serviceInfo svc
                    if info.IsFreeOTA then raw, "FREE OTA", "free"
                    elif services |> Set.exists (fun held -> Broadcast.bundleCovers held svc) then raw, "✓ Covered", "covered"
                    else raw, "Not in My TV", "missing"
                | Broadcast.Regional raw -> raw, "Regional", "regional"
                | Broadcast.Unmapped raw -> raw, "Not mapped", "unmapped"
            li.appendChild (el "span" "dossier__outlet" name) |> ignore
            li.appendChild (el "span" (sprintf "dossier__access-status dossier__access-status--%s" cls) status) |> ignore
            ul.appendChild li |> ignore
        Some ul

/// The brief's own first sentence for the rail's preview, whole. It was cut at the first ". " and then at 160 characters with an ellipsis, so "at St. Andrew's Stadium" ended the preview at "St." and a long
/// first sentence ended in "…" (owner, 2026-12-19: "Post game brief cuts off in all places"). Edition.splitLede already knows an abbreviation and an initial from the end of a sentence, so it decides.
let excerpt (text: string) : string = fst (Edition.splitLede text)

// ── the tabs ───────────────────────────────────────────────────────────

/// A two-team table of stats with its source, or the named reason it is not there, or nothing when the sport has none (no placeholder).
let private splitsBlock (panel: HTMLElement) (g: Game) (title: string) (testId: string) (cannotId: string) (cannotLead: string) (outcome: Splits.Outcome) =
    match outcome with
    | Splits.Splits(source, rows) ->
        let block = el "div" "dossier__block dossier__splits" ""
        block.setAttribute ("data-testid", testId)
        block.appendChild (el "h3" "dossier__h" title) |> ignore
        let table = el "table" "dossier__splits-table" ""
        let head = el "tr" "" ""
        head.appendChild (el "th" "" "") |> ignore
        let first, second = Dossier.listed g.Sport g.Home g.Away
        head.appendChild (el "th" "" first) |> ignore
        head.appendChild (el "th" "" second) |> ignore
        table.appendChild head |> ignore
        for r in rows do
            let tr = el "tr" "" ""
            tr.appendChild (el "th" "" r.Label) |> ignore
            let a, b = Dossier.listed g.Sport r.Home r.Away
            tr.appendChild (el "td" "" a) |> ignore
            tr.appendChild (el "td" "" b) |> ignore
            table.appendChild tr |> ignore
        block.appendChild table |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" ("Source: " + source)) |> ignore
        panel.appendChild block |> ignore
    | Splits.Cannot why ->
        let isExpectedAbsence =
            cannotId = "dossier-recent-games-cannot"
            && why = "ESPN match summary (ESPN's summary carries no lastFiveGames)"
        let cls, text =
            if isExpectedAbsence then
                "dossier__line", "Last five games: not included in ESPN's summary once play is under way."
            else
                "dossier__line dossier__line--move", cannotLead + why
        let note = el "p" cls text
        note.setAttribute ("data-testid", cannotId)
        panel.appendChild note |> ignore
    | Splits.NotApplicable -> ()

/// Every field of the vendor's rating rows (`Splits.cbbRatingsFor`, `Splits.cfbRatingsFor`), under the headline rows: one collapsible table per vendor file, open, each value on a row whose label is the
/// vendor's key read as words and whose exact path is on the row (`data-path`) and in its tooltip. Nothing is marked, ordered or compared; the credit line closes the block.
let private ratingsBlock (panel: HTMLElement) (g: Game) (title: string) (testId: string) (outcome: Splits.Ratings) =
    match outcome with
    | Splits.Ratings(source, files) ->
        let block = el "div" "dossier__block dossier__ratings" ""
        block.setAttribute ("data-testid", testId)
        block.appendChild (el "h3" "dossier__h" title) |> ignore
        for f in files do
            let details = el "details" "dossier__file" ""
            details.setAttribute ("open", "")
            details.setAttribute ("data-testid", testId + "-" + f.Key)
            let count = f.Sections |> List.sumBy (fun sec -> List.length sec.Rows)
            let summary = el "summary" "" ""
            summary.appendChild (el "span" "dossier__file-title" f.Title) |> ignore
            summary.appendChild (el "span" "dossier__count" (if count = 0 then "no row for either side" else sprintf "%d values" count)) |> ignore
            details.appendChild summary |> ignore
            let table = el "table" "dossier__splits-table dossier__ratings-table" ""
            let head = el "tr" "" ""
            head.appendChild (el "th" "" "") |> ignore
            let first, second = Dossier.listed g.Sport g.Home g.Away
            head.appendChild (el "th" "" first) |> ignore
            head.appendChild (el "th" "" second) |> ignore
            table.appendChild head |> ignore
            for sec in f.Sections do
                if sec.Heading <> "" then
                    let sub = el "tr" "dossier__sub" ""
                    let th = el "th" "" sec.Heading
                    th.setAttribute ("colspan", "3")
                    sub.appendChild th |> ignore
                    table.appendChild sub |> ignore
                for r in sec.Rows do
                    let tr = el "tr" "" ""
                    tr.setAttribute ("data-path", f.Key + "." + r.Path)
                    let label = el "th" "" r.Label
                    label.setAttribute ("title", r.Path)
                    tr.appendChild label |> ignore
                    let a, b = Dossier.listed g.Sport r.Home r.Away
                    tr.appendChild (el "td" "" a) |> ignore
                    tr.appendChild (el "td" "" b) |> ignore
                    table.appendChild tr |> ignore
            if count > 0 then details.appendChild table |> ignore
            block.appendChild details |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" ("Source: " + source)) |> ignore
        panel.appendChild block |> ignore
    | Splits.NoRatings -> ()

/// The head-to-head: ESPN's own sentence, then its meetings newest first, one line each. A game whose summary has none says so, in words.
let private meetingsBlock (panel: HTMLElement) (outcome: Splits.Meetings) =
    match outcome with
    | Splits.Meetings(source, summary, lines) ->
        let block = el "div" "dossier__block dossier__meetings" ""
        block.setAttribute ("data-testid", "dossier-h2h")
        block.appendChild (el "h3" "dossier__h" "Head to head") |> ignore
        block.appendChild (el "p" "dossier__line" summary) |> ignore
        if List.isEmpty lines then
            block.appendChild (el "p" "dossier__line" "ESPN's summary lists no meetings.") |> ignore
        else
            let list = el "ul" "dossier__meetings-list" ""
            for l in lines do
                list.appendChild (el "li" "" l) |> ignore
            block.appendChild list |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" ("Source: " + source)) |> ignore
        panel.appendChild block |> ignore
    | Splits.MeetingsCannot why ->
        let cls, text =
            if why = "ESPN match summary (ESPN's summary carries no seasonseries)" then
                "dossier__line", "Head to head: no prior meetings listed in ESPN's summary."
            else
                "dossier__line dossier__line--move", "Head to head unavailable: " + why
        let note = el "p" cls text
        note.setAttribute ("data-testid", "dossier-h2h-cannot")
        panel.appendChild note |> ignore
    | Splits.MeetingsNotApplicable -> ()

let private periodHeads (sport: Sport) (count: int) : string list =
    if Soccer.leagueOf sport |> Option.isSome then
        [ for i in 1 .. count ->
            if i = 1 then "1H"
            elif i = 2 then "2H"
            elif i = 3 then "ET1"
            elif i = 4 then "ET2"
            else sprintf "P%d" i ]
    elif sport = Sport.CBB then
        [ for i in 1 .. count ->
            if i = 1 then "1H"
            elif i = 2 then "2H"
            elif i = 3 then "OT"
            else sprintf "OT%d" (i - 2) ]
    elif sport = Sport.NHL then
        [ for i in 1 .. count ->
            if i <= 3 then sprintf "P%d" i
            elif i = 4 then "OT"
            elif i = 5 then "SO"
            else sprintf "OT%d" (i - 3) ]
    elif sport = Sport.MLB then
        [ for i in 1 .. count -> string i ]
    else
        [ for i in 1 .. count ->
            if i <= 4 then sprintf "Q%d" i
            elif i = 5 then "OT"
            else sprintf "OT%d" (i - 4) ]

let private linescoresBlock (panel: HTMLElement) (g: Game) (summary: EspnSummary.Feed) =
    match summary with
    | EspnSummary.Read { Linescores = Some ls } ->
        let block = el "div" "dossier__block dossier__splits" ""
        block.setAttribute ("data-testid", "dossier-linescores")
        block.appendChild (el "h3" "dossier__h" "Scoring by period") |> ignore
        let table = el "table" "dossier__splits-table" ""
        let head = el "tr" "" ""
        head.appendChild (el "th" "" "") |> ignore
        for h in periodHeads g.Sport (List.length ls.Home) do
            head.appendChild (el "th" "" h) |> ignore
        head.appendChild (el "th" "" "T") |> ignore
        table.appendChild head |> ignore
        let sumVals (vals: string list) =
            let parsed =
                vals
                |> List.choose (fun v ->
                    match Int32.TryParse(v.Trim()) with
                    | true, n -> Some n
                    | _ -> None)
            if List.isEmpty parsed then "" else string (List.sum parsed)
        let addRow (name: string) (vals: string list) =
            let tr = el "tr" "" ""
            tr.appendChild (el "th" "" name) |> ignore
            for v in vals do
                tr.appendChild (el "td" "" v) |> ignore
            tr.appendChild (el "td" "" (sumVals vals)) |> ignore
            table.appendChild tr |> ignore
        let (firstName, firstScores), (secondName, secondScores) = Dossier.listed g.Sport (g.Home, ls.Home) (g.Away, ls.Away)
        addRow firstName firstScores
        addRow secondName secondScores
        block.appendChild table |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" "Source: ESPN") |> ignore
        panel.appendChild block |> ignore
    | _ -> ()

/// The game whose advanced figures were opened. The panel is rebuilt on every redraw (a live game's is redrawn each time it is read), and a redraw must not close them.
let mutable private advancedOpenFor : string option = None

/// The team box score, in the Dossier's order (`Dossier.listed`). A sport whose figures come in groups gets a row naming each group above its figures.
let private figureTable (sport: Sport) (homeName: string) (awayName: string) (rows: Gio.FigureRow list) =
    let table = el "table" "dossier__splits-table" ""
    let head = el "tr" "" ""
    head.appendChild (el "th" "" "") |> ignore
    let first, second = Dossier.listed sport homeName awayName
    head.appendChild (el "th" "" first) |> ignore
    head.appendChild (el "th" "" second) |> ignore
    table.appendChild head |> ignore
    let mutable group : string option = None
    for row in rows do
        if row.Group <> group then
            group <- row.Group
            match row.Group with
            | Some name ->
                let sub = el "tr" "dossier__sub" ""
                let cell = el "th" "" (name.Substring(0, 1).ToUpperInvariant() + name.Substring(1))
                cell.setAttribute ("colspan", "3")
                sub.appendChild cell |> ignore
                table.appendChild sub |> ignore
            | None -> ()
        let tr = el "tr" "" ""
        tr.appendChild (el "th" "" row.Label) |> ignore
        let a, b = Dossier.listed sport row.Home row.Away
        tr.appendChild (el "td" "" a) |> ignore
        tr.appendChild (el "td" "" b) |> ignore
        table.appendChild tr |> ignore
    table

/// The one block read from `/v2/gio`: what the page does not already show (`Gio.shown`). Nothing while pending or with nothing to add; a failed read is named.
let private gioBlock (panel: HTMLElement) (g: Game) (state: GameState) (feed: Gio.Feed) =
    match feed with
    | Gio.Read gio ->
        let pageFinal = match state with Final _ -> true | _ -> false
        match Gio.shown g.Sport pageFinal gio with
        | Some shown ->
            let block = el "div" "dossier__block dossier__splits" ""
            block.setAttribute ("data-testid", "dossier-gio")
            block.appendChild (el "h3" "dossier__h" "Game intelligence") |> ignore
            for line in shown.Lines do
                block.appendChild (el "p" "dossier__line" line) |> ignore
            if not (List.isEmpty shown.Figures) then
                block.appendChild (figureTable g.Sport shown.HomeName shown.AwayName shown.Figures) |> ignore
            if not (List.isEmpty shown.Advanced) then
                // closed until the viewer asks (owner 2026-12-24: advanced metrics available but hidden at first)
                let details = el "details" "dossier__file" ""
                details.setAttribute ("data-testid", "dossier-gio-advanced")
                if advancedOpenFor = Some g.Id then details.setAttribute ("open", "")
                let summary = el "summary" "" ""
                summary.appendChild (el "span" "dossier__file-title" "Advanced figures") |> ignore
                summary.appendChild (el "span" "dossier__count" (sprintf "%d figures" (List.length shown.Advanced))) |> ignore
                details.appendChild summary |> ignore
                details.appendChild (figureTable g.Sport shown.HomeName shown.AwayName shown.Advanced) |> ignore
                details.addEventListener ("toggle", fun _ ->
                    if details.hasAttribute "open" then advancedOpenFor <- Some g.Id
                    elif advancedOpenFor = Some g.Id then advancedOpenFor <- None)
                block.appendChild details |> ignore
            let readAt = shown.AsOf |> Option.map (sprintf " · as of %s") |> Option.defaultValue ""
            block.appendChild (el "p" "dossier__line dossier__source" ("Source: ESPN, through the FIELD relay" + readAt)) |> ignore
            panel.appendChild block |> ignore
        | None -> ()
    | Gio.Failed why ->
        let line = el "p" "dossier__line" ("Game intelligence unavailable: " + why)
        line.setAttribute ("data-testid", "dossier-gio-cannot")
        panel.appendChild line |> ignore
    | Gio.NotRead
    | Gio.Pending -> ()

let private formatPlayerLine (p: EspnSummary.PlayerLine) : string =
    let pm = match p.PlusMinus with Some v when v.Trim() <> "" -> sprintf " · %s" v | _ -> ""
    sprintf "%s — %d PTS · %d REB · %d AST · %s FG · %s 3PT%s" p.Name p.Pts p.Reb p.Ast p.Fg p.ThreePt pm

let private boxLeadersBlock (panel: HTMLElement) (g: Game) (summary: EspnSummary.Feed) =
    match summary with
    | EspnSummary.Read { Leaders = Some bl } ->
        let block = el "div" "dossier__block" ""
        block.setAttribute ("data-testid", "dossier-box-leaders")
        block.appendChild (el "h3" "dossier__h" "Box score leaders") |> ignore
        let addTeam (team: string) (players: EspnSummary.PlayerLine list) =
            block.appendChild (el "p" "dossier__line dossier__kicker" team) |> ignore
            let list = el "ul" "dossier__meetings-list" ""
            for p in players do
                list.appendChild (el "li" "" (formatPlayerLine p)) |> ignore
            block.appendChild list |> ignore
        let (firstName, firstPlayers), (secondName, secondPlayers) = Dossier.listed g.Sport (g.Home, bl.Home) (g.Away, bl.Away)
        addTeam firstName firstPlayers
        addTeam secondName secondPlayers
        block.appendChild (el "p" "dossier__line dossier__source" "Source: ESPN") |> ignore
        panel.appendChild block |> ignore
    | _ -> ()

let private svgEl (tag: string) (attrs: (string * string) list) : Element =
    let node = document.createElementNS ("http://www.w3.org/2000/svg", tag)
    for k, v in attrs do node.setAttribute (k, v)
    node

let private renderSoccerTeamCol (parent: HTMLElement) (name: string) (color: string) (a: SoccerMatch.TeamAnalytics) =
    let col = el "div" "sm-col" ""
    let h = el "h4" "sm-col__h" ""
    let sw = el "span" "sm-swatch" ""
    sw.setAttribute ("style", sprintf "background:%s" color)
    h.appendChild sw |> ignore
    h.appendChild (document.createTextNode name) |> ignore
    col.appendChild h |> ignore

    let ul = el "ul" "sm-facts" ""
    let addFact (label: string) (text: string) =
        let li = el "li" "" ""
        li.appendChild (el "strong" "" label) |> ignore
        li.appendChild (document.createTextNode text) |> ignore
        ul.appendChild li |> ignore

    addFact "Shots vs SoT" (sprintf "%d/%d SoT (%d%%), %dG" a.OnTarget a.Shots a.SotPct a.Goals)
    let bcTxt =
        match a.Stats.BigChances, a.Stats.BigChancesScored with
        | Some tot, Some sc -> sprintf " · %d/%d big chances" sc tot
        | Some tot, None -> sprintf " · %d big chances" tot
        | _ -> ""
    addFact "Quality" (sprintf "%.2f xG/shot · %.2f xGOT/SoT%s" a.XgPerShot a.XgotPerSot bcTxt)
    (match a.Stats.Possession, a.Stats.Corners with
     | Some pos, Some cr -> addFact "Control" (sprintf "%d%% poss · %d corners" pos cr)
     | Some pos, None -> addFact "Control" (sprintf "%d%% poss" pos)
     | None, Some cr -> addFact "Control" (sprintf "%d corners" cr)
     | None, None -> ())

    if not (List.isEmpty a.ByUnit) then
        let unitTxt =
            a.ByUnit
            |> List.map (fun u ->
                let lbl = match u.Unit with "F" -> "FWD" | "M" -> "MID" | "D" -> "DEF" | other -> other
                sprintf "%s %d/%d (%.2f xG)" lbl u.OnTarget u.Shots u.Xg)
            |> String.concat " · "
        addFact "By unit" unitTxt

    let fmtGrp (g: SoccerMatch.GroupSplit) =
        if g.Shots = 0 then "0 shots"
        else
            let acc = int (Math.Round(float g.OnTarget / float g.Shots * 100.0))
            sprintf "%d/%d SoT (%d%%), %dG · %.2f xG (%.2f/shot, %d%% of xG)" g.OnTarget g.Shots acc g.Goals g.Xg (g.Xg / float g.Shots) g.ShareOfXgPct

    addFact "Starting XI" (fmtGrp a.Starters)
    let subSuffix =
        if List.isEmpty a.SubNames then ""
        else " · " + (a.SubNames |> List.map (fun (nm, m) -> sprintf "%s (%d')" nm m) |> String.concat ", ")
    addFact "Substitutes" (fmtGrp a.Subs + subSuffix)

    if not (List.isEmpty a.TopShooters) then
        let topTxt =
            a.TopShooters
            |> List.map (fun s ->
                let tag =
                    match s.Pos, s.IsSub with
                    | Some p, true -> sprintf " (%s, sub)" p
                    | Some p, false -> sprintf " (%s)" p
                    | None, true -> " (sub)"
                    | None, false -> ""
                sprintf "%s%s %d/%d, %.2f xG" s.Name tag s.OnTarget s.Shots s.Xg)
            |> String.concat " · "
        addFact "Top shooters" topTxt

    match a.Stats.Clearances, a.Stats.Interceptions, a.Stats.Recoveries with
    | Some cl, Some it, Some recov ->
        let errTxt = match a.Stats.ErrorsLeadToGoal with Some e -> sprintf " · %d goal err" e | None -> ""
        addFact "Defending" (sprintf "%d clearances · %d interceptions · %d recoveries%s" cl it recov errTxt)
    | _ -> ()

    match a.Stats.GoalsPrevented with
    | Some gp when gp > 0.0 -> addFact "Keeper" (sprintf "+%.2f goals prevented" gp)
    | _ -> ()

    match a.Stats.TouchesInBox, a.Stats.FinalThirdEntries with
    | Some bx, Some f3 -> addFact "Box control" (sprintf "%d box touches · %d final-third entries" bx f3)
    | _ -> ()

    col.appendChild ul |> ignore

    if not (List.isEmpty a.Outcomes) then
        col.appendChild (el "div" "sm-sub-h" (sprintf "Shot outcomes (%d shots · %.2f xG)" a.Shots a.TotalXg)) |> ignore
        let bar = el "div" "sm-bar" ""
        for o in a.Outcomes do
            let seg = el "span" "" ""
            seg.setAttribute ("style", sprintf "width:%.1f%%;background:%s" o.Pct o.Color)
            seg.setAttribute ("title", sprintf "%s: %d" o.Label o.Count)
            bar.appendChild seg |> ignore
        col.appendChild bar |> ignore

        let outUl = el "ul" "sm-list" ""
        for o in a.Outcomes do
            let li = el "li" "" ""
            li.appendChild (el "b" "" o.Label) |> ignore
            let xgotTxt = if o.TotalXgot > 0.0 then sprintf ", %.2f xGOT" o.TotalXgot else ""
            li.appendChild (document.createTextNode (sprintf "%d (%.0f%%) · %.2f xG (%.2f/shot%s) · avg %d yd" o.Count o.Pct o.TotalXg o.AvgXg xgotTxt o.AvgDistYards)) |> ignore
            outUl.appendChild li |> ignore
        col.appendChild outUl |> ignore

    if not (List.isEmpty a.Situations) then
        col.appendChild (el "div" "sm-sub-h" "How chances came about") |> ignore
        let sitUl = el "ul" "sm-list" ""
        for s in a.Situations do
            let li = el "li" "" ""
            li.appendChild (el "b" "" s.Label) |> ignore
            li.appendChild (document.createTextNode (sprintf "%d (%d%% of xG) · %.2f xG · %d SoT · %dG (%d%%)" s.Shots s.ShareOfXgPct s.Xg s.OnTarget s.Goals s.ConvPct)) |> ignore
            sitUl.appendChild li |> ignore
        col.appendChild sitUl |> ignore

    parent.appendChild col |> ignore

let private renderSoccerMatchBlock (panel: HTMLElement) (g: Game) =
    match ctx.BsdShotmap g with
    | SoccerMatch.Read sm when not (List.isEmpty sm.Shots) ->
        let incidents =
            match ctx.BsdIncidents g with
            | SoccerMatch.Read xs -> xs
            | _ -> []
        let defaultHome, defaultAway =
            match TeamColours.cardColours g.League g.Home g.HomeTeamId, TeamColours.cardColours g.League g.Away g.AwayTeamId with
            | hc :: _, ac :: _ -> hc, ac
            | _ -> "#ba3733", "#0066b2"
        let homeCol, awayCol =
            match ctx.BsdMetadata g with
            | SoccerMatch.Read meta ->
                let h = SoccerMatch.hexKitColor meta.HomePlayer |> Option.defaultValue defaultHome
                let a = SoccerMatch.hexKitColor meta.AwayPlayer |> Option.defaultValue defaultAway
                if h = a then h, (if defaultAway <> h then defaultAway else "#0066b2")
                else h, a
            | _ -> defaultHome, defaultAway
        let lineupRoster =
            match ctx.BsdRoster g with
            | SoccerMatch.Read m -> m
            | _ -> Map.empty
        let roster = Map.fold (fun acc k v -> Map.add k v acc) lineupRoster sm.Roster
        let homeA = SoccerMatch.computeTeamAnalytics true sm incidents roster
        let awayA = SoccerMatch.computeTeamAnalytics false sm incidents roster

        let block = el "div" "dossier__block sm-block" ""
        block.setAttribute ("data-testid", "dossier-soccer-analytics")
        let grid = el "div" "sm-grid" ""
        renderSoccerTeamCol grid g.Home homeCol homeA
        renderSoccerTeamCol grid g.Away awayCol awayA
        block.appendChild grid |> ignore

        let flows = SoccerMatch.flowRunsSummary g.Home g.Away sm.Shots
        if not (List.isEmpty flows) then
            let flowLine = el "p" "dossier__line" ("Unopposed 3+ shot runs: " + String.concat " · " flows)
            block.appendChild flowLine |> ignore

        // Compact inline SVG shot map (sharedPitch: Home attacks x=100, Away attacks x=0)
        let pitchWrap = el "div" "sm-pitch-wrap" ""
        let svg = svgEl "svg" [ "viewBox", "0 0 100 68"; "class", "sm-pitch"; "aria-label", "Shot map" ]
        svg.appendChild (svgEl "rect" [ "x", "0"; "y", "0"; "width", "100"; "height", "68"; "fill", "#3a7635" ]) |> ignore
        for sx in [ 0; 20; 40; 60; 80 ] do
            svg.appendChild (svgEl "rect" [ "x", string sx; "y", "0"; "width", "10"; "height", "68"; "fill", "#3f7f3a" ]) |> ignore
        let lineAttrs = [ "stroke", "#e8f3e6"; "stroke-opacity", "0.58"; "stroke-width", "0.38" ]
        svg.appendChild (svgEl "rect" ([ "x", "0.2"; "y", "0.2"; "width", "99.6"; "height", "67.6"; "fill", "none" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "line" ([ "x1", "50"; "y1", "0"; "x2", "50"; "y2", "68" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "circle" ([ "cx", "50"; "cy", "34"; "r", "9.15"; "fill", "none" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "circle" [ "cx", "50"; "cy", "34"; "r", "0.45"; "fill", "#e8f3e6"; "fill-opacity", "0.65" ]) |> ignore
        svg.appendChild (svgEl "rect" ([ "x", "0"; "y", "13.84"; "width", "16.5"; "height", "40.32"; "fill", "none" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "rect" ([ "x", "83.5"; "y", "13.84"; "width", "16.5"; "height", "40.32"; "fill", "none" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "rect" ([ "x", "0"; "y", "24.84"; "width", "5.5"; "height", "18.32"; "fill", "none" ] @ lineAttrs)) |> ignore
        svg.appendChild (svgEl "rect" ([ "x", "94.5"; "y", "24.84"; "width", "5.5"; "height", "18.32"; "fill", "none" ] @ lineAttrs)) |> ignore

        let tip = el "div" "sm-tip" (sprintf "%s attacks ← · %s attacks → · ● goal · ○ shot — tap or hover a dot" g.Away g.Home)
        for s in sm.Shots do
            let cx = if s.IsHome then 100.0 - s.X else s.X
            let cy = (if s.IsHome then 100.0 - s.Y else s.Y) * 0.68
            let r = Math.Max(1.2, Math.Min(3.4, 1.1 + Math.Sqrt s.Xg * 2.4))
            let c = if s.IsHome then homeCol else awayCol
            let isGoal = s.Outcome = SoccerMatch.Goal
            let dot =
                svgEl "circle"
                    [ "cx", sprintf "%.2f" cx
                      "cy", sprintf "%.2f" cy
                      "r", sprintf "%.2f" r
                      "fill", (if isGoal then c else "#faf9f6")
                      "fill-opacity", (if isGoal then "0.96" else "0.85")
                      "stroke", (if isGoal then "#ffffff" else c)
                      "stroke-width", (if isGoal then "0.55" else "0.5")
                      "style", "cursor:pointer" ]
            let sideName = if s.IsHome then g.Home else g.Away
            let mTxt = SoccerMatch.formatMinute s.Minute (if s.Added > 0 then Some s.Added else None)
            let label = sprintf "%s %s · %.2f xG (%s) — %s" mTxt sideName s.Xg (SoccerMatch.situationLabel s.Situation) (SoccerMatch.shotOutcomeLabel s.Outcome)
            dot.appendChild (svgEl "title" [] |> fun t -> t.textContent <- label; t) |> ignore
            dot.addEventListener ("mouseenter", fun _ -> tip.textContent <- label)
            dot.addEventListener ("click", fun _ -> tip.textContent <- label)
            svg.appendChild dot |> ignore

        pitchWrap.appendChild (svg :?> HTMLElement) |> ignore
        pitchWrap.appendChild tip |> ignore
        block.appendChild pitchWrap |> ignore

        let keyEvents =
            incidents
            |> List.choose (function
                | SoccerMatch.GoalEvent(m, add, isH, p, _, ast, _, _) ->
                    let side = if isH then g.Home else g.Away
                    let astTxt = match ast with Some a when a.Trim() <> "" -> sprintf " (ast %s)" a | _ -> ""
                    Some(sprintf "%s Goal · %s%s (%s)" (SoccerMatch.formatMinute m add) p astTxt side)
                | SoccerMatch.CardEvent(m, add, isH, p, _, cardType, _) ->
                    let side = if isH then g.Home else g.Away
                    let cLbl = if cardType.ToLowerInvariant().Contains "red" then "Red Card" else "Yellow Card"
                    Some(sprintf "%s %s · %s (%s)" (SoccerMatch.formatMinute m add) cLbl p side)
                | SoccerMatch.SubEvent _
                | SoccerMatch.PeriodEvent _ -> None)
        if not (List.isEmpty keyEvents) then
            block.appendChild (el "div" "sm-sub-h" "Match events") |> ignore
            let evUl = el "ul" "sm-list" ""
            for ev in keyEvents do
                evUl.appendChild (el "li" "" ev) |> ignore
            block.appendChild evUl |> ignore

        if not (List.isEmpty sm.Shots) || not (List.isEmpty incidents) then
            let intervals = SoccerMatch.intervalBreakdown sm.Shots incidents
            let renderIntervalTable (heading: string) (rows: SoccerMatch.IntervalRow list) =
                block.appendChild (el "div" "sm-sub-h" heading) |> ignore
                let tbl = el "table" "dossier__splits-table" ""
                let hdr = el "tr" "" ""
                hdr.appendChild (el "th" "" "Window") |> ignore
                hdr.appendChild (el "th" "" g.Home) |> ignore
                hdr.appendChild (el "th" "" g.Away) |> ignore
                tbl.appendChild hdr |> ignore
                let fmtSide (goals: int) (sh: int) (sot: int) (xg: float) =
                    sprintf "%dG · %d (%d) · %.2f" goals sh sot xg
                for r in rows do
                    let tr = el "tr" "" ""
                    tr.appendChild (el "th" "" r.Label) |> ignore
                    tr.appendChild (el "td" "" (fmtSide r.HomeGoals r.HomeShots r.HomeOnTarget r.HomeXg)) |> ignore
                    tr.appendChild (el "td" "" (fmtSide r.AwayGoals r.AwayShots r.AwayOnTarget r.AwayXg)) |> ignore
                    tbl.appendChild tr |> ignore
                block.appendChild tbl |> ignore
            renderIntervalTable "Scoring & xG by 15-min interval (G · Sh (SoT) · xG)" intervals.FifteenMin
            renderIntervalTable "Half-boundary windows (first 5', last 5', stoppage)" intervals.Specialized

        panel.appendChild block |> ignore
    | _ -> ()

/// Which claim clause's receipt is currently open, keyed by "<gameId>:<blockId>" so redraws preserve it cleanly.
let mutable private openClaimKey : Map<string, string> = Map.empty

let private formatAsOfShort (iso: string) =
    if iso.Length >= 16 then sprintf "%s %s UTC" (iso.Substring(0, 10)) (iso.Substring(11, 5))
    else iso

let private renderReceiptCard (clause: ArchiveBrief.TraceableClause) : HTMLElement =
    let r = clause.Receipt
    let card = el "div" "dossier__receipt" ""
    card.setAttribute ("data-testid", "claim-receipt")
    card.setAttribute ("role", "region")
    card.setAttribute ("aria-label", "Claim evidence receipt")

    let head = el "div" "dossier__receipt-head" ""
    let kindLabel =
        match r.ClaimKind with
        | ArchiveBrief.MeasuredClaim -> "Measured"
        | ArchiveBrief.InferredClaim -> "Inferred"

    head.appendChild (el "span" "dossier__receipt-badge" (sprintf "%s · %s" (ArchiveBrief.roleLabel clause.Role) kindLabel)) |> ignore
    head.appendChild (el "span" "" (sprintf "n=%d · %s" r.Sample r.Window)) |> ignore
    card.appendChild head |> ignore

    card.appendChild (el "p" "dossier__line" r.Standing) |> ignore

    if not (List.isEmpty r.Facts) then
        let ul = el "ul" "dossier__receipt-list" ""
        for fact in r.Facts do
            let srcNote =
                match fact.Sources with
                | first :: _ -> sprintf " (%s · %s)" first.Provider first.From
                | [] -> ""
            ul.appendChild (el "li" "" (fact.Statement + srcNote)) |> ignore
        card.appendChild ul |> ignore

    if not (List.isEmpty r.Alternatives) then
        let altTitle = el "p" "dossier__receipt-meta" "Competing explanations:"
        card.appendChild altTitle |> ignore
        let ul = el "ul" "dossier__receipt-list" ""
        for alt in r.Alternatives do
            let detail =
                match alt.Evidence with
                | Some e when e.Trim() <> "" -> sprintf "%s [%s] — %s" alt.Explanation alt.Status e
                | _ -> sprintf "%s [%s]" alt.Explanation alt.Status
            ul.appendChild (el "li" "" detail) |> ignore
        card.appendChild ul |> ignore

    card.appendChild (el "p" "dossier__receipt-meta" (sprintf "Method: %s (v%d) · read %s" r.MethodName r.MethodVersion (formatAsOfShort r.AsOf))) |> ignore
    for lim in r.Limits do
        card.appendChild (el "p" "dossier__receipt-meta" lim) |> ignore
    card

/// Render nimble clauses as interactive click-for-claim buttons with an inline evidence receipt drawer below.
let private renderTraceableClauses (parent: HTMLElement) (stateKey: string) (clauses: ArchiveBrief.TraceableClause list) =
    if not (List.isEmpty clauses) then
        let para = el "p" "dossier__claims" ""
        let receiptHost = el "div" "" ""
        let buttons = ResizeArray<string * HTMLElement>()

        let syncSelection () =
            let activeId = Map.tryFind stateKey openClaimKey
            receiptHost.textContent <- ""
            for cid, btn in buttons do
                let isOn = activeId = Some cid
                if isOn then btn.classList.add "dossier__claim--active"
                else btn.classList.remove "dossier__claim--active"
                btn.setAttribute ("aria-expanded", if isOn then "true" else "false")
            match activeId |> Option.bind (fun id -> clauses |> List.tryFind (fun c -> c.Id = id)) with
            | Some chosen -> receiptHost.appendChild (renderReceiptCard chosen) |> ignore
            | None -> ()

        clauses
        |> List.iteri (fun i clause ->
            if i > 0 then para.appendChild (document.createTextNode " ") |> ignore
            let btn = el "button" "dossier__claim" clause.Text
            btn.setAttribute ("type", "button")
            btn.setAttribute ("data-testid", "claim-btn-" + clause.Id)
            btn.addEventListener (
                "click",
                fun _ ->
                    let next =
                        if Map.tryFind stateKey openClaimKey = Some clause.Id then Map.remove stateKey openClaimKey
                        else Map.add stateKey clause.Id openClaimKey
                    openClaimKey <- next
                    syncSelection ()
            )
            buttons.Add(clause.Id, btn)
            para.appendChild btn |> ignore)

        parent.appendChild para |> ignore
        parent.appendChild (el "p" "dossier__claim-hint" "Click any sentence to inspect its receipt.") |> ignore
        parent.appendChild receiptHost |> ignore
        syncSelection ()

/// Archive-backed, nimble editorial brief from `GET /v2/gio/journalism` (`field.gio.journalism.v1`):
/// story shape, click-for-claim paragraph, and collapsible beat notebook threads.
let private renderGioJournalism (panel: HTMLElement) (g: Game) (feed: GioJournalism.Feed) =
    match feed with
    | GioJournalism.Read brief when not (List.isEmpty brief.Clauses) ->
        let block = el "div" "dossier__block" ""
        block.setAttribute ("data-testid", "dossier-gio-journalism")
        block.appendChild (el "div" "dossier__kicker" (sprintf "%s · %s" brief.ShapeLabel brief.ArchiveWindow)) |> ignore
        block.appendChild (el "h3" "dossier__h" "Archive brief") |> ignore
        renderTraceableClauses block (g.Id + ":archive-brief") brief.Clauses
        if not (List.isEmpty brief.Threads) then
            let details = el "details" "dossier__file" ""
            details.setAttribute ("data-testid", "dossier-beat-notebook")
            let summary = el "summary" "" ""
            summary.appendChild (el "span" "dossier__file-title" "Beat notebook") |> ignore
            summary.appendChild (el "span" "dossier__count" (sprintf "%d threads" brief.Threads.Length)) |> ignore
            details.appendChild summary |> ignore
            let ul = el "ul" "dossier__meetings-list" ""
            for t in brief.Threads do
                let li = el "li" "" ""
                li.appendChild (el "span" "dossier__thread-verdict" (ArchiveBrief.verdictLabel t.Verdict)) |> ignore
                li.appendChild (document.createTextNode (sprintf "%s (%s): %s" t.Team t.Topic t.Summary)) |> ignore
                ul.appendChild li |> ignore
            details.appendChild ul |> ignore
            block.appendChild details |> ignore
        // STAGED: the relay serves `actorMemory` as [] until it stores a lineups.json per match (field-relay-nba
        // docs/CC-CMD-2026-12-27-bsd-lineups-capture.md; 0 of 1,783 stored matches have one on 2026-12-27), so this block does not draw today.
        // Unblocked when that CC-CMD's done condition passes. Verify then: a finished EPL game's /v2/gio/journalism has a non-empty `actorMemory`,
        // and the Dossier shows [data-testid="dossier-actor-memory"] (scripts/render-check.mjs gets that row at the same time).
        if not (List.isEmpty brief.ActorMemory) then
            let details = el "details" "dossier__file" ""
            details.setAttribute ("data-testid", "dossier-actor-memory")
            let summary = el "summary" "" ""
            summary.appendChild (el "span" "dossier__file-title" "Player archive notes") |> ignore
            summary.appendChild (el "span" "dossier__count" (sprintf "%d players" brief.ActorMemory.Length)) |> ignore
            details.appendChild summary |> ignore
            for actor in brief.ActorMemory do
                let sub = el "div" "" ""
                sub.appendChild (el "p" "dossier__kicker" (sprintf "%s · %s · %s" actor.PlayerName actor.Team actor.Window)) |> ignore
                renderTraceableClauses sub (sprintf "%s:actor:%d" g.Id actor.PlayerId) actor.Clauses
                details.appendChild sub |> ignore
            block.appendChild details |> ignore
        panel.appendChild block |> ignore
    | _ -> ()

/// A line that opens its evidence: the line is a button, and the receipt is drawn under it on a tap and taken away on the next.
let private tappableLine (into: HTMLElement) (testid: string) (stateKey: string) (clause: ArchiveBrief.TraceableClause) =
    let para = el "p" "dossier__line" ""
    if testid <> "" then para.setAttribute ("data-testid", testid)
    let button = el "button" "dossier__claim" clause.Text
    button.setAttribute ("type", "button")
    button.setAttribute ("data-testid", "claim-btn-" + clause.Id)
    let receiptHost = el "div" "" ""

    let draw () =
        let isOpen = Map.tryFind stateKey openClaimKey = Some clause.Id
        receiptHost.textContent <- ""
        if isOpen then
            button.classList.add "dossier__claim--active"
            receiptHost.appendChild (renderReceiptCard clause) |> ignore
        else
            button.classList.remove "dossier__claim--active"
        button.setAttribute ("aria-expanded", if isOpen then "true" else "false")

    button.addEventListener (
        "click",
        fun _ ->
            openClaimKey <-
                if Map.tryFind stateKey openClaimKey = Some clause.Id then Map.remove stateKey openClaimKey
                else Map.add stateKey clause.Id openClaimKey
            draw ()
    )

    para.appendChild button |> ignore
    into.appendChild para |> ignore
    into.appendChild receiptHost |> ignore
    draw ()

/// What the shots did when a side had a player sent off, for a finished match: the paragraph written from the record and
/// how far to lean on it, or, where nothing can be read, one line saying why and the counts; then when its data was read.
/// Nothing is shown when nobody was sent off.
let private renderMatchChange (panel: HTMLElement) (g: Game) (state: GameState) =
    match state, ctx.BsdShotmap g, ctx.BsdIncidents g, ctx.BsdReads g with
    | Final _, SoccerMatch.Read sm, SoccerMatch.Read incidents, Some reads ->
        let line (into: HTMLElement) (cls: string) (testid: string) (text: string) =
            let p = el "p" cls text
            if testid <> "" then p.setAttribute ("data-testid", testid)
            into.appendChild p |> ignore
        // The section, the same whether there is a reading or only counts: its lines, then when its data was read.
        let section (asOf: string) (fill: HTMLElement -> unit) =
            let block = el "div" "dossier__block" ""
            block.setAttribute ("data-testid", "dossier-match-change")
            block.appendChild (el "h3" "dossier__h" "What changed") |> ignore
            fill block
            let readAt = sprintf "%s %s UTC" (asOf.Substring(0, 10)) (asOf.Substring(11, 5))
            line block "dossier__line dossier__source" "" ("Source: BSD shots and match events, through the FIELD relay · read " + readAt)
            panel.appendChild block |> ignore
        // The first line of the section, as a button where there is evidence to open under it.
        let first (into: HTMLElement) (testid: string) (role: ArchiveBrief.ClauseRole) (text: string) (outcome: Intelligence.Outcome) (counts: DismissalSwing.Account option) =
            let day = g.Day |> Option.map FieldDay.iso |> Option.defaultValue ""
            match MatchChange.receipt day outcome counts with
            | Some receipt -> tappableLine into testid (g.Id + ":what-changed") { Id = "what-changed"; Text = text; Role = role; Receipt = receipt }
            | None -> line into "dossier__line" testid text
        match MatchChange.firstDismissal g sm incidents reads with
        | None -> ()
        | Some(Intelligence.Found finding as found) ->
            section (Intelligence.asOf finding) (fun block ->
                first block "" ArchiveBrief.Lead (Intelligence.paragraph finding) found None
                line block "dossier__line" "" (MatchChange.standingLine finding))
        | Some other ->
            match MatchChange.whyNot other with
            | Some why ->
                let cannot = "The red card's effect on the shots: not read, " + why + "."
                let account = MatchChange.firstDismissalCounts g sm incidents reads
                match account |> Option.map MatchChange.countsText with
                | Some counts ->
                    section counts.AsOf (fun block ->
                        first block "dossier-match-change-cannot" ArchiveBrief.Evidence cannot other account
                        line block "dossier__line" "dossier-match-change-counts" counts.Counts
                        line block "dossier__line" "dossier-match-change-also" counts.Also
                        line block "dossier__line" "" MatchChange.countsStanding)
                // the records cannot be tied to sides, so there is nothing to count either
                | None -> line panel "dossier__line" "dossier-match-change-cannot" cannot
            | None -> ()
    | _ -> ()

let private overviewTab (g: Game) : HTMLElement =
    let panel = el "div" "dossier__panel" ""
    let state = ctx.StateOf g
    panel.appendChild (el "div" "dossier__status" (Scoreboard.displayStatusText false (startTimePassed g) g state)) |> ignore
    let brief = ctx.BriefOf g
    (match brief |> Option.bind (fun b -> b.Text) with
     | Some text when text.Trim() <> "" ->
         let block = el "div" "dossier__brief" ""
         block.setAttribute ("data-testid", "dossier-brief")
         (match brief |> Option.bind (fun b -> b.BriefType) with
          | Some k when k.Trim() <> "" -> block.appendChild (el "div" "dossier__kicker" (k.Trim())) |> ignore
          | _ -> ())
         // A5: when the brief is from, only if it is older than the next cron tick; read once, at the draw (the page is pull only).
         (match brief |> Option.bind (fun b -> BriefAge.asOfText System.DateTimeOffset.UtcNow b.BriefType b.UpdatedAt) with
          | Some label -> block.appendChild (el "div" "dossier__asof" label) |> ignore
          | None -> ())
         block.appendChild (el "p" "dossier__brief-text" text) |> ignore
         panel.appendChild block |> ignore
     | _ -> ())
    // THE AMNESTY ZONE (ADR-002 Defense 4): a debrief and a drama trace exist only for a FINAL game. Everything else says why not.
    (match amnestyZone state with
     | Some zone ->
         (match DebriefView.renderDebrief zone g brief with
          | Some d -> d.setAttribute ("open", ""); panel.appendChild d |> ignore
          | None -> ())
     | None ->
         let note = el "p" "dossier__sealed" Dossier.sealedNote
         note.setAttribute ("data-testid", "dossier-sealed")
         panel.appendChild note |> ignore)
    linescoresBlock panel g (ctx.Summary g)
    boxLeadersBlock panel g (ctx.Summary g)
    gioBlock panel g state (ctx.Gio g)
    renderGioJournalism panel g (ctx.GioJournalism g)
    (match CfbMapView.dossierBlock (ctx.ZoneMapOf g) with
     | Some block -> panel.appendChild block |> ignore
     | None -> ())
    renderSoccerMatchBlock panel g
    renderMatchChange panel g state
    splitsBlock panel g "Tonight's matchup" "dossier-splits" "dossier-splits-cannot" "Matchup stats unavailable: " (Splits.splitsFor (ctx.TeamStats ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Season leaders" "dossier-nba-leaders" "dossier-nba-leaders-cannot" "NBA season leaders unavailable: " (Splits.nbaLeadersFor (ctx.NbaLeaders ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Tonight's matchup" "dossier-nfl-season" "dossier-nfl-season-cannot" "NFL team stats unavailable: " (Splits.nflSeasonFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Recent weeks against the season" "dossier-nfl-recent" "dossier-nfl-recent-cannot" "NFL recent form unavailable: " (Splits.nflRecentFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Key players" "dossier-nfl-players" "dossier-nfl-players-cannot" "NFL key players unavailable: " (Splits.nflPlayersFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Goals per game" "dossier-soccer-goals" "dossier-soccer-goals-cannot" "Goals per game unavailable: " (Splits.soccerGoalsFor (ctx.Soccer ()) g)
    splitsBlock panel g "Squad, season to date" "dossier-epl-squad" "dossier-epl-squad-cannot" "Premier League squad numbers unavailable: " (Splits.eplSquadFor (ctx.Fpl ()) (ctx.Soccer ()) g)
    splitsBlock panel g "Key players" "dossier-epl-players" "dossier-epl-players-cannot" "Premier League key players unavailable: " (Splits.eplPlayersFor (ctx.Fpl ()) (ctx.Soccer ()) g)
    splitsBlock panel g "Creation by unit" "dossier-epl-units" "dossier-epl-units-cannot" "Premier League unit creation unavailable: " (SoccerIntel.eplUnitCreationFor (ctx.Fpl ()) (ctx.Soccer ()) g)
    splitsBlock panel g "Set-piece takers" "dossier-epl-setpieces" "dossier-epl-setpieces-cannot" "Set-piece notes unavailable: " (SoccerIntel.setPiecesFor (ctx.FplSetPieces ()) (ctx.Fpl ()) (ctx.Soccer ()) g)
    splitsBlock panel g "MLS attack profile" "dossier-mls-profile" "dossier-mls-profile-cannot" "MLS attack profile unavailable: " (SoccerIntel.mlsProfileFor (ctx.MlsMetrics ()) g)
    splitsBlock panel g "Tournament & FIFA" "dossier-tournament-ctx" "dossier-tournament-ctx-cannot" "Tournament context unavailable: " (SoccerIntel.tournamentContextFor (ctx.Tournament ()) ctx.FifaRanking g)
    splitsBlock panel g "Ratings and poll" "dossier-cbb-ratings" "dossier-cbb-ratings-cannot" "College basketball ratings unavailable: " (Splits.cbbValuesFor (ctx.Cbb ()) g)
    splitsBlock panel g "Ratings" "dossier-cfb-ratings" "dossier-cfb-ratings-cannot" "College football ratings unavailable: " (Splits.cfbValuesFor (ctx.Cfb ()) g)
    ratingsBlock panel g "Ratings, every field" "dossier-cbb-ratings-all" (Splits.cbbRatingsFor (ctx.Cbb ()) g)
    ratingsBlock panel g "Ratings, every field" "dossier-cfb-ratings-all" (Splits.cfbRatingsFor (ctx.Cfb ()) g)
    splitsBlock panel g "Points per game" "dossier-college-points" "dossier-college-points-cannot" "Points per game unavailable: " (Splits.collegePointsFor (ctx.College ()) g)
    splitsBlock panel g "In the standings" "dossier-college-standings" "dossier-college-standings-cannot" "College standings unavailable: " (Splits.collegeStandingsFor (ctx.College ()) g)
    splitsBlock panel g "In the standings" "dossier-standings" "dossier-standings-cannot" "Standings unavailable: " (Splits.standingsFor ctx.Standings g.Sport g.Home g.Away)
    splitsBlock panel g "Last five games" "dossier-recent-games" "dossier-recent-games-cannot" "Last five games unavailable: " (Splits.recentGamesFor (ctx.Summary g) g.Sport)
    meetingsBlock panel (Splits.headToHeadFor (ctx.Summary g) g.Sport)
    (match PickemView.quickPick (ctx.PickemDay ()) g state (startTimePassed g) ctx.OnPick with
     | Some row ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Quick Pick'em") |> ignore
         block.appendChild (el "p" "dossier__line" "Your own pick, the same one the Pick'em panel keeps. It locks when the game is under way.") |> ignore
         block.appendChild row |> ignore
         panel.appendChild block |> ignore
     | None -> ())
    (match accessList g (ctx.Services ()) with
     | Some list ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Where to watch") |> ignore
         block.appendChild list |> ignore
         panel.appendChild block |> ignore
     | None -> ())
    panel

let private marketTab (g: Game) : HTMLElement =
    let panel = el "div" "dossier__panel" ""
    (match probBar g with Some b -> panel.appendChild b |> ignore | None -> ())
    let odds = Scoreboard.oddsText g
    if odds <> "no odds" && not (odds.StartsWith "ODDS MALFORMED") then
        let block = el "div" "dossier__block" ""
        block.appendChild (el "h3" "dossier__h" "Market line") |> ignore
        block.appendChild (el "p" "dossier__line" odds) |> ignore
        (match Scoreboard.lineMovementText g with
         | Some move -> block.appendChild (el "p" "dossier__line dossier__line--move" move) |> ignore
         | None -> ())
        panel.appendChild block |> ignore
    (match forecastLine g with
     | CardForecast.NoLine -> ()
     | line ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Model forecast") |> ignore
         block.appendChild (el "p" "dossier__line" (CardForecast.text g line)) |> ignore
         panel.appendChild block |> ignore)
    panel

let private roofText (r: Weather.RoofType) =
    match r with
    | Weather.OpenAir -> "open air"
    | Weather.Retractable -> "retractable roof"
    | Weather.Dome -> "dome"

let private lineupsTab (g: Game) : HTMLElement =
    let panel = el "div" "dossier__panel" ""
    (match Scoreboard.lineupStateOf g with
     | Scoreboard.Joined eventId ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Lineups") |> ignore
         let body = el "div" "dossier__lineup" ""
         let btn = el "button" "dossier__act" "Show lineup"
         btn.setAttribute ("type", "button")
         btn.setAttribute ("data-testid", "dossier-lineup-btn")
         btn.addEventListener ("click", fun _ ->
             btn.setAttribute ("hidden", "")
             LineupsView.loadEvent body eventId |> ignore)
         block.appendChild btn |> ignore
         block.appendChild body |> ignore
         panel.appendChild block |> ignore
     | _ -> ())
    splitsBlock panel g "Unavailable / Injury Watch" "dossier-nfl-injuries" "dossier-nfl-injuries-cannot" "NFL injury report unavailable: " (Splits.nflAvailabilityFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Unavailable / Injury Watch" "dossier-epl-injuries" "dossier-epl-injuries-cannot" "Premier League availability unavailable: " (Splits.eplAvailabilityFor (ctx.Fpl ()) (ctx.Soccer ()) g)
    (match g.Venue with
     | Some v when v.Trim() <> "" ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Venue") |> ignore
         let roof = Venues.tryFind v |> Option.map (fun x -> roofText x.Roof)
         block.appendChild (el "p" "dossier__line" (match roof with Some r -> sprintf "%s · %s" v r | None -> v)) |> ignore
         // The weather the cards' chips read: one reading per venue, with its roof caveat, and NO line at all when there is none (nothing is a dash).
         (match WeatherView.readingFor v with
          | Some vw ->
              let wx = el "p" "dossier__line dossier__wx" ("Weather: " + Weather.cardChip vw)
              wx.setAttribute ("data-testid", "dossier-weather")
              wx.setAttribute ("title", Weather.cardChipTitle vw)
              block.appendChild wx |> ignore
              block.appendChild (el "p" "dossier__line dossier__wx-note" (Weather.cardChipTitle vw)) |> ignore
          | None -> ())
         panel.appendChild block |> ignore
     | _ -> ())
    (match ctx.Summary g with
     | EspnSummary.Read { Officials = xs } when not (List.isEmpty xs) ->
         let block = el "div" "dossier__block" ""
         block.setAttribute ("data-testid", "dossier-officials")
         block.appendChild (el "h3" "dossier__h" "Officials") |> ignore
         block.appendChild (el "p" "dossier__line" (String.concat ", " xs)) |> ignore
         block.appendChild (el "p" "dossier__line dossier__source" "Source: ESPN") |> ignore
         panel.appendChild block |> ignore
     | _ -> ())
    panel

let private provenanceTab (g: Game) (close: unit -> unit) : HTMLElement =
    let panel = el "div" "dossier__panel" ""
    (match ctx.BriefOf g with
     | Some brief ->
         let block = el "div" "dossier__block" ""
         block.appendChild (el "h3" "dossier__h" "Brief provenance") |> ignore
         let text = defaultArg brief.Text ""
         let provText =
             match Journalism.answeredFrom (Journalism.fallbackModel (defaultArg brief.Model "unknown")) None None with
             | Journalism.ProxySilent -> "answering model not recorded (proxy silent)"
             | Journalism.By m -> "answered by " + Journalism.answeringName m
             | Journalism.Unexpected(_, m) -> "answered by an unexpected model: " + Journalism.answeringName m
             | Journalism.Unusable(_, detail) -> "provenance unusable: " + detail
         block.appendChild (el "p" "dossier__line" provText) |> ignore
         let stat, anchored = Journalism.anchoring text
         block.appendChild (el "p" "dossier__line" (if stat = 0 then "no stat sentences to anchor" else sprintf "%d of %d stat sentence(s) carry a time window" anchored stat)) |> ignore
         (match Scoreline.verdictFor (Scoreline.final g.HomeScore g.AwayScore) text with
          | Some Scoreline.Impossible -> block.appendChild (el "div" "desk-card__verdict desk-card__verdict--bad" "scoreline exceeds the final") |> ignore
          | Some _ -> block.appendChild (el "div" "desk-card__verdict desk-card__verdict--ok" "scoreline checks out") |> ignore
          | None -> ())
         panel.appendChild block |> ignore
     | None -> ())
    let share = el "div" "dossier__block" ""
    share.appendChild (el "h3" "dossier__h" "Share") |> ignore
    let row = el "div" "dossier__actions" ""
    let copy = el "button" "dossier__act" "Copy deep link"
    copy.setAttribute ("type", "button")
    copy.setAttribute ("data-testid", "dossier-copy")
    copy.addEventListener ("click", fun _ ->
        let url = window.location.origin + window.location.pathname + Dossier.deepLinkSearch (Scoreboard.slateDate ()) g.Id
        copy.setAttribute ("data-url", url)
        Scoreboard.copyText url (fun ok ->
            copy.textContent <- (if ok then "Copied" else "Copy failed")
            window.setTimeout ((fun () -> copy.textContent <- "Copy deep link"), 1400) |> ignore))
    row.appendChild copy |> ignore
    if g.StartTime.IsSome then
        let ics = el "button" "dossier__act" "Download .ics"
        ics.setAttribute ("type", "button")
        ics.setAttribute ("data-testid", "dossier-ics")
        ics.addEventListener ("click", fun _ -> Calendar.downloadEvent (ctx.Services ()) g)
        row.appendChild ics |> ignore
    share.appendChild row |> ignore
    panel.appendChild share |> ignore
    panel

// ── the drawer ─────────────────────────────────────────────────────────

let private drawer () = document.getElementById "inspector-drawer"
let private backdrop () = document.getElementById "inspector-backdrop"

let isOpen () : bool =
    match drawer () with
    | null -> false
    | d -> not (d.hasAttribute "hidden")

/// What the Dossier is showing, or None.
let openGameId () : string option = if isOpen () then current else None

let private slateIndex (id: string) : int = ctx.Games |> List.tryFindIndex (fun g -> g.Id = id) |> Option.defaultValue 0

let rec private paint () =
    match drawer (), current |> Option.bind gameOf with
    | null, _ | _, None -> ()
    | d, Some g ->
        // the game's ESPN summary is read when its Dossier is shown (once per game: the page remembers it), and this redraws when it lands
        ctx.Want g
        let state = ctx.StateOf g
        let tabs = Dossier.tabsFor (facts g)
        if not (List.contains currentTab tabs) then currentTab <- Dossier.Overview
        d.innerHTML <- ""
        // the sticky header: stepper, position, pin, close, then the matchup and the score
        let head = el "header" "dossier__head" ""
        let nav = el "div" "dossier__nav" ""
        let prev = el "button" "dossier__step" "← Prev"
        prev.setAttribute ("type", "button")
        prev.setAttribute ("data-testid", "dossier-prev")
        prev.setAttribute ("aria-label", "Previous game ([)")
        prev.addEventListener ("click", fun _ -> stepBy -1)
        let next = el "button" "dossier__step" "Next →"
        next.setAttribute ("type", "button")
        next.setAttribute ("data-testid", "dossier-next")
        next.setAttribute ("aria-label", "Next game (])")
        next.addEventListener ("click", fun _ -> stepBy 1)
        let pos = el "span" "dossier__pos" (Dossier.positionText (slateIndex g.Id) (List.length ctx.Games))
        pos.setAttribute ("data-testid", "dossier-pos")
        nav.appendChild prev |> ignore
        nav.appendChild pos |> ignore
        nav.appendChild next |> ignore
        let pin = el "button" "dossier__act dossier__pin" (if Scoreboard.isPinned g.Id then "★ In My Slate" else "☆ Pin to My Slate")
        pin.setAttribute ("type", "button")
        pin.setAttribute ("data-testid", "dossier-pin")
        pin.setAttribute ("aria-pressed", if Scoreboard.isPinned g.Id then "true" else "false")
        pin.addEventListener ("click", fun _ ->
            Scoreboard.togglePinned g.Id
            paint ())
        let closeBtn = el "button" "dossier__close" "Close ✕"
        closeBtn.setAttribute ("type", "button")
        closeBtn.setAttribute ("data-testid", "dossier-close")
        closeBtn.addEventListener ("click", fun _ -> close ())
        nav.appendChild pin |> ignore
        nav.appendChild closeBtn |> ignore
        head.appendChild nav |> ignore
        let title = el "h2" "dossier__title" (Dossier.title g)
        title.id <- "dossier-title"
        head.appendChild title |> ignore
        // which pick tier the game is on, in words (owner, 2026-12-18); nothing when it is on none
        match Map.tryFind g.Id PickTier.current with
        | Some tier ->
            let chip = el "span" "pick-tier-chip" (PickTier.label tier)
            chip.setAttribute ("data-pick-tier", PickTier.key tier)
            chip.setAttribute ("data-testid", "dossier-pick-tier")
            head.appendChild chip |> ignore
        | None -> ()
        // in the same order as the title (`presentByMatchup`), the card's own rule: "Clippers @ Raptors" reads away–home
        let scoreText =
            match state with
            | Scheduled -> ""
            | InProgress _ | Final _ -> Scoreboard.scoreText g state
        if scoreText <> "" then head.appendChild (el "div" "dossier__score" scoreText) |> ignore
        d.appendChild head |> ignore
        // the tab bar
        let bar = el "div" "dossier__tabs" ""
        bar.setAttribute ("role", "tablist")
        for t in tabs do
            let b = el "button" "dossier__tab" (Dossier.tabLabel t)
            b.setAttribute ("type", "button")
            b.setAttribute ("role", "tab")
            b.setAttribute ("data-tab", Dossier.tabKey t)
            b.setAttribute ("aria-selected", if t = currentTab then "true" else "false")
            b.addEventListener ("click", fun _ ->
                currentTab <- t
                paint ())
            bar.appendChild b |> ignore
        d.appendChild bar |> ignore
        let body =
            match currentTab with
            | Dossier.Overview -> overviewTab g
            | Dossier.Market -> marketTab g
            | Dossier.LineupsVenue -> lineupsTab g
            | Dossier.Provenance -> provenanceTab g close
        body.setAttribute ("role", "tabpanel")
        d.appendChild body |> ignore

and private stepBy (delta: int) =
    match current, ctx.Games with
    | Some id, (_ :: _ as games) ->
        let i = Dossier.step (slateIndex id) (List.length games) delta
        openGame (List.item i games).Id
    | _ -> ()

/// Open the Dossier for a game (a new game resets to the Overview tab). The URL carries `?game=` while it is open.
and openGame (id: string) =
    match gameOf id, drawer () with
    | Some g, d when not (isNull d) ->
        let changed = current <> Some id
        current <- Some id
        if changed then currentTab <- Dossier.Overview
        d.removeAttribute "hidden"
        (match backdrop () with null -> () | b -> b.removeAttribute "hidden")
        document.documentElement.setAttribute ("data-dossier", "open")
        window.history.replaceState (null, "", window.location.pathname + Dossier.openedSearch window.location.search id + window.location.hash)
        paint ()
        onSelected current
        // focus the drawer's title so a keyboard reader lands in it
        (match document.getElementById "dossier-title" with
         | null -> ()
         | t -> t.setAttribute ("tabindex", "-1"); t.focus ())
        ignore g
    | _ -> ()

/// Close it, clear `?game=` (keeping `?date=`, `?lens=` and the rest), and return focus to the card that opened it.
and close () =
    match drawer () with
    | null -> ()
    | d ->
        d.setAttribute ("hidden", "")
        (match backdrop () with null -> () | b -> b.setAttribute ("hidden", ""))
        document.documentElement.removeAttribute "data-dossier"
        window.history.replaceState (null, "", window.location.pathname + Dossier.closedSearch window.location.search + window.location.hash)
        match current |> Option.bind (fun id -> match document.querySelector (sprintf "[data-inspect-btn=\"%s\"]" id) with null -> None | b -> Some b) with
        | Some b -> (b :?> HTMLElement).focus ()
        | None -> ()

/// Redraw the open Dossier from the current context (a feed it reads has arrived). A closed Dossier is left alone.
let refresh () = if isOpen () then paint ()

/// The rail's Inspector Preview: the selected game in miniature, and the button that opens the full Dossier. Nothing here is a recommendation: the bar is the market's own probability,
/// the access box is where it is shown, the excerpt is the brief's own first sentence.
let previewCard (g: Game) (services: Set<Broadcast.Service>) (state: GameState) (brief: Brief option) : HTMLElement =
    let card = el "section" "amb-card amb-preview" ""
    card.setAttribute ("data-testid", "inspector-preview")
    card.appendChild (el "h3" "amb-title" "Inspector") |> ignore
    card.appendChild (el "div" "amb-preview__match" (Dossier.title g)) |> ignore
    (match state with
     | Scheduled -> ()
     | InProgress(h, a) | Final(h, a, _) -> card.appendChild (el "div" "amb-preview__score" (sprintf "%d–%d" h a)) |> ignore)
    (match probBar g with Some b -> card.appendChild b |> ignore | None -> ())
    (match accessList g services with Some l -> card.appendChild l |> ignore | None -> ())
    (match brief |> Option.bind (fun b -> b.Text) with
     | Some t when t.Trim() <> "" -> card.appendChild (el "p" "amb-preview__excerpt" (excerpt t)) |> ignore
     | _ -> ())
    let odds = Scoreboard.oddsText g
    if odds <> "no odds" && not (odds.StartsWith "ODDS MALFORMED") then card.appendChild (el "div" "amb-preview__odds" odds) |> ignore
    let open_ = el "button" "dossier__act amb-preview__open" "⤢ Full Dossier"
    open_.setAttribute ("type", "button")
    open_.setAttribute ("data-testid", "inspector-open")
    open_.addEventListener ("click", fun _ -> Scoreboard.inspectHook g.Id)
    card.appendChild open_ |> ignore
    card

/// The keys while the drawer is open: `[` and `]` step, Escape closes. Wired once by Program.fs.
let wireKeys () =
    document.addEventListener ("keydown", fun ev ->
        if isOpen () then
            let target = ev?target
            let tag = (string target?tagName).ToLowerInvariant()
            let typing = tag = "input" || tag = "textarea" || tag = "select"
            match string ev?key with
            | "Escape" -> close ()
            | "[" when not typing -> stepBy -1
            | "]" when not typing -> stepBy 1
            | _ -> ())
    match backdrop () with
    | null -> ()
    | b -> b.addEventListener ("click", fun _ -> close ())
