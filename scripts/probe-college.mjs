// Probe (runner only; the authoring sandbox cannot reach *.workers.dev or espn.com): what college football (CFB) and college basketball (CBB) data can the consumers (slice 4) read, and in what shape?
// Four questions, each answered by one request family, none by reading code:
//   1. SLATE      Do CFB and CBB slate rows carry `home_team_id`/`away_team_id` and `espn_event_id`? (The soccer join is by id with no name fallback; the 2026-11-27 CFB rows carried NO ids and 13 of 53 on 11-28 did.)
//   2. STANDINGS  Which stat `type`s does ESPN's CFB and CBB standings carry on EVERY team (the decoder must find each by type, because `pointsFor` is repeated under seven types), and how many bytes is the pull?
//   3. JOIN       Does every slate row with both ids find both teams, by id, in that standings payload?
//   4. SUMMARY    Does ESPN's own `summary` for a CFB and a CBB game carry `seasonseries` and `lastFiveGames`? (The relay answers 403 for both sports: `espnSummaryAllowed` has no hyphen in its league class. This reads ESPN
//                 directly from the runner, the host the relay itself uses, so the relay is changed only if the answer is yes.)
// Output: outbox/probe-college-latest.json (one compact record per question, COVERAGE block first: Rule 91), and a SUBSET of each standings payload (the teams on the slate, byte for byte; the rest dropped) plus up to one
// verbatim summary per sport under outbox/captures/probe-college/. Exits 1 if nothing was answered.
import { mkdirSync, writeFileSync } from 'node:fs'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const ESPN = 'https://site.api.espn.com/apis/site/v2'
const SPORTS = { CFB: { path: 'football/college-football', standings: '/espn-standings/football/college-football/standings' }, CBB: { path: 'basketball/mens-college-basketball', standings: '/espn-standings/basketball/mens-college-basketball/standings' } }
const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
const dayOffset = n => et(new Date(Date.now() + n * 86400000))
const outDir = 'outbox/captures/probe-college'
mkdirSync(outDir, { recursive: true })

const get = async (url, ms = 60000) => {
  try {
    const r = await fetch(url, { signal: AbortSignal.timeout(ms), headers: { accept: 'application/json' } })
    return { status: r.status, text: await r.text() }
  } catch (e) { return { status: 0, text: String((e && e.message) || e) } }
}
const json = t => { try { return JSON.parse(t) } catch { return null } }

// ── 1. SLATE ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const days = []
const rows = { CFB: [], CBB: [] }
const perDay = []
const bodies = {}
for (let n = -8; n <= 6; n++) {
  const day = dayOffset(n); days.push(day)
  const r = await get(`${RELAY}/context/date/${day}?include=cbb`, 40000)
  const j = r.status === 200 ? json(r.text) : null
  if (!j) { perDay.push({ day, status: r.status, note: 'no usable body' }); continue }
  const games = [...(j.games?.regular || []), ...(j.games?.postseason || [])]
  bodies[day] = j
  const d = { day, status: 200 }
  for (const s of ['CFB', 'CBB']) {
    const g = games.filter(x => x.sport === s)
    d[s] = { rows: g.length, withBothTeamIds: g.filter(x => x.home_team_id && x.away_team_id).length, withEventId: g.filter(x => x.espn_event_id).length }
    for (const x of g) rows[s].push({ day, id: String(x.espn_event_id ?? ''), home: x.home, away: x.away, homeId: x.home_team_id ? String(x.home_team_id) : null, awayId: x.away_team_id ? String(x.away_team_id) : null, state: x.finalized_at ? 'final' : 'open', raw: x })
  }
  perDay.push(d)
}

// The FIXTURE DAY: the latest day of the window with a CFB row that carries both team ids (the games a viewer can open today). The slate subsets written below hold that day's rows byte for byte (the first six with both ids per sport), and the standings subsets below keep THOSE rows' teams, so a render check can open a Dossier on a fixture row and find both teams in the table (or, for a team the
// table does not hold, see that said).
const fixtureDay = [...days].reverse().find(d => rows.CFB.some(x => x.day === d && x.homeId && x.awayId)) ?? null
const fixtureRows = { CFB: rows.CFB.filter(x => x.day === fixtureDay && x.homeId && x.awayId).slice(0, 6), CBB: rows.CBB.filter(x => x.day === fixtureDay && x.homeId && x.awayId).slice(0, 6) }
const fixtureFiles = []
if (fixtureDay) for (const s of ['CFB', 'CBB']) {
  const j = bodies[fixtureDay]
  const kept = fixtureRows[s].map(x => x.raw)
  const body = { ...j, games: { ...j.games, regular: kept, postseason: [] }, briefs: [], series: [], standings: j.standings ?? [] }
  const file = `context-${fixtureDay}-${s.toLowerCase()}-subset.json`
  writeFileSync(`${outDir}/${file}`, JSON.stringify(body))
  fixtureFiles.push({ file, rows: kept.length, bytes: JSON.stringify(body).length })
}

// ── 2. STANDINGS and 3. JOIN ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
/** Every standings entry under a payload, in document order, each with the path of group names above it. */
const entriesOf = (node, path = []) => {
  const here = [...path, node.abbreviation || node.name].filter(Boolean)
  const own = (node.standings?.entries || []).map(e => ({ e, group: here.join(' > ') }))
  return own.concat((node.children || []).flatMap(c => entriesOf(c, here)))
}
const standings = {}
for (const [s, cfg] of Object.entries(SPORTS)) {
  const r = await get(RELAY + cfg.standings, 90000)
  const rec = { path: cfg.standings, status: r.status, bytes: Buffer.byteLength(r.text) }
  const j = r.status === 200 ? json(r.text) : null
  if (!j) { rec.note = 'no usable body: ' + r.text.slice(0, 160); standings[s] = rec; continue }
  const all = entriesOf(j)
  rec.groups = (j.children || []).map(c => ({ name: c.abbreviation || c.name, entries: entriesOf(c).length }))
  rec.teams = all.length
  rec.season = j.season ?? null
  const ids = all.map(x => String(x.e.team?.id))
  rec.uniqueTeamIds = new Set(ids).size
  // For each stat `type`: how many entries carry it, one sample name and display value, and whether the value was ever non-numeric.
  const byType = {}
  for (const { e } of all) for (const st of e.stats || []) {
    const t = byType[st.type] ??= { entries: 0, name: st.name, abbreviation: st.abbreviation ?? null, sample: st.displayValue ?? null, numericValue: 0 }
    t.entries++
    if (typeof st.value === 'number') t.numericValue++
  }
  rec.statTypes = byType
  // FORMATS and INVARIANTS the decoder will enforce, measured over EVERY team (a strict decoder that refuses a legitimate value would blank the whole feed): the record strings, the streak, the number of
  // entries carrying a `type` twice (the decoder reads by type and must know it is unique), games played from the record string, and ESPN's own per-game average and wins/losses beside the totals.
  const REC = /^\d+-\d+$/, STRK = /^[WL]\d+$/
  const expected = s === 'CFB' ? { total: REC, homerecord: REC, awayrecord: REC, vsconf: REC, vsaprankedteams: REC, streak: STRK } : { total: REC, home: REC, road: REC, vsconf: REC, vsaprankedteams: REC, streak: STRK }
  rec.formats = {}
  for (const [ty, re] of Object.entries(expected)) {
    let ok = 0; const bad = {}
    for (const { e } of all) { const v = (e.stats || []).find(x => x.type === ty)?.displayValue; if (typeof v === 'string' && re.test(v.trim())) ok++; else bad[String(v)] = (bad[String(v)] || 0) + 1 }
    rec.formats[ty] = { matching: ok, of: all.length, notMatching: Object.fromEntries(Object.entries(bad).slice(0, 8)) }
  }
  const stat = (e, ty) => (e.stats || []).find(x => x.type === ty)
  const num = (e, ty) => { const v = stat(e, ty)?.value; return typeof v === 'number' ? v : null }
  const gamesOf = e => { const m = /^(\d+)-(\d+)$/.exec(String(stat(e, 'total')?.displayValue ?? '').trim()); return m ? Number(m[1]) + Number(m[2]) : null }
  rec.invariants = {
    entriesWithADuplicatedType: all.filter(({ e }) => new Set((e.stats || []).map(x => x.type)).size !== (e.stats || []).length).length,
    teamsWithNoGames: all.filter(({ e }) => gamesOf(e) === 0).length,
    teamsWithNoRecordString: all.filter(({ e }) => gamesOf(e) === null).length,
    pointDifferentialNotPFminusPA: all.filter(({ e }) => num(e, 'pointdifferential') !== null && num(e, 'pointdifferential') !== num(e, 'pointsfor') - num(e, 'pointsagainst')).length,
    blankShortName: all.filter(({ e }) => !String(e.team?.shortDisplayName ?? '').trim()).length,
    blankAbbreviation: all.filter(({ e }) => !String(e.team?.abbreviation ?? '').trim()).length,
    sampleNames: all.slice(0, 3).map(({ e }) => `${e.team?.id} ${e.team?.shortDisplayName} / ${e.team?.abbreviation} / ${e.team?.displayName}`),
  }
  if (s === 'CBB') {
    const avgOff = all.filter(({ e }) => gamesOf(e) > 0 && Math.abs(num(e, 'pointsfor') / gamesOf(e) - num(e, 'avgpointsfor')) > 0.05)
    const avgDef = all.filter(({ e }) => gamesOf(e) > 0 && Math.abs(num(e, 'pointsagainst') / gamesOf(e) - num(e, 'avgpointsagainst')) > 0.05)
    rec.invariants.avgPointsForNotPFoverGames = avgOff.length
    rec.invariants.avgPointsAgainstNotPAoverGames = avgDef.length
    rec.invariants.avgMismatchSamples = avgOff.slice(0, 4).map(({ e }) => `${e.team?.shortDisplayName}: pf ${num(e, 'pointsfor')} games ${gamesOf(e)} avg ${num(e, 'avgpointsfor')}`)
    rec.invariants.winsLossesNotTheRecordString = all.filter(({ e }) => `${num(e, 'wins')}-${num(e, 'losses')}` !== String(stat(e, 'total')?.displayValue ?? '').trim()).length
  }
  rec.statTypeCount = Object.keys(byType).length
  rec.typesOnEveryEntry = Object.entries(byType).filter(([, t]) => t.entries === all.length).map(([k]) => k)
  rec.typesOnSomeEntries = Object.entries(byType).filter(([, t]) => t.entries < all.length).map(([k, t]) => `${k}:${t.entries}`)
  // JOIN: slate rows with both ids, found by id.
  const idSet = new Set(ids)
  const slate = rows[s].filter(x => x.homeId && x.awayId)
  const found = slate.filter(x => idSet.has(x.homeId) && idSet.has(x.awayId))
  rec.join = { slateRows: rows[s].length, withBothIds: slate.length, bothFoundById: found.length, missing: slate.filter(x => !(idSet.has(x.homeId) && idSet.has(x.awayId))).map(x => `${x.day} ${x.away} @ ${x.home} (${x.awayId}/${x.homeId}) absent: ${[!idSet.has(x.awayId) && 'away', !idSet.has(x.homeId) && 'home'].filter(Boolean).join('+')}`) }
  rec.join.bothAbsent = slate.filter(x => !idSet.has(x.homeId) && !idSet.has(x.awayId)).length
  rec.join.onlyAwayAbsent = slate.filter(x => idSet.has(x.homeId) && !idSet.has(x.awayId)).length
  rec.join.onlyHomeAbsent = slate.filter(x => !idSet.has(x.homeId) && idSet.has(x.awayId)).length
  // A SUBSET fixture: the teams of the FIXTURE rows above (byte for byte), padded to 12 with the first entries in document order. Nothing invented; the rest of the list is dropped.
  const byId = new Map(all.map(x => [String(x.e.team?.id), x.e]))
  const keep = new Set()
  for (const row of fixtureRows[s]) for (const id of [row.homeId, row.awayId]) if (id && byId.has(id) && keep.size < 12) keep.add(byId.get(id))
  rec.fixture = { day: fixtureDay, rows: fixtureRows[s].length, teamsOfTheRowsInTheTable: keep.size, idsOfTheRowsNotInTheTable: fixtureRows[s].flatMap(x => [x.homeId, x.awayId]).filter(id => !byId.has(id)) }
  for (const { e } of all) { if (keep.size >= 12) break; keep.add(e) }
  const cut = node => ({ ...node, ...(node.standings ? { standings: { ...node.standings, entries: node.standings.entries.filter(e => keep.has(e)) } } : {}), ...(node.children ? { children: node.children.map(cut) } : {}) })
  const sub = cut(j)
  sub.seasons = undefined // ESPN's 25-season history is not read; it is 17 KB of unrelated rows
  rec.subsetFile = `standings-${s.toLowerCase()}-subset.json`
  rec.subsetBytes = JSON.stringify(sub).length
  rec.subsetTeams = keep.size
  writeFileSync(`${outDir}/${rec.subsetFile}`, JSON.stringify(sub))
  standings[s] = rec
}

// ── 4. SUMMARY ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const summaries = {}
for (const [s, cfg] of Object.entries(SPORTS)) {
  // The games a Dossier opens on are mostly NOT finals, and a final can lose keys a scheduled game carries (the NFL probe's one in-progress game had lost its `lastFiveGames`), so: up to 8 games not yet finalized, nearest day first,
  // then up to 2 finals, newest first. The first run of this probe read only finals (16 of 16 carried neither key), which cannot answer the question for a scheduled game.
  const open = rows[s].filter(x => x.id && x.state === 'open').sort((a, b) => a.day.localeCompare(b.day)).slice(0, 8)
  const done = rows[s].filter(x => x.id && x.state === 'final').sort((a, b) => b.day.localeCompare(a.day)).slice(0, 2)
  const pick = [...open, ...done]
  const recs = []
  let written = false
  // The relay first, for the first game only: is it still 403, and why? (one request answers the premise `espnSummaryAllowed` needs a hyphen)
  const viaRelay = pick[0] ? await get(`${RELAY}/espn-summary/sports/${cfg.path}/summary?event=${pick[0].id}`, 40000) : null
  for (const row of pick) {
    const r = await get(`${ESPN}/sports/${cfg.path}/summary?event=${row.id}`, 60000)
    const rec = { day: row.day, rowState: row.state, id: row.id, game: `${row.away} @ ${row.home}`, status: r.status, bytes: Buffer.byteLength(r.text) }
    const d = r.status === 200 ? json(r.text) : null
    if (d) {
      const ss = d.seasonseries
      rec.state = d.header?.competitions?.[0]?.status?.type?.name ?? null
      rec.topKeys = Object.keys(d)
      rec.hasSeasonseries = ss !== undefined
      rec.seasonseries = Array.isArray(ss) ? ss.map(x => ({ type: x.type, title: x.title, label: x.seriesLabel, summary: x.summary, shortSummary: x.shortSummary, seriesScore: x.seriesScore, totalCompetitions: x.totalCompetitions, events: (x.events || []).length, completed: x.completed })) : (ss === undefined ? null : `not an array: ${typeof ss}`)
      rec.hasLastFiveGames = d.lastFiveGames !== undefined
      rec.lastFiveGames = Array.isArray(d.lastFiveGames) ? d.lastFiveGames.map(t => ({ team: t.team?.abbreviation, events: (t.events || []).length })) : null
      rec.competitors = (d.header?.competitions?.[0]?.competitors || []).map(c => ({ id: String(c.id ?? c.team?.id), abbreviation: c.team?.abbreviation, homeAway: c.homeAway, winner: c.winner ?? null, score: c.score ?? null }))
      const l5 = Array.isArray(d.lastFiveGames) ? d.lastFiveGames : null
      if (l5) rec.lastFiveGamesEventKeys = l5.map(t => Object.keys((t.events || [])[0] || {}))
      if (l5) rec.lastFiveGamesTeamKeys = l5.map(t => Object.keys(t).filter(k => k !== 'events'))
      if (!written && (ss !== undefined || l5) && rec.bytes <= 700000) { writeFileSync(`${outDir}/summary-${s.toLowerCase()}-${row.id}.json`, r.text); rec.written = true; written = true }
    }
    recs.push(rec)
  }
  summaries[s] = { relay: viaRelay ? { status: viaRelay.status, bytes: Buffer.byteLength(viaRelay.text), body: viaRelay.text.slice(0, 80) } : null, requested: recs.length, answered: recs.filter(x => x.status === 200).length, withSeasonseries: recs.filter(x => x.hasSeasonseries).length, withLastFiveGames: recs.filter(x => x.hasLastFiveGames).length, results: recs }
}

const coverage = {
  days, slate: Object.fromEntries(Object.entries(rows).map(([s, r]) => [s, r.length])),
  note: `slate window ${days[0]}..${days[days.length - 1]} (${days.length} days): CFB ${rows.CFB.length} rows (${rows.CFB.filter(x => x.homeId && x.awayId).length} with both team ids), CBB ${rows.CBB.length} rows (${rows.CBB.filter(x => x.homeId && x.awayId).length} with both team ids); `
    + `summaries: CFB ${summaries.CFB.answered} of ${summaries.CFB.requested} answered, ${summaries.CFB.withSeasonseries} with seasonseries, ${summaries.CFB.withLastFiveGames} with lastFiveGames; CBB ${summaries.CBB.answered} of ${summaries.CBB.requested} answered, ${summaries.CBB.withSeasonseries} with seasonseries, ${summaries.CBB.withLastFiveGames} with lastFiveGames (per sport: up to 8 not-yet-finalized slate rows, nearest day first, and up to 2 finals; not every game)`,
}
coverage.fixtureDay = fixtureDay
coverage.fixtureFiles = fixtureFiles
writeFileSync('outbox/probe-college-latest.json', JSON.stringify({ capturedAt: new Date().toISOString(), coverage, perDay, standings, summaries }, null, 1))

console.log(coverage.note)
console.log(`fixture day ${fixtureDay}: ${fixtureFiles.map(f => `${f.file} (${f.rows} rows, ${f.bytes} bytes)`).join('; ') || 'none'}`)
for (const d of perDay) console.log(`${d.day} ${d.status} CFB ${JSON.stringify(d.CFB ?? null)} CBB ${JSON.stringify(d.CBB ?? null)}`)
for (const [s, r] of Object.entries(standings)) {
  console.log(`${s} standings ${r.path} status ${r.status} ${r.bytes} bytes; ${r.teams ?? '?'} teams (${r.uniqueTeamIds ?? '?'} unique ids), ${r.statTypeCount ?? '?'} stat types; on every entry: ${(r.typesOnEveryEntry || []).length}; on some only: ${(r.typesOnSomeEntries || []).join(', ') || 'none'}`)
  if (r.formats) for (const [t, v] of Object.entries(r.formats)) console.log(`${s} format ${t}: ${v.matching} of ${v.of} match; not matching: ${JSON.stringify(v.notMatching)}`)
  if (r.invariants) console.log(`${s} invariants: ${JSON.stringify(r.invariants)}`)
  if (r.join) console.log(`${s} join by id: ${r.join.bothFoundById} of ${r.join.withBothIds} rows with both ids found (${r.join.slateRows} rows in the window); missing: ${r.join.missing.join('; ') || 'none'}`)
  if (r.statTypes) for (const [t, v] of Object.entries(r.statTypes)) if (!/_/.test(t)) console.log(`  ${s} type ${t.padEnd(24)} ${String(v.entries).padStart(4)} entries  ${v.name} [${v.abbreviation}] sample ${v.sample}`)
}
for (const [s, r] of Object.entries(summaries)) {
  console.log(`${s} summaries: relay ${r.relay ? `${r.relay.status} (${r.relay.bytes} bytes: ${r.relay.body.replace(/\s+/g, ' ')})` : 'not requested'}; ESPN direct ${r.answered}/${r.requested} answered, seasonseries ${r.withSeasonseries}, lastFiveGames ${r.withLastFiveGames}`)
  for (const x of r.results) console.log(`  ${x.day} [row ${x.rowState}] ${x.game} ${x.id} status ${x.status} ${x.state ?? ''} seasonseries=${x.hasSeasonseries} lastFive=${x.hasLastFiveGames}${x.hasSeasonseries ? ' ' + JSON.stringify(x.seasonseries) : ''}`)
}
const answered = Object.values(standings).filter(r => r.teams).length + Object.values(summaries).filter(r => r.answered).length
if (answered === 0) process.exit(1)
