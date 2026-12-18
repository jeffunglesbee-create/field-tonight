// field-tonight: RECORD the three picks of a day (Field's Pick, Scout's Pick, Deep Cuts) so they can be retrieved later. Written 2026-12-18 on the owner's order: "all three must be saved somewhere for
// later retrieval, computation should follow Claude's best recommendations" (docs/CC-CMD-2026-12-17-picks-persistence-priority-backfill.md, both repos).
//
// WHERE THE COMPUTATION LIVES (the recommendation): in the page. Scout's gates and Deep Cuts' windows are F# in this repo and the page runs them; a second copy in the relay would be a second
// implementation that can drift, and the relay's Rule 47 (RELAY-IS-DUMB) forbids it computing a value that answers "should I watch this game?". So the DEPLOYED page is loaded in a real Chromium on a
// runner, and the game id each tier named is read from the page (`data-pick-tier` / `data-pick-game-id`, `PickView.fs`), together with the panel's own text. What is saved is what the page said,
// when, and under which clock. The relay is read on pull only, as it always is; nothing is written to it.
//
// WHERE IT IS SAVED: `outbox/picks/<day>.json`, committed to main by the workflow (a git file: versioned, public, no write route on any worker, and outbox/** costs no verify run). One file per day,
// a `records` array: each run appends one record, so the early (pre-slate) pick and any later one sit side by side and the first is never rewritten.
//
// What a record is NOT: a pre-slate pick for a PAST day. The page drops a game that has finished (owner's ruling 2026-11-15: the pick is the best game still to watch), and an archived past game is
// finished whatever the clock says: a first attempt to record 2026-12-12 with the page clock held at that morning (run 50308008960) showed every Deep Cuts window "has finished" and no Scout's Pick.
// So this recorder is for TODAY, early; a past day cannot be recorded after the fact, and the file for a day is only as good as the run that day made.
//
// Usage: node scripts/picks-record.mjs --self-test
//        node scripts/picks-record.mjs [--day YYYY-MM-DD] [--site URL] [--out DIR]     (the browser half; runner only)
import { mkdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { join } from 'node:path'

export const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
export const TIERS = ['field', 'scout', 'deep']

/** Every game id a record names, tier by tier: [{ tier, window?, gameId }] in the order field, scout, deep (windows in page order). Pure. */
export const namedIds = rec => [
  ...(rec.field?.gameId ? [{ tier: 'field', gameId: rec.field.gameId }] : []),
  ...(rec.scout?.gameId ? [{ tier: 'scout', gameId: rec.scout.gameId }] : []),
  ...(rec.deep ?? []).filter(w => w.gameId).map(w => ({ tier: 'deep', window: w.window, gameId: w.gameId })),
]

/** The game ids named by more than one pick: the owner's order is that a game in a higher tier is not in a lower one, and a game is one pick. [] when disjoint. Pure. */
export const duplicates = rec => {
  const seen = new Map()
  for (const n of namedIds(rec)) seen.set(n.gameId, [...(seen.get(n.gameId) ?? []), n.tier + (n.window ? ':' + n.window : '')])
  return [...seen].filter(([, where]) => where.length > 1).map(([gameId, where]) => ({ gameId, where }))
}

/** A record from what was read off the page. `panels`: { field: { gameId|null, text, collapse|null }, scout: { ... }, deep: [{ window, gameId|null, text }] }. Pure. */
export const buildRecord = ({ day, capturedAt, site, version, panels }) => {
  const rec = {
    day, capturedAt, site, version: version ?? null,
    field: { gameId: panels.field?.gameId ?? null, collapse: panels.field?.collapse ?? null, text: panels.field?.text ?? '' },
    scout: { gameId: panels.scout?.gameId ?? null, collapse: panels.scout?.collapse ?? null, text: panels.scout?.text ?? '' },
    deep: (panels.deep ?? []).map(w => ({ window: w.window, gameId: w.gameId ?? null, text: w.text ?? '' })),
  }
  rec.duplicates = duplicates(rec)
  rec.tiersNamed = TIERS.filter(t => t === 'deep' ? rec.deep.some(w => w.gameId) : rec[t].gameId)
  return rec
}

/** Whether the record can stand as the day's pick: the page answered all three panels, and no game is named twice. Returns { ok, why[] }. Pure. */
export const judge = rec => {
  const why = []
  // a panel the page collapsed to one line (data-collapse) has been read: it says why it has nothing, and that reason is the record
  const read = p => !!p && (p.text !== '' || !!p.collapse)
  if (!read(rec.field)) why.push('Field\'s Pick panel not read')
  if (!read(rec.scout)) why.push('Scout\'s Pick panel not read')
  if (!rec.deep || rec.deep.length === 0) why.push('Deep Cuts windows not read')
  if (rec.duplicates.length > 0) why.push(`a game is named twice: ${rec.duplicates.map(d => `${d.gameId} (${d.where.join(', ')})`).join('; ')}`)
  return { ok: why.length === 0, why }
}

/** The day's file after this run: the existing records kept in order, this record added unless one with the same capturedAt is already there. Pure. */
export const appendRecord = (existing, rec) => {
  const records = existing?.records ?? []
  if (records.some(r => r.capturedAt === rec.capturedAt)) return { day: rec.day, records }
  return { day: rec.day, records: [...records, rec] }
}

/** Today in ET as YYYY-MM-DD at the given instant. Pure. */
export const etDay = (d = new Date()) => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York', year: 'numeric', month: '2-digit', day: '2-digit' }).format(d)

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const panels = (f, s, d) => ({ field: { gameId: f, text: 'F', collapse: null }, scout: { gameId: s, text: 'S', collapse: null }, deep: d.map((g, i) => ({ window: 'w' + i, gameId: g, text: 'D' })) })
  const rec = (f, s, d) => buildRecord({ day: '2026-12-18', capturedAt: '2026-12-18T10:20:00.000Z', site: SITE, version: 'v', panels: panels(f, s, d) })

  eq('disjoint picks have no duplicates', rec('a', 'b', ['c', 'd', null]).duplicates, [])
  eq('a game in Field and Scout is a duplicate naming both', rec('a', 'a', ['c']).duplicates, [{ gameId: 'a', where: ['field', 'scout'] }])
  eq('a game in Scout and a Deep Cuts window is a duplicate naming the window', rec('a', 'b', ['b', 'c']).duplicates, [{ gameId: 'b', where: ['scout', 'deep:w0'] }])
  eq('a game in two Deep Cuts windows is a duplicate', rec('a', 'b', ['c', 'c']).duplicates, [{ gameId: 'c', where: ['deep:w0', 'deep:w1'] }])
  eq('no pick at all names no id and no duplicate', rec(null, null, [null, null]).duplicates, [])
  eq('tiersNamed lists the tiers that named a game', rec('a', null, [null, 'c']).tiersNamed, ['field', 'deep'])
  eq('a clean record is judged ok', judge(rec('a', 'b', ['c'])).ok, true)
  eq('a record with a duplicate is judged not ok, saying so', judge(rec('a', 'a', ['c'])).why.length, 1)
  eq('a record with an unread panel is judged not ok', judge(buildRecord({ day: 'd', capturedAt: 't', site: SITE, panels: { field: { gameId: null, text: '' }, scout: { gameId: null, text: 'S' }, deep: [{ window: 'w', gameId: null, text: 'x' }] } })).ok, false)
  eq('a record whose only unread panel is Scout\'s Pick is judged not ok', judge(buildRecord({ day: 'd', capturedAt: 't', site: SITE, panels: { field: { gameId: null, text: 'F' }, scout: { gameId: null, text: '' }, deep: [{ window: 'w', gameId: null, text: 'x' }] } })).ok, false)
  eq('a panel the page collapsed to a stated reason has been read, even with no visible text', judge(buildRecord({ day: 'd', capturedAt: 't', site: SITE, panels: { field: { gameId: null, text: '', collapse: 'no pick section in this payload' }, scout: { gameId: null, text: '', collapse: 'every qualifying game has finished' }, deep: [{ window: 'w', gameId: null, text: 'x' }] } })).ok, true)
  eq('a panel with neither text nor a stated reason has not been read', judge(buildRecord({ day: 'd', capturedAt: 't', site: SITE, panels: { field: { gameId: null, text: 'F' }, scout: { gameId: null, text: '', collapse: null }, deep: [{ window: 'w', gameId: null, text: 'x' }] } })).ok, false)
  eq('a record with no Deep Cuts windows is judged not ok', judge(buildRecord({ day: 'd', capturedAt: 't', site: SITE, panels: { field: { gameId: null, text: 'F' }, scout: { gameId: null, text: 'S' }, deep: [] } })).ok, false)
  const a = rec('a', 'b', ['c'])
  const b = { ...rec('a', 'b', ['c']), capturedAt: '2026-12-18T15:00:00.000Z' }
  eq('the first record opens the day', appendRecord(null, a).records.length, 1)
  eq('a second capture is added after the first, which is kept', appendRecord(appendRecord(null, a), b).records.map(r => r.capturedAt), [a.capturedAt, b.capturedAt])
  eq('the same capture twice is not added twice', appendRecord(appendRecord(null, a), a).records.length, 1)
  eq('the ET day of 2026-12-18T03:00Z is the 17th', etDay(new Date('2026-12-18T03:00:00Z')), '2026-12-17')
  eq('the ET day of 2026-12-18T15:00Z is the 18th', etDay(new Date('2026-12-18T15:00:00Z')), '2026-12-18')

  // Rule 90: wrong expectations must be refused, or this self-test cannot fail.
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('duplicates empty for a doubled game', rec('a', 'a', []).duplicates, [])
  refuse('ok for a doubled game', judge(rec('a', 'a', [])).ok, true)
  refuse('one record after two different captures', appendRecord(appendRecord(null, a), b).records.length, 1)
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)

  if (bad.length) { console.error('picks-record self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('picks-record self-test: ok (the deliberately wrong expectations were refused)')
}

// ── the browser half (not run by --self-test) ────────────────────────────────────────────────────────────
const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def }

const run = async () => {
  const { chromium } = await import('playwright')
  const site = argOf('--site', SITE)
  const out = argOf('--out', 'outbox/picks')
  const day = argOf('--day', etDay())
  if (!/^\d{4}-\d{2}-\d{2}$/.test(day)) throw new Error(`--day must be YYYY-MM-DD, got ${day}`)
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  try {
    const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
    await page.goto(`${site}/?date=${day}`, { waitUntil: 'networkidle' })
    // the page shows one lens at a time; the pick panels are in the DOM either way, so show every panel for reading
    await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
    // Field's Pick comes from its own route and the other two redraw when it answers: wait until it has settled (a pick, a stated absence or a stated failure)
    await page.waitForFunction(() => {
      const f = document.getElementById('panel-field-pick')
      return !!f && (f.querySelector('[data-pick-game-id]') || f.getAttribute('data-collapse') || f.querySelector('.pick-error, .pick-empty'))
    }, null, { timeout: 30000 }).catch(() => {})
    await page.waitForTimeout(1500)
    const panels = await page.evaluate(() => {
      const t = id => (document.getElementById(id)?.innerText ?? '').trim()
      const one = id => {
        const m = document.getElementById(id)
        // innerText of a collapsed (display: none) panel is empty, so its textContent is the fallback
        return { gameId: m?.querySelector('[data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null, collapse: m?.getAttribute('data-collapse') ?? null, text: t(id) || (m?.textContent ?? '').trim() }
      }
      const deep = [...document.querySelectorAll('#panel-deep-cuts .deep-cut')].map(w => ({
        window: w.getAttribute('data-window'), gameId: w.querySelector('[data-pick-game-id]')?.getAttribute('data-pick-game-id') ?? null, text: (w.innerText ?? '').trim() }))
      return { field: one('panel-field-pick'), scout: one('panel-scout-pick'), deep }
    })
    const version = await (await fetch(`${site}/version.txt`)).text().then(s => s.trim()).catch(() => null)
    const capturedAt = new Date().toISOString()
    const rec = buildRecord({ day, capturedAt, site, version, panels })
    mkdirSync(out, { recursive: true })
    const file = join(out, `${day}.json`)
    const next = appendRecord(existsSync(file) ? JSON.parse(readFileSync(file, 'utf8')) : null, rec)
    writeFileSync(file, JSON.stringify(next, null, 1) + '\n')
    writeFileSync(join(out, 'latest.json'), JSON.stringify({ day, file: `${day}.json`, record: rec }, null, 1) + '\n')
    const verdict = judge(rec)
    console.log(`picks-record ${day} at ${capturedAt}: field ${rec.field.gameId ?? 'none'}, scout ${rec.scout.gameId ?? 'none'}, deep ${rec.deep.filter(w => w.gameId).length} of ${rec.deep.length} windows`)
    console.log(`coverage: 1 page load (${site}/?date=${day}), 3 panels read, ${rec.deep.length} Deep Cuts windows; the record file now holds ${next.records.length} record(s) for the day`)
    console.log(verdict.ok ? 'PASS: all three panels read, no game named twice' : `FAIL: ${verdict.why.join(' | ')}`)
    process.exit(verdict.ok ? 0 : 1)
  } finally { await browser.close() }
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
