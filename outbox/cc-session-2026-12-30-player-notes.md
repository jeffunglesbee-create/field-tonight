# Player notes in the Dossier: page check and count wording (2026-12-30)

Owner: "Build the player reader". The reader is in field-relay-nba (`src/gio-r2-depth.js`, its record is
`outbox/cc-session-2026-12-30-player-reader.md` there). This repo's part: the page was already able to draw
the notes (held back since 2026-12-27), so what changed is its check, one wording fix and two comments.

## Changed

- `scripts/render-check.mjs`: four rows in section BB. A body with no notes draws no block; two players draw
  their name, club and window with one button per sentence; a click opens the receipt with the counted facts and
  limits; one player is counted as "1 player".
- `test/fixtures/gio-actor-memory-relay-2026-12-30.json`: the `actorMemory` the relay's own
  `loadSoccerR2Enrichment` produced for Man City v Chelsea of 2026-12-12, run on the match records read from
  the live `/bsd/r2/read` on 2026-12-30 (C. Palmer and M. Rogers). The body it is put on is another game, as
  the journalism fixture already is: these rows prove the drawing, not the join of a game to its notes.
- `src/DossierView.fs`: the summary said "1 players". The STAGED comment there and in `src/GioJournalism.fs`
  is replaced.

## Verified

- Before the fix the "1 player" row failed (464 of 465). After it: 465 of 465 (Chromium, this container).
- The block removed on purpose: the two-player row failed; the source was restored and rebuilt.
- The gate (`scripts/confidence.mjs`): the result is in the commit message.

## Not verified

- The live page: it shows no notes until the relay change is pushed and deployed. Nothing was pushed.
