#!/usr/bin/env node
// No workflow may commit its record in a way that can LOSE it while the run shows green. Two patterns did, both found 2026-12-01 (see scripts/commit-record.sh):
//   1. `git add <paths> 2>/dev/null || true`  (an unmatched path makes git add stage NOTHING, and `|| true` hides it)
//   2. `git merge-base --is-ancestor HEAD ...` as the check that a push landed (it passes in the middle of a conflicted rebase)
// Usage: node scripts/check-record-commits.mjs [--self-test]
import { readFileSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { join, dirname } from 'node:path'

export const PATTERNS = [
  // TWO OR MORE paths, or a glob: that is the shape that lost a record. A single explicit path with a hidden error only means that file is missing, which a workflow's own
  // result step already reports (mutation-run.yml), so it is left alone rather than flagged on a guess.
  { id: 'git-add-hidden', re: /git add\s+(?:[^\s|&;]+\s+[^\s|&;]+|[^\s|&;]*\*[^\s|&;]*)[^\n]*2>\/dev\/null\s*\|\|\s*true/, why: 'git add of several paths or a glob with a hidden error stages nothing when any one is unmatched; use scripts/commit-record.sh' },
  { id: 'ancestor-as-landed', re: /git merge-base --is-ancestor HEAD/, why: 'an ancestor check passes mid-conflict; compare the record on the branch instead (scripts/commit-record.sh)' },
]

/** Pure: the offences in one workflow's text. Comment lines are ignored (a comment may NAME the pattern it replaced). */
export const offences = text =>
  text.split('\n').map((line, i) => ({ line: i + 1, text: line })).filter(l => !/^\s*#/.test(l.text))
    .flatMap(l => PATTERNS.filter(p => p.re.test(l.text)).map(p => ({ id: p.id, line: l.line, why: p.why })))

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  eq('the hidden git add is found', offences('          git add outbox/a.json outbox/b-*.png 2>/dev/null || true').map(o => o.id), ['git-add-hidden'])
  eq('an ancestor check as the landing check is found', offences('          git merge-base --is-ancestor HEAD "origin/${GITHUB_REF_NAME}" || exit 1').map(o => o.id), ['ancestor-as-landed'])
  eq('a glob with hidden errors is found', offences('git add outbox/shot-*.png 2>/dev/null || true').map(o => o.id), ['git-add-hidden'])
  eq('ONE explicit path with a hidden error is left alone', offences('          git add outbox/mutation-latest.json 2>/dev/null || true').length, 0)
  eq('a git add whose errors are SHOWN is fine', offences('          git add outbox/a.json').length, 0)
  eq('a comment naming the pattern is not an offence', offences('  # was: git add a b 2>/dev/null || true').length, 0)
  eq('the shared script call is fine', offences('          bash scripts/commit-record.sh "msg" "t" "m"').length, 0)
  eq('the line number is reported', offences('a\nb\ngit add x y 2>/dev/null || true')[0].line, 3)
  const n0 = bad.length; eq('MUST-FAIL', offences('git add x y 2>/dev/null || true').length, 0)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('check-record-commits self-test: ok (the deliberately wrong expectation was refused)')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else {
    const dir = join(dirname(fileURLToPath(import.meta.url)), '..', '.github', 'workflows')
    const files = readdirSync(dir).filter(f => /\.ya?ml$/.test(f))
    const found = files.flatMap(f => offences(readFileSync(join(dir, f), 'utf8')).map(o => ({ file: f, ...o })))
    for (const o of found) console.error(`${o.file}:${o.line}  ${o.id}: ${o.why}`)
    console.log(`checked ${files.length} of ${files.length} workflow files: ${found.length} offence(s)`)
    process.exit(found.length ? 1 : 0)
  }
}
