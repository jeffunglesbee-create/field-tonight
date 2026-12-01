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
import { sha, anchorCount, applyOnce, failingRows, isCompilerCrash, HARNESS_ROWS, verdictOf, GOOD, shardOf, parseShard, planHeal, coverageLine } from './mutation-lib.mjs'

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
  // After a compiler crash the incremental output may be partial, so each retry starts from an empty output directory (a full compile) rather than trusting what is left.
  while (r.status !== 0 && isCompilerCrash(r.out) && attempts < BUILD_ATTEMPTS) { attempts++; rmSync(join(ctx.root, ctx.outDir), { recursive: true, force: true }); r = run(ctx, ctx.buildCmd) }
  return { ...r, retried: attempts > 1, attempts }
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
    if (b.retried) { rec.buildRetried = true; rec.buildAttempts = b.attempts }
    if (rec.verdict === 'CRASHED') rec.crashTail = t.out.slice(-800)
    if (!built) rec.buildNote = b.out.split('\n').filter(l => /error/i.test(l)).slice(0, 2).join(' | ').slice(0, 300)
  } finally { restore() }
  const r = build(ctx)
  const sourceBack = readFileSync(path, 'utf8') === original
  const digestBack = digestDir(ctx) === ctx.baseline
  const clean = r.status === 0 && digestBack && sourceBack
  rec.restoredClean = clean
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
  eq('a compiler crash is recognised, an F# error is not', [isCompilerCrash('error FSHARP: internal error: Object reference not set to an instance of an object. (code 193)'), isCompilerCrash('error FS0001: type mismatch')], [true, false])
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
    console.log(`${rec.verdict.padEnd(18)} ${m.id}${rec.failingCount ? `  (${rec.failingCount} row${rec.failingCount === 1 ? '' : 's'}: ${rec.failingRows[0]})` : ''}${rec.note ? '  ' + rec.note : ''}`)
    if (!rec.restoredClean) { console.error(`STOP: after ${m.id} the tree is not provably clean (source or compiled output differs from the baseline)`); break }
  }
  const tally = {}
  for (const r of records) tally[r.verdict] = (tally[r.verdict] ?? 0) + 1
  const bad = records.filter(r => !GOOD.has(r.verdict))
  const out = { generated_at: new Date().toISOString(), tally, notGood: bad.map(r => ({ id: r.id, verdict: r.verdict, note: r.note ?? r.buildNote ?? null })), coverage: coverageLine(records.length, MUTATIONS.length, flag('--shard')), records }
  const outFile = flag('--out') ?? 'outbox/mutation-latest.json'
  mkdirSync(dirname(resolve(ROOT, outFile)), { recursive: true })
  writeFileSync(resolve(ROOT, outFile), JSON.stringify(out, null, 2) + '\n')
  console.log(JSON.stringify(tally), '\n' + out.coverage)
  process.exit(bad.length || records.length !== selected.length ? 1 : 0)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (argv.includes('--self-test')) selfTest()
  else main().catch(e => { console.error(e); process.exit(2) })
}
