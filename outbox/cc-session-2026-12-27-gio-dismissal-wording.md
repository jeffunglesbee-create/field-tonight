# The sentences that count shots in "What changed" (2026-12-27)

Owner: "Yes, push the lab change and fix the wording, lets be more careful and not constantly make changes like
previous instances, don't parse the statement too heavily, follow through"

## What the page says now
1. One shot is "the only shot", two of two "both shots", all of them "all N shots".
2. A side that took none of a spell is told from the side that took them all.
3. The added-time sentence becomes two sentences when its two halves have different sides.
4. One substitution is "the change" or "that change".
5. "1 point", and "less than 1 point" for a share that did not move.

No number, test, verdict or section of the page changes.

## Built
`src/DismissalSwing.fs` is byte-identical with field-laboratory's (built there first, `71b690db`). `src/Suite.fs`
(the laboratory's rows), `scripts/mutations.mjs` (9 entries), `scripts/render-check.mjs` (two expected sentences).

## Checked before the gate
1536 of 1536 suite rows. Browser check 450 of 450. 49 of 49 breaks on `DismissalSwing` and `MatchChange` caught; the
other 1324 records in `outbox/mutation-latest.json` are carried from the previous run. The 260 stored matches with a
sending-off were rerun on this build: 213 read differently, none changed kind.

## Gate
15 of 15 rows, 100%, on the final tree, including the browser checks.
