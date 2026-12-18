// field-tonight: what the relay's archive holds for each day of a range, per sport, and how Scout's own gates rule on it (src/PicksCensus.fs). Written 2026-12-18 to answer, with counts, whether the archive's
// missing `streams` is what held Scout's Pick on the reconstructed days, and how many days lack a sport (MLB, WNBA, golf) entirely. Reads the relay on pull (`GET /context/date/<day>`: a runner, because the
// authoring sandbox cannot reach *.workers.dev), hands the bodies to the compiled F# and writes outbox/picks-census-latest.json: COUNTS ONLY. A day whose archive does not answer HTTP 200 with JSON is a
// FAILED day, named, and the run exits 1 after the others. Usage: node scripts/picks-census.mjs --from YYYY-MM-DD --to YYYY-MM-DD [--relay URL] [--out FILE]   (build/ must be compiled; runner only)
import { writeFileSync, mkdtempSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { join } from 'node:path'
import { tmpdir } from 'node:os'
import { daysBetween, etToday, isPast, RELAY } from './picks-reconstruct.mjs'

const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def }
const from = argOf('--from', null), to = argOf('--to', null), relay = argOf('--relay', RELAY), out = argOf('--out', 'outbox/picks-census-latest.json')
if (!/^\d{4}-\d{2}-\d{2}$/.test(from ?? '') || !/^\d{4}-\d{2}-\d{2}$/.test(to ?? '')) { console.error('--from and --to are required, YYYY-MM-DD'); process.exit(2) }
const asked = daysBetween(from, to).filter(d => isPast(d, etToday()))
const work = mkdtempSync(join(tmpdir(), 'picks-census-'))
const failed = []
for (const day of asked) {
  const r = await fetch(`${relay}/context/date/${day}`).then(async x => ({ status: x.status, body: await x.text() })).catch(e => ({ status: 0, body: String(e) }))
  let ok = r.status === 200
  try { if (ok) JSON.parse(r.body) } catch { ok = false }
  if (!ok) { failed.push(day); console.log(`FAILED ${day}: /context/date answered ${r.status} (or not JSON)`); continue }
  writeFileSync(join(work, `context-${day}.json`), r.body)
}
const run = spawnSync(process.execPath, ['build/PicksCensusMain.js', '--dir', work, '--out', out], { encoding: 'utf8' })
process.stdout.write(run.stdout ?? '')
rmSync(work, { recursive: true, force: true })
console.log(`coverage: ${asked.length} past day(s) asked (${from} to ${to}); fetched ${asked.length - failed.length}, failed ${failed.length}${failed.length ? ` (${failed.join(', ')})` : ''}`)
const ok = run.status === 0 && failed.length === 0
console.log(ok ? 'PASS: every asked day was read and counted' : 'FAIL: see above')
process.exit(ok ? 0 : 1)
