// Rule 90 for scripts/picks-record.mjs: break the recorder's pure logic one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the file
// exactly once is reported as NOT APPLIED and fails the run (nothing was mutated, so nothing was caught). Usage: node scripts/mutate-picks-record.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'picks-record.mjs')
const COPY = join(HERE, '.mutant-picks-record.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  // which ids a record names
  ['Field\'s Pick not counted among the named ids', "...(rec.field?.gameId ? [{ tier: 'field', gameId: rec.field.gameId }] : []),", "...[],"],
  ['Scout\'s Pick not counted among the named ids', "...(rec.scout?.gameId ? [{ tier: 'scout', gameId: rec.scout.gameId }] : []),", "...[],"],
  ['Deep Cuts windows not counted among the named ids', "...(rec.deep ?? []).filter(w => w.gameId).map(w => ({ tier: 'deep', window: w.window, gameId: w.gameId })),", "...[],"],
  ['an empty window named as a game', "(rec.deep ?? []).filter(w => w.gameId).map(w => ({ tier: 'deep'", "(rec.deep ?? []).map(w => ({ tier: 'deep'"],
  ['the window dropped from a Deep Cuts name', "tier: 'deep', window: w.window, gameId: w.gameId }))", "tier: 'deep', gameId: w.gameId }))"],
  // what is a duplicate
  ['every game a duplicate', ".filter(([, where]) => where.length > 1)", ".filter(([, where]) => where.length > 0)"],
  ['a game named twice not a duplicate', ".filter(([, where]) => where.length > 1)", ".filter(([, where]) => where.length > 2)"],
  ['the duplicates not recorded', "rec.duplicates = duplicates(rec)", "rec.duplicates = []"],
  ['the tiers named not recorded for Deep Cuts', "t === 'deep' ? rec.deep.some(w => w.gameId) : rec[t].gameId", "t === 'deep' ? false : rec[t].gameId"],
  // whether a record can stand
  ['a duplicate tolerated', "if (rec.duplicates.length > 0) why.push(", "if (false) why.push("],
  ['an unread Field\'s Pick tolerated', "if (!read(rec.field)) why.push(", "if (false) why.push("],
  ['an unread Scout\'s Pick tolerated', "if (!read(rec.scout)) why.push(", "if (false) why.push("],
  ['a stated collapse reason not counted as read', "(p.text !== '' || !!p.collapse)", "(p.text !== '')"],
  ['text alone, no collapse reason, counted as unread-proof', "(p.text !== '' || !!p.collapse)", "(true)"],
  ['no Deep Cuts windows tolerated', "if (!rec.deep || rec.deep.length === 0) why.push(", "if (false) why.push("],
  ['the verdict ignoring its reasons', "return { ok: why.length === 0, why }", "return { ok: true, why }"],
  // the day's file
  ['a later capture replacing the earlier', "return { day: rec.day, records: [...records, rec] }", "return { day: rec.day, records: [rec] }"],
  ['a later capture put before the earlier', "return { day: rec.day, records: [...records, rec] }", "return { day: rec.day, records: [rec, ...records] }"],
  ['the same capture added twice', "if (records.some(r => r.capturedAt === rec.capturedAt)) return { day: rec.day, records }\n", ""],
  // the day
  ['the day read in UTC', "timeZone: 'America/New_York'", "timeZone: 'UTC'"],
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
