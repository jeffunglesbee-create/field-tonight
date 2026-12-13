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
