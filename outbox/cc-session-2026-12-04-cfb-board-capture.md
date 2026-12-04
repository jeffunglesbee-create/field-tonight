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

## Verified here, not yet on a runner

Self-test 23 of 23 rows; mutation harness 18 of 18. NOT yet run: the capture itself (the sandbox cannot reach `*.workers.dev`).

## Still to do (same session)

1. Dispatch `capture-cfb-board` and read the fixture it commits: games, sides, joined, event ids against `test/fixtures/context-2026-12-04-cfb-subset.json`.
2. Point the browser gate at the captured board, with the expected rows computed by an independent formatter for every game, each break proven red.
