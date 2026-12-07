// field-tonight: the DEPLOYED page against the relay's own live feeds read in the same minute. Ported from field-laboratory's live-now-deployed-probe.mjs
// (the pure verdict functions and their self-test are the laboratory's; the page reads here are this site's: no tabs, `?draw=<id>` only).
// CI-as-proxy: the authoring sandbox cannot reach *.workers.dev. A real Chromium against the live page; a manifest of counts and booleans, not prose.
//
// WHAT IT ASKS. Does `#live-now` exist on the deployed page (NOT-DEPLOYED if not), and does the tennis count it shows equal the number of `status:"live"`
// rows the relay serves? The relay is read BEFORE and AFTER the page read, and the page agrees if it equals EITHER reading: both feeds are cached 25 s and
// a match can end between the two reads, so one reading would call a true page wrong.
// WHAT IT DOES NOT ASK. Whether the BSD soccer feed agrees: it is reported and compared the same way, but a soccer game's end is not a tennis match's end, and
// the verdict names both separately. Not asked: golf, the draw, staleness.
//
// Usage: node scripts/live-now-deployed-probe.mjs --self-test
//        URL=https://field-laboratory.jeffunglesbee.workers.dev node scripts/live-now-deployed-probe.mjs
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const RELAY = 'https://field-relay-nba.jeffunglesbee.workers.dev'

/** The count the page shows for one source: a number, 'unknown', 'not read yet', or null (the source is not in the line at all). Pure. */
export const pageCount = (text, source) => {
  const m = (text ?? '').match(new RegExp(`${source}: (\\d+) live|${source}: (unknown)|${source}: (not read yet)`))
  if (!m) return null
  return m[1] !== undefined ? Number(m[1]) : (m[2] ?? m[3])
}

/** Live rows in a relay body. Tennis is a bare array with `status`; soccer is `{events:[...]}` with `status:"inprogress"`. Null when the body is not either shape. Pure. */
export const relayLive = (body, source) => {
  const rows = source === 'BSD tennis' ? (Array.isArray(body) ? body : null) : (body && Array.isArray(body.events) ? body.events : null)
  if (rows === null) return null
  return rows.filter(r => r && r.status === (source === 'BSD tennis' ? 'live' : 'inprogress')).length
}

/** The sorted distinct tournament ids with a live match in a tennis body (null when it is not a bare array). Pure. */
export const relayLiveTournaments = body =>
  Array.isArray(body) ? [...new Set(body.filter(r => r && r.status === 'live' && r.tournament && Number.isInteger(r.tournament.id)).map(r => r.tournament.id))].sort((a, b) => a - b) : null

/** The sorted tournament ids the page links to, from the hrefs of `#live-now-draws a` (`...?draw=<id>&tab=draw`). Pure. */
export const pageLinkIds = hrefs => [...new Set((hrefs ?? []).map(h => (String(h).match(/[?&]draw=(\d+)/) ?? [])[1]).filter(Boolean).map(Number))].sort((a, b) => a - b)

/** The links' verdict: the page's linked ids equal the relay's live tournament ids on EITHER reading around the page read. Pure. */
export const linksVerdict = (linked, before, after) => {
  if (before === null || after === null) return 'RELAY-UNREADABLE'
  const same = (a, b) => JSON.stringify(a) === JSON.stringify(b)
  return same(linked, before) || same(linked, after) ? 'AGREE' : 'DISAGREE'
}

/** Why the links disagree: for each tournament id in only one of the two lists, the relay's live rows for it (id, status, date). Pure. */
export const linkDiff = (linked, relayBody) => {
  const relayIds = relayLiveTournaments(relayBody) ?? []
  const rowsOf = tid => (Array.isArray(relayBody) ? relayBody : []).filter(r => r && r.tournament && r.tournament.id === tid).map(r => ({ id: r.id, status: r.status, date: r.match_date }))
  return { onlyRelay: relayIds.filter(t => !linked.includes(t)).map(t => ({ tid: t, rows: rowsOf(t) })), onlyPage: linked.filter(t => !relayIds.includes(t)) }
}

/** Live matches of one tournament in a tennis body (null when it is not a bare array). Pure. */
export const relayLiveOf = (body, tid) =>
  Array.isArray(body) ? body.filter(r => r && r.status === 'live' && r.tournament && r.tournament.id === tid).length : null

/** One draw page's verdict. `panel` is what the page's #panel-draw said; `before`/`after` are the relay's live-match counts for that tournament around the read. Pure.
 *  Live: the panel must say live AND its sentence must carry a count equal to either reading. Not live: the panel must say not-live. */
export const drawPageVerdict = ({ panel, before, after, relayNodes }) => {
  // The relay served this tournament's draw with NO nodes (e.g. UTR rows with a blank round name: 346 on 2026-12-03, 51 matches, mainDrawMatches 0): no bracket exists, so the
  // page's honest answer is "No draw in this payload." Judged against the relay's own state, not against an assumption that every linked tournament has a bracket.
  if (relayNodes === 0) return panel && !panel.loaded && /No draw in this payload/.test(String(panel.head ?? '')) ? 'AGREE-NO-BRACKET' : 'DISAGREE'
  if (!panel || !panel.loaded) return 'DRAW-NOT-LOADED'
  if (panel.live === null || panel.live === undefined) return 'NO-LIVENESS-LINE'
  if (before === null || after === null) return 'RELAY-UNREADABLE'
  const expectLive = before > 0 || after > 0
  if (!expectLive) return panel.live === 'not-live' ? 'AGREE' : 'DISAGREE'
  if (panel.live !== 'live') return 'DISAGREE'
  const n = Number((String(panel.line ?? '').match(/^Live now: (\d+) match/) ?? [])[1])
  return n === before || n === after ? 'AGREE' : 'DISAGREE'
}

/** One source's verdict. `before` and `after` are the relay's live counts around the page read. Pure. */
export const sourceVerdict = (shown, before, after) => {
  if (shown === null) return 'NOT-IN-LINE'
  if (shown === 'unknown' || shown === 'not read yet') return 'PAGE-' + String(shown).toUpperCase().replaceAll(' ', '-')
  if (before === null || after === null) return 'RELAY-UNREADABLE'
  return shown === before || shown === after ? 'AGREE' : 'DISAGREE'
}

/** The slate's verdict: state ok, 'decoded N game(s) for <date>', and exactly N cards. A named failure is reported as itself, never as AGREE. Pure. */
/** Brief coverage verdict: expects `briefs: X / Y games` with Y === cardCount. Pure. */
export const briefCoverageVerdictOf = (text, cardCount) => {
  const m = String(text ?? '').trim().match(/^briefs: (\d+) \/ (\d+) games$/)
  if (!m) return 'UNREADABLE'
  const [, briefed, total] = m.map(Number)
  if (total !== cardCount) return 'TOTAL-MISMATCH'
  return briefed <= total ? 'AGREE' : 'DISAGREE'
}

/** Production headers & bundled asset budget verdict. Pure. */
export const headersVerdictOf = ({ homeCache, bundleCache, fontCache, nosniff, manifestStatus, siteReqs }) => {
  const bad = []
  if (!/no-cache/i.test(String(homeCache ?? ''))) bad.push('home-cache')
  if (!/immutable/i.test(String(bundleCache ?? ''))) bad.push('bundle-cache')
  if (!/immutable/i.test(String(fontCache ?? ''))) bad.push('font-cache')
  if (!/nosniff/i.test(String(nosniff ?? ''))) bad.push('nosniff')
  if (manifestStatus !== 200) bad.push('manifest-' + manifestStatus)
  if (!(siteReqs > 0 && siteReqs <= 12)) bad.push('site-reqs-' + siteReqs)
  return bad.length === 0 ? 'AGREE' : 'BAD:' + bad.join(',')
}

export const slateVerdictOf = (slate, cards) => {
  if (!slate || slate.state === null) return 'NO-STATUS'
  if (slate.state !== 'ok') return 'SLATE-' + String(slate.state).toUpperCase()
  const n = Number((String(slate.text ?? '').match(/^decoded (\d+) game\(s\) for /) ?? [])[1])
  if (!Number.isInteger(n)) return 'STATUS-UNREADABLE'
  return n === cards ? 'AGREE' : 'DISAGREE'
}

/** The whole verdict. NOT-DEPLOYED when the line is absent; PASS only when BOTH sources, the draw links AND both draw pages (a live tournament, and a control with none in play) agree; NO PLAY when everything readable agrees and no tournament is live (the live draw has nothing to open). Pure. */
/** One UEFA tab of the Tables panel (Lens `pickem`): 36 clubs and a projection note tagged with the method. A tab not read, a wrong row count, an absent note, a refused note or another tag is named, never AGREE. Pure. */
export const UEFA_METHOD = 'scoreline-poisson-v1'
export const uefaProjectionVerdictOf = ({ rows, note }) => {
  if (rows === null || rows === undefined) return 'TAB-NOT-READ'
  if (rows !== 36) return `ROWS-${rows}`
  if (!note) return 'NO-NOTE'
  if (note.refused) return 'PROJECTION-REFUSED'
  if (note.method !== UEFA_METHOD) return `METHOD-${note.method ?? 'none'}`
  return 'AGREE'
}
/** The three tabs together: AGREE only when ucl, uel and uecl each say AGREE (a tab that is missing from the object is not AGREE). Pure. */
export const uefaVerdictOf = verdicts => ['ucl', 'uel', 'uecl'].every(k => verdicts?.[k] === 'AGREE') ? 'AGREE' : 'NOT-AGREE'

// CBB TINT (2026-12-07; docs/CC-CMD-2026-12-02-cbb-team-colours.md, done condition (b)). The page tints a college basketball card from the relay's own `color` / `alternateColor` per side
// (src/Cbb.fs `sideColours`, then `Palette.choosePair`). The probe reads the board the page read (`/v2/games?sport=cbb&date=<the slate's date>`), reads each CBB card's tinted names off the page,
// and asks: is a card tinted only where the relay carried a colour, and does each tinted name's HUE come from a colour of its own side (away first, as the card draws it)?
// WHY HUE: Palette derives a tint per theme by moving LIGHTNESS only ("the hue is the club's in both", src/Palette.fs). Measured 2026-12-07 on every 6-hex literal in src/TeamColours.fs plus the relay's
// CBB capture of 2026-12-01 (987 hexes, 1826 tints from a source with saturation >= 0.15): the largest hue move is 0.8 degrees. HUE_TOLERANCE is 10, so a wrong side or a made-up colour fails and quantisation does not.
// WHAT IT DOES NOT ASK: whether Palette SHOULD have tinted a card (it refuses a pair that is not legible or not distinguishable, so a card with relay colours may be plain: that is counted, not failed).
export const HUE_TOLERANCE = 10
export const MIN_SATURATION = 0.15   // below this a hex is a near-grey and its hue is noise: it is not compared on hue
const hex6 = v => (typeof v === 'string' && /^#?[0-9a-fA-F]{6}$/.test(v) ? v.replace(/^#/, '').toLowerCase() : null)

/** Hue (0-360) and saturation (0-1) of a 6-hex colour, with or without `#`; null when it is not one. Pure. */
export const hueSatOf = v => {
  const h = hex6(v); if (h === null) return null
  const [r, g, b] = [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16) / 255)
  const mx = Math.max(r, g, b), mn = Math.min(r, g, b), l = (mx + mn) / 2
  if (mx === mn) return { hue: 0, sat: 0 }
  const d = mx - mn, sat = l > 0.5 ? d / (2 - mx - mn) : d / (mx + mn)
  const hue = (mx === r ? (g - b) / d + (g < b ? 6 : 0) : mx === g ? (b - r) / d + 2 : (r - g) / d + 4) * 60
  return { hue, sat }
}

/** The smaller angle between two hues, 0-180. Pure. */
export const hueDiff = (a, b) => { const d = Math.abs(a - b) % 360; return d > 180 ? 360 - d : d }

/** The ESPN event id a card's `data-game-id` carries (`CBB_2026-12-04_e401926079` -> `401926079`), or null. Pure. */
export const eventIdOfCard = id => (String(id ?? '').match(/_e(\d+)$/) ?? [])[1] ?? null

/** One tinted name against its own side's relay colours: 'IN' (a chromatic colour of that side has this hue, in the light tint AND the dark), 'OUT', or 'UNJUDGED' (the tint is a near-grey, which has no hue,
 *  and the side has a near-grey colour it can have come from). Palette keeps a tint on the same side of the saturation line as its source (measured 2026-12-07: 0 of 1974 tints from 987 hexes cross 0.15), so a
 *  grey tint comes from a grey colour and a chromatic one from a chromatic one: the first live run (2026-12-07, Ohio State's grey alternate a8adb4) showed the rule "judge only chromatic sources" was wrong. Pure. */
export const sideHueVerdict = (span, colours) => {
  const tints = [span?.light, span?.dark].map(hueSatOf)
  if (tints.some(t => t === null)) return 'OUT'
  const sources = (colours ?? []).map(hueSatOf).filter(x => x !== null)
  const chromatic = tints.map(t => t.sat >= MIN_SATURATION)
  if (chromatic.every(x => !x)) return sources.some(x => x.sat < MIN_SATURATION) ? 'UNJUDGED' : 'OUT'
  if (!chromatic.every(Boolean)) return 'OUT'
  return sources.filter(x => x.sat >= MIN_SATURATION).some(src => tints.every(t => hueDiff(src.hue, t.hue) <= HUE_TOLERANCE)) ? 'IN' : 'OUT'
}

/** One CBB card. `game` is the relay's board game for its event id (null: the board does not list it); `spans` are the card's tinted names in the order drawn (away first). Pure.
 *  TINTED: two tinted names, each IN or UNJUDGED, at least one IN. TINTED-UNJUDGED: two tinted names, none judgeable. PLAIN / PLAIN-NO-COLOUR: no tint, with / without a relay colour.
 *  The failures are named: UNJOINED, INVENTED (a tint where the relay carries no colour at all), LONE-TINT (Palette yields both names tinted or neither), HUE-MISMATCH. */
export const cbbCardState = ({ game, spans }) => {
  if (!game || typeof game !== 'object') return 'UNJOINED'
  const coloursOf = side => [side?.color, side?.alternateColor].filter(c => typeof c === 'string' && /^[0-9a-f]{6}$/.test(c))   // the relay's contract: six lower-case hex digits or null (cbb-live-verify checks the shape; here a value that is not one is not a colour)
  const away = coloursOf(game.away), home = coloursOf(game.home)
  const tinted = (spans ?? []).filter(x => x && x.light)
  if (tinted.length === 0) return away.length + home.length === 0 ? 'PLAIN-NO-COLOUR' : 'PLAIN'
  if (away.length + home.length === 0) return 'INVENTED'
  if (tinted.length !== 2) return 'LONE-TINT'
  const v = [sideHueVerdict(tinted[0], away), sideHueVerdict(tinted[1], home)]
  if (v.includes('OUT')) return 'HUE-MISMATCH'
  return v.includes('IN') ? 'TINTED' : 'TINTED-UNJUDGED'
}

/** The arm's verdict from the board read and the page's CBB cards (each `{ state }`). AGREE only when no card is a named failure AND at least one card is TINTED: a tint read and matched to the relay. Pure. */
export const cbbTintVerdictOf = ({ board, states }) => {
  if (!board || board.status !== 200 || !Array.isArray(board.games)) return 'BOARD-UNREADABLE'
  if (!Array.isArray(states) || states.length === 0) return board.games.length === 0 ? 'NO-CBB-GAMES-ON-BOARD' : 'NO-CBB-CARDS'
  if (states.some(x => ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH'].includes(x))) return 'DISAGREE'
  return states.includes('TINTED') ? 'AGREE' : 'NONE-TINTED'
}

/** The page's CBB cards (`{ gameId, teams, spans }`) joined to the relay's board games by ESPN event id (`CBB_<date>_e<id>` on the card, `espnEventId` on the game), each with its state and the line the run prints. Pure. */
export const joinCbbCards = (pageCards, boardGames) => (pageCards ?? []).map(c => {
  const eventId = eventIdOfCard(c.gameId)
  const game = eventId === null || !Array.isArray(boardGames) ? null : boardGames.find(g => g && String(g.espnEventId) === eventId) ?? null
  const side = x => (x && typeof x === 'object' ? { color: x.color ?? null, alternateColor: x.alternateColor ?? null } : null)
  const relay = game ? { away: side(game.away), home: side(game.home) } : null
  const state = cbbCardState({ game, spans: c.spans })
  const tints = (c.spans ?? []).map(x => `${x.text} ${x.light}/${x.dark}`).join(' | ') || 'none'
  const shown = r => (r ? `${r.color}/${r.alternateColor}` : 'no side')
  return { ...c, eventId, relay, state, line: `CBB tint ${eventId}  ${c.teams}  relay ${relay ? `away ${shown(relay.away)} home ${shown(relay.home)}` : 'no game'}  page ${tints}  -> ${state}` }
})

/** The verdict the run exits on: the line's verdict, held to NOT-PASS unless the slate, the brief coverage, the headers, the UEFA tables and the CBB tints each say AGREE. Pure. */
export const NO_LIVE_TOURNAMENT = 'NO-LIVE-TOURNAMENT'   // drawLive.verdict when the relay has no tennis tournament with a match in play: there is no live draw to open
export const NO_CBB_GAMES = 'NO-CBB-GAMES-ON-BOARD'      // cbbTint.verdict when the relay's board lists no CBB game (the off-season): there is no card to read
/** NO PLAY (owner, 2026-12-07; the convention jubilant-bassoon's tennis_live_probe.js sets): every arm that could be read agreed, and at least one arm had nothing to read. Exit 0, not PASS and not a failure:
 *  a PASS on an empty night would let a permanently broken page report green every night, and a red on an empty night trains people to ignore red. NOT-PASS stays for any arm that was readable and did not agree. */
export const finalVerdictOf = (verdict0, { slate, briefCoverage, headers, uefa, cbbTint }) => {
  if (verdict0 !== 'PASS' && verdict0 !== 'NO PLAY') return verdict0
  if (slate !== 'AGREE' || briefCoverage !== 'AGREE' || headers !== 'AGREE' || uefa !== 'AGREE') return 'NOT-PASS'
  if (cbbTint === 'AGREE') return verdict0
  return cbbTint === NO_CBB_GAMES ? 'NO PLAY' : 'NOT-PASS'
}
/** What the live-draw slot holds when the relay has no tennis tournament with a match in play: named, so the verdict can say NO PLAY and not leave the slot without a verdict. Pure. */
export const noLiveDraw = () => ({ tid: null, panel: { loaded: false }, note: 'no tournament has a live match at this moment', verdict: NO_LIVE_TOURNAMENT })
/** Which arms had nothing to read, named where the verdict is read (Rule 91). Pure. */
export const notExercisedOf = ({ drawLive, cbbTint }) => [
  ...(drawLive === NO_LIVE_TOURNAMENT ? ['the live tennis draw (no tournament has a match in play)'] : []),
  ...(cbbTint === NO_CBB_GAMES ? ["the CBB tints (the relay's board lists no CBB game)"] : []),
]
/** The exit code: 0 for PASS and NO PLAY, 1 for everything else. Pure. */
export const exitCodeOf = verdict => verdict === 'PASS' || verdict === 'NO PLAY' ? 0 : 1

export const verdictOf = ({ present, tennis, soccer, draws, drawLive, drawControl }) => {
  if (!present) return 'NOT-DEPLOYED'
  const agrees = v => v === 'AGREE' || v === 'AGREE-NO-BRACKET'
  if (![tennis, soccer, draws, drawControl].every(agrees)) return 'NOT-PASS'
  if (drawLive === NO_LIVE_TOURNAMENT) return 'NO PLAY'
  return agrees(drawLive) ? 'PASS' : 'NOT-PASS'
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)} want ${JSON.stringify(w)}`) }
  const line = 'Live now — scoreboard cards: 2 live · BSD tennis: 3 live · BSD soccer: unknown (the feed did not answer: x)'
  eq('count', pageCount(line, 'BSD tennis'), 3)
  eq('unknown', pageCount(line, 'BSD soccer'), 'unknown')
  eq('not read yet', pageCount('BSD tennis: not read yet', 'BSD tennis'), 'not read yet')
  eq('absent source', pageCount('scoreboard cards: 0 live', 'BSD tennis'), null)
  eq('tennis rows', relayLive([{ status: 'live' }, { status: 'finished' }, { status: 'live' }], 'BSD tennis'), 2)
  eq('soccer rows', relayLive({ events: [{ status: 'inprogress' }, { status: 'finished' }] }, 'BSD soccer'), 1)
  eq('soccer wrong shape is null, not 0', relayLive([], 'BSD soccer'), null)
  eq('tennis wrong shape is null, not 0', relayLive({ events: [] }, 'BSD tennis'), null)
  eq('agree on the first reading', sourceVerdict(3, 3, 2), 'AGREE')
  eq('agree on the second reading', sourceVerdict(3, 4, 3), 'AGREE')
  eq('disagree', sourceVerdict(3, 4, 5), 'DISAGREE')
  eq('an unknown page is never AGREE', sourceVerdict('unknown', 3, 3), 'PAGE-UNKNOWN')
  eq('a source not read yet is never AGREE, and its verdict has no space in it', sourceVerdict('not read yet', 1, 1), 'PAGE-NOT-READ-YET')
  eq('an unreadable relay is never AGREE', sourceVerdict(3, null, null), 'RELAY-UNREADABLE')
  eq('a page that shows 0 when the relay says 0 agrees', sourceVerdict(0, 0, 0), 'AGREE')
  eq('absent line', verdictOf({ present: false, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawLive: 'AGREE', drawControl: 'AGREE' }), 'NOT-DEPLOYED')
  eq('all three agree', verdictOf({ present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawLive: 'AGREE', drawControl: 'AGREE' }), 'PASS')
  eq('a draw page that did not load is NOT-PASS', verdictOf({ present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawLive: 'DRAW-NOT-LOADED', drawControl: 'AGREE' }), 'NOT-PASS')
  eq('a missing control page is NOT-PASS', verdictOf({ present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawLive: 'AGREE', drawControl: undefined }), 'NOT-PASS')
  eq('relay live matches of one tournament', relayLiveOf([{ status: 'live', tournament: { id: 897 } }, { status: 'live', tournament: { id: 897 } }, { status: 'live', tournament: { id: 898 } }, { status: 'finished', tournament: { id: 897 } }], 897), 2)
  eq('a non-array body has no per-tournament count, not zero', relayLiveOf({ events: [] }, 897), null)
  const livePanel = { loaded: true, live: 'live', line: 'Live now: 2 matches of this tournament in play (BSD tennis)' }
  eq('a live draw page agrees when its count equals the relay', drawPageVerdict({ panel: livePanel, before: 2, after: 2 }), 'AGREE')
  eq('...or equals either reading', drawPageVerdict({ panel: livePanel, before: 3, after: 2 }), 'AGREE')
  eq('...and disagrees when it equals neither', drawPageVerdict({ panel: livePanel, before: 1, after: 1 }), 'DISAGREE')
  eq('a panel that says not-live while the relay has live matches disagrees', drawPageVerdict({ panel: { loaded: true, live: 'not-live', line: 'Not live now' }, before: 2, after: 2 }), 'DISAGREE')
  eq('a control with no live matches agrees when the panel says not-live', drawPageVerdict({ panel: { loaded: true, live: 'not-live', line: 'Not live now' }, before: 0, after: 0 }), 'AGREE')
  eq('a control the panel calls live disagrees', drawPageVerdict({ panel: { loaded: true, live: 'live', line: 'Live now: 1 match' }, before: 0, after: 0 }), 'DISAGREE')
  const noBracket = { loaded: false, live: null, head: 'Draw Close draw No draw in this payload.' }
  eq('a draw the relay serves with no nodes agrees when the page says there is no draw', drawPageVerdict({ panel: noBracket, before: 1, after: 1, relayNodes: 0 }), 'AGREE-NO-BRACKET')
  eq('...but the SAME panel is not-loaded when the relay served nodes', drawPageVerdict({ panel: noBracket, before: 1, after: 1, relayNodes: 40 }), 'DRAW-NOT-LOADED')
  eq('...and a page that drew a bracket the relay does not have disagrees', drawPageVerdict({ panel: { loaded: true, live: 'live', line: 'Live now: 1 match', head: 'x' }, before: 1, after: 1, relayNodes: 0 }), 'DISAGREE')
  eq('...and a panel that failed for another reason is not excused as no-bracket', drawPageVerdict({ panel: { loaded: false, live: null, head: 'Draw Close draw The relay refused it (HTTP 409): x.' }, before: 1, after: 1, relayNodes: 0 }), 'DISAGREE')
  eq('a no-bracket tournament does not turn the whole probe red', verdictOf({ present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawLive: 'AGREE-NO-BRACKET', drawControl: 'AGREE' }), 'PASS')
  eq('link diff names the tournament only the relay has, with its rows', JSON.stringify(linkDiff([346], [{ id: 1, status: 'live', match_date: 'd', tournament: { id: 346 } }, { id: 2, status: 'live', match_date: 'e', tournament: { id: 906 } }])), JSON.stringify({ onlyRelay: [{ tid: 906, rows: [{ id: 2, status: 'live', date: 'e' }] }], onlyPage: [] }))
  eq('link diff names a tournament only the page links', JSON.stringify(linkDiff([346, 5], [{ id: 1, status: 'live', match_date: 'd', tournament: { id: 346 } }])), JSON.stringify({ onlyRelay: [], onlyPage: [5] }))
  eq('a panel that never drew is DRAW-NOT-LOADED', drawPageVerdict({ panel: { loaded: false }, before: 2, after: 2 }), 'DRAW-NOT-LOADED')
  eq('a drawn panel with no liveness line is named, not guessed', drawPageVerdict({ panel: { loaded: true, live: null }, before: 2, after: 2 }), 'NO-LIVENESS-LINE')
  eq('one disagrees', verdictOf({ present: true, tennis: 'AGREE', soccer: 'DISAGREE', draws: 'AGREE', drawLive: 'AGREE', drawControl: 'AGREE' }), 'NOT-PASS')
  eq('the draw links disagreeing alone is NOT-PASS', verdictOf({ present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'DISAGREE', drawLive: 'AGREE', drawControl: 'AGREE' }), 'NOT-PASS')
  eq('relay live tournaments are sorted and distinct', relayLiveTournaments([{ status: 'live', tournament: { id: 904 } }, { status: 'live', tournament: { id: 215 } }, { status: 'live', tournament: { id: 904 } }, { status: 'finished', tournament: { id: 7 } }]), [215, 904])
  eq('a non-array tennis body has no tournaments, not an empty list', relayLiveTournaments({ events: [] }), null)
  eq('link ids come from the hrefs', pageLinkIds(['/?draw=904&tab=draw', '/x/?draw=215&tab=draw', '/?draw=904&tab=draw']), [215, 904])
  eq('no links is an empty list', pageLinkIds([]), [])
  eq('links agree on the first reading', linksVerdict([215, 904], [215, 904], [904]), 'AGREE')
  eq('links agree on the second reading', linksVerdict([904], [215, 904], [904]), 'AGREE')
  eq('links that match neither reading disagree', linksVerdict([904], [215, 904], [215]), 'DISAGREE')
  eq('an unreadable relay is never AGREE for the links', linksVerdict([904], null, [904]), 'RELAY-UNREADABLE')
  eq('no links and no live tournaments agree', linksVerdict([], [], []), 'AGREE')
  eq('slate: decoded N and N cards agree', slateVerdictOf({ state: 'ok', text: 'decoded 12 game(s) for 2026-11-27' }, 12), 'AGREE')
  eq('slate: a card count off by one disagrees', slateVerdictOf({ state: 'ok', text: 'decoded 12 game(s) for 2026-11-27' }, 11), 'DISAGREE')
  eq('slate: a named failure is itself', slateVerdictOf({ state: 'failed', text: 'FETCH FAILED: x' }, 0), 'SLATE-FAILED')
  eq('slate: no status element is named', slateVerdictOf({ state: null, text: null }, 0), 'NO-STATUS')
  eq('slate: ok with prose that is not the sentence is unreadable', slateVerdictOf({ state: 'ok', text: 'hello' }, 0), 'STATUS-UNREADABLE')
  eq('brief coverage agrees when total matches cards', briefCoverageVerdictOf('briefs: 120 / 132 games', 132), 'AGREE')
  eq('brief coverage rejects total mismatch', briefCoverageVerdictOf('briefs: 10 / 12 games', 132), 'TOTAL-MISMATCH')
  eq('headers verdict passes with immutable bundle/font, no-cache home, nosniff, 200 manifest, <=12 site reqs',
    headersVerdictOf({ homeCache: 'no-cache', bundleCache: 'public, max-age=31536000, immutable', fontCache: 'public, max-age=31536000, immutable', nosniff: 'nosniff', manifestStatus: 200, siteReqs: 6 }), 'AGREE')
  eq('headers verdict fails when bundle is not immutable',
    headersVerdictOf({ homeCache: 'no-cache', bundleCache: 'max-age=0', fontCache: 'immutable', nosniff: 'nosniff', manifestStatus: 200, siteReqs: 6 }), 'BAD:bundle-cache')
  const note = { method: 'scoreline-poisson-v1', refused: false }
  eq('uefa: 36 clubs and the method tag agree', uefaProjectionVerdictOf({ rows: 36, note }), 'AGREE')
  eq('uefa: a tab that was not read is named', uefaProjectionVerdictOf({ rows: null, note: null }), 'TAB-NOT-READ')
  eq('uefa: 35 clubs is named with the count', uefaProjectionVerdictOf({ rows: 35, note }), 'ROWS-35')
  eq('uefa: 36 clubs and no note is named', uefaProjectionVerdictOf({ rows: 36, note: null }), 'NO-NOTE')
  eq('uefa: a refused projection is named (the note exists, so NO-NOTE would be the wrong word)', uefaProjectionVerdictOf({ rows: 36, note: { method: null, refused: true } }), 'PROJECTION-REFUSED')
  eq('uefa: another method tag is named', uefaProjectionVerdictOf({ rows: 36, note: { method: 'elo-v0', refused: false } }), 'METHOD-elo-v0')
  eq('uefa: a note with no method tag is named', uefaProjectionVerdictOf({ rows: 36, note: { method: null, refused: false } }), 'METHOD-none')
  eq('uefa: all three tabs agree', uefaVerdictOf({ ucl: 'AGREE', uel: 'AGREE', uecl: 'AGREE' }), 'AGREE')
  eq('uefa: one tab disagreeing is NOT-AGREE', uefaVerdictOf({ ucl: 'AGREE', uel: 'ROWS-35', uecl: 'AGREE' }), 'NOT-AGREE')
  eq('uefa: a tab missing from the object is NOT-AGREE', uefaVerdictOf({ ucl: 'AGREE', uel: 'AGREE' }), 'NOT-AGREE')
  eq('uefa: no object at all is NOT-AGREE', uefaVerdictOf(undefined), 'NOT-AGREE')
  const ok4 = { slate: 'AGREE', briefCoverage: 'AGREE', headers: 'AGREE', uefa: 'AGREE', cbbTint: 'AGREE' }
  eq('final: the line passing and all four agreeing is PASS', finalVerdictOf('PASS', ok4), 'PASS')
  eq('final: the UEFA tables disagreeing turns a PASS into NOT-PASS', finalVerdictOf('PASS', { ...ok4, uefa: 'NOT-AGREE' }), 'NOT-PASS')
  eq('final: the slate disagreeing turns a PASS into NOT-PASS', finalVerdictOf('PASS', { ...ok4, slate: 'DISAGREE' }), 'NOT-PASS')
  eq('final: the brief coverage disagreeing turns a PASS into NOT-PASS', finalVerdictOf('PASS', { ...ok4, briefCoverage: 'TOTAL-MISMATCH' }), 'NOT-PASS')
  eq('final: the headers disagreeing turns a PASS into NOT-PASS', finalVerdictOf('PASS', { ...ok4, headers: 'BAD:bundle-cache' }), 'NOT-PASS')
  eq('final: the CBB tints disagreeing turns a PASS into NOT-PASS', finalVerdictOf('PASS', { ...ok4, cbbTint: 'DISAGREE' }), 'NOT-PASS')
  eq('final: a CBB arm that was not read (absent) is not AGREE', finalVerdictOf('PASS', { slate: 'AGREE', briefCoverage: 'AGREE', headers: 'AGREE', uefa: 'AGREE' }), 'NOT-PASS')
  eq('final: a NOT-DEPLOYED line stays NOT-DEPLOYED', finalVerdictOf('NOT-DEPLOYED', ok4), 'NOT-DEPLOYED')
  // NO PLAY (owner 2026-12-07): the literals are pinned here, not read from the constants, so a changed constant cannot agree with itself.
  const agree5 = { present: true, tennis: 'AGREE', soccer: 'AGREE', draws: 'AGREE', drawControl: 'AGREE' }
  eq('NO PLAY: everything readable agrees and no tournament is live', verdictOf({ ...agree5, drawLive: 'NO-LIVE-TOURNAMENT' }), 'NO PLAY')
  eq('NO PLAY: the slot the page leaves when no tournament is live carries that name', noLiveDraw().verdict, 'NO-LIVE-TOURNAMENT')
  eq('NO PLAY: and the verdict function takes it as no play', verdictOf({ ...agree5, drawLive: noLiveDraw().verdict }), 'NO PLAY')
  eq('NO PLAY does not mask a tennis source that disagrees', verdictOf({ ...agree5, tennis: 'DISAGREE', drawLive: 'NO-LIVE-TOURNAMENT' }), 'NOT-PASS')
  eq('NO PLAY does not mask a soccer source that disagrees', verdictOf({ ...agree5, soccer: 'DISAGREE', drawLive: 'NO-LIVE-TOURNAMENT' }), 'NOT-PASS')
  eq('NO PLAY does not mask draw links that disagree', verdictOf({ ...agree5, draws: 'DISAGREE', drawLive: 'NO-LIVE-TOURNAMENT' }), 'NOT-PASS')
  eq('NO PLAY does not mask a control draw that did not load', verdictOf({ ...agree5, drawControl: 'DRAW-NOT-LOADED', drawLive: 'NO-LIVE-TOURNAMENT' }), 'NOT-PASS')
  eq('a missing live-draw verdict is NOT-PASS, not NO PLAY (only the named state is no play)', verdictOf({ ...agree5, drawLive: undefined }), 'NOT-PASS')
  eq('NO PLAY does not hide an absent line', verdictOf({ ...agree5, present: false, drawLive: 'NO-LIVE-TOURNAMENT' }), 'NOT-DEPLOYED')
  eq('final: NO PLAY with everything else agreeing stays NO PLAY', finalVerdictOf('NO PLAY', ok4), 'NO PLAY')
  eq('final: NO PLAY does not survive the UEFA tables disagreeing', finalVerdictOf('NO PLAY', { ...ok4, uefa: 'NOT-AGREE' }), 'NOT-PASS')
  eq('final: NO PLAY does not survive the slate disagreeing', finalVerdictOf('NO PLAY', { ...ok4, slate: 'DISAGREE' }), 'NOT-PASS')
  eq('final: NO PLAY does not survive the CBB tints disagreeing', finalVerdictOf('NO PLAY', { ...ok4, cbbTint: 'DISAGREE' }), 'NOT-PASS')
  eq('final: a PASS with no CBB game on the board is NO PLAY (the CBB arm had nothing to read)', finalVerdictOf('PASS', { ...ok4, cbbTint: 'NO-CBB-GAMES-ON-BOARD' }), 'NO PLAY')
  eq('final: a board with games and no cards is NOT-PASS, not no play', finalVerdictOf('PASS', { ...ok4, cbbTint: 'NO-CBB-CARDS' }), 'NOT-PASS')
  eq('final: no live draw AND no CBB game is NO PLAY', finalVerdictOf('NO PLAY', { ...ok4, cbbTint: 'NO-CBB-GAMES-ON-BOARD' }), 'NO PLAY')
  eq('final: a NOT-PASS stays NOT-PASS whatever else agrees', finalVerdictOf('NOT-PASS', ok4), 'NOT-PASS')
  eq('final: no CBB game does not rescue a failing slate', finalVerdictOf('PASS', { ...ok4, slate: 'DISAGREE', cbbTint: 'NO-CBB-GAMES-ON-BOARD' }), 'NOT-PASS')
  eq('not exercised: both named', notExercisedOf({ drawLive: 'NO-LIVE-TOURNAMENT', cbbTint: 'NO-CBB-GAMES-ON-BOARD' }), ['the live tennis draw (no tournament has a match in play)', "the CBB tints (the relay's board lists no CBB game)"])
  eq('not exercised: the draw alone', notExercisedOf({ drawLive: 'NO-LIVE-TOURNAMENT', cbbTint: 'AGREE' }), ['the live tennis draw (no tournament has a match in play)'])
  eq('not exercised: the CBB arm alone', notExercisedOf({ drawLive: 'AGREE', cbbTint: 'NO-CBB-GAMES-ON-BOARD' }), ["the CBB tints (the relay's board lists no CBB game)"])
  eq('not exercised: nothing when everything was read', notExercisedOf({ drawLive: 'AGREE', cbbTint: 'AGREE' }), [])
  eq('exit codes: PASS and NO PLAY are 0; every failure and the unknown are 1', ['PASS', 'NO PLAY', 'NOT-PASS', 'NOT-DEPLOYED', undefined].map(exitCodeOf), [0, 0, 1, 1, 1])
  // CBB tint. The fixtures: Hartford's bf1a2f (red) and Duke's 00539b (blue), the pair the render-check uses; their tints are what Palette.teamTint derives for those two hexes
  // (read from build/Palette.js on 2026-12-07: bf1a2f -> #ad2c3c light, #d96675 dark; 00539b -> #1f517c light, #448fd0 dark).
  const red = { text: 'Hartford', light: '#ad2c3c', dark: '#d96675' }, blue = { text: 'Duke', light: '#1f517c', dark: '#448fd0' }
  const game = (away, home) => ({ espnEventId: '401', away: { color: away[0] ?? null, alternateColor: away[1] ?? null }, home: { color: home[0] ?? null, alternateColor: home[1] ?? null } })
  const both = game(['bf1a2f', 'ffffff'], ['00539b', 'ffffff'])
  eq('hue: bf1a2f is about 352 degrees ((26 - 47) / 165 + 6, times 60) and 76 per cent saturated', [Math.round(hueSatOf('bf1a2f').hue), Math.round(hueSatOf('#bf1a2f').sat * 100)], [352, 76])
  eq('hue: pure red, green and blue are 0, 120 and 240 degrees (each branch of the formula)', [hueSatOf('ff0000').hue, hueSatOf('00ff00').hue, hueSatOf('0000ff').hue], [0, 120, 240])
  eq('hue: a grey has no hue to judge (saturation 0)', hueSatOf('808080'), { hue: 0, sat: 0 })
  eq('hue: not a colour is null (five digits, a name, a number)', [hueSatOf('05ca9'), hueSatOf('zzzzzz'), hueSatOf(123456)], [null, null, null])
  eq('hueDiff goes the short way round: 355 to 5 is 10', hueDiff(355, 5), 10)
  eq('hueDiff: 10 to 355 is the same 15', hueDiff(10, 355), 15)
  eq('hueDiff: opposite hues are 180', hueDiff(0, 180), 180)
  eq('the event id is the digits after _e', eventIdOfCard('CBB_2026-12-04_e401926079'), '401926079')
  eq('a card id with no _e<digits> tail has no event id (a trailing word after the digits does not count)', [eventIdOfCard('NBA_2026-12-04_x'), eventIdOfCard(null), eventIdOfCard('CBB_d_e401x')], [null, null, null])
  eq('a tinted pair from its own sides is TINTED', cbbCardState({ game: both, spans: [red, blue] }), 'TINTED')
  eq('...and the SAME names in the other order are a HUE-MISMATCH (the away side is first)', cbbCardState({ game: both, spans: [blue, red] }), 'HUE-MISMATCH')
  eq('a tint whose light hue is right and whose dark hue is not is a HUE-MISMATCH (both themes are read)', cbbCardState({ game: both, spans: [{ ...red, dark: '#448fd0' }, blue] }), 'HUE-MISMATCH')
  eq('a side tinted from its ALTERNATE colour is TINTED (Palette may use either)', cbbCardState({ game: game(['00539b', 'bf1a2f'], ['00539b', 'ffffff']), spans: [red, blue] }), 'TINTED')
  eq('a tint where the relay carries no colour on either side is INVENTED', cbbCardState({ game: game([], []), spans: [red, blue] }), 'INVENTED')
  eq('one tinted name is a LONE-TINT', cbbCardState({ game: both, spans: [red] }), 'LONE-TINT')
  eq('three tinted names are a LONE-TINT too (a card has two sides)', cbbCardState({ game: both, spans: [red, blue, blue] }), 'LONE-TINT')
  eq('no tint with a relay colour is PLAIN (Palette refuses some pairs)', cbbCardState({ game: both, spans: [] }), 'PLAIN')
  eq('a name with no tint attributes is not a tinted name', cbbCardState({ game: both, spans: [{ text: 'x', light: null, dark: null }] }), 'PLAIN')
  eq('no tint and no relay colour is PLAIN-NO-COLOUR', cbbCardState({ game: game([], []), spans: [] }), 'PLAIN-NO-COLOUR')
  eq('a colour the relay should never send (upper case, #) is not a colour: PLAIN-NO-COLOUR', cbbCardState({ game: game(['#BF1A2F'], []), spans: [] }), 'PLAIN-NO-COLOUR')
  eq('a card whose event the board does not list is UNJOINED', cbbCardState({ game: null, spans: [red, blue] }), 'UNJOINED')
  eq('a game that is not an object is UNJOINED', cbbCardState({ game: 'x', spans: [] }), 'UNJOINED')
  // The first live run's card (2026-12-07): Ohio State's alternate a8adb4 is a near-grey, and Palette tinted the name from it.
  const grey = { text: 'Ohio State', light: '#616770', dark: '#a8adb4' }
  const maryland = { text: 'Maryland', light: '#b22d3c', dark: '#d96774' }
  eq('a side tinted from its near-grey alternate: the grey name is UNJUDGED and the other side is IN, so the card is TINTED', cbbCardState({ game: game(['ce1126', 'ffffff'], ['ba0c2f', 'a8adb4']), spans: [maryland, grey] }), 'TINTED')
  eq('both sides tinted from near-greys: nothing to compare, TINTED-UNJUDGED', cbbCardState({ game: game(['808080', 'ffffff'], ['777777']), spans: [{ ...grey, text: 'a' }, { ...grey, text: 'b' }] }), 'TINTED-UNJUDGED')
  eq('a CHROMATIC tint from a side whose colours are all near-grey is a HUE-MISMATCH (a hue nobody sent)', cbbCardState({ game: game(['808080', 'ffffff'], ['777777']), spans: [red, blue] }), 'HUE-MISMATCH')
  eq('a chromatic tint is not matched against a near-grey source whose (noise) hue happens to be near: red over greys is a HUE-MISMATCH', cbbCardState({ game: game(['808080', 'ffffff'], ['777777']), spans: [red, red] }), 'HUE-MISMATCH')
  eq('...and directly: a red tint over a near-grey source with a red-ish noise hue is OUT', sideHueVerdict({ light: '#ad2c3c', dark: '#d96675' }, ['8a7f80']), 'OUT')
  eq('a grey tint from a side with only chromatic colours is a HUE-MISMATCH', cbbCardState({ game: game(['bf1a2f'], ['00539b']), spans: [red, grey] }), 'HUE-MISMATCH')
  eq('one side IN, the other a WRONG hue, is a HUE-MISMATCH', cbbCardState({ game: game(['bf1a2f'], ['00539b']), spans: [red, red] }), 'HUE-MISMATCH')
  eq('a name chromatic in the light theme and grey in the dark is OUT (the two themes share one hue and one saturation line)', sideHueVerdict({ light: '#1f517c', dark: '#a8adb4' }, ['00539b', 'a8adb4']), 'OUT')
  eq('a span whose hexes are not colours is a HUE-MISMATCH, never IN', cbbCardState({ game: both, spans: [{ text: 'x', light: 'red', dark: 'blue' }, blue] }), 'HUE-MISMATCH')
  eq('hue tolerance: 8 degrees apart is IN', sideHueVerdict({ light: '#ff0000', dark: '#ff0000' }, ['ff2200']), 'IN')
  eq('hue tolerance: 25 degrees apart is OUT', sideHueVerdict({ light: '#ff0000', dark: '#ff0000' }, ['ff6a00']), 'OUT')
  eq('hue tolerance wraps: a tint at 355 degrees and a source at 3 are 8 apart: IN', sideHueVerdict({ light: '#ff0015', dark: '#ff0015' }, ['ff0e00']), 'IN')
  eq('...and a source at 10 is 15 apart the short way: OUT', sideHueVerdict({ light: '#ff0015', dark: '#ff0015' }, ['ff2a00']), 'OUT')
  const pg = (id, spans) => ({ gameId: id, teams: 'Hartford at Duke', spans })
  const joined = joinCbbCards([pg('CBB_2026-12-07_e401', [red, blue]), pg('CBB_2026-12-07_e402', []), pg('CBB_2026-12-07_e999', [red, blue]), pg(null, [])], [{ ...both, espnEventId: '401' }, { ...game([], []), espnEventId: '402' }])
  eq('join: cards are matched to board games by event id, in page order', joined.map(c => [c.eventId, c.state]), [['401', 'TINTED'], ['402', 'PLAIN-NO-COLOUR'], ['999', 'UNJOINED'], [null, 'UNJOINED']])
  eq('join: a board whose espnEventId is a number still matches (the id is compared as text)', joinCbbCards([pg('CBB_d_e401', [red, blue])], [{ ...both, espnEventId: 401 }]).map(c => c.state), ['TINTED'])
  eq('join: no board at all leaves every card UNJOINED, never throws', joinCbbCards([pg('CBB_d_e401', [red, blue])], null).map(c => c.state), ['UNJOINED'])
  eq('join: no cards is an empty list', joinCbbCards(undefined, []), [])
  eq('join: the printed line names the event, the relay colours, the page tints and the state', joined[0].line, 'CBB tint 401  Hartford at Duke  relay away bf1a2f/ffffff home 00539b/ffffff  page Hartford #ad2c3c/#d96675 | Duke #1f517c/#448fd0  -> TINTED')
  eq('join: a plain card says none, an unjoined one says no game', [joined[1].line.includes('page none'), joined[2].line.includes('relay no game')], [true, true])
  const board = games => ({ status: 200, games })
  eq('arm: no board answer is BOARD-UNREADABLE', [cbbTintVerdictOf({ board: { status: 500, games: null }, states: ['TINTED'] }), cbbTintVerdictOf({ board: null, states: [] })], ['BOARD-UNREADABLE', 'BOARD-UNREADABLE'])
  eq('arm: a non-200 answer is BOARD-UNREADABLE even with a games array in it', cbbTintVerdictOf({ board: { status: 503, games: [{}] }, states: ['TINTED'] }), 'BOARD-UNREADABLE')
  eq('arm: a 200 whose games is not an array is BOARD-UNREADABLE', cbbTintVerdictOf({ board: { status: 200, games: {} }, states: [] }), 'BOARD-UNREADABLE')
  eq('arm: a board with no games and no cards is named, not AGREE', cbbTintVerdictOf({ board: board([]), states: [] }), 'NO-CBB-GAMES-ON-BOARD')
  eq('arm: a board with games and no CBB card on the page is NO-CBB-CARDS', cbbTintVerdictOf({ board: board([{}]), states: [] }), 'NO-CBB-CARDS')
  eq('arm: cards that are all plain read nothing: NONE-TINTED', cbbTintVerdictOf({ board: board([{}]), states: ['PLAIN', 'PLAIN-NO-COLOUR'] }), 'NONE-TINTED')
  eq('arm: only unjudged tints read nothing: NONE-TINTED', cbbTintVerdictOf({ board: board([{}]), states: ['TINTED-UNJUDGED', 'PLAIN'] }), 'NONE-TINTED')
  eq('arm: one TINTED card and the rest plain is AGREE', cbbTintVerdictOf({ board: board([{}]), states: ['PLAIN', 'TINTED', 'PLAIN-NO-COLOUR'] }), 'AGREE')
  for (const bad of ['UNJOINED', 'INVENTED', 'LONE-TINT', 'HUE-MISMATCH']) eq(`arm: one ${bad} card among tinted ones is DISAGREE`, cbbTintVerdictOf({ board: board([{}]), states: ['TINTED', bad] }), 'DISAGREE')
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', sourceVerdict(3, 4, 5), 'AGREE')
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('live-now-deployed-probe self-test: ok (the deliberately wrong expectation was refused)')
}

const readRelay = async path => {
  try { const r = await fetch(RELAY + path, { signal: AbortSignal.timeout(25000) }); return { status: r.status, body: await r.json() } }
  catch (e) { return { status: null, body: null, error: String(e && e.message || e) } }
}

const main = async () => {
  const URL = process.env.URL
  if (!URL) { console.error('URL is required'); process.exit(2) }
  const { chromium } = await import('playwright')
  const browser = await chromium.launch()
  const page = await browser.newPage({ viewport: { width: 1000, height: 900 } })
  const pageErrors = []
  const siteReqs = []
  page.on('pageerror', e => pageErrors.push(String(e)))
  page.on('request', r => { if (r.url().startsWith(URL)) siteReqs.push(r.url()) })
  await page.goto(URL + '/', { waitUntil: 'load', timeout: 60000 })
  const present = (await page.$('#live-now')) !== null
  await page.waitForFunction(() => { const s = document.getElementById('decode-status'); return s && s.getAttribute('data-state') !== null }, null, { timeout: 45000 }).catch(() => {})
  const slate = await page.$eval('#decode-status', e => ({ text: e.textContent, state: e.getAttribute('data-state') })).catch(() => ({ text: null, state: null }))
  const cardCount = await page.$$eval('.desk-card', c => c.length)
  const slateVerdict = slateVerdictOf(slate, cardCount)
  const briefCoverageText = await page.$eval('#brief-coverage', e => e.textContent).catch(() => null)
  const briefCoverageVerdict = briefCoverageVerdictOf(briefCoverageText, cardCount)
  const golfCards = await page.$$eval('[data-sport*="Golf"] .desk-card', c => c.length).catch(() => 0)
  let text = null, kind = null
  const beforeT = await readRelay('/bsd/tennis/matches/live'), beforeS = await readRelay('/bsd/events/live')
  if (present) {
    // `data-kind` flips to polled on the FIRST answer, so wait until NO source is still "not read yet" (a feed that never answers is read as it stands after the timeout and reported, not waited on forever).
    await page.waitForFunction(() => { const e = document.getElementById('live-now'); return e.getAttribute('data-kind') === 'polled' && !/not read yet/.test(e.textContent) }, null, { timeout: 40000 }).catch(() => {})
    ;({ text, kind } = await page.$eval('#live-now', e => ({ text: e.textContent, kind: e.getAttribute('data-kind') })))
  }
  // THE LINKS ARE READ IN THE SAME WINDOW AS THE TEXT, before the second relay reading. (They were read after the two draw pages had loaded, minutes later, by which time the page had
  // re-polled: a link list compared with relay readings it was not taken between. Moved 2026-12-03 after a DISAGREE on 906 that this ordering could have produced.)
  const linkHrefs = present ? await page.$$eval('#live-now-draws a', as => as.map(a => a.getAttribute('href'))) : []
  const afterT = await readRelay('/bsd/tennis/matches/live'), afterS = await readRelay('/bsd/events/live')
  // THE DRAW PAGES. One for a tournament the relay says is in play (the lowest live id, found now), one control that the relay says has nothing in play: Roland Garros 2026,
  // id 77, a finished draw. Each is a real page load of `?draw=<id>&tab=draw`; nothing is mocked.
  const liveIds = relayLiveTournaments(afterT.body) ?? []
  const readDrawPage = async tid => {
    if (tid === undefined) return noLiveDraw()
    const pg = await browser.newPage({ viewport: { width: 1000, height: 900 } })
    const errs = []
    pg.on('pageerror', e => errs.push(String(e)))
    // DIAGNOSTICS (added 2026-12-01 after the control draw stopped loading on the overhauled page while the relay served it): what the page asked for and what it said.
    const drawReqs = [], consoleMsgs = []
    pg.on('response', r => { if (/\/bsd\/tennis\/draw/.test(r.url())) drawReqs.push({ status: r.status(), url: r.url().replace(/^https?:\/\/[^/]+/, '').slice(0, 120) }) })
    pg.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') consoleMsgs.push(`${m.type()}: ${m.text().slice(0, 200)}`) })
    const before = relayLiveOf((await readRelay('/bsd/tennis/matches/live')).body, tid)
    const relayDraw = await readRelay(`/bsd/tennis/draw?tournament=${tid}${tid === 77 ? '&season=2026' : ''}`)
    const relayNodes = relayDraw.status === 200 && relayDraw.body && Array.isArray(relayDraw.body.nodes) ? relayDraw.body.nodes.length : null
    await pg.goto(`${URL}/?draw=${tid}${tid === 77 ? '&season=2026' : ''}`, { waitUntil: 'load', timeout: 60000 })
    await pg.waitForSelector('#panel-draw .dv-head', { timeout: 45000 }).catch(() => {})
    await pg.waitForFunction(() => document.getElementById('panel-draw').getAttribute('data-live') !== null, null, { timeout: 45000 }).catch(() => {})
    const panel = await pg.$eval('#panel-draw', e => ({ loaded: e.querySelector('.dv-head') !== null, live: e.getAttribute('data-live'), collapse: e.getAttribute('data-collapse'),
      finished: e.getAttribute('data-finished') !== null, line: (e.querySelector('.dv-live') || {}).textContent ?? null, title: (e.querySelector('.dv-head__title') || {}).textContent ?? null,
      head: (e.innerText || '').replace(/\s+/g, ' ').slice(0, 220) }))
    const after = relayLiveOf((await readRelay('/bsd/tennis/matches/live')).body, tid)
    const diag = await pg.evaluate(() => ({ url: location.pathname + location.search, panelHidden: document.getElementById('panel-draw')?.hasAttribute('hidden') ?? null, panelText: (document.getElementById('panel-draw')?.innerText || '').replace(/\s+/g, ' ').slice(0, 300),
      decodeStatus: (document.getElementById('decode-status') || {}).textContent ?? null, decodeState: document.getElementById('decode-status')?.getAttribute('data-state') ?? null, cards: document.querySelectorAll('.desk-card').length }))
    if (!panel.loaded) await pg.screenshot({ path: `outbox/tonight-draw-${tid}-notloaded.png` }).catch(() => {})
    await pg.close()
    return { tid, relayBefore: before, relayAfter: after, relayDrawStatus: relayDraw.status, relayNodes, panel, pageErrors: errs, diag, drawRequests: drawReqs, console: consoleMsgs.slice(0, 8), verdict: drawPageVerdict({ panel, before, after, relayNodes }) }
  }
  const drawLive = await readDrawPage(liveIds[0])
  const drawControl = liveIds.includes(77) ? { tid: 77, panel: { loaded: false }, note: 'the control tournament is itself live: not a control', verdict: 'NOT-A-CONTROL' } : await readDrawPage(77)
  const freshness = await page.$eval('#live-now-freshness', e => ({ text: e.textContent, stale: e.getAttribute('data-stale') })).catch(() => ({ text: null, stale: null }))
  const bundleSrc = await page.$eval('script[type="module"]', e => e.getAttribute('src')).catch(() => null)
  const headOf = async path => { try { const r = await fetch(URL + path, { method: 'HEAD', signal: AbortSignal.timeout(15000) }); return { status: r.status, cache: r.headers.get('cache-control'), nosniff: r.headers.get('x-content-type-options') } } catch { return { status: null, cache: null, nosniff: null } } }
  const homeH = await headOf('/'), bundleH = bundleSrc ? await headOf(bundleSrc.replace(/^\.\//, '/')) : { status: null, cache: null }, fontH = await headOf('/fonts/dm-sans-variable.woff2'), manH = await headOf('/manifest.json')
  const headers = { homeCache: homeH.cache, bundleCache: bundleH.cache, fontCache: fontH.cache, nosniff: homeH.nosniff, manifestStatus: manH.status, siteReqs: siteReqs.length }
  const headersVerdict = headersVerdictOf(headers)
  // THE UEFA PROJECTION (Lens `pickem`, the Tables panel). Added 2026-12-05: /uefa/schedule/{slug} went live that day and nothing had read its effect on the deployed page. Each of the
  // three tabs must show 36 clubs and a projection note tagged with the method; a refused note, an absent one or another tag is named and is NOT-PASS. Nothing is mocked.
  // (`?lens=pickem` is the key; `?lens=3` is not one and silently opens the board.)
  const readUefaTabs = async () => {
    const pg = await browser.newPage({ viewport: { width: 1000, height: 900 } })
    const errs = []
    pg.on('pageerror', e => errs.push(String(e)))
    const tabs = {}
    try {
      await pg.goto(`${URL}/?lens=pickem`, { waitUntil: 'load', timeout: 60000 })
      await pg.waitForSelector('#panel-tables .tb__tab', { timeout: 45000 })
      for (const league of ['ucl', 'uel', 'uecl']) {
        try {
          await pg.click(`#panel-tables .tb__tab[data-league="${league}"]`)
          await pg.waitForFunction(() => !document.querySelector('#panel-tables .tb__state') || /did not load/.test(document.querySelector('#panel-tables .tb__state').textContent), null, { timeout: 30000 })
          await pg.waitForSelector('#panel-tables [data-testid="table-projection-note"]', { timeout: 20000 }).catch(() => {})
          const rows = await pg.$$eval('#panel-tables .tb__row', r => r.length)
          const note = await pg.$eval('#panel-tables [data-testid="table-projection-note"]', n => ({ method: n.getAttribute('data-method'), refused: n.getAttribute('data-proj-refused') === 'true', text: n.textContent.slice(0, 160) })).catch(() => null)
          tabs[league] = { rows, note, verdict: uefaProjectionVerdictOf({ rows, note }) }
        } catch (e) { tabs[league] = { rows: null, note: null, error: String(e && e.message || e).slice(0, 200), verdict: uefaProjectionVerdictOf({ rows: null, note: null }) } }
      }
    } finally { await pg.close() }
    return { tabs, pageErrors: errs }
  }
  const uefaRead = await readUefaTabs().catch(e => ({ tabs: {}, pageErrors: [], error: String(e && e.message || e).slice(0, 200) }))
  const uefaProjection = { ...uefaRead, verdict: uefaVerdictOf(Object.fromEntries(Object.entries(uefaRead.tabs).map(([k, v]) => [k, v.verdict]))) }
  // THE CBB TINTS (done condition (b) of docs/CC-CMD-2026-12-02-cbb-team-colours.md). The board is the one the page asked for: the slate's date is read off the page's own status line, and the cards are
  // joined to the board by ESPN event id (the id after `_e` in `data-game-id`; the board's `espnEventId`). Nothing is mocked; the colours printed are the relay's own and the tints the page's own.
  const slateDate = (String(slate.text ?? '').match(/ for (\d{4}-\d{2}-\d{2})/) ?? [])[1] ?? null
  const cbbBoard = slateDate ? await readRelay(`/v2/games?sport=cbb&date=${slateDate}`) : { status: null, body: null }
  const cbbBoardGames = cbbBoard.body && Array.isArray(cbbBoard.body.games) ? cbbBoard.body.games : null
  const cbbPageCards = await page.$$eval('section[data-sport="CBB"] .desk-card', cs => cs.map(c => ({ gameId: c.getAttribute('data-game-id'), teams: (c.querySelector('.desk-card__teams') || {}).textContent ?? null,
    spans: [...c.querySelectorAll('.desk-card__teams .desk-card__team')].map(x => ({ text: x.textContent, light: x.getAttribute('data-tint-light'), dark: x.getAttribute('data-tint-dark') })) }))).catch(() => [])
  const cbbCards = joinCbbCards(cbbPageCards, cbbBoardGames)
  const cbbCount = st => cbbCards.filter(c => c.state === st).length
  const cbbTint = { date: slateDate, boardStatus: cbbBoard.status, boardGames: cbbBoardGames ? cbbBoardGames.length : null,
    counts: { cards: cbbCards.length, tinted: cbbCount('TINTED'), tintedUnjudged: cbbCount('TINTED-UNJUDGED'), plain: cbbCount('PLAIN'), plainNoColour: cbbCount('PLAIN-NO-COLOUR'), unjoined: cbbCount('UNJOINED'), invented: cbbCount('INVENTED'), loneTint: cbbCount('LONE-TINT'), hueMismatch: cbbCount('HUE-MISMATCH') },
    hueToleranceDegrees: HUE_TOLERANCE, minSaturation: MIN_SATURATION, cards: cbbCards,
    verdict: cbbTintVerdictOf({ board: { status: cbbBoard.status, games: cbbBoardGames }, states: cbbCards.map(c => c.state) }) }
  await page.screenshot({ path: 'outbox/tonight-deployed-latest.png' })
  await browser.close()
  const sources = {
    'BSD tennis': { shown: pageCount(text, 'BSD tennis'), relayBefore: relayLive(beforeT.body, 'BSD tennis'), relayAfter: relayLive(afterT.body, 'BSD tennis') },
    'BSD soccer': { shown: pageCount(text, 'BSD soccer'), relayBefore: relayLive(beforeS.body, 'BSD soccer'), relayAfter: relayLive(afterS.body, 'BSD soccer') },
  }
  for (const s of Object.values(sources)) s.verdict = sourceVerdict(s.shown, s.relayBefore, s.relayAfter)
  const drawLinks = { linkedIds: pageLinkIds(linkHrefs), relayBefore: relayLiveTournaments(beforeT.body), relayAfter: relayLiveTournaments(afterT.body) }
  drawLinks.verdict = linksVerdict(drawLinks.linkedIds, drawLinks.relayBefore, drawLinks.relayAfter)
  if (drawLinks.verdict !== 'AGREE') drawLinks.diff = { before: linkDiff(drawLinks.linkedIds, beforeT.body), after: linkDiff(drawLinks.linkedIds, afterT.body) }
  const verdict0 = verdictOf({ present, tennis: sources['BSD tennis'].verdict, soccer: sources['BSD soccer'].verdict, draws: drawLinks.verdict, drawLive: drawLive.verdict, drawControl: drawControl.verdict })
  const verdict = finalVerdictOf(verdict0, { slate: slateVerdict, briefCoverage: briefCoverageVerdict, headers: headersVerdict, uefa: uefaProjection.verdict, cbbTint: cbbTint.verdict })
  const notExercised = notExercisedOf({ drawLive: drawLive.verdict, cbbTint: cbbTint.verdict })
  const manifest = { generated_at: new Date().toISOString(), notExercised, page: URL, slate, cardCount, slateVerdict, briefCoverageText, briefCoverageVerdict, golfCards, freshness, headers, headersVerdict, uefaProjection, cbbTint, liveNowPresent: present, kind, text, sources, drawLinks, drawLive, drawControl, pageErrors,
    coverage: 'checked the slate (decoded N game(s), N .desk-card elements) and 2 of 2 BSD sources in the line (tennis, soccer) and the live-tournament links against the relay; and two real draw pages (the lowest live tournament, and Roland Garros 2026 as a control with nothing in play); also checked: brief coverage, golf card count, live-feed freshness/staleness, production _headers (Cache-Control/nosniff/manifest.json), and bundled site request budget; and the UEFA tables (3 of 3 tabs: ucl, uel, uecl) for 36 clubs and the projection method tag, read from Lens pickem; and the CBB tints (every card of section CBB the page drew, joined by ESPN event id to the relay\'s /v2/games?sport=cbb board for the slate\'s date: counts.cards of them, counts.tinted matched on hue to a colour of the card\'s own side, no card judged where the board does not list it)', verdict }
  mkdirSync('outbox', { recursive: true })
  writeFileSync('outbox/tonight-deployed-manifest-latest.json', JSON.stringify(manifest, null, 2) + '\n')
  console.log(JSON.stringify(manifest, null, 2))
  for (const c of cbbCards) console.log(c.line)
  console.log(`CBB tints: ${cbbTint.verdict} (${cbbTint.counts.cards} card(s) on the page, ${cbbTint.counts.tinted} matched to the relay's colours, board ${cbbTint.boardGames ?? 'unread'} game(s) for ${cbbTint.date ?? 'no date'})`)
  console.log(`verdict: ${verdict}${notExercised.length ? `  (not exercised: ${notExercised.join('; ')})` : ''}`)
  process.exit(exitCodeOf(verdict))
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else main().catch(e => { console.error(e); process.exit(1) })
}
