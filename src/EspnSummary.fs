module EspnSummary

open Thoth.Json
open Desk

// ESPN'S MATCH SUMMARY, AS THE RELAY SERVES IT, DECODED STRICTLY. The owner's Cross-Sport Stats & Dossier Plan, section 1 ("Last 5 matches" and "Head-to-head meetings", `ESPN Summary`).
//
// WHAT THIS READS: `GET /espn-summary/sports/<sport>/<league>/summary?event=<espn_event_id>`, one request per game, when its Dossier opens (pull only, memoised by event id for the page's life).
// Probed on a runner 2026-12-03, 12 summaries (`outbox/captures/20261203T2106Z/summary-*.json`; the NFL's three, the EPL's three and one each of La Liga, the Bundesliga, Serie A, Ligue 1, MLS and
// the Championship). Only three keys are read:
//
//   header.competitions[0].competitors   exactly two, `homeAway` home and away, each with `team.id` and `team.displayName`. The slate's home and away are the same two clubs, the same way round
//                                        (`forGame` REQUIRES it, by team id: the slate row's `home_team_id` and `away_team_id`; probed 2026-12-04 over the 13 captured days, 6 of the 12 summaries have a slate row and all 6
//                                        match on id and on name; the other 6 have none in those captures, so nothing was compared for them, and an earlier note here that said "12 of 12" cannot be reproduced).
//                                        Everything else is matched to these two, by id, never by position.
//   lastFiveGames                        two entries (their `displayOrder` is NOT the home/away order: the Rams, at home, are displayOrder 2), each a club and its five games OLDEST FIRST.
//   seasonseries                         one entry of type "head-to-head": ESPN's own `summary` text ("FUL leads series 4-0-1") and up to five meetings, NEWEST FIRST.
//
// THREE THINGS THE PROBE REFUTED, each one a defect waiting in the obvious reading:
//   1. A game's `score` ("2-0") is the WINNER'S score first, not this club's: Tottenham lost 0-1 at Leeds and the field says "1-0" beside an `L` (100 of 100 recent games read winner-first; only
//      66 of 100 happen to read club-first). The decoder derives for and against from `homeTeamId`, `awayTeamId`, `homeTeamScore` and `awayTeamScore`, and fails if ESPN's own `gameResult` disagrees.
//   2. `header...team.form` (a string like "WWLWW") is a DIFFERENT list from `lastFiveGames`: it matched for 2 of 8 soccer games and differed for 6 (it is not even a reversal). It names no games,
//      so nothing can say which five it is. It is not read.
//   3. The NFL's three captured summaries carry NO `seasonseries` (and the two finished games carry no `lastFiveGames` either: ESPN drops it once the game starts, as an in-progress game on the 2026-12-04 runner probe also showed). A key that is absent is an ANSWER
//      ("ESPN's summary carries no ..."), said in words; a key that is present and wrong is an ERROR naming the path. Neither is drawn as empty.
//
// NOT VERIFIED: a penalty shootout or an aggregate score (none of the 100 recent games had one, every shootout and aggregate field read "0"); an NFL tie (ESPN's letter for it is unknown, so
// anything but W, D or L is an Error naming the value); the NFL's `seasonseries` shape if it ever appears (the competition name is therefore optional there).

/// A game's result from one club's point of view.
type Mark =
    | Won
    | Drawn
    | Lost

let markLetter (m: Mark) : string =
    match m with
    | Won -> "W"
    | Drawn -> "D"
    | Lost -> "L"

/// Where a game was, in ESPN's own word for it (`atVs`). "@" is a road game: the club was at the OTHER side's ground. "vs" is every other game, and ESPN lists a nominal home and away side for those too:
/// `AtHome` is "vs" with the club listed as the home side (some of these are neutral-site games, with a nominal home side: Duke v Washington State at Acrisure Arena, neutralSite true), and `NeutralSite`
/// is "vs" with the club listed as the AWAY side. Read live on 2026-12-04 (`capture-summary`, run 47364956190, `outbox/capture-summary-latest.json`): 25 of 25 such past games carry `neutralSite: true` in ESPN's own
/// header, and no "@" entry had the club at home (0 of 87), so the page shows "vs" for both and never "@".
type Played =
    | AtHome
    | OnRoad
    | NeutralSite

/// One of a club's last five games, from that club's point of view. `Date` is ESPN's full stamp ("2026-10-24T16:30Z"), kept so the order can be checked; the day is its first ten characters.
type RecentGame =
    { Id: string
      Date: string
      Played: Played
      Opponent: string
      For: int
      Against: int
      Mark: Mark
      Competition: string }

type Recent =
    { TeamId: string
      Team: string
      /// Oldest first, sorted by date here (the payload's order is not relied on).
      Games: RecentGame list }

type Form = { HomeRecent: Recent; AwayRecent: Recent }

/// One meeting, as ESPN lists it: home side first, scores as home then away.
type Meeting =
    { Id: string
      Date: string
      HomeName: string
      HomeScore: int
      AwayName: string
      AwayScore: int
      Competition: string option }

type HeadToHead =
    { /// ESPN's own sentence ("FUL leads series 4-0-1"). Not recomputed.
      Summary: string
      /// Newest first, as served.
      Meetings: Meeting list }

type Side = { Id: string; Name: string }

type Linescores = { Home: string list; Away: string list }

type PlayerLine =
    { Name: string
      Pts: int
      Reb: int
      Ast: int
      Fg: string
      ThreePt: string
      PlusMinus: string option }

type BoxLeaders = { Home: PlayerLine list; Away: PlayerLine list }

/// What a summary says. Each section is its OWN result: a summary with a good head-to-head and a malformed `lastFiveGames` still draws the head-to-head.
type Summary =
    { Home: Side
      Away: Side
      Form: Result<Form, string>
      Series: Result<HeadToHead, string>
      Linescores: Linescores option
      Leaders: BoxLeaders option
      Officials: string list }

/// What the page has read of one game's summary.
type Feed =
    | NotRead
    | Pending
    | Failed of string
    | Read of Summary

/// A page pinned to a capture reads nothing, and its Dossier says so.
let pinned : Feed = Failed "not fetched on a pinned capture"

/// The ESPN sport/league a slate game's summary is read through, for the sports whose summary was PROBED (the 12 above, and college football and men's college basketball, probed 2026-12-04 by
/// `probe-college`: a scheduled game carries `lastFiveGames` and neither sport's captured game carries `seasonseries`; the relay answered 403 for both until its allow-list admitted the hyphen
/// in the league slug, field-relay-nba `a83179e`, which answers 200 for both). A sport not here makes no request and draws no block: the EFL's lower divisions and the continental cups were not captured.
let leagueOf (sport: Sport) : string option =
    match sport with
    | Sport.NBA -> Some "basketball/nba"
    | Sport.WNBA -> Some "basketball/wnba"
    | Sport.NFL -> Some "football/nfl"
    | Sport.CFB -> Some "football/college-football"
    | Sport.CBB -> Some "basketball/mens-college-basketball"
    | Sport.EPL -> Some "soccer/eng.1"
    | Sport.EFLChampionship -> Some "soccer/eng.2"
    | Sport.LaLiga -> Some "soccer/esp.1"
    | Sport.Bundesliga -> Some "soccer/ger.1"
    | Sport.SerieA -> Some "soccer/ita.1"
    | Sport.Ligue1 -> Some "soccer/fra.1"
    | Sport.MLS -> Some "soccer/usa.1"
    | _ -> None

/// The relay route for one game, or None for a sport that has none.
let routeFor (sport: Sport) (eventId: string) : string option =
    leagueOf sport |> Option.map (fun league -> sprintf "/espn-summary/sports/%s/summary?event=%s" league eventId)

// ── decoders ───────────────────────────────────────────────────────────

/// A score, served as a string ("21"): digits only, whole, not negative.
let private score (label: string) : Decoder<int> =
    Decode.string
    |> Decode.andThen (fun s ->
        if s <> "" && s |> Seq.forall System.Char.IsDigit && s.Length <= 3 then Decode.succeed (int s)
        else Decode.fail (sprintf "%s is \"%s\", not a whole score" label s))

/// ESPN's stamp ("2026-10-24T16:30Z"): it must open with a day.
let private stamp (label: string) : Decoder<string> =
    Decode.string
    |> Decode.andThen (fun s ->
        if System.Text.RegularExpressions.Regex.IsMatch(s, @"^\d{4}-\d{2}-\d{2}") then Decode.succeed s
        else Decode.fail (sprintf "%s is \"%s\", not a date" label s))

let private markOf (mine: int) (theirs: int) : Mark = if mine > theirs then Won elif mine < theirs then Lost else Drawn

type private RawGame =
    { RId: string
      RAtVs: string
      RDate: string
      RHomeId: string
      RAwayId: string
      RHomeScore: int
      RAwayScore: int
      RResult: string
      ROpponentId: string
      ROpponent: string
      RCompetition: string }

let private rawGame : Decoder<RawGame> =
    Decode.object (fun get ->
        let id = get.Required.Field "id" Decode.string
        { RId = id
          RAtVs = get.Required.Field "atVs" Decode.string
          RDate = get.Required.Field "gameDate" (stamp (sprintf "event %s gameDate" id))
          RHomeId = get.Required.Field "homeTeamId" Decode.string
          RAwayId = get.Required.Field "awayTeamId" Decode.string
          RHomeScore = get.Required.Field "homeTeamScore" (score (sprintf "event %s homeTeamScore" id))
          RAwayScore = get.Required.Field "awayTeamScore" (score (sprintf "event %s awayTeamScore" id))
          RResult = get.Required.Field "gameResult" Decode.string
          ROpponentId = get.Required.At [ "opponent"; "id" ] Decode.string
          ROpponent = get.Required.At [ "opponent"; "displayName" ] Decode.string
          RCompetition = get.Required.Field "leagueAbbreviation" Decode.string })

/// One game of the club `teamId`. Fails when the event is not that club's, when `atVs` says "@" for the home side or says neither "vs" nor "@", when the opponent disagrees with the home and away ids, and when ESPN's own result letter disagrees with
/// the scores it also sent: a payload that says two things about one game is not read as either.
let private gameDecoder (teamId: string) : Decoder<RecentGame> =
    rawGame
    |> Decode.andThen (fun r ->
        let side =
            if r.RHomeId = teamId then Some(AtHome, r.RHomeScore, r.RAwayScore, r.RAwayId)
            elif r.RAwayId = teamId then Some(OnRoad, r.RAwayScore, r.RHomeScore, r.RHomeId)
            else None
        match side with
        | None -> Decode.fail (sprintf "event %s is not a game of team %s (it is %s v %s)" r.RId teamId r.RHomeId r.RAwayId)
        | Some(played, mine, theirs, opponentId) ->
            let said =
                match r.RResult with
                | "W" -> Some Won
                | "D" -> Some Drawn
                | "L" -> Some Lost
                | _ -> None
            // `atVs` against the side the club was: "@" needs the away side (a road game is the other side's ground); "vs" is accepted on either (see `Played`); any other word is a payload this does not understand.
            let shown =
                match r.RAtVs, played with
                | "vs", AtHome -> Ok AtHome
                | "vs", _ -> Ok NeutralSite
                | "@", OnRoad -> Ok OnRoad
                | "@", _ -> Error(sprintf "event %s: atVs is \"@\" but team %s is the home side" r.RId teamId)
                | other, _ -> Error(sprintf "event %s: atVs is \"%s\", not \"vs\" or \"@\"" r.RId other)
            match shown with
            | Error why -> Decode.fail why
            | Ok _ when r.ROpponentId <> opponentId -> Decode.fail (sprintf "event %s: the opponent is %s but the other side is %s" r.RId r.ROpponentId opponentId)
            | Ok shown ->
                match said with
                | None -> Decode.fail (sprintf "event %s: gameResult is \"%s\", not W, D or L" r.RId r.RResult)
                | Some m when m <> markOf mine theirs ->
                    Decode.fail (sprintf "event %s: gameResult says %s but the scores are %d-%d" r.RId (markLetter m) mine theirs)
                | Some m ->
                    Decode.succeed
                        { Id = r.RId
                          Date = r.RDate
                          Played = shown
                          Opponent = r.ROpponent
                          For = mine
                          Against = theirs
                          Mark = m
                          Competition = r.RCompetition })

let private recentDecoder : Decoder<Recent> =
    Decode.at [ "team"; "id" ] Decode.string
    |> Decode.andThen (fun teamId ->
        Decode.object (fun get ->
            { TeamId = teamId
              Team = get.Required.At [ "team"; "displayName" ] Decode.string
              Games = get.Required.Field "events" (Decode.list (gameDecoder teamId)) }))
    // The sort is its own step, AFTER a successful decode: inside `Decode.object` a field that failed is a null placeholder, and sorting it threw instead of naming the game that failed.
    |> Decode.map (fun r -> { r with Games = r.Games |> List.sortBy (fun g -> g.Date, g.Id) })
    |> Decode.andThen (fun r ->
        if List.length r.Games > 5 then Decode.fail (sprintf "team %s has %d recent games, not at most five" r.TeamId (List.length r.Games))
        else Decode.succeed r)

let private sideDecoder : Decoder<Side> =
    Decode.object (fun get ->
        { Id = get.Required.Field "id" Decode.string
          Name = get.Required.Field "displayName" Decode.string })

/// The two clubs of the game, home and away, from the header, plus optional quarter/half linescores.
let private sidesDecoder : Decoder<Side * Side * Linescores option> =
    let competitor =
        Decode.object (fun get ->
            get.Required.Field "homeAway" Decode.string,
            get.Required.Field "team" sideDecoder,
            get.Optional.Field "linescores" (Decode.list (Decode.field "displayValue" Decode.string)))
    Decode.at [ "header"; "competitions" ] (Decode.index 0 (Decode.field "competitors" (Decode.list competitor)))
    |> Decode.andThen (fun cs ->
        match cs |> List.filter (fun (ha, _, _) -> ha = "home"), cs |> List.filter (fun (ha, _, _) -> ha = "away") with
        | [ (_, h, hl) ], [ (_, a, al) ] when List.length cs = 2 ->
            let ls : Linescores option =
                match hl, al with
                | Some hs, Some aws when not (List.isEmpty hs) && List.length hs = List.length aws ->
                    Some { Home = hs; Away = aws }
                | _ -> None
            Decode.succeed (h, a, ls)
        | _ -> Decode.fail (sprintf "header.competitions[0].competitors is not one home and one away (it has %d: %s)" (List.length cs) (cs |> List.map (fun (ha, _, _) -> ha) |> String.concat ", ")))

let private formOf (home: Side) (away: Side) (v: JsonValue) : Result<Form, string> =
    Decode.fromValue "$.lastFiveGames" (Decode.list recentDecoder) v
    |> Result.bind (fun teams ->
        match teams |> List.tryFind (fun t -> t.TeamId = home.Id), teams |> List.tryFind (fun t -> t.TeamId = away.Id) with
        | Some h, Some a when List.length teams = 2 -> Ok { HomeRecent = h; AwayRecent = a }
        | _ -> Error(sprintf "lastFiveGames does not hold exactly the home club (%s) and the away club (%s): it holds %s" home.Id away.Id (teams |> List.map (fun t -> t.TeamId) |> String.concat ", ")))

type private RawCompetitor = { CHomeAway: string; CName: string; CScore: int }

let private meetingDecoder : Decoder<Meeting> =
    let competitor (label: string) =
        Decode.object (fun get ->
            { CHomeAway = get.Required.Field "homeAway" Decode.string
              CName = get.Required.At [ "team"; "displayName" ] Decode.string
              CScore = get.Required.Field "score" (score label) })
    Decode.field "id" Decode.string
    |> Decode.andThen (fun id ->
        Decode.object (fun get ->
            id,
            get.Required.Field "date" (stamp (sprintf "meeting %s date" id)),
            get.Required.Field "competitors" (Decode.list (competitor (sprintf "meeting %s score" id))),
            get.Optional.Field "competitionName" Decode.string)
        |> Decode.andThen (fun (id, date, cs, comp) ->
            match cs |> List.filter (fun c -> c.CHomeAway = "home"), cs |> List.filter (fun c -> c.CHomeAway = "away") with
            | [ h ], [ a ] when List.length cs = 2 ->
                Decode.succeed
                    { Id = id
                      Date = date
                      HomeName = h.CName
                      HomeScore = h.CScore
                      AwayName = a.CName
                      AwayScore = a.CScore
                      Competition = comp }
            | _ -> Decode.fail (sprintf "meeting %s does not have exactly one home and one away side" id)))

/// `seasonseries` is a list of series; the head-to-head is the one whose `type` says so. Another type is none of this block's business and is not decoded.
let private seriesOf (v: JsonValue) : Result<HeadToHead, string> =
    Decode.fromValue "$.seasonseries" (Decode.list (Decode.map2 (fun t raw -> t, raw) (Decode.field "type" Decode.string) Decode.value)) v
    |> Result.bind (fun entries ->
        match entries |> List.filter (fun (t, _) -> t = "head-to-head") with
        | [ (_, raw) ] ->
            let entry =
                Decode.object (fun get ->
                    { Summary = get.Required.Field "summary" Decode.string
                      Meetings = get.Required.Field "events" (Decode.list meetingDecoder) })
            Decode.fromValue "$.seasonseries[head-to-head]" entry raw
        | [] -> Error(sprintf "seasonseries has no head-to-head entry (its types: %s)" (if List.isEmpty entries then "none" else entries |> List.map fst |> String.concat ", "))
        | _ -> Error "seasonseries has more than one head-to-head entry")

type private RawAthlete =
    { AName: string
      ADidNotPlay: bool option
      AStats: string list }

type private RawStatGroup =
    { GNames: string list
      GAthletes: RawAthlete list }

type private RawTeamBox =
    { BTeamId: string
      BStats: RawStatGroup list }

let private rawTeamBoxDecoder : Decoder<RawTeamBox> =
    let athlete =
        Decode.object (fun get ->
            { AName = get.Required.At [ "athlete"; "displayName" ] Decode.string
              ADidNotPlay = get.Optional.Field "didNotPlay" Decode.bool
              AStats = get.Optional.Field "stats" (Decode.list Decode.string) |> Option.defaultValue [] })
    let statGroup =
        Decode.object (fun get ->
            { GNames = get.Required.Field "names" (Decode.list Decode.string)
              GAthletes = get.Required.Field "athletes" (Decode.list athlete) })
    Decode.object (fun get ->
        { BTeamId = get.Required.At [ "team"; "id" ] Decode.string
          BStats = get.Required.Field "statistics" (Decode.list statGroup) })

let private leadersForTeam (teamId: string) (teams: RawTeamBox list) : PlayerLine list option =
    teams
    |> List.tryFind (fun t -> t.BTeamId = teamId)
    |> Option.bind (fun t -> List.tryHead t.BStats)
    |> Option.bind (fun sg ->
        let idx name = sg.GNames |> List.tryFindIndex ((=) name)
        match idx "PTS", idx "REB", idx "AST", idx "FG", idx "3PT" with
        | Some iPts, Some iReb, Some iAst, Some iFg, Some i3 ->
            let iPm = idx "+/-"
            let parseInt (s: string) =
                match System.Int32.TryParse(s.Trim()) with
                | true, n -> Some n
                | false, _ -> None
            let at (xs: string list) (i: int) = xs |> List.tryItem i
            let lines =
                sg.GAthletes
                |> List.choose (fun a ->
                    if a.ADidNotPlay = Some true || List.isEmpty a.AStats then None
                    else
                        match at a.AStats iPts |> Option.bind parseInt,
                              at a.AStats iReb |> Option.bind parseInt,
                              at a.AStats iAst |> Option.bind parseInt,
                              at a.AStats iFg,
                              at a.AStats i3 with
                        | Some pts, Some reb, Some ast, Some fg, Some tp ->
                            Some
                                { Name = a.AName
                                  Pts = pts
                                  Reb = reb
                                  Ast = ast
                                  Fg = fg
                                  ThreePt = tp
                                  PlusMinus = iPm |> Option.bind (at a.AStats) }
                        | _ -> None)
                |> List.sortBy (fun p -> -p.Pts, p.Name)
                |> List.truncate 4
            if List.isEmpty lines then None else Some lines
        | _ -> None)

let private leadersOf (home: Side) (away: Side) (v: JsonValue) : BoxLeaders option =
    match Decode.fromValue "$.boxscore.players" (Decode.field "players" (Decode.list rawTeamBoxDecoder)) v with
    | Error _ -> None
    | Ok teams ->
        match leadersForTeam home.Id teams, leadersForTeam away.Id teams with
        | Some hs, Some aws -> Some { Home = hs; Away = aws }
        | _ -> None

let private officialsOf (v: JsonValue) : string list =
    let official =
        Decode.object (fun get ->
            let f = get.Optional.Field "fullName" Decode.string
            let d = get.Optional.Field "displayName" Decode.string
            f |> Option.orElse d)
    match Decode.fromValue "$.gameInfo.officials" (Decode.field "officials" (Decode.list official)) v with
    | Error _ -> []
    | Ok xs -> xs |> List.choose id |> List.map (fun s -> s.Trim()) |> List.filter (fun s -> s <> "")

type private Parts =
    { Sides: Side * Side * Linescores option
      LastFive: JsonValue option
      SeasonSeries: JsonValue option
      Boxscore: JsonValue option
      GameInfo: JsonValue option }

/// One game's summary. A body that is not JSON, or has no header with a home and an away club, is an Error; each of the two sections then stands or fails on its own.
let ofBody (body: string) : Result<Summary, string> =
    let top =
        Decode.object (fun get ->
            { Sides = get.Required.Raw sidesDecoder
              LastFive = get.Optional.Field "lastFiveGames" Decode.value
              SeasonSeries = get.Optional.Field "seasonseries" Decode.value
              Boxscore = get.Optional.Field "boxscore" Decode.value
              GameInfo = get.Optional.Field "gameInfo" Decode.value })
    Decode.fromString top body
    |> Result.map (fun p ->
        let home, away, linescores = p.Sides
        { Home = home
          Away = away
          Form =
            (match p.LastFive with
             | None -> Error "ESPN's summary carries no lastFiveGames"
             | Some v -> formOf home away v)
          Series =
            (match p.SeasonSeries with
             | None -> Error "ESPN's summary carries no seasonseries"
             | Some v -> seriesOf v)
          Linescores = linescores
          Leaders = p.Boxscore |> Option.bind (leadersOf home away)
          Officials = p.GameInfo |> Option.map officialsOf |> Option.defaultValue [] })

/// Why a game with no team ids is not read: the slate row cannot be matched to ESPN's clubs.
let noTeamIds = "the slate row carries no team ids to match ESPN's clubs against"

/// The summary of THIS game. ESPN's two team ids must be the slate row's `home_team_id` and `away_team_id`, the same way round: the Dossier prints each club's games under the slate's own
/// home and away names, so a summary whose home is the slate's away (a neutral-site game ESPN lists the other way, or another event) would put each club's form under the other's name, and
/// is refused with both pairs named. A row with no ids is not read at all. Probed 2026-12-04 over the 2026-12-03 capture: the 6 slate rows that have a captured summary all match, and every
/// slate row that carries an `espn_event_id` carries both ids (306 of 306 over the 13 captured days), so this refuses nothing the page could have matched.
let forGame (homeId: string option) (awayId: string option) (body: string) : Result<Summary, string> =
    match homeId, awayId with
    | Some h, Some a ->
        ofBody body
        |> Result.bind (fun s ->
            if s.Home.Id = h && s.Away.Id = a then Ok s
            else Error(sprintf "ESPN's summary is %s (%s) at home against %s (%s), not the slate row's clubs (home %s, away %s)" s.Home.Name s.Home.Id s.Away.Name s.Away.Id h a))
    | _ -> Error noTeamIds
