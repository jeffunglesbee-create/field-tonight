// field-tonight: reconstruct past days' picks a SECOND way, with the MLB games the relay's archive left without `streams` filled from MLB's own schedule (owner, 2026-12-18: "Yes, build the MLB fill from
// derived verdicts"). The record is `pre-slate-v2`, in `outbox/picks/reconstructed-v2/<day>.json`, BESIDE v1 (`reconstructed/`) and the recorded picks, over neither (first write wins).
//
// WHAT IS STORED: the verdict word "national" or "regional" per filled game id, never a broadcaster's name (Rule 45: the terms of a vendor's data are for a human to read, and a name is the vendor's own text).
// HOW THE VERDICT IS DERIVED (probe, 2026-12-18, outbox/mlb-broadcast-probe-latest.json): Scout's Gate 0 disqualifies a game only when it is on NATIONAL outlets and no local one; the archive's own row for a
// Phillies game at the Cardinals reads "MLB.TV, FS1, Cardinals.TV, NBC Sports Phil", national FS1 beside two local feeds, and Scout qualifies it. MLB's feed lists the same game as FS1 (isNational: true) and two
// other TV broadcasts (isNational: false). So "any broadcast flagged national" would wrongly disqualify it. The rule used is: the game's TV broadcasts (type TV; radio is not television) are ALL flagged national
// -> "national"; at least one TV broadcast is not flagged national -> "regional"; no TV broadcast at all -> no fill (Gate 0 stays unanswerable, as the archive left it).
//
// WHAT IT CANNOT DO: add a game. MLB's feed holds games the archive has no row for (14 against 7 on 2026-06-20); a game the archive lacks is counted and not added.
// Matching is by the last word of each club's name (`clubKey`, the probe's); a game whose two clubs match no archive row is not filled and is counted.
//
// Coverage is printed: days asked, days with MLB games that have no streams, games filled, games left unfilled and why. A day whose archive or MLB feed cannot be read is FAILED, named, nothing written for it.
// Usage: node scripts/picks-reconstruct-v2.mjs --self-test
//        node scripts/picks-reconstruct-v2.mjs --from YYYY-MM-DD --to YYYY-MM-DD [--relay URL] [--out DIR]     (build/ must be compiled; runner only)
import { mkdirSync, writeFileSync, rmSync, mkdtempSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { join } from 'node:path'
import { tmpdir } from 'node:os'
import { RELAY, daysBetween, etToday, isPast } from './picks-reconstruct.mjs'
import { statsGames, matchGames } from './mlb-broadcast-probe.mjs'

const STATS = 'https://statsapi.mlb.com/api/v1/schedule'

/** The verdict MLB's broadcasts for one game give Scout's Gate 0: "national" when every TV broadcast is flagged national, "regional" when at least one TV broadcast is not, null when there is no TV broadcast. Pure. */
export const deriveVerdict = broadcasts => {
  const tv = (broadcasts ?? []).filter(b => b.type === 'TV')
  if (tv.length === 0) return null
  return tv.every(b => b.isNational === true) ? 'national' : 'regional'
}

/** True when an archive `streams` value says nothing (null, absent or blank), which is the gap the fill is for. Pure. */
export const lacksStreams = s => s == null || String(s).trim() === ''

/** The archive's MLB rows as { id, home, away, streams }. Pure. */
export const archiveRows = body => [...(body?.games?.regular ?? []), ...(body?.games?.postseason ?? [])].filter(g => g.sport === 'MLB').map(g => ({ id: g.id ?? null, home: g.home, away: g.away, streams: g.streams ?? null }))

/** What the fill does for one day: { fill: { id: verdict }, noStreams, unmatched (archive games with no streams that MLB's feed has no pairing for), noTv (matched, but no TV broadcast), statsOnly (MLB games the archive lacks) }.
 *  Only archive rows without streams and WITH an id are candidates; the archive's own streams are never replaced. Pure. */
export const fillFor = (archive, stats) => {
  const candidates = archive.filter(a => lacksStreams(a.streams) && a.id != null)
  const m = matchGames(stats, archive)
  const fill = {}
  let noTv = 0
  for (const { stats: s, archive: a } of m.matched) {
    if (!lacksStreams(a.streams) || a.id == null) continue
    const v = deriveVerdict(s.broadcasts)
    if (v === null) noTv++
    else fill[a.id] = v
  }
  return { fill, noStreams: candidates.length, unmatched: candidates.length - Object.keys(fill).length - noTv, noTv, statsOnly: m.statsOnly.length }
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const tv = (name, isNational) => ({ name, type: 'TV', isNational })
  const radio = (name, isNational = false) => ({ name, type: 'AM', isNational })
  eq('every TV broadcast national: national', deriveVerdict([tv('a', true), tv('b', true)]), 'national')
  eq('national beside a local TV feed: regional (the Phillies at Cardinals game)', deriveVerdict([tv('a', true), tv('b', false), tv('c', false), tv('a', true)]), 'regional')
  eq('local TV only: regional', deriveVerdict([tv('a', false), tv('b', false)]), 'regional')
  eq('a national radio broadcast does not make a game national', deriveVerdict([tv('a', false), radio('r', true)]), 'regional')
  eq('national TV with local radio is national', deriveVerdict([tv('a', true), radio('r', false)]), 'national')
  eq('radio only: no verdict', deriveVerdict([radio('r')]), null)
  eq('no broadcasts: no verdict', deriveVerdict([]), null)
  eq('a flag that is missing is not national', deriveVerdict([{ name: 'a', type: 'TV', isNational: null }]), 'regional')
  eq('null streams lack streams', lacksStreams(null), true)
  eq('blank streams lack streams', lacksStreams('  '), true)
  eq('named streams do not', lacksStreams('YES'), false)
  const archive = [
    { id: 'g1', home: 'Washington Nationals', away: 'Pittsburgh Pirates', streams: null },
    { id: 'g2', home: 'New York Yankees', away: 'Minnesota Twins', streams: 'MLB.TV, YES' },
    { id: 'g3', home: 'Seattle Mariners', away: 'Toronto Blue Jays', streams: '' },
    { id: 'g4', home: 'Chicago Cubs', away: 'Cincinnati Reds', streams: null },
    { id: null, home: 'Texas Rangers', away: 'Detroit Tigers', streams: null },
  ]
  const stats = [
    { home: 'Washington Nationals', away: 'Pittsburgh Pirates', broadcasts: [tv('x', false)] },
    { home: 'New York Yankees', away: 'Minnesota Twins', broadcasts: [tv('x', true)] },
    { home: 'Seattle Mariners', away: 'Toronto Blue Jays', broadcasts: [tv('x', true), tv('y', true)] },
    { home: 'Houston Astros', away: 'Tampa Bay Rays', broadcasts: [tv('x', false)] },
    { home: 'Texas Rangers', away: 'Detroit Tigers', broadcasts: [tv('x', false)] },
  ]
  const r = fillFor(archive, stats)
  eq('only the games with no streams are filled', r.fill, { g1: 'regional', g3: 'national' })
  eq('a game the archive gave streams for is not touched whatever MLB says', 'g2' in r.fill, false)
  eq('a game with no id is not filled', Object.keys(r.fill).includes('null'), false)
  eq('games with no streams that have an id', r.noStreams, 3)
  eq('one is unmatched (g4: MLB has no Cubs v Reds game)', r.unmatched, 1)
  eq('MLB has one game the archive lacks, counted not added', r.statsOnly, 1)
  eq('no TV broadcast is counted', fillFor([{ id: 'a', home: 'Washington Nationals', away: 'Pittsburgh Pirates', streams: null }], [{ home: 'Washington Nationals', away: 'Pittsburgh Pirates', broadcasts: [radio('r')] }]).noTv, 1)
  eq('archive rows are read with their ids, MLB only', archiveRows({ games: { regular: [{ id: 'a', sport: 'MLB', home: 'H', away: 'A' }, { id: 'b', sport: 'NBA', home: 'H', away: 'A' }], postseason: [{ id: 'c', sport: 'MLB', home: 'H', away: 'A', streams: 'x' }] } }),
    [{ id: 'a', home: 'H', away: 'A', streams: null }, { id: 'c', home: 'H', away: 'A', streams: 'x' }])
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('national beside a local feed called national', deriveVerdict([tv('a', true), tv('b', false)]), 'national')
  refuse('radio counted as television', deriveVerdict([radio('r', true)]), 'national')
  refuse('a game with streams filled', Object.keys(fillFor(archive, stats).fill).includes('g2'), true)
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)
  if (bad.length) { console.error('picks-reconstruct-v2 self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('picks-reconstruct-v2 self-test: ok (the deliberately wrong expectations were refused)')
}

const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def }

const run = async () => {
  const from = argOf('--from', null), to = argOf('--to', null)
  const relay = argOf('--relay', RELAY), out = argOf('--out', 'outbox/picks/reconstructed-v2')
  if (!/^\d{4}-\d{2}-\d{2}$/.test(from ?? '') || !/^\d{4}-\d{2}-\d{2}$/.test(to ?? '')) { console.error('--from and --to are required, YYYY-MM-DD'); process.exit(2) }
  const today = etToday()
  const days = daysBetween(from, to)
  const asked = days.filter(d => isPast(d, today))
  const refused = days.filter(d => !isPast(d, today))
  if (refused.length) console.log(`not asked (not before ${today}, which picks-record records): ${refused.join(', ')}`)
  const work = mkdtempSync(join(tmpdir(), 'picks-reconstruct-v2-'))
  const t = { written: [], kept: [], noGap: 0, nothingFillable: [], failed: [], noStreams: 0, filled: 0, unmatched: 0, noTv: 0, statsOnly: 0 }
  const get = async url => { const r = await fetch(url); return { status: r.status, body: await r.text() } }
  for (const day of asked) {
    const ctx = await get(`${relay}/context/date/${day}`).catch(e => ({ status: 0, body: String(e) }))
    let ctxJson = null
    try { if (ctx.status === 200) ctxJson = JSON.parse(ctx.body) } catch { /* named below */ }
    if (!ctxJson) { console.log(`FAILED ${day}: /context/date answered ${ctx.status} (or not JSON); nothing written`); t.failed.push(day); continue }
    const archive = archiveRows(ctxJson)
    if (!archive.some(a => lacksStreams(a.streams) && a.id != null)) { t.noGap++; continue }
    const s = await get(`${STATS}?sportId=1&date=${day}&hydrate=broadcasts(all),team`).catch(e => ({ status: 0, body: String(e) }))
    let sJson = null
    try { if (s.status === 200) sJson = JSON.parse(s.body) } catch { /* named below */ }
    if (!sJson) { console.log(`FAILED ${day}: MLB's schedule answered ${s.status} (or not JSON); nothing written`); t.failed.push(day); continue }
    const r = fillFor(archive, statsGames(sJson))
    t.noStreams += r.noStreams; t.filled += Object.keys(r.fill).length; t.unmatched += r.unmatched; t.noTv += r.noTv; t.statsOnly += r.statsOnly
    if (Object.keys(r.fill).length === 0) { console.log(`${day}: ${r.noStreams} MLB game(s) without streams, none fillable (unmatched ${r.unmatched}, no TV broadcast ${r.noTv}); nothing written`); t.nothingFillable.push(day); continue }
    const ctxFile = join(work, `context-${day}.json`), fillFile = join(work, `fill-${day}.json`)
    writeFileSync(ctxFile, ctx.body)
    writeFileSync(fillFile, JSON.stringify(r.fill))
    const args = ['build/PicksReconstructMain.js', '--day', day, '--context', ctxFile, '--fill', fillFile, '--out', join(out, `${day}.json`)]
    const pick = await get(`${relay}/analytics/newspaper/${day}`).catch(e => ({ status: 0, body: String(e) }))
    if (pick.status === 200) { const f = join(work, `pick-${day}.json`); writeFileSync(f, pick.body); args.push('--pick', f) }
    mkdirSync(out, { recursive: true })
    const p = spawnSync(process.execPath, args, { encoding: 'utf8' })
    process.stdout.write(p.stdout ?? '')
    if (p.status !== 0) { console.log(`FAILED ${day}: ${(p.stderr ?? '').trim().slice(0, 300)}`); t.failed.push(day) }
    else if ((p.stdout ?? '').startsWith('EXISTS')) t.kept.push(day)
    else t.written.push(day)
  }
  rmSync(work, { recursive: true, force: true })
  console.log(`coverage: ${asked.length} past day(s) asked (${from} to ${to}); ${t.noGap} had no MLB game without streams; v2 written ${t.written.length}, kept as they were ${t.kept.length}, nothing fillable ${t.nothingFillable.length}, failed ${t.failed.length}${t.failed.length ? ` (${t.failed.join(', ')})` : ''}`)
  console.log(`games: ${t.noStreams} MLB game(s) without streams on the days that had any; filled ${t.filled}; unmatched to MLB's feed ${t.unmatched}; matched but no TV broadcast ${t.noTv}; MLB games the archive lacks (not added) ${t.statsOnly}`)
  console.log(t.failed.length === 0 ? 'PASS: every asked day was filled, kept, or had nothing to fill; nothing overwritten' : 'FAIL: see the failed days above')
  process.exit(t.failed.length === 0 ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
