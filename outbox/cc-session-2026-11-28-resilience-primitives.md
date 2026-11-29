# Session: Resilience Primitives (Phases 1–4) — 2026-11-28

## What changed

Implemented the four composable F# resilience primitives in `field-tonight` to eliminate timezone/day keying leaks, navigation/poll/draw races, stale data/caching regressions, and scattered upstream feed quirks:

1. **Phase 1 — Opaque `FieldDay` all the way to the wire (`src/FieldDay.fs`, `scripts/proof-fieldday.mjs`)**
   - Extracted opaque `FieldDay.FieldDay` into `src/FieldDay.fs` (compiled before `Weather.fs` and `Schedule.fs`; re-exported from `src/Desk.fs` for backwards compatibility).
   - Required `FieldDay.FieldDay` in `LiveFeed.feedPath`, `Weather.eligibilityFor`, `Schedule.scheduleUrl`, `Schedule.fetchSlate`, and `PickemView.render`/`renderWithStates`.
   - Removed the duplicated raw-string `shiftDate` in `src/Program.fs` and switched `viewedDay` / `wireDateNav` / `startLivePoll` to `FieldDay`.
   - Added compile-the-violation proof `scripts/proof-fieldday.mjs` (injects a raw string into `LiveFeed.feedPath` and asserts `dotnet build` fails with `error FS0001`) and wired it into `scripts/confidence.mjs`.

2. **Phase 2 — `Epoch`-scoped pull runtime (`src/Epoch.fs`)**
   - Added pure testable `EpochGuard<'State>` and browser-scoped `Epoch` owning a single `AbortController`, combined timeout signal (`AbortSignal.any`), and LIFO disposal callbacks (`onDispose`).
   - Replaced `navGen`, `activeController`, `disposeRoot`, `livePollTimer`, and `loadedDrawKey` in `src/Program.fs` with `slateEpoch` and `drawEpoch`.
   - Scoped `startLivePoll`, `WeatherView.fetchSlate`, `Schedule.fetchSlate`, and `DrawView.load` to `Epoch` so navigating dates or switching/closing `?draw=` aborts all in-flight requests atomically.

3. **Phase 3 — `Stamped<'T>` freshness envelopes & monotonic reading lattice (`src/Freshness.fs`, `src/LiveScore.fs`, `src/Scoreboard.fs`)**
   - Added `Freshness.Stamped<'T>`, HTTP `Date`/`Age` header derivation (`sourceTimeFromHeaders`), and `Freshness.evaluate`.
   - Added monotonic join-semilattice `LiveScore.readingRank`, `LiveScore.mergeReading`, and `LiveScore.mergeStampedReading` (refusing out-of-order phase/score regressions while permitting VAR/stat corrections when `SourceTime` strictly advances).
   - Added `CardHandle.MergeReading` in `src/Scoreboard.fs` and wired `startLivePoll` to conditional `If-None-Match` (`ETag`) fetches while honoring all 20 claims of `scripts/check-live-score-poll.mjs` (no `visibilitychange` listener).

4. **Phase 4 — Canonical feed algebra (`src/CanonicalFeed.fs`) & adversarial replay suite (`src/Suite.fs`)**
   - Added closed-world `MatchPhase` (`Pre | InPlay | Break | Finished | Postponed | Cancelled | Unrecognized`), vendor adapters (`phaseOfV2`, `phaseOfBsdTennis`, `phaseOfBsdSoccer`), `CanonicalClub` normalizer with ESPN/BSD alias table, and `JoinOutcome<'T>` explicit join provenance.
   - Added 10 counterexample-backed checks in `Suite.fs` (`resiliencePrimitives`), including adversarial shuffled-poll replay verifying monotonic convergence without rank regression.

## Verification

- Verified locally via `GATE_NO_BROWSER=1 node scripts/confidence.mjs` (13 of 13 runnable rows passing: `tree-not-mutated`, `build`, `no-warnings`, `scaffold`, `poll-governance`, `forecast-pull-only`, `suite`, `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors`, `mutation-record`, `outbox-pairing`).
- Not run locally: `page-in-a-browser` (no headless Chromium/Playwright in sandbox; verified by GitHub Actions `verify.yml` / `gate-run.yml`).
