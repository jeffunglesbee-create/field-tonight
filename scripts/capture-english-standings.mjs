// Capture the four English men's league tables through the relay, verbatim (Rule 68 pre-build probe for the table-stakes gate): eng.1 (Premier League), eng.2 (Championship), eng.3 (League One),
// eng.4 (League Two). Runs on a runner (the authoring sandbox cannot reach *.workers.dev). Writes outbox/english-standings-<league>-<stamp>.json and a summary of what the feed STATES:
// each entry's `note` (the zone ESPN names, e.g. "Promotion") and the points at every zone boundary.
import { mkdirSync, writeFileSync } from 'node:fs'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const LEAGUES = ['eng.1', 'eng.2', 'eng.3', 'eng.4']
const stamp = new Date().toISOString().replace(/[-:]/g, '').slice(0, 13)
mkdirSync('outbox', { recursive: true })
const summary = { capturedAt: new Date().toISOString(), leagues: {} }
let ok = 0
for (const l of LEAGUES) {
  try {
    const r = await fetch(`${RELAY}/espn-standings/soccer/${l}/standings`, { signal: AbortSignal.timeout(25000) })
    const text = await r.text()
    writeFileSync(`outbox/english-standings-${l}-${stamp}.json`, text)
    if (!r.ok) { summary.leagues[l] = { status: r.status }; continue }
    const j = JSON.parse(text)
    const entries = (j.children?.[0]?.standings?.entries ?? j.standings?.entries ?? [])
    const pts = e => Number((e.stats.find(s => s.name === 'points') || {}).value)
    summary.leagues[l] = { status: 200, teams: entries.length,
      rows: entries.map((e, i) => ({ rank: i + 1, team: e.team.displayName, points: pts(e), note: e.note ? { description: e.note.description, rank: e.note.rank } : null })) }
    ok++
  } catch (e) { summary.leagues[l] = { error: String(e && e.message || e) } }
}
writeFileSync(`outbox/english-standings-summary-${stamp}.json`, JSON.stringify(summary, null, 1))
for (const [l, v] of Object.entries(summary.leagues)) console.log(l, v.status ?? v.error, v.teams ?? '', v.rows ? [...new Set(v.rows.map(r => r.note ? r.note.description : '(none)'))].join(' | ') : '')
if (ok === 0) process.exit(1)
