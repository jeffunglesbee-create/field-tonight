// Scout's Gate B (a player within 5% of a season-total milestone) needs one relay route: GET /bdl/nba/v1/season_averages (BallDontLie, key injected by the relay).
// jubilant-bassoon's client calls it with `season=2025&per_page=100` and multiplies each average by games_played. This probe measures, on a runner, what that route
// ACTUALLY returns today for two seasons (2025 and 2026) and what the client's rule would find in it. It decides nothing: it records. Rule 91: the coverage line says
// what was and was not read. Usage: node scripts/bdl-milestone-probe.mjs [--self-test]   (writes outbox/bdl-milestone-probe-latest.json)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
export const THRESHOLDS = [500, 1000, 1500, 2000, 2500, 3000, 4000, 5000]   // the client's BDL_MILESTONE_THRESHOLDS
export const STATS = ['pts', 'ast', 'reb']                                   // the client's BDL_MILESTONE_STATS

/** The client's nearestMilestone: the next threshold above `val` and whether val is at least 95% of it. Pure. */
export const nearestMilestone = val => {
  const next = THRESHOLDS.find(t => t > val)
  if (next === undefined) return null
  const pct = val / next
  return pct >= 0.95 ? { next, gap: next - val, pct } : null
}

/** What the client's rule finds in a `data` array: every (player, stat) within 5% of a milestone. Rows with no numeric stat or games_played are counted, not guessed. Pure. */
export const candidatesOf = rows => {
  const found = []
  let unreadable = 0
  for (const p of rows) {
    for (const stat of STATS) {
      const avg = p[stat], gp = p.games_played
      if (typeof avg !== 'number' || typeof gp !== 'number') { unreadable++; continue }
      const total = Math.round(avg * gp)
      const m = nearestMilestone(total)
      if (m) found.push({ player: `${p.player?.first_name ?? p.first_name ?? ''} ${p.player?.last_name ?? p.last_name ?? ''}`.trim(), stat, total, ...m })
    }
  }
  return { found, unreadable }
}

/** Shape facts of a response body, for the manifest. Pure. */
export const shapeOf = body => {
  const rows = body && Array.isArray(body.data) ? body.data : null
  return { topKeys: body && typeof body === 'object' ? Object.keys(body) : null, dataIsArray: rows !== null, rows: rows ? rows.length : null,
    firstRowKeys: rows && rows[0] ? Object.keys(rows[0]) : null, meta: body && body.meta ? body.meta : null }
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  eq('95% of 1000 is a milestone', nearestMilestone(950)?.gap, 50)
  eq('94.9% is not', nearestMilestone(949), null)
  eq('above the last threshold is none', nearestMilestone(5000), null)
  eq('a value past one threshold looks at the next', nearestMilestone(1480)?.next, 1500)
  eq('candidates multiply the average by games played', candidatesOf([{ pts: 25, games_played: 38, player: { first_name: 'A', last_name: 'B' } }]).found[0]?.total, 950)
  eq('a row with no games_played is counted unreadable, never guessed', candidatesOf([{ pts: 25 }]).unreadable, 3)
  eq('shape of a non-object body', shapeOf(null).topKeys, null)
  eq('shape of a data array', shapeOf({ data: [{ a: 1 }], meta: { n: 1 } }).rows, 1)
  const n0 = bad.length; eq('MUST-FAIL', nearestMilestone(949) === null, false)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('bdl-milestone-probe self-test: ok (the deliberately wrong expectation was refused)')
}

const get = async path => {
  try { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(25000) }); const text = await r.text(); let body = null; try { body = JSON.parse(text) } catch {} return { path, http: r.status, bytes: text.length, body, head: body === null ? text.slice(0, 200) : undefined } }
  catch (e) { return { path, http: null, error: String(e?.message ?? e) } }
}

const main = async () => {
  const out = { generated_at: new Date().toISOString(), reads: [] }
  for (const season of [2025, 2026]) {
    for (const per_page of [100]) {
      const r = await get(`/bdl/nba/v1/season_averages?season=${season}&per_page=${per_page}`)
      const rows = r.body && Array.isArray(r.body.data) ? r.body.data : []
      const { found, unreadable } = candidatesOf(rows)
      out.reads.push({ season, per_page, http: r.http, error: r.error, head: r.head, shape: shapeOf(r.body), unreadableStatCells: unreadable,
        candidates: found.length, topCandidates: found.sort((a, b) => b.pct - a.pct).slice(0, 5), sampleRow: rows[0] ?? null })
    }
  }
  out.coverage = `read 2 of 2 seasons (2025, 2026) at per_page=100, one page each; NOT read: further pages, other stats routes, player ids, the other sports (Gates C and D)`
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/bdl-milestone-probe-latest.json', JSON.stringify(out, null, 2) + '\n')
  console.log(JSON.stringify(out, null, 2))
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else main().catch(e => { console.error(e); process.exit(1) }) }
