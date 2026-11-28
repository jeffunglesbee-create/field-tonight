#!/usr/bin/env node
// Does a commit pair its source change with an outbox entry? (CLAUDE.md: "Every governed commit pairs source with an outbox entry".)
// Ported in design from field-laboratory's scripts/staged-outbox-check.mjs. Three independent deliveries of ONE predicate, because the laboratory measured an
// opt-in guard going uninstalled for a whole session:
//   1. .githooks/pre-commit  (installed by `npm ci` through scripts/install-hooks.mjs)         --staged
//   2. a Claude Code PreToolUse hook (.claude/settings.json -> scripts/hook-staged-outbox.sh)  --staged
//   3. verify.yml, over every commit in the push (needs no install at all)                     --range <before>..<after>
// Source is src/, scripts/ and site/. An outbox entry is any file under outbox/ in the SAME commit.
// An explicit exemption: a commit message containing `[no-outbox: <reason>]` with a non-empty reason (visible in history, never silent). The pre-commit stage cannot read the
// message, so there the override is `git commit --no-verify` plus the same marker in the message, which delivery 3 then accepts.
//
// Usage: node scripts/staged-outbox-check.mjs --staged | --range A..B | --self-test
import { execSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'

const SOURCE = /^(src\/|scripts\/|site\/)/
const OUTBOX = /^outbox\//
const EXEMPT = /\[no-outbox:\s*\S[^\]]*\]/

/** Pure. `files`: paths in one commit. `message`: that commit's message ('' where unknown). */
export const isViolation = (files, message = '') =>
  files.some(f => SOURCE.test(f)) && !files.some(f => OUTBOX.test(f)) && !EXEMPT.test(message)

/** Pure. The commits of a range that violate: `commits` is [{sha, files, message}]. */
export const violators = commits => commits.filter(c => isViolation(c.files, c.message))

const sh = cmd => execSync(cmd, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 })
const lines = text => text.split('\n').map(s => s.trim()).filter(Boolean)

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (g !== w) bad.push(`${n}: got ${g} want ${w}`) }
  eq('source without outbox is a violation', isViolation(['src/Desk.fs']), true)
  eq('source WITH outbox is not', isViolation(['src/Desk.fs', 'outbox/note.md']), false)
  eq('outbox alone is not', isViolation(['outbox/note.md']), false)
  eq('docs alone is not', isViolation(['docs/x.md', 'CLAUDE.md']), false)
  eq('scripts/ counts as source', isViolation(['scripts/foo.mjs']), true)
  eq('site/ counts as source (it is the page)', isViolation(['site/index.html']), true)
  eq('a workflow alone is not source', isViolation(['.github/workflows/x.yml']), false)
  eq('nothing changed is not a violation', isViolation([]), false)
  eq('a trigger file under outbox/ pairs', isViolation(['scripts/a.mjs', 'outbox/.trigger-x']), false)
  eq('an exemption with a reason passes', isViolation(['src/A.fs'], 'fix\n\n[no-outbox: typo in a comment]'), false)
  eq('an exemption with NO reason does not', isViolation(['src/A.fs'], '[no-outbox: ]'), true)
  eq('the bare word without the bracketed form does not', isViolation(['src/A.fs'], 'no-outbox'), true)
  eq('a path that only contains src/ in the middle is not source', isViolation(['docs/src/x.md']), false)
  eq('a path that only contains outbox/ in the middle is not an outbox entry', isViolation(['src/A.fs', 'docs/outbox/x.md']), true)
  eq('violators names only the bad commits', JSON.stringify(violators([{ sha: 'a', files: ['src/A.fs'], message: '' }, { sha: 'b', files: ['src/A.fs', 'outbox/x.md'], message: '' }]).map(c => c.sha)), '["a"]')
  const n0 = bad.length; eq('MUST-FAIL', isViolation(['src/A.fs']), false)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('staged-outbox-check self-test: ok (the deliberately wrong expectation was refused)')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const arg = name => (process.argv.includes(name) ? process.argv[process.argv.indexOf(name) + 1] : null)
  if (process.argv.includes('--self-test')) selfTest()
  else if (process.argv.includes('--staged')) {
    const staged = lines(sh('git diff --cached --name-only'))
    if (!isViolation(staged)) { console.log(`ok: ${staged.length} staged path(s), source is paired or absent`); process.exit(0) }
    console.error('staged source with no outbox entry:\n\n' + staged.filter(f => SOURCE.test(f)).map(f => '  ' + f).join('\n'))
    console.error('\nStage an outbox/ entry that says what was verified and what was not, or split the source out of this commit.\nTo override deliberately: git commit --no-verify, with `[no-outbox: <reason>]` in the message (the CI check accepts that marker and nothing else).')
    process.exit(1)
  } else if (arg('--range')) {
    const range = arg('--range')
    const [before] = range.split('..')
    if (/^0+$/.test(before)) { console.log(`range ${range}: no base commit (a new branch or a first push): not checked`); process.exit(0) }
    const shas = lines(sh(`git rev-list --reverse ${range}`))
    const commits = shas.map(sha => ({ sha, files: lines(sh(`git diff-tree --no-commit-id --name-only -r --root ${sha}`)), message: sh(`git log -1 --format=%B ${sha}`) }))
    const bad = violators(commits)
    console.log(`checked ${commits.length} of ${commits.length} commit(s) in ${range}: ${bad.length} source commit(s) without an outbox entry`)
    for (const c of bad) console.error(`  ${c.sha.slice(0, 7)} ${c.files.filter(f => SOURCE.test(f)).slice(0, 4).join(', ')}`)
    process.exit(bad.length ? 1 : 0)
  } else { console.error('usage: --staged | --range A..B | --self-test'); process.exit(2) }
}
