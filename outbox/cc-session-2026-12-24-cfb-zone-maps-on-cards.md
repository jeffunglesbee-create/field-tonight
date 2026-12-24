# College football zone maps on two cards (2026-12-24)

Owner: "add the two maps to field-tonight".

## Built
- `site/cfb-map/401874415.json` (Wyoming at Tulane) and `401874416.json` (San Diego State at UNLV): byte for byte the files field-laboratory's runner printed
  (sha256 `14150d02…`, `b22231f6…`; field-laboratory `outbox/cc-session-2026-12-24-cfb-zone-map.md`). Aggregated shares only, no play rows.
  The file name is the game's id, which is the ESPN event id on the card (read from `/context/date/2026-12-24`).
- `scripts/build-site.mjs` joins them into `public/cfb-map.json`; a file named for another game, or two for one game, is refused. This is the second thing the
  site ships as data (the first is the saved picks).
- `src/CfbMap.fs` (decoder, words), `src/CfbMapView.fs` (a "Show zone map" disclosure on the card, drawn when first opened). `Scoreboard.fs` and `Program.fs`
  pass the maps through; the file is read once per slate and only when the slate has a college football game. A file that does not read is named on the status line.
- `site/index.html`: the grid styles. Teal is more often than the college average and amber less often, from the page's own tokens.
- `scripts/render-check.mjs`: section AP, and the contrast scan now reads `color(srgb …)`, which is what a `color-mix` background computes to. Before this it
  would have skipped a tinted cell and measured the text against the card behind it.

## Verified on this machine
- 36 cells and 4 sentences equal to what the laboratory's own page (`cfb-map-page.mjs`, separate code) printed.
- Today's slate from the live relay, both cards opened at 1280, 390 and 320 px, light and dark: looked at, nothing scrolls sideways.
- Page breaks, each failing a named check: a tint too strong to read (both themes), the disclosure not appended, the deep and short rows swapped, the map drawn
  before it is opened, the file asked for on a day with no college game, a load failure not named.
- One break was not caught: removing the card's two stopPropagation listeners. The card's tap handlers already ignore anything inside a `details`, so the
  listeners did nothing and are removed.
- Mutation table: 12 entries new on `src/CfbMap.fs`, 12 of 12 CAUGHT; the 13 entries on `Scoreboard.fs` re-run, 13 of 13 CAUGHT.
- `outbox/mutation-latest.json` was merged locally with `scripts/mutation-merge.mjs` from that run and the previous record: 1302 of 1302,
  `mutation-record-check` 0 problems. The other 1277 entries were not re-run.
- The suite: 1457 of 1457. The full browser check: 420 of 420.

## Not verified, and limits
- Two games only. A map for another game needs a runner run in field-relay-nba (`cfb-zone-test.yml`, `test=map`) and its file added here.
- The Dossier does not show the map; only the card does.
- The numbers are season tendencies, offense only. Opt-outs and new play callers are not reflected. Left and right are assumed to be from the offense's side; the feed does not say.
- CollegeFootballData.com's terms bar publishing its data as a standalone dataset. What ships here is shares computed from it, shown on a game card with attribution,
  and the two files are readable at `/cfb-map.json`. No legal assessment was made (Rule 45): for the owner.
