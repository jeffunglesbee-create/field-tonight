# 2026-12-07: section 5 built, the broadcast classifier knows the sport (CC-CMD-2026-12-01-efl-streaming-listings, section 5)

BUILD-ON-A: this is section 5 of the open CC-CMD, and the question the owner delegated ("go with Claude's best recommendations, search commits to determine the correct answer"): which of two same-day rulings governs.

## Which ruling governs: the commits

Read with `git fetch --depth=600` and the pickaxe (`git log -S`), 2026-12-07:

| commit | when (UTC) | author | what |
|---|---|---|---|
| `2af52b9` | 2026-12-01 19:51:38 | Claude | `Scout.StreamingOnly`: Paramount+, Golazo and CBS Sports Golazo take no part in national/local, for EVERY sport. Built from the owner's three quoted sentences in `outbox/cc-session-2026-12-01-efl-part2-golazo.md` ("RESOLVED the same day"). |
| `fa740b1` | 2026-12-01 23:19:06 | the owner's own account (`jeffunglesbee-create`) | CC-CMD section 5, "Owner Ruling (2026-12-01): Sport-Aware Streaming vs. National Classification". |

Nothing after either touches the ruling: `git log -i --grep='sport-aware|streaming-only|national classification|StreamingOnly'` returns only those two commits and an unrelated Phase 5 commit, and no commit between `2af52b9` and today implemented section 5 (`Scout.broadcastOf` still took only `streams`).

**Section 5 governs, and it extends the interim ruling; it does not contradict it.** (1) It is the later commit, 3.5 hours after. (2) It says it "Settles the open conflict flagged in `src/Scout.fs:121-127`": `git show 2af52b9^:src/Scout.fs | sed -n 121,127p` is exactly the comment "that conflict is the owner's to settle", so it answers the question `2af52b9` was a stopgap for. (3) It is in the owner's commit, not a recording of a quote by a session. (4) It agrees with the owner's quoted principle ("all national games are streaming but not all streaming games are national") and goes further. Caveat, stated: its line references are to the file BEFORE `2af52b9`, so its author may have written it without seeing that commit; the two agree wherever they overlap and differ only where section 5 is explicit (below), and there it is the owner's word.

## What changed (one rule per sport class; any sport the ruling is silent on keeps its classification)

| | before (`2af52b9`) | after (section 5) |
|---|---|---|
| NFL, NBA, WNBA, MLB, NHL: Paramount+ | streaming-only | **national** |
| NFL, NBA, WNBA, MLB, NHL: Max | unrecognised | **national** |
| soccer (`IsSoccer`): Peacock, Apple TV, Apple TV+, Fandango, beIn Sports | national | **streaming-only** (discoverable) |
| soccer: ESPN+ | local | **streaming-only**, so a linear network beside it wins ("ESPN, ESPN+" was LOCAL, now national on ESPN) |
| soccer: Paramount+, Golazo, CBS Sports Golazo | streaming-only | unchanged |
| any other sport | | unchanged (Peacock national, ESPN+ local, Paramount+ streaming-only) |

Files: `src/Scout.fs` (`broadcastOf` and `gateBroadcast` take the `Sport`; `sportClass`, `streamingOnlyFor`, `nationalFor`), and the three call sites that already hold a game: `src/Editorial.fs`, `src/Scoreboard.fs` (`isNationalTv`, so `Edition.chooseLead` follows), `src/StatsView.fs`. `src/Suite.fs`: the existing rows' 5 `broadcastOf` calls and 1 `gateBroadcast` call now say `Sport.EPL` (the soccer they are about), the MNMT2 row says `Sport.NBA`; 8 new rows. Suite 1292 -> 1300. Two clauses I wrote first were dead code (a `localFor` filter, and the soccer list in `unmodelledOutlets`: every one of those outlets is already known) and were removed before the rows (Rule 63), each by checking the claim, not by reading.

Not built, and why: the CC-CMD's wording "pass `g.Sport` into the predicate" for `Scoreboard.isNationalTv` and `Edition.chooseLead` needed only the one call in `isNationalTv`; `Edition` reads that flag and has no classifier call of its own.

## Verified, and how

- Suite 1300/1300, exit 0, after `dotnet fable ... --outDir build`. Each new row carries a counterexample. Before the new rows the suite was already green at 1292 with the signature change, so no EXISTING row exercised any of the four behaviours that changed: that is why the 8 rows were needed.
- Eight new mutants, each CAUGHT on the named row (`node scripts/mutation-check.mjs --ids ...`, tree restored clean): `sport-pro-class-drops-nhl`, `sport-soccer-class-lost`, `sport-paramount-pro-streaming-only`, `sport-max-not-national`, `sport-peacock-national-in-soccer`, `sport-ignored`, `unmodelled-forgets-max`, `gate-ignores-sport`. STAGED, below.
- The 8 existing broadcast-classifier mutants (`mnmt2-local`, `paramount-not-streaming`, `golazo-not-streaming`, `streaming-counted-with-the-rest`, `streaming-only-disqualifies`, `cbs-sports-network-not-national`, `streaming-outlets-unmodelled`, `local-ignored-beside-streaming`) re-run against the new code: 8 of 8 CAUGHT.
- One existing table entry needed a repair, committed here: `tonight-scout-streaming-outlets-unmodelled`. Its anchor was the last line of a chain, and removing a clause moved the closing parenthesis, so `--anchors` reported it not-exactly-once. Same id, same claim; `find` and `replace` re-spelled for the new shape, re-run: CAUGHT on the same row.

## NOT verified (Rule 91: coverage)

COVERAGE: the classifier on every `(sport class, outlet)` pair the ruling names, in rows; 7 committed real `/context/date` files read for games whose class changes: **0** (the only affected-looking outlets there are `ESPN+` on CBB and `ESPN+, MSGSN` on the NHL, neither changed).
NOT exercised: the effect on the live page. No committed real slate holds a soccer game on Peacock, Apple TV, Fandango or beIn, or a US pro game on Paramount+ or Max, so how many cards change class, and which Scout picks and lead games shift, is unmeasured. The census slates (`outbox/efl-join-census-slates-efl.json`) are EFL rows with `streams` mostly null. The page in a browser. The 21 other `src/Scout.fs` mutants and the Scoreboard, Editorial and StatsView ones: their recorded verdicts predate this change and tomorrow's full run is their check (the 8 broadcast ones above were re-run).

## STAGED (STAGED-GATE-A): eight mutation entries

- **Staged:** the eight entries below for `scripts/mutations.mjs` (after `tonight-efl-relay-outlets-dropped`, with the others), each run locally above.
- **Blocked by:** the gate's `mutation-record` row, as for the other staged entries. The 2026-12-08 13:00 ET reminder (`trig_019yw5CQJ1Ank66TCyBuYBQ4`) adds all twenty (2 + 10 + 8) and dispatches ONE full `mutation-run.yml`.
- **Verify:** `node scripts/mutation-check.mjs --anchors` prints `checked 1159 of 1159 anchors: 0 not exactly once` (1139 + 20), and `node scripts/mutation-record-check.mjs` exits 0 after the record lands.

```json
 {
  "id": "tonight-scout-sport-pro-class-drops-nhl",
  "file": "src/Scout.fs",
  "claim": "the NHL is not one of the US major pro leagues",
  "find": "| Sport.NFL | Sport.NBA | Sport.WNBA | Sport.MLB | Sport.NHL -> UsMajorPro",
  "replace": "| Sport.NFL | Sport.NBA | Sport.WNBA | Sport.MLB -> UsMajorPro",
  "caughtBy": "in the US major pro leagues (NFL, NBA, WNBA, MLB, NHL) Paramount+",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-soccer-class-lost",
  "file": "src/Scout.fs",
  "claim": "no sport is soccer",
  "find": "| _ when (sportMeta sport).IsSoccer -> Soccer",
  "replace": "| _ when false -> Soccer",
  "caughtBy": "in all soccer Peacock",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-paramount-pro-streaming-only",
  "file": "src/Scout.fs",
  "claim": "Paramount+ is streaming-only in the US major pro leagues too",
  "find": "| UsMajorPro -> streamingOnlyOutlets |> List.filter (fun o -> o <> \"Paramount+\")",
  "replace": "| UsMajorPro -> streamingOnlyOutlets",
  "caughtBy": "Paramount+ is a national streaming package",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-max-not-national",
  "file": "src/Scout.fs",
  "claim": "Max is not a national streaming package in the US major pro leagues",
  "find": "| UsMajorPro -> nationalOutlets @ usProStreamingNational",
  "replace": "| UsMajorPro -> nationalOutlets @ [ \"Paramount+\" ]",
  "caughtBy": "Max is a national streaming package",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-peacock-national-in-soccer",
  "file": "src/Scout.fs",
  "claim": "Peacock is national in soccer",
  "find": "let private soccerStreamingOnly = [ \"Peacock\"; \"Apple TV\";",
  "replace": "let private soccerStreamingOnly = [ \"Apple TV\";",
  "caughtBy": "in all soccer Peacock",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-ignored",
  "file": "src/Scout.fs",
  "claim": "the classifier ignores the sport it is given and classifies every game as soccer",
  "find": "let streamingOnly, national = streamingOnlyFor sport, nationalFor sport",
  "replace": "let streamingOnly, national = streamingOnlyFor Sport.EPL, nationalFor Sport.EPL",
  "caughtBy": "in the US major pro leagues (NFL, NBA, WNBA, MLB, NHL) Paramount+",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-unmodelled-forgets-max",
  "file": "src/Scout.fs",
  "claim": "the sentinel names Max as an unmodelled outlet",
  "find": "&& not (usProStreamingNational |> List.exists ((=) o)))",
  "replace": "&& true)",
  "caughtBy": "Max and the soccer streaming outlets are modelled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-gate-ignores-sport",
  "file": "src/Scout.fs",
  "claim": "Gate 0 classifies every game as soccer",
  "find": "        match broadcastOf sport streams with",
  "replace": "        match broadcastOf Sport.EPL streams with",
  "caughtBy": "the sport reaches Scout's Gate 0",
  "origin": "field-tonight"
 },
```
