# 2026-12-05 — The Standings-lines probe: the deployed page's dashed lines against the relay's own feeds

Governing CC-CMD: `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`, section 3l (the paragraph "The live page") and one row in 3k (BUILD-ON-A: recorded there, no second CC-CMD).
Reads what `1772a5e` (the seven single-table soccer leagues) and the MLS commit before it in the same push (`outbox/cc-session-2026-12-05-zones-from-the-feed-mls.md`) put on the page.

## Why

Rule 61: a feature is not done until the full path works, source to DOM. The "Zones from the feed" commits were proven against captures (the suite, the browser gate, the mutation table); nothing had read the deployed page,
and the authoring sandbox cannot reach `*.workers.dev`, so a runner does (standing instruction: "cannot be tested" is not a valid excuse).

## What changed (6 files, one concern)

- `scripts/tonight-standings-lines-probe.mjs` (new): for each of the eight leagues whose feed states zone notes (Premier League, UEFA league phase, EFL Championship, La Liga, Bundesliga, Serie A, Ligue 1, MLS) it presses
  the page's Standings tab and reads, for each table on it, the number of rows and the places after which a dashed line falls (`tr.tb__row--cut`, counted from 1). The oracle is the relay's OWN body for that league,
  read by the script immediately before and after the tab is pressed: the page must equal either reading, so a feed that changes between the reads is not a defect. The oracle's line rule is written out a second time in
  JavaScript (`zoneLinesOf`) and shares no code with the page's F# `Stakes.linesOf`. `export const probe` takes `site`, `fetchJson`, `onPage`, `write` and `noExit`, the same seam the Serie A probe has, so a dry run can drive the same code.
- `scripts/standings-probe-dryrun.mjs` (new): runs that browser half against the BUILT page (`public/`) with the relay mocked from the real captures, before the live run (the Serie A probe's convention). Flags: `--public DIR`
  (serve another build), `--fail KEY` (that league's route answers 500), `--drift KEY` (the oracle reads that league's body with every note removed), `--expect PASS|NOT-PASS`.
- `.github/workflows/tonight-standings-lines-probe.yml` (new): the Serie A probe's workflow plus a push trigger on `outbox/.trigger-tonight-standings-lines-probe`, which the record commit removes, as `bdl-milestone-probe.yml`
  does it; `workflow_dispatch` also works (first used for the re-run below, run 47477362833). No schedule (a monitor is a recurring Actions cost). Record: `outbox/tonight-standings-lines-probe-latest.json`.
- `scripts/confidence.mjs`: the `harness-self-tests` row also runs the probe's `--self-test`.
- `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`: the 3k row and the 3l paragraph. This file.

## Changed after the first live run (one line of code)

Reading the first record, the coverage sentence said the NBA, NHL and NFL feeds "state no zones". That contradicts the correction made in `9145d5f` for the CC-CMD (3l, "Not built" item 3), so one command settled it before the sentence was
published again (Rule 100). Over every object of the three captures (`standings-nba-2026-11-30.json`, `standings-nfl-2026-12-03.json`, `standings-nhl-2026-11-30.json`): NBA 30 entries and NFL 32 entries, none with a `note` key, and no key
anywhere that matches `wild|note|zone|clinch|playoff`; NHL 32 entries, none with a `note` key, but the keys `wildcardSequence` and `wildCardIndicator` exist. So "state no zones" held for two of the three and overreached for the NHL.
`scripts/tonight-standings-lines-probe.mjs` (the sentence in `probe()`, one line) now says "no entry in their captures carries a zone note, and the NHL's wildcardSequence is not read". The self-test does not pin the sentence; the dry run prints it
(checked: the new sentence is in its output and the old one is not). The verdict logic is untouched.

## How the verdict is decided (Rule 91: the probe states its coverage in its own output)

Per league: AGREE (the page's tables equal the oracle's and at least one line is drawn), AGREE-NO-LINES (equal, no line anywhere: the drawing was not exercised, so it does not count as a proof), DISAGREE, PAGE-UNREADABLE (no table
for the pressed tab), PAGE-NAMED-FAILURE (the page said in words that it did not load the table: printed, never counted), RELAY-UNREADABLE (the oracle could not be read or is not a standings body). Overall: PASS only when every
league is AGREE or AGREE-NO-LINES and at least one is AGREE; NO-LINES-TO-COMPARE when all agree on none; otherwise NOT-PASS. The denominator is the list of eight, not whatever was read: a league never read is NOT-PASS.
The printed coverage line says how many of the eight tabs were read, how many agreed on at least one line, how many lines over how many tables, and what is NOT checked (the clubs, the cell values, the Tonight pills,
the zone names, the NBA, NHL and NFL tabs, other browsers, phone widths, any day but this one).

## Premises tried before building (Rule 100)

| premise | the one command that could refute it | result |
|---|---|---|
| the oracle's second implementation of the line rule gives the lines the suite pins | the self-test over the real captures, against the same literals the suite and the browser gate pin | EPL [4;5;17], UEFA [8;16;24], Championship [2;8;21], La Liga [5;6;7;9;10;17], Bundesliga [4;6;7;15;16], Serie A [4;6;7;17], Ligue 1 [3;4;6;7;15;16], MLS [7;9] in each conference. All held. |
| the probe's league list (tab keys, relay routes) is a copy of `Tables.key` and `Tables.route` | break one on purpose | a route typo SURVIVED the first self-test (1 of 16 breaks), because nothing tied the list to the source. The self-test now checks every route and key against `src/Tables.fs`; 17 of 17 caught. |
| a click on a tab can be read at once | read `TablesView.paint`: it rebuilds the whole mount on every paint | NOT assumed: the probe waits for the pressed tab to be `aria-selected` AND a table section or the named failure to be there. The dry run read all eight tabs without a stale table (8 of 8 AGREE), and `--fail` showed a failed league read as the page's named failure. |
| a feed that changes between the page read and the oracle read is a page defect | the self-test row, and the break that drops the second reading | not a defect: the page must equal EITHER relay reading. The break is CAUGHT. |
| comparing the lines alone is enough | the break that stops comparing the row counts | NOT enough (a table of another length would pass with the same lines): counts are compared too. Clubs and cells are not, and the coverage line says so. |
| a CC-CMD sentence about "a place with no note" was right | read `Stakes.zoneKey` (`None` for every unnoted place) | the places with no note share one unnamed zone: a line falls between a noted place and an unnoted one, never between two unnoted ones. The probe header and the CC-CMD sentence now say that. |

## Verified (each from a command run on this tree, not read)

- `node scripts/tonight-standings-lines-probe.mjs --self-test`: ok, including its deliberately wrong expectation, which it refuses.
- Rule 90 on the probe's logic: 17 breaks, each applied to a copy with its anchor asserted unique and applied, each making the copy's self-test exit non-zero; 17 of 17 caught; the unbroken copy exit 0. They cover the line rule
  (equal for differ; case; trim and blank; rank order; first table only; a note that is not text; counting from 0), the verdicts (second reading; row counts; no line is not AGREE; a named failure; an unreadable relay;
  a league never read; agreeing on no line is not a pass) and the list (MLS reading one table; a key typo; a route typo).
- Dry run on the built page (this tree, `public/` built at `1772a5e` plus the working tree): `PASS`, 8 of 8 leagues AGREE, 34 lines compared across 9 tables (EPL 3, UEFA 3, Championship 3, La Liga 6, Bundesliga 5, Serie A 4,
  Ligue 1 6, MLS 2 in each of 2 conferences). The mocked relay saw 22 requests, 12 of them standings.
- The dry run broken on purpose, each expected `NOT-PASS` and each red for exactly the league named, the other seven still AGREE:
  `--fail mls` and `--fail epl` (PAGE-NAMED-FAILURE); `--drift epl`, `--drift mls` and `--drift ucl` (DISAGREE).
- The dry run against the two scratch builds of the MLS commit with a break in `ofMls` (`--public`): lines dropped, MLS DISAGREE (the page drew none, the oracle [7;9] in each conference); lines on the wrong side, MLS DISAGREE
  (the page drew [8;10] in each conference where the oracle says [7;9], two lines each, as a correct page does: only the positions differ); the seven single-table leagues AGREE in both.
- The workflow's shape against the proven one (a `diff` of the two files): the same steps and the same record commit; the differences are the header, the push trigger, and the trigger file passed to `scripts/commit-record.sh`.
- The live run, 2026-12-05 (the first live read, and the first run of the push trigger): trigger commit `8858287` pushed 03:54:19Z; run 47475765032 created 03:54:21Z with event `push` (the verify workflow did not start: `outbox/**` is in its
  `paths-ignore`); success, 21 seconds (run_started_at 03:54:21Z, updated_at 03:54:42Z); the step "The probe's result decides the job" was skipped, and its condition is `steps.probe.outcome == 'failure'`, so the probe step exited 0;
  the workflow's own commit `6e8a869` removed the trigger file and committed the record. Each statement below about the record (`outbox/tonight-standings-lines-probe-latest.json`, generated_at 03:54:35Z) was checked by a command over the committed
  file, not read off a print: verdict PASS; `siteVersion` `f697f7f4d19d1821d76d94327861c7f2014abf39`, the commit deploy run 47475621910 published; 8 leagues, every one AGREE; both relay reads 200 for every league; the page's tables equal the
  relay's body in every league, and the body did not change between the two reads; no failure text and no page error; 34 lines compared across 9 tables. Per league the lines equal the literals the suite, the browser gate and the self-test pin
  from the 2026-11-30 to 2026-12-03 captures: EPL [4;5;17], UEFA [8;16;24], Championship [2;8;21], La Liga [5;6;7;9;10;17], Bundesliga [4;6;7;15;16], Serie A [4;6;7;17], Ligue 1 [3;4;6;7;15;16], MLS [7;9] in each of its two
  conferences (15 rows each).
- Cost of a run: 21 seconds, measured on that run. The estimate written before it ran (about 2 minutes, from the Serie A probe's 1 minute 56 seconds and 2 minutes 21 seconds, runs 47393321629 and 47386164187) was too high; why was not measured.

## Not verified, not built

- One run on one day: the eight live bodies of 2026-12-05 matched the page. The workflow has no schedule, so nothing watches the page after today; a later change to the page or to a feed is read only when someone dispatches the workflow or pushes the trigger file.
- The clubs, the cell values, the Tonight pills, the zone names (the page shows none), the NBA, NHL and NFL tabs, other browsers and phone widths.
- The NHL's `wildcardSequence` and `wildCardIndicator` are not read by the page or by the probe (CC-CMD 3l, "Not built" item 3).

## Commit, deploy, live check

| step | what | result |
|---|---|---|
| gate | `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, once, on the tree of this commit and the MLS commit together | 14 of 14 rows, 100% |
| the commit | `f697f7f`, pushed with `9145d5f` (MLS) at 03:46Z | each commit also checked on its own: the rows that need nothing but node, run on `9145d5f`'s own tree in a scratch worktree (the first attempt failed `scaffold` for two reasons that belong to the scratch directory, its name, from which the check takes the repository name, and the absent `public/version.txt`; both were supplied as the real environment supplies them and the row then passed), and `check-record-commits` over the pushed tree: 24 of 24 workflow files, 0 offences |
| verify | run 47475068231, 03:46:16Z to 03:52:37Z (6 min 21 s) | success, 26 of 26 steps |
| deploy | run 47475621910, `workflow_run`, head `f697f7f`, 03:52:38Z to 03:53:54Z (1 min 16 s) | success, including "Confirm the deployed page actually serves this commit" |
| live probe | trigger commit `8858287`, run 47475765032, record commit `6e8a869` | PASS, 8 of 8 (see Verified) |
| the wording fix | `b01cb21` (one line of `probe()`, and the edits to this doc above), direct to `main` at 04:04Z | confidence gate 14 of 14 on its tree before the commit (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`) |
| verify | run 47476651567, `push`, 04:04:24Z to 04:10:40Z (6 min 16 s) | success, 26 of 26 steps |
| deploy | run 47477225536, `workflow_run`, head `b01cb21`, 04:10:44Z to 04:12:06Z (1 min 22 s) | success, including "Confirm the deployed page actually serves this commit" |
| re-run | run 47477362833, `workflow_dispatch` (the first use of that path for this workflow), head `b01cb21`, 04:12:15Z to 04:12:39Z (24 s); record commit `8cd492e` | PASS; `siteVersion` `b01cb21029616c88007e7cb1e2ec3c7ad94ea05d`, the commit deploy run 47477225536 published; the record's `generated_at` is 04:12:30Z |

The re-run's record is the one in the repository now (`outbox/tonight-standings-lines-probe-latest.json`); the first run's is `6e8a869` in the history. Eleven statements about the re-run's record were checked by a command over the committed file: verdict PASS; `siteVersion` equals `b01cb21`; 8 leagues, every one AGREE; both relay reads 200 for every league; the page equals the relay's body for every league and the body did not change between the two reads; no failure text and no page error; the lines equal the pinned literals for every league; 34 lines over 9 tables; the coverage carries the corrected sentence; and it no longer carries the old one. The two runs agree on every league, row count and line.
