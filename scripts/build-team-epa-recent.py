#!/usr/bin/env python3
"""NFL team EPA/play, the last 4 weeks against season-to-date: builds `team_epa_recent.json` and writes it to the relay's R2 bucket.

PORTED 2026-12-03 from jubilant-bassoon `scripts/build-ngs-data.py` section 7b (commit 0bfc7c31), at the owner's direction: the builds belong in field-tonight, not in the client repo
(field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md item 2). The aggregation (`aggregate_team_epa_recent`) and the parquet reading are the same code; what differs is that this
file has ONE sink and says so loudly:
  * jubilant-bassoon's `upload_to_r2` printed an error and went on, and `write_outbox` kept a copy for the relay's raw-GitHub read. Here there is no copy to fall back on, so a missing credential,
    a refused write, an unsuccessful response or a read-back that differs from what was written all RAISE and the job goes red. No fallback, only a fix.
  * the relay serves this object R2-first (`GET /nflverse/team_epa_recent.json`, `NFL_R2_FILES`) and no longer has a raw-GitHub entry for it.

Same commodity stat as team_epa.json (nflfastR play-by-play: pass and rush scrimmage plays with a real epa), the same filters and rounding, over the 4 most recent weeks present in the data, beside
the season-to-date figures under the SAME filters, so `delta` is recent minus season-to-date and nothing else. The window OVERLAPS the season (it is a part of it). Served on pull only (Rule 47 /
ADR-002 Rules A and F: a number a neutral vendor could publish, never a watch recommendation).

Shape verified 2026-12-03 by a runner read of play_by_play_2026.parquet (field-relay-nba outbox/nfl-pbp-week-probe-20261203T1734.json): `week` int32, no null among the 23,037 qualifying plays,
weeks 1..12, season_type REG only, 32 teams; in the last 4 weeks 20 teams have 4 games and 12 have 3 (a bye), so each row says how many games its window holds.

Offline self-test with mutants: scripts/test-team-epa-recent.py. Usage: python3 scripts/build-team-epa-recent.py   (needs CLOUDFLARE_ACCOUNT_ID and CLOUDFLARE_API_TOKEN)
"""
import io, json, math, os, sys, urllib.request
from datetime import datetime, timezone

import pyarrow.parquet as pq
import pyarrow as pa

NFLVERSE_BASE = "https://github.com/nflverse/nflverse-data/releases/download"
HEADERS = {
    "User-Agent": "FIELD-Sports-Intelligence/1.0",
    "Accept": "application/octet-stream",
}
R2_BUCKET = "field-relay-data"
FILENAME = "team_epa_recent.json"
SOURCE = "nflverse pbp aggregate"

def fetch_parquet(url):
    """Fetch a parquet file from URL and return as pyarrow Table."""
    print(f"  → Fetching {url.split('/')[-1]} ...")
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=60) as r:
        data = r.read()
    print(f"    {len(data):,} bytes")
    return pq.read_table(io.BytesIO(data))

def safe_float(v, decimals=3):
    """Convert to rounded float or None."""
    if v is None:
        return None
    try:
        f = float(v)
        if math.isnan(f) or math.isinf(f):
            return None
        return round(f, decimals)
    except (TypeError, ValueError):
        return None

def safe_int(v, default=0):
    """Convert to int or default."""
    try:
        return int(v) if v is not None else default
    except (TypeError, ValueError):
        return default

def target_year(now):
    """The NFL season year: the calendar year for August to December, the previous year for January to July."""
    return now.year if now.month >= 8 else now.year - 1

def walkback_parquet(subdir, stem, year, max_lookback=3):
    """Fetch {subdir}/{stem}_{year}.parquet, walking back to the most recent published season.
    Returns (table, season)."""
    for cand in range(year, year - max_lookback - 1, -1):
        try:
            tbl = fetch_parquet(f"{NFLVERSE_BASE}/{subdir}/{stem}_{cand}.parquet")
            if cand != year:
                print(f"    ↩︎ {stem}_{year} unavailable — using {cand} (most recent published)")
            return tbl, cand
        except Exception as e:
            print(f"    ⚠️  Could not fetch {stem}_{cand}: {e}")
    return None, None

RECENT_WEEKS = 4

def aggregate_team_epa_recent(df, n, recent_weeks=RECENT_WEEKS):
    """Pure: columns (dict of lists) -> (data, window). data is {team: {...}} for each team with at least 50
    offensive plays in the window AND in the season; window is {"fromWeek", "toWeek"} or None when no play has
    a week. A team's `games` is the number of distinct weeks it played in the window. Plays with no week count
    toward the season-to-date figures and never toward the window."""
    posteam = df.get("posteam") or [None] * n
    defteam = df.get("defteam") or [None] * n
    epa     = df.get("epa") or [None] * n
    play    = df.get("play") or [0] * n
    success = df.get("success") or [0] * n
    passv   = df.get("pass") or [0] * n
    rushv   = df.get("rush") or [0] * n
    weekv   = df.get("week") or [None] * n
    rows = []
    max_week = None
    for i in range(n):
        if safe_int(play[i], 0) != 1:
            continue
        if safe_int(passv[i], 0) != 1 and safe_int(rushv[i], 0) != 1:
            continue
        ef = safe_float(epa[i], 4)
        if ef is None:
            continue
        wk = safe_int(weekv[i], 0)
        wk = wk if wk > 0 else None
        rows.append((wk, posteam[i], defteam[i], ef, safe_int(success[i], 0)))
        if wk is not None and (max_week is None or wk > max_week):
            max_week = wk
    if max_week is None:
        return {}, None
    from_week = max(1, max_week - recent_weeks + 1)

    def blank():
        return {"off_epa": 0.0, "off_n": 0, "def_epa": 0.0, "def_n": 0, "succ": 0, "succ_n": 0, "weeks": set()}
    season, recent = {}, {}
    def slot(tbl, tm):
        if tm not in tbl:
            tbl[tm] = blank()
        return tbl[tm]
    for wk, pt, dt, ef, sc in rows:
        in_window = wk is not None and wk >= from_week
        for tbl in ((season, recent) if in_window else (season,)):
            if pt:
                s = slot(tbl, str(pt)); s["off_epa"] += ef; s["off_n"] += 1; s["succ"] += sc; s["succ_n"] += 1
                if tbl is recent: s["weeks"].add(wk)
            if dt:
                s = slot(tbl, str(dt)); s["def_epa"] += ef; s["def_n"] += 1
                if tbl is recent: s["weeks"].add(wk)

    def means(s):
        return {
            "off": s["off_epa"] / s["off_n"] if s["off_n"] else None,
            "def": s["def_epa"] / s["def_n"] if s["def_n"] else None,
            "succ": s["succ"] / s["succ_n"] if s["succ_n"] else None,
        }
    def rd(v):
        return None if v is None else round(v, 3)
    def delta(a, b):
        return None if a is None or b is None else round(a - b, 3)
    data = {}
    for tm, sr in recent.items():
        ss = season.get(tm)
        if ss is None or sr["off_n"] < 50 or ss["off_n"] < 50:
            continue
        mr, ms = means(sr), means(ss)
        data[tm] = {
            "team": tm,
            "window": {"fromWeek": from_week, "toWeek": max_week, "games": len(sr["weeks"])},
            "recent": {"offEpaPerPlay": rd(mr["off"]), "defEpaPerPlay": rd(mr["def"]),
                       "offSuccessRate": rd(mr["succ"]), "offPlays": sr["off_n"]},
            "seasonToDate": {"offEpaPerPlay": rd(ms["off"]), "defEpaPerPlay": rd(ms["def"]),
                             "offSuccessRate": rd(ms["succ"]), "offPlays": ss["off_n"]},
            "delta": {"offEpaPerPlay": delta(mr["off"], ms["off"]), "defEpaPerPlay": delta(mr["def"], ms["def"]),
                      "offSuccessRate": delta(mr["succ"], ms["succ"])},
        }
    return data, {"fromWeek": from_week, "toWeek": max_week}

def build_team_epa_recent(year, recent_weeks=RECENT_WEEKS):
    """Fetch the season's play-by-play and aggregate the recent window. Returns (data, season_used); an empty
    dict (which `publish` refuses to write, and which turns the job red) when the file or its `week` column is
    missing."""
    print("\n[NFL Team EPA, last %d weeks vs season]" % recent_weeks)
    tbl, season_used = walkback_parquet("pbp", "play_by_play", year)
    if tbl is None:
        return {}, None
    if "week" not in tbl.column_names:
        print("    ⛔ play_by_play has no `week` column — nothing to window")
        return {}, None
    cols = [c for c in ("posteam", "defteam", "epa", "play", "success", "pass", "rush", "week") if c in tbl.column_names]
    df = tbl.select(cols).to_pydict()
    data, window = aggregate_team_epa_recent(df, tbl.num_rows, recent_weeks)
    for row in data.values():
        row["season"] = season_used
    print(f"    Teams: {len(data)}; window {window}")
    return data, season_used

# ── the one sink: R2 ───────────────────────────────────────────────────────────────────────────────────
def r2_url(r2_key):
    account_id = os.environ.get("CLOUDFLARE_ACCOUNT_ID", "")
    if not account_id:
        raise RuntimeError("CLOUDFLARE_ACCOUNT_ID is not set: there is no other place this file is written, so nothing is published")
    return f"https://api.cloudflare.com/client/v4/accounts/{account_id}/r2/buckets/{R2_BUCKET}/objects/{r2_key}"

def r2_token():
    api_token = os.environ.get("CLOUDFLARE_API_TOKEN", "")
    if not api_token:
        raise RuntimeError("CLOUDFLARE_API_TOKEN is not set: there is no other place this file is written, so nothing is published")
    return api_token

def r2_put(r2_key, body):
    """PUT the bytes to the FIELD_DATA bucket. Raises on anything but an explicit success."""
    url, token = r2_url(r2_key), r2_token()
    req = urllib.request.Request(url, data=body, method="PUT", headers={
        "Authorization": f"Bearer {token}",
        "Content-Type": "application/json",
        "Content-Length": str(len(body)),
    })
    with urllib.request.urlopen(req, timeout=30) as r:
        resp = json.loads(r.read())
    if not resp.get("success"):
        raise RuntimeError(f"R2 refused the write of {r2_key}: {resp.get('errors')}")
    print(f"    ✅ R2 write OK → {r2_key} ({len(body):,} bytes)")

def r2_get(r2_key):
    """GET the object's bytes back from the bucket."""
    url, token = r2_url(r2_key), r2_token()
    req = urllib.request.Request(url, method="GET", headers={"Authorization": f"Bearer {token}"})
    with urllib.request.urlopen(req, timeout=30) as r:
        return r.read()

def envelope(data, season, year, updated):
    return {
        "updated": updated,
        # The season the DATA is from. Load-bearing for any consumer label.
        "season": season,
        # The season this run targeted, named so the two are never conflated (team_epa.json's envelope has the same two).
        "targetYear": year,
        "source": SOURCE,
        "sourceDataset": SOURCE,
        "data": data,
    }

def publish(data, season, year, updated, put=r2_put, get=r2_get):
    """Write the table to R2 and read it back. Refuses an empty table (an empty object is indistinguishable, once stored, from a table that
    legitimately has no rows, and it destroys the previous good copy: the defect field-relay-nba 7588b24 fixed for MLB analytics). Returns the key.
    Raises if the write fails or the object read back differs from the one written."""
    if not data:
        raise RuntimeError("0 rows — refusing to overwrite the existing table")
    r2_key = f"nfl/{year}/{FILENAME}"
    body = json.dumps(envelope(data, season, year, updated), separators=(",", ":"), default=str).encode("utf-8")
    put(r2_key, body)
    back = get(r2_key)
    if json.loads(back) != json.loads(body):
        raise RuntimeError(f"read-back of {r2_key} differs from what was written ({len(back):,} bytes read, {len(body):,} written)")
    print(f"    ✅ R2 read-back identical → {r2_key}")
    return r2_key

def main():
    now = datetime.now(timezone.utc)
    year = target_year(now)
    print(f"NFL team EPA, recent window — target year: {year}")
    print(f"Timestamp: {now.isoformat()}")
    data, season = build_team_epa_recent(year)
    r2_key = publish(data, season, year, now.isoformat())
    print(f"\nPublished {len(data)} teams, season {season}, to {r2_key}")

if __name__ == "__main__":
    main()
