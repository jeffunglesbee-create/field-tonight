#!/usr/bin/env node
// Proof for scripts/commit-mutation-record.sh, the step that lands a mutation run's record on the branch.
//
// WHY IT EXISTS (measured 2026-12-03, run 46988985363): the merge step printed ok true over 685 of 685, and what reached main (4963d2e) was a line-by-line mix of two runs' records:
// ok true over a header of 670 CAUGHT and 15 missing, 688 records, 17 duplicate ids. The step had run `git pull --rebase -X theirs` onto a record an earlier attempt had already
// changed; the two files merged without a conflict, so `-X theirs` never applied, and its closing check compared the post-rebase file with origin, which is the same file.
//
// THREE PARTS, each needed, none sufficient alone:
//   1. CONTROL: the old step, copied literally, run on the re-run scenario. It must land something that is NOT the run's record while exiting 0. If it does not, the scenario
//      no longer exercises the defect and the proof is vacuous, so the proof fails.
//   2. SCENARIOS: the new script on eight situations (a re-run over a changed record, a normal run, an unrelated commit on the branch, a rejected first push, nothing new written,
//      the record already landed, a trigger file to remove, a push that never succeeds). Each asserts the bytes on the branch, not the script's say-so.
//   3. MUTANTS: six broken copies of the script. Each must turn the scenario that guards its property red, and each anchor must occur exactly once (a mutation that was not
//      applied is not a pass, Rule 90).
// Usage: node scripts/proof-commit-record.mjs
import { spawnSync } from 'node:child_process'
import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, chmodSync, rmSync, existsSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'

const HERE = dirname(fileURLToPath(import.meta.url))
const SCRIPT = join(HERE, 'commit-mutation-record.sh')
const REC = 'outbox/mutation-latest.json'
const TRIGGER = 'outbox/.trigger-mutation-run'
const MSG = 'mutation run: the table against the F# suite'
// Every GIT_* variable of the caller is dropped first. Run from a git hook or alias, GIT_DIR / GIT_INDEX_FILE would point the scratch repos' commands at the CALLER's repository
// (measured 2026-12-03: with GIT_INDEX_FILE set, the scratch repos wrote to that file and the proof crashed). The config isolation and identity below are this proof's own.
const CALLER_ENV = Object.fromEntries(Object.entries(process.env).filter(([k]) => !k.startsWith('GIT_')))
const ENV = { ...CALLER_ENV, GIT_CONFIG_GLOBAL: '/dev/null', GIT_CONFIG_SYSTEM: '/dev/null', GIT_TERMINAL_PROMPT: '0', RETRY_SLEEP_UNIT: '0',
  GIT_AUTHOR_NAME: 'proof', GIT_AUTHOR_EMAIL: 'proof@example.invalid', GIT_COMMITTER_NAME: 'proof', GIT_COMMITTER_EMAIL: 'proof@example.invalid' }

const sh = (cwd, cmd) => { const r = spawnSync('bash', ['-c', cmd], { cwd, env: ENV, encoding: 'utf8' }); return { code: r.status, out: (r.stdout ?? '') + (r.stderr ?? '') } }
const must = (cwd, cmd) => { const r = sh(cwd, cmd); if (r.code !== 0) throw new Error(`setup step failed: ${cmd}\n${r.out}`); return r.out.trim() }
const write = (dir, rel, text) => { mkdirSync(dirname(join(dir, rel)), { recursive: true }); writeFileSync(join(dir, rel), text) }

// The records, in the shape scripts/mutation-merge.mjs writes (header first, records last, two-space JSON). R2 differs from R0 only in generated_at, shards and the seconds,
// like the real pair, so that an earlier attempt's changes to ok / tally / missing / coverage are changes the run never touched.
const IDS = Array.from({ length: 24 }, (_, i) => `m${String(i).padStart(2, '0')}`)
const entry = (id, seconds) => ({ id, file: 'src/X.fs', claim: `the claim of ${id}`, origin: 'field-tonight', verdict: 'CAUGHT', failingRows: [`the row of ${id}`], failingCount: 1, restoredClean: true, seconds })
const record = ({ at, shards, have, seconds }) => JSON.stringify({ generated_at: at, shards, ok: have === IDS.length, tally: { CAUGHT: have }, missing: IDS.slice(have), unknown: [], notGood: [], coverage: `checked ${have} of ${IDS.length} mutations in the table`, records: IDS.slice(0, have).map(id => entry(id, seconds)) }, null, 2) + '\n'
const R0 = record({ at: '2026-12-01T21:00:00.000Z', shards: 4, have: 24, seconds: 30 })    // the record the run checked out
const R1 = record({ at: '2026-12-02T23:29:37.000Z', shards: 14, have: 17, seconds: 31 })   // an earlier attempt's red record, already on the branch
const R2 = record({ at: '2026-12-03T00:07:17.000Z', shards: 14, have: 24, seconds: 35 })   // what THIS run's merge step wrote
const R3 = record({ at: '2026-12-03T00:20:00.000Z', shards: 14, have: 24, seconds: 40 })   // a newer record some other run landed

const roots = []
const mkWorld = ({ trigger = false } = {}) => {
  const root = mkdtempSync(join(tmpdir(), 'proof-record-')); roots.push(root)
  const origin = join(root, 'origin.git'), seed = join(root, 'seed')
  must(root, 'git init -q --bare origin.git && git -C origin.git symbolic-ref HEAD refs/heads/main && git clone -q origin.git seed 2>/dev/null; git -C seed checkout -q -B main')
  write(seed, REC, R0); write(seed, 'README.md', 'base\n'); if (trigger) write(seed, TRIGGER, '')
  must(seed, `git add -A && git commit -q -m base && git push -q origin main`)
  return { root, origin, seed, base: must(seed, 'git rev-parse HEAD') }
}
const upstream = (w, files, msg) => { for (const [p, c] of Object.entries(files)) write(w.seed, p, c); must(w.seed, `git add -A && git commit -q -m ${JSON.stringify(msg)} && git push -q origin main`) }
// A runner clone made the way actions/checkout makes one for a branch run: an empty repo, `origin` added, ONE commit fetched at depth 1 into refs/remotes/origin/main, the branch checked
// out from it. The run's commit is the base; the origin may have moved on since (a re-run keeps its original commit), and the merge step's file is then written over the record.
const runner = (w, recordText) => {
  const dir = join(w.root, 'runner')
  must(w.root, `git -C origin.git config uploadpack.allowAnySHA1InWant true && git init -q runner && git -C runner remote add origin file://${w.origin} && git -C runner fetch -q --no-tags --prune --depth=1 origin +${w.base}:refs/remotes/origin/main && git -C runner checkout -q -B main refs/remotes/origin/main`)
  if (must(dir, 'git rev-parse --is-shallow-repository') !== 'true') throw new Error('the runner clone is not shallow: the fixture no longer mirrors actions/checkout')
  write(dir, REC, recordText); return dir
}
const rejectPushes = (w, n) => {
  writeFileSync(join(w.origin, 'rejects'), String(n))
  writeFileSync(join(w.origin, 'hooks', 'pre-receive'), '#!/bin/sh\necho x >> "$(pwd)/pushes.log"\nn=$(cat "$(pwd)/rejects")\nif [ "$n" -gt 0 ]; then echo $((n-1)) > "$(pwd)/rejects"; echo "rejected by the proof hook" >&2; exit 1; fi\n')
  chmodSync(join(w.origin, 'hooks', 'pre-receive'), 0o755)
}
const onOrigin = (w, path = REC) => { const r = sh(w.origin, `git show main:${path}`); return r.code === 0 ? r.out : null }
const originSha = w => must(w.origin, 'git rev-parse main')
const pushAttempts = w => existsSync(join(w.origin, 'pushes.log')) ? readFileSync(join(w.origin, 'pushes.log'), 'utf8').split('\n').filter(Boolean).length : 0

// The scenarios take `run(dir)`: what to execute in the runner clone. Each returns null when it holds, or why it does not.
const SCENARIOS = {
  'rerun: the branch holds an earlier attempt\'s record': run => {
    const w = mkWorld(); upstream(w, { [REC]: R1 }, 'attempt 1 red record'); const res = run(runner(w, R2))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : onOrigin(w) !== R2 ? 'the branch does not hold this run\'s record byte for byte' : null
  },
  'normal: nothing else landed': run => {
    const w = mkWorld(); const res = run(runner(w, R2))
    if (res.code !== 0) return `exit ${res.code}: ${res.out.slice(-200)}`
    if (onOrigin(w) !== R2) return 'the branch does not hold this run\'s record byte for byte'
    const n = must(w.origin, `git rev-list --count ${w.base}..main`), msg = must(w.origin, 'git log -1 --format=%s main')
    return n !== '1' ? `${n} commits landed, want 1` : msg !== MSG ? `commit message ${JSON.stringify(msg)}` : null
  },
  'moved-tip: an unrelated commit is on the branch': run => {
    const w = mkWorld(); upstream(w, { 'docs/note.md': 'kept\n' }, 'an unrelated commit'); const res = run(runner(w, R2))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : onOrigin(w) !== R2 ? 'the branch does not hold this run\'s record' : onOrigin(w, 'docs/note.md') !== 'kept\n' ? 'the unrelated commit was lost' : null
  },
  'race: the first push is rejected': run => {
    const w = mkWorld(); rejectPushes(w, 1); const res = run(runner(w, R2))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : onOrigin(w) !== R2 ? 'the branch does not hold this run\'s record' : pushAttempts(w) < 2 ? `${pushAttempts(w)} push attempt(s): the rejection never forced a retry` : null
  },
  'nothing-new: the merge step wrote no record, and a newer one is on the branch': run => {
    const w = mkWorld(); upstream(w, { [REC]: R3 }, 'a newer record'); const before = originSha(w); const res = run(runner(w, R0))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : originSha(w) !== before ? 'the branch moved' : onOrigin(w) !== R3 ? 'the newer record was overwritten by the checkout\'s stale copy' : null
  },
  'identical: the branch already holds this record': run => {
    const w = mkWorld(); upstream(w, { [REC]: R2 }, 'an earlier attempt landed it'); const before = originSha(w); const res = run(runner(w, R2))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : originSha(w) !== before ? 'an empty or duplicate commit landed' : onOrigin(w) !== R2 ? 'the record changed' : null
  },
  'trigger: the trigger file is still on the branch': run => {
    const w = mkWorld({ trigger: true }); const res = run(runner(w, R2))
    return res.code !== 0 ? `exit ${res.code}: ${res.out.slice(-200)}` : onOrigin(w) !== R2 ? 'the branch does not hold this run\'s record' : onOrigin(w, TRIGGER) !== null ? 'the trigger file is still on the branch' : null
  },
  'fails-loud: every push is rejected': run => {
    const w = mkWorld(); rejectPushes(w, 999); const res = run(runner(w, R2))
    return res.code === 0 ? 'exit 0 although nothing landed' : !/FAIL/.test(res.out) ? 'no FAIL line' : onOrigin(w) !== R0 ? 'the branch changed' : null
  },
}
const judge = scriptPath => Object.entries(SCENARIOS).map(([name, fn]) => { let why; try { why = fn(dir => sh(dir, `bash ${JSON.stringify(scriptPath)} main`)) } catch (e) { why = String(e.message).split('\n')[0] } return { name, why } })

// The old step, literally (mutation-run.yml at 0152bca, GITHUB_REF_NAME written as main, the back-off scaled to 0).
const OLD_STEP = `git config user.email "claude@field.dev"
git config user.name "FIELD CI"
git rm -q --ignore-unmatch outbox/.trigger-mutation-run
git add outbox/mutation-latest.json 2>/dev/null || true
git diff --staged --quiet && exit 0
git commit -q -m "${MSG}"
for i in 1 2 3; do
  git pull -q --rebase -X theirs --autostash origin main && git push -q origin HEAD:main && break
  git rebase --abort 2>/dev/null || true
  sleep 0
done
git fetch -q origin main
git diff --quiet origin/main -- outbox/mutation-latest.json || { echo "FAIL: the record on main is not this run's record"; exit 1; }`

let failures = 0
const say = (ok, line) => { if (!ok) failures++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${line}`) }
try {
  // 1. the control
  {
    const w = mkWorld(); upstream(w, { [REC]: R1 }, 'attempt 1 red record'); const res = sh(runner(w, R2), OLD_STEP); const landed = onOrigin(w)
    let shape = 'unreadable'
    try { const j = JSON.parse(landed); shape = `ok ${j.ok}, header "${j.coverage}", ${j.records.length} records, ${new Set(j.records.map(r => r.id)).size} unique ids` } catch {}
    say(res.code === 0 && landed !== null && landed !== R2, `control: the old step exits ${res.code} and the branch does not hold the run's record (${shape})`)
  }
  // 2. the scenarios on the script as written
  const base = judge(SCRIPT)
  for (const { name, why } of base) say(why === null, `scenario  ${name}${why ? '  <- ' + why : ''}`)
  // 3. the mutants: a broken copy of the script must turn red the scenario that guards the broken property
  const src = readFileSync(SCRIPT, 'utf8')
  const MUTANTS = [
    ['no reset to the branch tip (commits on the run\'s old checkout)', '  git reset -q --hard "origin/$BRANCH"\n', '', 'rerun: the branch holds an earlier attempt\'s record'],
    ['the run\'s file is never copied back after the reset', '  cp "$KEEP" "$RECORD"\n', '', 'normal: nothing else landed'],
    ['the closing comparison cannot fail', '|| { echo "FAIL: the record on $BRANCH is not this run\'s record"; exit 1; }', '|| true', 'fails-loud: every push is rejected'],
    ['the trigger file is not removed', '  git rm -q --ignore-unmatch outbox/.trigger-mutation-run\n', '', 'trigger: the trigger file is still on the branch'],
    ['a stale checkout copy can overwrite a newer record', 'if [ ! -f "$RECORD" ] || { git cat-file -e "HEAD:$RECORD" 2>/dev/null && git show "HEAD:$RECORD" | cmp -s - "$RECORD"; }; then', 'if false; then', 'nothing-new: the merge step wrote no record, and a newer one is on the branch'],
    ['a rejected push is not retried', 'for i in 1 2 3; do', 'for i in 1; do', 'race: the first push is rejected'],
  ]
  let caught = 0
  for (const [label, find, replace, guard] of MUTANTS) {
    const n = src.split(find).length - 1
    if (n !== 1) { say(false, `mutant    ${label}  <- NOT APPLIED: the anchor occurs ${n} times, want exactly 1`); continue }
    const file = join(mkdtempSync(join(tmpdir(), 'proof-mutant-')), 'commit-mutation-record.sh'); roots.push(dirname(file)); writeFileSync(file, src.replace(find, () => replace))
    const red = judge(file).filter(r => r.why !== null).map(r => r.name)
    const ok = red.includes(guard); if (ok) caught++
    say(ok, `mutant    ${label}  ->  red: ${red.length ? red.map(n => n.split(':')[0]).join(', ') : 'NONE (NOT CAUGHT)'}${ok ? '' : `  (wanted ${guard.split(':')[0]})`}`)
  }
  // 4. the wiring. Everything above is about the script; the workflow is what runs. It must call that script exactly once and carry no git pull of its own, or a revert to the inline step
  // would leave this proof green while the defect came back.
  const CALL = 'bash scripts/commit-mutation-record.sh "${GITHUB_REF_NAME}"'
  const wiringWhy = text => { const calls = text.split(CALL).length - 1, pulls = (text.match(/git pull/g) ?? []).length; return calls === 1 && pulls === 0 ? null : `${calls} call(s) of the script, ${pulls} git pull(s)` }
  const wf = readFileSync(join(HERE, '..', '.github', 'workflows', 'mutation-run.yml'), 'utf8')
  const wiring = wiringWhy(wf)
  say(wiring === null, `wiring    mutation-run.yml calls the script once and carries no git pull${wiring ? '  <- ' + wiring : ''}`)
  const WIRING_MUTANTS = [
    ['the call is removed from the workflow', CALL, 'echo skipped'],
    ['the inline pull is back beside the call', CALL, CALL + '\n          git pull --rebase -X theirs --autostash origin "${GITHUB_REF_NAME}"'],
  ]
  let wcaught = 0
  for (const [label, find, replace] of WIRING_MUTANTS) {
    const n = wf.split(find).length - 1
    if (n !== 1) { say(false, `mutant    ${label}  <- NOT APPLIED: the anchor occurs ${n} times, want exactly 1`); continue }
    const why = wiringWhy(wf.replace(find, () => replace)); if (why !== null) wcaught++
    say(why !== null, `mutant    ${label}  ->  ${why ?? 'NOT CAUGHT'}`)
  }
  console.log(`\ncoverage: ${sh(HERE, 'git --version').out.trim()}; control 1 of 1; ${base.filter(r => r.why === null).length} of ${base.length} scenarios hold on the script (a depth-1 clone like actions/checkout's); ${caught} of ${MUTANTS.length} script mutants caught, each by the scenario that guards its property; wiring ${wiring === null ? 1 : 0} of 1 workflow, ${wcaught} of ${WIRING_MUTANTS.length} wiring mutants caught. NOT covered: any other git version, the runner's token and credential helper (the old step's, unchanged), a protected branch, two runs landing in the same instant beyond the one forced retry.`)
} finally { for (const r of roots) rmSync(r, { recursive: true, force: true }) }
if (failures) { console.error(`\n${failures} check(s) failed`); process.exit(1) }
console.log('commit-mutation-record proof: ok')
