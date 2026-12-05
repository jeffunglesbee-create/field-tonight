// Step 1 pre-build probes (Rule 68 / Probe-First):
//   1. /fpl/fixtures — EPL remaining schedule passthrough
//   2. /espn-standings/soccer/uefa.europa/standings — UEL standings shape & zones
//   3. /espn-standings/soccer/uefa.europa.conf/standings — UECL standings shape & zones
//   4. /espn-scoreboard/sports/soccer/uefa.champions/scoreboard?dates=20261208-20261210 — whether ESPN scoreboard via relay accepts a date range
// Runs on a runner (the sandbox cannot reach *.workers.dev). Writes outbox/season-probes-<stamp>/manifest.json and raw payloads.
import { mkdirSync, writeFileSync } from 'node:fs'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const stamp = new Date().toISOString().replace(/[-:]/g, '').slice(0, 13) + 'Z'
const dir = `outbox/season-probes-${stamp}`
mkdirSync(dir, { recursive: true })

const PROBES = [
  { name: 'fpl-fixtures', path: '/fpl/fixtures' },
  { name: 'standings-uel', path: '/espn-standings/soccer/uefa.europa/standings' },
  { name: 'standings-uecl', path: '/espn-standings/soccer/uefa.europa.conf/standings' },
  { name: 'scoreboard-ucl-range', path: '/espn-scoreboard/sports/soccer/uefa.champions/scoreboard?dates=20261208-20261210' },
  { name: 'scoreboard-ucl-single', path: '/espn-scoreboard/sports/soccer/uefa.champions/scoreboard?dates=20261208' },
]

const manifest = { capturedAt: new Date().toISOString(), relay: RELAY, results: {} }
let ok = 0

for (const p of PROBES) {
  const rec = { path: p.path }
  try {
    const r = await fetch(RELAY + p.path, { signal: AbortSignal.timeout(30000) })
    const text = await r.text()
    rec.status = r.status
    rec.bytes = Buffer.byteLength(text)
    if (r.ok) {
      writeFileSync(`${dir}/${p.name}.json`, text)
      const j = JSON.parse(text)
      if (Array.isArray(j)) rec.shape = { type: 'array', length: j.length, sampleKeys: j[0] ? Object.keys(j[0]) : [] }
      else if (j.events) rec.shape = { type: 'scoreboard', events: j.events.length, dates: [...new Set(j.events.map(e => (e.date || '').slice(0, 10)))].sort() }
      else if (j.children?.[0]?.standings?.entries || j.standings?.entries) {
        const entries = j.children?.[0]?.standings?.entries ?? j.standings?.entries ?? []
        rec.shape = { type: 'standings', entries: entries.length, zones: [...new Set(entries.map(e => e.note?.description ?? '(none)'))] }
      } else rec.shape = { type: 'object', keys: Object.keys(j) }
      ok++
    } else {
      rec.bodyHead = text.slice(0, 300)
    }
  } catch (e) {
    rec.error = String((e && e.message) || e)
  }
  manifest.results[p.name] = rec
  console.log(p.name, rec.status ?? rec.error, JSON.stringify(rec.shape ?? rec.bodyHead ?? ''))
}

writeFileSync(`${dir}/manifest.json`, JSON.stringify(manifest, null, 2) + '\n')
if (ok === 0) process.exit(1)
