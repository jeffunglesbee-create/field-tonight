# Session 2026-12-01: the rail's My Slate · Pinned list with one calendar file

Spec: handoff 3.3 ("My Slate · Pinned list with one-click Download .ics"); the last unbuilt Phase D item.

- `Calendar.toIcsSlate` (pure): one VCALENDAR with a VEVENT per game that has a kickoff, plus the count written and the count left out (never an invented time). `toIcsEvent` is now the same builder for one game (behaviour unchanged; the existing rows pass). `Calendar.downloadSlate`, file `field-my-slate.ics`.
- `AmbientView`: a "My Slate · Pinned · N" card first under the Inspector preview: each pinned game jumps to its card, `Download .ics`, and a line saying how many went in, how many were left out, or that none has a start time. Empty: says so, no button.
- `Scoreboard.onPinsChanged` (called from the one `togglePin`) bumps a signal the rail's effect reads, so a pin from a card, the Dossier or My Slate redraws the list at once.

Verified: suite 812 -> 816; render-check +7 (empty state, pin lists at once, ONE file named field-my-slate.ics with an event per game, the count line, the left-out line, the none-have-a-time line, unpin empties); bundle broken 6 ways, 3 caught on first run, the rest were anchors that did not apply or an uncovered path (the zero-written note: a check was added, then it is caught). 4 mutation entries (+1 anchor repaired: `cal-final-crlf`'s text moved with the refactor), 4 of 4 CAUGHT locally.
Mutation-record: table 604 vs 596 recorded; the sharded run is the last task of this batch.
