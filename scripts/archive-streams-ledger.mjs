#!/usr/bin/env node
// field-tonight: the ledger of archive rows whose blank `streams` the relay's backfill filled (field-relay-nba docs/CC-CMD-2026-12-18-archive-streams-gap.md), rebuilt from that repository's own run artifacts.
// IDS, DATES AND TIERS ONLY: no broadcaster name (Rule 45). The artifacts are field-relay-nba `outbox/archive-streams-backfill-apply-latest.json` as it stood at each apply run (git history), so the ledger can say per
// day how many games gained streams, which `picks-v3-compare` needs. Reads a field-relay-nba checkout given by --relay-repo; writes outbox/archive-streams-filled-ledger.json.
// Usage: node scripts/archive-streams-ledger.mjs --self-test
//        node scripts/archive-streams-ledger.mjs --relay-repo <path> --commits <sha,sha,...>
import fs from 'node:fs';
import { execSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

/** The rows an apply artifact says it FILLED, as { id, date, label, tier }. A dry run, or a row that was not written, is never a fill. Pure. */
export const filledRows = (artifact) => artifact?.mode !== 'apply' ? [] : (Array.isArray(artifact.rows) ? artifact.rows : []).filter((r) => r?.kind === 'filled').map((r) => ({ id: r.id, date: r.date, label: r.label, tier: r.detail }));

/** Merge several artifacts' fills, one entry per row id (the first apply that filled it). Pure. */
export const mergeLedger = (artifacts) => {
  const byId = new Map();
  for (const a of artifacts) for (const r of filledRows(a)) if (!byId.has(r.id)) byId.set(r.id, r);
  return [...byId.values()].sort((x, y) => x.date.localeCompare(y.date) || x.id.localeCompare(y.id));
};

/** Fills per day. Pure. */
export const perDay = (ledger) => { const t = {}; for (const r of ledger) t[r.date] = (t[r.date] ?? 0) + 1; return t; };

const selfTest = () => {
  const bad = [];
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`); };
  const a1 = { mode: 'apply', rows: [{ id: 'a', date: '2026-06-01', label: 'MLB', kind: 'filled', detail: 'espn-board' }, { id: 'b', date: '2026-06-01', label: 'NBA', kind: 'unfillable', detail: 'x' }, { id: 'c', date: '2026-06-02', label: 'MLB', kind: 'already-had-value', detail: 'espn-board' }] };
  const a2 = { mode: 'apply', rows: [{ id: 'a', date: '2026-06-01', label: 'MLB', kind: 'filled', detail: 'bsd' }, { id: 'd', date: '2026-06-03', label: 'NHL', kind: 'filled', detail: 'nhl-landing' }] };
  const dry = { mode: 'dry-run', rows: [{ id: 'z', date: '2026-06-09', label: 'X', kind: 'would-fill', detail: 'espn-board' }] };
  eq('only filled rows count', filledRows(a1).map((r) => r.id), ['a']);
  eq('a dry run fills nothing', filledRows(dry), []);
  eq('a dry run is never a fill, whatever its rows say', filledRows({ mode: 'dry-run', rows: [{ id: 'q', date: '2026-06-09', label: 'X', kind: 'filled', detail: 'x' }] }), []);
  eq('a row already had a value is not a fill', filledRows(a1).some((r) => r.id === 'c'), false);
  eq('the first apply that filled a row owns it', mergeLedger([a1, a2]).find((r) => r.id === 'a').tier, 'espn-board');
  eq('merged and sorted by date, whatever order they arrive in', mergeLedger([{ mode: 'apply', rows: [{ id: 'late', date: '2026-07-01', label: 'X', kind: 'filled', detail: 't' }, { id: 'early', date: '2026-05-01', label: 'X', kind: 'filled', detail: 't' }] }]).map((r) => r.id), ['early', 'late']);
  eq('per day', perDay(mergeLedger([a1, a2])), { '2026-06-01': 1, '2026-06-03': 1 });
  eq('an artifact with no rows is no fills', filledRows({ mode: 'apply' }), []);
  const wrong = [];
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name); };
  refuse('a dry run counted as a fill', filledRows({ mode: 'dry-run', rows: [{ id: 'q', date: 'd', kind: 'filled' }] }).length, 1);
  refuse('a dry run counted', filledRows(dry).length, 1);
  refuse('a row counted twice', mergeLedger([a1, a2]).length, 3);
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`);
  if (bad.length) { console.error('archive-streams-ledger self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1); }
  console.log('archive-streams-ledger self-test: ok (the deliberately wrong expectations were refused)');
};

const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def; };

if (fileURLToPath(import.meta.url) === process.argv[1]) {
  if (process.argv.includes('--self-test')) selfTest();
  else {
    const repo = argOf('--relay-repo', null), commits = (argOf('--commits', '') ?? '').split(',').filter(Boolean);
    if (!repo || commits.length === 0) { console.error('--relay-repo and --commits are required'); process.exit(2); }
    const artifacts = commits.map((c) => JSON.parse(execSync(`git -C ${repo} show ${c}:outbox/archive-streams-backfill-apply-latest.json`, { maxBuffer: 1e8 }).toString()));
    const ledger = mergeLedger(artifacts);
    const out = { generated_at: new Date().toISOString(), source: `field-relay-nba outbox/archive-streams-backfill-apply-latest.json at ${commits.join(', ')}`, coverage: `${artifacts.length} apply artifact(s), ${ledger.length} filled row(s)`, rows: ledger };
    fs.mkdirSync('outbox', { recursive: true });
    fs.writeFileSync('outbox/archive-streams-filled-ledger.json', JSON.stringify(out, null, 1) + '\n');
    console.log(out.coverage);
  }
}
