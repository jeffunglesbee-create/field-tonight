# Phase 4 — RFC 5545 `.ics` Calendar Export & Shareable `?sport=` URL Filter

- **RFC 5545 `.ics` Calendar Export (`src/Calendar.fs`, `src/Scoreboard.fs`):** Added pure `Calendar.toIcsEvent`, `escapeIcsText`, `foldLine` (75-char CRLF folding), `durationMinutes` (sport-appropriate lengths), and client-side Blob `downloadEvent`. Refuses games with `StartTime = None` rather than fabricating a kickoff. Added compact `.ics` button to `.desk-card__actions` on cards with a parsed kickoff time.
- **Shareable `?sport=` URL Filter (`src/Scoreboard.fs`):** Added `#sb-sport-select` in `#sb-controls` initialized from `Desk.queryParamFrom window.location.search "sport"` and synced via `history.replaceState` (`Desk.withQueryParam` / `Desk.withoutQueryParam`), cleared automatically by `resetActiveFilter` on cross-panel card jumps.
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors (`FS0025` enforced).
  - `node build/VerifyMain.js`: 3 new counterexample-backed checks for `Calendar.toIcsEvent`, `escapeIcsText`, and `foldLine`.
  - `node scripts/render-check.mjs`: 44/44 Chromium checks verifying `/?date=2026-10-10&sport=epl` filters to 2 EPL cards on load, `#sb-sport-select` updates `location.search`, and `.ics` buttons render on scheduled-kickoff cards.
  - Full 14-row conjunction gate (`node scripts/confidence.mjs`): verified before push.
