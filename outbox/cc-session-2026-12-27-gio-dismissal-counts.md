# The full "What changed" section on matches with no reading (2026-12-27)

Owner: "1 please", to: show the full section on the 203 one-line soccer matches, with shot counts, explanations and a
plain statement when there is no reading.

## What the page shows now, where nothing is read
1. The same one line saying why ("The red card's effect on the shots: not read, ...").
2. Who was sent off, and the shots before and after the card taken by the side with the extra player.
3. "Also going on": the score before the card's minute, the next changes and the shots up to them, added time, and, with
   five shots a side, how often chance alone makes counts at least that uneven.
4. "Counted from the record. No effect of the red card is read from these counts." and when the data was read.

The line stands alone, as before, where there is nothing to count: the records cannot be tied to the two sides, a shot has
no side, or the record holds no shot at all. The heading now uses the class the other Dossier headings use.

## Built
`src/DismissalSwing.fs` and `src/Intelligence.fs` are byte-identical with field-laboratory's (built there first).
`src/MatchChange.fs`, `src/DossierView.fs`, `src/Suite.fs`, `scripts/render-check.mjs`, `scripts/mutations.mjs`.
The verdicts are unchanged.

## Found while checking
The new text was run over the 260 stored matches with a sending-off. 19 hold no shot at all, and the first build would
have said "no shot was taken" for them. Fixed: no counts for such a record. After the fix, over the 260: 211 get counts,
19 get the line only (empty record), 29 get the paragraph, 1 no longer has the card. No odd strings.

## Checked
1525 of 1525 suite rows. Gate: 15 of 15 rows, on the final tree, including the browser checks. 49 of 49 breaks on
`DismissalSwing`, `Intelligence`, `MatchChange` and `DossierView` caught; the other 1315 records in
`outbox/mutation-latest.json` are carried from the previous run. Broken on purpose in a scratch copy: the page without the
counts line and without the lone line turned three browser checks red and no other.

## Not addressed
The 5 matches that show nothing (no shot in the shot data, so the page treats the feed as failed) are unchanged.
