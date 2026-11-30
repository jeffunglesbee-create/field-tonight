# Session 2026-11-30: README.md rewritten (handoff task 5)

The README still said `Status: scaffold`, that the page served no data, and that deploy waited on `CLOUDFLARE_API_TOKEN`. All three were false: the page serves the slate, the token was set on 2026-11-27 and deploys are green.

**Rewritten from what was measured, not remembered.** Probed for this entry: the list of workflows and scripts (`ls`), the npm scripts (`package.json`), the section mounts in `site/index.html` (`grep id=`), the suite count (`node build/VerifyMain.js`: 575/575), the table size (284 entries, 197 copied and 87 written here), the SDK and Node versions (`verify.yml`: .NET 10, Node 22), the timer and socket claims (`src/*.fs`: one `setInterval` at 60 s in `Program.fs`; no `WebSocket` or `EventSource` outside a fixture string), and that every file path the README names exists (15 checked, 0 missing). One sentence was corrected after that probe: the first draft said "no timer that outlives the tab's visibility rules", which is vaguer than what is true.

**The README says what is NOT covered**, taken from the session records: Chromium only; the render check at 1000 px plus 390, 360 and 320 px for sideways scroll only; the relay mocked from captures; weather and the MLB schedule unmocked; a partial mutation table; mutation entries without `caughtBy`.

**Not verified:** that the commands in the README's code block work from a fresh clone (only `node build/VerifyMain.js`, `node scripts/render-check.mjs` and `node scripts/confidence.mjs` were run in this session; `npm ci` was last run earlier today).
