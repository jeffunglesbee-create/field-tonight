// field-tonight: the A5 "as of" label, read on the DEPLOYED page in a real Chromium on a runner (the authoring sandbox cannot reach *.workers.dev).
// A5 of field-laboratory docs/CC-CMD-2026-08-23-finality-dimension.md, ported here 2026-12-18 (outbox/cc-session-2026-12-18-brief-age-a5-tonight.md, "Not verified": the label on the deployed page).
//
// The rule (owner, 2026-12-18: "Only past the next cron tick"): a `game_live` brief carries "as of H:MM AM/PM ET" when the clock is strictly later than the UTC quarter-hour mark that opens its
// `updated_at`, plus 15 minutes, plus 4 minutes of slack. Nothing else is labelled.
//
// What this reads, per ET day (today, then yesterday: a finished game's live brief stops being rewritten, so yesterday is where a stale one is certain):
//   - the flip card of every game with a brief (`.desk-card--flippable`, the label `.desk-card__brief-asof`);
//   - the Edition's reader rows (`#panel-briefs .ed-brief`, `.ed-brief__asof`) and its lead story (`#edition-hero`, `.ed-hero__asof`);
//   - the Dossier overview (`[data-testid="dossier-brief"]`, `.dossier__asof`) of ONE labelled game and ONE unlabelled control per day.
//
// HOW A LABEL IS JUDGED (the premise this probe stands on, and the one command that tried to refute it: the first runner run). The page's own relay response (`/context/date/...`, captured off the
// wire by the browser, not fetched a second time) is the input. The brief a card shows is found by CONTENT: the payload brief that joins to the card's game (`brief.game_id` = the card's id, or the
// card's ESPN event id with an `espn:` prefix removed, the join `Desk.briefKeyMatches` makes) AND whose `brief_text` equals the prose on the card. That does not re-derive which brief the page chose
// (`Desk.briefsByGame`), so it cannot agree with the page by construction. The expected label is then computed by a SECOND implementation of the rule written here, from that brief's type and
// `updated_at`, at both ends of the read window (navigation start, end of read); a brief whose threshold falls between the two is BORDERLINE and judged neither way.
//
// What it does NOT prove: that the page chose the right brief for a game (that is `Desk.briefsByGame`'s own suite), any game on another day, another browser, or a phone viewport.
//
// Verdicts, never mixed. PASS: no row wrong, every surface read (flip card, Edition reader, Dossier) has at least one LABEL-OK, no page error. NO-STALE: nothing wrong, and no brief on any card is past
// the cutoff, so the label could not show; the page's silence is the right answer but proves nothing about the label (printed, never counted as a pass). PARTIAL: nothing wrong, but a surface that
// should show a label was not read with one. NOT-READ: no flip card was drawn on either day. FAIL: any row wrong, or a page error. Exit status 0 only for PASS.
//
// Usage: node scripts/tonight-brief-asof-probe.mjs --self-test
//        node scripts/tonight-brief-asof-probe.mjs        (the browser half; runner only)
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

// PROBE_SITE points a dry run at a local copy of public/ (the page still reads the real relay); the runner leaves it unset and reads the deployed site.
const SITE = process.env.PROBE_SITE ?? 'https://field-tonight.jeffunglesbee.workers.dev'
export const LABEL_RE = /^as of \d{1,2}:\d\d (AM|PM) ET$/
const TICK_MS = 15 * 60 * 1000
const SLACK_MS = 4 * 60 * 1000
/** The classes of a judged row that are a defect. */
export const WRONG = ['DUPLICATE', 'BAD-FORMAT', 'LABEL-ON-CURRENT', 'LABEL-MISSING', 'LABEL-WRONG', 'UNMATCHED', 'AMBIGUOUS', 'HERO-MISMATCH']

/** The relay's `updated_at`, "YYYY-MM-DD HH:MM:SS" UTC, as epoch milliseconds. Anything else, including an impossible date, is null. Pure. */
export const parseStamp = s => {
  if (typeof s !== 'string') return null
  const m = /^(\d{4})-(\d{2})-(\d{2}) (\d{2}):(\d{2}):(\d{2})$/.exec(s.trim())
  if (!m) return null
  const [y, mo, d, h, mi, se] = m.slice(1).map(Number)
  if (mo < 1 || mo > 12 || d < 1 || h > 23 || mi > 59 || se > 59) return null
  const ms = Date.UTC(y, mo - 1, d, h, mi, se)
  const dt = new Date(ms)
  return dt.getUTCMonth() === mo - 1 && dt.getUTCDate() === d ? ms : null
}

/** The instant after which a brief written at `writtenMs` is older than the next cron tick. Pure. */
export const labelFromMs = writtenMs => writtenMs - (writtenMs % TICK_MS) + TICK_MS + SLACK_MS

/** "8:17 PM" in America/New_York, assembled from parts (newer ICU puts a narrow no-break space before the period in the joined string). Pure. */
export const clockET = ms => {
  const p = new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York', hour: 'numeric', minute: '2-digit', hourCycle: 'h12' }).formatToParts(new Date(ms))
  const g = t => p.find(x => x.type === t).value
  return `${g('hour')}:${g('minute')} ${g('dayPeriod')}`
}

/** The label a payload brief should carry at `nowMs`, or null. Pure. */
export const expectedLabel = (brief, nowMs) => {
  if (brief?.brief_type !== 'game_live') return null
  const written = parseStamp(brief.updated_at)
  if (written === null) return null
  return nowMs > labelFromMs(written) ? `as of ${clockET(written)} ET` : null
}

/** Does this payload brief join to this payload game? The join `Desk.briefKeyMatches` makes: the game's id, or its ESPN event id once an `espn:` prefix is removed. Pure. */
export const joins = (game, brief) => {
  const raw = brief?.game_id
  if (typeof raw !== 'string' || raw === '') return false
  const stripped = raw.startsWith('espn:') ? raw.slice(5) : raw
  return raw === game.id || (game.espn_event_id != null && String(game.espn_event_id) === stripped)
}

/** The payload briefs a card's prose can be: they join to the game and their text is the text shown. Pure. */
export const shownBriefs = (game, shownText, briefs) => (briefs ?? []).filter(b => joins(game, b) && typeof b.brief_text === 'string' && b.brief_text.trim() === String(shownText ?? '').trim())

/** One surface's row, judged. `shownLabels`: the texts of the label elements on it. `matches`: from shownBriefs. [nowLo, nowHi]: the read window. Returns { cls, want } (want: the expected label, null for none, undefined when it could not be told). Pure. */
export const judge = ({ shownLabels, matches, nowLo, nowHi }) => {
  if (matches.length === 0) return { cls: 'UNMATCHED', want: undefined }
  const wants = new Set()
  for (const b of matches) {
    const lo = expectedLabel(b, nowLo), hi = expectedLabel(b, nowHi)
    if (lo !== hi) return { cls: 'BORDERLINE', want: undefined }
    wants.add(lo)
  }
  if (wants.size > 1) return { cls: 'AMBIGUOUS', want: undefined }
  const want = [...wants][0]
  if (shownLabels.length > 1) return { cls: 'DUPLICATE', want }
  const got = shownLabels[0] ?? null
  if (got !== null && !LABEL_RE.test(got)) return { cls: 'BAD-FORMAT', want }
  if (want === null) return { cls: got === null ? 'PLAIN-OK' : 'LABEL-ON-CURRENT', want }
  if (got === null) return { cls: 'LABEL-MISSING', want }
  return { cls: got === want ? 'LABEL-OK' : 'LABEL-WRONG', want }
}

/** The lead story must say what the reader row of the same game says: both the label or both nothing. No reader row (the game has no brief to read) means the lead carries nothing. Pure. */
export const judgeLead = ({ heroLabels, readerLabels }) => {
  const want = readerLabels ?? []
  return JSON.stringify(heroLabels) === JSON.stringify(want) ? { cls: heroLabels.length ? 'LABEL-OK' : 'PLAIN-OK', want: want[0] ?? null } : { cls: 'HERO-MISMATCH', want: want[0] ?? null }
}

/** The run's verdict. `rows`: [{ surface, cls, want }]. `pageErrors`: number. Pure. */
export const verdictOf = ({ rows, pageErrors }) => {
  if (!rows.some(r => r.surface === 'flip')) return 'NOT-READ'
  if (pageErrors > 0 || rows.some(r => WRONG.includes(r.cls))) return 'FAIL'
  const staleSeen = rows.some(r => r.want !== null && r.want !== undefined)
  if (!staleSeen) return 'NO-STALE'
  const ok = s => rows.some(r => r.surface === s && r.cls === 'LABEL-OK')
  return ok('flip') && ok('edition-reader') && ok('dossier') ? 'PASS' : 'PARTIAL'
}

/** Counts by surface and class, for the manifest. Pure. */
export const tally = rows => {
  const out = {}
  for (const r of rows) { out[r.surface] ??= {}; out[r.surface][r.cls] = (out[r.surface][r.cls] ?? 0) + 1 }
  return out
}

const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}: got ${JSON.stringify(got)} want ${JSON.stringify(want)}`) }
  const at = s => Date.parse(s)
  const live = u => ({ brief_type: 'game_live', updated_at: u })
  // parseStamp
  eq('a good stamp parses as UTC', parseStamp('2026-12-18 01:17:30'), Date.UTC(2026, 11, 18, 1, 17, 30))
  eq('an ISO stamp with a T is not the relay\'s shape', parseStamp('2026-12-18T01:17:30Z'), null)
  eq('a stamp with a T and no zone is not the relay\'s shape (the F# wants a space at index 10)', parseStamp('2026-12-18T01:17:30'), null)
  eq('a stamp with trailing text is not the relay\'s shape', parseStamp('2026-12-18 01:17:30Z'), null)
  eq('a stamp with surrounding spaces is read as the F# does (trimmed)', parseStamp(' 2026-12-18 01:17:30 '), Date.UTC(2026, 11, 18, 1, 17, 30))
  eq('an impossible date is null (Feb 30)', parseStamp('2026-02-30 10:00:00'), null)
  eq('an impossible hour is null', parseStamp('2026-12-18 24:00:00'), null)
  eq('no stamp is null', parseStamp(undefined), null)
  // expectedLabel: written 01:17:30Z, tick opens 01:15, the cutoff is 01:34:00Z; EST so 8:17 PM the evening before
  eq('exactly at the cutoff there is no label (strictly later)', expectedLabel(live('2026-12-18 01:17:30'), at('2026-12-18T01:34:00Z')), null)
  eq('one second after the cutoff the label shows, in ET', expectedLabel(live('2026-12-18 01:17:30'), at('2026-12-18T01:34:01Z')), 'as of 8:17 PM ET')
  eq('one second before the cutoff there is no label', expectedLabel(live('2026-12-18 01:17:30'), at('2026-12-18T01:33:59Z')), null)
  eq('a brief written on the quarter hour is cut at the next tick plus the slack', expectedLabel(live('2026-12-18 01:15:00'), at('2026-12-18T01:34:01Z')), 'as of 8:15 PM ET')
  eq('a write one second before a quarter hour belongs to the tick that opened at 01:00, so it is cut at 01:19:00: one second after, labelled', expectedLabel(live('2026-12-18 01:14:59'), at('2026-12-18T01:19:01Z')), 'as of 8:14 PM ET')
  eq('and one second before 01:19:00 it is not', expectedLabel(live('2026-12-18 01:14:59'), at('2026-12-18T01:18:59Z')), null)
  eq('summer time is EDT (UTC-4): 23:50Z is 7:50 PM', expectedLabel(live('2026-07-04 23:50:00'), at('2026-07-05T00:05:00Z')), 'as of 7:50 PM ET')
  eq('a recap is never labelled', expectedLabel({ brief_type: 'game_recap', updated_at: '2026-12-18 01:17:30' }, at('2026-12-19T00:00:00Z')), null)
  eq('a brief with no type is never labelled', expectedLabel({ updated_at: '2026-12-18 01:17:30' }, at('2026-12-19T00:00:00Z')), null)
  eq('a live brief with no time is never labelled', expectedLabel({ brief_type: 'game_live' }, at('2026-12-19T00:00:00Z')), null)
  eq('a live brief with an unusable time is never labelled', expectedLabel(live('2026-02-30 10:00:00'), at('2026-12-19T00:00:00Z')), null)
  // joins and shownBriefs
  const game = { id: 'NBA_2026-12-17_e401910130', espn_event_id: 401910130 }
  eq('a brief joins by the game id', joins(game, { game_id: 'NBA_2026-12-17_e401910130' }), true)
  eq('a brief joins by the ESPN event id, as text', joins(game, { game_id: '401910130' }), true)
  eq('a brief joins by the ESPN event id behind an espn: prefix', joins(game, { game_id: 'espn:401910130' }), true)
  eq('another event id does not join', joins(game, { game_id: '401910131' }), false)
  eq('a game with no event id joins only by its id', joins({ id: 'g', espn_event_id: null }, { game_id: 'null' }), false)
  eq('a brief with no game id joins nothing', joins(game, {}), false)
  const b1 = { game_id: '401910130', brief_text: ' Same prose. ', brief_type: 'game_live', updated_at: '2026-12-18 01:17:30' }
  const b2 = { game_id: '401910130', brief_text: 'Other prose.', brief_type: 'pre_game', updated_at: '2026-12-17 20:00:00' }
  const b3 = { game_id: '401910131', brief_text: 'Same prose.', brief_type: 'game_live', updated_at: '2026-12-18 01:17:30' }
  eq('the shown brief is the one that joins AND has the shown text (trim-insensitive)', shownBriefs(game, 'Same prose.', [b1, b2, b3]), [b1])
  eq('the same prose on another game\'s brief is not this card\'s brief', shownBriefs(game, 'Same prose.', [b3]), [])
  // judge: written 01:17:30Z, cutoff 01:34:00Z; the window is wholly after (01:40..01:41) or wholly before (01:20..01:21)
  const late = { nowLo: at('2026-12-18T01:40:00Z'), nowHi: at('2026-12-18T01:41:00Z') }
  const early = { nowLo: at('2026-12-18T01:20:00Z'), nowHi: at('2026-12-18T01:21:00Z') }
  const across = { nowLo: at('2026-12-18T01:33:30Z'), nowHi: at('2026-12-18T01:34:30Z') }
  const J = (shownLabels, w, ms = [b1]) => judge({ shownLabels, matches: ms, ...w }).cls
  eq('stale and labelled right is LABEL-OK', J(['as of 8:17 PM ET'], late), 'LABEL-OK')
  eq('stale and not labelled is LABEL-MISSING', J([], late), 'LABEL-MISSING')
  eq('stale and labelled with another time is LABEL-WRONG', J(['as of 8:18 PM ET'], late), 'LABEL-WRONG')
  eq('current and not labelled is PLAIN-OK', J([], early), 'PLAIN-OK')
  eq('current and labelled is LABEL-ON-CURRENT', J(['as of 8:17 PM ET'], early), 'LABEL-ON-CURRENT')
  eq('two labels on one row is DUPLICATE', J(['as of 8:17 PM ET', 'as of 8:17 PM ET'], late), 'DUPLICATE')
  eq('a label in UTC is BAD-FORMAT', J(['as of 01:17 UTC'], late), 'BAD-FORMAT')
  eq('a label with a bare time is BAD-FORMAT', J(['8:17 PM ET'], late), 'BAD-FORMAT')
  eq('a card whose prose is in no payload brief is UNMATCHED', J([], late, []), 'UNMATCHED')
  eq('a threshold inside the read window is BORDERLINE, never judged', J(['as of 8:17 PM ET'], across), 'BORDERLINE')
  eq('two payload briefs for one card that disagree are AMBIGUOUS', J([], late, [b1, { ...b3, game_id: '401910130', updated_at: '2026-12-18 01:40:00' }]), 'AMBIGUOUS')
  eq('a recap read late carries nothing and that is PLAIN-OK', J([], late, [{ ...b1, brief_type: 'game_recap' }]), 'PLAIN-OK')
  eq('want is the label when stale', judge({ shownLabels: [], matches: [b1], ...late }).want, 'as of 8:17 PM ET')
  // judgeLead
  eq('a lead with the reader row\'s label is LABEL-OK', judgeLead({ heroLabels: ['as of 8:17 PM ET'], readerLabels: ['as of 8:17 PM ET'] }).cls, 'LABEL-OK')
  eq('a lead with nothing where the reader has nothing is PLAIN-OK', judgeLead({ heroLabels: [], readerLabels: [] }).cls, 'PLAIN-OK')
  eq('a lead with a label where the reader has none is HERO-MISMATCH', judgeLead({ heroLabels: ['as of 8:17 PM ET'], readerLabels: [] }).cls, 'HERO-MISMATCH')
  eq('a lead with none where the reader has one is HERO-MISMATCH', judgeLead({ heroLabels: [], readerLabels: ['as of 8:17 PM ET'] }).cls, 'HERO-MISMATCH')
  eq('a lead with a game that has no reader row must carry nothing', judgeLead({ heroLabels: ['as of 8:17 PM ET'], readerLabels: null }).cls, 'HERO-MISMATCH')
  // verdictOf
  const R = (surface, cls, want = null) => ({ surface, cls, want })
  const L = 'as of 8:17 PM ET'
  const full = [R('flip', 'LABEL-OK', L), R('edition-reader', 'LABEL-OK', L), R('dossier', 'LABEL-OK', L), R('flip', 'PLAIN-OK')]
  eq('every surface with a label read right is PASS', verdictOf({ rows: full, pageErrors: 0 }), 'PASS')
  eq('a page error is FAIL even when every row is right', verdictOf({ rows: full, pageErrors: 1 }), 'FAIL')
  eq('one wrong row is FAIL', verdictOf({ rows: [...full, R('edition-reader', 'LABEL-MISSING', L)], pageErrors: 0 }), 'FAIL')
  eq('a wrong lead is FAIL', verdictOf({ rows: [...full, R('edition-lead', 'HERO-MISMATCH', L)], pageErrors: 0 }), 'FAIL')
  eq('an unmatched card is FAIL, not skipped', verdictOf({ rows: [...full, R('flip', 'UNMATCHED')], pageErrors: 0 }), 'FAIL')
  eq('no stale brief anywhere is NO-STALE, never PASS', verdictOf({ rows: [R('flip', 'PLAIN-OK'), R('edition-reader', 'PLAIN-OK')], pageErrors: 0 }), 'NO-STALE')
  eq('a label on the flip card but none read on the Dossier is PARTIAL', verdictOf({ rows: full.filter(r => r.surface !== 'dossier'), pageErrors: 0 }), 'PARTIAL')
  eq('a label on the flip card but none read on the Edition reader is PARTIAL', verdictOf({ rows: full.filter(r => r.surface !== 'edition-reader'), pageErrors: 0 }), 'PARTIAL')
  eq('the lead story alone does not stand in for the reader', verdictOf({ rows: [...full.filter(r => r.surface !== 'edition-reader'), R('edition-lead', 'LABEL-OK', L)], pageErrors: 0 }), 'PARTIAL')
  eq('borderline rows are not wrong and are not a label read: PARTIAL', verdictOf({ rows: [R('flip', 'LABEL-OK', L), R('edition-reader', 'BORDERLINE'), R('dossier', 'LABEL-OK', L)], pageErrors: 0 }), 'PARTIAL')
  eq('no flip card at all is NOT-READ', verdictOf({ rows: [R('edition-reader', 'LABEL-OK', L)], pageErrors: 0 }), 'NOT-READ')
  eq('NOT-READ outranks a page error (nothing was drawn to be wrong)', verdictOf({ rows: [], pageErrors: 3 }), 'NOT-READ')
  // the list is written out here, not read from WRONG: a loop over WRONG would skip exactly the class a mutation removed from it
  for (const c of ['DUPLICATE', 'BAD-FORMAT', 'LABEL-ON-CURRENT', 'LABEL-MISSING', 'LABEL-WRONG', 'UNMATCHED', 'AMBIGUOUS', 'HERO-MISMATCH']) eq(`${c} alone is FAIL, never PASS or NO-STALE`, verdictOf({ rows: [...full, R('edition-reader', c, L)], pageErrors: 0 }), 'FAIL')
  eq('a row whose want could not be told (undefined) is not a stale brief seen: NO-STALE', verdictOf({ rows: [R('flip', 'PLAIN-OK'), { surface: 'edition-reader', cls: 'BORDERLINE', want: undefined }], pageErrors: 0 }), 'NO-STALE')
  eq('a label read on the Edition reader and the Dossier but none on the flip card is PARTIAL', verdictOf({ rows: [R('flip', 'PLAIN-OK'), R('edition-reader', 'LABEL-OK', L), R('dossier', 'LABEL-OK', L)], pageErrors: 0 }), 'PARTIAL')
  eq('tally counts by surface and class', tally([R('flip', 'LABEL-OK'), R('flip', 'LABEL-OK'), R('flip', 'PLAIN-OK'), R('dossier', 'LABEL-OK')]), { flip: { 'LABEL-OK': 2, 'PLAIN-OK': 1 }, dossier: { 'LABEL-OK': 1 } })
  eq('every defect class is in WRONG (and the right ones are not)', ['LABEL-OK', 'PLAIN-OK', 'BORDERLINE'].some(c => WRONG.includes(c)), false)
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', verdictOf({ rows: [R('flip', 'PLAIN-OK')], pageErrors: 0 }), 'PASS')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('tonight-brief-asof-probe self-test: ok (the deliberately wrong expectation was refused)')
}

// ── the browser half (not run by --self-test) ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
const probe = async () => {
  const { chromium } = await import('playwright')
  const et = d => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/New_York' }).format(d)
  const days = [et(new Date()), et(new Date(Date.now() - 86400000))]
  const out = { probedAt: new Date().toISOString(), days }
  const browser = await chromium.launch(process.env.PW_CHROMIUM_EXECUTABLE ? { executablePath: process.env.PW_CHROMIUM_EXECUTABLE, args: ['--no-sandbox'] } : {})
  const rows = []
  const pageErrors = []
  const payloadCounts = {}
  const gamesSeen = {}

  /** Open one page; return it with the relay's own context responses captured off the wire and the read window's start. */
  const open = async (path, ready) => {
    const page = await browser.newPage({ viewport: { width: 1280, height: 1600 } })
    const errors = []; page.on('pageerror', e => errors.push(String(e)))
    const payloads = []
    page.on('response', async r => {
      const u = new URL(r.url())
      if (u.pathname.startsWith('/context/date/') && r.status() === 200) payloads.push(await r.json().catch(() => null))
    })
    const nowLo = Date.now()
    await page.goto(`${SITE}${path}`, { waitUntil: 'domcontentloaded' })
    await page.waitForSelector(ready, { timeout: 30000 }).catch(() => {})
    await page.waitForTimeout(6000)
    return { page, errors, payloads, nowLo }
  }
  const world = payloads => {
    const games = new Map(), briefs = new Map()
    for (const p of payloads) {
      if (!p) continue
      for (const g of [...(p.games?.regular ?? []), ...(p.games?.postseason ?? [])]) games.set(g.id, g)
      for (const b of p.briefs ?? []) briefs.set(b.id, b)
    }
    return { games, briefs: [...briefs.values()] }
  }
  const judgeRow = (surface, day, gameId, shownText, shownLabels, w, win) => {
    const game = w.games.get(gameId) ?? { id: gameId, espn_event_id: null }
    const matches = shownBriefs(game, shownText, w.briefs)
    const j = judge({ shownLabels, matches, nowLo: win.nowLo, nowHi: win.nowHi })
    const m = matches[0]
    return { surface, day, game: gameId, cls: j.cls, want: j.want, got: shownLabels, briefType: m?.brief_type ?? null, updatedAt: m?.updated_at ?? null }
  }

  for (const day of days) {
    // 1. flip cards
    const flip = await open(`/?date=${day}&lens=board`, '.desk-card')
    const cards = await flip.page.$$eval('.desk-card--flippable', cs => cs.map(c => ({ game: c.getAttribute('data-game-id'), text: c.querySelector('.desk-card__brief-text')?.textContent ?? '', labels: [...c.querySelectorAll('.desk-card__brief-asof')].map(n => n.textContent) }))).catch(() => [])
    const flipWin = { nowLo: flip.nowLo, nowHi: Date.now() }
    const wFlip = world(flip.payloads)
    payloadCounts[day] = { responses: flip.payloads.length, games: wFlip.games.size, briefs: wFlip.briefs.length, gameLive: wFlip.briefs.filter(b => b.brief_type === 'game_live').length }
    const flipRows = cards.map(c => judgeRow('flip', day, c.game, c.text, c.labels, wFlip, flipWin))
    rows.push(...flipRows)
    pageErrors.push(...flip.errors); await flip.page.close()

    // 2. the Edition: the reader rows, then the lead story against its own reader row
    const ed = await open(`/?date=${day}&lens=edition`, '#edition-hero')
    const read = await ed.page.evaluate(() => ({
      reader: [...document.querySelectorAll('#panel-briefs .ed-brief')].map(a => ({ game: a.getAttribute('data-brief-game'), text: a.querySelector('.ed-brief__text')?.textContent ?? '', labels: [...a.querySelectorAll('.ed-brief__asof')].map(n => n.textContent) })),
      lead: document.getElementById('edition-hero')?.getAttribute('data-lead-game') ?? null,
      heroLabels: [...document.querySelectorAll('#edition-hero .ed-hero__asof')].map(n => n.textContent) })).catch(() => ({ reader: [], lead: null, heroLabels: [] }))
    const edWin = { nowLo: ed.nowLo, nowHi: Date.now() }
    const wEd = world(ed.payloads)
    rows.push(...read.reader.map(r => judgeRow('edition-reader', day, r.game, r.text, r.labels, wEd, edWin)))
    if (read.lead) {
      const rr = read.reader.find(r => r.game === read.lead)
      rows.push({ surface: 'edition-lead', day, game: read.lead, ...judgeLead({ heroLabels: read.heroLabels, readerLabels: rr ? rr.labels : null }), got: read.heroLabels })
    }
    pageErrors.push(...ed.errors); await ed.page.close()

    // 3. the Dossier overview of ONE labelled game and ONE control (a game with a brief and no label), by the flip card's own reading
    const labelled = flipRows.find(r => r.cls === 'LABEL-OK')
    const control = flipRows.find(r => r.cls === 'PLAIN-OK')
    for (const [role, pick] of [['labelled', labelled], ['control', control]]) {
      if (!pick) continue
      const d = await open(`/?date=${day}&game=${encodeURIComponent(pick.game)}`, '[data-testid="dossier-brief"]')
      const drawerOpen = await d.page.$('#inspector-drawer:not([hidden])').then(x => x !== null).catch(() => false)
      const r = await d.page.evaluate(() => ({ text: document.querySelector('[data-testid="dossier-brief"] .dossier__brief-text')?.textContent ?? null, labels: [...document.querySelectorAll('[data-testid="dossier-brief"] .dossier__asof')].map(n => n.textContent) })).catch(() => ({ text: null, labels: [] }))
      const dWin = { nowLo: d.nowLo, nowHi: Date.now() }
      const row = r.text === null || !drawerOpen
        ? { surface: 'dossier', day, game: pick.game, cls: 'UNMATCHED', want: undefined, got: [], note: drawerOpen ? 'the Dossier drew no brief block' : 'the drawer did not open' }
        : judgeRow('dossier', day, pick.game, r.text, r.labels, world(d.payloads), dWin)
      rows.push({ ...row, role })
      pageErrors.push(...d.errors); await d.page.close()
    }
  }
  await browser.close()

  out.siteVersion = (await fetch(`${SITE}/version.txt`).then(r => r.text()).catch(e => String(e))).trim()
  out.payloads = payloadCounts
  out.tally = tally(rows)
  out.pageErrors = pageErrors
  out.rows = rows
  out.verdict = verdictOf({ rows, pageErrors: pageErrors.length })
  const n = (s, c) => rows.filter(r => r.surface === s && (c === undefined || r.cls === c)).length
  out.coverage = `read ${days.join(' and ')} (ET): ${n('flip')} flip card(s) with a brief (${n('flip', 'LABEL-OK')} labelled right, ${n('flip', 'PLAIN-OK')} plain right, ${n('flip', 'BORDERLINE')} borderline), ${n('edition-reader')} Edition reader row(s) (${n('edition-reader', 'LABEL-OK')} labelled right), ${n('edition-lead')} lead story, ${n('dossier')} Dossier overview(s) (at most one labelled game and one control per day; ${n('dossier', 'LABEL-OK')} labelled right). Each row judged against the page's OWN relay response, the brief found by its text. NOT checked: which brief the page chose for a game, any other day, another browser, a phone viewport, the Dossier of every game.`
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/tonight-brief-asof-probe-latest.json', JSON.stringify(out, null, 1) + '\n')
  console.log(JSON.stringify({ verdict: out.verdict, siteVersion: out.siteVersion, coverage: out.coverage, payloads: out.payloads, tally: out.tally, pageErrors: out.pageErrors, labelled: rows.filter(r => r.cls === 'LABEL-OK').slice(0, 6).map(r => ({ surface: r.surface, day: r.day, game: r.game, got: r.got, updatedAt: r.updatedAt })), wrong: rows.filter(r => WRONG.includes(r.cls)).slice(0, 12) }, null, 1))
  process.exit(out.verdict === 'PASS' ? 0 : 1)
}

if (process.argv[1] === fileURLToPath(import.meta.url)) { if (process.argv.includes('--self-test')) selfTest(); else await probe() }
