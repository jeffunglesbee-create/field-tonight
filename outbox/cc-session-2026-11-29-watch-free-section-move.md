# Watch Free Tonight — move into dedicated section + jump-bar link

- **Decluttered homepage (`site/index.html`, `src/Scoreboard.fs`):** Moved `#panel-watch-free` off the top of the homepage (above `#panel-scoreboard`) into its own dedicated section below `#panel-weather`, matching the same pattern used for `#panel-desk-note` ("Desk Briefs", `f31963f`). Added `Watch Free` (`#panel-watch-free`) to the sticky `#jump-bar` in `Scoreboard.renderJumpBar` so it remains one tap away from anywhere on the page while keeping the Scoreboard immediately at the top.
- **Verification (`scripts/render-check.mjs`):** Updated jump-bar link count (`9`) and asserted `watchFreeBelowBoard` alongside `deskNoteBelowBoard`; ran the full 14-row `confidence.mjs` gate before pushing.
