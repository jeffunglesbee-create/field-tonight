// Runner only (the authoring sandbox cannot reach *.workers.dev). Reads ESPN match summaries through the relay (the copy the page decodes) and answers, for every
// `lastFiveGames` entry: how does the entry's `atVs` relate to which side the club was (`homeTeamId` / `awayTeamId`)?
//
// Written 2026-12-04 after the first live college Dossier run: the decoder rejected Duke v Harvard (event 401909569) with `event 401909568: atVs is "vs" but team 150 is
// the away side`. The 115 `lastFiveGames` events in the 14 committed summary captures held 53 vs/home and 62 @/away and NO vs/away, so that pairing was UNOBSERVED, not
// impossible, and the decoder's guard had been written from that absence. This probe asks the live data, with the denominator printed beside the answer (Rule 91), and
// for the events that break the guard it reads ESPN's own `neutralSite` on the past game's summary (`header.competitions[0].neutralSite`), because a cause named from
// the shape alone would be a premise nobody tested.
//
// Inputs (environment):
//   SUMMARY_SPORT   CBB (default) or CFB: which ESPN path, and which slate label.
//   SUMMARY_EVENTS  comma list of ESPN event ids: each is written VERBATIM to outbox/captures/capture-summary/summary-<league>-<id>.json (a fixture source) and scanned.
//   SUMMARY_DAYS    comma list of YYYY-MM-DD: those days' slate rows of that sport are scanned (not written), up to SUMMARY_MAX summaries in all (default 20).
// Output: outbox/capture-summary-latest.json. Exit 1 only if no summary answered.
// Usage: node scripts/capture-summary.mjs [--self-test]
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const SPORTS = { CBB: { path: 'basketball/mens-college-basketball', league: 'mens-college-basketball' }, CFB: { path: 'football/college-football', league: 'college-football' } }

/** Which side the club was in a lastFiveGames event, by the ids the entry itself carries: 'home', 'away' or 'neither'. Pure. */
export const sideOf = (club, e) => (String(e.homeTeamId) === String(club) ? 'home' : String(e.awayTeamId) === String(club) ? 'away' : 'neither')

/** `atVs/side`, e.g. "vs/away". Pure. */
export const pairing = (club, e) => `${e.atVs}/${sideOf(club, e)}`

/** Every lastFiveGames event of one summary body: the pairing counts and, per event, what is needed to look the event up. Pure. */
export const tally = summary => {
  const counts = {}
  const events = []
  for (const t of summary.lastFiveGames ?? []) {
    for (const e of t.events ?? []) {
      const p = pairing(t.team?.id, e)
      counts[p] = (counts[p] ?? 0) + 1
      events.push({ pairing: p, club: String(t.team?.id), id: String(e.id), date: e.gameDate, homeTeamId: String(e.homeTeamId), awayTeamId: String(e.awayTeamId), opponent: e.opponent?.abbreviation ?? null, score: e.score ?? null, result: e.gameResult ?? null })
    }
  }
  return { counts, events }
}

/** What ESPN's own header says about one game: neutralSite and which team it calls home. Pure. */
export const headerOf = summary => {
  const c = summary.header?.competitions?.[0]
  return { neutralSite: c?.neutralSite ?? null, homeId: String((c?.competitors ?? []).find(x => x.homeAway === 'home')?.id ?? ''), venue: summary.gameInfo?.venue?.fullName ?? null }
}

const selfTest = () => {
  // TEST DATA for the pure functions (invented shapes, labelled so: nothing here is a capture).
  const ev = (id, atVs, home, away) => ({ id, atVs, homeTeamId: home, awayTeamId: away, gameDate: 'd', score: 's', gameResult: 'W', opponent: { abbreviation: 'X' } })
  const s = { lastFiveGames: [{ team: { id: '150' }, events: [ev('1', 'vs', '150', '9'), ev('2', '@', '9', '150'), ev('3', 'vs', '9', '150'), ev('4', '@', '150', '9'), ev('5', 'vs', '8', '9'), ev('6', 'vs', '150', '7')] }] }
  const t = tally(s)
  const ok = t.counts['vs/home'] === 2 && t.counts['@/away'] === 1 && t.counts['vs/away'] === 1 && t.counts['@/home'] === 1 && t.counts['vs/neither'] === 1 && t.events.length === 6
    && t.events.find(e => e.id === '3').pairing === 'vs/away' && t.events.find(e => e.id === '3').awayTeamId === '150'
  const h = headerOf({ header: { competitions: [{ neutralSite: true, competitors: [{ id: 41, homeAway: 'home' }, { id: 150, homeAway: 'away' }] }] }, gameInfo: { venue: { fullName: 'V' } } })
  const okH = h.neutralSite === true && h.homeId === '41' && h.venue === 'V' && headerOf({}).neutralSite === null
  // Rule 90: a wrong expectation (the old guard's belief, that vs always means home) must be refused, or this self-test cannot fail.
  const wrong = t.counts['vs/away'] === undefined
  if (!ok || !okH || wrong) { console.error('capture-summary self-test FAILED', JSON.stringify({ ok, okH, wrong, counts: t.counts })); process.exit(1) }
  console.log('capture-summary self-test: ok (the deliberately wrong expectation was refused)')
}

const run = async () => {
  const sport = process.env.SUMMARY_SPORT || 'CBB'
  const cfg = SPORTS[sport]
  if (!cfg) { console.error(`SUMMARY_SPORT must be one of ${Object.keys(SPORTS).join(', ')}; got ${sport}`); process.exit(2) }
  const explicit = (process.env.SUMMARY_EVENTS || '').split(',').map(x => x.trim()).filter(Boolean)
  const days = (process.env.SUMMARY_DAYS || '').split(',').map(x => x.trim()).filter(Boolean)
  const max = Number(process.env.SUMMARY_MAX || 20)
  const outDir = 'outbox/captures/capture-summary'
  mkdirSync(outDir, { recursive: true })
  const get = async path => { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(40000) }); return { status: r.status, text: await r.text() } }
  const summaryOf = async id => {
    const r = await get(`/espn-summary/sports/${cfg.path}/summary?event=${id}`).catch(e => ({ status: 0, text: String(e) }))
    if (r.status !== 200) return { status: r.status, bytes: r.text.length, body: null, text: r.text }
    try { return { status: 200, bytes: r.text.length, body: JSON.parse(r.text), text: r.text } } catch { return { status: 200, bytes: r.text.length, body: null, text: r.text } }
  }

  // The slate rows to scan: this sport's rows with an ESPN event id, for the named days.
  const slate = []
  for (const day of days) {
    const r = await get(`/context/date/${day}?include=cbb`).catch(e => ({ status: 0, text: String(e) }))
    let rows = []
    if (r.status === 200) { try { const j = JSON.parse(r.text); rows = [...(j.games?.regular || []), ...(j.games?.postseason || [])].filter(g => g.sport === sport && g.espn_event_id) } catch { /* named below */ } }
    console.log(`slate ${day}: status ${r.status}, ${rows.length} ${sport} rows with an event id`)
    for (const g of rows) slate.push({ day, id: String(g.espn_event_id), home: g.home, away: g.away })
  }
  const ids = [...new Set([...explicit, ...slate.map(x => x.id)])].slice(0, Math.max(max, explicit.length))

  const scanned = []
  const allEvents = new Map() // past-event id -> its tally entry (first sight)
  for (const id of ids) {
    const s = await summaryOf(id)
    const rec = { id, explicit: explicit.includes(id), status: s.status, bytes: s.bytes }
    if (s.body) {
      const t = tally(s.body)
      rec.counts = t.counts
      rec.header = headerOf(s.body)
      for (const e of t.events) if (!allEvents.has(e.id)) allEvents.set(e.id, e)
      if (rec.explicit && s.bytes <= 700000) { writeFileSync(`${outDir}/summary-${cfg.league}-${id}.json`, s.text); rec.written = true }
    }
    scanned.push(rec)
  }

  // Every distinct past event by pairing; read ESPN's own flags on the past game's summary: all of the pairings the old guard did not allow, and up to 8 of each that it did.
  const byPairing = {}
  for (const e of allEvents.values()) (byPairing[e.pairing] ??= []).push(e)
  const reads = {}
  for (const [p, list] of Object.entries(byPairing)) {
    const take = p === 'vs/home' || p === '@/away' ? list.slice(0, 8) : list
    reads[p] = { distinct: list.length, read: [] }
    for (const e of take) {
      const s = await summaryOf(e.id)
      const h = s.body ? headerOf(s.body) : null
      reads[p].read.push({ id: e.id, club: e.club, date: e.date, opponent: e.opponent, score: e.score, result: e.result, entryHomeTeamId: e.homeTeamId, entryAwayTeamId: e.awayTeamId, status: s.status, neutralSite: h?.neutralSite ?? null, headerHomeId: h?.homeId ?? null, venue: h?.venue ?? null, entryAgreesWithHeader: h ? h.homeId === e.homeTeamId : null })
    }
  }

  const totals = {}
  for (const r of scanned) for (const [p, n] of Object.entries(r.counts ?? {})) totals[p] = (totals[p] ?? 0) + n
  const answered = scanned.filter(r => r.status === 200 && r.counts).length
  const note = `scanned ${answered} of ${scanned.length} requested ${sport} summaries (${explicit.length} named, ${slate.length} slate rows over ${days.length} days, capped at ${max}); ${[...allEvents.values()].length} distinct lastFiveGames events; pairings (every lastFiveGames entry, not distinct): ${JSON.stringify(totals)}; `
    + `neutralSite read on ${Object.values(reads).reduce((a, r) => a + r.read.filter(x => x.neutralSite !== null).length, 0)} of ${Object.values(reads).reduce((a, r) => a + r.read.length, 0)} past games looked up (of ${allEvents.size} distinct)`
  writeFileSync('outbox/capture-summary-latest.json', JSON.stringify({ capturedAt: new Date().toISOString(), sport, coverage: { requested: scanned.length, answered, distinctEvents: allEvents.size, note }, totals, reads, scanned }, null, 1))
  console.log(note)
  for (const [p, r] of Object.entries(reads)) {
    console.log(`${p}: ${r.distinct} distinct events, ${r.read.length} read`)
    for (const x of r.read) console.log(`  ${x.id} ${x.date} club ${x.club} vs ${x.opponent} ${x.score} ${x.result} | entry home ${x.entryHomeTeamId} away ${x.entryAwayTeamId} | header home ${x.headerHomeId} neutralSite=${x.neutralSite} venue=${x.venue} | status ${x.status}`)
  }
  if (answered === 0) process.exit(1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await run() }
