// Rule 90 for scripts/live-card-probe.mjs: break its pure judgements one claim at a time, in a COPY next to it, and require its own --self-test to go red. A mutant whose anchor is not in the file exactly once
// is NOT APPLIED and fails the run. Usage: node scripts/mutate-live-card-probe.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs'
import { spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const HERE = dirname(fileURLToPath(import.meta.url))
const SRC = join(HERE, 'live-card-probe.mjs'), COPY = join(HERE, '.mutant-live-card-probe.mjs')
const text = readFileSync(SRC, 'utf8')
const MUTANTS = [
  ['the bare event id not a brief key', "return ev ? [String(gameId), ev[1], `espn:${ev[1]}`] : [String(gameId)]", "return [String(gameId)]"],
  ['the espn: form not a brief key', "[String(gameId), ev[1], `espn:${ev[1]}`]", "[String(gameId), ev[1]]"],
  ['a text matching no brief called whole', "whole: equalsABrief }", "whole: true }"],
  ['the cut-ellipsis reason not reported', "const endsInCutEllipsis = t.endsWith('…') && !briefs.some(b => b.endsWith('…'))", "const endsInCutEllipsis = false"],
  ['the prefix reason not reported', "briefs.some(b => b.length > t.length && b.startsWith(t.replace(/…$/, '').trimEnd()))", "false"],
  ['a brief that ends in its own ellipsis called cut', "t.endsWith('…') && !briefs.some(b => b.endsWith('…'))", "t.endsWith('…')"],
  ['whitespace not ignored', "const t = String(pageText ?? '').trim()", "const t = String(pageText ?? '')"],
  ['a preview ending at an abbreviation accepted', "(x.match(/([A-Za-z]*)\\.$/)?.[1].length ?? 0) >= 3 || !/[A-Za-z]\\.$/.test(x)", "true"],
  ['a preview that is not a sentence end accepted', "&& realEnd(p)))", "))"],
  ['an ellipsis preview not reported', "endsInEllipsis: p.endsWith('…')", "endsInEllipsis: false"],
  ['a null field counted as not whole', "[r.cardWhole, r.dossierWhole, r.previewWhole].some(v => v === false)", "[r.cardWhole, r.dossierWhole, r.previewWhole].some(v => v !== true)"],
  ['a card with a false preview not bad', "[r.cardWhole, r.dossierWhole, r.previewWhole].some(v => v === false)", "[r.cardWhole, r.dossierWhole].some(v => v === false)"],
  ['preview not-whole not counted', "previewNotWhole: n(r => r.previewWhole === false)", "previewNotWhole: 0"],
  ['a debrief with no brief counted as judged', "judged: n(r => r.judged)", "judged: n(r => r.cardWhole !== null)"],
  ['stale without the hours test', "r.finalizedAt === null && r.startedOverHoursAgo !== null && r.startedOverHoursAgo >= minHours", "r.finalizedAt === null"],
  ['stale threshold off by one hour', "r.startedOverHoursAgo >= minHours)", "r.startedOverHoursAgo > minHours + 1)"],
  ['a finalized game counted as stale', "const stale = rows.filter(r => r.finalizedAt === null && r.startedOverHoursAgo !== null && r.startedOverHoursAgo >= minHours)", "const stale = rows.filter(r => r.finalizedAt !== undefined && r.startedOverHoursAgo !== null && r.startedOverHoursAgo >= minHours)"],
  ['blank means has a debrief', "staleShownBlank: stale.filter(r => !r.hasDebrief).length", "staleShownBlank: stale.filter(r => r.hasDebrief).length"],
  ['status texts not tallied per row', "(m[r.statusText] ?? 0) + 1", "1"],
]
let caught = 0; const problems = []
for (const [name, find, replace] of MUTANTS) {
  const n = text.split(find).length - 1
  if (n !== 1) { problems.push(`NOT APPLIED  ${name}: the anchor occurs ${n} times`); continue }
  writeFileSync(COPY, text.replace(find, () => replace))
  const r = spawnSync(process.execPath, [COPY, '--self-test'], { encoding: 'utf8' })
  if (r.status === 0) problems.push(`SURVIVED     ${name}`); else { caught++; console.log(`CAUGHT       ${name}`) }
}
rmSync(COPY, { force: true })
console.log(`\n${MUTANTS.length} mutations: ${caught} caught, ${problems.length} not (survived or not applied)`)
if (problems.length) { console.error(problems.join('\n')); process.exit(1) }
