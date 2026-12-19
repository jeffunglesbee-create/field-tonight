// Rule 90 for scripts/picks-reconstruct-v2.mjs: break its pure logic one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the file exactly
// once is reported as NOT APPLIED and fails the run. Usage: node scripts/mutate-picks-reconstruct-v2.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'picks-reconstruct-v2.mjs')
const COPY = join(HERE, '.mutant-picks-reconstruct-v2.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  ['radio counted as television', "b => b.type === 'TV'", "b => true"],
  ['any national broadcast makes a game national', "return tv.every(b => b.isNational === true) ? 'national' : 'regional'", "return tv.some(b => b.isNational === true) ? 'national' : 'regional'"],
  ['every broadcast regional', "return tv.every(b => b.isNational === true) ? 'national' : 'regional'", "return 'regional'"],
  ['a missing flag read as national', "b.isNational === true", "b.isNational !== false"],
  ['no TV broadcast filled as regional', "if (tv.length === 0) return null", ""],
  ['blank streams not a gap', "s == null || String(s).trim() === ''", "s == null"],
  ['a game the archive gave streams for refilled', "if (!lacksStreams(a.streams) || a.id == null) continue", "if (a.id == null) continue"],
  ['a game with no id filled', "if (!lacksStreams(a.streams) || a.id == null) continue", "if (!lacksStreams(a.streams)) continue"],
  ['candidates not limited to the gap', "archive.filter(a => lacksStreams(a.streams) && a.id != null)", "archive.filter(a => a.id != null)"],
  ['no-TV games not counted', "if (v === null) noTv++", "if (v === null) noTv += 0"],
  ['unmatched not counted', "unmatched: candidates.length - Object.keys(fill).length - noTv", "unmatched: 0"],
  ['MLB-only games dropped from the count', "statsOnly: m.statsOnly.length", "statsOnly: 0"],
  ['another sport read as MLB', "filter(g => g.sport === 'MLB')", "filter(g => g.sport)"],
  ['the postseason not read', "...(body?.games?.postseason ?? [])", ""],
  ['the id dropped from the archive row', "id: g.id ?? null, home", "id: null, home"],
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
