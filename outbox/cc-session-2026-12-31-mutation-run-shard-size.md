# The mutation run's shard size, 55 to 40, and the last complete record restored

Date: 2026-12-31. HEAD when written: `6d502ea`. One commit: `.github/workflows/mutation-run.yml`, `outbox/mutation-latest.json`, this record.

## Who asked for what

My report of 18:31 UTC listed "Full mutation tables on runners" as not verified, and the owner answered "Yes", then "To all, for
all". I dispatched the run at 18:42:30 UTC. I later reported that shards were being stopped by the workflow's time limit and
asked, among other things: "(3) change the page repo's mutation run to 40 mutations a shard, push that to main, and run the full
table on runners once more?" The owner answered "Yes to all, for all".

## What the first runner run did (run 53019065546, on `3be8d00`)

| | |
|---|---|
| plan | 1,395 mutations, 26 shards of 53 or 54 |
| first shard started | 19:17:39 UTC, 35 minutes after the dispatch (the laboratory's full run, dispatched at the same minute, ended 19:39) |
| shards that finished | 20, in 35 to 60 minutes (35 38 38 39 39 40 40 40 49 49 50 51 51 52 52 53 53 56 56 60) |
| shards stopped by the 60-minute limit | 6: shards 2, 5, 10, 15, 22 and 26, each after 60 minutes 15 seconds |
| merge | `checked 1073 of 1395 mutations in the table`, 322 missing, 0 verdicts other than CAUGHT |
| builds retried after a compiler crash | 10 |
| runner time | 21.7 hours |
| run ended | 21:10:39 UTC, conclusion cancelled |

A shard that the limit stops writes no result file, so all of its mutations count as missing: that is the 322. Nobody cancelled
anything. The one stopped shard whose log I read (shard 2) had printed 53 results, every one CAUGHT, when it was stopped.

The run then committed its partial record (`6d502ea`), as the workflow is built to. With that record,
`node scripts/mutation-record-check.mjs` says `the record is not ok: true` and `322 id(s) in the table are not in the record`, so
the confidence gate's mutation-record row cannot pass and no governed commit can be made here.

## Cause, measured

- The plan step computed `max(14, ceil(count / 55))`: 26 shards at 1,395 entries.
- Seconds between results in the two shard logs read (1 stopped, 1 finished; 2 of 26 shards):

| shard | results | mean | median | min | max |
|---|---|---|---|---|---|
| 2 (stopped at the limit) | 53 | 67 | 67 | 65 | 69 |
| 25 (finished in 59.6 minutes) | 54 lines for 53 mutations | 65 | 66 | 0 | 68 |

- 54 mutations at 67 seconds is 60.3 minutes, before the 1.9 minutes each job spends on setup. The shard size left no room.
- The faster shards (35 to 40 minutes for the same count) were not read. I do not know why they are faster.
- The workflow's own comments described an older table: 37 seconds a mutation at 685 entries, and 20 shards at 1,092.
- Not read: the failed run of 2026-12-08 (48083665837). I cannot say it failed for the same reason.

## The change

- `ceil(count / 55)` becomes `ceil(count / 40)`: 35 shards at 1,395 entries. At 69 seconds, the slowest rate measured, 40 mutations
  take 46 minutes, plus about 2 of setup.
- The two comments now carry today's measurement.
- Not changed: the 60-minute limit, the harness, the table, the merge.
- The plan step, run here with the new number: `mutations=1395 shards=35`, and the list it writes parses as 35 entries, `1/35` to
  `35/35`.

## The record restored

`outbox/mutation-latest.json` is again the file of commit `586e635`, byte for byte (`git show 586e635:outbox/mutation-latest.json`):
generated 2026-12-31T14:47:27Z by a complete run in this container, 2 shards, `checked 1395 of 1395 mutations in the table`,
ok true. With it, `mutation-record-check` reads `checked 1395 recorded ids against 1395 in the table: 0 problem(s)`.

- The gate's row asks whether today's table has been run whole and caught. That local run is the last time it was.
- Since `586e635`, two files changed outside `outbox/` and `docs/`: the archive-brief probe and its workflow
  (`git diff --name-only 586e635 HEAD`). Neither is a mutation target or a suite source.
- The partial runner record is not lost: it is `6d502ea` in the history.
- The next runner run replaces this file either way. A complete run lands a runner record. An incomplete one would land a partial
  record again and turn the gate's row red again.

## An error of mine while doing this

I ran `node scripts/mutation-check.mjs --help` to read the script's options. It has no help flag and took the call as a full run.
It ran for about 100 seconds in this checkout, applied its first mutation (`venue-us-bank-stadium-row-deleted`) to
`src/Venues.fs`, and was building when I stopped it (my own processes, by id). After the stop the file's SHA-256 is the committed
file's (`56363462e187...`), the harness's marker file is gone, and `git status` lists only the two files of this change. The gate
below rebuilds from source.

The stray run did one more thing, which I missed: when it stopped it wrote its own two-entry record over `outbox/mutation-latest.json`,
after I had restored that file, and I staged the result without looking at it. The gate caught it. Its first run on this change
(21:21:04 to 21:30:19 UTC) read 14 of 15, with `mutation-record` red: `1393 id(s) in the table are not in the record`. I restored
the file again and compared it with `586e635`'s byte for byte (`cmp`, no difference) before the second gate run.

## Staged: the proof is the next runner run (Rule 74)

- **What is staged:** that each of the 35 shards finishes inside its 60 minutes and the merge reads 1,395 of 1,395.
- **What blocks it:** the workflow reads its plan from `main`, so this commit must be pushed first.
- **What unblocks it:** one dispatch of `mutation-run` after the push.
- **How to read it:** every `shard` job's conclusion is success and none ran 60 minutes; then
  `node -e 'const r=JSON.parse(require("fs").readFileSync("outbox/mutation-latest.json","utf8")); console.assert(r.ok===true && r.shards===35 && r.coverage==="checked 1395 of 1395 mutations in the table", r.ok, r.shards, r.coverage)'`
  prints nothing.

**Resolved 2026-12-31 by run `53042842974`, below.**

## The proof: run 53042842974 (on `6b4b0d9`)

Dispatched after the push. First job started 21:41:44Z, last ended 23:09:54Z: 88 minutes. 37 of 37 jobs ended in success: the
plan, the 35 shards and the merge.

| what | read |
|---|---|
| slowest shard | 48.3 minutes (shard 7 of 35), 11.7 inside the 60-minute limit |
| median and fastest shard | 37.5 and 27.4 minutes |
| shards over 45 minutes | 5 of 35 |
| shards over 60 minutes | 0 |
| all shards added up | 1,313 runner minutes |
| merged record | `ok` true, 35 shards, 1,395 CAUGHT, 0 missing, 0 unknown, 0 not good |
| coverage line | "checked 1395 of 1395 mutations in the table" |

The run committed the merged record itself as `abec649` (generated 23:09:49Z). On that tree the command above printed nothing
(23:13Z, this container). Times are each job's own start and end as GitHub reports them.

**Not shown:** that the next run stays inside the limit. This is one run, and five shards were within 15 minutes of it.

## Gate

`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, mode full, in this container:

| run | time (UTC) | result |
|---|---|---|
| first | 21:21:04 to 21:30:19 | 14 of 15: `mutation-record` red, from the overwritten record described above |
| second | 21:31:28 to 21:40:58 | 15 of 15 |
| third | 23:13:24 to 23:22:13 | 15 of 15, on `abec649` with the proof section below written and not yet committed |

The commit that changed the shard size (`6b4b0d9`) cites the second run. The commit that adds the proof section cites the third. After it the record file was compared once more with `586e635`'s: no difference.
