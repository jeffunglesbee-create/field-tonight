# field-tonight

What is on tonight, and what is live right now, as one page. A separate website: https://field-tonight.jeffunglesbee.workers.dev

It reads the FIELD relay (`field-relay-nba`) on pull only: no WebSocket, no EventSource, no `visibilitychange` listener, and ONE poll timer (a 60 s
`setInterval`, run only while the tab is visible and a game is inside its live window; `scripts/check-live-score-poll.mjs` and `scripts/check-forecast-pull-only.mjs`
check that on every push). A failed relay fetch is a named failure on the page; nothing is shown in its place.

## What is on the page

One scroll, no tabs. Sections, each with a mount in `site/index.html`: the live attention strip (`#panel-attention`), a jump bar, the scoreboard cards
(`#panel-scoreboard`: each card carries its watch link, its live reading and, once final, its debrief), Field's Pick, Scout's Pick, Deep Cuts, the desk note
(The Skim and Stay Up), Pick'em, Stats, Weather, and Watch Free Tonight (`#panel-watch-free`, with `My services`, saved in this browser only as `ft_services_v1`).
`Live now` names what is in play and from which source (the cards, BSD tennis, BSD soccer); a tennis tournament with a match in play links to its draw at
`?draw=<tournament id>`. At 1160 px and wider a side rail (`#ambient-rail`) repeats the live and watch information. `?sport=<sport>` filters the slate and
is shareable. A card can be exported to a calendar (`.ics`).

ADR-002 / RUWT binds the page: no composite drama number is shown outside the post-game amnesty zone (a witness the type system requires), and nothing here is a
watch recommendation computed on the relay side. Read `CLAUDE.md`, "Boundaries that carry over".

## Stack

F# compiled to JavaScript with Fable (decided 2026-11-27, `outbox/cc-session-2026-11-27-scaffold-and-language.md`), Solid for the reactive parts, Thoth.Json for
decoding the relay. The JavaScript under `scripts/` is tooling, not product code. Needs the .NET SDK (10) and Node 22.

```
npm ci                       # also points git at .githooks (the outbox-pairing check)
npm run build                # F# -> build/, then site/ -> public/, stamped with the commit
node build/VerifyMain.js     # the F# suite (575 rows; each carries the input that must fail it)
node scripts/render-check.mjs   # the page in a real browser against a mocked relay (needs `npm run build` first; PW_CHROMIUM_EXECUTABLE picks a browser binary)
node scripts/confidence.mjs  # the confidence gate: 14 rows, a conjunction; `--quick` skips the build and the browser and is never a pass
```

## How it is checked, and what that does NOT cover

- `verify.yml` runs on every push to `main`: build, no F# warning, the scaffold's properties, the suite, the compile-the-violation proof, the page in Chromium, the
  mutation harness's own self-test and anchors, and that every source commit in the push carries an `outbox/` entry. `deploy.yml` follows a green `verify`,
  publishes, and confirms the live `version.txt` equals the commit.
- On request, by pushing a file under `outbox/.trigger-*`: `mutation-run.yml` (every entry of `scripts/mutations.mjs` is applied one at a time and the suite
  must go red: 284 of 284 caught, `outbox/mutation-latest.json`), `gate-run.yml` (the full confidence gate, browser included, `outbox/confidence-latest.json`),
  `tonight-deployed-probe.yml` (the live page against the relay's own feeds, `outbox/tonight-deployed-manifest-latest.json`).
- **Not covered:** any browser but Chromium; the render check runs at 1000 px plus 390, 360 and 320 px for sideways scroll only; the relay is mocked from
  captures in `test/fixtures/` (the deployed probe is the other half); weather and the MLB schedule are unmocked in the render check; the mutation table is 284
  entries, 197 copied from the laboratory and 87 written here, not the laboratory's full 2,276; a `mutations.mjs` entry without `caughtBy` counts as caught on
  any red row. The owner's constraints are in `CLAUDE.md`; every session's measurements are in `outbox/cc-session-*.md`.

## Standing rules

Every commit goes to `main`; no feature branch, no pull request. Source changes (`src/`, `scripts/`, `site/`) carry an `outbox/` entry. No fallbacks, only fixes.
