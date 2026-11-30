# Session 2026-11-30: the pick panels' watch links follow `My services` (handoff task 3)

**Reproduced first (real Chromium, clock fixed to the morning of 2026-10-10, a crafted game):** the fixture slate has no game that Scout's Pick or Deep Cuts will show, so one was crafted in the test (Canucks @ Devils: scheduled, a level two-way market, streams `USA Net, MSGSN`; a local outlet keeps it a Scout candidate, USA Net is covered by a Sling bundle). Switching Sling on turned the card to `IN YOUR SERVICES` (`covered`) while Scout's Pick and Deep Cuts kept `Watch (USA Network)` instead of the covered label `... via Sling TV`. Cause: `Program.fs` drew the three pick panels once from a snapshot of the saved services (`savedServices`); the cards, the watch panel, the attention strip and the ambient rail read the live signal.

**A premise the first probe refuted:** with `ESPN+` as the outlet the label is the same held or not (`resolveGame` only rewrites the label when a *different* service covers the outlet: `held <> needed` gives `"%s via %s"`). So a game on ESPN+ cannot show this defect; the check uses USA Net, which a bundle covers.

**Change (`src/Program.fs`):** `userServices` (the signal, `toggleService` and the storage-error signal) is hoisted above the `desk` arm so the pick panels can read it. Scout's Pick, Deep Cuts and Field's Pick each render from a `Solid.createEffect` over `userServices ()` in a root disposed with the epoch; the snapshot is deleted. The renderers are unchanged.

**Verified (commands run):**
- Render-check section Q (4 checks: the label before any service; after Sling the label is `USA Network via ...` in Scout's Pick AND Deep Cuts and the card says covered; Field's Pick follows (its leader row is crafted onto the slate under its fixture id); switching Sling off takes the label back). RED before the change (card `covered`, labels unchanged), GREEN after: 60/60 (was 56).
- Rule 90: Deep Cuts made to ignore the signal turned the check red (58 of 59 passed); Field's Pick made to ignore it turned its own check red (59/60); restored and rebuilt each time.
- `dotnet build`: 0 warnings.

**FINDING, not fixed here (a separate defect, measured on the code BEFORE this change too by stashing it):** after one service is toggled, the `My services` `<details>` in `#panel-watch-free` is closed again (`open: false`, the checkbox not visible), because the watch panel redraws its whole mount. A viewer switching on two services has to reopen it between them. A fix has to carry the open state across the redraw. Section Q works around it by reopening the panel before the second toggle, and says so in a comment.

**Not verified:** Field's Pick with a REAL leader game on a real slate (the crafted row stands in); any toggle while a card is live; the deployed page.
