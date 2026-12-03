# 2026-12-02 — the sharded mutation run over the 685-entry table: fourteen shards, not ten

**Task.** The owner's "run it", about the open item in `outbox/cc-session-2026-12-02-cbb.md` ("the sharded mutation run over the whole table, 685 mutations over ten shards: an Actions cost, run when asked").

**Premise tested before the dispatch (Rule 100).** "Ten shards fit the workflow's 60-minute `timeout-minutes`." One command to refute it: sum the recorded seconds of every mutation (`outbox/mutation-latest.json`, `records[].seconds`, 685 of 685 present) per shard through the repo's own `shardOf` (`ids.filter((_, k) => k % n === i - 1)`, `scripts/mutation-lib.mjs:47`), in table order (`node scripts/mutation-check.mjs --list-ids`).

| shards | heaviest shard (minutes of mutation time) | lightest | against the 60-minute kill |
|---|---|---|---|
| 10 | **54.3** (shard 8; the others 34.4 to 45.1) | 34.4 | 5.7 min, about 9% |
| 14 | **32.9** (shard 8) | 27.2 | 27 min, about 45% |

- Table: 685 ids, the 20 `tonight-cbb-*` ones at positions 665 to 684 (appended, so the first 665 ids keep their shard under any n). Sum of recorded seconds 419 min, mean 36.7 s.
- Calibration against the last runner run (46747782341, ten shards, 665 ids): predicted against the actual `Run this shard` step, **1.01 to 1.02 on all ten shards**; the whole job exceeds that step by 0.2 to 0.6 min (setup and teardown). The match is that close because the record's seconds for those ids are that run's own, so this calibrates the summation and the overhead; it does NOT measure how much a different run's runner speed varies.
- Heaviest shard of the four most recent runs (jobs API): 45.8 min (46706026481), **59.2 min** (46719447698), 50.5 (46731198786), 50.8 (46747782341). One of them came within 0.8 min of the kill, on a smaller table than today's.
- **Not measured:** run-to-run speed on the same ids. The shard artifacts are listed and unexpired, but their download redirects to `productionresultssa*.blob.core.windows.net`, which this sandbox's egress proxy refuses (HTTP 403, twenty connections). The decision below does not depend on it.

**Decision (stated, the owner delegated these).** Fourteen shards. A shard killed at the timeout leaves its ids unrun and `mutation-merge.mjs` refuses the run, which would have cost about seven runner-hours and a re-run of the failed shard. The extra four shards cost about 2 runner-minutes of setup (0.2 to 0.6 min each, measured above); the 420 runner-minutes of mutation time are the same at any shard count, and the wall time falls from about 55 to about 33 minutes.

**Change.** `.github/workflows/mutation-run.yml` only: the matrix `1/10 .. 10/10` becomes `1/14 .. 14/14`, with a comment saying why; the header's "about 40 s a mutation x 205" becomes "about 37 s a mutation x 685 (about 420 runner-minutes)" (205 was the table of 2026-11-27).

**Consumers audited (Rule 39 shape).** `scripts/mutation-merge.mjs`: reads the shard files it is given, writes `shards: shards.length`, requires every id of the table (so the count is free to change). Artifact name `shard-${{ strategy.job-index }}` is unique for indexes 0 to 13; the output file `outbox/mutation-shard-${S%%/*}.json` is unique for 1 to 14; `download-artifact` takes `pattern: shard-*`. `grep -rn "/10'\|shard (\|\.shards" scripts .github docs CLAUDE.md`: no script, gate or document asserts the count ten. `verify.yml`'s comment on line 87 still says "205 mutations ... about 40 s each" (stale, not mine to touch here).

**Artifact for the change (Rule 89, Rule 90), a one-off check that is not committed.** It reads the matrix from the workflow text, runs every listed shard through the repo's `shardOf`/`parseShard` over the real 685 ids, and requires each id to be run exactly once.

- As written: `{"ok":true,"n":14,"listed":14,"ids":685,"covered":685,"missing":0,"dup":0,"why":"every id exactly once"}`.
- Four mutations of the matrix text, each confirmed applied (anchor present once) and each caught: drop `14/14` (48 ids never run); `7/14` typed `7/13` (mixed shard counts: 14,13); `3/14` repeated (4/14 missing, 49 ids never run); drop `1/14` (49 ids never run).

**Done condition (set before the dispatch).** A `mutation-run` run on `main` whose `merge` job succeeds, and whose committed `outbox/mutation-latest.json` has `ok: true`, `shards: 14`, `tally` `{"CAUGHT": 685}`, `missing: []`, `unknown: []`, `notGood: []`, `coverage` "checked 685 of 685 mutations in the table", every record `restoredClean: true`; `node scripts/mutation-record-check.mjs` passing on that record; and every shard job under 60 minutes.

## RESULT (2026-12-03): the done condition holds, on run 46988985363's third attempt (record `241ba18`)

Two defects surfaced on the way. One is fixed (the commit step), one is recorded and not root-caused (a compiler crash).

**Done-condition artifacts, each measured 2026-12-03:**

- `git show 241ba18:outbox/mutation-latest.json`: `generated_at` 2026-12-03T00:15:03Z, `shards` 14, `ok` true, `tally` `{"CAUGHT":685}`, `missing`, `unknown` and `notGood` empty, `coverage` "checked 685 of 685 mutations in the table", 685 records with 685 unique ids, every `restoredClean` true. `node scripts/mutation-record-check.mjs` on it: "checked 685 recorded ids against 685 in the table: 0 problem(s)". `main` carries that file unchanged at `a44db86`, where the confidence gate's `mutation-record` row was green in the 14 of 14 run.
- Every shard job under 60 minutes, from the jobs API of attempts 1 and 2: 21.6 to 38.7 min (shard 10/14 the slowest at 38.7; 9/14 38.2; 14/14 36.6; 2/14, re-run, 35.3). The slowest had 21 minutes of headroom.
- Not read: the shard artifacts themselves (their download host is refused by this sandbox's egress proxy, HTTP 403). The record is what the merge job wrote from them.

**How it got there** (one commit, `0152bca`, three attempts; the attempt table with each commit step's landed record is in `outbox/cc-session-2026-12-03-commit-record-step.md`):

1. Attempt 1 (22:50 to 23:29Z): shard 2/14 stopped at 23:15:21Z with `STOP: after canonical-club-value-is-the-canonical-name the tree is not provably clean`. That entry's mutated build was fine (verdict CAUGHT, on the row it names); its RESTORE rebuild failed (`rebuilt: false, sourceBack: true, digestBack: false`) and the recorded `tail` is F# compiler stack frames (`PhasedDiagnostic.FormatCore`, `FSharpDiagnostic.CreateFromException`): the compiler crash this project has met before (runner SDK 10.0.404; not reproduced locally on 10.0.115). The entry took 27 s, where the eight before it took 38 to 46 s. 13 shards green, 670 of 685 recorded, `ok` false.
2. Attempt 2 (re-run of the failed jobs): shard 2/14 again, 35.3 min, green. Its merge job's commit step then landed a hybrid record (`4963d2e`): fixed in `a44db86`, see the other entry.
3. Attempt 3 (00:14:53 to 00:15:08Z): the merge job alone, after the record was restored to `0152bca`'s content (`3a1b92a`); it landed `241ba18`.

**The compiler crash: what is recorded, and what is not.** Mutated builds retried after a crash and recovered on the second attempt: 3 in the record at `0152bca` (`tonight-editorial-night-owl-hour-moved`, `stopped-fold-not-in-progress`, `feed-state-becomes-optional`) and 4 in the record at `241ba18` (`tonight-lens-key-renamed`, `fieldday-shift-direction` and `live-sources-failed-feed-reads-as-nothing-live` from attempt 1's shards, `venue-us-bank-stadium-row-deleted` from the re-run). All 7 recorded retries succeeded on the second attempt. The restore rebuild goes through the same retry (`build()` in `scripts/mutation-check.mjs`), but its attempts are not recorded, so the stop above cannot be told apart from three crashes in a row, and a restore crash that recovered leaves no trace at all. Shard 6's stop in the second sharded run had the same gap (`outbox/cc-session-2026-12-01-ci-red-since-phase-d.md`: it crashed "twice running"). The root cause is not known and no SDK or project cause is established. No existing CC-CMD covered it (searched `docs/` for the symptom, the function and the error text); `docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md` records the evidence and states the decision rule.

**The premise behind "fourteen", checked against the run.** The prediction summed each id's recorded seconds per shard. Over the 14 shards the sum predicted was 418.5 min and the sum actual 432.3 min (ratio 1.03); per shard the ratio ran from 0.68 (6/14) to 1.31 (9/14), and 7 of the 14 shards ran at least 10.5% over their prediction. With ten shards the heaviest is predicted at 54.3 min, so it is killed at the 60-minute limit at a ratio of about 1.105, which half the shards here exceeded. This is an estimate from the 14 shard ratios, not a measurement of a ten-shard run.
