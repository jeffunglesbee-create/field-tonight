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
export const isCompilerCrash = output => /internal error: Object reference not set|FableError|System\.NullReferenceException/.test(String(output))

/** The names of the red rows in the suite's output: FAIL (the predicate did not hold) and NO TEETH (it also held on the input that must fail). Both are red. */
export const failingRows = output =>
  String(output).split('\n').map(l => l.replace(/\x1b\[[0-9;]*m/g, '')).filter(l => /^(FAIL|NO TEETH)\s/.test(l)).map(l => l.replace(/^(FAIL|NO TEETH)\s+/, '').trim()).filter(n => !HARNESS_ROWS.has(n))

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
