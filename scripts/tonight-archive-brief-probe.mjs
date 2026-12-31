// field-tonight: the Dossier's "Archive brief" block on the DEPLOYED page, in a real browser, for named finished games, at named screen sizes.
// Written 2026-12-31 for two things the session's reports listed as not verified: the 12 briefs whose quoted line the relay's deploy of that day changed
// (5 print the whole sentence, 7 print no quoted line: field-relay-nba outbox/gio-journalism-packet-twelve-2026-12-31.out), and phone widths and other browsers.
//
// Each game is opened by its own link (`/?date=D&game=ID`), ONE AT A TIME (each load reads the relay's slate and one GET /v2/gio/journalism). The probe keeps
// the answer the PAGE received and compares what the page drew with it, so "the page shows what the relay served" is read from the page's own request.
//
// Verdicts, per game and screen size. PASS: the page asked for the brief exactly once, was answered 200, drew the block with the served clauses in the served
// order, printed no quote that stops at a lone capital ("R."), kept the block inside the screen and its first sentence tappable, opened a receipt on a tap, and
// raised no page error. FAIL: any of those is false. NOT-READ: the page did not load, or no answer to the brief request was seen. Exit status 0 only for PASS.
//
// What it does NOT prove: that a brief's statements are right; any game, size or browser not named in the run; what a recap writer does with the same data.
// A phone or tablet SIZE here is an emulated screen (width, touch, pixel density) on the machine that runs the probe. WebKit here is the engine Safari uses, built
// for that machine. Neither is a real iPhone or iPad.
//
// Usage: node scripts/tonight-archive-brief-probe.mjs --self-test
//        node scripts/tonight-archive-brief-probe.mjs                       the 12 games, one size (1000 px), Chromium
//        PROBE_GAMES="2026-12-12|EPL_2026-12-12_e401878742,..."             other games (date|page game id)
//        PROBE_VIEWS="phone,small-phone,tablet,desktop,wide"                 screen sizes (see VIEWS)
//        PROBE_BROWSER=chromium|firefox|webkit   PROBE_LABEL=<name for the output files>   PROBE_SITE=<a local build>
//        PROBE_BREAK=<kind>      ON PURPOSE, on one game at one screen size. Each kind must end FAIL, and for its own reason (BREAK_REASON below): the run
//                                prints CAUGHT and exits 0 only then, so a break that was not applied, or a failure for some other reason, is itself a
//                                failed run. The record is written under the label with "-broken-<kind>" added, never over a real one. The kinds:
//                                  cut       the page's brief request is answered with the quote cut to "R."
//                                  drop      it is answered with the last sentence removed, and the page is compared with the unaltered answer
//                                  refuse    it is answered 503, and the relay is not asked
//                                  twice     the brief is asked for a second time from the page (the second ask is answered here, not by the relay)
//                                  overflow  the drawn block is made 2000 px wide
//                                  nowrap    the sentences are stopped from wrapping, so a long one runs out of the block
//                                  cover     a sheet is laid over the whole screen, so no sentence can be tapped
//                                  throw     the page raises an error
//        PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium in a Claude Code cloud container.
import { mkdirSync, renameSync, rmSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = process.env.PROBE_SITE ?? 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
// The 12 briefs that printed a quote cut at an initial before the relay's deploy of 2026-12-31, by the page's own game ids (read from the relay's slates that day).
export const TWELVE = [
  '2026-12-12|EFL Championship_2026-12-12_e401880091', '2026-12-12|EFL Championship_2026-12-12_e401880094', '2026-12-12|EFL Championship_2026-12-12_e401880095',
  '2026-12-12|EFL League One_2026-12-12_e401880065', '2026-12-12|EFL League One_2026-12-12_e401880705',
  '2026-12-06|Ligue 1_2026-12-06_e401876380', '2026-12-12|Ligue 1_2026-12-12_e401876370', '2026-12-12|Ligue 1_2026-12-12_e401876373',
  '2026-09-19|MLS_2026-09-19_e761819', '2026-12-06|NFL_2026-12-06_e401873098', '2026-12-06|NFL_2026-12-06_e401873106', '2026-12-12|Serie A_2026-12-12_e401874982',
].join(',')
export const VIEWS = {
  wide: { width: 1440, height: 1000, touch: false },
  desktop: { width: 1000, height: 1400, touch: false },
  tablet: { width: 820, height: 1180, touch: true },
  phone: { width: 390, height: 844, touch: true },
  'small-phone': { width: 360, height: 740, touch: true },
}
const QUOTE_LEAD = /FIELD noted:|the note was simple:/
// The relay's own two patterns (field-relay-nba outbox/gio-journalism-deploy-diff-2026-12-31.mjs): a quote that stops at a lone capital is a cut one, unless the
// capital is a lettered name ("Group A.", "Serie A.").
const AN_INITIAL = /(?:^|[^\p{L}\p{N}_])\p{Lu}\.$/u
const A_LETTERED_NAME = /(?:^|[^\p{L}\p{N}_])(?:Group|Serie)\s\p{Lu}\.$/u
export const endsAtLoneCapital = (q) => AN_INITIAL.test(q) && !A_LETTERED_NAME.test(q)

// The cut and drop breaks fetch the relay's answer themselves (route.fetch) in order to alter it. On the runner (run 53026402497) the copy fetched for Firefox
// came back as a zstd frame that route.fetch had not decoded (its first bytes in the log: '(', one that is not text, '/', one that is not text; zstd's magic
// number is 28 B5 2F FD), so reading it as JSON threw and the break crashed before breaking anything. WebKit's eight breaks had passed in the same step.
// The copy now asks only for gzip, deflate or br. The page's own request is untouched. Not observed: the Accept-Encoding header Firefox sent.
export const decodableEncoding = (headers) => ({ ...headers, 'accept-encoding': 'gzip, deflate, br' })

export function parseGames (text) {
  return String(text ?? '').split(',').map((s) => s.trim()).filter(Boolean).map((s) => {
    const [date, id] = s.split('|')
    if (!/^\d{4}-\d{2}-\d{2}$/.test(date ?? '') || !id) throw new Error(`a game is "date|id", got "${s}"`)
    const event = /_e(\d+)$/.exec(id)?.[1]
    if (!event) throw new Error(`a game id ends with _e<ESPN event id>, got "${id}"`)
    return { date, id, event }
  })
}
export function parseViews (text) {
  const names = String(text ?? '').split(',').map((s) => s.trim()).filter(Boolean)
  for (const n of names) if (!Object.hasOwn(VIEWS, n)) throw new Error(`no such screen size: "${n}" (one of ${Object.keys(VIEWS).join(', ')})`)
  if (names.length === 0) throw new Error('no screen size named')
  return names
}

/** The quoted words of a brief's own text: what stands between the quotation marks of the clause that introduces a quote, or null when no clause does. */
export function quotedExcerpt (clauses) {
  const clause = clauses.find((t) => QUOTE_LEAD.test(t))
  if (clause === undefined) return null
  const m = /(?:FIELD noted:|the note was simple:)\s*["\u201C](.*)["\u201D]\s*$/su.exec(clause)
  return m === null ? '' : m[1]
}
const same = (a, b) => a.length === b.length && a.every((x, i) => x === b[i])
/** What a list of drawn sentences says about the quoted line: 'none', 'whole', or 'cut' (it stops at a lone capital, or the quotation marks hold nothing). */
export function quoteState (clauses) {
  const q = quotedExcerpt(clauses)
  if (q === null) return 'none'
  return q === '' || endsAtLoneCapital(q) ? 'cut' : 'whole'
}

// One observation: see `observe` below for the fields.
export function judgeOne (o) {
  if (!o.loaded || o.status === null) return 'NOT-READ'
  if (o.askedJournalism !== 1 || o.status !== 200) return 'FAIL'
  if (!o.blockPresent || !same(o.pageClauses, o.servedClauses)) return 'FAIL'
  if (quoteState(o.pageClauses) === 'cut') return 'FAIL'
  if (!o.layout || !o.layout.blockInsideScreen || !o.layout.clausesInsideBlock || !o.layout.firstClauseTappable) return 'FAIL'
  if (!o.receiptOpensOnTap || !o.receiptInsideScreen) return 'FAIL'
  if (o.pageErrors.length > 0) return 'FAIL'
  return 'PASS'
}
export function judge (observations) {
  if (observations.length === 0) return 'NOT-READ'
  const each = observations.map(judgeOne)
  if (each.includes('FAIL')) return 'FAIL'
  if (each.includes('NOT-READ')) return 'NOT-READ'
  return 'PASS'
}
// Each break on purpose, and the one reason the run must then give. A break that fails for any other reason has not shown what it was written to show.
export const BREAK_REASON = {
  cut: 'the quoted line stops at a lone capital, or is empty',
  drop: 'the sentences drawn are not the sentences served',
  refuse: 'the relay answered 503',
  twice: 'the page asked for the brief 2 times',
  overflow: 'the block runs off the side of the screen',
  nowrap: 'a sentence runs out of the block',
  cover: 'the first sentence is covered or off screen',
  throw: '1 page error(s)',
}
export const BREAKS = Object.keys(BREAK_REASON)
/** A break on purpose is caught when it was applied, the reading failed, and the reading named the break's own reason. */
export function breakResult (kind, o) {
  const applied = o.breakApplied === true
  const caught = applied && o.verdict === 'FAIL' && o.why.includes(BREAK_REASON[kind])
  const said = caught ? 'CAUGHT, for its own reason' : !applied ? 'NOT APPLIED' : o.verdict !== 'FAIL' ? `NOT CAUGHT (the reading ended ${o.verdict})` : `FAILED FOR ANOTHER REASON (${o.why.join('; ')})`
  return { kind, applied, mustFailBecause: BREAK_REASON[kind], caught, said }
}
export const whyNot = (o) => [
  !o.loaded && 'the page did not load', o.loaded && o.status === null && 'no answer to the brief request was seen',
  o.status !== null && o.askedJournalism !== 1 && `the page asked for the brief ${o.askedJournalism} times`, o.status !== null && o.status !== 200 && `the relay answered ${o.status}`,
  o.status === 200 && !o.blockPresent && 'no Archive brief block was drawn', o.blockPresent && !same(o.pageClauses, o.servedClauses) && 'the sentences drawn are not the sentences served',
  quoteState(o.pageClauses) === 'cut' && 'the quoted line stops at a lone capital, or is empty',
  o.layout && !o.layout.blockInsideScreen && 'the block runs off the side of the screen', o.layout && !o.layout.clausesInsideBlock && 'a sentence runs out of the block',
  o.layout && !o.layout.firstClauseTappable && 'the first sentence is covered or off screen', o.blockPresent && !o.receiptOpensOnTap && 'a tap opened no receipt',
  o.receiptOpensOnTap && !o.receiptInsideScreen && 'the receipt runs off the side of the screen', o.pageErrors.length > 0 && `${o.pageErrors.length} page error(s)`,
].filter(Boolean)

function selfTest () {
  const whole = 'In Rennes\' previous outing against Toulouse on 2026-11-29, FIELD noted: "Toulouse secured a 3-2 victory over Rennes at Stadium Municipal."'
  const layout = { blockInsideScreen: true, clausesInsideBlock: true, firstClauseTappable: true }
  const good = { loaded: true, askedJournalism: 1, status: 200, blockPresent: true, servedClauses: ['A lead.', whole], pageClauses: ['A lead.', whole], layout, receiptOpensOnTap: true, receiptInsideScreen: true, pageErrors: [] }
  const noLine = { ...good, servedClauses: ['A lead.'], pageClauses: ['A lead.'] }
  const cut = 'In Preston\'s previous outing against Portsmouth on 2026-12-09, FIELD noted: "R."'
  const cases = [
    ['a whole quoted line, drawn as served', [good], 'PASS'],
    ['no quoted line served and none drawn', [noLine], 'PASS'],
    ['a quote that stops at a lone capital', [{ ...good, servedClauses: ['A lead.', cut], pageClauses: ['A lead.', cut] }], 'FAIL'],
    ['a quote lead with nothing in the quotation marks', [{ ...good, servedClauses: ['A lead.', 'FIELD noted: ""'], pageClauses: ['A lead.', 'FIELD noted: ""'] }], 'FAIL'],
    ['a sentence served and not drawn', [{ ...good, pageClauses: ['A lead.'] }], 'FAIL'],
    ['the sentences in another order', [{ ...good, pageClauses: [whole, 'A lead.'] }], 'FAIL'],
    ['the page asked twice', [{ ...good, askedJournalism: 2 }], 'FAIL'],
    ['the relay refused the game', [{ ...good, status: 404, blockPresent: false, pageClauses: [], servedClauses: [] }], 'FAIL'],
    ['answered, and no block drawn', [{ ...good, blockPresent: false, pageClauses: [] }], 'FAIL'],
    ['the block runs off the screen', [{ ...good, layout: { ...layout, blockInsideScreen: false } }], 'FAIL'],
    ['a sentence runs out of the block', [{ ...good, layout: { ...layout, clausesInsideBlock: false } }], 'FAIL'],
    ['the first sentence is covered', [{ ...good, layout: { ...layout, firstClauseTappable: false } }], 'FAIL'],
    ['a tap opens no receipt', [{ ...good, receiptOpensOnTap: false }], 'FAIL'],
    ['the receipt runs off the screen', [{ ...good, receiptInsideScreen: false }], 'FAIL'],
    ['a page error beside a good block', [{ ...good, pageErrors: ['boom'] }], 'FAIL'],
    ['a page that did not load', [good, { ...good, loaded: false }], 'NOT-READ'],
    ['no answer to the brief request seen', [{ ...good, status: null }], 'NOT-READ'],
    ['a failure is not hidden by an unread page', [{ ...good, loaded: false }, { ...good, blockPresent: false }], 'FAIL'],
    ['no game named is never a pass', [], 'NOT-READ'],
  ]
  const wrong = cases.filter(([, obs, want]) => judge(obs) !== want)
  for (const [name, obs, want] of wrong) console.log(`FAIL ${name}: got ${judge(obs)}, want ${want}`)
  const facts = [
    ['a lone capital ends a cut quote', endsAtLoneCapital('R.'), true], ['so does one after other words', endsAtLoneCapital('Lincoln City upset Stoke 2-1 as J.'), true],
    ['a lettered name is not a cut', endsAtLoneCapital('Lecce stay up in Serie A.'), false], ['nor is Group A.', endsAtLoneCapital('They top Group A.'), false],
    ['a whole sentence is not a cut', endsAtLoneCapital('Toulouse secured a 3-2 victory over Rennes at Stadium Municipal.'), false],
    ['the quoted words are read out of the clause', quotedExcerpt(['A lead.', whole]), 'Toulouse secured a 3-2 victory over Rennes at Stadium Municipal.'],
    ['no quote lead, no quoted words', quotedExcerpt(['A lead.']), null],
    ['a whole quoted line is called whole', quoteState(['A lead.', whole]), 'whole'], ['a cut one is called cut', quoteState(['A lead.', cut]), 'cut'],
    ['empty quotation marks are called cut', quoteState(['FIELD noted: ""']), 'cut'], ['no quote lead is called none', quoteState(['A lead.']), 'none'],
    ['a failing observation says why', whyNot({ ...good, askedJournalism: 2 }).join('; '), 'the page asked for the brief 2 times'],
    ['a passing observation has no reason', whyNot(good).length, 0],
    ['the default list is 12 games', parseGames(TWELVE).length, 12],
    ['a game id with a space in it is read whole', parseGames('2026-12-12|EFL League One_2026-12-12_e401880065')[0].event, '401880065'],
    ['the break path never asks for zstd', decodableEncoding({ 'accept-encoding': 'gzip, deflate, br, zstd', accept: '*/*' })['accept-encoding'], 'gzip, deflate, br'],
    ["and it keeps the request's other headers", decodableEncoding({ accept: '*/*' }).accept, '*/*'],
  ]
  const off = facts.filter(([, got, want]) => got !== want)
  for (const [name, got, want] of off) console.log(`FAIL ${name}: got ${JSON.stringify(got)}, want ${JSON.stringify(want)}`)
  // Every break's own reason must be one a reading can give, word for word, or the break could never be reported CAUGHT.
  const broken = {
    cut: { ...good, servedClauses: ['A lead.', cut], pageClauses: ['A lead.', cut] }, drop: { ...good, pageClauses: ['A lead.'] },
    refuse: { ...good, status: 503, blockPresent: false, pageClauses: [], servedClauses: [] }, twice: { ...good, askedJournalism: 2 },
    overflow: { ...good, layout: { ...layout, blockInsideScreen: false } }, nowrap: { ...good, layout: { ...layout, clausesInsideBlock: false } },
    cover: { ...good, layout: { ...layout, firstClauseTappable: false }, receiptOpensOnTap: false }, throw: { ...good, pageErrors: ['boom'] },
  }
  const seen = (kind, o, applied = true) => breakResult(kind, { ...o, breakApplied: applied, verdict: judgeOne(o), why: whyNot(o) })
  for (const kind of BREAKS) {
    if (!Object.hasOwn(broken, kind)) { console.log(`FAIL: the break "${kind}" has no self-test case`); process.exit(1) }
    const r = seen(kind, broken[kind])
    if (!r.caught) { console.log(`FAIL: the break "${kind}" is not caught for its own reason: ${r.said}`); process.exit(1) }
  }
  const outcomes = [
    ['a break that was not applied', seen('cut', broken.cut, false).said, 'NOT APPLIED'],
    ['a break the reading passed', seen('cut', good).said, 'NOT CAUGHT (the reading ended PASS)'],
    ['a break that failed for another reason', seen('cut', broken.throw).said, 'FAILED FOR ANOTHER REASON (1 page error(s))'],
    ['none of those three is reported caught', [seen('cut', broken.cut, false), seen('cut', good), seen('cut', broken.throw)].some((r) => r.caught), false],
  ]
  for (const [name, got, want] of outcomes) if (got !== want) { console.log(`FAIL ${name}: got ${JSON.stringify(got)}, want ${JSON.stringify(want)}`); process.exit(1) }
  let refused = 0
  for (const bad of ['2026-12-22', 'tonight|x', '2026-12-22|', '2026-12-22|NBA_no_event']) { try { parseGames(bad) } catch { refused++ } }
  for (const bad of ['', 'watch']) { try { parseViews(bad) } catch { refused++ } }
  if (refused !== 6) { console.log(`FAIL: ${refused} of 6 bad inputs were refused`); process.exit(1) }
  // The harness must still be able to tell the difference: a deliberately wrong expectation has to be refused.
  if (judge([good]) === 'FAIL') { console.log('FAIL: the self-test cannot tell a pass from a fail'); process.exit(1) }
  if (wrong.length > 0 || off.length > 0) process.exit(1)
  console.log(`tonight-archive-brief-probe self-test PASS (${cases.length} verdict cases, ${facts.length} facts, ${BREAKS.length} breaks each caught for its own reason, ${outcomes.length} break outcomes, 6 refused inputs)`)
}

async function observe (browser, engine, game, viewName, shot, breakKind) {
  const view = VIEWS[viewName]
  // Phone and tablet sizes are read as a touch screen at twice the pixel density, and the sentence is tapped, not clicked.
  const options = { viewport: { width: view.width, height: view.height }, hasTouch: view.touch, deviceScaleFactor: view.touch ? 2 : 1 }
  // Firefox has no mobile emulation in Playwright; the other two get it at the phone and tablet sizes.
  if (view.touch && engine !== 'firefox') options.isMobile = true
  const context = await browser.newContext(options)
  const page = await context.newPage()
  const url = `${SITE}/?date=${game.date}&game=${encodeURIComponent(game.id)}`
  const o = {
    date: game.date, gameId: game.id, event: game.event, view: viewName, screen: `${view.width}x${view.height}`, url, loaded: false, askedJournalism: 0, status: null,
    servedClauses: [], servedQuotedLine: null, dossierOpen: false, blockPresent: false, kicker: null, pageClauses: [], pageQuotedLine: null, quotedWords: null,
    layout: null, pageScrollsSideways: null, opened: view.touch ? 'tap' : 'click', receiptOpensOnTap: false, receiptInsideScreen: false, pageErrors: [], screenshot: null,
  }
  if (breakKind) o.breakApplied = false
  const isBrief = (u) => u.origin === RELAY && u.pathname === '/v2/gio/journalism' && u.searchParams.get('event') === game.event
  page.on('pageerror', (e) => o.pageErrors.push(String(e).slice(0, 200)))
  let briefUrl = null
  page.on('request', (r) => { if (isBrief(new URL(r.url()))) { o.askedJournalism++; briefUrl = r.url() } })
  let served = null
  if (breakKind === 'refuse') await page.route((u) => isBrief(u), (route) => { o.breakApplied = true; return route.fulfill({ status: 503, json: { ok: false, error: 'refused on purpose by the probe' } }) })
  if (breakKind === 'twice') { let n = 0; await page.route((u) => isBrief(u), (route) => (++n === 1 ? route.continue() : route.fulfill({ status: 200, json: {} }))) }
  if (breakKind === 'cut' || breakKind === 'drop') {
    await page.route((u) => isBrief(u), async (route) => {
      const real = await route.fetch({ headers: decodableEncoding(route.request().headers()) })
      const body = await real.json()
      o.status = real.status()
      const altered = JSON.parse(JSON.stringify(body))
      const clauses = altered?.brief?.clauses
      if (breakKind === 'cut') {
        // Needs a game whose brief prints a quoted line; with none, nothing is altered and the run says NOT APPLIED.
        const c = Array.isArray(clauses) ? clauses.find((x) => QUOTE_LEAD.test(x.text)) : undefined
        if (c) {
          const before = c.text
          c.text = c.text.replace(/(FIELD noted:|the note was simple:)\s*["\u201C].*["\u201D]\s*$/su, '$1 "R."')
          o.breakApplied = c.text !== before
        }
        served = altered
      } else {
        if (Array.isArray(clauses) && clauses.length > 0) { altered.brief.clauses = clauses.slice(0, -1); o.breakApplied = true }
        served = body
      }
      await route.fulfill({ response: real, json: altered })
    })
  }
  // Set up before the page loads, so an answer that arrives early is not missed.
  const briefAnswer = page.waitForResponse((r) => isBrief(new URL(r.url())), { timeout: 75000 }).catch(() => null)
  try {
    await page.goto(url, { waitUntil: 'load', timeout: 60000 })
    o.loaded = true
    const answer = await briefAnswer
    if (answer !== null) {
      o.status = answer.status()
      if (breakKind !== 'cut' && breakKind !== 'drop') served = await answer.json().catch(() => null)
    }
    await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 30000 }).catch(() => {})
    await page.waitForLoadState('networkidle', { timeout: 30000 }).catch(() => {})
    await page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 15000 }).catch(() => {})
    // The page redraws the Dossier as its later reads arrive: give it a moment, then read.
    await page.waitForTimeout(800)
    if (breakKind === 'overflow') { await page.addStyleTag({ content: '#inspector-drawer [data-testid="dossier-gio-journalism"]{width:2000px !important;max-width:none !important}' }); o.breakApplied = true }
    if (breakKind === 'nowrap') { await page.addStyleTag({ content: '#inspector-drawer [data-testid="dossier-gio-journalism"] button.dossier__claim{white-space:nowrap !important}' }); o.breakApplied = true }
    if (breakKind === 'twice' && briefUrl !== null) { await page.evaluate((u) => fetch(u).then(() => {}, () => {}), briefUrl); o.breakApplied = true }
    if (breakKind === 'throw') { await page.evaluate(() => { setTimeout(() => { throw new Error('thrown on purpose by the probe') }, 0) }); await page.waitForTimeout(200); o.breakApplied = true }
    if (breakKind === 'cover') { await page.evaluate(() => { const sheet = document.createElement('div'); sheet.style.cssText = 'position:fixed;inset:0;z-index:2147483647;background:rgba(0,0,0,.2)'; document.body.appendChild(sheet) }); o.breakApplied = true }
    const read = () => page.evaluate(() => {
      const d = document.querySelector('#inspector-drawer')
      const b = d?.querySelector('[data-testid="dossier-gio-journalism"]')
      const para = b ? [...b.children].find((x) => x.matches('p.dossier__claims')) : null
      const buttons = para ? [...para.querySelectorAll('button.dossier__claim')] : []
      const box = (el) => { const r = el.getBoundingClientRect(); return { left: r.left, right: r.right, top: r.top, bottom: r.bottom } }
      const receipt = b ? [...b.children].flatMap((x) => (x.matches('[data-testid="claim-receipt"]') ? [x] : [...x.querySelectorAll(':scope > [data-testid="claim-receipt"]')]))[0] ?? null : null
      return {
        dossierOpen: !!d && !d.hasAttribute('hidden'), blockPresent: !!b, kicker: b?.querySelector('.dossier__kicker')?.textContent ?? null,
        clauses: buttons.map((x) => x.textContent), screenW: document.documentElement.clientWidth, docW: document.documentElement.scrollWidth,
        block: b ? box(b) : null, buttons: buttons.map(box), receipt: receipt ? box(receipt) : null,
      }
    })
    let dom = await read()
    o.dossierOpen = dom.dossierOpen; o.blockPresent = dom.blockPresent; o.kicker = dom.kicker; o.pageClauses = dom.clauses
    o.pageScrollsSideways = dom.docW > dom.screenW + 1
    if (served?.brief?.clauses) { o.servedClauses = served.brief.clauses.map((c) => c.text); o.servedQuotedLine = quoteState(o.servedClauses) }
    if (dom.blockPresent) {
      const q = quotedExcerpt(o.pageClauses)
      o.pageQuotedLine = quoteState(o.pageClauses)
      o.quotedWords = q === null ? null : { length: q.length, start: q.slice(0, 60), end: q.slice(-60) }
      const first = page.locator('#inspector-drawer [data-testid="dossier-gio-journalism"] > p.dossier__claims button.dossier__claim').first()
      await first.scrollIntoViewIfNeeded({ timeout: 5000 }).catch(() => {})
      dom = await read()
      const tappable = dom.buttons.length > 0 && await page.evaluate(() => {
        const btn = document.querySelector('#inspector-drawer [data-testid="dossier-gio-journalism"] > p.dossier__claims button.dossier__claim')
        const r = btn.getClientRects()[0]
        if (!r) return false
        const at = document.elementFromPoint(r.left + Math.min(12, r.width / 2), r.top + r.height / 2)
        return at === btn || btn.contains(at)
      })
      o.layout = {
        screenWidth: dom.screenW, blockLeft: Math.round(dom.block.left), blockRight: Math.round(dom.block.right),
        widestSentenceRight: Math.round(Math.max(...dom.buttons.map((r) => r.right), dom.block.left)),
        blockInsideScreen: dom.block.left >= -1 && dom.block.right <= dom.screenW + 1,
        clausesInsideBlock: dom.buttons.every((r) => r.left >= dom.block.left - 1 && r.right <= dom.block.right + 1),
        firstClauseTappable: tappable,
      }
      await (view.touch ? first.tap({ timeout: 5000 }) : first.click({ timeout: 5000 })).catch(() => {})
      await page.waitForTimeout(400)
      const after = await read()
      o.receiptOpensOnTap = after.receipt !== null
      o.receiptInsideScreen = after.receipt !== null && after.receipt.left >= -1 && after.receipt.right <= after.screenW + 1
      if (shot) {
        await page.locator('#inspector-drawer [data-testid="dossier-gio-journalism"]').scrollIntoViewIfNeeded({ timeout: 5000 }).catch(() => {})
        await page.screenshot({ path: shot })
        o.screenshot = shot
      }
    }
  } catch (e) {
    o.error = String(e).slice(0, 300)
  }
  o.verdict = judgeOne(o)
  o.why = whyNot(o)
  await context.close()
  return o
}

export async function probe () {
  const engine = process.env.PROBE_BROWSER || 'chromium'
  if (!['chromium', 'firefox', 'webkit'].includes(engine)) throw new Error(`PROBE_BROWSER is chromium, firefox or webkit, not "${engine}"`)
  const breakKind = process.env.PROBE_BREAK || ''
  if (breakKind !== '' && !BREAKS.includes(breakKind)) throw new Error(`PROBE_BREAK is one of ${BREAKS.join(', ')}, not "${breakKind}"`)
  const games = parseGames(process.env.PROBE_GAMES || TWELVE)
  const views = parseViews(process.env.PROBE_VIEWS || 'desktop')
  if (breakKind && (games.length !== 1 || views.length !== 1)) throw new Error('a break on purpose is run on one game at one screen size')
  const label = (process.env.PROBE_LABEL || `${engine}-${views.join('+')}`) + (breakKind ? `-broken-${breakKind}` : '')
  if (!/^[A-Za-z0-9._+-]+$/.test(label)) throw new Error(`a label is letters, digits, dot, plus, dash and underscore, got "${label}"`)
  const pw = await import('playwright')
  const browser = await pw[engine].launch(engine === 'chromium' && process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const browserVersion = browser.version()
  mkdirSync('outbox', { recursive: true })
  const observations = []
  const kept = {}
  for (const view of views) {
    for (const game of games) {
      // ONE picture per screen size, taken after the reading: the first game that prints a quoted line, or the first game drawn if none does. A break on
      // purpose keeps no picture.
      const o = await observe(browser, engine, game, view, breakKind ? null : `outbox/tonight-archive-brief-probe-${label}-${view}-pending.png`, breakKind)
      if (o.screenshot) {
        const final = `outbox/tonight-archive-brief-probe-${label}-${view}.png`
        const quoted = o.pageQuotedLine === 'whole'
        if (!kept[view] || (quoted && !kept[view].quoted)) {
          if (kept[view]) kept[view].of.screenshot = null
          renameSync(o.screenshot, final); o.screenshot = final; kept[view] = { quoted, of: o }
        } else { rmSync(o.screenshot, { force: true }); o.screenshot = null }
      }
      observations.push(o)
      console.log(`  ${o.verdict.padEnd(8)} ${view.padEnd(11)} ${game.id}: asked ${o.askedJournalism}, ${o.status ?? 'no answer'}, ${o.pageClauses.length} of ${o.servedClauses.length} sentences drawn, quoted line ${o.pageQuotedLine === null ? 'not read' : o.pageQuotedLine === 'none' ? 'none' : `${o.pageQuotedLine.toUpperCase()} (${o.quotedWords.length} characters)`}${o.why.length ? ` · ${o.why.join('; ')}` : ''}${o.error ? ` · ${o.error}` : ''}`)
      await new Promise((r) => setTimeout(r, 1500))
    }
  }
  await browser.close()
  let version = null
  try { version = (await (await fetch(`${SITE}/version.txt`)).text()).trim().slice(0, 60) } catch {}
  const read = observations.filter((o) => o.verdict !== 'NOT-READ')
  const out = {
    generated_at: new Date().toISOString(), site: SITE, deployed_version: version, browser: engine, browser_version: browserVersion, broken_on_purpose: breakKind || null,
    coverage: `checked ${observations.length} page loads: ${games.length} game(s) at ${views.length} screen size(s) (${views.map((v) => `${v} ${VIEWS[v].width}x${VIEWS[v].height}`).join(', ')}) in ${engine} ${browserVersion}`,
    verdict: judge(observations),
    ...(breakKind ? { break: breakResult(breakKind, observations[0]) } : {}),
    counts: {
      passed: observations.filter((o) => o.verdict === 'PASS').length, failed: observations.filter((o) => o.verdict === 'FAIL').length, notRead: observations.length - read.length,
      printAWholeQuotedLine: read.filter((o) => o.pageQuotedLine === 'whole').length, printACutQuotedLine: read.filter((o) => o.pageQuotedLine === 'cut').length,
      printNoQuotedLine: read.filter((o) => o.pageQuotedLine === 'none').length, quotedLineNotRead: read.filter((o) => o.pageQuotedLine === null).length,
      pageScrollsSideways: read.filter((o) => o.pageScrollsSideways === true).length,
    },
    observations,
  }
  writeFileSync(`outbox/tonight-archive-brief-probe-${label}.json`, JSON.stringify(out, null, 1) + '\n')
  console.log(`${out.verdict} · ${out.coverage} · deployed ${version}`)
  console.log(`  ${out.counts.passed} passed, ${out.counts.failed} failed, ${out.counts.notRead} not read; ${out.counts.printAWholeQuotedLine} print a whole quoted line, ${out.counts.printACutQuotedLine} a cut one, ${out.counts.printNoQuotedLine} none (${out.counts.quotedLineNotRead} with no block to read); the page scrolls sideways in ${out.counts.pageScrollsSideways}`)
  if (breakKind) console.log(`BREAK ${breakKind}: ${out.break.said}`)
  return out
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else {
    const out = await probe()
    // A real reading exits 0 only for PASS. A break on purpose exits 0 only when it was caught for its own reason.
    process.exit((out.break ? out.break.caught : out.verdict === 'PASS') ? 0 : 1)
  }
}
