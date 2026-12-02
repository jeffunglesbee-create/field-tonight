# CC-CMD-2026-12-02 — College basketball team colours (field-tonight, with one additive relay field)

**Status:** READY TO BUILD, NOT BUILT. Filed 2026-12-02 as the second CC-CMD that CC-CMD-2026-12-02-cbb-client-step-2 (field-relay-nba `docs/`) requires for what it deferred (Rule 87.4): the CBB cards ship untinted.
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
