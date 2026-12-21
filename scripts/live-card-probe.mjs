#!/usr/bin/env node
// field-tonight: one game's card on the DEPLOYED page, against the relay's own brief for it. Does the debrief's "FIELD was watching" text (on the card and in the Dossier) equal the brief whole, with no ellipsis
// the brief did not have, and is the rail preview a whole first sentence? Written 2026-12-19 for the owner's "Check the Birmingham v West Ham card on the live site" after the cut-off fix.
// CI-as-proxy: the authoring sandbox cannot reach *.workers.dev. Output: outbox/live-card-probe-latest.json (lengths, endings, booleans; the closing 50 characters of each text, never the whole brief) and screenshots.
// Usage: node scripts/live-card-probe.mjs --self-test
//        node scripts/live-card-probe.mjs --home Birmingham --away "West Ham" [--day YYYY-MM-DD]     (runner only)
//        node scripts/live-card-probe.mjs --all [--day YYYY-MM-DD]     (runner only: every card on the page)
import { writeFileSync, mkdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SITE = 'https://field-tonight.jeffunglesbee.workers.dev'
const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'

/** The brief.game_id spellings that address a game row: its own id, its bare ESPN event id, and `espn:<event id>` (src/Desk.fs: only these two key spaces resolve to a game row). Pure. */
export const briefKeysOf = (gameId) => {
  const ev = String(gameId ?? '').match(/_e(\d+)$/)
  return ev ? [String(gameId), ev[1], `espn:${ev[1]}`] : [String(gameId)]
}

/** Whether a page text is the whole of one of the game's briefs (trimmed) and does not end in an ellipsis the brief lacks. Pure. */
export const judgeText = (pageText, briefTexts) => {
  const t = String(pageText ?? '').trim()
  const briefs = (briefTexts ?? []).map(b => String(b ?? '').trim()).filter(Boolean)
  const equalsABrief = briefs.includes(t)
  const endsInCutEllipsis = t.endsWith('…') && !briefs.some(b => b.endsWith('…'))
  const isPrefixOfALongerBrief = briefs.some(b => b.length > t.length && b.startsWith(t.replace(/…$/, '').trimEnd()))
  return { length: t.length, equalsABrief, endsInCutEllipsis, isPrefixOfALongerBrief, whole: equalsABrief }  // equal to a real brief IS whole; the two flags say WHY a text is not (a cut ellipsis, or a prefix of a longer brief)
}

/** Whether a rail preview is a whole first sentence of one of the briefs (it may be the whole brief when it has one sentence). Pure. */
export const judgePreview = (previewText, briefTexts) => {
  const p = String(previewText ?? '').trim()
  const briefs = (briefTexts ?? []).map(b => String(b ?? '').trim()).filter(Boolean)
  const startsABrief = briefs.some(b => b.startsWith(p))
  // a sentence ends at . ! ? followed by a space and a capital, and a full stop after a one- or two-letter word ("St.", an initial) is not an end
  const realEnd = (x) => /[.!?]$/.test(x) && (!x.endsWith('.') || (x.match(/([A-Za-z]*)\.$/)?.[1].length ?? 0) >= 3 || !/[A-Za-z]\.$/.test(x))
  const endsAtASentence = briefs.some(b => b === p || (b.startsWith(p) && /^\s+[A-Z"“']/.test(b.slice(p.length)) && realEnd(p)))
  return { length: p.length, startsABrief, endsAtASentence, endsInEllipsis: p.endsWith('…'), whole: startsABrief && endsAtASentence }
}

/** Totals over per-card results. `rows`: [{ id, judged, cardWhole, dossierWhole, previewWhole }] where a field is true, false, or null (not present / not asked). A card is "bad" when any present field is false. Pure. */
export const summariseAll = (rows) => {
  const n = (f) => rows.filter(f).length
  const bad = (r) => [r.cardWhole, r.dossierWhole, r.previewWhole].some(v => v === false)
  return {
    cards: rows.length,
    withADebrief: n(r => r.cardWhole !== null),
    judged: n(r => r.judged),
    cardWhole: n(r => r.cardWhole === true), cardNotWhole: n(r => r.cardWhole === false),
    dossierWhole: n(r => r.dossierWhole === true), dossierNotWhole: n(r => r.dossierWhole === false),
    previewWhole: n(r => r.previewWhole === true), previewNotWhole: n(r => r.previewWhole === false),
    notJudgedNoBrief: n(r => r.cardWhole !== null && !r.judged),
    bad: n(bad),
  }
}

/** The overnight question: for games that are over but unfinalized on the relay, what does the page show? `rows`: [{ id, finalizedAt (string|null), startedOverHoursAgo (number|null), statusText, hasDebrief }].
 *  "stale" = no finalized_at and started at least `minHours` ago. A stale game is "shown blank" when its card has no debrief. Pure. */
export const summariseOvernight = (rows, minHours = 4) => {
  const stale = rows.filter(r => r.finalizedAt === null && r.startedOverHoursAgo !== null && r.startedOverHoursAgo >= minHours)
  const finalized = rows.filter(r => r.finalizedAt !== null)
  const tally = (list) => list.reduce((m, r) => ({ ...m, [r.statusText]: (m[r.statusText] ?? 0) + 1 }), {})
  return {
    cards: rows.length,
    finalized: finalized.length, finalizedWithDebrief: finalized.filter(r => r.hasDebrief).length, finalizedNoDebrief: finalized.filter(r => !r.hasDebrief).length,
    staleUnfinalized: stale.length, staleWithDebrief: stale.filter(r => r.hasDebrief).length, staleShownBlank: stale.filter(r => !r.hasDebrief).length,
    staleStatusTexts: tally(stale), finalizedStatusTexts: tally(finalized),
  }
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const brief = 'West Ham defeated Birmingham 2-0 at St. Andrew\'s Stadium in a Paramount+ broadcast. Konstantinos Mavropanos scored in the 42nd minute and J. Ajala added a goal in the 51st minute this season. Birmingham remains 5th with 36 points through 21 games, while West Ham moves to 10th with 31 points through 21 games.'
  eq('brief keys: the id, the bare event id and the espn: form', briefKeysOf('EFL Championship_2026-12-19_e401880088'), ['EFL Championship_2026-12-19_e401880088', '401880088', 'espn:401880088'])
  eq('brief keys: an id with no event id is only itself', briefKeysOf('nhl_2026-12-18_e2026020560x'), ['nhl_2026-12-18_e2026020560x'])
  eq('the whole brief is whole', judgeText(brief, [brief]).whole, true)
  eq('a brief cut with an ellipsis is not whole', judgeText(brief.slice(0, 297).trimEnd() + '…', [brief]).whole, false)
  eq('...and says why', [judgeText(brief.slice(0, 297).trimEnd() + '…', [brief]).endsInCutEllipsis, judgeText(brief.slice(0, 297).trimEnd() + '…', [brief]).isPrefixOfALongerBrief], [true, true])
  eq('a text that matches no brief is not whole', judgeText('something else', [brief]).whole, false)
  eq('a brief that itself ends in an ellipsis may', judgeText('He waited…', ['He waited…']).whole, true)
  eq('surrounding whitespace is ignored', judgeText('  ' + brief + ' ', [brief]).whole, true)
  const first = 'West Ham defeated Birmingham 2-0 at St. Andrew\'s Stadium in a Paramount+ broadcast.'
  eq('a whole first sentence is whole', judgePreview(first, [brief]).whole, true)
  eq('an ellipsis preview says so', judgePreview(first.slice(0, 60) + '…', [brief]).endsInEllipsis, true)
  eq('a brief that ends in its own ellipsis is not reported as cut', judgeText('He waited…', ['He waited…']).endsInCutEllipsis, false)
  eq('the cut-ellipsis reason is reported', judgeText(brief.slice(0, 297).trimEnd() + '…', [brief]).endsInCutEllipsis, true)
  eq('a preview ended at St. is not whole', judgePreview('West Ham defeated Birmingham 2-0 at St.', [brief]).whole, false)
  eq('a preview cut with an ellipsis is not whole', judgePreview(first.slice(0, 60) + '…', [brief]).whole, false)
  eq('a one-sentence brief is its own preview', judgePreview('Only sentence.', ['Only sentence.']).whole, true)
  const rows = [
    { id: 'a', judged: true, cardWhole: true, dossierWhole: true, previewWhole: true },
    { id: 'b', judged: true, cardWhole: false, dossierWhole: true, previewWhole: true },
    { id: 'c', judged: true, cardWhole: true, dossierWhole: null, previewWhole: false },
    { id: 'd', judged: false, cardWhole: null, dossierWhole: null, previewWhole: null },
    { id: 'e', judged: false, cardWhole: true, dossierWhole: null, previewWhole: null },
  ]
  const t = summariseAll(rows)
  eq('totals: cards, with a debrief, judged', [t.cards, t.withADebrief, t.judged], [5, 4, 3])
  eq('totals: card whole and not whole', [t.cardWhole, t.cardNotWhole], [3, 1])
  eq('totals: preview not whole is counted', t.previewNotWhole, 1)
  eq('a card with any present field false is bad; null is not false', t.bad, 2)
  eq('a debrief with no relay brief is not judged', t.notJudgedNoBrief, 1)
  const ov = summariseOvernight([
    { id: 'a', finalizedAt: '2026-12-21 02:45:27', startedOverHoursAgo: 9, statusText: 'Final', hasDebrief: true },
    { id: 'b', finalizedAt: '2026-12-21 02:45:27', startedOverHoursAgo: 9, statusText: 'Final', hasDebrief: false },
    { id: 'c', finalizedAt: null, startedOverHoursAgo: 5, statusText: 'Final', hasDebrief: false },
    { id: 'd', finalizedAt: null, startedOverHoursAgo: 6, statusText: 'In progress', hasDebrief: true },
    { id: 'e', finalizedAt: null, startedOverHoursAgo: 1, statusText: 'In progress', hasDebrief: false },
    { id: 'f', finalizedAt: null, startedOverHoursAgo: null, statusText: '7:30 PM', hasDebrief: false },
    { id: 'g', finalizedAt: null, startedOverHoursAgo: 7, statusText: 'Final', hasDebrief: false },
  ])
  eq('overnight: stale means no finalized_at and started 4h+ ago', [ov.cards, ov.finalized, ov.staleUnfinalized], [7, 2, 3])
  eq('overnight: stale shown blank / with debrief', [ov.staleShownBlank, ov.staleWithDebrief], [2, 1])
  eq('overnight: finalized with / without debrief', [ov.finalizedWithDebrief, ov.finalizedNoDebrief], [1, 1])
  eq('overnight: stale status texts tallied', ov.staleStatusTexts, { Final: 2, 'In progress': 1 })
  const wrong = []
  const refuse = (name, got, want) => { if (JSON.stringify(got) === JSON.stringify(want)) wrong.push(name) }
  refuse('a null field counted as bad', summariseAll([{ id: 'x', judged: true, cardWhole: null, dossierWhole: null, previewWhole: null }]).bad, 1)
  refuse('a cut text called whole', judgeText(brief.slice(0, 297).trimEnd() + '…', [brief]).whole, true)
  refuse('St. called a sentence end', judgePreview('West Ham defeated Birmingham 2-0 at St.', [brief]).whole, true)
  if (wrong.length) bad.push(`expectations that should have been refused were not: ${wrong.join('; ')}`)
  if (bad.length) { console.error('live-card-probe self-test FAILED:\n  ' + bad.join('\n  ')); process.exit(1) }
  console.log('live-card-probe self-test: ok (the deliberately wrong expectations were refused)')
}

const argOf = (name, def) => { const i = process.argv.indexOf(name); return i >= 0 ? process.argv[i + 1] : def }
const etDay = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York', year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date())

const runAll = async () => {
  const day = argOf('--day', etDay())
  const { chromium } = await import('playwright')
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
  const errors = []; page.on('pageerror', e => errors.push(String(e)))
  await page.goto(`${SITE}/?date=${day}`, { waitUntil: 'networkidle' })
  await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
  await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
  const ctx = await (await fetch(`${RELAY}/context/date/${day}`)).json().catch(() => null)
  const cards = await page.evaluate(() => [...document.querySelectorAll('.desk-card[data-game-id]')].map(c => ({ id: c.getAttribute('data-game-id'), name: (c.querySelector('h3, .desk-card__matchup, .matchup')?.textContent ?? '').trim().slice(0, 60), debrief: [...c.querySelectorAll('.debrief-watching__text')].map(e => e.textContent ?? ''), hasInspect: !!c.querySelector('.desk-card__inspect') })))
  const rows = [], problems = []
  for (const c of cards) {
    const texts = (ctx?.briefs ?? []).filter(b => briefKeysOf(c.id).includes(String(b.game_id))).map(b => b.brief_text)
    const row = { id: c.id, judged: false, cardWhole: null, dossierWhole: null, previewWhole: null }
    if (c.debrief.length > 0) {
      const js = c.debrief.map(t => judgeText(t, texts))
      row.judged = texts.length > 0
      row.cardWhole = texts.length === 0 ? null : js.every(j => j.whole)
      if (texts.length === 0) row.cardWhole = true   // counted as present; reported separately as notJudgedNoBrief
      if (texts.length > 0 && !row.cardWhole) problems.push({ id: c.id, where: 'card', length: js[0].length, closing: c.debrief[0].trim().slice(-50), endsInCutEllipsis: js[0].endsInCutEllipsis, prefixOfLonger: js[0].isPrefixOfALongerBrief })
      if (texts.length > 0 && c.hasInspect) {
        await page.click(`.desk-card[data-game-id="${c.id}"] .desk-card__inspect`).catch(() => {})
        await page.waitForTimeout(900)
        const d = await page.evaluate(() => ({ texts: [...document.querySelectorAll('#inspector-drawer .debrief-watching__text')].map(e => e.textContent ?? ''), preview: [...document.querySelectorAll('.amb-preview__excerpt')].map(e => e.textContent ?? '') }))
        if (d.texts.length) { row.dossierWhole = d.texts.every(t => judgeText(t, texts).whole); if (!row.dossierWhole) problems.push({ id: c.id, where: 'dossier', length: d.texts[0].trim().length, closing: d.texts[0].trim().slice(-50) }) }
        if (d.preview.length) { row.previewWhole = d.preview.every(t => judgePreview(t, texts).whole); if (!row.previewWhole) problems.push({ id: c.id, where: 'preview', length: d.preview[0].trim().length, closing: d.preview[0].trim().slice(-50) }) }
        await page.keyboard.press('Escape').catch(() => {})
        await page.waitForTimeout(200)
      }
    }
    rows.push(row)
  }
  await browser.close()
  const summary = summariseAll(rows)
  const out = { generated_at: new Date().toISOString(), url: `${SITE}/?date=${day}`, day, mode: 'all cards', errors, summary, problems,
    coverage: `${summary.cards} cards read; ${summary.withADebrief} carry a debrief; ${summary.judged} judged against the relay's briefs (${summary.notJudgedNoBrief} debriefs have no brief on the relay to judge by); the Dossier and rail preview were opened for the ${rows.filter(r => r.dossierWhole !== null || r.previewWhole !== null).length} judged cards that have an Inspect button` }
  out.verdict = summary.withADebrief === 0 ? 'NOT JUDGED: no card carries a debrief' : summary.judged === 0 ? 'NOT JUDGED: the relay holds no brief for any card with a debrief' : (summary.bad === 0 && errors.length === 0 ? 'PASS' : 'FAIL')
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/live-card-probe-all-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(out.verdict, '|', out.coverage)
  console.log(JSON.stringify(summary)); if (problems.length) console.log(JSON.stringify(problems.slice(0, 20)))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

const runOvernight = async () => {
  const day = argOf('--day', etDay())
  const { chromium } = await import('playwright')
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
  const errors = []; page.on('pageerror', e => errors.push(String(e)))
  await page.goto(`${SITE}/?date=${day}`, { waitUntil: 'networkidle' })
  await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
  await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
  const ctx = await (await fetch(`${RELAY}/context/date/${day}`)).json().catch(() => null)
  const games = [...(ctx?.games?.regular ?? []), ...(ctx?.games?.postseason ?? [])]
  const byId = new Map(games.map(g => [String(g.id), g]))
  const cards = await page.evaluate(() => [...document.querySelectorAll('.desk-card[data-game-id]')].map(c => ({ id: c.getAttribute('data-game-id'), statusText: (c.querySelector('.desk-card__status')?.textContent ?? '').trim(), hasDebrief: c.querySelectorAll('.debrief-watching__text').length > 0 })))
  const nowMs = Date.now()
  const rows = cards.filter(c => byId.has(c.id)).map(c => {
    const g = byId.get(c.id)
    const t = g.start_time ? Date.parse(g.start_time.replace(/Z$/, ':00Z').replace(/(\d{2}:\d{2}):00:00Z$/, '$1:00Z')) : NaN
    return { id: c.id, finalizedAt: g.finalized_at === undefined || g.finalized_at === null ? null : String(g.finalized_at), startedOverHoursAgo: Number.isNaN(t) ? null : (nowMs - t) / 3600000, statusText: c.statusText, hasDebrief: c.hasDebrief, sport: g.sport, home: g.home, away: g.away }
  })
  await browser.close()
  const summary = summariseOvernight(rows)
  const stale = rows.filter(r => r.finalizedAt === null && r.startedOverHoursAgo !== null && r.startedOverHoursAgo >= 4).map(r => ({ id: r.id, game: `${r.away} @ ${r.home}`, hoursSinceStart: Math.round(r.startedOverHoursAgo * 10) / 10, statusText: r.statusText, hasDebrief: r.hasDebrief }))
  const out = { generated_at: new Date().toISOString(), url: `${SITE}/?date=${day}`, day, mode: 'overnight', errors, summary, staleGames: stale,
    coverage: `${cards.length} cards on the page; ${rows.length} matched a relay game row by id; ${summary.staleUnfinalized} are stale (no finalized_at, started 4+ hours before this run)` }
  out.verdict = summary.staleUnfinalized === 0 ? 'NOT JUDGED: no stale unfinalized game on this day at this hour' : (summary.staleShownBlank > 0 ? 'GAP VISIBLE: stale games show no debrief' : 'NO GAP: every stale game shows a debrief')
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/live-card-probe-overnight-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(out.verdict, '|', out.coverage); console.log(JSON.stringify(summary)); console.log(JSON.stringify(stale))
}

const run = async () => {
  if (process.argv.includes('--overnight')) return runOvernight()
  if (process.argv.includes('--all')) return runAll()
  const home = argOf('--home', null), away = argOf('--away', null), day = argOf('--day', etDay())
  if (!home || !away) { console.error('--home and --away are required'); process.exit(2) }
  const { chromium } = await import('playwright')
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const page = await browser.newPage({ viewport: { width: 1000, height: 1400 } })
  const errors = []; page.on('pageerror', e => errors.push(String(e)))
  await page.goto(`${SITE}/?date=${day}`, { waitUntil: 'networkidle' })
  await page.evaluate(() => document.querySelectorAll('.lens-off').forEach(e => e.classList.remove('lens-off')))
  await page.waitForSelector('.desk-card', { timeout: 30000 }).catch(() => {})
  const found = await page.evaluate(([h, a]) => {
    const c = [...document.querySelectorAll('.desk-card')].find(x => (x.textContent ?? '').includes(h) && (x.textContent ?? '').includes(a))
    if (!c) return null
    return { id: c.getAttribute('data-game-id'), cardDebrief: [...c.querySelectorAll('.debrief-watching__text')].map(e => e.textContent ?? ''), hasInspect: !!c.querySelector('.desk-card__inspect') }
  }, [home, away])
  const out = { generated_at: new Date().toISOString(), url: `${SITE}/?date=${day}`, day, home, away, cardFound: !!found, gameId: found?.id ?? null, errors }
  if (found) {
    const ctx = await (await fetch(`${RELAY}/context/date/${day}`)).json().catch(() => null)
    const briefs = (ctx?.briefs ?? []).filter(b => briefKeysOf(found.id).includes(String(b.game_id))).map(b => ({ type: b.brief_type, text: b.brief_text }))
    out.relayBriefs = briefs.map(b => ({ type: b.type, length: String(b.text ?? '').trim().length }))
    const texts = briefs.map(b => b.text)
    out.card = found.cardDebrief.map(t => ({ ...judgeText(t, texts), closing: t.trim().slice(-50) }))
    await page.locator(`.desk-card[data-game-id="${found.id}"]`).first().screenshot({ path: 'outbox/live-card-probe-card.png' }).catch(() => {})
    if (found.hasInspect) {
      await page.click(`.desk-card[data-game-id="${found.id}"] .desk-card__inspect`)
      await page.waitForTimeout(2500)
      const dossier = await page.evaluate(() => ({
        texts: [...document.querySelectorAll('#inspector-drawer .debrief-watching__text')].map(e => e.textContent ?? ''),
        preview: [...document.querySelectorAll('.amb-preview__excerpt')].map(e => e.textContent ?? ''),
      }))
      out.dossier = dossier.texts.map(t => ({ ...judgeText(t, texts), closing: t.trim().slice(-50) }))
      out.railPreview = dossier.preview.map(t => ({ ...judgePreview(t, texts), closing: t.trim().slice(-50) }))
      await page.screenshot({ path: 'outbox/live-card-probe-dossier.png' }).catch(() => {})
    }
  }
  await browser.close()
  const all = [...(out.card ?? []), ...(out.dossier ?? [])]
  out.coverage = `card debrief texts ${out.card?.length ?? 0}, Dossier debrief texts ${out.dossier?.length ?? 0}, rail previews ${out.railPreview?.length ?? 0}; relay briefs for the game ${out.relayBriefs?.length ?? 0}`
  out.verdict = !out.cardFound ? 'FAIL: the card was not found' : (out.relayBriefs?.length ?? 0) === 0 ? 'NOT JUDGED: the relay holds no brief for this game' : all.length === 0 ? 'NOT JUDGED: no debrief text was on the page' : all.every(x => x.whole) && (out.railPreview ?? []).every(x => x.whole) && errors.length === 0 ? 'PASS' : 'FAIL'
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/live-card-probe-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(out.verdict, '|', out.coverage)
  console.log(JSON.stringify({ card: out.card, dossier: out.dossier, railPreview: out.railPreview }))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else run().catch(e => { console.error(e); process.exit(1) })
}
