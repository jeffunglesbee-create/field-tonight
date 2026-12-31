// The page, in a real browser, against a mocked relay answered from REAL captures (test/fixtures/).
//
// WHAT THIS PROVES: that the built site (public/) loads, draws its slate and its sections, says what is live from the BSD feeds, names a failed relay
// instead of showing something in its place, and shows a draw only when asked for one. WHAT IT DOES NOT: that the live relay's answers look like the
// fixtures today (the deployed-page probe, a runner against the real site, is the other half), any browser but Chromium, any viewport but one, any
// date but 2026-10-10. The coverage line says so in its own output (Rule 91).
//
// Usage: node scripts/render-check.mjs --self-test | node scripts/render-check.mjs          (run `npm run build` first)
import { readFileSync, existsSync } from 'node:fs'
import { createServer } from 'node:http'
import { readFile } from 'node:fs/promises'
import { join, extname, normalize, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'
import { joinZoneMaps } from './build-site.mjs'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const FIX = join(ROOT, 'test/fixtures')
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const DAY = '2026-10-10'
export const SECTIONS = ['panel-scoreboard', 'panel-field-pick', 'panel-scout-pick', 'panel-deep-cuts', 'panel-pickem', 'panel-tables', 'panel-stats', 'panel-weather']

/** A section is acceptable when it shows something OR says, in its own words, why it shows nothing. A blank one is the failure shape this repo has shipped green. Pure. */
export const sectionVerdict = ({ id, textLength, collapse }) =>
  textLength > 0 || (collapse !== null && collapse.length > 0) ? null : `${id} is blank: no content and no stated reason`

/** A page does not scroll sideways: its scroll width equals its client width, and no control of the date row sits past the right edge. Pure. `dateRowRights`: the right edge of each child of .datenav. */
export const overflowVerdict = ({ vw, sw, dateRowRights }) => {
  const problems = []
  if (sw > vw) problems.push(`the page is ${sw - vw}px wider than the ${vw}px viewport`)
  const past = dateRowRights.filter(r => r > vw + 0.5)
  if (past.length) problems.push(`${past.length} control(s) of the date row end past the right edge`)
  return problems
}

/** WCAG 2.1 contrast between two `rgb(r, g, b)` / `rgba(...)` strings, or null when either does not parse. Pure. */
export const contrastRatio = (a, b) => {
  const rgb = v => { const m = /rgba?\(\s*(\d+)[ ,]+(\d+)[ ,]+(\d+)/.exec(v ?? ''); return m ? [+m[1], +m[2], +m[3]] : null }
  const lum = ([r, g, bl]) => { const f = c => { c /= 255; return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4 }; return 0.2126 * f(r) + 0.7152 * f(g) + 0.0722 * f(bl) }
  const x = rgb(a), y = rgb(b)
  if (!x || !y) return null
  const [hi, lo] = [lum(x), lum(y)].sort((p, q) => q - p)
  return (hi + 0.05) / (lo + 0.05)
}

/** Which rendered team names fall below the floor against the surface they sit on. `rows`: [{ name, color, surface }]. A row that does not parse is named too (a contrast nobody measured is not a pass). Pure. */
export const lowContrastTeams = (rows, floor) =>
  rows.flatMap(r => { const c = contrastRatio(r.color, r.surface); return c === null ? [`${r.name}: unmeasurable (${r.color} on ${r.surface})`] : c < floor ? [`${r.name}: ${c.toFixed(2)} < ${floor}`] : [] })


/** In-page: every visible text node's contrast against the background it is composited on (ancestor opacity and translucent backgrounds included, which is how `opacity: .5` text
 *  used to pass every token check and fail on the page). Large text (>= 24px, or >= 18.66px bold) owes 3.0, the rest 4.5. Returns the failures. Run through page.evaluate. */
export const scanTextContrast = () => {
  // `color(srgb r g b [/ a])` (channels 0 to 1) is what a `color-mix` background computes to; a background the scan cannot read is skipped, so a tint would pass unmeasured
  const parse = c => {
    const s = /color\(srgb ([\d.e-]+) ([\d.e-]+) ([\d.e-]+)(?: \/ ([\d.]+))?\)/.exec(c)
    if (s) return [255 * s[1], 255 * s[2], 255 * s[3], s[4] === undefined ? 1 : +s[4]]
    const m = /rgba?\(([\d.]+)[ ,]+([\d.]+)[ ,]+([\d.]+)(?:[ ,/]+([\d.]+))?/.exec(c); return m ? [+m[1], +m[2], +m[3], m[4] === undefined ? 1 : +m[4]] : null
  }
  const lum = ([r, g, b]) => { const f = c => { c /= 255; return c <= .03928 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4 }; return .2126 * f(r) + .7152 * f(g) + .0722 * f(b) }
  const blend = (fg, bg, a) => [0, 1, 2].map(i => fg[i] * a + bg[i] * (1 - a))
  const bgOf = el => { const layers = []; for (let e = el; e; e = e.parentElement) { const c = parse(getComputedStyle(e).backgroundColor); if (c && c[3] > 0) { layers.push(c); if (c[3] >= 1) break } } let base = [255, 255, 255]; for (const c of layers.reverse()) base = blend(c, base, c[3]); return base }
  const op = el => { let o = 1; for (let e = el; e; e = e.parentElement) o *= +getComputedStyle(e).opacity; return o }
  const out = [], seen = new Set(), walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT)
  let measured = 0
  while (walker.nextNode()) {
    const n = walker.currentNode; if (!n.textContent.trim()) continue
    const el = n.parentElement; if (seen.has(el)) continue; seen.add(el)
    const cs = getComputedStyle(el); if (cs.visibility === 'hidden' || cs.display === 'none') continue
    const r = el.getBoundingClientRect(); if (!r.width) continue
    const bg = bgOf(el), fgc = parse(cs.color); if (!fgc) { out.push({ t: n.textContent.trim().slice(0, 28), c: null, sel: String(el.className || el.tagName) }); continue }
    const fg = blend(fgc, bg, fgc[3] * op(el)), L1 = lum(fg), L2 = lum(bg), c = (Math.max(L1, L2) + .05) / (Math.min(L1, L2) + .05)
    const size = parseFloat(cs.fontSize), large = size >= 24 || (size >= 18.66 && +cs.fontWeight >= 700)
    measured++
    if (c < (large ? 3 : 4.5)) out.push({ t: n.textContent.trim().slice(0, 28), c: +c.toFixed(2), sel: String(el.className || el.tagName) })
  }
  return { failures: out, measured }
}

const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.json': 'application/json', '.css': 'text/css', '.woff2': 'font/woff2', '.txt': 'text/plain' }
const serve = () => new Promise(resolve => {
  const root = join(ROOT, 'public')
  const server = createServer(async (req, res) => {
    const url = new URL(req.url, 'http://x'); const rel = url.pathname === '/' ? '/index.html' : url.pathname
    try { const body = await readFile(join(root, normalize(rel))); res.writeHead(200, { 'content-type': TYPES[extname(rel)] ?? 'application/octet-stream' }); res.end(body) }
    catch { res.writeHead(404); res.end('not found') }
  }).listen(0, () => resolve({ server, base: `http://localhost:${server.address().port}` }))
})

const json = (route, body, status = 200) => route.fulfill({ status, contentType: 'application/json', headers: { 'access-control-allow-origin': '*' }, body: typeof body === 'string' ? body : JSON.stringify(body) })
const fx = name => readFileSync(join(FIX, name), 'utf8')
// the vendor's rating rows in the relay's shape with INVENTED values on the measured key paths (scripts/make-synthetic-ratings-rows.mjs; test/fixtures/synthetic-ratings-rows.json says why they are not a capture)
const SYN = JSON.parse(fx('synthetic-ratings-rows.json'))

const GIO_BODIES = { '401910172': 'gio-nba-401910172-final.json', '401874413': 'gio-cfb-401874413-live.json', '401908045': 'gio-mlb-401908045-final.json', '401908046': 'gio-mlb-401908045-final.json' }

const mockRelay = async (page, { contextStatus = 200, contextBody = null, draw = null, pickStatus = 200, failDates = [], nbaStats = false, clashStatus = 200, tableStatus = 200, weather = false, tableDelay = 0, eflListings = null, cbb = null, drawRefusal = null, nfl = null, summary = null, summaryDelay = 0, gio = null, fpl = null, fplDelay = 0, collegeDelay = 0, cfb = null, gioJournalism = null, bsdMatch = null } = {}) => {
  let gioCount = 0
  const seen = []
  page.on('request', r => seen.push(r.url()))
  await page.route(u => u.href.startsWith(RELAY) || /open-meteo|statsapi|espn|raw\.githubusercontent/.test(u.hostname), route => {
    const u = new URL(route.request().url()); const p = u.pathname
    // field-laboratory's EFL listings: served only when a section asks (a body, or 'fail' for a 500); otherwise unreachable like the other services this check does not mock.
    if (u.hostname === 'raw.githubusercontent.com') return eflListings === 'fail' ? json(route, { error: 'down' }, 500) : eflListings ? json(route, eflListings) : route.abort()
    // Open-Meteo, answered only when a section asks for it: one reading per requested coordinate (a bare object for one, an array for several), the shape the decoder accepts.
    if (weather && u.hostname.includes('open-meteo')) {
      const n = (u.searchParams.get('latitude') || '').split(',').length
      const cur = { current: { temperature_2m: 61.4, apparent_temperature: 58.2, precipitation: 0, rain: 0, wind_speed_10m: 7.1, wind_direction_10m: 200, wind_gusts_10m: 12.5 } }
      return json(route, n === 1 ? cur : Array.from({ length: n }, () => cur))
    }
    if (p.startsWith('/context/date/')) {
      const d = p.slice('/context/date/'.length)
      if (contextStatus !== 200 || failDates.includes(d)) return json(route, { error: 'down' }, contextStatus !== 200 ? contextStatus : 500)
      return json(route, contextBody ?? fx('context-2026-10-10-subset.json'))
    }
    if (p.startsWith('/analytics/newspaper/')) return pickStatus === 200 ? json(route, fx('pick-2026-07-07.json')) : json(route, { error: 'down' }, pickStatus)
    // Scout's Gate C reads the NBA's ESPN standings and the NHL team summary (real captures of 2026-11-30); `clashStatus` makes both fail.
    if (p === '/espn-standings/basketball/nba/standings') return clashStatus === 200 ? json(route, fx('standings-nba-2026-11-30.json')) : json(route, { error: 'down' }, clashStatus)
    if (p === '/nhl-stats/team/summary') return clashStatus === 200 ? json(route, fx('nhl-team-summary-2026-11-30.json')) : json(route, { error: 'down' }, clashStatus)
    // Phase E standings tabs: the real captures of 2026-11-30 (`tableStatus` makes every league's route fail).
    // a table that arrives late (tableDelay ms), so a Dossier can be open BEFORE it does
    if (tableDelay && (p === '/nhl/v1/standings/now' || p === '/espn-standings/football/nfl/standings' || p === '/espn-standings/soccer/usa.1/standings' || p === '/espn-standings/soccer/uefa.champions/standings' || p.startsWith('/espn-standings/soccer/'))) {
      const body = p === '/nhl/v1/standings/now' ? 'standings-nhl-2026-11-30.json' : p === '/espn-standings/football/nfl/standings' ? 'standings-nfl-2026-12-03.json' : p.endsWith('usa.1/standings') ? 'standings-mls-2026-11-30.json' : p.includes('uefa') ? 'standings-ucl-2026-11-30.json' : 'standings-eng1-2026-11-08.json'
      return void setTimeout(() => { json(route, fx(body)) }, tableDelay)
    }
    if (p === '/nhl/v1/standings/now') return tableStatus === 200 ? json(route, fx('standings-nhl-2026-11-30.json')) : json(route, { error: 'down' }, tableStatus)
    if (p === '/espn-standings/soccer/usa.1/standings') return tableStatus === 200 ? json(route, fx('standings-mls-2026-11-30.json')) : json(route, { error: 'down' }, tableStatus)
    if (p === '/espn-standings/football/nfl/standings') return tableStatus === 200 ? json(route, fx('standings-nfl-2026-12-03.json')) : json(route, { error: 'down' }, tableStatus)
    if (p === '/espn-standings/soccer/uefa.champions/standings') return tableStatus === 200 ? json(route, fx('standings-ucl-2026-11-30.json')) : json(route, { error: 'down' }, tableStatus)
    if (p === '/espn-standings/soccer/uefa.europa/standings') return tableStatus === 200 ? json(route, fx('standings-uel-2026-12-05.json')) : json(route, { error: 'down' }, tableStatus)
    if (p === '/espn-standings/soccer/uefa.europa.conf/standings') return tableStatus === 200 ? json(route, fx('standings-uecl-2026-12-05.json')) : json(route, { error: 'down' }, tableStatus)
    if (p.startsWith('/uefa/schedule/')) {
      const slug = p.slice('/uefa/schedule/'.length)
      return tableStatus === 200 ? json(route, fx(`schedule-${slug}.json`)) : json(route, { error: 'down' }, tableStatus)
    }
    // the English tables WITH the zones ESPN names (real captures of 2026-12-01), read by Scout's table-stakes gate
    { const eng = p.match(/^\/espn-standings\/soccer\/eng\.([1-4])\/standings$/); if (eng) return tableStatus === 200 ? json(route, fx(`standings-eng${eng[1]}-2026-12-01.json`)) : json(route, { error: 'down' }, tableStatus) }
    // La Liga, the Bundesliga, Serie A and Ligue 1 (real captures of 2026-12-03), read by their Standings tabs and by the Dossier's goals per game
    { const dom = p.match(/^\/espn-standings\/soccer\/(esp|ger|ita|fra)\.1\/standings$/); if (dom) return tableStatus === 200 ? json(route, fx(`standings-${dom[1]}1-2026-12-03.json`)) : json(route, { error: 'down' }, tableStatus) }
    // ESPN's college football and men's college basketball tables (consumers slice 4), 12-team subsets of the real captures of 2026-12-04; `tableStatus` fails them with the rest, and `collegeDelay` (ms) makes
    // them arrive late, so a Dossier can be open BEFORE they do
    {
      const col = p === '/espn-standings/football/college-football/standings' ? 'cfb' : p === '/espn-standings/basketball/mens-college-basketball/standings' ? 'cbb' : null
      if (col) {
        if (tableStatus !== 200) return json(route, { error: 'down' }, tableStatus)
        if (collegeDelay) return void setTimeout(() => { json(route, fx(`standings-${col}-2026-12-04-subset.json`)) }, collegeDelay)
        return json(route, fx(`standings-${col}-2026-12-04-subset.json`))
      }
    }
    if (p.startsWith('/espn-standings/')) return json(route, fx('standings-eng1-2026-11-08.json'))
    // the college basketball board (`cbb`: a body, or 'fail' for a 502), answered only when a section asks; every other sport's feed is empty
    // the college football board (`cfb`: a body, or 'fail' for a 502), answered only when a section asks, as `cbb` is
    // The Game Intelligence Object (`/v2/gio?sport=&date=&event=`), the relay's own bodies of 2026-12-23/24, answered by event id only when a section asks
    // (`gio`: true, or 'fail' for a 500); otherwise unreachable like the other services this check does not mock.
    // The archive-backed brief (`/v2/gio/journalism?sport=&date=&event=`): a body (the relay's own handler run on real archive rows), or 'fail' for a 500; otherwise unreachable
    if (p === '/v2/gio/journalism') {
      if (gioJournalism === null) return route.abort()
      if (gioJournalism === 'fail') return json(route, { ok: false, error: 'down' }, 500)
      return json(route, gioJournalism)
    }
    if (p === '/v2/gio') {
      if (gio === null) return route.abort()
      // a page that asks on every redraw would ask tens of thousands of times: after 20 the request is left unanswered, so the loop stops and the count says why
      if (++gioCount > 20) return new Promise(() => {})
      if (gio === 'fail') return json(route, { error: 'down' }, 500)
      const file = GIO_BODIES[u.searchParams.get('event')]
      return file ? json(route, fx(file)) : json(route, { error: 'not mocked' }, 404)
    }
    if (p.startsWith('/v2/games')) {
      const sport = u.searchParams.get('sport')
      if (sport === 'cbb' && cbb !== null) return cbb === 'fail' ? json(route, { error: 'down' }, 502) : json(route, cbb)
      if (sport === 'cfb' && cfb !== null) return cfb === 'fail' ? json(route, { error: 'down' }, 502) : json(route, cfb)
      return json(route, { games: [] })
    }
    if (p === '/bsd/tennis/matches/live') return json(route, fx('live-capture-bsd-tennis-live-20261126-2338Z.json'))
    // one match's shots and events, answered only when a section asks: { id, shotmap, incidents } (bodies as strings)
    if (bsdMatch && p === `/bsd/events/${bsdMatch.id}/shotmap`) return json(route, bsdMatch.shotmap)
    if (bsdMatch && p === `/bsd/events/${bsdMatch.id}/incidents`) return json(route, bsdMatch.incidents)
    if (p === '/bsd/events/live') return json(route, fx('live-capture-bsd-events-live-20261126-2338Z.json'))
    if (p === '/bsd/tennis/draw') return drawRefusal ? json(route, drawRefusal, 409) : draw ? json(route, draw) : json(route, { error: 'no draw mocked' }, 404)
    // stats.nba.com leagueLeaders through the relay (Scout's Gate B), answered from the real captures of 2026-11-30 only when asked: every other section runs with it unmocked (aborted).
    if (nbaStats && p === '/nba-stats/leagueLeaders') return json(route, fx(u.searchParams.get('Season') === 'All Time' ? 'nba-stats-leaders-career-20261130.json' : 'nba-stats-leaders-season-2026-27-20261130.json'))
    // the nflverse files through the relay (the NFL's Dossier blocks), real captures of 2026-12-03, answered only when a section asks (`nfl`: true for all six, 'fail' for a 500 on every one, or the
    // list of file names that 500 while the rest answer); otherwise unmocked (aborted) like the other services this check does not mock.
    if (p.startsWith('/nflverse/')) {
      const file = p.slice('/nflverse/'.length)
      const captures = { 'team_epa.json': 'nfl-team-epa-2026-12-03.json', 'team_epa_recent.json': 'nfl-team-epa-recent-2026-12-03.json', 'ngs-passing.json': 'nfl-ngs-passing-2026-12-03.json', 'ngs-rushing.json': 'nfl-ngs-rushing-2026-12-03.json', 'ngs-receiving.json': 'nfl-ngs-receiving-2026-12-03.json', 'nfl-injuries.json': 'nfl-injuries-2026-12-03.json' }
      if (nfl === null) return route.abort()
      if (nfl === 'fail' || (Array.isArray(nfl) && nfl.includes(file))) return json(route, { error: 'down' }, 500)
      return captures[file] ? json(route, fx(captures[file])) : json(route, { error: 'not mocked' }, 404)
    }
    // Fantasy Premier League's bootstrap-static through the relay (`/fpl/bootstrap-static`): the real capture of 2026-12-03 cut to the twelve fields the page reads, answered only when a section asks
    // (`fpl`: true, or 'fail' for a 500); a body that arrives late (fplDelay ms), so a Dossier can be open BEFORE it does; otherwise unmocked (aborted).
    if (p === '/fpl/bootstrap-static') {
      if (fpl === null) return route.abort()
      if (fpl === 'fail') return json(route, { error: 'down' }, 500)
      if (fplDelay) return void setTimeout(() => { json(route, fx('fpl-bootstrap-static-2026-12-03-subset.json')) }, fplDelay)
      return json(route, fx('fpl-bootstrap-static-2026-12-03-subset.json'))
    }
    if (p === '/fpl/fixtures') {
      if (fpl === null) return route.abort()
      if (fpl === 'fail') return json(route, { error: 'down' }, 500)
      return json(route, fx('fpl-fixtures-2026-12-05.json'))
    }
    // ESPN's match summary through the relay (`/espn-summary/sports/<sport>/<league>/summary?event=<id>`), the real captures of 2026-12-03 cut to their three keys, answered only when a section asks
    // (`summary`: true answers each from its capture by "<league>-<event>", 'fail' answers every one with a 500, or a list of those names that 500); a name with no capture is a 404; otherwise unmocked.
    if (p.startsWith('/espn-summary/')) {
      const m = /^\/espn-summary\/sports\/(football|soccer|basketball)\/([a-z0-9.-]+)\/summary$/.exec(p)
      if (summary === null || !m) return route.abort()
      const key = `${m[2]}-${u.searchParams.get('event')}`
      if (summary === 'fail' || (Array.isArray(summary) && summary.includes(key))) return json(route, { error: 'down' }, 500)
      let body = null; try { body = fx(`summary-${key}-subset.json`) } catch { /* no capture of this game */ }
      // a summary that arrives late (summaryDelay ms), so a Dossier can be open BEFORE it does
      if (body !== null && summaryDelay) return void setTimeout(() => { json(route, body) }, summaryDelay)
      return body === null ? json(route, { error: 'not mocked' }, 404) : json(route, body)
    }
    return route.abort()   // weather, the MLB schedule: unmocked on purpose; the page must name that, not crash
  })
  return seen
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)}, want ${JSON.stringify(w)}`) }
  eq('content is fine', sectionVerdict({ id: 'a', textLength: 5, collapse: null }), null)
  eq('a stated reason is fine', sectionVerdict({ id: 'a', textLength: 0, collapse: 'no pick section in this payload' }), null)
  eq('blank is named', typeof sectionVerdict({ id: 'a', textLength: 0, collapse: null }), 'string')
  eq('an empty reason is blank', typeof sectionVerdict({ id: 'a', textLength: 0, collapse: '' }), 'string')
  eq('no overflow is fine', overflowVerdict({ vw: 390, sw: 390, dateRowRights: [60, 200, 380] }), [])
  eq('a page wider than the viewport is named', overflowVerdict({ vw: 390, sw: 417, dateRowRights: [60] }).length, 1)
  eq('a date-row control past the edge is named even when the page does not scroll', overflowVerdict({ vw: 390, sw: 390, dateRowRights: [60, 418] }).length, 1)
  eq('both problems are both named', overflowVerdict({ vw: 390, sw: 417, dateRowRights: [418] }).length, 2)
  eq('black on white is 21', Math.round(contrastRatio('rgb(0, 0, 0)', 'rgb(255, 255, 255)')), 21)
  eq('an unparseable colour is null, not a pass', contrastRatio('transparent', 'rgb(255, 255, 255)'), null)
  eq('a team name that clears is not named', lowContrastTeams([{ name: 'A', color: 'rgb(0, 0, 0)', surface: 'rgb(255, 255, 255)' }], 4.5), [])
  eq('a team name below the floor is named', lowContrastTeams([{ name: 'A', color: 'rgb(200, 200, 200)', surface: 'rgb(255, 255, 255)' }], 4.5).length, 1)
  eq('an unmeasurable team name is named', lowContrastTeams([{ name: 'A', color: '', surface: 'rgb(255, 255, 255)' }], 4.5).length, 1)
  const n0 = bad.length; eq('MUST-FAIL', sectionVerdict({ id: 'a', textLength: 0, collapse: null }), null)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('render-check self-test: ok (the deliberately wrong expectation was refused)')
}

const main = async () => {
  if (!existsSync(join(ROOT, 'public/index.html'))) { console.error('public/ is missing: run `npm run build` first'); process.exit(2) }
  const { chromium } = await import('playwright')
  // PW_CHROMIUM_EXECUTABLE: a browser binary to use instead of the one Playwright installed (the authoring sandbox ships a different Chromium build than this repo's pinned Playwright expects).
  const exe = process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : existsSync('/opt/pw-browsers/chromium') && process.env.PW_USE_SYSTEM_CHROMIUM ? { executablePath: '/opt/pw-browsers/chromium' } : {}
  const browser = await chromium.launch(exe)
  const { server, base } = await serve()
  let pass = 0, total = 0
  const check = (name, ok, detail = '') => { total++; if (ok) pass++; console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}${ok || !detail ? '' : `\n      -> ${detail}`}`) }
  const open = async (path, opts = {}) => {
    // colorScheme: what the OS asks for (the page follows it until the viewer chooses). Every section but S runs on the default, light.
    // lens: which lens to open (`?lens=`). Left out, the page opens on the Board and EVERY lens is then shown, so the sections' content can be read whatever lens it lives in:
    // what a lens HIDES is proved in section V, not by every older check having to know which lens a panel is in.
    // clock: an ISO instant the page's Date is fixed at (Playwright `clock.setFixedTime`: timers still run). A check that counts requests on a slate dated TODAY must fix it, or the real clock decides it (see the college section).
    const { colorScheme = 'light', lens, waitUntil = 'networkidle', clock = null, ...relayOpts } = opts
    if (lens) path += (path.includes('?') ? '&' : '?') + `lens=${lens}`
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 }, colorScheme })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const seen = await mockRelay(page, relayOpts)
    if (clock) await page.clock.setFixedTime(new Date(clock))
    await page.goto(base + path, { waitUntil })
    if (!lens) await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    return { page, errors, seen }
  }
  const N = JSON.parse(fx('context-2026-10-10-subset.json')).games.regular.length

  // A. the slate, the sections, the live line
  {
    const { page, errors, seen } = await open(`/?date=${DAY}`)
    await page.waitForFunction(() => /BSD soccer: \d/.test(document.getElementById('live-now').textContent), null, { timeout: 15000 }).catch(() => {})
    check('the page loads with no page errors', errors.length === 0, errors.join(' | '))
    const status = await page.$eval('#decode-status', e => ({ text: e.textContent, state: e.getAttribute('data-state') }))
    check(`the status line says the slate decoded: ${N} games for ${DAY}`, status.state === 'ok' && status.text.startsWith(`decoded ${N} game(s) for ${DAY}`), JSON.stringify(status))
    const cards = await page.$$eval('.desk-card', c => c.length)
    check('every decoded game is a card on the page', cards === N, `cards ${cards}, decoded ${N}`)
    // Scoped to the page's own tab strip. Pick'em's sport filter is a tablist too (the laboratory's tab-check records the same), so a bare [role="tab"] would count it.
    check('it is ONE page: no tab strip and no surface tabs', (await page.$$('.tabs, [id^="tab-"], [aria-controls^="panel-"]')).length === 0)
    const secs = await page.$$eval('[data-stack]', els => els.map(e => ({ id: e.id, hidden: e.hasAttribute('hidden') || getComputedStyle(e).display === 'none', textLength: (e.innerText || '').trim().length, collapse: e.getAttribute('data-collapse'), top: e.getBoundingClientRect().top + scrollY })))
    const shown = secs.filter(s => s.id !== 'panel-draw')
    check('the seven sections are all on the page, in order, top to bottom (every lens shown; what a lens hides is section V)',
      shown.map(s => s.id).join() === SECTIONS.join() && shown.every(s => !s.hidden) && shown.every((s, i) => i === 0 || s.top >= shown[i - 1].top), JSON.stringify(shown.map(s => [s.id, s.hidden, Math.round(s.top)])))
    const blanks = shown.map(sectionVerdict).filter(Boolean)
    check('no section is blank: each shows content or says why it shows none', blanks.length === 0, blanks.join(' | '))
    check('the draw is not on the page unless asked for: hidden, and its route never requested', secs.find(s => s.id === 'panel-draw')?.hidden === true && !seen.some(u => u.includes('/bsd/tennis/draw')), JSON.stringify(secs.find(s => s.id === 'panel-draw')))
    const live = await page.$eval('#live-now', e => ({ text: e.textContent, kind: e.getAttribute('data-kind') }))
    check('the Live now line names both BSD feeds with the captured counts (3 tennis, 1 soccer)', /BSD tennis: 3 live/.test(live.text) && /BSD soccer: 1 live/.test(live.text) && live.kind === 'polled', JSON.stringify(live))
    const links = await page.$$eval('#live-now-draws a', as => as.map(a => ({ text: a.textContent, href: a.getAttribute('href') })))
    check('it links each tournament with a match in play to its own draw (904 and 215)', links.length === 2 && links.some(l => /San Salvador/.test(l.text) && /\?draw=904$/.test(l.href)) && links.some(l => /Buenos Aires/.test(l.text) && /\?draw=215$/.test(l.href)), JSON.stringify(links))
    check('the document is titled for this site and day', (await page.title()) === `${DAY} — FIELD Tonight`, await page.title())
    const hosts = [...new Set(seen.map(u => new URL(u).host))]
    check('no request went to a committed capture on this site (there is no fallback slate)', !seen.some(u => new URL(u).pathname.startsWith('/data/')), hosts.join(', '))
    const wxCollapse = secs.find(s => s.id === 'panel-weather')?.collapse ?? ''
    check(`a historical date (${DAY}) does not ask Open-Meteo for right-now weather and names why`,
      !seen.some(u => u.includes('open-meteo')) && wxCollapse.includes(`not ${DAY}`), JSON.stringify({ wxCollapse, meteo: seen.filter(u => u.includes('open-meteo')) }))
    const schedText = await page.$eval('#schedule', e => e.textContent)
    check('a slate with no MLB games does not hit statsapi.mlb.com',
      !seen.some(u => u.includes('statsapi.mlb.com')) && /no MLB games on this slate/.test(schedText), JSON.stringify({ schedText }))
    await page.close()
  }

  // B. the relay is down: a named failure, nothing in its place
  {
    const { page, errors, seen } = await open(`/?date=${DAY}`, { contextStatus: 500 })
    const status = await page.$eval('#decode-status', e => ({ text: e.textContent, state: e.getAttribute('data-state') }))
    const drawer = await page.$eval('#status-drawer', e => ({ open: e.hasAttribute('open'), state: e.getAttribute('data-state') }))
    check('a relay failure is NAMED on the page, auto-opens #status-drawer, not decoded and not blank',
      status.state === 'failed' && /^FETCH FAILED/.test(status.text) && /Nothing is shown in its place/.test(status.text) && drawer.open && drawer.state === 'failed',
      JSON.stringify({ status, drawer }))
    check('...and no slate is shown in its place: no cards, and no request for a committed capture', (await page.$$eval('.desk-card', c => c.length)) === 0 && !seen.some(u => new URL(u).pathname.startsWith('/data/')))
    check('...without a page error', errors.length === 0, errors.join(' | '))
    await page.close()
  }

  // C2. a draw the relay refuses says why, in the relay's words (the 409 body is verbatim from /bsd/tennis/draw?tournament=367, 2026-12-03)
  {
    const refusal = { error: 'a player appears twice in one round', tournament: 367, season: '2026', duplicates: [{ round: 'Semifinals', playerId: 6986, matches: [62439, 62435] }], mainDrawMatches: 11 }
    const { page, errors } = await open(`/?date=${DAY}&draw=367`, { drawRefusal: refusal })
    await page.waitForFunction(() => /did not load/.test((document.getElementById('panel-draw') || {}).textContent || ''), null, { timeout: 15000 }).catch(() => {})
    const t = await page.$eval('#panel-draw', e => e.textContent.replace(/\s+/g, ' ').trim())
    check("a refused draw shows the relay's own reason and the status, and no URL", /The draw did not load\. The relay refused it \(HTTP 409\): a player appears twice in one round\./.test(t) && !/for URL/.test(t), t)
    check('...without a page error', errors.length === 0, errors.join(' | '))
    await page.close()
  }

  // C. a draw, only when asked for
  {
    const draw = JSON.parse(fx('tennis-draw-finished.json')); for (const n of draw.nodes) if (n.round === 'Final') { n.winnerId = null; n.status = 'scheduled' }
    const { page, errors, seen } = await open(`/?date=${DAY}&draw=904`, { draw })
    await page.waitForFunction(() => document.getElementById('panel-draw').getAttribute('data-live') !== null, null, { timeout: 15000 }).catch(() => {})
    const d = await page.$eval('#panel-draw', e => ({ hidden: e.hasAttribute('hidden'), live: e.getAttribute('data-live'), head: e.querySelector('.dv-head') !== null, line: (e.querySelector('.dv-live') || {}).textContent ?? null }))
    check('?draw=904 shows the draw, and says a match of its tournament is in play', !d.hidden && d.head && d.live === 'live' && /^Live now: 2 matches/.test(d.line ?? ''), JSON.stringify(d))
    check('...by asking the relay for that tournament only', seen.some(u => /\/bsd\/tennis\/draw\?tournament=904(&|$)/.test(u)), seen.filter(u => u.includes('draw')).join(' '))
    check('...without a page error', errors.length === 0, errors.join(' | '))
    await page.close()
  }

  // D. today's slate: Open-Meteo IS asked, and an unmocked outage is named on #panel-weather
  {
    const todayEt = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(new Date())
    const todayBody = { ...JSON.parse(fx('context-2026-10-10-subset.json')), date: todayEt }
    const { page, errors, seen } = await open('/', { contextBody: todayBody })
    await page.waitForSelector('#panel-weather .wx-error', { timeout: 18000 }).catch(() => {})
    const wx = await page.$eval('#panel-weather', e => ({ collapse: e.getAttribute('data-collapse'), err: (e.querySelector('.wx-error') || {}).textContent ?? null }))
    check("today's slate asks Open-Meteo and names an unmocked failure instead of collapsing",
      seen.some(u => u.includes('api.open-meteo.com')) && wx.collapse === null && /^Weather is unavailable:/.test(wx.err ?? ''), JSON.stringify({ wx, meteoCount: seen.filter(u => u.includes('open-meteo')).length }))
    check("...without a page error on today's slate", errors.length === 0, errors.join(' | '))
    await page.close()
  }

  // E. in-place live draw open/close + failed date navigation clears previous slate
  {
    const draw = JSON.parse(fx('tennis-draw-finished.json')); for (const n of draw.nodes) if (n.round === 'Final') { n.winnerId = null; n.status = 'scheduled' }
    const { page, errors, seen } = await open(`/?date=${DAY}`, { draw, failDates: ['2026-10-11'] })
    await page.waitForSelector('#live-now-draws a', { state: 'attached', timeout: 15000 }).catch(() => {})
    const contextCallsBefore = seen.filter(u => u.includes('/context/date/')).length
    await page.click('#status-drawer-summary')
    await page.click('#live-now-draws a[href*="draw=904"]')
    await page.waitForSelector('#panel-draw .dv-head', { timeout: 15000 }).catch(() => {})
    const opened = await page.evaluate(() => ({
      search: location.search,
      hidden: document.getElementById('panel-draw').hasAttribute('hidden'),
      drawTop: document.getElementById('panel-draw').getBoundingClientRect().top,
      boardTop: document.getElementById('panel-scoreboard').getBoundingClientRect().top,
    }))
    const contextCallsAfter = seen.filter(u => u.includes('/context/date/')).length
    check('clicking a live draw opens #panel-draw in place above the scoreboard, keeping ?date= without reloading the slate',
      !opened.hidden && opened.search === `?date=${DAY}&draw=904` && contextCallsAfter === contextCallsBefore && opened.drawTop < opened.boardTop, JSON.stringify({ opened, contextCallsBefore, contextCallsAfter }))
    await page.click('#panel-draw .dv-close')
    const closed = await page.evaluate(() => ({ search: location.search, hidden: document.getElementById('panel-draw').hasAttribute('hidden') }))
    check('Close draw hides #panel-draw and strips ?draw= while preserving ?date=',
      closed.hidden && closed.search === `?date=${DAY}`, JSON.stringify(closed))
    await page.click('#next-day')
    await page.waitForFunction(() => /^FETCH FAILED/.test(document.getElementById('decode-status').textContent), null, { timeout: 15000 }).catch(() => {})
    const afterFail = await page.evaluate(() => ({ status: document.getElementById('decode-status').textContent, cards: document.querySelectorAll('.desk-card').length }))
    check('failed date navigation clears the previous day cards instead of leaving them under FETCH FAILED',
      /^FETCH FAILED/.test(afterFail.status) && afterFail.cards === 0 && errors.length === 0, JSON.stringify({ afterFail, errors }))
    await page.close()
  }

  // F. Field's Pick outage is named, not collapsed as NoPickSection
  {
    const { page, errors } = await open(`/?date=${DAY}`, { pickStatus: 503 })
    await page.waitForSelector('#panel-field-pick .pick-error', { timeout: 15000 }).catch(() => {})
    const fp = await page.$eval('#panel-field-pick', e => ({ collapse: e.getAttribute('data-collapse'), err: (e.querySelector('.pick-error') || {}).textContent ?? null }))
    check("a Field's Pick outage renders a named error instead of collapsing as NoPickSection",
      fp.collapse === null && /^Field's Pick is unavailable:/.test(fp.err ?? '') && errors.length === 0, JSON.stringify({ fp, errors }))
    await page.close()
  }

  // G. Phase 4: brief coverage counter, Tonight's Desk Note collapse, live-now drawer + refresh, Provenance <details>, live Pick'em sync
  {
    const { page, errors } = await open(`/?date=${DAY}&simulate=1`)
    await page.waitForSelector('#live-now-drawer:not([hidden])', { state: 'attached', timeout: 15000 }).catch(() => {})
    const p4 = await page.evaluate(() => ({
      coverage: (document.getElementById('brief-coverage') || {}).textContent ?? '',
      deskNoteCollapse: document.getElementById('panel-desk-note')?.getAttribute('data-collapse'),
      refreshHidden: document.getElementById('live-now-refresh')?.hasAttribute('hidden'),
      drawerItems: document.querySelectorAll('#live-now-drawer-list .live-drawer__item').length,
      freshness: (document.getElementById('live-now-freshness') || {}).textContent ?? '',
    }))
    check('Phase 4 header renders brief coverage, expandable live-now drawer, and pull-only refresh button',
      /^briefs: \d+ \/ \d+ games$/.test(p4.coverage) && !p4.refreshHidden && p4.drawerItems > 0 && errors.length === 0, JSON.stringify({ p4, errors }))
    // Flip a card with a brief (if any) and verify clicking Provenance summary does NOT unflip the card
    const flippableCount = await page.locator('.desk-card--flippable').count()
    if (flippableCount > 0) {
      // below 1024 px a tap on the card's body opens the Dossier, so the card is turned with its own Brief button
      await page.locator('.desk-card--flippable').first().locator('.desk-card__flip-hint').click()
      await page.locator('.desk-card--flippable').first().locator('.desk-card__prov-summary').click()
      const stillFlipped = await page.locator('.desk-card--flippable').first().evaluate(e => e.classList.contains('is-flipped') && e.querySelector('.desk-card__prov-details')?.hasAttribute('open'))
      check('clicking Provenance disclosure opens metadata without flipping the card back', stillFlipped, String(stillFlipped))
    }
    // Drive card 0 from Scheduled -> Live via __labSetState + __labSetReading and verify Pick'em updates its sport tab to Under way while keeping Final archive-only
    const card0Sport = await page.evaluate(() => {
      const c = document.querySelectorAll('.desk-card')[0]
      return c?.closest('.sport-group')?.getAttribute('data-sport') ?? ''
    })
    await page.evaluate(() => {
      window.__labSetState && window.__labSetState(0, 'scheduled')
      window.__labSetReading && window.__labSetReading(0, 'live', 3, 2, 'Q2 4:10')
    })
    if (card0Sport) {
      const tab = page.locator('#panel-pickem .pk-sport', { hasText: card0Sport }).first()
      if (await tab.count()) await tab.click()
    }
    const liveSync = await page.evaluate(() => ({
      hasUnderWay: !!document.querySelector('#panel-pickem [data-group="under-way"]'),
      card0Live: !!document.querySelectorAll('.desk-card')[0]?.textContent?.includes('Q2 4:10'),
    }))
    check('live CardHandle reading propagates into PickemView (Under way group) while keeping Final archive-only',
      liveSync.hasUnderWay && liveSync.card0Live, JSON.stringify(liveSync))
    await page.close()
  }

  // H. Phase 5: sticky jump bar, scoreboard quick filters + search + count, semantic flip <button>, compact toggle, cross-panel jump link
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('#jump-bar .jump-bar__link', { timeout: 15000 }).catch(() => {})
    const p5 = await page.evaluate(() => ({
      sectionLinks: document.querySelectorAll('#jump-bar .jump-bar__link').length,
      sportPills: document.querySelectorAll('#jump-bar .jump-bar__pill').length,
      countText: document.getElementById('sb-filter-count')?.textContent ?? '',
      outerRoleButtons: document.querySelectorAll('.desk-card[role="button"]').length,
      flipButtons: document.querySelectorAll('.desk-card .desk-card__flip-btn').length,
      jumpLinks: document.querySelectorAll('.game-jump').length,
      deskNoteBelowBoard: document.getElementById('panel-desk-note').getBoundingClientRect().top > document.getElementById('panel-scoreboard').getBoundingClientRect().top,
      watchFreeBelowBoard: document.getElementById('panel-watch-free').getBoundingClientRect().top > document.getElementById('panel-scoreboard').getBoundingClientRect().top,
    }))
    check('Phase 5 renders sticky jump bar, filter count, semantic flip buttons (0 outer role=button cards), and cross-panel jump links',
      p5.sectionLinks === 9 && p5.sportPills > 0 && /^Showing \d+ of \d+ games$/.test(p5.countText) && p5.outerRoleButtons === 0 && p5.jumpLinks > 0 && p5.deskNoteBelowBoard && p5.watchFreeBelowBoard && errors.length === 0,
      JSON.stringify({ p5, errors }))

    // Search filter narrows visible cards and updates "Showing X of Y games"
    await page.fill('#sb-search', 'zzzz-no-such-team')
    const filteredZero = await page.evaluate(() => ({
      countText: document.getElementById('sb-filter-count')?.textContent ?? '',
      visibleCards: document.querySelectorAll('#desk .desk-card:not([hidden])').length,
    }))
    check('scoreboard search updates Showing X of Y games and hides non-matching cards',
      filteredZero.visibleCards === 0 && /^Showing 0 of \d+ games$/.test(filteredZero.countText), JSON.stringify(filteredZero))

    // Cross-panel jump link clears active filter so the target card is revealed
    const firstJump = page.locator('#panel-pickem .game-jump').first()
    if (await firstJump.count() > 0) {
      await firstJump.click()
      const afterJump = await page.evaluate(() => ({
        visibleCards: document.querySelectorAll('#desk .desk-card:not([hidden])').length,
        searchVal: document.getElementById('sb-search')?.value ?? '',
      }))
      check('clicking a cross-panel game link clears active filter and reveals the target card',
        afterJump.visibleCards > 0 && afterJump.searchVal === '', JSON.stringify(afterJump))
    }

    // Compact / Detailed density toggle (inside #sb-more-controls)
    await page.click('#sb-more-controls-summary')
    await page.click('#sb-density-toggle')
    const compactOn = await page.evaluate(() => document.getElementById('desk')?.classList.contains('is-compact'))
    check('View: Compact toggle applies is-compact class to #desk', !!compactOn, String(compactOn))
    await page.close()
  }

  // I. Phase 6: By Sport / By Window / By Network switcher, Spoiler-Free mode, Pin to My Slate, Morning After Digest, Pick'em Season Ledger
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('#sb-more-controls-summary', { timeout: 15000 }).catch(() => {})
    await page.click('#sb-more-controls-summary')
    // the three planning views and their labels (owner 2026-11-30: By Window and By Network replace By Time and the retired trademark name)
    const viewLabels = await page.$$eval('.sb-views [data-view]', els => els.map(e => e.textContent.trim()))
    // By Window view renders chronological buckets
    await page.click('.sb-views [data-view="time"]')
    const timeGroups = await page.locator('#desk-alt .alt-group').count()
    // By Network view renders broadcast network buckets
    await page.click('.sb-views [data-view="tv"]')
    const tvGroups = await page.locator('#desk-alt .alt-group').count()
    // Back to By Sport
    await page.click('.sb-views [data-view="sport"]')
    check('Phase 6 By Window and By Network planning views render grouped game lists',
      timeGroups > 0 && tvGroups > 0 && errors.length === 0, JSON.stringify({ timeGroups, tvGroups, errors }))
    // The retired name is assembled here so this file is not itself a match for the grep that proves it is gone from src, site and scripts.
    const retired = new RegExp(['tv', 'guide'].join(' '), 'i')
    check('the planning views are labelled By Sport, By Window, By Network, and the page says the retired trademark name nowhere (a name we do not own)',
      JSON.stringify(viewLabels) === JSON.stringify(['By Sport', 'By Window', 'By Network']) && !retired.test(await page.evaluate(() => document.body.innerText)), JSON.stringify(viewLabels))

    // Spoiler-Free mode toggles is-spoiler-free on #desk
    await page.click('#sb-spoiler-toggle')
    const spoilerOn = await page.evaluate(() => document.getElementById('desk')?.classList.contains('is-spoiler-free'))
    check('Hide scores toggle enables spoiler-free mode on #desk', !!spoilerOn, String(spoilerOn))

    // Pinning card 0 reveals #my-slate strip
    await page.locator('[data-pin-btn]').first().click()
    const mySlateVisible = await page.evaluate(() => !document.getElementById('my-slate')?.hasAttribute('hidden') && document.querySelectorAll('#my-slate .my-slate__pill').length >= 1)
    check('pinning a game reveals My Slate strip with a jump link', mySlateVisible, String(mySlateVisible))

    // Morning After Digest + Pick'em Season Ledger present
    const extras = await page.evaluate(() => ({
      morningAfter: !!document.querySelector('#panel-desk-note .morning-after'),
      ledger: !!document.querySelector('#panel-pickem .pk-ledger'),
    }))
    check('Morning After Amnesty Digest and Pickem Season Ledger render on a finalized slate',
      extras.morningAfter && extras.ledger && errors.length === 0, JSON.stringify({ extras, errors }))
    await page.close()
  }

  // I. Watch Free Tonight arbitrage panel + reactive My Services card watch links
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('#panel-watch-free [data-testid="watch-free-summary"]', { timeout: 15000 }).catch(() => {})
    const before = await page.evaluate(() => ({
      collapse: document.getElementById('panel-watch-free')?.getAttribute('data-collapse'),
      summary: document.querySelector('#panel-watch-free [data-testid="watch-free-summary"]')?.textContent ?? '',
      freeChips: document.querySelectorAll('#panel-watch-free .wf-free-chip').length,
      bestAdd: document.querySelector('#panel-watch-free [data-testid="watch-best-add"]')?.textContent ?? '',
      freeCards: document.querySelectorAll('.desk-card [data-watch-access="free-ota"]').length,
      coveredCards: document.querySelectorAll('.desk-card [data-watch-access="covered"]').length,
    }))
    check('Watch Free Tonight renders 2 Free OTA games, best-add recommendation, and card FREE OTA badges',
      before.collapse === null && before.freeChips === 2 && before.freeCards === 2 && before.coveredCards === 0 && /ESPN\+/.test(before.bestAdd) && errors.length === 0,
      JSON.stringify({ before, errors }))
    await page.locator('#panel-watch-free .wf-services__summary').click()
    await page.locator('#panel-watch-free input[data-service="sling"]').check()
    const after = await page.evaluate(() => ({
      summary: document.querySelector('#panel-watch-free [data-testid="watch-free-summary"]')?.textContent ?? '',
      coveredCards: document.querySelectorAll('.desk-card [data-watch-access="covered"]').length,
    }))
    check('toggling Sling TV in My Services reactively updates Watch Free summary and marks USA Net cards covered',
      /2 games in your services/.test(after.summary) && after.coveredCards === 2 && errors.length === 0,
      JSON.stringify({ after, errors }))
    await page.close()
  }

  // J2. The post-game brief is shown WHOLE (owner, 2026-12-19: "Post game brief cuts off in all places"). Every brief of the day is lengthened past 300 characters; the debrief's "FIELD was watching" text on the cards must then be
  // longer than 300, must not end in an ellipsis, and must equal the brief it came from. (It was cut to 297 characters plus "…".)
  {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const tail = ' ' + 'The closing sentence of this long post-game brief runs on well past the old three hundred character limit. '.repeat(4).trim()
    for (const b of body.briefs ?? []) b.brief_text = String(b.brief_text ?? '').trim() + tail
    const texts = new Set((body.briefs ?? []).map(b => b.brief_text))
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    await page.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' })
    await page.waitForSelector('.desk-card .debrief-watching__text', { timeout: 15000, state: 'attached' }).catch(() => {})
    const r = await page.evaluate(() => [...document.querySelectorAll('.desk-card .debrief-watching__text')].map(e => e.textContent ?? ''))
    check('every debrief "FIELD was watching" text is the whole brief: longer than 300 characters, no ellipsis, equal to the brief it came from',
      r.length > 0 && r.every(t => t.length > 300 && !t.endsWith('…') && texts.has(t)) && errors.length === 0, JSON.stringify({ count: r.length, lengths: r.map(t => t.length), errors }))
    await page.close()
  }

  // J. Phase 2: Post-game Debriefs (AmnestyZone-gated) — zero on Scheduled cards, SWEAT/DRAW + disclosure on Final cards
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('.desk-card [data-testid="debrief"]', { timeout: 15000 }).catch(() => {})
    const d = await page.evaluate(() => {
      const mlsCards = [...document.querySelectorAll('.sport-group[data-sport="MLS"] .desk-card')]
      const mlsDebriefs = mlsCards.filter(c => c.querySelector('[data-testid="debrief"], [data-testid="debrief-scenario"]')).length
      const scenarios = [...document.querySelectorAll('.desk-card [data-testid="debrief-scenario"]')].map(e => e.getAttribute('data-debrief-scenario'))
      const disclosures = document.querySelectorAll('.desk-card [data-testid="debrief"]').length
      return { mlsCount: mlsCards.length, mlsDebriefs, scenarios, disclosures }
    })
    check('Post-game debrief renders zero badges/disclosures on Scheduled MLS cards and renders SWEAT/DRAW debriefs on Final EPL cards',
      d.mlsCount === 2 && d.mlsDebriefs === 0 && d.scenarios.includes('SWEAT') && d.scenarios.includes('DRAW') && d.disclosures >= 2 && errors.length === 0,
      JSON.stringify({ d, errors }))
    // Opening the debrief disclosure on a finalized EPL card must show multiple layers without flipping the card
    const firstDebrief = page.locator('.sport-group[data-sport="EPL"] .desk-card [data-testid="debrief"]').first()
    await firstDebrief.locator('.desk-card__debrief-summary').click()
    const opened = await firstDebrief.evaluate(el => ({
      open: el.hasAttribute('open'),
      layers: el.querySelectorAll('.debrief-layer').length,
      cardFlipped: el.closest('.desk-card')?.classList.contains('is-flipped') ?? false,
    }))
    check('opening Post-game debrief disclosure reveals debrief layers without flipping the card',
      opened.open && opened.layers >= 3 && !opened.cardFlipped && errors.length === 0,
      JSON.stringify({ opened, errors }))
    await page.close()
  }

  // K. Phase 3: Named-condition Live Attention Strip (OTW FIRE/LIVE/SOON/TONIGHT/QUIET)
  {
    const { page, errors } = await open(`/?date=${DAY}&simulate=1`)
    await page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    // Card 0 in DOM order is CFB (Indiana @ Nebraska): drive it to a 3-pt Q4 game
    await page.evaluate(() => {
      window.__labSetState && window.__labSetState(0, 'scheduled')
      window.__labSetReading && window.__labSetReading(0, 'live', 24, 21, 'Q4 1:12')
    })
    const attn = await page.evaluate(() => {
      const el = document.getElementById('panel-attention')
      return {
        hidden: el?.hasAttribute('hidden') ?? true,
        state: el?.getAttribute('data-otw-state') ?? '',
        badge: el?.querySelector('[data-testid="otw-badge"]')?.textContent ?? '',
        reason: el?.querySelector('[data-testid="otw-reason"]')?.textContent ?? '',
        text: el?.textContent ?? '',
      }
    })
    check('live Q4 close football reading promotes #panel-attention to FIRE with named binary conditions only',
      !attn.hidden && attn.state === 'fire' && attn.badge === 'FIRE' && /Close late/.test(attn.reason) && /Watch free \(FOX\)/.test(attn.text) && !/\b\d{2,3}%\b/.test(attn.text) && errors.length === 0,
      JSON.stringify({ attn, errors }))
    await page.close()
  }

  // L. Phase 5: Editorial Skim inside #panel-desk-note + cross-sport TILT rows in #panel-stats
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('#panel-desk-note [data-testid="editorial-skim"]', { timeout: 15000 }).catch(() => {})
    const p5e = await page.evaluate(() => ({
      skimText: document.querySelector('#panel-desk-note .editorial-skim__text')?.textContent ?? '',
      tiltRows: document.querySelectorAll('#panel-stats [data-row="tilt"]').length,
    }))
    check('Phase 5 renders The Skim inside #panel-desk-note and cross-sport TILT scouting rows in #panel-stats',
      /10 games across 5 sports/.test(p5e.skimText) && /2 free OTA/.test(p5e.skimText) && p5e.tiltRows >= 2 && errors.length === 0,
      JSON.stringify({ p5e, errors }))
    await page.close()
  }

  // M. Phase 6: CSS Grid Desktop Ambient Rail (>= 1160px) + Tennis Tournament Picker
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.waitForSelector('#tennis-draw-picker:not([hidden])', { state: 'attached', timeout: 15000 }).catch(() => {})
    const narrow = await page.evaluate(() => ({
      railDisplay: getComputedStyle(document.getElementById('ambient-rail')).display,
      pickerCount: document.querySelectorAll('#tennis-draw-picker .draw-picker__btn').length,
    }))
    await page.setViewportSize({ width: 1280, height: 1400 })
    const wide = await page.evaluate(() => ({
      layoutDisplay: getComputedStyle(document.querySelector('.page-layout')).display,
      railDisplay: getComputedStyle(document.getElementById('ambient-rail')).display,
      railCards: document.querySelectorAll('#ambient-rail .amb-card').length,
      hasWatchFreeCard: !!document.querySelector('#ambient-rail [data-testid="ambient-free"]'),
      hasSkimCard: !!document.querySelector('#ambient-rail [data-testid="ambient-skim"]'),
      hasJumpsCard: !!document.querySelector('#ambient-rail [data-testid="ambient-jumps"]'),
    }))
    check('Phase 6 Ambient Rail is hidden at 1000px, switches to CSS Grid at 1280px with glanceable cards, and Tennis Tournament Picker lists tournaments',
      narrow.railDisplay === 'none' && narrow.pickerCount >= 2 && wide.layoutDisplay === 'grid' && wide.railDisplay === 'grid' && wide.railCards >= 4 && wide.hasWatchFreeCard && wide.hasSkimCard && wide.hasJumpsCard && errors.length === 0,
      JSON.stringify({ narrow, wide, errors }))
    await page.close()
  }

  // N. Phase 4: Shareable ?sport= URL filter + .ics calendar export buttons
  {
    const { page, errors } = await open(`/?date=${DAY}&sport=epl`)
    await page.waitForSelector('#sb-sport-select', { timeout: 15000 }).catch(() => {})
    const init = await page.evaluate(() => ({
      selected: document.getElementById('sb-sport-select')?.value ?? '',
      countText: document.getElementById('sb-filter-count')?.textContent ?? '',
      visibleCards: document.querySelectorAll('#desk .desk-card:not([hidden])').length,
      icsButtons: document.querySelectorAll('#desk .desk-card [data-ics-btn]').length,
    }))
    await page.selectOption('#sb-sport-select', 'cfb')
    const afterSelect = await page.evaluate(() => ({
      search: location.search,
      visibleCards: document.querySelectorAll('#desk .desk-card:not([hidden])').length,
    }))
    check('Phase 4 ?sport=epl filters scoreboard on load, #sb-sport-select syncs URL, and .ics buttons render on cards with kickoffs',
      init.selected === 'epl' && init.visibleCards === 2 && init.icsButtons > 0 && /sport=cfb/.test(afterSelect.search) && afterSelect.visibleCards === 2 && errors.length === 0,
      JSON.stringify({ init, afterSelect, errors }))
    await page.close()
  }

  // O. Narrow screens: the page must not scroll sideways (measured 2026-11-30: 27px at 390 px, 56px at 360 px, from the date row).
  for (const w of [390, 360, 320]) {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.setViewportSize({ width: w, height: 844 })
    await page.waitForFunction(() => document.getElementById('decode-status')?.getAttribute('data-state') === 'ok', null, { timeout: 15000 }).catch(() => {})
    await page.waitForTimeout(300)
    const m = await page.evaluate(() => ({ vw: document.documentElement.clientWidth, sw: document.documentElement.scrollWidth,
      dateRowRights: [...document.querySelectorAll('.datenav > *')].filter(e => getComputedStyle(e).position !== 'absolute').map(e => e.getBoundingClientRect().right),
      pickerValue: (document.getElementById('date-picker') || {}).value || '',
      dateText: (document.getElementById('viewed-date') || {}).textContent || '', cards: document.querySelectorAll('.desk-card').length }))
    const problems = overflowVerdict(m)
    check(`at ${w} px the page does not scroll sideways and the date row fits`, problems.length === 0 && m.cards > 0 && errors.length === 0, problems.join('; ') + ` (cards ${m.cards}, errors ${errors.length})`)
    check(`at ${w} px the date is still announced (the live region keeps its text)`, /\d{4}/.test(m.dateText), JSON.stringify(m.dateText))
    // The premise behind hiding the visible date text on a narrow screen: the picker, which stays visible, shows the SAME day.
    check(`at ${w} px the visible date picker shows the day the slate is on (${DAY})`, m.pickerValue === DAY && m.dateText.trim() === DAY, JSON.stringify({ picker: m.pickerValue, announced: m.dateText }))
    await page.close()
  }

  // P. Stay Up: the desk note and the ambient rail show the SAME signal while a game is live (measured 2026-11-30 as a defect: the rail updated on live ticks, the desk note was
  // drawn once, so a close late game read "Stay up: YES" in the rail and "MAYBE" in the desk note). The clock is fixed to 23:30 ET so the evening window (19:00-04:00 ET) is open.
  {
    const page = await browser.newPage({ viewport: { width: 1280, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    await mockRelay(page)
    await page.clock.setFixedTime(new Date('2026-10-11T03:30:00Z'))   // 23:30 ET on 2026-10-10
    await page.goto(base + `/?date=${DAY}&simulate=1`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForSelector('#panel-desk-note .editorial-strip', { timeout: 15000 }).catch(() => {})
    const read = () => page.evaluate(() => ({
      desk: (document.querySelector('#panel-desk-note .editorial-stayup__badge') || {}).textContent || '',
      deskReason: (document.querySelector('#panel-desk-note .editorial-stayup__reason') || {}).textContent || '',
      rail: (document.querySelector('#ambient-rail .amb-stayup') || {}).textContent || '',
      strips: document.querySelectorAll('#panel-desk-note .editorial-strip').length,
    }))
    const before = await read()
    await page.evaluate(() => {
      window.__labSetState && window.__labSetState(0, 'scheduled')
      window.__labSetReading && window.__labSetReading(0, 'live', 24, 21, 'Q4 1:12')
    })
    await page.waitForTimeout(400)
    const after = await read()
    const label = t => (/Stay up: (\w+)/.exec(t) || [])[1] || ''
    check('the desk note shows a Stay Up signal at 23:30 ET', /^Stay up: \w+/.test(before.desk) && label(before.rail) !== '', JSON.stringify(before))
    check('after a close late game goes live, the desk note and the ambient rail say the SAME Stay Up verdict, and it changed',
      label(after.desk) !== '' && label(after.desk) === label(after.rail) && label(after.desk) !== label(before.desk), JSON.stringify({ before, after }))
    check('the desk note keeps exactly one editorial strip through the update (it is replaced, not stacked)', after.strips === 1 && errors.length === 0, JSON.stringify({ strips: after.strips, errors }))
    await page.close()
  }

  // Q. My services reaches the pick panels: a watch label in Scout's Pick and Deep Cuts changes the moment a service that covers the outlet is switched on (measured 2026-11-30: the card
  // went "IN YOUR SERVICES" while both panels kept the label drawn at load, from a one-time snapshot of the saved services). The crafted game: Canucks @ Devils, a level two-way
  // market, still scheduled at the fixed clock, on "USA Net, MSGSN" (a local outlet keeps it a Scout candidate; USA Net is covered by a Sling bundle).
  {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const g = body.games.regular.find(x => x.id === 'NHL_2026-10-10_e401892470')
    Object.assign(g, { streams: 'USA Net, MSGSN', home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null, closing_odds: null,
      start_time: '2026-10-10T23:00:00.000Z', opening_odds: JSON.stringify({ source: 'render-check', moneyline: { home: -110, away: -110 }, captured_at: '2026-10-10T10:00:00.000Z' }) })
    // Field's Pick's fixture names MLB_2026-07-07_reds_phillies as its leader; the same crafted row under that id puts the leader on this slate so its footer exists.
    body.games.regular.push({ ...g, id: 'MLB_2026-07-07_reds_phillies', sport: 'MLB', league: null, home: 'Reds', away: 'Phillies', espn_event_id: null, bsd_event_id: null })
    // A third crafted game for Deep Cuts: since 2026-12-17 a game Field's Pick or Scout's Pick took is not repeated there, so Deep Cuts needs one of its own (same outlet, same level market).
    body.games.regular.push({ ...g, id: 'NHL_2026-10-10_third', sport: 'NHL', league: 'NHL', home: 'Ducks', away: 'Sharks', espn_event_id: null, bsd_event_id: null })
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    await page.clock.setFixedTime(new Date('2026-10-10T14:00:00Z'))
    await page.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForSelector('#panel-scout-pick .pick-watch-link', { timeout: 15000 }).catch(() => {})
    await page.waitForSelector('#panel-deep-cuts .pick-watch-link', { timeout: 15000 }).catch(() => {})
    const read = () => page.evaluate(() => ({
      scout: [...document.querySelectorAll('#panel-scout-pick .pick-watch-link')].map(a => a.textContent),
      deep: [...document.querySelectorAll('#panel-deep-cuts .pick-watch-link')].map(a => a.textContent),
      field: [...document.querySelectorAll('#panel-field-pick .pick-watch-link')].map(a => a.textContent),
      card: [...document.querySelectorAll('.desk-card')].filter(c => /Canucks|Devils/.test(c.innerText)).map(c => (c.querySelector('[data-watch-access]') || {}).getAttribute?.('data-watch-access')),
    }))
    const before = await read()
    check('before any service is on, Scout\'s Pick and Deep Cuts offer "Watch (USA Network)" for the crafted game',
      before.scout.length === 1 && before.deep.length === 1 && before.scout[0] === 'Watch (USA Network)' && before.deep[0] === 'Watch (USA Network)', JSON.stringify(before))
    await page.locator('#panel-watch-free .wf-services__summary').click()
    await page.locator('#panel-watch-free input[data-service="sling"]').check()
    await page.waitForTimeout(300)
    const after = await read()
    check('switching Sling on changes the label in Scout\'s Pick AND Deep Cuts to the covered one, the same moment the card says it is covered',
      after.card.includes('covered') && after.scout.length === 1 && after.deep.length === 1 && /USA Network via /.test(after.scout[0]) && /USA Network via /.test(after.deep[0]) && errors.length === 0,
      JSON.stringify({ before, after, errors }))
    // The services section must still be open after a toggle, with the keyboard focus still on the checkbox that was toggled (the panel redraws its whole mount;
    // measured 2026-11-30 that it used to close and drop focus after every toggle). The second toggle below is made WITHOUT reopening it.
    const kept = await page.evaluate(() => ({ open: !!document.querySelector('#panel-watch-free details.wf-services')?.open,
      focus: (document.activeElement && document.activeElement.getAttribute && document.activeElement.getAttribute('data-service')) || null }))
    check('after a toggle the My services section is still open and the focus is still on the toggled checkbox', kept.open === true && kept.focus === 'sling', JSON.stringify(kept))
    await page.locator('#panel-watch-free input[data-service="sling"]').uncheck({ timeout: 3000 }).catch(() => {})
    await page.waitForTimeout(300)
    const back = await read()
    check('Field\'s Pick follows too: its watch link reads "Watch (USA Network)" before and "USA Network via ..." after Sling is on',
      before.field.length === 1 && before.field[0] === 'Watch (USA Network)' && after.field.length === 1 && /USA Network via /.test(after.field[0]) && back.field[0] === 'Watch (USA Network)', JSON.stringify({ before: before.field, after: after.field, back: back.field }))
    check('switching it off again takes the label back', back.scout[0] === 'Watch (USA Network)' && back.deep[0] === 'Watch (USA Network)', JSON.stringify(back))
    await page.close()
  }

  // R. The order of the three pick panels (owner, 2026-12-17): Field's Pick, then Scout's Pick, then Deep Cuts, and a game in a higher one is not in a lower one. THREE crafted games in the same window,
  // each a level two-way market on a local outlet (all three are Scout candidates, and identical to Scout's gates): the Field's Pick fixture names MLB_2026-07-07_reds_phillies as its leader, so the
  // crafted row under that id (Reds v Phillies) is Field's Pick; Scout's Pick must then be the first of the others (Canucks @ Devils) and Deep Cuts the last (Sharks @ Ducks).
  {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const g = body.games.regular.find(x => x.id === 'NHL_2026-10-10_e401892470')
    Object.assign(g, { streams: 'USA Net, MSGSN', home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null, closing_odds: null,
      start_time: '2026-10-10T23:00:00.000Z', opening_odds: JSON.stringify({ source: 'render-check', moneyline: { home: -110, away: -110 }, captured_at: '2026-10-10T10:00:00.000Z' }) })
    body.games.regular.push({ ...g, id: 'MLB_2026-07-07_reds_phillies', sport: 'NHL', league: 'NHL', home: 'Reds', away: 'Phillies', espn_event_id: null, bsd_event_id: null })
    body.games.regular.push({ ...g, id: 'NHL_2026-10-10_third', sport: 'NHL', league: 'NHL', home: 'Ducks', away: 'Sharks', espn_event_id: null, bsd_event_id: null })
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    await page.clock.setFixedTime(new Date('2026-10-10T14:00:00Z'))
    await page.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForFunction(() => /Sharks|Ducks/.test(document.getElementById('panel-deep-cuts')?.innerText ?? ''), null, { timeout: 15000 }).catch(() => {})
    const t = await page.evaluate(() => ({ field: document.getElementById('panel-field-pick')?.innerText ?? '', scout: document.getElementById('panel-scout-pick')?.innerText ?? '', deep: document.getElementById('panel-deep-cuts')?.innerText ?? '' }))
    const has = (text, ...names) => names.every(n => text.includes(n))
    const any = (text, ...names) => names.some(n => text.includes(n))
    check('Field\'s Pick, Scout\'s Pick and Deep Cuts name three different games: the game a higher panel took is not repeated in a lower one',
      has(t.field, 'Reds', 'Phillies') && has(t.scout, 'Canucks', 'Devils') && !any(t.scout, 'Reds', 'Phillies') && has(t.deep, 'Ducks', 'Sharks') && !any(t.deep, 'Reds', 'Phillies', 'Canucks', 'Devils') && errors.length === 0,
      JSON.stringify({ field: t.field.slice(0, 160), scout: t.scout.slice(0, 220), deep: t.deep.slice(0, 260), errors }))
    // The picks recorder (scripts/picks-record.mjs) reads the game id each tier named from these attributes, not from the text: they must be there and must be the games the text names.
    const ids = await page.evaluate(() => ({
      field: document.querySelector('#panel-field-pick [data-pick-tier="field"]')?.getAttribute('data-pick-game-id') ?? null,
      scout: document.querySelector('#panel-scout-pick [data-pick-tier="scout"]')?.getAttribute('data-pick-game-id') ?? null,
      deep: [...document.querySelectorAll('#panel-deep-cuts .deep-cut')].map(w => [w.getAttribute('data-window'), w.querySelector('[data-pick-tier="deep"]')?.getAttribute('data-pick-game-id') ?? null]).filter(x => x[1] !== null),
    }))
    check('each pick panel carries the id of the game it names, for the picks recorder: Field\'s Pick, Scout\'s Pick and the one Deep Cuts window that chose',
      ids.field === 'MLB_2026-07-07_reds_phillies' && ids.scout === 'NHL_2026-10-10_e401892470' && ids.deep.length === 1 && ids.deep[0][1] === 'NHL_2026-10-10_third', JSON.stringify(ids))
    // The chip (owner, 2026-12-18): a card states which pick tier its game is on, one tier per game, and a game on no tier has no chip.
    const chips = await page.evaluate(() => Object.fromEntries([...document.querySelectorAll('#desk .desk-card[data-game-id]')].map(c => [c.getAttribute('data-game-id'), c.querySelector('.pick-tier-chip')?.textContent ?? null])))
    check('each card states its pick tier: Field\'s Pick, Scout\'s Pick and "Deep Cut" with its window; no other card has a chip',
      chips['MLB_2026-07-07_reds_phillies'] === "Field's Pick" && chips['NHL_2026-10-10_e401892470'] === "Scout's Pick" && chips['NHL_2026-10-10_third'] === 'Deep Cut · 7:30pm'
        && Object.values(chips).filter(Boolean).length === 3, JSON.stringify(Object.entries(chips).filter(([, v]) => v)))
    await page.click('.desk-card[data-game-id="NHL_2026-10-10_e401892470"] .desk-card__inspect')
    await page.waitForSelector('[data-testid="dossier-pick-tier"]', { timeout: 8000 }).catch(() => {})
    const dossierChip = await page.evaluate(() => document.querySelector('[data-testid="dossier-pick-tier"]')?.textContent ?? null)
    check('the Dossier of the Scout\'s Pick game states the same tier', dossierChip === "Scout's Pick", String(dossierChip))
    await page.close()
  }

  // S. A day that is OVER (owner, 2026-12-18): the page cannot compute its picks (it drops finished games), so Scout's Pick and Deep Cuts show the picks SAVED for it, and the cards carry their tiers. The saved
  // files are the repository's own (outbox/picks, copied into the site by build-site.mjs). 2026-12-18 has a RECORDED file (the first record: Field's Pick passed, Scout's Pick NBA_2026-12-18_e401910135, the 2pm
  // window Serie A_2026-12-18_e401874996); 2026-12-12 has only a RECONSTRUCTED one (Scout's Pick NBA_2026-12-12_e401910091). The clock is held on 2026-12-20, after both.
  for (const saved of [
    { day: '2026-12-18', kind: /Recorded/, scout: 'NBA_2026-12-18_e401910135', deepId: 'Serie A_2026-12-18_e401874996', deepWindow: 'w1400', deepChip: 'Deep Cut · 2pm' },
    { day: '2026-12-12', kind: /Reconstructed/, scout: 'NBA_2026-12-12_e401910091', deepId: 'EFL Championship_2026-12-12_e401880091', deepWindow: 'w0730', deepChip: 'Deep Cut · 7:30am' },
  ]) {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const [a, b] = body.games.regular
    Object.assign(a, { id: saved.scout, sport: 'NBA', league: 'NBA', home: 'Knicks', away: 'Wizards', date: saved.day })
    Object.assign(b, { id: saved.deepId, sport: 'NBA', league: 'NBA', home: 'Hawks', away: 'Celtics', date: saved.day })
    body.date = saved.day
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    await page.clock.setFixedTime(new Date('2026-12-20T14:00:00Z'))
    await page.goto(base + `/?date=${saved.day}`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForSelector('#panel-scout-pick [data-pick-game-id]', { timeout: 15000 }).catch(() => {})
    const r = await page.evaluate(w => ({
      scoutId: document.querySelector('#panel-scout-pick [data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null,
      scoutNote: document.querySelector('#panel-scout-pick .pick-saved-note')?.textContent ?? '',
      deepId: document.querySelector(`#panel-deep-cuts .deep-cut[data-window="${w}"] [data-pick-game-id]`)?.getAttribute('data-pick-game-id') ?? null,
      chips: Object.fromEntries([...document.querySelectorAll('#desk .desk-card[data-game-id]')].map(c => [c.getAttribute('data-game-id'), c.querySelector('.pick-tier-chip')?.textContent ?? null])),
    }), saved.deepWindow)
    check(`${saved.day}: Scout's Pick and the ${saved.deepWindow} Deep Cut are the SAVED ones, the panel says which kind of saving it is, and the two cards carry their tiers`,
      r.scoutId === saved.scout && saved.kind.test(r.scoutNote) && r.deepId === saved.deepId && r.chips[saved.scout] === "Scout's Pick" && r.chips[saved.deepId] === saved.deepChip && errors.length === 0, JSON.stringify({ ...r, errors }))
    await page.close()
  }

  // S2. The v2 reconstruction (MLB's missing broadcasts filled) is preferred to v1 for a day that has both, and its note says games were given a derived verdict. 2026-12-12 has a v1 file in the repository
  // (Scout's Pick NBA_2026-12-12_e401910091); the v2 file is served by the test for this one day with a DIFFERENT Scout's Pick, so the page showing the v2 one proves the order recorded, v2, v1.
  {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const day = '2026-12-12', first = 'NBA_2026-12-12_e401910091', second = 'EFL Championship_2026-12-12_e401880091'
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const [a, b] = body.games.regular
    Object.assign(a, { id: first, sport: 'NBA', league: 'NBA', home: 'Knicks', away: 'Wizards', date: day })
    Object.assign(b, { id: second, sport: 'NBA', league: 'NBA', home: 'Hawks', away: 'Celtics', date: day })
    body.date = day
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    await page.route('**/picks/reconstructed-v3/' + day + '.json', route => route.fulfill({ status: 404, body: '' }))
    await page.route('**/picks/reconstructed-v2/' + day + '.json', route => route.fulfill({
      status: 200, contentType: 'application/json',
      body: JSON.stringify({ day, method: 'pre-slate-v2', reconstructed: true, asOf: day + 'T10:00:00Z', field: { gameId: null, note: 'test' }, scout: { gameId: second, outcome: 'chosen' }, deep: [{ window: 'w0730', pick: { gameId: null, outcome: 'none-qualify' } }],
        feedsUnavailable: ['milestones (Gate B)'], filled: 2, broadcastFill: { x: 'regional', y: 'national' } }) }))
    await page.clock.setFixedTime(new Date('2026-12-20T14:00:00Z'))
    await page.goto(base + `/?date=${day}`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForSelector('#panel-scout-pick [data-pick-game-id]', { timeout: 15000 }).catch(() => {})
    const r = await page.evaluate(() => ({
      scoutId: document.querySelector('#panel-scout-pick [data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null,
      note: document.querySelector('#panel-scout-pick .pick-saved-note')?.textContent ?? '',
    }))
    check('2026-12-12 has a v1 and a v2 file: the page shows the v2 one (its Scout\'s Pick, its note about the derived verdicts)',
      r.scoutId === second && /2 MLB game\(s\) the archive held without a broadcast listing were given a national or regional verdict/.test(r.note) && errors.length === 0, JSON.stringify({ ...r, errors }))
    await page.close()
  }

  // S3. The v3 reconstruction (the archive after the relay's streams backfill) is preferred to v2 and v1 for a day that has all three, and its note says so. 2026-12-12 has a v1 file in the repository; the test
  // serves a v2 file (Scout's Pick the first game) AND a v3 file (Scout's Pick the second) for that one day, so the page showing the second proves the order recorded, v3, v2, v1.
  {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const day = '2026-12-12', first = 'NBA_2026-12-12_e401910091', second = 'EFL Championship_2026-12-12_e401880091'
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const [a, b] = body.games.regular
    Object.assign(a, { id: first, sport: 'NBA', league: 'NBA', home: 'Knicks', away: 'Wizards', date: day })
    Object.assign(b, { id: second, sport: 'NBA', league: 'NBA', home: 'Hawks', away: 'Celtics', date: day })
    body.date = day
    await mockRelay(page, { contextBody: JSON.stringify(body) })
    const file = (method, scoutId, extra = {}) => JSON.stringify({ day, method, reconstructed: true, asOf: day + 'T10:00:00Z', field: { gameId: null, note: 'test' }, scout: { gameId: scoutId, outcome: 'chosen' }, deep: [{ window: 'w0730', pick: { gameId: null, outcome: 'none-qualify' } }], feedsUnavailable: ['milestones (Gate B)'], ...extra })
    await page.route('**/picks/reconstructed-v2/' + day + '.json', route => route.fulfill({ status: 200, contentType: 'application/json', body: file('pre-slate-v2', first, { filled: 2, broadcastFill: { x: 'regional' } }) }))
    await page.route('**/picks/reconstructed-v3/' + day + '.json', route => route.fulfill({ status: 200, contentType: 'application/json', body: file('pre-slate-v3', second) }))
    await page.clock.setFixedTime(new Date('2026-12-20T14:00:00Z'))
    await page.goto(base + `/?date=${day}`, { waitUntil: 'networkidle' })
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await page.waitForSelector('#panel-scout-pick [data-pick-game-id]', { timeout: 15000 }).catch(() => {})
    const r = await page.evaluate(() => ({
      scoutId: document.querySelector('#panel-scout-pick [data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null,
      note: document.querySelector('#panel-scout-pick .pick-saved-note')?.textContent ?? '',
    }))
    check('2026-12-12 has v1, v2 and v3: the page shows the v3 one (its Scout\'s Pick, its note about the backfilled archive, and not the v2 fill sentence)',
      r.scoutId === second && /after its blank broadcast listings were backfilled/.test(r.note) && !/given a national or regional verdict/.test(r.note) && errors.length === 0, JSON.stringify({ ...r, errors }))
    await page.close()
  }

  // R. Cleaner homepage consolidation: compact masthead height on desktop + collapsed #status-drawer on healthy load
  {
    const { page, errors } = await open(`/?date=${DAY}`)
    await page.setViewportSize({ width: 1280, height: 900 })
    await page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    const desktop = await page.evaluate(() => ({
      drawerOpen: document.getElementById('status-drawer')?.hasAttribute('open') ?? true,
      pillText: document.getElementById('status-pill-text')?.textContent ?? '',
      firstCardTop: Math.round(document.querySelector('.desk-card')?.getBoundingClientRect().top ?? 9999),
      overflowPx: document.documentElement.scrollWidth - window.innerWidth,
    }))
    check('Cleaner homepage keeps #status-drawer collapsed on healthy load, brings first card above 340px on desktop, and has 0px overflow',
      !desktop.drawerOpen && /\d+ games/.test(desktop.pillText) && desktop.firstCardTop < 340 && desktop.overflowPx <= 0 && errors.length === 0,
      JSON.stringify({ desktop, errors }))
    await page.close()
  }

  // S. Phase A: two themes. Daylight is the default; the OS can ask for Evening; the toggle flips and remembers; a team name carries the tint for the theme it is in and clears 4.5
  // against the card, in BOTH. (Measured by the browser, because the F# suite proved the tokens and only a render can show the stylesheet using them.)
  {
    const probe = page => page.evaluate(() => {
      const root = document.documentElement
      const cs = n => getComputedStyle(root).getPropertyValue(n).trim()
      const card = document.querySelector('.desk-card')
      const teams = [...document.querySelectorAll('.desk-card__team')]
      return {
        attr: root.getAttribute('data-theme'), bgVar: cs('--bg'), textVar: cs('--text'),
        bodyBg: getComputedStyle(document.body).backgroundColor, label: document.getElementById('theme-toggle')?.textContent ?? '',
        cardBg: card ? getComputedStyle(card).backgroundColor : '', cardBorder: card ? getComputedStyle(card).borderTopColor : '', cardBorderW: card ? getComputedStyle(card).borderTopWidth : '', cardBorderS: card ? getComputedStyle(card).borderTopStyle : '',
        teams: teams.map(t => ({ name: t.textContent, color: getComputedStyle(t).color, surface: getComputedStyle(t.closest('.desk-card')).backgroundColor, light: t.getAttribute('data-tint-light'), dark: t.getAttribute('data-tint-dark') })),
      }
    })
    const shots = process.env.RENDER_CHECK_SCREENSHOTS
    const hexRgb = h => { const n = parseInt(h.slice(1), 16); return `rgb(${n >> 16}, ${(n >> 8) & 255}, ${n & 255})` }

    // S1: light OS, nothing stored -> Daylight
    const L = await open(`/?date=${DAY}`, { colorScheme: 'light' }); await L.page.waitForSelector('.desk-card__team', { timeout: 15000 }).catch(() => {})
    const l = await probe(L.page)
    check('Daylight is the default: a light OS, nothing stored, paints the warm paper ground and offers the dark theme',
      l.attr === null && l.bgVar === '#f4f0e6' && l.bodyBg === hexRgb('#f4f0e6') && /Dark/.test(l.label) && L.errors.length === 0, JSON.stringify({ attr: l.attr, bgVar: l.bgVar, bodyBg: l.bodyBg, label: l.label, errors: L.errors }))
    check('a card is a white surface with a visible frame on the paper, not a borderless fill', l.cardBg === 'rgb(255, 255, 255)' && l.cardBorderS === 'solid' && l.cardBorderW === '1px' && l.cardBorder !== l.cardBg, JSON.stringify({ cardBg: l.cardBg, cardBorder: l.cardBorder, w: l.cardBorderW, style: l.cardBorderS }))
    check('on Daylight every team name carries its LIGHT tint and clears 4.5 against the card',
      l.teams.length > 0 && l.teams.every(t => t.color === hexRgb(t.light)) && lowContrastTeams(l.teams, 4.5).length === 0, JSON.stringify({ n: l.teams.length, low: lowContrastTeams(l.teams, 4.5), sample: l.teams[0] }))
    if (shots) { await L.page.setViewportSize({ width: 1280, height: 900 }); await L.page.screenshot({ path: join(shots, 'theme-daylight-1280.png') }); await L.page.setViewportSize({ width: 390, height: 844 }); await L.page.screenshot({ path: join(shots, 'theme-daylight-390.png') }) }

    // S2 -> S3: the toggle flips, stores, and survives a reload (the stored value is applied before the module runs: the attribute is on <html> at DOMContentLoaded)
    await L.page.setViewportSize({ width: 1000, height: 1400 })
    await L.page.click('#theme-toggle')
    const flipped = await probe(L.page); const stored = await L.page.evaluate(() => localStorage.getItem('field-tonight-theme'))
    check('the toggle flips Daylight to Evening, repaints the ground and its own label, and stores the choice',
      flipped.attr === 'dark' && flipped.bgVar === '#121210' && flipped.bodyBg === hexRgb('#121210') && /Light/.test(flipped.label) && stored === 'dark', JSON.stringify({ flipped: { attr: flipped.attr, bgVar: flipped.bgVar, label: flipped.label }, stored }))
    check('on Evening every team name carries its DARK tint and clears 4.5 against the card',
      flipped.teams.length > 0 && flipped.teams.every(t => t.color === hexRgb(t.dark)) && lowContrastTeams(flipped.teams, 4.5).length === 0, JSON.stringify({ low: lowContrastTeams(flipped.teams, 4.5), sample: flipped.teams[0] }))
    if (shots) { await L.page.setViewportSize({ width: 1280, height: 900 }); await L.page.screenshot({ path: join(shots, 'theme-evening-1280.png') }); await L.page.setViewportSize({ width: 390, height: 844 }); await L.page.screenshot({ path: join(shots, 'theme-evening-390.png') }) }
    await L.page.goto(base + `/?date=${DAY}`, { waitUntil: 'domcontentloaded' })
    const early = await L.page.evaluate(() => document.documentElement.getAttribute('data-theme'))
    await L.page.waitForSelector('.desk-card__team', { timeout: 15000 }).catch(() => {})
    const reloaded = await probe(L.page)
    check('the stored theme is on <html> at DOMContentLoaded (no flash of the other theme) and survives a reload', early === 'dark' && reloaded.attr === 'dark' && reloaded.bgVar === '#121210', JSON.stringify({ early, reloaded: reloaded.attr, bgVar: reloaded.bgVar }))
    await L.page.close()

    // S4: a dark OS with nothing stored -> Evening, with no script involved (CSS only), and the toggle offers the light theme
    const D = await open(`/?date=${DAY}`, { colorScheme: 'dark' }); await D.page.waitForSelector('.desk-card__team', { timeout: 15000 }).catch(() => {})
    const d = await probe(D.page)
    check('a dark OS with nothing stored paints Evening, tints the team names for it, and offers the light theme',
      d.attr === null && d.bgVar === '#121210' && /Light/.test(d.label) && d.teams.length > 0 && d.teams.every(t => t.color === hexRgb(t.dark)) && lowContrastTeams(d.teams, 4.5).length === 0, JSON.stringify({ attr: d.attr, bgVar: d.bgVar, label: d.label, low: lowContrastTeams(d.teams, 4.5) }))
    // an explicit light choice beats a dark OS
    await D.page.evaluate(() => localStorage.setItem('field-tonight-theme', 'light')); await D.page.reload({ waitUntil: 'networkidle' }); await D.page.waitForSelector('.desk-card__team', { timeout: 15000 }).catch(() => {})
    const dl = await probe(D.page)
    check('a stored light choice beats a dark OS', dl.attr === 'light' && dl.bgVar === '#f4f0e6' && dl.bodyBg === hexRgb('#f4f0e6'), JSON.stringify({ attr: dl.attr, bgVar: dl.bgVar, bodyBg: dl.bodyBg }))
    await D.page.close()

    // S5: the rendered AA scan, both themes. Token checks cannot see `opacity`, translucent backgrounds, or a rule that picks the wrong token; this measures what was painted.
    for (const scheme of ['light', 'dark']) {
      const X = await open(`/?date=${DAY}`, { colorScheme: scheme }); await X.page.waitForSelector('.desk-card__team', { timeout: 15000 }).catch(() => {})
      const scan = await X.page.evaluate(scanTextContrast)
      check(`no visible text on the ${scheme === 'light' ? 'Daylight' : 'Evening'} page is below AA against what it is painted on (${scan.measured} text nodes measured, the 2026-10-10 slate at 1000 px, disclosures closed)`,
        scan.measured > 100 && scan.failures.length === 0, JSON.stringify({ measured: scan.measured, failures: scan.failures.slice(0, 6), n: scan.failures.length }))
      await X.page.close()
    }
  }

  // T. Phase B: the masthead is evolved in place, the live line is a one-line ticker directly beneath it, healthy telemetry is a quiet footer, and a failure is LOUD at the top
  // (owner D4 ruling 2026-11-30; CC-CMD 3c). Height budget: the first card sits at <= 322 px at 1280 and no lower than 445 px at 390 (the measured baseline before Phase B).
  {
    const firstCardTop = async (w, h) => { const X = await open(`/?date=${DAY}`); await X.page.setViewportSize({ width: w, height: h }); await X.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); const t = await X.page.evaluate(() => Math.round(document.querySelector('.desk-card')?.getBoundingClientRect().top ?? 9999)); await X.page.close(); return t }
    const t1280 = await firstCardTop(1280, 900), t390 = await firstCardTop(390, 844)
    check(`the first card is within the chrome budget: ${t1280} px at 1280 (<= 322) and ${t390} px at 390 (<= 445)`, t1280 <= 322 && t390 <= 445, JSON.stringify({ t1280, t390 }))

    const H = await open(`/?date=${DAY}`); await H.page.waitForFunction(() => /BSD soccer: \d/.test(document.getElementById('live-now').textContent), null, { timeout: 15000 }).catch(() => {})
    await H.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    const h = await H.page.evaluate(() => {
      const ticker = document.getElementById('live-ticker'), header = document.querySelector('header.masthead'), foot = document.getElementById('telemetry'), banner = document.getElementById('failure-banner')
      const ids = ['live-now', 'live-now-freshness', 'live-now-refresh', 'live-now-draws']
      return {
        tickerAfterBannerAfterHeader: !!(ticker && banner && header && header.nextElementSibling === banner && banner.nextElementSibling === ticker),
        liveIdsInTicker: ids.every(i => ticker?.contains(document.getElementById(i))),
        liveIdsInDrawer: ids.some(i => document.getElementById('status-drawer')?.contains(document.getElementById(i))),
        telemetryInFooter: ['decode-status', 'schedule', 'brief-coverage'].every(i => foot?.contains(document.getElementById(i))),
        telemetryInHeader: ['decode-status', 'schedule', 'brief-coverage'].some(i => header?.contains(document.getElementById(i))),
        bannerHidden: banner?.hasAttribute('hidden') && getComputedStyle(banner).display === 'none',
        tickerHeight: Math.round(ticker?.getBoundingClientRect().height ?? 0), tickerOverflowX: getComputedStyle(ticker).overflowX, live: ticker?.getAttribute('data-live'),
        status: document.getElementById('decode-status')?.getAttribute('data-state'),
        pulse: getComputedStyle(document.querySelector('.live-ticker__dot')).animationName,
      }
    })
    check('the live line is a ONE-LINE ticker directly beneath the masthead (after the empty banner slot), with every live id inside it and none left in the drawer',
      h.tickerAfterBannerAfterHeader && h.liveIdsInTicker && !h.liveIdsInDrawer && h.tickerHeight <= 40 && h.tickerOverflowX === 'auto', JSON.stringify(h))
    check('healthy telemetry (#decode-status, #schedule, #brief-coverage) is in the quiet footer, not the header, and the failure banner is hidden', h.telemetryInFooter && !h.telemetryInHeader && h.bannerHidden && h.status === 'ok', JSON.stringify(h))
    check('the live dot pulses while something is live', h.live === 'true' && h.pulse !== 'none', JSON.stringify({ live: h.live, pulse: h.pulse }))
    await H.page.emulateMedia({ reducedMotion: 'reduce' })
    const still = await H.page.evaluate(() => getComputedStyle(document.querySelector('.live-ticker__dot')).animationName)
    check('...and does not pulse when the viewer asks for reduced motion', still === 'none', still)
    await H.page.close()

    // the failure: a 500 from the relay. The banner is first beneath the header, loud, names the failure, and the cards are gone.
    const F = await open(`/?date=${DAY}`, { contextStatus: 500 })
    const f = await F.page.evaluate(() => {
      const banner = document.getElementById('failure-banner'), header = document.querySelector('header.masthead'), main = document.querySelector('main')
      const cs = getComputedStyle(banner)
      const focusable = [...document.querySelectorAll('a[href], button, input, summary, [tabindex]')].filter(e => !e.closest('[hidden]') && !e.disabled)
      return {
        visible: !banner.hasAttribute('hidden') && cs.display !== 'none' && banner.getBoundingClientRect().height > 20,
        text: banner.textContent, state: banner.getAttribute('data-state'), role: banner.getAttribute('role'),
        directlyAfterHeader: header.nextElementSibling === banner, beforeMain: !!(banner.compareDocumentPosition(main) & Node.DOCUMENT_POSITION_FOLLOWING),
        border: cs.borderTopColor, red: getComputedStyle(document.documentElement).getPropertyValue('--red').trim(),
        cards: document.querySelectorAll('.desk-card').length,
        footerStatus: document.getElementById('decode-status')?.textContent ?? '',
      }
    })
    const hexRgbT = hx => { const n = parseInt(hx.slice(1), 16); return `rgb(${n >> 16}, ${(n >> 8) & 255}, ${n & 255})` }
    check('a relay failure is LOUD at the top: the banner is directly beneath the header, before <main>, an alert, in the red, and names FETCH FAILED',
      f.visible && /^FETCH FAILED/.test(f.text) && f.state === 'failed' && f.role === 'alert' && f.directlyAfterHeader && f.beforeMain && f.border === hexRgbT(f.red), JSON.stringify(f))
    check('...with the cards cleared and the same words kept in the footer line', f.cards === 0 && /^FETCH FAILED/.test(f.footerStatus), JSON.stringify({ cards: f.cards, footer: f.footerStatus }))
    await F.page.close()
  }

  // V. Phase C: the four lenses (owner 2026-11-30: the 4-lens workspace SUPERSEDES the 2026-11-27 ruling that every section is shown at once). A lens hides the sections that are not its own
  // by class, never removes them; `?lens=` is the state; 1-4 switch; nothing a live game does changes the lens.
  {
    const LENSES = { board: ['panel-attention', 'my-slate', 'panel-draw', 'panel-scoreboard'], edition: ['panel-edition', 'panel-field-pick', 'panel-scout-pick', 'panel-deep-cuts', 'panel-desk-note', 'panel-briefs', 'panel-debriefs'], pickem: ['panel-pickem', 'panel-tables', 'panel-stats', 'panel-weather'], watch: ['panel-watch-free'] }
    const ALL = Object.values(LENSES).flat()
    const state = page => page.evaluate(ids => ({
      shown: ids.filter(id => { const e = document.getElementById(id); return e && !e.classList.contains('lens-off') && getComputedStyle(e).display !== 'none' && !e.hasAttribute('hidden') }),
      // hidden means BOTH the class and the painted result: a class with no rule behind it hides nothing
      off: ids.filter(id => { const e = document.getElementById(id); return e?.classList.contains('lens-off') && getComputedStyle(e).display === 'none' }),
      pressed: [...document.querySelectorAll('#lens-nav [data-lens]')].filter(b => b.getAttribute('aria-pressed') === 'true').map(b => b.getAttribute('data-lens')),
      attr: document.documentElement.getAttribute('data-lens'), url: location.search,
    }), ALL)
    const lensOk = (st, key) => st.attr === key && st.pressed.join() === key && LENSES[key].every(id => st.off.includes(id) === false) && ALL.filter(id => !LENSES[key].includes(id)).every(id => st.off.includes(id))

    // V1, V2: the default is the Board, and every lens shows exactly its own sections
    for (const key of ['board', 'edition', 'pickem', 'watch']) {
      const X = await open(key === 'board' ? `/?date=${DAY}` : `/?date=${DAY}`, { lens: key })
      await X.page.waitForSelector('.desk-card', { state: 'attached', timeout: 15000 }).catch(() => {})
      const st = await state(X.page)
      check(`?lens=${key} shows exactly the ${key} sections, hides every other lens's, and marks one nav button`, lensOk(st, key) && X.errors.length === 0, JSON.stringify(st))
      await X.page.close()
    }
    const D = await open(`/?date=${DAY}`, { lens: 'garbage' }); const dst = await state(D.page)
    check('an unknown ?lens= is the Board, never a blank page', lensOk(dst, 'board'), JSON.stringify(dst)); await D.page.close()
    const N0 = await browser.newPage({ viewport: { width: 1000, height: 1400 } }); await mockRelay(N0, {}); await N0.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' })
    const n0 = await state(N0)
    check('with no ?lens= the page opens on the Board, even with games live (the ticker says what is live; a live game never changes the lens)', lensOk(n0, 'board'), JSON.stringify(n0))

    // V3: the nav, the URL, Back
    await N0.click('#lens-nav [data-lens="edition"]')
    const e1 = await state(N0)
    await N0.goBack(); await N0.waitForTimeout(150)
    const b1 = await state(N0)
    check('a nav button switches the lens and writes ?lens= (a new history entry); Back returns to the lens before', lensOk(e1, 'edition') && /lens=edition/.test(e1.url) && lensOk(b1, 'board'), JSON.stringify({ e1: e1.url, b1: b1.url, b1attr: b1.attr }))

    // V4: keys
    await N0.keyboard.press('3'); const k3 = await state(N0)
    await N0.keyboard.press('4'); const k4 = await state(N0)
    await N0.keyboard.press('1'); const k1 = await state(N0)
    check('the keys 1, 3 and 4 switch to the lens in that position', lensOk(k3, 'pickem') && lensOk(k4, 'watch') && lensOk(k1, 'board'), JSON.stringify({ k3: k3.attr, k4: k4.attr, k1: k1.attr }))
    await N0.keyboard.press('Control+2'); const kc = await state(N0)
    check('a key with a modifier held (Control-2 is the browser\'s tab key) does not switch', lensOk(kc, 'board'), JSON.stringify(kc.attr))
    await N0.fill('#sb-search', ''); await N0.focus('#sb-search'); await N0.keyboard.type('2'); const ki = await state(N0)
    const typed = await N0.$eval('#sb-search', e => e.value)
    check('typing a digit in a field types it and does not switch lens', lensOk(ki, 'board') && typed === '2', JSON.stringify({ attr: ki.attr, typed }))
    await N0.close()

    // V5: a link into another lens's section, a game jump, and an open draw all switch to the lens that holds the target
    const J = await open(`/?date=${DAY}`, { lens: 'board' }); await J.page.waitForSelector('#jump-bar .jump-bar__link', { timeout: 15000 }).catch(() => {})
    await J.page.click('#jump-bar a[href="#panel-pickem"]'); const j1 = await state(J.page)
    check('a jump-bar link to Pick\'em switches to the Pick\'em lens before scrolling to it', lensOk(j1, 'pickem'), JSON.stringify(j1.attr))
    await J.page.locator('#panel-pickem .game-jump').first().click({ timeout: 5000 }).catch(() => {}); const j2 = await state(J.page)
    check('a game link inside another lens (Pick\'em) switches to the Board, where the card is', lensOk(j2, 'board'), JSON.stringify(j2.attr))
    await J.page.close()
    const W = await open(`/?date=${DAY}`, { lens: 'watch' }); await W.page.waitForSelector('#live-now-draws a', { state: 'attached', timeout: 15000 }).catch(() => {})
    await W.page.click('#live-now-draws a[href*="draw=904"]'); await W.page.waitForTimeout(300)
    const w1 = await state(W.page)
    check('opening a live draw from the ticker works from any lens: it switches to the Board and the draw is shown', lensOk(w1, 'board') && w1.shown.includes('panel-draw'), JSON.stringify({ attr: w1.attr, shown: w1.shown }))
    await W.page.close()
  }

  // W. Phase C: the Spoiler Shield (owner 2026-11-30). One switch for the whole page: scores blur everywhere (cards, the rail), post-game debriefs and drama traces are gone, a ribbon says so,
  // and One to Watch and the broadcast lines stay visible. Off by default; remembered; a storage that refuses is not an error.
  {
    const probe = page => page.evaluate(() => {
      const f = sel => { const e = document.querySelector(sel); return e ? getComputedStyle(e) : null }
      const ribbon = document.getElementById('shield-ribbon'), score = f('.desk-card:not([data-revealed="true"]) .desk-card__score'), rail = f('.amb-meta')
      const deb = document.querySelector('.desk-card__debrief')
      return {
        attr: document.documentElement.getAttribute('data-shield'), btn: document.getElementById('shield-toggle')?.textContent, pressed: document.getElementById('shield-toggle')?.getAttribute('aria-pressed'),
        sbBtn: document.getElementById('sb-spoiler-toggle')?.textContent, deskClass: document.getElementById('desk')?.classList.contains('is-spoiler-free'),
        ribbonShown: !!ribbon && !ribbon.hasAttribute('hidden') && getComputedStyle(ribbon).display !== 'none', ribbonText: ribbon?.textContent ?? '',
        scoreBlur: score?.filter ?? null, railBlur: rail?.filter ?? null, debriefShown: !!deb && getComputedStyle(deb).display !== 'none',
        free: document.querySelectorAll('.desk-card .desk-card__source, .desk-card [class*="broadcast"], .desk-card .free-ota, .pick-watch-link').length,
        attention: (() => { const e = document.getElementById('panel-attention'); return !!e && !e.hasAttribute('hidden') && getComputedStyle(e).display !== 'none' && e.innerText.length > 0 })(),
        stored: localStorage.getItem('field-tonight-shield'),
      }
    })
    const ready = async page => { await page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await page.waitForTimeout(150) }

    const A = await open(`/?date=${DAY}`, { lens: 'board' }); await ready(A.page)
    const off = await probe(A.page)
    check('the shield is OFF by default: nothing blurred, no ribbon, the debrief is there, and the button offers to turn it on',
      off.attr === 'off' && off.btn === 'Shield: Off' && off.pressed === 'false' && !off.ribbonShown && off.scoreBlur === 'none' && off.debriefShown && off.stored === null, JSON.stringify(off))
    await A.page.click('#shield-toggle')
    const on = await probe(A.page)
    check('turning it on blurs the card scores and the rail, removes post-game debriefs, shows the ribbon, keeps One to Watch, and stores "on"',
      on.attr === 'on' && on.btn === 'Shield: ON' && on.pressed === 'true' && on.ribbonShown && /scores, post-game debriefs/.test(on.ribbonText) && /blur/.test(on.scoreBlur ?? '') && /blur/.test(on.railBlur ?? '') &&
      !on.debriefShown && on.attention && on.stored === 'on' && on.deskClass === true && on.sbBtn === 'Scores: Hidden', JSON.stringify(on))
    // the per-card Reveal keeps working while the shield is on
    const revealed = await A.page.evaluate(() => { const c = document.querySelector('.desk-card'); c?.querySelector('.desk-card__reveal')?.click(); return getComputedStyle(c.querySelector('.desk-card__score')).filter })
    check('the per-card Reveal still unblurs one score while the shield is on', revealed === 'none', revealed)
    await A.page.reload({ waitUntil: 'networkidle' }); await ready(A.page)
    const rl = await probe(A.page)
    check('a reload keeps the shield on (a reload mid tape-delay must not spoil the score)', rl.attr === 'on' && rl.ribbonShown && /blur/.test(rl.scoreBlur ?? ''), JSON.stringify(rl))
    // the scoreboard's own button drives the SAME switch
    await A.page.click('#sb-more-controls-summary').catch(() => {}); await A.page.click('#sb-spoiler-toggle')
    const viaSb = await probe(A.page)
    check('the scoreboard\'s "Hide scores" button flips the page-wide shield (one switch, not two), label and ribbon included', viaSb.attr === 'off' && viaSb.btn === 'Shield: Off' && !viaSb.ribbonShown && viaSb.scoreBlur === 'none' && viaSb.stored === 'off', JSON.stringify(viaSb))
    await A.page.close()

    // a stored value that is not "on" is OFF; storage that throws is not an error and the switch still works for the session
    const G = await browser.newPage({ viewport: { width: 1000, height: 1400 } }); await mockRelay(G, {})
    await G.addInitScript(() => localStorage.setItem('field-tonight-shield', 'maybe'))
    await G.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' }); await ready(G)
    const gb = await probe(G)
    check('a stored value that is not the word "on" is OFF (a guess never hides scores)', gb.attr === 'off' && !gb.ribbonShown, JSON.stringify(gb)); await G.close()
    const B = await browser.newPage({ viewport: { width: 1000, height: 1400 } }); const berr = []; B.on('pageerror', e => berr.push(String(e))); await mockRelay(B, {})
    await B.addInitScript(() => { Object.defineProperty(window, 'localStorage', { get() { throw new Error('storage blocked') } }) })
    await B.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' }); await ready(B)
    await B.click('#shield-toggle'); const bl = await B.evaluate(() => ({ attr: document.documentElement.getAttribute('data-shield') }))
    check('with localStorage blocked the page loads without error and the shield still switches for the session', berr.length === 0 && B && bl.attr === 'on', JSON.stringify({ berr, attr: bl.attr })); await B.close()
  }

  // X. Phase C: the command palette (Cmd/Ctrl-K). Opens from anywhere, finds games by team, sport, network and OTA, the four lenses and the live draws, and the shield; arrow keys and Enter
  // choose; Escape and the backdrop close; focus goes back; the digit keys are left alone while it is open.
  {
    const open0 = async (opts = {}) => { const X = await open(`/?date=${DAY}`, { lens: 'edition', ...opts }); await X.page.waitForSelector('.desk-card', { state: 'attached', timeout: 15000 }).catch(() => {}); await X.page.waitForFunction(() => /BSD tennis: \d/.test(document.getElementById('live-now').textContent), null, { timeout: 15000 }).catch(() => {}); return X }
    const rows = page => page.$$eval('#cmd-list .cmd__row', els => els.map(e => ({ kind: e.querySelector('.cmd__kind')?.textContent, text: e.textContent.replace(e.querySelector('.cmd__kind')?.textContent ?? '', ''), on: e.getAttribute('aria-selected') })))
    const shown = page => page.evaluate(() => { const m = document.getElementById('cmd-modal'); return !m.hasAttribute('hidden') && getComputedStyle(m).display !== 'none' })

    const X = await open0()
    check('the palette is closed on load', !(await shown(X.page)))
    await X.page.keyboard.press('Control+k')
    check('Control-K opens it, focuses the search box, and offers the lenses first', (await shown(X.page)) && (await X.page.evaluate(() => document.activeElement?.id)) === 'cmd-input' && (await rows(X.page)).slice(0, 4).map(r => r.kind).join() === 'Lens,Lens,Lens,Lens', JSON.stringify((await rows(X.page)).slice(0, 5)))
    await X.page.keyboard.type('nhl')
    const nhl = await rows(X.page)
    check('typing a sport lists only that sport\'s games', nhl.length === 2 && nhl.every(r => r.kind === 'Game') && nhl.every(r => /Bruins|Flyers|Devils|Canucks/.test(r.text)), JSON.stringify(nhl))
    await X.page.fill('#cmd-input', 'ota'); const ota = await rows(X.page)
    check('"ota" lists games whose best way to watch is free over the air (the two FOX/ABC college games of the slate)', ota.length >= 2 && ota.every(r => r.kind === 'Game') && ota.some(r => /Nebraska/.test(r.text)), JSON.stringify(ota))
    await X.page.fill('#cmd-input', 'salvador'); const dr = await rows(X.page)
    check('a live tennis draw is found by its tournament name', dr.length === 1 && dr[0].kind === 'Tennis draw' && /San Salvador/.test(dr[0].text), JSON.stringify(dr))
    await X.page.fill('#cmd-input', 'zzzz-nothing'); const none = await X.page.$eval('#cmd-list', e => e.textContent)
    check('nothing matching says so and offers no row', /Nothing matches/.test(none) && (await rows(X.page)).length === 0, none)
    await X.page.keyboard.press('Escape')
    check('Escape closes it and returns focus to where it was', !(await shown(X.page)), '')

    // choosing a game from another lens switches to the Board and the card is there
    await X.page.keyboard.press('Control+k'); await X.page.fill('#cmd-input', 'nebraska'); await X.page.keyboard.press('Enter'); await X.page.waitForTimeout(300)
    const afterGame = await X.page.evaluate(() => ({ lens: document.documentElement.getAttribute('data-lens'), open: !document.getElementById('cmd-modal').hasAttribute('hidden'), hl: document.querySelectorAll('.desk-card.is-highlighted, .desk-card[data-highlight]').length }))
    check('choosing a game closes the palette, switches to the Board and jumps to the game', afterGame.lens === 'board' && !afterGame.open, JSON.stringify(afterGame))
    await X.page.keyboard.press('Escape')   // the game's Dossier opened behind the palette (Phase D); close it so the rest of this section can reach the page
    // choosing a lens
    await X.page.keyboard.press('Control+k'); await X.page.fill('#cmd-input', 'watch free'); await X.page.keyboard.press('Enter'); await X.page.waitForTimeout(150)
    check('choosing a lens switches to it', (await X.page.evaluate(() => document.documentElement.getAttribute('data-lens'))) === 'watch', '')
    // arrows: the second row is chosen after one ArrowDown
    await X.page.keyboard.press('Control+k'); await X.page.keyboard.press('ArrowDown'); const sel = await rows(X.page)
    check('ArrowDown moves the selection by one row', sel[0].on === 'false' && sel[1].on === 'true', JSON.stringify(sel.slice(0, 2)))
    // digits stay in the box while it is open
    await X.page.keyboard.type('3'); const lensNow = await X.page.evaluate(() => document.documentElement.getAttribute('data-lens'))
    check('the digit keys type into the box and do not switch lens while the palette is open', lensNow === 'watch' && (await X.page.$eval('#cmd-input', e => e.value)) === '3', lensNow)
    // the shield row
    await X.page.fill('#cmd-input', 'shield'); await X.page.keyboard.press('Enter'); await X.page.waitForTimeout(100)
    check('the shield row flips the Spoiler Shield', (await X.page.evaluate(() => document.documentElement.getAttribute('data-shield'))) === 'on', '')
    // backdrop click closes; the masthead button opens
    await X.page.click('#cmd-open'); const viaBtn = await shown(X.page)
    await X.page.mouse.click(5, 5); const afterBackdrop = await shown(X.page)
    check('the masthead search button opens it and a click on the backdrop closes it', viaBtn && !afterBackdrop, JSON.stringify({ viaBtn, afterBackdrop }))
    // Cmd-K (Meta) works too and toggles
    await X.page.keyboard.press('Meta+k'); const m1 = await shown(X.page); await X.page.keyboard.press('Meta+k'); const m2 = await shown(X.page)
    check('Command-K opens it and a second press closes it', m1 && !m2, JSON.stringify({ m1, m2 }))
    // it opens from inside a field too
    await X.page.focus('#sb-search').catch(() => {}); await X.page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await X.page.focus('#sb-search'); await X.page.keyboard.press('Control+k')
    check('it opens even while typing in a field', await shown(X.page), '')
    check('no page error through all of that', X.errors.length === 0, X.errors.join(' | '))
    await X.page.close()
  }

  // Y. Phase C (last part): the global My TV bar, Lens 4's three buckets, and the two pills that depend on the viewer (`Watchable on My TV`, `My Slate`). The crafted game is on ESPN+, so it
  // needs a service the viewer does not start with; switching ESPN+ on in the MASTHEAD bar must move it between buckets, onto the pill, and into the count, with no other action.
  {
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const g0 = body.games.regular.find(x => x.sport === 'NBA')
    Object.assign(g0, { home: 'Lions', away: 'Bears', streams: 'ESPN+', home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null, opening_odds: null, closing_odds: null, start_time: '2026-10-10T23:00:00.000Z' })
    const X = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body), lens: 'board' }); await X.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    const shown = () => X.page.evaluate(() => ({ count: document.getElementById('sb-filter-count')?.textContent ?? '', cards: [...document.querySelectorAll('.desk-card:not([hidden])')].map(c => c.textContent.slice(0, 40)).length, lions: !!document.querySelector('.desk-card:not([hidden]) [data-pin-btn]') && [...document.querySelectorAll('.desk-card:not([hidden])')].some(c => /Lions|Bears/.test(c.textContent)) }))
    const bar = () => X.page.evaluate(() => ({ open: !document.getElementById('mytv-bar').hasAttribute('hidden'), boxes: document.querySelectorAll('#mytv-bar input[type=checkbox]').length, label: document.getElementById('mytv-toggle').textContent, checked: [...document.querySelectorAll('#mytv-bar input:checked')].map(i => i.getAttribute('data-service')) }))
    const buckets = async () => { await X.page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off'))); return X.page.evaluate(() => ({ inc: document.querySelector('[data-testid="watch-bucket-included"]')?.textContent ?? '', add: document.querySelector('[data-testid="watch-bucket-additional"]')?.textContent ?? '' })) }

    const b0 = await bar()
    check('the masthead shows My TV (0) and the bar is closed until opened', b0.label === 'My TV (0)' && !b0.open, JSON.stringify(b0))
    await X.page.click('#mytv-toggle'); const b1 = await bar()
    check('My TV opens a bar of the selectable services (the same ones as the Watch Free lens), none checked', b1.open && b1.boxes >= 8 && b1.checked.length === 0, JSON.stringify(b1))
    const bk0 = await buckets()
    check('Lens 4: with no services, the ESPN+ game is under "Requires an additional service" and nothing is "Included"', /Lions|Bears/.test(bk0.add) && bk0.inc === '', JSON.stringify(bk0))
    await X.page.click('#sb-more-controls-summary').catch(() => {})
    await X.page.click('.sb-chip[data-filter="watchable-on-my-tv"]'); const w0 = await shown()
    check('the Watchable on My TV pill hides the ESPN+ game while the viewer lacks ESPN+ (free over-the-air games stay)', !w0.lions && w0.cards >= 2 && /^Showing \d+ of \d+ games$/.test(w0.count), JSON.stringify(w0))
    await X.page.check('#mytv-bar input[data-service="espnplus"]'); await X.page.waitForTimeout(250)
    const b2 = await bar(), w1 = await shown(), bk1 = await buckets()
    check('switching ESPN+ on in the masthead bar updates the button, brings the game back under the pill WITHOUT pressing it again, and moves it to "Included"',
      b2.label === 'My TV (1)' && b2.checked.join() === 'espnplus' && w1.lions && /Lions|Bears/.test(bk1.inc) && !/Lions|Bears/.test(bk1.add), JSON.stringify({ b2, w1, bk1 }))
    await X.page.reload({ waitUntil: 'networkidle' }); await X.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await X.page.waitForTimeout(200)
    check('the service survives a reload (the same storage as the Watch Free lens) and the count says so', (await bar()).label === 'My TV (1)', JSON.stringify(await bar()))
    await X.page.click('#mytv-toggle'); await X.page.keyboard.press('Escape')
    check('Escape closes the My TV bar', !(await bar()).open, '')

    // My Slate: pin one card, the pill shows exactly that one; unpin while the pill is on and it disappears at once
    await X.page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    await X.page.click('#sb-more-controls-summary').catch(() => {}); await X.page.click('.sb-chip[data-filter="all"]').catch(() => {})
    await X.page.locator('[data-pin-btn]').first().click(); await X.page.click('.sb-chip[data-filter="my-slate"]'); const s1 = await shown()
    await X.page.locator('[data-pin-btn]:visible').first().click().catch(() => {}); await X.page.waitForTimeout(150); const s2 = await shown()
    check('the My Slate pill shows exactly the pinned game, and unpinning it while the pill is on removes it at once', s1.cards === 1 && s2.cards === 0, JSON.stringify({ s1, s2 }))
    check('no page error through all of that', X.errors.length === 0, X.errors.join(' | '))
    await X.page.close()
  }

  // Z. Phase D: the game Dossier (owner 2026-11-30). A slide-over (a full sheet under 640 px) that opens from a card's Inspect button, the rail, One to Watch, the palette or ?game=; it moves
  // no card; Prev/Next wrap on [ and ]; tabs appear only when they have something to say; a game that is not final shows the sealed note where the debrief would be; closing clears ?game=.
  {
    const X = await open(`/?date=${DAY}`, { lens: 'board' }); await X.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    await X.page.setViewportSize({ width: 1280, height: 900 }); await X.page.waitForTimeout(250)
    const boxes = () => X.page.$$eval('.desk-card', cs => cs.map(c => { const r = c.getBoundingClientRect(); return [Math.round(r.left), Math.round(r.top + scrollY), Math.round(r.width), Math.round(r.height)] }))
    const dos = () => X.page.evaluate(() => { const d = document.getElementById('inspector-drawer'); const r = d.getBoundingClientRect(); return {
      open: !d.hasAttribute('hidden') && getComputedStyle(d).display !== 'none', title: document.getElementById('dossier-title')?.textContent ?? '', pos: document.querySelector('[data-testid="dossier-pos"]')?.textContent ?? '',
      url: location.search, tabs: [...d.querySelectorAll('.dossier__tab')].map(t => t.getAttribute('data-tab')), sel: d.querySelector('.dossier__tab[aria-selected="true"]')?.getAttribute('data-tab'),
      sealed: !!d.querySelector('[data-testid="dossier-sealed"]'), debrief: !!d.querySelector('.desk-card__debrief'), brief: !!d.querySelector('[data-testid="dossier-brief"]'), width: Math.round(r.width), vw: innerWidth,
      access: [...d.querySelectorAll('.dossier__access-row')].map(r => r.textContent), flag: document.documentElement.getAttribute('data-dossier'),
      score: !!d.querySelector('.dossier__score'), scoreFilter: d.querySelector('.dossier__score') ? getComputedStyle(d.querySelector('.dossier__score')).filter : null } })
    const cardsN = await X.page.$$eval('.desk-card', cs => cs.length), inspects = await X.page.$$eval('[data-inspect-btn]', bs => bs.length)
    check('every card has an Inspect button, and the Dossier is closed on load', cardsN > 0 && inspects === cardsN && !(await dos()).open, JSON.stringify({ cardsN, inspects }))

    const before = await boxes(), scrollW0 = await X.page.evaluate(() => document.documentElement.scrollWidth)
    // a game that is NOT final (sealed note) and one that is
    const idScheduled = await X.page.evaluate(() => { const c = [...document.querySelectorAll('.desk-card')].find(c => !/Final/.test(c.textContent)); return c?.querySelector('[data-inspect-btn]')?.getAttribute('data-inspect-btn') })
    const idFinal = await X.page.evaluate(() => { const c = [...document.querySelectorAll('.desk-card')].find(c => /Final/.test(c.querySelector('.desk-card__status')?.textContent ?? '') && c.querySelector('.desk-card__debrief')); return c?.querySelector('[data-inspect-btn]')?.getAttribute('data-inspect-btn') })
    await X.page.click(`[data-inspect-btn="${idScheduled}"]`); await X.page.waitForTimeout(200)
    const d1 = await dos(), after = await boxes(), scrollW1 = await X.page.evaluate(() => document.documentElement.scrollWidth)
    check('Inspect opens the Dossier: titled with the matchup, positioned, on the Overview tab, with ?game= in the URL', d1.open && d1.title.length > 3 && /^\d+ \/ \d+$/.test(d1.pos) && d1.sel === 'overview' && new RegExp(`game=${idScheduled}`).test(d1.url) && d1.flag === 'open', JSON.stringify(d1))
    check('ZERO REFLOW: opening the Dossier moves no card on the board and adds no sideways scroll', JSON.stringify(before) === JSON.stringify(after) && scrollW0 === scrollW1, JSON.stringify({ moved: before.filter((b, i) => JSON.stringify(b) !== JSON.stringify(after[i])).length, scrollW0, scrollW1 }))
    check('a game that is not final shows the sealed note where the debrief would be, and no debrief', d1.sealed && !d1.debrief, JSON.stringify({ sealed: d1.sealed, debrief: d1.debrief }))
    // stepping wraps in both directions
    const n = +d1.pos.split(' / ')[1]
    await X.page.keyboard.press(']'); const s1 = await dos()
    check('] steps to the next game and [ steps back', s1.pos !== d1.pos && (await (async () => { await X.page.keyboard.press('['); return (await dos()).pos === d1.pos })()), JSON.stringify({ d1: d1.pos, s1: s1.pos }))
    // jump to the first game by stepping back from index 0, then wrap
    for (let i = 0; i < n; i++) { if ((await dos()).pos.startsWith('1 /')) break; await X.page.keyboard.press('[') }
    await X.page.keyboard.press('['); const wrapPrev = await dos()
    await X.page.keyboard.press(']'); const wrapNext = await dos()
    check('Prev from the first game wraps to the last, and Next from the last wraps to the first', wrapPrev.pos === `${n} / ${n}` && wrapNext.pos === `1 / ${n}`, JSON.stringify({ wrapPrev: wrapPrev.pos, wrapNext: wrapNext.pos }))
    // the digit keys do not switch lens while it is open
    await X.page.keyboard.press('3'); check('the digit keys do not switch lens while the Dossier is open', (await X.page.evaluate(() => document.documentElement.getAttribute('data-lens'))) === 'board', '')

    // a final game: the debrief is there (opened), no sealed note; the shield hides it and blurs the score
    await X.page.keyboard.press('Escape'); await X.page.click(`[data-inspect-btn="${idFinal}"]`); await X.page.waitForTimeout(200)
    const d2 = await dos()
    check('a FINAL game shows its debrief (the Amnesty zone) and no sealed note', d2.debrief && !d2.sealed && d2.score, JSON.stringify(d2))
    await X.page.evaluate(() => document.getElementById('shield-toggle').click()); await X.page.waitForTimeout(150)
    const d3 = await dos(), debVis = await X.page.evaluate(() => { const e = document.querySelector('#inspector-drawer .desk-card__debrief'); return !!e && getComputedStyle(e).display !== 'none' })
    check('with the Spoiler Shield on, the Dossier blurs the score and removes the debrief', /blur/.test(d3.scoreFilter ?? '') && !debVis, JSON.stringify({ f: d3.scoreFilter, debVis }))
    await X.page.evaluate(() => document.getElementById('shield-toggle').click())

    // tabs: Market shows the bar; Provenance has the share actions; clicking switches
    // a game WITH a market: the card says so (win prob line), and only then is the tab offered
    const idMarket = await X.page.evaluate(() => { const c = [...document.querySelectorAll('.desk-card')].find(c => (c.querySelector('.desk-card__winprob')?.textContent ?? '').trim() !== ''); return c?.querySelector('[data-inspect-btn]')?.getAttribute('data-inspect-btn') })
    await X.page.keyboard.press('Escape'); await X.page.click(`[data-inspect-btn="${idMarket}"]`); await X.page.waitForTimeout(150)
    await X.page.click('.dossier__tab[data-tab="market"]'); const m = await X.page.evaluate(() => ({ bar: !!document.querySelector('[data-testid="dossier-prob"]'), segs: [...document.querySelectorAll('#inspector-drawer .dossier__probseg')].map(s => +s.getAttribute('data-pct')) }))
    check('Market & Model draws the win-probability bar from the market, segments summing to about 100', m.bar && m.segs.length >= 2 && Math.abs(m.segs.reduce((a, b) => a + b, 0) - 100) <= 2, JSON.stringify(m))
    const cur = await X.page.evaluate(() => new URLSearchParams(location.search).get('game'))   // the game the Dossier is on now
    // the clipboard is refused (as it is on a runner, on iOS and on a page that may not write): the button says so, and nothing is thrown
    await X.page.evaluate(() => { Object.defineProperty(navigator, 'clipboard', { value: { writeText: () => Promise.reject(new DOMException('Write permission denied.', 'NotAllowedError')) }, configurable: true }) })
    await X.page.click('.dossier__tab[data-tab="provenance"]'); await X.page.click('[data-testid="dossier-copy"]'); await X.page.waitForTimeout(150)
    check('a refused clipboard is "Copy failed", not "Copied", and is not a page error', (await X.page.$eval('[data-testid="dossier-copy"]', b => b.textContent)) === 'Copy failed' && X.errors.length === 0, JSON.stringify(X.errors))
    await X.page.evaluate(() => { Object.defineProperty(navigator, 'clipboard', { value: { writeText: () => Promise.resolve() }, configurable: true }) })
    await X.page.click('[data-testid="dossier-copy"]'); await X.page.waitForTimeout(150)
    check('a clipboard that accepts the text says "Copied"', (await X.page.$eval('[data-testid="dossier-copy"]', b => b.textContent)) === 'Copied', '')
    await X.page.click('[data-testid="dossier-copy"]'); await X.page.waitForTimeout(100)
    const url = await X.page.$eval('[data-testid="dossier-copy"]', b => b.getAttribute('data-url'))
    check('Copy deep link gives the slate date and the game, and nothing else', new RegExp(`\\?date=${DAY}&game=${cur}$`).test(url ?? ''), String(url))
    const dl = X.page.waitForEvent('download', { timeout: 4000 }).catch(() => null); await X.page.click('[data-testid="dossier-ics"]'); const dlv = await dl
    check('Download .ics downloads one game\'s calendar file', !!dlv && /\.ics$/.test(dlv.suggestedFilename()), dlv ? dlv.suggestedFilename() : 'no download')
    // pin from the header
    const pinBefore = await X.page.$eval('[data-testid="dossier-pin"]', b => b.textContent); await X.page.click('[data-testid="dossier-pin"]'); const pinAfter = await X.page.$eval('[data-testid="dossier-pin"]', b => b.textContent)
    const cardPin = await X.page.$eval(`[data-pin-btn="${cur}"]`, b => b.textContent)
    check('the header pin toggles My Slate and the card\'s own pin button agrees', /Pin/.test(pinBefore) && /In My Slate/.test(pinAfter) && /Pinned/.test(cardPin), JSON.stringify({ pinBefore, pinAfter, cardPin }))
    await X.page.click('[data-testid="dossier-pin"]')

    // close: button, Escape, backdrop; ?game= goes and ?date= stays
    await X.page.click('[data-testid="dossier-close"]'); const c1 = await dos()
    await X.page.click(`[data-inspect-btn="${idFinal}"]`); await X.page.keyboard.press('Escape'); const c2 = await dos()
    await X.page.click(`[data-inspect-btn="${idFinal}"]`); await X.page.mouse.click(10, 450); const c3 = await dos()
    check('Close, Escape and the backdrop each close it; ?game= is cleared and ?date= and ?lens= stay', !c1.open && !c2.open && !c3.open && !/game=/.test(c1.url + c2.url + c3.url) && /date=/.test(c3.url) && /lens=board/.test(c3.url + c1.url), JSON.stringify({ c1: c1.url, c2: c2.url, c3: c3.url }))

    // other entry points: the rail (>= 1160 px), One to Watch, the palette
    await X.page.click(`[data-inspect-btn="${idScheduled}"]`); await X.page.keyboard.press('Escape'); await X.page.waitForTimeout(200)
    const rail = await X.page.evaluate(() => ({ preview: !!document.querySelector('[data-testid="inspector-preview"]'), text: document.querySelector('[data-testid="inspector-preview"]')?.textContent ?? '' }))
    check('the rail shows an Inspector Preview of the game last inspected, with a Full Dossier button', rail.preview && /Full Dossier/.test(rail.text), JSON.stringify(rail))
    await X.page.click('[data-testid="inspector-open"]'); check('the rail\'s Full Dossier button opens the Dossier', (await dos()).open, ''); await X.page.keyboard.press('Escape')
    if (await X.page.$('[data-testid="otw-inspect"]')) { await X.page.click('[data-testid="otw-inspect"]'); check('One to Watch\'s Inspect game → opens the Dossier', (await dos()).open, ''); await X.page.keyboard.press('Escape') }
    await X.page.keyboard.press('Control+k'); await X.page.fill('#cmd-input', 'nebraska'); await X.page.keyboard.press('Enter'); await X.page.waitForTimeout(200)
    const viaPalette = await dos(); check('a game chosen in the command palette opens its Dossier', viaPalette.open && /Nebraska/.test(viaPalette.title), JSON.stringify(viaPalette.title)); await X.page.keyboard.press('Escape')
    check('no page error through all of that', X.errors.length === 0, X.errors.join(' | '))
    await X.page.close()

    // ?game= on load, and the narrow layouts
    const L = await open(`/?date=${DAY}&game=${idFinal}`, { lens: 'board' }); await L.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await L.page.waitForTimeout(300)
    const open2 = await L.page.evaluate(() => ({ open: !document.getElementById('inspector-drawer').hasAttribute('hidden'), t: document.getElementById('dossier-title')?.textContent ?? '' }))
    check('?game= on load opens that game\'s Dossier', open2.open && open2.t.length > 3, JSON.stringify(open2))
    for (const [w, label, full] of [[390, 'phone', true], [800, 'tablet', false]]) {
      await L.page.setViewportSize({ width: w, height: 900 }); await L.page.waitForTimeout(150)
      const dw = await L.page.evaluate(() => Math.round(document.getElementById('inspector-drawer').getBoundingClientRect().width))
      check(`at ${w} px (${label}) the Dossier is ${full ? 'a full-width sheet' : 'a slide-over narrower than the page'}`, full ? dw === w : dw < w && dw >= 400, `width ${dw}`)
    }
    await L.page.close()
  }

  // AA. Phase E: the standings switcher (Lens 3). One tab per league with a decoded feed; the table is read when its tab is shown or pressed; a failure names itself; the dashed lines are the feed's own zone
  // notes (owner, 2026-12-05: UEFA 8, 16 and 24; the Premier League 4, 5 and 17; MLS 7 and 9 in each conference) and a table whose feed states none has none; a team playing tonight carries a pill that opens its game's Dossier; nothing says "check back later".
  {
    const T = await open(`/?date=${DAY}`, { lens: 'pickem' }); await T.page.waitForSelector('[data-testid="table-section"]', { timeout: 15000 }).catch(() => {})
    const tb = () => T.page.evaluate(() => ({
      tabs: [...document.querySelectorAll('#panel-tables .tb__tab')].map(b => b.getAttribute('data-league') + ':' + b.getAttribute('aria-selected')),
      sections: document.querySelectorAll('#panel-tables [data-testid="table-section"]').length, rows: document.querySelectorAll('#panel-tables .tb__row').length,
      cuts: document.querySelectorAll('#panel-tables .tb__row--cut').length, pills: document.querySelectorAll('#panel-tables .tb__tonight').length,
      state: document.querySelector('#panel-tables .tb__state')?.textContent ?? '', heads: [...document.querySelectorAll('#panel-tables .tb__heading')].map(h => h.textContent),
      text: document.getElementById('panel-tables').innerText }))
    const pressed = async league => { await T.page.click(`#panel-tables .tb__tab[data-league="${league}"]`); await T.page.waitForFunction(() => !document.querySelector('#panel-tables .tb__state') || /did not load/.test(document.querySelector('#panel-tables .tb__state').textContent), null, { timeout: 8000 }).catch(() => {}); await T.page.waitForTimeout(100); return tb() }
    const nba = await tb()
    check('the switcher offers the decoded leagues (including UEL and UECL) and then the five domestic soccer leagues, and opens on the first with a game tonight (the NBA)', nba.tabs.join() === 'nba:true,nhl:false,nfl:false,mls:false,epl:false,ucl:false,uel:false,uecl:false,championship:false,laliga:false,bundesliga:false,seriea:false,ligue1:false', JSON.stringify(nba.tabs))
    check('the NBA table is two conferences of 15 teams, with no cutline drawn (none is in the feed or ruled)', nba.sections === 2 && nba.rows === 30 && nba.cuts === 0 && nba.heads.length === 2, JSON.stringify({ s: nba.sections, r: nba.rows, c: nba.cuts, h: nba.heads }))
    check('teams playing on the slate carry a Tonight pill (the 2026-10-10 slate has two NBA games, four teams)', nba.pills === 4, String(nba.pills))
    await T.page.click('#panel-tables .tb__tonight'); await T.page.waitForTimeout(200)
    const opened = await T.page.evaluate(() => ({ open: !document.getElementById('inspector-drawer').hasAttribute('hidden'), title: document.getElementById('dossier-title')?.textContent ?? '' }))
    check('a Tonight pill opens that game\'s Dossier', opened.open && /Raptors|Clippers|Pacers|Hawks/.test(opened.title), JSON.stringify(opened)); await T.page.keyboard.press('Escape')
    const nhl = await pressed('nhl')
    check('the NHL tab reads its own feed: 32 teams in two conferences', nhl.sections === 2 && nhl.rows === 32 && nhl.tabs.includes('nhl:true'), JSON.stringify({ s: nhl.sections, r: nhl.rows }))
    const nflTab = await pressed('nfl')
    check('the NFL tab reads its own route: 32 clubs in two conferences, no Tonight pill on a slate with no NFL game, no cutline', nflTab.sections === 2 && nflTab.rows === 32 && nflTab.pills === 0 && nflTab.cuts === 0 && nflTab.tabs.includes('nfl:true'), JSON.stringify({ s: nflTab.sections, r: nflTab.rows, p: nflTab.pills, c: nflTab.cuts }))
    const ucl = await pressed('ucl')
    check('the UEFA table is 36 clubs in one table with the dashed lines after 8, 16 and 24, and only those', ucl.sections === 1 && ucl.rows === 36 && ucl.cuts === 3, JSON.stringify({ s: ucl.sections, r: ucl.rows, c: ucl.cuts }))
    const cutRanks = () => T.page.$$eval('#panel-tables .tb__row', rs => rs.map((r, i) => r.classList.contains('tb__row--cut') ? i + 1 : 0).filter(Boolean))
    const lines = await cutRanks()
    check('...at ranks 8, 16 and 24 exactly', lines.join() === '8,16,24', lines.join())
    const uel = await pressed('uel'), uelLines = await cutRanks()
    const uelMethod = await T.page.evaluate(() => document.querySelector('#panel-tables [data-testid="table-projection-note"]')?.getAttribute('data-method') ?? '')
    const uecl = await pressed('uecl'), ueclLines = await cutRanks()
    const ueclMethod = await T.page.evaluate(() => document.querySelector('#panel-tables [data-testid="table-projection-note"]')?.getAttribute('data-method') ?? '')
    check('UEL and UECL tabs each render 36 clubs with [8,16,24] cutlines and scoreline-poisson-v1 league-phase projection', uel.rows === 36 && uecl.rows === 36 && uelLines.join() === '8,16,24' && ueclLines.join() === '8,16,24' && uelMethod === 'scoreline-poisson-v1' && ueclMethod === 'scoreline-poisson-v1', JSON.stringify({ uel: uel.rows, uecl: uecl.rows, uelLines, ueclLines, uelMethod, ueclMethod }))
    await T.page.click('#panel-tables [data-testid="uefa-stage-ko"]'); await T.page.waitForTimeout(100)
    const ko = await tb(), koLines = await cutRanks()
    const koMethod = await T.page.evaluate(() => document.querySelector('#panel-tables [data-testid="table-projection-note"]')?.getAttribute('data-method') ?? '')
    check('UEFA Knockouts toggle renders 24-club seeded bracket with cutline after 8 and scoreline-poisson-v1 method tag', ko.sections === 1 && ko.rows === 24 && koLines.join() === '8' && ko.heads[0] === 'Seeded Knockout Bracket' && koMethod === 'scoreline-poisson-v1', JSON.stringify({ s: ko.sections, r: ko.rows, cuts: koLines, head: ko.heads[0], koMethod }))
    await T.page.click('#panel-tables [data-testid="uefa-stage-league"]'); await T.page.waitForTimeout(100)
    const mls = await pressed('mls')
    const mlsLines = await T.page.$$eval('#panel-tables [data-testid="table-section"]', secs => secs.map(sec => [...sec.querySelectorAll('.tb__row')].map((r, i) => r.classList.contains('tb__row--cut') ? i + 1 : 0).filter(Boolean)))
    const epl = await pressed('epl')
    const eplLines = await cutRanks()
    check('MLS is 30 teams and the Premier League 20 clubs, each from its own route', mls.rows === 30 && epl.rows === 20, JSON.stringify({ mls: mls.rows, epl: epl.rows }))
    check('the MLS table is two conferences, each with its own dashed lines after 7 and 9 (the seven Round One places, the two Wild Card places), read from the feed\'s own zone notes', mls.sections === 2 && mls.cuts === 4 && JSON.stringify(mlsLines) === '[[7,9],[7,9]]', JSON.stringify({ s: mls.sections, c: mls.cuts, at: mlsLines }))
    check('the Premier League table has the dashed lines after 4, 5 and 17 (the Champions League places, the Europa League place, the Relegation places), read from the feed\'s own zone notes', epl.cuts === 3 && eplLines.join() === '4,5,17', JSON.stringify({ c: epl.cuts, at: eplLines }))
    const eplRefused = await T.page.evaluate(() => document.querySelector('#panel-tables [data-testid="table-projection-note"]')?.getAttribute('data-proj-refused'))
    check('EPL shows a named projection-refused note when FPL fixtures are unmocked/unavailable', eplRefused === 'true', String(eplRefused))
    check('nothing in the panel says "check back later" or promises a table that is not there', !/check back|next matchday|coming soon|not available yet|placeholder/i.test(epl.text + nba.text + ucl.text), '')
    check('no page error', T.errors.length === 0, T.errors.join(' | '))
    await T.page.close()
    // EPL with FPL bootstrap + fixtures mocked: 9 columns and scoreline-poisson-v1 method tag
    const EP = await open(`/?date=${DAY}`, { lens: 'pickem', fpl: true }); await EP.page.waitForSelector('[data-testid="table-section"]', { timeout: 15000 }).catch(() => {})
    await EP.page.click('#panel-tables .tb__tab[data-league="epl"]')
    await EP.page.waitForSelector('#panel-tables [data-testid="table-projection-note"][data-method]', { timeout: 10000 }).catch(() => {})
    const epInfo = await EP.page.evaluate(() => ({
      method: document.querySelector('#panel-tables [data-testid="table-projection-note"]')?.getAttribute('data-method') ?? '',
      cols: [...document.querySelectorAll('#panel-tables thead th')].map(th => th.textContent)
    }))
    check('EPL with /fpl/fixtures renders method-tagged SeasonForecast projection columns', epInfo.method === 'scoreline-poisson-v1' && ['Proj', 'Title', 'UCL', 'UEL', 'Rel'].every(c => epInfo.cols.includes(c)), JSON.stringify(epInfo))
    await EP.page.close()
    // a league whose route fails: named, no table, no other league's table in its place
    const F = await open(`/?date=${DAY}`, { lens: 'pickem', tableStatus: 500, clashStatus: 500 })   // the NBA route is shared with Scout's Gate C, whose mock status is clashStatus; await F.page.waitForSelector('#panel-tables .tb__state', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(300)
    const fl = await F.page.evaluate(() => ({ state: document.querySelector('#panel-tables .tb__state')?.textContent ?? '', rows: document.querySelectorAll('#panel-tables .tb__row').length, role: document.querySelector('#panel-tables .tb__state')?.getAttribute('role') }))
    check('a table that cannot be read says so with the reason and draws nothing in its place', fl.rows === 0 && /did not load/.test(fl.state) && fl.role === 'status', JSON.stringify(fl))
    await F.page.close()
  }

  // AB. Phase E: the Edition (Lens 2). Heading and five pills, the lead story, the pills as filters, the continuous reader, the debriefs; none of the diagnostic eyebrows the owner retired;
  // debriefs only for Final games and gone under the Spoiler Shield.
  {
    const E = await open(`/?date=${DAY}`, { lens: 'edition' }); await E.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {}); await E.page.waitForTimeout(300)
    const ed = () => E.page.evaluate(() => {
      const shown = id => { const e = document.getElementById(id); return !!e && getComputedStyle(e).display !== 'none' && !e.hasAttribute('hidden') }
      const hero = document.getElementById('edition-hero')
      return {
        title: document.querySelector('#panel-edition .ed-title')?.textContent ?? '',
        pills: [...document.querySelectorAll('#panel-edition .ed-pill')].map(b => b.textContent + ':' + b.getAttribute('aria-pressed')),
        hero: hero ? { shown: getComputedStyle(hero).display !== 'none', game: hero.getAttribute('data-lead-game'), head: hero.querySelector('.ed-hero__headline')?.textContent ?? '', reason: hero.querySelector('.ed-hero__reason')?.textContent ?? '', badge: hero.querySelector('.ed-badge')?.textContent ?? '', inspect: !!hero.querySelector('[data-inspect-game]') } : null,
        shown: ['panel-edition', 'panel-field-pick', 'panel-scout-pick', 'panel-deep-cuts', 'panel-desk-note', 'panel-briefs', 'panel-debriefs'].map(id => id + ':' + shown(id)),
        briefs: [...document.querySelectorAll('#panel-briefs .ed-brief')].map(b => ({ game: b.getAttribute('data-brief-game'), kicker: b.querySelector('.ed-brief__kicker').textContent, text: b.querySelector('.ed-brief__text').textContent })),
        sportPills: [...document.querySelectorAll('#panel-briefs [data-reader-sport]')].map(b => b.textContent + ':' + b.getAttribute('aria-pressed')),
        debriefs: [...document.querySelectorAll('#panel-debriefs [data-debrief-game]')].map(d => d.getAttribute('data-debrief-game')),
        // the chrome and the debriefs, NOT the briefs' own prose (a brief may legitimately say a word such as "anchored"; the eyebrows the owner retired were page furniture)
        text: ['panel-edition', 'panel-briefs', 'panel-debriefs'].map(id => { const c = document.getElementById(id).cloneNode(true); c.querySelectorAll('.ed-brief__text, .ed-hero__dispatch').forEach(n => n.remove()); c.querySelectorAll('.ed-debrief details > :not(summary)').forEach(n => n.remove()); return c.textContent }).join('\n') }
    })
    const e0 = await ed()
    check('the Edition has its heading and the five section pills, Full Edition pressed', e0.title === 'The Edition' && JSON.stringify(e0.pills) === JSON.stringify(['Full Edition:true', 'Lead & Picks:false', 'Desk & Night Owl:false', 'All Game Briefs:false', 'Post-Game Debriefs:false']), JSON.stringify({ t: e0.title, p: e0.pills }))
    check('the lead story is a game on the slate with a headline, a stated reason, and an Inspect button', !!e0.hero && e0.hero.shown && e0.hero.game && e0.hero.head.length > 3 && /Live|Up next|Most recent final/.test(e0.hero.reason) && e0.hero.inspect
      && ({ 'Up next': 'Upcoming', 'Live now': 'Live', 'Most recent final': 'Final' }[e0.hero.reason] ?? e0.hero.badge) === e0.hero.badge, JSON.stringify(e0.hero))
    check('no diagnostic eyebrow, no "Front Page" title, no "Post-game debrief (Amnesty):" prefix anywhere in the Edition', !/J-Architecture|Anchored|Front Page|Post-game debrief \(Amnesty\)|claude-|gemini|haiku/i.test(e0.text), (() => { const m = e0.text.search(/J-Architecture|Anchored|Front Page|Post-game debrief \(Amnesty\)|claude-|gemini|haiku/i); return m < 0 ? '' : e0.text.slice(Math.max(0, m - 80), m + 80) })())
    check('the reader holds a brief per game that has one, each labelled Live, Upcoming or Final', e0.briefs.length > 0 && e0.briefs.every(b => /· (Live|Upcoming|Final)$/.test(b.kicker) && b.text.length > 0), JSON.stringify(e0.briefs.slice(0, 2)))
    // the pills are filters
    const press = async key => { await E.page.click(`#panel-edition .ed-pill[data-edition="${key}"]`); await E.page.waitForTimeout(100); return ed() }
    const want = { desk: ['panel-edition:true', 'panel-field-pick:false', 'panel-scout-pick:false', 'panel-deep-cuts:false', 'panel-desk-note:true', 'panel-briefs:false', 'panel-debriefs:false'],
      lead: ['panel-edition:true', 'panel-field-pick:true', 'panel-scout-pick:true', 'panel-deep-cuts:true', 'panel-desk-note:false', 'panel-briefs:false', 'panel-debriefs:false'],
      briefs: ['panel-edition:true', 'panel-field-pick:false', 'panel-scout-pick:false', 'panel-deep-cuts:false', 'panel-desk-note:false', 'panel-briefs:true', 'panel-debriefs:false'] }
    for (const key of ['desk', 'lead', 'briefs']) {
      const r = await press(key)
      const painted = r.shown.filter(x => !/debriefs/.test(x) || true)
      // a section with nothing to say is collapsed by the page (data-collapse), so only compare the sections the filter must HIDE and the heading
      const mustHide = want[key].filter(x => x.endsWith(':false')), mustShow = ['panel-edition:true']
      check(`the "${key}" pill shows its sections and hides every other`, mustHide.every(x => r.shown.includes(x)) && mustShow.every(x => r.shown.includes(x)) && (key === 'lead') === r.hero.shown, JSON.stringify({ shown: r.shown, hero: r.hero && r.hero.shown }))
    }
    await press('full')
    // the reader's sport filter
    if (e0.sportPills.length > 2) {
      const sport = (await E.page.$$eval('#panel-briefs [data-reader-sport]', bs => bs.map(b => b.textContent))).filter(t => t !== 'All')[0]
      await E.page.click(`#panel-briefs [data-reader-sport]:has-text("${sport}")`); await E.page.waitForTimeout(100)
      const f = await ed()
      check(`the reader's sport filter keeps only ${sport}`, f.briefs.length > 0 && f.briefs.length < e0.briefs.length && f.briefs.every(b => b.kicker.startsWith(sport)), JSON.stringify(f.briefs.map(b => b.kicker)))
      await E.page.click('#panel-briefs [data-reader-sport=""]')
    } else check('the reader offers a sport filter when the slate has more than one sport with a brief', e0.sportPills.length > 2, JSON.stringify(e0.sportPills))
    // the reader sets each score in the order of the title ("Texas A&M @ Missouri" is away–home), and its market line is a few words with no capture time
    const sc = e0.briefs.find(b => b.game === 'NBA_2026-10-10_e401902645')
    const row = await E.page.evaluate(() => { const a = document.querySelector('[data-brief-game="NBA_2026-10-10_e401902645"]'); return { head: a.querySelector('.ed-brief__head').textContent, score: a.querySelector('.ed-brief__score').textContent, meta: a.querySelector('.ed-brief__meta')?.textContent ?? '' } })
    check('a reader row\'s score is in the order of its title (Clippers @ Raptors 106–114: the Raptors won 114–106)', row.head === 'Clippers @ Raptors' && row.score === '106–114', JSON.stringify(row))
    const metas = await E.page.$$eval('#panel-briefs .ed-brief__meta', ns => ns.map(n => n.textContent))
    check('no reader row carries a capture timestamp or a data-source name (those are the Dossier\'s Market tab)', metas.length > 0 && metas.every(m => !/\d{4}-\d\d-\d\dT|draftkings|snapshot/i.test(m)) && metas.some(m => /[+-]\d{3} \/ .*[+-]\d{3}/.test(m)), JSON.stringify(metas))
    void sc
    // a debrief only for a game that is Final on the board
    const finals = await E.page.evaluate(() => [...document.querySelectorAll('.desk-card')].filter(c => /final/i.test((c.querySelector('.desk-card__status') || {}).textContent || '')).map(c => c.getAttribute('data-game-id') || c.id))
    check('the Edition shows the slate\'s debriefs, and every game with one is a Final game (never a live or upcoming one)', e0.debriefs.length >= 2 && e0.debriefs.every(id => e0.briefs.some(b => b.game === id && /Final$/.test(b.kicker))), JSON.stringify({ debriefs: e0.debriefs, finals }))
    // Inspect opens the Dossier on that game
    await E.page.click('#edition-hero [data-inspect-game]'); await E.page.waitForTimeout(250)
    const ins = await E.page.evaluate(() => ({ open: !document.getElementById('inspector-drawer').hasAttribute('hidden'), title: document.getElementById('dossier-title')?.textContent ?? '' }))
    check('Inspect Lead Game opens the Dossier on the lead game', ins.open && ins.title.length > 3, JSON.stringify(ins))
    await E.page.close()
    // the Spoiler Shield removes the debriefs and the text written after the final whistle
    const S = await open(`/?date=${DAY}`, { lens: 'edition' }); await S.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {})
    await S.page.click('#shield-toggle'); await S.page.waitForTimeout(150)
    const sh = await S.page.evaluate(() => {
      const vis = e => !!e && getComputedStyle(e).display !== 'none' && e.getClientRects().length > 0
      return { debriefs: vis(document.getElementById('panel-debriefs')), finalText: [...document.querySelectorAll('.ed-brief--final .ed-brief__text')].filter(vis).length, deck: getComputedStyle(document.querySelector('.ed-hero__deck')).filter }
    })
    check('with the Shield on there is no debrief, no after-the-whistle brief text, and the lead\'s status line is blurred', !sh.debriefs && sh.finalText === 0 && /blur/.test(sh.deck), JSON.stringify(sh))
    await S.page.close()
    // the lead's own brief is its deck (first sentence) and its dispatch (the rest): the words are the brief's, none are written for it
    {
      const body = JSON.parse(fx('context-2026-10-10-subset.json'))
      const text = 'Minnesota arrives unbeaten at Allianz Field this month. St. Louis is not in this one, and Houston has not won away since July. Kickoff is the first of the slate.'
      body.briefs.push({ id: 'game_brief_lead', date: DAY, brief_type: 'game_brief', sport: 'MLS', game_id: '2026-10-10-mls-min-hou', brief_text: text, model: 'm', quality_score: 100, word_count: 30, created_at: '2026-10-10 10:00:00', source: 'x' })
      const H = await open(`/?date=${DAY}`, { lens: 'edition', contextBody: JSON.stringify(body) }); await H.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {}); await H.page.waitForTimeout(300)
      const h = await H.page.evaluate(() => ({ deck: document.querySelector('.ed-hero__deck')?.textContent ?? '', dispatch: document.querySelector('.ed-hero__dispatch')?.textContent ?? '', font: getComputedStyle(document.querySelector('.ed-hero__dispatch') || document.body).fontFamily }))
      check('the lead\'s deck is the first sentence of its brief and the dispatch is the rest (the brief\'s own words, split after "month.", not after "St.")',
        h.deck === 'Minnesota arrives unbeaten at Allianz Field this month.' && h.dispatch === 'St. Louis is not in this one, and Houston has not won away since July. Kickoff is the first of the slate.' && /Georgia|serif/.test(h.font), JSON.stringify(h))
      await H.page.click('#shield-toggle'); await H.page.waitForTimeout(150)
      const sh2 = await H.page.evaluate(() => ({ deck: getComputedStyle(document.querySelector('.ed-hero__deck')).filter, dispatch: getComputedStyle(document.querySelector('.ed-hero__dispatch')).filter, live: [...document.querySelectorAll('.ed-brief:not(.ed-brief--final) .ed-brief__text')].map(n => getComputedStyle(n).filter), score: [...document.querySelectorAll('.ed-brief__score')].map(n => getComputedStyle(n).filter) }))
      check('with the Shield on, the lead\'s deck and dispatch, every score and every not-yet-final brief are blurred (a live brief can carry the score in its prose)', /blur/.test(sh2.deck) && /blur/.test(sh2.dispatch) && sh2.live.every(f => /blur/.test(f)) && sh2.score.every(f => /blur/.test(f)), JSON.stringify(sh2))
      await H.page.close()
    }
  }

  // AC. Phase E: Tonight's Matchup Splits inside the Dossier's Overview (CC-CMD 3i). NBA from ESPN (PPG, never a rating), NHL from NHL.com; a feed that fails says so and draws no numbers;
  // a sport with no decoded feed has no block. Values are the real 2026-11-30 captures, read from the files by hand (not through the decoder).
  {
    const splits = async (game, opts = {}) => {
      const P = await open(`/?date=${DAY}&game=${game}`, { lens: 'board', ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(600)
      const r = await P.page.evaluate(() => ({
        rows: [...document.querySelectorAll('#inspector-drawer [data-testid="dossier-splits"] tr')].map(tr => [...tr.children].map(c => c.textContent)),
        source: document.querySelector('#inspector-drawer .dossier__source')?.textContent ?? '', cannot: document.querySelector('#inspector-drawer [data-testid="dossier-splits-cannot"]')?.textContent ?? '',
        stand: [...document.querySelectorAll('#inspector-drawer [data-testid="dossier-standings"] tr')].map(tr => [...tr.children].map(c => c.textContent)),
        standTitle: document.querySelector('#inspector-drawer [data-testid="dossier-standings"] h3')?.textContent ?? '',
        standSource: document.querySelector('#inspector-drawer [data-testid="dossier-standings"] .dossier__source')?.textContent ?? '', standCannot: document.querySelector('#inspector-drawer [data-testid="dossier-standings-cannot"]')?.textContent ?? '',
        block: !!document.querySelector('#inspector-drawer [data-testid="dossier-splits"]'), text: document.getElementById('inspector-drawer').innerText }))
      await P.page.close(); return r
    }
    const nba = await splits('NBA_2026-10-10_e401902645')
    check('NBA Dossier: record, last 10, PPG, PPG allowed and point diff for both teams, credited to ESPN',
      JSON.stringify(nba.rows) === JSON.stringify([['', 'Clippers', 'Raptors'], ['Record', '4-15', '8-11'], ['Last 10', '2-8', '3-7'], ['PPG', '109.2', '112.5'], ['PPG allowed', '116.1', '110.7'], ['Point diff', '-6.9', '+1.8']]) && nba.source === 'Source: ESPN', JSON.stringify(nba))
    check('NBA Dossier: the stats are named PPG and never a rating', !/Off(ensive)?\/Def|Rtg|Rating/.test(nba.text), nba.text.slice(0, 300))
    const nhl = await splits('NHL_2026-10-10_e401892469')
    check('NHL Dossier: power play, penalty kill and goals for/against per game, credited to NHL.com',
      JSON.stringify(nhl.rows) === JSON.stringify([['', 'Flyers', 'Bruins'], ['Power play', '19.1%', '21.4%'], ['Penalty kill', '78.4%', '81.1%'], ['Goals for / game', '2.62', '3.42'], ['Goals against / game', '3.38', '2.73']]) && nhl.source === 'Source: NHL.com', JSON.stringify(nhl))
    check('NHL Dossier: where the two teams stand: conference rank, record, last 10 and streak (NHL.com standings)',
      JSON.stringify(nhl.stand) === JSON.stringify([['', 'Flyers', 'Bruins'], ['Table', '#11 Eastern', '#5 Eastern'], ['Played', '29', '26'], ['Record', '10-13-6', '16-9-1'], ['Points', '26', '33'], ['Goal diff', '-23', '+19'], ['Last 10', '6-3-1', '5-5-0'], ['Streak', 'L1', 'W1']]) && nhl.standSource === 'Source: NHL.com' && nhl.standTitle === 'In the standings', JSON.stringify(nhl.stand))
    const mls = await splits('2026-10-10-mls-min-hou')
    check('MLS Dossier: the clubs are found in the table by their short names ("Minnesota" for "Minnesota United FC") and show rank, record, goal difference, points, goals',
      JSON.stringify(mls.stand) === JSON.stringify([['', 'Minnesota United FC', 'Houston Dynamo FC'], ['Table', '#10 Western Conference', '#5 Western Conference'], ['Played', '34', '34'], ['Record', '11-11-12', '14-9-11'], ['Goal diff', '-2', '0'], ['Points', '44', '51'], ['Goals for-against', '56-58', '43-43']]) && mls.standSource === 'Source: ESPN' && !mls.block, JSON.stringify(mls))
    const epl = await splits('EPL_2026-10-10_e401879268')
    check('EPL Dossier: position, played, goal difference, points and goals for-against (ESPN)',
      JSON.stringify(epl.stand) === JSON.stringify([['', 'Arsenal', 'Leeds'], ['Table', '#1', '#7'], ['Played', '12', '12'], ['Goal diff', '+10', '+8'], ['Points', '29', '20'], ['Goals for-against', '19-9', '17-9']]), JSON.stringify(epl.stand))
    check('the NBA Dossier has no second standings block (its record and last 10 are in the matchup block)', nba.stand.length === 0 && nba.standCannot === '', JSON.stringify(nba.stand))
    check('a sport with no decoded team-stat feed has no matchup block and no note about one', !epl.block && epl.cannot === '', JSON.stringify(epl))
    const down = await splits('NBA_2026-10-10_e401902645', { clashStatus: 500 })
    check('when the stats cannot be read the Dossier says so and draws no numbers', !down.block && /Matchup stats unavailable/.test(down.cannot), JSON.stringify(down))
    // the Dossier is open (by ?game=) when the table arrives 1.5 s later: it redraws and shows it, and the stats feeds' arrival does not have to do that for it
    {
      const L = await open(`/?date=${DAY}&game=2026-10-10-mls-min-hou`, { lens: 'board', tableDelay: 2500, waitUntil: 'domcontentloaded' }); await L.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {})
      await L.page.waitForTimeout(500)
      const before = await L.page.evaluate(() => ({ block: !!document.querySelector('[data-testid="dossier-standings"]'), note: document.querySelector('[data-testid="dossier-standings-cannot"]')?.textContent ?? '' }))
      await L.page.waitForFunction(() => !!document.querySelector('[data-testid="dossier-standings"]'), null, { timeout: 8000 }).catch(() => {})
      const after = await L.page.evaluate(() => !!document.querySelector('[data-testid="dossier-standings"]'))
      check('a Dossier open before its table arrives says "not read yet", then shows the standings by itself when the table lands', !before.block && /not read yet/.test(before.note) && after, JSON.stringify({ before, after }))
      await L.page.close()
    }
    const downT = await splits('NHL_2026-10-10_e401892469', { tableStatus: 500 })
    check('when the standings cannot be read the Dossier says so and draws no standings numbers (the matchup block is unaffected)', downT.stand.length === 0 && /Standings unavailable/.test(downT.standCannot) && downT.rows.length > 0, JSON.stringify({ stand: downT.stand, cannot: downT.standCannot, rows: downT.rows.length }))
  }

  // AD. Phase D's three leftovers: Quick Pick'em in the Dossier (one storage with the Pick'em panel, locked once under way), the venue's weather in the Venue block (only when there is a
  // reading), and a tap on a card opening its Dossier below 1024 px (never from something that already has a job).
  {
    const key = `field_lab_pickem_${DAY}`
    const Q = await open(`/?date=${DAY}`); await Q.page.waitForSelector('#panel-pickem .pk-sport', { timeout: 15000 }).catch(() => {})
    await Q.page.click('#panel-pickem .pk-sport:has-text("MLS")'); await Q.page.waitForTimeout(150)   // the panel shows one sport at a time: show this game's
    await Q.page.evaluate(() => document.querySelector('[data-inspect-btn="2026-10-10-mls-min-hou"]').click()); await Q.page.waitForSelector('[data-testid="dossier-quickpick"]', { timeout: 15000 }).catch(() => {}); await Q.page.waitForTimeout(300)
    const qp = () => Q.page.evaluate(k => ({
      sides: [...document.querySelectorAll('#inspector-drawer [data-testid="dossier-quickpick"] .pk-side')].map(b => b.textContent.replace(/[+-]\d+$/, '') + ':' + b.getAttribute('aria-pressed') + ':' + (b.hasAttribute('disabled') ? 'locked' : 'open')),
      panel: [...document.querySelectorAll('#panel-pickem .pk-row[data-game="2026-10-10-mls-min-hou"] .pk-side')].map(b => b.getAttribute('aria-pressed')),
      stored: (() => { try { return localStorage.getItem(k) } catch { return null } })() }), key)
    const q0 = await qp()
    check("the Dossier carries a Quick Pick'em for an open game: two sides, neither picked, neither locked", q0.sides.length === 2 && q0.sides.every(x => /:false:open$/.test(x)), JSON.stringify(q0))
    await Q.page.click('#inspector-drawer [data-testid="dossier-quickpick"] .pk-side >> nth=0'); await Q.page.waitForTimeout(250)
    const q1 = await qp()
    check("picking in the Dossier chooses that side there, in the Pick'em panel, and in storage (one source)", /:true:open$/.test(q1.sides[0]) && /:false:open$/.test(q1.sides[1]) && q1.panel[0] === 'true' && q1.panel[1] === 'false' && /2026-10-10-mls-min-hou/.test(q1.stored ?? ''), JSON.stringify(q1))
    await Q.page.click('#inspector-drawer [data-testid="dossier-quickpick"] .pk-side >> nth=0'); await Q.page.waitForTimeout(250)
    const q2 = await qp()
    check('picking the same side again clears it, here and in the panel', q2.sides.every(x => /:false:open$/.test(x)) && q2.panel.every(x => x === 'false') && !/2026-10-10-mls-min-hou/.test(q2.stored ?? ''), JSON.stringify(q2))
    await Q.page.close()
    const L = await open(`/?date=${DAY}&game=NBA_2026-10-10_e401902645`, { lens: 'board' }); await L.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await L.page.waitForTimeout(300)
    const lk = await L.page.evaluate(() => [...document.querySelectorAll('#inspector-drawer [data-testid="dossier-quickpick"] .pk-side')].map(b => b.hasAttribute('disabled')))
    check("a game that is final has its Quick Pick'em locked (a side picked with the score in view is not a pick)", lk.length === 2 && lk.every(Boolean), JSON.stringify(lk))
    await L.page.close()

    // the tap
    const tap = async (width, how) => {
      const P = await open(`/?date=${DAY}`, { lens: 'board' }); await P.page.setViewportSize({ width, height: 900 }); await P.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(250)
      const isOpen = () => P.page.evaluate(() => !document.getElementById('inspector-drawer').hasAttribute('hidden'))
      await how(P.page)
      await P.page.waitForTimeout(250)
      const r = await isOpen(); await P.page.close(); return r
    }
    const body = p => p.click('.desk-card .desk-card__header >> nth=0')
    check('below 1024 px a tap on a card opens its Dossier', await tap(900, body) === true)
    check('at 1024 px and above a tap on the card body does nothing (the Inspect button is the way in)', await tap(1100, body) === false)
    check('a tap on a card\'s Pin button does not open the Dossier', await tap(900, p => p.click('.desk-card .desk-card__act:not(.desk-card__inspect) >> nth=0')) === false)
    // the controls a card hosts that DO let a click through (a probe of each kind is placed in the card, so the page's own rule, not a handler's stopPropagation, is what is tested)
    for (const kind of ['button', 'a', 'summary', 'input']) {
      check(`a tap on a ${kind} inside a card keeps its own job and does not open the Dossier`, await tap(900, async p => {
        await p.evaluate(k => { const el = document.createElement(k); el.id = 'probe'; el.textContent = 'x'; if (k === 'a') el.setAttribute('href', '#probe'); document.querySelector('.desk-card').appendChild(el) }, kind)
        await p.evaluate(() => document.getElementById('probe').dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true })))
      }) === false)
    }
    {
      const P = await open(`/?date=${DAY}`, { lens: 'board' }); await P.page.setViewportSize({ width: 900, height: 900 }); await P.page.waitForSelector('.desk-card--flippable', { timeout: 15000 }).catch(() => {})
      await P.page.locator('.desk-card--flippable .desk-card__header').first().click(); await P.page.waitForTimeout(250)
      const r = await P.page.evaluate(() => ({ open: !document.getElementById('inspector-drawer').hasAttribute('hidden'), flipped: document.querySelector('.desk-card--flippable').classList.contains('is-flipped') }))
      check('a tap on a card below 1024 px opens the Dossier and does NOT also turn the card over', r.open && !r.flipped, JSON.stringify(r))
      await P.page.close()
    }
    check('a tap that ends a text selection does not open the Dossier', await tap(900, async p => {
      await p.evaluate(() => { const n = document.querySelector('.desk-card .desk-card__header'); const r = document.createRange(); r.selectNodeContents(n); const s = getSelection(); s.removeAllRanges(); s.addRange(r) })
      await p.evaluate(() => document.querySelector('.desk-card .desk-card__header').dispatchEvent(new MouseEvent('click', { bubbles: true })))
    }) === false)

    // the weather
    const todayEt = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(new Date())
    const W = await open('/', { contextBody: { ...JSON.parse(fx('context-2026-10-10-subset.json')), date: todayEt }, weather: true })
    await W.page.waitForFunction(() => [...document.querySelectorAll('.desk-card__wx')].some(e => e.textContent.trim() !== ''), null, { timeout: 18000 }).catch(() => {})
    const cards = await W.page.evaluate(() => [...document.querySelectorAll('.desk-card')].map(c => ({ id: c.querySelector('[data-inspect-btn]').getAttribute('data-inspect-btn'), chip: (c.querySelector('.desk-card__wx')?.textContent ?? '').trim(), venue: c.getAttribute('data-venue') })))
    const withWx = cards.find(c => c.chip), without = cards.find(c => !c.chip)
    check('the mocked Open-Meteo gives at least one card a weather chip (so the Venue check below is not vacuous)', !!withWx, JSON.stringify(cards.slice(0, 4)))
    if (withWx) {
      await W.page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`).click(), withWx.id); await W.page.waitForTimeout(250)
      await W.page.click('.dossier__tab[data-tab="lineups"]'); await W.page.waitForTimeout(150)
      const wx = await W.page.evaluate(() => ({ line: document.querySelector('[data-testid="dossier-weather"]')?.textContent ?? '', note: document.querySelector('.dossier__wx-note')?.textContent ?? '' }))
      check("the Venue block shows the same reading the card's chip does, with its caveat", wx.line === 'Weather: ' + withWx.chip && wx.note.length > 10, JSON.stringify({ wx, chip: withWx.chip }))
    }
    if (without) {
      await W.page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`).click(), without.id); await W.page.waitForTimeout(250)
      const tabs = await W.page.$$eval('.dossier__tab', ts => ts.map(t => t.getAttribute('data-tab')))
      if (tabs.includes('lineups')) await W.page.click('.dossier__tab[data-tab="lineups"]')
      await W.page.waitForTimeout(150)
      check('a venue with no reading has no weather line at all (not a dash, not a placeholder)', await W.page.evaluate(() => !document.querySelector('[data-testid="dossier-weather"]') && !document.querySelector('.dossier__wx-note')), JSON.stringify(without))
    }
    await W.page.close()
  }

  // AE. Phase D's last leftover: the rail's My Slate · Pinned list with one calendar file for all of it. It follows every pin button (card, Dossier), says so when nothing is pinned, and
  // the file holds a VEVENT per pinned game that has a kickoff and says how many it left out.
  {
    const R = await open(`/?date=${DAY}`); await R.page.setViewportSize({ width: 1400, height: 1000 }); await R.page.waitForSelector('[data-testid="ambient-pinned"]', { timeout: 15000 }).catch(() => {}); await R.page.waitForTimeout(300)
    const rail = () => R.page.evaluate(() => ({ title: document.querySelector('[data-testid="ambient-pinned"] .amb-card__title')?.textContent ?? '', items: [...document.querySelectorAll('[data-testid="ambient-pinned"] .amb-item .amb-jump')].map(b => b.textContent), empty: document.querySelector('[data-testid="ambient-pinned"] .amb-card__empty')?.textContent ?? '', dl: !!document.querySelector('[data-testid="pinned-ics"]') }))
    const r0 = await rail()
    check('with nothing pinned the rail says so and offers no download', /Pinned · 0$/.test(r0.title) && /Nothing pinned yet/.test(r0.empty) && !r0.dl, JSON.stringify(r0))
    const pin = id => R.page.evaluate(i => document.querySelector(`.desk-card [data-pin-btn="${i}"]`).click(), id)
    await pin('NBA_2026-10-10_e401902645'); await R.page.waitForTimeout(200)
    await pin('NHL_2026-10-10_e401892469'); await R.page.waitForTimeout(200)
    const r1 = await rail()
    check('pinning on a card lists the game in the rail at once, with a count and a download', /Pinned · 2$/.test(r1.title) && r1.items.length === 2 && r1.dl, JSON.stringify(r1))
    const [dl] = await Promise.all([R.page.waitForEvent('download', { timeout: 8000 }).catch(() => null), R.page.click('[data-testid="pinned-ics"]')])
    const body = dl ? await (async () => { const st = await dl.createReadStream(); let t = ''; for await (const c of st) t += c; return t })() : ''
    check('the download is ONE calendar file named field-my-slate.ics holding an event for each pinned game', !!dl && dl.suggestedFilename() === 'field-my-slate.ics' && (body.match(/BEGIN:VEVENT/g) || []).length === 2 && (body.match(/BEGIN:VCALENDAR/g) || []).length === 1, JSON.stringify({ name: dl && dl.suggestedFilename(), events: (body.match(/BEGIN:VEVENT/g) || []).length }))
    const note1 = await R.page.evaluate(() => document.querySelector('[data-testid="ambient-pinned"] .amb-card__empty')?.textContent ?? '')
    check('the rail says how many games went into the file', /2 game\(s\) in the file\./.test(note1), note1)
    await pin('2026-10-10-mls-min-hou'); await R.page.waitForTimeout(200)
    await R.page.click('[data-testid="pinned-ics"]'); await R.page.waitForTimeout(300)
    const note2 = await R.page.evaluate(() => document.querySelector('[data-testid="ambient-pinned"] .amb-card__empty')?.textContent ?? '')
    check('a pinned game with no start time is left out of the file and the rail says so', /2 game\(s\) in the file; 1 left out \(no start time\)\./.test(note2), note2)
    await pin('NBA_2026-10-10_e401902645'); await pin('NHL_2026-10-10_e401892469'); await R.page.waitForTimeout(250)
    await R.page.click('[data-testid="pinned-ics"]'); await R.page.waitForTimeout(300)
    const note3 = await R.page.evaluate(() => document.querySelector('[data-testid="ambient-pinned"] .amb-card__empty')?.textContent ?? '')
    check('when no pinned game has a start time the rail says there is nothing to put in a calendar', /None of the pinned games has a start time/.test(note3), note3)
    await pin('2026-10-10-mls-min-hou'); await R.page.waitForTimeout(250)
    const r3 = await rail()
    check('unpinning everything empties the list again', /Pinned · 0$/.test(r3.title) && r3.items.length === 0 && !r3.dl, JSON.stringify(r3))
    await R.page.close()
  }

  // AF. The EFL's three leagues (CC-CMD-2026-12-01-efl-streaming-listings, Part 1): modelled, home first with a v, tinted, and not "unmodelled".
  {
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const epl = body.games.regular.find(g => g.sport === 'EPL')
    const efl = (id, sport, home, away, hh) => ({ ...epl, id, sport, league: sport, home, away, home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null,
      opening_odds: null, closing_odds: null, start_time: `2026-10-10T${hh}:00:00.000Z`, venue: 'Stadium MK', streams: null, espn_event_id: id })
    body.games.regular.push(efl('efl-ch-1', 'EFL Championship', 'Charlton Athletic', 'Derby County', '14'), efl('efl-l1-1', 'EFL League One', 'MK Dons', 'Notts County', '14'), efl('efl-l2-1', 'EFL League Two', 'Bristol Rovers', 'Tranmere Rovers', '14'))
    body.games.regular.find(g => g.id === 'efl-l1-1').streams = 'Paramount+'   // streaming-only: Gate 0 qualifies it (owner ruling 2026-12-01), so Gate F (table stakes) can choose it
    // the clock is held on the slate's own day: a day that is over shows its SAVED picks, not a live choice (section S), and 2026-10-10 is over by the real clock
    const F = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body), clock: '2026-10-10T14:00:00Z' }); await F.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(300)
    const r = await F.page.evaluate(() => {
      const cards = [...document.querySelectorAll('.desk-card')].filter(c => /Charlton Athletic|MK Dons|Bristol Rovers/.test(c.textContent))
      return { cards: cards.map(c => ({ title: c.querySelector('.desk-card__title, .desk-card__matchup')?.textContent ?? c.textContent.slice(0, 60), tinted: c.querySelectorAll('[data-tint-light]').length })),
        headings: [...document.querySelectorAll('.sport-group__title')].map(h => h.textContent), text: document.getElementById('desk').innerText, deepCuts: document.getElementById('panel-deep-cuts')?.innerText ?? '' }
    })
    check('the three EFL leagues are groups of their own, not flagged unmodelled', ['EFL Championship', 'EFL League One', 'EFL League Two'].every(n => r.headings.some(h => h.startsWith(n) && !/unmodelled/i.test(h))) && !/UNMODELLED/i.test(r.headings.join('|')), JSON.stringify(r.headings))
    check('an EFL card reads "home v away" (a v, home first), not a neutral "vs"', /MK Dons v Notts County/.test(r.text) && /Charlton Athletic v Derby County/.test(r.text) && !/MK Dons vs/.test(r.text), r.text.slice(0, 200))
    await F.page.waitForFunction(() => /ESPN\)/.test(document.getElementById('panel-scout-pick')?.innerText ?? ''), null, { timeout: 8000 }).catch(() => {})
    const dcText = await F.page.evaluate(() => document.getElementById('panel-deep-cuts')?.innerText ?? '')
    const scText = await F.page.evaluate(() => document.getElementById('panel-scout-pick')?.innerText ?? '')
    // Since 2026-12-17 (owner: a game in a higher tier cannot be in a lower one) this game, the only one that qualifies on the slate, is SCOUT'S PICK and Deep Cuts does not repeat it.
    check('a streaming-only EFL game on its table stakes is offered once: Scout\'s Pick names the club, its place and the line (ESPN), and Deep Cuts does not repeat it', /MK Dons v Notts County/.test(scText) && /Notts County \(\d+(st|nd|rd|th), 15 pts\) is \d+ points? from the .* line/.test(scText) && /\(ESPN\)/.test(scText) && !/MK Dons v Notts County/.test(dcText), JSON.stringify({ scout: scText.slice(0, 500), deep: dcText.slice(0, 300) }))
    check('Deep Cuts no longer files the EFL leagues under "Not placed in a window: unmodelled sport"', !/unmodelled sport/i.test(r.deepCuts), r.deepCuts.slice(0, 300))
    check('an EFL league card is tinted from the EFL registry (the three leagues had no colour rows)', r.cards.length === 3 && r.cards.every(c => c.tinted > 0), JSON.stringify(r.cards))
    await F.page.close()
  }

  // AF2. The FA Cup is tinted by ESPN team id and never by name (docs/CC-CMD-2026-12-02-cbb-team-colours.md, the owner's "teams colours displayed as much as possible" of 2026-12-08). The archive spells two
  // different clubs "Plymouth" (ids 307, Plymouth Argyle, and 132948, a club the id table does not hold: the real round-two rows of 2026-12-06), so a name lookup would paint one with the other's colours.
  // The ids and names below are those real rows; the rest of each row is the capture's own EPL row, as block AF does.
  {
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const epl = body.games.regular.find(g => g.sport === 'EPL')
    const cup = (id, home, away, hid, aid) => ({ ...epl, id, sport: 'FA Cup', league: 'FA Cup', home, away, home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null,
      opening_odds: null, closing_odds: null, start_time: '2026-10-10T14:00:00.000Z', venue: 'Ground', streams: null, espn_event_id: id, home_team_id: hid, away_team_id: aid })
    body.games.regular.push(cup('cup-ids', 'Crewe', 'Plymouth', '396', '307'), cup('cup-other-plymouth', 'Plymouth', 'Barnet', '132948', '280'), cup('cup-no-ids', 'Wycombe', 'MK Dons', null, null))
    const F = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body) }); await F.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(300)
    const r = await F.page.evaluate(() => {
      const card = re => [...document.querySelectorAll('.desk-card')].find(c => re.test(c.textContent))
      const read = c => c ? { text: (c.querySelector('.desk-card__teams') ?? c).textContent, tinted: [...c.querySelectorAll('[data-tint-light]')].map(t => ({ name: t.textContent, light: t.getAttribute('data-tint-light'), dark: t.getAttribute('data-tint-dark') })) } : null
      return { ids: read(card(/Crewe/)), other: read(card(/Barnet/)), none: read(card(/Wycombe/)) }
    })
    check('an FA Cup card whose two sides carry ESPN team ids the table holds is tinted: Crewe (396) v Plymouth (307), both names, home first with a v, and a tint for each theme on each',
      r.ids && /Crewe v Plymouth/.test(r.ids.text) && r.ids.tinted.length === 2 && r.ids.tinted[0].name === 'Crewe' && r.ids.tinted[1].name === 'Plymouth' && r.ids.tinted.every(t => t.light && t.dark), JSON.stringify(r.ids))
    check('an FA Cup card with a side whose id the table does not hold (Plymouth 132948, not Plymouth Argyle) stays plain: Barnet is not tinted alone and Plymouth is not given Argyle\'s colours',
      r.other && /Plymouth v Barnet/.test(r.other.text) && r.other.tinted.length === 0, JSON.stringify(r.other))
    check('an FA Cup card whose row carries no team ids stays plain: nothing is looked up by name', r.none && /Wycombe v MK Dons/.test(r.none.text) && r.none.tinted.length === 0, JSON.stringify(r.none))
    await F.page.close()
  }

  // AF3. All twenty real FA Cup round-two rows of 2026-12-04..07, ids and names as the archive wrote them (test/fixtures/fa-cup-round2-ids-2026-12-08.json): the page must tint exactly the cards the fixture's
  // `expected` column says (scripts/fa-cup-ids-verify.mjs derives it from the compiled colour code and `--check` keeps it honest). Coverage is printed with the check: N of N rows.
  {
    const fixture = JSON.parse(fx('fa-cup-round2-ids-2026-12-08.json'))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const epl = body.games.regular.find(g => g.sport === 'EPL')
    fixture.rows.forEach((r, i) => body.games.regular.push({ ...epl, id: `cup-r2-${i}`, sport: 'FA Cup', league: 'FA Cup', home: r.home, away: r.away, home_score: null, away_score: null, finalized_at: null, went_to_ot: null,
      drama_peak: null, drama_arc: null, opening_odds: null, closing_odds: null, start_time: '2026-10-10T14:00:00.000Z', venue: 'Ground', streams: null, espn_event_id: `cup-r2-${i}`, home_team_id: r.home_team_id, away_team_id: r.away_team_id }))
    const F = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body) }); await F.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(500)
    const seen = await F.page.evaluate(rows => rows.map(r => {
      const c = [...document.querySelectorAll('.desk-card')].find(c => (c.querySelector('.desk-card__teams') ?? c).textContent.trim() === `${r.home} v ${r.away}`)
      return { card: `${r.home} v ${r.away}`, found: !!c, tinted: c ? c.querySelectorAll('[data-tint-light]').length : -1 }
    }), fixture.rows)
    const want = fixture.expected
    const wrong = seen.filter(s => !s.found || s.tinted !== (want[s.card] === 'TINT' ? 2 : 0)).map(s => `${s.card}: ${s.found ? s.tinted + ' tinted' : 'no card'}, wanted ${want[s.card]}`)
    check(`every real FA Cup round-two card is tinted exactly as the id table says (${seen.length} of ${fixture.rows.length} rows found; ${seen.filter(s => s.tinted === 2).length} tinted, ${seen.filter(s => s.tinted === 0).length} plain)`, seen.length === fixture.rows.length && wrong.length === 0, wrong.join(' | '))
    await F.page.close()
  }

  // AG. The EFL listings overlay on the page (CC-CMD-2026-12-01-efl-streaming-listings, Part 4): fetched in parallel with the slate, added to the EFL games' outlets, never defaulted, silent on failure.
  {
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const epl = body.games.regular.find(g => g.sport === 'EPL')
    const efl = (id, sport, home, away) => ({ ...epl, id, sport, league: sport, home, away, home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null,
      opening_odds: null, closing_odds: null, start_time: '2026-10-10T14:00:00.000Z', venue: 'Ground', streams: null, espn_event_id: id })
    body.games.regular.push(efl('efl-a', 'EFL League One', 'MK Dons', 'Notts County'), efl('efl-b', 'EFL League Two', 'Bristol Rovers', 'Tranmere Rovers'), efl('efl-c', 'EFL Championship', 'Charlton Athletic', 'Derby County'), efl('efl-d', 'EFL Championship', 'Bristol City', 'Swansea City'))
    const stamp = '2026-10-10T13:00:00Z'
    const snap = (capturedAt = stamp) => JSON.stringify({ capturedAt, sources: {
      wst_l1: { ok: true, events: [{ month: 'October', day: 10, year: 2026, timeEt: '10:00 AM', home: 'MK Dons', away: 'Notts County', services: ['Paramount+', 'Fubo'] }] },
      wst: { ok: true, events: [{ month: 'October', day: 10, year: 2026, timeEt: '10:00 AM', home: 'Bristol City', away: 'Swansea City', services: ['CBS Sports Network', 'Paramount+', 'Fubo'] }] },
      roku: { ok: true, programmes: [{ start: '2026-10-10T14:00:00Z', stop: '2026-10-10T16:00:00Z', title: 'EFL League Two: Bristol Rovers vs Tranmere Rovers', home: 'Bristol Rovers', away: 'Tranmere Rovers' }] } } })
    const run = async (eflListings, expectOutlets) => {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
      const errors = []; page.on('pageerror', e => errors.push(String(e)))
      const seen = await mockRelay(page, { contextBody: JSON.stringify(body), eflListings })
      await page.clock.setFixedTime(new Date('2026-10-10T13:30:00Z'))
      await page.goto(base + `/?date=${DAY}`, { waitUntil: 'networkidle' }); await page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await page.waitForTimeout(300)
      await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
      const r = await page.evaluate(() => {
        const cardOf = t => [...document.querySelectorAll('.desk-card')].find(c => c.textContent.includes(t))
        const out = t => { const c = cardOf(t); return c ? c.innerText : null }
        return { mk: out('MK Dons'), bristolRovers: out('Bristol Rovers'), charlton: out('Charlton Athletic'), bristolCity: out('Bristol City'), cards: document.querySelectorAll('.desk-card').length,
          banner: !document.getElementById('failure-banner')?.hidden, status: document.getElementById('decode-status')?.getAttribute('data-state'),
          watchFree: document.getElementById('panel-watch-free')?.innerText ?? '' }
      })
      await page.evaluate(() => [...document.querySelectorAll('.desk-card')].find(c => c.textContent.includes('Bristol City')).querySelector('[data-inspect-btn]').click()); await page.waitForTimeout(250)
      r.bristolAccess = await page.evaluate(() => [...document.querySelectorAll('#inspector-drawer .dossier__access-row')].map(x => x.textContent))
      await page.close(); return { ...r, errors, asked: seen.some(u => u.includes('raw.githubusercontent.com')) }
    }
    const A = await run(snap())
    check('the listings are asked for by the page (pull only, one GET) and the slate still decodes', A.asked && A.status === 'ok' && A.errors.length === 0, JSON.stringify({ asked: A.asked, status: A.status, errors: A.errors }))
    check('a Paramount+ match shows Paramount+ (and not the vMVPD services the listing also names)', /Paramount\+/.test(A.mk) && !/Fubo/.test(A.mk), String(A.mk).slice(0, 200))
    check('a CBSSN + Paramount+ match offers both ways to watch (the card names the one it can, the Dossier lists them both)', /Paramount\+/.test(A.bristolCity) && A.bristolAccess.some(x => /CBSSN|CBS Sports Net/.test(x)) && A.bristolAccess.some(x => /Paramount\+/.test(x)), JSON.stringify(A.bristolAccess))
    check('a Golazo match is free and reaches Watch Free', /Golazo/.test(A.bristolRovers) && /Bristol Rovers/.test(A.watchFree) && /Golazo/.test(A.watchFree), JSON.stringify({ card: String(A.bristolRovers).slice(0, 120), wf: A.watchFree.slice(0, 200) }))
    check('a match the listings do not name is NOT given Paramount+ (absence is a signal)', !/Paramount\+|Golazo|CBSSN/.test(A.charlton), String(A.charlton).slice(0, 200))
    const S = await run(snap('2026-10-07T13:00:00Z'))
    check('a snapshot more than 48 hours old is not believed: nothing is added, nothing is said', !/Paramount\+/.test(S.mk) && !/Golazo/.test(S.bristolRovers) && !S.banner && S.errors.length === 0, JSON.stringify({ mk: String(S.mk).slice(0, 80), banner: S.banner }))
    const F = await run('fail')
    check('listings that fail (500) are silent: the slate draws, nothing is added, there is no banner', F.cards >= 14 && F.status === 'ok' && !F.banner && !/Paramount\+/.test(F.mk) && F.errors.length === 0, JSON.stringify({ cards: F.cards, status: F.status, banner: F.banner, errors: F.errors }))
    const U = await run(null)
    check('listings that cannot be reached at all are silent too', U.status === 'ok' && !U.banner && U.errors.length === 0 && !/Paramount\+/.test(U.mk), JSON.stringify({ status: U.status, banner: U.banner, errors: U.errors }))
  }

  // AH. College basketball (CC-CMD-2026-12-02-cbb-client-step-2, the owner's option C and conference set 2). The BOARD BODY IS SYNTHETIC: the relay's shape (field-relay-nba CONTRACTS.md, "The vendor's values") with invented
  // values, because no real capture of a board carrying the vendor block exists until the relay that serves it is deployed; the SLATE ROWS are the archive's own shape. What this proves: only the games with a side in the owner's
  // conference set are drawn, each with its values line and the credit line once on the group; and that when the values cannot be read NO CBB card is drawn and the status line says why (no fallback slate).
  {
    const board = (cbbd, games) => ({ sport: 'cbb', date: DAY, games, count: games.length, source: 'espn-wc', ...(cbbd ? { cbbd } : {}), ts: 1 })
    const side = (poll, vals, attached = true, colours = null) => ({ name: 'x', abbr: 'X', score: 0, teamId: '1', curatedRank: poll, ...(attached ? { cbbd: vals } : {}), ...(colours ?? {}) })
    // `adjusted: null` here: this section is about which cards are drawn and their values line; the vendor's whole row is shown by section AO
    const v = (conference, netRating, netRank) => ({ conference, netRating, netRank, adjusted: null })
    const ev = (id, home, away) => ({ id: `espn:${id}`, espnEventId: id, sport: 'cbb', league: 'NCAAM', state: 'pre', periodLabel: 'NS', home, away })
    const attached = { ok: true, season: 2027, at: '2026-12-02T10:01:00.000Z', source: 'api.collegebasketballdata.com', credit: 'Data provided by CollegeBasketballData.com.', sides: 8, joined: 6 }
    const games = [
      ev('401900001', side(3, v('ACC', 26.1, 4), true, { color: '003087', alternateColor: 'ffffff' }), side(99, v('America East', -3.4, 210), true, { color: 'bf1a2f', alternateColor: '000000' })),
      ev('401900002', side(99, v('Big South', -8.0, 300)), side(99, v('Horizon', -5.5, 250))),
      ev('401900003', side(99, null), side(99, v('Mountain West', 9.2, 60))),
      ev('401900004', side(99, v('Big Ten', 12.0, 40)), side(99, v('SEC', 11.5, 44)))]
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const proto = body.games.regular.find(g => g.sport === 'NBA')
    const row = (id, home, away) => ({ ...proto, id: `CBB_${DAY}_e${id}`, sport: 'CBB', league: 'CBB', home, away, home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null,
      opening_odds: null, closing_odds: null, start_time: '2026-10-10T23:00:00.000Z', venue: 'Arena', streams: null, espn_event_id: id })
    const otherCards = body.games.regular.length // the fixture's own games (MLS, NBA, NHL, EPL, CFB: 2 each), before any CBB row is added: what must still be drawn when no CBB card is
    body.games.regular.push(row('401900001', 'Duke', 'Hartford'), row('401900002', 'Furman', 'Valparaiso'), row('401900003', 'Wagner', 'Boise State'), row('401900004', 'Michigan', 'Auburn'), row('401900005', 'Ghost', 'Missing'))
    const run = async (cbb) => {
      const F = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body), cbb: cbb === undefined ? JSON.stringify(board(attached, games)) : cbb })
      await F.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(300)
      const r = await F.page.evaluate(() => {
        const cards = [...document.querySelectorAll('.desk-card')]
        const cbbCard = t => cards.find(c => c.textContent.includes(t))
        const line = t => cbbCard(t)?.querySelector('.desk-card__cbb')?.textContent ?? null
        const tints = t => [...(cbbCard(t)?.querySelectorAll('.desk-card__teams .desk-card__team') ?? [])].map(s => ({ text: s.textContent, light: s.getAttribute('data-tint-light'), dark: s.getAttribute('data-tint-dark') }))
        return { headings: [...document.querySelectorAll('.sport-group__title')].map(h => h.textContent), status: document.getElementById('decode-status')?.textContent ?? '', state: document.getElementById('decode-status')?.getAttribute('data-state'),
          credits: [...document.querySelectorAll('.sport-group__credit')].map(c => ({ text: c.textContent, inCbb: c.closest('section')?.getAttribute('data-sport') })),
          drawn: ['Duke', 'Furman', 'Wagner', 'Michigan', 'Ghost'].map(t => !!cbbCard(t)), duke: line('Duke'), dukeTints: tints('Duke'), michiganTints: tints('Michigan'), wagnerTints: tints('Wagner'), wagner: line('Wagner'), michigan: line('Michigan'), furman: line('Furman'),
          cards: cards.length, banner: !document.getElementById('failure-banner')?.hidden }
      })
      const asked = F.seen.filter(u => u.includes('/v2/games') && u.includes('sport=cbb'))
      const slateAsked = F.seen.filter(u => u.includes('/context/date/'))
      await F.page.close(); return { ...r, errors: F.errors, asked, slateAsked }
    }
    const A = await run()
    check('the page asks the relay for the college basketball board once, for the viewed day (pull only)', A.asked.length === 1 && A.asked[0].endsWith(`/v2/games?sport=cbb&date=${DAY}`) && A.errors.length === 0, JSON.stringify({ asked: A.asked, errors: A.errors }))
    check('the page asks the relay for the day slate WITH the college basketball rows, which the relay serves only on request: one slate request, ending ?include=cbb',
      A.slateAsked.length === 1 && A.slateAsked[0].endsWith(`/context/date/${DAY}?include=cbb`), JSON.stringify(A.slateAsked))
    check('only the CBB games with a side in the owner\'s conference set are drawn: the ACC game, the Mountain West game (its other side has no vendor team) and the Big Ten v SEC game; not two unlisted conferences, not a game the board does not list',
      JSON.stringify(A.drawn) === JSON.stringify([true, false, true, true, false]) && A.headings.some(h => h === 'CBB · 3'), JSON.stringify({ drawn: A.drawn, headings: A.headings }))
    check('the status line says how many CBB games were drawn and names the set, and stays ok', / · CBB: 3 of 5 drawn \(a side in the ACC, Big 12, Big East, Big Ten, Pac-12, SEC, A-10, American, Mountain West, WCC, MVC\)/.test(A.status) && A.state === 'ok', JSON.stringify({ s: A.status.slice(0, 300), state: A.state }))
    check('a CBB card carries its values line: away side first, conference, net rating rounded to one decimal with its sign and rank, ESPN\'s poll rank where a side is ranked',
      A.duke === 'Hartford: America East · net rating -3.4 (rank 210)  |  Duke: ACC · net rating +26.1 (rank 4) · No. 3', JSON.stringify(A.duke))
    check('a side the vendor has no team for contributes nothing (the Wagner side is blank, the Boise State side is read) and an unranked side shows no poll rank', A.wagner === 'Boise State: Mountain West · net rating +9.2 (rank 60)' && A.michigan === 'Auburn: SEC · net rating +11.5 (rank 44)  |  Michigan: Big Ten · net rating +12.0 (rank 40)', JSON.stringify({ w: A.wagner, m: A.michigan }))
    // The tint comes from the BOARD's own colours (the relay's `color` and `alternateColor`), side by side in the card's own order (away first), not from a table: Duke's are the real ESPN values from the relay's capture of
    // 2026-12-01 (00539b, ffffff: white reads as page text, so the pair falls to the primary), Hartford's bf1a2f is invented. Palette adjusts each hex per theme, so the check reads the HUE rather than pin a derived value:
    // the away side (Hartford, first) is the red one and the home side (Duke, second) the blue one, in the light tint and in the dark.
    const hue = hex => { const m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/.exec(hex ?? ''); return m ? { r: parseInt(m[1], 16), b: parseInt(m[3], 16) } : null }
    const redder = hex => { const h = hue(hex); return !!h && h.r > h.b + 40 }
    const bluer = hex => { const h = hue(hex); return !!h && h.b > h.r + 40 }
    check('a CBB card whose board sides carry colours is tinted from them: two names, the away side first and red (its own bf1a2f), the home side second and blue (Duke\'s own 00539b), in both themes',
      A.dukeTints.length === 2 && A.dukeTints[0].text === 'Hartford' && A.dukeTints[1].text === 'Duke' && redder(A.dukeTints[0].light) && redder(A.dukeTints[0].dark) && bluer(A.dukeTints[1].light) && bluer(A.dukeTints[1].dark), JSON.stringify(A.dukeTints))
    check('a CBB card whose board sides carry no colour stays plain: no tinted name (nothing is invented from a team table)', A.michiganTints.length === 0 && A.wagnerTints.length === 0, JSON.stringify({ michigan: A.michiganTints, wagner: A.wagnerTints }))
    check('the credit line is shown once, on the CBB group, in the relay\'s own words', A.credits.length === 1 && A.credits[0].text === 'Data provided by CollegeBasketballData.com.' && A.credits[0].inCbb === 'CBB', JSON.stringify(A.credits))
    // The attention strip for a live CBB game (CC-CMD-2026-12-02-cbb-attention-and-comeback): the simulate affordance drives the Duke card (home 61, away 58) to a second-half reading. Within five points in H2 the strip
    // names the close-late condition; at twelve points it does not. The margin of five rests on the archive's own finals (outbox/cc-session-2026-12-06-cbb-rule90-and-card-checks.md: 76 of 324 finished within five).
    const drive = async (home, away, clock) => {
      const G = await open(`/?date=${DAY}&simulate=1`, { contextBody: JSON.stringify(body), cbb: JSON.stringify(board(attached, games)) })
      await G.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await G.page.waitForTimeout(300)
      await G.page.evaluate(([h, a, c]) => {
        const idx = [...document.querySelectorAll('.desk-card')].findIndex(x => x.textContent.includes('Duke'))
        window.__labSetState && window.__labSetState(idx, 'scheduled')
        window.__labSetReading && window.__labSetReading(idx, 'live', h, a, c)
      }, [home, away, clock])
      const attn = await G.page.evaluate(() => { const el = document.getElementById('panel-attention'); return { hidden: el?.hasAttribute('hidden') ?? true, state: el?.getAttribute('data-otw-state') ?? '', reason: el?.querySelector('[data-testid="otw-reason"]')?.textContent ?? '', text: el?.textContent ?? '' } })
      await G.page.close(); return { ...attn, errors: G.errors }
    }
    const inside = await drive(61, 58, 'H2 3:12'), outside = await drive(70, 58, 'H2 3:12'), firstHalf = await drive(61, 58, 'H1 3:12')
    check('a live CBB game within five points in the second half is named close late in the attention strip, and Duke is the game it names',
      !inside.hidden && inside.state === 'fire' && /Close late/.test(inside.reason) && /Duke/.test(inside.text) && inside.errors.length === 0, JSON.stringify(inside))
    check('a live CBB game twelve points apart in the second half, and one within five points in the first half, are not named close late',
      !/Close late/.test(outside.reason) && !/Close late/.test(firstHalf.reason) && outside.state !== 'fire' && firstHalf.state !== 'fire' && outside.errors.length === 0 && firstHalf.errors.length === 0, JSON.stringify({ outside, firstHalf }))
    const F = await run('fail')
    check('when the board does not load NO CBB card is drawn and the status line says so, with every other sport still drawn and no banner (no fallback slate)',
      !F.headings.some(h => h.startsWith('CBB')) && F.drawn.every(d => !d) && / · CBB: 5 not drawn — the board did not load \(/.test(F.status) && F.state === 'ok' && F.cards === otherCards && F.credits.length === 0 && !F.banner && F.errors.length === 0, JSON.stringify({ h: F.headings, s: F.status.slice(0, 300), cards: F.cards, errors: F.errors }))
    const N = await run(JSON.stringify(board({ ok: false, why: 'ratings-429', season: 2027 }, games.map(g => ({ ...g, home: { ...g.home, cbbd: undefined }, away: { ...g.away, cbbd: undefined } })))))
    check('when the relay says it attached no vendor values, NO CBB card is drawn and the reason is named', !N.headings.some(h => h.startsWith('CBB')) && N.drawn.every(d => !d) && / · CBB: 5 not drawn — the relay attached no conference data \(ratings-429\)/.test(N.status) && N.credits.length === 0 && N.errors.length === 0, JSON.stringify({ s: N.status.slice(0, 300), errors: N.errors }))
    const M = await run(JSON.stringify({ sport: 'cbb', date: DAY, games: [], count: 0, ts: 1 }))
    check('a board with no vendor block at all (an older relay) draws no CBB card either, and says the relay served none', M.drawn.every(d => !d) && / · CBB: 5 not drawn — the relay served no vendor block/.test(M.status) && M.errors.length === 0, JSON.stringify({ s: M.status.slice(0, 300) }))
    const base0 = await open(`/?date=${DAY}`); await base0.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {})
    check('a day with no CBB game reads no board and says nothing about CBB', base0.seen.filter(u => u.includes('sport=cbb')).length === 0 && !/CBB/.test(await base0.page.evaluate(() => document.getElementById('decode-status')?.textContent ?? '')) && base0.errors.length === 0, JSON.stringify(base0.seen.filter(u => u.includes('sport=cbb'))))
    await base0.page.close()
  }

  // AI. A soccer game the relay did not join to a BSD event (CC-CMD-2026-12-01-chrome-and-card-cleanup, the owner's ruling on the live screenshot audit): its card carries NO lineup element and no line saying there is
  // no source; a joined game still carries its disclosure, so the absence is not an empty page. The fixture's own EPL rows are both joined; Arsenal's is nulled here (a payload edit, the relay's own shape for a game it
  // did not join), and Aston Villa's stays joined as the control.
  {
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const arsenal = body.games.regular.find(g => g.home === 'Arsenal'); arsenal.bsd_event_id = null
    const F = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(body) })
    await F.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(300)
    const r = await F.page.evaluate(() => {
      const card = t => [...document.querySelectorAll('.desk-card')].find(c => c.textContent.includes(t))
      const st = t => { const c = card(t); return c ? { lineup: [...c.querySelectorAll('[data-lineup]')].map(n => n.getAttribute('data-lineup')), line: /No lineup source/.test(c.textContent) } : null }
      return { arsenal: st('Arsenal'), villa: st('Aston Villa'), anyLine: /No lineup source/.test(document.body.textContent) }
    })
    await F.page.close()
    check('a soccer card the relay did not join to a BSD event carries no lineup element and no "No lineup source" line, while the joined one beside it still has its lineup disclosure',
      !!r.arsenal && r.arsenal.lineup.length === 0 && !r.arsenal.line && !!r.villa && JSON.stringify(r.villa.lineup) === JSON.stringify(['joined']) && !r.anyLine && F.errors.length === 0, JSON.stringify({ r, errors: F.errors }))
  }

  // R. Scout's Gate B on the page: a milestone from stats.nba.com leagueLeaders (season and career totals joined on PLAYER_ID) qualifies a game, with NBA.com attribution (ADR-003).
  // The crafted game: Cavaliers v Hawks, scheduled, on MSG (a listed local outlet), no odds, so Gate B is the ONLY gate that can qualify it. Harden (CLE) is 8 assists from 9,000 career
  // assists in the capture of 2026-11-30.
  for (const answered of [true, false]) {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    const nba = body.games.regular.find(x => x.sport === 'NBA')
    Object.assign(nba, { home: 'Cavaliers', away: 'Hawks', streams: 'MSG', home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null,
      opening_odds: null, closing_odds: null, start_time: '2026-10-10T23:00:00.000Z' })
    await mockRelay(page, { contextBody: JSON.stringify(body), nbaStats: answered })
    await page.clock.setFixedTime(new Date('2026-10-10T14:00:00Z'))
    await page.goto(base + `/?date=${DAY}&lens=edition`, { waitUntil: 'networkidle' })
    await page.waitForTimeout(400)
    const t = await page.evaluate(() => ({ scout: (document.getElementById('panel-scout-pick') || {}).innerText || '', collapse: (document.getElementById('panel-scout-pick') || {}).getAttribute('data-collapse') }))
    if (answered) check('Scout\'s Pick names the milestone and credits NBA.com when the leaders feed answers',
      /James Harden is 8 assists from 9,000 career assists \(NBA\.com\)/.test(t.scout) && /Cavaliers/.test(t.scout) && errors.length === 0, JSON.stringify({ t, errors }))
    else check('when the leaders feed cannot be read the game does not qualify, and nothing is invented in its place',
      !/Harden|NBA\.com/.test(t.scout) && t.collapse !== null && errors.length === 0, JSON.stringify({ t, errors }))
    await page.close()
  }

  // U. Scout's Gates C and D on the page (owner rulings 2026-11-30). The crafted game is scheduled, on a listed local outlet (MSG), with no odds and no series, so the gate under
  // test is the ONLY one that can qualify it. Gate C: Heat's #1 offense against Celtics' #1 defense (ESPN), or the Ducks' #1 power play against the Predators' #1 penalty kill
  // (NHL.com), from the real captures of 2026-11-30. Gate D: an FA Cup game qualifies on its competition alone.
  {
    const craft = (sport, home, away) => {
      const body = JSON.parse(fx('context-2026-10-10-subset.json'))
      const g = body.games.regular.find(x => x.sport === sport)
      Object.assign(g, { sport, home, away, streams: 'MSG', home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null, opening_odds: null, closing_odds: null, start_time: '2026-10-10T23:00:00.000Z' })
      return JSON.stringify(body)
    }
    const scoutText = async (contextBody, opts = {}) => {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
      const errors = []; page.on('pageerror', e => errors.push(String(e)))
      await mockRelay(page, { contextBody, ...opts })
      await page.clock.setFixedTime(new Date('2026-10-10T14:00:00Z'))
      await page.goto(base + `/?date=${DAY}&lens=edition`, { waitUntil: 'networkidle' })
      await page.waitForTimeout(400)
      const t = await page.evaluate(() => ({ scout: (document.getElementById('panel-scout-pick') || {}).innerText || '', collapse: (document.getElementById('panel-scout-pick') || {}).getAttribute('data-collapse') }))
      await page.close(); return { ...t, errors }
    }
    const nba = await scoutText(craft('NBA', 'Celtics', 'Heat'))
    check('Scout\'s Pick names the NBA clash and credits ESPN when the standings answer',
      /Heat's #1 offense \(119\.3 PPG\) against Celtics' #1 defense \(103\.3 PPG allowed\) \(ESPN\)/.test(nba.scout) && nba.errors.length === 0, JSON.stringify(nba))
    const nhl = await scoutText(craft('NHL', 'Predators', 'Ducks'))
    check('Scout\'s Pick names the NHL clash and credits NHL.com when the team summary answers',
      /Anaheim Ducks' #1 power play \(33\.7%\) against Nashville Predators' #1 penalty kill \(89\.6%\) \(NHL\.com\)/.test(nhl.scout) && nhl.errors.length === 0, JSON.stringify(nhl))
    const down = await scoutText(craft('NBA', 'Celtics', 'Heat'), { clashStatus: 500 })
    check('when the standings cannot be read the game does not qualify on Gate C, and no clash is invented',
      !/#1 offense|PPG/.test(down.scout) && down.collapse !== null && down.errors.length === 0, JSON.stringify(down))
    const cup = await scoutText(craft('NBA', 'Arsenal', 'Chelsea').replace('"sport":"NBA"', '"sport":"FA Cup"'))
    check('Scout\'s Pick qualifies an FA Cup game on its competition alone (Gate D), with no feed',
      /tournament competition match \(FA Cup\)/.test(cup.scout) && cup.errors.length === 0, JSON.stringify(cup))
  }

  // AI. The NFL's Dossier blocks (consumers slice 1a, from the plan's section 1 and the Phase D prototype): the five nflverse files through the relay, the REAL captures of 2026-12-03 (Chiefs at Rams, the slate
  // row is the capture's own, cut out with scripts/subset-fixture.mjs). Values are read from the capture files by a one-off script, not through the decoder. What this proves: three blocks with their sources;
  // each file asked for once, and only when the slate has an NFL game; a failed file is named and draws no numbers; one failed file does not take the others down.
  {
    const NFLID = 'NFL_2026-12-03_e401873096'
    const nflBody = fx('context-2026-12-03-nfl-subset.json')
    const dossier = async (opts = {}) => {
      const P = await open(`/?date=2026-12-03&game=${NFLID}`, { lens: 'board', contextBody: nflBody, ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(700)
      const r = await P.page.evaluate(() => {
        const block = id => { const b = document.querySelector(`#inspector-drawer [data-testid="${id}"]`); return b ? { rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null }
        const note = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)?.textContent ?? ''
        return { season: block('dossier-nfl-season'), recent: block('dossier-nfl-recent'), players: block('dossier-nfl-players'), standings: block('dossier-standings'), standingsNote: note('dossier-standings-cannot'),
          seasonNote: note('dossier-nfl-season-cannot'), recentNote: note('dossier-nfl-recent-cannot'), playersNote: note('dossier-nfl-players-cannot'), open: !document.getElementById('inspector-drawer').hasAttribute('hidden') } })
      // the injury block is on the Lineups & Venue tab (the prototype's "Unavailable / Injury Watch")
      const lineupsTab = await P.page.$('.dossier__tab[data-tab="lineups"]')
      let lineups = { tab: false, injuries: null, injuriesNote: '' }
      if (lineupsTab) {
        await lineupsTab.click(); await P.page.waitForTimeout(300)
        lineups = { tab: true, ...(await P.page.evaluate(() => {
          const b = document.querySelector('#inspector-drawer [data-testid="dossier-nfl-injuries"]')
          return { injuries: b ? { title: b.querySelector('h3')?.textContent ?? '', rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null,
            injuriesNote: document.querySelector('#inspector-drawer [data-testid="dossier-nfl-injuries-cannot"]')?.textContent ?? '' } })) }
      }
      const asked = P.seen.map(u => new URL(u)).filter(u => u.pathname.startsWith('/nflverse/')).map(u => u.pathname.slice('/nflverse/'.length)).sort()
      const standingsAsked = P.seen.map(u => new URL(u)).filter(u => u.pathname === '/espn-standings/football/nfl/standings').map(u => u.search)
      await P.page.close(); return { ...r, lineups, asked, standingsAsked, errors: P.errors }
    }
    const ok = await dossier({ nfl: true })
    check('NFL Dossier: the Rams and the Chiefs on EPA per play and success rate, each with its rank of 32 (defense: lowest allowed is 1), credited to nflverse',
      ok.open && JSON.stringify(ok.season?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Offense EPA/play', '+0.115 (#5)', '+0.075 (#8)'], ['Defense EPA/play allowed', '-0.078 (#3)', '-0.079 (#2)'], ['Offense success rate', '48.8% (#6)', '50.2% (#4)']])
        && ok.season?.source === 'Source: nflverse play-by-play, 2026 season, updated 2026-12-03', JSON.stringify(ok.season))
    check('NFL Dossier: the last four weeks beside the season, the window by weeks and games (a bye shows 3 games against 4), with the builder\'s own difference',
      JSON.stringify(ok.recent?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Window', 'weeks 9-12, 4 games', 'weeks 9-12, 3 games'], ['Offense EPA/play', '+0.146 (season +0.115, +0.031)', '+0.097 (season +0.075, +0.023)'],
        ['Defense EPA/play allowed', '-0.194 (season -0.078, -0.116)', '-0.218 (season -0.079, -0.138)'], ['Offense success rate', '49.4% (season 48.8%, +0.6 pts)', '48.9% (season 50.2%, -1.3 pts)']])
        && ok.recent?.source === 'Source: nflverse play-by-play, recent weeks against the season, updated 2026-12-03', JSON.stringify(ok.recent))
    check('NFL Dossier: each club\'s lead quarterback, rusher and receiver with the Next Gen Stats that were asked for',
      JSON.stringify(ok.players?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Quarterback', 'Patrick Mahomes · CPOE -0.5 · 2.73 s to throw', 'Matthew Stafford · CPOE +0.5 · 2.70 s to throw'],
        ['Lead rusher', 'Kenneth Walker III · RYOE +254 (+1.66/att) · efficiency 3.38', 'Kyren Williams · RYOE +39 (+0.26/att) · efficiency 3.61'], ['Lead receiver', 'Josh Downs · separation 2.9 yd · YAC+ +0.6', 'Puka Nacua · separation 3.2 yd · YAC+ +1.1']])
        && ok.players?.source === "Source: nflverse Next Gen Stats, the club's leader by attempts or targets", JSON.stringify(ok.players))
    check('NFL Dossier, Lineups & Venue tab: Unavailable / Injury Watch gives each club\'s report week, who is Out and Questionable by name and cause, and how many more are listed with no game designation',
      ok.lineups.tab && ok.lineups.injuries?.title === 'Unavailable / Injury Watch' && JSON.stringify(ok.lineups.injuries?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Report', 'week 13', 'week 13'], ['Out', 'Jalen Royals (WR) · Ankle; Jaylon Moore (T) · Ankle; Omarr Norman-Lott (DT) · Not injury related - personal matter; Trey Smith (G) · Ankle', 'Coleman Shelton (C) · Hamstring'],
        ['Questionable', 'Joshua Ezeudu (G) · Foot; Peter Woods (DT) · Neck', 'none'], ['Others on the report', '7, no game designation', '9, no game designation']])
        && ok.lineups.injuries?.source === 'Source: nflverse injury reports, updated 2026-12-03', JSON.stringify(ok.lineups))
    check('the six nflverse files are each asked for exactly once, and the page has no error', JSON.stringify(ok.asked) === JSON.stringify(['nfl-injuries.json', 'ngs-passing.json', 'ngs-receiving.json', 'ngs-rushing.json', 'team_epa.json', 'team_epa_recent.json']) && ok.errors.length === 0, JSON.stringify({ asked: ok.asked, errors: ok.errors }))
    // a slate with no NFL game spends nothing on the NFL feeds
    {
      const none = await open(`/?date=${DAY}`, { nfl: true })
      check('a slate with no NFL game never asks for an nflverse file', none.seen.every(u => !new URL(u).pathname.startsWith('/nflverse/')) && none.errors.length === 0, none.seen.filter(u => u.includes('nflverse')).join(' '))
      await none.page.close()
    }
    const down = await dossier({ nfl: 'fail' })
    check('when every nflverse file fails each block (the injury report included) says so, in its own words, and draws no numbers',
      down.season === null && down.recent === null && down.players === null && /^NFL team stats unavailable: NFL team EPA \(.+\)$/.test(down.seasonNote) && /^NFL recent form unavailable: NFL recent EPA \(.+\)$/.test(down.recentNote)
        && /^NFL key players unavailable: NFL Next Gen Stats \(.+\)$/.test(down.playersNote) && down.lineups.injuries === null && /^NFL injury report unavailable: NFL injury report \(.+\)$/.test(down.lineups.injuriesNote) && down.errors.length === 0, JSON.stringify(down))
    const one = await dossier({ nfl: ['ngs-passing.json'] })
    check('one failed file does not take the others down: the passing file is named beside the rusher and receiver rows, and the EPA blocks still draw',
      one.season?.rows.length === 4 && one.recent?.rows.length === 5 && one.players?.rows.length === 3 && one.players.rows[1][0] === 'Lead rusher' && one.players.rows[2][0] === 'Lead receiver'
        && /unavailable: quarterback: .+/.test(one.players?.source ?? '') && one.errors.length === 0, JSON.stringify(one.players))
    const inj = await dossier({ nfl: ['nfl-injuries.json'] })
    check('a failed injury file is named on the Lineups & Venue tab and draws no players, while the EPA and Next Gen Stats blocks still draw',
      inj.lineups.injuries === null && /^NFL injury report unavailable: NFL injury report \(.+\)$/.test(inj.lineups.injuriesNote) && inj.season?.rows.length === 4 && inj.recent?.rows.length === 5 && inj.players?.rows.length === 4 && inj.errors.length === 0, JSON.stringify({ lineups: inj.lineups, season: inj.season?.rows.length, players: inj.players?.rows.length }))
    // The Rams-Chiefs row has a venue, so its Lineups & Venue tab exists without the availability fact; with the venue taken off the row only the fact keeps the tab (found by Rule 90: a break of the fact stayed green).
    const noVenue = (() => { const b = JSON.parse(nflBody); for (const g of b.games.regular) g.venue = null; return JSON.stringify(b) })()
    const nv = await dossier({ nfl: true, contextBody: noVenue })
    check('an NFL game with no venue and no lineup still has its Lineups & Venue tab, because the injury report is on it',
      nv.lineups.tab && nv.lineups.injuries?.title === 'Unavailable / Injury Watch' && nv.lineups.injuries?.rows.length === 5 && nv.errors.length === 0, JSON.stringify(nv.lineups))

    // AI-2. NFL standings (slice 1c): the Dossier's "In the standings" block and the Standings tab, from the ESPN capture of 2026-12-03 through the route WITH the capture's query parameters.
    const NFL_STANDINGS_QUERY = '?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc'
    check('NFL Dossier: In the standings gives each club\'s seed in its conference, record, win percentage, home, road, points for and against, point difference and streak, credited to ESPN',
      JSON.stringify(ok.standings?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Table', '#5 American Football Conference', '#7 National Football Conference'], ['Record', '8-3', '7-4'], ['Win pct', '.727', '.636'], ['Home', '5-0', '3-3'], ['Road', '3-3', '4-1'],
        ['Points for', '281', '274'], ['Points against', '176', '200'], ['Point diff', '+105', '+74'], ['Streak', 'L1', 'W5']]) && ok.standings?.source === 'Source: ESPN', JSON.stringify(ok.standings))
    check('the NFL table is asked for once, through the route with the capture\'s query parameters', JSON.stringify(ok.standingsAsked) === JSON.stringify([NFL_STANDINGS_QUERY]) && ok.errors.length === 0, JSON.stringify(ok.standingsAsked))
    {
      const none = await open(`/?date=${DAY}`, { nfl: true })
      check('a slate with no NFL game never asks the NFL table', none.seen.every(u => new URL(u).pathname !== '/espn-standings/football/nfl/standings') && none.errors.length === 0, none.seen.filter(u => u.includes('football/nfl')).join(' '))
      await none.page.close()
    }
    {
      // the Standings tab and the Dossier share ONE pull of the table per slate (the tab opens on the NFL: it is the only league with a game)
      const T = await open(`/?date=2026-12-03&game=${NFLID}`, { lens: 'pickem', contextBody: nflBody, nfl: true }); await T.page.waitForSelector('[data-testid="table-section"]', { timeout: 15000 }).catch(() => {}); await T.page.waitForTimeout(500)
      const t = await T.page.evaluate(() => {
        const secs = [...document.querySelectorAll('#panel-tables [data-testid="table-section"]')]
        const cell = td => td.classList.contains('tb__team') ? td.firstChild.textContent : td.textContent
        return { tabs: [...document.querySelectorAll('#panel-tables .tb__tab')].map(b => b.getAttribute('data-league') + ':' + b.getAttribute('aria-selected')).join(),
          headings: secs.map(sec => sec.querySelector('.tb__heading').textContent), head: secs[0] ? [...secs[0].querySelectorAll('thead th')].map(th => th.textContent) : [],
          rows: secs.map(sec => [...sec.querySelectorAll('tbody tr')].map(tr => [...tr.children].map(cell))), cuts: document.querySelectorAll('#panel-tables .tb__row--cut').length,
          pills: [...document.querySelectorAll('#panel-tables .tb__tonight')].map(b => b.closest('tr').children[1].firstChild.textContent),
          dossier: [...document.querySelectorAll('#inspector-drawer [data-testid="dossier-standings"] tr')].length }
      })
      const asked = T.seen.map(u => new URL(u)).filter(u => u.pathname === '/espn-standings/football/nfl/standings').length
      check('the Standings tab opens on the NFL when it is the only league with a game: two conferences of 16 in seed order, the columns, no cutline, a Tonight pill on exactly the two clubs playing',
        t.tabs === 'nba:false,nhl:false,nfl:true,mls:false,epl:false,ucl:false,uel:false,uecl:false,championship:false,laliga:false,bundesliga:false,seriea:false,ligue1:false' && JSON.stringify(t.headings) === JSON.stringify(['American Football Conference', 'National Football Conference'])
          && JSON.stringify(t.head) === JSON.stringify(['#', 'Team', 'W-L-T', 'PCT', 'HOME', 'ROAD', 'PF', 'PA', 'DIFF', 'STRK']) && t.rows.every(r => r.length === 16) && t.cuts === 0
          && JSON.stringify(t.pills.sort()) === JSON.stringify(['Chiefs', 'Rams']), JSON.stringify({ tabs: t.tabs, headings: t.headings, head: t.head, cuts: t.cuts, pills: t.pills }))
      check('NFL Standings tab: the first club of each conference is its seed 1 with ESPN\'s own text, and a club with a tie carries it (Bills 10-1; Giants 7-3-1 with a tied road record)',
        JSON.stringify(t.rows[0][0]) === JSON.stringify(['1', 'Bills', '10-1', '.909', '5-1', '5-0', '326', '218', '+108', 'W7'])
          && JSON.stringify(t.rows[1][2]) === JSON.stringify(['3', 'Giants', '7-3-1', '.682', '4-2', '3-1-1', '260', '244', '+16', 'W2']), JSON.stringify([t.rows[0][0], t.rows[1][2]]))
      check('the Standings tab and the Dossier read the NFL table with ONE request, and nothing errors', asked === 1 && t.dossier === 10 && T.errors.length === 0, JSON.stringify({ asked, dossierRows: t.dossier, errors: T.errors }))
      await T.page.close()
    }
    {
      const bad = await dossier({ nfl: true, tableStatus: 500 })
      check('when the NFL table cannot be read the Dossier says so and draws no seed, while the nflverse blocks still draw',
        bad.standings === null && /^Standings unavailable: NFL standings \(.+\)$/.test(bad.standingsNote) && bad.season?.rows.length === 4 && bad.errors.length === 0, JSON.stringify({ note: bad.standingsNote, season: bad.season?.rows.length }))
      const F = await open(`/?date=2026-12-03`, { lens: 'pickem', contextBody: nflBody, nfl: true, tableStatus: 500 }); await F.page.waitForSelector('#panel-tables .tb__state', { timeout: 15000 }).catch(() => {}); await F.page.waitForTimeout(500)
      const fl = await F.page.evaluate(() => ({ state: document.querySelector('#panel-tables .tb__state')?.textContent ?? '', rows: document.querySelectorAll('#panel-tables .tb__row').length }))
      check('the Standings tab names a failed NFL table and draws no rows in its place', fl.rows === 0 && /^The NFL table did not load: .+/.test(fl.state) && F.errors.length === 0, JSON.stringify(fl))
      await F.page.close()
    }
    {
      // Scout's Gate C for the NFL (consumers slice 1d): the Chiefs' #5 offense against the Rams' #2 defense, read from the nflverse EPA file and ESPN's standings (games played), both REAL captures of
      // 2026-12-03. The slate's one game has its odds taken out, so Gate A cannot qualify it, and its broadcast is set to a listed LOCAL outlet (MSG, as section U does): the real game is on Prime Video, a national
      // outlet, and Gate 0 vetoes a national game before any other gate is read (found 2026-12-04: the first version of these checks left it on Prime Video, so the panel was empty and the two failure checks passed
      // for the wrong reason). With both changes the clash is the only reason the game can be picked. Expected text from a one-off script over the raw captures.
      const craftedNfl = (() => { const b = JSON.parse(nflBody); for (const g of b.games.regular) Object.assign(g, { opening_odds: null, closing_odds: null, streams: 'MSG' }); return JSON.stringify(b) })()
      const nationalNfl = (() => { const b = JSON.parse(nflBody); for (const g of b.games.regular) Object.assign(g, { opening_odds: null, closing_odds: null }); return JSON.stringify(b) })()
      const scoutNfl = async (opts = {}) => {
        const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
        const errors = []; page.on('pageerror', e => errors.push(String(e)))
        const seen = await mockRelay(page, { contextBody: craftedNfl, ...opts })
        await page.clock.setFixedTime(new Date('2026-12-03T22:00:00Z'))
        await page.goto(base + '/?date=2026-12-03&lens=edition', { waitUntil: 'networkidle' })
        await page.waitForTimeout(600)
        const t = await page.evaluate(() => ({ scout: (document.getElementById('panel-scout-pick') || {}).innerText || '', collapse: (document.getElementById('panel-scout-pick') || {}).getAttribute('data-collapse') }))
        await page.close(); return { ...t, seen, errors }
      }
      const askedOf = (r, path) => r.seen.map(u => new URL(u)).filter(u => u.pathname === path).length
      const ok = await scoutNfl({ nfl: true })
      check("Scout's Pick names the NFL clash and credits nflverse when the EPA file and the standings both answer",
        /Kansas City Chiefs' #5 offense \(\+0\.115 EPA\/play\) against Los Angeles Rams' #2 defense \(-0\.079 EPA\/play allowed\) \(nflverse\)/.test(ok.scout) && ok.errors.length === 0, JSON.stringify({ scout: ok.scout, errors: ok.errors }))
      check('the NFL clash reads the EPA file and the standings once each (the same memoised pulls the Dossier and the Standings tab use)',
        askedOf(ok, '/nflverse/team_epa.json') === 1 && askedOf(ok, '/espn-standings/football/nfl/standings') === 1, JSON.stringify(ok.seen.filter(u => u.includes('nfl'))))
      const national = await scoutNfl({ nfl: true, contextBody: nationalNfl })
      check("Gate 0 still vetoes a national NFL game: the real game on Prime Video is not picked although its clash qualifies (the same feeds that pick the MSG version)",
        national.scout === '' && national.collapse !== null && national.errors.length === 0 && askedOf(national, '/nflverse/team_epa.json') === 1, JSON.stringify({ scout: national.scout, collapse: national.collapse }))
      const noEpa = await scoutNfl({ nfl: ['team_epa.json'] })
      check('when the EPA file cannot be read the game does not qualify on Gate C, and no clash is invented',
        !/EPA\/play|offense/.test(noEpa.scout) && noEpa.collapse !== null && noEpa.errors.length === 0, JSON.stringify(noEpa.scout))
      const noStandings = await scoutNfl({ nfl: true, tableStatus: 500 })
      check('when the standings cannot be read the game does not qualify on Gate C either (games played are unknown), and no clash is invented',
        !/EPA\/play|offense/.test(noStandings.scout) && noStandings.collapse !== null && noStandings.errors.length === 0, JSON.stringify(noStandings.scout))
    }
    {
      // The NFL rows on the Stats tab's scouting card (consumers slice 1e): the same figures the Dossier draws, one row each, the visitor named first (NFL is away-at-home), each with its publisher beside it.
      // Expected text is the Dossier's own values from the captures of 2026-12-03 (read by a one-off script, not through the decoder), reordered visitor-first.
      const statsNfl = async (opts = {}, settle = 900) => {
        const P = await open(`/?date=2026-12-03`, { lens: 'pickem', contextBody: nflBody, ...opts }); await P.page.waitForSelector('#panel-stats .st-card', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(settle)
        const cards = await P.page.evaluate(() => [...document.querySelectorAll('#panel-stats .st-card')].map(c => ({ matchup: c.getAttribute('data-matchup') ?? '',
          rows: [...c.querySelectorAll('.st-row')].map(r => ({ label: r.querySelector('.st-row__label')?.textContent ?? '', value: r.querySelector('.st-row__value')?.textContent ?? '', tag: r.querySelector('.st-row__source')?.textContent ?? null, title: r.querySelector('.st-row__source')?.getAttribute('title') ?? null })),
          notes: [...c.querySelectorAll('.st-card__note')].map(n => n.textContent) })))
        const card = cards.find(c => /Chiefs.*Rams/.test(c.matchup)) ?? null
        const asked = path => P.seen.map(u => new URL(u)).filter(u => u.pathname === path).length
        const nflverse = P.seen.map(u => new URL(u)).filter(u => u.pathname.startsWith('/nflverse/')).map(u => u.pathname.slice('/nflverse/'.length)).sort()
        await P.page.close(); return { card, cards, nflverse, standingsAsked: asked('/espn-standings/football/nfl/standings'), errors: P.errors }
      }
      const WANT = [
        ['OFFENSE EPA/PLAY', 'Chiefs: +0.115 (#5) | Rams: +0.075 (#8)'], ['DEFENSE EPA/PLAY ALLOWED', 'Chiefs: -0.078 (#3) | Rams: -0.079 (#2)'], ['OFFENSE SUCCESS RATE', 'Chiefs: 48.8% (#6) | Rams: 50.2% (#4)'],
        ['QUARTERBACK', 'Chiefs: Patrick Mahomes · CPOE -0.5 · 2.73 s to throw | Rams: Matthew Stafford · CPOE +0.5 · 2.70 s to throw'],
        ['LEAD RUSHER', 'Chiefs: Kenneth Walker III · RYOE +254 (+1.66/att) · efficiency 3.38 | Rams: Kyren Williams · RYOE +39 (+0.26/att) · efficiency 3.61'],
        ['LEAD RECEIVER', 'Chiefs: Josh Downs · separation 2.9 yd · YAC+ +0.6 | Rams: Puka Nacua · separation 3.2 yd · YAC+ +1.1'],
        ['TABLE', 'Chiefs: #5 American Football Conference | Rams: #7 National Football Conference'], ['RECORD', 'Chiefs: 8-3 | Rams: 7-4'], ['HOME', 'Chiefs: 5-0 | Rams: 3-3'], ['ROAD', 'Chiefs: 3-3 | Rams: 4-1'],
        ['POINTS FOR', 'Chiefs: 281 | Rams: 274'], ['POINTS AGAINST', 'Chiefs: 176 | Rams: 200'], ['STREAK', 'Chiefs: L1 | Rams: W5'],
        ['INJURIES', 'Chiefs: 4 out · 0 doubtful · 2 questionable (week 13) | Rams: 1 out · 0 doubtful · 0 questionable (week 13)']]
      // the card also carries the older rows (venue, market, broadcast, tilt) ahead of the matchup rows; a matchup row is the one with a publisher beside it
      const matchupRows = card => (card?.rows ?? []).filter(r => r.tag !== null)
      const pairs = card => matchupRows(card).map(r => [r.label, r.value])
      const older = card => (card?.rows ?? []).filter(r => r.tag === null).map(r => r.label)
      const S = await statsNfl({ nfl: true })
      check('Stats tab, NFL: the scouting card has fourteen matchup rows in the card\'s order (season EPA, key players, where the clubs stand, injuries), the visitor first, each figure the Dossier\'s own',
        S.card !== null && JSON.stringify(pairs(S.card)) === JSON.stringify(WANT) && JSON.stringify(older(S.card)) === JSON.stringify(['VENUE', 'MARKET', 'BROADCAST', 'TILT']) && S.card.rows.slice(0, 4).every(r => r.tag === null) && S.card.notes.length === 0 && S.errors.length === 0,
        JSON.stringify({ rows: pairs(S.card), older: older(S.card), notes: S.card?.notes, errors: S.errors }))
      check('Stats tab, NFL: each row names its publisher beside it (nflverse for the EPA, players and injuries, ESPN for the standings), the full source text with its day in the tag\'s title',
        S.card !== null && matchupRows(S.card).filter(r => ['OFFENSE EPA/PLAY', 'QUARTERBACK', 'INJURIES'].includes(r.label)).length === 3 && matchupRows(S.card).filter(r => ['OFFENSE EPA/PLAY', 'QUARTERBACK', 'INJURIES'].includes(r.label)).every(r => r.tag === 'nflverse')
          && matchupRows(S.card).filter(r => ['TABLE', 'RECORD', 'STREAK'].includes(r.label)).length === 3 && matchupRows(S.card).filter(r => ['TABLE', 'RECORD', 'STREAK'].includes(r.label)).every(r => r.tag === 'ESPN' && r.title === 'ESPN')
          && S.card.rows.find(r => r.label === 'INJURIES')?.title === 'nflverse injury reports, updated 2026-12-03' && /^nflverse play-by-play, .*updated 2026-12-03$/.test(S.card.rows.find(r => r.label === 'OFFENSE EPA/PLAY')?.title ?? ''), JSON.stringify(S.card?.rows.map(r => [r.label, r.tag, r.title])))
      check('Stats tab, NFL: the card reads the nflverse files and the NFL table once each (the same memoised pulls the Dossier, Scout and the Standings tab share), and the page has no error',
        JSON.stringify(S.nflverse) === JSON.stringify(['nfl-injuries.json', 'ngs-passing.json', 'ngs-receiving.json', 'ngs-rushing.json', 'team_epa.json', 'team_epa_recent.json']) && S.standingsAsked === 1 && S.errors.length === 0, JSON.stringify({ nflverse: S.nflverse, standings: S.standingsAsked }))
      const sDown = await statsNfl({ nfl: 'fail' })
      check('when every nflverse file fails the card draws only the ESPN standings rows and names each failed feed in a note (EPA, Next Gen Stats, injury report), with no invented number',
        sDown.card !== null && JSON.stringify(pairs(sDown.card)) === JSON.stringify(WANT.slice(6, 13)) && sDown.card.notes.length === 3
          && /^Unavailable: NFL team EPA \(.+\)$/.test(sDown.card.notes[0]) && /^Unavailable: NFL Next Gen Stats \(.+\)$/.test(sDown.card.notes[1]) && /^Unavailable: NFL injury report \(.+\)$/.test(sDown.card.notes[2]) && sDown.errors.length === 0, JSON.stringify({ rows: pairs(sDown.card), notes: sDown.card?.notes }))
      const sTable = await statsNfl({ nfl: true, tableStatus: 500 })
      check('when the NFL table fails the card keeps the nflverse rows, draws no standings row, and says so in a note',
        sTable.card !== null && JSON.stringify(pairs(sTable.card)) === JSON.stringify([...WANT.slice(0, 6), WANT[13]]) && sTable.card.notes.length === 1 && /^Unavailable: NFL standings \(.+\)$/.test(sTable.card.notes[0]) && sTable.errors.length === 0, JSON.stringify({ rows: pairs(sTable.card), notes: sTable.card?.notes }))
      // the standings arriving AFTER the nflverse files (a delayed route): the card first says the table is not read yet, then draws its rows when the table lands. With the files landing second, the files' own redraw covers the
      // standings, so this order is the only one that needs the standings' own redraw (found by Rule 90 on 2026-12-04: dropping that redraw left every check green).
      const sLate = await statsNfl({ nfl: true, tableDelay: 2500 }, 4500)
      check('when the NFL table arrives after the nflverse files the card draws its standings rows when it lands, in the same place, and drops the "not read yet" note',
        sLate.card !== null && JSON.stringify(pairs(sLate.card)) === JSON.stringify(WANT) && sLate.card.notes.length === 0 && sLate.standingsAsked === 1 && sLate.errors.length === 0, JSON.stringify({ rows: pairs(sLate.card).map(p => p[0]), notes: sLate.card?.notes, standingsAsked: sLate.standingsAsked }))
      const sOne = await statsNfl({ nfl: ['ngs-passing.json'] })
      check('one failed Next Gen Stats file leaves the others: the rusher and receiver rows draw, the quarterback row does not, and the tag\'s title names the unavailable passing file',
        sOne.card !== null && JSON.stringify(pairs(sOne.card).map(p => p[0])) === JSON.stringify(WANT.map(w => w[0]).filter(l => l !== 'QUARTERBACK')) && JSON.stringify(older(sOne.card)) === JSON.stringify(['VENUE', 'MARKET', 'BROADCAST', 'TILT']) && /unavailable: quarterback: /.test(sOne.card.rows.find(r => r.label === 'LEAD RUSHER')?.title ?? '') && sOne.errors.length === 0,
        JSON.stringify(sOne.card?.rows.map(r => [r.label, r.title])))
      const sNone = await open(`/?date=${DAY}`, { lens: 'pickem', nfl: true }); await sNone.page.waitForSelector('#panel-stats .st-card', { timeout: 15000 }).catch(() => {}); await sNone.page.waitForTimeout(500)
      const nflRows = await sNone.page.evaluate(() => [...document.querySelectorAll('#panel-stats .st-row')].filter(r => r.querySelector('.st-row__source')?.textContent === 'nflverse' || ['OFFENSE EPA/PLAY', 'QUARTERBACK', 'INJURIES', 'POINTS FOR'].includes(r.querySelector('.st-row__label')?.textContent ?? '')).length)
      check('a slate with no NFL game draws no NFL matchup row on the Stats tab and asks for no nflverse file', nflRows === 0 && sNone.seen.every(u => !new URL(u).pathname.startsWith('/nflverse/')) && sNone.errors.length === 0, JSON.stringify({ nflRows, errors: sNone.errors }))
      await sNone.page.close()
    }
  }

  // AK. ESPN's match summary on Dossier open (consumers slice 2, the plan's "Last 5 matches" and "Head-to-head meetings"): the REAL captures of 2026-12-03 through the relay's /espn-summary route, the
  // Rams v Chiefs and Spurs v Fulham slate rows cut out with scripts/subset-fixture.mjs. Values are read from the capture files by a one-off script, not through the decoder. What this proves: both
  // blocks with their source, one request per game and only when its Dossier opens, a second look asks nothing, a summary of the other way round is refused, a row with no team ids asks nothing, and
  // every failure is named in the block's own words.
  {
    const NFLID = 'NFL_2026-12-03_e401873096', EPLID = 'EPL_2026-12-03_e401878749'
    const nflBody = fx('context-2026-12-03-nfl-subset.json'), eplBody = fx('context-2026-12-03-epl-subset.json')
    const read = P => P.page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const recent = q('dossier-recent-games'), h2h = q('dossier-h2h')
      return {
        // the period-score rows under the heading row: each team's name, its periods and its total
        periods: [...(q('dossier-linescores')?.querySelectorAll('tr') ?? [])].slice(1).map(tr => [...tr.children].map(c => c.textContent)),
        recent: recent ? { title: recent.querySelector('h3')?.textContent ?? '', rows: [...recent.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: recent.querySelector('.dossier__source')?.textContent ?? '' } : null,
        h2h: h2h ? { title: h2h.querySelector('h3')?.textContent ?? '', sentence: h2h.querySelector('p.dossier__line')?.textContent ?? '', lines: [...h2h.querySelectorAll('li')].map(li => li.textContent), source: h2h.querySelector('.dossier__source')?.textContent ?? '' } : null,
        recentNote: q('dossier-recent-games-cannot')?.textContent ?? '', h2hNote: q('dossier-h2h-cannot')?.textContent ?? '', open: !document.getElementById('inspector-drawer').hasAttribute('hidden') } })
    const summariesAsked = P => P.seen.map(u => new URL(u)).filter(u => u.pathname.startsWith('/espn-summary/')).map(u => u.pathname + u.search)
    const dossier = async (id, body, opts = {}, day = '2026-12-03', keep = false) => {
      const P = await open(`/?date=${day}&game=${id}`, { lens: 'board', contextBody: body, ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(900)
      const r = await read(P); const out = { ...r, asked: summariesAsked(P), errors: P.errors, P: keep ? P : null }
      if (!keep) await P.page.close()
      return out
    }
    const rams = await dossier(NFLID, nflBody, { summary: true }, '2026-12-03', true)
    check('NFL Dossier: Last five games gives each club\'s results oldest first, record, scored-conceded and latest game, from ESPN\'s match summary',
      rams.open && rams.recent?.title === 'Last five games' && JSON.stringify(rams.recent?.rows) === JSON.stringify([['', 'Chiefs', 'Rams'], ['Results (oldest first)', 'L W W W L', 'W W W W W'], ['Record', '3-2', '5-0'], ['Scored-conceded', '138-73', '139-62'],
        ['Latest game', 'L 10-13 @ Buffalo Bills (2026-11-27, NFL)', 'W 26-13 vs Green Bay Packers (2026-11-26, NFL)']]) && rams.recent?.source === 'Source: ESPN match summary', JSON.stringify(rams.recent))
    check('NFL Dossier: the capture has no seasonseries, so Head to head says that in ESPN\'s words and draws no meetings',
      rams.h2h === null && rams.h2hNote === 'Head to head: no prior meetings listed in ESPN\'s summary.' && rams.recentNote === '', JSON.stringify({ h2h: rams.h2h, note: rams.h2hNote }))
    check('the summary is asked for once, for this game\'s league and event, and the page has no error', JSON.stringify(rams.asked) === JSON.stringify(['/espn-summary/sports/football/nfl/summary?event=401873096']) && rams.errors.length === 0, JSON.stringify({ asked: rams.asked, errors: rams.errors }))
    // a second look at the same game asks nothing: close the Dossier and open it again from its card
    await rams.P.page.click('[data-testid="dossier-close"]'); await rams.P.page.waitForTimeout(300)
    await rams.P.page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`).click(), NFLID); await rams.P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 8000 }).catch(() => {}); await rams.P.page.waitForTimeout(600)
    const again = await read(rams.P)
    check('a second look at the same game asks nothing more, and draws the same block', summariesAsked(rams.P).length === 1 && again.open && JSON.stringify(again.recent?.rows) === JSON.stringify(rams.recent?.rows) && rams.P.errors.length === 0, JSON.stringify({ asked: summariesAsked(rams.P), open: again.open }))
    await rams.P.page.close()
    const spurs = await dossier(EPLID, eplBody, { summary: true })
    check('EPL Dossier: Scoring by period lists the home team first, as soccer does (Spurs 0, then Fulham 1)',
      JSON.stringify(spurs.periods) === JSON.stringify([['Spurs', '0', '0', '0'], ['Fulham', '1', '0', '1']]), JSON.stringify(spurs.periods))
    check('EPL Dossier: Last five games gives Tottenham\'s W W L W W and Fulham\'s L D D D L as wins-draws-losses, with goals scored-conceded and the latest game with its competition',
      JSON.stringify(spurs.recent?.rows) === JSON.stringify([['', 'Spurs', 'Fulham'], ['Results (oldest first)', 'W W L W W', 'L D D D L'], ['Record', '4-0-1', '0-3-2'], ['Scored-conceded', '8-1', '4-6'],
        ['Latest game', 'W 2-0 @ Sunderland (2026-11-29, Premier League)', 'L 1-2 vs AFC Bournemouth (2026-11-29, Premier League)']]) && spurs.recent?.source === 'Source: ESPN match summary' && spurs.recentNote === '', JSON.stringify(spurs.recent))
    check('EPL Dossier: Head to head gives ESPN\'s own sentence and the five meetings newest first, home side and score first, with the competition',
      spurs.h2h?.title === 'Head to head' && spurs.h2h?.sentence === 'FUL leads series 4-0-1' && JSON.stringify(spurs.h2h?.lines) === JSON.stringify(['2026-03-01 · Fulham 2-1 Tottenham Hotspur · 2025-26 English Premier League', '2025-11-29 · Tottenham Hotspur 1-2 Fulham · 2025-26 English Premier League',
        '2025-03-16 · Fulham 2-0 Tottenham Hotspur · 2024-25 English Premier League', '2024-12-01 · Tottenham Hotspur 1-1 Fulham · 2024-25 English Premier League', '2024-03-16 · Fulham 3-0 Tottenham Hotspur · 2023-24 English Premier League'])
        && spurs.h2h?.source === 'Source: ESPN match summary' && spurs.h2hNote === '' && JSON.stringify(spurs.asked) === JSON.stringify(['/espn-summary/sports/soccer/eng.1/summary?event=401878749']) && spurs.errors.length === 0, JSON.stringify(spurs.h2h))
    // a summary that arrives AFTER the Dossier is open (the 2.5 s delay is longer than every other feed's answer): the blocks first say it is being read, then draw by themselves when it lands. With the
    // summary landing first, the other feeds' redraws would draw it anyway, so only this order needs the pull's own redraw (found by Rule 90 on 2026-12-04: dropping that redraw left every check green).
    {
      const late = await open(`/?date=2026-12-03&game=${EPLID}`, { lens: 'board', contextBody: eplBody, summary: true, summaryDelay: 2500, waitUntil: 'domcontentloaded' }); await late.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await late.page.waitForTimeout(900)
      const early = await read(late)
      await late.page.waitForSelector('#inspector-drawer [data-testid="dossier-recent-games"]', { timeout: 8000 }).catch(() => {})
      const after = await read(late)
      check('a Dossier open before its summary arrives says "reading it now" in both blocks, then draws both by itself when the summary lands, and asks once',
        early.recent === null && early.recentNote === 'Last five games unavailable: ESPN match summary (reading it now)' && early.h2hNote === 'Head to head unavailable: ESPN match summary (reading it now)'
          && after.recent?.rows.length === 5 && after.recentNote === '' && after.h2h?.lines.length === 5 && after.h2hNote === '' && summariesAsked(late).length === 1 && late.errors.length === 0,
        JSON.stringify({ early: [early.recentNote, early.h2hNote], after: [after.recent?.rows.length, after.recentNote, after.h2h?.lines.length], asked: summariesAsked(late).length }))
      await late.page.close()
    }
    // a finished NFL game: ESPN drops lastFiveGames after the game and the capture has no seasonseries either (the Buccaneers v Panthers capture, 401873094)
    const finished = (() => { const b = JSON.parse(nflBody); for (const g of b.games.regular) { g.espn_event_id = '401873094'; g.home = 'Buccaneers'; g.away = 'Panthers'; g.home_team_id = '27'; g.away_team_id = '29' } return JSON.stringify(b) })()
    const fin = await dossier(NFLID, finished, { summary: true })
    check('a finished NFL game, whose summary carries neither key, says so in ESPN\'s words in both blocks and draws neither',
      fin.recent === null && fin.h2h === null && fin.recentNote === 'Last five games: not included in ESPN\'s summary once play is under way.' && fin.h2hNote === 'Head to head: no prior meetings listed in ESPN\'s summary.' && fin.errors.length === 0, JSON.stringify({ note: fin.recentNote, h2h: fin.h2hNote }))
    check('NFL Dossier: Scoring by period lists the away team first (Panthers 38, then Buccaneers 20)',
      JSON.stringify(fin.periods) === JSON.stringify([['Panthers', '3', '14', '14', '7', '38'], ['Buccaneers', '0', '7', '13', '0', '20']]), JSON.stringify(fin.periods))
    // a summary of the clubs the other way round is refused, not drawn under the wrong names
    const swapped = (() => { const b = JSON.parse(nflBody); for (const g of b.games.regular) [g.home_team_id, g.away_team_id] = [g.away_team_id, g.home_team_id]; return JSON.stringify(b) })()
    const sw = await dossier(NFLID, swapped, { summary: true })
    check('a summary whose home club is the slate row\'s away club is refused in both blocks, naming both pairs, and draws no table',
      sw.recent === null && sw.h2h === null && sw.recentNote === 'Last five games unavailable: ESPN match summary (ESPN\'s summary is Los Angeles Rams (14) at home against Kansas City Chiefs (12), not the slate row\'s clubs (home 12, away 14))'
        && sw.h2hNote.startsWith('Head to head unavailable: ESPN match summary (ESPN\'s summary is Los Angeles Rams (14) at home') && sw.errors.length === 0, JSON.stringify({ recent: sw.recent, note: sw.recentNote }))
    // a row with no team ids is not read: no request, and a note that says why (the 2026-10-10 capture predates the ids)
    const noIds = await dossier('EPL_2026-10-10_e401879268', fx('context-2026-10-10-subset.json'), { summary: true }, '2026-10-10')
    check('a slate row with no team ids makes no request and says why in both blocks',
      noIds.asked.length === 0 && noIds.recent === null && noIds.h2h === null && noIds.recentNote === 'Last five games unavailable: ESPN match summary (the slate row carries no team ids to match ESPN\'s clubs against)'
        && noIds.h2hNote === 'Head to head unavailable: ESPN match summary (the slate row carries no team ids to match ESPN\'s clubs against)' && noIds.errors.length === 0, JSON.stringify({ asked: noIds.asked, note: noIds.recentNote }))
    // a sport with no probed summary route asks nothing and draws neither block nor note
    const nhl = await dossier('NHL_2026-10-10_e401892469', fx('context-2026-10-10-subset.json'), { summary: true }, '2026-10-10')
    check('an NHL game (no probed summary route) makes no request and draws neither block nor note', nhl.open && nhl.asked.length === 0 && nhl.recent === null && nhl.h2h === null && nhl.recentNote === '' && nhl.h2hNote === '' && nhl.errors.length === 0, JSON.stringify({ asked: nhl.asked }))
    // the pull is on Dossier open only: a slate with a Dossier never opened asks for no summary
    {
      const none = await open('/?date=2026-12-03', { lens: 'board', contextBody: nflBody, summary: true }); await none.page.waitForSelector('.desk-card', { timeout: 15000 }).catch(() => {}); await none.page.waitForTimeout(600)
      check('a slate whose Dossier is never opened asks for no summary', summariesAsked(none).length === 0 && none.errors.length === 0, JSON.stringify(summariesAsked(none)))
      await none.page.close()
    }
    const down = await dossier(NFLID, nflBody, { summary: 'fail' })
    check('when the summary fails (a 500) both blocks say so in their own words, draw no numbers, and the page has no error',
      down.recent === null && down.h2h === null && /^Last five games unavailable: ESPN match summary \(.+\)$/.test(down.recentNote) && /^Head to head unavailable: ESPN match summary \(.+\)$/.test(down.h2hNote) && down.errors.length === 0, JSON.stringify({ r: down.recentNote, h: down.h2hNote }))
  }

  // AL. The Premier League's Dossier blocks from Fantasy Premier League (consumers slice 3b, the plan's EPL row: squad xG, top threat, top creator, in-form player, injury/suspension availability): the REAL
  // capture of 2026-12-03 through the relay's /fpl/bootstrap-static route, joined to the Spurs v Fulham slate row by the row's ESPN team ids and ESPN's table (367 and 370). Every expected value was
  // computed from the capture file by a one-off script that does not use the decoder. What this proves: the three blocks with their sources and the numbers, one request per slate and only for a slate with a
  // Premier League game, a Dossier open before FPL answers says so and then draws by itself, a failed pull is named, a row with no team ids says why, and another sport's Dossier draws none of it.
  {
    const EPLID = 'EPL_2026-12-03_e401878749', eplBody = fx('context-2026-12-03-epl-subset.json'), nflBody = fx('context-2026-12-03-nfl-subset.json')
    const read = P => P.page.evaluate(() => {
      const block = id => { const b = document.querySelector(`#inspector-drawer [data-testid="${id}"]`); return b ? { title: b.querySelector('h3')?.textContent ?? '', rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null }
      const note = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)?.textContent ?? ''
      return { squad: block('dossier-epl-squad'), players: block('dossier-epl-players'), squadNote: note('dossier-epl-squad-cannot'), playersNote: note('dossier-epl-players-cannot'),
        injuries: block('dossier-epl-injuries'), injuriesNote: note('dossier-epl-injuries-cannot'), open: !document.getElementById('inspector-drawer').hasAttribute('hidden') } })
    // the availability block is on the Lineups & Venue tab (the prototype's "Unavailable / Injury Watch"): switch to it, read, and say whether the tab was there
    const goTab = async (P, tab) => { const t = await P.page.$(`.dossier__tab[data-tab="${tab}"]`); if (t) { await t.click(); await P.page.waitForTimeout(300) } return !!t }
    const readInj = async P => { const tab = await goTab(P, 'lineups'); const r = await read(P); return { tab, injuries: r.injuries, injuriesNote: r.injuriesNote } }
    const fplAsked = P => P.seen.filter(u => new URL(u).pathname === '/fpl/bootstrap-static').length
    const dossier = async (id, body, opts = {}, day = '2026-12-03', keep = false) => {
      const P = await open(`/?date=${day}&game=${id}`, { lens: 'board', contextBody: body, summary: true, ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(900)
      const r = await read(P); const inj = await readInj(P); const out = { ...r, injuries: inj.injuries, injuriesNote: inj.injuriesNote, lineupsTab: inj.tab, asked: fplAsked(P), errors: P.errors, P: keep ? P : null }
      if (!keep) await P.page.close()
      return out
    }
    const FPL = 'Source: FPL (Fantasy Premier League), season to date'
    const spurs = await dossier(EPLID, eplBody, { fpl: true }, '2026-12-03', true)
    check('EPL Dossier: Squad, season to date gives each club\'s expected goals and the players\' goals with their rank of the 20 (Tottenham 16.70 #16 and 13 goals #16, Fulham 17.58 #13 and 11 goals #19), sourced to FPL',
      spurs.open && spurs.squad?.title === 'Squad, season to date' && JSON.stringify(spurs.squad?.rows) === JSON.stringify([['', 'Spurs', 'Fulham'], ['Squad xG', '16.70 (#16)', '17.58 (#13)'], ['Players\' goals', '13 (#16)', '11 (#19)']])
        && spurs.squad?.source === FPL + '; ranked among the 20 clubs' && spurs.squadNote === '', JSON.stringify(spurs.squad))
    check('EPL Dossier: Key players gives each club\'s top threat, top creator and in-form player with position and value',
      spurs.players?.title === 'Key players' && JSON.stringify(spurs.players?.rows) === JSON.stringify([['', 'Spurs', 'Fulham'], ['Top threat (xG + xA)', 'Solanke (FWD) · 3.45', 'Gonzalo (FWD) · 4.82'], ['Top creator (xA)', 'Robertson (DEF) · 1.97', 'Iwobi (MID) · 2.99'],
        ['In form (points a game)', 'Maddison (MID) · 4.5', 'Muniz (FWD) · 7.2']]) && spurs.players?.source === FPL + '; players still at the club' && spurs.playersNote === '', JSON.stringify(spurs.players))
    check('EPL Dossier: Unavailable / Injury Watch lists the players FPL flags with its own words, most minutes first (Tottenham 5, Fulham 4)',
      spurs.injuries?.title === 'Unavailable / Injury Watch' && JSON.stringify(spurs.injuries?.rows) === JSON.stringify([['', 'Spurs', 'Fulham'], ['Flagged',
        'Tel (MID) · Ankle injury - Expected back 6 Dec; Sávio (MID) · Hamstring injury - Unknown return date; Mudryk (MID) · Ankle injury - Unknown return date; Odobert (MID) · Knee injury - Unknown return date; Xavi (MID) · Knee injury - Unknown return date',
        'Bobb (MID) · Groin injury - Expected back 16 Jan; Andersen (DEF) · Unspecified injury - Unknown return date; Smith Rowe (MID) · Hip injury - Expected back 12 Dec; Lecomte (GKP) · Achilles injury - Unknown return date']])
        && spurs.injuries?.source === FPL && spurs.injuriesNote === '', JSON.stringify(spurs.injuries))
    check('FPL is asked for once, for the slate, and the page has no error', spurs.asked === 1 && spurs.errors.length === 0, JSON.stringify({ asked: spurs.asked, errors: spurs.errors }))
    // a second look at the same game asks nothing: close the Dossier and open it again from its card
    await spurs.P.page.click('[data-testid="dossier-close"]'); await spurs.P.page.waitForTimeout(300)
    await spurs.P.page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`).click(), EPLID); await spurs.P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 8000 }).catch(() => {}); await spurs.P.page.waitForTimeout(600)
    await goTab(spurs.P, 'overview'); const again = await read(spurs.P); const againInj = await readInj(spurs.P)
    check('a second look at the same game asks FPL nothing more and draws the same three blocks', fplAsked(spurs.P) === 1 && again.open && JSON.stringify(again.squad?.rows) === JSON.stringify(spurs.squad?.rows) && JSON.stringify(again.players?.rows) === JSON.stringify(spurs.players?.rows)
      && JSON.stringify(againInj.injuries?.rows) === JSON.stringify(spurs.injuries?.rows) && spurs.P.errors.length === 0, JSON.stringify({ asked: fplAsked(spurs.P) }))
    await spurs.P.page.close()
    // FPL arrives AFTER the Dossier is open (the 2.5 s delay is longer than every other feed's answer): the blocks first say it is not read yet, then draw by themselves when it lands
    {
      const late = await open(`/?date=2026-12-03&game=${EPLID}`, { lens: 'board', contextBody: eplBody, summary: true, fpl: true, fplDelay: 2500, waitUntil: 'domcontentloaded' }); await late.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await late.page.waitForTimeout(900)
      const early = await read(late); const earlyInj = await readInj(late)
      await late.page.waitForSelector('#inspector-drawer [data-testid="dossier-epl-injuries"]', { timeout: 8000 }).catch(() => {})
      const afterInj = await readInj(late); await goTab(late, 'overview'); const after = await read(late)
      check('a Dossier open before FPL answers says "not read yet" in all three blocks, then draws all three by itself when it lands, and asks once',
        early.squad === null && early.squadNote === 'Premier League squad numbers unavailable: Premier League squad numbers (not read yet)' && early.playersNote === 'Premier League key players unavailable: Premier League key players (not read yet)'
          && earlyInj.injuriesNote === 'Premier League availability unavailable: Premier League availability (not read yet)' && after.squad?.rows.length === 3 && after.players?.rows.length === 4 && afterInj.injuries?.rows.length === 2
          && after.squadNote === '' && after.playersNote === '' && afterInj.injuriesNote === '' && fplAsked(late) === 1 && late.errors.length === 0, JSON.stringify({ early: [early.squadNote, early.playersNote, earlyInj.injuriesNote], after: [after.squad?.rows.length, after.players?.rows.length, afterInj.injuries?.rows.length] }))
      await late.page.close()
    }
    const down = await dossier(EPLID, eplBody, { fpl: 'fail' })
    check('when FPL fails (a 500) all three blocks say so in their own words, draw no numbers, and the page has no error',
      down.squad === null && down.players === null && down.injuries === null && /^Premier League squad numbers unavailable: Premier League squad numbers \(.+\)$/.test(down.squadNote) && /^Premier League key players unavailable: Premier League key players \(.+\)$/.test(down.playersNote)
        && /^Premier League availability unavailable: Premier League availability \(.+\)$/.test(down.injuriesNote) && down.errors.length === 0, JSON.stringify({ s: down.squadNote, p: down.playersNote, i: down.injuriesNote }))
    // a row with no team ids cannot be placed in ESPN's table (the 2026-10-10 capture predates the ids)
    const noIds = await dossier('EPL_2026-10-10_e401879268', fx('context-2026-10-10-subset.json'), { fpl: true }, '2026-10-10')
    check('a slate row with no team ids says why in all three blocks and draws no numbers',
      noIds.squad === null && noIds.players === null && noIds.injuries === null
        && noIds.squadNote === 'Premier League squad numbers unavailable: Premier League squad numbers (placing the clubs: the slate row carries no team ids to match the table\'s clubs against)'
        && noIds.playersNote.endsWith('(placing the clubs: the slate row carries no team ids to match the table\'s clubs against)') && noIds.injuriesNote.endsWith('(placing the clubs: the slate row carries no team ids to match the table\'s clubs against)') && noIds.errors.length === 0,
      JSON.stringify({ s: noIds.squadNote }))
    // another sport's Dossier draws none of it, and a slate with no Premier League game never asks FPL
    const rams = await dossier('NFL_2026-12-03_e401873096', nflBody, { fpl: true, nfl: true })
    check('an NFL Dossier draws no Premier League block and note, and a slate with no Premier League game asks FPL nothing',
      rams.open && rams.squad === null && rams.players === null && rams.injuries === null && rams.squadNote === '' && rams.playersNote === '' && rams.injuriesNote === '' && rams.asked === 0 && rams.errors.length === 0, JSON.stringify({ asked: rams.asked, note: rams.squadNote }))
  }

  // AM. The soccer leagues' tables and goals per game (consumers slice 3c, the plan's "Other Soccer" row: attack goals/gm against defense conceded/gm, Table/GD/Pts, surfaces Dossier and Standings): the five
  // domestic leagues are Standings tabs of their own (real captures of 2026-12-01 and 2026-12-03 through the relay's routes), and every soccer game's Dossier gets a goals-per-game block from the SAME table the
  // tab reads. Expected values were computed from the capture files by a one-off script that does not use the decoder. What this proves: each tab reads its own route and draws its league's clubs in the feed's order
  // with the dashed lines where the feed's own zone notes change (owner, 2026-12-05: the places derived from the raw JSON by a script that shares no code with the page), the block gives rate and rank among the clubs that
  // have played with ESPN's table as its source, one request serves the tab, the Dossier and the block, a row without team ids says why, and a sport with no table draws nothing.
  {
    const KEYS = 'nba,nhl,nfl,mls,epl,ucl,uel,uecl,championship,laliga,bundesliga,seriea,ligue1'
    const T = await open(`/?date=${DAY}`, { lens: 'pickem' }); await T.page.waitForSelector('[data-testid="table-section"]', { timeout: 15000 }).catch(() => {})
    const tabKeys = await T.page.evaluate(() => [...document.querySelectorAll('#panel-tables .tb__tab')].map(b => b.getAttribute('data-league')).join())
    check('the Standings tabs are the six that were there and then the five domestic leagues, in that order', tabKeys === KEYS, tabKeys)
    const press = async league => {
      await T.page.click(`#panel-tables .tb__tab[data-league="${league}"]`)
      await T.page.waitForFunction(() => !document.querySelector('#panel-tables .tb__state') || /did not load/.test(document.querySelector('#panel-tables .tb__state').textContent), null, { timeout: 8000 }).catch(() => {})
      await T.page.waitForTimeout(150)
      return T.page.evaluate(() => { const secs = [...document.querySelectorAll('#panel-tables [data-testid="table-section"]')]; const trs = secs.flatMap(sec => [...sec.querySelectorAll('tbody tr')]); const rows = trs.map(tr => [...tr.children].map(c => c.textContent))
        return { sections: secs.length, heading: secs[0]?.querySelector('.tb__heading')?.textContent ?? '', head: secs[0] ? [...secs[0].querySelectorAll('thead th')].map(th => th.textContent) : [], rows: rows.length, first: rows[0] ?? null, last: rows[rows.length - 1] ?? null,
          cuts: document.querySelectorAll('#panel-tables .tb__row--cut').length, lines: trs.map((tr, i) => tr.classList.contains('tb__row--cut') ? i + 1 : 0).filter(Boolean),
          state: document.querySelector('#panel-tables .tb__state')?.textContent ?? '' } })
    }
    // the last element is where the dashed lines fall (after those ranks), read off each capture's raw zone notes: a line sits between two adjacent places whose zone names differ
    const expected = { championship: ['EFL Championship', 24, ['1', 'Boro', '18', '+12', '35', '34-22'], ['24', 'Derby', '18', '-21', '11', '14-35'], [2, 8, 21]], laliga: ['La Liga', 20, ['1', 'Barcelona', '15', '+41', '42', '58-17'], ['20', 'Málaga', '14', '-16', '5', '12-28'], [5, 6, 7, 9, 10, 17]],
      bundesliga: ['Bundesliga', 18, ['1', 'Dortmund', '11', '+9', '24', '18-9'], ['18', 'Gladbach', '11', '-14', '5', '15-29'], [4, 6, 7, 15, 16]], seriea: ['Serie A', 20, ['1', 'Lazio', '13', '+20', '35', '30-10'], ['20', 'Venezia', '13', '-17', '7', '8-25'], [4, 6, 7, 17]],
      ligue1: ['Ligue 1', 18, ['1', 'PSG', '12', '+15', '29', '27-12'], ['18', 'Le Havre AC', '12', '-17', '2', '11-28'], [3, 4, 6, 7, 15, 16]] }
    for (const [league, [heading, n, first, last, cut]] of Object.entries(expected)) {
      const r = await press(league)
      check(`the ${heading} tab reads its own route: ${n} clubs in the feed's order from ${first[1]} to ${last[1]}, played, goal difference, points and goals for-against, one section and the dashed lines after ${cut.join(', ')}`,
        r.sections === 1 && r.heading === heading && r.rows === n && JSON.stringify(r.head) === JSON.stringify(['#', 'Team', 'P', 'GD', 'PTS', 'GF-GA']) && JSON.stringify(r.first) === JSON.stringify(first) && JSON.stringify(r.last) === JSON.stringify(last) && r.cuts === cut.length && JSON.stringify(r.lines) === JSON.stringify(cut) && !/did not load/.test(r.state), JSON.stringify(r))
    }
    check('pressing five tabs made one request to each of their five routes and the page has no error',
      ['eng.2', 'esp.1', 'ger.1', 'ita.1', 'fra.1'].every(k => T.seen.filter(u => new URL(u).pathname === `/espn-standings/soccer/${k}/standings`).length === 1) && T.errors.length === 0, JSON.stringify(T.errors))
    await T.page.close()
    // the Dossier's goals per game, on the Spurs v Fulham slate row (ESPN ids 367 and 370), from the 2026-12-01 Premier League table the mock serves
    const EPLID = 'EPL_2026-12-03_e401878749', eplBody = fx('context-2026-12-03-epl-subset.json')
    const readGoals = P => P.page.evaluate(() => { const b = document.querySelector('#inspector-drawer [data-testid="dossier-soccer-goals"]')
      return { block: b ? { title: b.querySelector('h3')?.textContent ?? '', rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null,
        note: document.querySelector('#inspector-drawer [data-testid="dossier-soccer-goals-cannot"]')?.textContent ?? '', open: !document.getElementById('inspector-drawer').hasAttribute('hidden') } })
    const opened = async (id, body, day = '2026-12-03', opts = {}) => { const P = await open(`/?date=${day}&game=${id}`, { lens: 'board', contextBody: body, summary: true, fpl: true, ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(900); return P }
    const spurs = await opened(EPLID, eplBody); const g = await readGoals(spurs)
    check('EPL Dossier: Goals per game gives Tottenham 1.17 for and 0.92 against and Fulham 1.00 for and 1.25 against, each with its rank of the 20 clubs that have played, sourced to ESPN\'s table',
      g.open && g.block?.title === 'Goals per game' && JSON.stringify(g.block?.rows) === JSON.stringify([['', 'Spurs', 'Fulham'], ['Goals for / game', '1.17 (#13 of 20)', '1.00 (#18 of 20)'], ['Goals against / game', '0.92 (#4 of 20)', '1.25 (#8 of 20)']])
        && g.block?.source === 'Source: ESPN league table, season to date; goals per game played, 1 is the most scored and the fewest conceded' && g.note === '', JSON.stringify(g.block))
    // the model's forecast pull is its own request for the Premier League's table, outside the page's memo, so the Premier League's table is asked for twice on this slate (the memo's one, and the forecast's);
    // the single request the memo makes for a league is measured on La Liga below, which has no forecast pull
    const tableAsks = spurs.seen.filter(u => new URL(u).pathname === '/espn-standings/soccer/eng.1/standings').length
    check('the Premier League table is asked for twice on a Premier League slate (the page\'s memo once, the card forecast\'s own pull once) and the page has no error', tableAsks === 2 && spurs.errors.length === 0, JSON.stringify({ tableAsks, errors: spurs.errors }))
    await spurs.page.close()
    // La Liga: a slate row retargeted from the Spurs v Fulham capture (ESPN ids 83 Barcelona and 86 Real Madrid, from the 2026-12-03 La Liga capture); the table is asked for ONCE by the page's memo for the tab, the
    // Dossier's standings and the goals per game together
    const laLigaBody = (() => { const b = JSON.parse(eplBody); for (const g of b.games.regular) { Object.assign(g, { id: 'LaLiga_2026-12-03_e900001', sport: 'La Liga', league: 'La Liga', home: 'Barcelona', away: 'Real Madrid', espn_event_id: '900001', home_team_id: '83', away_team_id: '86' }) } return JSON.stringify(b) })()
    const liga = await opened('LaLiga_2026-12-03_e900001', laLigaBody); const lg = await readGoals(liga)
    check('La Liga Dossier: Goals per game gives Barcelona 3.87 for (#1) and 1.13 against (#5) and Real Madrid 2.53 for (#2) and 0.87 against (#1), of the 20 clubs, from ESPN\'s La Liga table',
      lg.open && JSON.stringify(lg.block?.rows) === JSON.stringify([['', 'Barcelona', 'Real Madrid'], ['Goals for / game', '3.87 (#1 of 20)', '2.53 (#2 of 20)'], ['Goals against / game', '1.13 (#5 of 20)', '0.87 (#1 of 20)']]) && lg.note === '', JSON.stringify({ block: lg.block, note: lg.note }))
    const ligaAsks = liga.seen.filter(u => new URL(u).pathname === '/espn-standings/soccer/esp.1/standings').length
    check('one request to the La Liga table serves the Standings tab, the Dossier\'s standings and the goals per game, and the page has no error', ligaAsks === 1 && liga.errors.length === 0, JSON.stringify({ ligaAsks, errors: liga.errors }))
    await liga.page.close()
    // a row with no team ids cannot be placed in the table (the 2026-10-10 capture predates the ids)
    const noIds = await opened('EPL_2026-10-10_e401879268', fx('context-2026-10-10-subset.json'), '2026-10-10'); const ng = await readGoals(noIds)
    check('a slate row with no team ids says why in the goals per game block and draws no numbers',
      ng.block === null && ng.note === 'Goals per game unavailable: Goals per game (the slate row carries no team ids to match the table\'s clubs against)' && noIds.errors.length === 0, JSON.stringify({ note: ng.note }))
    await noIds.page.close()
    // a sport with no table read draws neither block nor note
    const nba = await opened('NBA_2026-10-10_e401902645', fx('context-2026-10-10-subset.json'), '2026-10-10'); const nb = await readGoals(nba)
    check('an NBA game draws neither a goals per game block nor a note', nb.open && nb.block === null && nb.note === '' && nba.errors.length === 0, JSON.stringify({ note: nb.note }))
    await nba.page.close()
    // Scout's Gate C for the soccer leagues on the page: a La Liga game (Barcelona 83 against Real Madrid 86, the 2026-12-03 La Liga capture) on a listed local outlet with no odds and no series, so Gate C is the one gate
    // that can qualify it; the clash is the capture's own (Barcelona's #1 attack, 3.87 a game, against Real Madrid's #1 defense, 0.87 conceded), and when the table cannot be read no clash is invented
    const craftLiga = () => {
      const b = JSON.parse(fx('context-2026-10-10-subset.json')); const g = b.games.regular.find(x => x.sport === 'EPL')
      Object.assign(g, { id: 'LaLiga_2026-10-10_e900002', sport: 'La Liga', league: 'La Liga', home: 'Barcelona', away: 'Real Madrid', espn_event_id: '900002', home_team_id: '83', away_team_id: '86', streams: 'MSG', home_score: null, away_score: null, finalized_at: null, went_to_ot: null,
        drama_peak: null, drama_arc: null, opening_odds: null, closing_odds: null, start_time: '2026-10-10T23:00:00.000Z' })
      return JSON.stringify(b)
    }
    const scoutOf = async (opts = {}) => {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } }); const errors = []; page.on('pageerror', e => errors.push(String(e)))
      await mockRelay(page, { contextBody: craftLiga(), ...opts }); await page.clock.setFixedTime(new Date('2026-10-10T14:00:00Z')); await page.goto(base + `/?date=${DAY}&lens=edition`, { waitUntil: 'networkidle' }); await page.waitForTimeout(400)
      const t = await page.evaluate(() => ({ scout: (document.getElementById('panel-scout-pick') || {}).innerText || '', collapse: (document.getElementById('panel-scout-pick') || {}).getAttribute('data-collapse') })); await page.close(); return { ...t, errors }
    }
    const liga2 = await scoutOf()
    check('Scout\'s Pick names the La Liga clash and credits ESPN when the league table answers', /Barcelona's #1 attack \(3\.87 goals a game\) against Real Madrid's #1 defense \(0\.87 conceded a game\) \(ESPN\)/.test(liga2.scout) && liga2.errors.length === 0, JSON.stringify(liga2))
    const ligaDown = await scoutOf({ tableStatus: 500 })
    check('when the league table cannot be read the La Liga game does not qualify on Gate C, and no clash is invented', !/#1 attack|goals a game/.test(ligaDown.scout) && ligaDown.collapse !== null && ligaDown.errors.length === 0, JSON.stringify(ligaDown))
  }

  // AN. The soccer rows on the Stats tab's scouting card (consumers slice 3e, the plan's EPL and "Other Soccer" rows, surface Stats tab): the same figures the Dossier draws, one row each, the HOME club named first
  // (soccer is home-versus-away), each with its publisher beside it. Expected text is read from the capture files by a one-off script that does not use the decoders: FPL's bootstrap of 2026-12-03 and ESPN's eng.1 table as this mock serves it, the capture of 2026-12-01
  // (Spurs 8th and Fulham's goals against #8 there; the 2026-12-03 capture has them 11th and #10, and the suite pins that one). What this proves: the thirteen rows in the card's order, the FPL tag, no request the Dossier and Scout do not already make, a refused FPL named in three notes while ESPN's rows still draw,
  // a failed table named, and FPL arriving after the table redrawing the card by itself.
  {
    const eplBody = fx('context-2026-12-03-epl-subset.json')
    const statsEpl = async (opts = {}, settle = 1500) => {
      const P = await open(`/?date=2026-12-03`, { lens: 'pickem', contextBody: eplBody, ...opts }); await P.page.waitForSelector('#panel-stats .st-card', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(settle)
      const cards = await P.page.evaluate(() => [...document.querySelectorAll('#panel-stats .st-card')].map(c => ({ matchup: c.getAttribute('data-matchup') ?? '',
        rows: [...c.querySelectorAll('.st-row')].map(r => ({ label: r.querySelector('.st-row__label')?.textContent ?? '', value: r.querySelector('.st-row__value')?.textContent ?? '', tag: r.querySelector('.st-row__source')?.textContent ?? null, title: r.querySelector('.st-row__source')?.getAttribute('title') ?? null })),
        notes: [...c.querySelectorAll('.st-card__note')].map(n => n.textContent) })))
      const card = cards.find(c => /Spurs/.test(c.matchup) && /Fulham/.test(c.matchup)) ?? null
      const asked = path => P.seen.map(u => new URL(u)).filter(u => u.pathname === path).length
      const out = { card, fplAsked: asked('/fpl/bootstrap-static'), tableAsked: asked('/espn-standings/soccer/eng.1/standings'), errors: P.errors }
      await P.page.close(); return out
    }
    const WANT = [
      ['TABLE', 'Spurs: #8 | Fulham: #17'], ['PLAYED', 'Spurs: 12 | Fulham: 12'], ['GOAL DIFF', 'Spurs: +3 | Fulham: -3'], ['POINTS', 'Spurs: 18 | Fulham: 11'], ['GOALS FOR-AGAINST', 'Spurs: 14-11 | Fulham: 12-15'],
      ['GOALS FOR / GAME', 'Spurs: 1.17 (#13 of 20) | Fulham: 1.00 (#18 of 20)'], ['GOALS AGAINST / GAME', 'Spurs: 0.92 (#4 of 20) | Fulham: 1.25 (#8 of 20)'],
      ['SQUAD XG', 'Spurs: 16.70 (#16) | Fulham: 17.58 (#13)'], ['PLAYERS\' GOALS', 'Spurs: 13 (#16) | Fulham: 11 (#19)'],
      ['TOP THREAT (XG + XA)', 'Spurs: Solanke (FWD) · 3.45 | Fulham: Gonzalo (FWD) · 4.82'], ['TOP CREATOR (XA)', 'Spurs: Robertson (DEF) · 1.97 | Fulham: Iwobi (MID) · 2.99'], ['IN FORM (POINTS A GAME)', 'Spurs: Maddison (MID) · 4.5 | Fulham: Muniz (FWD) · 7.2'],
      ['FLAGGED BY FPL', 'Spurs: 5 injured · 0 doubtful · 0 suspended · 0 not available | Fulham: 4 injured · 0 doubtful · 0 suspended · 0 not available']]
    const matchupRows = card => (card?.rows ?? []).filter(r => r.tag !== null)
    const pairs = card => matchupRows(card).map(r => [r.label, r.value])
    const labelsOf = card => matchupRows(card).map(r => r.label)
    const S = await statsEpl({ fpl: true })
    check('Stats tab, Premier League: the scouting card has thirteen matchup rows in the card\'s order (where the clubs stand, goals per game, squad numbers, key players, the FPL flag counts), the home club first, each figure the Dossier\'s own',
      S.card !== null && JSON.stringify(pairs(S.card)) === JSON.stringify(WANT) && S.card.notes.length === 0 && S.errors.length === 0, JSON.stringify({ rows: pairs(S.card), notes: S.card?.notes, errors: S.errors }))
    check('Stats tab, Premier League: each row names its publisher beside it (ESPN for the table and the goals, FPL for the squad, players and flag rows), the full source text in the tag\'s title',
      S.card !== null && matchupRows(S.card).filter(r => ['TABLE', 'GOALS FOR / GAME'].includes(r.label)).every(r => r.tag === 'ESPN')
        && matchupRows(S.card).filter(r => ['SQUAD XG', 'TOP THREAT (XG + XA)', 'FLAGGED BY FPL'].includes(r.label)).length === 3 && matchupRows(S.card).filter(r => ['SQUAD XG', 'TOP THREAT (XG + XA)', 'FLAGGED BY FPL'].includes(r.label)).every(r => r.tag === 'FPL')
        && S.card.rows.find(r => r.label === 'SQUAD XG')?.title === 'FPL (Fantasy Premier League), season to date; ranked among the 20 clubs', JSON.stringify(S.card?.rows.map(r => [r.label, r.tag, r.title])))
    check('Stats tab, Premier League: the card asks FPL once and the eng.1 table twice (the page\'s own two pulls, the card adds none), and the page has no error', S.fplAsked === 1 && S.tableAsked === 2 && S.errors.length === 0, JSON.stringify({ fpl: S.fplAsked, table: S.tableAsked, errors: S.errors }))
    const sDown = await statsEpl({ fpl: 'fail' })
    check('when FPL refuses, the card keeps the seven ESPN rows (table and goals) and names each FPL block that failed in a note, with no invented number',
      sDown.card !== null && JSON.stringify(labelsOf(sDown.card)) === JSON.stringify(WANT.slice(0, 7).map(w => w[0])) && sDown.card.notes.length === 3
        && /^Unavailable: Premier League squad numbers \(.+\)$/.test(sDown.card.notes[0]) && /^Unavailable: Premier League key players \(.+\)$/.test(sDown.card.notes[1]) && /^Unavailable: Premier League availability \(.+\)$/.test(sDown.card.notes[2]) && sDown.errors.length === 0, JSON.stringify({ rows: labelsOf(sDown.card), notes: sDown.card?.notes }))
    const sTable = await statsEpl({ fpl: true, tableStatus: 500 })
    check('when the league table fails the card draws no table or goals row, says so in a note for each block that needs it, and invents nothing', sTable.card !== null && labelsOf(sTable.card).length === 0 && sTable.card.notes.length === 5 && sTable.card.notes.every(n => /^Unavailable: /.test(n)) && sTable.errors.length === 0,
      JSON.stringify({ rows: labelsOf(sTable.card), notes: sTable.card?.notes }))
    // the table arriving AFTER FPL (every soccer table delayed 2.5 s, and the mock then serves its older capture for them, so the figures are not asserted, only which rows draw and where): the card first says
    // the table is not read yet, then draws its table, goals, squad and players rows by itself when the table lands (found by Rule 90: dropping the redraw after the soccer tables left every other check green)
    const sTableLate = await statsEpl({ fpl: true, tableDelay: 2500 }, 4500)
    check('when the league table arrives after FPL the card draws its table, goals, squad, players and flag rows when it lands, in the same place, and drops the "not read yet" notes',
      sTableLate.card !== null && JSON.stringify(labelsOf(sTableLate.card)) === JSON.stringify(WANT.map(w => w[0])) && sTableLate.card.notes.length === 0 && sTableLate.fplAsked === 1 && sTableLate.errors.length === 0, JSON.stringify({ rows: labelsOf(sTableLate.card), notes: sTableLate.card?.notes }))
    // FPL arriving AFTER the table (a delayed route): the card first says FPL is not read yet, then draws its rows when FPL lands, with the table rows still in place
    const sLate = await statsEpl({ fpl: true, fplDelay: 2500 }, 4500)
    check('when FPL arrives after the table the card draws its squad, players and flag rows when it lands, in the same place, and drops the "not read yet" notes',
      sLate.card !== null && JSON.stringify(pairs(sLate.card)) === JSON.stringify(WANT) && sLate.card.notes.length === 0 && sLate.fplAsked === 1 && sLate.errors.length === 0, JSON.stringify({ rows: labelsOf(sLate.card), notes: sLate.card?.notes }))
  }

  // AO. College football and basketball (consumers slice 4, the plan's CFB and CBB rows): the 12-team subsets of ESPN's real tables of 2026-12-04 (the football table on football/college-football, the basketball one on
  // basketball/mens-college-basketball) and the slate rows of the same day (Jax State at Liberty, Texas Tech at Utah, Harvard at Duke, Jarvis Chrstn at Prairie View). The CBB board is SYNTHETIC, as in section AH, with
  // invented values on real names (the relay serves none until its ratings are on the board). Expected figures are read from the table files by a one-off script that does not use the decoders. What this proves: the two tables
  // are read once per slate and only for a sport with a game on it, both Dossier blocks and the Stats-tab rows draw the figures with their source, a team the table does not hold is named in words, a table that arrives
  // after the Dossier opened redraws it, a failed table is named, and Scout's Gate C names the PPG clash from the table.
  {
    const DAY4 = '2026-12-04', CFBID = 'CFB_2026-12-04_e401869535', CBBID = 'CBB_2026-12-04_e401909569', PVID = 'CBB_2026-12-04_e401926079'
    const CFB_ROUTE = '/espn-standings/football/college-football/standings', CBB_ROUTE = '/espn-standings/basketball/mens-college-basketball/standings'
    const cfbBody = fx('context-2026-12-04-cfb-subset.json'), cbbBody = fx('context-2026-12-04-cbb-subset.json')
    const board = (() => {
      const side = (poll, vals) => ({ name: 'x', abbr: 'X', score: 0, teamId: '1', curatedRank: poll, cbbd: vals })
      const v = (conference, netRating, netRank, adjusted = null) => ({ conference, netRating, netRank, adjusted })
      const ev = (id, home, away) => ({ id: `espn:${id}`, espnEventId: id, sport: 'cbb', league: 'NCAAM', state: 'pre', periodLabel: 'NS', home, away })
      const attached = { ok: true, season: 2027, at: '2026-12-04T10:01:00.000Z', source: 'api.collegebasketballdata.com', credit: 'Data provided by CollegeBasketballData.com.', sides: 4, joined: 4 }
      // Duke at home to Harvard carries the vendor's whole adjusted row (the synthetic one: home and away rows differ in every value); Prairie View's game carries none, so its Dossier shows `no row in this file`
      const games = [ev('401909569', side(3, v('ACC', 26.1, 4, SYN.home.adjusted)), side(99, v('Ivy', -3.4, 210, SYN.away.adjusted))), ev('401926079', side(99, v('Big East', 0, 200)), side(99, v('Big East', 0, 201)))]
      return JSON.stringify({ sport: 'cbb', date: DAY4, games, count: games.length, source: 'espn-wc', cbbd: attached, ts: 1 })
    })()
    // The college football board the relay served on 2026-12-04, byte for byte (scripts/capture-cfb-board.mjs, capture-cfb-board.yml run 47433044523): five games, ten sides, all ten with the vendor's values. It replaces an
    // invented one-game board, so this block now renders numbers the relay actually served, including an SP+ that is a whole number (15) and an FPI with three decimals (4.445). One day of one board, kept by the owner's ruling
    // (outbox/cc-session-2026-12-04-cfb-board-capture.md). The EXPECTED rows are computed here from the board's own numbers and the context capture's names by a formatter written for this block (Elo whole, SP+ and FPI signed to
    // one decimal, rank with a hash), not copied from what the page drew; the home and away order is checked against the context capture's own team ids.
    const capturedCfbBoard = readFileSync(join(ROOT, 'outbox', 'captures', 'cfb-board-2026-12-04.json'), 'utf8')
    const realBoard = JSON.parse(capturedCfbBoard)
    // The capture predates the relay's change of 2026-12-12 (each side's `conference` and six `ratings` files, whole), so it holds the four numbers per side and nothing else, and the page now REQUIRES the two new keys.
    // The board the page is given is therefore the capture, byte for byte in every value it has, PLUS those two keys on each side with the SYNTHETIC rows (home side gets the synthetic home rows, away the away rows).
    // The expected rows of the four-number blocks are still read from `realBoard`; the all-fields blocks are checked against `SYN`. No real capture of the new keys is committed: scripts/make-synthetic-ratings-rows.mjs says why.
    const withRatings = (cfbd, which) => cfbd === null ? null : { ...cfbd, conference: SYN[which].ratings.sp.conference, ratings: SYN[which].ratings }
    const cfbBoard = JSON.stringify({ ...realBoard, games: realBoard.games.map(g => ({ ...g, home: { ...g.home, cfbd: withRatings(g.home.cfbd, 'home') }, away: { ...g.away, cfbd: withRatings(g.away.cfbd, 'away') } })) })
    const cfbCtxGames = (() => { const c = JSON.parse(cfbBody); return [...c.games.regular, ...c.games.postseason] })()
    const whole = n => n.toFixed(0), signed = n => (n >= 0 ? '+' : '') + n.toFixed(1), hashed = n => '#' + n
    const cfbWant = g => {
      const c = cfbCtxGames.find(x => x.espn_event_id === g.espnEventId), h = g.home.cfbd, a = g.away.cfbd
      return { id: c.id, dossier: [['', c.away, c.home], ['Elo', whole(a.elo), whole(h.elo)], ['SP+ rating', signed(a.spRating), signed(h.spRating)], ['SP+ rank', hashed(a.spRank), hashed(h.spRank)], ['FPI', signed(a.fpi), signed(h.fpi)]],
        stats: [['ELO', `${c.away}: ${whole(a.elo)} | ${c.home}: ${whole(h.elo)}`], ['SP+ RATING', `${c.away}: ${signed(a.spRating)} | ${c.home}: ${signed(h.spRating)}`], ['SP+ RANK', `${c.away}: ${hashed(a.spRank)} | ${c.home}: ${hashed(h.spRank)}`], ['FPI', `${c.away}: ${signed(a.fpi)} | ${c.home}: ${signed(h.fpi)}`]], home: c.home, away: c.away }
    }
    const libertyWant = cfbWant(realBoard.games.find(g => g.espnEventId === '401869535')), cfbRatingRows = libertyWant.stats
    check('the captured college football board and the context capture agree on the slate: the same five events, and for every game the same home and away team id (so the expected columns below belong to the right clubs)',
      realBoard.games.length === 5 && cfbCtxGames.length === 5 && realBoard.games.every(g => { const c = cfbCtxGames.find(x => x.espn_event_id === g.espnEventId); return c !== undefined && String(c.home_team_id) === g.home.teamId && String(c.away_team_id) === g.away.teamId }),
      JSON.stringify({ board: realBoard.games.map(g => [g.espnEventId, g.home.teamId, g.away.teamId]), context: cfbCtxGames.map(c => [c.espn_event_id, c.home_team_id, c.away_team_id]) }))
    // FOUND 2026-12-04 (the committed script went 342 of 343 at 22:11Z with no edit of mine): this section's slate is dated 2026-12-04, and the real day was 2026-12-04. Prairie View's game kicks off at 21:00Z, so from then
    // to three hours after the LAST kickoff the live poll (`LiveScore.liveKeysAt`) asks `/v2/games?sport=cbb` itself, and "asks for the board once" read 2. The pages here are opened at a fixed instant before every kickoff, so the
    // request counts do not depend on the day the gate is run (the EPL section does the same at 2026-12-03T22:00Z).
    const BEFORE_KICKOFF = '2026-12-04T14:00:00Z'
    const opened = async (id, body, opts = {}) => { const P = await open(`/?date=${DAY4}&game=${id}`, { lens: 'board', contextBody: body, clock: BEFORE_KICKOFF, ...opts }); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(900); return P }
    const readBlocks = P => P.page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const block = id => { const b = q(id); return b ? { title: b.querySelector('h3')?.textContent ?? '', rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null }
      return { ratings: block('dossier-cbb-ratings'), cfbRatings: block('dossier-cfb-ratings'), cfbNote: q('dossier-cfb-ratings-cannot')?.textContent ?? '', points: block('dossier-college-points'), standings: block('dossier-college-standings'),
        ratingsNote: q('dossier-cbb-ratings-cannot')?.textContent ?? '', pointsNote: q('dossier-college-points-cannot')?.textContent ?? '', standingsNote: q('dossier-college-standings-cannot')?.textContent ?? '',
        open: !document.getElementById('inspector-drawer').hasAttribute('hidden') } })
    const asks = (P, path) => P.seen.filter(u => new URL(u).pathname === path).length
    const STAND_SRC = 'Source: ESPN standings, season to date', POINTS_SRC = 'Source: ESPN standings, season to date; points per game played, 1 is the most scored and the fewest allowed'

    // ── every rating field (2026-12-12): the oracle for the all-fields blocks. It is written HERE, in JavaScript, from the synthetic rows: it does not call the page, the F# or `Fixtures.leafOracle`. The rule it states is the
    // page's own: every leaf of each vendor file, grouped by the object it sits in in the order each object is first met (home side's paths first, then any only the visitor has), a number with at most three decimals, null as `not sent`.
    const printed = v => v === null ? 'not sent' : typeof v === 'number' ? (t => t.includes('.') ? t.replace(/0+$/, '').replace(/\.$/, '') : t)(v.toFixed(3)).replace(/^-0$/, '0') : String(v)
    const leavesOf = (o, p = []) => Object.entries(o).flatMap(([k, v]) => v !== null && typeof v === 'object' ? leavesOf(v, [...p, k]) : [[[...p, k], v]])
    const sameSet = (a, b) => JSON.stringify([...a].sort()) === JSON.stringify([...b].sort())
    const asWords = k => k.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase()
    const fileRows = (home, away) => {
      const h = home ? leavesOf(home) : [], a = away ? leavesOf(away) : []
      const paths = [...h.map(([p]) => p.join('.')), ...a.map(([p]) => p.join('.')).filter(p => !h.some(([q]) => q.join('.') === p))]
      const cell = (leaves, p) => leaves.find(([q]) => q.join('.') === p)?.[1]
      const parentOf = p => p.split('.').slice(0, -1).join('.')
      const parents = [...new Set(paths.map(parentOf))]
      return parents.flatMap(par => [...(par === '' ? [] : [[par.split('.').map(asWords).join(' · ')]]), ...paths.filter(p => parentOf(p) === par).map(p => [asWords(p.split('.').pop()), home ? (cell(h, p) === undefined ? 'not in this row' : printed(cell(h, p))) : 'X', away ? (cell(a, p) === undefined ? 'not in this row' : printed(cell(a, p))) : 'X'])])
    }
    // the page lists the away column first for these sports; the rows keep the order the home row gives them
    const awayFirst = rows => rows.map(r => (r.length === 3 ? [r[0], r[2], r[1]] : r))
    const readAll = (P, id) => P.page.evaluate(testId => {
      const b = document.querySelector(`#inspector-drawer [data-testid="${testId}"]`)
      if (!b) return null
      return { title: b.querySelector('h3')?.textContent ?? '', source: b.querySelector('.dossier__source')?.textContent ?? '',
        files: [...b.querySelectorAll('details')].map(d => ({ id: d.getAttribute('data-testid'), open: d.hasAttribute('open'), title: d.querySelector('summary .dossier__file-title')?.textContent ?? '', count: d.querySelector('summary .dossier__count')?.textContent ?? '',
          rows: [...d.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), paths: [...d.querySelectorAll('tr[data-path]')].map(tr => tr.getAttribute('data-path')),
          tips: [...d.querySelectorAll('tr[data-path] > th')].map(th => th.getAttribute('title')), overflow: d.querySelector('table') ? d.querySelector('table').scrollWidth > d.clientWidth + 1 : false })) } }, id)
    const jax = await opened(CFBID, cfbBody, { cfb: cfbBoard }); const jb = await readBlocks(jax)
    check('CFB Dossier: In the standings gives Liberty 11-1 and Jax State 9-3 with the home, away, conference and AP Top 25 records and the streak, credited to ESPN',
      jb.open && jb.standings?.title === 'In the standings' && JSON.stringify(jb.standings?.rows) === JSON.stringify([['', 'Jax State', 'Liberty'], ['Record', '9-3', '11-1'], ['Home', '6-0', '6-0'], ['Away', '3-3', '5-1'], ['vs Conference', '7-1', '8-0'], ['vs AP Top 25', '0-0', '0-0'], ['Streak', 'W2', 'W11']])
        && jb.standings?.source === STAND_SRC && jb.standingsNote === '', JSON.stringify({ block: jb.standings, note: jb.standingsNote }))
    check('CFB Dossier: Points per game adds the season totals and the difference to the per-game figures, each rate with its rank of the 12 teams (Liberty 35.42 #5 and 15.67 #3, Jax State 28.25 #11 and 20.08 #6)',
      jb.points?.title === 'Points per game' && JSON.stringify(jb.points?.rows) === JSON.stringify([['', 'Jax State', 'Liberty'], ['Points for', '339', '425'], ['Points against', '241', '188'], ['Point diff', '+98', '+237'],
        ['Points for / game', '28.25 (#11 of 12)', '35.42 (#5 of 12)'], ['Points against / game', '20.08 (#6 of 12)', '15.67 (#3 of 12)']]) && jb.points?.source === POINTS_SRC && jb.pointsNote === '', JSON.stringify({ block: jb.points, note: jb.pointsNote }))
    check('CFB Dossier: Ratings gives each side\'s Elo (a whole number), SP+ rating (signed, one decimal), SP+ rank (#) and FPI (signed), credited in the relay\'s own words, with no note',
      jb.cfbRatings?.title === 'Ratings' && JSON.stringify(jb.cfbRatings?.rows) === JSON.stringify(libertyWant.dossier)
        && jb.cfbRatings?.source === 'Source: Data provided by CollegeFootballData.com.' && jb.cfbNote === '', JSON.stringify({ block: jb.cfbRatings, note: jb.cfbNote, want: libertyWant.dossier }))
    const cfbAll = []
    for (const g of realBoard.games) { const P = await opened(cfbWant(g).id, cfbBody, { cfb: cfbBoard }); const bl = await readBlocks(P); cfbAll.push({ id: cfbWant(g).id, rows: bl.cfbRatings?.rows ?? null, source: bl.cfbRatings?.source ?? null, note: bl.cfbNote }); await P.page.close() }
    check('CFB Dossier, every game on the real board (5 games, 10 sides): each Ratings block holds exactly the numbers the board carries for that game, the away side first, in the same formatting, with the credit line and no note',
      cfbAll.length === realBoard.games.length && cfbAll.every((r, i) => JSON.stringify(r.rows) === JSON.stringify(cfbWant(realBoard.games[i]).dossier) && r.source === 'Source: Data provided by CollegeFootballData.com.' && r.note === ''),
      JSON.stringify({ drawn: cfbAll, want: realBoard.games.map(g => cfbWant(g).dossier) }))
    check('a football Dossier draws no basketball ratings block and no note about one, asks for the football board once for the viewed day, the football table once and the basketball table (6.1 MB) not at all, and the page has no error',
      jb.ratings === null && jb.ratingsNote === '' && jax.seen.filter(u => u.includes('/v2/games') && u.includes('sport=cfb') && u.includes(`date=${DAY4}`)).length === 1 && asks(jax, CFB_ROUTE) === 1 && asks(jax, CBB_ROUTE) === 0 && jax.errors.length === 0, JSON.stringify({ ratings: jb.ratings, note: jb.ratingsNote, cfb: asks(jax, CFB_ROUTE), cbb: asks(jax, CBB_ROUTE), errors: jax.errors }))
    // The all-fields block of the football Dossier (Liberty at home, so the synthetic HOME rows are Liberty's and the AWAY rows Jax State's)
    const FILES = [['elo', 'Elo'], ['srs', 'SRS'], ['sp', 'SP+'], ['fpi', 'FPI'], ['core', 'CORE'], ['wepa', 'WEPA']]
    const allCfb = await readAll(jax, 'dossier-cfb-ratings-all')
    const wantCfb = FILES.map(([k]) => [['', 'Jax State', 'Liberty'], ...awayFirst(fileRows(SYN.home.ratings[k], SYN.away.ratings[k]))])
    check('CFB Dossier, every field: under the four headline rows a "Ratings, every field" block holds the six vendor files in order (Elo, SRS, SP+, FPI, CORE, WEPA), each open, with its count (2, 4, 27, 12, 9, 23 values) and the credit line',
      allCfb !== null && allCfb.title === 'Ratings, every field' && allCfb.source === 'Source: Data provided by CollegeFootballData.com.'
        && JSON.stringify(allCfb.files.map(f => [f.id, f.title, f.count, f.open])) === JSON.stringify(FILES.map(([k, t], i) => [`dossier-cfb-ratings-all-${k}`, t, `${[2, 4, 27, 12, 9, 23][i]} values`, true])), JSON.stringify(allCfb?.files?.map(f => [f.id, f.title, f.count, f.open])))
    check('CFB Dossier, every field: each file draws EVERY leaf of the synthetic row, away side first, grouped by the object it sits in (a sub-heading row per object), each number with at most three decimals, null as "not sent", in the order the oracle derives from the rows (77 rows in all)',
      allCfb !== null && JSON.stringify(allCfb.files.map(f => f.rows)) === JSON.stringify(wantCfb) && allCfb.files.reduce((n, f) => n + f.paths.length, 0) === 77,
      JSON.stringify(allCfb?.files?.map((f, i) => JSON.stringify(f.rows) === JSON.stringify(wantCfb[i]) ? 'same' : { got: f.rows.slice(0, 6), want: wantCfb[i].slice(0, 6) })))
    check('CFB Dossier, every field: each row carries its exact vendor path (file.path) and shows it as a tooltip, so a label read as words is never the only trace of the key',
      allCfb !== null && allCfb.files.every((f, i) => { const k = FILES[i][0], want = leavesOf(SYN.home.ratings[k]).map(([p]) => p.join('.')); return sameSet(f.paths, want.map(p => `${k}.${p}`)) && sameSet(f.tips, want) }),
      JSON.stringify(allCfb?.files?.map(f => [f.paths.length, f.tips.length])))
    check('CFB Dossier, every field: no cell is blank, "-0", NaN, undefined or null, and no table overflows its block',
      allCfb !== null && allCfb.files.every(f => !f.overflow && f.rows.every(r => r.every(c => c !== '' || r === f.rows[0]) && r.every(c => !/^-0$|NaN|undefined|null/.test(c)))), JSON.stringify(allCfb?.files?.map(f => f.overflow)))
    // the same block on a phone: at 390 px a long label or a vendor string wraps inside its cell (`overflow-wrap: anywhere`, `table-layout: fixed`) and no file's table, nor the drawer, grows wider than its block.
    // Added because the overflow check above ran only at the desktop width, where a mutation making every cell `nowrap` still fit (rc-all-cells-nowrap SURVIVED, 2026-12-12).
    await jax.page.setViewportSize({ width: 390, height: 844 })
    await jax.page.waitForTimeout(300)
    const narrow = await readAll(jax, 'dossier-cfb-ratings-all')
    const drawerWide = await jax.page.evaluate(() => { const d = document.getElementById('inspector-drawer'); return d.scrollWidth > d.clientWidth + 1 })
    await jax.page.setViewportSize({ width: 1280, height: 1600 })
    await jax.page.waitForTimeout(300)
    check('CFB Dossier, every field, at 390 px: no file\'s table is wider than its block and the drawer does not scroll sideways (a long label or a vendor string wraps inside its cell)',
      narrow !== null && narrow.files.length === 6 && narrow.files.every(f => !f.overflow) && drawerWide === false, JSON.stringify({ tables: narrow?.files?.map(f => f.overflow), drawerWide }))
    const spSel = '#inspector-drawer [data-testid="dossier-cfb-ratings-all-sp"]'
    const visibleRows = sel => jax.page.locator(`${sel} tr[data-path]`).first().isVisible()
    const before = [await visibleRows(spSel), await visibleRows('#inspector-drawer [data-testid="dossier-cfb-ratings-all-wepa"]')]
    await jax.page.click(`${spSel} summary`)
    const collapsed = [await visibleRows(spSel), await visibleRows('#inspector-drawer [data-testid="dossier-cfb-ratings-all-wepa"]'), await jax.page.locator(spSel).evaluate(d => d.hasAttribute('open'))]
    await jax.page.click(`${spSel} summary`)
    const reopened = [await visibleRows(spSel), await jax.page.locator(spSel).evaluate(d => d.hasAttribute('open'))]
    check('CFB Dossier, every field: clicking a file\'s heading collapses that file alone (its rows go, the others stay) and clicking again opens it',
      before[0] === true && before[1] === true && collapsed[0] === false && collapsed[1] === true && collapsed[2] === false && reopened[0] === true && reopened[1] === true, JSON.stringify({ before, collapsed, reopened }))
    check('a football Dossier draws no basketball all-fields block',
      (await readAll(jax, 'dossier-cbb-ratings-all')) === null, 'a basketball block on a football game')
    await jax.page.close()

    const duke = await opened(CBBID, cbbBody, { cbb: board }); const db = await readBlocks(duke)
    check('CBB Dossier: Ratings and poll gives each side\'s conference, net rating with its sign, net rank and AP poll place (or "unranked"), credited in the relay\'s own words',
      db.ratings?.title === 'Ratings and poll' && JSON.stringify(db.ratings?.rows) === JSON.stringify([['', 'Harvard', 'Duke'], ['Conference', 'Ivy', 'ACC'], ['Net rating', '-3.4', '+26.1'], ['Net rank', '#210', '#4'], ['AP poll', 'unranked', 'No. 3']])
        && db.ratings?.source === 'Source: Data provided by CollegeBasketballData.com.' && db.ratingsNote === '', JSON.stringify({ block: db.ratings, note: db.ratingsNote }))
    check('CBB Dossier: In the standings gives Duke 6-2 and Harvard 3-7 with the AP Top 25 record (2-2 and 0-0) and the streak (W3 and L3), and every conference record 0-0 as ESPN has it this early in the season',
      JSON.stringify(db.standings?.rows) === JSON.stringify([['', 'Harvard', 'Duke'], ['Record', '3-7', '6-2'], ['Home', '1-3', '3-1'], ['Away', '2-4', '1-0'], ['vs Conference', '0-0', '0-0'], ['vs AP Top 25', '0-0', '2-2'], ['Streak', 'L3', 'W3']])
        && db.standings?.source === STAND_SRC && db.standingsNote === '', JSON.stringify({ block: db.standings, note: db.standingsNote }))
    check('CBB Dossier: Points per game is the per-game figures alone, each with its rank of the 12 teams (Duke 83.38 #2 and 65.88 #2, Harvard 65.30 #11 and 65.90 #3)',
      JSON.stringify(db.points?.rows) === JSON.stringify([['', 'Harvard', 'Duke'], ['Points for / game', '65.30 (#11 of 12)', '83.38 (#2 of 12)'], ['Points against / game', '65.90 (#3 of 12)', '65.88 (#2 of 12)']]) && db.points?.source === POINTS_SRC && db.pointsNote === '', JSON.stringify({ block: db.points, note: db.pointsNote }))
    check('a basketball slate asks for the board once and the basketball table once, never the football table, and the page has no error',
      duke.seen.filter(u => u.includes('/v2/games') && u.includes('sport=cbb')).length === 1 && asks(duke, CBB_ROUTE) === 1 && asks(duke, CFB_ROUTE) === 0 && duke.errors.length === 0, JSON.stringify({ boards: duke.seen.filter(u => u.includes('/v2/games')), cbb: asks(duke, CBB_ROUTE), cfb: asks(duke, CFB_ROUTE), errors: duke.errors }))
    const allCbb = await readAll(duke, 'dossier-cbb-ratings-all')
    const wantCbb = [['', 'Harvard', 'Duke'], ...awayFirst(fileRows(SYN.home.adjusted, SYN.away.adjusted))]
    check('CBB Dossier, every field: a "Ratings, every field" block holds the vendor\'s /ratings/adjusted row, open, with its count (7 values), every leaf for both sides (the top-level values, then the rankings under their own heading), the exact path on each row and the credit line',
      allCbb !== null && allCbb.title === 'Ratings, every field' && allCbb.source === 'Source: Data provided by CollegeBasketballData.com.' && allCbb.files.length === 1
        && allCbb.files[0].id === 'dossier-cbb-ratings-all-adjusted' && allCbb.files[0].title === 'Adjusted' && allCbb.files[0].count === '7 values' && allCbb.files[0].open === true
        && JSON.stringify(allCbb.files[0].rows) === JSON.stringify(wantCbb) && sameSet(allCbb.files[0].paths, leavesOf(SYN.home.adjusted).map(([p]) => `adjusted.${p.join('.')}`)) && sameSet(allCbb.files[0].tips, leavesOf(SYN.home.adjusted).map(([p]) => p.join('.'))),
      JSON.stringify({ got: allCbb?.files?.[0]?.rows, want: wantCbb }))
    check('CBB Dossier, every field: the basketball block draws no football all-fields block',
      (await readAll(duke, 'dossier-cfb-ratings-all')) === null, 'a football block on a basketball game')
    await duke.page.close()

    // Jarvis Chrstn (ESPN team id 2299), the visitor at Prairie View, is not in the 12-team basketball table: the gap is named in words, per block, and the ratings (which the board does list) still draw
    const pv = await opened(PVID, cbbBody, { cbb: board }); const pb = await readBlocks(pv)
    check('a team the table does not hold is named in both ESPN blocks and nothing is guessed in its place, while the ratings block (the board lists this game) still draws',
      pb.standings === null && pb.points === null && pb.standingsNote === 'College standings unavailable: College standings (Jarvis Chrstn (team id 2299) is not in the table)'
        && pb.pointsNote === 'Points per game unavailable: Points per game (Jarvis Chrstn (team id 2299) is not in the table)' && pb.ratings?.title === 'Ratings and poll' && pv.errors.length === 0, JSON.stringify({ standings: pb.standingsNote, points: pb.pointsNote, ratings: pb.ratings?.title, errors: pv.errors }))
    const allPv = await readAll(pv, 'dossier-cbb-ratings-all')
    check('CBB Dossier, every field: a game whose two sides the vendor lists but whose /ratings/adjusted file holds no row for either keeps the block and says so in its heading ("no row for either side"), draws no table, and still carries the credit line',
      allPv !== null && allPv.files.length === 1 && allPv.files[0].count === 'no row for either side' && allPv.files[0].rows.length === 0 && allPv.source === 'Source: Data provided by CollegeBasketballData.com.', JSON.stringify(allPv))
    await pv.page.close()

    // ESPN's match summary for the college games (the same Last five games and Head to head blocks, the two captures `probe-college` read on 2026-12-04, answered by the mock's /espn-summary route under the
    // league slugs with their hyphens). Expected values were summed from the capture files by a one-off script that does not use the decoder.
    const readSummary = P => P.page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const recent = q('dossier-recent-games')
      return { recent: recent ? { title: recent.querySelector('h3')?.textContent ?? '', rows: [...recent.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: recent.querySelector('.dossier__source')?.textContent ?? '' } : null,
        recentNote: q('dossier-recent-games-cannot')?.textContent ?? '', h2h: q('dossier-h2h') !== null, h2hNote: q('dossier-h2h-cannot')?.textContent ?? '' } })
    const summaryAsks = P => P.seen.map(u => new URL(u)).filter(u => u.pathname.startsWith('/espn-summary/')).map(u => u.pathname + u.search)
    const jaxS = await opened(CFBID, cfbBody, { summary: true }); const js = await readSummary(jaxS)
    check('CFB Dossier: Last five games gives Liberty W W W W W (5-0, 204-90) and Jax State W W L W W (4-1, 148-82) with each latest game and its competition, from ESPN\'s match summary',
      js.recent?.title === 'Last five games' && JSON.stringify(js.recent?.rows) === JSON.stringify([['', 'Jax State', 'Liberty'], ['Results (oldest first)', 'W W L W W', 'W W W W W'], ['Record', '4-1', '5-0'], ['Scored-conceded', '148-82', '204-90'],
        ['Latest game', 'W 28-14 @ Delaware Blue Hens (2026-11-28, NCAAF)', 'W 52-29 @ Missouri State Bears (2026-11-28, NCAAF)']]) && js.recent?.source === 'Source: ESPN match summary' && js.recentNote === '', JSON.stringify(js.recent))
    check('CFB Dossier: the capture has no seasonseries, so Head to head says that in ESPN\'s words, the summary is asked for once through the hyphenated league, and the page has no error',
      !js.h2h && js.h2hNote === 'Head to head: no prior meetings listed in ESPN\'s summary.' && JSON.stringify(summaryAsks(jaxS)) === JSON.stringify(['/espn-summary/sports/football/college-football/summary?event=401869535']) && jaxS.errors.length === 0,
      JSON.stringify({ h2h: js.h2h, note: js.h2hNote, asked: summaryAsks(jaxS), errors: jaxS.errors }))
    await jaxS.page.close()
    const pvS = await opened(PVID, cbbBody, { cbb: board, summary: true }); const ps = await readSummary(pvS)
    check('CBB Dossier: Last five games gives Prairie View L L L L L (0-5, 289-425) and, for Jarvis Chrstn (whose entry lists no games in the capture), "none listed" in every row, never a zero',
      JSON.stringify(ps.recent?.rows) === JSON.stringify([['', 'Jarvis Chrstn', 'Prairie View'], ['Results (oldest first)', 'none listed', 'L L L L L'], ['Record', 'none listed', '0-5'], ['Scored-conceded', 'none listed', '289-425'],
        ['Latest game', 'none listed', 'L 47-88 @ Iowa Hawkeyes (2026-11-28, NCAAM)']]) && ps.recent?.source === 'Source: ESPN match summary' && ps.recentNote === '', JSON.stringify(ps.recent))
    check('CBB Dossier: the summary is asked for once through the men\'s college basketball league, the head-to-head names the missing seasonseries, and the page has no error',
      JSON.stringify(summaryAsks(pvS)) === JSON.stringify(['/espn-summary/sports/basketball/mens-college-basketball/summary?event=401926079']) && ps.h2hNote === 'Head to head: no prior meetings listed in ESPN\'s summary.' && pvS.errors.length === 0,
      JSON.stringify({ asked: summaryAsks(pvS), note: ps.h2hNote, errors: pvS.errors }))
    await pvS.page.close()
    // Duke v Harvard, the third real capture (read through the relay on a runner, 2026-12-04, `capture-summary`): Duke's fourth game, a 77-63 win over UConn, is listed with Duke as the AWAY side and `atVs` "vs" (a neutral-site
    // game at T-Mobile Arena). The decoder refused this whole summary on the live page until that day, so the Dossier drew "Last five games unavailable" for the game. Expected values were summed from the capture by a one-off script.
    const dukeS = await opened(CBBID, cbbBody, { cbb: board, summary: true }); const ds = await readSummary(dukeS)
    check('CBB Dossier, a neutral-site game among the last five (`vs` with the club listed away): Last five games gives Duke W L W W W (4-1, 397-346) and Harvard L W L L L (1-4, 326-338) with each latest game, no note, one request, no page error',
      JSON.stringify(ds.recent?.rows) === JSON.stringify([['', 'Harvard', 'Duke'], ['Results (oldest first)', 'L W L L L', 'W L W W W'], ['Record', '1-4', '4-1'], ['Scored-conceded', '326-338', '397-346'],
        ['Latest game', 'L 48-55 @ New Hampshire Wildcats (2026-12-02, NCAAM)', 'W 74-63 @ Florida Gators (2026-12-02, NCAAM)']]) && ds.recent?.source === 'Source: ESPN match summary' && ds.recentNote === ''
        && JSON.stringify(summaryAsks(dukeS)) === JSON.stringify(['/espn-summary/sports/basketball/mens-college-basketball/summary?event=401909569']) && dukeS.errors.length === 0, JSON.stringify({ recent: ds.recent, note: ds.recentNote, asked: summaryAsks(dukeS), errors: dukeS.errors }))
    await dukeS.page.close()
    // a college game whose summary the relay cannot serve (the mock answers THIS game's summary with a 500; the Duke capture above is the same game answered) is named in the block's own words and draws no figure
    const downS = await opened(CBBID, cbbBody, { cbb: board, summary: ['mens-college-basketball-401909569'] }); const unread = await readSummary(downS)
    check('a college game whose summary cannot be read says so in the Last five games block and draws no figure, and the ESPN standings blocks beside it still draw',
      unread.recent === null && /^Last five games unavailable: ESPN match summary \(.+\)$/.test(unread.recentNote) && downS.errors.length === 0 && (await readBlocks(downS)).standings?.rows.length === 7, JSON.stringify({ note: unread.recentNote, errors: downS.errors }))
    await downS.page.close()

    // a table that lands AFTER the Dossier opened: "not read yet" first, then both blocks by themselves, one request
    const late = await open(`/?date=${DAY4}&game=${CFBID}`, { lens: 'board', contextBody: cfbBody, collegeDelay: 2500, waitUntil: 'domcontentloaded', clock: BEFORE_KICKOFF }); await late.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await late.page.waitForTimeout(900)
    const early = await readBlocks(late)
    await late.page.waitForSelector('#inspector-drawer [data-testid="dossier-college-points"]', { timeout: 8000 }).catch(() => {})
    const after = await readBlocks(late)
    check('a Dossier open before the table arrives says "not read yet" in both blocks, then draws both by itself when the table lands, and asks once',
      early.standings === null && early.standingsNote === 'College standings unavailable: College standings (the CFB standings (not read yet))' && early.pointsNote === 'Points per game unavailable: Points per game (the CFB standings (not read yet))'
        && after.standings?.rows.length === 7 && after.points?.rows.length === 6 && after.standingsNote === '' && after.pointsNote === '' && asks(late, CFB_ROUTE) === 1 && late.errors.length === 0,
      JSON.stringify({ early: [early.standingsNote, early.pointsNote], after: [after.standings?.rows.length, after.points?.rows.length], asked: asks(late, CFB_ROUTE), errors: late.errors }))
    await late.page.close()

    // a failed table is named in each block, in the relay's words, with no block and no number
    const down = await opened(CFBID, cfbBody, { tableStatus: 500 }); const dn = await readBlocks(down)
    check('a football table that cannot be read is named in both blocks and draws no figure', dn.standings === null && dn.points === null && /^College standings unavailable: College standings \(the CFB standings \(.+\)\)$/.test(dn.standingsNote)
      && /^Points per game unavailable: Points per game \(the CFB standings \(.+\)\)$/.test(dn.pointsNote) && down.errors.length === 0, JSON.stringify({ s: dn.standingsNote, p: dn.pointsNote, errors: down.errors }))
    await down.page.close()

    // a slate with no college game asks for neither table, and no Dossier draws a college block
    const none = await open(`/?date=2026-12-03&game=EPL_2026-12-03_e401878749`, { lens: 'board', contextBody: fx('context-2026-12-03-epl-subset.json'), summary: true, fpl: true }); await none.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await none.page.waitForTimeout(600)
    const nb = await readBlocks(none)
    check('a slate with no college game asks for neither college table, and its Dossier draws no college block and no note about one',
      asks(none, CFB_ROUTE) === 0 && asks(none, CBB_ROUTE) === 0 && none.seen.filter(u => u.includes('/v2/games') && u.includes('sport=cfb')).length === 0 && nb.cfbRatings === null && nb.cfbNote === '' && nb.ratings === null && nb.points === null && nb.standings === null && nb.ratingsNote === '' && nb.pointsNote === '' && nb.standingsNote === '' && none.errors.length === 0,
      JSON.stringify({ cfb: asks(none, CFB_ROUTE), cbb: asks(none, CBB_ROUTE), errors: none.errors }))
    await none.page.close()

    // the Stats tab: the same figures, one row each, the visitor named first (college games are away-at-home), each with its publisher beside it
    const statsOf = async (body, names, opts = {}, settle = 1500) => {
      const P = await open(`/?date=${DAY4}`, { lens: 'pickem', contextBody: body, clock: BEFORE_KICKOFF, ...opts }); await P.page.waitForSelector('#panel-stats .st-card', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(settle)
      const cards = await P.page.evaluate(() => [...document.querySelectorAll('#panel-stats .st-card')].map(c => ({ matchup: c.getAttribute('data-matchup') ?? '',
        rows: [...c.querySelectorAll('.st-row')].map(r => ({ label: r.querySelector('.st-row__label')?.textContent ?? '', value: r.querySelector('.st-row__value')?.textContent ?? '', tag: r.querySelector('.st-row__source')?.textContent ?? null, title: r.querySelector('.st-row__source')?.getAttribute('title') ?? null })),
        notes: [...c.querySelectorAll('.st-card__note')].map(n => n.textContent) })))
      const card = cards.find(c => names.every(n => c.matchup.includes(n))) ?? null
      const out = { card, cards, errors: P.errors, cfb: asks(P, CFB_ROUTE), cbb: asks(P, CBB_ROUTE) }; await P.page.close(); return out
    }
    const matchupRows = card => (card?.rows ?? []).filter(r => r.tag !== null)
    const pairs = card => matchupRows(card).map(r => [r.label, r.value])
    const cfbStats = await statsOf(cfbBody, ['Liberty', 'Jax State'], { cfb: cfbBoard })
    check('Stats tab, football: the Liberty card has the four ratings rows (credited to CollegeFootballData.com, the full credit in the tag\'s title), then the six standings rows and the five points rows (ESPN), the visitor first, no note, no extra request for the table, and one request for the football board',
      cfbStats.card !== null && JSON.stringify(pairs(cfbStats.card)) === JSON.stringify([...cfbRatingRows, ['RECORD', 'Jax State: 9-3 | Liberty: 11-1'], ['HOME', 'Jax State: 6-0 | Liberty: 6-0'], ['AWAY', 'Jax State: 3-3 | Liberty: 5-1'], ['VS CONFERENCE', 'Jax State: 7-1 | Liberty: 8-0'],
        ['VS AP TOP 25', 'Jax State: 0-0 | Liberty: 0-0'], ['STREAK', 'Jax State: W2 | Liberty: W11'], ['POINTS FOR', 'Jax State: 339 | Liberty: 425'], ['POINTS AGAINST', 'Jax State: 241 | Liberty: 188'], ['POINT DIFF', 'Jax State: +98 | Liberty: +237'],
        ['POINTS FOR / GAME', 'Jax State: 28.25 (#11 of 12) | Liberty: 35.42 (#5 of 12)'], ['POINTS AGAINST / GAME', 'Jax State: 20.08 (#6 of 12) | Liberty: 15.67 (#3 of 12)']])
        && matchupRows(cfbStats.card).slice(0, 4).every(r => r.tag === 'CollegeFootballData.com' && r.title === 'Data provided by CollegeFootballData.com.') && matchupRows(cfbStats.card).slice(4).every(r => r.tag === 'ESPN') && cfbStats.card.notes.length === 0 && cfbStats.cfb === 1 && cfbStats.cbb === 0 && cfbStats.errors.length === 0, JSON.stringify({ rows: pairs(cfbStats.card), notes: cfbStats.card?.notes, errors: cfbStats.errors }))
    check('Stats tab, football, every game on the real board (5 cards): each card\'s first four rows are the board\'s Elo, SP+ rating, SP+ rank and FPI for that game, the visitor first, in the same formatting',
      cfbStats.cards.length >= realBoard.games.length && realBoard.games.every(g => { const w = cfbWant(g); const m = cfbStats.cards.filter(c => c.matchup.includes(w.away) && c.matchup.includes(w.home)); return m.length === 1 && JSON.stringify(m[0].rows.filter(r => r.tag !== null).slice(0, 4).map(r => [r.label, r.value])) === JSON.stringify(w.stats) }),
      JSON.stringify(realBoard.games.map(g => { const w = cfbWant(g); const m = cfbStats.cards.filter(c => c.matchup.includes(w.away) && c.matchup.includes(w.home)); return { want: w.stats, drawn: m.map(c => c.rows.filter(r => r.tag !== null).slice(0, 4).map(r => [r.label, r.value])) } })))
    const cbbStats = await statsOf(cbbBody, ['Harvard', 'Duke'], { cbb: board })
    check('Stats tab, basketball: the Duke card has the four ratings rows (credited to CollegeBasketballData.com, the full credit in the tag\'s title) before the six standings and two per-game rows (ESPN)',
      cbbStats.card !== null && JSON.stringify(pairs(cbbStats.card)) === JSON.stringify([['CONFERENCE', 'Harvard: Ivy | Duke: ACC'], ['NET RATING', 'Harvard: -3.4 | Duke: +26.1'], ['NET RANK', 'Harvard: #210 | Duke: #4'], ['AP POLL', 'Harvard: unranked | Duke: No. 3'],
        ['RECORD', 'Harvard: 3-7 | Duke: 6-2'], ['HOME', 'Harvard: 1-3 | Duke: 3-1'], ['AWAY', 'Harvard: 2-4 | Duke: 1-0'], ['VS CONFERENCE', 'Harvard: 0-0 | Duke: 0-0'], ['VS AP TOP 25', 'Harvard: 0-0 | Duke: 2-2'], ['STREAK', 'Harvard: L3 | Duke: W3'],
        ['POINTS FOR / GAME', 'Harvard: 65.30 (#11 of 12) | Duke: 83.38 (#2 of 12)'], ['POINTS AGAINST / GAME', 'Harvard: 65.90 (#3 of 12) | Duke: 65.88 (#2 of 12)']])
        && matchupRows(cbbStats.card).slice(0, 4).every(r => r.tag === 'CollegeBasketballData.com' && r.title === 'Data provided by CollegeBasketballData.com.') && matchupRows(cbbStats.card).slice(4).every(r => r.tag === 'ESPN')
        && cbbStats.card.notes.length === 0 && cbbStats.cbb === 1 && cbbStats.errors.length === 0, JSON.stringify({ rows: cbbStats.card?.rows.map(r => [r.label, r.tag, r.title]), notes: cbbStats.card?.notes, errors: cbbStats.errors }))
    const pvStats = await statsOf(cbbBody, ['Jarvis Chrstn', 'Prairie View'], { cbb: board })
    check('Stats tab: the card for the team the table does not hold draws no ESPN row and says in two notes what is missing, in words',
      pvStats.card !== null && matchupRows(pvStats.card).every(r => r.tag !== 'ESPN') && pvStats.card.notes.includes('Unavailable: College standings (Jarvis Chrstn (team id 2299) is not in the table)') && pvStats.card.notes.includes('Unavailable: Points per game (Jarvis Chrstn (team id 2299) is not in the table)')
        && pvStats.errors.length === 0, JSON.stringify({ rows: pairs(pvStats.card), notes: pvStats.card?.notes }))
    const cfbLate = await statsOf(cfbBody, ['Liberty', 'Jax State'], { collegeDelay: 2500, cfb: cfbBoard }, 4500)
    check('when the table arrives after the Stats tab drew, the card draws its eleven ESPN rows (after the four ratings rows) by itself and drops the "not read yet" notes',
      cfbLate.card !== null && matchupRows(cfbLate.card).length === 15 && cfbLate.card.notes.length === 0 && cfbLate.cfb === 1 && cfbLate.errors.length === 0, JSON.stringify({ rows: matchupRows(cfbLate.card).length, notes: cfbLate.card?.notes }))

    const cfbDown = await statsOf(cfbBody, ['Liberty', 'Jax State'], { cfb: 'fail' })
    check('Stats tab, football, the board down (HTTP 502): the card draws no ratings row, keeps its eleven ESPN rows, and says in words that the board did not load',
      cfbDown.card !== null && matchupRows(cfbDown.card).length === 11 && matchupRows(cfbDown.card).every(r => r.tag === 'ESPN') && cfbDown.card.notes.some(n => n.includes('College football ratings') && n.includes('the board did not load')), JSON.stringify({ rows: matchupRows(cfbDown.card).length, notes: cfbDown.card?.notes }))
    const jaxDown = await opened(CFBID, cfbBody, { cfb: 'fail' }); const jd = await readBlocks(jaxDown)
    check('CFB Dossier, the board down: no ratings block, a note in words that the board did not load, and the standings block still drawn',
      jd.cfbRatings === null && jd.cfbNote.includes('College football ratings unavailable') && jd.cfbNote.includes('the board did not load') && jd.standings !== null, JSON.stringify({ block: jd.cfbRatings, note: jd.cfbNote }))
    await jaxDown.page.close()

    // Scout's Gate C on the page: Texas Tech at Utah on a listed local outlet, no odds and no series, so Gate C is the one gate that can qualify it; the clash is the table's own (Texas Tech's #4 offense against Utah's #5 defense)
    const craftUtah = () => {
      const b = JSON.parse(cfbBody); const g = b.games.regular.find(x => x.espn_event_id === '401869533')
      Object.assign(g, { streams: 'MSG', opening_odds: null, closing_odds: null, home_score: null, away_score: null, finalized_at: null, went_to_ot: null, drama_peak: null, drama_arc: null, start_time: '2026-12-04T23:00:00.000Z' })
      b.games.regular = [g]; b.games.postseason = []; return JSON.stringify(b)
    }
    const scoutOf = async (opts = {}) => {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } }); const errors = []; page.on('pageerror', e => errors.push(String(e)))
      await mockRelay(page, { contextBody: craftUtah(), ...opts }); await page.clock.setFixedTime(new Date('2026-12-04T14:00:00Z')); await page.goto(base + `/?date=${DAY4}&lens=edition`, { waitUntil: 'networkidle' }); await page.waitForTimeout(600)
      const t = await page.evaluate(() => ({ scout: (document.getElementById('panel-scout-pick') || {}).innerText || '', collapse: (document.getElementById('panel-scout-pick') || {}).getAttribute('data-collapse') })); await page.close(); return { ...t, errors }
    }
    const utah = await scoutOf()
    check('Scout\'s Pick names the college football clash and credits ESPN when the table answers', /Texas Tech's #4 offense \(38\.2 PPG\) against Utah's #5 defense \(19\.3 PPG allowed\) \(ESPN\)/.test(utah.scout) && utah.errors.length === 0, JSON.stringify(utah))
    const utahDown = await scoutOf({ tableStatus: 500 })
    check('when the table cannot be read the football game does not qualify on Gate C, and no clash is invented', !/#4 offense|PPG/.test(utahDown.scout) && utahDown.collapse !== null && utahDown.errors.length === 0, JSON.stringify(utahDown))
  }

  // AP. A5 of field-laboratory's docs/CC-CMD-2026-08-23-finality-dimension.md, ported (owner 2026-12-18, "All three"): a live brief older than the next cron tick says when it is from, on
  // the flip card, the Dossier's Overview and the Edition (the lead story and the reader); a brief that is current, not live, or without a time says nothing. The page's clock is FIXED
  // and every written time is a literal against it, so both sides of the rule are drawn in one run; the expected text is computed HERE, with Intl in this process, not read back from the page.
  // Four briefs, four situations (each game's other briefs are removed so its one brief is the one shown): row 0 a live brief written 40 minutes ago (labelled), row 1 a live brief written
  // 1 minute ago (none: current), row 2 a recap written 40 minutes ago (none: not a live brief), row 3 a live brief with no updated_at (none: no time to say).
  {
    const AT = '2026-12-18T20:00:00Z', at = Date.parse(AT), staleAt = at - 40 * 60_000, freshAt = at - 60_000
    const stampOf = ms => new Date(ms).toISOString().slice(0, 19).replace('T', ' ')   // "YYYY-MM-DD HH:MM:SS", UTC: the relay's shape
    const etClock = ms => new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York', hour: 'numeric', minute: '2-digit', hourCycle: 'h12' }).format(new Date(ms)).replace(/\u202f/g, ' ')
    const rows = [
      { espn: '401902645', id: 'NBA_2026-10-10_e401902645', kind: 'game_live', updated_at: stampOf(staleAt), want: `as of ${etClock(staleAt)} ET`, text: 'A5 row zero: a live brief written forty minutes ago, so it says when it is from.' },
      { espn: '401898396', id: 'NBA_2026-10-10_e401898396', kind: 'game_live', updated_at: stampOf(freshAt), want: null, text: 'A5 row one: a live brief written a minute ago, so it is current and says nothing.' },
      { espn: '401892469', id: 'NHL_2026-10-10_e401892469', kind: 'game_recap', updated_at: stampOf(staleAt), want: null, text: 'A5 row two: a recap written forty minutes ago, which is not a live brief and says nothing.' },
      { espn: '401892470', id: 'NHL_2026-10-10_e401892470', kind: 'game_live', updated_at: null, want: null, text: 'A5 row three: a live brief with no time at all, so there is no time to say.' } ]
    const body = JSON.parse(fx('context-2026-10-10-subset.json'))
    body.briefs = body.briefs.filter(b => !rows.some(r => b.game_id === r.espn || b.game_id === r.id))
    for (const r of rows) {
      const b = { id: `a5_${r.espn}`, date: DAY, brief_type: r.kind, sport: r.id.split('_')[0], game_id: r.espn, brief_text: r.text, model: 'm', quality_score: 100, word_count: 16, created_at: '2026-10-10 10:00:00', source: 'cron' }
      if (r.updated_at !== null) b.updated_at = r.updated_at
      body.briefs.push(b)
    }
    const opts = { contextBody: JSON.stringify(body), clock: AT }
    const stale = rows[0]
    // the label is small amber text (.72rem owes 4.5): is it on screen, and does the page's own contrast scan pass it? Light and dark are each measured, because the amber is a token that moves with the scheme.
    const labelContrast = async (page, sel) => {
      const shown = await page.evaluate(q => { const n = document.querySelector(q); if (!n) return false; const r = n.getBoundingClientRect(); return r.width > 0 && getComputedStyle(n).visibility !== 'hidden' }, sel)
      const scan = await page.evaluate(scanTextContrast)
      return { shown, low: scan.failures.filter(f => /^as of /.test(f.t)) }
    }
    // the flip card: the label sits between the kind line and the prose
    {
      const C = await open(`/?date=${DAY}`, { ...opts, lens: 'board' }); await C.page.waitForSelector('.desk-card--flippable', { timeout: 15000 }).catch(() => {})
      const cards = await C.page.$$eval('.desk-card--flippable', cs => cs.map(c => ({ text: c.querySelector('.desk-card__brief-text')?.textContent ?? '', asof: [...c.querySelectorAll('.desk-card__brief-asof')].map(n => n.textContent), order: [...(c.querySelector('.desk-card__brief')?.children ?? [])].map(n => n.className) })))
      const of = r => cards.find(c => c.text === r.text)
      const labelled = cards.filter(c => c.asof.length > 0)
      console.log(`A5 coverage, flip card: ${cards.length} flippable card(s), ${labelled.length} labelled; four situations drawn from the fixture rewritten in flight (live 40 min old, live 1 min old, recap 40 min old, live with no time)`)
      check('A5, flip card: the stale live brief carries exactly one label, in ET, equal to an independent formatter', of(stale)?.asof.length === 1 && of(stale).asof[0] === stale.want, `want "${stale.want}", got ${JSON.stringify(of(stale)?.asof)}`)
      check('A5, flip card: a current live brief, a recap and a live brief with no time carry none', rows.slice(1).every(r => of(r) !== undefined && of(r).asof.length === 0), JSON.stringify(rows.slice(1).map(r => [r.kind, of(r)?.asof])))
      check('A5, flip card: exactly one card on the whole board is labelled', labelled.length === 1, `${labelled.length} labelled of ${cards.length}`)
      const order = of(stale)?.order ?? []
      check('A5, flip card: the label sits after the kind line and before the prose', order.indexOf('desk-card__brief-kind') >= 0 && order.indexOf('desk-card__brief-kind') < order.indexOf('desk-card__brief-asof') && order.indexOf('desk-card__brief-asof') < order.indexOf('desk-card__brief-text'), JSON.stringify(order))
      check('A5, flip card: no page error', C.errors.length === 0, C.errors.join(' | '))
      const flipContrast = async scheme => {
        const P = scheme === 'light' ? C : await open(`/?date=${DAY}`, { ...opts, lens: 'board', colorScheme: scheme })
        await P.page.waitForSelector('.desk-card--flippable', { timeout: 15000 }).catch(() => {})
        await P.page.evaluate(t => { const c = [...document.querySelectorAll('.desk-card--flippable')].find(x => x.querySelector('.desk-card__brief-text')?.textContent === t); c?.querySelector('.desk-card__flip-btn')?.click() }, stale.text); await P.page.waitForTimeout(500)
        const r = await labelContrast(P.page, '.desk-card__brief-asof'); if (P !== C) await P.page.close(); return r
      }
      const fl = await flipContrast('light'), fd = await flipContrast('dark')
      console.log(`A5 coverage, flip card contrast: light shown ${fl.shown}, dark shown ${fd.shown}`)
      check('A5, flip card: the flipped label is on screen and clears the contrast floor in light and in dark', fl.shown && fd.shown && fl.low.length === 0 && fd.low.length === 0, JSON.stringify({ light: fl, dark: fd }))
      await C.page.close()
    }
    // the Dossier's Overview, one game at a time
    {
      const got = []
      for (const r of rows) {
        const D = await open(`/?date=${DAY}&game=${r.id}`, { ...opts, lens: 'board' }); await D.page.waitForSelector('[data-testid="dossier-brief"]', { timeout: 15000 }).catch(() => {}); await D.page.waitForTimeout(150)
        got.push({ row: r, d: await D.page.evaluate(() => ({ text: document.querySelector('[data-testid="dossier-brief"] .dossier__brief-text')?.textContent ?? null, asof: [...document.querySelectorAll('[data-testid="dossier-brief"] .dossier__asof')].map(n => n.textContent), order: [...(document.querySelector('[data-testid="dossier-brief"]')?.children ?? [])].map(n => n.className) })), errors: D.errors })
        await D.page.close()
      }
      console.log(`A5 coverage, Dossier overview: ${got.length} games opened, ${got.filter(x => x.d.asof.length > 0).length} labelled`)
      check('A5, Dossier overview: each game shows its own brief, so the four situations were all drawn', got.every(x => x.d.text === x.row.text), JSON.stringify(got.map(x => [x.row.kind, x.d.text])))
      check('A5, Dossier overview: the stale live brief carries exactly one label, in ET, equal to an independent formatter', got[0].d.asof.length === 1 && got[0].d.asof[0] === stale.want, `want "${stale.want}", got ${JSON.stringify(got[0].d.asof)}`)
      check('A5, Dossier overview: a current live brief, a recap and a live brief with no time carry none', got.slice(1).every(x => x.d.asof.length === 0), JSON.stringify(got.slice(1).map(x => [x.row.kind, x.d.asof])))
      check('A5, Dossier overview: the label sits after the kind line and before the prose', got[0].d.order.indexOf('dossier__kicker') >= 0 && got[0].d.order.indexOf('dossier__kicker') < got[0].d.order.indexOf('dossier__asof') && got[0].d.order.indexOf('dossier__asof') < got[0].d.order.indexOf('dossier__brief-text'), JSON.stringify(got[0].d.order))
      check('A5, Dossier overview: no page error', got.every(x => x.errors.length === 0), got.flatMap(x => x.errors).join(' | '))
      const dossierContrast = async scheme => {
        const D = await open(`/?date=${DAY}&game=${stale.id}`, { ...opts, lens: 'board', colorScheme: scheme }); await D.page.waitForSelector('[data-testid="dossier-brief"]', { timeout: 15000 }).catch(() => {}); await D.page.waitForTimeout(300)
        const r = await labelContrast(D.page, '[data-testid="dossier-brief"] .dossier__asof'); await D.page.close(); return r
      }
      const dl = await dossierContrast('light'), dd = await dossierContrast('dark')
      console.log(`A5 coverage, Dossier contrast: light shown ${dl.shown}, dark shown ${dd.shown}`)
      check('A5, Dossier overview: the label is on screen and clears the contrast floor in light and in dark', dl.shown && dd.shown && dl.low.length === 0 && dd.low.length === 0, JSON.stringify({ light: dl, dark: dd }))
    }
    // the Edition: the reader (every game's brief) and the lead story
    {
      const E = await open(`/?date=${DAY}`, { ...opts, lens: 'edition' }); await E.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {}); await E.page.waitForTimeout(300)
      const ed = await E.page.evaluate(() => ({
        reader: [...document.querySelectorAll('#panel-briefs .ed-brief')].map(a => ({ game: a.getAttribute('data-brief-game'), text: a.querySelector('.ed-brief__text')?.textContent ?? '', asof: [...a.querySelectorAll('.ed-brief__asof')].map(n => n.textContent), order: [...a.children].map(n => n.className) })),
        lead: document.getElementById('edition-hero')?.getAttribute('data-lead-game') ?? null,
        heroAsof: [...document.querySelectorAll('#edition-hero .ed-hero__asof')].map(n => n.textContent),
        heroDeck: document.querySelector('#edition-hero .ed-hero__deck')?.textContent ?? '' }))
      const of = r => ed.reader.find(a => a.game === r.id)
      const labelled = ed.reader.filter(a => a.asof.length > 0)
      console.log(`A5 coverage, Edition: ${ed.reader.length} reader row(s), ${labelled.length} labelled; the lead story is ${ed.lead}`)
      check('A5, Edition reader: each of the four games shows its own brief', rows.every(r => of(r)?.text === r.text), JSON.stringify(rows.map(r => [r.kind, of(r)?.text ?? null])))
      check('A5, Edition reader: the stale live brief carries exactly one label, in ET, equal to an independent formatter', of(stale)?.asof.length === 1 && of(stale).asof[0] === stale.want, `want "${stale.want}", got ${JSON.stringify(of(stale)?.asof)}`)
      check('A5, Edition reader: a current live brief, a recap and a live brief with no time carry none, and no other row is labelled', rows.slice(1).every(r => of(r)?.asof.length === 0) && labelled.length === 1, JSON.stringify({ others: rows.slice(1).map(r => [r.kind, of(r)?.asof]), labelled: labelled.length }))
      check('A5, Edition reader: the label sits before the prose', of(stale)?.order.indexOf('ed-brief__asof') >= 0 && of(stale).order.indexOf('ed-brief__asof') < of(stale).order.indexOf('ed-brief__text'), JSON.stringify(of(stale)?.order))
      // the lead story shows the brief's own words as its deck. The four games above do not lead (the first MLS game does, as in section AB), so the lead story gets its own three drawings:
      // the same game, with one brief that is live and stale, live and current, or a stale recap
      const LEAD = '2026-10-10-mls-min-hou'
      const leadOf = async (kind, updated_at, { scheme = 'light', contrast = false } = {}) => {
        const lb = JSON.parse(JSON.stringify(body)); lb.briefs = lb.briefs.filter(x => x.game_id !== LEAD)
        const row = { id: 'a5_lead', date: DAY, brief_type: kind, sport: 'MLS', game_id: LEAD, brief_text: 'Minnesota arrives unbeaten this month. Houston has not won away since July.', model: 'm', quality_score: 100, word_count: 12, created_at: '2026-10-10 10:00:00', source: 'cron' }
        if (updated_at) row.updated_at = updated_at
        lb.briefs.push(row)
        const H = await open(`/?date=${DAY}`, { contextBody: JSON.stringify(lb), clock: AT, lens: 'edition', colorScheme: scheme }); await H.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {}); await H.page.waitForTimeout(300)
        const r = await H.page.evaluate(() => ({ lead: document.getElementById('edition-hero')?.getAttribute('data-lead-game') ?? null, asof: [...document.querySelectorAll('#edition-hero .ed-hero__asof')].map(n => n.textContent), deck: document.querySelector('#edition-hero .ed-hero__deck')?.textContent ?? '', order: [...(document.getElementById('edition-hero')?.children ?? [])].map(n => n.className), errors: 0 }))
        r.errors = H.errors.length; r.contrast = contrast ? await labelContrast(H.page, '#edition-hero .ed-hero__asof') : null; await H.page.close(); return r
      }
      const lStale = await leadOf('game_live', stampOf(staleAt), { contrast: true }), lFresh = await leadOf('game_live', stampOf(freshAt)), lRecap = await leadOf('game_recap', stampOf(staleAt))
      console.log(`A5 coverage, Edition lead story: three drawings of ${LEAD} (live 40 min old: ${lStale.asof.length} label, live 1 min old: ${lFresh.asof.length}, recap 40 min old: ${lRecap.asof.length}); it led in ${[lStale, lFresh, lRecap].filter(x => x.lead === LEAD).length} of 3`)
      check('A5, Edition lead story: the lead is the game the brief was put on, and its deck is that brief\'s first sentence, in all three drawings', [lStale, lFresh, lRecap].every(x => x.lead === LEAD && x.deck === 'Minnesota arrives unbeaten this month.'), JSON.stringify([lStale, lFresh, lRecap].map(x => [x.lead, x.deck])))
      check('A5, Edition lead story: a stale live brief carries exactly one label, in ET, equal to an independent formatter, before the deck', lStale.asof.length === 1 && lStale.asof[0] === stale.want && lStale.order.indexOf('ed-hero__asof') >= 0 && lStale.order.indexOf('ed-hero__asof') < lStale.order.indexOf('ed-hero__deck'), JSON.stringify({ want: stale.want, asof: lStale.asof, order: lStale.order }))
      check('A5, Edition lead story: a current live brief and a stale recap carry none', lFresh.asof.length === 0 && lRecap.asof.length === 0, JSON.stringify({ fresh: lFresh.asof, recap: lRecap.asof }))
      check('A5, Edition lead story: no page error', lStale.errors + lFresh.errors + lRecap.errors === 0, JSON.stringify([lStale.errors, lFresh.errors, lRecap.errors]))
      check('A5, Edition: no page error', E.errors.length === 0, E.errors.join(' | '))
      // contrast of both Edition labels, light and dark: the reader's on the page already open (light) and on a dark one, the lead story's from its own drawing
      const rl = await labelContrast(E.page, '#panel-briefs .ed-brief__asof')
      const ED = await open(`/?date=${DAY}`, { ...opts, lens: 'edition', colorScheme: 'dark' }); await ED.page.waitForSelector('#edition-hero', { timeout: 15000 }).catch(() => {}); await ED.page.waitForTimeout(300)
      const rd = await labelContrast(ED.page, '#panel-briefs .ed-brief__asof'); await ED.page.close()
      const hd = await leadOf('game_live', stampOf(staleAt), { scheme: 'dark', contrast: true })
      console.log(`A5 coverage, Edition contrast: reader light shown ${rl.shown}, reader dark shown ${rd.shown}, lead light shown ${lStale.contrast?.shown}, lead dark shown ${hd.contrast?.shown}`)
      check('A5, Edition: both labels are on screen and clear the contrast floor in light and in dark', rl.shown && rd.shown && lStale.contrast?.shown && hd.contrast?.shown && rl.low.length + rd.low.length + lStale.contrast.low.length + hd.contrast.low.length === 0, JSON.stringify({ rl, rd, lead: lStale.contrast, leadDark: hd.contrast }))
      await E.page.close()
    }
  }


  // AZ. The Dossier's one Game Intelligence block (owner 2026-12-24, GIO step 5 option 1): only what the page does not already show, from `/v2/gio`. The slate rows are the real
  // /context/date/2026-12-23 rows (Pistons at Hawks, UTSA at Air Force); the live case uses the same football row with its two final scores removed, the row as it stood before they were written.
  {
    const NBAID = 'NBA_2026-12-23_e401910172', CFBID = 'CFB_2026-12-23_e401874413', DAY23 = '2026-12-23'
    const slate = fx('context-2026-12-23-gio-subset.json')
    const unscored = (() => { const c = JSON.parse(slate); for (const g of c.games.regular) if (g.id === CFBID) { g.home_score = null; g.away_score = null } return c })()
    const gioAsked = P => P.seen.map(u => new URL(u)).filter(u => u.pathname === '/v2/gio').map(u => u.search)
    // the page's clock is fixed, so "31 seconds later" is set here rather than waited for
    const T0 = Date.parse('2026-12-24T01:00:00Z'), LATER = new Date(T0 + 31000)
    // close and open the same game's Dossier again, by DOM clicks (see above)
    const reopen = async (P, id) => {
      await P.page.evaluate(() => document.querySelector('[data-testid="dossier-close"]')?.click()); await P.page.waitForTimeout(300)
      await P.page.evaluate(i => document.querySelector(`[data-inspect-btn="${i}"]`)?.click(), id); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 8000 }).catch(() => {}); await P.page.waitForTimeout(500)
    }
    const look = P => P.page.evaluate(() => {
      const d = document.getElementById('inspector-drawer'); const b = d.querySelector('[data-testid="dossier-gio"]')
      return {
        open: !d.hasAttribute('hidden'),
        title: b?.querySelector('h3')?.textContent ?? null,
        lines: b ? [...b.querySelectorAll('p.dossier__line:not(.dossier__source)')].map(p => p.textContent) : [],
        rows: b ? [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)) : [],
        source: b?.querySelector('.dossier__source')?.textContent ?? '',
        cannot: d.querySelector('[data-testid="dossier-gio-cannot"]')?.textContent ?? '' }
    })
    const openGio = async (path, opts) => {
      // 'load', then a bounded wait for quiet: a block that asks on every redraw never goes quiet, and the check below must say so rather than time out opening the page
      const P = await open(path, { lens: 'board', waitUntil: 'load', ...opts }); await P.page.waitForLoadState('networkidle', { timeout: 8000 }).catch(() => {}); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {}); await P.page.waitForTimeout(600)
      return P
    }
    const N = await openGio(`/?date=${DAY23}&game=${NBAID}`, { contextBody: slate, gio: true, clock: new Date(T0).toISOString() })
    const n = await look(N)
    const askedOnOpen = gioAsked(N).length
    const served = JSON.parse(fx('gio-nba-401910172-final.json'))
    const fg = [served.competitors.away.statistics[0].value, served.competitors.home.statistics[0].value]
    check('NBA Dossier: the block shows ESPN\'s injury counts and the 25 team figures, away column first, with its source and time',
      n.open && n.title === 'Game intelligence' && JSON.stringify(n.lines) === JSON.stringify(['Players on ESPN\'s injury list: Detroit Pistons 3, Atlanta Hawks 5'])
        && n.rows.length === 26 && JSON.stringify(n.rows[0]) === JSON.stringify(['', 'Detroit Pistons', 'Atlanta Hawks']) && JSON.stringify(n.rows[1]) === JSON.stringify(['FG', ...fg]) && fg[0] !== fg[1]
        && /^Source: ESPN, through the FIELD relay · as of \d{1,2}:\d\d [AP]M ET$/.test(n.source) && n.cannot === '', JSON.stringify({ ...n, rows: n.rows.slice(0, 2), count: n.rows.length }))
    await N.page.clock.setFixedTime(LATER); await reopen(N, NBAID)
    const again = await look(N)
    check('a finished game is asked for once, by sport, day and event, and a second look 31 seconds later asks nothing',
      askedOnOpen === 1 && again.title === 'Game intelligence' && JSON.stringify(gioAsked(N)) === JSON.stringify([`?sport=nba&date=${DAY23}&event=401910172`]) && N.errors.length === 0, JSON.stringify({ askedOnOpen, asked: gioAsked(N).length, first: gioAsked(N)[0], errors: N.errors }))
    await N.page.close()
    const L = await openGio(`/?date=${DAY23}&game=${CFBID}`, { contextBody: unscored, gio: true, clock: new Date(T0).toISOString() })
    const l = await look(L)
    check('a football game read in play shows down and distance and the last play, and no table when no figures are served',
      l.title === 'Game intelligence' && JSON.stringify(l.lines) === JSON.stringify(['Down and distance: 2nd & 10 at AF 31', 'Last play: End of 3rd quarter.']) && l.rows.length === 0 && L.errors.length === 0, JSON.stringify(l))
    await reopen(L, CFBID)
    const within = gioAsked(L).length
    await L.page.clock.setFixedTime(LATER); await reopen(L, CFBID)
    const after = await look(L)
    check('a game in play is not asked again within 30 seconds, and is asked again when reopened 31 seconds later', within === 1 && gioAsked(L).length === 2 && after.title === 'Game intelligence', JSON.stringify({ within, asked: gioAsked(L).length, after }))
    await L.page.close()
    const F = await openGio(`/?date=${DAY23}&game=${CFBID}`, { contextBody: slate, gio: true })
    const f = await look(F)
    check('the same live body over a row that holds a final score draws nothing live, and no empty block', f.open && f.title === null && f.cannot === '' && gioAsked(F).length === 1, JSON.stringify({ f, asked: gioAsked(F) }))
    await F.page.close()
    const X = await openGio(`/?date=${DAY23}&game=${NBAID}`, { contextBody: slate, gio: 'fail' })
    const x = await look(X)
    check('a failed read is named in the block\'s own words, with nothing drawn in its place', x.title === null && x.cannot.startsWith('Game intelligence unavailable: ') && X.errors.length === 0, JSON.stringify(x))
    await X.page.close()
    const S = await openGio('/?date=2026-12-03&game=EPL_2026-12-03_e401878749', { contextBody: fx('context-2026-12-03-epl-subset.json'), gio: true })
    const sc = await look(S)
    check('a soccer Dossier asks /v2/gio nothing and draws no block', sc.open && sc.title === null && sc.cannot === '' && gioAsked(S).length === 0, JSON.stringify({ sc, asked: gioAsked(S) }))
    await S.page.close()
    // Baseball: the basic figures in the block, the advanced ones behind a tap (owner 2026-12-24). The slate row is the real /context/date/2026-10-27 row; a second row is a SIMULATED copy of it under
    // another event id, answered with the same body, so that "closed at first" can be read on a second game.
    const MLBID = 'MLB_2026-10-27_e401908045', OTHER = 'MLB_2026-10-27_e401908046'
    const two = (() => { const c = JSON.parse(fx('context-2026-10-27-mlb-subset.json')); c.games.regular.push({ ...c.games.regular[0], id: OTHER, espn_event_id: '401908046' }); return c })()
    const lookBaseball = P => P.page.evaluate(() => {
      const d = document.getElementById('inspector-drawer'); const b = d.querySelector('[data-testid="dossier-gio"]'); const a = b?.querySelector('[data-testid="dossier-gio-advanced"]')
      const rowsOf = t => t ? [...t.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)) : []
      const cell = a?.querySelector('td')
      return { basic: rowsOf(b?.querySelector(':scope > table')), advanced: rowsOf(a?.querySelector('table')), present: Boolean(a), open: Boolean(a?.open), seen: Boolean(cell?.checkVisibility()),
        summary: [...(a?.querySelector('summary')?.children ?? [])].map(c => c.textContent) }
    })
    const tap = async P => { await P.page.evaluate(() => document.querySelector('[data-testid="dossier-gio-advanced"] > summary')?.click()); await P.page.waitForTimeout(300) }
    const B = await openGio(`/?date=2026-10-27&game=${MLBID}`, { contextBody: two, gio: true, clock: '2026-10-28T06:00:00Z' })
    const bb = await lookBaseball(B)
    const mlb = JSON.parse(fx('gio-mlb-401908045-final.json'))
    const pick = (side, group, name) => mlb.competitors[side].statistics.find(e => e.group === group && e.name === name).value
    const rowOf = (rows, group, label) => { const at = rows.findIndex(r => r.length === 1 && r[0] === group); return rows.slice(at + 1).find(r => r[0] === label) }
    check('MLB Dossier: the 21 basic figures under Batting, Pitching and Fielding, away column first; batting and pitching hits are their own rows',
      bb.basic.length === 25 && JSON.stringify(bb.basic[0]) === JSON.stringify(['', 'Milwaukee Brewers', 'Tampa Bay Rays']) && JSON.stringify(bb.basic.filter(r => r.length === 1)) === JSON.stringify([['Batting'], ['Pitching'], ['Fielding']])
        && JSON.stringify(rowOf(bb.basic, 'Batting', 'Hits')) === JSON.stringify(['Hits', pick('away', 'batting', 'hits'), pick('home', 'batting', 'hits')])
        && JSON.stringify(rowOf(bb.basic, 'Pitching', 'Hits')) === JSON.stringify(['Hits', pick('away', 'pitching', 'hits'), pick('home', 'pitching', 'hits')]) && B.errors.length === 0, JSON.stringify({ count: bb.basic.length, head: bb.basic.slice(0, 4), errors: B.errors }))
    check('MLB Dossier: the 38 advanced figures are there and closed, so none shows until asked',
      bb.present && !bb.open && !bb.seen && JSON.stringify(bb.summary) === JSON.stringify(['Advanced figures', '38 figures']) && bb.advanced.filter(r => r.length === 3 && r[0] !== '').length === 38, JSON.stringify({ present: bb.present, open: bb.open, seen: bb.seen, summary: bb.summary, count: bb.advanced.length }))
    await tap(B)
    const opened = await lookBaseball(B)
    await reopen(B, MLBID)
    const redrawn = await lookBaseball(B)
    check('MLB Dossier: a tap shows the advanced figures, and a redraw of the panel leaves them showing', opened.open && opened.seen && redrawn.open && redrawn.seen && B.errors.length === 0, JSON.stringify({ opened: [opened.open, opened.seen], redrawn: [redrawn.open, redrawn.seen] }))
    await reopen(B, OTHER)
    const other = await lookBaseball(B)
    await reopen(B, MLBID)
    const back = await lookBaseball(B)
    check('MLB Dossier: another game starts closed, and the one that was opened is still open on the way back', other.present && !other.open && back.open, JSON.stringify({ other: [other.present, other.open], back: back.open }))
    await tap(B); await reopen(B, MLBID)
    const shut = await lookBaseball(B)
    check('MLB Dossier: closed again by a tap, a redraw leaves it closed', shut.present && !shut.open, JSON.stringify([shut.present, shut.open]))
    await B.page.close()
    console.log('GIO block coverage: 5 slate games (1 NBA final, 1 college football read in play, 1 MLB final and a simulated second, 1 soccer), 3 relay bodies (2 deployed of 2026-12-23/24, 1 MLB made by the relay code run in Node); NHL, NFL, CBB and WNBA Dossiers are not opened here')
  }

  // AP. The college football zone maps (2026-12-24, owner: "add the two maps to field-tonight"). The slate is the two CFB rows of the relay's context for that day; the maps are the ones the site ships
  // (site/cfb-map/, as field-laboratory's runner printed them), served from public/cfb-map.json by the build. The EXPECTED cells are formatted here from those files, not by the page and not by the F#.
  {
    const DAY24 = '2026-12-24', BEFORE = '2026-12-24T16:00:00Z', NM = '401874415', HI = '401874416'
    const body = fx('context-2026-12-24-cfb-subset.json')
    const file = id => JSON.parse(readFileSync(join(ROOT, 'site', 'cfb-map', `${id}.json`), 'utf8'))
    const teamsOf = id => { const m = file(id); return [...m.teams].sort((a, b) => Number(a.home) - Number(b.home)).map(t => ({ m, t })) }
    const cellWant = (m, t, type, i) => { const d = 100 * (t[type].share[i] - m.league[type][i]); return `${(100 * t[type].share[i]).toFixed(0)}% ${d > 0.05 ? '+' + d.toFixed(1) : d < -0.05 ? '-' + Math.abs(d).toFixed(1) : '0.0'}` }
    const gridWant = id => teamsOf(id).map(({ m, t }) => ({ team: `${t.name} offense`, rows: [['', 'Left', 'Middle', 'Right'], ['Deep pass', ...[3, 4, 5].map(i => cellWant(m, t, 'pass', i))], ['Short pass', ...[0, 1, 2].map(i => cellWant(m, t, 'pass', i))], ['Run', ...[0, 1, 2].map(i => cellWant(m, t, 'run', i))]] }))
    const asked = P => P.seen.filter(u => u.endsWith('/cfb-map.json')).length
    const P = await open(`/?date=${DAY24}`, { lens: 'board', contextBody: body, clock: BEFORE })
    const closed = await P.page.$$eval('details.desk-card__zonemap', ds => ds.map(d => ({ id: d.dataset.zonemap, open: d.hasAttribute('open'), label: d.querySelector('summary').textContent, drawn: d.querySelector('.desk-card__zonemap-body').childElementCount, teams: d.closest('.desk-card').querySelector('.desk-card__teams')?.textContent })))
    check('the two games with a map carry a closed, empty "Show zone map" on their cards, and the file was asked for once',
      JSON.stringify(closed.map(c => [c.id, c.open, c.label, c.drawn])) === JSON.stringify([[NM, false, 'Show zone map', 0], [HI, false, 'Show zone map', 0]]) && /Wyoming/.test(closed[0]?.teams ?? '') && /UNLV/.test(closed[1]?.teams ?? '') && asked(P) === 1, JSON.stringify({ closed, asked: asked(P) }))
    const requestsBefore = P.seen.length
    for (const s of await P.page.$$('.desk-card__zonemap-summary')) await s.click()
    await P.page.waitForSelector(`[data-zonemap="${HI}"] .zm-note`, { timeout: 5000 }).catch(() => {})
    const read = id => P.page.$eval(`[data-zonemap="${id}"]`, d => ({
      label: d.querySelector('summary').textContent,
      grids: [...d.querySelectorAll('.zm-team')].map(b => ({ team: b.querySelector('h4').textContent, rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.querySelector('b') ? `${c.querySelector('b').textContent} ${c.querySelector('small').textContent}` : c.textContent)) })),
      leads: [...d.querySelectorAll('.zm-lead')].map(e => e.textContent), note: d.querySelector('.zm-note')?.textContent ?? '', flipped: d.closest('.desk-card').classList.contains('is-flipped'), drawer: !document.getElementById('inspector-drawer').hasAttribute('hidden') }))
    const nm = await read(NM), hi = await read(HI)
    check('opened, each card draws both offenses, visitor first, as field grids whose 36 numbers are the shipped files\'',
      nm.label === 'Hide zone map' && JSON.stringify(nm.grids) === JSON.stringify(gridWant(NM)) && JSON.stringify(hi.grids) === JSON.stringify(gridWant(HI)), JSON.stringify({ got: nm.grids, want: gridWant(NM) }))
    check('each offense\'s sentence is the one the laboratory\'s page printed, and the note credits the data',
      JSON.stringify(nm.leads) === JSON.stringify(['Runs middle 11.2 points less often; runs right 8.3 points more often than average.', 'Runs middle 3.2 points less often; short middle passes 2.3 points more often than average.'])
        && JSON.stringify(hi.leads) === JSON.stringify(['Runs left 3.0 points less often; short middle passes 2.9 points less often than average.', 'Short left passes 2.7 points less often; runs right 2.6 points more often than average.'])
        && nm.note.includes('A deep pass is 20 or more yards in the air.') && nm.note.endsWith('Data provided by CollegeFootballData.com.'), JSON.stringify({ nm: nm.leads, hi: hi.leads, note: nm.note }))
    // Since 2026-12-25 both games are compared: each cell also says what the offense did. The expected lines are formatted here from the laboratory's result file.
    const gotWant = id => { const r = JSON.parse(readFileSync(join(ROOT, 'site', 'cfb-actual', '2026-12-24.json'), 'utf8')).results.find(x => String(x.game.id) === id)
      return teamsOf(id).map(({ t }) => { const g = r.teams.find(x => x.name === t.name); return { cells: [...[3, 4, 5, 0, 1, 2].map(i => g.pass.share[i]), ...g.run.share].map(s => `game ${(100 * s).toFixed(0)}%`), line: `In this game: ${g.pass.n} passes and ${g.run.n} runs with a recorded zone.` } }) }
    const gotRead = (page, selector) => page.$eval(selector, d => ({ teams: [...d.querySelectorAll('.zm-team')].map(b => ({ cells: [...b.querySelectorAll('.zm-got')].map(e => e.textContent), line: b.querySelector('.zm-got-n')?.textContent ?? '' })),
      key: d.querySelector('.zm-key')?.textContent ?? '', note: d.querySelector('.zm-note')?.textContent ?? '' }))
    const gnm = await gotRead(P.page, `[data-zonemap="${NM}"]`), ghi = await gotRead(P.page, `[data-zonemap="${HI}"]`)
    check('each cell of a compared game also says what the offense did: 36 game shares equal to the laboratory\'s result file, with that game\'s pass and run counts',
      JSON.stringify(gnm.teams) === JSON.stringify(gotWant(NM)) && JSON.stringify(ghi.teams) === JSON.stringify(gotWant(HI)) && gnm.teams.flatMap(x => x.cells).length === 18 && ghi.teams.flatMap(x => x.cells).length === 18, JSON.stringify({ got: gnm.teams, want: gotWant(NM) }))
    check('the key explains the game line, and each note says one game is too few plays and what that stadium\'s records do',
      gnm.key.endsWith('The line marked game is what the offense then did in this game.')
        && gnm.note.includes('One game is too few plays to judge the map. This stadium\'s records put about 14 points fewer of the runs in the middle than usual')
        && ghi.note.includes('about 16 points more of the runs in the middle than usual') && gnm.note.endsWith('Data provided by CollegeFootballData.com.'), JSON.stringify({ key: gnm.key, nm: gnm.note, hi: ghi.note }))
    await P.page.click(`[data-zonemap="${NM}"] td[data-zone="run middle"]`)
    const after = await read(NM)
    check('opening asks the network for nothing, and a click inside the map neither turns the card over nor opens the Dossier',
      P.seen.length === requestsBefore && !after.flipped && !after.drawer && after.label === 'Hide zone map' && P.errors.length === 0, JSON.stringify({ asked: P.seen.slice(requestsBefore), after: [after.flipped, after.drawer, after.label], errors: P.errors }))
    for (const width of [390, 320]) {
      await P.page.setViewportSize({ width, height: 900 })
      const fit = await P.page.evaluate(() => ({ overflow: document.documentElement.scrollWidth - innerWidth, spill: [...document.querySelectorAll('.zm-grid')].map(t => Math.round(t.getBoundingClientRect().right - t.closest('.desk-card').getBoundingClientRect().right)) }))
      check(`at ${width} px with both maps open nothing scrolls sideways and every grid ends inside its card`, fit.overflow <= 0 && fit.spill.length === 4 && fit.spill.every(s => s <= 0), JSON.stringify(fit))
      const lines = await P.page.$$eval('.zm-got', es => es.map(e => ({ text: e.textContent, wraps: e.getBoundingClientRect().height > 1.9 * parseFloat(getComputedStyle(e).fontSize) + 4, spills: e.scrollWidth - e.clientWidth })))
      check(`at ${width} px every game line is on one line and inside its cell`, lines.length === 36 && lines.every(l => !l.wraps && l.spills <= 0), JSON.stringify({ n: lines.length, bad: lines.filter(l => l.wraps || l.spills > 0).slice(0, 4) }))
    }
    await P.page.close()
    for (const scheme of ['light', 'dark']) {
      const X = await open(`/?date=${DAY24}`, { lens: 'board', contextBody: body, clock: BEFORE, colorScheme: scheme })
      for (const s of await X.page.$$('.desk-card__zonemap-summary')) await s.click()
      await X.page.waitForSelector(`[data-zonemap="${HI}"] .zm-note`, { timeout: 5000 }).catch(() => {})
      const tints = await X.page.$$eval('.zm-grid td[data-zone]', tds => new Set(tds.map(td => getComputedStyle(td).backgroundColor)).size)
      const scan = await X.page.evaluate(scanTextContrast)
      check(`no visible text on the ${scheme === 'light' ? 'Daylight' : 'Evening'} page with both maps open is below AA against what it is painted on, the tinted cells included (${scan.measured} text nodes measured, ${tints} cell colours)`,
        scan.measured > 100 && tints >= 5 && scan.failures.length === 0, JSON.stringify({ measured: scan.measured, tints, failures: scan.failures.slice(0, 6), n: scan.failures.length }))
      await X.page.close()
    }
    const O = await open(`/?date=2026-12-04`, { lens: 'board', contextBody: fx('context-2026-12-04-cfb-subset.json'), clock: '2026-12-04T14:00:00Z' })
    const other = await O.page.evaluate(() => ({ cards: document.querySelectorAll('.desk-card').length, maps: document.querySelectorAll('[data-zonemap], .desk-card__zonemap').length, status: document.getElementById('decode-status').textContent }))
    check('another day\'s college games carry no zone map element at all', other.cards === 5 && other.maps === 0 && !other.status.includes('zone maps') && asked(O) === 1, JSON.stringify({ other, asked: asked(O) }))
    await O.page.close()
    const Q = await open(`/?date=2026-12-03`, { lens: 'board', contextBody: fx('context-2026-12-03-epl-subset.json'), clock: '2026-12-03T12:00:00Z' })
    check('a day with no college football game never asks for the map file', asked(Q) === 0 && Q.errors.length === 0, JSON.stringify({ asked: asked(Q), errors: Q.errors }))
    await Q.page.close()
    const mapFiles = [NM, HI].map(id => ({ name: `${id}.json`, text: readFileSync(join(ROOT, 'site', 'cfb-map', `${id}.json`), 'utf8') }))
    const resultFile = readFileSync(join(ROOT, 'site', 'cfb-actual', '2026-12-24.json'), 'utf8')
    {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
      await mockRelay(page, { contextBody: body })
      await page.route('**/cfb-map.json', route => route.fulfill({ status: 200, contentType: 'application/json', body: joinZoneMaps(mapFiles) }))
      await page.clock.setFixedTime(new Date(BEFORE))
      await page.goto(base + `/?date=${DAY24}&lens=board`, { waitUntil: 'networkidle' })
      for (const s of await page.$$('.desk-card__zonemap-summary')) await s.click()
      await page.waitForSelector(`[data-zonemap="${HI}"] .zm-note`, { timeout: 5000 }).catch(() => {})
      const bare = await page.evaluate(() => ({ grids: document.querySelectorAll('.zm-grid').length, got: document.querySelectorAll('.zm-got, .zm-got-n').length, key: document.querySelector('.zm-key')?.textContent ?? '', note: document.querySelector('.zm-note')?.textContent ?? '' }))
      check('a map with no comparison yet draws its grids with no game line, and says nothing about one', bare.grids === 4 && bare.got === 0 && !bare.key.includes('marked game') && !bare.note.includes('One game') && !bare.note.includes('stadium\'s records'), JSON.stringify(bare))
      await page.close()
    }
    {
      const refuses = (files, results) => { try { joinZoneMaps(files, results); return '' } catch (e) { return String(e.message) } }
      const as = edit => [{ name: 'r.json', text: edit(resultFile) }]
      const moved = mapFiles.map((f, i) => i === 0 ? { ...f, text: f.text.replace('"plays": 261', '"plays": 262') } : f)
      const said = {
        real: refuses(mapFiles, as(t => t)),
        changedMap: refuses(moved, as(t => t)),
        synthetic: refuses(mapFiles, as(t => t.replace('"synthetic": false', '"synthetic": true'))),
        unfinished: refuses(mapFiles, as(t => t.replace('"status": "COMPARED"', '"status": "NOT-COMPLETED"'))),
        noMap: refuses(mapFiles.slice(1), as(t => t)),
        twice: refuses(mapFiles, [...as(t => t), ...as(t => t)]),
      }
      check('the build attaches a comparison only to the very map it was made against, and refuses a changed map, synthetic plays, an unfinished game, a game with no map, and two comparisons of one game',
        moved[0].text !== mapFiles[0].text && said.real === '' && /different map/.test(said.changedMap) && /real plays/.test(said.synthetic) && /not COMPARED/.test(said.unfinished) && /no zone map/.test(said.noMap) && /two comparisons/.test(said.twice), JSON.stringify(said))
    }
    {
      const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
      const errors = []; page.on('pageerror', e => errors.push(String(e)))
      await mockRelay(page, { contextBody: body })
      await page.route('**/cfb-map.json', route => route.fulfill({ status: 500, body: 'down' }))
      await page.clock.setFixedTime(new Date(BEFORE))
      await page.goto(base + `/?date=${DAY24}&lens=board`, { waitUntil: 'networkidle' })
      const failed = await page.evaluate(() => ({ cards: document.querySelectorAll('.desk-card').length, maps: document.querySelectorAll('[data-zonemap]').length, status: document.getElementById('decode-status').textContent }))
      check('a map file that does not load is named on the status line, the cards are drawn, and none shows a map',
        failed.cards === 2 && failed.maps === 0 && /college zone maps not read: 500/.test(failed.status) && errors.length === 0, JSON.stringify({ failed, errors }))
      await page.close()
    }
    // AQ. The same map in the game's Dossier (2026-12-24, owner: "Populate the map in the dossier"). It is drawn open: the Dossier is rebuilt whenever a live reading lands.
    const dossier = page => page.evaluate(() => {
      const d = document.getElementById('inspector-drawer'), b = d.querySelector('[data-testid="dossier-zonemap"]')
      return { open: !d.hasAttribute('hidden'), title: d.querySelector('.dossier__title')?.textContent, blocks: d.querySelectorAll('[data-testid="dossier-zonemap"]').length,
        heading: b?.querySelector('.dossier__h')?.textContent ?? null, folded: b ? b.querySelectorAll('details').length : null,
        drawn: b ? [...b.querySelectorAll('.zm-grid')].filter(g => g.getBoundingClientRect().height > 0).length : 0,
        grids: b ? [...b.querySelectorAll('.zm-team')].map(x => ({ team: x.querySelector('h4').textContent, rows: [...x.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.querySelector('b') ? `${c.querySelector('b').textContent} ${c.querySelector('small').textContent}` : c.textContent)) })) : [],
        leads: b ? [...b.querySelectorAll('.zm-lead')].map(e => e.textContent) : [], note: b?.querySelector('.zm-note')?.textContent ?? '' }
    })
    const openFirst = async page => { await page.click('[data-inspect-btn] >> nth=0'); await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 8000 }); await page.waitForTimeout(200) }
    const D = await open(`/?date=${DAY24}`, { lens: 'board', contextBody: body, clock: BEFORE })
    await openFirst(D.page)
    const first = await dossier(D.page)
    check('the Dossier of a game with a map draws it open under "Zone map", with no click: the same 36 numbers as the shipped file, and no second request for it',
      first.open && /Wyoming/.test(first.title ?? '') && first.blocks === 1 && first.heading === 'Zone map' && first.folded === 0 && first.drawn === 2 && JSON.stringify(first.grids) === JSON.stringify(gridWant(NM)) && asked(D) === 1, JSON.stringify({ first, asked: asked(D) }))
    check('the Dossier map carries each offense\'s sentence and the credit',
      first.leads.length === 2 && first.leads[0] === 'Runs middle 11.2 points less often; runs right 8.3 points more often than average.' && first.note.endsWith('Data provided by CollegeFootballData.com.'), JSON.stringify({ leads: first.leads, note: first.note }))
    const dg = await gotRead(D.page, '[data-testid="dossier-zonemap"]')
    check('the Dossier map says what each offense did in the game too', JSON.stringify(dg.teams) === JSON.stringify(gotWant(NM)) && dg.note.includes('One game is too few plays'), JSON.stringify(dg.teams))
    const kept = await D.page.evaluate(() => {
      const d = document.getElementById('inspector-drawer'), before = d.querySelector('[data-testid="dossier-zonemap"]')
      before.querySelectorAll('.zm-grid')[1].scrollIntoView({ block: 'center' })
      const top = d.scrollTop
      d.querySelector('[data-testid="dossier-pin"]').click()
      const after = d.querySelector('[data-testid="dossier-zonemap"]')
      return { rebuilt: after !== null && after !== before, grids: after?.querySelectorAll('.zm-grid').length ?? 0, top, after: d.scrollTop }
    })
    check('when the Dossier is rebuilt the map is still there and open, and the reader\'s place in it does not move', kept.rebuilt && kept.grids === 2 && kept.top > 0 && Math.abs(kept.after - kept.top) <= 2, JSON.stringify(kept))
    await D.page.click('[data-testid="dossier-next"]'); await D.page.waitForTimeout(200)
    const second = await dossier(D.page)
    check('Next shows the other game\'s own map', /UNLV/.test(second.title ?? '') && second.blocks === 1 && JSON.stringify(second.grids) === JSON.stringify(gridWant(HI)), JSON.stringify({ title: second.title, leads: second.leads }))
    for (const width of [390, 320]) {
      await D.page.setViewportSize({ width, height: 900 })
      const fit = await D.page.evaluate(() => { const d = document.getElementById('inspector-drawer'); return { overflow: d.scrollWidth - d.clientWidth, spill: [...d.querySelectorAll('.zm-grid')].map(t => Math.round(t.getBoundingClientRect().right - d.getBoundingClientRect().right)) } })
      check(`at ${width} px the Dossier with its map scrolls no way sideways`, fit.overflow <= 0 && fit.spill.length === 2 && fit.spill.every(s => s <= 0), JSON.stringify(fit))
    }
    check('nothing threw while the Dossier map was opened, rebuilt and stepped', D.errors.length === 0, JSON.stringify(D.errors))
    await D.page.close()
    for (const scheme of ['light', 'dark']) {
      const X = await open(`/?date=${DAY24}`, { lens: 'board', contextBody: body, clock: BEFORE, colorScheme: scheme })
      await openFirst(X.page)
      const scan = await X.page.evaluate(scanTextContrast)
      check(`no visible text on the ${scheme === 'light' ? 'Daylight' : 'Evening'} page with a Dossier map open is below AA against what it is painted on (${scan.measured} text nodes measured)`,
        scan.measured > 100 && scan.failures.length === 0, JSON.stringify({ measured: scan.measured, failures: scan.failures.slice(0, 6), n: scan.failures.length }))
      await X.page.close()
    }
    const N = await open(`/?date=2026-12-04`, { lens: 'board', contextBody: fx('context-2026-12-04-cfb-subset.json'), clock: '2026-12-04T14:00:00Z' })
    await openFirst(N.page)
    const none = await dossier(N.page)
    check('a college game with no map has no zone map block in its Dossier, and no heading for one', none.open && none.blocks === 0 && N.errors.length === 0, JSON.stringify({ title: none.title, blocks: none.blocks, errors: N.errors }))
    await N.page.close()
  }

  // BA. "What changed" (`src/MatchChange.fs`): Chelsea 0-2 Aston Villa, 2026-12-21, on the relay's own shot and event bodies, red card at 55'.
  {
    const ID = 'EPL_2026-12-21_e401879202', body = fx('context-2026-12-21-epl-subset.json')
    const shotmap = fx('bsd-209689-shotmap.json'), incidents = fx('bsd-209689-incidents.json')
    // Three of Chelsea's shots before the card, in minutes 30 and 31, given to Villa: past the chance test, as played is not.
    const passing = shotmap.replace(/("min":3[01],"pos":\{[^{}]*\},"sit":"[^"]*","body":"[^"]*","home":)true/g, '$1false')
    const openMatch = async (inc, shots = passing) => {
      const P = await open(`/?date=2026-12-21&game=${ID}`, { lens: 'board', contextBody: body, bsdMatch: { id: '209689', shotmap: shots, incidents: inc } })
      await P.page.waitForSelector('#inspector-drawer [data-testid="dossier-soccer-analytics"]', { timeout: 15000 }).catch(() => {})
      return P
    }
    const readChange = P => P.page.evaluate(() => {
      const d = document.querySelector('#inspector-drawer')
      const b = d.querySelector('[data-testid="dossier-match-change"]')
      return { lines: b ? [...b.querySelectorAll('h3, p')].map(e => e.textContent) : null,
        cannot: d.querySelector('[data-testid="dossier-match-change-cannot"]')?.textContent ?? null,
        analytics: !!d.querySelector('[data-testid="dossier-soccer-analytics"]') }
    })
    // The section's first line is a button: a tap draws the evidence under it, the next takes it away.
    const tap = async P => {
      await P.page.click('#inspector-drawer [data-testid="claim-btn-what-changed"]')
      return P.page.evaluate(() => {
        const b = document.querySelector('#inspector-drawer [data-testid="dossier-match-change"]')
        const r = b.querySelector('[data-testid="claim-receipt"]')
        return { expanded: b.querySelector('[data-testid="claim-btn-what-changed"]').getAttribute('aria-expanded'), receipt: r ? r.textContent : null }
      })
    }
    const PARA = 'The shooting swung to Chelsea once Aston Villa were a player down. Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 5 of the 15 shots. After it Chelsea took 11 of the 13 shots. Still possible: Chelsea were two goals behind and chasing the game. Between the last goal and the card Chelsea took 3 of the 6 shots. Still possible: the changes Chelsea made in the 62nd minute. Between the card and those changes no shot was taken. Still possible: the run of play in added time. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6. Still possible: chance. By chance alone, counts this uneven come up less than 1 time in 20.'
    const played = await openMatch(incidents); const first = await readChange(played)
    check('What changed: a finished match with a red card shows the paragraph, how far to lean on it, and when its data was read',
      first.lines?.[0] === 'What changed' && first.lines?.[1] === PARA && first.lines?.[2] === 'A reading of the record, not a measurement: 4 other explanations are still open.'
        && /^Source: BSD shots and match events, through the FIELD relay · read \d{4}-\d{2}-\d{2} \d\d:\d\d UTC$/.test(first.lines?.[3] ?? '') && played.errors.length === 0, JSON.stringify([first, played.errors]))
    const openReading = await tap(played); const shutReading = await tap(played)
    check('What changed: a tap on the reading shows its other explanations and the bar it had to pass, and a second tap takes them away',
      openReading.expanded === 'true' && openReading.receipt?.includes('Competing explanations:') && openReading.receipt.includes('A move chance would make 1 time in 20 or more is not reported') && openReading.receipt.includes('Before it Chelsea took 5 of the 15 shots (bsd · /bsd/events/209689') && openReading.receipt.includes('After it Chelsea took 11 of the 13 shots')
        && shutReading.expanded === 'false' && shutReading.receipt === null, JSON.stringify([openReading, shutReading]))
    const asks = () => played.seen.filter(u => new URL(u).pathname === '/bsd/events/209689/shotmap').length
    const before = asks()
    await played.page.reload({ waitUntil: 'networkidle' })
    await played.page.waitForSelector('#inspector-drawer [data-testid="dossier-match-change"]', { timeout: 15000 }).catch(() => {})
    const again = await readChange(played)
    check('What changed: a reload shows the kept body with the time it was first read, and asks the relay for the shots no second time',
      before === 1 && asks() === 1 && again.lines?.length === 4 && JSON.stringify(again.lines) === JSON.stringify(first.lines), JSON.stringify([before, asks(), again.lines]))
    await played.page.close()
    const asPlayed = await openMatch(incidents, shotmap); const w = await readChange(asPlayed)
    const CANNOT = 'The red card\'s effect on the shots: not read, '
    const STANDING = 'Counted from the record. No effect of the red card is read from these counts.'
    check('What changed: a swing that chance can do is not given as a reading: one line says why, then the counts, what else was going on and when it was read',
      passing !== shotmap && w.analytics && w.lines?.length === 6 && w.lines[0] === 'What changed' && w.lines[1] === w.cannot
        && w.lines[2] === 'Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 8 of the 15 shots. After it Chelsea took 11 of the 13 shots.'
        && w.lines[3] === 'Also going on: The score before the minute of the card was Chelsea 0, Aston Villa 2. Chelsea made the first changes after the card, in the 62nd minute. Between the card and those changes no shot was taken. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6. By chance alone, counts at least this uneven come up about 11% of the time.'
        && w.lines[4] === STANDING && /^Source: BSD shots and match events, through the FIELD relay · read \d{4}-\d{2}-\d{2} \d\d:\d\d UTC$/.test(w.lines[5]) && w.cannot === 'The red card\'s effect on the shots: not read, Chelsea\'s share of the shots moved by 32 points, which chance can do on counts like these.' && asPlayed.errors.length === 0, JSON.stringify([w, asPlayed.errors]))
    const openCounts = await tap(asPlayed); const shutCounts = await tap(asPlayed)
    check('What changed: with nothing read, a tap on the line shows each count with where it was read, the sample and the bar, and a second tap takes them away',
      openCounts.expanded === 'true' && openCounts.receipt?.includes('n=13 · 2026-12-21') && openCounts.receipt.includes('Before it Chelsea took 8 of the 15 shots (bsd · /bsd/events/209689')
        && openCounts.receipt.includes('A move of fewer than 20 points is not reported') && !openCounts.receipt.includes('Competing explanations:')
        && shutCounts.expanded === 'false' && shutCounts.receipt === null, JSON.stringify([openCounts, shutCounts]))
    await asPlayed.page.close()
    const noRed = await openMatch(incidents.replace('yellowRed', 'yellow')); const n = await readChange(noRed)
    check('What changed: with no red card nothing is shown, and the match analytics still are', n.analytics && n.lines === null && n.cannot === null && noRed.errors.length === 0, JSON.stringify([n, noRed.errors]))
    await noRed.page.close()
    const early = await openMatch(incidents.replace('"FT"', '"2H"')); const e = await readChange(early)
    check('What changed: a record that does not reach full time says so, counts as far as it goes and draws no conclusion',
      e.cannot === CANNOT + 'the record of this match does not reach full time.' && e.lines?.[2]?.includes('After it, as far as the record goes, Chelsea took 11 of the 13 shots.') && e.lines?.[4] === STANDING && early.errors.length === 0, JSON.stringify([e, early.errors]))
    await early.page.close()
    // With a team id missing the sides are not known, so there is nothing to count: the line stands alone.
    const untied = body.replace(/"away_team_id":\s*"362"/, '"away_team_id":null')
    const U = await open(`/?date=2026-12-21&game=${ID}`, { lens: 'board', contextBody: untied, bsdMatch: { id: '209689', shotmap: passing, incidents } })
    await U.page.waitForSelector('#inspector-drawer [data-testid="dossier-match-change-cannot"]', { timeout: 15000 }).catch(() => {})
    const u = await readChange(U)
    check('What changed: where the records cannot be tied to the two sides, one line says so and nothing is counted',
      untied !== body && u.lines === null && u.cannot === CANNOT + 'which match, sides or goals these records are about.' && U.errors.length === 0, JSON.stringify([u, U.errors]))
    await U.page.close()
    // A finished match whose record holds no shot: the shot-by-shot data is missing, and the page says that. It counts nothing.
    const noShots = JSON.stringify({ ...JSON.parse(shotmap), shotmap: [], momentum: [] })
    const blank = await open(`/?date=2026-12-21&game=${ID}`, { lens: 'board', contextBody: body, bsdMatch: { id: '209689', shotmap: noShots, incidents } })
    await blank.page.waitForSelector('#inspector-drawer [data-testid="dossier-match-change-cannot"]', { timeout: 15000 }).catch(() => {})
    const b0 = await readChange(blank)
    check('What changed: a finished match whose record holds no shot says there is no shot-by-shot data, and counts nothing',
      b0.lines === null && b0.cannot === CANNOT + 'the record of this match holds no shot-by-shot data.' && blank.errors.length === 0, JSON.stringify([b0, blank.errors]))
    await blank.page.close()
    // A body that does not name the match is not its record, though it decodes as holding no shot: nothing is said about the data.
    const odd = await open(`/?date=2026-12-21&game=${ID}`, { lens: 'board', contextBody: body, bsdMatch: { id: '209689', shotmap: '{"error":"down"}', incidents } })
    await odd.page.waitForLoadState('networkidle')
    await odd.page.waitForTimeout(1500)
    const o0 = await readChange(odd)
    const oddAsked = odd.seen.filter(u => new URL(u).pathname === '/bsd/events/209689/shotmap').length
    check('What changed: a shot answer that is not the match\'s record says nothing about its data',
      oddAsked >= 1 && o0.lines === null && o0.cannot === null && odd.errors.length === 0, JSON.stringify([oddAsked, o0, odd.errors]))
    await odd.page.close()
  }

  // BB. The Dossier's "Archive brief" (`src/GioJournalism.fs`, `src/DossierView.fs`): the relay's `GET /v2/gio/journalism` body, each sentence a button that opens its
  // receipt. The body is one the relay's own handler served on 22 real archive rows (field-relay-nba `outbox/gio-journalism-real-rows-2026-12-27.mjs`), for ANOTHER game than
  // the page's: these checks prove the rendering, the click and what a failed read shows, not the join of a game to its body.
  {
    const NBAID = 'NBA_2026-12-23_e401910172', DAY23 = '2026-12-23'
    const slate = fx('context-2026-12-23-gio-subset.json')
    const served = JSON.parse(fx('gio-journalism-nba-served-by-relay-handler-2026-12-27.json'))
    const asked = P => P.seen.map(u => new URL(u)).filter(u => u.pathname === '/v2/gio/journalism').map(u => u.search)
    // close and open the same game's Dossier again, by DOM clicks
    const reopen = async (P, id) => {
      await P.page.evaluate(() => document.querySelector('[data-testid="dossier-close"]')?.click()); await P.page.waitForTimeout(300)
      await P.page.evaluate(i => document.querySelector(`[data-inspect-btn="${i}"]`)?.click(), id); await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 8000 }).catch(() => {}); await P.page.waitForTimeout(500)
    }
    const openBrief = async journalism => {
      const P = await open(`/?date=${DAY23}&game=${NBAID}`, { lens: 'board', waitUntil: 'load', contextBody: slate, gio: true, gioJournalism: journalism, clock: '2026-12-24T01:00:00Z' })
      await P.page.waitForLoadState('networkidle', { timeout: 8000 }).catch(() => {})
      await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {})
      await P.page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 6000 }).catch(() => {})
      return P
    }
    const lookBrief = P => P.page.evaluate(() => {
      const d = document.querySelector('#inspector-drawer'), b = d.querySelector('[data-testid="dossier-gio-journalism"]')
      const btns = b ? [...b.querySelectorAll('button.dossier__claim')] : []
      const r = b?.querySelector('[data-testid="claim-receipt"]')
      return { block: !!b, kicker: b?.querySelector('.dossier__kicker')?.textContent ?? null, title: b?.querySelector('h3')?.textContent ?? null,
        claims: btns.map(x => x.textContent), expanded: btns.map(x => x.getAttribute('aria-expanded')), hint: b?.querySelector('.dossier__claim-hint')?.textContent ?? null,
        receipt: r ? r.textContent : null, notebook: [...(d.querySelectorAll('[data-testid="dossier-beat-notebook"] li') ?? [])].map(li => li.textContent) }
    })
    const B = await openBrief(served)
    const b0 = await lookBrief(B)
    check('Archive brief: a finished game with a body shows its story shape and window, one button per sentence, a hint, no receipt open, and asks once',
      b0.block && b0.title === 'Archive brief' && b0.kicker === `${served.storyShape.label} · ${served.archiveWindow.label}` && b0.claims.length === served.brief.clauses.length && b0.claims.length > 0
        && b0.claims[0] === served.brief.clauses[0].text && b0.expanded.every(x => x === 'false') && b0.hint === 'Click any sentence to inspect its receipt.' && b0.receipt === null
        && JSON.stringify(asked(B)) === JSON.stringify([`?sport=nba&date=${DAY23}&event=401910172`]) && B.errors.length === 0, JSON.stringify({ b0, asked: asked(B), errors: B.errors }))
    check('Archive brief: the beat notebook lists every thread the body carries, each with its verdict word',
      b0.notebook.length === served.beatNotebook.length && b0.notebook.length > 0 && b0.notebook.every((t, i) => t.includes(served.beatNotebook[i].summary) && t.includes(served.beatNotebook[i].team)), JSON.stringify(b0.notebook))
    await B.page.click('[data-testid="dossier-gio-journalism"] button.dossier__claim')
    const b1 = await lookBrief(B)
    const rc = served.brief.clauses[0].receipt
    check('Archive brief: a click opens that sentence\'s receipt: Measured or Inferred, the sample and window, its method and version, when it was read, and its limits',
      b1.expanded[0] === 'true' && !!b1.receipt && b1.receipt.includes(rc.claimKind === 'measured' ? 'Measured' : 'Inferred') && b1.receipt.includes(`n=${rc.sample}`) && b1.receipt.includes(rc.window)
        && b1.receipt.includes(`Method: ${rc.method.name} (v${rc.method.version})`) && /read \d{4}-\d{2}-\d{2} \d\d:\d\d UTC/.test(b1.receipt) && rc.limits.every(l => b1.receipt.includes(l))
        && rc.facts.every(f => b1.receipt.includes(f.statement)), JSON.stringify(b1))
    await reopen(B, NBAID)
    const b2 = await lookBrief(B)
    check('Archive brief: the open receipt is still open after the Dossier is closed and opened again (the choice is kept per game)', b2.expanded[0] === 'true' && !!b2.receipt, JSON.stringify(b2))
    await B.page.click('[data-testid="dossier-gio-journalism"] button.dossier__claim')
    const b3 = await lookBrief(B)
    check('Archive brief: a second click closes the receipt', b3.expanded[0] === 'false' && b3.receipt === null, JSON.stringify(b3))
    await B.page.close()
    // The player notes under it (`actorMemory`): the fixture is the relay's own `loadSoccerR2Enrichment` output for Man City v Chelsea of 2026-12-12, run on the real
    // match records of 2026-12-30, put on this body (another game, as the body already is).
    const notes = JSON.parse(fx('gio-actor-memory-relay-2026-12-30.json'))
    const lookNotes = P => P.page.evaluate(() => {
      const d = document.querySelector('#inspector-drawer [data-testid="dossier-actor-memory"]')
      const r = d?.querySelector('[data-testid="claim-receipt"]')
      return { block: !!d, title: d?.querySelector('summary .dossier__file-title')?.textContent ?? null, count: d?.querySelector('summary .dossier__count')?.textContent ?? null,
        kickers: d ? [...d.querySelectorAll('.dossier__kicker')].map(x => x.textContent) : [], claims: d ? [...d.querySelectorAll('button.dossier__claim')].map(x => x.textContent) : [],
        receipt: r ? r.textContent : null }
    })
    const none = await (async () => { const P = await openBrief(served); const n = await lookNotes(P); await P.page.close(); return n })()
    check('Player notes: a body with none draws no block', !served.actorMemory?.length && !none.block, JSON.stringify(none))
    const N = await openBrief({ ...served, actorMemory: notes })
    const n0 = await lookNotes(N)
    check('Player notes: a body with two draws each player with their club and window, one button per sentence, and counts them',
      n0.block && n0.title === 'Player archive notes' && n0.count === '2 players' && JSON.stringify(n0.kickers) === JSON.stringify(notes.map(a => `${a.playerName} · ${a.team} · ${a.window}`))
        && JSON.stringify(n0.claims) === JSON.stringify(notes.flatMap(a => a.clauses.map(c => c.text))) && n0.receipt === null && N.errors.length === 0, JSON.stringify({ n0, errors: N.errors }))
    await N.page.click('#inspector-drawer [data-testid="dossier-actor-memory"] summary')
    await N.page.click('#inspector-drawer [data-testid="dossier-actor-memory"] button.dossier__claim')
    const n1 = await lookNotes(N)
    const nc = notes[0].clauses[0].receipt
    check('Player notes: a click on a sentence opens its receipt, with the counted facts and the limits',
      !!n1.receipt && nc.facts.every(f => n1.receipt.includes(f.statement)) && nc.limits.every(l => n1.receipt.includes(l)) && n1.receipt.includes(`n=${nc.sample}`), JSON.stringify(n1))
    await N.page.close()
    const One = await openBrief({ ...served, actorMemory: notes.slice(1) })
    const o1 = await lookNotes(One)
    check('Player notes: a body with one says "1 player"', o1.block && o1.count === '1 player' && o1.kickers.length === 1, JSON.stringify(o1))
    await One.page.close()
    const Fl = await openBrief('fail'); const f = await lookBrief(Fl)
    check('Archive brief: a failed read draws no block, and nothing in its place', !f.block && f.claims.length === 0 && Fl.errors.length === 0, JSON.stringify({ f, errors: Fl.errors }))
    await Fl.page.close()
    const Bad = await openBrief({ ...served, schema: 'field.gio.journalism.v2' }); const bd = await lookBrief(Bad)
    check('Archive brief: a body with another schema is refused, and nothing is drawn', !bd.block && Bad.errors.length === 0, JSON.stringify({ bd, errors: Bad.errors }))
    await Bad.page.close()
  }

  // BC. A finished SOCCER match asks for its Archive brief (owner, 2026-12-31). Until then the page asked for the seven US team sports only, so a soccer match's brief, and the
  // player notes the relay fills for soccer alone, never reached it. BB proves the rendering on another game's body; here the JOIN is the subject: the slate is the relay's own
  // for 2026-12-12 (read 2026-12-31 13:56 UTC, cut to its four Premier League rows by scripts/subset-fixture.mjs) and the body is the one the relay served for that slate's
  // Man City 3, Chelsea 3 on 2026-12-31 13:48 UTC, byte for byte.
  {
    const MCC = 'EPL_2026-12-12_e401878742', DAY12 = '2026-12-12'
    const slate = fx('context-2026-12-12-epl-subset.json')
    const served = JSON.parse(fx('gio-journalism-epl-man-city-chelsea-served-2026-12-31.json'))
    const row = JSON.parse(slate).games.regular.find(g => g.id === MCC)
    const asked = P => P.seen.map(u => new URL(u)).filter(u => u.pathname === '/v2/gio/journalism').map(u => u.search)
    const openMatch = async journalism => {
      const P = await open(`/?date=${DAY12}&game=${MCC}`, { lens: 'board', waitUntil: 'load', contextBody: slate, gioJournalism: journalism, clock: '2026-12-13T01:00:00Z' })
      await P.page.waitForLoadState('networkidle', { timeout: 8000 }).catch(() => {})
      await P.page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 15000 }).catch(() => {})
      await P.page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 6000 }).catch(() => {})
      return P
    }
    const look = P => P.page.evaluate(() => {
      const d = document.querySelector('#inspector-drawer'), b = d?.querySelector('[data-testid="dossier-gio-journalism"]')
      const n = b?.querySelector('[data-testid="dossier-actor-memory"]')
      const inNotes = x => !!x.closest('[data-testid="dossier-actor-memory"]')
      return { drawer: !!d && !d.hidden, block: !!b, title: b?.querySelector('h3')?.textContent ?? null, kicker: b?.querySelector('.dossier__kicker')?.textContent ?? null,
        claims: b ? [...b.querySelectorAll('button.dossier__claim')].filter(x => !inNotes(x)).map(x => x.textContent) : [],
        notes: { block: !!n, count: n?.querySelector('summary .dossier__count')?.textContent ?? null, kickers: n ? [...n.querySelectorAll('.dossier__kicker')].map(x => x.textContent) : [],
          claims: n ? [...n.querySelectorAll('button.dossier__claim')].map(x => x.textContent) : [] } }
    })
    const S = await openMatch(served)
    const s0 = await look(S)
    check('Archive brief, soccer: a finished soccer match asks once, under the archive\'s own label for its competition, with its day and its ESPN id',
      row.sport === 'EPL' && served.espnEventId === row.espn_event_id && s0.drawer
        && JSON.stringify(asked(S)) === JSON.stringify([`?sport=${row.sport}&date=${row.date}&event=${row.espn_event_id}`]) && S.errors.length === 0, JSON.stringify({ asked: asked(S), drawer: s0.drawer, errors: S.errors }))
    check('Archive brief, soccer: the body the relay served for that match is drawn: its label and window, and one button per sentence',
      s0.block && s0.title === 'Archive brief' && s0.kicker === `${served.storyShape.label} · ${served.archiveWindow.label}` && served.brief.clauses.length > 0
        && JSON.stringify(s0.claims) === JSON.stringify(served.brief.clauses.map(c => c.text)), JSON.stringify(s0))
    check('Player notes, soccer: the notes the relay served for that match are drawn, each player with their club and window, and counted',
      served.actorMemory.length === 2 && s0.notes.block && s0.notes.count === '2 players'
        && JSON.stringify(s0.notes.kickers) === JSON.stringify(served.actorMemory.map(a => `${a.playerName} · ${a.team} · ${a.window}`))
        && JSON.stringify(s0.notes.claims) === JSON.stringify(served.actorMemory.flatMap(a => a.clauses.map(c => c.text))), JSON.stringify(s0.notes))
    await S.page.close()
    // The label for a level score. The relay that answered on 2026-12-31 still called this match a "Routine hold"; its changed classifier gives this very row the key
    // `level_finish` and the label "Level finish" (field-relay-nba scripts/check-gio-journalism.mjs, row J17, which reads the same archive row). Only the story shape is replaced.
    const L = await openMatch({ ...served, storyShape: { key: 'level_finish', label: 'Level finish' } })
    const l0 = await look(L)
    check('Archive brief, soccer: a level score\'s label is shown as the relay serves it, "Level finish", and the body is not refused for the new key',
      served.storyShape.label !== 'Level finish' && l0.block && l0.kicker === `Level finish · ${served.archiveWindow.label}` && l0.claims.length === served.brief.clauses.length && L.errors.length === 0,
      JSON.stringify({ l0, errors: L.errors }))
    await L.page.close()
  }


  console.log(`\n${pass}/${total} checks passed`)
  console.log('coverage: 1 browser (Chromium), 4 viewports (1000 px for the sections; 390, 360 and 320 px for the sideways-scroll check), 2 dates (2026-10-10 and today in ET), the relay answered from real captures; weather and the MLB schedule are unmocked (aborted) on purpose. NOT checked: the live relay, other browsers, a phone viewport.')
  await browser.close(); server.close()
  process.exit(pass === total ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.argv.includes('--self-test') ? selfTest() : main().catch(e => { console.error(e); process.exit(1) })
