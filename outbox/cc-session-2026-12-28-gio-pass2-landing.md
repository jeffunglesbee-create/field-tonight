# GIO pass 2 lands in field-tonight, on the relay's shot rule (2026-12-28)

Owner, 2026-12-28: "Release", then "Adapt to the parallel session, not the other way round". This lands the antigravity pass-2
half for this site (`origin/antigravity/gio-journalism-pass2`) and keeps `src/ArchiveBrief.fs` byte-identical to the laboratory's
(`cmp` says identical), which now follows the relay's shot rule (the laboratory's `outbox/cc-session-2026-12-28-gio-process-shot-rule.md`).

## Changed
- `src/GioJournalism.fs`, `src/DossierView.fs`: the pass-2 decoders for `teamCallbacks` and `actorMemory`. `DossierView.fs` draws `actorMemory` only
  (`grep -n -i callback src/DossierView.fs` finds no match); `TeamCallbacks` is decoded and read by one suite row and drawn nowhere on this page. Both
  carry a STAGED comment (Rule 63/74): the relay's pass 2 builds `teamCallbacks` from a team's earlier recap
  and always answers `actorMemory: []` (`/v2/gio/player` is unrouted). Read off the deployed route 2026-12-28 by the relay's
  post-deploy probe (deploy run 52316018179 succeeded; `outbox/gio-journalism-post-deploy-probe-2026-12-28.out` there): `actorMemory` is `[]` on every answer,
  and `teamCallbacks` held 1 to 2 entries on 11 of 14 answers (0 on the three August qualifying rounds). Unblocked when the relay builds the actor memory (field-relay-nba `docs/CC-CMD-2026-12-27-bsd-lineups-capture.md`).
- `src/ArchiveBrief.fs`: identical to the laboratory's. `processVsScoreboard` has no caller on this site (as before); the
  laboratory's 7 rows and 11 mutation entries cover the shared file. This site's suite does not run them, and says so here.
- `src/Suite.fs`: one row, `GioJournalism.fromString decodes optional Pass 2 teamCallbacks and actorMemory with clickable clause receipts`.
- `scripts/mutations.mjs`: 5 entries on that row (wrong key for each field, opponent set to the team, actor name set to the team,
  clauses dropped).

## Checked
- Adapted to the parallel session: its commit `cd50a26` ("a ball cleared off the line counts as on target": `SoccerMatch.fs`, a Suite
  row, a mutation entry, the record) landed on `main` while this was open and the first gate run said so (`no-session-overlap`, 3 files).
  The work was set aside, `main` fast-forwarded, the pass-2 merge redone on top, and my 5 entries appended after theirs. Nothing of theirs was reworked.
- Build: 0 warnings, 0 errors. Suite: 1546 of 1546 hold (1545 of 1545 before `cd50a26`'s row).
- Anchors: 1382 of 1382, 0 not exactly once.
- The 5 new mutations, run on the merged tree: 5 of 5 CAUGHT on the named row, tree restored clean.
- `outbox/mutation-latest.json`: the 5 new records merged with the record at `cd50a26` (1377 records) by `scripts/mutation-merge.mjs`. The result
  says "1382 of 1382, CAUGHT 1382". **Only 5 of those were run here;** the other 1377 are the previous record's verdicts
  (nothing they depend on changed: no table entry targets `ArchiveBrief.fs`, and the other two edited files differ by comments
  and the new decoders). A full run is `mutation-run.yml`.
- Gate: `PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, 15 of 15 rows, 100% (tree dirty, HEAD `cd50a26`), run after the merge of `cd50a26`.

## Not read, with its unblock criteria (Rule 74)
- **The dossier on the deployed page for a game that has a team callback.** Not opened in a browser here: `scripts/render-check.mjs` mocks the relay, and
  the live relay's `teamCallbacks` was read by the relay's probe, not through this page. Blocked by: no deployed-page probe opens a dossier. Unblocked when a
  finished game with an `espnEventId` is on the live slate and a probe clicks its card. Verify then: the dossier shows the callback clause that the relay's
  `brief.clauses` holds for that game (`curl "$RELAY/v2/gio/journalism?sport=epl&date=2026-12-27&event=<id>"`, a clause whose `role` is `callback`).
- **Drawing `teamCallbacks` as its own block.** Not built and not asked for. It is the structured form of what `brief.clauses` already carries as a callback clause;
  drawing it twice would repeat the sentence. Owner's call.
