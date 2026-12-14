module StatsView

open Browser.Types
open Browser
open Desk
open Stats

// The Stats tab: one Scouting Report per game on the slate.
//
// Production's version of this screen is what `Stats.fs` was written against.
// Three things are done differently, and each is a bug that screen is currently
// showing:
//
//   1. The comeback line renders ONLY for a game in progress, because it takes
//      a `LiveMargin` and there is no way to make one from a scheduled game.
//      Production shows "Tied — anyone's game" on all seven pre-game cards.
//   2. The records line and the pitcher rows go through `presentByMatchup`, the
//      same function as the header. Production's header reads "Orioles @ Twins"
//      and its records line reads "Twins ... Orioles".
//   3. NOTHING IS UNRESOLVED. Production drops the PARK row entirely when the
//      lookup returns null, so two of seven games showed no park line and
//      nothing said which. The first version here marked such rows "unresolved",
//      which was better and still wrong: a report that asserts five rows and can
//      fill one is a report about the wrong subject. Every row is now built from
//      a field this payload carries, and `Row` has no unresolved case to build.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private child (parent: HTMLElement) (node: HTMLElement) =
    parent.appendChild node |> ignore
    node

/// A labelled row. Every row here resolved, because `Row` has no case that did
/// not.
let private row (mount: HTMLElement) (r: Row) =
    let node = child mount (el "div" "st-row" "")
    node.setAttribute ("data-row", (rowLabel r).ToLower())
    child node (el "div" "st-row__label" (rowLabel r)) |> ignore
    child node (el "div" "st-row__value" (rowValue r)) |> ignore
    // a matchup row names its publisher beside it; the full source text (with the day it was updated) is the tag's title
    match rowSource r with
    | Some source ->
        let tag = child node (el "div" "st-row__source" (sourceTag source))
        tag.setAttribute ("title", source)
    | None -> ()

/// One game's report. `notes` name the feeds that could not be read for this game (a feed that failed is said so, never drawn as a missing row).
let private renderReport (mount: HTMLElement) (report: ScoutingReport) (notes: string list) (state: GameState) =
    // A `section` with an accessible name, not a `div`. Visual separation and
    // announced separation are two different claims, and a border only makes
    // the first.
    let card = child mount (el "section" "st-card" "")
    let title = headerText report
    card.setAttribute ("data-matchup", title)
    card.setAttribute ("aria-label", title)

    child card (el "div" "st-card__header" title) |> ignore
    child card (el "div" "st-card__title" "SCOUTING REPORT") |> ignore

    let rows = child card (el "div" "st-rows" "")
    for r in report.Rows do
        row rows r

    for n in notes do
        let note = child card (el "div" "st-card__note" n)
        note.setAttribute ("data-note", "unavailable")

    // THE LINE THAT IS A BUG IN PRODUCTION. It appears only when `liveMargin`
    // yields one, which is only for a game in progress. On a scheduled game
    // there is nothing to render and nothing to guard.
    match comebackMargin report.Sport state with
    | Some margin ->
        let line = child card (el "div" "st-card__comeback" (comebackTextFor report.Sport margin))
        line.setAttribute ("data-comeback", "true")
    | None -> ()

/// Build a report from a decoded game.
///
/// Each row is added only when its data is there. A game with no broadcast
/// listed gets no broadcast row — nothing claims one and fails.
/// `schedule` is the MLB schedule slate, empty until it has been fetched (and
/// permanently empty for a page pinned to a capture, which must not reach the
/// network). An empty list yields no pitcher and no records rows — the same
/// Rule 1 shape as everything else here: absent, never invented.
let reportForState (schedule: Schedule.ScheduledGame list) (state: GameState) (game: Game) : ScoutingReport =
    let rows =
        [ // Production's park factors, keyed on the venue NAME rather than on a
          // team abbreviation, because the venue is what this payload carries.
          // Production reads `game._homeAbbr || game.homeTeam` and its own
          // CC-CMD records two games losing this row when that chain came back
          // empty; there is no chain here to come back empty.
          //
          // A venue with no published factor yields no row — production's
          // Rule 1, and the reason this is `tryParkByVenue` and not a lookup
          // with a neutral default.
          match game.Venue |> Option.bind Scouting.tryParkByVenue with
          | Some f -> yield ParkRow f
          | None -> ()

          // The plate umpire. `/context/date` has a `crew` field; the MLB
          // schedule payload only populates `officials[]` once a game is in
          // progress, which is why production shows an umpire on live cards and
          // not on upcoming ones. An unrated umpire still gets a row — a bare
          // name is production's real output and a complete answer.
          match game.Crew with
          | Some official when official.Trim() <> "" ->
              let key = (official.Split(' ') |> Array.last).ToLower()
              yield UmpireRow(official, Scouting.tryUmpire key)
          | _ -> ()

          // Probable starters and both records, from the schedule payload,
          // joined on venue identity rather than on team names — see
          // `Schedule.tryFindAtVenue` for why names cannot do that job.
          //
          // Both rows come from ONE lookup. Production reads records from a
          // standings array and pitchers from the game, so the two can disagree
          // about which game they describe; here they are the same object.
          match game.Venue |> Option.bind (fun v -> Schedule.tryFindAtVenue v schedule) with
          | None -> ()
          | Some scheduled ->
              let home = Schedule.homeOf scheduled
              let away = Schedule.awayOf scheduled
              // Away pitcher first, then home — production's own order for
              // these two rows, and the order the header reads in.
              match Schedule.pitcherOf away with
              | Some p -> yield PitcherRow(Schedule.teamOf away, p)
              | None -> ()
              match Schedule.pitcherOf home with
              | Some p -> yield PitcherRow(Schedule.teamOf home, p)
              | None -> ()
              // One row, both sides, home first — matching the header's
              // ordering rule rather than the payload's.
              yield RecordsRow(Schedule.teamOf home, Schedule.recordOf home,
                               Schedule.teamOf away, Schedule.recordOf away)

          // The venue table is hand-reviewed and checked against Open-Meteo's
          // resolved timezone daily, so a venue it carries is a fact.
          match game.Venue |> Option.bind Venues.tryFind with
          | Some v -> yield VenueRow(v.Name, v.Roof)
          | None -> ()

          // The odds pair. NotASequence is the real finding — closing_odds is
          // not a closing line — and NoPrices is genuinely no row.
          match oddsStory game.OpeningOdds game.ClosingOdds with
          | NoPrices -> ()
          | SingleSnapshot _ -> yield MarketRow "one snapshot only — nothing to compare"
          | NotASequence _ -> yield MarketRow "open/close not sequenced — one snapshot written twice"
          | Unmoved _ -> yield MarketRow "priced twice, unmoved"
          | Moved(_, _, shift) ->
              yield MarketRow(sprintf "line moved %.1f%% in implied terms" (abs (float shift) * 100.0))

          // Drama, behind the ADR-002 amnesty witness: only a finished game may
          // show the peak, and `formatDramaPeak` demands the witness.
          match amnestyZone state, game.DramaPeak with
          | Some zone, Some(Scored peak) -> yield DramaRow(formatDramaPeak zone peak)
          // The relay's mark is stated as what it is. Printing it as a number
          // put "DRAMA 0" under overtime finals (see `DramaReading`).
          | Some _, Some NotScored -> yield DramaRow "not scored by the relay"
          | _ -> ()

          match Scout.broadcastOf game.Sport game.Streams with
          | Scout.NoBroadcastListed -> ()
          | Scout.NationalOnly outlet -> yield BroadcastRow(sprintf "national only — %s" outlet)
          | Scout.LocalAvailable -> yield BroadcastRow "a regional, team or streaming-only outlet is listed"
          | Scout.StreamingOnly outlets -> yield BroadcastRow(sprintf "streaming only — %s" outlets)
          | Scout.UnrecognisedOutlets raw -> yield BroadcastRow(sprintf "listed, unrecognised — %s" raw)

          match game.Overtime with
          | RegulationOnly -> yield OvertimeRow "regulation"
          | WentToOvertime -> yield OvertimeRow "went to overtime"
          | OvertimeUnknown -> ()

          match Editorial.roundBadgeText game with
          | Some badge -> yield StakesRow badge
          | None -> ()

          match winProbability game with
          | TwoWayWP tw ->
              let hp = float (Units.toPct (Market.twoWayHome tw))
              let ap = float (Units.toPct (Market.twoWayAway tw))
              let favPct = max hp ap
              let favName = if hp >= ap then game.Home else game.Away
              if favPct <= 53.0 then
                  yield MarketTiltRow(sprintf "Coin-flip market (%.0f%% / %.0f%%)" hp ap)
              elif favPct >= 70.0 then
                  yield MarketTiltRow(sprintf "Heavy favourite: %s (%.0f%%)" favName favPct)
              else
                  yield MarketTiltRow(sprintf "%s favoured (%.0f%%)" favName favPct)
          | ThreeWayWP tw ->
              let hp = float (Units.toPct (Market.threeWayHome tw))
              let dp = float (Units.toPct (Market.threeWayDraw tw))
              let ap = float (Units.toPct (Market.threeWayAway tw))
              let favPct = max hp ap
              let favName = if hp >= ap then game.Home else game.Away
              yield MarketTiltRow(sprintf "%s %.0f%% · Draw %.0f%%" favName favPct dp)
          | ThreeWayDrawMissing | NoWinProbability -> () ]

    { Sport = game.Sport; Home = game.Home; Away = game.Away; Rows = rows }

let reportFor (schedule: Schedule.ScheduledGame list) (game: Game) : ScoutingReport =
    reportForState schedule (gameState game) game

// --- the matchup rows (consumers slice 1e) ------------------------------------
//
// The NFL's scouting card carries the same figures as the Dossier's "Tonight's matchup", "Key players", "In the standings" and injury blocks, because they are built by the SAME `Splits`
// functions: a number on this tab cannot differ from the one in the drawer. Only what the plan's Stats-tab row names is kept (the three season EPA rows, the three Next Gen Stats leaders,
// seed, record, home, road, points for and against and streak, and an injury count); the recent-weeks block stays in the Dossier. A feed that was not read or failed is a NOTE on the card
// naming why, and draws no row (absence and failure are not the same appearance). A game that is not the NFL gets no row and no note.
//
// SOCCER (consumers slice 3e): the same rule for a soccer game whose league the page reads a table for. The rows are the plan's Stats-tab row, by the blocks' own labels and from the SAME `Splits`
// functions the Dossier uses: where the clubs stand (Table, Played, Goal diff, Points, Goals for-against), goals per game with its rank, and, for the Premier League only, the FPL squad numbers, key
// players and a count of who FPL flags. Played is kept beside Points because clubs have played different numbers of games (Tottenham and Fulham 12, the rest 13 on the 2026-12-03 capture), so Points
// alone reads against the wrong denominator. The names of the flagged players stay in the Dossier.

/// What the matchup rows read beyond the payload: the nflverse feed and the standings state, the same two the Dossier reads.
type Matchup =
    { Nfl: Nfl.Feed
      Soccer: Soccer.Feed
      College: College.Feed
      Cbb: Cbb.Overlay
      Cfb: Cfb.Overlay
      Fpl: Fpl.Feed
      TeamStats: Clash.Feed
      NbaLeaders: Milestones.SeasonFeed
      MlsMetrics: SoccerIntel.MlsFeed
      Standings: Tables.League -> Splits.StandingsState }

/// Nothing read: an NFL or soccer game's card then says so in a note.
let noMatchup : Matchup = { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }

/// The standings columns the plan's Stats-tab row names (Seed/Home/Road/PF/PA, Streak) and the record, by the block's own labels.
let private standingsKept = [ "Table"; "Record"; "Home"; "Road"; "Points for"; "Points against"; "Streak" ]

/// The soccer table's columns the plan's Stats-tab row names (Table, Goal diff, Points, Goals for-against), with Played beside Points so the points are read against the games played.
let private soccerStandingsKept = [ "Table"; "Played"; "Goal diff"; "Points"; "Goals for-against" ]

/// One `Splits` outcome as card rows and notes. The two clubs go in the HEADER's order (`presentByMatchup`), each named, so a figure cannot be read against the wrong club.
let private matchupRows (game: Game) (keep: string -> bool) (outcome: Splits.Outcome) : Row list * string list =
    match outcome with
    | Splits.NotApplicable -> [], []
    | Splits.Cannot why -> [], [ "Unavailable: " + why ]
    | Splits.Splits(source, rows) ->
        let side (name: string) (value: string) = sprintf "%s: %s" name value
        let text (r: Splits.Row) =
            match presentByMatchup game.Sport (side game.Home r.Home) (side game.Away r.Away) with
            | Contest(first, second) -> sprintf "%s | %s" first second
            | Event _ -> sprintf "%s | %s" (side game.Home r.Home) (side game.Away r.Away)
        [ for r in rows do
              if keep r.Label then
                  yield MatchupRow(r.Label, text r, source) ],
        []

/// The NFL game's rows and notes, in the card's order: season EPA, key players, where the clubs stand, injuries.
let nflMatchup (m: Matchup) (game: Game) : Row list * string list =
    if game.Sport <> Sport.NFL then
        [], []
    else
        let parts =
            [ matchupRows game (fun _ -> true) (Splits.nflSeasonFor m.Nfl game.Sport game.Home game.Away)
              matchupRows game (fun _ -> true) (Splits.nflPlayersFor m.Nfl game.Sport game.Home game.Away)
              matchupRows game (fun l -> List.contains l standingsKept) (Splits.standingsFor m.Standings game.Sport game.Home game.Away)
              matchupRows game (fun _ -> true) (Splits.nflInjuryCountsFor m.Nfl game.Sport game.Home game.Away) ]
        (parts |> List.collect fst), (parts |> List.collect snd)

/// A soccer game's rows and notes, in the card's order: where the clubs stand, goals per game, then (Premier League only) squad numbers, key players and the FPL flag counts, plus MLS attack profile when loaded. A sport the page
/// reads no table for gets no row and no note; a Premier League / MLS block on any other league is `NotApplicable`, so it draws nothing.
let soccerMatchup (m: Matchup) (game: Game) : Row list * string list =
    match Soccer.leagueOf game.Sport with
    | None -> [], []
    | Some _ ->
        let parts =
            [ matchupRows game (fun l -> List.contains l soccerStandingsKept) (Splits.standingsFor m.Standings game.Sport game.Home game.Away)
              matchupRows game (fun _ -> true) (Splits.soccerGoalsFor m.Soccer game)
              matchupRows game (fun _ -> true) (Splits.eplSquadFor m.Fpl m.Soccer game)
              matchupRows game (fun _ -> true) (Splits.eplPlayersFor m.Fpl m.Soccer game)
              matchupRows game (fun _ -> true) (Splits.eplAvailabilityCountsFor m.Fpl m.Soccer game) ]
        let mlsPart =
            match m.MlsMetrics with
            | SoccerIntel.MlsAnswered(Ok _) -> [ matchupRows game (fun _ -> true) (SoccerIntel.mlsProfileFor m.MlsMetrics game) ]
            | _ -> []
        let allParts = parts @ mlsPart
        (allParts |> List.collect fst), (allParts |> List.collect snd)

/// A college game's rows and notes, in the card's order. College basketball: the vendor's net rating and rank and ESPN's poll (the board the card already reads), then where the teams stand and points per game
/// (ESPN's standings). College football: where the teams stand and points per game. Each from the SAME `Splits` functions the Dossier uses. The standings keep the plan's columns (record, home, away, versus
/// the conference, versus the AP Top 25, streak: all six); a feed that was not read or failed is a NOTE naming why, and a sport that is not a college sport gets no row and no note.
let collegeMatchup (m: Matchup) (game: Game) : Row list * string list =
    match College.tableKeyOf game.Sport with
    | None -> [], []
    | Some _ ->
        let parts =
            [ matchupRows game (fun _ -> true) (Splits.cbbValuesFor m.Cbb game)
              matchupRows game (fun _ -> true) (Splits.cfbValuesFor m.Cfb game)
              matchupRows game (fun _ -> true) (Splits.collegeStandingsFor m.College game)
              matchupRows game (fun _ -> true) (Splits.collegePointsFor m.College game) ]
        (parts |> List.collect fst), (parts |> List.collect snd)

/// An NBA game's matchup rows and notes (Record, Last 10, PPG, PPG allowed, Point diff, and season leaders), from the same `Splits` functions the Dossier reads.
let nbaMatchup (m: Matchup) (game: Game) : Row list * string list =
    if game.Sport <> Sport.NBA then [], []
    else
        let parts =
            [ matchupRows game (fun _ -> true) (Splits.splitsFor m.TeamStats game.Sport game.Home game.Away)
              matchupRows game (fun _ -> true) (Splits.nbaLeadersFor m.NbaLeaders game.Sport game.Home game.Away) ]
        (parts |> List.collect fst), (parts |> List.collect snd)

/// A game's report with its matchup rows, and the notes for the feeds that did not load.
let reportWith (m: Matchup) (schedule: Schedule.ScheduledGame list) (state: GameState) (game: Game) : ScoutingReport * string list =
    let report = reportForState schedule state game
    let nflRows, nflNotes = nflMatchup m game
    let soccerRows, soccerNotes = soccerMatchup m game
    let collegeRows, collegeNotes = collegeMatchup m game
    let nbaRows, nbaNotes = nbaMatchup m game
    { report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes

let renderWithStates (mount: HTMLElement) (schedule: Schedule.ScheduledGame list) (games: Game list) (states: Map<string, GameState>) (m: Matchup) =
    mount.innerHTML <- ""
    let panel = child mount (el "div" "st-panel" "")
    child panel (el "h2" "" "Stats") |> ignore
    child panel (el "p" "st-panel__what"
                    ("One scouting report per game, built from what this payload actually "
                     + "carries. A row exists only when its data does — nothing here claims "
                     + "a field and then reports it unresolved.")) |> ignore

    match games with
    | [] -> child panel (el "p" "st-empty" "No games on this slate.") |> ignore
    | _ ->
        let reports = child panel (el "div" "st-reports" "")
        for game in games |> List.sortBy (fun g -> g.Id) do
            let st = Map.tryFind game.Id states |> Option.defaultWith (fun () -> gameState game)
            let report, notes = reportWith m schedule st game
            renderReport reports report notes st

let render (mount: HTMLElement) (schedule: Schedule.ScheduledGame list) (games: Game list) =
    renderWithStates mount schedule games Map.empty noMatchup
