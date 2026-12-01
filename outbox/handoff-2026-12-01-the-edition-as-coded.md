# Handoff: how The Edition is coded (field-tonight @ `a4ccf5c`, pulled 2026-12-01)

Basis: I read `src/Edition.fs`, `src/EditionView.fs` (first ~75 lines fully, the rest as printed), `Program.fs` 910–945, `Lens.fs`, `.fsproj`, `render-check.mjs` check AB headers, `mutations.mjs` Edition rows, and the outbox note `cc-session-2026-12-01-phase-e-edition.md`. **Not read line by line:** `site/index.html` Edition CSS (line ~291), `PickView.fs`, `Scoreboard.renderDeskBriefs`, `DebriefView.fs` internals. **Not run:** build, render-check, the live site.

## 1. Shape: pure rules + thin view (the repo's usual split)

| File | Role |
|---|---|
| `src/Edition.fs` | **Pure.** Filters, section lists, lead-story choice, reader order/filter. No DOM, no drama figure, no win probability. |
| `src/EditionView.fs` | **Fable/DOM.** Heading + pills, hero, reader, debriefs. Mutable `filter` and `readerSport` module state. |
| `src/Lens.fs` | Lens `Edition` (key `edition`, label "The Edition") owns panel ids: `panel-edition, panel-field-pick, panel-scout-pick, panel-deep-cuts, panel-desk-note, panel-briefs, panel-debriefs`. |
| `site/index.html` | `<section id="panel-edition" class="edition" data-label="The Edition">` (line ~1473), lens button `data-lens="edition"` with `<kbd>2</kbd>`, Edition CSS block (~291). |
| `src/Program.fs` ~921 | Wiring (below). |

Compile order: `Edition.fs` (fsproj l.65) before `EditionView.fs` (l.71).

## 2. Panels: what's new vs. reused
- **New (Phase E):** `panel-edition` (heading, 5 pills, lead hero), `panel-briefs` (reader), `panel-debriefs`.
- **Reused, not rewritten:** Field's Pick / Scout's Pick / Deep Cuts (`PickView`), `panel-desk-note` (`Scoreboard.renderDeskBriefs`; Night Owl lives here). The Edition pills only toggle visibility of these panels.
- Hiding uses a **dedicated class `ed-off`**, so lens hiding isn't disturbed. `applyFilter()` adds/removes `ed-off` on every id in `Edition.sections`, toggles `#edition-hero`, and sets `aria-pressed` on `#panel-edition .ed-pill` by `data-edition`.

## 3. Filters (`Edition.Filter`)
`Full | LeadPicks | DeskNightOwl | AllBriefs | Debriefs`, keys `full, lead, desk, briefs, debriefs`, labels exactly: Full Edition / Lead & Picks / Desk & Night Owl / All Game Briefs / Post-Game Debriefs. `panel-edition` is always shown. `heroShown` = Full or LeadPicks. Mapping: Lead→3 pick panels; Desk→`panel-desk-note`; Briefs→`panel-briefs`; Debriefs→`panel-debriefs`; Full→all.

## 4. Lead story: `Edition.chooseLead`
Input `Candidate = {Game; State; NamedCondition; FreeOta; NationalTv; HasDebrief}`. Facts only.
Tiers (`tierOf`):
1. Live + named late-game condition (`Attention.conditionsFor` non-empty) → `LiveNamedCondition`
2. Any live game → `LiveGame`
3. Scheduled → `UpcomingGame`
4. Final **only if it has a debrief** → `RecentFinal`; finals without one are excluded.

Best tier wins, then tiebreak:
- Tiers 1–3: `(not FreeOta, not NationalTv, StartTime, Game.Id)` ascending → free-OTA, then national, then earliest start, then id.
- Tier 4: latest `FinalizedAt` first, then latest start, then id.

This answers my earlier tie-break question (live before upcoming, free before paid). Deterministic for a given slate. `reasonText` produces the line under the headline (e.g. "Most recent final").

Candidate building (`EditionView.renderHead`): `FreeOta` from `Broadcast.resolveGame services g`, `NationalTv` from `Scoreboard.isNationalTv`, `HasDebrief` = `amnestyZone state` is Some **and** `Debrief.build zone g brief` is non-empty. The `services` set is the viewer's My TV set, so the lead can change when My TV changes.

## 5. Hero (`EditionView.hero`)
`<article id="edition-hero" class="ed-hero [ed-hero--final]" data-testid="edition-lead" data-lead-game=ID>`: dateline (sport label + venue), badges (phase, reason + named conditions, `FREE OTA` / `✓ Included · label` / plain label from `Broadcast.resolveGame`), `h2` headline from `Dossier.title g`, deck from `Scoreboard.displayStatusText`, optional dispatch paragraph from the brief text, and an `Inspect Lead Game ⤢` button → `Scoreboard.inspectHook g.Id` (opens the Dossier).

## 6. Reader (`renderReader`, `panel-briefs`)
- Items = games that have a brief; state from live snapshot else `gameState g`.
- Order (`readerOrder`): sport groups by game count desc, then sport label, then start, then id. Sport pills built from `readerSports` ("All" + sports present); `readerSport` resets if its sport vanishes. Not hard-coded NHL/MLS/NBA as in the prototype.
- Each `<article class="ed-brief [ed-brief--final]" data-brief-game>`: kicker "Sport · Live/Upcoming/Final", `h3`, brief text, a scoreline verdict chip (`Scoreline.verdictFor`: "scoreline checks out" / "scoreline exceeds the final"), `Inspect ⤢`.
- Empty slate → `data-collapse="no game briefs on this slate"` (the repo's no-placeholder convention: collapse, not filler).

## 7. Debriefs (`renderDebriefs`, `panel-debriefs`)
- Only Final games with `amnestyZone state = Some zone`; delegates to `DebriefView.renderDebrief zone g brief` (needs the AmnestyZone witness, which is the ADR-002 gate). Each is `open`, wrapped in `<article class="ed-debrief" data-debrief-game>` with `h3` + `Inspect ⤢`. No prose prefix. Sparkline/drama trace is inside `DebriefView`, final-only.
- Empty → `data-collapse="no game on this slate is final yet"`.
- Spoiler Shield hides debriefs and traces (per file header; verify in `DebriefView`/`Shield.fs`).

## 8. Wiring (`Program.fs` ~921)
After desk-note setup, if `panel-edition`, `panel-briefs`, `panel-debriefs` all exist: own `Solid.createRoot`, disposed via `Epoch.onDispose`. A `createEffect` rebuilds `LiveSnapshot list` from `cardHandles` (`EffectiveState()`, `CurrentReading()`) and calls `EditionView.render edMount brMount dbMount games briefs snaps (userServices ())`, so it **redraws on score/condition/My TV change**. `render` = `renderHead` → `renderReader` → `renderDebriefs` → `applyFilter()`. Note the whole panel (not diff) is rebuilt on each effect run; filter state survives because it's module-level.

## 9. Owner rules enforced
No diagnostic eyebrow (no "J-Architecture", "Anchored", model names), no "Front Page", no "Post-game debrief (Amnesty):" prefix. Enforced in `render-check.mjs` check AB (~1120–1167): heading "The Edition", exact 5 pills with Full pressed, the banned-text regex, debriefs ⊆ Final games. Provenance lives in the Dossier's Provenance tab.

## 10. Tests / gates
- `Suite.fs`: `Edition.chooseLead…`, `shownSections`, `heroShown`, `phaseLabel`, `readerOrder`, `readerFilter`, `readerSports`, `filters`.
- `mutations.mjs`: Edition rows ~4896–5017 (live-in-named-condition, final-leads-only, live>upcoming, in-tier ordering, shownSections, etc.). Phase E full run recorded **596/596 CAUGHT** (`b16b383`).
- Governance unchanged: direct to `main`, outbox doc per commit, `confidence.mjs` ≥ 95, never write the CI-skip token.

## 11. Deltas vs. the approved prototype (`docs/prototypes/field_tonight_desk_prototype.html`)
- Prototype reader sport pills are fixed (All/NHL/MLS/NBA); code derives from the slate. Intended improvement.
- Prototype debrief sparklines drawn inline; code reuses `DebriefView` (final-only).
- Prototype's Lead hero is static; code picks by the tier rule above.
- To check visually (I did not): hero typography (Georgia serif), 3-column picks row, mobile layout at 390 px. Outbox for Phase E says live site and phones were **not checked from the sandbox**.

## 12. Suggested next checks for Claude Code
1. `render-check` at 1280 and 390 with a slate with 0 finals, 0 briefs, and a live named-condition game.
2. Confirm the Shield hides the hero's dispatch if it includes a live score (the hero deck prints `displayStatusText` for live games, so verify it's shielded).
3. Confirm `?lens=edition` and `2` shortcut land here.

---

# Addendum: PickView.fs, Edition CSS, DebriefView.fs (all read in full, same HEAD `a4ccf5c`)

## A. PickView.fs (361 lines): the three picks inside the Edition
Unchanged by Phase E; the Edition only wraps them in `<div class="edition-picks">` (3-column grid, 1 column under 900 px; `index.html` ~1474, CSS l.308–309). Three mounts: `panel-field-pick`, `panel-scout-pick`, `panel-deep-cuts`.
- **Field's Pick** (`renderFieldPickWith mount games services outcome`): `PickOutcome` cases `NoPickSection` (collapses: `data-collapse`), `PickUnavailable` (not collapsed, `role=status`), `Passed(reason, board)` (refusal text from `passReasonText`, never the relay's sentence; still lists "Closest on the board"), `Picked board` (leader link via `Scoreboard.gameJumpLink`, tie note from `leadershipNote`, reason chips, scouting footer, brief, "Also ranked" chasers). **Reasons only, never the score**: no code path from `SealedRank` to a string.
- **Scout's Pick** (`renderScoutPickWith mount services feeds games seriesEntries`): `chooseScoutWith` → `Chosen | AllFinished | AllHeldOnBroadcast | NoneQualify`. National broadcast disqualifies. Under the pick it always prints "Gates — <first game>" with each gate's answer (`qualifies / no / cannot tell — needs X`), and a `pick-outlets` paragraph for unregistered outlets. Don't put gate names in prose: tab-check splits on them.
- **Deep Cuts** (`renderDeepCutsWith mount services feeds slateDate games seriesEntries`): one hidden game per window (`DeepCuts.boardWith`), every window listed even if empty, `data-window=` per section, footer counts games not placed by reason.
- **`scoutingFooter`** (shared): one row of factual chips: round/stakes badge, market line (`Coin-flip (a/b)` ≤53%, else `Team NN%`; three-way adds Draw), park factor or venue + roof, and a `Watch free (X)` / `Watch (X)` link from `Broadcast.resolveGame` with the viewer's services. Single-dimension only (ADR-002).
- Each panel prints a long "what this is FOR" caption (`pick-panel__what`), by design, so Field's and Scout's contrast is never shown uncaptioned.
- The Edition's own prototype spec had short card-style picks; **the live ones are the verbose lab panels** (captions, gate lists, tie notes). That is the largest visual gap vs. the prototype.

## B. Edition CSS (`site/index.html` l.284–313)
Uses the new token names (`--card`, `--card2`, `--rule`, `--edge-strong`, `--dim-text`, `--text`, `--bg`, `--discovery`, `--caution`), so it follows the light/dark theme with no Edition-specific colours.
- `.ed-off {display:none!important}` (filter hiding) next to `.lens-off` (lens hiding).
- Serif (`Georgia, 'Times New Roman', serif`) on `.ed-title, .ed-section-title` (1.35rem), `.ed-hero__headline` (1.7rem/1.15), `.ed-brief__head` (1.05rem). Body prose capped at `max-width:64ch`, `line-height:1.5`.
- Pills: `.ed-pill` rounded 999px, `aria-pressed=true` inverts to `--text` on `--bg`. Hero/brief/debrief are bordered `--card` boxes, 6px radius.
- Badges: `.ed-badge`; `--free` and `--covered` both use `--discovery`.
- **Spoiler Shield rules (l.289–290):** `[data-shield=on]` hides `#panel-debriefs`, `.ed-brief--final .ed-brief__text`, `.ed-brief--final .desk-card__verdict`, `.ed-hero--final .ed-hero__dispatch`; and **blurs `.ed-hero__deck`** (live status line carries the score). The broader shield rules (l.~316) also hide `.desk-card__debrief`, `.debrief-layer`, `.spark`.
  -> This answers my earlier open question: the hero deck IS shielded. Open gaps: a *live* brief's text is not hidden by the shield (assumed written pre-game, **unverified**), and the pick panels are untouched (intended: "One to Watch and broadcast lines are NOT touched").
- No mobile rules beyond the 900 px picks collapse; no dedicated 390 px tuning seen. No sticky pills, no 2-column Desk/Night Owl split like the prototype.

## C. DebriefView.fs (114 lines)
- **Compile-time ADR-002 gate:** every public function takes `Desk.AmnestyZone`; a scheduled/live card cannot construct one. `Edition.renderDebriefs` obtains the zone via `amnestyZone state` (Some only for Final).
- `renderFrontChip zone g`: UPSET/SWEAT/DRAW/CHALK badge for a finished card's face (from `buildOddsStory`; None if opening odds are missing or captured late). Not used in the Edition.
- `renderDebrief zone g brief` → `<details class="desk-card__debrief" data-testid="debrief">` or None if `Debrief.build` has no layers. `summary` text is **"Post-game debrief"** (so the Edition adds `open`). Click/keydown stop propagation (so toggling doesn't flip a card).
- Layers rendered in `Debrief.build` order:
  1. `DramaUnsealed`: a **horizontal bar** (width = `PeakPct`%, `data-tier`), chip `"<TierLabel> · <PeakPct>"`, optional `"<n>m high"`. It is a peak bar, **not a minute-by-minute sparkline** like the prototype. The number is only visible post-final (amnesty).
  2. `OddsStory`: scenario chip + `"Fav -150 · Dog +130"` line.
  3. `OddsMovement`: `data-testid=debrief-movement` text line.
  4. `FieldWasWatching`: label + excerpt (the brief's text; this is where the old "Post-game debrief (Amnesty):" prefix would have surfaced, and `Edition` render-check asserts it's absent).
  5. `SeriesArc`: dots with `data-winner=home|away`.
  6. `BracketDelta`: "Bracket shift" movers `Name +x.xpp (y%)`.
- Classes: `debrief-layer`, `debrief-drama`, `debrief-chip--tier/tension/upset/sweat/draw/chalk`, `debrief-odds`, `debrief-movement`, `debrief-watching`, `debrief-series__dot`, `debrief-bracket`. Their CSS lives with the card styles (not in the Edition block), so Edition debriefs inherit card styling.

## D. Updated deltas / to-do list for Claude Code (priority order)
1. **Picks look like lab panels, not Edition cards**: shorten/hide the long `pick-panel__what` captions inside the Edition (keep Field vs Scout contrast in one line), and decide whether Scout's "Gates — <first game>" list belongs on this lens (it reads as debug output; the prototype omitted it). Do not remove gate text that tab-check depends on without updating that check.
2. **Drama as a real sparkline**: today a peak bar + `Tier · NN` chip. Prototype had a minimum-sparkline trace. Only do this from data that `Debrief.build` already returns inside `AmnestyZone`; don't relax the gate.
3. **Desk & Night Owl** split and 2-column layout from the prototype: not implemented here (reused `panel-desk-note` as-is).
4. Mobile 390 px pass for hero, pills (they wrap; could be a horizontal scroller), and the 3-pick grid.
5. Verify a live brief can't contain a score (shield doesn't hide non-final brief text).
6. Add an Edition hash/`?lens=edition` check if not already in render-check (not verified).
