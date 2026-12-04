// field-tonight: the DEPLOYED page's Serie A, read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Written 2026-12-04 for commit a938d8d ("an exact name beats the
// whole-word match, so Serie A's "Milan" and "Inter Milan" each place on their own row"), whose suite rows hold the logic against the real 2026-12-03 capture but which nothing had read on the live page.
//
// Three things are read, each against an oracle the page's own code is not part of:
//   1. The Dossier's "In the standings" block (`dossier-standings`): its `Table` row must carry the club's position, equal to the position in the relay's OWN table
//      (`/espn-standings/soccer/ita.1/standings`, the raw JSON, read by this script immediately before AND after the page: the cell must equal either, so a match finishing between the reads is not a defect).
//      The oracle finds a club by its ESPN team id when the slate row carries one, else by an exact (trimmed, case-folded) `shortDisplayName`. It is NOT the page's join: a different implementation of a different rule.
//   2. The Dossier's "Goals per game" block (`dossier-soccer-goals`): ids-joined, so it is a control: it is reported, and it must be rows or a named reason, never neither.
//   3. The Standings tab's `Tonight ⤢` pills (`button.tb__tonight[data-tonight-game]`) on the "Milan" and "Inter Milan" rows, against the slate rows of that day: a club's pill must carry the one game whose side is
//      EXACTLY that club's name, and no pill when none or two do. This is the reverse half of the fix (before it, Milan's row took Inter Milan's game when only Inter Milan played).
//
// Which games (Rule 91, and the lesson of the college probe's first run, which chose a row the page drew no card for): a Dossier opens from a card, so only a Serie A row the page DREW A CARD FOR is pickable.
// The relay's slate held NO Serie A row from 2026-12-01 to 12-06 (the 2026-12-03 capture: Serie A rows 11-27 to 11-30 only, among them Inter Milan v Genoa on 11-28 with NO team ids and Cagliari v Milan on
// 11-30), so a probe of "today and tomorrow" would answer NO-GAME. It therefore looks at tomorrow, today, then BACK day by day (PROBE_LOOKBACK days, default 10): `?date=` makes any day linkable. Whether the page
// draws cards for a finished day is itself a premise; the manifest records the cards drawn for every day it loaded, so a refuted premise is printed, not inferred.
// Up to three games are opened: the first drawn game with Milan, the first with Inter Milan (one game when they meet), and a CONTROL, the first other drawn Serie A game.
//
// Verdicts, never mixed: PASS (a Milan or Inter Milan game was opened, and in every opened game the standings block drew with each club's position equal to the oracle's, the goals block drew rows (or said, on a row that has no team ids, that it has none),
// and the Milan/Inter Milan pills are right), NAMED (nothing wrong, but a block named a reason, or a position had no oracle: the note is printed and read by a person, never counted as a pass), NO-MILAN-GAME
// (Serie A games were opened but none involved Milan or Inter Milan: the fix was NOT exercised), NO-GAME (no Serie A game with a card in the window), FAIL (a Dossier did not open, a block drew neither rows nor a
// reason, a position differs from the oracle, the standings block says a name "names more than one row" (the defect the fix removed), or a pill is wrong). Exit status 0 only for PASS.
//
// Usage: node scripts/tonight-seriea-dossier-probe.mjs --self-test
//        node scripts/tonight-seriea-dossier-probe.mjs        (the browser half; runner only; PROBE_LOOKBACK=<days>)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const SPORT = 'Serie A'
/** The two clubs whose names are each a whole-word piece of the other's: the case the fix is for. */
export const PAIR = ['milan', 'inter milan']
export const GOALS_LABELS = ['Goals for / game', 'Goals against / game']

const norm = s => String(s ?? '').trim().toLowerCase()
export const isPair = name => PAIR.includes(norm(name))

/** The days to look at, in the order given: tomorrow, today, then back one day at a time. `today`: an ISO day. Pure. */
export const daysWindow = (today, lookback) => {
  const shift = (iso, n) => { const d = new Date(iso + 'T12:00:00Z'); d.setUTCDate(d.getUTCDate() + n); return d.toISOString().slice(0, 10) }
  return [shift(today, 1), today, ...Array.from({ length: lookback }, (_, i) => shift(today, -(i + 1)))]
}

/** Which games to open, from `contexts`: [{ day, rows (every row of that day), drawn (the game ids of the cards the page drew that day, or null when the page could not be read) }].
 *  Serie A rows only. The first drawn row naming Milan, the first naming Inter Milan (the same game when they meet), then the first other drawn row as a control. Pure. */
export const pickGames = contexts => {
  const picks = []
  const seen = { rows: 0, drawn: 0, withMilan: 0, withInter: 0, drawnWithMilan: 0, drawnWithInter: 0 }
  const add = (g, day, why) => { if (!picks.some(p => p.id === g.id)) picks.push({ day, id: g.id, home: g.home, away: g.away, why, eventId: g.espn_event_id ?? null, homeTeamId: g.home_team_id ?? null, awayTeamId: g.away_team_id ?? null }) }
  const rowsOf = ctx => (ctx.rows ?? []).filter(g => g.sport === SPORT && g.id)
  const has = (g, name) => norm(g.home) === name || norm(g.away) === name
  for (const ctx of contexts) {
    const on = new Set(ctx.drawn ?? [])
    for (const g of rowsOf(ctx)) {
      seen.rows++
      const drawn = on.has(g.id)
      if (drawn) seen.drawn++
      if (has(g, 'milan')) { seen.withMilan++; if (drawn) seen.drawnWithMilan++ }
      if (has(g, 'inter milan')) { seen.withInter++; if (drawn) seen.drawnWithInter++ }
    }
  }
  const firstDrawn = pred => { for (const ctx of contexts) { const on = new Set(ctx.drawn ?? []); const g = rowsOf(ctx).find(x => on.has(x.id) && pred(x)); if (g) return { g, day: ctx.day } } return null }
  const m = firstDrawn(g => has(g, 'milan')); if (m) add(m.g, m.day, 'milan')
  const i = firstDrawn(g => has(g, 'inter milan')); if (i) add(i.g, i.day, 'inter')
  const c = firstDrawn(g => !isPair(g.home) && !isPair(g.away)); if (c) add(c.g, c.day, 'control')
  return { picks, seen }
}

/** A club's position in the relay's own table, by ESPN team id when given, else by an exact `shortDisplayName`. `entries`: the raw `children[0].standings.entries`. Returns
 *  { pos (1-based feed position), rank (ESPN's `rank` stat), how } or null when no entry (or more than one) answers. Pure. */
export const oracleFor = (entries, name, id) => {
  const rankOf = e => { const s = (e.stats ?? []).find(x => x.name === 'rank'); return s ? Number(s.value) : null }
  const byId = id ? entries.map((e, i) => ({ e, i })).filter(x => String(x.e.team?.id) === String(id)) : []
  if (byId.length === 1) return { pos: byId[0].i + 1, rank: rankOf(byId[0].e), how: 'id' }
  const byName = entries.map((e, i) => ({ e, i })).filter(x => norm(x.e.team?.shortDisplayName) === norm(name))
  if (byName.length === 1) return { pos: byName[0].i + 1, rank: rankOf(byName[0].e), how: 'exact-name' }
  return null
}

const NOT_FINAL = /reading it now|not read yet/
/** One Dossier block, from what the page drew: `rows` (the block's table as arrays of cell text, or null) and `note` (its `-cannot` text, or ''). `labels`: the row labels that must be present, `lead`: the note's own
 *  wording. 'ROWS', 'NAMED' (a reason, not "reading it now"/"not read yet"), 'AMBIGUOUS' (the note says a name "names more than one row": the defect the fix removed) or 'NEITHER'. Pure. */
export const classifyBlock = ({ rows, note }, labels, lead) => {
  const hasRows = Array.isArray(rows)
  const hasNote = typeof note === 'string' && note !== ''
  if (hasRows && !hasNote) {
    const have = rows.slice(1).map(r => r[0])
    const ok = labels.every(l => have.includes(l)) && rows.slice(1).every(r => r.length === 3 && r[1] !== '' && r[2] !== '')
    return ok ? 'ROWS' : 'NEITHER'
  }
  if (!hasRows && hasNote) {
    if (!note.startsWith(lead)) return 'NEITHER'
    if (/names more than one row/.test(note)) return 'AMBIGUOUS'
    return NOT_FINAL.test(note) ? 'NEITHER' : 'NAMED'
  }
  return 'NEITHER'
}

/** The goals-per-game block is joined by team ids, so a slate row with none says so in words ("the slate row carries no team ids"): that note, on a pick that really has no id on a side, is the EXPECTED answer
 *  ('NAMED-NO-IDS'), not a defect and not a reason to withhold PASS from the standings fix. Any other reason, or that reason on a row that has both ids, stays 'NAMED'. Pure. */
export const goalsClass = (klass, note, pick) => klass === 'NAMED' && /carries no team ids/.test(note ?? '') && (!pick.homeTeamId || !pick.awayTeamId) ? 'NAMED-NO-IDS' : klass

/** The block's `Table` row against the oracle. `cells`: ['#4', '#3'] (home, away) or null; `oracles`: { home: [before, after], away: [before, after] } each a position or null. Pure.
 *  'OK' both cells equal the oracle (either read), 'WRONG' a cell differs, 'UNCHECKED' a club has no oracle or a cell is not "#N". */
export const placementOf = (cells, oracles) => {
  if (!cells) return 'UNCHECKED'
  const sides = ['home', 'away']
  const verdicts = sides.map((s, k) => {
    const m = /^#(\d+)$/.exec(cells[k] ?? '')
    const o = (oracles[s] ?? []).filter(x => x != null)
    if (!m || o.length === 0) return 'UNCHECKED'
    return o.includes(Number(m[1])) ? 'OK' : 'WRONG'
  })
  if (verdicts.includes('WRONG')) return 'WRONG'
  return verdicts.every(v => v === 'OK') ? 'OK' : 'UNCHECKED'
}

/** The Standings tab's pills on the Milan and Inter Milan rows against the slate of that day. `tableRows`: [{ team, pill (the game id on the row's `data-tonight-game`, or null) }] of the Serie A tab, or null when
 *  it could not be read; `slateRows`: that day's Serie A rows. A club's expected pill is the id of the one slate game with a side EXACTLY that name, and none when none or two such games. Pure.
 *  Returns 'NO-ROWS' (no table, or neither club in it) or { 'milan': { expected, actual, ok }, 'inter milan': ... } for the clubs present. */
export const pillCheck = (tableRows, slateRows) => {
  if (!Array.isArray(tableRows)) return 'NO-ROWS'
  const out = {}
  for (const club of PAIR) {
    const row = tableRows.filter(r => norm(r.team) === club)
    if (row.length !== 1) continue
    const games = slateRows.filter(g => g.sport === SPORT && (norm(g.home) === club || norm(g.away) === club))
    const expected = games.length === 1 ? games[0].id : null
    const actual = row[0].pill ?? null
    out[club] = { expected, actual, ok: expected === actual }
  }
  return Object.keys(out).length === 0 ? 'NO-ROWS' : out
}

/** The run's verdict. `games`: [{ pair (the game names Milan or Inter Milan), drawerOpen, deepLinkOpened (false: the `?game=` link opened nothing), standings ('ROWS'|'NAMED'|'AMBIGUOUS'|'NEITHER'), placement, goals, pills ('NA' | 'NO-ROWS' | 'OK' | 'WRONG') }]. Pure. */
export const verdictOf = games => {
  if (games.length === 0) return 'NO-GAME'
  if (games.some(g => !g.drawerOpen || g.deepLinkOpened === false || g.standings === 'NEITHER' || g.standings === 'AMBIGUOUS' || g.goals === 'NEITHER' || g.placement === 'WRONG' || g.pills === 'WRONG')) return 'FAIL'
  if (!games.some(g => g.pair)) return 'NO-MILAN-GAME'
  const clean = g => g.standings === 'ROWS' && g.placement === 'OK' && g.goals !== 'NEITHER' && (g.pair ? g.pills === 'OK' : true)
  return games.every(clean) && games.every(g => g.goals === 'ROWS' || g.goals === 'NAMED-NO-IDS') ? 'PASS' : 'NAMED'
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  // TEST DATA (invented shapes, labelled so: nothing here is a capture).
  const row = (id, home, away, sport = SPORT, ids = true) => ({ id, sport, home, away, espn_event_id: '1', home_team_id: ids ? 'h' : null, away_team_id: ids ? 'a' : null })

  // daysWindow
  eq('tomorrow, today, then back one day at a time, across a month end', daysWindow('2026-12-02', 3), ['2026-12-03', '2026-12-02', '2026-12-01', '2026-11-30', '2026-11-29'])
  eq('a lookback of zero is tomorrow and today', daysWindow('2026-12-04', 0), ['2026-12-05', '2026-12-04'])

  // pickGames
  const d1 = { day: '2026-12-05', rows: [row('s1', 'Lazio', 'Roma'), row('m1', 'Milan', 'Cagliari'), row('x1', 'A', 'B', 'MLS')], drawn: ['s1', 'x1'] }
  const d2 = { day: '2026-11-30', rows: [row('m2', 'Cagliari', 'Milan'), row('i2', 'Inter Milan', 'Genoa', SPORT, false), row('s2', 'Napoli', 'Juve')], drawn: ['m2', 'i2', 's2'] }
  const p = pickGames([d1, d2])
  eq('Milan: the first row that names it AND has a card (m1 has none, so the later day), Inter Milan: its row without ids, the control: the first other drawn row (s1, not an MLS row)', p.picks.map(x => [x.why, x.day, x.id]), [['milan', '2026-11-30', 'm2'], ['inter', '2026-11-30', 'i2'], ['control', '2026-12-05', 's1']])
  eq('the coverage counts: rows, drawn rows, rows naming each club and the drawn ones', p.seen, { rows: 5, drawn: 4, withMilan: 2, withInter: 1, drawnWithMilan: 1, drawnWithInter: 1 })
  eq('a derby is ONE game, found for both clubs', pickGames([{ day: 'd', rows: [row('dd', 'Inter Milan', 'Milan')], drawn: ['dd'] }]).picks.map(x => [x.why, x.id]), [['milan', 'dd']])
  eq('a page that could not be read draws nothing, so nothing is picked', pickGames([{ day: 'd', rows: [row('m1', 'Milan', 'X')], drawn: null }]).picks, [])
  eq('a name that merely CONTAINS Milan ("AC Milan", "Milan FC") is not the pair', pickGames([{ day: 'd', rows: [row('a1', 'AC Milan', 'X')], drawn: ['a1'] }]).picks.map(x => x.why), ['control'])

  // oracleFor
  const entries = [{ team: { id: '5', shortDisplayName: 'Lazio' }, stats: [{ name: 'rank', value: 1 }] }, { team: { id: '110', shortDisplayName: 'Inter Milan' }, stats: [{ name: 'rank', value: 2 }] }, { team: { id: '103', shortDisplayName: 'Milan' }, stats: [{ name: 'rank', value: 3 }] }]
  eq('by id: the entry\'s feed position and its rank stat', oracleFor(entries, 'whatever', '103'), { pos: 3, rank: 3, how: 'id' })
  eq('by exact name when no id: "Milan" is the Milan entry and NOT Inter Milan', oracleFor(entries, 'Milan', null), { pos: 3, rank: 3, how: 'exact-name' })
  eq('by exact name: "Inter Milan" is the Inter Milan entry and NOT Milan', oracleFor(entries, ' inter milan ', null), { pos: 2, rank: 2, how: 'exact-name' })
  eq('a name that is only a piece of one ("AC Milan") has no oracle: this script does not guess', oracleFor(entries, 'AC Milan', null), null)
  eq('an id the table does not hold falls back to the exact name', oracleFor(entries, 'Lazio', '999'), { pos: 1, rank: 1, how: 'exact-name' })

  // classifyBlock
  const SL = 'Standings unavailable: '
  const good = [['', 'Cagliari', 'Milan'], ['Table', '#12', '#4'], ['Played', '13', '13']]
  eq('rows with a Table row and a value in both columns is ROWS', classifyBlock({ rows: good, note: '' }, ['Table'], SL), 'ROWS')
  eq('rows without the Table row are not ROWS', classifyBlock({ rows: [good[0], good[2]], note: '' }, ['Table'], SL), 'NEITHER')
  eq('a row with an empty cell is not ROWS', classifyBlock({ rows: [good[0], ['Table', '#12', '']], note: '' }, ['Table'], SL), 'NEITHER')
  eq('a named reason is NAMED', classifyBlock({ rows: null, note: SL + 'Serie A standings (Milan is not in the table)' }, ['Table'], SL), 'NAMED')
  eq('the defect the fix removed ("names more than one row") is AMBIGUOUS, never NAMED', classifyBlock({ rows: null, note: SL + 'Serie A standings (Milan names more than one row of the table)' }, ['Table'], SL), 'AMBIGUOUS')
  eq('"not read yet" and "reading it now" are not a final answer', ['not read yet', 'reading it now'].map(w => classifyBlock({ rows: null, note: SL + `Serie A standings (${w})` }, ['Table'], SL)), ['NEITHER', 'NEITHER'])
  eq('a note in another wording, no block and no note, or a block AND a note, are NEITHER', [classifyBlock({ rows: null, note: 'x' }, ['Table'], SL), classifyBlock({ rows: null, note: '' }, ['Table'], SL), classifyBlock({ rows: good, note: SL + 'x' }, ['Table'], SL)], ['NEITHER', 'NEITHER', 'NEITHER'])
  eq('a reason that spans two lines is NAMED (the decoder\'s failure text does: the college probe\'s second run misread one)', classifyBlock({ rows: null, note: SL + 'Serie A standings (Error at: $.x\nExpecting a string)' }, ['Table'], SL), 'NAMED')

  // goalsClass
  const noIds = 'Goals per game unavailable: Goals per game (the slate row carries no team ids to match the table\'s clubs against)'
  eq('the no-ids note on a pick with no ids is NAMED-NO-IDS', goalsClass('NAMED', noIds, { homeTeamId: null, awayTeamId: 'a' }), 'NAMED-NO-IDS')
  eq('the no-ids note on a pick that HAS both ids is an unexplained NAMED (the row says it has none; the slate says it has)', goalsClass('NAMED', noIds, { homeTeamId: 'h', awayTeamId: 'a' }), 'NAMED')
  eq('another reason on a pick with no ids stays NAMED', goalsClass('NAMED', 'Goals per game unavailable: Goals per game (the ita.1 table (HTTP 502))', { homeTeamId: null, awayTeamId: null }), 'NAMED')
  eq('only a NAMED block is reclassified', [goalsClass('ROWS', noIds, { homeTeamId: null }), goalsClass('NEITHER', noIds, { homeTeamId: null })], ['ROWS', 'NEITHER'])

  // placementOf
  eq('both cells equal the oracle: OK', placementOf(['#12', '#4'], { home: [12, 12], away: [4, 4] }), 'OK')
  eq('a cell that equals EITHER read is OK (a result between the reads moved the table)', placementOf(['#12', '#4'], { home: [11, 12], away: [4, 5] }), 'OK')
  eq('Milan\'s cell carrying Inter Milan\'s position is WRONG', placementOf(['#12', '#3'], { home: [12, 12], away: [4, 4] }), 'WRONG')
  eq('a club with no oracle is UNCHECKED, never OK', placementOf(['#12', '#4'], { home: [12, 12], away: [null, null] }), 'UNCHECKED')
  eq('a WRONG cell outranks an unchecked one', placementOf(['#9', '#4'], { home: [12, 12], away: [null, null] }), 'WRONG')
  eq('no Table row is UNCHECKED', placementOf(null, { home: [1], away: [1] }), 'UNCHECKED')

  // pillCheck
  const slate1 = [row('i1', 'Inter Milan', 'Genoa'), row('o1', 'Torino', 'Lazio')]
  const slate2 = [row('m2', 'Cagliari', 'Milan'), row('o2', 'Lecce', 'Atalanta')]
  eq('Inter Milan plays, Milan does not: Inter Milan\'s row carries the game and Milan\'s carries NONE (the reverse half of the fix)', pillCheck([{ team: 'Milan', pill: null }, { team: 'Inter Milan', pill: 'i1' }], slate1), { milan: { expected: null, actual: null, ok: true }, 'inter milan': { expected: 'i1', actual: 'i1', ok: true } })
  eq('Milan\'s row carrying Inter Milan\'s game (what the code did before the fix) is not ok', pillCheck([{ team: 'Milan', pill: 'i1' }, { team: 'Inter Milan', pill: 'i1' }], slate1).milan?.ok, false)
  eq('Milan plays, Inter Milan does not: the other way round', pillCheck([{ team: 'Milan', pill: 'm2' }, { team: 'Inter Milan', pill: null }], slate2), { milan: { expected: 'm2', actual: 'm2', ok: true }, 'inter milan': { expected: null, actual: null, ok: true } })
  eq('two games naming a club give no pill (the page offers none rather than guess)', pillCheck([{ team: 'Milan', pill: null }], [row('a', 'Milan', 'X'), row('b', 'Y', 'Milan')]).milan?.expected, null)
  eq('an unreadable table, and a table with neither club, are NO-ROWS', [pillCheck(null, slate1), pillCheck([{ team: 'Lazio', pill: null }], slate1)], ['NO-ROWS', 'NO-ROWS'])
  eq('a pill expected on a club and absent is not ok', pillCheck([{ team: 'Milan', pill: null }], slate2).milan?.ok, false)

  // verdictOf
  const g = (o = {}) => ({ pair: true, drawerOpen: true, standings: 'ROWS', placement: 'OK', goals: 'ROWS', pills: 'OK', ...o })
  eq('a Milan game and a control, all rows and ok: PASS', verdictOf([g(), g({ pair: false, pills: 'NA' })]), 'PASS')
  eq('no game at all is NO-GAME', verdictOf([]), 'NO-GAME')
  eq('games opened but none with Milan or Inter Milan is NO-MILAN-GAME: the fix was not exercised', verdictOf([g({ pair: false, pills: 'NA' })]), 'NO-MILAN-GAME')
  eq('a drawer that did not open is FAIL', verdictOf([g({ drawerOpen: false })]), 'FAIL')
  eq('a deep link that opened nothing is FAIL even though the card opened the Dossier afterwards', verdictOf([g({ deepLinkOpened: false })]), 'FAIL')
  eq('a deep link that opened the Dossier does not stop PASS', verdictOf([g({ deepLinkOpened: true }), g({ pair: false, pills: 'NA', deepLinkOpened: true })]), 'PASS')
  eq('the ambiguity note is FAIL', verdictOf([g({ standings: 'AMBIGUOUS', placement: 'UNCHECKED' })]), 'FAIL')
  eq('a position that differs from the oracle is FAIL', verdictOf([g({ placement: 'WRONG' })]), 'FAIL')
  eq('a wrong pill is FAIL', verdictOf([g({ pills: 'WRONG' })]), 'FAIL')
  eq('a goals block that drew neither is FAIL', verdictOf([g({ goals: 'NEITHER' })]), 'FAIL')
  eq('FAIL outranks NO-MILAN-GAME', verdictOf([g({ pair: false, pills: 'NA', placement: 'WRONG' })]), 'FAIL')
  eq('a goals block with some other named reason is NAMED, not PASS', verdictOf([g({ goals: 'NAMED' })]), 'NAMED')
  eq('the goals block saying the slate row has no team ids, on a row with none, does not withhold PASS', verdictOf([g({ goals: 'NAMED-NO-IDS' }), g({ pair: false, pills: 'NA' })]), 'PASS')
  eq('a standings block with a named reason is NAMED', verdictOf([g({ standings: 'NAMED', placement: 'UNCHECKED' })]), 'NAMED')
  eq('pills that could not be read (NO-ROWS) on a pair game are NAMED, not PASS', verdictOf([g({ pills: 'NO-ROWS' })]), 'NAMED')
  eq('an unchecked position is NAMED, not PASS', verdictOf([g({ placement: 'UNCHECKED' })]), 'NAMED')
  // Rule 90: wrong expectations must be refused, or this self-test cannot fail.
  const n0 = bad.length
  eq('MUST-FAIL (a NAMED goals block expected as PASS)', verdictOf([g({ goals: 'NAMED' })]), 'PASS')
  eq('MUST-FAIL (Milan matched by the whole-word rule: it would find Inter Milan too)', oracleFor(entries, 'Milan', null)?.pos, 2)
  eq('MUST-FAIL (the no-ids note accepted on a pick that has its ids)', goalsClass('NAMED', noIds, { homeTeamId: 'h', awayTeamId: 'a' }), 'NAMED-NO-IDS')
  if (bad.length === n0 + 3) { bad.pop(); bad.pop(); bad.pop() } else bad.push('a deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-seriea-dossier-probe self-test: ok (the deliberately wrong expectations were refused)')
}

// ── the browser half (not run by --self-test) ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
/** The browser half. `opts` exists so the SAME code can be run against the built page and a mocked relay before it is run on the live one (scripts/seriea-probe-dryrun.mjs): `site` and `relay` (base URLs),
 *  `fetchJson(path)` (default: the relay over the network), `onPage(page)` (called on every page opened: the dry run installs its routes there), `today` (an ISO day), `lookback`, `write` (false: no manifest) and
 *  `noExit` (return the result instead of exiting). Every default is the live run. */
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
  const tableEntries = async () => { const r = await getJson('/espn-standings/soccer/ita.1/standings'); return { status: r.status, entries: r.body?.children?.[0]?.standings?.entries ?? [] } }
  const positions = (entries, name, id) => oracleFor(entries, name, id)

  // PW_CHROMIUM_EXECUTABLE: a browser binary to use instead of the one Playwright installed (the authoring sandbox ships another build than this repo's pinned Playwright expects), as render-check.mjs does. Unset on a runner.
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const newPage = async viewport => { const pg = await browser.newPage(viewport); if (opts.onPage) await opts.onPage(pg); return pg }
  const contexts = []
  out.perDay = {}
  for (const day of days) {
    const r = await getJson(`/context/date/${day}?include=cbb`)
    const rows = r.body ? [...(r.body.games?.regular ?? []), ...(r.body.games?.postseason ?? [])] : []
    const serieA = rows.filter(g => g.sport === SPORT)
    let drawn = null
    let cards = null
    if (serieA.length > 0) {
      const list = await newPage({ viewport: { width: 1280, height: 1600 } })
      await list.goto(`${site}/?date=${day}`, { waitUntil: 'domcontentloaded' })
      await list.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
      await list.waitForTimeout(6000)
      drawn = await list.evaluate(() => [...document.querySelectorAll('[data-inspect-btn]')].map(b => b.getAttribute('data-inspect-btn'))).catch(() => null)
      await list.close()
      cards = drawn === null ? null : { all: drawn.length, serieA: serieA.filter(g => drawn.includes(g.id)).length }
    }
    out.perDay[day] = { contextStatus: r.status, rows: rows.length, serieARows: serieA.length, pageLoaded: serieA.length > 0, cards }
    contexts.push({ day, rows: serieA, drawn })
  }
  const { picks, seen } = pickGames(contexts)
  out.seen = seen
  out.siteVersion = (await fetch(`${site}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  out.coverage = `opened ${picks.length} of ${seen.rows} Serie A rows on the relay's slate over ${days.length} days (${days[days.length - 1]} to ${days[0]}); `
    + `${seen.drawn} of them had a card on the page (pickable only then); rows naming Milan ${seen.withMilan} (${seen.drawnWithMilan} drawn), naming Inter Milan ${seen.withInter} (${seen.drawnWithInter} drawn); `
    + `opened: ${picks.map(p => `${p.why} ${p.home} v ${p.away} ${p.day}`).join('; ') || 'none'}. `
    + `Read per game: the Dossier's standings block against the relay's own table, the goals-per-game block, and (Milan/Inter Milan games only) the Standings tab's Tonight pills on the Milan and Inter Milan rows. `
    + `NOT checked: every other Serie A game, other clubs' pills, other leagues, other browsers, phone widths, the page on any day this window did not reach.`

  const games = []
  for (const pick of picks) {
    const pair = isPair(pick.home) || isPair(pick.away)
    const page = await newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const requests = []
    page.on('response', async r => { const u = new URL(r.url()); if (/^\/espn-(summary|standings)\//.test(u.pathname)) requests.push({ path: u.pathname + u.search, status: r.status(), bytes: (await r.body().catch(() => Buffer.alloc(0))).length }) })
    const before = await tableEntries()
    // The deep link first, as the page itself writes it (`?game=<id>`); then, if that did not open the Dossier, the real user path: the card's own Inspect button. Both outcomes are recorded,
    // and a deep link that opened nothing is a FAIL (the verdict), because the click fallback exists so the rest of the checks still run, not so the link can be broken.
    // Measured 2026-12-04 on the built page: `Desk.queryParamFrom` returns the still percent-encoded value, so an id with a space ("Serie A_2026-11-30_e401875095", "La Liga_...", "Ligue 1_...") never matches
    // and the deep link opened nothing, while an id without one ("MLS_...") opened; clicking the card opened both. Fixed in `Desk.queryParamFrom` (2026-12-04, decodes the value): the same id must now open.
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
    // both blocks, each either drawn or carrying a note that is not "reading it now" / "not read yet"
    await page.waitForFunction(() => {
      const d = document.getElementById('inspector-drawer')
      if (!d) return false
      const done = (block, cannot) => !!d.querySelector(`[data-testid="${block}"]`) || (() => { const n = d.querySelector(`[data-testid="${cannot}"]`); return !!n && !/reading it now|not read yet/.test(n.textContent ?? '') })()
      return done('dossier-standings', 'dossier-standings-cannot') && done('dossier-soccer-goals', 'dossier-soccer-goals-cannot')
    }, null, { timeout: 45000 }).catch(() => {})
    await page.waitForTimeout(1500)
    const read = await page.evaluate(() => {
      const q = id => document.querySelector(`#inspector-drawer [data-testid="${id}"]`)
      const table = id => { const b = q(id); return b ? b.querySelectorAll('tr').length ? [...b.querySelectorAll('tr')].map(tr => [...tr.children].map(c => c.textContent)) : [] : null }
      return { standings: table('dossier-standings'), standingsNote: q('dossier-standings-cannot')?.textContent ?? '', goals: table('dossier-soccer-goals'), goalsNote: q('dossier-soccer-goals-cannot')?.textContent ?? '', title: document.querySelector('#inspector-drawer h2')?.textContent ?? null }
    }).catch(e => ({ error: String(e) }))
    const after = await tableEntries()
    const standings = classifyBlock({ rows: read.standings ?? null, note: read.standingsNote ?? '' }, ['Table'], 'Standings unavailable: ')
    const goals = goalsClass(classifyBlock({ rows: read.goals ?? null, note: read.goalsNote ?? '' }, GOALS_LABELS, 'Goals per game unavailable: '), read.goalsNote ?? '', pick)
    const tableRow = (read.standings ?? []).find(r => r[0] === 'Table')
    const cells = tableRow ? [tableRow[1], tableRow[2]] : null
    const oracles = {
      home: [positions(before.entries, pick.home, pick.homeTeamId)?.pos ?? null, positions(after.entries, pick.home, pick.homeTeamId)?.pos ?? null],
      away: [positions(before.entries, pick.away, pick.awayTeamId)?.pos ?? null, positions(after.entries, pick.away, pick.awayTeamId)?.pos ?? null]
    }
    const placement = standings === 'ROWS' ? placementOf(cells, oracles) : 'UNCHECKED'
    await page.close()

    // the Standings tab's pills on the Milan and Inter Milan rows, for the day of this game
    let pills = 'NA'; let pillDetail = null
    if (pair) {
      const t = await newPage({ viewport: { width: 1280, height: 1600 } })
      await t.goto(`${site}/?date=${pick.day}`, { waitUntil: 'domcontentloaded' })
      await t.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
      await t.waitForTimeout(4000)
      await t.evaluate(() => document.querySelector('[role="tab"][data-league="seriea"]')?.click()).catch(() => {})
      await t.waitForFunction(() => [...document.querySelectorAll('[data-testid="table-section"] td.tb__team')].some(c => /^(inter )?milan/i.test([...c.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent).join('').trim())), null, { timeout: 30000 }).catch(() => {})
      const tableRows = await t.evaluate(() => {
        const rows = [...document.querySelectorAll('[data-testid="table-section"] tr.tb__row')]
        if (rows.length === 0) return null
        return rows.map(tr => { const c = tr.querySelector('td.tb__team'); return { team: [...c.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent).join('').trim(), pill: c.querySelector('button.tb__tonight')?.getAttribute('data-tonight-game') ?? null } })
      }).catch(() => null)
      const slateRows = contexts.find(c => c.day === pick.day)?.rows ?? []
      pillDetail = pillCheck(tableRows, slateRows)
      pills = pillDetail === 'NO-ROWS' ? 'NO-ROWS' : Object.values(pillDetail).every(x => x.ok) ? 'OK' : 'WRONG'
      await t.close()
    }
    games.push({ ...pick, pair, drawerOpen, deepLinkOpened, standings, placement, goals, pills, pillDetail, cells, oracles, oracleStatus: { before: before.status, after: after.status }, read, requests, errors })
  }
  await browser.close()
  out.games = games
  out.deepLinks = games.map(g => ({ id: g.id, opened: g.deepLinkOpened }))
  out.verdict = verdictOf(games.map(g => ({ pair: g.pair, drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, standings: g.standings, placement: g.placement, goals: g.goals, pills: g.pills })))
  if (opts.write !== false) { mkdirSync('outbox', { recursive: true }); writeFileSync('outbox/tonight-seriea-dossier-probe-latest.json', JSON.stringify(out, null, 1) + '\n') }
  if (opts.noExit) return out
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage, perDay: out.perDay, games: games.map(g => ({ why: g.why, day: g.day, id: g.id, game: `${g.home} v ${g.away}`, drawerOpen: g.drawerOpen, deepLinkOpened: g.deepLinkOpened, standings: g.standings, placement: g.placement, cells: g.cells, oracles: g.oracles, goals: g.goals, pills: g.pills, pillDetail: g.pillDetail, standingsNote: g.read.standingsNote, goalsNote: g.read.goalsNote, requests: g.requests, errors: g.errors })) }, null, 1))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
