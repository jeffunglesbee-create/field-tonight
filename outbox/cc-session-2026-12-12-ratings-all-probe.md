# Session 2026-12-12: the live probe for "Ratings, every field"

Companion to `outbox/cc-session-2026-12-12-vendor-ratings-all-fields-display.md` (the consumer). Owner order: "show as much as possible as cleanly as possible".

## What was built

- `scripts/tonight-ratings-all-probe.mjs`: reads the DEPLOYED page's Dossier blocks (`dossier-cfb-ratings-all`, `dossier-cbb-ratings-all`) and compares every row, in order, with the leaves of the relay's own `/v2/games?sport=cfb|cbb&date=` board read before and after the page. Imports `daysWindow` from `scripts/tonight-cfb-dossier-probe.mjs`.
- `scripts/mutate-tonight-ratings-all-probe.mjs`: Rule 90 harness for the probe's own oracle. **37 of 37 mutants caught.** One survivor in the first pass ("files and their order not compared") was fixed by adding a self-test row; the harness asserts each anchor is unique and applied.
- `.github/workflows/tonight-ratings-all-probe.yml`: `workflow_dispatch` only (Actions budget). Runs the probe's self-test and its mutation harness, then the probe, then commits `outbox/tonight-ratings-all-probe-latest.json` through `scripts/commit-record.sh`.

## What the manifest carries

Shapes only (vendor Terms section 5): counts, verdicts, the first differing PATHS, the booleans `adjustedShown`, `ratingsShown`, `creditShown`, and a `coverage` string "opened N of M ...". No vendor value is written.

## Status: RAN, PASS (run 49043709282, 2026-12-13); the STAGED block below is kept as the record of what was needed

- What is staged: the run of the probe against the deployed page and the live relay.
- What blocks it: the sandbox proxy refuses `*.workers.dev` and the vendor hosts; the probe runs on a runner. The deployed Worker must carry the consumer commit first.
- What unblocks it: `deploy.yml` publishes the consumer commit and confirms the live `version.txt` equals it.
- Verify:

```
gh api -X POST repos/jeffunglesbee-create/field-tonight/actions/workflows/tonight-ratings-all-probe.yml/dispatches -f ref=main
# then, once the run is green:
node -e 'const m=JSON.parse(require("fs").readFileSync("outbox/tonight-ratings-all-probe-latest.json","utf8"));console.assert(m.verdict==="PASS",m.verdict);console.assert(m.adjustedShown&&m.ratingsShown&&m.creditShown);console.log(m.coverage)'
```

- Done condition: verdict PASS, the three booleans true, and a printed `coverage` with its denominator.

## Result of the first run (2026-12-13)

Verdict PASS on site version `a0b7aecf9a9a000d0cb5a5b28977c78de80eaadd`: CFB 3 games at 77 of 77 paths, CBB 3 games at 7 of 7; `adjustedShown`, `ratingsShown`, `creditShown` true; coverage "opened 3 of 6" CFB rows and "3 of 466" CBB rows.

## Not verified

- Every other game, other days, other browsers and phone widths (the probe opens three games per sport; the 390 px layout is covered by the render-check against a mocked relay, not by this probe).
