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
      /// Fantasy Premier League's squad numbers (`Fpl.fs`) for a Premier League game; `Fpl.NotRead` until the page has asked.
      Fpl: unit -> Fpl.Feed
      /// What the page has read of one game's ESPN match summary (its last five games and head-to-head); `EspnSummary.NotRead` until the game's Dossier has been opened.
      Summary: Game -> EspnSummary.Feed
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
      Fpl = fun () -> Fpl.NotRead
      Summary = fun _ -> EspnSummary.NotRead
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
    let segments =
        match winProbability g with
        | TwoWayWP tw -> Some [ ("home", pc (Market.twoWayHome tw)); ("away", pc (Market.twoWayAway tw)) ]
        | ThreeWayWP m -> Some [ ("home", pc (Market.threeWayHome m)); ("draw", pc (Market.threeWayDraw m)); ("away", pc (Market.threeWayAway m)) ]
        | ThreeWayDrawMissing | NoWinProbability -> None
    match segments with
    | None -> None
    | Some segs ->
        let wrap = el "div" "dossier__prob" ""
        wrap.setAttribute ("data-testid", "dossier-prob")
        let bar = el "div" "dossier__probbar" ""
        bar.setAttribute ("role", "img")
        bar.setAttribute ("aria-label", winProbabilityText g)
        for (side, pct) in segs do
            let seg = el "span" (sprintf "dossier__probseg dossier__probseg--%s" side) ""
            seg.setAttribute ("style", sprintf "width:%.1f%%" pct)
            seg.setAttribute ("data-side", side)
            seg.setAttribute ("data-pct", sprintf "%.0f" pct)
            bar.appendChild seg |> ignore
        wrap.appendChild bar |> ignore
        wrap.appendChild (el "div" "dossier__probtext" (winProbabilityText g)) |> ignore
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

/// A short brief excerpt for the rail's preview: the first sentence or 160 characters, never more.
let excerpt (text: string) : string =
    let t = text.Trim()
    let cut = t.IndexOf ". "
    let first = if cut > 0 && cut < 160 then t.Substring(0, cut + 1) else t
    if first.Length <= 160 then first else first.Substring(0, 157).TrimEnd() + "…"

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
        head.appendChild (el "th" "" g.Home) |> ignore
        head.appendChild (el "th" "" g.Away) |> ignore
        table.appendChild head |> ignore
        for r in rows do
            let tr = el "tr" "" ""
            tr.appendChild (el "th" "" r.Label) |> ignore
            tr.appendChild (el "td" "" r.Home) |> ignore
            tr.appendChild (el "td" "" r.Away) |> ignore
            table.appendChild tr |> ignore
        block.appendChild table |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" ("Source: " + source)) |> ignore
        panel.appendChild block |> ignore
    | Splits.Cannot why ->
        let note = el "p" "dossier__line dossier__line--move" (cannotLead + why)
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
            head.appendChild (el "th" "" g.Home) |> ignore
            head.appendChild (el "th" "" g.Away) |> ignore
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
                    tr.appendChild (el "td" "" r.Home) |> ignore
                    tr.appendChild (el "td" "" r.Away) |> ignore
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
        let note = el "p" "dossier__line dossier__line--move" ("Head to head unavailable: " + why)
        note.setAttribute ("data-testid", "dossier-h2h-cannot")
        panel.appendChild note |> ignore
    | Splits.MeetingsNotApplicable -> ()

let private periodHeads (sport: Sport) (count: int) : string list =
    if sport = Sport.CBB then
        [ for i in 1 .. count ->
            if i = 1 then "1H"
            elif i = 2 then "2H"
            elif i = 3 then "OT"
            else sprintf "OT%d" (i - 2) ]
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
        table.appendChild head |> ignore
        let addRow (name: string) (vals: string list) =
            let tr = el "tr" "" ""
            tr.appendChild (el "th" "" name) |> ignore
            for v in vals do
                tr.appendChild (el "td" "" v) |> ignore
            table.appendChild tr |> ignore
        addRow g.Away ls.Away
        addRow g.Home ls.Home
        block.appendChild table |> ignore
        block.appendChild (el "p" "dossier__line dossier__source" "Source: ESPN") |> ignore
        panel.appendChild block |> ignore
    | _ -> ()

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
        addTeam g.Away bl.Away
        addTeam g.Home bl.Home
        block.appendChild (el "p" "dossier__line dossier__source" "Source: ESPN") |> ignore
        panel.appendChild block |> ignore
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
    splitsBlock panel g "Tonight's matchup" "dossier-splits" "dossier-splits-cannot" "Matchup stats unavailable: " (Splits.splitsFor (ctx.TeamStats ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Season leaders" "dossier-nba-leaders" "dossier-nba-leaders-cannot" "NBA season leaders unavailable: " (Splits.nbaLeadersFor (ctx.NbaLeaders ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Tonight's matchup" "dossier-nfl-season" "dossier-nfl-season-cannot" "NFL team stats unavailable: " (Splits.nflSeasonFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Recent weeks against the season" "dossier-nfl-recent" "dossier-nfl-recent-cannot" "NFL recent form unavailable: " (Splits.nflRecentFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Key players" "dossier-nfl-players" "dossier-nfl-players-cannot" "NFL key players unavailable: " (Splits.nflPlayersFor (ctx.Nfl ()) g.Sport g.Home g.Away)
    splitsBlock panel g "Goals per game" "dossier-soccer-goals" "dossier-soccer-goals-cannot" "Goals per game unavailable: " (Splits.soccerGoalsFor (ctx.Soccer ()) g)
    splitsBlock panel g "Squad, season to date" "dossier-epl-squad" "dossier-epl-squad-cannot" "Premier League squad numbers unavailable: " (Splits.eplSquadFor (ctx.Fpl ()) (ctx.Soccer ()) g)
    splitsBlock panel g "Key players" "dossier-epl-players" "dossier-epl-players-cannot" "Premier League key players unavailable: " (Splits.eplPlayersFor (ctx.Fpl ()) (ctx.Soccer ()) g)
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
