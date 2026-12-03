#!/usr/bin/env node
// Proof for what scripts/mutation-check.mjs main() DOES: the exit status it returns and the lines and record it writes, run end to end against a fake compiler.
//
// WHY IT EXISTS (measured 2026-12-03 on the real engine, with a compiler crash injected in front of dotnet): when the entry that stops a run is the LAST one selected,
// `records.length === selected.length`, so main printed STOP, wrote `restoredClean: false` and exited 0, and the shard job stayed green. The engine's self-test cannot see that:
// it never runs main, which fixes the project root and the build command (`dotnet fable ...`). A pure function for the exit status (runExitStatus) is tested there; THIS proof is
// what stops the call site in main from being reverted to the old expression, and it covers the two print calls in main that no self-test reaches.
//
// HOW: copy mutation-check.mjs and mutation-lib.mjs into a scratch project (the engine's root is the parent of its own directory), give it a three-entry table and a `dotnet` shim
// that "compiles" one source file by copying it, and crashes on chosen invocations with the F# compiler's own message. The real main then runs on five situations. Each asserts the
// exit status, the printed lines and the record, and the source file's bytes afterwards.
//   MUTANTS: five broken copies of the engine. Each must turn the scenario that guards its property red, and each anchor must occur exactly once (a mutation that was not applied
//   is not a pass, Rule 90). The first is the old exit expression itself: the defect, run through the scenario that exposes it.
// Usage: node scripts/proof-engine-main.mjs
import { spawnSync } from 'node:child_process'
import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, chmodSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'

const HERE = dirname(fileURLToPath(import.meta.url))
const CHECK = readFileSync(join(HERE, 'mutation-check.mjs'), 'utf8')
const LIB = readFileSync(join(HERE, 'mutation-lib.mjs'), 'utf8')

// The fake project. Two rows guard the two lines of the source; the third entry changes the file without changing what any row says, so it survives by design.
const SRC = "const a = 'one'\nconst b = 'two'\nif (a !== 'one') { console.log('FAIL      row a'); process.exit(1) }\nif (b !== 'two') { console.log('FAIL      row b'); process.exit(1) }\nconsole.log('2/2 checks held')\n"
const TABLE = `export const MUTATIONS = [
  { id: 'm1', file: 'src/Fake.js', claim: 'a is one', find: "const a = 'one'", replace: "const a = 'ONE'" },
  { id: 'm2', file: 'src/Fake.js', claim: 'b is two', find: "const b = 'two'", replace: "const b = 'TWO'" },
  { id: 'm3', file: 'src/Fake.js', claim: 'a comment is defended (it is not)', find: "console.log('2/2 checks held')", replace: "console.log('2/2 checks held') // survives" },
]
`
// `dotnet fable src/Tonight.fsproj --outDir build` is the engine's build command. This shim counts the invocations (1 is the baseline build, then a mutated build and a restore build
// for each entry) and crashes the ones SHIM_CRASH names: a number is that invocation only, `N+` is every invocation from N on (so the proof does not depend on how many attempts
// the engine allows). Anything else "compiles": the source file is copied to the one file the suite runs.
const SHIM = `#!/usr/bin/env bash
if [ "$1" != "fable" ]; then echo "unexpected dotnet call: $*" >&2; exit 2; fi
n=$(( $(cat "$SHIM_COUNT_FILE" 2>/dev/null || echo 0) + 1 )); echo $n > "$SHIM_COUNT_FILE"
for t in $SHIM_CRASH; do
  case "$t" in
    *+) [ "$n" -ge "\${t%+}" ] && crash=1;;
    *)  [ "$n" -eq "$t" ] && crash=1;;
  esac
done
if [ -n "$crash" ]; then
  echo "error FSHARP: internal error: Object reference not set to an instance of an object. (code 193)"
  echo "   at FSharp.Compiler.Proof in proof.fs:line $n"
  exit 1
fi
mkdir -p build && cp src/Fake.js build/VerifyMain.js
`

const roots = []
/** A scratch project with `check` and `lib` as the engine's two files, and the real main run in it. Returns what it did. */
const runMain = ({ check = CHECK, lib = LIB }, { ids, crash = '' }) => {
  const root = mkdtempSync(join(tmpdir(), 'proof-engine-')); roots.push(root)
  for (const d of ['scripts', 'src', 'bin']) mkdirSync(join(root, d))
  writeFileSync(join(root, 'scripts', 'mutation-check.mjs'), check)
  writeFileSync(join(root, 'scripts', 'mutation-lib.mjs'), lib)
  writeFileSync(join(root, 'scripts', 'mutations.mjs'), TABLE)
  writeFileSync(join(root, 'src', 'Fake.js'), SRC)
  writeFileSync(join(root, 'bin', 'dotnet'), SHIM); chmodSync(join(root, 'bin', 'dotnet'), 0o755)
  const env = { ...process.env, PATH: `${join(root, 'bin')}:${process.env.PATH}`, SHIM_COUNT_FILE: join(root, 'count'), SHIM_CRASH: crash }
  const r = spawnSync('node', ['scripts/mutation-check.mjs', '--ids', ids, '--out', 'rec.json'], { cwd: root, env, encoding: 'utf8' })
  let rec = null; try { rec = JSON.parse(readFileSync(join(root, 'rec.json'), 'utf8')) } catch {}
  return { code: r.status, out: (r.stdout ?? '') + (r.stderr ?? ''), rec, srcBack: readFileSync(join(root, 'src', 'Fake.js'), 'utf8') === SRC }
}

const SCENARIOS = {
  'clean: two entries caught, the tree restored clean after each': files => {
    const r = runMain(files, { ids: 'm1,m2' })
    return r.code !== 0 ? `exit ${r.code}: ${r.out.slice(-200)}` : r.rec?.records?.length !== 2 ? 'the record does not hold two entries' : !r.rec.records.every(x => x.verdict === 'CAUGHT' && x.restoredClean === true) ? 'an entry is not CAUGHT and restored clean' : /STOP/.test(r.out) ? 'STOP was printed' : !r.srcBack ? 'the source file changed' : null
  },
  'last-entry stop: the restore build of the LAST selected entry crashes on every attempt': files => {
    const r = runMain(files, { ids: 'm1,m2', crash: '5+' })   // 1 baseline; m1: 2 mutated, 3 restore; m2: 4 mutated, 5 and on restore
    const last = r.rec?.records?.[1]
    return r.code !== 1 ? `exit ${r.code}, want 1: a stop on the last selected entry must not exit 0` : r.rec?.records?.length !== 2 ? 'the record does not hold both entries (the stop must be ON the last one)' : last?.restoredClean !== false ? 'the last entry is not recorded as not restored clean' : !(last.restoreAttempts > 1) ? 'restoreAttempts is not recorded' : !r.out.includes('STOP: after m2 the tree is not provably clean') ? 'no STOP line for m2' : !/attempt 1: error FSHARP: internal error/.test(r.out) ? 'the STOP line does not carry what the compiler said' : !r.srcBack ? 'the source file changed' : null
  },
  'mid-run stop: the restore build of the FIRST entry crashes on every attempt': files => {
    const r = runMain(files, { ids: 'm1,m2', crash: '3+' })
    return r.code !== 1 ? `exit ${r.code}, want 1` : r.rec?.records?.length !== 1 ? `the record holds ${r.rec?.records?.length} entries, want 1: the run must not carry on from a tree it cannot show is clean` : !r.out.includes('STOP: after m1') ? 'no STOP line for m1' : /\bm2\b/.test(r.out) ? 'm2 was run or named after the stop' : !r.srcBack ? 'the source file changed' : null
  },
  'survivor: a mutation the suite does not catch': files => {
    const r = runMain(files, { ids: 'm3' })
    return r.code !== 1 ? `exit ${r.code}, want 1` : r.rec?.records?.[0]?.verdict !== 'SURVIVED' ? `verdict ${r.rec?.records?.[0]?.verdict}, want SURVIVED` : r.rec.records[0].restoredClean !== true ? 'the tree was not restored clean' : /STOP/.test(r.out) ? 'STOP was printed for a clean tree' : null
  },
  'recovered crash: the first build of a mutation crashes once and is retried': files => {
    const r = runMain(files, { ids: 'm1', crash: '2' })
    const line = r.out.split('\n').find(l => /^CAUGHT\s+m1\b/.test(l)) ?? ''
    return r.code !== 0 ? `exit ${r.code}, want 0: a crash the harness absorbed is not a failure` : !line.includes('[compiler crash retried: mutated build 2 attempts]') ? `the entry's own line says nothing about the retry: ${JSON.stringify(line)}` : r.rec?.records?.[0]?.buildCrashes?.length !== 1 ? 'buildCrashes does not hold the one crash' : r.rec.records[0].restoredClean !== true ? 'the tree was not restored clean' : null
  },
}
const judge = files => Object.entries(SCENARIOS).map(([name, fn]) => { let why; try { why = fn(files) } catch (e) { why = String(e.message).split('\n')[0] } return { name, why } })

let failures = 0
const say = (ok, line) => { if (!ok) failures++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${line}`) }
try {
  // 1. the scenarios on the engine as written
  const base = judge({})
  for (const { name, why } of base) say(why === null, `scenario  ${name}${why ? '  <- ' + why : ''}`)
  // 2. the mutants: a broken copy of the engine must turn red the scenario that guards the broken property, and must still pass the clean scenario (so it broke one thing, not everything)
  const guardOf = prefix => Object.keys(SCENARIOS).find(n => n.startsWith(prefix))
  const MUTANTS = [
    ['the old exit expression, which cannot see a stop on the last entry (the defect itself)', 'check', 'process.exit(runExitStatus(records, selected.length))', 'process.exit(bad.length || records.length !== selected.length ? 1 : 0)', 'last-entry stop'],
    ['the exit status ignores a tree that was not restored clean', 'lib', '!GOOD.has(r.verdict) || r.restoredClean === false)', '!GOOD.has(r.verdict))', 'last-entry stop'],
    ['the STOP line is not printed', 'check', 'console.error(stopLine(m.id, rec)); break', 'break', 'last-entry stop'],
    ['the run carries on after a stop', 'check', 'console.error(stopLine(m.id, rec)); break', 'console.error(stopLine(m.id, rec))', 'mid-run stop'],
    ['the retry note is not printed on the entry\'s line', 'check', "${rec.note ? '  ' + rec.note : ''}${retryNote(rec)}", "${rec.note ? '  ' + rec.note : ''}", 'recovered crash'],
  ]
  let caught = 0
  for (const [label, which, find, replace, guardPrefix] of MUTANTS) {
    const text = which === 'check' ? CHECK : LIB
    const n = text.split(find).length - 1
    if (n !== 1) { say(false, `mutant    ${label}  <- NOT APPLIED: the anchor occurs ${n} times, want exactly 1`); continue }
    const broken = text.replace(find, () => replace)
    const files = which === 'check' ? { check: broken } : { lib: broken }
    const guard = guardOf(guardPrefix), clean = guardOf('clean')
    const why = SCENARIOS[guard](files), cleanWhy = SCENARIOS[clean](files)
    const ok = why !== null && cleanWhy === null; if (ok) caught++
    say(ok, `mutant    ${label}  ->  ${why === null ? 'NOT CAUGHT (the guard scenario still passes)' : `red on "${guardPrefix}": ${why.slice(0, 90)}`}${why !== null && cleanWhy !== null ? `  | BUT the clean scenario also failed: ${cleanWhy.slice(0, 80)}` : ''}`)
  }
  console.log(`\ncoverage: ${base.filter(r => r.why === null).length} of ${base.length} scenarios hold on the engine's real main, run end to end against a fake compiler (a shim in front of dotnet that copies one file and crashes on chosen invocations); ${caught} of ${MUTANTS.length} mutants caught, each by the scenario that guards its property and with the clean scenario still green, each anchor unique and applied. NOT covered: the real F# compiler's crash text, the suite's real rows, the runner.`)
} finally { for (const r of roots) rmSync(r, { recursive: true, force: true }) }
if (failures) { console.error(`\n${failures} check(s) failed`); process.exit(1) }
console.log('engine main proof: ok')
