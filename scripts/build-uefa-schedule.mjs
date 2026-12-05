#!/usr/bin/env node
// Build the 2026-27 UEFA league-phase schedules from ESPN core API and write them to R2 (uefa/2026-27/schedule-{slug}.json).
// Served by field-relay-nba at GET /uefa/schedule/{slug}. R2 is the only sink (no fallback).
//
// Usage: node scripts/build-uefa-schedule.mjs [--dry-run <outDir>] [--self-test]
import { mkdirSync, writeFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const SLUGS = ['uefa.champions', 'uefa.europa', 'uefa.europa.conf']
const R2_BUCKET = 'field-relay-data'
const CORE_BASE = 'https://sports.core.api.espn.com/v2/sports/soccer/leagues'

export function parseEvent(ev, completed) {
  const comp = ev?.competitions?.[0]
  if (!comp) throw new Error(`event ${ev?.id ?? '?'} missing competitions[0]`)
  const competitors = comp.competitors || []
  const home = competitors.find(c => c.homeAway === 'home')
  const away = competitors.find(c => c.homeAway === 'away')
  if (!home?.id || !away?.id) throw new Error(`event ${ev.id} missing home/away competitor id`)
  return {
    id: String(ev.id),
    date: String(ev.date || ''),
    completed: Boolean(completed),
    homeId: String(home.id),
    awayId: String(away.id),
  }
}

async function fetchJson(url) {
  const res = await fetch(url.replace(/^http:\/\//, 'https://'), { signal: AbortSignal.timeout(20000) })
  if (!res.ok) throw new Error(`HTTP ${res.status} for ${url}`)
  return res.json()
}

async function mapPool(items, concurrency, fn) {
  const out = new Array(items.length)
  let next = 0
  await Promise.all(Array.from({ length: Math.min(concurrency, items.length) }, async () => {
    while (next < items.length) {
      const i = next++
      out[i] = await fn(items[i], i)
    }
  }))
  return out
}

async function buildLeague(slug) {
  const list = await fetchJson(`${CORE_BASE}/${slug}/seasons/2026/types/1/events?limit=200`)
  const refs = (list.items || []).map(x => x.$ref).filter(Boolean)
  if (refs.length === 0) throw new Error(`${slug}: 0 events returned`)
  const fixtures = await mapPool(refs, 12, async ref => {
    const ev = await fetchJson(ref)
    const statusRef = ev?.competitions?.[0]?.status?.$ref
    if (!statusRef) throw new Error(`${slug} event ${ev.id} missing status.$ref`)
    const st = await fetchJson(statusRef)
    return parseEvent(ev, st?.type?.completed === true)
  })
  fixtures.sort((a, b) => a.date.localeCompare(b.date) || a.id.localeCompare(b.id))
  return {
    competition: slug,
    season: '2026-27',
    generated_at: new Date().toISOString(),
    fixtures,
  }
}

async function putAndVerifyR2(key, body) {
  const accountId = process.env.CLOUDFLARE_ACCOUNT_ID || ''
  const token = process.env.CLOUDFLARE_API_TOKEN || ''
  if (!accountId || !token) throw new Error('CLOUDFLARE_ACCOUNT_ID and CLOUDFLARE_API_TOKEN are required')
  const url = `https://api.cloudflare.com/client/v4/accounts/${accountId}/r2/buckets/${R2_BUCKET}/objects/${key}`
  const putRes = await fetch(url, {
    method: 'PUT',
    headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
    body,
    signal: AbortSignal.timeout(30000),
  })
  if (!putRes.ok) throw new Error(`R2 PUT ${key} failed: HTTP ${putRes.status} ${await putRes.text()}`)
  const getRes = await fetch(url, {
    headers: { Authorization: `Bearer ${token}` },
    signal: AbortSignal.timeout(30000),
  })
  if (!getRes.ok) throw new Error(`R2 read-back ${key} failed: HTTP ${getRes.status}`)
  const back = await getRes.text()
  if (back !== body) throw new Error(`R2 read-back mismatch for ${key}`)
}

function selfTest() {
  const ev = {
    id: '401915426',
    date: '2026-09-08T16:45Z',
    competitions: [{ competitors: [{ homeAway: 'away', id: '362' }, { homeAway: 'home', id: '570' }] }],
  }
  const got = parseEvent(ev, false)
  if (got.id !== '401915426' || got.homeId !== '570' || got.awayId !== '362' || got.completed !== false) {
    throw new Error('parseEvent failed: ' + JSON.stringify(got))
  }
  let threw = false
  try { parseEvent({ id: '1', competitions: [{ competitors: [] }] }, false) } catch { threw = true }
  if (!threw) throw new Error('missing competitor id did not throw')
  console.log('build-uefa-schedule self-test: ok')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) {
    selfTest()
  } else {
    const dryIdx = process.argv.indexOf('--dry-run')
    const dryDir = dryIdx !== -1 ? process.argv[dryIdx + 1] : null
    if (dryDir) mkdirSync(dryDir, { recursive: true })
    for (const slug of SLUGS) {
      const payload = await buildLeague(slug)
      const body = JSON.stringify(payload)
      const unplayed = payload.fixtures.filter(f => !f.completed).length
      console.log(`${slug}: total=${payload.fixtures.length} unplayed=${unplayed} bytes=${Buffer.byteLength(body)}`)
      if (dryDir) {
        writeFileSync(`${dryDir}/schedule-${slug}.json`, body)
      } else {
        await putAndVerifyR2(`uefa/2026-27/schedule-${slug}.json`, body)
        console.log(`  published + verified uefa/2026-27/schedule-${slug}.json`)
      }
    }
  }
}
