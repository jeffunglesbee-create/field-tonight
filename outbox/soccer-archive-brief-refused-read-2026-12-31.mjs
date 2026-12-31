// outbox/soccer-archive-brief-refused-read-2026-12-31.mjs
//
// What the page shows when the relay REFUSES a soccer match's archive brief. The relay answers 404 "game not finalized in the archive" for a match
// whose archive row carries no finished time (every World Cup group match is one: outbox/soccer-archive-brief-ask-probe-2026-12-31.wide.out).
// This opens such a match's Dossier in a real browser against the LIVE relay and records: what the page asked /v2/gio/journalism and the status of
// each answer, whether an "Archive brief" block was drawn, and any page error. A CONTROL match (Man City v Chelsea, 2026-12-12, which the relay
// answers) is opened the same way, so "no block" cannot be a probe that sees no block.
//
// Usage: PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/soccer-archive-brief-refused-read-2026-12-31.mjs [label]
//   PROBE_SITE=http://localhost:<port> reads a build served from this checkout's public/ in place of the deployed page.
// Read-only: page loads and GET requests. Exit 0 only when the control draws its block, and the refused match was asked for once, answered 404,
// drew no block and raised no page error.
//
// COVERAGE (Rule 91): one refused match and one control match, one viewport (1000 px wide), one browser.
import { chromium } from 'playwright'
import { writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = process.env.PROBE_SITE || 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const [label = 'read'] = process.argv.slice(2)
const REFUSED = { date: '2026-06-20', gameId: 'FIFA World Cup 2026_2026-06-20_netherlands_sweden' }
const CONTROL = { date: '2026-12-12', gameId: 'EPL_2026-12-12_e401878742' }
const out = fileURLToPath(new URL(`./soccer-archive-brief-refused-read-2026-12-31.${label}.json`, import.meta.url))

const browser = await chromium.launch({ executablePath: process.env.PW_CHROMIUM_EXECUTABLE })
async function open({ date, gameId }) {
  const page = await browser.newPage({ viewport: { width: 1000, height: 1400 }, deviceScaleFactor: 1 })
  const errors = [], asked = []
  page.on('pageerror', e => errors.push(String(e).slice(0, 200)))
  page.on('response', r => {
    const u = new URL(r.url())
    if (u.origin === RELAY && u.pathname === '/v2/gio/journalism') asked.push({ path: u.pathname + u.search, status: r.status() })
  })
  await page.goto(`${SITE}/?date=${date}&game=${encodeURIComponent(gameId)}`, { waitUntil: 'load' })
  await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => {})
  await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 20000 }).catch(() => {})
  await page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 8000 }).catch(() => {})
  const drawn = await page.evaluate(() => {
    const d = document.querySelector('#inspector-drawer')
    const b = d?.querySelector('[data-testid="dossier-gio-journalism"]')
    return {
      dossierOpen: !!d && !d.hasAttribute('hidden'), title: d?.querySelector('h2')?.textContent?.trim() ?? null,
      archiveBriefPresent: !!b, briefKicker: b?.querySelector('.dossier__kicker')?.textContent ?? null,
      notesBlockPresent: !!d?.querySelector('[data-testid="dossier-actor-memory"]'),
    }
  })
  await page.close()
  return { date, gameId, asked, ...drawn, pageErrors: errors }
}

const version = (await (await fetch(`${SITE}/version.txt`)).text()).trim()
const control = await open(CONTROL)
const refused = await open(REFUSED)
await browser.close()

const manifest = {
  site: SITE, deployedVersion: version, readAt: new Date().toISOString(), label, control, refused,
  // The control must be asked for, answered 200 and drawn, or this run cannot tell "no block" from "the probe sees no block".
  probeSeesTheBlock: control.asked.length === 1 && control.asked[0].status === 200 && control.archiveBriefPresent,
  refusedAskedOnce: refused.asked.length === 1,
  refusedAnswered404: refused.asked.length === 1 && refused.asked[0].status === 404,
  refusedDrewNoBlock: refused.dossierOpen && !refused.archiveBriefPresent && !refused.notesBlockPresent,
  noPageError: refused.pageErrors.length === 0 && control.pageErrors.length === 0,
}
manifest.pass = manifest.probeSeesTheBlock && manifest.refusedAskedOnce && manifest.refusedAnswered404 && manifest.refusedDrewNoBlock && manifest.noPageError
writeFileSync(out, JSON.stringify(manifest, null, 2) + '\n')
console.log(JSON.stringify(manifest, null, 2))
console.log('checked 1 refused match and 1 control match, one viewport')
console.log(manifest.pass ? 'RESULT: PASS (the refused match was asked for once, answered 404, and drew no block and no error)' : 'RESULT: FAIL')
process.exit(manifest.pass ? 0 : 1)
