# 2026-12-13: the EFL join census after Saturday's matches (2026-12-12)

Scheduled by the owner on 2026-12-10 ("After Saturday's set of matches"; reminder `trig_012D8NvxPwhwUwR8Rn2A1ikX`), revised 2026-12-11: no runner-produced mutation record.

## Coverage (first, as the census prints it)

`efl-listings-join-census.yml` run 49124957802 (`workflow_dispatch`, 2026-12-13T15:00:46Z, success, every step green, record landed as `29425a0`).

| | 2026-12-08 record | this run |
|---|---|---|
| captures read | 9 | 16 (last: 2026-12-13-0209Z) |
| distinct listings | 93 | 109 |
| listings across captures | 847 | 1396 |
| slate days read | 28 | 35 |
| EFL games on the relay's slate | 56 | 97 on 10 days (2026-12-12 alone: 33 of 85 games; 12-13: 1; 12-08: 18) |

## Result

- **needsAction: 0.** problems: none. No listing disagrees on day, orientation or name with any EFL game the slate reaches.
- Tally over the 109 distinct listings, all outlets: joined 32, no-slate-for-day 32, neither-known 37, other-sport 8, day-outside 0, swapped 0, one-name-unknown 0, both-known-not-paired 0. Per outlet: Paramount+ joined 26 / no-slate-for-day 30; CBSSN joined 2 / no-slate-for-day 2; Golazo joined 4 / other-sport 8 / neither-known 37.
- Clubs block: relay 76, listed 40, **notOnRelay 0**, neverListed 36. Identical to the 2026-12-08 record in listed, notOnRelay and neverListed; the relay count is 76 (the earlier note said 72).
- The Golazo `neither-known` (37) is informational and is not a needsAction verdict; I did not probe which clubs those listings name, so I make no claim about their cause here.

## What was added

Nothing. Per the reminder, no alias, suite row or mutation entry is added when needsAction is 0, so `scripts/mutations.mjs` is unchanged and no mutation merge was run.

## Probe output

- HEAD before the run `2805f11`; `verify` and `deploy` on it: success.
- `node scripts/mutation-record-check.mjs`: `checked 1201 recorded ids against 1201 in the table: 0 problem(s)` (the table grew from 1178 through other sessions' work; the record kept pace).
- The gate (`confidence.mjs`) was not re-run: no source changed in this session.

## Not covered

The census judges listings the 16 captures contain against the days the relay's slate reaches (through 2027-01-03; EFL games exist on 10 of those 35 days). The 36 relay clubs no listing has named stay unmeasured, as before.

## Addendum, 2026-12-13: the 37 Golazo `neither-known` listings, read one by one

Source: `outbox/efl-join-census-latest.json`, `notJoined` filtered to channel Golazo and verdict `neither-known`: 37 rows, each `needsAction: false`, detail "neither club is on the EFL slate".

- **0 of 37 name an EFL club.** Tested every home and away name against the record's 76 relay clubs by exact match: 0 hits. A looser substring test gave 2 hits, both false: "Chelsea" against "Chelsea U21" (the listing is Chelsea v London City Lionesses, 2026-12-12) and "Rangers" against "Queens Park Rangers" (the listing is Hibernian v Rangers, 2026-12-13).
- **What they are, by the names alone:** 7 titled "Concacaf W Championship" (USA, Jamaica, Mexico; semifinals, third place, final); 11 more national-team pairings (Spain v Chile, Spain v Venezuela, England v Ukraine, Sweden v Scotland, Italy v Finland, Germany v Peru, Canada v Mexico, El Salvador v Costa Rica, Jamaica v Canada, and two "Star Cam" USA v Mexico rows); 3 titled "UEFA Champions League"; 2 Costa Rican league (Cartaginés v Alajuelense, both orders, 12-02 and 12-06); 14 other club games (Serie A, La Liga, Bundesliga, Liga MX, Scottish, NWSL and the like, e.g. Internazionale v Genoa, Cruz Azul v Guadalajara, Washington Spirit v KC Current). 7 + 11 + 3 + 2 + 14 = 37.
- **What the names do not say:** whether a given row is the men's or women's side. Not probed, and not needed for the verdict.
- **Conclusion:** the verdict is right for all 37. These are Golazo's guide entries for sports the EFL overlay does not cover, not EFL fixtures with unrecognised spellings. No alias, no table change.

Owner's explanation, 2026-12-13, on the two false substring hits: London City Lionesses is in the WSL (the owner first wrote "SWL" and corrected it to WSL, the Women's Super League, so Chelsea v London City Lionesses is a women's fixture, not Chelsea U21), and Rangers v Hibernian (Hibs) is SPFL (Scottish Premiership). This replaces my name-only reading for those two rows ("Scottish" for Hibernian v Rangers was my inference; the owner confirms it). Neither involves an EFL club.

Owner's statement, 2026-12-13 (not independently verified here): Paramount Skydance has UEFA Champions League, Serie A and WSL matches, so those rows are what a Golazo guide should carry. That accounts for the 3 UCL-titled rows, the Serie A rows (Internazionale v Genoa, Como v Cremonese, Juventus v Sassuolo, Milan v Parma, Lazio v Roma, Como v Real Betis if it is a Serie A club's fixture) and Chelsea v London City Lionesses (WSL). It does not by itself account for the Concacaf W Championship, the other national-team pairings, Costa Rica, Liga MX (Cruz Azul v Guadalajara), NWSL, SPFL, Dortmund v Internazionale or Everton v Arsenal; those rest on the names alone, as above.

Owner's statement, 2026-12-13 (not independently verified here): NBC, USA, NBCSN and Peacock are where men's matches air; CBS, CBSSN, Paramount+ and Golazo are where women's matches air. Read as scoped to the English game, this settles Everton v Arsenal (2026-12-11, on Golazo) as the women's fixture, which I had left open, and agrees with Chelsea v London City Lionesses (WSL). It also raises, without settling, whether the Golazo rows titled "UEFA Champions League" or paired Barcelona v Man. City and Arsenal v Real Madrid on Saturday and Sunday 12-12 and 12-13 are the women's competition: I have not checked their competition, only their names and dates.

## Addendum 2: the Champions League and WSL rows, from the raw Roku and Pluto programme rows

Source: `data/efl-listings/*.json` in field-laboratory, `sources.roku.programmes` and `sources.pluto.programmes`, all 16 captures (pulled to 2026-12-13-0209Z). Read for the five "UEFA Champions League" rows and the two WSL rows; coverage is those rows only.

- **Everton v Arsenal (12-11)**: Roku, title "Barclays WSL: Everton vs Arsenal", competition "Barclays WSL", Goodison Park. A WSL game, by the listing's own field.
- **Chelsea v London City Lionesses (12-12)**: Roku "Barclays WSL: Chelsea vs London City Lionesses" and Pluto "FA Women's Super League", Stamford Bridge. WSL, by the field.
- **The five "UEFA Champions League" rows are not matches. All five are Pluto highlight programmes** (this is the repeat airings you named): "90 in 60" for Arsenal v Dortmund (12-08 02:00Z, desc "a look back on the UEFA Champions League match between Arsenal and Borussia Dortmund"), Barcelona v Man. City and Arsenal v Real Madrid (12-13 01:00Z and 02:00Z, desc "Best of the football match in 60 minutes"), and "UCL Extended Highlights" for Barcelona v Man. City and Arsenal v Real Madrid (12-13 13:30Z and 13:45Z, on CBS Sports Golazo Network). Their `competition` field is the show's name ("90 in 60", "UCL Extended Highlights"); the Champions League appears only in the episode text.
- **Men's or women's: the data does not say.** No field in those rows carries it, so I do not call them either. What the data does give: the real Champions League match listing in the captures, Dortmund v Internazionale (12-09 20:00Z, Roku, competition "UEFA Champions League"), sits beside rows titled "Matchday 5 Goals" (men's matchday 5 by the 12-08 and 12-09 rows, Viking v Feyenoord and Napoli v Club Brugge).
- **The decoder does not filter highlight shows.** `src/EflListings.fs` takes any Roku or Pluto row that has a home and an away: 13 of 72 programme rows in the 12-13 02:09Z capture do, 3 of those 13 are highlight shows. For EFL that has not happened: the only 4 Roku or Pluto rows naming a relay EFL club in all 16 captures are live Sky Bet Championship matches (Middlesbrough v Derby County, Wolves v Southampton, Burnley v Preston North End, Wolves v Millwall). If an EFL highlights show ever carried two EFL clubs on an EFL game's day, it would join as that game being on Golazo. Not observed, not fixed, not filed: it would need an owner decision (a CC-CMD) before any change.
