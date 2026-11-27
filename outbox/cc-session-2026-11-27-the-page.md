# field-tonight: the page itself, ported

**Date:** 2026-11-27. **Owner instruction:** "put the page itself on the site." Follows `outbox/cc-session-2026-11-27-fsharp-project.md`.

## What was done, and how it was scoped

- **The closure was computed, not guessed.** From the views the page uses, a script followed module references through field-laboratory's `src/`: **33 modules,
  18,127 lines, and none pulls in a diagnostic module** (Flow, Gravity, Stamina, TacticalLock, Bdb, PlayFrame, MetricsView, BriefsView, SuiteView). `Typography`
  (163 lines) is added because the build uses it for the font tokens. The tab router (`Route.fs`) is not needed once there are no tabs.
- **`src/Program.fs`** is assembled from the laboratory's own segments by anchor text (never retyped) and changed where a public page must differ: no tab
  machinery; no diagnostic panels; **no fallback slate** (owner rule "no fallbacks, only fixes": the laboratory shows a labelled committed capture when the relay is
  down, and a public page must not show May's slate when today's did not load); the draw exists only for `?draw=<tournament id>`; the Live now draw links no longer
  carry a tab parameter.
- **`site/index.html`**: the laboratory's CSS pruned by RULE STRUCTURE (a brace-depth parser that also filters inside `@media`), dropping the rules for `.sv-*` (Verify),
  `.mx-*` (Metrics), `.tabs`, `.briefs`, `.tonight-head`: 1,068 CSS lines to 910. A comment that still names a removed surface is the laboratory's own prose.
- **`scripts/build-site.mjs`**: the laboratory's design-token injection taken by slice; no `data/` shipped (the laboratory's is 133 MB); test modules (Verify, Suite,
  VerifyMain) not copied; the commit stamp refuses anything that is not a 40-hex SHA (the laboratory writes "unknown"). `public/` is 2.3 MB.
- **`scripts/render-check.mjs`**: the page in a real browser, the relay mocked from REAL captures (`test/fixtures/`: 10 games and 21 briefs cut from the 2026-10-10
  capture by `scripts/subset-fixture.mjs`, the standings, a pick, and the 2026-11-26 BSD live captures). 17 checks.

## Verified locally (2026-11-27)

| | result |
|---|---|
| `dotnet fable` | 12-14 s, no errors |
| `dotnet build src/Tonight.fsproj --no-restore` | 0 warnings, 0 errors |
| `node build/VerifyMain.js` | 18/18 checks held (phase-1 self-test first) |
| `proof-fs0025.mjs` | REFUSED |
| `render-check.mjs` | **17/17**; self-test ok (with a deliberately wrong expectation refused) |
| the render check broken on purpose, 7 ways | each caught by exactly the check meant to catch it: draw visible by default; a tab strip returned; a section missing; the draw link carrying a tab parameter; the failure no longer named; a section never rendered; the fallback request returned. Restored: 17/17 |

A first run was 16/17: my "no tabs" check counted Pick'em's own sport filter (a `role="tab"` group, as the laboratory's tab-check notes). The check was too broad, not the
page; it is scoped to the page's own strip now.

## NOT verified, stated plainly

- **The deployed page.** Nothing here has loaded https://field-tonight.jeffunglesbee.workers.dev with the real relay. Done condition: `verify` green on this commit, the
  deploy green with its `version.txt` check, and a runner probe of the live page (`scripts/deployed-probe.mjs`, next) reporting real games and a Live now line that agrees with
  the relay's own feeds.
- **Weather and the MLB schedule** were aborted in the render check on purpose, so their loaded states are untested here (their failure states are).
- **One browser (Chromium), one viewport (1000 px), one date.** No phone viewport; no other browser.
- **The laboratory's other 553 suite rows were not ported** (the suite holds the 18 live-sources rows), and **the mutation table, the confidence gate and the outbox hook are still
  staged**: this is a large port of tested code carrying a smaller test suite than the code has. That is the gap to close next, and it is real.
- **`?data=` and `?simulate=1` were carried over, not removed** (see CLAUDE.md).
