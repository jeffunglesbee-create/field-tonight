module Fpl

open Thoth.Json

// FANTASY PREMIER LEAGUE, AS THE RELAY SERVES IT: THE SQUAD NUMBERS BEHIND A PREMIER LEAGUE GAME (consumers slice 3, 2026-12-04).
//
// Source: `/fpl/bootstrap-static` on the relay (1,816,842 bytes, `application/json`, `cache-control: public, max-age=3600`), captured on a runner 2026-12-03 21:06Z
// (`outbox/captures/20261203T2106Z/fpl-bootstrap-static.json`). What is in it that is read here: `teams` (20 clubs: `id`, `name`, `short_name`) and `elements` (677 players, 109 fields
// each, of which twelve are read: `id`, `web_name`, `team`, `element_type`, `status`, `news`, `minutes`, `goals_scored`, `expected_goals`, `expected_assists`,
// `expected_goal_involvements`, `form`). The committed fixture (`test/fixtures/fpl-bootstrap-static-2026-12-03-subset.json`) is those twelve fields of all 677 players and the three of all 20
// clubs, each value kept as served. NOT read: the table (`teams[].played` and `points` are 0 on all 20 clubs on this capture, as `Forecast.fs` found on 2026-10-03: the real table is ESPN's), `events`,
// prices, ownership and everything else a fantasy game carries.
//
// WHAT THE DATA IS, MEASURED ON THAT CAPTURE
//
//   The expected values (`expected_goals`, `expected_assists`, `expected_goal_involvements`) and `form` are STRINGS, "0.00" and "2.8"; `goals_scored` and `minutes` are numbers. A string that is
//   not a plain decimal is refused by name, never read as zero.
//
//   `status` is one of a, d, i, n, s, u (478, 20, 68, 1, 4, 106 of the 677): available, doubtful, injured, not available, suspended, unavailable. Every player who is not "a" carries `news`
//   (FPL's own words: "Hamstring injury - 75% chance of playing", "Suspended until 14 Dec", "Has joined Como on loan for the rest of the season"). "u" is a player who has LEFT the club
//   (106 players, 7 of whom have minutes this season), and is not part of any squad that plays tonight: he is counted in the club's season totals (he did score them for it) and left out of the
//   leaders and the availability list. "n" is not available for a reason the news gives ("Ineligible to face parent club").
//
//   A club's players' `goals_scored` do NOT sum to the table's goals for: on this capture, against ESPN's table of the same hour, the two agree for 9 of 20 clubs and differ by 1 to 3 goals for the
//   other 11 (Brighton 23 against the table's 26, Liverpool 20 against 21). The CAUSE was not measured. So the figure is labelled what it is, the players' goals, and is never set beside
//   the table's as if it were the same number.
//
// WHICH CLUB IS WHICH. FPL has no ESPN ids. The slate row's ESPN team id names a club in ESPN's table (`Soccer.clubsOf`), and that table's abbreviation names the FPL club by `short_name`:
// 18 of 20 abbreviations are equal, and the two Manchester clubs differ (ESPN MNC and MAN, FPL MCI and MUN), which `clubOfAbbrev` states as two pairs and nothing else. That is the join
// `Forecast.fs` measured (by name 13 of 20, by abbreviation 18 of 20); with the two pairs it places 20 of 20 on the 2026-12-03 capture. An abbreviation that places no club, or two, is an error
// naming it, never a guess.
//
// A FIELD THAT IS MISSING, THE WRONG TYPE, BELOW ZERO, OR NOT A PLAIN DECIMAL IS AN ERROR NAMING THE PLAYER, never a zero: one bad player refuses the feed, because a squad total with one
// player quietly missing is a number that looks right. Not 20 clubs, a repeated club or player id, a repeated short name, a player on a club that is not one of the 20, and no players at all,
// are errors too.
//
// COMMODITY STATISTICS ONLY (ADR-002 Rule F): season totals, a leader on each measure, and who FPL says is unavailable. No figure here says whom to watch, and none is a composite.

/// FPL's `element_type`: 1 goalkeeper, 2 defender, 3 midfielder, 4 forward.
type Position =
    | Goalkeeper
    | Defender
    | Midfielder
    | Forward

let positionLabel (p: Position) : string =
    match p with
    | Goalkeeper -> "GKP"
    | Defender -> "DEF"
    | Midfielder -> "MID"
    | Forward -> "FWD"

/// FPL's `status`, one letter: a d i n s u.
type Status =
    | Available
    | Doubtful
    | Injured
    | NotAvailable
    | Suspended
    /// Has left the club (loan, sale): FPL still lists him.
    | Left

type Club =
    { Id: int
      Name: string
      /// FPL's three-letter code: ARS, MCI, MUN.
      Short: string }

type Player =
    { Id: int
      /// FPL's `web_name`, the name fans use: "Raya", "E.Le Fée".
      Name: string
      Club: int
      Position: Position
      Status: Status
      /// FPL's own words; empty for an available player.
      News: string
      Minutes: int
      Goals: int
      Xg: float
      Xa: float
      Xgi: float
      /// FPL's `form`, the average points over the recent games.
      Form: float }

type Bootstrap =
    { Clubs: Club list
      Players: Player list }

/// How many clubs the league has. FPL serves exactly its twenty; any other count is not this feed.
let [<Literal>] CLUBS = 20

let private whole (label: string) : Decoder<int> =
    Decode.int
    |> Decode.andThen (fun n -> if n >= 0 then Decode.succeed n else Decode.fail (sprintf "%s is %d, below zero" label n))

let private plainDecimal = System.Text.RegularExpressions.Regex("^-?[0-9]+(\\.[0-9]+)?$")

/// A number FPL serves as text: "0.45", "2.8". Refused unless it is a plain decimal.
let private decimalText (label: string) : Decoder<float> =
    Decode.string
    |> Decode.andThen (fun s ->
        if plainDecimal.IsMatch s then Decode.succeed (float s) else Decode.fail (sprintf "%s is \"%s\", not a plain decimal" label s))

let private nonNegativeDecimal (label: string) : Decoder<float> =
    decimalText label
    |> Decode.andThen (fun v -> if v >= 0.0 then Decode.succeed v else Decode.fail (sprintf "%s is %g, below zero" label v))

let private positionDecoder (label: string) : Decoder<Position> =
    Decode.int
    |> Decode.andThen (fun n ->
        match n with
        | 1 -> Decode.succeed Goalkeeper
        | 2 -> Decode.succeed Defender
        | 3 -> Decode.succeed Midfielder
        | 4 -> Decode.succeed Forward
        | other -> Decode.fail (sprintf "%s has element_type %d, not 1 to 4" label other))

let private statusDecoder (label: string) : Decoder<Status> =
    Decode.string
    |> Decode.andThen (fun s ->
        match s with
        | "a" -> Decode.succeed Available
        | "d" -> Decode.succeed Doubtful
        | "i" -> Decode.succeed Injured
        | "n" -> Decode.succeed NotAvailable
        | "s" -> Decode.succeed Suspended
        | "u" -> Decode.succeed Left
        | other -> Decode.fail (sprintf "%s has status \"%s\", not one of a, d, i, n, s, u" label other))

let private clubDecoder : Decoder<Club> =
    Decode.object (fun get ->
        { Id = get.Required.Field "id" Decode.int
          Name = get.Required.Field "name" Decode.string
          Short = get.Required.Field "short_name" Decode.string })

/// One player. His name and id are read first so every later refusal can say WHICH player.
let private playerDecoder : Decoder<Player> =
    Decode.object (fun get -> get.Required.Field "id" Decode.int, get.Required.Field "web_name" Decode.string)
    |> Decode.andThen (fun (id, name) ->
        let label = sprintf "%s (id %d)" name id
        Decode.object (fun get ->
            { Id = id
              Name = name
              Club = get.Required.Field "team" Decode.int
              Position = get.Required.Field "element_type" (positionDecoder label)
              Status = get.Required.Field "status" (statusDecoder label)
              News = get.Required.Field "news" Decode.string
              Minutes = get.Required.Field "minutes" (whole (label + " minutes"))
              Goals = get.Required.Field "goals_scored" (whole (label + " goals_scored"))
              Xg = get.Required.Field "expected_goals" (nonNegativeDecimal (label + " expected_goals"))
              Xa = get.Required.Field "expected_assists" (nonNegativeDecimal (label + " expected_assists"))
              Xgi = get.Required.Field "expected_goal_involvements" (nonNegativeDecimal (label + " expected_goal_involvements"))
              Form = get.Required.Field "form" (decimalText (label + " form")) }))

let private repeated (keyOf: 'a -> 'k) (items: 'a list) : 'k list =
    items |> List.countBy keyOf |> List.filter (fun (_, n) -> n > 1) |> List.map fst

let private bootstrapDecoder : Decoder<Bootstrap> =
    Decode.object (fun get -> get.Required.Field "teams" (Decode.list clubDecoder), get.Required.Field "elements" (Decode.list playerDecoder))
    |> Decode.andThen (fun (clubs, players) ->
        let ids = clubs |> List.map (fun c -> c.Id) |> Set.ofList
        let strangers = players |> List.filter (fun p -> not (Set.contains p.Club ids))
        if List.length clubs <> CLUBS then
            Decode.fail (sprintf "the FPL table has %d clubs, not %d" (List.length clubs) CLUBS)
        else
            match repeated (fun (c: Club) -> c.Id) clubs, repeated (fun (c: Club) -> c.Short) clubs, repeated (fun (p: Player) -> p.Id) players with
            | (_ :: _ as twice), _, _ -> Decode.fail (sprintf "more than one FPL club has id %s" (twice |> List.map string |> String.concat ", "))
            | _, (_ :: _ as twice), _ -> Decode.fail (sprintf "more than one FPL club has short name %s" (String.concat ", " twice))
            | _, _, (_ :: _ as twice) -> Decode.fail (sprintf "more than one FPL player has id %s" (twice |> List.map string |> String.concat ", "))
            | _ ->
                match players, strangers with
                | [], _ -> Decode.fail "FPL lists no players"
                | _, p :: _ -> Decode.fail (sprintf "%s (id %d) is on club id %d, which is not one of the %d clubs" p.Name p.Id p.Club CLUBS)
                | _ -> Decode.succeed { Clubs = clubs; Players = players })

/// The clubs and players of a `bootstrap-static` body, or the reason it is not one.
let ofString (json: string) : Result<Bootstrap, string> =
    Decode.fromString bootstrapDecoder json

/// What the page has read of FPL: nothing yet, or the body's answer (the clubs and players, or why not).
type Feed =
    | NotRead
    | Answered of Result<Bootstrap, string>

/// A page pinned to a capture reads nothing, and says so.
let pinned : Feed = Answered(Error "not fetched on a pinned capture")

/// ESPN's abbreviation for the two clubs whose FPL `short_name` differs from it. Every other club's abbreviation is its FPL short name.
let private espnToFpl : (string * string) list = [ ("MNC", "MCI"); ("MAN", "MUN") ]

/// The FPL club an ESPN abbreviation names, or why it names none.
let clubOfAbbrev (b: Bootstrap) (abbrev: string) : Result<Club, string> =
    let short =
        match espnToFpl |> List.tryFind (fun (espn, _) -> espn = abbrev) with
        | Some(_, fpl) -> fpl
        | None -> abbrev
    // the short names are unique (`ofString` refuses a body in which two clubs share one), so this finds one club or none
    match b.Clubs |> List.tryFind (fun c -> c.Short = short) with
    | Some one -> Ok one
    | None -> Error(sprintf "ESPN's abbreviation %s names no FPL club" abbrev)

/// The player(s) at the top of a measure for a club: every one that shares the highest value (a tie is named whole, never broken by position in the list), and the value. None when no
/// player is above zero.
type Standout =
    { Value: float
      Who: Player list }

/// One club's season in FPL's numbers.
type Squad =
    { Club: Club
      /// The players' expected goals added up, to two places, and where the club ranks of the 20 (1 is most).
      Xg: float
      XgRank: int
      /// The players' goals added up (NOT the table's goals for: see the header), and the rank of the 20.
      Goals: int
      GoalsRank: int
      /// Highest expected goal involvements (xG + xA), highest expected assists, highest form, among the players still at the club.
      Threat: Standout option
      Creator: Standout option
      InForm: Standout option
      /// Doubtful, injured, not available or suspended, most minutes first: the players FPL says have a problem. Players who have left are not here.
      Unavailable: Player list }

let private standout (value: Player -> float) (players: Player list) : Standout option =
    match players |> List.filter (fun p -> value p > 0.0) with
    | [] -> None
    | candidates ->
        let top = candidates |> List.map value |> List.max
        Some { Value = top; Who = candidates |> List.filter (fun p -> value p = top) |> List.sortBy (fun p -> -p.Minutes, p.Name) }

/// A club's total as hundredths (whole numbers, so two clubs level to two places tie exactly and add up in any order).
let private hundredths (value: Player -> float) (players: Player list) : int =
    players |> List.sumBy (fun p -> int (System.Math.Round(value p * 100.0)))

/// A club's squad, or why this body has none for it.
let squadFor (b: Bootstrap) (club: Club) : Squad =
    let ofClub (c: Club) = b.Players |> List.filter (fun p -> p.Club = c.Id)
    let xgOf (c: Club) = hundredths (fun p -> p.Xg) (ofClub c)
    let goalsOf (c: Club) = ofClub c |> List.sumBy (fun p -> p.Goals)
    let mine = ofClub club
    let here = mine |> List.filter (fun p -> p.Status <> Left)
    { Club = club
      Xg = float (xgOf club) / 100.0
      XgRank = 1 + (b.Clubs |> List.filter (fun c -> xgOf c > xgOf club) |> List.length)
      Goals = goalsOf club
      GoalsRank = 1 + (b.Clubs |> List.filter (fun c -> goalsOf c > goalsOf club) |> List.length)
      Threat = standout (fun p -> p.Xgi) here
      Creator = standout (fun p -> p.Xa) here
      InForm = standout (fun p -> p.Form) here
      Unavailable =
        here
        |> List.filter (fun p -> p.Status = Doubtful || p.Status = Injured || p.Status = NotAvailable || p.Status = Suspended)
        |> List.sortBy (fun p -> -p.Minutes, p.Name) }

/// One fixture row from `/fpl/fixtures`.
type RawFixture =
    { Finished: bool
      TeamH: int
      TeamA: int }

let private rawFixtureDecoder : Decoder<RawFixture> =
    Decode.object (fun get ->
        { Finished = get.Required.Field "finished" Decode.bool
          TeamH = get.Required.Field "team_h" Decode.int
          TeamA = get.Required.Field "team_a" Decode.int })

/// Decode `/fpl/fixtures`, refusing an empty array.
let fixturesFromString (json: string) : Result<RawFixture list, string> =
    Decode.fromString (Decode.list rawFixtureDecoder) json
    |> Result.bind (fun xs -> if List.isEmpty xs then Error "FPL fixtures array is empty" else Ok xs)

/// Join unplayed `/fpl/fixtures` onto ESPN `TableRow` names via `Bootstrap` + `clubOfAbbrev`,
/// refusing if any fixture club fails to resolve.
let remainingForTable (rows: Forecast.TableRow list) (b: Bootstrap) (raw: RawFixture list) : Result<SeasonForecast.Fixture list, string> =
    let rec mapRows acc (rs: Forecast.TableRow list) =
        match rs with
        | [] -> Ok acc
        | r :: rest ->
            match clubOfAbbrev b r.Abbrev with
            | Error why -> Error why
            | Ok club -> mapRows (Map.add club.Id r.Team acc) rest
    match mapRows Map.empty rows with
    | Error why -> Error why
    | Ok byId ->
        let unplayed = raw |> List.filter (fun f -> not f.Finished)
        let rec join acc (fs: RawFixture list) =
            match fs with
            | [] -> Ok(List.rev acc)
            | f :: rest ->
                match Map.tryFind f.TeamH byId, Map.tryFind f.TeamA byId with
                | Some h, Some a -> join ({ SeasonForecast.Home = h; SeasonForecast.Away = a } :: acc) rest
                | None, _ -> Error(sprintf "FPL fixture home club id %d is not in the standings table" f.TeamH)
                | _, None -> Error(sprintf "FPL fixture away club id %d is not in the standings table" f.TeamA)
        join [] unplayed
