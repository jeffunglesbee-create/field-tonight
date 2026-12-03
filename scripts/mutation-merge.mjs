// Merge the shard records of a mutation run into one result, and refuse to call it a pass unless EVERY id in the table was run and each verdict is good.
// A shard that never reported is not a pass: it is a missing denominator (Rule 91). Usage: node scripts/mutation-merge.mjs <dir with mutation-shard-*.json> | --self-test
import { readFileSync, readdirSync, writeFileSync, mkdirSync } from 'node:fs'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'
import { GOOD, runExitStatus } from './mutation-lib.mjs'

/** Pure. `shards`: parsed shard files. `tableIds`: every id the table holds. */
export const mergeShards = (shards, tableIds) => {
  const records = shards.flatMap(s => s.records ?? [])
  const seen = new Map()
  for (const r of records) seen.set(r.id, r)
  const missing = tableIds.filter(id => !seen.has(id))
  const unknown = [...seen.keys()].filter(id => !tableIds.includes(id))
  const tally = {}
  for (const r of seen.values()) tally[r.verdict] = (tally[r.verdict] ?? 0) + 1
  const notGood = [...seen.values()].filter(r => !GOOD.has(r.verdict) || r.restoredClean === false).map(r => ({ id: r.id, verdict: r.verdict, restoredClean: r.restoredClean, note: r.note ?? r.buildNote ?? null }))
  const ok = missing.length === 0 && unknown.length === 0 && notGood.length === 0
  return { ok, tally, missing, unknown, notGood, coverage: `checked ${seen.size} of ${tableIds.length} mutations in the table` }
}

/** Pure. The entries whose build needed a second attempt after a compiler crash. A crash the harness absorbed is still an event, and this is the only place a run counts them. */
export const retryCounts = records => ({
  mutated: records.filter(r => r.buildAttempts > 1).map(r => r.id),
  restore: records.filter(r => r.restoreAttempts > 1).map(r => r.id),
})

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const rec = (id, verdict = 'CAUGHT', restoredClean = true) => ({ id, verdict, restoredClean })
  eq('all present and caught is ok', mergeShards([{ records: [rec('a'), rec('b')] }], ['a', 'b']).ok, true)
  eq('a missing id is not ok and is named', (m => [m.ok, m.missing])(mergeShards([{ records: [rec('a')] }], ['a', 'b'])), [false, ['b']])
  eq('a survivor is not ok', mergeShards([{ records: [rec('a'), rec('b', 'SURVIVED')] }], ['a', 'b']).ok, false)
  eq('a tree not restored clean is not ok even when caught', mergeShards([{ records: [rec('a', 'CAUGHT', false)] }], ['a']).ok, false)
  eq('an id the table does not hold is not ok', mergeShards([{ records: [rec('a'), rec('z')] }], ['a']).ok, false)
  eq('two shards merge', mergeShards([{ records: [rec('a')] }, { records: [rec('b')] }], ['a', 'b']).coverage, 'checked 2 of 2 mutations in the table')
  eq('no shards is not ok', mergeShards([], ['a']).ok, false)
  eq('retry counts name the entries whose build needed a second attempt, per build', retryCounts([{ id: 'a', buildAttempts: 2 }, { id: 'b', restoreAttempts: 3 }, { id: 'c' }, { id: 'd', restoreAttempts: 1 }, { id: 'e', buildAttempts: 2, restoreAttempts: 2 }]), { mutated: ['a', 'e'], restore: ['b', 'e'] })
  // a shard's own exit status and the merge's judgment of the same records must not disagree (2026-12-03: a stop on a shard's last entry exited 0 while the merge refused the run)
  const sets = [[rec('a'), rec('b')], [rec('a'), rec('b', 'SURVIVED')], [rec('a'), rec('b', 'CAUGHT', false)], [rec('a', 'CAUGHT', false), rec('b')]]
  eq('a shard exits non-zero exactly when the merge refuses its records (all good; a survivor; the last, then the first, not restored clean)', sets.map(rs => [runExitStatus(rs, rs.length), mergeShards([{ records: rs }], rs.map(r => r.id)).ok ? 0 : 1]), [[0, 0], [1, 1], [1, 1], [1, 1]])
  const n0 = bad.length; eq('MUST-FAIL', mergeShards([{ records: [rec('a', 'SURVIVED')] }], ['a']).ok, true)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('mutation-merge self-test: ok (the deliberately wrong expectation was refused)')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else {
    const dir = process.argv[2]
    const { MUTATIONS } = await import('./mutations.mjs')
    const shards = readdirSync(dir).filter(f => /^mutation-shard-.*\.json$/.test(f)).map(f => JSON.parse(readFileSync(join(dir, f), 'utf8')))
    const m = mergeShards(shards, MUTATIONS.map(x => x.id))
    const out = { generated_at: new Date().toISOString(), shards: shards.length, ...m, records: shards.flatMap(s => s.records) }
    const file = join(dirname(fileURLToPath(import.meta.url)), '..', 'outbox', 'mutation-latest.json')
    mkdirSync(dirname(file), { recursive: true })
    writeFileSync(file, JSON.stringify(out, null, 2) + '\n')
    console.log(JSON.stringify({ ok: m.ok, tally: m.tally, missing: m.missing.length, notGood: m.notGood }, null, 1), '\n' + m.coverage)
    const rc = retryCounts(out.records)
    console.log(`builds retried after a compiler crash: mutated ${rc.mutated.length}${rc.mutated.length ? ` (${rc.mutated.join(', ')})` : ''}, restore ${rc.restore.length}${rc.restore.length ? ` (${rc.restore.join(', ')})` : ''}`)
    process.exit(m.ok ? 0 : 1)
  }
}
