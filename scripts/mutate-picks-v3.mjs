// Rule 90 for scripts/archive-streams-ledger.mjs and scripts/picks-v3-compare.mjs: break their pure logic one claim at a time, in a COPY next to the original, and require the original's --self-test to go red.
// A mutant whose anchor is not in the file exactly once is NOT APPLIED and fails the run. Usage: node scripts/mutate-picks-v3.mjs
import { readFileSync, writeFileSync, rmSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const HERE = dirname(fileURLToPath(import.meta.url));
const MUTANTS = [
  ['archive-streams-ledger.mjs', 'a dry run counted as a fill', "artifact?.mode !== 'apply' ? [] :", ""],
  ['archive-streams-ledger.mjs', 'a row that already had a value counted', "r?.kind === 'filled'", "(r?.kind === 'filled' || r?.kind === 'already-had-value')"],
  ['archive-streams-ledger.mjs', 'a row counted twice', "if (!byId.has(r.id)) byId.set(r.id, r);", "byId.set(r.id + Math.random(), r);"],
  ['archive-streams-ledger.mjs', 'the later apply owning the row', "if (!byId.has(r.id)) byId.set(r.id, r);", "byId.set(r.id, r);"],
  ['archive-streams-ledger.mjs', 'not sorted by date', ".sort((x, y) => x.date.localeCompare(y.date) || x.id.localeCompare(y.id))", ""],
  ['picks-v3-compare.mjs', 'a changed Scout pick not seen', "scoutIdChanged: (before?.scout?.gameId ?? null) !== (after?.scout?.gameId ?? null),", "scoutIdChanged: false,"],
  ['picks-v3-compare.mjs', 'a window on one side only ignored', "const windows = [...new Set([...Object.keys(b), ...Object.keys(a)])];", "const windows = Object.keys(b);"],
  ['picks-v3-compare.mjs', 'a changed Field pick not seen', "fieldChanged: (before?.field?.gameId ?? null) !== (after?.field?.gameId ?? null),", "fieldChanged: false,"],
  ['picks-v3-compare.mjs', 'held to chosen not counted', "d.cmp.scoutBefore === 'held-on-broadcast' && d.cmp.scoutAfter === 'chosen'", "false"],
  ['picks-v3-compare.mjs', 'chosen to held not counted', "d.cmp.scoutBefore === 'chosen' && d.cmp.scoutAfter === 'held-on-broadcast'", "false"],
  ['picks-v3-compare.mjs', 'games gained not summed', "days.reduce((a, d) => a + d.gained, 0)", "0"],
  ['picks-v3-compare.mjs', 'a change with no game gained not set apart', "n((d) => d.gained === 0 && (d.cmp.scoutIdChanged || d.cmp.deepWindowsChanged > 0))", "0"],
];
let caught = 0; const problems = [];
for (const [file, name, find, replace] of MUTANTS) {
  const src = join(HERE, file), copy = join(HERE, `.mutant-${file}`);
  const text = readFileSync(src, 'utf8');
  const n = text.split(find).length - 1;
  if (n !== 1) { problems.push(`NOT APPLIED  ${file}: ${name}: the anchor occurs ${n} times`); continue; }
  writeFileSync(copy, text.replace(find, () => replace));
  const r = spawnSync(process.execPath, [copy, '--self-test'], { encoding: 'utf8' });
  rmSync(copy, { force: true });
  if (r.status === 0) problems.push(`SURVIVED     ${file}: ${name}`); else { caught++; console.log(`CAUGHT       ${file}: ${name}`); }
}
console.log(`\n${MUTANTS.length} mutations: ${caught} caught, ${problems.length} not (survived or not applied)`);
if (problems.length) { console.error(problems.join('\n')); process.exit(1); }
