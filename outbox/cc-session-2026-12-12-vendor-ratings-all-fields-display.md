# Session 2026-12-12: every vendor rating field on the Dossier (field-tonight)

Owner orders: "every field in /ratings/adjusted and the CFBD ratings files. we want it all." (relay, done and live) and then **"show as much as possible as cleanly as possible"** (this repo).
CC-CMD: `docs/CC-CMD-2026-12-12-vendor-ratings-all-fields-display.md`. Producer: field-relay-nba `3f8c90476` (superset forwarded), deployed, live boards read on runners 2026-12-12 (relay `cbb-live-verify` run 49031497330, `cfb-live-verify` run 49031817234).

## What the page shows now

A Dossier block **"Ratings, every field"** under the existing headline ratings rows, for every college game the vendor lists:

- **College football: six files**, in this order: Elo (2 values), SRS (4), SP+ (27), FPI (12), CORE (9), WEPA (23). 77 values per side.
- **College basketball: one file**, Adjusted (`/ratings/adjusted`, 7 values per side).
- One collapsible section per vendor file (all open), headed by its name and its count ("27 values"). Inside, one table: label | home | away, the team names repeated as column heads.
- Rows are grouped by the object they sit in (a small-caps sub-heading such as "DEFENSE · HAVOC"), in the order the vendor sent them (home side's paths first, then any path only the visitor has).
- Every vendor key is shown, as lower-case words ("front seven"); the exact vendor path is on the row (`data-path="sp.defense.havoc.frontSeven"`) and in its tooltip, so no key is only a paraphrase. A key the vendor adds tomorrow appears with no code change.
- Numbers print with at most three decimals and trailing zeros dropped (never `-0`); a null the vendor sent prints "not sent"; a side with no vendor team says "not in the vendor's ratings"; a side with a team but no row in that file says "no row in this file"; a path only the other side has says "not in this row".
- The credit line ("Source: Data provided by CollegeFootballData.com." / "...CollegeBasketballData.com.") closes the block. The Stats card keeps its compact four rows; the full set is Dossier-only.
- **Nothing is computed.** No ranking, comparison, highlight, "better side" or ordering of the vendor's numbers (Rule 47; ADR-002 Rules A and F). Display formatting only.

## Commits (three, each paired with an outbox entry)

1. The consumer: `src/VendorTree.fs` (rows walked to leaves), `Cbb.fs` / `Cfb.fs` decoders, `Splits.fs`, `DossierView.fs`, CSS in `site/index.html`, synthetic fixture and its generator, suite rows, render-check checks, 23 mutation ids and their record.
2. The render-check mutation harness (`scripts/mutate-render-check-ratings.mjs`) and its record.
3. The live probe (`scripts/tonight-ratings-all-probe.mjs`, its mutation harness, `tonight-ratings-all-probe.yml`).

## Verified in this session (artifact in brackets)

- **Confidence gate: 100% (15 of 15 rows) PASS**, `PW_USE_SYSTEM_CHROMIUM=1 node scripts/confidence.mjs`, HEAD `cead769`, tree DIRTY (the uncommitted changes were scored). Rows: tree-not-mutated, no-session-overlap, build, no-warnings, scaffold, poll-governance, forecast-pull-only, suite, fs0025, fieldday, harness-self-tests, mutation-anchors, mutation-record, outbox-pairing, page-in-a-browser (295 s). The gate does not print the render-check's check count; the row passed with the new 390 px check in the script. [local run log, not committed; the runner's record is `outbox/confidence-latest.json` after `gate-run.yml`]
- **Suite: 1333/1333 checks held** (`node build/VerifyMain.js`, final tree), including 17 new rows for the vendor tree, the two decoders, `Splits` rating rows and the Dossier block.
- **Mutation record: 1201 of 1201 ids CAUGHT** (`node scripts/mutation-record-check.mjs`: "checked 1201 recorded ids against 1201 in the table: 0 problem(s)"). The 23 new ids were run on the FINAL tree through the real engine (`mutation-check.mjs`): **23 of 23 CAUGHT**, each on its named row [`outbox/mutation-latest.json`]. Anchors: 1201 of 1201, 0 not exactly once. Engine self-test: ok.
- **Render-check mutation record: 14 of 14 CAUGHT**, each on its named check, each run restored the source and rebuilt clean [`outbox/mutation-render-check-ratings-2026-12-12.json`]. Harness `--self-test`: ok (14 mutants, anchors unique).
- **Probe harness: 37 of 37 mutants caught**; `tonight-ratings-all-probe.mjs --self-test`: ok.
- **Layout reviewed by screenshot** at drawer width and 390 px: one collapsible table per vendor file, label / home / away, sub-heading rows per parent object; `conference` values wrap to two lines at 390 px and nothing overflows.
- **Q3 refutation** (`grep -c adjusted` and `grep -c '"ratings"'` over the four existing fixtures: 0 each): the existing captures predate the superset, so Q3 stays HELD.

## Findings from proving the checks (Rule 77: each investigated before it was explained)

1. **`tonight-vendor-tree-null-leaf-refused` first ran CRASHED** (exit 1, no red row; 22 others CAUGHT). Cause, reproduced in a second copy: the CFB and CBB groups of `src/Suite.fs` built their shared overlays at group construction with `failwith` on a decode error, so a decoder made STRICTER on purpose ended the whole run with an uncaught exception before any row printed. Every earlier mutant in the table made a decoder more lenient, which is why this had never shown. Fix: `overlayOf` returns an overlay that says the board did not decode (`Cfb.NotLoaded` / `Cbb.NotAttached`), so every row that uses it is a named red row. Re-run: CAUGHT by 10 rows, including the named `VendorTree.decode walks a vendor row` row.
2. **`rc-all-cells-nowrap` SURVIVED** (render-check mutant that sets every cell `nowrap` with an auto table layout): the "no table overflows its block" check ran at the desktop width only, where the synthetic rows still fit. Added a 390 px check (no file table wider than its block, the drawer does not scroll sideways) and pointed the mutant at it; on the final tree the mutant is CAUGHT by that check alone (1 red row).
3. **Two render-check mutants reported CAUGHT-WRONG-CHECK / CRASHED** in their first form: renaming the block's own test id made the collapse check's click time out and the run ended before the named "no block of the other sport" check was reached. They were rewritten to ADD a second block under the other sport's id and leave the first alone; both then went red on the named check.
4. The probe's mutation harness found one surviving mutant (the file-order comparison, which was redundant with the path comparison for every case the self-test had); a row was added for a file under another test id with unchanged rows, and the mutant is now caught. 37 of 37.

## Decisions made, and why

- **Rows are walked generically to their leaves** (`VendorTree`), not mapped to a record: "we want it all" is then true by construction and survives a vendor adding keys. Cost: a leaf of any kind other than number, string, boolean or null is a named decode error (the relay itself refuses arrays).
- **The new decoder keys are Required**, as the repo treats every key (a missing key is a named error). Consequence to watch: if the relay ever served a board without `adjusted` / `ratings` / `conference`, the page would show the decode reason instead of the headline rows too. The live probe reads exactly this.
- **The fixture is synthetic** (`test/fixtures/synthetic-ratings-rows.json`: the relay's measured key paths, invented values; generated by `scripts/make-synthetic-ratings-rows.mjs --check`). A real full-row vendor capture is NOT committed: whether a committed capture of the vendor's rows is within its Terms (section 4 "reasonable portions", section 5 no mirror) is not mine to assess (Rule 45) and is flagged for the owner. The older headline-values capture `outbox/captures/cfb-board-2026-12-04.json` is untouched.
- **Committed artifacts carry shapes only**: the probe's manifest holds counts, verdicts and the first differing PATHS, never a vendor value.
- **The Stats card is unchanged** (four compact rows per sport); this work is the Dossier's.

## Integration state (Rule 65)

- Relay contract: `GET /v2/games?sport=cbb|cfb`, `side.cbbd.adjusted`, `side.cfbd.ratings.{elo,srs,sp,fpi,core,wepa}`, `side.cfbd.conference` (relay `CONTRACTS.md`).
- Client consumer: `Cbb.decode`, `Cfb.decode` -> `Splits.cbbRatingsFor` / `cfbRatingsFor` -> `DossierView.ratingsBlock`.
- Status: **VERIFIED live 2026-12-13** (addendum below); originally written as STAGED for the deployed page against live relay rows; the consumer, its suite, its mutation records and the browser check against a mocked relay are VERIFIED (above).
  - What is staged: the live probe `tonight-ratings-all-probe.yml` (`scripts/tonight-ratings-all-probe.mjs`) reading the deployed page against the relay's own `/v2/games?sport=cfb|cbb` board for the same slate.
  - What blocks it: the sandbox proxy refuses `*.workers.dev` and both vendor hosts, so the probe can only run on a runner, and the deployed Worker must carry this commit first.
  - What unblocks it: `deploy.yml` publishes this commit and confirms the live `version.txt` equals it.
  - Verify: `gh api -X POST repos/jeffunglesbee-create/field-tonight/actions/workflows/tonight-ratings-all-probe.yml/dispatches -f ref=main`, then read `outbox/tonight-ratings-all-probe-latest.json`. Done condition: verdict PASS with `adjustedShown`, `ratingsShown` and `creditShown` all true and a `coverage` string of the form "opened N of M". This also proves the deployed `Cbb.decode` / `Cfb.decode` accept LIVE bodies (the Required keys).

## Not verified, and not claimed

- The deployed page against real vendor rows (the probe is the instrument; see Status).
- Any real vendor row through the decoders in the SANDBOX (the sandbox cannot reach the relay or the vendors; the deployed page's decoders are exercised by the probe on a runner).
- Phone widths other than 390 px, other browsers, other days.
- The F# mutation record for the 23 new ids covers the SUITE; the page layer is covered by the render-check mutation record (14 mutants), not by `mutations.mjs`.
- A full `mutation-run.yml` dispatch (Actions cost, on the owner's request only).

## Addendum 2026-12-13: pushed, deployed, read live

- Pushed to `main`: `06c24fa` (consumer), `530a373` (render-check harness), `a0b7aec` (probe). HEAD equalled origin/main after the push.
- `verify` run 49042899051: success. `deploy` run 49043567819: success, including "Confirm the deployed page actually serves this commit".
- Live probe run 49043709282 (dispatched through the REST API): verdict **PASS**; `adjustedShown`, `ratingsShown`, `creditShown` true; CFB 3 games at 77 of 77 paths, CBB 3 games at 7 of 7 paths; `coverage`: CFB opened 3 of 6 rows (6 had a card), CBB opened 3 of 466 (252 had a card). Artifact: `outbox/tonight-ratings-all-probe-latest.json` (shapes only, committed by the runner as `7d054e4`). The deployed decoders therefore accept live bodies.
- Still not verified: every game beyond those six, other days, other browsers, the probe at phone width.
