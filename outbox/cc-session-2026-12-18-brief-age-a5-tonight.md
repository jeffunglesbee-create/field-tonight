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
  `^as of \d{1,2}:\d\d (AM|PM) ET$`. ~~Not built as a workflow here: it needs a live game to mean anything, and a quiet slate would read zero and say nothing.~~
  **Built 2026-12-18 on the owner's word "Gh runner approved for a5": see "Commit 3: the deployed read" below.** The quiet-slate worry is answered by reading yesterday too (a
  finished game's live brief stops being rewritten, so a stale one is certain: 32 of 32 `game_live` rows on `/context/date/2026-12-17` are past the cutoff, measured 17:44Z).
- Whether this is wanted in `jubilant-bassoon`: not asked, not built.

## Commit 2: the Edition (its own commit; the owner's ruling on the no-timestamp rule is at the end of this section)

- `src/EditionView.fs`: the lead story draws `ed-hero__asof` before its deck, and the reader draws `ed-brief__asof` before each brief's prose, from the same
  `BriefAge.asOfText` and the same `Brief.UpdatedAt`. The file header's owner-rule comment now names the label as the one exception to "no timestamp", with the date and the
  ruling it rests on. `site/index.html`: one rule for both classes, amber like the others.
- `scripts/render-check.mjs`, section AP: 10 more checks (22 in all). The reader: each of the four games shows its own brief, the stale live one carries one label
  equal to the independent formatter, the other three carry none and no other row is labelled, and the label is before the prose. The lead story is the first MLS game of
  the fixture, which is none of the four, so it gets three drawings of its own (one brief that is live and 40 minutes old, live and 1 minute old, or a 40-minute-old
  recap) and the checks run on all three: the lead is the game the brief was put on, its deck is the brief's first sentence, the stale one carries one label before the
  deck, the other two none. Coverage printed: the lead led in 3 of 3 drawings. Contrast, light and dark, on the reader's label and the lead story's.
- A first version of the lead-story check expected a label "exactly when the lead has a stale live brief"; the lead was not one of the four games, so it expected none and
  passed without drawing anything. It was replaced by the three drawings above before anything was committed.
- Broken on purpose (full-tree scenarios listed under the first commit): the reader's and the lead story's draws removed (4 Edition checks red), the decoder reading
  `created_at` (4 Edition checks red), and `display: none` on both labels (the Edition contrast check red).
- The existing browser check for the retired eyebrows (section AB) still passes with the label present: it looks for the words the owner retired, and the label contains none.
  That it passes is not an answer to whether the owner wants a timestamp there.
- Gate (`node scripts/confidence.mjs`) on this commit's tree at HEAD `7abbb1b`: **15 of 15 rows, 100%**, mode full, `no-session-overlap` passing.
- **Ruling, 2026-12-18, after both commits were built.** Asked whether the Edition should carry the label given its no-timestamp rule, the owner answered: "Previous decision
  was to only allow 'as of' if the brief had gone beyond the next cron tick", and approved the pending pushes. That is the condition `BriefAge.asOfText` already applies (a live
  brief, strictly later than its quarter-hour mark plus 15 plus 4 minutes), so the Edition label stays as built and both commits are pushed together. The rule's text is in
  `outbox/handoff-2026-11-30-spatial-desk-redesign.md:105`; its concrete examples are a briefs-anchored count and `Anchored 23:36Z`, the pipeline's anchor time.
- After the rebase onto `3b68829` (the other session's picks-reconstruct work touched `Suite.fs`, `mutations.mjs`, `Tonight.fsproj` and the mutation record, all of which this
  change also touches): conflicts in `mutations.mjs` and the record resolved by keeping both sides; the record re-merged onto upstream's, 1238 of 1238 ids, 0 problems. The 9
  fresh mutation records are from the run on the tree at `5055278` plus this change and were not re-run after this rebase; the gate below was.

## Commit 3: the deployed read (owner 2026-12-18: "Gh runner approved for a5, after that read a3")

Source: `scripts/tonight-brief-asof-probe.mjs` (the probe), `scripts/mutate-tonight-brief-asof-probe.mjs` (its on-purpose breaks), `.github/workflows/tonight-brief-asof-probe.yml`
(dispatch only, no schedule). Built on the pattern of `tonight-college-dossier-probe` (one probe per consumer slice); the existing `tonight-deployed-probe` reads the slate, not the
flip card's prose, so nothing here duplicates it (BUILD-ON-A). The record is `outbox/tonight-brief-asof-probe-latest.json`, written by the runner.

**What it reads.** For ET today and yesterday: every flip card with a brief, every Edition reader row, the Edition's lead story, and the Dossier overview of ONE labelled game and ONE
unlabelled control per day. **How a label is judged.** The page's own `/context/date/...` response is captured off the wire by the browser (not fetched a second time). The brief a
card shows is found by CONTENT: the payload brief that joins to the card's game (`game_id` equal to the card's id, or to its ESPN event id with an `espn:` prefix removed, the join
`Desk.briefKeyMatches` makes) and whose `brief_text` equals the card's prose. That does not re-derive which brief the page chose, so it cannot agree with the page by construction.
The expected label comes from a second implementation of the rule, at both ends of the read window; a brief whose threshold falls between them is BORDERLINE and judged neither way.
Verdicts: PASS, NO-STALE (nothing past the cutoff: printed, never counted as a pass), PARTIAL, NOT-READ, FAIL. The workflow also fails the job if the deployed `version.txt` does not
have `43074a2` behind it (GitHub's compare API says `ahead` or `identical`).

**Premises, and the command that tried to refute each (Rule 100).**

| premise | command | result |
|---|---|---|
| a stale `game_live` brief exists to read | the relay's `/context/date/2026-12-17` and `/2026-12-18`, ages computed by the rule | 12-17: 32 of 32 stale. 12-18 at 17:44Z: 0 of 26 stale; the same 26 (written 17:31Z) pass the cutoff at 17:49Z, so by the time of the dry run they were stale too |
| the brief a card shows can be found by its text | the dry run below, counting `UNMATCHED` | 0 `UNMATCHED` among the 123 rows judged by text (60 flip, 60 reader, 3 Dossier); the 2 lead rows are judged against their reader row |
| the 26 live briefs of 12-18 are written for games in play | each brief's game, `start_time` against the clock | **No.** 25 of 26 are on games that have not started (start later than 17:51Z, no score, none finalized). They are typed `game_live` and were created 10:01Z. The label is therefore shown on pre-start cards as "as of 12:31 PM ET" (when the prose was last rewritten), which the rule as owned says (`updated_at` moves only when the text changes). Reported, not changed |

**What was run, in this sandbox, before anything was pushed.**
- `node scripts/tonight-brief-asof-probe.mjs --self-test`: green, with its deliberately wrong expectation refused. `node scripts/mutate-tonight-brief-asof-probe.mjs`: **44 of 44
  mutations CAUGHT**, every anchor unique and applied. The first run left 7 of 39 uncaught: the self-test looped over `WRONG` (so it skipped exactly the class a mutation removed), took a
  default parameter for an `undefined` want, and had no row for trailing text, a `T` separator or a PASS without the flip card. Fixed in the self-test, not in the mutations.
- The browser half against a **local build of HEAD `57fc3ca`** (`npm run build`, served from `public/`, the page reading the REAL relay): verdict **PASS**, 0 page errors. 60 flip
  cards (7 labelled right, 53 plain right, 0 borderline), 60 Edition reader rows (7 labelled right), the lead story (one labelled right, one plain right, across the two days),
  3 Dossier overviews (1 labelled right, 2 plain right). All 7 labelled rows were the 12-17 NHL and NBA briefs, e.g. `NHL_2026-12-17_e401892947` written `2026-12-18 02:46:48`
  showing `as of 9:46 PM ET`.
- The browser half **broken on purpose**, against copies of the page that a small server rewrote in flight: labels removed, verdict FAIL (7 `LABEL-MISSING` on the flip card and 7 on
  the reader); the time shown in UTC, FAIL (32 `BAD-FORMAT` on each); the flip label drawn twice, FAIL (32 `DUPLICATE`). The breaks rewrote responses in flight and touched no repository file; the local record the probe writes was deleted, never committed.
- A dry run is the local build, not the deployed page: the deployed read is the runner's (below).

**Not verified, and what unblocks it (Rule 74).** The deployed read itself. Blocked by: the dispatch. Verify: `outbox/tonight-brief-asof-probe-latest.json` on `main` with
`verdict` PASS, `siteVersion` having `43074a2` behind it, and `tally` showing LABEL-OK on `flip`, `edition-reader` and `dossier`. Result below.

**Result: the deployed read, run 50355662884 (`tonight-brief-asof-probe`, dispatched once, on `3f0075c`, 2026-12-18T18:01Z): verdict PASS.** All steps green, including the probe's
self-test and its 44 breaks on the runner and the step that checks the deployed build carries `43074a2` (`siteVersion` `5bc5f4b`, GitHub's compare says `ahead`). The record is
`outbox/tonight-brief-asof-probe-latest.json` (committed by the run as `720c40e`). 0 page errors, 0 wrong rows, 0 malformed labels (every label matches `^as of \d{1,2}:\d\d (AM|PM) ET$`).

| surface | labelled right | plain right | wrong |
|---|---|---|---|
| flip card (60 cards with a brief, two days) | 32 | 28 | 0 |
| Edition reader (60 rows) | 32 | 28 | 0 |
| Edition lead story (one per day) | 1 | 1 | 0 |
| Dossier overview (one labelled and one control per day) | 2 | 2 | 0 |

Per day on the flip card: 2026-12-17 has 32 cards with a brief, 7 labelled (all 7 are finished games whose only brief is a stale `game_live`; the other 25 show a recap, which is not
labelled and was judged plain right). 2026-12-18 has 28 cards with a brief, 25 labelled. Examples read off the deployed page: `NHL_2026-12-17_e401892953` lead story `as of 9:47 PM ET`;
`NBA_2026-12-18_e401910133` on the flip card, the Edition reader and the Dossier, `as of 12:31 PM ET`, written `2026-12-18 17:31:05`.

**What the 2026-12-18 labels are on, measured on the same manifest and the relay's start times:** of the 25 labelled flip cards, 24 are games that had not started at the probe's clock
(18:01Z) and 1 started a minute earlier (`NHL_2026-12-18_e401891810`, 18:00Z); none is finalized. The label is correct by the rule (the prose was last written at the time shown and a tick
has passed) and it reads oddly on a pre-start card, because the relay types those briefs `game_live`. Not changed here; the owner decides whether a pre-start brief should say it.

**Not covered by this read (as the manifest's own coverage line says):** which brief the page chose for a game, any other day, another browser, a phone viewport, the Dossier of every
game. The A5 "Not verified" item is closed for the deployed `field-tonight` page; `jubilant-bassoon` was not asked and not built.
