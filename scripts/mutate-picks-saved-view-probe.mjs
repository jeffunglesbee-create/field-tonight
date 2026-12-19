// Rule 90 for scripts/picks-saved-view-probe.mjs: break its pure logic one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the file exactly
// once is reported as NOT APPLIED and fails the run. Usage: node scripts/mutate-picks-saved-view-probe.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'picks-saved-view-probe.mjs')
const COPY = join(HERE, '.mutant-picks-saved-view-probe.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  ['a recorded file read from its last record', "const r = json.records?.[0]", "const r = json.records?.[json.records.length - 1]"],
  ['a reconstruction not required to say so', "if (json.reconstructed !== true) return null", ""],
  ['the Deep Cut chip without its window', "`Deep Cut · ${WINDOW_LABELS[w] ?? w}`", "'Deep Cut'"],
  ['Field\'s Pick not the highest tier', "if (exp.field) m.set(exp.field, \"Field's Pick\")", ""],
  ['Scout\'s Pick not above a Deep Cut', "if (exp.scout) m.set(exp.scout, \"Scout's Pick\")", ""],
  ['Scout\'s Pick not compared', "if ((page.scoutId ?? null) !== exp.scout) problems.push(", "if (false) problems.push("],
  ['a Deep Cuts window not compared', "if ((page.deep?.[w] ?? null) !== id) problems.push(", "if (false) problems.push("],
  ['a window the file lacks tolerated', "if (!(w in exp.deep)) problems.push(", "if (false) problems.push("],
  ['the kind of saving not compared', "if (!want.test(page.note ?? '')) problems.push(", "if (false) problems.push("],
  ['a missing chip tolerated', "if ((page.chips?.[id] ?? null) !== text) problems.push(", "if (false) problems.push("],
  ['an unjustified chip tolerated', "if (text && !tiers.has(id)) problems.push(", "if (false) problems.push("],
  ['an off-slate game made a fail', "if (!onSlate.has(id)) continue\n", ""],
  ['a mismatch not a FAIL', "if (judged.some(d => d.verdict !== 'MATCH')) return 'FAIL'", ""],
  ['a run with no chip a PASS', "return judged.some(d => d.chipsSeen > 0) ? 'PASS' : 'NAMED'", "return 'PASS'"],
  ['no day a PASS', "if (judged.length === 0) return 'FAIL'", ""],
  ['a day that is not past judged', "const judged = days.filter(d => d.verdict !== 'NOT-PAST')", "const judged = days"],
  ['today counted as past', "export const isPastDay = (day, today) => day < today", "export const isPastDay = (day, today) => day <= today"],
  ['the ET day read in UTC', "timeZone: 'America/New_York'", "timeZone: 'UTC'"],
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
