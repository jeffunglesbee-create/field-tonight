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

## Read on the public page, 2026-12-31

Pushed to `main` 2026-12-31 12:30 UTC as `699799c` (owner, 2026-12-30: "Yes to all, for all" to the three pushes if
the coverage reading passed; it passed at 11:06 UTC and the relay's deploy finished at 12:30 UTC). `verify.yml` run
`52964959150`: success, 26 of 26 steps. `deploy.yml` run `52965982752`: success, 15 of 15 steps. `version.txt` read
`699799c5fafa8d98f447f553c24bb3ff94aa7e40` at 12:39:18Z, the pushed commit.

**The notes do not show on the public page, and the relay's deploy does not change that.** The page asks the relay
for a finished game's archive brief only in the seven sports of `Gio.relayKey` (NBA, WNBA, NHL, NFL, CFB, CBB, MLB:
`wantGioJournalism` in `src/Program.fs`, since `fedac34` of 2026-12-27), and the relay writes player notes only for
soccer. So "Player archive notes" can be drawn (the four page rows above, on a mocked relay) and no request of the
live page would fill it. No ruling excluding soccer was found in this repo's records; the exclusion comes from that
function reusing the game-intelligence block's list of sports.

Measured with `outbox/player-notes-deployed-probe-2026-12-31.mjs`: a real browser on the deployed page, for
`EPL_2026-12-12_e401878742` (Man City v Chelsea), with the relay's own answer for that match fetched beside it.

| run | page version | notes the relay holds for the match | requests for its brief, of the page's relay requests | notes block | result |
|---|---|---|---|---|---|
| before the relay deploy, 12:08Z | `b6919c3` | 0 | 0 of 32 | not drawn | FAIL: the relay holds no note for this match |
| after the relay deploy, 12:29Z | `b6919c3` | 2 | 0 of 32 | not drawn | FAIL: the page made no /v2/gio/journalism request for this match, so it has no notes to draw |
| after both deploys, 12:40Z | `699799c` | 2 | 0 of 32 | not drawn | FAIL: the page made no /v2/gio/journalism request for this match, so it has no notes to draw |

In each run the Dossier opened, the page raised no error, and the control game `NBA_2026-12-26_e401910187` did make
the request and drew its brief, so the probe sees such a request when there is one. Manifests: the three `.json`
files beside the script; `.after-deploys.png` is the Dossier as read. Checked: one soccer match, one control, one
viewport. The probe's PASS has never been seen, since no page shows a note; it is seen the day the page asks.

**Corrected.** "Not verified" above says the live page "shows no notes until the relay change is pushed and
deployed". It shows none after it either. That line was written from the block's code and its mocked page rows; the
page's own request list was not read until 2026-12-31.

**STAGED (Rule 74).** What: the "Player archive notes" block. Blocked by: the page makes no request for a soccer
match's archive brief. Unblocked when: `wantGioJournalism` asks for the soccer competitions the relay holds match
records for. That changes the public page for every finished soccer match, so it is the owner's decision (asked
2026-12-31); nothing is built. Verify: `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node
outbox/player-notes-deployed-probe-2026-12-31.mjs` prints `RESULT: PASS`.

**Built locally, 2026-12-31 (not pushed).** The owner's yes of that day covered building the ask without pushing it.
`wantGioJournalism` now asks for a finished soccer match under the archive's own label for its competition. The record, with
what was verified and the reading of this probe on that build, is `outbox/cc-session-2026-12-31-soccer-archive-brief-ask.md`.
The public page is unchanged until a push is approved, so the STAGED status above still stands for it.

**For that decision.** The relay's answer for this match has two archive sentences besides the two notes, under the
story label "Routine hold": the relay has no label for a drawn match and this one ended 3-3. The page prints that
label above the brief (`src/DossierView.fs`, the kicker of `renderGioJournalism`), so asking for soccer would print
"Routine hold" on drawn matches until the relay has a label for them (relay `src/gio-journalism.js`,
`classifyStoryShape`). The kicker prints the relay's own label text, so a new relay label would show here without a
page change; a key this page does not know decodes to `RoutineHold` in its type (`shapeOfKey`, `src/GioJournalism.fs`).
