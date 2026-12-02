# Session 2026-12-02 (evening): the slate probe reports each CBB card's live note

**What:** `scripts/tonight-slate-probe.mjs`'s `page.cbb` gains `liveCards` (for each CBB card with a live note: its score, status and live text) and `liveLabelCards` (how many cards' live note names `H1`, `H2` or `OT`). The selectors are the ones the page itself writes: `.desk-card__score`, `.desk-card__status` and `.desk-card__live` (`src/Scoreboard.fs`, the `stateNode "desk-card__live"` a card of a feed sport carries, whose text is `LiveScore.liveNoteFor`).

**Why:** the college basketball session left one item STAGED: a LIVE CBB card on the deployed page (`outbox/cc-session-2026-12-02-cbb.md`, "NOT verified"). Rule 89: a verification names the artifact that proves it. Until now the probe counted cards and read their values lines but said nothing about a live one, so tonight's reminder had no artifact to read.

**Verified here:** `node --check`; the selectors read from the source above. The probe runs on a runner against the deployed page (the sandbox reaches neither workers.dev nor ESPN): it was dispatched after this commit deployed, and with no CBB game live its artifact must show `liveCards` and `liveLabelCards` present (an empty list and 0), which proves the code path runs and does not crash, not the live content.

**NOT verified (STAGED, Rule 74):** the live content. Blocked by: no CBB game was live at the check. Unblocked when: a game is in play (tonight, 7 to 11 PM ET). Verify: dispatch `tonight-slate-probe.yml` while a game is live, pull, and read `outbox/tonight-slate-probe-latest.json`: done = `page.cbb.liveLabelCards` is at least 1 and a `liveCards` entry's `live` text names `H1`, `H2` or `OT` as the relay sent it.
