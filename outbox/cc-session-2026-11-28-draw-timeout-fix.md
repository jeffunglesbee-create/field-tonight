# DrawView fetch timeout adjustment (15s -> 35s)

Phase 7 live verification via `tonight-deployed-probe.mjs` caught `drawControl` (`?draw=77&season=2026`, Roland Garros 127-match Grand Slam draw) hitting `signal timed out` at the 15s cap added in Phase 1. Raised `DrawView.fetchText` timeout from 15s to 35s (still bounded, matching the relay's cold-cache Grand Slam draw latency).
