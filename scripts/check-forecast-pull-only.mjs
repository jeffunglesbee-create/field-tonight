#!/usr/bin/env node
// Governance check for the EPL forecast surface (ADR-002 Rule A: pull-only, no market divergence/edge wording).
// Scans F# source with comments stripped:
//   1. ASKS ONCE     no timer, socket, event source, or animation frame in Forecast/Standings/CardForecast or the standings request region;
//                    standings fetch is gated on `Desk.hasSport Sport.EPL games`.
//   2. NEVER PUSHES  no Notification, PushManager, sendBeacon, BroadcastChannel, or postMessage in those files/regions.
//   3. NO MARKET IN  CardForecast.fs never touches Market., Odds, winProbability, OpeningOdds, or ClosingOdds.
//   4. NO DIFFERENCE CardForecast.fs code contains no divergence/edge wording ("edge", "delta", "mispriced", "value bet", "disagrees").
//
// Usage: node scripts/check-forecast-pull-only.mjs [--self-test]
import { readFileSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { stripFsComments } from './check-live-score-poll.mjs'

export const discoverPure = (srcDir = 'src') =>
  readdirSync(srcDir)
    .filter(f => /^(Forecast|CardForecast|Standings|SeasonForecast|Tables|TablesView).*\.fs$/.test(f))
    .sort()
    .map(f => `src/${f}`)

export const discoverAllSrc = (srcDir = 'src') =>
  readdirSync(srcDir)
    .filter(f => f.endsWith('.fs'))
    .sort()
    .map(f => `src/${f}`)

export const PURE = ['src/Forecast.fs', 'src/Standings.fs', 'src/CardForecast.fs']
export const FROM = '// ── Standings request'
export const TO = '// ── end standings request'

const RECURRENCE = [
  ['setInterval', /\bsetInterval\b/],
  ['setTimeout', /\bsetTimeout\b/],
  ['requestAnimationFrame', /\brequestAnimationFrame\b/],
  ['WebSocket', /\bWebSocket\b/],
  ['EventSource', /\bEventSource\b/],
  ['Promise.sleep', /\bPromise\.sleep\b/],
]

const PUSH_APIS = [
  ['Notification', /\bNotification\b/],
  ['showNotification', /\bshowNotification\b/],
  ['PushManager', /\bPushManager\b/],
  ['sendBeacon', /\bsendBeacon\b/],
  ['BroadcastChannel', /\bBroadcastChannel\b/],
  ['postMessage', /\bpostMessage\b/],
  ['serviceWorker', /\bserviceWorker\b/],
]

const MARKET_TERMS = [/\bOpeningOdds\b/, /\bClosingOdds\b/, /\bwinProbability\b/, /\bMoneylineHome\b/, /\bSpreadHome\b/]
const DIFF_WORDS = [/\bedge\b/i, /\bdelta\b/i, /\bmispriced\b/i, /\bvalue bet\b/i, /\bdisagrees\b/i]

export const standingsRegionOf = program => {
  const a = program.indexOf(FROM), b = program.indexOf(TO, a)
  return a !== -1 && b !== -1 ? program.slice(a + FROM.length, b) : null
}

export const claimsOf = ({ pureFiles, allSrcFiles = pureFiles, cardForecast, program }) => {
  const out = []
  const claim = (name, ok, detail = '') => out.push({ name, ok: !!ok, detail })

  const rawRegion = standingsRegionOf(program)
  claim('marked Standings request region exists in src/Program.fs', rawRegion !== null)
  const region = stripFsComments(rawRegion ?? '')

  const recTargets = { ...pureFiles, 'src/Program.fs (standings)': rawRegion ?? '' }
  const recHits = []
  for (const [file, text] of Object.entries(recTargets)) {
    const code = stripFsComments(text)
    for (const [label, re] of RECURRENCE) if (re.test(code)) recHits.push(`${file}: ${label}`)
  }
  claim('ASKS ONCE: no timer, socket, or recurrence in forecast/table files or standings region', recHits.length === 0, recHits.join('; '))
  claim(
    'ASKS ONCE: standings fetch is gated on CardForecast.isModelledSport (EPL + UEFA league-phase)',
    /for\s+sport\s+in\s+games\s*\|>\s*List\.map\s*\(\s*fun\s+g\s*->\s*g\.Sport\s*\)\s*\|>\s*List\.distinct\s*\|>\s*List\.filter\s+CardForecast\.isModelledSport\s+do\s+match\s+standingsUrlFor\s+sport\s+with/.test(region)
      && /\bSolid\.createSignal\s+Map\.empty<Sport,\s*CardForecast\.TableState>/.test(region)
      && /\bOption\.defaultValue\s+CardForecast\.Pending\b/.test(region),
  )

  const pushTargets = { ...allSrcFiles, 'src/Program.fs (standings)': rawRegion ?? '' }
  const pushHits = []
  for (const [file, text] of Object.entries(pushTargets)) {
    const code = stripFsComments(text)
    for (const [label, re] of PUSH_APIS) if (re.test(code)) pushHits.push(`${file}: ${label}`)
  }
  claim('NEVER PUSHES: no push/notification/beacon API in src/*.fs or standings region', pushHits.length === 0, pushHits.join('; '))

  const cfCode = stripFsComments(cardForecast)
  const mHits = MARKET_TERMS.filter(re => re.test(cfCode)).map(r => r.source)
  claim('NO MARKET IN: CardForecast.fs does not reference market odds or winProbability', mHits.length === 0, mHits.join(', '))
  const dHits = DIFF_WORDS.filter(re => re.test(cfCode)).map(r => r.source)
  claim('NO DIFFERENCE: CardForecast.fs contains no edge/delta/mispriced wording', dHits.length === 0, dHits.join(', '))
  return out
}

const selfTest = () => {
  const goodProg = `${FROM}\nlet tables, setTables = Solid.createSignal Map.empty<Sport, CardForecast.TableState>\nlet tableFor sport = tables () |> Map.tryFind sport |> Option.defaultValue CardForecast.Pending\nfor sport in games |> List.map (fun g -> g.Sport) |> List.distinct |> List.filter CardForecast.isModelledSport do\n  match standingsUrlFor sport with\n  | None -> ()\n  | Some url -> Epoch.fetchText epoch 1000 url\n${TO}`
  const goodCf = `let lineFor (home: string) (away: string) = home + " vs " + away`
  const goodPure = { 'src/Forecast.fs': 'let x = 1', 'src/Standings.fs': 'let y = 2', 'src/CardForecast.fs': goodCf }
  const ok = claimsOf({ pureFiles: goodPure, allSrcFiles: { ...goodPure, 'src/TablesView.fs': 'let z = 3' }, cardForecast: goodCf, program: goodProg })
  const bad = []
  if (!ok.every(c => c.ok)) bad.push('valid sample failed: ' + JSON.stringify(ok.filter(c => !c.ok)))

  // Rule 90: edge wording, setInterval, ungated standings fetch, or push API in any src/*.fs MUST fail
  const badEdge = claimsOf({ pureFiles: { 'src/CardForecast.fs': 'let s = "big edge"' }, cardForecast: 'let s = "big edge"', program: goodProg })
  if (badEdge.every(c => c.ok)) bad.push('edge wording in CardForecast.fs was not caught')
  const badTimer = claimsOf({ pureFiles: { 'src/Forecast.fs': 'window.setInterval(f, 1000)' }, cardForecast: goodCf, program: goodProg })
  if (badTimer.every(c => c.ok)) bad.push('setInterval in Forecast.fs was not caught')
  const badPush = claimsOf({ pureFiles: goodPure, allSrcFiles: { ...goodPure, 'src/SeasonForecast.fs': 'let _ = new Notification("moved")' }, cardForecast: goodCf, program: goodProg })
  if (badPush.every(c => c.ok)) bad.push('Notification in src/SeasonForecast.fs was not caught')
  const badUngated = claimsOf({ pureFiles: goodPure, cardForecast: goodCf, program: `${FROM}\nEpoch.fetchText epoch 1000 (standingsUrl ())\n${TO}` })
  if (badUngated.every(c => c.ok)) bad.push('ungated standings fetch was not caught')

  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('check-forecast-pull-only self-test: ok (forbidden patterns were refused)')
}

const main = () => {
  const pureFiles = {}
  for (const f of discoverPure()) pureFiles[f] = readFileSync(f, 'utf8')
  const allSrcFiles = {}
  for (const f of discoverAllSrc()) allSrcFiles[f] = readFileSync(f, 'utf8')
  const program = readFileSync('src/Program.fs', 'utf8')
  const results = claimsOf({ pureFiles, allSrcFiles, cardForecast: pureFiles['src/CardForecast.fs'], program })
  const failed = results.filter(r => !r.ok)
  for (const r of results) console.log(`${r.ok ? 'PASS' : 'FAIL'}  ${r.name}${r.detail ? ' (' + r.detail + ')' : ''}`)
  console.log(`\ncheck-forecast-pull-only: ${results.length - failed.length}/${results.length} claims held (scanned ${Object.keys(allSrcFiles).length} src/*.fs, ${Object.keys(pureFiles).length} pure)`)
  process.exit(failed.length === 0 ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else main()
}
