# Session — 2026-12-14 — Implied Probability Label & Game-Time Decision (GTD) Policy

## Changes
- `src/Scoreboard.fs`: Updated market line movement label from `(home %+.1f pts implied)` to `(home %+.1f%% implied)` so moneyline implied win-probability shifts are not misread as point spreads in soccer.
- `src/Lineups.fs`: Added `clearedGtdForSide` and updated `disagreements` so a `Standing.Confirmed` matchday squad supersedes pre-match `unavailable_players` entries for players named in the XI or substitutes instead of firing `THE PAYLOAD DISAGREES WITH ITSELF`. Predicted and unstated sheets continue to report the conflict.
- `src/LineupsView.fs`: On `Standing.Confirmed`, annotated cleared GTD players on the sheet with `CONFIRMED · GTD` (and pre-match reason tooltip) and filtered them out of the `UNAVAILABLE` list while keeping genuinely absent players listed.
- `src/Suite.fs`: Added `clashPredicted` fixture and updated `Verify.check` assertions for the 3-tier GTD policy.

## Verified
- `GATE_NO_BROWSER=1 node scripts/confidence.mjs`: 14/14 non-browser rows passed (`build`, `no-warnings`, `scaffold`, `poll-governance`, `forecast-pull-only`, `suite`, `fs0025`, `fieldday`, `harness-self-tests`, `mutation-anchors`, `mutation-record`, `outbox-pairing`, `tree-not-mutated`, `no-session-overlap`).
- `PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs --self-test && PW_CHROMIUM_EXECUTABLE=/usr/bin/google-chrome node scripts/render-check.mjs`: 371/371 checks passed.

## Not Verified
- Live production relay smoke against an in-progress match with pre-match GTDs after deploy.
