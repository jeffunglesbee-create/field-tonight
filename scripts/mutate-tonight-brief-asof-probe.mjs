// Rule 90 for scripts/tonight-brief-asof-probe.mjs (2026-12-18): each mutation breaks ONE condition of one of its pure functions in a copy of the probe, and the probe's own --self-test must go red.
// CAUGHT = exit 1 with a failure line on stderr; a crash or any other exit is a harness error, not a catch; an anchor that is missing or not unique applies nothing and fails the harness by name (a
// mutation that changes nothing proves nothing). The browser half (main) is not exercised here: it needs a browser and the deployed page, and the first runner run is its proof.
// Usage: node scripts/mutate-tonight-brief-asof-probe.mjs
import { readFileSync, writeFileSync, rmSync, mkdtempSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join } from 'node:path'
import { tmpdir } from 'node:os'

const SRC = 'scripts/tonight-brief-asof-probe.mjs'
const src = readFileSync(SRC, 'utf8')
const dir = mkdtempSync(join(tmpdir(), 'mutate-brief-asof-probe-'))
process.on('exit', () => rmSync(dir, { recursive: true, force: true }))
const run = file => {
  try { execFileSync(process.execPath, [file, '--self-test'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); return 'pass' }
  catch (e) { return e.status === 1 && String(e.stderr).trim() !== '' ? 'red' : 'error' }
}
const clean = join(dir, 'clean.mjs'); writeFileSync(clean, src)
if (run(SRC) !== 'pass' || run(clean) !== 'pass') { console.log('FAIL: the self-test is not green on clean source.'); process.exit(1) }
console.log('baseline: the self-test passes on the source and on an unmutated copy\n')

const M = [
  // the rule as a number
  ['the 4 minutes of slack are dropped', '+ TICK_MS + SLACK_MS', '+ TICK_MS'],
  ['the next tick is dropped (the slack alone)', '(writtenMs % TICK_MS) + TICK_MS + SLACK_MS', '(writtenMs % TICK_MS) + SLACK_MS'],
  ['the write time is not floored to its quarter hour', 'writtenMs - (writtenMs % TICK_MS) + TICK_MS + SLACK_MS', 'writtenMs + TICK_MS + SLACK_MS'],
  ['the cutoff is inclusive', 'return nowMs > labelFromMs(written)', 'return nowMs >= labelFromMs(written)'],
  ['every brief type is labelled', "if (brief?.brief_type !== 'game_live') return null", ''],
  ['a brief with no usable time is labelled', 'if (written === null) return null', ''],
  ['the label is in UTC', "timeZone: 'America/New_York', hour: 'numeric'", "timeZone: 'UTC', hour: 'numeric'"],
  ['the label is on a 24-hour clock', "hourCycle: 'h12' }).formatToParts", "hourCycle: 'h23' }).formatToParts"],
  ['an impossible date is accepted', 'return dt.getUTCMonth() === mo - 1 && dt.getUTCDate() === d ? ms : null', 'return ms'],
  ['a stamp with trailing text is accepted', '(\\d{2}):(\\d{2}):(\\d{2})$/.exec(s.trim())', '(\\d{2}):(\\d{2}):(\\d{2})/.exec(s.trim())'],
  ['an ISO stamp with a T is accepted', '(\\d{2}) (\\d{2}):(\\d{2}):(\\d{2})$/', '(\\d{2})[ T](\\d{2}):(\\d{2}):(\\d{2})$/'],
  ['the stamp is not trimmed', '.exec(s.trim())', '.exec(s)'],
  // the join and the brief found by its text
  ['the join does not strip the espn: prefix', "raw.startsWith('espn:') ? raw.slice(5) : raw", 'raw'],
  ['the join takes a game with no event id for event "null"', 'game.espn_event_id != null && String(game.espn_event_id) === stripped', 'String(game.espn_event_id) === stripped'],
  ['the shown brief is found without its text', "typeof b.brief_text === 'string' && b.brief_text.trim() === String(shownText ?? '').trim())", "typeof b.brief_text === 'string')"],
  ['the shown brief is found without the join', '(briefs ?? []).filter(b => joins(game, b) && ', '(briefs ?? []).filter(b => '],
  ['the brief text is compared untrimmed', 'b.brief_text.trim() === String(shownText', 'b.brief_text === String(shownText'],
  // one row, judged
  ['a card whose brief is in no payload brief is not named', "if (matches.length === 0) return { cls: 'UNMATCHED', want: undefined }", ''],
  ['a threshold inside the read window is judged anyway', "if (lo !== hi) return { cls: 'BORDERLINE', want: undefined }", ''],
  ['two payload briefs that disagree are not named', "if (wants.size > 1) return { cls: 'AMBIGUOUS', want: undefined }", ''],
  ['two labels on one row are not named', "if (shownLabels.length > 1) return { cls: 'DUPLICATE', want }", ''],
  ['a label in the wrong format is not named', "if (got !== null && !LABEL_RE.test(got)) return { cls: 'BAD-FORMAT', want }", ''],
  ['a label on a current brief passes', "got === null ? 'PLAIN-OK' : 'LABEL-ON-CURRENT'", "'PLAIN-OK'"],
  ['a missing label on a stale brief passes', "if (got === null) return { cls: 'LABEL-MISSING', want }", "if (got === null) return { cls: 'PLAIN-OK', want }"],
  ['a label with the wrong time passes', "got === want ? 'LABEL-OK' : 'LABEL-WRONG'", "'LABEL-OK'"],
  ['the label format accepts UTC', "/^as of \\d{1,2}:\\d\\d (AM|PM) ET$/", "/^as of \\d{1,2}:\\d\\d (AM|PM|UTC) ?(ET)?$/"],
  // the lead story
  ['the lead story is not compared with the reader row', 'return JSON.stringify(heroLabels) === JSON.stringify(want) ?', 'return true ?'],
  ['a lead whose game has no reader row may carry a label', 'const want = readerLabels ?? []', 'const want = readerLabels ?? heroLabels'],
  // the verdict
  ['a wrong row does not fail the run', 'rows.some(r => WRONG.includes(r.cls))', 'false'],
  ['a page error does not fail the run', 'if (pageErrors > 0 || ', 'if ('],
  ['a run that read no stale brief is a PASS', "if (!staleSeen) return 'NO-STALE'", "if (!staleSeen) return 'PASS'"],
  ['an unreadable row counts as a stale brief seen', 'r.want !== null && r.want !== undefined', 'r.want !== null'],
  ['the Dossier is not needed for a PASS', "ok('flip') && ok('edition-reader') && ok('dossier')", "ok('flip') && ok('edition-reader')"],
  ['the Edition reader is not needed for a PASS', "ok('flip') && ok('edition-reader') && ok('dossier')", "ok('flip') && ok('dossier')"],
  ['the flip card is not needed for a PASS', "ok('flip') && ok('edition-reader') && ok('dossier')", "ok('edition-reader') && ok('dossier')"],
  ['a run that drew no flip card is not NOT-READ', "if (!rows.some(r => r.surface === 'flip')) return 'NOT-READ'", ''],
]
// one mutation per defect class: the class is dropped from WRONG (the whole line is the anchor, so it is unique even though the self-test writes the same names out)
const WRONG_LINE = "export const WRONG = ['DUPLICATE', 'BAD-FORMAT', 'LABEL-ON-CURRENT', 'LABEL-MISSING', 'LABEL-WRONG', 'UNMATCHED', 'AMBIGUOUS', 'HERO-MISMATCH']"
for (const c of ['DUPLICATE', 'BAD-FORMAT', 'LABEL-ON-CURRENT', 'LABEL-MISSING', 'LABEL-WRONG', 'UNMATCHED', 'AMBIGUOUS', 'HERO-MISMATCH'])
  M.push([`${c} is not a defect class`, WRONG_LINE, WRONG_LINE.replace(`'${c}', `, '').replace(`, '${c}']`, ']')])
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
