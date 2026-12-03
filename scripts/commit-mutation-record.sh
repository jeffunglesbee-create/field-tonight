#!/usr/bin/env bash
# Land THIS run's mutation record on the branch, byte for byte. Called by mutation-run.yml's merge job right after scripts/mutation-merge.mjs wrote outbox/mutation-latest.json.
#
# Why this is not `git pull --rebase`: the record is a generated JSON file and git merges it LINE BY LINE. When the branch's copy changed after this run's checkout (a re-run
# of failed jobs keeps the old SHA, so an earlier attempt's record is already upstream), a conflict-free textual merge mixes the two files, `-X theirs` never applies (it
# only decides CONFLICTS) and the mix is pushed. Measured 2026-12-03, run 46988985363: the merge step printed ok true over 685 of 685, and 4963d2e carried ok true over a
# header of 670 CAUGHT / 15 missing / "checked 670 of 685" with 688 records, 17 of them duplicate ids. The old closing check compared the post-rebase working-tree file with
# origin/<branch>, which is the same file after the push, so it could not fail.
#
# Here the run's file is saved first, the working tree is reset to the branch tip (whatever commit the run started on), the saved file is copied over the record, committed and
# pushed (retried when the tip moved), and the branch's copy is compared byte for byte with the saved file. A run that landed nothing exits non-zero.
#
# Usage: bash scripts/commit-mutation-record.sh <branch> [record path, default outbox/mutation-latest.json]     Env: RETRY_SLEEP_UNIT (seconds, default 5)
# Proof: node scripts/proof-commit-record.mjs (the old step's hybrid reproduced, this script on eight scenarios, six broken copies of it each caught).
set -euo pipefail
BRANCH="${1:?usage: commit-mutation-record.sh <branch> [record]}"
RECORD="${2:-outbox/mutation-latest.json}"
UNIT="${RETRY_SLEEP_UNIT:-5}"

# Nothing to land unless the merge step wrote a record THIS run: the generated file carries a fresh generated_at, so it differs from the copy this run checked out. Without
# this, a merge step that died before writing would land the checkout's STALE copy over a newer record on the branch.
if [ ! -f "$RECORD" ] || { git cat-file -e "HEAD:$RECORD" 2>/dev/null && git show "HEAD:$RECORD" | cmp -s - "$RECORD"; }; then
  echo "the merge step wrote no new $RECORD this run: nothing to land"
  exit 0
fi

KEEP="$(mktemp)"
cp "$RECORD" "$KEEP"
git config user.email "claude@field.dev"
git config user.name "FIELD CI"
for i in 1 2 3; do
  git fetch -q origin "$BRANCH"
  git reset -q --hard "origin/$BRANCH"
  git rm -q --ignore-unmatch outbox/.trigger-mutation-run
  mkdir -p "$(dirname "$RECORD")"
  cp "$KEEP" "$RECORD"
  git add "$RECORD"
  if git diff --staged --quiet; then break; fi
  git commit -q -m "mutation run: the table against the F# suite"
  git push -q origin "HEAD:$BRANCH" && break
  sleep $((i * UNIT))
done
git fetch -q origin "$BRANCH"
git show "origin/$BRANCH:$RECORD" | cmp -s - "$KEEP" || { echo "FAIL: the record on $BRANCH is not this run's record"; exit 1; }
echo "landed: $RECORD on $BRANCH is byte-identical to this run's record"
