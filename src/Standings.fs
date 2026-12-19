module Standings

open Thoth.Json
open Forecast

// THE EPL TABLE, AS THE RELAY SERVES IT, DECODED INTO THE ROWS THE MODEL READS.
//
// Source: `/espn-standings/soccer/eng.1/standings` on the relay. Probed
// 2026-11-08 from the sandbox, which does reach the relay today: HTTP 200,
// `access-control-allow-origin: *`, a 15-minute edge cache, 20 entries, each with
// the stat names `gamesPlayed`, `points`, `pointsFor`, `pointsAgainst` and
// `deductions` (`pointsFor` and `pointsAgainst` are goals for and against, ESPN's
// generic names for a soccer table). The real payload is committed as
// `data/standings-eng1-2026-11-08.json`; `data/PROVENANCE.md` records how.
//
// A STAT THAT IS NOT THERE IS AN ERROR, NEVER A ZERO. Reading a missing
// `gamesPlayed` as 0 would hand `Forecast.rating` a club that "has played
// nothing" and the card would say so in a sentence — a true-looking account of a
// payload that never said it. This repository has shipped that shape before
// (`epa_table.json`: every lookup missed and returned `?? 0`), so the decoder
// fails the whole table and names the club and the stat.
//
// A DUPLICATE CLUB NAME IS AN ERROR TOO. The card joins to this table by name,
// and two rows answering to one name would make the join pick one of them by
// position. A table that cannot be joined unambiguously is not a table.
//
// What is deliberately NOT read: rank, rank change, the note, the logos, the
// season list. Nothing downstream asks for them, and a field decoded for no
// consumer is a field that can go stale unnoticed.

/// One entry of a club's `stats` array. `value` is absent on `overall`, which is
/// a text record ("9-0-1") and not a number, so it is optional here and every
/// stat that IS read below must have one.
type private Stat =
    { Name: string
      Value: float option }

let private statDecoder : Decoder<Stat> =
    Decode.object (fun get ->
        { Name = get.Required.Field "name" Decode.string
          Value = get.Optional.Field "value" Decode.float })

/// A stat by ESPN's own name, as a whole number.
///
/// Whole, because every one of these is a count — played, points, goals — and a
/// fractional 10.5 means the payload is not what this decoder was written
/// against. NaN fails the same test (it is not equal to its own floor).
let private whole (stats: Stat list) (name: string) : Result<int, string> =
    match stats |> List.tryFind (fun s -> s.Name = name) with
    | None -> Error(sprintf "stat \"%s\" is missing" name)
    | Some { Value = None } -> Error(sprintf "stat \"%s\" has no value" name)
    | Some { Value = Some v } ->
        if v = System.Math.Floor v && abs v < 1000000.0 then Ok(int v)
        else Error(sprintf "stat \"%s\" is %g, not a whole number" name v)

let private rowOf (team: string) (abbrev: string) (stats: Stat list) : Result<TableRow, string> =
    let stat = whole stats
    stat "gamesPlayed" |> Result.bind (fun played ->
    stat "points" |> Result.bind (fun points ->
    stat "pointsFor" |> Result.bind (fun goalsFor ->
    stat "pointsAgainst" |> Result.bind (fun goalsAgainst ->
    stat "deductions" |> Result.map (fun deductions ->
        makeRow team abbrev played points goalsFor goalsAgainst deductions)))))

/// One entry. The club is named in the failure so a bad payload says WHICH row
/// it could not read, not just that one failed.
let private entryDecoder : Decoder<TableRow> =
    Decode.object (fun get ->
        get.Required.At [ "team"; "shortDisplayName" ] Decode.string,
        get.Required.At [ "team"; "abbreviation" ] Decode.string,
        get.Required.Field "stats" (Decode.list statDecoder))
    |> Decode.andThen (fun (team, abbrev, stats) ->
        match rowOf team abbrev stats with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

/// The club names that appear more than once.
let private duplicated (rows: TableRow list) : string list =
    rows
    |> List.countBy (fun r -> r.Team)
    |> List.filter (fun (_, count) -> count > 1)
    |> List.map fst

let private rowsDecoder : Decoder<TableRow list> =
    Decode.field "children" (Decode.index 0 (Decode.at [ "standings"; "entries" ] (Decode.list entryDecoder)))
    |> Decode.andThen (fun rows ->
        match rows, duplicated rows with
        | [], _ -> Decode.fail "the table has no entries"
        | _, [] -> Decode.succeed rows
        | _, names -> Decode.fail (sprintf "more than one row answers to: %s" (String.concat ", " names)))

/// The rows of a standings payload, or the reason there are none.
let fromString (json: string) : Result<TableRow list, string> =
    Decode.fromString rowsDecoder json

// ---------------------------------------------------------------------------
// Phase E & Gate C multi-league standings and special-teams decoders
// ---------------------------------------------------------------------------
//
// Each decoder follows the same contract as `fromString` above:
//   - a missing or non-finite stat is an Error naming the team and field, never 0
//   - an empty list is an Error, never []
//   - duplicate team names are an Error, never resolved by position
//
// Probed live against `field-relay-nba` on 2026-11-30 (real captures under
// `test/fixtures/`):
//   - NBA: `/espn-standings/basketball/nba/standings` (30 teams, 2 conferences)
//   - NHL: `/nhl/v1/standings/now` (32 teams)
//   - NHL special teams: `/nhl-stats/team/summary` (32 teams)
//   - MLS: `/espn-standings/soccer/usa.1/standings` (30 teams, 2 conferences)

type private RichStat =
    { Name: string
      /// ESPN's own `type`. The college tables repeat a stat's NAME under every split (`pointsFor` for the season, for home, for away, ...) and only the type tells them apart.
      Type: string option
      Value: float option
      DisplayValue: string option }

let private richStatDecoder : Decoder<RichStat> =
    Decode.object (fun get ->
        { Name = get.Required.Field "name" Decode.string
          Type = get.Optional.Field "type" Decode.string
          Value = get.Optional.Field "value" Decode.float
          DisplayValue = get.Optional.Field "displayValue" Decode.string })

let private richWhole (stats: RichStat list) (name: string) : Result<int, string> =
    match stats |> List.tryFind (fun s -> s.Name = name) with
    | None -> Error(sprintf "missing stat \"%s\"" name)
    | Some { Value = None } -> Error(sprintf "stat \"%s\" has no value" name)
    | Some { Value = Some v } ->
        if abs v < 1000000.0 && v = System.Math.Floor v then Ok(int v)
        else Error(sprintf "stat \"%s\" is %g, not a whole number" name v)

let private richFloat (stats: RichStat list) (name: string) : Result<float, string> =
    match stats |> List.tryFind (fun s -> s.Name = name) with
    | None -> Error(sprintf "missing stat \"%s\"" name)
    | Some { Value = None } -> Error(sprintf "stat \"%s\" has no value" name)
    | Some { Value = Some v } ->
        if not (System.Double.IsNaN v) && not (System.Double.IsInfinity v) then Ok v
        else Error(sprintf "stat \"%s\" is not finite" name)

let private richDisplay (stats: RichStat list) (name: string) : Result<string, string> =
    match stats |> List.tryFind (fun s -> s.Name = name) with
    | None -> Error(sprintf "missing stat \"%s\"" name)
    | Some { DisplayValue = None } -> Error(sprintf "stat \"%s\" has no displayValue" name)
    | Some { DisplayValue = Some s } ->
        let trimmed = s.Trim()
        if trimmed = "" then Error(sprintf "stat \"%s\" has blank displayValue" name)
        else Ok trimmed

let private espnEntryBase : Decoder<string * string * RichStat list> =
    Decode.object (fun get ->
        let name = get.Required.At [ "team"; "shortDisplayName" ] Decode.string
        let abbr = get.Required.At [ "team"; "abbreviation" ] Decode.string
        let stats = get.Required.Field "stats" (Decode.list richStatDecoder)
        name, abbr, stats)

let private duplicatedBy (keyOf: 'a -> string) (rows: 'a list) : string list =
    rows
    |> List.countBy keyOf
    |> List.filter (fun (_, count) -> count > 1)
    |> List.map fst

let private finiteFloat (label: string) : Decoder<float> =
    Decode.float
    |> Decode.andThen (fun v ->
        if not (System.Double.IsNaN v) && not (System.Double.IsInfinity v) then Decode.succeed v
        else Decode.fail (sprintf "%s is not finite" label))

// ── NBA (/espn-standings/basketball/nba/standings) ─────────────────────────

type NbaRow =
    { Conference: string
      Team: string
      Abbrev: string
      Seed: int
      Wins: int
      Losses: int
      GamesPlayed: int
      WinPct: float
      GamesBehind: float
      AvgPointsFor: float
      AvgPointsAgainst: float
      Diff: float
      LastTen: string }

let private nbaEntryDecoder (conference: string) : Decoder<NbaRow> =
    espnEntryBase
    |> Decode.andThen (fun (team, abbrev, stats) ->
        let res =
            richWhole stats "playoffSeed" |> Result.bind (fun seed ->
            richWhole stats "wins" |> Result.bind (fun wins ->
            richWhole stats "losses" |> Result.bind (fun losses ->
            richFloat stats "winPercent" |> Result.bind (fun winPct ->
            richFloat stats "gamesBehind" |> Result.bind (fun gb ->
            richFloat stats "avgPointsFor" |> Result.bind (fun ppgFor ->
            richFloat stats "avgPointsAgainst" |> Result.bind (fun ppgAgainst ->
            richFloat stats "differential" |> Result.bind (fun diff ->
            richDisplay stats "Last Ten Games" |> Result.map (fun l10 ->
                { Conference = conference
                  Team = team
                  Abbrev = abbrev
                  Seed = seed
                  Wins = wins
                  Losses = losses
                  GamesPlayed = wins + losses
                  WinPct = winPct
                  GamesBehind = gb
                  AvgPointsFor = ppgFor
                  AvgPointsAgainst = ppgAgainst
                  Diff = diff
                  LastTen = l10 })))))))))
        match res with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

let private nbaChildDecoder : Decoder<NbaRow list> =
    Decode.field "name" Decode.string
    |> Decode.andThen (fun conf ->
        Decode.at [ "standings"; "entries" ] (Decode.list (nbaEntryDecoder conf)))

let private nbaRowsDecoder : Decoder<NbaRow list> =
    Decode.field "children" (Decode.list nbaChildDecoder)
    |> Decode.map List.concat
    |> Decode.andThen (fun rows ->
        match rows, duplicatedBy (fun r -> r.Team) rows with
        | [], _ -> Decode.fail "the NBA table has no entries"
        | _, [] -> Decode.succeed (rows |> List.sortBy (fun r -> r.Conference, r.Seed))
        | _, names -> Decode.fail (sprintf "more than one NBA row answers to: %s" (String.concat ", " names)))

let nbaFromString (json: string) : Result<NbaRow list, string> =
    Decode.fromString nbaRowsDecoder json

// ── NHL standings (/nhl/v1/standings/now) ──────────────────────────────────

type NhlRow =
    { Conference: string
      Division: string
      Team: string
      Abbrev: string
      GamesPlayed: int
      Wins: int
      Losses: int
      OtLosses: int
      Points: int
      GoalDiff: int
      WildcardSequence: int
      LastTen: string
      Streak: string }

let private nhlEntryDecoder : Decoder<NhlRow> =
    Decode.object (fun get ->
        let l10w = get.Required.Field "l10Wins" Decode.int
        let l10l = get.Required.Field "l10Losses" Decode.int
        let l10o = get.Required.Field "l10OtLosses" Decode.int
        let sc = get.Required.Field "streakCode" Decode.string
        let sn = get.Required.Field "streakCount" Decode.int
        { Conference = get.Required.Field "conferenceName" Decode.string
          Division = get.Required.Field "divisionName" Decode.string
          Team = get.Required.At [ "teamName"; "default" ] Decode.string
          Abbrev = get.Required.At [ "teamAbbrev"; "default" ] Decode.string
          GamesPlayed = get.Required.Field "gamesPlayed" Decode.int
          Wins = get.Required.Field "wins" Decode.int
          Losses = get.Required.Field "losses" Decode.int
          OtLosses = get.Required.Field "otLosses" Decode.int
          Points = get.Required.Field "points" Decode.int
          GoalDiff = get.Required.Field "goalDifferential" Decode.int
          WildcardSequence = get.Required.Field "wildcardSequence" Decode.int
          LastTen = sprintf "%d-%d-%d" l10w l10l l10o
          Streak = sprintf "%s%d" sc sn })

let private nhlRowsDecoder : Decoder<NhlRow list> =
    Decode.field "standings" (Decode.list nhlEntryDecoder)
    |> Decode.andThen (fun rows ->
        match rows, duplicatedBy (fun r -> r.Team) rows with
        | [], _ -> Decode.fail "the NHL table has no entries"
        | _, [] -> Decode.succeed rows
        | _, names -> Decode.fail (sprintf "more than one NHL row answers to: %s" (String.concat ", " names)))

let nhlFromString (json: string) : Result<NhlRow list, string> =
    Decode.fromString nhlRowsDecoder json

// ── NHL special teams (/nhl-stats/team/summary) ────────────────────────────

type NhlSummaryRow =
    { Team: string
      GamesPlayed: int
      PowerPlayPct: float
      PenaltyKillPct: float
      GoalsForPerGame: float
      GoalsAgainstPerGame: float }

let private nhlSummaryEntryDecoder : Decoder<NhlSummaryRow> =
    Decode.object (fun get ->
        { Team = get.Required.Field "teamFullName" Decode.string
          GamesPlayed = get.Required.Field "gamesPlayed" Decode.int
          PowerPlayPct = get.Required.Field "powerPlayPct" (finiteFloat "powerPlayPct")
          PenaltyKillPct = get.Required.Field "penaltyKillPct" (finiteFloat "penaltyKillPct")
          GoalsForPerGame = get.Required.Field "goalsForPerGame" (finiteFloat "goalsForPerGame")
          GoalsAgainstPerGame = get.Required.Field "goalsAgainstPerGame" (finiteFloat "goalsAgainstPerGame") })

let private nhlSummaryRowsDecoder : Decoder<NhlSummaryRow list> =
    Decode.field "data" (Decode.list nhlSummaryEntryDecoder)
    |> Decode.andThen (fun rows ->
        match rows, duplicatedBy (fun r -> r.Team) rows with
        | [], _ -> Decode.fail "the NHL team summary has no entries"
        | _, [] -> Decode.succeed rows
        | _, names -> Decode.fail (sprintf "more than one NHL summary row answers to: %s" (String.concat ", " names)))

let nhlSummaryFromString (json: string) : Result<NhlSummaryRow list, string> =
    Decode.fromString nhlSummaryRowsDecoder json

// ── MLS (/espn-standings/soccer/usa.1/standings) ───────────────────────────

type MlsRow =
    { Conference: string
      Team: string
      Abbrev: string
      Rank: int
      Played: int
      Wins: int
      Ties: int
      Losses: int
      Points: int
      GoalsFor: int
      GoalsAgainst: int
      GoalDiff: int }

let private mlsEntryDecoder (conference: string) : Decoder<MlsRow> =
    espnEntryBase
    |> Decode.andThen (fun (team, abbrev, stats) ->
        let res =
            richWhole stats "rank" |> Result.bind (fun rank ->
            richWhole stats "gamesPlayed" |> Result.bind (fun played ->
            richWhole stats "wins" |> Result.bind (fun wins ->
            richWhole stats "ties" |> Result.bind (fun ties ->
            richWhole stats "losses" |> Result.bind (fun losses ->
            richWhole stats "points" |> Result.bind (fun points ->
            richWhole stats "pointsFor" |> Result.bind (fun gf ->
            richWhole stats "pointsAgainst" |> Result.bind (fun ga ->
            richWhole stats "pointDifferential" |> Result.map (fun gd ->
                { Conference = conference
                  Team = team
                  Abbrev = abbrev
                  Rank = rank
                  Played = played
                  Wins = wins
                  Ties = ties
                  Losses = losses
                  Points = points
                  GoalsFor = gf
                  GoalsAgainst = ga
                  GoalDiff = gd })))))))))
        match res with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

let private mlsChildDecoder : Decoder<MlsRow list> =
    Decode.field "name" Decode.string
    |> Decode.andThen (fun conf ->
        Decode.at [ "standings"; "entries" ] (Decode.list (mlsEntryDecoder conf)))

let private mlsRowsDecoder : Decoder<MlsRow list> =
    Decode.field "children" (Decode.list mlsChildDecoder)
    |> Decode.map List.concat
    |> Decode.andThen (fun rows ->
        match rows, duplicatedBy (fun r -> r.Team) rows with
        | [], _ -> Decode.fail "the MLS table has no entries"
        | _, [] -> Decode.succeed (rows |> List.sortBy (fun r -> r.Conference, r.Rank))
        | _, names -> Decode.fail (sprintf "more than one MLS row answers to: %s" (String.concat ", " names)))

let mlsFromString (json: string) : Result<MlsRow list, string> =
    Decode.fromString mlsRowsDecoder json


// ---------------------------------------------------------------------------
// Table zones: what the FEED says each place in a league table is worth
// ---------------------------------------------------------------------------
//
// ESPN's standings entries carry a `note` ({description, rank}) on the places that mean something: the English leagues state "Promotion", "Promotion playoffs", "Relegation" (and the Premier
// League "Champions League", "Europa League"). Read from the real captures of 2026-12-01 (`test/fixtures/standings-eng1..eng4-2026-12-01.json`). The page names no zone of its own: a league
// whose feed states none has no lines, and the table-stakes gate (Scout) answers for it that it cannot tell.

/// One club's place and the zone ESPN names for it (verbatim; None when the entry carries no note).
type ZoneRow =
    { Team: string
      Rank: int
      Points: int
      Zone: string option }

let private zoneEntryDecoder : Decoder<ZoneRow> =
    Decode.object (fun get ->
        let team, _, stats = (get.Required.At [ "team"; "shortDisplayName" ] Decode.string, (), get.Required.Field "stats" (Decode.list richStatDecoder))
        let zone =
            get.Optional.Field "note" (Decode.object (fun n -> n.Optional.Field "description" Decode.string))
            |> Option.flatten
            |> Option.map (fun d -> d.Trim())
            |> Option.filter (fun d -> d <> "")
        team, stats, zone)
    |> Decode.andThen (fun (team, stats, zone) ->
        match richWhole stats "rank", richWhole stats "points" with
        | Ok rank, Ok points -> Decode.succeed { Team = team; Rank = rank; Points = points; Zone = zone }
        | Error why, _ | _, Error why -> Decode.fail (sprintf "%s: %s" team why))

/// One table's zone rows in rank order, or the fault that makes it untrustworthy as a table: no entries, a repeated or non-consecutive rank, a repeated club.
let private zoneTableDecoder (rows: ZoneRow list) : Decoder<ZoneRow list> =
    let ordered = rows |> List.sortBy (fun r -> r.Rank)
    match ordered with
    | [] -> Decode.fail "the table has no entries"
    | _ when (ordered |> List.map (fun r -> r.Rank)) <> [ 1 .. List.length ordered ] -> Decode.fail "the ranks are not 1..n, each once"
    | _ ->
        match duplicatedBy (fun r -> r.Team) ordered with
        | [] -> Decode.succeed ordered
        | names -> Decode.fail (sprintf "more than one row answers to: %s" (String.concat ", " names))

/// The rows of a league table with their zones, in rank order. An empty table, a repeated club, a repeated or non-consecutive rank, is an error naming the fault: a table that cannot be
/// trusted to be a table gives no lines.
let zonesFromString (json: string) : Result<ZoneRow list, string> =
    let decoder =
        Decode.field "children" (Decode.index 0 (Decode.at [ "standings"; "entries" ] (Decode.list zoneEntryDecoder)))
        |> Decode.andThen zoneTableDecoder
    Decode.fromString decoder json

/// The zones of a league whose standings are several tables, each under the name the feed gives it (MLS: the two conferences), each held to what `zonesFromString` holds a single table to. A feed with no table at all
/// is an error too.
let zoneTablesFromString (json: string) : Result<(string * ZoneRow list) list, string> =
    let table =
        Decode.field "name" Decode.string
        |> Decode.andThen (fun name ->
            Decode.at [ "standings"; "entries" ] (Decode.list zoneEntryDecoder)
            |> Decode.andThen zoneTableDecoder
            |> Decode.map (fun rows -> name, rows))
    let decoder =
        Decode.field "children" (Decode.list table)
        |> Decode.andThen (fun tables -> if List.isEmpty tables then Decode.fail "the standings have no table" else Decode.succeed tables)
    Decode.fromString decoder json

let private zoneKey (r: ZoneRow) = r.Zone |> Option.map (fun z -> z.ToLowerInvariant())

/// Adjacent pairs in rank order whose stated zone differs. Single source of truth for Stakes and Tables cutlines.
let zoneBoundaries (rows: ZoneRow list) : (ZoneRow * ZoneRow) list =
    rows
    |> List.pairwise
    |> List.filter (fun (a, b) -> zoneKey a <> zoneKey b)

/// 1-based ranks after which a zone boundary falls.
let zoneCutlines (rows: ZoneRow list) : int list =
    zoneBoundaries rows |> List.map (fun (a, _) -> a.Rank)

/// Map ESPN `team.id` -> `team.shortDisplayName` (matching `TableRow.Team`) from a standings payload.
let teamIdsFromString (json: string) : Result<Map<string, string>, string> =
    let entryIdDecoder =
        Decode.object (fun get ->
            get.Required.At [ "team"; "id" ] Decode.string,
            get.Required.At [ "team"; "shortDisplayName" ] Decode.string)
    let decoder =
        Decode.field "children" (Decode.index 0 (Decode.at [ "standings"; "entries" ] (Decode.list entryIdDecoder)))
        |> Decode.andThen (fun pairs ->
            if List.isEmpty pairs then Decode.fail "the table has no entries"
            else Decode.succeed (Map.ofList pairs))
    Decode.fromString decoder json

// ── NFL (/espn-standings/football/nfl/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc) ──────────────────────────────────────
//
// Probed 2026-12-03 (runner capture `capture-feeds.yml` run 47203030698, `test/fixtures/standings-nfl-2026-12-03.json`): 32 clubs in two conferences of 16, each carrying `playoffSeed`
// 1 to 16 (unique within its conference), `wins`, `losses`, `ties`, `pointsFor`, `pointsAgainst`, `pointDifferential`, and ESPN's own text for `winPercent` (".909"), `Home` ("5-1"),
// `Road` ("5-0") and `streak` ("W7"). The club is read by `shortDisplayName` ("Rams"), which is what the slate says. The stats `Home` and `Road` are named with a capital letter in this
// feed (their `type` is lower case; the decoder reads the `name`). The capture was taken WITH the query parameters above and the page asks the same route, so `Tables.route` carries them
// and the browser check asks for them; what the route serves without them was not probed.
//
// Refused by name, never read as a zero or a guess: a stat that is missing, blank or not a whole number; a count below zero; no entries; one club under two rows; a table that is not 32
// clubs; and a conference whose seeds are not exactly 1 to its size (a rank that two clubs share is not a rank).

type NflRow =
    { Conference: string
      Team: string
      Abbrev: string
      Seed: int
      Wins: int
      Losses: int
      Ties: int
      /// wins + losses + ties: what Gate C's games-played floor reads.
      GamesPlayed: int
      /// ESPN's own text, ".909".
      WinPct: string
      /// ESPN's own text, "5-1".
      Home: string
      Road: string
      PointsFor: int
      PointsAgainst: int
      /// The feed's own `pointDifferential`.
      Diff: int
      /// ESPN's own text, "W7" or "L1".
      Streak: string }

let private nflEntryDecoder (conference: string) : Decoder<NflRow> =
    espnEntryBase
    |> Decode.andThen (fun (team, abbrev, stats) ->
        let count name = richWhole stats name |> Result.bind (fun n -> if n < 0 then Error(sprintf "stat \"%s\" is %d, below zero" name n) else Ok n)
        let res =
            richWhole stats "playoffSeed" |> Result.bind (fun seed ->
            count "wins" |> Result.bind (fun wins ->
            count "losses" |> Result.bind (fun losses ->
            count "ties" |> Result.bind (fun ties ->
            count "pointsFor" |> Result.bind (fun pf ->
            count "pointsAgainst" |> Result.bind (fun pa ->
            richWhole stats "pointDifferential" |> Result.bind (fun diff ->
            richDisplay stats "winPercent" |> Result.bind (fun pct ->
            richDisplay stats "Home" |> Result.bind (fun home ->
            richDisplay stats "Road" |> Result.bind (fun road ->
            richDisplay stats "streak" |> Result.map (fun streak ->
                ({ Conference = conference
                   Team = team
                   Abbrev = abbrev
                   Seed = seed
                   Wins = wins
                   Losses = losses
                   Ties = ties
                   GamesPlayed = wins + losses + ties
                   WinPct = pct
                   Home = home
                   Road = road
                   PointsFor = pf
                   PointsAgainst = pa
                   Diff = diff
                   Streak = streak } : NflRow))))))))))))
        match res with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

let private nflChildDecoder : Decoder<NflRow list> =
    Decode.field "name" Decode.string
    |> Decode.andThen (fun conf ->
        Decode.at [ "standings"; "entries" ] (Decode.list (nflEntryDecoder conf)))

let private nflRowsDecoder : Decoder<NflRow list> =
    Decode.field "children" (Decode.list nflChildDecoder)
    |> Decode.map List.concat
    |> Decode.andThen (fun rows ->
        let badSeeds =
            rows
            |> List.groupBy (fun r -> r.Conference)
            |> List.choose (fun (conf, rs) ->
                let seeds = rs |> List.map (fun r -> r.Seed) |> List.sort
                if seeds = [ 1 .. List.length rs ] then None
                else Some(sprintf "%s seeds are %s, not 1 to %d" conf (seeds |> List.map string |> String.concat ",") (List.length rs)))
        match rows, duplicatedBy (fun r -> r.Team) rows with
        | [], _ -> Decode.fail "the NFL table has no entries"
        | _, (_ :: _ as names) -> Decode.fail (sprintf "more than one NFL row answers to: %s" (String.concat ", " names))
        | _, [] when List.length rows <> 32 -> Decode.fail (sprintf "the NFL table has %d clubs, not 32" (List.length rows))
        | _, [] ->
            match badSeeds with
            | [] -> Decode.succeed (rows |> List.sortBy (fun r -> r.Conference, r.Seed))
            | bad -> Decode.fail (String.concat "; " bad))

let nflFromString (json: string) : Result<NflRow list, string> =
    Decode.fromString nflRowsDecoder json

// ── Soccer, typed (consumers slice 3, 2026-12-04) ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
//
// `/espn-standings/soccer/<league>/standings` for the leagues the slate carries (eng.1 to eng.4, esp.1, ger.1, ita.1, fra.1, usa.1, uefa.champions). Probed 2026-12-04 against the runner
// capture of 2026-12-03 (`outbox/captures/20261203T2106Z/standings-*.json`) and the committed fixtures: every table has the same fourteen stat names (`gamesPlayed`, `points`, `pointsFor`,
// `pointsAgainst`, ...), every entry's `team.id` is a STRING and unique within its table (eng.1 20 of 20, eng.4 24 of 24, MLS 30 of 30, the UEFA league phase 36 of 36), and the shape is
// `children[].standings.entries[]` with one child for a domestic league, two for MLS (the conferences) and one for the UEFA league phase. The slate row's `home_team_id` and `away_team_id`
// are ESPN's team ids: 69 of 69 captured rows that carry them place both clubs in their league's table by id (the name join, by contrast, places 161 of 172 rows: Inter Milan, St. Louis CITY SC,
// Los Angeles Football Club and the "TBC Away" playoff placeholders are not spelled alike), so this decoder keeps the id and the consumers join on it.
//
// Every child is read and the clubs are ONE list: a league's goals-per-game rank is over every club in the league, not over a conference. A stat that is missing, blank, not whole or below zero is
// an error naming the club and the stat, never a zero; a blank or repeated team id is an error; an empty table is an error.

/// One club's place in a soccer league: the ESPN team id, the short name and abbreviation, and the season counts the goals-per-game reading needs.
type SoccerRow =
    { /// ESPN's team id, as the slate row's `home_team_id` / `away_team_id` carry it.
      Id: string
      Team: string
      Abbrev: string
      Played: int
      Points: int
      GoalsFor: int
      GoalsAgainst: int }

let private soccerEntryDecoder : Decoder<SoccerRow> =
    Decode.object (fun get ->
        let club =
            get.Required.Field "team" (Decode.object (fun t -> t.Required.Field "id" Decode.string, t.Required.Field "shortDisplayName" Decode.string, t.Required.Field "abbreviation" Decode.string))
        club, get.Required.Field "stats" (Decode.list richStatDecoder))
    |> Decode.andThen (fun ((id, team, abbrev), stats) ->
        let count name = richWhole stats name |> Result.bind (fun n -> if n >= 0 then Ok n else Error(sprintf "stat \"%s\" is %d, below zero" name n))
        let res =
            if id.Trim() = "" then Error "the team id is blank"
            else
                count "gamesPlayed" |> Result.bind (fun played ->
                count "points" |> Result.bind (fun points ->
                count "pointsFor" |> Result.bind (fun goalsFor ->
                count "pointsAgainst" |> Result.map (fun goalsAgainst ->
                    ({ Id = id; Team = team; Abbrev = abbrev; Played = played; Points = points; GoalsFor = goalsFor; GoalsAgainst = goalsAgainst } : SoccerRow)))))
        match res with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

let private soccerRowsDecoder : Decoder<SoccerRow list> =
    Decode.field "children" (Decode.list (Decode.at [ "standings"; "entries" ] (Decode.list soccerEntryDecoder)))
    |> Decode.map List.concat
    |> Decode.andThen (fun rows ->
        match rows with
        | [] -> Decode.fail "the table has no entries"
        | _ ->
            match duplicatedBy (fun (r: SoccerRow) -> r.Id) rows with
            | [] -> Decode.succeed rows
            | ids -> Decode.fail (sprintf "more than one row answers to team id: %s" (String.concat ", " ids)))

/// Every club of a soccer league table (all conferences or groups together), or the reason there are none.
let soccerFromString (json: string) : Result<SoccerRow list, string> =
    Decode.fromString soccerRowsDecoder json

// ── College football and basketball, typed (consumers slice 4, 2026-12-04) ───────────────────────────────────────────────────────────────────────
//
// `/espn-standings/football/college-football/standings` and `/espn-standings/basketball/mens-college-basketball/standings`. Read on a runner (`probe-college.yml`, record `outbox/probe-college-latest.json`,
// run 4 of 2026-12-04, over EVERY team): CFB 138 teams in 11 groups (the Sun Belt is two divisions nested one level down), CBB 365 teams in 32 conferences, 2,590,530 and 6,139,108 bytes; 91 and 84 stat
// types, every one on every team. THE NAME REPEATS: `pointsFor` is on a team seven times (the season, `homerecord_`, `awayrecord_`, `vsdivision_`, `vsconf_`, `vsaprankedteams_`, `vsusarankedteams_`),
// each with its own `type`, so a reader by name takes whichever is first and is right only by the order of the list. These decoders read by TYPE, and a type that is missing or twice is an error.
//
// WHAT IS READ, by type. Both sports: `total` (the season record, text "10-2"), `pointsfor`, `pointsagainst`, `pointdifferential`, `streak` ("W3"), `vsconf` and `vsaprankedteams` (records, "7-1"). CFB: `homerecord` and
// `awayrecord` and `wins`. CBB: `home` and `road` (the away record is named `road`), `wins`, `losses`, `avgpointsfor` and `avgpointsagainst`. THE FORMATS HOLD FOR EVERY TEAM (138 of 138 and 365 of 365): each
// record is two whole numbers joined by "-", each streak is W or L and a whole number, `pointdifferential` is `pointsfor` minus `pointsagainst`, no team has played no games, and for CBB ESPN's average
// equals points over games (wins plus losses) within 0.05 and `wins`-`losses` is the record text. A payload that says two things is refused, not read as either. There is NO per-game average for CFB, and no
// `losses`: games played is the sum of the record, and points per game is points over games for both sports (for CBB that IS ESPN's average).
//
// THE JOIN IS BY ESPN TEAM ID (the slate row's `home_team_id` and `away_team_id`), as the soccer tables: CFB 18 of 18 rows that carry ids find both teams, CBB 270 of 307 (in all 37 the AWAY team is the one
// the table does not hold). There is no count floor: a short table prints its size beside every rank ("#3 of 12"), so it cannot be mistaken for the full one. A blank stat, a count below zero, a blank or
// repeated id, an empty table: each an error naming the team and the stat.

/// One team of a college table: the ESPN team id, the short name and abbreviation, and the season counts every college surface reads.
type CollegeRow =
    { /// ESPN's team id, as the slate row's `home_team_id` / `away_team_id` carry it.
      Id: string
      Team: string
      Abbrev: string
      Wins: int
      Losses: int
      /// wins + losses.
      Played: int
      /// ESPN's own text, "10-2".
      Overall: string
      Home: string
      Away: string
      VsConf: string
      /// The record against AP-ranked teams (`vsaprankedteams`).
      VsTop25: string
      PointsFor: int
      PointsAgainst: int
      Diff: int
      /// ESPN's own text, "W3" or "L1".
      Streak: string }

/// The one stat of this type, or why not (missing, or more than one).
let private typedStat (stats: RichStat list) (ty: string) : Result<RichStat, string> =
    match stats |> List.filter (fun s -> s.Type = Some ty) with
    | [ one ] -> Ok one
    | [] -> Error(sprintf "missing stat of type \"%s\"" ty)
    | _ -> Error(sprintf "more than one stat of type \"%s\"" ty)

let private typedValue (stats: RichStat list) (ty: string) : Result<float, string> =
    typedStat stats ty
    |> Result.bind (fun s ->
        match s.Value with
        | None -> Error(sprintf "stat of type \"%s\" has no value" ty)
        | Some v when System.Double.IsNaN v || System.Double.IsInfinity v -> Error(sprintf "stat of type \"%s\" is not finite" ty)
        | Some v -> Ok v)

let private typedWhole (stats: RichStat list) (ty: string) : Result<int, string> =
    typedValue stats ty
    |> Result.bind (fun v -> if abs v < 1000000.0 && v = System.Math.Floor v then Ok(int v) else Error(sprintf "stat of type \"%s\" is %g, not a whole number" ty v))

let private typedCount (stats: RichStat list) (ty: string) : Result<int, string> =
    typedWhole stats ty |> Result.bind (fun n -> if n < 0 then Error(sprintf "stat of type \"%s\" is %d, below zero" ty n) else Ok n)

let private typedText (stats: RichStat list) (ty: string) : Result<string, string> =
    typedStat stats ty
    |> Result.bind (fun s ->
        match s.DisplayValue with
        | None -> Error(sprintf "stat of type \"%s\" has no displayValue" ty)
        | Some text when text.Trim() = "" -> Error(sprintf "stat of type \"%s\" has a blank displayValue" ty)
        | Some text -> Ok(text.Trim()))

/// A record's text, "10-2": two whole numbers joined by "-".
let private recordOf (ty: string) (text: string) : Result<int * int, string> =
    let m = System.Text.RegularExpressions.Regex.Match(text, @"^(\d{1,3})-(\d{1,3})$")
    if m.Success then Ok(int m.Groups.[1].Value, int m.Groups.[2].Value) else Error(sprintf "stat of type \"%s\" is \"%s\", not a W-L record" ty text)

/// A record the page prints as ESPN wrote it, after checking it is a record.
let private recordText (stats: RichStat list) (ty: string) : Result<string, string> =
    typedText stats ty |> Result.bind (fun text -> recordOf ty text |> Result.map (fun _ -> text))

/// A streak's text, "W3" or "L1" (ESPN's own, kept).
let private streakText (stats: RichStat list) : Result<string, string> =
    typedText stats "streak"
    |> Result.bind (fun text ->
        if System.Text.RegularExpressions.Regex.IsMatch(text, @"^[WL]\d{1,3}$") then Ok text
        else Error(sprintf "stat of type \"streak\" is \"%s\", not W or L and a number" text))

/// Which splits and cross-checks one sport's entries carry.
type private CollegeShape =
    { HomeType: string
      AwayType: string
      /// CBB only: ESPN's own wins/losses and per-game averages, which must agree with the record text and the points.
      CrossChecked: bool }

/// `result { let! ... }` over `Result<_, string>`: the first Error stops the chain and is the answer.
type private ResultBuilder() =
    member _.Bind(r: Result<'a, string>, f: 'a -> Result<'b, string>) : Result<'b, string> = Result.bind f r
    member _.Return(x: 'a) : Result<'a, string> = Ok x
    member _.ReturnFrom(r: Result<'a, string>) : Result<'a, string> = r

let private result = ResultBuilder()

/// ESPN says one thing twice (a stat and the text beside it) and the two must agree.
let private agree (what: string) (a: 'a) (b: 'a) : Result<unit, string> = if a = b then Ok() else Error(what)

/// CBB only: ESPN's own `losses` and per-game averages beside the totals, which must agree with the record text and the points (measured on all 365 teams of the 2026-12-04 table).
/// ESPN occasionally includes an extra (e.g. non-D1) game in `pointsfor`/`avgpointsfor`/`avgpointsagainst` before `wins+losses` reflects it; accept when both averages agree on the same integer game count `n >= wins + losses`.
let private collegeCrossChecks (stats: RichStat list) (overall: string) (wins: int) (losses: int) (pf: int) (pa: int) : Result<unit, string> =
    result {
        let! statLosses = typedCount stats "losses"
        do! agree (sprintf "stat of type \"losses\" is %d but the record \"%s\" has %d" statLosses overall losses) statLosses losses
        let! avgFor = typedValue stats "avgpointsfor"
        let! avgAgainst = typedValue stats "avgpointsagainst"
        let played = wins + losses
        let matchesCount (n: int) =
            n > 0
            && abs (float pf / float n - avgFor) <= 0.05
            && abs (float pa / float n - avgAgainst) <= 0.05
        let inferredN =
            if avgFor > 0.0 then int (System.Math.Round(float pf / avgFor)) else 0
        if matchesCount played || (inferredN >= played && matchesCount inferredN) then
            return ()
        else
            let playedF = float played
            do! (if abs (float pf / playedF - avgFor) > 0.05 then Error(sprintf "stat of type \"avgpointsfor\" is %g but points for %d over %d games is %.2f" avgFor pf played (float pf / playedF)) else Ok())
            do! (if abs (float pa / playedF - avgAgainst) > 0.05 then Error(sprintf "stat of type \"avgpointsagainst\" is %g but points against %d over %d games is %.2f" avgAgainst pa played (float pa / playedF)) else Ok())
    }

let private collegeEntryDecoder (shape: CollegeShape) : Decoder<CollegeRow> =
    Decode.object (fun get ->
        let club =
            get.Required.Field "team" (Decode.object (fun t -> t.Required.Field "id" Decode.string, t.Required.Field "shortDisplayName" Decode.string, t.Required.Field "abbreviation" Decode.string))
        club, get.Required.Field "stats" (Decode.list richStatDecoder))
    |> Decode.andThen (fun ((id, team, abbrev), stats) ->
        let res =
            result {
                do! (if id.Trim() = "" then Error "the team id is blank" else Ok())
                let! overall = recordText stats "total"
                let! (wins, losses) = recordOf "total" overall
                let! statWins = typedCount stats "wins"
                do! agree (sprintf "stat of type \"wins\" is %d but the record \"%s\" has %d" statWins overall wins) statWins wins
                do! (if wins + losses = 0 then Error "the team has played no games" else Ok())
                let! home = recordText stats shape.HomeType
                let! away = recordText stats shape.AwayType
                let! vsConf = recordText stats "vsconf"
                let! vsTop25 = recordText stats "vsaprankedteams"
                let! pf = typedCount stats "pointsfor"
                let! pa = typedCount stats "pointsagainst"
                let! diff = typedWhole stats "pointdifferential"
                do! agree (sprintf "stat of type \"pointdifferential\" is %d but points for %d minus points against %d is %d" diff pf pa (pf - pa)) diff (pf - pa)
                let! streak = streakText stats
                do! (if shape.CrossChecked then collegeCrossChecks stats overall wins losses pf pa else Ok())
                return
                    ({ Id = id; Team = team; Abbrev = abbrev; Wins = wins; Losses = losses; Played = wins + losses; Overall = overall; Home = home; Away = away
                       VsConf = vsConf; VsTop25 = vsTop25; PointsFor = pf; PointsAgainst = pa; Diff = diff; Streak = streak } : CollegeRow)
            }
        match res with
        | Ok row -> Decode.succeed row
        | Error why -> Decode.fail (sprintf "%s: %s" team why))

/// Decode one entry without failing sibling entries in the table.
let private collegeEntryResultDecoder (entry: Decoder<CollegeRow>) : Decoder<Result<CollegeRow, string>> =
    Decode.value |> Decode.map (Decode.fromValue "$" entry)

/// A group's entries and its sub-groups' entries (the Sun Belt's East and West divisions sit one level down). A third level is an error: it would be dropped, and a short table must not pass as a whole one.
let private collegeLeafDecoder (entry: Decoder<Result<CollegeRow, string>>) : Decoder<Result<CollegeRow, string> list> =
    Decode.object (fun get -> get.Optional.At [ "standings"; "entries" ] (Decode.list entry), get.Optional.Field "children" (Decode.list Decode.value))
    |> Decode.andThen (fun (own, children) ->
        match children with
        | Some(_ :: _) -> Decode.fail "a standings group is nested more than two levels deep"
        | _ -> Decode.succeed (defaultArg own []))

let private collegeNodeDecoder (entry: Decoder<Result<CollegeRow, string>>) : Decoder<Result<CollegeRow, string> list> =
    Decode.object (fun get -> get.Optional.At [ "standings"; "entries" ] (Decode.list entry), get.Optional.Field "children" (Decode.list (collegeLeafDecoder entry)))
    |> Decode.map (fun (own, children) -> (defaultArg own []) @ (defaultArg children [] |> List.concat))

let private collegeRowsDecoder (shape: CollegeShape) : Decoder<CollegeRow list> =
    Decode.field "children" (Decode.list (collegeNodeDecoder (collegeEntryResultDecoder (collegeEntryDecoder shape))))
    |> Decode.map List.concat
    |> Decode.andThen (fun results ->
        let rows = results |> List.choose (function Ok r -> Some r | Error _ -> None)
        let errors = results |> List.choose (function Error e -> Some e | Ok _ -> None)
        match rows, errors with
        | [], err :: _ -> Decode.fail err
        | _ ->
        match rows with
        | [] -> Decode.fail "the table has no entries"
        | _ ->
            match duplicatedBy (fun (r: CollegeRow) -> r.Id) rows with
            | [] -> Decode.succeed rows
            | ids -> Decode.fail (sprintf "more than one row answers to team id: %s" (String.concat ", " ids)))

/// Every team of the college football table (every conference and division together), or the reason there are none.
let cfbFromString (json: string) : Result<CollegeRow list, string> =
    Decode.fromString (collegeRowsDecoder { HomeType = "homerecord"; AwayType = "awayrecord"; CrossChecked = false }) json

/// Every team of the college basketball table, or the reason there are none.
let cbbFromString (json: string) : Result<CollegeRow list, string> =
    Decode.fromString (collegeRowsDecoder { HomeType = "home"; AwayType = "road"; CrossChecked = true }) json
