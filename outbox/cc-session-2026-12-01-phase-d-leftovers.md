# Session 2026-12-01: Phase D leftovers (Quick Pick'em, tap a card, venue weather)

Spec: handoff 3.3 (Overview: Quick Pick'em; Lineups & Venue: Venue & Weather; tapping a card below 1024 px). Named as NOT built in `cc-session-2026-12-01-phase-d-dossier.md`.

## What changed

- **Quick Pick'em in the Dossier's Overview.** `PickemView.quickPick` draws the SAME row the Pick'em panel draws, for one game, on the same storage (`field_lab_pickem_<date>`) and the same lock (`pickOpen`: a game under way or final has its sides disabled). The panel's inline toggle was extracted to one `applyPick`, so the panel and the Dossier cannot disagree; after a pick the drawer and the panel both redraw. An event with no two sides gets no block. `PickemView.fs` and `WeatherView.fs` moved before `DossierView.fs` in the compile order (neither depends on anything after it).
- **Weather in the Venue block.** `WeatherView` keeps the readings it already fetches for the cards' chips (`readingFor`, same alias rule as the cards: `Venues.servesCard`); the Venue block shows `Weather: <chip>` and the chip's caveat line (the roof note is not dropped). No reading means NO line, not a dash. No new request. The weather only exists for TODAY's slate (existing eligibility rule); an open Dossier redraws when the readings arrive.
- **Tap a card.** `Dossier.tapOpens width onInteractive selecting` (pure): below 1024 px a tap on a card's body opens its Dossier, unless it landed on a link, button, summary, details, field or label, or ended a text selection. **A conflict found and resolved on purpose:** a card with a brief also turned over on any body tap, so below 1024 px a body tap would have done both. Below 1024 px the body now opens the Dossier (which carries the brief) and the "Brief ›" button turns the card; at 1024 px and above nothing changed. The older check that clicked the card body to flip it (at 1000 px) now clicks the Brief button.

## Verified

- Suite 807 -> 812 (`Dossier.tapOpens` rows + the 1024 literal), 0 warnings.
- render-check 180 -> 196: Quick Pick'em (two open sides, pick shows in the drawer AND the panel AND storage, picking again clears it everywhere, a Final game's sides are locked); the tap (opens at 900 px, not at 1100 px, not from a button, link, summary or input probe placed in the card, not after a text selection, and does not also flip the card); weather (a mocked Open-Meteo gives cards a chip, the Venue block shows the same chip with its caveat, a venue with no reading has no weather line).
- **Rule 90, built bundle broken 7 ways, 7 CAUGHT** (two first NOT CAUGHT and their checks rewritten: the pin/summary taps never reached the card handler, so the rule was not what they tested; probes of each interactive kind are now placed in the card; and nothing asserted the card does not also flip).
- **Mutations: 5 added (596 -> 601)** for `Dossier.tapOpens` and its threshold, 5 of 5 CAUGHT locally.

## Not done

- **Mutation-record:** the sharded run in flight (46580211248) is on the 596 table. These 5 have only the local CAUGHT run; the next sharded run records them (BELOW THE BAR BY DESIGN, precedent `4226a46`). No new run was triggered for 5 entries (a run is ~45 minutes of 10 runners).
- `quickPick`, `applyPick` and the weather line have browser checks and bundle breaks but no mutation entries (they are DOM code).
- Rail pinned list with .ics export (named in an earlier session, not in the status table), NHL record/L10/streak, EPL/UEFA/MLS splits, the relay `note` change, Phase F.
- Phones and other browsers; the live site.
