// Runs the college football probe's BROWSER HALF (scripts/tonight-cfb-dossier-probe.mjs, the same code, not a copy) against the BUILT page (`public/`, after `npm run build`) with the relay mocked from the real
// captures, before it is run on the live site. What this settles: the selectors and the sequence (the Dossier opening from a card, the Stats tab on `?lens=pickem`, the card found by both team names, the four
// ratings rows read) work on the page this repo builds. What it does NOT settle: whether the LIVE relay still serves the day's board, whether the deployed page is this build, and anything the live ESPN feed does
// that the captures do not: only the runner can (`tonight-cfb-dossier-probe.yml`).
//
// The mocked relay answers `/context/date/2026-12-04` from test/fixtures/context-2026-12-04-cfb-subset.json (five real CFB games), an empty slate for any other day, the board
// (`/v2/games?sport=cfb&date=2026-12-04`) from the REAL capture outbox/captures/cfb-board-2026-12-04.json, and ESPN's CFB table from test/fixtures/standings-cfb-2026-12-04-subset.json. Every other request is
// aborted, as render-check does for what it does not mock. The PAGE and the probe's oracle read the board separately, so a flag can make the page see a wrong board while the oracle still sees the real one.
//
// Usage: node scripts/tonight-cfb-probe-dryrun.mjs [--expect PASS|NAMED|FAIL|NO-GAME] [--page-board real|swapped|elo-plus1|drop-last|none] [--break-stats swap|drop-card|tag|credit] [--oracle-down] [--derived-board fcs|not-sent]
//   --page-board M   what the PAGE is served for the board: the real one; every game's home and away values swapped; the last game's home Elo +1; the last game removed; the relay attaching none (`building`)
//   --break-stats M  a fault injected into the DOM of the Stats tab ONLY (the Dossier stays right): swap = the ELO row names the home side first; drop-card = Liberty's card removed; tag = the ELO row's
//                    publisher tag says ESPN; credit = the FPI row's title says another credit
//   --oracle-down    the probe's own reads of the board fail (the relay could not be read to compare)
import { readFileSync } from 'node:fs'
import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { dirname, extname, join, normalize } from 'node:path'
import { fileURLToPath } from 'node:url'
import { probe } from './tonight-cfb-dossier-probe.mjs'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const args = process.argv.slice(2)
const val = n => { const i = args.indexOf(n); return i >= 0 ? args[i + 1] : null }
const flag = n => args.includes(n)
const KNOWN = ['--expect', '--page-board', '--break-stats', '--oracle-down', '--derived-board']
for (const a of args.filter(x => x.startsWith('--'))) if (!KNOWN.includes(a)) { console.error(`unknown flag ${a}`); process.exit(2) }
const pageBoardMode = val('--page-board') ?? 'real'
const breakStats = val('--break-stats')
if (!['real', 'swapped', 'elo-plus1', 'drop-last', 'none'].includes(pageBoardMode)) { console.error(`unknown --page-board ${pageBoardMode}`); process.exit(2) }
if (breakStats && !['swap', 'drop-card', 'tag', 'credit'].includes(breakStats)) { console.error(`unknown --break-stats ${breakStats}`); process.exit(2) }

const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.woff2': 'font/woff2', '.txt': 'text/plain' }
const serve = () => new Promise(resolve => {
  const root = join(ROOT, 'public')
  const server = createServer(async (req, res) => {
    const url = new URL(req.url, 'http://x'); const rel = url.pathname === '/' ? '/index.html' : url.pathname
    try { const body = await readFile(join(root, normalize(rel))); res.writeHead(200, { 'content-type': TYPES[extname(rel)] ?? 'application/octet-stream' }); res.end(body) }
    catch { res.writeHead(404); res.end('not found') }
  }).listen(0, () => resolve({ server, base: `http://localhost:${server.address().port}` }))
})

const DAY = '2026-12-04'
const read = f => JSON.parse(readFileSync(join(ROOT, f), 'utf8'))
const ctx = read('test/fixtures/context-2026-12-04-cfb-subset.json')
const realBoard = read('outbox/captures/cfb-board-2026-12-04.json')
// --derived-board: a DERIVED copy of the real capture that BOTH the page and the oracle see, to exercise the two absences the real board never has (10 of 10 sides joined, every value sent):
//   fcs = Liberty v Jax State with no vendor team for Jax State; not-sent = the vendor sent Liberty no SP+ rating. The expected cells then read "not in the vendor's ratings" / "not sent".
const derivedMode = val('--derived-board')
if (derivedMode && !['fcs', 'not-sent'].includes(derivedMode)) { console.error(`unknown --derived-board ${derivedMode}`); process.exit(2) }
if (derivedMode === 'fcs') { realBoard.games[0].away.cfbd = null; realBoard.cfbd.joined -= 1 }
if (derivedMode === 'not-sent') realBoard.games[0].home.cfbd.spRating = null
const standings = read('test/fixtures/standings-cfb-2026-12-04-subset.json')
const EMPTY = { games: { regular: [], postseason: [] } }

const pageBoard = () => {
  const b = JSON.parse(JSON.stringify(realBoard))
  if (pageBoardMode === 'swapped') for (const g of b.games) [g.home.cfbd, g.away.cfbd] = [g.away.cfbd, g.home.cfbd]
  else if (pageBoardMode === 'elo-plus1') b.games[b.games.length - 1].home.cfbd.elo += 1
  else if (pageBoardMode === 'drop-last') b.games.pop()
  else if (pageBoardMode === 'none') { b.cfbd = { ok: false, why: 'building', season: 2026 }; for (const g of b.games) { g.home.cfbd = null; g.away.cfbd = null } }
  return b
}

/** What the mocked relay answers for a path, to `who` ('page' or 'oracle'): { status, body } or null (aborted). */
const answer = (path, who) => {
  const [p, q] = path.split('?'); const sp = new URLSearchParams(q ?? '')
  if (p.startsWith('/context/date/')) return { status: 200, body: p.slice('/context/date/'.length) === DAY ? ctx : EMPTY }
  if (p === '/v2/games' && sp.get('sport') === 'cfb' && sp.get('date') === DAY) return who === 'oracle' && flag('--oracle-down') ? { status: 500, body: { error: 'down' } } : { status: 200, body: who === 'page' ? pageBoard() : realBoard }
  if (p === '/espn-standings/football/college-football/standings') return { status: 200, body: standings }
  return null
}

// A fault in the Stats tab's DOM only, so a Stats-half check can be shown red while the Dossier half is right (Rule 90).
const injectFault = mode => {
  const apply = () => {
    const rows = label => [...document.querySelectorAll('#panel-stats .st-card .st-row')].filter(r => r.querySelector('.st-row__label')?.textContent === label)
    // Every fault is IDEMPOTENT: this runs from a MutationObserver on the same subtree, so a write that changes the DOM again each time would loop for ever (the first version of `swap` and `tag` did, and hung the page).
    if (mode === 'swap') for (const r of rows('ELO')) { if (r.hasAttribute('data-brk')) continue; const v = r.querySelector('.st-row__value'); const m = /^(.+): (.+) \| (.+): (.+)$/.exec(v.textContent); if (m) { r.setAttribute('data-brk', '1'); v.textContent = `${m[3]}: ${m[4]} | ${m[1]}: ${m[2]}` } }
    if (mode === 'tag') for (const r of rows('ELO')) { const s = r.querySelector('.st-row__source'); if (s && s.textContent !== 'ESPN') s.textContent = 'ESPN' }
    if (mode === 'credit') for (const r of rows('FPI')) { const s = r.querySelector('.st-row__source'); if (s) s.setAttribute('title', 'Data provided by another vendor.') }
    if (mode === 'drop-card') document.querySelectorAll('#panel-stats .st-card[data-matchup*="Liberty"]').forEach(c => c.remove())
  }
  new MutationObserver(apply).observe(document, { childList: true, subtree: true })
  document.addEventListener('DOMContentLoaded', apply)
  setInterval(apply, 300)
}

const { server, base } = await serve()
const seen = []
const onPage = async page => {
  if (breakStats) await page.addInitScript(injectFault, breakStats)
  await page.route(u => u.href.startsWith(RELAY) || /open-meteo|statsapi|espn|raw\.githubusercontent/.test(u.hostname), route => {
    const u = new URL(route.request().url())
    if (u.href.startsWith(RELAY)) {
      const a = answer(u.pathname + u.search, 'page')
      seen.push(`${u.pathname} ${a ? a.status : 'aborted'}`)
      if (a) return route.fulfill({ status: a.status, contentType: 'application/json', headers: { 'access-control-allow-origin': '*' }, body: JSON.stringify(a.body) })
    }
    return route.abort()
  })
}
const fetchJson = async path => { const a = answer(path, 'oracle'); return a ? { status: a.status, body: a.body } : { status: 0, body: null, error: 'not mocked' } }

const result = await probe({ site: base, relay: RELAY, fetchJson, onPage, today: DAY, lookback: 1, write: false, noExit: true })
server.close()
console.log(JSON.stringify({ flags: { pageBoardMode, breakStats, oracleDown: flag('--oracle-down') }, verdict: result.verdict, coverage: result.coverage, games: result.games.map(g => ({ why: g.why, game: `${g.home} v ${g.away}`, drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, ratings: g.ratings, stats: g.stats, dossierRows: g.read.rows, statsMatchup: g.statsRead.matchup, statsRows: g.statsRead.rows.map(r => [r.label, r.value, r.tag, r.title]), statsNotes: g.statsRead.notes, cardsOnPage: g.statsRead.cardsOnPage })) }, null, 1))
console.log(`mock relay requests answered or aborted: ${seen.length} (${[...new Set(seen)].slice(0, 12).join('; ')})`)
const want = val('--expect')
if (want && result.verdict !== want) { console.error(`dry run: verdict ${result.verdict}, expected ${want}`); process.exit(1) }
console.log(`dry run done: verdict ${result.verdict}${want ? ` (expected ${want}: as expected)` : ''}`)
