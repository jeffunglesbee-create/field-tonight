# Session 2026-12-25: what each team then did, beside its zone map

Owner, "Yes" to: show each team's actual shares beside its map for the two compared games (Wyoming at Tulane, San Diego State at UNLV).

## Built
- `site/cfb-actual/2026-12-24.json`: field-laboratory `outbox/cfb-actual-2026-12-24.json`, byte for byte (sha256 6771c180f547c6d74fd483bec647fd404f4eecb92c4c809d074de5c83ec7c0d5).
- `scripts/build-site.mjs`: a result is attached to a map only when the map file's sha256 is the one it was compared against.
- `src/CfbMap.fs`, `src/CfbMapView.fs`: each cell gets a "game N%" line, each offense its game pass and run counts, the key one sentence, the note "One game is too few plays to judge the map" and the stadium's
  recording effect on run direction (University Stadium (NM): about 14 points fewer middle runs; Hawaiʻi Bowl: about 16 more). Card and Dossier draw the same.
- No score, chance figure or verdict is shown.

## Verified
- Suite 1466 of 1466. Browser: render-check AP and AQ, 28 checks (game shares equal to the result file on card and Dossier; no game line without a comparison; the build's five refusals; 390 and 320 px).
- Nine new mutation entries. Six deliberate breaks of the view, build and style, each failing a named check.
- Found by the suite before shipping: a comparison that failed to decode made the decoder throw (work done on a null field inside Thoth's object builder) instead of refusing the file. Fixed.

## Known limit
- Tulane's passes: the play data has 39, ESPN's box score 40 (field-laboratory session note). The page says "with a recorded zone" and does not claim the count is complete.

## Merged with 17275fd (Dossier tables away team first), pushed while this was being gated
The gate's overlap row failed; this work was re-applied on that commit. Both sets of mutation entries are kept (1318), the record is theirs with this change's 21 `src/CfbMap.fs` records replaced or added.
The zone map already listed the visitor first, which is that commit's order.
