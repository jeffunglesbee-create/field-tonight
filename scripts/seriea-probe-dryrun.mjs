// Runs the Serie A Dossier probe's BROWSER HALF (scripts/tonight-seriea-dossier-probe.mjs, the same code, not a copy) against the BUILT page (`public/`, after `npm run build`) with the relay mocked from
// the real captures, before it is run on the live site. What this settles: the selectors and the sequence (cards on a past `?date=`, the Dossier opening from a card, the standings and goals blocks,
// the Standings tab's Serie A tab and its Tonight pills) work on the page this repo builds. What it does NOT settle: whether the LIVE relay still serves a past day's Serie A rows, whether the
// deployed page is this build, and anything the live ESPN feed does that the captures do not: only the runner can (`tonight-seriea-dossier-probe.yml`).
//
// The mocked relay answers `/context/date/<day>` from the runner capture of that day (outbox/captures/20261203T2106Z/context-<day>.json: the real rows, among them Inter Milan v Genoa on 11-28 with NO team
// ids and Cagliari v Milan on 11-30), an empty slate for a day with no capture, and the Serie A table from the real capture of 2026-12-03 (test/fixtures/standings-ita1-2026-12-03.json). Every
// other request is aborted, as render-check does for what it does not mock.
//
// Usage: node scripts/seriea-probe-dryrun.mjs [--expect PASS|NAMED|FAIL|NO-GAME|NO-MILAN-GAME] [--public <dir>] [--no-capture-day 2026-11-30] [--no-standings]
//   --public DIR         serve this build instead of ./public (Rule 90: a build with the fix reverted must make the probe say FAIL)
//   --no-capture-day D   the mock answers day D with an empty slate (the Milan game is then unreachable)
//   --no-standings       the Serie A table answers 500
import { readFileSync, existsSync } from 'node:fs'
import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { dirname, extname, join, normalize } from 'node:path'
import { fileURLToPath } from 'node:url'
import { probe } from './tonight-seriea-dossier-probe.mjs'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const CAP = join(ROOT, 'outbox/captures/20261203T2106Z')
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const args = process.argv.slice(2)
const flag = n => args.includes(n)
const val = n => { const i = args.indexOf(n); return i >= 0 ? args[i + 1] : null }
for (const a of args.filter(x => x.startsWith('--'))) if (!['--expect', '--public', '--no-capture-day', '--no-standings'].includes(a)) { console.error(`unknown flag ${a}`); process.exit(2) }
const noCaptureDay = val('--no-capture-day')
const noStandings = flag('--no-standings')

const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.woff2': 'font/woff2', '.txt': 'text/plain' }
const serve = () => new Promise(resolve => {
  const root = val('--public') ? normalize(val('--public')) : join(ROOT, 'public')
  const server = createServer(async (req, res) => {
    const url = new URL(req.url, 'http://x'); const rel = url.pathname === '/' ? '/index.html' : url.pathname
    try { const body = await readFile(join(root, normalize(rel))); res.writeHead(200, { 'content-type': TYPES[extname(rel)] ?? 'application/octet-stream' }); res.end(body) }
    catch { res.writeHead(404); res.end('not found') }
  }).listen(0, () => resolve({ server, base: `http://localhost:${server.address().port}` }))
})

const EMPTY = { games: { regular: [], postseason: [] } }
const contextFor = day => noCaptureDay === day ? EMPTY : existsSync(`${CAP}/context-${day}.json`) ? JSON.parse(readFileSync(`${CAP}/context-${day}.json`, 'utf8')) : EMPTY
const table = () => JSON.parse(readFileSync(join(ROOT, 'test/fixtures/standings-ita1-2026-12-03.json'), 'utf8'))

/** What the mocked relay answers for a path: { status, body } or null (aborted). */
const answer = path => {
  if (path.startsWith('/context/date/')) return { status: 200, body: contextFor(path.slice('/context/date/'.length).split('?')[0]) }
  if (path === '/espn-standings/soccer/ita.1/standings') return noStandings ? { status: 500, body: { error: 'down' } } : { status: 200, body: table() }
  return null
}

const { server, base } = await serve()
const seen = []
const onPage = async page => {
  await page.route(u => u.href.startsWith(RELAY) || /open-meteo|statsapi|espn|raw\.githubusercontent/.test(u.hostname), route => {
    const u = new URL(route.request().url())
    if (u.href.startsWith(RELAY)) {
      const a = answer(u.pathname + u.search)
      seen.push(`${u.pathname} ${a ? a.status : 'aborted'}`)
      if (a) return route.fulfill({ status: a.status, contentType: 'application/json', headers: { 'access-control-allow-origin': '*' }, body: JSON.stringify(a.body) })
    }
    return route.abort()
  })
}
const fetchJson = async path => { const a = answer(path); return a ? { status: a.status, body: a.body } : { status: 0, body: null, error: 'not mocked' } }

const result = await probe({ site: base, relay: RELAY, fetchJson, onPage, today: '2026-12-02', lookback: 6, write: false, noExit: true })
server.close()
console.log(JSON.stringify({ verdict: result.verdict, coverage: result.coverage, perDay: result.perDay, games: result.games.map(g => ({ why: g.why, day: g.day, game: `${g.home} v ${g.away}`, drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, standings: g.standings, placement: g.placement, cells: g.cells, oracles: g.oracles, goals: g.goals, goalsNote: g.read.goalsNote, pills: g.pills, pillDetail: g.pillDetail, standingsNote: g.read.standingsNote, errors: g.errors })) }, null, 1))
console.log(`mock relay requests answered or aborted: ${seen.length} (${[...new Set(seen)].slice(0, 12).join('; ')})`)
const want = val('--expect')
if (want && result.verdict !== want) { console.error(`dry run: verdict ${result.verdict}, expected ${want}`); process.exit(1) }
console.log(`dry run done: verdict ${result.verdict}${want ? ` (expected ${want}: as expected)` : ''}`)
