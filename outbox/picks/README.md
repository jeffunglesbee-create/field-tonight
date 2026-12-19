# outbox/picks: the three picks of each day, saved

`<day>.json` (ET day) holds `records`: each run of `.github/workflows/picks-record.yml` (every day 10:20 UTC, or by hand) appends one record and never rewrites an earlier one. `latest.json` is the newest record.

A record: `day`, `capturedAt`, `site`, `version` (the deployed build), then `field`, `scout` and `deep` (one entry per Deep Cuts window, `window` and `gameId`, null when the window chose nothing), each with the panel's own `text`, and `duplicates` (a game named by two picks: always empty if the owner's order holds) and `tiersNamed`.

Game ids are the relay's ids (the same ones `/context/date/<day>` and `/analytics/newspaper/<day>` use), so a pick joins its game: `gh api repos/jeffunglesbee-create/field-tonight/contents/outbox/picks/<day>.json`.

Past days: `reconstructed/<day>.json` (written by `picks-reconstruct.yml`, never over a recorded file, first write wins; ids and gate names only, with the feeds it could not ask named). The site ships these per-day files (`public/picks/`, `build-site.mjs`) so the page shows a past day's saved picks from its own origin.

What it is: what the deployed page said, when the runner loaded it. The picks are computed by the page (one implementation of Scout's gates and Deep Cuts' windows, `src/Scout.fs`, `src/DeepCuts.fs`), not by the relay. A day's file is only as good as the run that day made: a PAST day cannot be recorded afterwards (the page drops finished games, and an archived game is finished whatever the clock says), so a day with no run has no file. The first record (2026-12-18T13:45Z) carries two extra fields, `asOf` and `clockSimulated: false`, from a held-clock option that was removed the same day because it did not work.

A panel with nothing to show is recorded with its reason: `collapse` (the page's own one-line reason) or the text. Field's Pick passing a day ("Passed on tonight") is `gameId: null` with that text.
