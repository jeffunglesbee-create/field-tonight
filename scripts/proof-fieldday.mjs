// Compile the violation: passing a raw string (such as a UTC date string) to `LiveFeed.feedPath`
// instead of an opaque `FieldDay.FieldDay` must be a compile ERROR (FS0001).
//
// Modeled directly on scripts/proof-fs0025.mjs (Rule 90 unique anchor + --self-test + SIGINT/SIGTERM restore).
//
// Usage: node scripts/proof-fieldday.mjs --self-test | node scripts/proof-fieldday.mjs
import { readFileSync, writeFileSync, copyFileSync, existsSync, unlinkSync } from 'node:fs'
import { execSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')
const FILE = join(root, 'src/Program.fs')
const BACKUP = FILE + '.proof-fieldday-backup'
export const ANCHOR = 'LiveFeed.feedPath key etDay'
export const INJECTED = 'LiveFeed.feedPath key "2026-11-28"'

/** Apply the injection. Returns { text } or { notApplied } naming why. Pure. */
export const inject = source => {
  const n = source.split(ANCHOR).length - 1
  if (n !== 1) return { notApplied: `the anchor occurs ${n} times, not exactly once` }
  const text = source.replace(ANCHOR, INJECTED)
  return text === source ? { notApplied: 'the injection did not change the file' } : { text }
}

/** Judge the compiler's output for the injected file. Pure. */
export const verdictOf = (exitCode, output) => {
  if (exitCode === 0) return 'NOT-REFUSED: the build SUCCEEDED with a raw string passed as FieldDay'
  return /error FS0001:/.test(output) ? 'REFUSED' : `FAILED-FOR-ANOTHER-REASON: no "error FS0001" in the output`
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)}, want ${JSON.stringify(w)}`) }
  const src = `let x = ${ANCHOR}\n`
  eq('inject changes the file', inject(src).text?.includes('"2026-11-28"'), true)
  eq('no anchor is NOT APPLIED', typeof inject('let x = 1\n').notApplied, 'string')
  eq('two anchors is NOT APPLIED', typeof inject(src + src).notApplied, 'string')
  eq('a build that succeeds is NOT-REFUSED', verdictOf(0, '').startsWith('NOT-REFUSED'), true)
  eq('a build that fails with FS0001 is REFUSED', verdictOf(1, "Program.fs(400,1): error FS0001: This expression was expected to have type 'FieldDay' but here has type 'string'"), 'REFUSED')
  eq('a build that fails for another reason is not credited', verdictOf(1, 'error FS0039: not defined').startsWith('FAILED-FOR-ANOTHER-REASON'), true)
  const n0 = bad.length; eq('MUST-FAIL', verdictOf(0, ''), 'REFUSED')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('proof-fieldday self-test: ok (the deliberately wrong expectation was refused)')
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
  console.log(`injected raw UTC string into LiveFeed.feedPath; dotnet build exit ${code}: ${verdict}`)
  process.exit(verdict === 'REFUSED' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.argv.includes('--self-test') ? selfTest() : main()
