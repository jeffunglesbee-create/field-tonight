# CC-CMD-2026-12-03 — The compiler crash in the mutation run: record what it looks like, then decide from the record

**Status:** Task 1 is BEING BUILT in the session that filed this (field-tonight `scripts/`; the outbox entry that pairs the build commit records it). Tasks 2 and 3 WAIT, each with its unblock criteria in section 3. Filed 2026-12-03 from the owner's "run it" (`mutation-run` run 46988985363), as the second CC-CMD for the item that run left open (Rule 87.4).
**Targets:** `jeffunglesbee-create/field-tonight`: `scripts/mutation-check.mjs`, `scripts/mutation-lib.mjs`, `scripts/mutation-merge.mjs` (Task 1); `.github/workflows/` (Task 3 only).
**Governance:** field-tonight `CLAUDE.md`; BUILD-ON-A. Searched before filing, by content, not title: `grep -rln "FableError\|compiler crash\|Object reference not set\|buildAttempts\|buildRetried\|not provably clean" docs outbox scripts` finds only outbox session documents (`cc-session-2026-11-27-mutation-harness.md`, `cc-session-2026-12-01-ci-red-since-phase-d.md`, this week's two) and the engine itself: no CC-CMD covers it, so nothing is added to an existing one. Rulings read: `cc-session-2026-12-01-ci-red-since-phase-d.md` raised `BUILD_ATTEMPTS` from 2 to 3 and called it "a mitigation of a flake ... not a fix of the crash", and said that if the crash shows up in `verify` again "it gets that bisect". Nothing here undoes that.

## 1. What is true now (measured 2026-12-03)

| Claim | Evidence |
|---|---|
| The crash is the F# compiler's `internal error: Object reference not set to an instance of an object`, on the runners' SDK 10.0.404; the same commits build clean locally on 10.0.115. | `outbox/cc-session-2026-12-01-ci-red-since-phase-d.md` (verify's `Build` on `e08034c`; not reproduced locally). Not re-measured today. |
| Mutated builds that crashed once and recovered on the second attempt: 3 in the record at `0152bca`, 4 in the record at `241ba18`. None needed a third attempt. | `git show <sha>:outbox/mutation-latest.json`, records with `buildRetried`: all `buildAttempts: 2`. That is 7 of the 1,370 mutated builds of two runs. |
| Restore rebuilds that did not recover: two stops. Shard 6 of the second sharded run (46686938123) crashed "twice running"; run 46988985363 attempt 1, shard 2/14, stopped after `canonical-club-value-is-the-canonical-name`. | The 12-01 document, and the record at `4959293`: that entry's mutated build was fine (verdict `CAUGHT`), `notClean` is `rebuilt: false, sourceBack: true, digestBack: false`, its `tail` is compiler stack frames (`PhasedDiagnostic.FormatCore`, `FSharpDiagnostic.CreateFromException`). |
| The restore rebuild is retried by the same `build()` as the mutated one, but its attempts are not recorded, the crash text is not recorded beyond two stack frames, and the `STOP` line prints no compiler output. | `scripts/mutation-check.mjs`: `runMutation` sets `buildRetried` and `buildAttempts` from the mutated build only; `main` prints `STOP: after <id> the tree is not provably clean ...` and nothing else. |
| A restore crash that recovers on a retry leaves no trace, so the count of crashes above is a floor. | Same code. |
| The sandbox cannot read the shard artifacts (the artifact host answers 403 through the egress proxy), but it can read a job's log (`gh api repos/{o}/{r}/actions/jobs/{id}/logs`). So evidence has to be in the LOG as well as in the record. | Measured 2026-12-02 and 2026-12-03. |

**Not known (and not to be written as a finding before it is):** how many attempts the 2026-12-02 stop made, what its first failing output said, whether a restore-build crash repeats on a retry the way it did in shard 6, and whether the crash depends on the SDK band at all.

## 2. Premises, each with the one thing that refutes it (Rule 100)

| Premise (an hypothesis, not a finding) | What refutes it |
|---|---|
| P1. A restore-build crash persists through the in-place retries (the build state is poisoned), unlike a mutated-build crash (7 of 7 recovered on attempt 2). | The next restore event's `restoreAttempts` and `restoreCrashes`: a recovery on attempt 2, or different heads from attempt to attempt, refutes it. |
| P2. A retry cannot recognise this crash because its text does not match `isCompilerCrash` (so no retry happens at all). | `restoreAttempts: 1` with a crash head that the regex misses. |
| P3. The crash is specific to SDK 10.0.404. | An A/B over enough builds on a pinned older band (Task 3). At the 0.5% rate of the mutated builds, about 700 builds per arm are needed for 3 to 4 expected events, which is roughly 3 runner-hours per arm. |

## 3. Tasks (each its own artifact; Rules 87 and 89)

0. **Probe block, first (read from HEAD, not from this page):**
   `grep -n "BUILD_ATTEMPTS\|buildRetried\|buildAttempts\|restoreAttempts\|isCompilerCrash\|STOP:" scripts/mutation-check.mjs scripts/mutation-lib.mjs`;
   `node -e 'const j=require("./outbox/mutation-latest.json"); console.log(j.records.filter(r=>r.buildRetried||r.restoreAttempts>1||r.restoredClean===false).map(r=>[r.id,r.buildAttempts,r.restoreAttempts]))'`;
   `gh api repos/jeffunglesbee-create/field-tonight/actions/workflows/mutation-run.yml/runs?per_page=5 --jq '.workflow_runs[]|[.id,.conclusion,.created_at]'`.
1. **Record the evidence (built in the filing session).** `failureHead(output)` in `mutation-lib.mjs` (pure): the first crash line and the two lines after it, else the first error line, truncated. `build()` returns the head of every failed attempt. `runMutation` records `buildCrashes` (mutated build, when retried) and `restoreAttempts` and `restoreCrashes` (restore build, when retried or failed). The per-entry log line says when a build needed more than one attempt, and the `STOP` line prints the restore build's attempts and heads. `mutation-merge.mjs` prints how many builds were retried and which. Each new check is broken on purpose and must go red. Artifact: `node scripts/mutation-check.mjs --self-test` printing ok with three crash cases (mutated crash then recovery; restore crash then recovery; restore crash on every attempt), the broken copies and which check caught each, in the outbox entry; the confidence gate 14 of 14.
2. **The decision rule (WAITS).** Unblocked when a `mutation-run` record or log carries a restore-build event (`restoreAttempts` set, or a `STOP` with heads). Then, by what it shows: (a) the attempts all crashed with the same head: P1 holds, add a deeper clean (`obj/` as well as `build/`) before the second restore attempt, with a self-test and a break, and keep it only if the next run's record shows no stop; (b) `restoreAttempts` is 1 and the head is not a recognised crash: P2 holds, widen `isCompilerCrash` to that text with a unit test; (c) it recovered on the second attempt with a different head each time: the harness has nothing to fix, only Task 3 remains. Verify command after the change: the same probe block, plus a mutation run of the shard that stopped.
3. **The SDK question (WAITS).** Unblocked when Task 2 reaches (c), or when `verify`'s `Build` crashes again (the 12-01 ruling), or when the owner asks for the A/B. Spec: a `workflow_dispatch` workflow that builds the project N times per SDK (the runner's current 10.0.x and the band that builds locally), counts crashes with `isCompilerCrash`, and commits `outbox/compiler-crash-ab-latest.json` with the coverage line `N builds per arm` (Rule 91). It is an Actions cost: it is run when the owner asks, and the owner is told what it costs first.
4. **Outbox manifest last** (Rule 87.5): commit hashes, the run id that first carries the new fields, the probe output.

## 4. Done condition

Task 1: the self-test and gate artifacts above, and a `mutation-run` log in which a build that needed a retry says so in its own line. This CC-CMD is closed when Task 2 has been applied to a real restore event (or shown unnecessary by one that recovered) and Task 3 has been run or the owner has declined it.

## 5. Not decided here

Whether to spend the runner time on the A/B. At the observed rate (a stop in 2 of the 6 sharded runs from 46686938123 on: 46686938123 and 46988985363 each stopped on their first attempt; 46706026481, 46719447698, 46731198786 and 46747782341 did not; today's stop cost one shard's re-run of 35.3 min), the A/B costs more than the stops it would prevent for some time; that trade is the owner's to call once Task 1 has put numbers behind it.
