# Dossier: baseball team figures, basic shown and advanced closed until asked

Owner ruling, 2026-12-24: "Basics first, advanced metrics available but hidden at first".

## Changed

- `src/Gio.fs`: a team figure carries its group and the advanced mark. Rows are keyed by group, name and occurrence, so batting hits and pitching hits are two rows. A figure only one side has stays inside its group.
- `src/DossierView.fs`: the basic figures sit under Batting, Pitching and Fielding. The advanced ones are behind "Advanced figures", closed until tapped, and stay open for that game across redraws.
- `src/Fixtures.fs`, `src/Suite.fs`: four rows.
- `scripts/render-check.mjs`: five browser checks.
- `scripts/mutations.mjs`: five new entries, two older ones re-anchored.
- `test/fixtures/gio-mlb-401908045-final.json`: not a deployed body. The relay's Worker (commit `57635da61`, not deployed) run in Node against ESPN's documents for Brewers at Rays, 2026-10-27.
- `test/fixtures/context-2026-10-27-mlb-subset.json`: one real row of the relay's `/context/date/2026-10-27`, long text emptied.

## Verified

| check | result |
|---|---|
| suite | 1461 of 1461 checks held |
| page check in a browser, mocked relay | 435 of 435 passed |
| every table entry on a touched source file (20, the 17 `gio-*` among them) | 20 of 20 caught |

The three open and closed behaviours are in the page only, so the F# suite cannot see them. Each was broken by hand in a copy of the repo, the break was read in the built JavaScript, and the page check went red:

| break | red checks |
|---|---|
| the opened state is never restored | 2 |
| any opened game opens every game | 1 |
| always open | 4 |

A first attempt at these three passed 435 of 435 each and meant nothing: the copies carried the build cache of the original tree, so Fable never compiled the broken source (built file 23:48, broken source 23:57). The cache is removed before a copy is built, and the break is now read in the built file before a result is read.

`outbox/mutation-latest.json` was merged locally with `scripts/mutation-merge.mjs` from that run and the previous record: 1307 of 1307, `mutation-record-check` 0 problems. The other 1287 entries were not re-run.

## Not verified

- No deployed baseball body exists until the relay change is deployed. The page shows nothing for baseball figures before then.
- No MLB game in play has been read. It is the off-season.

## Deployed and read, 2026-12-25

The site served `72defa3` (deploy run 51709559811) before the relay was deployed. After it, on the public site, World Series Game 4 (401908045): 21 basic and 38 advanced figures, each equal to the relay's, advanced closed until tapped, no page error; probe run 51716053557 PASS. Home is the first column here, as before.
