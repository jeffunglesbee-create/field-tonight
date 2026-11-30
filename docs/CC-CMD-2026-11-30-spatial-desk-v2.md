# CC-CMD 2026-11-30 — Spatial Desk v2 (Daylight Broadsheet + 4 lenses + Dossier)

**Status: READY, NOT STARTED. Nothing in this file has been built.**
**Owner rulings recorded 2026-11-30 (this session, via question prompt): B2 = commit to `main`; B3 = the 4-lens workspace supersedes the one-scroll contract; D1 = system Georgia stack; D2 = `[data-theme]` + custom properties; D3 = Evening Dark replaces the indigo; D4 = reuse the existing night-owl cut; D5 = darken same hue, new hexes listed for sign-off. STILL OPEN: B1 (prototypes not supplied).**
Source: owner handoff "field-tonight Visual & Architectural Upgrade", written against `ca1bd8c`.
This file is that handoff **re-measured against HEAD `8939f21`** (23 commits later). Where the two disagree, this file wins; the disagreements are in section 1.

## 0. Blockers before Phase A (owner action, not code)

| # | Blocker | Why it blocks | Unblocked when |
|---|---|---|---|
| B1 | The two prototypes (`field_tonight_preview.html`, `field_tonight_desk_prototype.html`) are **not on this machine**. `find / -name 'field_tonight_*'` found nothing, and no repo tracks them. | Every layout, spacing and copy decision cites them. Building from the prose alone is guessing at a design the owner approved visually. | The owner commits them to `field-tonight/docs/prototypes/` (or sends them to the session). Verify: `ls docs/prototypes/field_tonight_desk_prototype.html docs/prototypes/field_tonight_preview.html` exits 0. |
| B2 | The handoff says commit to `main`; this cloud session's harness pins work to `claude/determined-cray-4grt06`. | Repo rule: a session ending off `main` failed. Harness rule: push nowhere else without permission. | The owner states which wins for this work. |
| B3 | Phase C reverses a tested contract (`render-check.mjs`, no tab strip, all `[data-stack]` visible in one scroll). | BUILD-ON-A: nothing may undo a ruling. | The owner's ruling is recorded in `outbox/` first (the handoff's text is the ruling; quote it verbatim in that file). |

## 1. The handoff re-measured against HEAD (probe results, 2026-11-30)

| Handoff claim | At HEAD | Consequence |
|---|---|---|
| Repo at `ca1bd8c` | `ca1bd8c` is an ancestor of HEAD, 23 commits back | Re-probe everything below before building. |
| "9+ stacked chrome bars (~600px)" | Commit `de8f2c7` (2026-11-29, `outbox/cc-session-2026-11-29-cleaner-homepage.md`) already merged title, date nav and diagnostics into one sticky `header.masthead` with a `<details id="status-drawer">`, put filters into `<details id="sb-more-controls">`, and added a `Jump To` card to the rail. | Phase B is **not** a greenfield collapse. First task is to measure the current stack on a rendered page (px above game card 1, count of horizontal bars at 1280 and 390 wide) and write that number down. Test O in `render-check.mjs` already asserts a compact offset and 0px overflow at 390; Phase B must keep it green. |
| `render-check.mjs` lines 99–103 hold the one-page contract | Line **115** asserts no `.tabs, [id^="tab-"], [aria-controls^="panel-"]`; line **116** reads every `[data-stack]` (top order). | Edit those lines, not 99–103. |
| "TV Guide" in `Scoreboard.fs` **and** `site/index.html` | Occurrences: `src/Scoreboard.fs:589` (comment), `:1469` (comment), `:1545` (the label `("tv", "TV Guide")`), and `scripts/render-check.mjs:307,315,320`. **None in `site/index.html`.** | The rename is 3 lines in Scoreboard.fs and 3 in render-check. The `"tv"` mode key can stay. |
| `Palette.fs` uses `#060514 / #0b0920 / #0e0c24` | True: `bg :85`, `card :86`, `card2 :87`, `edgeStrong :142`, `text :143`, `dim :144`, `dimText :172`, `red :173`, `violet :174`. Each is a **single `Token`**, and `card2` is read directly by `contrastWithCard` and by `teamTint` (`:321`, `:358`). | A second theme is a type change, not a CSS addition: every `Palette.` consumer is affected (Desk 3, Lineups 4, LineupsView 2, Scoreboard 7, **TeamColours 4**, Typography 2, Suite 18 references). The handoff names Scoreboard and LineupsView but not `TeamColours.fs`. |
| `teamTint` lifts lightness to 0.97 | True (`lift (l + 0.01)`, stops at `l >= 0.97`, starts at `max l0 0.35`). | Light branch must be written as the mirror (darken, stop at 0.08, start `min l0 0.65`) and measured on the hex after quantisation, as the existing comment requires. |
| `build-site.mjs` asserts DM Sans for the Score role | True (`:86`, `/DM Sans/.test(scoreFont)`); `:127–131` inject `:root` from `Palette.cssValue(...)`. | Dual theme means the injector emits two blocks. The `:73` line already maps over `Palette.allSemantics`. |
| `Typography.Font` is a closed two-member union | True: `ChakraPetch | DmSans`. Chakra Petch is the `Data` role; DM Sans is `Score` and body. Fonts on disk: `chakra-petch-600/700.woff2`, `dm-sans-variable.woff2`. | An editorial serif is a **third** Font. Owner decision D1 below. |
| Spoiler Shield "upgraded" | A Hide-scores toggle already exists: `#sb-spoiler-toggle` (`Scoreboard.fs:1458`), class `is-spoiler-free` on the desk mount. | Phase C extends it (ribbon, Dossier, My Slate, debriefs), it does not create it. |
| No keyboard layer | `keydown` appears only in `PickemView.fs:211` and as `stopPropagation` guards in `DebriefView.fs:48`, `Scoreboard.fs:542,792,1026`. No global handler. | The 1–4, `[`/`]`, ⌘K and ESC handlers are new. The existing `stopPropagation` guards on `<details>` are the model for "disabled when typing". |
| `#ambient-rail` exists | True, `<aside id="ambient-rail">` at `site/index.html:1313`, built by `AmbientView.fs` (Phase 6, `outbox/cc-session-2026-11-29-phase6-ambient-rail-and-draw-picker.md`), CSS Grid `minmax(0,1fr) 310px` at ≥1160px. | The handoff says "4 cols, sticky". It is a 310px column today. Keep the Grid; do not return to the `margin-right` pattern Phase 6 replaced. |
| Section ids | `panel-draw, scoreboard, field-pick, scout-pick, deep-cuts, desk-note, pickem, stats, weather, watch-free`, plus `panel-attention` (outside `<main>`), `#jump-bar`, `#decode-status` inside `#status-drawer`. | The lens map in section 3 uses these ids. |
| `outbox/` pairing | `scripts/staged-outbox-check.mjs`: any change under `src/`, `scripts/` or `site/` needs a file under `outbox/` in the same commit. `docs/**`, `outbox/**`, `**/*.md` skip `verify.yml`. | This file lives in `docs/` and costs no CI. Every phase commit pairs with an `outbox/cc-session-…` doc. |

Related, already-landed work this must build on, not repeat (BUILD-ON-A): `cc-session-2026-11-29-cleaner-homepage`, `…-phase1-broadcast-arbitrage`, `…-phase2-postgame-debriefs`, `…-phase3-named-attention`, `…-phase4-ics-and-sport-url-filter`, `…-phase5-editorial-and-scouting`, `…-phase6-ambient-rail-and-draw-picker`, `…-watch-free-section-move`, `…-uefa-table-v1-promotion`, `cc-session-2026-11-30-my-services-stays-open`, `…-pick-watch-follows-services`. The Broadcast Arbitrage buckets, My TV persistence, the `.ics` export, debriefs and the Edition modules (`Editorial.fs`, `DebriefView.fs`, `BroadcastView.fs`, `Calendar.fs`) **already exist**. Phases C–E re-arrange and extend them. Read each of those eleven docs' Status lines before the phase that touches it.

## 2. Premises, each with the one command that tries to refute it (Rule 100)

Run all of these first, in one block, and paste the output into the Phase A outbox doc.

```bash
cd field-tonight && git rev-parse HEAD && git log --oneline -3
# P1 prototypes exist at a tracked path
ls docs/prototypes/*.html
# P2 ADR-002 context is readable
test -f ../jubilant-bassoon/docs/ADR-002-CONTEXT.md && echo ok
# P3 baseline is green BEFORE any change (the 14-row conjunction, browser row via runner)
node scripts/confidence.mjs | tail -5
gh api repos/jeffunglesbee-create/field-tonight/actions/runs?per_page=5 --jq '.workflow_runs[]|[.name,.conclusion,.head_sha[0:7]]|@tsv'
# P4 every consumer of the tokens being made dual
grep -n "Palette\." src/*.fs | grep -v Suite.fs
# P5 the current chrome stack, measured on a real render (Playwright, 1280x900 and 390x844): bars above card 1
node scripts/render-check.mjs 2>&1 | grep -i "offset\|overflow"
# P6 contrast claims in the handoff's token table (computed, not read)
node -e "const l=h=>{const c=[1,3,5].map(i=>parseInt(h.slice(i,i+2),16)/255).map(v=>v<=.03928?v/12.92:((v+.055)/1.055)**2.4);return .2126*c[0]+.7152*c[1]+.0722*c[2]};const r=(a,b)=>{const[x,y]=[l(a),l(b)].sort((p,q)=>q-p);return ((x+.05)/(y+.05)).toFixed(2)};for(const[fg,bgc]of[['#6b665d','#f4f0e6'],['#6b665d','#ffffff'],['#6b665d','#ebe5d8'],['#968f83','#121210'],['#968f83','#1b1a17'],['#968f83','#24231f'],['#b9af9c','#ffffff'],['#b9af9c','#f4f0e6'],['#545047','#1b1a17'],['#545047','#121210'],['#9a6700','#ebe5d8'],['#b45309','#ebe5d8']])console.log(fg,'on',bgc,r(fg,bgc))"
```

## 2a. P6 result (run 2026-11-30, WCAG relative-luminance formula, hex as given in the handoff)

| Token | Surface | Ratio | Floor | Verdict |
|---|---|---|---|---|
| dim-text light `#6b665d` | bg / card / card2 | 5.01 / 5.70 / 4.54 | 4.5 | pass (card2 by 0.04) |
| dim-text dark `#968f83` | bg / card / card2 | 5.85 / 5.43 / 4.91 | 4.5 | pass |
| **edge-strong light `#b9af9c`** | card / bg | **2.17 / 1.91** | 3.0 | **FAIL** |
| **edge-strong dark `#545047`** | card / bg | **2.17 / 2.34** | 3.0 | **FAIL** |
| must light `#9a6700` | card / card2 | 4.87 / **3.88** | 4.5 as text | fails on card2 |
| discovery light `#0f766e` | card2 | **4.36** | 4.5 as text | fails on card2 |
| caution light `#b45309` | card2 | **4.00** | 4.5 as text | fails on card2 |
| red light `#c81e1e` | card2 | 4.57 | 4.5 | pass (by 0.07) |
| watch, violet light; all dark accents on card2 | | 5.34 to 9.42 | 4.5 | pass |

The handoff states edge-strong "must clear 3.0 where load-bearing"; as written it does not, in either theme. The three failing light accents fail only as small text on card2 (chips, inspector blocks); on white cards must is 4.87. Phase A must change those hexes (darker light-theme edge, must, discovery, caution) or restrict them to non-text use on card2. Existing dark-theme `edgeStrong #646383` is the precedent for how the repo measures this (Palette.fs comments at 122-142). Which hexes to pick is an owner or design decision (D5); I did not choose replacements.

Premises the handoff rests on, and the command that would refute each:

| Premise | Refuting command |
|---|---|
| The listed token hexes meet the stated WCAG floors (dim-text ≥4.5 on bg/card/card2; edge-strong ≥3.0 where load-bearing). | P6 above. **Run: see 2a. Four tokens fail.** If a pair fails, change the token, not the floor, and say so in the outbox. |
| Real club colours stay legible if darkened rather than lifted on paper. | After Phase A's light branch: for every hex in the `teamTints` suite group, `contrastOf tint card2Light >= 4.5` on the **quantised** hex (Suite row), and `distinguishable` for the existing pair rows. |
| Making `Token` surface-aware does not change the dark rendering. | Byte-compare the `:root` block emitted by `build-site.mjs` for the dark theme before and after Phase A: must be identical to the pre-change `:root`. Artifact: `diff` of those two blocks is empty. |
| Chrome is "~600px". | P5, measured, written down. Phase B's done condition is relative to that number. |

## 3. Lens map (the handoff's four lenses onto existing sections)

| Lens | Existing section ids it shows | New |
|---|---|---|
| 1 Tonight's Board | `panel-attention`, `panel-scoreboard`, `panel-draw` (opened in place) | Board controls row, 3-band card, By Window |
| 2 The Edition | `panel-field-pick`, `panel-scout-pick`, `panel-deep-cuts`, `panel-desk-note`, post-game debriefs from `DebriefView` | Lead hero, continuous brief reader |
| 3 Pick'em & Intel | `panel-pickem`, `panel-stats`, `panel-weather` | League table switcher, matchup splits |
| 4 Watch Free & TV | `panel-watch-free`, `BroadcastView` buckets | Global My TV popover |

Lens switching hides sections with `hidden`, never by removing nodes, so `render-check` can keep reading each section's `textLength`.

## 4. Owner decisions that change what gets built

| # | Decision | Options | Default if unanswered |
|---|---|---|---|
| D1 | Editorial serif | (a) system `Georgia`/serif stack, no new file, but `Typography.Font` becomes 3 members and the "two fonts only" prose in `Typography.fs` is amended like the 2026-10-08 Score amendment; (b) self-host a serif, adds a woff2 under `fonts/` and a `build-site.mjs` change; (c) keep two fonts, headlines in DM Sans | (a), because it adds no bytes, and the amendment is a one-line comment plus a union case the compiler forces through every match. Not measured: that Georgia is present on the devices that matter. |
| D2 | Dual-theme mechanism | `light-dark()` per tint, or `--team-light`/`--team-dark` custom properties with `[data-theme]` | Custom properties plus `[data-theme]`, so the toggle can be a user choice rather than OS-only; with `prefers-color-scheme` as the first-paint default. |
| D3 | Does Evening Dark replace the existing indigo or sit beside it? | The handoff's dark tokens are a *new* obsidian palette, not the current indigo. | New obsidian, as written; the indigo values are retired. This is a rename of values, which is visible in the Suite rows that name the old hexes. |
| D5 | Replacement hexes for the failing tokens in 2a | Owner picks, or approves darkening along the same hue until each clears its floor | Darken same-hue, measured on the quantised hex, listed in the Phase A outbox. |
| D4 | `By Window` | Handoff gives windows "Earlier, NOW, Prime, Night Owl" but no clock boundaries. | Ask. Night Owl is stated as "After 9:30 PM ET" (the existing `Attention`/night-owl code defines its own cut; grep it and reuse that constant rather than inventing a second). |

## 5. Phases (each: one commit group, each paired with an outbox doc, each ends in a named artifact)

Gate for every commit: `node scripts/confidence.mjs` ≥95 with the browser row run through `gate-run.yml` (`outbox/.trigger-gate-run`); mutations written **before** the check and watched going red (Rule 90); no literal CI-skip token in any message.

### Phase A — Palette dual theme
- **Files:** `src/Palette.fs`, `src/TeamColours.fs`, `src/Desk.fs`, `src/Lineups.fs`, `src/LineupsView.fs`, `src/Scoreboard.fs`, `src/Typography.fs` (only if D1 = a), `scripts/build-site.mjs`, `site/index.html` (toggle + `[data-theme]` CSS), `src/Suite.fs`, `scripts/mutations.mjs`.
- **Order:** (1) write the light branch of `teamTint` and its Suite rows *with a deliberately wrong threshold first* (Rule 90), watch red; (2) tokens; (3) injector; (4) toggle.
- **Do not touch:** the 2-font assertion in `build-site.mjs:86` unless D1 requires it.
- **Done condition (artifact):** (i) `dotnet build` 0 warnings; (ii) `node build/VerifyMain.js` passes with new rows covering ≥4.5, saturation cap, `readsAsColour`, and pairwise CIE76 on **both** card2 surfaces; (iii) empty `diff` of the dark `:root` per section 2; (iv) P6 output committed to `outbox/` showing every claimed pair ≥ its floor; (v) mutation run: all new entries CAUGHT (`outbox/mutation-latest.json`).

### Phase B — masthead, one-line ticker, telemetry, By Window
- **First task:** P5 measurement committed. **Do not** rebuild `header.masthead`; reshape it.
- **Files:** `site/index.html`, `src/Program.fs`, `src/Scoreboard.fs` (rename lines 589, 1469, 1545), `scripts/render-check.mjs`.
- **Honesty rule (must not regress):** `#decode-status` with `data-state` `failed` or `warn` is shown loudly above `<main>`, previous cards cleared. Today `#status-drawer` auto-opens (render-check tests B and E). The new banner must satisfy B and E unchanged.
- **Done condition:** screenshot manifest from a runner at 1280×900 and 390×844 (boolean fields: `chromeBarCount`, `px_to_card1`, `overflowX`), lower than P5's; B, E, O green; `grep -rn "TV Guide" src site scripts` returns nothing.

### Phase C — four lenses, ⌘K, My TV popover, Spoiler Shield
- **Precondition:** B3 recorded. Edit `render-check.mjs:115–116` deliberately; the new assertions are "exactly one lens visible", "keys 1–4 switch, and do nothing inside an `input`/`textarea` or with the drawer open", "⌘K opens and ESC closes", each with a Rule 90 deliberate-break proof.
- **Files:** `site/index.html`, `src/Program.fs`, `src/Scoreboard.fs`, `src/BroadcastView.fs`, `scripts/render-check.mjs`, `scripts/mutations.mjs`.
- **CSS gotcha to apply from the start:** `[hidden]{display:none !important}`; drawer and modal inside the themed root.
- **Done condition:** render-check count (currently 43 per the Phase 6 doc; re-read at HEAD, do not trust) rises by the number of new checks, each with a logged break-and-catch; the run ID is cited.

### Phase D — right-rail inspector and slide-over Dossier
- **Files:** `src/AmbientView.fs`, new `src/Dossier.fs` (+ `Tonight.fsproj` entry), `src/Scoreboard.fs`, `src/LineupsView.fs`, `src/CardForecast.fs` consumers, `src/Calendar.fs` (single-game `.ics`), `site/index.html`.
- **Compliance gate (read `jubilant-bassoon/docs/ADR-002-CONTEXT.md` first):** live and upcoming games show the sealed-drama note; sparkline and debrief only when Final; no composite drama number anywhere; pull-only. Add a render check that opens the Dossier on a live fixture and asserts no drama number and no sparkline in the DOM.
- **Done condition:** Prev/Next (`[`,`]`) wraps correctly at both ends (enumerated input/output pairs in the Suite); Dossier open/close does not change `#panel-scoreboard`'s `getBoundingClientRect()` (zero-reflow, asserted in render-check); `.ics` for one game parses (the existing Calendar Suite rows reused).

### Phase E — The Edition and Stats & Table Intel
- **Files:** `src/Editorial.fs`, `src/DebriefView.fs`, `src/StatsView.fs`, `src/Standings.fs`, `site/index.html`.
- **Rules to enforce with checks:** no "check back later" or "Next matchday" strings (`grep` in the rendered DOM = 0); no diagnostic eyebrow ("J-Architecture", "Anchored"); no "Post-game debrief (Amnesty): " prefix inside the prose; no "Tonight's Sports Front Page".
- **Data limit to verify before promising tables:** which leagues `Standings.fs`/`Stats.fs` can actually decode today (the UEFA Table v1 is the only one with a session doc). Probe each league's real payload via the relay (`scripts/tonight-deployed-probe.mjs` pattern) before wiring a switcher tab for it; a league without a decoded source gets **no tab**, not a placeholder (no fallbacks).
- **Done condition:** a tab exists only for leagues with a captured fixture and a Suite row.

### Phase F — deferred (Couch mode, Morning-After auto-mode, print). Needs its own CC-CMD before any work, per Rule 87.4. Not started, not scoped here.

## 6. Cost and risk, stated plainly

- Phase A is the riskiest: it changes a sealed type used by seven source files plus 18 Suite references. The dark-`:root`-diff artifact is the guard.
- Actions budget: CLAUDE.md records 90% consumed on 2026-08-16. Each phase triggers `verify`, `gate-run`, and probably `mutation-run`. This file and the outbox docs are free (`paths-ignore`). I have not re-measured the current budget.
- Not estimated: durations. I have no basis for them.

## 7. Done condition for this CC-CMD's *readiness*

`ls docs/prototypes/*.html` lists both prototypes, B2 and B3 are answered in writing, and section 2's command block has been run with its output committed to `outbox/`. Until then the state is READY, not STARTED.
