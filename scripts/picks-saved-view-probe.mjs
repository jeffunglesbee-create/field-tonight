// field-tonight: does the DEPLOYED page show a past day's SAVED picks, and the tier chips on its cards? Read in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev). Written
// 2026-12-18 for the read-back of saved picks (src/PicksArchive.fs, PickView.renderSavedScoutPick / renderSavedDeepCuts, PickView.applyTierChips), which the suite and render-check prove against a LOCAL
// server and mocked relay, and which nothing had read on the live site.
//
// The oracle is the repository's own saved file for the day (`outbox/picks/<day>.json`, else `outbox/picks/reconstructed/<day>.json`), read here by code written here (not the page's decoder): what the
// file says Scout's Pick and each Deep Cuts window chose, and what tier each named game is on. The page is loaded at `/?date=<day>` and read: each pick panel's `data-pick-game-id`, the panel's note
// ("Recorded" or "Reconstructed"), and the chip on every card of the slate. READ-ONLY: this script never writes under `outbox/picks/`; it writes its own record and screenshots.
//
// Per day, PASS needs: Scout's Pick and every Deep Cuts window on the page equal the file's (a window the file left empty is empty on the page), the note names the kind of saving the file is, and the chips are
// EXACTLY the file's named games that are on the page's slate, each with the tier's words ("Field's Pick", "Scout's Pick", "Deep Cut · <window>"). A named game that is not on the slate is counted and named,
// never a fail (the relay's slate for the day need not hold it). A run is PASS when every day passes AND at least one day showed at least one chip; a run with no chip anywhere is NAMED, not a pass.
//
// Usage: node scripts/picks-saved-view-probe.mjs --self-test
//        node scripts/picks-saved-view-probe.mjs        (the browser half; runner only; PROBE_DAYS=YYYY-MM-DD,... overrides the default days)
import { mkdirSync, writeFileSync, readFileSync, existsSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
export const WINDOW_LABELS = { w0730: '7:30am', w1000: '10am', w1200: '12pm', w1400: '2pm', w1600: '4pm', w1930: '7:30pm', w2200: '10pm' }

/** What the file for a day says. kind 'recorded' reads the FIRST record (the pre-slate one); 'reconstructed' reads the reconstruction. Pure. null when the shape is not one of the two. */
export const expectedFrom = (kind, json) => {
  try {
    if (kind === 'recorded') {
      const r = json.records?.[0]
      if (!r) return null
      return { kind, field: r.field?.gameId ?? null, scout: r.scout?.gameId ?? null, deep: Object.fromEntries((r.deep ?? []).map(w => [w.window, w.gameId ?? null])) }
    }
    if (kind === 'reconstructed') {
      if (json.reconstructed !== true) return null
      return { kind, field: json.field?.gameId ?? null, scout: json.scout?.gameId ?? null, deep: Object.fromEntries((json.deep ?? []).map(w => [w.window, w.pick?.gameId ?? null])) }
    }
  } catch { /* fall through */ }
  return null
}

/** The tier words for every game the file names: Map gameId -> chip text. A game in two tiers has the higher one (field, then scout, then deep). Pure. */
export const tiersFrom = exp => {
  const m = new Map()
  for (const [w, id] of Object.entries(exp.deep)) if (id) m.set(id, `Deep Cut · ${WINDOW_LABELS[w] ?? w}`)
  if (exp.scout) m.set(exp.scout, "Scout's Pick")
  if (exp.field) m.set(exp.field, "Field's Pick")
  return m
}

/** Today in ET, YYYY-MM-DD. */
export const etToday = (d = new Date()) => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York', year: 'numeric', month: '2-digit', day: '2-digit' }).format(d)

/** The page shows SAVED picks only for a day that is over; today and later it computes live, so the saved file is not what it shows. Pure. */
export const isPastDay = (day, today) => day < today

/** The verdict for one day. `page`: { scoutId, note, deep: { window: id|null }, cardIds: [...], chips: { id: text } }. Pure. Returns { verdict, problems[], chipsExpected, chipsSeen, offSlate[] }. */
export const judgeDay = (exp, page) => {
  const problems = []
  if ((page.scoutId ?? null) !== exp.scout) problems.push(`Scout's Pick: page ${page.scoutId ?? 'none'}, file ${exp.scout ?? 'none'}`)
  for (const [w, id] of Object.entries(exp.deep)) if ((page.deep?.[w] ?? null) !== id) problems.push(`Deep Cuts ${w}: page ${page.deep?.[w] ?? 'none'}, file ${id ?? 'none'}`)
  for (const w of Object.keys(page.deep ?? {})) if (!(w in exp.deep)) problems.push(`Deep Cuts ${w}: on the page, not in the file`)
  const want = exp.kind === 'recorded' ? /Recorded/ : /Reconstructed/
  if (!want.test(page.note ?? '')) problems.push(`the panel's note does not say "${exp.kind}": ${JSON.stringify((page.note ?? '').slice(0, 80))}`)
  const tiers = tiersFrom(exp)
  const onSlate = new Set(page.cardIds ?? [])
  const offSlate = [...tiers.keys()].filter(id => !onSlate.has(id))
  let chipsExpected = 0
  for (const [id, text] of tiers) {
    if (!onSlate.has(id)) continue
    chipsExpected++
    if ((page.chips?.[id] ?? null) !== text) problems.push(`chip on ${id}: page ${JSON.stringify(page.chips?.[id] ?? null)}, want ${JSON.stringify(text)}`)
  }
  for (const [id, text] of Object.entries(page.chips ?? {})) if (text && !tiers.has(id)) problems.push(`a chip the file does not justify, on ${id}: ${JSON.stringify(text)}`)
  const chipsSeen = Object.values(page.chips ?? {}).filter(Boolean).length
  return { verdict: problems.length === 0 ? 'MATCH' : 'MISMATCH', problems, chipsExpected, chipsSeen, offSlate }
}

/** The run's verdict over the days: PASS when every day MATCHes and some day showed a chip; NAMED when all match but no chip was ever on a card; FAIL otherwise. Pure. */
export const verdictOf = days => {
  const judged = days.filter(d => d.verdict !== 'NOT-PAST')
  if (judged.length === 0) return 'FAIL'
  if (judged.some(d => d.verdict !== 'MATCH')) return 'FAIL'
  return judged.some(d => d.chipsSeen > 0) ? 'PASS' : 'NAMED'
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const rec = { records: [{ field: { gameId: null }, scout: { gameId: 'S' }, deep: [{ window: 'w1400', gameId: 'D' }, { window: 'w2200', gameId: null }] }, { scout: { gameId: 'LATE' }, deep: [] }] }
  const exp = expectedFrom('recorded', rec)
  eq('recorded reads the first record', exp, { kind: 'recorded', field: null, scout: 'S', deep: { w1400: 'D', w2200: null } })
  eq('a reconstruction is read by its own shape', expectedFrom('reconstructed', { reconstructed: true, field: { gameId: 'F' }, scout: { gameId: null }, deep: [{ window: 'w0730', pick: { gameId: 'X' } }] }),
    { kind: 'reconstructed', field: 'F', scout: null, deep: { w0730: 'X' } })
  eq('a file that is not a reconstruction is refused', expectedFrom('reconstructed', { records: [] }), null)
  eq('a recorded file with no record is refused', expectedFrom('recorded', { records: [] }), null)
  eq('tiers: scout and the 2pm deep cut', [...tiersFrom(exp)], [['D', 'Deep Cut · 2pm'], ['S', "Scout's Pick"]])
  eq('tiers: the higher tier wins for a game named twice', tiersFrom({ field: 'X', scout: 'X', deep: { w1400: 'X' } }).get('X'), "Field's Pick")
  const good = { scoutId: 'S', note: 'Recorded 2026-12-18 from the deployed page', deep: { w1400: 'D', w2200: null }, cardIds: ['S', 'D', 'Z'], chips: { S: "Scout's Pick", D: 'Deep Cut · 2pm', Z: null } }
  eq('a page that equals the file matches', judgeDay(exp, good).verdict, 'MATCH')
  eq('two chips expected, two seen', [judgeDay(exp, good).chipsExpected, judgeDay(exp, good).chipsSeen], [2, 2])
  eq('a wrong Scout\'s Pick is a mismatch', judgeDay(exp, { ...good, scoutId: 'Q' }).verdict, 'MISMATCH')
  eq('a wrong Deep Cuts window is a mismatch', judgeDay(exp, { ...good, deep: { w1400: 'Q', w2200: null } }).verdict, 'MISMATCH')
  eq('a window the file left empty but the page filled is a mismatch', judgeDay(exp, { ...good, deep: { w1400: 'D', w2200: 'Q' } }).verdict, 'MISMATCH')
  eq('a window on the page that the file does not have is a mismatch', judgeDay(exp, { ...good, deep: { w1400: 'D', w2200: null, w0730: null } }).verdict, 'MISMATCH')
  eq('a note that names the wrong kind of saving is a mismatch', judgeDay(exp, { ...good, note: 'Reconstructed (as of x)' }).verdict, 'MISMATCH')
  eq('a missing chip is a mismatch', judgeDay(exp, { ...good, chips: { S: "Scout's Pick", D: null } }).verdict, 'MISMATCH')
  eq('a wrong chip text is a mismatch', judgeDay(exp, { ...good, chips: { S: "Field's Pick", D: 'Deep Cut · 2pm' } }).verdict, 'MISMATCH')
  eq('a chip on a game the file does not name is a mismatch', judgeDay(exp, { ...good, chips: { S: "Scout's Pick", D: 'Deep Cut · 2pm', Z: "Scout's Pick" } }).verdict, 'MISMATCH')
  eq('a named game that is not on the slate is counted, not a fail', judgeDay(exp, { ...good, cardIds: ['S'], chips: { S: "Scout's Pick" } }).verdict, 'MATCH')
  eq('...and named', judgeDay(exp, { ...good, cardIds: ['S'], chips: { S: "Scout's Pick" } }).offSlate, ['D'])
  eq('every day matching with a chip is PASS', verdictOf([{ verdict: 'MATCH', chipsSeen: 2 }, { verdict: 'MATCH', chipsSeen: 0 }]), 'PASS')
  eq('every day matching with no chip anywhere is NAMED', verdictOf([{ verdict: 'MATCH', chipsSeen: 0 }]), 'NAMED')
  eq('one mismatching day is FAIL', verdictOf([{ verdict: 'MATCH', chipsSeen: 2 }, { verdict: 'MISMATCH', chipsSeen: 0 }]), 'FAIL')
  eq('no day is FAIL', verdictOf([]), 'FAIL')
  eq('a day that is not past is not judged: the rest decide', verdictOf([{ verdict: 'NOT-PAST', chipsSeen: 0 }, { verdict: 'MATCH', chipsSeen: 1 }]), 'PASS')
  eq('a run with only days that are not past is FAIL (nothing was read)', verdictOf([{ verdict: 'NOT-PAST', chipsSeen: 0 }]), 'FAIL')
  eq('yesterday is past', isPastDay('2026-12-17', '2026-12-18'), true)
  eq('today is not past', isPastDay('2026-12-18', '2026-12-18'), false)
  eq('the ET day of 2026-12-19T03:00Z is the 18th', etToday(new Date('2026-12-19T03:00:00Z')), '2026-12-18')
  // Rule 90: wrong expectations must be refused, or this self-test cannot fail.
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('a wrong scout matching', judgeDay(exp, { ...good, scoutId: 'Q' }).verdict, 'MATCH')
  refuse('no day passing', verdictOf([]), 'PASS')
  refuse('today past', isPastDay('2026-12-18', '2026-12-18'), true)
  refuse('a no-chip run passing', verdictOf([{ verdict: 'MATCH', chipsSeen: 0 }]), 'PASS')
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)
  if (bad.length) { console.error('picks-saved-view-probe self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('picks-saved-view-probe self-test: ok (the deliberately wrong expectations were refused)')
}

// ── the browser half (not run by --self-test) ────────────────────────────────────────────────────────────
const savedFile = day => {
  if (existsSync(`outbox/picks/${day}.json`)) return { kind: 'recorded', json: JSON.parse(readFileSync(`outbox/picks/${day}.json`, 'utf8')) }
  // the page's own order (src/Program.fs): recorded, then the v3 reconstruction (the archive after the relay's streams backfill), then v2 (MLB's missing broadcasts filled), then v1
  if (existsSync(`outbox/picks/reconstructed-v3/${day}.json`)) return { kind: 'reconstructed', json: JSON.parse(readFileSync(`outbox/picks/reconstructed-v3/${day}.json`, 'utf8')) }
  if (existsSync(`outbox/picks/reconstructed-v2/${day}.json`)) return { kind: 'reconstructed', json: JSON.parse(readFileSync(`outbox/picks/reconstructed-v2/${day}.json`, 'utf8')) }
  if (existsSync(`outbox/picks/reconstructed/${day}.json`)) return { kind: 'reconstructed', json: JSON.parse(readFileSync(`outbox/picks/reconstructed/${day}.json`, 'utf8')) }
  return null
}

/** The default days: the recorded day(s), two reconstructed days far apart (June and December), and the first reconstructed day whose Scout's Pick is empty, so an empty panel is read too. */
const defaultDays = () => {
  const dir = 'outbox/picks/reconstructed'
  const today = etToday()
  const recorded = readdirSync('outbox/picks').filter(f => /^\d{4}-\d{2}-\d{2}\.json$/.test(f)).map(f => f.slice(0, 10)).filter(d => isPastDay(d, today)).sort()
  const recon = existsSync(dir) ? readdirSync(dir).filter(f => /^\d{4}-\d{2}-\d{2}\.json$/.test(f)).map(f => f.slice(0, 10)).sort() : []
  const emptyScout = recon.find(d => JSON.parse(readFileSync(`${dir}/${d}.json`, 'utf8')).scout?.gameId === null && JSON.parse(readFileSync(`${dir}/${d}.json`, 'utf8')).inputs?.games > 0)
  const firstOf = (d) => existsSync(d) ? readdirSync(d).filter(f => /^\d{4}-\d{2}-\d{2}\.json$/.test(f)).map(f => f.slice(0, 10)).sort()[0] : null
  return [...new Set([...recorded.slice(0, 1), '2026-06-15', '2026-12-12', emptyScout, firstOf('outbox/picks/reconstructed-v2'), firstOf('outbox/picks/reconstructed-v3')].filter(Boolean))]
}

const run = async () => {
  const { chromium } = await import('playwright')
  const days = (process.env.PROBE_DAYS ? process.env.PROBE_DAYS.split(',') : defaultDays()).filter(Boolean)
  mkdirSync('outbox', { recursive: true })
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const results = []
  try {
    const version = await (await fetch(`${SITE}/version.txt`)).text().then(s => s.trim()).catch(() => null)
    for (const day of days) {
      if (!isPastDay(day, etToday())) { results.push({ day, verdict: 'NOT-PAST', problems: [], chipsExpected: 0, chipsSeen: 0, offSlate: [], note: 'today or later: the page computes it live, so the saved file is not what it shows; not judged' }); continue }
      const saved = savedFile(day)
      const exp = saved ? expectedFrom(saved.kind, saved.json) : null
      if (!exp) { results.push({ day, verdict: 'MISMATCH', problems: [saved ? 'the saved file is not in a shape this probe reads' : 'no saved file for the day in this checkout'], chipsExpected: 0, chipsSeen: 0, offSlate: [] }); continue }
      const page = await browser.newPage({ viewport: { width: 1000, height: 1800 } })
      await page.goto(`${SITE}/?date=${day}`, { waitUntil: 'networkidle' })
      await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
      await page.waitForSelector('#panel-scout-pick .pick-saved-note, #panel-scout-pick .pick-empty', { timeout: 20000 }).catch(() => {})
      await page.waitForTimeout(1500)
      const read = await page.evaluate(() => ({
        scoutId: document.querySelector('#panel-scout-pick [data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null,
        note: (document.querySelector('#panel-scout-pick .pick-saved-note')?.textContent ?? '').trim(),
        deep: Object.fromEntries([...document.querySelectorAll('#panel-deep-cuts .deep-cut')].map(w => [w.getAttribute('data-window'), w.querySelector('[data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null])),
        cardIds: [...document.querySelectorAll('#desk .desk-card[data-game-id]')].map(c => c.getAttribute('data-game-id')),
        chips: Object.fromEntries([...document.querySelectorAll('#desk .desk-card[data-game-id]')].map(c => [c.getAttribute('data-game-id'), c.querySelector('.pick-tier-chip')?.textContent ?? null])),
      }))
      const j = judgeDay(exp, read)
      await page.locator('#panel-scout-pick').screenshot({ path: `outbox/picks-saved-view-${day}-scout.png` }).catch(() => {})
      await page.locator('#panel-deep-cuts').screenshot({ path: `outbox/picks-saved-view-${day}-deep.png` }).catch(() => {})
      results.push({ day, saved: saved.kind, cards: read.cardIds.length, ...j })
      await page.close()
    }
  } finally { await browser.close() }
  const verdict = verdictOf(results)
  const record = { verdict, site: SITE, coverage: `${results.filter(r => r.verdict !== 'NOT-PAST').length} past day(s) read on the deployed page (${results.filter(r => r.verdict === 'NOT-PAST').length} not judged: not yet past); chips seen on ${results.filter(r => r.chipsSeen > 0).length} of them; the RECORDED read-back is exercised only when a recorded day is past (${results.some(r => r.saved === 'recorded') ? 'it was' : 'it was not, this run'})`, days: results, readOnly: 'nothing under outbox/picks/ is written by this probe' }
  writeFileSync('outbox/picks-saved-view-probe-latest.json', JSON.stringify(record, null, 1) + '\n')
  for (const r of results) console.log(`${r.verdict}  ${r.day} (${r.saved ?? 'no file'}): ${r.cards ?? 0} cards, chips ${r.chipsSeen}/${r.chipsExpected} expected, ${r.offSlate?.length ?? 0} named game(s) off the slate${r.problems.length ? ' :: ' + r.problems.slice(0, 3).join(' | ') : ''}`)
  console.log(`coverage: ${record.coverage}`)
  console.log(verdict === 'PASS' ? 'PASS' : `${verdict}: see outbox/picks-saved-view-probe-latest.json`)
  process.exit(verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
