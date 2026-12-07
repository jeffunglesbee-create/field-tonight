// Fetch the relay's slate for every day the captured EFL listings can name, for the join census (src/EflCensusMain.fs, .github/workflows/efl-listings-join-census.yml).
//
//   node scripts/efl-census-fetch.mjs --captures <dir> --out <dir> [--record <file>]     fetch GET /context/date/<day> for each day, write <out>/context-<day>.json
//   node scripts/efl-census-fetch.mjs --from-record <file> --out <dir>                    rebuild <out>/context-<day>.json from a committed record (no network)
//   node scripts/efl-census-fetch.mjs --self-test
//
// WHY A SCRIPT, AND WHY ON A RUNNER: the authoring sandbox cannot reach *.workers.dev (docs in field-relay-nba: relay-from-the-sandbox.md). `/context/date` reads ONLY the archive (it
// spends no vendor credit and writes nothing: field-relay-nba src/index.js, the comment above `seedCbbArchive`), and the page asks it on every load.
//
// The window: from the day before the first capture to 21 days after the last (World Soccer Talk lists about three weeks ahead). A day the relay does not answer with HTTP 200 is a PROBLEM
// and the exit status says so: a day missing from the slate directory would otherwise read, in the census, as "the relay holds no game that day" (Rule 91: the denominator is the days
// asked, and the manifest lists every one).
//
// `--record` writes only the EFL rows, verbatim, per day: the relay's own spellings of 72 clubs, small enough to commit and the input a later census or a Rule 90 break runs against with no
// network. The full per-day files are what the census reads on the runner (other sports are how it tells a Serie A programme from a missed alias).
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const DAYS_AFTER = 21

/** Exact labels (Rule 50): the five EFL competitions as the relay's `sport` field spells them. */
export const EFL_SPORTS = new Set(['EFL Championship', 'EFL League One', 'EFL League Two', 'EFL Cup', 'EFL Trophy'])
export const isEflRow = row => !!row && typeof row.sport === 'string' && EFL_SPORTS.has(row.sport)

const addDays = (iso, n) => new Date(Date.parse(iso + 'T00:00:00Z') + n * 86400000).toISOString().slice(0, 10)

/** The ISO days from `first` to `last`, inclusive. */
export const daysBetween = (first, last) => {
  const out = []
  for (let d = first; d <= last; d = addDays(d, 1)) out.push(d)
  return out
}

/** The days to ask for, from the `capturedAt` of each capture. */
export const windowFor = capturedAts => {
  if (!capturedAts.length) throw new Error('no capture to take a window from')
  const days = capturedAts.map(s => s.slice(0, 10)).sort()
  return daysBetween(addDays(days[0], -1), addDays(days[days.length - 1], DAYS_AFTER))
}

/** A payload in the relay's shape holding only the EFL rows of `rows`, for `day`. */
export const eflPayload = (day, rows) => ({ ok: true, date: day, games: { regular: rows.filter(isEflRow), postseason: [] }, briefs: [], series: [], standings: [] })

const get = async (url, tries = 3) => {
  let last = null
  for (let i = 1; i <= tries; i++) {
    try {
      const r = await fetch(url, { signal: AbortSignal.timeout(40000) })
      return { status: r.status, text: await r.text() }
    } catch (e) { last = String((e && e.message) || e); await new Promise(res => setTimeout(res, i * 2000)) }
  }
  return { status: 0, text: '', error: last }
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  eq('a window runs from the day before the first capture to 21 days after the last', (w => [w[0], w[w.length - 1], w.length])(windowFor(['2026-12-06T17:31:00Z', '2026-12-01T16:55:18Z'])), ['2026-11-30', '2026-12-27', 28])
  eq('the days are consecutive across a month end', daysBetween('2026-11-29', '2026-12-02'), ['2026-11-29', '2026-11-30', '2026-12-01', '2026-12-02'])
  eq('the five EFL labels are EFL rows, exactly', ['EFL Championship', 'EFL League One', 'EFL League Two', 'EFL Cup', 'EFL Trophy'].map(s => isEflRow({ sport: s })), [true, true, true, true, true])
  eq('a near miss is not (Rule 50: no substring)', ['EFL', 'EFL Championship ', 'Championship', 'efl cup', 'EPL'].map(s => isEflRow({ sport: s })), [false, false, false, false, false])
  eq('no row and a row with no sport are not', [isEflRow(null), isEflRow({}), isEflRow({ sport: 7 })], [false, false, false])
  eq('the payload keeps only the EFL rows, verbatim', eflPayload('2026-12-05', [{ sport: 'EPL', id: 'a' }, { sport: 'EFL Cup', id: 'b', extra: 1 }]).games.regular, [{ sport: 'EFL Cup', id: 'b', extra: 1 }])
  let threw = false
  try { windowFor([]) } catch { threw = true }
  eq('no capture is an error, not an empty window', threw, true)
  // the deliberately wrong expectation: it must be refused, or the comparison above is not comparing
  const n0 = bad.length
  eq('MUST-FAIL', daysBetween('2026-12-01', '2026-12-02'), ['2026-12-01'])
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('efl-census-fetch self-test: ok (the deliberately wrong expectation was refused)')
}

const arg = name => (process.argv.includes(name) ? process.argv[process.argv.indexOf(name) + 1] : null)

const main = async () => {
  if (process.argv.includes('--self-test')) return selfTest()
  const out = arg('--out')
  if (!out) { console.error('usage: see the header of this file'); process.exit(2) }
  mkdirSync(out, { recursive: true })

  const fromRecord = arg('--from-record')
  if (fromRecord) {
    const rec = JSON.parse(readFileSync(fromRecord, 'utf8'))
    for (const d of rec.days) writeFileSync(`${out}/context-${d.day}.json`, JSON.stringify(eflPayload(d.day, d.rows)))
    console.log(`rebuilt ${rec.days.length} slate day(s) from ${fromRecord} (EFL rows only, as recorded ${rec.fetchedAt})`)
    return
  }

  const capDir = arg('--captures')
  if (!capDir) { console.error('--captures <dir> is required'); process.exit(2) }
  const capturedAts = readdirSync(capDir).filter(f => f.endsWith('.json') && f !== 'latest.json').map(f => JSON.parse(readFileSync(`${capDir}/${f}`, 'utf8')).capturedAt)
  const days = windowFor(capturedAts)
  const manifest = { fetchedAt: new Date().toISOString(), relay: RELAY, captures: capturedAts.length, requested: days.length, days: [] }
  const record = { fetchedAt: manifest.fetchedAt, days: [] }
  let problems = 0
  for (const day of days) {
    const r = await get(`${RELAY}/context/date/${day}`)
    const entry = { day, status: r.status, bytes: Buffer.byteLength(r.text) }
    if (r.error) entry.error = r.error
    if (r.status === 200) {
      let payload = null
      try { payload = JSON.parse(r.text) } catch { entry.notJson = r.text.slice(0, 120) }
      if (payload) {
        writeFileSync(`${out}/context-${day}.json`, r.text)
        const rows = [...(payload.games?.regular ?? []), ...(payload.games?.postseason ?? [])]
        entry.rows = rows.length
        entry.eflRows = rows.filter(isEflRow).length
        record.days.push({ day, rows: rows.filter(isEflRow) })
      } else problems++
    } else problems++
    manifest.days.push(entry)
    console.log(`${day}  HTTP ${entry.status}  ${entry.bytes} bytes  ${entry.rows ?? '-'} rows  ${entry.eflRows ?? '-'} EFL${entry.error ? '  ' + entry.error : ''}`)
  }
  manifest.problems = problems
  writeFileSync(`${out}/manifest.json`, JSON.stringify(manifest, null, 1) + '\n')
  if (arg('--record')) writeFileSync(arg('--record'), JSON.stringify(record) + '\n')
  console.log(`COVERAGE: asked ${days.length} day(s) ${days[0]}..${days[days.length - 1]}, answered ${days.length - problems}, problems ${problems}`)
  if (problems) { console.error(`${problems} day(s) not answered with a readable HTTP 200: the census would read them as "no slate".`); process.exit(1) }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) await main()
