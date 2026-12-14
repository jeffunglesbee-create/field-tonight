# CC-Session 2026-12-14: `Gio.fs` `field.gio.v1` Consumer (`field-tonight`)

## Before-Session State
- **HEAD:** `a2a5596` (`Show NFL playoff probabilities and scenarios in Standings`)
- **Gap:** `field-tonight` had no decoder or route helper for `GET /v2/gio` (`field.gio.v1`).

## Changes Made
1. Added `src/Gio.fs` with strict `Thoth.Json` decoder (`Gio.fromString`) and `FieldDay`-typed `gioRoute`.
2. Registered `src/Gio.fs` in `src/Tonight.fsproj`.
3. Added `Verify.check` row in `src/Suite.fs` with a negative counterexample (`schema: field.gio.v2`, `context: bogus`).
4. Filed `docs/CC-CMD-2026-12-14-gio-v1-consumer.md`.

## After-Session Verification
- Verified via `npm run build` (`dotnet fable` + `build-site.mjs`) and `VerifyMain` suite.
- Not run in sandbox: `page-in-a-browser` (Playwright Chromium).

## Open Carry-Forwards
- Commit and push to `main` (paired with `field-relay-nba` `/v2/gio` deploy).
