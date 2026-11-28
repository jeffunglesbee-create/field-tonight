# Phase 2 — network waterfall and edge caching

- Open-Meteo: one batched request per 50 uncached coordinates (`Weather.forecastBatchUrl`, `Weather.decodeBatch`), replacing 4-wide waves of single requests. `decodeBatch` accepts Open-Meteo's bare object (one coordinate) and array (two or more), and refuses a count mismatch for every slot rather than misaligning venues. The existing `Weather.Cache` still serves repeat navigation; 429/Refused stays non-retryable, NeverAnswered retries once.
- `scripts/build-site.mjs`: esbuild bundles `build/Program.js` + solid-js (browser condition) into one content-hashed `public/app.<hash>.js`; the import map, `public/vendor` and `public/build` are gone. `public/_headers` makes `/app.*.js` and `/fonts/*` immutable, `index.html`/`version.txt` no-cache, plus nosniff and referrer policy.
- `site/index.html`: preconnect (relay, Open-Meteo), font preloads, inline SVG favicon, description/OG meta.
- `deploy.yml` verification step updated for the new layout.
- Not done: preloading the slate JSON (needs the Worker/HTML to know the date); left for a later phase.
