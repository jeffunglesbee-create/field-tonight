# CC-CMD-2026-12-01 — Chrome Deduplication, Option B Ticker Removal & Card Surface Cleanup (`field-tonight`)

**Status:** PARTLY BUILT (owner ruled 2026-12-01 on live screenshot audit; e86abb6 built two card items on 2026-12-06, see "Status addendum 2026-12-06" at the end; tasks 1, 2 and 4 and the rest of 3 are not built)
**Target repo:** `jeffunglesbee-create/field-tonight`
**Governance:** Direct commits to `main`, paired `outbox/` session doc, `node scripts/confidence.mjs` ≥ 95 (conjunction), Rule 90 mutation rows, update `scripts/render-check.mjs` where retired chrome checks live.

---

## 1. Verified Live-Screenshot Findings (probed 2026-12-01)

| Symptom on live `/` | Root cause in code | Resolution |
|---|---|---|
| Global `#live-ticker` shows ops telemetry (`scoreboard cards: 0 live · BSD tennis: 11 live, 2 with a status word not seen before…`) and off-season `UTR PTT` tennis draws across all 4 lenses | `site/index.html:362`, `Program.fs:308–455` (`showLiveDraws` has no tier filter; `#live-now` prints source diagnostics) | **Option B (owner ruling):** remove the global `#live-ticker` bar from the top chrome. Keep live-source health / `#live-now-drawer` / `#live-now-refresh` accessible from the masthead status pill or `#telemetry` footer, and keep all tennis draws (including UTR/ITF/Challengers) in `#tennis-draw-picker` + `⌘K` rather than a top banner. |
| `SOON` / `COMING UP` appears twice (full-width strip above filter bar + right rail `COMING UP`) | `Scoreboard.fs` renders both the `SOON` strip and the rail `COMING UP` list | Remove the full-width `SOON` strip; keep `COMING UP` (and `LIVE NOW`, including live BSD/tennis when in play) in the right rail. |
| `JUMP TO` 9 section links appear twice (inside `.lens-row` next to `Search ⌘K` + right rail `JUMP TO`) and duplicate the 4 Lenses | `Scoreboard.fs:1375`, `Program.fs:968`, `site/index.html` right rail | Remove `.jump-bar__link` section buttons from both `.lens-row` and the right rail (keep only the `.jump-bar__pill` sport count chips in a single clean sport strip on Lens 1). |
| Sport filtering is duplicated (`jump-bar__pill` chips + `All sports ▾` dropdown) | `Scoreboard.fs` filter toolbar + `#jump-bar` | Keep the sport count pills on Lens 1 (`Tonight's Board`) and remove the redundant `All sports ▾` select. |
| Masthead prints the date twice (`← 2026-12-01 →` beside `12/01/2026 📅`) | `site/index.html` `#viewed-date` / date input | Keep a single date control (`← [date picker] → Today`) and visually hide `#viewed-date` (already clipped in CSS) without showing duplicate text. |
| Cards print raw ISO timestamps & internal errors (`draftkings ML +185 / +120 — open/close NOT SEQUENCED (2026-12-01T18:30:29.420Z vs …)`) and `No lineup source for this game` | `Scoreboard.fs:522` (`desk-card__lineup--none`), card odds formatter | On board cards, show concise market line (`ML +185 / +120 · Move +175 → +185` + win prob) without bookmaker name, ISO timestamps, or `NOT SEQUENCED`. Move full bookmaker/timestamp/sequencing details into the Dossier's `Market & Model` / `Provenance` tabs. Omit `No lineup source for this game` completely when `Lineups` has no source (no-placeholder rule). |

---

## 2. Implementation Tasks

1. **Remove global `#live-ticker` (Option B):**
   - `site/index.html`: remove `.live-ticker` strip from above `.lens-row`. Move `#live-now-freshness` / `#live-now-drawer` / `#live-now-refresh` trigger into the masthead status pill popover (or `#telemetry` provenance drawer) so diagnostic controls remain reachable without cluttering the front page.
   - `src/Program.fs`: `showLiveDraws` populates `#tennis-draw-picker` only (all draws stay searchable in `⌘K` and the picker; no UTR/ITF banner on top of every lens).
2. **Deduplicate `SOON`, `JUMP TO`, `All sports`, and masthead date:**
   - `src/Scoreboard.fs` & `site/index.html`: remove the top `SOON` bar (rail `COMING UP` stays), remove both `JUMP TO` section-button groups (the 4 Lenses are the section navigation), remove the `All sports ▾` `<select>` (keep `.jump-bar__pill` sport chips on Lens 1), and keep one date picker between `←` and `→`.
   - Update `LIVE NOW` in the right rail so live BSD soccer/tennis games show there rather than `"No games in play right now"` when live games exist.
3. **Clean up board cards (`src/Scoreboard.fs`):**
   - Remove `"No lineup source for this game"` (`desk-card__lineup--none` at `Scoreboard.fs:522`) when a sport has no lineup source.
   - Format card odds concisely (`ML +185 / +120` + `Move +175 → +185` when moved) with **no** raw ISO timestamps, bookmaker prefix, or `NOT SEQUENCED` text on the card face; keep the full provenance details inside `DossierView.fs` (`Market & Model` / `Provenance`).
4. **Update `scripts/render-check.mjs`:**
   - Update checks that previously asserted `#live-ticker` / `#live-now` / `#live-now-draws` in the top bar (lines ~180–256, ~289–300, ~745–767, ~841–848, ~910) to match Option B (diagnostics in status popover/telemetry, tennis draws in `#tennis-draw-picker`, no `JUMP TO` section links, no `No lineup source` / ISO timestamps on cards).
5. **Verify:**
   - `npm run build` + `node scripts/render-check.mjs` (1280 and 390) + `node scripts/confidence.mjs` ≥ 95.

## Status addendum 2026-12-06 (BUILD-ON-A: added here, not filed again)

| Task | State | Evidence |
|---|---|---|
| 3 remove "No lineup source for this game" | BUILT, e86abb6 (`lineupAffordance` returns none for `NotJoined`). Had no render-check coverage; one check added 2026-12-06 (a soccer card with no BSD event carries no lineup element and no such line, while the joined one beside it keeps its disclosure), broken on purpose by restoring the old element. | `scripts/render-check.mjs` section AI |
| 3 card odds: no ISO timestamps, no bookmaker prefix, no NOT SEQUENCED | PARTLY BUILT, e86abb6: the `NotASequence` text lost its timestamps and the NOT SEQUENCED words. NOT built: the bookmaker prefix is still printed in every branch (`o.Source` / `c.Source`); the single-snapshot line still prints its ISO timestamp (`(one snapshot, <ISO>)`); the moved line is `<book> ML a -> b (home +x pts implied)`, not `ML a / b · Move`. `oddsText` had NO Suite row; one is added 2026-12-06 for the three branches that print a price (the not-a-sequence pair, a lone snapshot, an unmoved sequence), with one mutation (`tonight-odds-not-a-sequence-wording-restored`) CAUGHT. That row pins today's single-snapshot text, timestamp included; it is to be changed with the rest of this task, not kept. | `src/Suite.fs`, `scripts/mutations.mjs` |
| 1 `#live-ticker` removal; 2 `SOON`, `JUMP TO`, `All sports`, masthead date; 4 render-check updates | NOT BUILT. | |

