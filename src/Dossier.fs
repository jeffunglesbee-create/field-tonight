module Dossier

open Desk

// THE GAME DOSSIER's rules (owner 2026-11-30, handoff 3.3 and CC-CMD 3f). The slide-over that opens from a card's Inspect button, the rail's Full Dossier button, One to Watch,
// the command palette, or `?game=`. Everything here is PURE: which tabs a game has, how the Prev/Next stepper wraps, what the URL says while it is open and after it closes, and the
// ADR-002 sentence a live or upcoming game shows where a debrief would be. The DOM is `DossierView.fs`.

type Tab =
    | Overview
    | Market
    | LineupsVenue
    | Provenance

let allTabs = [ Overview; Market; LineupsVenue; Provenance ]

let tabKey (t: Tab) =
    match t with
    | Overview -> "overview"
    | Market -> "market"
    | LineupsVenue -> "lineups"
    | Provenance -> "provenance"

let tabLabel (t: Tab) =
    match t with
    | Overview -> "Overview & Brief"
    | Market -> "Market & Model"
    | LineupsVenue -> "Lineups & Venue"
    | Provenance -> "Provenance & Share"

/// What a game has to show, which decides what the Dossier offers. Nothing is shown for a fact that is absent: no "not published" placeholder (owner 2026-11-30).
type Facts =
    { /// Any price, or a model line, to put in Market & Model.
      HasMarket: bool
      /// A lineup the relay can serve for this game (soccer, joined to a BSD event).
      HasLineup: bool
      /// A venue named on the game.
      HasVenue: bool
      /// An availability (injury) report the page reads for this game's sport (the NFL). It is a fact of the SPORT, so the tab exists whether the report loads or the block says why it did not.
      HasAvailability: bool }

/// The tabs for a game. Overview and Provenance & Share always exist (a game always has a status, and a deep link and a calendar file to give). Market & Model exists only when
/// there is a price or a forecast; Lineups & Venue only when there is a lineup, a venue OR an availability report (the tab is hidden only when a game has none of the three).
let tabsFor (f: Facts) : Tab list =
    [ yield Overview
      if f.HasMarket then yield Market
      if f.HasLineup || f.HasVenue || f.HasAvailability then yield LineupsVenue
      yield Provenance ]

/// The index Prev (-1) and Next (+1) lead to, wrapping at both ends. With nothing to step through it is 0.
let step (index: int) (count: int) (delta: int) : int =
    if count <= 0 then 0 else (((index + delta) % count) + count) % count

/// The width below which a tap on a card opens its Dossier (the owner's `< 1024px`). At and above it the Inspect button is the way in, and the rail is on screen.
let [<Literal>] TAP_OPENS_BELOW_PX = 1024.0

/// Does a tap on a card open the Dossier? Only on a narrow viewport, never on something that already does a job of its own (a link, a button, the brief's disclosure, a field), and never
/// when the tap ended a text selection.
let tapOpens (viewportWidth: float) (onInteractive: bool) (selectingText: bool) : bool =
    viewportWidth < TAP_OPENS_BELOW_PX && not onInteractive && not selectingText

/// "3 / 10": the position in the slate, counted from one.
let positionText (index: int) (count: int) : string = sprintf "%d / %d" (index + 1) count

/// The query string while a game is open: `?game=` joins whatever is there (`?date=`, `?lens=`).
let openedSearch (search: string) (gameId: string) : string = Desk.withQueryParam search "game" gameId

/// The query string after it closes: `?game=` goes and everything else stays (owner ruling 2026-11-30: the explicit Copy link button is how it is shared).
let closedSearch (search: string) : string = Desk.withoutQueryParam search "game"

/// The deep link the Copy button gives: the slate's date and the game, nothing else (a lens or a draw is the reader's, not the link's).
let deepLinkSearch (slateDate: string) (gameId: string) : string =
    Desk.withQueryParam (if slateDate = "" then "" else "?date=" + slateDate) "game" gameId

/// The sentence a live or upcoming game carries where a final game's debrief and drama trace would be. ADR-002 / RUWT: a game's drama is sealed until it is final.
let sealedNote : string = "The post-game debrief and drama trace open when this game is final. Until then they stay sealed."

/// "Heat @ Celtics" style label for the header, whatever the sport's own convention.
let title (g: Game) : string = matchupText g.Sport g.Home g.Away

/// The order the Dossier's tables list the two teams in: the home team first for soccer, the away team first for every other sport (owner, 2026-12-25:
/// "Every sport but soccer"). Not the title's rule: an AFL title reads home first, and no AFL game draws a Dossier table today.
let listed (sport: Sport) (home: 'a) (away: 'a) : 'a * 'a =
    if (sportMeta sport).IsSoccer then home, away else away, home
