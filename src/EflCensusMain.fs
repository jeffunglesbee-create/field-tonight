module EflCensusMain

open System
open Fable.Core
open Thoth.Json
open Desk

// The join census's entry point, run under node from the Fable output (CC-CMD-2026-12-01-efl-streaming-listings, plan step 3):
//
//     node build/EflCensusMain.js --captures <dir of capture JSON> --slates <dir of context-YYYY-MM-DD.json> --out <file>
//
// `.github/workflows/efl-listings-join-census.yml` supplies the two directories (the laboratory's `data/efl-listings/` and the relay's `/context/date/<day>` for every day the listings can
// name, fetched on a runner because the authoring sandbox cannot reach *.workers.dev). The logic is `EflCensus.fs`; this file only reads, prints and writes.
//
// Exit status, and why it is not a count compared against a threshold: 1 when any listing NEEDS ACTION (`EflCensus.needsAction`: a day, an orientation or a name that disagrees), when a slate
// file could not be read, when a capture could not be read, or when there is nothing to look at (no EFL game on the slate, or no listing): a census that could not look must not read as a
// census that found nothing. 0 otherwise. Listings that are not EFL fixtures (a Concacaf programme) and fixtures the relay does not hold are counted and named, and are not failures.

[<Import("readFileSync", "node:fs")>]
let private readFileSync (path: string, encoding: string) : string = jsNative

[<Import("writeFileSync", "node:fs")>]
let private writeFileSync (path: string, data: string) : unit = jsNative

[<Import("readdirSync", "node:fs")>]
let private readdirSync (path: string) : string[] = jsNative

[<Emit("process.argv.slice(2)")>]
let private argv () : string[] = jsNative

[<Emit("new Date().toISOString()")>]
let private nowIso () : string = jsNative

// `process.exitCode`, not `process.exit()`: see VerifyMain.fs (a pipe drops the tail of stdout otherwise).
[<Emit("process.exitCode = $0")>]
let private exit (code: int) : unit = jsNative

let private flag (name: string) : string option =
    let a = argv ()
    match Array.tryFindIndex ((=) name) a with
    | Some i when i + 1 < a.Length -> Some a.[i + 1]
    | _ -> None

let private jsonFiles (dir: string) (keep: string -> bool) : string list =
    readdirSync dir |> Array.filter (fun f -> f.EndsWith ".json" && keep f) |> Array.sort |> List.ofArray

let private encodeEntry (e: EflCensus.Entry) : JsonValue =
    Encode.object
        [ "home", Encode.string e.Listing.Home
          "away", Encode.string e.Listing.Away
          "day", Encode.string (FieldDay.iso e.Listing.Day)
          "channel", Encode.string e.Listing.Channel
          "verdict", Encode.string (EflCensus.label e.Outcome)
          "detail", Encode.string (EflCensus.describe e.Outcome)
          "needsAction", Encode.bool (EflCensus.needsAction e.Outcome) ]

let private run () : int =
    match flag "--captures", flag "--slates", flag "--out" with
    | Some capDir, Some slateDir, Some outFile ->
        let problems = ResizeArray<string>()

        // the captures: each is read AT the instant it was taken, so the 48-hour freshness gate (a property of the page, not of the census) cannot empty an old one
        let captures =
            jsonFiles capDir (fun f -> f <> "latest.json")
            |> List.map (fun f ->
                let json = readFileSync (capDir + "/" + f, "utf8")
                let at =
                    Decode.fromString (Decode.field "capturedAt" Decode.string) json
                    |> Result.bind (fun s ->
                        match DateTimeOffset.TryParse s with
                        | true, t -> Ok t
                        | _ -> Error(sprintf "capturedAt %s is not a time" s))
                match at with
                | Ok t -> f, EflListings.decode t json
                | Error why ->
                    problems.Add(sprintf "capture %s: %s" f why)
                    f, [])

        // the Roku and Pluto rows with both teams, and how many of them the decoder leaves out for not being a match slot (a highlight show): the same functions `decode` uses, so the exclusion is counted where it is applied
        let slotRows =
            jsonFiles capDir (fun f -> f <> "latest.json")
            |> List.map (fun f -> f, EflListings.slotCounts (readFileSync (capDir + "/" + f, "utf8")))
        let teamedRows = slotRows |> List.sumBy (fun (_, (t, _)) -> t)
        let leftOutRows = slotRows |> List.sumBy (fun (_, (_, l)) -> l)

        // the slates: one file per day the relay was asked for. A file that does not decode is a missing denominator, not an empty day.
        let slates =
            jsonFiles slateDir (fun f -> f.StartsWith "context-")
            |> List.map (fun f ->
                let day = f.Replace("context-", "").Replace(".json", "")
                match Desk.decodePayload (readFileSync (slateDir + "/" + f, "utf8")) with
                | Ok p -> day, p.Regular @ p.Postseason
                | Error why ->
                    problems.Add(sprintf "slate %s: %s" f why)
                    day, [])

        let games = slates |> List.collect snd
        let eflGames = games |> List.filter (fun g -> EflListings.appliesTo g.Sport)
        let allListings = captures |> List.collect snd
        let entries = EflCensus.census games allListings
        if List.isEmpty eflGames then problems.Add "the slate holds no EFL game: nothing to join against"
        if List.isEmpty entries then problems.Add "the captures hold no listing: nothing to join"

        printfn "COVERAGE (Rule 91)"
        printfn "  captures read: %d (%s)" captures.Length (captures |> List.map fst |> String.concat ", ")
        for f, ls in captures do
            printfn "    %-24s %3d listings%s" f ls.Length (if List.isEmpty ls then "   <- decoded to NOTHING" else "")
        printfn "  Roku and Pluto rows with both teams: %d across the captures (a row repeated in several captures counts in each); %d left out as not a match slot (under %.0f minutes: a highlight show)" teamedRows leftOutRows EflListings.MIN_MATCH_MINUTES
        printfn "  slate days: %d (%s), %d games, %d EFL" slates.Length (slates |> List.map fst |> String.concat ", ") games.Length eflGames.Length
        for day, gs in slates do
            printfn "    %s %4d games %4d EFL" day gs.Length (gs |> List.filter (fun g -> EflListings.appliesTo g.Sport) |> List.length)
        printfn "  listings: %d distinct (%d across all captures)" entries.Length allListings.Length
        printfn ""
        printfn "JOINED, per outlet"
        for ch, counts in EflCensus.tally entries do
            let total = counts |> List.sumBy snd
            let joined = counts |> List.find (fun (l, _) -> l = "joined") |> snd
            printfn "  %-12s joined %d of %d   %s" ch joined total (counts |> List.filter (fun (l, n) -> l <> "joined" && n > 0) |> List.map (fun (l, n) -> sprintf "%s %d" l n) |> String.concat ", ")
        let notJoined = entries |> List.filter (fun e -> match e.Outcome with EflCensus.Joined _ -> false | _ -> true)
        let actionable = notJoined |> List.filter (fun e -> EflCensus.needsAction e.Outcome)
        printfn ""
        printfn "NEEDS ACTION: %d" actionable.Length
        for e in actionable do
            printfn "  %s v %s, %s, %s: %s" e.Listing.Home e.Listing.Away (FieldDay.iso e.Listing.Day) e.Listing.Channel (EflCensus.describe e.Outcome)
        printfn "NOT JOINED, NO ACTION: %d (not EFL fixtures, fixtures the relay does not hold, and days the slate does not reach)" (notJoined.Length - actionable.Length)
        // the competitions the guides name that are not EFL competitions: labelled, not skipped, and listed with their counts so a spelling of an EFL competition that is not in the registry is visible here
        let otherCompetitions =
            entries
            |> List.choose (fun e -> match e.Outcome with EflCensus.OtherCompetition c -> Some c | _ -> None)
            |> List.countBy id
            |> List.sortBy (fun (c, n) -> -n, c)
        printfn ""
        printfn "OTHER COMPETITIONS (labelled, not skipped; %d listings, %d names; the EFL spellings known are %s)" (otherCompetitions |> List.sumBy snd) otherCompetitions.Length (String.concat ", " EflListings.EFL_COMPETITIONS)
        for c, n in otherCompetitions do
            printfn "  %3d  %s" n c
        // the clubs by name, apart from the days (informational: the exit status is the per-listing census above)
        let clubs = EflCensus.clubs games allListings
        printfn ""
        printfn "CLUB NAMES (informational, not a gate)"
        printfn "  the slate's EFL games name %d clubs; Paramount+ and CBSSN listings name %d" clubs.Relay.Length clubs.Listed.Length
        printfn "  listed and on no EFL game of the slate: %d%s" clubs.NotOnRelay.Length (if List.isEmpty clubs.NotOnRelay then "" else "  (" + String.concat ", " clubs.NotOnRelay + ")")
        printfn "  on the slate and named by no listing in these captures: %d (their spelling in a listing is UNMEASURED)" clubs.NeverListed.Length
        for p in problems do
            printfn "PROBLEM: %s" p

        let doc =
            Encode.object
                [ "generatedAt", Encode.string (nowIso ())
                  "coverage",
                  Encode.object
                      [ "captures", Encode.list (captures |> List.map (fun (f, ls) -> Encode.object [ "file", Encode.string f; "listings", Encode.int ls.Length ]))
                        "slateDays", Encode.list (slates |> List.map (fun (d, gs) -> Encode.object [ "day", Encode.string d; "games", Encode.int gs.Length; "efl", Encode.int (gs |> List.filter (fun g -> EflListings.appliesTo g.Sport) |> List.length) ]))
                        "teamedRows", Encode.int teamedRows
                        "leftOutNotAMatchSlot", Encode.int leftOutRows
                        "minMatchMinutes", Encode.float EflListings.MIN_MATCH_MINUTES
                        "distinctListings", Encode.int entries.Length
                        "listingsAcrossCaptures", Encode.int allListings.Length ]
                  "tally", Encode.object [ for ch, counts in EflCensus.tally entries -> ch, Encode.object [ for l, n in counts -> l, Encode.int n ] ]
                  "clubs",
                  Encode.object
                      [ "relay", Encode.list [ for c in clubs.Relay -> Encode.string c ]
                        "listed", Encode.list [ for c in clubs.Listed -> Encode.string c ]
                        "notOnRelay", Encode.list [ for c in clubs.NotOnRelay -> Encode.string c ]
                        "neverListed", Encode.list [ for c in clubs.NeverListed -> Encode.string c ] ]
                  "otherCompetitions", Encode.list [ for c, n in otherCompetitions -> Encode.object [ "competition", Encode.string c; "listings", Encode.int n ] ]
                  "needsAction", Encode.int actionable.Length
                  "notJoined", Encode.list (notJoined |> List.map encodeEntry)
                  "problems", Encode.list [ for p in problems -> Encode.string p ] ]
        writeFileSync (outFile, Encode.toString 1 doc + "\n")
        if actionable.IsEmpty && problems.Count = 0 then 0 else 1
    | _ ->
        printfn "usage: node build/EflCensusMain.js --captures <dir> --slates <dir> --out <file>"
        2

let private code = run ()

exit code
