// Mutation testing for the F# suite: break one claim in one source file on purpose and require the suite to go red.
// A check that has only ever passed has proven nothing (Rule 90). Ported in design from field-laboratory's scripts/mutation-check.mjs, much smaller:
// one compile per mutation with `dotnet fable`, no watch builder, no lock files. See scripts/mutation-lib.mjs for the pure parts and the self-test.
//
// What each mutation proves, in order, and the verdict that says where it stopped:
//   ANCHOR-STALE         the anchor is not in the file exactly once: nothing was mutated, nothing is reported as caught
//   DOES-NOT-COMPILE     the mutation broke the build (a table bug, unless the entry says it expects a compile error)
//   NOT-IN-BUILD         it compiled, but the compiled output is byte-identical to the baseline: the suite ran the OLD code (the stale-build trap in CLAUDE.md)
//   SURVIVED             the suite stayed green: the table says a claim is defended and nothing defends it
//   CAUGHT-WRONG-ROW     it went red, but not on the row the entry names
//   CAUGHT               it went red (on the named row, when `caughtBy` is given)
// After EVERY mutation the file is restored, rebuilt, and the compiled output must equal the baseline digest again; if not, the run stops: it will not carry on from
// a tree it cannot show is clean.
//
// Usage: node scripts/mutation-check.mjs [--only id] [--ids a,b] [--shard i/n] [--out file] | --anchors | --list-ids | --heal | --self-test
import { spawnSync } from 'node:child_process'
import { readFileSync, writeFileSync, mkdirSync, rmSync, existsSync, readdirSync, mkdtempSync, copyFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { sha, anchorCount, applyOnce, failingRows, isCompilerCrash, failureHead, retryNote, stopLine, HARNESS_ROWS, verdictOf, GOOD, runExitStatus, shardOf, parseShard, planHeal, coverageLine } from './mutation-lib.mjs'

const HERE = dirname(fileURLToPath(import.meta.url))
const ROOT = resolve(HERE, '..')
const argv = process.argv.slice(2)
const flag = name => (argv.includes(name) ? argv[argv.indexOf(name) + 1] : null)

const run = (ctx, cmd) => {
  const r = spawnSync(cmd, { shell: true, cwd: ctx.root, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 })
  return { status: r.status, out: (r.stdout ?? '') + (r.stderr ?? '') }
}

/** The build, repeated once when the compiler itself crashed (and only then): an F# error in the mutated source is a verdict, a compiler crash is noise. */
const BUILD_ATTEMPTS = 3   // measured 2026-12-01: the compiler's "internal error: Object reference not set" (SDK 10.0.404 on the runners) crashed one shard's RESTORE rebuild twice running; one retry was not enough
const build = ctx => {
  let r = run(ctx, ctx.buildCmd), attempts = 1
  const heads = []   // what each FAILED attempt said (failureHead), in order: all the evidence a retried or failed build leaves behind
  // After a compiler crash the incremental output may be partial, so each retry starts from an empty output directory (a full compile) rather than trusting what is left.
  while (r.status !== 0 && isCompilerCrash(r.out) && attempts < BUILD_ATTEMPTS) { heads.push(failureHead(r.out)); attempts++; rmSync(join(ctx.root, ctx.outDir), { recursive: true, force: true }); r = run(ctx, ctx.buildCmd) }
  if (r.status !== 0) heads.push(failureHead(r.out))
  return { ...r, retried: attempts > 1, attempts, heads }
}

const digestDir = (ctx) => {
  const dir = join(ctx.root, ctx.outDir)
  if (!existsSync(dir)) return null
  const files = readdirSync(dir).filter(f => f.endsWith('.js')).sort()
  return sha(files.map(f => f + '\0' + sha(readFileSync(join(dir, f)))).join('\n'))
}

/** Apply one mutation, build, run the suite, restore, rebuild, confirm clean. Returns the record. `ctx` names the root, the build and test commands and the output directory. */
export const runMutation = (ctx, m) => {
  const path = join(ctx.root, m.file)
  const original = readFileSync(path, 'utf8')
  const rec = { id: m.id, file: m.file, claim: m.claim, origin: m.origin ?? null }
  let mutated
  try { mutated = applyOnce(original, m.find, m.replace) } catch (e) { return { ...rec, verdict: 'ANCHOR-STALE', note: String(e.message) } }
  mkdirSync(ctx.stateDir, { recursive: true })
  writeFileSync(join(ctx.stateDir, 'active.json'), JSON.stringify({ id: m.id, file: m.file, originalSha: sha(original) }))
  writeFileSync(join(ctx.stateDir, 'backup'), original)
  let restored = false
  const restore = () => { if (!restored) { writeFileSync(path, original); restored = true } }
  try {
    writeFileSync(path, mutated)
    const b = build(ctx)
    const built = b.status === 0
    const digestChanged = built && digestDir(ctx) !== ctx.baseline
    let t = { status: null, out: '' }
    if (built && digestChanged) t = run(ctx, ctx.testCmd)
    const failing = failingRows(t.out)
    const compilerError = !built && /error (FS|FABLE)|error FSHARP/i.test(b.out)
    Object.assign(rec, { verdict: verdictOf({ built, compilerError, expectCompileError: m.expectCompileError === true, digestChanged, exitCode: t.status, failing, caughtBy: m.caughtBy }), failingRows: failing.slice(0, 5), failingCount: failing.length })
    if (b.retried) { rec.buildRetried = true; rec.buildAttempts = b.attempts; rec.buildCrashes = b.heads }
    if (rec.verdict === 'CRASHED') rec.crashTail = t.out.slice(-800)
    if (!built) rec.buildNote = b.out.split('\n').filter(l => /error/i.test(l)).slice(0, 2).join(' | ').slice(0, 300)
  } finally { restore() }
  const r = build(ctx)
  const sourceBack = readFileSync(path, 'utf8') === original
  const digestBack = digestDir(ctx) === ctx.baseline
  const clean = r.status === 0 && digestBack && sourceBack
  rec.restoredClean = clean
  if (r.retried || r.status !== 0) { rec.restoreAttempts = r.attempts; rec.restoreCrashes = r.heads }   // the restore build is retried like the mutated one; until 2026-12-03 nothing said so
  if (!clean) rec.notClean = { rebuilt: r.status === 0, sourceBack, digestBack, tail: r.out.split('\n').filter(l => /error/i.test(l)).slice(0, 2).join(' | ').slice(0, 300) }
  rmSync(join(ctx.stateDir, 'active.json'), { force: true })
  return rec
}

/** Undo what a killed run left applied. */
export const heal = ctx => {
  const marker = join(ctx.stateDir, 'active.json')
  if (!existsSync(marker)) return 'nothing to heal'
  const m = JSON.parse(readFileSync(marker, 'utf8'))
  const path = join(ctx.root, m.file)
  const plan = planHeal(m, sha(readFileSync(path)))
  if (plan === 'restore-from-backup') writeFileSync(path, readFileSync(join(ctx.stateDir, 'backup')))
  rmSync(marker, { force: true })
  return `${plan}: ${m.file} (${m.id})`
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  // pure parts
  eq('anchor count', anchorCount('aXbXc', 'X'), 2)
  eq('empty anchor matches nothing', anchorCount('abc', ''), 0)
  eq('applyOnce replaces the one occurrence', applyOnce('a-b', '-', '+'), 'a+b')
  for (const [name, f] of [['two occurrences', () => applyOnce('a-b-c', '-', '+')], ['no occurrence', () => applyOnce('abc', '-', '+')], ['no-op replacement', () => applyOnce('a-b', '-', '-')]]) {
    let threw = false; try { f() } catch { threw = true }
    if (!threw) bad.push(`applyOnce must refuse: ${name}`)
  }
  eq('NO TEETH rows are red too, the harness self-test rows are not', failingRows('NO TEETH  toothless\nFAIL      broken\nNO TEETH  a real row\nPASS  x'), ['a real row'])
  eq('a THREW row is red too: a predicate that raised is a failing row, so its mutation is CAUGHT and not CRASHED (2026-12-06)', failingRows('THREW     a raising row\n          → the predicate raised an exception instead of answering: boom\nPASS  x'), ['a raising row'])
  eq('a crash that leaves only the compiler\'s own stack frame is recognised, an ordinary stack line is not (2026-12-06)', [isCompilerCrash('at FSharp.Compiler.CompilerDiagnostics.PhasedDiagnostic.FormatCore(PhasedDiagnostic x, Boolean flattenErrors, Boolean suggestNames) in /home/dev/Projects/fsharp/src/Compiler/Driver/CompilerDiagnostics.fs:line 2000'), isCompilerCrash('error FS0001: type mismatch\n   at Tonight.Suite.all() in src/Suite.fs:line 12')], [true, false])
  eq('a compiler crash is recognised, an F# error is not', [isCompilerCrash('error FSHARP: internal error: Object reference not set to an instance of an object. (code 193)'), isCompilerCrash('error FS0001: type mismatch')], [true, false])
  // what a failed build leaves as evidence (2026-12-02: a restore build crashed and the record kept two stack frames and no message)
  const crashOut = 'Fable: starting\nerror FSHARP: internal error: Object reference not set to an instance of an object. (code 193)\n   at FSharp.Compiler.A in a.fs:line 1\n   at FSharp.Compiler.B in b.fs:line 2\n   at FSharp.Compiler.C in c.fs:line 3'
  eq('failureHead keeps the crash line and the two lines after it', failureHead(crashOut), 'error FSHARP: internal error: Object reference not set to an instance of an object. (code 193) | at FSharp.Compiler.A in a.fs:line 1 | at FSharp.Compiler.B in b.fs:line 2')
  eq('failureHead of an ordinary failure is its first error line', failureHead('restoring\nerror FS0001: type mismatch\nmore'), 'error FS0001: type mismatch')
  eq('failureHead of nothing is null', failureHead(''), null)
  eq('failureHead is at most 300 characters and drops colour codes', [failureHead('error FS0001: ' + 'x'.repeat(500)).length, failureHead('\x1b[31merror FS0001: red\x1b[0m')], [300, 'error FS0001: red'])
  eq('retryNote says nothing about a build that needed one attempt', [retryNote({ buildAttempts: 1, restoreAttempts: 1 }), retryNote({})], ['', ''])
  eq('retryNote names the build that was retried', [retryNote({ buildAttempts: 2 }), retryNote({ restoreAttempts: 3 }), retryNote({ buildAttempts: 2, restoreAttempts: 2 })], ['  [compiler crash retried: mutated build 2 attempts]', '  [compiler crash retried: restore build 3 attempts]', '  [compiler crash retried: mutated build 2 attempts; restore build 2 attempts]'])
  const stop = stopLine('x', { restoreAttempts: 3, restoreCrashes: ['h1', 'h2', null], notClean: { rebuilt: false, sourceBack: true, digestBack: false } })
  eq('stopLine starts with the line the logs and docs search for', stop.startsWith('STOP: after x the tree is not provably clean (source or compiled output differs from the baseline)'), true)
  eq('stopLine says the restore build failed, after how many attempts, and what each said', [/restore build FAILED after 3 attempt\(s\)/.test(stop), stop.includes('attempt 1: h1'), stop.includes('attempt 3: (no output)')], [true, true, true])
  eq('failing rows skip broken and colour codes', failingRows('PASS  a\nFAIL      broken\n\x1b[31mFAIL\x1b[0m      row one\nFAIL  row two\n3/5'), ['row one', 'row two'])
  const base = { built: true, digestChanged: true, exitCode: 1, failing: ['r'] }
  eq('caught', verdictOf(base), 'CAUGHT')
  eq('survived', verdictOf({ ...base, exitCode: 0, failing: [] }), 'SURVIVED')
  eq('stale build is NOT-IN-BUILD, never SURVIVED', verdictOf({ ...base, digestChanged: false, exitCode: 0, failing: [] }), 'NOT-IN-BUILD')
  eq('does not compile', verdictOf({ built: false, compilerError: true }), 'DOES-NOT-COMPILE')
  eq('compile error expected and given', verdictOf({ built: false, compilerError: true, expectCompileError: true }), 'COMPILER-CAUGHT')
  eq('red for the wrong reason', verdictOf({ ...base, failing: ['other row'], caughtBy: 'named' }), 'CAUGHT-WRONG-ROW')
  eq('red for the named reason', verdictOf({ ...base, failing: ['the named row'], caughtBy: 'named' }), 'CAUGHT')
  eq('a crash with no failing row is not a catch', verdictOf({ ...base, failing: [] }), 'CRASHED')
  eq('only CAUGHT and COMPILER-CAUGHT are good', [...GOOD].sort(), ['CAUGHT', 'COMPILER-CAUGHT'])
  // the exit status of a run (2026-12-03: a stop on the LAST selected entry left records.length === selected.length, and the engine printed STOP, wrote restoredClean false, and exited 0)
  const good = id => ({ id, verdict: 'CAUGHT', restoredClean: true })
  eq('runExitStatus: every selected entry caught and restored clean is 0', runExitStatus([good('a'), good('b')], 2), 0)
  eq('runExitStatus: an entry that was not caught is 1', runExitStatus([good('a'), { ...good('b'), verdict: 'SURVIVED' }], 2), 1)
  eq('runExitStatus: a run that stopped before every selected entry ran is 1', runExitStatus([good('a')], 2), 1)
  eq('runExitStatus: a tree not restored clean is 1, on the only entry, the last one and the first', [runExitStatus([{ ...good('a'), restoredClean: false }], 1), runExitStatus([good('a'), { ...good('b'), restoredClean: false }], 2), runExitStatus([{ ...good('a'), restoredClean: false }, good('b')], 2)], [1, 1, 1])   // the lone entry is what a reversed test cannot satisfy: with a clean neighbour, flagging the neighbour looks the same
  eq('shards cover every id once', [1, 2, 3].flatMap(i => shardOf(['a', 'b', 'c', 'd', 'e'], i, 3)).sort(), ['a', 'b', 'c', 'd', 'e'])
  eq('heal plan: clean', planHeal({ originalSha: 'x' }, 'x'), 'clear-marker')
  eq('heal plan: mutated', planHeal({ originalSha: 'x' }, 'y'), 'restore-from-backup')
  // the engine, on a scratch directory: a one-file "source", a "build" that copies it, a "suite" that goes red when the copy says BAD
  const dir = mkdtempSync(join(tmpdir(), 'mut-selftest-'))
  try {
    mkdirSync(join(dir, 'out'), { recursive: true })
    writeFileSync(join(dir, 'src.txt'), 'alpha beta gamma\n')
    writeFileSync(join(dir, 'build.mjs'), "import {copyFileSync} from 'node:fs'; copyFileSync('src.txt','out/x.js')\n")
    writeFileSync(join(dir, 'suite.mjs'), "import {readFileSync} from 'node:fs'; const t=readFileSync('out/x.js','utf8'); if(t.includes('BAD')){console.log('FAIL      the BAD row');process.exit(1)} console.log('1/1 checks held')\n")
    const ctx = { root: dir, outDir: 'out', stateDir: join(dir, '.state'), buildCmd: 'node build.mjs', testCmd: 'node suite.mjs', baseline: null }
    run(ctx, ctx.buildCmd); ctx.baseline = digestDir(ctx)
    const before = readFileSync(join(dir, 'src.txt'), 'utf8')
    const entry = (id, find, replace, extra = {}) => ({ id, file: 'src.txt', claim: id, find, replace, ...extra })
    const r1 = runMutation(ctx, entry('caught', 'beta', 'BAD'))
    const r2 = runMutation(ctx, entry('survives', 'alpha', 'omega'))
    const r3 = runMutation(ctx, entry('stale', 'nowhere', 'x'))
    const r4 = runMutation(ctx, entry('wrong-row', 'gamma', 'BAD', { caughtBy: 'some other row' }))
    eq('engine: a breaking mutation is CAUGHT', r1.verdict, 'CAUGHT')
    eq('engine: a harmless mutation SURVIVED', r2.verdict, 'SURVIVED')
    eq('engine: a missing anchor is ANCHOR-STALE and mutates nothing', r3.verdict, 'ANCHOR-STALE')
    eq('engine: red on the wrong row is named', r4.verdict, 'CAUGHT-WRONG-ROW')
    eq('engine: every record says the tree was restored clean', [r1, r2, r4].map(r => r.restoredClean), [true, true, true])
    eq('engine: the source is byte-identical afterwards', readFileSync(join(dir, 'src.txt'), 'utf8'), before)
    // a build that crashes on chosen invocations (counted from the mutation's first build): what a retried or a failed build leaves behind, for the mutated build and for the restore build
    writeFileSync(join(dir, 'build-flaky.mjs'), [
      "import { readFileSync, writeFileSync, copyFileSync, mkdirSync } from 'node:fs'",
      "const plan = JSON.parse(readFileSync('crash-plan.json', 'utf8'))",
      "const on = plan.on",
      "const n = Number(readFileSync('count.txt', 'utf8')) + 1",
      "writeFileSync('count.txt', String(n))",
      "if (on.includes(n)) { if (!plan.framesOnly) console.log('error FSHARP: internal error: Object reference not set to an instance of an object. (code 193)'); console.log('   at FSharp.Compiler.Fake in nowhere.fs:line ' + n); process.exit(1) }",
      "mkdirSync('out', { recursive: true }); copyFileSync('src.txt', 'out/x.js')", ''].join('\n'))
    const flaky = (crashOn, framesOnly = false) => { writeFileSync(join(dir, 'crash-plan.json'), JSON.stringify({ on: crashOn, framesOnly })); writeFileSync(join(dir, 'count.txt'), '0'); return { ...ctx, buildCmd: 'node build-flaky.mjs' } }
    const rA = runMutation(flaky([1]), entry('mutated-build-crashes-once', 'beta', 'BAD'))
    eq('crash evidence: a mutated build that crashed once is retried, and says so', [rA.verdict, rA.buildRetried, rA.buildAttempts, rA.buildCrashes?.length, /internal error/.test(rA.buildCrashes?.[0] ?? ''), rA.restoredClean, rA.restoreAttempts], ['CAUGHT', true, 2, 1, true, true, undefined])
    const rB = runMutation(flaky([2]), entry('restore-build-crashes-once', 'beta', 'BAD'))
    eq('crash evidence: a restore build that crashed once is retried, and says so', [rB.verdict, rB.buildRetried, rB.restoreAttempts, rB.restoreCrashes?.length, /internal error/.test(rB.restoreCrashes?.[0] ?? ''), rB.restoredClean], ['CAUGHT', undefined, 2, 1, true, true])
    const rD = runMutation(flaky([2], true), entry('restore-build-crash-leaves-only-stack-frames', 'beta', 'BAD'))   // the 2026-12-06 shape: the compiler's own stack frame and no "internal error" line
    eq('crash evidence: a restore build whose crash leaves only the compiler\'s own stack frames is retried and recovers (it was not, and the run stopped)', [rD.verdict, rD.restoreAttempts, rD.restoreCrashes?.length, rD.restoredClean, /at FSharp\.Compiler\./.test(rD.restoreCrashes?.[0] ?? '')], ['CAUGHT', 2, 1, true, true])
    const rC = runMutation(flaky(Array.from({ length: BUILD_ATTEMPTS }, (_, i) => i + 2)), entry('restore-build-crashes-every-attempt', 'beta', 'BAD'))   // invocation 1 is the mutated build; the restore build crashes on every attempt it is allowed
    eq('crash evidence: a restore build that crashes on every attempt keeps every attempt\'s head and is not clean', [rC.restoredClean, rC.restoreAttempts, rC.restoreCrashes?.length, (rC.restoreCrashes ?? []).every(h => /internal error/.test(h ?? '')), rC.notClean?.rebuilt, rC.notClean?.sourceBack, stopLine('c', rC).includes(`attempt ${BUILD_ATTEMPTS}: `)], [false, BUILD_ATTEMPTS, BUILD_ATTEMPTS, true, false, true, true])
    eq('crash evidence: the source is byte-identical even when the restore build never succeeded', readFileSync(join(dir, 'src.txt'), 'utf8'), before)
    mkdirSync(join(dir, 'out'), { recursive: true }); run(ctx, ctx.buildCmd)   // the failed restore left no output; whatever runs after this expects the baseline's
    // a killed run: marker left behind with the file still mutated
    mkdirSync(ctx.stateDir, { recursive: true })
    writeFileSync(join(ctx.stateDir, 'backup'), before); writeFileSync(join(dir, 'src.txt'), 'BAD')
    writeFileSync(join(ctx.stateDir, 'active.json'), JSON.stringify({ id: 'k', file: 'src.txt', originalSha: sha(before) }))
    heal(ctx)
    eq('engine: --heal restores a killed run\'s file', readFileSync(join(dir, 'src.txt'), 'utf8'), before)
    // Rule 90: a wrong expectation must be refused, or this self-test cannot fail
    const n0 = bad.length; eq('MUST-FAIL', r2.verdict, 'CAUGHT')
    if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  } finally { rmSync(dir, { recursive: true, force: true }) }
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('mutation-check self-test: ok (the deliberately wrong expectation was refused)')
}

const main = async () => {
  const { MUTATIONS } = await import('./mutations.mjs')
  const ctx = { root: ROOT, outDir: 'build', stateDir: join(ROOT, '.mutation-state'), buildCmd: 'dotnet fable src/Tonight.fsproj --outDir build', testCmd: 'node build/VerifyMain.js', baseline: null }
  const ids = MUTATIONS.map(m => m.id)
  if (new Set(ids).size !== ids.length) { console.error('duplicate mutation ids'); process.exit(2) }
  if (argv.includes('--list-ids')) { console.log(JSON.stringify(ids)); return }
  if (argv.includes('--heal')) { console.log(heal(ctx)); return }
  if (argv.includes('--anchors')) {
    const stale = MUTATIONS.filter(m => anchorCount(readFileSync(join(ROOT, m.file), 'utf8'), m.find) !== 1)
    console.log(`checked ${MUTATIONS.length} of ${MUTATIONS.length} anchors: ${stale.length} not exactly once${stale.length ? ': ' + stale.map(m => m.id).join(', ') : ''}`)
    process.exit(stale.length ? 1 : 0)
  }
  console.log(heal(ctx))
  const shard = flag('--shard') ? parseShard(flag('--shard')) : null
  let selected = MUTATIONS
  if (flag('--only')) selected = MUTATIONS.filter(m => m.id === flag('--only'))
  else if (flag('--ids')) selected = flag('--ids').split(',').map(id => MUTATIONS.find(m => m.id === id) ?? (() => { throw new Error('unknown id ' + id) })())
  else if (shard) selected = shardOf(ids, shard.i, shard.n).map(id => MUTATIONS.find(m => m.id === id))
  if (selected.length === 0) { console.error('no mutation selected'); process.exit(2) }
  // the baseline: a clean build, and a suite that is green. A red baseline makes every mutation look caught.
  const b0 = build(ctx)
  if (b0.status !== 0) { console.error('BASELINE DOES NOT BUILD\n' + b0.out.slice(-1500)); process.exit(2) }
  ctx.baseline = digestDir(ctx)
  const t0 = run(ctx, ctx.testCmd)
  if (t0.status !== 0 || failingRows(t0.out).length) { console.error('BASELINE SUITE IS RED: every mutation would look caught\n' + t0.out.slice(-1500)); process.exit(2) }
  const records = []
  const stop = signal => { console.error(`\n${signal}: healing before exit`); console.error(heal(ctx)); process.exit(130) }
  process.on('SIGINT', () => stop('SIGINT')); process.on('SIGTERM', () => stop('SIGTERM'))
  for (const m of selected) {
    const t = Date.now()
    const rec = runMutation(ctx, m)
    rec.seconds = Math.round((Date.now() - t) / 1000)
    records.push(rec)
    console.log(`${rec.verdict.padEnd(18)} ${m.id}${rec.failingCount ? `  (${rec.failingCount} row${rec.failingCount === 1 ? '' : 's'}: ${rec.failingRows[0]})` : ''}${rec.note ? '  ' + rec.note : ''}${retryNote(rec)}`)
    if (!rec.restoredClean) { console.error(stopLine(m.id, rec)); break }
  }
  const tally = {}
  for (const r of records) tally[r.verdict] = (tally[r.verdict] ?? 0) + 1
  const bad = records.filter(r => !GOOD.has(r.verdict))
  const out = { generated_at: new Date().toISOString(), tally, notGood: bad.map(r => ({ id: r.id, verdict: r.verdict, note: r.note ?? r.buildNote ?? null })), coverage: coverageLine(records.length, MUTATIONS.length, flag('--shard')), records }
  const outFile = flag('--out') ?? 'outbox/mutation-latest.json'
  mkdirSync(dirname(resolve(ROOT, outFile)), { recursive: true })
  writeFileSync(resolve(ROOT, outFile), JSON.stringify(out, null, 2) + '\n')
  console.log(JSON.stringify(tally), '\n' + out.coverage)
  process.exit(runExitStatus(records, selected.length))
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (argv.includes('--self-test')) selfTest()
  else main().catch(e => { console.error(e); process.exit(2) })
}
