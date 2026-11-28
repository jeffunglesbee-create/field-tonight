// Does the latest mutation run (outbox/mutation-latest.json) still describe the CURRENT table? ok: true, every id of today's table present and CAUGHT, nothing extra.
// What it does NOT prove: that the sources are unchanged since that run. It says which table the run covered; the run itself is mutation-run.yml's job.
import { readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { GOOD } from './mutation-lib.mjs'

/** Pure. */
export const recordProblems = (record, tableIds) => {
  const out = []
  if (!record || record.ok !== true) out.push('the record is not ok: true')
  const byId = new Map((record?.records ?? []).map(r => [r.id, r]))
  const missing = tableIds.filter(id => !byId.has(id))
  if (missing.length) out.push(`${missing.length} id(s) in the table are not in the record: ${missing.slice(0, 5).join(', ')}`)
  const extra = [...byId.keys()].filter(id => !tableIds.includes(id))
  if (extra.length) out.push(`${extra.length} id(s) in the record are not in the table: ${extra.slice(0, 5).join(', ')}`)
  const notGood = [...byId.values()].filter(r => !GOOD.has(r.verdict))
  if (notGood.length) out.push(`${notGood.length} verdict(s) are not CAUGHT: ${notGood.slice(0, 5).map(r => r.id).join(', ')}`)
  return out
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const rec = (ids, ok = true, verdict = 'CAUGHT') => ({ ok, records: ids.map(id => ({ id, verdict })) })
  eq('a complete caught record has no problem', recordProblems(rec(['a', 'b']), ['a', 'b']), [])
  eq('a new table id missing from the record is named', recordProblems(rec(['a']), ['a', 'b']).length, 1)
  eq('an id the table no longer holds is named', recordProblems(rec(['a', 'z']), ['a']).length, 1)
  eq('a survivor is named', recordProblems(rec(['a'], true, 'SURVIVED'), ['a']).length, 1)
  eq('ok:false is named', recordProblems(rec(['a'], false), ['a']).length, 1)
  eq('no record at all is a problem', recordProblems(null, ['a']).length >= 1, true)
  const n0 = bad.length; eq('MUST-FAIL', recordProblems(rec(['a'], true, 'SURVIVED'), ['a']), [])
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('mutation-record-check self-test: ok (the deliberately wrong expectation was refused)')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else {
    const { MUTATIONS } = await import('./mutations.mjs')
    let record = null
    try { record = JSON.parse(readFileSync('outbox/mutation-latest.json', 'utf8')) } catch (e) { console.error('cannot read outbox/mutation-latest.json: ' + e.message) }
    const problems = recordProblems(record, MUTATIONS.map(m => m.id))
    for (const p of problems) console.error(p)
    console.log(`mutation record: checked ${record?.records?.length ?? 0} recorded ids against ${MUTATIONS.length} in the table: ${problems.length} problem(s)`)
    process.exit(problems.length ? 1 : 0)
  }
}
