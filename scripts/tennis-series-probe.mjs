// Measures ONE tournament id the relay's /bsd/tennis/draw refuses with 409 ("a player appears twice in one round").
// Questions, each answered by a printed number (CC-CMD-2026-12-03-tennis-draw-409-live-link in field-relay-nba):
//   1. what is it (name, category) in the relay's census?   2. do two events share the id, and is there an idle day between them?
// Usage: node scripts/tennis-series-probe.mjs [--tid 216] [--from 2026-11-26] [--to 2026-12-05] | --self-test
import fs from 'node:fs';
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev';
const arg = (n, d) => { const i = process.argv.indexOf('--' + n); return i > 0 ? process.argv[i + 1] : d; };

// Days are 'idle' when the id has no singles main-draw match that day. A gap = a maximal run of >=1 idle days between two active days.
export function gaps(activeDays, from, to) {
  const set = new Set(activeDays), out = [];
  let d = new Date(from + 'T00:00:00Z'), end = new Date(to + 'T00:00:00Z'), run = [], seenActive = false;
  for (; d <= end; d = new Date(d.getTime() + 864e5)) {
    const k = d.toISOString().slice(0, 10);
    if (set.has(k)) { if (seenActive && run.length) out.push({ idle: run.slice() }); run = []; seenActive = true; }
    else if (seenActive) run.push(k);
  }
  return out;
}
// A round holds a player twice -> list them (same test as the relay's guard).
export function repeats(matches) {
  const by = {}, twice = [];
  for (const m of matches) {
    const g = (by[m.round] ??= new Map());
    for (const pid of [m.p1, m.p2]) {
      if (pid == null) continue;
      if (g.has(pid)) twice.push({ round: m.round, playerId: pid, matches: [g.get(pid), m.id] }); else g.set(pid, m.id);
    }
  }
  return twice;
}
if (process.argv.includes('--self-test')) {
  const a = gaps(['2026-11-30', '2026-12-01', '2026-12-04'], '2026-11-28', '2026-12-05');
  const b = gaps(['2026-11-30', '2026-12-01', '2026-12-02'], '2026-11-28', '2026-12-05');
  const r = repeats([{ id: 1, round: 'R32', p1: 5, p2: 6 }, { id: 2, round: 'R32', p1: 5, p2: 7 }]);
  const r0 = repeats([{ id: 1, round: 'R32', p1: 5, p2: 6 }, { id: 2, round: 'R16', p1: 5, p2: 7 }]);
  const ok = a.length === 1 && a[0].idle.join() === '2026-12-02,2026-12-03' && b.length === 0 && r.length === 1 && r0.length === 0;
  console.log('tennis-series-probe self-test:', ok ? 'ok (a gap, no gap, a repeat, no repeat all told apart)' : 'BROKEN');
  process.exit(ok ? 0 : 1);
}
const tid = Number(arg('tid', 216)), from = arg('from', '2026-11-26'), to = arg('to', '2026-12-05');
const get = async (p) => { const r = await fetch(RELAY + p); const t = await r.text(); let j = null; try { j = JSON.parse(t); } catch {} return { status: r.status, j, bytes: t.length }; };
const out = { tid, from, to, generated_at: new Date().toISOString() };
const draw = await get(`/bsd/tennis/draw?tournament=${tid}`);
out.draw = { status: draw.status, error: draw.j?.error ?? null, duplicates: draw.j?.duplicates ?? null, matchDateRange: draw.j?.matchDateRange ?? null, mainDrawMatches: draw.j?.mainDrawMatches ?? null };
const cen = await get('/bsd/tennis/tournaments');
const row = (cen.j?.results ?? []).find((t) => t?.id === tid) ?? null;
out.census = { status: cen.status, read: cen.j?.read ?? null, declaredCount: cen.j?.declaredCount ?? null, truncated: cen.j?.truncated ?? null, row: row && { id: row.id, name: row.name, category: row.category, circuit: row.circuit, surface: row.surface } };
const days = []; for (let d = new Date(from + 'T00:00:00Z'); d <= new Date(to + 'T00:00:00Z'); d = new Date(d.getTime() + 864e5)) days.push(d.toISOString().slice(0, 10));
const matches = [], dayStat = [];
for (const day of days) {
  const r = await get('/bsd/tennis/matches/by-date?date=' + day);
  const rows = (r.j?.results ?? []).filter((m) => m?.tournament?.id === tid && !m.is_doubles);
  dayStat.push({ day, status: r.status, returned: r.j?.results?.length ?? null, declared: r.j?.declaredCount ?? null, truncated: r.j?.truncated ?? null, forThisId: rows.length });
  for (const m of rows) matches.push({ id: m.id, day, date: m.match_date, round: m.round_name, status: m.status, p1: m.player1?.id, p2: m.player2?.id, n1: m.player1?.short_name, n2: m.player2?.short_name });
}
out.dayStat = dayStat;
out.matches = matches;
out.activeDays = [...new Set(matches.map((m) => m.day))].sort();
out.gaps = gaps(out.activeDays, from, to);
out.repeats = repeats(matches);
out.coverage = `checked ${dayStat.filter((d) => d.status === 200 && d.truncated === false).length} of ${days.length} days complete; census ${out.census.truncated === false ? 'complete' : 'NOT complete'}`;
fs.mkdirSync('outbox', { recursive: true });
fs.writeFileSync('outbox/tennis-series-probe-latest.json', JSON.stringify(out, null, 2));
console.log(JSON.stringify({ draw: out.draw, census: out.census, activeDays: out.activeDays, gaps: out.gaps, repeats: out.repeats.length, matches: matches.length, coverage: out.coverage }, null, 2));
const complete = dayStat.every((d) => d.status === 200 && d.truncated === false) && out.census.truncated === false && out.census.row;
process.exit(complete ? 0 : 1);
