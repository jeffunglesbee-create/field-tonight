# 2026-12-19: the post-game brief cut off in all places

Owner, with a screenshot of Birmingham v West Ham on field-tonight (card and Dossier): "Post game brief cuts off in all places". The debrief's "FIELD WAS WATCHING" text ended "... West Ham moves to 10th with 31 points throu…".

## Cause (read, then confirmed by the suite and the browser)
Two sites cut a brief:
1. `Debrief.buildFieldWasWatching` (the debrief on every card and in the Dossier): "compact excerpt", `Length <= 300` else `Substring(0, 297) + "…"`. This is the cut in the screenshot (298 characters).
2. `DossierView.excerpt` (the rail's Inspector Preview): first `". "` or 160 characters with an ellipsis. It also ended the preview at "St." in "at St. Andrew's Stadium", which is this very game's first sentence, and ended a long first sentence in "…".
Not cuts of the brief: `CardForecast` (a forecast reason, 80 characters) and `Editorial` (an aggregate note). Left alone.

## Fix
- The debrief shows the brief whole (trimmed; a blank one is none). It sits in a collapsible block, so the length costs nothing.
- The rail preview is the first sentence, whole, by `Edition.splitLede`, which already knows an abbreviation ("St.") and an initial ("J. Ajala") from the end of a sentence (Rule 62: one sentence rule, not a second one).

## Verified
- Suite 1432 of 1432: the two old rows that pinned the cut were replaced by rows for lengths 120, 300, 301 and 2000, trim, blank, and the preview (the St. Andrew's brief, a first sentence over 160 characters, no sentence end).
- Mutation table 1278 of 1278 CAUGHT: the two entries that pinned the cut were removed, seven written (cut again, cut at 301, not trimmed, blank kept, preview capped, preview split on the first ". ", preview the whole text), and the 12 existing entries on the two files re-run; merged locally, `mutation-record-check` 0 problems.
- Browser: a new render-check scenario lengthens every brief of the day past 300 characters and requires each debrief text to be longer than 300, to have no ellipsis and to equal its brief. With the 300-character cut put back on purpose it went red (401 of 402); with the fix, 402 of 402.

## Not verified
The deployed page after the deploy of this commit; the screenshot's game is a live-day game, so the check is the same scenario on the deployed site once it is up.

## Every card on the page (added 2026-12-19)

Owner: "Check the other game cards on the live site." `scripts/live-card-probe.mjs --all` (workflow `live-card-probe`, input `all: true`) loads the deployed page once, judges every card's debrief against the relay briefs for that game (keys: id, bare event id, `espn:<id>`), opens the Dossier for each judged card, and writes `outbox/live-card-probe-all-latest.json` with its coverage in the output (Rule 91). Pure summariser `summariseAll` has self-test rows; 14 of 14 mutants caught (`node scripts/mutate-live-card-probe.mjs`).

## Overnight view (added 2026-12-21)

Question (owner, "Check the page"): during the relay's dead hours (03:00-09:59 UTC), what does the deployed page show for a game that is over but has no `finalized_at` yet? `scripts/live-card-probe.mjs --overnight` (workflow input `overnight: true`) reads every card (status text, whether it carries a debrief), joins each to the relay's row by id, and counts games with no `finalized_at` that started 4+ hours before the run. Output `outbox/live-card-probe-overnight-latest.json` with coverage. Pure `summariseOvernight` has self-test rows; 19 of 19 mutants caught.
