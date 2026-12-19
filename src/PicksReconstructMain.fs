module PicksReconstructMain

open System
open Fable.Core
open Desk

// The reconstruction's entry point, run under node from the Fable output:
//
//     node build/PicksReconstructMain.js --day <YYYY-MM-DD> --context <relay /context/date body> [--pick <relay /analytics/newspaper body>] [--fill <file>] [--method v3] --out <file>
//
// `--method v3` writes the pre-slate-v3 record (v1's computation over the archive after the relay's streams backfill; it takes no --fill).
// `--fill` is a JSON object of game id -> "national" | "regional" (the derived MLB verdicts; `PicksReconstruct.reconstructFilled`, method pre-slate-v2). Without it the record is v1.
//
// `scripts/picks-reconstruct.mjs` fetches the two bodies on a runner (the authoring sandbox cannot reach *.workers.dev) and calls this. The logic is `PicksReconstruct.fs`.
// FIRST WRITE WINS: if `--out` already exists it is left exactly as it is (exit 0, said aloud), because the owner's order is that a reconstruction overwrites nothing.

[<Import("readFileSync", "node:fs")>]
let private readFileSync (path: string, encoding: string) : string = jsNative

[<Import("writeFileSync", "node:fs")>]
let private writeFileSync (path: string, data: string) : unit = jsNative

[<Import("existsSync", "node:fs")>]
let private existsSync (path: string) : bool = jsNative

[<Import("mkdirSync", "node:fs")>]
let private mkdirSync (path: string, options: obj) : unit = jsNative

[<Emit("process.argv.slice(2)")>]
let private argv () : string[] = jsNative

[<Emit("new Date().toISOString()")>]
let private nowIso () : string = jsNative

[<Import("dirname", "node:path")>]
let private dirname (p: string) : string = jsNative

[<Emit("process.exitCode = $0")>]
let private exit (code: int) : unit = jsNative

let private flag (name: string) : string option =
    let a = argv ()
    match Array.tryFindIndex ((=) name) a with
    | Some i when i + 1 < a.Length -> Some a.[i + 1]
    | _ -> None

let private run () : int =
    match flag "--day", flag "--context", flag "--out" with
    | Some day, Some contextFile, Some outFile ->
        if existsSync outFile then
            printfn "EXISTS: %s is kept exactly as it is (first write wins; nothing overwritten)" outFile
            0
        else
            match Desk.decodePayload (readFileSync (contextFile, "utf8")) with
            | Error why ->
                printfn "FAIL: the relay's /context/date/%s did not decode: %s" day why
                1
            | Ok payload ->
                let games = payload.Regular @ payload.Postseason
                let seriesEntries = match payload.Series with Present rows -> List.length rows | Absent | EmptyOrFailed -> 0
                let fieldId, fieldNote =
                    match flag "--pick" with
                    | None -> None, "no pick file was given"
                    | Some f ->
                        match Pick.resolveFetchOutcome (Ok(readFileSync (f, "utf8"))) with
                        | Pick.Picked board -> Some board.Leader.GameId, "Field's Pick as the relay stored it for the day"
                        | Pick.Passed _ -> None, "Field's Pick passed that day"
                        | Pick.NoPickSection -> None, "the relay holds no pick section for the day"
                        | Pick.PickUnavailable why -> None, "the pick could not be read: " + why
                // before the day's first window (7:30 am ET at the earliest): 10:00 UTC is 5:00 or 6:00 ET
                let asOf = DateTimeOffset.Parse(day + "T10:00:00Z")
                let fillResult =
                    match flag "--fill" with
                    | None -> Ok None
                    | Some f ->
                        match Thoth.Json.Decode.fromString (Thoth.Json.Decode.dict Thoth.Json.Decode.string) (readFileSync (f, "utf8")) with
                        | Error why -> Error("the fill file did not decode: " + why)
                        | Ok d ->
                            let bad = d |> Map.toList |> List.filter (fun (_, v) -> v <> PicksReconstruct.FILL_NATIONAL && v <> PicksReconstruct.FILL_REGIONAL)
                            if List.isEmpty bad then Ok(Some(d |> Map.toList |> Map.ofList))
                            else Error(sprintf "the fill names %d verdict(s) that are neither national nor regional" (List.length bad))
                match fillResult, flag "--method" with
                | Error why, _ ->
                    printfn "FAIL: %s" why
                    1
                | Ok(Some _), Some "v3" ->
                    printfn "FAIL: --method v3 takes no --fill (the archive carries the broadcasts itself)"
                    1
                | Ok _, Some m when m <> "v3" ->
                    printfn "FAIL: --method %s is not a method this entry point writes (v3, or none for v1 and v2)" m
                    1
                | Ok fill, method ->
                    let json =
                        match fill, method with
                        | None, Some _ -> PicksReconstruct.reconstructV3 day asOf (nowIso ()) fieldId fieldNote seriesEntries games
                        | None, None -> PicksReconstruct.reconstruct day asOf (nowIso ()) fieldId fieldNote seriesEntries games
                        | Some m, _ -> PicksReconstruct.reconstructFilled m day asOf (nowIso ()) fieldId fieldNote seriesEntries games
                    mkdirSync (dirname outFile, {| recursive = true |})
                    writeFileSync (outFile, Thoth.Json.Encode.toString 1 json + "\n")
                    printfn "RECONSTRUCTED %s: %d games, field %s; written to %s" day (List.length games) (match fieldId with Some id -> id | None -> "none") outFile
                    0
    | _ ->
        printfn "usage: node build/PicksReconstructMain.js --day <YYYY-MM-DD> --context <file> [--pick <file>] --out <file>"
        2

let private code = run ()

exit code
