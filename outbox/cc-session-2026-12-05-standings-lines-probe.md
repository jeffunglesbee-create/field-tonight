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
  does it; `workflow_dispatch` also works. No schedule (a monitor is a recurring Actions cost). Record: `outbox/tonight-standings-lines-probe-latest.json`.
- `scripts/confidence.mjs`: the `harness-self-tests` row also runs the probe's `--self-test`.
- `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`: the 3k row and the 3l paragraph. This file.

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
- Cost of a run, from a comparable workflow's last two dispatch runs (the Serie A probe, run 47393321629 and 47386164187): 1 minute 56 seconds and 2 minutes 21 seconds, the probe step about 80 seconds. This probe presses eight tabs
  rather than walking a Dossier, so expect about the same (an estimate; this workflow has not run).

## Not verified, not built

- The live run. The record is filed in a follow-up docs commit after the deploy, with `siteVersion` (read from the page's `/version.txt`) compared against the commit.
- That the push trigger starts the workflow (never run). `bdl-milestone-probe.yml` uses the same shape; this one is not yet exercised.
- What the live relay serves today for each league: the captures are of 2026-11-30 to 2026-12-03. The probe reads the live bodies; whether any of the eight has no zone notes today is its answer to give.
- The clubs, the cell values, the Tonight pills, the zone names (the page shows none), the NBA, NHL and NFL tabs, other browsers and phone widths.

## Commit, deploy, live check

Recorded in a follow-up docs commit after the push (the commit hash cannot be written into the commit that creates it).
