#!/usr/bin/env python3
"""Rule 90 for scripts/build-team-epa-recent.py: the aggregation, and the one-sink loud-failing publish.

PORTED 2026-12-03 from jubilant-bassoon `scripts/test-team-epa-recent.py` (field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md item 2): the 12 aggregation checks and
their 13 mutants carry over unchanged in what they assert. ADDED here, because this builder has one sink (R2) and no copy to fall back on, are the checks and mutants for what
the jubilant script did not have to say: it refuses to publish nothing, it raises on a missing credential or an unsuccessful write, it reads the object back and fails on a
difference, its envelope names the season the DATA is from separately from the season the run TARGETED, and its season-year rule and walk-back are the ones the plan names.

Offline: no network, no pyarrow needed (a stub stands in when it is missing; everything under test is pure or driven through injected stand-ins).

THE SEASON IS SYNTHETIC AND THE EXPECTED NUMBERS ARE DERIVED BY HAND, not by running the function:
  AAA v BBB, weeks 1 to 8, 60 plays each side per game.
    AAA offense: epa = week / 10 (0.1 .. 0.8); success 30 of 60 in weeks 1-4, 36 of 60 in weeks 5-8.
    BBB offense: epa = -0.05 * week; success 24 of 60 every week.
    So (window = weeks 5..8): AAA offense recent 0.65, season 0.45, delta 0.2; AAA success 0.6 recent,
    0.55 season over the 480 weekly plays; AAA DEFENSE = BBB's offense: recent -0.325, season -0.225, delta -0.1;
    BBB DEFENSE = AAA's offense: recent 0.65, season 0.45, delta 0.2.
  CCC v DDD, weeks 1-4 and 7-8 (a bye in 5 and 6), 60 plays each side:
    CCC offense epa 0.2 in weeks 1-4, 0.4 in weeks 7-8: recent 0.4 over 2 games, season 0.2667, delta 0.133.
  AAA also has 10 plays with NO week (epa 0.45, success 1): season-to-date only, never the window.
  EEE v FFF, week 8 only, 40 plays each side: under 50 plays, so both are left out.
  Junk that must change nothing: play = 0, a play that is neither pass nor rush (special teams), an epa that is
  None or NaN, all with an extreme epa of 99 for AAA inside the window.
Every mutant below changes ONE thing in a copy of the builder's source and must turn at least one check red;
a mutation whose anchor is missing or not unique fails the run by name (the 2026-09-05 lesson in field-relay-nba)."""
import contextlib, datetime, io, json, math, os, sys, types

HERE = os.path.dirname(os.path.abspath(__file__))
SRC_PATH = os.path.join(HERE, "build-team-epa-recent.py")

try:
    import pyarrow  # noqa: F401
except ImportError:
    pa = types.ModuleType("pyarrow"); pq = types.ModuleType("pyarrow.parquet")
    pa.parquet = pq
    sys.modules["pyarrow"] = pa; sys.modules["pyarrow.parquet"] = pq

def load(source):
    mod = types.ModuleType("build_team_epa_recent_under_test")
    mod.__file__ = SRC_PATH
    exec(compile(source, SRC_PATH, "exec"), mod.__dict__)
    return mod

def season_df():
    cols = {k: [] for k in ("posteam", "defteam", "epa", "play", "success", "pass", "rush", "week")}
    def add(week, pos, dfn, epa, success=0, play=1, passv=1, rushv=0):
        for k, v in zip(cols, (pos, dfn, epa, play, success, passv, rushv, week)):
            cols[k].append(v)
    def game(week, a, b, a_epa, a_succ, b_epa, b_succ, plays=60):
        for i in range(plays):
            add(week, a, b, a_epa, 1 if i < a_succ else 0, passv=1 if i % 2 else 0, rushv=0 if i % 2 else 1)
        for i in range(plays):
            add(week, b, a, b_epa, 1 if i < b_succ else 0, passv=1 if i % 2 else 0, rushv=0 if i % 2 else 1)
    for w in range(1, 9):
        game(w, "AAA", "BBB", w / 10, 30 if w <= 4 else 36, -0.05 * w, 24)
    for w in (1, 2, 3, 4):
        game(w, "CCC", "DDD", 0.2, 30, 0.0, 30)
    for w in (7, 8):
        game(w, "CCC", "DDD", 0.4, 30, 0.0, 30)
    game(8, "EEE", "FFF", 0.1, 20, 0.1, 20, plays=40)
    for _ in range(10):
        add(None, "AAA", None, 0.45, success=1)                           # no week: season-to-date only
    add(8, "AAA", "BBB", 99.0, play=0)                                    # not a play
    add(8, "AAA", "BBB", 99.0, passv=0, rushv=0)                          # special teams: neither pass nor rush
    add(8, "AAA", "BBB", None)                                            # no epa
    add(8, "AAA", "BBB", float("nan"))                                    # NaN epa
    return cols, len(cols["epa"])

class FakeTable:
    """What the builder asks of a pyarrow Table: column_names, num_rows, select(names).to_pydict()."""
    def __init__(self, cols, n):
        self._c, self.num_rows, self.column_names = cols, n, list(cols)
    def select(self, names):
        return FakeTable({k: self._c[k] for k in names}, self.num_rows)
    def to_pydict(self):
        return self._c

class FakeResponse:
    def __init__(self, payload):
        self._p = payload
    def read(self):
        return self._p
    def __enter__(self):
        return self
    def __exit__(self, *a):
        return False

class Env:
    """Set or clear the two credentials for the duration of a check, then restore them."""
    KEYS = ("CLOUDFLARE_ACCOUNT_ID", "CLOUDFLARE_API_TOKEN")
    def __init__(self, **kv):
        self.kv, self.saved = kv, {}
    def __enter__(self):
        for k in self.KEYS:
            self.saved[k] = os.environ.pop(k, None)
        os.environ.update(self.kv)
    def __exit__(self, *a):
        for k in self.KEYS:
            os.environ.pop(k, None)
            if self.saved[k] is not None:
                os.environ[k] = self.saved[k]
        return False

def quiet(fn, *a):
    """Run fn with the builder's progress prints swallowed, so the log shows verdicts and not 31 copies of its chatter."""
    with contextlib.redirect_stdout(io.StringIO()):
        return fn(*a)

def raises(fn, *a, **kw):
    """Returns the exception raised, or None."""
    try:
        fn(*a, **kw)
    except Exception as e:  # noqa: BLE001 - the check wants whatever the code under test raised
        return e
    return None

def check_all(mod):
    """Returns a list of (name, ok, detail)."""
    out = []
    def check(name, ok, detail=""): out.append((name, bool(ok), detail))
    def guarded(name, fn):
        """A check that crashes is red with the reason shown, and does not stop the others."""
        try:
            fn()
        except Exception as e:  # noqa: BLE001
            check(name, False, f"{type(e).__name__}: {e}")
    df, n = season_df()
    try:
        data, window = mod.aggregate_team_epa_recent(df, n)
    except Exception as e:  # a mutant that crashes is red, with the reason shown
        return [("the aggregation runs", False, f"{type(e).__name__}: {e}")]
    near = lambda a, b: a is not None and b is not None and math.isclose(a, b, abs_tol=0.0005)
    check("the window is the 4 most recent weeks: 5 to 8", window == {"fromWeek": 5, "toWeek": 8}, str(window))
    check("teams under 50 offensive plays (EEE, FFF: 40 each) are left out; the other four are kept",
          sorted(data) == ["AAA", "BBB", "CCC", "DDD"], str(sorted(data)))
    a = data.get("AAA", {})
    check("AAA offense: recent 0.65, season-to-date 0.45, delta 0.2",
          near(a.get("recent", {}).get("offEpaPerPlay"), 0.65) and near(a.get("seasonToDate", {}).get("offEpaPerPlay"), 0.45) and near(a.get("delta", {}).get("offEpaPerPlay"), 0.2), str(a))
    check("AAA plays: 240 in the window (4 games of 60), 490 season-to-date (480 plus the 10 with no week)",
          a.get("recent", {}).get("offPlays") == 240 and a.get("seasonToDate", {}).get("offPlays") == 490, str(a))
    check("AAA success rate: recent 0.6; season-to-date 274 of 490 = 0.559 (the no-week plays count there only); delta 0.041",
          near(a.get("recent", {}).get("offSuccessRate"), 0.6) and near(a.get("seasonToDate", {}).get("offSuccessRate"), 0.559) and near(a.get("delta", {}).get("offSuccessRate"), 0.041), str(a))
    check("AAA defense is BBB's offense: recent -0.325, season-to-date -0.225, delta -0.1",
          near(a.get("recent", {}).get("defEpaPerPlay"), -0.325) and near(a.get("seasonToDate", {}).get("defEpaPerPlay"), -0.225) and near(a.get("delta", {}).get("defEpaPerPlay"), -0.1), str(a))
    b = data.get("BBB", {})
    check("BBB defense is AAA's offense: recent 0.65, season-to-date 0.45, delta 0.2 (the no-week plays carry no defteam)",
          near(b.get("recent", {}).get("defEpaPerPlay"), 0.65) and near(b.get("seasonToDate", {}).get("defEpaPerPlay"), 0.45) and near(b.get("delta", {}).get("defEpaPerPlay"), 0.2), str(b))
    check("AAA played 4 games in the window", a.get("window", {}).get("games") == 4, str(a.get("window")))
    c = data.get("CCC", {})
    check("CCC had a bye in weeks 5 and 6: 2 games in the window, recent 0.4, season-to-date 0.267, delta 0.133",
          c.get("window", {}).get("games") == 2 and near(c.get("recent", {}).get("offEpaPerPlay"), 0.4) and near(c.get("seasonToDate", {}).get("offEpaPerPlay"), 0.2667) and near(c.get("delta", {}).get("offEpaPerPlay"), 0.1333), str(c))
    check("every row carries its window and all three blocks, and nothing else",
          all(sorted(r) == ["delta", "recent", "seasonToDate", "team", "window"] for r in data.values()), str([sorted(r) for r in data.values()][:1]))
    # an unreadable or absent week: nothing to window
    nw = dict(df); nw["week"] = [None] * n
    check("with no week on any play there is no window and nothing is published", mod.aggregate_team_epa_recent(nw, n) == ({}, None), "not empty")
    d2, w2 = mod.aggregate_team_epa_recent(df, n, recent_weeks=20)
    check("a window longer than the data starts at week 1 (delta of the EPA mean is 0 for AAA: the same plays but the no-week ones)",
          w2 == {"fromWeek": 1, "toWeek": 8} and near(d2.get("AAA", {}).get("delta", {}).get("offEpaPerPlay"), 0.0), str(w2))

    # ── the season year: August to December is that year, January to July is the one before ──────────────────────
    def season_year():
        D = datetime.datetime
        got = {d: mod.target_year(D(*d, tzinfo=datetime.timezone.utc)) for d in ((2026, 12, 3), (2026, 8, 1), (2026, 7, 31), (2027, 1, 15))}
        check("target year: 2026-12-03 is 2026; 2026-08-01 is 2026; 2026-07-31 is 2025; 2027-01-15 is 2026",
              got == {(2026, 12, 3): 2026, (2026, 8, 1): 2026, (2026, 7, 31): 2025, (2027, 1, 15): 2026}, str(got))
    guarded("target year", season_year)

    # ── the walk-back: a season not yet published falls back to the latest one that is, three years at most ──────
    def walkback():
        tried = []
        def fake_fetch(url):
            tried.append(url.rsplit("_", 1)[-1])
            if url.endswith("_2026.parquet"):
                raise OSError("404")
            return "TABLE"
        mod.fetch_parquet = fake_fetch
        got = mod.walkback_parquet("pbp", "play_by_play", 2026)
        check("a season that is not published yet falls back to the previous one, and says which it used", got == ("TABLE", 2025) and tried == ["2026.parquet", "2025.parquet"], f"{got} {tried}")
        tried.clear()
        mod.fetch_parquet = lambda url: (tried.append(url), (_ for _ in ()).throw(OSError("404")))[1]
        got = mod.walkback_parquet("pbp", "play_by_play", 2026)
        check("nothing published in the four seasons from 2026 back to 2023: (None, None) after exactly four attempts", got == (None, None) and len(tried) == 4, f"{got} {len(tried)}")
    guarded("walk-back", walkback)

    # ── build: the season on every row is the season of the DATA ──────────────────────────────────────────────
    def build():
        mod.walkback_parquet = lambda subdir, stem, year, max_lookback=3: (FakeTable(*season_df()), 2025)
        rows, used = mod.build_team_epa_recent(2026)
        check("build: every row's `season` is the season the data came from (2025 for a 2026 target), and the season is returned",
              used == 2025 and rows and all(r.get("season") == 2025 for r in rows.values()), f"{used} {[r.get('season') for r in rows.values()][:2]}")
        no_week = {k: v for k, v in season_df()[0].items() if k != "week"}
        mod.walkback_parquet = lambda subdir, stem, year, max_lookback=3: (FakeTable(no_week, len(no_week["epa"])), 2025)
        got = mod.build_team_epa_recent(2026)
        check("build: a parquet with no `week` column yields ({}, None), which `publish` then refuses", got == ({}, None), str(got))
        mod.walkback_parquet = lambda subdir, stem, year, max_lookback=3: (None, None)
        got = mod.build_team_epa_recent(2026)
        check("build: no published season at all yields ({}, None)", got == ({}, None), str(got))
    guarded("build", build)

    # ── publish: one sink, no copy, so every failure is loud ──────────────────────────────────────────────────
    sample = {"AAA": {"team": "AAA", "season": 2025}}
    def publish_paths():
        writes = {}
        def put(k, body): writes[k] = body
        key = mod.publish(sample, 2025, 2026, "2026-12-03T07:30:00+00:00", put=put, get=lambda k: writes[k])
        check("publish writes nfl/<targetYear>/team_epa_recent.json and returns that key", key == "nfl/2026/team_epa_recent.json" and list(writes) == ["nfl/2026/team_epa_recent.json"], f"{key} {list(writes)}")
        env = json.loads(writes["nfl/2026/team_epa_recent.json"])
        check("the envelope is exactly {updated, season, targetYear, source, sourceDataset, data}, season the DATA's (2025) and targetYear the run's (2026)",
              sorted(env) == ["data", "season", "source", "sourceDataset", "targetYear", "updated"] and env["season"] == 2025 and env["targetYear"] == 2026
              and env["source"] == "nflverse pbp aggregate" and env["sourceDataset"] == "nflverse pbp aggregate" and env["updated"] == "2026-12-03T07:30:00+00:00" and env["data"] == sample, str(env))
    guarded("publish paths", publish_paths)
    def publish_empty():
        calls = []
        e = raises(mod.publish, {}, 2025, 2026, "t", put=lambda k, b: calls.append(k), get=lambda k: b"{}")
        check("publish refuses an empty table with an error and writes nothing", isinstance(e, RuntimeError) and "refusing" in str(e) and calls == [], f"{e!r} {calls}")
    guarded("publish empty", publish_empty)
    def publish_readback():
        stored = {}
        def put(k, body): stored[k] = body
        e = raises(mod.publish, sample, 2025, 2026, "t", put=put, get=lambda k: b'{"updated":"other"}')
        check("publish fails when the object read back differs from the one written", isinstance(e, RuntimeError) and "differs" in str(e), repr(e))
    guarded("publish read-back", publish_readback)
    def publish_put_fails():
        reads = []
        def put(k, body): raise OSError("403 forbidden")
        e = raises(mod.publish, sample, 2025, 2026, "t", put=put, get=lambda k: reads.append(k) or b"{}")
        check("publish does not swallow a failed write, and does not go on to read", isinstance(e, OSError) and reads == [], f"{e!r} {reads}")
    guarded("publish put fails", publish_put_fails)

    # ── r2_put: a missing credential or an unsuccessful answer raises; a good one is PUT to the right object ──────
    def r2():
        import urllib.request as ur
        real = ur.urlopen
        try:
            seen = {}
            def ok(req, timeout=None):
                seen["url"], seen["method"], seen["auth"], seen["body"] = req.full_url, req.get_method(), req.get_header("Authorization"), req.data
                return FakeResponse(b'{"success": true}')
            ur.urlopen = ok
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123", CLOUDFLARE_API_TOKEN="tok456"):
                e = raises(mod.r2_put, "nfl/2026/team_epa_recent.json", b'{"a":1}')
            check("r2_put PUTs the bytes to the account's field-relay-data bucket at the key, with the bearer token",
                  e is None and seen.get("method") == "PUT" and seen.get("auth") == "Bearer tok456" and seen.get("body") == b'{"a":1}'
                  and seen.get("url") == "https://api.cloudflare.com/client/v4/accounts/acct123/r2/buckets/field-relay-data/objects/nfl/2026/team_epa_recent.json", f"{e!r} {seen}")
            ur.urlopen = lambda req, timeout=None: FakeResponse(b'{"success": false, "errors": [{"code": 10000}]}')
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123", CLOUDFLARE_API_TOKEN="tok456"):
                e = raises(mod.r2_put, "k", b"{}")
            check("r2_put raises when Cloudflare answers success: false", isinstance(e, RuntimeError) and "refused" in str(e), repr(e))
            ur.urlopen = lambda req, timeout=None: FakeResponse(b'{"errors": []}')
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123", CLOUDFLARE_API_TOKEN="tok456"):
                e = raises(mod.r2_put, "k", b"{}")
            check("r2_put raises when the answer carries no success field at all", isinstance(e, RuntimeError), repr(e))
            ur.urlopen = lambda req, timeout=None: (_ for _ in ()).throw(OSError("connection reset"))
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123", CLOUDFLARE_API_TOKEN="tok456"):
                e = raises(mod.r2_put, "k", b"{}")
            check("r2_put does not swallow a network error", isinstance(e, OSError), repr(e))
            calls = []
            ur.urlopen = lambda req, timeout=None: calls.append(req) or FakeResponse(b'{"success": true}')
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123"):
                e1 = raises(mod.r2_put, "k", b"{}")
            with Env(CLOUDFLARE_API_TOKEN="tok456"):
                e2 = raises(mod.r2_put, "k", b"{}")
            check("a missing CLOUDFLARE_API_TOKEN, or a missing CLOUDFLARE_ACCOUNT_ID, raises naming the variable, and no request is made",
                  isinstance(e1, RuntimeError) and "CLOUDFLARE_API_TOKEN" in str(e1) and isinstance(e2, RuntimeError) and "CLOUDFLARE_ACCOUNT_ID" in str(e2) and calls == [], f"{e1!r} {e2!r} {len(calls)}")
            ur.urlopen = lambda req, timeout=None: FakeResponse(b'{"x":1}')
            with Env(CLOUDFLARE_ACCOUNT_ID="acct123", CLOUDFLARE_API_TOKEN="tok456"):
                got = mod.r2_get("nfl/2026/team_epa_recent.json")
            check("r2_get returns the object's bytes", got == b'{"x":1}', repr(got))
        finally:
            ur.urlopen = real
    guarded("r2", r2)

    # ── main: it does not catch what publish raises ───────────────────────────────────────────────────────────
    def main_loud():
        mod.build_team_epa_recent = lambda year: (sample, 2025)
        with Env():
            e = raises(mod.main)
        check("main with no credentials ends in an error, not a printed warning and a normal exit", isinstance(e, RuntimeError) and "CLOUDFLARE" in str(e), repr(e))
    guarded("main", main_loud)
    return out

# ── mutants of the builder's source ────────────────────────────────────────────────────────────────────────
MUTANTS = [
    ("the window starts one week early", "from_week = max(1, max_week - recent_weeks + 1)", "from_week = max(1, max_week - recent_weeks)"),
    ("the window starts one week late", "from_week = max(1, max_week - recent_weeks + 1)", "from_week = max(1, max_week - recent_weeks + 2)"),
    ("delta is season minus recent", 'delta(mr["off"], ms["off"])', 'delta(ms["off"], mr["off"])'),
    ("a play with no week counts in the window", "in_window = wk is not None and wk >= from_week", "in_window = wk is None or wk >= from_week"),
    ("the season-to-date side only sees the window", "for tbl in ((season, recent) if in_window else (season,)):", "for tbl in ((recent,) if in_window else (season,)):"),
    ("games is the number of plays, not weeks", '"games": len(sr["weeks"])', '"games": sr["off_n"]'),
    ("the 50-play floor is gone", 'if ss is None or sr["off_n"] < 50 or ss["off_n"] < 50:', "if ss is None:"),
    ("special-teams plays count (neither pass nor rush)", "        if safe_int(passv[i], 0) != 1 and safe_int(rushv[i], 0) != 1:\n            continue\n        ef = safe_float(epa[i], 4)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)", "        ef = safe_float(epa[i], 4)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)"),
    ("rows that are not plays count", "        if safe_int(play[i], 0) != 1:\n            continue\n        if safe_int(passv[i], 0) != 1 and safe_int(rushv[i], 0) != 1:\n            continue\n        ef = safe_float(epa[i], 4)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)", "        if safe_int(passv[i], 0) != 1 and safe_int(rushv[i], 0) != 1:\n            continue\n        ef = safe_float(epa[i], 4)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)"),
    ("the defensive side is added to the offensive tally", 's = slot(tbl, str(dt)); s["def_epa"] += ef; s["def_n"] += 1', 's = slot(tbl, str(dt)); s["off_epa"] += ef; s["off_n"] += 1'),
    ("every play counts as a success", 's = slot(tbl, str(pt)); s["off_epa"] += ef; s["off_n"] += 1; s["succ"] += sc; s["succ_n"] += 1', 's = slot(tbl, str(pt)); s["off_epa"] += ef; s["off_n"] += 1; s["succ"] += 1; s["succ_n"] += 1'),
    ("epa is rounded to one place, not four", "ef = safe_float(epa[i], 4)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)", "ef = safe_float(epa[i], 1)\n        if ef is None:\n            continue\n        wk = safe_int(weekv[i], 0)"),
    ("the window is never reported", 'return data, {"fromWeek": from_week, "toWeek": max_week}', "return data, None"),
    # ── added here: the sink, the envelope, the season rule, the walk-back ──
    ("an empty table is published", "    if not data:\n        raise RuntimeError(", "    if False:\n        raise RuntimeError("),
    ("the read-back is not compared", "    if json.loads(back) != json.loads(body):", "    if False:"),
    ("a failed write is printed and the job goes on", "    put(r2_key, body)\n", "    try:\n        put(r2_key, body)\n    except Exception as e:\n        print(e)\n"),
    ("main prints a publish failure and exits normally", "    r2_key = publish(data, season, year, now.isoformat())\n", "    try:\n        r2_key = publish(data, season, year, now.isoformat())\n    except Exception as e:\n        print(e)\n        return\n"),
    ("the object is keyed by the data's season, not the target year", 'r2_key = f"nfl/{year}/{FILENAME}"', 'r2_key = f"nfl/{season}/{FILENAME}"'),
    ("the envelope's season is the target year", '"season": season,', '"season": year,'),
    ("the envelope's targetYear is the data's season", '"targetYear": year,', '"targetYear": season,'),
    ("the envelope is renamed", '"sourceDataset": SOURCE,', '"sourceDatasets": SOURCE,'),
    ("an unsuccessful R2 answer is accepted", '    if not resp.get("success"):', "    if False:"),
    ("a missing token is not an error", "    if not api_token:", "    if False:"),
    ("a missing account id is not an error", "    if not account_id:", "    if False:"),
    ("the PUT is a POST", 'method="PUT"', 'method="POST"'),
    ("the season year turns over in September", "return now.year if now.month >= 8 else now.year - 1", "return now.year if now.month >= 9 else now.year - 1"),
    ("the season year is always the calendar year", "return now.year if now.month >= 8 else now.year - 1", "return now.year"),
    ("the walk-back stops after one season", "for cand in range(year, year - max_lookback - 1, -1):", "for cand in range(year, year - 1, -1):"),
    ("the walk-back tries one season too few", "for cand in range(year, year - max_lookback - 1, -1):", "for cand in range(year, year - max_lookback, -1):"),
    ("each row's season is the target year, not the data's", 'row["season"] = season_used', 'row["season"] = year'),
    ("a parquet with no week column is let through", '    if "week" not in tbl.column_names:\n        print("    ⛔ play_by_play has no `week` column — nothing to window")\n        return {}, None\n', ""),
]

def main():
    source = open(SRC_PATH, encoding="utf-8").read()
    base = quiet(check_all, load(source))
    for name, ok, detail in base:
        print(f"{'PASS' if ok else 'FAIL'}  {name}" + ("" if ok else f"\n      -> {detail}"))
    passed = sum(1 for _, ok, _ in base if ok)
    print(f"\n{passed}/{len(base)} checks passed")
    if passed != len(base):
        return 1
    survived = harness = 0
    for name, old, new in MUTANTS:
        if source.count(old) != 1:
            print(f"HARNESS ERROR  {name}: its anchor occurs {source.count(old)} times, not once; nothing was mutated")
            harness += 1
            continue
        mutated = source.replace(old, new)
        if mutated == source:
            print(f"HARNESS ERROR  {name}: the replacement is the anchor itself; nothing was mutated")
            harness += 1
            continue
        red = [n for n, ok, _ in quiet(check_all, load(mutated)) if not ok]
        print(f"{'CAUGHT  ' if red else 'SURVIVED'} {name} ({len(red)} red)")
        if not red:
            survived += 1
    print(f"\nmutation: {len(MUTANTS) - survived - harness}/{len(MUTANTS)} caught; {survived} survived; {harness} harness error(s)")
    print(f"COVERAGE: the builder's aggregation, season-year rule, walk-back, build, publish, r2_put, r2_get and main, with the network and R2 replaced by stand-ins. NOT exercised: a real R2 write (the workflow's first dispatch is that test), a real nflverse download, the parquet reader.")
    return 0 if survived == 0 and harness == 0 else 1

if __name__ == "__main__":
    sys.exit(main())
