// Capture, verbatim, every relay feed the consumers (NFL, EPL and other soccer, CBB, CFB) will read, and a SHAPE summary of each, so the decoders are written against what the relay really
// serves and not against CONTRACTS.md prose (probe-first; the authoring sandbox cannot reach *.workers.dev, so this runs on a runner).
// Writes outbox/captures/<stamp>/<name>.json (a body over MAX_WRITE bytes is not written, only measured) and outbox/captures/<stamp>/manifest.json:
//   per request: path, status, bytes, content-type, x-source, cache-control, and the shape of the body down to depth 3 (keys, types, array lengths, the first element's shape).
// The manifest's COVERAGE block says what was and was not requested (Rule 91): the denominator is printed with the result.
import { mkdirSync, writeFileSync } from 'node:fs'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const MAX_WRITE = 3 * 1024 * 1024
const stamp = new Date().toISOString().replace(/[-:]/g, '').slice(0, 13) + 'Z'
const dir = `outbox/captures/${stamp}`
mkdirSync(dir, { recursive: true })

const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
const today = et(new Date())
const dayOffset = n => et(new Date(Date.now() + n * 86400000))

/** The ESPN sport/league a slate row's `sport` label is read through. A label not here is recorded, not guessed. */
const LEAGUE_OF = {
  NFL: 'football/nfl', CFB: 'football/college-football', CBB: 'basketball/mens-college-basketball',
  EPL: 'soccer/eng.1', 'La Liga': 'soccer/esp.1', Bundesliga: 'soccer/ger.1', 'Serie A': 'soccer/ita.1', 'Ligue 1': 'soccer/fra.1',
  MLS: 'soccer/usa.1', 'EFL Championship': 'soccer/eng.2', Championship: 'soccer/eng.2',
}

function shape(v, depth) {
  if (v === null) return 'null'
  if (Array.isArray(v)) return depth <= 0 ? `array(${v.length})` : { array: v.length, first: v.length ? shape(v[0], depth - 1) : null }
  if (typeof v === 'object') {
    if (depth <= 0) return `object(${Object.keys(v).length} keys)`
    const o = {}
    const keys = Object.keys(v)
    for (const k of keys.slice(0, 60)) o[k] = shape(v[k], depth - 1)
    if (keys.length > 60) o['…'] = `${keys.length - 60} more keys`
    return o
  }
  return typeof v
}

const manifest = { capturedAt: new Date().toISOString(), today, relay: RELAY, requests: [], coverage: {} }
let ok = 0, failed = 0

async function pull(name, path) {
  const rec = { name, path }
  try {
    const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(40000) })
    const text = await r.text()
    rec.status = r.status
    rec.bytes = Buffer.byteLength(text)
    rec.contentType = r.headers.get('content-type')
    rec.xSource = r.headers.get('x-source')
    rec.cacheControl = r.headers.get('cache-control')
    if (r.ok && rec.bytes <= MAX_WRITE) { writeFileSync(`${dir}/${name}.json`, text); rec.written = true } else rec.written = false
    try { rec.shape = shape(JSON.parse(text), 3) } catch { rec.notJson = text.slice(0, 200) }
    r.ok ? ok++ : failed++
    manifest.requests.push(rec)
    return r.ok ? text : null
  } catch (e) {
    rec.error = String((e && e.message) || e)
    failed++
    manifest.requests.push(rec)
    return null
  }
}

// 1. The slate rows of a window of days, to find real ESPN event ids per sport (upcoming first: a Dossier opens on those; a final one second).
const rows = []
for (let n = -6; n <= 3; n++) {
  const day = dayOffset(n)
  const text = await pull(`context-${day}`, `/context/date/${day}?include=cbb`)
  if (!text) continue
  let j; try { j = JSON.parse(text) } catch { continue }
  for (const r of [...(j.games?.regular || []), ...(j.games?.postseason || [])]) rows.push({ day, ...r })
}
manifest.coverage.slateRows = rows.length
manifest.coverage.sportLabelsSeen = Object.fromEntries(Object.entries(rows.reduce((m, r) => ((m[r.sport] = (m[r.sport] || 0) + 1), m), {})))
manifest.coverage.sportLabelsWithNoLeague = Object.keys(manifest.coverage.sportLabelsSeen).filter(s => !LEAGUE_OF[s])

const isFinal = r => /final|post/i.test(String(r.status ?? r.state ?? '')) || (r.home_score != null && r.away_score != null && r.day < today)
const pickPer = (label, n) => {
  const mine = rows.filter(r => r.sport === label && r.espn_event_id)
  const upcoming = mine.filter(r => !isFinal(r) && r.day >= today)
  const done = mine.filter(isFinal).reverse()
  return [...upcoming.slice(0, n), ...done.slice(0, n)].slice(0, n + 1)
}

// 2. One summary per sport label seen (two for the sports that matter most): the shape of `seasonseries`, `boxscore.form`, `headToHeadGames` and so on is read from these.
const summaryEvents = []
for (const label of Object.keys(LEAGUE_OF)) {
  const n = ['NFL', 'EPL', 'CBB', 'CFB'].includes(label) ? 2 : 1
  for (const r of pickPer(label, n)) {
    const [sport, league] = LEAGUE_OF[label].split('/')
    const name = `summary-${league}-${r.espn_event_id}`
    await pull(name, `/espn-summary/sports/${sport}/${league}/summary?event=${r.espn_event_id}`)
    summaryEvents.push({ label, event: r.espn_event_id, day: r.day, home: r.home, away: r.away })
  }
}
manifest.coverage.summariesRequested = summaryEvents
manifest.coverage.sportsWithNoSummary = Object.keys(LEAGUE_OF).filter(l => !summaryEvents.some(e => e.label === l))

// 3. The slate-wide feeds, once each.
const NFL_FILES = ['team_epa.json', 'team_epa_recent.json', 'ngs-passing.json', 'ngs-receiving.json', 'ngs-rushing.json', 'nfl-injuries.json', 'snap-counts.json', 'depth-charts.json']
for (const f of NFL_FILES) await pull(`nflverse-${f.replace(/\.json$/, '')}`, `/nflverse/${f}`)
await pull('fpl-bootstrap-static', '/fpl/bootstrap-static')
const NFL_STANDINGS_PARAMS = '?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc'
await pull('standings-nfl', `/espn-standings/football/nfl/standings${NFL_STANDINGS_PARAMS}`)
await pull('standings-cfb', '/espn-standings/football/college-football/standings')
await pull('standings-cbb', '/espn-standings/basketball/mens-college-basketball/standings')
for (const l of ['eng.1', 'esp.1', 'ger.1', 'ita.1', 'fra.1', 'eng.2']) await pull(`standings-${l}`, `/espn-standings/soccer/${l}/standings`)
await pull('v2-games-cbb', `/v2/games?sport=cbb&date=${today}`)

manifest.coverage.requested = manifest.requests.length
manifest.coverage.ok = ok
manifest.coverage.failed = failed
manifest.coverage.note = `requested ${manifest.requests.length} routes: ${ok} answered 2xx, ${failed} did not. Summaries: ${summaryEvents.length} games across ${new Set(summaryEvents.map(e => e.label)).size} sport labels. NOT requested: any player-level route, any day outside ${dayOffset(-6)}..${dayOffset(3)}.`
writeFileSync(`${dir}/manifest.json`, JSON.stringify(manifest, null, 1))
console.log(manifest.coverage.note)
for (const r of manifest.requests) console.log(String(r.status ?? 'ERR').padEnd(4), String(r.bytes ?? '').padStart(9), r.xSource ?? '-', r.path)
if (ok === 0) process.exit(1)
