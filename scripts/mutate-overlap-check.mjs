// Rule 90 for scripts/overlap-check.mjs (2026-12-10): each mutation breaks ONE condition in a copy of the checker, and the checker's own --self-test must go red. CAUGHT = exit 1 with a
// message on stderr; a crash or any other exit is a harness error, not a catch; an anchor that is missing or not unique applies nothing and stops the harness by name (a mutation that
// changes nothing proves nothing). The self-test drives real git in throwaway repositories, so this takes a few seconds per mutation.
import { readFileSync, writeFileSync, rmSync, mkdtempSync } from 'node:fs'
import { spawn, spawnSync } from 'node:child_process'
import { availableParallelism } from 'node:os'
import { join } from 'node:path'
import { tmpdir } from 'node:os'

const SRC = 'scripts/overlap-check.mjs'
const src = readFileSync(SRC, 'utf8')
const root = mkdtempSync(join(tmpdir(), 'mutate-overlap-check-'))
process.on('exit', () => rmSync(root, { recursive: true, force: true }))

const verdictOf = (status, stderr) => (status === 0 ? 'pass' : status === 1 && String(stderr).trim() !== '' ? 'red' : 'error')
const selfTest = file => { const r = spawnSync(process.execPath, [file, '--self-test'], { encoding: 'utf8', timeout: 120000 }); return verdictOf(r.status, r.stderr) }
const selfTestAsync = file => new Promise(done => {
  const c = spawn(process.execPath, [file, '--self-test'], { stdio: ['ignore', 'ignore', 'pipe'] })
  let err = ''; c.stderr.on('data', d => { err += d })
  const t = setTimeout(() => c.kill(), 120000)
  c.on('close', status => { clearTimeout(t); done(verdictOf(status, err)) })
})

const clean = join(root, 'clean.mjs'); writeFileSync(clean, src)
if (selfTest(clean) !== 'pass') { console.log('FAIL: the self-test is not green on an unmutated copy.'); process.exit(1) }
console.log('baseline: the self-test passes on an unmutated copy\n')

// [what is broken, anchor in the checker, replacement]
const M = [
  ['upstream OR mine is an overlap (union, not intersection)', "const both = intersect(theirs, mine)", "const both = [...new Set([...theirs, ...mine])]"],
  ['untracked files are not mine', "const mine = [...new Set([...tracked, ...untracked])]", "const mine = [...new Set([...tracked])]"],
  ['mine is read against HEAD, so a commit not yet pushed is invisible', "'-z', '--no-renames', base]).stdout)", "'-z', '--no-renames', 'HEAD']).stdout)"],
  ['upstream is read against HEAD, so my own unpushed commit is "theirs"', "'--no-renames', base, 'origin/main']).stdout)", "'--no-renames', 'HEAD', 'origin/main']).stdout)"],
  ['the base is origin/main itself, so nothing is ever upstream', "['merge-base', 'HEAD', 'origin/main']", "['merge-base', 'origin/main', 'origin/main']"],
  ['the fetch is skipped', "const fetched = git(cwd, ['fetch', '--quiet', 'origin', '+refs/heads/main:refs/remotes/origin/main'])", "const fetched = { status: 0 }"],
  ['a failed fetch is let through', "if (fetched.status !== 0) return fail(", "if (false) return fail("],
  ['no common commit is a pass', "if (baseOut.status !== 0) {", "if (baseOut.status !== 0) { return { ok: true, overlap: [], upstream: [], lines: ['overlap-check: PASS'] }"],
  ['a shallow clone is never called shallow', "git(cwd, ['rev-parse', '--is-shallow-repository']).stdout.trim() === 'true'", "false"],
  ['every clone is called shallow', "git(cwd, ['rev-parse', '--is-shallow-repository']).stdout.trim() === 'true'", "true"],
  ['an overlap does not fail the check', "return { ok: overlap.length === 0, overlap, upstream, lines }", "return { ok: true, overlap, upstream, lines }"],
  ['the command line always exits 0', "process.exit(r.ok ? 0 : 1)", "process.exit(0)"],
  ['the report omits the session', "[${c.session ? c.session.slice(0, 10) : 'no trailer'}]", "[]"],
  ['a commit with no trailer is named as a session', "c.session ? c.session.slice(0, 10) : 'no trailer'", "c.session ? c.session.slice(0, 10) : 'AAAAAAAAAA'"],
  ['the coverage line is not printed', "lines.push(`  compared ${theirs.length}", "[].push(`  compared ${theirs.length}"],
  ['a deleted file in this tree is not mine', "'-z', '--no-renames', base]).stdout)", "'-z', '--diff-filter=d', '--no-renames', base]).stdout)"],
  ['a rename upstream is read by its new name only', "'-z', '--no-renames', base, 'origin/main']", "'-z', base, 'origin/main']"],
  ['a rename here is read by its new name only', "'-z', '--no-renames', base]).stdout)", "'-z', base]).stdout)"],
  ['paths are split on newlines, not NULs', "String(text ?? '').split(NUL)", "String(text ?? '').split('\\n')"],
  ['a pathspec is read as a glob, so `[x].txt` also names `x.txt`', "['--literal-pathspecs', ...args]", "[...args]"],
  ['every upstream commit is blamed, not those that touched the file', "`${base}..origin/main`, '--', file]", "`${base}..origin/main`]"],
  ['the session id is not shortened in the summary', "k.slice(0, 10)", "k"],
  ['the session is not read out of the trailer', "/session_([A-Za-z0-9]+)/", "/sezzion_([A-Za-z0-9]+)/"],
  ['the work tree top is not used, so a subdirectory misaligns the two lists', "cwd = topOut.stdout.trim()", "cwd = cwd"],
  ['a directory outside any work tree is not refused', "if (topOut.status !== 0) return fail(", "if (false) return fail("],
]

const jobs = M.map(([what, find, replace], i) => {
  const n = src.split(find).length - 1
  if (n !== 1) { console.log(`HARNESS ERROR: the anchor for "${what}" occurs ${n} times, not once; nothing was mutated.`); process.exit(2) }
  const mutated = src.replace(find, () => replace)
  if (mutated === src) { console.log(`HARNESS ERROR: "${what}" changed nothing.`); process.exit(2) }
  const f = join(root, `m${i}.mjs`); writeFileSync(f, mutated)
  return [what, f]
})
// Independent scratch repositories per run, so they can overlap: a few at a time (the self-test is mostly git process start-up).
const results = new Array(jobs.length)
let next = 0
const worker = async () => { while (next < jobs.length) { const i = next++; results[i] = [jobs[i][0], await selfTestAsync(jobs[i][1])] } }
await Promise.all(Array.from({ length: Math.min(4, availableParallelism()) }, worker))

let notCaught = 0
for (const [what, v] of results) {
  console.log(`${v === 'red' ? 'CAUGHT    ' : v === 'pass' ? 'NOT CAUGHT' : 'ERROR     '}  ${what}`)
  if (v !== 'red') notCaught += 1
}
console.log(`\n${results.length - notCaught} of ${results.length} mutations caught (each against the checker's own --self-test)`)
process.exit(notCaught ? 1 : 0)
