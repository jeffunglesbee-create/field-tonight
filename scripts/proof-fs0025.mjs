// Compile the violation (the laboratory's method, in its smallest form): a claim the type system makes is proven by injecting the violation and
// requiring the compiler's OWN error.
//
// THE CLAIM: adding a case to `Liveness` without handling it everywhere is a compile ERROR, not a warning. Measured 2026-11-27: under
// `dotnet fable` (the compile that ships the page) FS0025 is only a warning and the build exits 0; under `dotnet build` it is `error FS0025`
// because of <WarningsAsErrors> in src/Tonight.fsproj. This script runs the second, and the verify workflow's "no F# warnings" step covers
// the first. Both are needed, and this is what notices if either lapses.
//
// RULE 90 (the harness asserts its own anchor): the injection must find its anchor EXACTLY ONCE and must change the file, or the result is
// NOT APPLIED and the exit is non-zero. A "proof" that mutated nothing and reported a pass is worse than none.
//
// The file is restored in a `finally`, and again from a backup copy if the process is killed mid-run (SIGINT/SIGTERM), because a stranded
// mutation in a source file is the failure the laboratory's `--heal` mode exists for.
//
// Usage: node scripts/proof-fs0025.mjs --self-test | node scripts/proof-fs0025.mjs
import { readFileSync, writeFileSync, copyFileSync, existsSync, unlinkSync } from 'node:fs'
import { execSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const FILE = join(root, 'src/LiveSources.fs')
const BACKUP = FILE + '.proof-backup'
export const ANCHOR = 'type Liveness =\n    | Live\n'
export const INJECTED = 'type Liveness =\n    | Live\n    | Suspended\n'

/** Apply the injection. Returns { text } or { notApplied } naming why. Pure. */
export const inject = source => {
  const n = source.split(ANCHOR).length - 1
  if (n !== 1) return { notApplied: `the anchor occurs ${n} times, not exactly once` }
  const text = source.replace(ANCHOR, INJECTED)
  return text === source ? { notApplied: 'the injection did not change the file' } : { text }
}

/** Judge the compiler's output for the injected file. Pure. */
export const verdictOf = (exitCode, output) => {
  if (exitCode === 0) return 'NOT-REFUSED: the build SUCCEEDED with an unhandled case'
  return /error FS0025:/.test(output) ? 'REFUSED' : `FAILED-FOR-ANOTHER-REASON: no "error FS0025" in the output`
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)}, want ${JSON.stringify(w)}`) }
  const src = `module X\n\n${ANCHOR}    | UnknownWord of word: string\n`
  eq('inject changes the file', inject(src).text?.includes('| Suspended'), true)
  eq('no anchor is NOT APPLIED', typeof inject('module X\n').notApplied, 'string')
  eq('two anchors is NOT APPLIED', typeof inject(src + src).notApplied, 'string')
  eq('a build that succeeds is NOT-REFUSED', verdictOf(0, '').startsWith('NOT-REFUSED'), true)
  eq('a build that fails with FS0025 is REFUSED', verdictOf(1, 'x.fs(1,1): error FS0025: Incomplete pattern matches'), 'REFUSED')
  eq('a build that fails for another reason is not credited', verdictOf(1, 'error FS0039: not defined').startsWith('FAILED-FOR-ANOTHER-REASON'), true)
  const n0 = bad.length; eq('MUST-FAIL', verdictOf(0, ''), 'REFUSED')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('proof-fs0025 self-test: ok (the deliberately wrong expectation was refused)')
}

const restore = () => { if (existsSync(BACKUP)) { copyFileSync(BACKUP, FILE); unlinkSync(BACKUP) } }

const main = () => {
  if (existsSync(BACKUP)) { console.error(`a stranded backup exists (${BACKUP}): restoring it first`); restore() }
  const original = readFileSync(FILE, 'utf8')
  const applied = inject(original)
  if (applied.notApplied) { console.log(`NOT APPLIED: ${applied.notApplied}`); process.exit(2) }
  copyFileSync(FILE, BACKUP)
  for (const sig of ['SIGINT', 'SIGTERM']) process.on(sig, () => { restore(); process.exit(130) })
  let code = 0, out = ''
  try {
    writeFileSync(FILE, applied.text)
    try { out = execSync('dotnet build src/Tonight.fsproj --no-restore -clp:NoSummary', { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }) }
    catch (e) { code = e.status ?? 1; out = String(e.stdout ?? '') + String(e.stderr ?? '') }
  } finally { restore() }
  const verdict = verdictOf(code, out)
  console.log(`injected \`| Suspended\` into Liveness without handling it; dotnet build exit ${code}: ${verdict}`)
  console.log('checked 1 claim (an unhandled case is a compile error under dotnet build); NOT checked here: the same under dotnet fable (a warning, by measurement)')
  process.exit(verdict === 'REFUSED' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.argv.includes('--self-test') ? selfTest() : main()
