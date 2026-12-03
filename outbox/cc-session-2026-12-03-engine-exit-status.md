# 2026-12-03 — a mutation shard whose last entry stops on a not-clean tree now exits non-zero (Task 1b of CC-CMD-2026-12-03-mutation-compiler-crash-evidence)

**Result.** `scripts/mutation-check.mjs` exits 1 whenever any entry left the tree not restored clean, including when that entry was the last one selected. Before, it printed `STOP`, wrote `restoredClean: false` and exited 0, so the shard job was green while the merge refused the run. Measured on the real engine (the real `dotnet fable` build, the real suite, one real entry, compiler crashes injected through a shim in front of `dotnet`): exit 0 at `d9186a4`, exit 1 after this change, and exit 0 on the same run with nothing injected.

## The three runs (same entry `canonical-club-value-is-the-canonical-name`, same shim in front of `dotnet`; only the injected faults differ)

| run | engine | injected | exit | record: `restoredClean` | `buildAttempts` / `restoreAttempts` |
|---|---|---|---|---|---|
| before | `d9186a4`, clean tree | the mutated build's first attempt crashes, and every restore attempt crashes (shim invocations 2, 4, 5, 6) | **0** | false | 2 / 3 |
| after | this change | the same | **1** | false | 2 / 3 |
| control | this change | nothing (an empty plan) | 0 | true | none / none |

The log of "after" is the log of "before" line for line: the `[compiler crash retried: mutated build 2 attempts; restore build 3 attempts]` note on the entry's line, the `STOP:` line, and the three attempts' heads. Only the exit status differs. Each run is about a minute (a real build and a real suite). `git status` afterwards shows only this change's files; `src/` is untouched. The shim is the one in `outbox/cc-session-2026-12-03-compiler-crash-evidence.md` (plan `,2,4,5,6,` for the crash run, `,` for the control):

```
SHIM_COUNT_FILE=<file> SHIM_PLAN=",2,4,5,6," PATH=<dir holding the shim named dotnet>:$PATH node scripts/mutation-check.mjs --only canonical-club-value-is-the-canonical-name --out <file>; echo EXIT=$?
```

## The change

| file | change |
|---|---|
| `scripts/mutation-lib.mjs` | `runExitStatus(records, selectedCount)`, pure: 1 when an entry's verdict is not good, when the run stopped before every selected entry ran, or when any record has `restoredClean === false`; otherwise 0. The third clause is the merge's own rule (`mergeShards`: `notGood`). |
| `scripts/mutation-check.mjs` | `main` ends `process.exit(runExitStatus(records, selected.length))` where it had `bad.length \|\| records.length !== selected.length ? 1 : 0`. Four self-test checks on the function. |
| `scripts/mutation-merge.mjs` | One self-test check: a shard's exit status and the merge's judgment of the same records agree on four record sets (all good; a survivor; the last, then the first, not restored clean). |
| `scripts/proof-engine-main.mjs` (new) | The real `main`, run end to end against a fake compiler: five scenarios and five broken copies of the engine. See the proof section. |
| `.github/workflows/verify.yml`, `scripts/confidence.mjs` | The proof is a step of `verify` and part of the gate's `harness-self-tests` row. |
| `docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md` | Status: Task 1b built. |

## Proof (Rule 89, 90, 91)

- **The new self-test checks, broken on purpose: 10 of 10 (break, self-test) pairs went red on the check that guards the property.** Six breaks of the function and of the merge's rule (each anchor unique and applied): the restored-clean clause removed, the early-stop clause removed, the verdict clause removed, the restored-clean test reversed, the result inverted, and the merge no longer refusing an unclean tree. The first run caught 9 of 10, and the miss was a real weakness: with the restored-clean test reversed, the check "a tree not restored clean is 1" still passed, because every case paired the unclean entry with a clean neighbour and a reversed test flags the neighbour instead (a different check, "every selected entry caught and restored clean is 0", caught the break, but this one could not). The check now includes the lone unclean entry, which a reversed test cannot satisfy; the re-run caught 10 of 10. The break script is a one-off in the session scratchpad and is not committed.
- **`node scripts/proof-engine-main.mjs`** (about 2.4 s): it copies `mutation-check.mjs` and `mutation-lib.mjs` into a scratch project, gives it a three-entry table and a `dotnet` shim that copies one source file and crashes on chosen invocations with the F# compiler's own message, and runs the real `main` on five situations. Each asserts the exit status, the printed lines, the record and the source file's bytes afterwards.
  - Scenarios, 5 of 5 hold: **clean** (two entries caught, exit 0), **last-entry stop** (the restore build of the last selected entry crashes on every attempt: exit 1, both entries in the record, the last `restoredClean: false`, the `STOP: after m2` line carrying what the compiler said), **mid-run stop** (the first entry's restore build crashes: exit 1, one entry in the record, the second never run), **survivor** (exit 1, `SURVIVED`, tree clean), **recovered crash** (one crash, retried: exit 0, the note on the entry's own line, `buildCrashes` holding it).
  - Mutants, 5 of 5 caught, each by the scenario that guards its property and with the clean scenario still green: the old exit expression (the defect itself), the restored-clean clause removed from the function, the STOP line not printed, the run carrying on after a stop, the retry note not printed.
  - **The scenarios against the engine as committed at `d9186a4`** (its two files copied into a scratch directory beside the proof): only `last-entry stop` fails, with `exit 0, want 1: a stop on the last selected entry must not exit 0`; the other four pass. That is the defect, found by the scenario built to find it.
- **This also closes a gap Task 1 left open.** `outbox/cc-session-2026-12-03-compiler-crash-evidence.md` said the two print calls in `main()` (the retry note and the STOP line) were covered by a one-off run and the unit checks, "not by a committed self-test". They are now covered by a committed proof: `last-entry stop` and `recovered crash`, and the three mutants that remove the STOP line, the break after it and the note.
- **The gate:** `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`: 14 of 14 rows, full mode, over this staged change (HEAD `d9186a4`, tree dirty and scored); the `harness-self-tests` row now runs the new proof.
- **Not covered (Rule 91):** the real F# compiler's crash text (the shim writes the compiler's message but is not the compiler; what a real crash looks like is what the next real event will show), the suite's real rows (the fake suite has two), and the runner (this proof runs in the sandbox and in `verify`, not in a shard job).

## Observed, not changed (TOUCH-ONLY-A, Rule 69)

An entry whose anchor is stale returns `ANCHOR-STALE` before `restoredClean` is ever set (nothing was mutated, nothing rebuilt), and `main`'s stop condition is `!rec.restoredClean`, so it stops the run with the line meant for a failed restore. Measured 2026-12-03 by calling `runMutation` on `README.md` with an anchor that is not in the file, then `runExitStatus` and `stopLine` on the record: `{"verdict":"ANCHOR-STALE","restoredClean":"(absent)","mainWouldStop":true,"exitStatusIfLast":1}` and `STOP: after stale-probe the tree is not provably clean ...: restore build FAILED after 1 attempt(s), source back undefined, output back undefined`. The exit status is right (the verdict is not good) and stopping at a stale anchor may well be what is wanted; the message is wrong for it. In CI a stale anchor does not reach `main`: `node scripts/mutation-check.mjs --anchors` runs first in the same job ("The harness's own logic" step of `mutation-run.yml`, and a step of `verify`), and a stale anchor fails that step. Not changed here: it is a change to what the engine prints for a case CI cannot reach.

## Verify on the next real run (STAGED, Rule 74)

- **Staged:** nothing on the engine's own behaviour, which the three runs and the proof cover. What a real run adds is a real compiler's text and a real stop on a shard's last entry.
- **Blocked by:** the crash is intermittent (about 0.5% of mutated builds, and two restore stops in six sharded runs), and a run is about 420 runner-minutes, dispatched when the owner asks.
- **Unblocked when:** the next `mutation-run` has a shard whose last selected entry stops. Then that shard's job is red (`gh api repos/jeffunglesbee-create/field-tonight/actions/runs/<id>/jobs --jq '.jobs[]|[.name,.conclusion]|@tsv'`), where before it would have been green and only the merge red.
- **Why no more is claimed:** the job-level path is the existing step "This shard's result decides its job" (`steps.run.outcome != 'success'`), which already turned shard (2/14) red in run 46988985363 attempt 1 on a mid-run stop (conclusion `failure`, read from the Actions API on 2026-12-03). This change sends the last-entry stop down the same path.

**RESULT:** `c42d051`: `verify` #47007962432 success (push, 01:00:49Z to 01:04:09Z, which includes the new step "The mutation engine's main (proof)"), then `deploy` #47008436067 success (workflow_run, 01:04:11Z to 01:05:31Z). Both read from the Actions API on 2026-12-03. Task 1b is built and proven; the one thing only a real run can add is a real compiler's text and a real stop on a shard's last entry (the STAGED item above).
