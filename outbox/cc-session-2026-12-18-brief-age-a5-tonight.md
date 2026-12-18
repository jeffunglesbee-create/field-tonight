# A5 ported to field-tonight: a live brief older than the next cron tick says when it is from

Date: 2026-12-18. Repo: field-tonight. Ported from field-laboratory `ede29854` (the lab's A5, built, pushed and deployed there; its session doc is
`outbox/cc-session-2026-12-18-brief-age-a5-lab.md` in that repo). Covering CC-CMD: field-laboratory
`docs/CC-CMD-2026-08-23-finality-dimension.md`, ask A5 (BUILD-ON-A: the port is recorded there, not filed as a new CC-CMD; no field-tonight CC-CMD mentions
briefs or `updated_at`, searched by content).

Owner rulings this rests on: "Only past the next cron tick" (2026-12-18), and, asked whether the label goes on all three surfaces or the flip card only, "All three"
(2026-12-18). The surfaces are the flip card, the Dossier's Overview tab and the Edition.

## What it does

A `game_live` brief carries `as of H:MM AM/PM ET` once `now` is strictly later than the UTC quarter-hour mark that opens its `updated_at`, plus 15 minutes, plus 4
minutes of slack. Nothing else is labelled: not a recap, not a brief with no type, not one with no usable `updated_at`. The clock is read once, at the draw: the page is
pull only, so the label is the age at the pull and does not tick. `src/BriefAge.fs` is byte-identical to the lab's (`cmp` empty); the rule, its measurement and its
reasons are in that file's header and are not repeated here.

## This commit: the flip card and the Dossier's Overview

- `src/BriefAge.fs` (new, compiled after `Journalism.fs`, before `Scoreline.fs`); `src/Desk.fs`: `Brief.UpdatedAt` and the `updated_at` decoder field;
  `src/Scoreboard.fs` (flip back, after the kind line); `src/DossierView.fs` (Overview, after the kicker); `site/index.html`: `.desk-card__brief-asof`,
  `.dossier__asof` (amber, the caution colour).
- `src/Suite.fs`: group "Brief age", the lab's 13 rows copied whole, and `UpdatedAt = None` added to the three `Brief` literals the new field broke.
- `scripts/mutations.mjs`: 7 entries (`brief-age-no-slack`, `-no-next-tick`, `-from-write-time`, `-inclusive-threshold`, `-labels-every-type`, `-label-in-utc`,
  `-impossible-date-accepted`), each with the row it must be caught on. The lab's 3 render-based mutations do not port as table entries (this table's expectation is the
  F# suite only); their job is done by the render check and its on-purpose breaks below.
- `scripts/render-check.mjs`, section AP, 12 checks. The page's clock is FIXED at `2026-12-18T20:00:00Z` and every written time is a literal against it; the fixture is
  rewritten in flight into four situations (live 40 min old, live 1 min old, recap 40 min old, live with no time), each game's other briefs removed. The expected text is
  computed in the check with `Intl`, not read back from the page. Coverage is printed per surface (Rule 91). The label's contrast is measured with the page's own scan,
  light and dark, on the flipped card and on the open Dossier, and the label must be on screen for the measurement to count.
- `outbox/mutation-latest.json`: the record covers the 1230 ids of the table (see below).

## The Edition is NOT in this commit, and why

`src/EditionView.fs`'s header records the owner's rule for that surface: "NO diagnostic eyebrow on this surface (no briefs-anchored count, no model name, no
timestamp: those live in the Dossier's Provenance tab)", asserted in the browser. A label that says `as of 8:17 PM ET` is a timestamp. The 2026-12-18 "All three" came in
answer to a question that did not mention this rule. I read the two as compatible only if the rule is about page furniture, which is my reading and nobody's ruling. So the
Edition label (the lead story's and the reader's) is a separate commit, with the header comment amended to name it as the one exception, so it can be reverted alone and
leave this commit as it is. **It needs the owner's word before it is pushed**, because a push deploys the site.

## Premises, and the one command that tried to refute each (Rule 100)

| premise | command | result |
|---|---|---|
| the route this page reads carries `updated_at` on live briefs | `curl` the relay's `/context/date/2026-12-18?include=cbb` (the route `render-check.mjs` asserts the page asks for), count | http 200, 267 briefs, 26 `game_live`, 26 of 26 with `updated_at`; keys `id,date,brief_type,sport,game_id,brief_text,model,quality_score,context_hash,word_count,created_at,source,scoring_version,updated_at` |
| the three surfaces show the same brief, so a live brief can reach each | `grep briefsByGame src/*.fs`: `Scoreboard.fs` (3), `EditionView.fs` (2), `Program.fs` builds the Dossier's `BriefOf` from it | one pick, `Desk.briefsByGame`; for an unfinished game it is the first matching brief, which can be `game_live` |
| the label does not disturb checks that were written without it | the existing render check on the built page, label compiled in | 371 of 371 before section AP was added |
| the new checks can fail | broken on purpose, below | each break red on its own checks and no others |

## What was run

- Gate (`node scripts/confidence.mjs`, Chromium via `PW_CHROMIUM_EXECUTABLE`), on this commit's tree at HEAD `957c04d`: **15 of 15 rows, 100%**, mode full.
  Two earlier runs of it on the same change scored 14 of 15 on `no-session-overlap` alone, because another session pushed to `main` while this ran (`5055278`, then
  `967a784` to `957c04d`); each time the work was stashed, fast-forwarded, re-applied and gated again, with the conflicts in `scripts/mutations.mjs` and
  `outbox/mutation-latest.json` resolved by keeping both sides.
- `dotnet fable` build: no warning. F# suite: **1385 of 1385**. Anchors: 1230 of 1230, 0 stale.
- Mutations, on the merged tree at `5055278` plus this change: the 7 new, **7 of 7 CAUGHT**, each on its named row; the 2 existing brief-related entries on touched files
  (`twin-brief-ignored`, `twin-brief-twin-ignored`), **2 of 2 CAUGHT**; tree hash identical before and after. The other 66 existing entries on `Desk.fs` and
  `Scoreboard.fs` were not re-run here (the sharded runner, `mutation-run.yml`, on request); the record carries their verdicts from the run it names in its `note`.
  Upstream's three later commits touch `src/PickView.fs` among source files and none of the files these mutations name.
- The render check broken on purpose (on the full tree, Edition included, before the split; each build restored and rebuilt, tree hash equal at the end), one scenario per build:
  - the draw removed on every site: 381 of 390, 9 red, exactly the label checks of each surface and no other;
  - the decoder reading `created_at` for `updated_at`: 381 of 390, 9 red, across all four sites, none outside section AP;
  - the label drawn after the prose on the flip card and the Dossier: 388 of 390, 2 red, the two order checks;
  - the label's colour near the background on the flip card and Dossier, and `display: none` on the Edition's: 390 of 393, 3 red, the three contrast checks.
  The Edition rows of those scenarios belong to the Edition commit; this commit's two non-Edition surfaces are the ones the first three scenarios' flip-card and
  Dossier checks cover.
- A defect found and fixed on the way: the Edition's CSS line was missing from the first full tree (an edit script stopped at its third edit before reaching it), so the
  Edition label would have drawn unstyled and no check looked at style. The contrast checks now do, and the last scenario above is their proof.

## Not verified, and what unblocks it (Rule 74)

- **The label on the deployed page against a live payload.** Staged. Blocked by: the push (held) and by there being a live `game_live` brief older than the threshold at
  the moment of the read; the sandbox cannot reach the site's host (`field-tonight.jeffunglesbee.workers.dev` is not on its allow-list), so the read is a runner's.
  Unblocked when: the push has deployed and the next live slate has a `game_live` brief more than 19 minutes past its quarter-hour mark.
  Verify: a runner opens the deployed page with a Playwright browser and counts `.desk-card__brief-asof` after flipping a live card; expected 1 or more, each matching
  `^as of \d{1,2}:\d\d (AM|PM) ET$`. Not built as a workflow here: it needs a live game to mean anything, and a quiet slate would read zero and say nothing.
- Whether this is wanted in `jubilant-bassoon`: not asked, not built.
