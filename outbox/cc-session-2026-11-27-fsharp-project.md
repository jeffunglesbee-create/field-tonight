# field-tonight: the F# project and the first governance pieces, ported

**Date:** 2026-11-27. Follows `outbox/cc-session-2026-11-27-scaffold-and-language.md` (the language decision). Owner: "Governance similar to laboratory."

## What was ported, from field-laboratory at its `main` of 2026-11-27

- `src/Verify.fs` and `src/VerifyMain.fs`, whole. The only laboratory-specific line was `FixturesNode.loadAll ()`; it is replaced by a comment saying where
  on-disk fixtures would be loaded (before `Suite.all ()`), because this suite carries its captures inline.
- `src/LiveSources.fs`, whole (the BSD live-feed decoders, `drawLiveness`, `liveTournaments`, `drawLivenessLine`).
- `src/Suite.fs`: the laboratory's "Live sources" group, 18 rows, unchanged. Every row holds on its good input and fails on its counter.
- `src/Tonight.fsproj` (net10.0; FSharp.Core 10.1.203, Fable.Core 5.2.0, Thoth.Json 10.5.1; `<WarningsAsErrors>` FS0025) and
  `.config/dotnet-tools.json` (Fable 5.13.0).
- `scripts/proof-fs0025.mjs`: compile the violation. Injects `| Suspended` into `Liveness` and requires the compiler's own `error FS0025` from
  `dotnet build`.
- `verify.yml`: the .NET SDK, the Fable build, the laboratory's "Fail on any F# compiler warning" step, the scaffold check, the F# suite, the proof.

## Verified locally (2026-11-27)

| | result |
|---|---|
| `node build/VerifyMain.js` | phase 1 (the harness proves it can tell the difference) passed; **18/18 checks held** |
| `dotnet build src/Tonight.fsproj --no-restore` on the clean tree | 0 errors, 0 warnings |
| `node scripts/proof-fs0025.mjs` | `dotnet build exit 1: REFUSED`; the file restored afterwards (the build is green again) |
| `proof-fs0025.mjs --self-test` | ok, including a deliberately wrong expectation that was refused |
| the proof broken on purpose, twice | `WarningsAsErrors` removed: `NOT-REFUSED`. The anchor renamed away: `NOT APPLIED`. Restored: `REFUSED` |

## Not verified

- **CI.** `verify` has not run this commit. Done condition: it concludes `success`, with the .NET steps actually restoring on a runner (the
  laboratory's does; this repository's has not yet).
- **The page contains no F# code.** The suite is the only F# that runs; the deployed page is still the static placeholder, so nothing here
  changes what a visitor sees.
- **`dotnet fable` still lets an incomplete match through as a warning** (measured). Covered by the warning step and the proof, not by the build
  that ships.
- **The mutation harness and its table are not ported.** Without them, a suite row's usefulness is argued by its counterexample (`Verify.fs`
  requires one) but not shown by breaking the source. This is the laboratory's largest governance cost (2,275 entries) and a real gap here.
- The Fable crash (1 in 400 builds in the laboratory) has no retry here yet.

## Still open: the Cloudflare credential

The Deploy Courier route is read, not run. Verified from its source today: `/secret` takes `{name, value, repo, owner}`; the caller must carry an
OIDC token from a repository in `ALLOWED_REPOS` (`field-relay-nba` is one). **Not verifiable from the source:** the Courier's stored `GITHUB_PAT`
is a Worker secret, and if it is scoped to specific repositories it will not reach `field-tonight`; a failed call writes nothing. Moving the
Cloudflare token into a new repository is outward-facing, so it waits for the owner's explicit go.
