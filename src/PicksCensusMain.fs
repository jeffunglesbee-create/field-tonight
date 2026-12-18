module PicksCensusMain

open Fable.Core
open Desk

// `node build/PicksCensusMain.js --dir <dir of context-YYYY-MM-DD.json> --out <file>`: the per-day, per-sport counts of `PicksCensus.dayCounts` for every context file in the directory (fetched on a runner by
// `scripts/picks-census.mjs`). A file that does not decode is a named PROBLEM and exits 1; nothing is guessed.

[<Import("readFileSync", "node:fs")>]
let private readFileSync (path: string, encoding: string) : string = jsNative

[<Import("writeFileSync", "node:fs")>]
let private writeFileSync (path: string, data: string) : unit = jsNative

[<Import("readdirSync", "node:fs")>]
let private readdirSync (path: string) : string[] = jsNative

[<Emit("process.argv.slice(2)")>]
let private argv () : string[] = jsNative

[<Emit("process.exitCode = $0")>]
let private exit (code: int) : unit = jsNative

let private flag (name: string) : string option =
    let a = argv ()
    match Array.tryFindIndex ((=) name) a with
    | Some i when i + 1 < a.Length -> Some a.[i + 1]
    | _ -> None

let private run () : int =
    match flag "--dir", flag "--out" with
    | Some dir, Some outFile ->
        let files = readdirSync dir |> Array.filter (fun f -> f.StartsWith "context-" && f.EndsWith ".json") |> Array.sort
        let problems = ResizeArray<string>()
        let days =
            [ for f in files do
                let day = f.Replace("context-", "").Replace(".json", "")
                match Desk.decodePayload (readFileSync (dir + "/" + f, "utf8")) with
                | Ok p ->
                    let seriesEntries = match p.Series with Present rows -> List.length rows | Absent | EmptyOrFailed -> 0
                    yield PicksCensus.dayCounts day seriesEntries (p.Regular @ p.Postseason)
                | Error why -> problems.Add(sprintf "%s: %s" f why) ]
        let doc =
            Thoth.Json.Encode.object
                [ "days", Thoth.Json.Encode.list days
                  "coverage", Thoth.Json.Encode.string (sprintf "%d of %d context files decoded" days.Length files.Length)
                  "problems", Thoth.Json.Encode.list [ for p in problems -> Thoth.Json.Encode.string p ] ]
        writeFileSync (outFile, Thoth.Json.Encode.toString 1 doc + "\n")
        printfn "census: %d of %d context files decoded; %d problem(s)" days.Length files.Length problems.Count
        for p in problems do printfn "PROBLEM: %s" p
        if problems.Count = 0 && files.Length > 0 then 0 else 1
    | _ ->
        printfn "usage: node build/PicksCensusMain.js --dir <dir> --out <file>"
        2

let private code = run ()

exit code
