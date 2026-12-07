// How common is the 409 shape seen on tournament 216, and is it always the same shape?
// Scope (stated, not implied): tournaments with a singles match in the last 7 days (the draws a viewer can be linked to),
// NOT the 794-tournament census: each draw call is up to 8 upstream BSD pages, and a full sweep is an API cost we have not measured the limit of (Rule 78).
// Usage: node scripts/tennis-draw-409-census.mjs [--days 7] [--end 2026-12-03] | --self-test
import fs from 'node:fs';
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev';
const arg = (n, d) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : d; };
const norm = (s) => String(s ?? '').replace(/\s+/g, ' ').trim().toLowerCase();

// The shape of 216: in one round a player appears in two matches whose OTHER side is the same person under two records
// (same normalized name) and one of the two rows is not yet played. Returns 'scheduled-twin' | 'other'.
export function classify(dup, byId) {
  const [x, y] = dup.matches.map((id) => byId[id]);
  if (!x || !y) return 'rows-not-found';
  const ox = x.p1 === dup.playerId ? { id: x.p2, n: x.n2 } : { id: x.p1, n: x.n1 };
  const oy = y.p1 === dup.playerId ? { id: y.p2, n: y.n2 } : { id: y.p1, n: y.n1 };
  const sameName = norm(ox.n) === norm(oy.n) && norm(ox.n) !== '';
  const oneUnplayed = [x.status, y.status].filter((s) => s === 'scheduled').length === 1;
  if (sameName && ox.id !== oy.id && oneUnplayed) return 'scheduled-twin';
  if (sameName && ox.id !== oy.id) return 'twin-both-played';
  if (sameName && ox.id === oy.id) return 'same-fixture-twice';
  return 'other';
}
// The relay's twin rule (field-relay-nba src/tennis-draw-twins.js) treats every status except scheduled/cancelled/null as PLAYED, so a
// `postponed`, `interrupted` or `live` row beside a `scheduled` row for the same pairing in one round would drop the scheduled one.
// This counts those pairs in the by-date rows (same tournament, same round, same two player ids in either order).
export const NOT_FINISHED = new Set(['postponed', 'interrupted', 'live']);
export function unfinishedTwins(byId) {
  const rows = Object.values(byId), out = [];
  for (const s of rows) { if (s.status !== 'scheduled') continue;
    for (const p of rows) { if (p.id === s.id || !NOT_FINISHED.has(p.status) || p.round !== s.round) continue;
      if ((p.p1 === s.p1 && p.p2 === s.p2) || (p.p1 === s.p2 && p.p2 === s.p1)) out.push({ scheduled: s.id, other: p.id, otherStatus: p.status, round: s.round }); } }
  return out;
}
if (process.argv.includes('--self-test')) {
  const rows = { 1: { id: 1, p1: 63, p2: 1983, n1: 'L. Pigossi', n2: 'V. Vargas', status: 'scheduled' }, 2: { id: 2, p1: 63, p2: 7501, n1: 'L. Pigossi', n2: 'V.  Vargas', status: 'finished' },
                 3: { id: 3, p1: 9, p2: 10, n1: 'A', n2: 'B', status: 'finished' }, 4: { id: 4, p1: 9, p2: 11, n1: 'A', n2: 'C', status: 'finished' } };
  const t = classify({ playerId: 63, matches: [1, 2] }, rows), o = classify({ playerId: 9, matches: [3, 4] }, rows);
  const u = unfinishedTwins({ 5: { id: 5, p1: 1, p2: 2, status: 'scheduled', round: 'R16' }, 6: { id: 6, p1: 2, p2: 1, status: 'postponed', round: 'R16' },
    7: { id: 7, p1: 1, p2: 2, status: 'finished', round: 'R16' }, 8: { id: 8, p1: 1, p2: 3, status: 'live', round: 'R16' }, 9: { id: 9, p1: 1, p2: 2, status: 'postponed', round: 'QF' } });
  const ok = t === 'scheduled-twin' && o === 'other' && u.length === 1 && u[0].other === 6;
  console.log('tennis-draw-409-census self-test:', ok ? 'ok (the 216 shape and a different shape told apart)' : `BROKEN (${t}, ${o})`);
  process.exit(ok ? 0 : 1);
}
const get = async (p) => { const r = await fetch(RELAY + p); const t = await r.text(); let j = null; try { j = JSON.parse(t); } catch {} return { status: r.status, j }; };
const days = Number(arg('days', 7)), end = arg('end', new Date().toISOString().slice(0, 10));
const dayList = []; for (let i = 0; i < days; i++) dayList.push(new Date(new Date(end + 'T00:00:00Z').getTime() - i * 864e5).toISOString().slice(0, 10));
const active = new Map(), byIdAll = {}, dayStat = [];
for (const day of dayList) {
  const r = await get('/bsd/tennis/matches/by-date?date=' + day);
  dayStat.push({ day, status: r.status, truncated: r.j?.truncated ?? null, n: r.j?.results?.length ?? null });
  for (const m of r.j?.results ?? []) {
    if (m.is_doubles || !m.tournament?.id) continue;
    const t = m.tournament.id; if (!active.has(t)) active.set(t, { id: t, name: m.tournament.name, category: m.tournament.category });
    (byIdAll[t] ??= {})[m.id] = { id: m.id, p1: m.player1?.id, p2: m.player2?.id, n1: m.player1?.short_name, n2: m.player2?.short_name, status: m.status, date: m.match_date, round: m.round_name };
  }
}
const ids = [...active.keys()], results = [];
let next = 0;
const worker = async () => { while (next < ids.length) { const tid = ids[next++]; const r = await get('/bsd/tennis/draw?tournament=' + tid);
  const row = { ...active.get(tid), status: r.status, error: r.j?.error ?? null };
  if (r.status === 409) { row.shapes = (r.j.duplicates ?? []).map((d) => classify(d, byIdAll[tid] ?? {}));
    // BOTH ROWS of every twin, so a keep rule is chosen from what the rows say, not from the shape label.
    row.twins = (r.j.duplicates ?? []).map((d) => ({ round: d.round, playerId: d.playerId, rows: d.matches.map((id) => byIdAll[tid]?.[id] ?? { id, missing: true }) })); }
  results.push(row); } };
await Promise.all([worker(), worker()]);
const statusTally = {}, unfinished = [];
for (const [tid, rows] of Object.entries(byIdAll)) { for (const m of Object.values(rows)) statusTally[m.status] = (statusTally[m.status] || 0) + 1;
  for (const u of unfinishedTwins(rows)) unfinished.push({ tournament: Number(tid), ...u }); }
const tally = {}; for (const r of results) { const k = r.status === 409 ? '409:' + [...new Set(r.shapes)].sort().join('+') : String(r.status); tally[k] = (tally[k] || 0) + 1; }
const out = { generated_at: new Date().toISOString(), end, days, dayStat, activeIds: ids.length, tally, statusTally, unfinishedTwins: unfinished, results: results.sort((a, b) => a.id - b.id),
  coverage: `checked ${results.length} of ${ids.length} tournaments active in the last ${days} days (not the 794-tournament census); ${dayStat.filter((d) => d.status === 200 && d.truncated === false).length} of ${days} days complete` };
fs.mkdirSync('outbox', { recursive: true });
fs.writeFileSync('outbox/tennis-draw-409-census-latest.json', JSON.stringify(out, null, 2));
console.log(JSON.stringify({ tally, statusTally, unfinishedTwins: unfinished, coverage: out.coverage, refused: results.filter((r) => r.status === 409).map((r) => `${r.id} ${r.name} ${r.shapes.join(',')}`),
  twinRows: results.filter((r) => r.twins).flatMap((r) => r.twins.map((t) => `${r.id} ${t.round}: ` + t.rows.map((x) => `${x.id} ${x.status} ${x.date} ${x.n1} v ${x.n2} (${x.p1},${x.p2})`).join('  ||  '))) }, null, 2));
process.exit(dayStat.every((d) => d.status === 200 && d.truncated === false) ? 0 : 1);
