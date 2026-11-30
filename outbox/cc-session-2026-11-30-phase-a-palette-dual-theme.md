# Session 2026-11-30: Phase A, Daylight Broadsheet default + Evening dark, one toggle

Spec: `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` (sections 3a, 3d-3f). Baseline before any change: `node scripts/confidence.mjs` 100% (14 of 14), HEAD `f02151d`, browser row run (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium`).
Actions usage: NOT measured (`gh api` has no billing route in this sandbox). CLAUDE.md's last figure is 90% on 2026-08-16.

## What changed

- `src/Palette.fs`: a closed `Theme` (`Daylight | Evening`), `tokenIn theme semantic`, `groundOf theme` (Bg, Card, Card2, Rule, EdgeStrong, Text, Dim, DimText, Red, Violet). The single-theme `bg/card/card2/edgeStrong/text/dim/dimText/red/violet` and `tokenOf` are GONE (the indigo is retired). `cssVar`/`cssVarName`: component code asks for `var(--must)` etc. and never a hex.
- `teamTintIn theme hex`: Evening keeps the existing lift (from `max l0 0.35`); Daylight DARKENS (from `min l0 0.65` down to 0.08) until the quantised hex clears 4.5 against Card2. `teamTint` returns both (`TeamTint = {Light; Dark}`); `choosePair` requires every theme to pass (`readsAsColour`, `distinguishable`). Saturation cap and separation floor are now the minimum across BOTH themes.
- `src/Scoreboard.fs`, `src/TeamColours.fs`, `src/LineupsView.fs`: both tints ride on the node as `--team-light`/`--team-dark` (`data-tint-light`, `data-tint-dark`); CSS picks by theme, so the toggle needs no re-render. Lineup marks use `var(--...)`.
- `scripts/build-site.mjs`: emits `:root` (Daylight), `@media (prefers-color-scheme: dark) :root:not([data-theme="light"])` and `:root[data-theme="dark"]` from the typed Palette; an inline boot script applies a stored choice before first paint (key and values from `Palette`); two `theme-color` metas from the same tokens. The `/DM Sans/` Score assertion is untouched.
- `site/index.html`: `#theme-toggle` in the masthead; `--rule` card frames; the team-tint rules; `color-scheme: dark` removed from the stylesheet root. **Text dimming moved from `opacity` to `color: var(--dim-text)`** on 16 rules (a rendered scan found 85 low-contrast text nodes on Daylight and 55 on Evening, all `opacity .45-.6`; token checks cannot see `opacity`). Seven uses of `--dim`/`--quiet` as TEXT colour moved to `--dim-text` (they are words, 1.4.3, not edges).
- `src/Program.fs`: `wireThemeToggle` (flip, store in try/catch, repaint label, follow an OS change).
- Typography: NOT changed in this commit (the Georgia case belongs to the masthead/Edition work that uses it; adding an unused font case now would be dead code, Rule 63). Recorded here so it is not read as forgotten.

## Derived hexes (owner: list, do not pre-approve). Measured on the QUANTISED hex, same-hue, least change that clears

| token | owner's hex | min contrast (bg/card/card2) | shipped | min contrast |
|---|---|---|---|---|
| Daylight must | #9a6700 | 4.28 / 4.87 / 3.88 | **#8b5d00** | 5.04 / 5.73 / 4.57 |
| Daylight caution | #b45309 | 4.41 / - / 4.00 | **#a54c08** | 5.07 / 5.77 / 4.60 |
| Daylight discovery | #0f766e | - / - / 4.36 | **#0e716a** | 5.14 / 5.85 / 4.66 |
| Daylight edge-strong | #b9af9c | 1.91 / 2.17 / 1.73 | **#908266** | 3.31 / 3.77 / 3.00 |
| Evening edge-strong | #545047 | 2.34 / 2.17 / 1.96 | **#716c60** | 3.59 / 3.33 / 3.01 |
| Daylight dim (text-adjacent, new) | none given | | **#867d6a** | 3.58 / 4.07 / 3.25 |
| Evening dim | none given | | **#767166** | 3.86 / 3.58 / 3.24 |
| Daylight quiet | none given | | **#7d776c** | 3.90 / 4.44 / 3.54 |
| Evening quiet | none given | | **#857f73** | 4.72 / 4.38 / 3.95 |

The owner's other tokens held as given (dim-text 5.01/5.70/4.54 and 5.85/5.43/4.91; watch, red, violet, all Evening accents). `dim` and `quiet` had no value in the handoff: **these four are mine, derived to 3.0, not owner-supplied; flagged for sign-off.** `--dim`/`--quiet` are now used only as edges/chips; text uses `--dim-text`.

## Suite rows rewritten or added (656 -> 684)

Rewritten (indigo-era, single-surface): all 14 `teamTints ()` rows now run on BOTH themes (counterexamples per theme where the failure differs: a pale tint is the Evening failure, black meeting the ink is the Daylight one). Five rows' counterexamples were replaced because the new behaviour made the old ones vacuous (the harness reported `NO TEETH` for each): "A TINT TOO CLOSE TO THE TEXT COLOUR" (Evening `#aec7e6` -> `#eeeeee`), "FEWEST-CHANGES" (inputs changed to pairs that resolve), "NO COMBINATION" and "a club with no colours" (fail input now a resolvable pair), "a pair is chosen only if it holds on EVERY theme" (None -> false so it can fail).
Added: `paletteThemes ()` (text >= 4.5, edge/dim/quiet >= 3.0, edge-strong is the least loud, ink on ground >= 12, ground is a warm hue, per theme) and: Daylight leaves a dark brand colour exactly alone; two one-theme-only pairs are refused; the saturation cap is below every chromatic semantic of either theme; `parseStoredTheme`; `themeAttr`.

## Behaviour change to know about (measured, not hidden)

Because a pair must now hold on BOTH themes, a near-black club primary reads as the ink on Daylight, so cards pairing it fall to the club's alternate colour or to plain. Example from the suite: LAFC/D.C. United still resolve (to alternates); `["#ffffff";"#0b1426"] vs ["#000000"]` (Spurs v Newcastle-style) now resolves to None where it used to resolve to a pair. **Coverage on the real slate was not re-measured against the frozen capture** (not done here): the tinted-card count on `2026-10-10` is the thing to compare before/after in Phase E's measurement pass.

## Browser checks (render-check 64 -> 74)

New section S: Daylight default; card white with a 1px solid frame; Daylight tints = `--team-light` and clear 4.5 on the card; the toggle flips Daylight -> Evening, repaints ground and label, stores `dark`; Evening tints = `--team-dark` and clear 4.5; the stored theme is on `<html>` at DOMContentLoaded (no flash) and survives a reload; a dark OS with nothing stored paints Evening with no script; a stored `light` beats a dark OS; rendered AA scan on both themes (382 text nodes each, 0 failures; large text owes 3.0).
Screenshots (1280 and 390, both themes): `outbox/theme-daylight-1280.png`, `theme-daylight-390.png`, `theme-evening-1280.png`, `theme-evening-390.png`.

## Rule 90: each new browser check broken on purpose in the built page, then restored

| break | caught by |
|---|---|
| `opacity: .5` back on `.desk-card__header` | the Daylight AA scan |
| the `[data-theme="dark"]` team-tint rule deleted | "on Evening every team name carries its DARK tint" |
| the boot script deleted | "stored theme is on html at DOMContentLoaded" AND "a stored light choice beats a dark OS" |
| the `prefers-color-scheme` block deleted | "a dark OS ... paints Evening" AND the Evening AA scan |
| card frame set to `border: 0` | first run: **NOT CAUGHT** (the check read `border-top-color`, which survives `border: 0`); the check was fixed to read width and style, then the break was caught |

## Not verified here

- The live site after deploy (this sandbox cannot reach workers.dev): the deployed-page probe runs on the runner after the push.
- Browsers other than Chromium; a phone viewport; Georgia's presence on target devices (not used yet).
- The 11 Phase A mutation entries are in a SEPARATE commit (see below).
- Whether `design-tokens`-style tooling elsewhere reads the old `:root` block: `grep` for the indigo hexes in `src scripts site test README.md CLAUDE.md` found them only in `Palette.fs` before the change.

## Gate

Phase A source commit: gate row results in the commit message. Mutation entries follow as a second commit and make `mutation-record` red until the sharded run records them (the precedent of `4226a46`); that is stated again in that commit.

## Mutation entries (second commit)

11 entries added (table 496 -> 507), all `origin: field-tonight` with `caughtBy`. Run locally on exactly those ids (`node scripts/mutation-check.mjs --ids ...`): **11 of 11 CAUGHT**, each on the named row: Daylight tint start (`min` -> `max`), the Evening lift stopping early, a tint measured against `Bg` instead of `Card2`, the cap taken from one theme, `choosePair` checking one theme, Daylight edge-strong too light, Evening dim-text too dark, the indigo returning, Daylight must left undarkened, a stored non-theme read as Daylight, `themeAttr` swapped. `node scripts/mutation-check.mjs --anchors`: 507 of 507 exactly once.

**BELOW THE BAR BY DESIGN (precedent `4226a46`):** the gate's `mutation-record` row is red until the sharded run records these 11 (13 of 14 rows, 93%); every other row passes. `.trigger-mutation-run` starts the runner run in this commit; its merged result, `outbox/mutation-latest.json` with `ok: true` over 507, is the done condition. `.trigger-gate-run` is triggered too so the committed `outbox/confidence-latest.json` is a runner record for Phase A.
