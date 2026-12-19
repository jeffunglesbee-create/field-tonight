// field-tonight: reconstruct the three picks of PAST days, beside the recorded ones and never over them (owner, 2026-12-18: "reconstructed in a way that doesn't overwrite anything"). For each day it reads the
// relay's archive on pull (`GET /context/date/<day>`, `GET /analytics/newspaper/<day>`: a runner, because the authoring sandbox cannot reach *.workers.dev) and hands both bodies to the compiled F#
// (`build/PicksReconstructMain.js`, `src/PicksReconstruct.fs`), which writes `outbox/picks/reconstructed/<day>.json`.
//
// Nothing is overwritten, three ways: the recorded `outbox/picks/<day>.json` is never opened for writing here; a reconstructed file that exists is kept as it is (the F# says EXISTS and exits 0); and
// only days BEFORE today in ET are asked for (today is recorded by picks-record, early, by the page itself).
//
// A day whose archive cannot be read (not HTTP 200, or not JSON) is a FAILED day: named, nothing written for it, and the run exits 1 after doing the others. Coverage is printed: days asked, reconstructed,
// kept, failed. Usage: node scripts/picks-reconstruct.mjs --self-test
//        node scripts/picks-reconstruct.mjs --from YYYY-MM-DD --to YYYY-MM-DD [--relay URL] [--out DIR] [--method v3]     (build/ must be compiled; runner only; --method v3 writes pre-slate-v3, see src/PicksReconstruct.fs)
import { mkdirSync, writeFileSync, existsSync, rmSync, mkdtempSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { join } from 'node:path'
import { tmpdir } from 'node:os'

export const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'

/** Every day from `from` to `to` inclusive, YYYY-MM-DD. [] when `to` is before `from`. Pure (UTC calendar arithmetic on dates, no clock). */
export const daysBetween = (from, to) => {
  const out = []
  for (let t = Date.parse(from + 'T12:00:00Z'); t <= Date.parse(to + 'T12:00:00Z'); t += 86400000) out.push(new Date(t).toISOString().slice(0, 10))
  return out
}

/** Today in ET as YYYY-MM-DD. */
export const etToday = (d = new Date()) => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York', year: 'numeric', month: '2-digit', day: '2-digit' }).format(d)

/** Whether `day` is strictly before `today` (both YYYY-MM-DD). A reconstruction is only for a day that is over. Pure. */
export const isPast = (day, today) => day < today

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  eq('three days', daysBetween('2026-12-01', '2026-12-03'), ['2026-12-01', '2026-12-02', '2026-12-03'])
  eq('one day', daysBetween('2026-12-05', '2026-12-05'), ['2026-12-05'])
  eq('a month boundary', daysBetween('2026-11-30', '2026-12-01'), ['2026-11-30', '2026-12-01'])
  eq('a backwards range is empty', daysBetween('2026-12-03', '2026-12-01'), [])
  eq('the ET day of 2026-12-18T03:00Z is the 17th', etToday(new Date('2026-12-18T03:00:00Z')), '2026-12-17')
  eq('yesterday is past', isPast('2026-12-17', '2026-12-18'), true)
  eq('today is not past', isPast('2026-12-18', '2026-12-18'), false)
  eq('tomorrow is not past', isPast('2026-12-19', '2026-12-18'), false)
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('today past', isPast('2026-12-18', '2026-12-18'), true)
  refuse('a backwards range of one', daysBetween('2026-12-03', '2026-12-01').length, 1)
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)
  if (bad.length) { console.error('picks-reconstruct self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('picks-reconstruct self-test: ok (the deliberately wrong expectations were refused)')
}

const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def }

const run = async () => {
  const from = argOf('--from', null), to = argOf('--to', null)
  const relay = argOf('--relay', RELAY), out = argOf('--out', 'outbox/picks/reconstructed'), method = argOf('--method', null)
  if (!/^\d{4}-\d{2}-\d{2}$/.test(from ?? '') || !/^\d{4}-\d{2}-\d{2}$/.test(to ?? '')) { console.error('--from and --to are required, YYYY-MM-DD'); process.exit(2) }
  const today = etToday()
  const days = daysBetween(from, to)
  const refused = days.filter(d => !isPast(d, today))
  const asked = days.filter(d => isPast(d, today))
  if (refused.length) console.log(`not asked (not before ${today}, which picks-record records): ${refused.join(', ')}`)
  const work = mkdtempSync(join(tmpdir(), 'picks-reconstruct-'))
  const tally = { reconstructed: [], kept: [], failed: [] }
  for (const day of asked) {
    const get = async path => { const r = await fetch(relay + path); return { status: r.status, body: await r.text() } }
    const ctx = await get(`/context/date/${day}`).catch(e => ({ status: 0, body: String(e) }))
    let ok = ctx.status === 200
    try { if (ok) JSON.parse(ctx.body) } catch { ok = false }
    if (!ok) { console.log(`FAILED ${day}: /context/date answered ${ctx.status} (or not JSON); nothing written`); tally.failed.push(day); continue }
    const ctxFile = join(work, `context-${day}.json`)
    writeFileSync(ctxFile, ctx.body)
    const args = ['build/PicksReconstructMain.js', '--day', day, '--context', ctxFile, '--out', join(out, `${day}.json`)]
    if (method) args.push('--method', method)
    const pick = await get(`/analytics/newspaper/${day}`).catch(e => ({ status: 0, body: String(e) }))
    if (pick.status === 200) { const f = join(work, `pick-${day}.json`); writeFileSync(f, pick.body); args.push('--pick', f) }
    else console.log(`${day}: /analytics/newspaper answered ${pick.status}: reconstructed without Field's Pick (the record says so)`)
    const r = spawnSync(process.execPath, args, { encoding: 'utf8' })
    process.stdout.write(r.stdout ?? '')
    if (r.status !== 0) { console.log(`FAILED ${day}: ${(r.stderr ?? '').trim().slice(0, 300)}`); tally.failed.push(day) }
    else if ((r.stdout ?? '').startsWith('EXISTS')) tally.kept.push(day)
    else tally.reconstructed.push(day)
  }
  rmSync(work, { recursive: true, force: true })
  console.log(`coverage: ${asked.length} past day(s) asked (${from} to ${to}); reconstructed ${tally.reconstructed.length}, kept as they were ${tally.kept.length}, failed ${tally.failed.length}${tally.failed.length ? ` (${tally.failed.join(', ')})` : ''}`)
  console.log(tally.failed.length === 0 ? 'PASS: every asked day was reconstructed or already was; nothing overwritten' : 'FAIL: see the failed days above')
  process.exit(tally.failed.length === 0 ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
