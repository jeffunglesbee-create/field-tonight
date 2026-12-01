# Session 2026-12-01: Phase C part 4 (last), the global My TV bar, Lens 4's buckets, the Watchable and My Slate pills

Spec: CC-CMD 3f and the handoff 3.2 / 3.6 (owner, 2026-11-30): a global `My TV (N)` control in the masthead wired to `Broadcast.fs` persistence; Lens 4 groups the slate into Free over the air, Included with your services, Requires an additional service; filter pills `Watchable on My TV` and `My Slate`; toggling a service updates badges and buckets everywhere.

## What changed
- `src/Scoreboard.fs`: `ScoreFilter` gains `FilterWatchable` (free over the air, or covered by a service the viewer has: `Broadcast.resolveGame ... .Access` is `FreeOTA` or `CoveredBy`; add-on, regional, unmapped and no-outlet are NOT watchable) and `FilterMySlate` (the pinned set). `matchesFilter` takes a `FilterContext` (services, pinned) so it stays a pure function of its arguments; `noFilterContext` is what the older callers pass. Two pills added to the existing chip row (nothing removed). `refilter` re-applies the filters: Program.fs calls it when the services signal changes, and a pin calls it too, because these two pills depend on state that changes without the pill being pressed.
- `src/BroadcastView.fs`: `renderMyTvBar` (the compact checkbox row, same services, same toggle, same storage as the Watch Free lens; puts keyboard focus back after a redraw; writes the count into `My TV (N)`). The Watch Free lens now lists the two buckets it only counted before: "Included with your services" and "Requires an additional service" (the free over-the-air games are the chips above them).
- `src/Program.fs`, `site/index.html`: `#mytv-toggle` in the lens row (scrolls with it, so the chrome budget holds), `#mytv-bar` (hidden until opened, Escape closes), two effects on the same services signal.

## Verified
- Suite 750 -> 756 (6 new rows incl. the real-outlet cases) and 4 mutation entries, run locally: **4 of 4 CAUGHT** (one first went red on a different row than the one it names, because the named row's inputs never exercised an add-on game; the row was fixed and the entry re-run).
- render-check 122 -> 131: the masthead says My TV (0) and the bar starts closed; it opens to the selectable services, none checked; with no services the ESPN+ game is under "Requires an additional service" and not "Included"; the Watchable pill hides it; switching ESPN+ on in the MASTHEAD bar updates the button, brings the game back under the pill WITHOUT pressing it again and moves it to "Included"; the service survives a reload; Escape closes the bar; the My Slate pill shows exactly the pinned game and unpinning it while the pill is on removes it at once; no page error.
- Rule 90, each broken in the F# and rebuilt, then restored: the services effect removed (caught: the pill does not update), the pin's `refilter` removed (caught), the bar not drawn (caught), the Included bucket not drawn (caught).

## Not done / not verified
- Chrome budget: held, asserted by section T (My TV sits in the scrolling lens row).
- The bar and the Watch Free lens share one storage key and one toggle; a second browser tab is not synchronised (no storage event listener): a pre-existing property of the services state, not changed here.
- "Badges everywhere": the cards' broadcast badges and the rail already read the same `userServices` signal; I did not add a rendered check for every badge surface, only for the pill, the buckets, the count and the persistence.
- Phase C is complete with this commit. The sharded mutation run for all its entries (545 recorded, plus these 4 = 549) is triggered in this commit, once.
