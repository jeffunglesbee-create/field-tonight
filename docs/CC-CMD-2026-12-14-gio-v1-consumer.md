# CC-CMD 2026-12-14: `Gio.fs` `field.gio.v1` Consumer (`field-tonight`)

**Status:** BUILT (local, ready for commit/push).

## 1. Scope
- `src/Gio.fs`: strict `Thoth.Json` decoder (`Gio.fromString`, `Gio.decoder`), `SourceState` (`SourceOk | NotArchived | SourceUnavailable`), `gioRoute` using `FieldDay.FieldDay`, and `formatSummaryLine`.
- `src/Tonight.fsproj`: registered `Gio.fs` after `EspnSummary.fs`.
- `src/Suite.fs`: added `Verify.check` row verifying `Gio.fromString` decodes `field.gio.v1` and refuses unknown `schema` / `provenance.sources` values.

## 2. Verification Commands
```bash
npm run build
dotnet build src/Tonight.fsproj --no-restore
node scripts/confidence.mjs --browserless
```
