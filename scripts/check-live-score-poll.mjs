#!/usr/bin/env node
// Governance check for the live-score poll in field-tonight (2026-11-11 & 2026-11-26 owner rulings).
// Scans F# source (with comments stripped, respecting string literals) so regressions cannot slip past CI:
//   1. Exactly one marked region (`// ── live score poll: begin` .. `// ── live score poll: end`) in src/Program.fs.
//   2. Exactly one `setInterval` in the region, and no WebSocket, EventSource, visibilitychange, Promise.sleep,
//      Async.Sleep, requestAnimationFrame, sendBeacon, or raw fetch/Fetch.
//   3. Period is `LiveScore.LivePollMs` and `LiveScore.LivePollMs` is 60000 in src/LiveScore.fs.
//   4. Visibility gate (`visibilityState`), window gate (`LiveScore.liveKeysAt`), and in-flight guard (`inFlight`) are present.
//   5. Pinned captures (`queryParam "data"`) never start the poll, and `disposePrevious` calls `stopLivePoll`.
//   6. Zero other `setInterval`, `WebSocket`, `EventSource`, or `visibilitychange` anywhere in `src/*.fs` outside the region.
//
// Usage: node scripts/check-live-score-poll.mjs [--self-test]
import { readFileSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

export const FROM = '// ── live score poll: begin'
export const TO = '// ── live score poll: end'
export const PERIOD_MS = 60000

/** Strip F# `//` line comments and `(* ... *)` block comments without corrupting string literals. Pure. */
export const stripFsComments = src => {
  let out = '', i = 0, n = src.length, depth = 0, inStr = false
  while (i < n) {
    const c = src[i], nxt = src[i + 1]
    if (depth > 0) {
      if (c === '(' && nxt === '*') { depth++; i += 2 }
      else if (c === '*' && nxt === ')') { depth--; i += 2 }
      else { if (c === '\n') out += '\n'; i++ }
    } else if (inStr) {
      out += c
      if (c === '\\' && i + 1 < n) { out += nxt; i += 2 }
      else { if (c === '"') inStr = false; i++ }
    } else if (c === '"') {
      inStr = true; out += c; i++
    } else if (c === '/' && nxt === '/') {
      while (i < n && src[i] !== '\n') i++
    } else if (c === '(' && nxt === '*') {
      depth = 1; i += 2
    } else {
      out += c; i++
    }
  }
  return out
}

export const regionOf = program => {
  if (program.split(FROM).length !== 2) return null
  const a = program.indexOf(FROM), b = program.indexOf(TO, a)
  return b === -1 ? null : program.slice(a + FROM.length, b)
}

const count = (re, text) => (text.match(new RegExp(re.source, 'g')) ?? []).length

const FORBIDDEN_IN_REGION = [
  ['WebSocket', /\bWebSocket\b/],
  ['EventSource', /\bEventSource\b/],
  ['visibilitychange', /visibilitychange/],
  ['Promise.sleep', /\bPromise\.sleep\b/],
  ['Async.Sleep', /\bAsync\.Sleep\b/],
  ['requestAnimationFrame', /\brequestAnimationFrame\b/],
  ['sendBeacon', /\bsendBeacon\b/],
  ['raw fetch', /\bfetch\b/],
  ['Fetch.', /\bFetch\./],
]

const FORBIDDEN_OUTSIDE = [
  ['setInterval', /\bsetInterval\b/],
  ['WebSocket', /\bWebSocket\b/],
  ['EventSource', /\bEventSource\b/],
  ['visibilitychange', /visibilitychange/],
]

export const claimsOf = ({ program, liveScore, sources }) => {
  const out = []
  const claim = (name, ok, detail = '') => out.push({ name, ok: !!ok, detail })

  const rawRegion = regionOf(program)
  claim('marked live-score poll region exists exactly once in src/Program.fs', rawRegion !== null)
  const region = stripFsComments(rawRegion ?? '')

  claim('exactly one setInterval inside the poll region', count(/\bsetInterval\b/, region) === 1, `found ${count(/\bsetInterval\b/, region)}`)
  for (const [label, re] of FORBIDDEN_IN_REGION) {
    claim(`no ${label} inside the poll region`, !re.test(region))
  }

  const lsCode = stripFsComments(liveScore)
  claim('poll period uses LiveScore.LivePollMs', /\bLiveScore\.LivePollMs\b/.test(region))
  claim(`LiveScore.LivePollMs is ${PERIOD_MS}`, new RegExp(`\\bLivePollMs\\s*=\\s*${PERIOD_MS}\\b`).test(lsCode))

  claim('poll checks document visibilityState', /visibilityState/.test(region))
  claim('poll gates card keys with LiveScore.liveKeysAt', /\bLiveScore\.liveKeysAt\b/.test(region))
  claim('poll guards concurrent requests with inFlight', /\binFlight\b/.test(region))
  claim('exactly one tryFetchTextWithin call inside the poll region', count(/\btryFetchTextWithin\b/, region) === 1, `found ${count(/\btryFetchTextWithin\b/, region)}`)

  const progOutside = stripFsComments(rawRegion ? program.replace(rawRegion, '') : program)
  claim('pinned capture (?data=) does not start the poll', /queryParam\s+"data"[\s\S]{0,120}startLivePoll/.test(progOutside))
  claim('disposePrevious calls stopLivePoll', /disposePrevious[\s\S]{0,120}stopLivePoll/.test(progOutside))

  const offenders = []
  for (const [file, text] of Object.entries(sources)) {
    const body = file === 'src/Program.fs' && rawRegion ? text.replace(rawRegion, '') : text
    const code = stripFsComments(body)
    for (const [label, re] of FORBIDDEN_OUTSIDE) {
      if (re.test(code)) offenders.push(`${file}: ${label}`)
    }
  }
  claim('no other setInterval, WebSocket, EventSource, or visibilitychange anywhere in src/*.fs', offenders.length === 0, offenders.join('; '))
  return out
}

const selfTest = () => {
  const goodProg = `${FROM}\nlet start () = if visibilityState then LiveScore.liveKeysAt x; inFlight; tryFetchTextWithin u; window.setInterval(f, LiveScore.LivePollMs)\n${TO}\nlet disposePrevious () = stopLivePoll ()\nif (queryParam "data").IsNone then startLivePoll ()`
  const goodLs = `let LivePollMs = 60000`
  const ok = claimsOf({ program: goodProg, liveScore: goodLs, sources: { 'src/Program.fs': goodProg } })
  const bad = []
  if (!ok.every(c => c.ok)) bad.push('valid sample failed: ' + JSON.stringify(ok.filter(c => !c.ok)))

  // Rule 90: a visibilitychange listener or second setInterval MUST fail
  const withVis = claimsOf({ program: goodProg.replace('inFlight;', 'inFlight; visibilitychange;'), liveScore: goodLs, sources: { 'src/Program.fs': goodProg } })
  if (withVis.every(c => c.ok)) bad.push('visibilitychange inside poll region was not caught')
  const withRogueTimer = claimsOf({ program: goodProg, liveScore: goodLs, sources: { 'src/Program.fs': goodProg, 'src/Other.fs': 'window.setInterval(f, 1000)' } })
  if (withRogueTimer.every(c => c.ok)) bad.push('rogue setInterval outside poll region was not caught')
  const withComment = stripFsComments('let x = "http://example.com" // setInterval')
  if (!withComment.includes('http://example.com') || withComment.includes('setInterval')) bad.push('stripFsComments mishandled // inside string')

  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('check-live-score-poll self-test: ok (forbidden patterns were refused)')
}

const main = () => {
  const sources = {}
  for (const f of readdirSync('src').filter(x => x.endsWith('.fs'))) {
    sources[`src/${f}`] = readFileSync(`src/${f}`, 'utf8')
  }
  const results = claimsOf({
    program: sources['src/Program.fs'] ?? '',
    liveScore: sources['src/LiveScore.fs'] ?? '',
    sources,
  })
  const failed = results.filter(r => !r.ok)
  for (const r of results) console.log(`${r.ok ? 'PASS' : 'FAIL'}  ${r.name}${r.detail ? ' (' + r.detail + ')' : ''}`)
  console.log(`\ncheck-live-score-poll: ${results.length - failed.length}/${results.length} claims held`)
  process.exit(failed.length === 0 ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else main()
}
