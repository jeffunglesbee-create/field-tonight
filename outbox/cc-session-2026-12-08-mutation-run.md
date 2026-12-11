# 2026-12-08: the full mutation run on the 1159-entry table, and the one crash it found

## What ran

`mutation-run.yml`, run 48083665837, `workflow_dispatch`, on `7a5d389` (table 1139 to 1159: the 20 census, club and scout entries).
22 shards. 21 shards green, shard 12 red, `merge` red (it lands the record and then fails on purpose when the run is not a pass).

Record landed on main by `commit-mutation-record.sh`: `0efcf01`, `outbox/mutation-latest.json`.

```
coverage: checked 1159 of 1159 mutations in the table
tally:    {"CAUGHT":1158,"CRASHED":1}   ok: false   missing: []   unknown: []
```

## Probe output (read from the landed record, not from the run's log)

- The 20 ids added in `7a5d389`: 20 of 20 CAUGHT.
- The 37 `src/Scout.fs` mutants (the older ones were first checked against the sport-aware code by this run): 37 CAUGHT. `src/Scoreboard.fs` 13 of 13, `src/Editorial.fs` 15 of 15, `src/StatsView.fs` 35 of 35.
- No SURVIVED, no CAUGHT-WRONG-ROW, no ANCHOR-STALE.
- One CRASHED: `fieldday-ofiso-day-is-two-digits` (`Int32.TryParse(iso.Substring(8, 2))` to `Substring(8, 1)`), crash tail `Exception { message: 'Option has no value' }`. It was CAUGHT in the previous record (1147 of 1147), so the regression is in the suite, not in the mutant.

## Cause, found by reproducing it

Re-ran the one id locally (`mutation-check.mjs --ids fieldday-ofiso-day-is-two-digits`): CRASHED again, deterministically. Applied the mutant by hand and ran `node build/VerifyMain.js`: the harness self-test printed and then the process died with the uncaught exception, before any suite row reported.

`eflCensusRows` (written 2026-12-07 in this session) bound `let boro = listing ... "2026-12-05" ...`, and `listing` calls `(FieldDay.ofIso iso).Value`. A module-level binding is evaluated when the list is built, outside every predicate. With the mutant, day `05` reads as day `0`, `ofIso` returns `None`, `.Value` throws, and the run ends with no row to name. A crash is a detection, but the harness cannot attribute it, so the record counts it as not good.

## Fix

`src/Suite.fs`: `boro` is now `boro ()` and is called inside each row's predicate (9 sites). Nothing else changed.

**Where the fix landed:** not in a commit of its own. It sat uncommitted in the shared working tree while the auto-mode classifier refused my commit, and another session's commit `d88ceae` (FA Cup team-id colours, 2026-12-08) took it in with its own files. `git log -S'let boro () ='` names `d88ceae` as the first commit that has it. This session's rebase then conflicted on two parenthesisation differences only, and upstream's spelling was kept. The commit carrying this entry therefore changes no source.

- Suite after the fix: 1307 of 1307 checks held (the count includes rows added by another session since).
- Same mutant, same command, after the fix: `CAUGHT  fieldday-ofiso-day-is-two-digits  (26 rows ...)`. A named failing-row list now, not a crash.

## State of the record, stated plainly

`node scripts/mutation-record-check.mjs` today: `1159 recorded ids against 1167 in the table: 3 problem(s)`:

1. the record is not ok (the crash above, since fixed in source but not yet in a record);
2. 8 table ids are not in the record: `tonight-alias-*` and others added by the team-colour work after `7a5d389` (their own commit reports 8 of 8 caught locally; no runner record covers them);
3. 1 verdict is not CAUGHT: the same id.

So the gate's `mutation-record` row is red and stays red until one more full run lands a record covering the 1167. Gate on this commit: 13 of 14 (93%), only `mutation-record` failing, the other 13 rows PASS (including `page-in-a-browser`, 291 s). This commit changes no source (an outbox entry only), so the 93% is the standing state of the record, not a new exception; `7a5d389` was the exception.

## Not done, and why

A second full run is about 420 runner-minutes. It is the only way to produce a record (a hand-merged record would not be the runner's output). It is not started: that is an Actions cost the owner has not been asked about for a second time. Done condition for closing it: dispatch `mutation-run.yml` once, and `node scripts/mutation-record-check.mjs` exits with no problem lines and `confidence.mjs` reports 14 of 14. Cheapest: batch it with the next table change.

## Commits

- `7a5d389`: 20 table entries (1139 to 1159).
- `d88ceae` (another session's): carries the `boro ()` fix, unannounced.
- (this commit): this entry only.

## Owner decision, 2026-12-09: batch

Asked whether to start the second full run now or hold it, the owner answered "Batch". So no run is started for the crash fix alone. The next commit that changes `scripts/mutations.mjs` carries the one full `mutation-run.yml` dispatch (gh api workflow_dispatch, or push `outbox/.trigger-mutation-run`) AFTER the table is final, and that run covers every id in the table at that moment, which includes the 8 `tonight-alias-*` ids and the id that crashed.

Done condition, unchanged: `node scripts/mutation-record-check.mjs` prints no problem line, the record names `fieldday-ofiso-day-is-two-digits` CAUGHT, and `confidence.mjs` reports 14 of 14. Until then `mutation-record` is the one red gate row, by design. Nothing is scheduled: the trigger is the next table change, not a date. Table at the time of this note: 1167 ids; record: 1159.

### Refinement, 2026-12-10: the batch point is after Saturday's matches

Owner: "After Saturday's set of matches" (2026-12-12). The full run is armed for Sunday 2026-12-13 10:00 ET (reminder `trig_012D8NvxPwhwUwR8Rn2A1ikX`, fires into this session): re-census with Saturday's EFL round in the captures, finalise the table, gate, one `mutation-run.yml` dispatch, record check, outbox entry `cc-session-2026-12-13-mutation-run-2.md`. Done condition as above. Nothing runs before then.

## Correction, 2026-12-10: the "record 1159, second run needed" premise was stale

The sections above say the record covers 1159 of 1167 ids and that a second full run is needed. That was measured BEFORE the rebase that brought in `d88ceae` (another session, 2026-12-08 16:59Z), and I did not re-run `mutation-record-check.mjs` after the rebase. `d88ceae` landed `outbox/mutation-latest.json` merged to **1178 of 1178** (generated 2026-12-08T16:51:44Z, 4 shards, `ok: true`, `{"CAUGHT":1178}`), which holds the 8 `tonight-alias-*` ids, 11 id mutants and the re-run `fieldday-ofiso-day-is-two-digits` as CAUGHT.

Probed 2026-12-10 on `cefe836`: `mutation-record-check`: `checked 1178 recorded ids against 1178 in the table: 0 problem(s)`; `confidence.mjs`: 100% (14 of 14), tree clean.

Provenance, stated plainly: that record is the repo's own engine run locally in 4 shards and merged with `mutation-merge.mjs`, not a `mutation-run.yml` run on a runner. The checker accepts it. The 22-shard runner run 48083665837 (1158 CAUGHT on the 1159 table) stands beside it as the independent runner measurement.

So the batched full run is not needed for the gate. The Sunday 2026-12-13 reminder is reduced to the census after Saturday's matches; a full run happens only if that census changes the table, or the owner wants a runner-produced record.

### Owner ruling, 2026-12-11: skip the runner record

No `mutation-run.yml` run is dispatched for the 1178-id record; the locally merged record stands. Sunday's reminder (`trig_012D8NvxPwhwUwR8Rn2A1ikX`) runs the census only and merges any new ids locally.
