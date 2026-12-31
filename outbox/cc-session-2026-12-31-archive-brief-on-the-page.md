# The archive brief on the deployed page: the 12 quote briefs, phone sizes, and a probe that can run in other browsers (2026-12-31)

HEAD before this work: `3be8d00`. One commit: a new probe (`scripts/tonight-archive-brief-probe.mjs`), a dispatch-only workflow that
runs it in WebKit and Firefox on a runner (`.github/workflows/tonight-archive-brief-probe.yml`), and the Chromium readings made in
this session. No page code changed: nothing under `src/` or `site/` is touched.

## Who asked for what

The session's report of 18:31 UTC listed three things as not verified: the full mutation tables on runners, that none of the 12
quote briefs had been opened on the page, and that other browsers and phone widths had not been checked on the public page. The
owner answered "Yes", and then "To all, for all". Reading those two answers as yes to each open item of that report, a runner
workflow for the other browsers included, is the session's reading and not the owner's words. The mutation tables are a separate
record (runs `53019065546` here and `53019068291` in the laboratory, both dispatched 18:42 UTC).

"The 12 quote briefs" are the 12 finished games whose archive brief printed a quoted line cut at an initial before the relay's
deploy of 2026-12-31 (relay commit `d187608d8`). The relay's own reading after that deploy is its
`outbox/gio-journalism-packet-twelve-2026-12-31.out`: 5 briefs print a quoted line in their own text, 7 print none.

## What the probe does

It opens each named game on the DEPLOYED page by its own link (`/?date=<day>&game=<id>`), one page load at a time. Each load is one
read of the relay's slate and one `GET /v2/gio/journalism`. The probe keeps the answer the page itself received and compares what
the page drew with it.

A load is PASS only when all of these hold:

1. the page asked for the brief exactly once and was answered 200;
2. the block is drawn and its sentences are the served sentences, in the served order;
3. no quoted line stops at a lone capital ("R.") or is empty;
4. the block sits inside the screen, no sentence runs out of the block, and the first sentence is not covered;
5. a tap (touch sizes) or a click on the first sentence opens a receipt that sits inside the screen;
6. the page raised no error.

FAIL is any of those false. NOT-READ is a page that did not load or a brief request with no answer seen. The run exits 0 only for
PASS, and every printed result and committed record states its coverage: how many page loads, which games, which sizes, which browser.

## What was read here (Chromium 158.0.8127.88, in the session's container, against the public page)

**The 12 briefs at 1000x1400 and at 390x844 (a phone's size, with touch): 24 of 24 page loads PASS**, 19:14:45 to 19:17:29 UTC.
Record `outbox/tonight-archive-brief-probe-chromium-twelve.json`, output beside it.

| Day | Game (home score first) | Label on the page | Quoted line | Sentences |
|---|---|---|---|---|
| 2026-12-06 | Rennes 4, Brest 3 | Quiet crack | whole, 136 characters | 2 |
| 2026-12-12 | Le Havre AC 2, Le Mans 0 | Routine hold | whole, 116 characters | 2 |
| 2026-09-19 | D.C. United 1, Charlotte 2 | Routine hold | whole, 96 characters | 3 |
| 2026-12-06 | Falcons 12, Lions 20 | Routine hold | whole, 86 characters | 3 |
| 2026-12-06 | Vikings 30, Panthers 17 | Routine hold | whole, 86 characters | 2 |
| 2026-12-12 | Stoke 1, West Brom 0 | Routine hold | none | 2 |
| 2026-12-12 | Preston 1, Boro 3 | Routine hold | none | 1 |
| 2026-12-12 | Portsmouth 0, Birmingham 1 | Routine hold | none | 1 |
| 2026-12-12 | Notts County 1, Plymouth 0 | Routine hold | none | 1 |
| 2026-12-12 | Burton Albion 2, Reading 5 | Routine hold | none | 1 |
| 2026-12-12 | PSG 2, Paris FC 0 | Routine hold | none | 1 |
| 2026-12-12 | Lecce 0, Sassuolo 1 | Routine hold | none | 1 |

5 games print a whole quoted line, 7 print none, 0 print a cut one: the same split the relay's reading gave. At the phone size the
block runs from 14 to 376 of 390 pixels in all 12, and the page scrolls sideways in none.

**A 4-game sample (Rennes v Brest, Falcons v Lions, Stoke v West Brom, Lecce v Sassuolo) at 360x740, 820x1180 and 1440x1000:
12 of 12 page loads PASS**, to 19:19:20 UTC. Record `outbox/tonight-archive-brief-probe-chromium-four-other-sizes.json`. This is a
sample: the other 8 games were not opened at these three sizes.

One picture is kept per screen size (the first game with a whole quoted line): five PNG files, 1.4 MB in all with the records.

**The deployed version changed during the reading.** The first record names `bc2a2f0`, the second `3be8d00`. The hourly deploy
run `53019253076` had waited in the queue since 18:43 UTC behind the mutation run's jobs and finished at 19:17:58 UTC. The two
commits differ only under `outbox/` and `docs/` (`git diff --stat bc2a2f0 3be8d00` is empty outside them), so both readings are of
the same page code.

## Broken on purpose (Rule 90)

Eight breaks, each on Rennes v Brest at the phone size, 19:19:20 to 19:20:58 UTC. A break run exits 0 only when the break was
applied, the reading was FAIL, and the reading named that break's own reason. **8 of 8 were caught for their own reason**
(`outbox/tonight-archive-brief-probe-chromium-one-broken-on-purpose.out`, one record each):

| Break | What is done | The reason the run must give |
|---|---|---|
| cut | the page's brief request is answered with the quote cut to "R." | the quoted line stops at a lone capital, or is empty |
| drop | it is answered with the last sentence removed; the page is compared with the unaltered answer | the sentences drawn are not the sentences served |
| refuse | it is answered 503, and the relay is not asked | the relay answered 503 |
| twice | the brief is asked for a second time from the page | the page asked for the brief 2 times |
| overflow | the drawn block is made 2000 px wide | the block runs off the side of the screen |
| nowrap | the sentences are stopped from wrapping | a sentence runs out of the block |
| cover | a sheet is laid over the whole screen | the first sentence is covered or off screen |
| throw | the page raises an error | 1 page error(s) |

The probe's own logic: `--self-test` passes (19 verdict cases, 15 facts, 8 breaks each caught for its own reason, 4 break outcomes,
6 refused inputs), and 18 mutants of that logic are each caught by it, each anchor asserted unique and applied
(`outbox/tonight-archive-brief-probe-self-test-mutants-2026-12-31.py`, output beside it: 18 of 18).

## Errors made while building it, with cause and fix

1. The first version printed "whole" beside a quote it had just failed as cut. Cause: it counted any printed quote as a whole one.
   Fix: one definition (`quoteState`: none, whole or cut) used by the verdict, the reasons, the printed line and the counts.
2. The first version called a break caught whenever the run failed. Cause: it read only the exit status, so a failure for an
   unrelated reason would have looked like proof. Fix: the table of reasons above; a break that was not applied prints NOT APPLIED
   and exits 1 (seen with the cut break on Lecce v Sassuolo, which has no quoted line to cut).
3. The first version kept two pictures per size and one per break, about 4.1 MB for Chromium alone. Fix: one picture per size,
   none for a break.

The matrix was run three times before the final run as the script changed; every load passed each time. Only the final run's
records are committed, so the committed records come from the committed script. In all, about 175 loads of the public page were
made from this container, one at a time.

## What this does not prove

1. That a brief's statements are right. The probe compares the page with what the relay served, and nothing with the game.
2. Any browser but Chromium. Firefox and WebKit were not run: this container has Chromium only.
3. A real iPhone or iPad. A phone or tablet size here is an emulated screen (width, touch, pixel density) on a Linux machine.
4. The 8 games outside the sample at 360, 820 and 1440 pixels, or any game outside the 12.
5. The page's request to `statsapi.mlb.com` on a slate with baseball games (2026-09-19): the session's proxy refused that host. It
   raised no page error and no verdict reads it.

## Staged: WebKit and Firefox on a runner (Rule 74)

- **What is staged:** the same probe in WebKit (the engine Safari uses) at phone and tablet sizes for the 12 briefs and at three
  more sizes for the 4-game sample, in Firefox at 1000 px for the 12 and at phone and tablet sizes for the sample, and the eight
  breaks in each browser.
- **What blocks it:** the workflow must be on `main` before it can be dispatched, and this container cannot run those browsers.
- **What unblocks it:** this commit pushed, then one dispatch of `tonight-archive-brief-probe`.
- **How to read it:** the run commits `outbox/tonight-archive-brief-probe-webkit-twelve.json`, `-webkit-four-other-sizes.json`,
  `-firefox-twelve.json` and `-firefox-four-touch-sizes.json`. Each must say `"verdict": "PASS"`; the job fails if any does not,
  and the eight breaks in each browser must each print CAUGHT. `node -e 'for (const n of ["webkit-twelve","webkit-four-other-sizes","firefox-twelve","firefox-four-touch-sizes"]) { const r = JSON.parse(require("fs").readFileSync("outbox/tonight-archive-brief-probe-" + n + ".json", "utf8")); console.assert(r.verdict === "PASS", n, r.verdict, r.coverage) }'`

The probe is not in the confidence gate or the mutation table, like the other deployed-page probes
(`scripts/tonight-dossier-gio-probe.mjs`): its self-test runs in its own workflow.

## The first runner run failed, in the probe itself (run 53026402497)

Dispatched 19:35:36 UTC on `95c9c83`. It waited about 23 minutes for a runner (the mutation run had 19 shards running at 19:50)
and ran 19:58:22 to 20:00:53 UTC.

| step | result |
|---|---|
| the probe's self-test | pass |
| eight breaks in WebKit 27.2 | 8 of 8 CAUGHT, each for its own reason; the run committed the eight records (`fdb94f4`) |
| eight breaks in Firefox | the first one (cut) crashed; the other seven did not run |
| the four readings (WebKit 12 and 4, Firefox 12 and 4) | skipped: the job stops at its first failed step |

So **no WebKit or Firefox reading of the briefs exists yet**. This run covered 8 of 16 breaks and 0 of 4 readings.

- **The failure:** `SyntaxError: Unexpected token '(' ... is not valid JSON`, thrown where the cut break reads the relay's answer
  it has just fetched, before it alters it.
- **Cause:** the cut and drop breaks fetch the relay's answer themselves (Playwright's `route.fetch`) and hand the page an altered
  copy. For Firefox that copy came back as a zstd frame, not decoded: the bytes the error printed are `(`, one that is not text,
  `/`, one that is not text, and zstd's magic number is 28 B5 2F FD. In WebKit and in Chromium the same two breaks read their
  copy (`-webkit-one-broken-cut.json`, `-webkit-one-broken-drop.json`, and the Chromium breaks above).
- **Not observed:** the Accept-Encoding header Firefox sent, and the answer's Content-Encoding header. That Firefox offered zstd
  is an inference from the answer.
- **The mistake is mine:** the break path had only ever run in Chromium before the dispatch. The readings do not use that path
  (the browser decodes the page's own request), so the crash says nothing about how the briefs read in Firefox.
- **Fix:** the copy asks for gzip, deflate or br only (`decodableEncoding` in the probe). The page's own request is untouched.
- **The fix, broken on purpose:** two self-test rows (17 facts, was 15). With the override removed in a copy of the script, the
  self-test printed `FAIL the break path never asks for zstd: got "gzip, deflate, br, zstd", want "gzip, deflate, br"` and
  exited 1.
- **What the self-test does not cover:** that the break path uses the helper. That wiring is proven by the runner's Firefox
  breaks, which were red without it in run 53026402497 and must be green with it.
- **Read here with the fix:** the two breaks that use the changed path, cut and drop, at phone size in Chromium 158: both
  CAUGHT, each for its own reason (`outbox/tonight-archive-brief-probe-chromium-fixcheck-broken-cut.json` at 20:03:50 UTC and
  `-chromium-fixcheck-broken-drop.json` at 20:06:43 UTC). That is 2 of 2 changed-path breaks in the one browser this container
  has. Firefox is proven only by the next runner run.
- **Unblocked when (Rule 74):** this commit is on `main` and `tonight-archive-brief-probe` is dispatched again. Read it as in the
  section above; the eight Firefox breaks must each print CAUGHT.

## The second runner run: every reading passed (run 53031909961)

Dispatched 20:17:00 UTC on `22d17bb`, ran 20:18:45 to 20:29:08 UTC, success. The run committed its records as `a5fcb42`.

| record | browser | games and sizes | page loads | pass | whole quoted line | no quoted line | cut | scrolls sideways |
|---|---|---|---|---|---|---|---|---|
| `-webkit-twelve.json` | WebKit 27.2 | 12 games at phone 390 and tablet 820 | 24 | 24 | 10 | 14 | 0 | 0 |
| `-webkit-four-other-sizes.json` | WebKit 27.2 | 4 games at 360, 1000 and 1440 | 12 | 12 | 6 | 6 | 0 | 0 |
| `-firefox-twelve.json` | Firefox 159.0 | 12 games at desktop 1000 | 12 | 12 | 5 | 7 | 0 | 0 |
| `-firefox-four-touch-sizes.json` | Firefox 159.0 | 4 games at phone 390 and tablet 820 | 8 | 8 | 4 | 4 | 0 | 0 |

**56 of 56 page loads pass.** Game by game, the 12 read the same in WebKit, Firefox and Chromium: 5 print the whole quoted
sentence and 7 print none, at every size read (0 games differ between browsers or between sizes).

- **Breaks:** 16 of 16 CAUGHT, each for its own reason: 8 in WebKit and 8 in Firefox. The Firefox cut and drop are among them;
  cut is the one that crashed before the fix, and drop uses the same path.
- **The step named "The readings decide the job" shows as skipped.** Its condition runs it only when a reading did not pass, so
  skipped is the passing state. The four verdicts were also read from the committed records with the command in the Staged
  section: no assertion fired.
- **Two page versions were read.** The page repo deployed the fix commit while the run was going (deploy run 53033134720,
  20:26:15 to 20:27:54 UTC), so the WebKit records say `fdb94f4` and the Firefox records say `22d17bb`. Four files differ between
  those commits: this record, the two fix-check records and the probe. None is part of the page, so both browsers read a page
  built from the same source. The public page's `version.txt` read `22d17bb` at 20:30:05 UTC.
- **This closes** the Staged section and item 2 of "What this does not prove".
- **Still not proven:** Safari itself, or a real iPhone or iPad (WebKit here is the engine, on a Linux runner, at emulated
  sizes); the 8 games outside the sample at the sizes where only the sample was read; any game outside the 12; that a brief's
  statements are right.

## The gate

`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, with this commit's files staged, 19:25:24 to
19:34:30 UTC: **15 of 15 rows PASS** (mode full, HEAD `3be8d00`, the uncommitted changes scored). The session doc gained this
section after the run; nothing else changed between the run and the commit. The gate does not run the new probe: its readings
are the records above.

Second run, for the probe fix: the same command with the fix's four files staged, 20:07:04 to 20:16:15 UTC: **15 of 15 rows
PASS** (mode full, HEAD `fdb94f4`, the uncommitted changes scored). This paragraph and one sentence above (what the self-test
does not cover) were added after the run; nothing else changed between the run and the commit.

Third run, for the record of the second runner run: the same command with this record staged, 20:30:51 to 20:39:43 UTC:
**15 of 15 rows PASS** (mode full, HEAD `a5fcb42`, the uncommitted changes scored). This paragraph was added after the run;
nothing else changed between the run and the commit.
