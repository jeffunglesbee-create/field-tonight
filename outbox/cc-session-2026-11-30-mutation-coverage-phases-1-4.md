# Session 2026-11-30: mutation coverage for the Phase 1-4 primitives (handoff follow-up 2)

**Task.** The owner's "go" on follow-up 2 of `outbox/cc-session-2026-11-30-handoff-verification.md`: put `FieldDay`, `Epoch`, `Freshness`, the reading lattice in `LiveScore` and `CanonicalFeed` under the mutation table, kill every survivor with a suite row or record it as an equivalent, and lock the result into the gate with the sharded run (`mutation-run.yml`). Two commits, as `59cec02` (rows) and `ca1bd8c` (table) were earlier today: **`af14e36`** added 34 suite rows; **this commit** adds 195 table entries, one more row, extra cases in four existing rows, the equivalents' proofs, and the trigger for the sharded run.

**Done condition (an artifact, read in section 8).** `node scripts/mutation-record-check.mjs` against the committed `outbox/mutation-latest.json` prints `0 problem(s)` with `checked 496 of 496`, `ok: true`, every verdict CAUGHT; and `outbox/confidence-latest.json` from `gate-run.yml` is 14 of 14 at a HEAD that holds this table.

## 1. What the table covered before (probe, 2026-11-30, `scripts/mutations.mjs` at 04aabc0)

```
node --input-type=module -e "import {MUTATIONS} from './scripts/mutations.mjs'; count entries by m.file"
table size 301    src/FieldDay.fs 0    src/Epoch.fs 0    src/Freshness.fs 0    src/CanonicalFeed.fs 0    src/LiveScore.fs 44
```

The 44 `LiveScore.fs` entries are all anchored at or before line 232 (each entry's `find` located with `indexOf`); the lattice (`readingRank`, `mergeReadingWith`, `mergeReading`, `mergeStampedReading`) starts at line 237 of a 300-line file. So four modules and the lattice had no entry at all.

**Who calls what** (grep over `src/*.fs` outside `Suite.fs`, same day). Called by the page: `FieldDay.at/today/ofIso/shift` (`Program.fs`, `Desk.fs` wrappers); `Epoch.commit` (`Program.fs`, `DrawView.fs`), `Epoch.onDispose` (`Program.fs`), `Epoch.fetchText` (`Program.fs`, `DrawView.fs`, `Schedule.fs`), `Epoch.fetchConditional` (`Program.fs:408`), `Epoch.signal` (`WeatherView.fs:303`); `Freshness.stamp` (`Program.fs`) and `sourceTimeFromHeaders` (`Epoch.fs`); `LiveScore.mergeStampedReading` (`Scoreboard.fs:1156`). **No caller outside the suite:** `EpochGuard` and its four functions, `Freshness.evaluate/ageAt/effectiveTime/map/touch/formatNote`, and all of `CanonicalFeed.fs` (it is in `Tonight.fsproj:42`, nothing opens it; wiring it into the decoders is handoff follow-up 1 and is not part of this change). The rows and entries pin those as specified behaviour; they do not show the page uses them.

## 2. What was added

**Rows.** `af14e36`: a group `resiliencePinned ()` of 34 rows (606 -> 640). This commit: one more row, `FieldDay.ofIso reads the year, the month and the day from the right places...` (leap days, month ends, two-digit fields; 641), and extra cases in four rows of `af14e36`: `FieldDay.at` (a one-digit month and day), `mergeReading` (two readings of the same phase), `toLiveReading` (the no-score fallback of every phase, and a half-missing score), `joinCard` (the same-team fallback needs both clubs, and keeps home as home). Every row is a `Verify.check` with a counterexample that must fail.

**Entries.** 195, table 301 -> 496, each breaking one stated claim, each with `caughtBy` (a failing row's name must contain it, so a row going red for another reason is not a catch) and `origin: 'field-tonight'`. Anchors: `node scripts/mutation-check.mjs --anchors` prints `checked 496 of 496 anchors: 0 not exactly once` on the tree this commit is made on (7f274ff plus this change).

How they were found: 133 from reading each module against its rows; 31 from a second reading for what the first list missed (the `Freshness.map/touch/formatNote` family, `feedSourceName`, `canonicalClubValue`, the padding and the unit of `FieldDay.at`, the direction and the missing-source-time clauses of the stamped merge, same-phase merges); and 31 from a line-by-line pass over the five files (every code line of `FieldDay.fs`, `Epoch.fs`, `Freshness.fs`, `CanonicalFeed.fs` and the lattice region of `LiveScore.fs`, checked against the span of every entry's anchor), which listed the branches no entry touched: the no-score fallback of every `toLiveReading` phase, the finished/postponed/cancelled words of the BSD feeds, the three steps of `canonicalClub`, `joinCard`'s id test and same-team clause, the flags of `Epoch.create` and `onDispose`, `LiveNow`'s rank, where each number of `ofIso` is read from. Each got its entry, and a row or case where none existed, before it was run.

## 3. What the local run said (the real engine, this sandbox, .NET SDK 10.0.115 installed for the session; 4 workers on 4 cores)

Four runs, each against the suite as it stood, which only ever gained rows and cases:

| run | suite | entries | verdicts |
|---|---|---|---|
| A | 28 new rows | 133 | 133 CAUGHT |
| B | 34 new rows | 31, plus 8 equivalence probes | 31 CAUGHT; the 8 probes SURVIVED, as predicted |
| C | 34 rows, cases extended | 28, plus 2 probes | 25 CAUGHT; 3 CRASHED (below); the 2 probes SURVIVED |
| D | 35 rows (this commit) | 6, plus 1 probe | 6 CAUGHT; the probe SURVIVED |

| module | entries | CAUGHT | caught only by rows added here | caught by an older row too |
|---|---|---|---|---|
| `FieldDay` | 22 | 22 | 8 | 14 |
| `Epoch` | 21 | 21 | 18 | 3 |
| `Freshness` | 27 | 27 | 24 | 3 |
| reading lattice | 28 | 28 | 19 | 9 |
| `CanonicalFeed` | 97 | 97 | 88 | 9 |
| **all** | **195** | **195** | **157** | **38** |

**157 of 195 claims were not pinned by any row before.** That is the number the new rows exist for: for each of those, the older suite stayed green with the defect in place. The 38 others were already caught by an older row (older rows on `FieldDay.at`, the amnesty zone and kickoff state catch most `FieldDay` breaks; the older `EpochGuard`, `Freshness.evaluate` and `LiveScore.mergeReading` rows catch their own); the entries lock those rows in. "Older row" is read from the engine's record: a mutation's first five red rows are kept, and a row not among the new ones is an older row; for no entry were more than five red with all five new, so no verdict is a guess. All 35 new rows were seen red under at least one mutation (`rowcoverage`: 35 of 35), so none passes only because its counterexample says so.

**No entry survived on its first run, and that is not luck.** Each candidate was written beside the row meant to catch it, and the line-by-line pass added rows and cases before its entries were run. What the runs did find that the rows did not anticipate: three entries that CRASHED instead of being caught (next section).

Time: 74 s a mutation on average locally (4 builds at once on 4 cores). On the runner the last full run spent 9,210 shard-seconds on 301 entries, about 31 s each with each shard's setup included.

## 4. The three that crashed

`fieldday-ofiso-reads-the-year`, `-month` and `-day` shifted the `Substring` offset that reads each number out of `YYYY-MM-DD`. A misread of a whole field makes `ofIso` refuse every date, and `Suite.fs` unwraps three dates with `Option.get` (lines 696, 697 and 4445), so the suite died at construction with `Option has no value` before any row printed: verdict CRASHED, "a crash with no failing row is not a catch". The gate's `suite` row does go red on that, so the defect is detected, but not by a named row. Not changed: those three `Option.get` sites are older rows and this change does not rewrite them (recorded in `outbox/mutation-port-dropped.txt`). Replaced by `fieldday-ofiso-year-is-four-digits`, `-month-is-two-digits` and `-day-is-two-digits`, which misread by one character, plus the new row that takes `2028-02-29`, `2027-02-29`, `2026-13-01` and ten more: all three CAUGHT.

## 5. Equivalents, and what is not covered (Rule 91: denominators)

**11 equivalence probes were run and all 11 SURVIVED** (the suite stays green with the break in place). They are not in the table; each is in `outbox/mutation-port-dropped.txt` with its proof: the `ofIso` month/day range test and the year and day parts of its calendar check are redundant given the month check; its null guard differs only for a null string, which no caller can pass (every caller read: `Desk.queryParamFrom` returns `Some` only for a non-empty substring, `payload.Date` is defaulted to `""`, the picker value is a DOM string); the two `shift` fallbacks are unreachable by construction; `Epoch.create`'s counter feeds a field nothing reads; the blank-Date guard and the zero-Age boundary of `sourceTimeFromHeaders`; the `inter miami -> inter miami` alias. **One is not an equivalent but a gap:** `eq-epoch-signal-has-a-timeout`, because removing `AbortSignal.timeout` changes what happens after `timeoutMs` and every `Verify.check` predicate is synchronous.

**Public functions with at least one entry: 37 of 39.** `FieldDay` 6 of 6, `Freshness` 8 of 8, the lattice 4 of 4, `CanonicalFeed` 9 of 9, `Epoch` 10 of 12. The two without: `Epoch.fetchText` and `Epoch.fetchConditional`, which need a `Response`; with their private helper `tryHeader` they are exercised, if at all, only by the page in a browser (`render-check.mjs`), not by the suite or the table. Also uncovered: the timeout half of `Epoch.signal` (above). Lines no entry touches are declarations, match headers and the browser-bound code; the second line-by-line pass listed them and none is a branch of behaviour.

## 6. Governance, stated plainly

**Below the bar by design, for this commit.** `confidence.mjs` is a conjunction and its `mutation-record` row compares `outbox/mutation-latest.json` with the table, so a commit that adds table ids is red on that row until the sharded run records them. Two commits earlier today did the same (`ca1bd8c`, `4226a46`) and said so. Before this commit every other row passed (13 of 14; see section 7). The owner's standing "do not commit unless confidence >= 95" is therefore NOT met at the moment of this commit; the run that closes it is the one this commit triggers, and the commit that records it is read in section 8.

**Actions cost.** The billing endpoint is not reachable from this session (HTTP 403, repository-scoped endpoints only), so the figure the 2026-11-30 spatial-desk CC-CMD asks each phase to record cannot be read here. Measured instead: the last full sharded run (run 46467936583, 301 entries) took 20 min wall and 9,210 shard-seconds (153 runner-minutes); this table is 496 entries, so about 250 runner-minutes (an estimate, not a reading). That CC-CMD's section 3j records that the four Phase E standings decoders from `c277cf5` have no entries "deliberately deferred to save Actions budget"; that session's own end-of-phase run will cover this table again. This run is the one the owner asked for in "go", and the table cannot be locked into the gate without it.

**BUILD-ON-A.** The only CC-CMD in `docs/` is `CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` (READY, nothing built). Its rulings bind phases A-E; none bars adding entries for modules those phases do not touch, and its cadence ruling (one run per phase, not per commit) is kept: this change triggers one run. I did not add the Phase E decoders' entries (3j): that is that phase's done condition, assigned there.

**One premise refuted.** `CLAUDE.md` says the sandbox cannot run the browser row. In this container it ran: `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs` passed `page-in-a-browser` in 34 s on the rows commit and 25 s on this one (the script adds `--no-sandbox` on that branch). Tried afterwards, same day, `scripts/render-check.mjs` alone against the built page: the default launch FAILS (`browserType.launch: Executable doesn't exist at /opt/pw-browsers/chromium_headless_shell-1255/...`: the repo's Playwright wants revision 1255, the container ships 1243); `PW_USE_SYSTEM_CHROMIUM=1` passes (64/64 checks); `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium` passes (64/64). With `GATE_NO_BROWSER=1` the gate prints `confidence 93% (13 of 14 rows) - NOT A PASS (rows not run)`. `CLAUDE.md`'s sentence was corrected to say exactly that.

## 7. Verified, and not verified

**Verified here (this tree: 7f274ff plus this change):** `dotnet fable` compiles; the suite prints `657/657 checks held` (641 here plus 16 rows another session added in `c277cf5`); anchors 496 of 496; the engine's, the merge's and the record check's self-tests pass; `node scripts/mutation-record-check.mjs` reports exactly the 195 new ids missing from the record and nothing else. Gate on the staged change, full, browser row included: `confidence 93% (13 of 14 rows) - FAIL ... failed: mutation-record`; the other 13 PASS (build 22 s, no-warnings 14 s, suite 2 s, fs0025 10 s, fieldday 12 s, page-in-a-browser 25 s). The same gate on the rows commit `af14e36`: `confidence 100% (14 of 14 rows) - PASS`.

**Not verified:**
- (Closed in section 8.) That all 195 entries are CAUGHT against the suite as committed: each was CAUGHT against the suite current when it ran, and the suite only gained rows and cases since, but a case that made a predicate throw would turn a catch into a CRASH. The sharded run on the committed tree was the proof.
- The 11 probes' "equivalent" verdicts are measurements (the suite cannot tell) plus a proof in prose; the prose is mine and unreviewed.
- Anything about the page: no source under `src/` other than `Suite.fs` changed.

## 8. Result (added after the run)

**The sharded run (done condition, part 1).** `mutation-run.yml`, run **46505815693** on `65ac2f8` (started by the trigger file in that commit), 20:24:44Z to 20:59:10Z: 34 min wall, 10 shards of 1,336 to 2,050 s each, 16,807 shard-seconds (280 runner-minutes; the estimate in section 6 was 250), merge 10 s. Its merge job committed `outbox/mutation-latest.json` as `d67bffd`: `ok: true`, `shards: 10`, tally `{"CAUGHT":496}`, `missing 0`, `unknown 0`, `notGood 0`, `checked 496 of 496 mutations in the table`, and every record `restoredClean`. Read after pulling it:

```
node scripts/mutation-record-check.mjs
mutation record: checked 496 recorded ids against 496 in the table: 0 problem(s)
```

So the open item of section 7 closes: all 195 entries are CAUGHT on the runner against the suite as committed, and the 301 older ones still are. Nothing that the local runs missed turned up; no entry changed.

**The gate (done condition, part 2).** `gate-run.yml`, run **46511951450** (workflow_dispatch on `d67bffd`, 75 s), recorded as `4266039`: `outbox/confidence-latest.json` reads `mode: full`, `sha: d67bffd`, `dirty: false`, `total: 14`, `passed: 14`, `failed: []`, `notApplicable: []`, `percent: 100`, `pass: true`; `mutation-record` and `page-in-a-browser` both `pass`. The row that was red at `65ac2f8` is green at the commit that holds its cure.

**CI on the commits.** `verify` succeeded on `af14e36` (run 46496120748) and on `65ac2f8` (run 46505815805). Window in which `mutation-record` was red on `main`: from the push of `65ac2f8` (20:24Z) to the push of `d67bffd` (20:59Z), 35 minutes.

**What is left, named, none of it blocked by this change.**
- The two uncovered public functions and the timeout half of `Epoch.signal` (section 5): they would need a test with a controllable `fetch` (none exists); nothing in the suite or the table can see them.
- The three `Option.get` sites in `Suite.fs` (section 4) make a total break of `ofIso` crash the suite instead of turning a named row red. Making them total is a change to older rows.
- The four Phase E decoders from `c277cf5` still have no entries (that phase's done condition, spatial-desk CC-CMD 3j).
- Handoff follow-up 1 (wire `CanonicalFeed` into the decoders) and 3 (counts in `CLAUDE.md`) were not asked for and are not done; `CLAUDE.md`'s sentence that the sandbox cannot run the browser row is, for this container, not true (section 6).
