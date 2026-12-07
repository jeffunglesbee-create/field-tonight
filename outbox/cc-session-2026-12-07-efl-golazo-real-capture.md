# 2026-12-07: the EFL Golazo path against a real capture (CC-CMD-2026-12-01-efl-streaming-listings, section 3)

BUILD-ON-A: this is the "Golazo verification gate" the CC-CMD left open (Thursday 2026-12-03 / Saturday 2026-12-05 captures, "pin one real snapshot containing EFL entries in `test/fixtures/`"). Not a new CC-CMD.

## What changed

| file | change |
|---|---|
| `test/fixtures/efl-listings-2026-12-05-1734Z.json` | field-laboratory's capture of 2026-12-05 17:34Z, copied whole. sha256 `24b61c48e991967c2e569e6773f3b02fe454acc4d71050ba8bb22e1e043bac03` on both sides (`sha256sum`, this session). |
| `src/Fixtures.fs` | the path added to `Fixtures.paths`; accessor `eflListingsGolazo` |
| `src/Suite.fs` | 5 rows in `eflListingsRows`, two helpers (`golazoOverlay`, `channelsGolazo`). Suite 1272 -> 1277. No product code changed. |

## Verified, and how

- Suite before any change: `node build/VerifyMain.js` 1272/1272, exit 0. After: 1277/1277, exit 0 (both after `dotnet fable src/Tonight.fsproj --outDir build`, so the compiled output is the current source).
- Expected values were read from the JSON by a script that does not use the decoder (so the rows do not verify a copy of their own subject): for the three real Roku fixtures, which of paramount / wst / cbs / roku list each; and the count of Roku (12) and Pluto (5) programmes with both teams. The decoder then agreed: 17 Golazo listings, and `["Paramount+"; "Golazo"]` for Middlesbrough v Derby County, Wolves v Southampton and Burnley v Preston.
- Each new row carries a counterexample that must fail (the harness refuses a row without one).
- Two mutants written for these rows were run locally and went red on exactly the new row each (`node scripts/mutation-check.mjs --ids ...`, build verified clean after each restore):
  - `tonight-efl-golazo-pluto-dropped` (`for e in roku @ pluto do` -> `for e in roku do`): `CAUGHT (1 row: the real capture's Golazo guides name 17 fixtures with both teams ...)`.
  - `tonight-efl-alias-preston-missing` (the `"Preston", "Preston North End"` alias removed): `CAUGHT (1 row: Burnley v Preston (Dec 6) is listed by four sources ...)`.

## NOT verified (Rule 91: coverage)

COVERAGE: ONE capture of the 8 on file (`2026-12-01-1655Z`, `-1722Z`, `12-03-1047Z`, `12-04-0712Z`, `12-04-1730Z`, `12-05-1734Z`, `12-05-1851Z`, `12-06-1731Z`), three real EFL fixtures.
NOT exercised: a join between any capture and the relay's real slate. "Wolves" and "Preston" are tested as alias INPUTS, written by hand; whether the relay serves those spellings for these games on those days is the census (CC-CMD step 3), not done. Not exercised either: the page in a browser with the Golazo overlay on a real EFL card.

## Findings (probed 2026-12-07 across the captures of 12-03 to 12-06; none acted on)

1. **Real Roku titles read `Sky Bet Championship: Home vs Away`**, with `competition` the same words. The 3 distinct fixtures (Middlesbrough v Derby County, Wolverhampton Wanderers v Southampton, Burnley v Preston North End) all carry `home` and `away`, so `decodeRoku` needs no change (the 4th matching row, `EFL Extended Highlights`, is a show with no teams, and drops out). The existing row "a Roku or Pluto programme for the fixture adds Golazo" still builds its programme as `EFL League One: MK Dons vs Notts County`, a title no capture has; left as it is (it tests the join, which does not read the title), noted here.
2. **World Soccer Talk names the channel too**: for Middlesbrough v Derby and Wolves v Southampton (Dec 5) its services are `CBS Sports Golazo Network | Paramount+ | Amazon Prime Video`. The decoder reads only `CBS Sports Network` and `Paramount+` from WST, so Golazo comes from Roku (about 3 days ahead) and Pluto (about 14 hours ahead) alone. But WST is not a complete second source: Burnley v Preston (Dec 6) is on Roku's Golazo guide and WST lists only `Paramount+` for it. A fixture further out than Roku's horizon is therefore invisible to Golazo whether or not WST names it. Whether to read WST's Golazo string is a question for the census, not decided here.
3. **Pluto's team names carry the show prefix** on 4 of its 5 teamed rows in the 12-05 17:34Z capture (`Final: Jamaica`, `Concacaf W Championship Third Place: USA`, and two `Concacaf W Championship - USA`; the fifth, England v Ukraine, is clean). They cannot equal a canonical club, and `channelsFor` only applies to the EFL sports, so no EFL game takes them; nothing asserts it yet.
4. **Roku's non-EFL fixtures are in the overlay** (Serie A, UEFA women's, Concacaf): 12 teamed Roku rows, of which 3 are EFL. Harmless for the same reason; the 17 in the new row counts all of them.

## Premises, and the one command that refuted or held each (Rule 100)

| premise | command | result |
|---|---|---|
| `decodeRoku` needs a new title format | node over the 6 captures of 12-03..12-06, rows matching `Sky Bet\|EFL` | refuted: 3 distinct fixtures, all with `home` and `away` (a 4th matching row is a show with no teams) |
| every Roku/Pluto row is the Golazo channel | `capture-efl-listings.mjs:19` and `:103` | held: both sources are filtered by the Golazo channel id |
| the decoder's count is right | the same count by a script that does not use it | held: 17 = 12 + 5 |

## STAGED (STAGED-GATE-A): two mutation entries

- **Staged:** `tonight-efl-golazo-pluto-dropped` and `tonight-efl-alias-preston-missing` for `scripts/mutations.mjs`, run locally above and not added to the table.
- **Blocked by:** the gate's `mutation-record` row ("the latest mutation run covers every id in the current table"): with the 2 ids the table has 1141 and `outbox/mutation-latest.json` records 1139 (`mutation record: ... 2 id(s) in the table are not in the record`, measured 2026-12-07, gate 12 of 14 with this and outbox-pairing). The record is refreshed by a full `mutation-run.yml` run (the workflow header: about 37 s a mutation, a runner cost). `CLAUDE.md`: no commit below a gate score of 95.
- **Unblocked when:** a full mutation run is dispatched (the next time the table changes for another reason, or on the owner's word). Then add the entries below to `scripts/mutations.mjs` after `tonight-efl-relay-outlets-dropped` in the same commit that lands the record, so the table and the record agree.
- **Verify:** `node scripts/mutation-check.mjs --anchors` prints `checked 1141 of 1141 anchors: 0 not exactly once`, and `node scripts/mutation-record-check.mjs` exits 0.

```json
 {
  "id": "tonight-efl-golazo-pluto-dropped",
  "file": "src/EflListings.fs",
  "claim": "Pluto's Golazo guide adds nothing (only Roku's is read)",
  "find": "for e in roku @ pluto do",
  "replace": "for e in roku do",
  "caughtBy": "17 fixtures with both teams",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-preston-missing",
  "file": "src/EflListings.fs",
  "claim": "Preston is not the same club as Preston North End",
  "find": "          \"Preston\", \"Preston North End\"\n",
  "replace": "",
  "caughtBy": "Burnley v Preston (Dec 6)",
  "origin": "field-tonight"
 },
```

## Environment note

The container had no `dotnet`. `dot.net`'s installer was refused by the egress proxy at `builds.dotnet.microsoft.com` (HTTP 403), which was not worked around; the SDK came from Ubuntu's own archive (`dotnet-sdk-10.0` 10.0.115, the line `verify.yml` pins as `10.0.x`), so the suite and mutations ran here rather than only on a runner.

## Next (not done): CC-CMD steps 3 to 5

3. the join census workflow (every capture against the relay's `/context/date/<day>`: `joined N of M`, each miss named); 4. add the aliases it names; 5. the CC-CMD status addendum. Findings 2 and 3 above are its first questions.
