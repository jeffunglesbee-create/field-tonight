# Session 2026-11-30: Phase B, ET hour constants, By Window / By Network labels, live ticker, quiet footer, loud failure banner

Spec: `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` 3c (D4 ruling: evolve `header.masthead` in place), 3d (Option 1 labels), 3e (one source for the ET hour cuts).
Before building, the premises were probed and two were refuted: there is no Night Owl constant (3c), and `By Time` already was the window view (3d). Both are in the CC-CMD.

## Three concerns, three commits

1. **`src/Editorial.fs`, `src/Scoreboard.fs`, `src/Suite.fs`: the ET hour literals become `EARLY_EVENING_ET_HOUR = 17`, `PRIME_START_ET_HOUR = 19`, `NIGHT_OWL_ET_HOUR = 21`.** `Scoreboard.timeWindowOf` and `Editorial.buildStayUpSignal` both read them, so the Stay Up gate and the Prime bucket cannot drift apart. The bucket LABELS are built from the same constants (`pm hour`), so a name cannot say 7 while its cut says 8, and the order list (`timeWindowOrder`) sits beside the labels. Behaviour is unchanged: the pre-existing rows (19:00 Stay Up edges, Prime vs Afternoon) pass untouched. Six new rows: each of the three cuts on both sides (EST in late November, so 17:00 ET = 22:00Z), the hour just before each, "Stay Up and Prime are the same hour", and the bucket order. The prototype's "9:30 PM ET" is not adopted (the code is hour-granular).
2. **`src/Scoreboard.fs`, `scripts/render-check.mjs`: `TV Guide` -> `By Network` and `By Time` -> `By Window`, labels only.** Mode keys `"time"`/`"tv"` and both groupings are unchanged, so `tvNetworksOf`'s Suite row is untouched. `grep -rn -i "tv guide" src site scripts` returns **0** (the check that proves it spells the retired name as `['tv','guide'].join(' ')` so the file is not itself a match; the first draft of that check was).
3. **`site/index.html`, `src/Program.fs`, `scripts/render-check.mjs`: the live ticker, the quiet footer, the failure banner.**
   - `#live-now`, `#live-now-freshness`, `#live-now-refresh`, `#live-now-draws` moved out of the closed `#status-drawer` into `#live-ticker`, one line directly under the masthead (after the empty banner slot): the line scrolls inside itself (the jump bar's pattern), never the page. The dot pulses only while something is live (`data-live`), guarded by `prefers-reduced-motion`. `#tennis-draw-picker` and `#live-now-drawer` stay in the drawer. Every id kept.
   - `#decode-status`, `#schedule`, `#brief-coverage` moved to `<footer id="telemetry">`. In the footer's own words nothing is lost: same ids, same writers.
   - `#failure-banner` (`role="alert"`, hidden while healthy) is the first thing beneath the header. `syncStatusPill` mirrors `#decode-status` into it for `failed` and `warn` (`--red` / `--caution`, 2px frame) and hides it again when healthy; `failed` already cleared the cards. The footer keeps the same words.
   - The masthead was tightened (row gap, padding) and the theme toggle moved into the brand row to stay inside the budget (below).

## Height budget (owner: first card <= 322 px at 1280, no worse than 445 px at 390)

Measured in real Chromium on the 2026-10-10 fixture slate, before Phase B (other session, same method): 322 / 445. With the ticker added and nothing else changed: **360 / 491**, over on both. What recovered it:
- **A defect found while measuring: `#my-slate` carries `hidden` while empty and still painted as a blank 19 px bar with an accent edge above the scoreboard on EVERY load** (`.my-slate { display: ... }` outranks the attribute). A global `[hidden] { display: none !important; }` fixes it (and is the gotcha the handoff names for the Dossier). That alone is worth 27 px.
- Masthead row gap .45 -> .3 rem, padding .35 -> .25 rem, bottom margin .5 -> .35 rem.
Result: **311 px at 1280 and 445 px at 390** (at the budget exactly on mobile, with no slack). A browser check asserts both numbers.

## Rule 90: each new browser claim broken on purpose in the built page, then restored

| break | caught by |
|---|---|
| the global `[hidden]` rule deleted | the chrome budget (354 / 481) and the older "first card above 340px" check |
| the banner moved after `<main>` | "ticker directly beneath the masthead" and "a relay failure is LOUD at the top" |
| the reduced-motion guard deleted | "does not pulse when the viewer asks for reduced motion" |
| the telemetry footer moved into the header | the budget (378 / 532), the footer check |
| labels reverted in the compiled bundle | the label check and the zero-retired-name check |
| the ticker allowed to wrap | six checks (the sideways-scroll checks at 390, 360 and 320 among them) |

## Observation, not touched (Rule 69)

`site/index.html` uses `var(--border)` 40 times, `var(--muted)` 27 times and `var(--edge)` 3 times, and **none of the three is defined anywhere** (checked at the pre-Phase-A commit `f02151d` too: 0 definitions in the stylesheet or the generated tokens). An undefined custom property inside `border: ... var(--border)` makes the whole shorthand invalid at computed-value time, so those 40 borders have never been drawn; the 27 `color: var(--muted)` inherit the ordinary text colour. Fixing it would change the look of the page in about 70 places, so it is not done here. It belongs to its own change, with a decision on which token each use should take.

## Not verified

- The live site after deploy (workers.dev is unreachable from this sandbox): the deployed-page probe on the runner.
- Phone and other browsers; the first-card number is for the 2026-10-10 fixture slate, not for a slate with a failure banner or a long live line.
- The footer is the body face with tabular numerals, NOT a monospace: `Typography.Font` is a closed union of two faces and a third is a compile change. The owner's brief said "monospace"; this is a stated departure.
- The mutation entries for these changes are in a separate commit, with the same BELOW-THE-BAR-BY-DESIGN note as Phase A's until the runner records them.
