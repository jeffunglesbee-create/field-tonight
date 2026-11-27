# Session 2026-11-27: test port, batch 1

**What:** four of the laboratory's `Suite.fs` groups moved here whole, with their data: "Live scores" (liveScore), "Live feed" (liveFeed), "Twin rows" (twinRows), "Live scores, other sports" (otherSports). Suite 20 -> 191 rows. They check `LiveScore.fs`, `LiveFeed.fs`, `Desk.fs`/`Scoreboard.fs` twin handling.

**Verified (commands run):**
- `npm run build` compiles; `node build/VerifyMain.js`: 191/191 (plus the harness's own `broken` self-test row, which is expected red by design).
- `dotnet build src/Tonight.fsproj --no-restore`: 0 F# or NuGet warnings.
- Mutations (Rule 90), each applied with a unique anchor, each restored:
  1. `LiveFeed.readingFor`: `when f.IsHalftime` -> `when not f.IsHalftime`: CAUGHT (2 rows).
  2. `LiveFeed.readingFor`: unread state word -> `NoReading`: CAUGHT (1 row).
  3. `LiveScore.isSettled`: drop `GameOver`: first run with only three groups ported was NOT caught (123/123); its row lives in "other sports". After porting that group: CAUGHT.
- Mutation 3 is the point of the record: a row ported without its neighbours can leave a function uncovered while the suite is green.

**Not verified:** the laboratory's mutation TABLE for these modules was not ported, so only the three hand mutations above show these rows can fail. Browser render check not run locally (sandbox Chromium); `verify` runs it.

**Still unported (suite groups):** zone, matchups, grading, units, game state, weather, stats, routing, team colours, tennis scorelines, tennis draws, lineups, lineup cards, card forecasts. Excluded on purpose (modules not shipped here): Tactical Lock, Flow, Gravity Well, Second Wind, BDB scout.
