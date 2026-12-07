# 2026-12-07: does a `postponed`, `interrupted` or `live` row sit beside a `scheduled` row for one pairing?

Premise under test (Rule 100): the relay's twin rule (`field-relay-nba src/tennis-draw-twins.js:11`) counts every status except
`scheduled`, `cancelled` and null as PLAYED, so such a pair would drop the scheduled row. Unmeasured; BSD's tennis docs list
`postponed` and `interrupted` as statuses, and no tennis row with those statuses was found in captured data.

Change: `scripts/tennis-draw-409-census.mjs` gains `unfinishedTwins` and writes `statusTally` and `unfinishedTwins` to
`outbox/tennis-draw-409-census-latest.json`. Self-test extended; mutations applied on purpose: dropping the either-order branch
turned it BROKEN; dropping the same-round condition survived the first test and was caught after a cross-round row was added.
Result is read from the next census run (reported in chat with the run id). No product code changed.
