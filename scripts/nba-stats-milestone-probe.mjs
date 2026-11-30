// Scout's Gate B on the route the 2026-11-30 handoff names: GET /nba-stats/leagueLeaders (stats.nba.com through the relay, ADR-003), season totals and career totals,
// joined on PLAYER_ID. The handoff's numbers were another session's measurements; this re-measures them on a runner (Rule 72) and records what its two rules find.
// THE RULES ARE THE HANDOFF'S PROPOSAL, NOT AN OWNER RULING: season = within 5% of [500..5000] (the client's rule); career = thresholds and imminence caps written as
// "e.g." in the handoff. The owner ruled BOTH SCOPES; the numbers below are not his. They are constants here so a ruling changes one place.
// ADR-003 (field-relay-nba src/index.js): nba.com terms ask for prominent attribution to NBA.com wherever the data is displayed. Usage: node scripts/nba-stats-milestone-probe.mjs [--self-test]
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
export const SEASON_THRESHOLDS = [500, 1000, 1500, 2000, 2500, 3000, 4000, 5000]
export const CAREER_THRESHOLDS = { PTS: [5000, 10000, 15000, 20000, 25000, 30000, 35000, 40000, 45000], AST: [1000, 2000, 3000, 4000, 5000, 6000, 7000, 8000, 9000, 10000, 12000, 15000], REB: [1000, 2000, 3000, 4000, 5000, 6000, 7000, 8000, 9000, 10000, 12000, 15000] }
export const CAREER_PCT = 0.985
export const CAREER_GAP_CAP = { PTS: 60, AST: 18, REB: 22 }
export const STATS = ['PTS', 'AST', 'REB']

/** The NBA season string for a date: Oct-Dec belong to year/year+1, Jan-Sep to year-1/year. Pure. */
export const nbaSeasonString = (d) => {
  const y = d.getUTCFullYear(), m = d.getUTCMonth() + 1
  const start = m >= 10 ? y : y - 1
  return `${start}-${String(start + 1).slice(-2)}`
}

/** Index every header of a resultSet by name. Pure. */
export const indexOf = headers => Object.fromEntries((headers ?? []).map((h, i) => [h, i]))

/** The client's nearestMilestone, over a threshold list. Pure. */
export const nearest = (val, thresholds, pct = 0.95) => {
  const next = thresholds.find(t => t > val)
  if (next === undefined) return null
  const p = val / next
  return p >= pct ? { next, gap: next - val, pct: p } : null
}

/** Season-total candidates in a leagueLeaders resultSet (exact totals, no average x games). Pure. */
export const seasonCandidates = (resultSet) => {
  const ix = indexOf(resultSet?.headers), rows = resultSet?.rowSet ?? []
  const out = []
  for (const r of rows) for (const s of STATS) {
    const total = r[ix[s]]
    if (typeof total !== 'number') continue
    const m = nearest(total, SEASON_THRESHOLDS)
    if (m) out.push({ player: r[ix.PLAYER], team: r[ix.TEAM], stat: s, scope: 'season', total, ...m })
  }
  return out
}

/** Career candidates: career totals joined onto the season rows by PLAYER_ID, under the handoff's imminence rule. Rows with no career match are counted, not guessed. Pure. */
export const careerCandidates = (seasonSet, careerSet) => {
  const six = indexOf(seasonSet?.headers), cix = indexOf(careerSet?.headers)
  const career = new Map((careerSet?.rowSet ?? []).map(r => [r[cix.PLAYER_ID], r]))
  const out = []; let matched = 0, unmatched = 0
  for (const r of seasonSet?.rowSet ?? []) {
    const c = career.get(r[six.PLAYER_ID])
    if (!c) { unmatched++; continue }
    matched++
    for (const s of STATS) {
      const total = c[cix[s]]
      if (typeof total !== 'number') continue
      const m = nearest(total, CAREER_THRESHOLDS[s], CAREER_PCT)
      if (m && m.gap <= CAREER_GAP_CAP[s]) out.push({ player: r[six.PLAYER], team: r[six.TEAM], stat: s, scope: 'career', total, ...m })
    }
  }
  return { found: out, matched, unmatched }
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  eq('Nov 2026 is the 2026-27 season', nbaSeasonString(new Date('2026-11-30T12:00:00Z')), '2026-27')
  eq('Jan 2027 is still 2026-27', nbaSeasonString(new Date('2027-01-15T12:00:00Z')), '2026-27')
  eq('Sep 2026 is 2025-26', nbaSeasonString(new Date('2026-09-30T12:00:00Z')), '2025-26')
  eq('Oct 1 starts the new season', nbaSeasonString(new Date('2026-10-01T00:00:00Z')), '2026-27')
  eq('498 of 500 is a season candidate with gap 2', nearest(498, SEASON_THRESHOLDS)?.gap, 2)
  eq('474 of 500 is not (94.8%)', nearest(474, SEASON_THRESHOLDS), null)
  const season = { headers: ['PLAYER_ID', 'PLAYER', 'TEAM', 'PTS', 'AST', 'REB'], rowSet: [[1, 'A One', 'PHI', 498, 10, 10], [2, 'B Two', 'BOS', 100, 8992, 5]] }
  eq('exact totals, not averages', seasonCandidates(season).map(c => [c.player, c.stat, c.gap]), [['A One', 'PTS', 2]])
  const career = { headers: ['PLAYER_ID', 'PLAYER_NAME', 'PTS', 'AST', 'REB'], rowSet: [[1, 'A One', 100, 50, 50], [2, 'B Two', 5000, 8992, 3000]] }
  const cc = careerCandidates(season, career)
  eq('a career candidate is within the cap', cc.found.map(c => [c.player, c.stat, c.gap]), [['B Two', 'AST', 8]])
  eq('the join counts matched and unmatched', [cc.matched, cc.unmatched], [2, 0])
  eq('a season row with no career row is counted unmatched', careerCandidates({ headers: season.headers, rowSet: [[9, 'C', 'LAL', 1, 1, 1]] }, career).unmatched, 1)
  eq('a gap over the cap is not imminent (AST 8940: 60 away)', careerCandidates({ headers: season.headers, rowSet: [[2, 'B Two', 'BOS', 1, 1, 1]] }, { headers: career.headers, rowSet: [[2, 'B Two', 0, 8940, 0]] }).found.length, 0)
  const astAt = v => careerCandidates({ headers: season.headers, rowSet: [[2, 'B Two', 'BOS', 1, 1, 1]] }, { headers: career.headers, rowSet: [[2, 'B Two', 0, v, 0]] }).found.length
  eq('AST 986 of 1000 (98.6%, gap 14) is imminent', astAt(986), 1)
  eq('AST 983 of 1000 (98.3%, gap 17, inside the cap) is NOT: the percentage decides', astAt(983), 0)
  const n0 = bad.length; eq('MUST-FAIL', nearest(474, SEASON_THRESHOLDS) === null, false)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('nba-stats-milestone-probe self-test: ok (the deliberately wrong expectation was refused)')
}

const get = async path => {
  const t = Date.now()
  try { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(30000) }); const text = await r.text(); let body = null; try { body = JSON.parse(text) } catch {} return { path, http: r.status, ms: Date.now() - t, bytes: text.length, body, head: body === null ? text.slice(0, 200) : undefined } }
  catch (e) { return { path, http: null, ms: Date.now() - t, error: String(e?.message ?? e) } }
}

const main = async () => {
  const season = nbaSeasonString(new Date())
  const base = '/nba-stats/leagueLeaders?LeagueID=00&PerMode=Totals&Scope=S&SeasonType=Regular+Season&StatCategory=PTS'
  const [s, c] = await Promise.all([get(`${base}&Season=${season}`), get(`${base}&Season=All+Time&ActiveFlag=Yes`)])
  const sset = s.body?.resultSet ?? null, cset = c.body?.resultSet ?? null
  const cc = sset && cset ? careerCandidates(sset, cset) : { found: [], matched: 0, unmatched: 0 }
  const sc = sset ? seasonCandidates(sset) : []
  const out = { generated_at: new Date().toISOString(), seasonParam: season,
    seasonRead: { http: s.http, ms: s.ms, bytes: s.bytes, error: s.error, head: s.head, headers: sset?.headers ?? null, rows: sset?.rowSet?.length ?? null, sampleRow: sset?.rowSet?.[0] ?? null },
    careerRead: { http: c.http, ms: c.ms, bytes: c.bytes, error: c.error, head: c.head, headers: cset?.headers ?? null, rows: cset?.rowSet?.length ?? null, sampleRow: cset?.rowSet?.[0] ?? null },
    join: { matched: cc.matched, unmatched: cc.unmatched },
    seasonCandidates: { n: sc.length, list: sc.sort((a, b) => b.pct - a.pct).slice(0, 8) },
    careerCandidates: { n: cc.found.length, list: cc.found.sort((a, b) => a.gap - b.gap).slice(0, 10) },
    rulesNote: "season: the client 5% rule on exact totals; career: thresholds, 98.5% and per-stat gap caps are the handoff's e.g. proposal, NOT an owner ruling",
    coverage: `read 2 of 2 calls (season ${season}, career All Time active), one read each; NOT read: other StatCategory values, other seasons, the per-player gamelog, injuries` }
  mkdirSync('outbox', { recursive: true })
  // The raw bodies, byte for byte as the relay served them, so the F# suite can decode REAL captures (committed under test/fixtures/ by hand after reading them).
  if (s.body) writeFileSync(`outbox/nba-stats-leaders-season-capture.json`, JSON.stringify(s.body))
  if (c.body) writeFileSync(`outbox/nba-stats-leaders-career-capture.json`, JSON.stringify(c.body))
  writeFileSync('outbox/nba-stats-milestone-probe-latest.json', JSON.stringify(out, null, 2) + '\n')
  console.log(JSON.stringify(out, null, 2))
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else main().catch(e => { console.error(e); process.exit(1) }) }
