# CC-CMD-2026-12-02 — College basketball team colours (field-tonight, with one additive relay field)

**Status:** PARTLY BUILT 2026-12-06 (see "Status addendum 2026-12-06" at the end: relay and client built, task 0 and the live reads not done). Filed 2026-12-02 as the second CC-CMD that CC-CMD-2026-12-02-cbb-client-step-2 (field-relay-nba `docs/`) requires for what it deferred (Rule 87.4): the CBB cards ship untinted.
**Targets:** `jeffunglesbee-create/field-relay-nba` (`adaptESPNBasketball`, cbb sides only) then `jeffunglesbee-create/field-tonight` (`Cbb.fs`, `Scoreboard.fs`, the tint code). Relay first, client second (ATOMIC-A).
**Governance:** both repos' CLAUDE.md; BUILD-ON-A (nothing here undoes a ruling; the owner's 2026-12-02 plan lists "team colours beyond the existing NCAAF table" as deferred, and this is that item).

## 1. What is true now (measured 2026-12-02)

| Claim | Evidence |
|---|---|
| A CBB card has no tint. | `TeamColours.tryTint "CBB" <school>` has no rows: the table is keyed by (league label, club), and no rows are filed under "CBB". `registryOf` maps only the three EFL leagues to another registry. |
| The CFB registry is NOT a safe substitute. | It is keyed by NAME only, no ESPN id, so a CBB short name ("Miami", "Georgia", "LSU N Orleans") cannot be shown to be the SAME school as the CFB row of that spelling. A wrong tint is a misattribution, which is worse than none (the table's own comment: "None is the honest answer for a spelling this table has never seen"). |
| ESPN sends each team's colours on the event itself. | The real raw event (field-relay-nba `outbox/cbb-source-probe-20261202T153420Z.json`, `espnRaw.canceled`): `team: { id: "156", color: "005ca9", alternateColor: "6cadde", ... }` for Creighton. Present on the one raw competitor kept whole; its presence on every side of a board is NOT measured. |

## 2. Recommendation (the correct route, not the quick one)

The relay forwards ESPN's own `color` and `alternateColor` per cbb side, as sent (a neutral vendor's brand hex, no computation), next to `teamId`. The page tints a CBB card through the same `Palette.teamTint` path every other card uses, from those two hexes. One source (ESPN's board), keyed by the event, so there is no registry of 365 schools to keep and no name to mismatch.

## 3. Tasks (each its own artifact; Rules 87 and 89)

0. **Probe block, first.** On a runner (the sandbox reaches neither host): read ESPN's Division I board for a day with games (`.../mens-college-basketball/scoreboard?dates=YYYYMMDD&groups=50&limit=400`) and count, over every competitor, how many carry `team.color` and `team.alternateColor` as 6-hex strings, and how many do not. Artifact: a committed `outbox/cbb-colours-probe-*.json` with the counts and the names of any side without one (names only, no other ESPN data). If fewer than 95% of sides carry `color`, stop and write the finding into this document: the recommendation then needs a different source.
1. **Relay.** In `adaptESPNBasketball` add `color` and `alternateColor` to a cbb side (cbb only, like `teamId`; null when ESPN omits it; a value that is not 6 hex digits is null, never passed on). Update `CONTRACTS.md`, the check (`scripts/check-cbbd-proxy.mjs`: against the five real events' own values, the synthetic missing and malformed cases, and the other three sports without the keys) and its mutants, the live verifier (`cbb-live-verify.mjs`: the hex shape on every side) with its mutants. Deploy; read the deployed board.
2. **Client.** Decode both fields in `Cbb.fs` (strict: 6 hex digits or absent), and give a CBB card its tint from them through `Palette.teamTint`. Suite rows with counterexamples, mutation entries, a render-check section: a tinted CBB card, an untinted one when the field is null, no tint invented from a name. Contrast: the existing check that every tint is legible on its surface must cover the CBB cards.
3. **Outbox manifest last:** commits, deploy run ids, the probe artifact, the done-condition output.

## 4. Done condition (an artifact, not "looks right")

`node scripts/render-check.mjs` has a section whose checks (a) find at least one CBB card with a `[data-tint-light]` descendant computed from ESPN's hex and (b) find a CBB card whose side has a null colour with NO tint; and the deployed page's `tonight-deployed-probe` reads a CBB card's tint from the live relay and prints it. Both outputs are in the manifest.

## 5. Not decided here

Whether a CBB side should ever be tinted when ESPN's two hexes fail the palette's legibility rule (it is then untinted, as any other card is). The owner's "team colours" ask was not specific about basketball-only schools: this document answers it with ESPN's own data and says so; the owner can overrule by naming a registry.

## Status addendum 2026-12-06 (BUILD-ON-A: added here, not filed again)

What exists, measured on the commits named, and what does not.

| Task | State | Evidence |
|---|---|---|
| 0 coverage probe, 95% of sides on a day's board | DONE 2026-12-07, BELOW THE BAR: see the addendum 2026-12-07. (Was: NOT DONE, held for the owner's word; the 10-side sample follows.) A sample only: the relay's capture of 2026-12-01 has 10 of 10 competitors in 5 events with both `team.color` and `team.alternateColor` as 6 hex digits. That is a sample of 10, not the slate probe the task names. | `field-relay-nba` `outbox/fixture-cbb-espn-live-2026-12-01.json` (read by script, 2026-12-06) |
| 1 relay, forward both fields, cbb only, null when absent or malformed | BUILT, `field-relay-nba` 2303ed6 (`adaptESPNBasketball`, `validHex`), CONTRACTS.md section "FieldGame home/away `color` and `alternateColor`". Its check and mutants were MISSING until b98babac: `check-cbbd-proxy.mjs` V11 to V11d and V7i (508 to 513 assertions) and 15 mutants (413 to 428; the 15 run alone, 15 caught, 0 not applied). | commits above |
| 1 relay, live verifier hex shape (`cbb-live-verify.mjs`) | BUILT 2026-12-07, `field-relay-nba` 8584cacc and 0cc26e5d (see the addendum 2026-12-07). | |
| 2 client, decode and tint | BUILT, e86abb6 (`Cbb.fs` `hexColor6`, `sideColours`; `Scoreboard.fs` `teamsNode` through `Palette.choosePair`). The Suite rows e86abb6 added were weak and are replaced by enumerated-case rows (8 hex cases; the away side read; colour order); 9 mutations in `scripts/mutations.mjs` (`tonight-cbb-hex-*`, `tonight-cbb-colours-order-swapped`, `tonight-cbb-alternate-colour-unread`, `tonight-cbb-colour-reads-the-alternate-key`, `tonight-cbb-decode-swaps-home-and-away`), all CAUGHT on the named row. | `outbox/cc-session-2026-12-06-cbb-rule90-and-card-checks.md` |
| 2 client, render-check section | BUILT: two checks in section AH (a tinted CBB card: two names, away first and red, home second and blue, both themes; an untinted card when the board carries no colour). Each broken on purpose: swapping the sides turns the first red, hard-coding the colours turns the second red. The board body stays SYNTHETIC; Duke's `00539b` is the relay capture's own, Hartford's `bf1a2f` is invented. | same outbox entry |
| 2 client, "the existing legibility check covers the CBB cards" | NOT VERIFIED either way. `Palette.choosePair` applies `readsAsColour` and `distinguishable` in every theme, so a pair that fails is untinted; whether a separate all-tints legibility check enumerates CBB colours was not read. | |
| Done condition (b): `tonight-deployed-probe` prints a CBB card's tint from the live relay | BUILT and RUN 2026-12-07 (run 47727733679 printed 24 real CBB cards); the arm's grey-alternate rule was corrected after that run: see the addendum 2026-12-07. | |

## Status addendum 2026-12-07 (owner authorised the ESPN reads for the named workflows; BUILD-ON-A: added here, not filed again)

Owner, 2026-12-07: "run and read ESPN". Scoped to `cbb-live-verify` (relay), `tonight-slate-probe` and `tonight-deployed-probe` (this repo), and the Task 0 colours probe. Nothing else reads ESPN.

**Task 0 (measured 2026-12-07 on the board of 2026-12-06; method: `cbb-live-verify` v2-colours, `field-relay-nba` run 47727289634, ESPN mens-college-basketball scoreboard, `groups=50&limit=400`; artifact `field-relay-nba` `outbox/cbb-colours-probe-2026-12-06-20261207T011120Z.json`):** 82 sides on ESPN's board, 70 carry both `color` and `alternateColor` as six hex digits = **85.4%, below the 95% bar. The CC-CMD's own stop rule applies: the recommendation "ESPN's own colours" needs an owner decision.** One day, 82 sides: not a trend. The relay is right on every side measured (0 sides where its value is not ESPN's own lower-cased value, 0 off shape). The 12 sides without both: Southern Indiana Screaming Eagles, Le Moyne Dolphins, North Alabama Lions, Saint Peter's Peacocks, Quinnipiac Bobcats, Alice Lloyd Eagles, North Carolina Wesleyan Battling Bishops, William Peace Pacers, Maine Maritime Mariners, Calumet St. Joseph Crimson Wave, Medgar Evers Cougars, Life University Running Eagles. Whether each is inside the owner's 11-conference set was not checked (the first five look like Division I schools, the other seven do not; that is a reading of the names, not a probe).

**What the page does with a side that lacks colours (measured, deployed probe run 47727733679, 24 CBB cards on the 2026-12-06 board of 41 games):** 18 TINTED, 5 PLAIN, 1 flagged HUE-MISMATCH, 0 UNJOINED, 0 INVENTED, 0 LONE-TINT. The 1 was a false alarm of the probe, not of the page: Maryland @ Ohio State, where Ohio State's name is tinted from its near-grey ALTERNATE colour (`a8adb4`), and the probe judged a grey tint against the chromatic colour. Premise tested before the correction (Rule 100): `Palette.teamTint` never moves a tint across the 0.15 saturation line (0 of 1974 tints from 987 hexes crossed it), so a grey tint comes from a grey colour of that side. The arm now treats a near-grey tint as UNJUDGED when the side has a near-grey colour, and as HUE-MISMATCH when it has none; a chromatic tint must match a chromatic colour of its own side; a name chromatic in one theme and grey in the other is HUE-MISMATCH. 39 mutants, 39 caught. **Read after the fix (run 47729008614): CBB tints AGREE, 24 cards, 19 TINTED, 5 PLAIN, 0 HUE-MISMATCH.** Of the 5 PLAIN, three have a side the relay carries as `null/null`; two carry all four colours and `Palette.choosePair` returns `None` for them (probed): the documented rule, not a decode defect. Done condition (b) is met: the probe printed CBB cards' tints from the live relay (the first run, 47727733679, and this one).

**Task 1, live verifier:** built. `cbb-live-verify.mjs` reports the coverage (`sidesWithBothColours`, `percentWithBoth`, `bar`, `meetsBar`) and judges only the relay: it fails when a relay side is not ESPN's own value or when no side carries both. The bar is a fact about ESPN's data, so it is reported, not judged (a first version judged it and went red on a correct relay, run 47727289634).

**The decision this leaves to the owner:** keep ESPN's colours (a card whose side has no colours is plain, as the 5 PLAIN cards are), or choose another source for the schools ESPN lacks. The build does not depend on it: the client decodes whatever the relay sends.

## Status addendum 2026-12-08 (owner ruling; BUILD-ON-A: added here, not filed again)

**Owner, 2026-12-08: "We want teams colors (colours) to be displayed as much as possible."** This answers the decision the 2026-12-07 addendum left open ("keep ESPN's colours ... or choose another source for the schools ESPN lacks"): the answer is NOT to keep a plain card where a colour can be shown from a real source. It also widens the ask past CBB: it is stated for teams, so it covers every sport the page draws.

**Recommendations adopted (the owner's standing instruction is to go with the best recommendation and say what it is):**

1. **Measure before building.** The tint rules were measured on one sport (the CBB arm of `tonight-deployed-probe`); how much of the whole page is plain, and where, was a reading of the code. `scripts/tint-census.mjs` (workflow `tint-census.yml`) reads every card on the deployed page and writes `outbox/tint-census-latest.json`. It is a measurement with no PASS or FAIL about the page; it is red only when it read no card.
2. **Supply gaps first, rules second.** A plain card has one of two kinds of cause: the page was given no usable colour for a side (supply), or it was given colours and `Palette.choosePair` refused the pair (a legibility or distinguishability rule). The supply gaps are fixed from real sources. The rules are NOT relaxed under this ruling: `choosePair` exists because a name too close to the page's own text reads as unstyled, and a half-tinted card reads as emphasis (the screenshot finding recorded in `src/Palette.fs`). Whether "as much as possible" overrides them is the owner's to say; it is listed as such below, not assumed either way.
3. **No colour is written from memory.** A colour enters the page from the relay's vendor data or from a committed row with a recorded source. A school or club with no real source stays plain and is named as the residual.
4. **One source per sport (FALLBACK-CAP-A).** No chain of fallbacks is added to make a card tint.

**What is measured so far (2026-12-08; method: the relay's own `GET /v2/games?sport=cbb&date=2026-12-07` read through `probe_relay_route`, and `build/Desk.js` plus `build/TeamColours.js` read in node; no new ESPN request was made):**

- The 2026-12-07 CBB board: 20 games, of which the first 13 were returned before the tool truncated the body, so what follows covers those 13, not 20. Four sides carry `color: null` and `alternateColor: null`: Christendom (teamId 111180), York (NY) (122196), Warren Wilson (2684), Welch (111922). All four carry `cbbd: null` (the vendor ratings block has no team for them). Three more carry a primary of `000000` and no alternate: Southern Virginia, East Texas A&M, Mercyhurst. A black primary with no alternate cannot pass `readsAsColour` in the light theme, so those cards are plain by the legibility rule, not for want of data. Whether that is also true of the 7 remaining games' sides was not read.
- Sports the page draws with NO row in the committed colour table (`TeamColours.all`; `Desk.allSports` lists 33 sports, read by walking the compiled list): AFLW, CFL, CBB (served by the relay instead), UEFA Champions League Qualifying, UEFA Europa League Qualifying, UEFA Europa Conference League Qualifying, FA Cup, golf and PGA Tour (individuals, no team sides), IPL. Whether each of those draws a card tonight, and how many, is what the census reads.

**Not yet measured (named so they are not read as measured):** the share of two-sided cards tinted per sport on the deployed page (the census's first run); the cause of each plain card; whether any of the sports above could borrow a club's colours from a registry the same clubs already have (the page already does this for the three EFL leagues: `TeamColours.registryOf`), which is the lowest-risk supply fix and needs the club names the census records.

**Open for the owner:** (a) whether "as much as possible" overrides the two `Palette.choosePair` rules (a pair that is not legible or not distinguishable in every theme; both sides or neither). The recommendation is no. (b) For a CBB school ESPN carries no colour for, a source other than ESPN needs provenance and has a licensing question that is a human review under Rule 45; nothing is added from any such source until the owner names one.

### Results 2026-12-08 (the census, the cause of every plain card, the spelling census, what was built)

**The census (workflow `tint-census`, run 48081691867 on 21658d5, the deployed page, slate 2026-12-08; record `outbox/tint-census-latest.json`):** 75 cards in 6 sport sections, all two-sided. **63 TINTED = 84.0%, 12 PLAIN, 0 LONE-TINT, 0 MALFORMED.** Per sport (tinted of cards): CBB 31 of 36, EFL Trophy 9 of 10, NHL 9 of 10, UEFA Champions League 7 of 9, EFL Championship 6 of 8, NBA 1 of 2. One day, 75 cards: a measurement of that slate, not a rate. No AFLW, CFL, FA Cup or UEFA qualifying card was on it, so the sports with no registry rows were not exercised.

**Why each of the 12 is plain (method: CBB from the relay's own colours in `tonight-deployed-probe` run 48081975904, same slate; the others from `TeamColours.tryColours` and `Palette.choosePair` on the compiled build, under the card's section label):**

| Cause | Cards | Detail |
|---|---|---|
| SUPPLY (2) | Grace (CA) @ San Francisco | the relay carries `null/null` for Grace (CA): ESPN has no colours for it |
| | Man Utd v RB Leipzig (Champions League) | the archive spells it "Man Utd"; the table holds "Man United". See the alias, below |
| RULE: `choosePair` returns None although the colours exist (10) | Alabama @ Houston | `9e1b32` against `c8102e`, both alternates white |
| | Fairfield @ Providence | both sides black with a light grey alternate |
| | Saint Xavier @ Valparaiso | away `000000`, no alternate |
| | Long Beach St @ San José St | away `000000` with `f1f2f3` |
| | Bradford v Nottm Forest U21, Kraken @ Sharks, Napoli v Club Brugge, Swansea v Bolton, Wrexham v Charlton, Spurs @ Grizzlies | two reds, two blues, a navy and a teal, white and black primaries |

Which of the two rules (reads as a colour, tellable apart) refused each of the 10 was not separated. **So tonight the dominant cause is the legibility and distinguishability rules (10 of 12), not missing colours (2 of 12).**

**The spelling census (method: the archive D1 `field-archive`, `regular_season_games`, every home and away spelling since 2026-10-01 against `TeamColours.tryColours`; no ESPN request):** 658 (league, spelling) pairs. In the 19 leagues that have rows, 568 pairs, 4 with no colours: "Man Utd" in EPL and in the Champions League, "Montréal Canadiens" in NHL, and an NBA row "Lions" (not a club; left plain). In the 3 leagues with no rows at all: FA Cup 79 spellings, CFL 9, AFLW 2.

**Built: two spelling aliases (field-tonight `src/TeamColours.fs`, `spellingAliases`; evidence beside each row).** "Man Utd" (EPL and Champions League) resolves to the table's "Man United" and "Montréal Canadiens" (NHL) to "Montreal Canadiens". The archive wrote "Man United" until 2026-10-25 and "Man Utd" from 2026-10-31, so 6 EPL and 3 Champions League cards since then were plain for that reason alone; the evidence for identity is in the code comment (ESPN team id 360 on all three rows that carry one; the same event id read "Man Utd" in the archive and "Manchester United" in the relay's board). The lookup stays an exact match, an alias never crosses a league, and a check requires every alias target to exist. Suite: 7 rows, each with a counterexample; mutations: 8 entries, **8 of 8 CAUGHT** (the first draft of the cross-league row used NBA, where the table holds no Man United either, so removing the league condition would have passed it; the row now uses "Premier League", which holds Man United and has no alias).

**A premise that did not hold (Rule 100), so it was NOT built:** "map FA Cup onto the EFL club registry by spelling, as the three EFL leagues are mapped". Of the 79 FA Cup spellings, 48 equal a spelling in that registry. The archive's team ids, where present on both sides, test it: 31 of those 48 have an id in the FA Cup rows and in the EFL rows; **30 agree and one does not: "Plymouth" carries two ids in the FA Cup (307, the EFL club's, and 132948).** A name-keyed mapping would give another club Plymouth Argyle's colours: the misattribution this document's own section 1 rules out for CFB. 17 of the 48 have no id on one side, so they are unverified either way. FA Cup cards stay plain until a source keyed by team id exists.

**What stays plain, and what it would take (none of it built):**

1. **The 10 rule refusals (13% of tonight's cards).** Keep the rules (recommended), or add a colour mark that is not bound by text legibility (a swatch or edge on the card, which can show a black or white brand colour that a coloured NAME cannot). That is a design change to the card; it is the owner's call and needs a render check in both themes.
2. **FA Cup (79 spellings, 60 games since 2026-10-01), CFL (9), AFLW (2), CBB schools ESPN has no colours for.** The structural fix is a source keyed by team id: forward ESPN's `team.color`, `alternateColor` and `teamId` per side on the relay's other ESPN adapters, as `adaptESPNBasketball` does for CBB (no new ESPN request: the fields are on the payload the relay already reads). Whether ESPN carries colours for the non-league FA Cup clubs and for the CFL is UNMEASURED, and measuring it is an ESPN read outside the workflows named on 2026-12-07. Blocked on the owner naming one.
3. **The colour table itself** was generated 2026-09-02 (ESPN team endpoints, laboratory `generate-team-colours.yml`) and has not been regenerated since: the same ESPN-read question.
