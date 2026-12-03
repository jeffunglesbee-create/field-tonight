#!/usr/bin/env bash
# Commit a workflow's generated record to the branch, and FAIL unless it landed.
#   bash scripts/commit-record.sh "<commit message>" "<trigger file to remove>" "<main record>" ["<optional path or glob>" ...]
# Written 2026-12-01 after two ways a run's record was silently lost while the run showed green:
#   1. `git add a.json b-*.png 2>/dev/null || true`: when the glob matches nothing, git add rejects the WHOLE command and stages NOTHING, and `|| true` hid it. The probe step
#      reported PASS and the repository kept the previous run's NOT-PASS. (Here: tonight-deployed-probe, the day its `notloaded` screenshot was added.)
#   2. A run that started on an older commit rebases onto a newer record, conflicts, and is left mid-rebase: `git merge-base --is-ancestor HEAD origin/...` PASSES there
#      (HEAD is the upstream's tip), so the step reported success and nothing was pushed (mutation-run.yml, c53d125).
# So: every path is added only if it exists; a conflict is won by THIS run's record (`-X theirs` while rebasing is the commit being replayed); a rebase left open is aborted;
# and the last check is that the record on the branch IS this run's record.
set -uo pipefail
msg="$1"; trigger="$2"; main="$3"; shift 3
ref="${GITHUB_REF_NAME:-main}"
git config user.email "claude@field.dev"
git config user.name "FIELD CI"
[ -n "$trigger" ] && git rm -q --ignore-unmatch "$trigger"
for pattern in "$main" "$@"; do
  for f in $pattern; do [ -e "$f" ] && git add "$f"; done
done
if git diff --staged --quiet; then
  echo "commit-record: nothing staged. $main $( [ -e "$main" ] && echo 'exists and is unchanged' || echo 'does NOT exist' ); no commit made."
  exit 0
fi
git commit -q -m "$msg" || { echo "commit-record: FAIL: git commit failed"; exit 1; }
landed=0
for i in 1 2 3; do
  if git pull --rebase -X theirs --autostash origin "$ref" && git push origin "HEAD:$ref"; then landed=1; break; fi
  git rebase --abort 2>/dev/null || true
  sleep $((i * 5))
done
if [ "$landed" != 1 ]; then echo "commit-record: FAIL: the push did not land after 3 attempts"; exit 1; fi
git fetch -q origin "$ref"
if [ -e "$main" ] && ! git diff --quiet "origin/$ref" -- "$main"; then echo "commit-record: FAIL: $main on $ref is not this run's record"; exit 1; fi
echo "commit-record: landed on $ref"
