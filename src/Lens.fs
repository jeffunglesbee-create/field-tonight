module Lens

// THE FOUR LENSES (owner ruling 2026-11-30: the 4-lens workspace supersedes the 2026-11-27 "one page, no tab strip" ruling; CC-CMD 3a, 3f).
// A lens is a view of the same page, not another page: every section stays in the DOM (renderers keep writing into it, `render-check` can still
// read it) and the ones outside the current lens are hidden by a class. This module is the ONE place that says which section belongs to which
// lens, what the URL and the keyboard mean, and when a key must be left alone, all pure so the suite can prove them.

type Lens =
    | Board
    | Edition
    | PickemIntel
    | Watch

/// In the order of the masthead and of the 1-4 keys.
let all = [ Board; Edition; PickemIntel; Watch ]

/// The value `?lens=` carries.
let key (l: Lens) =
    match l with
    | Board -> "board"
    | Edition -> "edition"
    | PickemIntel -> "pickem"
    | Watch -> "watch"

let label (l: Lens) =
    match l with
    | Board -> "Tonight's Board"
    | Edition -> "The Edition"
    | PickemIntel -> "Pick'em & Intel"
    | Watch -> "Watch Free & TV"

/// "1" for the board ... "4" for Watch Free & TV.
let shortcut (l: Lens) = all |> List.findIndex ((=) l) |> (+) 1 |> string

let ofKey (raw: string) : Lens option = all |> List.tryFind (fun l -> key l = raw)

/// `?lens=`: an explicit, valid value wins; anything else (absent, empty, a typo) is the board. A live game NEVER changes it (owner 2026-11-30): the ticker above every lens says what is live.
let ofQuery (raw: string option) : Lens = raw |> Option.bind ofKey |> Option.defaultValue Board

/// The section ids each lens shows. Ids that exist in `site/index.html`; a section in no lens would be invisible, which `lensOfSection` makes checkable.
let sections (l: Lens) : string list =
    match l with
    | Board -> [ "panel-attention"; "my-slate"; "panel-draw"; "panel-scoreboard" ]
    | Edition -> [ "panel-edition"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-desk-note"; "panel-briefs"; "panel-debriefs" ]
    | PickemIntel -> [ "panel-pickem"; "panel-tables"; "panel-stats"; "panel-weather" ]
    | Watch -> [ "panel-watch-free" ]

let allSectionIds : string list = all |> List.collect sections

let lensOfSection (id: string) : Lens option = all |> List.tryFind (fun l -> sections l |> List.contains id)

/// What a key press means. A digit switches lens ONLY when nothing else owns the key: not while typing in a field, not with a modifier held (Cmd-1 and Ctrl-1 are
/// the browser's tab keys), and not while the game drawer is open (it has its own keys).
let shortcutLens (pressed: string) (inField: bool) (modifier: bool) (drawerOpen: bool) : Lens option =
    if inField || modifier || drawerOpen then None
    else all |> List.tryFind (fun l -> shortcut l = pressed)
