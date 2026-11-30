# Claude Code Handoff — `field-tonight` Visual & Architectural Upgrade

**Repo:** `jeffunglesbee-create/field-tonight` (updated through commit `8ab2e27`, including `src/Milestones.fs` and `cc-session-2026-11-29-cleaner-homepage.md`)  
**Target:** https://field-tonight.jeffunglesbee.workers.dev  
**Date:** 2026-11-30  
**Committed Interactive Prototypes:**
- `docs/prototypes/field_tonight_preview.html` — single-scroll light/dark theme comparison
- `docs/prototypes/field_tonight_desk_prototype.html` — approved Spatial Desk v2 prototype (4 lenses, Slide-Over Game Dossier, expanded `The Edition`, expanded `Stats & Table Intel`, `By Window`, Spoiler Shield, `⌘K`)

---

## 1. Executive Summary & Owner Direction

`field-tonight` currently inherits `field-laboratory`'s indigo-black visual system (`#060514` / `#0b0920`) and stacks many horizontal chrome bars above the scoreboard on a single long vertical scroll.

The owner reviewed interactive prototypes and approved a **distinct visual and spatial identity** for `field-tonight`:
1. **Light-first "Daylight Broadsheet" theme** (warm newsprint paper + crisp white cards + deep charcoal ink) with an optional **Evening Dark** toggle (warm obsidian/carbon) in the masthead—replacing the always-dark laboratory indigo.
2. **4-Lens Spatial Desk Workspace** replacing the 6,000px single scroll (`1 · Tonight's Board`, `2 · The Edition`, `3 · Pick'em & Intel`, `4 · Watch Free & TV`) with `1–4` keyboard shortcuts and a `⌘K` Command Palette.
3. **Zero-Reflow Game Inspector + Expandable Slide-Over Game Dossier** upgrading `#ambient-rail` so clicking any game opens its Brief, Market & Model, Lineups & Venue, and Provenance & Share without reflowing the scoreboard grid.
4. **Expanded Journalism (`The Edition`)** and **Expanded `Stats & Table Intel`** (live standings with cutlines + matchup splits, zero placeholder "check back later" copy).
5. **Trademark & Patent Hygiene**: Rename `TV Guide` → **`By Window`**; preserve strict **ADR-002 / RUWT** compliance (pull-only, sealed live drama, Amnesty-only post-game debriefs/sparklines).

---

## 2. Visual System & Token Specification (`src/Palette.fs` & `src/Typography.fs`)

### 2.1 Color Tokens (Light-First + Optional Evening Dark)

Replace `field-laboratory`'s `#060514` / `#0b0920` / `#0e0c24` surfaces:

| Role | Daylight Broadsheet (Default) | Evening Dark (Toggle) | Notes |
|---|---|---|---|
| `--bg` | `#f4f0e6` | `#121210` | Warm newsprint paper vs. warm obsidian |
| `--card` | `#ffffff` | `#1b1a17` | Crisp surface contrast + 1px `--rule` border |
| `--card2` | `#ebe5d8` | `#24231f` | Inset chips, controls, inspector blocks |
| `--edge-strong` | `#b9af9c` | `#545047` | Must clear WCAG 1.4.11 (`>= 3.0:1` where load-bearing) |
| `--rule` (subtle) | `#d8d0c1` | `#2e2c27` | Card frames & row dividers |
| `--text` | `#171614` | `#f2efe9` | Primary ink |
| `--dim-text` | `#6b665d` | `#968f83` | Must clear WCAG 1.4.3 (`>= 4.5:1` on `bg`, `card`, `card2`) |
| `--must` | `#9a6700` | `#d4b054` | Deep ochre on paper / gold on dark |
| `--watch` | `#1d4ed8` | `#60a5fa` | Cobalt / sky blue |
| `--discovery` | `#0f766e` | `#2dd4bf` | Deep teal / bright teal (OTA Free & Pick'em chosen) |
| `--caution` | `#b45309` | `#fbbf24` | Burnt amber / amber |
| `--red` | `#c81e1e` | `#f87171` | Live indicator / elimination / errors |
| `--violet` | `#6d28d9` | `#a78bfa` | Exempt draw rounds / Deep Cuts |

### 2.2 Critical `Palette.teamTint` Upgrade for Light Mode
Currently `src/Palette.fs` assumes a dark `card2` surface and **lifts** lightness (`l + 0.01` up to `0.97`) to clear `TEAM_TINT_CONTRAST = 4.5`.
- **On Daylight Broadsheet (`#ebe5d8` / `#ffffff`)**, lifting lightness destroys contrast. Real dark club colors (Yankees `#132448`, Dodgers `#005A9C`, Lakers `#552583`, Storm `#2C5234`) are naturally legible on paper and stay far closer to their actual club identities.
- **Required change in `src/Palette.fs`**:
  - Parameterize `teamTintOn (surface: Token) (brandHex: string)` (or branch on `luminance surface > 0.5`):
    - **Light surface**: darken lightness (`l - 0.01` down to `0.08`, starting from `min l0 0.65`) until `contrastOf q surface >= 4.5`.
    - **Dark surface**: keep existing upward lift (`l + 0.01` up to `0.97`, starting from `max l0 0.35`).
  - If shipping the **Light / Evening Dark toggle**: emit CSS `light-dark(<lightHex>, <darkHex>)` (or `--team-light` / `--team-dark` custom properties) from `src/Scoreboard.fs` and `src/LineupsView.fs`, and add `src/Suite.fs` invariant tests verifying `>= 4.5:1`, saturation cap, `readsAsColour`, and pairwise CIE76 distinguishability on **both** light and dark `card2` surfaces.

### 2.3 Typography (`src/Typography.fs` & `scripts/build-site.mjs`)
- Keep **tabular numerals** (`font-variant-numeric: tabular-nums`) on all scores, clocks, odds, win probabilities, dates, and standings columns.
- Keep `Score` on a **variable `wght` axis** (`font-variation-settings: 'wght' ...`).
- Use an **editorial serif** for headlines, the `FIELD Tonight` wordmark, and lead prose, paired with clean sans body/scores and mono for metadata/clocks.
- **Guardrail**: `src/Typography.fs` enforces a closed 2-font union and `scripts/build-site.mjs` asserts `/DM Sans/.test(scoreFont)`. Either keep `DM Sans Variable` for body + score and swap `Chakra Petch` for the editorial display/mono face, or update the union + `build-site.mjs` assertion + `fonts/` together with tests.

---

## 3. Spatial Architecture & Feature Specifications

### 3.1 Unified Command Masthead + Compact Live Ticker
Collapse the stacked top chrome into **2 tight horizontal bands**:
1. **Sticky Command Masthead**:
   - Left: `FIELD Tonight` wordmark + compact inline date stepper (`← YYYY-MM-DD →`, Today, date picker).
   - Center: **4 Desk Lenses** (`1 · Tonight's Board`, `2 · The Edition`, `3 · Pick'em & Intel`, `4 · Watch Free & TV`) with keyboard shortcuts `1–4` (disabled when typing in an input or when the Dossier drawer is open).
   - Right: **`Search… ⌘K`** button, **`My TV (N)`** Broadcast Arbitrage toggle pill, **`Spoiler Shield: Off/ON`** toggle, and **`☾ Dark / ☀ Light`** toggle.
2. **1-Line Live Ticker Bar**:
   - Pulsing live dot (`prefers-reduced-motion` guarded) + live counts (`scoreboard · BSD tennis · BSD soccer`) + clickable **Live Tennis Draw** links (opening `#panel-draw` in place) + **My Slate** pinned count & **Export `.ics`**.
3. **Demoted Lab Telemetry**:
   - Move `#decode-status`, `#schedule`, and `#brief-coverage` into a quiet monospace footer in the right rail when `data-state="ok"`.
   - **Honesty rule**: When `data-state="failed"` or `"warn"` (e.g., relay 500 `FETCH FAILED`), surface `#decode-status` as a prominent high-contrast top banner above `<main>` and clear previous cards.

### 3.2 Lens 1 — `1 · Tonight's Board`
- **One to Watch Hero (`#panel-attention`)**: Compact editorial strip with left accent border (`--must`), broadcast access pill (`FREE OTA` / `✓ Included`), factual headline (no raw live drama score), and **`Inspect game →`** button.
- **Single-Row Board Controls**:
  - View mode segmented control: `By Sport` | `By Time` | **`By Window`** *(renamed from `TV Guide`)*.
  - Filter pills: `All` | `Live` | `Watchable on My TV` | `My Slate`.
- **3-Band Scoreboard Card Anatomy**:
  1. Top row: `SPORT · Venue` on left, live clock pill (`● P2 04:38` in `--red`) or muted status (`Final` / `8:30 PM ET`) on right. Live cards carry a `2px solid var(--red)` top border.
  2. Center row: Team-colored matchup + large tabular variable-weight score (`2–2` or `•••` when Spoiler Shield is on).
  3. Footer row: Broadcast access badge (`FREE OTA` / `✓ ESPN+` / network) on left; `☆ Pin` / `★ Pinned` + **`Inspect ⤢`** button on right.
- **`By Window` View** (replaces `TV Guide`): Groups games into chronological evening windows (`Earlier`, `NOW` highlighted, `Prime`, `Night Owl`)—never a 200-channel cable grid.

### 3.3 Zero-Reflow Right Rail + Expandable Slide-Over Game Dossier
Upgrades `#ambient-rail` and eliminates in-grid card flip reflows:
- **Desktop Right Rail (4 cols, sticky)**:
  - Compact **Inspector Preview** for the selected game: team-colored **Win Probability split bar** (2-way and 3-way soccer Draw), broadcast access box, brief excerpt, odds, and **`⤢ Full Dossier`** button.
  - **My Slate · Pinned** list with one-click **`Download .ics`**.
- **Slide-Over Game Dossier Drawer (`#inspector-drawer`)**:
  - Triggered by clicking **`Inspect ⤢`** on any card, **`⤢ Full Dossier`** in the rail, **`Inspect game →`** on One to Watch, any game in `⌘K`, any `Tonight ⤢` pill in Standings, or tapping a card on `< 1024px` viewports.
  - **CSS gotcha**: Mount `#inspector-drawer` and `#cmd-modal` **inside** the themed root container (so scoped theme variables inherit) and ensure `[hidden] { display: none !important; }` overrides `flex`/`grid`.
  - **Sticky Dossier Header**: `← Prev` / `Next →` game stepper (`[` / `]` keys), game index (`1 / N`), `★ In My Slate` pin toggle, `Close ✕` (`ESC` + backdrop click), team-colored matchup + score, and **4 Sub-Tabs**:
    1. **Overview & Brief**: Full editorial brief, **Amnesty-zone Post-Game Debrief + Drama Sparkline** (Final games only; masked by Spoiler Shield; live/upcoming games show honest ADR-002 sealed note), **Broadcast Arbitrage** outlet list (`FREE OTA` / `✓ Covered` / `Not in My TV`), and **Quick Pick'em** synced live with Pick'em.
    2. **Market & Model**: Proportional **Win Probability bar**, Market Line, Line Movement (`Open → Current`), and **Model Forecast vs. Market** (`src/CardForecast.fs`).
    3. **Lineups & Venue**: Starters/Lineup sheet with per-row status marks (`Confirmed` / `Unannounced` / `Projected`, per `src/LineupsView.fs`), **Unavailable / Injury Watch**, and **Venue & Weather** block.
    4. **Provenance & Share**: Brief pipeline metadata, scoreline verdict chip, one-click **Copy deep link** (`?date=...&game=...`), and real **single-game `.ics` download** (`src/Calendar.fs`).

### 3.4 Lens 2 — `2 · The Edition` (Expanded Journalism Broadsheet)
- **Masthead**: Clean **`The Edition`** heading + inline section filter pills (`Full Edition`, `Lead & Picks`, `Desk & Night Owl`, `All Game Briefs`, `Post-Game Debriefs`).
  - **Owner rule**: **No** internal diagnostic eyebrow text (do not print `"J-Architecture Journalism · 7/7 Briefs Anchored"` or `"Anchored 23:36Z"` on the editorial surface—keep provenance in the Inspector's `Provenance & Share` tab). Do not use `"Tonight's Sports Front Page"`.
- **Sections**:
  1. **Lead Story Hero**: Dateline, live/status badge, large serif headline, deck, full ~64ch lead dispatch, broadcast badge, **`Inspect Lead Game ⤢`**.
  2. **3-Column Curated Spread**: `Field's Pick`, `Scout's Pick` (including `src/Milestones.fs` scouting context), and `Deep Cuts` side-by-side, each linked to its full Dossier.
  3. **Desk & Night Owl Split**: `Desk Brief · Tonight's Slate` paired with `Night Owl · After 9:30 PM ET`.
  4. **Every Game Brief · Continuous Reader**: All game briefs rendered sequentially like a print sports section, filterable by sport (`All`, `NHL`, `MLS`, `NBA`, etc.), with phase, verdict chip, and `Inspect ⤢`.
  5. **Post-Game Debriefs (Amnesty Zone)**: Completed-game debriefs + miniature drama sparklines (masked by Spoiler Shield).
     - **Owner rule**: **No** redundant `"Post-game debrief (Amnesty): "` prefix inside the debrief prose—the section header already labels it.

### 3.5 Lens 3 — `3 · Pick'em & Intel`
- **Live-Synced Pick'em**: Preserves `src/Pickem.fs` / `src/PickemView.fs` live-locking (`Under way` locked, `Final` archive-only, `Open` clickable), synced with Quick Pick'em inside the Dossier.
- **Expanded `Stats & Table Intel`**:
  - **Owner rule**: **Never** display placeholder `"check back later"` / `"Next matchday opens Tuesday"` stubs.
  - Interactive **League Table Switcher** (`NHL`, `MLS`, `NBA`, `UEFA Table v1`, driven by `src/Standings.fs` / `src/Stats.fs`): tabular `#`, `Team`, `GP`, `Record`, `DIFF`/`GD`, `PTS`/`GB`, `L5` form badges, dashed playoff/qualification cutlines (e.g., UEFA Top 8 auto-R16 vs. 9–24 knockout playoff), and clickable **`Tonight ⤢`** pills on teams playing tonight that open their Dossier.
  - **Tonight's Matchup Splits**: Structured stat cards (`Records`, `5v5 xGF%`, `Special Teams`, `Venue Split`, `Off/Def Rtg`, etc.) wired to open the Dossier on click.
- **Outdoor Weather**: Batched Open-Meteo venue cards right below (or honest collapsed reason for historical/indoor-only slates).

### 3.6 Lens 4 — `4 · Watch Free & TV` + Global `My TV` Popover
- Global **`My TV`** button in the masthead toggles a compact checkbox bar (wired to `src/Broadcast.fs` / `src/BroadcastView.fs` localStorage persistence).
- Lens 4 groups tonight's slate into 3 **Broadcast Arbitrage** buckets (`Free Over-the-Air`, `Included With Your Services`, `Requires Additional Service`), updating live across all 4 lenses and inside the Game Dossier.

### 3.7 True Spoiler Shield (`Hide Scores` Upgraded) & `⌘K` Command Palette
- **Spoiler Shield**: Subtle amber ribbon; masks live/final scores (`•••`) across all views and hides post-game debrief text & drama sparklines while keeping `One to Watch` and broadcast access visible for blind replay selection.
- **`⌘K` Command Palette**: Instant client-side finder across all decoded games (by team, sport, network, `"OTA"`), Desk Lenses, live tennis draws, and Spoiler Shield toggle.

---

## 4. Legal, Trademark & Compliance Guardrails (Verified 2026-11-29)

1. **RUWT / ADR-002 (ACTIVE until July 17, 2033 — US 9,421,446 B2 / '427 / '326)**  
   Read `jubilant-bassoon/docs/ADR-002-CONTEXT.md` before touching scoring/notification logic.
   - **Pull-only**: Never add autonomous push/email notifications triggered by a composite drama threshold.
   - **No live raw composite drama numbers**: Keep `Desk.SealedDrama` / `AmnestyZone` intact. Post-game debriefs and drama sparklines unlock **only** at `Final` (computed once, immutable for `'326`).
   - **Named factual conditions**: Drive `One to Watch` from factual game states + Broadcast Arbitrage, never a displayed excitement score.
   - **Market intelligence stays passive**: Per the May 25 `Patent Defense Decision Record` (Drive `1wc2J1c3WwpLRG0H2H_tGU0t9r1jkPYiHoiJI0A7s5zk`, FINAL), keep Market/Model divergence additive—do not restructure FIELD into a betting-first product.
2. **Trademark (`TV Guide`)**: Active trademark owned by Fandom, Inc. Rename all `TV Guide` occurrences in `src/Scoreboard.fs` / `site/index.html` to **`By Window`** / **`Tonight's Windows`**.
3. **Xperi / Adeia EPG**: Foundational 1990s–2000s EPG grid patents are expired; Adeia targets MVPDs/STBs. Chronological sports time windows (`By Window`) are standard prior art and do not draw a `Time × Channel` cable grid.

---

## 5. Verification Contracts & Governance (`CLAUDE.md`)

- **Contract Alert (`scripts/render-check.mjs`)**: Currently asserts no tab strip and all 7 `[data-stack]` sections visible simultaneously top-to-bottom. Before landing Phase C (4-Lens Workspace), **intentionally update this contract in `scripts/render-check.mjs`** (recording the owner ruling in `outbox/` and proving each new check with Rule 90 deliberate breaks).
- **Standing Rules**:
  - Commit directly to `main` (no feature branch / no PR).
  - Pair every commit with an `outbox/` session doc (`scripts/staged-outbox-check.mjs`).
  - Run `node scripts/confidence.mjs` (`>= 95`, conjunction) and trigger `gate-run.yml` (`outbox/.trigger-gate-run`) for full browser-row verification.
  - Never write the literal CI-skip token anywhere in commit prose.

---

## 6. Recommended Phased Rollout

1. **Phase A — Light-First Palette & Dual-Theme Pipeline**: Update `src/Palette.fs` (Daylight Broadsheet + Evening Dark + light-surface `teamTint`), `scripts/build-site.mjs`, `src/Suite.fs`, and `site/index.html` theme toggle. Verify all `Suite.fs` contrast/CIE76 invariants pass in both modes.
2. **Phase B — Unified Masthead, Live Ticker & Demoted Telemetry**: Collapse top chrome into the 2-band masthead + live ticker; demote healthy telemetry to the quiet footer while keeping `FETCH FAILED` loud at the top. Rename `TV Guide` → `By Window`.
3. **Phase C — 4-Lens Spatial Desk & `⌘K` Command Palette**: Wire `1–4` lenses, global `My TV` popover, Spoiler Shield, and `⌘K` finder. Update `scripts/render-check.mjs` intentionally with Rule 90 proofs.
4. **Phase D — Zero-Reflow Inspector & Slide-Over Game Dossier**: Upgrade `src/AmbientView.fs` + add `#inspector-drawer` with Prev/Next stepping (`[` / `]`) and the 4 sub-tabs (`Overview & Brief`, `Market & Model`, `Lineups & Venue`, `Provenance & Share` + `.ics` download).
5. **Phase E — Expanded `The Edition` & `Stats & Table Intel`**: Implement the Lead Story hero, 3-col picks, Desk/Night Owl split, Continuous Game Brief reader, clean Post-Game Debriefs, and interactive League Standings tables with cutlines + `Tonight ⤢` links.
6. **Phase F — Optional V2 Polish (Deferred)**:
   - **Couch Mode (`F` key)**: Chrome-free 2×2/3×2 wallboard of pinned `My Slate` games (builds on May 21 `iPad Ambient Mode Spec`).
   - **Morning-After Catch-Up Auto-Mode**: Auto-adapts past/all-Final dates to surface Pick'em final scorecard + Top 3 Amnesty Debriefs + Spoiler-Safe blind replay picks (RUWT Defense #4, pull-only).
   - **Printable Broadsheet (`@media print`)**: Pure-CSS 2-column ink-friendly print layout of tonight's slate, channels, Pick'em sheet, and briefs.

---

## 7. Addendum — Confirmed Rulings & Scout Gate C/D Lock-In (2026-11-30)

This addendum reconciles the handoff above with `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` (sections 3a–3f) and records the owner rulings locked in on 2026-11-30 after `6e5a2c4`. **Status: READY, NOTHING BUILT** (no source files changed).

### 7.1 Spatial Desk Rulings Confirmed (superseding earlier draft details above)
- **Palette & WCAG (`Phase A`):** Daylight Broadsheet ships live as the default (`[data-theme]` + `--team-light`/`--team-dark`, first paint follows `prefers-color-scheme`, masthead toggle in the same commit; Evening Dark `#121210` retires indigo). Failing light-mode tokens (`--must`, `--caution`, `--discovery`) are darkened minimally along their own hue until quantised hexes clear `>= 4.5:1` on `bg`/`card`/`card2`; `--edge-strong` is derived by the existing rule in `src/Palette.fs` to clear `>= 3.0:1`. Pairwise CIE76 `distinguishable` (`choosePair`) stays on light surfaces (falling back to plain text `None`, never an invented colour).
- **Typography (`Phase A`):** System Georgia stack added as a 3rd `Typography.Font` case (Chakra Petch kept until told otherwise).
- **Masthead & View Modes (`Phase B`):** Evolve `de8f2c7`'s existing compact `header.masthead` in place (do not rewrite from scratch). View modes resolve to **Option 1** (label-only, zero extra fetches): `By Sport` (`"sport"`), **`By Window`** (`"time"`, was `By Time`), **`By Network`** (`"tv"`, was `TV Guide`; zero `"TV Guide"` occurrences in `src/`, `site/`, `scripts/`). Separate single-concern refactor promotes the `17 / 19 / 21 ET` hour literals into named constants in `src/Editorial.fs` (`EARLY_EVENING_ET_HOUR = 17`, `PRIME_START_ET_HOUR = 19`, `NIGHT_OWL_ET_HOUR = 21`; the prototype's 9:30 PM ET is not adopted).
- **4-Lens Workspace & Controls (`Phase C`):** Confirmed as superseding the 2026-11-27 one-page ruling (`render-check.mjs` lines 115–119 updated with Rule 90 proofs). `?lens=` is shareable and back/forward aware (overrides `localStorage`; live games never auto-switch lenses). Spoiler Shield defaults off and persists in `localStorage` inside `try/catch`. `⌘K` searches decoded games (team, sport, venue, network, `OTA`), the 4 lenses, and live tennis draws.
- **Dossier (`Phase D`):** Hide empty sub-blocks (no `"not published"` placeholder); `< 640px` full-screen sheet, `640–1023px` slide-over; closing clears `?game=` via `history.replaceState` while keeping `?date=` and `?lens=`.
- **Edition & Standings (`Phase E`):** Real decoded standings feeds only (audit `src/Standings.fs` first; no placeholder tabs). Lead story is deterministic and never a composite score (1. live with active named `Attention` condition -> 2. other live, free OTA before paid then national TV -> 3. upcoming, free OTA / national TV / earliest -> 4. final, most recent with debrief). Debrief + sparkline are Final-only (ADR-002 Amnesty) and masked by Spoiler Shield. Phase F stays deferred.

### 7.2 Scout's Pick — Gate C: Matchup Clash (Owner Ruling, 2026-11-30)
Supersedes the legacy client's `deviation >= 0.25` rule, which was measured in `outbox/gate-c-probe-latest.json` (`6e5a2c4`) to fire on **0 of 30 NBA teams** (`maxDeviation = 0.0852` PPG allowed / `0.0981` PPG for) and **0 of 32 NHL teams on PK%** (`maxDeviation = 0.2429`), while `stats.nba.com/leaguedashteamstats` fails (`520` via relay, `45s` timeout direct from runner).

- **Live relay sources (both verified HTTP 200 through `field-relay-nba`):**
  - **NBA:** `/espn-standings/basketball/nba/standings` (30 teams; `avgPointsFor`, `avgPointsAgainst`, `gamesPlayed`; attributed `(ESPN)`).
  - **NHL:** `/nhl-stats/team/summary` (32 teams, newly allow-listed and deployed on the relay; `powerPlayPct`, `penaltyKillPct`, `gamesPlayed`; attributed `(NHL.com)`).
- **Qualification rule (Matchup Clash — better copy, fewer single-team repeats):**
  - **NBA:** Top-5 `avgPointsFor` vs. Top-5 `avgPointsAgainst` (*strength vs. strength*) **or** Top-5 `avgPointsFor` vs. Bottom-5 `avgPointsAgainst` (*strength vs. weakness*).
    - Copy format: `"<Team A>'s #<R> offense (<X> PPG) against <Team B>'s #<R> defense (<Y> PPG allowed) (ESPN)"`.
  - **NHL:** Top-5 `powerPlayPct` vs. Top-5 `penaltyKillPct` (*strength vs. strength*) **or** Top-5 `powerPlayPct` vs. Bottom-5 `penaltyKillPct` (*strength vs. weakness*).
    - Copy format: `"<Team A>'s #<R> power play (<X>%) against <Team B>'s #<R> penalty kill (<Y>%) (NHL.com)"`.
  - **Early-season noise guard (internal, not printed in copy):** require at least one team in the clash to sit `>= 1.5σ` from the league mean (or `gamesPlayed >= 10`).
- **Honest states (matching Gate B's `Milestones.Feed` pattern):**
  - Feed `NotRead` or `Failed` -> `Unanswerable` with the reason (never a false `DoesNotQualify`).
  - Non-NBA/NHL sports -> `DoesNotQualify` (`"stat clashes are measured for NBA and NHL only"`).
  - No composite score; strictly factual ranks and averages (ADR-002 clean).

### 7.3 Scout's Pick — Gate D: Tournament Stakes (Owner Ruling, 2026-11-30)
Supersedes `Scout.gateWorldCup` (`"Gate D — World Cup MD2/MD3 stakes"`), which would otherwise stay permanently `Unanswerable` until the 2030 World Cup. Gate D becomes **general Tournament Stakes**, covering **both** categories:

1. **Standalone tournament competitions (answerable today from `Game.Sport`, zero new feeds):**
   - `FACup`, `EFLCup`, `EFLTrophy`, `UEFAChampionsLeague`, `UEFAChampionsLeagueQualifying`, `UEFAEuropaLeague`, `UEFAEuropaLeagueQualifying`, `UEFAEuropaConferenceLeague`, `UEFAEuropaConferenceLeagueQualifying`, and `FIFAWorldCup` -> `Qualifies`.
2. **In-league tournament games (all NBA Cup games — group play and knockout — plus future observed stages such as CFP/Bowls):**
   - When `Game.Note` carries an explicit tournament marker (e.g. NBA Cup) -> `Qualifies`.
   - When `Game.Note` is `None` on a sport with an embedded in-league tournament (e.g. `NBA` today, since `/context/date` does not populate `note` yet) -> `Unanswerable` (never a false `DoesNotQualify`).
   - All other non-tournament regular-season sports (`EPL`, `LaLiga`, `Bundesliga`, `SerieA`, `Ligue1`, `NHL`, `MLB`, `NFL`, `MLS`, `WNBA`, `AFL`, `AFLW`, `CFL`, `IPL`, `UFL`) -> `DoesNotQualify`.
- **Gate 0 interaction:** unchanged — national-only tournament broadcasts are still vetoed as easy to find, while local/RSN/ESPN+ tournament games (including local-TV NBA Cup group play) qualify for Scout's Pick.
- **Cross-repo follow-up (`field-relay-nba`):** surface ESPN's `competitions[0].notes[0].headline` onto `/context/date` `note` so live NBA Cup games trip Gate D automatically (probe a real NBA Cup date first to confirm the exact ESPN string).

### 7.4 How Gate C & Gate D Fit the Phased Rollout
- Both gates are **orthogonal** to Spatial Desk Phases A–E (touching `Scout.fs`, a new Gate C module, `Program.fs` feed fetch for Gate C, `Suite.fs`, and `mutations.mjs`), and directly enrich **Lens 2 (`The Edition`)** (`#panel-scout-pick` and `#panel-deep-cuts`) in Phases C and E.

