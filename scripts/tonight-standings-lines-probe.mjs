// field-tonight: the DEPLOYED page's Standings lines, read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Written 2026-12-05 for the "Zones from the feed" commits (owner order,
// 2026-12-05: Lens 3's dashed lines are the feed's own zone notes): 1772a5e (the seven single-table soccer leagues) and the MLS commit after it. Their suite rows and browser check hold the logic against the real
// captures of 2026-11-30 to 2026-12-03; nothing had read the live page.
//
// What is read. For each of the eight leagues whose feed states zone notes (Premier League, UEFA league phase, EFL Championship, La Liga, Bundesliga, Serie A, Ligue 1, MLS) the page's Standings tab is pressed and, for
// each table on it, two things are read: the number of rows and the places after which a dashed line falls (`tr.tb__row--cut`, counted from 1 within its table).
// The oracle is the relay's OWN body for that league (the raw JSON, read by this script immediately before AND after the tab is pressed: the page must equal either reading, so a feed that changes between the reads is
// not a defect), derived by `zoneLinesOf`: a line sits between two adjacent places (ordered by the feed's `rank` stat) whose `note.description` differ, trimmed and case ignored; the places with no note share one unnamed
// zone, so a line falls between a noted place and an unnoted one and never between two unnoted ones. That rule is written out here a second time and shares no code with the page's `Stakes.linesOf` (F#); the self-test pins
// it to the same literals the suite and the browser check pin, on the real captures.
//
// Verdicts per league: AGREE (the page's tables equal the oracle's, and at least one line is drawn), AGREE-NO-LINES (equal, and no line anywhere: the drawing was not exercised, so it is not counted as a proof),
// DISAGREE, PAGE-UNREADABLE (no table on the page for the pressed tab), PAGE-NAMED-FAILURE (the page said, in words, that it did not load the table: printed and never counted), RELAY-UNREADABLE (the oracle could not be
// read or is not a standings body). Overall: PASS only when every league is AGREE or AGREE-NO-LINES and at least one is AGREE; NO-LINES-TO-COMPARE when all agree on none; otherwise NOT-PASS. Exit status 0 only for PASS.
//
// Usage: node scripts/tonight-standings-lines-probe.mjs --self-test
//        node scripts/tonight-standings-lines-probe.mjs        (the browser half; runner only; URL=<site> overrides the site)
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = process.env.URL ?? 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'

/** The leagues read: the page's tab key, the relay route the page reads for it (`Tables.route`), and which tables of the body the page reads: 'first' (a league's one table, `children[0]`) or 'all' (MLS: both conferences). */
export const LEAGUES = [
  { key: 'epl', label: 'Premier League', route: '/espn-standings/soccer/eng.1/standings', tables: 'first' },
  { key: 'ucl', label: 'UEFA league phase', route: '/espn-standings/soccer/uefa.champions/standings', tables: 'first' },
  { key: 'championship', label: 'EFL Championship', route: '/espn-standings/soccer/eng.2/standings', tables: 'first' },
  { key: 'laliga', label: 'La Liga', route: '/espn-standings/soccer/esp.1/standings', tables: 'first' },
  { key: 'bundesliga', label: 'Bundesliga', route: '/espn-standings/soccer/ger.1/standings', tables: 'first' },
  { key: 'seriea', label: 'Serie A', route: '/espn-standings/soccer/ita.1/standings', tables: 'first' },
  { key: 'ligue1', label: 'Ligue 1', route: '/espn-standings/soccer/fra.1/standings', tables: 'first' },
  { key: 'mls', label: 'MLS', route: '/espn-standings/soccer/usa.1/standings', tables: 'all' },
]

/** The tables of a standings body with the places after which a dashed line falls: [{ rows, lines }], one per table read (`which`: 'first' or 'all'). Null when the body is not a standings body: no children, a table with no
 *  entries, an entry with no whole `rank`, or a note whose description is present and is not text (the page refuses that body by name, so the oracle does not guess a zone for it). Pure. */
export const zoneLinesOf = (body, which) => {
  const children = body && Array.isArray(body.children) ? body.children : null
  if (!children || children.length === 0) return null
  const out = []
  for (const child of which === 'all' ? children : children.slice(0, 1)) {
    const entries = child && child.standings && Array.isArray(child.standings.entries) ? child.standings.entries : null
    if (!entries || entries.length === 0) return null
    const places = []
    for (const e of entries) {
      const rank = (e && Array.isArray(e.stats) ? e.stats : []).find(s => s && s.name === 'rank')
      if (!rank || !Number.isInteger(rank.value)) return null
      const d = e.note ? e.note.description : undefined
      if (d !== undefined && d !== null && typeof d !== 'string') return null
      const zone = typeof d === 'string' ? d.trim().toLowerCase() : ''
      places.push({ rank: rank.value, zone: zone === '' ? null : zone })
    }
    places.sort((a, b) => a.rank - b.rank)
    const lines = []
    for (let i = 0; i + 1 < places.length; i++) if (places[i].zone !== places[i + 1].zone) lines.push(places[i].rank)
    out.push({ rows: places.length, lines })
  }
  return out
}

/** What the page drew, in the oracle's shape. `sections`: one `{ cut: [boolean per row, top to bottom] }` per table section on the page. Null when there is none. Pure. */
export const shownOf = sections =>
  Array.isArray(sections) && sections.length > 0
    ? sections.map(s => ({ rows: s.cut.length, lines: s.cut.flatMap((c, i) => (c ? [i + 1] : [])) }))
    : null

/** One league's verdict. `shown`: `shownOf`'s answer; `failure`: the page's own words when it said the table did not load, else null; `before`/`after`: `zoneLinesOf` of the relay's body around the page read. Pure. */
export const leagueVerdict = ({ shown, failure, before, after }) => {
  if (failure) return 'PAGE-NAMED-FAILURE'
  if (!shown) return 'PAGE-UNREADABLE'
  if (!before || !after) return 'RELAY-UNREADABLE'
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b)
  if (!same(shown, before) && !same(shown, after)) return 'DISAGREE'
  return shown.every(t => t.lines.length === 0) ? 'AGREE-NO-LINES' : 'AGREE'
}

/** The whole verdict, over one entry per league in `LEAGUES` (each `{ key, verdict }`). A missing or unknown league is NOT-PASS: the denominator is the list above, not whatever was read. Pure. */
export const probeVerdict = leagues => {
  const keys = (leagues ?? []).map(l => l.key)
  if (keys.length !== LEAGUES.length || !LEAGUES.every(L => keys.includes(L.key))) return 'NOT-PASS'
  const vs = leagues.map(l => l.verdict)
  if (!vs.every(v => v === 'AGREE' || v === 'AGREE-NO-LINES')) return 'NOT-PASS'
  return vs.some(v => v === 'AGREE') ? 'PASS' : 'NO-LINES-TO-COMPARE'
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const entry = (team, rank, desc) => ({ team: { shortDisplayName: team }, stats: [{ name: 'rank', value: rank }, { name: 'points', value: 10 }], ...(desc === undefined ? {} : { note: { description: desc } }) })
  const body = (...tables) => ({ children: tables.map((entries, i) => ({ name: 'T' + i, standings: { entries } })) })
  // the rule, on bodies written by hand
  eq('a line falls after the last place of a zone, where the next place states another', zoneLinesOf(body([entry('A', 1, 'Up'), entry('B', 2, 'Up'), entry('C', 3), entry('D', 4, 'Down')]), 'first'), [{ rows: 4, lines: [2, 3] }])
  eq('one zone written in two casings is one zone', zoneLinesOf(body([entry('A', 1, 'Promotion playoffs'), entry('B', 2, 'Promotion Playoffs'), entry('C', 3)]), 'first'), [{ rows: 3, lines: [2] }])
  eq('the places are ordered by rank, not by the feed', zoneLinesOf(body([entry('C', 3, 'Down'), entry('A', 1, 'Up'), entry('B', 2, 'Up')]), 'first'), [{ rows: 3, lines: [2] }])
  eq('a description of blanks, or none, or null, is no zone', zoneLinesOf(body([entry('A', 1, '  '), entry('B', 2), entry('C', 3, null)]), 'first'), [{ rows: 3, lines: [] }])
  eq('a table with no note anywhere has no line', zoneLinesOf(body([entry('A', 1), entry('B', 2)]), 'first'), [{ rows: 2, lines: [] }])
  eq("'first' reads one table", zoneLinesOf(body([entry('A', 1, 'x'), entry('B', 2)], [entry('C', 1), entry('D', 2)]), 'first'), [{ rows: 2, lines: [1] }])
  eq("'all' reads each table, in the feed's order", zoneLinesOf(body([entry('A', 1, 'x'), entry('B', 2)], [entry('C', 1), entry('D', 2, 'y')]), 'all'), [{ rows: 2, lines: [1] }, { rows: 2, lines: [1] }])
  eq('no children is not a standings body', zoneLinesOf({ children: [] }, 'first'), null)
  eq('a body that is not an object is not a standings body', zoneLinesOf(null, 'all'), null)
  eq('a table with no entries is not a standings body', zoneLinesOf(body([]), 'first'), null)
  eq("'all' holds every table to it: a second table with no entries", zoneLinesOf(body([entry('A', 1)], []), 'all'), null)
  eq('an entry with no rank is not a standings body', zoneLinesOf(body([{ team: { shortDisplayName: 'A' }, stats: [] }]), 'first'), null)
  eq('a rank that is not whole is not a standings body', zoneLinesOf(body([entry('A', 1.5)]), 'first'), null)
  eq('a description that is not text is refused, not guessed', zoneLinesOf(body([entry('A', 1, 7)]), 'first'), null)
  // the same rule, pinned to the real captures with the literals the suite and the browser check pin (each derived from the raw JSON by a script that shares no code with the page)
  const capture = (file, which) => zoneLinesOf(JSON.parse(readFileSync(fileURLToPath(new URL(`../test/fixtures/${file}`, import.meta.url)), 'utf8')), which)
  eq('capture: Premier League 2026-12-03', capture('standings-eng1-2026-12-03.json', 'first'), [{ rows: 20, lines: [4, 5, 17] }])
  eq('capture: UEFA league phase 2026-11-30', capture('standings-ucl-2026-11-30.json', 'first'), [{ rows: 36, lines: [8, 16, 24] }])
  eq('capture: EFL Championship 2026-12-01', capture('standings-eng2-2026-12-01.json', 'first'), [{ rows: 24, lines: [2, 8, 21] }])
  eq('capture: La Liga 2026-12-03', capture('standings-esp1-2026-12-03.json', 'first'), [{ rows: 20, lines: [5, 6, 7, 9, 10, 17] }])
  eq('capture: Bundesliga 2026-12-03', capture('standings-ger1-2026-12-03.json', 'first'), [{ rows: 18, lines: [4, 6, 7, 15, 16] }])
  eq('capture: Serie A 2026-12-03', capture('standings-ita1-2026-12-03.json', 'first'), [{ rows: 20, lines: [4, 6, 7, 17] }])
  eq('capture: Ligue 1 2026-12-03', capture('standings-fra1-2026-12-03.json', 'first'), [{ rows: 18, lines: [3, 4, 6, 7, 15, 16] }])
  eq('capture: MLS 2026-11-30, both conferences', capture('standings-mls-2026-11-30.json', 'all'), [{ rows: 15, lines: [7, 9] }, { rows: 15, lines: [7, 9] }])
  eq('capture: MLS read as a single table reads only the first conference', capture('standings-mls-2026-11-30.json', 'first'), [{ rows: 15, lines: [7, 9] }])
  // what the page drew
  eq('the page: lines are counted from 1 within each table', shownOf([{ cut: [false, true, false, false, true] }, { cut: [true, false] }]), [{ rows: 5, lines: [2, 5] }, { rows: 2, lines: [1] }])
  eq('the page: no section is null, not an empty table', shownOf([]), null)
  eq('the page: an absent reading is null', shownOf(null), null)
  // the league verdicts
  const T = (rows, ...lines) => ({ rows, lines })
  const v = o => leagueVerdict({ failure: null, ...o })
  eq('the page equals the first reading', v({ shown: [T(20, 4, 5, 17)], before: [T(20, 4, 5, 17)], after: [T(20, 4, 17)] }), 'AGREE')
  eq('...or the second', v({ shown: [T(20, 4, 17)], before: [T(20, 4, 5, 17)], after: [T(20, 4, 17)] }), 'AGREE')
  eq('...and disagrees with neither', v({ shown: [T(20, 4, 5)], before: [T(20, 4, 5, 17)], after: [T(20, 4, 17)] }), 'DISAGREE')
  eq('a table of another length disagrees even when its lines are the same', v({ shown: [T(19, 4, 5, 17)], before: [T(20, 4, 5, 17)], after: [T(20, 4, 5, 17)] }), 'DISAGREE')
  eq('two tables are compared table by table', v({ shown: [T(15, 7, 9), T(15, 7, 9)], before: [T(15, 7, 9), T(15, 7)], after: [T(15, 7, 9), T(15, 7)] }), 'DISAGREE')
  eq('no line drawn and none stated is agreement that proves nothing about the drawing', v({ shown: [T(30)], before: [T(30)], after: [T(30)] }), 'AGREE-NO-LINES')
  eq('lines drawn where the relay states none disagree', v({ shown: [T(30, 7)], before: [T(30)], after: [T(30)] }), 'DISAGREE')
  eq('no line drawn where the relay states some disagrees', v({ shown: [T(20)], before: [T(20, 4)], after: [T(20, 4)] }), 'DISAGREE')
  eq('a tab with no table is unreadable', v({ shown: null, before: [T(20, 4)], after: [T(20, 4)] }), 'PAGE-UNREADABLE')
  eq("a table the page says did not load is the page's own named failure, not a pass, whatever the relay says", leagueVerdict({ shown: null, failure: 'The MLS table did not load: unreadable: zone notes: x', before: [T(30)], after: [T(30)] }), 'PAGE-NAMED-FAILURE')
  eq('an unreadable relay is never AGREE', v({ shown: [T(20, 4)], before: null, after: [T(20, 4)] }), 'RELAY-UNREADABLE')
  eq('...on either reading', v({ shown: [T(20, 4)], before: [T(20, 4)], after: null }), 'RELAY-UNREADABLE')
  // the whole verdict
  const all = (f = () => 'AGREE') => LEAGUES.map(L => ({ key: L.key, verdict: f(L) }))
  eq('every league agrees', probeVerdict(all()), 'PASS')
  eq('one league disagreeing is NOT-PASS', probeVerdict(all(L => (L.key === 'mls' ? 'DISAGREE' : 'AGREE'))), 'NOT-PASS')
  eq('one league that named a failure is NOT-PASS', probeVerdict(all(L => (L.key === 'epl' ? 'PAGE-NAMED-FAILURE' : 'AGREE'))), 'NOT-PASS')
  eq('one league with no lines among others that agree is still PASS', probeVerdict(all(L => (L.key === 'seriea' ? 'AGREE-NO-LINES' : 'AGREE'))), 'PASS')
  eq('every league agreeing on no line is not a pass', probeVerdict(all(() => 'AGREE-NO-LINES')), 'NO-LINES-TO-COMPARE')
  eq('a league never read is NOT-PASS', probeVerdict(all().filter(l => l.key !== 'ucl')), 'NOT-PASS')
  eq('a league that is not in the list is NOT-PASS', probeVerdict([...all().filter(l => l.key !== 'ucl'), { key: 'nba', verdict: 'AGREE' }]), 'NOT-PASS')
  eq('nothing read is NOT-PASS', probeVerdict([]), 'NOT-PASS')
  // the list itself: eight leagues, each key once, each route the one the page reads
  eq('the eight leagues', LEAGUES.map(L => L.key), ['epl', 'ucl', 'championship', 'laliga', 'bundesliga', 'seriea', 'ligue1', 'mls'])
  eq('only MLS reads all its tables', LEAGUES.filter(L => L.tables === 'all').map(L => L.key), ['mls'])
  // the routes and keys above are a COPY of `Tables.route` and `Tables.key` (F#): each is checked against the source here, or a typo would read another league's body
  const tablesFs = readFileSync(fileURLToPath(new URL('../src/Tables.fs', import.meta.url)), 'utf8')
  const CASE = { epl: 'Epl', ucl: 'Ucl', championship: 'Championship', laliga: 'LaLiga', bundesliga: 'Bundesliga', seriea: 'SerieA', ligue1: 'Ligue1', mls: 'Mls' }
  for (const L of LEAGUES) {
    eq(`${L.key}: the route is the one Tables.route gives ${CASE[L.key]}`, tablesFs.includes(`| ${CASE[L.key]} -> "${L.route}"`), true)
    eq(`${L.key}: the key is the one Tables.key gives ${CASE[L.key]}`, tablesFs.includes(`| ${CASE[L.key]} -> "${L.key}"`), true)
  }
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', v({ shown: [T(20, 4, 5)], before: [T(20, 4, 5, 17)], after: [T(20, 4, 5, 17)] }), 'AGREE')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-standings-lines-probe self-test: ok (the deliberately wrong expectation was refused)')
}

const readRelay = async path => {
  try { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(25000) }); return { status: r.status, body: r.status === 200 ? await r.json() : null } }
  catch (e) { return { status: null, body: null, error: String((e && e.message) || e) } }
}

/** The browser half. `opts`, all optional (scripts/standings-probe-dryrun.mjs passes them, as seriea-probe-dryrun.mjs does for the Serie A probe): `site` (default: the deployed page), `fetchJson` (how the oracle reads the relay's
 *  body: default a real fetch), `onPage` (called with the page before it navigates: a dry run mocks the relay there), `write` (default true: write the record), `noExit` (return the result instead of exiting). */
export const probe = async (opts = {}) => {
  const site = opts.site ?? SITE
  const fetchJson = opts.fetchJson ?? readRelay
  const { chromium } = await import('playwright')
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const out = { generated_at: new Date().toISOString(), page: site }
  out.siteVersion = (await fetch(`${site}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
  if (opts.onPage) await opts.onPage(page)
  const errors = []; page.on('pageerror', e => errors.push(String(e)))
  const requests = []
  page.on('response', r => { const u = new URL(r.url()); if (/^\/espn-standings\//.test(u.pathname)) requests.push({ path: u.pathname, status: r.status() }) })
  await page.goto(`${site}/?lens=pickem`, { waitUntil: 'domcontentloaded' })
  await page.waitForSelector('#panel-tables .tb__tab', { timeout: 45000 }).catch(() => {})
  out.tabs = await page.$$eval('#panel-tables .tb__tab', bs => bs.map(b => b.getAttribute('data-league'))).catch(() => [])
  const leagues = []
  for (const L of LEAGUES) {
    const before = await fetchJson(L.route)
    let read = { sections: [], failure: null, selected: null }
    if (out.tabs.includes(L.key)) {
      // the click repaints the whole panel (`TablesView.paint` rebuilds it), so wait for THIS league's tab to be the selected one and for its table, or its named failure, to be there
      await page.evaluate(k => document.querySelector(`#panel-tables .tb__tab[data-league="${k}"]`)?.click(), L.key)
      await page.waitForFunction(k => {
        const tab = document.querySelector(`#panel-tables .tb__tab[data-league="${k}"]`)
        return !!tab && tab.getAttribute('aria-selected') === 'true' && !!(document.querySelector('#panel-tables [data-testid="table-section"]') || document.querySelector('#panel-tables .tb__state--failed'))
      }, L.key, { timeout: 30000 }).catch(() => {})
      read = await page.evaluate(() => ({
        sections: [...document.querySelectorAll('#panel-tables [data-testid="table-section"]')].map(sec => ({ heading: sec.querySelector('.tb__heading')?.textContent ?? '', cut: [...sec.querySelectorAll('tbody tr.tb__row')].map(tr => tr.classList.contains('tb__row--cut')) })),
        failure: document.querySelector('#panel-tables .tb__state--failed')?.textContent ?? null,
        selected: document.querySelector('#panel-tables .tb__tab[aria-selected="true"]')?.getAttribute('data-league') ?? null
      })).catch(e => ({ sections: [], failure: null, selected: null, error: String(e) }))
    }
    const after = await fetchJson(L.route)
    const shown = read.selected === L.key ? shownOf(read.sections) : null
    const relayBefore = zoneLinesOf(before.body, L.tables), relayAfter = zoneLinesOf(after.body, L.tables)
    leagues.push({ key: L.key, label: L.label, route: L.route, tabPresent: out.tabs.includes(L.key), selected: read.selected, headings: read.sections.map(s => s.heading), shown, failure: read.failure,
      relayBefore, relayAfter, relayStatus: [before.status, after.status], verdict: leagueVerdict({ shown, failure: read.failure, before: relayBefore, after: relayAfter }) })
  }
  await browser.close()
  out.leagues = leagues
  out.standingsRequests = requests
  out.pageErrors = errors
  out.verdict = probeVerdict(leagues)
  const compared = leagues.filter(l => l.verdict === 'AGREE')
  out.coverage = `read ${leagues.filter(l => l.shown).length} of ${LEAGUES.length} leagues' Standings tabs on the live page (${LEAGUES.map(L => L.key).join(', ')}) against the relay's own body for each, read before and after the tab; `
    + `${compared.length} of ${LEAGUES.length} agreed on at least one line (${compared.reduce((n, l) => n + l.shown.reduce((m, t) => m + t.lines.length, 0), 0)} lines compared across ${compared.reduce((n, l) => n + l.shown.length, 0)} tables); `
    + `per table: the row count and the places after which a dashed line falls. NOT checked: the clubs, the cell values, the Tonight pills, the zone names (the page shows none), the NBA, NHL and NFL tabs (no entry in their captures carries a zone note, and the NHL's wildcardSequence is not read), `
    + `other browsers, phone widths, any day but this one.`
  if (opts.write !== false) {
    mkdirSync('outbox', { recursive: true })
    writeFileSync('outbox/tonight-standings-lines-probe-latest.json', JSON.stringify(out, null, 1) + '\n')
  }
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage,
    leagues: leagues.map(l => ({ key: l.key, verdict: l.verdict, shown: l.shown, relayBefore: l.relayBefore, relayAfter: l.relayAfter, failure: l.failure })), pageErrors: errors.length }, null, 1))
  if (!opts.noExit) process.exit(out.verdict === 'PASS' ? 0 : 1)
  return out
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
