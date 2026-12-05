# 2026-12-05 — Zones from the feed: Lens 3's dashed lines are the feed's own

Governing CC-CMD: `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`, section 3l (the ruling and the table of lines) and the two new rows in 3k (BUILD-ON-A: recorded there, no second CC-CMD).

## Why

Owner order, 2026-12-05, answering "reply `zones from the feed` or `zones stay owner-stated`": **"Zones from the feed"**. Tables reads its dashed lines from the zone notes ESPN's standings entries carry, as Scout's
table-stakes gate already does (`Stakes.linesOf`, ruling 2026-12-01). It replaces the standing that drew only the UEFA lines after ranks 8 and 24 and no line for any other league.

## What changed (7 files, one concern)

- `src/Tables.fs`: new `soccerBody` reads a single-table soccer feed twice (`fromString` for the rows, `zonesFromString` for the notes) and returns the rows with the lines `Stakes.linesOf` draws from the notes
  (`l.Above.Rank`: a line falls after the last place of the zone above it). Two refusals by name: notes that cannot be read (`zone notes: ...`) and a table whose feed order and rank order name different clubs
  (`the table's order and its ranks disagree ...`). `ofEpl`, `ofUcl` and `ofDomestic` take the `cut` they are given; the seven soccer arms of `build` pass it from `soccerBody`. `ofNba`, `ofNhl`, `ofNfl` and `ofMls`
  are untouched and still draw no line. Header comment rewritten to say so.
- `src/Suite.fs`: 2 rows rewritten (UEFA lines `[8; 16; 24]`; the five domestic leagues each with their own list), 3 rows added (EPL `[4; 5; 17]`; unreadable zone notes; order and ranks disagree). Every row has a counterexample.
- `scripts/render-check.mjs`: the UEFA checks now expect three lines at 8, 16 and 24; one check added for the EPL (4, 5, 17); the five domestic tab checks assert each league's line positions, read off the DOM
  (`press` returns the ranks after which a `tb__row--cut` falls, not just a count).
- `scripts/mutations.mjs`: 5 entries added, 2 re-anchored (1092 to 1097). `outbox/mutation-latest.json`: the 7 verdicts merged in, one row per id, provenance paragraph appended.
- `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`: section 3l and two 3k rows. This file.

## Premises tried before building (Rule 100)

| premise | the one command that could refute it | result |
|---|---|---|
| the lines the page should draw are what `Stakes.linesOf` returns for each capture | `node` over each raw `test/fixtures/standings-*.json`: a line between adjacent places whose lowercased `note.description` differ, sharing no code with the page | EPL [4;5;17], UEFA [8;16;24], Championship [2;8;21], La Liga [5;6;7;9;10;17], Bundesliga [4;6;7;15;16], Serie A [4;6;7;17], Ligue 1 [3;4;6;7;15;16]. Pinned in the suite and the browser gate as literals. |
| the order `fromString` gives is the rank order `zonesFromString` gives | read `Standings.fs`: `fromString` does not read `rank`, `zonesFromString` sorts by it | NOT a safe premise, so it is checked at runtime and refused by name. All seven real captures agree; a body that swaps ranks 1 and 2 is refused (suite row, and the mutation that weakens the check is CAUGHT). |
| a table whose notes cannot be read should still be drawn, without lines | the standing rules: "no fallbacks, only fixes"; "a line the page asserts and no source supplies" | refused by name instead (suite row; the mutation that swallows the error is CAUGHT). |
| the old expectations are the only things pinning the old ruling | `node scripts/mutation-check.mjs --anchors`, and every `caughtBy` against the suite's row names | exactly 2 stale anchors and exactly 1 orphaned `caughtBy` (both on the 2 entries re-anchored); the other 1090 untouched. After the edit: 1097 of 1097 anchors exactly once. |
| a count of dashed rows is enough to pin a line | break the wrong side on purpose and see what stays green | NOT enough: with `Above` read as `Below` the UEFA row count stayed at 3 and only the position checks went red. The positions are asserted. |

## Verified (each from a command run on this tree, not read)

- The tables left without lines really have no notes to read (a command over the captures in `test/fixtures/`): NBA 30 entries, 0 with a note; NFL 32 entries, 0 with a note; NHL no `note` key anywhere in the payload.
  For the one league not read yet, MLS: 18 of its 30 entries carry a note (9 in each conference), so a line is available there and not drawn.
- `npm run build`: 0 F# warnings, 0 errors.
- Suite: 1245 of 1245 (1242 rows before, 3 added). The first run after the `Tables.fs` edit alone was 1240 of 1242 with exactly the two rows that pin the old ruling red; nothing else moved.
- Browser (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/render-check.mjs`, the real page against the mocked relay serving the real captures): 347 of 347, up from 346 of 346. The lines
  the page draws match the independently derived lists for all seven leagues.
- Browser checks broken on purpose, each in a scratch copy of the tree (a separate directory, with only `node_modules` linked) built and run in a real browser; the compiled `Tables.js` of each copy was grepped for its break (`linesOf` absent in the first, `Below` present and `Above` absent in the second, `Above` present in this tree):
  - zones ignored (`Ok _ -> Ok(rows, [])`): 339 of 347; the 8 red checks are the UEFA count, the UEFA positions, the EPL lines and the five domestic tabs, and no others.
  - wrong side (`Above.Rank` read as `Below.Rank`): 340 of 347; the 7 red checks are the UEFA positions (its count check stayed green), the EPL lines and the five domestic tabs, and no others.
- Mutations: 7 of 7 CAUGHT on the first run, each restored byte-identical, each by the row its `caughtBy` names, run in two parallel copies with a fresh full compile for every build:
  `tonight-tables-ucl-cut-moved` (UEFA lines moved one place), `tonight-tables-epl-lines-dropped`, `tonight-tables-zone-line-below-the-change`, `tonight-tables-zone-lines-ignored`,
  `tonight-tables-zone-decode-swallowed`, `tonight-tables-order-check-counts-only`, `tonight-goals-domestic-cutline-invented` (a hard-coded place in Ligue 1's arm).
  `node scripts/mutation-record-check.mjs`: 1097 recorded ids against 1097 in the table, 0 problems.

## What the page now draws, and where it differs from what was stated before

| League | Lines after rank | Before |
|---|---|---|
| Premier League | 4, 5, 17 | none |
| UEFA league phase | 8, 16, 24 | 8, 24 |
| EFL Championship | 2, 8, 21 | none |
| La Liga | 5, 6, 7, 9, 10, 17 | none |
| Bundesliga | 4, 6, 7, 15, 16 | none |
| Serie A | 4, 6, 7, 17 | none |
| Ligue 1 | 3, 4, 6, 7, 15, 16 | none |

Applied literally, not corrected, and reported to the owner: (1) UEFA's third line after 16 is the feed's seeded and unseeded play-off split; (2) the Championship's second line falls after 8 because the feed flags
ranks 3 to 8 as playoffs, the last two under a differently cased name; (3) La Liga draws two lines around the lone "Europa League" at rank 10. The owner ruled `Keep as drawn` on 2026-12-05: all three stand.

## Not verified, not built

- A screenshot of the new lines. The dashed style is the existing `.tb__row--cut` CSS, unchanged and in use for UEFA since 2026-12-01; the browser gate asserts the class on the right rows, not how it looks.
- The full sharded `mutation-run.yml`. 7 records ran locally; the other 1090 predate this edit and were not re-run against it.
- The zone's name is not shown, only the line. A label or tooltip is unbuilt.
- League One and League Two zone lines exist in the captures (`standings-eng3` `[2;6;20]`, `standings-eng4` `[3;7;22]`) but those leagues are not Standings tabs.
- ADR-002: the lines restate ESPN's own published zone notes and compute nothing; no compliance assessment is made here (Rule 45).

## Commit, deploy, live check

| step | what | result |
|---|---|---|
| the commit | `1772a5e`, direct to `main` | the checks run before it are under Verified above |
| verify | run 47470479816, `push`, 02:57:08Z to 03:02:56Z (5 min 48 s) | success, 26 of 26 steps |
| deploy | run 47471037360, `workflow_run`, head `1772a5e`, 03:02:58Z to 03:04:14Z (1 min 16 s) | success, including "Confirm the deployed page actually serves this commit" |
| live page | the Standings-lines probe, run 47475765032, 2026-12-05 03:54Z, on the page deployed from `f697f7f` (which contains this commit; the MLS commit and the probe came after it) | the seven single-table leagues AGREE with the relay's own bodies, each with the lines in the table above: EPL [4;5;17], UEFA [8;16;24], Championship [2;8;21], La Liga [5;6;7;9;10;17], Bundesliga [4;6;7;15;16], Serie A [4;6;7;17], Ligue 1 [3;4;6;7;15;16] |

MLS, which this commit left without a line, is drawn from `9145d5f` (`outbox/cc-session-2026-12-05-zones-from-the-feed-mls.md`). The three literal applications above (UEFA's third line, the Championship's line after 8, La Liga's pair around rank 10) were ruled by the owner on 2026-12-05: `Keep as drawn`.
