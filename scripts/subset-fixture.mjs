// Cuts a SMALL, REAL subset out of a committed relay capture, so the render check's fixture is a few dozen KB and not the 508 KB capture it came from.
// Nothing is invented: every row kept is a row of the source, byte for byte; only the list is shortened. The brief rows kept are those whose game_id
// a kept game carries, so the card-to-brief join still has something to join.
//
// Usage: node scripts/subset-fixture.mjs <source.json> <out.json> <per-sport count> [sport ...]
//   e.g. node scripts/subset-fixture.mjs field-laboratory/data/context-2026-10-10.json test/fixtures/context-2026-10-10-subset.json 2 EPL NHL NBA MLS
import { readFileSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

/** Keep the first `per` games of each named sport, in source order, and the briefs that belong to them. Pure. */
export const subset = (ctx, per, sports) => {
  const kept = []
  const taken = Object.fromEntries(sports.map(s => [s, 0]))
  for (const g of ctx.games.regular) {
    if (g.sport in taken && taken[g.sport] < per) { kept.push(g); taken[g.sport]++ }
  }
  const ids = new Set(kept.flatMap(g => [g.game_id, g.id, g.espn_event_id].filter(x => x != null).map(String)))
  const briefs = (ctx.briefs ?? []).filter(b => ids.has(String(b.game_id)))
  return { ...ctx, games: { ...ctx.games, regular: kept, postseason: [] }, briefs, series: [], standings: ctx.standings ?? [] }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) {
    const ctx = { games: { regular: [{ sport: 'EPL', game_id: 'a' }, { sport: 'EPL', game_id: 'b' }, { sport: 'NHL', game_id: 'c' }, { sport: 'MLB', game_id: 'd' }], postseason: [{ sport: 'NBA' }] }, briefs: [{ game_id: 'a' }, { game_id: 'd' }] }
    const s = subset(ctx, 1, ['EPL', 'NHL'])
    const ok = s.games.regular.length === 2 && s.games.regular[0].game_id === 'a' && s.games.regular[1].game_id === 'c' && s.briefs.length === 1 && s.games.postseason.length === 0
    const wrong = s.games.regular.length === 3 // Rule 90: a wrong expectation must be refused
    if (!ok || wrong) { console.error('subset-fixture self-test FAILED'); process.exit(1) }
    console.log('subset-fixture self-test: ok (the deliberately wrong expectation was refused)'); process.exit(0)
  }
  const [src, out, per, ...sports] = process.argv.slice(2)
  const ctx = JSON.parse(readFileSync(src, 'utf8'))
  const sub = subset(ctx, Number(per), sports)
  writeFileSync(out, JSON.stringify(sub))
  console.log(`${out}: ${sub.games.regular.length} of ${ctx.games.regular.length} games, ${sub.briefs.length} of ${(ctx.briefs ?? []).length} briefs, ${JSON.stringify(sub).length} bytes`)
}
