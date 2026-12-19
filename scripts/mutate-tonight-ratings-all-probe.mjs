// Rule 90 for scripts/tonight-ratings-all-probe.mjs: break the probe's pure logic one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the
// file exactly once is reported as NOT APPLIED and fails the run (nothing was mutated, so nothing was caught). Usage: node scripts/mutate-tonight-ratings-all-probe.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'tonight-ratings-all-probe.mjs')
const COPY = join(HERE, '.mutant-tonight-ratings-all-probe.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  // the oracle's own printing and walk
  ['a number printed with four decimals', 'String(Number(n.toFixed(3)))', 'String(Number(n.toFixed(4)))'],
  ['a number printed without rounding', 'String(Number(n.toFixed(3)))', 'String(n)'],
  ['a null leaf dropped from the walk', "if (row === null || row === undefined) return prefix === '' ? [] : [[prefix, NOT_SENT]]", "if (row === null || row === undefined) return []"],
  ['a null leaf printed blank', "return prefix === '' ? [] : [[prefix, NOT_SENT]]", "return prefix === '' ? [] : [[prefix, '']]"],
  ['a boolean leaf dropped from the walk', "if (typeof row === 'boolean') return [[prefix, String(row)]]", "if (typeof row === 'boolean') return []"],
  ['a string leaf printed as its length', "if (typeof row === 'string') return [[prefix, row]]", "if (typeof row === 'string') return [[prefix, String(row.length)]]"],
  ['a nested path losing its parents', "prefix === '' ? k : `${prefix}.${k}`", "k"],
  ['an array walked instead of named', "if (Array.isArray(row)) throw new Error(`an array at ${prefix || '(root)'}: the relay never sends one`)", "if (Array.isArray(row)) return []"],
  // what the board says the page must show
  ['basketball reading the wrong key', "(side?.[cfg.side]?.adjusted ?? null)", "(side?.[cfg.side]?.ratings ?? null)"],
  ['football reading the wrong file', "side?.[cfg.side]?.ratings?.[file] ?? null", "side?.[cfg.side]?.ratings?.sp ?? null"],
  ['a side with no vendor team worded as no row', "if (team === null) return () => NO_TEAM", "if (team === null) return () => NO_ROW"],
  ['a side with no row worded as not in this row', "if (row === null) return () => NO_ROW", "if (row === null) return () => NOT_IN_ROW"],
  ['a path only the other side has worded as no row', "return p => own.has(p) ? own.get(p) : NOT_IN_ROW", "return p => own.has(p) ? own.get(p) : NO_ROW"],
  ['away-only paths dropped from the union', "const order = [...hl.keys(), ...[...al.keys()].filter(p => !hl.has(p))]", "const order = [...hl.keys()]"],
  ['home and away swapped in the expected cells', "paths: new Map(order.map(p => [p, [home(p), away(p)]]))", "paths: new Map(order.map(p => [p, [away(p), home(p)]]))"],
  ['both sides with no vendor team expecting rows', "if (homeTeam === null && awayTeam === null) return { kind: 'none' }\n", ""],
  ['a block the relay did not attach expecting rows', "if (!block || block.ok !== true) return { kind: 'none' }", "if (!block) return { kind: 'none' }"],
  // the comparison
  ['the title not compared', "if (page.title !== TITLE) diff.push('(title)')", ""],
  ['the credit line not compared', "if (page.source !== 'Source: ' + e.credit) diff.push('(source line)')", ""],
  ['the files and their order not compared', "if (JSON.stringify(page.files.map(f => f.id)) !== JSON.stringify(want)) diff.push('(files and their order)')", ""],
  ['a count heading not compared', "if (pf.count !== wantCount) diff.push(`${ef.file} (count heading)`)", ""],
  ['a path the relay does not have ignored', "for (const p of seen.keys()) if (!wantPaths.includes(p)) diff.push(`${p} (on the page, not in the relay's row)`)", ""],
  ['a missing path ignored', "if (!got) { diff.push(`${full} (missing on the page)`); continue }", "if (!got) continue"],
  ['a path drawn twice ignored', "if (got.length !== 1) { diff.push(`${full} (drawn ${got.length} times)`); continue }", ""],
  ['the cells not compared', "if (got[0][0] === cells[0] && got[0][1] === cells[1]) matched++", "if (true) matched++"],
  ['a block where the relay gave no rows accepted', "return page.block ? { verdict: 'ROWS-WRONG'", "return false ? { verdict: 'ROWS-WRONG'"],
  ['no block accepted though the relay gave rows', "if (!page.block) return { verdict: 'ROWS-WRONG', files: 0", "if (!page.block) return { verdict: 'SILENT-OK', files: 0"],
  ['an unreadable oracle counted as a match', "if (usable.length === 0) return { verdict: 'UNCHECKED'", "if (usable.length === 0) return { verdict: 'ROWS-MATCH'"],
  ['only the first oracle read used', "results.find(r => r.verdict === 'ROWS-MATCH' || r.verdict === 'SILENT-OK') ?? results[results.length - 1]", "results[0]"],
  ['only the last oracle read used', "results.find(r => r.verdict === 'ROWS-MATCH' || r.verdict === 'SILENT-OK') ?? results[results.length - 1]", "results[results.length - 1]"],
  // which games, and the run's verdict
  ['a row with no card pickable', "return (ctx.rows ?? []).filter(g => g.id && on.has(g.id)) }", "return (ctx.rows ?? []).filter(g => g.id) }"],
  ['a one-side game taking the both-sides place', "t !== null && t[0] !== null && t[1] !== null", "t !== null"],
  ['a drawer that did not open tolerated', "if (games.some(g => !g.drawerOpen || g.verdict === 'ROWS-WRONG')) return 'FAIL'", "if (games.some(g => g.verdict === 'ROWS-WRONG')) return 'FAIL'"],
  ['a wrong game not a FAIL', "if (games.some(g => !g.drawerOpen || g.verdict === 'ROWS-WRONG')) return 'FAIL'", "if (games.some(g => !g.drawerOpen)) return 'FAIL'"],
  ['an unchecked game not named', "if (games.some(g => g.verdict === 'UNCHECKED')) return 'NAMED'\n", ""],
  ['one sport enough for a PASS', "return sports.every(s => games.some(g => g.sport === s && g.verdict === 'ROWS-MATCH')) ? 'PASS' : 'NAMED'", "return sports.some(s => games.some(g => g.sport === s && g.verdict === 'ROWS-MATCH')) ? 'PASS' : 'NAMED'"],
  ['a silent game counted as a match for the sport', "g.sport === s && g.verdict === 'ROWS-MATCH')) ? 'PASS' : 'NAMED'", "g.sport === s && (g.verdict === 'ROWS-MATCH' || g.verdict === 'SILENT-OK'))) ? 'PASS' : 'NAMED'"],
]
let caught = 0
const problems = []
for (const [name, find, replace] of MUTANTS) {
  const n = text.split(find).length - 1
  if (n !== 1) { problems.push(`NOT APPLIED  ${name}: the anchor occurs ${n} times`); continue }
  writeFileSync(COPY, text.replace(find, () => replace))
  const r = spawnSync(process.execPath, [COPY, '--self-test'], { encoding: 'utf8' })
  if (r.status === 0) problems.push(`SURVIVED     ${name}`)
  else { caught++; console.log(`CAUGHT       ${name}`) }
}
rmSync(COPY, { force: true })
console.log(`\n${MUTANTS.length} mutations: ${caught} caught, ${problems.length} not (survived or not applied)`)
if (problems.length) { console.error(problems.join('\n')); process.exit(1) }
