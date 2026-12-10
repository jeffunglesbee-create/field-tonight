#!/usr/bin/env node
// The confidence gate (CLAUDE.md: "do not commit unless confidence >= 95, else report verbatim and stop"), mechanised.
// Ported in design from field-laboratory's scripts/confidence.mjs, which is 1,700 lines with its rows; this is the part this repository has rows for.
//
// IT IS A CONJUNCTION, NOT AN AVERAGE. Every row must pass; the percentage is printed because the ceremony asks for a number and it decides nothing.
// The laboratory scored `earned / possible` until 2026-08-10, and that was a hole that grew quietly: every row ADDED made the next failure cheaper, until ten of
// seventeen rows could fail alone and still clear 95. An average lets a passing majority vote a real defect through; none of these rows is a matter of degree.
//
// THE SCORE IS EARNED, NOT ASSERTED. Every row runs a real command and takes its result from the exit code. A model asked to score its own work will produce a
// number, and the number is free. `--record` writes outbox/confidence-latest.json (HEAD sha, whether the tree was dirty, every row's result) so a commit message can cite
// a run instead of a figure typed by hand.
//
// MODES. (default) every row, browser included. `--quick` skips the rows that need a browser or the .NET build and reports them NOT APPLICABLE; a quick run is never a pass
// (the laboratory's rule: a mode that did not run a row cannot certify it).
//
// Usage: node scripts/confidence.mjs [--quick] [--record] | --self-test
import { spawnSync, execSync } from 'node:child_process'
import { existsSync, readFileSync, writeFileSync, mkdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

export const BAR = 95

/** The rows. `needs`: 'dotnet' | 'browser' | null. `points`: all equal on purpose; the conjunction, not the weights, decides. */
export const ROWS = [
  { id: 'tree-not-mutated', name: 'no killed mutation run left the tree mutated', needs: null, cmd: '! test -e .mutation-state/active.json' },
  { id: 'no-session-overlap', name: 'no file this tree changes was also changed on origin/main by another commit since they last shared one (fetches origin; no answer is a fail)', needs: null, cmd: 'node scripts/overlap-check.mjs --self-test && node scripts/overlap-check.mjs' },
  { id: 'build', name: 'the page builds (dotnet fable + build-site)', needs: 'dotnet', cmd: 'npm run build' },
  { id: 'no-warnings', name: 'the F# project compiles with no warning', needs: 'dotnet', cmd: "set -o pipefail; dotnet build src/Tonight.fsproj --no-restore 2>&1 | tee /tmp/gate-build.txt | tail -1; ! grep -qE 'warning (FS|NU)[0-9]+' /tmp/gate-build.txt" },
  { id: 'scaffold', name: "the scaffold's properties hold", needs: null, cmd: 'node scripts/check-scaffold.mjs --self-test && node scripts/check-scaffold.mjs' },
  { id: 'poll-governance', name: 'the live-score poll stays the only timer and holds every 2026-11-11/26 condition', needs: null, cmd: 'node scripts/check-live-score-poll.mjs --self-test && node scripts/check-live-score-poll.mjs' },
  { id: 'forecast-pull-only', name: 'the EPL forecast stays pull-only with no market divergence wording', needs: null, cmd: 'node scripts/check-forecast-pull-only.mjs --self-test && node scripts/check-forecast-pull-only.mjs' },
  { id: 'suite', name: 'the F# suite: every row holds', needs: 'dotnet', cmd: 'node build/VerifyMain.js && node scripts/fa-cup-ids-verify.mjs --check' },
  { id: 'fs0025', name: 'an unhandled case is a compile error (compile the violation)', needs: 'dotnet', cmd: 'node scripts/proof-fs0025.mjs --self-test && node scripts/proof-fs0025.mjs' },
  { id: 'fieldday', name: 'a raw string cannot be passed as FieldDay (compile the violation)', needs: 'dotnet', cmd: 'node scripts/proof-fieldday.mjs --self-test && node scripts/proof-fieldday.mjs' },
  { id: 'harness-self-tests', name: "the checkers' own logic (mutation engine and its main, merge, the record's commit step, outbox pairing, probes, this gate, the NFL recent-EPA builder)", needs: null,
    cmd: 'node scripts/mutation-check.mjs --self-test && node scripts/mutation-merge.mjs --self-test && node scripts/proof-commit-record.mjs && node scripts/proof-engine-main.mjs && node scripts/staged-outbox-check.mjs --self-test && node scripts/tonight-deployed-probe.mjs --self-test && node scripts/tint-census.mjs --self-test && node scripts/generate-team-ids.mjs --self-test && node scripts/generate-team-ids.mjs --check && node scripts/mutate-team-ids.mjs && node scripts/overlap-check.mjs --self-test && node scripts/mutate-overlap-check.mjs && node scripts/tonight-poll-probe.mjs --self-test && node scripts/tonight-college-dossier-probe.mjs --self-test && node scripts/tonight-seriea-dossier-probe.mjs --self-test && node scripts/tonight-standings-lines-probe.mjs --self-test && node scripts/capture-summary.mjs --self-test && node scripts/soccer-words-probe.mjs --self-test && node scripts/subset-fixture.mjs --self-test && node scripts/confidence.mjs --self-test && python3 scripts/test-team-epa-recent.py' },
  { id: 'mutation-anchors', name: 'every mutation anchor still occurs exactly once', needs: null, cmd: 'node scripts/mutation-check.mjs --anchors' },
  { id: 'mutation-record', name: 'the latest mutation run covers every id in the current table and caught them all', needs: null, cmd: 'node scripts/mutation-record-check.mjs' },
  { id: 'outbox-pairing', name: 'the staged change pairs source with an outbox entry', needs: null, cmd: 'node scripts/staged-outbox-check.mjs --staged' },
  { id: 'page-in-a-browser', name: 'the page in a real browser against a mocked relay', needs: 'browser', cmd: 'node scripts/render-check.mjs --self-test && node scripts/render-check.mjs' },
]

/** Pure. `results`: [{id, outcome: 'pass'|'fail'|'n/a'}]. A conjunction: pass only if every row passed, and nothing was not-applicable. */
export const scoreOf = results => {
  const total = results.length
  const passed = results.filter(r => r.outcome === 'pass').length
  const failed = results.filter(r => r.outcome === 'fail').map(r => r.id)
  const notApplicable = results.filter(r => r.outcome === 'n/a').map(r => r.id)
  const percent = total === 0 ? 0 : Math.round((100 * passed) / total)
  const pass = total > 0 && failed.length === 0 && notApplicable.length === 0
  return { total, passed, failed, notApplicable, percent, pass, atOrAboveBar: percent >= BAR }
}

/** Pure. Which rows a mode runs. A skipped row is `n/a`, never a pass. */
export const planFor = (rows, { quick, haveDotnet = true, haveBrowser = true }) =>
  rows.map(r => ({ ...r, run: !(quick && r.needs) && !(r.needs === 'dotnet' && !haveDotnet) && !(r.needs === 'browser' && !haveBrowser) }))

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const res = (...o) => o.map((outcome, i) => ({ id: 'r' + i, outcome }))
  eq('all pass is a pass', scoreOf(res('pass', 'pass', 'pass')).pass, true)
  eq('one failure is NOT a pass, however many others pass', scoreOf(res(...Array(40).fill('pass'), 'fail')).pass, false)
  // the laboratory's hole: with enough rows the PERCENTAGE clears the bar while a row fails. The conjunction must still refuse.
  const big = scoreOf(res(...Array(40).fill('pass'), 'fail'))
  eq('...even when the percentage is above the bar (97%)', [big.atOrAboveBar, big.pass], [true, false])
  eq('a not-applicable row is never a pass', scoreOf(res('pass', 'n/a')).pass, false)
  eq('no rows is not a pass', scoreOf([]).pass, false)
  eq('failures are named', scoreOf([{ id: 'a', outcome: 'pass' }, { id: 'b', outcome: 'fail' }]).failed, ['b'])
  eq('--quick skips exactly the rows that need dotnet or a browser', planFor(ROWS, { quick: true }).filter(r => !r.run).map(r => r.id), ROWS.filter(r => r.needs).map(r => r.id))
  eq('--quick runs every row that needs nothing', planFor(ROWS, { quick: true }).filter(r => !r.needs).every(r => r.run), true)
  eq('no browser skips only the browser row', planFor(ROWS, { quick: false, haveBrowser: false }).filter(r => !r.run).map(r => r.id), ['page-in-a-browser'])
  eq('a full run runs everything', planFor(ROWS, { quick: false }).every(r => r.run), true)
  eq('row ids are unique', new Set(ROWS.map(r => r.id)).size, ROWS.length)
  const n0 = bad.length; eq('MUST-FAIL', scoreOf(res('pass', 'fail')).pass, true)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('confidence self-test: ok (the deliberately wrong expectation was refused)')
}

const main = () => {
  const argv = process.argv.slice(2)
  const quick = argv.includes('--quick')
  const haveBrowser = process.env.GATE_NO_BROWSER !== '1'
  const plan = planFor(ROWS, { quick, haveBrowser })
  const results = []
  for (const r of plan) {
    if (!r.run) { results.push({ id: r.id, name: r.name, outcome: 'n/a' }); console.log(`N/A   ${r.id}  (${r.name})`); continue }
    const t = Date.now()
    const p = spawnSync('bash', ['-c', r.cmd], { encoding: 'utf8', maxBuffer: 128 * 1024 * 1024 })
    const outcome = p.status === 0 ? 'pass' : 'fail'
    const seconds = Math.round((Date.now() - t) / 1000)
    results.push({ id: r.id, name: r.name, outcome, seconds })
    console.log(`${outcome === 'pass' ? 'PASS' : 'FAIL'}  ${r.id}  (${seconds}s)`)
    if (outcome === 'fail') console.log(((p.stdout ?? '') + (p.stderr ?? '')).split('\n').slice(-12).join('\n'))
  }
  const s = scoreOf(results)
  const sha = (() => { try { return execSync('git rev-parse HEAD', { encoding: 'utf8' }).trim() } catch { return null } })()
  const dirty = (() => { try { return execSync('git status --porcelain', { encoding: 'utf8' }).trim().length > 0 } catch { return null } })()
  const mode = quick ? 'quick' : haveBrowser ? 'full' : 'no-browser'
  const verdict = s.pass ? 'PASS' : s.notApplicable.length && !s.failed.length ? 'NOT A PASS (rows not run)' : 'FAIL'
  console.log(`\nconfidence ${s.percent}% (${s.passed} of ${s.total} rows) — ${verdict}. It is a conjunction: ${s.failed.length ? 'failed: ' + s.failed.join(', ') : 'no row failed'}${s.notApplicable.length ? '; not run: ' + s.notApplicable.join(', ') : ''}.`)
  console.log(`mode ${mode}; HEAD ${sha ? sha.slice(0, 7) : 'unknown'}; tree ${dirty === null ? 'unknown' : dirty ? 'DIRTY (uncommitted changes were scored)' : 'clean'}`)
  if (argv.includes('--record')) {
    const out = { generated_at: new Date().toISOString(), mode, sha, dirty, ...s, rows: results }
    const file = join(dirname(fileURLToPath(import.meta.url)), '..', 'outbox', 'confidence-latest.json')
    mkdirSync(dirname(file), { recursive: true }); writeFileSync(file, JSON.stringify(out, null, 2) + '\n')
    console.log('recorded outbox/confidence-latest.json')
  }
  process.exit(s.pass ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else main() }
