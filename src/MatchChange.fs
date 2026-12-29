/// The join between a football match on this page and the laboratory's analyses: who the match and the sides are, what
/// happened, and where each part was read. The analysis itself is `DismissalSwing`, unchanged from field-laboratory.
module MatchChange

open Desk
open Intelligence
open DismissalSwing

/// Where the two bodies under one finding came from.
type Reads =
    { Shots: SourceRef
      Incidents: SourceRef }

let private isDismissal (cardType: string) =
    let c = cardType.ToLowerInvariant()
    c = "red" || c = "yellowred"

let private minuteOf (minute: int) (added: int option) = float minute + float (defaultArg added 0) / 100.0

/// The side each goal counted for, read off the running score so an own goal lands on the side it counted for.
/// `None` when any goal carries no score, or the score did not go up.
let private credited (incidents: SoccerMatch.Incident list) : (float * bool) list option =
    incidents
    |> List.choose (function
        | SoccerMatch.GoalEvent(m, added, _, _, _, _, home, away) -> Some(minuteOf m added, home, away)
        | _ -> None)
    |> List.fold
        (fun acc (minute, home, away) ->
            match acc, home, away with
            | Some(h0, a0, goals), Some h, Some a when h = h0 + 1 && a = a0 -> Some(h, a, (minute, true) :: goals)
            | Some(h0, a0, goals), Some h, Some a when a = a0 + 1 && h = h0 -> Some(h, a, (minute, false) :: goals)
            | _ -> None)
        (Some(0, 0, []))
    |> Option.map (fun (_, _, goals) -> List.rev goals)

/// The match as the analysis takes it, around its first red card. `None` when there was no red card; `Error` says why
/// these records cannot be tied to a match and its sides.
let private atFirstDismissal
    (g: Game)
    (shotmap: SoccerMatch.BsdShotmap)
    (incidents: SoccerMatch.Incident list)
    (reads: Reads)
    : Result<EventInput<Happening>, string> option =
    let dismissal =
        incidents
        |> List.tryPick (function
            | SoccerMatch.CardEvent(m, added, isHome, _, _, cardType, _) when isDismissal cardType ->
                Some(minuteOf m added, isHome)
            | _ -> None)

    match dismissal with
    | None -> None
    | Some(at, cardedHome) ->
        let team (name: string) (id: string option) =
            id
            |> Option.bind (fun i -> subject Team name ByProviderId { Provider = "espn"; Id = i } [])

        let thisMatch =
            match g.EspnEventId, g.BsdEventId with
            | Some espn, Some bsd when shotmap.EventId |> Option.map string = Some bsd ->
                subject
                    Match
                    (sprintf "%s v %s" g.Home g.Away)
                    (ByRule "the relay's archive row holds both ids")
                    { Provider = "espn"; Id = espn }
                    [ { Provider = "bsd"; Id = bsd } ]
            | _ -> None

        match thisMatch, team g.Home g.HomeTeamId, team g.Away g.AwayTeamId, g.Day, credited incidents with
        | Some game, Some home, Some away, Some day, Some goals ->
            let side (isHome: bool) = if isHome then home else away

            let happened (what: Happening) (minute: float) (by: Subject option) (told: SourceRef) =
                ({ Minute = minute
                   What = what
                   By = by
                   Told = told }
                : Occurrence<Happening>)

            let shots =
                shotmap.Shots
                |> List.filter (fun s -> not (SoccerMatch.isOwnGoal s) && s.Situation <> "shootout")
                |> List.map (fun s ->
                    happened Shot (minuteOf s.Minute (Some s.Added)) (Some(side s.IsHome)) reads.Shots)

            let rest =
                incidents
                |> List.choose (function
                    | SoccerMatch.SubEvent(m, added, isHome, _, _, _, _) ->
                        Some(happened Substitution (minuteOf m added) (Some(side isHome)) reads.Incidents)
                    | SoccerMatch.PeriodEvent(90, added, text, false) when text.Trim().ToLowerInvariant() = "ft" ->
                        Some(happened FullTime (minuteOf 90 added) None reads.Incidents)
                    | _ -> None)

            let scored =
                goals |> List.map (fun (minute, isHome) -> happened Goal minute (Some(side isHome)) reads.Incidents)

            let card = happened Dismissal at (Some(side cardedHome)) reads.Incidents

            Some(
                Ok
                    { Scope =
                        { About = (game, [ home; away ])
                          Measure = "share of the shots"
                          Window = WithinMatch(FieldDay.iso day) }
                      Events = card :: shots @ scored @ rest
                      Around = card
                      Span = 1000.0 }
            )
        | _ -> Some(Error "which match, sides or goals these records are about")

/// What happened to the shots around the first red card. `None` when there was no red card: there is nothing to look
/// at, which is not the same as not being able to look.
let firstDismissal
    (g: Game)
    (shotmap: SoccerMatch.BsdShotmap)
    (incidents: SoccerMatch.Incident list)
    (reads: Reads)
    : Outcome option =
    atFirstDismissal g shotmap incidents reads
    |> Option.map (function
        | Ok input -> analyse input
        | Error why -> Unavailable why)

/// The counts beside the first red card, for when nothing is read from them.
let firstDismissalCounts
    (g: Game)
    (shotmap: SoccerMatch.BsdShotmap)
    (incidents: SoccerMatch.Incident list)
    (reads: Reads)
    : Account option =
    atFirstDismissal g shotmap incidents reads
    |> Option.bind (function
        | Ok input -> account input
        | Error _ -> None)

/// The counts in words, what else was going on, and the oldest of the reads under them.
type CountsText =
    { Counts: string
      Also: string
      AsOf: string }

let countsText (a: Account) : CountsText =
    let all = [ a.Card; a.Before; a.After ] @ a.Also
    let said (facts: Datum list) = facts |> List.map (fun d -> statementOf d + ".") |> String.concat " "

    { Counts = said [ a.Card; a.Before; a.After ]
      Also = "Also going on: " + said a.Also
      AsOf = all |> List.collect sourcesOf |> List.map (fun s -> s.FetchedAt) |> List.min }

/// Said under counts that carry no reading.
let countsStanding = "Counted from the record. No effect of the red card is read from these counts."

/// What a tap on the section's first line shows: the reading's own receipt, or, where nothing is read from the counts,
/// the counts with where each was read and the bar a reading has to pass. `None` when there is nothing to show.
let receipt (day: string) (outcome: Outcome) (counts: Account option) : ArchiveBrief.ClaimReceipt option =
    match outcome, counts with
    | Found f, _ ->
        ArchiveBrief.traceableOfFinding f |> List.tryHead |> Option.map (fun clause -> clause.Receipt)
    | NotApplicable _, _
    | _, None -> None
    | _, Some a ->
        let facts = [ a.Card; a.Before; a.After ] @ a.Also

        Some
            { ClaimKind = ArchiveBrief.MeasuredClaim
              Standing = countsStanding
              MethodName = swingMethod.Name
              MethodVersion = swingMethod.Version
              Sample = a.Sample
              Window = day
              Facts = facts |> List.map (fun d -> { Statement = statementOf d; Sources = sourcesOf d })
              Alternatives = []
              AsOf = facts |> List.collect sourcesOf |> List.map (fun s -> s.FetchedAt) |> List.min
              Limits = DismissalSwing.limits }

/// How the finding may be read, in words.
let standingLine (f: Finding) : string =
    match standingOf f with
    | Counted -> "Counted from the record."
    | AlternativesRuledOut -> "A reading of the record; the other explanations are ruled out."
    | Open 1 -> "A reading of the record, not a measurement: one other explanation is still open."
    | Open n -> sprintf "A reading of the record, not a measurement: %d other explanations are still open." n

/// Why there is no finding, for the line shown in its place.
let whyNot (outcome: Outcome) : string option =
    match outcome with
    | Found _
    | NotApplicable _ -> None
    | Insufficient(have, need) ->
        Some(sprintf "too few shots on one side of the red card to compare (%d, %d needed)" have need)
    | NothingNotable why -> Some why
    | Unavailable what -> Some what
