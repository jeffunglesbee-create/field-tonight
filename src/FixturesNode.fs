module FixturesNode

open Fable.Core

// The node half of `Fixtures.fs` (ported from field-laboratory): reads the captures from `test/` and hands them over. The import is quarantined in this
// module so `Suite.fs` itself stays free of a node-only import. Driven by `Fixtures.paths`, so a path cannot be forgotten in two lists.

[<Import("readFileSync", "node:fs")>]
let private readFileSync (path: string, encoding: string) : string = jsNative

let loadAll () =
    for path in Fixtures.paths do
        Fixtures.load path (readFileSync ("test/" + path, "utf8"))
