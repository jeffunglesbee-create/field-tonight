module EflCensus

open System
open Desk

// THE JOIN CENSUS (CC-CMD-2026-12-01-efl-streaming-listings, plan step 3). Every listing the captured EFL listings hold, against the relay's own slate: did it join a game, and if not, why?
//
// It asks PRODUCTION code the question and keeps no second copy of the rule. A listing "joins" a game exactly when `EflListings.channelsFor` (the function the page applies) returns an outlet
// for that game from an overlay of that one listing, so the census cannot agree with itself and disagree with the page. The only thing added here is the NAMING of a miss, in the order that
// says what to do about it. What it never does: guess an alias (it names the unknown club and stops), count a fixture twice (the same fixture in eight captures is one listing), or call a
// measurement a pass without its denominator (the caller prints the slate days and the capture list beside the result, Rule 91).

/// What became of one listing against the relay's slate.
type Outcome =
    /// An EFL game on the slate, the same two clubs (by `canonicalClub`) within a day either side. The sport is the game's.
    | Joined of Sport
    /// The same fixture within a day, but the game is in a sport the overlay does not apply to (a Serie A or Concacaf programme on Roku): correctly left alone.
    | OtherSport of Sport
    /// The slate reaches the listing's day, holds no game of these two clubs on it, and holds one on other days (ISO, sorted): a date that disagrees.
    | DayOutside of string list
    /// The same two clubs within a day, the other way round: home and away disagree between the listing and the relay.
    | Swapped
    /// One club is a name an EFL game on the slate holds (after `canonicalClub`), the other is not. The unknown name is where an alias is missing, or a club the slate does not carry.
    | OneNameUnknown of string
    /// The slate holds no EFL game within a day of the listing's day (a day past the ones the relay has seeded, or a day nobody fetched): the listing cannot be judged, and is not a miss.
    | NoSlateForDay
    /// Both clubs are on the EFL slate, in no game together: the relay does not hold this fixture (or it is another competition).
    | BothKnownNotPaired
    /// Neither club is on the EFL slate: not an EFL fixture (a women's international on Roku), or two unmatched names. The census cannot tell which, and does not pretend to.
    | NeitherKnown
    /// The same two clubs, the same way round, played on a day the slate holds (a final score) BEFORE the listing's day: the listing is a repeat airing of a game already played, not a date that disagrees
    /// (owner, 2026-12-17: Walsall v Crawley Town was played on 2026-12-05 only; the Paramount+ listing of 2026-12-15 is a repeat). The day it was played, ISO.
    | RepeatAiring of string
    /// The guide names a competition that is not an EFL competition (`EflListings.EFL_COMPETITIONS`) and the listing joins no EFL game: labelled by that competition, not skipped (owner, 2026-12-17: Everton v Arsenal on
    /// Roku is "Barclays WSL"). The competition as the guide spells it.
    | OtherCompetition of string

/// The verdicts a person can act on: a day, an orientation or a name that disagrees. The rest are listings that are not EFL fixtures, or fixtures the relay does not hold.
let needsAction (o: Outcome) : bool =
    match o with
    | DayOutside _ | Swapped | OneNameUnknown _ -> true
    | Joined _ | OtherSport _ | NoSlateForDay | BothKnownNotPaired | NeitherKnown | RepeatAiring _ | OtherCompetition _ -> false

/// A short stable word per verdict, for the tally and the JSON.
let label (o: Outcome) : string =
    match o with
    | Joined _ -> "joined"
    | OtherSport _ -> "other-sport"
    | DayOutside _ -> "day-outside"
    | Swapped -> "swapped"
    | NoSlateForDay -> "no-slate-for-day"
    | OneNameUnknown _ -> "one-name-unknown"
    | BothKnownNotPaired -> "both-known-not-paired"
    | NeitherKnown -> "neither-known"
    | RepeatAiring _ -> "repeat-airing"
    | OtherCompetition _ -> "other-competition"

/// The miss, named.
let describe (o: Outcome) : string =
    match o with
    | Joined s -> sprintf "joined an EFL game (%s)" (sportMeta s).Label
    | OtherSport s -> sprintf "the same fixture is a %s game: not an EFL fixture, left alone" (sportMeta s).Label
    | DayOutside days -> sprintf "the same two clubs are on the slate, on %s only (outside the day either side)" (String.concat ", " days)
    | Swapped -> "the same two clubs are on the slate the other way round"
    | NoSlateForDay -> "the slate holds no EFL game within a day of it: not judged"
    | OneNameUnknown name -> sprintf "name not in the alias table, or not on the slate: %s" name
    | BothKnownNotPaired -> "both clubs are on the EFL slate, in no game together"
    | NeitherKnown -> "neither club is on the EFL slate"
    | RepeatAiring played -> sprintf "the same fixture was played on %s (a final score on the slate): a repeat airing, not a date that disagrees" played
    | OtherCompetition c -> sprintf "the guide names the competition \"%s\", which is not an EFL competition: labelled, not skipped" c

let private dayOf (g: Game) : string option =
    g.StartTime |> Option.map FieldDay.at |> Option.orElse g.Day |> Option.map FieldDay.iso

/// The listing's fate against every game the relay served (all days, all sports). `channelsFor` is the page's own join; a game is also tried AS an EFL game, so a Serie A row with the same
/// clubs is recognised for what it is, and with the home and away of the listing exchanged.
let classify (games: Game list) (l: EflListings.Listing) : Outcome =
    let efl = games |> List.filter (fun g -> EflListings.appliesTo g.Sport)
    let joins (listing: EflListings.Listing) (g: Game) = not (List.isEmpty (EflListings.channelsFor [ listing ] g))
    let asEfl (g: Game) = { g with Sport = Sport.EFLChampionship }
    match efl |> List.tryFind (joins l) with
    | Some g -> Joined g.Sport
    | None ->
        match games |> List.tryFind (fun g -> joins l (asEfl g)) with
        | Some g -> OtherSport g.Sport
        | None ->
          match l.Competition with
          | Some c when not (List.contains c EflListings.EFL_COMPETITIONS) -> OtherCompetition c
          | _ ->
            let samePair = efl |> List.filter (fun g -> EflListings.canonicalClub g.Home = l.Home && EflListings.canonicalClub g.Away = l.Away)
            // The slate must REACH the listing's day before a different date means anything. The same two clubs on the slate on another day is a reschedule only if the slate holds games
            // that day and not this one; past the slate's reach it is a rematch (Walsall v Crawley Town: the league game on Dec 5, and Paramount+ listing another on Dec 15).
            let reaches = efl |> List.exists (fun g -> joins { l with Home = EflListings.canonicalClub g.Home; Away = EflListings.canonicalClub g.Away } g)
            if not reaches then
                NoSlateForDay
            elif not (List.isEmpty samePair) then
                let listed = FieldDay.iso l.Day
                let played = samePair |> List.filter (fun g -> g.HomeScore.IsSome && g.AwayScore.IsSome) |> List.choose dayOf |> List.filter (fun d -> d < listed) |> List.sort
                match played with
                | first :: _ -> RepeatAiring first
                | [] -> DayOutside(samePair |> List.choose dayOf |> List.distinct |> List.sort)
            elif efl |> List.exists (joins { l with Home = l.Away; Away = l.Home }) then
                Swapped
            else
                let known = efl |> List.collect (fun g -> [ EflListings.canonicalClub g.Home; EflListings.canonicalClub g.Away ]) |> Set.ofList
                match Set.contains l.Home known, Set.contains l.Away known with
                | true, true -> BothKnownNotPaired
                | true, false -> OneNameUnknown l.Away
                | false, true -> OneNameUnknown l.Home
                | false, false -> NeitherKnown

/// One fixture on one outlet, and what became of it.
type Entry =
    { Listing: EflListings.Listing
      Outcome: Outcome }

/// Every DISTINCT listing (the same fixture, day and outlet in eight captures is one), classified. Order: as first seen.
let census (games: Game list) (listings: EflListings.Listing list) : Entry list =
    listings |> List.distinct |> List.map (fun l -> { Listing = l; Outcome = classify games l })

/// The tally per outlet: (outlet, [verdict label, count]) with every verdict present, zeros included, so a missing row cannot read as zero.
let tally (entries: Entry list) : (string * (string * int) list) list =
    let labels = [ "joined"; "other-sport"; "day-outside"; "swapped"; "no-slate-for-day"; "one-name-unknown"; "both-known-not-paired"; "neither-known"; "repeat-airing"; "other-competition" ]
    entries
    |> List.map (fun e -> e.Listing.Channel)
    |> List.distinct
    |> List.sort
    |> List.map (fun ch ->
        let mine = entries |> List.filter (fun e -> e.Listing.Channel = ch)
        ch, labels |> List.map (fun lb -> lb, mine |> List.filter (fun e -> label e.Outcome = lb) |> List.length))

/// The clubs, by name, apart from the days: the join above can only judge a listing whose day the slate reaches (the relay seeds EFL games a few days ahead), but a club's NAME is judged
/// without a day. All four lists are canonical names (`EflListings.canonicalClub`), sorted.
type Clubs =
    { /// every club in an EFL game on the slate
      Relay: string list
      /// every club a Paramount+ or CBSSN listing names. Those two outlets list EFL fixtures only; Golazo's Roku and Pluto guides carry every sport, and are left out so a Serie A club is not "not on the relay".
      Listed: string list
      /// listed and in no EFL game on the slate: an alias missing, or a club the slate's days do not carry
      NotOnRelay: string list
      /// on the slate and named by no listing in these captures: its spelling in a listing is UNMEASURED, and no claim is made about it
      NeverListed: string list }

let clubs (games: Game list) (listings: EflListings.Listing list) : Clubs =
    let relay =
        games
        |> List.filter (fun g -> EflListings.appliesTo g.Sport)
        |> List.collect (fun g -> [ EflListings.canonicalClub g.Home; EflListings.canonicalClub g.Away ])
        |> List.distinct
        |> List.sort
    let listed =
        listings
        |> List.filter (fun l -> l.Channel = EflListings.PARAMOUNT || l.Channel = EflListings.CBSSN)
        |> List.collect (fun l -> [ l.Home; l.Away ])
        |> List.distinct
        |> List.sort
    { Relay = relay
      Listed = listed
      NotOnRelay = listed |> List.filter (fun c -> not (List.contains c relay))
      NeverListed = relay |> List.filter (fun c -> not (List.contains c listed)) }
