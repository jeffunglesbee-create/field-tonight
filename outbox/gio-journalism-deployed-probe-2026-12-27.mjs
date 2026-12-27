// outbox/gio-journalism-deployed-probe-2026-12-27.mjs
//
// The Archive brief on the DEPLOYED page, against the LIVE relay: opens the Dossier of one finished game, reads the block, clicks the first sentence,
// reads the receipt, and writes a manifest (booleans and strings, not prose) and a screenshot beside this file.
// Usage: PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/gio-journalism-deployed-probe-2026-12-27.mjs [date] [gameId]
import { chromium } from 'playwright'
import { writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const [date = '2026-12-26', gameId = 'NBA_2026-12-26_e401910187'] = process.argv.slice(2)
const here = f => fileURLToPath(new URL(f, import.meta.url))
const browser = await chromium.launch({ executablePath: process.env.PW_CHROMIUM_EXECUTABLE })
const page = await browser.newPage({ viewport: { width: 1000, height: 1400 }, deviceScaleFactor: 1 })
const errors = [], asked = []
page.on('pageerror', e => errors.push(String(e)))
page.on('request', r => { if (new URL(r.url()).pathname === '/v2/gio/journalism') asked.push(r.url().replace(/^https:\/\/[^/]+/, '')) })
const version = (await (await fetch(`${SITE}/version.txt`)).text()).trim()
await page.goto(`${SITE}/?date=${date}&game=${gameId}`, { waitUntil: 'load' })
await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 20000 }).catch(() => {})
await page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 20000 }).catch(() => {})
const read = () => page.evaluate(() => {
  const d = document.querySelector('#inspector-drawer'), b = d?.querySelector('[data-testid="dossier-gio-journalism"]')
  const btns = b ? [...b.querySelectorAll('button.dossier__claim')] : []
  const r = b?.querySelector('[data-testid="claim-receipt"]')
  return { block: !!b, kicker: b?.querySelector('.dossier__kicker')?.textContent ?? null, claims: btns.map(x => x.textContent), expanded: btns.map(x => x.getAttribute('aria-expanded')), receipt: r?.textContent ?? null, notebookItems: d?.querySelectorAll('[data-testid="dossier-beat-notebook"] li').length ?? 0 }
})
const before = await read()
if (before.block) await page.click('[data-testid="dossier-gio-journalism"] button.dossier__claim')
const after = await read()
await page.screenshot({ path: here('./gio-journalism-deployed-probe-2026-12-27.png') })
const manifest = {
  site: SITE, deployedVersion: version, date, gameId, asked,
  blockPresent: before.block, kicker: before.kicker, claimButtons: before.claims.length, firstClaim: before.claims[0] ?? null,
  receiptClosedBeforeClick: before.expanded[0] === 'false' && before.receipt === null,
  receiptOpenAfterClick: after.expanded[0] === 'true' && !!after.receipt, receiptText: after.receipt, notebookItems: before.notebookItems, pageErrors: errors,
}
manifest.pass = manifest.blockPresent && manifest.claimButtons > 0 && manifest.receiptClosedBeforeClick && manifest.receiptOpenAfterClick && errors.length === 0 && asked.length === 1
writeFileSync(here('./gio-journalism-deployed-probe-2026-12-27.json'), JSON.stringify(manifest, null, 2) + '\n')
console.log(JSON.stringify({ ...manifest, receiptText: manifest.receiptText?.slice(0, 160) }, null, 2))
console.log(manifest.pass ? 'RESULT: PASS' : 'RESULT: FAIL')
await browser.close()
process.exit(manifest.pass ? 0 : 1)
