// field-tonight: the DEPLOYED page's slate for today, read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Asks the two things the evening needs:
//   1. are the odds populated? (cards whose odds line is not "no odds", against the rows the relay serves with an opening or closing price, read in the same minute)
//   2. is Deep Cuts displayed? (its text, whether it collapsed, and whether it still files games under "unmodelled sport")
// plus the EFL cards (modelled, outlets added) and whether a failure banner is up. Writes outbox/tonight-slate-probe-latest.json (counts and the panel text) and a screenshot.
import { mkdirSync, writeFileSync } from 'node:fs'
import { chromium } from 'playwright'
const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(new Date())
const out = { probedAt: new Date().toISOString(), date: today }
const rel = await fetch(`${RELAY}/context/date/${today}?include=cbb`).then(r => r.json()).catch(e => ({ error: String(e) }))
const rows = [...(rel.games?.regular || []), ...(rel.games?.postseason || [])]
const priced = r => !!(r.opening_odds || r.closing_odds) && !/^\s*(null|\{\}|)\s*$/.test(String(r.opening_odds ?? '') + String(r.closing_odds ?? ''))
out.relay = { rows: rows.length, withOdds: rows.filter(priced).length, bySport: Object.fromEntries(Object.entries(rows.reduce((m, r) => ((m[r.sport] = m[r.sport] || { n: 0, odds: 0 }), m[r.sport].n++, priced(r) && m[r.sport].odds++, m), {}))), efl: rows.filter(r => /^EFL/.test(r.sport)).map(r => `${r.sport}: ${r.home} v ${r.away} ${r.start_time}`) }
// College basketball (CC-CMD-2026-12-02-cbb-client-step-2): the archive's CBB rows for the day, to be read beside the CBB cards the page drew.
out.relay.cbb = { rows: rows.filter(r => r.sport === 'CBB').length, withEspnId: rows.filter(r => r.sport === 'CBB' && r.espn_event_id).length }
const browser = await chromium.launch()
const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
const errors = []; page.on('pageerror', e => errors.push(String(e)))
const tables = []; page.on('response', async r => { const u = r.url(); if (!/espn-standings\/soccer\/eng\.\d/.test(u)) return; const body = await r.body().catch(() => Buffer.alloc(0)); if (!globalThis.__bodies) globalThis.__bodies = {}; globalThis.__bodies[u.replace(/^.*espn-standings\/soccer\//, '').replace(/\/.*$/, '')] = body.toString('utf8'); tables.push({ url: u.replace(/^.*espn-standings/, 'espn-standings'), status: r.status(), bytes: body.length }) })
await page.goto(`${SITE}/?date=${today}`, { waitUntil: 'networkidle' })
await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
await page.waitForTimeout(4000)
await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
out.page = await page.evaluate(() => {
  const cards = [...document.querySelectorAll('.desk-card')]
  const odds = cards.map(c => (c.querySelector('.desk-card__odds')?.textContent ?? '').trim())
  const dc = document.getElementById('panel-deep-cuts')
  return {
    status: document.getElementById('decode-status')?.textContent ?? null, state: document.getElementById('decode-status')?.getAttribute('data-state') ?? null,
    banner: document.getElementById('failure-banner') ? !document.getElementById('failure-banner').hidden : null,
    cards: cards.length, cardsWithOdds: odds.filter(t => t && t !== 'no odds').length, noOdds: odds.filter(t => t === 'no odds').length,
    groups: [...document.querySelectorAll('.sport-group__title')].map(h => h.textContent),
    deepCuts: { text: dc ? dc.innerText : null, collapse: dc ? dc.getAttribute('data-collapse') : null, hidden: dc ? getComputedStyle(dc).display === 'none' : null },
    fieldsPick: (document.getElementById('panel-field-pick')?.innerText ?? '').slice(0, 400), scoutPick: (document.getElementById('panel-scout-pick')?.innerText ?? '').slice(0, 400),
    soccerCards: cards.filter(c => /^(EPL|La Liga|EFL|MLS)/i.test(c.closest('.sport-group')?.querySelector('.sport-group__title')?.textContent ?? '') && !/^MLS/.test(c.closest('.sport-group')?.querySelector('.sport-group__title')?.textContent ?? '')).map(c => c.innerText.replace(/\n+/g, ' | ').slice(0, 700)),
    // The CBB group: its heading, how many cards were drawn (only the owner's conference set), each card's values line (a drawn card has one: it was drawn BECAUSE a side's conference is in the set) and the credit line.
    cbb: (() => { const g = [...document.querySelectorAll('.sport-group')].find(s => s.getAttribute('data-sport') === 'CBB'); const cs = g ? [...g.querySelectorAll('.desk-card')] : []
      return { group: g?.querySelector('.sport-group__title')?.textContent ?? null, cards: cs.length, valuesLines: cs.map(c => (c.querySelector('.desk-card__cbb')?.textContent ?? '').trim()).filter(t => t !== '').slice(0, 12), valuesLineCount: cs.filter(c => (c.querySelector('.desk-card__cbb')?.textContent ?? '').trim() !== '').length, credit: g?.querySelector('[data-testid="cbb-credit"]')?.textContent ?? null,
        // The live note each CBB card carries (`.desk-card__live`: the feed's clock, `Full time`, or why there is no score), with its score and status text: a card of a game in play shows the period as the relay sent it (H1, H2, OT).
        liveCards: cs.map(c => ({ score: (c.querySelector('.desk-card__score')?.textContent ?? '').trim(), status: (c.querySelector('.desk-card__status')?.textContent ?? '').trim(), live: (c.querySelector('.desk-card__live')?.textContent ?? '').trim() })).filter(x => x.live !== '').slice(0, 12),
        liveLabelCards: cs.filter(c => /\b(H1|H2|OT\d?)\b/.test(c.querySelector('.desk-card__live')?.textContent ?? '')).length } })(),
    eflCards: cards.filter(c => /EFL|MK Dons|Notts|Swansea|Derby|Bristol|Wrexham|Charlton/.test(c.textContent)).slice(0, 12).map(c => c.innerText.replace(/\n+/g, ' | ').slice(0, 220)) }
})
out.errors = errors
for (const [k, v] of Object.entries(globalThis.__bodies || {})) writeFileSync(`outbox/tonight-slate-standings-${k}-latest.json`, v)
out.englishTables = tables
out.siteVersion = (await fetch(`${SITE}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
mkdirSync('outbox', { recursive: true })
await page.locator('#panel-deep-cuts').screenshot({ path: 'outbox/tonight-slate-deepcuts-latest.png' }).catch(() => {})
await browser.close()
writeFileSync('outbox/tonight-slate-probe-latest.json', JSON.stringify(out, null, 1))
console.log(JSON.stringify({ relayRows: out.relay.rows, relayWithOdds: out.relay.withOdds, cards: out.page.cards, cardsWithOdds: out.page.cardsWithOdds, deepCutsCollapse: out.page.deepCuts.collapse, banner: out.page.banner, errors: errors.length, cbbRows: out.relay.cbb.rows, cbbCards: out.page.cbb.cards, cbbValuesLines: out.page.cbb.valuesLineCount, cbbCredit: out.page.cbb.credit }))
