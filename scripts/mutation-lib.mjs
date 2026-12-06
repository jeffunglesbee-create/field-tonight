// Pure parts of the mutation harness (no filesystem, no processes), so scripts/mutation-check.mjs --self-test can break each one on purpose.
// Ported in design from field-laboratory's scripts/mutation-lib.mjs; this is a smaller engine (no watch builder, no crash-safe lock files), see CLAUDE.md.
import { createHash } from 'node:crypto'

export const sha = data => createHash('sha256').update(data).digest('hex')

/** How many times `find` occurs in `source`. An empty `find` matches everywhere, so it is refused as 0 here and by applyOnce. */
export const anchorCount = (source, find) => (find === '' ? 0 : source.split(find).length - 1)

/** The source with `find` replaced, ONLY if it occurs exactly once and the replacement differs. Throws otherwise: a mutation that is not applied must never be reported as a result. */
export const applyOnce = (source, find, replace) => {
  const n = anchorCount(source, find)
  if (n !== 1) throw new Error(`anchor occurs ${n} times (must be exactly 1)`)
  if (find === replace) throw new Error('the replacement equals the anchor: nothing would be mutated')
  const at = source.indexOf(find)
  return source.slice(0, at) + replace + source.slice(at + find.length)
}

/** The harness's own self-test rows (src/VerifyMain.fs, phase 1) are red BY DESIGN: `broken` prints FAIL and `toothless` prints NO TEETH. */
export const HARNESS_ROWS = new Set(['broken', 'toothless'])

/** The Fable compiler crashed in 1 of 400 builds in field-laboratory (a null reference inside the compiler, not an F# error in the source): a build that says so is retried once. */
/** `at FSharp.Compiler.` is a stack frame of the compiler's OWN code: it appears in a build's output only when the compiler itself threw, never in an F# error about the source. Added 2026-12-06 because two restore builds in `mutation-run` 47600276194 (shards 14/21 and 20/21) failed with a crash whose recorded head was only that frame (`PhasedDiagnostic.FormatCore`, `CompilerDiagnostics.fs:line 2000`) and no "internal error" line, so the old pattern did not match, no retry happened (`restoreAttempts` 1) and each run stopped (docs/CC-CMD-2026-12-03-mutation-compiler-crash-evidence.md, Task 2 rule (b)). */
export const isCompilerCrash = output => /internal error: Object reference not set|FableError|System\.NullReferenceException|\bat FSharp\.Compiler\./.test(String(output))

/** The first thing worth reading in a failed build's output: the line that carries the compiler's crash and the two after it, else the first error line, else the first line; on one line,
 *  at most 300 characters. Kept for every failed attempt, because a crash kept only as its stack frames cannot be told from any other failure (the 2026-12-02 stop recorded two frames and no message). */
export const failureHead = output => {
  const lines = String(output).replace(/\x1b\[[0-9;]*m/g, '').split('\n').map(l => l.trim()).filter(l => l !== '')
  const at = lines.findIndex(l => isCompilerCrash(l))
  const picked = at >= 0 ? lines.slice(at, at + 3) : [lines.find(l => /error/i.test(l)) ?? lines[0]]
  return picked[0] === undefined ? null : picked.join(' | ').slice(0, 300)
}

/** What the log says next to an entry whose build needed more than one attempt. The harness retries a compiler crash without a word; a retry nobody sees is a crash nobody counts. */
export const retryNote = rec => {
  const said = []
  if (rec.buildAttempts > 1) said.push(`mutated build ${rec.buildAttempts} attempts`)
  if (rec.restoreAttempts > 1) said.push(`restore build ${rec.restoreAttempts} attempts`)
  return said.length ? `  [compiler crash retried: ${said.join('; ')}]` : ''
}

/** The line a run stops on, with what the failed restore build said, attempt by attempt (the 2026-12-02 stop printed neither). The first line is what the logs and the docs search for. */
export const stopLine = (id, rec) => {
  const n = rec.notClean ?? {}
  const heads = rec.restoreCrashes ?? []
  return `STOP: after ${id} the tree is not provably clean (source or compiled output differs from the baseline): restore build ${n.rebuilt ? 'built' : 'FAILED'} after ${rec.restoreAttempts ?? 1} attempt(s), source back ${n.sourceBack}, output back ${n.digestBack}${heads.map((h, i) => `\n  attempt ${i + 1}: ${h ?? '(no output)'}`).join('')}`
}

/** The names of the red rows in the suite's output: FAIL (the predicate did not hold) and NO TEETH (it also held on the input that must fail). Both are red. */
export const failingRows = output =>
  String(output).split('\n').map(l => l.replace(/\x1b\[[0-9;]*m/g, '')).filter(l => /^(FAIL|NO TEETH|THREW)\s/.test(l)).map(l => l.replace(/^(FAIL|NO TEETH|THREW)\s+/, '').trim()).filter(n => !HARNESS_ROWS.has(n))

/** The verdict for one mutation. Pure.
 *  built:        the compile succeeded
 *  digestChanged: the compiled output differs from the baseline (the mutation reached what the suite runs)
 *  exitCode / failing: the suite's result
 *  caughtBy:     optional substring a failing row must carry (the check must object for the stated reason) */
export const verdictOf = ({ built, compilerError, expectCompileError, digestChanged, exitCode, failing, caughtBy }) => {
  if (!built) return expectCompileError && compilerError ? 'COMPILER-CAUGHT' : 'DOES-NOT-COMPILE'
  if (expectCompileError) return 'EXPECTED-COMPILE-ERROR-BUT-BUILT'
  if (!digestChanged) return 'NOT-IN-BUILD'
  if (failing.length === 0) return exitCode === 0 ? 'SURVIVED' : 'CRASHED'
  if (caughtBy && !failing.some(n => n.includes(caughtBy))) return 'CAUGHT-WRONG-ROW'
  return 'CAUGHT'
}

/** Verdicts that mean "the suite defends this claim". Everything else is a failure of the table or of the suite. */
export const GOOD = new Set(['CAUGHT', 'COMPILER-CAUGHT'])

/** The exit status of a run, 1 or 0. 1 when any entry's verdict is not good, when the run stopped before every selected entry ran, or when ANY entry left the tree not restored clean.
 *  The last clause is the one the count cannot see: a stop on the LAST selected entry leaves `records.length === selectedCount`, so until 2026-12-03 the engine printed STOP, wrote
 *  `restoredClean: false` and exited 0 (measured on the real engine with a compiler crash injected). The merge applies this same rule to the same records (mergeShards: notGood),
 *  so a shard's own job and the merge agree about what a pass is. */
export const runExitStatus = (records, selectedCount) =>
  records.some(r => !GOOD.has(r.verdict) || r.restoredClean === false) || records.length !== selectedCount ? 1 : 0

/** Every id in exactly one of n shards (positions i-1, i-1+n, ...). */
export const shardOf = (ids, i, n) => ids.filter((_, k) => k % n === i - 1)
export const parseShard = text => {
  const m = /^(\d+)\/(\d+)$/.exec(text ?? '')
  if (!m || Number(m[1]) < 1 || Number(m[1]) > Number(m[2])) throw new Error(`bad --shard ${text}: want i/n with 1 <= i <= n`)
  return { i: Number(m[1]), n: Number(m[2]) }
}

/** What a restart must do about a marker left by a killed run. */
export const planHeal = (marker, currentSha) => (marker == null ? 'nothing' : currentSha === marker.originalSha ? 'clear-marker' : 'restore-from-backup')

/** The coverage line (Rule 91): the denominator is printed with the result. */
export const coverageLine = (ran, tableSize, shardText) =>
  `checked ${ran} of ${tableSize} mutations in the table${shardText ? ` (shard ${shardText})` : ''}; the laboratory's table has 2,276, of which this one carries only the entries that target the F# suite of modules this site ships`
