# Phase 3 — Named-Condition Live Attention Strip (OTW + "Coming Up" Watch Window)

- **Unified named-condition state machine (`src/Attention.fs`):** Ported and upgraded `jubilant-bassoon`'s OTW banner + Watch Window (`buildOTWStateLabel`, `fieldGameTier`, `_otwGetLiveTier`, `renderWatchWindow`) into one pure F# evaluator (`Attention.evaluate : DateTimeOffset -> LiveSnapshot list -> AttentionReport`). Strictly ADR-002 Defense 3 compliant: driven solely by factual named binary conditions (`Overtime`, `AddedTime`, `CloseLate`, `PlayoffElimination`) with zero composite drama scores, zero hardcoded score thresholds, and zero Drama Dial.
- **Compact single-line strip (`src/AttentionView.fs`, `site/index.html`, `src/Program.fs`, `src/Scoreboard.fs`):** Added `CurrentReading: unit -> LiveScore.LiveReading` to `Scoreboard.CardHandle` and mounted `#panel-attention` right below `#live-now-drawer` inside a reactive `Solid.createEffect`. Stays `hidden` when `Quiet` (zero clutter on all-final slates), renders a single slim horizontal row when active (`FIRE` / `LIVE` / `SOON` / `TONIGHT`) with click-to-jump (`Scoreboard.jumpToGame`), Watch link from `Broadcast.resolveGame`, and up to 4 upcoming kickoffs within 90 minutes (`Coming up:`).
- **Verification:**
  - `dotnet build src/Tonight.fsproj --no-restore`: 0 warnings, 0 errors (`FS0025` enforced).
  - `node build/VerifyMain.js`: 7 new counterexample-backed checks in `Suite.fs` under `"Named-condition live attention"`.
  - `node scripts/render-check.mjs`: new Chromium check verifying live `90+2'` `1-1` soccer reading reactively promotes `#panel-attention` to `FIRE` with `Added time · Close late` and zero raw composite numbers.
  - Full 14-row conjunction gate (`node scripts/confidence.mjs`): verified before push.
