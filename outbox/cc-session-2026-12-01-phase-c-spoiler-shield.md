# Session 2026-12-01: Phase C part 2, the page-wide Spoiler Shield

Spec: CC-CMD 3f (owner, 2026-11-30): defaults off, persists in `localStorage` inside try/catch ("a reload during a tape-delay watch shouldn't suddenly spoil the score"), masks scores everywhere, hides post-game debrief text and drama traces, keeps One to Watch and broadcast access visible.

## What changed
- `src/Shield.fs` (new, pure): the storage key, `parseStored` (only the exact word `on` is on; anything else, a typo or a missing value, is OFF: a guess never hides scores), `encode`, the button words and the ribbon words.
- `src/Program.fs`: `applyShield` sets `html[data-shield]`, keeps `#desk.is-spoiler-free` in step (so the per-card Reveal that already existed keeps working), labels both buttons, shows or hides `#shield-ribbon`; `setShield` stores (try/catch: a refusing storage is not an error). The scoreboard's own "Hide scores" button now asks the page to flip (`Scoreboard.shieldHook`): ONE switch, not two.
- `site/index.html`: masthead `#shield-toggle`, the amber ribbon, and the masking rules: card scores and live clocks and the rail's score line blur, post-game debriefs, debrief layers, the Morning After digest and the drama sparkline are removed. One to Watch and the broadcast lines are not touched. The chrome budget holds (first card 303 px at 1280, 437 at 390).

## Verified
- Suite 731 -> 736 (5 Shield rows) and 4 mutation entries, run locally: **4 of 4 CAUGHT**. One row first had no teeth (`NO TEETH`: a round-trip that holds for both inputs) and was rewritten with a counterexample.
- render-check 99 -> 106: off by default; on blurs card scores and the rail, removes debriefs, shows the ribbon, keeps One to Watch, stores `on`; per-card Reveal still unblurs one score; a reload keeps it on; the scoreboard's button drives the same switch; a stored non-`on` value is off; with `localStorage` throwing the page loads without error and the switch still works for the session. Broken on purpose in the built page: blur rule removed, debrief rule removed, rail unmasked, storage key changed in the bundle (3 checks), ribbon hidden (2): **all caught**. The "any stored value counts as on" break could not be applied to the minified bundle; that claim is proved by the pure `parseStored` rows and their mutation, and by the browser check with a stored `maybe`.

## Not done / not verified
- Masks cover the surfaces that exist today: card scores and clocks, the rail, debriefs, sparklines, the Morning After digest. The Dossier (Phase D) and any future score surface need their own mask; the suite cannot see a surface that does not exist yet. My Slate shows matchups only (no scores), checked by reading `renderMySlate`, not by a rendered scan of every text node for a digit pair.
- Mutation entries are not yet on a runner (end-of-phase run); `mutation-record` stays red until then (BELOW THE BAR BY DESIGN, precedent `4226a46`).
