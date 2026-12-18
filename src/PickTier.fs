module PickTier

// Which pick tier a game is on (owner, 2026-12-18: "The chip should state which pick tier a game is on"). Three tiers in the owner's order (2026-12-17): Field's Pick, then Scout's Pick, then
// Deep Cuts, and a game in a higher tier is not in a lower one, so a game has at most ONE tier. `assign` enforces that even if its inputs disagree: the higher tier wins.

type PickTier =
    | FieldPick
    | ScoutPick
    /// the Deep Cuts window it is the choice of, as the page labels it ("2pm")
    | DeepCut of windowLabel: string

/// The words on the chip.
let label (t: PickTier) : string =
    match t with
    | FieldPick -> "Field's Pick"
    | ScoutPick -> "Scout's Pick"
    | DeepCut w -> "Deep Cut · " + w

/// A short stable word per tier, for the data attribute.
let key (t: PickTier) : string =
    match t with
    | FieldPick -> "field"
    | ScoutPick -> "scout"
    | DeepCut _ -> "deep"

/// A Deep Cuts window's id ("w1400") as its label ("2pm"); an id this build does not know stays as it is.
let windowLabel (windowId: string) : string =
    DeepCuts.windowsFor true |> List.tryFind (fun w -> w.Id = windowId) |> Option.map (fun w -> w.Label) |> Option.defaultValue windowId

/// The tiers the page is showing now (set by `Program.fs` whenever they change; read by the Dossier when it opens). Empty until a day's picks are known.
let mutable current : Map<string, PickTier> = Map.empty

/// Game id to tier. `deep` is (window label, game id). A game named by two tiers has the higher one.
let assign (fieldId: string option) (scoutId: string option) (deep: (string * string) list) : Map<string, PickTier> =
    let m = deep |> List.fold (fun m (w, id) -> Map.add id (DeepCut w) m) Map.empty
    let m = match scoutId with Some id -> Map.add id ScoutPick m | None -> m
    match fieldId with
    | Some id -> Map.add id FieldPick m
    | None -> m
