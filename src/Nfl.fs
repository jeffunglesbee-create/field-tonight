module Nfl

open Thoth.Json

// THE NFL FEEDS, AS THE RELAY SERVES THEM, DECODED STRICTLY. docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md (field-relay-nba) and the owner's Cross-Sport Stats & Dossier Plan, section 1.
//
// WHAT THIS READS (all `GET /nflverse/<file>` on the relay, R2-first, probed on a runner 2026-12-03, `outbox/captures/20261203T2106Z/manifest.json`, `x-source: r2` on every one):
//   team_epa.json          32 clubs: offEpaPerPlay, defEpaPerPlay, offSuccessRate, offPlays              (season to date, nflverse play-by-play)
//   team_epa_recent.json   32 clubs: the same four over the last 4 weeks beside the season, and the delta  (written by field-tonight's own job, `nfl-team-epa-recent.yml`)
//   ngs-passing.json       59 passers:    cpoe, avgTimeToThrow, attempts                                    (Next Gen Stats, keyed by player id)
//   ngs-rushing.json       70 rushers:    rushYdsOverExp, rushYdsOverExpPerAtt, efficiency, rushAttempts
//   ngs-receiving.json     184 receivers: avgSeparation, avgYACAboveExp, targets
//   nfl-injuries.json      1,268 players, one row each (his latest report): name, team, position, week, status, injury   (the practice and game-day report)
//
// A VALUE THAT IS NOT THERE IS AN ERROR, NEVER A ZERO, and a table that cannot be joined unambiguously is not a table. Same contract as `Standings.fs` (whose header names the shape that
// shipped before: `epa_table.json`, every lookup missed and returned `?? 0`): a missing, null or non-finite value fails the whole table and names the club (or, in the player files, the player's id) and the field; a
// club the 32 do not contain, a club twice, or fewer than 32 clubs is an Error too.
//
// ONE VOCABULARY FOR A CLUB. The probe found three: ESPN's standings say `LAR` and `WSH`; the team EPA files and the injuries file say `LA` and `WAS`; the Next Gen Stats files say `LAR`
// and `WAS`. Joined by code as served, two clubs would have silently had no row in one file or another. Every decoder here normalises through `canonicalCode` (ESPN's spelling), and a code that is
// none of the 32 and not one of those two aliases is an Error naming it.

/// One club: ESPN's abbreviation (the spelling this module speaks) and its full name. Both from the real standings capture of 2026-12-03 (`test/fixtures/standings-nfl-2026-12-03.json`);
/// a suite row requires this table to equal that capture's 32 (abbreviation, name) pairs.
type Club = { Code: string; Name: string }

let clubs : Club list =
    [
      { Code = "ARI"; Name = "Arizona Cardinals" }
      { Code = "ATL"; Name = "Atlanta Falcons" }
      { Code = "BAL"; Name = "Baltimore Ravens" }
      { Code = "BUF"; Name = "Buffalo Bills" }
      { Code = "CAR"; Name = "Carolina Panthers" }
      { Code = "CHI"; Name = "Chicago Bears" }
      { Code = "CIN"; Name = "Cincinnati Bengals" }
      { Code = "CLE"; Name = "Cleveland Browns" }
      { Code = "DAL"; Name = "Dallas Cowboys" }
      { Code = "DEN"; Name = "Denver Broncos" }
      { Code = "DET"; Name = "Detroit Lions" }
      { Code = "GB"; Name = "Green Bay Packers" }
      { Code = "HOU"; Name = "Houston Texans" }
      { Code = "IND"; Name = "Indianapolis Colts" }
      { Code = "JAX"; Name = "Jacksonville Jaguars" }
      { Code = "KC"; Name = "Kansas City Chiefs" }
      { Code = "LV"; Name = "Las Vegas Raiders" }
      { Code = "LAC"; Name = "Los Angeles Chargers" }
      { Code = "LAR"; Name = "Los Angeles Rams" }
      { Code = "MIA"; Name = "Miami Dolphins" }
      { Code = "MIN"; Name = "Minnesota Vikings" }
      { Code = "NE"; Name = "New England Patriots" }
      { Code = "NO"; Name = "New Orleans Saints" }
      { Code = "NYG"; Name = "New York Giants" }
      { Code = "NYJ"; Name = "New York Jets" }
      { Code = "PHI"; Name = "Philadelphia Eagles" }
      { Code = "PIT"; Name = "Pittsburgh Steelers" }
      { Code = "SF"; Name = "San Francisco 49ers" }
      { Code = "SEA"; Name = "Seattle Seahawks" }
      { Code = "TB"; Name = "Tampa Bay Buccaneers" }
      { Code = "TEN"; Name = "Tennessee Titans" }
      { Code = "WSH"; Name = "Washington Commanders" }
    ]

/// The two spellings the nflverse files use for clubs ESPN spells otherwise (`LA` for `LAR`, `WAS` for `WSH`).
let private aliases = [ "LA", "LAR"; "WAS", "WSH" ]

/// A code as ANY of the feeds spells it, into ESPN's spelling; an Error for one that is none of the 32.
let canonicalCode (raw: string) : Result<string, string> =
    let code = match aliases |> List.tryFind (fun (a, _) -> a = raw) with Some(_, c) -> c | None -> raw
    if clubs |> List.exists (fun c -> c.Code = code) then Ok code else Error(sprintf "\"%s\" is not one of the 32 clubs" raw)

// ── decoders ───────────────────────────────────────────────────────────

let private finite (label: string) : Decoder<float> =
    Decode.float
    |> Decode.andThen (fun v ->
        if System.Double.IsNaN v || System.Double.IsInfinity v then Decode.fail (sprintf "%s is not finite" label)
        else Decode.succeed v)

/// A count: whole and not negative. 1.5 attempts means the payload is not what this decoder was written against.
let private count (label: string) : Decoder<int> =
    Decode.float
    |> Decode.andThen (fun v ->
        if v = System.Math.Floor v && v >= 0.0 && v < 1000000.0 then Decode.succeed (int v)
        else Decode.fail (sprintf "%s is %g, not a whole count" label v))

/// A club code as any feed spells it, held in ESPN's spelling.
let private clubCode : Decoder<string> =
    Decode.string
    |> Decode.andThen (fun raw ->
        match canonicalCode raw with
        | Ok code -> Decode.succeed code
        | Error why -> Decode.fail why)

/// An object's entries, each decoded under its OWN key. `Decode.keyValuePairs` reports a bad value at `$.data.offEpaPerPlay` and drops the key, so a null in one of 32 rows
/// would not say which club; decoding the entries one by one puts the key in the path (`$.data.ARI.offEpaPerPlay`).
let private keyedRows (row: Decoder<'r>) : Decoder<(string * 'r) list> =
    Decode.keyValuePairs Decode.value
    |> Decode.andThen (fun entries ->
        let step (acc: Result<(string * 'r) list, string>) (key: string, v: JsonValue) =
            acc
            |> Result.bind (fun done' ->
                match Decode.fromValue (sprintf "$.data.%s" key) row v with
                | Ok r -> Ok((key, r) :: done')
                | Error why -> Error why)
        match entries |> List.fold step (Ok []) with
        | Ok rows -> Decode.succeed (List.rev rows)
        | Error why -> Decode.fail why)

/// The nflverse envelope: `{updated, season, targetYear, source, sourceDataset, data}`. `data` is an OBJECT keyed by club code (the EPA files) or by player id (the NGS files).
let private envelope (row: Decoder<'r>) : Decoder<string * int * (string * 'r) list> =
    Decode.object (fun get ->
        get.Required.Field "updated" Decode.string,
        get.Required.Field "season" (count "season"),
        get.Required.Field "data" (keyedRows row))

/// Club-keyed rows into a map by canonical code. Fails on an unknown code, on two keys that are one club, and on fewer than 32.
let private clubTable (what: string) (pairs: (string * 'r) list) : Result<Map<string, 'r>, string> =
    let step (acc: Result<Map<string, 'r>, string>) (key: string, row: 'r) =
        acc
        |> Result.bind (fun m ->
            canonicalCode key
            |> Result.mapError (fun why -> sprintf "%s: %s" what why)
            |> Result.bind (fun code ->
                if Map.containsKey code m then Error(sprintf "%s: %s appears twice (as %s and as its alias)" what code key)
                else Ok(Map.add code row m)))
    match pairs |> List.fold step (Ok Map.empty) with
    | Error why -> Error why
    | Ok m when Map.count m <> List.length clubs ->
        let missing = clubs |> List.filter (fun c -> not (Map.containsKey c.Code m)) |> List.map (fun c -> c.Code)
        Error(sprintf "%s has %d clubs, not %d (missing %s)" what (Map.count m) (List.length clubs) (String.concat ", " missing))
    | Ok m -> Ok m

/// One club's numbers: EPA per play on offense, EPA per play allowed on defense (lower is better), the share of plays that were a success, and how many plays that is over.
type Epa =
    { OffEpaPerPlay: float
      DefEpaPerPlay: float
      OffSuccessRate: float
      OffPlays: int }

let private epaDecoder (label: string) : Decoder<Epa> =
    Decode.object (fun get ->
        { OffEpaPerPlay = get.Required.Field "offEpaPerPlay" (finite (label + ".offEpaPerPlay"))
          DefEpaPerPlay = get.Required.Field "defEpaPerPlay" (finite (label + ".defEpaPerPlay"))
          OffSuccessRate = get.Required.Field "offSuccessRate" (finite (label + ".offSuccessRate"))
          OffPlays = get.Required.Field "offPlays" (count (label + ".offPlays")) })

type SeasonTable =
    { Updated: string
      Season: int
      Rows: Map<string, Epa> }

/// `team_epa.json`. A row whose own `team` is not its key is an Error: the file says two things about one club.
let seasonFromString (json: string) : Result<SeasonTable, string> =
    let rowDecoder : Decoder<string * Epa> =
        Decode.map2 (fun team epa -> team, epa) (Decode.field "team" Decode.string) (epaDecoder "team_epa")
    Decode.fromString (envelope rowDecoder) json
    |> Result.bind (fun (updated, season, pairs) ->
        match pairs |> List.tryFind (fun (key, (team, _)) -> team <> key) with
        | Some(key, (team, _)) -> Error(sprintf "team_epa: the row keyed %s says it is %s" key team)
        | None ->
            clubTable "team_epa" (pairs |> List.map (fun (key, (_, epa)) -> key, epa))
            |> Result.map (fun rows -> { Updated = updated; Season = season; Rows = rows }))

/// The weeks the recent figures cover. The window is by WEEKS, not by games, so a club on a bye has fewer games than weeks (`scripts/build-team-epa-recent.py`).
type Window =
    { FromWeek: int
      ToWeek: int
      Games: int }

/// The builder's own difference, recent minus season: not recomputed here (a suite row pins that the real capture satisfies it).
type Delta =
    { OffEpa: float
      DefEpa: float
      OffSuccess: float }

type Recent =
    { Window: Window
      Last: Epa
      ToDate: Epa
      Delta: Delta }

type RecentTable =
    { Updated: string
      Season: int
      Rows: Map<string, Recent> }

let private windowDecoder : Decoder<Window> =
    Decode.object (fun get ->
        { FromWeek = get.Required.Field "fromWeek" (count "window.fromWeek")
          ToWeek = get.Required.Field "toWeek" (count "window.toWeek")
          Games = get.Required.Field "games" (count "window.games") })

let private deltaDecoder : Decoder<Delta> =
    Decode.object (fun get ->
        { OffEpa = get.Required.Field "offEpaPerPlay" (finite "delta.offEpaPerPlay")
          DefEpa = get.Required.Field "defEpaPerPlay" (finite "delta.defEpaPerPlay")
          OffSuccess = get.Required.Field "offSuccessRate" (finite "delta.offSuccessRate") })

let private recentDecoder : Decoder<string * Recent> =
    Decode.object (fun get ->
        get.Required.Field "team" Decode.string,
        { Window = get.Required.Field "window" windowDecoder
          Last = get.Required.Field "recent" (epaDecoder "recent")
          ToDate = get.Required.Field "seasonToDate" (epaDecoder "seasonToDate")
          Delta = get.Required.Field "delta" deltaDecoder })

/// `team_epa_recent.json`. A window that ends before it starts, or covers no games, is an Error: it is not a window.
let recentFromString (json: string) : Result<RecentTable, string> =
    Decode.fromString (envelope recentDecoder) json
    |> Result.bind (fun (updated, season, pairs) ->
        match pairs |> List.tryFind (fun (key, (team, _)) -> team <> key) with
        | Some(key, (team, _)) -> Error(sprintf "team_epa_recent: the row keyed %s says it is %s" key team)
        | None ->
            match pairs |> List.tryFind (fun (_, (_, r)) -> r.Window.ToWeek < r.Window.FromWeek || r.Window.Games = 0) with
            | Some(key, (_, r)) -> Error(sprintf "team_epa_recent: %s has the window weeks %d-%d over %d games" key r.Window.FromWeek r.Window.ToWeek r.Window.Games)
            | None ->
                clubTable "team_epa_recent" (pairs |> List.map (fun (key, (_, r)) -> key, r))
                |> Result.map (fun rows -> { Updated = updated; Season = season; Rows = rows }))

// ── Next Gen Stats: the player files ───────────────────────────────────
//
// Keyed by player id; a failure's path names the id and the field. Only players NGS lists (it applies its own attempt thresholds: 59 passers, 70 rushers, 184 receivers on the capture),
// so a club can have no row in a file: that is absence and is shown as such, not an error.

type Passer =
    { Name: string
      Club: string
      /// Completion percentage over expected, in percentage points.
      Cpoe: float
      /// Seconds from the snap to the throw.
      TimeToThrow: float
      Attempts: int }

type Rusher =
    { Name: string
      Club: string
      /// Total distance travelled per yard gained: lower is better.
      Efficiency: float
      YardsOverExpected: float
      YardsOverExpectedPerAttempt: float
      Attempts: int }

type Receiver =
    { Name: string
      Club: string
      Separation: float
      YacAboveExpected: float
      Targets: int }

let private playersOf (what: string) (row: Decoder<'p>) (json: string) : Result<'p list, string> =
    Decode.fromString (envelope row) json
    |> Result.bind (fun (_, _, pairs) ->
        match pairs with
        | [] -> Error(sprintf "%s has no players" what)
        | _ -> Ok(pairs |> List.map snd))

let passingFromString (json: string) : Result<Passer list, string> =
    playersOf "ngs-passing"
        (Decode.object (fun get ->
            { Name = get.Required.Field "name" Decode.string
              Club = get.Required.Field "team" clubCode
              Cpoe = get.Required.Field "cpoe" (finite "cpoe")
              TimeToThrow = get.Required.Field "avgTimeToThrow" (finite "avgTimeToThrow")
              Attempts = get.Required.Field "attempts" (count "attempts") }))
        json

let rushingFromString (json: string) : Result<Rusher list, string> =
    playersOf "ngs-rushing"
        (Decode.object (fun get ->
            { Name = get.Required.Field "name" Decode.string
              Club = get.Required.Field "team" clubCode
              Efficiency = get.Required.Field "efficiency" (finite "efficiency")
              YardsOverExpected = get.Required.Field "rushYdsOverExp" (finite "rushYdsOverExp")
              YardsOverExpectedPerAttempt = get.Required.Field "rushYdsOverExpPerAtt" (finite "rushYdsOverExpPerAtt")
              Attempts = get.Required.Field "rushAttempts" (count "rushAttempts") }))
        json

let receivingFromString (json: string) : Result<Receiver list, string> =
    playersOf "ngs-receiving"
        (Decode.object (fun get ->
            { Name = get.Required.Field "name" Decode.string
              Club = get.Required.Field "team" clubCode
              Separation = get.Required.Field "avgSeparation" (finite "avgSeparation")
              YacAboveExpected = get.Required.Field "avgYACAboveExp" (finite "avgYACAboveExp")
              Targets = get.Required.Field "targets" (count "targets") }))
        json

/// A club's lead player in each file: the one with the most attempts or targets (the volume NGS itself ranks by), the name breaking an exact tie so the choice never depends on file order.
let leadPasser (rows: Passer list) (club: string) : Passer option =
    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Attempts, p.Name) |> List.tryHead

let leadRusher (rows: Rusher list) (club: string) : Rusher option =
    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Attempts, p.Name) |> List.tryHead

let leadReceiver (rows: Receiver list) (club: string) : Receiver option =
    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Targets, p.Name) |> List.tryHead

/// 1-based rank of a value among all the clubs' values; ties share the better rank, as `Clash` does.
let rankOf (higherIsBetter: bool) (value: float) (all: float list) : int =
    1 + (all |> List.filter (fun v -> if higherIsBetter then v > value else v < value) |> List.length)

// ── the injury report ──────────────────────────────────────────────────
//
// `nfl-injuries.json` is keyed by player id and holds ONE row per player: his most recent report. A club's "latest week" is therefore the club's OWN (measured on the 2026-12-03 capture: 26 clubs
// report week 13 and six, on a bye, week 12), and only the rows at that week count; an older row is a player who has since left the report. `status` is the game-day designation and is empty for a
// player who is only on the practice report (272 of the 279 week-13 rows): that is not a designation and is counted, never listed as one.

type Designation =
    | Out
    | Doubtful
    | Questionable

type Listed =
    { Name: string
      Club: string
      Position: string
      Week: int
      /// What the game-day report says; `None` for a player on the practice report only.
      Designation: Designation option
      /// The cause the report gives, as written (it is empty on a practice-report row).
      Injury: string }

type InjuryReport =
    { Updated: string
      Season: int
      Rows: Listed list }

let private nonBlank (label: string) : Decoder<string> =
    Decode.string
    |> Decode.andThen (fun v -> if v.Trim() = "" then Decode.fail (sprintf "%s is empty" label) else Decode.succeed v)

let private designation : Decoder<Designation option> =
    Decode.string
    |> Decode.andThen (fun v ->
        match v with
        | "" -> Decode.succeed None
        | "Out" -> Decode.succeed (Some Out)
        | "Doubtful" -> Decode.succeed (Some Doubtful)
        | "Questionable" -> Decode.succeed (Some Questionable)
        | other -> Decode.fail (sprintf "status \"%s\" is none of Out, Doubtful, Questionable or empty" other))

let private week : Decoder<int> =
    count "week" |> Decode.andThen (fun w -> if w >= 1 then Decode.succeed w else Decode.fail (sprintf "week is %d, not a week of the season" w))

let injuriesFromString (json: string) : Result<InjuryReport, string> =
    let row : Decoder<Listed> =
        Decode.object (fun get ->
            { Name = get.Required.Field "name" (nonBlank "name")
              Club = get.Required.Field "team" clubCode
              Position = get.Required.Field "position" (nonBlank "position")
              Week = get.Required.Field "week" week
              Designation = get.Required.Field "status" designation
              Injury = get.Required.Field "injury" Decode.string })
    Decode.fromString (envelope row) json
    |> Result.bind (fun (updated, season, pairs) ->
        match pairs with
        | [] -> Error "nfl-injuries has no players"
        | _ -> Ok { Updated = updated; Season = season; Rows = pairs |> List.map snd })

/// One club's report at ITS latest week: the players with a game-day designation, by designation and by name (the file's order is not relied on), and how many more are on the report with none.
type Availability =
    { Club: string
      Week: int
      Out: Listed list
      Doubtful: Listed list
      Questionable: Listed list
      NotDesignated: int }

let availabilityOf (rows: Listed list) (club: string) : Availability option =
    match rows |> List.filter (fun r -> r.Club = club) with
    | [] -> None
    | mine ->
        let latestWeek = mine |> List.map (fun r -> r.Week) |> List.max
        let latest = mine |> List.filter (fun r -> r.Week = latestWeek) |> List.sortBy (fun r -> r.Name)
        let by (d: Designation) = latest |> List.filter (fun r -> r.Designation = Some d)
        Some
            { Club = club
              Week = latestWeek
              Out = by Out
              Doubtful = by Doubtful
              Questionable = by Questionable
              NotDesignated = latest |> List.filter (fun r -> r.Designation.IsNone) |> List.length }

// ── what the page has read ─────────────────────────────────────────────

/// Each file is read on its own and fails on its own: a good EPA table is not thrown away because the Next Gen Stats file did not load.
type Sources =
    { SeasonEpa: Result<SeasonTable, string>
      RecentEpa: Result<RecentTable, string>
      Passing: Result<Passer list, string>
      Rushing: Result<Rusher list, string>
      Receiving: Result<Receiver list, string>
      Injuries: Result<InjuryReport, string> }

type Feed =
    | NotRead
    | Answered of Sources

/// Decode the six bodies (or the reasons they were not fetched).
let ofBodies
    (season: Result<string, string>)
    (recent: Result<string, string>)
    (passing: Result<string, string>)
    (rushing: Result<string, string>)
    (receiving: Result<string, string>)
    (injuries: Result<string, string>)
    : Feed =
    let go (decode: string -> Result<'a, string>) (body: Result<string, string>) = body |> Result.bind decode
    Answered
        { SeasonEpa = go seasonFromString season
          RecentEpa = go recentFromString recent
          Passing = go passingFromString passing
          Rushing = go rushingFromString rushing
          Receiving = go receivingFromString receiving
          Injuries = go injuriesFromString injuries }

/// A page pinned to a capture reads nothing, and says so in every source.
let pinned : Feed =
    let why = Error "not fetched on a pinned capture"
    Answered { SeasonEpa = why; RecentEpa = why; Passing = why; Rushing = why; Receiving = why; Injuries = why }
