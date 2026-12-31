// outbox/soccer-archive-brief-ask-probe-2026-12-31.mjs
//
// The page's own archive-brief ASK and DECODER, run over the live relay's slates. For each date the slate is decoded with the page's compiled
// `Desk.decodePayload`; for every game the page would ask for (final by `Desk.gameState`, a sport from `GioJournalism.askSport`, an ESPN id and a day:
// the conditions of `wantGioJournalism` in src/Program.fs) the URL is built with the page's `GioJournalism.route`, fetched from the live relay, and
// the body is decoded with the page's `GioJournalism.fromString`. scripts/render-check.mjs (section BC) proves this join in a browser on ONE match;
// this counts it over every competition a slate holds. Read-only: GET requests.
//
// Usage: node outbox/soccer-archive-brief-ask-probe-2026-12-31.mjs <YYYY-MM-DD> [<YYYY-MM-DD> ...] [--out file.json]
// Exit 0 only when at least one soccer game was asked for and every soccer game asked for answered 200 with a body the page decodes.
// Exit 2 when build/ does not carry the change (run `npm run build` first): build/ is a copy of src/, and this script reads the copy.
//
// COVERAGE (Rule 91): the dates named; the slate's rows as the page's decoder gives them (regular and postseason), before the page removes a row it
// shows as a twin of another; final or not as of the moment this runs. It opens no browser and says nothing about what is drawn.
import { writeFileSync } from 'node:fs'
import { decodePayload, gameState, sportMeta, sportOfString } from '../build/Desk.js'
import { askSport, route, fromString } from '../build/GioJournalism.js'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const argv = process.argv.slice(2)
const outFile = argv.includes('--out') ? argv[argv.indexOf('--out') + 1] : null
const dates = argv.filter((a, i) => /^\d{4}-\d{2}-\d{2}$/.test(a) && argv[i - 1] !== '--out')
if (dates.length === 0) { console.error('name at least one date (YYYY-MM-DD)'); process.exit(2) }

// The copy must be the changed page. Before 2026-12-31 the compiled askSport gave nothing for a soccer competition.
if (askSport(sportOfString('EPL')) !== 'EPL' || askSport(sportOfString('NBA')) !== 'nba' || askSport(sportOfString('AFL')) != null) {
  console.error('build/ does not carry the soccer ask (EPL -> "EPL", NBA -> "nba", AFL -> nothing): run `npm run build` and try again')
  process.exit(2)
}

const get = async url => {
  for (let attempt = 1; ; attempt++) {
    try {
      const res = await fetch(url, { signal: AbortSignal.timeout(30000) })
      return { status: res.status, text: await res.text() }
    } catch (e) {
      if (attempt === 3) return { status: 0, text: String(e.message ?? e) }
      await new Promise(r => setTimeout(r, 1500 * attempt))
    }
  }
}

const rows = []          // one per game the page would ask for
const slates = []
for (const date of dates) {
  const s = await get(`${RELAY}/context/date/${date}`)
  if (s.status !== 200) { slates.push({ date, status: s.status, decoded: false }); continue }
  const p = decodePayload(s.text)
  if (p.tag !== 0) { slates.push({ date, status: 200, decoded: false, why: String(p.fields[0]).slice(0, 200) }); continue }
  const games = [...p.fields[0].Regular].map(g => ({ g, list: 'regular' })).concat([...p.fields[0].Postseason].map(g => ({ g, list: 'postseason' })))
  let final = 0, soccerFinal = 0, soccerFinalNoId = 0
  const notAsked = {}   // final soccer rows the page does not ask for, by competition: no ESPN id, or no day
  for (const { g, list } of games) {
    const meta = sportMeta(g.Sport)
    const isFinal = gameState(g).tag === 2   // Scheduled 0, InProgress 1, Final 2 (build/Desk.js, GameState.cases)
    if (!isFinal) continue
    final++
    if (meta.IsSoccer) soccerFinal++
    const sport = askSport(g.Sport)
    if (sport == null) continue
    if (g.EspnEventId == null || g.Day == null) { if (meta.IsSoccer) { soccerFinalNoId++; notAsked[meta.Label] = (notAsked[meta.Label] ?? 0) + 1 }; continue }
    rows.push({ date, list, id: g.Id, label: meta.Label, soccer: meta.IsSoccer, sport, home: g.Home, away: g.Away, path: route(sport, g.Day, g.EspnEventId) })
  }
  slates.push({ date, status: 200, decoded: true, games: games.length, final, soccerFinal, soccerFinalNoId, soccerFinalNoIdByCompetition: notAsked })
}

// Four at a time: the route reads D1 and, for a soccer match, R2. It answers with max-age 300.
let next = 0
const work = async () => {
  for (;;) {
    const r = rows[next++]
    if (!r) return
    const a = await get(RELAY + r.path)
    r.status = a.status
    if (a.status !== 200) { r.note = a.text.slice(0, 160); continue }
    const d = fromString(a.text)
    r.decoded = d.tag === 0
    if (!r.decoded) { r.note = String(d.fields[0]).slice(0, 300); continue }
    const b = d.fields[0]
    r.clauses = [...b.Clauses].length
    r.notes = [...b.ActorMemory].length
    r.kicker = `${b.ShapeLabel} · ${b.ArchiveWindow}`
    r.shapeLabel = b.ShapeLabel
    let raw = null
    try { raw = JSON.parse(a.text) } catch { /* the decoder already read it */ }
    r.level = raw && raw.score && raw.score.home === raw.score.away
  }
}
await Promise.all([work(), work(), work(), work()])

const tally = list => {
  const by = {}
  for (const r of list) {
    const t = (by[r.label] ??= { asked: 0, ok200: 0, decoded: 0, drawn: 0, withNotes: 0 })
    t.asked++
    if (r.status === 200) t.ok200++
    if (r.decoded) t.decoded++
    if (r.decoded && r.clauses > 0) t.drawn++
    if (r.decoded && r.notes > 0) t.withNotes++
  }
  return by
}
const soccer = rows.filter(r => r.soccer), other = rows.filter(r => !r.soccer)
const bad = soccer.filter(r => r.status !== 200 || !r.decoded)
const sum = list => ({ asked: list.length, ok200: list.filter(r => r.status === 200).length, decoded: list.filter(r => r.decoded).length,
  drawn: list.filter(r => r.decoded && r.clauses > 0).length, withNotes: list.filter(r => r.decoded && r.notes > 0).length })
const level = soccer.filter(r => r.decoded && r.level)
const levelLabels = {}
for (const r of level) levelLabels[r.shapeLabel] = (levelLabels[r.shapeLabel] ?? 0) + 1
const slatesOk = slates.every(s => s.decoded)
const pass = slatesOk && soccer.length > 0 && bad.length === 0
const reasonOf = r => { if (r.status === 200) return '200, not decoded by the page'; try { return `${r.status} ${JSON.parse(r.note).error}` } catch { return `${r.status} ${String(r.note ?? '').slice(0, 60)}` } }
const reasons = {}
for (const r of bad) { const k = `${r.label}: ${reasonOf(r)}`; reasons[k] = (reasons[k] ?? 0) + 1 }
const manifest = {
  readAt: new Date().toISOString(), relay: RELAY, dates, slates,
  soccer: { ...sum(soccer), byCompetition: tally(soccer), levelFinishes: level.length, levelFinishLabelsServed: levelLabels },
  otherSports: { ...sum(other), bySport: tally(other) },
  notAnsweredOrNotDecodedReasons: reasons,
  notAnsweredOrNotDecoded: bad.map(r => ({ date: r.date, id: r.id, label: r.label, path: r.path, status: r.status, decoded: r.decoded ?? null, note: r.note ?? null })),
  otherSportsNot200: other.filter(r => r.status !== 200 || !r.decoded).map(r => ({ date: r.date, id: r.id, label: r.label, status: r.status, decoded: r.decoded ?? null, note: r.note ?? null })),
  pass,
}
if (outFile) writeFileSync(outFile, JSON.stringify({ ...manifest, rows }, null, 1) + '\n')
console.log(JSON.stringify(manifest, null, 1))
const s = manifest.soccer
console.log(`checked ${s.asked} soccer games the page would ask for on ${dates.length} date(s) (${slates.map(x => x.date + ': ' + (x.decoded ? `${x.soccerFinal} final soccer rows, ${x.soccerFinalNoId} with no ESPN id or day` : 'SLATE NOT READ')).join('; ')})`)
console.log(`answered 200: ${s.ok200} of ${s.asked}; decoded by the page: ${s.decoded} of ${s.asked}; with a sentence to draw: ${s.drawn}; with player notes: ${s.withNotes}`)
if (bad.length) console.log(`not answered 200 or not decoded: ${bad.length} (${Object.entries(reasons).map(([k, n]) => `${n} x ${k}`).join('; ')})`)
console.log(pass ? 'RESULT: PASS (every soccer game asked for answered 200 and the page decodes it)' : 'RESULT: FAIL')
process.exit(pass ? 0 : 1)
