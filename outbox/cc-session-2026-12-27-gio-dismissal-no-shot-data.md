# A match with no shot-by-shot data says so (2026-12-27)

Owner: "Yes, say there's no shot data and push both", to: make the 5 blank matches say there is no shot data.

## Found
The 5 pages that showed nothing under the red card (BSD ids 587712, 587846, 587847, 587849, 587861): the relay answers
200 with `shotmap: []`, team shot totals in `stats`, and a red card in the incidents. The page treated the empty list as
a failed read, so the line never appeared.

The line says there is no shot-by-shot data, not that there is no shot data: the team totals exist.

## Changed
- `src/DismissalSwing.fs` (byte-identical to the laboratory's): a full-time record with no shot answers `Unavailable`.
- `src/SoccerMatch.fs` `answersWithNoShot`: an empty list is an answer only when the body names the match.
- `src/Program.fs`: for a finished match, such an answer is read where no stored copy does better. It is not cached.

A stored copy with no shot read as "too few shots"; it now reads as no shot-by-shot data too.

## Checked
- The new browser check failed before the page change. 452 of 452 after it.
- A second browser check (an answer that does not name the match) failed with the name test removed: 451 of 452.
- 1541 of 1541 suite rows. 1376 of 1376 anchors, 0 not exactly once.
- 52 of 52 mutations in the three method and reader files caught today (none target Program.fs); the merged record holds
  1376 of 1376, 1324 of them carried from earlier runs.
- Gate: 15 of 15 rows (`node scripts/confidence.mjs`, system Chromium).
