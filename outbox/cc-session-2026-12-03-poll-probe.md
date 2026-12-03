# 2026-12-03: a probe for the second half of the CBB STAGED item (does the deployed page's own poll update a live card's score?)

**Result.** `scripts/tonight-poll-probe.mjs` and `.github/workflows/tonight-poll-probe.yml` (dispatch only) read the DEPLOYED page's CBB cards twice, with no reload and no input between the reads, count the board requests the page itself made in between, and name one of eight verdicts. Only `PASS` exits 0. The logic is proven by a 32-check self-test and a break harness (25 of 25 mutations caught, each by the check that guards the property); the browser half is proven against a local fake page on five behaviours. **The first run on the deployed page was `PASS`** (run 47012112339, probed 01:30:48Z, site version `c42d051`): 23 CBB cards in play at the first read, 17 of them with a different score 135 s later, 2 of 2 board requests in the window answered 200, no reload, no page error.

## Why this and not another CC-CMD (BUILD-ON-A)

Searched by content before building: `ls docs` lists daylight-broadsheet, chrome-and-card-cleanup, efl-streaming-listings, cbb-attention-and-comeback, cbb-team-colours and mutation-compiler-crash-evidence; none covers a deployed-page poll probe. The only text that asks for it is the STAGED item in `outbox/cc-session-2026-12-02-cbb.md` ("a live CBB card on the deployed page ... done = a card whose live text names H1, H2 or OT as the relay sent it, and the live poll updating the score"). `tonight-slate-probe` settled the first half on 2026-12-03 (run 47008934412) and cannot settle the second: it reads once, 4 s after the load, and the page's poll ticks once a minute.

## Premises, each with the one command that would refute it (Rule 100)

| Premise | Command | Result |
|---|---|---|
| A card carries its game id as `data-game-id` | `grep -n "data-game-id" src/*.fs` | `src/Scoreboard.fs:905`, `card.setAttribute("data-game-id", game.Id)` |
| The poll asks `/v2/games?sport=cbb&date=<ET day>` | `sed -n` of `LiveFeed.feedPath` | `sprintf "/v2/games?sport=%s&date=%s" sportKey etDay` |
| The period is a literal the probe can read, and it is 60 s | `grep -n -B1 "^let LivePollMs" src/LiveScore.fs` | `[<Literal>]` then `let LivePollMs = 60000` (and `LivePollTimeoutMs = 90000` beside it, which the reader must not take for the period: a self-test case) |
| The score is `%d` en dash `%d` | a regex over `src/Scoreboard.fs` | separator U+2013 |
| A card in play says `H1`, `H2` or `OT` in `.desk-card__live` | `tonight-slate-probe` run 47008934412, site version `c42d051` | 18 `liveLabelCards` of 37; sample `H2 5:08`, `Half time` |
| **My plan to put the self-test in `verify.yml`, "mirroring tonight-deployed-probe"** | `grep -n "deployed-probe" .github/workflows/verify.yml` | **Refuted.** `tonight-deployed-probe --self-test` is not in `verify.yml`: it is in the gate's `harness-self-tests` row and in the probe's own workflow. This probe does the same, and `verify.yml` is untouched. |

## What the probe does

The page ticks once at load and then every `LiveScore.LivePollMs`, while the tab is visible and a CBB card is inside its live window, and merges the answer with `CardHandle.MergeReading`. The probe loads `?date=<New York day>`, waits up to 20 s for a CBB card to say it is in play (so the first read comes after the first answer was merged), reads every card in `.sport-group[data-sport="CBB"]` (id, score, status, live note), waits the watch (default two periods and 15 s, 135 s; the probe refuses less than one period and 30 s, and reads the period from `src/LiveScore.fs`, throwing when the literal is not there), reads again, and counts the page's `/v2/games` responses with their status and time.

| verdict | meaning | exit |
|---|---|---|
| `PASS` | no reload; a card in play at the first read; a `sport=cbb` request inside the window answered 200; and a card in play at the first read shows a different score (digits, en dash, digits) at the second | 0 |
| `RELOADED` | the main frame navigated between the reads (also a missing count) | 1 |
| `NO-CBB-CARDS` | no CBB card drawn at the first read | 1 |
| `NO-LIVE-CARDS` | cards drawn, none says H1, H2 or an overtime period | 1 |
| `NO-REQUEST` | cards in play, the page asked for nothing in the window, nothing changed | 1 |
| `NO-ANSWER` | the page asked, nothing came back 200 (the statuses are in the manifest), nothing changed | 1 |
| `CHANGED-WITHOUT-ANSWER` | something changed with no 200 answer in the window: then the poll did not do it | 1 |
| `NO-SCORE-CHANGE` | answered, and every score stayed (a moving clock alone is not the update the STAGED item names) | 1 |

Cards are matched by id, never by position. Requests before the first read and after the second do not count. The manifest, `outbox/tonight-poll-probe-latest.json`, holds the verdict, the counts, each change with both values, the page's board requests (all sports, then the `sport=cbb` ones the verdict used), the two reads whole, the failed requests and the page errors, and a coverage line (Rule 91).

## Proof (Rules 89, 90, 91)

- **`node scripts/tonight-poll-probe.mjs --self-test`: 32 checks, ok.** Cases: the PASS case; clock moved with scores unchanged; nothing in play; a card at half time at the first read that changed by the second (does not count); no cards; nothing asked; a 500; only 304s; a change with a request only before the first read, only a 304, only after the second (none counts), and a request at exactly the second read (counts); a reload, and a missing reload count; the second read in another order (matched by id); a card gone at the second read; a score replaced by `live score unavailable`; a score with `(live)` after it; a malformed read (reported by name, not as a verdict); an overtime card; the counts and the change list; the exit mapping over every verdict; every verdict the function can return is named; the period read from a literal, not the timeout literal, an error when absent, present in the real `src/LiveScore.fs`; the two watch bounds; and that `main` exits through `exitCodeOf`. It ends with the deliberately wrong expectation (`MUST-FAIL`), which must be refused.
- **Break harness, 25 of 25 mutations caught, each by the check that guards the property** (a one-off in the session scratchpad, not committed: it applies each break to a COPY of the probe, requires the anchor to occur exactly once and the self-test to exit non-zero and to name the guarding check, and confirms the unmutated copy passes). Breaks: any status counted as answered; the window losing either end; the score test dropped, reversed or unanchored; cards matched by position; every card counted as in play; each of the five early verdict returns removed one at a time; the second read compared with the first; the vanished-card filter removed; the overtime label dropped; the exit code always 0 and a non-pass exiting 0; `main` exiting 0 whatever the verdict; the period read as a default and as the timeout literal; both watch bounds; the self-test helper rethrowing. **The first run caught 23 of 25.** The two misses were real: an unanchored score pattern (no case carried a score with anything around it) and the self-test's own catch (no case made the function throw). A case was added for each and the re-run caught 25 of 25.
- **The browser half against a local fake page, 5 of 5 behaviours** (a one-off: `observe` and `judgePoll` against a local HTTP server, a 2 s poll and a 7 s watch, Chromium from `/opt/pw-browsers/chromium`): `pass` (the score moves with every answer): `PASS`, exit 0, 3 of 3 requests in the window answered 200, 3 of 3 cards changed; `same` (polls, the answer never changes): `NO-SCORE-CHANGE`, exit 1; `static` (cards say they are in play, nothing is asked): `NO-REQUEST`, exit 1; `localtick` (a local timer moves the score, no request): `CHANGED-WITHOUT-ANSWER`, exit 1; `reload` (the page reloads itself): `RELOADED`, exit 1. The fake is not the field-tonight page: it proves the probe's mechanics (the response capture, the two reads, the window, the reload count), not the claim about the page.
- **The workflow:** parsed as YAML (one trigger, `workflow_dispatch`, inputs `watch` and `date`; eight steps); its argument-building shell run under `bash -e` for the four input combinations (`[]`, `--watch 150`, `--date 2026-12-02`, both). Inputs go through `env`, not into the script text.
- **The gate:** `harness-self-tests` also runs the probe's self-test (the row's command, one added item).

**Not covered (Rule 91):** the real page and the real relay until the run below; a second pair of reads; any other sport's poll; the BSD tennis and soccer feeds; a card outside the drawn conference set; a hidden tab (the page asks nothing then, by design). `verify.yml` does not run this self-test (see the premise table).

## Verify on the deployed page (Rule 74)

- **Done 2026-12-03.** The done condition was `outbox/tonight-poll-probe-latest.json` with `verdict` `PASS`, read from the runner's commit, with `counts.answered200 >= 1` and `counts.scoreChanged >= 1`. It read `PASS`, `answered200` 2, `scoreChanged` 17 (below).
- **To repeat it:** the probe only means something while a CBB card is in play (a CBB slate runs about 19:00 to midnight Eastern); outside that it says `NO-LIVE-CARDS` and exits 1, which is the honest answer rather than a failure of the page.
- **Command:** `gh workflow run tonight-poll-probe.yml` (inputs optional), then `git show origin/main:outbox/tonight-poll-probe-latest.json | node -e 'const j=JSON.parse(require("fs").readFileSync(0,"utf8")); console.log(j.verdict, JSON.stringify(j.counts))'`.

## The first run on the deployed page

`tonight-poll-probe` run 47012112339 (workflow_dispatch, 01:30:27Z to 01:33:26Z, success), manifest `outbox/tonight-poll-probe-latest.json` at the runner's commit `a9c9c15`, read back from `origin/main` (not from the job's green tick):

| field | value |
|---|---|
| `verdict` | `PASS` |
| `siteVersion` | `c42d051a9d014e4e31d5fb18ef06ba6f5eb604bc` |
| `date`, `pollMs` | `2026-12-02`, 60000 (read from `src/LiveScore.fs`) |
| watch asked, measured | 135000 ms, 135009 ms |
| `counts` | cards 37; in play at the first read 23; matched at the second 23; **score changed 17**; clock changed 20; requests in the window 2; **answered 200: 2**; reloads 0 |
| page's `sport=cbb` requests (ms from the first read, status) | -14701 (200), -14530 (200), +45620 (200), +105517 (200) |
| `pageErrors`, `failedBoardRequests` | none, none |
| board requests for other sports | the page also requested the `nba`, `nhl` and `mls` boards (all sports are in the manifest's `allBoardRequests`; only the `sport=cbb` ones feed the verdict) |

The two requests inside the window are 59.9 s apart and the first of them is about 60 s after the requests made at the load: the page's timer, as `LiveScore.LivePollMs` sets it. Examples from `changes`: one card 63–75 with the note `H2 0:45` became 66–77 with `H2 0:27`; another 41–47 `H2 11:07` became 43–48 `H2 10:01`. A card can show a moved clock and the same score (52–75, `H2 7:04` to `H2 7:03`), which is why the verdict asks for a score.

**What this shows, and what it does not (Rule 91).** One pair of reads, in one run, on one evening: on the deployed page, with nobody touching it, the page's own 60 s poll updated the score of 17 of 23 CBB cards that were in play. It does not show the poll for any other sport (the NBA, NHL and MLS requests were observed, their cards were not read), the BSD feeds, a hidden tab, or a card outside the conference set.

**RESULT:** `83ad123` (the probe, its workflow, the gate row, this entry): `verify` #47012104602 success (push, 01:30:24Z to 01:33:46Z), then `deploy` #47012589101 success (workflow_run at the tip `a9c9c15`, 01:33:49Z to 01:35:00Z). Both read from the Actions API on 2026-12-03. The probe's first run is the section above. The STAGED item it closes is the second half of the live-card item in `outbox/cc-session-2026-12-02-cbb.md`, updated in the same docs commit as this line.
