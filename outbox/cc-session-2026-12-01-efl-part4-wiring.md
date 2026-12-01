# Session 2026-12-01: EFL part 4, the listings on the page (`Program.fs`)

- The page pulls field-laboratory's `latest.json` from `raw.githubusercontent.com` (NOT the laboratory's Worker: its capture commits carry the CI-skip directive, so the Worker never redeploys on them) **in parallel with the slate**, with its own 2.5 s bound, only for a slate that is today's or later and never on a page pinned to a capture. After the payload decodes, every game is passed through `EflListings.withStreams` BEFORE anything is drawn, so the cards, Watch Free, the picks and the Dossier read one set of outlets. A failure, a timeout, a stale or malformed snapshot is silent: the slate draws with the relay's own outlets, no banner, no placeholder.
- **Design departure from the CC-CMD (and why):** the CC-CMD says "a signal, so when it arrives the panels redraw". Cards are drawn once from the games' immutable `Streams`; redrawing the slate when a third-party file lands would reset flips, pins and the open Dossier. The pull starts WITH the slate request (so it normally costs no time) and is awaited under the 2.5 s bound; the games are overlaid once, before drawing. The price: if GitHub is slower than 2.5 s the page has no EFL outlets until the next load. The pull-only governance checks (forecast-pull-only 6/6, live-score-poll 20/20) pass.

## Verified
- render-check 218 -> 227 (section AG): one GET for the listings and the slate still decodes; a Paramount+ match shows Paramount+ and not the vMVPD services; a CBSSN + Paramount+ match offers both in the Dossier's access list (the card names the one it can: "Watch on Paramount+"); a Golazo match reaches Watch Free; an unlisted match gets nothing; a 3-day-old snapshot is ignored; a 500 and an unreachable host are silent. Deep Cuts no longer says "Not placed in a window: unmodelled sport" for the EFL leagues.
- Rule 90, source breaks caught: the overlay never applied; the fetch never made; an error turned into a default Paramount+.

## What this does NOT do, stated plainly (the Scout decision in `cc-session-2026-12-01-efl-part2-golazo.md`)
`Scout.nationalOutlets` lists "Paramount+" (and, now, Golazo), so a game whose only outlets are those is `NationalOnly` and Scout's Pick and Deep Cuts still do not choose it. The overlay gives the EFL cards their watch links, the free ones their place in Watch Free, and Deep Cuts a window for the games; it does not make them pickable. The CC-CMD's sentence "Paramount+-only ... is eligible for Scout's Pick / Deep Cuts" is false at HEAD and is the owner's to settle.

## Not done
- The Golazo EFL title format and the pinned real EFL-on-Golazo fixture wait for the 2026-12-03 and 2026-12-05 captures (CC-CMD section 3). No EFL programme was on Roku or Pluto in the 2026-12-01 capture.
- Club spellings absent from the captures: a miss adds no outlet.
