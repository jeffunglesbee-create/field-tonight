# Session 2026-12-03: how common is the draw 409 shape (relay CC-CMD 2026-12-03-tennis-draw-409-live-link)

`scripts/tennis-draw-409-census.mjs` + workflow (trigger `outbox/.trigger-tennis-draw-409-census`) -> `outbox/tennis-draw-409-census-latest.json`. SCOPE STATED IN THE OUTPUT: tournaments with a singles match in the last 7 days, not the 794-tournament census (each draw call is up to 8 upstream BSD pages; the BSD rate limit is not measured, Rule 78). Prints `checked N of M tournaments`, a tally by status, and for each 409 its shape (`scheduled-twin` = the 216 shape).
Rule 90: the self-test tells the 216 shape from another; breaking the id comparison and the name comparison each turned it red. Not verified yet: the real result.
