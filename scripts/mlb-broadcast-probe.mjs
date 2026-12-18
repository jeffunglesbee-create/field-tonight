// field-tonight: does MLB's own schedule feed say, for a past date, what the relay's ARCHIVE leaves null (`streams` on an MLB game)? Read on a runner (the authoring sandbox cannot reach statsapi.mlb.com or
// *.workers.dev). For each date it fetches statsapi's schedule with `hydrate=broadcasts(all),team` (the URL field-tonight's own `Schedule.fs` asks for) and the relay's `/context/date/<day>` MLB rows, and writes
// side by side: per game the statsapi teams, its broadcasts (name, type, isNational, language) and the archive's home, away and `streams`; plus counts: games each side holds, games whose two teams can be
// matched by the last word of the team name, how many of those have `streams` null in the archive and a TV broadcast in statsapi. SHAPES AND NAMES ONLY, no value of any kind beyond the broadcasters' names.
// Usage: node scripts/mlb-broadcast-probe.mjs --self-test
//        node scripts/mlb-broadcast-probe.mjs [--days YYYY-MM-DD,...]     (runner only)
import { writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const STATS = 'https://statsapi.mlb.com/api/v1/schedule'
export const DEFAULT_DAYS = ['2026-07-04', '2026-06-20', '2026-08-10']

/** The key two spellings of a club share: the last word of its name ("Toronto Blue Jays" and "Blue Jays" are "jays"; "Red Sox" is "sox", so the full tail of two words is used for the sox and jays clubs).
 *  Pure. A deliberately blunt key: the probe reports how many games it matches, and does not claim a mapping. */
export const clubKey = name => {
  const w = String(name ?? '').trim().toLowerCase().split(/\s+/)
  const last2 = w.slice(-2).join(' ')
  return ['red sox', 'white sox', 'blue jays'].includes(last2) ? last2 : (w[w.length - 1] ?? '')
}

/** statsapi games as { home, away, broadcasts: [{ name, type, isNational, language }] }. Pure. */
export const statsGames = body => (body?.dates ?? []).flatMap(d => d.games ?? []).map(g => ({
  home: g.teams?.home?.team?.name ?? null, away: g.teams?.away?.team?.name ?? null,
  broadcasts: (g.broadcasts ?? []).map(b => ({ name: b.name ?? null, type: b.type ?? null, isNational: b.isNational ?? null, language: b.language ?? null })),
}))

/** The archive's MLB rows as { home, away, streams }. Pure. */
export const archiveGames = body => [...(body?.games?.regular ?? []), ...(body?.games?.postseason ?? [])].filter(g => g.sport === 'MLB').map(g => ({ home: g.home, away: g.away, streams: g.streams ?? null }))

/** The two lists matched by (home key, away key): { matched: [{ stats, archive }], statsOnly, archiveOnly }. Pure. A key seen twice (a doubleheader) is matched in order. */
export const matchGames = (stats, archive) => {
  const pool = new Map()
  for (const a of archive) { const k = clubKey(a.home) + '|' + clubKey(a.away); pool.set(k, [...(pool.get(k) ?? []), a]) }
  const matched = [], statsOnly = []
  for (const s of stats) {
    const k = clubKey(s.home) + '|' + clubKey(s.away), left = pool.get(k) ?? []
    if (left.length) { matched.push({ stats: s, archive: left.shift() }); pool.set(k, left) } else statsOnly.push(s)
  }
  return { matched, statsOnly, archiveOnly: [...pool.values()].flat() }
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  eq('last word', clubKey('Toronto Blue Jays'), 'blue jays')
  eq('the short form matches', clubKey('Blue Jays'), 'blue jays')
  eq('Red Sox is not White Sox', [clubKey('Boston Red Sox'), clubKey('Chicago White Sox')], ['red sox', 'white sox'])
  eq('a one-word club', clubKey('Yankees'), 'yankees')
  eq('an empty name', clubKey(null), '')
  const st = [{ home: 'Toronto Blue Jays', away: 'Boston Red Sox', broadcasts: [] }, { home: 'Atlanta Braves', away: 'New York Mets', broadcasts: [] }]
  const ar = [{ home: 'Blue Jays', away: 'Red Sox', streams: 'x' }, { home: 'Cubs', away: 'Cardinals', streams: null }]
  const m = matchGames(st, ar)
  eq('one game matches', m.matched.length, 1)
  eq('the unmatched statsapi game is named', m.statsOnly.map(s => s.home), ['Atlanta Braves'])
  eq('the unmatched archive game is named', m.archiveOnly.map(a => a.home), ['Cubs'])
  eq('a doubleheader is matched in order', matchGames([{ home: 'Atlanta Braves', away: 'New York Mets' }, { home: 'Atlanta Braves', away: 'New York Mets' }], [{ home: 'Braves', away: 'Mets', streams: 'a' }, { home: 'Braves', away: 'Mets', streams: 'b' }]).matched.map(x => x.archive.streams), ['a', 'b'])
  eq('statsapi games are read from dates[].games', statsGames({ dates: [{ games: [{ teams: { home: { team: { name: 'A' } }, away: { team: { name: 'B' } } }, broadcasts: [{ name: 'MLB.TV', type: 'TV', isNational: false, language: 'en' }] }] }] }),
    [{ home: 'A', away: 'B', broadcasts: [{ name: 'MLB.TV', type: 'TV', isNational: false, language: 'en' }] }])
  eq('the archive MLB rows only', archiveGames({ games: { regular: [{ sport: 'MLB', home: 'A', away: 'B', streams: null }, { sport: 'NBA', home: 'C', away: 'D', streams: 'x' }], postseason: [] } }), [{ home: 'A', away: 'B', streams: null }])
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('Red Sox as White Sox', clubKey('Boston Red Sox'), 'white sox')
  refuse('two matches', matchGames(st, ar).matched.length, 2)
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)
  if (bad.length) { console.error('mlb-broadcast-probe self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('mlb-broadcast-probe self-test: ok (the deliberately wrong expectations were refused)')
}

const run = async () => {
  const i = process.argv.indexOf('--days')
  const days = i >= 0 ? process.argv[i + 1].split(',') : DEFAULT_DAYS
  const out = []
  for (const day of days) {
    const s = await fetch(`${STATS}?sportId=1&date=${day}&hydrate=broadcasts(all),team`).then(async r => ({ status: r.status, body: r.ok ? await r.json() : null })).catch(e => ({ status: 0, body: null, err: String(e) }))
    const a = await fetch(`${RELAY}/context/date/${day}`).then(async r => ({ status: r.status, body: r.ok ? await r.json() : null })).catch(e => ({ status: 0, body: null, err: String(e) }))
    const stats = statsGames(s.body), archive = archiveGames(a.body), m = matchGames(stats, archive)
    const tv = g => g.broadcasts.filter(b => b.type === 'TV')
    out.push({
      day, statsapiStatus: s.status, archiveStatus: a.status, statsapiGames: stats.length, archiveMlbGames: archive.length,
      matched: m.matched.length, statsapiOnly: m.statsOnly.length, archiveOnly: m.archiveOnly.length,
      matchedWhereArchiveStreamsNull: m.matched.filter(x => x.archive.streams === null).length,
      ofThose_statsapiHasATvBroadcast: m.matched.filter(x => x.archive.streams === null && tv(x.stats).length > 0).length,
      sample: m.matched.slice(0, 6).map(x => ({ statsapi: `${x.stats.away} @ ${x.stats.home}`, statsapiBroadcasts: x.stats.broadcasts, archive: `${x.archive.away} @ ${x.archive.home}`, archiveStreams: x.archive.streams })),
      unmatchedStatsapi: m.statsOnly.slice(0, 4).map(g => `${g.away} @ ${g.home}`), unmatchedArchive: m.archiveOnly.slice(0, 4).map(g => `${g.away} @ ${g.home}`),
    })
  }
  writeFileSync('outbox/mlb-broadcast-probe-latest.json', JSON.stringify({ coverage: `${out.length} date(s): ${days.join(', ')}; one statsapi call and one relay call per date`, days: out }, null, 1) + '\n')
  for (const d of out) console.log(`${d.day}: statsapi ${d.statsapiStatus} (${d.statsapiGames} games), archive ${d.archiveStatus} (${d.archiveMlbGames} MLB), matched ${d.matched}, archive streams null on ${d.matchedWhereArchiveStreamsNull} of them, statsapi has a TV broadcast for ${d.ofThose_statsapiHasATvBroadcast}`)
  console.log(`coverage: ${out.length} date(s), sampling the first six matched games each`)
  process.exit(out.every(d => d.statsapiStatus === 200 && d.archiveStatus === 200) ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
