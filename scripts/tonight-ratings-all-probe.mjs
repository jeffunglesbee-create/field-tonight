// field-tonight: the DEPLOYED page's "Ratings, every field" Dossier block (college football's six vendor files, college basketball's /ratings/adjusted row) against the relay's OWN board, read in a real
// Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Written 2026-12-12 for the consumer of the owner's order "every field in /ratings/adjusted and the CFBD ratings files. we want it
// all." (field-relay-nba 3f8c90476 forwards the rows; `src/VendorTree.fs`, `Splits.cfbRatingsFor` / `cbbRatingsFor`, `DossierView.ratingsBlock` draw them). The suite and the render check hold the logic against
// SYNTHETIC rows; nothing had read the relay's REAL rows through the deployed page.
//
// What is read, against an oracle the page's own code is not part of: for each game the page drew a card for, the block `dossier-cfb-ratings-all` / `dossier-cbb-ratings-all` against the raw board
// (`GET /v2/games?sport=<cfb|cbb>&date=<day>`, read by this script immediately BEFORE and AFTER the page: either read may match, so a ratings refresh between them is not a defect). The oracle walks each vendor
// row to its leaves itself and prints a number by its own rule (at most three decimals, trailing zeros dropped, never `-0`), written here from the CC-CMD, not imported from the page. A decode refusal of a
// LIVE body shows up here as a game whose block is missing while the board has rows: the page's decoder is the deployed one, so this is the "does Cfb.decode / Cbb.decode accept the live body" check as well.
//
// The record carries SHAPES ONLY: per game the sport, the counts, the verdict and the first paths that differed. No vendor value is written to the committed manifest (the vendor's Terms §5: no mirror of its data).
//
// Verdicts per game: ROWS-MATCH (every path the oracle derives is on the page once, in the vendor's order of files, each cell equal to the oracle's, each count heading equal to the number of paths, the credit
// line the relay's), SILENT-OK (the relay gave no rows for this game and the page drew no block), ROWS-WRONG (anything else), UNCHECKED (no oracle read could be read). A run is PASS only when every opened
// game is ROWS-MATCH or SILENT-OK AND both sports had at least one ROWS-MATCH; a sport with no pickable game is NAMED (printed, never counted as a pass), and any wrong game is FAIL. Exit 0 only for PASS.
//
// Usage: node scripts/tonight-ratings-all-probe.mjs --self-test
//        node scripts/tonight-ratings-all-probe.mjs        (the browser half; runner only; PROBE_LOOKBACK=<days>)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { daysWindow } from './tonight-cfb-dossier-probe.mjs'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
export const SPORTS = {
  CFB: { sport: 'cfb', side: 'cfbd', files: ['elo', 'srs', 'sp', 'fpi', 'core', 'wepa'], testId: 'dossier-cfb-ratings-all', credit: 'Data provided by CollegeFootballData.com.' },
  CBB: { sport: 'cbb', side: 'cbbd', files: ['adjusted'], testId: 'dossier-cbb-ratings-all', credit: 'Data provided by CollegeBasketballData.com.' },
}
export const TITLE = 'Ratings, every field'
export const NOT_SENT = 'not sent'
export const NO_TEAM = "not in the vendor's ratings"
export const NO_ROW = 'no row in this file'
export const NOT_IN_ROW = 'not in this row'

/** A number as the page prints it: at most three decimals, trailing zeros dropped, never `-0`. The oracle's own rule. Pure. */
export const printNumber = n => String(Number(n.toFixed(3)))   // String(-0) is '0' in JavaScript, so a value that rounds to a negative zero prints as 0 with no clause of its own

/** One vendor row walked to its leaves: [[path 'a.b.c', printed]] in the order sent. null is a leaf (NOT_SENT); an array is not a leaf the relay sends (null here, the walk names it). Pure. */
export const leavesOf = (row, prefix = '') => {
  if (row === null || row === undefined) return prefix === '' ? [] : [[prefix, NOT_SENT]]
  if (typeof row === 'number') return [[prefix, printNumber(row)]]
  if (typeof row === 'string') return [[prefix, row]]
  if (typeof row === 'boolean') return [[prefix, String(row)]]
  if (Array.isArray(row)) throw new Error(`an array at ${prefix || '(root)'}: the relay never sends one`)
  return Object.entries(row).flatMap(([k, v]) => leavesOf(v, prefix === '' ? k : `${prefix}.${k}`))
}

/** One side's file row, or null: CFB reads `<side>.ratings.<file>`, CBB reads `<side>.adjusted`. `side` is the board's side object. Pure. */
const fileRow = (cfg, side, file) => cfg.sport === 'cfb' ? (side?.[cfg.side]?.ratings?.[file] ?? null) : (side?.[cfg.side]?.adjusted ?? null)

/** What one read of the board says the page must show for the game with this ESPN event id. `read`: { status, body }.
 *  { kind: 'rows', files: [{ file, paths: Map(path -> [home, away]) }], credit } | { kind: 'none' } (the relay attached none, or both sides have no vendor team) | { kind: 'unlisted' } | { kind: 'unreadable' }. Pure. */
export const expectFrom = (cfg, read, eventId) => {
  const b = read?.body
  if (!b || !Array.isArray(b.games)) return { kind: 'unreadable' }
  const g = b.games.find(x => String(x.espnEventId) === String(eventId))
  if (!g) return { kind: 'unlisted' }
  const block = b[cfg.side]
  if (!block || block.ok !== true) return { kind: 'none' }
  const homeTeam = g.home?.[cfg.side] ?? null, awayTeam = g.away?.[cfg.side] ?? null
  if (homeTeam === null && awayTeam === null) return { kind: 'none' }
  const cellsFor = (team, row, own) => {
    if (team === null) return () => NO_TEAM
    if (row === null) return () => NO_ROW
    return p => own.has(p) ? own.get(p) : NOT_IN_ROW
  }
  const files = cfg.files.map(file => {
    const h = fileRow(cfg, g.home, file), a = fileRow(cfg, g.away, file)
    const hl = new Map(leavesOf(h)), al = new Map(leavesOf(a))
    const order = [...hl.keys(), ...[...al.keys()].filter(p => !hl.has(p))]
    const home = cellsFor(homeTeam, h, hl), away = cellsFor(awayTeam, a, al)
    return { file, paths: new Map(order.map(p => [p, [home(p), away(p)]])) }
  })
  return { kind: 'rows', files, credit: block.credit }
}

const pathsOfFile = f => [...f.paths.keys()]

/** One page block against one expectation. `page`: { block (false when none), title, source, files: [{ id, count, rows: [{ path, cells: [home, away] }] }] }. Pure.
 *  Returns { verdict, files, paths (the oracle's count), matched, diff: [first paths that differ] }. */
export const compare = (cfg, page, e) => {
  const none = { files: 0, paths: 0, matched: 0, diff: [] }
  if (e.kind !== 'rows') return page.block ? { verdict: 'ROWS-WRONG', ...none, diff: ['(a block where the relay gave no rows)'] } : { verdict: 'SILENT-OK', ...none }
  const total = e.files.reduce((n, f) => n + f.paths.size, 0)
  if (!page.block) return { verdict: 'ROWS-WRONG', files: 0, paths: total, matched: 0, diff: ['(no block, though the relay gave rows)'] }
  const diff = []
  let matched = 0
  if (page.title !== TITLE) diff.push('(title)')
  if (page.source !== 'Source: ' + e.credit) diff.push('(source line)')
  const want = cfg.files.map(f => `${cfg.testId}-${f}`)
  if (JSON.stringify(page.files.map(f => f.id)) !== JSON.stringify(want)) diff.push('(files and their order)')
  e.files.forEach((ef, i) => {
    const pf = page.files[i]
    if (!pf) return
    const wantCount = ef.paths.size === 0 ? 'no row for either side' : `${ef.paths.size} values`
    if (pf.count !== wantCount) diff.push(`${ef.file} (count heading)`)
    const seen = new Map()
    for (const r of pf.rows) seen.set(r.path, (seen.get(r.path) ?? []).concat([r.cells]))
    const wantPaths = pathsOfFile(ef).map(p => `${ef.file}.${p}`)
    for (const p of seen.keys()) if (!wantPaths.includes(p)) diff.push(`${p} (on the page, not in the relay's row)`)
    for (const [p, cells] of ef.paths) {
      const full = `${ef.file}.${p}`
      const got = seen.get(full)
      if (!got) { diff.push(`${full} (missing on the page)`); continue }
      if (got.length !== 1) { diff.push(`${full} (drawn ${got.length} times)`); continue }
      if (got[0][0] === cells[0] && got[0][1] === cells[1]) matched++
      else diff.push(`${full} (a cell differs)`)
    }
  })
  return { verdict: diff.length === 0 ? 'ROWS-MATCH' : 'ROWS-WRONG', files: page.files.length, paths: total, matched, diff: diff.slice(0, 8) }
}

/** The game's verdict from the oracle reads (before and after): any one that matches is enough. Pure. */
export const classify = (cfg, page, expects) => {
  const usable = expects.filter(e => e.kind !== 'unreadable')
  if (usable.length === 0) return { verdict: 'UNCHECKED', files: 0, paths: 0, matched: 0, diff: [] }
  const results = usable.map(e => compare(cfg, page, e))
  return results.find(r => r.verdict === 'ROWS-MATCH' || r.verdict === 'SILENT-OK') ?? results[results.length - 1]
}

/** Which games to open, from `contexts`: [{ day, rows (that sport's rows of the day), drawn (ids of the cards drawn, or null), board (the board read for the day, or null) }]. Up to `max` per sport:
 *  first a game the vendor's rows exist for on BOTH sides, then one with a side the vendor has no team for, then another. Pure. */
export const pickGames = (cfg, contexts, max = 3) => {
  const picks = []
  const seen = { rows: 0, drawn: 0 }
  const sideTeams = (g, board) => { const e = board?.body?.games?.find(x => String(x.espnEventId) === String(g.espn_event_id)); return e ? [e.home?.[cfg.side] ?? null, e.away?.[cfg.side] ?? null] : null }
  const drawnRows = ctx => { const on = new Set(ctx.drawn ?? []); return (ctx.rows ?? []).filter(g => g.id && on.has(g.id)) }
  for (const ctx of contexts) { seen.rows += (ctx.rows ?? []).filter(g => g.id).length; seen.drawn += drawnRows(ctx).length }
  const first = pred => { for (const ctx of contexts) { const g = drawnRows(ctx).find(x => !picks.some(p => p.id === x.id) && pred(sideTeams(x, ctx.board), ctx)); if (g) return { g, day: ctx.day } } return null }
  const add = (f, why) => { if (f && picks.length < max) picks.push({ day: f.day, id: f.g.id, home: f.g.home, away: f.g.away, why, eventId: f.g.espn_event_id ?? null }) }
  add(first(t => t !== null && t[0] !== null && t[1] !== null), 'both-sides')
  add(first(t => t !== null && (t[0] === null) !== (t[1] === null)), 'one-side-no-team')
  while (picks.length < max) { const f = first(() => true); if (!f) break; add(f, 'other') }
  return { picks, seen }
}

/** The run's verdict. `games`: [{ sport, drawerOpen, verdict }]; `sports`: the sports looked for. FAIL outranks NAMED outranks PASS. Pure. */
export const verdictOf = (games, sports = Object.keys(SPORTS)) => {
  if (games.length === 0) return 'NO-GAME'
  if (games.some(g => !g.drawerOpen || g.verdict === 'ROWS-WRONG')) return 'FAIL'
  if (games.some(g => g.verdict === 'UNCHECKED')) return 'NAMED'
  return sports.every(s => games.some(g => g.sport === s && g.verdict === 'ROWS-MATCH')) ? 'PASS' : 'NAMED'
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const CFB = SPORTS.CFB, CBB = SPORTS.CBB
  eq('printNumber: whole numbers, three decimals, zeros dropped, never -0', [14, 0.421, 0.123456, -0.016544, -0.0004, 1789, 2.5, 3.0001].map(printNumber), ['14', '0.421', '0.123', '-0.017', '0', '1789', '2.5', '3'])
  eq('leavesOf: nested objects to dotted paths in the order sent; null is a leaf; a boolean and a string are leaves', leavesOf({ a: 1, b: { c: null, d: { e: 'x', f: true } }, g: -0.5 }), [['a', '1'], ['b.c', NOT_SENT], ['b.d.e', 'x'], ['b.d.f', 'true'], ['g', '-0.5']])
  eq('leavesOf: an empty object contributes nothing, a null row nothing', [leavesOf({}), leavesOf(null)], [[], []])
  { let threw = false; try { leavesOf({ a: [1] }) } catch { threw = true } eq('leavesOf: an array is named, not walked', threw, true) }
  const rowH = { elo: 1830.4, sp: { rating: 18.44, defense: { havoc: { db: -0.884 } } } }
  const rowA = { elo: 1650, sp: { rating: null, ratingAway: 2 } }
  const side = (team, row) => ({ cfbd: team ? { ratings: { elo: row?.elo === undefined ? null : { elo: row.elo }, srs: null, sp: row?.sp ?? null, fpi: null, core: null, wepa: null } } : null })
  const board = games => ({ status: 200, body: { cfbd: { ok: true, credit: CFB.credit }, games } })
  const game = (id, home, away) => ({ espnEventId: id, home: home, away: away })
  const read = board([game('1', side(true, rowH), side(true, rowA)), game('2', { cfbd: null }, side(true, rowA)), game('3', { cfbd: null }, { cfbd: null })])
  const e1 = expectFrom(CFB, read, '1')
  eq('expectFrom: files in the vendor order, each with its paths (home first, then away-only), cells printed and absences worded', e1.files.map(f => [f.file, [...f.paths]]), [
    ['elo', [['elo', ['1830.4', '1650']]]], ['srs', []],
    ['sp', [['rating', ['18.44', NOT_SENT]], ['defense.havoc.db', ['-0.884', NOT_IN_ROW]], ['ratingAway', [NOT_IN_ROW, '2']]]],
    ['fpi', []], ['core', []], ['wepa', []]])
  eq('expectFrom: a side with no vendor team says so on every row', [...expectFrom(CFB, read, '2').files[0].paths.values()][0], [NO_TEAM, '1650'])
  eq('expectFrom: a side with a team but no row in the file says so', [...expectFrom(CFB, board([game('1', side(true, { elo: 1 }), side(true, null))]), '1').files[0].paths.values()][0], ['1', NO_ROW])
  eq('expectFrom: both sides with no vendor team is none', expectFrom(CFB, read, '3'), { kind: 'none' })
  eq('expectFrom: an event the board does not list', expectFrom(CFB, read, '9'), { kind: 'unlisted' })
  eq('expectFrom: a board that could not be read', expectFrom(CFB, { status: 0, body: null }, '1'), { kind: 'unreadable' })
  eq('expectFrom: the relay attached none', expectFrom(CFB, { status: 200, body: { cfbd: { ok: false, why: 'building' }, games: [game('1', side(true, rowH), side(true, rowA))] } }, '1'), { kind: 'none' })
  const cbbBoard = { status: 200, body: { cbbd: { ok: true, credit: CBB.credit }, games: [{ espnEventId: '7', home: { cbbd: { adjusted: { offensiveRating: 118.2, rankings: { net: 4 } } } }, away: { cbbd: { adjusted: null } } }] } }
  eq('expectFrom: basketball reads <side>.cbbd.adjusted as the one file', expectFrom(CBB, cbbBoard, '7').files.map(f => [f.file, [...f.paths]]), [['adjusted', [['offensiveRating', ['118.2', NO_ROW]], ['rankings.net', ['4', NO_ROW]]]]])
  // a page that draws exactly what the oracle says
  const pageOf = (e, cfg = CFB, over = {}) => ({ block: true, title: TITLE, source: 'Source: ' + e.credit,
    files: e.files.map(f => ({ id: `${cfg.testId}-${f.file}`, count: f.paths.size === 0 ? 'no row for either side' : `${f.paths.size} values`, rows: [...f.paths].map(([p, cells]) => ({ path: `${f.file}.${p}`, cells })) })), ...over })
  eq('compare: a page equal to the oracle is ROWS-MATCH, 5 of 5 paths', (r => [r.verdict, r.paths, r.matched, r.diff])(compare(CFB, pageOf(e1), e1)), ['ROWS-MATCH', 4, 4, []])
  const withRows = (page, fn) => ({ ...page, files: page.files.map(fn) })
  const tweak = (page, fn) => withRows(page, f => f.id.endsWith('-sp') ? { ...f, rows: fn(f.rows) } : f)
  eq('compare: a cell that differs is ROWS-WRONG and names the path (not the value)', (r => [r.verdict, r.diff])(compare(CFB, tweak(pageOf(e1), rs => rs.map((r, i) => i === 0 ? { ...r, cells: ['18.45', NOT_SENT] } : r)), e1)), ['ROWS-WRONG', ['sp.rating (a cell differs)']])
  eq('compare: home and away swapped is ROWS-WRONG', compare(CFB, tweak(pageOf(e1), rs => rs.map(r => ({ ...r, cells: [r.cells[1], r.cells[0]] }))), e1).verdict, 'ROWS-WRONG')
  eq('compare: a leaf missing from the page is ROWS-WRONG', compare(CFB, tweak(pageOf(e1), rs => rs.slice(1)), e1).diff, ['sp.rating (missing on the page)'])
  eq('compare: a leaf the relay does not have is ROWS-WRONG', compare(CFB, tweak(pageOf(e1), rs => [...rs, { path: 'sp.invented', cells: ['1', '2'] }]), e1).diff, ["sp.invented (on the page, not in the relay's row)"])
  eq('compare: a leaf drawn twice is ROWS-WRONG', compare(CFB, tweak(pageOf(e1), rs => [...rs, rs[0]]), e1).diff, ['sp.rating (drawn 2 times)'])
  eq('compare: a wrong count heading is ROWS-WRONG', compare(CFB, withRows(pageOf(e1), f => f.id.endsWith('-sp') ? { ...f, count: '4 values' } : f), e1).diff, ['sp (count heading)'])
  eq('compare: a file under another test id, its rows unchanged, is ROWS-WRONG', compare(CFB, withRows(pageOf(e1), f => ({ ...f, id: f.id + 'x' })), e1).diff, ['(files and their order)'])
  eq('compare: files in another order are ROWS-WRONG', compare(CFB, { ...pageOf(e1), files: [...pageOf(e1).files].reverse() }, e1).verdict, 'ROWS-WRONG')
  eq('compare: another credit line is ROWS-WRONG', compare(CFB, pageOf(e1, CFB, { source: 'Source: ESPN' }), e1).diff, ['(source line)'])
  eq('compare: another title is ROWS-WRONG', compare(CFB, pageOf(e1, CFB, { title: 'Ratings' }), e1).diff, ['(title)'])
  eq('compare: no block though the relay gave rows is ROWS-WRONG (a live body the page refused looks like this)', compare(CFB, { block: false }, e1).verdict, 'ROWS-WRONG')
  eq('compare: a block where the relay gave no rows is ROWS-WRONG', compare(CFB, pageOf(e1), { kind: 'none' }).verdict, 'ROWS-WRONG')
  eq('compare: no block where the relay gave no rows is SILENT-OK', compare(CFB, { block: false }, { kind: 'none' }).verdict, 'SILENT-OK')
  eq('compare: all six files are read, the empty ones included', compare(CFB, pageOf(e1), e1).files, 6)
  eq('classify: either read is enough (a refresh between the reads)', classify(CFB, pageOf(e1), [{ kind: 'rows', files: [{ file: 'elo', paths: new Map([['elo', ['1', '2']]]) }], credit: CFB.credit }, e1]).verdict, 'ROWS-MATCH')
  const stale = { kind: 'rows', files: [{ file: 'elo', paths: new Map([['elo', ['1', '2']]]) }], credit: CFB.credit }
  eq('classify: either read is enough in either order', classify(CFB, pageOf(e1), [e1, stale]).verdict, 'ROWS-MATCH')
  eq('classify: two reads that both differ are ROWS-WRONG', classify(CFB, pageOf(e1), [stale, stale]).verdict, 'ROWS-WRONG')
  eq('classify: no oracle read is UNCHECKED, never a match', classify(CFB, pageOf(e1), [{ kind: 'unreadable' }]).verdict, 'UNCHECKED')
  const e7 = expectFrom(CBB, cbbBoard, '7')
  eq('compare: basketball, one file, matches', compare(CBB, pageOf(e7, CBB), e7).verdict, 'ROWS-MATCH')
  const ctx = (day, ids, board) => ({ day, rows: ids.map(([id, ev]) => ({ id, espn_event_id: ev, home: 'h' + id, away: 'a' + id })), drawn: ids.map(([id]) => id), board })
  const picked = pickGames(CFB, [ctx('d1', [['x', '1'], ['y', '2'], ['z', '3'], ['w', '4']], read)], 3)
  eq('pickGames: a both-sides game first, then a one-side-no-team game, then another', picked.picks.map(p => [p.why, p.id]), [['both-sides', 'x'], ['one-side-no-team', 'y'], ['other', 'z']])
  eq('pickGames: a one-side game listed first does not take the both-sides place', pickGames(CFB, [ctx('d1', [['y', '2'], ['x', '1']], read)], 2).picks.map(p => [p.why, p.id]), [['both-sides', 'x'], ['one-side-no-team', 'y']])
  eq('pickGames: a row with no card is not pickable', pickGames(CFB, [{ ...ctx('d1', [['x', '1']], read), drawn: [] }]).picks, [])
  eq('pickGames: coverage counts', picked.seen, { rows: 4, drawn: 4 })
  const g = (sport, over = {}) => ({ sport, drawerOpen: true, verdict: 'ROWS-MATCH', ...over })
  eq('verdictOf: both sports matched is PASS', verdictOf([g('CFB'), g('CBB')]), 'PASS')
  eq('verdictOf: a sport with no matched game is NAMED, never PASS', verdictOf([g('CFB')]), 'NAMED')
  eq('verdictOf: a silent game beside a match is still PASS', verdictOf([g('CFB'), g('CFB', { verdict: 'SILENT-OK' }), g('CBB')]), 'PASS')
  eq('verdictOf: a sport with only silent games is NAMED', verdictOf([g('CFB'), g('CBB', { verdict: 'SILENT-OK' })]), 'NAMED')
  eq('verdictOf: a wrong game is FAIL', verdictOf([g('CFB'), g('CBB', { verdict: 'ROWS-WRONG' })]), 'FAIL')
  eq('verdictOf: a drawer that did not open is FAIL', verdictOf([g('CFB', { drawerOpen: false }), g('CBB')]), 'FAIL')
  eq('verdictOf: an unchecked game beside matched ones is NAMED', verdictOf([g('CFB'), g('CFB', { verdict: 'UNCHECKED' }), g('CBB')]), 'NAMED')
  eq('verdictOf: no game is NO-GAME', verdictOf([]), 'NO-GAME')
  // Rule 90: wrong expectations must be refused, or this self-test cannot fail.
  const n0 = bad.length
  eq('MUST-FAIL (a cell that differs accepted)', compare(CFB, tweak(pageOf(e1), rs => rs.map((r, i) => i === 0 ? { ...r, cells: ['18.45', NOT_SENT] } : r)), e1).verdict, 'ROWS-MATCH')
  eq('MUST-FAIL (no block accepted though the relay gave rows)', compare(CFB, { block: false }, e1).verdict, 'SILENT-OK')
  eq('MUST-FAIL (an unreadable oracle accepted as a match)', classify(CFB, pageOf(e1), [{ kind: 'unreadable' }]).verdict, 'ROWS-MATCH')
  eq('MUST-FAIL (one sport matched counted as a PASS)', verdictOf([g('CFB')]), 'PASS')
  if (bad.length === n0 + 4) { for (let i = 0; i < 4; i++) bad.pop() } else bad.push('a deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-ratings-all-probe self-test: ok (the deliberately wrong expectations were refused)')
}

// ── the browser half (not run by --self-test) ────────────────────────────────────────────────────────────
export const probe = async (opts = {}) => {
  const { chromium } = await import('playwright')
  const site = opts.site ?? SITE
  const relay = opts.relay ?? RELAY
  const lookback = opts.lookback ?? Number(process.env.PROBE_LOOKBACK || 10)
  const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
  const today = opts.today ?? et(new Date())
  const days = daysWindow(today, lookback)
  const out = { probedAt: new Date().toISOString(), today, days, lookback }
  const getJson = async path => fetch(relay + path, { signal: AbortSignal.timeout(40000) }).then(async x => ({ status: x.status, body: await x.json().catch(() => null) })).catch(() => ({ status: 0, body: null }))
  const boardPath = (cfg, day) => `/v2/games?sport=${cfg.sport}&date=${day}`
  // The relay answers a season's first board without values (`building`) while it builds the join in the background: ask again, a few seconds apart.
  const settledBoard = async (cfg, day) => {
    let r = await getJson(boardPath(cfg, day))
    for (let i = 0; i < 4 && r.body?.[cfg.side]?.ok === false && r.body[cfg.side].why === 'building'; i++) { await new Promise(s => setTimeout(s, 6000)); r = await getJson(boardPath(cfg, day)) }
    return r
  }
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const contexts = { CFB: [], CBB: [] }
  const enough = () => Object.entries(SPORTS).every(([k, cfg]) => pickGames(cfg, contexts[k], 3).picks.length >= 3)
  out.perDay = {}
  for (const day of days) {
    if (enough()) break
    const r = await getJson(`/context/date/${day}?include=cbb`)
    const rows = r.body ? [...(r.body.games?.regular ?? []), ...(r.body.games?.postseason ?? [])] : []
    const list = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
    await list.goto(`${site}/?date=${day}`, { waitUntil: 'domcontentloaded' })
    await list.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
    await list.waitForTimeout(6000)
    const drawn = await list.evaluate(() => [...document.querySelectorAll('[data-inspect-btn]')].map(b => b.getAttribute('data-inspect-btn'))).catch(() => null)
    await list.close()
    out.perDay[day] = { contextStatus: r.status, rows: rows.length }
    for (const [k, cfg] of Object.entries(SPORTS)) {
      const mine = rows.filter(x => x.sport === k)
      out.perDay[day][k] = mine.length
      contexts[k].push({ day, rows: mine, drawn, board: mine.length > 0 ? await settledBoard(cfg, day) : null })
    }
  }
  const picked = Object.fromEntries(Object.entries(SPORTS).map(([k, cfg]) => [k, pickGames(cfg, contexts[k], 3)]))
  out.siteVersion = (await fetch(`${site}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  const games = []
  for (const [k, cfg] of Object.entries(SPORTS)) {
    for (const pick of picked[k].picks) {
      const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
      const errors = []; page.on('pageerror', e => errors.push(String(e)))
      const before = await getJson(boardPath(cfg, pick.day))
      await page.goto(`${site}/?date=${pick.day}&game=${pick.id}`, { waitUntil: 'domcontentloaded' })
      const drawerShown = t => page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: t }).then(() => true).catch(() => false)
      let drawerOpen = await drawerShown(15000)
      if (!drawerOpen) {
        await page.goto(`${site}/?date=${pick.day}`, { waitUntil: 'domcontentloaded' })
        await page.waitForSelector('[data-inspect-btn]', { timeout: 30000 }).catch(() => {})
        await page.waitForTimeout(2000)
        await page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`)?.click(), pick.id).catch(() => {})
        drawerOpen = await drawerShown(30000)
      }
      await page.waitForSelector(`#inspector-drawer [data-testid="${cfg.testId}"]`, { timeout: 20000 }).catch(() => {})
      await page.waitForTimeout(1500)
      const read = await page.evaluate(testId => {
        const b = document.querySelector(`#inspector-drawer [data-testid="${testId}"]`)
        if (!b) return { block: false }
        return { block: true, title: b.querySelector('h3')?.textContent ?? '', source: b.querySelector('.dossier__source')?.textContent ?? '',
          files: [...b.querySelectorAll('details')].map(d => ({ id: d.getAttribute('data-testid'), count: d.querySelector('.dossier__count')?.textContent ?? '',
            rows: [...d.querySelectorAll('tr[data-path]')].map(tr => ({ path: tr.getAttribute('data-path'), cells: [...tr.querySelectorAll('td')].map(c => c.textContent) })) })) }
      }, cfg.testId).catch(e => ({ block: false, error: String(e) }))
      const after = await getJson(boardPath(cfg, pick.day))
      await page.close()
      const r = classify(cfg, read, [expectFrom(cfg, before, pick.eventId), expectFrom(cfg, after, pick.eventId)])
      games.push({ sport: k, why: pick.why, day: pick.day, game: `${pick.home} v ${pick.away}`, drawerOpen, verdict: r.verdict, files: r.files, pathsChecked: r.paths, pathsMatched: r.matched, diffPaths: r.diff,
        blockShown: read.block === true, creditShown: read.block === true && read.source === 'Source: ' + cfg.credit, oracleStatus: { before: before.status, after: after.status }, errors })
    }
  }
  await browser.close()
  const per = k => games.filter(x => x.sport === k)
  out.coverage = Object.keys(SPORTS).map(k => `${k}: opened ${per(k).length} of ${picked[k].seen.rows} rows on the relay's slate over ${days.length} days (${picked[k].seen.drawn} had a card; pickable only then)`).join('; ')
    + `. Read per game: every path of the vendor's rows (CFB: elo, srs, sp, fpi, core, wepa; CBB: adjusted) against the page's block, cell by cell, with the count headings and the credit line. NOT checked: every other game, other days, other browsers, phone widths, the Stats card (compact rows only), values of any other field.`
  out.adjustedShown = per('CBB').some(x => x.verdict === 'ROWS-MATCH'); out.ratingsShown = per('CFB').some(x => x.verdict === 'ROWS-MATCH'); out.creditShown = games.some(x => x.verdict === 'ROWS-MATCH' && x.creditShown)
  out.games = games
  out.verdict = verdictOf(games.map(x => ({ sport: x.sport, drawerOpen: x.drawerOpen, verdict: x.verdict })))
  if (opts.write !== false) { mkdirSync('outbox', { recursive: true }); writeFileSync('outbox/tonight-ratings-all-probe-latest.json', JSON.stringify(out, null, 1) + '\n') }
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage, adjustedShown: out.adjustedShown, ratingsShown: out.ratingsShown, creditShown: out.creditShown, games: games.map(x => ({ sport: x.sport, why: x.why, day: x.day, verdict: x.verdict, files: x.files, pathsChecked: x.pathsChecked, pathsMatched: x.pathsMatched, diffPaths: x.diffPaths })) }, null, 1))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
