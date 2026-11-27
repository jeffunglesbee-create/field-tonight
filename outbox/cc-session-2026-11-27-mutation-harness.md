# Session 2026-11-27: the mutation harness

**Done condition (met):** `outbox/mutation-latest.json`, written by the merge job of run 46082982975 on main `7825ac3`: `ok: true`, tally `{"CAUGHT": 205}`, `checked 205 of 205 mutations in the table`, 10 shards, 0 unclean restores.

**What was built:** `scripts/mutation-lib.mjs` (pure: anchor uniqueness, verdicts, shard split, heal plan, compiler-crash test), `scripts/mutation-check.mjs` (engine: apply, one `dotnet fable` build, suite, restore, rebuild, digest back to baseline; `--only/--ids/--shard/--anchors/--heal/--list-ids/--self-test`), `scripts/mutation-merge.mjs` (refuses a pass unless every id ran and every verdict is good), `scripts/mutations.mjs` (205 entries: 197 from the laboratory, 8 here with a named failing row; one laboratory entry dropped, see `outbox/mutation-port-dropped.txt`), `.github/workflows/mutation-run.yml` (10 shards, merge, commit; trigger `outbox/.trigger-mutation-run`).

**Verdicts, in the order a mutation can stop:** ANCHOR-STALE, DOES-NOT-COMPILE, NOT-IN-BUILD (compiled output identical to the baseline: a stale build, never reported as SURVIVED), SURVIVED, CAUGHT-WRONG-ROW, CAUGHT. Red means a `FAIL` row or a `NO TEETH` row.

**How it got to 205 (three sharded runs, each read, not assumed):**
1. Run 46079178645: 186 CAUGHT of 195 run, not a pass. Causes: 7 CRASHED = `NO TEETH` rows my parser did not count as red (fixed, with a self-test case); 1 DOES-NOT-COMPILE and 1 not-restored-clean = Fable compiler crash signature (retry added); 1 SURVIVED (`flow-kickoff-needs-two-days`: `Desk.amnestyZoneAfterKickoff` has no caller here and no row; a row was added); 10 ids never ran because a shard stopped on the unclean restore.
2. Run 46081803697: 204 CAUGHT of 205, all 205 ran. One CRASHED (`stats-soccer-comeback-line-ungated`) after a retried build; the same mutation run locally is caught by a FAIL row and a NO TEETH row. Cause on the runner NOT established. Changed: a build retried after a compiler crash now starts from an empty output directory; a CRASHED record keeps the suite's output tail.
3. Run 46082982975: 205 CAUGHT. Two builds were retried (`stats-comeback-gate-drops-baseball`, `live-halftime-flag-reads-anything`) and recovered.

**Rule 90 on the engine itself:** four deliberate breaks of `mutation-lib.mjs` (digest check removed, applyOnce's uniqueness check loosened, CRASHED collapsed into SURVIVED, `broken` row not excluded) each turned `--self-test` red; later two more (NO TEETH not counted, crash signature never matching), both red. Then restored.

**Findings in the laboratory's suite (not filed there; reproduced here):** `markFor` direction, `marginOf` sign (via `comebackText`), `tryColours` order, and the amnesty function above each passed every ported row until a row was written here. Not verified: that the laboratory's own run misses them.

**Not verified:** that the empty-directory retry is what fixed run 2's CRASHED (it did not recur; two retries in run 3 recovered, which is consistent but not proof). The root cause of the Fable crash. Nothing here covers the 2,276-entry laboratory table beyond the 198 that target the F# suite.

**Residual cost:** about 40 s a mutation, 205 mutations, 10 runners (about 25 min wall). Run on request, not on every push.
