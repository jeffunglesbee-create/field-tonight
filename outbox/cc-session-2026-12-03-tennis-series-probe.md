# Session 2026-12-03: measuring tournament 216 (premises of the relay CC-CMD)

`scripts/tennis-series-probe.mjs` + `tennis-series-probe.yml` (trigger `outbox/.trigger-tennis-series-probe`), record `outbox/tennis-series-probe-latest.json`. Reads, through the relay's public routes: the draw route's 409 body, the census row for the id, and singles matches per day (`/bsd/tennis/matches/by-date`, 2026-11-26..12-05). Prints active days, idle-day gaps between them, repeated players and `checked N of M days complete` (Rule 91). Exits 1 unless every day and the census came back complete.
Proof it can fail (Rule 90): the self-test tells a gap, no gap, a repeat and no repeat apart; deleting the gap push and deleting the repeat push each turned it red. Not verified yet: the real result (the run).
