// Scout's Gate C (a stat anomaly) in the client reads THREE hardcoded tables, not a feed: NHL_SPECIAL_TEAMS (PP%/PK%/SAT%, "2026 playoffs"), NBA_TEAM_ANALYTICS (DRTG, 2025-26,
// written 2026-05-31) and MLB PARK_FACTORS (static; this repo's Scouting.fs has the same kind of table). This probe asks, on a runner, which LIVE route could replace each, through the relay:
//   NBA  GET /nba-stats/leaguedashteamstats   (whitelisted by the relay; a 2026-11-30 handoff says it TIMES OUT from cloud hosts: re-measured here, Rule 72)
//   NHL  GET /nhl-stats/team/powerplay ...    (the relay allows only /shiftcharts on that host, so a 403 is the expected answer: measured, not read)
//        GET /nhl/v1/standings/now            (allowed: do its rows carry PP/PK/SAT?)
// It records, it decides nothing. The rule it evaluates is the client's: |value - league average| / average above a threshold (NBA DRTG 1.5%).
// Usage: node scripts/gate-c-probe.mjs [--self-test]   writes outbox/gate-c-probe-latest.json
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
export const DRTG_THRESHOLD = 0.015   // the client's: > 1.5% off the league average is an anomaly

export const indexOf = headers => Object.fromEntries((headers ?? []).map((h, i) => [h, i]))
export const mean = xs => (xs.length ? xs.reduce((a, b) => a + b, 0) / xs.length : null)

/** Teams whose DEF_RATING is more than `threshold` away from the mean of the rows read. Pure. Null when the columns are not there. */
export const drtgAnomalies = (resultSet, threshold = DRTG_THRESHOLD) => {
  const ix = indexOf(resultSet?.headers)
  if (ix.DEF_RATING === undefined || ix.TEAM_NAME === undefined) return null
  const rows = (resultSet.rowSet ?? []).filter(r => typeof r[ix.DEF_RATING] === 'number')
  const avg = mean(rows.map(r => r[ix.DEF_RATING]))
  if (avg === null) return { avg: null, rows: 0, anomalies: [] }
  const anomalies = rows.map(r => ({ team: r[ix.TEAM_NAME], drtg: r[ix.DEF_RATING], dev: Math.abs(r[ix.DEF_RATING] - avg) / avg }))
    .filter(x => x.dev > threshold).sort((a, b) => b.dev - a.dev)
  return { avg: Math.round(avg * 100) / 100, rows: rows.length, anomalies }
}

/** Which of these keys look like special-teams or possession fields? Pure. */
/** The first array of 25 or more objects found anywhere in a body (a league has 30 teams): the team rows, wherever a vendor nests them. Pure. */
export const findTeamRows = (body, depth = 0) => {
  if (depth > 6 || body === null || typeof body !== 'object') return null
  if (Array.isArray(body)) {
    if (body.length >= 25 && body.every(x => x && typeof x === 'object' && !Array.isArray(x))) return body
    for (const x of body) { const r = findTeamRows(x, depth + 1); if (r) return r }
    return null
  }
  for (const v of Object.values(body)) { const r = findTeamRows(v, depth + 1); if (r) return r }
  return null
}

/** ESPN standings: every team entry under children[].standings.entries[] (and, for a flat league, standings.entries[]), with its stats as a name -> value map. Pure. */
export const espnEntries = body => {
  const groups = Array.isArray(body?.children) && body.children.length ? body.children : [body ?? {}]
  const out = []
  for (const g of groups) for (const e of g?.standings?.entries ?? []) {
    const stats = Object.fromEntries((e.stats ?? []).filter(x => x && typeof x.name === 'string').map(x => [x.name, x.value]))
    out.push({ team: e.team?.displayName ?? e.team?.name ?? null, abbr: e.team?.abbreviation ?? null, stats })
  }
  return out
}

/** How far each value is from the mean, as a fraction of the mean (the client's `deviation`), and how many reach `gate`. Pure; null for no values. */
export const deviations = (values, gate = 0.25) => {
  const v = values.filter(x => typeof x === 'number' && Number.isFinite(x))
  const m = mean(v)
  if (m === null) return null
  const devs = v.map(x => Math.abs(x - m) / m)
  return { n: v.length, mean: Math.round(m * 10000) / 10000, min: Math.min(...v), max: Math.max(...v), maxDeviation: Math.round(Math.max(...devs) * 10000) / 10000, reachingGate: devs.filter(d => d >= gate).length, gate }
}

/** Keys of a row that name something about points ALLOWED (opponent, against, allowed, defensive). Pure. */
export const defenceKeys = keys => (keys ?? []).filter(k => /opp|against|allow|defen|def_|drtg/i.test(k))

export const specialTeamsKeys = keys => (keys ?? []).filter(k => /pp|pk|power|penalty|corsi|sat|shotshare/i.test(k))

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const rs = { headers: ['TEAM_NAME', 'DEF_RATING'], rowSet: [['A', 100], ['B', 110], ['C', 120]] }
  eq('the mean of 100, 110, 120 is 110', drtgAnomalies(rs).avg, 110)
  eq('a team 9.1% off is an anomaly, the middle one is not', drtgAnomalies(rs).anomalies.map(a => a.team), ['A', 'C'])
  eq('a threshold of 10% leaves none', drtgAnomalies(rs, 0.10).anomalies.length, 0)
  eq('exactly on the threshold is NOT over it', drtgAnomalies({ headers: rs.headers, rowSet: [['A', 100], ['B', 100], ['C', 103]] }, Math.abs(103 - 101) / 101).anomalies.length, 0)
  eq('the default threshold is 1.5%: a team 2.97% off counts, one 0.99% off does not', drtgAnomalies({ headers: rs.headers, rowSet: [['T1', 100], ['T2', 100], ['T3', 100], ['T4', 104]] }).anomalies.map(x => x.team), ['T4'])
  eq('the largest deviation comes first', drtgAnomalies({ headers: rs.headers, rowSet: [['A', 100], ['B', 110], ['C', 130]] }).anomalies.map(x => x.team), ['C', 'A', 'B'])
  eq('missing columns are null, not an empty list', drtgAnomalies({ headers: ['X'], rowSet: [] }), null)
  eq('a non-numeric rating is skipped, not read as zero', drtgAnomalies({ headers: rs.headers, rowSet: [['A', null], ['B', 110]] }).rows, 1)
  eq('special-teams keys are found', specialTeamsKeys(['teamName', 'powerPlayPct', 'penaltyKillPct', 'wins']), ['powerPlayPct', 'penaltyKillPct'])
  eq('team rows are found where a vendor nests them', findTeamRows({ a: { b: [{}, ...Array.from({ length: 30 }, (_, i) => ({ t: i }))] } })?.length, 31)
  eq('fewer than 25 objects is not a league', findTeamRows({ teams: Array.from({ length: 24 }, () => ({})) }), null)
  eq('the 30-team array is found inside a list of groups', findTeamRows({ groups: [{ teams: Array.from({ length: 15 }, () => ({})) }, { teams: Array.from({ length: 30 }, () => ({ x: 1 })) }] })?.length, 30)
  const deep = (n, leaf) => (n === 0 ? leaf : { x: deep(n - 1, leaf) })
  eq('a team array 5 levels down is found, one 9 levels down is not looked for', [findTeamRows(deep(5, Array.from({ length: 30 }, () => ({})))) !== null, findTeamRows(deep(9, Array.from({ length: 30 }, () => ({}))))], [true, null])
  const espn = { children: [{ standings: { entries: [{ team: { displayName: 'A', abbreviation: 'AAA' }, stats: [{ name: 'avgPointsAgainst', value: 110.5 }, { name: 'wins', value: 3 }] }] } }, { standings: { entries: [{ team: { displayName: 'B' }, stats: [{ name: 'avgPointsAgainst', value: 120 }] }] } }] }
  eq('ESPN entries are read across conference groups, stats by name', espnEntries(espn).map(e => [e.team, e.stats.avgPointsAgainst]), [['A', 110.5], ['B', 120]])
  eq('a flat standings body is read as one group', espnEntries({ standings: { entries: [{ team: { displayName: 'Z' }, stats: [] }] } }).map(e => e.team), ['Z'])
  eq('a body with no entries gives none, not an error', espnEntries({}), [])
  eq('deviation is from the mean as a fraction of the mean', deviations([90, 110, 100]).maxDeviation, 0.1)
  eq('a value exactly at the gate counts as reaching it', deviations([75, 125, 100], 0.25).reachingGate, 2)
  eq('a narrow league never reaches a wide gate', deviations([100, 101, 99, 100], 0.25).reachingGate, 0)
  eq('no numeric values is null, not a zero deviation', deviations([null, 'x']), null)
  eq('defence-like keys are found', defenceKeys(['PointsPG', 'OppPointsPG', 'avgPointsAgainst', 'wins']), ['OppPointsPG', 'avgPointsAgainst'])
  eq('none found is an empty list', specialTeamsKeys(['wins', 'losses']), [])
  const n0 = bad.length; eq('MUST-FAIL', drtgAnomalies(rs).anomalies.length, 1)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('gate-c-probe self-test: ok (the deliberately wrong expectation was refused)')
}

const get = async (path, timeoutMs = 45000) => {
  const t = Date.now()
  try { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(timeoutMs) }); const text = await r.text(); let body = null; try { body = JSON.parse(text) } catch {}
    return { path, http: r.status, ms: Date.now() - t, bytes: text.length, body, head: body === null ? text.slice(0, 300) : undefined, state: r.headers.get('x-nhlstats-state') ?? undefined } }
  catch (e) { return { path, http: null, ms: Date.now() - t, error: String(e?.name ?? '') + ': ' + String(e?.message ?? e) } }
}

const main = async () => {
  const out = { generated_at: new Date().toISOString(), reads: {} }
  // NBA: team defensive rating. Advanced measure type; the other parameters stats.nba.com expects are sent empty.
  const nbaQs = 'MeasureType=Advanced&PerMode=PerGame&PlusMinus=N&PaceAdjust=N&Rank=N&Season=2026-27&SeasonType=Regular+Season&LeagueID=00&Outcome=&Location=&Month=0&SeasonSegment=&DateFrom=&DateTo=&OpponentTeamID=0&VsConference=&VsDivision=&GameSegment=&Period=0&LastNGames=0&GameScope=&PlayerExperience=&PlayerPosition=&StarterBench=&TwoWay=0&ShotClockRange='
  // Three reads, so a failure is not just my parameter set: the full set for 2026-27 (the main read), a MINIMAL set, and the full set for last season (is it the season or the route?).
  const variants = [
    ['full 2026-27', nbaQs],
    ['minimal 2026-27', 'MeasureType=Advanced&PerMode=PerGame&Season=2026-27&SeasonType=Regular+Season&LeagueID=00'],
    ['full 2025-26', nbaQs.replace('Season=2026-27', 'Season=2025-26')],
  ]
  out.reads.nbaVariants = []
  for (const [label, qs] of variants.slice(1)) {
    const v = await get(`/nba-stats/leaguedashteamstats?${qs}`, 45000)
    const vrs = v.body?.resultSets?.[0] ?? v.body?.resultSet ?? null
    out.reads.nbaVariants.push({ label, http: v.http, ms: v.ms, bytes: v.bytes, error: v.error, head: v.head, rows: vrs?.rowSet?.length ?? null, hasDefRating: vrs?.headers?.includes('DEF_RATING') ?? null })
  }
  const nba = await get(`/nba-stats/leaguedashteamstats?${nbaQs}`)
  const rs = nba.body?.resultSets?.[0] ?? nba.body?.resultSet ?? null
  out.reads.nbaTeamStats = { path: nba.path.slice(0, 120) + '...', http: nba.http, ms: nba.ms, bytes: nba.bytes, error: nba.error, head: nba.head, topKeys: nba.body && typeof nba.body === 'object' ? Object.keys(nba.body) : null,
    headers: rs?.headers ?? null, rows: rs?.rowSet?.length ?? null, drtg: rs ? drtgAnomalies(rs) : null, sampleRow: rs?.rowSet?.[0] ?? null }
  // CONTROLS (2026-11-30, after the relay's own src/nba-clutch-r2.js turned out to fetch stats.nba.com directly on a cron and to say a 520 was a header or parameter artefact):
  //   1. the EXACT clutch call, through the relay's /nba-stats (a call known to have worked in June): does it work today?
  //   2. team stats with the clutch call's FULL parameter list (it also sends Conference and Division, which my first three variants did not)
  //   3. the same team-stats call made DIRECTLY from this runner to stats.nba.com with the relay's header set (is a runner a viable builder of a snapshot?)
  //   4. the relay's stored clutch snapshot (/nba-clutch/clutch_regular.json): how fresh, which season?
  const FULL = { LeagueID: '00', Season: '2026-27', SeasonType: 'Regular Season', PerMode: 'PerGame', MeasureType: 'Advanced', PlusMinus: 'N', PaceAdjust: 'N', Rank: 'N', Outcome: '', Location: '', Month: '0', SeasonSegment: '', DateFrom: '', DateTo: '', OpponentTeamID: '0', VsConference: '', VsDivision: '', GameSegment: '', Period: '0', ShotClockRange: '', LastNGames: '0', GameScope: '', PlayerExperience: '', PlayerPosition: '', StarterBench: '', TwoWay: '0', Conference: '', Division: '' }
  const qs = o => new URLSearchParams(o).toString()
  const NBA_HEADERS = { 'User-Agent': 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36', Referer: 'https://www.nba.com/stats/', Origin: 'https://www.nba.com', Accept: 'application/json, text/plain, */*', 'Accept-Language': 'en-US,en;q=0.9', 'Cache-Control': 'no-cache', Pragma: 'no-cache' }
  const summarize = (r, extra = {}) => { const set = r.body?.resultSets?.[0] ?? r.body?.resultSet ?? null; return { http: r.http, ms: r.ms, bytes: r.bytes, error: r.error, head: r.head, rows: set?.rowSet?.length ?? null, hasDefRating: set?.headers?.includes('DEF_RATING') ?? null, ...extra } }
  const direct = async (url, timeoutMs = 45000) => { const t = Date.now(); try { const r = await fetch(url, { headers: NBA_HEADERS, signal: AbortSignal.timeout(timeoutMs) }); const text = await r.text(); let body = null; try { body = JSON.parse(text) } catch {} return { http: r.status, ms: Date.now() - t, bytes: text.length, body, head: body === null ? text.slice(0, 200) : undefined } } catch (e) { return { http: null, ms: Date.now() - t, error: String(e?.name ?? '') + ': ' + String(e?.message ?? e) } } }
  out.reads.controls = {
    relayClutchExact: summarize(await get(`/nba-stats/leaguedashteamclutch?${qs({ ...FULL, Season: '2025-26', ClutchTime: 'Last 5 Minutes', AheadBehind: 'Ahead or Behind', PointDiff: '5' })}`)),
    relayTeamStatsFullParams: summarize(await get(`/nba-stats/leaguedashteamstats?${qs(FULL)}`)),
    runnerDirectTeamStats: summarize(await direct(`https://stats.nba.com/stats/leaguedashteamstats?${qs(FULL)}`)),
    runnerDirectLeagueLeaders: summarize(await direct(`https://stats.nba.com/stats/leagueLeaders?${qs({ LeagueID: '00', PerMode: 'Totals', Scope: 'S', Season: '2026-27', SeasonType: 'Regular Season', StatCategory: 'PTS' })}`)),
  }
  // NHL, DIRECT from this runner (the relay refuses these paths, so this tests the PREMISE of adding them: that api.nhle.com serves them, and with which columns).
  const NHL = 'https://api.nhle.com/stats/rest/en'
  const nhlDirect = async path => { const t = Date.now(); try { const r = await fetch(NHL + path, { headers: { Accept: 'application/json', 'User-Agent': 'FIELD/1.0' }, signal: AbortSignal.timeout(30000) }); const text = await r.text(); let body = null; try { body = JSON.parse(text) } catch {} const row = body?.data?.[0] ?? null
    return { path, http: r.status, ms: Date.now() - t, bytes: text.length, head: body === null ? text.slice(0, 200) : undefined, topKeys: body && typeof body === 'object' ? Object.keys(body) : null, total: body?.total ?? null, rows: body?.data?.length ?? null, rowKeys: row ? Object.keys(row) : null, sampleRow: row } } catch (e) { return { path, http: null, ms: Date.now() - t, error: String(e?.name ?? '') + ': ' + String(e?.message ?? e) } } }
  const q = '?limit=-1&cayenneExp=' + encodeURIComponent('seasonId=20262027 and gameTypeId=2')
  out.reads.nhlDirect = []
  for (const p of ['/team/powerplay', '/team/penaltykill', '/team/shotshares', '/team/summary']) out.reads.nhlDirect.push(await nhlDirect(p + q))
  // A DIFFERENT METRIC SOURCE FOR NBA (owner decision 2026-11-30: the team-stats route fails from cloud hosts, so look elsewhere): routes the relay ALREADY has.
  //   the NBA CDN standings file, and ESPN standings. What is wanted is a measure of points ALLOWED per team, from a source that answers.
  const alt = async (label, path) => { const r = await get(path, 40000); const rows = findTeamRows(r.body); const row = rows?.[0] ?? null
    return { label, path: path.slice(0, 110), http: r.http, ms: r.ms, bytes: r.bytes, error: r.error, head: r.head, topKeys: r.body && typeof r.body === 'object' ? Object.keys(r.body) : null, teamRows: rows?.length ?? null,
      rowKeys: row ? Object.keys(row) : null, defenceLikeKeys: row ? defenceKeys(Object.keys(row)) : null, sampleRow: row } }
  out.reads.nbaAlternatives = [
    await alt('NBA CDN standings', '/nba/liveData/standings/standings_v2.json'),
    await alt('ESPN standings', '/espn-standings/basketball/nba/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=winpercent:desc'),
  ]
  {
    const e = await get('/espn-standings/basketball/nba/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=winpercent:desc', 40000)
    const entries = espnEntries(e.body)
    const names = [...new Set(entries.flatMap(x => Object.keys(x.stats)))]
    const ptsAgainst = entries.map(x => ({ team: x.team, abbr: x.abbr, gp: x.stats.gamesPlayed ?? null, avgPointsAgainst: x.stats.avgPointsAgainst ?? x.stats.pointsAgainstPerGame ?? null, pointsAgainst: x.stats.pointsAgainst ?? null, avgPointsFor: x.stats.avgPointsFor ?? null }))
    const vals = ptsAgainst.map(x => x.avgPointsAgainst).filter(v => typeof v === 'number')
    out.reads.espnNbaEntries = { http: e.http, season: e.body?.seasons?.[0]?.displayName ?? null, teams: entries.length, statNames: names, defenceStatNames: defenceKeys(names), withAvgPointsAgainst: vals.length, mean: mean(vals) === null ? null : Math.round(mean(vals) * 100) / 100,
      min: vals.length ? Math.min(...vals) : null, max: vals.length ? Math.max(...vals) : null, sample: ptsAgainst.slice(0, 4) }
  }
  // THE CLIENT'S GATE RULE AGAINST THE REAL SPREAD (Rule 100: a premise needs one command that tries to refute it). The client fires Gate C at deviation >= 0.25, deviation being
  // |value - league average| / league average. With the REAL values of each candidate metric, through the relay routes a consumer would use: how many teams could ever reach 0.25?
  {
    const e = await get('/espn-standings/basketball/nba/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=winpercent:desc', 40000)
    const ents = espnEntries(e.body)
    const s2 = await get('/nhl-stats/team/summary?limit=-1&cayenneExp=' + encodeURIComponent('seasonId=20262027 and gameTypeId=2'), 40000)
    const rows = Array.isArray(s2.body?.data) ? s2.body.data : []
    out.reads.gateRuleReach = {
      nbaAvgPointsAgainst: deviations(ents.map(x => x.stats.avgPointsAgainst)),
      nbaAvgPointsFor: deviations(ents.map(x => x.stats.avgPointsFor)),
      nhlPowerPlayPct: deviations(rows.map(r => r.powerPlayPct)),
      nhlPenaltyKillPct: deviations(rows.map(r => r.penaltyKillPct)),
      nhlFaceoffWinPct: deviations(rows.map(r => r.faceoffWinPct)),
      nhlSource: { http: s2.http, ms: s2.ms, rows: rows.length, xState: s2.state },
    }
    out.reads.gateRuleReach.allNbaTeams = ents.map(x => [x.abbr, x.stats.avgPointsAgainst])
  }
  const snap = await get('/nba-clutch/clutch_regular.json')
  out.reads.clutchSnapshot = { http: snap.http, ms: snap.ms, error: snap.error, head: snap.head, updated: snap.body?.updated ?? null, seasonType: snap.body?.seasonType ?? null, teams: snap.body?.teams ? Object.keys(snap.body.teams).length : null }
  // NHL: team special teams on the stats host (expected: refused by the relay's allow-list), and what the allowed standings rows carry.
  const pp = await get('/nhl-stats/team/powerplay?cayenneExp=seasonId=20262027%20and%20gameTypeId=2')
  out.reads.nhlStatsPowerplay = { path: pp.path, http: pp.http, ms: pp.ms, error: pp.error, body: pp.body ?? undefined, head: pp.head }
  const st = await get('/nhl/v1/standings/now')
  const row = st.body?.standings?.[0] ?? null
  out.reads.nhlStandings = { path: st.path, http: st.http, ms: st.ms, error: st.error, rows: st.body?.standings?.length ?? null, rowKeys: row ? Object.keys(row) : null, specialTeamsLikeKeys: row ? specialTeamsKeys(Object.keys(row)) : null }
  out.coverage = 'read 15 requests once each (plus the NBA CDN standings and ESPN standings, through the relay, as a different metric source) (plus the 4 NHL team paths read DIRECT from the runner) (the 5 below plus 4 controls: the exact clutch call through the relay, team stats with the full clutch-style parameters through the relay, the same team-stats call and leagueLeaders DIRECT from the runner, and the clutch snapshot) (NBA leaguedashteamstats: full parameters 2026-27, minimal parameters 2026-27, full parameters 2025-26; NHL /nhl-stats/team/powerplay; NHL /nhl/v1/standings/now); NOT read: other NHL hosts, club-stats routes, MLB (offseason; park factors are static and already in Scouting.fs), umpire and probable-pitcher feeds, a second reading for run-to-run variation'
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/gate-c-probe-latest.json', JSON.stringify(out, null, 2) + '\n')
  console.log(JSON.stringify(out, null, 2))
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else main().catch(e => { console.error(e); process.exit(1) }) }
