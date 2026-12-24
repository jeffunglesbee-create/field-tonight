# CC session — 2026-12-24 — a runner that renders the deployed Dossier's "Game intelligence" block

- Owner approved, 2026-12-24: "#3. Runner approved" (the deployed page had not been loaded by the sessions that built the block; the sandbox cannot reach it).
- New: `scripts/tonight-dossier-gio-probe.mjs` and `.github/workflows/tonight-dossier-gio-probe.yml` (dispatch only). It opens named games by their own link at 390px, records the block's text and saves a screenshot per game.
- Verified before the commit: the self-test's 9 verdict cases; with the block rule removed, two of those cases failed; a dry run against the current build with live relay answers read PASS on 2 of 2 games, and FAIL on a soccer game, which is never asked for the block.
- Found by the dry run and fixed: the Dossier redraws while its reads arrive, which detached the node and lost a screenshot while the verdict still read PASS. It now waits, reads a fresh node, and a missing screenshot is NOT-READ.
- The dry run is not the deployed page. That read is the runner's record, `outbox/tonight-dossier-gio-probe-latest.json`.
