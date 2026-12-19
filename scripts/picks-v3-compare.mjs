#!/usr/bin/env node
// field-tonight: what did the relay's streams backfill change in the reconstructed picks? (docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md, task D.)
// For every day that has a v3 record (outbox/picks/reconstructed-v3/<day>.json, the picks over the archive AFTER the backfill) it compares against the record the page used before, v2 where one exists, else v1,
// and counts, per day: games the backfill filled that day (from outbox/archive-streams-filled-ledger.json), whether Scout's Pick changed and how, and how many Deep Cuts windows changed. Counts and ids only.
// The coverage line says how many days were compared of how many v3 days exist, and how many had no earlier record to compare with (Rule 91).
// Usage: node scripts/picks-v3-compare.mjs --self-test | node scripts/picks-v3-compare.mjs
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';

/** One day's comparison of a later record against an earlier one. Both are reconstruction JSON. Pure. */
export const compareDay = (before, after) => {
  const deep = (r) => Object.fromEntries((r?.deep ?? []).map((w) => [w.window, w.pick?.gameId ?? null]));
  const b = deep(before), a = deep(after);
  const windows = [...new Set([...Object.keys(b), ...Object.keys(a)])];
  return {
    scoutBefore: before?.scout?.outcome ?? null, scoutAfter: after?.scout?.outcome ?? null,
    scoutIdChanged: (before?.scout?.gameId ?? null) !== (after?.scout?.gameId ?? null),
    deepWindowsChanged: windows.filter((w) => (b[w] ?? null) !== (a[w] ?? null)).length,
    fieldChanged: (before?.field?.gameId ?? null) !== (after?.field?.gameId ?? null),
  };
};

/** The totals over the day comparisons. `days`: [{ day, gained, cmp }]. Pure. */
export const summarise = (days) => {
  const n = (f) => days.filter(f).length;
  return {
    days: days.length,
    daysWithGamesGained: n((d) => d.gained > 0),
    gamesGained: days.reduce((a, d) => a + d.gained, 0),
    scoutPickChanged: n((d) => d.cmp.scoutIdChanged),
    scoutHeldToChosen: n((d) => d.cmp.scoutBefore === 'held-on-broadcast' && d.cmp.scoutAfter === 'chosen'),
    scoutChosenToHeld: n((d) => d.cmp.scoutBefore === 'chosen' && d.cmp.scoutAfter === 'held-on-broadcast'),
    daysWithADeepWindowChanged: n((d) => d.cmp.deepWindowsChanged > 0),
    fieldPickChanged: n((d) => d.cmp.fieldChanged),
    changedWithNoGameGained: n((d) => d.gained === 0 && (d.cmp.scoutIdChanged || d.cmp.deepWindowsChanged > 0)),
  };
};

const selfTest = () => {
  const bad = [];
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`); };
  const rec = (outcome, id, deep, field = null) => ({ scout: { outcome, gameId: id }, deep: deep.map(([w, g]) => ({ window: w, pick: { gameId: g } })), field: { gameId: field } });
  const same = compareDay(rec('chosen', 'a', [['w1', 'x']]), rec('chosen', 'a', [['w1', 'x']]));
  eq('identical records change nothing', [same.scoutIdChanged, same.deepWindowsChanged, same.fieldChanged], [false, 0, false]);
  const held = compareDay(rec('held-on-broadcast', null, [['w1', null]]), rec('chosen', 'a', [['w1', 'x']]));
  eq('held then chosen: the pick changed and the window changed', [held.scoutIdChanged, held.deepWindowsChanged, held.scoutBefore, held.scoutAfter], [true, 1, 'held-on-broadcast', 'chosen']);
  eq('a window present on one side only counts', compareDay(rec('chosen', 'a', []), rec('chosen', 'a', [['w2', 'y']])).deepWindowsChanged, 1);
  eq('a Field change is seen', compareDay(rec('chosen', 'a', [], 'f1'), rec('chosen', 'a', [], 'f2')).fieldChanged, true);
  const s = summarise([
    { day: 'd1', gained: 3, cmp: held }, { day: 'd2', gained: 0, cmp: same }, { day: 'd3', gained: 0, cmp: held }, { day: 'd4', gained: 2, cmp: compareDay(rec('chosen', 'a', []), rec('held-on-broadcast', null, [])) },
  ]);
  eq('days', s.days, 4); eq('games gained', s.gamesGained, 5); eq('days with games gained', s.daysWithGamesGained, 2);
  eq('held to chosen', s.scoutHeldToChosen, 2); eq('chosen to held', s.scoutChosenToHeld, 1);
  eq('a change with no game gained is counted apart (it is the one to look at)', s.changedWithNoGameGained, 1);
  const wrong = [];
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name); };
  refuse('identical records called changed', compareDay(rec('chosen', 'a', []), rec('chosen', 'a', [])).scoutIdChanged, true);
  refuse('held to chosen not counted', s.scoutHeldToChosen, 0);
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`);
  if (bad.length) { console.error('picks-v3-compare self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1); }
  console.log('picks-v3-compare self-test: ok (the deliberately wrong expectations were refused)');
};

const readJson = (p) => (fs.existsSync(p) ? JSON.parse(fs.readFileSync(p, 'utf8')) : null);

if (fileURLToPath(import.meta.url) === process.argv[1]) {
  if (process.argv.includes('--self-test')) selfTest();
  else {
    const dir = 'outbox/picks/reconstructed-v3';
    const v3days = fs.existsSync(dir) ? fs.readdirSync(dir).filter((f) => /^\d{4}-\d{2}-\d{2}\.json$/.test(f)).map((f) => f.slice(0, 10)).sort() : [];
    const ledger = readJson('outbox/archive-streams-filled-ledger.json');
    const gainedBy = {}; for (const r of ledger?.rows ?? []) gainedBy[r.date] = (gainedBy[r.date] ?? 0) + 1;
    const days = []; let noEarlier = 0;
    for (const day of v3days) {
      const after = readJson(`${dir}/${day}.json`);
      const before = readJson(`outbox/picks/reconstructed-v2/${day}.json`) ?? readJson(`outbox/picks/reconstructed/${day}.json`);
      if (!before) { noEarlier++; continue; }
      days.push({ day, gained: gainedBy[day] ?? 0, cmp: compareDay(before, after) });
    }
    const out = { generated_at: new Date().toISOString(), coverage: `${days.length} of ${v3days.length} v3 day(s) compared with the record the page used before (v2 where one exists, else v1); ${noEarlier} had no earlier record; ledger ${ledger ? ledger.coverage : 'ABSENT: gained counts are 0'}`,
      summary: summarise(days), changedDays: days.filter((d) => d.cmp.scoutIdChanged || d.cmp.deepWindowsChanged > 0 || d.cmp.fieldChanged).map((d) => ({ day: d.day, gained: d.gained, ...d.cmp })) };
    fs.writeFileSync('outbox/picks-v3-compare-latest.json', JSON.stringify(out, null, 1) + '\n');
    console.log(out.coverage); console.log(JSON.stringify(out.summary));
  }
}
