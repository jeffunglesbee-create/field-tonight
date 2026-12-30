# Close-game notes renamed: "Close wins" and "Close losses" (2026-12-30)

**Ruling.** Owner, 2026-12-30: "Go with Claudes best recommendations and state what they are before building". The stated
recommendation: rename "Late-game leaks" to "Close losses" and "Close-game nerve" to "Close wins", with sentences about close
games rather than late finishes, in the relay, field-tonight and the laboratory.

**Why.** Both notes are computed from final margins only (basketball within 6, football within 7, else 1), so neither can say
how a game finished or who led late. On 2026-12-29 two NHL recaps given "Late-game leaks" wrote of late-game collapses.

## What changed (`src/ArchiveBrief.fs`, `beatNotebook`)

| note | verdict | now says |
|---|---|---|
| Close wins | broken | X had been winning close games across the archive but did not win this one |
| Close wins | confirmed | X won another close game |
| Close wins | open | X has built a habit of winning close games across the archive (unchanged) |
| Close losses | broken | X had been losing close games across the archive before winning this one |
| Close losses | confirmed | X again failed to win a close game, extending an archived pattern |
| Close losses | open | Close games have repeatedly gone against X in the archive |

No logic changed: thresholds and verdicts are as before.

**A draw.** A drawn match counts as close and as not won. The first draft of the new sentences (and the old ones) said such a
game was "dropped" or "went against" the side; the two sentences above say "did not win" instead. The verdict shown beside the
note is unchanged: "Confirmed" for a close-losses record after a draw.

## Verified

- Two rows added to the suite (`closeNoteRows`, `src/Suite.fs`), each running a record of five close wins or losses against a
  loss, a win, a one-sided win and a draw. Both failed on the old source and pass on the new.
- Suite: 1551 of 1551 checks held (`node build/VerifyMain.js`). The confidence gate run is recorded in the commit message.
- Not done here: no mutation-table entry for the two rows (the table and its latest record are unchanged); the deployed page is
  not read until the change is pushed. The relay carries the same change (`src/gio-journalism.js`, check row J16).
