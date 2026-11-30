# Phase 6 — CSS Grid Desktop Ambient Rail & Tennis Tournament Picker

- **Two-Pane Desktop Ambient Rail (`src/AmbientView.fs`, `site/index.html`, `src/Program.fs`):** Ported and upgraded `jubilant-bassoon`'s `ambient-island.jsx` into a CSS Grid layout (`grid-template-columns: minmax(0, 1fr) 310px` at `>= 1160px`, collapsing to single-column below `1160px` — replacing `jubilant-bassoon`'s brittle `margin-right: 390px` offsets). Bound reactively to existing SolidJS signals (`CardHandle.EffectiveState`, `CurrentReading`, `userServices`) with zero extra network calls and zero composite drama numbers (ADR-002 clean): renders Live Now, Coming Up (<= 90m), Watch Free Tonight, and The Skim + Stay Up Signal.
- **Tennis Tournament Picker (`src/LiveSources.fs`, `src/Program.fs`, `site/index.html`):** Added `LiveSources.allTournaments` (`TournamentEntry`) so tournaments present in the BSD tennis feed remain browsable between active matches via `#tennis-draw-picker` (`<details>`), opening any draw in place without auto-loading a finished capture.
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors (`FS0025` enforced).
  - `node build/VerifyMain.js`: 2 new counterexample-backed checks for `LiveSources.allTournaments`.
  - `node scripts/render-check.mjs`: 43/43 Chromium checks verifying `#ambient-rail` is hidden at `1000px`, switches to CSS Grid at `1280px` with Live/Watch Free/Skim cards, and `#tennis-draw-picker` lists captured tournaments.
  - Full 14-row conjunction gate (`node scripts/confidence.mjs`): verified before push.
