# 2026-12-05 — Zones from the feed, MLS: each conference draws the lines its own notes make

Governing CC-CMD: `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`, section 3l (the ruling, the table of lines, and a new paragraph "Built for MLS") and two rows in 3k (BUILD-ON-A: recorded there, no second CC-CMD).
Follows `outbox/cc-session-2026-12-05-zones-from-the-feed.md` (commit `1772a5e`: the seven single-table soccer leagues), which named MLS as the next single-concern commit.

## Why

Owner order, 2026-12-05: **"Zones from the feed"**. It covers every league whose feed states zones. MLS's does (18 of its 30 entries carry a note, 9 in each conference), but its feed is two conference tables, and the
single-table reading of `1772a5e` cannot read it. Until this commit the MLS tab drew no dashed line.

## What changed (8 files, one concern)

- `src/Standings.fs`: `zoneTableDecoder`, the validation `zonesFromString` held a single table to (refuses a table with no entries, ranks that are not 1 to n each once, a club twice), is extracted so one definition serves
  both readings; `zonesFromString` is the first child through it and its behaviour is unchanged. `zoneTablesFromString` is new: every table of a feed, each under the name the feed gives it (`children[].name`, the same
  field `mlsFromString` takes a row's conference from), each through `zoneTableDecoder`; a feed with no table is refused.
- `src/Tables.fs`: `ofMls` takes the conference zones and returns a `Result`. It groups the rows by conference, finds that conference's notes by name, requires the clubs to come out in the same places in both readings, and
  draws the lines `Stakes.linesOf` finds in that conference's notes (`l.Above.Rank`). Two refusals by name, as in the single-table arms: unreadable notes (`zone notes: ...`), and a conference whose notes and rows do not
  name the same clubs in the same places (`<conference>: the zone notes and the rows do not name the same clubs in the same places, so the zone lines would fall under the wrong clubs`). `build`'s MLS arm reads the notes.
  Header comment rewritten. `ofNba`, `ofNhl` and `ofNfl` are untouched and still draw no line.
- `src/Suite.fs`: 6 rows added (1245 to 1251), each with a counterexample: the decoder reads the real MLS capture (two conferences, 15 clubs each, 7 Round One and 2 Wild Card places); the decoder refuses five bad shapes
  (no table, no entries, a repeated rank, a skipped rank, no name); MLS draws lines after 7 and 9 in each conference; a West rewritten to have no Wild Card place draws one line after 9 while the East keeps 7 and 9 (the lines
  come from each conference's own notes, not from one list for both); unreadable MLS notes are an Error naming the zone notes; `ofMls` refuses four kinds of damage (a club renamed, a club missing from the notes, two clubs
  swapped, a conference the notes do not have) by naming the conference. Two existing rows changed: the 30-team MLS row matches on the build's `Result` instead of calling a helper that throws, and the UEFA row no longer lists MLS
  among the tables with no line.
- `scripts/render-check.mjs`: one check added, "the MLS table is two conferences, each with its own dashed lines after 7 and 9", read off the DOM per table section.
- `scripts/mutations.mjs`: 9 entries added, 2 re-anchored (1097 to 1106). `outbox/mutation-latest.json`: the 11 verdicts merged in, one row per id, provenance paragraph appended.
- `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`: section 3l, two 3k rows, and two corrections described below. This file.

## Premises tried before building (Rule 100)

| premise | the one command that could refute it | result |
|---|---|---|
| each conference's lines are what `Stakes.linesOf` returns for its notes, and are after 7 and 9 in both | `node` over the raw `test/fixtures/standings-mls-2026-11-30.json`: per child, a line between adjacent places (ordered by the `rank` stat) whose lowercased `note.description` differ, sharing no code with the page | East and West each: 15 entries, lines after [7;9]; 7 "Qualifies for MLS Cup Playoffs - Round One Best-of-3 series", 2 "... Wild Card Matches", 6 with no note. Pinned in the suite and in the browser gate as literals. |
| both conferences having the same two zones in the same places means a test on the real capture cannot tell one conference's notes from the other's | read the counts above: identical in both | TRUE, so a second row rewrites the West's Wild Card places as Round One places and requires the West to draw `[9]` while the East keeps `[7;9]`. Without it a line list shared between the conferences would pass. |
| the rows decoder and the notes decoder name a conference by the same field | read `Standings.fs`: `mlsChildDecoder` and `zoneTablesFromString` both read `children[].name` | same field. Not left as a premise: the join is by that name, a mismatch is a refusal naming the conference (suite row), and the mutation that takes a conference by position is CAUGHT. |
| the rows' order and the notes' order name the same clubs in the same places | `node` over the capture: the `rank` stats in the order the feed lists each conference's clubs | the feed lists them OUT of rank order (East: 4, 7, 3, 10, 14, 12, 15, 6, 8, 11, 9, 13, 1, 2, 5; West: 12, 2, 15, 11, 4, 9, 5, 7, 8, 1, 10, 6, 14, 3, 13), so reading the notes in feed order would put every line under the wrong club. Both decoders sort by rank, and the club order is checked per conference at run time (the clubs in rank order from each reading) and refused by name. The real capture agrees once sorted; four kinds of damage are refused (suite row); the two mutations that weaken the check (removed; counts only) are CAUGHT. |
| extracting the validator left the single-table behaviour alone | the suite rows over `zonesFromString`, and the mutation that deletes the validator's rank check, re-anchored to its new place | all held on the first build (1251 of 1251); the re-anchored mutation is CAUGHT. |
| a mutation reported as caught was red for the right reason | the first pass: 3 of the 11 came back CRASHED, not CAUGHT | CRASHED is a row that threw on the new MLS refusal and aborted the whole suite run: red for the wrong reason. The rows were rewritten so a refusal cannot throw them (they read the build's `Result`); one mutation that left the decoded table in the feed's order (so the club check refused the real capture, whose feed is out of rank order, as shown above) was replaced by one that keeps the order by rank. Second pass: 11 of 11 CAUGHT. |
| the CC-CMD's statements of 1772a5e were right | one `node` command over the NBA, NHL and NFL captures, and a read of `Stakes.zoneKey` | two were wrong or loose, both corrected in this commit: (1) "the NBA, NHL and NFL feeds carry no zone note" stood for the NHL, whose feed is the NHL's own API (`/nhl/v1/standings/now`): it has no `note` key but carries `wildcardSequence` and a top-level `wildCardIndicator`; NBA (30 entries) and NFL (32) carry no `note` key at all. Whether the NHL fields could draw a line is not measured. (2) "a place with no note is a zone of its own" read as each unnoted place being its own zone; `zoneKey` is `None` for all of them, so they share one unnamed zone and a line falls between a noted place and an unnoted one, never between two unnoted ones (MLS ranks 10 to 15 draw none). |

## Verified (each from a command run on this tree, not read)

- `npm run build`: exit 0, 0 F# warnings. The one `info` line (`Fixtures.fs(375,1)`, FS3520) is in a file this commit does not touch.
- Suite: 1251 of 1251 (1245 before, 6 added).
- Browser (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/render-check.mjs`, the real page against the mocked relay serving the real captures): 348 of 348, up from 347. The new MLS check is green. Its own
  coverage line: 1 browser (Chromium), 4 viewports, 2 dates, the relay answered from real captures; NOT checked: the live relay, other browsers, a phone viewport.
- Browser checks broken on purpose, each in a scratch copy of the tree (own directory, `node_modules` linked, built with `--noCache`, the site assembled with `GITHUB_SHA` pinned, the whole check run in a real browser):
  - MLS lines dropped (`CutlineAfter = []` in `ofMls`): 347 of 348, and the one red check is the new MLS check. The compiled `Tables.js` has 1 `linesOf(` call against 2 in this tree.
  - MLS lines on the wrong side (`Below.Rank` for `Above.Rank` in `ofMls`): 347 of 348, and the one red check is the new MLS check. The compiled `Tables.js` has 1 `Above.Rank` and 1 `Below.Rank` against 2 and 0 in this tree.
  - Nothing else went red in either copy.
- Mutations: 11 of 11 CAUGHT on the second pass, each restored byte-identical, each by a row its `caughtBy` names, in two parallel copies with a fresh full compile per build (about 1 minute each):
  `tonight-tables-zone-decode-swallowed` and `tonight-zones-ranks-not-checked` (re-anchored), and the new `tonight-tables-mls-lines-dropped`, `-zone-line-below-the-change`, `-conference-by-position`, `-club-check-removed`,
  `-club-check-counts-only`, `-bad-conference-dropped`, `-zone-notes-unnamed`, `tonight-zone-tables-validation-dropped` and `tonight-zone-tables-first-table-only`.
  `node scripts/mutation-record-check.mjs`: 1106 recorded ids against 1106 in the table, 0 problems. `node scripts/mutation-check.mjs --anchors`: 1106 of 1106 exactly once.

## What the page now draws

| League | Lines after rank | Before |
|---|---|---|
| MLS, Eastern Conference | 7, 9 | none |
| MLS, Western Conference | 7, 9 | none |

The other leagues are as in `1772a5e`. The two zones are "Qualifies for MLS Cup Playoffs - Round One Best-of-3 series" (7 places) and "... Wild Card Matches" (2 places); the zone's name is not shown, only the line.

## Not verified, not built

- The full sharded `mutation-run.yml`. 11 records ran locally; the other 1095 predate this edit and were not re-run against it.
- The zone's name is not shown (a label or tooltip is unbuilt). League One and League Two zone lines exist in the captures but those leagues are not Standings tabs. The NHL's `wildcardSequence` is not read.
- ADR-002: the lines restate ESPN's own published zone notes and compute nothing; no compliance assessment is made here (Rule 45).

## Commit, deploy, live check

| step | what | result |
|---|---|---|
| gate | `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, once, on the tree of this commit and the probe commit together | 14 of 14 rows, 100% |
| the commit | `9145d5f`, pushed with `f697f7f` (the probe commit, `outbox/cc-session-2026-12-05-standings-lines-probe.md`) at 03:46Z, direct to `main` | every blob except the CC-CMD equals the staged blob the gate scored; the CC-CMD here is the gated file without the probe's rows (they are in the next commit) and with two wording edits made while the gate ran (docs, read by no row); the rows that need nothing but node, run on this commit's own tree in a scratch worktree: pass (the probe doc says why the first attempt failed `scaffold` and what was supplied) |
| verify | run 47475068231, `push`, 03:46:16Z to 03:52:37Z (6 min 21 s) | success, 26 of 26 steps |
| deploy | run 47475621910, `workflow_run`, head `f697f7f`, 03:52:38Z to 03:53:54Z (1 min 16 s) | success, including "Confirm the deployed page actually serves this commit" |
| live page | the Standings-lines probe, run 47475765032, 2026-12-05 03:54Z, on the page deployed from `f697f7f` | MLS AGREE: two tables headed "Eastern Conference" and "Western Conference", 15 rows each, dashed lines after 7 and 9 in each; the relay's own `usa.1` body, read before and after the tab (both reads 200, unchanged between them), gave the same rows and line positions |

What the live read does not show: the zone names (the page shows none, and the record keeps none), so "the same two zones as the capture" is not claimed, only the same positions.
