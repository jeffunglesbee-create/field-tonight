# 2026-12-29: the red-card section opens its evidence on a tap

Ask: owner "Yes to all" to a plan with "Red-card block: a tap shows the evidence".

## What changed

- `src/MatchChange.fs` `receipt`: what the tap shows. A reading keeps its own receipt (the head clause of
  `ArchiveBrief.traceableOfFinding`: facts with where each was read, the other explanations and their status, the sample, the limits).
  Where nothing is read, the counts with where each was read, the sample, and the limits from `DismissalSwing.limits`.
- `src/DossierView.fs`: the section's first line is a button (`claim-btn-what-changed`); the receipt is drawn under it and removed on
  the next tap. A line with nothing to show (untied records, no shot data) stays plain. The line's words are unchanged.
- `src/DismissalSwing.fs`: copied byte for byte from the laboratory (public `limits`, `Account.Sample`).

## Checked, and seen to fail first

- Suite: 1549 of 1549, three new rows with counterexamples.
- Mutations: `match-change-receipt-drops-the-bar`, `-drops-the-sources`, `-drops-the-reading`, each caught on its named row.
- Browser (`scripts/render-check.mjs`, relay mocked from captured bodies): 461 of 461, two new checks. With the line that draws the
  receipt removed, exactly those two failed (459 of 461); restored.

## The mutation record

Every mutation on the three changed source files was run again, 56 of 56 caught (`src/MatchChange.fs`, `src/DismissalSwing.fs`,
`src/DossierView.fs`), and `scripts/mutation-merge.mjs` merged them with the record of the previous run: `outbox/mutation-latest.json`
holds 1385 of 1385, 1329 of them carried. The whole table was not repeated.

## Not checked

The deployed page has not been read with the tap.
