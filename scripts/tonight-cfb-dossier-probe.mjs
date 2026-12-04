// field-tonight: the DEPLOYED page's college football ratings (Elo, SP+, FPI), read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Written 2026-12-04 for the
// consumer of item 4 of field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md (`src/Cfb.fs`, `Splits.cfbValuesFor`, the Dossier block `dossier-cfb-ratings`). Its suite rows hold the logic against
// SYNTHETIC boards; nothing had read the relay's REAL cfb board through the page.
//
// ONE thing is read, against an oracle the page's own code is not part of: for each CFB game the page drew a card for, the Dossier's ratings block (`dossier-cfb-ratings`) against the relay's OWN board
// (`GET /v2/games?sport=cfb&date=<day>`, the raw JSON, read by this script immediately BEFORE and AFTER the page: the cells must equal either, so a ratings refresh between the reads is not a defect).
// The oracle prints each number by its own rule (a whole-number Elo, a signed one-decimal SP+ rating and FPI, `#<rank>`), written here from the contract, not imported from the page.
//
// THE STATS TAB, added 2026-12-04 (the Dossier half had read PASS on the deployed page, run 47419780187; the Stats card's rows were the named gap): for the SAME games, the card on `?date=<day>&lens=pickem`
// (`#panel-stats .st-card`, found by both team names) is read against the SAME board reads. It must hold the four ratings rows in the card's order (ELO, SP+ RATING, SP+ RANK, FPI), each value the visitor first
// (`<away>: x | <home>: y`: college games are away-at-home), each row's publisher tag `CollegeFootballData.com` and the relay's credit line as the tag's title; or, when the relay gave no values, a note that
// carries the relay's own reason. The Stats card's other rows (standings, points) are not read here.
//
// Verdicts, never mixed: PASS (at least one CFB game was opened and in EVERY opened game the Dossier's block AND the Stats card drew the four rows, each cell equal to what the relay's board says, with the vendor's
// credit line as the source), NAMED (nothing wrong, but a block or card named a reason the relay's own board also gives, the relay's board could not be read to compare, or two cards matched the names: printed and
// read by a person, never counted as a pass), NO-GAME (no CFB game with a card in the window), FAIL (a Dossier did not open, a block or card drew neither rows nor a reason, a cell differs from the board, the credit
// line is not the relay's, the page named a reason the board does not give, or a game with a card on the scoreboard has no Stats card). Exit status 0 only for PASS.
//
// Which games (Rule 91, and the Serie A probe's lesson): a Dossier opens from a card, so only a row the page DREW A CARD FOR is pickable. The window is tomorrow, today, then back day by day (PROBE_LOOKBACK,
// default 10). Up to three games are opened: the first with a side the vendor has no team for (an FCS side: the "not in the vendor's ratings" path), the first with both sides in the vendor's table, and a third.
//
// Usage: node scripts/tonight-cfb-dossier-probe.mjs --self-test
//        node scripts/tonight-cfb-dossier-probe.mjs        (the browser half; runner only; PROBE_LOOKBACK=<days>)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
export const SPORT = 'CFB'
export const LABELS = ['Elo', 'SP+ rating', 'SP+ rank', 'FPI']
export const NO_TEAM = "not in the vendor's ratings"
export const NOT_SENT = 'not sent'
// The Stats card's own wording (the page's markup, read from the deployed card by the gate, scripts/render-check.mjs): the four labels as the card prints them, and the publisher tag.
export const STATS_LABELS = ['ELO', 'SP+ RATING', 'SP+ RANK', 'FPI']
export const STATS_TAG = 'CollegeFootballData.com'

/** The days to look at: tomorrow, today, then back one day at a time. `today`: an ISO day. Pure. */
export const daysWindow = (today, lookback) => {
  const shift = (iso, n) => { const d = new Date(iso + 'T12:00:00Z'); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10) }
  return [shift(today, 1), today, ...Array.from({ length: lookback }, (_, i) => shift(today, -(i + 1)))]
}

// How the page prints the vendor's numbers, from the relay's contract (CONTRACTS.md, "GET /v2/games?sport=cfb"): the oracle's OWN rule, not the page's code.
const whole = n => n.toFixed(0)
const signed = n => (n >= 0 ? '+' : '') + n.toFixed(1)
const isNum = v => typeof v === 'number' && Number.isFinite(v)
const sideCells = (side) => side === null || side === undefined
  ? [NO_TEAM, NO_TEAM, NO_TEAM, NO_TEAM]
  : [isNum(side.elo) ? whole(side.elo) : NOT_SENT, isNum(side.spRating) ? signed(side.spRating) : NOT_SENT, isNum(side.spRank) ? '#' + side.spRank : NOT_SENT, isNum(side.fpi) ? signed(side.fpi) : NOT_SENT]

/** What one read of the relay's board says the page must show for the game with this ESPN event id. `read`: { status, body } (body: the parsed board, or null).
 *  { kind: 'rows', cells: [[label, home, away] x4], credit } | { kind: 'none', why } (the relay attached none) | { kind: 'unlisted' } | { kind: 'unreadable' }. Pure. */
export const expectFrom = (read, eventId) => {
  const b = read?.body
  if (!b || !Array.isArray(b.games)) return { kind: 'unreadable' }
  const g = b.games.find(x => String(x.espnEventId) === String(eventId))
  if (!g) return { kind: 'unlisted' }
  const block = b.cfbd
  if (!block) return { kind: 'none', why: null }
  if (block.ok !== true) return { kind: 'none', why: String(block.why) }
  const h = sideCells(g.home?.cfbd), a = sideCells(g.away?.cfbd)
  return { kind: 'rows', cells: LABELS.map((l, i) => [l, h[i], a[i]]), credit: block.credit }
}

/** The page's block against the oracle reads (before and after): ROWS-MATCH, ROWS-WRONG, SOURCE-WRONG, NAMED (the page's note carries a reason an oracle read also gives), NOTE-WRONG, UNCHECKED (no oracle read could be read), NEITHER.
 *  `page`: { rows (every row of the block's table, header first, or null), source (the source line or null), note ('' when none) }. `names`: [home, away]. Pure. */
export const classify = (page, expects, names) => {
  const usable = expects.filter(e => e.kind !== 'unreadable')
  if (page.rows) {
    if (usable.length === 0) return 'UNCHECKED'
    const head = page.rows[0] ?? []
    const body = page.rows.slice(1)
    const same = (a, b) => Array.isArray(b) && a.length === b.length && a.every((x, i) => x === b[i])
    const ok = usable.filter(e => e.kind === 'rows' && head[1] === names[0] && head[2] === names[1] && body.length === 4 && body.every((r, i) => same(r, e.cells[i])))
    if (ok.length === 0) return 'ROWS-WRONG'
    return ok.some(e => page.source === 'Source: ' + e.credit) ? 'ROWS-MATCH' : 'SOURCE-WRONG'
  }
  if (page.note) {
    if (usable.length === 0) return 'UNCHECKED'
    const agrees = usable.some(e => (e.kind === 'none' && (e.why === null ? page.note.includes('the relay attached none to this board') : page.note.includes(`: ${e.why})`))) || (e.kind === 'unlisted' && page.note.includes('the board does not list this game')))
    return agrees ? 'NAMED' : 'NOTE-WRONG'
  }
  return 'NEITHER'
}

/** What one row of the Stats card must say for expectation `e` (kind 'rows'): the visitor first, `<away>: <value> | <home>: <value>`. `names`: [home, away]. Pure. */
export const statsValue = (e, names, i) => `${names[1]}: ${e.cells[i][2]} | ${names[0]}: ${e.cells[i][1]}`

/** The Stats card against the oracle reads (before and after): STATS-MATCH, STATS-WRONG, STATS-SOURCE-WRONG, STATS-NAMED (the card's note carries a reason an oracle read also gives), STATS-NOTE-WRONG, UNCHECKED (no oracle read
 *  could be read), STATS-NEITHER (neither the four rows nor a note about the ratings), NO-CARD (no card carries both names), CARD-AMBIGUOUS (more than one does).
 *  `card`: { matches (how many cards carry both names), rows ([{ label, value, tag, title }], every row of the matched card), notes ([text]) }. `names`: [home, away]. Pure. */
export const classifyStats = (card, expects, names) => {
  if (!card || card.matches === 0) return 'NO-CARD'
  if (card.matches > 1) return 'CARD-AMBIGUOUS'
  const usable = expects.filter(e => e.kind !== 'unreadable')
  const rated = card.rows.filter(r => STATS_LABELS.includes(r.label))
  if (rated.length > 0) {
    if (usable.length === 0) return 'UNCHECKED'
    const ok = usable.filter(e => e.kind === 'rows' && rated.length === 4 && rated.every((r, i) => r.label === STATS_LABELS[i] && r.value === statsValue(e, names, i)))
    if (ok.length === 0) return 'STATS-WRONG'
    return ok.some(e => rated.every(r => r.tag === STATS_TAG && r.title === e.credit)) ? 'STATS-MATCH' : 'STATS-SOURCE-WRONG'
  }
  const notes = card.notes.filter(n => n.includes('College football ratings'))
  if (notes.length > 0) {
    if (usable.length === 0) return 'UNCHECKED'
    const agrees = usable.some(e => notes.some(n => (e.kind === 'none' && (e.why === null ? n.includes('the relay attached none to this board') : n.includes(`: ${e.why})`))) || (e.kind === 'unlisted' && n.includes('the board does not list this game'))))
    return agrees ? 'STATS-NAMED' : 'STATS-NOTE-WRONG'
  }
  return 'STATS-NEITHER'
}

/** Which games to open, from `contexts`: [{ day, rows (the CFB rows of that day), drawn (ids of the cards drawn, or null), board (the relay's board read for the day, or null) }]. Pure. */
export const pickGames = contexts => {
  const picks = []
  const seen = { rows: 0, drawn: 0, drawnWithoutVendorTeam: 0 }
  const noTeam = (g, board) => { const e = board?.body?.games?.find(x => String(x.espnEventId) === String(g.espn_event_id)); return !!e && (e.home?.cfbd === null || e.away?.cfbd === null) }
  const add = (g, day, why) => { if (!picks.some(p => p.id === g.id)) picks.push({ day, id: g.id, home: g.home, away: g.away, why, eventId: g.espn_event_id ?? null }) }
  const drawnRows = ctx => { const on = new Set(ctx.drawn ?? []); return (ctx.rows ?? []).filter(g => g.sport === SPORT && g.id && on.has(g.id)) }
  for (const ctx of contexts) {
    seen.rows += (ctx.rows ?? []).filter(g => g.sport === SPORT && g.id).length
    for (const g of drawnRows(ctx)) { seen.drawn++; if (noTeam(g, ctx.board)) seen.drawnWithoutVendorTeam++ }
  }
  const first = pred => { for (const ctx of contexts) { const g = drawnRows(ctx).find(x => pred(x, ctx)); if (g) return { g, day: ctx.day } } return null }
  const f = first((g, ctx) => noTeam(g, ctx.board)); if (f) add(f.g, f.day, 'no-vendor-team')
  const b = first((g, ctx) => !noTeam(g, ctx.board) && ctx.board?.body?.cfbd?.ok === true); if (b) add(b.g, b.day, 'both-sides')
  const c = first(g => !picks.some(p => p.id === g.id)); if (c) add(c.g, c.day, 'other')
  return { picks, seen }
}

/** The run's verdict from its games: [{ drawerOpen, deepLinkOpened, ratings, stats }]. FAIL outranks NAMED outranks PASS; no game is NO-GAME. A game with no `stats` verdict (the half did not run) is never a PASS. Pure. */
export const verdictOf = games => {
  if (games.length === 0) return 'NO-GAME'
  const bad = ['ROWS-WRONG', 'SOURCE-WRONG', 'NOTE-WRONG', 'NEITHER']
  const statsBad = ['STATS-WRONG', 'STATS-SOURCE-WRONG', 'STATS-NOTE-WRONG', 'STATS-NEITHER', 'NO-CARD']
  if (games.some(g => !g.drawerOpen || !g.deepLinkOpened || bad.includes(g.ratings) || statsBad.includes(g.stats))) return 'FAIL'
  if (games.some(g => g.ratings !== 'ROWS-MATCH' || g.stats !== 'STATS-MATCH')) return 'NAMED'
  return 'PASS'
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const credit = 'Data provided by CollegeFootballData.com.'
  const side = (elo, sp, rk, fpi) => ({ elo, spRating: sp, spRank: rk, fpi })
  const board = games => ({ status: 200, body: { sport: 'cfb', games, cfbd: { ok: true, credit } } })
  const game = (id, home, away) => ({ espnEventId: id, home: { cfbd: home }, away: { cfbd: away } })
  const read = board([game('1', side(1830.4, 18.44, 22, 12.6), side(1650, -2.1, 71, -0.9)), game('2', null, side(1500, -10, 110, -8.5)), game('3', side(null, null, null, 3.2), side(null, null, null, null))])
  const rows = (e) => [['', 'H', 'A'], ...e.cells]
  const page = (e, over = {}) => ({ rows: rows(e), source: 'Source: ' + credit, note: '', ...over })
  const e1 = expectFrom(read, '1')
  eq('expectFrom: whole Elo, signed one-decimal SP+ and FPI, #rank', e1.cells, [['Elo', '1830', '1650'], ['SP+ rating', '+18.4', '-2.1'], ['SP+ rank', '#22', '#71'], ['FPI', '+12.6', '-0.9']])
  eq('expectFrom: a side the vendor has no team for', expectFrom(read, '2').cells[0], ['Elo', NO_TEAM, '1500'])
  eq('expectFrom: a value the vendor did not send', expectFrom(read, '3').cells, [['Elo', NOT_SENT, NOT_SENT], ['SP+ rating', NOT_SENT, NOT_SENT], ['SP+ rank', NOT_SENT, NOT_SENT], ['FPI', '+3.2', NOT_SENT]])
  eq('expectFrom: an event the board does not list', expectFrom(read, '9'), { kind: 'unlisted' })
  eq('expectFrom: a board that could not be read', expectFrom({ status: 0, body: null }, '1'), { kind: 'unreadable' })
  eq('expectFrom: the relay attached none, with its reason', expectFrom({ status: 200, body: { games: [game('1', null, null)], cfbd: { ok: false, why: 'building' } } }, '1'), { kind: 'none', why: 'building' })
  eq('classify: rows equal to the board are ROWS-MATCH', classify(page(e1), [e1], ['H', 'A']), 'ROWS-MATCH')
  eq('classify: either read is enough (a refresh between the reads)', classify(page(e1), [{ kind: 'rows', cells: e1.cells.map(r => r.map(c => c === '1830' ? '1831' : c)), credit }, e1], ['H', 'A']), 'ROWS-MATCH')
  eq('classify: a cell that differs is ROWS-WRONG', classify(page(e1, { rows: rows(e1).map((r, i) => i === 1 ? ['Elo', '1831', '1650'] : r) }), [e1], ['H', 'A']), 'ROWS-WRONG')
  eq('classify: a block with a row missing is ROWS-WRONG', classify(page(e1, { rows: rows(e1).slice(0, 4) }), [e1], ['H', 'A']), 'ROWS-WRONG')
  eq('classify: a block with an extra row is ROWS-WRONG', classify(page(e1, { rows: [...rows(e1), ['Extra', 'x', 'y']] }), [e1], ['H', 'A']), 'ROWS-WRONG')
  eq('classify: home and away swapped is ROWS-WRONG', classify(page(e1, { rows: [['', 'A', 'H'], ...e1.cells] }), [e1], ['H', 'A']), 'ROWS-WRONG')
  eq('classify: another credit line is SOURCE-WRONG', classify(page(e1, { source: 'Source: ESPN' }), [e1], ['H', 'A']), 'SOURCE-WRONG')
  eq('classify: no oracle read is UNCHECKED, never a match', classify(page(e1), [{ kind: 'unreadable' }], ['H', 'A']), 'UNCHECKED')
  eq('classify: a note that carries the relay\'s own reason is NAMED', classify({ rows: null, source: null, note: 'College football ratings unavailable: College football ratings (the relay attached none to this board: building)' }, [{ kind: 'none', why: 'building' }], ['H', 'A']), 'NAMED')
  eq('classify: a note for a reason the board does not give is NOTE-WRONG', classify({ rows: null, source: null, note: 'College football ratings unavailable: College football ratings (the relay attached none to this board: building)' }, [e1], ['H', 'A']), 'NOTE-WRONG')
  eq('classify: a block that drew neither rows nor a note is NEITHER', classify({ rows: null, source: null, note: '' }, [e1], ['H', 'A']), 'NEITHER')
  // the Stats card: the visitor first, the card's own labels, the publisher tag and the credit as its title
  const cardOf = (e, over = {}) => ({ matches: 1, rows: [...e.cells.map((c, i) => ({ label: STATS_LABELS[i], value: statsValue(e, ['H', 'A'], i), tag: STATS_TAG, title: credit })), { label: 'RECORD', value: 'A: 9-3 | H: 11-1', tag: 'ESPN', title: null }], notes: [], ...over })
  eq('statsValue: the visitor first, then the home side', [0, 1, 2, 3].map(i => statsValue(e1, ['H', 'A'], i)), ['A: 1650 | H: 1830', 'A: -2.1 | H: +18.4', 'A: #71 | H: #22', 'A: -0.9 | H: +12.6'])
  eq('statsValue: a side the vendor has no team for', statsValue(expectFrom(read, '2'), ['H', 'A'], 0), "A: 1500 | H: not in the vendor's ratings")
  eq('statsValue: a value the vendor did not send', statsValue(expectFrom(read, '3'), ['H', 'A'], 0), 'A: not sent | H: not sent')
  eq('classifyStats: the four rows equal to the board are STATS-MATCH', classifyStats(cardOf(e1), [e1], ['H', 'A']), 'STATS-MATCH')
  eq('classifyStats: either read is enough (a refresh between the reads)', classifyStats(cardOf(e1), [{ kind: 'rows', cells: e1.cells.map(r => r.map(c => c === '1830' ? '1831' : c)), credit }, e1], ['H', 'A']), 'STATS-MATCH')
  eq('classifyStats: a value that differs is STATS-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map((r, i) => i === 0 ? { ...r, value: 'A: 1650 | H: 1831' } : r) }), [e1], ['H', 'A']), 'STATS-WRONG')
  eq('classifyStats: the home side named first is STATS-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map((r, i) => i === 0 ? { ...r, value: 'H: 1830 | A: 1650' } : r) }), [e1], ['H', 'A']), 'STATS-WRONG')
  eq('classifyStats: a ratings row missing is STATS-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.filter(r => r.label !== 'FPI') }), [e1], ['H', 'A']), 'STATS-WRONG')
  eq('classifyStats: the rows in another order are STATS-WRONG', classifyStats(cardOf(e1, { rows: [...cardOf(e1).rows.slice(0, 4).reverse(), cardOf(e1).rows[4]] }), [e1], ['H', 'A']), 'STATS-WRONG')
  eq('classifyStats: the right values under the wrong labels are STATS-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map((r, i) => i < 4 ? { ...r, label: STATS_LABELS[3 - i] } : r) }), [e1], ['H', 'A']), 'STATS-WRONG')
  eq('classifyStats: another publisher tag is STATS-SOURCE-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map(r => r.label === 'ELO' ? { ...r, tag: 'ESPN' } : r) }), [e1], ['H', 'A']), 'STATS-SOURCE-WRONG')
  eq('classifyStats: another credit line is STATS-SOURCE-WRONG', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map(r => r.label === 'FPI' ? { ...r, title: 'Data from ESPN' } : r) }), [e1], ['H', 'A']), 'STATS-SOURCE-WRONG')
  eq('classifyStats: no oracle read is UNCHECKED, never a match', classifyStats(cardOf(e1), [{ kind: 'unreadable' }], ['H', 'A']), 'UNCHECKED')
  const noteCard = text => ({ matches: 1, rows: [{ label: 'RECORD', value: 'A: 9-3 | H: 11-1', tag: 'ESPN', title: null }], notes: ['Unavailable: College basketball nothing', text] })
  eq('classifyStats: a note that carries the relay\'s own reason is STATS-NAMED', classifyStats(noteCard('Unavailable: College football ratings (the relay attached none to this board: building)'), [{ kind: 'none', why: 'building' }], ['H', 'A']), 'STATS-NAMED')
  eq('classifyStats: a note for a reason the board does not give is STATS-NOTE-WRONG', classifyStats(noteCard('Unavailable: College football ratings (the relay attached none to this board: building)'), [e1], ['H', 'A']), 'STATS-NOTE-WRONG')
  eq('classifyStats: the board not listing the game, said so, is STATS-NAMED', classifyStats(noteCard('Unavailable: College football ratings (the board does not list this game)'), [{ kind: 'unlisted' }], ['H', 'A']), 'STATS-NAMED')
  eq('classifyStats: a card with neither the rows nor a note about the ratings is STATS-NEITHER', classifyStats({ matches: 1, rows: [{ label: 'RECORD', value: 'x', tag: 'ESPN', title: null }], notes: [] }, [e1], ['H', 'A']), 'STATS-NEITHER')
  eq('classifyStats: no card for the game is NO-CARD', classifyStats({ matches: 0, rows: [], notes: [] }, [e1], ['H', 'A']), 'NO-CARD')
  eq('classifyStats: two cards for the names are CARD-AMBIGUOUS', classifyStats(cardOf(e1, { matches: 2 }), [e1], ['H', 'A']), 'CARD-AMBIGUOUS')
  const g = over => ({ drawerOpen: true, deepLinkOpened: true, ratings: 'ROWS-MATCH', stats: 'STATS-MATCH', ...over })
  eq('verdict: all rows match is PASS', verdictOf([g(), g()]), 'PASS')
  eq('verdict: a game with no stats verdict at all is NAMED, never PASS', verdictOf([{ drawerOpen: true, deepLinkOpened: true, ratings: 'ROWS-MATCH' }]), 'NAMED')
  eq('verdict: a named Stats reason is NAMED, not PASS', verdictOf([g(), g({ stats: 'STATS-NAMED' })]), 'NAMED')
  eq('verdict: an ambiguous Stats card is NAMED, not PASS and not FAIL', verdictOf([g({ stats: 'CARD-AMBIGUOUS' })]), 'NAMED')
  eq('verdict: an unchecked Stats card is NAMED', verdictOf([g({ stats: 'UNCHECKED' })]), 'NAMED')
  eq('verdict: a wrong Stats value is FAIL', verdictOf([g({ stats: 'STATS-WRONG' })]), 'FAIL')
  eq('verdict: a wrong Stats credit is FAIL', verdictOf([g({ stats: 'STATS-SOURCE-WRONG' })]), 'FAIL')
  eq('verdict: a game with no Stats card is FAIL', verdictOf([g({ stats: 'NO-CARD' })]), 'FAIL')
  eq('verdict: a Stats card with neither rows nor a note is FAIL', verdictOf([g({ stats: 'STATS-NEITHER' })]), 'FAIL')
  eq('verdict: a Stats FAIL outranks a Dossier NAMED', verdictOf([g({ ratings: 'NAMED' }), g({ stats: 'STATS-WRONG' })]), 'FAIL')
  eq('verdict: no game is NO-GAME', verdictOf([]), 'NO-GAME')
  eq('verdict: a named reason is NAMED, not PASS', verdictOf([g(), g({ ratings: 'NAMED' })]), 'NAMED')
  eq('verdict: an unchecked block is NAMED, not PASS', verdictOf([g({ ratings: 'UNCHECKED' })]), 'NAMED')
  eq('verdict: a wrong cell is FAIL', verdictOf([g({ ratings: 'ROWS-WRONG' })]), 'FAIL')
  eq('verdict: a Dossier that did not open is FAIL', verdictOf([g({ drawerOpen: false })]), 'FAIL')
  eq('verdict: a deep link that opened nothing is FAIL', verdictOf([g({ deepLinkOpened: false })]), 'FAIL')
  eq('verdict: FAIL outranks NAMED', verdictOf([g({ ratings: 'NAMED' }), g({ ratings: 'SOURCE-WRONG' })]), 'FAIL')
  const rowsOf = (day, ids) => ids.map(([id, ev]) => ({ id, espn_event_id: ev, sport: SPORT, home: 'h' + id, away: 'a' + id }))
  const picked = pickGames([{ day: 'd1', rows: rowsOf('d1', [['x', '1'], ['y', '2'], ['z', '3']]), drawn: ['x', 'y', 'z'], board: read }, { day: 'd2', rows: rowsOf('d2', [['w', '1']]), drawn: ['w'], board: read }])
  eq('pickGames: an FCS-side game first, then a both-sides game, then another', picked.picks.map(p => [p.why, p.id]), [['no-vendor-team', 'y'], ['both-sides', 'x'], ['other', 'z']])
  eq('pickGames: a row with no card is not pickable', pickGames([{ day: 'd1', rows: rowsOf('d1', [['x', '1']]), drawn: [], board: read }]).picks, [])
  eq('pickGames: coverage counts', picked.seen, { rows: 4, drawn: 4, drawnWithoutVendorTeam: 1 })
  eq('daysWindow: tomorrow, today, then back', daysWindow('2026-12-05', 2), ['2026-12-06', '2026-12-05', '2026-12-04', '2026-12-03'])
  // Rule 90: wrong expectations must be refused, or this self-test cannot fail.
  const n0 = bad.length
  eq('MUST-FAIL (a NAMED block expected as PASS)', verdictOf([g({ ratings: 'NAMED' })]), 'PASS')
  eq('MUST-FAIL (swapped sides accepted)', classify(page(e1, { rows: [['', 'A', 'H'], ...e1.cells] }), [e1], ['H', 'A']), 'ROWS-MATCH')
  eq('MUST-FAIL (an unreadable oracle accepted as a match)', classify(page(e1), [{ kind: 'unreadable' }], ['H', 'A']), 'ROWS-MATCH')
  eq('MUST-FAIL (a Stats card with the home side first accepted)', classifyStats(cardOf(e1, { rows: cardOf(e1).rows.map((r, i) => i === 0 ? { ...r, value: 'H: 1830 | A: 1650' } : r) }), [e1], ['H', 'A']), 'STATS-MATCH')
  eq('MUST-FAIL (no Stats card counted as a pass)', verdictOf([g({ stats: 'NO-CARD' })]), 'PASS')
  eq('MUST-FAIL (an unreadable oracle accepted for the Stats card)', classifyStats(cardOf(e1), [{ kind: 'unreadable' }], ['H', 'A']), 'STATS-MATCH')
  if (bad.length === n0 + 6) { for (let i = 0; i < 6; i++) bad.pop() } else bad.push('a deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-cfb-dossier-probe self-test: ok (the deliberately wrong expectations were refused)')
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
  const getJson = opts.fetchJson ?? (async path => fetch(relay + path, { signal: AbortSignal.timeout(40000) }).then(async x => ({ status: x.status, body: await x.json().catch(() => null) })).catch(e => ({ status: 0, body: null, error: String(e) })))
  const boardPath = day => `/v2/games?sport=cfb&date=${day}`
  // The relay answers a season's first board without values (`building`) while it builds the join in the background: ask again, a few seconds apart, until it has built or says something else.
  const settledBoard = async day => {
    let r = await getJson(boardPath(day))
    for (let i = 0; i < 4 && r.body?.cfbd?.ok === false && r.body.cfbd.why === 'building'; i++) { await new Promise(s => setTimeout(s, 6000)); r = await getJson(boardPath(day)) }
    return r
  }
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const newPage = async viewport => { const pg = await browser.newPage(viewport); if (opts.onPage) await opts.onPage(pg); return pg }
  const contexts = []
  out.perDay = {}
  for (const day of days) {
    const r = await getJson(`/context/date/${day}?include=cbb`)
    const rows = r.body ? [...(r.body.games?.regular ?? []), ...(r.body.games?.postseason ?? [])] : []
    const cfb = rows.filter(g => g.sport === SPORT)
    let drawn = null, board = null
    if (cfb.length > 0) {
      board = await settledBoard(day)
      const list = await newPage({ viewport: { width: 1280, height: 1600 } })
      await list.goto(`${site}/?date=${day}`, { waitUntil: 'domcontentloaded' })
      await list.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
      await list.waitForTimeout(6000)
      drawn = await list.evaluate(() => [...document.querySelectorAll('[data-inspect-btn]')].map(b => b.getAttribute('data-inspect-btn'))).catch(() => null)
      await list.close()
    }
    out.perDay[day] = { contextStatus: r.status, rows: rows.length, cfbRows: cfb.length, boardStatus: board?.status ?? null, boardEnvelope: board?.body?.cfbd ? { ok: board.body.cfbd.ok, why: board.body.cfbd.why ?? null, sides: board.body.cfbd.sides ?? null, joined: board.body.cfbd.joined ?? null } : null, drawnCards: drawn === null ? null : drawn.length }
    contexts.push({ day, rows: cfb, drawn, board })
  }
  const { picks, seen } = pickGames(contexts)
  out.seen = seen
  out.siteVersion = (await fetch(`${site}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  out.coverage = `opened ${picks.length} of ${seen.rows} CFB rows on the relay's slate over ${days.length} days (${days[days.length - 1]} to ${days[0]}); ${seen.drawn} of them had a card on the page (pickable only then), ${seen.drawnWithoutVendorTeam} of those with a side the vendor has no team for; `
    + `opened: ${picks.map(p => `${p.why} ${p.home} v ${p.away} ${p.day}`).join('; ') || 'none'}. Read per game: the Dossier's ratings block (four rows, both sides, the credit line) AND the Stats card's four ratings rows (the visitor first, the publisher tag, the credit as its title), each against the relay's own board before and after (the Stats tab is loaded once per day, so games opened on the same day share one load). `
    + `NOT checked: every other CFB game, the Stats card's standings and points rows, other sports, other browsers, phone widths, the page on any day this window did not reach.`
  const games = []
  for (const pick of picks) {
    const page = await newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const before = await getJson(boardPath(pick.day))
    await page.goto(`${site}/?date=${pick.day}&game=${pick.id}`, { waitUntil: 'domcontentloaded' })
    const drawerShown = t => page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: t }).then(() => true).catch(() => false)
    const deepLinkOpened = await drawerShown(15000)
    let drawerOpen = deepLinkOpened
    if (!deepLinkOpened) {
      await page.goto(`${site}/?date=${pick.day}`, { waitUntil: 'domcontentloaded' })
      await page.waitForSelector('[data-inspect-btn]', { timeout: 30000 }).catch(() => {})
      await page.waitForTimeout(2000)
      await page.evaluate(id => document.querySelector(`[data-inspect-btn="${id}"]`)?.click(), pick.id).catch(() => {})
      drawerOpen = await drawerShown(30000)
    }
    await page.waitForSelector('#inspector-drawer [data-testid="dossier-cfb-ratings"], #inspector-drawer [data-testid="dossier-cfb-ratings-cannot"]', { timeout: 30000 }).catch(() => {})
    await page.waitForTimeout(1500)
    const read = await page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const b = q('dossier-cfb-ratings')
      return { rows: b ? [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)) : null, source: b?.querySelector('.dossier__source')?.textContent ?? null, note: q('dossier-cfb-ratings-cannot')?.textContent ?? '', title: document.querySelector('#inspector-drawer h2')?.textContent ?? '' }
    }).catch(e => ({ error: String(e), rows: null, source: null, note: '' }))
    const after = await getJson(boardPath(pick.day))
    await page.close()
    const expects = [expectFrom(before, pick.eventId), expectFrom(after, pick.eventId)]
    const ratings = classify(read, expects, [pick.home, pick.away])
    games.push({ ...pick, drawerOpen, deepLinkOpened, ratings, read, expects, oracleStatus: { before: before.status, after: after.status }, errors })
  }
  // The Stats tab: one page load per day with an opened game; every opened game's card on that day is read from it, between two reads of the relay's board.
  const statsByDay = new Map()
  for (const day of [...new Set(picks.map(p => p.day))]) {
    const sBefore = await getJson(boardPath(day))
    const sp = await newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; sp.on('pageerror', e => errors.push(String(e)))
    await sp.goto(`${site}/?date=${day}&lens=pickem`, { waitUntil: 'domcontentloaded' })
    await sp.waitForSelector('#panel-stats .st-card', { timeout: 30000 }).catch(() => {})
    await sp.waitForTimeout(6000)
    const cards = await sp.evaluate(() => [...document.querySelectorAll('#panel-stats .st-card')].map(c => ({ matchup: c.getAttribute('data-matchup') ?? '',
      rows: [...c.querySelectorAll('.st-row')].map(r => ({ label: r.querySelector('.st-row__label')?.textContent ?? '', value: r.querySelector('.st-row__value')?.textContent ?? '', tag: r.querySelector('.st-row__source')?.textContent ?? null, title: r.querySelector('.st-row__source')?.getAttribute('title') ?? null })),
      notes: [...c.querySelectorAll('.st-card__note')].map(n => n.textContent) }))).catch(() => [])
    const sAfter = await getJson(boardPath(day))
    await sp.close()
    statsByDay.set(day, { cards, sBefore, sAfter, errors })
  }
  for (const g of games) {
    const s = statsByDay.get(g.day)
    const m = s.cards.filter(c => c.matchup.includes(g.home) && c.matchup.includes(g.away))
    const card = { matches: m.length, rows: m[0]?.rows ?? [], notes: m[0]?.notes ?? [] }
    g.stats = classifyStats(card, [expectFrom(s.sBefore, g.eventId), expectFrom(s.sAfter, g.eventId)], [g.home, g.away])
    g.statsRead = { cardsOnPage: s.cards.length, matches: m.length, matchup: m[0]?.matchup ?? null, rows: card.rows.filter(r => STATS_LABELS.includes(r.label)), notes: card.notes.filter(n => n.includes('College football ratings')), oracleStatus: { before: s.sBefore.status, after: s.sAfter.status }, errors: s.errors }
  }
  await browser.close()
  out.games = games
  out.verdict = verdictOf(games.map(g => ({ drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, ratings: g.ratings, stats: g.stats })))
  if (opts.write !== false) { mkdirSync('outbox', { recursive: true }); writeFileSync('outbox/tonight-cfb-dossier-probe-latest.json', JSON.stringify(out, null, 1) + '\n') }
  if (opts.noExit) return out
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage, perDay: out.perDay, games: games.map(g => ({ why: g.why, day: g.day, id: g.id, game: `${g.home} v ${g.away}`, drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, ratings: g.ratings, rows: g.read.rows, source: g.read.source, note: g.read.note, stats: g.stats, statsRows: g.statsRead.rows, statsNotes: g.statsRead.notes, statsMatchup: g.statsRead.matchup, errors: g.errors })) }, null, 1))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
