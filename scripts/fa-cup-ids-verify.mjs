// What the compiled colour code does with the real FA Cup rows (2026-12-08), side by side with what the table's NAME lookup would have done. Reads test/fixtures/fa-cup-round2-ids-2026-12-08.json
// (the archive's own rows, ids included) and the compiled build/, and writes outbox/fa-cup-ids-verify-latest.json. Nothing here reads ESPN or the network.
//
//   node scripts/fa-cup-ids-verify.mjs            write the record (needs `npm run build` first; the build is the thing measured)
//   node scripts/fa-cup-ids-verify.mjs --check    exit 1 unless the committed fixture's `expected` column equals what the build says now
//
// Output states its own coverage (Rule 91): `rows N of N`, and which rows tint, stay plain, and why.
import { readFileSync, writeFileSync } from 'node:fs'
import { ofArray } from '../build/fable_modules/fable-library-js.5.13.0/List.js'
import { cardColours, tryColours } from '../build/TeamColours.js'
import { choosePair } from '../build/Palette.js'

const FIXTURE = 'test/fixtures/fa-cup-round2-ids-2026-12-08.json'
const OUT = 'outbox/fa-cup-ids-verify-latest.json'

// An F# list of hex strings, back to an array.
const arr = l => { const out = []; let c = l; while (c && c.head !== undefined && c.tail !== undefined) { out.push(c.head); c = c.tail } return out }

// The EFL leagues, in the order a name lookup would try them (the refuted design), to show what it would have done.
const NAME_LEAGUES = ['EFL Championship', 'EFL League One', 'EFL League Two', 'EPL']
const byName = team => { for (const l of NAME_LEAGUES) { const c = arr(tryColours(l, team)); if (c.length) return { league: l, cols: c } } return { league: null, cols: [] } }
const tinted = (a, b) => choosePair(ofArray(a), ofArray(b)) !== undefined

const fx = JSON.parse(readFileSync(FIXTURE, 'utf8'))
const rows = fx.rows.map(r => {
  const idA = arr(cardColours('FA Cup', r.home, r.home_team_id)), idB = arr(cardColours('FA Cup', r.away, r.away_team_id))
  const nA = byName(r.home), nB = byName(r.away)
  return {
    card: `${r.home} v ${r.away}`, ids: `${r.home_team_id} / ${r.away_team_id}`,
    byId: tinted(idA, idB) ? 'TINT' : 'PLAIN', homeHasColours: idA.length > 0, awayHasColours: idB.length > 0,
    byName: tinted(nA.cols, nB.cols) ? 'TINT' : 'PLAIN',
  }
})
const n = rows.length
const count = (k, v) => rows.filter(r => r[k] === v).length
// A card the id lookup tints and the name lookup would have tinted with a DIFFERENT club's colours: the wrong-club case the id keying exists to refuse.
const wrongByName = fx.rows.filter(r => {
  const nA = byName(r.home), nB = byName(r.away)
  const ia = arr(cardColours('FA Cup', r.home, r.home_team_id)), ib = arr(cardColours('FA Cup', r.away, r.away_team_id))
  return tinted(nA.cols, nB.cols) && (JSON.stringify(nA.cols) !== JSON.stringify(ia) || JSON.stringify(nB.cols) !== JSON.stringify(ib))
}).map(r => `${r.home} v ${r.away}`)

const record = {
  taken: '2026-12-08', source: FIXTURE,
  coverage: `rows ${n} of ${fx.rows.length}: every FA Cup row in the fixture (${fx.denominator})`,
  tintedById: count('byId', 'TINT'), plainById: count('byId', 'PLAIN'), tintedByName: count('byName', 'TINT'),
  nameLookupWouldPaintAnotherClub: wrongByName,
  rows,
}
if (process.argv.includes('--check')) {
  const have = fx.expected
  const now = Object.fromEntries(rows.map(r => [r.card, r.byId]))
  if (!have || JSON.stringify(have) !== JSON.stringify(now)) { console.error('the fixture\'s `expected` column is not what the build says now:\n' + JSON.stringify(now, null, 1)); process.exit(1) }
  console.log(`expected column matches the build (rows ${n} of ${fx.rows.length}, ${record.tintedById} tint)`)
} else {
  writeFileSync(OUT, JSON.stringify(record, null, 1) + '\n')
  console.log(`${record.coverage}\nby id: ${record.tintedById} tint, ${record.plainById} plain; a name lookup would tint ${record.tintedByName}, and paint another club's colours on: ${wrongByName.join('; ') || 'none'}`)
}
