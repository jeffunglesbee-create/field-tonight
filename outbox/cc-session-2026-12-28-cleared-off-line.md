# 2026-12-28: a ball cleared off the line counts as on target

Owner: "Yes to all" to changing the two shot leftovers. This is the field-tonight half.

## Change

`src/SoccerMatch.fs`: the BSD shot type `blocked-off-line` has its own outcome, `ClearedOffLine`, which `isOnTarget` counts. Before, it
decoded as `Other "blocked-off-line"`, so it was not on target and no outcome row listed it. The relay's shot definition
(`field-relay-nba` `src/shot-figures.js`) already counts it.

## Evidence

- Relay record `outbox/cc-session-2026-12-27-shot-definition.md`: ESPN against BSD on 38 soccer matches, on target 76 of 76 counting
  `blocked-off-line`, 63 of 76 without. Read from that record, not measured again here.
- The new suite row uses a captured shot of that type (the relay's `outbox/fixture-bsd-process-cases-2026-12-27.json`). It failed
  before the change and passes after it: 1545 of 1545.
- Mutation `cleared-off-the-line-not-on-target`: CAUGHT. Anchors: 1377 of 1377, each exactly once.

## Not verified

- Not seen on a live match or on the deployed page.
- The full mutation table was not run.

## Recorded run

The 3 mutations on `src/SoccerMatch.fs` were run again and caught; `outbox/mutation-latest.json` holds 1377 of 1377, 1374 of them
carried from the earlier run.
