// Probe (runner only; the authoring sandbox cannot reach *.workers.dev): does an NFL game's ESPN summary carry `seasonseries` and `lastFiveGames`, and in what shape?
// Slice 0's capture had three NFL summaries (Chiefs at Rams, scheduled; two finals) and NONE carried `seasonseries`; the plan says the NFL's head-to-head comes from it.
// One summary per NFL slate row of today-8..today+6 is requested (the first run, -1..+6, found ONE NFL row: the relay has no slate for the days ahead yet, and the one game was already in progress and had lost its lastFiveGames; the last week's finished divisional games are in the wider window); the result is ONE compact record per game (status, whether each key is present, the series' own label and counts), and
// up to two summaries that DO carry a series are written verbatim as fixtures. Coverage is printed beside the result (Rule 91): how many NFL rows were seen and how many summaries answered.
import { mkdirSync, writeFileSync } from 'node:fs'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
const dayOffset = n => et(new Date(Date.now() + n * 86400000))
const outDir = 'outbox/captures/probe-nfl-series'
mkdirSync(outDir, { recursive: true })

const get = async path => {
  const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(40000) })
  return { status: r.status, text: await r.text() }
}

const rows = []
const days = []
for (let n = -8; n <= 6; n++) {
  const day = dayOffset(n); days.push(day)
  const r = await get(`/context/date/${day}`).catch(e => ({ status: 0, text: String(e) }))
  if (r.status !== 200) { console.log(`context ${day}: status ${r.status}`); continue }
  let j; try { j = JSON.parse(r.text) } catch { console.log(`context ${day}: not JSON`); continue }
  for (const g of [...(j.games?.regular || []), ...(j.games?.postseason || [])]) if (g.sport === 'NFL' && g.espn_event_id) rows.push({ day, id: String(g.espn_event_id), home: g.home, away: g.away })
}

const results = []
let written = 0
for (const row of rows) {
  const r = await get(`/espn-summary/sports/football/nfl/summary?event=${row.id}`).catch(e => ({ status: 0, text: String(e) }))
  const rec = { ...row, status: r.status, bytes: r.text.length }
  if (r.status === 200) {
    try {
      const d = JSON.parse(r.text)
      const ss = d.seasonseries
      rec.state = d.header?.competitions?.[0]?.status?.type?.name ?? null
      rec.hasSeasonseries = ss !== undefined
      rec.seasonseries = Array.isArray(ss) ? ss.map(s => ({ type: s.type, title: s.title, label: s.seriesLabel, shortSummary: s.shortSummary, summary: s.summary, seriesScore: s.seriesScore, totalCompetitions: s.totalCompetitions, events: (s.events || []).length, completed: s.completed })) : (ss === undefined ? null : `not an array: ${typeof ss}`)
      rec.hasLastFiveGames = d.lastFiveGames !== undefined
      rec.lastFiveGames = Array.isArray(d.lastFiveGames) ? d.lastFiveGames.map(t => ({ team: t.team?.abbreviation, events: (t.events || []).length })) : null
      rec.topKeys = Object.keys(d)
      if (ss !== undefined && written < 2) { writeFileSync(`${outDir}/summary-nfl-${row.id}.json`, r.text); written++; rec.written = true }
    } catch (e) { rec.notJson = r.text.slice(0, 200) }
  }
  results.push(rec)
}

const coverage = { days, nflRows: rows.length, answered: results.filter(r => r.status === 200).length, withSeasonseries: results.filter(r => r.hasSeasonseries).length, withLastFiveGames: results.filter(r => r.hasLastFiveGames).length,
  note: `checked ${results.length} NFL summaries of ${rows.length} NFL slate rows over ${days.length} days (${days[0]}..${days[days.length - 1]}); ${results.filter(r => r.hasSeasonseries).length} carry seasonseries, ${results.filter(r => r.hasLastFiveGames).length} carry lastFiveGames` }
writeFileSync('outbox/probe-summary-series-latest.json', JSON.stringify({ capturedAt: new Date().toISOString(), coverage, results }, null, 1))
console.log(coverage.note)
for (const r of results) console.log(`${r.day} ${String(r.away).padEnd(11)} @ ${String(r.home).padEnd(11)} ${r.id} status ${r.status} ${r.state ?? ''} seasonseries=${r.hasSeasonseries} lastFive=${r.hasLastFiveGames}${r.hasSeasonseries ? ' ' + JSON.stringify(r.seasonseries) : ''}`)
if (results.length === 0 || coverage.answered === 0) process.exit(1)
