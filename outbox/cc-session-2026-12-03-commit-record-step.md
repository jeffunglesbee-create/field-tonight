# 2026-12-03 — mutation-run's commit step landed a hybrid record; it now lands this run's file byte for byte

**Result.** `.github/workflows/mutation-run.yml`'s "Commit the result" step no longer runs `git pull --rebase`. It calls `scripts/commit-mutation-record.sh`, which saves the run's record, resets the tree to the branch tip, copies the record back, commits, pushes (retried when the tip moved) and fails unless the branch's copy equals the saved file byte for byte. `scripts/proof-commit-record.mjs` is the proof: the old step reproduced, the script on eight scenarios, eight broken copies each caught. It runs in `verify.yml` and in the gate's `harness-self-tests` row. The step has not yet run in a real mutation-run merge job (STAGED, below).

## The defect, measured

The run was `mutation-run` 46988985363 (fourteen shards; the table is 685 ids), and all three of its attempts ran on the same commit, `0152bca` (a re-run keeps the SHA). From the Actions API (`/runs/46988985363/attempts/N`):

| attempt | window (UTC) | what ran | outcome | what its "Commit the result" step landed |
|---|---|---|---|---|
| 1 | 2026-12-02 22:50:35 to 23:29:41 | all 14 shards | shard 2/14 failed after 24.8 min (a compiler crash, see the fourteen-shards entry); merge job red | `4959293`, a red record (ok false, 15 missing) |
| 2 | 23:31:47 to 00:07:22 | `rerun-failed-jobs`: shard 2/14 again (35.3 min), the other 13 shards' artifacts kept | success | **`4963d2e`, the hybrid** (`generated_at` 00:07:17Z) |
| 3 | 2026-12-03 00:14:53 to 00:15:08 | the merge job alone, after the branch was repaired | success | `241ba18`, the valid record (`generated_at` 00:15:03Z) |

When attempt 2's commit step ran, the branch's copy of the record (attempt 1's red record) had changed after that SHA. Each commit's record, read with `git show <sha>:outbox/mutation-latest.json`:

| commit | what it is | shards | ok | tally | missing | coverage line | records | unique ids |
|---|---|---|---|---|---|---|---|---|
| `0152bca` | my local merge of the first four-shard run | 4 | true | 685 CAUGHT | 0 | checked 685 of 685 | 685 | 685 |
| `4959293` | attempt 1's red record | 14 | **false** | 670 CAUGHT | 15 | checked 670 of 685 | 670 | 670 |
| `4963d2e` | **attempt 2's merge step: the hybrid** | 14 | **true** | **670** CAUGHT | **15** | **checked 670 of 685** | **688** | **671** |
| `3a1b92a` | repair: the file restored to `0152bca`'s content | 4 | true | 685 CAUGHT | 0 | checked 685 of 685 | 685 | 685 |
| `241ba18` | attempt 3: the merge job re-run alone, on the repaired branch | 14 | true | 685 CAUGHT | 0 | checked 685 of 685 | 685 | 685 |

`4963d2e` is a file no run wrote: `ok: true` over a header of 670 and 15 missing, with 688 records of which 17 ids are duplicates. The merge step had printed `ok true` over 685 of 685. Nothing failed.

**Mechanism.** Read from attempt 2's merge job log: the step committed (`[main b052680]`), ran `git pull --rebase -X theirs --autostash`, which printed `Successfully rebased and updated refs/heads/main.` with no `CONFLICT` line, pushed, and its closing check passed. Two holes, both left by the 2026-12-01 fix (`outbox/cc-session-2026-12-01-ci-red-since-phase-d.md`, which added `-X theirs`, `git rebase --abort` and the closing diff):

1. `-X theirs` decides CONFLICTS only. A generated JSON file is merged line by line, and when the branch's copy and the run's copy changed different lines there is no conflict, so git mixes the two files.
2. The closing check `git diff --quiet origin/<branch> -- outbox/mutation-latest.json` runs after the push. The working-tree file is then the file that was pushed, so it compares the file with itself and cannot fail. (A check that re-derives its subject verifies the copy: Rule 100.)

It only shows when the branch's record changed after the run's checkout, which is what a re-run of failed jobs does.

## The change

| file | change |
|---|---|
| `scripts/commit-mutation-record.sh` (new) | Exits 0 with "nothing to land" when the merge step wrote no new record (so a step that died before writing cannot put the checkout's stale copy over a newer record). Otherwise: copies the record aside, then up to three times: `git fetch`, `git reset --hard origin/<branch>`, `git rm --ignore-unmatch outbox/.trigger-mutation-run`, copy the record back, commit, push. Finally compares `origin/<branch>:<record>` with the saved copy and exits 1 on any difference. |
| `.github/workflows/mutation-run.yml` | The step is `bash scripts/commit-mutation-record.sh "${GITHUB_REF_NAME}"` and a comment. `if: always()` is unchanged (a red run still records itself). |
| `scripts/proof-commit-record.mjs` (new) | The proof, below. |
| `.github/workflows/verify.yml` | New step "The mutation record's commit step (proof)", about 12 s. |
| `scripts/confidence.mjs` | The `harness-self-tests` row also runs the proof. |

## Proof (Rule 89, 90, 91)

`node scripts/proof-commit-record.mjs`, 2026-12-03, git 2.43.0:

- **Control, 1 of 1.** The old step, copied literally from `0152bca`, run on the re-run scenario, exits 0 and leaves a branch that does not hold the run's record: `ok true, header "checked 17 of 24 mutations in the table", 24 records`. This is the class of the incident, not its exact shape (the fixture has 24 ids, not 685, and its mix comes out without duplicates). A control that could not fail proves nothing, so it was checked once with the old step swapped for the new script: `FAIL control: ...` and exit 1 (a one-off in the scratchpad, not committed).
- **Scenarios, 8 of 8 hold on the script**, each in a depth-1 clone made the way `actions/checkout` makes one (an empty repo, one commit fetched at `--depth=1`, the origin having moved on since), each asserting the bytes on the branch and never the script's own say-so: a re-run over an earlier attempt's record; a normal run (one commit, the right message); an unrelated commit on the branch (it survives); the first push rejected (retried: a pre-receive hook counts the attempts); nothing new written, with a newer record on the branch (not overwritten); the branch already holding the record (no empty commit); the trigger file still on the branch (removed); every push rejected (exit 1 and a `FAIL` line, the branch unchanged).
- **Script mutants, 6 of 6 caught**, each by the scenario that guards its property, each anchor required to occur exactly once: no reset to the tip (red: rerun, moved-tip, race); the record never copied back (red: rerun, normal, moved-tip, race, trigger); the closing comparison cannot fail (red: fails-loud); the trigger file not removed (red: trigger); the stale-checkout guard removed (red: nothing-new); a rejected push not retried (red: race).
- **Wiring, 1 of 1 workflow, 2 of 2 mutants caught.** The proof reads `mutation-run.yml` and requires exactly one call of the script and no `git pull`; with the call removed (`0 calls, 0 pulls`) or the inline pull put back (`1 call, 1 pull`) it is red. Run before the workflow was edited, the same check was red on its own: `0 call(s) of the script, 1 git pull(s)`.

- **Isolation.** Every `GIT_*` variable of the caller is dropped before the scratch repos run. Measured first: with `GIT_INDEX_FILE` pointing at a throwaway path, the unscrubbed proof wrote into that file and crashed, which from a git hook or alias would have been the caller's real index. After the scrub the same run (`GIT_INDEX_FILE` and `GIT_DIR` set to nothing real) passes and writes nothing there. No hook runs the proof today (`.githooks/pre-commit` runs only `staged-outbox-check.mjs --staged`).

Coverage line the proof prints (Rule 91): `git version 2.43.0; control 1 of 1; 8 of 8 scenarios ... ; 6 of 6 script mutants caught ...; wiring 1 of 1 workflow, 2 of 2 wiring mutants caught. NOT covered: any other git version, the runner's token and credential helper (the old step's, unchanged), a protected branch, two runs landing in the same instant beyond the one forced retry.`

## STAGED (Rule 74): the step in a real mutation-run merge job

- **Staged:** the step's first execution on a runner, against the real origin with `GITHUB_TOKEN`.
- **Blocked by:** a mutation run is about 420 runner-minutes and is dispatched only when the owner asks. The proof runs the same script on a runner in `verify.yml`, against a local origin in a depth-1 clone; what it cannot reach is the token, which the old step used the same way.
- **Unblocked when:** the next `mutation-run` finishes.
- **Verify (all must hold):** the merge job's "Commit the result" step prints `landed: outbox/mutation-latest.json on main is byte-identical to this run's record` (the step exits non-zero when not); `node scripts/mutation-record-check.mjs` passes on `main`'s record; `git show origin/main:outbox/mutation-latest.json | node -e 'const j=JSON.parse(require("fs").readFileSync(0,"utf8")); const ids=j.records.map(r=>r.id); console.assert(j.ok&&new Set(ids).size===ids.length&&j.coverage.startsWith("checked "+ids.length+" of "+ids.length))'` prints nothing. A run that does not land its record now fails loudly instead of landing a hybrid.

## Not part of this change

The compiler crash that stopped attempt 1 (an F# compiler internal error during a restore rebuild on the runner's SDK, not reproduced locally) is recorded in `outbox/cc-session-2026-12-02-mutation-run-fourteen-shards.md`.

**RESULT:** `a44db86`: `verify` #47003640953 success (push, 00:29:06Z to 00:32:11Z, which includes the step "The mutation record's commit step (proof)" on the runner's git 2.56.1), then `deploy` #47004082448 success (workflow_run, 00:32:14Z to 00:33:12Z). Both read from the Actions API on 2026-12-03. The new step has not yet run in a real merge job: that is the STAGED item above.
