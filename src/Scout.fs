module Scout

open System
open Desk

// Scout's Pick — the OTHER pick, and the opposite of Field's Pick.
//
// Worth stating plainly, because the two are easy to conflate and they
// disagree by design:
//
//   FIELD'S PICK   ranks the slate and rewards "national broadcast" as a
//                  positive reason. It is the marquee game.
//   SCOUT'S PICK   DISQUALIFIES national games. Its stated purpose is "the one
//                  game tonight you'd never find on your own, but definitely
//                  should watch." It is the hidden one.
//
// A UI that shows both must say which is which, or it is presenting two
// contradictory recommendations as if they were one opinion.
//
// Source: FIELD — Scout's Pick Architecture (June 10 2026). Five gates:
//
//   Gate 0  isNationalGame AND NOT WC          -> disqualify
//   Gate A  hasSeriesContext                   -> qualify
//   Gate B  hasMilestone (BDL within 5%)       -> qualify
//   Gate C  hasStatAnomaly (deviation >= 0.25) -> qualify      REPLACED 2026-11-30 by a matchup clash (`Clash.fs`)
//   Gate D  hasWCStakes (MD2/MD3 pAdv variance)-> qualify      REPLACED 2026-11-30 by tournament stakes (`gateTournamentStakes`)
//
// ---------------------------------------------------------------------------
// WHAT THIS PAYLOAD CAN ACTUALLY ANSWER
// ---------------------------------------------------------------------------
//
// Audited against both committed captures rather than assumed. A game carries:
// id, sport, league, date, home, away, scores, venue, streams, note, tags,
// crew, local_note, odds, drama, espn_event_id, went_to_ot, finalized_at,
// start_time.
//
//   Gate 0  ANSWERABLE, differently — see `Broadcast` below.
//   Gate A  ANSWERABLE from league/series.
//   Gate B  NOT ANSWERABLE — no milestone or player data in this payload.
//   Gate C  ANSWERABLE since 2026-11-30, from two relay feeds (NBA ESPN standings, NHL team summary) read once per slate; see `Clash.fs`. The NFL (2026-12-04) reads nflverse EPA and ESPN standings.
//   Gate D  ANSWERABLE since 2026-11-30 for tournament competitions from `Game.Sport`; the NBA Cup needs `note`, which is not served yet.
//   Gate E  ANSWERABLE — added 2026-11-15, not in the architecture doc: a
//           coin-flip market, from the moneylines (see `gateCoinFlip`).
//
// Two of the architecture's five gates. That is the finding, not a limitation to
// work around, and it is the reason for the shape below. Gate E is a sixth, on
// data the payload does carry.
//
// ---------------------------------------------------------------------------
// WHY "CANNOT TELL" IS A CASE
// ---------------------------------------------------------------------------
//
// In production each gate is a JS boolean, so a gate whose input is missing
// returns false — indistinguishable from a gate that looked and said no. The
// architecture doc records that exact failure as the reason for the June 10
// rebuild:
//
//   "Gate 0 killed all WC games — every WC game has nationalBundle set ...
//    because there's no local alternative, not because it's mainstream."
//
// The gate did not misjudge the games. It answered a question it could not
// answer, and `false` had no way to say so. `GateAnswer` gives it one.
type GateAnswer =
    | Qualifies of because: string
    | DoesNotQualify of because: string
    /// The payload does not carry what this gate needs. Names the field, so a
    /// reader learns what would have to arrive for the answer to change.
    | Unanswerable of missing: string

type Gate = { Name: string; Answer: GateAnswer }

// ---------------------------------------------------------------------------
// Gate 0 — broadcast
// ---------------------------------------------------------------------------

/// Whether the viewer already has an easy way to watch.
///
/// Production reads `nationalBundle`. This payload has `streams` instead — a
/// comma-separated outlet list like "MLB.TV, BravesVision, YES". Different
/// field, so this is not a port of Gate 0; it is the same editorial question
/// asked of the data that exists.
///
/// And it is arguably the better question. Gate 0's recorded bug was that
/// `nationalBundle` was set on World Cup games "because there's no local
/// alternative, not because it's mainstream" — the flag conflated two things.
/// `streams` lets the presence of a local alternative be read directly rather
/// than inferred from a flag that meant something else.
type Broadcast =
    /// A recognised national outlet and nothing local alongside it. This is the
    /// disqualifying case: everyone can already find it.
    | NationalOnly of outlet: string
    /// At least one regional or team-owned outlet is listed.
    | LocalAvailable
    /// Every listed outlet is a streaming service with no traditional television channel behind it (Paramount+, CBS Sports Golazo). OWNER RULING 2026-12-01: those are NOT national
    /// ("yes they are streaming but only streaming, not on any traditional television channel as national implies"). A game that is only there is not "already easy to find".
    | StreamingOnly of outlets: string
    /// Outlets listed, none recognised either way. NOT treated as local — that
    /// assumption is the Gate 0 bug in the other direction.
    | UnrecognisedOutlets of raw: string
    | NoBroadcastListed

/// Named, not pattern-matched on substrings.
///
/// FIELD Rule 50 (SPORT-DISPLAY-A) prohibits `sportName.includes(...)` checks
/// for exactly this reason, and the same argument applies to broadcasters. The
/// registry is explicit so an unmodelled outlet becomes visible rather than
/// silently bucketed.
///
/// Strings are matched exactly, as the relay serves them. "FOX" was here and
/// the 2026-11-14 slate served "Fox" on three CFB games, so both are listed.
///
/// The 2026-11-15 additions are the owner's classification (approved with the
/// pasted proposal of that date): Fox, CBS, CW, NBA TV, NHL Net, ESPNU, CBSSN
/// and USA Net are national. "Disney+" is classified here, not by the owner: it
/// appears only as a simulcast beside ESPN or ABC ("ESPN, Disney+"), and as a
/// local outlet it would have qualified a national ESPN game.
let private nationalOutlets =
    [ "ESPN"; "ESPN2"; "ABC"; "FOX"; "FS1"; "TBS"; "TNT"; "NBC"; "Peacock"
      "Apple TV+"; "Netflix"; "MLB Network"; "Prime Video"; "truTV"
      "Fox"; "CBS"; "CW"; "NBA TV"; "NHL Net"; "ESPNU"; "CBSSN"; "CBS Sports Network"; "USA Net"; "Disney+"
      // 2026-11-17, owner's "Full scope". Verified that day: NBCSN, NBCUniversal's
      // national cable channel relaunched November 2025, carrying Monday NBA games;
      // "Apple TV", the 2025 rename of Apple TV+, where MLS moved (exact match, as
      // "Fox" above); Fandango, the free national stream of the Bundesliga under
      // Versant's USA Sports deal. The rest classified by name and precedent.
      "NBCSN"; "Apple TV"; "Fandango"; "ESPN Deportes"; "beIn Sports"
      "Universo"; "Tele"; "CNBC"; "E!"; "SYFY"; "FOX Deportes"; "NFL Net"; "Hulu" ]

/// Team-owned, regional, or streaming-only. "MLB.TV" is deliberately here: it is
/// a league-wide out-of-market product, not a national broadcast, and treating
/// it as national would disqualify nearly every game.
///
/// The 2026-11-15 owner ruling puts the conference networks (BTN, SEC Network,
/// ACC Network) and the streaming-only services (ESPN+, MW+, DAZN regional
/// feeds, Prime Video's local feed) on this side: a game only there is one a
/// viewer would not find on their own. The rest of that day's additions are
/// regional networks, local stations and team feeds, each served verbatim on the 2026-11-14 slate (data/streams-2026-11-14.json).
let private localOutlets =
    [ "MLB.TV"; "YES"; "NESN"; "MASN"; "SNY"; "MSG"; "CHSN"; "BravesVision"
      "CLEGuardians.TV"; "Marquee"; "SportsNet"; "Bally"; "FanDuel Sports"
      // conference networks and streaming-only (owner ruling)
      "BTN"; "SEC Network"; "ACC Network"; "ESPN+"; "MW+"
      "DAZN (YES)"; "DAZN MEM"; "DAZN MIN"; "Prime Video (Local)"
      // regional networks, local stations and team feeds, as served on 11-14
      "Altitude 2 Sports"; "MNMT"; "MSGB"; "MSGSN"; "NBC Sports Phil"; "NBC Sports BA"
      "GCSEN"; "DSN"; "The Spot - MTN"; "Scripps Sports"
      "KFAA-TV"; "KTVD-TV (My20)"; "KCOP"; "KONG"; "Utah 16"
      "Pelicans.com"; "MavsTV"; "CARNHL"; "MINNHL"; "CBJNHL"; "Blues App"; "BN+"; "Mammoth+"; "ABTV"
      // 2026-11-17, owner's "Full scope". Verified that day: DAZN is the exclusive
      // local broadcaster of the Cavaliers, Pacers and Spurs (as of the Grizzlies and
      // Timberwolves above); KUNP 16 and BlazerVision are the Trail Blazers' local
      // station and team stream; Suns Live and Arizona's Family (KTVK 3TV, and CBS5)
      // are the Suns' team stream and local partner.
      "DAZN CLE"; "DAZN IND"; "DAZN SAS"; "KUNP 16"; "BlazerVision"
      "Suns Live"; "Arizona's Family 3TV"; "Arizona's Family CBS5"
      // League-wide out-of-market, like MLB.TV above, by the owner's ruling.
      "NBA League Pass"
      // Team feeds, regional networks and local stations, classified by name.
      "MyMi"; "Bucks App"; "KJZZ-TV"; "Jazz+"; "Spectrum Sports Net"; "Spectrum Sports Net +"
      "KSBI"; "Thunder App"; "ClipperVision"; "Altitude Sports"; "MSG2"; "NBC Sports Phil +"
      "CHSN+"; "KHN"; "Fox 11 Plus"; "ALT2/KTVD"; "KTLA"; "KTTV"; "KSTP"; "KING 5"
      "KDFW 4"; "KDFI"; "WWHO"; "KUSA-TV (9NEWS)"
      // 2026-11-28, probed on /context/date/2026-11-28: Monumental Sports Network 2,
      // the Wizards/Capitals overflow RSN (served alongside MNMT on Capitals @ Blues
      // "ESPN+, MNMT, MNMT2, Blues App, BN+" and solo on Magic @ Wizards "MNMT2").
      "MNMT2" ]

let private splitOutlets (raw: string) =
    raw.Split(',') |> Array.map (fun s -> s.Trim()) |> Array.filter (fun s -> s <> "") |> List.ofArray

/// ESPN's national package, by the owner's ruling of 2026-11-17: "ESPN+ national when
/// only with Disney+ and Hulu". ESPN+ is on the local side (the 2026-11-15 ruling), but
/// ESPN's national NHL games stream on ESPN+, Disney+ and Hulu together (the Ducks'
/// 2026-27 national schedule names exactly that trio), and the archive serves them as
/// "Disney+, ESPN+, Hulu": 15 games from 2026-08-01 to 2026-11-17, and no other shape
/// with ESPN+ beside either. So when every listed outlet is one of the three and ESPN+
/// is there with at least one of the others, the game is national-only. ESPN+ alone, or
/// beside any team or regional outlet, stays local.
let private espnNationalPackage = [ "ESPN+"; "Disney+"; "Hulu" ]

let private isEspnNationalPackage (outlets: string list) =
    outlets |> List.contains "ESPN+"
    && List.length outlets > 1
    && outlets |> List.forall (fun o -> espnNationalPackage |> List.contains o)

/// Streaming services with no traditional television channel behind them. OWNER RULING 2026-12-01: not national. They take no part in the national/local question: beside a national
/// channel ("CBSSN, Paramount+") the game is still national-only on that channel; beside a regional outlet it is still local; alone, it is `StreamingOnly`. (Before the ruling
/// "Paramount+" sat in `nationalOutlets` by name and precedent, which disqualified every game on it; the UEFA competitions and Serie A among them.)
let private streamingOnlyOutlets = [ "Paramount+"; "Golazo"; "CBS Sports Golazo" ]

/// OWNER RULING 2026-12-01, section 5 of `docs/CC-CMD-2026-12-01-efl-streaming-listings.md` (commit fa740b1, 23:19Z; it answers the conflict the first version of this list
/// recorded, and it came 3.5 hours AFTER the interim ruling above, 2af52b9, 19:51Z, which it extends rather than undoes): the classification depends on the SPORT.
///   - the US major pro leagues (NFL, NBA, WNBA, MLB, NHL): the exclusive streaming packages (Prime Video, Netflix, Peacock, Paramount+, Apple TV+ / Apple TV, Max, and the ESPN+ +
///     Disney+ + Hulu trio) are NATIONAL. Paramount+ is therefore national here, not streaming-only.
///   - all soccer (`IsSoccer`): the streaming-only outlets (Paramount+, Peacock, Golazo, ESPN+, Fandango, Apple TV, beIn Sports) are DISCOVERABLE: they take no part in the national/local
///     question, as Paramount+ and Golazo already did. A linear national network beside one still wins.
///   - any other sport: NOT RULED ON, so nothing changes (Paramount+ and Golazo streaming-only by the interim ruling; the rest as classified before).
type private SportClass =
    | UsMajorPro
    | Soccer
    | NotRuledOn

let private sportClass (sport: Sport) : SportClass =
    match sport with
    | Sport.NFL | Sport.NBA | Sport.WNBA | Sport.MLB | Sport.NHL -> UsMajorPro
    | _ when (sportMeta sport).IsSoccer -> Soccer
    | _ -> NotRuledOn

/// Named by section 5 and not already in `nationalOutlets`: Paramount+ (national in the US pro leagues) and Max. The rest of its list is there already.
let private usProStreamingNational = [ "Paramount+"; "Max" ]

/// Named by section 5 for soccer. Peacock, Apple TV, Apple TV+, Fandango and beIn Sports are in `nationalOutlets` for every other sport, and ESPN+ is in `localOutlets`: in soccer the streaming-only check runs FIRST, so they never reach either list.
let private soccerStreamingOnly = [ "Peacock"; "Apple TV"; "Apple TV+"; "Fandango"; "beIn Sports"; "ESPN+" ]

let private streamingOnlyFor (sport: Sport) : string list =
    match sportClass sport with
    | Soccer -> streamingOnlyOutlets @ soccerStreamingOnly
    | UsMajorPro -> streamingOnlyOutlets |> List.filter (fun o -> o <> "Paramount+")
    | NotRuledOn -> streamingOnlyOutlets

let private nationalFor (sport: Sport) : string list =
    match sportClass sport with
    | UsMajorPro -> nationalOutlets @ usProStreamingNational
    | _ -> nationalOutlets

let broadcastOf (sport: Sport) (streams: string option) : Broadcast =
    let streamingOnly, national = streamingOnlyFor sport, nationalFor sport
    match streams |> Option.map splitOutlets with
    | None | Some [] -> NoBroadcastListed
    | Some outlets when isEspnNationalPackage outlets -> NationalOnly "ESPN+"
    | Some outlets ->
        let isStreaming o = streamingOnly |> List.exists (fun s -> s = o)
        match outlets |> List.filter (fun o -> not (isStreaming o)) with
        | [] -> StreamingOnly(String.concat ", " outlets)
        | others ->
            let isNational o = national |> List.exists (fun n -> n = o)
            let isLocal o = localOutlets |> List.exists (fun l -> l = o)
            if others |> List.exists isLocal then LocalAvailable
            else
                match others |> List.tryFind isNational with
                | Some national -> NationalOnly national
                | None -> UnrecognisedOutlets(String.concat ", " others)

/// Outlets this registry does not know, so the sentinel can name them.
let unmodelledOutlets (streams: string option) =
    match streams |> Option.map splitOutlets with
    | None -> []
    | Some outlets ->
        outlets
        |> List.filter (fun o ->
            not (nationalOutlets |> List.exists ((=) o))
            && not (localOutlets |> List.exists ((=) o))
            && not (streamingOnlyOutlets |> List.exists ((=) o))
            && not (usProStreamingNational |> List.exists ((=) o)))

let gateBroadcast (sport: Sport) (streams: string option) : Gate =
    { Name = "Gate 0 — already easy to find"
      Answer =
        match broadcastOf sport streams with
        | NationalOnly outlet -> DoesNotQualify(sprintf "national broadcast on %s, no local option listed" outlet)
        | LocalAvailable -> Qualifies "no national-only broadcast"
        | StreamingOnly outlets -> Qualifies(sprintf "streaming only (%s), on no traditional television channel" outlets)
        | NoBroadcastListed -> Unanswerable "streams (no outlets listed on this game)"
        | UnrecognisedOutlets raw -> Unanswerable(sprintf "streams (unrecognised outlets: %s)" raw) }

// ---------------------------------------------------------------------------
// Gate A — series context
// ---------------------------------------------------------------------------

/// Production tests the league string for playoff/series/final. Kept as an
/// explicit list rather than a substring scan, same reasoning as the outlets.
let private seriesLeagues = [ "playoff"; "playoffs"; "series"; "final"; "finals" ]

let gateSeries (league: string option) (seriesEntries: int) : Gate =
    { Name = "Gate A — series context"
      Answer =
        let leagueSaysSeries =
            league
            |> Option.map (fun l -> seriesLeagues |> List.exists (fun s -> l.ToLower() = s))
            |> Option.defaultValue false
        if leagueSaysSeries then Qualifies "the league string names a series"
        elif seriesEntries > 0 then Qualifies "the payload carries series standing"
        else DoesNotQualify "no series context in league or series section" }

// ---------------------------------------------------------------------------
// Gates B, C, D — not answerable here
// ---------------------------------------------------------------------------
//
// Written out rather than omitted. A gate that is missing from the list looks
// like a gate that passed; a gate that reports what it needs is a to-do with an
// address on it.

/// Gate B, answered from stats.nba.com `leagueLeaders` (see `Milestones.fs`: season totals and career totals, both scopes, the thresholds a PROPOSAL not a ruling).
/// BallDontLie, the client's old source, has answered 200-and-empty since its tier was refused, so a feed that was not read or could not be read is `Unanswerable`
/// with its reason, never a "no".
let gateMilestoneFor (feed: Milestones.Feed) (game: Game) : Gate =
    let name = "Gate B — a player near a milestone"
    if game.Sport <> Sport.NBA then
        // A defined "no", as the coin-flip band is for a three-way market: milestones are measured for NBA players only.
        { Name = name; Answer = DoesNotQualify "milestones are measured for NBA players only" }
    else
        match feed with
        | Milestones.NotRead -> { Name = name; Answer = Unanswerable "NBA milestone data (stats.nba.com via the relay; not read yet)" }
        | Milestones.Answered(season, career) ->
            let found =
                [ for part in [ season; career ] do
                    match part with
                    | Milestones.Loaded ms -> yield! Milestones.forGame ms game.Home game.Away
                    | Milestones.Failed _ -> () ]
            match Milestones.best found with
            | Some m -> { Name = name; Answer = Qualifies(Milestones.describe m) }
            | None ->
                match season, career with
                | Milestones.Loaded _, Milestones.Loaded _ ->
                    { Name = name; Answer = DoesNotQualify "no player of either team is near a season or career milestone (NBA.com)" }
                | Milestones.Failed why, _ | _, Milestones.Failed why ->
                    // One scope could not be read, so "no" cannot be said for it.
                    { Name = name; Answer = Unanswerable(sprintf "NBA milestone data (%s)" why) }

/// Gate C, a MATCHUP CLASH (owner ruling 2026-11-30; `Clash.fs` states the rule and why the old `deviation >= 0.25` could never fire). NBA, NHL and (2026-12-04) NFL, the soccer leagues and the college sports; a feed that was
/// not read or could not be read is `Unanswerable` with its reason, never a "no". The NFL reads its own feed (EPA and games played), the soccer leagues theirs (ESPN's league tables, goals per game) and the college sports theirs (ESPN's standings, points per game).
let gateClashFor (feed: Clash.Feed) (nfl: Clash.NflFeed) (soccer: Soccer.Feed) (college: College.Feed) (game: Game) : Gate =
    let name = "Gate C — a matchup clash"
    let outcome =
        match game.Sport with
        | Sport.NFL -> Clash.nflClashFor nfl game.Home game.Away
        | sport when (Soccer.leagueOf sport).IsSome -> Clash.soccerClashFor soccer game
        | sport when (College.tableKeyOf sport).IsSome -> Clash.collegeClashFor college game
        | _ -> Clash.clashFor feed game.Sport game.Home game.Away
    match outcome with
    | Clash.Clash text -> { Name = name; Answer = Qualifies text }
    | Clash.NoClash why -> { Name = name; Answer = DoesNotQualify why }
    | Clash.Cannot missing -> { Name = name; Answer = Unanswerable missing }

/// Gate D, TOURNAMENT STAKES (owner ruling 2026-11-30; replaces the World Cup-only gate, which would have stayed `Unanswerable` until 2030).
/// Two kinds of game qualify. A STANDALONE tournament competition is known from `Game.Sport` alone (no new feed). An IN-LEAGUE tournament (the NBA Cup) is known only from
/// the game's `Note`: with a tournament marker it qualifies; with no note it is `Unanswerable` and never a "no", because `/context/date` does not yet populate `note`
/// (a field-relay-nba change). The match is EXHAUSTIVE over `Sport`, so a sport added later does not compile until someone decides what it is.
let private tournamentMarkers = [ "NBA Cup" ]

let gateTournamentStakes (game: Game) : Gate =
    let name = "Gate D — tournament stakes"
    let competition = (sportMeta game.Sport).Label
    let markerIn (note: string) = tournamentMarkers |> List.tryFind (fun m -> note.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0)
    let embedded (why: string) =
        match game.Note with
        | Some note ->
            match markerIn note with
            | Some marker -> { Name = name; Answer = Qualifies(sprintf "a %s game (%s)" marker note) }
            | None -> { Name = name; Answer = DoesNotQualify "the game's note names no tournament" }
        | None -> { Name = name; Answer = Unanswerable(sprintf "the game's note (not served on /context/date yet; %s)" why) }
    match game.Sport with
    | Sport.FACup | Sport.EFLCup | Sport.EFLTrophy | Sport.FIFAWorldCup
    | Sport.UEFAChampionsLeague | Sport.UEFAChampionsLeagueQualifying
    | Sport.UEFAEuropaLeague | Sport.UEFAEuropaLeagueQualifying
    | Sport.UEFAEuropaConferenceLeague | Sport.UEFAEuropaConferenceLeagueQualifying ->
        { Name = name; Answer = Qualifies(sprintf "a tournament competition match (%s)" competition) }
    | Sport.NBA -> embedded "the NBA Cup is played inside the league season"
    | Sport.CFB -> embedded "playoff and bowl stages are played inside the college season"
    // College basketball: the early-season events (the SEC/ACC challenge, the multi-team tournaments) and the NCAA tournament are played inside the season, and the relay writes no note for a CBB row (it serves one for the NBA only), so the gate cannot answer.
    | Sport.CBB -> embedded "early-season events and the NCAA tournament are played inside the college season"
    | Sport.AFL | Sport.AFLW | Sport.MLB | Sport.MLS | Sport.WNBA | Sport.NFL | Sport.CFL
    | Sport.LaLiga | Sport.Bundesliga | Sport.EPL | Sport.Ligue1 | Sport.SerieA | Sport.EFLChampionship | Sport.EFLLeagueOne | Sport.EFLLeagueTwo | Sport.NHL | Sport.IPL | Sport.UFL ->
        { Name = name; Answer = DoesNotQualify(sprintf "a regular-season league fixture (%s)" competition) }
    | Sport.Golf | Sport.PGATour ->
        { Name = name; Answer = Unanswerable "a tournament classification for individual-event sports (none ruled)" }
    | Sport.Unrecognised raw -> { Name = name; Answer = Unanswerable(sprintf "a classification for the sport \"%s\" (not modelled)" raw) }

// ---------------------------------------------------------------------------
// Gate E — coin-flip market, answerable from the payload
// ---------------------------------------------------------------------------
//
// Not one of the June 10 architecture's five. Added 2026-11-15 on the owner's
// approval of the win-probability input, because /context/date does carry what
// it needs: the moneylines, which `Desk.winProbability` de-vigs into a market
// probability in the shape its market has (closing preferred over opening).
//
// The question: did the market, before the game, have it level? A game nobody
// can call is one a scout would point at. Single dimension, boolean, no sum and
// no score, so it qualifies the way the other gates do (see `verdictOf`).
//
// The band is 47% to 53% on the de-vigged home probability, inclusive. The
// owner's proposal named that band and, separately, "H(p) >= 0.99"; those
// disagree (an entropy of 0.99 bits is roughly 44% to 56%), so the explicit
// percentages are used and the entropy is not.

let private COIN_FLIP_LOW = 0.47
let private COIN_FLIP_HIGH = 0.53

/// Both sides' probabilities as whole percentages, named and in the sport's own
/// matchup order, so the reason cannot transpose them.
let private levelText (game: Game) (home: float) (away: float) =
    let side name (p: float) = sprintf "%s %.0f%%" name (p * 100.0)
    match presentByMatchup game.Sport (side game.Home home) (side game.Away away) with
    | Contest(first, second) -> sprintf "%s, %s" first second
    | Event _ -> sprintf "%s, %s" (side game.Home home) (side game.Away away)

let gateCoinFlip (game: Game) : Gate =
    { Name = "Gate E — coin-flip market"
      Answer =
        match winProbability game with
        | TwoWayWP market ->
            let home = float (Market.twoWayHome market)
            let away = float (Market.twoWayAway market)
            if home >= COIN_FLIP_LOW && home <= COIN_FLIP_HIGH then
                Qualifies(sprintf "the market had it level before the game (%s)" (levelText game home away))
            else
                DoesNotQualify(sprintf "the market had a favourite (%s)" (levelText game home away))
        // OWNER 2026-12-01 ("approved"): a three-way market is read with the draw ASIDE, by renormalising the two sides' prices (home / (home + away)) into the same band. It answers
        // "could the market split the sides?", which is the question the two-way gate asks; the draw price stays on the card. Before this, every soccer league game was a defined "no".
        | ThreeWayWP market ->
            let home = float (Market.threeWayHome market)
            let away = float (Market.threeWayAway market)
            let draw = float (Market.threeWayDraw market)
            let share = home / (home + away)
            let text = sprintf "%s; draw %.0f%%" (levelText game home away) (draw * 100.0)
            if share >= COIN_FLIP_LOW && share <= COIN_FLIP_HIGH then
                Qualifies(sprintf "the market could not split the sides before the game, the draw aside (%s)" text)
            else
                DoesNotQualify(sprintf "the market had a favourite, the draw aside (%s)" text)
        | ThreeWayDrawMissing -> Unanswerable "the draw price (a three-way market served without it)"
        | NoWinProbability -> Unanswerable "a moneyline for both sides (none served on this game)" }

// ---------------------------------------------------------------------------
// The verdict
// ---------------------------------------------------------------------------

/// Four outcomes, because "no" and "cannot tell" are different answers.
///
/// M2 / ADR-002 note: qualification stays boolean over independent dimensions.
/// Nothing here sums the gates or compares them to a threshold — a game
/// qualifies because one gate said yes, exactly as the architecture doc
/// requires. There is no Scout equivalent of `SealedRank` because there is no
/// Scout score in this payload to seal.
type ScoutVerdict =
    | Disqualified of by: string
    | Qualifying of on: Gate list
    | NotQualifying of asked: Gate list
    /// Nothing qualified, but some gates could not be asked. This is the case
    /// production cannot express, and on this payload it is the common one.
    /// Carries how many gates were asked, so the summary counts rather than
    /// hard-coding a total that changes when a gate is added.
    | Indeterminate of unanswered: Gate list * asked: int
    /// Another gate qualifies it, but Gate 0 cannot tell whether it is national, so it
    /// may not be chosen (owner's ruling, 2026-11-17: "Block picks when broadcast is
    /// cannot tell"). Kept apart from `Indeterminate`, which means nothing qualified.
    | BroadcastUnknown of qualifying: Gate list * missing: string

let verdictOf (gates: Gate list) : ScoutVerdict =
    // Gate 0 is a veto and is checked first, matching the architecture doc's
    // ordering: a national game is out regardless of what else it has.
    let vetoed =
        gates
        |> List.tryPick (fun g ->
            match g.Name, g.Answer with
            | name, DoesNotQualify because when name.StartsWith "Gate 0" -> Some because
            | _ -> None)
    match vetoed with
    | Some because -> Disqualified because
    | None ->
        let qualifying =
            gates |> List.filter (fun g ->
                match g.Answer with
                | Qualifies _ -> not (g.Name.StartsWith "Gate 0")
                | _ -> false)
        // Gate 0 unanswered is no veto, and it is no pass either. Measured 2026-11-16:
        // Rockets @ Heat was Deep Cuts' 7:30pm pick on the coin-flip gate with no outlet
        // listed at all, and its US channel could not be found. A game whose broadcast
        // cannot be told is held back, by the owner's ruling of 2026-11-17.
        let broadcastUnknown =
            gates |> List.tryPick (fun g ->
                match g.Answer with
                | Unanswerable missing when g.Name.StartsWith "Gate 0" -> Some missing
                | _ -> None)
        if not qualifying.IsEmpty then
            match broadcastUnknown with
            | Some missing -> BroadcastUnknown(qualifying, missing)
            | None -> Qualifying qualifying
        else
            let unanswered =
                gates |> List.filter (fun g ->
                    match g.Answer with
                    | Unanswerable _ -> true
                    | Qualifies _ | DoesNotQualify _ -> false)
            if unanswered.IsEmpty then NotQualifying gates else Indeterminate(unanswered, List.length gates)

/// The feeds Scout's gates read besides the game itself, each `NotRead` until the page has asked. One record, so a gate that needs a feed does not add a parameter to every
/// function between the page and the gate (Gate B did that once; Gate C would have done it again).
type Feeds =
    { Milestones: Milestones.Feed
      Clash: Clash.Feed
      /// The NFL's EPA table and games played, for Gate C.
      NflClash: Clash.NflFeed
      /// The soccer leagues' tables as typed rows, for Gate C (goals per game).
      Soccer: Soccer.Feed
      /// The college football and basketball tables as typed rows, for Gate C (points per game).
      College: College.Feed
      /// The English league tables (the zones the feed states), for Gate F.
      Stakes: Stakes.Feed }

/// Nothing read: what every caller that predates the feeds, and the suite, passes.
let noFeeds : Feeds = { Milestones = Milestones.NotRead; Clash = Clash.NotRead; NflClash = Clash.NflNotRead; Soccer = Soccer.NotRead; College = College.NotRead; Stakes = Stakes.NotRead }

/// Gate F: TABLE STAKES. A club within six points of a line the league table states (owner ruling 2026-12-01; the module `Stakes` has the rule and its reasons). A sport it does not read is
/// a defined no, a table not read is `Unanswerable` (never a no).
let gateTableStakesFor (feed: Stakes.Feed) (game: Game) : Gate =
    { Name = "Gate F — table stakes"
      Answer =
        match Stakes.stakesFor feed game.Sport game.Home game.Away with
        | Stakes.Stakes(text, _) -> Qualifies text
        | Stakes.NoStakes why -> DoesNotQualify why
        | Stakes.Cannot missing -> Unanswerable missing }

let private stakesDistance (feeds: Feeds) (game: Game) : float option =
    match Stakes.stakesFor feeds.Stakes game.Sport game.Home game.Away with
    | Stakes.Stakes(_, d) -> Some(float d)
    | _ -> None

/// Every gate for one game, in the architecture doc's order, with the feeds read so far.
let gatesWith (feeds: Feeds) (game: Game) (seriesEntries: int) : Gate list =
    [ gateBroadcast game.Sport game.Streams
      gateSeries (Some game.League) seriesEntries
      gateMilestoneFor feeds.Milestones game
      gateClashFor feeds.Clash feeds.NflClash feeds.Soccer feeds.College game
      gateTournamentStakes game
      gateTableStakesFor feeds.Stakes game
      gateCoinFlip game ]

/// With no feed read.
let gatesFor (game: Game) (seriesEntries: int) : Gate list = gatesWith noFeeds game seriesEntries

let scoutVerdictWith (feeds: Feeds) (game: Game) (seriesEntries: int) = verdictOf (gatesWith feeds game seriesEntries)
let scoutVerdict (game: Game) (seriesEntries: int) = scoutVerdictWith noFeeds game seriesEntries

// ---------------------------------------------------------------------------
// Choosing among qualifiers
// ---------------------------------------------------------------------------
//
// The owner's ruling, 2026-11-15: nothing arbitrary, nothing invented.
// Production orders qualifiers by `_rankSignal`, a weighted sum (stat anomaly
// 100+, milestone 60/80, series 40, WC MD3 35, MD2 20) used for sort order
// only. Its weights are numbers someone chose, and Gate E has none, so it is
// not ported. Instead, two comparisons, each of something that already exists:
//
//   1. GATE PRECEDENCE. The game whose best qualifying gate comes first in
//      `gatesFor`, which is the architecture doc's order (A, B, C, D) with E
//      after it. So a series game ranks ahead of a coin-flip one. No sum: only
//      the single best gate is compared.
//   2. NEAREST TO EVEN, between games whose best gate is the coin-flip market:
//      the smaller distance of the de-vigged home probability from 50%. One
//      market quantity, not a score.
//
// What is still level after both is NOT broken by slate order, which is the
// arbitrary choice this replaces. It is reported: `Level` holds every game
// tied with the choice, and the panel names them. The first real slate it ran
// on has one: Ducks v Islanders at -108/-112 and Blues v Panthers at -112/-108
// are mirror lines, the same distance from even.

/// Float rounding only, the same tolerance `Market` uses for a probability set.
let private EVEN_EPS = 1e-9

/// Position of a gate in the documented order, read from `gatesFor` itself so
/// the order has one definition.
let private precedenceOf (order: Gate list) (gate: Gate) =
    order |> List.findIndex (fun g -> g.Name = gate.Name)

/// Distance from even for a game whose market is two-way; None otherwise.
let private distanceFromEven (game: Game) =
    match winProbability game with
    | TwoWayWP market -> Some(abs (float (Market.twoWayHome market) - 0.5))
    | ThreeWayWP market ->
        let home = float (Market.threeWayHome market)
        let away = float (Market.threeWayAway market)
        Some(abs (home / (home + away) - 0.5))
    | ThreeWayDrawMissing | NoWinProbability -> None

type ScoutChoice =
    { Choice: Game
      Gates: Gate list
      /// Every other qualifier the two comparisons could not separate from the
      /// choice. Empty when the choice stands alone.
      Level: Game list
      /// Which comparison decided it, in words.
      Basis: string
      /// Qualifiers left out because they have finished. Counted so the panel
      /// can say the pick has moved on, rather than hiding that it did.
      Finished: int }

/// What the chooser found. Three outcomes, because "nothing qualified" and
/// "everything that qualified is over" are different nights.
type ScoutOutcome =
    | Chosen of ScoutChoice
    /// Games qualified, and every one of them has finished.
    | AllFinished of qualified: int
    | NoneQualify
    /// Nothing could be chosen, and this many games that a gate qualifies were held back
    /// only because their broadcast cannot be told (the 2026-11-17 ruling).
    | AllHeldOnBroadcast of held: int

/// Chooses among the slate's qualifiers that have not finished, at `now`.
///
/// Finished games drop out (owner's ruling 2026-11-15, option B): the pick is
/// the best game still to watch, so it rolls forward through the day as games
/// end. A game under way stays in: it can still be watched. One pick at a time;
/// a pick per daypart is filed separately (docs/CC-CMD-2026-11-15-scout-daypart-picks.md).
///
/// `excluded` is the ids of games a HIGHER tier has already taken (owner, 2026-12-17: the order is Field's Pick, then Scout's Pick, then Deep Cuts, and a game in a higher tier cannot be in a lower one).
/// An excluded game is not a candidate at all: it is not counted as finished or as held either, so the outcome describes the slate that is left.
let chooseScoutExcludingAtWith (excluded: Set<string>) (feeds: Feeds) (now: DateTimeOffset) (games: Game list) (seriesEntries: int) : ScoutOutcome =
    let games = games |> List.filter (fun g -> not (Set.contains g.Id excluded))
    let isFinished (g: Game) =
        match gameStateAt now g with
        | Final _ -> true
        | Scheduled | InProgress _ -> false
    let allQualifiers =
        games
        |> List.choose (fun g ->
            match scoutVerdictWith feeds g seriesEntries with
            | Qualifying gates ->
                let order = gatesWith feeds g seriesEntries
                let best = gates |> List.map (precedenceOf order) |> List.min
                let bestName = (List.item best order).Name
                let distance =
                    if bestName = (gateCoinFlip g).Name then distanceFromEven g
                    elif bestName = (gateTableStakesFor feeds.Stakes g).Name then stakesDistance feeds g
                    else None
                Some(g, gates, best, distance)
            | Disqualified _ | NotQualifying _ | Indeterminate _ | BroadcastUnknown _ -> None)
    let qualifiers = allQualifiers |> List.filter (fun (g, _, _, _) -> not (isFinished g))
    let finished = List.length allQualifiers - List.length qualifiers
    let held =
        games
        |> List.filter (fun g ->
            not (isFinished g)
            && (match scoutVerdictWith feeds g seriesEntries with
                | BroadcastUnknown _ -> true
                | Qualifying _ | Disqualified _ | NotQualifying _ | Indeterminate _ -> false))
        |> List.length
    match qualifiers with
    | [] ->
        if held > 0 then AllHeldOnBroadcast held
        elif finished > 0 then AllFinished finished
        else NoneQualify
    | _ ->
        let topGate = qualifiers |> List.map (fun (_, _, best, _) -> best) |> List.min
        let atTop = qualifiers |> List.filter (fun (_, _, best, _) -> best = topGate)
        let nearest =
            atTop |> List.choose (fun (_, _, _, d) -> d) |> function [] -> None | ds -> Some(List.min ds)
        let finalists =
            match nearest with
            | Some d -> atTop |> List.filter (fun (_, _, _, dist) -> match dist with Some x -> abs (x - d) <= EVEN_EPS | None -> false)
            | None -> atTop
        let (choice, gates, _, _) = List.head finalists
        let basis =
            match List.length qualifiers, List.length atTop, nearest with
            | 1, _, _ -> if finished > 0 then "the only unfinished game that qualifies" else "the only game that qualifies"
            | _, 1, _ -> "its qualifying gate comes first in the documented order"
            | _, _, Some _ ->
                let topName = (gatesWith feeds choice seriesEntries |> List.item topGate).Name
                if topName = (gateTableStakesFor feeds.Stakes choice).Name then "the club nearest a line in the table"
                else "the coin-flip market nearest to even"
            | _, _, None -> "its qualifying gate comes first in the documented order"
        Chosen
            { Choice = choice
              Gates = gates
              Level = finalists |> List.tail |> List.map (fun (g, _, _, _) -> g)
              Basis = basis
              Finished = finished }

/// No tier above: the outcome the page had before the order was ruled. Existing callers and tests keep this meaning.
let chooseScoutAtWith (feeds: Feeds) (now: DateTimeOffset) (games: Game list) (seriesEntries: int) : ScoutOutcome =
    chooseScoutExcludingAtWith Set.empty feeds now games seriesEntries

/// At the wall clock, with the ids a higher tier has taken left out.
let chooseScoutExcludingWith (excluded: Set<string>) (feeds: Feeds) (games: Game list) (seriesEntries: int) : ScoutOutcome =
    chooseScoutExcludingAtWith excluded feeds DateTimeOffset.UtcNow games seriesEntries

let chooseScoutAt (now: DateTimeOffset) (games: Game list) (seriesEntries: int) : ScoutOutcome =
    chooseScoutAtWith noFeeds now games seriesEntries

/// At the wall clock. The view's entry point; tests use `chooseScoutAtWith`.
let chooseScoutWith (feeds: Feeds) (games: Game list) (seriesEntries: int) : ScoutOutcome =
    chooseScoutAtWith feeds DateTimeOffset.UtcNow games seriesEntries

let chooseScout (games: Game list) (seriesEntries: int) : ScoutOutcome =
    chooseScoutWith noFeeds games seriesEntries

/// One line naming what the verdict rests on.
let verdictSummary (verdict: ScoutVerdict) =
    match verdict with
    | Disqualified because -> sprintf "Not a Scout's Pick — %s" because
    | Qualifying gates ->
        gates
        |> List.map (fun g -> match g.Answer with
                              | Qualifies because -> because
                              | DoesNotQualify _ | Unanswerable _ -> g.Name)
        |> String.concat "; "
    | NotQualifying _ -> "No gate qualified this game"
    | BroadcastUnknown(_, missing) ->
        sprintf "Held back: its broadcast cannot be told from this payload (needs %s)" missing
    | Indeterminate(unanswered, asked) ->
        sprintf "Cannot tell from this payload — %d of %d gates have no data here" (List.length unanswered) asked
