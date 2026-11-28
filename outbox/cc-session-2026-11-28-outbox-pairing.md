# Session 2026-11-28: the outbox-pairing rule, enforced three ways

**What:** CLAUDE.md says "every governed commit pairs source with an outbox entry". Until now that was a habit. `scripts/staged-outbox-check.mjs` is the predicate (source = `src/`, `scripts/`, `site/`; paired = any `outbox/` file in the same commit; exempt = `[no-outbox: <reason>]` in the message, reason required), delivered three independent ways so no single missing install removes it:
1. `.githooks/pre-commit`, installed by `npm ci` (`prepare` -> `scripts/install-hooks.mjs`).
2. A Claude Code PreToolUse hook (`.claude/settings.json` -> `scripts/hook-staged-outbox.sh`), exit 2 blocks, `--no-verify` passes through.
3. `verify.yml`: every commit in a push is checked (`--range before..sha`), needs no install.

**Verified (commands run):**
- `--self-test` ok; the deliberately wrong expectation is refused.
- Delivery 1: with `scripts/install-hooks.mjs` staged and no outbox file, `git -c core.hooksPath=.githooks commit` exits 1 and names the file. Delivery 2: the hook script exits 2 on `git commit -m x` and 0 on `git commit --no-verify -m x`. Both restored afterwards.
- Delivery 3 on real history, `6772652~12..6772652`: 12 of 12 commits checked, **3 source commits without an outbox entry: `1168070`, `4b59fc1`, `3b67ea8`**, all mine, all in the mutation-harness work (the `--out` fix, the NO TEETH parser fix, the compiler-crash retry). They cannot be repaired (history is not rewritten); the CI check applies to pushes from now on. This session's commits after the rule was written are the first it governs.
- Rule 90 on the predicate: dropping `site/` from SOURCE, unanchoring SOURCE, and an exemption with no reason each turned the self-test red; unanchoring OUTBOX SURVIVED until a row was added (`docs/outbox/x.md` is not an outbox entry), then went red.

**Not verified:** deliveries 1 and 2 in a fresh session (the Claude hook takes effect when the settings file is loaded); that `npm ci` sets `core.hooksPath` on a runner or a laptop (not run: the sandbox's `node_modules` already existed); delivery 3 on a real push (verify.yml has not yet run with it).

**Still staged:** the confidence gate (>= 95 before a commit).
