# The page asks for a finished soccer match's archive brief (2026-12-31)

**Pushed 17:12 UTC and deployed 17:22 UTC the same day, and read on the public page.** The last section, "After the push", has
the push, the runs and the two reads. The sections before it were written before the push and are left as written, except the
lines that said nothing was pushed.

**The order.** Asked on 2026-12-31: "Want me to (1) push those five record commits to main in field-relay-nba,
field-laboratory and field-tonight, and (2) build locally, without pushing, the field-tonight change that asks for soccer
matches, plus a relay label for drawn matches?" The owner's answers: "Yes, save it, add the line and push", then "that applies
to 1 and 2 and the winter classic item(s) from above". This is the page's half of part 2. When this was written nothing here
was pushed and a push needed a new yes; that yes came later the same day ("After the push").

**What it resolves.** `outbox/cc-session-2026-12-30-player-notes.md`, STAGED: "Player archive notes" could be drawn and no
request of the page would fill it. The page asked for a finished game's archive brief only in the seven sports of
`Gio.relayKey`, and the relay writes player notes only for soccer.

**Records read first (BUILD-ON-A).** Searched by content, pattern
`wantGioJournalism|relayKey|gio/journalism|actorMemory|Player archive notes|Archive brief`, over `docs/` of the four
repositories and this repository's `outbox/*.md`. Found: none in this repository's `docs/` or jubilant-bassoon's; two in
field-laboratory's (`CC-CMD-2026-12-26-gio-archive-journalism-landing.md`, `GIO-PLAYER-INTELLIGENCE-PLAN-2026-12-31.md`); four in
field-relay-nba's (`CC-CMD-2026-11-22-nhl-feed-espn-event-id.md`, `CC-CMD-2026-12-27-bsd-lineups-capture.md`,
`CC-CMD-2026-12-28-gio-editorial-wiring.md`, `CC-CMD-2026-12-28-wc-same-group-finals.md`); and four earlier session records here
(2026-12-26 click-for-claim, 2026-12-27 pass 2, 2026-12-28 pass 2 landing, 2026-12-30 player notes). Each was read for its
status, rulings and holds. No ruling or hold keeps soccer out of this ask; the exclusion came from `wantGioJournalism` reusing
the game-intelligence block's list of sports (`fedac34`, 2026-12-27). The route's work order is field-laboratory
`docs/CC-CMD-2026-12-26-gio-archive-journalism-landing.md` (open; its item 6 is the level-finish label). The held player
plan (`docs/GIO-PLAYER-INTELLIGENCE-PLAN-2026-12-31.md` there) is not touched: this is no step of it.

## Changed

- `src/GioJournalism.fs`: `askSport` decides whether a game's brief is asked for and under which `sport`. The seven US team
  sports go by the relay's keys, as before. A soccer competition goes by the archive's own label for it (`Desk.sportMeta`:
  "EPL", "La Liga", "FIFA World Cup"). Every other sport is not asked for. `shapeOfKey` reads the relay's story key
  `level_finish`.
- `src/Program.fs`: `wantGioJournalism` asks `GioJournalism.askSport` where it asked `Gio.relayKey`. One code line, and a
  two-line comment above it. `Gio.relayKey` still decides who asks `/v2/gio`; that block is unchanged.
- `src/ArchiveBrief.fs`: field-laboratory's copy at its local commit `f8edc888`, byte for byte (`cmp`): the `LevelFinish`
  shape, its label "Level finish", and its one branch in `classifyShape`.
- `src/Suite.fs`: six rows in "Archive journalism & click-for-claim".
- `scripts/render-check.mjs`: section BC, four checks, on two new fixtures in `test/fixtures/`:
  `context-2026-12-12-epl-subset.json` (four EPL rows cut by `scripts/subset-fixture.mjs` from the slate the relay served on
  2026-12-31 at 13:56 UTC) and `gio-journalism-epl-man-city-chelsea-served-2026-12-31.json` (the body the relay served for Man
  City v Chelsea of 2026-12-12 at 13:48 UTC, whole).
- `scripts/mutations.mjs`: ten entries, six written here and the laboratory's four for the story shape. The table holds 1,395.
- `outbox/player-notes-deployed-probe-2026-12-31.mjs`: `PROBE_SITE`, so the same probe reads a build served from this checkout.
- New in `outbox/`: `soccer-archive-brief-ask-probe-2026-12-31.mjs` and `soccer-archive-brief-refused-read-2026-12-31.mjs`.

**Why the archive's label and no new key.** The relay finds the row by its ESPN event id and its day, and needs only a
`sport` that is not empty (`handleV2GioJournalismRoute`, field-relay-nba `src/gio-journalism.js`). The label is what the
archive calls the competition and what this page already decodes, so no table of soccer keys is added on either side. A label
with a space is percent-encoded by `GioJournalism.route` ("La%20Liga").

**ADR-002.** The page pulls one finished game's brief when its Dossier is opened. Nothing is pushed to the reader, nothing is
ranked, and the relay computes what it computed.

## Client consumer (Rule 65)

- **Relay contract:** `GET /v2/gio/journalism?sport=<any non-empty>&date=<YYYY-MM-DD>&event=<ESPN event id>`, 200 for a row the
  archive marks finished, 404 otherwise; `Cache-Control: public, max-age=300`. Unchanged by this work.
- **Consumer:** `wantGioJournalism` (`src/Program.fs`) asks once per finished game when its Dossier opens;
  `GioJournalism.fromString` decodes; `DossierView.renderGioJournalism` draws "Archive brief" and, inside it, "Player archive
  notes". A read that fails draws nothing and is not asked again.
- **Integration status:** VERIFIED on a build of this checkout against the live relay (below) and, since the push, on the
  public page ("After the push").
- **Known mismatches:** none.

## Verified here

Each line names the command and where its output is. Times are UTC, 2026-12-31.

- **Suite.** `node build/VerifyMain.js`: 1557 of 1557 on the final source (14:42). Red first: with `askSport` still asking as
  before and `shapeOfKey` without the new key, 1553 of 1556, the three rows "the archive brief is asked for the US team sports by
  the relay's keys, for a soccer competition by the archive's own label, and for nothing else", "every soccer competition is
  asked for under a string the page reads back as that competition" and "the relay's story key level_finish decodes to the
  level-finish shape, whose own label is the one the relay serves" failing (13:51). The two story-shape rows came with the
  laboratory's file and were seen red there (its record of this date). The sixth row, the percent-encoding one, was written
  after its code; what shows it can fail is its mutation entry below.
- **Page check.** `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/render-check.mjs`: red first, 465 of 469 with
  the four checks of section BC failing while `wantGioJournalism` still asked `Gio.relayKey`; then 469 of 469, exit 0. Its own
  coverage line: one browser (Chromium), a relay answered from captures, not the live relay.
- **Mutation.** `node scripts/mutation-check.mjs --ids <15 ids> --out <file>` (14:13 to 14:40): 15 of 15 CAUGHT, each tree
  restored clean. They are every entry on the two changed files that have entries: 11 on `src/GioJournalism.fs` (6 new, 5
  existing) and 4 on `src/ArchiveBrief.fs` (new). `ask-leaves-soccer-out` and `ask-soccer-under-a-made-up-key` turn three rows
  red, `ask-every-sport` two, `ask-us-sport-under-its-label`, `route-sport-not-encoded` and `level-finish-key-not-read` one
  each; the four story-shape entries turn one or two. `node scripts/mutation-merge.mjs` then
  `node scripts/mutation-record-check.mjs`: `outbox/mutation-latest.json` holds 1395 of 1395, 0 problems, 1380 of them carried
  from the record of 2026-12-29 (all on files this change does not touch). The whole table was not repeated.
  `node scripts/mutation-check.mjs --anchors`: 1395 of 1395 found exactly once.
- **The ask and the decoder over the live relay.** `node outbox/soccer-archive-brief-ask-probe-2026-12-31.mjs <dates>` runs the
  page's compiled `Desk.decodePayload`, `GioJournalism.askSport`, `route` and `fromString` over whole slates.
  - 2026-12-12 and 2026-12-30 (`.out`, `.json`, 14:46): 63 of 63 soccer games asked for answered 200 and decoded, 37 with
    player notes; the other sports, 37 of 37, as before. PASS.
  - Nine more dates, 2026-06-20 to 2026-12-06 (`.wide.out`, `.wide.json`, 14:44): 187 asked, 182 answered and decoded, 5 answered
    404. The probe prints FAIL by its own rule, and that rule stays: the five are the World Cup rows under "Observed".
  - Both runs together: 11 dates, 15 competitions, 250 soccer asks, 245 answered and decoded, 87 with player notes; other
    sports 262 of 262.
  - Broken on purpose (`.broken-on-purpose.out`, 14:50): a copy that asks for a wrong event answers 0 of 63 (404 "game not
    found in archive") and a copy that changes the body's schema before decoding decodes 0 of 63. Both print FAIL.
- **A comment reworded after the mutation run.** One doc comment above `askSport` put the words of the question in quotation
  marks as the owner's; it now points at this record. No code line changed. Build, suite and anchors were run again after it
  (the 14:42 figures above).
- **Gate.** `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs` (14:52:43 to 15:02:08): all 15 rows
  passed, and it printed `confidence 100% (15 of 15 rows)`, `mode full; HEAD dd8db36; tree DIRTY (uncommitted changes were
  scored)`. It scored the staged tree of this commit; its browser row took 395 s. The only changes made after it ran are in
  this file: this paragraph, the `src/Program.fs` line under "Changed", and the last paragraph under "Observed".

## Not verified

- **The public page** was not verified when this was written: nothing was pushed, and the deployed page asked for no soccer
  match. Read since: "After the push".
- **This build in a browser against the live relay.** Not verified when the change was committed (`586e635`): the read then
  was of a build of the working tree. Read since on a build of that commit, under "Read on a build of commit `586e635`" below.
- **"Level finish" as served.** The deployed relay still calls a level score "Routine hold": of the 54 level soccer scores in the
  probe's reads, 52 came back "Routine hold" and 2 "Quiet crack". The page prints the relay's label, so it prints "Level finish"
  only once the relay's own local commit is deployed. What holds the new key here is a suite row and a page check on a fixture.
  The relay's commit was deployed at 17:05 UTC, and the public page prints "Level finish" for the match read: "After the push".
- **Other browsers.** Chromium only.
- **The 1380 carried mutation verdicts.** `mutation-run.yml` repeats the table on a runner. The push has happened; the run has
  not been dispatched, and a dispatch needs the owner's yes.
- **Phone widths for the new block.** Read once at 390 and 320 px on a build of the working tree (ten opens: no sideways scroll,
  the block drawn, no page error). No committed check opens a soccer Dossier at those widths.

## Read on a build of commit `586e635` (recorded by the commit after it)

- **The build.** `npm run build` (15:03:43 to 15:04:22): `public/version.txt` is
  `586e6354208308dc6a539b4d717bb28b975f0998`, the commit itself. `public/` was served on 127.0.0.1:8765 by a server started and
  stopped inside the same command, and read in Chromium against the LIVE relay.
- **A soccer match with notes.**
  `PROBE_SITE=http://127.0.0.1:8765 PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/player-notes-deployed-probe-2026-12-31.mjs local-build`
  (15:04:30 to 15:04:40): `RESULT: PASS`. Manifest `outbox/player-notes-deployed-probe-2026-12-31.local-build.json`, picture
  `.local-build.png`. For Man City v Chelsea of 2026-12-12 the page asked
  `/v2/gio/journalism?sport=EPL&date=2026-12-12&event=401878742` once, was answered 200, and drew "Archive brief" (kicker "Routine
  hold · 206 archived EPL games (2026-05-09 to 2026-12-30)") and "Player archive notes", "2 players": C. Palmer and M. Rogers,
  the two the relay holds, four sentences. A click on a sentence opened its receipt. No page error. The control game (Trail
  Blazers @ Wizards, NBA, 2026-12-26) asked under `sport=nba` as before and drew its brief with no notes block.
- **A refused match.** The same command with `outbox/soccer-archive-brief-refused-read-2026-12-31.mjs local-build` (15:04:40 to
  15:04:54): `RESULT: PASS`. Manifest `outbox/soccer-archive-brief-refused-read-2026-12-31.local-build.json`. Netherlands v
  Sweden of 2026-06-20 was asked for once (`sport=FIFA%20World%20Cup`, event 760447), answered 404, drew no block and raised no
  page error; the control drew its block.
- **In the picture, and not this change's.** The kicker reads "Routine hold" over a 3-3 score: that is the deployed relay's
  label (see "Not verified"). The stored recap above the brief opens with an echoed header, "FIELD GAME BRIEF Chelsea @ Man
  City | Full Time | NBC": a stored text, not touched here.
- **Coverage.** One soccer match with notes, one refused match, one control game of another sport; one viewport (1000 px), one
  browser, one read of each. During the two reads this sandbox's network refused one connection to statsapi.mlb.com (the
  proxy's own report); neither probe reads that host.

## STAGED (Rule 74): unblocked and read, 2026-12-31

- **What was staged:** the soccer ask on the public page.
- **What blocked it:** the commits were not pushed. **What unblocked it:** the push of 17:12 UTC and the deploy after it.
- **The two commands, run after the deploy: both pass.**
  `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/player-notes-deployed-probe-2026-12-31.mjs after-push`
  printed `RESULT: PASS`, and its manifest's `deployedVersion` is the pushed commit;
  `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/soccer-archive-brief-refused-read-2026-12-31.mjs after-push`
  printed `RESULT: PASS`. Their manifests and what they hold are under "After the push".
- **Order.** The page change worked against the relay as deployed before its own change: every figure above was read from it.
  The relay's two commits (the level-finish label, and the quoted sentence that stopped at an initial) were pushed and deployed
  first, at 17:05 UTC, and this repository was pushed after the relay served the label. So no drawn match went public under
  "Routine hold" and no quote was shown cut at an initial. What the quote change did to the briefs is in "Observed, not acted
  on" below: it removed the cut quotes, and for 7 of the 12 briefs it left no quoted line at all.

## Observed, not acted on

- **World Cup rows are refused.** All 5 final World Cup rows asked for answered 404 "game not finalized in the archive". The
  archive holds a score and no finished time on 99 of its 103 scored World Cup rows, and on 47 league rows of May to July 2026
  (EPL 26, MLS 10, La Liga 6, Ligue 1 2, three UEFA finals 1 each); no soccer row dated 2026-09-01 or later lacks it (D1,
  read-only, 2026-12-31). For such a match the page asks, is refused, draws no block and shows no error: read in a browser with
  `outbox/soccer-archive-brief-refused-read-2026-12-31.mjs` (Netherlands v Sweden, 2026-06-20). The fix would be a write to the
  archive, which is the owner's decision.
- **Rows with no ESPN id are not asked for.** 7 final soccer rows on the 11 dates, all MLS.
- **Player notes by competition** (matches with a note, of matches answered): EPL 20 of 27, EFL Championship 17 of 27, La Liga
  10 of 15, UEFA Europa League 10 of 19, MLS 9 of 22, Ligue 1 8 of 13, Bundesliga 7 of 12, Serie A 6 of 11; none in the UEFA
  Champions League (27), EFL League One (25), EFL League Two (24), UEFA Europa Conference League (18), FA Cup (4) or EFL
  Trophy (1). The relay decides which matches carry notes; nothing here changes it.
- **A quoted sentence cut at an initial.** The brief quotes FIELD's write-up of a side's previous match, and the relay stopped
  that quote at a player's initial (`FIELD noted: "R."`). It shows on 12 of the 279 briefs with a quoted line on these 11 dates
  (10 soccer; and 2 NFL ones, which the relay already serves to the public page's NFL ask). Fixed in field-relay-nba as its own
  commit, which the owner did not ask for and can decline: its record is `outbox/cc-session-2026-12-31-quote-initial.md`
  there. **Measured after its deploy (17:05 UTC), on the same briefs:** none of the 12 prints a cut quote; 5 print the whole
  sentence; 7 print no quoted line, because the whole sentence takes the brief past the relay's limit of 3 numerals and the
  clause is left out. This page prints the brief's clauses and nothing else of the quote, so for those 7 matches a reader sees
  no earlier-outing line. The limit was already leaving that line out of 74 of the 279 briefs. None of the 12 was opened on
  the public page; the figures are the relay's (`outbox/gio-journalism-deploy-diff-2026-12-31.out` there).
- **The relay's database refused reads while two probes ran together.** At 14:44 the first final run of the ask probe got 500
  `D1_ERROR: D1 DB is overloaded. Too many resources consumed within a 10 second window.` on 45 of its 100 asks
  (`.overloaded-1444Z.out`). Cause: it ran beside a second probe of mine reading the same route from the relay checkout, four
  asks at a time each. Run again alone two minutes later it passed (63 of 63). The page asks for one match when its Dossier is
  opened and never for a slate, so this change adds no such load. Requests from other readers in that window may have been
  refused too; that was not measured. Probes of this route now run one at a time.
- **`src/ArchiveBrief.fs` has its own sentence cutter** (`firstSentence`, the laboratory's file) that stops at the first full
  stop, question mark or exclamation mark. Its two uses are inside `compose`, and nothing in this repository calls `compose`
  (`grep -n "compose" src/*.fs` finds its definition and an unrelated comment in `src/Desk.fs`; the laboratory's suite calls
  it). The page shows the relay's text. Not changed.

## After the push (2026-12-31)

Times are UTC.

- **The yes.** A status note gave the owner the number of local commits waiting in each repository ("relay 4, laboratory 2,
  field-tonight 2, app 1"), and the owner answered "Yes, push all four once the run passes". The app, the relay and the
  laboratory were pushed at 16:24. This repository was held until the relay served the new label (17:05 deploy, read at 17:08)
  and pushed at 17:12:35: `dd8db36..bc2a2f0` on `main`, nothing behind.
- **The runs.** `verify` run `53006174909`: success, 26 of 26 steps, 17:12:38 to 17:20:54. `deploy` run `53007394411`: success,
  17:20:55 to 17:22:31. The deployed page's `version.txt` then read `bc2a2f00ceb3b6cc12926a7f06d12b1411be7165`, the pushed commit.
- **A soccer match with notes, on the public page** (17:23:10). `RESULT: PASS`; manifest
  `outbox/player-notes-deployed-probe-2026-12-31.after-push.json`, picture
  `outbox/player-notes-deployed-probe-2026-12-31.after-push.png`. For Man City v Chelsea of 2026-12-12 the page asked the relay
  once (`/v2/gio/journalism?sport=EPL&date=2026-12-12&event=401878742`, answered 200) and drew "Archive brief" with the kicker
  "Level finish · 206 archived EPL games (2026-05-09 to 2026-12-30)" and "Player archive notes", "2 players" (C. Palmer and M.
  Rogers), shown as the relay holds them; the receipt opened on a click; no page error. The control, an NBA game of 2026-12-26
  (Trail Blazers @ Wizards), drew its brief with the kicker "Routine hold · 250 archived NBA games (2026-11-22 to 2026-12-30)"
  and no notes block.
- **A refused match, on the public page** (17:23:25). `RESULT: PASS (the refused match was asked for once, answered 404, and
  drew no block and no error)`; manifest `outbox/soccer-archive-brief-refused-read-2026-12-31.after-push.json`. Netherlands v
  Sweden of 2026-06-20 was asked for once (`sport=FIFA%20World%20Cup`, event 760447), answered 404, drew no block and raised no
  page error; the control match drew its block.
- **What the picture shows for the drawn match.** The score 3-3 under the kicker "Level finish", the lead "Man City and Chelsea
  finished level without an archived outlier to separate them.", a whole quoted line from Man City's previous match (it ends
  "... to force a 1-1 draw between Brentford and Manchester City."), and the notes block.
- **In the picture, a stored text, and not this change's.** The stored recap above the brief reads "Cole Palmer, Colwill, and
  Iliman Ndiaye scored for Chelsea this season; Erling Haaland, Ndiaye, and Morgan Rogers netted for City this season." ESPN's
  summary of event 401878742, read once at 17:35, has Ndiaye scoring for Manchester City (62') and Rogers for Chelsea (74'),
  with Colwill's own goal (84') as City's third. The recap puts Ndiaye on both sides and Rogers on the wrong one, and says "this
  season" of one match's scorers. The player notes on the same page file Rogers and Palmer under Chelsea, which agrees with
  ESPN. Correcting a stored write-up is a write to the archive, which is the owner's decision; nothing was changed.
- **Coverage.** One soccer match with notes, one refused match, one control game of another sport; one viewport (1000 px), one
  browser (Chromium), one read of each. No match whose quoted line the relay now leaves out was opened.
- **Still not verified:** other browsers; phone widths on the public page; the 1380 carried mutation verdicts on a runner.

