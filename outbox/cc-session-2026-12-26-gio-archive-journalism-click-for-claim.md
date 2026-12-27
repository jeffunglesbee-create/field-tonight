# Session handoff 2026-12-26: Click-for-claim receipts and Archive brief in the Dossier

Owner ask: "Write the code for all three, the click for claim, the archived backed items and the nimble and well spoken Items, please." Turning points remain separate.
Base commit: `b823bd3` on `main`. **Status: LOCAL ONLY — unstaged, not committed, not pushed.**

## Built

- `src/Change.fs` & `src/ArchiveBrief.fs`: synced from `field-laboratory` (`src/Tonight.fsproj` updated in compile order right after `DismissalSwing.fs`).
- `src/GioJournalism.fs`: strict Thoth.Json decoder and route builder (`GET /v2/gio/journalism?sport=...&date=...&event=...`) decoding `field.gio.journalism.v1` directly into `ArchiveBrief.TraceableBrief`. Refuses unknown schemas and unknown `claimKind` values.
- `src/DossierView.fs`:
  - Added `GioJournalism: Game -> GioJournalism.Feed` to `DossierView.Context` and `emptyContext`.
  - Added reusable interactive click-for-claim renderer (`renderTraceableClauses` + `renderReceiptCard`): each sentence renders as a clickable `.dossier__claim` button (`data-testid="claim-btn-<id>"`, `aria-expanded`) toggling an inline `.dossier__receipt` drawer (`data-testid="claim-receipt"`) showing role, `Measured`/`Inferred`, sample size, archive window, source-attributed facts, competing explanations with status/evidence, method/version, freshness (`asOf`), and limits. Open selection is preserved per game/block across redraws.
  - Added `renderGioJournalism` (`data-testid="dossier-gio-journalism"`): displays Story Shape kicker + Archive Window, nimble click-for-claim clauses, and collapsible Beat notebook (`<details data-testid="dossier-beat-notebook">`) when threads exist.
  - Upgraded `renderMatchChange` ("What changed", `data-testid="dossier-match-change"`) to render `ArchiveBrief.traceableOfFinding finding` through `renderTraceableClauses` so red-card findings are also nimble and click-for-claim interactive.
- `src/Program.fs`: added pull-only `gioJournalismFeeds` signal and `wantGioJournalism`, reading `/v2/gio/journalism` once per finished game when its Dossier opens (skipped when pinned with `?data=`).
- `site/index.html`: added Daylight Broadsheet styles for `.dossier__claims`, `.dossier__claim`, `.dossier__claim--active`, `.dossier__claim-hint`, `.dossier__receipt*`, and `.dossier__thread-verdict` using existing CSS variables only.
- `src/Suite.fs`: added `"Archive journalism & click-for-claim"` group (3 rows with counterexamples).

## Companion work in the other repos (also local, uncommitted)

- `field-laboratory` (on `300385c`): `src/ArchiveBrief.fs`, `src/Laboratory.fsproj`, `src/Suite.fs` (674/674 checks held).
- `field-relay-nba` (on `f377ecb`): `src/gio-journalism.js`, `GET /v2/gio/journalism` in `src/index.js`, `scripts/check-gio-journalism.mjs` (10/10 + 4/4 mutants caught; `check-gio-v1` 230/230 PASS).

## Verified on this machine

- `dotnet build src/Tonight.fsproj`: 0 warnings, 0 errors.
- `npm run check`:
  - `check-scaffold --self-test` & `check-scaffold`: 6 of 6 properties held.
  - `dotnet fable src/Tonight.fsproj --outDir build` & `build-site.mjs`: clean (`public/index.html` 113,468 bytes).
  - `node build/VerifyMain.js`: **1513/1513 checks held** (3 new rows in `"Archive journalism & click-for-claim"`).
  - `proof-fs0025`: self-test ok, injected unhandled union case REFUSED by `dotnet build`.

## Not verified, and limits

- Nothing is committed, pushed, or deployed; no browser/Playwright click check has been run yet against `.dossier__claim` and `.dossier__receipt` (and `scripts/render-check.mjs` / `scripts/mutations.mjs` have no entries for `GioJournalism.fs` or the new `DossierView.fs` blocks yet).
- Note on existing `renderMatchChange` checks: `renderMatchChange` previously rendered raw `Intelligence.paragraph finding` inside `<p class="dossier__line">`; it now renders clickable `.dossier__claim` buttons inside `<p class="dossier__claims">`. Verify any Playwright selectors in `scripts/render-check.mjs` against that DOM change before pushing.
- `GET /v2/gio/journalism` does not exist on the deployed relay yet; until `field-relay-nba` deploys it, `GioJournalism.Failed` is silently omitted by `renderGioJournalism` (no broken UI shown), while `renderMatchChange` click-for-claim works immediately with existing BSD reads.

## Next steps

1. Run `scripts/render-check.mjs` (Chromium) to check existing Dossier assertions against the upgraded `renderMatchChange` DOM, and add Playwright assertions for clicking a claim button, opening/closing `.dossier__receipt`, and rendering `dossier-gio-journalism` + `dossier-beat-notebook`.
2. Add mutation entries for `GioJournalism.fs` and `DossierView.fs` click-for-claim rendering in `scripts/mutations.mjs`.
3. Deploy `field-relay-nba`'s `/v2/gio/journalism` first, then commit/push/deploy `field-tonight` and verify live Dossiers on NBA, NHL, NFL, and soccer finals.
