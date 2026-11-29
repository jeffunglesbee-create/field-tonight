# Desk Briefs: dedicated section & proper grouping

- Moved `#panel-desk-note` ("Desk Briefs") out from above `#panel-scoreboard` into its own dedicated section after `#panel-deep-cuts` (with a `Desk Briefs` link in `#jump-bar`), so 35+ Night Owl briefs and slate overviews never push the scoreboard down.
- Added pure `Scoreboard.groupSlateBriefs` and `Scoreboard.renderDeskBriefs`: separates `Slate Briefs`, `Night Owl`, and `Bracket Delta` into distinct groups, and sub-groups `Night Owl` by sport inside collapsible `<details>` disclosures with cross-panel `.game-jump` links to each game's scoreboard card.
