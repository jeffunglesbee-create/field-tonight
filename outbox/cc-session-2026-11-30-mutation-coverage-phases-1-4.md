# Session 2026-11-30: pinning the Phase 1-4 primitives (handoff follow-up 2), part 1: the suite rows

**Task.** The owner's "go" on follow-up 2 of `outbox/cc-session-2026-11-30-handoff-verification.md`: put `FieldDay`, `Epoch`, `Freshness`, the reading lattice in `LiveScore` and `CanonicalFeed` under the mutation table, kill every survivor with a suite row or record it as an equivalent, and lock the result into the gate with the sharded run (`mutation-run.yml`). That is two commits, as `59cec02` (rows) and `ca1bd8c` (table) were earlier today; this note belongs to the first and is extended by the second.

**This commit: 34 suite rows, no table entries yet.** A mutation with no row to catch it is a SURVIVED verdict, so the rows come first. The table entries and the runner proof follow in the next commit, once every candidate has been run against these rows on the real engine.

## 1. Why these five (probe, 2026-11-30, `scripts/mutations.mjs` at 04aabc0)

```
node --input-type=module -e "import {MUTATIONS} from './scripts/mutations.mjs'; count entries by m.file"
table size 301    src/FieldDay.fs 0    src/Epoch.fs 0    src/Freshness.fs 0    src/CanonicalFeed.fs 0    src/LiveScore.fs 44
```

The 44 `LiveScore.fs` entries are all anchored at or before line 232 (each entry's `find` located with `indexOf`); the lattice (`readingRank`, `mergeReadingWith`, `mergeReading`, `mergeStampedReading`) starts at line 237 of a 300-line file. So four modules and the lattice had no mutation entry at all.

**Who calls what** (grep over `src/*.fs` outside `Suite.fs`, same day). Called by the page: `FieldDay.at/today/ofIso/shift` (`Program.fs`, `Desk.fs` wrappers); `Epoch.commit/onDispose/fetchText` (`Program.fs`, `DrawView.fs`, `Schedule.fs`), `Epoch.fetchConditional` (`Program.fs:408`), `Epoch.signal` (`WeatherView.fs:303`); `Freshness.stamp` (`Program.fs`) and `sourceTimeFromHeaders` (`Epoch.fs`); `LiveScore.mergeStampedReading` (`Scoreboard.fs:1156`). **No caller outside the suite:** `EpochGuard` and its four functions, `Freshness.evaluate/ageAt/effectiveTime/map/touch/formatNote`, and all of `CanonicalFeed.fs` (it is in `Tonight.fsproj:42`, nothing opens it; wiring it into the decoders is handoff follow-up 1 and is not part of this change). The rows pin those as specified behaviour; they do not show the page uses them.

## 2. What is in the commit

`src/Suite.fs`: a new group `resiliencePinned ()` of 34 rows, registered as "Resilience primitives, pinned by the mutation table (FieldDay, Epoch, Freshness, lattice, CanonicalFeed)" right after the existing "Resilience primitives" group. Suite 606 -> 640 rows.

| module | rows | what they pin |
|---|---|---|
| `FieldDay` | 5 | `ofIso` refuses everything but `YYYY-MM-DD` with hyphens; `shift` over month, year and leap-day edges and its two-digit padding; `isBefore` strictness and direction; `at` follows daylight saving, keeps a leading zero on a one-digit month and day; `today` is the day of the instant it is called |
| `Epoch` | 5 | `EpochGuard` commits only for the active, undisposed epoch; `nextGuard` ids and the disposed set; `dispose` runs cleanups last-in-first-out, once, however often it is called; marks the epoch, aborts its signal, commits nothing after; `onDispose` on a disposed epoch runs at once and keeps nothing |
| `Freshness` | 8 | header arithmetic (Date minus Age, a negative or unreadable Age ignored, a missing or unreadable Date gives nothing); `evaluate` boundaries, both inclusive; source time versus arrival time; `ageAt` never negative; `stamp`, `map` and `touch` keep what they should keep; `formatNote` wording and its one-minute floor |
| reading lattice | 6 | `readingRank` order; `mergeReading` never erases or undoes what is known, keeps the larger score into a stop, breaks ties by the newer clock, takes the newer of two same-phase readings; `mergeStampedReading` older, equal, newer and missing source time, first reading, which stamp survives |
| `CanonicalFeed` | 10 | every known word of `phaseOfV2`, `phaseOfBsdTennis`, `phaseOfBsdSoccer` and an unseen one named, never coerced; `toLiveReading` per phase, home score first, soccer finals as full time; `unrecognizedWords`; `canonicalClub` equal and apart (aliases, accents, nine suffixes, numbers); `canonicalClubValue`; `feedSourceName`; `joinCard` (id first, then club pair only among entries with no id, ambiguity named, orientation kept) |

Every row is a `Verify.check` with a counterexample that must fail, so none of the 34 can pass vacuously (a row whose counterexample also passes is `NO TEETH` and turns the suite red).

## 3. Verified, and not verified

**Verified before this commit** (this sandbox, .NET SDK 10.0.115 installed for the session, tree = 04aabc0 + this change):
- `dotnet fable src/Tonight.fsproj --outDir build`: compiles; the suite `node build/VerifyMain.js` prints `640/640 checks held`.
- The full confidence gate, run on the staged change (`PW_CHROMIUM_EXECUTABLE=/opt/pw-browsers/chromium node scripts/confidence.mjs`, 2 min): `confidence 100% (14 of 14 rows) - PASS`, `HEAD 04aabc0; tree DIRTY (the staged change was scored)`. All 14 rows ran, `page-in-a-browser` included (34 s). `CLAUDE.md` says the sandbox cannot run that row; in this container it ran, with the system Chromium handed over through `PW_CHROMIUM_EXECUTABLE` (the script adds `--no-sandbox` on that branch). Not tried: the row without that variable, so the premise holds only for the default launch.

**Not verified yet, and it is the point of part 2:** that each row goes red on a real defect. The rows' own counterexamples show the predicate can fail; they do not show that a broken `FieldDay.shift` or a reversed `mergeStampedReading` is caught. That is what the mutation entries test.

**STAGED (Rule 74).** What is staged: the table entries for these five modules and the sharded run that records them. Blocked by: the local run of the candidates against these rows (in progress when this commit was made). Unblocked when: every candidate is CAUGHT or recorded as an equivalent with its proof. Verify: `node scripts/mutation-check.mjs --anchors` (every anchor exactly once), `node scripts/mutation-record-check.mjs` (0 problems) after `mutation-run.yml`.
