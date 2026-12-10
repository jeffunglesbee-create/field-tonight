# CLAUDE.md — field-tonight

## What this is

A **separate website** (owner ruling, 2026-11-27: not client, playground or laboratory). One page: what is on tonight, what is live right
now and from which source, the picks, Pick'em, stats, weather, lineups and tennis draws. Deployed as the Cloudflare Worker `field-tonight`
(https://field-tonight.jeffunglesbee.workers.dev). It reads the FIELD relay (`field-relay-nba`) on pull only.

It began in `field-laboratory` as the single-page composition (`docs/CC-CMD-2026-11-26-single-page-composition.md` there, HELD by the
ruling above). What was proven there (the BSD live-feed decoders, the `Live now` line, the draw liveness, the deployed-page probes) is
the starting material here, ported rather than rewritten.

## Stack: F#, compiled to JavaScript with Fable

Decided 2026-11-27. The owner delegated the choice ("determine which language is optimal ... doesn't have to be F#, Solid or JS") and the
measurements are in `outbox/cc-session-2026-11-27-scaffold-and-language.md`. In short: leaving F# means redoing 18,646 lines of product code,
2,275 mutation entries, 25 proof documents and 571 suite rows, all language-bound; ReScript is faster (0.1 s against 6.3 s to rebuild the same
module) and makes a missing case a hard error in one compile, which F# also gets but from a second command. **Revisit** if the mutation and
gate time becomes the bottleneck here, or if units of measure and type providers go unused. Elm, Gleam and Rust/WASM were NOT measured.

The JavaScript under `scripts/` is tooling (as in the laboratory), not product code.

## Governance: similar to the laboratory (owner, 2026-11-27)

What that means, from field-laboratory's CLAUDE.md:

- **A confidence gate before any commit** (>= 95, else report verbatim and stop): `node scripts/confidence.mjs`. A CONJUNCTION, not an average: every row
  must pass, so a row cannot be paid for with others (the laboratory's measured hole). Each row runs a real command; the score is earned from exit codes.
  The browser row needs a Chromium. A sandbox that has one runs all 15 rows: in a Claude Code cloud container (measured 2026-11-30) `PW_USE_SYSTEM_CHROMIUM=1 node scripts/confidence.mjs`
  and `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs` both passed 14 of 14, and the default launch failed with `Executable doesn't exist`
  (the repo's Playwright wants revision 1255, that container ships 1243). A sandbox with no Chromium sets `GATE_NO_BROWSER=1`, and its run says `NOT A PASS (rows not run)`
  (14 of 15, 93%). The full run on a runner is `gate-run.yml` (trigger `outbox/.trigger-gate-run`, or workflow_dispatch), which records `outbox/confidence-latest.json`. A commit
  cites that run, or names the rows it did not run.
- **An assertion is not trusted until it has failed on purpose** (Rule 90): break the thing, watch the check go red, restore. A check that
  has only ever passed has proven nothing. A mutation harness must assert its own anchor is unique and applied.
- **Compile the violation**: a claim the type system makes is proven by injecting the violation and requiring the compiler's own error.
- **Probe first, including for commits**: a cross-boundary fact (another repo's payload shape, a workflow's real state, a function's runtime
  behaviour) is not verified by reading. If one command answers it, not running that command is the defect. Is this the source, or a copy?
- **Every governed commit pairs source with an outbox entry** (`outbox/`), and a session doc says what was verified and what was not.
- **Read the Status, rulings and holds of any CC-CMD the work touches** before filing or building; add findings to an open one, do not file a
  duplicate (BUILD-ON-A).
- **Report a premise's refutation attempt**: an untested premise is not reported as a finding.

**The page (ported 2026-11-27 from field-laboratory):** 33 modules (about 18,100 lines; the dependency closure was computed from the code, and none
pulls in a diagnostic module), a new single-page `src/Program.fs`, and `site/index.html` (the laboratory's CSS with the rules for surfaces this
page does not have removed). Changed from the laboratory ON PURPOSE: **no fallback slate** (a failed relay fetch is a named failure and nothing is
shown in its place; the laboratory served a labelled committed capture); **no Metrics, Verify, Briefs or Lineups panel**, and ONE page of four LENSES rather than a tab strip (owner, 2026-11-30: "the 4-lens workspace is the superseding option" over the 2026-11-27 "one page, no tab strip" ruling; `src/Lens.fs`, `?lens=`, keys 1-4; `outbox/cc-session-2026-11-30-phase-c-lenses.md`); **the draw
exists only for `?draw=<tournament id>`** (the Live now line links each tournament with a match in play; the laboratory's default was a finished
capture). **Carried over, not removed:** `?data=<name>` pinning and the `?simulate=1` test affordances. On this site `?data=` reads `./data/<name>.json`,
which is not shipped, so it yields a named FETCH FAILED; it stays so the laboratory's code ports without a fork, and it is not a feature.

**Ported so far (all in `verify.yml`):** `scripts/render-check.mjs` (the page in a real browser against a mocked relay answered from real captures in
`test/fixtures/`: 17 checks, each broken on purpose and caught); the `Verify` harness (`src/Verify.fs`, `src/VerifyMain.fs`: a check cannot be declared without a
counterexample, and a phase-1 self-test shows the harness can still tell the difference); `LiveSources.fs` and its 18 suite rows against the
real captures of 2026-11-26; "fail on any F# warning"; `scripts/proof-fs0025.mjs` (an unhandled case is `error FS0025`, with its anchor
asserted unique and applied, and two breaks of its own that each turned it red); `scripts/check-scaffold.mjs`. **Added 2026-11-27 (all in `verify.yml`):** 575 suite rows (the laboratory's shippable groups, whole, plus rows written here where a
mutation survived); `scripts/mutation-check.mjs` + `mutation-lib.mjs` + `mutation-merge.mjs` + `mutations.mjs` (284 mutations, 197 copied from the laboratory and 87 written
here; the engine's self-test and the anchors run in `verify.yml`, the 284 mutations run in `mutation-run.yml`, sharded, on request: merged result `outbox/mutation-latest.json`,
284 of 284 CAUGHT, run 46351717294); `scripts/tonight-deployed-probe.mjs` (the live page against the relay's own feeds). **Staged, not ported:** the general
proof checker, the rest of the laboratory's mutation table (2,276 entries, of which 198 target the F# suite; the remainder test the laboratory's own tooling), its
crash-safe lock files and watch builder, and the laboratory's row-confidence and confidence-record checks (the gate here has 15 rows, not the laboratory's).
Each is a task with its own done condition, not a promise. **Also added 2026-11-28:** `scripts/confidence.mjs` and `scripts/mutation-record-check.mjs` (the gate); the
outbox-pairing rule enforced three ways (`scripts/staged-outbox-check.mjs`: git hook, Claude hook, and a `verify.yml` step over every commit in a push).

## Data jobs: this repo writes one file to the relay's R2

`nfl-team-epa-recent.yml` (Mondays 07:30 UTC, and on dispatch) runs `scripts/build-team-epa-recent.py`: each NFL team's EPA per play over the last 4 weeks beside its season to date, written to the relay's
R2 bucket and served at `GET /nflverse/team_epa_recent.json`. Ported 2026-12-03 from jubilant-bassoon (owner: "port ... everything built in jubilant bassoon to field-tonight"; the relay's
`docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md` item 2). R2 is the ONLY sink: no committed copy and no fallback, so a missing credential, an unsuccessful write, an empty table or a read-back that
differs fails the job. `CLOUDFLARE_API_TOKEN` can write R2 (tested: run 47194484461 wrote and read back `nfl/2026/team_epa_recent.json`). The self-test, `scripts/test-team-epa-recent.py` (30 checks, 31 mutants),
runs in `verify.yml` and in the gate's `harness-self-tests` row. It has a consumer now (read 2026-12-07; the port's own session doc, `outbox/cc-session-2026-12-03-nfl-recent-epa-port.md`, says it had none on 2026-12-03): `Nfl.recentFromString` (`src/Nfl.fs`), pulled in `src/Program.fs` and shown as the "NFL recent EPA" block of `src/Splits.fs`.

## Standing instructions (owner, in force in every FIELD repo)

- Every commit goes directly to `main`. No feature branch, no PR: a PR waits on a human merge, which is not automated.
- No fallbacks, only fixes. Automate follow-ups.
- If something cannot run in the session's sandbox, use a GitHub Actions runner: "cannot be tested" is not a valid excuse.
- Do not assume; verify before claiming. Never fabricate; say "I don't know" when uncertain.

## Deploy

`wrangler.toml` (assets-only Worker named for the repo; the deploy runs `npm run build`, which is `dotnet fable ... && node scripts/build-site.mjs`, with the .NET SDK), `.github/workflows/verify.yml` (the gate), `.github/workflows/deploy.yml` (after
`verify` passes, plus an hourly backstop because commits made through the FIELD Handoff tools carry the CI-skip directive and suppress
push-triggered workflows). **`CLOUDFLARE_API_TOKEN` was set 2026-11-27 through the Deploy Courier** (`field-deploy`), called from a one-shot workflow in
`field-relay-nba` with the owner's approval; the Courier answered `"ok":true` (`outbox/field-tonight-secret-sync-latest.txt` there). Deploy run 46057732203
then published the Worker and confirmed the live `version.txt` equalled the commit. The relay's `deploy.yml` also has a permanent bootstrap step for this repo
(re-syncs on a rotated token) that has NEVER RUN: the relay's deploy job fails earlier, at an unrelated gate (see `field-relay-nba` `docs/CC-CMD-2026-11-27-field-tonight-secret-bootstrap.md`).
If the deploy ever skips again, its run summary says why.

## Commit messages

**Never write the literal CI-skip token in commit prose.** GitHub scans the whole message, body included, and it does not care that the
sentence around it says the opposite: a commit in field-relay-nba explained why it was not using the token, contained it twice, and got zero
workflow runs (2026-09-17). Say "the skip directive".

## Boundaries that carry over

FIELD's ADR-002 / RUWT constraint binds anything that shows a viewer a value: no raw composite drama number outside the post-game amnesty
zone, and nothing that functions as a watch recommendation computed on the relay side. Read `docs/ADR-002-CONTEXT.md` in `jubilant-bassoon`
before any compliance work here; many patterns that look like violations are already mitigated.
