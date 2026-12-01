# Session 2026-12-01: Phase D, the Inspector rail preview and the slide-over Game Dossier

Spec: handoff 3.3, CC-CMD 3f (owner, 2026-11-30): hide empty sub-blocks (no "not published" placeholder; the Lineups & Venue tab hidden only when a game has neither); under 640 px a full-screen sheet, 640-1023 px a slide-over; closing clears `?game=` through `history.replaceState` keeping `?date=` and `?lens=`; Copy link is how a Dossier is shared; Final-only debrief and sparkline (ADR-002 Defense 4), masked by the Spoiler Shield; Prev/Next on `[` and `]`.

## What was built
- `src/Dossier.fs` (new, pure): the four tabs and which a game has (`tabsFor`: Overview and Provenance & Share always; Market & Model only with a price or a forecast; Lineups & Venue with a lineup OR a venue), the wrapping stepper (`step`), `positionText`, the `?game=` URL rules (`openedSearch`, `closedSearch`), the deep link (`deepLinkSearch`: the date and the game, nothing else), and the sealed sentence a live or upcoming game shows where a debrief would be.
- `src/DossierView.fs` (new): the drawer. Sticky header (Prev, `i / N`, Next, pin to My Slate, Close, the matchup and the score), a tab bar, and four panels. Overview: status, the brief, the post-game debrief for a FINAL game (`amnestyZone` witness through `DebriefView.renderDebrief`) or the sealed note for any other, and "Where to watch" per outlet (FREE OTA / ✓ Covered / Not in My TV / Regional / Not mapped). Market & Model: the win-probability bar (two segments, three with a soccer draw; nothing when there are no prices), the market line and its movement, the model forecast. Lineups & Venue: a "Show lineup" button for a soccer game joined to a BSD event (pull on press, like the card's), and the venue with its roof. Provenance & Share: how the brief was produced and its scoreline verdict, Copy deep link, Download .ics (the existing single-game calendar file). It is a fixed overlay, so opening it moves nothing.
- `src/Scoreboard.fs`: an `Inspect ⤢` button on every card; `isPinned` / `togglePinned` / `inspectHook` / `slateDate`; **pin buttons for one game now stay in agreement whichever surface pressed them** (found by the browser check: pinning from the Dossier left the card's own button on "☆ Pin").
- `src/AmbientView.fs`, `src/Program.fs`: the rail's Inspector Preview (the game last inspected: matchup, score, probability bar, where to watch, the brief's first sentence, the odds, and a `⤢ Full Dossier` button); the Dossier reads the same live readings, services and tables as the board; `?game=` on load opens it; `[`, `]` and Escape; digits do not switch lens while it is open; a game chosen in the command palette opens it; `src/AttentionView.fs`: One to Watch gets `Inspect game →`.
- `site/index.html`: `#inspector-drawer` and its backdrop inside `<body>`'s themed root, the styles, a full-width sheet under 640 px, and the Shield's masks for the Dossier's score.

## Verified
- Suite 756 -> 769 (13 Dossier rows) and 8 mutation entries (not yet run: see below).
- render-check 131 -> 153: every card has Inspect; Inspect opens it with title, position, Overview tab and `?game=`; **zero reflow (every card's box identical before and after, and no sideways scroll)**; the sealed note for a non-final game; `]` and `[` step and wrap in both directions; digits do not switch lens while open; a FINAL game shows its debrief and no sealed note; with the Shield on the score blurs and the debrief goes; Market & Model's bar sums to about 100; Copy deep link is `?date=...&game=...`; Download .ics downloads a `.ics`; the header pin and the card's pin agree; Close, Escape and the backdrop each close it and clear `?game=` while `?date=` and `?lens=` stay; the rail's preview and its Full Dossier button; One to Watch's Inspect; the palette opens it; `?game=` on load; at 390 px a full-width sheet, at 800 px a narrower slide-over; no page error.
- Rule 90: nine breaks in the source with the bundle rebuilt each time: see the table below.

## Not done / not verified
- **Quick Pick'em inside the Dossier** (handoff 3.3, "synced live with Pick'em") is NOT built: it needs the Pick'em module's lock rules and its storage threaded into a second surface, and it is not in the owner's Phase D rulings. Named here so it is not read as forgotten.
- **Tapping a card on a narrow screen opens the Dossier** (handoff 3.3) is not built: the cards carry no click behaviour by design (no `role="button"` on a card; the explicit Inspect button is the affordance at every width).
- **Weather inside the Venue block** is not drawn: the venue and its roof are; the weather panel stays in the Pick'em & Intel lens.
- The rail's "My Slate · Pinned" list with a one-click `.ics` download (handoff 3.3) is not built (the slate strip and per-game `.ics` already exist elsewhere).
- Focus: opening focuses the Dossier's title and closing returns focus to the card's Inspect button; a screen reader was not run.
- Mutation entries: 8 for `Dossier.fs`, added, run locally below; the sharded run is deferred to the end of the phase.

## Rule 90: the nine browser breaks (source edited, bundle rebuilt, render-check run, source restored)

| break | caught by |
|---|---|
| the drawer takes layout space (`position: relative`) | "ZERO REFLOW" and the phone-width check |
| the sealed note is not drawn | "a game that is not final shows the sealed note" |
| closing leaves `?game=` in the URL | "Close, Escape and the backdrop each close it; ?game= is cleared" |
| stepping does not wrap | "Prev from the first game wraps to the last ..." |
| digits switch lens while the Dossier is open | "the digit keys do not switch lens while the Dossier is open" |
| `?game=` on load does not open it | the load check and both width checks |
| the Inspect hook is not wired | five checks |
| pin buttons are not synced | "the header pin toggles My Slate and the card's own pin button agrees" |
| the phone sheet rule is removed | "at 390 px (phone) the Dossier is a full-width sheet" |

## Mutation result (8 entries, 549 -> 557)

Run locally on exactly those ids: first run 7 CAUGHT and 1 CAUGHT-WRONG-ROW (`sealed-note-drops-final` went red on the row that names it, but its `caughtBy` text said "when this game is final" while the row's name says "until the game is final": a mismatch in the entry, not a weak row); the entry's `caughtBy` was corrected and re-run: CAUGHT. Anchors 557 of 557.

## Gate

The local gate at this commit's tree has `mutation-record` red (table 557, recorded run 549: the 549-entry run finished `ok: true`, all CAUGHT, run 46555530849) until Phase D's sharded run records the 8 (BELOW THE BAR BY DESIGN, precedent `4226a46`). The Phase D run is triggered once, below, after Phase E's entries are not yet in the table; if Phase E follows soon its entries will be added to that same table, so the run to read is the last one triggered.
