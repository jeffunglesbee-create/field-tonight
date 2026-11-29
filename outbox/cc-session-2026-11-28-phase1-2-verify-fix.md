# Phase 1 & 2 live verification follow-up

Live Playwright verification against `https://field-tonight.jeffunglesbee.workers.dev/` (`1d0cf17`) confirmed:
- 17 total requests on a 132-game Saturday (5 site, 9 relay, 3 batched Open-Meteo calls for 108 coords).
- `app.<hash>.js` and `/fonts/*` served `Cache-Control: public, max-age=31536000, immutable`; `/` served `no-cache`, `x-content-type-options: nosniff`, `referrer-policy: strict-origin-when-cross-origin`; `build/Program.js` 404.
- `#prev-day`, rapid double-click race guard, `#date-picker`, and in-place `#live-now-draws` click (1 draw fetch, `?date=` preserved, no slate reload) all worked.

One UI gap was caught during live verification:
- `DrawView.renderError` did not render `.dv-close` ("Close draw"), so opening a draw whose payload returned `EmptyDraw` ("No draw in this payload.") left `#panel-draw` open with no dismiss button. `renderError` now wraps its heading in `.dv-head__top` and calls `appendCloseButton`.
