module Shield

// THE SPOILER SHIELD (owner 2026-11-30, CC-CMD 3f). One switch for the whole page: with it ON, scores and post-game text are hidden everywhere, while One to Watch and
// where to watch stay visible (so a tape-delay viewer can still choose a game blind). It defaults OFF and is remembered, because a reload during a tape-delay watch
// must not spoil the score. Pure: the key, what a stored value means, what the switch says.

/// The `localStorage` key. Read by `Program.fs` at start and written on every toggle (inside try/catch: private browsing must not break the page).
let [<Literal>] STORAGE_KEY = "field-tonight-shield"

/// What a stored value means: only the exact word "on" is on. Anything else, including a missing value, a typo or another site's leftovers, is OFF: the shield is
/// something the viewer turns on, never something a guess turns on for them (or off, since a stored "on" is exact).
let parseStored (raw: string) : bool = raw = "on"

let encode (on: bool) : string = if on then "on" else "off"

/// The masthead button's words.
let buttonText (on: bool) : string = if on then "Shield: ON" else "Shield: Off"

/// The ribbon shown while it is on: says what is hidden and what is not.
let ribbonText : string = "Spoiler Shield is on: scores, post-game debriefs and drama traces are hidden. One to Watch and where to watch stay visible."
