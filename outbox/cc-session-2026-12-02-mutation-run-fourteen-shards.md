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

**RESULT: pending (this section is replaced by the run's own numbers in a later docs commit).**
