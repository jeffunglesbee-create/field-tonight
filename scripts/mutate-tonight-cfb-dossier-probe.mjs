// Rule 90 for scripts/tonight-cfb-dossier-probe.mjs: break the probe's pure logic one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the
// file exactly once is reported as NOT APPLIED and fails the run (nothing was mutated, so nothing was caught). Usage: node scripts/mutate-tonight-cfb-dossier-probe.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'tonight-cfb-dossier-probe.mjs')
const COPY = join(HERE, '.mutant-tonight-cfb-dossier-probe.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  ['an Elo printed with a decimal', "const whole = n => n.toFixed(0)", "const whole = n => n.toFixed(1)"],
  ['a positive rating printed without its plus sign', "const signed = n => (n >= 0 ? '+' : '') + n.toFixed(1)", "const signed = n => n.toFixed(1)"],
  ['a rank printed without its hash', "isNum(side.spRank) ? '#' + side.spRank : NOT_SENT", "isNum(side.spRank) ? String(side.spRank) : NOT_SENT"],
  ['a side with no vendor team says not sent', "? [NO_TEAM, NO_TEAM, NO_TEAM, NO_TEAM]", "? [NOT_SENT, NOT_SENT, NOT_SENT, NOT_SENT]"],
  ['home and away not compared', "head[1] === names[0] && head[2] === names[1] && ", ""],
  ['a row count not compared', " && body.length === 4", ""],
  ['the credit line not compared', "ok.some(e => page.source === 'Source: ' + e.credit) ? 'ROWS-MATCH' : 'SOURCE-WRONG'", "'ROWS-MATCH'"],
  ['an unreadable oracle counted as a match', "if (usable.length === 0) return 'UNCHECKED'\n    const head", "const head"],
  ['a note for any reason accepted', "const agrees = usable.some(e => (e.kind", "const agrees = true || usable.some(e => (e.kind"],
  ['a missing block named a pass', "return 'NEITHER'\n}", "return 'NAMED'\n}"],
  ['FAIL does not outrank NAMED', "if (games.some(g => !g.drawerOpen || !g.deepLinkOpened || bad.includes(g.ratings) || statsBad.includes(g.stats))) return 'FAIL'", "if (games.some(g => g.ratings === 'NAMED')) return 'NAMED'\n  if (games.some(g => !g.drawerOpen || !g.deepLinkOpened || bad.includes(g.ratings) || statsBad.includes(g.stats))) return 'FAIL'"],
  ['a deep link that opened nothing tolerated', "!g.drawerOpen || !g.deepLinkOpened ||", "!g.drawerOpen ||"],
  ['a row with no card pickable', "return (ctx.rows ?? []).filter(g => g.sport === SPORT && g.id && on.has(g.id)) }", "return (ctx.rows ?? []).filter(g => g.sport === SPORT && g.id) }"],
  // the Stats card (added 2026-12-04)
  ['a Stats value with the home side first', "`${names[1]}: ${e.cells[i][2]} | ${names[0]}: ${e.cells[i][1]}`", "`${names[0]}: ${e.cells[i][1]} | ${names[1]}: ${e.cells[i][2]}`"],
  ['a Stats value that differs accepted', "r.value === statsValue(e, names, i)", "true"],
  ['a Stats row count not compared', "rated.length === 4 && ", ""],
  ['the Stats labels not compared', "r.label === STATS_LABELS[i] && ", ""],
  ['the Stats publisher tag not compared', "r.tag === STATS_TAG && ", ""],
  ['the Stats credit line not compared', " && r.title === e.credit", ""],
  ['an unreadable oracle read as a Stats verdict', "if (usable.length === 0) return 'UNCHECKED'\n    const ok = usable.filter(e => e.kind === 'rows' && rated", "const ok = usable.filter(e => e.kind === 'rows' && rated"],
  ['a Stats note for any reason accepted', "const agrees = usable.some(e => notes.some(", "const agrees = true || usable.some(e => notes.some("],
  ['a Stats card with neither rows nor a note named', "return 'STATS-NEITHER'", "return 'STATS-NAMED'"],
  ['no Stats card counted as a match', "if (!card || card.matches === 0) return 'NO-CARD'", "if (!card || card.matches === 0) return 'STATS-MATCH'"],
  ['two Stats cards counted as a match', "if (card.matches > 1) return 'CARD-AMBIGUOUS'", "if (card.matches > 1) return 'STATS-MATCH'"],
  ['a wrong Stats verdict not a FAIL', " || statsBad.includes(g.stats)", ""],
  ['a Stats verdict not required for a PASS', " || g.stats !== 'STATS-MATCH'", ""],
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
