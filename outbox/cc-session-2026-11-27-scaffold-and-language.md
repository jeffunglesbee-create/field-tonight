# field-tonight: the scaffold, and the language decision with its measurements

**Date:** 2026-11-27. **Owner instructions:** "Select the best name for it. Search docs on Drive and repos for how to get this done" ->
`field-tonight`; "For the stack, determine which language is optimal ... doesn't have to be f#, solid or JS. Governance similar to laboratory".

## The name

`field-tonight`. Convention read from the owner's own account: repos and Workers are named by job with a `field-` prefix (`field-laboratory`,
`field-playground`, `field-relay-nba`; Workers `field-deploy`, `field-claude-proxy`), and the Worker name equals the repo name in every
case (Cloudflare Workers list, 11 Workers, read 2026-11-27). Free: none of the owner's 6 repos or 11 Workers used it (`field-desk` was also
free and was rejected because "desk" is already a code term in the laboratory: `Desk.fs`, `#desk`). Not checked: the owner's branding wishes.

## How it gets done (sources)

field-laboratory `docs/DEPLOY.md`; field-playground `wrangler.toml` and `docs/outbox/chat-update-2026-07-25-public-deployment.md`; Drive
"FIELD — Playground Complete Record — Part 6" and "FIELD — Part 8"; the lab's `.github/workflows/deploy.yml`. Repos begin as the owner's
"Initial commit"; Workers are assets-only; the credential can come from the Deploy Courier; commits through the Handoff tools suppress
push-triggered workflows, so deploy needs a schedule backstop.

## The language: F# (Fable). What was measured, and what was not

**Prior record read first (BUILD-ON-A):** Drive "FIELD App — Aug 2-10 2026 Session Documentation — Part 3", section 5. TypeScript was judged
necessary but insufficient (types are erased at runtime); ReScript v12 and Gleam v1.16 were researched and set aside; F# via Fable was
proposed over Elm, ReScript and Gleam, with the honest counterpoint that the client's own bug history is mostly stale/cache/race, not shape
mismatch. That discussion seeded the laboratory, whose README reports the type system earned its keep.

**New measurements, 2026-11-27, the SAME module (the BSD live-feed decoders: `LiveSources`) in two languages, against the SAME real captures:**

| | F# + Fable | ReScript 12.3.1 |
|---|---|---|
| source lines | 156 | 161 |
| behaviour on the real captures | the lab's suite rows pass (571/571 suite) | 17/17 (same expectations, same fixtures) |
| cold compile | 12.8 s wall (Fable itself 4.7 s) | 0.23 s |
| edit then rebuild | 6.3 s (three runs: 6.4, 6.3, 6.3) | 0.10 s |
| JS output for the module | 11.5 KB (3.1 KB gz), plus Fable's library files | 6.9 KB (1.9 KB gz) |
| a forgotten case, in the compile that ships | `dotnet fable`: a WARNING, exit 0 | `rescript build`: an ERROR, exit 1, one config line (`"error": "+8"`) |
| the same, in the compile the lab's proofs run | `dotnet build`: `error FS0025`, exit 1 | (same command) |
| units of measure, type providers | yes | no |
| polymorphic `==` on options | typed structural `=` | compiler warning 102 "maybe unsafe" |

The laboratory closes the F# gap with a CI step that fails on any F# warning (`verify.yml`, "Fail on any F# compiler warning"); this repo
must copy that step. The Fable compiler itself crashed in 1 of 400 builds (`outbox/fable-crash-probe-latest.json` in the lab), which is why
the lab's build repeats on a crash.

**Cost of leaving F#, counted in the laboratory:** 30,772 lines of F#, of which 18,646 are product code (the rest is the suite, the harness
and the generated team colours); 2,275 mutation entries anchored on F# and HTML text; 25 proof documents; 571 suite rows; 214 tooling
scripts. The tooling is mostly JavaScript and partly reusable; every anchor, proof and row is language-bound.

**Decision:** F#. The measured advantage of ReScript is real (about 60 times faster to rebuild, a hard error in one command) and is smaller
than the cost of redoing the language-bound work, and F# keeps units of measure. **Revisit** if the mutation and gate time becomes the
bottleneck in this repo, or if units and type providers go unused. I would also start this repo with only the product code the site needs,
not the laboratory's 18,646 lines.

**NOT measured:** Elm (its package registry is blocked in this sandbox: `package.elm-lang.org` answers 403; a runner spike was not run and
could be), Gleam, Rust to WASM, Kotlin or Scala.js, OCaml; TypeScript was not re-measured (the August record sets it aside). The F#
mutation harness has a watch mode the lab's header puts at about 3 s a compile; I did not measure it. A 156-line module is small: compile
cost grows with the project, and the laboratory's whole-project compile was 34.5 s per mutation before the watch mode (`docs/GATE-TIMING.md`).

## What this commit contains

`wrangler.toml`, `site/index.html` (an honest placeholder), `scripts/build-site.mjs` (stamps the commit SHA), `scripts/check-scaffold.mjs`
(self-tested; five breaks, each turned it red), `package.json`, `.gitignore`, `CLAUDE.md`, `README.md`, `.github/workflows/verify.yml` and
`deploy.yml`.

## Not done, with what unblocks it

- **The deploy has not run.** Blocked by: no `CLOUDFLARE_API_TOKEN` secret in this repo. Unblocked by: the Deploy Courier call from a
  `field-relay-nba` workflow (recorded as working for the playground; not re-run here) or the owner pasting the token. Verify:
  `curl -s https://field-tonight.jeffunglesbee.workers.dev/version.txt` equals the SHA of the commit the deploy run names.
- **`verify` has not run on this commit yet.** Done condition: it concludes `success`.
- **The F# project, the `Verify` harness, the proof checker, the mutation harness, the gate, the outbox-pairing hook:** staged, each its own task.
