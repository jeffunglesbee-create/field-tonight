// Rule 90 for scripts/capture-cfb-board.mjs: break the judge (the pure function that decides whether a response may be kept as the board) one claim at a time, in a COPY next to it, and require the
// script's own --self-test to go red BY A ROW FAILING. A mutant whose anchor is not in the file exactly once is reported as NOT APPLIED and fails the run (nothing was mutated, so nothing was caught).
// A mutant that makes the self-test crash instead of fail a row is reported as CRASHED and fails the run: a crash is red for the wrong reason.
// Coverage (Rule 91): this covers judge() only, 18 mutants. main() (the fetch loop, the verbatim write, the record) needs the network and is covered by the runner run itself, not here.
// Mutants not written because they are equivalent or crash: removing the `'cfbd' in s` test (an undefined cfbd is refused by the object test that follows it, so no input tells the two apart).
// Usage: node scripts/mutate-capture-cfb-board.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'capture-cfb-board.mjs')
const COPY = join(HERE, '.mutant-capture-cfb-board.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  ['a non-200 answer kept', 'if (status !== 200)', 'if (false)'],
  ['a board the relay says is building refused for good', "cf.why === 'building' ?", "cf.why === 'never-building' ?"],
  ['a refusal for another reason asked for again', 'refuse(`the relay attached none: ${cf.why}`)', "({ verdict: 'RETRY', why: cf.why })"],
  ['an envelope that is neither ok nor not ok kept', 'if (cf.ok !== true)', 'if (false)'],
  ['another vendor kept', 'if (cf.source !== SOURCE)', 'if (false)'],
  ['an envelope with no credit line kept', "typeof cf.credit !== 'string' || cf.credit.trim() === ''", 'false'],
  ['a season that is not a whole number kept', '!Number.isInteger(cf.season)', 'false'],
  ['an empty board kept', 'body.games.length === 0', 'false'],
  ['a game with no event id kept', "typeof g.espnEventId !== 'string' || g.espnEventId === ''", 'false'],
  ['an event listed twice kept', 'ids.has(g.espnEventId)', 'false'],
  ['a teamId that is a number kept', "typeof s.teamId !== 'string' || ", ''],
  ['a teamId that is not digits kept', '|| !/^\\d+$/.test(s.teamId)', ''],
  ['a vendor value that is text kept', '|| isNum(s.cfbd[k])', '|| true'],
  ['a vendor value that is null refused', 's.cfbd[k] === null || ', ''],
  ['an envelope counting the wrong sides kept', 'if (cf.sides !== sides)', 'if (false)'],
  ['an envelope counting the wrong joined kept', 'if (cf.joined !== joined)', 'if (false)'],
  ['sides not counted', 'sides++', 'sides += 0'],
  ['joined not counted', 'joined++', 'joined += 0'],
]

const base = spawnSync(process.execPath, [SRC, '--self-test'], { encoding: 'utf8' })
if (base.status !== 0) { console.error('the unmutated self-test is not green; nothing to mutate\n' + base.stdout + base.stderr); process.exit(1) }

let caught = 0
const problems = []
for (const [name, find, replace] of MUTANTS) {
  const n = text.split(find).length - 1
  if (n !== 1) { problems.push(`NOT APPLIED  ${name}: the anchor occurs ${n} times`); continue }
  writeFileSync(COPY, text.replace(find, () => replace))
  const r = spawnSync(process.execPath, [COPY, '--self-test'], { encoding: 'utf8' })
  if (r.status === 0) problems.push(`SURVIVED     ${name}`)
  else if (!r.stderr.includes('FAIL  ')) problems.push(`CRASHED      ${name}: red, but no row failed\n${r.stderr.split('\n').slice(0, 3).join('\n')}`)
  else { caught++; console.log(`CAUGHT       ${name}`) }
}
rmSync(COPY, { force: true })
console.log(`\n${MUTANTS.length} mutations: ${caught} caught, ${problems.length} not (survived, crashed or not applied)`)
if (problems.length) { console.error(problems.join('\n')); process.exit(1) }
