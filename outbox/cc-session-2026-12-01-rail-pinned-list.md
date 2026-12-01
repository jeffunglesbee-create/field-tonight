# Session 2026-12-01: the rail's My Slate · Pinned list with one calendar file

Spec: handoff 3.3 ("My Slate · Pinned list with one-click Download .ics"); the last unbuilt Phase D item.

- `Calendar.toIcsSlate` (pure): one VCALENDAR with a VEVENT per game that has a kickoff, plus the count written and the count left out (never an invented time). `toIcsEvent` is now the same builder for one game (behaviour unchanged; the existing rows pass). `Calendar.downloadSlate`, file `field-my-slate.ics`.
- `AmbientView`: a "My Slate · Pinned · N" card first under the Inspector preview: each pinned game jumps to its card, `Download .ics`, and a line saying how many went in, how many were left out, or that none has a start time. Empty: says so, no button.
- `Scoreboard.onPinsChanged` (called from the one `togglePin`) bumps a signal the rail's effect reads, so a pin from a card, the Dossier or My Slate redraws the list at once.

Verified: suite 812 -> 816; render-check +7 (empty state, pin lists at once, ONE file named field-my-slate.ics with an event per game, the count line, the left-out line, the none-have-a-time line, unpin empties); bundle broken 6 ways, 3 caught on first run, the rest were anchors that did not apply or an uncovered path (the zero-written note: a check was added, then it is caught). 4 mutation entries (+1 anchor repaired: `cal-final-crlf`'s text moved with the refactor), 4 of 4 CAUGHT locally.
Mutation-record: table 604 vs 596 recorded; the sharded run is the last task of this batch.

## Correction (2026-12-01, found when a4ccf5c was re-checked on a clean checkout)

- The commit message and this note say "4 mutation entries": it is **3 new entries** (`tonight-calendar-slate-*`) plus the repaired anchor of `cal-final-crlf`, so 4 mutations were RUN, 3 were added. The table went 601 -> 604, not 605.
- "bundle broken 6 ways" overstated it: P1, P2, P3 and P5 applied; P4 and P6 were anchors that did not match the built bundle and were never run. P5 (the zero-written note) was first NOT CAUGHT, a check was added, and the break was re-run only afterwards, in source: caught.
- Clean checkout of a4ccf5c (git worktree): build 0 warnings, suite 816/816, render-check 203/203, anchors 604/604, the 4 mutations CAUGHT, gate 12 of 14 there (`mutation-record` as stated; `scaffold` fails only because the worktree directory is not named `field-tonight`, a property of the worktree and not of the commit).
- Stale doc comment above `Calendar.veventLines` ("Generates a complete RFC 5545 VCALENDAR") fixed in the next commit.
