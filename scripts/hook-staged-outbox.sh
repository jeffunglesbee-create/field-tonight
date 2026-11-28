#!/usr/bin/env bash
# Claude Code PreToolUse guard: refuse a `git commit` that stages src/, scripts/ or site/ with no outbox/ entry in the same commit.
# Delivered from .claude/settings.json, so it needs no install step: the git hook only runs where core.hooksPath was set. EXIT 2 BLOCKS; a guard that cannot run
# exits 2 rather than 0 (failing open is the state the laboratory measured). `--no-verify` passes through: that is the documented override.
set -uo pipefail
CMD=$(jq -r '.tool_input.command // ""' 2>/dev/null)
case "$CMD" in *--no-verify*) exit 0 ;; esac
cd "${CLAUDE_PROJECT_DIR:-$(dirname "$(dirname "$(readlink -f "$0")")")}" || { echo "hook-staged-outbox: cannot reach the project directory; blocking." >&2; exit 2; }
if [ ! -f scripts/staged-outbox-check.mjs ]; then echo "hook-staged-outbox: scripts/staged-outbox-check.mjs is missing; blocking." >&2; exit 2; fi
node scripts/staged-outbox-check.mjs --staged >&2 || exit 2
exit 0
