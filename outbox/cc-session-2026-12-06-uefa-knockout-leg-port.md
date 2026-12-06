# Session Record: the knockout leg line is ported to field-tonight (`uefa-knockout-leg-v1` BUILD)

- Date: 2026-12-06
- Repo: `field-tonight`
- Scope: `src/Forecast.fs`, `src/CardForecast.fs` (both copied byte for byte from the laboratory's `096efeea`; both were identical to the laboratory's pre-change files, checked with `git show 12daa432:src/<file> | diff`), `src/Suite.fs` (the laboratory's diff applied with `git apply`), `scripts/mutations.mjs` (13 entries appended), this entry.
- Authority: the owner's brief "Next UEFA Item: Pre-Registered Knockout Leg Line", branch "If Verdict is BUILD" (port to `field-tonight`, `confidence.mjs --record` at 14 of 14). The verdict, the rule, the F# design and its limits are the laboratory's: `docs/CC-CMD-2026-11-27-uefa-forecast-on-tonights-cards.md` ("Built 2026-12-06 (late)") and `outbox/cc-session-2026-12-06-uefa-knockout-leg-build.md` there. Not repeated here beyond what this repo adds.
- No ESPN request was made, no ESPN-reading workflow was dispatched by this session, and no Drive upload was dispatched.

## What this repo adds

| item | fact |
|---|---|
| what the page does | a UEFA card whose two clubs are both on the finished league-phase count (8 Champions League and Europa League, 6 Conference League) now carries `model uefa-table-v1 — A x% · draw y% · B z% · 90 min, this leg only` where it carried `no forecast: knockout tie`; `data-forecast` is `model`, `data-method` begins `uefa-table-v1: knockout leg` |
| what the page still refuses | a note that names the final; a table past the count; one club on the count and the other short of it; a knockout note on a table still mid-league-phase |
| `Program.fs`, `Scoreboard.fs`, the render check | untouched. No consumer of the `knockout-tie` word exists outside `Suite.fs` (grepped in `scripts/`, `site/`, `src/`, `test/`) |
| not true on the live page yet | a knockout card has never been on this page: the 2026-27 competitions are in their league phase (the committed Champions League schedule fixture, `test/fixtures/schedule-uefa.champions.json`, runs 2026-09-08 to 2027-01-27 and holds 144 league-phase fixtures) |

## What was verified, with the command and the result (2026-12-06, this container)

| claim | command | result |
|---|---|---|
| it compiles with no warning or error code | `npm run build > log; grep -ciE "warning (FS\|NU)[0-9]+\|error FS" log` | exit 0, 25.5 s compile, 0 matches (the only compiler line is an XML-comment info, `FSHARP 3520`, in `src/Fixtures.fs`, not mine) |
| the F# suite holds | `node build/VerifyMain.js` | `1268/1268 checks held`, exit 0; the 12 UEFA knockout rows are in it by name |
| pull-only | `node scripts/check-forecast-pull-only.mjs` | `6/6 claims held (scanned 74 src/*.fs, 6 pure)` |
| the 13 new mutations are caught | `node scripts/mutation-check.mjs --ids <13 ids>` | 13 of 13 CAUGHT, 12 min 22 s; the failing rows of each are in the run's record and each `caughtBy` below was chosen from them, then asserted to be among them |
| every anchor in the table is exactly once | `node scripts/mutation-check.mjs --anchors` | `checked 1119 of 1119 anchors: 0 not exactly once` |
| the browser row | `PW_USE_SYSTEM_CHROMIUM=1 node scripts/confidence.mjs` | `page-in-a-browser` PASS (271 s) |
| the gate, before the record is rewritten | the same command, the whole gate | **13 of 14 rows, 93%, FAIL: `mutation-record`**, and only it: "checked 1106 recorded ids against 1119 in the table: 13 id(s) in the table are not in the record". Run on a dirty tree (the change uncommitted), HEAD `8c59e13` |

## The one row that was not green, and what closes it

`mutation-record` compares the latest merged run (`outbox/mutation-latest.json`, 1106 ids) with the table (1119 ids). A table that gained 13 ids cannot pass it until a run covers them: that is the row doing its job, not a defect. `mutation-run.yml` is the only writer of that record (it lands it byte for byte through `commit-mutation-record.sh`, on the branch it ran on), about 37 s a mutation on a runner, both repositories public so it costs no billed minutes. The run is dispatched on the session branch `ccr-7fa7ff1c-jy4p5q` and not on `main`, so that `main` receives the source and its record in one push, at 14 of 14; the commit on the session branch carries the 13 of 14 and says so. The `confidence.mjs --record` result, the run id and the push to `main` are in the closing section below once they exist.

## Not verified

1. A UEFA knockout card has not been on the deployed page, so the exact-count rule has never met a real knockout-phase table; the follow-up is the laboratory's `trig_01KGEt634UJKKMvopgozjBma` (2027-02-18, asks the owner's word before any ESPN-reading probe).
2. Finals: refused only through a note; see `docs/CC-CMD-2026-12-06-uefa-final-handle.md` in the laboratory.
3. The deployed page after this commit: the deploy workflow's own run and its `version.txt` check are the proof, and are not claimed here.

## HEAD progression

`8c59e13` (origin/main and the session branch on arrival) -> the commit this entry is in (session branch, 13 of 14) -> the record commit by `mutation-run.yml` -> the commit on `main` that carries both and the `confidence.mjs --record` result.

## Closing, 2026-12-06 (after the covering mutation-run)

What happened between the 13 of 14 above and 14 of 14, in order, with the id or commit of each step:

| step | result |
|---|---|
| `mutation-run` 47600276194 on `b614b8f` | not clean, and not because of the 13 new ids: shard 13/21 `forecast-standings-long-name-read` CRASHED on both attempts (a predicate raised, `Verify.run` had no catch); shards 14/21 and 20/21 stopped on a restore-build compiler crash after one attempt, and passed on re-run. Merged record `ok: false`, `{"CAUGHT":1118,"CRASHED":1}`. Reproduced at `8c59e13` (the commit before this port): pre-existing |
| cause of the CRASHED id | bisected by worktree runs of that one mutation: CAUGHT (20 rows) at `1772a5e^`, CRASHED at `1772a5e`, `9145d5f` and `8c59e13`. The committed record (generated `2026-12-05T03:24:11Z`) said CAUGHT on 8 rows: it described a tree that is not the one it sat in |
| the fix, laboratory first | `7acecb69` on laboratory `main`: `Verify.run` catches a raising predicate as `Threw`; laboratory `verify` run 47612010149 **success** |
| the port | `cda4592` (session branch): `Verify.fs`, four `VerifyMain` rows, `failingRows` reads `THREW`, five mutations. `forecast-standings-long-name-read` CAUGHT on 30 rows |
| the restore-crash retry | `de90985`: `isCompilerCrash` also matches the compiler's own stack frame (the two stops above) |
| `mutation-run` 47612740891 on `de90985` | **success**, 23 of 23 jobs. Merged record `570395d`: `ok: true`, `{"CAUGHT":1124}`, `checked 1124 of 1124 mutations in the table`, 0 missing, 0 unknown, 0 not good, 0 trees not restored clean. 20 mutated builds and 18 restore builds were retried after a compiler crash; every one recovered on attempt 2 (the maximum attempts seen in 1124 records is 2) |
| the gate | `PW_USE_SYSTEM_CHROMIUM=1 node scripts/confidence.mjs --record` at HEAD `570395d`, tree clean: **14 of 14 rows, 100%, PASS** (6 min 4 s; `page-in-a-browser` PASS 276 s); `outbox/confidence-latest.json` rewritten |

The 13 UEFA mutations are among the 1124 CAUGHT. Under `src/`, the commits after `b614b8f` change only `Verify.fs` and `VerifyMain.fs` (`git diff b614b8f HEAD --stat -- src`), and `grep -ln "Verify\." src/*.fs` names only `Suite.fs` and `VerifyMain.fs` as users of `Verify`: the page's code is untouched. The rest is the mutation engine, the table and documents.

The record of 2026-12-05 that said `1106 of 1106 CAUGHT` (cited in `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`) was true of the ids it covered on the tree it was generated from, and false of `9145d5f`, which it was committed with. That document's line is dated and is left as written.

### Not verified here

1. **The deployed page after the push to `main`.** `deploy.yml` follows `verify.yml`; its own run and the `version.txt` check are the proof, read after the push and cited in the next entry, not claimed here.
2. **That a compiler crash with only a stack frame (no "internal error" line) now recovers in place.** The run above retried 38 builds, all of which recovered on attempt 2, but which of those carried no "internal error" line is not recorded (`failureHead` now picks the first line that matches the widened pattern, which can be the frame line ahead of the message). Rule (a) of `docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md` is not needed on this evidence.

## HEAD progression (final)

`8c59e13` -> `b614b8f` (port, 13 of 14) -> `c9eb3ea`, `c0816d9` (record commits, `ok: false`) -> `cda4592` (`Verify.run` port) -> `de90985` (restore-crash retry) -> `570395d` (record commit, `ok: true`) -> the commit that carries this closing section and `confidence-latest.json`, which is what `main` receives.
