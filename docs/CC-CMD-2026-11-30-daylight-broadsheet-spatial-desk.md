# Claude Code Command — Daylight Broadsheet and the Spatial Desk (READY, NOTHING BUILT)

**Branch:** main, direct commits, no feature branch, no PR
**Repo:** field-tonight
**Filed:** 2026-11-30, from the Antigravity handoff `outbox/` (commit 56445dc) and the prototypes in `docs/prototypes/` (731f6cf), checked against HEAD
**Confidence gate:** `node scripts/confidence.mjs` >= 95 before every commit; `outbox/.trigger-gate-run` for the browser row
**Status: READY, NOTHING BUILT.** The owner's instruction was "get this fully ready without building anything". No source file was changed to produce this document. Building starts when the owner says go, from Phase A, after the decisions in section 3 are made.

## 1. The handoff against HEAD (it inspected `ca1bd8c`; HEAD is 31 commits later)

Every row below was measured or read at HEAD on 2026-11-30, not carried over (Rule 72, Rule 79).

| handoff says | HEAD says | consequence |
|---|---|---|
| "9+ stacked horizontal bars, ~600px, above the first card" | First card top is **322px at 1280, 314px at 1000, 445px at 390** (real Chromium, fixtures, `scratchpad/chrome-probe.mjs`). Above it: `header.masthead` 64px, `#jump-bar` 35px, `#panel-attention` 31px, `#my-slate` 19px. | A unified masthead ALREADY landed: `de8f2c7`, by the owner, "Consolidate homepage chrome into unified masthead while preserving original palette" (it also changed `render-check.mjs`, `AmbientView.fs`, `Program.fs`, `Scoreboard.fs`). **Phase B is partly done.** What remains of it is the 1-line live ticker, moving telemetry to a quiet footer with the loud failure banner, and the By Window rename. |
| "lines 99-103 of render-check assert no tab strip and 7 stacked sections" | Now line 115 (`it is ONE page: no tab strip and no surface tabs`) and lines 118-119 (`the seven sections are all shown, in order, top to bottom`). | Phase C must change exactly these, with a recorded ruling (section 3, D3). |
| "palette is `#060514 / #0b0920 / #0e0c24`" | Confirmed: `Palette.fs` lines 85-87 (`bg`, `card`, `card2`). `de8f2c7` kept it on purpose ("preserving original palette"). | Phase A is the first palette change; nothing has started it. |
| "`teamTint` lifts lightness against a dark card2" | Confirmed: `Palette.fs` `teamTint` derives against `card2` (`lift (l + 0.01)` up to 0.97, from `max l0 0.35`), measured against the hex after quantisation. | The change is a surface parameter (`teamTintOn`), as the handoff says; the existing rows (Suite ~4017-4060, "clears AA ON THE CARD") must run on both surfaces. |
| "Typography: closed 2-font union; build-site asserts /DM Sans/" | Confirmed: `Typography.fs` `ChakraPetch \| DmSans`, `allFonts`; `build-site.mjs` line ~86 `if (!/DM Sans/.test(scoreFont))`. `fonts/` holds `chakra-petch-600.woff2`, `-700.woff2`, `dm-sans-variable.woff2`. | An editorial serif is a THIRD font: the union, `allFonts`, `fontFamily`, the build assertion and (if self-hosted) `fonts/` change together. |
| "Spoiler Shield: new" | A spoiler mode EXISTS: `Scoreboard.fs` ~1457 `is-spoiler-free`, `#sb-spoiler-toggle` ("Hide scores"), per-card Reveal. | Phase C upgrades it (ribbon, masks in rail/slate/dossier, debrief and sparkline hiding); it is not new. |
| "`?game=` deep link" | `Program.fs` ~844 already reads `queryParam "game"`; the cards already copy `?date=&game=` links. | The dossier reuses it. |
| "TV Guide appears in Scoreboard.fs and site/index.html" | `Scoreboard.fs` lines 589, 1469, 1545 and **`render-check.mjs` 307, 315, 320** (not `site/index.html`). | The rename touches the F# and the browser check together. |
| legal claims (trademark owner, patent numbers and expiry, EPG prior art) | NOT verifiable here and not verified. | Per Rule 45 no legal assessment is made: the rename is the owner's ruling and is built; the legal text is recorded as inherited and for human review. |

## 2. Two defects in the handoff's own token table (found by computing WCAG, `node` over the hex values)

The handoff requires text >= 4.5:1 and `--edge-strong` >= 3.0:1 on every surface it lands on. The table as written fails both:

- **Daylight text colours on `card2` (#ebe5d8) and `bg`:** `--must #9a6700` 4.28 on bg / 3.88 on card2; `--caution #b45309` 4.41 / 4.00; `--discovery #0f766e` 4.36 on card2. `--text`, `--dim-text` (5.01 / 5.70 / 4.54), `--watch`, `--red`, `--violet` pass. The whole Evening Dark text set passes.
- **`--edge-strong`:** Daylight `#b9af9c` is 1.91 / 2.17 / 1.73 on bg / card / card2; Evening Dark `#545047` is 2.34 / 2.17 / 1.96. Both fail 3.0.

Smallest same-hue corrections found (proposals, each needs the owner's yes; D1): must `#8b5d00` (5.04 / 5.73 / 4.57), caution `#a54c08` (5.07 / 5.77 / 4.60), discovery `#0e716a` (5.14 / 5.85 / 4.66), light edge-strong `#908266` (3.31 / 3.77 / 3.00), dark edge-strong `#716c60` (3.59 / 3.33 / 3.01). The repo ALREADY derives `edgeStrong` by rule (`Palette.fs` ~142-160, "the darkest point on the ... "), so the real fix is to derive both themes' edge from the same rule rather than hand-pick a hex.

## 3. Decisions the owner makes before Phase A (answer in the order asked)

- **D1.** Accept the section-2 corrections (derive edge-strong by the existing rule; darken must, caution, discovery minimally)? Or give different values.
- **D2.** Editorial serif: system Georgia (no file, but a third `Font` case) or a self-hosted serif (a `fonts/` file and a build assertion). Chakra Petch: keep for labels, or drop (the handoff offers "swap Chakra Petch for the editorial face").
- **D3.** `CLAUDE.md` records the 2026-11-27 owner ruling "one page, no tab strip". The handoff replaces it with four lenses. Confirm in writing that the 4-lens desk SUPERSEDES it (this becomes the recorded ruling in the Phase C session doc and in `CLAUDE.md`; `render-check.mjs` lines 115 and 118-119 change with it, with a deliberate break for each new check).
- **D4.** Scope of Phase B now that the masthead exists: do only the remainder (ticker, telemetry footer with the loud failure banner, By Window), or also re-do the masthead as the handoff's Left/Center/Right layout?
- **D5.** Phase F (Couch Mode, Morning-After auto-mode, print stylesheet): deferred as the handoff says, confirm.

## 3a. Owner rulings, 2026-11-30 (recorded from the question prompt; supersede the open questions in section 3 where they overlap)

| Question | Ruling |
|---|---|
| Where commits land | `main`, direct (field-tonight CLAUDE.md) |
| D1 (token corrections) | Darken same hue, minimally, measured on the quantised hex; derive edge-strong by the existing rule in `Palette.fs`. The new hexes are listed in the Phase A outbox for owner sign-off. |
| D2 (serif) | System Georgia stack. `Typography.Font` gains a third case; the "two fonts only" comment is amended in the 2026-10-08 style. Georgia's presence on target devices is NOT measured. **Chakra Petch keep-or-drop: not answered, keep until told.** |
| D3 (supersede one-page ruling) | "The 4-lens workspace is the superseding option." Phase C may replace `render-check.mjs` lines 115 and 118-119. Quoted in `outbox/cc-session-2026-11-30-spatial-desk-v2-rulings.md`. |
| Theme mechanism | `[data-theme]` + custom properties (`--team-light` / `--team-dark`); first paint follows `prefers-color-scheme`. |
| Dark palette | Evening Dark (#121210 family) REPLACES the indigo. |
| By Window boundaries | Reuse the existing night-owl constant (grep it; do not define a second); Prime derived from it. |
| D4 (Phase B scope), D5 (Phase F) | **Not answered.** Default: do only the remainder of the masthead (ticker, telemetry footer with loud failure banner, By Window); Phase F stays deferred as the handoff says. |

## 3b. Additional probe findings folded in from the superseded `CC-CMD-2026-11-30-spatial-desk-v2.md` (BUILD-ON-A: one CC-CMD, not two)

- `Palette.` consumers that Phase A touches: Desk 3, Lineups 4, LineupsView 2, Scoreboard 7, **TeamColours.fs 4** (not in the handoff's file list), Typography 2, Suite 18. Sealed single `Token` values mean two themes is a type change.
- No global keyboard handler exists. `keydown` appears only in `PickemView.fs:211` and as `stopPropagation` guards on `<details>` (`DebriefView.fs:48`, `Scoreboard.fs:542,792,1026`). Keys 1-4, `[`/`]`, Cmd/Ctrl-K, Escape are all new.
- Dark-theme regression guard for Phase A: the `:root` block `build-site.mjs` emits for the dark theme, before versus after, must `diff` empty if the old indigo were kept; since the indigo is retired (ruling above) the guard becomes: every Suite row that named an indigo hex is rewritten on purpose, and the list of rewritten rows is in the outbox.
- Lens-to-section map: Board = `panel-attention`, `panel-scoreboard`, `panel-draw`; Edition = `panel-field-pick`, `panel-scout-pick`, `panel-deep-cuts`, `panel-desk-note` + debriefs; Pick'em & Intel = `panel-pickem`, `panel-stats`, `panel-weather`; Watch Free & TV = `panel-watch-free` + `BroadcastView` buckets. Lenses hide with `hidden`, never remove nodes, so `render-check` can still read each section's text length.
- Data limit for Phase E: a league tab exists only for leagues with a decoded source, a captured fixture and a Suite row (UEFA Table v1 is the only one with a session doc). No placeholder tab (no fallbacks).
- Actions budget: CLAUDE.md records 90% consumed on 2026-08-16; not re-measured. Docs and outbox commits are free (`paths-ignore`).

## 3c. D4 ruling: Phase B scope (owner, 2026-11-30)

**Ruling:** evolve `header.masthead` in place; do not rewrite it. Keep `de8f2c7`'s compact masthead and prepare its flex slots (Left: brand + `.datenav`; Center: reserved for Phase C's lenses; Right: Phase A theme toggle + compact `#status-drawer`). Three deliverables:

1. **Live ticker band** directly below `header.masthead`: lift `#live-now` (pulsing dot, guarded by `prefers-reduced-motion`), `#live-now-freshness`, `#live-now-refresh`, `#live-now-draws` out of `#status-drawer` into one `.live-ticker` strip. `#tennis-draw-picker` and `#live-now-drawer` stay in the drawer (or become quiet disclosures at the ticker's right end). Every existing id stays.
2. **Quiet telemetry footer + loud failure banner:** healthy `#decode-status`, `#schedule`, `#brief-coverage` move to a one-line monospace footer when `data-state="ok"`; a banner slot directly above `<main>` (first in visual and tab order under the header) surfaces `failed` or `warn` in `--red` / `--caution`; `failed` clears the cards (`render-check.mjs` sections B and E keep passing).
3. **`TV Guide` -> `By Window`** in `Scoreboard.fs` 589, 1469, 1545 and `render-check.mjs` 307, 315, 320; chronological evening buckets (Earlier, Live/NOW, Prime, Night Owl). Artifact: `grep -rn -i "tv guide" src site scripts` returns 0.

**Budget:** first `.desk-card` top <= 322px at 1280 and <= 445px at 390 (Playwright). **Out of scope for B:** lens switcher, Cmd/Ctrl-K, global My TV popover, Spoiler upgrades, Dossier. **Rule 90 proofs:** (1) mocked 500 -> banner above `<main>`, cards cleared; (2) revert the rename -> the grep check goes red; (3) `confidence.mjs` >= 95, paired `outbox/cc-session-2026-11-30-phase-b-*.md`, `gate-run.yml` triggered.

**Probed against HEAD before building (premises refuted or confirmed):**
- CONFIRMED: `#live-now`, `-freshness`, `-refresh`, `-draws`, `#tennis-draw-picker`, `#live-now-drawer`, `#decode-status`, `#schedule`, `#brief-coverage` are all inside `<details id="status-drawer">` (`site/index.html` ~1256-1286).
- **REFUTED: "the existing Night Owl hour constant".** None exists. `rg -i owl src/*.fs` finds only the journalism brief kind `NightOwl` and team names. The only time cut is the literal chain in `Scoreboard.timeWindowOf` (`h < 17`, `< 19`, `< 21`, else "Late Night (9 PM+ ET)"), hour-granular, so the handoff's "9:30 PM ET" is not representable by it.
- **CONFLICT: `By Window` already exists as `By Time`.** `timeWindowOf` already buckets chronologically (Afternoon, Early Evening, Prime Time, Late Night). What `TV Guide` actually renders is games grouped by **network** (`tvNetworksOf`, sorted by count), not by time. So the rename as written replaces a network grouping with a time grouping that `By Time` already provides, and the network grouping disappears (Lens 4's `BroadcastView` buckets cover access, not network names). Suite row `Scoreboard.tvNetworksOf splits multi-network stream strings cleanly` (Suite.fs ~4704) exists and would have to move or go.
- NOT SPECIFIED: the "Live / NOW" bucket needs a game-state test; `Earlier` has no counterpart among the current labels.

## 3d. By Window resolution (owner, 2026-11-30, after reading `Scoreboard.fs`): Option 1

Backend: zero extra calls. All three views regroup the same decoded `games: Game list` from one `/context/date/<date>` pull (verified by reading `renderAltView`, `Scoreboard.fs` ~1472-1520; no fetch in it).

| Mode key | Label | Grouping (existing code, unchanged) |
|---|---|---|
| `"sport"` | By Sport | `g.Sport` into `#desk` |
| `"time"` | **By Window** (was By Time) | `timeWindowOf`: Afternoon / Early Evening / Prime Time / Late Night / No Kickoff Time |
| `"tv"` | **By Network** (was TV Guide) | `tvNetworksOf`, by game count descending |

Consequences: three label strings change (`Scoreboard.fs` 1545 plus the comments at 589 and 1469) and the `render-check.mjs` references at 307, 315, 320. **No grouping logic changes**, so the `tvNetworksOf` Suite row stays. This **supersedes** the earlier 3c item 3 wording: the Live/NOW bucket, the "Earlier" bucket and the "reuse the Night Owl constant" instruction are dropped (that constant does not exist; see 3c). If the owner later wants a NOW bucket or a named hour constant replacing the `h < 17/19/21` literals, that is a separate change. Artifact unchanged: `grep -rn -i "tv guide" src site scripts` returns 0. Option 2 (flat chronological By Time plus a separate By Window) was considered and not chosen.

Status: recorded from the owner's recommendation; building has NOT started ("no building yet").

## 3e. Evening-hour boundaries: one source of truth (owner clarification, 2026-11-30; re-probed)

Probed at HEAD: no named night-owl constant exists. The ET hour cuts live as literals in two places: `Scoreboard.timeWindowOf` (`h < 17`, `< 19`, `< 21`, else Late Night 9 PM+) and `Editorial.buildStayUpSignal` (`etHour < 19 && etHour >= 4 -> None`, i.e. active 19:00-03:59 ET; doc comment at Editorial.fs:107). `buildStayUpSignal` has two callers (`Scoreboard.fs:1826`, `AmbientView.fs:137`). Suite rows pin it: Suite.fs 5103 ("None before 19:00 ET ... verdict at 21:00 ET"), 5108-5110, 5516, 5521. Compile order is Editorial.fs (line 52) before Scoreboard.fs (57) and AmbientView.fs (60), so a constant defined in Editorial.fs is visible to both.

**Ruling to build (pending "go"):** promote the literals, behaviour-preserving:
`EARLY_EVENING_ET_HOUR = 17`, `PRIME_START_ET_HOUR = 19` (shared with the Stay-Up gate), `NIGHT_OWL_ET_HOUR = 21`. The prototype's 9:30 PM ET is NOT adopted (the code is hour-granular).

**Scope notes:** (a) This edits `Editorial.fs`, which Phase B's file list did not name; it is a refactor and the owner's clarification authorises it, so it gets its own commit (single-concern) with `buildStayUpSignal`'s Suite rows as the guard. (b) Not stated, left alone: the Stay-Up upper bound `etHour < 4` stays a literal because it is not a window boundary; the duplicate private `etHourAt` in `Scoreboard.fs:1806` and `AmbientView.fs:43` (and `etHourJs` at 576) is adjacent duplication, noted for a separate change, not touched. (c) Rule 90 proof: change `PRIME_START_ET_HOUR` to 20 and require the 19:00 Stay-Up rows and a new `timeWindowOf` row at 19:00 to go red.

## 3f. Phase rulings (owner, 2026-11-30). These bind the phases; "pending go" still applies, nothing is built.

**All phases.** Check Actions usage before each phase (record the number in that phase's outbox). `confidence.mjs` + `verify.yml` on every commit; the sharded `mutation-run.yml` runs once at the END of each phase, not per commit.

**Phase A.** (1) Commit directly; the derived hexes are listed in the Phase A outbox, not pre-approved (Suite proves >= 4.5 text and >= 3.0 edge on every surface). (2) Rewrite every Suite row and mutation anchor that names an indigo hex in the same commit; list each in the outbox. (3) Keep the pairwise CIE76 `distinguishable` floor (`choosePair`) on light surfaces; try published primary/alternate pairs; if two dark clubs still collide, fall back to plain text (`None`), never an invented colour. (15) Daylight Broadsheet ships live as the default, with `prefers-color-scheme` and the masthead toggle in the same commit, both themes asserted in `render-check.mjs`; no dark-default flag.

**Phase C.** (4) `?lens=` in the URL, shareable, back/forward aware; no `localStorage` override when `?lens=` is present. (5) Honour `?lens=`; otherwise Lens 1; a live game never switches the lens (the ticker surfaces it). (6) Spoiler Shield defaults off and persists in `localStorage` inside try/catch (a reload during a tape-delay watch must not spoil). (7) Cmd/Ctrl-K scope: decoded games (team, sport, venue, network, `OTA`), the four lenses, live tennis draws; no brief or standings full-text.

**Phase D.** (8) Hide an empty sub-block; hide the Lineups & Venue tab only when a game has neither lineup nor venue/weather; no "not published" placeholder. (9) Under 640px a full-screen sheet; 640-1023px a slide-over (max width about 2xl). (10) Closing the Dossier clears `?game=` via `history.replaceState`, keeping `?date=` and `?lens=` (the pattern at `Scoreboard.fs:1372`); sharing is the Copy link button in Provenance & Share.

**Phase E.** (11) Real decoded sources only; no placeholder tabs. (12) Lead story, deterministic and never a composite score: 1 live game with an active named condition (`Attention.conditionsFor`); 2 other live game (free OTA before paid, then national TV); 3 upcoming (free OTA, national TV, earliest start); 4 final (most recent with a debrief, for past or all-Final slates). (13) Debrief and sparkline are Final-only and masked by Spoiler Shield.

**Verified while recording (so these rulings rest on code, not memory):** ADR-002 `Defense 4: Amnesty Zone` exists (`jubilant-bassoon/docs/ADR-002-CONTEXT.md:95`, begins when state is final or post). `Standings.fs` exists. `Broadcast.fs` persists My TV in `localStorage` with the safe read/write pattern the Spoiler state should copy; `Pickem.fs` the same. **Caveats not confirmed:** (a) the `/espn-standings/` route is referenced in `Program.fs:29` for `soccer/eng.1` only, so "any other decoded standings feed" may be empty at launch; Phase E's first task is to list which leagues `Standings.fs` really decodes. (b) I did not read how My Slate persists; the Spoiler change copies `Broadcast.fs`, not My Slate.

## 3g. Handoff reread (`outbox/handoff-2026-11-30-spatial-desk-redesign.md`, 166 lines): what it says that the rulings above do not yet cover

1. **BLOCKER for Phase E "Tonight's Matchup Splits"** (handoff 3.5: Records, 5v5 xGF%, Special Teams, Venue Split, Off/Def Rtg). `outbox/cc-session-2026-11-30-scout-gate-c-probe.md` measured on 2026-11-30 from a runner: `/nba-stats/leaguedashteamstats` returns HTTP 520 after ~41 s (three parameter sets), `/nhl-stats/team/powerplay` returns 403 `path not allowed`, and `/nhl/v1/standings/now` has no special-teams or possession field. **There is no live source for those stats.** Per the no-placeholder and no-fallback rules this component cannot be built from feeds today; only the splits that can come from decoded data (records from standings, venue from the game, weather) are buildable. Unblocking needs an owner decision recorded in that doc (relay allow-list change in field-relay-nba, a runner-built snapshot, or drop the cards). Phase E must name which cards ship; "NBA table" and "Off/Def Rtg" must not be promised.
2. **The handoff still lists the view control as `By Sport | By Time | By Window`** (3.2), three modes where `By Window` replaces `TV Guide`, and `Earlier / NOW / Prime / Night Owl` windows. The owner's later ruling (3d) is `By Sport | By Window | By Network`, labels only, which drops that wording and the NOW bucket. The handoff is older than the ruling; the ruling wins. Likewise "Night Owl · After 9:30 PM ET" (3.4) loses to 3e (21:00 ET, hour-granular).
3. **Handoff 4.2 says rename `TV Guide` in `site/index.html`.** Measured: it is not there (only `Scoreboard.fs` and `render-check.mjs`). It also asks for the title "Tonight's Windows"; under 3d no such title exists. Open: is "Tonight's Windows" wanted as a heading anywhere? Default: no.
4. **New items not in the CC-CMD phases:** filter pills `All | Live | Watchable on My TV | My Slate` (3.2; the code has its own chip set and `My Slate` strip at `Scoreboard.fs` ~1677: reconcile in Phase C); a 2px red top border on live cards; `Scout's Pick` should carry `Milestones.fs` context (3.4); ticker shows My Slate pinned count and Export `.ics` (3.1); rail has Download `.ics` for My Slate (3.3). 
5. **Win probability bar is buildable:** `Desk.winProbabilityFrom` (`Desk.fs` ~1656) already returns a three-way shape for soccer from moneylines; `CardForecast.fs` reads it. Passive market data, consistent with the Patent Defense record the handoff cites.
6. **Cited but not read here:** Drive doc `1wc2J1c3WwpLRG0H2H_tGU0t9r1jkPYiHoiJI0A7s5zk` (Patent Defense Decision Record) and every legal claim in 4.2-4.3. Per Rule 45 no legal judgement is made; they are inherited and need a human.

## 3h. Handoff addendum (section 7, `e76f09c`) checked; correction to 3g item 1

Read in full and checked against the repo and the relay source (2026-11-30):
- CONFIRMED: `e76f09c` is on `origin/main`. `outbox/gate-c-probe-latest.json` has `gateRuleReach` with NBA `avgPointsAgainst` maxDeviation 0.0852 and `avgPointsFor` 0.0981 over 30 teams, reaching the 0.25 gate 0 times, and ESPN NBA standings read HTTP 200 through the relay (165,094 bytes). `Scout.fs` `gateStatAnomaly` (line 269) and `gateWorldCup` (273) exist as described. `Game.Note` exists (`Desk.fs` 792, decoded from `"note"` at 1176). `Desk.Sport` has `FACup`, `EFLCup`, `EFLTrophy`, the six UEFA cases, `FIFAWorldCup`, `NBA`.
- CONFIRMED IN SOURCE, NOT IN DEPLOY: `field-relay-nba/src/index.js:488` has `/team/summary` in the `/nhl-stats` allow-list on `origin/main`. This sandbox cannot reach the relay (curl returned 000), so "deployed and HTTP 200 through the relay" for `/nhl-stats/team/summary` is **unverified here**; the committed probe read the NHL paths DIRECT from a runner, not through the relay. First task of any Gate C build: one runner read of the relay route, artifact committed.
- **Correction to 3g item 1:** NHL special-teams data is no longer "no live source" (the relay now allow-lists `/team/summary`; probe shows 32 rows from the NHL host). Still no source for: NBA Off/Def Rating (stats.nba.com 520; ESPN points for/against are a different measure and must be labelled PPG, not rating), and 5v5 xGF%. So Phase E's matchup-splits can include NHL PP%/PK% and NBA PPG for/against, with their rank copy from section 7.2, and must NOT include Off/Def Rtg or xGF%.
- Gate C and D (section 7.2, 7.3) are separate work from Phases A-E (touch `Scout.fs`, `Program.fs`, `Suite.fs`, `mutations.mjs`). Not built; each needs its own session doc. Gate D's NBA branch stays `Unanswerable` until field-relay-nba populates `note` from ESPN (not done; relay change, own CC-CMD per BUILD-ON-A after searching existing ones).

## 3i. Phase E blockers resolved (2026-11-30, live relay captures + strict decoders)

Both Phase E blockers from 3g/3h are now resolved:

1. **League Table Switcher (`Standings.fs` coverage):** Five live relay routes were probed HTTP 200 on 2026-11-30, captured under `test/fixtures/`, and backed by strict decoders in `src/Standings.fs` (missing stat, duplicate team, and empty list all refused with named errors) plus counterexample-backed rows in `src/Suite.fs`:
   - **EPL** (`/espn-standings/soccer/eng.1/standings`, existing `Standings.fromString`, 20 clubs)
   - **UEFA Champions League** (`/espn-standings/soccer/uefa.champions/standings`, `test/fixtures/standings-ucl-2026-11-30.json`, 36 clubs via `Standings.fromString`; UEL/UECL share the same decoder)
   - **NBA** (`/espn-standings/basketball/nba/standings`, `test/fixtures/standings-nba-2026-11-30.json`, 30 teams across East/West via `Standings.nbaFromString`)
   - **NHL** (`/nhl/v1/standings/now`, `test/fixtures/standings-nhl-2026-11-30.json`, 32 teams via `Standings.nhlFromString`)
   - **MLS** (`/espn-standings/soccer/usa.1/standings`, `test/fixtures/standings-mls-2026-11-30.json`, 30 teams across East/West via `Standings.mlsFromString`)
   - **NHL Special Teams** (`/nhl-stats/team/summary`, `test/fixtures/nhl-team-summary-2026-11-30.json`, 32 teams via `Standings.nhlSummaryFromString` — also reused by Gate C)
2. **Tonight's Matchup Splits scope (no placeholders, no dead feeds):** NBA Off/Def Rating (`stats.nba.com/leaguedashteamstats` 520/timeout) and NHL 5v5 xGF% (`api.nhle.com/team/shotshares` 500) are **explicitly dropped** from Phase E. Matchup Splits ships strictly with live decoded metrics:
   - **NHL:** Records + L10 + Streak (`nhlFromString`), Special Teams `PP%` / `PK%` and `GF/G` / `GA/G` (`nhlSummaryFromString`, attributed `(NHL.com)`).
   - **NBA:** Records + L10, `PPG For` / `PPG Allowed` / `Point Diff` (`nbaFromString`, explicitly labeled **PPG**, never Rating, attributed `(ESPN)`).
   - **EPL / UEFA / MLS:** Table rank, `PTS`, `GD`, `GF/GA`.
   - **Outdoor games:** Venue & Weather (existing `Weather.fs`).

## 3j. Phase E done-condition addition (from reviewing `c277cf5`)

The four decoders added in `c277cf5` (`nbaFromString`, `nhlFromString`, `nhlSummaryFromString`, `mlsFromString`) have counterexample Suite rows but **no mutation-table entries** (deliberately deferred to save Actions budget). Phase E is not done until `scripts/mutations.mjs` has entries for each (break the decoder's strictness: zero-for-missing, empty-array-as-empty-list, duplicate-team accepted, sort order) and the end-of-phase sharded `mutation-run.yml` shows every new entry CAUGHT in `outbox/mutation-latest.json`. Rule 90: a check that has only passed has proven nothing.

## 3k. BUILD STATUS (2026-12-01; each line names the commit's outbox doc, nothing here is a claim without one)

| Piece | State | Evidence |
|---|---|---|
| Phase A: Daylight default, Evening dark, toggle, per-theme tints | DONE, live, mutation record 507/507 CAUGHT | `cc-session-2026-11-30-phase-a-palette-dual-theme.md` |
| Phase B: hour constants, By Window / By Network, ticker, footer, failure banner | DONE, live; mutation entries in the pending run | `cc-session-2026-11-30-phase-b-masthead-ticker-footer.md` |
| Gate C (matchup clash) and Gate D (tournament stakes) | DONE, live; the NBA Cup branch waits on the relay serving `note` | `cc-session-2026-11-30-scout-gates-c-and-d.md` |
| Phase C: four lenses, `?lens=`, keys 1-4 | DONE | `cc-session-2026-11-30-phase-c-lenses.md` |
| Phase C: page-wide Spoiler Shield | DONE | `cc-session-2026-12-01-phase-c-spoiler-shield.md` |
| Phase C: command palette | DONE | `cc-session-2026-12-01-phase-c-command-palette.md` |
| Phase C: global My TV bar; filter pills `Watchable on My TV` and `My Slate`; Lens 4's Included / Requires buckets | DONE | `cc-session-2026-12-01-phase-c-my-tv-and-pills.md` |
| Phase D: inspector rail preview and slide-over Dossier (`#inspector-drawer`, `[` `]`, four sub-tabs) | DONE (leftovers built 2026-12-01: Quick Pick'em, tap-a-card below 1024 px, venue weather); NOT built: the rail's pinned list with `.ics` | `cc-session-2026-12-01-phase-d-dossier.md`, `cc-session-2026-12-01-phase-d-leftovers.md` |
| Phase E part 1: standings switcher (NBA, NHL, MLS, EPL, UEFA) with the UEFA cutlines and Tonight pills; mutation entries for the four standings decoders | DONE | `cc-session-2026-12-01-phase-e-standings-tables.md` |
| Phase E part 2a: the Edition (lead hero, 3-column picks spread, Desk & Night Owl, continuous reader with sport filter, Final-only debriefs, five filter pills) | DONE (596 of 596 mutations recorded CAUGHT, run 46580211248) | `cc-session-2026-12-01-phase-e-edition.md` |
| Phase E part 2b: Tonight's Matchup Splits in the Dossier (NBA record/L10/PPG/PPG allowed/diff; NHL PP%/PK%/GF/GA) and "In the standings" (NHL record/L10/streak; MLS, EPL, UEFA rank, record, GD, points, GF-GA); Venue weather is in the Dossier | DONE | `cc-session-2026-12-01-phase-e-matchup-splits.md`, `cc-session-2026-12-01-standings-splits.md` |
| Relay: populate `note` from ESPN `notes[0].headline` | DONE (NBA only): relay CC-CMD-2026-12-01-game-note-from-espn-competition-notes, deployed, 65 existing rows backfilled, `/context/date/2026-11-27` serves "NBA Cup - Group Play" on 11 of 11 NBA rows | field-relay-nba `outbox/cc-session-2026-12-01-game-note-nba-cup.md` |
| EFL leagues, Golazo, US listings overlay (CC-CMD-2026-12-01-efl-streaming-listings Parts 1-4) | DONE and live; Golazo EFL title-format fixture waits for the 2026-12-03/05 captures | `cc-session-2026-12-01-efl-part1-leagues.md` .. `efl-part4-wiring.md` |
| Scout: streaming-only broadcast class (owner ruling) | DONE | `cc-session-2026-12-01-efl-part2-golazo.md` |
| Scout Gate F table stakes (within six points of any line ESPN's table states) and three-way level read for Gate E | built; 16 new mutations CAUGHT locally; awaiting the sharded run and the live Deep Cuts probe | `cc-session-2026-12-01-table-stakes.md` |
| Zones from the feed (3l; row added 2026-12-05): the seven single-table soccer leagues' dashed lines are the feed's own zone notes, with two named refusals | BUILT, deployed (`1772a5e`; verify 47470479816, deploy 47471037360) and read on the live page 2026-12-05: the probe's seven single-table leagues AGREE with the relay's own bodies (run 47475765032); the three lines the feed draws differently from before (UEFA after 16, the Championship after 8, La Liga around rank 10) were ruled `Keep as drawn` (owner, 2026-12-05, 3l) | `cc-session-2026-12-05-zones-from-the-feed.md` |
| Zones from the feed, MLS (two conference tables, `Standings.zoneTablesFromString`, `Tables.ofMls`): each conference draws the lines its own notes make (after 7 and 9 in the 2026-11-30 capture) | BUILT, deployed (`9145d5f`; verify 47475068231, deploy 47475621910) and read on the live page 2026-12-05: two conference tables of 15 rows, lines after 7 and 9 in each, equal to the relay's own body (run 47475765032) | `cc-session-2026-12-05-zones-from-the-feed-mls.md` |
| `tonight-standings-lines-probe` (the deployed page's eight Standings tabs against the relay's own bodies: `scripts/tonight-standings-lines-probe.mjs`, `.github/workflows/tonight-standings-lines-probe.yml`) | BUILT and run live 2026-12-05: PASS, 8 of 8 leagues AGREE, 34 lines over 9 tables, `siteVersion` equal to the deployed commit (run 47475765032, started by the push trigger, record commit `6e8a869`; re-run by dispatch after a one-line wording fix, run 47477362833, PASS, `siteVersion` `b01cb21`); self-test pinned to the real captures and to `Tables.fs`, 17 of 17 breaks caught | `cc-session-2026-12-05-standings-lines-probe.md` |
| Cross-sport consumers (Slices 1–4: `Nfl.fs`, `EspnSummary.fs`, `Fpl.fs`, `Soccer.fs`, `College.fs`; Serie A Milan/Inter exact-match; `?game=` percent-decoded deep links) | DONE and live (`23c0f29`): Serie A Dossier probe PASS (3/3 deep links), college Dossier probe PASS | `cc-session-2026-12-03-consumers-from-the-dossier-prototype.md` |
| CFBD ratings (`Cfb.fs`: Elo, SP+, FPI on Dossier and Stats card from `/v2/games?sport=cfb`) | DONE and live (`ffa5ef0`, `73a87fd`, `c87bad0`): `tonight-cfb-dossier-probe` PASS | `cc-session-2026-12-04-cfb-board-capture.md` |
| Season Forecaster & UEFA (`SeasonForecast.fs`, `/fpl/fixtures`, UEL/UECL tabs, `/uefa/schedule/:slug` R2 producer + consumer, UEFA Knockouts bracket simulator) | DONE and live (`66e8203`, `e417158`, `601e5fb`, `8908887`, `a7c1ec4`): `tonight-deployed-probe` PASS, 3 of 3 UEFA tabs AGREE (`scoreline-poisson-v1`, run 47554470322) | `cc-session-2026-12-04-epl-season-forecast.md`, `cc-session-2026-12-04-uefa-league-phase-tabs.md`, `cc-session-2026-12-04-uefa-schedule-consumer.md`, `cc-session-2026-12-04-uefa-knockouts.md`, `cc-session-2026-12-05-uefa-deployed-check.md` |
| Phase F | deferred by ruling | |

Mutation table: `outbox/mutation-latest.json` (`2026-12-05T03:24:11Z`, `ok: true`) records **1106 of 1106 CAUGHT** (0 missing, 0 unknown).

## 3l. Zones from the feed (owner, 2026-12-05): Lens 3's dashed lines are the feed's own

**Ruling.** Asked to reply `zones from the feed` or `zones stay owner-stated`, the owner answered `Zones from the feed`: Tables reads its lines from the zone notes ESPN's standings entries carry, as Scout's table-stakes gate already does (`Stakes.linesOf`, the 2026-12-01 ruling in `cc-session-2026-12-01-table-stakes.md`). It REPLACES the standing that drew only the UEFA lines after ranks 8 and 24 and none for any other league (`cc-session-2026-12-01-phase-e-standings-tables.md`: "the one cutline the owner stated").

**What a line is.** A dashed line between two adjacent places whose zone names differ, compared lower-cased; the places with no note share one unnamed zone, so a line falls between a noted place and an unnoted one and never between two unnoted ones. One definition (`Stakes.linesOf`) serves the page and Scout's Gate F, and `Tables.fs` names no zone and no rank of its own. A feed that states no zone gets no line: the NBA, NHL and NFL captures carry no note, so those tables are unchanged.

**Built (`src/Tables.fs`, `soccerBody`).** Each single-table soccer feed is read twice by the two strict decoders (`fromString` for the rows, `zonesFromString` for the notes). Two refusals, both by name and neither a table drawn without its lines: notes that cannot be read (`zone notes: ...`), and a table whose feed order and rank order name different clubs (the lines would fall under the wrong ones). The seven arms (Premier League, UEFA league phase, Championship, La Liga, Bundesliga, Serie A, Ligue 1) take their `cut` from it.

**Built for MLS (`src/Standings.fs` `zoneTablesFromString`, `src/Tables.fs` `ofMls`; the commit after `1772a5e`).** MLS's feed is two conference tables. `mlsFromString` still reads the rows; the new `zoneTablesFromString` reads the notes of every table under the name the feed gives it, each held to what `zonesFromString` holds a single table to (the two now share one validator, `zoneTableDecoder`). `ofMls` joins them by conference name, and refuses by name, as the single-table arms do: notes that cannot be read (`zone notes: ...`), and a conference whose notes and rows do not name the same clubs in the same places (`<conference>: the zone notes and the rows do not name the same clubs in the same places, so the zone lines would fall under the wrong clubs`). `ofMls` now returns a `Result`; `build` is its only caller outside the suite.

| League | Lines after rank | Zones the feed names, in order (places) |
|---|---|---|
| Premier League | 4, 5, 17 | Champions League (4), Europa League (1), none (12), Relegation (3) |
| UEFA league phase | 8, 16, 24 | Qualifies for round of 16 (8), Knockout phase playoffs - seeded (8), - unseeded (8), Eliminated (12) |
| EFL Championship | 2, 8, 21 | Promotion (2), Promotion playoffs (4), Promotion Playoffs (2), none (13), Relegation (3) |
| La Liga | 5, 6, 7, 9, 10, 17 | Champions League (5), Europa League (1), Conference League qualifying (1), none (2), Europa League (1), none (7), Relegation (3) |
| Bundesliga | 4, 6, 7, 15, 16 | Champions League (4), Europa League (2), Conference League qualifying (1), none (8), Relegation playoff (1), Relegation (2) |
| Serie A | 4, 6, 7, 17 | Champions League (4), Europa League (2), Conference League qualifying (1), none (10), Relegated (3) |
| Ligue 1 | 3, 4, 6, 7, 15, 16 | Champions League (3), Champions League qualifying (1), Europa League (2), Conference League qualifying (1), none (8), Relegation playoff (1), Relegation (2) |
| MLS (each conference, 15 clubs) | 7, 9 in the East and in the West | Qualifies for MLS Cup Playoffs - Round One Best-of-3 series (7), - Wild Card Matches (2), none (6) |

Derived from the raw captures (`test/fixtures/standings-*.json`) by a script that shares no code with the page, then pinned by suite rows (each with a counterexample) and by the browser gate (`scripts/render-check.mjs`). Evidence, mutations and the live check: `cc-session-2026-12-05-zones-from-the-feed.md`.

**Where the feed differs from what was stated before (reported, not corrected).**
1. UEFA gains a third line after 16: the feed splits the play-off places into "seeded" (9-16) and "unseeded" (17-24). The earlier standing had lines at 8 and 24 only.
2. The Championship's second line falls after 8, not 6: the feed flags ranks 3-8 as playoffs, ranks 7 and 8 under a differently cased name. Scout's Gate F reads the same notes.
3. La Liga draws two lines around the lone "Europa League" at rank 10: the feed marks that one club on its own.

**Ruling on the three (owner, 2026-12-05).** Asked whether to keep these three lines as the feed draws them or to drop any, the owner answered `Keep as drawn`. All three stand: UEFA [8;16;24], the Championship [2;8;21], La Liga [5;6;7;9;10;17]. They are pinned by the suite, the browser gate and the probe's self-test, and were read on the deployed page the same day (probe runs 47475765032 and 47477362833). Dropping or moving one needs a new owner ruling; a code edit that does it is a regression against this one.

**The live page.** The suite and the browser gate read captures. `scripts/tonight-standings-lines-probe.mjs` (dispatch, or push `outbox/.trigger-tonight-standings-lines-probe`) presses each of the eight tabs on the deployed page and compares, per table, the row count and the places after which a dashed line falls with the same derived from the relay's own body for that league, read before and after. It states its coverage in its own output and its verdict only passes when at least one line was compared. Its record is `outbox/tonight-standings-lines-probe-latest.json`. First run, 2026-12-05 03:54Z (run 47475765032, started by the push trigger, 21 seconds): PASS; 8 of 8 leagues AGREE, 34 lines compared across 9 tables (MLS: two conferences of 15 rows, lines after 7 and 9 in each); `siteVersion` equal to the deployed commit `f697f7f`. Re-run after a one-line wording fix to its coverage sentence (the NHL feed carries `wildcardSequence`, so "state no zones" was too broad), 2026-12-05 04:12Z (run 47477362833, started by `workflow_dispatch`, 24 seconds): PASS, the same 34 lines over 9 tables, `siteVersion` equal to the deployed commit `b01cb21`.

**Not built (said here so nobody reads this as done).**
1. The zone's name is not shown, only the line. A label or tooltip is unbuilt.
2. League One and League Two are not Standings tabs, so their zone lines are not drawn anywhere on the page.
3. NBA, NHL and NFL still draw no line: none of their captures carries a `note` key (NBA, 2026-11-30: 30 entries, none with a note; NFL, 2026-12-03: 32 entries, none). The NHL feed is the NHL's own API (`/nhl/v1/standings/now`, 2026-11-30 capture): no `note` key, but it does carry `wildcardSequence` and a top-level `wildCardIndicator`, a different mechanism this page does not read. Whether those fields could draw a line is not measured.

## 4. The contract surface the redesign must not break silently

`render-check.mjs` (61 `check(` calls, 20 sections) and the F# code depend on these. Each either KEEPS its id and meaning or is changed on purpose in the phase that moves it, with the check updated in the same commit:

ids: `#decode-status` (state `ok` / `failed` / `warn`; FETCH FAILED must clear cards and stay loud), `#live-now`, `#live-now-draws`, `#live-now-drawer(-list)`, `#status-drawer(-summary)`, `#desk`, `#desk-alt`, `#my-slate`, `#jump-bar`, `#panel-attention`, `#panel-watch-free`, `#panel-desk-note`, `#panel-field-pick` / `-scout-pick` / `-deep-cuts`, `#panel-pickem`, `#panel-stats`, `#panel-weather`, `#panel-draw`, `#ambient-rail`, `#tennis-draw-picker`, `#sb-search`, `#sb-sport-select`, `#sb-spoiler-toggle`, `#sb-density-toggle`, `#sb-more-controls(-summary)`, `#next-day`; classes `.desk-card` (+ `--flippable`, `__flip-btn`, `__debrief-summary`, `__prov-*`), `.amb-card`, `.editorial-strip/-skim/-stayup`, `.wf-free-chip`, `.wf-services(__summary)`, `.pick-watch-link`, `.pk-ledger`, `.pk-sport`, `.sb-views`.
F# and governance that read layout: the live poll region markers (`check-live-score-poll.mjs`), the pull-only region (`check-forecast-pull-only.mjs`), `check-scaffold.mjs` (6 properties, none about layout), `scripts/build-site.mjs` token injection.

## 5. Phases (each: files, done condition as an ARTIFACT, proof it can fail, estimate)

Every phase ends with: `node scripts/confidence.mjs` >= 95, an `outbox/cc-session-*` doc pairing the commit, `gate-run.yml` triggered, and (if it adds mutation-table entries) `mutation-run.yml` with `outbox/mutation-latest.json` `ok: true`. Probe first: each phase re-runs section 6 against its own HEAD before editing.

- **A. Light-first palette and dual theme (about 3 h).** `Palette.fs` (two sealed token sets; `teamTintOn surface`), `build-site.mjs` (emit `:root` + `[data-theme="dark"]`, assertions for both), `site/index.html` (toggle in the masthead, `prefers-color-scheme` default, localStorage with try/catch), `Suite.fs`. Done: the suite proves, for BOTH themes, text >= 4.5 and edge >= 3.0 on every surface the token lands on, and every club tint >= 4.5, saturation-capped, `readsAsColour`, pairwise CIE76 distinguishable, on light and dark card2; a render-check section screenshots both themes at 1280 and 390 and asserts the computed `--bg` per theme; no raw `#` colour left outside tokens. Proof: break one token below 4.5 and one tint's lift direction; each turns a named row red.
- **B. Remainder of the masthead (about 1.5 h; larger if D4 says redo).** `site/index.html`, `Program.fs`, `Scoreboard.fs`, `render-check.mjs` (sections B and E keep passing). Done: first-card top <= the measured 322 px at 1280 and no worse at 390; healthy `#decode-status` is in the quiet footer; `data-state` `failed` or `warn` renders a banner ABOVE `<main>` and clears the cards; zero occurrences of "TV Guide" in `src/`, `site/`, `scripts/` (grep as the artifact); view modes By Sport, By Time, By Window. Proof: force a 500 and assert the banner is first in tab order; revert the rename and watch the grep check go red.
- **C. Four lenses, keyboard 1-4, command palette (about 4 h).** `Program.fs`, `site/index.html`, `Scoreboard.fs`, `BroadcastView.fs`, `render-check.mjs` lines 115-119 (D3). Done: one lens visible at a time; keys 1-4 switch and are ignored while typing or while the drawer is open; `?lens=` round-trips; the global My TV control updates badges in all four lenses; the Spoiler upgrade masks scores in cards, My Slate, rail and (later) dossier; Cmd/Ctrl-K finds a game by team, sport, network and `OTA`. Proof: a deliberate break for each new browser check (Rule 90), and the old two checks are replaced, not silenced, with the D3 ruling cited in the session doc.
- **D. Zero-reflow inspector and slide-over dossier (about 5 h).** `AmbientView.fs`, new `Dossier.fs` / `DossierView.fs`, `site/index.html`, `Calendar.fs` reuse. Done: opening a dossier does not change any `.desk-card` bounding box (measured before and after); `[` and `]` step games; the four sub-tabs render from existing modules (`Debrief`, `CardForecast`, `LineupsView`, `Calendar`); live and upcoming games show the sealed-drama note and never a drama number (a DOM scan asserts no composite score outside the Amnesty zone); Escape and backdrop close and return focus. Proof: render a number into a live card on purpose and require the scan to go red.
- **E. Expanded Edition, Stats and tables (about 5 h).** `Editorial.fs`, `DebriefView.fs`, `StatsView.fs`, `Standings.fs`. Done: no placeholder copy anywhere (grep for `check back` and `opens Tuesday` as the artifact); league tables show cutlines and `Tonight` links from REAL standings captures; the Edition omits diagnostic eyebrows and the "Post-game debrief (Amnesty):" prefix (DOM assertions); the lead story is chosen by factual state and broadcast, never a score.
- **F. Deferred (not scheduled).** Couch Mode, Morning-After auto-mode, print stylesheet.

## 6. Probe block (run first in the session; expected values at HEAD `731f6cf`)

```
git log --oneline -1                                   # 731f6cf docs: add interactive visual redesign prototypes (or a later commit; re-measure everything below)
grep -n "060514\|0b0920\|0e0c24" src/Palette.fs        # lines 85-87
grep -n "let teamTint\|TEAM_TINT_CONTRAST" src/Palette.fs
grep -n "DM Sans" scripts/build-site.mjs               # the font assertion
grep -n "ONE page\|top to bottom" scripts/render-check.mjs   # lines ~115, ~118
grep -rn -i "tv guide" src site scripts                # Scoreboard.fs 589,1469,1545; render-check 307,315,320
node build/VerifyMain.js | tail -1                     # 626/626 or higher, all green
node scripts/mutation-record-check.mjs                # 0 problems
PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium-1243/chrome-linux64/chrome node scripts/render-check.mjs | tail -2   # 64/64
```
and the first-card-top measurement of section 1 (a scratch Playwright script; sandbox browser path as above).

## 7. Done condition for the whole command

`outbox/cc-session-*` docs for A-E each name the commit, the gate run id, and the artifact of its done condition; `outbox/confidence-latest.json` is 14 of 14 at the final HEAD; `outbox/mutation-latest.json` is `ok: true` over the table including the new entries; the deployed page passes `tonight-deployed-probe` plus one new probe that asserts the four lenses and the dossier on the live URL. "Deploy succeeded" is not a done condition.

## 8. Not verified (said here so nobody reads this as a claim)

The prototypes' behaviour in a browser beyond their presence in `docs/prototypes/`; that the owner approved this design (the handoff says so; D3 asks for it in writing); every legal statement in the handoff; browser support for `light-dark()` (use the `[data-theme]` custom properties as the primary path); whether Chromium's tab order and the dossier's focus return pass a screen reader.
