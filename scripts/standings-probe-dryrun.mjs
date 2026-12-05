// Runs the Standings-lines probe's BROWSER HALF (scripts/tonight-standings-lines-probe.mjs, the same code, not a copy) against the BUILT page (`public/`, after `npm run build`) with the relay mocked from the real
// captures in test/fixtures/, before it is run on the live site. What this settles: the selectors and the sequence (the eight Standings tabs pressed one by one, each table's rows and dashed lines read) work on the
// page this repo builds, and the probe's verdict goes red for the defects it exists to catch (Rule 90: the flags below, and a build with the fix reverted through --public). What it does NOT settle: whether the
// DEPLOYED page is this build, what the live relay serves today, and anything the live ESPN feed does that the captures do not: only the runner can (`tonight-standings-lines-probe.yml`).
//
// The mocked relay answers each league's standings route from the real capture the page's own check uses (the same mapping as scripts/render-check.mjs), `/context/date/<day>` from the subset capture, and aborts every other
// request, as render-check does for what it does not mock. The oracle's two reads of the relay's body are answered by the same mock.
//
// Usage: node scripts/standings-probe-dryrun.mjs [--expect PASS|NOT-PASS] [--public <dir>] [--fail <key>] [--drift <key>]
//   --public DIR    serve this build instead of ./public (Rule 90: a build with the fix reverted must make the probe say NOT-PASS)
//   --fail KEY      the mocked relay answers that league's standings route with a 500 (the page names the failure: PAGE-NAMED-FAILURE)
//   --drift KEY     the ORACLE reads that league's body with every zone note removed while the page was served the real one (the page draws lines the oracle does not: DISAGREE)
// PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium in a Claude Code container (the repo's Playwright wants another revision).
import { readFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { dirname, extname, join, normalize } from 'node:path'
import { fileURLToPath } from 'node:url'
import { LEAGUES, probe } from './tonight-standings-lines-probe.mjs'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const FIX = join(ROOT, 'test/fixtures')
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const args = process.argv.slice(2)
const val = n => { const i = args.indexOf(n); return i >= 0 ? args[i + 1] : null }
for (const a of args.filter(x => x.startsWith('--'))) if (!['--expect', '--public', '--fail', '--drift'].includes(a)) { console.error(`unknown flag ${a}`); process.exit(2) }

/** The real captures the mocked relay serves per route: the same files render-check.mjs serves for these eight tabs. */
const TABLES = {
  '/espn-standings/soccer/eng.1/standings': 'standings-eng1-2026-12-01.json',
  '/espn-standings/soccer/uefa.champions/standings': 'standings-ucl-2026-11-30.json',
  '/espn-standings/soccer/eng.2/standings': 'standings-eng2-2026-12-01.json',
  '/espn-standings/soccer/esp.1/standings': 'standings-esp1-2026-12-03.json',
  '/espn-standings/soccer/ger.1/standings': 'standings-ger1-2026-12-03.json',
  '/espn-standings/soccer/ita.1/standings': 'standings-ita1-2026-12-03.json',
  '/espn-standings/soccer/fra.1/standings': 'standings-fra1-2026-12-03.json',
  '/espn-standings/soccer/usa.1/standings': 'standings-mls-2026-11-30.json',
}
// a probe league with no mocked route would be answered by an abort and read as the page's failure: the mock must cover every league the probe presses
for (const L of LEAGUES) if (!TABLES[L.route]) { console.error(`dry run: no mocked capture for ${L.key} (${L.route})`); process.exit(2) }
const keyRoute = key => { const L = LEAGUES.find(x => x.key === key); if (!L) { console.error(`dry run: no league ${key}`); process.exit(2) } return L.route }
const failRoute = val('--fail') ? keyRoute(val('--fail')) : null
const driftRoute = val('--drift') ? keyRoute(val('--drift')) : null

const fx = name => JSON.parse(readFileSync(join(FIX, name), 'utf8'))
const withoutNotes = body => { const c = JSON.parse(JSON.stringify(body)); for (const ch of c.children) for (const e of ch.standings.entries) delete e.note; return c }

/** What the mocked relay answers for a path: { status, body } or null (aborted). */
const answer = path => {
  if (path.startsWith('/context/date/')) return { status: 200, body: fx('context-2026-10-10-subset.json') }
  if (TABLES[path]) return path === failRoute ? { status: 500, body: { error: 'down' } } : { status: 200, body: fx(TABLES[path]) }
  return null
}

const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.woff2': 'font/woff2', '.txt': 'text/plain' }
const serve = () => new Promise(resolve => {
  const root = val('--public') ? normalize(val('--public')) : join(ROOT, 'public')
  const server = createServer(async (req, res) => {
    const url = new URL(req.url, 'http://x'); const rel = url.pathname === '/' ? '/index.html' : url.pathname
    try { const body = await readFile(join(root, normalize(rel))); res.writeHead(200, { 'content-type': TYPES[extname(rel)] ?? 'application/octet-stream' }); res.end(body) }
    catch { res.writeHead(404); res.end('not found') }
  }).listen(0, () => resolve({ server, base: `http://localhost:${server.address().port}` }))
})

const { server, base } = await serve()
const seen = []
const onPage = async page => {
  await page.route(u => u.href.startsWith(RELAY) || /open-meteo|statsapi|espn|raw\.githubusercontent/.test(u.hostname), route => {
    const u = new URL(route.request().url())
    if (u.href.startsWith(RELAY)) {
      const a = answer(u.pathname)
      seen.push(`${u.pathname} ${a ? a.status : 'aborted'}`)
      if (a) return route.fulfill({ status: a.status, contentType: 'application/json', headers: { 'access-control-allow-origin': '*' }, body: JSON.stringify(a.body) })
    }
    return route.abort()
  })
}
// the oracle's reads: the same mock, except that a drifted league is read with its notes removed
const fetchJson = async path => {
  const a = answer(path)
  if (!a) return { status: 0, body: null, error: 'not mocked' }
  return { status: a.status, body: a.status === 200 && path === driftRoute ? withoutNotes(a.body) : a.status === 200 ? a.body : null }
}

const result = await probe({ site: base, fetchJson, onPage, write: false, noExit: true })
server.close()
const standings = seen.filter(s => s.startsWith('/espn-standings/'))
console.log(`mock relay: ${seen.length} request(s) answered or aborted, ${standings.length} of them standings (${[...new Set(standings)].join('; ')})`)
const want = val('--expect')
if (want && result.verdict !== want) { console.error(`dry run: verdict ${result.verdict}, expected ${want}`); process.exit(1) }
console.log(`dry run done: verdict ${result.verdict}${want ? ` (expected ${want}: as expected)` : ''}`)
