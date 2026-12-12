# Claude Code Command — decode and show every vendor rating field the relay now serves on the CBB and CFB boards

**Date:** 2026-12-12
**Branch:** main — commit directly, no feature branch, no PR
**Repo:** field-tonight (the consumer). The producer is field-relay-nba, `docs/CC-CMD-2026-12-12-vendor-ratings-all-fields.md` (the first CC-CMD; this file is its Task 6 and exists because that file may not close with the work deferred, Rule 87.4).
**Type:** B (data display) — every value is a vendor's own number, forwarded as sent by the relay, on pull only (Rule 47, ADR-002 Rules A and F). Nothing here computes, ranks, rounds or compares a value.
**Status:** NOT STARTED 2026-12-12 (the block is lifted: the relay deployed the superset, deploy run 49027473981 on field-relay-nba `main` `c7fd59734`, and `side.cbbd.adjusted` and `side.cfbd.ratings` are on the live boards, runs below). Unstarted because what the page shows is the owner's design; Tasks 1 and 2 (the fixtures and the decoders) need no design and can start.
**Origin:** the owner, 2026-12-12: **"every field in /ratings/adjusted and the CFBD ratings files. we want it all."** What the page SHOWS of those fields is the owner's design; the relay serves the data and does not choose the display.

## What the relay serves after its deploy (the contract this file consumes)

Read from the relay's `CONTRACTS.md` (sections cbb and cfb), written 2026-12-12 and synced to jubilant-bassoon. Additive only: every key the decoders read today stays, with the same name and kind.

- `GET /v2/games?sport=cbb`, each game's `home` and `away`: `cbbd` = `{ conference, netRating, netRank, offensiveRating, defensiveRating, adjusted }`. `adjusted` is `null` or the vendor's `/ratings/adjusted` row without `season`, `teamId`, `team`: `conference`, `offensiveRating`, `defensiveRating`, `netRating`, and `rankings = { offense, defense, net }`.
- `GET /v2/games?sport=cfb`, each side's `cfbd` = `{ conference, elo, spRating, spRank, fpi, ratings }`. `conference` is the team table's (a string or `null`). `ratings` = `{ elo, srs, sp, fpi, core, wepa }`, each `null` or the vendor file's row without `year`, `team`, `teamId`. Key paths per file are listed in the relay's `scripts/ratings-fields-shape.mjs` (`EXPECTED`, measured on a runner, run 49020591508): leaves per file with the identity keys removed, counted from `EXPECTED`: `elo` 2, `srs` 4, `core` 9, `fpi` 12 (`efficiencies.*`, `resumeRanks.*`), `wepa` 23 (`epa.*`, `epaAllowed.*`, `rushing.*`, `successRate.*`, `explosiveness*`), `sp` 27 (`offense.*`, `defense.*` with `havoc.{db,frontSeven,total}`, `specialTeams.rating`, `sos`, `secondOrderWins`, `ranking`, `rating`), and `adjusted` 7. Values are numbers, `null`, strings or objects; there are no arrays.
- Two facts a display must respect: `ratings.srs` is `null` for Charlotte and Troy (the vendor repeats both names; the relay refuses an ambiguous join), and `ratings.wepa.conference` is an abbreviation (`MWC`, `B12`) unlike every other file's, so do not compare it with `conference`.

## Probe block (Rule 87.1: run first, write nothing from memory)

```
cd /home/user/field-tonight && git log --oneline -5
# 1. is the block lifted? (a runner reads it; the sandbox cannot reach the relay)
gh workflow list --repo jeffunglesbee-create/field-relay-nba | grep -i "cbb-live-verify\|cfb-live-verify"
# 2. the decoders' current field reads (a superset must not break them: Decode.object reads only the names it is given)
grep -n "Required.Field\|Optional.Field" src/Cbb.fs src/Cfb.fs
# 3. the fixtures the render-check serves
ls test/fixtures | grep -i "cbb\|cfb"
```

## Premises, each with the command that would refute it (Rule 100)

| # | premise | the command | state |
|---|---|---|---|
| Q1 | the live boards carry the new keys once the relay has deployed | dispatch the relay's `cbb-live-verify.yml` and `cfb-live-verify.yml`; both print `v2-cbbd-all-fields` / `cfbd-all-fields` with `checked N of M sides` | HELD (relay runs 49031497330: `checked 193 of 204 sides ... 193 hold an adjusted row; 0 problem(s)`; 49031817234 on 2026-12-05: `checked 10 of 10 sides`, all six files on all 10) |
| Q2 | a strict decoder reading a live body will not fail on the superset | run `Cbb.decode` and `Cfb.decode` over a live board body on a runner (the first CC-CMD's last Done line) | HELD, read through the deployed page, not the decoders alone: `tonight-slate-probe` run 49031924895 (59 CBB cards, 59 vendor values lines, credit line, no failure banner, no page error) and `tonight-cfb-dossier-probe` run 49031926768 (verdict PASS; 2 of 11 CFB rows opened, ratings rows equal to the live board). A decode of a captured body in the suite is Task 1 here |
| Q3 | the fixtures the suite and render-check use predate the new keys, so a decode test over them proves nothing about them | `grep -c adjusted test/fixtures/context-2026-12-04-cbb-subset.json` equals 0, likewise `ratings` for the cfb fixture | UNTESTED |

## Tasks (each self-completing; nothing here is a follow-up)

1. **Read the live bodies on a runner** (Q1, Q2) and commit a fixture of ONE game's sides per sport, trimmed of nothing but other games, to `test/fixtures/` (a real capture, not hand-written). **Done:** the fixture files exist, their keys equal the relay's `EXPECTED` key paths, and the suite row that decodes them passes.
2. **Decode the new keys** in `src/Cbb.fs` (`adjusted`, including `rankings`) and `src/Cfb.fs` (`conference`, `ratings`), each as an `option` of a record of `option float` fields named for the vendor key, plus one raw-text field for any string a vendor sends. A key a decoder reads that is not in the live body is a named error, as the existing ones are. **Done:** compile the violation (Rule 90): remove one new key from the fixture and the decode names it; add a wrong kind and the decode names it.
3. **Show them.** The page's design for them is the owner's. Until the owner names a layout, the CC-CMD ships the decoded values on the page's existing detail surface for a college game with each value labelled by the vendor's own key name and nothing else computed, and the credit line the relay already forwards in each block's `credit`. **Done:** `scripts/render-check.mjs` gains one check per sport asserting the labels and values from the fixture appear in the rendered card, and each is broken on purpose and caught.
4. **Mutations and gate.** New rows in `scripts/mutations.mjs` for each decode rule and each rendered label; `node scripts/confidence.mjs` passes every row (a sandbox with Chromium runs 15 of 15; otherwise cite the `gate-run.yml` run). **Done:** the mutation table's new rows are all CAUGHT with their anchors unique and applied, and the gate's row list is quoted in the session doc.
5. **Manifest.** An outbox entry paired with the source commit, a session doc `outbox/cc-session-2026-12-12-vendor-ratings-all-fields-display.md` (what was verified, what was not), and the relay's HANDOFF pointer.

## Done condition (artifacts, not actions: Rule 89)

- The live page at https://field-tonight.jeffunglesbee.workers.dev, on a runner, for a college game with both sides joined, renders every labelled value of the fixture; the probe's manifest is a committed JSON with booleans per sport (`adjustedShown`, `ratingsShown`, `creditShown`).
- `Cbb.decode` and `Cfb.decode` over a LIVE board body return `Ok`, printed with the number of games decoded and `checked N of M sides`.
- The mutation table's new rows are CAUGHT, 100 percent.

## Not to do

- No computed value: no rank, rounding, average, difference or ordering of the vendor's numbers (Rule 47; RUWT: nothing here answers "should I watch this game?").
- No `/cbbd` or `/cfbd` request from this repo, and no vendor key here (the relay holds the key; the vendor's Terms are not read or judged here, Rule 45).
- No change to the relay from this file; a relay defect is filed against the relay's CC-CMD (BUILD-ON-A).
