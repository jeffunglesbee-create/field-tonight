# 2026-12-10: a gate row that names files another session changed on origin/main

**Owner, 2026-12-10:** asked "these sessions are overlapping and merging what differentiates this one?"; I answered that nothing structural separates the sessions except identity and scope (every session pushes straight to `main`, no PR), that the reliable marker is the `Claude-Session` trailer (author name is not: one session committed under two author names), and offered a gate row that lists files changed on `origin/main` by another session since this tree last pulled. Owner: "yes".

## Why (measured, not argued)

- Two sessions made the same `boro ()` fix in `src/Suite.fs` independently (2026-12-08..10); one of them found it "carried unannounced" inside the other's commit.
- A session's entry (`cec47bf`) described the mutation record as 1159 of 1167 and the gate as 13 of 14 a day after `d88ceae` had made both green (1178 of 1178, 14 of 14); the same session corrected it in `0d3a592`. Its tree predated the commit it was describing.
- `git` already refuses a push that is behind. What was missing is the EARLY signal: before a gate's minutes are spent and before a commit.

## BUILD-ON-A search (2026-12-10, by content, not title)

Searched `docs/`, `outbox/` and `scripts/` for "another session", "concurrent session", "overlapping session", "two sessions" and "origin/main" in field-tonight, and the laboratory's and relay's `docs/`. Found: session notes that mention other sessions, and the laboratory's crash-safe lock files (staged in this repo's CLAUDE.md as "not ported"), which are PROCESS locks on one machine, a different thing from two sessions on different machines editing one file. No existing overlap detection, no CC-CMD to add this to, so no CC-CMD is filed: this is a gate row with its own harness, not a feature with open rulings.

## What was built

| Piece | Where |
|---|---|
| The check: fetch `origin/main`, take BASE = the last commit this tree shares with it, name the files in (BASE to `origin/main`) AND (BASE to this working tree, plus untracked files git does not ignore), with the upstream commits that touched each and the `Claude-Session` trailer on each | `scripts/overlap-check.mjs` (`--self-test`) |
| Its mutation harness: 25 mutations, each applied to a copy with a unique anchor, the copy's own `--self-test` must go red | `scripts/mutate-overlap-check.mjs` |
| The gate row `no-session-overlap` (after `tree-not-mutated`) and both scripts in `harness-self-tests` | `scripts/confidence.mjs` (14 rows becomes 15; CLAUDE.md's counts updated, the 2026-11-30 "14 of 14" measurement left as the measurement it is) |

**It does not say** (printed in the script's header): file level, not line level (two sessions editing different functions of one file are still named, because a clean merge is not yet a right change); it looks only at `origin/main`, not other branches; and a failed fetch, no `origin/main` and no commit in common are each a FAIL, not a skip, because an unanswered question is not a pass (so the row cannot pass in a sandbox with no route to `origin`).

Coverage is printed with every result (Rule 91), for example `compared 9 file(s) changed upstream against 2 file(s) this tree changes (committed ahead, staged, unstaged and untracked)`.

## Checks, and what each one found

1. **The self-test runs real git** (a bare origin and two clones, per scenario), because what the check relies on (what `git diff <base>` includes, what a shallow clone can merge-base, how git names a renamed file) is git's behaviour and reading it is not running it. `node scripts/overlap-check.mjs --self-test`: ok, with a deliberately wrong expectation refused. The first run crashed on the harness's own setup (`git add` refuses an ignored path; `-f` fixed it), not on the check.
2. **The first self-test left mutations alive, and the scenarios were added for them.** Measured 2026-12-10 by taking the self-test and removing the block of scenarios added after it (my own committed-ahead change to a different file than upstream's; the commits named for an overlapping file; a glob-character path; a rename on either side; a run from a subdirectory; a directory that is no work tree; the command line's exit code) and running the 25 mutations against that copy: **8 of 25 NOT CAUGHT** (upstream read against HEAD, the command line always exiting 0, a rename read by its new name on either side, a glob pathspec, every upstream commit blamed, the subdirectory misalignment, a non-repository not refused). `[x].txt` is also `x.txt` to a pathspec and `--name-only` names a rename's new path only, which is why those two were not obvious. The shallow-hint scenario (`it is shallow`) was added in the same pass and is kept in that copy, so the two mutations on it were caught there; they were not measured against the first version. The first run of the self-test itself crashed on its own setup (`git add` refuses an ignored path; `-f` fixed it), not on the check.
3. **`node scripts/mutate-overlap-check.mjs`: 25 of 25 CAUGHT** (41 s, four at a time). One mutation was NOT CAUGHT in the first run, `core.quotepath=false`; with `-z` git never quotes a path and the log format prints none, so the setting did nothing. That is an equivalent mutant, so the dead setting was removed rather than a test written for it. An unreachable `origin/main does not exist after the fetch` branch (a successful fetch of that refspec creates the ref) was removed for the same reason.
4. **Real history, not only a scratch repo** (2026-12-10, a clone of this repo reset to `a11000d`, with one file edited that later commits changed and one untracked file that they did not): `origin/main (0d3a592) is 10 commit(s) past the last commit this tree shares with it (a11000d), by 01XDamZhBs x4 (Claude); 01CggeNYeR x1 (Claude); 01CggeNauV x1 (FIELD CI); (no trailer) x4 (FIELD CI).`, `compared 9 file(s) changed upstream against 2 file(s) this tree changes`, one line `OVERLAP docs/CC-CMD-2026-12-02-cbb-team-colours.md  <- 4890c25 [01CggeNauV] ...`, `FAIL`, exit 1. The other eight upstream files were not named, the untracked file was not an overlap, and the clone was shallow (`--is-shallow-repository` true), which is how a runner checks out.
5. On the real tree at `0d3a592` with only the new files: `overlap-check: PASS`, `compared 0 file(s) changed upstream against 1 file(s) this tree changes` (exit 0).

## Not verified

- ~~The row on a runner.~~ **Read 2026-12-11:** `gate-run` run 48679098237 (dispatched on the owner's "yes, dispatch gate-run"), head `014cbcb`, depth-1 checkout, `outbox/confidence-latest.json` as committed in `ada51fc`: mode full, `dirty` false, **15 of 15 PASS**, `no-session-overlap` 4 s. What that shows: the fetch with the runner's credentials, the merge-base on a shallow checkout and the whole row work there. What it cannot show: a runner's tree is clean at the commit under test, so `mine` is empty and the row there can only fail when the fetch or the merge-base fails; an overlap is only ever caught on a session's own tree.
- Whether sessions will in fact run it before they build. The row is in the gate, which is run before a commit; a session that never runs the gate until the end finds the overlap at the end. `node scripts/overlap-check.mjs` alone takes about a second and is the early form.
- Other branches. A session working on a mirror branch that has not reached `main` is invisible to it.

## Gate

`PW_USE_SYSTEM_CHROMIUM=1 node scripts/confidence.mjs` on the staged tree (HEAD `0d3a592`, tree dirty, the uncommitted changes scored): **100% (15 of 15 rows) PASS**, mode full. `no-session-overlap` 5 s, `harness-self-tests` 73 s (it now includes the overlap checker's self-test and its 25 mutations), `page-in-a-browser` 282 s. The row was run before the gate on the real tree and passed with `origin/main` at `0d3a592`, nothing upstream of it. This paragraph was added after the gate and is the only change since.
