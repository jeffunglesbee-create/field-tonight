// Rule 90 for the CBB-tint arm of scripts/tonight-deployed-probe.mjs (2026-12-07): each mutation breaks ONE condition of one of its pure functions in a copy of the probe, and the probe's own
// --self-test must go red. CAUGHT = exit 1 with a failure line on stderr; a crash or any other exit is a harness error, not a catch; an anchor that is missing or not unique applies nothing and
// fails the harness by name (a mutation that changes nothing proves nothing). The live read of the page (main) is not exercised here: it needs a browser and the relay, and the first runner run is its proof.
import { readFileSync, writeFileSync, rmSync, mkdtempSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import { tmpdir } from 'node:os'

const SRC = 'scripts/tonight-deployed-probe.mjs'
const src = readFileSync(SRC, 'utf8')
const dir = mkdtempSync(join(tmpdir(), 'mutate-tonight-probe-'))
process.on('exit', () => rmSync(dir, { recursive: true, force: true }))
const run = file => {
  try { execFileSync(process.execPath, [file, '--self-test'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); return 'pass' }
  catch (e) { return e.status === 1 && String(e.stderr).trim() !== '' ? 'red' : 'error' }
}
const clean = join(dir, 'clean.mjs'); writeFileSync(clean, src)
if (run(SRC) !== 'pass' || run(clean) !== 'pass') { console.log('FAIL: the self-test is not green on clean source.'); process.exit(1) }
console.log('baseline: the self-test passes on the source and on an unmutated copy\n')

const M = [
  ['hue tolerance is 40 degrees', 'export const HUE_TOLERANCE = 10', 'export const HUE_TOLERANCE = 40'],
  ['hue tolerance is 1 degree', 'export const HUE_TOLERANCE = 10', 'export const HUE_TOLERANCE = 1'],
  ['every grey is judged (no saturation floor)', 'export const MIN_SATURATION = 0.15', 'export const MIN_SATURATION = 0'],
  ['nothing is judged (the floor is the maximum)', 'export const MIN_SATURATION = 0.15', 'export const MIN_SATURATION = 1.01'],
  ['hueDiff does not go the short way round', 'return d > 180 ? 360 - d : d }', 'return d }'],
  ['hueDiff keeps the sign', 'const d = Math.abs(a - b) % 360;', 'const d = (a - b) % 360;'],
  ['the event id is not anchored to the end', "match(/_e(\\d+)$/)", "match(/_e(\\d+)/)"],
  ['the light tint alone is read (the dark theme is not)', '[span?.light, span?.dark].map(hueSatOf)', '[span?.light].map(hueSatOf)'],
  ['one theme in tolerance is enough', '.some(src => tints.every(t =>', '.some(src => tints.some(t =>'],
  ['a side needs EVERY chromatic colour to match, not one', '.some(src => tints.every(t =>', '.every(src => tints.every(t =>'],
  ['a tint where the relay has no colour is not INVENTED', "if (away.length + home.length === 0) return 'INVENTED'", ''],
  ['a lone tint is not named', 'if (tinted.length !== 2) return', 'if (tinted.length > 2) return'],
  ['a name with no tint attribute counts as tinted', '.filter(x => x && x.light)', '.filter(x => x)'],
  ['a card with relay colours and no tint is PLAIN-NO-COLOUR', "away.length + home.length === 0 ? 'PLAIN-NO-COLOUR' : 'PLAIN'", "away.length + home.length === 0 ? 'PLAIN' : 'PLAIN-NO-COLOUR'"],
  ['a card whose game the board does not list is judged anyway', "if (!game || typeof game !== 'object') return 'UNJOINED'", ''],
  ['the sides are compared crossed (away against home)', 'sideHueVerdict(tinted[0], away), sideHueVerdict(tinted[1], home)', 'sideHueVerdict(tinted[0], home), sideHueVerdict(tinted[1], away)'],
  ['a grey tint from a side with no grey colour is not a mismatch', "return sources.some(x => x.sat < MIN_SATURATION) ? 'UNJUDGED' : 'OUT'", "return 'UNJUDGED'"],
  ['a grey tint is judged on the chromatic sources', "return sources.some(x => x.sat < MIN_SATURATION) ? 'UNJUDGED' : 'OUT'", "return sources.some(x => x.sat >= MIN_SATURATION) ? 'UNJUDGED' : 'OUT'"],
  ['a tint grey in one theme and chromatic in the other passes', "if (!chromatic.every(Boolean)) return 'OUT'", ""],
  ['a chromatic tint is compared with the grey sources too', "return sources.filter(x => x.sat >= MIN_SATURATION).some(src =>", "return sources.some(src =>"],
  ['a hue mismatch is not named', "if (v.includes('OUT')) return 'HUE-MISMATCH'", ''],
  ['a tint on judged hues alone is not required (unjudged counts as TINTED)', "return v.includes('IN') ? 'TINTED' : 'TINTED-UNJUDGED'", "return 'TINTED'"],
  ['a relay value that is not lower-case hex is a colour', "/^[0-9a-f]{6}$/.test(c))   // the relay's contract", "/^#?[0-9a-fA-F]{6}$/.test(c))   // the relay's contract"],
  ['hueSatOf: the saturation formula uses the wrong half', 'l > 0.5 ? d / (2 - mx - mn) : d / (mx + mn)', 'l > 0.5 ? d / (mx + mn) : d / (2 - mx - mn)'],
  ['hueSatOf: a red below blue goes negative', '(g < b ? 6 : 0)', '0'],
  ['hueSatOf: the blue branch reads the red one', ': (r - g) / d + 4) * 60', ': (b - r) / d + 2) * 60'],
  ['hueSatOf: a hex without its # is refused', "/^#?[0-9a-fA-F]{6}$/.test(v) ? v.replace", "/^#[0-9a-fA-F]{6}$/.test(v) ? v.replace"],
  ['the arm: a non-200 board is read', 'board.status !== 200 || !Array.isArray(board.games)', '!Array.isArray(board.games)'],
  ['the arm: no cards on a board with games is AGREE-able', "board.games.length === 0 ? 'NO-CBB-GAMES-ON-BOARD' : 'NO-CBB-CARDS'", "board.games.length === 0 ? 'NO-CBB-GAMES-ON-BOARD' : 'NONE-TINTED'"],
  ['the arm: an UNJOINED card is not a disagreement', "states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH']", "states.some(x => ['INVENTED', 'LONE-TINT', 'HUE-MISMATCH']"],
  ['the arm: an INVENTED card is not a disagreement', "states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH']", "states.some(x => ['UNJOINED', 'LONE-TINT', 'HUE-MISMATCH']"],
  ['the arm: a LONE-TINT card is not a disagreement', "states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH']", "states.some(x => ['UNJOINED', 'INVENTED', 'HUE-MISMATCH']"],
  ['the arm: a HUE-MISMATCH card is not a disagreement', "states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH']", "states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT']"],
  ['the arm: no tinted card still agrees', "return states.includes('TINTED') ? 'AGREE' : 'NONE-TINTED'", "return 'AGREE'"],
  ['the arm: an empty list of cards agrees', "if (!Array.isArray(states) || states.length === 0) return", "if (!Array.isArray(states)) return"],
  ['the join compares the event ids as they are, not as text', 'String(g.espnEventId) === eventId', 'g.espnEventId === eventId'],
  ['the join takes the first board game whatever its id', 'g && String(g.espnEventId) === eventId', 'g'],
  ['the join keeps the card out of page order', '=> (pageCards ?? []).map(c => {', '=> [...(pageCards ?? [])].reverse().map(c => {'],
  ['the final verdict ignores the CBB arm', "|| uefa !== 'AGREE' || cbbTint !== 'AGREE')", "|| uefa !== 'AGREE')"],
]
let caught = 0, bad = 0
for (const [label, a, b] of M) {
  const n = src.split(a).length - 1
  if (n !== 1) { bad++; console.log(`NOT APPLIED  ${label}  (anchor found ${n} times)`); continue }
  const f = join(dir, 'm.mjs'); writeFileSync(f, src.replace(a, () => b))
  const v = run(f)
  if (v === 'red') { caught++; console.log(`CAUGHT       ${label}`) } else { bad++; console.log(`${v === 'pass' ? 'NOT CAUGHT ' : 'HARNESS ERR '}  ${label}`) }
}
console.log(`\n${M.length} mutations: ${caught} caught, ${bad} not caught, not applied or errored`)
process.exit(bad === 0 ? 0 : 1)
