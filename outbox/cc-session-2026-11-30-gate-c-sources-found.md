# Session 2026-11-30: Scout Gate C, the sources found, and the rule that cannot fire

**Owner decisions of 2026-11-30:** NHL: add the relay paths (approved). NBA: "a different metric source". MLB: wait. (The visual upgrade is a separate session.)

## NHL: DONE on the relay
`/nhl-stats/team/summary` ships and is verified after the deploy (field-relay-nba `3e0008a`; probe run 46487562897: 200, 32 rows, PP% and PK% as fractions). Through the relay from a runner today: HTTP 200 in 42 ms, 32 rows, `X-NhlStats-State: vendor` (`outbox/gate-c-probe-latest.json`, `reads.gateRuleReach.nhlSource`).

## NBA: a source EXISTS, and it is ESPN standings
Through the relay's existing `/espn-standings/basketball/nba/standings?...`: HTTP 200, 144 ms, season 2026-27, all 30 teams, per team `avgPointsAgainst`, `pointsAgainst`, `avgPointsFor`, `differential`, `winPercent`, home and road splits, last ten (22 stat names). The other candidate, the NBA CDN standings file through the relay, is refused (HTTP 403, `nba returned 403`). This is a measure of **points allowed per game**, NOT defensive rating (it is not adjusted for pace): it has to be called that wherever it is shown.

## THE RULE CANNOT FIRE (measured, Rule 100: the premise tried to be refuted)
The client's Gate C qualifies a game when a candidate's `deviation >= 0.25`, deviation being `|value - league average| / league average`. Measured on the REAL values through the relay routes a consumer would use (`reads.gateRuleReach`):

| metric | teams | league mean | min | max | largest deviation | teams reaching 0.25 |
|---|---|---|---|---|---|---|
| NBA points allowed / game | 30 | 112.87 | 103.25 | 121.74 | 0.085 | **0** |
| NBA points scored / game | 30 | 112.79 | 101.72 | 119.32 | 0.098 | **0** |
| NHL power play % | 32 | 0.2207 | 0.1188 | 0.3371 | 0.527 | 7 |
| NHL penalty kill % | 32 | 0.7786 | 0.5895 | 0.8955 | 0.243 | **0** (just under) |
| NHL faceoff % | 32 | 0.5005 | 0.4340 | 0.5557 | 0.133 | **0** |

So whatever feeds it, the client's NBA branch of Gate C can never fire from team defence (a defensive RATING would not do better: its spread is also single-digit percent, which is exactly why the client's own NBA candidate floor was written as 0.015, not 0.25). The NHL branch fires only on power-play %, and only because it is early in the season (about 28 games; the 7 teams are small-sample extremes against a league mean of 22.1%, while the client's hardcoded playoff average is 18%). Building the gate on this rule would ship a gate that is silent for the NBA and noisy for one NHL stat. **Nothing was built.**

## The decision this needs (the rule is the owner's; a recommendation is below)
The question is what counts as an anomaly. A rule that works on these spreads and stays a plain factual boolean (ADR-002 clean: a rank, never a score):
- **RECOMMENDED: a rank rule.** A team is an anomaly on a metric when it ranks in the top 3 or bottom 3 of the league on it, with at least 15 games played; a game qualifies when either team is. Metrics: NBA points allowed per game; NHL power-play % and penalty-kill %. The reason text names the metric and the rank ("Pistons allow the fewest points per game in the league (106.8)").
- Alternative: a z-score of 2 or more (needs a standard deviation shown nowhere on the page and breaks at small samples).
- Alternative: keep the client's 0.25 and accept that only NHL power play can fire.
Also for the owner: the minimum games (15), the number of ranks (3), and whether NHL possession (no source: `/team/shotshares` answers 500) is simply left out. MLB: waits for the season (decided).

## Not done / not read
The Gate C consumer in field-tonight (no code written); the playoff split; a second reading for run-to-run variation (every figure above is one read on one day, 2026-11-30, from a GitHub runner through the live relay); whether ESPN's host stays reachable from the relay (`ESPN_STANDINGS_PROXY_BASE`'s own comment records it moving between blocked and open in August and October 2026).
