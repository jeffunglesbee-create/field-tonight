module Edition

open Desk

// THE EDITION's rules (Lens 2; owner 2026-11-30, handoff 3.4, CC-CMD 3f ruling 12). Pure: which section filters exist and what each shows, how the LEAD STORY is chosen, and how the continuous
// brief reader is ordered and filtered. `EditionView.fs` draws it.
//
// THE LEAD STORY is chosen by FACTS, never by a score: a named late-game condition that is live now, then any live game, then an upcoming game, then the most recent final that has a debrief,
// each tier broken by the same three plain questions in the same order (is it free over the air, is it on a national network, when does it start). Nothing here reads a drama figure, a
// win probability or a rank: this is not a recommendation engine, and the page does not print a number that could pass for one (ADR-002).

type Filter =
    | Full
    | LeadPicks
    | DeskNightOwl
    | AllBriefs
    | Debriefs

let allFilters = [ Full; LeadPicks; DeskNightOwl; AllBriefs; Debriefs ]

let filterKey (f: Filter) =
    match f with
    | Full -> "full"
    | LeadPicks -> "lead"
    | DeskNightOwl -> "desk"
    | AllBriefs -> "briefs"
    | Debriefs -> "debriefs"

let filterLabel (f: Filter) =
    match f with
    | Full -> "Full Edition"
    | LeadPicks -> "Lead & Picks"
    | DeskNightOwl -> "Desk & Night Owl"
    | AllBriefs -> "All Game Briefs"
    | Debriefs -> "Post-Game Debriefs"

let filterOfKey (raw: string) : Filter option = allFilters |> List.tryFind (fun f -> filterKey f = raw)

/// The Edition lens's sections, in page order. `panel-edition` (the heading, the pills and the lead story) comes first; the three picks sit side by side beneath it.
let sections =
    [ "panel-edition"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-desk-note"; "panel-briefs"; "panel-debriefs" ]

/// The sections a filter shows. The heading and pills (`panel-edition`) are always there; the lead story inside it is shown by `heroShown`.
let shownSections (f: Filter) : string list =
    "panel-edition"
    :: (match f with
        | Full -> [ "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-desk-note"; "panel-briefs"; "panel-debriefs" ]
        | LeadPicks -> [ "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts" ]
        | DeskNightOwl -> [ "panel-desk-note" ]
        | AllBriefs -> [ "panel-briefs" ]
        | Debriefs -> [ "panel-debriefs" ])

let heroShown (f: Filter) : bool = f = Full || f = LeadPicks

// ── the lead story ─────────────────────────────────────────────────────

/// What the lead choice needs to know about one game: facts only.
type Candidate =
    { Game: Game
      State: GameState
      /// A named late-game condition is live (`Attention.conditionsFor` is non-empty).
      NamedCondition: bool
      FreeOta: bool
      NationalTv: bool
      /// A final game whose post-game debrief has something to show.
      HasDebrief: bool }

type Reason =
    | LiveNamedCondition
    | LiveGame
    | UpcomingGame
    | RecentFinal

/// The words under the headline: why this game leads, in plain facts.
let reasonText (r: Reason) =
    match r with
    | LiveNamedCondition -> "Live, in a named late-game state"
    | LiveGame -> "Live now"
    | UpcomingGame -> "Up next"
    | RecentFinal -> "Most recent final"

let private tierOf (c: Candidate) : (int * Reason) option =
    match c.State with
    | InProgress _ -> Some(if c.NamedCondition then (1, LiveNamedCondition) else (2, LiveGame))
    | Scheduled -> Some(3, UpcomingGame)
    | Final _ -> if c.HasDebrief then Some(4, RecentFinal) else None

/// The lead story: the best tier present, then free over the air before paid, national before local, earliest kickoff first (latest finish first for finals), then the game id so the
/// answer is the same every time for the same slate.
let chooseLead (candidates: Candidate list) : (Candidate * Reason) option =
    let start (g: Game) = g.StartTime |> Option.defaultValue System.DateTimeOffset.MaxValue
    let ranked = candidates |> List.choose (fun c -> tierOf c |> Option.map (fun (tier, reason) -> (tier, reason, c)))
    match ranked with
    | [] -> None
    | _ ->
        let best = ranked |> List.map (fun (t, _, _) -> t) |> List.min
        let inTier = ranked |> List.filter (fun (t, _, _) -> t = best)
        let ordered =
            if best < 4 then
                // live and upcoming: free over the air first, then a national network, then the earliest kickoff, then the id
                inTier |> List.sortBy (fun (_, _, c) -> (not c.FreeOta, not c.NationalTv, start c.Game, c.Game.Id))
            else
                // finals: the most recently finished first, then the latest kickoff, then the id
                inTier
                |> List.sortWith (fun (_, _, a) (_, _, b) ->
                    let byFinished = compare (defaultArg b.Game.FinalizedAt "") (defaultArg a.Game.FinalizedAt "")
                    if byFinished <> 0 then byFinished
                    else
                        let byStart = compare (b.Game.StartTime |> Option.defaultValue System.DateTimeOffset.MinValue) (a.Game.StartTime |> Option.defaultValue System.DateTimeOffset.MinValue)
                        if byStart <> 0 then byStart else compare a.Game.Id b.Game.Id)
        ordered |> List.tryHead |> Option.map (fun (_, reason, c) -> (c, reason))

// ── the lede ───────────────────────────────────────────────────────────

/// A brief's first sentence and the rest of it, so the lead story can set the first sentence as its deck and the remainder as the dispatch. The words are the brief's own; nothing is
/// written here. A sentence ends at `.`, `!` or `?` followed by a space and a capital, unless the word before it is under three letters (`St.`, `Mt.`, `Jr.`, an initial), so
/// "St. Louis" and "5.1" do not split. No ending found: the whole text is the lede and the rest is empty.
let splitLede (text: string) : string * string =
    let t = text.Trim()
    let wordBefore (i: int) =
        let mutable j = i - 1
        while j >= 0 && System.Char.IsLetter t.[j] do j <- j - 1
        i - 1 - j
    let ends (i: int) =
        (t.[i] = '.' || t.[i] = '!' || t.[i] = '?')
        && i + 2 < t.Length && t.[i + 1] = ' ' && System.Char.IsUpper t.[i + 2]
        && (t.[i] <> '.' || wordBefore i >= 3 || (i > 0 && not (System.Char.IsLetter t.[i - 1])))
    match seq { 0 .. t.Length - 1 } |> Seq.tryFind ends with
    | Some i -> (t.Substring(0, i + 1), t.Substring(i + 2).Trim())
    | None -> (t, "")

// ── the continuous reader ──────────────────────────────────────────────

/// "Live", "Upcoming" or "Final": the phase printed beside each brief.
let phaseLabel (s: GameState) =
    match s with
    | InProgress _ -> "Live"
    | Scheduled -> "Upcoming"
    | Final _ -> "Final"

type ReaderItem =
    { Game: Game
      State: GameState
      Brief: Brief }

/// The reader's order: sport groups by game count (largest first, then name: the scoreboard's own order), then kickoff, then id.
let readerOrder (items: ReaderItem list) : ReaderItem list =
    let counts = items |> List.countBy (fun i -> (sportMeta i.Game.Sport).Label) |> Map.ofList
    items
    |> List.sortBy (fun i ->
        let label = (sportMeta i.Game.Sport).Label
        (-(Map.find label counts), label, i.Game.StartTime |> Option.defaultValue System.DateTimeOffset.MaxValue, i.Game.Id))

/// The sports that have a brief, in the reader's order, for its filter pills.
let readerSports (items: ReaderItem list) : string list =
    readerOrder items |> List.map (fun i -> (sportMeta i.Game.Sport).Label) |> List.distinct

/// The reader filtered to one sport label (None is all of them).
let readerFilter (sport: string option) (items: ReaderItem list) : ReaderItem list =
    match sport with
    | None -> items
    | Some label -> items |> List.filter (fun i -> (sportMeta i.Game.Sport).Label = label)
