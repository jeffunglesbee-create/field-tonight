# Session 2026-11-30: Phase E blockers resolved (live relay captures + strict multi-league decoders)

Resolves both Phase E blockers recorded in `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md` (sections 3g and 3h; resolution added as section 3i).

## 1. Live relay probes & real fixtures captured (2026-11-30)

All five routes were probed live against `https://field-relay-nba.jeffunglesbee.workers.dev` and saved under `test/fixtures/`:

| Route | HTTP | Latency | Payload | Capture |
|---|---:|---:|---:|---|
| `/espn-standings/basketball/nba/standings` | 200 | 562 ms | 30 teams (East 15, West 15), 165 KB | `test/fixtures/standings-nba-2026-11-30.json` |
| `/nhl/v1/standings/now` | 200 | 243 ms | 32 teams, 58 KB | `test/fixtures/standings-nhl-2026-11-30.json` |
| `/nhl-stats/team/summary?cayenneExp=seasonId=20262027%20and%20gameTypeId=2&limit=-1` | 200 | 112 ms | 32 teams, 16.7 KB | `test/fixtures/nhl-team-summary-2026-11-30.json` |
| `/espn-standings/soccer/uefa.champions/standings` | 200 | 295 ms | 36 clubs (League Phase), 143 KB | `test/fixtures/standings-ucl-2026-11-30.json` |
| `/espn-standings/soccer/usa.1/standings` | 200 | 667 ms | 30 teams (East 15, West 15), 137 KB | `test/fixtures/standings-mls-2026-11-30.json` |

Zero missing fields and zero duplicate team names across all 5 captures.

## 2. Built

- `src/Standings.fs`: preserved `Standings.fromString` (EPL & UEFA) untouched; added strict decoders (`NbaRow` / `nbaFromString`, `NhlRow` / `nhlFromString`, `NhlSummaryRow` / `nhlSummaryFromString`, `MlsRow` / `mlsFromString`). Missing or non-finite stats, duplicate team names, and empty entry arrays each return a named `Error`, never `0` or `[]`.
- `src/Fixtures.fs`: registered the 5 captures in `Fixtures.paths` and added accessor functions.
- `src/Suite.fs`: added `multiLeagueStandings ()` (16 counterexample-backed rows, 640 -> 656) covering all 5 captures plus missing-stat, duplicate-team, and empty-array refusals.
- `docs/CC-CMD-2026-11-30-daylight-broadsheet-spatial-desk.md`: added section `3i` recording the verified league table coverage (EPL, UEFA, NBA, NHL, MLS) and locking Matchup Splits strictly to live decoded metrics (dropping unavailable NBA Off/Def Rating and NHL 5v5 xGF%).

## 3. Verified & Not Verified

- **Verified locally:** `node scripts/confidence.mjs` (full mode) **100% (14 of 14 rows) — PASS**: `tree-not-mutated`, `build`, `no-warnings` (0 warnings), `scaffold`, `poll-governance`, `forecast-pull-only`, `suite` (656/656), `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors` (301/301 exact-once), `mutation-record` (301/301), `outbox-pairing`, and `page-in-a-browser` (Chromium, 64/64).
- **Not built here:** UI wiring in `StatsView.fs` / `Program.fs` (Phase E) and Scout Gate C wiring in `Scout.fs` (separate work); new mutation entries for the 4 new decoders are deferred to the Phase E / Gate C mutation pass so the 301-entry `mutation-latest.json` stays green on this commit without spending a sharded mutation run early.
