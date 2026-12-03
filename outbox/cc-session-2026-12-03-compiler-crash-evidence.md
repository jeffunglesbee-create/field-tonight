# 2026-12-03 — the mutation run now records what a compiler crash looked like (Task 1 of CC-CMD-2026-12-03-mutation-compiler-crash-evidence)

**Result.** A build that needed a retry after an F# compiler crash, and a restore build that failed after every attempt, now leave evidence in two places the next person can read: the committed record (`buildCrashes`, `restoreAttempts`, `restoreCrashes` on the entry) and the job log (a note on the entry's own line, and a `STOP` line that prints every attempt's head). The merge prints how many builds were retried and which. Before this, the 2026-12-02 stop left two stack frames and no message, and a restore crash that recovered left nothing. The root cause of the crash is still unknown; this is the evidence its decision rule waits on (`docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md`, Tasks 2 and 3).

## The change

| file | change |
|---|---|
| `scripts/mutation-lib.mjs` | Three pure functions. `failureHead(output)`: the line that carries the crash and the two after it, else the first error line, else the first line; one line, at most 300 characters, colour codes dropped, `null` for no output. `retryNote(rec)`: the note for an entry's log line. `stopLine(id, rec)`: the `STOP:` line, its first line unchanged, followed by one line per restore attempt. |
| `scripts/mutation-check.mjs` | `build()` returns `heads`: what each FAILED attempt said, in order (the retried ones, and the last one when it failed too). `runMutation` records `buildCrashes` next to the existing `buildRetried` and `buildAttempts`, and `restoreAttempts` and `restoreCrashes` whenever the restore build was retried or failed. `main` prints `retryNote(rec)` after each entry and `stopLine(...)` where it printed a bare STOP. The self-test gains 13 checks. |
| `scripts/mutation-merge.mjs` | `retryCounts(records)` and one printed line, `builds retried after a compiler crash: mutated N (ids), restore M (ids)`, in the step summary the merge job already writes. The committed record's shape is unchanged apart from the per-entry fields. |
| `docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md` | Status: Task 1 built. Task 1b filed (below). |

No behaviour of the retry changed: still `BUILD_ATTEMPTS` 3, each retry from an empty output directory, a retry only on `isCompilerCrash`.

## Proof (Rule 89, 90, 91)

- **Self-tests, 13 new checks:** `failureHead` (the crash line and the two after it; an ordinary failure's first error line; nothing is `null`; 300 characters and colour codes), `retryNote` (nothing for one attempt; each build named), `stopLine` (starts with the searched line; FAILED, the attempt count, each attempt's head), three engine cases against a fake build that crashes on chosen invocations (a mutated build that crashes once; a restore build that crashes once; a restore build that crashes on every attempt it is allowed, `BUILD_ATTEMPTS` of them, which also leaves the source byte-identical), and the merge's `retryCounts`. `node scripts/mutation-check.mjs --self-test` and `node scripts/mutation-merge.mjs --self-test` print ok.
- **Each check broken on purpose, 22 of 22 caught.** A one-off (the script is in the session scratchpad, not committed) applies each break to a COPY of `scripts/`, requires its anchor to occur exactly once, and requires the target's self-test to exit non-zero naming the check that guards the property: truncation, colour codes, the crash line only, the empty-output case, each retry threshold, the STOP prefix, the heads, FAILED, the attempt count, `build()` not keeping a retried attempt's head, not keeping the last failed attempt's head, `buildCrashes`, `restoreAttempts`, `restoreCrashes` not recorded, a recovered restore leaving no trace, the loop retrying fewer times than allowed, and the merge counting from the wrong field or nothing. **The first run caught 20 of 21, and the one miss was informative:** the break `buildAttempts > 1` to `>= 0` was invisible because the test passed `buildAttempts: undefined` (`undefined >= 0` is false). The test input is now `{buildAttempts: 1, restoreAttempts: 1}` and `{}`, and the symmetric break on the restore side was added; the re-run caught 22 of 22.
- **End to end on the real engine, with crashes injected.** The real `scripts/mutation-check.mjs` (the real `dotnet fable` build, the real suite) on one real entry, `canonical-club-value-is-the-canonical-name`, with a shim in front of `dotnet` that crashes the 2nd, 4th, 5th and 6th `dotnet fable` invocation (the mutated build's first attempt; then every restore attempt): `SHIM_COUNT_FILE=/tmp/count SHIM_PLAN=",2,4,5,6," PATH=<dir with the shim>:$PATH node scripts/mutation-check.mjs --only canonical-club-value-is-the-canonical-name --out <file>`. 47 s. The log:

  ```
  CAUGHT   canonical-club-value-is-the-canonical-name  (1 row: CanonicalFeed.canonicalClubValue is the canonical name a club is compared by)  [compiler crash retried: mutated build 2 attempts; restore build 3 attempts]
  STOP: after canonical-club-value-is-the-canonical-name the tree is not provably clean (source or compiled output differs from the baseline): restore build FAILED after 3 attempt(s), source back true, output back false
    attempt 1: error FSHARP: internal error: Object reference not set to an instance of an object. (code 193) | at FSharp.Compiler.Shim in e2e.fs:line 4
    attempt 2: ... line 5
    attempt 3: ... line 6
  ```

  The record it wrote: `buildRetried: true, buildAttempts: 2, buildCrashes: [1 head], restoredClean: false, restoreAttempts: 3, restoreCrashes: [3 heads], notClean: {rebuilt: false, sourceBack: true, digestBack: false}`; `retryCounts` on it: `{"mutated": [that id], "restore": [that id]}`. `git status` afterwards: only the three scripts modified, `src/CanonicalFeed.fs` untouched. The shim is the only injected fault; it is a one-off and is not committed, and it is short enough to keep here so the run can be repeated (save it as `dotnet` in an otherwise empty directory, `chmod +x`, and put that directory first on `PATH`; `/usr/bin/dotnet` is this sandbox's real one):

  ```bash
  #!/usr/bin/env bash
  if [ "$1" = "fable" ]; then
    n=$(( $(cat "$SHIM_COUNT_FILE" 2>/dev/null || echo 0) + 1 )); echo $n > "$SHIM_COUNT_FILE"
    case "$SHIM_PLAN" in *",$n,"*) echo "error FSHARP: internal error: Object reference not set to an instance of an object. (code 193)"; echo "   at FSharp.Compiler.Shim in e2e.fs:line $n"; exit 1;; esac
  fi
  exec "/usr/bin/dotnet" "$@"
  ```
- **Not covered (Rule 91):** a REAL compiler crash cannot be provoked on demand, so what a real crash's text looks like is exactly what the next event will show; the two print calls in `main()` were covered by the one-off end-to-end run above and by the `retryNote` and `stopLine` unit checks, not by a committed self-test (a self-test does not run `main`). **Closed later the same day:** `scripts/proof-engine-main.mjs` (`outbox/cc-session-2026-12-03-engine-exit-status.md`) now runs the real `main` against a fake compiler in `verify` and the gate, with a scenario and a broken copy of the engine for each print call.

## Observed, not changed (TOUCH-ONLY-A, Rule 69)

In the end-to-end run the engine exited 0 although it printed `STOP` and the entry's `restoredClean` was false. `main` exits 1 on `bad.length || records.length !== selected.length`, and when the entry that stops the run is the LAST of the selection, `records.length === selected.length`. In a shard the merge still refuses the run (`mergeShards` lists any `restoredClean === false` record in `notGood`), so the run is red, but the shard's own job is green and says so. Filed as Task 1b of the CC-CMD with its done condition. Not changed here because it is a change to the engine's exit contract, not to what it records.

## Verify on the next real run (STAGED, Rule 74)

- **Staged:** the new log lines and record fields on a real runner build.
- **Blocked by:** the crash is intermittent (about 0.5% of mutated builds, and two restore stops in six sharded runs), and a run is about 420 runner-minutes, dispatched when the owner asks.
- **Unblocked when:** the next `mutation-run` finishes.
- **Verify:** `gh api repos/jeffunglesbee-create/field-tonight/actions/runs/<id>/jobs` then each shard job's log (`gh api repos/jeffunglesbee-create/field-tonight/actions/jobs/<job id>/logs`) searched for `compiler crash retried` and `STOP:`; the merge job's summary for `builds retried after a compiler crash`; `git show origin/main:outbox/mutation-latest.json | node -e 'const j=JSON.parse(require("fs").readFileSync(0,"utf8")); console.log(j.records.filter(r=>r.buildCrashes||r.restoreCrashes).map(r=>[r.id,r.buildAttempts,r.restoreAttempts]))'`. A run with no crash prints none of these, which is the normal case.

**RESULT:** `d9186a4`: `verify` #47006144670 success (push, 00:47:18Z to 00:50:42Z), then `deploy` #47006619664 success (workflow_run, 00:50:46Z to 00:52:03Z). Both read from the Actions API on 2026-12-03. The new log lines and record fields have not yet appeared in a real run: that is the STAGED item above.
