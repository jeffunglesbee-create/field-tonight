// Rule 90 for scripts/generate-team-ids.mjs (2026-12-08): each mutation breaks ONE condition in a copy of the generator, and the generator's own --self-test must go red; the last group
// breaks the generated file or the snapshot instead and `--check` must refuse. CAUGHT = exit 1 with a message on stderr; a crash or any other exit is a harness error, not a catch; an
// anchor that is missing or not unique applies nothing and fails the harness by name (a mutation that changes nothing proves nothing).
import { readFileSync, writeFileSync, rmSync, mkdtempSync, mkdirSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { join, resolve } from 'node:path'
import { tmpdir } from 'node:os'

const GEN = 'scripts/generate-team-ids.mjs'
const SNAP = 'outbox/team-id-snapshot-2026-12-08.json'
const FS = 'src/TeamIds.fs'
const gen = readFileSync(GEN, 'utf8')
const snap = readFileSync(SNAP, 'utf8')
const fs = readFileSync(FS, 'utf8')
const root = mkdtempSync(join(tmpdir(), 'mutate-team-ids-'))
process.on('exit', () => rmSync(root, { recursive: true, force: true }))

const verdict = e => (e.status === 1 && String(e.stderr).trim() !== '' ? 'red' : 'error')
const run = (file, args, cwd) => {
  try { execFileSync(process.execPath, [file, ...args], { cwd, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }); return 'pass' } catch (e) { return verdict(e) }
}
// A scratch tree with the three files, so `--check` (which reads fixed relative paths) can be pointed at a broken one.
const tree = (name, { genText = gen, snapText = snap, fsText = fs }) => {
  const d = join(root, name)
  mkdirSync(join(d, 'scripts'), { recursive: true }); mkdirSync(join(d, 'outbox'), { recursive: true }); mkdirSync(join(d, 'src'), { recursive: true })
  writeFileSync(join(d, GEN), genText); writeFileSync(join(d, SNAP), snapText); writeFileSync(join(d, FS), fsText)
  return d
}

const base = tree('clean', {})
if (run(resolve(GEN), ['--self-test'], '.') !== 'pass' || run(join(base, GEN), ['--self-test'], base) !== 'pass' || run(join(base, GEN), ['--check'], base) !== 'pass') {
  console.log('FAIL: the self-test and --check are not green on clean source.'); process.exit(1)
}
console.log('baseline: the self-test passes, and --check passes on an unmutated copy of the tree\n')

const once = (text, find, name) => {
  const n = text.split(find).length - 1
  if (n !== 1) { console.log(`HARNESS ERROR: the anchor for "${name}" occurs ${n} times, not once; nothing was mutated.`); process.exit(2) }
  return n
}

// [what is broken, anchor in the generator, replacement] — the generator's --self-test must go red, or failing that `--check` (the generated text no longer matches the committed file).
// Both run in the gate, so a break either one refuses is caught; the output says which.
const G = [
  ['a repeated id is no longer refused', "if (seen.has(r.id)) out.push(", "if (false) out.push("],
  ['an id that is not digits is accepted', "!/^[0-9]+$/.test(r.id)", "false"],
  ['an empty snapshot is accepted', "if (!Array.isArray(rows) || rows.length === 0) return", "if (!Array.isArray(rows)) return"],
  ['a spelling with a stray space is accepted', " || r.spelling !== r.spelling.trim()", ""],
  ['an empty spelling is accepted', "typeof r.spelling !== 'string' || r.spelling === '' ||", "typeof r.spelling !== 'string' ||"],
  ['a missing league is accepted', "if (typeof r.league !== 'string' || r.league === '') out.push", "if (false) out.push"],
  ['a quote in a spelling is not escaped', ".split('\"').join('\\\\\"')", ""],
  ['the backslash is escaped after the quote, so the quote\'s own backslash is doubled', ".split('\\\\').join('\\\\\\\\').split('\"').join('\\\\\"')", ".split('\"').join('\\\\\"').split('\\\\').join('\\\\\\\\')"],
  ['the header count is not the table size', "// ${rows.length} ESPN team ids", "// 0 ESPN team ids"],
  ['a row is written with its league and spelling swapped', "${fsStr(r.id)}, ${fsStr(r.league)}, ${fsStr(r.spelling)}", "${fsStr(r.id)}, ${fsStr(r.spelling)}, ${fsStr(r.league)}"],
  ['the module has another name', 'return `module TeamIds', 'return `module TeamId'],
  ['the generated lookup compares nothing (every id names the first club)', "if i = id then Some(league, spelling) else None", "if true then Some(league, spelling) else None"],
]

const results = []
for (const [what, find, replace] of G) {
  once(gen, find, what)
  const mutated = gen.replace(find, () => replace)
  if (mutated === gen) { console.log(`HARNESS ERROR: "${what}" changed nothing.`); process.exit(2) }
  const d = tree(`g${results.length}`, { genText: mutated })
  const st = run(join(d, GEN), ['--self-test'], d)
  if (st === 'red') results.push([what + '  [self-test]', 'red'])
  else if (st === 'pass') results.push([what + '  [--check]', run(join(d, GEN), ['--check'], d)])
  else results.push([what, 'error'])
}

// [what is broken, which file] — `--check` must refuse. The three files are mutated one at a time, each in its own tree.
const swap = (text, find, replace, name) => { once(text, find, name); return text.replace(find, () => replace) }
const C = [
  ['one id in the generated file is edited by hand', { fsText: swap(fs, '"307", "EFL League One", "Plymouth"', '"307", "EFL League One", "Plymouth Argyle"', 'hand edit') }],
  ['a row is deleted from the generated file', { fsText: swap(fs, '    "280", "EFL League Two", "Barnet"\n', '', 'row deleted') }],
  ['a row is added to the generated file by hand', { fsText: swap(fs, '    "280", "EFL League Two", "Barnet"\n', '    "280", "EFL League Two", "Barnet"\n    "1", "EPL", "Nobody FC"\n', 'row added') }],
  ['the snapshot changes and the generated file is not regenerated', { snapText: swap(snap, '"spelling": "Barnet"', '"spelling": "Barnet FC"', 'snapshot edit') }],
  ['the snapshot repeats an id (the generator refuses to write, and --check must not pass)', { snapText: swap(snap, '"id": "280"', '"id": "307"', 'snapshot duplicate') }],
]
for (const [what, files] of C) {
  const d = tree(`c${results.length}`, files)
  results.push([what, run(join(d, GEN), ['--check'], d)])
}

let notCaught = 0
for (const [what, v] of results) {
  console.log(`${v === 'red' ? 'CAUGHT    ' : v === 'pass' ? 'NOT CAUGHT' : 'ERROR     '}  ${what}`)
  if (v !== 'red') notCaught += 1
}
console.log(`\n${results.length - notCaught} of ${results.length} mutations caught (${G.length} against the generator's self-test, ${C.length} against --check)`)
process.exit(notCaught ? 1 : 0)
