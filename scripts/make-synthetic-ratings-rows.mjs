#!/usr/bin/env node
// Writes test/fixtures/synthetic-ratings-rows.json: the vendor's rating rows in the SHAPE the relay forwards them (field-relay-nba CONTRACTS.md, "The vendor's values"), with INVENTED values.
//
// WHY SYNTHETIC. The owner's order of 2026-12-12 ("every field in /ratings/adjusted and the CFBD ratings files. we want it all.") has the relay forward each row whole. A committed capture of those rows would
// be a broad copy of the vendor's data, which its Terms (sections 4 and 5) leave to human review (Rule 45) and the owner has not been asked; the older capture, outbox/captures/cfb-board-2026-12-04.json, was
// kept for four numbers. This file therefore holds the measured KEY PATHS and numbers that belong to no team, so the suite and the page check can exercise every leaf without holding the vendor's rows.
// The values say nothing about any team and nothing about what the vendor sends for a real one: the live check is scripts/tonight-ratings-all-probe.mjs, on a runner, against the deployed relay.
//
// THE PATHS were measured by the relay on 2026-12-12 on a runner (field-relay-nba outbox/ratings-fields-probe-20261212T201037Z.json, run 49020591508) and are its `EXPECTED` in
// scripts/ratings-fields-shape.mjs, leaves only (a container is not a leaf). Copied here, not imported: this repository does not read the relay's source. A path the vendor adds or removes is found by
// the live probe, which compares the deployed board's leaves with what the page drew, not by this list.
//
// DETERMINISTIC. The same two sides every run: `home` and `away` differ in every value, so a column swap is a different table. Kinds: a string for the keys the page treats as words (`conference`, `division`,
// `modelVersion`, `throughSeasonType`), a whole number for rank-like keys, otherwise a number with two decimals; every fifth number carries six decimals and every seventh is negative, so the page's
// trimming and sign are exercised. One path per side per file is null, so `NotSent` is exercised (home: `sp.sos`; away: `wepa.explosiveness`).
//
//   node scripts/make-synthetic-ratings-rows.mjs          write the file
//   node scripts/make-synthetic-ratings-rows.mjs --check  exit 1 when the committed file differs from what this writes
import { readFileSync, writeFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..')
const OUT = join(ROOT, 'test', 'fixtures', 'synthetic-ratings-rows.json')

export const LEAVES = {
  adjusted: ['conference', 'defensiveRating', 'netRating', 'offensiveRating', 'rankings.defense', 'rankings.net', 'rankings.offense'],
  elo: ['conference', 'elo'],
  srs: ['conference', 'division', 'ranking', 'rating'],
  sp: ['conference', 'defense.explosiveness', 'defense.havoc.db', 'defense.havoc.frontSeven', 'defense.havoc.total', 'defense.passing', 'defense.passingDowns', 'defense.ranking', 'defense.rating', 'defense.rushing', 'defense.standardDowns', 'defense.success', 'offense.explosiveness', 'offense.pace', 'offense.passing', 'offense.passingDowns', 'offense.ranking', 'offense.rating', 'offense.runRate', 'offense.rushing', 'offense.standardDowns', 'offense.success', 'ranking', 'rating', 'secondOrderWins', 'sos', 'specialTeams.rating'],
  fpi: ['conference', 'efficiencies.defense', 'efficiencies.offense', 'efficiencies.overall', 'efficiencies.specialTeams', 'fpi', 'resumeRanks.averageWinProbability', 'resumeRanks.fpi', 'resumeRanks.gameControl', 'resumeRanks.remainingStrengthOfSchedule', 'resumeRanks.strengthOfRecord', 'resumeRanks.strengthOfSchedule'],
  core: ['conference', 'defense', 'defensePlays', 'modelVersion', 'offense', 'offensePlays', 'overall', 'throughSeasonType', 'throughWeek'],
  wepa: ['conference', 'epa.passing', 'epa.rushing', 'epa.total', 'epaAllowed.passing', 'epaAllowed.rushing', 'epaAllowed.total', 'explosiveness', 'explosivenessAllowed', 'rushing.highlightYards', 'rushing.lineYards', 'rushing.openFieldYards', 'rushing.secondLevelYards', 'rushingAllowed.highlightYards', 'rushingAllowed.lineYards', 'rushingAllowed.openFieldYards', 'rushingAllowed.secondLevelYards', 'successRate.passingDowns', 'successRate.standardDowns', 'successRate.total', 'successRateAllowed.passingDowns', 'successRateAllowed.standardDowns', 'successRateAllowed.total']
}

const WORDS = new Set(['conference', 'division', 'modelVersion', 'throughSeasonType'])
const RANKLIKE = /(^|\.)(ranking|rank|rankings\.[a-z]+|resumeRanks\.[A-Za-z]+|throughWeek|defensePlays|offensePlays)$/

function wordFor(path, seed) {
  const last = path.split('.').pop()
  if (last === 'conference') return seed === 1 ? 'Synthetic East' : 'Synthetic West'
  if (last === 'division') return seed === 1 ? 'North' : 'South'
  if (last === 'modelVersion') return seed === 1 ? 'v-synthetic-1' : 'v-synthetic-2'
  return seed === 1 ? 'regular' : 'postseason'
}

// a deterministic number from (file, path index, seed): never random, never from a clock
function numberFor(path, index, seed) {
  if (RANKLIKE.test(path)) return 3 + ((index * 11 + seed * 17) % 120)
  const base = Math.round((((index + 1) * 37 + seed * 101) % 1000 - 300)) / 100 // -3.00 .. 6.99, two decimals, no float noise
  const v = index % 5 === 4 ? Math.round((base + 0.123456) * 1e6) / 1e6 : base
  return index % 7 === 6 ? -Math.abs(v) : v
}

export function build(seed) {
  const nulls = seed === 1 ? new Set(['sp.sos']) : new Set(['wepa.explosiveness'])
  const row = file => {
    const root = {}
    LEAVES[file].forEach((path, index) => {
      const keys = path.split('.')
      let o = root
      for (let i = 0; i < keys.length - 1; i++) o = o[keys[i]] ??= {}
      const full = file === 'adjusted' ? path : `${file}.${path}`
      o[keys[keys.length - 1]] = nulls.has(full) ? null : WORDS.has(keys[keys.length - 1]) ? wordFor(path, seed) : numberFor(path, index, seed)
    })
    return root
  }
  return { adjusted: row('adjusted'), ratings: { elo: row('elo'), srs: row('srs'), sp: row('sp'), fpi: row('fpi'), core: row('core'), wepa: row('wepa') } }
}

export const fixture = () => ({ synthetic: 'INVENTED values on the relay\'s measured key paths (scripts/make-synthetic-ratings-rows.mjs); they describe no team', home: build(1), away: build(2) })

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const text = JSON.stringify(fixture(), null, 2) + '\n'
  if (process.argv.includes('--check')) {
    let have = ''
    try { have = readFileSync(OUT, 'utf8') } catch {}
    if (have !== text) { console.error(`FAIL ${OUT} differs from what this script writes (run it without --check)`); process.exit(1) }
    console.log(`ok ${OUT} equals what this script writes (${Object.values(LEAVES).reduce((n, a) => n + a.length, 0)} leaves per side)`)
  } else {
    writeFileSync(OUT, text)
    console.log(`wrote ${OUT}`)
  }
}
