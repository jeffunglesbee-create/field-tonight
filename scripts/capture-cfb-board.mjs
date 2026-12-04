// Capture, verbatim, the relay's college football BOARD for one ET day: GET /v2/games?sport=cfb&date=<day> (field-relay-nba CONTRACTS.md, "GET /v2/games?sport=cfb — the vendor's values on
// each side"). The browser gate's board was SYNTHETIC (invented numbers, one invented game, in the contract's shape) because no capture of this endpoint existed: scripts/capture-feeds.mjs reads
// the CBB board and never the CFB one. This reads the real one, on a runner (the authoring sandbox cannot reach *.workers.dev), and keeps it only if it is a USABLE board: the relay says the
// values were attached, every side carries a digit-string `teamId` and the `cfbd` key, every value is a number or null, the event ids are unique, and the envelope's `sides` and `joined` equal
// what the games hold. A board the relay says it is still building (`why: building`: the join is built in the background after a cold cache) is asked for again; every other refusal is final.
//
// Owner ruling, 2026-12-04, asked whether a snapshot of this board may be committed to this PUBLIC repository (the vendor's Terms bar publishing its API Data as a standalone dataset, and allow
// "reasonable portions" shown within a product; the question was recorded as Rule 45, a human's): "the board snapshot qualifies, decide from there". The reading is the owner's, not mine; ONE day
// of ONE board is the whole of it. The record (outbox/cfb-board-capture-latest.json) holds counts and the envelope, never a vendor number: those live only in the capture file itself.
//
// Writes outbox/captures/cfb-board-<day>.json (the body byte for byte) and outbox/cfb-board-capture-latest.json. Usage: node scripts/capture-cfb-board.mjs | --self-test
import { mkdirSync, writeFileSync } from 'node:fs'
import { createHash } from 'node:crypto'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const DAY = process.env.CFB_BOARD_DAY || '2026-12-04'
const ATTEMPTS = 6
const WAIT_MS = 10000
const SOURCE = 'api.collegefootballdata.com'
const FIELDS = ['elo', 'spRating', 'spRank', 'fpi']

const isNum = v => typeof v === 'number' && Number.isFinite(v)
const refuse = why => ({ verdict: 'REFUSE', why })

/** Pure. What a response may be kept as: ACCEPT (a usable board), RETRY (the relay says it is building), or REFUSE with the reason. */
export const judge = ({ status, text }) => {
  if (status !== 200) return refuse(`status ${status}`)
  let body
  try { body = JSON.parse(text) } catch { return refuse('the body is not JSON') }
  if (!body || typeof body !== 'object' || !Array.isArray(body.games)) return refuse('no games list')
  const cf = body.cfbd
  if (!cf || typeof cf !== 'object') return refuse('no cfbd envelope')
  if (cf.ok === false) return cf.why === 'building' ? { verdict: 'RETRY', why: 'building' } : refuse(`the relay attached none: ${cf.why}`)
  if (cf.ok !== true) return refuse('the cfbd envelope says neither ok nor not ok')
  if (cf.source !== SOURCE) return refuse(`the envelope names another source: ${cf.source}`)
  if (typeof cf.credit !== 'string' || cf.credit.trim() === '') return refuse('the envelope carries no credit line')
  if (!Number.isInteger(cf.season)) return refuse('the envelope season is not a whole number')
  if (body.games.length === 0) return refuse('the board has no games')
  const ids = new Set()
  let sides = 0
  let joined = 0
  for (const g of body.games) {
    if (!g || typeof g.espnEventId !== 'string' || g.espnEventId === '') return refuse('a game has no espnEventId')
    if (ids.has(g.espnEventId)) return refuse(`event ${g.espnEventId} is listed twice`)
    ids.add(g.espnEventId)
    for (const s of [g.home, g.away]) {
      if (!s || typeof s !== 'object') return refuse(`event ${g.espnEventId} has a side that is not an object`)
      if (typeof s.teamId !== 'string' || !/^\d+$/.test(s.teamId)) return refuse(`event ${g.espnEventId} has a side whose teamId is not a digit string`)
      if (!('cfbd' in s)) return refuse(`event ${g.espnEventId} has a side with no cfbd key`)
      sides++
      if (s.cfbd !== null) {
        if (typeof s.cfbd !== 'object' || !FIELDS.every(k => k in s.cfbd && (s.cfbd[k] === null || isNum(s.cfbd[k])))) return refuse(`event ${g.espnEventId} has a cfbd object that is not four numbers or nulls`)
        joined++
      }
    }
  }
  if (cf.sides !== sides) return refuse(`the envelope says ${cf.sides} sides, the games hold ${sides}`)
  if (cf.joined !== joined) return refuse(`the envelope says ${cf.joined} joined, the games hold ${joined}`)
  return { verdict: 'ACCEPT', why: '', games: body.games.length, sides, joined, nullSides: sides - joined, eventIds: [...ids], envelope: cf }
}

const selfTest = () => {
  const vals = () => ({ elo: 1800, spRating: 12.5, spRank: 20, fpi: 3.1 })
  const side = (id, cfbd) => ({ teamId: id, cfbd })
  const good = () => ({
    games: [{ espnEventId: '1', home: side('10', vals()), away: side('20', null) }, { espnEventId: '2', home: side('30', vals()), away: side('40', vals()) }],
    cfbd: { ok: true, season: 2026, at: '2026-12-04T10:00:00.000Z', source: SOURCE, credit: 'Data provided by CollegeFootballData.com.', sides: 4, joined: 3 },
  })
  const run = mut => { const b = good(); if (mut) mut(b); return judge({ status: 200, text: JSON.stringify(b) }) }
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const v = (name, r, verdict) => eq(name, r.verdict, verdict)
  const ok = run()
  eq('a usable board is accepted and counted', [ok.verdict, ok.games, ok.sides, ok.joined, ok.nullSides], ['ACCEPT', 2, 4, 3, 1])
  v('a value that is null is a value the vendor did not send, and is allowed', run(b => { b.games[0].home.cfbd.elo = null }), 'ACCEPT')
  v('a 502 is refused', judge({ status: 502, text: JSON.stringify(good()) }), 'REFUSE')
  v('a body that is not JSON is refused', judge({ status: 200, text: 'oops' }), 'REFUSE')
  v('no games list is refused', run(b => { delete b.games }), 'REFUSE')
  v('an empty board is refused', run(b => { b.games = []; b.cfbd.sides = 0; b.cfbd.joined = 0 }), 'REFUSE')
  v('no envelope is refused', run(b => { delete b.cfbd }), 'REFUSE')
  eq('an envelope that says building is asked for again', run(b => { b.cfbd = { ok: false, why: 'building', season: 2026 } }), { verdict: 'RETRY', why: 'building' })
  v('an envelope that says it attached none, for another reason, is final', run(b => { b.cfbd = { ok: false, why: 'elo-429', season: 2026 } }), 'REFUSE')
  v('an envelope that is neither ok nor not ok is refused', run(b => { b.cfbd.ok = 'yes' }), 'REFUSE')
  v('another source is refused', run(b => { b.cfbd.source = 'api.collegebasketballdata.com' }), 'REFUSE')
  v('an empty credit line is refused', run(b => { b.cfbd.credit = ' ' }), 'REFUSE')
  v('a season that is text is refused', run(b => { b.cfbd.season = '2026' }), 'REFUSE')
  v('a game with no event id is refused', run(b => { delete b.games[0].espnEventId }), 'REFUSE')
  v('an event listed twice is refused', run(b => { b.games[1].espnEventId = '1' }), 'REFUSE')
  v('a side that is not an object is refused', run(b => { b.games[0].home = null }), 'REFUSE')
  v('a teamId that is not a digit string is refused', run(b => { b.games[0].home.teamId = 'abc' }), 'REFUSE')
  v('a teamId that is a number is refused', run(b => { b.games[0].home.teamId = 10 }), 'REFUSE')
  v('a side with no cfbd key is refused', run(b => { delete b.games[0].away.cfbd }), 'REFUSE')
  v('a cfbd object missing a field is refused', run(b => { delete b.games[0].home.cfbd.fpi }), 'REFUSE')
  v('a cfbd value that is text is refused', run(b => { b.games[0].home.cfbd.elo = '1800' }), 'REFUSE')
  v('the envelope counting the wrong sides is refused', run(b => { b.cfbd.sides = 5 }), 'REFUSE')
  v('the envelope counting the wrong joined is refused', run(b => { b.cfbd.joined = 4 }), 'REFUSE')
  for (const f of bad) console.error('FAIL  ' + f)
  console.log(bad.length === 0 ? 'self-test: all rows passed' : `self-test: ${bad.length} failed`)
  if (bad.length) process.exit(1)
}

async function main() {
  const path = `/v2/games?sport=cfb&date=${DAY}`
  let last
  for (let attempt = 1; attempt <= ATTEMPTS; attempt++) {
    const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(40000) })
    const text = await r.text()
    const j = judge({ status: r.status, text })
    last = { attempt, status: r.status, text, j, headers: { contentType: r.headers.get('content-type'), xSource: r.headers.get('x-source'), cacheControl: r.headers.get('cache-control') } }
    console.log(`attempt ${attempt}: status ${r.status}, ${Buffer.byteLength(text)} bytes, ${j.verdict}${j.why ? ' (' + j.why + ')' : ''}`)
    if (j.verdict !== 'RETRY') break
    await new Promise(res => setTimeout(res, WAIT_MS))
  }
  const capturedAt = new Date().toISOString()
  const accepted = last.j.verdict === 'ACCEPT'
  const file = `outbox/captures/cfb-board-${DAY}.json`
  if (accepted) { mkdirSync('outbox/captures', { recursive: true }); writeFileSync(file, last.text) }
  const coverage = accepted
    ? `captured 1 board, day ${DAY}: ${last.j.games} games, ${last.j.sides} sides, ${last.j.joined} with vendor values, ${last.j.nullSides} with none; attempts ${last.attempt}. NOT captured: another day, any other sport's board, how the board changes over the day (this is the one moment ${capturedAt}).`
    : `captured NOTHING: ${last.j.verdict} after ${last.attempt} attempt(s): ${last.j.why}`
  const record = {
    capturedAt, day: DAY, path, verdict: accepted ? 'CAPTURED' : 'NOT CAPTURED', why: last.j.why, attempts: last.attempt, status: last.status, bytes: Buffer.byteLength(last.text), headers: last.headers,
    file: accepted ? file : null, sha256: accepted ? createHash('sha256').update(last.text).digest('hex') : null,
    counts: accepted ? { games: last.j.games, sides: last.j.sides, joined: last.j.joined, nullSides: last.j.nullSides } : null,
    eventIds: accepted ? last.j.eventIds : null, envelope: accepted ? last.j.envelope : null, coverage,
  }
  writeFileSync('outbox/cfb-board-capture-latest.json', JSON.stringify(record, null, 2) + '\n')
  console.log(coverage)
  if (!accepted) process.exit(1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.argv.includes('--self-test') ? selfTest() : main().catch(e => { console.error(e); process.exit(1) })
