# CC session 2026-12-24: the Dossier's Game Intelligence block (GIO step 5, option 1)

Owner order: "Option 1 please", answering "Do you want me to build option 1 in field-tonight on this machine only, pushing nothing?"
Option 1: one block in the per-game Dossier from the relay's `GET /v2/gio`, carrying only what the page did not already show. No relay change.

## Built

- `src/Gio.fs`: the decoder now keeps a record whose `id`, `sport`, `league` or `state` is null or empty (the relay can send that; before, the
  whole record was dropped). It reads team figures, `status`, `situation` and `context.injuriesCount`. Pure rules for the block: which sports
  are asked, when a read is worth it, what is shown.
- `src/DossierView.fs`: the block "Game intelligence" after the box-score leaders. A failed read is named; nothing is drawn for an absent fact.
- `src/Program.fs`: one read per opened game; a game in play is read again when its Dossier is reopened or redrawn 30 seconds or more later.
- `src/BriefAge.fs`: `etClock`, for the block's "as of" time.

What it shows: down and distance or outs/count/runners and the last play (game in play, not soccer); team figures; ESPN's injury counts
(not for the NFL, where the page already lists the players). Soccer is never asked.

## Verified on this machine

- Suite: 1447 of 1447, 15 rows new. With stubs in place of the new rules, 12 of the 15 failed; the other 3 are the decoder rows, which passed already.
- Browser (`scripts/render-check.mjs`, mocked relay answered from captured bodies): 7 checks new.
- Mutation table: 12 entries new, 12 of 12 CAUGHT; the 10 earlier entries on `BriefAge.fs` and `DossierView.fs` re-run, 10 of 10 CAUGHT.
- The record `outbox/mutation-latest.json` was merged locally with `scripts/mutation-merge.mjs` from those runs and the 2026-12-19 record:
  1290 of 1290, `mutation-record-check` 0 problems. The other 1268 entries were not re-run.
- 9 deliberate breaks of the page wiring (`DossierView.fs`, `Program.fs`, `Gio.fs`): each failed a named check; the unbroken control passed 7 of 7.
- Confidence gate (`scripts/confidence.mjs`, full mode, Chromium): 15 of 15 rows passed on the staged change, on top of `e6ddcf2`.

## Found while testing

- The 30-second rule is also what stops a loop: without it each redraw asks and each answer redraws (16,431 reads on one open). The browser
  checks fail by name on that, and the mock leaves requests unanswered after 20 so the run does not crawl.
- No check covered a live game being read again in the real page; both breaks of that line passed all 6 checks. One check added.

## Not verified, and limits

- Nothing was pushed, so no deployed page has been read with this block.
- An open Dossier does not tick on its own for these sports: the live-score poll redraws it only when a win probability changes (read from
  `src/Program.fs`, not measured). The block's "as of" time says when its reading was taken.
- A failed read of a game the slate does not mark in progress is not retried until the page is reloaded.
- WNBA and MLB bodies were not read live. The college football capture in play predates the relay's team figures.
- The browser checks open an NBA final, a college football game in play and a soccer game. They open no NHL, NFL, CBB, WNBA or MLB Dossier.

## Found after deploy

Pushed and deployed 2026-12-24 (live `version.txt` = `f3a56d6`). Then the relay was asked sport by sport with the ids this page sends: **every NHL game answered 404**, so
every NHL Dossier shows "Game intelligence unavailable". NBA, NFL, CFB, MLB, WNBA and CBB answered 200. The cause is in the relay, which did not find an NHL game by
ESPN's id although its contract says it does; the fix is field-relay-nba `ea4afc3c8` and the page needs no change. It got through because the captured NHL body here
was fetched by the NHL game id, which this page never sends, and no NHL Dossier was opened in the browser check. The deployed page has not been rendered.

**Fixed the same day.** The relay fix is deployed (its run 51629795277): 27 of 27 NHL ids of 2026-12-20 to 12-22 answer. This page's build, served locally against the
deployed relay at 390 px, shows the block in 11 of 11 NHL Dossiers of 12-22. The deployed address itself has not been loaded, and no NHL game was in play.
