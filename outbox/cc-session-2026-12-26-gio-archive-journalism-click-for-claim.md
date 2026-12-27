# Session handoff 2026-12-27: click-for-claim receipts and the Archive brief in the Dossier, merged onto `main` and landed

Built by antigravity on 2026-12-26 (base `b823bd3`, branch `antigravity/gio-journalism`, commit `f6ea6a9`); merged onto `main` `7e7464c` on 2026-12-27 and landed after the relay route (`field-relay-nba` session document of the same name: the route, its contract, and what was corrected there).

## What changed from the author's version

1. **The red-card block ("What changed") is not upgraded.** The author's `renderMatchChange` rendered `ArchiveBrief.traceableOfFinding finding` in place of `Intelligence.paragraph finding`. Run in a browser (`scripts/render-check.mjs`, 2026-12-27, Chromium) it failed two existing checks (448 of 450), and the page text had lost content: the paragraph on `main` reads "...Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 5 of the 15 shots. After it Chelsea took 11 of the 13 shots. Still possible: Chelsea were two goals behind...", and the upgraded block read "...Aston Villa had a player sent off in the 55th minute. That reading still leaves room for Chelsea were two goals behind and chasing the game." `traceableOfFinding` keeps one supporting fact of at most 2 numerals and chose the minute over the two shot-count sentences, which are the evidence for the swing and are what `7e7464c` ("show the counts...") and the check on `main` pin; its caveat is built as "room for" plus a full clause, which is not a sentence. The block is back to `main`'s text (`git diff HEAD -- src/DossierView.fs` shows additions only). **Owner's call, not made here:** whether the red-card block should carry click-for-claim, and if so which sentences carry the counts and what the caveat reads. `ArchiveBrief.traceableOfFinding` stays in `src/ArchiveBrief.fs` (identical to the laboratory's copy) and is used by the suite only.
2. **Merge.** One conflict file, `src/DossierView.fs`: main's `section` helper kept, the author's receipt-card and clause renderers kept above `renderMatchChange`, which is as on `main`.
3. **Browser checks for what the author's handoff listed as unrun** (`scripts/render-check.mjs`, section BB, 6 checks): the Archive brief draws once per finished game with its story shape and window; each sentence is a button; a click opens its receipt (Measured or Inferred, sample, window, method and version, read time, limits, facts); the open receipt survives closing and reopening the Dossier; a second click closes it; a failed read and a body with another `schema` draw nothing and raise no page error. The body is one the relay's own handler served on 22 real archive rows (`test/fixtures/gio-journalism-nba-served-by-relay-handler-2026-12-27.json`), for ANOTHER game than the page's: the checks prove the rendering and the click, not the join of a game to its body.
4. **Cross-boundary read:** the compiled decoder (`build/GioJournalism.js`, `fromString`) decodes that same body (`Ok`) and refuses the same body with `claimKind` set to an unknown word (`Error ... unknown claimKind: guessed`).

## Verified vs not

Verified (2026-12-27, a cloud container, Chromium `/opt/pw-browsers/chromium`; `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs` on a clean tree at `886e9d5`, the commit this document ships in, on top of `adddabc`): **confidence 100% (15 of 15 rows), PASS, a conjunction with no row failed**, including `page-in-a-browser` (`render-check.mjs --self-test`, then 457 of 457 checks, 387 s), `suite` and `build` and `no-warnings` (0 warnings, 0 errors), `fs0025`, `mutation-anchors`, `mutation-record` and `outbox-pairing`. Section BB failed on purpose first: four breaks (the second click no longer closes the receipt; the schema refusal in `GioJournalism.fs` removed; a failed read drawing an empty block; the open receipt forgotten on redraw) turned exactly the four checks that name them red, 453 of 457, and the sources were restored byte-for-byte (`cmp` against copies taken before the breaks).

Coverage, said where the result is read (Rule 91): section BB renders ONE body, the relay handler's answer for a Wizards-Trail Blazers game of 2026-12-26, in a Dossier opened for a different game (`NBA_2026-12-23_e401910172`, from the slate fixture `context-2026-12-23-gio-subset.json`); it proves the drawing, the click and the failure paths, not that a game is joined to ITS body. That join is the page's `g.EspnEventId` and the route's `event` parameter, asserted in section BB by the query string the page sent (`?sport=nba&date=2026-12-23&event=401910172`).

Not verified: the deployed page showing an Archive brief against the live relay for a real finished game (needs the relay route deployed; recorded below); NHL games beyond the 2 driven later (see the correction in the Coverage paragraph); mutation-table entries for `GioJournalism.fs` and the new `DossierView.fs` blocks (adding to `scripts/mutations.mjs` changes the count the merged record `outbox/mutation-latest.json` is checked against, and that record is written by `mutation-run.yml` on a runner: its own task, below).

## Landed and verified on the deployed page (2026-12-27)

Commit `fedac34` on `main`, pushed after the relay route was live (relay deploy run 52061726981, `GET /v2/gio/journalism` answering 200 for all 8 final NBA games of 2026-12-26: `field-relay-nba` `outbox/gio-journalism-live-probe-2026-12-27.out`). `verify` run 52066674782 and the deploy that follows it both passed; `version.txt` on the deployed site reads `fedac346e1a7b3e7e430ec3f47574ea0747ba39f`.

**Done-condition probe, on the deployed page in Chromium against the live relay** (`outbox/gio-journalism-deployed-probe-2026-12-27.mjs`, its manifest `.json` and screenshot `.png` beside it): for `NBA_2026-12-26_e401910187` (Wizards 123, Trail Blazers 113) the page asked the route exactly once (`?sport=nba&date=2026-12-26&event=401910187`), drew the Archive brief with its story shape and window ("Routine hold · 250 archived NBA games (2026-11-19 to 2026-12-26)"), 3 sentence buttons, 1 beat-notebook thread, no receipt open; a click on the first sentence opened its receipt ("Lead claim · Inferred ... 2 alternatives remain open", method, read time, limits); no page error. `RESULT: PASS`.

Coverage: four of the eight finals driven on the deployed page with the same script (`NBA_2026-12-26_e401910187`, committed as manifest and screenshot; `e401910188`, `e401910192`, `e401910194`, `RESULT: PASS` each, output not committed), one viewport (1000 px), one browser. The relay side was probed on 8 of 8 final games; the page was not driven for the other four. **Correction, later 2026-12-27:** the sentence that stood here said NHL games are never asked because the NHL slate has no `espnEventId`. Wrong: the page takes its `EspnEventId` from the `/context/date` archive rows (`src/Desk.fs`, `espn_event_id`), and every NHL row has one. Driven on the deployed page afterwards, 2 of the 11 NHL games of 2026-12-26 (`NHL_2026-12-26_e401892994`, `NHL_2026-12-26_e401892995`): each asked `/v2/gio/journalism?sport=nhl&date=2026-12-26&event=<id>`, drew the Archive brief with 2 claim buttons, a receipt opened on click, no page error, `RESULT: PASS`, one viewport, output not committed. The relay answered 200 for 38 of 38 NHL finals of 2026-12-20 to 12-26 (relay `outbox/gio-journalism-nhl-coverage-2026-12-27.out`). The slate gap stays open for the laboratory's live-score join, relay `docs/CC-CMD-2026-11-22-nhl-feed-espn-event-id.md`.

## Carry-forwards, each with where it lives

1. Mutation entries for the click-for-claim blocks and `GioJournalism.fs`, then a `mutation-run.yml` run to record them: unblocked, not built; `field-laboratory` `docs/CC-CMD-2026-12-26-gio-archive-journalism-landing.md` item 3.
2. Whether "What changed" carries click-for-claim (owner's call, point 1 above): same CC-CMD, item 4.

---

# The author's record (antigravity, 2026-12-26), kept as written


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
