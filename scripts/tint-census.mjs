// A census of team-colour tints on the DEPLOYED page, per sport (owner, 2026-12-08: "We want teams colors (colours) to be displayed as much as possible").
//
// WHY IT EXISTS. The tint rules are exercised on one sport at a time (the CBB arm of tonight-deployed-probe.mjs), so how much of the whole page is plain, and in which sports, was not
// measured: every statement about it was a reading of the code. This reads the page itself, in a real browser, and counts what rendered. It is a MEASUREMENT, not a check: it has no
// PASS and no FAIL about the page. The one verdict is whether it READ anything (NO-CARDS exits 1, because an empty census must never look like a result).
//
// WHAT IT READS (nothing is mocked): every `.desk-card` under `section[data-sport]`: its `data-game-id`, its `.desk-card__teams` text and each `.desk-card__team` span with the
// `data-tint-light` and `data-tint-dark` the page put there. The tint is the page's own (`Scoreboard.teamsNode` -> `Palette.choosePair`); this script computes none.
//
// WHAT IT DOES NOT READ: why a plain card is plain. That is a function of the colours the page was given, which are not on the DOM. A plain card's two names are recorded so the cause
// can be worked out afterwards against the same registries (`TeamColours`) and the relay's board, as a separate step with its own artifact.
//
// COVERAGE IS PRINTED WITH THE RESULT (Rule 91): the number of cards and sections it read, and the slate date the page states, are in the output and in the committed record.
//
// Usage: URL=https://field-tonight.jeffunglesbee.workers.dev node scripts/tint-census.mjs     (writes outbox/tint-census-latest.json)
//        node scripts/tint-census.mjs --self-test
import { writeFileSync } from 'node:fs'

const URL = process.env.URL ?? 'https://field-tonight.jeffunglesbee.workers.dev'
// An optional day (CENSUS_DATE=YYYY-MM-DD): the page's own `?date=` reads that day's slate from the relay, so a day with a fixture the live slate does not have today (the FA Cup's round two,
// 2026-12-04..07) can be measured without waiting for it. Nothing but a plain date is passed on: anything else is NOT a request for a day and the census reads today's slate, which its record says.
export const dayOf = raw => (typeof raw === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(raw.trim()) ? raw.trim() : null)
const DAY = dayOf(process.env.CENSUS_DATE)
// A dated read has a record of its own, so it does not overwrite the latest read of today's slate.
const OUT = DAY ? `outbox/tint-census-${DAY}.json` : 'outbox/tint-census-latest.json'

// The separators `Desk.matchupParts` puts between two sides: ` @ ` (away at home), ` v ` (home versus away, the AFL's and the EFL's own), ` vs ` (no convention known). A single line
// (`SingleLine`, a golf event) uses ` · ` and is not two-sided.
export const SEPARATOR = / (?:@|vs|v) /

export const sidesOf = text => (typeof text === 'string' && text !== '' ? text.split(SEPARATOR) : [])

// One card's state, from what the page drew.
//   TINTED       both names carry a tint (the page's both-or-neither rule: `Scoreboard.teamsNode`)
//   LONE-TINT    exactly one name carries a tint: a defect against that rule, named rather than counted as either
//   MALFORMED    more than two tinted names
//   PLAIN        two sides, neither tinted
//   SINGLE-LINE  not two sides (a golf event): there is no team colour to show
//   NO-TEAMS     the card has no teams node at all
export const cardState = ({ teams, spans }) => {
  if (teams === null || teams === undefined || teams === '') return 'NO-TEAMS'
  const n = Array.isArray(spans) ? spans.length : 0
  if (n === 2) return 'TINTED'
  if (n === 1) return 'LONE-TINT'
  if (n > 2) return 'MALFORMED'
  return sidesOf(teams).length === 2 ? 'PLAIN' : 'SINGLE-LINE'
}

export const STATES = ['TINTED', 'PLAIN', 'LONE-TINT', 'MALFORMED', 'SINGLE-LINE', 'NO-TEAMS']

const zeroCounts = () => Object.fromEntries(STATES.map(s => [s, 0]))

// Per-sport and overall counts, and the plain two-sided cards by name. `twoSided` is the denominator of the share: the cards that HAVE two team colours to show.
export const summarise = cards => {
  const bySport = {}
  const plain = []
  const total = zeroCounts()
  for (const c of cards) {
    const sport = c.sport ?? '(no section)'
    const st = cardState(c)
    bySport[sport] ??= { cards: 0, ...zeroCounts() }
    bySport[sport].cards += 1
    bySport[sport][st] += 1
    total[st] += 1
    if (st === 'PLAIN' || st === 'LONE-TINT') plain.push({ sport, gameId: c.gameId ?? null, teams: c.teams })
  }
  for (const v of Object.values(bySport)) { v.twoSided = v.TINTED + v.PLAIN + v['LONE-TINT'] + v.MALFORMED }
  const twoSided = total.TINTED + total.PLAIN + total['LONE-TINT'] + total.MALFORMED
  return { cards: cards.length, sections: Object.keys(bySport).length, twoSided, total, bySport, plain }
}

export const NO_CARDS = 'NO-CARDS'
export const verdictOf = summary => (summary.cards > 0 ? 'READ' : NO_CARDS)

export const percent = (num, den) => (den > 0 ? Math.round((1000 * num) / den) / 10 : null)

export const lineOf = (sport, v) =>
  `${sport.padEnd(34)} cards ${String(v.cards).padStart(3)}   two-sided ${String(v.twoSided).padStart(3)}   tinted ${String(v.TINTED).padStart(3)}   plain ${String(v.PLAIN).padStart(3)}` +
  `   lone ${v['LONE-TINT']}   share tinted ${v.twoSided > 0 ? percent(v.TINTED, v.twoSided) + '%' : 'n/a'}`

const selfTest = () => {
  let failed = 0
  const eq = (name, got, want) => {
    const ok = JSON.stringify(got) === JSON.stringify(want)
    if (!ok) { failed += 1; console.error(`FAIL: ${name}\n  got  ${JSON.stringify(got)}\n  want ${JSON.stringify(want)}`) }
  }
  const span = (text, light = '#111111', dark = '#eeeeee') => ({ text, light, dark })
  eq('sides: away at home', sidesOf('Duke @ Florida'), ['Duke', 'Florida'])
  eq('sides: home v away', sidesOf('Collingwood v Hawthorn'), ['Collingwood', 'Hawthorn'])
  eq('sides: no convention', sidesOf('Union Berlin vs Frankfurt'), ['Union Berlin', 'Frankfurt'])
  eq('sides: a single line is one piece', sidesOf('BMW Championship · R4'), ['BMW Championship · R4'])
  eq('sides: a name that contains a v but no spaced separator stays whole', sidesOf('Vermont'), ['Vermont'])
  eq('sides: a team named with a spaced v inside is not split by a bare v', sidesOf('Cal Poly'), ['Cal Poly'])
  eq('sides: empty and non-text are no sides', [sidesOf(''), sidesOf(null), sidesOf(undefined), sidesOf(7)], [[], [], [], []])
  eq('state: two tinted names', cardState({ teams: 'Duke @ Florida', spans: [span('Duke'), span('Florida')] }), 'TINTED')
  eq('state: two sides, no tint', cardState({ teams: 'Duke @ Florida', spans: [] }), 'PLAIN')
  eq('state: spans absent is the same as none', cardState({ teams: 'Duke @ Florida' }), 'PLAIN')
  eq('state: one tinted name is named, not counted as tinted', cardState({ teams: 'Duke @ Florida', spans: [span('Duke')] }), 'LONE-TINT')
  eq('state: three tinted names are malformed', cardState({ teams: 'Duke @ Florida', spans: [span('a'), span('b'), span('c')] }), 'MALFORMED')
  eq('state: a golf line is a single line', cardState({ teams: 'BMW Championship · R4', spans: [] }), 'SINGLE-LINE')
  eq('state: no teams text is NO-TEAMS', [cardState({ teams: '', spans: [] }), cardState({ teams: null, spans: [] }), cardState({ spans: [] })], ['NO-TEAMS', 'NO-TEAMS', 'NO-TEAMS'])
  const cards = [
    { sport: 'CBB', gameId: 'CBB_1', teams: 'A @ B', spans: [span('A'), span('B')] },
    { sport: 'CBB', gameId: 'CBB_2', teams: 'C @ D', spans: [] },
    { sport: 'CBB', gameId: 'CBB_3', teams: 'E @ F', spans: [span('E')] },
    { sport: 'EPL', gameId: 'EPL_1', teams: 'G v H', spans: [span('G'), span('H')] },
    { sport: 'PGA Tour', gameId: 'PGA_1', teams: 'Event · R1', spans: [] },
  ]
  const s = summarise(cards)
  eq('summary: card and section counts', [s.cards, s.sections], [5, 3])
  eq('summary: two-sided is the denominator (a golf line is not in it)', s.twoSided, 4)
  eq('summary: overall states', s.total, { TINTED: 2, PLAIN: 1, 'LONE-TINT': 1, MALFORMED: 0, 'SINGLE-LINE': 1, 'NO-TEAMS': 0 })
  eq('summary: CBB row', s.bySport.CBB, { cards: 3, TINTED: 1, PLAIN: 1, 'LONE-TINT': 1, MALFORMED: 0, 'SINGLE-LINE': 0, 'NO-TEAMS': 0, twoSided: 3 })
  eq('summary: the golf row has no two-sided card', s.bySport['PGA Tour'].twoSided, 0)
  eq('summary: plain and lone cards are listed by name, tinted ones are not', s.plain.map(p => p.gameId), ['CBB_2', 'CBB_3'])
  eq('summary: a card with no section is kept under a named bucket', Object.keys(summarise([{ teams: 'A @ B', spans: [] }]).bySport), ['(no section)'])
  eq('verdict: cards read is READ', verdictOf(s), 'READ')
  eq('verdict: no cards is NO-CARDS, never a result', verdictOf(summarise([])), 'NO-CARDS')
  eq('percent: rounds to one decimal', percent(2, 3), 66.7)
  eq('percent: an empty denominator is null, not 0', percent(0, 0), null)
  eq('day: a plain date is a request for that day', dayOf('2026-12-06'), '2026-12-06')
  eq('day: surrounding white space (a trigger file) is trimmed', dayOf('2026-12-06\n'), '2026-12-06')
  eq('day: nothing, an empty string and a non-string are no request', [dayOf(undefined), dayOf(''), dayOf(null), dayOf(20261206)], [null, null, null, null])
  eq('day: anything but a plain date is no request (nothing is passed on to the URL)', [dayOf('2026-12-06&x=1'), dayOf('today'), dayOf('2026-12-6'), dayOf('x2026-12-06')], [null, null, null, null])
  eq('line: states the share against the two-sided denominator', lineOf('CBB', s.bySport.CBB), 'CBB' + ' '.repeat(32) + 'cards   3   two-sided   3   tinted   1   plain   1   lone 1   share tinted 33.3%')
  eq('line: a sport with no two-sided card says n/a', lineOf('PGA Tour', s.bySport['PGA Tour']).endsWith('share tinted n/a'), true)
  if (failed) { console.error(`${failed} self-test failure(s)`); process.exit(1) }
  console.log('tint-census self-test: ok')
}

const main = async () => {
  const { chromium } = await import('playwright')
  const browser = await chromium.launch()
  const page = await browser.newPage({ viewport: { width: 1000, height: 900 } })
  const errs = []
  page.on('pageerror', e => errs.push(String(e)))
  await page.goto(URL + (DAY ? `/?date=${DAY}` : '/'), { waitUntil: 'load', timeout: 60000 })
  await page.waitForFunction(() => { const s = document.getElementById('decode-status'); return s && s.getAttribute('data-state') !== null }, null, { timeout: 45000 }).catch(() => {})
  const slate = await page.$eval('#decode-status', e => ({ text: e.textContent, state: e.getAttribute('data-state') })).catch(() => ({ text: null, state: null }))
  await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
  const cards = await page.$$eval('section[data-sport]', ss => ss.flatMap(sec => [...sec.querySelectorAll('.desk-card')].map(c => ({
    sport: sec.getAttribute('data-sport'),
    gameId: c.getAttribute('data-game-id'),
    teams: (c.querySelector('.desk-card__teams') || {}).textContent ?? null,
    spans: [...c.querySelectorAll('.desk-card__teams .desk-card__team')].map(x => ({ text: x.textContent, light: x.getAttribute('data-tint-light'), dark: x.getAttribute('data-tint-dark') })),
  }))))
  await browser.close()
  const summary = summarise(cards)
  const verdict = verdictOf(summary)
  const slateDate = (String(slate.text ?? '').match(/ for (\d{4}-\d{2}-\d{2})/) ?? [])[1] ?? null
  const record = {
    generated_at: new Date().toISOString(), page: URL, requestedDay: DAY, slateDate, slateText: slate.text, slateState: slate.state, verdict,
    coverage: `read ${summary.cards} card(s) in ${summary.sections} sport section(s) on the page's slate for ${slateDate ?? 'an unstated date'}; ${summary.twoSided} are two-sided (the share's denominator)`,
    pageErrors: errs, ...summary,
  }
  writeFileSync(OUT, JSON.stringify(record, null, 2) + '\n')
  console.log(`tint census of ${URL}: ${record.coverage}`)
  for (const [sport, v] of Object.entries(summary.bySport)) console.log(lineOf(sport, v))
  console.log(`ALL`.padEnd(34) + ` cards ${summary.cards}   two-sided ${summary.twoSided}   tinted ${summary.total.TINTED}   plain ${summary.total.PLAIN}   lone ${summary.total['LONE-TINT']}   share tinted ${percent(summary.total.TINTED, summary.twoSided) ?? 'n/a'}%`)
  for (const p of summary.plain) console.log(`  plain/lone: ${p.sport} ${p.gameId} ${p.teams}`)
  console.log(`verdict: ${verdict}`)
  process.exit(verdict === 'READ' ? 0 : 1)
}

if (process.argv.includes('--self-test')) selfTest()
else main().catch(e => { console.error(e); process.exit(1) })
