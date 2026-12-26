# "What changed" names added time beside the red card (2026-12-26)

Owner: "yes" to adding added time as a third possible explanation, in field-laboratory and here. Laboratory commit
`486ac69b` (its record: `outbox/cc-session-2026-12-26-gio-swing-added-time.md`). `src/DismissalSwing.fs` is byte-identical
in the two repositories.

## Why
Chelsea v Aston Villa, BSD event 209689: of Chelsea's 11 shots after the 55th-minute card, 7 came in added time. Outside
added time they took 4 of 6 (67%) against 8 of 15 (53%) before the card, a move of 13 points, under the method's own 20.

## Changed
- `src/DismissalSwing.fs` (method version 2), `src/Suite.fs` (five rows and the paragraph rows), `scripts/render-check.mjs`
  (the paragraph, and 3 open explanations), `scripts/mutations.mjs` (six entries).
- `outbox/mutation-latest.json`: 1346 ids, all CAUGHT. 22 run here (every entry on `DismissalSwing.fs` and
  `MatchChange.fs`), 1,324 carried over from the previous record and not re-run.

## One thing that went wrong in the run
The first mutation run was started under a 590 s time limit. The signal stopped the compiler during one entry
(`swing-lets-added-time-replace-chance`), which was recorded as DOES-NOT-COMPILE with an empty note. Run alone it compiles
and is CAUGHT (four rows fail); that second verdict is the one recorded.

## Correction to the earlier record
`cc-session-2026-12-26-what-changed.md` says the relay's full-time finaliser is "built locally and not deployed". It is
deployed: relay commit `d88c6cf04` is inside `e7a214ff0`, whose deploy run succeeded on 2026-12-26.

## Gate
`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`: 100%, 15 of 15 rows, on the tree at
`5e75606` with these changes uncommitted.
