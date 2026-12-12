module VendorTree

open Thoth.Json

// docs/CC-CMD-2026-12-12-vendor-ratings-all-fields-display.md: the vendor's whole rating rows, as the relay forwards them.
//
// WHAT THIS READS. Since 2026-12-12 the relay forwards, per side, the vendor's ENTIRE rating rows rather than four numbers: `side.cbbd.adjusted` (college basketball) and `side.cfbd.ratings.{elo, srs, sp, fpi,
// core, wepa}` (college football), each row AS SENT less the identity the join used (field-relay-nba CONTRACTS.md, "The vendor's values"). The owner's order was "show as much as possible as cleanly as
// possible", and the vendor adds keys without telling anyone, so these rows are NOT mapped onto a record of named fields: that would show only the fields someone had listed when the code was written, and
// would decode the vendor's next key into nothing. They are walked: every leaf of the row, by its path from the row's root, in the order the relay sent it.
//
// THE KINDS. The relay's `plainRow` (field-relay-nba `src/cbbd.js`) admits null, boolean, finite number, string and object, to depth 6, and refuses an array itself. Those five are the five `Leaf` and `Tree`
// cases; a value of any other kind is an ERROR that names where it was, never a leaf quietly dropped (a missing leaf is a field the owner asked for and did not get).
//
// WHAT IT DECIDES, all in pure code the Suite exercises: `decode` (the walk), `text` (how a leaf is PRINTED: display only, the value is the vendor's, as sent) and `words` (how a key is read aloud). Nothing here
// computes, ranks, compares or orders a vendor number (ADR-002): a leaf is printed, never combined with another.

/// One value of a vendor row, as sent.
type Leaf =
    | Number of float
    | Text of string
    | Flag of bool
    /// The vendor sent null for this value.
    | NotSent

/// A vendor row's values by path from the row's root (`["defense"; "havoc"; "db"]`), in the order they were sent. Never holds a branch: an empty object contributes nothing.
type Leaves = (string list * Leaf) list

type private Tree =
    | Value of Leaf
    | Branch of (string * Tree) list

let rec private tree: Decoder<Tree> =
    fun path token ->
        Decode.oneOf
            [ Decode.float |> Decode.map (Number >> Value)
              Decode.string |> Decode.map (Text >> Value)
              Decode.bool |> Decode.map (Flag >> Value)
              Decode.nil (Value NotSent)
              Decode.keyValuePairs tree |> Decode.map Branch ]
            path
            token

let rec private flatten (prefix: string list) (t: Tree) : Leaves =
    match t with
    | Value leaf -> [ prefix, leaf ]
    | Branch members -> members |> List.collect (fun (key, inner) -> flatten (prefix @ [ key ]) inner)

/// A vendor row: an OBJECT (a number, a string or an array in its place is an error), walked to its leaves.
let decode: Decoder<Leaves> =
    Decode.keyValuePairs tree |> Decode.map (fun members -> flatten [] (Branch members))

/// A number as the Dossier prints a vendor value it holds no format for: at most three decimals, trailing zeros dropped (`14` stays `14`, `0.4210` is `0.421`), and never `-0`. Display only: the value is the
/// vendor's, as sent; the page states no unit and no direction because the vendor's definitions are not this page's to give.
let number (n: float) : string =
    let fixedThree = n.ToString("F3")
    let trimmed = if fixedThree.Contains "." then fixedThree.TrimEnd('0').TrimEnd('.') else fixedThree
    if trimmed = "-0" then "0" else trimmed

/// A leaf as the Dossier prints it. `NotSent` is the vendor's null: the side has the row, and the vendor sent nothing for this value.
let text (leaf: Leaf) : string =
    match leaf with
    | Number n -> number n
    | Text s -> s
    | Flag true -> "true"
    | Flag false -> "false"
    | NotSent -> "not sent"

/// A vendor key read as words (`frontSeven` as `front seven`, `successRateAllowed` as `success rate allowed`), for a row's label. The exact path stays on the row (`data-path`) and in its tooltip, so no key is
/// ever only a paraphrase.
let words (key: string) : string =
    let sb = System.Text.StringBuilder()
    for i in 0 .. key.Length - 1 do
        let c = key.[i]
        if i > 0 && System.Char.IsUpper c && not (System.Char.IsUpper key.[i - 1]) then sb.Append(' ') |> ignore
        sb.Append(System.Char.ToLowerInvariant c) |> ignore
    sb.ToString()

/// A path as the vendor spells it, joined with dots (`defense.havoc.db`).
let pathText (path: string list) : string = String.concat "." path
