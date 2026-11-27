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

- **A confidence gate before any commit** (>= 95, else report verbatim and stop). Here the gate is not ported yet: until it is, the check named
  in the commit message is the evidence, and the commit says what was NOT run.
- **An assertion is not trusted until it has failed on purpose** (Rule 90): break the thing, watch the check go red, restore. A check that
  has only ever passed has proven nothing. A mutation harness must assert its own anchor is unique and applied.
- **Compile the violation**: a claim the type system makes is proven by injecting the violation and requiring the compiler's own error.
- **Probe first, including for commits**: a cross-boundary fact (another repo's payload shape, a workflow's real state, a function's runtime
  behaviour) is not verified by reading. If one command answers it, not running that command is the defect. Is this the source, or a copy?
- **Every governed commit pairs source with an outbox entry** (`outbox/`), and a session doc says what was verified and what was not.
- **Read the Status, rulings and holds of any CC-CMD the work touches** before filing or building; add findings to an open one, do not file a
  duplicate (BUILD-ON-A).
- **Report a premise's refutation attempt**: an untested premise is not reported as a finding.

**Ported so far (all in `verify.yml`):** the `Verify` harness (`src/Verify.fs`, `src/VerifyMain.fs`: a check cannot be declared without a
counterexample, and a phase-1 self-test shows the harness can still tell the difference); `LiveSources.fs` and its 18 suite rows against the
real captures of 2026-11-26; "fail on any F# warning"; `scripts/proof-fs0025.mjs` (an unhandled case is `error FS0025`, with its anchor
asserted unique and applied, and two breaks of its own that each turned it red); `scripts/check-scaffold.mjs`. **Staged, not ported:** the
general proof checker, the mutation table and harness (the laboratory's has 2,275 entries and is the main cost of its gate), the confidence
gate, the outbox-pairing hook, the deployed-page probes, the Fable crash retry. Each is a task with its own done condition, not a promise.

## Standing instructions (owner, in force in every FIELD repo)

- Every commit goes directly to `main`. No feature branch, no PR: a PR waits on a human merge, which is not automated.
- No fallbacks, only fixes. Automate follow-ups.
- If something cannot run in the session's sandbox, use a GitHub Actions runner: "cannot be tested" is not a valid excuse.
- Do not assume; verify before claiming. Never fabricate; say "I don't know" when uncertain.

## Deploy

`wrangler.toml` (assets-only Worker named for the repo; the deploy builds the static page only (`node scripts/build-site.mjs`), because no page code is F# yet: when it is, the deploy must run `npm run build` with the .NET SDK), `.github/workflows/verify.yml` (the gate), `.github/workflows/deploy.yml` (after
`verify` passes, plus an hourly backstop because commits made through the FIELD Handoff tools carry the CI-skip directive and suppress
push-triggered workflows). **The deploy skips until `CLOUDFLARE_API_TOKEN` exists as a repo Actions secret**, and says so in the run
summary. The credential route that needs no manual step is the Deploy Courier (`field-deploy`), called from a workflow in `field-relay-nba`
(recorded in field-laboratory `docs/DEPLOY.md`; not re-run for this repo yet).

## Commit messages

**Never write the literal CI-skip token in commit prose.** GitHub scans the whole message, body included, and it does not care that the
sentence around it says the opposite: a commit in field-relay-nba explained why it was not using the token, contained it twice, and got zero
workflow runs (2026-09-17). Say "the skip directive".

## Boundaries that carry over

FIELD's ADR-002 / RUWT constraint binds anything that shows a viewer a value: no raw composite drama number outside the post-game amnesty
zone, and nothing that functions as a watch recommendation computed on the relay side. Read `docs/ADR-002-CONTEXT.md` in `jubilant-bassoon`
before any compliance work here; many patterns that look like violations are already mitigated.
