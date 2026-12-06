# Session Record: a restore build that crashes with only the compiler's stack frame is retried (Task 2, rule (b))

- Date: 2026-12-06
- Repo: `field-tonight`
- Scope: `scripts/mutation-lib.mjs` (`isCompilerCrash` also matches `at FSharp.Compiler.`), `scripts/mutation-check.mjs` (two engine self-test rows and a fake-compiler option for a frames-only crash), `docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md` (Status line, section 6), this entry.
- Authority: BUILD-ON-A. That CC-CMD's Task 2 was written to wait for a restore-build event and to be applied by a stated rule when one arrived; `mutation-run` 47600276194 attempt 1 delivered two (shards 14/21 and 20/21), and the event matches rule (b). No ruling or hold in it is undone.
- No ESPN request was made, no ESPN-reading workflow was dispatched by this session, and no Drive upload was dispatched.

## What the two events were (read 2026-12-06 from the jobs' logs)

Both stopped on `restore build FAILED after 1 attempt(s), source back true, output back false`, after `at-overtime-clock-words` (job 145926687238) and `tonight-fpl-negative-decimal-accepted` (job 145926687257), with the same one-frame head (`PhasedDiagnostic.FormatCore`, `CompilerDiagnostics.fs:line 2000`). Both shards succeeded on the re-run. `isCompilerCrash(head)` was `false`: that is why one attempt was made and no retry (the loop's condition is `isCompilerCrash(r.out)`).

## What was verified here, with the command and the result

| claim | command | result |
|---|---|---|
| the new rows are not vacuous | `node scripts/mutation-check.mjs --self-test` with the new pattern taken out of `isCompilerCrash` | red on both: `got [false,false] want [true,false]` and `got ["CAUGHT",1,1,false,true] want ["CAUGHT",2,1,true,true]` (one attempt, tree not clean: the stop, reproduced on the engine's fake compiler) |
| they hold with it | the same command, the pattern restored | `mutation-check self-test: ok` |
| an ordinary stack line is not read as a crash | the unit row's second input, `error FS0001 ... at Tonight.Suite.all() in src/Suite.fs:line 12` | `false`, in the same row |

## Not verified, and what unblocks it (Rules 73, 74, 91)

1. **That a real restore crash now recovers in place.** The fake compiler proves the engine retries on that text; it does not prove the compiler's next crash recovers on a second attempt (premise P1 of the CC-CMD). Unblock: the next `mutation-run` record or log that carries a retried build; if every attempt crashes with the same head, rule (a) applies.
2. **That nothing else in a runner's output contains `at FSharp.Compiler.`** outside a compiler crash. The compiler's own frames appear in its output only when it threw; that is read, not measured over the existing logs. A false match would cost one extra build attempt, not a wrong verdict.

## HEAD progression

`cda4592` (the `Verify.run` port) -> the commit this entry is in.
