# Session 2026-12-01: the Edition set as the prototype's journalism, not as a list of boxes

Owner: "The edition doesn't display journalism as shown in the prototypes." Compared `docs/prototypes/field_tonight_desk_prototype.html` (Lens 2) against a screenshot of the built page (1280 px, 2026-10-10 fixture) and fixed the structure and typography; no text was written for the page.

## What was different, and what changed

- **Everything was sans and boxed.** Journalism is now serif (`--serif`, Georgia stack; mono `--mono` for datelines and metadata): lead headline and dispatch, every brief, the desk briefs, the picks' titles and prose.
- **Lead story.** Prototype: mono dateline + phase pill, big serif headline, a one-line deck, the dispatch at 64ch, a footer with access on the left and the dark `Inspect Lead Game ⤢` button on the right. Built that: `LEAD STORY · <reason> · <sport> · <venue>`, the phase pill, the headline (the matchup: the page has no editorial headline field and invents none), the **deck is the brief's own first sentence and the dispatch the rest** (`Edition.splitLede`, pure; "St. Louis" and "5.1" do not split it), the status line stands in only when there is no brief.
- **Masthead.** The 2 px rule now sits under the title and pills row, with the hero below it (it sat under the hero).
- **Picks.** Three columns, each under its own colour (must / watch / violet), kicker in mono, titles in serif.
- **Desk briefs.** Slate and Night Owl side by side, a coloured rule down each, serif.
- **Every Game Brief.** One ruled column, not stacked boxes: `SPORT · PHASE`, the matchup, the **score**, the scoreline verdict chip and an underlined `Inspect ⤢` on the head row; the brief in serif at 68ch; a mono footer of venue · network · the market line in a few words (`Arsenal -240 / Leeds +700`, from `bestOdds`; no capture time or source name: that is the Dossier's Market tab).
- **Post-Game Debriefs.** A two-column grid of cards (matchup, score, the debrief, the drama sparkline when the game has one: `Scoreboard.renderSparkline` made public), final games only.

## Defects found on the way (real, fixed)

- **Score order.** My first reader row printed `27–6` for "Texas A&M @ Missouri" (home–away under an away-first title). The card's own rule is `Scoreboard.scoreText` (via `presentByMatchup`): now public and used by the reader, the debriefs and the **Dossier's header, which had the same defect** (`Clippers @ Raptors 114–106`; now `106–114`).
- **A capture timestamp in the reader** (`one snapshot, 2026-10-10T10:03:31.742Z`): the owner's no-diagnostic-eyebrow rule. Replaced by the compact line.
- **Sideways scroll at 390/360/320** from the new padded blocks (content-box): border-box on them.
- **Shield.** The lead's dispatch, any not-yet-final brief and every reader score are blurred under the Shield (a live brief's prose can carry the score); the final games' text and the debriefs were already removed.

## Verified

- Suite 816 -> 820 (`splitLede`, 4 rows). render-check 203 -> 207: the lede split on a crafted brief and serif, score order, no timestamp or source name in the reader, the Shield blurs dispatch/briefs/scores (a break that removes the dispatch from the rule is caught).
- Rule 90: G1 score order, G2 the full odds text back, G3 no split: caught by the browser check. G4 (an abbreviation ends the sentence) is NOT caught in the browser (the crafted brief's first sentence ends before any "St."), and IS caught by its Suite row and mutation.
- Mutations: 4 added (`splitLede`), 4 of 4 CAUGHT locally.
- Looked at the 1280 px screenshot after the change. NOT looked at: 390 px, Evening, a slate with a live lead or a lead with a brief on the real page (the lede is checked on a crafted brief).

## Not done

- A real editorial headline and a stats-sentence deck like the prototype's ("Dallas owns 14 high-danger chances...") need data the briefs do not carry; none was invented.
- Mutation-record: table 608 vs 596 recorded; the sharded run is the last task of this batch.
