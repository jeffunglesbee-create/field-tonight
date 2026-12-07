# 2026-12-07: the deployed probe reads a CBB card's tint (colours CC-CMD, done condition (b))

Owner instruction, 2026-12-06, after the previous report asked three questions: "use haiku, run and read ESPN, yes option (e) it does stand. everything else go with claude's best recommendations and state what they are."
The ESPN authorization is scoped to the named workflows: `cbb-live-verify` (relay), `tonight-slate-probe` and `tonight-deployed-probe` (this repo). This commit builds the arm; the run that reads ESPN through the relay is a separate step recorded below.

## What was built (scripts/tonight-deployed-probe.mjs)

A fifth arm beside the slate, brief coverage, headers and UEFA tables: **CBB tints**. `finalVerdictOf` now needs `cbbTint: 'AGREE'` for a PASS (an absent arm is not AGREE).

- The slate's date is read off the page's own status line (`decoded N game(s) for <date>`); the board is read from the relay (`/v2/games?sport=cbb&date=<that date>`), the same route the page asks for.
- Every card in `section[data-sport="CBB"]` is read: its `data-game-id` (`CBB_<date>_e<ESPN id>`), its two side names, and for each tinted name `data-tint-light` and `data-tint-dark`.
- A card joins the board by ESPN event id (`espnEventId`). States: `TINTED`, `TINTED-UNJUDGED`, `PLAIN`, `PLAIN-NO-COLOUR`, and the named failures `UNJOINED`, `INVENTED` (a tint where the relay carries no colour on either side), `LONE-TINT` (Palette tints both names or neither), `HUE-MISMATCH`.
- The arm is `AGREE` only when no card is a named failure AND at least one card is `TINTED` (a tint read off the page and matched to the relay's own colours). Otherwise it is named: `NO-CBB-GAMES-ON-BOARD`, `NO-CBB-CARDS`, `NONE-TINTED`, `BOARD-UNREADABLE`, `DISAGREE`.
- The run prints one line per card: `CBB tint <event id>  <teams>  relay away <c>/<alt> home <c>/<alt>  page <name light/dark> | <name light/dark>  -> <state>`, then `CBB tints: <verdict> (N card(s) on the page, M matched ...)`. The manifest (`outbox/tonight-deployed-manifest-latest.json`) carries the same under `cbbTint`, with `counts`.

### The premise the hue check rests on, refuted-or-not before it was written (Rule 100)

The check compares a tinted name's HUE with a colour of its own side, within 10 degrees. That only works if `Palette.teamTint` keeps the hue. Palette says so in a comment ("the hue is the club's in both"); a comment is not a measurement.
One command: `build/Palette.js` `teamTint` over every 6-hex literal in `src/TeamColours.fs` plus the relay's CBB capture of 2026-12-01 (987 hexes), light and dark, source saturation at least 0.15. Result: 1826 tints judged, **largest hue move 0.8 degrees** (148 near-grey tints skipped: a near-grey has no stable hue). That is why `HUE_TOLERANCE` is 10 and `MIN_SATURATION` is 0.15, and why a near-grey side is `UNJUDGED` rather than failed.
Not measured: the hue behaviour of a colour ESPN has not yet sent (the 987 are club colours from the registries and ten ESPN sides); the live run is the test of that.

## Rule 90

`scripts/mutate-tonight-deployed-probe.mjs`: 35 mutations of the arm's pure functions in a copy of the probe, each required to turn its `--self-test` red (anchors asserted unique and applied). First run: 29 caught, 1 survived (the hue formula's blue branch: a source and a tint are both blue-dominant, so a wrong blue branch moves both the same way, so the pair test could not see it; a direct test of pure red, green and blue hues was added), 5 not applied (two lists shared one spelling; one anchor was misquoted). Second run: **35 of 35 caught, 0 not applied**. The workflow `tonight-deployed-probe.yml` runs the self-test and the mutations before it measures anything.

## Not verified, and why

- `main()`'s DOM read (`section[data-sport="CBB"] .desk-card`, `.desk-card__teams .desk-card__team`) was not run here: it needs the deployed page and the relay, which this sandbox cannot reach. The selectors are the ones `scripts/render-check.mjs` section AH already uses against the built page, and `section.setAttribute("data-sport", meta.Label)` is `src/Scoreboard.fs:1326`. The first runner run is its proof.
- Whether `Palette.choosePair` SHOULD have tinted a card the probe sees as `PLAIN` is not asked (it refuses a pair that is not legible or not distinguishable).

## Status of the run

See the section "Result of the first run" below.

## Result of the first run (owner authorised the read 2026-12-07)

`tonight-deployed-probe` run 47727733679 on the deployed page, slate date 2026-12-06 (the page's own status line: `decoded 76 game(s) for 2026-12-06 ... CBB: 24 of 41 drawn`). Verdict NOT-PASS. Per arm, from `outbox/tonight-deployed-manifest-latest.json`: slate AGREE, brief coverage AGREE, headers AGREE, UEFA AGREE, live-tournament links AGREE (no tournament was live, so there was no live draw to open; the control draw, Roland Garros 2026, AGREE), **CBB tints DISAGREE**. The CBB arm is the only cause.

CBB cards read: 24. 18 TINTED, 5 PLAIN, 0 UNJOINED, 0 INVENTED, 0 LONE-TINT, 1 HUE-MISMATCH. Real examples the arm printed: Vermont @ Florida `Vermont #154734/#2f9d73 | Florida #213584/#7086db` against relay `154734/ffc72c` and `0021a5/fa4616`; UT Martin @ South Carolina `#975426/#cd7437 | #5c171d/#d96872`.

**The one HUE-MISMATCH was a defect in the probe, not in the page.** Maryland @ Ohio State: relay away `ce1126/ffffff`, home `ba0c2f/a8adb4`; page `Maryland #b22d3c/#d96774 | Ohio State #616770/#a8adb4`. Ohio State's name is tinted from its near-grey alternate `a8adb4`, and the arm judged a grey tint against the chromatic colour only. The arm's rule "judge a side only against its chromatic colours" was wrong, and the first live run is what showed it (the 987-hex measurement above covered clubs' colours and ten ESPN sides, and said so: "Not measured: the hue behaviour of a colour ESPN has not yet sent").

Premise tested before the fix (Rule 100), one command over `build/Palette.js`: 1974 tints from 987 hexes, 148 from near-grey sources, 1826 from chromatic, **0 crossing the 0.15 saturation line**. So a grey tint comes from a grey colour of that side, and a chromatic tint from a chromatic one.

Fix (`sideHueVerdict`): both tints near-grey: UNJUDGED when the side has a near-grey colour, HUE-MISMATCH when it has none; one tint chromatic and the other grey: HUE-MISMATCH; both chromatic: IN when a chromatic colour of the side is within 10 degrees of both, else HUE-MISMATCH. Self-test cases added: Ohio State's real values (TINTED), both sides grey (TINTED-UNJUDGED), a chromatic tint over only-grey colours (HUE-MISMATCH), a red tint over a grey whose noise hue is near red (OUT; the case that caught the last survivor), a grey tint over only-chromatic colours, one side IN and the other wrong, a name chromatic in light and grey in dark. 39 mutants, 39 caught. Two earlier mutants lost their anchor in the rewrite and were retargeted (the harness reported NOT APPLIED, not a pass), and one survived until the red-over-greys case was added.

## Result of the second run (after the fix; owner-authorised read)

`tonight-deployed-probe` run 47729008614 on `dad35a2` (the fix, `1b98b04`, plus the workflow's manifest commit), the same slate date 2026-12-06 and the same board (41 games, 24 CBB cards drawn). **CBB tints: AGREE** (`CBB tints: AGREE (24 card(s) on the page, 19 matched to the relay's colours, board 41 game(s) for 2026-12-06)`). Counts: 19 TINTED (was 18), 5 PLAIN, 0 HUE-MISMATCH (was 1), 0 UNJOINED, 0 INVENTED, 0 LONE-TINT. Maryland @ Ohio State now reads `TINTED`. The probe's self-test and 39 mutants ran in the same job first (39 of 39 caught).

The 5 PLAIN cards, by what the relay carries: three have a side with `null/null` (Le Moyne @ Clemson, S Indiana @ Indiana St, Calumet @ UIC: Palette tints both names or neither, so the whole card is plain, and these are the sides the colours probe found lacking); two carry all four colours and are still plain (Murray St @ Georgia Tech, Vanderbilt @ California). For those two one command, `Palette.choosePair` on the relay's values in `build/Palette.js`, printed `None` for both: the rule's documented outcome when no combination is legible, reads as a colour and is tellable apart in every theme. Not enumerated: which of the three conditions fails, per theme.

**The run's overall verdict is still NOT-PASS, and the CBB arm is not the cause.** Every arm in the manifest is AGREE (slate, brief coverage, headers, UEFA, live-tournament links, the control draw). `drawLive` is `{tid: null, ..., note: 'no tournament has a live match at this moment'}` with no `verdict`, and `verdictOf` requires `drawLive` to be `AGREE` or `AGREE-NO-BRACKET`, so a night with no live tennis tournament can never read PASS. That is how the probe was ported and I did not change it: whether a quiet night should read PASS, NOT-EXERCISED or something else is a decision about what PASS means (a PASS that skipped an arm is the vacuous kind Rule 91 names), so it is the owner's. Recorded here, not filed as a new CC-CMD, because the change is one line plus a mutant and the owner's answer decides which line.

## NO PLAY (owner ruling 2026-12-07, answering the question this document left open)

**Ruling:** "#4. Something else, specifically `NO PLAY` (exiting `0`, not `PASS` and not `FAIL`)", matching jubilant-bassoon's `tennis_live_probe.js` (read here: it sets `manifest.verdict = 'NO PLAY'` when the relay has no live match, and exits `1` only on `FAIL`; its own reason is that an empty page is correct on an empty night, so a PASS there would let a permanently broken page report green every night).

**What changed in `scripts/tonight-deployed-probe.mjs`:**
- `verdictOf`: when the sources, the draw links and the control draw all agree and the live-draw slot holds `NO-LIVE-TOURNAMENT` (`noLiveDraw()`, what `readDrawPage` returns when the relay has no tournament with a match in play), the verdict is `NO PLAY`. A slot with NO verdict (`undefined`) is still NOT-PASS: only the named state is no play.
- `finalVerdictOf`: `NO PLAY` and `PASS` both go through the same four arms (slate, brief coverage, headers, UEFA); one that is not `AGREE` makes it NOT-PASS, so NO PLAY cannot mask a failure. CBB: `AGREE` keeps the verdict; `NO-CBB-GAMES-ON-BOARD` (the relay's board lists no CBB game: the off-season) turns it into `NO PLAY`; any other state is NOT-PASS. **This second case goes one step past the ruling's letter** (it named the live draw), by its stated reason: a CBB arm with nothing to read would otherwise make the probe red every night from April to November.
- The run prints `verdict: NO PLAY  (not exercised: ...)` naming each arm that had nothing to read, and the manifest carries `notExercised` (Rule 91: a verdict that skipped an arm says which).
- `exitCodeOf`: 0 for PASS and NO PLAY, 1 for everything else (it was `verdict === 'PASS' ? 0 : 1`).

**Verified:** 23 new self-test cases (the literals are pinned, not read from the constants; NO PLAY does not mask a disagreeing tennis source, soccer source, draw links or control draw, nor the slate, the UEFA tables or the CBB tints; an absent line stays NOT-DEPLOYED; an `undefined` live-draw verdict stays NOT-PASS; exit codes `[0,0,1,1,1]`), and 55 mutants of the whole probe, 55 caught (51 before the clause-by-clause mutants for the slate, brief coverage, headers and UEFA were added; one earlier mutant, "the final verdict ignores the CBB arm", lost its anchor in the rewrite, was reported NOT APPLIED, and was retargeted).

**Not verified here:** `main()`'s use of these (`readDrawPage(undefined)` returning `noLiveDraw()`, the manifest field, the printed line, `process.exit(exitCodeOf(verdict))`) needs the deployed page; the run recorded in the next section is the evidence.

### Result of the run after the NO PLAY change

`tonight-deployed-probe` run 47739225563 on `9c42751` (workflow_dispatch; manifest generated 2026-12-07T03:02Z): **`verdict: PASS`, `notExercised: []`, exit 0.** This is the first run of this probe whose overall verdict is PASS: tournaments 927 and 929 were in play (the draw links agree on `[927, 929]`; the live draw page for 927 read `AGREE-NO-BRACKET`; the control draw, Roland Garros 2026, `AGREE`), and the CBB arm read `AGREE` (24 cards, 19 tinted). So the live-draw arm WAS exercised and the verdict that arm gave is the old one.

**The NO PLAY path has therefore NOT been seen on the deployed page.** What proves it is the 23 self-test cases and the 55 mutants over the pure functions; `main()`'s use of them (`readDrawPage(undefined)` returning `noLiveDraw()`, the manifest field, the printed line, the exit code) has not run against a night with no live tournament, and a live run cannot be forced into that state. It will be exercised by the first run on a night when the relay lists no live tennis match. Until one is read, that wiring is unverified; what to look for in that run's manifest: `"verdict": "NO PLAY"`, `"notExercised": ["the live tennis draw (no tournament has a match in play)"]`, a green job.

### Second run after the NO PLAY change: still unseen live (2026-12-07 13:15 UTC)

`tonight-deployed-probe` run 47828508812 (workflow_dispatch from a scheduled follow-up; manifest generated 2026-12-07T13:17Z): **`verdict: PASS`, `notExercised: []`.** Seven tournaments had a match in play (`drawLinks.linkedIds` 924, 926, 928, 931, 932, 933, 934, equal to the relay before and after the page read), the lowest (924) was read as the live draw page, and the CBB tint arm read AGREE (8 cards, 7 tinted, 1 plain, 0 invented). **The NO PLAY path has not been seen on the deployed page**, now over two runs (03:02Z and 13:17Z). Both fell on hours with live tennis. What the path rests on is unchanged: the self-test cases and the mutants over the pure functions. One more check is scheduled about eight hours later; a night with no tournament in play cannot be forced, and if December's tennis calendar keeps a tournament in play at every hour a run lands, the path may stay unseen for a long time. Not claimed observed.

### Third run after the NO PLAY change: still unseen live (2026-12-07 21:19 UTC), and the follow-ups stop here

`tonight-deployed-probe` run 47921596887 (workflow_dispatch from a scheduled follow-up; manifest generated 2026-12-07T21:20:47Z): **`verdict: PASS`, `notExercised: []`**, slate AGREE, live-tournament links AGREE, CBB tint AGREE. Six tournaments had a match in play (`drawLinks.linkedIds` 935, 936, 937, 938, 939, 940; the lowest, 935, was read as the live draw page). **The NO PLAY path has not been seen on the deployed page in three runs** (03:02Z, 13:17Z, 21:20Z), each on an hour with live tennis, and the tournament ids were different between the second and third run (924 to 934, then 935 to 940), so the board is turning over, not stuck.

**Scheduling stops here** (the follow-up's own rule: do not loop). What the path rests on is the 23 self-test cases and the 55 mutants over the pure functions (`verdictOf`, `finalVerdictOf`, `notExercisedOf`, `exitCodeOf`, `noLiveDraw`); `main()`'s use of them (`readDrawPage(undefined)` returning `noLiveDraw()`, the manifest field, the printed line, the exit code) is exercised only by a night with no tournament in play, and in December's calendar that may not occur at any hour a run lands. Not claimed observed. The first such night will show it in the manifest as `"verdict": "NO PLAY"` with `notExercised` naming the live tennis draw and a green job; nothing is scheduled to look for it. If the owner wants it observed rather than proven offline, the probe's `main()` has to be run against a page and a relay that report no tournament in play. That is not possible as the script stands: `RELAY` in `scripts/tonight-deployed-probe.mjs` is a hard-coded constant (only the page address can be set, through the `URL` environment variable), and `scripts/render-check.mjs`, which mocks the relay for the page from real captures, does not call the probe (grep read 2026-12-07). So it would be a new task with its own done condition: make the relay address overridable, serve a no-play relay fixture locally, run `main()` against it in `verify.yml` and break it on purpose. Not started here.
