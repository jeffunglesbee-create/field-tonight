# Session 2026-11-29 — Cleaner Homepage Consolidation

## Summary
Consolidated the homepage top chrome in `field-tonight` while preserving 100% of the existing `Palette.fs` / `jubilant-bassoon` design tokens, all existing DOM IDs, ADR-002 invariants, and the zero-fallback contract.

## Changes
- **Unified Sticky Masthead (`site/index.html`, `src/Program.fs`):** Combined `<h1>FIELD Tonight</h1>`, `.datenav` (`← date → Today [date]`), and a collapsible `<details id="status-drawer">` pill (`#status-pill-text`, e.g., `4 live · 45 games · 2 draws`) into one sticky `<header class="masthead">`. Diagnostics (`.meta`, `.live-bar`, `#live-now-draws`, `#tennis-draw-picker`, `#live-now-drawer`) live inside `#status-drawer` and automatically open with `data-state="failed"` or `"warn"` whenever `#decode-status` fails or warns, preserving zero-fallback visibility.
- **Single-Row Jump Strip & Rail Navigation (`site/index.html`, `src/AmbientView.fs`):** Made `#jump-bar` a compact non-sticky single-row horizontal scroller (eliminating the competing sticky bar) and added a compact **Jump To** card inside `#ambient-rail` on desktop (`>= 1160px`).
- **Consolidated Scoreboard Controls (`src/Scoreboard.fs`, `site/index.html`):** Kept `#sb-search`, `#sb-sport-select`, and `#sb-filter-count` on one compact primary row, moving `By Sport / By Time / TV Guide`, status filter chips, and `Times / View / Hide scores` toggles into a collapsible `<details id="sb-more-controls">` pill (`Filters & View`) with an active-filter counter.
- **Mobile 390px Zero-Overflow Fix (`site/index.html`, `scripts/render-check.mjs`):** Allowed `.datenav` to wrap cleanly inside `.masthead` and disabled sticky masthead on viewports `<= 640px`, eliminating the 25px horizontal overflow previously measured at `390x844`.
- **Browser Render Checks (`scripts/render-check.mjs`):** Verified `#status-drawer` auto-opens on relay failure (Test B), updated drawer interactions (Tests E, G, H, I, M), and added Test O asserting `0px` horizontal overflow at `390px` and compact vertical offset to Game Card #1 on desktop.
