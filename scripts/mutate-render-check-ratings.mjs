// Rule 90 for the render check's "every field" checks (2026-12-12): break the page on purpose, run the real browser check, and require that the check NAMED for the claim goes red.
// The F# suite's mutation table (scripts/mutations.mjs) cannot reach these checks: it runs the suite, and these run the built page in Chromium. This harness is the same discipline for them.
//
//   node scripts/mutate-render-check-ratings.mjs [--ids a,b,c] [--out file.json]   run the mutants (each one: compile, assemble public/, run render-check.mjs; ~5 minutes each)
//   node scripts/mutate-render-check-ratings.mjs --self-test                      the verdict rules and the anchors, no browser
//
// Each mutant names (a) the edit, (b) a substring of the render-check row that must be among the failing rows. CAUGHT only when render-check exits non-zero AND a failing row carries that substring:
// a different row failing is CAUGHT-WRONG-CHECK, and an exit of 0 is SURVIVED. An anchor that is not in the file exactly once is ANCHOR-STALE and nothing is mutated (a mutation that did not apply proves nothing).
// The tree is restored and rebuilt at the end, and the run says `checked N of M`. Needs a Chromium: PW_USE_SYSTEM_CHROMIUM=1 in a Claude Code cloud container.
import { readFileSync, writeFileSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { join, dirname } from 'node:path'
import { fileURLToPath } from 'node:url'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const DV = 'src/DossierView.fs'

/** From the F# mutation table, by id: the edit is not copied, so the two cannot drift. */
const fromTable = (table, id, expect) => {
  const m = table.find(x => x.id === id)
  if (!m) throw new Error(`the mutation table has no ${id}`)
  return { id: `rc-${id}`, edits: [{ file: m.file, find: m.find, replace: m.replace }], expect }
}

export const mutants = table => [
  { id: 'rc-all-files-closed', edits: [{ file: DV, find: '            details.setAttribute ("open", "")\n', replace: '' }], expect: 'under the four headline rows' },
  { id: 'rc-all-data-path-dropped', edits: [{ file: DV, find: '                    tr.setAttribute ("data-path", f.Key + "." + r.Path)\n', replace: '' }], expect: 'each row carries its exact vendor path' },
  { id: 'rc-all-tooltip-dropped', edits: [{ file: DV, find: '                    label.setAttribute ("title", r.Path)\n', replace: '' }], expect: 'each row carries its exact vendor path' },
  { id: 'rc-all-source-dropped', edits: [{ file: DV, find: '            block.appendChild details |> ignore\n        block.appendChild (el "p" "dossier__line dossier__source" ("Source: " + source)) |> ignore\n', replace: '            block.appendChild details |> ignore\n' }], expect: 'under the four headline rows' },
  { id: 'rc-all-empty-file-draws-table', edits: [{ file: DV, find: '            if count > 0 then details.appendChild table |> ignore\n', replace: '            details.appendChild table |> ignore\n' }], expect: 'a game whose two sides the vendor lists' },
  { id: 'rc-all-empty-file-wording', edits: [{ file: DV, find: '"no row for either side"', replace: '"no values"' }], expect: 'a game whose two sides the vendor lists' },
  { id: 'rc-all-sub-headings-dropped', edits: [{ file: DV, find: '                if sec.Heading <> "" then\n', replace: '                if false then\n' }], expect: 'each file draws EVERY leaf' },
  { id: 'rc-all-file-not-collapsible', edits: [{ file: DV, find: '            let details = el "details" "dossier__file" ""\n', replace: '            let details = el "div" "dossier__file" ""\n' }], expect: "clicking a file" },
  // The two "no block of the other sport" checks sit AFTER the collapse check, which clicks the SP+ file: a mutant that renames the block's own test id makes that click time out and the run ends before they
  // are reached (the first draft of these two did exactly that: CAUGHT-WRONG-CHECK, 4 red, the named check never ran). So each mutant ADDS a second block under the other sport's id and leaves the first untouched.
  { id: 'rc-all-football-also-draws-a-basketball-block', edits: [{ file: DV, find: '    ratingsBlock panel g "Ratings, every field" "dossier-cfb-ratings-all" (Splits.cfbRatingsFor (ctx.Cfb ()) g)\n', replace: '    ratingsBlock panel g "Ratings, every field" "dossier-cfb-ratings-all" (Splits.cfbRatingsFor (ctx.Cfb ()) g)\n    ratingsBlock panel g "Ratings, every field" "dossier-cbb-ratings-all" (Splits.cfbRatingsFor (ctx.Cfb ()) g)\n' }], expect: 'a football Dossier draws no basketball all-fields block' },
  { id: 'rc-all-basketball-also-draws-a-football-block', edits: [{ file: DV, find: '    ratingsBlock panel g "Ratings, every field" "dossier-cbb-ratings-all" (Splits.cbbRatingsFor (ctx.Cbb ()) g)\n', replace: '    ratingsBlock panel g "Ratings, every field" "dossier-cbb-ratings-all" (Splits.cbbRatingsFor (ctx.Cbb ()) g)\n    ratingsBlock panel g "Ratings, every field" "dossier-cfb-ratings-all" (Splits.cbbRatingsFor (ctx.Cbb ()) g)\n' }], expect: 'the basketball block draws no football all-fields block' },
  { id: 'rc-all-cells-nowrap', edits: [
      { file: 'site/index.html', find: '  .dossier__ratings-table { table-layout: fixed; }\n', replace: '  .dossier__ratings-table { table-layout: auto; }\n' },
      { file: 'site/index.html', find: '  .dossier__ratings-table th, .dossier__ratings-table td { overflow-wrap: anywhere; }\n', replace: '  .dossier__ratings-table th, .dossier__ratings-table td { white-space: nowrap; }\n' } ], expect: 'at 390 px: no file' },
  fromTable(table, 'tonight-vendor-tree-number-four-decimals', 'each file draws EVERY leaf'),
  fromTable(table, 'tonight-ratings-home-away-swapped', 'each file draws EVERY leaf'),
  fromTable(table, 'tonight-vendor-tree-null-printed-blank', 'no cell is blank'),
]

/** Pure. The red rows of a render-check run: `FAIL  <name>`. */
export const failingChecks = out => String(out).split('\n').filter(l => /^FAIL\s\s/.test(l)).map(l => l.replace(/^FAIL\s+/, '').trim())

/** Pure. */
export const verdictOf = ({ exitCode, failing, expect }) =>
  exitCode === 0 ? 'SURVIVED' : failing.some(n => n.includes(expect)) ? 'CAUGHT' : failing.length === 0 ? 'CRASHED' : 'CAUGHT-WRONG-CHECK'

/** Pure. Each edit's anchor must occur exactly once in the file's text; returns the mutated text or throws. */
export const applyOnce = (text, find, replace) => {
  const n = text.split(find).length - 1
  if (n !== 1) throw new Error(`anchor occurs ${n} times, not once: ${JSON.stringify(find.slice(0, 70))}`)
  return text.replace(find, () => replace)
}

const sha = s => createHash('sha256').update(s).digest('hex').slice(0, 12)
const sh = (cmd, args, timeout) => spawnSync(cmd, args, { cwd: ROOT, encoding: 'utf8', timeout, maxBuffer: 64 * 1024 * 1024 })
const build = () => {
  const f = sh('dotnet', ['fable', 'src/Tonight.fsproj', '--outDir', 'build'], 300000)
  if (f.status !== 0) return { ok: false, out: (f.stdout ?? '') + (f.stderr ?? '') }
  const s = sh('node', ['scripts/build-site.mjs'], 120000)
  return { ok: s.status === 0, out: (s.stdout ?? '') + (s.stderr ?? '') }
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  eq('a row that went red is named', failingChecks('PASS  a\nFAIL  b row\n      -> detail\nPASS  c'), ['b row'])
  eq('an exit of 0 is SURVIVED', verdictOf({ exitCode: 0, failing: [], expect: 'x' }), 'SURVIVED')
  eq('the named row red is CAUGHT', verdictOf({ exitCode: 1, failing: ['a x b'], expect: 'x' }), 'CAUGHT')
  eq('another row red is CAUGHT-WRONG-CHECK', verdictOf({ exitCode: 1, failing: ['a y b'], expect: 'x' }), 'CAUGHT-WRONG-CHECK')
  eq('a non-zero exit with no red row is CRASHED', verdictOf({ exitCode: 1, failing: [], expect: 'x' }), 'CRASHED')
  eq('an anchor present once applies', applyOnce('a b c', ' b ', ' B '), 'aB c'.replace('aB', 'a B'))
  for (const [n, t] of [['absent', 'a c'], ['twice', 'a b b c']]) { let threw = false; try { applyOnce(t, 'b', 'B') } catch { threw = true } eq(`an anchor ${n} is refused`, threw, true) }
  const n0 = bad.length; eq('MUST-FAIL', verdictOf({ exitCode: 0, failing: [], expect: 'x' }), 'CAUGHT')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  return import('./mutations.mjs').then(({ MUTATIONS }) => {
    const ms = mutants(MUTATIONS)
    const texts = new Map()
    for (const m of ms) for (const e of m.edits) {
      if (!texts.has(e.file)) texts.set(e.file, readFileSync(join(ROOT, e.file), 'utf8'))
      try { applyOnce(texts.get(e.file), e.find, e.replace) } catch (x) { bad.push(`${m.id}: ${x.message}`) }
    }
    if (new Set(ms.map(m => m.id)).size !== ms.length) bad.push('two mutants share an id')
    if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
    console.log(`mutate-render-check-ratings self-test: ok (${ms.length} mutants, every anchor occurs exactly once in the tree; the deliberately wrong expectation was refused)`)
  })
}

const main = async () => {
  const { MUTATIONS } = await import('./mutations.mjs')
  const all = mutants(MUTATIONS)
  const idsArg = process.argv.includes('--ids') ? process.argv[process.argv.indexOf('--ids') + 1].split(',') : null
  const picked = idsArg ? all.filter(m => idsArg.includes(m.id)) : all
  if (idsArg && picked.length !== idsArg.length) { console.error(`unknown id(s): ${idsArg.filter(i => !all.some(m => m.id === i)).join(', ')}`); process.exit(2) }
  const outFile = process.argv.includes('--out') ? process.argv[process.argv.indexOf('--out') + 1] : null
  const originals = new Map()
  const read = f => { if (!originals.has(f)) originals.set(f, readFileSync(join(ROOT, f), 'utf8')); return originals.get(f) }
  const restoreAll = () => { for (const [f, t] of originals) writeFileSync(join(ROOT, f), t) }
  const records = []
  try {
    for (const m of picked) {
      const rec = { id: m.id, expect: m.expect, files: [...new Set(m.edits.map(e => e.file))] }
      try { for (const e of m.edits) { read(e.file); writeFileSync(join(ROOT, e.file), applyOnce(readFileSync(join(ROOT, e.file), 'utf8'), e.find, e.replace)) } }
      catch (x) { restoreAll(); rec.verdict = 'ANCHOR-STALE'; rec.note = x.message; records.push(rec); console.log(`ANCHOR-STALE       ${m.id}  ${x.message}`); continue }
      const b = build()
      if (!b.ok) { restoreAll(); rec.verdict = 'DOES-NOT-COMPILE'; rec.note = b.out.split('\n').filter(l => /error/i.test(l)).slice(0, 2).join(' | ').slice(0, 300); records.push(rec); console.log(`DOES-NOT-COMPILE   ${m.id}  ${rec.note}`); continue }
      const r = sh('node', ['scripts/render-check.mjs'], 900000)
      const out = (r.stdout ?? '') + (r.stderr ?? '')
      const failing = failingChecks(out)
      restoreAll()
      rec.verdict = verdictOf({ exitCode: r.status, failing, expect: m.expect })
      rec.failingCount = failing.length
      rec.failing = failing.slice(0, 4).map(n => n.slice(0, 160))
      records.push(rec)
      console.log(`${rec.verdict.padEnd(18)} ${m.id}  (${failing.length} red: ${failing.slice(0, 2).map(n => n.slice(0, 90)).join(' | ')})`)
    }
  } finally { restoreAll() }
  const clean = build()
  const back = [...originals].every(([f, t]) => readFileSync(join(ROOT, f), 'utf8') === t)
  const tally = records.reduce((t, r) => (t[r.verdict] = (t[r.verdict] ?? 0) + 1, t), {})
  console.log(JSON.stringify(tally), `\nchecked ${records.length} of ${all.length} render-check mutants; source restored ${back}; clean rebuild ${clean.ok ? 'built' : 'FAILED'}`)
  if (outFile) writeFileSync(join(ROOT, outFile), JSON.stringify({ generated_at: new Date().toISOString(), checked: records.length, of: all.length, sourceRestored: back, cleanRebuild: clean.ok, tally, records }, null, 2) + '\n')
  process.exit(records.length === picked.length && records.every(r => r.verdict === 'CAUGHT') && back && clean.ok ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) process.argv.includes('--self-test') ? await selfTest() : await main()
