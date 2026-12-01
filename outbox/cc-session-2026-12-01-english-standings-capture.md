# Session 2026-12-01: capture of the four English league tables (pre-build probe for the table-stakes gate)

`scripts/capture-english-standings.mjs` (workflow `capture-english-standings.yml`, dispatch only) reads `/espn-standings/soccer/eng.1..eng.4/standings` through the relay on a runner and commits the bodies verbatim plus a summary of what the feed STATES (each entry's `note`, the zone ESPN names). Not verified here: anything about the result; it is read in the next step.
