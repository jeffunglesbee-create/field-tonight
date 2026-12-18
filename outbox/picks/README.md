# outbox/picks: the three picks of each day, saved

`<day>.json` (ET day) holds `records`: each run of `.github/workflows/picks-record.yml` (every day 10:20 UTC, or by hand) appends one record and never rewrites an earlier one. `latest.json` is the newest record.

A record: `day`, `capturedAt`, `asOf` (the instant the page's clock stood at: the capture time, or `--at`), `clockSimulated`, `site`, `version` (the deployed build), then `field`, `scout` and `deep` (one entry per Deep Cuts window, `window` and `gameId`, null when the window chose nothing), each with the panel's own `text`, and `duplicates` (a game named by two picks: always empty if the owner's order holds) and `tiersNamed`.

Game ids are the relay's ids (the same ones `/context/date/<day>` and `/analytics/newspaper/<day>` use), so a pick joins its game: `gh api repos/jeffunglesbee-create/field-tonight/contents/outbox/picks/<day>.json`.

What it is: what the deployed page said. The picks are computed by the page (one implementation of Scout's gates and Deep Cuts' windows, `src/Scout.fs`, `src/DeepCuts.fs`), not by the relay. The standings-based gates read live feeds, so a record made for a past day with `--at` is the day as the feeds read at capture time (`clockSimulated: true`).
