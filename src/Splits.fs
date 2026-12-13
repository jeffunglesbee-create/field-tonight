module Splits

open Desk
open Standings

// TONIGHT'S MATCHUP SPLITS (CC-CMD 3i): the two teams' season numbers side by side, from the feeds the page already reads for Scout's Gate C (`Clash.Feed`), each row attributed.
//
//   NBA  record, last 10, points for / against per game, point difference            (ESPN standings; named PPG, never a "rating")
//   NHL  power play %, penalty kill %, goals for / against per game                   (NHL.com team summary)
//
// NOT here, by ruling: NBA Off/Def Rating and NHL 5v5 xGF% (no live source); NHL record, last 10 and streak (a third feed, `/nhl/v1/standings/now`, which this page reads only for the
// standings tab). A team the table cannot place, or a feed that was not read, is `Cannot` with the reason: never a row of blanks, never a number from somewhere else.

type Row = { Label: string; Home: string; Away: string }

type Outcome =
    /// `Source` is printed once under the block.
    | Splits of source: string * rows: Row list
    | NotApplicable
    | Cannot of reason: string

let private nba (rows: NbaRow list) (home: string) (away: string) : Outcome =
    match Clash.findRow (fun (r: NbaRow) -> r.Team) rows home, Clash.findRow (fun (r: NbaRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NBA standings (%s)" why)
    | Ok h, Ok a ->
        let row label (f: NbaRow -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            "ESPN",
            [ row "Record" (fun r -> sprintf "%d-%d" r.Wins r.Losses)
              row "Last 10" (fun r -> r.LastTen)
              row "PPG" (fun r -> sprintf "%.1f" r.AvgPointsFor)
              row "PPG allowed" (fun r -> sprintf "%.1f" r.AvgPointsAgainst)
              row "Point diff" (fun r -> sprintf "%+.1f" r.Diff) ]
        )

let private nhl (rows: NhlSummaryRow list) (home: string) (away: string) : Outcome =
    match Clash.findRow (fun (r: NhlSummaryRow) -> r.Team) rows home, Clash.findRow (fun (r: NhlSummaryRow) -> r.Team) rows away with
    | Error why, _ | _, Error why -> Cannot(sprintf "the NHL team summary (%s)" why)
    | Ok h, Ok a ->
        let row label (f: NhlSummaryRow -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            "NHL.com",
            [ row "Power play" (fun r -> sprintf "%.1f%%" (r.PowerPlayPct * 100.0))
              row "Penalty kill" (fun r -> sprintf "%.1f%%" (r.PenaltyKillPct * 100.0))
              row "Goals for / game" (fun r -> sprintf "%.2f" r.GoalsForPerGame)
              row "Goals against / game" (fun r -> sprintf "%.2f" r.GoalsAgainstPerGame) ]
        )

let splitsFor (feed: Clash.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    match sport with
    | Sport.NBA ->
        match feed with
        | Clash.NotRead -> Cannot "NBA team stats (not read yet)"
        | Clash.Answered(Clash.Failed why, _) -> Cannot(sprintf "NBA team stats (%s)" why)
        | Clash.Answered(Clash.Loaded rows, _) -> nba rows home away
    | Sport.NHL ->
        match feed with
        | Clash.NotRead -> Cannot "NHL team stats (not read yet)"
        | Clash.Answered(_, Clash.Failed why) -> Cannot(sprintf "NHL team stats (%s)" why)
        | Clash.Answered(_, Clash.Loaded rows) -> nhl rows home away
    | _ -> NotApplicable

// ── the standings rows ─────────────────────────────────────────────────

/// What the page has read of a league's table: not yet, the sections, or why not.
type StandingsState =
    | StandingsNotRead
    | StandingsLoaded of Tables.Section list
    | StandingsFailed of string

/// The words for a table's terse column heads, in the block's own labels. A column this does not know keeps its head.
let private columnLabel (c: string) =
    match c with
    | "W-L" | "W-L-OT" | "W-D-L" | "W-L-T" -> "Record"
    | "GP" | "P" -> "Played"
    | "PTS" -> "Points"
    | "GD" -> "Goal diff"
    | "L10" -> "Last 10"
    | "STRK" -> "Streak"
    | "GF-GA" -> "Goals for-against"
    | "PCT" -> "Win pct"
    | "HOME" -> "Home"
    | "ROAD" -> "Road"
    | "PF" -> "Points for"
    | "PA" -> "Points against"
    | "DIFF" -> "Point diff"
    | other -> other

/// Where the two teams stand: the table's own row for each (rank and every column the table prints), from the same decoded table as the Standings tab. NHL (record, last 10, streak),
/// the NFL (seed, record, home, road, points for and against, streak), MLS, the Premier League and the UEFA league phase. The NBA's record and last 10 are in the matchup block already, so it has no second block; every other sport has none.
/// A team the table cannot place (none, or more than one row answers to the name) is `Cannot` with the reason; a table not read or failed is `Cannot` with that.
let standingsFor (state: Tables.League -> StandingsState) (sport: Sport) (home: string) (away: string) : Outcome =
    match Tables.all |> List.tryFind (fun l -> Tables.sportOf l = sport && l <> Tables.Nba) with
    | None -> NotApplicable
    | Some league ->
        match state league with
        | StandingsNotRead -> Cannot(sprintf "%s standings (not read yet)" (Tables.label league))
        | StandingsFailed why -> Cannot(sprintf "%s standings (%s)" (Tables.label league) why)
        | StandingsLoaded sections ->
            let find (team: string) : Result<Tables.Section * Tables.Row, string> =
                match Tables.placeAmong (fun (_, r: Tables.Row) -> r.Team) [ for s in sections do for r in s.Rows -> (s, r) ] team with
                | [ one ] -> Ok one
                | [] -> Error(sprintf "%s is not in the table" team)
                | _ -> Error(sprintf "%s names more than one row of the table" team)
            match find home, find away with
            | Error why, _ | _, Error why -> Cannot(sprintf "%s standings (%s)" (Tables.label league) why)
            | Ok(hs, hr), Ok(as', ar) ->
                let place (s: Tables.Section) (r: Tables.Row) = if sections.Length > 1 then sprintf "#%d %s" r.Rank s.Heading else sprintf "#%d" r.Rank
                let cells (s: Tables.Section) (r: Tables.Row) = List.zip s.Columns r.Cells |> Map.ofList
                let hc, ac = cells hs hr, cells as' ar
                let columns = hs.Columns |> List.filter (fun c -> Map.containsKey c ac)
                let source = match sport with Sport.NHL -> "NHL.com" | _ -> "ESPN"
                Splits(
                    source,
                    { Label = "Table"; Home = place hs hr; Away = place as' ar }
                    :: [ for c in columns -> { Label = columnLabel c; Home = Map.find c hc; Away = Map.find c ac } ]
                )

// ── NFL: the nflverse feeds (`Nfl.fs`), as three blocks of the Dossier's Overview ─────────────────────────────────────────────────────────────────────────────────────────────────────
//
//   Tonight's matchup       offense EPA/play, defense EPA/play allowed, offense success rate, each with the club's rank of 32            (`team_epa.json`)
//   Recent weeks            the same three over the recent window beside the season, and the builder's own difference                   (`team_epa_recent.json`)
//   Key players             each club's lead passer (CPOE, time to throw), rusher (yards over expected, efficiency), receiver (separation, YAC above expected)   (Next Gen Stats)
//
// Each block is its own source and fails on its own, named: a feed that was not read, or could not be read, is `Cannot` with its reason; a game whose clubs the 32 do not place is `Cannot`
// too, never a row of blanks and never a number from another club. A sport that is not the NFL is `NotApplicable` (nothing drawn). Commodity figures only (ADR-002 Rule F): nothing
// here says whom to watch, and the ranks are arithmetic over the feed's own 32 rows.

/// The two clubs a game's team names place among the 32, or why not. The slate says "Chiefs", the table "Kansas City Chiefs": `Clash.findRow`'s whole-word rule joins them.
let private nflClubs (home: string) (away: string) : Result<Nfl.Club * Nfl.Club, string> =
    match Clash.findRow (fun (c: Nfl.Club) -> c.Name) Nfl.clubs home, Clash.findRow (fun (c: Nfl.Club) -> c.Name) Nfl.clubs away with
    | Ok h, Ok a -> Ok(h, a)
    | Error why, _
    | _, Error why -> Error why

let private stampDay (stamp: string) = if stamp.Length >= 10 then stamp.Substring(0, 10) else stamp

let private nflBlock
    (what: string)
    (pick: Nfl.Sources -> Result<'t, string>)
    (build: 't -> Nfl.Club -> Nfl.Club -> Outcome)
    (feed: Nfl.Feed)
    (sport: Sport)
    (home: string)
    (away: string)
    : Outcome =
    match sport with
    | Sport.NFL ->
        match feed with
        | Nfl.NotRead -> Cannot(sprintf "%s (not read yet)" what)
        | Nfl.Answered sources ->
            match pick sources with
            | Error why -> Cannot(sprintf "%s (%s)" what why)
            | Ok loaded ->
                match nflClubs home away with
                | Error why -> Cannot(sprintf "%s (%s)" what why)
                | Ok(h, a) -> build loaded h a
    | _ -> NotApplicable

let private signedEpa (v: float) = sprintf "%+.3f" v

/// Season EPA, with each club's rank of the 32 (1 is best: highest on offense, LOWEST on defense, where the figure is EPA allowed).
let nflSeasonFor (feed: Nfl.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    nflBlock "NFL team EPA" (fun s -> s.SeasonEpa) (fun (t: Nfl.SeasonTable) h a ->
        match Map.tryFind h.Code t.Rows, Map.tryFind a.Code t.Rows with
        | Some he, Some ae ->
            let all (f: Nfl.Epa -> float) = t.Rows |> Map.toList |> List.map (snd >> f)
            let cell (f: Nfl.Epa -> float) (higherIsBetter: bool) (fmt: float -> string) (e: Nfl.Epa) =
                sprintf "%s (#%d)" (fmt (f e)) (Nfl.rankOf higherIsBetter (f e) (all f))
            let row label f higherIsBetter fmt = { Label = label; Home = cell f higherIsBetter fmt he; Away = cell f higherIsBetter fmt ae }
            Splits(
                sprintf "nflverse play-by-play, %d season, updated %s" t.Season (stampDay t.Updated),
                [ row "Offense EPA/play" (fun e -> e.OffEpaPerPlay) true signedEpa
                  row "Defense EPA/play allowed" (fun e -> e.DefEpaPerPlay) false signedEpa
                  row "Offense success rate" (fun e -> e.OffSuccessRate) true (fun v -> sprintf "%.1f%%" (v * 100.0)) ]
            )
        | None, _ -> Cannot(sprintf "NFL team EPA (%s is not in the table)" h.Name)
        | _, None -> Cannot(sprintf "NFL team EPA (%s is not in the table)" a.Name))
        feed sport home away

/// The recent window beside the season. The window is by weeks, so a club on a bye shows fewer games than weeks and the row says so.
let nflRecentFor (feed: Nfl.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    nflBlock "NFL recent EPA" (fun s -> s.RecentEpa) (fun (t: Nfl.RecentTable) h a ->
        match Map.tryFind h.Code t.Rows, Map.tryFind a.Code t.Rows with
        | Some hr, Some ar ->
            let epa (last: float) (season: float) (delta: float) = sprintf "%s (season %s, %s)" (signedEpa last) (signedEpa season) (signedEpa delta)
            let row label (f: Nfl.Recent -> string) = { Label = label; Home = f hr; Away = f ar }
            Splits(
                sprintf "nflverse play-by-play, recent weeks against the season, updated %s" (stampDay t.Updated),
                [ row "Window" (fun r -> sprintf "weeks %d-%d, %d games" r.Window.FromWeek r.Window.ToWeek r.Window.Games)
                  row "Offense EPA/play" (fun r -> epa r.Last.OffEpaPerPlay r.ToDate.OffEpaPerPlay r.Delta.OffEpa)
                  row "Defense EPA/play allowed" (fun r -> epa r.Last.DefEpaPerPlay r.ToDate.DefEpaPerPlay r.Delta.DefEpa)
                  row "Offense success rate" (fun r ->
                      sprintf "%.1f%% (season %.1f%%, %+.1f pts)" (r.Last.OffSuccessRate * 100.0) (r.ToDate.OffSuccessRate * 100.0) (r.Delta.OffSuccess * 100.0)) ]
            )
        | None, _ -> Cannot(sprintf "NFL recent EPA (%s is not in the table)" h.Name)
        | _, None -> Cannot(sprintf "NFL recent EPA (%s is not in the table)" a.Name))
        feed sport home away

/// Each club's lead passer, rusher and receiver from Next Gen Stats. A club NGS does not list in a file has "not on the NGS list" in that cell; a row neither club has is not drawn; a file that
/// failed is named in the source line beside the rows of the files that loaded, and when every file failed the block is `Cannot` with all three reasons.
let nflPlayersFor (feed: Nfl.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    nflBlock "NFL Next Gen Stats" (fun s -> Ok s) (fun (s: Nfl.Sources) h a ->
        let notListed = "not on the NGS list"
        let part (label: string) (source: Result<'p list, string>) (lead: 'p list -> string -> 'p option) (text: 'p -> string) : Result<Row option, string> =
            match source with
            | Error why -> Error(sprintf "%s: %s" (label.ToLowerInvariant()) why)
            | Ok rows ->
                match lead rows h.Code, lead rows a.Code with
                | None, None -> Ok None
                | l, r ->
                    Ok(
                        Some
                            { Label = label
                              Home = l |> Option.map text |> Option.defaultValue notListed
                              Away = r |> Option.map text |> Option.defaultValue notListed }
                    )
        let parts =
            [ part "Quarterback" s.Passing Nfl.leadPasser (fun p -> sprintf "%s · CPOE %+.1f · %.2f s to throw" p.Name p.Cpoe p.TimeToThrow)
              part "Lead rusher" s.Rushing Nfl.leadRusher (fun p ->
                  sprintf "%s · RYOE %+.0f (%+.2f/att) · efficiency %.2f" p.Name p.YardsOverExpected p.YardsOverExpectedPerAttempt p.Efficiency)
              part "Lead receiver" s.Receiving Nfl.leadReceiver (fun p -> sprintf "%s · separation %.1f yd · YAC+ %+.1f" p.Name p.Separation p.YacAboveExpected) ]
        let rows = parts |> List.choose (fun p -> match p with Ok(Some r) -> Some r | _ -> None)
        let failures = parts |> List.choose (fun p -> match p with Error why -> Some why | _ -> None)
        match rows, failures with
        | [], [] -> Cannot "NFL Next Gen Stats (neither club is on any of the three lists)"
        | [], _ -> Cannot(sprintf "NFL Next Gen Stats (%s)" (String.concat "; " failures))
        | _, [] -> Splits("nflverse Next Gen Stats, the club's leader by attempts or targets", rows)
        | _, _ -> Splits(sprintf "nflverse Next Gen Stats, the club's leader by attempts or targets; unavailable: %s" (String.concat "; " failures), rows))
        feed sport home away

/// A listed player as the block prints him: the name, the position and the cause as the report words it ("Omarr Norman-Lott (DT) · Not injury related - personal matter").
let private listedText (p: Nfl.Listed) = if p.Injury.Trim() = "" then sprintf "%s (%s)" p.Name p.Position else sprintf "%s (%s) · %s" p.Name p.Position p.Injury

/// Who is Out, Doubtful or Questionable in each club's latest report, with the report's week (clubs differ: a bye leaves a club's report a week behind). A designation row is drawn only when a club
/// has someone in it; when neither does, one row says "none". The players on the practice report with no game-day designation are counted, never listed as if they were out.
let nflAvailabilityFor (feed: Nfl.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    nflBlock "NFL injury report" (fun s -> s.Injuries) (fun (report: Nfl.InjuryReport) h a ->
        match Nfl.availabilityOf report.Rows h.Code, Nfl.availabilityOf report.Rows a.Code with
        | Some hv, Some av ->
            let row label (f: Nfl.Availability -> string) = { Label = label; Home = f hv; Away = f av }
            let names (xs: Nfl.Listed list) = if List.isEmpty xs then "none" else xs |> List.map listedText |> String.concat "; "
            let designated =
                [ "Out", (fun (v: Nfl.Availability) -> v.Out)
                  "Doubtful", (fun (v: Nfl.Availability) -> v.Doubtful)
                  "Questionable", (fun (v: Nfl.Availability) -> v.Questionable) ]
                |> List.filter (fun (_, pick) -> not (List.isEmpty (pick hv)) || not (List.isEmpty (pick av)))
                |> List.map (fun (label, pick) -> row label (fun v -> names (pick v)))
            let designationRows = if List.isEmpty designated then [ row "Out, doubtful or questionable" (fun _ -> "none") ] else designated
            Splits(
                sprintf "nflverse injury reports, updated %s" (stampDay report.Updated),
                [ row "Report" (fun v -> sprintf "week %d" v.Week) ]
                @ designationRows
                @ [ row "Others on the report" (fun v -> sprintf "%d, no game designation" v.NotDesignated) ]
            )
        | None, _ -> Cannot(sprintf "NFL injury report (%s is not in the report)" h.Name)
        | _, None -> Cannot(sprintf "NFL injury report (%s is not in the report)" a.Name))
        feed sport home away

/// The same report counted, for the Stats tab's scouting card (one row per card; the names are in the Dossier): "2 out · 1 doubtful · 3 questionable (week 13)" for each club.
let nflInjuryCountsFor (feed: Nfl.Feed) (sport: Sport) (home: string) (away: string) : Outcome =
    nflBlock "NFL injury report" (fun s -> s.Injuries) (fun (report: Nfl.InjuryReport) h a ->
        match Nfl.availabilityOf report.Rows h.Code, Nfl.availabilityOf report.Rows a.Code with
        | Some hv, Some av ->
            let counts (v: Nfl.Availability) =
                sprintf "%d out · %d doubtful · %d questionable (week %d)" (List.length v.Out) (List.length v.Doubtful) (List.length v.Questionable) v.Week
            Splits(sprintf "nflverse injury reports, updated %s" (stampDay report.Updated), [ { Label = "Injuries"; Home = counts hv; Away = counts av } ])
        | None, _ -> Cannot(sprintf "NFL injury report (%s is not in the report)" h.Name)
        | _, None -> Cannot(sprintf "NFL injury report (%s is not in the report)" a.Name))
        feed sport home away

// ── ESPN match summary on Dossier open: each club's last five games and the head-to-head (consumers slice 2) ───────────────────────────────────────────────────────────────────────────────

/// A summary read for this game's sport, or why not. `notApplicable` is a sport with no probed summary route (no request is made for it); the rest follow the page's reading.
let private summaryBlock (feed: EspnSummary.Feed) (sport: Sport) (notApplicable: 'a) (cannot: string -> 'a) (read: EspnSummary.Summary -> 'a) : 'a =
    match EspnSummary.leagueOf sport with
    | None -> notApplicable
    | Some _ ->
        match feed with
        | EspnSummary.NotRead -> cannot "ESPN match summary (not read yet)"
        | EspnSummary.Pending -> cannot "ESPN match summary (reading it now)"
        | EspnSummary.Failed why -> cannot (sprintf "ESPN match summary (%s)" why)
        | EspnSummary.Read s -> read s

/// "W W L W W", oldest first, as ESPN lists the games.
let private resultsText (r: EspnSummary.Recent) : string =
    if List.isEmpty r.Games then "none listed" else r.Games |> List.map (fun g -> EspnSummary.markLetter g.Mark) |> String.concat " "

/// Wins, draws and losses over the listed games. A soccer club's record is W-D-L; another sport's is W-L, with the ties after it when there are any.
let private recordText (sport: Sport) (r: EspnSummary.Recent) : string =
    let n (m: EspnSummary.Mark) = r.Games |> List.filter (fun g -> g.Mark = m) |> List.length
    let w, d, l = n EspnSummary.Won, n EspnSummary.Drawn, n EspnSummary.Lost
    if List.isEmpty r.Games then "none listed"
    elif (sportMeta sport).IsSoccer then sprintf "%d-%d-%d" w d l
    elif d > 0 then sprintf "%d-%d-%d" w l d
    else sprintf "%d-%d" w l

/// What the club scored and conceded over the listed games, from the home and away scores ESPN sends (never from its winner-first `score` text).
let private scoredConcededText (r: EspnSummary.Recent) : string =
    if List.isEmpty r.Games then "none listed"
    else sprintf "%d-%d" (r.Games |> List.sumBy (fun g -> g.For)) (r.Games |> List.sumBy (fun g -> g.Against))

/// The most recent game: "W 26-13 vs Green Bay Packers (2026-11-26, NFL)", the club's own score first.
let private lastGameText (r: EspnSummary.Recent) : string =
    match List.tryLast r.Games with
    | None -> "none listed"
    | Some g ->
        sprintf "%s %d-%d %s %s (%s, %s)" (EspnSummary.markLetter g.Mark) g.For g.Against (match g.Played with EspnSummary.AtHome | EspnSummary.NeutralSite -> "vs" | EspnSummary.OnRoad -> "@") g.Opponent (stampDay g.Date) g.Competition

/// Each club's last five games, from ESPN's match summary: the results oldest first, the record, what was scored and conceded, and the latest game.
let recentGamesFor (feed: EspnSummary.Feed) (sport: Sport) : Outcome =
    summaryBlock feed sport NotApplicable Cannot (fun s ->
        match s.Form with
        | Error why -> Cannot(sprintf "ESPN match summary (%s)" why)
        | Ok f ->
            let row label (text: EspnSummary.Recent -> string) = { Label = label; Home = text f.HomeRecent; Away = text f.AwayRecent }
            Splits(
                "ESPN match summary",
                [ row "Results (oldest first)" resultsText
                  row "Record" (recordText sport)
                  row "Scored-conceded" scoredConcededText
                  row "Latest game" lastGameText ]
            ))

/// The head-to-head the Dossier lists: ESPN's own sentence and its meetings, newest first, one line each.
type Meetings =
    | Meetings of source: string * summary: string * lines: string list
    | MeetingsNotApplicable
    | MeetingsCannot of reason: string

let headToHeadFor (feed: EspnSummary.Feed) (sport: Sport) : Meetings =
    summaryBlock feed sport MeetingsNotApplicable MeetingsCannot (fun s ->
        match s.Series with
        | Error why -> MeetingsCannot(sprintf "ESPN match summary (%s)" why)
        | Ok h ->
            let line (m: EspnSummary.Meeting) =
                sprintf "%s · %s %d-%d %s%s" (stampDay m.Date) m.HomeName m.HomeScore m.AwayScore m.AwayName (match m.Competition with Some c -> " · " + c | None -> "")
            Meetings("ESPN match summary", h.Summary, h.Meetings |> List.map line))

// ── The Premier League's squads from Fantasy Premier League (`Fpl.fs`), three blocks (consumers slice 3b) ───────────────────────────────────────────────────────────────────────────────────
//
//   Squad, season to date   the players' expected goals and goals added up, each with the club's rank of the 20
//   Key players             the club's top threat (expected goals + assists), top creator (expected assists) and in-form player
//   Unavailable             the players FPL flags doubtful, injured, not available or suspended, with its own words
//
// Pull only, once per slate and only for a slate with a Premier League game. The clubs are placed by the slate row's ESPN team ids in ESPN's table (`Soccer.clubsOf`), and that table's
// abbreviation names the FPL club (`Fpl.clubOfAbbrev`): one way to place a club, and a refusal naming the step that failed. A sport that is not the Premier League is `NotApplicable`.

/// Leads with "FPL": the Stats tab prints a source's first word as the tag beside a row (`Stats.sourceTag`), and "Fantasy" alone names nothing.
let private fplSource = "FPL (Fantasy Premier League), season to date"

let private fplBlock (what: string) (build: Fpl.Squad -> Fpl.Squad -> Outcome) (fpl: Fpl.Feed) (soccer: Soccer.Feed) (g: Game) : Outcome =
    match g.Sport with
    | Sport.EPL ->
        match fpl with
        | Fpl.NotRead -> Cannot(sprintf "%s (not read yet)" what)
        | Fpl.Answered(Error why) -> Cannot(sprintf "%s (%s)" what why)
        | Fpl.Answered(Ok b) ->
            match Soccer.rowsFor soccer g.Sport |> Result.bind (fun rows -> Soccer.clubsOf rows g) with
            | Error why -> Cannot(sprintf "%s (placing the clubs: %s)" what why)
            | Ok(h, a) ->
                match Fpl.clubOfAbbrev b h.Abbrev, Fpl.clubOfAbbrev b a.Abbrev with
                | Ok hc, Ok ac -> build (Fpl.squadFor b hc) (Fpl.squadFor b ac)
                | Error why, _
                | _, Error why -> Cannot(sprintf "%s (%s)" what why)
    | _ -> NotApplicable

/// Squad expected goals and the players' goals, with each club's rank of the 20 (1 is most). The goals are the PLAYERS' goals, which are not the table's goals for (see `Fpl.fs`).
let eplSquadFor (fpl: Fpl.Feed) (soccer: Soccer.Feed) (g: Game) : Outcome =
    fplBlock "Premier League squad numbers" (fun h a ->
        let row label (f: Fpl.Squad -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            sprintf "%s; ranked among the 20 clubs" fplSource,
            [ row "Squad xG" (fun s -> sprintf "%.2f (#%d)" s.Xg s.XgRank)
              row "Players' goals" (fun s -> sprintf "%d (#%d)" s.Goals s.GoalsRank) ]
        ))
        fpl soccer g

/// A player's availability as a trailing word, empty for an available player.
let private fplFlag (p: Fpl.Player) : string =
    match p.Status with
    | Fpl.Doubtful -> " — doubtful"
    | Fpl.Injured -> " — injured"
    | Fpl.NotAvailable -> " — not available"
    | Fpl.Suspended -> " — suspended"
    | Fpl.Available
    | Fpl.Left -> ""

/// The players level at the top of a measure, named whole with the value; "none above 0" when no player is above zero.
let private standoutText (fmt: float -> string) (s: Fpl.Standout option) : string =
    match s with
    | None -> "none above 0"
    | Some top ->
        let who = top.Who |> List.map (fun p -> sprintf "%s (%s)%s" p.Name (Fpl.positionLabel p.Position) (fplFlag p)) |> String.concat ", "
        sprintf "%s · %s" who (fmt top.Value)

/// Each club's top threat (expected goals + assists), top creator (expected assists) and in-form player, a tie named whole. A player FPL flags is marked so in the cell.
let eplPlayersFor (fpl: Fpl.Feed) (soccer: Soccer.Feed) (g: Game) : Outcome =
    fplBlock "Premier League key players" (fun h a ->
        let row label (f: Fpl.Squad -> string) = { Label = label; Home = f h; Away = f a }
        Splits(
            sprintf "%s; players still at the club" fplSource,
            [ row "Top threat (xG + xA)" (fun s -> standoutText (sprintf "%.2f") s.Threat)
              row "Top creator (xA)" (fun s -> standoutText (sprintf "%.2f") s.Creator)
              row "In form (points a game)" (fun s -> standoutText (sprintf "%.1f") s.InForm) ]
        ))
        fpl soccer g

/// Who FPL flags for each club, most minutes first, with FPL's own words ("Hamstring injury - 75% chance of playing"). A club with no one flagged says "none flagged by FPL".
let eplAvailabilityFor (fpl: Fpl.Feed) (soccer: Soccer.Feed) (g: Game) : Outcome =
    fplBlock "Premier League availability" (fun h a ->
        let names (s: Fpl.Squad) =
            if List.isEmpty s.Unavailable then "none flagged by FPL"
            else s.Unavailable |> List.map (fun p -> sprintf "%s (%s) · %s" p.Name (Fpl.positionLabel p.Position) (if p.News.Trim() = "" then "no reason given" else p.News.Trim())) |> String.concat "; "
        Splits(fplSource, [ { Label = "Flagged"; Home = names h; Away = names a } ]))
        fpl soccer g

/// The same flags counted, for the Stats tab's scouting card (one row per card; the names and FPL's reasons are in the Dossier): "1 injured · 2 doubtful · 0 suspended · 0 not available" for each club.
let eplAvailabilityCountsFor (fpl: Fpl.Feed) (soccer: Soccer.Feed) (g: Game) : Outcome =
    fplBlock "Premier League availability" (fun h a ->
        let counts (s: Fpl.Squad) =
            let n (status: Fpl.Status) = s.Unavailable |> List.filter (fun p -> p.Status = status) |> List.length
            sprintf "%d injured · %d doubtful · %d suspended · %d not available" (n Fpl.Injured) (n Fpl.Doubtful) (n Fpl.Suspended) (n Fpl.NotAvailable)
        Splits(fplSource, [ { Label = "Flagged by FPL"; Home = counts h; Away = counts a } ]))
        fpl soccer g

// ── Goals per game, for every soccer league the page reads a table for (consumers slice 3c) ──────────────────────────────────────────────────────────────────────────────────────────────
//
// Each club's goals for and goals against PER GAME PLAYED from ESPN's league table, with its rank among the clubs that have played (1 is the most scored and the fewest conceded). Per game, because the
// clubs have played different numbers of games and a season total is not comparable between them (`Soccer.fs`). The two clubs are placed by the slate row's ESPN team ids (`Soccer.clubsOf`); a row
// without them, a table not read or failed, a club the table does not have and a club with no game played are each `Cannot` with the reason, never a row of blanks. A sport with no table read is
// `NotApplicable`. Commodity figures only (ADR-002 Rule F): the table's own counts divided by games played.

/// "1.54 (#3 of 20)": the rate to two places, the rank, and how many clubs are ranked.
let private rateCell (value: float) (rank: int) (ofClubs: int) : string = sprintf "%.2f (#%d of %d)" value rank ofClubs

let soccerGoalsFor (feed: Soccer.Feed) (g: Game) : Outcome =
    match Soccer.leagueOf g.Sport with
    | None -> NotApplicable
    | Some _ ->
        let placed =
            Soccer.rowsFor feed g.Sport
            |> Result.bind (fun rows -> Soccer.clubsOf rows g |> Result.map (fun (h, a) -> rows, h, a))
        match placed with
        | Error why -> Cannot(sprintf "Goals per game (%s)" why)
        | Ok(rows, h, a) ->
            match Soccer.ratesOf rows h, Soccer.ratesOf rows a with
            | Ok hr, Ok ar ->
                let row label (f: Soccer.Rates -> string) = { Label = label; Home = f hr; Away = f ar }
                Splits(
                    "ESPN league table, season to date; goals per game played, 1 is the most scored and the fewest conceded",
                    [ row "Goals for / game" (fun r -> rateCell r.ForPerGame r.ForRank r.Of)
                      row "Goals against / game" (fun r -> rateCell r.AgainstPerGame r.AgainstRank r.Of) ]
                )
            | Error why, _
            | _, Error why -> Cannot(sprintf "Goals per game (%s)" why)

// ── College football and basketball, from ESPN's standings (consumers slice 4, 2026-12-04) ───────────────────────────────────────────────
//
// Two blocks of the Dossier, each its own `Outcome`, from the typed tables `College.fs` holds (ESPN's `/espn-standings/<sport>/<league>/standings`, read once per slate, only when a game of that sport is on it):
//
//   In the standings   record, home, away, versus the conference, versus AP-ranked teams, streak (both sports)   the table's own text, each beside the team it belongs to
//   Points per game    points for and against per game played, each with its rank of the table's teams; CFB adds the season totals and the difference (the plan's PF/PA/Diff)
//
// The two teams are placed by the slate row's ESPN team ids (`College.teamsOf`); a row without them, a table not read or failed, and a team the table does not hold (a CBB visitor outside the 365, named) are
// each `Cannot` with the reason, never a row of blanks. A sport with no table is `NotApplicable`. Commodity figures only (ADR-002 Rule F): the table's own records and counts, and arithmetic over them, with
// the source printed. The CBB net rating, its rank and the AP poll rank are NOT here: they are on the card already (`Cbb.valuesLine`), from the vendor and ESPN's poll.

let private collegeSource = "ESPN standings, season to date"

let private collegePlaced (feed: College.Feed) (g: Game) : Result<CollegeRow list * CollegeRow * CollegeRow, string> =
    College.rowsFor feed g.Sport
    |> Result.bind (fun rows -> College.teamsOf rows g |> Result.map (fun (h, a) -> rows, h, a))

let collegeStandingsFor (feed: College.Feed) (g: Game) : Outcome =
    match College.tableKeyOf g.Sport with
    | None -> NotApplicable
    | Some _ ->
        match collegePlaced feed g with
        | Error why -> Cannot(sprintf "College standings (%s)" why)
        | Ok(_, h, a) ->
            let row label (f: CollegeRow -> string) = { Label = label; Home = f h; Away = f a }
            Splits(
                collegeSource,
                [ row "Record" (fun r -> r.Overall)
                  row "Home" (fun r -> r.Home)
                  row "Away" (fun r -> r.Away)
                  row "vs Conference" (fun r -> r.VsConf)
                  row "vs AP Top 25" (fun r -> r.VsTop25)
                  row "Streak" (fun r -> r.Streak) ]
            )

let collegePointsFor (feed: College.Feed) (g: Game) : Outcome =
    match College.tableKeyOf g.Sport with
    | None -> NotApplicable
    | Some _ ->
        match collegePlaced feed g with
        | Error why -> Cannot(sprintf "Points per game (%s)" why)
        | Ok(rows, h, a) ->
            match College.ratesOf rows h, College.ratesOf rows a with
            | Ok hr, Ok ar ->
                let row label (f: College.Rates -> string) = { Label = label; Home = f hr; Away = f ar }
                let perGame =
                    [ row "Points for / game" (fun r -> rateCell r.ForPerGame r.ForRank r.Of)
                      row "Points against / game" (fun r -> rateCell r.AgainstPerGame r.AgainstRank r.Of) ]
                let totals =
                    if g.Sport = Sport.CFB then
                        [ row "Points for" (fun r -> string r.Team.PointsFor)
                          row "Points against" (fun r -> string r.Team.PointsAgainst)
                          row "Point diff" (fun r -> if r.Team.Diff = 0 then "0" else sprintf "%+d" r.Team.Diff) ]
                    else []
                Splits("ESPN standings, season to date; points per game played, 1 is the most scored and the fewest allowed", totals @ perGame)
            | Error why, _
            | _, Error why -> Cannot(sprintf "Points per game (%s)" why)

// ── College basketball: the vendor's net rating and ESPN's poll, from the board the page already reads (consumers slice 4, 2026-12-04) ─────────────────────────────────────────────────────────
//
// The board (`Cbb.Overlay`, `/v2/games?sport=cbb`, read once per slate before the slate is drawn) carries per side the vendor's conference, net rating and national net rank and ESPN's poll rank. The card already
// prints them as one line (`Cbb.valuesLine`); this is the same numbers as the Dossier's and the Stats card's rows, with the vendor's credit line as the source, which its terms ask to be shown beside the data. A side the vendor has no team
// for is said to be one (never blank, never guessed); a poll rank is "unranked" when the board carries no rank for a side that has the key (measured on the 2026-12-03 board: all 58 sides carry `curatedRank`, 57 of them 99 = unranked).

let cbbValuesFor (overlay: Cbb.Overlay) (g: Game) : Outcome =
    if g.Sport <> Sport.CBB then
        NotApplicable
    else
        match Cbb.creditOf overlay, Cbb.valuesFor overlay g with
        | None, _ -> Cannot "College basketball ratings (the relay attached none to this board)"
        | _, None -> Cannot "College basketball ratings (the board does not list this game)"
        | Some credit, Some v ->
            // two different absences, said differently: the vendor has no team for the side, or has the team and sent nothing for this value
            let vendor (f: Cbb.SideValues -> string option) (s: Cbb.Side) =
                match s.Values with
                | None -> "not in the vendor's ratings"
                | Some x -> f x |> Option.defaultValue "not sent"
            let row label (f: Cbb.Side -> string) = { Label = label; Home = f v.Home; Away = f v.Away }
            Splits(
                credit,
                [ row "Conference" (vendor (fun x -> x.Conference))
                  row "Net rating" (vendor (fun x -> x.NetRating |> Option.map Cbb.rating))
                  row "Net rank" (vendor (fun x -> x.NetRank |> Option.map (sprintf "#%d")))
                  row "AP poll" (fun s -> match s.PollRank with Some n -> sprintf "No. %d" n | None -> "unranked") ]
            )

// ── College football: the vendor's Elo, SP+ and FPI, from the board the page already reads (item 4 of the relay's cross-sport plan, 2026-12-04) ──────────────────────────────────────────────
//
// The board (`Cfb.Overlay`, `/v2/games?sport=cfb`, read once per slate before the slate is drawn) carries per side the vendor's Elo, SP+ rating, SP+ rank and FPI, forwarded as sent. This is those numbers as the
// Dossier's and the Stats card's rows, with the vendor's credit line as the source, which its terms ask to be shown beside the data. Two different absences are said differently: the vendor has no team for the
// side (an FCS side: "not in the vendor's ratings"), or has the team and sent nothing for this value ("not sent"). When the relay attached nothing the reason it gave is said (`building`, `elo-429` ...), because
// the first request of a season builds the join and can answer without values while it does.

let cfbValuesFor (overlay: Cfb.Overlay) (g: Game) : Outcome =
    if g.Sport <> Sport.CFB then
        NotApplicable
    else
        match overlay.Block with
        | Cfb.NotAttached why -> Cannot(sprintf "College football ratings (the relay attached none to this board: %s)" why)
        | Cfb.NotServed -> Cannot "College football ratings (the relay attached none to this board)"
        | Cfb.NotLoaded why -> Cannot(sprintf "College football ratings (the board did not load: %s)" why)
        | Cfb.Attached(credit, _) ->
            match Cfb.valuesFor overlay g with
            | None -> Cannot "College football ratings (the board does not list this game)"
            | Some v ->
                let vendor (f: Cfb.SideValues -> string option) (s: Cfb.SideValues option) =
                    match s with
                    | None -> "not in the vendor's ratings"
                    | Some x -> f x |> Option.defaultValue "not sent"
                let row label (f: Cfb.SideValues option -> string) = { Label = label; Home = f v.Home; Away = f v.Away }
                Splits(
                    credit,
                    [ row "Elo" (vendor (fun x -> x.Elo |> Option.map Cfb.elo))
                      row "SP+ rating" (vendor (fun x -> x.SpRating |> Option.map Cfb.signed))
                      row "SP+ rank" (vendor (fun x -> x.SpRank |> Option.map (sprintf "#%d")))
                      row "FPI" (vendor (fun x -> x.Fpi |> Option.map Cfb.signed)) ]
                )

// ── Every rating field the relay forwards (docs/CC-CMD-2026-12-12-vendor-ratings-all-fields-display.md, 2026-12-12) ──────────────────────────────────────────────────────────────────�
//
// The owner's order was "show as much as possible as cleanly as possible" over "every field in /ratings/adjusted and the CFBD ratings files". The headline rows above (`cbbValuesFor`, `cfbValuesFor`) stay: they
// are the four or three numbers the card and the Stats tab carry. This is the REST: every leaf of the vendor's row, grouped by the vendor's file (college basketball one, college football six) and, inside a file,
// by the object a leaf sits in (`defense · havoc`), with each side's value beside it. The label is the vendor's own key read as words (`frontSeven` as `front seven`); the exact path is kept on the row and
// in its tooltip, so no key is only a paraphrase. A number is printed with at most three decimals and nothing is added to it: no sign, no unit, no direction, because what a rating means and which way is
// better is the vendor's definition and not this page's (ADR-002: nothing here computes, ranks, compares or orders a vendor number, and no value is marked as the better one).
//
// The order is the order the relay sent (the vendor's), home side's paths first and then any path only the visitor has. A row is never dropped for being absent on one side: it says which absence it is. A side the
// vendor has no team for says "not in the vendor's ratings" (as the headline rows do); a side the vendor has a team for but whose file holds no row says "no row in this file" (SRS has none for Charlotte and Troy,
// because the vendor repeats both names); a value the vendor sent as null says "not sent"; a path the other side's row has and this side's lacks says "not in this row".

/// One vendor value on the page: its exact path (`defense.havoc.db`), its label (`db`), and what each side shows.
type RatingRow = { Path: string; Label: string; Home: string; Away: string }

/// A run of rows that sit in the same object of the vendor's row. `Heading` is that object as words (`defense · havoc`), or empty for the row's own top-level values.
type RatingSection = { Heading: string; Rows: RatingRow list }

/// One vendor file's rows for both sides. `Key` is the relay's key for it (`sp`), `Title` the file as it is named on the page (`SP+`).
type RatingFile = { Key: string; Title: string; Sections: RatingSection list }

type Ratings =
    /// `source` is the vendor's credit line, printed once under the block.
    | Ratings of source: string * files: RatingFile list
    /// Nothing to add here: not a game of this sport, or the headline block above already says why there is nothing (the relay attached none, the board does not list the game, neither side is in the vendor's
    /// ratings). The page never says the same thing twice.
    | NoRatings

/// One vendor file for the two sides. `home` and `away` are what each side's row holds, or `None`; `absent` says, per side, why `None` (a side the vendor has no team for, or a file with no row for the team).
let ratingFile (key: string) (title: string) (home: VendorTree.Leaves option) (away: VendorTree.Leaves option) (homeAbsent: string) (awayAbsent: string) : RatingFile =
    let pathsOf (leaves: VendorTree.Leaves option) = leaves |> Option.defaultValue [] |> List.map fst
    let paths = pathsOf home @ (pathsOf away |> List.filter (fun p -> not (List.contains p (pathsOf home)))) |> List.distinct
    let cell (leaves: VendorTree.Leaves option) (absent: string) (path: string list) =
        match leaves with
        | None -> absent
        | Some l ->
            match l |> List.tryFind (fun (p, _) -> p = path) with
            | Some(_, leaf) -> VendorTree.text leaf
            | None -> "not in this row"
    let rowOf (path: string list) =
        { Path = VendorTree.pathText path
          Label = VendorTree.words (List.last path)
          Home = cell home homeAbsent path
          Away = cell away awayAbsent path }
    // by the object the leaf sits in, in the order each object is first met
    let parents = paths |> List.map (fun p -> List.take (List.length p - 1) p) |> List.distinct
    { Key = key
      Title = title
      Sections =
        [ for parent in parents ->
              { Heading = parent |> List.map VendorTree.words |> String.concat " · "
                Rows = paths |> List.filter (fun p -> List.take (List.length p - 1) p = parent) |> List.map rowOf } ] }

/// The vendor's `/ratings/adjusted` row for a college basketball game, the one file the relay forwards for basketball.
let cbbRatingsFor (overlay: Cbb.Overlay) (g: Game) : Ratings =
    if g.Sport <> Sport.CBB then
        NoRatings
    else
        match Cbb.creditOf overlay, Cbb.valuesFor overlay g with
        | None, _
        | _, None -> NoRatings
        | Some credit, Some v ->
            let adjusted (s: Cbb.Side) = s.Values |> Option.bind (fun x -> x.Adjusted)
            let absent (s: Cbb.Side) = if Option.isNone s.Values then "not in the vendor's ratings" else "no row in this file"
            if Option.isNone v.Home.Values && Option.isNone v.Away.Values then
                NoRatings
            else
                Ratings(credit, [ ratingFile "adjusted" "Adjusted" (adjusted v.Home) (adjusted v.Away) (absent v.Home) (absent v.Away) ])

/// The vendor's six rating files for a college football game: Elo, SRS, SP+, FPI, CORE and WEPA, in that order.
let cfbRatingsFor (overlay: Cfb.Overlay) (g: Game) : Ratings =
    if g.Sport <> Sport.CFB then
        NoRatings
    else
        match overlay.Block, Cfb.valuesFor overlay g with
        | Cfb.Attached(credit, _), Some v when Option.isSome v.Home || Option.isSome v.Away ->
            let file (key: string) (title: string) (pick: Cfb.Ratings -> VendorTree.Leaves option) =
                let leaves (s: Cfb.SideValues option) = s |> Option.bind (fun x -> pick x.Ratings)
                let absent (s: Cfb.SideValues option) = if Option.isNone s then "not in the vendor's ratings" else "no row in this file"
                ratingFile key title (leaves v.Home) (leaves v.Away) (absent v.Home) (absent v.Away)
            Ratings(
                credit,
                [ file "elo" "Elo" (fun r -> r.Elo)
                  file "srs" "SRS" (fun r -> r.Srs)
                  file "sp" "SP+" (fun r -> r.Sp)
                  file "fpi" "FPI" (fun r -> r.Fpi)
                  file "core" "CORE" (fun r -> r.Core)
                  file "wepa" "WEPA" (fun r -> r.Wepa) ]
            )
        | _ -> NoRatings

/// NBA per-game season leaders (scoring, rebounding, assists) from stats.nba.com leagueLeaders, attributed to NBA.com (ADR-003).
let nbaLeadersFor (feed: Milestones.SeasonFeed) (sport: Sport) (home: string) (away: string) : Outcome =
    if sport <> Sport.NBA then
        NotApplicable
    else
        match feed with
        | Milestones.SeasonNotRead -> Cannot "NBA season leaders (not read yet)"
        | Milestones.SeasonFailed why -> Cannot(sprintf "NBA season leaders (%s)" why)
        | Milestones.SeasonLoaded players ->
            let cell stat team =
                match Milestones.teamLeader stat players team with
                | Some(name, avg) -> sprintf "%s (%.1f)" name avg
                | None -> "none listed"
            let row label stat = { Label = label; Home = cell stat home; Away = cell stat away }
            Splits(
                "NBA.com",
                [ row "Scoring leader" Milestones.Points
                  row "Rebounding leader" Milestones.Rebounds
                  row "Assists leader" Milestones.Assists ]
            )

