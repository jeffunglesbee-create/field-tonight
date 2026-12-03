// field-tonight: does the DEPLOYED page's own live poll update a live college-basketball card's score, with nobody touching the page?
// Read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). It closes the second half of the STAGED item in
// outbox/cc-session-2026-12-02-cbb.md ("the live poll updating the score"); the first half, a card naming H1, H2 or OT as the relay sent it, is what tonight-slate-probe reads.
//
// What the page does (src/Program.fs `startLivePoll`, src/LiveScore.fs `LivePollMs`): once a minute, while the tab is visible and a CBB card is inside its live window, it asks the relay's
// `/v2/games?sport=cbb&date=<ET day>` and merges the answer into the cards (`CardHandle.MergeReading`). Nothing is pushed to it, and nothing else on the page changes a card's score.
// What this probe does: opens the page once, reads every CBB card, waits (no reload, no click, no input), reads every CBB card again, and counts the board requests the PAGE made in between.
//
// PASS needs all four: no reload between the reads; a card in play at the first read (its note names H1, H2 or an overtime period); a board request inside the window answered 200; and a card that was
// in play at the first read showing a different score at the second. Every other outcome is a named non-pass (VERDICTS) and exits 1. A clock that moved with every score unchanged is NO-SCORE-CHANGE,
// not a pass; a change with no answered request in the window is CHANGED-WITHOUT-ANSWER, because then the poll did not do it.
//
// Usage: node scripts/tonight-poll-probe.mjs [--watch <seconds>] [--date <YYYY-MM-DD>]   (default watch: two poll periods and 15 s; default date: today in New York)
//        node scripts/tonight-poll-probe.mjs --self-test
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const MANIFEST = 'outbox/tonight-poll-probe-latest.json'
const DASH = '–'

/** The relay's CBB period labels, as tonight-slate-probe reads them: a card in play says `H1 12:31`, `H2 5:08` or `OT 3:02`. Not `Half time`, `Full time`, `Game over`, `live updates stopped` or `live score unavailable`. */
export const CLOCK = /\b(H1|H2|OT\d?)\b/
/** `Scoreboard.scoreText` writes `%d–%d` (an en dash) for a game in play, and an em dash before any reading. */
export const SCORE = new RegExp(`^\\d+${DASH}\\d+$`)
export const VERDICTS = ['PASS', 'RELOADED', 'NO-CBB-CARDS', 'NO-LIVE-CARDS', 'NO-REQUEST', 'NO-ANSWER', 'CHANGED-WITHOUT-ANSWER', 'NO-SCORE-CHANGE']

/** The poll period, read from the page's own source (`[<Literal>] let LivePollMs = 60000` in src/LiveScore.fs). Throws when the literal is not there: a probe that guessed the period would blame the page for a watch that was too short. */
export const pollMsOf = source => {
  const m = String(source).match(/\[<Literal>\]\s*let LivePollMs = (\d+)\b/)
  if (!m) throw new Error('the LivePollMs literal was not found in src/LiveScore.fs: the probe cannot know the poll period')
  return Number(m[1])
}
/** Shortest watch that can hold one tick: one period, and 30 s for the request and the timer's jitter. */
export const minWatchMs = pollMs => pollMs + 30000
/** Default watch: two ticks inside the window, and 15 s of margin after the second. */
export const defaultWatchMs = pollMs => 2 * pollMs + 15000
export const exitCodeOf = verdict => (verdict === 'PASS' ? 0 : 1)

/** The verdict. Pure.
 *  `before` and `after` are the two reads ({ id, score, status, live } per CBB card, in page order); `requests` the page's board requests for `sport=cbb` ({ atMs, status }, atMs counted from the first read, so negative before it);
 *  `watchMs` the MEASURED time between the reads; `reloads` how many times the main frame navigated between them. Cards are matched by id, never by position. */
export const judgePoll = ({ before, after, requests, watchMs, reloads }) => {
  const first = before ?? []
  const byId = new Map((after ?? []).map(c => [c.id, c]))
  const inPlay = first.filter(c => CLOCK.test(c.live))
  const matched = inPlay.map(a => ({ a, b: byId.get(a.id) })).filter(p => p.b !== undefined)
  const scoreChanged = matched.filter(({ a, b }) => SCORE.test(a.score) && SCORE.test(b.score) && a.score !== b.score)
  const clockChanged = matched.filter(({ a, b }) => a.live !== b.live)
  const inWindow = (requests ?? []).filter(r => r.atMs > 0 && r.atMs <= watchMs)
  const answered = inWindow.filter(r => r.status === 200)
  const changed = scoreChanged.length + clockChanged.length
  const verdict = (() => {
    if (reloads !== 0) return 'RELOADED'
    if (first.length === 0) return 'NO-CBB-CARDS'
    if (inPlay.length === 0) return 'NO-LIVE-CARDS'
    if (answered.length === 0 && changed > 0) return 'CHANGED-WITHOUT-ANSWER'
    if (answered.length === 0 && inWindow.length === 0) return 'NO-REQUEST'
    if (answered.length === 0) return 'NO-ANSWER'
    if (scoreChanged.length === 0) return 'NO-SCORE-CHANGE'
    return 'PASS'
  })()
  return {
    verdict,
    counts: { cards: first.length, inPlayAtFirstRead: inPlay.length, matchedAtSecondRead: matched.length, scoreChanged: scoreChanged.length, clockChanged: clockChanged.length, requestsInWindow: inWindow.length, answered200: answered.length, reloads },
    changes: matched.filter(({ a, b }) => a.score !== b.score || a.live !== b.live).map(({ a, b }) => ({ id: a.id, score: [a.score, b.score], live: [a.live, b.live] })),
  }
}

// ── the browser half (not run by --self-test) ────────────────────────────────────────────────────────────────────────────────────────────────
// Evaluated INSIDE the page. The selectors are the ones src/Scoreboard.fs writes (`data-game-id`, `.desk-card__score`, `.desk-card__status`, `.desk-card__live`) and the group tonight-slate-probe finds by `data-sport="CBB"`.
const readCbbCards = () => {
  const g = [...document.querySelectorAll('.sport-group')].find(s => s.getAttribute('data-sport') === 'CBB')
  const text = (c, sel) => (c.querySelector(sel)?.textContent ?? '').trim()
  return (g ? [...g.querySelectorAll('.desk-card')] : []).map(c => ({ id: c.getAttribute('data-game-id'), score: text(c, '.desk-card__score'), status: text(c, '.desk-card__status'), live: text(c, '.desk-card__live') }))
}

export const observe = async ({ site, date, watchMs }) => {
  const { chromium } = await import('playwright')
  // PW_CHROMIUM_EXECUTABLE: as scripts/render-check.mjs: a browser binary to use instead of the one Playwright installed (the authoring sandbox ships a different Chromium build than this repo's pinned Playwright expects). Unset on a runner.
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  try {
    const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const path = u => u.replace(/^https?:\/\/[^/]+/, '')
    const failed = []; page.on('requestfailed', r => { if (/\/v2\/games\?/.test(r.url())) failed.push({ url: path(r.url()), why: r.failure()?.errorText ?? null }) })
    let navs = 0; page.on('framenavigated', f => { if (f === page.mainFrame()) navs++ })
    const board = []; page.on('response', r => { if (/\/v2\/games\?/.test(r.url())) board.push({ at: Date.now(), status: r.status(), url: path(r.url()) }) })
    await page.goto(`${site}/?date=${date}`, { waitUntil: 'networkidle' })
    await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
    // The page ticks once at start and then once a period. Wait (up to 20 s) for a CBB card to say it is in play, so the first read comes AFTER the first answer was merged; take the read either way.
    await page.waitForFunction(src => { const g = [...document.querySelectorAll('.sport-group')].find(s => s.getAttribute('data-sport') === 'CBB'); return !!g && [...g.querySelectorAll('.desk-card__live')].some(n => new RegExp(src).test(n.textContent ?? '')) }, CLOCK.source, { timeout: 20000 }).catch(() => {})
    const before = await page.evaluate(readCbbCards)
    const tA = Date.now(), navsAtA = navs
    await page.waitForTimeout(watchMs)
    const after = await page.evaluate(readCbbCards)
    const tB = Date.now()
    const asked = board.map(b => ({ atMs: b.at - tA, status: b.status, url: b.url }))
    return { before, after, requests: asked.filter(b => /[?&]sport=cbb(&|$)/.test(b.url)), allBoardRequests: asked, watchMs: tB - tA, reloads: navs - navsAtA, errors, failed }
  } finally { await browser.close() }
}

const main = async () => {
  const arg = name => { const i = process.argv.indexOf(name); return i > 0 ? process.argv[i + 1] : undefined }
  const pollMs = pollMsOf(readFileSync('src/LiveScore.fs', 'utf8'))
  const watchMs = arg('--watch') === undefined ? defaultWatchMs(pollMs) : Number(arg('--watch')) * 1000
  if (!(watchMs >= minWatchMs(pollMs))) { console.error(`--watch ${arg('--watch')} is shorter than one poll period (${pollMs / 1000} s) and a 30 s margin: the window could not hold a tick`); process.exit(2) }
  const date = arg('--date') ?? new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(new Date())
  if (!/^\d{4}-\d{2}-\d{2}$/.test(date)) { console.error(`--date must be YYYY-MM-DD, got ${date}`); process.exit(2) }
  const probedAt = new Date().toISOString()
  const obs = await observe({ site: SITE, date, watchMs })
  const { verdict, counts, changes } = judgePoll(obs)
  const siteVersion = (await fetch(`${SITE}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  const c = counts
  const manifest = {
    probedAt, siteVersion, date, pollMs, watchMsAsked: watchMs, watchMsMeasured: obs.watchMs, verdict, counts, changes,
    requestsForCbb: obs.requests, allBoardRequests: obs.allBoardRequests, failedBoardRequests: obs.failed, pageErrors: obs.errors,
    firstRead: obs.before, secondRead: obs.after,
    coverage: `one pair of reads of the page's CBB cards, ${Math.round(obs.watchMs / 1000)} s apart, with no reload and no input; ${c.cards} card(s) drawn, ${c.inPlayAtFirstRead} in play at the first read, ${c.matchedAtSecondRead} of those found again at the second; ${c.answered200} of ${c.requestsInWindow} board request(s) for sport=cbb in the window answered 200. NOT covered: a second pair, any other sport's poll, the BSD live feeds, a card outside the drawn conference set, a hidden tab.`,
  }
  mkdirSync('outbox', { recursive: true })
  writeFileSync(MANIFEST, JSON.stringify(manifest, null, 2) + '\n')
  console.log(`verdict: ${verdict}`)
  console.log(manifest.coverage)
  console.log(JSON.stringify({ siteVersion, date, ...counts, firstChange: changes[0] ?? null }))
  process.exit(exitCodeOf(verdict))
}

// ── the self-test ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const selfTest = () => {
  const bad = []
  let cases = 0
  const eq = (n, g, w) => { cases++; if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const card = (id, score, live) => ({ id, score: score.replace('-', DASH), status: 'Live', live })
  const ask = (atMs, status = 200) => ({ atMs, status, url: '/v2/games?sport=cbb&date=2026-12-02' })
  const base = {
    before: [card('401', '54-51', 'H2 5:08'), card('402', '30-28', 'Half time'), card('403', '—', '')],
    after: [card('401', '57-51', 'H2 4:21'), card('402', '30-28', 'Half time'), card('403', '—', '')],
    requests: [ask(-4000), ask(55000), ask(115000, 304)], watchMs: 135000, reloads: 0,
  }
  // A function that throws on a case fails THAT case by name, rather than ending the self-test with a stack.
  const v = o => { try { return judgePoll({ ...base, ...o }).verdict } catch (e) { return `THROWS: ${e.message}` } }
  eq('a card in play changed its score, one request answered 200 in the window, no reload', v({}), 'PASS')
  eq('the clock moved and every score stayed: not a pass', v({ after: [card('401', '54-51', 'H2 4:21'), card('402', '30-28', 'Half time'), card('403', '—', '')] }), 'NO-SCORE-CHANGE')
  eq('no card says it is in play at the first read', v({ before: [card('402', '30-28', 'Half time'), card('403', '—', '')] }), 'NO-LIVE-CARDS')
  eq('a card at half time at the first read does not count, though it changed by the second', v({ before: [card('402', '30-28', 'Half time')], after: [card('402', '34-28', 'H2 19:40')] }), 'NO-LIVE-CARDS')
  eq('no CBB card drawn at all is not the same as none in play', v({ before: [], after: [] }), 'NO-CBB-CARDS')
  eq('cards in play, nothing asked, nothing changed', v({ requests: [], after: base.before }), 'NO-REQUEST')
  eq('a request inside the window answered 500, nothing changed', v({ requests: [ask(55000, 500)], after: base.before }), 'NO-ANSWER')
  eq('only 304s inside the window, nothing changed', v({ requests: [ask(55000, 304), ask(115000, 304)], after: base.before }), 'NO-ANSWER')
  eq('a change with only a request BEFORE the first read is not the poll', v({ requests: [ask(-4000)] }), 'CHANGED-WITHOUT-ANSWER')
  eq('a change with only a 304 in the window is not an update the page received', v({ requests: [ask(55000, 304)] }), 'CHANGED-WITHOUT-ANSWER')
  eq('a request AFTER the second read does not count', v({ requests: [ask(140000)] }), 'CHANGED-WITHOUT-ANSWER')
  eq('a request at exactly the second read counts', v({ requests: [ask(135000)] }), 'PASS')
  eq('a reload between the reads voids the watch', v({ reloads: 1 }), 'RELOADED')
  eq('a missing reload count is not a pass', v({ reloads: undefined }), 'RELOADED')
  eq('cards are matched by id, not position: the second read in another order', v({ after: [...base.after].reverse() }), 'PASS')
  eq('a card in play that is gone at the second read changed nothing', v({ after: [card('999', '70-60', 'H2 1:00')] }), 'NO-SCORE-CHANGE')
  eq('a score that became "no score" is not a changed score', v({ after: [card('401', '—', 'live score unavailable'), card('402', '30-28', 'Half time'), card('403', '—', '')] }), 'NO-SCORE-CHANGE')
  eq('a score with anything else in it is not read as a score', v({ after: [card('401', '57-51 (live)', 'H2 4:21'), card('402', '30-28', 'Half time'), card('403', '—', '')] }), 'NO-SCORE-CHANGE')
  eq('a malformed read is an error the self-test reports by name, not a verdict', v({ before: [null] }).startsWith('THROWS: '), true)
  eq('an overtime card counts as in play',v({ before: [card('401', '70-70', 'OT 3:02')], after: [card('401', '73-70', 'OT 1:40')] }), 'PASS')
  eq('the counts say what was found', judgePoll(base).counts, { cards: 3, inPlayAtFirstRead: 1, matchedAtSecondRead: 1, scoreChanged: 1, clockChanged: 1, requestsInWindow: 2, answered200: 1, reloads: 0 })
  eq('the change is listed with both values', judgePoll(base).changes, [{ id: '401', score: [`54${DASH}51`, `57${DASH}51`], live: ['H2 5:08', 'H2 4:21'] }])
  eq('exit: PASS is 0 and every other verdict is 1', [exitCodeOf('PASS'), ...VERDICTS.filter(x => x !== 'PASS').map(exitCodeOf)], [0, 1, 1, 1, 1, 1, 1, 1])
  eq('every verdict the function can return is named', [...new Set([v({}), v({ reloads: 1 }), v({ before: [], after: [] }), v({ before: [card('402', '1-1', 'Half time')] }), v({ requests: [], after: base.before }), v({ requests: [ask(55000, 500)], after: base.before }), v({ requests: [ask(-4000)] }), v({ after: base.before })])].sort(), [...VERDICTS].sort())
  eq('the poll period is read from the literal', pollMsOf('x\n[<Literal>]\nlet LivePollMs = 45000\nlet LivePollTimeoutMs = 90000\n'), 45000)
  eq('the timeout literal is not mistaken for the period', pollMsOf('[<Literal>]\nlet LivePollTimeoutMs = 90000\n[<Literal>]\nlet LivePollMs = 60000\n'), 60000)
  let threw = false; try { pollMsOf('let LivePollMs = 60000 // no attribute') } catch { threw = true }
  eq('a source with no literal is an error, not a default', threw, true)
  eq('the current source has the literal', Number.isInteger(pollMsOf(readFileSync('src/LiveScore.fs', 'utf8'))), true)
  eq('the shortest watch holds one period and 30 s', minWatchMs(60000), 90000)
  eq('the default watch holds two periods and 15 s', defaultWatchMs(60000), 135000)
  eq('main exits through exitCodeOf, once', (readFileSync(fileURLToPath(import.meta.url), 'utf8').match(/process\.exit\(exitCodeOf\(verdict\)\)/g) ?? []).length, 1)
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', v({}), 'NO-SCORE-CHANGE')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log(`tonight-poll-probe self-test: ok (${cases} checks, the deliberately wrong expectation was refused; the browser half is not run here)`)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else main().catch(e => { console.error(e); process.exit(1) })
}
