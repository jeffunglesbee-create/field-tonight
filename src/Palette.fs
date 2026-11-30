module Palette

open Units

// FIELD's semantic color system, as types instead of prose.
//
// WHY THIS EXISTS
//
// The FIELD design spec (Semantic Design System v2) states its color rules in
// English, enforced by review: "gold = MUST everywhere", "no raw hex in
// component code", "drama-keyed", "silence is honest for QUIET". Production keeps
// color in several string-keyed maps (SPORT_COLORS, SPORT_ICONS, …) that can and
// do drift apart — the same class of bug the `Sport` union removed here by making
// one exhaustive registry the only source.
//
// The laboratory exists to be better, and "better" for color means the same move
// the desk already made for sports, drama, dates and odds: turn each prose rule
// into an invariant the compiler and `verify` enforce.
//
//   "gold = MUST everywhere"        -> one union, one `tokenIn` registry,
//                                       exhaustive. Not five maps that can
//                                       disagree — one function.
//   "no raw hex in component code"  -> `Token` seals the hex. A component holds a
//                                       Token and renders it, but cannot read or
//                                       spell the string. Same device as
//                                       `SealedDrama`.
//   "drama-keyed"                   -> the drama->color bridge (in Desk) demands
//                                       the `AmnestyZone` witness a live game
//                                       cannot produce, so a live card can never
//                                       be coloured by a drama level the desk
//                                       otherwise seals.
//   two scales, three shared colors -> `dramaScale` takes `float<drama>`,
//                                       `advancementScale` takes `float<pct>`, so
//                                       an advancement percentage cannot be
//                                       bucketed on the drama thresholds (a unit
//                                       mismatch is a compile error).
//   "silence is honest for QUIET"   -> `NoAccent` is a real case, not a default.
//
// This module is the SOURCE of truth; the CSS variables the desk renders are its
// output (via `cssValue`), never hand-copied hex.

/// The five-word vocabulary. Every dimension says the same word — MUST, WATCH,
/// DISCOVERY, CAUTION, QUIET — and each maps to exactly one color. RequireQualified
/// so a bare `Must` cannot drift in from some other module's namesake, the same
/// discipline `Sport` uses.
[<RequireQualifiedAccess>]
type Semantic =
    | Must
    | Watch
    | Discovery
    | Caution
    | Quiet

/// All five, stakes-descending, for exhaustive iteration in checks. Adding a
/// sixth case without adding it here is caught by the same run that checks
/// `tokenIn` — the count must match the registry.
let allSemantics = [ Semantic.Must; Semantic.Watch; Semantic.Discovery; Semantic.Caution; Semantic.Quiet ]

/// A color token. The hex is sealed: the constructor is private, so component
/// code can hold a Token and render it through `cssValue`, but can neither read
/// the hex nor write a literal one. "No raw hex in component code" becomes a type
/// error, not a review note — the same seal `SealedDrama` puts on the drama peak.
type Token = private Token of hex: string

/// The ONLY way a Token becomes a string. The sealed hex escapes here, as a CSS
/// value and nowhere else — the same shape as `barHeightStyle` letting a drama
/// bar out only as a CSS length.
let cssValue (Token hex) = hex

/// The two themes (owner ruling 2026-11-30, `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`
/// 3a): DAYLIGHT BROADSHEET, the default (warm paper, white cards, charcoal ink),
/// and EVENING, a warm obsidian that REPLACES the indigo the laboratory gave this
/// page. A closed union, so a third theme is a compile change that reaches every
/// match, not a CSS block nobody proves.
type Theme =
    | Daylight
    | Evening

let allThemes = [ Daylight; Evening ]

/// The value `[data-theme]` carries for a theme. The page says "light" and
/// "dark" because that is what `prefers-color-scheme` calls them.
let themeAttr (t: Theme) =
    match t with
    | Daylight -> "light"
    | Evening -> "dark"

/// THE registry, per theme. One exhaustive match each, so "gold = MUST everywhere"
/// is true by construction. Adding a `Semantic` case without a token here does
/// not compile (FS0025 is an error in this project).
///
/// DERIVED, NOT PICKED, where a floor applies. The owner's Daylight hexes for
/// must / caution / discovery measured 3.88 / 4.00 / 4.36 against `card2` as
/// TEXT (floor 4.5); each was darkened along its own hue, measured on the
/// QUANTISED hex, to the first step that clears 4.5 on all three surfaces:
///   must      #9a6700 -> #8b5d00   5.04 / 5.73 / 4.57
///   caution   #b45309 -> #a54c08   5.07 / 5.77 / 4.60
///   discovery #0f766e -> #0e716a   5.14 / 5.85 / 4.66
/// `quiet` is the owner's brief's one gap (the handoff names no smoke colour); it
/// is a warm grey measured >= 3.0 on every surface of its theme (see `Suite`).
let tokenIn (theme: Theme) (s: Semantic) : Token =
    match theme, s with
    | Daylight, Semantic.Must -> Token "#8b5d00"
    | Daylight, Semantic.Watch -> Token "#1d4ed8"
    | Daylight, Semantic.Discovery -> Token "#0e716a"
    | Daylight, Semantic.Caution -> Token "#a54c08"
    | Daylight, Semantic.Quiet -> Token "#7d776c"
    | Evening, Semantic.Must -> Token "#d4b054"
    | Evening, Semantic.Watch -> Token "#60a5fa"
    | Evening, Semantic.Discovery -> Token "#2dd4bf"
    | Evening, Semantic.Caution -> Token "#fbbf24"
    | Evening, Semantic.Quiet -> Token "#857f73"

/// The CSS custom property that carries a semantic's colour, as a `var(...)`
/// reference. Component code that must colour something by meaning asks for THIS,
/// not for a hex: the page defines each variable once per theme, so the same
/// element is right in both. The name is the semantic's own word, which
/// `scripts/build-site.mjs` uses to emit the definition, so the two cannot drift.
let cssVarName (s: Semantic) =
    match s with
    | Semantic.Must -> "must"
    | Semantic.Watch -> "watch"
    | Semantic.Discovery -> "discovery"
    | Semantic.Caution -> "caution"
    | Semantic.Quiet -> "quiet"

let cssVar (s: Semantic) = "var(--" + cssVarName s + ")"

/// A theme's surfaces and ink. Sealed for the same reason the accents are: the
/// surface a contrast check measures against must be one named value, not a hex
/// repeated wherever a surface is painted.
///
/// `Rule` is the subtle frame (card borders, row dividers) and is DECORATIVE: it
/// is not asked to clear 3.0, which is why `EdgeStrong` exists beside it. Same
/// split the laboratory made on 2026-08-26, when a 1.08:1 "edge" with seventeen
/// uses was found to hide every boundary it was meant to draw.
///
/// `EdgeStrong` is DERIVED against 3.0 (WCAG 1.4.11, a component's edge) on
/// `Bg`, `Card` and `Card2`: the least loud point on the same-hue line that
/// clears it, measured on the quantised hex. The owner's table values measured
/// 1.73 and 1.96 on `Card2`, below the floor in both themes:
///   Daylight  #b9af9c -> #908266   3.31 / 3.77 / 3.00   (darkened)
///   Evening   #545047 -> #716c60   3.59 / 3.33 / 3.01   (lightened)
///
/// `DimText` is TEXT, so 4.5 on all three surfaces: the owner's values hold
/// (Daylight #6b665d 5.01 / 5.70 / 4.54; Evening #968f83 5.85 / 5.43 / 4.91).
/// `Dim` is the older quiet text colour; it is held to 3.0 here (it was 2.83 on
/// card2 in the indigo palette, a known weak spot), derived the same way.
type Ground =
    { Bg: Token
      Card: Token
      Card2: Token
      Rule: Token
      EdgeStrong: Token
      Text: Token
      Dim: Token
      DimText: Token
      Red: Token
      Violet: Token }

let groundOf (theme: Theme) : Ground =
    match theme with
    | Daylight ->
        { Bg = Token "#f4f0e6"
          Card = Token "#ffffff"
          Card2 = Token "#ebe5d8"
          Rule = Token "#d8d0c1"
          EdgeStrong = Token "#908266"
          Text = Token "#171614"
          Dim = Token "#867d6a"
          DimText = Token "#6b665d"
          Red = Token "#c81e1e"
          Violet = Token "#6d28d9" }
    | Evening ->
        { Bg = Token "#121210"
          Card = Token "#1b1a17"
          Card2 = Token "#24231f"
          Rule = Token "#2e2c27"
          EdgeStrong = Token "#716c60"
          Text = Token "#f2efe9"
          Dim = Token "#767166"
          DimText = Token "#968f83"
          Red = Token "#f87171"
          Violet = Token "#a78bfa" }

/// The left-border accent for a semantic — FIELD's primary editorial accent.
/// QUIET has NONE: "silence is honest" is a real case here, not `Some smoke` and
/// not a default, so a caller must decide what a border-less card looks like
/// rather than getting a faint grey line by accident.
type Accent =
    | Accent of Token
    | NoAccent

let accentOf (theme: Theme) (s: Semantic) : Accent =
    match s with
    | Semantic.Quiet -> NoAccent
    | other -> Accent(tokenIn theme other)

/// The accent as an optional CSS value — Some hex, or None for QUIET's silence.
let accentCss (a: Accent) : string option =
    match a with
    | Accent t -> Some(cssValue t)
    | NoAccent -> None

/// The drama -> semantic scale: >=80 MUST (gold), 60-79 WATCH (blue), <60 QUIET
/// (smoke). Takes `float<drama>` specifically, so an advancement percentage — a
/// different meaning at the same 0-100 scale — cannot be bucketed here without a
/// compile error. Its codomain is deliberately only {Must; Watch; Quiet}: teal
/// DISCOVERY and amber CAUTION come from access and context, not from a drama
/// number, keeping the two axes from bleeding into each other.
///
/// This is pure and public, and safe to be: the only source of a real game's
/// `float<drama>` is `Desk.SealedDrama`, which never unseals outside the amnesty
/// witness. The card-facing bridge that supplies drama color, `Desk.dramaSemantic`,
/// therefore carries the same `AmnestyZone` requirement as the printed peak.
let dramaScale (d: float<drama>) : Semantic =
    if d >= 80.0<drama> then Semantic.Must
    elif d >= 60.0<drama> then Semantic.Watch
    else Semantic.Quiet

/// The advancement scale for tournament probabilities: >=70% gold, 40-69% blue,
/// <40% smoke. Takes `float<pct>`, the display percentage — NOT `float<prob>`
/// (0-1) and NOT `float<drama>` — so the three-color mapping cannot be applied to
/// the wrong quantity. Same three colors as `dramaScale`, deliberately different
/// thresholds; the unit is what stops them being confused.
let advancementScale (p: float<pct>) : Semantic =
    if p >= 70.0<pct> then Semantic.Must
    elif p >= 40.0<pct> then Semantic.Watch
    else Semantic.Quiet

// ---------------------------------------------------------------------------
// Team tints. The HUE of a club's colour, never its hex.
//
// WHY NOT THE ACTUAL COLOUR, WHICH IS WHAT WAS ASKED FOR
//
// Measured 2026-09-01 against `bg` (#060514) across fifteen real club colours:
// THIRTEEN fail WCAG AA for small text and SEVEN fail even the 3.0 floor
// `palette-check` already enforces on every token here.
//
//   Yankees navy #132448  1.32      Astros navy   #002D62  1.49
//   LAFC black   #000000  1.04      Lakers purple #552583  1.90
//   Dodgers blue #005A9C  2.83      Storm green   #2C5234  2.27
//
// Navy on near-black is the ordinary case in American sport, and LAFC's black
// is literally invisible. A page that renders a team name in its own hex is a
// page that hides one team in three.
//
// So the hue survives and the hex does not. `teamTint` holds the hue, clamps
// the saturation, and raises the lightness until the result clears 4.5:1. The
// output is recognisably Dodgers-blue-ish and is NOT Dodgers blue, and every
// caller should say so rather than imply fidelity.
//
// THE SATURATION CAP IS DERIVED, NOT CHOSEN. This palette is semantic — gold
// means MUST, amber means CAUTION, red means wrong — so a decorative colour
// entering the same visual field is the real hazard, larger than legibility.
// The four chromatic semantics measure s=0.54, 0.66, 0.92, 1.00; QUIET smoke is
// 0.13. The cap is the MINIMUM of the chromatic four, computed below from the
// registry itself, so a team tint is always less saturated than any colour that
// carries meaning — and so the rule cannot drift if a semantic is ever retuned.

let private hexToRgb (hex: string) : (float * float * float) option =
    let h = if hex.StartsWith "#" then hex.Substring 1 else hex
    // Hand-rolled rather than System.Uri.IsHexDigit, which Fable does not
    // support — caught by the compiler, which is the point of compiling.
    let isHex (c: char) =
        (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')
    if h.Length <> 6 || not (h |> Seq.forall isHex) then None
    else
        let at i = float (System.Convert.ToInt32(h.Substring(i, 2), 16)) / 255.0
        Some(at 0, at 2, at 4)

let private toHsl (r: float, g: float, b: float) =
    let mx = max r (max g b)
    let mn = min r (min g b)
    let l = (mx + mn) / 2.0
    let d = mx - mn
    if d = 0.0 then (0.0, 0.0, l)
    else
        let s = if l > 0.5 then d / (2.0 - mx - mn) else d / (mx + mn)
        let h =
            if mx = r then ((g - b) / d + (if g < b then 6.0 else 0.0))
            elif mx = g then ((b - r) / d + 2.0)
            else ((r - g) / d + 4.0)
        (h * 60.0, s, l)

let private hueToRgb (p: float) (q: float) (t0: float) =
    let t = if t0 < 0.0 then t0 + 1.0 elif t0 > 1.0 then t0 - 1.0 else t0
    if t < 1.0 / 6.0 then p + (q - p) * 6.0 * t
    elif t < 0.5 then q
    elif t < 2.0 / 3.0 then p + (q - p) * (2.0 / 3.0 - t) * 6.0
    else p

let private fromHsl (h: float, s: float, l: float) =
    if s = 0.0 then (l, l, l)
    else
        let q = if l < 0.5 then l * (1.0 + s) else l + s - l * s
        let p = 2.0 * l - q
        let hk = h / 360.0
        (hueToRgb p q (hk + 1.0 / 3.0), hueToRgb p q hk, hueToRgb p q (hk - 1.0 / 3.0))

let private channel (c: float) =
    if c <= 0.03928 then c / 12.92 else ((c + 0.055) / 1.055) ** 2.4

let private luminance (r, g, b) =
    0.2126 * channel r + 0.7152 * channel g + 0.0722 * channel b

/// WCAG 2.1 contrast between two rgb triples.
let private contrastOf a b =
    let la, lb = luminance a, luminance b
    (max la lb + 0.05) / (min la lb + 0.05)

let private toHex (r: float, g: float, b: float) =
    let byte (c: float) = int (System.Math.Round(min 1.0 (max 0.0 c) * 255.0))
    sprintf "#%02x%02x%02x" (byte r) (byte g) (byte b)

/// Small-text AA. Team names render at the card's body size, not as headings.
let [<Literal>] TEAM_TINT_CONTRAST = 4.5

/// The saturation ceiling, taken from the registry rather than picked: the least
/// saturated CHROMATIC semantic ACROSS BOTH THEMES, so a tint is never louder than
/// a colour that carries meaning in either. QUIET smoke is excluded because it is the
/// absence of an accent, not one — capping team tints below IT would make every
/// club grey and defeat the point.
let teamTintSaturationCap =
    [ for theme in allThemes do
        for sem in [ Semantic.Must; Semantic.Watch; Semantic.Discovery; Semantic.Caution ] ->
            let (_, sat, _) = toHsl (Option.get (hexToRgb (cssValue (tokenIn theme sem))))
            sat ]
    |> List.min

/// A token's contrast against the card surface a team name sits on: `Card2`, the
/// one furthest from the page ink in each theme (the LIGHTEST of Evening's three,
/// the DARKEST of Daylight's), so clearing it clears all three.
let contrastWithCard (theme: Theme) (t: Token) =
    contrastOf (Option.get (hexToRgb (cssValue t))) (Option.get (hexToRgb (cssValue (groundOf theme).Card2)))

/// The `localStorage` key the viewer's choice lives under, shared with the inline
/// script `scripts/build-site.mjs` writes into `<head>` so the stored theme is
/// applied BEFORE first paint (a script that waited for the module would flash the
/// wrong theme at everyone who overrode their OS).
let themeStorageKey = "field-tonight-theme"

/// What a stored value means. Anything unrecognised is NOT a theme (it is `None`,
/// the OS default), never a guess.
let parseStoredTheme (raw: string) : Theme option =
    match raw with
    | "light" -> Some Daylight
    | "dark" -> Some Evening
    | _ -> None

/// WCAG 2.1 contrast between two tokens, so a check can measure what a theme
/// declares instead of trusting a comment that says it clears.
let contrast (a: Token) (b: Token) =
    contrastOf (Option.get (hexToRgb (cssValue a))) (Option.get (hexToRgb (cssValue b)))

/// The contrast the tint WOULD have if it were one lightness step (0.01) closer to
/// the surface than it is: lighter on Daylight's paper, darker on Evening's
/// obsidian — the way `teamTintIn` came from. "Only moved as far as it must be"
/// is the whole claim of the derivation, so it has to be checkable: for a tint
/// that was moved, this is below `TEAM_TINT_CONTRAST`.
let contrastOneStepBack (theme: Theme) (t: Token) =
    let (h, s0, l) = toHsl (Option.get (hexToRgb (cssValue t)))
    let back = match theme with | Daylight -> l + 0.01 | Evening -> l - 0.01
    let q = Option.get (hexToRgb (toHex (fromHsl (h, s0, back))))
    contrastOf q (Option.get (hexToRgb (cssValue (groundOf theme).Card2)))

/// The hue a token sits at, 0-360. Public for the same reason: "the hue is
/// preserved" is the entire justification for showing a derived colour at all,
/// so it has to be checkable rather than asserted in a comment.
let hueOf (t: Token) =
    let (h, _, _) = toHsl (Option.get (hexToRgb (cssValue t)))
    h

/// A token's saturation, 0-1. Checkable so the registry-derived cap is enforced
/// rather than described.
let saturationOf (t: Token) =
    let (_, s, _) = toHsl (Option.get (hexToRgb (cssValue t)))
    s

/// A club's colour as a legible tint ON ONE THEME, or None if the input is not a hex.
///
/// `None` is a THIRD STATE and not a fallback: a missing or malformed club
/// colour must render as the ordinary text colour, never as an invented one.
/// Returning a default tint here would put a colour on the page that no source
/// ever supplied, which is the fabrication this project refuses.
///
/// THE DIRECTION FOLLOWS THE SURFACE. On Evening the tint is LIFTED until it
/// clears 4.5 against `Card2` (navy on near-black is the ordinary case in
/// American sport). On Daylight lifting is exactly wrong: the real dark club
/// colours (Yankees #132448, Dodgers #005A9C, Lakers #552583, Storm #2C5234) are
/// already legible on paper and stay closer to their clubs, so the tint is
/// DARKENED, from `min l0 0.65`, only as far as it needs to clear 4.5 (and a
/// pale brand colour, which cannot clear it where it is, is darkened to do so).
/// Saturation is the same cap in both themes, so the pair differs in lightness
/// only and the hue is the club's in both.
let teamTintIn (theme: Theme) (brandHex: string) : Token option =
    match hexToRgb brandHex with
    | None -> None
    | Some rgb ->
        let (h, s0, l0) = toHsl rgb
        let s = min s0 teamTintSaturationCap
        // AGAINST THE SURFACE A TINT CAN LAND ON, not against `bg`: team names
        // render inside a card, so `Bg` is the one surface they are never on.
        // Measured 2026-09-01 by a rendered check: Blue Jays derived to #3b78c4,
        // 4.49 on bg and 4.35 on the card it actually sat on.
        let surface = Option.get (hexToRgb (cssValue (groundOf theme).Card2))
        // MEASURED AFTER QUANTISATION. What renders is the hex, so the hex is what
        // has to clear; testing the float triple let 4.49 through as "4.5".
        match theme with
        | Evening ->
            let rec lift l =
                let hex = toHex (fromHsl (h, s, l))
                match hexToRgb hex with
                | Some q when contrastOf q surface >= TEAM_TINT_CONTRAST -> hex
                | _ when l >= 0.97 -> hex
                | _ -> lift (l + 0.01)
            Some(Token(lift (max l0 0.35)))
        | Daylight ->
            let rec darken l =
                let hex = toHex (fromHsl (h, s, l))
                match hexToRgb hex with
                | Some q when contrastOf q surface >= TEAM_TINT_CONTRAST -> hex
                | _ when l <= 0.08 -> hex
                | _ -> darken (l - 0.01)
            Some(Token(darken (min l0 0.65)))

/// A club's tint on BOTH themes. Held together so a card cannot carry one and not
/// the other, which would be a page that is right in the default theme and wrong
/// the moment the toggle is pressed.
type TeamTint = { Light: Token; Dark: Token }

let teamTint (brandHex: string) : TeamTint option =
    match teamTintIn Daylight brandHex, teamTintIn Evening brandHex with
    | Some l, Some d -> Some { Light = l; Dark = d }
    | _ -> None

let tintIn (theme: Theme) (t: TeamTint) : Token =
    match theme with
    | Daylight -> t.Light
    | Evening -> t.Dark

/// Perceptual distance between two tints (CIE76 on sRGB->Lab).
///
/// WHY A DISTANCE AND NOT AN EQUALITY CHECK. Two clubs both in shades of red on
/// one card are as confusing as two in the same red; `<>` on the hex would call
/// that fine. The question a reader actually asks is "are these two names
/// different colours", and that is a distance.
let private toLab (r, g, b) =
    let f c = if c > 0.04045 then ((c + 0.055) / 1.055) ** 2.4 else c / 12.92
    let (r', g', b') = (f r, f g, f b)
    // sRGB D65
    let x = (0.4124 * r' + 0.3576 * g' + 0.1805 * b') / 0.95047
    let y = (0.2126 * r' + 0.7152 * g' + 0.0722 * b')
    let z = (0.0193 * r' + 0.1192 * g' + 0.9505 * b') / 1.08883
    let g2 t = if t > 0.008856 then t ** (1.0 / 3.0) else (7.787 * t) + (16.0 / 116.0)
    let (fx, fy, fz) = (g2 x, g2 y, g2 z)
    (116.0 * fy - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz))

let distance (a: Token) (b: Token) =
    let (l1, a1, b1) = toLab (Option.get (hexToRgb (cssValue a)))
    let (l2, a2, b2) = toLab (Option.get (hexToRgb (cssValue b)))
    sqrt ((l1 - l2) ** 2.0 + (a1 - a2) ** 2.0 + (b1 - b2) ** 2.0)

/// How far apart two tints must be to read as two colours.
///
/// DERIVED FROM THE REGISTRY, not chosen — the same move as the saturation cap.
/// The five semantics are the distances this page already asks a reader to tell
/// apart: gold from amber, blue from teal. The CLOSEST pair among them is the
/// smallest separation this design has already committed to being legible, so
/// two team tints closer than that are closer than anything the page currently
/// expects anyone to distinguish.
let tintSeparationFloor =
    [ for theme in allThemes do
        let toks = allSemantics |> List.map (tokenIn theme)
        for i in 0 .. toks.Length - 1 do
            for j in i + 1 .. toks.Length - 1 -> distance toks.[i] toks.[j] ]
    |> List.min

/// Can these two tints be told apart on one card?
///
/// PAIRWISE, AND THAT IS THE WHOLE POINT. Two clubs sharing a colour only
/// confuse a reader when they appear TOGETHER. A global uniqueness rule drops a
/// club from every matchup to fix the handful where it actually collides — and
/// the desk shows matchups, never a league table, so colour is only ever read in
/// pairs.
let distinguishable (a: Token) (b: Token) = distance a b >= tintSeparationFloor

/// Does this tint read as a COLOUR, or as the ordinary text it sits beside?
///
/// THE AXIS THE PAIRWISE RULE DOES NOT WATCH, found by looking at a screenshot
/// rather than at a number. Sporting Kansas City derived to `#aec7e6`, a pale
/// blue measuring 18.2 against `text` — on the page it read as unstyled, so its
/// partner Vancouver's blue read as EMPHASIS. That is the exact failure the
/// both-or-neither rule exists to prevent, arriving through a door that rule
/// does not cover: it compares the two tints to each other and never to the
/// colour a plain name would have been.
///
/// Same floor, because the question is the same one — can a reader tell these
/// two colours apart — and inventing a second threshold for it would be picking
/// a number to fit an impression.
let readsAsColour (theme: Theme) (t: Token) = distance t (groundOf theme).Text >= tintSeparationFloor

/// The pair of tints to render for one card, or None if no combination works.
///
/// WHY A CHOICE EXISTS AT ALL. Thirty of the frozen capture's 78 cards render
/// plain for colour reasons alone: twelve where one club's brand is white and so
/// reads as the page's own text, eighteen where both read but are closer than
/// the separation floor. Every club ESPN serves carries a SECOND published
/// colour, and the table had been discarding it. Measured 2026-09-02: taking it
/// per card recovers 27 of those 30.
///
/// THE RULE, STATED: the combination that changes the fewest primaries wins; on
/// a tie, the first-named side keeps its primary. It is stated rather than left
/// to enumeration order because a club appearing in its alternate on one card
/// and its primary on another is a weaker identity signal, and this rule decides
/// how often that happens. The probe that measured this had the rule in a
/// comment and enforced by nothing — with two candidates a side the naive loop
/// emits the right order by accident — so it is a sort here, and asserted.
///
/// NOT A FALLBACK. An alternate is the club's own published colour, so a card
/// that uses it is still showing that club's identity. What it is not allowed to
/// do is invent: when no combination satisfies the three conditions, both sides
/// go plain, which is why Angers v Auxerre — the same two colours in opposite
/// order — stays plain and should.
///
/// The three conditions are unchanged and all three still bind: each side must
/// derive a legible tint, each must read as a colour rather than as the text it
/// replaces, and the two must be tellable apart.
let choosePair (a: string list) (b: string list) : (TeamTint * TeamTint) option =
    let ta = a |> List.map teamTint
    let tb = b |> List.map teamTint
    // ALL THEMES, NOT ONE. A pair that is fine on paper and collides on obsidian
    // would be a page that breaks when the toggle is pressed.
    let holds (x: TeamTint) (y: TeamTint) =
        allThemes
        |> List.forall (fun th ->
            let tx, ty = tintIn th x, tintIn th y
            readsAsColour th tx && readsAsColour th ty && distinguishable tx ty)
    [ for i in 0 .. List.length ta - 1 do
        for j in 0 .. List.length tb - 1 -> (i, j) ]
    |> List.sortBy (fun (i, j) -> (i + j, i))
    |> List.tryPick (fun (i, j) ->
        match List.item i ta, List.item j tb with
        | Some x, Some y when holds x y -> Some(x, y)
        | _ -> None)
