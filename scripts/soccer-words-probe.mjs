// What `status` and `period` words does /bsd/events/live carry right now? The page names a word it has not seen; this reads which.
// Output: outbox/soccer-words-latest.json (histogram + one example per word + the raw feed's row count). Coverage is printed in the output.
import { mkdirSync, writeFileSync } from 'node:fs'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'
const tally = rows => { const o = {}; for (const r of rows) { const k = `${r.status} / ${r.period ?? '(no period)'}`; (o[k] ??= { n: 0, example: `${r.league_name}: ${r.home_team} v ${r.away_team}, minute ${r.current_minute}, last_updated ${r.last_updated}` }).n++ } return o }
if (process.argv.includes('--self-test')) {
  const t = tally([{ status: 'inprogress', period: '1st_half' }, { status: 'inprogress', period: '1st_half' }, { status: 'halftime' }])
  if (t['inprogress / 1st_half'].n !== 2 || t['halftime / (no period)'].n !== 1 || Object.keys(t).length !== 2) { console.error('self-test FAILED', t); process.exit(1) }
  console.log('soccer-words-probe self-test: ok'); process.exit(0)
}
const r = await fetch(RELAY + '/bsd/events/live', { signal: AbortSignal.timeout(25000) })
const body = await r.json()
const rows = Array.isArray(body.events) ? body.events : null
if (!rows) { console.error('unexpected shape', Object.keys(body)); process.exit(1) }
const out = { generated_at: new Date().toISOString(), http: r.status, rows: rows.length, words: tally(rows), coverage: `checked ${rows.length} of ${rows.length} rows in one reading of /bsd/events/live` }
mkdirSync('outbox', { recursive: true })
writeFileSync('outbox/soccer-words-latest.json', JSON.stringify(out, null, 2) + '\n')
console.log(JSON.stringify(out, null, 2))
