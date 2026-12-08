// Rule 90 for scripts/tint-census.mjs (2026-12-08): each mutation breaks ONE condition of one of its pure functions in a copy of the script, and the script's own --self-test must go red.
// CAUGHT = exit 1 with a failure line on stderr; a crash or any other exit is a harness error, not a catch; an anchor that is missing or not unique applies nothing and fails the harness by
// name (a mutation that changes nothing proves nothing). The live read of the page (main) is not exercised here: it needs a browser and the deployed page, and the runner is its proof.
import { readFileSync, writeFileSync, rmSync, mkdtempSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import { tmpdir } from 'node:os'

const SRC = 'scripts/tint-census.mjs'
const src = readFileSync(SRC, 'utf8')
const dir = mkdtempSync(join(tmpdir(), 'mutate-tint-census-'))
process.on('exit', () => rmSync(dir, { recursive: true, force: true }))
const run = file => {
  try { execFileSync(process.execPath, [file, '--self-test'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); return 'pass' }
  catch (e) { return e.status === 1 && String(e.stderr).trim() !== '' ? 'red' : 'error' }
}
const clean = join(dir, 'clean.mjs'); writeFileSync(clean, src)
if (run(SRC) !== 'pass' || run(clean) !== 'pass') { console.log('FAIL: the self-test is not green on clean source.'); process.exit(1) }
console.log('baseline: the self-test passes on the source and on an unmutated copy\n')

const M = [
  ['the separator no longer knows the away-at-home sign', 'export const SEPARATOR = / (?:@|vs|v) /', 'export const SEPARATOR = / (?:vs|v) /'],
  ['the separator no longer knows "v"', 'export const SEPARATOR = / (?:@|vs|v) /', 'export const SEPARATOR = / (?:@|vs) /'],
  ['the separator no longer knows "vs"', 'export const SEPARATOR = / (?:@|vs|v) /', 'export const SEPARATOR = / (?:@|v) /'],
  ['the separator matches a bare letter v inside a name', 'export const SEPARATOR = / (?:@|vs|v) /', 'export const SEPARATOR = /(?:@|vs|v)/'],
  ['an empty text is split into a side', "typeof text === 'string' && text !== '' ? text.split(SEPARATOR) : []", "typeof text === 'string' ? text.split(SEPARATOR) : []"],
  ['two tinted names are not TINTED', "if (n === 2) return 'TINTED'", "if (n === 2) return 'PLAIN'"],
  ['one tinted name counts as TINTED', "if (n === 1) return 'LONE-TINT'", "if (n === 1) return 'TINTED'"],
  ['one tinted name counts as PLAIN', "if (n === 1) return 'LONE-TINT'", "if (n === 1) return 'PLAIN'"],
  ['more than two tinted names count as TINTED', "if (n > 2) return 'MALFORMED'", "if (n > 2) return 'TINTED'"],
  ['a single line is PLAIN', "? 'PLAIN' : 'SINGLE-LINE'", "? 'PLAIN' : 'PLAIN'"],
  ['a two-sided card with no tint is SINGLE-LINE', "? 'PLAIN' : 'SINGLE-LINE'", "? 'SINGLE-LINE' : 'SINGLE-LINE'"],
  ['an empty teams text is not NO-TEAMS', "if (teams === null || teams === undefined || teams === '') return 'NO-TEAMS'", "if (teams === null || teams === undefined) return 'NO-TEAMS'"],
  ['a missing spans list is not read as none', "const n = Array.isArray(spans) ? spans.length : 0", "const n = spans.length"],
  ['the two-sided denominator leaves out the lone tints', "v.twoSided = v.TINTED + v.PLAIN + v['LONE-TINT'] + v.MALFORMED", "v.twoSided = v.TINTED + v.PLAIN + v.MALFORMED"],
  ['the overall denominator leaves out the plain cards', "const twoSided = total.TINTED + total.PLAIN + total['LONE-TINT'] + total.MALFORMED", "const twoSided = total.TINTED + total['LONE-TINT'] + total.MALFORMED"],
  ['the overall denominator counts the single lines', "const twoSided = total.TINTED + total.PLAIN + total['LONE-TINT'] + total.MALFORMED", "const twoSided = total.TINTED + total.PLAIN + total['LONE-TINT'] + total.MALFORMED + total['SINGLE-LINE']"],
  ['the list of plain cards leaves out the lone tints', "if (st === 'PLAIN' || st === 'LONE-TINT') plain.push", "if (st === 'PLAIN') plain.push"],
  ['the list of plain cards includes the tinted ones', "if (st === 'PLAIN' || st === 'LONE-TINT') plain.push", "if (st === 'PLAIN' || st === 'LONE-TINT' || st === 'TINTED') plain.push"],
  ['the overall count is not incremented', 'total[st] += 1', 'total[st] += 0'],
  ['a card with no section is dropped', "const sport = c.sport ?? '(no section)'", "const sport = c.sport ?? 'x'"],
  ['no cards read is READ', "summary.cards > 0 ? 'READ' : NO_CARDS", "'READ'"],
  ['the percent rounds to a whole number', 'Math.round((1000 * num) / den) / 10', 'Math.round((100 * num) / den)'],
  ['an empty denominator is zero percent', 'den > 0 ? Math.round((1000 * num) / den) / 10 : null', 'den > 0 ? Math.round((1000 * num) / den) / 10 : 0'],
  ['text after the date is still a request for that day', String.raw`/^\d{4}-\d{2}-\d{2}$/.test(raw.trim())`, String.raw`/^\d{4}-\d{2}-\d{2}/.test(raw.trim())`],
  ['text before the date is still a request for that day', String.raw`/^\d{4}-\d{2}-\d{2}$/.test(raw.trim())`, String.raw`/\d{4}-\d{2}-\d{2}$/.test(raw.trim())`],
  ['the requested day is passed on untrimmed', "? raw.trim() : null)", "? raw : null)"],
  ['a number is read as a day', "typeof raw === 'string' && /", "/"],
  ['the share is taken over all cards', "v.twoSided > 0 ? percent(v.TINTED, v.twoSided) + '%' : 'n/a'", "v.cards > 0 ? percent(v.TINTED, v.cards) + '%' : 'n/a'"],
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
