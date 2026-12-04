# 2026-12-04 — capture the relay's real college football board

## Why

The browser gate (`scripts/render-check.mjs`) answers `/v2/games?sport=cfb` from a SYNTHETIC board: one invented game, invented Elo, SP+ and FPI values, in the shape the relay's
CONTRACTS.md describes. No capture of that endpoint existed (`scripts/capture-feeds.mjs` reads the CBB board and never the CFB one), so the gate has never rendered a number the relay
actually served. The deployed page's own probe (run 47419780187) read the real board, but only on the live page, not in the gate that runs on every commit.

## Owner's ruling (Rule 45: a human's reading, not mine)

Asked whether a snapshot of the board, vendor values included, may be committed to this PUBLIC repository (the vendor's Terms, Section 5, bar publishing its API Data as a standalone
dataset or bulk download; Section 4 allows "reasonable portions" within a product; the quotes are in field-relay-nba `outbox/cfbd-terms-read-20261203.md`), the owner answered, verbatim:

> the board snapshot qualifies, decide from there

What I decided from there, and nothing wider: ONE day (2026-12-04) of ONE board, captured once, kept as a fixture the gate reads. No schedule, no second day, no other sport's board. The
record that sits beside it (`outbox/cfb-board-capture-latest.json`) holds counts, the envelope and a hash, never a vendor number. I make no legal assessment.

## Slice 1 — the capture (this commit)

- `scripts/capture-cfb-board.mjs`: reads `GET /v2/games?sport=cfb&date=2026-12-04` on a runner and keeps the body byte for byte, only if `judge()` accepts it as a usable board (the relay says
  the values were attached; every side has a digit-string `teamId` and the `cfbd` key; every value is a number or null; event ids are unique; the envelope's `sides` and `joined` equal what
  the games hold). `why: building` is asked for again (6 attempts, 10 s apart); every other refusal is final and keeps nothing. `--self-test` has 23 counterexample rows.
- `scripts/mutate-capture-cfb-board.mjs`: 18 mutants of `judge()`, each in a copy, anchor asserted to occur once, and a crash does not count as caught. Local run: 18 of 18 CAUGHT.
  Coverage: `judge()` only. The fetch loop and the write are covered by the runner run, not by the harness.
- `.github/workflows/capture-cfb-board.yml`: dispatch only; self-test, harness, capture, commit through `scripts/commit-record.sh`.

Local checks before the run: self-test 23 of 23 rows; mutation harness 18 of 18 CAUGHT.

## Slice 1, on a runner: `capture-cfb-board.yml` run 47433044523, success (commit `b16d285`)

Read back from the committed files, not from the run's log:

- 1 attempt, HTTP 200, 3,418 bytes; the file's sha256 and byte count equal the record's.
- 5 games, 10 sides, 10 with vendor values, 0 with none. Envelope: `ok: true`, season 2026, `at` 2026-12-04T20:24:07.913Z, source `api.collegefootballdata.com`, the credit line present.
- The five event ids are the five of `test/fixtures/context-2026-12-04-cfb-subset.json`, and for every game the context capture's `home_team_id` and `away_team_id` equal the board's home and away `teamId` (checked by a command, 5 of 5).
- Coverage as the record prints it: one board, one day, one moment. NOT captured: another day, any other sport's board, how the board changes over the day.
- Where it lives: `outbox/captures/cfb-board-2026-12-04.json` (read by the gate from there; no second copy, so the vendor numbers are in this public repo once) and `outbox/cfb-board-capture-latest.json` (no vendor number).

## Slice 2: the browser gate renders the real board (`scripts/render-check.mjs`, 343 to 346 checks)

- The invented one-game board is gone. The gate serves the capture byte for byte. Expected rows are computed in the script from the board's own numbers and the context capture's names by a formatter written for the block (Elo `toFixed(0)`, SP+ and FPI signed to one decimal, rank with a hash), for every game, not copied from what the page drew. The real numbers exercise cases the invented ones never did: an SP+ that is a whole number (New Mexico, 15) and FPI to three decimals (Liberty 4.445), which the page prints as `+15.0` and `+4.4`; the all-games checks pass with them.
- Three checks added: the board and the context capture agree on the five events and every home and away team id (the premise the expected rows rest on); every one of the 5 Dossiers holds exactly the board's numbers, home side first; every one of the 5 Stats cards holds them, visitor first. The Liberty-only checks now take their expected rows from the same formatter.
- Broken on purpose (Rule 90), each a copy of the script with one change and the anchor asserted to occur exactly once, run in a Claude Code container (the throwaway harness is not committed):

| break | checks that went red | what it proves |
|---|---|---|
| the page is served a board with home and away values swapped (the expectation keeps the real one) | 4: Liberty Dossier, all-5 Dossier, Liberty Stats card, all-5 Stats cards | the checks read the board, and the order |
| only the last game's home Elo is served +1 | 2: the two all-games checks (the Liberty-only checks stayed green) | the all-games checks are what cover the fifth game |
| the expected formatter loses the plus sign | the same 4 as the first row | a formatting rule is asserted, not just a value |
| the clock fix below removed | 1: the basketball board-read count | the fix, and only the fix, turns that check green |

## A defect found on the way: the gate depended on the day it was run

The committed `render-check.mjs` (at `7fa4ccd`, none of my edits) went 342 of 343 at 22:11Z on 2026-12-04, failing `a basketball slate asks for the board once and the basketball table once...` with the board requested TWICE. Same result with my edits (345 of 346, same check, run twice). Cause, read from the code and the fixture, then confirmed by a change that turned it green:

- the college section's slate is dated 2026-12-04, and the real day was 2026-12-04; Prairie View v Jarvis Chrstn kicks off at 21:00Z in `context-2026-12-04-cbb-subset.json`;
- a card is inside its live window from its kickoff to three hours after it (`LiveScore.liveKeysAt`); the six games' windows together cover 21:00Z to 03:00Z, and while one is open the live poll asks the relay for that sport's board, which is the URL the check counts. That the second request came from the poll was NOT logged; the evidence is that fixing the clock removes it and that removing the fix brings back exactly that one failure. So the check passed until 21:00Z and was red from then until 03:00Z; it was green in every earlier run because those ran before 21:00Z.
- fix: the college section's pages are opened with the page's clock fixed at `2026-12-04T14:00:00Z`, before every kickoff (`open` gained a `clock` option; the EPL section already does the same at `2026-12-03T22:00Z`). Result at 22:12Z to 22:18Z, inside the live window: **346 of 346**.

NOT measured: whether the football board-read count would also have gone red once a football game's window opened tonight. The same mechanism says yes; I did not wait for it. The fix covers it either way, since those pages are on the fixed clock too.

## What the gate still does not hold

- A side the vendor has no team for ("not in the vendor's ratings") and a value the vendor did not send ("not sent"): the real board has none (10 of 10 sides joined), so these two states are held by the F# suite and the deployed-page probe, as they were before. Not added here: that would be a doctored copy of a real capture, a different decision.
- The deployed page, other days, other browsers.

## Landed

- `ee11cfc` (capture script, harness, workflow), `b16d285` (the capture, written by the runner), `8837291` (the gate reads the real board; the clock fix).
- Local gate on the staged tree before `8837291`: `confidence 100% (14 of 14 rows) PASS` (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium`; the browser row took 283 s).
- On a runner: `verify.yml` run 47438137497 on `8837291`: success.
- Relay docs corrected in field-relay-nba `d088aa9` (HANDOFF, the cfbd source-probe session doc, the cross-sport plan).

## Still to do

Nothing from this slice. Open and not this slice's to close: the vendor's three questions and the "reasonable portions" reading for anything beyond this one snapshot (Rule 45, a human); the armed tasks for 2026-12-06 14:00 UTC and 2026-12-07 09:00 UTC.
