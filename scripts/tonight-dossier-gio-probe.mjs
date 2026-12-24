// field-tonight: the Dossier's "Game intelligence" block on the DEPLOYED page, in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev).
// Owner approved this runner 2026-12-24 ("#3. Runner approved"). Dispatch only, no schedule (a monitor is a recurring Actions cost).
//
// Each named game is opened by its own link (`/?date=D&game=ID`) at a phone width. The block the page draws from the relay's GET /v2/gio is either `dossier-gio`
// or `dossier-gio-cannot` ("unavailable"). The record holds the block's text and a screenshot, so a person can see what the page showed.
//
// Verdicts. PASS: every named game showed `dossier-gio` with its heading and no page error. FAIL: a game showed no block, the "unavailable" note, or a page error.
// NOT-READ: no game was named, a page could not be loaded, or no screenshot was saved. Exit status 0 only for PASS.
//
// What it does NOT prove: that the figures are right (that is compared against ESPN elsewhere), any other game, another browser, or a wide screen.
//
// Usage: node scripts/tonight-dossier-gio-probe.mjs --self-test
//        node scripts/tonight-dossier-gio-probe.mjs        (the browser half; runner only)
//        PROBE_GAMES="2026-12-22|NHL_2026-12-22_e401892983,2026-12-23|NBA_2026-12-23_e401910172" overrides the games.
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = process.env.PROBE_SITE ?? 'https://field-tonight.jeffunglesbee.workers.dev'
const DEFAULT_GAMES = '2026-12-22|NHL_2026-12-22_e401892983,2026-12-23|NBA_2026-12-23_e401910172'
const BLOCK = '[data-testid="dossier-gio"], [data-testid="dossier-gio-cannot"]'
export const HEADING = 'game intelligence'

export function parseGames (text) {
  return String(text ?? '').split(',').map((s) => s.trim()).filter(Boolean).map((s) => {
    const [date, id] = s.split('|')
    if (!/^\d{4}-\d{2}-\d{2}$/.test(date ?? '') || !id) throw new Error(`a game is "date|id", got "${s}"`)
    return { date, id }
  })
}

// One game's observation: { loaded, block: 'dossier-gio' | 'dossier-gio-cannot' | null, text, pageErrors: [], screenshot: path | null }.
export function judgeGame (o) {
  if (!o.loaded) return 'NOT-READ'
  if (o.block !== 'dossier-gio') return 'FAIL'
  if (!String(o.text ?? '').toLowerCase().includes(HEADING)) return 'FAIL'
  if (o.pageErrors.length > 0) return 'FAIL'
  if (!o.screenshot) return 'NOT-READ'
  return 'PASS'
}

export function judge (observations) {
  if (observations.length === 0) return 'NOT-READ'
  const each = observations.map(judgeGame)
  if (each.includes('FAIL')) return 'FAIL'
  if (each.includes('NOT-READ')) return 'NOT-READ'
  return 'PASS'
}

function selfTest () {
  const good = { loaded: true, block: 'dossier-gio', text: 'GAME INTELLIGENCE\nShots 28 31', pageErrors: [], screenshot: 'a.png' }
  const cases = [
    ['every game shows the block', [good, good], 'PASS'],
    ['one game shows no block', [good, { ...good, block: null, text: '' }], 'FAIL'],
    ['one game shows the unavailable note', [good, { ...good, block: 'dossier-gio-cannot', text: 'Game intelligence unavailable: 404' }], 'FAIL'],
    ['a block without its heading', [{ ...good, text: 'Shots 28 31' }], 'FAIL'],
    ['a page error beside a good block', [{ ...good, pageErrors: ['boom'] }], 'FAIL'],
    ['a page that did not load', [good, { ...good, loaded: false }], 'NOT-READ'],
    ['a failure is not hidden by an unread page', [{ ...good, loaded: false }, { ...good, block: null }], 'FAIL'],
    ['a block read but no screenshot saved', [good, { ...good, screenshot: null }], 'NOT-READ'],
    ['no game named is never a pass', [], 'NOT-READ']
  ]
  const wrong = cases.filter(([, obs, want]) => judge(obs) !== want)
  for (const [name, obs, want] of wrong) console.log(`FAIL ${name}: got ${judge(obs)}, want ${want}`)
  let refused = 0
  for (const bad of ['2026-12-22', 'tonight|x', '2026-12-22|']) { try { parseGames(bad) } catch { refused++ } }
  if (parseGames(DEFAULT_GAMES).length !== 2 || refused !== 3) { console.log('FAIL parseGames'); process.exit(1) }
  if (wrong.length > 0) process.exit(1)
  console.log(`tonight-dossier-gio-probe self-test PASS (${cases.length} verdict cases, 3 refused game strings)`)
}

// `prepare(page)` runs before each navigation (a dry run uses it to answer the page's requests); the runner passes nothing.
export async function probe ({ prepare, launch } = {}) {
  const { chromium } = await import('playwright')
  const games = parseGames(process.env.PROBE_GAMES || DEFAULT_GAMES)
  const browser = await chromium.launch(launch ?? (process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {}))
  mkdirSync('outbox', { recursive: true })
  const observations = []
  for (const [i, game] of games.entries()) {
    const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2 })
    const o = { ...game, url: `${SITE}/?date=${game.date}&game=${encodeURIComponent(game.id)}`, loaded: false, block: null, text: '', pageErrors: [], screenshot: null }
    page.on('pageerror', (e) => o.pageErrors.push(String(e).slice(0, 200)))
    try {
      if (prepare) await prepare(page)
      await page.goto(o.url, { waitUntil: 'load', timeout: 60000 })
      o.loaded = true
      await page.waitForSelector(BLOCK, { timeout: 45000 }).catch(() => {})
      // The page redraws the Dossier as its later reads arrive, which detaches the node: let the requests settle, and read a fresh node if it happens anyway.
      await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => {})
      for (let attempt = 1; attempt <= 5 && !o.screenshot; attempt++) {
        try {
          const block = page.locator(BLOCK).first()
          if (await block.count() > 0) {
            o.block = await block.getAttribute('data-testid', { timeout: 5000 })
            o.text = (await block.innerText({ timeout: 5000 })).slice(0, 700)
            await block.scrollIntoViewIfNeeded({ timeout: 5000 })
          }
          const path = `outbox/tonight-dossier-gio-probe-${i + 1}.png`
          await page.screenshot({ path })
          o.screenshot = path
          delete o.error
        } catch (e) {
          o.error = String(e).slice(0, 300)
          await page.waitForTimeout(2000)
        }
      }
    } catch (e) {
      o.error = String(e).slice(0, 300)
    }
    o.verdict = judgeGame(o)
    observations.push(o)
    await page.close()
  }
  await browser.close()
  let version = null
  try { version = (await (await fetch(`${SITE}/version.txt`)).text()).trim().slice(0, 60) } catch {}
  const out = {
    generated_at: new Date().toISOString(),
    site: SITE,
    deployed_version: version,
    coverage: `checked ${observations.length} of ${games.length} named games`,
    verdict: judge(observations),
    games: observations
  }
  writeFileSync('outbox/tonight-dossier-gio-probe-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(`${out.verdict} · ${out.coverage} · deployed ${version}`)
  for (const o of observations) console.log(`  ${o.verdict} ${o.date} ${o.id}: ${o.block ?? 'no block'}${o.pageErrors.length ? ` · ${o.pageErrors.length} page errors` : ''}${o.error ? ` · ${o.error}` : ''}`)
  return out
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else process.exit((await probe()).verdict === 'PASS' ? 0 : 1)
}
