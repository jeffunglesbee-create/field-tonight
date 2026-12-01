# Session 2026-11-30/12-01: Phase C part 1, the four lenses (`?lens=`, keys 1-4, links, the superseded contract)

## The ruling this supersedes, recorded (CC-CMD 3a, 3f; BUILD-ON-A)

`CLAUDE.md` recorded the 2026-11-27 owner ruling "one page, no tab strip", and `scripts/render-check.mjs` enforced it: "it is ONE page: no tab strip and no surface tabs" and "the seven sections are all shown, in order, top to bottom". On 2026-11-30 the owner answered the question prompt "Phase C replaces the render-check.mjs rule 'one page, no tab strip, all [data-stack] sections visible in one scroll' with a 4-lens workspace. Do you rule that this supersedes it?" with: **"the 4-lens workspace is the superseding option"**. The handoff of the same date states the intent ("replacing the 6,000px single scroll"). This commit acts on that ruling and nothing else.

What happened to the two checks, neither silenced:
- "no tab strip" still passes unchanged: the lens nav is four `<button aria-pressed>`, not a tab strip. It stays, because the owner did not ask for tabs.
- "the seven sections are all shown" is REPLACED, not weakened: it now reads "all on the page, in order, top to bottom (every lens shown)" (document order and content, with the lenses expanded by a helper), and what a lens HIDES is asserted by 13 new checks (section V).

## What was built

- **`src/Lens.fs` (new, pure).** `Lens = Board | Edition | PickemIntel | Watch`; the one table of which section id belongs to which lens (every section in exactly one); `?lens=` parsing (a valid value wins; absent, empty or misspelled is the Board; a live game NEVER changes it); `shortcutLens` (a digit switches only when not typing in a field, with no modifier held, and with the game drawer closed).
- **`src/Program.fs`.** `applyLens` adds `lens-off` to every section outside the lens and sets `aria-pressed`; `setLens` pushes `?lens=` (Back returns to the lens before); keys 1-4; an in-page link to something in another lens (`#panel-pickem`, a sport group, a card) switches to that lens first, then the browser scrolls; `Scoreboard.beforeJump` makes every game jump (Pick'em, Scout's Pick, the rail) switch to the Board; opening a live draw from the ticker works from any lens (it switches to the Board).
- **`site/index.html`.** `#lens-nav` (four buttons with a key hint) shares one scrolling row with the jump bar, so the chrome budget did not move (first card 311 px at 1280, 445 px at 390, asserted by section T); `.lens-off { display: none !important }`.
- Sections are hidden by class, never removed: renderers keep writing into them.

## Verified

- Suite 720 -> 731 (11 Lens rows, each with a counterexample); 8 mutation entries, run locally: **8 of 8 CAUGHT**, each on its named row.
- render-check 86 -> 99. Each new check broken on purpose in the built page: `.lens-off` emptied (the first version was **NOT CAUGHT**: the check read the class, not the painted result; fixed to require `display: none`, then caught by 13 checks), the `?lens=` parameter misspelled in the bundle (4), the Pick'em nav button pointed at no lens (3), `panel-draw` removed from the Board's list (6). The keys-always-on break could not be made in the minified bundle; that claim is proved by the pure `shortcutLens` rows and their mutations instead, and by the browser checks for typing in a field and Control-2.
- Every older check keeps its meaning: pages open on the Board and a helper expands every lens, so a panel's CONTENT is still read whatever lens it lives in.

## Not done in this commit (Phase C continues)

Global My TV control, Spoiler Shield upgrade (ribbon, persistence, masks), the filter pills, and the command palette are the next increments of Phase C and are not in this commit. The drawer-open case of the key rule has no browser check yet: the drawer is Phase D (the suite proves the rule).

## Mutation entries (second commit)

8 entries (525 -> 533), run locally: 8 of 8 CAUGHT. Anchors 533 of 533. Not triggered on a runner yet: the budget ruling is one sharded run at the END of each phase, so Phase C's single run covers every Phase C entry. Until it records them the gate's `mutation-record` row stays red (BELOW THE BAR BY DESIGN, precedent `4226a46`).
