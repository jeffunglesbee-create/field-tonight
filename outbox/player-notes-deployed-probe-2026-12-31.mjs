// outbox/player-notes-deployed-probe-2026-12-31.mjs
//
// "Player archive notes" on the DEPLOYED page, against the LIVE relay: opens the Dossier of one finished soccer match, lists what the page asked the
// relay's /v2/gio routes, reads the notes block, clicks its first sentence, and compares the players shown with the relay's own answer for that match.
// A CONTROL game (an NBA final, where the Archive brief is known to be drawn) is opened the same way, so "the page asked nothing" cannot be a probe
// that sees no requests. Writes a manifest (booleans and strings, not prose) and a screenshot beside this file.
//
// Usage: PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node outbox/player-notes-deployed-probe-2026-12-31.mjs [label] [date] [gameId]
//   label names the output files: player-notes-deployed-probe-2026-12-31.<label>.json and .png
//   PROBE_SITE=http://localhost:<port> reads a build served from this checkout's public/ in place of the deployed page (added 2026-12-31, to read the
//   page before a push). The relay is the live one either way, and the manifest's `site` says which page was read.
// Read-only: page loads and GET requests. Exit 0 only when the notes the relay holds for the match are the notes the page shows.
//
// COVERAGE (Rule 91): one soccer match and one control game, one viewport (1000 px wide), one browser. It says nothing about another match,
// competition or viewport.
import { chromium } from 'playwright'
import { writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = process.env.PROBE_SITE || 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const [label = 'read', date = '2026-12-12', gameId = 'EPL_2026-12-12_e401878742'] = process.argv.slice(2)
const CONTROL = { date: '2026-12-26', gameId: 'NBA_2026-12-26_e401910187' }
const here = f => fileURLToPath(new URL(f, import.meta.url))
const out = ext => here(`./player-notes-deployed-probe-2026-12-31.${label}.${ext}`)

const browser = await chromium.launch({ executablePath: process.env.PW_CHROMIUM_EXECUTABLE })

// Opens one game's Dossier and returns what the page asked and what it drew. `shot` is a path for a screenshot, or null.
async function open(day, id, shot) {
  const page = await browser.newPage({ viewport: { width: 1000, height: 1400 }, deviceScaleFactor: 1 })
  const errors = [], gioAsked = []
  let relayRequests = 0
  page.on('pageerror', e => errors.push(String(e).slice(0, 200)))
  page.on('request', r => {
    const u = new URL(r.url())
    if (u.origin !== RELAY) return
    relayRequests++
    if (u.pathname.startsWith('/v2/gio')) gioAsked.push(u.pathname + u.search)
  })
  await page.goto(`${SITE}/?date=${day}&game=${id}`, { waitUntil: 'load' })
  await page.waitForLoadState('networkidle', { timeout: 20000 }).catch(() => {})
  await page.waitForSelector('#inspector-drawer:not([hidden])', { timeout: 20000 }).catch(() => {})
  await page.waitForSelector('#inspector-drawer [data-testid="dossier-gio-journalism"]', { timeout: 10000 }).catch(() => {})
  const read = () => page.evaluate(() => {
    const d = document.querySelector('#inspector-drawer')
    const b = d?.querySelector('[data-testid="dossier-gio-journalism"]')
    const n = d?.querySelector('[data-testid="dossier-actor-memory"]')
    const r = n?.querySelector('[data-testid="claim-receipt"]')
    return {
      dossierOpen: !!d && !d.hasAttribute('hidden'), title: d?.querySelector('h2')?.textContent?.trim() ?? null,
      archiveBriefPresent: !!b, briefKicker: b?.querySelector('.dossier__kicker')?.textContent ?? null,
      notesBlockPresent: !!n, notesTitle: n?.querySelector('summary .dossier__file-title')?.textContent ?? null,
      notesCount: n?.querySelector('summary .dossier__count')?.textContent ?? null,
      players: n ? [...n.querySelectorAll('.dossier__kicker')].map(x => x.textContent) : [],
      sentences: n ? [...n.querySelectorAll('button.dossier__claim')].map(x => x.textContent) : [],
      receipt: r ? r.textContent : null,
    }
  })
  const before = await read()
  let after = before
  if (before.notesBlockPresent) {
    await page.click('#inspector-drawer [data-testid="dossier-actor-memory"] summary').catch(() => {})
    await page.click('#inspector-drawer [data-testid="dossier-actor-memory"] button.dossier__claim').catch(() => {})
    await page.waitForTimeout(400)
    after = await read()
    await page.locator('#inspector-drawer [data-testid="dossier-actor-memory"]').scrollIntoViewIfNeeded().catch(() => {})
  }
  if (shot) await page.screenshot({ path: shot })
  await page.close()
  return { date: day, gameId: id, relayRequests, gioAsked, ...before, receiptOpenAfterClick: !!after.receipt, receiptText: after.receipt, pageErrors: errors }
}

const version = (await (await fetch(`${SITE}/version.txt`)).text()).trim()
const eventId = gameId.split('_e')[1]
const sport = gameId.split('_')[0]
const relayPath = `/v2/gio/journalism?sport=${sport}&date=${date}&event=${eventId}`
const relayRes = await fetch(RELAY + relayPath)
const relayBody = await relayRes.json().catch(() => null)
const relayNotes = Array.isArray(relayBody?.actorMemory) ? relayBody.actorMemory : null

const game = await open(date, gameId, out('png'))
const control = await open(CONTROL.date, CONTROL.gameId, null)
await browser.close()

const expected = (relayNotes ?? []).map(a => `${a.playerName} · ${a.team} · ${a.window}`)
const manifest = {
  site: SITE, deployedVersion: version, readAt: new Date().toISOString(), label,
  relay: { asked: relayPath, status: relayRes.status, actorMemory: relayNotes ? relayNotes.length : null, players: expected },
  game,
  control,
  // The control must show the request and the block, or this probe cannot tell "not asked" from "not seen".
  probeSeesRequests: control.gioAsked.some(p => p.startsWith('/v2/gio/journalism')) && control.archiveBriefPresent,
  pageAskedForThisGame: game.gioAsked.some(p => p.startsWith('/v2/gio/journalism')),
}
manifest.notesShownAsTheRelayHoldsThem = expected.length > 0 && game.notesBlockPresent && JSON.stringify(game.players) === JSON.stringify(expected)
manifest.pass = manifest.probeSeesRequests && manifest.notesShownAsTheRelayHoldsThem && game.receiptOpenAfterClick && game.pageErrors.length === 0
manifest.why = manifest.pass ? null
  : !manifest.probeSeesRequests ? 'the control game did not show the request and the block: this run proves nothing'
  : expected.length === 0 ? 'the relay holds no note for this match'
  : !manifest.pageAskedForThisGame ? 'the page made no /v2/gio/journalism request for this match, so it has no notes to draw'
  : !game.notesBlockPresent ? 'the page asked, and drew no notes block'
  : 'the notes block differs from the relay\'s answer, or its receipt did not open, or the page raised an error'
writeFileSync(out('json'), JSON.stringify(manifest, null, 2) + '\n')
console.log(JSON.stringify({ ...manifest, game: { ...game, receiptText: game.receiptText?.slice(0, 200) ?? null }, control: { gameId: control.gameId, gioAsked: control.gioAsked, archiveBriefPresent: control.archiveBriefPresent } }, null, 2))
console.log('checked 1 soccer match and 1 control game, one viewport')
console.log(manifest.pass ? 'RESULT: PASS' : `RESULT: FAIL (${manifest.why})`)
process.exit(manifest.pass ? 0 : 1)
