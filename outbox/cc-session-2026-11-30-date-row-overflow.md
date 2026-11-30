# Session 2026-11-30: the sideways scroll on narrow screens (handoff task 1)

**Measured, not assumed (real Chromium, the built page against the mocked relay, `scrollWidth` against `clientWidth`):** 27px of horizontal overflow at 390px, 56px at 360px, 94px at 320px, 0 at 1000px. (The handoff said 25px at 390; the page measures 27 here.) Elements past the right edge: only `input#date-picker` (+27.3px at 390) counts toward the page's width; the jump-bar links also end past the edge but sit in their own `overflow-x: auto` strip, which scrolls inside itself and does not widen the page.

**Cause:** the date row (`.datenav`, one non-wrapping flex line) holds five controls that need about 398px: 44 + 93 (`#viewed-date`, `min-width: 10ch`) + 44 + 60 (Today) + 135 (the date input) + four gaps. A 390px screen leaves it 351px. The Today button was also being squeezed from 60px to 44px (its label crowded).

**Change (CSS only, `site/index.html`):** `#date-picker { min-width: 0; flex: 0 1 auto }` so the picker may shrink instead of pushing the page; at `max-width: 480px` the gap tightens and `#viewed-date` leaves the layout (visually-hidden clip, NOT `display: none`: it is the `aria-live` region that announces a date change, and it keeps its text).

**Premise tested, not assumed:** hiding the visible date text is safe only if the picker, which stays visible, shows the same day. Checked in the browser at 390, 360 and 320px with `?date=2026-10-10`: picker value and announced text both equal 2026-10-10. (My first screenshot showed 11/29/2026 in the picker because my probe loaded `/` without `?date=`; that was the probe, and the check above is what settled it.)

**Verified (commands run):**
- New render-check section O (390, 360 and 320px: no sideways scroll and no date-row control past the edge; the date still announced; the picker shows the slate's day). RED on the unfixed CSS with the measured overflow (27, 56, 94px), so it can fail. GREEN after the fix. `render-check --self-test` extended with `overflowVerdict` cases and its MUST-FAIL row.
- `node scripts/render-check.mjs`: 53/53 (was 44).
- A screenshot of the fixed 390px header was read: arrows, Today and the date picker on one line, nothing clipped.

**Also changed:** `scripts/render-check.mjs` takes `PW_CHROMIUM_EXECUTABLE` (a browser binary to use instead of Playwright's own). The authoring sandbox ships Chromium 1243 and this repo's Playwright expects another build, so the browser row could not run here before; it can now.

**Not verified:** viewports below 320px; iOS Safari (a date input renders differently there; only Chromium was measured); the deployed page (the deploy follows `verify`).
