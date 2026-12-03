# Session 2026-12-03: how common is the draw 409 shape (relay CC-CMD 2026-12-03-tennis-draw-409-live-link)

`scripts/tennis-draw-409-census.mjs` + workflow (trigger `outbox/.trigger-tennis-draw-409-census`) -> `outbox/tennis-draw-409-census-latest.json`. SCOPE STATED IN THE OUTPUT: tournaments with a singles match in the last 7 days, not the 794-tournament census (each draw call is up to 8 upstream BSD pages; the BSD rate limit is not measured, Rule 78). Prints `checked N of M tournaments`, a tally by status, and for each 409 its shape (`scheduled-twin` = the 216 shape).
Rule 90: the self-test tells the 216 shape from another; breaking the id comparison and the name comparison each turned it red. Not verified yet: the real result.

## Update: the census now records both rows of every twin
Owner chose decision 1 (the relay rule). The census run found shapes only, not which row is the stale one for ids 367 and 915. The script now stores status, date and round for every row and writes `twins` (both rows per duplicate) plus a printed `twinRows` list, so the keep rule is chosen from the rows. Self-test unchanged (it covers `classify`; the added fields are recording only and are checked by the run's own output). Not verified yet: the new run.

## Result after the relay deploy (6983a9f, success; 9b57662 success)
probe_relay_route, 2026-12-03 after deploy: draw 216 -> 200, `anomalies` `supersededScheduledRowsExcluded` rows `[{id:62207, supersededBy:62220}]`, Round of 32 = 16 matches; draw 915 -> 200, same anomaly `[{id:62311, supersededBy:61891}]` (and the existing `cancelledRowsExcluded` 2); draw 367 -> 409 as designed (62439 and 62435 both `scheduled`). The deployed page probe is re-triggered by this commit.
