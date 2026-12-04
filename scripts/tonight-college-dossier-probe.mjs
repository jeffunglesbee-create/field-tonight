// field-tonight: the DEPLOYED page's college Dossier, read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Consumers slice 4's done condition (Rule 87.2,
// outbox/cc-session-2026-12-03-consumers-from-the-dossier-prototype.md): a college football and a college basketball Dossier, opened on the live page, show "Last five games" WITH ROWS, or say in
// words why they have none. It settles the one premise the fixtures cannot: that the relay-SERVED college summary body decodes (`/espn-summary/.../college-football/summary` was a 403 until the
// relay admitted the hyphen; its body was read only through a probe that truncates at 12 KB, short of the `header` key the decoder needs).
//
// Which games: the first CFB row and the first CBB row that (a) the relay's slate gives an ESPN event id and both team ids and (b) the PAGE DREW A CARD FOR, today then tomorrow in ET. (b) matters:
// the page draws college basketball cards only for the owner's conference set (8 cards of 21 relay rows on 2026-12-04), and a Dossier opens from a card, so a row with no card has no Dossier. The
// first version of this probe picked from the relay's rows alone, chose Prairie View v Jarvis Chrstn (no card), and its drawer never opened: a flaw in the probe, found by the first run and
// confirmed by `tonight-slate-probe` (CBB 8 cards, 21 rows). Only the two picked games are opened: the manifest says so in its `coverage` line (Rule 91), never "the college Dossier works".
//
// Verdicts, never mixed: PASS (every wanted sport's Dossier drew the block with its four rows), NAMED (every Dossier drew the block or a named reason, and at least one named a reason: the note is
// printed and read by a person, never counted as a pass), NO-GAME (a wanted sport has no pickable row on the slate), FAIL (a Dossier did not open, or drew neither the block nor a reason).
// Exit status 0 only for PASS.
//
// Usage: node scripts/tonight-college-dossier-probe.mjs --self-test
//        node scripts/tonight-college-dossier-probe.mjs        (the browser half; runner only)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const WANTED = ['CFB', 'CBB']
/** The four rows of the "Last five games" block, in the order the Dossier draws them, after its header row. */
export const RECENT_LABELS = ['Results (oldest first)', 'Record', 'Scored-conceded', 'Latest game']

/** The first row of each wanted sport that can be asked for (an ESPN event id and both ESPN team ids) AND has a card on the page, looking at the days in the order given. `contexts`: [{ day, rows, drawn }],
 *  `drawn` the game ids of the cards the page drew that day (null when the page could not be read: nothing is drawn). Pure. */
export const pickGames = (contexts, wanted = WANTED) => {
  const picks = []
  const seen = Object.fromEntries(wanted.map(s => [s, { rows: 0, askable: 0, drawn: 0, pickable: 0 }]))
  for (const { day, rows, drawn } of contexts) {
    const onPage = new Set(drawn ?? [])
    for (const g of rows ?? []) {
      if (!seen[g.sport]) continue
      seen[g.sport].rows++
      const askable = !!(g.espn_event_id && g.home_team_id && g.away_team_id && g.id)
      const isDrawn = onPage.has(g.id)
      if (askable) seen[g.sport].askable++
      if (isDrawn) seen[g.sport].drawn++
      if (askable && isDrawn) {
        seen[g.sport].pickable++
        if (!picks.some(p => p.sport === g.sport)) picks.push({ sport: g.sport, day, id: g.id, home: g.home, away: g.away, eventId: String(g.espn_event_id) })
      }
    }
  }
  return { picks, seen }
}

/** One Dossier's "Last five games", from what the page drew: `rows` (the block's table as arrays of cell text, or null when there is no block) and `note` (the block's own `-cannot` text, or ''). Pure. */
export const classifyRecent = ({ rows, note }) => {
  const hasRows = Array.isArray(rows)
  const hasNote = typeof note === 'string' && note !== ''
  if (hasRows && !hasNote) {
    const labelsOk = rows.length === 1 + RECENT_LABELS.length && RECENT_LABELS.every((l, i) => rows[i + 1]?.[0] === l)
    const cellsOk = rows.slice(1).every(r => r.length === 3 && r[1] !== '' && r[2] !== '')
    return labelsOk && cellsOk ? 'ROWS' : 'NEITHER'
  }
  if (!hasRows && hasNote) return /^Last five games unavailable: ESPN match summary \((?!reading it now|not read yet).+\)$/s.test(note) ? 'NAMED' : 'NEITHER'
  return 'NEITHER'
}

/** The run's verdict from the games opened. `games`: [{ sport, drawerOpen, klass }]. Pure. */
export const verdictOf = (games, wanted = WANTED) => {
  if (!wanted.every(s => games.some(g => g.sport === s))) return 'NO-GAME'
  if (games.some(g => !g.drawerOpen || g.klass === 'NEITHER')) return 'FAIL'
  return games.every(g => g.klass === 'ROWS') ? 'PASS' : 'NAMED'
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const row = (sport, id, ev = '1', h = '2', a = '3') => ({ sport, id, home: 'H', away: 'A', espn_event_id: ev, home_team_id: h, away_team_id: a })
  // pickGames
  const day1 = { day: '2026-12-04', rows: [row('NBA', 'n1'), row('CFB', 'c0', null), row('CFB', 'c1'), row('CFB', 'c2'), row('CBB', 'b1', '9', null), row('CBB', 'b0')], drawn: ['n1', 'c0', 'c1', 'c2', 'b1'] }
  const day2 = { day: '2026-12-05', rows: [row('CBB', 'b2'), row('CBB', 'b3')], drawn: ['b3'] }
  const picked = pickGames([day1, day2])
  eq('picks the first row of each wanted sport that is askable AND drawn: not one with no event id, not one with no card (b0, b2: the Prairie View flaw), not another sport', picked.picks.map(p => [p.sport, p.day, p.id]), [['CFB', '2026-12-04', 'c1'], ['CBB', '2026-12-05', 'b3']])
  eq('counts the rows, the askable ones, the drawn ones and the pickable ones of the wanted sports (the coverage the manifest prints)', picked.seen, { CFB: { rows: 3, askable: 2, drawn: 3, pickable: 2 }, CBB: { rows: 4, askable: 3, drawn: 2, pickable: 1 } })
  eq('a page that could not be read draws nothing, so nothing is picked', pickGames([{ day: 'd', rows: [row('CFB', 'c1')], drawn: null }]).picks, [])
  eq('no college row at all picks nothing', pickGames([{ day: 'd', rows: [row('NBA', 'n')], drawn: ['n'] }]).picks, [])
  // classifyRecent
  const good = [['', 'Liberty', 'Jax State'], ['Results (oldest first)', 'W W W W W', 'W W L W W'], ['Record', '5-0', '4-1'], ['Scored-conceded', '204-90', '148-82'], ['Latest game', 'W 52-29 @ X (2026-11-28, NCAAF)', 'W 28-14 @ Y (2026-11-28, NCAAF)']]
  eq('the block with its four rows and a value in both columns is ROWS', classifyRecent({ rows: good, note: '' }), 'ROWS')
  eq('a block with a row missing is not ROWS', classifyRecent({ rows: good.slice(0, 4), note: '' }), 'NEITHER')
  eq('a block whose rows are in another order is not ROWS', classifyRecent({ rows: [good[0], good[2], good[1], good[3], good[4]], note: '' }), 'NEITHER')
  eq('a block with an empty cell is not ROWS', classifyRecent({ rows: [good[0], good[1], good[2], good[3], ['Latest game', 'W 1-0 @ X (d, c)', '']], note: '' }), 'NEITHER')
  eq('no block and ESPN\'s named reason is NAMED', classifyRecent({ rows: null, note: 'Last five games unavailable: ESPN match summary (ESPN\'s summary carries no lastFiveGames)' }), 'NAMED')
  eq('no block and a fetch failure is NAMED', classifyRecent({ rows: null, note: 'Last five games unavailable: ESPN match summary (HTTP 502)' }), 'NAMED')
  eq('the "reading it now" and "not read yet" notes are NOT a final answer', ['reading it now', 'not read yet'].map(w => classifyRecent({ rows: null, note: `Last five games unavailable: ESPN match summary (${w})` })), ['NEITHER', 'NEITHER'])
  eq('a named reason that spans two lines (the decoder\'s failure text does: "Error at: ..." then a newline) is NAMED, not NEITHER (the second live run, 2026-12-04, classified Duke v Harvard NEITHER for this)', classifyRecent({ rows: null, note: 'Last five games unavailable: ESPN match summary (Error at: $.lastFiveGames.[0].events.[3]\nThe following `failure` occurred with the decoder: event 1: atVs is "x")' }), 'NAMED')
  eq('no block and no note is NEITHER', classifyRecent({ rows: null, note: '' }), 'NEITHER')
  eq('a block AND a note is NEITHER (the page contradicts itself)', classifyRecent({ rows: good, note: 'Last five games unavailable: ESPN match summary (x)' }), 'NEITHER')
  eq('a note that is not the block\'s own wording is NEITHER', classifyRecent({ rows: null, note: 'something else' }), 'NEITHER')
  // verdictOf
  const g = (sport, klass, drawerOpen = true) => ({ sport, klass, drawerOpen })
  eq('both sports drawn with rows is PASS', verdictOf([g('CFB', 'ROWS'), g('CBB', 'ROWS')]), 'PASS')
  eq('one sport with a named reason is NAMED, never PASS', verdictOf([g('CFB', 'ROWS'), g('CBB', 'NAMED')]), 'NAMED')
  eq('a Dossier that drew neither is FAIL', verdictOf([g('CFB', 'ROWS'), g('CBB', 'NEITHER')]), 'FAIL')
  eq('a drawer that did not open is FAIL even when the class reads ROWS', verdictOf([g('CFB', 'ROWS'), g('CBB', 'ROWS', false)]), 'FAIL')
  eq('a wanted sport with no game opened is NO-GAME', verdictOf([g('CFB', 'ROWS')]), 'NO-GAME')
  eq('NO-GAME outranks a failure in the games that were opened', verdictOf([g('CFB', 'NEITHER')]), 'NO-GAME')
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', verdictOf([g('CFB', 'NAMED'), g('CBB', 'NAMED')]), 'PASS')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-college-dossier-probe self-test: ok (the deliberately wrong expectation was refused)')
}

// ── the browser half (not run by --self-test) ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const probe = async () => {
  const { chromium } = await import('playwright')
  const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
  const days = [et(new Date()), et(new Date(Date.now() + 86400000))]
  const out = { probedAt: new Date().toISOString(), days }
  const contexts = []
  const browser = await chromium.launch()
  for (const day of days) {
    const r = await fetch(`${RELAY}/context/date/${day}?include=cbb`, { signal: AbortSignal.timeout(40000) }).then(async x => ({ status: x.status, body: await x.json().catch(() => null) })).catch(e => ({ status: 0, body: null, error: String(e) }))
    out[`context_${day}`] = { status: r.status, rows: r.body ? [...(r.body.games?.regular ?? []), ...(r.body.games?.postseason ?? [])].length : null }
    // the cards the page itself drew that day: the Dossier of a game opens from its card
    const list = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
    await list.goto(`${SITE}/?date=${day}`, { waitUntil: 'domcontentloaded' })
    await list.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
    await list.waitForTimeout(6000)
    const drawn = await list.evaluate(() => [...document.querySelectorAll('[data-inspect-btn]')].map(b => b.getAttribute('data-inspect-btn'))).catch(() => null)
    await list.close()
    out[`cards_${day}`] = drawn === null ? null : { all: drawn.length, CFB: drawn.filter(i => i.startsWith('CFB_')).length, CBB: drawn.filter(i => i.startsWith('CBB_')).length }
    contexts.push({ day, rows: r.body ? [...(r.body.games?.regular ?? []), ...(r.body.games?.postseason ?? [])] : [], drawn })
  }
  const { picks, seen } = pickGames(contexts)
  out.seen = seen
  out.coverage = `opened ${picks.length} of ${Object.values(seen).reduce((n, s) => n + s.rows, 0)} college rows on the relay's slate for ${days.join(' and ')} (the first pickable row of each sport only; pickable = askable AND a card on the page: ${WANTED.map(s => `${s} ${seen[s].pickable} pickable, ${seen[s].drawn} drawn, ${seen[s].askable} askable of ${seen[s].rows} rows`).join('; ')}). NOT checked: every other college game, live or finished games, other browsers.`
  out.siteVersion = (await fetch(`${SITE}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  const games = []
  for (const pick of picks) {
    const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const requests = []
    page.on('response', async r => { const u = new URL(r.url()); if (/^\/espn-(summary|standings)\//.test(u.pathname)) requests.push({ path: u.pathname + u.search, status: r.status(), bytes: (await r.body().catch(() => Buffer.alloc(0))).length }) })
    await page.goto(`${SITE}/?date=${pick.day}&game=${pick.id}`, { waitUntil: 'domcontentloaded' })
    const drawerOpen = await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 30000 }).then(() => true).catch(() => false)
    // the block, or a note that is not "reading it now" / "not read yet"
    await page.waitForFunction(() => {
      const d = document.getElementById('inspector-drawer')
      if (!d) return false
      if (d.querySelector('[data-testid="dossier-recent-games"]')) return true
      const n = d.querySelector('[data-testid="dossier-recent-games-cannot"]')
      return !!n && !/reading it now|not read yet/.test(n.textContent ?? '')
    }, null, { timeout: 45000 }).catch(() => {})
    await page.waitForTimeout(1500)
    const read = await page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const table = id => { const b = q(id); return b ? { rows: [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)), source: b.querySelector('.dossier__source')?.textContent ?? '' } : null }
      const recent = table('dossier-recent-games')
      return {
        recent: recent ? recent.rows : null, recentSource: recent ? recent.source : null, recentNote: q('dossier-recent-games-cannot')?.textContent ?? '',
        h2hBlock: q('dossier-h2h') !== null, h2hNote: q('dossier-h2h-cannot')?.textContent ?? '',
        standings: table('dossier-college-standings')?.rows.length ?? null, standingsNote: q('dossier-college-standings-cannot')?.textContent ?? '',
        points: table('dossier-college-points')?.rows.length ?? null, pointsNote: q('dossier-college-points-cannot')?.textContent ?? '',
        ratings: table('dossier-cbb-ratings')?.rows.length ?? null, ratingsNote: q('dossier-cbb-ratings-cannot')?.textContent ?? '',
        title: document.querySelector('#inspector-drawer h2')?.textContent ?? null }
    }).catch(e => ({ error: String(e) }))
    const klass = classifyRecent({ rows: read.recent ?? null, note: read.recentNote ?? '' })
    games.push({ ...pick, drawerOpen, klass, read, requests, errors })
    await page.close()
  }
  await browser.close()
  out.games = games
  out.verdict = verdictOf(games.map(g => ({ sport: g.sport, drawerOpen: g.drawerOpen, klass: g.klass })))
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/tonight-college-dossier-probe-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage, games: games.map(g => ({ sport: g.sport, id: g.id, drawerOpen: g.drawerOpen, klass: g.klass, note: g.read.recentNote, requests: g.requests, errors: g.errors })) }, null, 1))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
