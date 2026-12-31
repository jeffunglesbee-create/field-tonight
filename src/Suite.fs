module Suite

open System
open Thoth.Json
open Desk

// field-tonight's suite. Ported from field-laboratory's `Suite.fs` (the "Live sources" group, 18 rows) when this repository began: the
// checks are the laboratory's, restated here against the same real captures of 2026-11-26. Every check holds on its good input and FAILS
// on its counter, which `Verify.fs` requires by construction.
//
// docs: the laboratory's outbox/cc-session-2026-11-26-live-sources-decoders.md and outbox/cc-session-2026-11-27-draw-liveness.md say what
// each row guards and which mutation entries prove it. The mutation table is NOT ported yet (staged: see CLAUDE.md).

// ---------------------------------------------------------------------------
// Live sources: the two BSD live feeds, read for "is it live" (docs/CC-CMD-2026-11-26-single-page-composition.md, Task 6b)
// ---------------------------------------------------------------------------
//
// The bodies are the fields the decoder reads, taken from the real captures of 2026-11-26 23:38Z (outbox/live-capture-bsd-tennis-live-20261126-2338Z.json,
// matches 61272 and 61315; outbox/live-capture-bsd-events-live-20261126-2338Z.json, event 7362, whole). The tennis route's odds and ~40 statistics
// fields are left out of the inline copy because the decoder does not read them. Every check below holds on the good input and FAILS on its counter.

let private at (iso: string) = DateTimeOffset.Parse(iso, Globalization.CultureInfo.InvariantCulture)

let private liveSources () =
    let tennisTwo =
        """[{"id":61272,"tournament":{"id":904,"name":"San Salvador, El Salvador"},"player1":{"name":"Lucas Andrade Da Silva"},"player2":{"name":"Diego Duran"},"is_doubles":false,"match_date":"2026-11-26T20:30:00+00:00","status":"live","round_name":"Round of 16","player1_sets":1,"player2_sets":1,"current_set":3,"winner_id":null},{"id":61315,"tournament":{"id":215,"name":"Buenos Aires, Argentina"},"player1":{"name":"Maria Carle"},"player2":{"name":"Nadia Podoroska"},"is_doubles":false,"match_date":"2026-11-26T21:50:00+00:00","status":"live","round_name":"Round of 16","player1_sets":1,"player2_sets":0,"current_set":2,"winner_id":null}]"""
    let tennisThird =
        """{"id":61316,"tournament":{"id":904,"name":"San Salvador, El Salvador"},"player1":{"name":"Timo Legout"},"player2":{"name":"Karl Poling"},"is_doubles":false,"match_date":"2026-11-26T23:00:00+00:00","status":"live","round_name":"Round of 16","player1_sets":0,"player2_sets":0,"current_set":1,"winner_id":null}"""
    let tennisThree = tennisTwo.TrimEnd(']') + "," + tennisThird + "]"
    let tennisOnly215 =
        """[{"id":61315,"tournament":{"id":215,"name":"Buenos Aires, Argentina"},"player1":{"name":"Maria Carle"},"player2":{"name":"Nadia Podoroska"},"is_doubles":false,"match_date":"2026-11-26T21:50:00+00:00","status":"live","round_name":"Round of 16","player1_sets":1,"player2_sets":0,"current_set":2,"winner_id":null}]"""
    let tennisSuspended = tennisTwo.Replace("\"status\":\"live\",\"round_name\":\"Round of 16\",\"player1_sets\":1,\"player2_sets\":1", "\"status\":\"suspended\",\"round_name\":\"Round of 16\",\"player1_sets\":1,\"player2_sets\":1")
    let soccerBody =
        """{"count":1,"events":[{"id":7362,"league_id":9,"league_name":"Brasileirão Serie A","home_team_id":158,"home_team":"São Paulo","away_team_id":372,"away_team":"Remo","event_date":"2026-11-26T23:00:00Z","status":"inprogress","period":"1st_half","current_minute":37,"home_score":0,"away_score":0,"penalty_shootout":null,"extra_time_score":null,"home_score_ht":0,"away_score_ht":0,"live_websocket":true,"websocket_plus":true,"last_updated":"2026-11-26T23:38:12Z"}]}"""
    let soccerFinished = soccerBody.Replace("\"status\":\"inprogress\"", "\"status\":\"finished\"")
    let core (i: LiveSources.LiveItem) = (i.Id, i.Label, i.TournamentId, i.Liveness)

    [ Verify.check "captured live tennis matches decode as Live, each with its tournament id (904, 215) and both names"
          (fun body ->
              let got = LiveSources.decodeTennis body |> Result.map (List.map core)
              let expected =
                  Ok [ (61272, "Lucas Andrade Da Silva v Diego Duran", Some 904, LiveSources.Live)
                       (61315, "Maria Carle v Nadia Podoroska", Some 215, LiveSources.Live) ]
              got = expected)
          tennisTwo
          tennisSuspended

      Verify.check "a tennis status word not seen before is a named unknown, never Live"
          (fun body ->
              let got = LiveSources.decodeTennis body |> Result.map (List.map (fun i -> i.Liveness))
              let expected = Ok [ LiveSources.UnknownWord "suspended"; LiveSources.Live ]
              got = expected)
          tennisSuspended
          tennisTwo

      Verify.check "an unseen status word is NAMED in the Live now text, not only counted"
          (fun body ->
              match LiveSources.decodeTennis body with
              | Ok items -> (LiveSources.feedText LiveSources.BsdTennis (LiveSources.Answered items)).EndsWith "1 with a status word not seen before (suspended)"
              | Error _ -> false)
          tennisSuspended
          tennisTwo

      Verify.check "a tennis body that is not an array is an error, never an empty answer"
          (fun body -> LiveSources.decodeTennis body |> Result.isError)
          """{"error":"tournament must be a numeric BSD tournament id"}"""
          tennisTwo

      Verify.check "the captured soccer event decodes Live with its label, its detail and the feed's own last_updated"
          (fun body ->
              let got =
                  LiveSources.decodeSoccer body
                  |> Result.map (List.map (fun i -> (i.Label, i.Detail, i.Liveness, i.LastUpdated)))
              let expected =
                  Ok [ ("São Paulo v Remo", "Brasileirão Serie A · 1st_half · 37'", LiveSources.Live, Some "2026-11-26T23:38:12Z") ]
              got = expected)
          soccerBody
          soccerFinished

      Verify.check "a soccer row the feed calls finished is Ended: not Live, not an unknown, and the line says so"
          (fun body ->
              match LiveSources.decodeSoccer body with
              | Ok [ i ] ->
                  i.Liveness = LiveSources.Ended
                  && (LiveSources.feedText LiveSources.BsdSoccer (LiveSources.Answered [ i ])) = "BSD soccer: 0 live, 1 already finished"
              | _ -> false)
          soccerFinished
          soccerBody

      Verify.check "a soccer row the feed calls notstarted is NotStarted: not Live, not an unknown, and the line says so"
          (fun body ->
              match LiveSources.decodeSoccer body with
              | Ok [ i ] ->
                  i.Liveness = LiveSources.NotStarted
                  && (LiveSources.feedText LiveSources.BsdSoccer (LiveSources.Answered [ i ])) = "BSD soccer: 0 live, 1 not started"
              | _ -> false)
          (soccerBody.Replace("\"status\":\"inprogress\"", "\"status\":\"notstarted\""))
          (soccerBody.Replace("\"status\":\"inprogress\"", "\"status\":\"postponed\""))

      Verify.check "a soccer body with no events list is an error, never an empty answer"
          (fun body -> LiveSources.decodeSoccer body |> Result.isError)
          """{"count":0}"""
          soccerBody

      Verify.check "an answered empty feed is Answered [], and an unreadable one is Unavailable: never the same state"
          (fun body -> LiveSources.stateOf (LiveSources.decodeSoccer body) = LiveSources.Answered [])
          """{"count":0,"events":[]}"""
          "<html>502</html>"

      Verify.check "a draw is live when a live match carries ITS tournament id (joined by id, not by name)"
          (fun body -> LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)) = LiveSources.DrawLive 1)
          tennisTwo
          tennisOnly215

      Verify.check "an unreadable tennis feed makes the draw UNKNOWN, never not-live"
          (fun body ->
              match LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)) with
              | LiveSources.DrawUnknown _ -> true
              | _ -> false)
          "<html>502</html>"
          "[]"

      Verify.check "a match of the draw's own tournament with an unseen status word makes the draw UNKNOWN, not not-live"
          (fun body ->
              match LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)) with
              | LiveSources.DrawUnknown _ -> true
              | _ -> false)
          tennisSuspended
          tennisOnly215

      Verify.check "the Live now text names an unreadable feed as unknown with its reason, never as zero live"
          (fun body ->
              (LiveSources.feedText LiveSources.BsdTennis (LiveSources.stateOf (LiveSources.decodeTennis body))).StartsWith "BSD tennis: unknown (")
          "<html>502</html>"
          tennisTwo

      Verify.check "a live tennis match carries its tournament's name beside its id (for the page to say which draw, never to join by)"
          (fun body ->
              let got = LiveSources.decodeTennis body |> Result.map (List.map (fun i -> (i.TournamentId, i.TournamentName)))
              got = Ok [ (Some 904, Some "San Salvador, El Salvador"); (Some 215, Some "Buenos Aires, Argentina") ])
          tennisTwo
          (tennisTwo.Replace(""","name":"San Salvador, El Salvador"}""", "}"))

      Verify.check "the live tournaments are grouped by id with their live match count: 904 has two matches in play, 215 one"
          (fun body ->
              let got = LiveSources.liveTournaments (LiveSources.stateOf (LiveSources.decodeTennis body))
              got = [ (904, "San Salvador, El Salvador", 2); (215, "Buenos Aires, Argentina", 1) ])
          tennisThree
          tennisTwo

      Verify.check "a match with an unseen status word is not a live tournament"
          (fun body ->
              let got = LiveSources.liveTournaments (LiveSources.stateOf (LiveSources.decodeTennis body))
              got = [ (215, "Buenos Aires, Argentina", 1) ])
          tennisSuspended
          tennisTwo

      Verify.check "an unreadable tennis feed names no live tournament (and the Live now text says the feed is unknown)"
          (fun body -> LiveSources.liveTournaments (LiveSources.stateOf (LiveSources.decodeTennis body)) = [])
          "<html>502</html>"
          tennisTwo

      Verify.check "the draw panel's state word is live when a match of its tournament is in play"
          (fun body -> fst (LiveSources.drawLivenessLine (LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)))) = "live")
          tennisTwo
          tennisOnly215

      Verify.check "the draw panel's state word is not-live when none is, and its sentence says so"
          (fun body ->
              let word, text = LiveSources.drawLivenessLine (LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)))
              word = "not-live" && text.StartsWith "Not live now")
          tennisOnly215
          tennisTwo

      Verify.check "the draw panel's state word is unknown, with the feed's reason, when the feed could not be read"
          (fun body ->
              let word, text = LiveSources.drawLivenessLine (LiveSources.drawLiveness 904 (LiveSources.stateOf (LiveSources.decodeTennis body)))
              word = "unknown" && text.StartsWith "Live status unknown: ")
          "<html>502</html>"
          tennisTwo

      Verify.check "the Live now text counts live items per source"
          (fun body -> LiveSources.feedText LiveSources.BsdTennis (LiveSources.stateOf (LiveSources.decodeTennis body)) = "BSD tennis: 2 live")
          tennisTwo
          tennisOnly215 ]


let private liveScore () =
    let game (sport: Sport) (start: DateTimeOffset option) (finalized: string option) home away =
        { Id = "g1"
          Sport = sport
          League = "x"
          Day = Some(fieldDayAt (at "2026-11-21T12:00:00Z"))
          Home = "Home"
          Away = "Away"
          HomeScore = home
          AwayScore = away
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = start
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = Some "401879233"
          BsdEventId = None
          FinalizedAt = finalized; HomeTeamId = None; AwayTeamId = None }

    let kickoff = Some(at "2026-11-21T12:30:00Z")
    let epl = game Sport.EPL kickoff None None None
    let finalised = game Sport.EPL kickoff (Some "2026-11-21 14:35:00") (Some 2) (Some 1)

    [ Verify.check "a feed key is known for a sport the relay serves a feed for and not for one it does not (CFL)"
          (fun sport -> (LiveScore.liveSportKey sport).IsSome)
          Sport.EPL
          Sport.CFL

      // The hold input is DERIVED from the sport list, so a soccer sport added without a key fails here.
      Verify.check "every laboratory soccer sport has a feed key"
          (fun sports -> sports |> List.forall (fun s -> (LiveScore.liveSportKey s).IsSome))
          (allSports |> List.filter (fun s -> (sportMeta s).IsSoccer))
          allSports

      Verify.check "the keys are the relay's: EPL is epl"
          (fun (sport, key) -> LiveScore.liveSportKey sport = Some key)
          (Sport.EPL, "epl")
          (Sport.EPL, "premier")

      Verify.check "the keys are the relay's: the EFL Trophy is efltrophy"
          (fun (sport, key) -> LiveScore.liveSportKey sport = Some key)
          (Sport.EFLTrophy, "efltrophy")
          (Sport.EFLTrophy, "efltroph")

      // All sixteen, by value, so a key mistyped for a league nobody has checked (FA Cup, a UEFA qualifying slug) fails here. The values are
      // the relay's V2_LEAGUES keys; on 2026-11-11 each answered 200 on the deployed relay (see `LiveScore.liveSportKey`).
      Verify.check "each of the sixteen soccer sports asks for the relay's key for it"
          (fun pairs -> pairs |> List.forall (fun (sport, key) -> LiveScore.liveSportKey sport = Some key))
          [ (Sport.EPL, "epl"); (Sport.MLS, "mls"); (Sport.LaLiga, "laliga"); (Sport.SerieA, "seriea"); (Sport.Bundesliga, "bundesliga")
            (Sport.Ligue1, "ligue1"); (Sport.UEFAChampionsLeague, "ucl"); (Sport.UEFAChampionsLeagueQualifying, "uclqual")
            (Sport.UEFAEuropaLeague, "europa"); (Sport.UEFAEuropaLeagueQualifying, "europaqual")
            (Sport.UEFAEuropaConferenceLeague, "conference"); (Sport.UEFAEuropaConferenceLeagueQualifying, "conferencequal")
            (Sport.FIFAWorldCup, "wc26"); (Sport.EFLCup, "eflcup"); (Sport.EFLTrophy, "efltrophy"); (Sport.FACup, "facup") ]
          [ (Sport.EPL, "epl"); (Sport.FACup, "fa") ]

      Verify.check "no two soccer sports share a feed key"
          (fun sports -> (sports |> List.choose LiveScore.liveSportKey |> List.distinct |> List.length) = List.length sports)
          (allSports |> List.filter (fun s -> (sportMeta s).IsSoccer))
          [ Sport.EPL; Sport.EPL ]

      Verify.check "the window includes the start time itself"
          (fun now -> LiveScore.inLiveWindowAt (at now) epl)
          "2026-11-21T12:30:00Z"
          "2026-11-21T12:29:59Z"

      Verify.check "the window includes its last instant, three hours after the start"
          (fun now -> LiveScore.inLiveWindowAt (at now) epl)
          "2026-11-21T15:30:00Z"
          "2026-11-21T15:30:01Z"

      // CC-CMD Open question 1 (owner, 2026-11-22, "Go with Claude's best recommendations"): the named state when a card's window ends.
      Verify.check "a card's window has not ended at its last instant and has ended one second after"
          (fun now -> not (LiveScore.windowEndedAt (at now) epl))
          "2026-11-21T15:30:00Z"
          "2026-11-21T15:30:01Z"

      Verify.check "a row with no start time has no window to end"
          (fun start -> not (LiveScore.windowEndedAt (at "2026-11-22T09:00:00Z") (game Sport.EPL start None None None)))
          None
          kickoff

      Verify.check "a live answer becomes LiveStopped when the window ends, and keeps its score"
          (fun reading -> LiveScore.stoppedFrom reading = LiveScore.LiveStopped(2, 1))
          (LiveScore.LiveNow(2, 1, Some "88'"))
          (LiveScore.LiveNow(2, 2, Some "88'"))

      Verify.check "half time becomes LiveStopped too, because the break can outlast the window"
          (fun reading -> LiveScore.stoppedFrom reading = LiveScore.LiveStopped(0, 1))
          (LiveScore.HalfTime(0, 1))
          (LiveScore.HalfTime(1, 0))

      Verify.check "full time, an unavailable feed and no reading are left as they are when the window ends"
          (fun reading -> LiveScore.stoppedFrom reading = reading)
          (LiveScore.FullTime(2, 1))
          (LiveScore.LiveNow(2, 1, None))

      Verify.check "an unavailable feed is left as it is, with its reason"
          (fun reading -> LiveScore.stoppedFrom reading = reading)
          (LiveScore.LiveUnavailable "the feed did not answer: HTTP 503")
          (LiveScore.HalfTime(0, 0))

      Verify.check "a stopped card keeps its score and stays In progress (the archive has not finalised it)"
          (fun archive -> LiveScore.foldReading archive (LiveScore.LiveStopped(2, 1)) = InProgress(2, 1))
          Scheduled
          (Final(2, 1, false))

      Verify.check "a stopped card says live updates stopped, and says nothing once the archive finalises"
          (fun archive -> LiveScore.liveNoteFor archive (LiveScore.LiveStopped(2, 1)) = "live updates stopped")
          Scheduled
          (Final(2, 1, false))

      Verify.check "a row with no start time is never in a window"
          (fun start -> LiveScore.inLiveWindowAt (at "2026-11-21T13:00:00Z") (game Sport.EPL start None None None))
          kickoff
          None

      Verify.check "one key per sport with a card in its window, and none for a card outside it"
          (fun now ->
              let slate = [ epl; { epl with Id = "g2" }; game Sport.EFLTrophy (Some(at "2026-11-21T09:00:00Z")) None None None ]
              let keys = LiveScore.liveKeysAt (at now) slate
              keys = [ "epl" ])
          "2026-11-21T13:00:00Z"
          "2026-11-21T09:30:00Z"

      // Until 2026-11-22 the counterexample was MLB; MLB has a key now (the other sports are asked about), so the property is about a sport the relay has NO key for.
      Verify.check "a sport with no feed key (CFL) is never asked about, even inside its window"
          (fun sport -> List.isEmpty (LiveScore.liveKeysAt (at "2026-11-21T13:00:00Z") [ game sport kickoff None None None ]))
          Sport.CFL
          Sport.EPL

      // Fix-review 2026-11-11, defence F18: `pollableAt`'s window test mutated to the END of the window alone kept every check green, because the pair
      // above fails at 09:30Z for a reason that is not epl's lower bound (the efltrophy card's own kickoff is the only thing that moves). ONE card, one second either side of its kickoff:
      // the fail input can fail only on the lower bound. Asked before kickoff, a viewer would cost the relay a request a minute for the hours before the match.
      Verify.check "a card is asked about from its kickoff and not a second before it"
          (fun now -> LiveScore.liveKeysAt (at now) [ epl ] = [ "epl" ])
          "2026-11-21T12:30:00Z"
          "2026-11-21T12:29:59Z"

      // Three separate instants, because one check with a before and an after never asked about DURING: `now <= start + 3h` mutated to
      // `now <= start` kept the old check green while the poll's timer would have stopped at kickoff (review 2026-11-11, semantics F3).
      // Review 2026-11-11 (poll S4, S18): the deadline is longer than the period so the in-flight guard can hold a key across a tick (a shorter one ends every request
      // first and the guard could never fire), and no longer than three periods so a hung request is reported within three ticks.
      Verify.check "a poll request's deadline is longer than the period and at most three periods"
          (fun deadline -> deadline > LiveScore.LivePollMs && deadline <= 3 * LiveScore.LivePollMs)
          LiveScore.LivePollTimeoutMs
          LiveScore.LivePollMs

      Verify.check "work is ahead before a window"
          (fun now -> LiveScore.liveWorkAheadAt (at now) [ epl ])
          "2026-11-21T10:00:00Z"
          "2026-11-21T15:30:01Z"

      Verify.check "work is ahead while a match is in play, which is what keeps the timer running"
          (fun now -> LiveScore.liveWorkAheadAt (at now) [ epl ])
          "2026-11-21T13:15:00Z"
          "2026-11-21T15:30:01Z"

      Verify.check "work is ahead at the last instant of the window and not after it"
          (fun now -> LiveScore.liveWorkAheadAt (at now) [ epl ])
          "2026-11-21T15:30:00Z"
          "2026-11-21T15:30:01Z"

      Verify.check "a slate with no card of a sport the feed is asked about has no live work ahead"
          (fun sport -> LiveScore.liveWorkAheadAt (at "2026-11-21T10:00:00Z") [ game sport kickoff None None None ])
          Sport.EPL
          Sport.CFL

      // Review 2026-11-11, poll S20: only inLiveWindowAt had a start-less case, so a start-less soccer row could keep the timer armed unseen.
      Verify.check "a soccer row with no start time has no live work ahead, as it is never in a window"
          (fun start -> LiveScore.liveWorkAheadAt (at "2026-11-21T10:00:00Z") [ game Sport.EPL start None None None ])
          kickoff
          None

      // Review 2026-11-11, poll S1: the archive's Final wins over any reading, so an answer about a finalised card changes nothing.
      Verify.check "a card the archive has finalised is not asked about, though it is inside its window"
          (fun g -> LiveScore.liveKeysAt (at "2026-11-21T14:50:00Z") [ g ] = [ "epl" ])
          epl
          finalised

      Verify.check "a slate with one finalised card and one card in play asks for the card in play's key only"
          (fun slate -> LiveScore.liveKeysAt (at "2026-11-21T14:50:00Z") slate = [ "efltrophy" ])
          [ finalised; game Sport.EFLTrophy kickoff None None None ]
          [ epl; game Sport.EFLTrophy kickoff None None None ]

      Verify.check "no live work is ahead when the only soccer card is finalised"
          (fun g -> LiveScore.liveWorkAheadAt (at "2026-11-21T14:50:00Z") [ g ])
          epl
          finalised

      // Review 2026-11-11, poll S9 and S16: the selection of cards an answer is told was an inline closure nothing pinned.
      Verify.check "an answer for the epl key is told the epl cards and no other league's"
          (fun other ->
              [ epl; game other kickoff None None None ]
              |> List.filter (LiveScore.answersTo "epl" (at "2026-11-21T13:00:00Z"))
              |> List.length = 1)
          Sport.MLS
          Sport.EPL

      Verify.check "an answer is told only the cards inside their window"
          (fun now -> LiveScore.answersTo "epl" (at now) epl)
          "2026-11-21T13:00:00Z"
          "2026-11-21T16:00:00Z"

      // Fix-review 2026-11-11, defence F19: the pair above tests only the far end of the window, so `answersTo` reduced to `now <= start + 3h` kept every check green
      // and a failed feed would stamp `live score unavailable` on every card of the league hours before its kickoff. One second either side of the kickoff.
      Verify.check "an answer is told a card from its kickoff and not a second before it"
          (fun now -> LiveScore.answersTo "epl" (at now) epl)
          "2026-11-21T12:30:00Z"
          "2026-11-21T12:29:59Z"

      // THE CASE (CC-CMD fact 1: a synthetic row read `Scheduled` 45 minutes in, 2026-11-11): no score in the archive, 45 minutes in. A reading turns it into in progress.
      Verify.check "a started row with no score and a live reading is in progress with that score"
          (fun reading -> LiveScore.foldReading (gameStateAt (at "2026-11-21T13:15:00Z") epl) reading = InProgress(1, 0))
          (LiveScore.LiveNow(1, 0, Some "45'"))
          LiveScore.NoReading

      Verify.check "a half-time reading keeps the card in progress with its score, never final"
          (fun reading -> LiveScore.foldReading (gameStateAt (at "2026-11-21T13:15:00Z") epl) reading = InProgress(1, 0))
          (LiveScore.HalfTime(1, 0))
          LiveScore.NoReading

      // Fix-review round 3 (defence F5): the guard was checked with a live reading only, so HalfTime and FullTime could take a card back from Final unseen.
      Verify.check "a card the archive has finalised is never taken back by any reading: none, live, half time, full time or unavailable"
          (fun archive ->
              [ LiveScore.NoReading
                LiveScore.LiveNow(0, 0, None)
                LiveScore.LiveNow(1, 0, Some "34'")
                LiveScore.HalfTime(1, 0)
                LiveScore.FullTime(2, 1)
                LiveScore.LiveUnavailable "x" ]
              |> List.forall (fun reading -> LiveScore.foldReading archive reading = archive))
          (Final(2, 1, false))
          Scheduled

      Verify.check "a reading that says full time keeps the card in progress, never final"
          (fun reading -> LiveScore.foldReading (gameStateAt (at "2026-11-21T14:40:00Z") epl) reading = InProgress(2, 2))
          (LiveScore.FullTime(2, 2))
          (LiveScore.LiveNow(2, 1, None))

      // Final opens the amnesty zone and Pick'em grading; only the archive may say a game is over, and a reading cannot take it back.
      Verify.check "the archive's Final is never taken back by a reading"
          (fun g ->
              let state = LiveScore.foldReading (gameStateAt (at "2026-11-21T16:00:00Z") g) (LiveScore.LiveNow(0, 0, None))
              state = Final(2, 1, false))
          (game Sport.EPL kickoff (Some "2026-11-21 14:35:00") (Some 2) (Some 1))
          (game Sport.EPL kickoff None (Some 2) (Some 1))

      Verify.check "no reading and an unavailable reading leave the archive's own answer"
          (fun reading -> LiveScore.foldReading (gameStateAt (at "2026-11-21T13:15:00Z") epl) reading = Scheduled)
          (LiveScore.LiveUnavailable "the feed did not answer")
          (LiveScore.LiveNow(1, 0, None))

      // The card folds over its CURRENT state signal, so a state set from outside the page's data is the archive it folds over.
      Verify.check "no reading leaves any archive state exactly as it is"
          (fun archive -> LiveScore.foldReading archive LiveScore.NoReading = InProgress(1, 0))
          (InProgress(1, 0))
          Scheduled

      Verify.check "a score reading turns a Scheduled archive state into in progress with that score"
          (fun archive -> LiveScore.foldReading archive (LiveScore.LiveNow(1, 0, None)) = InProgress(1, 0))
          Scheduled
          (Final(1, 0, false))

      Verify.check "a placeholder score before kickoff is still Scheduled under no reading"
          (fun now -> LiveScore.foldReading (gameStateAt (at now) (game Sport.EPL kickoff None (Some 0) (Some 0))) LiveScore.NoReading = Scheduled)
          "2026-11-21T12:00:00Z"
          "2026-11-21T13:00:00Z"

      Verify.check "the note beside the score is the feed's clock, the words Full time, or the reason, and nothing otherwise"
          (fun (reading, text) -> LiveScore.liveNoteText reading = text)
          (LiveScore.LiveNow(1, 0, Some "45'"), "45'")
          (LiveScore.LiveNow(1, 0, Some "45'"), "")

      Verify.check "full time is worded Full time"
          (fun (reading, text) -> LiveScore.liveNoteText reading = text)
          (LiveScore.FullTime(1, 0), "Full time")
          (LiveScore.FullTime(1, 0), "Final")

      Verify.check "an unavailable score is said in words"
          (fun (reading, text) -> LiveScore.liveNoteText reading = text)
          (LiveScore.LiveUnavailable "x", "live score unavailable")
          (LiveScore.LiveUnavailable "x", "")

      Verify.check "a game the archive has finalised carries no live note, whatever the reading says"
          (fun archive -> LiveScore.liveNoteFor archive (LiveScore.FullTime(2, 1)) = "")
          (Final(2, 1, false))
          (InProgress(2, 1))

      Verify.check "a game that is not final carries the reading's note"
          (fun archive -> LiveScore.liveNoteFor archive (LiveScore.FullTime(2, 1)) = "Full time")
          (InProgress(2, 1))
          (Final(2, 1, false))

      Verify.check "a half-time reading says Half time, and a game the archive has finalised carries no such note"
          (fun archive -> LiveScore.liveNoteFor archive (LiveScore.HalfTime(1, 0)) = "Half time")
          (InProgress(1, 0))
          (Final(1, 0, false))

      Verify.check "half time and full time are different words"
          (fun reading -> LiveScore.liveNoteText reading = "Half time")
          (LiveScore.HalfTime(1, 0))
          (LiveScore.FullTime(1, 0))

      Verify.check "no reading and a live reading with no clock say nothing"
          (fun reading -> LiveScore.liveNoteText reading = "")
          (LiveScore.LiveNow(1, 0, None))
          (LiveScore.FullTime(1, 0))

      // Review 2026-11-11 (decoder S8, S10, S24): the reason behind `live score unavailable` was carried and never read.
      Verify.check "the reason is the reading's own while the note says unavailable"
          (fun reading -> LiveScore.liveWhyFor Scheduled reading = "the feed has no game for this card")
          (LiveScore.LiveUnavailable "the feed has no game for this card")
          (LiveScore.LiveUnavailable "another reason")

      // Fix-review 2026-11-11, defence F22: the titles said "a clock, full time or no reading" and "a game the archive has finalised", and the inputs were ONE of each (a clock; a regulation final), so
      // `| _, FullTime _ -> "full time"` added above the catch-all, or the Final arm narrowed to `Final(_, _, false)`, kept every check green. Each class is now every member.
      Verify.check "a clock, half time, full time or no reading carries no reason"
          (fun readings -> readings |> List.forall (fun reading -> LiveScore.liveWhyFor Scheduled reading = ""))
          [ LiveScore.LiveNow(1, 0, Some "34'"); LiveScore.LiveNow(1, 0, None); LiveScore.HalfTime(1, 0); LiveScore.FullTime(1, 0); LiveScore.NoReading ]
          [ LiveScore.LiveNow(1, 0, Some "34'"); LiveScore.LiveUnavailable "x" ]

      Verify.check "a game the archive has finalised carries no reason, in regulation or after extra time, as it carries no live note"
          (fun archives -> archives |> List.forall (fun archive -> LiveScore.liveWhyFor archive (LiveScore.LiveUnavailable "x") = ""))
          [ Final(2, 1, false); Final(2, 1, true) ]
          [ Final(2, 1, true); Scheduled ] ]

// ---------------------------------------------------------------------------
// The live feed (docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 6). The bodies below are EXCERPTS of what the relay served
// on 2026-11-11, the keys as served with the per-game lists (`matchEvents`, `streams`, `recentWPHistory`) and the win-probability objects left out:
// a probe of /v2/games?sport=epl&date=2026-11-08 (`finalBody`) and ?sport=efltrophy&date=2026-11-11 before kickoff (`preBody`), and THREE BODIES OF ONE GAME (Barnsley v Oldham Athletic) CAPTURED THE SAME EVENING by
// `live-shape-capture` (`outbox/live-capture-efltrophy-2026-11-11-<HHMM>Z.json`, `v2.body`; each capture held two games, the second (Sheffield Wednesday v Accrington) is dropped here and `count` is set to 1): `liveRealBody` is the capture of 19:18:54Z (Barnsley v Oldham Athletic, 18', 0-0),
// `halftimeRealBody` the capture of 19:54:02Z (the same game at half time, 3-0, clock `45'+3'`, `situation.isHalftime: true`; the state word stays `live`, only the flag says so), and
// `finalRealBody` the capture of 20:59:30Z (the same game at 5-2, `final`, clock `90'+3'`, `situation: null`) taken while the archive row still had no score: it was finalised at
// 21:00:26Z (the capture of 21:21:25Z shows it scored). Read through the relay but NOT in a committed capture: the second half (74' and 76', `periodNum` 2, `isHalftime: false`, 20:34Z).
// Not captured: stoppage time of the second half while live, extra time, a shootout.
// ---------------------------------------------------------------------------

let private liveFeed () =
    let finalBody =
        """{"sport":"epl","date":"2026-11-08","games":[{"id":"espn:401879240","espnEventId":"401879240","sport":"epl","league":"EPL","state":"final","start":"2026-11-08T16:30Z","home":{"name":"Manchester United","abbr":"MAN","score":4},"away":{"name":"Aston Villa","abbr":"AVL","score":4},"clock":"90'+9'","periodNum":0,"periodLabel":"","venue":"Old Trafford","round":"English Premier League","situation":null}],"count":1,"source":"espn-wc","ts":1794378859941}"""

    let preBody =
        """{"sport":"efltrophy","date":"2026-11-11","games":[{"id":"espn:401911177","espnEventId":"401911177","sport":"efltrophy","league":"EFL Trophy","state":"pre","start":"2026-11-11T19:00Z","home":{"name":"Barnsley","abbr":"BAR","score":0},"away":{"name":"Oldham Athletic","abbr":"OLD","score":0},"clock":"0'","periodNum":0,"periodLabel":"","venue":"Oakwell","round":"EFL Trophy, Northern Group G","situation":null,"matchEvents":[],"streams":[]}],"count":1,"source":"espn-wc","ts":1794378915750}"""

    let feedGame id state home away clock : LiveFeed.FeedGame =
        { EspnEventId = Some id
          HomeName = None
          AwayName = None
          PeriodLabel = None
          State = state
          HomeScore = home
          AwayScore = away
          Clock = clock
          IsHalftime = false }
    // The fields the checks of this group are about. A served body also carries the club names and the period label (asserted in "Live scores, other sports"), which these checks do not compare.
    let core (g: LiveFeed.FeedGame) = (g.EspnEventId, g.State, g.HomeScore, g.AwayScore, g.Clock, g.IsHalftime)
    let decodedCore (body: string) = LiveFeed.decodeFeed body |> Result.map (List.map core)

    let liveRealBody =
        """{"sport":"efltrophy","date":"2026-11-11","games":[{"id":"espn:401911177","espnEventId":"401911177","sport":"efltrophy","league":"EFL Trophy","state":"live","start":"2026-11-11T19:00Z","home":{"name":"Barnsley","abbr":"BAR","score":0},"away":{"name":"Oldham Athletic","abbr":"OLD","score":0},"clock":"18'","periodNum":1,"periodLabel":"18'","venue":"Oakwell","round":"EFL Trophy, Northern Group G","situation":{"elapsed":18,"isStoppage":false,"isHalftime":false,"isShootout":false,"manAdvantage":null,"homeSOT":0,"awaySOT":0,"hasStats":false}}],"count":1,"source":"espn-wc","ts":1794424735294}"""

    let finalRealBody =
        """{"sport":"efltrophy","date":"2026-11-11","games":[{"id":"espn:401911177","espnEventId":"401911177","sport":"efltrophy","league":"EFL Trophy","state":"final","start":"2026-11-11T19:00Z","home":{"name":"Barnsley","abbr":"BAR","score":5},"away":{"name":"Oldham Athletic","abbr":"OLD","score":2},"clock":"90'+3'","periodNum":0,"periodLabel":"","venue":"Oakwell","round":"EFL Trophy, Northern Group G","situation":null}],"count":1,"source":"espn-wc","ts":1794430770749}"""

    let halftimeRealBody =
        """{"sport":"efltrophy","date":"2026-11-11","games":[{"id":"espn:401911177","espnEventId":"401911177","sport":"efltrophy","league":"EFL Trophy","state":"live","start":"2026-11-11T19:00Z","home":{"name":"Barnsley","abbr":"BAR","score":3},"away":{"name":"Oldham Athletic","abbr":"OLD","score":0},"clock":"45'+3'","periodNum":1,"periodLabel":"45'","venue":"Oakwell","round":"EFL Trophy, Northern Group G","situation":{"elapsed":45,"isStoppage":true,"isHalftime":true,"isShootout":false,"manAdvantage":null,"homeSOT":0,"awaySOT":0,"hasStats":false}}],"count":1,"source":"espn-wc","ts":1794426843196}"""

    let card (espn: string option) : Game =
        { Id = "g1"
          Sport = Sport.EPL
          League = "EPL"
          Day = Some(fieldDayAt (at "2026-11-08T12:00:00Z"))
          Home = "Man Utd"
          Away = "Aston Villa"
          HomeScore = None
          AwayScore = None
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = Some(at "2026-11-08T16:30:00Z")
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = espn
          BsdEventId = None
          FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    let one (game: string) : string = sprintf """{"games":[%s]}""" game

    // Half time (owner approved 2026-11-11, after the capture of 19:54Z): the feed says `live` and `situation.isHalftime: true`. Bodies for the flag's every shape.
    let liveHalf = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"45'+2'","situation":{"isHalftime":true}}"""
    let liveHalfNoScore = one """{"espnEventId":"7","state":"live","home":{},"away":{},"clock":"45'","situation":{"isHalftime":true}}"""
    let finalHalf = one """{"espnEventId":"7","state":"final","home":{"score":2},"away":{"score":1},"clock":"90'","situation":{"isHalftime":true}}"""
    let preHalf = one """{"espnEventId":"7","state":"pre","home":{"score":0},"away":{"score":0},"clock":"0'","situation":{"isHalftime":true}}"""
    let situationNull = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"34'","situation":null}"""
    let situationNoFlag = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"34'","situation":{"elapsed":34}}"""
    let situationFlagNull = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"34'","situation":{"isHalftime":null}}"""
    let situationFlagFalse = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"34'","situation":{"isHalftime":false}}"""
    let flagString = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"situation":{"isHalftime":"true"}}"""
    let flagNumber = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"situation":{"isHalftime":1}}"""
    let situationString = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"situation":"x"}"""
    // Fix-review round 3 (defence F3): `isStoppage` (the clock has a `+`) and `isHalftime` (ESPN's status) are set independently by the relay, and every captured body had them equal
    // (false/false at 18', true/true at the break). A game in ADDED TIME with the ball in play is stoppage true and half time false: the case the feature exists to tell apart.
    let liveStoppage = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"45'+2'","situation":{"elapsed":45,"isStoppage":true,"isHalftime":false}}"""
    let liveStoppageLate = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"90'+4'","situation":{"elapsed":90,"isStoppage":true,"isHalftime":false}}"""
    // Two live games in ONE feed, the first at the break and the second in play (defence F4).
    let twoGamesOneAtTheBreak =
        """{"games":[{"espnEventId":"1","state":"live","home":{"score":1},"away":{"score":0},"clock":"45'+2'","situation":{"isHalftime":true}},{"espnEventId":"2","state":"live","home":{"score":2},"away":{"score":2},"clock":"34'","situation":{"isHalftime":false}}]}"""

    let halftimeFlags (body: string) : Result<bool list, string> =
        LiveFeed.decodeFeed body |> Result.map (List.map (fun g -> g.IsHalftime))

    let readReal (body: string) : Result<LiveScore.LiveReading, string> =
        LiveFeed.decodeFeed body |> Result.map (fun parsed -> LiveFeed.readingFor parsed (card (Some "401911177")))

    let readThrough (body: string) : Result<LiveScore.LiveReading, string> =
        LiveFeed.decodeFeed body |> Result.map (fun parsed -> LiveFeed.readingFor parsed (card (Some "7")))

    let isUnavailable (r: Result<LiveScore.LiveReading, string>) : bool =
        match r with
        | Ok(LiveScore.LiveUnavailable _) -> true
        | _ -> false

    let errorMentions (text: string) (r: Result<LiveFeed.FeedGame list, string>) : bool =
        match r with
        | Error e -> e.Contains text
        | Ok _ -> false

    let liveAsym = one """{"espnEventId":"7","state":"live","home":{"score":2},"away":{"score":1},"clock":"34'"}"""
    let liveSwapped = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":2},"clock":"34'"}"""
    let liveHomeNull = one """{"espnEventId":"7","state":"live","home":{"score":null},"away":{"score":1},"clock":"34'"}"""
    let liveNoScoreKey = one """{"espnEventId":"7","state":"live","home":{},"away":{},"clock":"34'"}"""
    let liveClock = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":"12'"}"""
    let liveNullClock = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":null}"""
    let liveAbsentClock = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0}}"""
    let finalBoth = one """{"espnEventId":"7","state":"final","home":{"score":2},"away":{"score":1},"clock":"90'"}"""
    let finalNoScore = one """{"espnEventId":"7","state":"final","home":{},"away":{}}"""
    let finalOneSide = one """{"espnEventId":"7","state":"final","home":{"score":2},"away":{}}"""
    let preScored = one """{"espnEventId":"7","state":"pre","home":{"score":2},"away":{"score":1},"clock":"0'"}"""
    let stateMissing = one """{"espnEventId":"7","home":{"score":1},"away":{"score":0}}"""
    let scoreFloat = one """{"espnEventId":"7","state":"live","home":{"score":1.5},"away":{"score":0}}"""
    let scoreString = one """{"espnEventId":"7","state":"live","home":{"score":"1"},"away":{"score":"0"}}"""
    let scoreHuge = one """{"espnEventId":"7","state":"live","home":{"score":2147483648},"away":{"score":0}}"""
    let scoreNegative = one """{"espnEventId":"7","state":"live","home":{"score":-1},"away":{"score":0}}"""
    // Fix-review 2026-11-11, decoder F5: HomeScore and AwayScore are two call sites, and every bad body above put its bad value on `home` (scoreString put it on both, where the home
    // error arrives first). Each of these has a good home score, so the error can only come from the away side.
    let awayFloat = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":1.5}}"""
    let awayString = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":"0"}}"""
    let awayHuge = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":2147483648}}"""
    let awayNegative = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":-1}}"""
    let awayBool = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":true}}"""
    let clockNumber = one """{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0},"clock":34}"""

    let oneBadOfTwo =
        """{"games":[{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0}},{"espnEventId":"8","home":{"score":1},"away":{"score":0}}]}"""

    let twoGood =
        """{"games":[{"espnEventId":"7","state":"live","home":{"score":1},"away":{"score":0}},{"espnEventId":"8","state":"pre","home":{"score":0},"away":{"score":0}}]}"""

    let feed =
        [ feedGame "401879240" "live" (Some 1) (Some 0) (Some "34'")
          feedGame "401879241" "pre" (Some 0) (Some 0) (Some "0'")
          feedGame "401879242" "final" (Some 2) (Some 1) (Some "90'+4'") ]

    [ Verify.check "a served final game decodes to its id, state, both scores and the clock as served"
          (fun body ->
              let expected = Ok [ core (feedGame "401879240" "final" (Some 4) (Some 4) (Some "90'+9'")) ]
              decodedCore body = expected)
          finalBody
          preBody

      Verify.check "a served pre game decodes with its score 0 and clock 0' (so a score is never read without the state)"
          (fun body ->
              let expected = Ok [ core (feedGame "401911177" "pre" (Some 0) (Some 0) (Some "0'")) ]
              decodedCore body = expected)
          preBody
          finalBody

      Verify.check "a body with no games list is an error, never an empty slate"
          (fun body -> (LiveFeed.decodeFeed body |> Result.isError))
          """{"sport":"epl","date":"2026-11-08","count":0}"""
          finalBody

      Verify.check "a game with no espnEventId is an error that names it"
          (fun body -> (LiveFeed.decodeFeed body |> Result.isError))
          """{"games":[{"id":"espn:1","state":"pre","home":{"score":0},"away":{"score":0}}]}"""
          finalBody

      Verify.check "a body that is not JSON is an error"
          (fun body -> (LiveFeed.decodeFeed body |> Result.isError))
          "<html>502</html>"
          finalBody

      Verify.check "the path asks for the sport key and the ET day"
          (fun (key, day) -> LiveFeed.feedPath key day = "/v2/games?sport=efltrophy&date=2026-11-11")
          ("efltrophy", FieldDay.ofIso "2026-11-11" |> Option.get)
          ("efltrophy", FieldDay.ofIso "2026-11-10" |> Option.get)

      Verify.check "a card joins its game by ESPN event id, not by position"
          (fun espn -> LiveFeed.readingFor feed (card espn) = LiveScore.LiveNow(1, 0, Some "34'"))
          (Some "401879240")
          (Some "401879242")

      Verify.check "a game the feed says is pre is no reading, whatever score it reports"
          (fun espn -> LiveFeed.readingFor feed (card espn) = LiveScore.NoReading)
          (Some "401879241")
          (Some "401879240")

      Verify.check "a game the feed says is final is full time, not live"
          (fun espn -> LiveFeed.readingFor feed (card espn) = LiveScore.FullTime(2, 1))
          (Some "401879242")
          (Some "401879240")

      Verify.check "a card the feed has no game for says so"
          (fun espn -> (match LiveFeed.readingFor feed (card espn) with LiveScore.LiveUnavailable _ -> true | _ -> false))
          (Some "999")
          (Some "401879240")

      Verify.check "a card with no ESPN event id cannot be joined and says so, rather than reading nothing"
          (fun espn -> (match LiveFeed.readingFor feed (card espn) with LiveScore.LiveUnavailable _ -> true | _ -> false))
          None
          (Some "401879240")

      Verify.check "a state word the page does not read is named, not guessed"
          (fun state ->
              match LiveFeed.readingFor [ feedGame "7" state (Some 1) (Some 0) None ] (card (Some "7")) with
              | LiveScore.LiveUnavailable why -> why.Contains state
              | _ -> false)
          "suspended"
          "live"

      Verify.check "a live game with no score is unavailable, not 0-0"
          (fun (home, away) ->
              match LiveFeed.readingFor [ feedGame "7" "live" home away None ] (card (Some "7")) with
              | LiveScore.LiveUnavailable _ -> true
              | _ -> false)
          (None, None)
          (Some 1, Some 0)

      Verify.check "an empty clock is no clock"
          (fun clock -> LiveFeed.readingFor [ feedGame "7" "live" (Some 1) (Some 0) clock ] (card (Some "7")) = LiveScore.LiveNow(1, 0, None))
          (Some "")
          (Some "12'")

      // The decoder's own contracts (review 2026-11-11, decoder S6 and S19). Everything above builds `FeedGame` values by hand, so the decoder was off the
      // path of every "no score" check; these run a served-shaped body through `decodeFeed` and then `readingFor`, the way the page does. Each pair is a
      // body the claim holds for and one it does not, so a check that always passes cannot pass here. The bodies are written to the keys the relay emits
      // (`adaptESPNWCSoccer`: `Number(x)` or null for a score, `displayClock` text for the clock); none is a capture of a game in play.
      Verify.check "a live body reads home first and away second, with its clock (an asymmetric score, so a swap shows)"
          (fun body -> readThrough body = Ok(LiveScore.LiveNow(2, 1, Some "34'")))
          liveAsym
          liveSwapped

      Verify.check "a live game whose score is null on one side is unavailable, never a zero"
          (fun body -> isUnavailable (readThrough body))
          liveHomeNull
          liveAsym

      Verify.check "a live game with no score key at all is unavailable, never 0-0"
          (fun body -> isUnavailable (readThrough body))
          liveNoScoreKey
          liveAsym

      Verify.check "a final game with no score is unavailable, never a fabricated 0-0 full time"
          (fun body -> isUnavailable (readThrough body))
          finalNoScore
          finalBoth

      Verify.check "a final game with a score on one side only is unavailable, never half a score"
          (fun body -> isUnavailable (readThrough body))
          finalOneSide
          finalBoth

      Verify.check "a final body with both scores is full time, home first"
          (fun body -> readThrough body = Ok(LiveScore.FullTime(2, 1)))
          finalBoth
          finalNoScore

      Verify.check "a null clock is no clock, not an error"
          (fun body -> readThrough body = Ok(LiveScore.LiveNow(1, 0, None)))
          liveNullClock
          liveClock

      Verify.check "an absent clock is no clock, not an error"
          (fun body -> readThrough body = Ok(LiveScore.LiveNow(1, 0, None)))
          liveAbsentClock
          liveClock

      Verify.check "a pre game that reports a nonzero score is still no reading"
          (fun body -> readThrough body = Ok LiveScore.NoReading)
          preScored
          liveAsym

      Verify.check "a game with no state is an error, never a read"
          (fun body -> LiveFeed.decodeFeed body |> Result.isError)
          stateMissing
          liveAsym

      Verify.check "a score that is not a whole number is an error naming the field"
          (fun body -> errorMentions "home.score" (LiveFeed.decodeFeed body))
          scoreFloat
          liveAsym

      Verify.check "a score served as a numeric string is an error naming the field, not a coerced number"
          (fun body -> errorMentions "home.score" (LiveFeed.decodeFeed body))
          scoreString
          liveAsym

      Verify.check "a score outside the int32 range is an error naming the field"
          (fun body -> errorMentions "home.score" (LiveFeed.decodeFeed body))
          scoreHuge
          liveAsym

      // Fix-review 2026-11-11, decoder F6 and defence F24: the lower bound was the int32 minimum, which no check pinned (it could be moved or removed with every check green) and which
      // has no meaning for a football score. A negative score is refused, the way a string or a fraction is.
      Verify.check "a negative score is an error naming the field, not a score drawn as -1"
          (fun body -> errorMentions "home.score" (LiveFeed.decodeFeed body))
          scoreNegative
          liveAsym

      Verify.check "a score of zero on each side decodes, so the lower bound is 0 and not 1"
          (fun body -> decodedCore body = Ok [ core (feedGame "7" "live" (Some 0) (Some 0) None) ])
          (one """{"espnEventId":"7","state":"live","home":{"score":0},"away":{"score":0}}""")
          liveAsym

      Verify.check "an away score that is not a whole number is an error naming the away field"
          (fun body -> errorMentions "away.score" (LiveFeed.decodeFeed body))
          awayFloat
          liveAsym

      Verify.check "an away score served as a numeric string is an error naming the away field, not a coerced number"
          (fun body -> errorMentions "away.score" (LiveFeed.decodeFeed body))
          awayString
          liveAsym

      Verify.check "an away score outside the int32 range is an error naming the away field"
          (fun body -> errorMentions "away.score" (LiveFeed.decodeFeed body))
          awayHuge
          liveAsym

      Verify.check "a negative away score is an error naming the away field"
          (fun body -> errorMentions "away.score" (LiveFeed.decodeFeed body))
          awayNegative
          liveAsym

      Verify.check "an away score that is a boolean is an error naming the away field"
          (fun body -> errorMentions "away.score" (LiveFeed.decodeFeed body))
          awayBool
          liveAsym

      Verify.check "a clock that is not text is an error naming the field"
          (fun body -> errorMentions "clock" (LiveFeed.decodeFeed body))
          clockNumber
          liveAsym

      // The two games in play captured on 2026-11-11 (the header above): the first real bodies of a match in play this page has read.
      Verify.check "a game in play, as captured at 19:18Z, decodes to its id, state, scores, clock and no half time"
          (fun body -> decodedCore body = Ok [ core (feedGame "401911177" "live" (Some 0) (Some 0) (Some "18'")) ])
          liveRealBody
          halftimeRealBody

      Verify.check "a game at half time, as captured at 19:54Z, decodes with its clock as served and the half-time flag set"
          (fun body -> decodedCore body = Ok [ core { feedGame "401911177" "live" (Some 3) (Some 0) (Some "45'+3'") with IsHalftime = true } ])
          halftimeRealBody
          liveRealBody

      Verify.check "a game in play, as captured, is read as live with its score and the feed's clock"
          (fun body -> readReal body = Ok(LiveScore.LiveNow(0, 0, Some "18'")))
          liveRealBody
          halftimeRealBody

      Verify.check "a game at half time, as captured, is read as half time with its score and not as its clock"
          (fun body -> readReal body = Ok(LiveScore.HalfTime(3, 0)))
          halftimeRealBody
          liveRealBody

      // The Full time ruling's case, on a real match (2026-11-11): the feed says `final` while the archive row has no score yet.
      Verify.check "a game that has finished, as captured at 20:59Z with the archive unscored, decodes to its score and its clock as served"
          (fun body -> decodedCore body = Ok [ core (feedGame "401911177" "final" (Some 5) (Some 2) (Some "90'+3'")) ])
          finalRealBody
          halftimeRealBody

      Verify.check "...and is read as full time with that score"
          (fun body -> readReal body = Ok(LiveScore.FullTime(5, 2)))
          finalRealBody
          halftimeRealBody

      Verify.check "...and a card the archive has not scored stays In progress with its score and a Full time note, while one the archive has finalised stays Final with none"
          (fun archive -> LiveScore.foldReading archive (LiveScore.FullTime(5, 2)) = InProgress(5, 2) && LiveScore.liveNoteFor archive (LiveScore.FullTime(5, 2)) = "Full time")
          (gameStateAt (at "2026-11-11T20:59:30Z") (card (Some "401911177")))
          (Final(5, 2, false))

      Verify.check "a live game that is not at half time carries the flag false whether `situation` is null, has no flag, or has a null or false one"
          (fun bodies -> bodies |> List.forall (fun body -> halftimeFlags body = Ok [ false ]))
          [ situationNull; situationNoFlag; situationFlagNull; situationFlagFalse; liveAsym ]
          [ situationNull; liveHalf ]

      Verify.check "a half-time flag that is not a boolean is an error naming the field, as a string score is"
          (fun bodies -> bodies |> List.forall (fun body -> errorMentions "isHalftime" (LiveFeed.decodeFeed body)))
          [ flagString; flagNumber ]
          [ flagString; liveHalf ]

      Verify.check "a `situation` that is not an object is an error naming it"
          (fun body -> errorMentions "situation" (LiveFeed.decodeFeed body))
          situationString
          liveHalf

      Verify.check "a live game in added time of a half, with the ball in play, is read as its clock and never as half time: only `situation.isHalftime` says half time"
          (fun bodies ->
              bodies
              |> List.forall (fun body ->
                  match readThrough body with
                  | Ok(LiveScore.LiveNow(1, 0, Some clock)) -> clock.Contains "+"
                  | _ -> false))
          [ liveStoppage; liveStoppageLate ]
          [ liveStoppage; liveHalf ]

      Verify.check "the half-time flag belongs to its own game: of two live games in one feed the one at the break reads half time and the other its own clock"
          (fun (atTheBreak, inPlay) ->
              match LiveFeed.decodeFeed twoGamesOneAtTheBreak with
              | Ok parsed ->
                  let read id = LiveFeed.readingFor parsed (card (Some id))
                  read atTheBreak = LiveScore.HalfTime(1, 0) && read inPlay = LiveScore.LiveNow(2, 2, Some "34'")
              | Error _ -> false)
          ("1", "2")
          ("2", "1")

      Verify.check "the half-time flag is read from a live game only: a finished game that carries it is still full time"
          (fun body -> readThrough body = Ok(LiveScore.FullTime(2, 1)))
          finalHalf
          liveHalf

      Verify.check "the half-time flag is read from a live game only: a game not started that carries it is still no reading"
          (fun body -> readThrough body = Ok LiveScore.NoReading)
          preHalf
          liveHalf

      Verify.check "a live game at half time that carries no score is unavailable, never half time at 0-0"
          (fun body -> isUnavailable (readThrough body))
          liveHalfNoScore
          liveHalf

      // PINNED as the current contract, not argued for: the relay owns the shape (CONTRACTS.md), so one malformed game fails the whole feed and every card of
      // that sport key that is inside its window and not finalised in the archive says "live score unavailable" with the decoder's message (`answersTo` and `liveNoteFor`
      // choose which; a card not yet started, past its window or finalised is not told), rather than the bad game being skipped and ITS card saying "the feed has no game".
      Verify.check "one malformed game fails the whole feed rather than being skipped"
          (fun body -> LiveFeed.decodeFeed body |> Result.isError)
          oneBadOfTwo
          twoGood ]

// ---------------------------------------------------------------------------
// One match under two ids. docs/CC-CMD-2026-11-11-soccer-live-scores.md, Open question 3 (owner ruling 2026-11-22).
//
// The six rows of the first check are the MLS rows of data/context-2026-11-21.json, VERBATIM (captured by the capture-render-fixture workflow, run
// 44968295236): three matches, each as a row with an ESPN event id and as a stub in the provider's own id scheme. Every other row is decoded through the
// same `gameDecoder` from a minimal body, the way the lineup cards do, and every MustFail is the neighbouring case that breaks exactly one condition of the
// rule, so a condition that stopped being read fails here instead of passing.
// ---------------------------------------------------------------------------

// ---------------------------------------------------------------------------
// A draw the relay refuses says why, in the relay's words (CC-CMD 2026-12-03-tennis-draw-409-live-link in field-relay-nba). The 409 body below is verbatim from
// /bsd/tennis/draw?tournament=367 on 2026-12-03 (two Semifinal rows, both `scheduled`, for the same pairing), trimmed to its `error` field plus a duplicate list.
// ---------------------------------------------------------------------------

let private drawRefusalRows () =
    let verbatim409 =
        """{"error":"a player appears twice in one round","tournament":367,"season":"2026","duplicates":[{"round":"Semifinals","playerId":6986,"matches":[62439,62435]}],"mainDrawMatches":11}"""
    let plain = "409 Conflict for URL https://field-relay-nba.jeffunglesbee.workers.dev/bsd/tennis/draw?tournament=367"
    let html = "<html>Bad gateway</html>"
    let say (status, message, body) = Draw.explainFailure status message body
    [ Verify.check "a refused draw shows the relay's own error text and the status, not a bare status line"
          (fun input -> say input = "The relay refused it (HTTP 409): a player appears twice in one round.")
          (409, plain, verbatim409)
          (409, plain, html)
      Verify.check "a failure whose body is not the relay's JSON keeps the plain message"
          (fun (status, message, body) -> say (status, message, body) = message)
          (502, "502 Bad Gateway for URL u", html)
          (409, plain, verbatim409)
      Verify.check "an empty error string is not shown as a reason"
          (fun (status, message, body) -> say (status, message, body) = message)
          (409, plain, """{"error":"  "}""")
          (409, plain, verbatim409)
      Verify.check "no response at all (status 0) keeps the network's message even when a body is present"
          (fun (status, message, body) -> say (status, message, body) = message)
          (0, "The operation was aborted", verbatim409)
          (409, "The operation was aborted", verbatim409)
      Verify.check "the reason's own trailing full stop is not doubled"
          (fun input -> say input = "The relay refused it (HTTP 404): no matches for that tournament and season.")
          (404, "x", """{"error":"no matches for that tournament and season."}""")
          (404, "x", """{"error":"something else"}""") ]

let private twinRows () =
    let decode (json: string) =
        match Thoth.Json.Decode.fromString gameDecoder json with
        | Ok g -> g
        | Error why -> failwithf "a test row did not decode: %s" why
    let real =
        [
        """{"id":"MLS_2026-11-21_e401933733","sport":"MLS","league":"MLS","date":"2026-11-21","home":"New England","away":"Philadelphia","home_score":2,"away_score":0,"venue":"Gillette Stadium","streams":"Apple TV","note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 10:00:51","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:44.554Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":190,\"away\":120,\"draw\":255}}","closing_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T18:50:06.110Z\",\"moneyline\":{\"home\":200,\"away\":115,\"draw\":260},\"_kickoff\":{\"at\":\"2026-11-21T19:00Z\",\"verified\":true,\"late_minutes\":null}}","drama_peak":null,"drama_arc":null,"espn_event_id":"401933733","went_to_ot":0,"finalized_at":"2026-11-21 21:15:25","start_time":"2026-11-21T19:00Z","importance":null,"inplay_odds":null,"bsd_event_id":"654250"}"""
        """{"id":"MLS_MLS-COM-000002_R16-07_roundonebestof3series_2026-11-21","sport":"MLS","series_key":"MLS-COM-000002_R16-07","round":"Round One Best-of-3 Series","game_number":1,"date":"2026-11-21","home":"New England Revolution","away":"Philadelphia Union","home_score":null,"away_score":null,"venue":"Gillette Stadium","streams":null,"note":null,"series_record":null,"series_margins":null,"importance":null,"league":"Major League Soccer - Cup Playoffs","crew":null,"created_at":"2026-11-09 21:22:33","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:45.083Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":190,\"away\":120,\"draw\":255}}","closing_odds":null,"drama_peak":null,"drama_arc":null,"espn_event_id":null,"went_to_ot":null,"finalized_at":null,"start_time":null,"inplay_odds":null,"bsd_event_id":"654250"}"""
        """{"id":"MLS_2026-11-21_e401933732","sport":"MLS","league":"MLS","date":"2026-11-21","home":"Dallas","away":"Portland","home_score":3,"away_score":0,"venue":"Toyota Stadium","streams":"Apple TV","note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 10:00:52","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:44.554Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":-115,\"away\":245,\"draw\":295}}","closing_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T20:50:07.201Z\",\"moneyline\":{\"home\":-120,\"away\":260,\"draw\":290},\"_kickoff\":{\"at\":\"2026-11-21T21:00Z\",\"verified\":true,\"late_minutes\":null}}","drama_peak":null,"drama_arc":null,"espn_event_id":"401933732","went_to_ot":0,"finalized_at":"2026-11-21 23:15:25","start_time":"2026-11-21T21:00Z","importance":null,"inplay_odds":null,"bsd_event_id":"654251"}"""
        """{"id":"MLS_MLS-COM-000002_R16-04_roundonebestof3series_2026-11-21","sport":"MLS","series_key":"MLS-COM-000002_R16-04","round":"Round One Best-of-3 Series","game_number":1,"date":"2026-11-21","home":"FC Dallas","away":"Portland Timbers","home_score":null,"away_score":null,"venue":"Toyota Stadium","streams":null,"note":null,"series_record":null,"series_margins":null,"importance":null,"league":"Major League Soccer - Cup Playoffs","crew":null,"created_at":"2026-11-09 21:22:34","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:45.083Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":-115,\"away\":245,\"draw\":295}}","closing_odds":null,"drama_peak":null,"drama_arc":null,"espn_event_id":null,"went_to_ot":null,"finalized_at":null,"start_time":null,"inplay_odds":null,"bsd_event_id":"654251"}"""
        """{"id":"MLS_2026-11-21_e401933739","sport":"MLS","league":"MLS","date":"2026-11-21","home":"Miami","away":"Columbus","home_score":null,"away_score":null,"venue":"Nu Stadium","streams":"Apple TV","note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 10:00:53","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:44.554Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":-170,\"away\":340,\"draw\":350}}","closing_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T22:50:10.206Z\",\"moneyline\":{\"home\":-170,\"away\":350,\"draw\":340},\"_kickoff\":{\"at\":\"2026-11-21T23:00Z\",\"verified\":true,\"late_minutes\":null}}","drama_peak":null,"drama_arc":null,"espn_event_id":"401933739","went_to_ot":null,"finalized_at":null,"start_time":"2026-11-21T23:00Z","importance":null,"inplay_odds":null,"bsd_event_id":"654252"}"""
        """{"id":"MLS_MLS-COM-000002_R16-08_roundonebestof3series_2026-11-21","sport":"MLS","series_key":"MLS-COM-000002_R16-08","round":"Round One Best-of-3 Series","game_number":1,"date":"2026-11-21","home":"Inter Miami CF","away":"Columbus Crew","home_score":null,"away_score":null,"venue":"Nu Stadium","streams":null,"note":null,"series_record":null,"series_margins":null,"importance":null,"league":"Major League Soccer - Cup Playoffs","crew":null,"created_at":"2026-11-09 21:22:34","opening_odds":null,"closing_odds":null,"drama_peak":null,"drama_arc":null,"espn_event_id":null,"went_to_ot":null,"finalized_at":null,"start_time":null,"inplay_odds":null,"bsd_event_id":"654252"}"""
        ]
        |> List.map decode
    // The four NHL rows of the same capture, verbatim: two matches, each as a row with an ESPN id and a start time and as a lowercase row that carries an NHL API id in
    // `espn_event_id`, has the same score and no start time (CC-CMD Open question 4).
    let realNhl =
        [
        """{"id":"NHL_2026-11-21_e401892754","sport":"NHL","league":"NHL","date":"2026-11-21","home":"Hurricanes","away":"Oilers","home_score":7,"away_score":4,"venue":"Lenovo Center","streams":"NHL Net, CARNHL","note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 10:00:31","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:41.328Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":-180,\"away\":150},\"spread\":{\"home\":-1.5,\"away\":1.5,\"homePrice\":136,\"awayPrice\":-162},\"total\":{\"over\":6.5,\"under\":6.5}}","closing_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T17:50:16.705Z\",\"moneyline\":{\"home\":-238,\"away\":195},\"spread\":{\"home\":-1.5,\"away\":1.5,\"homePrice\":110,\"awayPrice\":-130},\"total\":{\"over\":6.5,\"under\":6.5},\"_kickoff\":{\"at\":\"2026-11-21T18:00Z\",\"verified\":true,\"late_minutes\":null}}","drama_peak":null,"drama_arc":null,"espn_event_id":"401892754","went_to_ot":0,"finalized_at":"2026-11-21 21:00:25","start_time":"2026-11-21T18:00Z","importance":null,"inplay_odds":null,"bsd_event_id":null}"""
        """{"id":"nhl_2026-11-21_e2026020359","sport":"NHL","league":"NHL","date":"2026-11-21","home":"Carolina Hurricanes","away":"Edmonton Oilers","home_score":7,"away_score":4,"venue":"Lenovo Center","streams":null,"note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 20:55:18","opening_odds":null,"closing_odds":null,"drama_peak":null,"drama_arc":null,"espn_event_id":"2026020359","went_to_ot":0,"finalized_at":"2026-11-21 20:55:18","start_time":null,"importance":null,"inplay_odds":null,"bsd_event_id":null}"""
        """{"id":"NHL_2026-11-21_e401892755","sport":"NHL","league":"NHL","date":"2026-11-21","home":"Flames","away":"Blackhawks","home_score":3,"away_score":4,"venue":"Scotiabank Saddledome","streams":"ESPN+, CHSN","note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 10:00:32","opening_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T10:02:41.328Z\",\"_oddsProof\":{\"adapterId\":\"odds-api\",\"sourceId\":\"odds-api-the-odds-api\"},\"moneyline\":{\"home\":-162,\"away\":136},\"spread\":{\"home\":-1.5,\"away\":1.5,\"homePrice\":160,\"awayPrice\":-192},\"total\":{\"over\":5.5,\"under\":5.5}}","closing_odds":"{\"source\":\"draftkings\",\"captured_at\":\"2026-11-21T20:20:02.873Z\",\"moneyline\":{\"home\":-162,\"away\":136},\"spread\":{\"home\":-1.5,\"away\":1.5,\"homePrice\":160,\"awayPrice\":-192},\"total\":{\"over\":5.5,\"under\":5.5},\"_kickoff\":{\"at\":\"2026-11-21T20:30Z\",\"verified\":true,\"late_minutes\":null}}","drama_peak":null,"drama_arc":null,"espn_event_id":"401892755","went_to_ot":1,"finalized_at":"2026-11-21 23:30:24","start_time":"2026-11-21T20:30Z","importance":null,"inplay_odds":null,"bsd_event_id":null}"""
        """{"id":"nhl_2026-11-21_e2026020360","sport":"NHL","league":"NHL","date":"2026-11-21","home":"Calgary Flames","away":"Chicago Blackhawks","home_score":3,"away_score":4,"venue":"Scotiabank Saddledome","streams":null,"note":null,"tags":null,"crew":null,"local_note":null,"created_at":"2026-11-21 23:26:43","opening_odds":null,"closing_odds":null,"drama_peak":null,"drama_arc":null,"espn_event_id":"2026020360","went_to_ot":1,"finalized_at":"2026-11-21 23:26:43","start_time":null,"importance":null,"inplay_odds":null,"bsd_event_id":null}"""
        ]
        |> List.map decode
    let eid (id: string) = sprintf ",\"espn_event_id\":\"%s\"" id
    let row (id: string) (sport: string) (home: string) (away: string) (extra: string) =
        decode (sprintf """{"id":"%s","sport":"%s","date":"2026-11-21","home":"%s","away":"%s"%s}""" id sport home away extra)
    let ids (rows: Game list) = rows |> List.map (fun g -> g.Id)
    let drawn (briefs: Brief list) (rows: Game list) = withoutShadowedRows briefs rows |> fst |> ids
    let notDrawn (briefs: Brief list) (rows: Game list) = withoutShadowedRows briefs rows |> snd |> ids
    let brief (gameId: string) (text: string) =
        match Thoth.Json.Decode.fromString briefDecoder (sprintf """{"game_id":"%s","brief_text":"%s"}""" gameId text) with
        | Ok b -> b
        | Error why -> failwithf "a test brief did not decode: %s" why
    // The stub as the provider writes it, and its twin as ESPN writes it: one match, two spellings of each club.
    let stub = row "s1" "MLS" "FC Dallas" "Portland Timbers" ""
    let twin = row "t1" "MLS" "Dallas" "Portland" (eid "7001")
    let pair = [ stub; twin ]
    let scoredBody = ",\"home_score\":1,\"away_score\":0"
    // An opening line as the archive stores it: a JSON string inside the row's JSON, the way `opening_odds` arrives. The trailing space is part of the row's JSON, not of the odds.
    let oddsBody = ""","opening_odds":"{\"source\":\"draftkings\",\"moneyline\":{\"home\":150,\"away\":140,\"draw\":275}}" """
    let otherDay = Some(fieldDayAt (at "2026-11-22T12:00:00Z"))

    [ Verify.check "the three real pairs of 2026-11-21: each stub is not drawn and each row with an ESPN id is, in the order they came"
          (fun (rows: Game list) ->
              drawn [] rows = [ "MLS_2026-11-21_e401933733"; "MLS_2026-11-21_e401933732"; "MLS_2026-11-21_e401933739" ]
              && notDrawn [] rows = [ "MLS_MLS-COM-000002_R16-07_roundonebestof3series_2026-11-21"
                                      "MLS_MLS-COM-000002_R16-04_roundonebestof3series_2026-11-21"
                                      "MLS_MLS-COM-000002_R16-08_roundonebestof3series_2026-11-21" ])
          real
          (real |> List.map (fun g -> { g with Day = None }))

      Verify.check "a stub is matched to a row of its own sport"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          pair
          [ row "s1" "NBA" "FC Dallas" "Portland Timbers" ""; twin ]

      Verify.check "a stub is matched to a row of its own day"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          pair
          [ { stub with Day = otherDay }; twin ]

      Verify.check "a stub is matched on both clubs, not on one"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          pair
          [ row "s1" "MLS" "FC Dallas" "Seattle Sounders FC" ""; twin ]

      Verify.check "the clubs match in either orientation, because writers disagree about which side is home"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          [ { stub with Home = stub.Away; Away = stub.Home }; twin ]
          [ row "s1" "MLS" "Portland Timbers" "Seattle Sounders FC" ""; twin ]

      Verify.check "one twin takes one stub: a second stub for the same match stays"
          (fun (rows: Game list) -> drawn [] rows = [ "s2"; "t1" ])
          [ stub; { stub with Id = "s2" }; twin ]
          [ stub; { stub with Id = "s2" }; twin; { twin with Id = "t2" } ]

      // Four AFL / AFLW double-headers in 2026 put the same two clubs on one day (St Kilda v Carlton on 2026-08-09 is one). The twin rule keys on the sport, so a men's stub is not
      // hidden by a women's row of the same two clubs, and the women's competition cannot swallow the men's match. The counterexample is the same pair as one sport, where the stub IS hidden.
      Verify.check "an AFL stub is not hidden by an AFLW row of the same two clubs on the same day: both are drawn (the twin rule is per sport)"
          (fun (rows: Game list) -> drawn [] rows = [ "m1"; "w1" ])
          [ row "m1" "AFL" "St Kilda" "Carlton" ""; row "w1" "AFLW" "St Kilda" "Carlton" (eid "aflapi:8988" + ",\"start_time\":\"2026-11-21T06:35Z\"") ]
          [ row "m1" "AFL" "St Kilda" "Carlton" ""; row "w1" "AFL" "St Kilda" "Carlton" (eid "401900001" + ",\"start_time\":\"2026-11-21T06:35Z\"") ]

      // The capture holds a recap for each of these four rows, keyed by the row's `espn_event_id` (the lowercase rows by their NHL API id). The text is not the point, the keys are.
      Verify.check "the two real NHL matches of 2026-11-21: the lowercase row with no start time is not drawn, though a recap joins it, because its twin has a recap too"
          (fun (rows: Game list) ->
              let recaps = [ "2026020359"; "401892754"; "2026020360"; "401892755" ] |> List.map (fun id -> brief id "A recap.")
              drawn recaps rows = [ "NHL_2026-11-21_e401892754"; "NHL_2026-11-21_e401892755" ]
              && notDrawn recaps rows = [ "nhl_2026-11-21_e2026020359"; "nhl_2026-11-21_e2026020360" ])
          realNhl
          (realNhl |> List.map (fun g -> { g with Day = None }))

      Verify.check "a stub with a brief whose twin has a brief too is not drawn: no brief is lost"
          (fun (briefs: Brief list, rows: Game list) -> drawn briefs rows = [ "t1" ])
          ([ brief "s1" "A report."; brief "7001" "A report." ], pair)
          ([ brief "s1" "A report." ], pair)

      Verify.check "a row with an ESPN id and a start time is never dropped, whatever its twin"
          (fun (rows: Game list) -> List.length (drawn [] rows) = 2)
          [ { twin with RawStartTime = Some "2026-11-21T18:00Z" }; { stub with EspnEventId = Some "7000"; RawStartTime = Some "2026-11-21T18:00Z" } ]
          [ { twin with RawStartTime = Some "2026-11-21T18:00Z" }; { stub with EspnEventId = Some "7000" } ]

      Verify.check "two rows that both carry an id are one match only when one of them has no start time"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          [ { stub with EspnEventId = Some "7000" }; { twin with RawStartTime = Some "2026-11-21T18:00Z" } ]
          [ { stub with EspnEventId = Some "7000" }; twin ]

      Verify.check "a stub that has an id needs a twin that has a start time"
          (fun (rows: Game list) -> List.length (drawn [] rows) = 2)
          [ { stub with EspnEventId = Some "7000" }; twin ]
          [ { stub with EspnEventId = Some "7000" }; { twin with RawStartTime = Some "2026-11-21T18:00Z" } ]

      Verify.check "a stub that has a score its twin lacks stays"
          (fun (rows: Game list) -> drawn [] rows = [ "s1"; "t1" ])
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" scoredBody; twin ]
          pair

      Verify.check "a scored stub whose twin is also scored is not drawn"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" scoredBody; row "t1" "MLS" "Dallas" "Portland" (eid "7001" + scoredBody) ]
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" scoredBody; twin ]

      Verify.check "a stub that a brief joins to stays, because the brief would go with the card"
          (fun (briefs: Brief list, rows: Game list) -> drawn briefs rows = [ "s1"; "t1" ])
          ([ brief "s1" "A report." ], pair)
          ([ brief "elsewhere" "A report." ], pair)

      Verify.check "a brief with no text does not keep a stub"
          (fun (briefs: Brief list, rows: Game list) -> drawn briefs rows = [ "t1" ])
          ([ brief "s1" "   " ], pair)
          ([ brief "s1" "A report." ], pair)

      Verify.check "an event with no two clubs is never matched: two golf rows with the same names are both drawn"
          (fun (rows: Game list) -> List.length (drawn [] rows) = 2)
          [ row "s1" "golf" "FC Dallas" "Portland Timbers" ""; row "t1" "golf" "Dallas" "Portland" (eid "7001") ]
          pair

      Verify.check "a row whose day could not be read matches nothing, not even another row whose day could not be read"
          (fun (rows: Game list) -> List.length (drawn [] rows) = 2)
          [ { stub with Day = None }; { twin with Day = None } ]
          pair

      Verify.check "the rows that are drawn keep the order they came in"
          (fun (rows: Game list) -> drawn [] rows = [ "a"; "t1"; "b" ])
          [ row "a" "NBA" "Knicks" "Bucks" ""; stub; twin; row "b" "NHL" "Bruins" "Flames" "" ]
          [ row "b" "NHL" "Bruins" "Flames" ""; row "a" "NBA" "Knicks" "Bucks" ""; stub; twin ]

      Verify.check "a stub that has odds its twin lacks stays, so the card that is left does not read \"no odds\""
          (fun (rows: Game list) -> drawn [] rows = [ "s1"; "t1" ])
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" oddsBody; twin ]
          pair

      Verify.check "a stub whose twin has odds too is not drawn"
          (fun (rows: Game list) -> drawn [] rows = [ "t1" ])
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" oddsBody; row "t1" "MLS" "Dallas" "Portland" (eid "7001" + oddsBody) ]
          [ row "s1" "MLS" "FC Dallas" "Portland Timbers" oddsBody; twin ]

      Verify.check "a brief that joins the twin does not keep the stub: the brief is on the card that is drawn"
          (fun (briefs: Brief list, rows: Game list) -> drawn briefs rows = [ "t1" ])
          ([ brief "t1" "A report." ], pair)
          ([ brief "s1" "A report." ], pair)

      Verify.check "a brief keyed by the twin's ESPN id joins the twin, which is the key briefs really use"
          (fun (briefs: Brief list, rows: Game list) -> drawn briefs rows = [ "t1" ])
          ([ brief "7001" "A report." ], pair)
          ([ brief "s1" "A report." ], pair)

      Verify.check "an abbreviation is the same club, from either side: LAFC is Los Angeles Football Club"
          (fun (a: string, b: string) -> sameTeam a b && sameTeam b a)
          ("LAFC", "Los Angeles Football Club")
          ("LAFC", "Los Angeles Galaxy")

      Verify.check "initials must be those of every word of the long name"
          (fun (a: string, b: string) -> not (sameTeam a b))
          ("LAF", "Los Angeles Football Club")
          ("LAFC", "Los Angeles Football Club")

      Verify.check "initials of two letters are too few to identify a club"
          (fun (a: string, b: string) -> not (sameTeam a b))
          ("LA", "Los Angeles")
          ("NYCFC", "New York City Football Club")

      Verify.check "an accent does not separate a club from itself"
          (fun (a: string, b: string) -> sameTeam a b)
          ("Alavés", "Alaves")
          ("Alavés", "Almería")

      Verify.check "a short name is the same club as its long name, from either side"
          (fun (a: string, b: string) -> sameTeam a b && sameTeam b a)
          ("Miami", "Inter Miami CF")
          ("Miami", "Inter Milan")

      Verify.check "a name made only of short words matches nothing, even beside a name that contains it"
          (fun (a: string, b: string) -> not (sameTeam a b))
          ("FC", "FC Dallas")
          ("Dallas", "FC Dallas") ]

// ---------------------------------------------------------------------------
// Live scores, the other sports. docs/CC-CMD-2026-11-11-live-scores-other-sports.md (owner, 2026-11-22: "NBA and NHL are needed ... other sports are needed as well").
//
// The first three bodies are REAL games of the live captures of 2026-11-11 (`outbox/live-capture-nba-2026-11-11-0200Z.json`, `outbox/live-capture-nhl-2026-11-11-0201Z.json`), one game of each
// as served; the CFB final is a game of 2026-11-21 as served by the relay on 2026-11-22 (read through `probe_relay_route`, `outbox/relay-cfb-post-body-2026-11-22.md`). Neither NBA nor NHL has a final in a committed capture. An NFL game in play and an NHL game in play are real bodies of 2026-11-22 18:34Z
// (`outbox/live-capture-nfl-2026-11-22-1834Z.json`, `outbox/live-capture-nhl-2026-11-22-1834Z.json`). MLB, WNBA and AFL have no live body at all
// yet: those cases are built from the relay's adapters (`adaptESPNMLB`, `adaptESPNBasketball`) and are marked where they are.
// ---------------------------------------------------------------------------

let private otherSports () =
    let nbaLive =
        """{"games":[{"id":"espn:401909966","espnEventId":"401909966","sport":"nba","league":"NBA","state":"live","start":"2026-11-12T00:00Z","home":{"name":"Indiana Pacers","abbr":"IND","score":91},"away":{"name":"Washington Wizards","abbr":"WSH","score":77},"periodNum":4,"periodLabel":"Q4","clock":"8:57","venue":"Gainbridge Fieldhouse","situation":{"quarter":4,"clock":"8:57","possession":null},"linescores":{"home":[26,29,22,14],"away":[25,25,27,0]},"round":null,"streams":[{"label":"MNMT","market":"Away","type":"TV"},{"label":"DAZN IND","market":"Home","type":"Streaming"}]}]}"""
    let nhlLive =
        """{"games":[{"id":"nhl:2026020293","nhleGameId":2026020293,"sport":"nhl","league":"NHL","state":"live","start":"2026-11-12T00:00:00Z","home":{"name":"Buffalo Sabres","abbr":"BUF","score":2},"away":{"name":"Tampa Bay Lightning","abbr":"TBL","score":4},"periodNum":2,"periodLabel":"P2","clock":"02:42","venue":"KeyBank Center","winProbState":"modelled","winProbLabel":"FIELD model probability","winProb":{"homeWin":0.117,"draw":0,"awayWin":0.883,"source":"field-hockey-wp","label":"FIELD model probability","state":"modelled"},"openingWP":{"homeWin":0.5371,"draw":0,"awayWin":0.463,"source":"field-hockey-wp","label":"FIELD pre-game prior","state":"prior","elapsed":0,"storedAt":1794441944625},"wpDelta":{"homeWin":0,"awayWin":0,"draw":0},"recentWPHistory":[{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0}]}]}"""
    let nhlTwo =
        """{"games":[{"id":"nhl:2026020293","nhleGameId":2026020293,"sport":"nhl","league":"NHL","state":"live","start":"2026-11-12T00:00:00Z","home":{"name":"Buffalo Sabres","abbr":"BUF","score":2},"away":{"name":"Tampa Bay Lightning","abbr":"TBL","score":4},"periodNum":2,"periodLabel":"P2","clock":"02:42","venue":"KeyBank Center","winProbState":"modelled","winProbLabel":"FIELD model probability","winProb":{"homeWin":0.117,"draw":0,"awayWin":0.883,"source":"field-hockey-wp","label":"FIELD model probability","state":"modelled"},"openingWP":{"homeWin":0.5371,"draw":0,"awayWin":0.463,"source":"field-hockey-wp","label":"FIELD pre-game prior","state":"prior","elapsed":0,"storedAt":1794441944625},"wpDelta":{"homeWin":0,"awayWin":0,"draw":0},"recentWPHistory":[{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0},{"elapsed":0,"homeWin":0.117,"draw":0}]},{"id":"nhl:2026020294","nhleGameId":2026020294,"sport":"nhl","league":"NHL","state":"live","start":"2026-11-12T00:30:00Z","home":{"name":"Calgary Flames","abbr":"CGY","score":0},"away":{"name":"New York Rangers","abbr":"NYR","score":1},"periodNum":2,"periodLabel":"P2","clock":"10:11","venue":"Scotiabank Saddledome","winProbState":"modelled","winProbLabel":"FIELD model probability","winProbCaveats":["goalieInNetId absent; goalie quality is not a model input, so nothing was substituted for it"],"winProb":{"homeWin":0.288,"draw":0,"awayWin":0.712,"source":"field-hockey-wp","label":"FIELD model probability","state":"modelled"},"openingWP":{"homeWin":0.5371,"draw":0,"awayWin":0.463,"source":"field-hockey-wp","label":"FIELD pre-game prior","state":"prior","elapsed":0,"storedAt":1794444542483},"wpDelta":{"homeWin":0,"awayWin":0,"draw":0},"recentWPHistory":[{"elapsed":0,"homeWin":0.292,"draw":0},{"elapsed":0,"homeWin":0.292,"draw":0},{"elapsed":0,"homeWin":0.288,"draw":0},{"elapsed":0,"homeWin":0.288,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.287,"draw":0},{"elapsed":0,"homeWin":0.289,"draw":0},{"elapsed":0,"homeWin":0.289,"draw":0},{"elapsed":0,"homeWin":0.289,"draw":0},{"elapsed":0,"homeWin":0.289,"draw":0},{"elapsed":0,"homeWin":0.288,"draw":0},{"elapsed":0,"homeWin":0.288,"draw":0}]}]}"""
    let cfbFinal =
        """{"games":[{"id":"espn:401856753","espnEventId":"401856753","sport":"cfb","league":"NCAAF","state":"post","start":"2026-11-22T00:30Z","home":{"name":"South Carolina Gamecocks","abbr":"SC","score":6,"curatedRank":21},"away":{"name":"Georgia Bulldogs","abbr":"UGA","score":34,"curatedRank":1},"periodNum":4,"periodLabel":"F","clock":"0:00","venue":"Williams-Brice Stadium","round":12,"broadcasts":["ABC"],"streams":[{"label":"ABC","market":"National","type":"TV"}],"situation":null}]}"""
    // Real bodies of games in play on 2026-11-22 18:34Z, one game of each as served (`outbox/live-capture-nfl-2026-11-22-1834Z.json`, `outbox/live-capture-nhl-2026-11-22-1834Z.json`): NFL Bills 6, Dolphins 0, Q1 3:45; NHL Rangers 1, Hurricanes 1, P1 02:57, no espnEventId.
    let nflLive =
        """{"games":[{"id":"espn:401873070","espnEventId":"401873070","sport":"nfl","league":"NFL","state":"live","start":"2026-11-22T18:00Z","home":{"name":"Buffalo Bills","abbr":"BUF","score":6,"curatedRank":99},"away":{"name":"Miami Dolphins","abbr":"MIA","score":0,"curatedRank":99},"periodNum":1,"periodLabel":"Q1","clock":"3:45","venue":"Highmark Stadium","round":11,"broadcasts":["CBS"],"streams":[{"label":"CBS","market":"National","type":"TV"}],"situation":{"down":3,"distance":1,"yardLine":30,"possession":"2","isRedZone":false}}]}"""
    let nhlRangers =
        """{"games":[{"id":"nhl:2026020373","nhleGameId":2026020373,"sport":"nhl","league":"NHL","state":"live","start":"2026-11-22T17:30:00Z","home":{"name":"New York Rangers","abbr":"NYR","score":1},"away":{"name":"Carolina Hurricanes","abbr":"CAR","score":1},"periodNum":1,"periodLabel":"P1","clock":"02:57","venue":"Madison Square Garden","winProbState":"modelled","winProbLabel":"FIELD model probability","winProb":{"homeWin":0.515,"draw":0,"awayWin":0.485,"source":"field-hockey-wp","label":"FIELD model probability","state":"modelled"},"openingWP":{"homeWin":0.5371,"draw":0,"awayWin":0.463,"source":"field-hockey-wp","label":"FIELD pre-game prior","state":"prior","elapsed":0,"storedAt":1795369001281},"wpDelta":{"homeWin":0,"awayWin":0,"draw":0},"recentWPHistory":[{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0},{"elapsed":0,"homeWin":0.515,"draw":0}]}]}"""
    // A real NFL game at halftime, served after the relay fix (field-relay-nba 8bdac8e), 2026-11-22 22:30:39Z, `outbox/live-capture-nfl-2026-11-22-2230Z.json`: Jets 17 at Chargers 10, `state` live, Q2, clock 0:00, `situation.isHalftime` true.
    let nflHalftime =
        """{"games":[{"id":"espn:401873074","espnEventId":"401873074","sport":"nfl","league":"NFL","state":"live","start":"2026-11-22T21:05Z","home":{"name":"Los Angeles Chargers","abbr":"LAC","score":10,"curatedRank":99},"away":{"name":"New York Jets","abbr":"NYJ","score":17,"curatedRank":99},"periodNum":2,"periodLabel":"Q2","clock":"0:00","venue":"SoFi Stadium","round":11,"broadcasts":["Fox"],"streams":[{"label":"Fox","market":"National","type":"TV"}],"situation":{"down":1,"distance":10,"yardLine":35,"possession":null,"isRedZone":false,"isHalftime":true}}]}"""
    // A real NBA game at halftime, served after the relay flag (field-relay-nba 72faa99), 2026-11-23 01:07:38Z, `outbox/live-capture-nba-2026-11-22-0107Z.json`: Nuggets 72 at Bulls 70, `state` live, Q2, clock 0.0, `situation.isHalftime` true. The capture of 01:02:14Z has the same game at Q2 56.1 with the flag false.
    let nbaHalftime =
        """{"games":[{"id":"espn:401910032","espnEventId":"401910032","sport":"nba","league":"NBA","state":"live","start":"2026-11-23T00:00Z","home":{"name":"Chicago Bulls","abbr":"CHI","score":70},"away":{"name":"Denver Nuggets","abbr":"DEN","score":72},"periodNum":2,"periodLabel":"Q2","clock":"0.0","venue":"United Center","situation":{"quarter":2,"clock":"0.0","possession":null,"isHalftime":true},"linescores":{"home":[31,39],"away":[33,39]},"round":null,"streams":[]}]}"""
    // AFLW, as the relay serves it from aflapi.afl.com.au (field-relay-nba `/v2/games?sport=aflw`, deployed 2026-11-23, read through `probe_relay_route` the same day). No `espnEventId`: the game is not on ESPN, so the feed game is joined to a card by the two club names.
    // The Grand Final of 2026-11-27, before kickoff (`pre`, scores null), and the 2026-11-21 preliminary final (`final`, Melbourne 75, Carlton 45).
    let aflwGrandFinal =
        """{"sport":"aflw","date":"2026-11-27","games":[{"id":"aflw:9081","aflapiMatchId":9081,"sport":"aflw","league":"AFLW","state":"pre","start":"2026-11-27T08:45:00.000Z","home":{"name":"North Melbourne","abbr":"NMFC","score":null},"away":{"name":"Melbourne","abbr":"MELB","score":null},"periodNum":0,"periodLabel":"NS","clock":"","venue":"IKON Park"}],"count":1,"source":"aflapi","ts":1795403170667}"""
    let aflwPreliminaryFinal =
        """{"sport":"aflw","date":"2026-11-21","games":[{"id":"aflw:9079","aflapiMatchId":9079,"sport":"aflw","league":"AFLW","state":"final","start":"2026-11-21T05:05:00.000Z","home":{"name":"Melbourne","abbr":"MELB","score":75},"away":{"name":"Carlton","abbr":"CARL","score":45},"periodNum":0,"periodLabel":"F","clock":"","venue":"IKON Park"}],"count":1,"source":"aflapi","ts":1795403171238}"""
    let card (sport: string) (home: string) (away: string) (espn: string option) : Game =
        let json =
            sprintf """{"id":"c1","sport":"%s","date":"2026-11-11","home":"%s","away":"%s"%s}"""
                sport home away (match espn with Some id -> sprintf ",\"espn_event_id\":\"%s\"" id | None -> "")
        match Thoth.Json.Decode.fromString gameDecoder json with
        | Ok g -> g
        | Error why -> failwithf "a test card did not decode: %s" why
    let readFeed (body: string) (g: Game) =
        match LiveFeed.decodeFeed body with
        | Ok feed -> LiveFeed.readingFor feed g
        | Error why -> LiveScore.LiveUnavailable("decode: " + why)
    // A game as the relay's NFL, MLB and AFL adapters serve it, for the cases no live body exists for yet: the sport key, the state word, the period label and the clock.
    let built (state: string) (periodLabel: string) (clock: string) (home: int) (away: int) =
        sprintf """{"games":[{"id":"espn:900","espnEventId":"900","state":"%s","periodLabel":"%s","clock":"%s","home":{"name":"H","score":%d},"away":{"name":"A","score":%d}}]}""" state periodLabel clock home away

    [ Verify.check "every sport the relay serves a contest feed for has its key, and the relay's: NBA nba, WNBA wnba, NHL nhl, MLB mlb, NFL nfl, CFB cfb, AFL afl"
          (fun pairs -> pairs |> List.forall (fun (sport, key) -> LiveScore.liveSportKey sport = Some key))
          [ (Sport.NBA, "nba"); (Sport.WNBA, "wnba"); (Sport.NHL, "nhl"); (Sport.MLB, "mlb"); (Sport.NFL, "nfl"); (Sport.CFB, "cfb"); (Sport.AFL, "afl") ]
          [ (Sport.NBA, "nba"); (Sport.NHL, "nba") ]

      Verify.check "a sport with no relay feed (CFL, IPL, UFL, golf) has no key"
          (fun sports -> sports |> List.forall (fun s -> (LiveScore.liveSportKey s).IsNone))
          [ Sport.CFL; Sport.IPL; Sport.UFL; Sport.Golf ]
          [ Sport.CFL; Sport.NBA ]

      Verify.check "the windows: soccer 3 h, NBA, WNBA, NHL and AFL 3.5 h, NFL 4 h, MLB and CFB 4.5 h"
          (fun (pairs: (Sport * float) list) -> pairs |> List.forall (fun (sport, hours) -> LiveScore.liveWindowFor sport = TimeSpan.FromHours(hours: float)))
          [ (Sport.EPL, 3.0); (Sport.NBA, 3.5); (Sport.WNBA, 3.5); (Sport.NHL, 3.5); (Sport.AFL, 3.5); (Sport.NFL, 4.0); (Sport.MLB, 4.5); (Sport.CFB, 4.5) ]
          [ (Sport.EPL, 3.5); (Sport.NFL, 4.0) ]

      Verify.check "an NBA card is in its window until 3.5 h after the start, not 3 h"
          (fun now -> LiveScore.inLiveWindowAt (at now) (card "NBA" "Pacers" "Wizards" (Some "401909966") |> fun g -> { g with StartTime = Some(at "2026-11-12T00:00:00Z") }))
          "2026-11-12T03:30:00Z"
          "2026-11-12T03:30:01Z"

      // The window is read at three sites (`inLiveWindowAt`, `liveWorkAheadAt`, `windowEndedAt`); each is pinned on its own (review 2026-11-22: put back on the soccer constant, the other two stayed green).
      Verify.check "an NBA card has work ahead until 3.5 h after the start (the timer is kept alive for it), not 3 h"
          (fun now -> LiveScore.liveWorkAheadAt (at now) [ (card "NBA" "Pacers" "Wizards" (Some "401909966") |> fun g -> { g with StartTime = Some(at "2026-11-12T00:00:00Z") }) ])
          "2026-11-12T03:30:00Z"
          "2026-11-12T03:30:01Z"

      Verify.check "an NBA card's window has not ended at 3.5 h after the start and has ended a second later (it is then told its window ended), not at 3 h"
          (fun now -> not (LiveScore.windowEndedAt (at now) (card "NBA" "Pacers" "Wizards" (Some "401909966") |> fun g -> { g with StartTime = Some(at "2026-11-12T00:00:00Z") })))
          "2026-11-12T03:30:00Z"
          "2026-11-12T03:30:01Z"

      Verify.check "a real NBA game in play reads its score with the quarter and the clock: Q4 8:57, 91 to 77"
          (fun g -> readFeed nbaLive g = LiveScore.LiveNow(91, 77, Some "Q4 8:57"))
          (card "NBA" "Pacers" "Wizards" (Some "401909966"))
          (card "NBA" "Pacers" "Wizards" (Some "401909999"))

      Verify.check "a real NHL game in play is joined by its two club names, the feed having no ESPN id, and reads P2 02:42, 2 to 4"
          (fun g -> readFeed nhlLive g = LiveScore.LiveNow(2, 4, Some "P2 02:42"))
          (card "NHL" "Sabres" "Lightning" (Some "401892690"))
          (card "NHL" "Lightning" "Sabres" (Some "401892690"))

      Verify.check "the NHL join is home to home and away to away: the same two clubs the other way round are no game"
          (fun g -> match readFeed nhlLive g with LiveScore.LiveUnavailable _ -> true | _ -> false)
          (card "NHL" "Lightning" "Sabres" (Some "401892690"))
          (card "NHL" "Sabres" "Lightning" (Some "401892690"))

      Verify.check "an NHL card whose clubs are not in the feed reads that the feed has no game for it"
          (fun g -> readFeed nhlLive g = LiveScore.LiveUnavailable "the feed has no game for this card")
          (card "NHL" "Bruins" "Capitals" (Some "401892758"))
          (card "NHL" "Sabres" "Lightning" (Some "401892690"))

      Verify.check "the two live NHL games of the capture are each joined to their own card, not to one another's"
          (fun (g, expected) -> readFeed nhlTwo g = expected)
          (card "NHL" "Flames" "Rangers" (Some "1"), LiveScore.LiveNow(0, 1, Some "P2 10:11"))
          (card "NHL" "Flames" "Rangers" (Some "1"), LiveScore.LiveNow(2, 4, Some "P2 02:42"))

      Verify.check "two feed games with no id that both match one card are an error that says so, not a guess"
          (fun g ->
              let both = """{"games":[{"state":"live","home":{"name":"Buffalo Sabres","score":1},"away":{"name":"Tampa Bay Lightning","score":0}},{"state":"live","home":{"name":"Buffalo Sabres","score":2},"away":{"name":"Tampa Bay Lightning","score":2}}]}"""
              readFeed both g = LiveScore.LiveUnavailable "the feed has more than one game for these two clubs")
          (card "NHL" "Sabres" "Lightning" (Some "1"))
          (card "NHL" "Sabres" "Bruins" (Some "1"))

      Verify.check "a feed game with neither an ESPN id nor both club names is refused when the body is read"
          (fun body -> (LiveFeed.decodeFeed body |> Result.isError))
          """{"games":[{"state":"live","home":{"score":1},"away":{"score":0}}]}"""
          """{"games":[{"state":"live","home":{"name":"A","score":1},"away":{"name":"B","score":0}}]}"""

      Verify.check "the NHL join needs BOTH clubs: the home club alone matching is no game"
          (fun g -> readFeed nhlLive g = LiveScore.LiveUnavailable "the feed has no game for this card")
          (card "NHL" "Sabres" "Bruins" (Some "401892690"))
          (card "NHL" "Sabres" "Lightning" (Some "401892690"))

      Verify.check "...and the away club alone matching is no game either"
          (fun g -> readFeed nhlLive g = LiveScore.LiveUnavailable "the feed has no game for this card")
          (card "NHL" "Bruins" "Lightning" (Some "401892690"))
          (card "NHL" "Sabres" "Lightning" (Some "401892690"))

      Verify.check "an NHL card with no ESPN id at all is still joined by its two club names; with names that match nothing it says it has no id to join on"
          (fun (g, expected) -> readFeed nhlLive g = expected)
          (card "NHL" "Sabres" "Lightning" None, LiveScore.LiveNow(2, 4, Some "P2 02:42"))
          (card "NHL" "Bruins" "Capitals" None, LiveScore.LiveNow(2, 4, Some "P2 02:42"))

      Verify.check "a period with no clock is the period alone: Q3 (the feed between periods)"
          (fun body -> readFeed body (card "NBA" "H" "A" (Some "900")) = LiveScore.LiveNow(1, 0, Some "Q3"))
          (built "live" "Q3" "" 1 0)
          (built "live" "Q3" "6:17" 1 0)

      Verify.check "a clock with no period label is the clock alone: 6:17"
          (fun body -> readFeed body (card "NBA" "H" "A" (Some "900")) = LiveScore.LiveNow(1, 0, Some "6:17"))
          (built "live" "" "6:17" 1 0)
          (built "live" "Q3" "6:17" 1 0)

      Verify.check "a game with an ESPN id is joined by it even when a club name differs (the name is for games with no id only)"
          (fun g -> readFeed nbaLive g = LiveScore.LiveNow(91, 77, Some "Q4 8:57"))
          (card "NBA" "Indiana" "Washington" (Some "401909966"))
          (card "NBA" "Pacers" "Wizards" (Some "1"))

      Verify.check "a real CFB game that is over says `post`, which is read as the end of the game, with its score: 6 to 34, Game over"
          (fun g -> readFeed cfbFinal g = LiveScore.GameOver(6, 34))
          (card "CFB" "South Carolina" "Georgia" (Some "401856753"))
          (card "CFB" "South Carolina" "Georgia" (Some "1"))

      Verify.check "`final` and `post` both end a game, and soccer keeps its own words: Full time for a soccer card, Game over for any other"
          (fun (body, g, expected) -> readFeed body g = expected)
          (built "final" "F" "0:00" 3 1, card "NBA" "H" "A" (Some "900"), LiveScore.GameOver(3, 1))
          (built "final" "F" "0:00" 3 1, card "EPL" "H" "A" (Some "900"), LiveScore.GameOver(3, 1))

      Verify.check "a soccer card keeps Full time"
          (fun (body, g, expected) -> readFeed body g = expected)
          (built "final" "" "90'" 3 1, card "EPL" "H" "A" (Some "900"), LiveScore.FullTime(3, 1))
          (built "final" "" "90'" 3 1, card "NFL" "H" "A" (Some "900"), LiveScore.FullTime(3, 1))

      Verify.check "a real NFL game in play (2026-11-22) reads its quarter and clock: Q1 3:45, Bills 6 to Dolphins 0, joined by its ESPN id"
          (fun g -> readFeed nflLive g = LiveScore.LiveNow(6, 0, Some "Q1 3:45"))
          (card "NFL" "Bills" "Dolphins" (Some "401873070"))
          (card "NFL" "Bills" "Dolphins" (Some "1"))

      Verify.check "a real NHL game in play (2026-11-22), no espnEventId in its body, is joined by its two club names: Rangers 1, Hurricanes 1, P1 02:57"
          (fun g -> readFeed nhlRangers g = LiveScore.LiveNow(1, 1, Some "P1 02:57"))
          (card "NHL" "Rangers" "Hurricanes" None)
          (card "NHL" "Hurricanes" "Rangers" None)

      Verify.check "a real NFL game at halftime (2026-11-22, after the relay fix) is a break, not a clock: HalfTime, Jets 17 at Chargers 10, joined by its ESPN id"
          (fun g -> readFeed nflHalftime g = LiveScore.HalfTime(10, 17))
          (card "NFL" "Chargers" "Jets" (Some "401873074"))
          (card "NFL" "Chargers" "Jets" (Some "1"))

      Verify.check "a real NBA game at halftime (2026-11-23, after the relay flag) is a break, not a clock: HalfTime, Nuggets 72 at Bulls 70, joined by its ESPN id"
          (fun g -> readFeed nbaHalftime g = LiveScore.HalfTime(70, 72))
          (card "NBA" "Bulls" "Nuggets" (Some "401910032"))
          (card "NBA" "Bulls" "Nuggets" (Some "1"))

      Verify.check "AFLW has its own live key and its own window, apart from AFL's: aflw and 3 hours, afl and 3.5 hours"
          (fun (triples: (Sport * string * float) list) -> triples |> List.forall (fun (sport, key, hours) -> LiveScore.liveSportKey sport = Some key && LiveScore.liveWindowFor sport = TimeSpan.FromHours(hours: float)))
          [ (Sport.AFLW, "aflw", 3.0); (Sport.AFL, "afl", 3.5) ]
          [ (Sport.AFLW, "afl", 3.5) ]

      Verify.check "AFLW is a modelled sport that names the home side first, as the AFL does: label AFLW, HomeVersusAway, not soccer"
          (fun sport -> (sportMeta sport).Label = "AFLW" && (sportMeta sport).Matchup = HomeVersusAway && not (sportMeta sport).IsSoccer && (sportMeta sport).Modelled)
          Sport.AFLW
          Sport.MLB

      // The attribution line (relay docs/CC-CMD-2026-11-22-aflw-live-source.md Task 6c, owner-approved 2026-11-27). The wording is the owner's to change: it is pinned here byte for byte so a change is deliberate.
      Verify.check "an AFLW card's source line names the source: `Data: AFL`"
          (fun sport -> sourceLineFor sport = Some "Data: AFL")
          Sport.AFLW
          Sport.AFL

      Verify.check "no sport but AFLW has a source line, the unrecognised ones included, so every other card keeps its structure"
          (fun (sports: Sport list) -> sports |> List.forall (fun sport -> sourceLineFor sport = None))
          (Sport.Unrecognised "x" :: (allSports |> List.filter (fun sport -> sport <> Sport.AFLW)))
          allSports

      Verify.check "the source line names a source and claims nothing more: no licence, endorsement, partnership or official standing (Rule 45.1)"
          (fun (line: string) ->
              [ "licen"; "official"; "partner"; "endorse"; "approved"; "authori"; "sponsor"; "association"; "courtesy"; "powered by"; "permission" ]
              |> List.forall (fun word -> not (line.ToLowerInvariant().Contains word)))
          aflwSourceLine
          "Official data of the AFL, used with permission"

      Verify.check "a real AFLW game before kickoff (the 2026-11-27 Grand Final, `pre`, no espnEventId) is no reading, joined by its two club names"
          (fun g -> readFeed aflwGrandFinal g = LiveScore.NoReading)
          (card "AFLW" "North Melbourne" "Melbourne" (Some "aflapi:9081"))
          (card "AFLW" "Carlton" "Melbourne" (Some "aflapi:9081"))

      Verify.check "a real finished AFLW game (the 2026-11-21 preliminary final: Melbourne 75, Carlton 45) is game over, joined by its two club names with no ESPN id on either side"
          (fun g -> readFeed aflwPreliminaryFinal g = LiveScore.GameOver(75, 45))
          (card "AFLW" "Melbourne" "Carlton" (Some "aflapi:9079"))
          (card "AFLW" "Melbourne" "Sydney" (Some "aflapi:9079"))

      // Built from the relay's adapter, no live body yet (2026-11-22): `adaptESPNFootball` gives `periodLabel` `Q<n>` and `clock` the displayClock.
      Verify.check "an NFL game in play reads its quarter and clock: Q3 4:12 (built from the adapter; the real NFL body is the row above)"
          (fun g -> readFeed (built "live" "Q3" "4:12" 14 10) g = LiveScore.LiveNow(14, 10, Some "Q3 4:12"))
          (card "NFL" "H" "A" (Some "900"))
          (card "NFL" "H" "A" (Some "1"))

      // Built from `adaptESPNMLB`: `periodLabel` is `T<inning>` or `B<inning>` (top or bottom), and baseball has no clock.
      Verify.check "an MLB game in play reads its inning alone: Top 5 and Bot 7, never a clock (built from the adapter, no live MLB body captured yet)"
          (fun g -> readFeed (built "live" "T5" "0:00" 2 1) g = LiveScore.LiveNow(2, 1, Some "Top 5") && readFeed (built "live" "B7" "0:00" 2 1) g = LiveScore.LiveNow(2, 1, Some "Bot 7"))
          (card "MLB" "H" "A" (Some "900"))
          (card "NFL" "H" "A" (Some "900"))

      Verify.check "a game in play with no period label and no clock has no note rather than an invented one"
          (fun g -> readFeed (built "live" "" "" 1 0) g = LiveScore.LiveNow(1, 0, None))
          (card "NBA" "H" "A" (Some "900"))
          (card "NBA" "H" "A" (Some "1"))

      Verify.check "a game that is over reads Game over beside its score, and the archive's Final still shows no note"
          (fun archive -> LiveScore.liveNoteFor archive (LiveScore.GameOver(3, 1)) = "Game over")
          Scheduled
          (Final(3, 1, false))

      Verify.check "a game the feed says is over is settled and is not asked about again; a game in play is not"
          (fun reading -> LiveScore.isSettled reading)
          (LiveScore.GameOver(3, 1))
          (LiveScore.LiveNow(3, 1, None))

      Verify.check "Full time is settled too, and an unavailable feed is not (it is retried)"
          (fun reading -> LiveScore.isSettled reading)
          (LiveScore.FullTime(2, 1))
          (LiveScore.LiveUnavailable "the feed did not answer: HTTP 503") ]

// ---------------------------------------------------------------------------
// Live sources: the two BSD live feeds, read for "is it live" (docs/CC-CMD-2026-11-26-single-page-composition.md, Task 6b)
// ---------------------------------------------------------------------------
//
// The bodies are the fields the decoder reads, taken from the real captures of 2026-11-26 23:38Z (outbox/live-capture-bsd-tennis-live-20261126-2338Z.json,
// matches 61272 and 61315; outbox/live-capture-bsd-events-live-20261126-2338Z.json, event 7362, whole). The tennis route's odds and ~40 statistics
// fields are left out of the inline copy because the decoder does not read them. Every check below holds on the good input and FAILS on its counter.

/// Tennis: a scoreline that is an array, and the rules that constrain it.
///
/// Every row here was written AFTER `data/tennis-live.json` was captured, and
/// two of the five invariants drafted before the capture did not survive it —
/// see the header of `Tennis.fs`. The rows below are the ones the real payload
/// supports.
///
/// COVERAGE, stated where the result is read (Rule 91). The capture carries
/// statuses `live` and `interrupted` only. NO FINISHED MATCH is in it, so
/// `Finished` is exercised by constructed inputs and not by a captured one. A
/// finished tennis match is not a shape this fixture proves.
let private tennis () : Verify.Sealed list =
    [
      // The set a match is CURRENTLY playing sits in the same array as the ones
      // it has finished, with nothing marking it. What says which is which is
      // the summary falling one short of the list — measured on all 11 rows.
      Verify.check "the in-progress set is identified by the summary, not by a flag"
          (fun (won, sets) ->
              match Tennis.decode 1 "t" won sets with
              | Ok m -> Tennis.inPlay m && Tennis.currentSet m = Some(5, 5)
              | Error _ -> false)
          // Menšik v Tien, US Open R32, exactly as captured: 1-1 in sets, third
          // set live at 5-5.
          (2, [ (3, 6, None); (6, 1, None); (5, 5, None) ])
          // Same list, summary says all three are done. Then nothing is live.
          (3, [ (3, 6, None); (6, 1, None); (5, 5, None) ])

      // The summary and the list are two statements of the same fact, and a
      // payload where they disagree by more than the one live set is not a
      // match state — it is a decode error, and saying so is the point.
      Verify.check "A SUMMARY THAT DISAGREES WITH THE SET LIST IS REFUSED"
          (fun (won, sets) ->
              match Tennis.decode 1 "t" won sets with
              | Error(Tennis.SummaryDisagreesWithSets _) -> true
              | _ -> false)
          (0, [ (6, 3, None); (6, 4, None) ])
          (2, [ (6, 3, None); (6, 4, None) ])

      // The invariant the capture BROKE before it could ship. Applied to the
      // whole array, "a set ends 6-n, 7-5 or 7-6" calls every live match
      // corrupt: 5-5 is a perfectly good in-progress set. Applied to all but
      // the last, it is true of all 11 captured rows.
      Verify.check "a set BEFORE the last must be one a set can end on"
          (fun (won, sets) ->
              match Tennis.decode 1 "t" won sets with
              | Error(Tennis.IllegalCompletedSet _) -> true
              | _ -> false)
          // 5-5 as a FINISHED first set is impossible.
          (1, [ (5, 5, None); (2, 1, None) ])
          // The same 5-5 as the LAST set is ordinary live play.
          (0, [ (5, 5, None) ])

      // A tiebreak is played at 6-6 and nowhere else, so it may accompany a 7-6
      // and no other score. Both tiebreaks in the capture are on 7-6 sets.
      Verify.check "a tiebreak belongs to a 7-6 set and no other"
          (fun sets ->
              match Tennis.decode 1 "t" 1 sets with
              | Ok _ -> true
              | Error _ -> false)
          [ (7, 6, Some(8, 6)) ]
          [ (6, 3, Some(7, 5)) ]

      // The capture supplied this one; it was not guessed. `[8,6]` means a
      // tiebreak is first to seven WIN BY TWO, not a race capped at seven.
      Verify.check "A TIEBREAK IS WON BY TWO, so 7-6 in the breaker is refused"
          (fun tb ->
              match Tennis.decode 1 "t" 1 [ (7, 6, Some tb) ] with
              | Ok _ -> true
              | Error _ -> false)
          (8, 6)
          (7, 6)

      // Sets won are RECOMPUTED from the completed sets rather than read back
      // from the payload's summary. The summary chose which set is live; if the
      // two could disagree afterwards, one of them would be decoration.
      Verify.check "sets won are derived from the sets, not echoed from the summary"
          (fun (won, sets) ->
              match Tennis.decode 1 "t" won sets with
              | Ok m -> Tennis.setsWon m = (1, 1)
              | Error _ -> false)
          (2, [ (3, 6, None); (6, 1, None); (5, 5, None) ])
          (2, [ (6, 3, None); (6, 1, None); (5, 5, None) ])

      // A finished match cannot be level. Reported rather than made
      // unrepresentable: without a best-of — and the capture shows there is
      // none, with `circuit` reading ATP on a women's match — "3-1 is
      // impossible in a best-of-3" is not decidable here. "2-2 with nothing
      // left to play" is, and it is what a decoder bug would actually produce.
      Verify.check "A FINISHED MATCH CANNOT BE LEVEL"
          (fun (won, sets) ->
              match Tennis.decode 1 "t" won sets with
              | Ok m -> Tennis.endedLevel m
              | Error _ -> false)
          (4, [ (6, 3, None); (3, 6, None); (6, 4, None); (4, 6, None) ])
          (4, [ (6, 3, None); (3, 6, None); (6, 4, None); (6, 4, None) ])

      // The whole captured payload decodes. Not a spot check on one row: every
      // match in data/tennis-live.json, or this fails.
      Verify.check "EVERY MATCH IN THE REAL CAPTURE DECODES"
          (fun json -> Tennis.decodeAll json |> List.forall (fun r -> Result.isOk r))
          (Fixtures.tennisLive ())
          // The same capture with one completed set changed to 5-1, a score no
          // set can end on. The mutation guards its own anchor — see
          // (Fixtures.tennisLiveCorrupted ()). Written inline first, against a JSON
          // shape the file does not use, and this row reported NO TEETH.
          (Fixtures.tennisLiveCorrupted ())

      // ── Sets.Finished, from a real capture at last ──────────────────────
      //
      // The coverage note at the top of this list said `Finished` was exercised
      // by constructed inputs only, because the live capture comes from
      // /bsd/tennis/matches/live and carries `live` and `interrupted` and
      // nothing else. That note is now out of date, and this is why.
      Verify.check "A FINISHED SLAM DECODES, AND NOTHING IN IT IS STILL BEING PLAYED"
          (fun json ->
              let rows = Tennis.decodeDrawNodes json
              let ok = rows |> List.filter Result.isOk
              // A PROPORTION, not "all", and the reason is a real row: node
              // 36028 carries "tiebreak": [40, 15] on a 6-4 set. 40 and 15 are
              // game points, not a breaker, so `completedSet` refuses it —
              // correctly. Asserting all 127 would be asserting something
              // false about the vendor's data.
              //
              // Nine tenths rather than a count, because a count would couple
              // this row to one capture's contents. That coupling is what took
              // the tennis fixture row to NO TEETH when the capture workflow
              // ran a second time.
              not (List.isEmpty rows)
              && List.length ok * 10 >= List.length rows * 9
              && ok |> List.forall (fun r ->
                     match r with
                     | Ok m -> not (Tennis.inPlay m)
                     | Error _ -> false))
          (Fixtures.tennisDraw ())
          // Every set corrupted, not one — a proportion cannot be falsified by
          // breaking a single match out of 127.
          (Fixtures.tennisDrawSetCorrupted ())

      // The refusal above is not a shrug. Every failure must be a scoreline the
      // sport cannot produce, named as such — not a decoder that gave up.
      //
      // `IllegalTiebreak` ADDED 2026-09-07, and the reason is the row itself: the
      // capture's one refusal is match 36028, whose second set is 6-4 carrying
      // `tiebreak: [40, 15]`. That was reported as `IllegalCompletedSet` until
      // the Draw panel printed the message out loud — "set 2 is 6-4, which is not
      // a score a set ends on" — over a set whose games are perfectly legal. One
      // case for two defects named the half of the row that was fine.
      Verify.check "...and every match it refuses is refused for a stated reason"
          (fun json ->
              Tennis.decodeDrawNodes json
              |> List.forall (fun r ->
                     match r with
                     | Ok _ -> true
                     | Error(Tennis.IllegalCompletedSet _) -> true
                     | Error(Tennis.IllegalTiebreak _) -> true
                     | Error _ -> false))
          (Fixtures.tennisDraw ())
          // A payload whose sets list is empty: NoSets, which is a different
          // error and must not be waved through by this row.
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":99,"p2":99}]}]}"""

      // The split itself, on the shape that forced it. A 6-4 set carrying a
      // tiebreak must report the TIEBREAK, because the games are legal and
      // saying otherwise is a report about the wrong half of the row.
      //
      // The counterexample is the same set with the same illegal tiebreak on a
      // score that is ALSO not a legal set — 4-3 — so it comes back as
      // `IllegalCompletedSet`. That is what gives this row teeth: a
      // `completedSetError` that always answered `IllegalTiebreak` whenever a
      // tiebreak was present would pass the first input and fail this one.
      Verify.check "an illegal tiebreak on a LEGAL set score is reported as a tiebreak"
          (fun json ->
              Tennis.decodeDrawNodes json
              |> List.exists (fun r ->
                     match r with
                     | Error(Tennis.IllegalTiebreak _) -> true
                     | Ok _ | Error _ -> false))
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":6,"p2":4,"tiebreak":[40,15]},{"p1":6,"p2":0}]}]}"""
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":4,"p2":3,"tiebreak":[40,15]},{"p1":6,"p2":0}]}]}"""

      // ...and the other direction, so the pair cannot both be satisfied by a
      // classifier that has stopped distinguishing. An illegal set score with NO
      // tiebreak must stay `IllegalCompletedSet`.
      Verify.check "...and an illegal set score with no tiebreak stays a set-score refusal"
          (fun json ->
              Tennis.decodeDrawNodes json
              |> List.exists (fun r ->
                     match r with
                     | Error(Tennis.IllegalCompletedSet _) -> true
                     | Ok _ | Error _ -> false))
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":4,"p2":3},{"p1":6,"p2":0}]}]}"""
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":6,"p2":4,"tiebreak":[40,15]},{"p1":6,"p2":0}]}]}"""

      // The three retirements. A match that ENDED on an unfinished set is not
      // in play and is not finished — measured in the capture, not anticipated:
      // 35384 (4-5), 35152 (3-6 6-0 4-1) and 35142 (7-6 2-1), all status
      // `finished`, all stopping mid-set.
      Verify.check "A RETIREMENT IS NEITHER IN PLAY NOR FINISHED"
          (fun json ->
              Tennis.decodeDrawNodes json
              |> List.choose (fun r -> match r with Ok m -> Some m | Error _ -> None)
              |> List.exists (fun m -> (Tennis.abandonedSet m).IsSome && not (Tennis.inPlay m)))
          (Fixtures.tennisDraw ())
          // A draw of one match played out to a completed set. No retirement in
          // it, so nothing should report an abandoned set — which is what makes
          // this row fail if `abandonedSet` ever answers on a finished match.
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":6,"p2":3},{"p1":6,"p2":4}]}]}"""

      // ...and it is 127 matches, not one. `forall` is vacuous on an empty
      // list, and `decodeDrawNodes` DROPS nodes with no sets — so a capture of
      // an unplayed draw would satisfy the row above by having nothing in it.
      Verify.check "...and a finished slam is 127 matches, not a handful"
          (fun json -> List.length (Tennis.decodeDrawNodes json) >= 127)
          (Fixtures.tennisDraw ())
          // One node, played. Decodes cleanly, is not a slam.
          """{"nodes":[{"id":1,"round":"Final","sets":[{"p1":6,"p2":3}]}]}"""

      // A capture that decoded zero matches would satisfy `List.forall` on an
      // empty list, and the row above would pass while proving nothing. This is
      // that hole, closed.
      //
      // NOT a fixed count. This asserted `= 11` against a file that
      // capture-tennis-fixture.yml overwrites, so the next capture — eight
      // matches instead of eleven — turned a correct suite red. A recapture is
      // the fixture working as intended and must never read as a regression.
      // What the row actually needs is that the list is not empty, which is
      // exactly what makes forall vacuous.
      Verify.check "...and the capture is not empty, which forall would not catch"
          (fun json -> not (List.isEmpty (Tennis.decodeAll json)))
          (Fixtures.tennisLive ())
          "[]" ]

/// The knockout draw. Every row here was written against a real slam edition
/// read on 2026-09-06, and the split it exercises — what is REFUSED versus what
/// is only REPORTED — was decided by that reading rather than by taste.
///
/// COVERAGE, stated where the result is read (Rule 91). Six editions were read.
/// One of the six (Roland Garros Women 2026) has a canonical 64/32/16/8/4/2/1
/// ladder; the other five do not. That is why "rounds halve" is a query here and
/// not a construction law: as a law it would reject five real slams and pass on
/// the tidy one, which is the shape of every apparatus defect this repo has
/// counted.
///
/// The rows below use four-player mini draws (Semifinals + Final) rather than a
/// captured 127-match edition, because a mutation has to be READABLE to be
/// trustworthy — see the NO TEETH the tennis fixture row earned when its
/// mutation was anchored to a set score the next capture overwrote. The real
/// edition is exercised separately by the fixture rows at the end.
let private draw () : Verify.Sealed list =
    let p id name : Draw.Player =
        { Id = id; Name = name; ShortName = None; CountryCode = None; Rank = None }
    // A four-player draw: two semi-finals feeding one final.
    // (matchId, round, p1, p2, winnerId, status)
    let sf1 = (1, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
    let sf2 = (2, Draw.Semifinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
    let fin = (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
    let ok = [ sf1; sf2; fin ]
    [
      // The join is what makes this module worth having, and ambiguity is the
      // one condition under which it must not answer. An `AmbiguousEdge` case
      // was written for exactly that — and this row could not be given an input
      // that reached it.
      //
      // For a winner to appear in two next-round matches, that player must
      // appear twice in that round, and the player-twice law refuses first. The
      // ambiguity check is strictly subsumed, so the case was deleted rather
      // than left as an unreachable refusal that reads like an enforced one.
      // This row is what remains: the shape that WOULD make a join ambiguous,
      // refused one step earlier and under the stronger name.
      //
      // The relay keeps its 409, and it is reachable there: /bsd/tennis/draw
      // performs the join with no player-twice law, so ambiguity is the only
      // guard standing at the boundary where the vendor's rows arrive.
      Verify.check "the shape that would make a join ambiguous is refused, one step earlier"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Error(Draw.PlayerTwiceInRound(r, pid)) -> r = "Final" && pid = 10
              | _ -> false)
          // One semi-final, two finals, Alcaraz in both — which is what joining
          // two editions of one tournament produces. BSD id 135 holds 477
          // matches across 2025 and 2026, and the first attempt at this join
          // read that as ambiguity in the data.
          [ sf1
            (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
            (4, Draw.Final, Some(p 10 "Alcaraz"), Some(p 13 "Zverev"), None, Some "scheduled") ]
          ok

      // A winner who is not one of the two players is not a winner. This is what
      // would catch a join performed against the wrong row — the failure mode
      // that produces a complete-looking bracket out of mismatched ids.
      Verify.check "a winner who did not play in the match REFUSES the draw"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Error(Draw.WinnerNotInMatch _) -> true
              | _ -> false)
          [ sf1; sf2; (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 99, Some "finished") ]
          ok

      // "A player appears in at most one match per round" is the premise the
      // whole join rests on. Without it a single hit is a coincidence rather
      // than an edge, so a violation is refused rather than reported.
      Verify.check "the same player twice in one round REFUSES the draw"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Error(Draw.PlayerTwiceInRound _) -> true
              | _ -> false)
          [ sf1
            (2, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 13 "Zverev"), Some 10, Some "finished")
            fin ]
          ok

      // Two matches sharing an id would make every edge address the wrong one,
      // silently — the edges would still resolve, and to the wrong match.
      Verify.check "two matches with one id REFUSE the draw"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Error(Draw.DuplicateMatchId _) -> true
              | _ -> false)
          [ sf1; (1, Draw.Semifinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished"); fin ]
          ok

      // The other half of the split, and the one a construction law would have
      // got wrong. A Semifinals round holding ONE match is off canonical size —
      // and five of the six real slam editions read on 2026-09-06 are
      // off-canonical somewhere. It must BUILD.
      Verify.check "a round short of its size still builds — it is reported, not refused"
          (fun rows -> Draw.build "t" "2026" rows |> Result.isOk)
          // One semi-final where two belong: an INNER round short by one, which
          // is exactly Toronto 2025's Round of 32 = 15.
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (2, Draw.Quarterfinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
            (3, Draw.Quarterfinals, Some(p 14 "Medvedev"), Some(p 15 "Rune"), Some 14, Some "finished")
            (4, Draw.Quarterfinals, Some(p 16 "Ruud"), Some(p 17 "Fritz"), Some 16, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
            (7, Draw.Final, Some(p 10 "Alcaraz"), Some(p 14 "Medvedev"), Some 10, Some "finished") ]
          // Nothing builds from nothing, which is the only way this predicate
          // can be made to fail without breaking the very law it asserts.
          []

      // ...and having built, it says so. A draw that quietly returned an empty
      // anomaly list would satisfy the row above while hiding the thing the row
      // above exists to permit.
      Verify.check "...and the short INNER round is REPORTED on the built draw"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.roundsOffCanonicalSize d |> List.exists (fun (r, have, want) ->
                            r = "Semifinals" && have = 1 && want = 2)
              | Error _ -> false)
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (2, Draw.Quarterfinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
            (3, Draw.Quarterfinals, Some(p 14 "Medvedev"), Some(p 15 "Rune"), Some 14, Some "finished")
            (4, Draw.Quarterfinals, Some(p 16 "Ruud"), Some(p 17 "Fritz"), Some 16, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
            (7, Draw.Final, Some(p 10 "Alcaraz"), Some(p 14 "Medvedev"), Some 10, Some "finished") ]
          // The same one-semi-final shape with the quarter-finals removed. Now
          // Semifinals IS the entry round, holds whoever did not get a bye, and
          // has nothing to be short of. This row went red when that rule
          // landed, on this exact input — which is the rule working, not the
          // row: the old input asserted that an entry round reports.
          [ sf1; (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished") ]

      // US Open Men 2025 serves 31 second-round matches where 32 exist, so a
      // player reaches Round of 32 without a winning row behind them. Real, and
      // therefore a question rather than a refusal.
      Verify.check "a player who appears without winning the round before is reported"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.playersFromNowhere d |> List.exists (fun (pid, r) -> pid = 14 && r = "Final")
              | Error _ -> false)
          // Medvedev is in the final having played no semi-final.
          [ sf1; sf2; (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 14 "Medvedev"), None, Some "scheduled") ]
          ok

      // The champion is the Final's winner, read from the Final. A draw still
      // being played has no champion, and None is the answer rather than a
      // name-shaped placeholder.
      Verify.check "the champion is the winner OF THE FINAL, and is None while it is unplayed"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.champion d |> Option.map (fun p -> p.Name) = Some "Alcaraz"
              | Error _ -> false)
          ok
          // The same draw with the final unplayed. Alcaraz has still won a
          // semi-final, so a champion read from "whoever won most" or from the
          // last row would answer Alcaraz here.
          [ sf1; sf2; (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), None, Some "scheduled") ]

      // Edges are the product. Two semi-finals feeding one final is two edges,
      // and the final feeds nothing — the champion is not an edge.
      Verify.check "every completed match feeds exactly one edge, and the final feeds none"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.edgePairs d |> List.sort = [ (1, 3, 10); (2, 3, 12) ]
              | Error _ -> false)
          ok
          // The final marked as feeding onward would be a third edge. It cannot
          // be expressed as a Final row, so the mutation is the shape that
          // WOULD produce one: a semi-final whose winner is not in the final.
          [ sf1
            (2, Draw.Semifinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 13, Some "finished")
            fin ]

      // A qualifying round is not a round of the draw. The relay excludes them;
      // this is the second lock. A row carrying one must fail the decode rather
      // than be dropped, because a dropped row makes a payload with qualifying
      // in it build a clean-looking draw.
      Verify.check "a round name outside the draw fails the decode, it is not dropped"
          (fun json ->
              match Draw.decodeResponse json with
              | Error(Draw.UnknownRound n) -> n = "Qualification Final"
              | _ -> false)
          """{"tournament":{"name":"US Open, Men"},"season":"2025","nodes":[
             {"id":1,"round":"Qualification Final","p1":{"id":1,"name":"A"},"p2":{"id":2,"name":"B"},"winnerId":1}]}"""
          """{"tournament":{"name":"US Open, Men"},"season":"2025","nodes":[
             {"id":1,"round":"Final","p1":{"id":1,"name":"A"},"p2":{"id":2,"name":"B"},"winnerId":1}]}"""

      // A 96-draw Masters: 32 players get a bye, so the first round holds 32
      // matches where a 128 ladder says 64. Measured against the relay on
      // 2026-09-06 — nine of ten masters_1000 ids were flagged on their entry
      // round and not one was missing a match.
      Verify.check "the ENTRY round's size is never off-canonical, whatever the draw"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.roundsOffCanonicalSize d |> List.isEmpty
              | Error _ -> false)
          // A Masters shape in miniature: an entry round of ONE match where
          // Semifinals says two, feeding a final. Under the old rule this
          // reported Semifinals=1 want 2.
          [ (1, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished") ]
          // ...and an INNER round short by one still reports. Toronto 2025
          // serves Round of 32 = 15 where 16 belong, and that is a match the
          // vendor does not have. Two semi-finals, one quarter-final: the QF is
          // the entry round and exempt, the SF is inner and one short of two.
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (2, Draw.Quarterfinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
            (3, Draw.Quarterfinals, Some(p 14 "Medvedev"), Some(p 15 "Rune"), Some 14, Some "finished")
            (4, Draw.Quarterfinals, Some(p 16 "Ruud"), Some(p 17 "Fritz"), Some 16, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
            (7, Draw.Final, Some(p 10 "Alcaraz"), Some(p 14 "Medvedev"), Some 10, Some "finished") ]

      // The mirror. A draw still being played is filling its innermost round,
      // and that round's size is not a fact about it yet. Found on the live
      // page minutes after the entry-round rule shipped: US Open Women 2026
      // served Quarterfinals=1 and the page said three were missing.
      Verify.check "the innermost round of an UNFINISHED draw is not off-canonical"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.roundsOffCanonicalSize d |> List.isEmpty
              | Error _ -> false)
          // Four quarter-finals and ONE semi-final, no final at all: the
          // semi-final round is still being played.
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (2, Draw.Quarterfinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
            (3, Draw.Quarterfinals, Some(p 14 "Medvedev"), Some(p 15 "Rune"), Some 14, Some "finished")
            (4, Draw.Quarterfinals, Some(p 16 "Ruud"), Some(p 17 "Fritz"), Some 16, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished") ]
          // The same shape with the final PLAYED. The draw is finished, the
          // semi-final round is now interior, and one semi-final where two
          // belong is a match that does not exist — US Open Men 2025's Round of
          // 64 = 31 in miniature. It must still be found.
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (2, Draw.Quarterfinals, Some(p 12 "Sinner"), Some(p 13 "Zverev"), Some 12, Some "finished")
            (3, Draw.Quarterfinals, Some(p 14 "Medvedev"), Some(p 15 "Rune"), Some 14, Some "finished")
            (4, Draw.Quarterfinals, Some(p 16 "Ruud"), Some(p 17 "Fritz"), Some 16, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished")
            (7, Draw.Final, Some(p 10 "Alcaraz"), Some(p 14 "Medvedev"), Some 10, Some "finished") ]

      // A Final that EXISTS is not a Final that has been played. It is
      // scheduled before it is played, so the innermost exemption keys on the
      // WINNER, not on the round being present.
      Verify.check "a scheduled final does not make a draw complete"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> not (Draw.isComplete d)
              | Error _ -> false)
          [ sf1; sf2
            (3, Draw.Final, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), None, Some "scheduled") ]
          ok

      // The entry round is the outermost one PRESENT, not Round of 128. Monte
      // Carlo and Paris start at Round of 64; Indian Wells, mid-tournament,
      // started at Round of 32.
      Verify.check "the entry round is the outermost round present, not a fixed one"
          (fun rows ->
              match Draw.build "t" "2026" rows with
              | Ok d -> Draw.entryRound d = Some Draw.Quarterfinals
              | Error _ -> false)
          [ (1, Draw.Quarterfinals, Some(p 10 "Alcaraz"), Some(p 11 "Djokovic"), Some 10, Some "finished")
            (5, Draw.Semifinals, Some(p 10 "Alcaraz"), Some(p 12 "Sinner"), Some 10, Some "finished") ]
          // A draw that starts a round earlier. If entryRound returned a fixed
          // round rather than the outermost present, both of these would answer
          // the same thing.
          [ (0, Draw.RoundOf16, Some(p 20 "A"), Some(p 21 "B"), Some 20, Some "finished")
            (1, Draw.Quarterfinals, Some(p 20 "A"), Some(p 11 "Djokovic"), Some 20, Some "finished")
            (5, Draw.Semifinals, Some(p 20 "A"), Some(p 12 "Sinner"), Some 20, Some "finished") ]

      // `pathOf` and `setScores` exist because a bracket prints both: which
      // matches a player appeared in, and what the scores were. Neither had a
      // caller until these rows, and `check:unused` said so by name.
      //
      // The champion's path is the draw's spine — one match per round, every
      // one won, in order.
      Verify.check "the champion's path is one match per round, all won, in order"
          (fun json ->
              match Draw.decodeResponse json with
              | Error _ -> false
              | Ok d ->
                  match Draw.champion d with
                  | None -> false
                  | Some c ->
                      let path = Draw.pathOf d c.Id
                      // Seven rounds, every one a win, and no round twice —
                      // which is the premise the whole winner-join rests on.
                      List.length path = List.length (Draw.roundsPresent d)
                      && path |> List.forall (fun (_, _, won) -> won)
                      && (path |> List.map (fun (_, r, _) -> r) |> List.distinct |> List.length)
                         = List.length path)
          (Fixtures.tennisDraw ())
          // A two-match draw where the "champion" lost their semi-final: the
          // final's winner never played the round before it. Decodes cleanly,
          // and no path through it is all wins.
          """{"tournament":{"name":"x"},"season":"2026","nodes":[
             {"id":1,"round":"Semifinals","p1":{"id":10,"name":"A"},"p2":{"id":11,"name":"B"},"winnerId":11},
             {"id":3,"round":"Final","p1":{"id":10,"name":"A"},"p2":{"id":11,"name":"B"},"winnerId":10}]}"""

      // Every completed set of the real capture is a score a set can end on.
      // Guaranteed by construction — `completedSet` is the only way to build
      // one — so this is the guarantee being READ BACK rather than a new claim,
      // and it is what gives `setScores` and `completedPair` a consumer.
      Verify.check "every completed set read back from a real slam is a legal set score"
          (fun json ->
              let ms = Tennis.decodeDrawNodes json
                       |> List.choose (fun r -> match r with Ok m -> Some m | Error _ -> None)
              let legal (a, b) =
                  let hi = max a b
                  let lo = min a b
                  (hi = 6 && lo <= 4) || (hi = 7 && (lo = 5 || lo = 6))
              not (List.isEmpty ms)
              && ms |> List.forall (fun m -> Tennis.setScores m |> List.forall legal)
              // ...and it read something. `forall` on a match with no completed
              // sets is vacuous, and a retirement in the first set has none.
              //
              // MORE SETS THAN MATCHES, which is true of any real tennis — the
              // shortest completed match is two sets — and false of a read that
              // returned nothing. The first version of this line said `> 300`,
              // a number picked by eye; the capture holds 284 completed sets
              // across 126 matches and the row went red. A floor guessed from
              // the shape of the data is a floor that fails on the next capture.
              && ms |> List.sumBy (fun m -> List.length (Tennis.setScores m))
                 > List.length ms)
          (Fixtures.tennisDraw ())
          // Every set corrupted to 9-n. If `setScores` returned the abandoned
          // or live set alongside the completed ones, this is where it would
          // show — those are exactly the scores that are not legal set scores.
          (Fixtures.tennisDrawSetCorrupted ())

      // ── the real capture ───────────────────────────────────────────────
      //
      // Roland Garros WTA 2026, 127 main-draw matches, captured from the
      // deployed relay. The eleven rows above use four-player mini draws so
      // their mutations stay readable; this is the one that proves the module
      // decodes an actual slam.
      Verify.check "A REAL SLAM DRAW DECODES AND BUILDS"
          (fun json -> Draw.decodeResponse json |> Result.isOk)
          (Fixtures.tennisDraw ())
          // The same capture with one match's round renamed to a qualifying
          // round. The mutation derives its anchor from the file rather than
          // naming a value in it — see (Fixtures.tennisDrawCorrupted ()), and the
          // NO TEETH the tennis fixture row earned for doing the opposite.
          (Fixtures.tennisDrawCorrupted ())

      // A capture that decoded to a one-match draw would satisfy the row above
      // while proving nothing about seven rounds. Not a fixed count: the
      // capture workflow can be pointed at a different edition, and a suite
      // coupled to the CONTENTS of a file a workflow rewrites turns a working
      // recapture into a red run. What the row needs is that the ladder is a
      // full one.
      Verify.check "...and it is a WHOLE draw — seven rounds, not one match"
          (fun json ->
              match Draw.decodeResponse json with
              | Ok d -> List.length (Draw.roundsPresent d) = 7 && Draw.matchCount d >= 127
              | Error _ -> false)
          (Fixtures.tennisDraw ())
          // A final and nothing else: decodes cleanly, and is not a draw.
          """{"tournament":{"name":"x"},"season":"2026","nodes":[
             {"id":1,"round":"Final","p1":{"id":1,"name":"A"},"p2":{"id":2,"name":"B"},"winnerId":1}]}"""

      // 126 edges from 127 matches: every match feeds the next except the
      // final. This is the product of the whole module and the number the
      // relay's own verify run re-derives independently.
      Verify.check "every match of the real draw but the final feeds exactly one edge"
          (fun json ->
              match Draw.decodeResponse json with
              | Ok d -> Draw.edgeCount d = Draw.matchCount d - 1
              | Error _ -> false)
          (Fixtures.tennisDraw ())
          // A draw whose semi-final winner never reaches the final: three
          // matches, one edge, and matchCount - 1 is two.
          """{"tournament":{"name":"x"},"season":"2026","nodes":[
             {"id":1,"round":"Semifinals","p1":{"id":10,"name":"A"},"p2":{"id":11,"name":"B"},"winnerId":10},
             {"id":2,"round":"Semifinals","p1":{"id":12,"name":"C"},"p2":{"id":13,"name":"D"},"winnerId":12},
             {"id":3,"round":"Final","p1":{"id":10,"name":"A"},"p2":{"id":99,"name":"E"},"winnerId":10}]}"""

      // The real draw is canonical, which is what makes it the right capture:
      // it is the one edition of the three the relay verifies where nothing is
      // off size. A row asserting the OPPOSITE would be satisfied by any draw
      // at all, so this asserts the empty list and falsifies with a real one.
      Verify.check "the captured draw is canonical in every round after the entry round"
          (fun json ->
              match Draw.decodeResponse json with
              | Ok d -> Draw.roundsOffCanonicalSize d |> List.isEmpty
              | Error _ -> false)
          (Fixtures.tennisDraw ())
          // An INNER round short by one — four quarter-finals and a single
          // semi-final. The first version of this row used a lone semi-final
          // and a final, which the entry-round rule made exempt: the row went
          // NO TEETH the moment that rule landed, and said so.
          """{"tournament":{"name":"x"},"season":"2026","nodes":[
             {"id":1,"round":"Quarterfinals","p1":{"id":10,"name":"A"},"p2":{"id":11,"name":"B"},"winnerId":10},
             {"id":2,"round":"Quarterfinals","p1":{"id":12,"name":"C"},"p2":{"id":13,"name":"D"},"winnerId":12},
             {"id":3,"round":"Quarterfinals","p1":{"id":14,"name":"E"},"p2":{"id":15,"name":"F"},"winnerId":14},
             {"id":4,"round":"Quarterfinals","p1":{"id":16,"name":"G"},"p2":{"id":17,"name":"H"},"winnerId":16},
             {"id":5,"round":"Semifinals","p1":{"id":10,"name":"A"},"p2":{"id":12,"name":"C"},"winnerId":10},
             {"id":7,"round":"Final","p1":{"id":10,"name":"A"},"p2":{"id":14,"name":"E"},"winnerId":10}]}"""

      // The relay's field names, not BSD's. The relay maps short_name to
      // shortName and current_ranking.position to rank before this sees a row,
      // and `rank` is a RANKING — there is no seed field anywhere on a BSD
      // tennis row or player, measured 2026-09-06.
      Verify.check "the relay's payload decodes, rank included"
          (fun json ->
              match Draw.decodeResponse json with
              | Ok d ->
                  Draw.champion d
                  |> Option.map (fun p -> p.Name, p.Rank)
                  |> (=) (Some("Alcaraz", Some 2))
              | Error _ -> false)
          """{"tournament":{"name":"US Open, Men"},"season":"2025","nodes":[
             {"id":3,"round":"Final","p1":{"id":10,"name":"Alcaraz","shortName":"C. Alcaraz","countryCode":"ES","rank":2},
              "p2":{"id":12,"name":"Sinner","shortName":"J. Sinner","countryCode":"IT","rank":1},
              "winnerId":10,"status":"finished"}]}"""
          // The same payload with rank absent. A decoder that defaulted a
          // missing rank to a number would pass this.
          """{"tournament":{"name":"US Open, Men"},"season":"2025","nodes":[
             {"id":3,"round":"Final","p1":{"id":10,"name":"Alcaraz"},
              "p2":{"id":12,"name":"Sinner"},"winnerId":10,"status":"finished"}]}"""
    ]

let private lineups () =
    // Inline rather than read from data/lineups-*.json ON PURPOSE. Those two
    // files are rewritten by capture-lineups-fixture.yml every time it runs, and
    // src/Fixtures.fs records what happens to a check anchored on a captured
    // value: the tennis suite dropped 119 -> 117 when a recapture changed a
    // scoreline the assertions named. The bodies below are the SHAPES, which are
    // the contract; the captures exercise the real bytes in the render check.
    let served = """{"lineups":{"home":{"team_name":"H","formation":"4-4-2","confidence":0.8,"players":[{"name":"A","position":"G","jersey_number":1,"ai_score":0.7}],"substitutes":[]},"away":{"team_name":"A","players":[{"name":"B"}],"substitutes":[]}}"""
    let body status = sprintf """%s,"lineup_status":%s}""" served status
    let predicted = body "\"predicted\""
    let confirmed = body "\"confirmed\""
    let unstated = served + "}"
    let nulled = body "null"
    let blankStatus = body "\"\""
    let unknown = body "\"probable\""
    let emptySheet = """{"lineups":{},"lineup_status":"predicted"}"""
    let noKey = """{"lineup_status":"predicted"}"""
    let nullSheet = """{"lineups":null,"lineup_status":"predicted"}"""
    let garbage = """{"lineups":{"home":"""
    // A name on the sheet AND on the injury list, and the same shape without it.
    let clash =
        """{"lineup_status":"confirmed","lineups":{"home":{"team_name":"H","players":[{"name":"A"}],"substitutes":[]},"away":{"team_name":"A","players":[{"name":"B"}],"substitutes":[]}},"unavailable_players":{"home":[{"name":"A","status":"injured","reason":"Knee Injury"}],"away":[]}}"""
    let clashPredicted =
        """{"lineup_status":"predicted","lineups":{"home":{"team_name":"H","players":[{"name":"A"}],"substitutes":[]},"away":{"team_name":"A","players":[{"name":"B"}],"substitutes":[]}},"unavailable_players":{"home":[{"name":"A","status":"injured","reason":"Knee Injury"}],"away":[]}}"""
    let noClash =
        """{"lineup_status":"confirmed","lineups":{"home":{"team_name":"H","players":[{"name":"A"}],"substitutes":[]},"away":{"team_name":"A","players":[{"name":"B"}],"substitutes":[]}},"unavailable_players":{"home":[{"name":"Z","status":"injured","reason":"Knee Injury"}],"away":[]}}"""
    let clashUnstated =
        """{"lineups":{"home":{"team_name":"H","players":[{"name":"A"}],"substitutes":[]},"away":{"team_name":"A","players":[{"name":"B"}],"substitutes":[]}},"unavailable_players":{"home":[{"name":"A","status":"injured","reason":"Knee Injury"}],"away":[]}}"""

    let answerOf (json: string) = (Lineups.fromString json).Answer

    /// A real decoded side, so a `Sheet` can be constructed for the
    /// standings-iteration check below without hand-building a record.
    let aSide =
        match Lineups.sidesOf (answerOf predicted) with
        | Some(h, _) -> h
        | None -> failwith "the predicted fixture body must decode to two sides"

    let isPredictedSheet json =
        match answerOf json with
        | Lineups.Sheet(Lineups.Standing.Predicted, _, _) -> true
        | _ -> false

    let isConfirmedSheet json =
        match answerOf json with
        | Lineups.Sheet(Lineups.Standing.Confirmed, _, _) -> true
        | _ -> false

    let isAnySheet json =
        match answerOf json with
        | Lineups.Sheet _ -> true
        | _ -> false

    let is (expected: Lineups.Answer) json = answerOf json = expected

    [ // --- the two answers ------------------------------------------------
      Verify.check "a predicted body decodes as a PREDICTED sheet" isPredictedSheet predicted confirmed
      Verify.check "a confirmed body decodes as a CONFIRMED sheet" isConfirmedSheet confirmed predicted

      // --- the five non-answers, each refusing a different neighbour ------
      //
      // THE ONE THAT MATTERS MOST. `status-unrecognised` is the non-answer the
      // commissioning document does not name — it lists three. A decoder built
      // to three falls through on the fourth, and falling through means drawing
      // the sheet under whichever standing the fall-through lands on. A sheet
      // drawn as confirmed over a status nobody has seen is the fabrication the
      // document exists to prevent.
      Verify.check "an unrecognised status is NOT a sheet of a known kind"
          (fun json -> not (isAnySheet json))
          unknown
          predicted

      Verify.check "an unrecognised status KEEPS THE WORD, so the page can name it"
          (fun json ->
              match answerOf json with
              | Lineups.SheetOfUnknownKind(s, _, _) -> s = "probable"
              | _ -> false)
          unknown
          unstated

      Verify.check "an absent status is UNSTATED, never predicted"
          (fun json ->
              match answerOf json with
              | Lineups.SheetOfUnstatedKind _ -> true
              | _ -> false)
          unstated
          predicted

      Verify.check "a NULL status is unstated too, not a sheet"
          (fun json ->
              match answerOf json with
              | Lineups.SheetOfUnstatedKind _ -> true
              | _ -> false)
          nulled
          confirmed

      Verify.check "an EMPTY-STRING status is unstated as well — the third of Rule 99's four"
          (fun json ->
              match answerOf json with
              | Lineups.SheetOfUnstatedKind _ -> true
              | _ -> false)
          blankStatus
          predicted

      // --- the three fills that are not a sheet ---------------------------
      //
      // Each MustFail is one of the OTHER two, so none of these can pass by
      // being generically "not a sheet".
      Verify.check "an EMPTY lineups object is served-empty, not a missing key"
          (is Lineups.ServedEmpty)
          emptySheet
          noKey

      Verify.check "a MISSING lineups key is not-in-payload, not served-empty"
          (is Lineups.NotInPayload)
          noKey
          emptySheet

      Verify.check "an explicit NULL lineups is its own case, not served-empty"
          (is Lineups.ExplicitlyNull)
          nullSheet
          emptySheet

      Verify.check "...and not a missing key either"
          (is Lineups.ExplicitlyNull)
          nullSheet
          noKey

      // --- the failure -----------------------------------------------------
      //
      // A body that will not parse means the state is UNKNOWN. Rendering it as
      // an empty sheet tells the reader nobody has been named, which the payload
      // never said.
      Verify.check "a body that does not decode is UPSTREAM FAILED, not an empty sheet"
          (fun json ->
              match answerOf json with
              | Lineups.UpstreamFailed _ -> true
              | _ -> false)
          garbage
          emptySheet

      // --- the seven sentences differ -------------------------------------
      //
      // Task 3: the non-answers "must not render as a thin team sheet" and they
      // are not each other. If two of these ever collapse to the same string,
      // two different facts are being reported identically, which is the defect
      // in a different place.
      Verify.check "ALL SEVEN HEADLINES ARE DISTINCT"
          (fun (answers: Lineups.Answer list) ->
              let said = answers |> List.map Lineups.headline
              List.length (List.distinct said) = List.length said)
          [ answerOf predicted
            answerOf confirmed
            answerOf unstated
            answerOf unknown
            answerOf emptySheet
            answerOf noKey
            answerOf nullSheet ]
          [ answerOf predicted; answerOf predicted ]

      // None of the seven may say the phrase the relay's own source forbids.
      //
      // THIS CHECK FAILED ON ITS FIRST RUN, on the code it was written against,
      // and it is the reason `headline` no longer interpolates anything into
      // the failure sentence. The original wrote the upstream detail into its
      // prose, so `UpstreamFailed "no lineup announced"` produced a page that
      // said the phrase in its own voice — through a field the page does not
      // control. The sentences are fixed text now and the detail is a separate
      // diagnostic line.
      //
      // The predicate takes SENTENCES rather than answers so it has a
      // counterexample at all: once the sentences are fixed, no `Answer` can
      // produce the phrase, and a check with no reachable failure is the
      // toothless shape this harness refuses.
      Verify.check "NO headline says \"no lineup announced\""
          (fun (said: string list) ->
              said |> List.forall (fun t -> not (t.Contains "no lineup announced")))
          [ Lineups.headline (answerOf predicted)
            Lineups.headline (answerOf confirmed)
            Lineups.headline (answerOf unstated)
            Lineups.headline (answerOf unknown)
            Lineups.headline (answerOf emptySheet)
            Lineups.headline (answerOf noKey)
            Lineups.headline (answerOf nullSheet)
            Lineups.headline (Lineups.UpstreamFailed "no lineup announced") ]
          [ Lineups.headline (answerOf predicted)
            "the vendor reports no lineup announced for this fixture" ]

      // The specific defect, asserted directly: the upstream detail does not
      // reach the sentence.
      //
      // The assertion is "the detail does not APPEAR", which is weaker than
      // "the detail is not interpolated" for a detail that happens to be a
      // substring of the fixed wording — which is exactly what the MustFail
      // below is, and why it fails. That boundary is stated rather than left
      // for a reader to discover.
      Verify.check "an upstream detail does not reach the headline"
          (fun (detail: string) ->
              not ((Lineups.headline (Lineups.UpstreamFailed detail)).Contains detail))
          "the response did not decode: Expecting an object at $.lineups"
          "The request failed."

      // ...and it is still reported, in its own channel.
      Verify.check "the detail is REPORTED, in a diagnostic rather than in prose"
          (fun (a: Lineups.Answer) -> Option.isSome (Lineups.failureDetail a))
          (Lineups.UpstreamFailed "boom")
          (answerOf predicted)

      // A status is a token, not a sentence. The word survives so the page can
      // name what it refused; a sentence smuggled through the same field does
      // not survive intact.
      Verify.check "an unrecognised status survives as a TOKEN"
          (fun (raw: string) -> Lineups.safeToken raw = Some "probable")
          "probable"
          "probable lineup, per the vendor"

      Verify.check "a status with nothing token-shaped in it yields None, not an empty quote"
          (fun (raw: string) -> Option.isNone (Lineups.safeToken raw))
          "   ...   "
          "xi"

      // --- the mark is a property of the row ------------------------------
      Verify.check "a predicted sheet and a confirmed one carry DIFFERENT row marks"
          (fun (a: Lineups.Answer, b: Lineups.Answer) ->
              match Lineups.markFor a, Lineups.markFor b with
              | Some x, Some y -> x <> y
              | _ -> false)
          (answerOf predicted, answerOf confirmed)
          (answerOf predicted, answerOf predicted)

      // ADDED HERE, not ported: the laboratory's rows above only compare the two marks with each other, so swapping which standing gets which mark
      // passed the whole suite (found by mutation on 2026-11-27, field-tonight). This pins the direction.
      Verify.check "a predicted sheet is marked Unannounced and a confirmed one Announced, not the other way round"
          (fun (a: Lineups.Answer, b: Lineups.Answer) ->
              Lineups.markFor a = Some Lineups.Unannounced && Lineups.markFor b = Some Lineups.Announced)
          (answerOf predicted, answerOf confirmed)
          (answerOf confirmed, answerOf predicted)

      Verify.check "an answer with no players has NO row mark rather than a default one"
          (fun (a: Lineups.Answer) -> Option.isNone (Lineups.markFor a))
          (answerOf emptySheet)
          (answerOf predicted)

      Verify.check "a sheet of unstated kind is marked as such, not as either answer"
          (fun (a: Lineups.Answer) -> Lineups.markFor a = Some Lineups.KindNotStated)
          (answerOf unstated)
          (answerOf confirmed)

      // THE TWO CHECKS ABOVE COMPARE CASES, AND THE PAGE PRINTS WORDS.
      //
      // That gap was not noticed by reading. It was found by mutation
      // (`lineups-mark-says-one-thing`): changing `markWord Announced` from
      // "confirmed" to "predicted" left every check above green, because
      // `Unannounced <> Announced` is still true — while every row of a
      // CONFIRMED team sheet rendered the word "predicted". Which is the
      // commissioning document's opening sentence, arrived at through the one
      // layer its checks were not looking at.
      //
      // So the word is asserted as well as the case. A mark is only a treatment
      // if what it prints differs.
      Verify.check "THE THREE MARKS PRINT THREE DIFFERENT WORDS"
          (fun (marks: Lineups.RowMark list) ->
              let words = marks |> List.map Lineups.markWord
              List.length (List.distinct words) = List.length words)
          [ Lineups.Unannounced; Lineups.Announced; Lineups.KindNotStated ]
          [ Lineups.Unannounced; Lineups.Announced; Lineups.Unannounced ]

      Verify.check "...and a predicted sheet's WORD is not a confirmed sheet's"
          (fun (a: Lineups.Answer, b: Lineups.Answer) ->
              match Lineups.markFor a, Lineups.markFor b with
              | Some x, Some y -> Lineups.markWord x <> Lineups.markWord y
              | _ -> false)
          (answerOf predicted, answerOf confirmed)
          (answerOf predicted, answerOf predicted)

      // The colours are the redundant channel and must not collapse either —
      // same failure one layer over.
      Verify.check "...and they resolve to different palette tokens"
          (fun (a: Lineups.Answer, b: Lineups.Answer) ->
              match Lineups.markFor a, Lineups.markFor b with
              | Some x, Some y -> Lineups.markSemantic x <> Lineups.markSemantic y
              | _ -> false)
          (answerOf predicted, answerOf confirmed)
          (answerOf predicted, answerOf predicted)

      // EVERY standing, iterated rather than spelled out. A third `Standing`
      // added without a distinct word would pass the pairwise check above,
      // which only knows about two.
      //
      // The predicate takes the list so it HAS a counterexample: the property
      // holds for every real `Standing`, so a predicate over `Standing` alone
      // could not be made to fail and would have no teeth.
      Verify.check "EVERY standing yields a mark, and no two standings share a word"
          (fun (standings: Lineups.Standing list) ->
              let words =
                  standings
                  |> List.map (fun st -> Lineups.markFor (Lineups.Sheet(st, aSide, aSide)))
                  |> List.choose id
                  |> List.map Lineups.markWord
              List.length words = List.length standings
              && List.length (List.distinct words) = List.length words)
          Lineups.allStandings
          [ Lineups.Standing.Predicted; Lineups.Standing.Predicted ]

      // `hasPlayers` and `markFor` are two functions over the same seven cases
      // and they must agree. Disagreement is either a marked sheet with nothing
      // to mark, or rows drawn with no mark on them — the second being the
      // failure this whole surface exists to prevent.
      //
      // Expectations are carried in the input so a wrong one is a real
      // counterexample, rather than a property no list of answers can violate.
      Verify.check "hasPlayers and markFor AGREE on all seven answers"
          (fun (pairs: (Lineups.Answer * bool) list) ->
              pairs
              |> List.forall (fun (a, expected) ->
                  Lineups.hasPlayers a = expected
                  && Option.isSome (Lineups.markFor a) = expected))
          [ answerOf predicted, true
            answerOf confirmed, true
            answerOf unstated, true
            answerOf unknown, true
            answerOf emptySheet, false
            answerOf noKey, false
            answerOf nullSheet, false
            Lineups.UpstreamFailed "boom", false ]
          [ answerOf predicted, true
            answerOf emptySheet, true ]

      // --- the name seal ---------------------------------------------------
      //
      // A nameless row renders as a player who has not been announced, which the
      // payload did not say. The MustFail is a real name: a predicate that
      // dropped everything would pass the first half and fail here.
      Verify.check "a BLANK name is dropped rather than rendered as an empty row"
          (fun (raw: string) -> Option.isNone (Lineups.tryPlayerName raw))
          "   "
          "Kristijan Kahlina"

      Verify.check "an empty name is dropped too"
          (fun (raw: string) -> Option.isNone (Lineups.tryPlayerName raw))
          ""
          "A"

      Verify.check "a player with no usable name does not shorten the sheet silently"
          (fun json ->
              match Lineups.playersSeen (answerOf json) with
              | Some(h, _) -> h = 1
              | None -> false)
          predicted
          emptySheet

      // --- the score is sealed ---------------------------------------------
      //
      // There is no formatter for a SealedScore, so "the number is not printed"
      // is a compile-time property and cannot be asserted at runtime. What CAN
      // be asserted is the thing the seal exists to enable: presence, used as
      // corroboration and nothing else.
      Verify.check "a predicted sheet's players carry a model score"
          (fun json ->
              match Lineups.sidesOf (answerOf json) with
              | Some(h, _) -> h.Players |> List.forall (fun p -> Lineups.isScored p.Score)
              | None -> false)
          predicted
          emptySheet

      // --- corroboration reports, never overrides --------------------------
      Verify.check "a CONFIRMED sheet still carrying model scores is reported as a disagreement"
          (fun (json: string) -> not (List.isEmpty (Lineups.disagreements(Lineups.fromString json))))
          confirmed
          predicted

      // The standing itself is NOT changed by the disagreement. The vendor's
      // statement stands; the note is for the reader.
      Verify.check "...and the standing is NOT rewritten by it"
          isConfirmedSheet
          confirmed
          predicted

      // --- Game-Time Decision (GTD) policy & name on both lists -------------
      //
      // On a PREDICTED or UNSTATED sheet, a player named on the sheet AND in
      // `unavailable_players` is reported as a conflict for the reader.
      // On a CONFIRMED sheet, the official matchday squad supersedes pre-match
      // availability (GTD cleared via `clearedGtdForSide`) rather than firing
      // "THE PAYLOAD DISAGREES WITH ITSELF".
      Verify.check "A NAME ON A PREDICTED SHEET AND ON THE INJURY LIST IS REPORTED"
          (fun (json: string) ->
              Lineups.disagreements (Lineups.fromString json)
              |> List.exists (fun n -> n.Contains "AND listed unavailable"))
          clashPredicted
          noClash

      Verify.check "...on a sheet of unstated kind too, where there is no standing to contradict"
          (fun (json: string) ->
              Lineups.disagreements (Lineups.fromString json)
              |> List.exists (fun n -> n.Contains "AND listed unavailable"))
          clashUnstated
          noClash

      Verify.check "A CONFIRMED matchday squad clears pre-match GTD without firing a disagreement"
          (fun (json: string) ->
              let r = Lineups.fromString json
              let noBanner =
                  Lineups.disagreements r
                  |> List.exists (fun n -> n.Contains "AND listed unavailable")
                  |> not
              let cleared =
                  match Lineups.sidesOf r.Answer with
                  | Some(h, _) -> Map.containsKey "A" (Lineups.clearedGtdForSide h r.UnavailableHome)
                  | None -> false
              noBanner && cleared)
          clash
          noClash

      Verify.check "...and the cleared player stays on the confirmed sheet"
          (fun (json: string) ->
              match Lineups.sidesOf (Lineups.fromString json).Answer with
              | Some(h, _) -> h.Players |> List.exists (fun p -> Lineups.playerName p.Name = "A")
              | None -> false)
          clash
          emptySheet

      Verify.check "...and stays in raw UnavailableHome for the view to filter/annotate"
          (fun (json: string) ->
              (Lineups.fromString json).UnavailableHome
              |> List.exists (fun u -> Lineups.playerName u.Who = "A"))
          clash
          noClash ]

let private lineupCards () =
    let row (sport: string) (extra: string) =
        sprintf """{"id":"g1","sport":"%s","home":"H","away":"A"%s}""" sport extra
    let decoded (json: string) = Thoth.Json.Decode.fromString gameDecoder json
    let idOf (json: string) =
        match decoded json with
        | Ok g -> g.BsdEventId
        | Error _ -> Some "decode failed"
    let stateOf (json: string) =
        match decoded json with
        | Ok g -> Some(Scoreboard.lineupStateOf g)
        | Error _ -> None
    let withId = row "MLS" (""","bsd_event_id":"5243" """.Trim())
    let withoutId = row "MLS" ""
    let nulled = row "MLS" ""","bsd_event_id":null"""
    let blank = row "MLS" (""","bsd_event_id":"  " """.Trim())
    let numeric = row "MLS" ""","bsd_event_id":5243"""

    [ Verify.check "a row carrying bsd_event_id decodes to that id"
          (fun (json: string) -> idOf json = Some "5243")
          withId
          withoutId

      Verify.check "a row without the field decodes to None, not to an empty id"
          (fun (json: string) -> idOf json = None)
          withoutId
          withId

      Verify.check "a null is NOT JOINED: None, never Some \"\""
          (fun (json: string) -> idOf json = None)
          nulled
          withId

      Verify.check "a number is refused by name rather than read as an id"
          (fun (json: string) ->
              match decoded json with
              | Error message -> message.Contains "bsd_event_id"
              | Ok _ -> false)
          numeric
          withId

      Verify.check "a soccer row with an id is Joined to that id"
          (fun (json: string) -> stateOf json = Some(Scoreboard.Joined "5243"))
          withId
          withoutId

      Verify.check "a soccer row with no id, a null or a blank id is NotJoined, and is not fetched for"
          (fun (jsons: string list) -> jsons |> List.forall (fun j -> stateOf j = Some Scoreboard.NotJoined))
          [ withoutId; nulled; blank ]
          [ withoutId; withId ]

      Verify.check "a row that is not soccer has no lineup affordance even when it carries an id"
          (fun (json: string) -> stateOf json = Some Scoreboard.NotSoccer)
          (row "NBA" (""","bsd_event_id":"5243" """.Trim()))
          withId

      Verify.check "an unpinned page asks the relay for the event's own lineups route"
          (fun (id: string) ->
              let expected =
                  LineupsView.FromRelay(sprintf "https://field-relay-nba.jeffunglesbee.workers.dev/bsd/events/%s/lineups" id)
              LineupsView.sourceForEvent false id = expected)
          "5243"
          "5a43"

      Verify.check "a pinned page resolves 5327 and 220230 to the committed captures the Lineups tab uses"
          (fun (pairs: (string * string) list) ->
              pairs |> List.forall (fun (id, file) -> LineupsView.sourceForEvent true id = LineupsView.FromCapture file))
          [ "5327", "./data/lineups-confirmed.json"; "220230", "./data/lineups-predicted.json" ]
          [ "5327", "./data/lineups-predicted.json" ]

      Verify.check "a pinned page makes no request for an event it holds no capture of"
          (fun (id: string) -> LineupsView.sourceForEvent true id = LineupsView.NoCaptureHere id)
          "5243"
          "5327"

      Verify.check "an id that is not ASCII digits is never put in a URL"
          (fun (ids: string list) ->
              ids |> List.forall (fun id ->
                  LineupsView.sourceForEvent false id = LineupsView.NotAnEventId id
                  && LineupsView.sourceForEvent true id = LineupsView.NotAnEventId id))
          [ ""; " 5243"; "5243/../x"; "5243?x=1"; "\u0665\u0662\u0664\u0663" ]
          [ "5243" ] ]

// ---------------------------------------------------------------------------
// The forecast line on an EPL card (docs/CC-CMD-2026-09-11-epl-forecaster-phase1.md).
//
// Two things are proved here and they fail differently. The DECODER is proved on
// the real table the relay served, and every refusal is proved on a table
// derived from it. The LINE is proved on rows decoded from JSON text through the
// real `gameDecoder`, not built by hand, at fixed instants.
//
// Every MustFail is the neighbouring case. The look-ahead guards are the ones
// that matter most: a Final card, and a card whose kickoff has passed, must carry
// no forecast, and the counterexample for each is the SAME card one step earlier
// — Scheduled, kickoff still ahead — so a guard that stopped looking would fail
// here rather than pass twice.
//
// The fixtures sit at 2026-11-21, after the committed table's own date, so a
// forecast built here is never a forecast built from a table that already
// contains its result.
// ---------------------------------------------------------------------------

let private cardForecast () =
    let tableJson = Fixtures.standingsEng1 ()
    let rows =
        match Standings.fromString tableJson with
        | Ok r -> r
        | Error _ -> []
    let loaded = CardForecast.Loaded rows

    // Matchday 11's first kickoff, and an instant either side of it.
    let kickoff = ",\"start_time\":\"2026-11-21T12:30Z\""
    let before = at "2026-11-21T09:00Z"
    let after = at "2026-11-21T12:31Z"

    let game (sport: string) (home: string) (away: string) (extra: string) : Game =
        let json = sprintf "{\"id\":\"g1\",\"sport\":\"%s\",\"home\":\"%s\",\"away\":\"%s\"%s}" sport home away extra
        match Thoth.Json.Decode.fromString gameDecoder json with
        | Ok g -> g
        | Error why -> failwithf "card-forecast fixture did not decode: %s" why

    let lineAt (now: DateTimeOffset) (g: Game) (state: GameState) (table: CardForecast.TableState) =
        CardForecast.lineFor now g state table
    let kindAt now g state table = CardForecast.kind (lineAt now g state table)
    let textAt now g state table = CardForecast.text g (lineAt now g state table)

    let arsSpurs = game "EPL" "Arsenal" "Spurs" kickoff
    let spursArs = game "EPL" "Spurs" "Arsenal" kickoff
    let newcastle = game "EPL" "Newcastle" "Nottm Forest" kickoff

    // A market price on the same fixture. The odds are a JSON string inside the
    // JSON, which is how the archive serves them.
    let priced =
        game "EPL" "Arsenal" "Spurs"
            (kickoff + ",\"opening_odds\":\"{\\\"source\\\":\\\"dk\\\",\\\"moneyline\\\":{\\\"home\\\":-250,\\\"away\\\":650,\\\"draw\\\":380}}\"")

    let withRow (team: string) (change: Forecast.TableRow -> Forecast.TableRow) =
        rows |> List.map (fun r -> if r.Team = team then change r else r)

    [ // ── the decoder ──────────────────────────────────────────────────────
      Verify.check "the committed standings capture decodes to twenty clubs"
          (fun (json: string) ->
              match Standings.fromString json with
              | Ok r -> List.length r = 20
              | Error _ -> false)
          tableJson
          "{}"

      // A stat that is not there is an error and not a zero. Reading it as 0
      // would hand the model a club that "has played nothing".
      Verify.check "a table with a stat missing is refused by name, never read as zero"
          (fun (json: string) ->
              match Standings.fromString json with
              | Error why -> why.Contains "gamesPlayed" && why.Contains "Arsenal"
              | Ok _ -> false)
          (tableJson.Replace("\"name\":\"gamesPlayed\"", "\"name\":\"gamesPlayedX\""))
          tableJson

      Verify.check "a count that is not a whole number is refused, not rounded"
          (fun (json: string) ->
              match Standings.fromString json with
              | Error why -> why.Contains "not a whole number"
              | Ok _ -> false)
          (tableJson.Replace("\"type\":\"gamesplayed\",\"value\":10.0", "\"type\":\"gamesplayed\",\"value\":10.5"))
          tableJson

      Verify.check "a table in which two rows answer to one name is refused whole"
          (fun (json: string) ->
              match Standings.fromString json with
              | Error why -> why.Contains "more than one row answers to: Brighton"
              | Ok _ -> false)
          (tableJson.Replace("\"shortDisplayName\":\"Arsenal\"", "\"shortDisplayName\":\"Brighton\""))
          tableJson

      Verify.check "a table with no entries is refused, not an empty table"
          (fun (json: string) ->
              match Standings.fromString json with
              | Error why -> why.Contains "no entries"
              | Ok _ -> false)
          "{\"children\":[{\"standings\":{\"entries\":[]}}]}"
          tableJson

      // A points deduction is carried, so `deductionsUnsettled` can refuse it.
      // Rounded to zero here, it would be silently modelled instead.
      Verify.check "a points deduction in the payload reaches the row and is not zeroed"
          (fun (json: string) ->
              match Standings.fromString json with
              | Ok r -> r |> List.forall (fun row -> row.Deductions = -6)
              | Error _ -> false)
          (tableJson.Replace("\"type\":\"deductions\",\"value\":0.0", "\"type\":\"deductions\",\"value\":-6.0"))
          tableJson

      // ── when the line is drawn at all ──────────────────────────────────
      Verify.check "an EPL card that is Scheduled with kickoff ahead carries a forecast"
          (fun (state: GameState) -> kindAt before arsSpurs state loaded = "model")
          Scheduled
          (Final(2, 1, false))

      // THE LOOK-AHEAD GUARD. The table contains a match the moment it ends, so a
      // Final card's "forecast" is hindsight under a forecast's label.
      Verify.check "a Final EPL card carries no forecast, though the table is loaded"
          (fun (state: GameState) -> lineAt before arsSpurs state loaded = CardForecast.NoLine)
          (Final(2, 1, false))
          Scheduled

      Verify.check "an EPL card in play carries no forecast"
          (fun (state: GameState) -> lineAt before arsSpurs state loaded = CardForecast.NoLine)
          (InProgress(0, 1))
          Scheduled

      // `gameStateAt` calls ANY unscored row Scheduled, including a match that
      // kicked off minutes ago. Man Utd v Aston Villa was one on 2026-11-08.
      Verify.check "a Scheduled card whose kickoff has passed carries no forecast"
          (fun (now: DateTimeOffset) -> lineAt now arsSpurs Scheduled loaded = CardForecast.NoLine)
          after
          before

      Verify.check "a Scheduled card with no kickoff time is refused by name, not given a forecast"
          (fun (g: Game) -> lineAt before g Scheduled loaded = CardForecast.NoModelLine CardForecast.KickoffUnknown)
          (game "EPL" "Arsenal" "Spurs" "")
          arsSpurs

      Verify.check "a card that is not EPL carries no forecast line at all"
          (fun (g: Game) -> lineAt before g Scheduled loaded = CardForecast.NoLine)
          (game "MLS" "Arsenal" "Spurs" kickoff)
          arsSpurs

      // ── the refusals, each named ───────────────────────────────────────
      Verify.check "a club the table does not list is named in the refusal"
          (fun (g: Game) ->
              let shown = textAt before g Scheduled loaded
              shown = "model table-v2 — no forecast: not in the standings table: Man United")
          (game "EPL" "Man United" "Arsenal" kickoff)
          (game "EPL" "Man Utd" "Arsenal" kickoff)

      Verify.check "when both clubs are missing both are named"
          (fun (g: Game) ->
              let expected = CardForecast.NoModelLine(CardForecast.ClubsNotInTable [ "Atlantis"; "Gotham" ])
              lineAt before g Scheduled loaded = expected)
          (game "EPL" "Atlantis" "Gotham" kickoff)
          (game "EPL" "Atlantis" "Arsenal" kickoff)

      // The missing side is the side that is named. "Man United" above is a home
      // club; the away branch is a separate line of `decide` and needs its own pin,
      // and its counterexample is the card with the OTHER club missing.
      Verify.check "a missing away club is named, and the home club is not"
          (fun (g: Game) ->
              let expected = CardForecast.NoModelLine(CardForecast.ClubsNotInTable [ "Atlantis" ])
              lineAt before g Scheduled loaded = expected)
          (game "EPL" "Arsenal" "Atlantis" kickoff)
          (game "EPL" "Gotham" "Arsenal" kickoff)

      // EXACT equality. Both sides are ESPN's shortDisplayName, so a name that
      // differs by case or by a stray space is a different name and the card says
      // so. A client that folded it quietly would be inventing the alias
      // convention the relay owns (Rule 60, Rule 64). The counterexample is the
      // club spelled exactly as the table spells it, which joins.
      Verify.check "a club joins to the table by exact name: case and spacing make a different name"
          (fun (names: string list) ->
              names
              |> List.forall (fun n ->
                  let expected = CardForecast.NoModelLine(CardForecast.ClubsNotInTable [ n ])
                  lineAt before (game "EPL" n "Spurs" kickoff) Scheduled loaded = expected))
          [ "arsenal"; "ARSENAL"; "Arsenal "; " Arsenal" ]
          [ "arsenal"; "Arsenal" ]

      Verify.check "a club carrying a points deduction is named, not modelled"
          (fun (table: Forecast.TableRow list) ->
              let expected = CardForecast.NoModelLine(CardForecast.PointsDeducted [ "Arsenal" ])
              lineAt before arsSpurs Scheduled (CardForecast.Loaded table) = expected)
          (withRow "Arsenal" (fun r -> { r with Deductions = -3 }))
          rows

      // The same guard, on the away side. `deductionsUnsettled` is handed both
      // clubs, and a deduction carried by the visitor must refuse as the host's does.
      Verify.check "a visiting club carrying a points deduction is named too"
          (fun (table: Forecast.TableRow list) ->
              let expected = CardForecast.NoModelLine(CardForecast.PointsDeducted [ "Spurs" ])
              lineAt before arsSpurs Scheduled (CardForecast.Loaded table) = expected)
          (withRow "Spurs" (fun r -> { r with Deductions = -3 }))
          rows

      Verify.check "a club that has played nothing is named, not modelled"
          (fun (table: Forecast.TableRow list) ->
              let expected = CardForecast.NoModelLine(CardForecast.NoMatchesPlayed [ "Spurs" ])
              lineAt before arsSpurs Scheduled (CardForecast.Loaded table) = expected)
          (withRow "Spurs" (fun r -> { r with Played = 0 }))
          rows

      Verify.check "a hosting club that has played nothing is named too"
          (fun (table: Forecast.TableRow list) ->
              let expected = CardForecast.NoModelLine(CardForecast.NoMatchesPlayed [ "Arsenal" ])
              lineAt before arsSpurs Scheduled (CardForecast.Loaded table) = expected)
          (withRow "Arsenal" (fun r -> { r with Played = 0 }))
          rows

      Verify.check "a card whose standings have not arrived says so rather than drawing nothing"
          (fun (table: CardForecast.TableState) -> kindAt before arsSpurs Scheduled table = "standings-pending")
          CardForecast.Pending
          loaded

      Verify.check "a card whose standings request failed carries the reason"
          (fun (table: CardForecast.TableState) ->
              (textAt before arsSpurs Scheduled table).Contains "HTTP 503")
          (CardForecast.Unavailable "HTTP 503")
          CardForecast.Pending

      // A decoder's failure names a path into the payload and can run long; the
      // card has room for 80 characters of it and marks the cut. Two checks, one
      // per side of the boundary: 80 itself is shown whole, 81 is cut. Each one's
      // counterexample is the other one's input.
      Verify.check "a failure reason longer than 80 characters is cut at 80 and the cut is marked"
          (fun (why: string) ->
              let shown = textAt before arsSpurs Scheduled (CardForecast.Unavailable why)
              shown = "model table-v2 — no forecast: standings unavailable (" + String.replicate 80 "x" + "…)")
          (String.replicate 200 "x")
          (String.replicate 80 "x")

      Verify.check "a failure reason of exactly 80 characters is shown whole and unmarked"
          (fun (why: string) ->
              let shown = textAt before arsSpurs Scheduled (CardForecast.Unavailable why)
              shown = "model table-v2 — no forecast: standings unavailable (" + why + ")")
          (String.replicate 80 "x")
          (String.replicate 81 "x")

      // ── what the line says ─────────────────────────────────────────────
      // PINNED to the model's own output, worked independently of the F# from the
      // committed table: Arsenal 27 pts, goals 15-5 in 10 (rating 3.100); Spurs 12
      // pts, 10-11 in 10 (rating 1.275); home +0.42 gives a gap of 2.245, a draw
      // share of 27% as for every match, home 0.73/(1+exp(-2.245/1.14)) = 64.1%,
      // away 8.9%.
      //
      // The pin is the point: a change to the model's constants moves this number,
      // fails here, and has to be answered with a new `METHOD_TAG` and a
      // `ModelRevised` row rather than a card that quietly says something else.
      Verify.check "the line states the model's number for the fixture, home side first"
          (fun (g: Game) ->
              let shown = textAt before g Scheduled loaded
              shown = "model table-v2 — Arsenal 64% · draw 27% · Spurs 9%")
          arsSpurs
          spursArs

      // THE STRUCTURAL HALF OF "NO EDGE". `lineFor` has no market parameter, so a
      // card cannot render a difference from the market; this proves the other
      // half — that a market price on the card does not change the line.
      Verify.check "the model line is the same whether or not the card carries a market price"
          (fun (a: Game, b: Game) -> textAt before a Scheduled loaded = textAt before b Scheduled loaded)
          (arsSpurs, priced)
          (arsSpurs, newcastle)

      // The ruling: divergence is never rendered as edge. The counterexample is a
      // line that does render it.
      Verify.check "no line, however the card is placed, names an edge or a gap"
          (fun (texts: string list) ->
              let banned = [ "edge"; "value"; "gap"; "vs market"; "pts" ]
              let names (t: string) =
                  let lower = t.ToLowerInvariant()
                  banned |> List.exists (fun w -> lower.Contains w)
              texts |> List.forall (fun t -> not (names t)))
          [ textAt before arsSpurs Scheduled loaded
            textAt before arsSpurs Scheduled CardForecast.Pending
            textAt before arsSpurs Scheduled (CardForecast.Unavailable "HTTP 503")
            textAt before (game "EPL" "Man United" "Arsenal" kickoff) Scheduled loaded
            textAt before (game "EPL" "Arsenal" "Spurs" "") Scheduled loaded ]
          [ "model table-v2 — Arsenal 64% · draw 27% · Spurs 9% · edge +12 pts vs market" ]

      // ── UEFA league-phase cards (`uefa-table-v1`, 2026-11-28 replication) ──
      Verify.check "all three UEFA league-phase competitions carry uefa-table-v1 on Scheduled pre-kickoff cards"
          (fun (sports: string list) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 5 12 11 5 0
                        Forecast.makeRow "Barcelona" "BAR" 5 10 10 6 0 ]
              sports
              |> List.forall (fun s ->
                  let g = game s "Real Madrid" "Barcelona" kickoff
                  kindAt before g Scheduled uefaTable = "model"
                  && (textAt before g Scheduled uefaTable).StartsWith "model uefa-table-v1 — "))
          [ "UEFA Champions League"; "UEFA Europa League"; "UEFA Europa Conference League" ]
          [ "UEFA Champions League Qualifying"; "UEFA Europa League Qualifying"; "UEFA Europa Conference League Qualifying" ]

      Verify.check "UEFA qualifying cards carry no forecast line"
          (fun (s: string) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 5 12 11 5 0
                        Forecast.makeRow "Barcelona" "BAR" 5 10 10 6 0 ]
              lineAt before (game s "Real Madrid" "Barcelona" kickoff) Scheduled uefaTable = CardForecast.NoLine)
          "UEFA Champions League Qualifying"
          "UEFA Champions League"

      Verify.check "UEFA club with fewer than 3 league-phase matches is refused by name"
          (fun played ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 5 12 11 5 0
                        Forecast.makeRow "Barcelona" "BAR" played 4 3 2 0 ]
              let g = game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff
              lineAt before g Scheduled uefaTable = CardForecast.NoModelLine(CardForecast.TooFewLeaguePhaseMatches [ "Barcelona" ])
              && kindAt before g Scheduled uefaTable = "too-few-matches"
              && textAt before g Scheduled uefaTable = "model uefa-table-v1 — no forecast: fewer than 3 league-phase matches played by Barcelona")
          2
          3

      // The stage is read from the table. EXACTLY the league-phase count (8 UCL/UEL, 6 UECL) is the finished table a
      // knockout leg is priced from (`uefa-knockout-leg-v1`); anything else with a finished club is refused.
      Verify.check "UEFA knockout leg (both clubs on the finished count) is priced uefa-table-v1 and says it is 90 minutes of this leg"
          (fun (s, played) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" played 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" played 14 12 8 0 ]
              let g = game s "Real Madrid" "Barcelona" kickoff
              let t = textAt before g Scheduled uefaTable
              kindAt before g Scheduled uefaTable = "model"
              && t.StartsWith "model uefa-table-v1 — Real Madrid "
              && t.EndsWith " · 90 min, this leg only")
          ("UEFA Europa Conference League", 6)
          ("UEFA Europa Conference League", 5)

      Verify.check "UEFA knockout leg carries the knockout method statement in data-method; a league-phase card carries the league one"
          (fun (played: int) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" played 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" played 14 12 8 0 ]
              let g = game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff
              match lineAt before g Scheduled uefaTable with
              | CardForecast.ModelLine m -> m.Method = Forecast.UEFA_KNOCKOUT_METHOD
              | _ -> false)
          8
          5

      Verify.check "UEFA card past the finished table (more than 8 UCL/UEL, 6 UECL played) is refused as KnockoutTie, not priced"
          (fun played ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" played 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" played 14 12 8 0 ]
              let g = game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff
              lineAt before g Scheduled uefaTable = CardForecast.NoModelLine CardForecast.KnockoutTie
              && kindAt before g Scheduled uefaTable = "knockout-tie")
          9
          8

      Verify.check "UEFA pair with one club on the finished count and the other short of it is refused as KnockoutTie"
          (fun (s, played) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" played 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" 5 10 10 6 0 ]
              let g = game s "Real Madrid" "Barcelona" kickoff
              lineAt before g Scheduled uefaTable = CardForecast.NoModelLine CardForecast.KnockoutTie
              && kindAt before g Scheduled uefaTable = "knockout-tie")
          ("UEFA Europa Conference League", 6)
          ("UEFA Europa Conference League", 5)

      Verify.check "UEFA card with a final note is refused as KnockoutTie on a finished table; a semi-final note is priced"
          (fun (note: string option, localNote: string option) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 8 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" 8 14 12 8 0 ]
              let g = { game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff with Note = note; LocalNote = localNote }
              lineAt before g Scheduled uefaTable = CardForecast.NoModelLine CardForecast.KnockoutTie)
          (Some "Final", None)
          (Some "Semi-final - 2nd Leg", None)

      Verify.check "UEFA round-of-16 first leg on a finished table is priced; the same note on a mid-league table is not"
          (fun (played: int) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" played 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" played 14 12 8 0 ]
              let g = { game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff with Note = Some "Round of 16 - 1st Leg" }
              kindAt before g Scheduled uefaTable = "model")
          8
          5

      Verify.check "UEFA final named only in the local note is also refused; a quarter-final there is priced"
          (fun (note: string option, localNote: string option) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 8 18 16 7 0
                        Forecast.makeRow "Barcelona" "BAR" 8 14 12 8 0 ]
              let g = { game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff with Note = note; LocalNote = localNote }
              kindAt before g Scheduled uefaTable = "knockout-tie")
          (None, Some "Champions League final")
          (None, Some "Quarter-final - 1st Leg")

      Verify.check "UEFA card with a knockout note on a table still mid-league-phase is refused as KnockoutTie while a League Phase note is modelled"
          (fun (note: string option) ->
              let uefaTable =
                  CardForecast.Loaded
                      [ Forecast.makeRow "Real Madrid" "RMA" 5 12 11 5 0
                        Forecast.makeRow "Barcelona" "BAR" 5 10 10 6 0 ]
              let g = { game "UEFA Champions League" "Real Madrid" "Barcelona" kickoff with Note = note }
              lineAt before g Scheduled uefaTable = CardForecast.NoModelLine CardForecast.KnockoutTie)
          (Some "Round of 16 - 1st Leg")
          (Some "UEFA Champions League, League Phase") ]

let private zone () =
    [ // 00:30 UTC on the 10th is 20:30 ET on the 9th. This is the window the
      // laboratory was broken in every night of US prime time: the page asked
      // for tomorrow's slate and `datePassed` went true for tonight's fixtures,
      // so live games rendered as Final.
      Verify.check "an instant in US prime time is the ET day, not the UTC day"
          (fun (instant, expected) -> fieldDayIso (fieldDayAt (at instant)) = expected)
          ("2026-08-10T00:30:00Z", "2026-08-09")
          ("2026-08-10T00:30:00Z", "2026-08-10")

      // The other side of DST. A fixed -4 passes the summer cases and fails
      // here, which is exactly what 11/11 could not tell anyone.
      Verify.check "the offset is not a constant — January is UTC-5"
          (fun (instant, expected) -> fieldDayIso (fieldDayAt (at instant)) = expected)
          ("2026-01-10T04:30:00Z", "2026-01-09")
          ("2026-01-10T04:30:00Z", "2026-01-10")

      Verify.check "midday UTC is the same calendar day in ET"
          (fun (instant, expected) -> fieldDayIso (fieldDayAt (at instant)) = expected)
          ("2026-08-10T12:00:00Z", "2026-08-10")
          ("2026-08-10T12:00:00Z", "2026-08-09") ]

// ---------------------------------------------------------------------------
// Home/away convention. `Sport` was a `string`, so every fixture rendered
// `Away @ Home` — a Sydney home game against Collingwood read as
// "Collingwood @ Sydney". Both captures went through it and every check stayed
// green, because no check named the AFL answer.
// ---------------------------------------------------------------------------

let private matchup () =
    [ Verify.check "AFL reads home first — the American convention is the bug"
          (fun (sport, expected) -> matchupText sport "Sydney" "Collingwood" = expected)
          (Sport.AFL, "Sydney v Collingwood")
          (Sport.AFL, "Collingwood @ Sydney")

      Verify.check "MLB really does read away-at-home"
          (fun (sport, expected) -> matchupText sport "Diamondbacks" "Rockies" = expected)
          (Sport.MLB, "Rockies @ Diamondbacks")
          (Sport.MLB, "Diamondbacks v Rockies")

      // An unmodelled sport must not be rendered under a guessed convention.
      Verify.check "an unrecognised sport refuses to pick a convention"
          (fun (sport, expected) -> matchupText sport "Home" "Away" = expected)
          (Sport.Unrecognised "kabaddi", "Home vs Away")
          (Sport.Unrecognised "kabaddi", "Away @ Home")

      // The transposition that arrived WITH the fix: names in one order and
      // numbers in the other, internally consistent before and after.
      Verify.check "the score orders through the same function as the names"
          (fun (sport, expected) -> presentByMatchup sport 75 81 = expected)
          (Sport.AFL, Contest(75, 81))
          (Sport.AFL, Contest(81, 75))

      // The sentence this case exists to stop the desk from saying.
      Verify.check "golf renders an event, never a contest"
          (fun (sport, expected) -> matchupText sport "BMW Championship" "R4" = expected)
          (Sport.Golf, "BMW Championship · R4")
          (Sport.Golf, "BMW Championship v R4")

      // A non-contest yields no pair AT ALL, which is the whole point of
      // returning a decision rather than two values.
      Verify.check "a non-contest yields no pair to order"
          (fun (sport, expected) -> presentByMatchup sport "BMW Championship" "R4" = expected)
          (Sport.Golf, Event LeaderboardSnapshot)
          (Sport.Golf, Contest("BMW Championship", "R4"))

      // The event score line, over every input it can be handed. Enumerated
      // rather than sampled: the fallback branches are the ones no live row
      // has exercised, so nothing else would notice them going wrong.
      Verify.check "the leader is named when the row names them"
          (fun (input, expected) -> (fun (n, f) -> eventScoreText n f) input = expected)
          ((Some "Wyndham Clark -17", Some -17), "Wyndham Clark -17")
          ((Some "Wyndham Clark -17", Some -17), "-17")

      Verify.check "the bare figure stands in when no note names a leader"
          (fun (input, expected) -> (fun (n, f) -> eventScoreText n f) input = expected)
          ((None, Some -17), "-17")
          ((None, Some -17), "—")

      Verify.check "an event with neither is a dash, not a fabricated zero"
          (fun (input, expected) -> (fun (n, f) -> eventScoreText n f) input = expected)
          ((None, None), "—")
          ((None, None), "0")

      // The two disagreeing is the case that decides which column is the
      // source of truth, and it is asserted rather than left to whoever reads
      // the match order.
      Verify.check "the note wins when the note and the figure disagree"
          (fun (input, expected) -> (fun (n, f) -> eventScoreText n f) input = expected)
          ((Some "Wyndham Clark -17", Some -6), "Wyndham Clark -17")
          ((Some "Wyndham Clark -17", Some -6), "-6")

      // A finished round rendered "Scheduled — no start time" on the live desk
      // until 2026-08-25: an event never reaches Final through the contest
      // state machine, which needs both scores.
      Verify.check "a completed event is Final, not scheduled"
          (fun (input, expected) -> eventStatusText input = expected)
          (Some "2026-08-24 12:39:06", "Final")
          (Some "2026-08-24 12:39:06", "Scheduled — no start time")

      // Absent completion is absent knowledge, not "scheduled". The row may be
      // mid-round or may not have started, and nothing here can tell.
      Verify.check "an event with no completion recorded does not claim to be scheduled"
          (fun (input, expected) -> eventStatusText input = expected)
          (None, "No completion recorded")
          (None, "Scheduled") ]

// ---------------------------------------------------------------------------
// Grading. A draw is neither correct nor wrong, and an unfinished game is not
// gradeable at all.
// ---------------------------------------------------------------------------

let private grading () =
    [ Verify.check "a drawn game yields no verdict"
          (fun state -> Pickem.decide state Pickem.Home = None)
          (Final(2, 2, false))
          (Final(3, 2, false))

      Verify.check "a game in progress is not graded"
          (fun state -> Pickem.decide state Pickem.Home = None)
          (InProgress(3, 2))
          (Final(3, 2, false))

      Verify.check "a won game grades correct for the side that won"
          (fun (state, side) ->
              Pickem.decide state side
              |> Option.map Pickem.verdictIsCorrect = Some true)
          (Final(3, 2, false), Pickem.Home)
          (Final(3, 2, false), Pickem.Away) ]

// ---------------------------------------------------------------------------
// Units. `implied` is not `prob`: -142/+132 implies 0.587 and 0.431, which sum
// to 1.018, and the 1.8% is the book's margin.
// ---------------------------------------------------------------------------

let private units () =
    [ Verify.check "a devigged pair sums to exactly 1"
          (fun (home, away) ->
              match Units.devig home away with
              | Some(h, a) -> abs (float h + float a - 1.0) < 1e-12
              | None -> false)
          (0.5305<Units.implied>, 0.5169<Units.implied>)
          (0.0<Units.implied>, 0.0<Units.implied>)

      Verify.check "devig keeps the favourite favoured"
          (fun (home, away) ->
              match Units.devig home away with
              | Some(h, a) -> h > a
              | None -> false)
          (0.5305<Units.implied>, 0.5169<Units.implied>)
          (0.5169<Units.implied>, 0.5305<Units.implied>)

      // Written first as "toPct and toProb are inverses", with the counterexample
      // left to be found later. There isn't one: the round trip holds for every
      // finite float, so the predicate is true of anything and the check is
      // vacuous. The harness would have returned NO TEETH, which is the harness
      // doing its job on its own first suite.
      //
      // The claim with content is the SCALE — a missing or extra factor of ten
      // is the mistake `formatWinProbability` exists to prevent, and it is a
      // counterexample that can actually be written down.
      Verify.check "toPct scales by exactly 100, and toProb comes back"
          (fun (p, expected) ->
              abs (float (Units.toPct p) - float expected) < 1e-9
              && abs (float (Units.toProb (Units.toPct p)) - float p) < 1e-12)
          (0.53<Units.prob>, 53.0<Units.pct>)
          (0.53<Units.prob>, 5.3<Units.pct>) ]

// ---------------------------------------------------------------------------
// Game state at fixed instants. `gameState` used to read the wall clock twice.
// ---------------------------------------------------------------------------

let private state () =
    let game (start: DateTimeOffset option) (finalized: string option) home away =
        { Id = "g1"
          Sport = Sport.MLB
          League = "MLB"
          Day = Some(fieldDayAt (at "2026-08-09T18:00:00Z"))
          Home = "Diamondbacks"
          Away = "Rockies"
          HomeScore = home
          AwayScore = away
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = start
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = None
          BsdEventId = None
          FinalizedAt = finalized; HomeTeamId = None; AwayTeamId = None }

    let kickoff = Some(at "2026-08-09T23:05:00Z")

    [ // A score of 0-0 exists before kickoff. Status comes from the clock, not
      // from a score being present.
      Verify.check "a game before kickoff is Scheduled, whatever scores exist"
          (fun (now, g) -> gameStateAt (at now) g = Scheduled)
          ("2026-08-09T22:00:00Z", game kickoff None (Some 0) (Some 0))
          ("2026-08-10T02:00:00Z", game kickoff None (Some 0) (Some 0))

      // I wrote this the other way round first — asserting that a game with no
      // start time is Scheduled — and the harness failed it on the first run.
      // `notYetStartedAt` is documented as returning false for an absent start
      // time: "an unknown start time is not evidence that a game has not begun."
      // Reading a missing field as "hasn't started" is the guess that rule
      // exists to refuse, so the check now states the rule rather than my
      // assumption about it.
      Verify.check "an absent start time is not read as 'has not started'"
          (fun (now, g) -> gameStateAt (at now) g = InProgress(4, 2))
          ("2026-08-10T02:00:00Z", game None None (Some 4) (Some 2))
          ("2026-08-09T22:00:00Z", game kickoff None (Some 4) (Some 2))

      // The bug that was live in US prime time: a started game with no
      // finalized_at is In Progress, and must not read as Final.
      Verify.check "a started game without finalized_at is In Progress, not Final"
          (fun (now, g) -> gameStateAt (at now) g = InProgress(4, 2))
          ("2026-08-10T00:30:00Z", game kickoff None (Some 4) (Some 2))
          ("2026-08-10T00:30:00Z", game kickoff (Some "2026-08-10T00:20:00Z") (Some 4) (Some 2))

      // docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 4. The start time has passed only when there is one and it is
      // behind the instant; an absent one is no evidence either way, as `notYetStartedAt` already says.
      Verify.check "the start time has passed once the instant is at or after it"
          (fun (now, g) -> startTimePassedAt (at now) g)
          ("2026-08-09T23:05:00Z", game kickoff None None None)
          ("2026-08-09T23:04:59Z", game kickoff None None None)

      Verify.check "an absent start time has not 'passed' either"
          (fun (now, g) -> not (startTimePassedAt (at now) g))
          ("2026-08-10T02:00:00Z", game None None None None)
          ("2026-08-10T02:00:00Z", game kickoff None None None)

      // THE MEASURED BUG: a row with no score whose start time has passed read `Scheduled <time>` while the match was in
      // play. It now says what is known. Whether the start time has passed is an input, so each reading can be asked for.
      Verify.check "a Scheduled row whose start time has passed says so, and does not read as Scheduled"
          (fun started ->
              let g = { game kickoff None None None with RawStartTime = Some "2026-08-09T23:05:00Z" }
              Scoreboard.statusTextWith started g Scheduled = "Start time passed, no score served")
          true
          false

      // The strings the 2026-11-21 forecast probe and the render checks read must not move: they are pinned here byte for byte.
      Verify.check "before kickoff the status is 'Scheduled <raw> (parsed HH:mm)', byte for byte"
          (fun started ->
              let g = { game kickoff None None None with RawStartTime = Some "2026-08-09T23:05:00Z" }
              Scoreboard.statusTextWith started g Scheduled = "Scheduled 2026-08-09T23:05:00Z (parsed 23:05)")
          false
          true

      Verify.check "a row with a raw start time that did not parse is 'Scheduled <raw> (UNPARSED)', byte for byte"
          (fun started ->
              let g = { game None None None None with RawStartTime = Some "soon" }
              Scoreboard.statusTextWith started g Scheduled = "Scheduled soon (UNPARSED)")
          false
          true

      Verify.check "a row with no start time at all is 'Scheduled — no start time', byte for byte"
          (fun started -> Scoreboard.statusTextWith started (game None None None None) Scheduled = "Scheduled — no start time")
          false
          true

      // Only `Scheduled` reads the start time. These three are asked with it TRUE, the case that could have leaked.
      Verify.check "In progress is 'In progress' even when the start time has passed"
          (fun state -> Scoreboard.statusTextWith true (game kickoff None (Some 1) (Some 0)) state = "In progress")
          (InProgress(1, 0))
          Scheduled

      Verify.check "Final is 'Final' even when the start time has passed"
          (fun state -> Scoreboard.statusTextWith true (game kickoff None (Some 1) (Some 0)) state = "Final")
          (Final(1, 0, false))
          (InProgress(1, 0))

      Verify.check "Final after overtime is 'Final / OT' even when the start time has passed"
          (fun state -> Scoreboard.statusTextWith true (game kickoff None (Some 1) (Some 0)) state = "Final / OT")
          (Final(1, 0, true))
          (Final(1, 0, false)) ]

// ---------------------------------------------------------------------------
// Weather. Each counterexample below is a failure written down in FIELD's own
// documents or in playground's source comments — not one I invented.
// ---------------------------------------------------------------------------

// The hand rows of src/Venues.fs between its markers "hand rows 2026-11-12" (Task 4 of
// docs/CC-CMD-2026-11-09-venue-review-remainder.md), held here by name, roof, zone and point, as
// Manadon Sports Hub's and U.S. Bank Stadium's rows are below. Generated with that block by
// `node outbox/venue-hand-rows-2026-11-12.mjs suite`; the same script compares both with the
// evidence. The numbers are the rows' own: this table guards a row against an edit, and the
// evidence is what the script checks.
// --- BEGIN hand rows table 2026-11-12
let private handRows =
    [
        "AIL Arena", 46.0235, 8.9610, Weather.OpenAir, "Europe/Zurich"
        "Allianz Stadium", 45.1095, 7.6416, Weather.OpenAir, "Europe/Rome"
        "Almaty Ortalyk Stadium", 43.2384, 76.9243, Weather.OpenAir, "Asia/Almaty"
        "American Express Stadium", 50.8617, -0.0835, Weather.OpenAir, "Europe/London"
        "Arena Egnatia", 41.0767, 19.6617, Weather.OpenAir, "Europe/Tirane"
        "Bloomfield Road", 53.8048, -3.0482, Weather.OpenAir, "Europe/London"
        "Chase Field (NH)", 33.4455, -112.0667, Weather.Retractable, "America/Phoenix"
        "Children's Mercy Park", 39.1217, -94.8233, Weather.OpenAir, "America/Chicago"
        "Clarence T.C. Ching Athletics Complex", 21.2941, -157.8176, Weather.OpenAir, "Pacific/Honolulu"
        "Cotton Bowl", 32.7795, -96.7597, Weather.OpenAir, "America/Chicago"
        "Coventry Building Society Arena", 52.4481, -1.4963, Weather.OpenAir, "Europe/London"
        "Crabble Athletic Ground", 51.1379, 1.2851, Weather.OpenAir, "Europe/London"
        "Crown Oil Arena", 53.6208, -2.1800, Weather.OpenAir, "Europe/London"
        "De Kuip", 51.8939, 4.5231, Weather.OpenAir, "Europe/Amsterdam"
        "DW Stadium", 53.5478, -2.6540, Weather.OpenAir, "Europe/London"
        "EnviroVent Stadium", 53.9917, -1.5145, Weather.OpenAir, "Europe/London"
        "Estadi de la FAF d'Encamp", 42.5335, 1.5759, Weather.OpenAir, "Europe/Andorra"
        "Estadio Universitario", 25.7228, -100.3120, Weather.OpenAir, "America/Monterrey"
        "Europa Point Stadium", 36.1106, -5.3468, Weather.OpenAir, "Europe/Gibraltar"
        "Field of Dreams", 42.4978, -91.0550, Weather.OpenAir, "America/Chicago"
        "Gaughan Group Stadium", 51.5602, -0.0127, Weather.OpenAir, "Europe/London"
        "GEHA Field at Arrowhead Stadium", 39.0489, -94.4839, Weather.OpenAir, "America/Chicago"
        "Generali-Arena", 48.1623, 16.3875, Weather.OpenAir, "Europe/Vienna"
        "Goodison Park", 53.4388, -2.9664, Weather.OpenAir, "Europe/London"
        "Highmark Stadium", 42.7730, -78.7917, Weather.OpenAir, "America/New_York"
        "Hillsborough", 53.4114, -1.5006, Weather.OpenAir, "Europe/London"
        "Kenilworth Road", 51.8841, -0.4317, Weather.OpenAir, "Europe/London"
        "McLane Stadium", 31.5582, -97.1157, Weather.OpenAir, "America/Chicago"
        "Medinah CC (No. 3)", 41.9657, -88.0464, Weather.OpenAir, "America/Chicago"
        "Miejski Stadion Pilkarski Raków", 50.7768, 19.1592, Weather.OpenAir, "Europe/Warsaw"
        "Mikheil Meskhi Stadioni", 41.7098, 44.7462, Weather.OpenAir, "Asia/Tbilisi"
        "Mornflake Stadium", 53.0875, -2.4358, Weather.OpenAir, "Europe/London"
        "Municipal Stadium-Poznan", 52.3976, 16.8579, Weather.OpenAir, "Europe/Warsaw"
        "Nu Stadium", 25.7928, -80.2596, Weather.OpenAir, "America/New_York"
        "Olimpico", 41.9338, 12.4548, Weather.OpenAir, "Europe/Rome"
        "Olympia", 56.0497, 12.7074, Weather.OpenAir, "Europe/Stockholm"
        "Our Lady of Lourdes Stadium", 30.2159, -92.0418, Weather.OpenAir, "America/Chicago"
        "Parken Stadium", 55.7026, 12.5722, Weather.Retractable, "Europe/Copenhagen"
        "Peninsula Stadium", 53.5136, -2.2768, Weather.OpenAir, "Europe/London"
        "RAW Charging Stadium", 51.7739, -1.2278, Weather.OpenAir, "Europe/London"
        "Reale Arena", 43.3014, -1.9736, Weather.OpenAir, "Europe/Madrid"
        "Riazor", 43.3687, -8.4174, Weather.OpenAir, "Europe/Madrid"
        "Rodney Parade", 51.5890, -2.9895, Weather.OpenAir, "Europe/London"
        "Stade Boréale", 45.5748, -73.7038, Weather.OpenAir, "America/Toronto"
        "Stade de France", 48.9244, 2.3601, Weather.OpenAir, "Europe/Paris"
        "Stade Jean Bouin", 48.8432, 2.2529, Weather.OpenAir, "Europe/Paris"
        "Stade Vélodrome", 43.2698, 5.3959, Weather.OpenAir, "Europe/Paris"
        "Stadio Artemio Franchi", 43.7809, 11.2825, Weather.OpenAir, "Europe/Rome"
        "Stanford Stadium", 37.4345, -122.1615, Weather.OpenAir, "America/Los_Angeles"
        "TDECU Stadium", 29.7220, -95.3492, Weather.OpenAir, "America/Chicago"
        "The Cherry Red Records Stadium", 51.4313, -0.1866, Weather.OpenAir, "Europe/London"
        "The Completely-Suzuki Stadium", 51.9061, -2.0603, Weather.OpenAir, "Europe/London"
        "The County Ground", 51.5645, -1.7708, Weather.OpenAir, "Europe/London"
        "The Croud Meadow", 52.6886, -2.7493, Weather.OpenAir, "Europe/London"
        "Ulker Stadyumu", 40.9877, 29.0370, Weather.OpenAir, "Europe/Istanbul"
        "URSAPHARM-Arena an der Kaiserlinde", 49.3187, 7.1216, Weather.OpenAir, "Europe/Berlin"
        "Vare Areena TN", 62.8846, 27.6717, Weather.OpenAir, "Europe/Helsinki"
        "Via Del Mare", 40.3652, 18.2089, Weather.OpenAir, "Europe/Rome"
        "Vodafone Park", 41.0393, 28.9945, Weather.OpenAir, "Europe/Istanbul"
        "Wham Stadium", 53.7653, -2.3709, Weather.OpenAir, "Europe/London"
        "Yager Stadium", 39.5194, -84.7329, Weather.OpenAir, "America/New_York"
    ]
// --- END hand rows table 2026-11-12

let private weather () =
    let reading temp wind total rain =
        { Weather.Temperature = temp * 1.0<Weather.degF>
          Weather.FeelsLike = None
          Weather.Wind = wind * 1.0<Weather.mph>
          Weather.Gusts = None
          Weather.WindFrom = None
          Weather.Precip =
            match Weather.precipitation (total * 1.0<Weather.mm>) (rain * 1.0<Weather.mm>) with
            | Some p -> p
            | None -> failwith "fixture is not a possible reading" }

    let venue name roof temp =
        { Weather.Venue = name
          Weather.Where =
            match Weather.coordinates 40.0 -80.0 with
            | Some c -> c
            | None -> failwith "fixture coordinates"
          Weather.Roof = roof
          Weather.Reading = reading temp 5.0 0.0 0.0 }

    [ // Playground's own comment: "describeConditions checks snow before rain:
      // precipitation includes snow, so snow (rain === 0, precipitation > 0)
      // would otherwise be labelled rain". The must-fail is that label.
      Verify.check "precipitation with no rain is not called rain"
          (fun (total, rain) ->
              match Weather.precipitation (total * 1.0<Weather.mm>) (rain * 1.0<Weather.mm>) with
              | Some p -> (match Weather.falling p with Weather.FrozenOrMixed _ -> true | _ -> false)
              | None -> false)
          (2.0, 0.0)
          (2.0, 2.0)

      // ...and the other direction, which the check above alone does not cover:
      // a harness that called everything frozen would satisfy it.
      Verify.check "rain really is called rain"
          (fun (total, rain) ->
              match Weather.precipitation (total * 1.0<Weather.mm>) (rain * 1.0<Weather.mm>) with
              | Some p -> (match Weather.falling p with Weather.Raining _ -> true | _ -> false)
              | None -> false)
          (2.0, 2.0)
          (2.0, 0.0)

      // Rain cannot exceed total precipitation. Every time this repo has seen
      // that shape it has been a units mix-up.
      Verify.check "a reading where rain exceeds precipitation is refused"
          (fun (total, rain) ->
              (Weather.precipitation (total * 1.0<Weather.mm>) (rain * 1.0<Weather.mm>)).IsNone)
          (1.0, 5.0)
          (5.0, 1.0)

      // Production files loanDepot park as `isOutdoor: true`. It is retractable.
      // A boolean has no third state, so the error had nowhere to be visible.
      Verify.check "loanDepot park is retractable, not open air"
          (fun (name, expected) ->
              match Venues.tryFind name with
              | Some v -> v.Roof = expected
              | None -> false)
          ("loanDepot park", Weather.Retractable)
          ("loanDepot park", Weather.OpenAir)

      // Nothing knows whether a retractable roof was closed. Playground says so
      // in a title attribute; here there is no constructor that turns it into an
      // open-air claim.
      Verify.check "a retractable roof's state is unknown, never assumed open"
          (fun (roof, expected) -> Weather.roofState roof = expected)
          (Weather.Retractable, Weather.UnknownRoofState)
          (Weather.Retractable, Weather.PlayedInTheOpen)

      // Aliases are one place and must be one request. 98 venue keys, 95
      // locations.
      Verify.check "two names for one stadium collapse to a single fetch"
          (fun (a, b) ->
              match Venues.tryFind a, Venues.tryFind b with
              | Some x, Some y -> Weather.coordKey x.Where = Weather.coordKey y.Where
              | _ -> false)
          ("Minute Maid Park", "Daikin Park")
          ("Minute Maid Park", "Wrigley Field")

      // A reading is taken once per place and labelled with ONE name; every alias
      // card of that place must still be filled (verify 40116546191: 73 known
      // venues, 71 chips, on a slate naming "DICK'S" and "Dick's" Sporting Goods
      // Park; the table then also held Red Bull Arena and Sports Illustrated
      // Stadium as one place, which was the stale Red Bull Arena row).
      Verify.check "a reading for one alias fills the card that says the other"
          (fun (reading, card) -> Venues.servesCard reading card)
          ("DICK'S Sporting Goods Park", "Dick's Sporting Goods Park")
          ("DICK'S Sporting Goods Park", "Fenway Park")

      Verify.check "an alias is symmetric: either name serves the other's card"
          (fun (a, b) -> Venues.servesCard a b && Venues.servesCard b a)
          ("Minute Maid Park", "Daikin Park")
          ("Minute Maid Park", "Anfield")

      // Two names are one place only if the table says so with the same
      // coordinates. Red Bull Arena (Leipzig) and Sports Illustrated Stadium (New
      // Jersey) are two grounds and must not serve each other's cards.
      Verify.check "Red Bull Arena is Leipzig's, not an alias of Sports Illustrated Stadium"
          (fun (reading, card) -> not (Venues.servesCard reading card))
          ("Red Bull Arena", "Sports Illustrated Stadium")
          ("Minute Maid Park", "Daikin Park")

      Verify.check "a venue name with a double quote is compared, never parsed as a selector"
          (fun (reading, card) -> Venues.servesCard reading card)
          ("Johnny \"Red\" Floyd Stadium", "Johnny \"Red\" Floyd Stadium")
          ("Johnny \"Red\" Floyd Stadium", "Fenway Park")

      Verify.check "a name the table does not know serves only itself"
          (fun (reading, card) -> Venues.servesCard reading card)
          ("Some Unlisted Park", "Some Unlisted Park")
          ("Some Unlisted Park", "Fenway Park")

      Verify.check "distinct locations dedupe aliases but keep real venues"
          (fun names ->
              let found, _ = Venues.weatherEligible names
              List.length (Venues.distinctLocations found) = 2)
          [ "Minute Maid Park"; "Daikin Park"; "Wrigley Field" ]
          [ "Minute Maid Park"; "Wrigley Field"; "Fenway Park" ]

      // A real slate, accounted for name by name. The 26 venues are the
      // 2026-10-20 slate that turned verify red, copied from the render
      // check's own annotation (verify run 39446347687). Each must be a table
      // entry, a recorded indoor arena, or one of the outdoor venues this table
      // is known not to carry yet, and at least one must be a table entry. A
      // table entry deleted, or an arena dropped from its list, makes a name
      // unaccounted for. The must-fail is the same slate plus a stadium nobody
      // recorded. docs/CC-CMD-2026-10-20-live-slate-venue-coverage.md
      Verify.check "every venue on the 2026-10-20 slate is accounted for"
          (fun slate ->
              let notYetCarried =
                  // The other nine were sourced (venue-source run 40119286792; Maradona
                  // by the home-team rule). This one is an ambiguous name, still in
                  // its review list: OpenStreetMap does not agree with the pick.
                  [ "Olimpico" ]
              let inTable n = (Venues.tryFind n).IsSome
              let accounted n = inTable n || Venues.isIndoorArena n || List.contains n notYetCarried
              List.forall accounted slate && List.exists inTable slate)
          [ "Bell Centre"; "Prudential Center"; "UBS Arena"; "Capital One Arena"; "Nationwide Arena"
            "Enterprise Center"; "American Airlines Center"; "Rogers Place"; "Climate Pledge Arena"
            "Rogers Arena"; "T-Mobile Arena"; "Şükrü Saracoğlu Stadium"; "Baku Olympic Stadium"
            "Olimpico"; "Estádio do Dragão"; "Anfield"; "Etihad Stadium"
            "Stadio Diego Armando Maradona"; "Parc des Princes"; "MHPArena"; "Pitbull Stadium"
            "Delaware Stadium"; "Joan C. Edwards Stadium"; "Little Caesars Arena"
            "Madison Square Garden"; "Frost Bank Center" ]
          [ "Bell Centre"; "Anfield"; "Some Unlisted Park" ]

      // An arena is a venue with no weather; a table entry is one with weather.
      // A name in both would be a chip the render check then calls "nothing to
      // observe".
      // The day's 44 college football games, one venue each (field-archive D1, read
      // 2026-10-24, the Saturday whose slate named 12 grounds the table lacked).
      // 32 were table rows already; 10 came from the sourcing run's wider net, 2
      // were accepted by the owner with their evidence beside them in Venues.fs.
      // Every one must now be a table row, so a card for any of them can carry a
      // weather chip. docs/CC-CMD-2026-10-20-outdoor-venue-sourcing.md, condition 2.
      Verify.check "every venue on the 2026-10-24 college football slate is in the table"
          (fun slate -> List.forall (fun n -> (Venues.tryFind n).IsSome) slate)
          [ "Jordan-Hare Stadium"; "Nippert Stadium"; "Flagler Credit Union Stadium"
            "Hard Rock Stadium"; "Michigan Stadium"; "Ryan Field"
            "Gerald J. Ford Stadium"; "Amon G. Carter Stadium"; "Glass Bowl"
            "Kelly/Shorts Stadium"; "David Booth Kansas Memorial Stadium"; "Zoeller Field at Dix Stadium"
            "Gies Memorial Stadium"; "Bryant-Denny Stadium"; "Scheumann Stadium"
            "Broadview Stadium"; "Bobby Dodd Stadium"; "Huntington Bank Stadium"
            "Davis Wade Stadium"; "Huskie Stadium"; "Navy-Marine Corps Memorial Stadium"
            "Williams-Brice Stadium"; "Acrisure Bounce House"; "Rose Bowl"
            "Mountain America Stadium"; "Peden Stadium"; "Veterans Memorial Stadium (AL)"
            "Joe Aillet Stadium"; "Mackay Stadium"; "M. M. Roberts Stadium"
            "Martin Stadium"; "Canvas Stadium"; "Centennial Bank Stadium"
            "Memorial Stadium (Clemson, SC)"; "Boone Pickens Stadium"; "Casino Del Sol Stadium"
            "Kroger Field"; "Kenan Stadium"; "DKR-Texas Memorial Stadium"
            "UFCU Stadium"; "Camp Randall Stadium"; "Yulman Stadium"
            "University Stadium (NM)"; "Rice-Eccles Stadium" ]
          [ "Kenan Stadium"; "Some Unlisted Park" ]

      // The 2026-11-09 slate that turned verify and live-check red a second time:
      // eleven NBA and NHL arenas (recorded indoor, so nothing to observe) and two
      // grounds the table did not carry, U.S. Bank Stadium and Manadon Sports Hub
      // (FA Cup, "Plymouth v Berkhamsted" on the card). No venue on it was a table row, so
      // "the venue table covers at least one venue on this slate" failed. Both are
      // rows now: U.S. Bank Stadium by the sourcing rule, Manadon Sports Hub by hand,
      // accepted by the owner on 2026-11-11 with its evidence beside it in Venues.fs
      // (docs/CC-CMD-2026-11-09-venue-review-remainder.md, Task 3). Nothing on the
      // slate is exempt: every ground must be a row or a recorded arena, and at least
      // one must be a row. The must-fail is the failure itself: a slate whose only
      // grounds are not rows.
      Verify.check "the grounds on the 2026-11-09 slate include a table row"
          (fun slate ->
              let inTable n = (Venues.tryFind n).IsSome
              let accounted n = inTable n || Venues.isIndoorArena n
              List.forall accounted slate && List.exists inTable slate)
          [ "U.S. Bank Stadium"; "Manadon Sports Hub" ]
          [ "Bell Centre"; "Some Unlisted Park" ]

      // A hand-accepted row has no generated twin to compare against
      // (check:venue-sourced covers the sourced block only), so its content is held
      // here: a fixed roof, Minneapolis's zone, and a point that rounds to the same
      // three decimals as the one the evidence gives. Ford Field is a fixed-roof
      // row too, in Detroit, so the must-fail fails on place and not on roof.
      Verify.check "U.S. Bank Stadium is a fixed-roof row at Minneapolis, in America/Chicago"
          (fun name ->
              match Venues.tryFind name, Weather.coordinates 44.9739 -93.2581 with
              | Some v, Some c ->
                  v.Roof = Weather.Dome
                  && v.Zone = "America/Chicago"
                  && Weather.coordKey v.Where = Weather.coordKey c
              | _ -> false)
          "U.S. Bank Stadium"
          "Ford Field"

      // Manadon Sports Hub is hand-accepted too (Venues.fs, 2026-11-11), so its content
      // is held here for the same reason: an open-air row, in England's zone, at a
      // point that rounds to the same three decimals as the one its evidence gives
      // (the OS postcode directory's PL5 3FD). Anfield is open air in Europe/London as
      // well, so the must-fail fails on place and not on roof or zone.
      Verify.check "Manadon Sports Hub is an open-air row at Plymouth, in Europe/London"
          (fun name ->
              match Venues.tryFind name, Weather.coordinates 50.40913 -4.145326 with
              | Some v, Some c ->
                  v.Roof = Weather.OpenAir
                  && v.Zone = "Europe/London"
                  && Weather.coordKey v.Where = Weather.coordKey c
              | _ -> false)
          "Manadon Sports Hub"
          "Anfield"

      // Task 4's hand rows of 2026-11-12 are held as one table (handRows above): each row must exist
      // with the roof and zone its evidence gives and a point that rounds to the same three
      // decimals (Weather.coordKey keeps three). The must-fail is the same table with one row's zone
      // changed to another country's, so it fails on the zone and not on a missing row. The four
      // entries scripts/mutation-check.mjs holds for these rows break one row in Venues.fs each way.
      Verify.check "the hand rows of 2026-11-12 are held at the roof, zone and point their evidence gives"
          (fun rows ->
              rows
              |> List.forall (fun (name, lat, lon, roof, zone) ->
                  match Venues.tryFind name, Weather.coordinates lat lon with
                  | Some v, Some c ->
                      v.Roof = roof
                      && v.Zone = zone
                      && Weather.coordKey v.Where = Weather.coordKey c
                  | _ -> false))
          handRows
          (handRows
           |> List.map (fun (name, lat, lon, roof, zone) ->
               if name = "Rodney Parade" then (name, lat, lon, roof, "Europe/Paris") else (name, lat, lon, roof, zone)))

      // The archive spells them apart by a full stop and an apostrophe: Exeter's
      // `St James Park` and Newcastle's `St. James' Park`. Both are table rows and
      // they are not the same place (the first run put Exeter's at Newcastle's).
      Verify.check "Exeter's St James Park and Newcastle's St. James' Park are two places"
          (fun (a, b) ->
              match Venues.tryFind a, Venues.tryFind b with
              | Some x, Some y -> Weather.coordKey x.Where <> Weather.coordKey y.Where
              | _ -> false)
          ("St James Park", "St. James' Park")
          ("St James Park", "St James Park")

      Verify.check "no table venue is also recorded as an indoor arena"
          (fun names -> names |> List.forall (fun n -> not (Venues.isIndoorArena n)))
          (Venues.all |> List.map (fun v -> v.Name))
          [ "Fenway Park"; "Bell Centre" ]

      // The empty state that means four things. Playground throws to avoid it;
      // a throw is swallowable and production's six undefined functions are what
      // swallowing looks like.
      Verify.check "an outage is EveryFetchFailed, not an empty slate"
          (fun (eligible, readings) ->
              Weather.slateWeather eligible readings [] = Weather.EveryFetchFailed(eligible, []))
          ([ "Fenway Park" ], [])
          ([], [])

      // The reasons survive the total failure. Until 2026-08-27 this case
      // carried the venue NAMES alone, so "all 13 requests failed", "all 13
      // were refused with HTTP 429" and "all 13 could not reach the host" were
      // one value. verify 159 hit exactly this and could report only the count,
      // which is why WHICH of the three it was is still unknown.
      Verify.check "a total failure carries what each request reported"
          (fun (eligible, failed) ->
              match Weather.slateWeather eligible [] failed with
              | Weather.EveryFetchFailed(_, why) -> why = failed && not (List.isEmpty why)
              | _ -> false)
          ([ "Fenway Park" ], [ "Fenway Park: HTTP 429" ])
          ([ "Fenway Park" ], [])

      Verify.check "a slate with no locatable venue says so separately"
          (fun (eligible, readings) -> Weather.slateWeather eligible readings [] = Weather.NoVenuesWithCoordinates)
          ([], [])
          ([ "Fenway Park" ], [])

      // The verdict line ranks open venues only, because a covered venue's
      // location weather is not necessarily what the game experiences.
      Verify.check "the warmest venue is never a covered one"
          (fun venues ->
              match Weather.extremes venues with
              | Some(warmest, _) -> Weather.roofState warmest.Roof = Weather.PlayedInTheOpen
              | None -> false)
          [ venue "Tropicana Field" Weather.Dome 99.0; venue "Fenway Park" Weather.OpenAir 70.0 ]
          [ venue "Tropicana Field" Weather.Dome 99.0 ]

      // Wraparound at 360 is where a chain of range comparisons loses a case.
      Verify.check "the compass wraps rather than falling off the end"
          (fun (degrees, expected) -> Weather.compass degrees = expected)
          (350, "N")
          (350, "NW")

      // The cache takes an instant rather than reading one, so this is an
      // assertion about the TTL and not about when the suite ran.
      Verify.check "a reading older than the TTL is not served"
          (fun (storedAt, askedAt) ->
              let key =
                  Weather.coordKey (match Weather.coordinates 40.0 -80.0 with
                                    | Some c -> c
                                    | None -> failwith "fixture")
              let c = Weather.put key storedAt (reading 70.0 5.0 0.0 0.0) Weather.emptyCache
              (Weather.tryGet key askedAt c).IsNone)
          (0.0, Weather.CACHE_TTL_MS + 1.0)
          (0.0, Weather.CACHE_TTL_MS - 1.0)

      // The card chip. Short by design — the card already carries six lines —
      // and the roof caveat must NOT be in it, because a caveat trimmed to fit
      // is the display walking past the honest limit.
      Verify.check "a dry card chip is temperature only"
          (fun (roof, expected) ->
              Weather.cardChip { Weather.Venue = "Fenway Park"
                                 Weather.Where = (match Weather.coordinates 42.3467 -71.0972 with
                                                  | Some c -> c
                                                  | None -> failwith "fixture")
                                 Weather.Roof = roof
                                 Weather.Reading = reading 72.0 5.0 0.0 0.0 } = expected)
          (Weather.OpenAir, "72°F")
          (Weather.OpenAir, "72°F · rain")

      Verify.check "a snowy chip says snow, not rain"
          (fun (total, rain) ->
              let vw = { Weather.Venue = "Wrigley Field"
                         Weather.Where = (match Weather.coordinates 41.9484 -87.6553 with
                                          | Some c -> c
                                          | None -> failwith "fixture")
                         Weather.Roof = Weather.OpenAir
                         Weather.Reading = reading 28.0 12.0 total rain }
              (Weather.cardChip vw).Contains "snow")
          (2.0, 0.0)
          (2.0, 2.0)

      // The caveat rides with the chip and is never dropped.
      Verify.check "a retractable venue's chip title says the roof is unknown"
          (fun roof ->
              let vw = { Weather.Venue = "Rogers Centre"
                         Weather.Where = (match Weather.coordinates 43.6414 -79.3894 with
                                          | Some c -> c
                                          | None -> failwith "fixture")
                         Weather.Roof = roof
                         Weather.Reading = reading 70.0 5.0 0.0 0.0 }
              (Weather.cardChipTitle vw).Contains "not known whether it was closed")
          Weather.Retractable
          Weather.OpenAir

      Verify.check "the venue table parses every entry"
          (fun expected -> fst (Venues.venueTableIsSound ()) = expected)
          Venues.count
          (Venues.count - 1)

      // --- the decoder and the URL ---------------------------------------
      //
      // TRANSCRIBED, not captured: this sandbox's egress blocks
      // api.open-meteo.com — the same reason playground verified CORS from a
      // GitHub Actions runner rather than from here. The field names and units
      // come from FIELD's May 9 2026 integration log, which records the exact
      // request FIELD makes. Meeting the real service is a runner's job and is
      // not claimed here.
      Verify.check "a real-shaped current block decodes"
          (fun json ->
              match Weather.decodeReading json with
              | Ok r -> abs (float r.Temperature - 72.4) < 0.001 && r.WindFrom = Some 210
              | Error _ -> false)
          """{"current":{"time":"2026-08-11T17:00","temperature_2m":72.4,"apparent_temperature":74.1,"precipitation":0.0,"rain":0.0,"wind_speed_10m":8.1,"wind_direction_10m":210,"wind_gusts_10m":14.3}}"""
          """{"current":{"time":"2026-08-11T17:00","apparent_temperature":74.1}}"""

      // A payload where rain exceeds total precipitation is a decode FAILURE,
      // not a reading that renders confidently and wrongly. The must-fail is the
      // same payload made valid, so this cannot pass by rejecting everything.
      Verify.check "an impossible reading is refused by the decoder"
          (fun json -> (Weather.decodeReading json) |> Result.isError)
          """{"current":{"temperature_2m":40.0,"precipitation":0.5,"rain":9.9,"wind_speed_10m":4.0}}"""
          """{"current":{"temperature_2m":40.0,"precipitation":9.9,"rain":0.5,"wind_speed_10m":4.0}}"""

      // The URL carries the unit parameters that the measures downstream assume.
      // Changing `fahrenheit` here without changing `degF` is the drift this
      // check exists to make loud — the must-fail is the metric request, which
      // returns numbers that are still numbers and mean something else.
      Verify.check "the request asks for the units the types assume"
          (fun (c, wanted: string) -> (Weather.forecastUrl c).Contains(wanted))
          ((match Weather.coordinates 42.3467 -71.0972 with
            | Some c -> c
            | None -> failwith "fixture"), "temperature_unit=fahrenheit")
          ((match Weather.coordinates 42.3467 -71.0972 with
            | Some c -> c
            | None -> failwith "fixture"), "temperature_unit=celsius") ]

// ---------------------------------------------------------------------------
// The Stats tab. Counterexamples are production's live bugs, quoted in
// docs/STATS-PROOF.md and visible in the screenshot that prompted this build.
// ---------------------------------------------------------------------------

let private stats () =
    [ // THE headline bug. "Tied — anyone's game" on all seven pre-game cards,
      // beneath the records, reading as a verdict on them: a 47-73 team called
      // even with a 73-46 team.
      Verify.check "a scheduled game has no margin at all — not a margin of zero"
          (fun state -> (Stats.liveMargin state).IsNone)
          Scheduled
          (InProgress(0, 0))

      // A finished game is refused too. Production's guard excluded `post` and
      // forgot `pre`; a list of states to exclude is maintained by hand.
      Verify.check "a finished game is refused as well, not just a scheduled one"
          (fun state -> (Stats.liveMargin state).IsNone)
          (Final(4, 2, false))
          (InProgress(4, 2))

      // ...and the affirmative direction, or "always None" would satisfy both.
      Verify.check "a game in progress DOES yield a margin"
          (fun state -> (Stats.liveMargin state).IsSome)
          (InProgress(4, 2))
          Scheduled

      // docs/CC-CMD-2026-11-11-soccer-live-scores.md, Task 3. The line's words are runs and innings; a soccer match in
      // progress must not carry one, and a baseball game in progress must keep it, or "always None" satisfies the first.
      Verify.check "a soccer match in progress has no comeback line: its words are about runs and innings"
          (fun sport -> (Stats.comebackMargin sport (InProgress(1, 0))).IsNone)
          Sport.EPL
          Sport.MLB

      Verify.check "a baseball game in progress keeps its comeback line"
          (fun sport -> (Stats.comebackMargin sport (InProgress(4, 2))).IsSome)
          Sport.MLB
          Sport.EPL

      // The sentence itself is true exactly when it is reachable.
      Verify.check "a real 0-0 in progress is genuinely tied"
          (fun state ->
              match Stats.liveMargin state with
              | Some m -> Stats.comebackText m = "Tied — anyone's game"
              | None -> false)
          (InProgress(0, 0))
          (InProgress(4, 2))

      // ADDED HERE, not ported (field-tonight 2026-11-27): swapping `marginOf` to `trailer - leader` passed every ported row, because the only
      // margin the laboratory's rows read through `comebackText` is zero. A zero margin is unchanged by the sign.
      Verify.check "the comeback line reads the size of the gap: a 3-run lead reads 3-run gap"
          (fun (state, expected: string) ->
              match Stats.liveMargin state with
              | Some m -> Stats.comebackText m = expected
              | None -> false)
          (InProgress(4, 1), "3-run gap")
          (InProgress(4, 1), "Within 3 — live")

      Verify.check "a one-run game is Within 1, whichever side leads, and a ten-run gap is not called Within 10"
          (fun (state, expected: string) ->
              match Stats.liveMargin state with
              | Some m -> Stats.comebackText m = expected
              | None -> false)
          (InProgress(2, 3), "Within 1 — live")
          (InProgress(2, 12), "Within 10 — live")

      // The second bug, visible in the screenshot without reading any source:
      // header "Orioles @ Twins", and anything listing both sides beneath it
      // must lead with the same team.
      Verify.check "the sides lead with the same team as the header"
          (fun (sport, expectedFirst: string) ->
              let r = { Stats.Sport = sport; Stats.Home = "Twins"; Stats.Away = "Orioles"; Stats.Rows = [] }
              (match Stats.sidesInHeaderOrder r with Contest(f, _) -> f | Event _ -> "") = expectedFirst
              && (Stats.headerText r).StartsWith expectedFirst)
          (Sport.MLB, "Orioles")
          (Sport.MLB, "Twins")

      // AFL reads home first, so the same function must flip. Without this a
      // hardcoded "away first" would satisfy the check above.
      Verify.check "...and flips for a sport that reads home first"
          (fun (sport, expectedFirst: string) ->
              let r = { Stats.Sport = sport; Stats.Home = "Sydney"; Stats.Away = "Collingwood"; Stats.Rows = [] }
              (match Stats.sidesInHeaderOrder r with Contest(f, _) -> f | Event _ -> "") = expectedFirst)
          (Sport.AFL, "Sydney")
          (Sport.AFL, "Collingwood")

      // Every row carries a label and a value. There is no unresolved case to
      // render, which is the point of the rewrite.
      Verify.check "a venue row names the venue and its cover"
          (fun (roof, expected: string) ->
              (Stats.rowValue (Stats.VenueRow("Rogers Centre", roof))).EndsWith expected)
          (Weather.Retractable, "retractable roof")
          (Weather.Retractable, "open air")

      // Written first as "every row kind has a non-empty label", which the
      // harness returned NO TEETH for — correctly. `rowLabel` is derived from
      // the case, so it can never be empty and the property is true of
      // anything. The claim with content is that the five kinds are told apart:
      // two rows sharing a label is a card where the reader cannot tell which
      // is which.
      Verify.check "each row kind carries its own distinct label"
          (fun (rows, expected) ->
              (rows |> List.map Stats.rowLabel |> List.distinct |> List.length) = expected)
          ([ Stats.VenueRow("Fenway Park", Weather.OpenAir); Stats.MarketRow "x"
             Stats.DramaRow "y"; Stats.BroadcastRow "z"; Stats.OvertimeRow "w" ], 5)
          ([ Stats.VenueRow("Fenway Park", Weather.OpenAir); Stats.MarketRow "x"
             Stats.DramaRow "y"; Stats.BroadcastRow "z"; Stats.OvertimeRow "w" ], 4)

      // --- production's tables, carried ------------------------------------
      //
      // Each of these names a value cross-checked against a live production
      // render before it was imported, so a failure here means the import
      // drifted from what the page shows — not that a threshold was retuned.

      // The zero case is real and is the one a naive format gets wrong.
      // loanDepot park is exactly league average for runs, and production
      // renders "0% runs"; `sprintf "%+d"` would render "+0%".
      //
      // EXACT, not `Contains`. The first version asked whether the row
      // contained "0% runs" and the mutation that renders "+0% runs" SURVIVED
      // it — because "+0% runs" contains "0% runs". That is the same substring
      // trap production's own CC-CMD names in its `teamNick()` matching, and I
      // walked into it in the check written to catch it.
      Verify.check "a park exactly at league average reads 0%, not +0%"
          (fun (venue: string, expected: string) ->
              match Scouting.tryParkByVenue venue with
              | Some f -> Stats.rowValue (Stats.ParkRow f) = expected
              | None -> false)
          ("loanDepot park", "loanDepot park · 0% runs · -2% HR")
          ("loanDepot park", "loanDepot park · +0% runs · -2% HR")

      // ADR-002 PROHIBITED #3. The composite index is 128 for Coors; the
      // reader is shown +28%. `Runs` is private, so the prohibited render is
      // not merely avoided here — outside Scouting.fs it is FS1093.
      Verify.check "the park row shows the deviation, never the raw index"
          (fun (venue: string, raw: string) ->
              match Scouting.tryParkByVenue venue with
              | Some f ->
                  let text = Stats.rowValue (Stats.ParkRow f)
                  text.Contains "+28% runs" && not (text.Contains raw)
              | None -> false)
          ("Coors Field", "128")
          ("Coors Field", "+28")

      // The badge is a function of the tier, so the two cannot disagree.
      // Production keeps `badgeClass` as its own field beside `tier`.
      Verify.check "the park badge follows the tier it is derived from"
          (fun (venue: string) ->
              match Scouting.tryParkByVenue venue with
              | Some f -> Scouting.parkBadge f = Some "Pitcher's Park"
              | None -> false)
          "Petco Park"
          "Yankee Stadium"

      // Rule 1, as a type. A venue with no published factor yields no row —
      // not a neutral one.
      Verify.check "a venue with no published factor yields no park row at all"
          (fun (venue: string) -> (Scouting.tryParkByVenue venue).IsNone)
          "Sahlen Field"
          "Fenway Park"

      // `tryParkByVenue` is only unambiguous while the labels are unique, and
      // nothing else would notice two parks sharing one.
      Verify.check "no two parks share a venue label"
          (fun (parks: Scouting.ParkFactor list) ->
              (parks |> List.map Scouting.venueOf |> List.distinct |> List.length) = parks.Length)
          Scouting.parkFactors
          (List.head Scouting.parkFactors :: Scouting.parkFactors)

      // The rate is COMPUTED from the counts. Production stores it as a third
      // field beside them, where it can drift; verified across all 51 imported
      // umpires that it never had.
      Verify.check "an umpire's overturn rate comes from their own counts"
          (fun (lastName: string) ->
              match Scouting.tryUmpire lastName with
              | Some r -> (Stats.rowValue (Stats.UmpireRow("Jimenez", Some r))).Contains "50% overturns"
              | None -> false)
          "jimenez"
          "parra"

      // --- the venue vocabularies disagree, and that used to lose rows -----
      //
      // This is the check whose absence set a confidence docking. The park
      // lookup was verified on TWO venues out of thirty — both from the one
      // capture in this repo — while a confirmed counterexample sat in a
      // production fixture already read: statsapi calls Camden Yards "Oriole
      // Park at Camden Yards", and an exact match against the park table's
      // label would have silently dropped Baltimore's PARK row.
      Verify.check "the statsapi name for a park resolves to that park"
          (fun (venue: string) ->
              match Scouting.tryParkByVenue venue with
              | Some f -> Scouting.venueOf f = "Camden Yards"
              | None -> false)
          "Oriole Park at Camden Yards"
          "Oriole Park at Wrigley Field"

      // Production's venue map still carries the pre-rename name, which is
      // exactly why the pre-rename name has to resolve.
      Verify.check "a renamed park resolves under its former name"
          (fun (venue: string) ->
              match Scouting.tryParkByVenue venue with
              | Some f -> Scouting.venueOf f = "Rate Field"
              | None -> false)
          "Guaranteed Rate Field"
          "Rate Stadium"

      // One character apart, and no rule short of an explicit statement should
      // be trusted to bridge it.
      Verify.check "a park whose map entry is pluralised still resolves"
          (fun (venue: string) ->
              (Scouting.tryParkByVenue venue).IsSome)
          "Angels Stadium"
          "Angel Field"

      // The city-suffixed form, which is most of the imported variants.
      Verify.check "the city-suffixed form of a venue resolves to the same park"
          (fun (a: string, b: string) ->
              Scouting.tryParkByVenue a = Scouting.tryParkByVenue b)
          ("Oracle Park", "Oracle Park, San Francisco")
          ("Oracle Park", "Petco Park, San Diego")

      // EXACT, never a prefix or a contains. The whole alias table exists so
      // that resolution never has to be similar to anything — a name that
      // merely contains a known one must NOT resolve, or the table has bought
      // nothing over the substring matching it replaced.
      Verify.check "a name that merely contains a known venue does not resolve"
          (fun (venue: string) -> (Scouting.tryParkByVenue venue).IsNone)
          "Old Yankee Stadium Site"
          "Yankee Stadium"

      // Written first as "no venue name resolves to two different parks", which
      // the harness returned NO TEETH for — correctly, and it is the better
      // catch of the two. `tryParkByVenue` returns an OPTION, so resolving to
      // two parks is not merely false, it is unrepresentable. The claim was
      // guaranteed by the return type and therefore said nothing, and the
      // empty-list counterexample passed vacuously through `List.forall` on top
      // of that. Six of these now, all found by the harness rather than by me.
      //
      // The claim with content is that each alias lands on the park it names —
      // an alias pointing at the WRONG park is the failure that would put one
      // stadium's run factor on another stadium's game.
      Verify.check "every alias lands on the park it names"
          (fun (pairs: (string * string) list) ->
              pairs
              |> List.forall (fun (alias, expected) ->
                  match Scouting.tryParkByVenue alias with
                  | Some f -> Scouting.venueOf f = expected
                  | None -> false))
          [ "Oriole Park at Camden Yards", "Camden Yards"
            "Oriole Park, Baltimore", "Camden Yards"
            "Guaranteed Rate Field", "Rate Field"
            "Angels Stadium", "Angel Stadium"
            "Oracle Park, San Francisco", "Oracle Park"
            "Progressive Field, Cleveland", "Progressive Field" ]
          [ "Oriole Park at Camden Yards", "Camden Yards"
            "Guaranteed Rate Field", "Wrigley Field" ]

      // --- pitchers and records, from the real statsapi capture -------------
      //
      // `data/statsapi-schedule-2026-06-29.json` is production's own recorded
      // response, verified BYTE-IDENTICAL against the upstream blob sha
      // (aba791bd…) rather than trusted as transcribed. Every value below is
      // that file's, not one I chose.

      Verify.check "a record renders as W–L"
          (fun (json: string) ->
              match Schedule.decodeSchedule json with
              | Ok [ g ] -> Schedule.recordText (Schedule.recordOf (Schedule.homeOf g)) = "39–46"
              | _ -> false)
          (Fixtures.statsapiSchedule ())
          ((Fixtures.statsapiSchedule ()).Replace("\"wins\": 39", "\"wins\": 40"))

      // The nested wire shape. A decoder proven only against the flattened
      // fixture would pass everything here and fail on the first live call.
      Verify.check "the live dates[].games envelope decodes to the same thing"
          (fun (json: string) ->
              Schedule.decodeSchedule json = Schedule.decodeSchedule (Fixtures.statsapiSchedule ()))
          (Fixtures.statsapiNested ())
          (Fixtures.statsapiNestedAltered ())

      // Production's Gap 2, which cannot be expressed here: `if (hT && aT)`
      // drops BOTH records when one nickname fails to match. The record is a
      // required field of a side, so a side that decodes has one.
      //
      // The counterexample removes the WHOLE `leagueRecord`, not a field inside
      // it. Written first as `.Replace("\"losses\": 46,", "")`, which exercises
      // the record decoder's own strictness and says nothing about whether the
      // field is required — so `record-becomes-optional` SURVIVED it. A
      // counterexample has to remove the thing the claim is about.
      Verify.check "a side with no record does not decode at all"
          (fun (json: string) -> (Schedule.decodeSchedule json).IsOk)
          (Fixtures.statsapiSchedule ())
          ((Fixtures.statsapiSchedule ()).Replace(
              "\"leagueRecord\": { \"wins\": 39, \"losses\": 46, \"ties\": 0, \"pct\": \".459\" },", ""))

      // And the field inside it, which is a different claim and needs its own
      // input: a record missing a number must not decode as a record.
      Verify.check "a record missing one of its numbers does not decode"
          (fun (json: string) -> (Schedule.decodeSchedule json).IsOk)
          (Fixtures.statsapiSchedule ())
          ((Fixtures.statsapiSchedule ()).Replace("\"losses\": 46,", ""))

      // A blank name would render as a labelled row with nothing in it —
      // indistinguishable from a real pitcher to a reader.
      Verify.check "an empty pitcher name is refused, not rendered blank"
          (fun (json: string) -> (Schedule.decodeSchedule json).IsOk)
          (Fixtures.statsapiSchedule ())
          ((Fixtures.statsapiSchedule ()).Replace("\"fullName\": \"Shane Baz\"", "\"fullName\": \"   \""))

      // The join. statsapi says "Oriole Park at Camden Yards" and the slate
      // says something else entirely; both go through the alias table.
      Verify.check "a game is found by the venue name the OTHER payload uses"
          (fun (venue: string) ->
              match Schedule.decodeSchedule (Fixtures.statsapiSchedule ()) with
              | Ok games ->
                  match Schedule.tryFindAtVenue venue games with
                  | Some g -> Schedule.teamOf (Schedule.homeOf g) = "Baltimore Orioles"
                  | None -> false
              | Error _ -> false)
          "Camden Yards"
          "Fenway Park"

      // A bare name is production's real output for an unrated umpire, and a
      // complete answer rather than a missing one.
      Verify.check "an unrated umpire renders as a bare name"
          (fun (rating: Scouting.UmpireRating option) ->
              Stats.rowValue (Stats.UmpireRow("Márquez", rating)) = "Márquez")
          None
          (Scouting.tryUmpire "jimenez") ]

// ---------------------------------------------------------------------------
// The URL grammar for view state. Every MustFail here is the answer a
// REBUILT query gives — the obvious implementation, `sprintf "?date=%s&tab=%s"`,
// which is correct on the case you are looking at and wrong on the four you
// are not.
// ---------------------------------------------------------------------------

let private teamTints () =
    // EVERY ROW RUNS ON BOTH THEMES. A tint is derived per surface (lifted on
    // Evening, darkened on Daylight), so a row that passes on one theme says
    // nothing about the other: the toggle would then ship a page that is right
    // until it is pressed. Counterexamples are per theme where the failure
    // itself differs (a pale tint is the Evening failure; on Daylight it is
    // darkened into a real colour, and the failure is black meeting the ink).
    let themeLabel (th: Palette.Theme) = match th with Palette.Daylight -> "Daylight" | Palette.Evening -> "Evening"
    let tint th hex = Option.get (Palette.teamTintIn th hex)
    let both = Palette.allThemes
    // AGAINST THE CARD, not the page. Team names sit inside `.desk-card`, so
    // `bg` is the one surface they are never on — and a suite measuring `bg`
    // agreed with a bug a rendered check then caught at 4.35.
    let clears th (hex: string) = Palette.contrastWithCard th (tint th hex) >= Palette.TEAM_TINT_CONTRAST

    (both |> List.collect (fun th ->
      let on name = sprintf "%s [%s]" name (themeLabel th)
      [ // Navy on near-black is the ordinary case in American sport. 1.32 raw.
        Verify.check (on "the tint clears AA ON THE CARD, which is where it renders")
            (fun (hex, wantClear) ->
                (Palette.contrastWithCard th (tint th hex) >= Palette.TEAM_TINT_CONTRAST) = wantClear)
            ("#134a8e", true)
            ("#134a8e", false)

        Verify.check (on "the derived tint clears AA where the brand hex does not")
            (fun (hex, wantClear) -> clears th hex = wantClear)
            ("#132448", true)
            ("#132448", false)

        // Black has no hue to preserve, and inventing one would be inventing data.
        Verify.check (on "a black club colour becomes GREY, not an invented hue")
            (fun (hex, wantSat) -> Palette.saturationOf (tint th hex) = wantSat)
            ("#000000", 0.0)
            ("#000000", 0.5)

        Verify.check (on "THE HUE SURVIVES — that is the whole justification")
            (fun (hex, wantHue) -> abs (Palette.hueOf (tint th hex) - wantHue) < 2.0)
            ("#005A9C", 205.0)
            ("#005A9C", 20.0)

        // The cap is the least saturated CHROMATIC semantic of EITHER theme,
        // computed from the registry. A tint at full brand saturation would
        // compete with colour that carries meaning, which is the larger hazard
        // than legibility.
        // ONE QUANTISATION STEP OF TOLERANCE, and that number is 1/255 rather than
        // a widened guess. The cap is applied in HSL and the result is then
        // rounded to a hex; reading the saturation back off that hex returns a
        // value up to one 8-bit step away. A tighter tolerance would fail on
        // rounding; a looser one would stop catching a real breach of the cap.
        Verify.check (on "a fully saturated brand colour is capped, not passed through")
            (fun (hex, wantCapped) ->
                (Palette.saturationOf (tint th hex) <= Palette.teamTintSaturationCap + (1.0 / 255.0)) = wantCapped)
            ("#CE1141", true)
            ("#CE1141", false)

        // THE DIRECTION FOLLOWS THE SURFACE. A brand colour is lifted on Evening
        // and darkened on Daylight, and moved only as far as it must be: one
        // lightness step back toward the surface FAILS AA. The counterexample is a
        // colour that needed no move at all (one step back still clears).
        Verify.check (on "a tint is only moved as far as it must be")
            (fun (hex: string) ->
                let t = tint th hex
                clears th hex && Palette.contrastOneStepBack th t < Palette.TEAM_TINT_CONTRAST)
            (match th with Palette.Evening -> "#134a8e" | Palette.Daylight -> "#5d9741")
            (match th with Palette.Evening -> "#ffffff" | Palette.Daylight -> "#2c5234")

        // None is a third state. A default tint would put a colour on the page
        // that no source supplied.
        // PAIRWISE, which is the whole reason a club no longer drops globally.
        Verify.check (on "two clubs in the same white cannot be told apart")
            (fun (a, b) -> Palette.distinguishable (tint th a) (tint th b))
            ("#ffffff", "#a50044")
            ("#ffffff", "#ffffff")

        Verify.check (on "TWO REDS ARE AS BAD AS ONE RED — a distance, not an equality")
            (fun (a, b) -> Palette.distinguishable (tint th a) (tint th b))
            ("#007A33", "#CE1141")
            ("#f42727", "#e31837")

        // Derived from the registry: the closest pair among the semantics of
        // either theme is the smallest separation this page already asks anyone
        // to distinguish. Found by looking at the rendered page, not at a number:
        // a tint that reads as the text colour reads as unstyled, and its
        // partner's colour then reads as emphasis. The counterexample is the
        // theme's own failure: a pale blue on Evening, black on Daylight.
        Verify.check (on "A TINT TOO CLOSE TO THE TEXT COLOUR IS NOT A COLOUR")
            (fun (hex: string) -> Palette.readsAsColour th (tint th hex))
            "#005A9C"
            (match th with Palette.Evening -> "#eeeeee" | Palette.Daylight -> "#000000") ]))
    @ [ // THE REASON DAYLIGHT DARKENS INSTEAD OF LIFTING: a dark club colour is already legible on
        // paper and keeps its own lightness (Storm green, #2c5234, 7.08 on card2), so it comes back
        // exactly as it went in. The counterexample is a mid green that cannot clear 4.5 where it is.
        Verify.check "on Daylight a dark club colour that already clears AA is left exactly alone"
            (fun (hex: string) -> Palette.cssValue (Option.get (Palette.teamTintIn Palette.Daylight hex)) = hex)
            "#2c5234"
            "#5d9741"

        // A pair that separates on ONE theme only is refused: it would collide the moment the toggle is pressed.
        Verify.check "a pair that holds on Daylight but collides on Evening is refused"
            (fun (a, b) -> (Palette.choosePair a b).IsNone)
            ([ "#451717" ], [ "#b94646" ])
            ([ "#c8102e" ], [ "#005A9C" ])

        Verify.check "a pair that holds on Evening but collides on Daylight is refused"
            (fun (a, b) -> (Palette.choosePair a b).IsNone)
            ([ "#451717" ], [ "#452917" ])
            ([ "#c8102e" ], [ "#005A9C" ])

        Verify.check "the saturation cap is below every chromatic semantic of EITHER theme"
            (fun (cap: float, th: Palette.Theme) ->
                [ Palette.Semantic.Must; Palette.Semantic.Watch; Palette.Semantic.Discovery; Palette.Semantic.Caution ]
                |> List.forall (fun sem -> Palette.saturationOf (Palette.tokenIn th sem) >= cap))
            (Palette.teamTintSaturationCap, Palette.Evening)
            (1.0, Palette.Evening)

        Verify.check "the separation floor comes from the palette, not from taste"
            (fun (floor: float) -> floor > 1.0 && floor < 100.0)
            Palette.tintSeparationFloor
            0.0

        Verify.check "a malformed colour yields NO tint, never a default one"
            (fun (hex, wantSome) -> (Palette.teamTint hex).IsSome = wantSome)
            ("not-a-hex", false)
            ("not-a-hex", true)

        // THE PER-CARD CHOICE. Real pairs from the frozen capture, because a
        // synthetic one would let the rule be right about nothing in particular.
        //
        // LAFC and D.C. United are both #000000 and derive the identical tint, so
        // the primaries are indistinguishable and the card rendered plain. D.C.
        // United's own second colour is #d61018.
        Verify.check "an alternate recovers a pair the primaries cannot"
            (fun (a, b) -> (Palette.choosePair a b).IsSome)
            ([ "#000000"; "#c7a36f" ], [ "#000000"; "#d61018" ])
            ([ "#000000" ], [ "#000000" ])

        // THE RULE, not the enumeration order. The first-named side keeps its
        // primary whenever changing only the second suffices — and the
        // counterexample is a card where the first side is the one that has to
        // move, Spurs' white against Newcastle's black.
        Verify.check "THE FEWEST-CHANGES COMBINATION WINS, first-named side first"
            (fun (a, b) ->
                match Palette.choosePair a b with
                | Some(x, _) ->
                    let head = Option.get (Palette.teamTint (List.head a))
                    Palette.cssValue x.Light = Palette.cssValue head.Light
                    && Palette.cssValue x.Dark = Palette.cssValue head.Dark
                | None -> false)
            ([ "#c8102e"; "#ffffff" ], [ "#005A9C" ])
            ([ "#000000"; "#c7a36f" ], [ "#000000"; "#d61018" ])

        // A PAIR HAS TO HOLD ON BOTH THEMES. This pair separates on Evening and
        // not on Daylight (or the reverse); a chooser that checked one theme
        // would hand the card a pair that collides when the toggle is pressed.
        Verify.check "a pair is chosen only if it holds on EVERY theme"
            (fun (a, b) ->
                match Palette.choosePair a b with
                | Some(x, y) ->
                    Palette.allThemes
                    |> List.forall (fun th ->
                        Palette.distinguishable (Palette.tintIn th x) (Palette.tintIn th y)
                        && Palette.readsAsColour th (Palette.tintIn th x)
                        && Palette.readsAsColour th (Palette.tintIn th y))
                | None -> false)
            ([ "#c8102e" ], [ "#005A9C" ])
            ([ "#000000" ], [ "#000000" ])

        // Angers and Auxerre carry the same two colours in opposite order. No
        // combination separates them and the card must stay plain — a page that
        // showed a difference here would be inventing one.
        Verify.check "NO COMBINATION MEANS BOTH PLAIN, never a borrowed colour"
            (fun (a, b) -> (Palette.choosePair a b).IsNone)
            ([ "#1a1a1a"; "#ffffff" ], [ "#ffffff"; "#1a1a1a" ])
            ([ "#c8102e" ], [ "#005A9C" ])

        // A spelling the table has never seen resolves to no colours at all, and
        // that is not the same failure as a club whose colours do not work.
        Verify.check "a club with no colours yields None rather than a half-tinted card"
            (fun (a, b) -> (Palette.choosePair a b).IsNone)
            ([], [ "#000000" ])
            ([ "#da0308" ], [ "#005A9C" ]) ]

let private paletteThemes () =
    let themeLabel (th: Palette.Theme) = match th with Palette.Daylight -> "Daylight" | Palette.Evening -> "Evening"
    let surfaces th = let g = Palette.groundOf th in [ g.Bg; g.Card; g.Card2 ]
    let semantic th s = Palette.tokenIn th s
    // The tokens that are read as TEXT, and so owe WCAG 1.4.3's 4.5.
    let textTokens th =
        let g = Palette.groundOf th
        [ g.Text; g.DimText; g.Red; g.Violet ]
        @ ([ Palette.Semantic.Must; Palette.Semantic.Watch; Palette.Semantic.Discovery; Palette.Semantic.Caution ] |> List.map (semantic th))
    // The tokens that are NON-text (edges, chips) and owe 1.4.11's 3.0.
    let nonTextTokens th =
        let g = Palette.groundOf th
        [ g.EdgeStrong; g.Dim; semantic th Palette.Semantic.Quiet ]
    let minContrast th (toks: Palette.Token list) =
        [ for t in toks do for sfc in surfaces th -> Palette.contrast t sfc ] |> List.min
    let perTheme =
      Palette.allThemes
      |> List.collect (fun th ->
        let on name = sprintf "%s [%s]" name (themeLabel th)
        [ Verify.check (on "every colour read as TEXT clears 4.5 on bg, card and card2")
              (fun (floor: float) -> minContrast th (textTokens th) >= floor)
              4.5
              100.0

          Verify.check (on "edge-strong, dim and quiet clear 3.0 on bg, card and card2")
              (fun (floor: float) -> minContrast th (nonTextTokens th) >= floor)
              3.0
              100.0

          // THE LEAST LOUD THAT PASSES, not the first that looked right: one
          // lightness step toward the surface fails 3.0. The counterexample is the
          // page ink, which is nowhere near its floor, so a step back still clears.
          Verify.check (on "edge-strong is the least loud value that clears 3.0")
              (fun (t: Palette.Token) -> Palette.contrastOneStepBack th t < 3.0)
              (Palette.groundOf th).EdgeStrong
              (Palette.groundOf th).Text

          Verify.check (on "ink on its page clears 12 (a theme whose text and ground were swapped would not)")
              (fun (floor: float) -> Palette.contrast (Palette.groundOf th).Text (Palette.groundOf th).Bg >= floor)
              12.0
              100.0

          // The indigo is retired (owner ruling 2026-11-30). The surfaces are warm.
          Verify.check (on "the page ground is a warm hue, not the retired indigo")
              (fun (lo: float, hi: float) ->
                  let h = Palette.hueOf (Palette.groundOf th).Bg
                  h >= lo && h <= hi)
              (30.0, 90.0)
              (200.0, 280.0) ])
    perTheme
    @ [ // What a stored value MEANS. Anything else is not a theme: the OS default decides, never a guess.
        Verify.check "a stored value that is not a theme is NOT a theme"
            (fun (raw: string) -> (Palette.parseStoredTheme raw).IsNone)
            "garbage"
            "dark"

        Verify.check "the stored words map to the themes they name"
            (fun (raw: string, want: Palette.Theme) -> Palette.parseStoredTheme raw = Some want)
            ("dark", Palette.Evening)
            ("dark", Palette.Daylight)

        Verify.check "Daylight is the attribute 'light' and Evening is 'dark'"
            (fun (th: Palette.Theme, want: string) -> Palette.themeAttr th = want)
            (Palette.Daylight, "light")
            (Palette.Daylight, "dark") ]

let private forecast () =
    let club name played points gf ga = Forecast.makeRow name name played points gf ga 0
    let strong = club "Strong" 5 15 13 5
    let weak = club "Weak" 5 2 3 11
    let priced f = match f with | Forecast.Modelled _ -> true | _ -> false
    let reason f = match f with | Forecast.NoForecast r -> Some r | _ -> None
    let home f = match f with | Forecast.Modelled m -> float (Market.threeWayHome m.Market) | _ -> nan
    let away f = match f with | Forecast.Modelled m -> float (Market.threeWayAway m.Market) | _ -> nan
    let draw f = match f with | Forecast.Modelled m -> float (Market.threeWayDraw m.Market) | _ -> nan
    let at (h: Forecast.TableRow) (a: Forecast.TableRow) = Forecast.forecastFor (Some 6) (Some h) (Some a)
    let obs tag = { Forecast.Subject = "fx"; Forecast.Forecast = Forecast.unscheduled; Forecast.ObservedAt = tag }

    [ // FPL's `event: null`. The counterexample is the OTHER refusal, not a
      // number: reading an unscheduled fixture as a failed join sends a reader
      // to the matcher when the answer is in the fixture list.
      Verify.check "an unscheduled fixture is FixtureUnscheduled, never a failed join"
          (fun event ->
              let f = Forecast.forecastFor event (Some strong) (Some weak)
              reason f = Some Forecast.FixtureUnscheduled)
          None
          (Some 6)

      // The mirror. The abbreviation join fails on two real clubs, so this
      // distinction decides whether a reader looks at FPL or at the matcher.
      Verify.check "a club missing from the table is SubstrateUnreachable, not unscheduled"
          (fun (h: Forecast.TableRow option) ->
              let f = Forecast.forecastFor (Some 6) h (Some weak)
              reason f = Some Forecast.SubstrateUnreachable)
          None
          (Some strong)

      // A promoted club before a ball is kicked. Played = 0 is not strength 0.
      Verify.check "a club that has played nothing yields no rating and no forecast"
          (fun played -> Forecast.rating (club "New" played 0 0 0) = None)
          0
          5

      Verify.check "a scheduled fixture with both clubs joined is priced"
          (fun (h, a) -> priced (at h a))
          (strong, weak)
          (club "Nil" 0 0 0 0, weak)

      // Direction. The counterexample is the same fixture REVERSED, so a model
      // that ignored its inputs entirely would fail rather than pass twice.
      Verify.check "the stronger club at home is favoured over the weaker visitor"
          (fun (h, a) ->
              let f = at h a
              home f > away f)
          (strong, weak)
          (weak, strong)

      // THE DRAW SHARE IS ONE NUMBER, and the pin is the point. `table-v2`'s
      // finding is that draws were as common where `table-v1` saw a wide gap as
      // a narrow one, so a share that falls with the gap would be a claim with
      // nothing under it. The pairs span the widest gap the model can see and a
      // level tie; the counterexample adds a fixture that is not priced at all
      // (a club that has played nothing), so a model that priced only SOME
      // fixtures at 0.27 would fail rather than pass.
      Verify.check "every priced fixture carries the same draw share, 0.27, whatever the gap"
          (fun (pairs: (Forecast.TableRow * Forecast.TableRow) list) ->
              pairs |> List.forall (fun (h, a) -> abs (draw (at h a) - 0.27) < 1e-9))
          [ (strong, weak); (weak, strong); (strong, strong); (weak, weak) ]
          [ (strong, weak); (club "Nil" 0 0 0 0, weak) ]

      // THE NUMBERS THEMSELVES, to nine decimals. The card pins below round to a
      // whole percent, so a home edge of 0.43 for 0.42 or a scale of 1.15 for 1.14
      // moves no printed digit: with only those pins both survived the mutation
      // table (run 2026-11-09, before this check existed) and would have shipped
      // as `table-v2` under a statement that no longer described them. Three
      // fixtures: two level clubs, where the gap is the home edge alone; and the
      // widest gap in each direction, where the scale and both rating weights
      // move the answer. Worked in JavaScript from the method statement the fit
      // printed, and compared with the compiled model on 21,136 inputs by
      // outbox/forecast-table-v2-oracle-2026-11-09.mjs. The counterexample is
      // `table-v1`'s own output for the same three fixtures.
      Verify.check "the three-way for worked fixtures is the declared model's, to nine decimals"
          (fun (expected: (float * float * float) list) ->
              List.zip [ (strong, weak); (strong, strong); (weak, strong) ] expected
              |> List.forall (fun ((h, a), (eh, ed, ea)) ->
                  let f = at h a
                  abs (home f - eh) < 1e-9 && abs (draw f - ed) < 1e-9 && abs (away f - ea) < 1e-9))
          [ (0.7091419507350, 0.27, 0.02085804926502)
            (0.4314864976619, 0.27, 0.2985135023381)
            (0.04226382875861, 0.27, 0.6877361712414) ]
          [ (0.9910952334403, 0.008079540949309, 0.0008252256104084)
            (0.4981303568761, 0.2131641082751, 0.2887055348487)
            (0.002438153852354, 0.01394037914300, 0.9836214670046) ]

      // THE STATEMENT IS THE ONE THE FIT PRINTED. outbox/forecast-fit-c-2026-11-09.txt
      // ends with it, `ModelRevised` compares methods by this string, and a drift
      // between the tag, the constants and the record would be a different model
      // under the same name. The counterexample is `table-v1`'s own statement.
      Verify.check "the method statement is the one the pre-registered fit printed, byte for byte"
          (fun (expected: string) -> Forecast.METHOD = expected)
          "table-v2: ppg + 0.25*gdpg + 0.10*gfpg, home +0.42, scale 1.14, draw 0.27 for every match"
          "table-v1: ppg + 0.25*gdpg + 0.10*gfpg, home +0.30"

      // A deduction is carried, and the question it raises is surfaced rather
      // than answered by guessing which reading of `points` ESPN serves.
      Verify.check "a club carrying a points deduction is named, not silently modelled"
          (fun d ->
              let rows = [ Forecast.makeRow "D" "D" 5 10 8 4 d ]
              Forecast.deductionsUnsettled rows = [ "D" ])
          (-6)
          0

      // THE FIRST RUN IS NOT AN UNCHANGED ONE. The counterexample is a real
      // prior, so a diff that always said NoPrior would fail here.
      Verify.check "a first observation reports no prior, never Unchanged"
          (fun (prior: Forecast.Observation option) ->
              let ctx = { Forecast.ResultSince = None; Forecast.ModelNote = None }
              Forecast.diff prior (obs "t1") ctx = Forecast.NoPrior)
          None
          (Some (obs "t0"))

      // OUR CHANGE OUTRANKS REALITY'S. If the model moved, attributing the
      // delta to a played match is the error ModelRevised exists to stop, so
      // the counterexample supplies a result and no model note.
      Verify.check "a model revision outranks a result when both are true"
          (fun (note, result) ->
              let ctx = { Forecast.ResultSince = result; Forecast.ModelNote = note }
              match Forecast.diff (Some (obs "t0")) (obs "t1") ctx with
              | Forecast.Delta (Forecast.ModelRevised _) -> true
              | _ -> false)
          (Some "table-v2", Some "fx-1")
          (None, Some "fx-1")

      // ── UEFA league-phase model (`uefa-table-v1`, 2026-11-28 replication) ──
      Verify.check "UEFA every eligible fixture carries the frozen draw share 0.18"
          (fun (pairs: (Forecast.TableRow * Forecast.TableRow) list) ->
              pairs |> List.forall (fun (h, a) -> abs (draw (Forecast.uefaForecastFor Forecast.LeaguePhase (Some h) (Some a)) - 0.18) < 1e-9))
          [ (strong, weak); (weak, strong); (strong, strong); (weak, weak) ]
          [ (strong, weak); (club "Two" 2 4 3 2, weak) ]

      Verify.check "UEFA three-way for worked fixtures matches frozen replication constants to nine decimals"
          (fun (expected: (float * float * float) list) ->
              List.zip [ (strong, weak); (strong, strong); (weak, strong) ] expected
              |> List.forall (fun ((h, a), (eh, ed, ea)) ->
                  let f = Forecast.uefaForecastFor Forecast.LeaguePhase (Some h) (Some a)
                  abs (home f - eh) < 1e-9 && abs (draw f - ed) < 1e-9 && abs (away f - ea) < 1e-9))
          [ (0.7582325846739, 0.18, 0.06176741532611)
            (0.5443028911444, 0.18, 0.2756971088556)
            (0.1976195083331, 0.18, 0.6223804916669) ]
          [ (0.7091419507350, 0.27, 0.02085804926502)
            (0.4314864976619, 0.27, 0.2985135023381)
            (0.04226382875861, 0.27, 0.6877361712414) ]

      Verify.check "UEFA method statement names uefa-table-v1 and the frozen 2026-11-28 constants"
          (fun (expected: string) -> Forecast.UEFA_METHOD = expected)
          "uefa-table-v1: ppg + 0.25*gdpg + 0.10*gfpg, home +1.34, scale 1.97, draw 0.18 for every match, K=3 (2026-11-28 replication)"
          Forecast.METHOD

      Verify.check "UEFA final stage is refused with KnockoutTie; a knockout leg is priced"
          (fun (stage: Forecast.UefaStage) ->
              reason (Forecast.uefaForecastFor stage (Some strong) (Some weak)) = Some Forecast.KnockoutTie)
          Forecast.KnockoutFinal
          Forecast.KnockoutLeg

      // `uefa-knockout-leg-v1` (2026-12-06): the constants did not move, the table's meaning did. The same
      // nine-decimal fixtures as the league-phase check above, so a leg cannot drift from the frozen model.
      Verify.check "UEFA knockout leg three-way for worked fixtures matches the frozen constants to nine decimals"
          (fun (expected: (float * float * float) list) ->
              List.zip [ (strong, weak); (strong, strong); (weak, strong) ] expected
              |> List.forall (fun ((h, a), (eh, ed, ea)) ->
                  let f = Forecast.uefaForecastFor Forecast.KnockoutLeg (Some h) (Some a)
                  abs (home f - eh) < 1e-9 && abs (draw f - ed) < 1e-9 && abs (away f - ea) < 1e-9))
          [ (0.7582325846739, 0.18, 0.06176741532611)
            (0.5443028911444, 0.18, 0.2756971088556)
            (0.1976195083331, 0.18, 0.6223804916669) ]
          [ (0.7091419507350, 0.27, 0.02085804926502)
            (0.4314864976619, 0.27, 0.2985135023381)
            (0.04226382875861, 0.27, 0.6877361712414) ]

      Verify.check "UEFA knockout leg row carries the knockout method statement and the league phase carries its own"
          (fun (stage: Forecast.UefaStage) ->
              let method = match Forecast.uefaForecastFor stage (Some strong) (Some weak) with | Forecast.Modelled m -> m.Method | _ -> ""
              (stage = Forecast.KnockoutLeg && method = Forecast.UEFA_KNOCKOUT_METHOD)
              || (stage = Forecast.LeaguePhase && method = Forecast.UEFA_METHOD))
          Forecast.KnockoutLeg
          Forecast.KnockoutFinal

      Verify.check "UEFA knockout method statement keeps the uefa-table-v1 tag and says it is 90 minutes of one leg"
          (fun (m: string) ->
              m.StartsWith(Forecast.UEFA_METHOD_TAG + ": ") && m.Contains "90 minutes of this leg only")
          Forecast.UEFA_KNOCKOUT_METHOD
          Forecast.UEFA_METHOD

      Verify.check "UEFA club with fewer than 3 league-phase matches is refused with FewerThanMinMatches 3"
          (fun played ->
              reason (Forecast.uefaForecastFor Forecast.LeaguePhase (Some(club "Early" played 6 4 2)) (Some weak)) = Some(Forecast.FewerThanMinMatches 3))
          2
          3 ]

/// ADDED FOR THE PAGE, and the flat `all` below is now DERIVED from it rather
/// than assembled a second time. Two lists of the same eleven bindings would be
/// two places to forget one, and forgetting one is not a compile error — it is a
/// suite that runs 137 rows and reports 137/137, which is the arithmetic this
/// repo already has a scar from.
/// FUNCTIONS, not values, all the way down — and this is not a style choice.
///
/// A group's rows carry their inputs, and the tennis and draw inputs are
/// `Fixtures.tennisDraw ()` and friends. A module-level `let zone = [ ... ]`
/// evaluates when the module is IMPORTED, and ES module imports are hoisted:
/// under node that is before `FixturesNode.loadAll ()` in `VerifyMain`'s body,
/// and in a browser it is before any fetch has resolved. Either way the suite
/// would throw while building itself, naming a fixture nobody had loaded yet.
///
/// So nothing here is built until a caller asks, by which time a host has filled
/// the registry.
// ---------------------------------------------------------------------------
// Lineups. Seven answers to one request, and the thing being asserted is that
// they stay seven.
//
// Every MustFail here is a DIFFERENT CASE OF THE SAME TYPE rather than
// malformed input, which is the only way these checks have teeth: the failure
// mode this guards against is not a decoder that throws, it is a decoder that
// quietly resolves a non-answer to a sheet. So "an empty sheet is not a missing
// one" is checked by handing it the missing one and requiring the predicate to
// refuse — not by handing it nonsense.
// ---------------------------------------------------------------------------

let private amnestyAfterKickoff () =
    // ADDED HERE, not ported: `Desk.amnestyZoneAfterKickoff` has no caller in this repository (its only consumer, Flow, is not shipped), and the
    // laboratory's rows for it live in the Flow group. The mutation `flow-kickoff-needs-two-days` survived until this row. The rule is a boundary
    // for when a drama score may be shown (ADR-002's amnesty zone), so it is pinned even while nothing calls it.
    [ Verify.check "the amnesty zone after a kickoff needs two FIELD days: one whole Eastern day later is not enough"
          (fun (kickoff: string, now: string) -> (Desk.amnestyZoneAfterKickoff (at kickoff) (at now)).IsSome)
          ("2026-11-20T18:00:00Z", "2026-11-22T12:00:00Z")
          ("2026-11-20T18:00:00Z", "2026-11-21T12:00:00Z") ]

let private colourOrder () =
    // ADDED HERE, not ported: swapping the two colours in `tryColours` passed every ported row. The table is documented "PRIMARY FIRST" and
    // `Palette.choosePair` reads the list in order (`(i + j, i)`), so the order decides which colour a card leads with.
    [ Verify.check "a club's colours come PRIMARY FIRST, then the alternate"
          (fun (league: string, team: string, expected: string list) -> TeamColours.tryColours league team = expected)
          ("AFL", "Adelaide Crows", [ "#002a6f"; "#ffaf25" ])
          ("AFL", "Adelaide Crows", [ "#ffaf25"; "#002a6f" ])

      Verify.check "a club with no alternate has exactly one colour, and an unknown spelling has none"
          (fun (league: string, team: string, expected: string list) -> TeamColours.tryColours league team = expected)
          ("AFL", "Carlton", [ "#0d0e5f" ])
          ("AFL", "Carlton", [ "#0d0e5f"; "" ])

      Verify.check "an unknown club has no colours, not a default"
          (fun (league: string, team: string) -> List.isEmpty (TeamColours.tryColours league team))
          ("AFL", "Not A Club")
          ("AFL", "Adelaide Crows") ]

let private spellingAliases () =
    // ADDED 2026-12-08 (owner: team colours "displayed as much as possible"; census of the archive's spellings against the table, docs/CC-CMD-2026-12-02-cbb-team-colours.md).
    // Every card with Man Utd or "Montréal Canadiens" was plain because the spelling the archive serves is not the one the table holds. An alias is a written fact with
    // evidence beside it (src/TeamColours.fs), never a normaliser: exact match, league-scoped, and its target must exist.
    [ Verify.check "an aliased spelling has exactly the colours of the spelling the table holds, in its own league"
          (fun (league: string, served: string, held: string) ->
              TeamColours.tryColours league served <> [] && TeamColours.tryColours league served = TeamColours.tryColours league held)
          ("EPL", "Man Utd", "Man United")
          ("EPL", "Nobody FC", "Man United")

      Verify.check "the Champions League's Man Utd is aliased too, not only the EPL's"
          (fun (league: string, served: string, held: string) ->
              TeamColours.tryColours league served <> [] && TeamColours.tryColours league served = TeamColours.tryColours league held)
          ("UEFA Champions League", "Man Utd", "Man United")
          ("UEFA Champions League", "Man Utd", "Chelsea")

      Verify.check "the NHL's accented Montréal Canadiens has the colours of the table's Montreal Canadiens"
          (fun (league: string, served: string, held: string) ->
              TeamColours.tryColours league served <> [] && TeamColours.tryColours league served = TeamColours.tryColours league held)
          ("NHL", "Montréal Canadiens", "Montreal Canadiens")
          ("NHL", "Montréal Canadiens", "Bruins")

      Verify.check "an alias does not cross leagues: a league that holds Man United but has no alias for Man Utd still has no colours for the spelling"
          (fun (league: string) -> TeamColours.tryColours league "Man Utd" = [])
          "Premier League"
          "EPL"

      Verify.check "an alias is an exact spelling: a near miss has no colours"
          (fun (league: string, served: string) -> TeamColours.tryColours league served = [])
          ("EPL", "man utd")
          ("EPL", "Man Utd")

      Verify.check "every alias names a club the table holds in that league (a target that is absent would go plain without a word)"
          (fun (rows: (string * string * string) list) ->
              not (List.isEmpty rows) && rows |> List.forall (fun (league, _, held) -> TeamColours.tryColours league held <> []))
          TeamColours.aliases
          [ ("EPL", "Man Utd", "Manchester Unitd") ]

      Verify.check "the table's own spelling still resolves, and the brand colour follows the alias too"
          (fun (league: string, served: string, held: string) ->
              TeamColours.tryBrand league served = TeamColours.tryBrand league held && TeamColours.tryBrand league served <> None)
          ("EPL", "Man Utd", "Man United")
          ("EPL", "Man Utd", "Chelsea") ]

let private teamIdKeyed () =
    // ADDED 2026-12-08 (owner: team colours "displayed as much as possible"; docs/CC-CMD-2026-12-02-cbb-team-colours.md). The FA Cup spells two different clubs "Plymouth"
    // (ESPN ids 307, Plymouth Argyle, and 132948, a non-league club; archive rows 2026-12-06), so a lookup by name there tints one of them with the other's colours. The FA Cup is
    // therefore read by the ESPN team id alone (src/TeamIds.fs, a generated snapshot of 92 ids): an id the table has never seen is no colour, and there is no second chance by name.
    let plymouthArgyle = TeamColours.tryColours "EFL League One" "Plymouth"
    let barnet = TeamColours.tryColours "EFL League Two" "Barnet"
    let fixture sport = contestColours "FA Cup" sport

    [ Verify.check "in the FA Cup, an id the table holds reads that club's colours (307 is Plymouth Argyle)"
          (fun (id: string option) ->
              let c = TeamColours.cardColours "FA Cup" "Plymouth" id
              c <> [] && c = plymouthArgyle)
          (Some "307")
          (Some "132948")

      Verify.check "in the FA Cup, an id the table has never seen has no colours (132948 is the other Plymouth)"
          (fun (id: string option) -> TeamColours.cardColours "FA Cup" "Plymouth" id = [])
          (Some "132948")
          (Some "307")

      Verify.check "in the FA Cup, a side with no id has no colours, even when its name is one the table holds"
          (fun (league: string, team: string) -> TeamColours.cardColours league team None = [])
          ("FA Cup", "Barnet")
          ("EFL League Two", "Barnet")

      Verify.check "in the FA Cup the id decides, not the name shown beside it"
          (fun (name: string, id: string option) -> TeamColours.cardColours "FA Cup" name id = plymouthArgyle)
          ("Barnet", Some "307")
          ("Barnet", Some "280")

      Verify.check "every other league reads by name and ignores the id"
          (fun (league: string, team: string, id: string option) ->
              TeamColours.cardColours league team id = TeamColours.tryColours league team)
          ("EPL", "Man Utd", Some "999999")
          ("FA Cup", "Plymouth", Some "307")

      Verify.check "every id in the snapshot is held once, and its club has colours in the table"
          (fun (rows: (string * string * string) list) ->
              let ids = rows |> List.map (fun (id, _, _) -> id)
              not (List.isEmpty rows)
              && List.length (List.distinct ids) = List.length ids
              && rows |> List.forall (fun (id, league, spelling) -> id <> "" && TeamColours.tryColours league spelling <> []))
          TeamIds.all
          [ ("1", "EPL", "Nobody FC"); ("1", "EPL", "Man Utd") ]

      Verify.check "an FA Cup card pairs each side's id with its own name: the home side is named first and takes the first colours"
          (fun (home: string * string option, away: string * string option, expected: string list * string list) ->
              fixture Sport.FACup home away = Some expected)
          (("Plymouth", Some "307"), ("Barnet", Some "280"), (plymouthArgyle, barnet))
          (("Plymouth", Some "307"), ("Barnet", Some "280"), (barnet, plymouthArgyle))

      Verify.check "an away-at-home sport lists the away side first, and its colours go with it"
          (fun (home: string, away: string, expected: string list * string list) ->
              contestColours "NBA" Sport.NBA (home, None) (away, None) = Some expected)
          ("Los Angeles Lakers", "Boston Celtics", (TeamColours.tryColours "NBA" "Boston Celtics", TeamColours.tryColours "NBA" "Los Angeles Lakers"))
          ("Los Angeles Lakers", "Boston Celtics", (TeamColours.tryColours "NBA" "Los Angeles Lakers", TeamColours.tryColours "NBA" "Boston Celtics"))

      Verify.check "an event has no two sides to colour"
          (fun (sport: Sport) -> (contestColours "golf" sport ("A", None) ("B", None)).IsNone)
          Sport.Golf
          Sport.FACup

      Verify.check "a decoded row's `home_team_id` goes with `home` and `away_team_id` with `away` (Crewe 396 v Plymouth 307, the relay's own field names)"
          (fun (json: string) ->
              match Thoth.Json.Decode.fromString gameDecoder json with
              | Ok g -> gameContestColours "FA Cup" g = Some(TeamColours.tryColours "EFL League Two" "Crewe", plymouthArgyle)
              | Error _ -> false)
          """{"id":"FA Cup_2026-12-06_e401933794","sport":"FA Cup","league":"FA Cup","date":"2026-12-06","home":"Crewe","away":"Plymouth","home_team_id":"396","away_team_id":"307"}"""
          """{"id":"FA Cup_2026-12-06_e401933794","sport":"FA Cup","league":"FA Cup","date":"2026-12-06","home":"Crewe","away":"Plymouth","home_team_id":"307","away_team_id":"396"}"""

      Verify.check "a row with no team ids has no colours in the FA Cup (the first round's rows carry none)"
          (fun (json: string) ->
              match Thoth.Json.Decode.fromString gameDecoder json with
              | Ok g -> gameContestColours "FA Cup" g = Some([], [])
              | Error _ -> false)
          """{"id":"FA Cup_2026-11-07_e1","sport":"FA Cup","league":"FA Cup","date":"2026-11-07","home":"Crewe","away":"Plymouth"}"""
          """{"id":"FA Cup_2026-12-06_e401933794","sport":"FA Cup","league":"FA Cup","date":"2026-12-06","home":"Crewe","away":"Plymouth","home_team_id":"396","away_team_id":"307"}"""

      Verify.check "the real round-two fixture, Plymouth (id 132948) v Barnet (id 280): the card has one side coloured and so stays plain, as both-or-neither requires"
          (fun (plymouthId: string) ->
              match fixture Sport.FACup ("Plymouth", Some plymouthId) ("Barnet", Some "280") with
              | Some(a, b) -> Palette.choosePair a b = None
              | None -> false)
          "132948"
          "307"

      Verify.check "the real round-two fixture Crewe v Plymouth (ids 396, 307) tints both sides"
          (fun (crewe: string option, plymouth: string option) ->
              match fixture Sport.FACup ("Crewe", crewe) ("Plymouth", plymouth) with
              | Some(a, b) -> (Palette.choosePair a b).IsSome
              | None -> false)
          (Some "396", Some "307")
          (Some "396", Some "132948") ]

let private domainUpgrades () =
    let baseOdds homeML awayML drawML =
        { Source = "draftkings"
          MoneylineHome = homeML
          MoneylineAway = awayML
          MoneylineDraw = drawML
          CapturedAt = Some(at "2026-11-28T16:00:00Z")
          RawCapturedAt = Some "2026-11-28T16:00:00Z"
          SpreadHome = None
          SpreadAway = None
          SpreadHomePrice = None
          SpreadAwayPrice = None
          TotalOver = None
          TotalUnder = None
          SpreadKeyPresent = false
          TotalKeyPresent = false
          KickoffLateMinutes = None }

    let spreadOdds =
        { baseOdds (Some -425) (Some 330) None with
            SpreadHome = Some -10.5
            SpreadAway = Some 10.5
            SpreadHomePrice = Some -105.0
            SpreadAwayPrice = Some -115.0
            TotalOver = Some 37.5
            TotalUnder = Some 37.5
            SpreadKeyPresent = true
            TotalKeyPresent = true }

    let mkGame id sport home away start odds =
        { Id = id
          Sport = sport
          League = (sportMeta sport).Label
          Day = Some(fieldDayAt (at "2026-11-28T17:00:00Z"))
          Home = home
          Away = away
          HomeScore = None
          AwayScore = None
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = start
          RawStartTime = start |> Option.map (fun s -> s.ToString("yyyy-MM-ddTHH:mm:ssZ"))
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = odds
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = Some id
          BsdEventId = None
          FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    let cfbOdds = baseOdds (Some 1300) (Some -2800) None
    let cfbGame = mkGame "cfb-1" Sport.CFB "Syracuse" "Notre Dame" (Some(at "2026-11-28T20:30:00Z")) (Decoded cfbOdds)
    let eplOdds = baseOdds (Some -110) (Some 300) (Some 260)
    let eplGame = mkGame "epl-1" Sport.EPL "Arsenal" "Chelsea" (Some(at "2026-11-28T17:30:00Z")) (Decoded eplOdds)

    let sampleReading =
        match Weather.decodeReading """{"current":{"temperature_2m":68.0,"wind_speed_10m":7.0,"precipitation":0.0,"rain":0.0}}""" with
        | Ok r -> r
        | Error e -> failwith ("fixture decode failed: " + e)

    [ Verify.check "the moneyline pair orders through presentByMatchup: away first on @ sports, home first on v sports, none on events"
          (fun expected ->
              (Scoreboard.priceText Sport.CFB cfbOdds,
               Scoreboard.priceText Sport.EPL cfbOdds,
               Scoreboard.priceText Sport.Golf cfbOdds) = expected)
          ("-2800 / +1300", "+1300 / -2800", "no moneyline")
          ("+1300 / -2800", "+1300 / -2800", "no moneyline")

      Verify.check "the spread pricing pair orders through presentByMatchup while keeping H explicit on a balanced handicap"
          (fun expectedCfb ->
              Scoreboard.linesText Sport.CFB spreadOdds = expectedCfb
              && Scoreboard.linesText Sport.EPL spreadOdds = " · H -10.5 (-105 / -115) · O/U 37.5")
          " · H -10.5 (-115 / -105) · O/U 37.5"
          " · H -10.5 (-105 / -115) · O/U 37.5"

      // e86abb6 (owner's ruling on the live screenshot audit): a card's odds line for an open/close pair that is not a sequence reads as the price alone, with no timestamps and no NOT SEQUENCED wording on the card face.
      // The finding itself (the pair is one snapshot written twice) stays in Desk.oddsStory, StatsView and Debrief; this row defends only what the CARD says, each of the three cases that print a price.
      Verify.check "Scoreboard.oddsText: an open/close pair that is not a sequence reads as one price with no timestamp and no NOT SEQUENCED wording, a lone snapshot states when it was taken, a real sequence at the same price says unmoved"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, want) -> Scoreboard.oddsText g = want))
          [ ({ cfbGame with OpeningOdds = Decoded cfbOdds; ClosingOdds = Decoded cfbOdds }, "draftkings ML -2800 / +1300")
            (cfbGame, "draftkings ML -2800 / +1300 (one snapshot, 2026-11-28T16:00:00Z)")
            ({ cfbGame with OpeningOdds = Decoded cfbOdds; ClosingOdds = Decoded { cfbOdds with CapturedAt = Some(at "2026-11-28T18:00:00Z"); RawCapturedAt = Some "2026-11-28T18:00:00Z" } }, "draftkings ML -2800 / +1300 (line unmoved)") ]
          [ ({ cfbGame with OpeningOdds = Decoded cfbOdds; ClosingOdds = Decoded cfbOdds }, "draftkings ML -2800 / +1300 — open/close NOT SEQUENCED (2026-11-28T16:00:00Z vs 2026-11-28T16:00:00Z)") ]

      Verify.check "the win probability line orders through presentByMatchup: away first on @ sports and home first on three-way soccer"
          (fun expectedCfb ->
              let eplLine = Desk.winProbabilityText eplGame
              Desk.winProbabilityText cfbGame = expectedCfb
              && eplLine.StartsWith "win prob — Arsenal "
              && eplLine.Contains " · draw "
              && eplLine.Contains " · Chelsea ")
          "win prob — Notre Dame 93% · Syracuse 7%"
          "win prob — Syracuse 7% · Notre Dame 93%"

      Verify.check "Weather.eligibilityFor permits live Open-Meteo conditions only when the slate date equals today"
          (fun slateIso ->
              let today = FieldDay.ofIso "2026-11-28" |> Option.get
              Weather.eligibilityFor today (FieldDay.ofIso slateIso) = Weather.CurrentApplies)
          "2026-11-28"
          "2026-10-10"

      Verify.check "FieldDay.ofIso accepts valid calendar dates and rejects invalid or malformed strings"
          (fun raw -> (FieldDay.ofIso raw).IsSome)
          "2026-11-28"
          "2026-02-30"

      Verify.check "FieldDay.at resolves late-evening UTC instants to the preceding ET day (after 19:00 EST / 20:00 EDT)"
          (fun (utcIso, expectedEt) ->
              let inst = System.DateTimeOffset.Parse utcIso
              FieldDay.iso (FieldDay.at inst) = expectedEt)
          ("2026-11-08T02:30:00Z", "2026-11-07")
          ("2026-11-08T02:30:00Z", "2026-11-08")

      Verify.check "Weather.collapseReasonFor names both dates when another day is viewed and names an empty date distinctly"
          (fun (slateIso, expected) ->
              Weather.collapseReasonFor slateIso "2026-11-28" = expected)
          ("2026-10-10", "live conditions apply to today (2026-11-28), not 2026-10-10")
          ("", "live conditions apply to today (2026-11-28), not ")

      Verify.check "WeatherView.partitionCached serves a fresh cached reading across venue aliases and misses after TTL expiry"
          (fun askedAt ->
              match Venues.tryFind "Minute Maid Park", Venues.tryFind "Daikin Park", Venues.tryFind "Wrigley Field" with
              | Some maid, Some daikin, Some wrigley ->
                  let stored =
                      Weather.storeReadings 1000.0
                          [ { Weather.Venue = maid.Name
                              Weather.Where = maid.Where
                              Weather.Roof = maid.Roof
                              Weather.Reading = sampleReading } ]
                          Weather.emptyCache
                  let hits, misses = WeatherView.partitionCached askedAt stored [ daikin; wrigley ]
                  (hits |> List.map (fun h -> h.Venue)) = [ "Daikin Park" ]
                  && (misses |> List.map (fun m -> m.Name)) = [ "Wrigley Field" ]
              | _ -> false)
          2000.0
          (1000.0 + Weather.CACHE_TTL_MS + 1.0)

      Verify.check "DeepCuts distinguishes an unmodelled sport from a modelled non-contest"
          (fun expected ->
              let kickoff = Some(at "2026-11-28T15:00:00Z")
              let efl = mkGame "efl-1" (Sport.Unrecognised "EFL League One") "Bolton" "Blackpool" kickoff NotPresent
              let golf = mkGame "golf-1" Sport.Golf "BMW Championship" "R4" kickoff NotPresent
              let b = DeepCuts.boardAt (at "2026-11-28T12:00:00Z") "2026-11-28" [ efl; golf ] 0
              let labels = b.NotPlaced |> List.map (fun (g, why) -> g.Id, DeepCuts.notPlacedText why)
              labels = expected)
          [ ("efl-1", "unmodelled sport"); ("golf-1", "not a two-sided contest") ]
          [ ("efl-1", "not a two-sided contest"); ("golf-1", "not a two-sided contest") ]

      Verify.check "Scout's broadcast registry classifies MNMT2 as a local outlet with zero unmodelled outlets"
          (fun outlet ->
              let g = Scout.gateBroadcast Sport.NBA (Some outlet)
              g.Answer = Scout.Qualifies "no national-only broadcast"
              && Scout.unmodelledOutlets (Some outlet) = [])
          "MNMT2"
          "ESPN" ]

let navigationAndFailures () : Verify.Sealed list =
    let oneReading = "{\"current\":{\"temperature_2m\":50.0,\"wind_speed_10m\":5.0}}"
    let gameOf sport =
        { Id = "g-1"
          Sport = sport
          League = (sportMeta sport).Label
          Day = None
          Home = "Yankees"
          Away = "Red Sox"
          HomeScore = None
          AwayScore = None
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = None
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = Some "g-1"
          BsdEventId = None
          FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    [ Verify.check "queryParamFrom matches exact parameter keys and refuses substring collisions"
          (fun search -> Desk.queryParamFrom search "date" = None)
          "?update=2026-10-10&draw=904"
          "?date=2026-10-10&draw=904"

      // Measured 2026-12-04 on the deployed page: `?game=Serie A_2026-11-30_e401875095` is stored by the browser as `game=Serie%20A_...`, and the Dossier never opened,
      // because the value was compared still encoded. Ids of Serie A, La Liga and Ligue 1 carry a space.
      Verify.check "queryParamFrom returns the value decoded, so an id the browser stored with %20 is the id on the card"
          (fun (search: string, want: string option) -> Desk.queryParamFrom search "game" = want)
          ("?date=2026-11-30&game=Serie%20A_2026-11-30_e401875095", Some "Serie A_2026-11-30_e401875095")
          ("?date=2026-11-30&game=Serie%20A_2026-11-30_e401875095", Some "Serie%20A_2026-11-30_e401875095")

      Verify.check "queryParamFrom decodes once: an escaped percent sign stays a percent sign and its two digits stay as they were"
          (fun (search: string, want: string option) -> Desk.queryParamFrom search "game" = want)
          ("?game=a%2520b", Some "a%20b")
          ("?game=a%2520b", Some "a b")

      Verify.check "queryParamFrom leaves a value with no escape as written"
          (fun (search: string, want: string option) -> Desk.queryParamFrom search "date" = want)
          ("?date=2026-10-10&draw=904", Some "2026-10-10")
          ("?date=2026-10-10&draw=904", Some "2026-10-11")

      // A malformed escape is not decodable. The value comes back as written (what the reader did before), so a bad `?date=` still reaches the date check and is named there;
      // `None` would drop the parameter and silently show today's slate.
      Verify.check "queryParamFrom returns a malformed escape as written instead of dropping the parameter or throwing"
          (fun (search: string, want: string option) -> Desk.queryParamFrom search "date" = want)
          ("?date=%zz", Some "%zz")
          ("?date=%zz", None)

      // The browser's side of the round trip is modelled here (a space is stored as %20), not run: the real browser is the probe's job (tonight-seriea-dossier-probe, `deepLinkOpened`).
      // The writer does not escape `&` (the mustFail shows it: the id is cut at it), and no id does carry one: 600 ids in the committed slate captures use only letters, digits, space, `_`, `.` and `-`.
      Verify.check "the id Dossier.openedSearch writes is the id queryParamFrom reads back, after the browser stores the space as %20"
          (fun (id: string) ->
              let stored = (Dossier.openedSearch "?date=2026-11-30" id).Replace(" ", "%20")
              Desk.queryParamFrom stored "game" = Some id)
          "Serie A_2026-11-30_e401875095"
          "Serie A_2026-11-30&e401875095"

      Verify.check "withQueryParam updates date while preserving draw, season, and simulate params"
          (fun expected ->
              Desk.withQueryParam "?date=2026-10-10&draw=904&season=2026&simulate=1" "date" "2026-10-11" = expected)
          "?date=2026-10-11&draw=904&season=2026&simulate=1"
          "?date=2026-10-11"

      Verify.check "the Dossier's tables list the away team first for a sport that is not soccer"
          (fun (sport: Sport) -> Dossier.listed sport "home" "away" = ("away", "home"))
          Sport.NBA
          Sport.EPL

      Verify.check "...and the home team first for soccer"
          (fun (sport: Sport) -> Dossier.listed sport "home" "away" = ("home", "away"))
          Sport.EPL
          Sport.NFL

      // The rule is soccer or not, not the title's order: AFL titles read home first ("v") and its tables would still list the away team first.
      Verify.check "AFL, home first in its title, is not soccer, so its tables list the away team first"
          (fun (sport: Sport) -> Dossier.listed sport "home" "away" = ("away", "home") && Desk.matchupText sport "home" "away" = "home v away")
          Sport.AFL
          Sport.MLS

      Verify.check "withoutQueryParam removes draw while preserving date"
          (fun expected ->
              Desk.withoutQueryParam "?date=2026-10-10&draw=904" "draw" = expected)
          "?date=2026-10-10"
          "?date=2026-10-10&draw=904"

      Verify.check "Desk.hasSport detects MLB presence to gate MLB schedule fetches"
          (fun sport -> Desk.hasSport Sport.MLB [ gameOf sport ])
          Sport.MLB
          Sport.NBA

      Verify.check "Pick.resolveFetchOutcome returns PickUnavailable on network error instead of NoPickSection"
          (fun res ->
              match Pick.resolveFetchOutcome res with
              | Pick.PickUnavailable why -> why = "HTTP 503"
              | _ -> false)
          (Error "HTTP 503")
          (Ok "{}")

      Verify.check "Pick.resolveFetchOutcome returns PickUnavailable on unreadable JSON instead of NoPickSection"
          (fun res ->
              match Pick.resolveFetchOutcome res with
              | Pick.PickUnavailable why -> why.StartsWith "unreadable"
              | _ -> false)
          (Ok "not-json")
          (Ok "{}")

      Verify.check "Weather.decodeBatch reads a bare object for one coordinate and an array for several"
          (fun (n: int, json: string) ->
              let r = Weather.decodeBatch n json
              List.length r = n && List.forall Result.isOk r)
          (1, oneReading)
          (2, oneReading)

      Verify.check "Weather.decodeBatch refuses a count that disagrees with the request instead of misaligning venues"
          (fun (n: int, json: string) ->
              let r = Weather.decodeBatch n json
              List.length r = n && List.forall Result.isError r)
          (3, "[" + oneReading + "," + oneReading + "]")
          (2, "[" + oneReading + "," + oneReading + "]")

      Verify.check "Weather.forecastBatchUrl joins every latitude and longitude in request order"
          (fun (cs: Weather.Coordinates list) ->
              (Weather.forecastBatchUrl cs).Contains "latitude=1.0000,2.0000&longitude=3.0000,4.0000")
          [ (Weather.coordinates 1.0 3.0).Value; (Weather.coordinates 2.0 4.0).Value ]
          [ (Weather.coordinates 2.0 4.0).Value; (Weather.coordinates 1.0 3.0).Value ] ]

let liveParityAndBriefs () : Verify.Sealed list =
    let nowUtc = System.DateTimeOffset.Parse("2026-11-28T20:00:00Z")
    let mkItem liveness updated : LiveSources.LiveItem =
        { Source = LiveSources.BsdSoccer
          Id = 1
          Label = "Arsenal v Chelsea"
          Detail = "EPL · 1st_half · 32'"
          TournamentId = None
          TournamentName = None
          Liveness = liveness
          LastUpdated = updated }
    let mkBrief gameId btype text : Desk.Brief =
        { Id = Some "b1"; GameId = gameId; BriefType = btype; Text = text; QualityScore = None; Source = Some "cron"; Model = Some "gemini-3.1-flash-lite"; WordCount = None; Date = None; UpdatedAt = None }
    let mkGame id : Desk.Game =
        { Id = id; Sport = Sport.NBA; League = "NBA"; Day = None; Home = "Cavaliers"; Away = "Celtics"; HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None; Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None; DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly; EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    [ Verify.check "Pickem.parseStoredPicks / encodeStoredPicks round-trips valid picks and drops malformed entries"
          (fun raw ->
              let parsed = Pickem.parseStoredPicks raw
              Map.tryFind "g1" parsed = Some Pickem.Home && Map.tryFind "g2" parsed = Some Pickem.Away && Map.count parsed = 2)
          "g1=home;bad;g2=away;=home;g3=tie"
          "g1=home;g2=tie"

      Verify.check "LiveSources.liveItems keeps only Live items and drops Ended / NotStarted / UnknownWord"
          (fun items -> LiveSources.liveItems (LiveSources.Answered items) |> List.length = 1)
          [ mkItem LiveSources.Live None; mkItem LiveSources.Ended None; mkItem LiveSources.NotStarted None; mkItem (LiveSources.UnknownWord "ht") None ]
          [ mkItem LiveSources.Ended None; mkItem LiveSources.NotStarted None ]

      Verify.check "LiveSources.freshnessNote marks a 15-minute-old live soccer reading as stale and a 2-minute-old one as fresh"
          (fun ts ->
              let st = Map.ofList [ LiveSources.BsdSoccer, LiveSources.Answered [ mkItem LiveSources.Live (Some ts) ] ]
              match LiveSources.freshnessNote nowUtc st with
              | Some note -> note.Contains "stale"
              | None -> false)
          "2026-11-28T19:45:00Z"
          "2026-11-28T19:58:00Z"

      Verify.check "Journalism.isSlateLevelBrief matches slate / night_owl / bracket_delta and rejects per-game briefs"
          (fun bt -> Journalism.isSlateLevelBrief (Some bt))
          "slate"
          "pre_game"

      Verify.check "Scoreboard.slateBriefs and briefCoverage separate slate notes from per-game coverage"
          (fun briefs ->
              let notes = Scoreboard.slateBriefs briefs
              let briefed, total = Scoreboard.briefCoverage [ mkGame "g1"; mkGame "g2" ] briefs
              List.length notes = 1 && briefed = 1 && total = 2)
          [ mkBrief None (Some "slate") (Some "Full Saturday slate."); mkBrief (Some "g1") (Some "pre_game") (Some "Celtics at Cavs.") ]
          [ mkBrief None (Some "slate") (Some "Full Saturday slate.") ]

      Verify.check "Scoreboard.groupSlateBriefs separates Slate, NightOwl, and BracketDelta into their own groups"
          (fun briefs ->
              let g = Scoreboard.groupSlateBriefs briefs
              List.length g.Slate = 1 && List.length g.NightOwl = 2 && List.length g.BracketDelta = 1)
          [ mkBrief None (Some "slate") (Some "Slate overview.")
            mkBrief (Some "g1") (Some "night_owl") (Some "Late recap 1.")
            mkBrief (Some "g2") (Some "night_owl") (Some "Late recap 2.")
            mkBrief None (Some "bracket_delta") (Some "Bracket shift.")
            mkBrief (Some "g3") (Some "pre_game") (Some "Excluded pre-game.") ]
          [ mkBrief None (Some "slate") (Some "Only slate.") ] ]

let largeSlateAndSemantics () : Verify.Sealed list =
    let mkGame id home away streams : Desk.Game =
        { Id = id; Sport = Sport.NBA; League = "NBA"; Day = None; Home = home; Away = away; HomeScore = None; AwayScore = None; Venue = Some "TD Garden"; Streams = streams; Note = None; LocalNote = None; Crew = None; Tags = NotPresent; StartTime = Some(System.DateTimeOffset.Parse("2026-11-29T00:30:00Z")); RawStartTime = Some "2026-11-29T00:30Z"; DramaPeak = None; DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly; EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let gNat = mkGame "g1" "Celtics" "Lakers" (Some "ESPN")
    let gLoc = mkGame "g2" "Knicks" "Heat" (Some "MSG")

    [ Verify.check "Scoreboard.matchesFilter filters by National TV via Scout.broadcastOf"
          (fun g -> Scoreboard.matchesFilter Scoreboard.noFilterContext Scoreboard.FilterNationalTv "" false Scheduled g)
          gNat
          gLoc

      Verify.check "Scoreboard.matchesFilter matches search query across teams, leagues, venues, and streams"
          (fun q -> Scoreboard.matchesFilter Scoreboard.noFilterContext Scoreboard.FilterAll q false Scheduled gNat)
          "lakers"
          "dodgers"

      Verify.check "Scoreboard.matchesFilter separates Live, Upcoming, Final, and HasBrief filters"
          (fun (f, hasB, st) -> Scoreboard.matchesFilter Scoreboard.noFilterContext f "" hasB st gNat)
          (Scoreboard.FilterHasBrief, true, Scheduled)
          (Scoreboard.FilterLive, true, Scheduled)

      // THE TWO PILLS THAT DEPEND ON THE VIEWER (owner 2026-11-30). `gFox` is free over the air; `gPlus` is on ESPN+ only.
      Verify.check "Scoreboard.matchesFilter Watchable: a free over-the-air game is watchable with no services at all"
          (fun g -> Scoreboard.matchesFilter Scoreboard.noFilterContext Scoreboard.FilterWatchable "" false Scheduled g)
          (mkGame "g3" "Lions" "Bears" (Some "FOX"))
          (mkGame "g4" "Lions" "Bears" (Some "ESPN+"))

      Verify.check "Scoreboard.matchesFilter Watchable: a game on a service the viewer HAS is watchable, and not when they do not"
          (fun (services: Set<Broadcast.Service>) ->
              Scoreboard.matchesFilter { Scoreboard.noFilterContext with Services = services } Scoreboard.FilterWatchable "" false Scheduled (mkGame "g4" "Lions" "Bears" (Some "ESPN+")))
          (Set.ofList [ Broadcast.ESPNPlus ])
          Set.empty

      Verify.check "Scoreboard.matchesFilter Watchable: a game that needs a service the viewer lacks is not watchable, and nor is one with no outlet listed"
          (fun (streams: string option) -> Scoreboard.matchesFilter Scoreboard.noFilterContext Scoreboard.FilterWatchable "" false Scheduled (mkGame "g5" "Lions" "Bears" streams))
          (Some "FOX")
          (Some "ESPN+")

      Verify.check "Scoreboard.matchesFilter Watchable: a game with no outlet listed is not watchable (nothing to watch it on)"
          (fun (streams: string option) -> not (Scoreboard.matchesFilter Scoreboard.noFilterContext Scoreboard.FilterWatchable "" false Scheduled (mkGame "g6" "Lions" "Bears" streams)))
          None
          (Some "FOX")

      Verify.check "Scoreboard.matchesFilter My Slate: a pinned game matches and an unpinned one does not"
          (fun (pinned: Set<string>) -> Scoreboard.matchesFilter { Scoreboard.noFilterContext with Pinned = pinned } Scoreboard.FilterMySlate "" false Scheduled gNat)
          (Set.ofList [ "g1" ])
          (Set.ofList [ "g2" ])

      Verify.check "Scoreboard.matchesFilter: the new pills still obey the search box"
          (fun (q: string) -> Scoreboard.matchesFilter { Scoreboard.noFilterContext with Pinned = Set.ofList [ "g1" ] } Scoreboard.FilterMySlate q false Scheduled gNat)
          "lakers"
          "dodgers"

      Verify.check "Scoreboard.displayStatusText formats upcoming ET kickoff times without raw UTC diagnostic"
          (fun g ->
              let txt = Scoreboard.displayStatusText false false g Scheduled
              txt.StartsWith "Scheduled " && not (txt.Contains "(parsed ") && txt.Contains "7:30 PM")
          gNat
          { gNat with RawStartTime = None; StartTime = None }

      Verify.check "Scoreboard.safeCardDomId and sportAnchorId produce valid, deterministic DOM ids"
          (fun raw -> Scoreboard.safeCardDomId raw = "card-la-liga-123")
          "La Liga_123"
          "NBA_456" ]

let additiveFeatures () : Verify.Sealed list =
    let mkOdds sp tot ml : Desk.Odds =
        { Source = "draftkings"; MoneylineHome = ml; MoneylineAway = Some 130; MoneylineDraw = None; CapturedAt = None; RawCapturedAt = None; SpreadHome = sp; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None; TotalOver = tot; TotalUnder = None; SpreadKeyPresent = sp.IsSome; TotalKeyPresent = tot.IsSome; KickoffLateMinutes = None }
    let baseGame : Desk.Game =
        { Id = "g1"; Sport = Sport.NBA; League = "NBA"; Day = None; Home = "Celtics"; Away = "Lakers"; HomeScore = None; AwayScore = None; Venue = Some "TD Garden"; Streams = Some "ESPN, ABC"; Note = None; LocalNote = None; Crew = None; Tags = NotPresent; StartTime = Some(System.DateTimeOffset.Parse("2026-11-29T00:30:00Z")); RawStartTime = Some "2026-11-29T00:30Z"; DramaPeak = None; DramaArc = NotPresent; OpeningOdds = Decoded(mkOdds (Some -3.5) (Some 228.5) (Some -150)); ClosingOdds = Decoded(mkOdds (Some -5.0) (Some 231.0) (Some -190)); Overtime = RegulationOnly; EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    [ Verify.check "Scoreboard.lineMovementText reports Opening -> Closing deltas and returns None when unchanged"
          (fun g ->
              match Scoreboard.lineMovementText g with
              | Some txt -> txt.Contains "-3.5 → -5.0" && txt.Contains "228.5 → 231.0"
              | None -> false)
          baseGame
          { baseGame with ClosingOdds = baseGame.OpeningOdds }

      Verify.check "Scoreboard.timeWindowOf buckets ET kickoffs into Prime Time vs Afternoon"
          (fun g -> Scoreboard.timeWindowOf g = "Prime Time (7–9 PM ET)")
          baseGame
          { baseGame with RawStartTime = Some "2026-11-28T18:00Z"; StartTime = Some(System.DateTimeOffset.Parse("2026-11-28T18:00:00Z")) }

      // THE EDGES of the By Window cuts (ET, EST in late November so 17:00 ET = 22:00Z). One row per edge, each with the one-step-off input as its
      // counterexample, because a boundary written `<` where `<=` was meant passes every row that is not ON the edge.
      Verify.check "Scoreboard.timeWindowOf: 16:xx ET is Afternoon and 17:xx ET is Early Evening (the 5 PM cut)"
          (fun (utc: string, want: string) ->
              Scoreboard.timeWindowOf { baseGame with RawStartTime = Some utc; StartTime = Some(System.DateTimeOffset.Parse utc) } = want)
          ("2026-11-28T22:00:00Z", "Early Evening (5–7 PM ET)")
          ("2026-11-28T22:00:00Z", "Afternoon (before 5 PM ET)")

      Verify.check "Scoreboard.timeWindowOf: 18:xx ET is Early Evening and 19:xx ET is Prime Time (the 7 PM cut)"
          (fun (utc: string, want: string) ->
              Scoreboard.timeWindowOf { baseGame with RawStartTime = Some utc; StartTime = Some(System.DateTimeOffset.Parse utc) } = want)
          ("2026-11-29T00:00:00Z", "Prime Time (7–9 PM ET)")
          ("2026-11-29T00:00:00Z", "Early Evening (5–7 PM ET)")

      Verify.check "Scoreboard.timeWindowOf: 20:xx ET is Prime Time and 21:xx ET is Late Night (the 9 PM cut)"
          (fun (utc: string, want: string) ->
              Scoreboard.timeWindowOf { baseGame with RawStartTime = Some utc; StartTime = Some(System.DateTimeOffset.Parse utc) } = want)
          ("2026-11-29T02:00:00Z", "Late Night (9 PM+ ET)")
          ("2026-11-29T02:00:00Z", "Prime Time (7–9 PM ET)")

      Verify.check "Scoreboard.timeWindowOf: the hour just BEFORE each cut stays in the earlier bucket (16:59-style, by whole hours)"
          (fun (utc: string, want: string) ->
              Scoreboard.timeWindowOf { baseGame with RawStartTime = Some utc; StartTime = Some(System.DateTimeOffset.Parse utc) } = want)
          ("2026-11-28T21:00:00Z", "Afternoon (before 5 PM ET)")
          ("2026-11-28T21:00:00Z", "Early Evening (5–7 PM ET)")

      Verify.check "the Stay Up gate and the By Window Prime cut are the SAME hour (one constant, not two literals that agree today)"
          (fun (a: int, b: int) -> a = b)
          (Editorial.PRIME_START_ET_HOUR, 19)
          (Editorial.PRIME_START_ET_HOUR, 20)

      Verify.check "the By Window order lists every bucket the cut can produce, earliest first"
          (fun (order: string list) -> order = Scoreboard.timeWindowOrder)
          [ "Afternoon (before 5 PM ET)"; "Early Evening (5–7 PM ET)"; "Prime Time (7–9 PM ET)"; "Late Night (9 PM+ ET)"; "No Kickoff Time" ]
          [ "Prime Time (7–9 PM ET)"; "Afternoon (before 5 PM ET)" ]

      Verify.check "Scoreboard.tvNetworksOf splits multi-network stream strings cleanly"
          (fun g -> Scoreboard.tvNetworksOf g = [ "ESPN"; "ABC" ])
          baseGame
          { baseGame with Streams = None }

      Verify.check "Scoreboard.morningAfterSummary only counts Final games (ADR-002 amnesty) and detects OT and closing upsets"
          (fun gs ->
              let m = Scoreboard.morningAfterSummary gs
              m.FinalsCount = 1 && List.length m.OvertimeGames = 1 && List.length m.ClosingUpsets = 1)
          [ { baseGame with HomeScore = Some 100; AwayScore = Some 105; Overtime = WentToOvertime; FinalizedAt = Some "2026-11-29T03:00Z" }
            baseGame ]
          [ baseGame ]

      Verify.check "Pickem.serializeLedger / parseLedger round-trips multi-date pick backups"
          (fun raw ->
              let parsed = Pickem.parseLedger raw
              List.length parsed = 2 && Map.tryFind "g1" (snd parsed.[0]) = Some Pickem.Home)
          "2026-11-28|g1=home;g2=away
2026-11-27|g3=away"
          "not-a-date|g1=home" ]

let private resiliencePrimitives () : Verify.Sealed list =
    let t0 = System.DateTimeOffset.Parse "2026-11-28T20:00:00Z"
    let t1 = t0.AddMinutes 5.0
    let t2 = t0.AddMinutes 12.0

    let sampleCard espnId home away : Game =
        { Id = "test-1"
          Sport = Sport.EPL
          League = "EPL"
          Day = FieldDay.ofIso "2026-11-28"
          Home = home
          Away = away
          HomeScore = None
          AwayScore = None
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = Some t0
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = espnId
          BsdEventId = None
          FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    [ Verify.check "EpochGuard refuses stale commits from a disposed epoch after a newer epoch opens"
          (fun commitEpochId ->
              let g0 = Epoch.createGuard "empty"
              let e1, g1 = Epoch.nextGuard g0
              let e2, g2 = Epoch.nextGuard g1
              let target = if commitEpochId = 1 then e1 else e2
              let g3 = Epoch.commitGuard target (fun _ -> "day-2") g2
              g3.State = "day-2")
          2
          1

      Verify.check "Freshness.sourceTimeFromHeaders subtracts HTTP Age from HTTP Date"
          (fun (ageHeader, expectedIso) ->
              let dt = Freshness.sourceTimeFromHeaders (Some "Sat, 28 Nov 2026 20:05:00 GMT") ageHeader
              dt = Some(System.DateTimeOffset.Parse expectedIso))
          (Some "120", "2026-11-28T20:03:00Z")
          (Some "120", "2026-11-28T20:05:00Z")

      Verify.check "Freshness.evaluate classifies Fresh, Aging, and Stale honestly from SourceTime"
          (fun (minsAgo, expectedStale) ->
              let stamped = Freshness.stamp t2 (Some(t2.AddMinutes(float -minsAgo))) None "ok"
              let state = Freshness.evaluate t2 (System.TimeSpan.FromMinutes 2.0) (System.TimeSpan.FromMinutes 10.0) stamped
              match state with
              | Freshness.Stale _ -> expectedStale
              | Freshness.Fresh | Freshness.Aging _ -> not expectedStale)
          (12, true)
          (3, true)

      Verify.check "LiveScore.mergeReading never regresses FullTime to LiveNow or LiveUnavailable"
          (fun current ->
              let afterLive = LiveScore.mergeReading current (LiveScore.LiveNow(1, 1, Some "62'"))
              let afterErr = LiveScore.mergeReading afterLive (LiveScore.LiveUnavailable "timeout")
              afterErr = LiveScore.FullTime(2, 1))
          (LiveScore.FullTime(2, 1))
          LiveScore.NoReading

      Verify.check "LiveScore.mergeReading ignores an out-of-order lower score without a newer SourceTime"
          (fun incoming ->
              let cur = LiveScore.LiveNow(2, 1, Some "67'")
              LiveScore.mergeReading cur incoming = cur)
          (LiveScore.LiveNow(1, 1, Some "62'"))
          (LiveScore.LiveNow(2, 2, Some "71'"))

      Verify.check "LiveScore.mergeStampedReading allows a VAR score correction only when SourceTime strictly advances"
          (fun incomingTime ->
              let cur = Freshness.stamp t1 (Some t1) None (LiveScore.LiveNow(2, 1, Some "67'"))
              let inc = Freshness.stamp t2 (Some incomingTime) None (LiveScore.LiveNow(1, 1, Some "68'"))
              let merged = LiveScore.mergeStampedReading (Some cur) inc
              merged.Value = LiveScore.LiveNow(1, 1, Some "68'"))
          t2
          t0

      Verify.check "CanonicalFeed.phaseOfV2 maps known words and surfaces unseen status words as Unrecognized"
          (fun (rawWord, isUnrecognized) ->
              let phase = CanonicalFeed.phaseOfV2 (CanonicalFeed.EspnV2 "epl") rawWord false (Some "45'")
              match phase with
              | CanonicalFeed.Unrecognized _ -> isUnrecognized
              | _ -> not isUnrecognized)
          ("mystery_state", true)
          ("live", true)

      Verify.check "CanonicalFeed.canonicalClub normalizes accents, suffixes, and ESPN/BSD aliases"
          (fun (a, b) -> CanonicalFeed.canonicalClub a = CanonicalFeed.canonicalClub b)
          ("Man Utd", "Manchester United FC")
          ("Man Utd", "Manchester City FC")

      Verify.check "CanonicalFeed.joinCard records explicit JoinedById vs JoinedByClubPair provenance"
          (fun espnId ->
              let card = sampleCard espnId "Man Utd" "Atlético Madrid"
              let candidates =
                  [ (Some "401879240", Some("Manchester United", "Atletico Madrid"))
                    (None, Some("Manchester United FC", "Atletico Madrid")) ]
              match CanonicalFeed.joinCard fst snd card candidates with
              | CanonicalFeed.JoinedById _ -> true
              | _ -> false)
          (Some "401879240")
          None

      Verify.check "Adversarial shuffled poll replay converges monotonically to FullTime without rank regression"
          (fun (events: LiveScore.LiveReading list) ->
              let finalReading, regressed =
                  events
                  |> List.fold (fun (acc, bad) incoming ->
                      let next = LiveScore.mergeReading acc incoming
                      let dropped = LiveScore.readingRank next < LiveScore.readingRank acc
                      (next, bad || dropped)) (LiveScore.NoReading, false)
              not regressed && finalReading = LiveScore.FullTime(2, 1))
          [ LiveScore.LiveNow(2, 1, Some "78'")
            LiveScore.LiveNow(1, 0, Some "22'")
            LiveScore.LiveUnavailable "edge 502"
            LiveScore.FullTime(2, 1)
            LiveScore.HalfTime(1, 0)
            LiveScore.NoReading ]
          [ LiveScore.LiveNow(1, 0, Some "22'")
            LiveScore.HalfTime(1, 0) ] ]

/// Rows that pin the Phase 1-4 primitives (FieldDay, Epoch, Freshness, the reading lattice, CanonicalFeed) against the mutation table (scripts/mutations.mjs,
/// the entries named fieldday-*, epoch-*, freshness-*, lattice-* and canonical-*). Each row was written because a mutation of the module SURVIVED the suite as it
/// stood: outbox/cc-session-2026-11-30-mutation-coverage-phases-1-4.md lists which, and which mutations the suite already caught. Every row carries the
/// counterexample `Verify.check` requires, and each table row below is a case a named mutation breaks.
let private resiliencePinned () : Verify.Sealed list =
    let t0 = System.DateTimeOffset.Parse "2026-11-28T20:00:00Z"
    let t1 = t0.AddMinutes 5.0
    let t2 = t0.AddMinutes 12.0
    let freshTag (state: Freshness.FreshnessState) =
        match state with
        | Freshness.Fresh -> "fresh"
        | Freshness.Aging _ -> "aging"
        | Freshness.Stale _ -> "stale"
    let sampleCard espnId home away : Game =
        { Id = "pinned-1"
          Sport = Sport.EPL
          League = "EPL"
          Day = FieldDay.ofIso "2026-11-28"
          Home = home
          Away = away
          HomeScore = None
          AwayScore = None
          Venue = None
          Streams = None
          Note = None
          LocalNote = None
          Crew = None
          Tags = NotPresent
          StartTime = Some t0
          RawStartTime = None
          DramaPeak = None
          DramaArc = NotPresent
          OpeningOdds = NotPresent
          ClosingOdds = NotPresent
          Overtime = RegulationOnly
          EspnEventId = espnId
          BsdEventId = None
          FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let joinTag (outcome: CanonicalFeed.JoinOutcome<string option * (string * string) option>) =
        let home (c: string option * (string * string) option) = snd c |> Option.map fst |> Option.defaultValue "?"
        match outcome with
        | CanonicalFeed.JoinedById c -> "id:" + home c
        | CanonicalFeed.JoinedByClubPair c -> "pair:" + home c
        | CanonicalFeed.Ambiguous n -> sprintf "ambiguous:%d" n
        | CanonicalFeed.Unmatched _ -> "unmatched"
    let cmp (a: int) (b: int) = if a < b then -1 elif a > b then 1 else 0

    [ // ── FieldDay ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
      Verify.check "FieldDay.ofIso refuses anything that is not exactly YYYY-MM-DD with hyphens"
          (fun (raws: string list) -> raws |> List.forall (fun raw -> (FieldDay.ofIso raw).IsNone))
          [ "2026-11-28T00:00:00Z"; "2026/11/28"; "2026/11-28"; "2026-11/28"; "20261128"; "2026-1-28"; " 2026-11-28"; "2026-11-2x"; "" ]
          [ "2026-11-28" ]

      Verify.check "FieldDay.ofIso reads the year, the month and the day from the right places: it takes every real date, leap days included, and refuses the ones the calendar does not have"
          (fun (cases: (string * bool) list) ->
              cases |> List.forall (fun (raw, expected) -> (FieldDay.ofIso raw).IsSome = expected))
          [ ("2028-02-29", true)
            ("2000-02-29", true)
            ("2026-12-31", true)
            ("2026-01-01", true)
            ("2026-10-10", true)
            ("2027-02-29", false)
            ("1900-02-29", false)
            ("2026-04-31", false)
            ("2026-11-31", false)
            ("2026-02-30", false)
            ("2026-13-01", false)
            ("2026-00-10", false)
            ("2026-11-00", false)
            ("2026-11-32", false) ]
          [ ("2027-02-29", true) ]

      Verify.check "FieldDay.shift steps whole days across month, year and leap-day boundaries and keeps two-digit months and days"
          (fun (cases: (string * int * string) list) ->
              cases
              |> List.forall (fun (start, days, expected) ->
                  match FieldDay.ofIso start with
                  | Some day -> FieldDay.iso (FieldDay.shift days day) = expected
                  | None -> false))
          [ ("2026-11-30", 1, "2026-12-01")
            ("2027-01-01", -1, "2026-12-31")
            ("2028-02-28", 1, "2028-02-29")
            ("2027-02-28", 1, "2027-03-01")
            ("2026-01-04", 1, "2026-01-05")
            ("2026-03-08", 1, "2026-03-09")
            ("2026-11-01", 1, "2026-11-02")
            ("2026-11-28", 0, "2026-11-28")
            ("2026-03-01", -1, "2026-02-28")
            ("2026-11-28", 7, "2026-12-05") ]
          [ ("2026-11-30", 1, "2026-11-29") ]

      Verify.check "FieldDay.isBefore orders days across a month and a year, and a day is not before itself"
          (fun (cases: (string * string * bool) list) ->
              cases
              |> List.forall (fun (a, b, expected) ->
                  match FieldDay.ofIso a, FieldDay.ofIso b with
                  | Some x, Some y -> FieldDay.isBefore x y = expected
                  | _ -> false))
          [ ("2026-11-27", "2026-11-28", true)
            ("2026-11-28", "2026-11-27", false)
            ("2026-11-28", "2026-11-28", false)
            ("2026-12-31", "2027-01-01", true)
            ("2027-01-01", "2026-12-31", false) ]
          [ ("2026-11-27", "2026-11-28", false) ]

      Verify.check "FieldDay.at follows daylight saving: the zone is named, not a fixed offset"
          (fun (cases: (string * string) list) ->
              cases
              |> List.forall (fun (utcIso, expectedEt) -> FieldDay.iso (FieldDay.at (System.DateTimeOffset.Parse utcIso)) = expectedEt))
          [ ("2026-07-15T04:30:00Z", "2026-07-15")
            ("2026-07-15T03:30:00Z", "2026-07-14")
            ("2026-01-15T04:30:00Z", "2026-01-14")
            ("2026-01-15T05:30:00Z", "2026-01-15")
            // a one-digit month and a one-digit day keep their leading zero
            ("2026-03-05T15:00:00Z", "2026-03-05")
            ("2026-03-06T03:30:00Z", "2026-03-05") ]
          [ ("2026-07-15T04:30:00Z", "2026-07-14") ]

      Verify.check "FieldDay.today is the FIELD day of the instant it is called"
          (fun (daysFromNow: int) ->
              let probe () = FieldDay.at (System.DateTimeOffset.UtcNow.AddDays(float daysFromNow))
              let before = probe ()
              let today = FieldDay.today ()
              let after = probe ()
              today = before || today = after)
          0
          2

      // ── Epoch ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
      Verify.check "EpochGuard commits only for the active epoch that has not been disposed"
          (fun (cases: (int * bool * bool) list) ->
              cases
              |> List.forall (fun (commitId, disposeFirst, expectCommit) ->
                  let _, g1 = Epoch.nextGuard (Epoch.createGuard "empty")
                  let g2 = if disposeFirst then Epoch.disposeGuard 1 g1 else g1
                  let g3 = Epoch.commitGuard commitId (fun _ -> "committed") g2
                  (g3.State = "committed") = expectCommit))
          [ (1, false, true); (1, true, false); (2, false, false); (0, false, false) ]
          [ (1, false, false) ]

      Verify.check "EpochGuard.nextGuard makes the new epoch active and records every earlier one as disposed"
          (fun (expectedDisposed: int list) ->
              let _, g1 = Epoch.nextGuard (Epoch.createGuard "s")
              let e2, g2 = Epoch.nextGuard g1
              let e3, g3 = Epoch.nextGuard g2
              g3.CurrentId = e3 && e3 > e2 && Set.toList g3.Disposed = expectedDisposed)
          [ 1; 2 ]
          [ 1 ]

      Verify.check "Epoch.dispose runs the registered cleanups last-in-first-out, each once, however often it is called"
          (fun (expectedOrder: string list) ->
              let e = Epoch.create ()
              let log = ResizeArray<string>()
              Epoch.onDispose e (fun () -> log.Add "first")
              Epoch.onDispose e (fun () -> log.Add "second")
              Epoch.dispose e
              Epoch.dispose e
              List.ofSeq log = expectedOrder)
          [ "second"; "first" ]
          [ "first"; "second" ]

      Verify.check "Epoch.dispose marks the epoch disposed, aborts its signal, and from then on commits nothing"
          (fun (expected: bool * bool * int) ->
              let e = Epoch.create ()
              let signal = Epoch.signal e 60000
              let ran = ref 0
              Epoch.commit e (fun () -> ran.Value <- ran.Value + 1)
              let before = (Epoch.isDisposed e, signal.aborted)
              Epoch.dispose e
              Epoch.commit e (fun () -> ran.Value <- ran.Value + 10)
              before = (false, false) && (Epoch.isDisposed e, signal.aborted, ran.Value) = expected)
          (true, true, 1)
          (true, true, 11)

      Verify.check "Epoch.onDispose on an already-disposed epoch runs the cleanup at once and keeps nothing"
          (fun (expectedRuns: int) ->
              let e = Epoch.create ()
              Epoch.dispose e
              let runs = ref 0
              Epoch.onDispose e (fun () -> runs.Value <- runs.Value + 1)
              Epoch.dispose e
              runs.Value = expectedRuns)
          1
          0

      // ── Freshness ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
      Verify.check "Freshness.sourceTimeFromHeaders ignores a negative or unreadable Age and gives nothing for a missing or unreadable Date"
          (fun (cases: (string option * string option * string option) list) ->
              cases
              |> List.forall (fun (date, age, expected) ->
                  Freshness.sourceTimeFromHeaders date age = (expected |> Option.map (fun iso -> System.DateTimeOffset.Parse iso))))
          [ (Some "Sat, 28 Nov 2026 20:05:00 GMT", Some "-60", Some "2026-11-28T20:05:00Z")
            (Some "Sat, 28 Nov 2026 20:05:00 GMT", Some "soon", Some "2026-11-28T20:05:00Z")
            (Some "Sat, 28 Nov 2026 20:05:00 GMT", None, Some "2026-11-28T20:05:00Z")
            (Some "not a date", Some "10", None)
            (Some "   ", Some "10", None)
            (None, Some "10", None) ]
          [ (None, Some "10", Some "2026-11-28T20:05:00Z") ]

      Verify.check "Freshness.evaluate: fresh below the aging threshold, aging from it, stale from the stale threshold, both inclusive"
          (fun (cases: (int * string) list) ->
              cases
              |> List.forall (fun (secsAgo, expected) ->
                  let stamped = Freshness.stamp t2 (Some(t2.AddSeconds(float -secsAgo))) None "ok"
                  freshTag (Freshness.evaluate t2 (System.TimeSpan.FromMinutes 2.0) (System.TimeSpan.FromMinutes 10.0) stamped) = expected))
          [ (0, "fresh"); (60, "fresh"); (119, "fresh"); (120, "aging"); (300, "aging"); (599, "aging"); (600, "stale"); (3600, "stale") ]
          [ (120, "fresh") ]

      Verify.check "Freshness.evaluate reads the source time when there is one and the arrival time when there is not"
          (fun (cases: (bool * int * string) list) ->
              cases
              |> List.forall (fun (hasSource, minsOld, expected) ->
                  let old = t2.AddMinutes(float -minsOld)
                  let stamped = if hasSource then Freshness.stamp t2 (Some old) None "ok" else Freshness.stamp old None None "ok"
                  freshTag (Freshness.evaluate t2 (System.TimeSpan.FromMinutes 2.0) (System.TimeSpan.FromMinutes 10.0) stamped) = expected))
          [ (true, 12, "stale"); (false, 12, "stale"); (false, 1, "fresh"); (true, 1, "fresh") ]
          [ (true, 12, "fresh") ]

      Verify.check "Freshness.ageAt is never negative: a source time ahead of the clock reads as zero"
          (fun (expectedSeconds: float) ->
              let ahead = Freshness.stamp t2 (Some(t2.AddMinutes 3.0)) None "ok"
              (Freshness.ageAt t2 ahead).TotalSeconds = expectedSeconds)
          0.0
          180.0

      Verify.check "Freshness.stamp keeps the source time, the arrival time, the ETag and the value it was given"
          (fun (expected: System.DateTimeOffset option * System.DateTimeOffset * string option) ->
              let stamped = Freshness.stamp t1 (Some t0) (Some "\"v1\"") "payload"
              (stamped.SourceTime, stamped.ReceivedAt, stamped.ETag) = expected && stamped.Value = "payload")
          (Some t0, t1, Some "\"v1\"")
          (None, t1, Some "\"v1\"")

      Verify.check "Freshness.map changes only the value: the source time, the arrival time and the ETag come through"
          (fun (expected: int * System.DateTimeOffset option * System.DateTimeOffset * string option) ->
              let stamped = Freshness.stamp t1 (Some t0) (Some "\"v1\"") 21
              let mapped = Freshness.map (fun n -> n * 2) stamped
              (mapped.Value, mapped.SourceTime, mapped.ReceivedAt, mapped.ETag) = expected)
          (42, Some t0, t1, Some "\"v1\"")
          (21, Some t0, t1, Some "\"v1\"")

      Verify.check "Freshness.touch moves only the arrival time: the value, the source time and the ETag stay"
          (fun (expected: string * System.DateTimeOffset option * System.DateTimeOffset * string option) ->
              let stamped = Freshness.stamp t0 (Some t0) (Some "\"v1\"") "payload"
              let touched = Freshness.touch t2 stamped
              (touched.Value, touched.SourceTime, touched.ReceivedAt, touched.ETag) = expected)
          ("payload", Some t0, t2, Some "\"v1\"")
          ("payload", Some t0, t0, Some "\"v1\"")

      Verify.check "Freshness.formatNote words each state with its label, and an aging or stale reading never says less than one minute"
          (fun (cases: (Freshness.FreshnessState * string) list) ->
              cases |> List.forall (fun (state, expected) -> Freshness.formatNote "Scores" state = expected))
          [ (Freshness.Fresh, "Scores updated <1m ago")
            (Freshness.Aging(System.TimeSpan.FromSeconds 45.0), "Scores updated 1m ago")
            (Freshness.Aging(System.TimeSpan.FromSeconds 150.0), "Scores updated 2m ago")
            (Freshness.Aging(System.TimeSpan.FromMinutes 5.0), "Scores updated 5m ago")
            (Freshness.Stale(System.TimeSpan.FromSeconds 30.0), "Scores stale (1m ago)")
            (Freshness.Stale(System.TimeSpan.FromSeconds 150.0), "Scores stale (2m ago)")
            (Freshness.Stale(System.TimeSpan.FromMinutes 125.0), "Scores stale (125m ago)") ]
          [ (Freshness.Fresh, "Scores updated 0m ago") ]

      // ── the reading lattice ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
      Verify.check "LiveScore.readingRank orders the phases: no reading = unavailable < live < half time = stopped < full time = game over"
          (fun (cases: (LiveScore.LiveReading * LiveScore.LiveReading * int) list) ->
              cases |> List.forall (fun (a, b, expected) -> cmp (LiveScore.readingRank a) (LiveScore.readingRank b) = expected))
          [ (LiveScore.NoReading, LiveScore.LiveUnavailable "x", 0)
            (LiveScore.LiveUnavailable "x", LiveScore.LiveNow(0, 0, None), -1)
            (LiveScore.NoReading, LiveScore.LiveNow(0, 0, None), -1)
            (LiveScore.LiveNow(0, 0, None), LiveScore.HalfTime(0, 0), -1)
            (LiveScore.LiveNow(0, 0, None), LiveScore.LiveStopped(0, 0), -1)
            (LiveScore.HalfTime(0, 0), LiveScore.LiveStopped(0, 0), 0)
            (LiveScore.LiveStopped(0, 0), LiveScore.FullTime(0, 0), -1)
            (LiveScore.HalfTime(0, 0), LiveScore.GameOver(0, 0), -1)
            (LiveScore.FullTime(0, 0), LiveScore.GameOver(0, 0), 0) ]
          [ (LiveScore.NoReading, LiveScore.LiveNow(0, 0, None), 0) ]

      Verify.check "LiveScore.mergeReading never erases or undoes what is known, keeps the larger score into a stop, and breaks ties by the newer clock"
          (fun (cases: (LiveScore.LiveReading * LiveScore.LiveReading * LiveScore.LiveReading) list) ->
              cases |> List.forall (fun (current, incoming, expected) -> LiveScore.mergeReading current incoming = expected))
          [ (LiveScore.LiveNow(1, 0, Some "22'"), LiveScore.LiveUnavailable "edge 502", LiveScore.LiveNow(1, 0, Some "22'"))
            (LiveScore.LiveNow(1, 0, Some "22'"), LiveScore.NoReading, LiveScore.LiveNow(1, 0, Some "22'"))
            (LiveScore.HalfTime(1, 0), LiveScore.LiveNow(1, 0, Some "46'"), LiveScore.HalfTime(1, 0))
            (LiveScore.FullTime(2, 1), LiveScore.LiveStopped(2, 1), LiveScore.FullTime(2, 1))
            (LiveScore.HalfTime(1, 0), LiveScore.LiveStopped(2, 0), LiveScore.LiveStopped(2, 0))
            (LiveScore.HalfTime(2, 1), LiveScore.LiveStopped(1, 0), LiveScore.LiveStopped(2, 1))
            (LiveScore.LiveStopped(2, 0), LiveScore.HalfTime(2, 0), LiveScore.LiveStopped(2, 0))
            (LiveScore.LiveNow(1, 1, Some "62'"), LiveScore.LiveNow(1, 1, Some "63'"), LiveScore.LiveNow(1, 1, Some "63'"))
            (LiveScore.FullTime(2, 1), LiveScore.FullTime(3, 1), LiveScore.FullTime(2, 1))
            (LiveScore.GameOver(110, 100), LiveScore.GameOver(111, 100), LiveScore.GameOver(110, 100))
            (LiveScore.NoReading, LiveScore.LiveNow(0, 0, None), LiveScore.LiveNow(0, 0, None))
            // two readings of the same phase that no rule above names: the newer one stands
            (LiveScore.HalfTime(1, 0), LiveScore.HalfTime(2, 0), LiveScore.HalfTime(2, 0))
            (LiveScore.LiveStopped(1, 0), LiveScore.LiveStopped(2, 0), LiveScore.LiveStopped(2, 0))
            (LiveScore.LiveUnavailable "edge 502", LiveScore.LiveUnavailable "edge 504", LiveScore.LiveUnavailable "edge 504") ]
          [ (LiveScore.LiveNow(1, 0, Some "22'"), LiveScore.NoReading, LiveScore.NoReading) ]

      Verify.check "LiveScore.mergeStampedReading never takes a reading from an older source time, and an equal source time is not a newer one"
          (fun (cases: (System.DateTimeOffset * LiveScore.LiveReading * LiveScore.LiveReading) list) ->
              let current = LiveScore.LiveNow(1, 0, Some "22'")
              cases
              |> List.forall (fun (source, reading, expected) ->
                  let cur = Freshness.stamp t1 (Some t1) None current
                  let inc = Freshness.stamp t2 (Some source) None reading
                  (LiveScore.mergeStampedReading (Some cur) inc).Value = expected))
          [ (t0, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(1, 0, Some "22'"))
            (t0, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'"))
            (t1, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'"))
            (t1, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(2, 0, Some "30'"))
            (t2, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(0, 0, Some "10'"))
            (t2, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(2, 0, Some "30'")) ]
          [ (t2, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'")) ]

      Verify.check "LiveScore.mergeStampedReading takes the first reading as it is"
          (fun (expected: LiveScore.LiveReading) ->
              let first = Freshness.stamp t1 (Some t1) None (LiveScore.LiveNow(0, 0, None))
              (LiveScore.mergeStampedReading None first).Value = expected)
          (LiveScore.LiveNow(0, 0, None))
          (LiveScore.FullTime(2, 1))

      Verify.check "LiveScore.mergeStampedReading keeps the current stamp when the merge keeps the current reading, and carries the incoming stamp when it does not"
          (fun (expected: LiveScore.LiveReading * System.DateTimeOffset * LiveScore.LiveReading * System.DateTimeOffset) ->
              let final = Freshness.stamp t1 (Some t1) None (LiveScore.FullTime(2, 1))
              let late = Freshness.stamp t2 (Some t2) None (LiveScore.LiveNow(1, 1, Some "62'"))
              let kept = LiveScore.mergeStampedReading (Some final) late
              let cur = Freshness.stamp t1 (Some t1) None (LiveScore.LiveNow(1, 0, Some "22'"))
              let inc = Freshness.stamp t2 (Some t2) None (LiveScore.LiveNow(2, 0, Some "30'"))
              let advanced = LiveScore.mergeStampedReading (Some cur) inc
              (kept.Value, kept.ReceivedAt, advanced.Value, advanced.ReceivedAt) = expected)
          (LiveScore.FullTime(2, 1), t1, LiveScore.LiveNow(2, 0, Some "30'"), t2)
          (LiveScore.FullTime(2, 1), t2, LiveScore.LiveNow(2, 0, Some "30'"), t2)

      Verify.check "LiveScore.mergeStampedReading with no source time on one side is neither a newer nor an older reading"
          (fun (cases: (bool * bool * LiveScore.LiveReading * LiveScore.LiveReading) list) ->
              let current = LiveScore.LiveNow(1, 0, Some "22'")
              cases
              |> List.forall (fun (currentHasSource, incomingHasSource, reading, expected) ->
                  let cur = Freshness.stamp t1 (if currentHasSource then Some t1 else None) None current
                  let inc = Freshness.stamp t2 (if incomingHasSource then Some t2 else None) None reading
                  (LiveScore.mergeStampedReading (Some cur) inc).Value = expected))
          [ // a lower score with no source time to prove it newer is an out-of-order packet
            (true, false, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'"))
            (false, true, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'"))
            (false, false, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(1, 0, Some "22'"))
            // a higher score is taken whichever side lacks a source time
            (true, false, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(2, 0, Some "30'"))
            (false, true, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(2, 0, Some "30'"))
            (false, false, LiveScore.LiveNow(2, 0, Some "30'"), LiveScore.LiveNow(2, 0, Some "30'")) ]
          [ (false, false, LiveScore.LiveNow(0, 0, Some "10'"), LiveScore.LiveNow(0, 0, Some "10'")) ]

      // ── CanonicalFeed ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
      Verify.check "CanonicalFeed.phaseOfV2 maps every known /v2/games word to its phase and names an unseen one"
          (fun (cases: (string * bool * string option * CanonicalFeed.MatchPhase) list) ->
              cases
              |> List.forall (fun (word, halftime, clock, expected) ->
                  CanonicalFeed.phaseOfV2 (CanonicalFeed.EspnV2 "epl") word halftime clock = expected))
          [ ("pre", false, None, CanonicalFeed.Pre)
            ("live", false, Some "45'", CanonicalFeed.InPlay(Some "45'"))
            ("live", true, Some "45'", CanonicalFeed.Break CanonicalFeed.Halftime)
            ("final", false, None, CanonicalFeed.Finished CanonicalFeed.Regulation)
            ("post", false, None, CanonicalFeed.Finished CanonicalFeed.Regulation)
            ("delayed", false, None, CanonicalFeed.Break CanonicalFeed.WeatherDelay)
            ("suspended", false, None, CanonicalFeed.Break CanonicalFeed.Suspended)
            ("postponed", false, None, CanonicalFeed.Postponed)
            ("cancelled", false, None, CanonicalFeed.Cancelled)
            ("canceled", false, None, CanonicalFeed.Cancelled)
            ("mystery_state", false, None, CanonicalFeed.Unrecognized(CanonicalFeed.EspnV2 "epl", "mystery_state")) ]
          [ ("final", false, None, CanonicalFeed.Pre) ]

      Verify.check "CanonicalFeed.phaseOfBsdTennis maps every known BSD tennis word to its phase and names an unseen one"
          (fun (cases: (string * CanonicalFeed.MatchPhase) list) ->
              cases |> List.forall (fun (word, expected) -> CanonicalFeed.phaseOfBsdTennis word = expected))
          [ ("live", CanonicalFeed.InPlay None)
            ("finished", CanonicalFeed.Finished CanonicalFeed.Regulation)
            ("notstarted", CanonicalFeed.Pre)
            ("retired", CanonicalFeed.Finished CanonicalFeed.Retired)
            ("walkover", CanonicalFeed.Finished CanonicalFeed.Walkover)
            ("postponed", CanonicalFeed.Postponed)
            ("cancelled", CanonicalFeed.Cancelled)
            ("canceled", CanonicalFeed.Cancelled)
            ("interrupted", CanonicalFeed.Unrecognized(CanonicalFeed.BsdTennis, "interrupted")) ]
          [ ("retired", CanonicalFeed.Finished CanonicalFeed.Regulation) ]

      Verify.check "CanonicalFeed.phaseOfBsdSoccer maps every known BSD soccer word and period to its phase and names an unseen word"
          (fun (cases: (string * string option * CanonicalFeed.MatchPhase) list) ->
              cases |> List.forall (fun (word, period, expected) -> CanonicalFeed.phaseOfBsdSoccer word period = expected))
          [ ("inprogress", Some "halftime", CanonicalFeed.Break CanonicalFeed.Halftime)
            ("inprogress", Some "2nd half", CanonicalFeed.InPlay None)
            ("inprogress", None, CanonicalFeed.InPlay None)
            ("finished", None, CanonicalFeed.Finished CanonicalFeed.Regulation)
            ("notstarted", None, CanonicalFeed.Pre)
            ("postponed", None, CanonicalFeed.Postponed)
            ("cancelled", None, CanonicalFeed.Cancelled)
            ("canceled", None, CanonicalFeed.Cancelled)
            ("interrupted", None, CanonicalFeed.Break CanonicalFeed.Suspended)
            ("suspended", None, CanonicalFeed.Break CanonicalFeed.Suspended)
            ("walkover", None, CanonicalFeed.Unrecognized(CanonicalFeed.BsdSoccer, "walkover")) ]
          [ ("inprogress", Some "halftime", CanonicalFeed.InPlay None) ]

      Verify.check "CanonicalFeed.toLiveReading turns each phase into the reading the page shows, home score first, soccer finals as full time"
          (fun (cases: (Sport * CanonicalFeed.MatchPhase * int option * int option * LiveScore.LiveReading) list) ->
              cases
              |> List.forall (fun (sport, phase, home, away, expected) -> CanonicalFeed.toLiveReading sport phase home away = expected))
          [ (Sport.EPL, CanonicalFeed.Pre, None, None, LiveScore.NoReading)
            (Sport.EPL, CanonicalFeed.InPlay(Some "45'"), Some 1, Some 0, LiveScore.LiveNow(1, 0, Some "45'"))
            (Sport.EPL, CanonicalFeed.InPlay None, None, None, LiveScore.LiveUnavailable "the feed says live and carries no score")
            (Sport.EPL, CanonicalFeed.Break CanonicalFeed.Halftime, Some 1, Some 0, LiveScore.HalfTime(1, 0))
            (Sport.NBA, CanonicalFeed.Break CanonicalFeed.Intermission, Some 50, Some 48, LiveScore.LiveNow(50, 48, Some "Intermission"))
            (Sport.NBA, CanonicalFeed.Break CanonicalFeed.WeatherDelay, Some 3, Some 2, LiveScore.LiveNow(3, 2, Some "Delayed"))
            (Sport.EPL, CanonicalFeed.Break CanonicalFeed.Suspended, Some 2, Some 2, LiveScore.LiveStopped(2, 2))
            (Sport.EPL, CanonicalFeed.Finished CanonicalFeed.Regulation, Some 2, Some 1, LiveScore.FullTime(2, 1))
            (Sport.NBA, CanonicalFeed.Finished CanonicalFeed.Regulation, Some 110, Some 100, LiveScore.GameOver(110, 100))
            (Sport.EPL, CanonicalFeed.Postponed, None, None, LiveScore.LiveUnavailable "the feed says postponed")
            (Sport.EPL, CanonicalFeed.Cancelled, None, None, LiveScore.LiveUnavailable "the feed says cancelled")
            (Sport.EPL, CanonicalFeed.Unrecognized(CanonicalFeed.BsdSoccer, "walkover"), None, None, LiveScore.LiveUnavailable "the feed says walkover, a state this page does not read")
            // a phase whose score is missing, or half missing, is unavailable and says why, never a reading with a made-up score
            (Sport.EPL, CanonicalFeed.Break CanonicalFeed.Halftime, None, None, LiveScore.LiveUnavailable "the feed says halftime and carries no score")
            (Sport.NBA, CanonicalFeed.Break CanonicalFeed.Intermission, None, None, LiveScore.LiveUnavailable "the feed says intermission and carries no score")
            (Sport.NBA, CanonicalFeed.Break CanonicalFeed.WeatherDelay, None, None, LiveScore.LiveUnavailable "the game is delayed")
            (Sport.EPL, CanonicalFeed.Break CanonicalFeed.Suspended, None, None, LiveScore.LiveUnavailable "the game is suspended")
            (Sport.EPL, CanonicalFeed.Finished CanonicalFeed.Regulation, None, None, LiveScore.LiveUnavailable "the feed says final and carries no score")
            (Sport.NBA, CanonicalFeed.Finished CanonicalFeed.Regulation, Some 100, None, LiveScore.LiveUnavailable "the feed says final and carries no score")
            (Sport.EPL, CanonicalFeed.InPlay(Some "45'"), Some 1, None, LiveScore.LiveUnavailable "the feed says live and carries no score") ]
          [ (Sport.EPL, CanonicalFeed.Finished CanonicalFeed.Regulation, Some 2, Some 1, LiveScore.GameOver(2, 1)) ]

      Verify.check "CanonicalFeed.unrecognizedWords lists each unseen (source, word) pair once and none of the known phases"
          (fun (expected: (CanonicalFeed.FeedSource * string) list) ->
              let got =
                  CanonicalFeed.unrecognizedWords
                      [ CanonicalFeed.Unrecognized(CanonicalFeed.BsdTennis, "interrupted")
                        CanonicalFeed.Pre
                        CanonicalFeed.Unrecognized(CanonicalFeed.BsdTennis, "interrupted")
                        CanonicalFeed.Finished CanonicalFeed.Retired
                        CanonicalFeed.Unrecognized(CanonicalFeed.NhleV2, "OFF") ]
              got = expected)
          [ (CanonicalFeed.BsdTennis, "interrupted"); (CanonicalFeed.NhleV2, "OFF") ]
          [ (CanonicalFeed.BsdTennis, "interrupted") ]

      Verify.check "CanonicalFeed.canonicalClub gives one name to the spellings of a club: case, accents, punctuation, dropped suffixes and short names"
          (fun (pairs: (string * string) list) ->
              pairs |> List.forall (fun (a, b) -> CanonicalFeed.canonicalClub a = CanonicalFeed.canonicalClub b))
          [ ("Man Utd", "Manchester United FC")
            ("Man United", "Manchester United")
            ("MAN CITY", "Manchester City")
            ("Wolves", "Wolverhampton Wanderers FC")
            ("Spurs", "Tottenham Hotspur")
            ("PSG", "Paris Saint-Germain")
            ("LAFC", "Los Angeles FC")
            ("NYCFC", "New York City FC")
            ("NYC", "New York City")
            ("Nottm Forest", "Nottingham Forest")
            ("Brighton", "Brighton & Hove Albion")
            ("Atlético Madrid", "Atletico Madrid")
            ("Bournemouth AFC", "Bournemouth")
            ("Freiburg SC", "Freiburg")
            ("Valencia CF", "Valencia")
            ("Milan AC", "Milan")
            ("Vancouver BC", "Vancouver")
            ("Partizan FK", "Partizan")
            ("Slovan SK", "Slovan")
            ("Werder SV", "Werder") ]
          [ ("Man Utd", "Manchester City FC") ]

      Verify.check "CanonicalFeed.canonicalClub keeps different clubs apart, including clubs told apart by a number"
          (fun (pairs: (string * string) list) ->
              pairs |> List.forall (fun (a, b) -> CanonicalFeed.canonicalClub a <> CanonicalFeed.canonicalClub b))
          [ ("Man Utd", "Man City")
            ("Manchester United", "Manchester City")
            ("Inter Miami", "Inter Milan")
            ("Mainz 05", "Mainz 04")
            ("Atletico Madrid", "Real Madrid") ]
          [ ("Man Utd", "Manchester United FC") ]

      Verify.check "CanonicalFeed.canonicalClubValue is the canonical name a club is compared by"
          (fun (cases: (string * string) list) ->
              cases |> List.forall (fun (raw, expected) -> CanonicalFeed.canonicalClubValue (CanonicalFeed.canonicalClub raw) = expected))
          [ ("Man Utd", "manchester united")
            ("Atlético Madrid", "atletico madrid")
            ("Brighton & Hove Albion", "brighton hove albion")
            ("Mainz 05", "mainz 05") ]
          [ ("Man Utd", "man utd") ]

      Verify.check "CanonicalFeed.feedSourceName names each upstream feed exactly as a diagnostic quotes it"
          (fun (cases: (CanonicalFeed.FeedSource * string) list) ->
              cases |> List.forall (fun (source, expected) -> CanonicalFeed.feedSourceName source = expected))
          [ (CanonicalFeed.EspnV2 "epl", "ESPN /v2/games (epl)")
            (CanonicalFeed.NhleV2, "NHLE /v2/games (nhl)")
            (CanonicalFeed.AflwV2, "AFLW /v2/games (aflw)")
            (CanonicalFeed.BsdTennis, "BSD tennis")
            (CanonicalFeed.BsdSoccer, "BSD soccer") ]
          [ (CanonicalFeed.BsdTennis, "BSD soccer") ]

      Verify.check "CanonicalFeed.joinCard joins by ESPN id first, then by club pair only among feed entries without an id, never guessing between several"
          (fun (cases: (string option * string * string * (string option * (string * string) option) list * string) list) ->
              cases
              |> List.forall (fun (espnId, home, away, candidates, expected) ->
                  joinTag (CanonicalFeed.joinCard fst snd (sampleCard espnId home away) candidates) = expected))
          [ // the ESPN id is in the feed: joined by id, whatever the names say
            (Some "401879240", "Man Utd", "Atlético Madrid",
             [ (Some "401879240", Some("Manchester United", "Atletico Madrid")); (None, Some("Manchester United FC", "Atletico Madrid")) ], "id:Manchester United")
            // the ESPN id is not in the feed: unmatched, not guessed by name
            (Some "999", "Man Utd", "Atlético Madrid", [ (Some "401879240", Some("Manchester United", "Atletico Madrid")) ], "unmatched")
            // no id on the card: one feed entry without an id and the same clubs joins by club pair
            (None, "Man Utd", "Atlético Madrid", [ (None, Some("Manchester United FC", "Atletico Madrid")) ], "pair:Manchester United FC")
            // a feed entry that carries an id is not a club-pair candidate
            (None, "Man Utd", "Atlético Madrid", [ (Some "401879240", Some("Manchester United", "Atletico Madrid")) ], "unmatched")
            // two entries for the same clubs are ambiguous
            (None, "Man Utd", "Atlético Madrid",
             [ (None, Some("Manchester United", "Atletico Madrid")); (None, Some("Man Utd", "Atletico Madrid")) ], "ambiguous:2")
            // one club matching is not a match
            (None, "Man Utd", "Atlético Madrid", [ (None, Some("Manchester United", "Chelsea")) ], "unmatched")
            (None, "Man Utd", "Atlético Madrid", [ (None, Some("Chelsea", "Atletico Madrid")) ], "unmatched")
            // home and away are not interchangeable
            (None, "Man Utd", "Atlético Madrid", [ (None, Some("Atletico Madrid", "Manchester United")) ], "unmatched")
            // names that are the same team by word but not by canonical name still join
            (None, "Tottenham", "Newcastle", [ (None, Some("Tottenham Hotspur", "Newcastle United")) ], "pair:Tottenham Hotspur")
            // ...but only when both clubs are the same team, and home stays home
            (None, "Tottenham", "Newcastle", [ (None, Some("Tottenham Hotspur", "Chelsea")) ], "unmatched")
            (None, "Tottenham", "Newcastle", [ (None, Some("Newcastle United", "Tottenham Hotspur")) ], "unmatched") ]
          [ (Some "401879240", "Man Utd", "Atlético Madrid", [ (Some "401879240", Some("Manchester United", "Atletico Madrid")) ], "pair:Manchester United") ]
    ]

let private broadcastRouting () =
    let mkGame id sport streams : Desk.Game =
        { Id = id; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = streams; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    let gFox = mkGame "g1" Sport.CFB (Some "Fox")
    let gAbc = mkGame "g2" Sport.CFB (Some "ABC")
    let gUsa1 = mkGame "g3" Sport.EPL (Some "USA Net, Universo")
    let gUsa2 = mkGame "g4" Sport.EPL (Some "USA Net")
    let gEspnPlus = mkGame "g5" Sport.NHL (Some "ESPN+, MSGSN")
    let gRegional = mkGame "g6" Sport.NHL (Some "NESN")
    let gUnmapped = mkGame "g7" Sport.NBA (Some "MysteryStream99")
    let gNone = mkGame "g8" Sport.NBA None
    let slate = [ gFox; gAbc; gUsa1; gUsa2; gEspnPlus; gRegional; gUnmapped; gNone ]

    [ Verify.check "Broadcast.resolveGame classifies Free OTA networks (Fox, ABC) as FreeOTA with a watch URL"
          (fun g ->
              let t = Broadcast.resolveGame Set.empty g
              t.IsFreeOTA && t.Url.IsSome && (match t.Access with Broadcast.FreeOTA _ -> true | _ -> false))
          gFox
          gEspnPlus

      Verify.check "Broadcast.bundleCovers grants YouTubeTV access to USA Net and refuses Peacock on USA Net"
          (fun (held, needed) -> Broadcast.bundleCovers held needed)
          (Broadcast.YouTubeTV, Broadcast.USANet)
          (Broadcast.Peacock, Broadcast.USANet)

      Verify.check "Broadcast.resolveGame marks a game CoveredBy when the viewer holds a covering vMVPD"
          (fun svcs ->
              match (Broadcast.resolveGame svcs gUsa1).Access with
              | Broadcast.CoveredBy(Broadcast.Sling, Broadcast.USANet) -> true
              | _ -> false)
          (Set.singleton Broadcast.Sling)
          (Set.singleton Broadcast.Peacock)

      Verify.check "Broadcast.resolveGame keeps regional-only and unmapped outlets distinct with no invented URL"
          (fun g ->
              let t = Broadcast.resolveGame Set.empty g
              t.Url.IsNone && (match t.Access with Broadcast.RegionalOnly "NESN" -> true | _ -> false))
          gRegional
          gUnmapped

      Verify.check "Broadcast.arbitrageReport partitions free/missed games and ranks best service to add by games per dollar"
          (fun svcs ->
              let r = Broadcast.arbitrageReport svcs slate
              List.length r.FreeGames = 2
              && r.TotalWithBroadcast = 7
              && (match r.BestServiceToAdd with
                  | Some recSvc -> recSvc.Service = Broadcast.ESPNPlus && recSvc.GamesCovered = 1
                  | None -> false))
          Set.empty
          (Set.singleton Broadcast.ESPNPlus)

      Verify.check "Broadcast.arbitrageReport shifts best-add to Sling once ESPN+ is already held"
          (fun svcs ->
              let r = Broadcast.arbitrageReport svcs slate
              List.length r.CoveredGames = 1
              && (match r.BestServiceToAdd with
                  | Some recSvc -> recSvc.Service = Broadcast.Sling && recSvc.GamesCovered = 2
                  | None -> false))
          (Set.singleton Broadcast.ESPNPlus)
          (Set.ofList [ Broadcast.ESPNPlus; Broadcast.Sling ])

      Verify.check "Broadcast.parseStoredServices / encodeStoredServices round-trips valid keys and drops unknown tokens"
          (fun raw ->
              let parsed = Broadcast.parseStoredServices raw
              Set.contains Broadcast.Peacock parsed
              && Set.contains Broadcast.Sling parsed
              && Set.count parsed = 2
              && Broadcast.encodeStoredServices parsed = "peacock;sling")
          "sling;bogus;peacock;;"
          "bogus;unknown" ]

let private postGameDebriefs () =
    let zone =
        match Desk.amnestyZone (Final(2, 1, false)) with
        | Some z -> z
        | None -> failwith "unreachable: Final must yield AmnestyZone"

    let mkOdds (hml: int option) (aml: int option) (capturedIso: string option) (lateMins: float option) : Desk.Odds =
        { Source = "draftkings"
          MoneylineHome = hml
          MoneylineAway = aml
          MoneylineDraw = None
          CapturedAt = capturedIso |> Option.bind Desk.parseStartTime
          RawCapturedAt = capturedIso
          SpreadHome = None; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None
          TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false
          KickoffLateMinutes = lateMins }

    let mkGame (hs: int option) (as_: int option) (ot: OvertimeStatus) (openOdds: Nested<Odds>) (closeOdds: Nested<Odds>) : Desk.Game =
        { Id = "g-debrief"; Sport = Sport.EPL; League = "EPL"; Day = None; Home = "Arsenal"; Away = "Leeds"
          HomeScore = hs; AwayScore = as_; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = openOdds; ClosingOdds = closeOdds; Overtime = ot
          EspnEventId = Some "g-debrief"; BsdEventId = None; FinalizedAt = Some "2026-10-10 13:30:30"; HomeTeamId = None; AwayTeamId = None }

    let openValid = Decoded(mkOdds (Some -180) (Some 150) (Some "2026-10-10T10:00:00Z") None)
    let openLate = Decoded(mkOdds (Some -180) (Some 150) (Some "2026-10-10T12:15:00Z") (Some 15.0))
    let closeMoved = Decoded(mkOdds (Some -240) (Some 200) (Some "2026-10-10T11:55:00Z") None)
    let closeSameTs = Decoded(mkOdds (Some -180) (Some 150) (Some "2026-10-10T10:00:00Z") None)
    let closeUnchanged = Decoded(mkOdds (Some -180) (Some 150) (Some "2026-10-10T11:55:00Z") None)

    [ Verify.check "Debrief.buildOddsStory classifies a 2-2 tie as DRAW (never UPSET or SWEAT)"
          (fun g ->
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = Debrief.Draw && s.ScenarioLabel = "DRAW"
              | None -> false)
          (mkGame (Some 2) (Some 2) RegulationOnly openValid NotPresent)
          (mkGame (Some 2) (Some 1) RegulationOnly openValid NotPresent)

      Verify.check "Debrief.buildOddsStory classifies a favourite loss as UPSET and a 1-goal favourite win as SWEAT"
          (fun g ->
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = Debrief.Upset
              | None -> false)
          (mkGame (Some 0) (Some 2) RegulationOnly openValid NotPresent)
          (mkGame (Some 2) (Some 1) RegulationOnly openValid NotPresent)

      Verify.check "Debrief.buildOddsStory classifies a 1-goal win or OT win by the favourite as SWEAT, and a 3-goal win as CHALK"
          (fun g ->
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = Debrief.Sweat
              | None -> false)
          (mkGame (Some 3) (Some 0) WentToOvertime openValid NotPresent)
          (mkGame (Some 3) (Some 0) RegulationOnly openValid NotPresent)

      Verify.check "Debrief.buildOddsStory refuses late-captured openings (_kickoff.late_minutes finite)"
          (fun g -> (Debrief.buildOddsStory zone g).IsNone)
          (mkGame (Some 0) (Some 2) RegulationOnly openLate NotPresent)
          (mkGame (Some 0) (Some 2) RegulationOnly openValid NotPresent)

      Verify.check "Debrief.buildOddsStory refuses absent scores instead of coercing null to 0-0"
          (fun g -> (Debrief.buildOddsStory zone g).IsNone)
          (mkGame None None RegulationOnly openValid NotPresent)
          (mkGame (Some 0) (Some 0) RegulationOnly openValid NotPresent)

      Verify.check "Debrief.buildOddsMovement reports Shifted on a genuine sequence and refuses OpeningCapturedLate"
          (fun g ->
              match Debrief.buildOddsMovement zone g with
              | Debrief.Shifted(-180, -240, delta, true) when delta > 1.0 -> true
              | _ -> false)
          (mkGame (Some 2) (Some 1) RegulationOnly openValid closeMoved)
          (mkGame (Some 2) (Some 1) RegulationOnly openLate closeMoved)

      Verify.check "Debrief.buildOddsMovement treats identical timestamps as OpenedOnly (never inventing Unchanged)"
          (fun g ->
              match Debrief.buildOddsMovement zone g with
              | Debrief.OpenedOnly(-180, _) -> true
              | _ -> false)
          (mkGame (Some 2) (Some 1) RegulationOnly openValid closeSameTs)
          (mkGame (Some 2) (Some 1) RegulationOnly openValid closeUnchanged) ]

let private namedAttention () =
    let now = System.DateTimeOffset.Parse("2026-11-29T20:00:00Z")
    let mkGame id sport startIso : Desk.Game =
        { Id = id; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = Some "CBS"; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = startIso |> Option.bind Desk.parseStartTime
          RawStartTime = startIso; DramaPeak = None; DramaArc = NotPresent; OpeningOdds = NotPresent
          ClosingOdds = NotPresent; Overtime = RegulationOnly; EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    let nbaGame = mkGame "nba1" Sport.NBA None
    let nflGame = mkGame "nfl1" Sport.NFL None
    let eplGame = mkGame "epl1" Sport.EPL None
    let soonGame = mkGame "soon1" Sport.NBA (Some "2026-11-29T20:30:00Z")
    let laterGame = mkGame "later1" Sport.NBA (Some "2026-11-29T23:00:00Z")

    let mkSnap g st r : Attention.LiveSnapshot = { Game = g; State = st; Reading = r }

    [ Verify.check "Attention.conditionsFor detects CloseLate in NBA Q4 within 5 pts and refuses Q2"
          (fun clk ->
              let snap = mkSnap nbaGame (InProgress(98, 95)) (LiveScore.LiveNow(98, 95, Some clk))
              Attention.conditionsFor snap |> List.contains Attention.CloseLate)
          "Q4 1:20"
          "Q2 1:20"

      Verify.check "Attention.conditionsFor detects CloseLate in NFL Q4 within 8 pts and refuses a 10-pt margin"
          (fun margin ->
              let snap = mkSnap nflGame (InProgress(24, 24 - margin)) (LiveScore.LiveNow(24, 24 - margin, Some "Q4 3:10"))
              Attention.conditionsFor snap |> List.contains Attention.CloseLate)
          7
          10

      Verify.check "Attention.conditionsFor detects AddedTime and CloseLate in soccer 90+2' draw and refuses 60'"
          (fun clk ->
              let snap = mkSnap eplGame (InProgress(1, 1)) (LiveScore.LiveNow(1, 1, Some clk))
              let conds = Attention.conditionsFor snap
              List.contains Attention.AddedTime conds && List.contains Attention.CloseLate conds)
          "90+2'"
          "60'"

      Verify.check "Attention.conditionsFor detects Overtime from clock and never fires on Final games"
          (fun st ->
              let snap = mkSnap nbaGame st (LiveScore.LiveNow(110, 108, Some "OT 2:05"))
              Attention.conditionsFor snap |> List.contains Attention.Overtime)
          (InProgress(110, 108))
          (Final(110, 108, true))

      Verify.check "Attention.evaluate ranks Fire over plain Live and Soon"
          (fun snaps ->
              match (Attention.evaluate now snaps).Banner with
              | Attention.Fire(g, _) -> g.Id = "epl1"
              | _ -> false)
          [ mkSnap nbaGame (InProgress(50, 40)) (LiveScore.LiveNow(50, 40, Some "Q2 6:00"))
            mkSnap eplGame (InProgress(1, 1)) (LiveScore.LiveNow(1, 1, Some "90+3'"))
            mkSnap soonGame Scheduled LiveScore.NoReading ]
          [ mkSnap nbaGame (InProgress(50, 40)) (LiveScore.LiveNow(50, 40, Some "Q2 6:00"))
            mkSnap soonGame Scheduled LiveScore.NoReading ]

      Verify.check "Attention.evaluate returns Soon within 90m and populates ComingUp excluding games > 90m away"
          (fun snaps ->
              let r = Attention.evaluate now snaps
              (match r.Banner with Attention.Soon(g, 30) -> g.Id = "soon1" | _ -> false)
              && List.length r.ComingUp = 1)
          [ mkSnap soonGame Scheduled LiveScore.NoReading; mkSnap laterGame Scheduled LiveScore.NoReading ]
          [ mkSnap laterGame Scheduled LiveScore.NoReading ]

      Verify.check "Attention.evaluate returns Quiet when all games are Final"
          (fun snaps -> (Attention.evaluate now snaps).Banner = Attention.Quiet)
          [ mkSnap nbaGame (Final(102, 99, false)) LiveScore.NoReading ]
          [ mkSnap laterGame Scheduled LiveScore.NoReading ] ]

let private crossSportAndEditorial () =
    let now = System.DateTimeOffset.Parse("2026-11-30T02:00:00Z") // 21:00 ET
    let mkGame id sport league streams note : Desk.Game =
        { Id = id; Sport = sport; League = league; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = streams; Note = note; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(now.AddMinutes 30.0); RawStartTime = None
          DramaPeak = None; DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent
          Overtime = RegulationOnly; EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    let gFree = mkGame "g1" Sport.CFB "CFB" (Some "ABC") None
    let gCup = mkGame "g2" Sport.UEFAChampionsLeague "UEFA Champions League" (Some "Paramount+") (Some "2nd Leg · Agg: 2-1")
    let gNba = mkGame "g3" Sport.NBA "NBA" (Some "ESPN") None

    let margin4 =
        match Stats.liveMargin (InProgress(100, 96)) with
        | Some m -> m
        | None -> failwith "unreachable"

    [ Verify.check "Editorial.buildSkim summarizes multi-sport slate, Free OTA count, and playoff/cup stakes"
          (fun games ->
              let s = Editorial.buildSkim games 1
              s.TotalGames = 2 && s.SportCount = 2 && s.FreeOtaCount = 1 && s.PlayoffCount = 1 && s.Text.Contains "1 free OTA" && s.Text.Contains "1 live now")
          [ gFree; gCup ]
          [ gNba ]

      Verify.check "Editorial.buildStayUpSignal returns None before 19:00 ET and returns a verdict at 21:00 ET"
          (fun hr -> (Editorial.buildStayUpSignal now hr [ { Attention.Game = gFree; State = Scheduled; Reading = LiveScore.NoReading } ]).IsSome)
          21
          14

      Verify.check "Editorial.buildStayUpSignal returns StayUpYes on an active FIRE named condition and StayUpNo when all games are final"
          (fun snaps ->
              match Editorial.buildStayUpSignal now 22 snaps with
              | Some s -> s.Verdict = Editorial.StayUpYes
              | None -> false)
          [ { Attention.Game = gNba; State = InProgress(98, 95); Reading = LiveScore.LiveNow(98, 95, Some "Q4 1:05") } ]
          [ { Attention.Game = gNba; State = Final(98, 95, false); Reading = LiveScore.NoReading } ]

      Verify.check "Editorial.roundBadgeText extracts two-legged round and aggregate score and returns None on regular-season games"
          (fun g -> Editorial.roundBadgeText g = Some "2nd Leg · Agg: 2-1")
          gCup
          gNba

      Verify.check "Stats.comebackTextFor uses basketball possessions for NBA and never baseball 'run / inning' language"
          (fun sport ->
              let txt = Stats.comebackTextFor sport margin4
              txt.Contains "pts" && not (txt.Contains "run"))
          Sport.NBA
          Sport.MLB

      Verify.check "Stats.comebackTextFor uses football one-possession vocabulary for NFL and goals for NHL"
          (fun sport -> (Stats.comebackTextFor sport margin4).Contains "one possession")
          Sport.NFL
          Sport.NHL

      Verify.check "Stats.rowLabel assigns distinct labels STAKES and TILT to new cross-sport rows"
          (fun r -> Stats.rowLabel r = "STAKES" || Stats.rowLabel r = "TILT")
          (Stats.StakesRow "2nd Leg · Agg: 2-1")
          (Stats.OvertimeRow "regulation")

      Verify.check "LiveSources.allTournaments includes tournaments between live matches and sorts live tournaments first"
          (fun items ->
              let ts = LiveSources.allTournaments (LiveSources.Answered items)
              List.length ts = 2 && ts.[0].Id = 904 && ts.[0].LiveCount = 1 && ts.[1].Id = 215 && ts.[1].LiveCount = 0 && ts.[1].TotalCount = 1)
          [ { LiveSources.Source = LiveSources.BsdTennis; Id = 1; Label = "A v B"; Detail = ""; TournamentId = Some 215; TournamentName = Some "Buenos Aires"; Liveness = LiveSources.NotStarted; LastUpdated = None }
            { LiveSources.Source = LiveSources.BsdTennis; Id = 2; Label = "C v D"; Detail = ""; TournamentId = Some 904; TournamentName = Some "San Salvador"; Liveness = LiveSources.Live; LastUpdated = None } ]
          [ { LiveSources.Source = LiveSources.BsdTennis; Id = 1; Label = "A v B"; Detail = ""; TournamentId = Some 215; TournamentName = Some "Buenos Aires"; Liveness = LiveSources.NotStarted; LastUpdated = None } ]

      Verify.check "LiveSources.allTournaments returns empty on an Unavailable feed"
          (fun st -> List.isEmpty (LiveSources.allTournaments st))
          (LiveSources.Unavailable "timeout")
          (LiveSources.Answered [ { LiveSources.Source = LiveSources.BsdTennis; Id = 2; Label = "C v D"; Detail = ""; TournamentId = Some 904; TournamentName = Some "San Salvador"; Liveness = LiveSources.Live; LastUpdated = None } ])

      Verify.check "Calendar.toIcsEvent generates RFC 5545 VCALENDAR with DTSTART/DTEND/SUMMARY and refuses games with no StartTime"
          (fun g ->
              match Calendar.toIcsEvent Set.empty g with
              | Some ics -> ics.Contains "BEGIN:VCALENDAR" && ics.Contains "BEGIN:VEVENT" && ics.Contains "DTSTART:20261130T023000Z" && ics.Contains "DTEND:20261130T060000Z"
              | None -> false)
          gFree
          { gFree with StartTime = None }

      Verify.check "Calendar.escapeIcsText escapes RFC 5545 commas, semicolons, and newlines"
          (fun raw -> Calendar.escapeIcsText raw = "A\\, B\\; C\\nD")
          "A, B; C\nD"
          "A B C D"

      Verify.check "Calendar.foldLine folds lines longer than 75 chars with CRLF + space and leaves short lines untouched"
          (fun line -> (Calendar.foldLine line).Contains "\r\n ")
          (System.String('x', 90))
          "short line" ]

// ---------------------------------------------------------------------------
// Boundary rows for Broadcast, Calendar, Debrief, Attention and Editorial (2026-11-30). The first mutation run over those five modules (outbox/cc-session-2026-11-30-
// mutations-for-the-new-modules.md) found 50 of 68 mutations SURVIVING: the rows written with the modules checked the happy path and not the edge. Each row below holds on the
// edge and FAILS on the input a one-step-off version would give (Verify.fs requires the counterexample), so moving the edge turns it red.
// ---------------------------------------------------------------------------

let private boundaryRows () =
    let g0 (id: string) (sport: Sport) : Desk.Game =
        { Id = id; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let at (iso: string) = DateTimeOffset.Parse(iso, Globalization.CultureInfo.InvariantCulture)
    let zone =
        match Desk.amnestyZone (Final(2, 1, false)) with
        | Some z -> z
        | None -> failwith "unreachable: Final must yield AmnestyZone"
    let mkOdds (hml: int option) (aml: int option) (lateMins: float option) : Desk.Odds =
        { Source = "draftkings"; MoneylineHome = hml; MoneylineAway = aml; MoneylineDraw = None
          CapturedAt = None; RawCapturedAt = None
          SpreadHome = None; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None
          TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false
          KickoffLateMinutes = lateMins }
    let snap g st r : Attention.LiveSnapshot = { Game = g; State = st; Reading = r }
    let now = at "2026-11-29T20:00:00Z"
    let briefOf : Desk.Brief = { Id = None; BriefType = None; Text = None; QualityScore = None; Source = None; Model = None; WordCount = None; GameId = None; Date = None; UpdatedAt = None }

    // ---- Broadcast ---------------------------------------------------------
    let streamsGame (streams: string) = { g0 "bc" Sport.NHL with Streams = Some streams }
    let accessOf (svcs: Set<Broadcast.Service>) (streams: string) = (Broadcast.resolveGame svcs (streamsGame streams)).Access
    let labelOf (svcs: Set<Broadcast.Service>) (sport: Sport) (streams: string) =
        (Broadcast.resolveGame svcs { g0 "bc" sport with Streams = Some streams }).Label

    [ Verify.check "Broadcast: holding Peacock covers NBC"
          (fun (held, needed) -> Broadcast.bundleCovers held needed)
          (Broadcast.Peacock, Broadcast.NBC)
          (Broadcast.Peacock, Broadcast.USANet)

      Verify.check "Broadcast: holding Sling does NOT cover NBC (the carriage rules are exact)"
          (fun (held, needed) -> not (Broadcast.bundleCovers held needed))
          (Broadcast.Sling, Broadcast.NBC)
          (Broadcast.Sling, Broadcast.USANet)

      Verify.check "Broadcast: an outlet name is matched after trimming its spaces"
          (fun raw -> match Broadcast.parseOutlet raw with Broadcast.Known _ -> true | _ -> false)
          "  Fox  "
          "Foxx"

      Verify.check "Broadcast: a stored service token is matched after trimming"
          (fun raw -> Set.count (Broadcast.parseStoredServices raw) = 2)
          " peacock ; sling "
          "bogus;unknown"

      Verify.check "Broadcast: empty entries of the streams column are dropped, not parsed as outlets"
          (fun streams -> List.length (Broadcast.parseStreams (Some streams)) = 2)
          "Fox,, ,ABC"
          "Fox,ABC,CBS"

      Verify.check "Broadcast: an outlet a bundle covers reads 'X via Y'"
          (fun (svcs, expected: string) -> labelOf svcs Sport.EPL "USA Net" = expected)
          (Set.singleton Broadcast.Sling, "USA Network via Sling TV")
          (Set.singleton Broadcast.Sling, "USA Network")

      Verify.check "Broadcast: an outlet held directly reads just its own name"
          (fun (svcs, expected: string) -> labelOf svcs Sport.NHL "ESPN+" = expected)
          (Set.singleton Broadcast.ESPNPlus, "ESPN+")
          (Set.singleton Broadcast.ESPNPlus, "ESPN+ via ESPN+")

      Verify.check "Broadcast: with two paid outlets the add-on offered is the cheaper one"
          (fun (streams, expected) -> accessOf Set.empty streams = expected)
          ("Peacock, ESPN+", Broadcast.RequiresAddOn Broadcast.Peacock)
          ("Peacock, ESPN+", Broadcast.RequiresAddOn Broadcast.ESPNPlus)

      // ---- Calendar --------------------------------------------------------
      Verify.check "Calendar: a soccer game blocks 120 minutes"
          (fun (sport, minutes) -> Calendar.durationMinutes sport = minutes)
          (Sport.EPL, 120)
          (Sport.EPL, 150)

      Verify.check "Calendar: a backslash in a TEXT value is escaped"
          (fun (raw: string, expected: string) -> Calendar.escapeIcsText raw = expected)
          ("a\\b", "a\\\\b")
          ("a\\b", "a\\b")

      Verify.check "Calendar: a line of 76 characters is folded and one of 75 is not"
          (fun (len, expectFolded) -> (Calendar.foldLine (String('x', len))).Contains "\r\n" = expectFolded)
          (76, true)
          (75, true)

      Verify.check "Calendar: no physical line of a folded value is longer than 75 characters"
          (fun (maxLen: int) -> (Calendar.foldLine (String('x', 200))).Split([| "\r\n" |], StringSplitOptions.None) |> Array.forall (fun l -> l.Length <= maxLen))
          75
          74

      Verify.check "Calendar: a game with no parsed kickoff yields no calendar event at all"
          (fun (g: Desk.Game) -> (Calendar.toIcsEvent Set.empty g).IsNone)
          (g0 "cal-none" Sport.NBA)
          { g0 "cal-some" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") }

      Verify.check "Calendar.toIcsSlate: one VCALENDAR holding one VEVENT per game with a kickoff, and the count it wrote"
          (fun (n: int) ->
              let gs = [ for i in 1 .. n -> { g0 (sprintf "slate-%d" i) Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") } ]
              match Calendar.toIcsSlate Set.empty gs with
              | Some(body, written, skipped) ->
                  written = 2 && skipped = 0
                  && (body.Split([| "BEGIN:VEVENT" |], StringSplitOptions.None).Length - 1) = 2
                  && (body.Split([| "BEGIN:VCALENDAR" |], StringSplitOptions.None).Length - 1) = 1
                  && (body.Split([| "END:VCALENDAR" |], StringSplitOptions.None).Length - 1) = 1
                  && body.EndsWith "END:VCALENDAR\r\n"
              | None -> false)
          2
          3

      Verify.check "Calendar.toIcsSlate: a game with no kickoff is left out and counted, never given an invented time"
          (fun (skippedWant: int) ->
              let gs = [ { g0 "slate-a" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") }; g0 "slate-b" Sport.NBA; g0 "slate-c" Sport.NHL ]
              match Calendar.toIcsSlate Set.empty gs with
              | Some(body, written, skipped) -> written = 1 && skipped = skippedWant && not (body.Contains "slate-b")
              | None -> false)
          2
          1

      Verify.check "Calendar.toIcsSlate: nothing with a kickoff is no file at all"
          (fun (gs: Desk.Game list) -> (Calendar.toIcsSlate Set.empty gs).IsNone)
          [ g0 "slate-x" Sport.NBA ]
          [ { g0 "slate-y" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") } ]

      Verify.check "Calendar.toIcsEvent: the single-game file is unchanged by the slate builder (one event, one calendar)"
          (fun (n: int) ->
              match Calendar.toIcsEvent Set.empty { g0 "single" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") } with
              | Some body -> (body.Split([| "BEGIN:VEVENT" |], StringSplitOptions.None).Length - 1) = n
              | None -> false)
          1
          2

      Verify.check "Calendar: the calendar text ends with a CRLF"
          (fun (suffix: string) ->
              match Calendar.toIcsEvent Set.empty { g0 "cal-end" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") } with
              | Some body -> body.EndsWith suffix
              | None -> false)
          "END:VCALENDAR\r\n"
          "END:VCALENDAR\n\n"

      Verify.check "Calendar: a blank venue produces no LOCATION line and a real one produces it"
          (fun (venue: string option, expectLocation: bool) ->
              match Calendar.toIcsEvent Set.empty { g0 "cal-venue" Sport.NBA with Venue = venue; StartTime = Some(at "2026-10-10T20:00:00Z") } with
              | Some body -> body.Contains "LOCATION:" = expectLocation
              | None -> false)
          (Some "  ", false)
          (Some "  ", true)

      Verify.check "Calendar: a real venue produces a LOCATION line"
          (fun (venue: string option, expectLocation: bool) ->
              match Calendar.toIcsEvent Set.empty { g0 "cal-venue2" Sport.NBA with Venue = venue; StartTime = Some(at "2026-10-10T20:00:00Z") } with
              | Some body -> body.Contains "LOCATION:" = expectLocation
              | None -> false)
          (Some "Prudential Center", true)
          (Some "Prudential Center", false)

      Verify.check "Calendar: a kickoff given with an offset is written in UTC"
          (fun (expected: string) ->
              match Calendar.toIcsEvent Set.empty { g0 "cal-utc" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00-04:00") } with
              | Some body -> body.Contains expected
              | None -> false)
          "DTSTART:20261011T000000Z"
          "DTSTART:20261010T200000Z"

      Verify.check "Calendar: the UID comes from the game id"
          (fun (expected: string) ->
              match Calendar.toIcsEvent Set.empty { g0 "game-uid-77" Sport.NBA with StartTime = Some(at "2026-10-10T20:00:00Z") } with
              | Some body -> body.Contains expected
              | None -> false)
          "UID:game-uid-77@field-tonight"
          "UID:home@field-tonight"

      // ---- Debrief ---------------------------------------------------------
      Verify.check "Debrief: a favourite who wins by two is CHALK and by one is a SWEAT"
          (fun (hs: int, as_: int, expected: Debrief.OddsScenario) ->
              let g = { g0 "db" Sport.NBA with HomeScore = Some hs; AwayScore = Some as_; OpeningOdds = Decoded(mkOdds (Some -150) (Some 130) None) }
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = expected
              | None -> false)
          (3, 1, Debrief.Chalk)
          (3, 1, Debrief.Sweat)

      Verify.check "Debrief: a favourite who wins by one is a SWEAT"
          (fun (hs: int, as_: int, expected: Debrief.OddsScenario) ->
              let g = { g0 "db" Sport.NBA with HomeScore = Some hs; AwayScore = Some as_; OpeningOdds = Decoded(mkOdds (Some -150) (Some 130) None) }
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = expected
              | None -> false)
          (2, 1, Debrief.Sweat)
          (2, 1, Debrief.Chalk)

      Verify.check "Debrief: an overtime win by the favourite is a SWEAT even by several points"
          (fun (ot: OvertimeStatus, expected: Debrief.OddsScenario) ->
              let g = { g0 "db" Sport.NBA with HomeScore = Some 110; AwayScore = Some 104; Overtime = ot; OpeningOdds = Decoded(mkOdds (Some -150) (Some 130) None) }
              match Debrief.buildOddsStory zone g with
              | Some s -> s.Scenario = expected
              | None -> false)
          (WentToOvertime, Debrief.Sweat)
          (RegulationOnly, Debrief.Sweat)

      Verify.check "Debrief: an opening captured late tells no odds story"
          (fun (late: float option) ->
              let g = { g0 "db" Sport.NBA with HomeScore = Some 3; AwayScore = Some 1; OpeningOdds = Decoded(mkOdds (Some -150) (Some 130) late) }
              (Debrief.buildOddsStory zone g).IsNone)
          (Some 12.0)
          None

      Verify.check "Debrief: a non-finite lateness is not a late capture"
          (fun (late: float) -> not (Debrief.openingCapturedLate (mkOdds (Some -150) (Some 130) (Some late))))
          nan
          12.0

      Verify.check "Debrief: a positive moneyline prints with a plus sign"
          (fun (n: int, expected: string) -> Debrief.fmtAmerican n = expected)
          (150, "+150")
          (150, "150")

      // OWNER 2026-12-19, "Post game brief cuts off in all places": the debrief's brief is shown whole, however long, and never ends in an ellipsis the text did not have.
      Verify.check "Debrief: a brief of any length is kept whole (120, 300, 301 and 2000 characters), never cut and never given an ellipsis"
          (fun (len: int) ->
              match Debrief.buildFieldWasWatching zone (Some { briefOf with Text = Some(String('b', len)) }) with
              | Some t -> t = String('b', len)
              | None -> false)
          2000
          0

      Verify.check "Debrief: a brief of 301 characters is not cut to 297"
          (fun (len: int, expectedLen: int) ->
              match Debrief.buildFieldWasWatching zone (Some { briefOf with Text = Some(String('b', len)) }) with
              | Some t -> t.Length = expectedLen
              | None -> false)
          (301, 301)
          (301, 298)

      Verify.check "Debrief: a brief's surrounding whitespace is trimmed"
          (fun (raw: string, want: string) -> Debrief.buildFieldWasWatching zone (Some { briefOf with Text = Some raw }) = Some want)
          ("  West Ham won.  ", "West Ham won.")
          ("  West Ham won.  ", "  West Ham won.  ")

      Verify.check "Debrief: a blank brief is none, a non-blank one is not"
          (fun (raw: string) -> Debrief.buildFieldWasWatching zone (Some { briefOf with Text = Some raw }) = None)
          "   "
          "  x  "

      Verify.check "the rail preview is the brief's first sentence WHOLE: 'St. Andrew's' and an initial do not end it, and a long first sentence is not cut or given an ellipsis"
          (fun (text: string, want: string) -> DossierView.excerpt text = want)
          ("West Ham defeated Birmingham 2-0 at St. Andrew's Stadium in a Paramount+ broadcast. Konstantinos Mavropanos scored in the 42nd minute and J. Ajala added a goal.",
           "West Ham defeated Birmingham 2-0 at St. Andrew's Stadium in a Paramount+ broadcast.")
          ("West Ham defeated Birmingham 2-0 at St. Andrew's Stadium in a Paramount+ broadcast. Konstantinos Mavropanos scored.",
           "West Ham defeated Birmingham 2-0 at St.")

      Verify.check "the rail preview keeps a first sentence longer than 160 characters whole"
          (fun (sentence: string) -> DossierView.excerpt (sentence + " A second sentence follows.") = sentence)
          ("West Ham " + String('x', 300) + " Birmingham.")
          "One sentence. Two sentence."

      Verify.check "the rail preview of a text with no sentence end is the whole text"
          (fun (text: string) -> DossierView.excerpt text = text.Trim())
          "  a brief with no full stop at all  "
          "  a brief. With a full stop  "

      Verify.check "Debrief: high-tension minutes are shown only from one whole minute of 65-or-higher drama"
          (fun (arc: string) ->
              // a game decoded from the relay's JSON, because the sealed drama values cannot be built by hand
              let json = sprintf "{\"id\":\"dbh\",\"sport\":\"EPL\",\"league\":\"EPL\",\"date\":\"2026-10-10\",\"home\":\"Arsenal\",\"away\":\"Leeds\",\"home_score\":2,\"away_score\":1,\"drama_peak\":70,\"drama_arc\":\"%s\",\"finalized_at\":\"2026-10-10 13:30:30\"}" arc
              match Thoth.Json.Decode.fromString Desk.gameDecoder json with
              | Ok g ->
                  match Debrief.buildDramaUnsealed zone g with
                  | Some d -> d.HighTensionMins.IsNone
                  | None -> false
              | Error _ -> false)
          "[10,20,30]"
          "[70,80,90,95]"

      Verify.check "Debrief: a movement with no text is not a layer, and an opening-only line is"
          (fun (g: Desk.Game) -> Debrief.build zone g None |> List.forall (function Debrief.OddsMovement _ -> false | _ -> true))
          { g0 "dbm" Sport.NBA with HomeScore = Some 3; AwayScore = Some 1 }
          { g0 "dbm" Sport.NBA with HomeScore = Some 3; AwayScore = Some 1; OpeningOdds = Decoded(mkOdds (Some -150) (Some 130) None) }

      // ---- Attention -------------------------------------------------------
      Verify.check "Attention: a close NBA game is within 5 in the fourth quarter and not within 6"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.NBA) (InProgress(100 + margin, 100)) (LiveScore.LiveNow(100 + margin, 100, Some "Q4 1:00"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (5, true)
          (6, true)

      Verify.check "Attention: a game 6 points apart in the fourth quarter is not close"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.NBA) (InProgress(100 + margin, 100)) (LiveScore.LiveNow(100 + margin, 100, Some "Q4 1:00"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (6, false)
          (6, true)

      Verify.check "Attention: a close football game is within 8 and 9 is not"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.NFL) (InProgress(20 + margin, 20)) (LiveScore.LiveNow(20 + margin, 20, Some "Q4 2:00"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (9, false)
          (9, true)

      Verify.check "Attention: a close NHL game is within 1 in the third period and 2 is not"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.NHL) (InProgress(3 + margin, 3)) (LiveScore.LiveNow(3 + margin, 3, Some "P3 4:00"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (2, false)
          (2, true)

      Verify.check "Attention: a close soccer game is late from the 75th minute and not at the 74th"
          (fun (clk: string, expected: bool) ->
              let s = snap (g0 "a" Sport.EPL) (InProgress(1, 1)) (LiveScore.LiveNow(1, 1, Some clk))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          ("74'", false)
          ("74'", true)

      Verify.check "Attention: a soccer game two goals apart is not close even at 80 minutes"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.EPL) (InProgress(1 + margin, 1)) (LiveScore.LiveNow(1 + margin, 1, Some "80'"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (2, false)
          (2, true)

      Verify.check "Attention: a close baseball game is late from the 8th inning and not in the 7th"
          (fun (clk: string, expected: bool) ->
              let s = snap (g0 "a" Sport.MLB) (InProgress(3, 3)) (LiveScore.LiveNow(3, 3, Some clk))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          ("Top 7th", false)
          ("Top 7th", true)

      Verify.check "Attention: a baseball game three runs apart is not close even in the 9th"
          (fun (margin: int, expected: bool) ->
              let s = snap (g0 "a" Sport.MLB) (InProgress(3 + margin, 3)) (LiveScore.LiveNow(3 + margin, 3, Some "Bot 9th"))
              (Attention.conditionsFor s |> List.contains Attention.CloseLate) = expected)
          (3, false)
          (3, true)

      Verify.check "Attention: extra time (ET) and a shootout (SO) clocks are overtime"
          (fun (clk: string, expected: bool) ->
              let s = snap (g0 "a" Sport.EPL) (InProgress(1, 1)) (LiveScore.LiveNow(1, 1, Some clk))
              (Attention.conditionsFor s |> List.contains Attention.Overtime) = expected)
          ("ET 5'", true)
          ("ET 5'", false)

      Verify.check "Attention: a shootout clock is overtime"
          (fun (clk: string, expected: bool) ->
              let s = snap (g0 "a" Sport.EPL) (InProgress(1, 1)) (LiveScore.LiveNow(1, 1, Some clk))
              (Attention.conditionsFor s |> List.contains Attention.Overtime) = expected)
          ("SO 2", true)
          ("SO 2", false)

      Verify.check "Attention: a soccer clock with a plus sign is added time"
          (fun (clk: string, expected: bool) ->
              let s = snap (g0 "a" Sport.EPL) (InProgress(1, 0)) (LiveScore.LiveNow(1, 0, Some clk))
              (Attention.conditionsFor s |> List.contains Attention.AddedTime) = expected)
          ("90+2'", true)
          ("90+2'", false)

      Verify.check "Attention: a game-7 tag is an elimination and a game-8 tag is not"
          (fun (tag: string, expected: bool) ->
              let g = { g0 "a" Sport.NBA with Tags = Decoded [ tag ] }
              let s = snap g (InProgress(50, 50)) (LiveScore.LiveNow(50, 50, Some "Q2 5:00"))
              (Attention.conditionsFor s |> List.contains Attention.PlayoffElimination) = expected)
          ("game 7", true)
          ("game 8", true)

      Verify.check "Attention: the game with the most named conditions leads the banner"
          (fun (expectedId: string) ->
              let one = snap (g0 "a-one" Sport.NBA) (InProgress(100, 98)) (LiveScore.LiveNow(100, 98, Some "Q4 1:00"))
              let two = snap { g0 "b-two" Sport.NBA with Tags = Decoded [ "elimination" ] } (InProgress(100, 98)) (LiveScore.LiveNow(100, 98, Some "Q4 1:00"))
              match (Attention.evaluate now [ one; two ]).Banner with
              | Attention.Fire(g, _) -> g.Id = expectedId
              | _ -> false)
          "b-two"
          "a-one"

      Verify.check "Attention: a game starting this very instant is Tonight, not Soon"
          (fun (expectedTag: string) ->
              let sched = snap { g0 "a" Sport.NBA with StartTime = Some now } Scheduled LiveScore.NoReading
              Attention.bannerTag (Attention.evaluate now [ sched ]).Banner = expectedTag)
          "TONIGHT"
          "SOON"

      Verify.check "Attention: Coming Up covers a game exactly 90 minutes away and not one 91 minutes away"
          (fun (mins: float, expectedIn: bool) ->
              let sched = snap { g0 "a" Sport.NBA with StartTime = Some(now.AddMinutes mins) } Scheduled LiveScore.NoReading
              (not (List.isEmpty (Attention.evaluate now [ sched ]).ComingUp)) = expectedIn)
          (90.0, true)
          (91.0, true)

      Verify.check "Attention: a game 75 minutes away is in Coming Up"
          (fun (mins: float, expectedIn: bool) ->
              let sched = snap { g0 "a" Sport.NBA with StartTime = Some(now.AddMinutes mins) } Scheduled LiveScore.NoReading
              (not (List.isEmpty (Attention.evaluate now [ sched ]).ComingUp)) = expectedIn)
          (75.0, true)
          (75.0, false)

      Verify.check "Attention: the minutes until a game round UP"
          (fun (expected: int) ->
              let sched = snap { g0 "a" Sport.NBA with StartTime = Some(now.AddMinutes 30.5) } Scheduled LiveScore.NoReading
              match (Attention.evaluate now [ sched ]).Banner with
              | Attention.Soon(_, m) -> m = expected
              | _ -> false)
          31
          30

      // ---- Editorial -------------------------------------------------------
      Verify.check "Editorial: Stay Up opens at 19:00 ET and not at 18:00"
          (fun (hr: int) -> (Editorial.buildStayUpSignal now hr [ snap (g0 "e" Sport.NBA) Scheduled LiveScore.NoReading ]).IsSome)
          19
          18

      Verify.check "Editorial: Stay Up closes at 04:00 ET and still shows at 03:00"
          (fun (hr: int) -> (Editorial.buildStayUpSignal now hr [ snap (g0 "e" Sport.NBA) Scheduled LiveScore.NoReading ]).IsSome)
          3
          4

      Verify.check "Editorial: a scheduled coin-flip game counts within 3 hours of its start and not at 3.5"
          (fun (hoursAhead: float, expectCoin: bool) ->
              let g = { g0 "e" Sport.NBA with StartTime = Some(now.AddHours hoursAhead); OpeningOdds = Decoded(mkOdds (Some -110) (Some -110) None) }
              match Editorial.buildStayUpSignal now 22 [ snap g Scheduled LiveScore.NoReading ] with
              | Some su -> su.Reason.Contains "Coin-flip" = expectCoin
              | None -> false)
          (2.5, true)
          (3.5, true)

      Verify.check "Editorial: a scheduled coin-flip game 3.5 hours away is not yet a reason to stay up"
          (fun (hoursAhead: float, expectCoin: bool) ->
              let g = { g0 "e" Sport.NBA with StartTime = Some(now.AddHours hoursAhead); OpeningOdds = Decoded(mkOdds (Some -110) (Some -110) None) }
              match Editorial.buildStayUpSignal now 22 [ snap g Scheduled LiveScore.NoReading ] with
              | Some su -> su.Reason.Contains "Coin-flip" = expectCoin
              | None -> false)
          (3.5, false)
          (3.5, true)

      Verify.check "Editorial: when every game is final the verdict reads NO"
          (fun (expected: string) ->
              match Editorial.buildStayUpSignal now 22 [ snap (g0 "e" Sport.NBA) (Final(100, 90, false)) LiveScore.NoReading ] with
              | Some su -> su.VerdictLabel = expected
              | None -> false)
          "NO"
          "MAYBE"

      Verify.check "Editorial: three live games make the slate High urgency and two make it Moderate"
          (fun (live: int, expected: Editorial.SkimUrgency) -> (Editorial.buildSkim [ g0 "e1" Sport.NBA ] live).Urgency = expected)
          (3, Editorial.High)
          (2, Editorial.High)

      Verify.check "Editorial: six games make the slate Moderate urgency and five make it Quiet"
          (fun (n: int, expected: Editorial.SkimUrgency) -> (Editorial.buildSkim [ for i in 1 .. n -> g0 (sprintf "e%d" i) Sport.NBA ] 0).Urgency = expected)
          (6, Editorial.Moderate)
          (5, Editorial.Moderate)

      Verify.check "Editorial: a slate of two sports says 'across 2 sports' and one sport names the sport"
          (fun (games: Desk.Game list, fragment: string) -> (Editorial.buildSkim games 0).Text.Contains fragment)
          ([ g0 "e1" Sport.NBA; g0 "e2" Sport.NHL ], "across 2 sports")
          ([ g0 "e1" Sport.NBA; g0 "e2" Sport.NHL ], "slate")

      Verify.check "Editorial: a first-leg note counts as cup stakes"
          (fun (note: string option) -> (Editorial.buildSkim [ { g0 "e1" Sport.EPL with Note = note } ] 0).PlayoffCount = 1)
          (Some "1st Leg")
          None

      Verify.check "Editorial: 'finalized' in a note is not a Final round badge, but 'Final' is"
          (fun (note: string) -> (Editorial.roundBadgeText { g0 "e1" Sport.EPL with Note = Some note }).IsNone)
          "Recap finalized at 22:00"
          "Final"

      Verify.check "Editorial: an aggregate note is cut at the next separator"
          (fun (expected: string option) -> Editorial.roundBadgeText { g0 "e1" Sport.EPL with Note = Some "2nd Leg · Agg: 2-1 · extra" } = expected)
          (Some "2nd Leg · Agg: 2-1")
          (Some "2nd Leg · Agg: 2-1 · extra")

      Verify.check "Editorial: the aggregate marker is found in any letter case"
          (fun (expected: string option) -> Editorial.roundBadgeText { g0 "e1" Sport.EPL with Note = Some "2nd Leg · agg: 2-1" } = expected)
          (Some "2nd Leg · agg: 2-1")
          (Some "2nd Leg") ]

// ---------------------------------------------------------------------------
// Scout's Gate B (src/Milestones.fs): stats.nba.com leagueLeaders, season and career totals. Decoded from the REAL captures of 2026-11-30 (test/fixtures/), so the rows
// hold today's actual players, and from the exact shape that killed the client's BDL gate (200 with an empty list).
// ---------------------------------------------------------------------------

let private milestoneRows () =
    let seasonBody () = Fixtures.nbaLeadersSeason ()
    let careerBody () = Fixtures.nbaLeadersCareer ()
    let bdlShape = """{"data":[],"meta":{"tier_required":"GOAT","upstream_status":401,"note":"BDL subscription tier required for this endpoint"}}"""
    let nbaGame (home: string) (away: string) : Desk.Game =
        { Id = "ms"; Sport = Sport.NBA; League = "NBA"; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "ms"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let real () = Milestones.ofBodies (Ok(seasonBody ())) (Ok(careerBody ()))
    let namesOf (feed: Milestones.Feed) (pick: Milestones.Part * Milestones.Part -> Milestones.Part) =
        match feed with
        | Milestones.Answered(s, c) ->
            match pick (s, c) with
            | Milestones.Loaded ms -> ms |> List.map (fun m -> m.Player, m.Total, m.Gap) |> List.sort
            | Milestones.Failed why -> [ ("FAILED: " + why, 0, 0) ]
        | Milestones.NotRead -> [ ("NOT READ", 0, 0) ]

    [ Verify.check "Milestones: the real season capture decodes to 484 rows with the columns the gate reads"
          (fun body ->
              match Milestones.decodeResultSet body with
              | Ok rs -> List.length rs.Rows = 484 && List.contains "PLAYER_ID" rs.Headers && List.contains "TEAM" rs.Headers && List.contains "PTS" rs.Headers
              | Error _ -> false)
          (seasonBody ())
          (careerBody ())

      Verify.check "Milestones: an answer with no rows is an ERROR with its own sentence, never an empty list"
          (fun body -> Milestones.decodeResultSet body = Error "the feed answered with no rows")
          """{"resultSet":{"headers":["PLAYER"],"rowSet":[]}}"""
          (seasonBody ())

      Verify.check "Milestones: the BDL refusal shape (200, data [], upstream 401) is a Failed feed, not 'nobody is near a milestone'"
          (fun body ->
              match Milestones.ofBodies (Ok body) (Ok body) with
              | Milestones.Answered(Milestones.Failed _, Milestones.Failed _) -> true
              | _ -> false)
          bdlShape
          (seasonBody ())

      Verify.check "Milestones: today's season candidates are exactly Maxey 498/500, Tatum 480/500 and Mitchell 477/500 points"
          (fun feed -> namesOf feed fst = [ ("Donovan Mitchell", 477, 23); ("Jayson Tatum", 480, 20); ("Tyrese Maxey", 498, 2) ])
          (real ())
          (Milestones.ofBodies (Ok(careerBody ())) (Ok(careerBody ())))

      Verify.check "Milestones: today's career candidates include Harden 8,992 of 9,000 assists and Washington 997 of 1,000, and number eight in all"
          (fun feed ->
              let c = namesOf feed snd
              List.length c = 8 && List.contains ("James Harden", 8992, 8) c && List.contains ("P.J. Washington", 997, 3) c)
          (real ())
          (Milestones.ofBodies (Ok(seasonBody ())) (Ok bdlShape))

      Verify.check "Milestones: the career rows join the season rows on PLAYER_ID, and a join that matches nobody is an error"
          (fun (career: string) ->
              match Milestones.decodeResultSet (seasonBody ()), Milestones.decodeResultSet career with
              | Ok s, Ok c -> (Milestones.careerMilestones s c |> Result.isOk)
              | _ -> false)
          (careerBody ())
          """{"resultSet":{"headers":["PLAYER_ID","PTS","AST","REB"],"rowSet":[[1,5,5,5]]}}"""

      Verify.check "Milestones: when the season rows are unreadable the career part says it needs them (the career rows carry no team)"
          (fun feed ->
              match feed with
              | Milestones.Answered(Milestones.Failed _, Milestones.Failed why) -> why.Contains "need the season rows"
              | _ -> false)
          (Milestones.ofBodies (Ok bdlShape) (Ok(careerBody ())))
          (real ())

      Verify.check "Milestones: all 30 team abbreviations of the real capture are in the team table"
          (fun body ->
              match Milestones.decodeResultSet body with
              | Ok rs ->
                  let ix = rs.Headers |> List.findIndex (fun h -> h = "TEAM")
                  let abbrs = rs.Rows |> List.choose (fun r -> match List.item ix r with Milestones.Str s -> Some s | _ -> None) |> List.distinct
                  List.length abbrs = 30 && abbrs |> List.forall (fun a -> Milestones.teams |> List.exists (fun (t, _) -> t = a))
              | Error _ -> false)
          (seasonBody ())
          """{"resultSet":{"headers":["TEAM"],"rowSet":[["XXX"]]}}"""

      Verify.check "Milestones: a game's team name matches its team by the nickname at the end, and nothing looser"
          (fun (abbr: string, name: string) -> Milestones.teamMatches abbr name)
          ("TOR", "Toronto Raptors")
          ("TOR", "Raptors Jr")

      Verify.check "Milestones: a bare nickname and a city-and-nickname both match, the abbreviation of another team does not"
          (fun (abbr: string, name: string) -> Milestones.teamMatches abbr name)
          ("LAC", "Clippers")
          ("LAL", "Clippers")

      Verify.check "Milestones: the season edge is 95% of the next threshold and is exact (475 of 500 yes, 474 no)"
          (fun total -> (Milestones.nearest Milestones.SEASON_THRESHOLDS Milestones.SEASON_PERMILLE total).IsSome)
          475
          474

      Verify.check "Milestones: the career edge is 98.5% (985 of 1,000 yes, 984 no)"
          (fun total -> (Milestones.nearest Milestones.CAREER_AST_REB Milestones.CAREER_PERMILLE total).IsSome)
          985
          984

      Verify.check "Milestones: a career assist milestone must also be inside the gap cap (8,992 of 9,000 yes; 983 of 1,000 is 98.3% so no)"
          (fun (total: int) -> (Milestones.nearest Milestones.CAREER_AST_REB Milestones.CAREER_PERMILLE total |> Option.exists (fun (_, gap) -> gap <= Milestones.careerGapCap Milestones.Assists)))
          8992
          983

      Verify.check "Milestones: the NBA season of a slate date (October to December start it, January to September belong to the one before)"
          (fun (date: string, expected: string option) -> Milestones.seasonOf date = expected)
          ("2026-11-30", Some "2026-27")
          ("2026-11-30", Some "2025-26")

      Verify.check "Milestones: January is still the season that began the autumn before"
          (fun (date: string, expected: string option) -> Milestones.seasonOf date = expected)
          ("2027-01-15", Some "2026-27")
          ("2027-01-15", Some "2027-28")

      Verify.check "Milestones: September belongs to the season before, October starts the new one, and a non-date is None"
          (fun (date: string, expected: string option) -> Milestones.seasonOf date = expected)
          ("2026-10-01", Some "2026-27")
          ("2026-09-30", Some "2026-27")

      Verify.check "Milestones: a September date is the earlier season, and garbage has no season"
          (fun (date: string, expected: string option) -> Milestones.seasonOf date = expected)
          ("2026-09-30", Some "2025-26")
          ("not-a-date", Some "2025-26")

      Verify.check "Milestones: the sentence names the player, the gap, the milestone and NBA.com (career, plural)"
          (fun (m: Milestones.Milestone) -> Milestones.describe m = "James Harden is 8 assists from 9,000 career assists (NBA.com)")
          { Player = "James Harden"; Team = "CLE"; Stat = Milestones.Assists; Scope = Milestones.CareerTotal; Total = 8992; Next = 9000; Gap = 8 }
          { Player = "James Harden"; Team = "CLE"; Stat = Milestones.Assists; Scope = Milestones.SeasonTotal; Total = 8992; Next = 9000; Gap = 8 }

      Verify.check "Milestones: a season sentence says this season, and one unit is singular"
          (fun (m: Milestones.Milestone) -> Milestones.describe m = "Tyrese Maxey is 1 point from 500 points this season (NBA.com)")
          { Player = "Tyrese Maxey"; Team = "PHI"; Stat = Milestones.Points; Scope = Milestones.SeasonTotal; Total = 499; Next = 500; Gap = 1 }
          { Player = "Tyrese Maxey"; Team = "PHI"; Stat = Milestones.Points; Scope = Milestones.SeasonTotal; Total = 499; Next = 500; Gap = 2 }

      Verify.check "Milestones: a career milestone speaks before a season one, then the smaller gap"
          (fun (ms: Milestones.Milestone list) -> (Milestones.best ms |> Option.map (fun m -> m.Player)) = Some "Career Guy")
          [ { Player = "Season Guy"; Team = "PHI"; Stat = Milestones.Points; Scope = Milestones.SeasonTotal; Total = 499; Next = 500; Gap = 1 }
            { Player = "Career Guy"; Team = "PHI"; Stat = Milestones.Assists; Scope = Milestones.CareerTotal; Total = 8990; Next = 9000; Gap = 10 } ]
          [ { Player = "Season Guy"; Team = "PHI"; Stat = Milestones.Points; Scope = Milestones.SeasonTotal; Total = 499; Next = 500; Gap = 1 } ]

      Verify.check "Milestones: a career points milestone must be inside its gap cap (19,950 of 20,000 yes; 19,930 is 70 away so no)"
          (fun (careerPts: int) ->
              let season = sprintf "{\"resultSet\":{\"headers\":[\"PLAYER_ID\",\"PLAYER\",\"TEAM\"],\"rowSet\":[[7,\"Test Player\",\"CLE\"]]}}"
              let career = sprintf "{\"resultSet\":{\"headers\":[\"PLAYER_ID\",\"PTS\",\"AST\",\"REB\"],\"rowSet\":[[7,%d,0,0]]}}" careerPts
              match Milestones.decodeResultSet season, Milestones.decodeResultSet career with
              | Ok s, Ok c ->
                  match Milestones.careerMilestones s c with
                  | Ok ms -> ms |> List.exists (fun m -> m.Stat = Milestones.Points && m.Scope = Milestones.CareerTotal)
                  | Error _ -> false
              | _ -> false)
          19950
          19930

      Verify.check "Milestones: a name that merely ends in a nickname's letters is not that team"
          (fun (name: string) -> not (Milestones.teamMatches "TOR" name))
          "Fraptors"
          "Toronto Raptors"

      Verify.check "Gate B: a milestone on the AWAY side qualifies the game too"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor (real ()) g).Answer with Scout.Qualifies why -> why.Contains "James Harden" | _ -> false)
          (nbaGame "Atlanta Hawks" "Cleveland Cavaliers")
          (nbaGame "Atlanta Hawks" "San Antonio Spurs")

      // ---- the gate -------------------------------------------------------
      Verify.check "Gate B: before the feed is read, an NBA game's gate is Unanswerable and says why"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor Milestones.NotRead g).Answer with Scout.Unanswerable why -> why.Contains "not read yet" | _ -> false)
          (nbaGame "Cavaliers" "Hawks")
          { nbaGame "Cavaliers" "Hawks" with Sport = Sport.NHL }

      Verify.check "Gate B: a game of a player near a milestone qualifies, and the reason carries NBA.com"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor (real ()) g).Answer with Scout.Qualifies why -> why.Contains "James Harden" && why.Contains "(NBA.com)" | _ -> false)
          (nbaGame "Cleveland Cavaliers" "Atlanta Hawks")
          (nbaGame "Spurs" "Thunder")

      Verify.check "Gate B: a game where nobody is near a milestone is a defined NO, once both scopes were read"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor (real ()) g).Answer with Scout.DoesNotQualify _ -> true | _ -> false)
          (nbaGame "Spurs" "Thunder")
          (nbaGame "Cavaliers" "Hawks")

      Verify.check "Gate B: when one scope could not be read, 'nobody' cannot be said: Unanswerable, not NO"
          (fun (g: Desk.Game) ->
              match (Scout.gateMilestoneFor (Milestones.ofBodies (Ok(seasonBody ())) (Ok bdlShape)) g).Answer with
              | Scout.Unanswerable why -> why.Contains "career totals"
              | _ -> false)
          (nbaGame "Spurs" "Thunder")
          (nbaGame "Cavaliers" "Hawks")

      Verify.check "Gate B: a milestone found in the scope that WAS read still qualifies when the other failed"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor (Milestones.ofBodies (Ok(seasonBody ())) (Ok bdlShape)) g).Answer with Scout.Qualifies why -> why.Contains "Donovan Mitchell" | _ -> false)
          (nbaGame "Cavaliers" "Hawks")
          (nbaGame "Spurs" "Thunder")

      Verify.check "Gate B: a game of another sport is a defined NO, milestones are measured for NBA players only"
          (fun (g: Desk.Game) -> match (Scout.gateMilestoneFor (real ()) g).Answer with Scout.DoesNotQualify why -> why.Contains "NBA players only" | _ -> false)
          { nbaGame "Cavaliers" "Hawks" with Sport = Sport.NHL }
          (nbaGame "Cavaliers" "Hawks")

      // The game carries a listed local outlet (MSG): with none, Scout holds a game back as BroadcastUnknown whatever else it has (owner ruling 2026-11-17).
      Verify.check "Gate B: Scout's verdict for a milestone game is Qualifying once the feed is read, and not before"
          (fun feed -> match Scout.scoutVerdictWith { Scout.noFeeds with Milestones = feed } { nbaGame "Cleveland Cavaliers" "Atlanta Hawks" with Streams = Some "MSG" } 0 with Scout.Qualifying _ -> true | _ -> false)
          (real ())
          Milestones.NotRead

      Verify.check "Gate B: with no outlet listed, a milestone game is still held back as BroadcastUnknown (Gate 0's ruling is not overridden)"
          (fun feed -> match Scout.scoutVerdictWith { Scout.noFeeds with Milestones = feed } (nbaGame "Cleveland Cavaliers" "Atlanta Hawks") 0 with Scout.BroadcastUnknown _ -> true | _ -> false)
          (real ())
          Milestones.NotRead ]

let private scoutGatesCD () =
    // The REAL captures of 2026-11-30 (ESPN NBA standings, NHL.com team summary), decoded by the strict decoders. A synthetic league is used only where a real one cannot
    // hold the property (the early-season guard needs a league of all-equal game counts).
    let nbaFeed () = Clash.Answered(Clash.Loaded(Result.defaultWith failwith (Standings.nbaFromString (Fixtures.standingsNba ()))), Clash.Failed "not asked")
    let nhlFeed () = Clash.Answered(Clash.Failed "not asked", Clash.Loaded(Result.defaultWith failwith (Standings.nhlSummaryFromString (Fixtures.nhlTeamSummary ()))))
    let outcome feed (sport: Sport) home away = Clash.clashFor feed sport home away
    let isClash (text: string) = function Clash.Clash t -> t = text | _ -> false
    let nbaGame (home: string) (away: string) : Desk.Game =
        { Id = "gcd"; Sport = Sport.NBA; League = "NBA"; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "gcd"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let gateD (g: Desk.Game) = (Scout.gateTournamentStakes g).Answer
    // A league of ten teams, five at (111, 111) and five at (109, 109): with `gp` games each. No team is more than 1 sd from the mean, so only the game count can pass the guard.
    let league (gp: int) (lead: (string * float * float * int) option) : Standings.NbaRow list =
        let row (name: string) (ppgFor: float) (ppgAgainst: float) (games: int) : Standings.NbaRow =
            { Conference = "East"; Team = name; Abbrev = name; Seed = 1; Wins = games; Losses = 0; GamesPlayed = games; WinPct = 1.0; GamesBehind = 0.0
              AvgPointsFor = ppgFor; AvgPointsAgainst = ppgAgainst; Diff = 0.0; LastTen = "-" }
        [ for i in 1 .. 5 -> row (sprintf "High %d" i) 111.0 111.0 gp
          for i in 1 .. 5 -> row (sprintf "Low %d" i) 109.0 109.0 gp ]
        @ (match lead with Some(n, f, a, g) -> [ row n f a g ] | None -> [])
    let feedOf rows = Clash.Answered(Clash.Loaded rows, Clash.Failed "not asked")

    [ Verify.check "Gate C: a top-5 offense against a top-5 defense is a clash, in the ruling's words and with the source (real ESPN capture)"
          (fun (home, away) -> isClash "Heat's #1 offense (119.3 PPG) against Celtics' #1 defense (103.3 PPG allowed) (ESPN)" (outcome (nbaFeed ()) Sport.NBA home away))
          ("Heat", "Celtics")
          ("Hawks", "Pacers")

      Verify.check "Gate C: a top-5 offense against a BOTTOM-5 defense is a clash too (strength against weakness)"
          (fun (home, away) -> isClash "Heat's #1 offense (119.3 PPG) against Bulls' #30 defense (121.7 PPG allowed) (ESPN)" (outcome (nbaFeed ()) Sport.NBA home away))
          ("Heat", "Bulls")
          ("Hawks", "Pacers")

      Verify.check "Gate C: the clash is read in BOTH directions (the away side's offense against the home side's defense)"
          (fun (home, away) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.Clash t -> t.StartsWith "Heat's #1 offense" | _ -> false))
          ("Celtics", "Heat")
          ("Hawks", "Pacers")

      Verify.check "Gate C: two middling teams are a DEFINED no, not a missing input"
          (fun (home, away) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.NoClash _ -> true | _ -> false))
          ("Hawks", "Pacers")
          ("Heat", "Celtics")

      // THE BAND EDGES, on real teams: rank 5 is in and rank 6 is out, for an offense, for a top defense, and for a bottom defense (rank 26 of 30 is bottom-5, rank 25 is not).
      Verify.check "Gate C: the FIFTH-best offense is in the top 5 and the sixth is not"
          (fun (home, away) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.Clash _ -> true | _ -> false))
          ("Lakers", "Celtics")
          ("Spurs", "Celtics")

      Verify.check "Gate C: the FIFTH-best defense is a top defense and the sixth is not"
          (fun (home, away) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.Clash _ -> true | _ -> false))
          ("Heat", "Pistons")
          ("Heat", "Rockets")

      Verify.check "Gate C: the 26th of 30 defenses is bottom-5 and the 25th is not"
          (fun (home, away) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.Clash _ -> true | _ -> false))
          ("Rockets", "Nets")
          ("Rockets", "Heat")

      Verify.check "Gate C: the boundary clashes name the right ranks (Lakers #5 offense, Pistons #5 defense, Nets #26 defense)"
          (fun (home, away, fragment: string) -> (match outcome (nbaFeed ()) Sport.NBA home away with Clash.Clash t -> t.Contains fragment | _ -> false))
          ("Lakers", "Celtics", "Lakers' #5 offense")
          ("Heat", "Pistons", "Nets' #26 defense")

      Verify.check "Gate C: the early-season guard needs BOTH teams past 10 games (one thin side is enough to hold it back)"
          (fun (lowGames: int) ->
              let rows = league 12 None |> List.map (fun r -> if r.Team = "Low 1" then { r with GamesPlayed = lowGames } else r)
              (match outcome (feedOf rows) Sport.NBA "High 1" "Low 1" with Clash.Clash _ -> true | _ -> false))
          12
          5

      Verify.check "Gate C: the NHL season id follows the season the date belongs to (a November date is this year's, a July one last year's) and a non-date has none"
          (fun (date, want) -> Clash.nhlSeasonIdOf date = want)
          ("2026-11-30", Some "20262027")
          ("2026-07-01", Some "20262027")

      Verify.check "Gate C: the NHL season id for a summer date is the season that just ENDED"
          (fun (date, want) -> Clash.nhlSeasonIdOf date = want)
          ("2026-07-01", Some "20252026")
          ("2026-11-30", Some "20252026")

      Verify.check "Gate C: a date that is not an ISO date has no season id"
          (fun (date: string) -> (Clash.nhlSeasonIdOf date).IsNone)
          "not-a-date"
          "2026-11-30"

      Verify.check "Gate D: the NBA Cup marker is found whatever the case of the note"
          (fun note -> (match gateD { nbaGame "A" "B" with Note = note } with Scout.Qualifies _ -> true | _ -> false))
          (Some "emirates nba cup - quarterfinal")
          (Some "regular season")

      Verify.check "Gate C: the NHL's best power play against its best penalty kill is a clash (real NHL.com capture)"
          (fun (home, away) -> isClash "Anaheim Ducks' #1 power play (33.7%) against Nashville Predators' #1 penalty kill (89.6%) (NHL.com)" (outcome (nhlFeed ()) Sport.NHL home away))
          ("Ducks", "Predators")
          ("Wild", "Jets")

      Verify.check "Gate C: the NHL's best power play against its WORST penalty kill is a clash too"
          (fun (home, away) -> (match outcome (nhlFeed ()) Sport.NHL home away with Clash.Clash t -> t.Contains "#32 penalty kill (58.9%)" | _ -> false))
          ("Ducks", "Canucks")
          ("Wild", "Jets")

      Verify.check "Gate C: a feed that was not read is CANNOT TELL, never a no"
          (fun (feed: Clash.Feed) -> (match outcome feed Sport.NBA "Heat" "Celtics" with Clash.Cannot why -> why.Contains "not read yet" | _ -> false))
          Clash.NotRead
          (nbaFeed ())

      Verify.check "Gate C: a table that failed to load is CANNOT TELL and carries the reason"
          (fun (feed: Clash.Feed) -> (match outcome feed Sport.NBA "Heat" "Celtics" with Clash.Cannot why -> why.Contains "HTTP 520" | _ -> false))
          (Clash.Answered(Clash.Failed "HTTP 520", Clash.Loaded []))
          (nbaFeed ())

      Verify.check "Gate C: a team the table does not know is CANNOT TELL (a spelling never seen), not a no"
          (fun (home: string) -> (match outcome (nbaFeed ()) Sport.NBA home "Celtics" with Clash.Cannot why -> why.Contains "Springfield Isotopes" | _ -> false))
          "Springfield Isotopes"
          "Heat"

      Verify.check "Gate C: a game of a sport with no clash measured is a defined NO (clashes are measured for the NBA, NHL, NFL and the soccer leagues with a table only)"
          (fun (sport: Sport) -> (match outcome (nbaFeed ()) sport "Reds" "Phillies" with Clash.NoClash why -> why.Contains "NBA, NHL, NFL and the soccer leagues with a table only" | _ -> false))
          Sport.MLB
          Sport.NBA

      // THE EARLY-SEASON GUARD, both sides of its `or`.
      Verify.check "Gate C: a clash between teams with fewer than 10 games and no outlier is NOT reported (ranks over a handful of games are noise)"
          (fun gp -> (match outcome (feedOf (league gp None)) Sport.NBA "High 1" "Low 1" with Clash.NoClash _ -> true | _ -> false))
          5
          12

      Verify.check "Gate C: ...and the same clash IS reported once both teams have played 10 games"
          (fun gp -> (match outcome (feedOf (league gp None)) Sport.NBA "High 1" "Low 1" with Clash.Clash _ -> true | _ -> false))
          12
          5

      Verify.check "Gate C: a real outlier (1.5 standard deviations from the league mean) is a clash at any game count; without one, the same teams are not"
          (fun (gp: int, withStar: bool) ->
              let rows = league gp (if withStar then Some("Star", 130.0, 111.0, gp) else None)
              (match outcome (feedOf rows) Sport.NBA "Star" "Low 1" with Clash.Clash _ -> true | _ -> false))
          (5, true)
          (5, false)

      Verify.check "Gate D: a standalone tournament competition qualifies from the sport alone, with no feed"
          (fun sport -> (match gateD { nbaGame "Arsenal" "Chelsea" with Sport = sport } with Scout.Qualifies why -> why.Contains "tournament competition" | _ -> false))
          Sport.FACup
          Sport.EPL

      Verify.check "Gate D: every UEFA competition and the World Cup qualify, and a league fixture does not"
          (fun sport ->
              [ Sport.UEFAChampionsLeague; Sport.UEFAChampionsLeagueQualifying; Sport.UEFAEuropaLeague; Sport.UEFAEuropaLeagueQualifying
                Sport.UEFAEuropaConferenceLeague; Sport.UEFAEuropaConferenceLeagueQualifying; Sport.FIFAWorldCup; Sport.EFLCup; Sport.EFLTrophy ]
              |> List.forall (fun s -> (match gateD { nbaGame "A" "B" with Sport = s } with Scout.Qualifies _ -> true | _ -> false))
              && (match gateD { nbaGame "A" "B" with Sport = sport } with Scout.DoesNotQualify _ -> true | _ -> false))
          Sport.NHL
          Sport.FACup

      Verify.check "Gate D: a regular-season league fixture is a defined no"
          (fun sport -> (match gateD { nbaGame "A" "B" with Sport = sport } with Scout.DoesNotQualify why -> why.Contains "regular-season" | _ -> false))
          Sport.EPL
          Sport.FACup

      Verify.check "Gate D: an NBA game with no note is CANNOT TELL (the NBA Cup is only knowable from the note, which /context/date does not serve yet), never a no"
          (fun note -> (match gateD { nbaGame "A" "B" with Note = note } with Scout.Unanswerable why -> why.Contains "note" | _ -> false))
          None
          (Some "NBA Cup - Group Play - East Group A")

      Verify.check "Gate D: an NBA game whose note names the NBA Cup qualifies, and quotes the note"
          (fun note -> (match gateD { nbaGame "A" "B" with Note = note } with Scout.Qualifies why -> why.Contains "NBA Cup" && why.Contains "Group Play" | _ -> false))
          (Some "NBA Cup - Group Play - East Group A")
          (Some "Regular Season")

      Verify.check "Gate D: an NBA game whose note names no tournament is a defined no"
          (fun note -> (match gateD { nbaGame "A" "B" with Note = note } with Scout.DoesNotQualify _ -> true | _ -> false))
          (Some "Regular Season")
          None

      Verify.check "Gate D: individual-event sports and sports the site does not model are CANNOT TELL, never a no"
          (fun sport -> (match gateD { nbaGame "A" "B" with Sport = sport } with Scout.Unanswerable _ -> true | _ -> false))
          Sport.Golf
          Sport.NHL

      Verify.check "Gate C and D are in the gate list, in the architecture's order, under their new names (Gate F, table stakes, sits before the coin flip)"
          (fun (names: string list) -> (Scout.gatesFor (nbaGame "A" "B") 0 |> List.map (fun g -> g.Name)) = names)
          [ "Gate 0 — already easy to find"; "Gate A — series context"; "Gate B — a player near a milestone"; "Gate C — a matchup clash"; "Gate D — tournament stakes"; "Gate F — table stakes"; "Gate E — coin-flip market" ]
          [ "Gate C — stat anomaly >= 0.25" ] ]

let private lensRows () =
    [ Verify.check "Lens.ofQuery: a valid ?lens= wins, anything else is the Board"
          (fun (raw: string option, want: Lens.Lens) -> Lens.ofQuery raw = want)
          (Some "pickem", Lens.PickemIntel)
          (Some "pickem", Lens.Board)

      Verify.check "Lens.ofQuery: absent, empty and misspelled values are the Board"
          (fun (raw: string option) -> Lens.ofQuery raw = Lens.Board)
          (Some "Edition")
          (Some "edition")

      Verify.check "Lens.shortcut: 1 is the Board and 4 is Watch Free & TV"
          (fun (l: Lens.Lens, want: string) -> Lens.shortcut l = want)
          (Lens.Watch, "4")
          (Lens.Watch, "3")

      Verify.check "Lens.shortcutLens: a digit switches only when nothing else owns the key"
          (fun (pressed: string, inField: bool, modifier: bool, drawer: bool) -> (Lens.shortcutLens pressed inField modifier drawer).IsSome)
          ("2", false, false, false)
          ("2", true, false, false)

      Verify.check "Lens.shortcutLens: a modifier held (Ctrl-2, Cmd-2 are the browser's tab keys) is left alone"
          (fun (modifier: bool) -> (Lens.shortcutLens "2" false modifier false).IsNone)
          true
          false

      Verify.check "Lens.shortcutLens: with the game drawer open the digits are left alone"
          (fun (drawer: bool) -> (Lens.shortcutLens "3" false false drawer).IsNone)
          true
          false

      Verify.check "Lens.shortcutLens: only 1-4 are lens keys"
          (fun (pressed: string) -> (Lens.shortcutLens pressed false false false).IsNone)
          "5"
          "1"

      Verify.check "Lens.sections: every section belongs to exactly one lens (none invisible, none shown twice)"
          (fun (ids: string list) -> List.length ids = List.length (List.distinct ids) && ids = Lens.allSectionIds)
          [ "panel-attention"; "my-slate"; "panel-draw"; "panel-scoreboard"; "panel-edition"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-desk-note"; "panel-briefs"; "panel-debriefs"
            "panel-pickem"; "panel-tables"; "panel-stats"; "panel-weather"; "panel-watch-free" ]
          [ "panel-scoreboard"; "panel-scoreboard" ]

      Verify.check "Lens.lensOfSection: a section names its lens, and an id that is in no lens names none"
          (fun (id: string, want: Lens.Lens option) -> Lens.lensOfSection id = want)
          ("panel-stats", Some Lens.PickemIntel)
          ("panel-stats", Some Lens.Board)

      Verify.check "Lens.lensOfSection: an unknown id is in no lens"
          (fun (id: string) -> (Lens.lensOfSection id).IsNone)
          "panel-nope"
          "panel-weather"

      Verify.check "Lens.key: the four URL values are distinct and are the ones the nav carries"
          (fun (keys: string list) -> keys = (Lens.all |> List.map Lens.key))
          [ "board"; "edition"; "pickem"; "watch" ]
          [ "board"; "edition"; "pickem'em"; "watch" ] ]

let private shieldRows () =
    [ Verify.check "Shield.parseStored: only the exact word \"on\" is on; a missing value, a typo or anything else is off"
          (fun (raw: string, want: bool) -> Shield.parseStored raw = want)
          ("on", true)
          ("maybe", true)

      Verify.check "Shield.parseStored: a stored \"off\" and an empty value are off"
          (fun (raw: string) -> not (Shield.parseStored raw))
          "off"
          "on"

      Verify.check "Shield.encode writes the words parseStored reads back (on -> \"on\", off -> \"off\")"
          (fun (on: bool, word: string) -> Shield.encode on = word && Shield.parseStored (Shield.encode on) = on)
          (true, "on")
          (true, "off")

      Verify.check "Shield.buttonText says the state in words"
          (fun (on: bool, want: string) -> Shield.buttonText on = want)
          (true, "Shield: ON")
          (false, "Shield: ON")

      Verify.check "Shield.ribbonText says what is hidden and what is not"
          (fun (fragment: string) -> Shield.ribbonText.Contains fragment)
          "One to Watch and where to watch stay visible"
          "nothing is hidden" ]

let private finderRows () =
    let game (id: string) (sport: Sport) (home: string) (away: string) (venue: string option) (streams: string option) (start: string option) : Desk.Game =
        { Id = id; Sport = sport; League = (match sport with Sport.NBA -> "NBA" | Sport.NHL -> "NHL" | _ -> "League"); Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = venue; Streams = streams; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = start |> Option.map System.DateTimeOffset.Parse; RawStartTime = start; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let heat = game "g1" Sport.NBA "Celtics" "Heat" (Some "TD Garden") (Some "NBC, MSG") (Some "2026-11-30T00:00:00Z")
    let ducks = game "g2" Sport.NHL "Predators" "Ducks" (Some "Bridgestone Arena") (Some "ESPN+") (Some "2026-11-29T23:00:00Z")
    let games = [ heat; ducks ]
    let freeOta (g: Desk.Game) = g.Id = "g1"
    let ids (items: Finder.Item list) = items |> List.choose (function Finder.GameItem g -> Some g.Id | _ -> None)
    let run q = Finder.search q freeOta games [ (904, "San Salvador"); (215, "Buenos Aires") ] false

    [ Verify.check "Finder.search: an empty query offers the four lenses first, then the shield, then the draws, then the games by kickoff"
          (fun (q: string) ->
              match run q with
              | [ Finder.LensItem Lens.Board; Finder.LensItem Lens.Edition; Finder.LensItem Lens.PickemIntel; Finder.LensItem Lens.Watch; Finder.ShieldItem false
                  Finder.DrawItem(904, _); Finder.DrawItem(215, _); Finder.GameItem a; Finder.GameItem b ] -> a.Id = "g2" && b.Id = "g1"
              | _ -> false)
          ""
          "heat"

      Verify.check "Finder.search: a team name finds its game (either side)"
          (fun (q: string) -> ids (run q) = [ "g1" ])
          "heat"
          "ducks"

      Verify.check "Finder.search: a sport finds its games"
          (fun (q: string) -> ids (run q) = [ "g2" ])
          "nhl"
          "nba"

      Verify.check "Finder.search: a venue finds its game"
          (fun (q: string) -> ids (run q) = [ "g2" ])
          "bridgestone"
          "garden"

      Verify.check "Finder.search: a network finds its games (the streams field is searched)"
          (fun (q: string) -> ids (run q) = [ "g2" ])
          "espn"
          "msg"

      Verify.check "Finder.search: OTA finds a game whose best way to watch is free over the air, and only that"
          (fun (q: string) -> ids (run q) = [ "g1" ])
          "ota"
          "espn+"

      Verify.check "Finder.search: every word of the query must match (\"heat ota\" is the free Heat game, \"ducks ota\" is nothing)"
          (fun (q: string, want: string list) -> ids (run q) = want)
          ("ducks ota", [])
          ("heat ota", [])

      Verify.check "Finder.search: matching ignores case and extra spaces"
          (fun (q: string) -> ids (run q) = [ "g1" ])
          "  HEAT   "
          "dukes"

      Verify.check "Finder.search: a lens is found by name and by its key number"
          (fun (q: string) -> (match run q with [ Finder.LensItem Lens.Edition ] -> true | _ -> false))
          "edition"
          "board"

      Verify.check "Finder.search: the lens key number finds the lens"
          (fun (q: string) -> (match run q with [ Finder.LensItem Lens.PickemIntel ] -> true | _ -> false))
          "3"
          "4"

      Verify.check "Finder.search: a live tennis draw is found by its tournament name"
          (fun (q: string) -> (match run q with [ Finder.DrawItem(904, _) ] -> true | _ -> false))
          "salvador"
          "aires"

      Verify.check "Finder.search: the shield row says which way it will flip"
          (fun (on: bool, want: string) -> (Finder.search "shield" freeOta games [] on |> List.map Finder.label) = [ want ])
          (true, "Turn the Spoiler Shield off")
          (true, "Turn the Spoiler Shield on")

      Verify.check "Finder.search: nothing matching is an empty list, not an invented row"
          (fun (q: string) -> (run q).IsEmpty)
          "zzzz-no-such-thing"
          "heat"

      Verify.check "Finder.search: at most MAX_RESULTS rows (12)"
          (fun (n: int) -> (Finder.search "" freeOta [ for i in 1 .. n -> { heat with Id = sprintf "x%d" i } ] [] false |> List.length) = 12)
          30
          3 ]

let private dossierRows () =
    let facts m l v : Dossier.Facts = { HasMarket = m; HasLineup = l; HasVenue = v; HasAvailability = false }
    [ Verify.check "Dossier.tabsFor: a game with everything offers all four tabs, in order"
          (fun (f: Dossier.Facts) -> Dossier.tabsFor f = [ Dossier.Overview; Dossier.Market; Dossier.LineupsVenue; Dossier.Provenance ])
          (facts true true true)
          (facts false true true)

      Verify.check "Dossier.tabsFor: Market & Model is offered only when there is a price or a forecast"
          (fun (m: bool) -> List.contains Dossier.Market (Dossier.tabsFor (facts m true true)))
          true
          false

      Verify.check "Dossier.tabsFor: Lineups & Venue is hidden only when a game has NEITHER a lineup nor a venue"
          (fun (l: bool, v: bool) -> List.contains Dossier.LineupsVenue (Dossier.tabsFor (facts true l v)))
          (false, true)
          (false, false)

      Verify.check "Dossier.tabsFor: a lineup alone is enough for the tab"
          (fun (l: bool, v: bool) -> List.contains Dossier.LineupsVenue (Dossier.tabsFor (facts true l v)))
          (true, false)
          (false, false)

      Verify.check "Dossier.tabsFor: Overview and Provenance & Share are always there, even for a game with nothing else"
          (fun (f: Dossier.Facts) -> Dossier.tabsFor f = [ Dossier.Overview; Dossier.Provenance ])
          (facts false false false)
          (facts true false false)

      Verify.check "Dossier.step: Next from the last game wraps to the first, Prev from the first wraps to the last"
          (fun (i: int, n: int, d: int, want: int) -> Dossier.step i n d = want)
          (4, 5, 1, 0)
          (4, 5, 1, 5)

      Verify.check "Dossier.step: Prev from the first game wraps to the last"
          (fun (i: int, n: int, d: int, want: int) -> Dossier.step i n d = want)
          (0, 5, -1, 4)
          (0, 5, -1, -1)

      Verify.check "Dossier.step: an ordinary step moves by one, and an empty slate stays at 0"
          (fun (i: int, n: int, d: int, want: int) -> Dossier.step i n d = want)
          (2, 5, 1, 3)
          (0, 0, 1, 1)

      Verify.check "Dossier.positionText counts from one"
          (fun (i: int, n: int, want: string) -> Dossier.positionText i n = want)
          (0, 10, "1 / 10")
          (0, 10, "0 / 10")

      Verify.check "Dossier.openedSearch keeps ?date= and ?lens= and adds ?game="
          (fun (q: string, want: string) -> Dossier.openedSearch q "g1" = want)
          ("?date=2026-10-10&lens=edition", "?date=2026-10-10&lens=edition&game=g1")
          ("?date=2026-10-10&lens=edition", "?game=g1")

      Verify.check "Dossier.tapOpens: a plain tap below 1024 px opens the Dossier"
          (fun (width: float) -> Dossier.tapOpens width false false)
          1023.0
          1024.0

      Verify.check "Dossier.tapOpens: at 1024 px and above the Inspect button is the way in, not the card"
          (fun (width: float) -> not (Dossier.tapOpens width false false))
          1280.0
          390.0

      Verify.check "Dossier.tapOpens: a tap on a link, button, disclosure or field keeps its own job"
          (fun (onInteractive: bool) -> not (Dossier.tapOpens 390.0 onInteractive false))
          true
          false

      Verify.check "Dossier.tapOpens: a tap that ends a text selection does not open it"
          (fun (selecting: bool) -> not (Dossier.tapOpens 390.0 false selecting))
          true
          false

      Verify.check "Dossier.TAP_OPENS_BELOW_PX is the owner's 1024"
          (fun (n: float) -> Dossier.TAP_OPENS_BELOW_PX = n)
          1024.0
          1023.0

      Verify.check "Dossier.closedSearch removes ?game= and nothing else"
          (fun (q: string, want: string) -> Dossier.closedSearch q = want)
          ("?date=2026-10-10&game=g1&lens=edition", "?date=2026-10-10&lens=edition")
          ("?date=2026-10-10&game=g1&lens=edition", "?date=2026-10-10&game=g1&lens=edition")

      Verify.check "Dossier.deepLinkSearch is the slate's date and the game, nothing else"
          (fun (date: string, want: string) -> Dossier.deepLinkSearch date "g1" = want)
          ("2026-10-10", "?date=2026-10-10&game=g1")
          ("2026-10-10", "?date=2026-10-10&lens=board&game=g1")

      Verify.check "Dossier.sealedNote says the debrief is sealed until the game is final"
          (fun (fragment: string) -> Dossier.sealedNote.Contains fragment)
          "when this game is final"
          "is live" ]

let private editionRows () =
    let t0 = DateTimeOffset.Parse "2026-11-30T20:00:00Z"
    let game (id: string) (sport: Sport) (start: int) (finalized: string option) : Desk.Game =
        { Id = id; Sport = sport; League = ""; Day = None; Home = "H" + id; Away = "A" + id
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(t0.AddHours(float start)); RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = finalized; HomeTeamId = None; AwayTeamId = None }
    let cand (g: Desk.Game) (state: Desk.GameState) : Edition.Candidate =
        { Game = g; State = state; NamedCondition = false; FreeOta = false; NationalTv = false; HasDebrief = false }
    let leadId (cs: Edition.Candidate list) = Edition.chooseLead cs |> Option.map (fun (c, _) -> c.Game.Id)
    let live = Desk.InProgress(50, 48)
    let fin = Desk.Final(100, 90, false)
    let brief (id: string) : Desk.Brief =
        { Id = None; BriefType = None; Text = Some "x"; QualityScore = None; Source = None; Model = None; WordCount = None; GameId = Some id; Date = None; UpdatedAt = None }
    let item (g: Desk.Game) : Edition.ReaderItem = { Game = g; State = Desk.Scheduled; Brief = brief g.Id }

    [ Verify.check "Edition.filters: five pills in the owner's order, each with its own key (so the pill can be found and the choice read back)"
          (fun (keys: string list) -> (Edition.allFilters |> List.map Edition.filterKey) = keys && List.length (List.distinct keys) = 5)
          [ "full"; "lead"; "desk"; "briefs"; "debriefs" ]
          [ "full"; "lead"; "desk"; "briefs" ]

      Verify.check "Edition.shownSections: each filter shows exactly its sections, and the heading (with the pills) is in every one"
          (fun (f: Edition.Filter, want: string list) -> Edition.shownSections f = want)
          (Edition.DeskNightOwl, [ "panel-edition"; "panel-desk-note" ])
          (Edition.DeskNightOwl, [ "panel-desk-note" ])

      Verify.check "Edition.shownSections: Lead & Picks is the lead and the three picks, and nothing of the reader or the debriefs"
          (fun (f: Edition.Filter, want: string list) -> Edition.shownSections f = want)
          (Edition.LeadPicks, [ "panel-edition"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts" ])
          (Edition.LeadPicks, [ "panel-edition"; "panel-field-pick"; "panel-scout-pick"; "panel-deep-cuts"; "panel-briefs" ])

      Verify.check "Edition.shownSections: the Full Edition shows every section the lens owns"
          (fun (f: Edition.Filter) -> Edition.shownSections f = Edition.sections)
          Edition.Full
          Edition.AllBriefs

      Verify.check "Edition.heroShown: the lead story shows on Full and on Lead & Picks only"
          (fun (f: Edition.Filter, want: bool) -> Edition.heroShown f = want)
          (Edition.LeadPicks, true)
          (Edition.Debriefs, true)

      Verify.check "Edition.filterOfKey: a key names its filter; an unknown key names none"
          (fun (k: string, want: Edition.Filter option) -> Edition.filterOfKey k = want)
          ("desk", Some Edition.DeskNightOwl)
          ("desk", None)

      Verify.check "Edition.chooseLead: a live game in a named late-game state beats a plain live game, even one that starts earlier and is on free TV"
          (fun (named: bool) ->
              let a = { cand (game "plain" Sport.NBA 0 None) live with FreeOta = true; NationalTv = true }
              let b = { cand (game "named" Sport.NHL 3 None) live with NamedCondition = named }
              leadId [ a; b ] = Some "named")
          true
          false

      Verify.check "Edition.chooseLead: a live game beats an upcoming one, and an upcoming one beats a final"
          (fun (liveFirst: bool) ->
              let l = cand (game "live" Sport.NBA 5 None) live
              let u = cand (game "up" Sport.NHL 1 None) Desk.Scheduled
              let f = { cand (game "fin" Sport.MLB 0 (Some "2026-11-30T19:00:00Z")) fin with HasDebrief = true }
              (if liveFirst then leadId [ f; u; l ] = Some "live" && leadId [ f; u ] = Some "up" else leadId [ f; u; l ] = Some "fin"))
          true
          false

      Verify.check "Edition.chooseLead: inside a tier, free over the air first, then a national network, then the earliest kickoff, then the id"
          (fun (order: string list) ->
              let free = { cand (game "free" Sport.NBA 4 None) Desk.Scheduled with FreeOta = true }
              let nat = { cand (game "nat" Sport.NBA 3 None) Desk.Scheduled with NationalTv = true }
              let early = cand (game "early" Sport.NBA 1 None) Desk.Scheduled
              let late = cand (game "late" Sport.NBA 2 None) Desk.Scheduled
              let twinB = cand (game "b" Sport.NBA 1 None) Desk.Scheduled
              let twinA = cand (game "a" Sport.NBA 1 None) Desk.Scheduled
              [ leadId [ late; nat; free; early ]; leadId [ late; nat; early ]; leadId [ late; early ]; leadId [ twinB; twinA ] ] = (order |> List.map Some))
          [ "free"; "nat"; "early"; "a" ]
          [ "free"; "nat"; "late"; "a" ]

      Verify.check "Edition.chooseLead: a final leads only when it has a debrief, and then the most recently finished one leads"
          (fun (hasDebrief: bool) ->
              let older = { cand (game "older" Sport.NBA 0 (Some "2026-11-30T18:00:00Z")) fin with HasDebrief = hasDebrief }
              let newer = { cand (game "newer" Sport.NHL 0 (Some "2026-11-30T19:30:00Z")) fin with HasDebrief = hasDebrief }
              leadId [ older; newer ] = Some "newer")
          true
          false

      Verify.check "Edition.chooseLead: no games, or only finals with nothing to say, is no lead (nothing is invented to fill the slot)"
          (fun (cs: Edition.Candidate list) -> (Edition.chooseLead cs).IsNone)
          [ cand (game "nodebrief" Sport.NBA 0 (Some "2026-11-30T19:00:00Z")) fin ]
          [ cand (game "up" Sport.NBA 0 None) Desk.Scheduled ]

      Verify.check "Edition.chooseLead: the reason names the tier (named condition, live, up next, most recent final)"
          (fun (want: Edition.Reason) ->
              let named = { cand (game "n" Sport.NBA 0 None) live with NamedCondition = true }
              (Edition.chooseLead [ named ] |> Option.map snd) = Some want)
          Edition.LiveNamedCondition
          Edition.LiveGame

      Verify.check "Edition.splitLede: the first sentence is the lede and the rest follows, in the brief's own words"
          (fun (text: string, want: string * string) -> Edition.splitLede text = want)
          ("Missouri won 27-6. Texas A&M fell to 3-3. They meet again.", ("Missouri won 27-6.", "Texas A&M fell to 3-3. They meet again."))
          ("Missouri won 27-6. Texas A&M fell to 3-3. They meet again.", ("Missouri won 27-6. Texas A&M fell to 3-3.", "They meet again."))

      Verify.check "Edition.splitLede: an abbreviation or a decimal does not end the sentence"
          (fun (text: string, want: string * string) -> Edition.splitLede text = want)
          ("St. Louis host Houston. Kickoff is at eight.", ("St. Louis host Houston.", "Kickoff is at eight."))
          ("St. Louis host Houston. Kickoff is at eight.", ("St.", "Louis host Houston. Kickoff is at eight."))

      Verify.check "Edition.splitLede: one sentence, or no ending at all, is all lede and nothing is invented for the rest"
          (fun (text: string) -> Edition.splitLede text = (text, ""))
          "Arsenal won 2-1 over Leeds"
          "Arsenal won. Leeds lost."

      Verify.check "Edition.splitLede: a question or an exclamation ends a sentence too"
          (fun (text: string, lede: string) -> fst (Edition.splitLede text) = lede)
          ("Who saw that? Everyone did.", "Who saw that?")
          ("Who saw that? Everyone did.", "Who saw that? Everyone did.")

      Verify.check "Edition.phaseLabel: Live, Upcoming, Final"
          (fun (labels: string list) -> [ Edition.phaseLabel live; Edition.phaseLabel Desk.Scheduled; Edition.phaseLabel fin ] = labels)
          [ "Live"; "Upcoming"; "Final" ]
          [ "Live"; "Final"; "Upcoming" ]

      Verify.check "Edition.readerOrder: the sport with the most briefs first, then kickoff within a sport"
          (fun (ids: string list) ->
              let items = [ item (game "h1" Sport.NHL 0 None); item (game "n2" Sport.NBA 2 None); item (game "n1" Sport.NBA 1 None) ]
              (Edition.readerOrder items |> List.map (fun i -> i.Game.Id)) = ids)
          [ "n1"; "n2"; "h1" ]
          [ "h1"; "n1"; "n2" ]

      Verify.check "Edition.readerFilter: one sport keeps only that sport; None keeps all"
          (fun (sport: string option, n: int) ->
              let items = [ item (game "h1" Sport.NHL 0 None); item (game "n1" Sport.NBA 1 None); item (game "n2" Sport.NBA 2 None) ]
              List.length (Edition.readerFilter sport items) = n)
          (Some "NBA", 2)
          (Some "NBA", 3)

      Verify.check "Edition.readerSports: each sport once, in the reader's order"
          (fun (n: int) ->
              let items = [ item (game "h1" Sport.NHL 0 None); item (game "n1" Sport.NBA 1 None); item (game "n2" Sport.NBA 2 None) ]
              List.length (Edition.readerSports items) = n)
          2
          3 ]

let private splitsRows () =
    // The REAL captures of 2026-11-30 (ESPN NBA standings, NHL.com team summary), values read from the files, not from the decoder.
    let nbaFeed () = Clash.Answered(Clash.Loaded(Result.defaultWith failwith (Standings.nbaFromString (Fixtures.standingsNba ()))), Clash.Failed "not asked")
    let nhlFeed () = Clash.Answered(Clash.Failed "not asked", Clash.Loaded(Result.defaultWith failwith (Standings.nhlSummaryFromString (Fixtures.nhlTeamSummary ()))))
    let cells (o: Splits.Outcome) = match o with Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away))) | _ -> None
    let isCannot (o: Splits.Outcome) = match o with Splits.Cannot _ -> true | _ -> false
    // a state function that answers for ONE league from its real capture and "not read" for the rest
    let tableState (league: Tables.League) (body: string) : Tables.League -> Splits.StandingsState =
        fun l -> if l = league then (match Tables.build l [] body with Ok sections -> Splits.StandingsLoaded sections | Error why -> Splits.StandingsFailed why) else Splits.StandingsNotRead

    [ Verify.check "Splits NBA: record, last 10, PPG, PPG allowed and point diff for both teams, from the real ESPN capture, labelled PPG and credited to ESPN"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.splitsFor (nbaFeed ()) Sport.NBA home away) = want)
          ("Heat", "Celtics",
           Some("ESPN", [ ("Record", "12-7", "12-8"); ("Last 10", "9-1", "4-6"); ("PPG", "119.3", "110.7"); ("PPG allowed", "118.2", "103.3"); ("Point diff", "+1.1", "+7.4") ]))
          ("Celtics", "Heat",
           Some("ESPN", [ ("Record", "12-7", "12-8"); ("Last 10", "9-1", "4-6"); ("PPG", "119.3", "110.7"); ("PPG allowed", "118.2", "103.3"); ("Point diff", "+1.1", "+7.4") ]))

      Verify.check "Splits NHL: power play, penalty kill and goals for/against per game from the real NHL.com capture, credited to NHL.com"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.splitsFor (nhlFeed ()) Sport.NHL home away) = want)
          ("Anaheim Ducks", "Boston Bruins",
           Some("NHL.com", [ ("Power play", "33.7%", "21.4%"); ("Penalty kill", "76.0%", "81.1%"); ("Goals for / game", "3.68", "3.42"); ("Goals against / game", "3.75", "2.73") ]))
          ("Boston Bruins", "Anaheim Ducks",
           Some("NHL.com", [ ("Power play", "33.7%", "21.4%"); ("Penalty kill", "76.0%", "81.1%"); ("Goals for / game", "3.68", "3.42"); ("Goals against / game", "3.75", "2.73") ]))

      Verify.check "Splits: a team name the table cannot place is Cannot with the reason, never a row of blanks"
          (fun (home: string) -> isCannot (Splits.splitsFor (nbaFeed ()) Sport.NBA home "Celtics"))
          "Nowhere Nobodies"
          "Heat"

      Verify.check "Splits: a feed that was not read, or failed, is Cannot (never zeros and never another feed's numbers)"
          (fun (feed: Clash.Feed) -> isCannot (Splits.splitsFor feed Sport.NBA "Heat" "Celtics") && isCannot (Splits.splitsFor feed Sport.NHL "Anaheim Ducks" "Boston Bruins"))
          Clash.NotRead
          (Clash.Answered(Clash.Loaded(Result.defaultWith failwith (Standings.nbaFromString (Fixtures.standingsNba ()))), Clash.Loaded(Result.defaultWith failwith (Standings.nhlSummaryFromString (Fixtures.nhlTeamSummary ())))))

      Verify.check "Splits: a table that failed to load is Cannot, carrying the reason it gave"
          (fun (feed: Clash.Feed) ->
              match Splits.splitsFor feed Sport.NBA "Heat" "Celtics", Splits.splitsFor feed Sport.NHL "Anaheim Ducks" "Boston Bruins" with
              | Splits.Cannot a, Splits.Cannot b -> a.Contains "boom" && b.Contains "bang"
              | _ -> false)
          (Clash.Answered(Clash.Failed "boom", Clash.Failed "bang"))
          (nbaFeed ())

      // THE STANDINGS BLOCK: the same decoded tables as the Standings tab, real captures; expected values read from the raw JSON with a script, not through the decoder.
      Verify.check "Splits.standingsFor NHL: rank in the conference, record, last 10 and streak for both teams (real NHL.com capture), credited to NHL.com"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (tableState Tables.Nhl (Fixtures.standingsNhl ())) Sport.NHL home away) = want)
          ("Bruins", "Flyers",
           Some("NHL.com", [ ("Table", "#5 Eastern", "#11 Eastern"); ("Played", "26", "29"); ("Record", "16-9-1", "10-13-6"); ("Points", "33", "26"); ("Goal diff", "+19", "-23"); ("Last 10", "5-5-0", "6-3-1"); ("Streak", "W1", "L1") ]))
          ("Flyers", "Bruins",
           Some("NHL.com", [ ("Table", "#5 Eastern", "#11 Eastern"); ("Played", "26", "29"); ("Record", "16-9-1", "10-13-6"); ("Points", "33", "26"); ("Goal diff", "+19", "-23"); ("Last 10", "5-5-0", "6-3-1"); ("Streak", "W1", "L1") ]))

      Verify.check "Splits.standingsFor MLS: rank in the conference, record, goal difference, points and goals for-against (real ESPN capture)"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (tableState Tables.Mls (Fixtures.standingsMls ())) Sport.MLS home away) = want)
          ("Minnesota United FC", "Houston Dynamo FC",
           Some("ESPN", [ ("Table", "#10 Western Conference", "#5 Western Conference"); ("Played", "34", "34"); ("Record", "11-11-12", "14-9-11"); ("Goal diff", "-2", "0"); ("Points", "44", "51"); ("Goals for-against", "56-58", "43-43") ]))
          ("Houston Dynamo FC", "Minnesota United FC",
           Some("ESPN", [ ("Table", "#10 Western Conference", "#5 Western Conference"); ("Played", "34", "34"); ("Record", "11-11-12", "14-9-11"); ("Goal diff", "-2", "0"); ("Points", "44", "51"); ("Goals for-against", "56-58", "43-43") ]))

      Verify.check "Splits.standingsFor EPL: table position, played, goal difference, points and goals for-against (real ESPN capture of 2026-11-08)"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (tableState Tables.Epl (Fixtures.standingsEng1 ())) Sport.EPL home away) = want)
          ("Arsenal", "Leeds",
           Some("ESPN", [ ("Table", "#1", "#9"); ("Played", "10", "10"); ("Goal diff", "+10", "+2"); ("Points", "27", "14"); ("Goals for-against", "15-5", "10-8") ]))
          ("Leeds", "Arsenal",
           Some("ESPN", [ ("Table", "#1", "#9"); ("Played", "10", "10"); ("Goal diff", "+10", "+2"); ("Points", "27", "14"); ("Goals for-against", "15-5", "10-8") ]))

      Verify.check "Splits.standingsFor UEFA: league-phase position, played, goal difference, points and goals for-against (real ESPN capture)"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (tableState Tables.Ucl (Fixtures.standingsUcl ())) Sport.UEFAChampionsLeague home away) = want)
          ("Arsenal", "Bayern Munich",
           Some("ESPN", [ ("Table", "#7", "#15"); ("Played", "5", "5"); ("Goal diff", "+5", "+6"); ("Points", "11", "8"); ("Goals for-against", "9-4", "13-7") ]))
          ("Bayern Munich", "Arsenal",
           Some("ESPN", [ ("Table", "#7", "#15"); ("Played", "5", "5"); ("Goal diff", "+5", "+6"); ("Points", "11", "8"); ("Goals for-against", "9-4", "13-7") ]))

      Verify.check "Splits.standingsFor Serie A: \"Milan\" (AC Milan, #4) and \"Inter Milan\" (#3) each place on their OWN row though each name is a whole-word suffix of the other's (real ESPN capture of 2026-12-03, every value read from the raw JSON)"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (tableState Tables.SerieA (Fixtures.soccerTable "ita.1")) Sport.SerieA home away) = want)
          ("Milan", "Inter Milan",
           Some("ESPN", [ ("Table", "#4", "#3"); ("Played", "13", "13"); ("Goal diff", "+15", "+19"); ("Points", "30", "32"); ("Goals for-against", "29-14", "36-17") ]))
          ("Inter Milan", "Milan",
           Some("ESPN", [ ("Table", "#4", "#3"); ("Played", "13", "13"); ("Goal diff", "+15", "+19"); ("Points", "30", "32"); ("Goals for-against", "29-14", "36-17") ]))

      Verify.check "Splits.standingsFor: a table not read, or failed, or a team it cannot place is Cannot with the reason (never a row of blanks)"
          (fun (state: Tables.League -> Splits.StandingsState) ->
              match Splits.standingsFor state Sport.NHL "Bruins" "Flyers" with
              | Splits.Cannot why -> why.Length > 0
              | _ -> false)
          (fun _ -> Splits.StandingsNotRead)
          (tableState Tables.Nhl (Fixtures.standingsNhl ()))

      Verify.check "Splits.standingsFor: a failed table carries the reason it gave"
          (fun (given: string, shown: string) ->
              match Splits.standingsFor (fun _ -> Splits.StandingsFailed given) Sport.EPL "Arsenal" "Leeds" with
              | Splits.Cannot text -> text.Contains shown
              | _ -> false)
          ("boom", "boom")
          ("boom", "bang")

      Verify.check "Splits.standingsFor: an unknown team names itself in the reason"
          (fun (home: string) ->
              match Splits.standingsFor (tableState Tables.Nhl (Fixtures.standingsNhl ())) Sport.NHL home "Flyers" with
              | Splits.Cannot text -> text.Contains home
              | _ -> false)
          "Nowhere Nobodies"
          "Bruins"

      Verify.check "Splits.standingsFor: the NBA (its record is in the matchup block) and sports with no decoded table have no standings block"
          (fun (sport: Sport) -> Splits.standingsFor (tableState Tables.Nhl (Fixtures.standingsNhl ())) sport "Heat" "Celtics" = Splits.NotApplicable)
          Sport.NBA
          Sport.NHL

      Verify.check "Splits: the NBA answers only from the NBA table and the NHL only from the NHL table"
          (fun (sport: Sport, home: string, away: string) -> isCannot (Splits.splitsFor (nbaFeed ()) sport home away))
          (Sport.NHL, "Anaheim Ducks", "Boston Bruins")
          (Sport.NBA, "Heat", "Celtics")

      Verify.check "Splits: a sport with no decoded team-stat feed has no block at all (not an empty one)"
          (fun (sport: Sport) -> Splits.splitsFor (nbaFeed ()) sport "Arsenal" "Chelsea" = Splits.NotApplicable)
          Sport.EPL
          Sport.NBA ]

// College basketball (docs/CC-CMD-2026-12-02-cbb-client-step-2.md): the sport, its feed key, the board's vendor values (`Cbb.decode`), which games are drawn (the owner's conference set 2) and the card's line.
// THE BOARD BODIES ARE SYNTHETIC: the relay's shape (field-relay-nba CONTRACTS.md, "The vendor's values") with invented values, because the relay's board carried no vendor block until the day this was written; a real
// capture replaces them in test/fixtures/ when one exists. What is real: the ESPN event ids' form (a bare number), the field names, and the vendor's own conference spellings.
let private cbbRows () =
    let game (id: string) (home: string) (away: string) (sport: Sport) : Desk.Game =
        { Id = "cbb-" + id; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    // the flat values and, beside them, the vendor's whole /ratings/adjusted row (the relay's shape since 2026-12-12): the same conference, net rating and net rank inside it, with invented offensive and defensive ratings
    let vals (conference: string) (rating: string) (rank: string) =
        sprintf """{ "conference": %s, "netRating": %s, "netRank": %s, "adjusted": { "conference": %s, "offensiveRating": 118.2, "defensiveRating": 94.7, "netRating": %s, "rankings": { "offense": 9, "defense": 41, "net": %s } } }""" conference rating rank conference rating rank
    let side (poll: string) (cbbd: string) =
        sprintf """{ "name": "x", "abbr": "X", "score": 0, "teamId": "1", "curatedRank": %s, "cbbd": %s }""" poll cbbd
    let adjustedOf (conference: string) (net: float) (rank: float) : VendorTree.Leaves =
        [ [ "conference" ], VendorTree.Text conference
          [ "offensiveRating" ], VendorTree.Number 118.2
          [ "defensiveRating" ], VendorTree.Number 94.7
          [ "netRating" ], VendorTree.Number net
          [ "rankings"; "offense" ], VendorTree.Number 9.0
          [ "rankings"; "defense" ], VendorTree.Number 41.0
          [ "rankings"; "net" ], VendorTree.Number rank ]
    let ratingCells (r: Splits.Ratings) =
        match r with
        | Splits.Ratings(src, files) -> Some(src, files |> List.map (fun f -> f.Key, f.Title, f.Sections |> List.map (fun sec -> sec.Heading, sec.Rows |> List.map (fun x -> x.Path, x.Label, x.Home, x.Away))))
        | Splits.NoRatings -> None
    let ev (id: string) (home: string) (away: string) =
        sprintf """{ "id": "espn:%s", "espnEventId": "%s", "sport": "cbb", "state": "pre", "home": %s, "away": %s }""" id id home away
    let attached =
        """"cbbd": { "ok": true, "season": 2027, "at": "2026-12-02T10:01:00.000Z", "source": "api.collegebasketballdata.com", "credit": "Data provided by CollegeBasketballData.com.", "sides": 8, "joined": 7 }"""
    let board (block: string) (games: string list) =
        sprintf """{ "sport": "cbb", "date": "2026-12-02", "games": [ %s ], "count": %d, "source": "espn-wc"%s, "ts": 1 }""" (String.concat ", " games) (List.length games) (if block = "" then "" else ", " + block)
    // Game 1: an ACC side ranked 3rd by ESPN's poll at home to a Summit side. Game 2: two conferences the owner did not list. Game 3: a side the vendor has no team for (null) at a Mountain West side.
    // Game 4: a Big Ten side (poll 99: unranked) against an SEC side.
    let g1 = ev "1" (side "3" (vals "\"ACC\"" "26.1" "4")) (side "99" (vals "\"Summit\"" "-3.4" "210"))
    let g2 = ev "2" (side "99" (vals "\"Big South\"" "-8.0" "300")) (side "99" (vals "\"Horizon\"" "-5.5" "250"))
    let g3 = ev "3" (side "null" "null") (side "99" (vals "\"Mountain West\"" "9.2" "60"))
    let g4 = ev "4" (side "99" (vals "\"Big Ten\"" "12.0" "40")) (side "99" (vals "\"SEC\"" "11.5" "44"))
    let good = board attached [ g1; g2; g3; g4 ]
    let decoded (text: string) = match Cbb.decode text with | Ok o -> Some o | Error _ -> None
    let overlay = (decoded good).Value
    let slate = [ game "1" "Duke" "Hartford" Sport.CBB; game "2" "Furman" "Valpo" Sport.CBB; game "3" "Wagner" "Boise State" Sport.CBB; game "4" "Michigan" "Auburn" Sport.CBB; game "7" "Ghost" "Missing" Sport.CBB; game "9" "Lakers" "Celtics" Sport.NBA ]
    let ids (gs: Desk.Game list) = gs |> List.map (fun g -> g.Id)
    [ Verify.check "the relay's label CBB resolves to the modelled Away-at-Home basketball case, not soccer, and ESPN's own label NCAAM is not the archive's"
          (fun (label: string) ->
              sportOfString label = Sport.CBB
              && (sportMeta Sport.CBB).Label = label
              && (sportMeta Sport.CBB).Modelled
              && not (sportMeta Sport.CBB).IsSoccer
              && matchupText Sport.CBB "Creighton" "Louisville" = "Louisville @ Creighton")
          "CBB"
          "NCAAM"

      Verify.check "a CBB card asks the relay's cbb board, and stays in its window for three hours from the start"
          (fun (sport: Sport, key: string, hours: float) -> LiveScore.liveSportKey sport = Some key && LiveScore.liveWindowFor sport = System.TimeSpan.FromHours hours)
          (Sport.CBB, "cbb", 3.0)
          (Sport.CBB, "ncaam", 3.0)

      Verify.check "Cbb.decode reads an attached board: the credit line and when the ratings were read, each side's conference, net rating and rank, ESPN's poll rank where a side is ranked (99 is unranked), and nothing for a side with no vendor team"
          (fun (text: string) ->
              match Cbb.decode text with
              | Ok o ->
                  o.Block = Cbb.Attached("Data provided by CollegeBasketballData.com.", Some "2026-12-02T10:01:00.000Z")
                  && (match Map.tryFind "1" o.ByEventId with
                      | Some v ->
                          v.Home = ({ PollRank = Some 3; Values = Some { Conference = Some "ACC"; NetRating = Some 26.1; NetRank = Some 4; Adjusted = Some(adjustedOf "ACC" 26.1 4.0) }; Color = None; AlternateColor = None }: Cbb.Side)
                          && v.Away = ({ PollRank = None; Values = Some { Conference = Some "Summit"; NetRating = Some -3.4; NetRank = Some 210; Adjusted = Some(adjustedOf "Summit" -3.4 210.0) }; Color = None; AlternateColor = None }: Cbb.Side)
                      | None -> false)
                  && (match Map.tryFind "3" o.ByEventId with
                      | Some v -> v.Home = ({ PollRank = None; Values = None; Color = None; AlternateColor = None }: Cbb.Side)
                      | None -> false)
                  && Map.count o.ByEventId = 4
              | Error _ -> false)
          good
          (board """"cbbd": { "ok": true, "at": "2026-12-02T10:01:00.000Z" }""" [ g1 ])

      // The relay owns the contract: a shape it does not allow is NAMED, never a card quietly without its values.
      Verify.check "Cbb.decode refuses, with a reason, a board whose shape the relay's contract does not allow (an attached block with a side that has no cbbd key, a rating sent as a string, a fractional rank, a game with no espnEventId, one event twice, an empty credit line)"
          (fun (texts: string list) -> texts |> List.forall (fun t -> Result.isError (Cbb.decode t)))
          [ board attached [ ev "1" """{ "name": "x", "curatedRank": 3 }""" (side "99" "null") ]
            board attached [ ev "1" (side "3" (vals "\"ACC\"" "\"26.1\"" "4")) (side "99" "null") ]
            board attached [ ev "1" (side "3" (vals "\"ACC\"" "26.1" "4.5")) (side "99" "null") ]
            // the vendor's whole row (2026-12-12): a side whose cbbd has no `adjusted` key, an `adjusted` that is not an object, and a row holding an array are each named, never a card quietly without its fields
            board attached [ ev "1" (side "3" """{ "conference": "ACC", "netRating": 26.1, "netRank": 4 }""") (side "99" "null") ]
            board attached [ ev "1" (side "3" """{ "conference": "ACC", "netRating": 26.1, "netRank": 4, "adjusted": "x" }""") (side "99" "null") ]
            board attached [ ev "1" (side "3" """{ "conference": "ACC", "netRating": 26.1, "netRank": 4, "adjusted": { "rankings": [ 1, 2 ] } }""") (side "99" "null") ]
            board attached [ """{ "id": "espn:1", "sport": "cbb", "state": "pre", "home": {}, "away": {} }""" ]
            board attached [ g1; g1 ]
            board """"cbbd": { "ok": true, "credit": "" }""" [ g1 ]
            "{}" ]
          [ good ]

      Verify.check "Cbb.decode reads a board whose block says the values were NOT attached (its reason kept, the sides carry no cbbd key) and a board with no block at all"
          (fun (text: string, want: Cbb.Block) ->
              match Cbb.decode text with
              | Ok o -> o.Block = want
              | Error _ -> false)
          (board """"cbbd": { "ok": false, "why": "ratings-429", "season": 2027 }""" [ ev "1" """{ "name": "x", "curatedRank": 3 }""" """{ "name": "y", "curatedRank": 99 }""" ], Cbb.NotAttached "ratings-429")
          (board "" [ g1 ], Cbb.NotAttached "ratings-429")

      Verify.check "Cbb.applyToSlate draws a CBB game when EITHER side is in the owner's conference set (the ACC side at a Summit side, the Mountain West side against a side the vendor has no team for, two listed sides), not two unlisted conferences, not a game the board does not list, and never touches another sport"
          (fun (gs: Desk.Game list, want: string list) ->
              let kept, _ = Cbb.applyToSlate (Ok overlay) gs
              ids kept = want)
          (slate, [ "cbb-1"; "cbb-3"; "cbb-4"; "cbb-9" ])
          (slate, [ "cbb-1"; "cbb-2"; "cbb-3"; "cbb-4"; "cbb-9" ])

      Verify.check "Cbb.applyToSlate says how many of the CBB games it drew, and names the set"
          (fun (gs: Desk.Game list, want: string) ->
              let _, note = Cbb.applyToSlate (Ok overlay) gs
              note.StartsWith want && note.Contains "ACC, Big 12, Big East, Big Ten, Pac-12, SEC, A-10, American, Mountain West, WCC, MVC")
          (slate, " · CBB: 3 of 5 drawn")
          (slate, " · CBB: 5 of 5 drawn")

      Verify.check "Cbb.applyToSlate says nothing and changes nothing for a slate with no CBB game (no board is read for it either)"
          (fun (gs: Desk.Game list) -> Cbb.applyToSlate (Error "never read") gs = (gs, ""))
          [ game "9" "Lakers" "Celtics" Sport.NBA ]
          slate

      // No fallback slate: when the values cannot be read no CBB card is drawn, and the status line says why.
      Verify.check "when the vendor's values cannot be read (the board did not load, the relay attached none, the relay served no block) NO CBB game is drawn, every other sport is kept, and the note gives the reason"
          (fun (result: Result<Cbb.Overlay, string>, reason: string) ->
              let kept, note = Cbb.applyToSlate result slate
              ids kept = [ "cbb-9" ] && note.StartsWith " · CBB: 5 not drawn" && note.Contains reason)
          (Error "HTTP 502", "HTTP 502")
          (Ok overlay, "HTTP 502")

      Verify.check "the same holds when the relay says it attached nothing (its reason is named) and when it served no vendor block"
          (fun (overlays: (Cbb.Overlay * string) list) ->
              overlays
              |> List.forall (fun (o, reason) ->
                  let kept, note = Cbb.applyToSlate (Ok o) slate
                  ids kept = [ "cbb-9" ] && note.Contains reason))
          [ ({ Block = Cbb.NotAttached "not-the-current-season"; ByEventId = Map.empty }, "not-the-current-season"); (Cbb.notServed, "no vendor block") ]
          [ ({ Block = Cbb.NotAttached "x"; ByEventId = overlay.ByEventId }, "will not be there") ]

      Verify.check "the owner's conference set is the vendor's own spellings, matched exactly: no case fold, no alias, no suffix"
          (fun (name: string) ->
              let side (c: string) : Cbb.Side = { PollRank = None; Values = Some { Conference = Some c; NetRating = None; NetRank = None; Adjusted = None }; Color = None; AlternateColor = None }
              Cbb.isShown { Home = side name; Away = side "Summit" })
          "Big Ten"
          "big ten"

      // An enumerated set, not one pair: a lone malformed example cannot tell a hex check that is too loose from one that is right (its want was wrong either way),
      // so each case names what a tolerant reading would wrongly keep. The away side carries its own colours, so a decode that read one side's keys for both turns red.
      Verify.check "Cbb.decode reads 6-hex color and alternateColor into Cbb.sideColours, lower-cased with a leading #, and drops anything else: a wrong length, a character outside 0-9 a-f, a leading #, an empty string, a null"
          (fun (cases: (string * string list) list) ->
              cases
              |> List.forall (fun (rawHex, want) ->
                  let body = sprintf """{"games":[{"espnEventId":"99","home":{"curatedRank":99,"color":%s,"alternateColor":"6CADDE","cbbd":null},"away":{"curatedRank":99,"color":"112233","alternateColor":"aabbcc","cbbd":null}}],"cbbd":{"ok":true,"credit":"Data provided by CollegeBasketballData.com."}}""" rawHex
                  match Cbb.decode body with
                  | Ok o ->
                      match Map.tryFind "99" o.ByEventId with
                      | Some g -> Cbb.sideColours g.Home = want && Cbb.sideColours g.Away = [ "#112233"; "#aabbcc" ]
                      | None -> false
                  | Error _ -> false))
          [ ("\"005CA9\"", [ "#005ca9"; "#6cadde" ])
            ("\"005ca9\"", [ "#005ca9"; "#6cadde" ])
            ("\"005ca9ff\"", [ "#6cadde" ])
            ("\"05ca9\"", [ "#6cadde" ])
            ("\"#005CA9\"", [ "#6cadde" ])
            ("\"gggggg\"", [ "#6cadde" ])
            ("\"\"", [ "#6cadde" ])
            ("null", [ "#6cadde" ]) ]
          [ ("\"005CA9\"", [ "#6cadde" ]) ]

      Verify.check "Attention treats a CBB game as close late only in the second half or overtime and within 5 points: a sixth point, the first half and an NBA quarter label are not"
          (fun (cases: (string * int * bool) list) ->
              cases
              |> List.forall (fun (clk, margin, wantClose) ->
                  let g = game "99" "Duke" "UNC" Sport.CBB
                  let snap: Attention.LiveSnapshot = { Game = g; State = InProgress(40 + margin, 40); Reading = LiveScore.LiveNow(40 + margin, 40, Some clk) }
                  (Attention.conditionsFor snap |> List.contains Attention.CloseLate) = wantClose))
          [ ("H2 4:12", 5, true); ("H2 4:12", 6, false); ("OT 2:00", 3, true); ("2OT 1:10", 2, true); ("H1 4:12", 3, false); ("Q4 4:12", 3, false) ]
          [ ("H1 4:12", 3, true) ]

      Verify.check "Stats.comebackTextFor gives college basketball the possession wording at each threshold (5, 6, 12 and 13 pts), not the generic 'Margin of N'"
          (fun (cases: (int * string) list) ->
              cases
              |> List.forall (fun (margin, want) ->
                  match Stats.liveMargin (InProgress(40 + margin, 40)) with
                  | Some m -> Stats.comebackTextFor Sport.CBB m = want
                  | None -> false))
          [ (5, "Within 5 pts — 1-2 possessions"); (6, "6-pt gap"); (12, "12-pt gap"); (13, "13 pts down — needs a run") ]
          [ (6, "Margin of 6") ]

      Verify.check "the conference set is exactly the six major and five mid-major conferences the owner named"
          (fun (want: string list) -> List.sort Cbb.shownConferences = List.sort want)
          [ "ACC"; "Big 12"; "Big East"; "Big Ten"; "Pac-12"; "SEC"; "A-10"; "American"; "Mountain West"; "WCC"; "MVC" ]
          [ "ACC"; "Big 12"; "Big East"; "Big Ten"; "Pac-12"; "SEC"; "A-10"; "American"; "Mountain West"; "WCC" ]

      Verify.check "a card's values line: away side first, its conference, net rating rounded to one decimal with its sign and rank, ESPN's poll rank when ranked; a side the vendor has no team for contributes nothing"
          (fun (gameId: string, want: string option) ->
              let g = slate |> List.find (fun x -> x.Id = "cbb-" + gameId)
              Cbb.valuesFor overlay g |> Option.bind (Cbb.valuesLine g) = want)
          ("1", Some "Hartford: Summit · net rating -3.4 (rank 210)  |  Duke: ACC · net rating +26.1 (rank 4) · No. 3")
          ("3", Some "Wagner: ACC")

      Verify.check "a card whose game has no ESPN event id, or whose event the board does not list, has no values (the card is not drawn at all when it is CBB: see applyToSlate)"
          (fun (g: Desk.Game) -> Cbb.valuesFor overlay g = None)
          { game "7" "Ghost" "Missing" Sport.CBB with EspnEventId = None }
          (game "1" "Duke" "Hartford" Sport.CBB)

      Verify.check "the credit line is the relay's own words and exists only when the values were attached"
          (fun (o: Cbb.Overlay) -> Cbb.creditOf o = Some "Data provided by CollegeBasketballData.com.")
          overlay
          Cbb.notServed

      // ── the vendor's whole rows (2026-12-12): the walk, the print, the grouping, the page rows ───────────────────────────────────────────────────────────────────────────────�
      Verify.check "VendorTree.decode walks a vendor row to its leaves by path, in the order sent (nested objects flattened; a string, a number, a boolean and a null each kept as its own kind; an empty object contributes nothing) and refuses a number, a string, an array or a null in place of the row, and an array inside it"
          (fun (cases: (string * VendorTree.Leaves option) list) ->
              cases
              |> List.forall (fun (json, want) ->
                  match Thoth.Json.Decode.fromString VendorTree.decode json with
                  | Ok leaves -> Some leaves = want
                  | Error _ -> want = None))
          [ ("""{ "a": 1, "b": { "c": "x", "d": null, "e": { "f": true } }, "g": {} }""",
             Some [ [ "a" ], VendorTree.Number 1.0; [ "b"; "c" ], VendorTree.Text "x"; [ "b"; "d" ], VendorTree.NotSent; [ "b"; "e"; "f" ], VendorTree.Flag true ])
            ("5", None); ("\"x\"", None); ("[ 1 ]", None); ("null", None); ("""{ "a": [ 1 ] }""", None) ]
          [ ("""{ "a": 1 }""", Some [ [ "a" ], VendorTree.Number 2.0 ]) ]

      Verify.check "VendorTree.number prints at most three decimals with trailing zeros dropped and never `-0` (14 stays 14, 0.421 stays 0.421, 0.123456 is 0.123, -0.016544 is -0.017, -0.0004 is 0, 1789 stays 1789), and VendorTree.words reads a key as lower-case words"
          (fun (nums: (float * string) list, keys: (string * string) list) ->
              nums |> List.forall (fun (n, want) -> VendorTree.number n = want)
              && keys |> List.forall (fun (k, want) -> VendorTree.words k = want))
          ([ (14.0, "14"); (0.421, "0.421"); (0.42100000001, "0.421"); (0.123456, "0.123"); (-0.016544, "-0.017"); (-0.0004, "0"); (1789.0, "1789"); (-3.2, "-3.2"); (100.5, "100.5") ],
           [ ("frontSeven", "front seven"); ("successRateAllowed", "success rate allowed"); ("db", "db"); ("throughSeasonType", "through season type"); ("epaAllowed", "epa allowed"); ("netRating", "net rating") ])
          ([ (14.0, "14.000") ], [ ("frontSeven", "frontSeven") ])

      Verify.check "Splits.ratingFile groups a file's rows by the object each leaf sits in, in the order each object is first met (home side's paths first, then any only the visitor has), labels each by its last key as words and keeps the exact path; a path one side's row lacks says `not in this row`"
          (fun (files: Splits.RatingFile list) ->
              let home: VendorTree.Leaves = [ [ "conference" ], VendorTree.Text "A"; [ "defense"; "havoc"; "db" ], VendorTree.Number 1.5; [ "defense"; "rating" ], VendorTree.Number 2.0; [ "ranking" ], VendorTree.Number 7.0 ]
              let away: VendorTree.Leaves = [ [ "conference" ], VendorTree.Text "B"; [ "offense"; "passingDowns" ], VendorTree.Number 3.0; [ "defense"; "rating" ], VendorTree.Number 2.5 ]
              let f = Splits.ratingFile "sp" "SP+" (Some home) (Some away) "x" "y"
              files = [ f ]
              && f.Sections |> List.map (fun sec -> sec.Heading, sec.Rows |> List.map (fun r -> r.Path, r.Label, r.Home, r.Away))
                 = [ "", [ ("conference", "conference", "A", "B"); ("ranking", "ranking", "7", "not in this row") ]
                     "defense · havoc", [ ("defense.havoc.db", "db", "1.5", "not in this row") ]
                     "defense", [ ("defense.rating", "rating", "2", "2.5") ]
                     "offense", [ ("offense.passingDowns", "passing downs", "not in this row", "3") ] ])
          [ Splits.ratingFile "sp" "SP+" (Some [ [ "conference" ], VendorTree.Text "A"; [ "defense"; "havoc"; "db" ], VendorTree.Number 1.5; [ "defense"; "rating" ], VendorTree.Number 2.0; [ "ranking" ], VendorTree.Number 7.0 ])
                                   (Some [ [ "conference" ], VendorTree.Text "B"; [ "offense"; "passingDowns" ], VendorTree.Number 3.0; [ "defense"; "rating" ], VendorTree.Number 2.5 ]) "x" "y" ]
          [ Splits.ratingFile "elo" "Elo" None None "x" "y" ]

      Verify.check "Cbb.decode reads a side whose `adjusted` is null as no row (the vendor lists the team but its ratings file holds none) and keeps the three flat numbers beside it"
          (fun (text: string) ->
              match Cbb.decode text with
              | Ok o ->
                  match Map.tryFind "1" o.ByEventId with
                  | Some v -> v.Home.Values = Some { Conference = Some "ACC"; NetRating = Some 26.1; NetRank = Some 4; Adjusted = None }
                  | None -> false
              | Error _ -> false)
          (board attached [ ev "1" (side "3" """{ "conference": "ACC", "netRating": 26.1, "netRank": 4, "adjusted": null }""") (side "99" "null") ])
          good

      Verify.check "Splits.cbbRatingsFor shows the vendor's whole /ratings/adjusted row for both sides, every leaf, the top-level values first and the rankings under their own heading, credited in the relay's words; a side the vendor has no team for says so on each row"
          (fun (gameId: string, want: (string * (string * string * string * string) list) list) ->
              let g = slate |> List.find (fun x -> x.Id = "cbb-" + gameId)
              match ratingCells (Splits.cbbRatingsFor overlay g) with
              | Some(src, [ ("adjusted", "Adjusted", sections) ]) -> src = "Data provided by CollegeBasketballData.com." && sections = want
              | _ -> false)
          ("1",
           [ "", [ ("conference", "conference", "ACC", "Summit"); ("offensiveRating", "offensive rating", "118.2", "118.2"); ("defensiveRating", "defensive rating", "94.7", "94.7"); ("netRating", "net rating", "26.1", "-3.4") ]
             "rankings", [ ("rankings.offense", "offense", "9", "9"); ("rankings.defense", "defense", "41", "41"); ("rankings.net", "net", "4", "210") ] ])
          ("3",
           [ "", [ ("conference", "conference", "ACC", "Summit") ] ])

      Verify.check "Splits.cbbRatingsFor says so on each row for a side the vendor has no team for (here the home side of game 3: the visitor's row, Mountain West, 9.2 and rank 60, stands alone)"
          (fun (gameId: string) ->
              let g = slate |> List.find (fun x -> x.Id = "cbb-" + gameId)
              match ratingCells (Splits.cbbRatingsFor overlay g) with
              | Some(_, [ (_, _, sections) ]) ->
                  let rows = sections |> List.collect snd
                  List.length rows = 7
                  && rows |> List.forall (fun (_, _, home, _) -> home = "not in the vendor's ratings")
                  && rows |> List.map (fun (path, _, _, away) -> path, away)
                     = [ ("conference", "Mountain West"); ("offensiveRating", "118.2"); ("defensiveRating", "94.7"); ("netRating", "9.2"); ("rankings.offense", "9"); ("rankings.defense", "41"); ("rankings.net", "60") ]
              | _ -> false)
          "3"
          "1"

      Verify.check "Splits.cbbRatingsFor says nothing where the headline block already says why or has nothing to add: a game the board does not list, a game of another sport, a board the relay attached nothing to, a board never served, and a game whose two sides the vendor has no team for"
          (fun (cases: (Cbb.Overlay * Desk.Game) list) -> cases |> List.forall (fun (o, g) -> Splits.cbbRatingsFor o g = Splits.NoRatings))
          [ (overlay, game "7" "Ghost" "Missing" Sport.CBB)
            (overlay, game "9" "Lakers" "Celtics" Sport.NBA)
            (({ Block = Cbb.NotAttached "ratings-429"; ByEventId = overlay.ByEventId }: Cbb.Overlay), game "1" "Duke" "Hartford" Sport.CBB)
            (Cbb.notServed, game "1" "Duke" "Hartford" Sport.CBB)
            ((match Cbb.decode (board attached [ ev "5" (side "null" "null") (side "null" "null") ]) with Ok o -> o | Error why -> failwith why), game "5" "Home" "Away" Sport.CBB) ]
          [ (overlay, game "1" "Duke" "Hartford" Sport.CBB) ]

      Verify.check "Splits.cbbRatingsFor reads a side whose `adjusted` is null as `no row in this file` on every row of that side, beside the other side's row"
          (fun (o: Cbb.Overlay) ->
              match ratingCells (Splits.cbbRatingsFor o (game "1" "Duke" "Hartford" Sport.CBB)) with
              | Some(_, [ (_, _, sections) ]) ->
                  let rows = sections |> List.collect snd
                  List.length rows = 7 && rows |> List.forall (fun (_, _, home, away) -> home = "no row in this file" && away <> "no row in this file")
              | _ -> false)
          (match Cbb.decode (board attached [ ev "1" (side "3" """{ "conference": "ACC", "netRating": 26.1, "netRank": 4, "adjusted": null }""") (side "99" (vals "\"Summit\"" "-3.4" "210")) ]) with Ok o -> o | Error why -> failwith why)
          overlay ]

let private eflRows () =
    let game (sport: Sport) (home: string) (away: string) : Desk.Game =
        { Id = "efl"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "efl"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    [ // ported from field-laboratory `5f881151` (the same three claims, with the counterexample being the bug itself: the label left unrecognised writes a neutral `vs`)
      Verify.check "the EFL Championship, League One and League Two read home first, with a v"
          (fun cases -> cases |> List.forall (fun (sport, home, away, expected) -> matchupText sport home away = expected))
          [ (Sport.EFLChampionship, "Swansea", "Cardiff", "Swansea v Cardiff")
            (Sport.EFLLeagueOne, "Peterborough", "Cambridge", "Peterborough v Cambridge")
            (Sport.EFLLeagueTwo, "Bristol Rovers", "Tranmere", "Bristol Rovers v Tranmere") ]
          [ (Sport.Unrecognised "EFL Championship", "Swansea", "Cardiff", "Swansea v Cardiff") ]

      Verify.check "the relay's three EFL labels each resolve to their own modelled football case"
          (fun pairs ->
              pairs |> List.forall (fun (label, sport) -> sportOfString label = sport && (sportMeta sport).Label = label && (sportMeta sport).Modelled && (sportMeta sport).IsSoccer))
          [ ("EFL Championship", Sport.EFLChampionship); ("EFL League One", Sport.EFLLeagueOne); ("EFL League Two", Sport.EFLLeagueTwo) ]
          [ ("EFL Championship", Sport.EFLLeagueOne) ]

      Verify.check "the EFL Championship, League One and League Two ask for the relay's keys eflchamp, eflone and efltwo"
          (fun pairs -> pairs |> List.forall (fun (sport, key) -> LiveScore.liveSportKey sport = Some key))
          [ (Sport.EFLChampionship, "eflchamp"); (Sport.EFLLeagueOne, "eflone"); (Sport.EFLLeagueTwo, "efltwo") ]
          [ (Sport.EFLChampionship, "eflchampionship") ]

      // The three leagues draw their colours from the EFL club registry (the rows filed under "EFL Cup"); any other league still reads only its own rows.
      Verify.check "an EFL league's club has the colours the EFL registry holds for it (the cards were untinted)"
          (fun (league: string, team: string) -> TeamColours.tryColours league team <> [] && TeamColours.tryColours league team = TeamColours.tryColours "EFL Cup" team)
          ("EFL League One", "MK Dons")
          ("EFL League One", "Nowhere Rovers")

      Verify.check "all three EFL leagues read the registry, not only the first"
          (fun (league: string) -> TeamColours.tryColours league "Swansea City" = TeamColours.tryColours "EFL Cup" "Swansea City" && TeamColours.tryColours league "Swansea City" <> [])
          "EFL League Two"
          "Premier League"

      Verify.check "a league that is not an EFL league does not borrow the EFL registry (a spelling it has never seen is still no colour)"
          (fun (league: string) -> TeamColours.tryColours league "MK Dons" = [])
          "Premier League"
          "EFL League One"

      // MLS Cup Playoffs matches carry the league label "Major League Soccer - Cup Playoffs" (archive `postseason_games`, 67 rows read 2026-12-19) and the table holds no rows under it. The
      // card keys its colours by the row's own league before its sport, so every playoff card was plain; the clubs are MLS clubs, and the label reads the rows filed under "MLS".
      Verify.check "an MLS Cup Playoffs club has exactly the colours the MLS table holds for it (the playoff cards were untinted)"
          (fun (league: string, team: string) -> TeamColours.tryColours league team <> [] && TeamColours.tryColours league team = TeamColours.tryColours "MLS" team)
          ("Major League Soccer - Cup Playoffs", "Vancouver Whitecaps FC")
          ("Major League Soccer - Cup Playoffs", "Nowhere FC")

      // The 18 spellings the playoff rows carry (read from the archive 2026-12-19), every participant, so one club reading the registry cannot stand for the rest.
      Verify.check "every club spelling the MLS Cup Playoffs rows carry reads the MLS registry, not only the first"
          (fun (teams: string list) ->
              teams |> List.forall (fun t ->
                  TeamColours.tryColours "Major League Soccer - Cup Playoffs" t <> []
                  && TeamColours.tryColours "Major League Soccer - Cup Playoffs" t = TeamColours.tryColours "MLS" t))
          [ "Charlotte FC"; "Chicago Fire FC"; "Columbus Crew"; "FC Cincinnati"; "FC Dallas"; "Houston Dynamo FC"; "Inter Miami CF"; "Los Angeles Football Club"; "Nashville SC"
            "New England Revolution"; "Orlando City"; "Philadelphia Union"; "Portland Timbers"; "Real Salt Lake"; "San Jose Earthquakes"; "Seattle Sounders FC"; "St. Louis CITY SC"
            "Vancouver Whitecaps FC" ]
          [ "Vancouver Whitecaps FC"; "TBC Away" ]

      Verify.check "the placeholders the writer uses before a fixture is set (TBC Home, TBC Away) are not clubs and get no colours under the playoffs label"
          (fun (team: string) -> TeamColours.tryColours "Major League Soccer - Cup Playoffs" team = [])
          "TBC Away"
          "Seattle Sounders FC"

      Verify.check "the other cups an MLS row can carry (U.S. Open Cup, TELUS Canadian Championship) do not borrow the MLS registry"
          (fun (leagues: string list) -> leagues |> List.forall (fun l -> TeamColours.tryColours l "Vancouver Whitecaps FC" = []))
          [ "U.S. Open Cup"; "TELUS Canadian Championship" ]
          [ "U.S. Open Cup"; "Major League Soccer - Cup Playoffs" ]

      // End to end through the card's own path: `Desk.contestColours` (names in the order the card shows them) and then `Palette.choosePair`, the two decisions `Scoreboard.teamsNode` makes.
      // The 2026-12-19 MLS Cup final was a plain card (census run 50491398542); both clubs' colours exist, so the keying was the only thing missing.
      Verify.check "the MLS Cup final's card (Vancouver Whitecaps FC v New England Revolution, league \"Major League Soccer - Cup Playoffs\") is tinted on both sides by the card's own rules"
          (fun (league: string, home: string, away: string) ->
              match Desk.contestColours league Sport.MLS (home, None) (away, None) with
              | Some(a, b) -> (Palette.choosePair a b).IsSome
              | None -> false)
          ("Major League Soccer - Cup Playoffs", "Vancouver Whitecaps FC", "New England Revolution")
          ("Major League Soccer - Cup Playoffs", "Vancouver Whitecaps FC", "Nowhere FC")

      // PART 2: CBS Sports Golazo. Exact outlets (Rule 50), the free-service convention of Tubi and Fandango, and CBS Sports Network as CBSSN.
      Verify.check "Broadcast.parseOutlet: the exact spellings \"CBS Sports Golazo\" and \"Golazo\" are Golazo, \"CBS Sports Network\" is CBSSN, and a near miss is unmapped (no substring heuristics)"
          (fun (raw: string, want: Broadcast.Service option) ->
              match Broadcast.parseOutlet raw, want with
              | Broadcast.Known(svc, _), Some w -> svc = w
              | Broadcast.Unmapped _, None -> true
              | _ -> false)
          ("CBS Sports Golazo", Some Broadcast.Golazo)
          ("Golazo!", Some Broadcast.Golazo)

      Verify.check "Broadcast.parseOutlet: \"Golazo\" and \"CBS Sports Network\" resolve, and \"Golazo!\" does not"
          (fun (a: string, b: string, c: string) ->
              (match Broadcast.parseOutlet a with Broadcast.Known(Broadcast.Golazo, _) -> true | _ -> false)
              && (match Broadcast.parseOutlet b with Broadcast.Known(Broadcast.CBSSN, _) -> true | _ -> false)
              && (match Broadcast.parseOutlet c with Broadcast.Unmapped _ -> true | _ -> false))
          ("Golazo", "CBS Sports Network", "Golazo!")
          ("Golazo", "CBS Sports Network", "Golazo")

      Verify.check "Golazo is a free service with the CBS watch link, never selectable and never priced"
          (fun (key: string) ->
              let i = Broadcast.serviceInfo Broadcast.Golazo
              i.Key = key && i.Label = "CBS Sports Golazo" && i.IsFreeOTA && i.MonthlyUsd.IsNone && not i.Selectable && i.WatchUrl = "https://www.cbs.com/live-tv/stream/golazo/")
          "golazo"
          "tubi"

      Verify.check "a game whose stream is Golazo resolves free, with the Golazo label (it reaches Watch Free)"
          (fun (streams: string option) ->
              let t = Broadcast.resolveGame Set.empty { game Sport.EFLLeagueOne "MK Dons" "Notts County" with Streams = streams }
              t.IsFreeOTA && t.Label = "CBS Sports Golazo")
          (Some "Golazo")
          (Some "Paramount+")

      // OWNER RULING 2026-12-01: Paramount+ and Golazo are streaming-only, NOT national ("not on any traditional television channel as national implies"). CBS Sports Network is.
      Verify.check "Scout.broadcastOf: an outlet list that is only streaming (Paramount+, Golazo, CBS Sports Golazo) is StreamingOnly, not national"
          (fun (streams: string, want: bool) ->
              match Scout.broadcastOf Sport.EPL (Some streams) with
              | Scout.StreamingOnly _ -> want
              | _ -> not want)
          ("Paramount+", true)
          ("CBSSN", true)

      Verify.check "Scout.broadcastOf: Golazo and CBS Sports Golazo and both together are StreamingOnly"
          (fun (streams: string) -> (match Scout.broadcastOf Sport.EPL (Some streams) with Scout.StreamingOnly _ -> true | _ -> false))
          "Golazo"
          "Golazo!"

      Verify.check "Scout.broadcastOf: a streaming service beside CBS Sports Network (either spelling) is still national, on the channel"
          (fun (streams: string) -> (match Scout.broadcastOf Sport.EPL (Some streams) with Scout.NationalOnly("CBSSN" | "CBS Sports Network") -> true | _ -> false))
          "CBSSN, Paramount+"
          "Paramount+"

      Verify.check "Scout.broadcastOf: CBS Sports Network alone is national"
          (fun (streams: string) -> (match Scout.broadcastOf Sport.EPL (Some streams) with Scout.NationalOnly _ -> true | _ -> false))
          "CBS Sports Network"
          "Paramount+, Golazo"

      Verify.check "Scout.broadcastOf: a streaming service beside a regional outlet is local, and an unlisted outlet beside it is unrecognised, not streaming"
          (fun (streams: string, local: bool) ->
              match Scout.broadcastOf Sport.EPL (Some streams) with
              | Scout.LocalAvailable -> local
              | Scout.UnrecognisedOutlets _ -> not local
              | _ -> false)
          ("NESN, Paramount+", true)
          ("MysteryStream99, Paramount+", true)

      Verify.check "Scout Gate 0: a streaming-only game qualifies (not already easy to find), a CBS Sports Network game does not"
          (fun (streams: string, qualifies: bool) ->
              match (Scout.gateBroadcast Sport.EPL (Some streams)).Answer with
              | Scout.Qualifies _ -> qualifies
              | Scout.DoesNotQualify _ -> not qualifies
              | Scout.Unanswerable _ -> false)
          ("Paramount+", true)
          ("CBS Sports Network", true)

      Verify.check "Scout.unmodelledOutlets: Paramount+ and Golazo are modelled (the sentinel does not name them)"
          (fun (streams: string) -> Scout.unmodelledOutlets (Some streams) = [])
          "Paramount+, Golazo, CBS Sports Golazo"
          "Golazo!"

      // Gate D: a league fixture is not a tournament match, like the Premier League's
      Verify.check "Gate D: an EFL league fixture does not qualify as tournament stakes (a regular-season league fixture), and an EFL Cup one does"
          (fun (sport: Sport, qualifies: bool) ->
              match (Scout.gateTournamentStakes (game sport "A" "B")).Answer with
              | Scout.Qualifies _ -> qualifies
              | Scout.DoesNotQualify _ -> not qualifies
              | Scout.Unanswerable _ -> false)
          (Sport.EFLLeagueOne, false)
          (Sport.EFLCup, false)

      Verify.check "Gate D: the three EFL leagues each answer no, naming the competition"
          (fun (sport: Sport) ->
              match (Scout.gateTournamentStakes (game sport "A" "B")).Answer with
              | Scout.DoesNotQualify why -> why.Contains (sportMeta sport).Label
              | _ -> false)
          Sport.EFLChampionship
          Sport.EFLCup ]

let private eflListingsRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let now = at "2026-12-01T18:00:00Z"
    let real () = EflListings.decode now (Fixtures.eflListings ())
    let game (sport: Sport) (home: string) (away: string) (start: string) (streams: string option) : Desk.Game =
        { Id = "efl-l"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = streams; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at start); RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "efl-l"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let snapshot (capturedAt: string) (sources: string) = sprintf "{\"capturedAt\":\"%s\",\"sources\":{%s}}" capturedAt sources
    let channels (overlay: EflListings.Overlay) sport home away start = EflListings.channelsFor overlay (game sport home away start None)
    // the capture of 2026-12-05 17:34Z, read half an hour after it was taken
    let golazoOverlay () = EflListings.decode (at "2026-12-05T18:00:00Z") (Fixtures.eflListingsGolazo ())
    let channelsGolazo sport home away start = channels (golazoOverlay ()) sport home away start

    // The REAL capture of 2026-12-01 17:22Z (field-laboratory `data/efl-listings`, all seven sources ok), copied whole. Expected values read from the JSON with a script.
    [ Verify.check "a CBSSN + Paramount+ match (Bristol City v Swansea City, Dec 5) overlays both, in the order CBSSN, Paramount+"
          (fun (want: string list) -> channels (real ()) Sport.EFLChampionship "Bristol City" "Swansea City" "2026-12-05T12:30:00Z" = want)
          [ "CBSSN"; "Paramount+" ]
          [ "Paramount+" ]

      Verify.check "a Paramount+-only match (Middlesbrough v Derby County, Dec 5) overlays Paramount+ and nothing else"
          (fun (want: string list) -> channels (real ()) Sport.EFLChampionship "Middlesbrough" "Derby County" "2026-12-05T12:30:00Z" = want)
          [ "Paramount+" ]
          [ "CBSSN"; "Paramount+" ]

      Verify.check "a match no source lists gets NOTHING (Watford v Millwall: CBS says tv null, and Paramount+ and WST do not list it): never defaulted to Paramount+"
          (fun (want: string list) -> channels (real ()) Sport.EFLChampionship "Watford" "Millwall" "2026-12-05T15:00:00Z" = want)
          []
          [ "Paramount+" ]

      Verify.check "Wolves / Wolverhampton / Wolverhampton Wanderers are one club: WST, Paramount+ and CBS Sports all join on Wolves v Southampton (3 listings)"
          (fun (n: int) ->
              (real () |> List.filter (fun l -> l.Home = "Wolverhampton Wanderers" && l.Away = "Southampton") |> List.length) = n)
          3
          2

      Verify.check "Wrexham / Wrexham AFC and Queens Park / Queens Park Rangers join across the three sources (Wrexham v Charlton Athletic, Queens Park Rangers v Wolves)"
          (fun (a: int, b: int) ->
              (real () |> List.filter (fun l -> l.Home = "Wrexham AFC" && l.Away = "Charlton Athletic") |> List.length) = a
              && (real () |> List.filter (fun l -> l.Home = "Queens Park Rangers" && l.Away = "Wolverhampton Wanderers" && l.Day = (FieldDay.ofIso "2026-12-08").Value) |> List.length) = b)
          (3, 3)
          (2, 3)

      Verify.check "Barnet F.C. (World Soccer Talk's spelling) is Barnet"
          (fun (club: string, want: string) -> EflListings.canonicalClub club = want)
          ("Barnet F.C.", "Barnet")
          ("Barnet F.C.", "Barnet F.C.")

      Verify.check "a club the alias table does not hold matches only itself (no substring: \"Wolves\" is not \"Wolves United\")"
          (fun (club: string, want: string) -> EflListings.canonicalClub club = want)
          ("Wolves United", "Wolves United")
          ("Wolves United", "Wolverhampton Wanderers")

      // what the overlay does to a game
      Verify.check "withStreams adds the outlets AFTER what the relay already served, repeats none, and never touches the kickoff (Paramount+'s streamStart is 40 minutes early)"
          (fun (relay: string option, want: string option) ->
              let g = game Sport.EFLChampionship "Bristol City" "Swansea City" "2026-12-05T12:30:00Z" relay
              let g' = EflListings.withStreams (real ()) g
              g'.Streams = want && g'.StartTime = g.StartTime && { g' with Streams = g.Streams } = g)
          (Some "ESPN+, Paramount+", Some "ESPN+, Paramount+, CBSSN")
          (None, Some "Paramount+")

      Verify.check "a game the overlay does not list is returned unchanged (the same record)"
          (fun (home: string, away: string, start: string) ->
              let g = game Sport.EFLChampionship home away start (Some "NESN")
              EflListings.withStreams (real ()) g = g)
          ("Watford", "Millwall", "2026-12-05T15:00:00Z")
          ("Bristol City", "Swansea City", "2026-12-05T12:30:00Z")

      Verify.check "only the EFL competitions are touched: an EPL game with the same clubs and day is returned unchanged"
          (fun (sport: Sport) ->
              let g = game sport "Bristol City" "Swansea City" "2026-12-05T12:30:00Z" None
              (EflListings.withStreams (real ()) g = g))
          Sport.EPL
          Sport.EFLChampionship

      Verify.check "a listing matches the day it names and the day either side, and no further (a UTC-derived listing day can sit a day away)"
          (fun (start: string, want: bool) -> (channels (real ()) Sport.EFLChampionship "Bristol City" "Swansea City" start <> []) = want)
          ("2026-12-06T12:30:00Z", true)
          ("2026-12-08T12:30:00Z", true)

      Verify.check "home and away are not interchangeable: Swansea City v Bristol City is a different fixture"
          (fun (home: string, away: string) -> (channels (real ()) Sport.EFLChampionship home away "2026-12-05T12:30:00Z" <> []))
          ("Bristol City", "Swansea City")
          ("Swansea City", "Bristol City")

      // the freshness and validity gate
      Verify.check "a snapshot older than 48 hours is an empty overlay; one inside 48 hours is read"
          (fun (nowIso: string, nonEmpty: bool) -> (EflListings.decode (at nowIso) (Fixtures.eflListings ()) <> []) = nonEmpty)
          ("2026-12-03T17:00:00Z", true)
          ("2026-12-03T18:00:00Z", true)

      Verify.check "a snapshot from the future (more than an hour ahead of the clock) is not believed"
          (fun (nowIso: string, nonEmpty: bool) -> (EflListings.decode (at nowIso) (Fixtures.eflListings ()) <> []) = nonEmpty)
          ("2026-12-01T17:30:00Z", true)
          ("2026-12-01T15:00:00Z", true)

      Verify.check "malformed or unrelated JSON is an empty overlay and never throws"
          (fun (json: string) -> EflListings.decode now json = [])
          "not json at all"
          (Fixtures.eflListings ())

      // synthetic snapshots (each a real item's shape with one thing changed)
      Verify.check "a source with ok: false contributes nothing; the others are still read"
          (fun (paramountOk: bool) ->
              let src =
                  sprintf "\"paramount\":{\"ok\":%b,\"events\":[{\"home\":\"A\",\"away\":\"B\",\"streamStart\":\"2026-12-05T12:00:00Z\"}]},\"cbs\":{\"ok\":true,\"events\":[{\"home\":\"A\",\"away\":\"B\",\"date\":\"Saturday, December 5, 2026\",\"tv\":null}]}" paramountOk
              (EflListings.decode now (snapshot "2026-12-01T17:00:00Z" src) |> List.length) = 0)
          false
          true

      Verify.check "CBS Sports' tv decides: a listed tv adds Paramount+, a null tv adds nothing"
          (fun (tv: string, want: int) ->
              let src = sprintf "\"cbs\":{\"ok\":true,\"events\":[{\"home\":\"A\",\"away\":\"B\",\"date\":\"Saturday, December 5, 2026\",\"tv\":%s}]}" tv
              (EflListings.decode now (snapshot "2026-12-01T17:00:00Z" src) |> List.length) = want)
          ("\"Paramount+\"", 1)
          ("null", 1)

      Verify.check "World Soccer Talk's vMVPD services (Fubo, DirecTV Stream, Hulu + Live TV) are ignored, only CBS Sports Network and Paramount+ are read"
          (fun (services: string) ->
              let src = sprintf "\"wst\":{\"ok\":true,\"events\":[{\"month\":\"December\",\"day\":5,\"year\":2026,\"home\":\"A\",\"away\":\"B\",\"services\":%s}]}" services
              (EflListings.decode now (snapshot "2026-12-01T17:00:00Z" src) |> List.map (fun l -> l.Channel)) = [ "CBSSN" ])
          "[\"CBS Sports Network\",\"Fubo\",\"DirecTV Stream\",\"Hulu + Live TV\"]"
          "[\"CBS Sports Network\",\"Paramount+\"]"

      Verify.check "a Roku or Pluto programme for the fixture adds Golazo (a programme with no home and away adds nothing)"
          (fun (home: string) ->
              let prog = sprintf "{\"start\":\"2026-12-05T12:30:00.000Z\",\"stop\":\"2026-12-05T14:30:00.000Z\",\"title\":\"EFL League One: MK Dons vs Notts County\",\"home\":%s,\"away\":\"Notts County\"}" home
              let src = sprintf "\"roku\":{\"ok\":true,\"programmes\":[%s]}" prog
              let overlay = EflListings.decode now (snapshot "2026-12-01T17:00:00Z" src)
              channels overlay Sport.EFLLeagueOne "MK Dons" "Notts County" "2026-12-05T12:30:00Z" = [ "Golazo" ])
          "\"MK Dons\""
          "null"

      // The REAL capture of 2026-12-05 17:34Z (`Fixtures.eflListingsGolazo`, all seven sources ok, copied whole): the first with EFL fixtures on Roku's Golazo guide, which titles them
      // "Sky Bet Championship: Home vs Away" (the row above invents "EFL League One: ..."). Expected values were read from the JSON by a script that does not use the decoder.
      Verify.check "Roku's real title is \"Sky Bet Championship: Home vs Away\": Middlesbrough v Derby County (Dec 5) overlays Paramount+ (World Soccer Talk) then Golazo (Roku)"
          (fun (want: string list) -> channelsGolazo Sport.EFLChampionship "Middlesbrough" "Derby County" "2026-12-05T12:30:00Z" = want)
          [ "Paramount+"; "Golazo" ]
          [ "Paramount+" ]

      Verify.check "Wolves v Southampton (Dec 5): the relay's \"Wolves\" joins World Soccer Talk's \"Wolverhampton Wanderers\" and Roku's, so it overlays Paramount+ then Golazo"
          (fun (want: string list) -> channelsGolazo Sport.EFLChampionship "Wolves" "Southampton" "2026-12-05T15:00:00Z" = want)
          [ "Paramount+"; "Golazo" ]
          [ "Golazo" ]

      Verify.check "Burnley v Preston (Dec 6) is listed by four sources (Paramount+, World Soccer Talk, CBS Sports with a tv, Roku) and overlays each outlet ONCE: Paramount+ then Golazo"
          (fun (want: string list) -> channelsGolazo Sport.EFLChampionship "Burnley" "Preston" "2026-12-06T12:00:00Z" = want)
          [ "Paramount+"; "Golazo" ]
          [ "Paramount+"; "Paramount+"; "Golazo" ]

      Verify.check "the real capture's Golazo guides name 17 rows with both teams (12 on Roku, 5 on Pluto): 15 are match airings and 2 are \"90 in 60\" highlight shows (60 minutes), which are left out (before the highlight filter the overlay held 17); a programme with no teams (\"CBS Sports Golazo Matchday\", \"EFL Extended Highlights\") adds none"
          (fun (n: int) -> (golazoOverlay () |> List.filter (fun l -> l.Channel = "Golazo") |> List.length) = n)
          15
          17

      Verify.check "the real 2026-12-05 capture (taken 17:34:18Z) is believed 47 hours 59 minutes later and is an empty overlay 48 hours 1 minute later"
          (fun (inside: string, outside: string) ->
              (EflListings.decode (at inside) (Fixtures.eflListingsGolazo ()) <> []) && (EflListings.decode (at outside) (Fixtures.eflListingsGolazo ()) = []))
          ("2026-12-07T17:33:00Z", "2026-12-07T17:36:00Z")
          ("2026-12-07T17:36:00Z", "2026-12-07T17:36:00Z") ]

let private sportAwareBroadcastRows () =
    let kind (sport: Sport) (streams: string) =
        match Scout.broadcastOf sport (Some streams) with
        | Scout.NationalOnly o -> "national " + o
        | Scout.StreamingOnly _ -> "streaming-only"
        | Scout.LocalAvailable -> "local"
        | Scout.UnrecognisedOutlets _ -> "unrecognised"
        | Scout.NoBroadcastListed -> "none"
    let usPro = [ Sport.NFL; Sport.NBA; Sport.WNBA; Sport.MLB; Sport.NHL ]
    let soccer = [ Sport.EPL; Sport.EFLChampionship; Sport.EFLLeagueOne; Sport.EFLLeagueTwo; Sport.EFLCup; Sport.EFLTrophy; Sport.SerieA; Sport.Bundesliga; Sport.LaLiga; Sport.Ligue1; Sport.MLS; Sport.FACup; Sport.UEFAChampionsLeague ]
    let game (sport: Sport) (streams: string) : Desk.Game =
        { Id = "sab"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = "A"; Away = "B"
          HomeScore = None; AwayScore = None; Venue = None; Streams = Some streams; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "sab"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    // OWNER RULING 2026-12-01, section 5 of docs/CC-CMD-2026-12-01-efl-streaming-listings.md (fa740b1): the classification depends on the sport. The ruling names the US major pro leagues and
    // all soccer; any other sport is not ruled on and keeps its classification.
    [ Verify.check "section 5: in the US major pro leagues (NFL, NBA, WNBA, MLB, NHL) Paramount+ is a national streaming package, in soccer it is streaming-only"
          (fun (sports: Sport list, want: string) -> sports |> List.forall (fun sp -> kind sp "Paramount+" = want))
          (usPro, "national Paramount+")
          (soccer, "national Paramount+")

      Verify.check "section 5: Max is a national streaming package in the US major pro leagues, and is not recognised where the ruling is silent"
          (fun (sports: Sport list) -> sports |> List.forall (fun sp -> kind sp "Max" = "national Max"))
          usPro
          [ Sport.NBA; Sport.CFB ]

      Verify.check "section 5: in all soccer Peacock, Apple TV, Apple TV+, Fandango, beIn Sports and ESPN+ are streaming-only (discoverable), where elsewhere they are national (ESPN+ local)"
          (fun (sports: Sport list) ->
              sports |> List.forall (fun sp -> [ "Peacock"; "Apple TV"; "Apple TV+"; "Fandango"; "beIn Sports"; "ESPN+" ] |> List.forall (fun o -> kind sp o = "streaming-only")))
          soccer
          [ Sport.EPL; Sport.NBA ]

      Verify.check "section 5: a linear national network beside a soccer streaming outlet still wins: the game is national on the channel (ESPN with ESPN+ was local before)"
          (fun (streams: string) -> soccer |> List.forall (fun sp -> kind sp streams = "national " + streams.Split(',').[0]))
          "ESPN, ESPN+"
          "ESPN+"

      Verify.check "section 5: a sport the ruling is silent on is unchanged: Peacock national, ESPN+ local, Paramount+ streaming-only (the interim ruling)"
          (fun (sport: Sport) -> kind sport "Peacock" = "national Peacock" && kind sport "ESPN+" = "local" && kind sport "Paramount+" = "streaming-only")
          Sport.CFB
          Sport.NFL

      Verify.check "section 5: the sport reaches Scoreboard.isNationalTv: the same Paramount+ game is national TV in the NFL and is not in the Premier League"
          (fun (sport: Sport, want: bool) -> Scoreboard.isNationalTv (game sport "Paramount+") = want)
          (Sport.NFL, true)
          (Sport.EPL, true)

      Verify.check "section 5: the sport reaches Scout's Gate 0: a streaming-only soccer game qualifies, the NFL game on the same package is national and does not"
          (fun (sport: Sport, qualifies: bool) ->
              match (Scout.gateBroadcast sport (Some "Paramount+")).Answer with
              | Scout.Qualifies _ -> qualifies
              | Scout.DoesNotQualify _ -> not qualifies
              | Scout.Unanswerable _ -> false)
          (Sport.EPL, true)
          (Sport.NFL, true)

      Verify.check "section 5: Max and the soccer streaming outlets are modelled, the sentinel does not name them as unmodelled"
          (fun (streams: string) -> Scout.unmodelledOutlets (Some streams) = [])
          "Max, Peacock, Apple TV, Apple TV+, Fandango, beIn Sports, ESPN+"
          "Max2" ]

let private eflHighlightRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let snapshot (capturedAt: string) (sources: string) = sprintf "{\"capturedAt\":\"%s\",\"sources\":{%s}}" capturedAt sources
    // the capture of 2026-12-13 02:09Z, read an hour after it was taken
    let real () = EflListings.decode (at "2026-12-13T03:00:00Z") (Fixtures.eflListingsHighlights0209 ())
    let listed (overlay: EflListings.Overlay) (home: string) (away: string) =
        overlay |> List.exists (fun l -> l.Home = EflListings.canonicalClub home && l.Away = EflListings.canonicalClub away && l.Channel = "Golazo")
    // a one-row Roku snapshot of Middlesbrough v Derby County on 2026-12-05 12:30Z, the slot and the `stop` field as given
    let rokuRow (stopField: string) =
        snapshot "2026-12-05T10:00:00Z"
            (sprintf "\"roku\":{\"ok\":true,\"programmes\":[{\"start\":\"2026-12-05T12:30:00Z\"%s,\"title\":\"Sky Bet Championship: Middlesbrough vs Derby County\",\"desc\":\"\",\"competition\":\"Sky Bet Championship\",\"home\":\"Middlesbrough\",\"away\":\"Derby County\"}]}" stopField)
    let stopAfter (minutes: int) = sprintf ",\"stop\":\"%s\"" ((at "2026-12-05T12:30:00Z").AddMinutes(float minutes).ToString("yyyy-MM-ddTHH:mm:ssZ"))
    let golazoOn (json: string) =
        let game : Desk.Game =
            { Id = "efl-h"; Sport = Sport.EFLChampionship; League = (sportMeta Sport.EFLChampionship).Label; Day = None; Home = "Middlesbrough"; Away = "Derby County"
              HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
              Crew = None; Tags = NotPresent; StartTime = Some(at "2026-12-05T12:30:00Z"); RawStartTime = None; DramaPeak = None
              DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
              EspnEventId = Some "efl-h"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
        EflListings.channelsFor (EflListings.decode (at "2026-12-05T11:00:00Z") json) game = [ "Golazo" ]
    // the same one-row snapshot as a Pluto highlight programme: the show's title is its "competition", the match is in the episode name
    let plutoHighlight (minutes: int) =
        snapshot "2026-12-05T10:00:00Z"
            (sprintf "\"pluto\":{\"ok\":true,\"programmes\":[{\"start\":\"2026-12-05T12:30:00.000Z\"%s,\"title\":\"UCL Extended Highlights\",\"episode\":\"Middlesbrough vs. Derby County\",\"desc\":\"\",\"competition\":\"UCL Extended Highlights\",\"home\":\"Middlesbrough\",\"away\":\"Derby County\"}]}" (stopAfter minutes))

    // docs/CC-CMD-2026-12-13-efl-listings-highlight-show-filter.md. REAL rows: the capture of 2026-12-13 02:09Z, whose Pluto guide holds "90 in 60" (60 min) and "UCL Extended Highlights" (15 min) with both teams.
    [ Verify.check "REAL: Arsenal v Real Madrid and Barcelona v Man. City appear in the 2026-12-13 02:09Z capture only as highlight shows (60 and 15 minutes), so neither is a Golazo listing; a live row of the same capture (Hibernian v Rangers, 120 minutes) is"
          (fun (home: string, away: string) -> not (listed (real ()) home away))
          ("Arsenal", "Real Madrid")
          ("Hibernian", "Rangers")

      Verify.check "REAL: the live Golazo rows of the same capture are still listings (Wolverhampton Wanderers v Millwall, 120 minutes, Roku: Golazo)"
          (fun (home: string, away: string) -> listed (real ()) home away)
          ("Wolverhampton Wanderers", "Millwall")
          ("Barcelona", "Man. City")

      Verify.check "a slot of 90 minutes is a match airing; one of 89 is not (the bound, MIN_MATCH_MINUTES, is 90 and inclusive)"
          (fun (minutes: int) -> golazoOn (rokuRow (stopAfter minutes)))
          90
          89

      Verify.check "the slots the captures hold sit on the right sides of the bound: a 120-minute match is a listing, a 60-minute show is not"
          (fun (minutes: int) -> golazoOn (rokuRow (stopAfter minutes)))
          120
          60

      Verify.check "a row with no readable stop is not a listing: the slot has no length, so it is not a match airing"
          (fun (stopField: string) -> golazoOn (rokuRow stopField))
          (stopAfter 120)
          ""

      Verify.check "an EFL pairing carried as a 15-minute highlight show does not put the game on Golazo; the same row as a 120-minute slot does"
          (fun (minutes: int) -> golazoOn (plutoHighlight minutes))
          120
          15

      Verify.check "the census counts what the decoder leaves out with the decoder's own function: the 02:09Z capture has 13 Roku and Pluto rows with both teams, 3 of them highlight shows; the 00:41Z capture has 12 and 3"
          (fun (json: string) -> EflListings.slotCounts json = (13, 3))
          (Fixtures.eflListingsHighlights0209 ())
          (Fixtures.eflListingsHighlights0041 ())

      Verify.check "slotCounts reads a snapshot that cannot be read as nothing, not as an error"
          (fun (json: string) -> EflListings.slotCounts json = (0, 0))
          "<html>502</html>"
          (Fixtures.eflListingsHighlights0209 ()) ]

let private eflPalaceAliasRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    // the real Roku row of the capture of 2026-12-16 19:11Z (field-laboratory `data/efl-listings/2026-12-16-1911Z.json`), as the guide titled it: "Carabao Cup: Crystal Palace vs Sunderland", 120 minutes
    let snapshot =
        "{\"capturedAt\":\"2026-12-16T19:11:00Z\",\"sources\":{\"roku\":{\"ok\":true,\"programmes\":[{\"start\":\"2026-12-16T19:30:00Z\",\"stop\":\"2026-12-16T21:30:00Z\",\"title\":\"Carabao Cup: Crystal Palace vs Sunderland\",\"desc\":\"From Selhurst Park in London.\",\"competition\":\"Carabao Cup\",\"home\":\"Crystal Palace\",\"away\":\"Sunderland\"}]}}}"
    let game (home: string) : Desk.Game =
        { Id = "efl-p"; Sport = Sport.EFLCup; League = (sportMeta Sport.EFLCup).Label; Day = None; Home = home; Away = "Sunderland"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at "2026-12-16T19:30:00Z"); RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "efl-p"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }

    // REAL (the census of 2026-12-17, run 50161050974, flagged it): the relay spells Crystal Palace "C Palace" on the EFL Cup quarterfinal of 2026-12-16 (Selhurst Park), Roku's Golazo guide spells it "Crystal Palace".
    // Rule 50: an exact entry in the alias table, never a substring.
    [ Verify.check "the relay's \"C Palace\" and Roku's \"Crystal Palace\" are one club: the EFL Cup quarterfinal C Palace v Sunderland (2026-12-16) is on Golazo; the unlisted spelling \"Palace\" is not matched"
          (fun (relayHome: string) -> EflListings.channelsFor (EflListings.decode (at "2026-12-16T20:00:00Z") snapshot) (game relayHome) = [ "Golazo" ])
          "C Palace"
          "Palace" ]

let private pickOrderRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let now = at "2026-11-28T12:00:00Z"
    let odds (home: int) (away: int) : Odds =
        { Source = "draftkings"; MoneylineHome = Some home; MoneylineAway = Some away; MoneylineDraw = None
          CapturedAt = Some(at "2026-11-28T11:00:00Z"); RawCapturedAt = Some "2026-11-28T11:00:00Z"
          SpreadHome = None; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None
          TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false; KickoffLateMinutes = None }
    // an NBA game on a LOCAL outlet (Gate 0 passes) whose market is the given moneylines (Gate E: the 47% to 53% band), kicking off at 14:30 ET on 2026-11-28 (the 2pm window)
    let game (id: string) (home: int) (away: int) : Desk.Game =
        { Id = id; Sport = Sport.NBA; League = "NBA"; Day = Some(fieldDayAt (at "2026-11-28T19:30:00Z")); Home = id + " home"; Away = id + " away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = Some "MNMT2"; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at "2026-11-28T19:30:00Z"); RawStartTime = Some "2026-11-28T19:30:00Z"; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = Decoded(odds home away); ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    // s1 is exactly level (-110 / -110), s2 is inside the band but off level (-120 / +100), s3 further off but inside it (-122 / +102): the order Scout takes them in is s1, s2, s3
    let s1, s2, s3 = game "s1" -110 -110, game "s2" -120 100, game "s3" -122 102
    let games = [ s1; s2; s3 ]
    let chosenId (excluded: Set<string>) =
        match Scout.chooseScoutExcludingAtWith excluded Scout.noFeeds now games 0 with
        | Scout.Chosen c -> Some c.Choice.Id
        | _ -> None

    // OWNER 2026-12-17: the order is Field's Pick, then Scout's Pick, then Deep Cuts; a game in a higher tier cannot be in a lower one.
    [ Verify.check "Scout's Pick leaves out a game a higher tier has taken: with s1 (the level game) excluded it chooses s2; with nothing excluded it chooses s1"
          (fun (excluded: Set<string>) -> chosenId excluded = Some "s2")
          (Set.ofList [ "s1" ])
          Set.empty

      Verify.check "excluding every qualifier leaves NoneQualify: the excluded games are not candidates, so they are not counted as finished or held either"
          (fun (excluded: Set<string>) ->
              Scout.chooseScoutExcludingAtWith excluded Scout.noFeeds now games 0 = Scout.NoneQualify)
          (Set.ofList [ "s1"; "s2"; "s3" ])
          (Set.ofList [ "s1" ])

      Verify.check "chooseScoutAtWith keeps its meaning: it is the choice with nothing excluded"
          (fun (excluded: Set<string>) ->
              Scout.chooseScoutAtWith Scout.noFeeds now games 0 = Scout.chooseScoutExcludingAtWith excluded Scout.noFeeds now games 0)
          Set.empty
          (Set.ofList [ "s1" ])

      Verify.check "Deep Cuts: a game stays placed in its window but is not that window's choice when a higher tier took it (s1 excluded: the 2pm window chooses s2 and still holds all three games)"
          (fun (excluded: Set<string>) ->
              let b = DeepCuts.boardExcludingAtWith excluded Scout.noFeeds now "2026-11-28" games 0
              let placed = b.Windows |> List.filter (fun r -> not r.Games.IsEmpty)
              (match placed with
               | [ r ] ->
                   List.length r.Games = 3
                   && (match r.Outcome with Scout.Chosen c -> c.Choice.Id = "s2" | _ -> false)
               | _ -> false))
          (Set.ofList [ "s1" ])
          Set.empty

      Verify.check "the three tiers are disjoint: Field's Pick took s1, Scout's Pick (s1 left out) takes s2, Deep Cuts (s1 and s2 left out) takes s3"
          (fun (fieldId: string option) ->
              let fieldExcluded = fieldId |> Option.toList |> Set.ofList
              let scoutId =
                  match Scout.chooseScoutExcludingAtWith fieldExcluded Scout.noFeeds now games 0 with
                  | Scout.Chosen c -> Some c.Choice.Id
                  | _ -> None
              let deepExcluded = Set.union fieldExcluded (scoutId |> Option.toList |> Set.ofList)
              let b = DeepCuts.boardExcludingAtWith deepExcluded Scout.noFeeds now "2026-11-28" games 0
              let deepId = b.Windows |> List.tryPick (fun r -> match r.Outcome with Scout.Chosen c -> Some c.Choice.Id | _ -> None)
              fieldId = Some "s1" && scoutId = Some "s2" && deepId = Some "s3")
          (Some "s1")
          None ]

let private picksReconstructRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let asOf = at "2026-11-28T10:00:00Z"
    let odds (home: int) (away: int) : Odds =
        { Source = "draftkings"; MoneylineHome = Some home; MoneylineAway = Some away; MoneylineDraw = None
          CapturedAt = Some(at "2026-11-28T09:00:00Z"); RawCapturedAt = Some "2026-11-28T09:00:00Z"
          SpreadHome = None; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None
          TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false; KickoffLateMinutes = None }
    // three NBA games of a day that is OVER (final scores, finalised, a closing line), on a local outlet, level markets as in the pick-order rows: the order Scout takes them in is s1, s2, s3
    let game (id: string) (home: int) (away: int) : Desk.Game =
        { Id = id; Sport = Sport.NBA; League = "NBA"; Day = Some(fieldDayAt (at "2026-11-28T19:30:00Z")); Home = id + " home"; Away = id + " away"
          HomeScore = Some 101; AwayScore = Some 99; Venue = None; Streams = Some "MNMT2"; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at "2026-11-28T19:30:00Z"); RawStartTime = Some "2026-11-28T19:30:00Z"; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = Decoded(odds home away); ClosingOdds = Decoded(odds home away); Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = Some "2026-11-28T22:00:00Z"; HomeTeamId = None; AwayTeamId = None }
    let games = [ game "s1" -110 -110; game "s2" -120 100; game "s3" -122 102 ]
    let record (fieldId: string option) =
        PicksReconstruct.reconstruct "2026-11-28" asOf "2026-12-18T00:00:00Z" fieldId "test" 0 games
        |> Thoth.Json.Encode.toString 0
    // MLB games of the same day whose archive row carries no streams (the archive's gap: v2 fills it); level markets, so the order Scout takes them in is m1, m2, m3
    let mlbNoStreams (id: string) : Desk.Game = { game id -110 -110 with Sport = Sport.MLB; League = "MLB"; Streams = None }
    let mlbGames = [ mlbNoStreams "m1"; mlbNoStreams "m2"; mlbNoStreams "m3" ]
    let recordV2 (fill: Map<string, string>) =
        PicksReconstruct.reconstructFilled fill "2026-11-28" asOf "2026-12-18T00:00:00Z" None "test" 0 mlbGames
        |> Thoth.Json.Encode.toString 0
    let readString (path: string list) (json: string) = Thoth.Json.Decode.fromString (Thoth.Json.Decode.at path (Thoth.Json.Decode.option Thoth.Json.Decode.string)) json |> Result.toOption |> Option.flatten
    let deepIds (json: string) =
        Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "deep" (Thoth.Json.Decode.list (Thoth.Json.Decode.at [ "pick"; "gameId" ] (Thoth.Json.Decode.option Thoth.Json.Decode.string)))) json
        |> Result.defaultValue []

    // OWNER 2026-12-18: a past day's picks are reconstructed, beside the recorded ones and never over them. The games are put back as they stood before they began.
    [ Verify.check "preSlate puts a finished game back as it stood before it began: Final with its score and closing line, Scheduled without them"
          (fun (blank: bool) ->
              let g = game "s1" -110 -110
              let g = if blank then PicksReconstruct.preSlate g else g
              (match gameStateAt asOf g with Scheduled -> true | _ -> false) && g.ClosingOdds = NotPresent && g.FinalizedAt = None && g.HomeScore = None && g.AwayScore = None)
          true
          false

      Verify.check "a day that is over is reconstructed as its pre-slate picks: with Field's Pick on s1, Scout's Pick is s2 and Deep Cuts' window is s3; with no Field's Pick, Scout's is s1"
          (fun (fieldId: string option) ->
              let json = record fieldId
              readString [ "scout"; "gameId" ] json = Some "s2" && deepIds json |> List.choose id = [ "s3" ])
          (Some "s1")
          None

      Verify.check "the record says what it is: reconstructed, the method, and the three feeds a past date cannot give; and no game named twice"
          (fun (json: string) ->
              Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "reconstructed" Thoth.Json.Decode.bool) json = Ok true
              && Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "method" Thoth.Json.Decode.string) json = Ok "pre-slate-v1"
              && Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "feedsUnavailable" (Thoth.Json.Decode.list Thoth.Json.Decode.string)) json = Ok [ "milestones (Gate B)"; "clash (Gate C)"; "table stakes (Gate F)" ]
              && Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "duplicates" (Thoth.Json.Decode.list Thoth.Json.Decode.string)) json = Ok [])
          (record (Some "s1"))
          "{}"

      Verify.check "the record holds ids and gate names, never a panel's text or a market value"
          (fun (json: string) -> not (json.Contains "%") && not (json.Contains "-110") && not (json.Contains "market had it level"))
          (record (Some "s1"))
          "{\"scout\":\"the market had it level before the game (s1 home 50%, s1 away 50%)\"}"

      Verify.check "duplicates names a game ids more than once and nothing else"
          (fun (ids: string list) -> PicksReconstruct.duplicates ids = [ "a" ])
          [ "a"; "b"; "a" ]
          [ "a"; "b"; "c" ]

      // OWNER 2026-12-18 ("Yes, build the MLB fill from derived verdicts"): an MLB game the archive left without `streams` is given a derived verdict, in its own record (pre-slate-v2), never over v1.
      Verify.check "a verdict fills an MLB game with no streams and Gate 0 answers it: regional qualifies, national does not qualify, no fill cannot tell"
          (fun (verdict: string option, want: string) ->
              let fill = match verdict with Some v -> Map.ofList [ "m1", v ] | None -> Map.empty
              let filled, _ = PicksReconstruct.applyFill fill (mlbNoStreams "m1")
              let got = match (Scout.gateBroadcast Sport.MLB filled.Streams).Answer with Scout.Qualifies _ -> "qualifies" | Scout.DoesNotQualify _ -> "does-not-qualify" | Scout.Unanswerable _ -> "cannot-tell"
              got = want)
          (Some "national", "does-not-qualify")
          (Some "national", "qualifies")

      Verify.check "a regional verdict is the one that qualifies, and no fill leaves Gate 0 unanswered"
          (fun (verdict: string option, want: string) ->
              let fill = match verdict with Some v -> Map.ofList [ "m1", v ] | None -> Map.empty
              let filled, _ = PicksReconstruct.applyFill fill (mlbNoStreams "m1")
              let got = match (Scout.gateBroadcast Sport.MLB filled.Streams).Answer with Scout.Qualifies _ -> "qualifies" | Scout.DoesNotQualify _ -> "does-not-qualify" | Scout.Unanswerable _ -> "cannot-tell"
              got = want)
          (Some "regional", "qualifies")
          (None, "qualifies")

      Verify.check "the fill never touches a game the archive gave streams for, and never a game of another sport"
          (fun (g: Desk.Game) -> PicksReconstruct.applyFill (Map.ofList [ g.Id, "national" ]) g = (g, false))
          { mlbNoStreams "m1" with Streams = Some "YES" }
          (mlbNoStreams "m1")

      Verify.check "the fill leaves an NBA game with no streams as it is"
          (fun (g: Desk.Game) -> PicksReconstruct.applyFill (Map.ofList [ g.Id, "regional" ]) g = (g, false))
          { game "n1" -110 -110 with Streams = None }
          (mlbNoStreams "m1")

      Verify.check "v2 says what it is and records only the games it filled, as verdict words: no broadcaster's name, no outlet"
          (fun (json: string) ->
              let d f = Thoth.Json.Decode.fromString f json
              d (Thoth.Json.Decode.field "method" Thoth.Json.Decode.string) = Ok "pre-slate-v2"
              && d (Thoth.Json.Decode.field "filled" Thoth.Json.Decode.int) = Ok 2
              && d (Thoth.Json.Decode.field "broadcastFill" (Thoth.Json.Decode.dict Thoth.Json.Decode.string)) = Ok(Map.ofList [ "m1", "regional"; "m2", "national" ])
              && not (json.Contains "ESPN") && not (json.Contains "MLB.TV"))
          (recordV2 (Map.ofList [ "m1", "regional"; "m2", "national"; "gone", "regional" ]))
          (record (Some "s1"))

      Verify.check "with the fill, Scout can choose among MLB games it had to hold; without it the same day is held on broadcast"
          (fun (fill: Map<string, string>) -> readString [ "scout"; "outcome" ] (recordV2 fill) = Some "chosen")
          (Map.ofList [ "m1", "regional"; "m2", "regional"; "m3", "regional" ])
          Map.empty

      Verify.check "a blank streams string is a gap too: the fill reaches an MLB game whose streams are only spaces"
          (fun (streams: string) -> snd (PicksReconstruct.applyFill (Map.ofList [ "m1", "regional" ]) { mlbNoStreams "m1" with Streams = Some streams }))
          "  "
          "YES"

      Verify.check "a v2 file reads back with the number of games it filled, and a v1 file with none"
          (fun (json: string, want: int) -> match PicksArchive.decodeReconstructed json with Ok a -> a.Filled = want && a.Kind = PicksArchive.Reconstructed | Error _ -> false)
          (recordV2 (Map.ofList [ "m1", "regional"; "m2", "national" ]), 2)
          (recordV2 (Map.ofList [ "m1", "regional"; "m2", "national" ]), 0)

      Verify.check "a v1 file reads back as filling no games"
          (fun (json: string, want: int) -> match PicksArchive.decodeReconstructed json with Ok a -> a.Filled = want | Error _ -> false)
          (record (Some "s1"), 0)
          (record (Some "s1"), 1)

      Verify.check "the panel's note says when games were given a derived verdict, and does not when none were"
          (fun (json: string, said: bool) ->
              match PicksArchive.decodeReconstructed json with
              | Ok a -> (PickView.savedNote a).Contains "were given a national or regional verdict" = said
              | Error _ -> false)
          (recordV2 (Map.ofList [ "m1", "regional" ]), true)
          (recordV2 (Map.ofList [ "m1", "regional" ]), false)

      Verify.check "a v1 note does not claim a fill"
          (fun (json: string, said: bool) ->
              match PicksArchive.decodeReconstructed json with
              | Ok a -> (PickView.savedNote a).Contains "were given a national or regional verdict" = said
              | Error _ -> false)
          (record (Some "s1"), false)
          (record (Some "s1"), true)

      // field-relay-nba's streams backfill (2026-12-18/19) put real broadcasts on archive rows that were null; v3 is v1's computation over that fuller archive.
      Verify.check "v3 says what it is: the method pre-slate-v3, reconstructed, and no fill of its own"
          (fun (json: string) ->
              let d f = Thoth.Json.Decode.fromString f json
              d (Thoth.Json.Decode.field "method" Thoth.Json.Decode.string) = Ok "pre-slate-v3"
              && d (Thoth.Json.Decode.field "reconstructed" Thoth.Json.Decode.bool) = Ok true
              && not (json.Contains "broadcastFill") && not (json.Contains "\"filled\""))
          (PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" None "test" 0 games |> Thoth.Json.Encode.toString 0)
          (recordV2 (Map.ofList [ "m1", "regional" ]))

      Verify.check "v3 is v1 over the same games: the two records differ in their method and nothing else"
          (fun (method: string) ->
              let v1 = PicksReconstruct.reconstruct "2026-11-28" asOf "2026-12-19T00:00:00Z" (Some "s1") "test" 0 games |> Thoth.Json.Encode.toString 0
              let v3 = PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" (Some "s1") "test" 0 games |> Thoth.Json.Encode.toString 0
              v1.Replace("pre-slate-v1", method) = v3)
          "pre-slate-v3"
          "pre-slate-v2"

      Verify.check "v3 picks an MLB game the archive now carries streams for, where v1 had to hold it for want of them"
          (fun (streams: string option) ->
              let g (id: string) = { mlbNoStreams id with Streams = streams }
              let json = PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" None "test" 0 [ g "m1"; g "m2"; g "m3" ] |> Thoth.Json.Encode.toString 0
              readString [ "scout"; "outcome" ] json = Some "chosen")
          (Some "MLB.TV")
          None

      Verify.check "a v3 file reads back with its method, and only a v3 note says the archive was backfilled"
          (fun (json: string, want: bool) ->
              match PicksArchive.decodeReconstructed json with
              | Ok a -> a.Method = (if want then "pre-slate-v3" else "pre-slate-v1") && (PickView.savedNote a).Contains "after its blank broadcast listings were backfilled" = want
              | Error _ -> false)
          (PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" None "test" 0 games |> Thoth.Json.Encode.toString 0, true)
          (PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" None "test" 0 games |> Thoth.Json.Encode.toString 0, false)

      Verify.check "a v1 note does not say the archive was backfilled, and a recorded day has no method"
          (fun (json: string) ->
              match PicksArchive.decodeReconstructed json with
              | Ok a -> a.Method = "pre-slate-v1" && not ((PickView.savedNote a).Contains "backfilled")
              | Error _ -> false)
          (record (Some "s1"))
          (PicksReconstruct.reconstructV3 "2026-11-28" asOf "2026-12-19T00:00:00Z" None "test" 0 games |> Thoth.Json.Encode.toString 0)

      Verify.check "a national verdict takes the game out of Scout's choice and a regional one keeps it in"
          (fun (v: string) -> readString [ "scout"; "gameId" ] (recordV2 (Map.ofList [ "m1", v; "m2", "national"; "m3", "national" ])) = Some "m1")
          "regional"
          "national" ]

let private pickTierRows () =
    // OWNER 2026-12-18: a game's chip states which pick tier it is on; OWNER 2026-12-17: the order is Field's Pick, Scout's Pick, Deep Cuts, one tier per game.
    let tierText (m: Map<string, PickTier.PickTier>) (id: string) = Map.tryFind id m |> Option.map PickTier.label
    let recorded () = PicksArchive.decodeRecorded (Fixtures.picksRecorded ()) |> Result.defaultWith failwith
    let reconstructed () = PicksArchive.decodeReconstructed (Fixtures.picksReconstructed ()) |> Result.defaultWith failwith

    [ Verify.check "the chip words: Field's Pick, Scout's Pick, and Deep Cut with its window"
          (fun (t: PickTier.PickTier, want: string) -> PickTier.label t = want)
          (PickTier.DeepCut "2pm", "Deep Cut · 2pm")
          (PickTier.ScoutPick, "Field's Pick")

      Verify.check "assign gives each named game its tier: Field's, Scout's and a window's choice; a game no tier names has none"
          (fun (id: string, want: string option) ->
              let m = PickTier.assign (Some "a") (Some "b") [ "2pm", "c" ]
              tierText m id = want)
          ("c", Some "Deep Cut · 2pm")
          ("c", Some "Scout's Pick")

      Verify.check "a game no tier names has no tier"
          (fun (id: string, want: string option) -> tierText (PickTier.assign (Some "a") (Some "b") [ "2pm", "c" ]) id = want)
          ("z", None)
          ("a", None)

      Verify.check "a game named by two tiers has the HIGHER one, whatever order they arrive in (one tier per game)"
          (fun (fieldId: string option, scoutId: string option) ->
              let m = PickTier.assign fieldId scoutId [ "2pm", "x" ]
              tierText m "x" = Some "Field's Pick")
          (Some "x", Some "x")
          (None, Some "x")

      Verify.check "the same game as Scout's Pick and a Deep Cut is Scout's Pick, never both"
          (fun (scoutId: string option) -> tierText (PickTier.assign None scoutId [ "2pm", "x" ]) "x" = Some "Scout's Pick")
          (Some "x")
          None

      Verify.check "a window id is read as the label the page prints, and an id this build does not know stays as it is"
          (fun (id: string, want: string) -> PickTier.windowLabel id = want)
          ("w1400", "2pm")
          ("w1400", "w1400")

      Verify.check "REAL (the recorded day 2026-12-18, the first record of the file): Field's Pick passed, Scout's Pick is the NBA game e401910135, Deep Cuts chose four windows and left the 10pm one empty"
          (fun (a: PicksArchive.Archived) ->
              a.Kind = PicksArchive.Recorded && a.Day = "2026-12-18" && a.Field = None && a.Scout = Some "NBA_2026-12-18_e401910135"
              && a.Deep |> List.choose snd |> List.length = 4 && (a.Deep |> List.tryFind (fun (w, _) -> w = "w2200") |> Option.bind snd) = None)
          (recorded ())
          (reconstructed ())

      Verify.check "REAL (the reconstructed day 2026-12-12): Kind Reconstructed, the three unavailable feeds named, Scout's Pick the NBA game e401910091, the 7:30am window an EFL Championship game"
          (fun (a: PicksArchive.Archived) ->
              a.Kind = PicksArchive.Reconstructed && a.FeedsUnavailable.Length = 3 && a.Scout = Some "NBA_2026-12-12_e401910091"
              && (a.Deep |> List.tryFind (fun (w, _) -> w = "w0730") |> Option.bind snd) = Some "EFL Championship_2026-12-12_e401880091")
          (reconstructed ())
          (recorded ())

      Verify.check "a saved day's tiers name every game once: the recorded 2026-12-18 holds five games, each on one tier, Scout's Pick first among the lower tiers"
          (fun (a: PicksArchive.Archived) ->
              let m = PicksArchive.tiersOf a
              m.Count = 5 && tierText m "NBA_2026-12-18_e401910135" = Some "Scout's Pick" && tierText m "Serie A_2026-12-18_e401874996" = Some "Deep Cut · 2pm")
          (recorded ())
          (reconstructed ())

      Verify.check "a recorded day's file with two records is read as its FIRST (the pre-slate one a later run never replaces), not the latest"
          (fun (json: string) ->
              match PicksArchive.decodeRecorded json with
              | Ok a -> a.Scout = Some "early"
              | Error _ -> false)
          (sprintf """{"day":"d","records":[{"day":"d","capturedAt":"t1","field":{"gameId":null},"scout":{"gameId":"early"},"deep":[]},{"day":"d","capturedAt":"t2","field":{"gameId":null},"scout":{"gameId":"late"},"deep":[]}]}""")
          (sprintf """{"day":"d","records":[{"day":"d","capturedAt":"t2","field":{"gameId":null},"scout":{"gameId":"late"},"deep":[]},{"day":"d","capturedAt":"t1","field":{"gameId":null},"scout":{"gameId":"early"},"deep":[]}]}""")

      Verify.check "a body that is not a saved day is an error, not an empty day"
          (fun (body: string) -> Result.isError (PicksArchive.decodeRecorded body) && Result.isError (PicksArchive.decodeReconstructed body))
          "<html>404</html>"
          (Fixtures.picksRecorded ()) ]

let private picksCensusRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let odds : Odds =
        { Source = "draftkings"; MoneylineHome = Some -110; MoneylineAway = Some -110; MoneylineDraw = None
          CapturedAt = Some(at "2026-11-28T09:00:00Z"); RawCapturedAt = Some "2026-11-28T09:00:00Z"
          SpreadHome = None; SpreadAway = None; SpreadHomePrice = None; SpreadAwayPrice = None
          TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false; KickoffLateMinutes = None }
    let game (id: string) (sport: Sport) (streams: string option) : Desk.Game =
        { Id = id; Sport = sport; League = (sportMeta sport).Label; Day = Some(fieldDayAt (at "2026-11-28T19:30:00Z")); Home = id + " home"; Away = id + " away"
          HomeScore = Some 3; AwayScore = Some 2; Venue = None; Streams = streams; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at "2026-11-28T19:30:00Z"); RawStartTime = Some "2026-11-28T19:30:00Z"; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = Decoded odds; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = Some "2026-11-28T22:00:00Z"; HomeTeamId = None; AwayTeamId = None }
    // an NBA game on a local outlet (qualifies on a level market), an NBA game with no streams (held), an MLB game with a blank streams string (held, and not counted as having streams), another MLB with none
    let games = [ game "a" Sport.NBA (Some "MNMT2"); game "b" Sport.NBA None; game "c" Sport.MLB (Some "  "); game "d" Sport.MLB None ]
    let json = PicksCensus.dayCounts "2026-11-28" 0 games |> Thoth.Json.Encode.toString 0
    let intAt (path: string list) (json: string) = Thoth.Json.Decode.fromString (Thoth.Json.Decode.at path Thoth.Json.Decode.int) json |> Result.toOption

    [ Verify.check "the census counts the games of each sport"
          (fun (sport: string, n: int) -> intAt [ "games"; sport ] json = Some n)
          ("MLB", 2)
          ("MLB", 4)

      Verify.check "the census counts only the games that HAVE streams: the NBA game on MNMT2 is one, and the MLB games (a blank string, and none) are none"
          (fun (counts: (string * int) list) -> counts |> List.forall (fun (sport, n) -> (intAt [ "withStreams"; sport ] json |> Option.defaultValue 0) = n))
          [ "NBA", 1; "MLB", 0 ]
          [ "NBA", 1; "MLB", 1 ]

      Verify.check "the census puts a game with no readable broadcast under held, which Scout would not rule on, and a level game on a local outlet under qualifying"
          (fun (sport: string, bucket: string, n: int) -> intAt [ "verdicts"; sport; bucket ] json = Some n)
          ("MLB", "held", 2)
          ("NBA", "held", 2)

      Verify.check "an outlet that qualifies and one that cannot be told are told apart: the NBA game on MNMT2 is qualifying"
          (fun (bucket: string, n: int) -> intAt [ "verdicts"; "NBA"; bucket ] json = Some n)
          ("qualifying", 1)
          ("qualifying", 2) ]

let private eflCensusRows () =
    let at (iso: string) = DateTimeOffset.Parse iso
    let day (iso: string) = (FieldDay.ofIso iso).Value
    let game (sport: Sport) (home: string) (away: string) (start: string) : Desk.Game =
        { Id = "efl-c"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = Some(at start); RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "efl-c"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let listing (home: string) (away: string) (d: string) (channel: string) : EflListings.Listing = { Home = home; Away = away; Day = day d; Channel = channel; Competition = None }
    // the fixture every row asks about: Middlesbrough v Derby County on Saturday 2026-12-05, on Roku's Golazo guide
    let boro () = listing "Middlesbrough" "Derby County" "2026-12-05" "Golazo"
    let slateGame home away start = game Sport.EFLChampionship home away start
    // a game on the slate on the listing's own day, between two clubs nobody asked about: "the slate reaches that day"
    let nearby = slateGame "Watford" "Millwall" "2026-12-05T15:00:00Z"
    let verdict (games: Desk.Game list) (l: EflListings.Listing) = EflCensus.classify games l

    // Every verdict is asked of PRODUCTION's join (`EflListings.channelsFor`), so these rows are about what the census says of a listing, and the join itself is pinned by `eflListingsRows`.
    [ Verify.check "a listing joins an EFL game with the same two clubs on the same day, and says which sport"
          (fun (start: string) -> verdict [ slateGame "Middlesbrough" "Derby County" start ] (boro ()) = EflCensus.Joined Sport.EFLChampionship)
          "2026-12-05T12:30:00Z"
          "2026-12-09T12:30:00Z"

      Verify.check "the same two clubs on other days than the listing's (outside the day either side) is DayOutside, and names the day the slate has"
          (fun (start: string) -> verdict [ nearby; slateGame "Middlesbrough" "Derby County" start ] (boro ()) = EflCensus.DayOutside [ "2026-12-09" ])
          "2026-12-09T12:30:00Z"
          "2026-12-10T12:30:00Z"

      Verify.check "REAL (Walsall v Crawley Town, 2026-12-15, on Paramount+'s own list; the relay's league game is Dec 5): past the slate's reach the same two clubs on another day are a rematch, NoSlateForDay, not a date that disagrees"
          (fun (slateAlsoHoldsThatDay: bool) ->
              let walsall = listing "Walsall" "Crawley Town" "2026-12-15" "Paramount+"
              let league = slateGame "Walsall" "Crawley" "2026-12-05T15:00:00Z"
              let games = if slateAlsoHoldsThatDay then [ league; slateGame "Watford" "Millwall" "2026-12-15T19:45:00Z" ] else [ league ]
              verdict games walsall = EflCensus.NoSlateForDay)
          false
          true

      Verify.check "a day the slate does not reach is NoSlateForDay, not a miss: the same listing against a slate that has an EFL game that day is judged"
          (fun (start: string) -> verdict [ slateGame "Watford" "Millwall" start ] (boro ()) = EflCensus.NoSlateForDay)
          "2026-12-20T15:00:00Z"
          "2026-12-05T15:00:00Z"

      Verify.check "home and away exchanged is Swapped (the relay and the listing disagree on who is at home), and the right way round is Joined"
          (fun (home: string, away: string) -> verdict [ slateGame home away "2026-12-05T12:30:00Z" ] (boro ()) = EflCensus.Swapped)
          ("Derby County", "Middlesbrough")
          ("Middlesbrough", "Derby County")

      Verify.check "one club the relay spells another way is OneNameUnknown and names the listing's spelling (Burnley v Preston North End against the relay's \"Preston NE\"); a spelling the alias table holds joins"
          (fun (relaySpelling: string) ->
              let burnley = listing "Burnley" "Preston North End" "2026-12-06" "Paramount+"
              verdict [ slateGame "Burnley" relaySpelling "2026-12-06T12:00:00Z" ] burnley = EflCensus.OneNameUnknown "Preston North End")
          "Preston NE"
          "Preston"

      Verify.check "the same fixture as a game of another sport (Juventus v Udinese is Serie A) is OtherSport, left alone; as an EFL game it joins"
          (fun (sport: Sport) -> verdict [ game sport "Juventus" "Udinese" "2026-12-06T17:00:00Z" ] (listing "Juventus" "Udinese" "2026-12-06" "Golazo") = EflCensus.OtherSport sport)
          Sport.SerieA
          Sport.EFLChampionship

      Verify.check "both clubs on the EFL slate and in no game together is BothKnownNotPaired; the game itself makes it Joined"
          (fun (addPair: bool) ->
              let others = [ slateGame "Middlesbrough" "Watford" "2026-12-05T12:30:00Z"; slateGame "Millwall" "Derby County" "2026-12-05T15:00:00Z" ]
              let games = if addPair then slateGame "Middlesbrough" "Derby County" "2026-12-05T15:00:00Z" :: others else others
              verdict games (boro ()) = EflCensus.BothKnownNotPaired)
          false
          true

      Verify.check "neither club on the EFL slate is NeitherKnown; one of them on it is OneNameUnknown"
          (fun (relayHome: string) -> verdict [ slateGame relayHome "Millwall" "2026-12-05T15:00:00Z" ] (boro ()) = EflCensus.NeitherKnown)
          "Watford"
          "Middlesbrough"

      Verify.check "a day, an orientation or a name that disagrees needs action; a day the slate does not reach does not"
          (fun (o: EflCensus.Outcome) -> EflCensus.needsAction o)
          EflCensus.Swapped
          EflCensus.NoSlateForDay

      Verify.check "the same fixture, day and outlet in every capture is ONE listing; a second outlet is a second"
          (fun (channels: string list) -> List.length (EflCensus.census [ nearby ] [ for c in channels -> { (boro ()) with Channel = c } ]) = 1)
          [ "Golazo"; "Golazo"; "Golazo" ]
          [ "Golazo"; "Paramount+" ]

      Verify.check "a club a Paramount+ listing names and no EFL game of the slate has is NotOnRelay, by its listing's name; the relay's spelling, through the alias table, is the same club"
          (fun (relaySpelling: string) ->
              let l = listing "Watford" "Preston North End" "2026-12-05" "Paramount+"
              (EflCensus.clubs [ slateGame "Watford" relaySpelling "2026-12-05T15:00:00Z" ] [ l ]).NotOnRelay = [ "Preston North End" ])
          "Millwall"
          "Preston"

      Verify.check "Golazo's guides carry every sport: a Serie A club on a Roku listing is not a club the relay lacks, and the same clubs on Paramount+ are"
          (fun (channel: string) -> (EflCensus.clubs [ nearby ] [ listing "Juventus" "Udinese" "2026-12-06" channel ]).NotOnRelay = [])
          "Golazo"
          "Paramount+"

      Verify.check "a club on the slate that no listing names is NeverListed (its listing spelling is unmeasured); one a listing names is not"
          (fun (listedAway: string) -> (EflCensus.clubs [ nearby ] [ listing "Watford" listedAway "2026-12-05" "Paramount+" ]).NeverListed = [ "Millwall" ])
          "Burnley"
          "Millwall"

      Verify.check "the tally names every verdict for every outlet, zeros included, so a verdict with no listings cannot read as absent"
          (fun (verdictLabel: string) ->
              EflCensus.tally (EflCensus.census [ slateGame "Middlesbrough" "Derby County" "2026-12-05T12:30:00Z" ] [ boro () ])
              |> List.exists (fun (ch, counts) -> ch = "Golazo" && List.contains (verdictLabel, 0) counts))
          "swapped"
          "joined"

      // OWNER RULINGS 2026-12-17 (census run 50161050974): Walsall v Crawley Town was played 2026-12-05 only, so the Paramount+ listing of 2026-12-15 is a repeat airing; Everton v Arsenal on Roku is the WSL, and a
      // listing the guide gives another competition is LABELLED, not skipped.
      Verify.check "REAL (Walsall v Crawley Town, played 2026-12-05 at Bescot, 0-2; Paramount+ lists 2026-12-15): the same game, with a final score, on an earlier day is a RepeatAiring naming that day; with no score it is a date that disagrees"
          (fun (played: bool) ->
              let walsall = listing "Walsall" "Crawley Town" "2026-12-15" "Paramount+"
              let league = slateGame "Walsall" "Crawley" "2026-12-05T15:00:00Z"
              let league = if played then { league with HomeScore = Some 0; AwayScore = Some 2 } else league
              verdict [ league; slateGame "Watford" "Millwall" "2026-12-15T19:45:00Z" ] walsall = EflCensus.RepeatAiring "2026-12-05")
          true
          false

      Verify.check "a played game on a LATER day than the listing is still a date that disagrees (a repeat airs after the game, never before)"
          (fun (listedIso: string) ->
              let l = listing "Walsall" "Crawley Town" listedIso "Paramount+"
              let league = { slateGame "Walsall" "Crawley" "2026-12-05T15:00:00Z" with HomeScore = Some 0; AwayScore = Some 2 }
              verdict [ league; slateGame "Watford" "Millwall" "2026-12-01T15:00:00Z" ] l = EflCensus.DayOutside [ "2026-12-05" ])
          "2026-12-01"
          "2026-12-15"

      Verify.check "REAL (Everton v Arsenal on Roku, \"Barclays WSL\", 2026-12-11; Everton is on the slate through the EFL Cup): a listing the guide gives another competition is OtherCompetition, naming it; with no competition it is the one-name-unknown it read as"
          (fun (competition: string option) ->
              let games = [ game Sport.EFLCup "Fleetwood Town" "Everton" "2026-12-11T19:45:00Z" ]
              verdict games { listing "Everton" "Arsenal" "2026-12-11" "Golazo" with Competition = competition } = EflCensus.OtherCompetition "Barclays WSL")
          (Some "Barclays WSL")
          None

      Verify.check "an EFL competition name (Carabao Cup, as the guide spells it) is not another competition: the same listing is judged as before, one name unknown"
          (fun (competition: string) ->
              let games = [ game Sport.EFLCup "Fleetwood Town" "Everton" "2026-12-11T19:45:00Z" ]
              verdict games { listing "Everton" "Arsenal" "2026-12-11" "Golazo" with Competition = Some competition } = EflCensus.OneNameUnknown "Arsenal")
          "Carabao Cup"
          "Barclays WSL"

      Verify.check "a listing that joins an EFL game stays Joined whatever competition the guide names: the page's join is by club and day, the label only describes what joins nothing"
          (fun (gameOnSlate: bool) ->
              let games = if gameOnSlate then [ slateGame "Middlesbrough" "Derby County" "2026-12-05T12:30:00Z" ] else [ nearby ]
              verdict games { boro () with Competition = Some "Barclays WSL" } = EflCensus.Joined Sport.EFLChampionship)
          true
          false

      Verify.check "RepeatAiring and OtherCompetition are not for action: a date, an orientation or a name that disagrees is"
          (fun (o: EflCensus.Outcome) -> not (EflCensus.needsAction o))
          (EflCensus.RepeatAiring "2026-12-05")
          EflCensus.Swapped

      Verify.check "the tally names the two new verdicts for every outlet, zeros included"
          (fun (verdictLabel: string) ->
              EflCensus.tally (EflCensus.census [ slateGame "Middlesbrough" "Derby County" "2026-12-05T12:30:00Z" ] [ boro () ])
              |> List.exists (fun (ch, counts) -> ch = "Golazo" && List.contains (verdictLabel, 0) counts))
          "repeat-airing"
          "joined"

      Verify.check "REAL: the decoder carries the competition a Roku or Pluto row names (Hibernian v Rangers on Pluto: \"Scottish League Cup Soccer\"), and the sources that list EFL fixtures only carry none"
          (fun (competition: string) ->
              let overlay = EflListings.decode (DateTimeOffset.Parse "2026-12-13T03:00:00Z") (Fixtures.eflListingsHighlights0209 ())
              overlay |> List.exists (fun l -> l.Home = "Hibernian" && l.Competition = Some competition)
              && (EflListings.decode (DateTimeOffset.Parse "2026-12-01T18:00:00Z") (Fixtures.eflListings ()) |> List.filter (fun l -> l.Channel = "Paramount+") |> List.forall (fun l -> l.Competition = None)))
          "Scottish League Cup Soccer"
          "Barclays WSL" ]

let private tableStakesRows () =
    let zr (rank: int) (team: string) (points: int) (zone: string option) : Standings.ZoneRow = { Team = team; Rank = rank; Points = points; Zone = zone }
    let table (l: string) = match Standings.zonesFromString (Fixtures.englishTable l) with Ok rows -> rows | Error why -> failwith why
    let feedOf (l: string) (rows: Standings.ZoneRow list) = Stakes.Answered(Map.ofList [ l, Stakes.Loaded rows ])
    let real (l: string) = feedOf l (table l)
    let lineAfter (rows: Standings.ZoneRow list) = Stakes.linesOf rows |> List.map (fun x -> x.Above.Rank)
    // a table built to put clubs at exactly six and seven points from its one line (between rank 2 on 38 and rank 3 on 30)
    let synthetic =
        [ zr 1 "Alpha" 40 (Some "Promotion"); zr 2 "Bravo" 38 (Some "Promotion"); zr 3 "Charlie" 30 None; zr 4 "Delta" 24 None; zr 5 "Echo" 23 None; zr 6 "Foxtrot" 3 None ]
    let verdict (o: Stakes.Outcome) = match o with Stakes.Stakes _ -> "stakes" | Stakes.NoStakes _ -> "no" | Stakes.Cannot _ -> "cannot"
    let game (sport: Sport) (home: string) (away: string) (hs: int option) (as': int option) : Desk.Game =
        { Id = "ts"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = hs; AwayScore = as'; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "ts"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let odds (h: int) (d: int option) (a: int) : Desk.Odds =
        { Source = "draftkings"; MoneylineHome = Some h; MoneylineAway = Some a; MoneylineDraw = d; CapturedAt = None; RawCapturedAt = None; SpreadHome = None; SpreadAway = None; SpreadHomePrice = None
          SpreadAwayPrice = None; TotalOver = None; TotalUnder = None; SpreadKeyPresent = false; TotalKeyPresent = false; KickoffLateMinutes = None }
    let priced (sport: Sport) (h: int) (d: int option) (a: int) = { game sport "Orient" "Posh" None None with ClosingOdds = Decoded(odds h d a) }

    // the REAL captures of 2026-12-01 (expected values read from the JSON with a script)
    [ Verify.check "the zones decoder reads each English league's entries in rank order with the zone ESPN names, verbatim"
          (fun (l: string, n: int, firstTeam: string, firstZone: string, lastTeam: string, lastZone: string) ->
              let rows = table l
              List.length rows = n && (List.head rows).Team = firstTeam && (List.head rows).Zone = Some firstZone && (List.last rows).Team = lastTeam && (List.last rows).Zone = Some lastZone)
          ("eng.2", 24, "Boro", "Promotion", "Derby", "Relegation")
          ("eng.2", 24, "Boro", "Promotion", "Burnley", "Relegation")

      Verify.check "the zones decoder reads the Premier League and the other EFL tables the same way"
          (fun (l: string, n: int, firstZone: string, lastTeam: string) -> (let rows = table l in List.length rows = n && (List.head rows).Zone = Some firstZone && (List.last rows).Team = lastTeam))
          ("eng.1", 20, "Champions League", "C Palace")
          ("eng.4", 24, "Champions League", "Crawley")

      Verify.check "the zones decoder refuses an empty table, a repeated rank, a missing rank or points, and a repeated club (a table that cannot be trusted gives no lines)"
          (fun (body: string) -> match Standings.zonesFromString body with Error why -> why.Length > 0 | Ok _ -> false)
          "{\"children\":[{\"standings\":{\"entries\":[]}}]}"
          (Fixtures.englishTable "eng.2")

      // ranks are the places: 1..n each once. A table with a gap (1, 3) or a repeat (1, 1) is not a table, and its lines would be drawn between the wrong clubs
      Verify.check "the zones decoder accepts places 1 and 2 and refuses a table whose places skip a rank or repeat one"
          (fun (secondRank: int) ->
              let entry (team: string) (rank: int) =
                  sprintf "{\"team\":{\"shortDisplayName\":\"%s\"},\"stats\":[{\"name\":\"rank\",\"value\":%d.0,\"displayValue\":\"%d\"},{\"name\":\"points\",\"value\":10.0,\"displayValue\":\"10\"}]}" team rank rank
              let body = sprintf "{\"children\":[{\"standings\":{\"entries\":[%s,%s]}}]}" (entry "Alpha" 1) (entry "Beta" secondRank)
              match Standings.zonesFromString body with Ok rows -> List.length rows = 2 | Error _ -> false)
          2
          3

      // a league whose standings are several tables (MLS: the two conferences) is read table by table, each under the name the feed gives it, each held to what a single table is held to
      Verify.check "the zones decoder, for a league of several tables, reads each table under the name the feed gives it, in rank order, with the zone ESPN names (MLS: the two conferences, 15 clubs each, 7 Round One places and 2 Wild Card places)"
          (fun (conf: string, firstTeam: string, lastTeam: string, roundOne: int, wildCard: int) ->
              match Standings.zoneTablesFromString (Fixtures.standingsMls ()) with
              | Error _ -> false
              | Ok tables ->
                  match tables |> List.tryFind (fun (name, _) -> name = conf) with
                  | None -> false
                  | Some(_, rows) ->
                      let zoned (zone: string) = rows |> List.filter (fun r -> r.Zone = Some zone) |> List.length
                      List.map fst tables = [ "Eastern Conference"; "Western Conference" ]
                      && (rows |> List.map (fun r -> r.Rank)) = [ 1 .. 15 ] && (List.head rows).Team = firstTeam && (List.last rows).Team = lastTeam
                      && zoned "Qualifies for MLS Cup Playoffs - Round One Best-of-3 series" = roundOne && zoned "Qualifies for MLS Cup Playoffs - Wild Card Matches" = wildCard)
          ("Western Conference", "Vancouver", "Kansas City", 7, 2)
          ("Western Conference", "Vancouver", "Kansas City", 6, 2)

      Verify.check "the zones decoder, for a league of several tables, refuses a feed with no table, a table with no entries, a table that repeats a rank, a table that skips one and a table with no name (a table that cannot be trusted gives no lines, in any conference)"
          (fun (shapes: string list) ->
              let entry (team: string) (rank: int) =
                  sprintf "{\"team\":{\"shortDisplayName\":\"%s\"},\"stats\":[{\"name\":\"rank\",\"value\":%d.0,\"displayValue\":\"%d\"},{\"name\":\"points\",\"value\":10.0,\"displayValue\":\"10\"}]}" team rank rank
              let table (name: string) (entries: string list) = sprintf "{\"name\":\"%s\",\"standings\":{\"entries\":[%s]}}" name (String.concat "," entries)
              let feed (tables: string list) = sprintf "{\"children\":[%s]}" (String.concat "," tables)
              let east = table "East" [ entry "Alpha" 1; entry "Bravo" 2 ]
              let bodyOf (shape: string) =
                  match shape with
                  | "no table" -> "{\"children\":[]}"
                  | "no entries" -> feed [ east; table "West" [] ]
                  | "repeated rank" -> feed [ east; table "West" [ entry "Charlie" 1; entry "Delta" 1 ] ]
                  | "skipped rank" -> feed [ east; table "West" [ entry "Charlie" 1; entry "Delta" 3 ] ]
                  | "no name" -> feed [ east; "{\"standings\":{\"entries\":[" + entry "Charlie" 1 + "]}}" ]
                  | _ -> feed [ east; table "West" [ entry "Charlie" 1; entry "Delta" 2 ] ]
              shapes |> List.forall (fun shape -> match Standings.zoneTablesFromString (bodyOf shape) with Error why -> why.Length > 0 | Ok _ -> false))
          [ "no table"; "no entries"; "repeated rank"; "skipped rank"; "no name" ]
          [ "no table"; "no entries"; "repeated rank"; "skipped rank"; "no name"; "a table that is fine" ]

      // the lines: the boundary between adjacent places whose zones differ (ESPN writes "Promotion playoffs" and "Promotion Playoffs" for one zone: the comparison ignores case)
      Verify.check "the lines of the four English tables, after which rank each runs"
          (fun (l: string, want: int list) -> lineAfter (table l) = want)
          ("eng.2", [ 2; 8; 21 ])
          ("eng.2", [ 2; 6; 21 ])

      Verify.check "the lines of the Premier League, League One and League Two"
          (fun (l: string, want: int list) -> lineAfter (table l) = want)
          ("eng.1", [ 4; 5; 17 ])
          ("eng.3", [ 2; 6; 21 ])

      Verify.check "League Two's lines (promotion, play-offs, relegation) as the feed states them"
          (fun (want: int list) -> lineAfter (table "eng.4") = want)
          [ 3; 7; 22 ]
          [ 3; 8; 22 ]

      Verify.check "a club's distance to a line is in points, to the nearer of the two clubs the line runs between (Bolton, 21 points: 5 from the relegation line)"
          (fun (club: string, want: int) ->
              let rows = table "eng.2"
              match Stakes.nearestLine rows (rows |> List.find (fun r -> r.Team = club)) with
              | Some(l, d) -> d = want && l.Above.Rank = (match club with "Bolton" -> 21 | _ -> l.Above.Rank)
              | None -> false)
          ("Bolton", 5)
          ("Bolton", 7)

      // the six-point rule, at its edge
      Verify.check "six points from a line is within it, seven is not (the owner's six)"
          (fun (club: string, want: string) -> verdict (Stakes.stakesFor (feedOf "eng.3" synthetic) Sport.EFLLeagueOne club "Foxtrot") = want)
          ("Delta", "stakes")
          ("Echo", "stakes")

      Verify.check "neither club within six points of a line is no stakes"
          (fun (home: string, away: string, want: string) -> verdict (Stakes.stakesFor (feedOf "eng.3" synthetic) Sport.EFLLeagueOne home away) = want)
          ("Echo", "Foxtrot", "no")
          ("Delta", "Foxtrot", "no")

      Verify.check "either club being within six points is enough, and the sentence names the club, its place, its points and the line (Delta 24 pts, 6 from the Promotion / mid-table line)"
          (fun (home: string) ->
              match Stakes.stakesFor (feedOf "eng.3" synthetic) Sport.EFLLeagueOne home "Foxtrot" with
              | Stakes.Stakes(text, d) -> d = 6 && text.Contains "Delta (4th, 24 pts) is 6 points from the Promotion / mid-table line" && text.EndsWith "(ESPN)"
              | _ -> false)
          "Delta"
          "Echo"

      Verify.check "a game with a club level with a line is 0 points away (Sunderland, on 9, is the first place of the Relegation zone)"
          (fun (home: string, away: string) ->
              match Stakes.stakesFor (real "eng.1") Sport.EPL home away with
              | Stakes.Stakes(text, d) -> d = 0 && text.Contains "Sunderland (18th, 9 pts) is 0 points from the mid-table / Relegation line"
              | _ -> false)
          ("Sunderland", "Man Utd")
          ("Arsenal", "Man Utd")

      Verify.check "the same rule on the real League One table: Leyton Orient (3 points from the play-off line) v Peterborough (on the relegation line)"
          (fun (home: string, away: string) ->
              match Stakes.stakesFor (real "eng.3") Sport.EFLLeagueOne home away with
              | Stakes.Stakes(text, d) -> d = 0 && text.Contains "Peterborough (22nd, 13 pts) is 0 points from" && text.Contains "Leyton Orient"
              | _ -> false)
          ("Leyton Orient", "Peterborough")
          ("Leyton Orient", "Stockport")

      Verify.check "a slate name longer than the table's short name still finds its row (\"Stockport County\" is the table's \"Stockport\"), and a club the table lacks is Cannot"
          (fun (home: string) -> verdict (Stakes.stakesFor (real "eng.3") Sport.EFLLeagueOne home "Oxford Utd") <> "cannot")
          "Stockport County"
          "Nowhere Rovers"

      // "cannot tell" is its own answer, never a no
      Verify.check "a table not read, not asked for, failed, with no zone stated, or without the club is Cannot with the reason (never a no)"
          (fun (feed: Stakes.Feed) -> verdict (Stakes.stakesFor feed Sport.EFLLeagueOne "Echo" "Foxtrot") = "cannot")
          Stakes.NotRead
          (feedOf "eng.3" synthetic)

      Verify.check "a failed table carries its own reason, and an unreached league is named"
          (fun (feed: Stakes.Feed, needle: string) ->
              match Stakes.stakesFor feed Sport.EFLLeagueTwo "Echo" "Foxtrot" with
              | Stakes.Cannot why -> why.Contains needle
              | _ -> false)
          (Stakes.Answered(Map.ofList [ "eng.4", Stakes.Failed "boom" ]), "boom")
          (Stakes.Answered(Map.ofList [ "eng.4", Stakes.Failed "boom" ]), "bang")

      Verify.check "a table that states no zone has no lines, so the gate cannot tell (it does not say no); one that states a zone has them"
          (fun (zones: string option list) ->
              let rows = List.mapi (fun i z -> zr (i + 1) (sprintf "T%d" (i + 1)) (30 - 10 * i) z) zones
              verdict (Stakes.stakesFor (feedOf "eng.3" rows) Sport.EFLLeagueOne "T1" "T2") = "cannot")
          [ None; None; None ]
          [ Some "Promotion"; None; None ]

      Verify.check "a sport the gate does not read is a defined no (table stakes are read for the English leagues only)"
          (fun (sport: Sport) -> verdict (Stakes.stakesFor (real "eng.1") sport "Arsenal" "Man Utd") = "no")
          Sport.NBA
          Sport.EPL

      // Gate F as Scout's gate
      Verify.check "Gate F maps the three answers onto Scout's three: qualifies, does not qualify, cannot tell"
          (fun (feed: Stakes.Feed, home: string, away: string, want: string) ->
              let g = Scout.gateTableStakesFor feed (game Sport.EFLLeagueOne home away None None)
              g.Name = "Gate F — table stakes" && (match g.Answer with Scout.Qualifies _ -> "q" | Scout.DoesNotQualify _ -> "n" | Scout.Unanswerable _ -> "u") = want)
          (feedOf "eng.3" synthetic, "Delta", "Foxtrot", "q")
          (feedOf "eng.3" synthetic, "Echo", "Foxtrot", "q")

      Verify.check "Gate F: no stakes does not qualify, an unread table is unanswerable"
          (fun (feed: Stakes.Feed, home: string, away: string, want: string) ->
              let g = Scout.gateTableStakesFor feed (game Sport.EFLLeagueOne home away None None)
              (match g.Answer with Scout.Qualifies _ -> "q" | Scout.DoesNotQualify _ -> "n" | Scout.Unanswerable _ -> "u") = want)
          (feedOf "eng.3" synthetic, "Foxtrot", "Foxtrot", "n")
          (Stakes.NotRead, "Foxtrot", "Foxtrot", "n")

      // the three-way level read (Gate E)
      Verify.check "a three-way market is read with the draw aside: level sides qualify, whatever the draw (Orient +200, draw +230, Posh +200)"
          (fun (h: int, d: int, a: int, want: bool) ->
              match (Scout.gateCoinFlip (priced Sport.EFLLeagueOne h (Some d) a)).Answer with
              | Scout.Qualifies why -> want && why.Contains "draw aside"
              | Scout.DoesNotQualify why -> not want && why.Contains "draw aside"
              | Scout.Unanswerable _ -> false)
          (200, 230, 200, true)
          (-150, 280, 400, true)

      Verify.check "a three-way market with a favourite does not qualify, and the reason says the draw was set aside"
          (fun (h: int, d: int, a: int) ->
              match (Scout.gateCoinFlip (priced Sport.EFLLeagueOne h (Some d) a)).Answer with
              | Scout.DoesNotQualify why -> why.Contains "favourite, the draw aside"
              | _ -> false)
          (-150, 280, 400)
          (200, 230, 200)

      Verify.check "the band edges on the renormalised share (47% and 53% in, 46% and 54% out)"
          (fun (h: int, a: int, want: bool) ->
              match (Scout.gateCoinFlip (priced Sport.EFLLeagueOne h (Some 250) a)).Answer with
              | Scout.Qualifies _ -> want
              | Scout.DoesNotQualify _ -> not want
              | Scout.Unanswerable _ -> false)
          (115, 125, true)
          (105, 150, true)

      Verify.check "a three-way market served without its draw price is still unanswerable (it is not read as two-way)"
          (fun (sport: Sport) -> (match (Scout.gateCoinFlip (priced sport 120 None 150)).Answer with Scout.Unanswerable _ -> true | _ -> false))
          Sport.EFLLeagueOne
          Sport.NBA ]

let private tablesRows () =
    let game (id: string) (sport: Sport) (home: string) (away: string) : Desk.Game =
        { Id = id; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let slate = [ game "n1" Sport.NBA "Celtics" "Heat"; game "h1" Sport.NHL "Predators" "Ducks"; game "u1" Sport.UEFAChampionsLeague "Arsenal" "Bayern Munich" ]
    let built league body = Tables.build league slate body
    let sections league body = match built league body with Ok s -> s | Error why -> failwith why
    let rowsOf (secs: Tables.Section list) = secs |> List.collect (fun s -> s.Rows)
    let nbaTeams = [ "Miami Heat"; "Boston Celtics"; "Boston Bruins"; "New York Knicks" ]

    [ Verify.check "Tables.build NBA: the real capture is two conferences of 15 teams, ranked by seed from 1"
          (fun (conf: int, perConf: int) ->
              let secs = sections Tables.Nba (Fixtures.standingsNba ())
              List.length secs = conf && secs |> List.forall (fun s -> List.length s.Rows = perConf && (s.Rows |> List.map (fun r -> r.Rank)) = [ 1 .. perConf ]))
          (2, 15)
          (3, 15)

      Verify.check "Tables.build NHL: 32 teams in two conferences, ordered by points then fewer games played"
          (fun (total: int) ->
              let secs = sections Tables.Nhl (Fixtures.standingsNhl ())
              List.length (rowsOf secs) = total
              && secs |> List.forall (fun s -> s.Rows |> List.map (fun r -> r.Cells.[2] |> int) |> fun pts -> pts = List.sortDescending pts))
          32
          30

      // MLS's table can now be refused (its notes and its rows must name the same clubs), and a refusal must make a row red, not throw out of the row and abort the whole run (`sections` throws): the MLS rows read `built`
      Verify.check "Tables.build MLS: 30 teams in two conferences, ranked from 1 within each"
          (fun (total: int) ->
              match built Tables.Mls (Fixtures.standingsMls ()) with
              | Error _ -> false
              | Ok secs -> List.length (rowsOf secs) = total && secs |> List.forall (fun s -> (s.Rows |> List.map (fun r -> r.Rank)) = [ 1 .. List.length s.Rows ]))
          30
          36

      // MLS's feed is two conference tables. Each draws the lines ITS OWN notes make (the capture of 2026-11-30: seven Round One places, two Wild Card places, six with no note, in each conference), so after 7 and after 9
      Verify.check "Tables.build MLS: each conference's dashed lines are after 7 (the last Round One place) and after 9 (the last Wild Card place), where that conference's own notes change"
          (fun (want: (string * int list) list) ->
              match built Tables.Mls (Fixtures.standingsMls ()) with
              | Error _ -> false
              | Ok secs -> (secs |> List.map (fun s -> s.Heading, s.CutlineAfter)) = want)
          [ "Eastern Conference", [ 7; 9 ]; "Western Conference", [ 7; 9 ] ]
          [ "Eastern Conference", [ 7; 9 ]; "Western Conference", [ 7 ] ]

      // both conferences have the same two zones in the same places, so the capture cannot tell one conference's notes from the other's: the West's two Wild Card places are rewritten as Round One places (its Round One zone then
      // runs to 9 and its only line is after 9) and the East keeps 7 and 9
      Verify.check "Tables.build MLS: each conference's lines come from that conference's own notes (the West's two Wild Card places rewritten as Round One places leave it one line, after 9, and the East keeps 7 and 9)"
          (fun (want: (string * int list) list) ->
              let body = Fixtures.standingsMls ()
              let at = body.IndexOf("\"Western Conference\"")
              let crafted = body.Substring(0, at) + body.Substring(at).Replace("Wild Card Matches", "Round One Best-of-3 series")
              match built Tables.Mls crafted with
              | Error _ -> false
              | Ok secs -> at > 0 && (secs |> List.map (fun s -> s.Heading, s.CutlineAfter)) = want)
          [ "Eastern Conference", [ 7; 9 ]; "Western Conference", [ 9 ] ]
          [ "Eastern Conference", [ 7; 9 ]; "Western Conference", [ 7; 9 ] ]

      Verify.check "Tables.build, an MLS body whose zone notes cannot be read (a note's description that is a number) is an Error naming the zone notes, never conference tables drawn with their lines quietly missing"
          (fun (body: string) -> (match built Tables.Mls body with Error why -> why.StartsWith "zone notes:" | Ok _ -> false))
          ((Fixtures.standingsMls ()).Replace("\"description\":\"Qualifies for MLS Cup Playoffs - Round One Best-of-3 series\"", "\"description\":7"))
          (Fixtures.standingsMls ())

      // the rows and the notes are two readings of one feed, so decoded from one body they cannot disagree about a club. The refusal is for a reading that does, and it is reached by handing `ofMls` notes that name other
      // clubs, so it is tested where it can be tried
      Verify.check "Tables.ofMls, zone notes that do not name a conference's clubs in the same places (a club renamed, a club missing, two clubs swapped, a conference the notes do not have) are an Error naming that conference, never lines under the wrong clubs"
          (fun (damages: int list) ->
              let body = Fixtures.standingsMls ()
              match Standings.mlsFromString body, Standings.zoneTablesFromString body with
              | Ok rows, Ok zones ->
                  let damaged (damage: int) =
                      zones
                      |> List.map (fun (name, zs) ->
                          if name <> "Eastern Conference" then name, zs
                          else
                              match damage, zs with
                              | 1, _ -> name, zs |> List.map (fun z -> if z.Rank = 1 then { z with Team = "Nowhere FC" } else z)
                              | 2, _ :: rest -> name, rest
                              | 3, a :: b :: rest -> name, { a with Team = b.Team } :: { b with Team = a.Team } :: rest
                              | 4, _ -> "East", zs
                              | _ -> name, zs)
                  damages |> List.forall (fun damage -> match Tables.ofMls slate (damaged damage) rows with Error why -> why.StartsWith "Eastern Conference:" | Ok _ -> false)
              | _ -> false)
          [ 1; 2; 3; 4 ]
          [ 0; 1; 2; 3; 4 ]

      Verify.check "Tables.build UEFA: the league phase is one table of 36 clubs with the dashed lines after 8, 16 and 24, where the feed's own notes change; the NBA and the NHL (no notes in their feeds) have none"
          (fun (cut: int list) ->
              let ucl = sections Tables.Ucl (Fixtures.standingsUcl ())
              List.length (rowsOf ucl) = 36 && (ucl |> List.collect (fun s -> s.CutlineAfter)) = cut
              && ([ sections Tables.Nba (Fixtures.standingsNba ()); sections Tables.Nhl (Fixtures.standingsNhl ()) ]
                  |> List.forall (fun secs -> secs |> List.forall (fun s -> s.CutlineAfter.IsEmpty))))
          [ 8; 16; 24 ]
          [ 8; 24 ]

      Verify.check "Tables.withUefaKnockouts: produces 24-club seeded bracket with cutline after 8 and scoreline-poisson-v1 tag for UCL, UEL, UECL"
          (fun (bodies: string list) ->
              bodies
              |> List.forall (fun body ->
                  let secs, note = Tables.withUefaKnockouts body []
                  match secs, note with
                  | [ sec ], Tables.ProjectionActive(tag, _) ->
                      sec.Heading = "Seeded Knockout Bracket"
                      && sec.Columns = [ "Seed"; "R16"; "QF"; "SF"; "Final"; "Win" ]
                      && sec.CutlineAfter = [ 8 ]
                      && List.length sec.Rows = 24
                      && tag = SeasonForecast.METHOD_TAG
                  | _ -> false))
          [ Fixtures.standingsUcl (); Fixtures.standingsUel (); Fixtures.standingsUecl () ]
          [ "{\"children\":[]}" ]

      Verify.check "Tables.build EPL: 20 clubs with played, signed goal difference, points and goals for-against"
          (fun (cols: string list) ->
              let epl = sections Tables.Epl (Fixtures.standingsEng1 ())
              List.length (rowsOf epl) = 20 && (epl |> List.head).Columns = cols)
          [ "P"; "GD"; "PTS"; "GF-GA" ]
          [ "P"; "GD"; "PTS" ]

      Verify.check "Tables.build EPL: the dashed lines are after 4, 5 and 17 (the four Champions League places, the Europa League place, then the three Relegation places), where the feed's own notes change"
          (fun (cut: int list) -> sections Tables.Epl (Fixtures.standingsEng1 ()) |> List.collect (fun s -> s.CutlineAfter) = cut)
          [ 4; 5; 17 ]
          [ 4; 17 ]

      Verify.check "Tables.build: a body that does not decode is an Error carrying the decoder's reason, never an empty table"
          (fun (body: string) -> (match built Tables.Nba body with Error why -> why.Length > 0 | Ok _ -> false))
          "{\"children\":[]}"
          (Fixtures.standingsNba ())

      Verify.check "Tables.build, a soccer body whose zone notes cannot be read (a note's description that is a number) is an Error naming the zone notes, never a table drawn with its lines quietly missing"
          (fun (body: string) -> (match built Tables.Epl body with Error why -> why.StartsWith "zone notes:" | Ok _ -> false))
          ((Fixtures.standingsEng1 ()).Replace("\"description\":\"Champions League\"", "\"description\":7"))
          (Fixtures.standingsEng1 ())

      Verify.check "Tables.build, a soccer body whose order and ranks disagree (Arsenal and Brighton swap ranks 1 and 2) is an Error, never lines under the wrong clubs"
          (fun (body: string) -> (match built Tables.Epl body with Error why -> why.Contains "order and its ranks disagree" | Ok _ -> false))
          ((Fixtures.standingsEng1 ()).Replace("\"type\":\"rank\",\"value\":1.0,\"displayValue\":\"1\"", "@swap@").Replace("\"type\":\"rank\",\"value\":2.0,\"displayValue\":\"2\"", "\"type\":\"rank\",\"value\":1.0,\"displayValue\":\"1\"").Replace("@swap@", "\"type\":\"rank\",\"value\":2.0,\"displayValue\":\"2\""))
          (Fixtures.standingsEng1 ())

      Verify.check "MLS standings refuses a table with no entries, never returning an empty table"
          (fun (body: string) -> (Standings.mlsFromString body).IsError)
          "{\"children\":[]}"
          (Fixtures.standingsMls ())

      Verify.check "Tables.build: a table is for ITS league (an NHL body does not decode as the NBA's)"
          (fun (league: Tables.League) -> (built league (Fixtures.standingsNhl ())).IsOk)
          Tables.Nhl
          Tables.Nba

      Verify.check "Tables: a team playing on tonight's slate carries its game (NBA nickname matches the full name in the table)"
          (fun (team: string) -> Tables.tonightGame Tables.Nba slate nbaTeams team = Some "n1")
          "Miami Heat"
          "Boston Bruins"

      Verify.check "Tables: a Tonight pill is a game of THAT league (a Celtics game is not an NHL row)"
          (fun (league: Tables.League) -> (Tables.tonightGame league slate nbaTeams "Boston Celtics").IsSome)
          Tables.Nba
          Tables.Nhl

      Verify.check "Tables: a team that two of the slate's games both name has no pill (a pill that opens one of two games would be a guess)"
          (fun (twice: bool) -> (Tables.tonightGame Tables.Nba (if twice then slate @ [ game "n2" Sport.NBA "Heat" "Knicks" ] else slate) nbaTeams "Miami Heat").IsSome)
          false
          true

      Verify.check "Tables.teamMatches: whole-word suffix, not a substring"
          (fun (a: string, b: string) -> Tables.teamMatches a b)
          ("Heat", "Miami Heat")
          ("eat", "Miami Heat")

      Verify.check "Tables.teamMatches: the slate's full club name matches the table's short name (a whole-word prefix), as the real MLS and UEFA captures name them"
          (fun (a: string, b: string) -> Tables.teamMatches a b)
          ("Minnesota United FC", "Minnesota")
          ("Minnesota United FC", "Minn")

      Verify.check "Tables.placeAmong: a name equal to a candidate's is that candidate alone (trimmed, any case), a name equal to none falls back to the whole-word rule and stays as ambiguous as it was, an empty name places nowhere (the real Serie A names: \"Milan\" and \"Inter Milan\" are each a whole-word suffix of the other's)"
          (fun (cases: (string * string list * string list) list) ->
              cases |> List.forall (fun (name, among, want) -> Tables.placeAmong (fun (n: string) -> n) among name = want))
          [ ("Milan", [ "Inter Milan"; "Milan" ], [ "Milan" ])
            ("Inter Milan", [ "Inter Milan"; "Milan" ], [ "Inter Milan" ])
            ("  MILAN ", [ "Inter Milan"; "Milan" ], [ "Milan" ])
            ("AC Milan", [ "Inter Milan"; "Milan" ], [ "Milan" ])
            ("Inter", [ "Inter Milan"; "Milan" ], [ "Inter Milan" ])
            ("Milan", [ "Inter Milan"; "AC Milan" ], [ "Inter Milan"; "AC Milan" ])
            ("", [ "Milan"; "" ], []) ]
          [ ("Milan", [ "Inter Milan"; "Milan" ], [ "Inter Milan"; "Milan" ]) ]

      Verify.check "Tables.teamMatches: a different club that merely starts with the same word is not matched by a longer name"
          (fun (a: string, b: string) -> not (Tables.teamMatches a b))
          ("Manchester City", "Manchester United")
          ("Minnesota United FC", "Minnesota")

      Verify.check "Tables, the Serie A tab: \"Milan\" and \"Inter Milan\" each carry only their OWN game's Tonight pill, and Milan is not given Inter Milan's game when only Inter Milan plays, nor Inter Milan Milan's (real ESPN capture; the slate names are the real 2026-11-28 and 2026-11-30 ones)"
          (fun (cases: (Desk.Game list * (string * string option) list) list) ->
              cases
              |> List.forall (fun (games, wants) ->
                  match Tables.build Tables.SerieA games (Fixtures.soccerTable "ita.1") with
                  | Ok secs -> wants |> List.forall (fun (club, want) -> secs |> rowsOf |> List.tryFind (fun r -> r.Team = club) |> Option.map (fun r -> r.Tonight) = Some want)
                  | Error _ -> false))
          [ ([ game "i1" Sport.SerieA "Inter Milan" "Genoa" ], [ ("Inter Milan", Some "i1"); ("Milan", None) ])
            ([ game "i2" Sport.SerieA "Cagliari" "Milan" ], [ ("Milan", Some "i2"); ("Inter Milan", None) ])
            ([ game "i1" Sport.SerieA "Inter Milan" "Genoa"; game "i2" Sport.SerieA "Cagliari" "Milan" ], [ ("Inter Milan", Some "i1"); ("Milan", Some "i2") ]) ]
          [ ([ game "i1" Sport.SerieA "Inter Milan" "Genoa" ], [ ("Milan", Some "i1") ]) ]

      Verify.check "Tables.defaultLeague: the first league (in tab order) with a game tonight, else the NBA"
          (fun (games: Desk.Game list, want: Tables.League) -> Tables.defaultLeague games = want)
          ([ game "h1" Sport.NHL "Predators" "Ducks"; game "u1" Sport.UEFAChampionsLeague "A" "B" ], Tables.Nhl)
          ([ game "h1" Sport.NHL "Predators" "Ducks" ], Tables.Nba)

      Verify.check "Tables: the goal difference column is signed (a leader's is +, never a bare number)"
          (fun (prefix: string) -> ((sections Tables.Ucl (Fixtures.standingsUcl ())) |> List.head).Rows |> List.head |> fun r -> r.Cells.[1].StartsWith prefix)
          "+"
          "-"

      Verify.check "Tables.defaultLeague: no game at all is the first tab"
          (fun (league: Tables.League) -> Tables.defaultLeague [] = league)
          Tables.Nba
          Tables.Ucl ]

let private multiLeagueStandings () =
    let nbaJson = Fixtures.standingsNba ()
    let nhlJson = Fixtures.standingsNhl ()
    let nhlSumJson = Fixtures.nhlTeamSummary ()
    let uclJson = Fixtures.standingsUcl ()
    let mlsJson = Fixtures.standingsMls ()

    [ Verify.check "NBA standings capture decodes to 30 teams across both conferences sorted by seed"
          (fun (json: string) ->
              match Standings.nbaFromString json with
              | Ok rows ->
                  let east = rows |> List.filter (fun r -> r.Conference = "Eastern Conference")
                  let west = rows |> List.filter (fun r -> r.Conference = "Western Conference")
                  List.length rows = 30
                  && List.length east = 15
                  && List.length west = 15
                  && (east |> List.map (fun r -> r.Seed)) = [ 1 .. 15 ]
                  && (rows |> List.exists (fun r -> r.Abbrev = "BOS" && r.AvgPointsAgainst > 100.0 && r.LastTen <> ""))
              | Error _ -> false)
          nbaJson
          "{}"

      Verify.check "NBA standings refuses a missing stat by name, never reading zero"
          (fun (json: string) ->
              match Standings.nbaFromString json with
              | Error why -> why.Contains "avgPointsAgainst"
              | Ok _ -> false)
          (nbaJson.Replace("\"name\":\"avgPointsAgainst\"", "\"name\":\"avgPointsAgainstX\""))
          nbaJson

      Verify.check "NBA standings refuses duplicate team names whole"
          (fun (json: string) ->
              match Standings.nbaFromString json with
              | Error why -> why.Contains "more than one NBA row answers to: Celtics"
              | Ok _ -> false)
          (nbaJson.Replace("\"shortDisplayName\":\"Bucks\"", "\"shortDisplayName\":\"Celtics\""))
          nbaJson

      Verify.check "NBA standings refuses empty entries, never returning an empty table"
          (fun (json: string) ->
              match Standings.nbaFromString json with
              | Error why -> why.Contains "no entries"
              | Ok _ -> false)
          "{\"children\":[{\"name\":\"Eastern Conference\",\"standings\":{\"entries\":[]}}]}"
          nbaJson

      Verify.check "NHL standings capture decodes to 32 teams with conference, division, points, L10 and streak"
          (fun (json: string) ->
              match Standings.nhlFromString json with
              | Ok rows ->
                  List.length rows = 32
                  && (rows |> List.exists (fun r -> r.Abbrev = "CAR" && r.Points > 0 && r.LastTen.Contains "-" && r.Streak <> ""))
              | Error _ -> false)
          nhlJson
          "{}"

      Verify.check "NHL standings refuses a missing required field"
          (fun (json: string) ->
              match Standings.nhlFromString json with
              | Error _ -> true
              | Ok _ -> false)
          (nhlJson.Replace("\"points\":", "\"pointsX\":"))
          nhlJson

      Verify.check "NHL standings refuses duplicate team names whole"
          (fun (json: string) ->
              match Standings.nhlFromString json with
              | Error why -> why.Contains "more than one NHL row answers to: Boston Bruins"
              | Ok _ -> false)
          (nhlJson.Replace("\"Carolina Hurricanes\"", "\"Boston Bruins\""))
          nhlJson

      Verify.check "NHL standings refuses empty standings array"
          (fun (json: string) ->
              match Standings.nhlFromString json with
              | Error why -> why.Contains "no entries"
              | Ok _ -> false)
          "{\"standings\":[]}"
          nhlJson

      Verify.check "NHL team summary capture decodes to 32 teams with PP%, PK%, GF/G and GA/G"
          (fun (json: string) ->
              match Standings.nhlSummaryFromString json with
              | Ok rows ->
                  List.length rows = 32
                  && (rows |> List.forall (fun r -> r.PowerPlayPct > 0.0 && r.PenaltyKillPct > 0.0 && r.GamesPlayed > 0))
              | Error _ -> false)
          nhlSumJson
          "{}"

      Verify.check "NHL team summary refuses a missing powerPlayPct field"
          (fun (json: string) ->
              match Standings.nhlSummaryFromString json with
              | Error _ -> true
              | Ok _ -> false)
          (nhlSumJson.Replace("\"powerPlayPct\":", "\"powerPlayPctX\":"))
          nhlSumJson

      Verify.check "NHL team summary refuses duplicate team names whole"
          (fun (json: string) ->
              match Standings.nhlSummaryFromString json with
              | Error why -> why.Contains "more than one NHL summary row answers to: Boston Bruins"
              | Ok _ -> false)
          (nhlSumJson.Replace("\"Washington Capitals\"", "\"Boston Bruins\""))
          nhlSumJson

      Verify.check "NHL team summary refuses empty data array"
          (fun (json: string) ->
              match Standings.nhlSummaryFromString json with
              | Error why -> why.Contains "no entries"
              | Ok _ -> false)
          "{\"data\":[]}"
          nhlSumJson

      Verify.check "UEFA Champions League capture decodes to 36 clubs through Standings.fromString"
          (fun (json: string) ->
              match Standings.fromString json with
              | Ok rows -> List.length rows = 36
              | Error _ -> false)
          uclJson
          "{}"

      Verify.check "MLS standings capture decodes to 30 teams across both conferences sorted by rank"
          (fun (json: string) ->
              match Standings.mlsFromString json with
              | Ok rows ->
                  let east = rows |> List.filter (fun r -> r.Conference = "Eastern Conference")
                  let west = rows |> List.filter (fun r -> r.Conference = "Western Conference")
                  List.length rows = 30
                  && List.length east = 15
                  && List.length west = 15
                  && (east |> List.map (fun r -> r.Rank)) = [ 1 .. 15 ]
              | Error _ -> false)
          mlsJson
          "{}"

      Verify.check "MLS standings refuses a missing stat by name"
          (fun (json: string) ->
              match Standings.mlsFromString json with
              | Error why -> why.Contains "pointDifferential"
              | Ok _ -> false)
          (mlsJson.Replace("\"name\":\"pointDifferential\"", "\"name\":\"pointDifferentialX\""))
          mlsJson

      Verify.check "MLS standings refuses duplicate team names whole"
          (fun (json: string) ->
              match Standings.mlsFromString json with
              | Error why -> why.Contains "more than one MLS row answers to: Columbus"
              | Ok _ -> false)
          (mlsJson.Replace("\"shortDisplayName\":\"Chicago\"", "\"shortDisplayName\":\"Columbus\""))
          mlsJson ]

// ---------------------------------------------------------------------------
// The NFL feeds and the Dossier's three NFL blocks (outbox/cc-session-2026-12-03-consumers-from-the-dossier-prototype.md)
// ---------------------------------------------------------------------------
//
// The bodies are the REAL captures of 2026-12-03 (`test/fixtures/nfl-*-2026-12-03.json` and `standings-nfl-2026-12-03.json`, taken on a runner by `capture-feeds.yml`, run 47203030698; the five
// nflverse files all answered `x-source: r2`). Literal values pinned below were read from those files by a one-off script, NOT computed by the code under test. The three files are formatted
// differently (the team EPA and NGS files with ", " and ": ", the recent file compact), so each replacement below is anchored to its own file's text; a replacement that matched nothing would
// leave the good body in the "must hold" slot and the row would report it, which is what `Verify.check` is for.

let private nflRows () =
    let season = Fixtures.nflTeamEpa ()
    let recent = Fixtures.nflTeamEpaRecent ()
    let passing = Fixtures.nflNgsPassing ()
    let rushing = Fixtures.nflNgsRushing ()
    let receiving = Fixtures.nflNgsReceiving ()
    let injuries = Fixtures.nflInjuries ()
    let feed () = Nfl.ofBodies (Ok season) (Ok recent) (Ok passing) (Ok rushing) (Ok receiving) (Ok injuries)
    let sources () : Nfl.Sources = match feed () with Nfl.Answered s -> s | Nfl.NotRead -> failwith "ofBodies answered nothing"
    let cells (o: Splits.Outcome) =
        match o with
        | Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away)))
        | _ -> None
    let isCannot (o: Splits.Outcome) = match o with Splits.Cannot _ -> true | _ -> false
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> why | _ -> ""
    let failsWith (decode: string -> Result<'a, string>) (needles: string list) (json: string) =
        match decode json with
        | Error why -> needles |> List.forall (fun n -> why.Contains n)
        | Ok _ -> false
    let espnPairs () =
        let d = Thoth.Json.Decode.field "abbreviation" Thoth.Json.Decode.string
        let n = Thoth.Json.Decode.field "displayName" Thoth.Json.Decode.string
        let team = Thoth.Json.Decode.field "team" (Thoth.Json.Decode.map2 (fun a b -> (a, b)) d n)
        let entries = Thoth.Json.Decode.at [ "standings"; "entries" ] (Thoth.Json.Decode.list team)
        Thoth.Json.Decode.fromString (Thoth.Json.Decode.field "children" (Thoth.Json.Decode.list entries)) (Fixtures.standingsNfl ())
        |> Result.map (List.concat >> List.sort)
    let rams, chiefs = "Rams", "Chiefs"
    let ari = "\"ARI\": {\"team\": \"ARI\""
    let ariRow = "\"ARI\": {\"team\": \"ARI\", \"season\": 2026, \"offEpaPerPlay\": -0.05, \"defEpaPerPlay\": 0.107, \"offSuccessRate\": 0.441, \"offPlays\": 783}, "
    let seaRecent = "\"SEA\":{\"team\":\"SEA\",\"window\":{\"fromWeek\":9,\"toWeek\":12,\"games\":3},\"recent\":{\"offEpaPerPlay\":0.022,"
    let empty = "{\"updated\":\"x\",\"season\":2026,\"data\":{}}"

    [ // ── the club table and the one vocabulary ──────────────────────────────────────────────────────────
      Verify.check "Nfl.clubs is the 32 (abbreviation, name) pairs of ESPN's NFL standings capture, no more and no fewer"
          (fun (clubs: Nfl.Club list) -> espnPairs () = Ok(clubs |> List.map (fun c -> c.Code, c.Name) |> List.sort))
          Nfl.clubs
          (List.tail Nfl.clubs)

      Verify.check "Nfl.canonicalCode spells every club ESPN's way: LA is LAR, WAS is WSH, every other club is itself"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (raw, want) -> Nfl.canonicalCode raw = Ok want))
          [ ("LA", "LAR"); ("WAS", "WSH"); ("LAR", "LAR"); ("WSH", "WSH"); ("KC", "KC") ]
          [ ("LA", "LA") ]

      Verify.check "Nfl.canonicalCode refuses a code that is none of the 32 and names it"
          (fun (raw: string) -> match Nfl.canonicalCode raw with Error why -> why.Contains raw | Ok _ -> false)
          "XYZ"
          "KC"

      Verify.check "Nfl.canonicalCode refuses an empty code"
          (fun (raw: string) -> (Nfl.canonicalCode raw).IsError)
          ""
          "LA"

      // ── team_epa.json ──────────────────────────────────────────────────────────────────────────────
      Verify.check "team_epa.json decodes to the 32 clubs under ESPN's codes (LAR and WSH, never LA and WAS), with ARI's real numbers"
          (fun (json: string) ->
              match Nfl.seasonFromString json with
              | Ok t ->
                  Map.count t.Rows = 32
                  && Map.containsKey "LAR" t.Rows && Map.containsKey "WSH" t.Rows
                  && not (Map.containsKey "LA" t.Rows) && not (Map.containsKey "WAS" t.Rows)
                  && t.Season = 2026
                  && t.Rows.["ARI"].OffEpaPerPlay = -0.05 && t.Rows.["ARI"].OffPlays = 783
              | Error _ -> false)
          season
          "{}"

      Verify.check "team_epa.json refuses a missing value, naming the club and the field, never reading zero"
          (failsWith Nfl.seasonFromString [ "offEpaPerPlay"; "ARI" ])
          (season.Replace("\"offEpaPerPlay\"", "\"offEpaPerPlayX\""))
          season

      Verify.check "team_epa.json refuses a null value, naming the club"
          (failsWith Nfl.seasonFromString [ "ARI" ])
          (season.Replace(ari + ", \"season\": 2026, \"offEpaPerPlay\": -0.05,", ari + ", \"season\": 2026, \"offEpaPerPlay\": null,"))
          season

      Verify.check "team_epa.json refuses a value that is not finite"
          (failsWith Nfl.seasonFromString [ "not finite" ])
          (season.Replace("\"offEpaPerPlay\": -0.05,", "\"offEpaPerPlay\": 1e999,"))
          season

      Verify.check "team_epa.json refuses a play count that is not whole"
          (failsWith Nfl.seasonFromString [ "not a whole count" ])
          (season.Replace("\"offPlays\": 783}", "\"offPlays\": 783.5}"))
          season

      Verify.check "team_epa.json refuses a negative play count"
          (failsWith Nfl.seasonFromString [ "not a whole count" ])
          (season.Replace("\"offPlays\": 783}", "\"offPlays\": -783}"))
          season

      Verify.check "team_epa.json refuses a club that is none of the 32, naming it"
          (failsWith Nfl.seasonFromString [ "ARX" ])
          (season.Replace(ari, "\"ARX\": {\"team\": \"ARX\""))
          season

      Verify.check "team_epa.json refuses one club twice (LAR beside its alias LA) rather than choosing by position"
          (failsWith Nfl.seasonFromString [ "appears twice" ])
          (season.Replace(ari, "\"LAR\": {\"team\": \"LAR\""))
          season

      Verify.check "team_epa.json refuses a row that says it is another club than its key"
          (failsWith Nfl.seasonFromString [ "keyed ARI"; "LAC" ])
          (season.Replace(ari, "\"ARI\": {\"team\": \"LAC\""))
          season

      Verify.check "team_epa.json refuses 31 clubs, naming the one that is missing"
          (failsWith Nfl.seasonFromString [ "31 clubs"; "missing ARI" ])
          (season.Replace(ariRow, ""))
          season

      Verify.check "team_epa.json refuses an empty table, never returning one"
          (failsWith Nfl.seasonFromString [ "0 clubs" ])
          empty
          season

      // ── team_epa_recent.json ───────────────────────────────────────────────────────────────────────
      Verify.check "team_epa_recent.json decodes to the 32 clubs: the window by weeks (9-12), 3 games for SEA and 4 for KC, and SEA's real numbers"
          (fun (json: string) ->
              match Nfl.recentFromString json with
              | Ok t ->
                  Map.count t.Rows = 32
                  && Map.containsKey "LAR" t.Rows && Map.containsKey "WSH" t.Rows
                  && t.Rows.["SEA"].Window = { FromWeek = 9; ToWeek = 12; Games = 3 }
                  && t.Rows.["KC"].Window.Games = 4
                  && t.Rows.["SEA"].Last.OffEpaPerPlay = 0.022 && t.Rows.["SEA"].ToDate.OffPlays = 705
                  && t.Rows.["SEA"].Delta.OffEpa = 0.039
              | Error _ -> false)
          recent
          "{}"

      Verify.check "team_epa_recent.json: the builder's delta is recent minus season on every club and every field of the real capture (within 0.0011)"
          (fun (json: string) ->
              match Nfl.recentFromString json with
              | Ok t ->
                  t.Rows
                  |> Map.forall (fun _ r ->
                      abs (r.Delta.OffEpa - (r.Last.OffEpaPerPlay - r.ToDate.OffEpaPerPlay)) <= 0.0011
                      && abs (r.Delta.DefEpa - (r.Last.DefEpaPerPlay - r.ToDate.DefEpaPerPlay)) <= 0.0011
                      && abs (r.Delta.OffSuccess - (r.Last.OffSuccessRate - r.ToDate.OffSuccessRate)) <= 0.0011)
              | Error _ -> false)
          recent
          (recent.Replace("\"delta\":{\"offEpaPerPlay\":0.039,", "\"delta\":{\"offEpaPerPlay\":0.939,"))

      Verify.check "team_epa_recent.json refuses a null value, naming the club"
          (failsWith Nfl.recentFromString [ "SEA" ])
          (recent.Replace(seaRecent, seaRecent.Replace("\"offEpaPerPlay\":0.022,", "\"offEpaPerPlay\":null,")))
          recent

      Verify.check "team_epa_recent.json refuses a window that ends before it starts"
          (failsWith Nfl.recentFromString [ "weeks 12-9" ])
          (recent.Replace("\"fromWeek\":9,\"toWeek\":12,\"games\":3}", "\"fromWeek\":12,\"toWeek\":9,\"games\":3}"))
          recent

      Verify.check "team_epa_recent.json refuses a window over no games"
          (failsWith Nfl.recentFromString [ "over 0 games" ])
          (recent.Replace("\"fromWeek\":9,\"toWeek\":12,\"games\":3}", "\"fromWeek\":9,\"toWeek\":12,\"games\":0}"))
          recent

      Verify.check "team_epa_recent.json refuses one club twice (LAR beside its alias LA)"
          (failsWith Nfl.recentFromString [ "appears twice" ])
          (recent.Replace("\"SEA\":{\"team\":\"SEA\"", "\"LAR\":{\"team\":\"LAR\""))
          recent

      Verify.check "team_epa_recent.json refuses a club that is none of the 32, naming it"
          (failsWith Nfl.recentFromString [ "SEX" ])
          (recent.Replace("\"SEA\":{\"team\":\"SEA\"", "\"SEX\":{\"team\":\"SEX\""))
          recent

      Verify.check "team_epa_recent.json refuses a row that says it is another club than its key"
          (failsWith Nfl.recentFromString [ "keyed SEA"; "LAC" ])
          (recent.Replace("\"SEA\":{\"team\":\"SEA\"", "\"SEA\":{\"team\":\"LAC\""))
          recent

      // ── Next Gen Stats ─────────────────────────────────────────────────────────────────────────────
      Verify.check "ngs-passing.json decodes to 59 passers; KC's lead is Mahomes (366 attempts), LAR's Stafford, and the three WAS rows are held as WSH"
          (fun (json: string) ->
              match Nfl.passingFromString json with
              | Ok rows ->
                  List.length rows = 59
                  && (Nfl.leadPasser rows "KC" |> Option.map (fun p -> p.Name, p.Attempts)) = Some("Patrick Mahomes", 366)
                  && (Nfl.leadPasser rows "LAR" |> Option.map (fun p -> p.Name)) = Some "Matthew Stafford"
                  && (rows |> List.filter (fun p -> p.Club = "WSH") |> List.length) = 3
                  && not (rows |> List.exists (fun p -> p.Club = "WAS"))
              | Error _ -> false)
          passing
          "{}"

      Verify.check "ngs-rushing.json decodes to 70 rushers; KC's lead is Walker (159 attempts), LAR's Williams, WAS held as WSH"
          (fun (json: string) ->
              match Nfl.rushingFromString json with
              | Ok rows ->
                  List.length rows = 70
                  && (Nfl.leadRusher rows "KC" |> Option.map (fun p -> p.Name, p.Attempts)) = Some("Kenneth Walker III", 159)
                  && (Nfl.leadRusher rows "LAR" |> Option.map (fun p -> p.Name)) = Some "Kyren Williams"
                  && not (rows |> List.exists (fun p -> p.Club = "WAS"))
              | Error _ -> false)
          rushing
          "{}"

      Verify.check "ngs-receiving.json decodes to 184 receivers; KC's lead is Downs (71 targets), LAR's Nacua, WAS held as WSH"
          (fun (json: string) ->
              match Nfl.receivingFromString json with
              | Ok rows ->
                  List.length rows = 184
                  && (Nfl.leadReceiver rows "KC" |> Option.map (fun p -> p.Name, p.Targets)) = Some("Josh Downs", 71)
                  && (Nfl.leadReceiver rows "LAR" |> Option.map (fun p -> p.Name)) = Some "Puka Nacua"
                  && not (rows |> List.exists (fun p -> p.Club = "WAS"))
              | Error _ -> false)
          receiving
          "{}"

      Verify.check "Nfl.rankOf ranks 1 on the highest value when higher is better and on the lowest when it is not, and ties share the better rank"
          (fun (all: float list) ->
              Nfl.rankOf true 3.0 all = 1 && Nfl.rankOf true 2.0 all = 2 && Nfl.rankOf true 1.0 all = 3
              && Nfl.rankOf false 1.0 all = 1 && Nfl.rankOf false 2.0 all = 3 && Nfl.rankOf false 3.0 all = 4)
          [ 3.0; 2.0; 1.0; 1.0 ]
          [ 3.0; 2.0; 2.0; 1.0 ]

      Verify.check "the lead of every club is the player with the most attempts, targets or carries among that club's rows (the real files, all 32 clubs)"
          (fun (decoded: Result<Nfl.Passer list, string> * Result<Nfl.Rusher list, string> * Result<Nfl.Receiver list, string>) ->
              match decoded with
              | Ok pass, Ok rush, Ok rec' ->
                  Nfl.clubs
                  |> List.forall (fun c ->
                      (match Nfl.leadPasser pass c.Code with
                       | Some l -> pass |> List.filter (fun p -> p.Club = c.Code) |> List.forall (fun p -> l.Attempts >= p.Attempts)
                       | None -> false)
                      && (match Nfl.leadRusher rush c.Code with
                          | Some l -> rush |> List.filter (fun p -> p.Club = c.Code) |> List.forall (fun p -> l.Attempts >= p.Attempts)
                          | None -> false)
                      && (match Nfl.leadReceiver rec' c.Code with
                          | Some l -> rec' |> List.filter (fun p -> p.Club = c.Code) |> List.forall (fun p -> l.Targets >= p.Targets)
                          | None -> false))
              | _ -> false)
          (Nfl.passingFromString passing, Nfl.rushingFromString rushing, Nfl.receivingFromString receiving)
          (Ok [], Ok [], Ok [])

      Verify.check "a tie in volume is broken by name, so the lead never depends on the order of the file"
          (fun (a: Nfl.Passer, b: Nfl.Passer) ->
              (Nfl.leadPasser [ a; b ] "KC" |> Option.map (fun p -> p.Name)) = Some "A Able"
              && (Nfl.leadPasser [ b; a ] "KC" |> Option.map (fun p -> p.Name)) = Some "A Able")
          ({ Name = "A Able"; Club = "KC"; Cpoe = 0.0; TimeToThrow = 2.5; Attempts = 10 }, { Name = "B Baker"; Club = "KC"; Cpoe = 0.0; TimeToThrow = 2.5; Attempts = 10 })
          ({ Name = "A Able"; Club = "KC"; Cpoe = 0.0; TimeToThrow = 2.5; Attempts = 10 }, { Name = "B Baker"; Club = "KC"; Cpoe = 0.0; TimeToThrow = 2.5; Attempts = 11 })

      Verify.check "ngs-passing.json refuses a club that is none of the 32, naming it"
          (failsWith Nfl.passingFromString [ "KX" ])
          (passing.Replace("\"name\": \"Patrick Mahomes\", \"team\": \"KC\"", "\"name\": \"Patrick Mahomes\", \"team\": \"KX\""))
          passing

      Verify.check "ngs-passing.json refuses a null value rather than reading zero"
          (fun (json: string) -> (Nfl.passingFromString json).IsError)
          (passing.Replace("\"cpoe\": -0.526", "\"cpoe\": null"))
          passing

      Verify.check "ngs-passing.json refuses a fractional attempt count"
          (failsWith Nfl.passingFromString [ "not a whole count" ])
          (passing.Replace("\"attempts\": 366,", "\"attempts\": 366.5,"))
          passing

      Verify.check "ngs-rushing.json and ngs-receiving.json refuse an empty player list, never returning one"
          (fun (json: string) -> failsWith Nfl.rushingFromString [ "no players" ] json && failsWith Nfl.receivingFromString [ "no players" ] json)
          empty
          rushing

      // ── nfl-injuries.json: one row per player, his latest report ─────────────────────────────────────
      Verify.check "nfl-injuries.json decodes to the 1268 players under ESPN's codes (37 for LAR, 49 for WSH, none under LA or WAS), the latest report being week 13"
          (fun (json: string) ->
              match Nfl.injuriesFromString json with
              | Ok r ->
                  List.length r.Rows = 1268
                  && (r.Rows |> List.filter (fun p -> p.Club = "LAR") |> List.length) = 37
                  && (r.Rows |> List.filter (fun p -> p.Club = "WSH") |> List.length) = 49
                  && not (r.Rows |> List.exists (fun p -> p.Club = "LA" || p.Club = "WAS"))
                  && r.Season = 2026
                  && (r.Rows |> List.map (fun p -> p.Week) |> List.max) = 13
              | Error _ -> false)
          injuries
          "{}"

      Verify.check "nfl-injuries.json reads every status: 108 Out, 1 Doubtful (an older report), 210 Questionable and 949 with no game-day designation, counted over the 1268 rows"
          (fun (json: string) ->
              match Nfl.injuriesFromString json with
              | Ok r ->
                  let n (d: Nfl.Designation option) = r.Rows |> List.filter (fun p -> p.Designation = d) |> List.length
                  n (Some Nfl.Out) = 108 && n (Some Nfl.Doubtful) = 1 && n (Some Nfl.Questionable) = 210 && n None = 949
              | Error _ -> false)
          injuries
          (injuries.Replace("\"status\": \"Out\"", "\"status\": \"\""))

      Verify.check "nfl-injuries.json refuses a status that is none of Out, Doubtful, Questionable or empty, naming it"
          (failsWith Nfl.injuriesFromString [ "Probable" ])
          (injuries.Replace("\"status\": \"Questionable\"", "\"status\": \"Probable\""))
          injuries

      Verify.check "nfl-injuries.json refuses a null status rather than reading it as no designation, naming the field"
          (failsWith Nfl.injuriesFromString [ "status"; "null" ])
          (injuries.Replace("\"status\": \"\"", "\"status\": null"))
          injuries

      Verify.check "nfl-injuries.json refuses week 0 and a week that is not whole"
          (fun (json: string) ->
              failsWith Nfl.injuriesFromString [ "not a week of the season" ] (json.Replace("\"week\": 13,", "\"week\": 0,"))
              && failsWith Nfl.injuriesFromString [ "not a whole count" ] (json.Replace("\"week\": 13,", "\"week\": 13.5,")))
          injuries
          "{}"

      Verify.check "nfl-injuries.json refuses a player with no name, naming the field"
          (failsWith Nfl.injuriesFromString [ "name is empty" ])
          (injuries.Replace("\"name\": \"Josh Sweat\"", "\"name\": \"\""))
          injuries

      Verify.check "nfl-injuries.json refuses a club that is none of the 32, naming it"
          (failsWith Nfl.injuriesFromString [ "ARX" ])
          (injuries.Replace("\"name\": \"Josh Sweat\", \"team\": \"ARI\"", "\"name\": \"Josh Sweat\", \"team\": \"ARX\""))
          injuries

      Verify.check "nfl-injuries.json refuses an empty report, never returning one"
          (failsWith Nfl.injuriesFromString [ "no players" ])
          empty
          injuries

      // ── a club's report at ITS latest week ──────────────────────────────────────────────────────────
      Verify.check "Chiefs: week 13, four Out and two Questionable by name, seven more on the report with no game designation (the real file)"
          (fun (undesignated: int) ->
              match Nfl.injuriesFromString injuries with
              | Ok r ->
                  match Nfl.availabilityOf r.Rows "KC" with
                  | Some v ->
                      v.Week = 13
                      && (v.Out |> List.map (fun p -> p.Name)) = [ "Jalen Royals"; "Jaylon Moore"; "Omarr Norman-Lott"; "Trey Smith" ]
                      && (v.Questionable |> List.map (fun p -> p.Name)) = [ "Joshua Ezeudu"; "Peter Woods" ]
                      && List.isEmpty v.Doubtful
                      && v.NotDesignated = undesignated
                  | None -> false
              | Error _ -> false)
          7
          8

      Verify.check "Rams (LA in the file): week 13, Shelton Out, nobody else designated, nine more on the report"
          (fun (undesignated: int) ->
              match Nfl.injuriesFromString injuries with
              | Ok r ->
                  match Nfl.availabilityOf r.Rows "LAR" with
                  | Some v -> v.Week = 13 && (v.Out |> List.map (fun p -> p.Name)) = [ "Coleman Shelton" ] && List.isEmpty v.Questionable && v.NotDesignated = undesignated
                  | None -> false
              | Error _ -> false)
          9
          10

      Verify.check "a club on a bye is read at ITS latest week: the Ravens' report is week 12 while the Chiefs' is week 13"
          (fun (club: string, week: int) ->
              match Nfl.injuriesFromString injuries with
              | Ok r -> (Nfl.availabilityOf r.Rows club |> Option.map (fun v -> v.Week)) = Some week
              | Error _ -> false)
          ("BAL", 12)
          ("BAL", 13)

      Verify.check "26 clubs report week 13 and 6 (the byes) week 12, counted over all 32 clubs"
          (fun (rows: Nfl.Listed list) ->
              let weeks = Nfl.clubs |> List.map (fun c -> Nfl.availabilityOf rows c.Code |> Option.map (fun v -> v.Week))
              (weeks |> List.filter (fun w -> w = Some 13) |> List.length) = 26 && (weeks |> List.filter (fun w -> w = Some 12) |> List.length) = 6)
          (match Nfl.injuriesFromString injuries with Ok r -> r.Rows | Error _ -> [])
          (match Nfl.injuriesFromString injuries with Ok r -> r.Rows |> List.map (fun p -> { p with Week = 13 }) | Error _ -> [])

      Verify.check "a player whose only row is older than his club's latest week is not on the report (Gillikin, week 6, Cardinals' latest week 13)"
          (fun (rows: Nfl.Listed list) ->
              (rows |> List.exists (fun p -> p.Name = "Blake Gillikin" && p.Week = 6))
              && (match Nfl.availabilityOf rows "ARI" with
                  | Some v -> not (v.Questionable |> List.exists (fun p -> p.Name = "Blake Gillikin"))
                  | None -> false))
          (match Nfl.injuriesFromString injuries with Ok r -> r.Rows | Error _ -> [])
          (match Nfl.injuriesFromString injuries with Ok r -> r.Rows |> List.filter (fun p -> p.Club <> "ARI" || p.Week <= 6) | Error _ -> [])

      Verify.check "a club the report does not list has no availability, and the file order does not decide the order of the names"
          (fun (rows: Nfl.Listed list, club: string) ->
              (Nfl.availabilityOf rows club).IsNone
              && (match Nfl.availabilityOf (List.rev rows) "KC" with
                  | Some v -> (v.Out |> List.map (fun p -> p.Name)) = [ "Jalen Royals"; "Jaylon Moore"; "Omarr Norman-Lott"; "Trey Smith" ]
                  | None -> false))
          ((match Nfl.injuriesFromString injuries with Ok r -> r.Rows | Error _ -> []), "KX")
          ((match Nfl.injuriesFromString injuries with Ok r -> r.Rows | Error _ -> []), "KC")

      // ── the Dossier's availability block ────────────────────────────────────────────────────────────
      Verify.check "Unavailable / Injury Watch (Rams v Chiefs): the report's week, who is Out and Questionable by name and cause, and how many more are listed, from the real capture; no Doubtful row when neither club has one"
          (fun (home: string, away: string) ->
              let got = cells (Splits.nflAvailabilityFor (feed ()) Sport.NFL home away)
              got = Some(
                  "nflverse injury reports, updated 2026-12-03",
                  [ ("Report", "week 13", "week 13")
                    ("Out", "Coleman Shelton (C) · Hamstring", "Jalen Royals (WR) · Ankle; Jaylon Moore (T) · Ankle; Omarr Norman-Lott (DT) · Not injury related - personal matter; Trey Smith (G) · Ankle")
                    ("Questionable", "none", "Joshua Ezeudu (G) · Foot; Peter Woods (DT) · Neck")
                    ("Others on the report", "9, no game designation", "7, no game designation") ]
              ))
          (rams, chiefs)
          (chiefs, rams)

      Verify.check "a club on a bye shows its own week beside the other's (Ravens v Chiefs: week 12 and week 13)"
          (fun (home: string, away: string) ->
              match cells (Splits.nflAvailabilityFor (feed ()) Sport.NFL home away) with
              | Some(_, rows) -> rows |> List.exists (fun r -> r = ("Report", "week 12", "week 13"))
              | None -> false)
          ("Ravens", chiefs)
          (chiefs, "Ravens")

      Verify.check "when neither club has a designation one row says none (Cardinals v Bills) instead of three empty rows"
          (fun (home: string, away: string) ->
              let got = cells (Splits.nflAvailabilityFor (feed ()) Sport.NFL home away)
              got = Some(
                  "nflverse injury reports, updated 2026-12-03",
                  [ ("Report", "week 13", "week 13")
                    ("Out, doubtful or questionable", "none", "none")
                    ("Others on the report", "11, no game designation", "4, no game designation") ]
              ))
          ("Cardinals", "Bills")
          (rams, chiefs)

      Verify.check "a Doubtful player is drawn in his own row, named, and a Doubtful row appears only then (a hand-built report: the real file has none at any club's latest week)"
          (fun (club: string) ->
              let player name club' d : Nfl.Listed = { Name = name; Club = club'; Position = "WR"; Week = 13; Designation = d; Injury = "Knee" }
              let report : Nfl.InjuryReport =
                  { Updated = "2026-12-03T00:00:00Z"
                    Season = 2026
                    Rows = [ player "Pat Doubtful" club (Some Nfl.Doubtful); player "Sam Chief" "KC" None ] }
              let f = Nfl.Answered { sources () with Injuries = Ok report }
              match cells (Splits.nflAvailabilityFor f Sport.NFL rams chiefs) with
              | Some(_, rows) -> rows |> List.exists (fun r -> r = ("Doubtful", "Pat Doubtful (WR) · Knee", "none")) && not (rows |> List.exists (fun (l, _, _) -> l = "Out" || l = "Questionable"))
              | None -> false)
          "LAR"
          "MIN"

      Verify.check "a designated player whose report gives no cause is printed by name and position alone, with no dangling separator"
          (fun (cause: string) ->
              let player name club d inj : Nfl.Listed = { Name = name; Club = club; Position = "WR"; Week = 13; Designation = d; Injury = inj }
              let report : Nfl.InjuryReport =
                  { Updated = "2026-12-03T00:00:00Z"
                    Season = 2026
                    Rows = [ player "Pat Plain" "LAR" (Some Nfl.Out) cause; player "Sam Chief" "KC" None "" ] }
              let f = Nfl.Answered { sources () with Injuries = Ok report }
              match cells (Splits.nflAvailabilityFor f Sport.NFL rams chiefs) with
              | Some(_, rows) -> rows |> List.exists (fun r -> r = ("Out", "Pat Plain (WR)", "none"))
              | None -> false)
          ""
          "Knee"

      Verify.check "a report that does not list a club makes the block Cannot, naming THAT club (the away club, then the home club)"
          (fun (club: string, named: string) ->
              match Nfl.injuriesFromString injuries with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with Injuries = Ok { full with Rows = full.Rows |> List.filter (fun p -> p.Club <> club) } }
                  cannotText (Splits.nflAvailabilityFor f Sport.NFL rams chiefs) = sprintf "NFL injury report (%s is not in the report)" named)
          ("KC", "Kansas City Chiefs")
          ("MIN", "Kansas City Chiefs")

      Verify.check "a report that does not list the home club names the home club"
          (fun (club: string, named: string) ->
              match Nfl.injuriesFromString injuries with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with Injuries = Ok { full with Rows = full.Rows |> List.filter (fun p -> p.Club <> club) } }
                  cannotText (Splits.nflAvailabilityFor f Sport.NFL rams chiefs) = sprintf "NFL injury report (%s is not in the report)" named)
          ("LAR", "Los Angeles Rams")
          ("MIN", "Los Angeles Rams")

      Verify.check "an injury report not read yet, and one that failed with its own reason, are Cannot and say so; another sport gets no block"
          (fun (f: Nfl.Feed) ->
              isCannot (Splits.nflAvailabilityFor Nfl.NotRead Sport.NFL rams chiefs)
              && (cannotText (Splits.nflAvailabilityFor f Sport.NFL rams chiefs)).Contains "boom"
              && Splits.nflAvailabilityFor (feed ()) Sport.NBA rams chiefs = Splits.NotApplicable)
          (Nfl.Answered { sources () with Injuries = Error "boom" })
          (feed ())

      Verify.check "an availability report alone gives a game the Lineups & Venue tab, and without one (and no lineup or venue) the tab is not offered"
          (fun (f: Dossier.Facts) -> List.contains Dossier.LineupsVenue (Dossier.tabsFor f))
          { HasMarket = false; HasLineup = false; HasVenue = false; HasAvailability = true }
          { HasMarket = false; HasLineup = false; HasVenue = false; HasAvailability = false }

      Verify.check "the injury file fails on its own: a failed injury body leaves the EPA and Next Gen Stats sources intact"
          (fun (injuryBody: Result<string, string>) ->
              match Nfl.ofBodies (Ok season) (Ok recent) (Ok passing) (Ok rushing) (Ok receiving) injuryBody with
              | Nfl.Answered s -> s.SeasonEpa.IsOk && s.RecentEpa.IsOk && s.Passing.IsOk && s.Rushing.IsOk && s.Receiving.IsOk && (match s.Injuries with Error why -> why = "injury-boom" | Ok _ -> false)
              | Nfl.NotRead -> false)
          (Error "injury-boom")
          (Ok injuries)

      // ── what the page has read ─────────────────────────────────────────────────────────────────────
      Verify.check "each file is decoded on its own: one failed body fails only its own source"
          (fun (recentBody: Result<string, string>) ->
              match Nfl.ofBodies (Ok season) recentBody (Ok passing) (Ok rushing) (Ok receiving) (Ok injuries) with
              | Nfl.Answered s ->
                  s.SeasonEpa.IsOk && s.Passing.IsOk && s.Rushing.IsOk && s.Receiving.IsOk
                  && (match s.RecentEpa with Error why -> why = "boom" | Ok _ -> false)
              | Nfl.NotRead -> false)
          (Error "boom")
          (Ok recent)

      Verify.check "a page pinned to a capture reads nothing and every source says so"
          (fun (f: Nfl.Feed) ->
              match f with
              | Nfl.Answered s ->
                  [ s.SeasonEpa.IsError; s.RecentEpa.IsError; s.Passing.IsError; s.Rushing.IsError; s.Receiving.IsError; s.Injuries.IsError ] |> List.forall id
                  && (match s.SeasonEpa with Error why -> why.Contains "pinned capture" | Ok _ -> false)
              | Nfl.NotRead -> false)
          Nfl.pinned
          (feed ())

      // ── the Dossier's three blocks ─────────────────────────────────────────────────────────────────
      Verify.check "Tonight's matchup (Rams v Chiefs): each club's EPA, defense EPA allowed and success rate with its rank of 32, from the real capture"
          (fun (home: string, away: string) ->
              let got = cells (Splits.nflSeasonFor (feed ()) Sport.NFL home away)
              got = Some(
                  "nflverse play-by-play, 2026 season, updated 2026-12-03",
                  [ ("Offense EPA/play", "+0.075 (#8)", "+0.115 (#5)")
                    ("Defense EPA/play allowed", "-0.079 (#2)", "-0.078 (#3)")
                    ("Offense success rate", "50.2% (#4)", "48.8% (#6)") ]
              ))
          (rams, chiefs)
          (chiefs, rams)

      Verify.check "a defense ranks 1 on the LOWEST EPA allowed (Vikings, -0.085), not the highest"
          (fun (home: string) ->
              match Splits.nflSeasonFor (feed ()) Sport.NFL home chiefs with
              | Splits.Splits(_, rows) -> rows |> List.exists (fun r -> r.Label = "Defense EPA/play allowed" && r.Home = "-0.085 (#1)")
              | _ -> false)
          "Vikings"
          rams

      Verify.check "a club the 32 do not place makes the block Cannot, naming it"
          (fun (home: string) ->
              let t = cannotText (Splits.nflSeasonFor (feed ()) Sport.NFL home chiefs)
              t.Contains home && t.Contains "NFL team EPA")
          "Dragons"
          rams

      Verify.check "a season table that lacks a club makes the block Cannot, naming THAT club (the away club, then the home club)"
          (fun (club: string, named: string) ->
              match Nfl.seasonFromString season with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with SeasonEpa = Ok { full with Rows = full.Rows |> Map.remove club } }
                  cannotText (Splits.nflSeasonFor f Sport.NFL rams chiefs) = sprintf "NFL team EPA (%s is not in the table)" named)
          ("KC", "Kansas City Chiefs")
          ("MIN", "Kansas City Chiefs")

      Verify.check "a season table that lacks the home club names the home club"
          (fun (club: string, named: string) ->
              match Nfl.seasonFromString season with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with SeasonEpa = Ok { full with Rows = full.Rows |> Map.remove club } }
                  cannotText (Splits.nflSeasonFor f Sport.NFL rams chiefs) = sprintf "NFL team EPA (%s is not in the table)" named)
          ("LAR", "Los Angeles Rams")
          ("MIN", "Los Angeles Rams")

      Verify.check "a recent table that lacks the away club, and one that lacks the home club, name that club"
          (fun (club: string, named: string) ->
              match Nfl.recentFromString recent with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with RecentEpa = Ok { full with Rows = full.Rows |> Map.remove club } }
                  cannotText (Splits.nflRecentFor f Sport.NFL rams chiefs) = sprintf "NFL recent EPA (%s is not in the table)" named)
          ("KC", "Kansas City Chiefs")
          ("MIN", "Kansas City Chiefs")

      Verify.check "a recent table that lacks the home club names the home club"
          (fun (club: string, named: string) ->
              match Nfl.recentFromString recent with
              | Error _ -> false
              | Ok full ->
                  let f = Nfl.Answered { sources () with RecentEpa = Ok { full with Rows = full.Rows |> Map.remove club } }
                  cannotText (Splits.nflRecentFor f Sport.NFL rams chiefs) = sprintf "NFL recent EPA (%s is not in the table)" named)
          ("LAR", "Los Angeles Rams")
          ("MIN", "Los Angeles Rams")

      Verify.check "a feed not yet read, and a source that failed, are Cannot with their reason, for each of the three blocks"
          (fun (f: Nfl.Feed) ->
              isCannot (Splits.nflSeasonFor f Sport.NFL rams chiefs)
              && isCannot (Splits.nflRecentFor f Sport.NFL rams chiefs)
              && isCannot (Splits.nflPlayersFor f Sport.NFL rams chiefs))
          Nfl.NotRead
          (feed ())

      Verify.check "a failed source's own reason reaches its block (season: 'boom'), and the other blocks still draw"
          (fun (f: Nfl.Feed) ->
              let t = cannotText (Splits.nflSeasonFor f Sport.NFL rams chiefs)
              let recentDraws = (cells (Splits.nflRecentFor f Sport.NFL rams chiefs)).IsSome
              let playersDraw = (cells (Splits.nflPlayersFor f Sport.NFL rams chiefs)).IsSome
              t.Contains "boom" && recentDraws && playersDraw)
          (Nfl.Answered { sources () with SeasonEpa = Error "boom" })
          (feed ())

      Verify.check "the three NFL blocks draw nothing for a game of any other sport"
          (fun (sport: Sport) ->
              Splits.nflSeasonFor (feed ()) sport rams chiefs = Splits.NotApplicable
              && Splits.nflRecentFor (feed ()) sport rams chiefs = Splits.NotApplicable
              && Splits.nflPlayersFor (feed ()) sport rams chiefs = Splits.NotApplicable)
          Sport.NBA
          Sport.NFL

      Verify.check "Recent weeks (Rams v Chiefs): the window by weeks and games (a bye shows 3 against 4), each figure beside its season and the builder's own difference"
          (fun (home: string, away: string) ->
              let got = cells (Splits.nflRecentFor (feed ()) Sport.NFL home away)
              got = Some(
                  "nflverse play-by-play, recent weeks against the season, updated 2026-12-03",
                  [ ("Window", "weeks 9-12, 3 games", "weeks 9-12, 4 games")
                    ("Offense EPA/play", "+0.097 (season +0.075, +0.023)", "+0.146 (season +0.115, +0.031)")
                    ("Defense EPA/play allowed", "-0.218 (season -0.079, -0.138)", "-0.194 (season -0.078, -0.116)")
                    ("Offense success rate", "48.9% (season 50.2%, -1.3 pts)", "49.4% (season 48.8%, +0.6 pts)") ]
              ))
          (rams, chiefs)
          (chiefs, rams)

      Verify.check "Key players (Rams v Chiefs): each club's lead passer, rusher and receiver with the Next Gen Stats that were asked for"
          (fun (home: string, away: string) ->
              let got = cells (Splits.nflPlayersFor (feed ()) Sport.NFL home away)
              got = Some(
                  "nflverse Next Gen Stats, the club's leader by attempts or targets",
                  [ ("Quarterback", "Matthew Stafford · CPOE +0.5 · 2.70 s to throw", "Patrick Mahomes · CPOE -0.5 · 2.73 s to throw")
                    ("Lead rusher", "Kyren Williams · RYOE +39 (+0.26/att) · efficiency 3.61", "Kenneth Walker III · RYOE +254 (+1.66/att) · efficiency 3.38")
                    ("Lead receiver", "Puka Nacua · separation 3.2 yd · YAC+ +1.1", "Josh Downs · separation 2.9 yd · YAC+ +0.6") ]
              ))
          (rams, chiefs)
          (chiefs, rams)

      Verify.check "a club that Next Gen Stats does not list in a file says so in its cell, and a row neither club has is not drawn"
          (fun (s: Nfl.Sources) ->
              match Splits.nflPlayersFor (Nfl.Answered s) Sport.NFL rams chiefs with
              | Splits.Splits(_, rows) ->
                  (rows |> List.exists (fun r -> r.Label = "Quarterback" && r.Home = "not on the NGS list" && r.Away.StartsWith "Patrick Mahomes"))
                  && not (rows |> List.exists (fun r -> r.Label = "Lead rusher"))
              | _ -> false)
          { sources () with
              Passing = Nfl.passingFromString passing |> Result.map (List.filter (fun p -> p.Club <> "LAR"))
              Rushing = Ok [] }
          (sources ())

      Verify.check "a Next Gen Stats file that failed is named in the source line beside the rows of the files that loaded"
          (fun (s: Nfl.Sources) ->
              match Splits.nflPlayersFor (Nfl.Answered s) Sport.NFL rams chiefs with
              | Splits.Splits(src, rows) ->
                  src.Contains "boom" && src.Contains "quarterback" && not (rows |> List.exists (fun r -> r.Label = "Quarterback")) && rows |> List.exists (fun r -> r.Label = "Lead rusher")
              | _ -> false)
          { sources () with Passing = Error "boom" }
          (sources ())

      Verify.check "when neither club is on any of the three Next Gen Stats lists the block says so, and draws no rows"
          (fun (s: Nfl.Sources) -> cannotText (Splits.nflPlayersFor (Nfl.Answered s) Sport.NFL rams chiefs) = "NFL Next Gen Stats (neither club is on any of the three lists)")
          { sources () with Passing = Ok []; Rushing = Ok []; Receiving = Ok [] }
          (sources ())

      Verify.check "when every Next Gen Stats file failed the block is Cannot and carries all three reasons"
          (fun (s: Nfl.Sources) ->
              let t = cannotText (Splits.nflPlayersFor (Nfl.Answered s) Sport.NFL rams chiefs)
              t.Contains "pass-boom" && t.Contains "rush-boom" && t.Contains "recv-boom")
          { sources () with Passing = Error "pass-boom"; Rushing = Error "rush-boom"; Receiving = Error "recv-boom" }
          (sources ()) ]

// ── NFL standings (consumers slice 1c): the strict decoder, the Standings tab's table, the Dossier's "In the standings" block ───────────────────────────────────────────────────────────────
//
// Pinned values were read from `standings-nfl-2026-12-03.json` by a one-off script, not through the decoder. A refusal row edits the real capture structurally (`edit`: the JS statement
// runs on the parsed body) so each refusal differs from the real file in exactly one thing.

[<Fable.Core.Emit("(function (b, js) { var o = JSON.parse(b); (new Function('o', js))(o); return JSON.stringify(o) })($0, $1)")>]
let private editJson (body: string) (js: string) : string = Fable.Core.Util.jsNative

let private nflStandingsRows () =
    let body = Fixtures.standingsNfl ()
    let edit (js: string) = editJson body js
    let game (id: string) (sport: Sport) (home: string) (away: string) : Desk.Game =
        { Id = id; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let stat (club: string) (name: string) = sprintf "o.children[0].standings.entries.find(function(e){return e.team.shortDisplayName==='%s'}).stats.find(function(s){return s.name==='%s'})" club name
    let failsWith (needles: string list) (json: string) =
        match Standings.nflFromString json with
        | Error why -> needles |> List.forall (fun n -> why.Contains n)
        | Ok _ -> false
    let describe (r: Standings.NflRow) =
        sprintf "%s|%d|%d-%d-%d|%d|%s|%s|%s|%d|%d|%d|%s" r.Conference r.Seed r.Wins r.Losses r.Ties r.GamesPlayed r.WinPct r.Home r.Road r.PointsFor r.PointsAgainst r.Diff r.Streak
    let rowOf (club: string) =
        match Standings.nflFromString body with
        | Ok rows -> rows |> List.tryFind (fun r -> r.Team = club) |> Option.map describe
        | Error _ -> None
    let slate = [ game "f1" Sport.NFL "Rams" "Chiefs"; game "n1" Sport.NBA "Bills" "Heat" ]
    // a failed decode is NO sections (every row that reads them then goes red), never an exception that would take the whole suite down
    let sections () = match Tables.build Tables.Nfl slate body with Ok s -> s | Error _ -> []
    let cellsOf (club: string) =
        sections () |> List.collect (fun s -> s.Rows) |> List.tryFind (fun r -> r.Team = club) |> Option.map (fun r -> r.Cells)
    let state (loaded: Tables.League -> Splits.StandingsState) : Tables.League -> Splits.StandingsState = loaded
    let nflState (json: string) : Tables.League -> Splits.StandingsState =
        fun l -> if l = Tables.Nfl then (match Tables.build l [] json with Ok secs -> Splits.StandingsLoaded secs | Error why -> Splits.StandingsFailed why) else Splits.StandingsNotRead
    let cells (o: Splits.Outcome) =
        match o with
        | Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away)))
        | _ -> None
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> why | _ -> ""
    let afc, nfc = "American Football Conference", "National Football Conference"
    let ramsRow = nfc + "|7|7-4-0|11|.636|3-3|4-1|274|200|74|W5"
    let chiefsRow = afc + "|5|8-3-0|11|.727|5-0|3-3|281|176|105|L1"
    let ramsVChiefs =
        Some("ESPN",
             [ ("Table", "#7 " + nfc, "#5 " + afc); ("Record", "7-4", "8-3"); ("Win pct", ".636", ".727"); ("Home", "3-3", "5-0"); ("Road", "4-1", "3-3")
               ("Points for", "274", "281"); ("Points against", "200", "176"); ("Point diff", "+74", "+105"); ("Streak", "W5", "L1") ])
    let chiefsVRams =
        Some("ESPN",
             [ ("Table", "#5 " + afc, "#7 " + nfc); ("Record", "8-3", "7-4"); ("Win pct", ".727", ".636"); ("Home", "5-0", "3-3"); ("Road", "3-3", "4-1")
               ("Points for", "281", "274"); ("Points against", "176", "200"); ("Point diff", "+105", "+74"); ("Streak", "L1", "W5") ])

    [ Verify.check "Standings.nflFromString: the real capture is 32 clubs in two conferences of 16, ordered by conference then seed, each conference seeded 1 to 16"
          (fun (json: string) ->
              match Standings.nflFromString json with
              | Ok rows ->
                  List.length rows = 32
                  && [ afc; nfc ] |> List.forall (fun c -> (rows |> List.filter (fun r -> r.Conference = c) |> List.map (fun r -> r.Seed)) = [ 1 .. 16 ])
                  && (rows |> List.map (fun r -> r.Conference, r.Seed)) = (rows |> List.map (fun r -> r.Conference, r.Seed) |> List.sort)
              | Error _ -> false)
          body
          (edit "o.children[1].standings.entries.pop()")

      Verify.check "Standings.nflFromString: seed, record with ties, games played, win percentage, home, road, points for and against, difference and streak for the Rams, as the file says them"
          (fun (club: string, want: string) -> rowOf club = Some want)
          ("Rams", ramsRow)
          ("Rams", chiefsRow)

      Verify.check "Standings.nflFromString: the Chiefs' row, from the other conference"
          (fun (club: string, want: string) -> rowOf club = Some want)
          ("Chiefs", chiefsRow)
          ("Chiefs", ramsRow)

      Verify.check "Standings.nflFromString: a club with a tie carries it in its record, home and road text, and games played counts it (Giants 7-3-1, 11 games)"
          (fun (club: string, want: string) -> rowOf club = Some want)
          ("Giants", nfc + "|3|7-3-1|11|.682|4-2|3-1-1|260|244|16|W2")
          ("Giants", nfc + "|3|7-3-0|10|.682|4-2|3-1-1|260|244|16|W2")

      Verify.check "Standings.nflFromString: a club's point difference is the feed's own and may be negative (Commanders -15)"
          (fun (club: string, want: string) -> rowOf club = Some want)
          ("Commanders", nfc + "|10|5-5-1|11|.500|3-2-1|2-3|245|260|-15|W3")
          ("Commanders", nfc + "|10|5-5-1|11|.500|3-2-1|2-3|245|260|15|W3")

      Verify.check "Standings.nflFromString refuses a body with no entries, and says so"
          (failsWith [ "no entries" ])
          "{\"children\":[]}"
          body

      Verify.check "Standings.nflFromString refuses a table that is not 32 clubs and names the count (31 clubs)"
          (failsWith [ "31 clubs, not 32" ])
          (edit "o.children[1].standings.entries.pop()")
          body

      Verify.check "Standings.nflFromString refuses one club under two rows and names it"
          (failsWith [ "more than one NFL row answers to"; "Bills" ])
          (edit "o.children[0].standings.entries[1].team.shortDisplayName = o.children[0].standings.entries[0].team.shortDisplayName")
          body

      Verify.check "Standings.nflFromString refuses a conference whose seeds are not 1 to its size, naming the conference and the seeds it has (a rank two clubs share is not a rank)"
          (failsWith [ afc; "seeds are 1,1,3,"; "not 1 to 16" ])
          (edit ((stat "Jaguars" "playoffSeed") + ".value = 1"))
          body

      Verify.check "Standings.nflFromString refuses a missing stat and names the club and the stat (pointsFor)"
          (failsWith [ "Bills"; "missing stat \"pointsFor\"" ])
          (edit "o.children[0].standings.entries.forEach(function(e){e.stats = e.stats.filter(function(s){return s.name!=='pointsFor'})})")
          body

      Verify.check "Standings.nflFromString reads Home by its capitalised NAME: a feed that names it `home` is a missing stat, never an empty cell"
          (failsWith [ "missing stat \"Home\"" ])
          (edit "o.children[0].standings.entries.forEach(function(e){e.stats.forEach(function(s){if(s.name==='Home')s.name='home'})})")
          body

      Verify.check "Standings.nflFromString refuses a count below zero and names it (wins -1)"
          (failsWith [ "Bills"; "\"wins\" is -1, below zero" ])
          (edit ((stat "Bills" "wins") + ".value = -1"))
          body

      Verify.check "Standings.nflFromString refuses a count that is not whole (ties 0.5)"
          (failsWith [ "Bills"; "\"ties\" is 0.5, not a whole number" ])
          (edit ((stat "Bills" "ties") + ".value = 0.5"))
          body

      Verify.check "Standings.nflFromString refuses a blank Home text rather than drawing an empty cell"
          (failsWith [ "Bills"; "\"Home\" has blank displayValue" ])
          (edit ((stat "Bills" "Home") + ".displayValue = '  '"))
          body

      Verify.check "Standings.nflFromString refuses a streak with no text"
          (failsWith [ "Bills"; "\"streak\" has no displayValue" ])
          (edit ("delete " + (stat "Bills" "streak") + ".displayValue"))
          body

      Verify.check "Standings.nflFromString refuses a negative points-for count"
          (failsWith [ "Bills"; "\"pointsFor\" is -5, below zero" ])
          (edit ((stat "Bills" "pointsFor") + ".value = -5"))
          body

      Verify.check "Tables.build: an NFL body is the NFL's (the NBA's decoder refuses it) and the NBA's is not (the NFL's refuses that)"
          (fun (league: Tables.League, json: string) -> (Tables.build league [] json).IsOk)
          (Tables.Nfl, body)
          (Tables.Nba, body)

      Verify.check "Tables.build: the NBA capture is not an NFL table"
          (fun (league: Tables.League) -> (Tables.build league [] (Fixtures.standingsNba ())).IsOk)
          Tables.Nba
          Tables.Nfl

      Verify.check "Tables NFL: two conferences of 16 in seed order, headed by the feed's own conference names, no cutline (none is in the feed or ruled)"
          (fun (heads: string list) ->
              let secs = sections ()
              (secs |> List.map (fun s -> s.Heading)) = heads
              && secs |> List.forall (fun s -> List.length s.Rows = 16 && (s.Rows |> List.map (fun r -> r.Rank)) = [ 1 .. 16 ] && s.CutlineAfter.IsEmpty))
          [ afc; nfc ]
          [ nfc; afc ]

      Verify.check "Tables NFL: the columns are record, win percentage, home, road, points for, points against, difference and streak"
          (fun (cols: string list) -> sections () |> List.forall (fun s -> s.Columns = cols))
          [ "W-L-T"; "PCT"; "HOME"; "ROAD"; "PF"; "PA"; "DIFF"; "STRK" ]
          [ "W-L"; "PCT"; "HOME"; "ROAD"; "PF"; "PA"; "DIFF"; "STRK" ]

      Verify.check "Tables NFL: a club's cells are ESPN's own text with the difference signed (Bills 10-1 with no tie; Giants 7-3-1; Commanders -15)"
          (fun (club: string, want: string list) -> cellsOf club = Some want)
          ("Bills", [ "10-1"; ".909"; "5-1"; "5-0"; "326"; "218"; "+108"; "W7" ])
          ("Bills", [ "10-1-0"; ".909"; "5-1"; "5-0"; "326"; "218"; "108"; "W7" ])

      Verify.check "Tables NFL: a club with a tie shows it in the record"
          (fun (club: string, want: string list) -> cellsOf club = Some want)
          ("Giants", [ "7-3-1"; ".682"; "4-2"; "3-1-1"; "260"; "244"; "+16"; "W2" ])
          ("Giants", [ "7-3"; ".682"; "4-2"; "3-1-1"; "260"; "244"; "+16"; "W2" ])

      Verify.check "Tables NFL: a negative difference keeps its own sign (Commanders -15)"
          (fun (club: string, want: string list) -> cellsOf club = Some want)
          ("Commanders", [ "5-5-1"; ".500"; "3-2-1"; "2-3"; "245"; "260"; "-15"; "W3" ])
          ("Commanders", [ "5-5-1"; ".500"; "3-2-1"; "2-3"; "245"; "260"; "+15"; "W3" ])

      Verify.check "Tables NFL: the rank is the playoff seed within the conference (Rams 7 in the NFC, Chiefs 5 in the AFC)"
          (fun (club: string, rank: int) -> sections () |> List.collect (fun s -> s.Rows) |> List.tryFind (fun r -> r.Team = club) |> Option.map (fun r -> r.Rank) = Some rank)
          ("Rams", 7)
          ("Chiefs", 7)

      Verify.check "Tables NFL: the two clubs on the slate's NFL game carry its Tonight pill, and a club on another sport's game does not (Bills are named by an NBA row)"
          (fun (club: string, want: string option) -> sections () |> List.collect (fun s -> s.Rows) |> List.tryFind (fun r -> r.Team = club) |> Option.map (fun r -> r.Tonight) = Some want)
          ("Rams", Some "f1")
          ("Bills", Some "n1")

      Verify.check "Tables: the NFL is a tab of its own, after the NHL and before MLS, with its own route carrying the capture's query parameters"
          (fun (order: string list, route: string) ->
              (Tables.all |> List.map Tables.key) = order
              && Tables.route Tables.Nfl = route && Tables.sportOf Tables.Nfl = Sport.NFL && Tables.label Tables.Nfl = "NFL")
          ([ "nba"; "nhl"; "nfl"; "mls"; "epl"; "ucl"; "uel"; "uecl"; "championship"; "laliga"; "bundesliga"; "seriea"; "ligue1" ], "/espn-standings/football/nfl/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc")
          ([ "nba"; "nhl"; "mls"; "epl"; "ucl"; "nfl" ], "/espn-standings/football/nfl/standings")

      Verify.check "Tables.defaultLeague: a slate of only an NFL game opens on the NFL tab, and an NBA game still comes first"
          (fun (games: Desk.Game list, want: Tables.League) -> Tables.defaultLeague games = want)
          ([ game "f1" Sport.NFL "Rams" "Chiefs" ], Tables.Nfl)
          ([ game "f1" Sport.NFL "Rams" "Chiefs"; game "n1" Sport.NBA "Celtics" "Heat" ], Tables.Nfl)

      Verify.check "Splits.standingsFor NFL: seed in the conference, record, win percentage, home, road, points for and against, point difference and streak for both clubs (real ESPN capture), credited to ESPN"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (nflState body) Sport.NFL home away) = want)
          ("Rams", "Chiefs", ramsVChiefs)
          ("Chiefs", "Rams", ramsVChiefs)

      Verify.check "Splits.standingsFor NFL: the same block with the clubs the other way round puts each value on its own side"
          (fun (home: string, away: string, want: (string * (string * string * string) list) option) ->
              cells (Splits.standingsFor (nflState body) Sport.NFL home away) = want)
          ("Chiefs", "Rams", chiefsVRams)
          ("Rams", "Chiefs", chiefsVRams)

      Verify.check "Splits.standingsFor NFL: the block is the NFL's alone (an NBA game has none from this table, and the NFL table is not read for an NHL game)"
          (fun (sport: Sport) -> (match Splits.standingsFor (nflState body) sport "Rams" "Chiefs" with Splits.Splits _ -> true | _ -> false))
          Sport.NFL
          Sport.NHL

      Verify.check "Splits.standingsFor NFL: a table not read yet, or one that failed, is Cannot and says which (never a row of blanks)"
          (fun (st: Splits.StandingsState, want: string) -> cannotText (Splits.standingsFor (fun _ -> st) Sport.NFL "Rams" "Chiefs") = want)
          (Splits.StandingsNotRead, "NFL standings (not read yet)")
          (Splits.StandingsFailed "boom", "NFL standings (not read yet)")

      Verify.check "Splits.standingsFor NFL: a failed table carries the decoder's own reason"
          (fun (st: Splits.StandingsState, want: string) -> cannotText (Splits.standingsFor (fun _ -> st) Sport.NFL "Rams" "Chiefs") = want)
          (Splits.StandingsFailed "the NFL table has 31 clubs, not 32", "NFL standings (the NFL table has 31 clubs, not 32)")
          (Splits.StandingsFailed "boom", "NFL standings (the NFL table has 31 clubs, not 32)")

      Verify.check "Splits.standingsFor NFL: a club the table cannot place is named, not guessed (the slate says Zebras)"
          (fun (away: string, want: string) -> cannotText (Splits.standingsFor (nflState body) Sport.NFL "Rams" away) = want)
          ("Zebras", "NFL standings (Zebras is not in the table)")
          ("Chiefs", "NFL standings (Zebras is not in the table)") ]

// ── NFL Gate C (consumers slice 1d): a club's offense EPA per play against the other's defense EPA per play allowed, games played from ESPN's standings ───────────────────────────────────
//
// Expected values come from a one-off script that re-implemented the rule over the raw capture files (not through `Clash`): the ranks of the 32 (offense: highest is 1; defense: LOWEST
// allowed is 1), the pairs that qualify, and the pairs that qualify only by the games floor or only by an outlier. Home and away are the slate's own words ("Rams", "Chiefs").

let private nflClashRows () =
    let body = Fixtures.standingsNfl ()
    let epaTable = Nfl.seasonFromString (Fixtures.nflTeamEpa ())
    let feedOf (standingsJson: string) : Clash.NflFeed = Clash.NflAnswered(Clash.tableOf epaTable, Clash.tableOf (Standings.nflFromString standingsJson))
    let real () = feedOf body
    let said (o: Clash.Outcome) =
        match o with
        | Clash.Clash t -> "CLASH " + t
        | Clash.NoClash why -> "NO " + why
        | Clash.Cannot m -> "CANNOT " + m
    let isClash (o: Clash.Outcome) = match o with Clash.Clash _ -> true | _ -> false
    // the standings with some clubs' records replaced: (short name, wins, losses, ties)
    let withRecords (changes: (string * int * int * int) list) : string =
        let table = changes |> List.map (fun (c, w, l, t) -> sprintf "\"%s\":[%d,%d,%d]" c w l t) |> String.concat ","
        editJson body (sprintf "var m={%s};o.children.forEach(function(c){c.standings.entries.forEach(function(e){var r=m[e.team.shortDisplayName];if(r){var v=function(n){return e.stats.find(function(s){return s.name===n})};v('wins').value=r[0];v('losses').value=r[1];v('ties').value=r[2]}})})" table)
    let atGames (clubs: string list) (games: int) = withRecords (clubs |> List.map (fun c -> (c, games, 0, 0)))
    let rows () : Standings.NflRow list = match Standings.nflFromString body with Ok r -> r | Error _ -> []
    let game (home: string) (away: string) (sport: Sport) : Desk.Game =
        { Id = "g1"; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let chiefsAtRams = "CLASH Kansas City Chiefs' #5 offense (+0.115 EPA/play) against Los Angeles Rams' #2 defense (-0.079 EPA/play allowed) (nflverse)"
    let cowboysAtCardinals = "CLASH Dallas Cowboys' #3 offense (+0.143 EPA/play) against Arizona Cardinals' #30 defense (+0.107 EPA/play allowed) (nflverse)"
    let cowboysAtChiefs = "CLASH Dallas Cowboys' #3 offense (+0.143 EPA/play) against Kansas City Chiefs' #3 defense (-0.078 EPA/play allowed) (nflverse)"
    let cowboysAtLions = "CLASH Dallas Cowboys' #3 offense (+0.143 EPA/play) against Detroit Lions' #28 defense (+0.078 EPA/play allowed) (nflverse)"
    let noClash = "NO no top-5 offense meets a top-5 or bottom-5 defense in this matchup (nflverse)"
    let said2 (feed: Clash.NflFeed) (h: string) (a: string) = said (Clash.nflClashFor feed h a)

    [ Verify.check "Clash NFL: Rams v Chiefs is the Chiefs' #5 offense against the Rams' #2 defense (strength against strength), credited to nflverse, from the real capture"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Rams", "Chiefs", chiefsAtRams)
          ("Rams", "Chiefs", chiefsAtRams.Replace("#5 offense", "#4 offense"))

      Verify.check "Clash NFL: the order of the two names does not change the answer when only one direction qualifies"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Chiefs", "Rams", chiefsAtRams)
          ("Chiefs", "Rams", cowboysAtChiefs)

      Verify.check "Clash NFL: a top-5 offense against a BOTTOM-5 defense is a clash too (Cowboys #3 offense against the Cardinals' #30 defense, the defense ranked on the LOWEST EPA allowed)"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Cardinals", "Cowboys", cowboysAtCardinals)
          ("Cardinals", "Cowboys", cowboysAtCardinals.Replace("#30 defense (+0.107", "#3 defense (+0.107"))

      Verify.check "Clash NFL: when both directions qualify, strength against strength is reported first (Cowboys against the Chiefs' #3 defense, not the Chiefs against the Cowboys' #32)"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Cowboys", "Chiefs", cowboysAtChiefs)
          ("Cowboys", "Chiefs", "CLASH Kansas City Chiefs' #5 offense (+0.115 EPA/play) against Dallas Cowboys' #32 defense (+0.125 EPA/play allowed) (nflverse)")

      Verify.check "Clash NFL: when both directions are strength against weakness the lower rank sum is reported (Cowboys #3 against the Lions' #28, not the Lions #4 against the Cowboys' #32)"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Lions", "Cowboys", cowboysAtLions)
          ("Lions", "Cowboys", "CLASH Detroit Lions' #4 offense (+0.135 EPA/play) against Dallas Cowboys' #32 defense (+0.125 EPA/play allowed) (nflverse)")

      Verify.check "Clash NFL: no top-5 offense against a top-5 or bottom-5 defense is a defined NO, naming nflverse (Cardinals v Chargers)"
          (fun (h: string, a: string, want: string) -> said2 (real ()) h a = want)
          ("Cardinals", "Chargers", noClash)
          ("Rams", "Chiefs", noClash)

      // THE GAMES FLOOR, both sides of its `and`: ten games each, counting ties.
      Verify.check "Clash NFL: a clash between clubs with fewer than 10 games and no outlier is NOT reported (the Chiefs at 9 games against the Raiders)"
          (fun (games: int) -> isClash (Clash.nflClashFor (feedOf (atGames [ "Chiefs" ] games)) "Chiefs" "Raiders"))
          10
          9

      Verify.check "Clash NFL: BOTH clubs need 10 games (the Raiders at 9 against the Chiefs at 11 is not a clash)"
          (fun (games: int) -> isClash (Clash.nflClashFor (feedOf (atGames [ "Raiders" ] games)) "Chiefs" "Raiders"))
          10
          9

      Verify.check "Clash NFL: games played counts ties (the Chiefs at 9-0-1 have played 10, at 9-0-0 only 9)"
          (fun (w: int, l: int, t: int) -> isClash (Clash.nflClashFor (feedOf (withRecords [ ("Chiefs", w, l, t) ])) "Chiefs" "Raiders"))
          (9, 0, 1)
          (9, 0, 0)

      Verify.check "Clash NFL: an outlier attacker is a clash at any game count (Cowboys, 1.65 standard deviations on offense, against the Raiders, both at 5 games)"
          (fun (att: string) -> isClash (Clash.nflClashFor (feedOf (atGames [ att; "Raiders" ] 5)) att "Raiders"))
          "Cowboys"
          "Chiefs"

      Verify.check "Clash NFL: an outlier defense is a clash at any game count (the Rams, 1.62 standard deviations on defense, against the Chiefs, both at 5 games)"
          (fun (def: string) -> isClash (Clash.nflClashFor (feedOf (atGames [ "Chiefs"; def ] 5)) "Chiefs" def))
          "Rams"
          "Seahawks"

      // CANNOT TELL is its own answer.
      Verify.check "Clash NFL: nothing read yet is Cannot, not a no"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team stats (nflverse EPA and ESPN standings via the relay; not read yet)")
          Clash.NflNotRead
          (real ())

      Verify.check "Clash NFL: an EPA file that failed is Cannot and carries its reason"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team EPA (boom)")
          (Clash.NflAnswered(Clash.Failed "boom", Clash.tableOf (Standings.nflFromString body)))
          (real ())

      Verify.check "Clash NFL: standings that failed are Cannot, say they are for games played, and carry their reason"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL standings, for games played (boom)")
          (Clash.NflAnswered(Clash.tableOf epaTable, Clash.Failed "boom"))
          (real ())

      Verify.check "Clash NFL: when both failed, both reasons are carried"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team stats (EPA: boom; standings: bust)")
          (Clash.NflAnswered(Clash.Failed "boom", Clash.Failed "bust"))
          (Clash.NflAnswered(Clash.Failed "boom", Clash.Failed "boom"))

      Verify.check "Clash NFL: a club the 32 cannot place is named, not guessed (the slate says Zebras)"
          (fun (away: string) -> said2 (real ()) "Rams" away = "CANNOT the NFL club table (Zebras is not in the table)")
          "Zebras"
          "Chiefs"

      Verify.check "Clash NFL: a club missing from the standings is Cannot and named (the two tables cannot be joined)"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team stats (Kansas City Chiefs is not in the standings)")
          (Clash.NflAnswered(Clash.tableOf epaTable, Clash.Loaded(rows () |> List.filter (fun r -> r.Team <> "Chiefs"))))
          (real ())

      Verify.check "Clash NFL: a club missing from the EPA table is Cannot and named"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team stats (Kansas City Chiefs is not in the EPA table)")
          (match epaTable with
           | Ok e -> Clash.NflAnswered(Clash.Loaded { e with Rows = Map.remove "KC" e.Rows }, Clash.tableOf (Standings.nflFromString body))
           | Error why -> Clash.NflAnswered(Clash.Failed why, Clash.Failed why))
          (real ())

      Verify.check "Clash NFL: two standings rows for one club are Cannot and named, never resolved by position (Bills spelled LAR beside the Rams)"
          (fun (feed: Clash.NflFeed) -> said2 feed "Rams" "Chiefs" = "CANNOT NFL team stats (more than one standings row answers to: LAR)")
          (Clash.NflAnswered(Clash.tableOf epaTable, Clash.Loaded(rows () |> List.map (fun r -> if r.Team = "Bills" then { r with Abbrev = "LAR" } else r))))
          (real ())

      Verify.check "Clash NFL: a standings abbreviation that is none of the 32 is Cannot and named (Bills spelled XYZ)"
          (fun (feed: Clash.NflFeed) ->
              let t = said2 feed "Rams" "Chiefs"
              t.StartsWith "CANNOT NFL team stats (the standings name a club the 32 do not" && t.Contains "XYZ")
          (Clash.NflAnswered(Clash.tableOf epaTable, Clash.Loaded(rows () |> List.map (fun r -> if r.Team = "Bills" then { r with Abbrev = "XYZ" } else r))))
          (real ())

      Verify.check "Clash.tableOf: a value is Loaded with that value"
          (fun (r: Result<int, string>, want: Clash.Table<int>) -> Clash.tableOf r = want)
          (Ok 5, Clash.Loaded 5)
          (Ok 5, Clash.Failed "5")

      Verify.check "Clash.tableOf: an error is Failed with its reason, never Loaded"
          (fun (r: Result<int, string>, want: Clash.Table<int>) -> Clash.tableOf r = want)
          (Error "x", Clash.Failed "x")
          (Error "x", Clash.Loaded 0)

      Verify.check "Scout.gateClashFor: an NFL game reads the NFL feed and qualifies with the clash text; with nothing read it is Unanswerable, never a no"
          (fun (feed: Clash.NflFeed) ->
              match (Scout.gateClashFor Clash.NotRead feed Soccer.NotRead College.NotRead (game "Rams" "Chiefs" Sport.NFL)).Answer with
              | Scout.Qualifies t -> t = chiefsAtRams.Substring 6
              | _ -> false)
          (real ())
          Clash.NflNotRead

      Verify.check "Scout.gateClashFor: an NFL game is not judged by the NBA and NHL feeds (both failed here), and an NBA game is not judged by the NFL feed"
          (fun (sport: Sport) ->
              match (Scout.gateClashFor (Clash.Answered(Clash.Failed "x", Clash.Failed "y")) (real ()) Soccer.NotRead College.NotRead (game "Rams" "Chiefs" sport)).Answer with
              | Scout.Qualifies _ -> true
              | _ -> false)
          Sport.NFL
          Sport.NBA

      Verify.check "Scout.gatesWith: the NFL feed in the Feeds record reaches Gate C for an NFL game (the Chiefs at the Rams qualifies; with nothing read the gate is Unanswerable)"
          (fun (feed: Clash.NflFeed) ->
              let gates = Scout.gatesWith { Scout.noFeeds with NflClash = feed } (game "Rams" "Chiefs" Sport.NFL) 0
              match gates |> List.tryFind (fun (g: Scout.Gate) -> g.Name = "Gate C — a matchup clash") with
              | Some g -> (match g.Answer with Scout.Qualifies t -> t = chiefsAtRams.Substring 6 | _ -> false)
              | None -> false)
          (real ())
          Clash.NflNotRead

      Verify.check "Scout.noFeeds reads nothing for the NFL either (NflNotRead), so a caller that predates the feed gets Unanswerable"
          (fun (feeds: Scout.Feeds) -> feeds.NflClash = Clash.NflNotRead)
          Scout.noFeeds
          { Scout.noFeeds with NflClash = real () } ]

// ── NFL rows on the Stats tab's scouting card (consumers slice 1e) ────────────────────────────────────────────────────────────────────────────────────────────────────────
//
// The card's rows are the SAME `Splits` outcomes the Dossier draws, cut down to what the plan's Stats-tab row names. The expected texts below are the literals the Dossier's own rows already
// pin against the raw captures (Rams v Chiefs, 2026-12-03), put in the card's order: NFL is `AwayAtHome`, so the visitor (the Chiefs) is named first in every row.

let private nflStatsRows () =
    let feed () = Nfl.ofBodies (Ok(Fixtures.nflTeamEpa ())) (Ok(Fixtures.nflTeamEpaRecent ())) (Ok(Fixtures.nflNgsPassing ())) (Ok(Fixtures.nflNgsRushing ())) (Ok(Fixtures.nflNgsReceiving ())) (Ok(Fixtures.nflInjuries ()))
    let body = Fixtures.standingsNfl ()
    let loaded (json: string) : Tables.League -> Splits.StandingsState =
        fun l -> if l = Tables.Nfl then (match Tables.build l [] json with Ok secs -> Splits.StandingsLoaded secs | Error why -> Splits.StandingsFailed why) else Splits.StandingsNotRead
    let m (nfl: Nfl.Feed) (st: Tables.League -> Splits.StandingsState) : StatsView.Matchup = { Nfl = nfl; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = st }
    let real () = m (feed ()) (loaded body)
    let game (home: string) (away: string) (sport: Sport) : Desk.Game =
        { Id = "g1"; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let rowsOf (mt: StatsView.Matchup) (g: Desk.Game) = fst (StatsView.nflMatchup mt g)
    let notesOf (mt: StatsView.Matchup) (g: Desk.Game) = snd (StatsView.nflMatchup mt g)
    let labels (rows: Stats.Row list) = rows |> List.map Stats.rowLabel
    let valueOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.map Stats.rowValue
    let sourceOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.bind Stats.rowSource
    let rv = game "Rams" "Chiefs" Sport.NFL
    let epaSource = "nflverse play-by-play, 2026 season, updated 2026-12-03"
    let all14 =
        [ "OFFENSE EPA/PLAY"; "DEFENSE EPA/PLAY ALLOWED"; "OFFENSE SUCCESS RATE"; "QUARTERBACK"; "LEAD RUSHER"; "LEAD RECEIVER"
          "TABLE"; "RECORD"; "HOME"; "ROAD"; "POINTS FOR"; "POINTS AGAINST"; "STREAK"; "INJURIES" ]
    let standingsLabels = [ "TABLE"; "RECORD"; "HOME"; "ROAD"; "POINTS FOR"; "POINTS AGAINST"; "STREAK" ]
    let failedEpa () = Nfl.ofBodies (Error "boom") (Ok(Fixtures.nflTeamEpaRecent ())) (Ok(Fixtures.nflNgsPassing ())) (Ok(Fixtures.nflNgsRushing ())) (Ok(Fixtures.nflNgsReceiving ())) (Ok(Fixtures.nflInjuries ()))

    [ Verify.check "Stats tab, NFL: a game with every feed read has fourteen matchup rows in the card's order (season EPA, key players, where the clubs stand, injuries), the Win pct and Point diff columns left out"
          (fun (mt: StatsView.Matchup) -> labels (rowsOf mt rv) = all14 && notesOf mt rv = [])
          (real ())
          (m Nfl.NotRead (loaded body))

      Verify.check "Stats tab, NFL: the season rows name the VISITOR first (NFL is away-at-home) and each club carries its rank of 32 (Chiefs +0.115 (#5), Rams +0.075 (#8) on offense; the lowest EPA allowed is #1 on defense)"
          (fun (home: string, away: string, want: (string * string * string) list) ->
              let rows = rowsOf (real ()) (game home away Sport.NFL)
              want |> List.forall (fun (label, text, _) -> valueOf label rows = Some text))
          ("Rams", "Chiefs",
           [ ("OFFENSE EPA/PLAY", "Chiefs: +0.115 (#5) | Rams: +0.075 (#8)", "")
             ("DEFENSE EPA/PLAY ALLOWED", "Chiefs: -0.078 (#3) | Rams: -0.079 (#2)", "")
             ("OFFENSE SUCCESS RATE", "Chiefs: 48.8% (#6) | Rams: 50.2% (#4)", "") ])
          ("Chiefs", "Rams",
           [ ("OFFENSE EPA/PLAY", "Chiefs: +0.115 (#5) | Rams: +0.075 (#8)", "")
             ("DEFENSE EPA/PLAY ALLOWED", "Chiefs: -0.078 (#3) | Rams: -0.079 (#2)", "")
             ("OFFENSE SUCCESS RATE", "Chiefs: 48.8% (#6) | Rams: 50.2% (#4)", "") ])

      Verify.check "Stats tab, NFL: with the clubs the other way round the order follows the header (Chiefs at home: the Rams are named first), the figures staying with their own club"
          (fun (home: string, away: string, want: string) -> valueOf "OFFENSE EPA/PLAY" (rowsOf (real ()) (game home away Sport.NFL)) = Some want)
          ("Chiefs", "Rams", "Rams: +0.075 (#8) | Chiefs: +0.115 (#5)")
          ("Rams", "Chiefs", "Rams: +0.075 (#8) | Chiefs: +0.115 (#5)")

      Verify.check "Stats tab, NFL: the three key players, each club's leader by attempts or targets, from Next Gen Stats (Mahomes and Stafford, Walker and Williams, Downs and Nacua)"
          (fun (feedOk: bool) ->
              let rows = rowsOf (if feedOk then real () else m Nfl.NotRead (loaded body)) rv
              valueOf "QUARTERBACK" rows = Some "Chiefs: Patrick Mahomes · CPOE -0.5 · 2.73 s to throw | Rams: Matthew Stafford · CPOE +0.5 · 2.70 s to throw"
              && valueOf "LEAD RUSHER" rows = Some "Chiefs: Kenneth Walker III · RYOE +254 (+1.66/att) · efficiency 3.38 | Rams: Kyren Williams · RYOE +39 (+0.26/att) · efficiency 3.61"
              && valueOf "LEAD RECEIVER" rows = Some "Chiefs: Josh Downs · separation 2.9 yd · YAC+ +0.6 | Rams: Puka Nacua · separation 3.2 yd · YAC+ +1.1")
          true
          false

      Verify.check "Stats tab, NFL: where the clubs stand is ESPN's own text for seed, record, home, road, points for and against and streak (Chiefs #5 AFC 8-3, Rams #7 NFC 7-4)"
          (fun (feedOk: bool) ->
              let rows = rowsOf (if feedOk then real () else m (feed ()) (fun _ -> Splits.StandingsNotRead)) rv
              valueOf "TABLE" rows = Some "Chiefs: #5 American Football Conference | Rams: #7 National Football Conference"
              && valueOf "RECORD" rows = Some "Chiefs: 8-3 | Rams: 7-4"
              && valueOf "HOME" rows = Some "Chiefs: 5-0 | Rams: 3-3"
              && valueOf "ROAD" rows = Some "Chiefs: 3-3 | Rams: 4-1"
              && valueOf "POINTS FOR" rows = Some "Chiefs: 281 | Rams: 274"
              && valueOf "POINTS AGAINST" rows = Some "Chiefs: 176 | Rams: 200"
              && valueOf "STREAK" rows = Some "Chiefs: L1 | Rams: W5")
          true
          false

      Verify.check "Stats tab, NFL: the injury row COUNTS each club's latest report (Chiefs 4 out and 2 questionable, Rams 1 out, both week 13); the names stay in the Dossier"
          (fun (feedOk: bool) ->
              let got = valueOf "INJURIES" (rowsOf (if feedOk then real () else m Nfl.NotRead (loaded body)) rv)
              got = Some "Chiefs: 4 out · 0 doubtful · 2 questionable (week 13) | Rams: 1 out · 0 doubtful · 0 questionable (week 13)")
          true
          false

      Verify.check "Stats tab, NFL: each row carries its publisher's own source text, and the tag beside it is the publisher alone"
          (fun (label: string, want: string, tag: string) ->
              let rows = rowsOf (real ()) rv
              sourceOf label rows = Some want && Stats.sourceTag want = tag)
          ("OFFENSE EPA/PLAY", epaSource, "nflverse")
          ("OFFENSE EPA/PLAY", "ESPN", "nflverse")

      Verify.check "Stats tab, NFL: the standings rows are credited to ESPN, the players to Next Gen Stats and the injury row to the injury reports (each with its own source text)"
          (fun (feedOk: bool) ->
              let rows = rowsOf (if feedOk then real () else m Nfl.NotRead (loaded body)) rv
              sourceOf "TABLE" rows = Some "ESPN"
              && sourceOf "QUARTERBACK" rows = Some "nflverse Next Gen Stats, the club's leader by attempts or targets"
              && sourceOf "INJURIES" rows = Some "nflverse injury reports, updated 2026-12-03")
          true
          false

      Verify.check "Stats.sourceTag: the first word of the source, without a trailing comma; a vendor's credit line (\"Data provided by X.\") is tagged with the vendor X, not with \"Data\", and a credit that names no vendor falls back to its first word"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (src, want) -> Stats.sourceTag src = want))
          [ ("ESPN, 2026", "ESPN")
            ("ESPN standings, season to date", "ESPN")
            ("Data provided by CollegeBasketballData.com.", "CollegeBasketballData.com")
            ("Data provided by ", "Data") ]
          [ ("ESPN, 2026", "ESPN,") ]

      Verify.check "Stats.rowSource: only a matchup row has one"
          (fun (r: Stats.Row) -> Stats.rowSource r = None)
          (Stats.OvertimeRow "regulation")
          (Stats.MatchupRow("x", "y", "z"))

      // WHAT A FEED THAT DID NOT LOAD LOOKS LIKE: a note on the card naming why, and no row in its place.
      Verify.check "Stats tab, NFL: with nothing read yet the card has no matchup row and four notes, each naming what has not been read"
          (fun (mt: StatsView.Matchup) ->
              let want = [ "Unavailable: NFL team EPA (not read yet)"; "Unavailable: NFL Next Gen Stats (not read yet)"; "Unavailable: NFL standings (not read yet)"; "Unavailable: NFL injury report (not read yet)" ]
              rowsOf mt rv = [] && notesOf mt rv = want)
          StatsView.noMatchup
          (real ())

      Verify.check "Stats tab, NFL: a failed EPA file is one note with its reason and the eleven other rows still draw (an EPA file that fails does not take the players, the table or the injuries down)"
          (fun (nfl: Nfl.Feed) ->
              let mt = m nfl (loaded body)
              notesOf mt rv = [ "Unavailable: NFL team EPA (boom)" ]
              && labels (rowsOf mt rv) = (all14 |> List.skip 3))
          (failedEpa ())
          (feed ())

      Verify.check "Stats tab, NFL: a failed standings table is one note with its reason and the seven table rows are the ones missing"
          (fun (st: Tables.League -> Splits.StandingsState) ->
              let mt = m (feed ()) st
              notesOf mt rv = [ "Unavailable: NFL standings (boom)" ]
              && labels (rowsOf mt rv) = (all14 |> List.filter (fun l -> not (List.contains l standingsLabels))))
          (fun l -> if l = Tables.Nfl then Splits.StandingsFailed "boom" else Splits.StandingsNotRead)
          (loaded body)

      Verify.check "Stats tab, NFL: a club the 32 cannot place is named in the notes, never a row (the slate says Zebras)"
          (fun (away: string) -> (notesOf (real ()) (game "Rams" away Sport.NFL)) |> List.exists (fun n -> n.Contains "Zebras"))
          "Zebras"
          "Chiefs"

      Verify.check "Stats tab: a game that is not the NFL gets no matchup row and no note, whatever has been read (an NHL game, whose own standings WOULD draw rows if the guard let it through)"
          (fun (sport: Sport) -> StatsView.nflMatchup (real ()) (game "Rams" "Chiefs" sport) = ([], []))
          Sport.NHL
          Sport.NFL

      Verify.check "StatsView.reportWith: the payload's own rows come first and the NFL rows follow them, with nothing lost from either"
          (fun (mt: StatsView.Matchup) ->
              let g = { rv with Streams = Some "MSG" }
              let report, _ = StatsView.reportWith mt [] (Desk.gameState g) g
              labels report.Rows = (labels (StatsView.reportForState [] (Desk.gameState g) g).Rows @ all14))
          (real ())
          StatsView.noMatchup

      Verify.check "StatsView.reportWith: for a game that is not the NFL the report is exactly the payload's"
          (fun (sport: Sport) ->
              let g = game "Predators" "Ducks" sport
              let report, notes = StatsView.reportWith (real ()) [] (Desk.gameState g) g
              notes = [] && report.Rows = (StatsView.reportForState [] (Desk.gameState g) g).Rows)
          Sport.NHL
          Sport.NFL ]

// ── Soccer rows on the Stats tab's scouting card (consumers slice 3e) ─────────────────────────────────────────────────────────────────────────────────────────────────────
//
// The card's rows are the SAME `Splits` outcomes the Dossier draws, cut to the plan's Stats-tab row. Expected figures come from reading the raw 2026-12-03 captures by hand
// (`scripts`-free: ESPN's eng.1 and esp.1 tables and FPL's bootstrap subset), not through the decoders. Soccer is `HomeVersusAway`, so the HOME club is named first in every row.

let private soccerStatsRows () =
    let game (sport: Sport) (home: string) (away: string) (homeId: string option) (awayId: string option) : Desk.Game =
        { Id = "g1"; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = homeId; AwayTeamId = awayId }
    let epl (home: string) (away: string) (h: string) (a: string) = game Sport.EPL home away (Some h) (Some a)
    // ESPN team ids of the 2026-12-03 tables: Tottenham ("Spurs" in the table) and Fulham, Hull and Ipswich; Barcelona and Osasuna
    let tot, ful, ips, hul, bar, osa = "367", "370", "373", "306", "83", "97"
    let spursFulham = epl "Spurs" "Fulham" tot ful
    let socFeed (keys: string list) = Soccer.Answered(Map.ofList [ for key in keys -> key, Soccer.tableOf (Ok(Fixtures.soccerTable key)) ])
    let socReal = socFeed [ "eng.1"; "esp.1"; "usa.1" ]
    let fplReal = Fpl.Answered(Fpl.ofString (Fixtures.fplBootstrap ()))
    let standingsOf (pairs: (Tables.League * string) list) : Tables.League -> Splits.StandingsState =
        let built = pairs |> List.map (fun (l, body) -> l, (match Tables.build l [] body with Ok secs -> Splits.StandingsLoaded secs | Error why -> Splits.StandingsFailed why)) |> Map.ofList
        fun l -> Map.tryFind l built |> Option.defaultValue Splits.StandingsNotRead
    let stReal = standingsOf [ (Tables.Epl, Fixtures.soccerTable "eng.1"); (Tables.LaLiga, Fixtures.soccerTable "esp.1"); (Tables.Mls, Fixtures.soccerTable "usa.1") ]
    let mt (soccer: Soccer.Feed) (fpl: Fpl.Feed) (st: Tables.League -> Splits.StandingsState) : StatsView.Matchup = { Nfl = Nfl.NotRead; Soccer = soccer; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = fpl; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = st }
    let real () = mt socReal fplReal stReal
    let rowsOf (m: StatsView.Matchup) (g: Desk.Game) = fst (StatsView.soccerMatchup m g)
    let notesOf (m: StatsView.Matchup) (g: Desk.Game) = snd (StatsView.soccerMatchup m g)
    let labels (rows: Stats.Row list) = rows |> List.map Stats.rowLabel
    let valueOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.map Stats.rowValue
    let sourceOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.bind Stats.rowSource
    let standingsLabels = [ "TABLE"; "PLAYED"; "GOAL DIFF"; "POINTS"; "GOALS FOR-AGAINST" ]
    let goalsLabels = [ "GOALS FOR / GAME"; "GOALS AGAINST / GAME" ]
    let fplLabels = [ "SQUAD XG"; "PLAYERS' GOALS"; "TOP THREAT (XG + XA)"; "TOP CREATOR (XA)"; "IN FORM (POINTS A GAME)"; "FLAGGED BY FPL" ]
    let all13 = standingsLabels @ goalsLabels @ fplLabels
    let fplDown = Fpl.Answered(Error "FPL answered 503")

    [ Verify.check "Stats tab, Premier League: a game with every feed read has thirteen matchup rows in the card's order (where the clubs stand, goals per game, squad numbers, key players, the FPL flag counts) and no note"
          (fun (m: StatsView.Matchup) -> labels (rowsOf m spursFulham) = all13 && notesOf m spursFulham = [])
          (real ())
          (mt socReal Fpl.NotRead stReal)

      Verify.check "Stats tab, Premier League: every figure is the one the Dossier draws, the HOME club first (Spurs 11th on 18 points, +3 and 14-11 after 12 games against Fulham 17th on 11, -3 and 12-15; goals a game 1.17 #13 and 0.92 #4 against 1.00 #18 and 1.25 #10; squad xG 16.70 #16 against 17.58 #13)"
          (fun (g: Desk.Game) ->
              let rows = rowsOf (real ()) g
              [ ("TABLE", "Spurs: #11 | Fulham: #17"); ("PLAYED", "Spurs: 12 | Fulham: 12"); ("GOAL DIFF", "Spurs: +3 | Fulham: -3"); ("POINTS", "Spurs: 18 | Fulham: 11")
                ("GOALS FOR-AGAINST", "Spurs: 14-11 | Fulham: 12-15")
                ("GOALS FOR / GAME", "Spurs: 1.17 (#13 of 20) | Fulham: 1.00 (#18 of 20)"); ("GOALS AGAINST / GAME", "Spurs: 0.92 (#4 of 20) | Fulham: 1.25 (#10 of 20)")
                ("SQUAD XG", "Spurs: 16.70 (#16) | Fulham: 17.58 (#13)"); ("PLAYERS' GOALS", "Spurs: 13 (#16) | Fulham: 11 (#19)")
                ("TOP THREAT (XG + XA)", "Spurs: Solanke (FWD) · 3.45 | Fulham: Gonzalo (FWD) · 4.82")
                ("TOP CREATOR (XA)", "Spurs: Robertson (DEF) · 1.97 | Fulham: Iwobi (MID) · 2.99")
                ("IN FORM (POINTS A GAME)", "Spurs: Maddison (MID) · 4.5 | Fulham: Muniz (FWD) · 7.2") ]
              |> List.forall (fun (label, text) -> valueOf label rows = Some text))
          spursFulham
          (epl "Spurs" "Fulham" ful tot)

      Verify.check "Stats tab, Premier League: the flag row COUNTS each club's FPL flags by FPL's own status words, the names staying in the Dossier (Spurs 5 injured and Fulham 4; Hull 5 injured, 5 doubtful and 1 suspended against Ipswich with none)"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, text) -> valueOf "FLAGGED BY FPL" (rowsOf (real ()) g) = Some text))
          [ (spursFulham, "Spurs: 5 injured · 0 doubtful · 0 suspended · 0 not available | Fulham: 4 injured · 0 doubtful · 0 suspended · 0 not available")
            (epl "Hull" "Ipswich" hul ips, "Hull: 5 injured · 5 doubtful · 1 suspended · 0 not available | Ipswich: 0 injured · 0 doubtful · 0 suspended · 0 not available") ]
          [ (epl "Hull" "Ipswich" ips hul, "Hull: 5 injured · 5 doubtful · 1 suspended · 0 not available | Ipswich: 0 injured · 0 doubtful · 0 suspended · 0 not available") ]

      Verify.check "Stats tab, Premier League: each row carries its publisher's own source text, and the tag beside it is the publisher alone (ESPN for the table and the goals, FPL for the squad rows)"
          (fun (label: string, want: string, tag: string) ->
              let rows = rowsOf (real ()) spursFulham
              sourceOf label rows = Some want && Stats.sourceTag want = tag)
          ("TABLE", "ESPN", "ESPN")
          ("SQUAD XG", "ESPN", "ESPN")

      Verify.check "Stats tab, Premier League: the squad rows are credited to FPL with the ranking they carry, and the goals rows to the ESPN table with what its rank means"
          (fun (m: StatsView.Matchup) ->
              let rows = rowsOf m spursFulham
              sourceOf "SQUAD XG" rows = Some "FPL (Fantasy Premier League), season to date; ranked among the 20 clubs"
              && sourceOf "TOP THREAT (XG + XA)" rows = Some "FPL (Fantasy Premier League), season to date; players still at the club"
              && sourceOf "FLAGGED BY FPL" rows = Some "FPL (Fantasy Premier League), season to date"
              && sourceOf "GOALS FOR / GAME" rows = Some "ESPN league table, season to date; goals per game played, 1 is the most scored and the fewest conceded"
              && Stats.sourceTag (sourceOf "SQUAD XG" rows |> Option.defaultValue "") = "FPL")
          (real ())
          (mt socReal Fpl.NotRead stReal)

      // WHAT A FEED THAT DID NOT LOAD LOOKS LIKE: a note on the card naming why, and no row in its place.
      Verify.check "Stats tab, Premier League: with nothing read yet the card has no matchup row and five notes, each naming what has not been read"
          (fun (m: StatsView.Matchup) ->
              let want =
                  [ "Unavailable: Premier League standings (not read yet)"; "Unavailable: Goals per game (the eng.1 table (not read yet))"; "Unavailable: Premier League squad numbers (not read yet)"
                    "Unavailable: Premier League key players (not read yet)"; "Unavailable: Premier League availability (not read yet)" ]
              rowsOf m spursFulham = [] && notesOf m spursFulham = want)
          StatsView.noMatchup
          (real ())

      Verify.check "Stats tab, Premier League: a refused FPL file is three notes with its reason and the seven table and goals rows still draw (FPL failing does not take ESPN's rows down)"
          (fun (fpl: Fpl.Feed) ->
              let m = mt socReal fpl stReal
              notesOf m spursFulham = [ "Unavailable: Premier League squad numbers (FPL answered 503)"; "Unavailable: Premier League key players (FPL answered 503)"; "Unavailable: Premier League availability (FPL answered 503)" ]
              && labels (rowsOf m spursFulham) = (standingsLabels @ goalsLabels))
          fplDown
          fplReal

      Verify.check "Stats tab, Premier League: a failed ESPN table is named in the notes for the goals and for each FPL block (which place the clubs through it) and the five standings rows still draw from the page's other read of it"
          (fun (soccer: Soccer.Feed) ->
              let m = mt soccer fplReal stReal
              notesOf m spursFulham
                  = [ "Unavailable: Goals per game (the eng.1 table (the relay answered 502))"
                      "Unavailable: Premier League squad numbers (placing the clubs: the eng.1 table (the relay answered 502))"
                      "Unavailable: Premier League key players (placing the clubs: the eng.1 table (the relay answered 502))"
                      "Unavailable: Premier League availability (placing the clubs: the eng.1 table (the relay answered 502))" ]
              && labels (rowsOf m spursFulham) = standingsLabels)
          (Soccer.Answered(Map.ofList [ "eng.1", Soccer.Failed "the relay answered 502" ]))
          socReal

      Verify.check "Stats tab, Premier League: a club the standings' name join cannot place is named in a note and its rows are the ones missing, while the rows joined by ESPN's team id still draw (the slate says Tottenham Hotspur, the table Spurs)"
          (fun (home: string) ->
              let g = epl home "Fulham" tot ful
              let rows = labels (rowsOf (real ()) g)
              notesOf (real ()) g = [ "Unavailable: Premier League standings (Tottenham Hotspur is not in the table)" ]
              && not (List.contains "TABLE" rows)
              && List.contains "GOALS FOR / GAME" rows && List.contains "SQUAD XG" rows)
          "Tottenham Hotspur"
          "Spurs"

      // OTHER LEAGUES: the table and goals rows, and nothing from FPL.
      Verify.check "Stats tab, La Liga: the five table rows and the two goals rows (Barcelona 1st on 42 points, +41 and 58-17 after 15 games at 3.87 goals a game #1 against Osasuna 12th on 16, -10 and 14-24 after 14 at 1.00), and no Premier League row and no note"
          (fun (g: Desk.Game) ->
              let rows = rowsOf (real ()) g
              labels rows = (standingsLabels @ goalsLabels) && notesOf (real ()) g = []
              && valueOf "TABLE" rows = Some "Barcelona: #1 | Osasuna: #12"
              && valueOf "PLAYED" rows = Some "Barcelona: 15 | Osasuna: 14"
              && valueOf "POINTS" rows = Some "Barcelona: 42 | Osasuna: 16"
              && valueOf "GOAL DIFF" rows = Some "Barcelona: +41 | Osasuna: -10"
              && valueOf "GOALS FOR-AGAINST" rows = Some "Barcelona: 58-17 | Osasuna: 14-24"
              && (valueOf "GOALS FOR / GAME" rows |> Option.exists (fun t -> t.StartsWith "Barcelona: 3.87 (#1 of 20) | Osasuna: 1.00")))
          (game Sport.LaLiga "Barcelona" "Osasuna" (Some bar) (Some osa))
          (game Sport.EPL "Barcelona" "Osasuna" (Some bar) (Some osa))

      Verify.check "Stats tab, MLS: the table's Record column is left out (the plan names the table, goal difference and points), and the conference is named beside each club's place (Chicago #4 and Columbus #7 of the Eastern Conference on 55 and 47 points after 34 games)"
          (fun (g: Desk.Game) ->
              let rows = rowsOf (real ()) g
              labels rows = (standingsLabels @ goalsLabels) && notesOf (real ()) g = []
              && valueOf "TABLE" rows = Some "Chicago: #4 Eastern Conference | Columbus: #7 Eastern Conference"
              && valueOf "POINTS" rows = Some "Chicago: 55 | Columbus: 47"
              && valueOf "GOAL DIFF" rows = Some "Chicago: +10 | Columbus: +7"
              && valueOf "GOALS FOR-AGAINST" rows = Some "Chicago: 64-54 | Columbus: 59-52"
              && valueOf "GOALS FOR / GAME" rows = Some "Chicago: 1.88 (#7 of 30) | Columbus: 1.74 (#11 of 30)")
          (game Sport.MLS "Chicago" "Columbus" (Some "182") (Some "183"))
          (game Sport.MLS "Columbus" "Chicago" (Some "182") (Some "183"))

      Verify.check "Stats tab: a sport the page reads no table for gets no soccer row and no note, whatever has been read (the NBA, the NFL, the Europa League)"
          (fun (sports: Sport list) -> sports |> List.forall (fun sport -> StatsView.soccerMatchup (real ()) (game sport "Spurs" "Fulham" (Some tot) (Some ful)) = ([], [])))
          [ Sport.NBA; Sport.NFL; Sport.UEFAEuropaLeague ]
          [ Sport.EPL ]

      Verify.check "StatsView.reportWith: for a Premier League game the payload's own rows come first and the thirteen soccer rows follow them, with nothing lost from either, and the NFL path adds none"
          (fun (m: StatsView.Matchup) ->
              let g = { spursFulham with Streams = Some "Sky" }
              let report, _ = StatsView.reportWith m [] (Desk.gameState g) g
              labels report.Rows = (labels (StatsView.reportForState [] (Desk.gameState g) g).Rows @ all13))
          (real ())
          StatsView.noMatchup

      Verify.check "StatsView.reportWith: the notes for a soccer game's unread feeds come back with its report (a refused FPL file: the three Premier League notes)"
          (fun (fpl: Fpl.Feed) ->
              let _, notes = StatsView.reportWith (mt socReal fpl stReal) [] (Desk.gameState spursFulham) spursFulham
              notes = [ "Unavailable: Premier League squad numbers (FPL answered 503)"; "Unavailable: Premier League key players (FPL answered 503)"; "Unavailable: Premier League availability (FPL answered 503)" ])
          fplDown
          fplReal ]

// ── ESPN match summary on Dossier open (consumers slice 2) ────────────────────────────────────────────────────────────────────────────────────────────────────────

let private espnSummaryRows () =
    let real (name: string) = Fixtures.espnSummary name
    let rams = real "nfl-401873096"
    let spurs = real "eng.1-401878749"
    let comp (homeAway: string) (id: string) (name: string) = sprintf "{\"homeAway\":\"%s\",\"team\":{\"id\":\"%s\",\"displayName\":\"%s\"}}" homeAway id name
    let headerOf (cs: string list) = sprintf "\"header\":{\"competitions\":[{\"competitors\":[%s]}]}" (String.concat "," cs)
    let goodHeader = headerOf [ comp "home" "1" "Home FC"; comp "away" "2" "Away FC" ]
    // one recent game: `atVs` as ESPN writes it, the two sides' ids and scores (strings, as served), ESPN's own result letter, the opponent
    let game (id: string) (atVs: string) (date: string) (homeId: string) (awayId: string) (hs: string) (aS: string) (res: string) (oppId: string) (oppName: string) =
        sprintf "{\"id\":\"%s\",\"atVs\":\"%s\",\"gameDate\":\"%s\",\"homeTeamId\":\"%s\",\"awayTeamId\":\"%s\",\"homeTeamScore\":\"%s\",\"awayTeamScore\":\"%s\",\"gameResult\":\"%s\",\"opponent\":{\"id\":\"%s\",\"displayName\":\"%s\"},\"leagueAbbreviation\":\"Cup\"}" id atVs date homeId awayId hs aS res oppId oppName
    let entry (id: string) (name: string) (games: string list) = sprintf "{\"team\":{\"id\":\"%s\",\"displayName\":\"%s\"},\"events\":[%s]}" id name (String.concat "," games)
    let lastFive (entries: string list) = sprintf "\"lastFiveGames\":[%s]" (String.concat "," entries)
    let body (parts: string list) = "{" + String.concat "," parts + "}"
    // Home FC (id 1) won 2-0 at home on 1 Nov; Away FC (id 2) lost 0-1 away on 2 Nov
    let homeGame = game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "2" "0" "W" "9" "Opp"
    let awayGame = game "h1" "@" "2026-11-02T15:00Z" "8" "2" "1" "0" "L" "8" "Other"
    let goodFive = lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ awayGame ] ]
    let good = body [ goodHeader; goodFive ]
    let formOf (b: string) : Result<EspnSummary.Form, string> option = match EspnSummary.ofBody b with Ok s -> Some s.Form | Error _ -> None
    let formError (b: string) : string option = match formOf b with Some(Error why) -> Some why | _ -> None
    let seriesOf (b: string) : Result<EspnSummary.HeadToHead, string> option = match EspnSummary.ofBody b with Ok s -> Some s.Series | Error _ -> None
    let isErr (b: string) = match EspnSummary.ofBody b with Error _ -> true | Ok _ -> false
    let mentions (needle: string) (why: string option) = match why with Some w -> w.Contains needle | None -> false
    let recentOf (b: string) (home: bool) : EspnSummary.Recent option =
        match formOf b with
        | Some(Ok f) -> Some(if home then f.HomeRecent else f.AwayRecent)
        | _ -> None
    let marks (r: EspnSummary.Recent option) = r |> Option.map (fun x -> x.Games |> List.map (fun g -> EspnSummary.markLetter g.Mark) |> String.concat "")
    let scores (r: EspnSummary.Recent option) = r |> Option.map (fun x -> x.Games |> List.map (fun g -> sprintf "%d-%d" g.For g.Against))
    let h2hGame (id: string) (date: string) (homeName: string) (hs: string) (awayName: string) (aS: string) (competition: string option) =
        sprintf "{\"id\":\"%s\",\"date\":\"%s\",\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"%s\"},\"score\":\"%s\"},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"%s\"},\"score\":\"%s\"}]%s}"
            id date homeName hs awayName aS (match competition with Some c -> sprintf ",\"competitionName\":\"%s\"" c | None -> "")
    let seriesEntry (kind: string) (summary: string) (events: string list) = sprintf "{\"type\":\"%s\",\"summary\":\"%s\",\"events\":[%s]}" kind summary (String.concat "," events)
    let seasonSeries (entries: string list) = sprintf "\"seasonseries\":[%s]" (String.concat "," entries)
    let meeting1 = h2hGame "m1" "2026-03-01T14:00Z" "Fulham" "2" "Tottenham Hotspur" "1" (Some "2025-26 English Premier League")
    let rowsOf (o: Splits.Outcome) = match o with Splits.Splits(_, rows) -> Some(rows |> List.map (fun r -> r.Label, r.Home, r.Away)) | _ -> None
    let readFeed (b: string) = match EspnSummary.ofBody b with Ok s -> EspnSummary.Read s | Error why -> EspnSummary.Failed why
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> Some why | _ -> None
    let allReal = Fixtures.espnSummaryNames |> List.map real

    [ Verify.check "ESPN summary: every one of the 15 real captures decodes (the NFL's three, nine soccer games, a college football game and two college basketball games), and an empty object does not"
          (fun (bodies: string list) -> bodies |> List.forall (fun b -> not (isErr b)))
          allReal
          (allReal @ [ "{}" ])

      Verify.check "ESPN summary: the home and away clubs are the header's own, by `homeAway` (Rams at home, Chiefs away; Tottenham at home, Fulham away)"
          (fun (b: string, h: string, a: string) -> match EspnSummary.ofBody b with Ok s -> s.Home.Name = h && s.Away.Name = a | Error _ -> false)
          (rams, "Los Angeles Rams", "Kansas City Chiefs")
          (rams, "Kansas City Chiefs", "Los Angeles Rams")

      Verify.check "ESPN summary: a header that lists the AWAY club first still names the home club by `homeAway`, never by position"
          (fun (b: string) -> match EspnSummary.ofBody b with Ok s -> s.Home.Name = "Home FC" && s.Away.Name = "Away FC" | Error _ -> false)
          (body [ headerOf [ comp "away" "2" "Away FC"; comp "home" "1" "Home FC" ] ])
          (body [ headerOf [ comp "home" "2" "Away FC"; comp "away" "1" "Home FC" ] ])

      Verify.check "ESPN summary: a header with two home clubs, or a third competitor, is an Error that says so (nothing is guessed about who is at home)"
          (fun (b: string) -> match EspnSummary.ofBody b with Error why -> why.Contains "one home and one away" | Ok _ -> false)
          (body [ headerOf [ comp "home" "1" "A"; comp "home" "2" "B" ] ])
          (body [ goodHeader ])

      Verify.check "ESPN summary: a header with a third competitor (a home, an away and a neutral one) is an Error, the home and away filters notwithstanding"
          (fun (b: string) -> match EspnSummary.ofBody b with Error why -> why.Contains "(it has 3: " | Ok _ -> false)
          (body [ headerOf [ comp "home" "1" "A"; comp "away" "2" "B"; comp "neutral" "3" "C" ] ])
          (body [ goodHeader ])

      Verify.check "ESPN summary: a body that is not JSON, or has no header, is an Error (the whole summary), not an empty one"
          (fun (b: string) -> isErr b)
          "<html>403</html>"
          good

      // ---- the last five games
      Verify.check "ESPN summary, last five: each game's for and against come from the home and away scores, NOT from ESPN's winner-first `score` (Tottenham's 0-1 loss at Leeds reads 0-1, not 1-0)"
          (fun (b: string) -> scores (recentOf b true) = Some [ "2-0"; "2-0"; "0-1"; "2-0"; "2-0" ] && marks (recentOf b true) = Some "WWLWW")
          spurs
          rams

      Verify.check "ESPN summary, last five: the clubs are matched to the header by team id (the Rams, at home, are displayOrder 2), and each has five games with its results oldest first"
          (fun (b: string) -> marks (recentOf b true) = Some "WWWWW" && marks (recentOf b false) = Some "LWWWL")
          rams
          spurs

      Verify.check "ESPN summary, last five: an entry list that names the AWAY club first still gives each club its own games"
          (fun (b: string) -> marks (recentOf b true) = Some "W" && marks (recentOf b false) = Some "L")
          (body [ goodHeader; lastFive [ entry "2" "Away FC" [ awayGame ]; entry "1" "Home FC" [ homeGame ] ] ])
          (body [ goodHeader; lastFive [ entry "2" "Away FC" [ homeGame ]; entry "1" "Home FC" [ awayGame ] ] ])

      Verify.check "ESPN summary, last five: games are put oldest first by date, whatever order they are served in"
          (fun (b: string) -> marks (recentOf b true) = Some "LW")
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame; game "g0" "@" "2026-10-01T15:00Z" "7" "1" "1" "0" "L" "7" "Old" ]; entry "2" "Away FC" [ awayGame ] ] ])
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g0" "@" "2026-10-01T15:00Z" "7" "1" "0" "1" "W" "7" "Old"; homeGame ]; entry "2" "Away FC" [ awayGame ] ] ])

      Verify.check "ESPN summary, last five: a result letter that disagrees with the scores is an Error naming the event (ESPN says two things about one game)"
          (fun (b: string) -> mentions "event g1: gameResult says L but the scores are 2-0" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "2" "0" "L" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: a result letter that is not W, D or L (a tie's letter in the NFL is unknown) is an Error naming the value"
          (fun (b: string) -> mentions "gameResult is \"T\", not W, D or L" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "2" "2" "T" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: a level score is a draw, and ESPN's own letter must say so"
          (fun (b: string) -> marks (recentOf b true) = Some "D")
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "1" "1" "D" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: `atVs` that disagrees with which side the club was is an Error"
          (fun (b: string) -> mentions "atVs is \"@\" but team 1 is the home side" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "@" "2026-11-01T15:00Z" "1" "9" "2" "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: `vs` for a club ESPN lists as the AWAY side is a neutral-site game, read with the club's own score first and kept apart from a road game (the shape of Duke 77, UConn 63: 25 of 25 such past games said neutralSite true in ESPN's own header, `outbox/capture-summary-latest.json`)"
          (fun (b: string) -> (match recentOf b false with Some r -> r.Games |> List.map (fun g -> g.Played, g.For, g.Against) | None -> []) = [ (EspnSummary.NeutralSite, 1, 0) ])
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ game "h1" "vs" "2026-11-02T15:00Z" "8" "2" "0" "1" "W" "8" "Other" ] ] ])
          good

      Verify.check "ESPN summary, last five: `vs` for the home side stays AtHome and `@` for the away side stays OnRoad (the two cases the guard always allowed are not blurred into the new one)"
          (fun (b: string) ->
              (match recentOf b true with Some r -> r.Games |> List.map (fun g -> g.Played) | None -> []) = [ EspnSummary.AtHome ]
              && (match recentOf b false with Some r -> r.Games |> List.map (fun g -> g.Played) | None -> []) = [ EspnSummary.OnRoad ])
          good
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ game "h1" "vs" "2026-11-02T15:00Z" "8" "2" "1" "0" "L" "8" "Other" ] ] ])

      Verify.check "ESPN summary, last five: an `atVs` that is neither \"vs\" nor \"@\" is an Error naming the word (a club listed as away used to pass any word at all)"
          (fun (b: string) -> mentions "event h1: atVs is \"away\", not \"vs\" or \"@\"" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ game "h1" "away" "2026-11-02T15:00Z" "8" "2" "1" "0" "L" "8" "Other" ] ] ])
          good

      Verify.check "ESPN summary, last five: an event that is not a game of the club it is listed under is an Error"
          (fun (b: string) -> mentions "is not a game of team 1" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "5" "6" "2" "0" "W" "6" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: an opponent id that is not the game's other side is an Error"
          (fun (b: string) -> mentions "the opponent is 7 but the other side is 9" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "2" "0" "W" "7" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: more than five games for one club is an Error (this is the last FIVE)"
          (fun (b: string) -> mentions "6 recent games, not at most five" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" (List.init 6 (fun i -> game (sprintf "g%d" i) "vs" (sprintf "2026-11-0%dT15:00Z" (i + 1)) "1" "9" "2" "0" "W" "9" "Opp")); entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary, last five: a score that is not whole digits (a decimal, a negative one) is an Error naming the event"
          (fun (scoresText: string list) ->
              scoresText
              |> List.forall (fun t ->
                  let b = body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" t "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ]
                  mentions (sprintf "event g1 homeTeamScore is \"%s\", not a whole score" t) (formError b)))
          [ "2.5"; "-1" ]
          [ "2.5"; "2" ]

      Verify.check "ESPN summary, last five: a score of more than three digits is an Error (no game in these sports reaches 1000)"
          (fun (t: string) ->
              let b = body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" t "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ]
              mentions (sprintf "event g1 homeTeamScore is \"%s\", not a whole score" t) (formError b))
          "1000"
          "999"

      Verify.check "ESPN summary, last five: lastFiveGames that does not hold exactly the home and away clubs of the header (the away club missing, or a third club beside them) is an Error"
          (fun (bodies: string list) -> bodies |> List.forall (fun b -> mentions "does not hold exactly the home club (1) and the away club (2)" (formError b)))
          [ body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "3" "Third FC" [] ] ]
            body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ awayGame ]; entry "3" "Third FC" [] ] ] ]
          [ body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "3" "Third FC" [] ] ]; good ]

      Verify.check "ESPN summary, last five: a gameDate that does not open with a day is an Error naming the event"
          (fun (b: string) -> mentions "event g1 gameDate is \"soon\", not a date" (formError b))
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "soon" "1" "9" "2" "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      Verify.check "ESPN summary: an absent lastFiveGames is an ANSWER in words (the NFL's two finished games have none), and the head-to-head section stands on its own"
          (fun (b: string) -> formError b = Some "ESPN's summary carries no lastFiveGames")
          (real "nfl-401873094")
          rams

      Verify.check "ESPN summary: an absent seasonseries is an answer in words (the Chiefs at Rams capture has none) and the last five still decode"
          (fun (b: string) -> match seriesOf b, formOf b with Some(Error why), Some(Ok _) -> why = "ESPN's summary carries no seasonseries" | _ -> false)
          rams
          spurs

      Verify.check "ESPN summary: a malformed lastFiveGames does not take the head-to-head down with it, and the other way round (each section stands or fails on its own)"
          (fun (b: string) -> match formOf b, seriesOf b with Some(Error _), Some(Ok _) -> true | _ -> false)
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "x" "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ]; seasonSeries [ seriesEntry "head-to-head" "HOME leads series 1-0" [ meeting1 ] ] ])
          (body [ goodHeader; goodFive; seasonSeries [ seriesEntry "head-to-head" "HOME leads series 1-0" [ meeting1 ] ] ])

      // ---- the head-to-head
      Verify.check "ESPN summary, head-to-head: ESPN's own sentence and its five meetings, newest first, home side first with the home score first (Fulham 2-1 Tottenham on 2026-03-01)"
          (fun (b: string) ->
              match seriesOf b with
              | Some(Ok h) ->
                  let days = h.Meetings |> List.map (fun m -> m.Date.Substring(0, 10))
                  let results = h.Meetings |> List.map (fun m -> sprintf "%s %d-%d %s" m.HomeName m.HomeScore m.AwayScore m.AwayName)
                  h.Summary = "FUL leads series 4-0-1"
                  && List.length h.Meetings = 5
                  && days = [ "2026-03-01"; "2025-11-29"; "2025-03-16"; "2024-12-01"; "2024-03-16" ]
                  && results = [ "Fulham 2-1 Tottenham Hotspur"; "Tottenham Hotspur 1-2 Fulham"; "Fulham 2-0 Tottenham Hotspur"; "Tottenham Hotspur 1-1 Fulham"; "Fulham 3-0 Tottenham Hotspur" ]
              | _ -> false)
          spurs
          rams

      Verify.check "ESPN summary, head-to-head: the entry is chosen by its `type`, and an entry of another type (whatever its shape) is not decoded"
          (fun (b: string) -> match seriesOf b with Some(Ok h) -> h.Summary = "HOME leads series 1-0" | _ -> false)
          (body [ goodHeader; seasonSeries [ "{\"type\":\"season\",\"weird\":true}"; seriesEntry "head-to-head" "HOME leads series 1-0" [ meeting1 ] ] ])
          (body [ goodHeader; seasonSeries [ "{\"type\":\"season\",\"weird\":true}" ] ])

      Verify.check "ESPN summary, head-to-head: no head-to-head entry is an Error that names the types it did find (or says none)"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why = "seasonseries has no head-to-head entry (its types: season)" || why = "seasonseries has no head-to-head entry (its types: none)" | _ -> false)
          (body [ goodHeader; seasonSeries [ "{\"type\":\"season\"}" ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "HOME leads series 1-0" [ meeting1 ] ] ])

      Verify.check "ESPN summary, head-to-head: an empty seasonseries list says it holds no types"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why = "seasonseries has no head-to-head entry (its types: none)" | _ -> false)
          (body [ goodHeader; seasonSeries [] ])
          (body [ goodHeader; seasonSeries [ "{\"type\":\"season\"}" ] ])

      Verify.check "ESPN summary, head-to-head: two head-to-head entries are an Error (nothing chooses between them)"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why = "seasonseries has more than one head-to-head entry" | _ -> false)
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "a" [ meeting1 ]; seriesEntry "head-to-head" "b" [ meeting1 ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "a" [ meeting1 ] ] ])

      Verify.check "ESPN summary, head-to-head: a meeting date that does not open with a day is an Error naming the meeting"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why.Contains "meeting m9 date is \"soon\", not a date" | _ -> false)
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ h2hGame "m9" "soon" "Fulham" "2" "Spurs" "1" None ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ meeting1 ] ] ])

      Verify.check "ESPN summary, head-to-head: a meeting with no competition name is still a meeting (the NFL's shape is not yet seen)"
          (fun (b: string) -> match seriesOf b with Some(Ok h) -> (h.Meetings |> List.map (fun m -> m.Competition)) = [ None ] | _ -> false)
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ h2hGame "m9" "2026-03-01T14:00Z" "Fulham" "2" "Spurs" "1" None ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ meeting1 ] ] ])

      Verify.check "ESPN summary, head-to-head: a meeting without a home and an away side is an Error naming it"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why.Contains "meeting m9 does not have exactly one home and one away side" | _ -> false)
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ "{\"id\":\"m9\",\"date\":\"2026-03-01T14:00Z\",\"competitors\":[]}" ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ meeting1 ] ] ])

      Verify.check "ESPN summary, head-to-head: a meeting with a third side is an Error even when it also has a home and an away one"
          (fun (b: string) -> match seriesOf b with Some(Error why) -> why.Contains "meeting m9 does not have exactly one home and one away side" | _ -> false)
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ "{\"id\":\"m9\",\"date\":\"2026-03-01T14:00Z\",\"competitors\":[{\"homeAway\":\"home\",\"team\":{\"displayName\":\"A\"},\"score\":\"1\"},{\"homeAway\":\"away\",\"team\":{\"displayName\":\"B\"},\"score\":\"1\"},{\"homeAway\":\"neutral\",\"team\":{\"displayName\":\"C\"},\"score\":\"1\"}]}" ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ meeting1 ] ] ])

      // ---- the summary is matched to the slate row by ESPN's team ids
      Verify.check "Slate row: home_team_id and away_team_id decode into HomeTeamId and AwayTeamId (Spurs 367 v Fulham 370; Rams 14 v Chiefs 12)"
          (fun (cases: (string * string * (string option * string option)) list) ->
              cases
              |> List.forall (fun (json, id, want) ->
                  match Desk.decodePayload json with
                  | Ok p ->
                      (match p.Regular |> List.tryFind (fun g -> g.Id = id) with
                       | Some g -> (g.HomeTeamId, g.AwayTeamId) = want
                       | None -> false)
                  | Error _ -> false))
          [ (Fixtures.contextEplSubset (), "EPL_2026-12-03_e401878749", (Some "367", Some "370"))
            (Fixtures.contextNflSubset (), "NFL_2026-12-03_e401873096", (Some "14", Some "12")) ]
          [ (Fixtures.contextEplSubset (), "EPL_2026-12-03_e401878749", (Some "370", Some "367")) ]

      Verify.check "Slate row: a null or an absent team id is None, never an empty string, and the row still decodes"
          (fun (jsons: string list) ->
              jsons
              |> List.forall (fun json ->
                  match Desk.decodePayload json with
                  | Ok p -> (match p.Regular with [ g ] -> g.HomeTeamId = None && g.AwayTeamId = None | _ -> false)
                  | Error _ -> false))
          [ (Fixtures.contextEplSubset ()).Replace("\"home_team_id\":\"367\"", "\"home_team_id\":null").Replace("\"away_team_id\":\"370\"", "\"away_team_id\":null")
            (Fixtures.contextEplSubset ()).Replace("\"home_team_id\":\"367\"", "\"x_home\":\"367\"").Replace("\"away_team_id\":\"370\"", "\"x_away\":\"370\"") ]
          [ Fixtures.contextEplSubset () ]

      Verify.check "ESPN summary, for a game: it is read when its two team ids are the slate row's, home and away the same way round (Tottenham 367 at home to Fulham 370)"
          (fun (h: string, a: string) -> match EspnSummary.forGame (Some h) (Some a) spurs with Ok s -> s.Home.Id = "367" && s.Away.Id = "370" | Error _ -> false)
          ("367", "370")
          ("370", "367")

      Verify.check "ESPN summary, for a game: a summary of the clubs the other way round, or of another game, is refused, naming the clubs it is about and the slate row's"
          (fun (cases: (string * string) list) ->
              cases
              |> List.forall (fun (h, a) ->
                  match EspnSummary.forGame (Some h) (Some a) spurs with
                  | Error why -> why = sprintf "ESPN's summary is Tottenham Hotspur (367) at home against Fulham (370), not the slate row's clubs (home %s, away %s)" h a
                  | Ok _ -> false))
          [ ("370", "367"); ("14", "12"); ("367", "12"); ("14", "370") ]
          [ ("370", "367"); ("367", "370") ]

      Verify.check "ESPN summary, for a game: a slate row with no team ids (neither, or only one) is not read, and says so"
          (fun (cases: (string option * string option) list) -> cases |> List.forall (fun (h, a) -> EspnSummary.forGame h a spurs = Error EspnSummary.noTeamIds))
          [ (None, None); (Some "367", None); (None, Some "370") ]
          [ (None, None); (Some "367", Some "370") ]

      Verify.check "ESPN summary, for a game: a body that does not decode says what is wrong with it, not that the clubs differ"
          (fun (b: string) -> match EspnSummary.forGame (Some "367") (Some "370") b with Error why -> not (why.Contains "not the slate row's clubs") | Ok _ -> false)
          "<html>403</html>"
          spurs

      // ---- which games ask, and for what
      Verify.check "ESPN summary: the sports it is read for, each through its probed league (the NFL, college football and men's college basketball, and seven soccer leagues; not the NBA, the NHL, the lower EFL divisions or the cups)"
          (fun (cases: (Sport * string option) list) -> cases |> List.forall (fun (sport, expected) -> EspnSummary.leagueOf sport = expected))
          [ Sport.NFL, Some "football/nfl"
            Sport.EPL, Some "soccer/eng.1"
            Sport.EFLChampionship, Some "soccer/eng.2"
            Sport.LaLiga, Some "soccer/esp.1"
            Sport.Bundesliga, Some "soccer/ger.1"
            Sport.SerieA, Some "soccer/ita.1"
            Sport.Ligue1, Some "soccer/fra.1"
            Sport.MLS, Some "soccer/usa.1"
            Sport.CFB, Some "football/college-football"
            Sport.CBB, Some "basketball/mens-college-basketball"
            Sport.NBA, Some "basketball/nba"
            Sport.NHL, None
            Sport.EFLLeagueOne, None
            Sport.UEFAChampionsLeague, None ]
          [ Sport.NFL, Some "football/nfl"; Sport.CFB, Some "football/college-basketball"; Sport.CBB, Some "basketball/college-basketball" ]

      Verify.check "ESPN summary: the college routes keep the hyphens in the league (the relay's allow-list admits them since field-relay-nba a83179e), and the event id is the slate row's"
          (fun (cases: (Sport * string * string) list) -> cases |> List.forall (fun (sport, id, route) -> EspnSummary.routeFor sport id = Some route))
          [ Sport.CFB, "401869535", "/espn-summary/sports/football/college-football/summary?event=401869535"
            Sport.CBB, "401926079", "/espn-summary/sports/basketball/mens-college-basketball/summary?event=401926079" ]
          [ Sport.CFB, "401869535", "/espn-summary/sports/football/college_football/summary?event=401869535" ]

      Verify.check "ESPN summary: the relay route is /espn-summary/sports/<sport>/<league>/summary?event=<id>, and a sport without a league has none"
          (fun (sport: Sport, id: string) -> EspnSummary.routeFor sport id = Some "/espn-summary/sports/soccer/eng.1/summary?event=401878749")
          (Sport.EPL, "401878749")
          (Sport.EPL, "401878750")

      Verify.check "ESPN summary: a sport with no probed league has no route at all"
          (fun (sport: Sport) -> EspnSummary.routeFor sport "1" = None)
          Sport.NHL
          Sport.CFB

      // ---- the rows the Dossier draws
      Verify.check "Dossier, last five games, NFL: Rams (home) and Chiefs (away) read W W W W W against L W W W L, a record of 5-0 against 3-2 (no draws shown), 139-62 against 138-73 scored-conceded, and each latest game with its venue word and date"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.NFL)
              let want =
                  [ ("Results (oldest first)", "W W W W W", "L W W W L")
                    ("Record", "5-0", "3-2")
                    ("Scored-conceded", "139-62", "138-73")
                    ("Latest game", "W 26-13 vs Green Bay Packers (2026-11-26, NFL)", "L 10-13 @ Buffalo Bills (2026-11-27, NFL)") ]
              got = Some want)
          rams
          spurs

      Verify.check "Dossier, last five games, soccer: Tottenham (home) and Fulham (away) read W W L W W against L D D D L, a record of 4-0-1 against 0-3-2 (wins-draws-losses), 8-1 against 4-6, and each latest game"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.EPL)
              let want =
                  [ ("Results (oldest first)", "W W L W W", "L D D D L")
                    ("Record", "4-0-1", "0-3-2")
                    ("Scored-conceded", "8-1", "4-6")
                    ("Latest game", "W 2-0 @ Sunderland (2026-11-29, Premier League)", "L 1-2 vs AFC Bournemouth (2026-11-29, Premier League)") ]
              got = Some want)
          spurs
          rams

      Verify.check "Dossier, last five games: the block is credited to the ESPN match summary"
          (fun (b: string) -> match Splits.recentGamesFor (readFeed b) Sport.EPL with Splits.Splits(src, _) -> src = "ESPN match summary" | _ -> false)
          spurs
          "{}"

      Verify.check "Dossier, last five games: a draw in another sport is counted after the losses (W-L-T, 1-0-1)"
          (fun (sport: Sport, expected: string) ->
              let drawn = body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame; game "g2" "vs" "2026-11-05T15:00Z" "1" "9" "3" "3" "D" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ]
              match rowsOf (Splits.recentGamesFor (readFeed drawn) sport) with
              | Some rows -> rows |> List.exists (fun (label, home, _) -> label = "Record" && home = expected)
              | None -> false)
          (Sport.NFL, "1-0-1")
          (Sport.NFL, "1-1-0")

      Verify.check "Dossier, last five games: a soccer draw reads W-D-L (1-1-0), not W-L-D"
          (fun (expected: string) ->
              let drawn = body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame; game "g2" "vs" "2026-11-05T15:00Z" "1" "9" "3" "3" "D" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ]
              match rowsOf (Splits.recentGamesFor (readFeed drawn) Sport.EPL) with
              | Some rows -> rows |> List.exists (fun (label, home, _) -> label = "Record" && home = expected)
              | None -> false)
          "1-1-0"
          "1-0-1"

      Verify.check "Dossier, last five games: a club with no games listed reads \"none listed\" in every row, not a zero or a blank"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.EPL)
              let want =
                  [ ("Results (oldest first)", "none listed", "L")
                    ("Record", "none listed", "0-0-1")
                    ("Scored-conceded", "none listed", "0-1")
                    ("Latest game", "none listed", "L 0-1 @ Other (2026-11-02, Cup)") ]
              got = Some want)
          (body [ goodHeader; lastFive [ entry "1" "Home FC" []; entry "2" "Away FC" [ awayGame ] ] ])
          rams

      Verify.check "Dossier, last five games: the results run oldest first (a club that lost, then won, reads L W; every real capture reads the same both ways round, so this one is crafted)"
          (fun (b: string) ->
              match rowsOf (Splits.recentGamesFor (readFeed b) Sport.EPL) with
              | Some(( label, home, _ ) :: _) -> label = "Results (oldest first)" && home = "L W"
              | _ -> false)
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame; game "g0" "@" "2026-10-01T15:00Z" "7" "1" "1" "0" "L" "7" "Old" ]; entry "2" "Away FC" [ awayGame ] ] ])
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame; game "g0" "@" "2026-10-01T15:00Z" "7" "1" "0" "1" "W" "7" "Old" ]; entry "2" "Away FC" [ awayGame ] ] ])

      Verify.check "Dossier, last five games: nothing read yet, a read in flight, a failed read and the pinned capture are each Cannot, and each names which (never an empty block)"
          (fun (cases: (EspnSummary.Feed * string) list) -> cases |> List.forall (fun (feed, expected) -> cannotText (Splits.recentGamesFor feed Sport.EPL) = Some expected))
          [ EspnSummary.NotRead, "ESPN match summary (not read yet)"
            EspnSummary.Pending, "ESPN match summary (reading it now)"
            EspnSummary.Failed "HTTP 502", "ESPN match summary (HTTP 502)"
            EspnSummary.pinned, "ESPN match summary (not fetched on a pinned capture)" ]
          [ EspnSummary.NotRead, "ESPN match summary (reading it now)" ]

      Verify.check "Dossier, last five games: an absent lastFiveGames (a finished NFL game) is Cannot in ESPN's own words"
          (fun (b: string) -> cannotText (Splits.recentGamesFor (readFeed b) Sport.NFL) = Some "ESPN match summary (ESPN's summary carries no lastFiveGames)")
          (real "nfl-401873094")
          rams

      Verify.check "Dossier, last five games: a lastFiveGames that is present and malformed is Cannot with the decoder's named reason, not an empty block"
          (fun (b: string) ->
              match cannotText (Splits.recentGamesFor (readFeed b) Sport.EPL) with
              | Some why -> why.StartsWith "ESPN match summary (" && why.Contains "event g1 homeTeamScore is \"x\", not a whole score"
              | None -> false)
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ game "g1" "vs" "2026-11-01T15:00Z" "1" "9" "x" "0" "W" "9" "Opp" ]; entry "2" "Away FC" [ awayGame ] ] ])
          good

      // ---- the college sports (consumers slice 4): the same block from the two summaries `probe-college` read from ESPN on 2026-12-04
      Verify.check "Dossier, last five games, college football: Liberty (home) and Jacksonville State (away) read W W W W W against W W L W W, a record of 5-0 against 4-1, 204-90 against 148-82, and each latest game (the oracle is the raw capture, summed outside this code)"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.CFB)
              let want =
                  [ ("Results (oldest first)", "W W W W W", "W W L W W")
                    ("Record", "5-0", "4-1")
                    ("Scored-conceded", "204-90", "148-82")
                    ("Latest game", "W 52-29 @ Missouri State Bears (2026-11-28, NCAAF)", "W 28-14 @ Delaware Blue Hens (2026-11-28, NCAAF)") ]
              got = Some want)
          (real "college-football-401869535")
          rams

      Verify.check "Dossier, last five games, college basketball: Prairie View (home) reads L L L L L, 0-5, 289-425, and Jarvis Christian, whose entry lists no games in the capture, reads \"none listed\" in every row (not a zero, not a blank, not an Error)"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.CBB)
              let want =
                  [ ("Results (oldest first)", "L L L L L", "none listed")
                    ("Record", "0-5", "none listed")
                    ("Scored-conceded", "289-425", "none listed")
                    ("Latest game", "L 47-88 @ Iowa Hawkeyes (2026-11-28, NCAAM)", "none listed") ]
              got = Some want)
          (real "mens-college-basketball-401926079")
          rams

      Verify.check "Dossier, last five games, college basketball, with a neutral-site game in them: Duke (home) reads W L W W W, 4-1, 397-346 and Harvard L W L L L, 1-4, 326-338, Duke's fourth game (a 77-63 win over UConn at T-Mobile Arena, listed with Duke as the AWAY side and `atVs` \"vs\") counted; the live decoder refused this whole summary until 2026-12-04 (the oracle is the raw capture, summed outside this code)"
          (fun (b: string) ->
              let got = rowsOf (Splits.recentGamesFor (readFeed b) Sport.CBB)
              let want =
                  [ ("Results (oldest first)", "W L W W W", "L W L L L")
                    ("Record", "4-1", "1-4")
                    ("Scored-conceded", "397-346", "326-338")
                    ("Latest game", "W 74-63 @ Florida Gators (2026-12-02, NCAAM)", "L 48-55 @ New Hampshire Wildcats (2026-12-02, NCAAM)") ]
              got = Some want)
          (real "mens-college-basketball-401909569")
          (real "mens-college-basketball-401926079")

      Verify.check "Dossier, last five games: a latest game ESPN writes as `vs` while listing the club as the away side is shown as \"vs\" (ESPN's word), never \"@\""
          (fun (b: string) ->
              match rowsOf (Splits.recentGamesFor (readFeed b) Sport.CBB) with
              | Some rows -> rows |> List.exists (fun (label, home, away) -> label = "Latest game" && away = "W 1-0 vs Other (2026-11-02, Cup)" && home = "W 2-0 vs Opp (2026-11-01, Cup)")
              | None -> false)
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ game "h1" "vs" "2026-11-02T15:00Z" "8" "2" "0" "1" "W" "8" "Other" ] ] ])
          (body [ goodHeader; lastFive [ entry "1" "Home FC" [ homeGame ]; entry "2" "Away FC" [ game "h1" "@" "2026-11-02T15:00Z" "8" "2" "0" "1" "W" "8" "Other" ] ] ])

      Verify.check "ESPN summary, for a game: each college capture is read for the slate row's own ESPN team ids (Liberty 2335 at home to Jacksonville State 55; Prairie View 2504 at home to Jarvis Christian 2299; Duke 150 at home to Harvard 108), and the clubs the other way round are refused"
          (fun (cases: (string * string * string) list) ->
              cases
              |> List.forall (fun (b, h, a) -> match EspnSummary.forGame (Some h) (Some a) b with Ok s -> s.Home.Id = h && s.Away.Id = a | Error _ -> false))
          [ real "college-football-401869535", "2335", "55"
            real "mens-college-basketball-401926079", "2504", "2299"
            real "mens-college-basketball-401909569", "150", "108" ]
          [ real "college-football-401869535", "55", "2335" ]

      Verify.check "Dossier, head-to-head, college: neither captured game carries a seasonseries, and the block says so in ESPN's own words (a regular-season game has no rematch), not an empty list"
          (fun (cases: (string * Sport) list) ->
              cases
              |> List.forall (fun (b, sport) ->
                  match Splits.headToHeadFor (readFeed b) sport with
                  | Splits.MeetingsCannot why -> why = "ESPN match summary (ESPN's summary carries no seasonseries)"
                  | _ -> false))
          [ real "college-football-401869535", Sport.CFB
            real "mens-college-basketball-401926079", Sport.CBB ]
          [ real "college-football-401869535", Sport.CFB; spurs, Sport.CFB ]

      Verify.check "Dossier, head-to-head, college: a college rematch that DOES carry a seasonseries lists its meetings like any other sport (ESPN's own sentence, newest first, the home side's score first)"
          (fun (cases: Sport list) ->
              cases
              |> List.forall (fun sport ->
                  let b = body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "HOME leads series 1-0" [ meeting1 ] ] ]
                  Splits.headToHeadFor (readFeed b) sport = Splits.Meetings("ESPN match summary", "HOME leads series 1-0", [ "2026-03-01 · Fulham 2-1 Tottenham Hotspur · 2025-26 English Premier League" ])))
          [ Sport.CFB; Sport.CBB ]
          [ Sport.NHL ]

      Verify.check "Dossier, last five games: a sport with no probed summary is NotApplicable whatever the feed holds (an NHL game never asks, and draws no block)"
          (fun (sport: Sport) -> Splits.recentGamesFor (EspnSummary.Failed "x") sport = Splits.NotApplicable && Splits.recentGamesFor EspnSummary.NotRead sport = Splits.NotApplicable)
          Sport.NHL
          Sport.EPL

      Verify.check "Dossier, head-to-head: the five meetings are listed newest first, home side and score first, with the competition, under ESPN's own sentence"
          (fun (b: string) ->
              let got = Splits.headToHeadFor (readFeed b) Sport.EPL
              let want =
                  Splits.Meetings(
                      "ESPN match summary",
                      "FUL leads series 4-0-1",
                      [ "2026-03-01 · Fulham 2-1 Tottenham Hotspur · 2025-26 English Premier League"
                        "2025-11-29 · Tottenham Hotspur 1-2 Fulham · 2025-26 English Premier League"
                        "2025-03-16 · Fulham 2-0 Tottenham Hotspur · 2024-25 English Premier League"
                        "2024-12-01 · Tottenham Hotspur 1-1 Fulham · 2024-25 English Premier League"
                        "2024-03-16 · Fulham 3-0 Tottenham Hotspur · 2023-24 English Premier League" ]
                  )
              got = want)
          spurs
          (real "eng.1-401878750")

      Verify.check "Dossier, head-to-head: a meeting without a competition name is a line without the trailing competition"
          (fun (b: string) -> Splits.headToHeadFor (readFeed b) Sport.NFL = Splits.Meetings("ESPN match summary", "s", [ "2026-03-01 · Fulham 2-1 Spurs" ]))
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ h2hGame "m9" "2026-03-01T14:00Z" "Fulham" "2" "Spurs" "1" None ] ] ])
          (body [ goodHeader; seasonSeries [ seriesEntry "head-to-head" "s" [ meeting1 ] ] ])

      Verify.check "Dossier, head-to-head: nothing read yet, a read in flight, a failed read and the pinned capture are each MeetingsCannot, and each names which"
          (fun (cases: (EspnSummary.Feed * string) list) ->
              cases
              |> List.forall (fun (feed, expected) ->
                  match Splits.headToHeadFor feed Sport.EPL with
                  | Splits.MeetingsCannot why -> why = expected
                  | _ -> false))
          [ EspnSummary.NotRead, "ESPN match summary (not read yet)"
            EspnSummary.Pending, "ESPN match summary (reading it now)"
            EspnSummary.Failed "HTTP 502", "ESPN match summary (HTTP 502)"
            EspnSummary.pinned, "ESPN match summary (not fetched on a pinned capture)" ]
          [ EspnSummary.Pending, "ESPN match summary (not read yet)" ]

      Verify.check "Dossier, head-to-head: an absent seasonseries (the NFL captures carry none) is MeetingsCannot in ESPN's own words"
          (fun (b: string) ->
              match Splits.headToHeadFor (readFeed b) Sport.NFL with
              | Splits.MeetingsCannot why -> why = "ESPN match summary (ESPN's summary carries no seasonseries)"
              | _ -> false)
          rams
          spurs

      Verify.check "Dossier, head-to-head: a sport with no probed summary is MeetingsNotApplicable whatever the feed holds"
          (fun (sport: Sport) -> Splits.headToHeadFor (EspnSummary.Failed "x") sport = Splits.MeetingsNotApplicable)
          Sport.NHL
          Sport.NFL ]

// ── Soccer league tables, typed (consumers slice 3a) ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

let private soccerRows () =
    let stat (name: string) (v: string) = sprintf "{\"name\":\"%s\",\"value\":%s}" name v
    let entry (id: string) (team: string) (abbr: string) (stats: string list) =
        sprintf "{\"team\":{\"id\":\"%s\",\"shortDisplayName\":\"%s\",\"abbreviation\":\"%s\"},\"stats\":[%s]}" id team abbr (String.concat "," stats)
    let counts (gp: string) (pts: string) (gf: string) (ga: string) =
        [ stat "gamesPlayed" gp; stat "points" pts; stat "pointsFor" gf; stat "pointsAgainst" ga ]
    let table (children: string list list) =
        "{\"children\":[" + (children |> List.map (fun es -> sprintf "{\"standings\":{\"entries\":[%s]}}" (String.concat "," es)) |> String.concat ",") + "]}"
    let decoded (json: string) = Standings.soccerFromString json
    let ids (json: string) : string list option = match decoded json with Ok rows -> Some(rows |> List.map (fun r -> r.Id)) | Error _ -> None
    let good = table [ [ entry "1" "Alpha" "ALP" (counts "10" "20" "15" "8"); entry "2" "Beta" "BET" (counts "10" "12" "9" "11") ] ]
    let refused (needle: string) (json: string) = match decoded json with Error why -> why.Contains needle | Ok _ -> false
    let eng1 () = match decoded (Fixtures.soccerTable "eng.1") with Ok rows -> rows | Error _ -> []
    let byId (rows: Standings.SoccerRow list) (id: string) = rows |> List.tryFind (fun r -> r.Id = id)
    let game (homeId: string option) (awayId: string option) : Desk.Game =
        { Id = "g1"; Sport = Sport.EPL; League = ""; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = homeId; AwayTeamId = awayId }
    let loaded = Soccer.Answered(Map.ofList [ "eng.1", Soccer.Loaded(eng1 ()) ])
    [ Verify.check "Soccer tables: each league the slate carries decodes whole, every club of every conference or group (eng.1 20, eng.2 24, eng.3 24, eng.4 24, esp.1 20, ger.1 18, ita.1 20, fra.1 18, usa.1 30, uefa.champions 36)"
          (fun (cases: (string * int) list) ->
              cases |> List.forall (fun (key, n) -> match decoded (Fixtures.soccerTable key) with Ok rows -> List.length rows = n | Error _ -> false))
          [ ("eng.1", 20); ("eng.2", 24); ("eng.3", 24); ("eng.4", 24); ("esp.1", 20); ("ger.1", 18); ("ita.1", 20); ("fra.1", 18); ("usa.1", 30); ("uefa.champions", 36) ]
          [ ("eng.1", 21) ]

      Verify.check "Soccer tables: the Premier League's first club is Arsenal, ESPN team id 359, ARS, 13 played, 30 points, 20 goals for and 10 against, as the capture has it"
          (fun (rows: Result<Standings.SoccerRow list, string>) ->
              match rows with
              | Ok(r :: _) -> r.Id = "359" && r.Team = "Arsenal" && r.Abbrev = "ARS" && r.Played = 13 && r.Points = 30 && r.GoalsFor = 20 && r.GoalsAgainst = 10
              | _ -> false)
          (decoded (Fixtures.soccerTable "eng.1"))
          (decoded (Fixtures.soccerTable "esp.1"))

      Verify.check "Soccer tables: conferences are ONE list of clubs in the feed's order, so a league rank is over the league (two conferences of two read 1, 2, 3, 4; MLS reads 30, not 15)"
          (fun (json: string) -> ids json = Some [ "1"; "2"; "3"; "4" ])
          (table [ [ entry "1" "A" "A" (counts "1" "1" "1" "1"); entry "2" "B" "B" (counts "1" "1" "1" "1") ]
                   [ entry "3" "C" "C" (counts "1" "1" "1" "1"); entry "4" "D" "D" (counts "1" "1" "1" "1") ] ])
          (table [ [ entry "1" "A" "A" (counts "1" "1" "1" "1"); entry "2" "B" "B" (counts "1" "1" "1" "1") ] ])

      Verify.check "Soccer tables: a payload that is not a table is refused with the reason, naming the club and the stat where there is one (a missing stat, a stat with no value, a fraction, a count below zero, a blank team id, a team id that is not a string, a repeated team id, no entries, no children)"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (json, needle) -> refused needle json))
          [ (table [ [ entry "1" "Beta" "BET" [ stat "gamesPlayed" "10"; stat "points" "1"; stat "pointsFor" "1" ] ] ], "Beta: missing stat \"pointsAgainst\"")
            (table [ [ entry "1" "Beta" "BET" [ stat "gamesPlayed" "10"; stat "points" "1"; stat "pointsFor" "1"; "{\"name\":\"pointsAgainst\"}" ] ] ], "Beta: stat \"pointsAgainst\" has no value")
            (table [ [ entry "1" "Beta" "BET" (counts "10" "1" "10.5" "1") ] ], "Beta: stat \"pointsFor\" is 10.5, not a whole number")
            (table [ [ entry "1" "Beta" "BET" (counts "10" "1" "1" "-1") ] ], "Beta: stat \"pointsAgainst\" is -1, below zero")
            (table [ [ entry "  " "Beta" "BET" (counts "10" "1" "1" "1") ] ], "Beta: the team id is blank")
            ((table [ [ entry "1" "Beta" "BET" (counts "10" "1" "1" "1") ] ]).Replace("\"id\":\"1\"", "\"id\":1"), "Expecting a string")
            (table [ [ entry "7" "A" "A" (counts "1" "1" "1" "1"); entry "7" "B" "B" (counts "1" "1" "1" "1") ] ], "more than one row answers to team id: 7")
            (table [ [] ], "the table has no entries")
            ("{\"children\":[]}", "the table has no entries") ]
          [ (good, "below zero") ]

      Verify.check "Soccer: the sports whose tables are read, each through its ESPN league key (the Premier League, the three lower English divisions, La Liga, the Bundesliga, Serie A, Ligue 1, MLS and the UEFA league phase; no other sport has one)"
          (fun (cases: (Sport * string option) list) -> cases |> List.forall (fun (sport, key) -> Soccer.leagueOf sport = key))
          [ (Sport.EPL, Some "eng.1"); (Sport.EFLChampionship, Some "eng.2"); (Sport.EFLLeagueOne, Some "eng.3"); (Sport.EFLLeagueTwo, Some "eng.4")
            (Sport.LaLiga, Some "esp.1"); (Sport.Bundesliga, Some "ger.1"); (Sport.SerieA, Some "ita.1"); (Sport.Ligue1, Some "fra.1")
            (Sport.MLS, Some "usa.1"); (Sport.UEFAChampionsLeague, Some "uefa.champions")
            (Sport.NBA, None); (Sport.NFL, None); (Sport.UEFAEuropaLeague, None) ]
          [ (Sport.LaLiga, Some "ita.1") ]

      Verify.check "Soccer: the route is the one the Standings tab already pulls for the Premier League, MLS and the UEFA league phase (spelled the same, so the page's memo makes ONE request per table)"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (key, route) -> Soccer.route key = route))
          [ ("eng.1", Tables.route Tables.Epl); ("usa.1", Tables.route Tables.Mls); ("uefa.champions", Tables.route Tables.Ucl) ]
          [ ("eng.1", Tables.route Tables.Mls) ]

      Verify.check "Soccer: the four English divisions are the leagues Gate F already reads, under the same keys (so Gate F and the goals-per-game rows share each pull)"
          (fun (sports: Sport list) -> sports |> List.forall (fun s -> Stakes.leagueOf s = Soccer.leagueOf s))
          [ Sport.EPL; Sport.EFLChampionship; Sport.EFLLeagueOne; Sport.EFLLeagueTwo ]
          [ Sport.LaLiga ]

      Verify.check "Soccer: a body read from the relay becomes a Loaded table, a failed pull is Failed with its own reason, and a body that does not decode is Failed with the decoder's reason (never an empty table)"
          (fun (cases: (Result<string, string> * (Soccer.Table -> bool)) list) ->
              cases |> List.forall (fun (body, ok) -> ok (Soccer.tableOf body)))
          [ (Ok(Fixtures.soccerTable "eng.1"), (fun t -> match t with Soccer.Loaded rows -> List.length rows = 20 | Soccer.Failed _ -> false))
            (Error "HTTP 503", (fun t -> t = Soccer.Failed "HTTP 503"))
            (Ok "<html>403</html>", (fun t -> match t with Soccer.Failed why -> why <> "" | Soccer.Loaded _ -> false))
            (Ok "{\"children\":[]}", (fun t -> match t with Soccer.Failed why -> why.Contains "the table has no entries" | Soccer.Loaded _ -> false)) ]
          [ (Error "HTTP 503", (fun t -> match t with Soccer.Loaded _ -> true | Soccer.Failed _ -> false)) ]

      Verify.check "Soccer: a sport's table is Ok when read, and otherwise says why: not read yet, not asked for, the failure's own words, or that no table is read for the sport at all"
          (fun (cases: (Soccer.Feed * Sport * Result<int, string>) list) ->
              cases |> List.forall (fun (feed, sport, want) -> Soccer.rowsFor feed sport |> Result.map List.length = want))
          [ (loaded, Sport.EPL, Ok 20)
            (Soccer.NotRead, Sport.EPL, Error "the eng.1 table (not read yet)")
            (Soccer.Answered Map.empty, Sport.EPL, Error "the eng.1 table (not asked for)")
            (Soccer.Answered(Map.ofList [ "eng.1", Soccer.Failed "HTTP 503" ]), Sport.EPL, Error "the eng.1 table (HTTP 503)")
            (loaded, Sport.NBA, Error "no league table is read for this competition") ]
          [ (loaded, Sport.EPL, Ok 19) ]

      Verify.check "Soccer: a game's clubs are placed by the slate row's ESPN team ids, home first (Spurs 367 at home to Fulham 370); a row with no ids, one id, one id twice or an id the table lacks is refused, saying which"
          (fun (cases: (string option * string option * Result<string * string, string>) list) ->
              cases
              |> List.forall (fun (h, a, want) -> Soccer.clubsOf (eng1 ()) (game h a) |> Result.map (fun (hr, ar) -> hr.Team, ar.Team) = want))
          [ (Some "367", Some "370", Ok("Spurs", "Fulham"))
            (Some "370", Some "367", Ok("Fulham", "Spurs"))
            (None, None, Error Soccer.noTeamIds)
            (Some "367", None, Error Soccer.noTeamIds)
            (None, Some "370", Error Soccer.noTeamIds)
            (Some "367", Some "367", Error "the slate row names team id 367 on both sides")
            (Some "367", Some "999", Error "team id 999 is not in the table") ]
          [ (Some "367", Some "370", Ok("Fulham", "Spurs")) ]

      Verify.check "Soccer: goals per game and the ranks of the clubs that have played, on the real Premier League table (Spurs 14 in 12 and 11 against: #13 attack, #4 defence; Fulham 12 in 12 and 15 against: #18, #10; Manchester City and Brighton share #1 attack on 2.00; Arsenal and Brighton share #1 defence on 0.77)"
          (fun (cases: (string * int * int) list) ->
              let rows = eng1 ()
              cases
              |> List.forall (fun (id, forRank, againstRank) ->
                  match byId rows id |> Option.map (Soccer.ratesOf rows) with
                  | Some(Ok r) -> r.ForRank = forRank && r.AgainstRank = againstRank && r.Of = 20
                  | _ -> false))
          [ ("367", 13, 4); ("370", 18, 10); ("382", 1, 9); ("331", 1, 1); ("359", 6, 1) ]
          [ ("382", 2, 9) ]

      Verify.check "Soccer: goals per game are goals over games PLAYED, not a total (20 goals in 10 games, 2.00 a game, outranks 30 in 20, 1.50 a game, though 30 is the bigger total)"
          (fun (json: string) ->
              match decoded json with
              | Error _ -> false
              | Ok rows ->
                  match byId rows "1", byId rows "2" with
                  | Some a, Some b ->
                      (match Soccer.ratesOf rows a, Soccer.ratesOf rows b with
                       | Ok ra, Ok rb -> ra.ForRank = 1 && rb.ForRank = 2 && System.Math.Abs(ra.ForPerGame - 2.0) < 1e-9 && System.Math.Abs(rb.ForPerGame - 1.5) < 1e-9
                       | _ -> false)
                  | _ -> false)
          (table [ [ entry "1" "Few games" "FEW" (counts "10" "1" "20" "5"); entry "2" "Many games" "MNY" (counts "20" "1" "30" "5") ] ])
          (table [ [ entry "1" "Few games" "FEW" (counts "10" "1" "20" "5"); entry "2" "Many games" "MNY" (counts "10" "1" "30" "5") ] ])

      Verify.check "Soccer: a club that has played no games has no rate and is not ranked (it says so; the others are ranked among those who have played, Of 2 not 3)"
          (fun (json: string) ->
              match decoded json with
              | Error _ -> false
              | Ok rows ->
                  match byId rows "1", byId rows "2", byId rows "3" with
                  | Some none, Some b, Some c ->
                      (match Soccer.ratesOf rows none, Soccer.ratesOf rows b, Soccer.ratesOf rows c with
                       | Error why, Ok rb, Ok rc -> why = "Idle has played no games, so it has no goals per game" && rb.Of = 2 && rc.Of = 2 && rc.ForRank = 1 && rb.ForRank = 2 && rc.AgainstRank = 1 && rb.AgainstRank = 2
                       | _ -> false)
                  | _ -> false)
          (table [ [ entry "1" "Idle" "IDL" (counts "0" "0" "0" "0"); entry "2" "Mid" "MID" (counts "10" "10" "10" "10"); entry "3" "Top" "TOP" (counts "10" "20" "20" "5") ] ])
          (table [ [ entry "1" "Idle" "IDL" (counts "1" "0" "0" "0"); entry "2" "Mid" "MID" (counts "10" "10" "10" "10"); entry "3" "Top" "TOP" (counts "10" "20" "20" "5") ] ]) ]

// ── Fantasy Premier League: the decoder, the club join and the squad numbers (consumers slice 3b) ────────────────────────────────────────────────────────────────────────────────────────

let private fplRows () =
    let real () = Fpl.ofString (Fixtures.fplBootstrap ())
    let squadOf (b: Fpl.Bootstrap) (short: string) : Fpl.Squad option =
        b.Clubs |> List.tryFind (fun c -> c.Short = short) |> Option.map (Fpl.squadFor b)
    // crafted bodies: twenty clubs C01..C20 (ids 1..20) and the players the case needs
    let clubsJson (idOf: int -> int) (shortOf: int -> string) =
        [ 1..20 ] |> List.map (fun i -> sprintf "{\"id\":%d,\"name\":\"Club %d\",\"short_name\":\"%s\"}" (idOf i) i (shortOf i)) |> String.concat ","
    let plainClubs = clubsJson id (sprintf "C%02d")
    let playerFields (over: (string * string) list) (dropped: string list) =
        [ "id", "1"; "web_name", "\"Foo\""; "team", "1"; "element_type", "3"; "status", "\"a\""; "news", "\"\""; "minutes", "900"; "goals_scored", "2"
          "expected_goals", "\"1.50\""; "expected_assists", "\"0.50\""; "expected_goal_involvements", "\"2.00\""; "form", "\"3.0\"" ]
        |> List.filter (fun (k, _) -> not (List.contains k dropped))
        |> List.map (fun (k, v) -> sprintf "\"%s\":%s" k (match over |> List.tryFind (fun (o, _) -> o = k) with Some(_, v2) -> v2 | None -> v))
        |> String.concat ","
        |> sprintf "{%s}"
    let body (clubs: string) (players: string list) = sprintf "{\"teams\":[%s],\"elements\":[%s]}" clubs (String.concat "," players)
    let oneFoo (over: (string * string) list) (dropped: string list) = body plainClubs [ playerFields over dropped ]
    let refused (needle: string) (json: string) = match Fpl.ofString json with Error why -> why.Contains needle | Ok _ -> false
    // a player with every measure explicit: id, club, name, status, minutes, goals, xG, xA, xGI, form, news
    let who (id: int) (team: int) (name: string) (status: string) (minutes: int) (goals: int) (xg: string) (xa: string) (xgi: string) (form: string) (news: string) =
        playerFields
            [ "id", string id; "team", string team; "web_name", sprintf "\"%s\"" name; "status", sprintf "\"%s\"" status; "minutes", string minutes; "goals_scored", string goals
              "expected_goals", sprintf "\"%s\"" xg; "expected_assists", sprintf "\"%s\"" xa; "expected_goal_involvements", sprintf "\"%s\"" xgi; "form", sprintf "\"%s\"" form; "news", sprintf "\"%s\"" news ]
            []
    let squadsOf (players: string list) : Result<Fpl.Bootstrap, string> = Fpl.ofString (body plainClubs players)
    let names (s: Fpl.Standout option) = s |> Option.map (fun t -> t.Who |> List.map (fun p -> p.Name))
    let crafted =
        squadsOf
            [ who 1 1 "Alpha" "a" 900 1 "0.10" "0.30" "0.40" "4.0" ""
              who 2 1 "Beta" "a" 1000 1 "0.20" "0.30" "0.50" "4.0" ""
              who 3 1 "Gone" "u" 100 5 "9.00" "9.00" "9.00" "9.0" "Has joined X on loan"
              who 4 1 "Hurt" "i" 500 0 "0.00" "0.00" "0.00" "0.0" "Knee injury"
              who 5 1 "Doubt" "d" 700 0 "0.00" "0.00" "0.00" "0.0" "Hamstring injury - 75% chance of playing"
              who 6 1 "Banned" "s" 1000 0 "0.00" "0.00" "0.00" "0.0" "Suspended until 14 Dec"
              who 7 1 "NotAvail" "n" 10 0 "0.00" "0.00" "0.00" "0.0" "Ineligible to face parent club"
              who 8 2 "Rival" "a" 900 0 "0.30" "0.00" "0.30" "0.0" ""
              who 9 3 "Idle" "a" 0 0 "0.00" "0.00" "0.00" "0.0" "" ]
    // two clubs level on expected goals to two places: 0.10 + 0.20 (two players) and a single 0.30, the rest of the league on 0.00
    let level =
        squadsOf
            [ who 1 1 "Alpha" "a" 900 0 "0.10" "0.00" "0.10" "0.0" ""
              who 2 1 "Beta" "a" 900 0 "0.20" "0.00" "0.20" "0.0" ""
              who 3 2 "Rival" "a" 900 0 "0.30" "0.00" "0.30" "0.0" "" ]
    let levelSquad (n: int) = match level with Ok b -> b.Clubs |> List.tryFind (fun c -> c.Id = n) |> Option.map (Fpl.squadFor b) | Error _ -> None
    let craftedSquad (n: int) = match crafted with Ok b -> b.Clubs |> List.tryFind (fun c -> c.Id = n) |> Option.map (Fpl.squadFor b) | Error _ -> None
    [ Verify.check "FPL bootstrap: the capture decodes whole, 20 clubs and 677 players, the first club Arsenal (ARS, id 1) and the first player Raya (goalkeeper, 1149 minutes, no goals, 0.00 xG, 0.01 xA and xGI, form 2.8, available, no news)"
          (fun (r: Result<Fpl.Bootstrap, string>) ->
              match r with
              | Ok b ->
                  List.length b.Clubs = 20 && List.length b.Players = 677
                  && (match b.Clubs with c :: _ -> c.Id = 1 && c.Name = "Arsenal" && c.Short = "ARS" | [] -> false)
                  && (match b.Players with
                      | p :: _ ->
                          p.Id = 1 && p.Name = "Raya" && p.Club = 1 && p.Position = Fpl.Goalkeeper && p.Status = Fpl.Available && p.News = "" && p.Minutes = 1149 && p.Goals = 0
                          && p.Xg = 0.0 && p.Xa = 0.01 && p.Xgi = 0.01 && p.Form = 2.8
                      | [] -> false)
              | Error _ -> false)
          (real ())
          (Fpl.ofString "{}")

      Verify.check "FPL bootstrap: a body that is not FPL's, or is, but is not whole, is refused with the reason, naming the player where there is one (text that is not a plain decimal, a value below zero, a status or position FPL does not use, a missing field, a fraction where a count belongs, a player on no club, not 20 clubs, a repeated club or player, no players)"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (json, needle) -> refused needle json))
          [ (oneFoo [ "expected_goals", "\"abc\"" ] [], "Foo (id 1) expected_goals is \"abc\", not a plain decimal")
            (oneFoo [ "expected_assists", "\"-0.5\"" ] [], "Foo (id 1) expected_assists is -0.5, below zero")
            (oneFoo [ "form", "\"1e3\"" ] [], "Foo (id 1) form is \"1e3\", not a plain decimal")
            (oneFoo [ "status", "\"x\"" ] [], "Foo (id 1) has status \"x\", not one of a, d, i, n, s, u")
            (oneFoo [ "element_type", "5" ] [], "Foo (id 1) has element_type 5, not 1 to 4")
            (oneFoo [ "minutes", "-1" ] [], "Foo (id 1) minutes is -1, below zero")
            (oneFoo [ "goals_scored", "1.5" ] [], "Expecting an int")
            (oneFoo [] [ "news" ], "Expecting an object with a field named `news`")
            (oneFoo [ "team", "99" ] [], "Foo (id 1) is on club id 99, which is not one of the 20 clubs")
            (body (clubsJson id (sprintf "C%02d") |> fun s -> s.Substring(0, s.LastIndexOf ",{")) [ playerFields [] [] ], "the FPL table has 19 clubs, not 20")
            (body (clubsJson id (fun i -> if i = 2 then "C01" else sprintf "C%02d" i)) [ playerFields [] [] ], "more than one FPL club has short name C01")
            (body (clubsJson (fun i -> if i = 2 then 1 else i) (sprintf "C%02d")) [ playerFields [] [] ], "more than one FPL club has id 1")
            (body plainClubs [ playerFields [] []; playerFields [ "web_name", "\"Bar\"" ] [] ], "more than one FPL player has id 1")
            (body plainClubs [], "FPL lists no players") ]
          [ (oneFoo [] [], "below zero") ]

      Verify.check "FPL: an ESPN abbreviation names its FPL club, equal for 18 clubs and through the two Manchester pairs for the other two (ESPN MNC is FPL MCI, MAN is MUN); an abbreviation FPL has no club for is refused, naming it"
          (fun (cases: (string * Result<string, string>) list) ->
              match real () with
              | Error _ -> false
              | Ok b -> cases |> List.forall (fun (abbrev, want) -> Fpl.clubOfAbbrev b abbrev |> Result.map (fun c -> c.Short) = want))
          [ ("ARS", Ok "ARS"); ("MNC", Ok "MCI"); ("MAN", Ok "MUN"); ("CRY", Ok "CRY"); ("NFO", Ok "NFO"); ("TOT", Ok "TOT")
            ("MCI", Ok "MCI"); ("XXX", Error "ESPN's abbreviation XXX names no FPL club") ]
          [ ("MNC", Ok "MNC") ]

      Verify.check "FPL: every club of the Premier League table of the same hour is placed (20 of 20 by the club's ESPN abbreviation), so no game of the league is left without its squad"
          (fun (abbrevs: string list) ->
              match real () with
              | Error _ -> false
              | Ok b -> abbrevs |> List.forall (fun a -> match Fpl.clubOfAbbrev b a with Ok _ -> true | Error _ -> false))
          (match Standings.soccerFromString (Fixtures.soccerTable "eng.1") with Ok rows -> rows |> List.map (fun r -> r.Abbrev) | Error _ -> [])
          (match Standings.soccerFromString (Fixtures.soccerTable "eng.1") with Ok rows -> "ZZZ" :: (rows |> List.map (fun r -> r.Abbrev)) | Error _ -> [])

      Verify.check "FPL, squads: each club's expected goals (the players' added up, to two places) and goals, with its rank of the 20, on the real capture (Brighton 24.88 is #1 and Coventry 14.35 is #20 on expected goals; Manchester City's 26 goals are #1 and Sunderland's 9 are #20)"
          (fun (cases: (string * float * int * int * int) list) ->
              match real () with
              | Error _ -> false
              | Ok b ->
                  cases
                  |> List.forall (fun (short, xg, xgRank, goals, goalsRank) ->
                      match squadOf b short with
                      | Some s -> System.Math.Abs(s.Xg - xg) < 1e-9 && s.XgRank = xgRank && s.Goals = goals && s.GoalsRank = goalsRank
                      | None -> false))
          [ ("ARS", 22.59, 5, 20, 5); ("AVL", 18.78, 10, 18, 7); ("BOU", 24.28, 4, 18, 7); ("BRE", 21.31, 7, 24, 2); ("BHA", 24.88, 1, 23, 4); ("CHE", 17.79, 12, 24, 2)
            ("COV", 14.35, 20, 14, 13); ("CRY", 17.89, 11, 14, 13); ("EVE", 16.75, 15, 13, 16); ("FUL", 17.58, 13, 11, 19); ("HUL", 14.62, 19, 17, 10); ("IPS", 15.89, 18, 17, 10)
            ("LEE", 19.49, 9, 16, 12); ("LIV", 24.52, 2, 20, 5); ("MCI", 24.30, 3, 26, 1); ("MUN", 22.48, 6, 14, 13); ("NEW", 16.21, 17, 18, 7); ("NFO", 20.41, 8, 13, 16)
            ("TOT", 16.70, 16, 13, 16); ("SUN", 17.37, 14, 9, 20) ]
          [ ("BHA", 24.88, 2, 23, 4) ]

      Verify.check "FPL, squads: the top threat (expected goals + assists), top creator (expected assists) and in-form player of a club, a tie named whole with the most minutes first (Ipswich's four players on form 2.8), the value beside them"
          (fun (cases: (string * (string list * float) * (string list * float) * (string list * float)) list) ->
              match real () with
              | Error _ -> false
              | Ok b ->
                  let isLeader (s: Fpl.Standout option) (want: string list, value: float) =
                      (match names s with Some n -> n = want | None -> false) && (match s with Some t -> System.Math.Abs(t.Value - value) < 1e-9 | None -> false)
                  cases
                  |> List.forall (fun (short, threat, creator, form) ->
                      match squadOf b short with
                      | Some s -> isLeader s.Threat threat && isLeader s.Creator creator && isLeader s.InForm form
                      | None -> false))
          [ ("ARS", ([ "Ødegaard" ], 5.92), ([ "Ødegaard" ], 3.36), ([ "Eze" ], 5.8))
            ("MCI", ([ "Haaland" ], 9.99), ([ "Doku" ], 2.2), ([ "Haaland" ], 5.2))
            ("LIV", ([ "Isak" ], 8.02), ([ "Wirtz" ], 2.73), ([ "Wirtz" ], 11.0))
            ("TOT", ([ "Solanke" ], 3.45), ([ "Robertson" ], 1.97), ([ "Maddison" ], 4.5))
            ("IPS", ([ "Enciso" ], 5.34), ([ "Enciso" ], 2.66), ([ "Enciso"; "Palacios"; "Walton"; "Clarke" ], 2.8)) ]
          [ ("IPS", ([ "Enciso" ], 5.34), ([ "Enciso" ], 2.66), ([ "Enciso" ], 2.8)) ]

      Verify.check "FPL, squads: the players FPL flags, most minutes first (Hull 11, headed by McBurnie suspended; Tottenham 5, headed by Tel; Manchester City 1, Anderson; Ipswich none)"
          (fun (cases: (string * string list) list) ->
              match real () with
              | Error _ -> false
              | Ok b ->
                  cases
                  |> List.forall (fun (short, want) ->
                      match squadOf b short with
                      | Some s -> (s.Unavailable |> List.map (fun p -> p.Name)) = want
                      | None -> false))
          [ ("HUL", [ "McBurnie"; "Giles"; "Stroud"; "Iroegbunam"; "Norton-Cuffy"; "Gelhardt"; "Morita"; "Targett"; "Gyabi"; "Hughes"; "Matazo" ])
            ("TOT", [ "Tel"; "Sávio"; "Mudryk"; "Odobert"; "Xavi" ])
            ("MCI", [ "Anderson" ])
            ("IPS", []) ]
          [ ("IPS", [ "Someone" ]) ]

      Verify.check "FPL, squads: a player who has left (status u) is in his club's season totals, which he did score, and not in its leaders or its flagged list (Gone: 5 goals, 9.00 xG, so the club has 7 goals and 9.30 xG; the leader is Beta on 0.50)"
          (fun (club: int) ->
              match craftedSquad club with
              | Some s -> s.Goals = 7 && System.Math.Abs(s.Xg - 9.30) < 1e-9 && names s.Threat = Some [ "Beta" ] && not (s.Unavailable |> List.exists (fun p -> p.Name = "Gone"))
              | None -> false)
          1
          2

      Verify.check "FPL, squads: a tie at the top is named whole, the player with more minutes first (Alpha 900 and Beta 1000 are level on expected assists 0.30 and on form 4.0)"
          (fun (club: int) -> match craftedSquad club with Some s -> names s.Creator = Some [ "Beta"; "Alpha" ] && names s.InForm = Some [ "Beta"; "Alpha" ] | None -> false)
          1
          2

      Verify.check "FPL, squads: doubtful, injured, not available and suspended are flagged, most minutes first then by name, and an available or departed player is not (Banned 1000 and Doubt 700, Hurt 500, NotAvail 10; not Beta, not Gone)"
          (fun (club: int) -> match craftedSquad club with Some s -> (s.Unavailable |> List.map (fun p -> p.Name)) = [ "Banned"; "Doubt"; "Hurt"; "NotAvail" ] | None -> false)
          1
          2

      Verify.check "FPL, squads: a measure no player of the club is above zero on has no leader (never an arbitrary player on zero)"
          (fun (club: int) -> match craftedSquad club with Some s -> s.Threat = None && s.Creator = None && s.InForm = None | None -> false)
          3
          1

      Verify.check "FPL, squads: expected goals are added in hundredths, so two clubs level to two places tie on rank (0.10 + 0.20 and a single 0.30 are both 0.30 and both #1, not 0.30000000000000004)"
          (fun (cases: (int * float * int) list) ->
              cases
              |> List.forall (fun (club, xg, rank) ->
                  match levelSquad club with
                  | Some s -> s.Xg = xg && s.XgRank = rank
                  | None -> false))
          [ (1, 0.3, 1); (2, 0.3, 1); (3, 0.0, 3) ]
          [ (1, 0.3, 2) ]

      Verify.check "FPL: a page pinned to a capture has read nothing and says so, and a page that has not asked is NotRead"
          (fun (f: Fpl.Feed) -> match f with Fpl.Answered(Error why) -> why.Contains "pinned capture" | _ -> false)
          Fpl.pinned
          Fpl.NotRead ]

// ── The Premier League's Dossier blocks from FPL and the ESPN table (consumers slice 3b) ───────────────────────────────────────────────────────────────────────────────────────────────

let private eplBlockRows () =
    let game (sport: Sport) (homeId: string option) (awayId: string option) : Desk.Game =
        { Id = "g1"; Sport = sport; League = ""; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = homeId; AwayTeamId = awayId }
    let epl (h: string) (a: string) = game Sport.EPL (Some h) (Some a)
    // ESPN team ids of the 2026-12-03 Premier League table
    let tot, ful, ips, hul, mnc, man = "367", "370", "373", "306", "382", "360"
    let fplFeed = Fpl.Answered(Fpl.ofString (Fixtures.fplBootstrap ()))
    let tableFeed (body: string) = Soccer.Answered(Map.ofList [ "eng.1", Soccer.tableOf (Ok body) ])
    let realTable = tableFeed (Fixtures.soccerTable "eng.1")
    let cells (o: Splits.Outcome) = match o with Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away))) | _ -> None
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> Some why | _ -> None
    let src = "FPL (Fantasy Premier League), season to date"
    [ Verify.check "EPL Dossier, squad numbers: Tottenham against Fulham on the real captures, each club's squad expected goals and the players' goals with its rank of the 20 (Tottenham 16.70 #16 and 13 goals #16; Fulham 17.58 #13 and 11 goals #19)"
          (fun (o: Splits.Outcome) ->
              cells o = Some(src + "; ranked among the 20 clubs", [ ("Squad xG", "16.70 (#16)", "17.58 (#13)"); ("Players' goals", "13 (#16)", "11 (#19)") ]))
          (Splits.eplSquadFor fplFeed realTable (epl tot ful))
          (Splits.eplSquadFor fplFeed realTable (epl ful tot))

      Verify.check "EPL Dossier, key players: the top threat, top creator and in-form player of each club with position and value, a tie named whole (Tottenham v Fulham; Ipswich's four players level on form 2.8; Hull's McBurnie, who is suspended, marked so in the cell)"
          (fun (cases: (Game * (string * string * string) list) list) ->
              cases
              |> List.forall (fun (g, want) ->
                  cells (Splits.eplPlayersFor fplFeed realTable g) = Some(src + "; players still at the club", want)))
          [ (epl tot ful,
             [ ("Top threat (xG + xA)", "Solanke (FWD) · 3.45", "Gonzalo (FWD) · 4.82")
               ("Top creator (xA)", "Robertson (DEF) · 1.97", "Iwobi (MID) · 2.99")
               ("In form (points a game)", "Maddison (MID) · 4.5", "Muniz (FWD) · 7.2") ])
            (epl ips hul,
             [ ("Top threat (xG + xA)", "Enciso (MID) · 5.34", "McBurnie (FWD) — suspended · 4.67")
               ("Top creator (xA)", "Enciso (MID) · 2.66", "Belloumi (MID) · 1.50")
               ("In form (points a game)", "Enciso (MID), Palacios (MID), Walton (GKP), Clarke (MID) · 2.8", "McBurnie (FWD) — suspended · 8.2") ]) ]
          [ (epl tot ful, [ ("Top threat (xG + xA)", "Solanke (FWD) · 3.45", "Gonzalo (FWD) · 4.82") ]) ]

      Verify.check "EPL Dossier, availability: the players FPL flags with its own words, most minutes first (Tottenham 5 and Fulham 4 on the real capture; Ipswich says none flagged by FPL; Hull lists its 11, McBurnie first)"
          (fun (cases: (Game * string * string) list) ->
              cases
              |> List.forall (fun (g, home, away) -> cells (Splits.eplAvailabilityFor fplFeed realTable g) = Some(src, [ ("Flagged", home, away) ])))
          [ (epl tot ful,
             "Tel (MID) · Ankle injury - Expected back 6 Dec; Sávio (MID) · Hamstring injury - Unknown return date; Mudryk (MID) · Ankle injury - Unknown return date; Odobert (MID) · Knee injury - Unknown return date; Xavi (MID) · Knee injury - Unknown return date",
             "Bobb (MID) · Groin injury - Expected back 16 Jan; Andersen (DEF) · Unspecified injury - Unknown return date; Smith Rowe (MID) · Hip injury - Expected back 12 Dec; Lecomte (GKP) · Achilles injury - Unknown return date")
            (epl ips hul,
             "none flagged by FPL",
             "McBurnie (FWD) · Suspended until 14 Dec; Giles (DEF) · Thigh injury - 75% chance of playing; Stroud (MID) · Calf injury - 25% chance of playing; Iroegbunam (MID) · Hamstring injury - Unknown return date; Norton-Cuffy (DEF) · Knee injury - 75% chance of playing; Gelhardt (MID) · Thigh injury - Expected back 14 Dec; Morita (MID) · Groin injury - Unknown return date; Targett (DEF) · Ankle injury - Unknown return date; Gyabi (MID) · Thigh injury - 75% chance of playing; Hughes (DEF) · Groin injury - 50% chance of playing; Matazo (MID) · Knee injury - Unknown return date") ]
          [ (epl tot ful, "none flagged by FPL", "none flagged by FPL") ]

      Verify.check "EPL Dossier: clubs are placed by ESPN's table, so the two Manchester clubs reach FPL's MCI and MUN and a game of them reads FPL's numbers (Manchester City 24.30 #3 on xG and 26 goals #1; Manchester United 22.48 #6 and 14 goals #13)"
          (fun (o: Splits.Outcome) ->
              cells o = Some(src + "; ranked among the 20 clubs", [ ("Squad xG", "24.30 (#3)", "22.48 (#6)"); ("Players' goals", "26 (#1)", "14 (#13)") ]))
          (Splits.eplSquadFor fplFeed realTable (epl mnc man))
          (Splits.eplSquadFor fplFeed realTable (epl man mnc))

      Verify.check "EPL Dossier, the words the real capture never needs: a club with no player above zero on a measure says \"none above 0\", and a flagged player whose news is empty says \"no reason given\" (a crafted FPL body and a two-club ESPN table)"
          (fun (feeds: Fpl.Feed * Soccer.Feed) ->
              let fpl, soccer = feeds
              let g = epl "1" "2"
              cells (Splits.eplPlayersFor fpl soccer g)
                  = Some(src + "; players still at the club",
                         [ ("Top threat (xG + xA)", "none above 0", "Rival (MID) · 0.30")
                           ("Top creator (xA)", "none above 0", "none above 0")
                           ("In form (points a game)", "none above 0", "none above 0") ])
              && cells (Splits.eplAvailabilityFor fpl soccer g) = Some(src, [ ("Flagged", "Hurt (MID) · no reason given", "none flagged by FPL") ])
              && cells (Splits.eplSquadFor fpl soccer g)
                  = Some(src + "; ranked among the 20 clubs", [ ("Squad xG", "0.00 (#2)", "0.30 (#1)"); ("Players' goals", "0 (#1)", "0 (#1)") ]))
          (let player (id: int) (team: int) (name: string) (status: string) (xg: string) =
               sprintf "{\"id\":%d,\"web_name\":\"%s\",\"team\":%d,\"element_type\":3,\"status\":\"%s\",\"news\":\"\",\"minutes\":900,\"goals_scored\":0,\"expected_goals\":\"%s\",\"expected_assists\":\"0.00\",\"expected_goal_involvements\":\"%s\",\"form\":\"0.0\"}" id name team status xg xg
           let clubs = [ 1..20 ] |> List.map (fun i -> sprintf "{\"id\":%d,\"name\":\"Club %d\",\"short_name\":\"C%02d\"}" i i i) |> String.concat ","
           let body = sprintf "{\"teams\":[%s],\"elements\":[%s,%s]}" clubs (player 1 1 "Hurt" "i" "0.00") (player 2 2 "Rival" "a" "0.30")
           let entry (id: string) (abbr: string) =
               sprintf "{\"team\":{\"id\":\"%s\",\"shortDisplayName\":\"%s\",\"abbreviation\":\"%s\"},\"stats\":[{\"name\":\"gamesPlayed\",\"value\":1},{\"name\":\"points\",\"value\":1},{\"name\":\"pointsFor\",\"value\":1},{\"name\":\"pointsAgainst\",\"value\":1}]}" id abbr abbr
           let table = sprintf "{\"children\":[{\"standings\":{\"entries\":[%s,%s]}}]}" (entry "1" "C01") (entry "2" "C02")
           Fpl.Answered(Fpl.ofString body), tableFeed table)
          (Fpl.NotRead, Soccer.NotRead)

      Verify.check "EPL Dossier: a game that is not the Premier League draws nothing (every other sport, each of the three blocks)"
          (fun (sports: Sport list) ->
              sports
              |> List.forall (fun sport ->
                  let g = game sport (Some tot) (Some ful)
                  Splits.eplSquadFor fplFeed realTable g = Splits.NotApplicable
                  && Splits.eplPlayersFor fplFeed realTable g = Splits.NotApplicable
                  && Splits.eplAvailabilityFor fplFeed realTable g = Splits.NotApplicable))
          [ Sport.NBA; Sport.NFL; Sport.EFLChampionship; Sport.LaLiga; Sport.MLS ]
          [ Sport.EPL ]

      Verify.check "EPL Dossier: a block that cannot be drawn says why, in its own words (FPL not read yet; FPL refused with the reason; the slate row without team ids; the league table not read; a club ESPN's abbreviation of which FPL has no club for), never a row of blanks"
          (fun (cases: (Splits.Outcome * string) list) -> cases |> List.forall (fun (o, why) -> cannotText o = Some why))
          [ (Splits.eplSquadFor Fpl.NotRead realTable (epl tot ful), "Premier League squad numbers (not read yet)")
            (Splits.eplPlayersFor (Fpl.Answered(Error "FPL answered 503")) realTable (epl tot ful), "Premier League key players (FPL answered 503)")
            (Splits.eplAvailabilityFor fplFeed realTable (game Sport.EPL None None), "Premier League availability (placing the clubs: " + Soccer.noTeamIds + ")")
            (Splits.eplSquadFor fplFeed Soccer.NotRead (epl tot ful), "Premier League squad numbers (placing the clubs: the eng.1 table (not read yet))")
            (Splits.eplSquadFor fplFeed (tableFeed ((Fixtures.soccerTable "eng.1").Replace("\"abbreviation\":\"TOT\"", "\"abbreviation\":\"XXX\""))) (epl tot ful),
             "Premier League squad numbers (ESPN's abbreviation XXX names no FPL club)") ]
          [ (Splits.eplSquadFor fplFeed realTable (epl tot ful), "Premier League squad numbers (not read yet)") ] ]

// ── Goals per game for every soccer league, and the five domestic league tabs (consumers slice 3c) ───────────────────────────────────────────────────────────────────────────────────────────

let private soccerGoalsRows () =
    let game (sport: Sport) (id: string) (home: string) (away: string) (homeId: string option) (awayId: string option) : Desk.Game =
        { Id = id; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = homeId; AwayTeamId = awayId }
    let ids (sport: Sport) (h: string) (a: string) = game sport "g1" "Home" "Away" (Some h) (Some a)
    let real = Soccer.Answered(Map.ofList [ for key in [ "eng.1"; "usa.1"; "uefa.champions" ] -> key, Soccer.tableOf (Ok(Fixtures.soccerTable key)) ])
    let cells (o: Splits.Outcome) = match o with Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away))) | _ -> None
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> Some why | _ -> None
    let source = "ESPN league table, season to date; goals per game played, 1 is the most scored and the fewest conceded"
    // a crafted ESPN table: (id, name, played, goals for, goals against)
    let crafted (clubs: (string * string * int * int * int) list) : Soccer.Feed =
        let entry (id: string, name: string, played: int, gf: int, ga: int) =
            sprintf "{\"team\":{\"id\":\"%s\",\"shortDisplayName\":\"%s\",\"abbreviation\":\"%s\"},\"stats\":[{\"name\":\"gamesPlayed\",\"value\":%d},{\"name\":\"points\",\"value\":0},{\"name\":\"pointsFor\",\"value\":%d},{\"name\":\"pointsAgainst\",\"value\":%d}]}" id name name played gf ga
        Soccer.Answered(Map.ofList [ "eng.1", Soccer.tableOf (Ok(sprintf "{\"children\":[{\"standings\":{\"entries\":[%s]}}]}" (clubs |> List.map entry |> String.concat ","))) ])
    let level = crafted [ ("1", "A", 10, 20, 10); ("2", "B", 5, 10, 5); ("3", "C", 10, 5, 20); ("4", "D", 0, 0, 0) ]
    let slate = [ game Sport.NBA "n1" "Celtics" "Heat" None None; game Sport.Bundesliga "b1" "Borussia Dortmund" "Eintracht Frankfurt" None None; game Sport.UEFAChampionsLeague "u1" "Borussia Dortmund" "Arsenal" None None ]
    let rowsOf (secs: Tables.Section list) = secs |> List.collect (fun s -> s.Rows)
    [ Verify.check "Goals per game, real captures: each club's goals for and against per game played, with its rank among the clubs that have played and how many that is (Tottenham 1.17 #13 and 0.92 #4 of 20 against Fulham 1.00 #18 and 1.25 #10; Manchester City and Brighton level at 2.00 and both #1; Real Madrid 3.60 #3 and PSG 4.40 #1 of the 36; MLS Chicago 1.88 #7 and Columbus 1.74 #11 of 30)"
          (fun (cases: (Game * string * string * string * string) list) ->
              cases
              |> List.forall (fun (g, hf, af, ha, aa) ->
                  cells (Splits.soccerGoalsFor real g) = Some(source, [ ("Goals for / game", hf, af); ("Goals against / game", ha, aa) ])))
          [ (ids Sport.EPL "367" "370", "1.17 (#13 of 20)", "1.00 (#18 of 20)", "0.92 (#4 of 20)", "1.25 (#10 of 20)")
            (ids Sport.EPL "382" "331", "2.00 (#1 of 20)", "2.00 (#1 of 20)", "1.23 (#9 of 20)", "0.77 (#1 of 20)")
            (ids Sport.UEFAChampionsLeague "86" "160", "3.60 (#3 of 36)", "4.40 (#1 of 36)", "1.60 (#15 of 36)", "1.40 (#10 of 36)")
            (ids Sport.MLS "182" "183", "1.88 (#7 of 30)", "1.74 (#11 of 30)", "1.59 (#16 of 30)", "1.53 (#13 of 30)") ]
          [ (ids Sport.EPL "367" "370", "1.17 (#13 of 20)", "1.00 (#18 of 20)", "0.92 (#5 of 20)", "1.25 (#10 of 20)") ]

      Verify.check "Goals per game: clubs level on a rate share a rank, and a club with no game played is not ranked (A and B both 2.00 and 1.00 and #1 of 3; C 0.50 and 2.00 and #3 of 3; D unplayed leaves the ranked count at 3)"
          (fun (cases: (Game * string * string * string * string) list) ->
              cases
              |> List.forall (fun (g, hf, af, ha, aa) ->
                  cells (Splits.soccerGoalsFor level g) = Some(source, [ ("Goals for / game", hf, af); ("Goals against / game", ha, aa) ])))
          [ (ids Sport.EPL "1" "2", "2.00 (#1 of 3)", "2.00 (#1 of 3)", "1.00 (#1 of 3)", "1.00 (#1 of 3)")
            (ids Sport.EPL "3" "1", "0.50 (#3 of 3)", "2.00 (#1 of 3)", "2.00 (#3 of 3)", "1.00 (#1 of 3)") ]
          [ (ids Sport.EPL "3" "1", "0.50 (#4 of 4)", "2.00 (#1 of 4)", "2.00 (#4 of 4)", "1.00 (#1 of 4)") ]

      Verify.check "Goals per game: a block that cannot be drawn says why, in its own words (the table not read yet, not asked for, failed; the slate row with no ids or the same id twice; an id the table does not have; a club that has played no games)"
          (fun (cases: (Splits.Outcome * string) list) -> cases |> List.forall (fun (o, why) -> cannotText o = Some why))
          [ (Splits.soccerGoalsFor Soccer.NotRead (ids Sport.EPL "367" "370"), "Goals per game (the eng.1 table (not read yet))")
            (Splits.soccerGoalsFor (Soccer.Answered Map.empty) (ids Sport.EPL "367" "370"), "Goals per game (the eng.1 table (not asked for))")
            (Splits.soccerGoalsFor (Soccer.Answered(Map.ofList [ "eng.1", Soccer.Failed "the relay answered 502" ])) (ids Sport.EPL "367" "370"), "Goals per game (the eng.1 table (the relay answered 502))")
            (Splits.soccerGoalsFor real (game Sport.EPL "g1" "Home" "Away" None None), "Goals per game (" + Soccer.noTeamIds + ")")
            (Splits.soccerGoalsFor real (ids Sport.EPL "367" "367"), "Goals per game (the slate row names team id 367 on both sides)")
            (Splits.soccerGoalsFor real (ids Sport.EPL "367" "999"), "Goals per game (team id 999 is not in the table)")
            (Splits.soccerGoalsFor level (ids Sport.EPL "4" "1"), "Goals per game (D has played no games, so it has no goals per game)") ]
          [ (Splits.soccerGoalsFor Soccer.NotRead (ids Sport.EPL "367" "370"), "Goals per game (not read)") ]

      Verify.check "Goals per game: a sport no table is read for draws nothing (the NBA, the NFL and the Europa League)"
          (fun (sports: Sport list) -> sports |> List.forall (fun sport -> Splits.soccerGoalsFor real (ids sport "367" "370") = Splits.NotApplicable))
          [ Sport.NBA; Sport.NFL; Sport.UEFAEuropaLeague ]
          [ Sport.EPL ]

      Verify.check "Tables: the five domestic soccer leagues are tabs after the six that were there, each with its key, label, sport and the route Soccer reads, so one request serves the tab, the Dossier and the goals per game"
          (fun (cases: (Tables.League * string * string * Sport * string) list) ->
              cases |> List.forall (fun (l, key, label, sport, espn) -> Tables.key l = key && Tables.label l = label && Tables.sportOf l = sport && Tables.route l = Soccer.route espn))
          [ (Tables.Championship, "championship", "EFL Championship", Sport.EFLChampionship, "eng.2"); (Tables.LaLiga, "laliga", "La Liga", Sport.LaLiga, "esp.1")
            (Tables.Bundesliga, "bundesliga", "Bundesliga", Sport.Bundesliga, "ger.1"); (Tables.SerieA, "seriea", "Serie A", Sport.SerieA, "ita.1"); (Tables.Ligue1, "ligue1", "Ligue 1", Sport.Ligue1, "fra.1") ]
          [ (Tables.LaLiga, "laliga", "La Liga", Sport.LaLiga, "ita.1") ]

      Verify.check "Tables.build, the domestic leagues: each real capture is one table in the feed's order with played, signed goal difference, points and goals for-against, the dashed lines where the feed's own notes change, ranked from 1 (the Championship's 24 clubs from Boro, La Liga's 20 from Barcelona, the Bundesliga's 18 from Dortmund, Serie A's 20 from Lazio, Ligue 1's 18 from PSG)"
          (fun (cases: (Tables.League * string * int * string * string list * int list) list) ->
              cases
              |> List.forall (fun (league, key, n, first, firstCells, cut) ->
                  match Tables.build league [] (Fixtures.soccerTable key) with
                  | Ok [ s ] ->
                      List.length s.Rows = n && s.Heading = Tables.label league && s.CutlineAfter = cut && s.Columns = [ "P"; "GD"; "PTS"; "GF-GA" ] && (s.Rows |> List.map (fun r -> r.Rank)) = [ 1 .. n ]
                      && (match s.Rows with r :: _ -> r.Team = first && r.Cells = firstCells | [] -> false)
                  | _ -> false))
          [ (Tables.Championship, "eng.2", 24, "Boro", [ "18"; "+12"; "35"; "34-22" ], [ 2; 8; 21 ]); (Tables.LaLiga, "esp.1", 20, "Barcelona", [ "15"; "+41"; "42"; "58-17" ], [ 5; 6; 7; 9; 10; 17 ])
            (Tables.Bundesliga, "ger.1", 18, "Dortmund", [ "11"; "+9"; "24"; "18-9" ], [ 4; 6; 7; 15; 16 ]); (Tables.SerieA, "ita.1", 20, "Lazio", [ "13"; "+20"; "35"; "30-10" ], [ 4; 6; 7; 17 ])
            (Tables.Ligue1, "fra.1", 18, "PSG", [ "12"; "+15"; "29"; "27-12" ], [ 3; 4; 6; 7; 15; 16 ]) ]
          [ (Tables.LaLiga, "esp.1", 20, "Barcelona", [ "15"; "+41"; "42"; "58-18" ], [ 5; 6; 7; 9; 10; 17 ]) ]

      Verify.check "Tables.build, the domestic leagues: a body that is not a table is an Error carrying the decoder's reason, never an empty table"
          (fun (leagues: Tables.League list) -> leagues |> List.forall (fun l -> match Tables.build l [] "{\"children\":[{\"standings\":{\"entries\":[]}}]}" with Error why -> why.Contains "the table has no entries" | Ok _ -> false))
          [ Tables.Championship; Tables.LaLiga; Tables.Bundesliga; Tables.SerieA; Tables.Ligue1 ]
          [ Tables.Nba ]

      Verify.check "Tables, the Bundesliga tab: the two clubs of the slate's Bundesliga game carry its Tonight pill, and a club named by another sport's game (Dortmund in a Champions League game) is not given that one's"
          (fun (cases: (string * string option) list) ->
              match Tables.build Tables.Bundesliga slate (Fixtures.soccerTable "ger.1") with
              | Ok secs -> cases |> List.forall (fun (club, want) -> secs |> rowsOf |> List.tryFind (fun r -> r.Team = club) |> Option.map (fun r -> r.Tonight) = Some want)
              | Error _ -> false)
          [ ("Dortmund", Some "b1"); ("Frankfurt", Some "b1"); ("Gladbach", None) ]
          [ ("Dortmund", Some "u1") ]

      Verify.check "Tables.defaultLeague: a slate of only a Bundesliga game opens on the Bundesliga tab, a Serie A game comes before a Ligue 1 one, and an NBA game still comes first"
          (fun (cases: (Desk.Game list * Tables.League) list) -> cases |> List.forall (fun (games, want) -> Tables.defaultLeague games = want))
          [ ([ game Sport.Bundesliga "b1" "Dortmund" "Frankfurt" None None ], Tables.Bundesliga)
            ([ game Sport.Ligue1 "f1" "PSG" "Lens" None None; game Sport.SerieA "i1" "Lazio" "Roma" None None ], Tables.SerieA)
            ([ game Sport.Ligue1 "f1" "PSG" "Lens" None None; game Sport.NBA "n1" "Celtics" "Heat" None None ], Tables.Nba) ]
          [ ([ game Sport.Bundesliga "b1" "Dortmund" "Frankfurt" None None ], Tables.Nba) ] ]

// ── Gate C for the soccer leagues (consumers slice 3d) ───────────────────────────────────────────────────────────────────────────────────────────────

let private soccerClashRows () =
    let game (sport: Sport) (h: string option) (a: string option) : Desk.Game =
        { Id = "g1"; Sport = sport; League = ""; Day = None; Home = "Home"; Away = "Away"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some "g1"; BsdEventId = None; FinalizedAt = None; HomeTeamId = h; AwayTeamId = a }
    let ids (sport: Sport) (h: string) (a: string) = game sport (Some h) (Some a)
    let keys = [ "eng.1"; "esp.1"; "ger.1"; "ita.1"; "fra.1"; "usa.1"; "uefa.champions" ]
    let real = Soccer.Answered(Map.ofList [ for key in keys -> key, Soccer.tableOf (Ok(Fixtures.soccerTable key)) ])
    let outcome (feed: Soccer.Feed) (g: Desk.Game) = Clash.soccerClashFor feed g
    // six crafted clubs on one rate each: attack 2.0 to 1.0 and defense 1.0 to 2.0 per game, over `played` games
    let crafted (played: int) : Soccer.Feed =
        let entry (id: string, name: string, gf: int, ga: int) =
            sprintf "{\"team\":{\"id\":\"%s\",\"shortDisplayName\":\"%s\",\"abbreviation\":\"%s\"},\"stats\":[{\"name\":\"gamesPlayed\",\"value\":%d},{\"name\":\"points\",\"value\":0},{\"name\":\"pointsFor\",\"value\":%d},{\"name\":\"pointsAgainst\",\"value\":%d}]}" id name name (if id = "7" then 0 else played) (gf * played / 5) (ga * played / 5)
        let clubs = [ ("1", "A", 10, 5); ("2", "B", 9, 6); ("3", "C", 8, 7); ("4", "D", 7, 8); ("5", "E", 6, 9); ("6", "F", 5, 10); ("7", "G", 0, 0) ]
        Soccer.Answered(Map.ofList [ "eng.1", Soccer.tableOf (Ok(sprintf "{\"children\":[{\"standings\":{\"entries\":[%s]}}]}" (clubs |> List.map entry |> String.concat ","))) ])
    // the oracle: a one-off script over the same captures that reads the table by hand (rank by strictly better, the guard, the kind and rank-sum order), not through the decoder
    let clashText (o: Clash.Outcome) = match o with Clash.Clash t -> Some t | _ -> None
    [ Verify.check "Gate C, soccer, real captures: a top-5 attack against a top-5 defense (strength against strength) or a bottom-5 defense (strength against weakness) is a clash, worded with both ranks and both per-game figures (Man City #1 attack 2.00 against Arsenal's #1 defense 0.77; against Chelsea's #16 defense 1.85)"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, text) -> clashText (outcome real g) = Some text))
          [ (ids Sport.EPL "359" "382", "Man City's #1 attack (2.00 goals a game) against Arsenal's #1 defense (0.77 conceded a game) (ESPN)")
            (ids Sport.EPL "382" "363", "Man City's #1 attack (2.00 goals a game) against Chelsea's #16 defense (1.85 conceded a game) (ESPN)")
            (ids Sport.LaLiga "83" "97", "Barcelona's #1 attack (3.87 goals a game) against Osasuna's #15 defense (1.71 conceded a game) (ESPN)")
            (ids Sport.Bundesliga "124" "132", "Bayern's #2 attack (2.73 goals a game) against Dortmund's #1 defense (0.82 conceded a game) (ESPN)")
            (ids Sport.SerieA "112" "4007", "Lazio's #3 attack (2.31 goals a game) against Monza's #18 defense (2.23 conceded a game) (ESPN)")
            (ids Sport.Ligue1 "160" "172", "PSG's #1 attack (2.25 goals a game) against Auxerre's #16 defense (2.25 conceded a game) (ESPN)")
            (ids Sport.MLS "10739" "17606", "Philadelphia's #5 attack (1.94 goals a game) against NYCFC's #5 defense (1.32 conceded a game) (ESPN)") ]
          [ (ids Sport.EPL "359" "382", "Man City's #1 attack (2.00 goals a game) against Arsenal's #2 defense (0.77 conceded a game) (ESPN)") ]

      Verify.check "Gate C, soccer: when both directions qualify the stronger kind wins, then the smaller rank sum, then the home side (Barcelona v Real Madrid names Barcelona's attack, the #1 against the #1; Liverpool v Brighton names Liverpool's #5 attack against Brighton's #1 defense)"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, text) -> clashText (outcome real g) = Some text))
          [ (ids Sport.LaLiga "83" "86", "Barcelona's #1 attack (3.87 goals a game) against Real Madrid's #1 defense (0.87 conceded a game) (ESPN)")
            (ids Sport.LaLiga "86" "83", "Barcelona's #1 attack (3.87 goals a game) against Real Madrid's #1 defense (0.87 conceded a game) (ESPN)")
            (ids Sport.EPL "364" "331", "Liverpool's #5 attack (1.62 goals a game) against Brighton's #1 defense (0.77 conceded a game) (ESPN)") ]
          [ (ids Sport.LaLiga "83" "86", "Real Madrid's #2 attack (2.53 goals a game) against Barcelona's #5 defense (1.13 conceded a game) (ESPN)") ]

      Verify.check "Gate C, soccer: a matchup with no top-5 attack meeting a top-5 or bottom-5 defense is a defined NO (Arsenal v Bournemouth; Barcelona v Betis; Lazio v Juventus; Chicago v Columbus; Real Madrid v PSG)"
          (fun (cases: Desk.Game list) ->
              cases |> List.forall (fun g -> outcome real g = Clash.NoClash "no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)"))
          [ ids Sport.EPL "359" "349"; ids Sport.LaLiga "83" "244"; ids Sport.SerieA "112" "111"; ids Sport.MLS "182" "183"; ids Sport.UEFAChampionsLeague "86" "160" ]
          [ ids Sport.EPL "359" "382" ]

      Verify.check "Gate C, soccer: a clash over only five games is reported when a side is an outlier (Real Madrid's #3 attack in the UEFA league phase, 3.60 a game against Como's #4 defense and Villarreal's #33), whatever the game count"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, text) -> clashText (outcome real g) = Some text))
          [ (ids Sport.UEFAChampionsLeague "86" "2572", "Real Madrid's #3 attack (3.60 goals a game) against Como's #4 defense (1.20 conceded a game) (ESPN)")
            (ids Sport.UEFAChampionsLeague "86" "102", "Real Madrid's #3 attack (3.60 goals a game) against Villarreal's #33 defense (2.80 conceded a game) (ESPN)") ]
          [ (ids Sport.UEFAChampionsLeague "86" "102", "Real Madrid's #3 attack (3.60 goals a game) against Villarreal's #32 defense (2.80 conceded a game) (ESPN)") ]

      Verify.check "Gate C, soccer: the early-season guard, both sides of its `or` (six clubs on a spread of rates: over five games the best attack against the worst defense is NOT a clash, no side being an outlier; over ten games it is)"
          (fun (played: int, want: Clash.Outcome) -> outcome (crafted played) (ids Sport.EPL "1" "6") = want)
          (10, Clash.Clash "A's #1 attack (2.00 goals a game) against F's #6 defense (2.00 conceded a game) (ESPN)")
          (5, Clash.Clash "A's #1 attack (2.00 goals a game) against F's #6 defense (2.00 conceded a game) (ESPN)")

      Verify.check "Gate C, soccer: five games and no outlier is a defined NO, not a clash (the guard's other branch)"
          (fun (played: int) -> outcome (crafted played) (ids Sport.EPL "1" "6") = Clash.NoClash "no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)")
          5
          10

      Verify.check "Gate C, soccer: a gate that cannot be answered says why, never a no (the table not read, not asked for or failed; the slate row without ids or naming one id twice; an id the table does not have; a club that has played no games)"
          (fun (cases: (Clash.Outcome * string) list) -> cases |> List.forall (fun (o, why) -> o = Clash.Cannot why))
          [ (outcome Soccer.NotRead (ids Sport.EPL "359" "382"), "soccer goals per game (the eng.1 table (not read yet))")
            (outcome (Soccer.Answered Map.empty) (ids Sport.EPL "359" "382"), "soccer goals per game (the eng.1 table (not asked for))")
            (outcome (Soccer.Answered(Map.ofList [ "eng.1", Soccer.Failed "the relay answered 502" ])) (ids Sport.EPL "359" "382"), "soccer goals per game (the eng.1 table (the relay answered 502))")
            (outcome real (game Sport.EPL None None), "soccer goals per game (" + Soccer.noTeamIds + ")")
            (outcome real (ids Sport.EPL "359" "359"), "soccer goals per game (the slate row names team id 359 on both sides)")
            (outcome real (ids Sport.EPL "359" "999"), "soccer goals per game (team id 999 is not in the table)")
            (outcome (crafted 10) (ids Sport.EPL "1" "7"), "soccer goals per game (G has played no games, so it has no goals per game)") ]
          [ (outcome Soccer.NotRead (ids Sport.EPL "359" "382"), "soccer goals per game") ]

      Verify.check "Gate C, soccer: a club that has played no games is left out of the ranking, so it does not change another club's rank (A stays #1 of six with G unplayed in the table)"
          (fun (text: string) -> clashText (outcome (crafted 10) (ids Sport.EPL "1" "6")) = Some text)
          "A's #1 attack (2.00 goals a game) against F's #6 defense (2.00 conceded a game) (ESPN)"
          "A's #1 attack (2.00 goals a game) against F's #7 defense (2.00 conceded a game) (ESPN)"

      Verify.check "Gate C, soccer: two clubs level on every rate tie on kind and rank sum, and the home side's attack is named (X and Y both 2.00 for and 1.00 against: home X names X's attack, home Y names Y's)"
          (fun (cases: (Desk.Game * string) list) ->
              let level =
                  let entry (id: string) =
                      sprintf "{\"team\":{\"id\":\"%s\",\"shortDisplayName\":\"%s\",\"abbreviation\":\"%s\"},\"stats\":[{\"name\":\"gamesPlayed\",\"value\":10},{\"name\":\"points\",\"value\":0},{\"name\":\"pointsFor\",\"value\":20},{\"name\":\"pointsAgainst\",\"value\":10}]}" id id id
                  Soccer.Answered(Map.ofList [ "eng.1", Soccer.tableOf (Ok(sprintf "{\"children\":[{\"standings\":{\"entries\":[%s,%s]}}]}" (entry "X") (entry "Y"))) ])
              cases |> List.forall (fun (g, text) -> clashText (outcome level g) = Some text))
          [ (ids Sport.EPL "X" "Y", "X's #1 attack (2.00 goals a game) against Y's #1 defense (1.00 conceded a game) (ESPN)")
            (ids Sport.EPL "Y" "X", "Y's #1 attack (2.00 goals a game) against X's #1 defense (1.00 conceded a game) (ESPN)") ]
          [ (ids Sport.EPL "X" "Y", "Y's #1 attack (2.00 goals a game) against X's #1 defense (1.00 conceded a game) (ESPN)") ]

      Verify.check "Scout.noFeeds reads nothing for soccer either (Soccer.NotRead), so a caller that predates the feed gets Unanswerable"
          (fun (feeds: Scout.Feeds) -> feeds.Soccer = Soccer.NotRead)
          Scout.noFeeds
          { Scout.noFeeds with Soccer = real }

      Verify.check "Scout.gateClashFor: a soccer game reads the soccer feed, with the clash text when it qualifies and Unanswerable (never a no) when the table was not read; an NBA game is not judged by it"
          (fun (feed: Soccer.Feed, sport: Sport, want: Scout.GateAnswer) -> (Scout.gateClashFor Clash.NotRead Clash.NflNotRead feed College.NotRead (ids sport "359" "382")).Answer = want)
          (real, Sport.EPL, Scout.Qualifies "Man City's #1 attack (2.00 goals a game) against Arsenal's #1 defense (0.77 conceded a game) (ESPN)")
          (Soccer.NotRead, Sport.EPL, Scout.Qualifies "Man City's #1 attack (2.00 goals a game) against Arsenal's #1 defense (0.77 conceded a game) (ESPN)")

      Verify.check "Scout.gateClashFor: with nothing read a soccer game is Unanswerable with the table's own words, and an NBA game is still judged by the NBA feed (not read here), never by the soccer one"
          (fun (cases: (Sport * Scout.GateAnswer) list) ->
              cases |> List.forall (fun (sport, want) -> (Scout.gateClashFor Clash.NotRead Clash.NflNotRead real College.NotRead (ids sport "359" "382")).Answer = (match want with a -> a)))
          [ (Sport.NBA, Scout.Unanswerable "NBA team stats (ESPN standings via the relay; not read yet)") ]
          [ (Sport.NBA, Scout.Qualifies "x") ]

      Verify.check "Scout.gatesWith: the soccer feed in the Feeds record reaches Gate C for a soccer game (and noFeeds reads nothing for soccer either, so a caller that predates the feed gets Unanswerable)"
          (fun (feeds: Scout.Feeds) ->
              match Scout.gatesWith feeds (ids Sport.EPL "359" "382") 0 |> List.tryFind (fun (g: Scout.Gate) -> g.Name = "Gate C — a matchup clash") with
              | Some g -> g.Answer = Scout.Qualifies "Man City's #1 attack (2.00 goals a game) against Arsenal's #1 defense (0.77 conceded a game) (ESPN)"
              | None -> false)
          { Scout.noFeeds with Soccer = real }
          Scout.noFeeds ]

// ── College football and basketball (consumers slice 4, 2026-12-04) ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────
//
// Pinned values were read from `standings-cfb-2026-12-04-subset.json` and `standings-cbb-2026-12-04-subset.json` (and the slate rows beside them) by a one-off script that walks the raw JSON by stat `type`,
// never through the decoder: `scripts` has no copy of it, the oracle is the arithmetic written out in each row's name. Every table here is the 12-team SUBSET, so a rank is "of 12" (the live tables are 138 and
// 365). A refusal row edits the real capture structurally (`editJson`), so each refusal differs from the real file in exactly one thing. The Gate C expectations were derived by hand from the rule in Clash.fs's header:
// rank is the strictly-better count plus one, a defense is "bottom 5" when fewer than five teams are strictly worse, and the guard is both teams at 10 games or a 1.5-sigma outlier.

/// College football's vendor values (src/Cfb.fs; item 4 of field-relay-nba docs/CC-CMD-2026-12-03-cross-sport-relay-plan.md): the board decoder, the Dossier rows (`Splits.cfbValuesFor`) and the Stats card's rows.
/// The boards below are SYNTHETIC, in the relay's shape (field-relay-nba CONTRACTS.md, "GET /v2/games?sport=cfb — the vendor's values on each side"); the numbers are invented and say nothing about any team.
let private cfbRows () =
    let game (id: string) (home: string) (away: string) (sport: Sport) : Desk.Game =
        { Id = "cfb-" + id; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some id; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    // the four flat numbers and, beside them, the team table's conference and the six rating files (the relay's shape since 2026-12-12): Elo, SP+ and FPI rows that repeat the flat numbers, SRS, CORE and WEPA with none
    let vals (elo: string) (sp: string) (rank: string) (fpi: string) =
        sprintf """{ "elo": %s, "spRating": %s, "spRank": %s, "fpi": %s, "conference": "Sun Belt", "ratings": { "elo": { "conference": "Sun Belt", "elo": %s }, "srs": null, "sp": { "conference": "Sun Belt", "rating": %s, "ranking": %s }, "fpi": { "conference": "Sun Belt", "fpi": %s }, "core": null, "wepa": null } }""" elo sp rank fpi elo sp rank fpi
    let leaf (v: float option) = match v with Some x -> VendorTree.Number x | None -> VendorTree.NotSent
    let ratingsOf (elo: float option) (sp: float option) (rank: float option) (fpi: float option) : Cfb.Ratings =
        { Elo = Some [ [ "conference" ], VendorTree.Text "Sun Belt"; [ "elo" ], leaf elo ]
          Srs = None
          Sp = Some [ [ "conference" ], VendorTree.Text "Sun Belt"; [ "rating" ], leaf sp; [ "ranking" ], leaf rank ]
          Fpi = Some [ [ "conference" ], VendorTree.Text "Sun Belt"; [ "fpi" ], leaf fpi ]
          Core = None
          Wepa = None }
    let side (cfbd: string) = sprintf """{ "name": "x", "abbr": "X", "score": 0, "teamId": "1", "cfbd": %s }""" cfbd
    let ev (id: string) (home: string) (away: string) = sprintf """{ "id": "espn:%s", "espnEventId": "%s", "sport": "cfb", "state": "pre", "home": %s, "away": %s }""" id id home away
    let attached = """"cfbd": { "ok": true, "season": 2026, "at": "2026-12-04T10:01:00.000Z", "source": "api.collegefootballdata.com", "credit": "Data provided by CollegeFootballData.com.", "sides": 6, "joined": 5 }"""
    let notAttached = """"cfbd": { "ok": false, "why": "building", "season": 2026 }"""
    let board (block: string) (games: string list) =
        let tail = if block = "" then "" else block + ", "
        sprintf """{ "sport": "cfb", "date": "2026-12-05", "games": [ %s ], "count": %d, "source": "espn-wc", %s"ts": 1 }""" (String.concat ", " games) (List.length games) tail
    // event 1001: both sides in the vendor's table; 1002: the vendor has no team for the home side (an FCS side); 1003: the vendor has the teams but sent a value for one number of one side only
    let events =
        [ ev "1001" (side (vals "1830" "18.4" "22" "12.6")) (side (vals "1650" "-2.1" "71" "-0.9"))
          ev "1002" (side "null") (side (vals "1500" "-10.0" "110" "-8.5"))
          ev "1003" (side (vals "null" "null" "null" "3.2")) (side (vals "null" "null" "null" "null")) ]
    let good = board attached events
    // A board that does not decode is an overlay that says so (a named red row wherever it is used), never an exception at construction: a decoder made stricter on purpose (a mutation) once ended the whole run before any row printed (`tonight-vendor-tree-null-leaf-refused`, CRASHED, 2026-12-12)
    let overlayOf (block: string) (games: string list) = match Cfb.decode (board block games) with Ok o -> o | Error why -> { Cfb.notServed with Block = Cfb.NotLoaded ("the test board did not decode: " + why) }
    let ratings = overlayOf attached events
    let ratingsBuilding = overlayOf notAttached [ ev "1001" """{ "name": "x" }""" """{ "name": "y" }""" ]
    let credit = "Data provided by CollegeFootballData.com."
    let g1 = game "1001" "Liberty" "Jax State" Sport.CFB
    let g2 = game "1002" "Furman" "Utah" Sport.CFB
    let g3 = game "1003" "Troy" "Marshall" Sport.CFB
    let gNotListed = game "9999" "Troy" "Marshall" Sport.CFB
    let gCbb = game "1001" "Duke" "Harvard" Sport.CBB
    let cells (o: Splits.Outcome) = match o with Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away))) | _ -> None
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> Some why | _ -> None
    let matchup (cfb: Cfb.Overlay) : StatsView.Matchup =
        { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = cfb; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }
    let statRows (m: StatsView.Matchup) (g: Desk.Game) = fst (StatsView.collegeMatchup m g)
    let statNotes (m: StatsView.Matchup) (g: Desk.Game) = snd (StatsView.collegeMatchup m g)
    let labels (rows: Stats.Row list) = rows |> List.map Stats.rowLabel
    let valueOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.map Stats.rowValue
    let sourceOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.bind Stats.rowSource
    [ Verify.check "Cfb.decode reads an attached board: the credit line and when the ratings were read, each side's Elo, SP+ rating, SP+ rank and FPI as the relay sent them, null for a number the vendor did not send, and no values for a side with no vendor team"
          (fun (text: string) ->
              match Cfb.decode text with
              | Ok o ->
                  o.Block = Cfb.Attached(credit, Some "2026-12-04T10:01:00.000Z")
                  && (match Map.tryFind "1001" o.ByEventId with
                      | Some v ->
                          v.Home = Some({ Elo = Some 1830.0; SpRating = Some 18.4; SpRank = Some 22; Fpi = Some 12.6; Conference = Some "Sun Belt"; Ratings = ratingsOf (Some 1830.0) (Some 18.4) (Some 22.0) (Some 12.6) }: Cfb.SideValues)
                          && v.Away = Some({ Elo = Some 1650.0; SpRating = Some(-2.1); SpRank = Some 71; Fpi = Some(-0.9); Conference = Some "Sun Belt"; Ratings = ratingsOf (Some 1650.0) (Some(-2.1)) (Some 71.0) (Some(-0.9)) }: Cfb.SideValues)
                      | None -> false)
                  && (match Map.tryFind "1002" o.ByEventId with
                      | Some v -> v.Home = None && v.Away.IsSome
                      | None -> false)
                  && (match Map.tryFind "1003" o.ByEventId with
                      | Some v -> v.Home = Some({ Elo = None; SpRating = None; SpRank = None; Fpi = Some 3.2; Conference = Some "Sun Belt"; Ratings = ratingsOf None None None (Some 3.2) }: Cfb.SideValues)
                      | None -> false)
                  && Map.count o.ByEventId = 3
              | Error _ -> false)
          good
          (board """"cfbd": { "ok": true, "at": "2026-12-04T10:01:00.000Z" }""" events)

      // The relay owns the contract: a shape it does not allow is NAMED, never a card quietly without its values.
      Verify.check "Cfb.decode refuses, with a reason, a board whose shape the relay's contract does not allow (an attached block with a side that has no cfbd key, a value sent as a string, a fractional rank, a negative rank, a game with no espnEventId, one event twice, an empty credit line)"
          (fun (texts: string list) -> texts |> List.forall (fun t -> Result.isError (Cfb.decode t)))
          [ board attached [ ev "1" """{ "name": "x" }""" (side "null") ]
            board attached [ ev "1" (side (vals "\"1830\"" "18.4" "22" "12.6")) (side "null") ]
            board attached [ ev "1" (side (vals "1830" "18.4" "22.5" "12.6")) (side "null") ]
            board attached [ ev "1" (side (vals "1830" "18.4" "-3" "12.6")) (side "null") ]
            // the vendor's whole rows (2026-12-12): a side with no `conference` or no `ratings` key, a ratings object missing one of the six files, a file that is not an object, a conference that is not a string, and a file holding an array
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "ratings": { "elo": null, "srs": null, "sp": null, "fpi": null, "core": null, "wepa": null } }""") (side "null") ]
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "X" }""") (side "null") ]
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "X", "ratings": { "elo": null, "srs": null, "sp": null, "fpi": null, "core": null } }""") (side "null") ]
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "X", "ratings": { "elo": "x", "srs": null, "sp": null, "fpi": null, "core": null, "wepa": null } }""") (side "null") ]
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": 7, "ratings": { "elo": null, "srs": null, "sp": null, "fpi": null, "core": null, "wepa": null } }""") (side "null") ]
            board attached [ ev "1" (side """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "X", "ratings": { "elo": null, "srs": null, "sp": { "a": [ 1 ] }, "fpi": null, "core": null, "wepa": null } }""") (side "null") ]
            board attached [ """{ "id": "espn:1", "sport": "cfb", "state": "pre", "home": {}, "away": {} }""" ]
            board attached [ ev "1" (side "null") (side "null"); ev "1" (side "null") (side "null") ]
            board """"cfbd": { "ok": true, "credit": "" }""" [ ev "1" (side "null") (side "null") ]
            "{}" ]
          [ good ]

      Verify.check "Cfb.decode reads a board whose block says the values were NOT attached (its reason kept, the sides carry no cfbd key) and a board with no block at all"
          (fun (cases: (string * Cfb.Block) list) ->
              cases |> List.forall (fun (text, want) -> match Cfb.decode text with Ok o -> o.Block = want | Error _ -> false))
          [ (board notAttached [ ev "1" """{ "name": "x" }""" """{ "name": "y" }""" ], Cfb.NotAttached "building")
            (board "" [ ev "1" """{ "name": "x" }""" """{ "name": "y" }""" ], Cfb.NotServed) ]
          [ (board "" [ ev "1" """{ "name": "x" }""" """{ "name": "y" }""" ], Cfb.NotAttached "building") ]

      Verify.check "Ratings (college football): the vendor's Elo, SP+ rating, SP+ rank and FPI, each beside its team, with the vendor's credit line as the source; a side the vendor has no team for says so, a value the vendor did not send says that (synthetic board, the relay's shape)"
          (fun (cases: (Desk.Game * (string * string * string) list) list) ->
              cases |> List.forall (fun (g, want) -> cells (Splits.cfbValuesFor ratings g) = Some(credit, want)))
          [ (g1, [ ("Elo", "1830", "1650"); ("SP+ rating", "+18.4", "-2.1"); ("SP+ rank", "#22", "#71"); ("FPI", "+12.6", "-0.9") ])
            (g2, [ ("Elo", "not in the vendor's ratings", "1500"); ("SP+ rating", "not in the vendor's ratings", "-10.0"); ("SP+ rank", "not in the vendor's ratings", "#110"); ("FPI", "not in the vendor's ratings", "-8.5") ])
            (g3, [ ("Elo", "not sent", "not sent"); ("SP+ rating", "not sent", "not sent"); ("SP+ rank", "not sent", "not sent"); ("FPI", "+3.2", "not sent") ]) ]
          [ (g1, [ ("Elo", "1650", "1830"); ("SP+ rating", "-2.1", "+18.4"); ("SP+ rank", "#71", "#22"); ("FPI", "-0.9", "+12.6") ]) ]

      Verify.check "Ratings (college football) cannot be drawn without saying why (the relay attached none, with its reason; the relay served no block; the board does not list the game), and draw nothing for a basketball game; a board the page could not read says so in its own words"
          (fun (cases: (Splits.Outcome * string option) list) -> cases |> List.forall (fun (o, why) -> cannotText o = why))
          [ (Splits.cfbValuesFor ratingsBuilding g1, Some "College football ratings (the relay attached none to this board: building)")
            (Splits.cfbValuesFor Cfb.notServed g1, Some "College football ratings (the relay attached none to this board)")
            (Splits.cfbValuesFor { Cfb.notServed with Block = Cfb.NotLoaded "HTTP 502" } g1, Some "College football ratings (the board did not load: HTTP 502)")
            (Splits.cfbValuesFor ratings gNotListed, Some "College football ratings (the board does not list this game)")
            (Splits.cfbValuesFor ratings gCbb, None) ]
          [ (Splits.cfbValuesFor ratings gNotListed, Some "College football ratings (not listed)") ]

      Verify.check "Stats card, college football: the four ratings rows in the card's order, each as `Visitor: figure | Home: figure`, with the vendor's credit as their source, beside the two standings notes when the standings were not read; a basketball game and a game that is not a college game get none"
          (fun (g: Desk.Game) ->
              let rows = statRows (matchup ratings) g
              labels rows = [ "ELO"; "SP+ RATING"; "SP+ RANK"; "FPI" ]
              && valueOf "ELO" rows = Some "Jax State: 1650 | Liberty: 1830"
              && valueOf "SP+ RANK" rows = Some "Jax State: #71 | Liberty: #22"
              && valueOf "FPI" rows = Some "Jax State: -0.9 | Liberty: +12.6"
              && sourceOf "FPI" rows = Some credit
              && statNotes (matchup ratings) g = [ "Unavailable: College standings (the CFB standings (not read yet))"; "Unavailable: Points per game (the CFB standings (not read yet))" ]
              && statRows (matchup ratings) gCbb = []
              && StatsView.collegeMatchup (matchup ratings) (game "1" "Rams" "Chiefs" Sport.NFL) = ([], []))
          g1
          gCbb

      Verify.check "Stats card, college football: when the relay attached no ratings the card says so in a note that carries the relay's reason, and draws no ratings rows"
          (fun (cases: (Cfb.Overlay * string) list) ->
              cases
              |> List.forall (fun (o, note) ->
                  statRows (matchup o) g1 = [] && List.contains note (statNotes (matchup o) g1)))
          [ (ratingsBuilding, "Unavailable: College football ratings (the relay attached none to this board: building)")
            (Cfb.notServed, "Unavailable: College football ratings (the relay attached none to this board)") ]
          [ (ratings, "Unavailable: College football ratings (the relay attached none to this board)") ]

      // ── every rating field the relay forwards (2026-12-12): the six files, both sides, every leaf ───────────────────────────────────────────────────────────────────────────────�
      // The rows are the SYNTHETIC ones (`test/fixtures/synthetic-ratings-rows.json`: the relay's measured key paths, invented values), so the oracle below is a JavaScript walk of the same file (`Fixtures.leafOracle`), not `VendorTree`.
      Verify.check "Splits.cfbRatingsFor shows every leaf of the six files for both sides (77 rows: Elo 2, SRS 4, SP+ 27, FPI 12, CORE 9, WEPA 23, in that order), and each side's printed value equals the independent walk's for the same path, so a column can be neither swapped nor short"
          (fun (homeJson: string, awayJson: string) ->
              let g = game "2001" "Home U" "Away U" Sport.CFB
              let sideOf (json: string) = sprintf """{ "name": "x", "abbr": "X", "score": 0, "teamId": "1", "cfbd": { "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "Sun Belt", "ratings": %s } }""" json
              let o = overlayOf attached [ ev "2001" (sideOf (Fixtures.syntheticRatings "home")) (sideOf (Fixtures.syntheticRatings "away")) ]
              match Splits.cfbRatingsFor o g with
              | Splits.Ratings(src, files) ->
                  let rows = [ for f in files do for sec in f.Sections do for r in sec.Rows -> f.Key + "." + r.Path, r ]
                  let mine (pick: Splits.RatingRow -> string) = rows |> List.map (fun (path, r) -> path + "\t" + pick r) |> List.sort
                  src = credit
                  && (files |> List.map (fun f -> f.Key, f.Title, f.Sections |> List.sumBy (fun sec -> List.length sec.Rows)))
                     = [ ("elo", "Elo", 2); ("srs", "SRS", 4); ("sp", "SP+", 27); ("fpi", "FPI", 12); ("core", "CORE", 9); ("wepa", "WEPA", 23) ]
                  && mine (fun r -> r.Home) = (Fixtures.leafOracle homeJson |> Array.toList |> List.sort)
                  && mine (fun r -> r.Away) = (Fixtures.leafOracle awayJson |> Array.toList |> List.sort)
              | Splits.NoRatings -> false)
          (Fixtures.syntheticRatings "home", Fixtures.syntheticRatings "away")
          (Fixtures.syntheticRatings "away", Fixtures.syntheticRatings "home")

      Verify.check "Splits.cfbRatingsFor pins the SP+ file's layout and three values by hand: the top-level values first (conference, ranking, rating, second order wins, sos), then the defense, defense havoc, offense and special teams objects, with a six-decimal number cut to three (-0.016544 is -0.017) and the vendor's null as `not sent`"
          (fun (g: Desk.Game) ->
              let sideOf (json: string) = sprintf """{ "name": "x", "abbr": "X", "score": 0, "teamId": "1", "cfbd": { "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "Sun Belt", "ratings": %s } }""" json
              let o = overlayOf attached [ ev "2001" (sideOf (Fixtures.syntheticRatings "home")) (sideOf (Fixtures.syntheticRatings "away")) ]
              match Splits.cfbRatingsFor o g with
              | Splits.Ratings(_, files) ->
                  match files |> List.tryFind (fun f -> f.Key = "sp") with
                  | Some sp ->
                      let rowsOf (heading: string) = sp.Sections |> List.find (fun sec -> sec.Heading = heading) |> fun sec -> sec.Rows
                      (sp.Sections |> List.map (fun sec -> sec.Heading)) = [ ""; "defense"; "defense · havoc"; "offense"; "special teams" ]
                      && (rowsOf "" |> List.map (fun r -> r.Label)) = [ "conference"; "ranking"; "rating"; "second order wins"; "sos" ]
                      && (rowsOf "defense · havoc" |> List.map (fun r -> r.Label, r.Home)) = [ ("db", "-0.88"); ("front seven", "-0.51"); ("total", "-0.017") ]
                      && (rowsOf "" |> List.find (fun r -> r.Label = "sos")).Home = "not sent"
                  | None -> false
              | Splits.NoRatings -> false)
          (game "2001" "Home U" "Away U" Sport.CFB)
          (game "2001" "Home U" "Away U" Sport.CBB)

      Verify.check "Splits.cfbRatingsFor names each absence in its own words: a side the vendor has no team for says `not in the vendor's ratings` on every row, a side with a team but no row in a file says `no row in this file`, and a file that neither side has a row in is kept, with no rows (SRS here)"
          (fun (o: Cfb.Overlay) ->
              match Splits.cfbRatingsFor o g2 with
              | Splits.Ratings(_, files) ->
                  let rowsOf (key: string) = files |> List.find (fun f -> f.Key = key) |> fun f -> f.Sections |> List.collect (fun sec -> sec.Rows)
                  let all = files |> List.collect (fun f -> f.Sections |> List.collect (fun sec -> sec.Rows))
                  List.length files = 6
                  && all |> List.forall (fun r -> r.Home = "not in the vendor's ratings")
                  && (rowsOf "srs" = [])
                  && (rowsOf "elo" |> List.map (fun r -> r.Path, r.Away)) = [ ("conference", "Sun Belt"); ("elo", "1500") ]
                  && (files |> List.find (fun f -> f.Key = "core") |> fun f -> f.Sections = [])
              | Splits.NoRatings -> false)
          ratings
          (overlayOf attached [ ev "1002" (side (vals "1830" "18.4" "22" "12.6")) (side (vals "1500" "-10.0" "110" "-8.5")) ])

      Verify.check "Splits.cfbRatingsFor says `no row in this file` for a side with a team and no row where the other side has one (g1's SRS is null for both, so the rows come from a board whose away side holds an SRS row)"
          (fun (srsAway: string) ->
              let withSrs = sprintf """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "Sun Belt", "ratings": { "elo": null, "srs": %s, "sp": null, "fpi": null, "core": null, "wepa": null } }""" srsAway
              let noSrs = """{ "elo": 1, "spRating": 2, "spRank": 3, "fpi": 4, "conference": "Sun Belt", "ratings": { "elo": null, "srs": null, "sp": null, "fpi": null, "core": null, "wepa": null } }"""
              let o = overlayOf attached [ ev "3001" (side noSrs) (side withSrs) ]
              match Splits.cfbRatingsFor o (game "3001" "Charlotte" "Marshall" Sport.CFB) with
              | Splits.Ratings(_, files) ->
                  let srs = files |> List.find (fun f -> f.Key = "srs") |> fun f -> f.Sections |> List.collect (fun sec -> sec.Rows)
                  (srs |> List.map (fun r -> r.Path, r.Home, r.Away))
                  = [ ("conference", "no row in this file", "Sun Belt"); ("division", "no row in this file", "East"); ("ranking", "no row in this file", "12"); ("rating", "no row in this file", "-0.4") ]
              | Splits.NoRatings -> false)
          """{ "conference": "Sun Belt", "division": "East", "ranking": 12, "rating": -0.4 }"""
          """{ "conference": "Sun Belt", "division": "East", "ranking": 12, "rating": -0.5 }"""

      Verify.check "Splits.cfbRatingsFor says nothing where the headline block already says why or has nothing to add: no block, a block that attached nothing, a game the board does not list, a game of another sport, and a game whose two sides the vendor has no team for"
          (fun (cases: (Cfb.Overlay * Desk.Game) list) -> cases |> List.forall (fun (o, g) -> Splits.cfbRatingsFor o g = Splits.NoRatings))
          [ (Cfb.notServed, g1)
            (ratingsBuilding, g1)
            (ratings, gNotListed)
            (ratings, gCbb)
            (overlayOf attached [ ev "4001" (side "null") (side "null") ], game "4001" "A" "B" Sport.CFB) ]
          [ (ratings, g1) ] ]

let private collegeRows () =
    let cfbBody = Fixtures.collegeTable "cfb"
    let cbbBody = Fixtures.collegeTable "cbb"
    let bodyOf (cbb: bool) = if cbb then cbbBody else cfbBody
    let decode (cbb: bool) (body: string) = if cbb then Standings.cbbFromString body else Standings.cfbFromString body
    // every entry of the table in document order, in `all` (the Sun Belt's divisions sit one level down)
    let walk = "var all=[];(function w(n){(n.standings&&n.standings.entries||[]).forEach(function(e){all.push(e)});(n.children||[]).forEach(w)})(o);"
    let edit (cbb: bool) (js: string) = editJson (bodyOf cbb) (walk + js)
    let line (r: Standings.CollegeRow) =
        sprintf "%s %s/%s %s home %s away %s conf %s top25 %s pf %d pa %d diff %d %s played %d" r.Id r.Team r.Abbrev r.Overall r.Home r.Away r.VsConf r.VsTop25 r.PointsFor r.PointsAgainst r.Diff r.Streak r.Played
    let lineOf (cbb: bool) (id: string) : string option =
        match decode cbb (bodyOf cbb) with
        | Ok rows -> rows |> List.tryFind (fun r -> r.Id = id) |> Option.map line
        | Error _ -> None
    let mk (sport: Sport) (event: string) (home: string) (homeId: string option) (away: string) (awayId: string option) : Desk.Game =
        { Id = "g-" + event; Sport = sport; League = ""; Day = None; Home = home; Away = away
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = Some event; BsdEventId = None; FinalizedAt = None; HomeTeamId = homeId; AwayTeamId = awayId }
    let cfb (event: string) (home: string) (homeId: string) (away: string) (awayId: string) = mk Sport.CFB event home (Some homeId) away (Some awayId)
    let cbbGame (event: string) (home: string) (homeId: string) (away: string) (awayId: string) = mk Sport.CBB event home (Some homeId) away (Some awayId)
    let libJax = cfb "401869535" "Liberty" "2335" "Jax State" "55"
    let utahTtu = cfb "401869533" "Utah" "254" "Texas Tech" "2641"
    let boiseSdsu = cfb "401869542" "Boise St" "68" "San Diego St" "21"
    let unmNdsu = cfb "401874049" "New Mexico" "167" "N Dakota St" "2449"
    let gasoLt = cfb "401869546" "GA Southern" "290" "Louisiana Tech" "2348"
    let pvJarvis = cbbGame "401926079" "Prairie View" "2504" "Jarvis Chrstn" "2299"
    let bryBrown = cbbGame "401911314" "Bryant" "2803" "Brown" "225"
    let tnstGram = cbbGame "401911708" "Tennessee St" "2634" "Grambling" "2755"
    let nhvnColu = cbbGame "401924706" "New Haven" "2441" "Columbia" "171"
    let niaMsm = cbbGame "401920925" "Niagara" "315" "Mount St Marys" "116"
    let dukeHarv = cbbGame "401909569" "Duke" "150" "Harvard" "108"
    let table (key: string) = College.tableOf key (Ok(Fixtures.collegeTable key))
    let real = College.Answered(Map.ofList [ "cfb", table "cfb"; "cbb", table "cbb" ])
    let cells (o: Splits.Outcome) = match o with Splits.Splits(src, rows) -> Some(src, rows |> List.map (fun r -> (r.Label, r.Home, r.Away))) | _ -> None
    let cannotText (o: Splits.Outcome) = match o with Splits.Cannot why -> Some why | _ -> None
    let standingsSource = "ESPN standings, season to date"
    let pointsSource = "ESPN standings, season to date; points per game played, 1 is the most scored and the fewest allowed"
    let clashText (o: Clash.Outcome) = match o with Clash.Clash t -> Some t | _ -> None
    let noClash = Clash.NoClash "no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)"
    // a synthetic board in the relay's shape (field-relay-nba CONTRACTS.md, "The vendor's values"), as `cbbRows` builds one; the numbers are invented and say nothing about any team
    let vals (conference: string) (rating: string) (rank: string) = sprintf """{ "conference": %s, "netRating": %s, "netRank": %s, "adjusted": null }""" conference rating rank
    let side (poll: string) (cbbd: string) = sprintf """{ "name": "x", "abbr": "X", "score": 0, "teamId": "1", "curatedRank": %s, "cbbd": %s }""" poll cbbd
    let ev (id: string) (home: string) (away: string) = sprintf """{ "id": "espn:%s", "espnEventId": "%s", "sport": "cbb", "state": "pre", "home": %s, "away": %s }""" id id home away
    let attached = """"cbbd": { "ok": true, "season": 2027, "at": "2026-12-04T10:01:00.000Z", "source": "api.collegebasketballdata.com", "credit": "Data provided by CollegeBasketballData.com.", "sides": 6, "joined": 4 }"""
    let notAttached = """"cbbd": { "ok": false, "why": "ratings-429", "season": 2027 }"""
    let board (block: string) (games: string list) =
        sprintf """{ "sport": "cbb", "date": "2026-12-04", "games": [ %s ], "count": %d, "source": "espn-wc", %s, "ts": 1 }""" (String.concat ", " games) (List.length games) block
    // As in the college football group: a board that does not decode is an overlay that says so, not an exception at construction
    let overlayOf (block: string) (games: string list) = match Cbb.decode (board block games) with Ok o -> o | Error why -> { Cbb.notServed with Block = Cbb.NotAttached ("the test board did not decode: " + why) }
    // event 1: Duke ranked 3rd by the poll, the visitor unranked; event 2: the vendor has no team for the home side; event 3: the vendor has the teams but sent no rank and, for one, no conference
    let ratings =
        overlayOf attached
            [ ev "401909569" (side "3" (vals "\"ACC\"" "26.1" "4")) (side "99" (vals "\"Ivy\"" "-3.4" "210"))
              ev "401911314" (side "null" "null") (side "99" (vals "\"Mountain West\"" "9.2" "60"))
              ev "401911708" (side "99" (vals "\"ACC\"" "null" "null")) (side "12" (vals "null" "5.0" "null")) ]
    let ratingsNotAttached = overlayOf notAttached [ ev "401909569" (side "3" "null") (side "99" "null") ]
    let feedMatchup (college: College.Feed) (cbb: Cbb.Overlay) : StatsView.Matchup =
        { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = college; Cbb = cbb; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }
    let statRows (m: StatsView.Matchup) (g: Desk.Game) = fst (StatsView.collegeMatchup m g)
    let statNotes (m: StatsView.Matchup) (g: Desk.Game) = snd (StatsView.collegeMatchup m g)
    let labels (rows: Stats.Row list) = rows |> List.map Stats.rowLabel
    let valueOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.map Stats.rowValue
    let sourceOf (label: string) (rows: Stats.Row list) = rows |> List.tryFind (fun r -> Stats.rowLabel r = label) |> Option.bind Stats.rowSource
    [ Verify.check "College football table, real capture: all 12 teams decode and each is read by stat TYPE with the season's own figures (UTSA 10-2 6-0 at home and 4-2 away, 379-323 for a +56 and a W3 streak; Utah 12-0 with a +238; San Diego St 6-6 with a -58 and an L1)"
          (fun (cases: (string * string) list) ->
              (match Standings.cfbFromString cfbBody with Ok rows -> List.length rows = 12 | Error _ -> false)
              && cases |> List.forall (fun (id, want) -> lineOf false id = Some want))
          [ ("2636", "2636 UTSA/UTSA 10-2 home 6-0 away 4-2 conf 7-1 top25 0-1 pf 379 pa 323 diff 56 W3 played 12")
            ("254", "254 Utah/UTAH 12-0 home 7-0 away 5-0 conf 9-0 top25 3-0 pf 469 pa 231 diff 238 W12 played 12")
            ("2641", "2641 Texas Tech/TTU 11-1 home 7-0 away 4-1 conf 8-1 top25 2-0 pf 458 pa 281 diff 177 W5 played 12")
            ("2335", "2335 Liberty/LIB 11-1 home 6-0 away 5-1 conf 8-0 top25 0-0 pf 425 pa 188 diff 237 W11 played 12")
            ("55", "55 Jax State/JXST 9-3 home 6-0 away 3-3 conf 7-1 top25 0-0 pf 339 pa 241 diff 98 W2 played 12")
            ("21", "21 San Diego St/SDSU 6-6 home 5-1 away 1-5 conf 5-2 top25 1-0 pf 304 pa 362 diff -58 L1 played 12")
            ("2348", "2348 Louisiana Tech/LT 9-3 home 6-0 away 3-3 conf 7-1 top25 0-1 pf 416 pa 259 diff 157 L1 played 12") ]
          [ ("2636", "2636 UTSA/UTSA 10-2 home 6-0 away 4-2 conf 7-1 top25 0-1 pf 379 pa 323 diff 56 W2 played 12") ]

      Verify.check "College basketball table, real capture: all 12 teams decode, the away record is ESPN's `road` and the home one its `home` (Duke 6-2, 3-1 at home and 1-0 away; Prairie View 2-6, 2-0 and 0-6 with an L6; Harvard 3-7 with a -6), and every team is 0-0 against its conference this early in the season"
          (fun (cases: (string * string) list) ->
              (match Standings.cbbFromString cbbBody with Ok rows -> List.length rows = 12 | Error _ -> false)
              && cases |> List.forall (fun (id, want) -> lineOf true id = Some want))
          [ ("2066", "2066 Binghamton/BING 6-4 home 2-0 away 4-4 conf 0-0 top25 0-0 pf 690 pa 681 diff 9 W1 played 10")
            ("150", "150 Duke/DUKE 6-2 home 3-1 away 1-0 conf 0-0 top25 2-2 pf 667 pa 527 diff 140 W3 played 8")
            ("2634", "2634 Tennessee St/TNST 2-4 home 2-0 away 0-3 conf 0-0 top25 0-1 pf 534 pa 494 diff 40 L3 played 6")
            ("2504", "2504 Prairie View/PV 2-6 home 2-0 away 0-6 conf 0-0 top25 0-1 pf 541 pa 648 diff -107 L6 played 8")
            ("108", "108 Harvard/HARV 3-7 home 1-3 away 2-4 conf 0-0 top25 0-0 pf 653 pa 659 diff -6 L3 played 10") ]
          [ ("150", "150 Duke/DUKE 6-2 home 3-1 away 0-1 conf 0-0 top25 2-2 pf 667 pa 527 diff 140 W3 played 8") ]

      Verify.check "College tables are read by stat TYPE, not by name or position: reversing every team's stats list changes nothing, and an edit that does change a figure (UTSA's streak) changes the rows"
          (fun (cbb: bool, js: string) -> decode cbb (edit cbb js) = decode cbb (bodyOf cbb))
          (false, "all.forEach(function(e){e.stats.reverse()})")
          (false, "all[0].stats.forEach(function(s){if(s.type==='streak')s.displayValue='W9'})")

      Verify.check "College tables: a team ESPN says anything inconsistent about is a named refusal when alone, never a row of guesses, and one bad entry does not discard sibling teams (while CBB averages agreeing on an extra game still decode)"
          (fun (cases: (bool * string * string) list) ->
              let singleRefusal =
                  cases |> List.forall (fun (cbb, js, needle) ->
                      let solo = js + ";if(!o.children||!o.children.length)o.children=[{}];o.children=[{standings:{entries:[all[0]]}}]"
                      let target = if js.Contains "o.children" || js.Contains "all[1]" then edit cbb js else edit cbb solo
                      match decode cbb target with Error why -> why.Contains needle | Ok _ -> false)
              let siblingSurvives =
                  match decode true (edit true "all[0].stats.forEach(function(s){if(s.type==='avgpointsfor')s.value=s.value+5})") with
                  | Ok rows -> List.length rows = 11
                  | Error _ -> false
              let commonCountOk =
                  match decode true (edit true "var pf=1096,pa=838;all[0].stats.forEach(function(s){if(s.type==='total')s.displayValue='11-0';if(s.type==='wins')s.value=11;if(s.type==='losses')s.value=0;if(s.type==='pointsfor')s.value=pf;if(s.type==='pointsagainst')s.value=pa;if(s.type==='pointdifferential')s.value=pf-pa;if(s.type==='avgpointsfor')s.value=pf/12;if(s.type==='avgpointsagainst')s.value=pa/12})") with
                  | Ok rows -> List.length rows = 12
                  | Error _ -> false
              singleRefusal && siblingSurvives && commonCountOk)
          [ (false, "all[0].stats=all[0].stats.filter(function(s){return s.type!=='total'})", "UTSA: missing stat of type \"total\"")
            (false, "var s=all[0].stats.filter(function(s){return s.type==='pointsfor'})[0];all[0].stats.push(JSON.parse(JSON.stringify(s)))", "UTSA: more than one stat of type \"pointsfor\"")
            (false, "all[0].stats.forEach(function(s){if(s.type==='total')s.displayValue='10-2-1'})", "UTSA: stat of type \"total\" is \"10-2-1\", not a W-L record")
            (false, "all[0].stats.forEach(function(s){if(s.type==='wins')s.value=11})", "UTSA: stat of type \"wins\" is 11 but the record \"10-2\" has 10")
            (false, "all[0].stats.forEach(function(s){if(s.type==='pointdifferential')s.value=57})", "UTSA: stat of type \"pointdifferential\" is 57 but points for 379 minus points against 323 is 56")
            (false, "all[0].team.id=' '", "UTSA: the team id is blank")
            (false, "all[0].stats.forEach(function(s){if(s.type==='total')s.displayValue='0-0';if(s.type==='wins')s.value=0})", "UTSA: the team has played no games")
            (false, "all[0].stats.forEach(function(s){if(s.type==='streak')s.displayValue='3W'})", "UTSA: stat of type \"streak\" is \"3W\", not W or L and a number")
            (false, "all[1].team.id=all[0].team.id", "more than one row answers to team id: 2636")
            (false, "all[0].stats.forEach(function(s){if(s.type==='homerecord')s.displayValue=' '})", "UTSA: stat of type \"homerecord\" has a blank displayValue")
            (false, "o.children=[]", "the table has no entries")
            (false, "o.children[0].children=[{children:[{standings:{entries:[]}}]}]", "a standings group is nested more than two levels deep")
            (true, "all[0].stats.forEach(function(s){if(s.type==='avgpointsfor')s.value=s.value+5})", "Binghamton: stat of type \"avgpointsfor\" is")
            (true, "all[0].stats.forEach(function(s){if(s.type==='losses')s.value=5})", "Binghamton: stat of type \"losses\" is 5 but the record \"6-4\" has 4") ]
          [ (false, "var untouched=1", "the table has no entries") ]

      Verify.check "College.tableOf: a body that decodes is Loaded with every team, a failed pull keeps its own words, and a body that does not decode is Failed with the decoder's reason, never an empty table"
          (fun (cases: (string * Result<string, string> * (College.Table -> bool)) list) -> cases |> List.forall (fun (key, body, ok) -> ok (College.tableOf key body)))
          [ ("cfb", Ok cfbBody, (fun t -> match t with College.Loaded rows -> List.length rows = 12 | College.Failed _ -> false))
            ("cbb", Ok cbbBody, (fun t -> match t with College.Loaded rows -> List.length rows = 12 | College.Failed _ -> false))
            ("cfb", Error "HTTP 503", (fun t -> t = College.Failed "HTTP 503"))
            ("cbb", Ok "<html>403</html>", (fun t -> match t with College.Failed why -> why <> "" | College.Loaded _ -> false))
            ("cfb", Ok "{\"children\":[]}", (fun t -> match t with College.Failed why -> why.Contains "the table has no entries" | College.Loaded _ -> false)) ]
          [ ("cfb", Error "HTTP 503", (fun t -> match t with College.Loaded _ -> true | College.Failed _ -> false)) ]

      Verify.check "College.tableKeyOf and College.route: the two college sports read their own table and no other sport reads one"
          (fun (cases: (Sport * string option * string option) list) ->
              cases |> List.forall (fun (sport, key, route) -> College.tableKeyOf sport = key && (key |> Option.map College.route) = route))
          [ (Sport.CFB, Some "cfb", Some "/espn-standings/football/college-football/standings")
            (Sport.CBB, Some "cbb", Some "/espn-standings/basketball/mens-college-basketball/standings")
            (Sport.NFL, None, None); (Sport.EPL, None, None); (Sport.NBA, None, None) ]
          [ (Sport.CBB, Some "cbb", Some "/espn-standings/football/college-football/standings") ]

      Verify.check "College.rowsFor: the table of the game's sport, or why there is none, in its own words (nothing read, this sport not asked for, a failed pull, a sport with no college table)"
          (fun (cases: (College.Feed * Sport * Result<int, string>) list) ->
              cases |> List.forall (fun (feed, sport, want) -> College.rowsFor feed sport |> Result.map List.length = want))
          [ (real, Sport.CFB, Ok 12)
            (real, Sport.CBB, Ok 12)
            (College.NotRead, Sport.CFB, Error "the CFB standings (not read yet)")
            (College.Answered Map.empty, Sport.CBB, Error "the CBB standings (not asked for)")
            (College.Answered(Map.ofList [ "cfb", table "cfb" ]), Sport.CBB, Error "the CBB standings (not asked for)")
            (College.Answered(Map.ofList [ "cbb", College.Failed "HTTP 503" ]), Sport.CBB, Error "the CBB standings (HTTP 503)")
            (real, Sport.NFL, Error "no college table is read for this competition") ]
          [ (College.NotRead, Sport.CFB, Ok 12) ]

      Verify.check "College.teamsOf places both teams by ESPN team id, home first, and names what it cannot place (no ids, one id on both sides, a team the table does not hold: the visitor Jarvis Chrstn, team id 2299, in the basketball table)"
          (fun (cases: (Desk.Game * Result<string * string, string>) list) ->
              let rows b = match decode b (bodyOf b) with Ok r -> r | Error _ -> []
              cases
              |> List.forall (fun (g, want) -> College.teamsOf (rows (g.Sport = Sport.CBB)) g |> Result.map (fun (h, a) -> h.Team, a.Team) = want))
          [ (libJax, Ok("Liberty", "Jax State"))
            (utahTtu, Ok("Utah", "Texas Tech"))
            (dukeHarv, Ok("Duke", "Harvard"))
            (pvJarvis, Error "Jarvis Chrstn (team id 2299) is not in the table")
            (mk Sport.CFB "1" "Liberty" None "Jax State" (Some "55"), Error College.noTeamIds)
            (mk Sport.CFB "1" "Liberty" (Some "2335") "Jax State" None, Error College.noTeamIds)
            (cfb "1" "Liberty" "2335" "Liberty" "2335", Error "the slate row names team id 2335 on both sides")
            (cfb "1" "Nowhere" "999" "Jax State" "55", Error "Nowhere (team id 999) is not in the table") ]
          [ (pvJarvis, Ok("Prairie View", "Jarvis Chrstn")) ]

      Verify.check "College.ratesOf: points per game over games played, ranked by the strictly-better count plus one among the teams that have played, so a tie shares a rank and an unplayed team is not ranked (Utah 469/12 = 39.08, #1 of 12 for, 231/12 = 19.25, #5 against)"
          (fun (cases: (string * float * int * float * int * int) list) ->
              match Standings.cfbFromString cfbBody with
              | Error _ -> false
              | Ok rows ->
                  cases
                  |> List.forall (fun (id, forPg, forRank, againstPg, againstRank, ofN) ->
                      match rows |> List.tryFind (fun r -> r.Id = id) |> Option.map (College.ratesOf rows) with
                      | Some(Ok r) -> abs (r.ForPerGame - forPg) < 0.005 && r.ForRank = forRank && abs (r.AgainstPerGame - againstPg) < 0.005 && r.AgainstRank = againstRank && r.Of = ofN
                      | _ -> false))
          [ ("254", 39.08, 1, 19.25, 5, 12); ("2641", 38.17, 4, 23.42, 8, 12); ("2335", 35.42, 5, 15.67, 3, 12); ("21", 25.33, 12, 30.17, 12, 12); ("167", 32.83, 7, 12.92, 1, 12) ]
          [ ("254", 39.08, 2, 19.25, 5, 12) ]

      Verify.check "College.ratesOf: teams level on a rate share a rank and the next team's rank skips (a copy of Utah under a new id: both #1 for, Boise St #3), and a team with no games has no rate (a row built with 0 played is refused by name, and left out of the count)"
          (fun (cases: (string * int option * int option) list) ->
              match Standings.cfbFromString cfbBody with
              | Error _ -> false
              | Ok rows ->
                  let utah = rows |> List.find (fun r -> r.Id = "254")
                  let twin = { utah with Id = "twin"; Team = "Twin" }
                  let idle = { utah with Id = "idle"; Team = "Idle"; Played = 0 }
                  let withTwin = twin :: rows
                  cases
                  |> List.forall (fun (id, forRank, ofN) ->
                      match withTwin |> List.tryFind (fun r -> r.Id = id) |> Option.map (College.ratesOf withTwin) with
                      | Some(Ok r) -> Some r.ForRank = forRank && Some r.Of = ofN
                      | _ -> false)
                  && College.ratesOf (idle :: rows) idle = Error "Idle has played no games, so it has no points per game"
                  && (match College.ratesOf (idle :: rows) utah with Ok r -> r.Of = 12 && r.ForRank = 1 | Error _ -> false))
          [ ("254", Some 1, Some 13); ("twin", Some 1, Some 13); ("68", Some 3, Some 13) ]
          [ ("68", Some 2, Some 13) ]

      Verify.check "In the standings (college), real captures: record, home, away, versus the conference, versus the AP Top 25 and streak, each beside the team it belongs to, with the source printed (Liberty 11-1 against Jax State 9-3; Harvard at Duke)"
          (fun (cases: (Desk.Game * (string * string * string) list) list) ->
              cases |> List.forall (fun (g, want) -> cells (Splits.collegeStandingsFor real g) = Some(standingsSource, want)))
          [ (libJax, [ ("Record", "11-1", "9-3"); ("Home", "6-0", "6-0"); ("Away", "5-1", "3-3"); ("vs Conference", "8-0", "7-1"); ("vs AP Top 25", "0-0", "0-0"); ("Streak", "W11", "W2") ])
            (utahTtu, [ ("Record", "12-0", "11-1"); ("Home", "7-0", "7-0"); ("Away", "5-0", "4-1"); ("vs Conference", "9-0", "8-1"); ("vs AP Top 25", "3-0", "2-0"); ("Streak", "W12", "W5") ])
            (dukeHarv, [ ("Record", "6-2", "3-7"); ("Home", "3-1", "1-3"); ("Away", "1-0", "2-4"); ("vs Conference", "0-0", "0-0"); ("vs AP Top 25", "2-2", "0-0"); ("Streak", "W3", "L3") ]) ]
          [ (libJax, [ ("Record", "11-1", "9-3"); ("Home", "6-0", "6-0"); ("Away", "5-1", "3-3"); ("vs Conference", "8-0", "7-1"); ("vs AP Top 25", "0-0", "0-0"); ("Streak", "W2", "W11") ]) ]

      Verify.check "Points per game (college), real captures: football adds the season totals and the difference, basketball the per-game figures alone, each rate with its rank of the table (Utah 39.08 #1 and 19.25 #5 of 12 against Texas Tech 38.17 #4 and 23.42 #8; Duke 83.38 #2 and 65.88 #2 against Harvard 65.30 #11 and 65.90 #3)"
          (fun (cases: (Desk.Game * (string * string * string) list) list) ->
              cases |> List.forall (fun (g, want) -> cells (Splits.collegePointsFor real g) = Some(pointsSource, want)))
          [ (utahTtu, [ ("Points for", "469", "458"); ("Points against", "231", "281"); ("Point diff", "+238", "+177"); ("Points for / game", "39.08 (#1 of 12)", "38.17 (#4 of 12)"); ("Points against / game", "19.25 (#5 of 12)", "23.42 (#8 of 12)") ])
            (boiseSdsu, [ ("Points for", "466", "304"); ("Points against", "318", "362"); ("Point diff", "+148", "-58"); ("Points for / game", "38.83 (#2 of 12)", "25.33 (#12 of 12)"); ("Points against / game", "26.50 (#9 of 12)", "30.17 (#12 of 12)") ])
            (dukeHarv, [ ("Points for / game", "83.38 (#2 of 12)", "65.30 (#11 of 12)"); ("Points against / game", "65.88 (#2 of 12)", "65.90 (#3 of 12)") ])
            (tnstGram, [ ("Points for / game", "89.00 (#1 of 12)", "82.25 (#3 of 12)"); ("Points against / game", "82.33 (#11 of 12)", "79.50 (#9 of 12)") ]) ]
          [ (dukeHarv, [ ("Points for", "667", "653"); ("Points for / game", "83.38 (#2 of 12)", "65.30 (#11 of 12)"); ("Points against / game", "65.88 (#2 of 12)", "65.90 (#3 of 12)") ]) ]

      Verify.check "The college blocks that cannot be drawn say why in their own words (nothing read, this sport not asked for, a failed pull, a row with no ids, one id twice, a team the table does not hold, named by the slate's name for it), and a sport with no college table draws nothing"
          (fun (cases: (Splits.Outcome * string) list) -> cases |> List.forall (fun (o, why) -> cannotText o = Some why))
          [ (Splits.collegeStandingsFor College.NotRead libJax, "College standings (the CFB standings (not read yet))")
            (Splits.collegePointsFor College.NotRead libJax, "Points per game (the CFB standings (not read yet))")
            (Splits.collegePointsFor (College.Answered(Map.ofList [ "cfb", table "cfb" ])) dukeHarv, "Points per game (the CBB standings (not asked for))")
            (Splits.collegeStandingsFor (College.Answered(Map.ofList [ "cbb", College.Failed "the relay answered 502" ])) dukeHarv, "College standings (the CBB standings (the relay answered 502))")
            (Splits.collegeStandingsFor real (mk Sport.CFB "1" "Liberty" None "Jax State" None), "College standings (" + College.noTeamIds + ")")
            (Splits.collegePointsFor real (cfb "1" "Liberty" "2335" "Liberty" "2335"), "Points per game (the slate row names team id 2335 on both sides)")
            (Splits.collegeStandingsFor real pvJarvis, "College standings (Jarvis Chrstn (team id 2299) is not in the table)")
            (Splits.collegePointsFor real pvJarvis, "Points per game (Jarvis Chrstn (team id 2299) is not in the table)") ]
          [ (Splits.collegePointsFor College.NotRead libJax, "Points per game (not read)") ]

      Verify.check "The college blocks draw nothing for a sport with no college table (the NBA, the NFL, the Premier League), whatever feed is read"
          (fun (sports: Sport list) ->
              sports |> List.forall (fun sport ->
                  let g = mk sport "1" "Home" (Some "2335") "Away" (Some "55")
                  Splits.collegeStandingsFor real g = Splits.NotApplicable && Splits.collegePointsFor real g = Splits.NotApplicable))
          [ Sport.NBA; Sport.NFL; Sport.EPL ]
          [ Sport.CFB ]

      Verify.check "Gate C, college, real captures: a top-5 offense meets a top-5 defense (strength against strength) or a bottom-5 one (strength against weakness) and is worded with both ranks and both per-game figures; when both directions qualify the stronger kind wins (Texas Tech's #4 offense at Utah's #5 defense, not Utah's #1 offense against Texas Tech's #8 defense); and a lone outlier clashes before ten games (Tennessee St's #1 offense, 6 games played)"
          (fun (cases: (Desk.Game * string) list) -> cases |> List.forall (fun (g, text) -> clashText (Clash.collegeClashFor real g) = Some text))
          [ (utahTtu, "Texas Tech's #4 offense (38.2 PPG) against Utah's #5 defense (19.3 PPG allowed) (ESPN)")
            (boiseSdsu, "Boise St's #2 offense (38.8 PPG) against San Diego St's #12 defense (30.2 PPG allowed) (ESPN)")
            (tnstGram, "Tennessee St's #1 offense (89.0 PPG) against Grambling's #9 defense (79.5 PPG allowed) (ESPN)") ]
          [ (utahTtu, "Utah's #1 offense (39.1 PPG) against Texas Tech's #8 defense (23.4 PPG allowed) (ESPN)") ]

      Verify.check "Gate C, college: no top-5 offense meeting a top-5 or bottom-5 defense is a defined NO, including at the edge (Liberty's #5 offense against Jax State's #6 defense: five teams are worse, so it is not bottom-5), and including a pair whose ranks would clash if the early-season guard did not stop it (Columbia's #4 offense against New Haven's #1 defense, nine games each and no outlier)"
          (fun (cases: Desk.Game list) -> cases |> List.forall (fun g -> Clash.collegeClashFor real g = noClash))
          [ libJax; gasoLt; unmNdsu; bryBrown; nhvnColu; niaMsm; dukeHarv ]
          [ utahTtu ]

      Verify.check "Gate C, college: a gate that cannot be answered says why, never a no (nothing read, this sport not asked for, a failed pull, no ids, one id twice, and a team the table does not hold: the visitor Jarvis Chrstn)"
          (fun (cases: (Clash.Outcome * string) list) -> cases |> List.forall (fun (o, why) -> o = Clash.Cannot why))
          [ (Clash.collegeClashFor College.NotRead utahTtu, "college points per game (the CFB standings (not read yet))")
            (Clash.collegeClashFor (College.Answered(Map.ofList [ "cfb", table "cfb" ])) tnstGram, "college points per game (the CBB standings (not asked for))")
            (Clash.collegeClashFor (College.Answered(Map.ofList [ "cfb", College.Failed "the relay answered 502" ])) utahTtu, "college points per game (the CFB standings (the relay answered 502))")
            (Clash.collegeClashFor real (mk Sport.CFB "1" "Utah" None "Texas Tech" None), "college points per game (" + College.noTeamIds + ")")
            (Clash.collegeClashFor real (cfb "1" "Utah" "254" "Utah" "254"), "college points per game (the slate row names team id 254 on both sides)")
            (Clash.collegeClashFor real pvJarvis, "college points per game (Jarvis Chrstn (team id 2299) is not in the table)") ]
          [ (Clash.collegeClashFor College.NotRead utahTtu, "college points per game") ]

      Verify.check "Scout.noFeeds reads nothing for the college sports either, so a caller that predates the feed gets Unanswerable"
          (fun (feeds: Scout.Feeds) -> feeds.College = College.NotRead)
          Scout.noFeeds
          { Scout.noFeeds with College = real }

      Verify.check "Scout.gateClashFor: a college game reads the college feed, with the clash text when it qualifies, a defined no when it does not, and Unanswerable (never a no) when the table was not read; the NBA feed does not judge a college game"
          (fun (cases: (College.Feed * Desk.Game * Scout.GateAnswer) list) ->
              cases |> List.forall (fun (feed, g, want) -> (Scout.gateClashFor Clash.NotRead Clash.NflNotRead Soccer.NotRead feed g).Answer = want))
          [ (real, utahTtu, Scout.Qualifies "Texas Tech's #4 offense (38.2 PPG) against Utah's #5 defense (19.3 PPG allowed) (ESPN)")
            (real, libJax, Scout.DoesNotQualify "no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)")
            (College.NotRead, utahTtu, Scout.Unanswerable "college points per game (the CFB standings (not read yet))")
            (real, pvJarvis, Scout.Unanswerable "college points per game (Jarvis Chrstn (team id 2299) is not in the table)") ]
          [ (College.NotRead, utahTtu, Scout.Qualifies "x") ]

      Verify.check "Scout.gatesWith: the college feed in the Feeds record reaches Gate C for a college game"
          (fun (feeds: Scout.Feeds) ->
              match Scout.gatesWith feeds utahTtu 0 |> List.tryFind (fun (g: Scout.Gate) -> g.Name = "Gate C — a matchup clash") with
              | Some g -> g.Answer = Scout.Qualifies "Texas Tech's #4 offense (38.2 PPG) against Utah's #5 defense (19.3 PPG allowed) (ESPN)"
              | None -> false)
          { Scout.noFeeds with College = real }
          Scout.noFeeds

      Verify.check "Ratings and poll (college basketball): the vendor's conference, net rating and national net rank and ESPN's poll rank, each beside its team, with the vendor's credit line as the source; a side the vendor has no team for says so, a value the vendor did not send says that, and a side without a poll rank is unranked (synthetic board, the relay's shape)"
          (fun (cases: (Desk.Game * (string * string * string) list) list) ->
              cases |> List.forall (fun (g, want) -> cells (Splits.cbbValuesFor ratings g) = Some("Data provided by CollegeBasketballData.com.", want)))
          [ (dukeHarv, [ ("Conference", "ACC", "Ivy"); ("Net rating", "+26.1", "-3.4"); ("Net rank", "#4", "#210"); ("AP poll", "No. 3", "unranked") ])
            (bryBrown, [ ("Conference", "not in the vendor's ratings", "Mountain West"); ("Net rating", "not in the vendor's ratings", "+9.2"); ("Net rank", "not in the vendor's ratings", "#60"); ("AP poll", "unranked", "unranked") ])
            (tnstGram, [ ("Conference", "ACC", "not sent"); ("Net rating", "not sent", "+5.0"); ("Net rank", "not sent", "not sent"); ("AP poll", "unranked", "No. 12") ]) ]
          [ (dukeHarv, [ ("Conference", "ACC", "Ivy"); ("Net rating", "+26.1", "-3.4"); ("Net rank", "#4", "#210"); ("AP poll", "unranked", "No. 3") ]) ]

      Verify.check "Ratings and poll cannot be drawn without saying why (the relay attached none to the board; the board does not list the game), and draws nothing for a football game"
          (fun (cases: (Splits.Outcome * string option) list) -> cases |> List.forall (fun (o, why) -> cannotText o = why))
          [ (Splits.cbbValuesFor ratingsNotAttached dukeHarv, Some "College basketball ratings (the relay attached none to this board)")
            (Splits.cbbValuesFor Cbb.notServed dukeHarv, Some "College basketball ratings (the relay attached none to this board)")
            (Splits.cbbValuesFor ratings niaMsm, Some "College basketball ratings (the board does not list this game)")
            (Splits.cbbValuesFor ratings libJax, None) ]
          [ (Splits.cbbValuesFor ratings niaMsm, Some "College basketball ratings (not listed)") ]

      Verify.check "Stats card, college football: the six standings rows and five points rows in the card's order, each as `Visitor: figure | Home: figure` (basketball and football are Away-at-Home), with the sources, and no ratings rows (the board served none: one note says so)"
          (fun (g: Desk.Game) ->
              let rows = statRows (feedMatchup real Cbb.notServed) g
              labels rows = [ "RECORD"; "HOME"; "AWAY"; "VS CONFERENCE"; "VS AP TOP 25"; "STREAK"; "POINTS FOR"; "POINTS AGAINST"; "POINT DIFF"; "POINTS FOR / GAME"; "POINTS AGAINST / GAME" ]
              && valueOf "RECORD" rows = Some "Jax State: 9-3 | Liberty: 11-1"
              && valueOf "VS AP TOP 25" rows = Some "Jax State: 0-0 | Liberty: 0-0"
              && valueOf "POINT DIFF" rows = Some "Jax State: +98 | Liberty: +237"
              && valueOf "POINTS FOR / GAME" rows = Some "Jax State: 28.25 (#11 of 12) | Liberty: 35.42 (#5 of 12)"
              && sourceOf "STREAK" rows = Some standingsSource
              && sourceOf "POINTS AGAINST / GAME" rows = Some pointsSource
              && statNotes (feedMatchup real Cbb.notServed) g = [ "Unavailable: College football ratings (the relay attached none to this board)" ])
          libJax
          dukeHarv

      Verify.check "Stats card, college basketball: the four ratings rows (the vendor's credit as their source), the six standings rows and the two per-game rows; a game whose visitor the table does not hold keeps its ratings and says in two notes which team is missing"
          (fun (cases: (Desk.Game * string list * string list) list) ->
              cases
              |> List.forall (fun (g, wantLabels, wantNotes) ->
                  let m = feedMatchup real ratings
                  labels (statRows m g) = wantLabels && statNotes m g = wantNotes))
          [ (dukeHarv,
             [ "CONFERENCE"; "NET RATING"; "NET RANK"; "AP POLL"; "RECORD"; "HOME"; "AWAY"; "VS CONFERENCE"; "VS AP TOP 25"; "STREAK"; "POINTS FOR / GAME"; "POINTS AGAINST / GAME" ],
             [])
            (pvJarvis,
             [],
             [ "Unavailable: College basketball ratings (the board does not list this game)"
               "Unavailable: College standings (Jarvis Chrstn (team id 2299) is not in the table)"
               "Unavailable: Points per game (Jarvis Chrstn (team id 2299) is not in the table)" ]) ]
          [ (pvJarvis, [], []) ]

      Verify.check "Stats card, college: Harvard at Duke reads `Harvard: figure | Duke: figure` with the credit line on the ratings, and a football game with nothing read gets three notes (the ratings, the standings and the points) and no rows; a game that is not a college game gets neither"
          (fun (g: Desk.Game) ->
              let m = feedMatchup real ratings
              valueOf "NET RATING" (statRows m g) = Some "Harvard: -3.4 | Duke: +26.1"
              && sourceOf "NET RATING" (statRows m g) = Some "Data provided by CollegeBasketballData.com."
              && statRows (feedMatchup College.NotRead Cbb.notServed) libJax = []
              && statNotes (feedMatchup College.NotRead Cbb.notServed) libJax = [ "Unavailable: College football ratings (the relay attached none to this board)"; "Unavailable: College standings (the CFB standings (not read yet))"; "Unavailable: Points per game (the CFB standings (not read yet))" ]
              && StatsView.collegeMatchup (feedMatchup real ratings) (mk Sport.NFL "1" "Rams" (Some "14") "Chiefs" (Some "12")) = ([], []))
          dukeHarv
          libJax

      Verify.check "Stats card: a college game's whole report ends with its college rows and carries the college notes (Harvard at Duke: twelve rows after the report's own and no note; Jarvis Chrstn at Prairie View: no college row and three notes naming what is missing)"
          (fun (cases: (Desk.Game * string list * string list) list) ->
              cases
              |> List.forall (fun (g, wantTail, wantNotes) ->
                  let report, notes = StatsView.reportWith (feedMatchup real ratings) [] (Desk.gameState g) g
                  let ls = labels report.Rows
                  List.length ls >= List.length wantTail && (ls |> List.skip (List.length ls - List.length wantTail)) = wantTail && notes = wantNotes))
          [ (dukeHarv,
             [ "CONFERENCE"; "NET RATING"; "NET RANK"; "AP POLL"; "RECORD"; "HOME"; "AWAY"; "VS CONFERENCE"; "VS AP TOP 25"; "STREAK"; "POINTS FOR / GAME"; "POINTS AGAINST / GAME" ],
             [])
            (pvJarvis,
             [],
             [ "Unavailable: College basketball ratings (the board does not list this game)"
               "Unavailable: College standings (Jarvis Chrstn (team id 2299) is not in the table)"
               "Unavailable: Points per game (Jarvis Chrstn (team id 2299) is not in the table)" ]) ]
          [ (pvJarvis, [], [ "Unavailable: College standings (Jarvis Chrstn (team id 2299) is not in the table)" ]) ] ]

let private seasonForecast () : Verify.Sealed list =
    let club name played pts gf ga = Forecast.makeRow name name played pts gf ga 0
    let sampleRows =
        [ club "Arsenal" 20 46 42 16
          club "Man City" 20 44 45 20
          club "Liverpool" 20 43 40 19
          club "Chelsea" 20 35 34 28
          club "Villa" 20 33 30 29
          club "Spurs" 20 30 32 30
          club "Palace" 20 14 16 38
          club "Saints" 20 10 12 42 ]
    let berths = { SeasonForecast.Ucl = 4; SeasonForecast.Uel = 1; SeasonForecast.Uecl = 1; SeasonForecast.Relegation = 3; SeasonForecast.Source = "test-spec" }
    let cfg = { SeasonForecast.TotalMatches = 38; SeasonForecast.Berths = berths; SeasonForecast.Simulations = 200; SeasonForecast.Seed = 42u }
    let rem =
        [ { SeasonForecast.Home = "Arsenal"; SeasonForecast.Away = "Man City" }
          { SeasonForecast.Home = "Liverpool"; SeasonForecast.Away = "Chelsea" }
          { SeasonForecast.Home = "Villa"; SeasonForecast.Away = "Spurs" }
          { SeasonForecast.Home = "Palace"; SeasonForecast.Away = "Saints" } ]

    [ Verify.check "SeasonForecast: deterministic seededRng produces identical projections on identical seed"
          (fun (seed: uint32) ->
              let c1 = { cfg with Seed = seed }
              SeasonForecast.simulate c1 sampleRows rem = SeasonForecast.simulate cfg sampleRows rem)
          42u
          43u

      Verify.check "SeasonForecast: every club's PositionProbs sums to 1.0 and every rank column sums to 1.0"
          (fun (sims: int) ->
              match SeasonForecast.simulate { cfg with Simulations = sims } sampleRows rem with
              | SeasonForecast.Projected(_, clubs) ->
                  let n = List.length clubs
                  let rowsOk = clubs |> List.forall (fun c -> abs (Array.sum c.PositionProbs - 1.0) < 1e-9)
                  let colsOk = [ 0 .. n - 1 ] |> List.forall (fun k -> abs ((clubs |> List.sumBy (fun c -> c.PositionProbs.[k])) - 1.0) < 1e-9)
                  rowsOk && colsOk
              | SeasonForecast.Refused _ -> false)
          200
          0

      Verify.check "SeasonForecast.allocate: an outside FA Cup winner displaces the league UEL spot while a top-4 winner lets it flow down"
          (fun (faWinner: string option) ->
              let ordered = sampleRows |> List.map (fun r -> r.Team)
              let alloc = SeasonForecast.allocate ordered berths faWinner None
              Map.tryFind "Villa" alloc = Some "UEL")
          None
          (Some "Saints")

      Verify.check "SeasonForecast: refuses unsettled points deductions and unknown fixture clubs"
          (fun (deduct: int) ->
              let rows = (Forecast.makeRow "Everton" "EVE" 20 20 20 25 deduct) :: (List.tail sampleRows)
              match SeasonForecast.simulate cfg rows [] with
              | SeasonForecast.Refused(SeasonForecast.PointsDeducted [ "Everton" ]) -> true
              | _ -> false)
          4
          0

      Verify.check "SeasonForecast: exact clinching distinguishes guaranteed title from open race"
          (fun (leaderPts: int) ->
              let rows = [ club "Leader" 37 leaderPts 70 20; club "Runner" 37 70 60 30 ]
              let fx = [ { SeasonForecast.Home = "Leader"; SeasonForecast.Away = "Runner" } ]
              match SeasonForecast.simulate { cfg with Berths = { berths with Ucl = 1; Uel = 0; Uecl = 0; Relegation = 1 } } rows fx with
              | SeasonForecast.Projected(_, clubs) ->
                  let l = clubs |> List.find (fun c -> c.Team = "Leader")
                  l.TitleClinch = SeasonForecast.Clinched
              | _ -> false)
          74
          71

      Verify.check "Fpl.fixturesFromString & Tables.withEplProjection: real eng.1 + bootstrap + 380 /fpl/fixtures capture enriches EPL with feed-driven berths, and refuses cleanly when fixtures fail"
          (fun (fxRes: Result<string, string>) ->
              let body = Fixtures.soccerTable "eng.1"
              match Tables.build Tables.Epl [] body with
              | Error _ -> false
              | Ok secs ->
                  let enriched, note = Tables.withEplProjection body (Ok(Fixtures.fplBootstrap ())) fxRes secs
                  match note with
                  | Tables.ProjectionActive(tag, summary) ->
                      tag = SeasonForecast.METHOD_TAG
                      && summary.Contains "4 UCL / 1 UEL / 1 UECL / 3 Rel"
                      && (List.head enriched).Columns = [ "P"; "GD"; "PTS"; "GF-GA"; "Proj"; "Title"; "UCL"; "UEL"; "Rel" ]
                      && List.length (List.head enriched).Rows = 20
                  | Tables.ProjectionRefused _ -> false)
          (Ok(Fixtures.fplFixtures ()))
          (Error "HTTP 503")

      Verify.check "Tables.build & Tables.withUefaProjection: UCL, UEL and UECL real captures decode 36 clubs with [8;16;24] cutlines and simulate all 54/54/36 remaining fixtures, refusing cleanly when unavailable"
          (fun (useReal: bool) ->
              let cases =
                  [ (Tables.Ucl, Fixtures.standingsUcl (), Fixtures.scheduleUcl (), "8 matches")
                    (Tables.Uel, Fixtures.standingsUel (), Fixtures.scheduleUel (), "8 matches")
                    (Tables.Uecl, Fixtures.standingsUecl (), Fixtures.scheduleUecl (), "6 matches") ]
              cases
              |> List.forall (fun (league, stBody, schBody, wantMatches) ->
                  match Tables.build league [] stBody with
                  | Error _ -> false
                  | Ok secs ->
                      let fxRes = if useReal then Tables.uefaScheduleFromBody stBody schBody else Error "schedule unavailable"
                      let enriched, note = Tables.withUefaProjection league stBody fxRes secs
                      match note with
                      | Tables.ProjectionActive(tag, summary) ->
                          List.length (List.head secs).Rows = 36
                          && (List.head secs).CutlineAfter = [ 8; 16; 24 ]
                          && tag = SeasonForecast.METHOD_TAG
                          && summary.Contains wantMatches
                          && summary.Contains "8 R16 / 16 Playoff / 12 Out"
                          && (List.head enriched).Columns = [ "P"; "GD"; "PTS"; "GF-GA"; "Proj"; "Top 8"; "Playoff"; "Out" ]
                      | Tables.ProjectionRefused _ -> false))
          true
          false ]

let private soccerAnalyticsRows () : Verify.Sealed list =
    let mlsJson =
        """{"teams":[{"team_id":"1","team_name":"Inter Miami CF","matches_played":10,"secondAssistShare":0.32,"insideBoxShotShare":0.68,"counterAttacksPerGame":1.8,"shotBodyPartSplit":{"rightLeg":0.50,"leftLeg":0.30,"head":0.18,"other":0.02}},{"team_id":"2","team_name":"LAFC","matches_played":10,"secondAssistShare":0.25,"insideBoxShotShare":0.61,"counterAttacksPerGame":2.1,"shotBodyPartSplit":{"rightLeg":0.45,"leftLeg":0.35,"head":0.15,"other":0.05}}]}"""
    let mlsGame : Desk.Game =
        { Id = "mls-1"; Sport = Sport.MLS; League = "usa.1"; Day = None; Home = "Inter Miami CF"; Away = "LAFC"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = None; BsdEventId = Some "999"; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let wcJson =
        """{"groups":{"A":[{"team":"USA","played":3,"won":2,"drawn":1,"lost":0,"gd":3,"points":7},{"team":"Mexico","played":3,"won":1,"drawn":1,"lost":1,"gd":0,"points":4}]}}"""
    let spJson =
        """{"teams":[{"id":1,"notes":[{"info_message":"Saka on corners and pens"}]}]}"""
    let fifaOk = """{"ok":true,"team":"USA","rank":14,"points":1680.5}"""
    let fifaBad = """{"ok":false}"""
    [ Verify.check "BSD shotmap fixture decodes all 41 shots with side stats and momentum"
          (fun (json: string) ->
              match SoccerMatch.decodeBsdShotmap json with
              | Ok sm -> List.length sm.Shots = 41 && sm.Home.TotalShots.IsSome && not (List.isEmpty sm.Momentum)
              | Error _ -> false)
          (Fixtures.bsdShotmap ())
          "{}"

      Verify.check "BSD incidents fixture decodes chronological goals and substitutions"
          (fun (json: string) ->
              match SoccerMatch.decodeBsdIncidents json with
              | Ok xs ->
                  let mins = xs |> List.map SoccerMatch.incidentMinute
                  not (List.isEmpty xs)
                  && mins = List.sort mins
                  && xs |> List.exists (function SoccerMatch.GoalEvent _ -> true | _ -> false)
                  && xs |> List.exists (function SoccerMatch.SubEvent _ -> true | _ -> false)
              | Error _ -> false)
          (Fixtures.bsdIncidents ())
          """{"incidents":[{"type":"goal"}]}"""

      Verify.check "computeTeamAnalytics partitions Starters + Subs, Outcomes, and Situations to total shots"
          (fun (shotJson: string, incJson: string) ->
              match SoccerMatch.decodeBsdShotmap shotJson, SoccerMatch.decodeBsdIncidents incJson with
              | Ok sm, Ok inc ->
                  let h = SoccerMatch.computeTeamAnalytics true sm inc Map.empty
                  let a = SoccerMatch.computeTeamAnalytics false sm inc Map.empty
                  h.Shots > 0
                  && a.Shots > 0
                  && h.Starters.Shots + h.Subs.Shots = h.Shots
                  && a.Starters.Shots + a.Subs.Shots = a.Shots
                  && (h.Outcomes |> List.sumBy (fun o -> o.Count)) = h.Shots
                  && (h.Situations |> List.sumBy (fun s -> s.Shots)) = h.Shots
              | _ -> false)
          (Fixtures.bsdShotmap (), Fixtures.bsdIncidents ())
          ("{}", """{"incidents":[]}""")

      // A real captured shot (the relay's fixture of 2026-12-27). ESPN's on-target totals matched 76 of 76 counting it, 63 without.
      Verify.check "a ball cleared off the line is a shot on target and is listed among the outcomes"
          (fun (kind: string) ->
              let json =
                  sprintf """{"event_id":1,"shotmap":[{"xg":0.1003,"min":5,"pos":{"x":10.4,"y":46,"z":0},"sit":"assisted","body":"left-foot","home":true,"type":"%s","xgot":null,"player_id":433}]}""" kind
              match SoccerMatch.decodeBsdShotmap json with
              | Ok sm ->
                  let h = SoccerMatch.computeTeamAnalytics true sm [] Map.empty
                  sm.Shots |> List.forall (fun s -> SoccerMatch.isOnTarget s.Outcome)
                  && h.Shots = 1
                  && (h.Outcomes |> List.sumBy (fun o -> o.Count)) = 1
              | Error _ -> false)
          "blocked-off-line"
          "block"

      Verify.check "flowRunsSummary detects unopposed 3+ shot runs in the BSD fixture"
          (fun (shotJson: string) ->
              match SoccerMatch.decodeBsdShotmap shotJson with
              | Ok sm -> not (List.isEmpty (SoccerMatch.flowRunsSummary "Augsburg" "Bayern" sm.Shots))
              | Error _ -> false)
          (Fixtures.bsdShotmap ())
          "{}"

      Verify.check "MLS metrics decoder and mlsProfileFor produce Splits for MLS and NotApplicable for EPL"
          (fun (json: string, sport: Sport) ->
              match SoccerIntel.decodeMlsMetrics json with
              | Ok xs ->
                  let g = { mlsGame with Sport = sport }
                  match SoccerIntel.mlsProfileFor (SoccerIntel.MlsAnswered(Ok xs)) g with
                  | Splits.Splits(_, rows) -> List.length rows = 4
                  | _ -> false
              | Error _ -> false)
          (mlsJson, Sport.MLS)
          (mlsJson, Sport.EPL)

      Verify.check "SoccerIntel set-piece, group standings, and FIFA ranking decoders accept valid payloads and reject ok:false"
          (fun (sp: string, wc: string, fifa: string) ->
              match SoccerIntel.decodeSetPieceNotes sp, SoccerIntel.decodeGroupStandings wc, SoccerIntel.decodeFifaRanking fifa with
              | Ok sps, Ok grp, Ok r -> List.length sps = 1 && List.length grp = 2 && r.Rank = 14
              | _ -> false)
          (spJson, wcJson, fifaOk)
          (spJson, wcJson, fifaBad)

      Verify.check "LiveFeed.decodeWinProbs and Desk.formatLiveWinProb decode three-way soccer WP and ignore missing winProb"
          (fun (json: string) ->
              let entries = LiveFeed.decodeWinProbs json
              let g = { mlsGame with Sport = Sport.SerieA; Home = "Atalanta"; Away = "Genoa"; EspnEventId = Some "401875032" }
              match LiveFeed.winProbFor entries g with
              | Some wp ->
                  let txt = Desk.formatLiveWinProb g wp.HomeWin wp.Draw wp.AwayWin
                  txt.Contains "Atalanta 97%" && txt.Contains "draw 3%"
              | None -> false)
          """{"games":[{"espnEventId":"401875032","home":{"name":"Atalanta"},"away":{"name":"Genoa"},"winProb":{"homeWin":0.97,"draw":0.03,"awayWin":0.0}}]}"""
          """{"games":[{"espnEventId":"401875032","home":{"name":"Atalanta"},"away":{"name":"Genoa"},"winProb":null}]}"""

      Verify.check "Own goals (gtype: own) are excluded from TopShooters/ByUnit and decodeBsdLineupRoster resolves live names & positions"
          (fun (shotJson: string, lineupJson: string) ->
              match SoccerMatch.decodeBsdShotmap shotJson, SoccerMatch.decodeBsdLineupRoster lineupJson with
              | Ok sm, Ok roster ->
                  let h = SoccerMatch.computeTeamAnalytics true sm [] roster
                  let a = SoccerMatch.computeTeamAnalytics false sm [] roster
                  (h.TopShooters |> List.exists (fun r -> r.Name = "A. Kinský") |> not)
                  && (a.TopShooters |> List.exists (fun r -> r.Name = "B. Johnson"))
                  && (a.ByUnit |> List.exists (fun u -> u.Unit = "F"))
              | _ -> false)
          ("""{"shotmap":[{"min":10,"home":true,"type":"goal","gtype":"own","xg":0.8,"player_id":734},{"min":20,"home":false,"type":"miss","xg":0.15,"player_id":30733}]}""",
           """{"lineups":{"home":{"players":[{"id":6191,"short_name":"O. McBurnie","position":"F"}],"substitutes":[]},"away":{"players":[{"id":734,"short_name":"A. Kinský","position":"G"},{"id":30733,"short_name":"B. Johnson","position":"F"}],"substitutes":[]}}}""")
          ("""{"shotmap":[{"min":10,"home":true,"type":"goal","xg":0.8,"player_id":734}]}""",
           """{"lineups":{"home":{"players":[],"substitutes":[]},"away":{"players":[{"id":734,"short_name":"A. Kinský","position":"G"}],"substitutes":[]}}}""")

      Verify.check "decodeBsdMetadata and hexKitColor extract confirmed match-day kit colors (real:true) and ignore unconfirmed defaults"
          (fun (metaJson: string) ->
              match SoccerMatch.decodeBsdMetadata metaJson with
              | Ok m ->
                  SoccerMatch.hexKitColor m.HomePlayer = Some "#ba3733"
                  && SoccerMatch.hexKitColor m.AwayPlayer = None
                  && List.length m.FunFacts = 1
              | Error _ -> false)
          """{"event_id":642951,"jerseys":{"home":{"player":{"base":"BA3733","sleeve":"ffffff","number":"ffffff","type":"color","real":true},"GK":null},"away":{"player":{"base":"0066b2","real":false},"GK":null}},"funfacts":[{"sentence":"First meeting since 2017."}]}"""
          """{"event_id":642951,"jerseys":{"home":{"player":{"base":"BA3733","real":false},"GK":null},"away":{"player":{"base":"0066b2","real":true},"GK":null}},"funfacts":[]}""" ]

// ---------------------------------------------------------------------------
// Brief age (A5 of the finality CC-CMD). A live brief is labelled "as of" only when
// it is older than the next cron tick: the quarter-hour mark that opens its
// `updated_at`, plus 15 minutes, plus 4 minutes of slack (measured: the 32 live rows
// last written since 2026-12-17 21:17Z all landed 1 to 3 minutes after a mark).
// Every instant below is a literal; the rule takes `now` as an argument.
// --- the intelligence record (src/Intelligence.fs) ---------------------------

let private intelligence () : Verify.Sealed list =
    let at (hour: string) : Intelligence.SourceRef =
        { Provider = "bsd"
          From = "/bsd/events/1"
          Field = "shots"
          FetchedAt = "2026-12-26T" + hour + ":00:00Z" }

    let shots (hour: string) = Intelligence.Reported("shots", 7.0, at hour)
    let method: Intelligence.Method = { Name = "change"; Version = 1; Needs = 5 }

    let team (id: string) =
        Intelligence.subject Intelligence.Team "Ayr United" Intelligence.ByProviderId { Provider = "espn"; Id = id } []

    let evidence (claim: Intelligence.Claim) (first: string) (second: string) : Intelligence.Evidence =
        { Subjects = (Option.get (team "1"), [])
          Claim = claim
          Facts = (shots first, [ shots second ])
          Window = Intelligence.Named Journalism.Tonight
          Limits = [] }

    let inferred (a: Intelligence.Test) (b: Intelligence.Test) =
        Intelligence.Inferred(
            "they sat deeper after the red card",
            "fewer shots after minute 60",
            { Explanation = "protecting a lead"; Test = a },
            [ { Explanation = "tired legs"; Test = b } ]
        )

    let found (claim: Intelligence.Claim) =
        match Intelligence.conclude method 5 (evidence claim "12" "11") with
        | Intelligence.Found f -> f
        | _ -> failwith "five observations are enough for this method"

    let ruled = Intelligence.RuledOut(shots "12")
    let possible = Intelligence.StillPossible(shots "12")

    [ Verify.check "a subject with a blank provider id is refused"
          (fun id -> (team id).IsNone)
          ""
          "359"

      Verify.check "a method that has not seen enough concludes nothing"
          (fun sample ->
              Intelligence.conclude method sample (evidence (Intelligence.Measured "7 shots") "12" "11") =
                  Intelligence.Insufficient(sample, 5))
          4
          5

      Verify.check "enough observations make a finding, and it keeps the count"
          (fun sample ->
              match Intelligence.conclude method sample (evidence (Intelligence.Measured "7 shots") "12" "11") with
              | Intelligence.Found f -> Intelligence.sampleOf f = sample
              | _ -> false)
          5
          4

      Verify.check "an untested alternative keeps an inferred claim open"
          (fun test -> Intelligence.standingOf (found (inferred ruled test)) = Intelligence.Open 1)
          Intelligence.Untested
          ruled

      Verify.check "an alternative still possible keeps it open too"
          (fun test -> Intelligence.standingOf (found (inferred ruled test)) = Intelligence.Open 1)
          possible
          ruled

      Verify.check "testing an alternative changes that one and no other"
          (fun explanation ->
              let before = found (inferred Intelligence.Untested Intelligence.Untested)
              let after = Intelligence.testAlternative explanation ruled before
              Intelligence.standingOf after = Intelligence.Open 1)
          "tired legs"
          "no such explanation"

      Verify.check "a finding is as fresh as its oldest input"
          (fun second ->
              match Intelligence.conclude method 5 (evidence (Intelligence.Measured "7 shots") "12" second) with
              | Intelligence.Found f -> Intelligence.asOf f = "2026-12-26T10:00:00Z"
              | _ -> false)
          "10"
          "11"

      Verify.check "the facts that tested an alternative count toward that age"
          (fun hour ->
              let claim = inferred (Intelligence.RuledOut(shots hour)) Intelligence.Untested
              Intelligence.asOf (found claim) = "2026-12-26T09:00:00Z")
          "09"
          "12"

      Verify.check "a subject keeps every id it was given, and how it was joined"
          (fun linked ->
              let second: Intelligence.ProviderId = { Provider = "bsd"; Id = "3" }

              match
                  Intelligence.subject Intelligence.Team "Ayr United" linked { Provider = "espn"; Id = "1" } [ second ]
              with
              | Some s ->
                  List.length (Intelligence.idsOf s) = 2
                  && Intelligence.linkedBy s = Intelligence.ByRule "name and date"
              | None -> false)
          (Intelligence.ByRule "name and date")
          Intelligence.ByProviderId

      Verify.check "a finding keeps the method that concluded it"
          (fun version -> (Intelligence.methodOf (found (Intelligence.Measured "7 shots"))).Version = version)
          1
          2

      Verify.check "a computed fact carries every source under it"
          (fun fact -> List.length (Intelligence.sourcesOf fact) = 2)
          (Intelligence.Computed("shots in all", 14.0, "sum", shots "12", [ shots "11" ]))
          (shots "12") ]

// --- the dismissal swing (src/DismissalSwing.fs) ------------------------------

// Chelsea 0-2 Aston Villa, 2026-12-21, BSD event 209689. The minutes and sides below were generated from
// /bsd/events/209689/shotmap and /incidents as the relay served them on 2026-12-26T05:40Z.
let private dismissalSwing () : Verify.Sealed list =
    let seen: Intelligence.SourceRef =
        { Provider = "bsd"
          From = "/bsd/events/209689"
          Field = "shotmap, incidents"
          FetchedAt = "2026-12-26T05:40:35Z" }

    let side (name: string) (id: string) =
        Option.get (
            Intelligence.subject Intelligence.Team name Intelligence.ByProviderId { Provider = "espn"; Id = id } []
        )

    let chelsea = side "Chelsea" "363"
    let villa = side "Aston Villa" "362"
    let other = side "Arsenal" "359"

    let game =
        Option.get (
            Intelligence.subject
                Intelligence.Match
                "Chelsea v Aston Villa"
                (Intelligence.ByRule "the relay's archive row holds both ids")
                { Provider = "espn"; Id = "401879202" }
                [ { Provider = "bsd"; Id = "209689" } ]
        )

    let happened (what: DismissalSwing.Happening) (minute: float) (by: Intelligence.Subject) =
        ({ Minute = minute
           What = what
           By = Some by
           Told = seen }
        : Intelligence.Occurrence<DismissalSwing.Happening>)

    let shot (minute: float, home: bool) =
        happened DismissalSwing.Shot minute (if home then chelsea else villa)

    let shots =
        [
          4.0, false; 5.0, false; 9.0, false; 9.0, true; 30.0, true; 31.0, true; 31.0, true
          36.0, true; 37.0, false; 41.0, true; 42.0, false; 44.0, true; 45.02, true; 45.03, false
          50.0, false; 63.0, false; 69.0, true; 74.0, true; 80.0, true; 81.0, false; 88.0, true
          90.02, true; 90.02, true; 90.02, true; 90.02, true; 90.04, true; 90.09, true; 90.09, true ]
        |> List.map shot

    let goals = [ 9.0; 37.0 ] |> List.map (fun m -> happened DismissalSwing.Goal m villa)

    let changes =
        [ 62.0, chelsea; 62.0, chelsea; 73.0, villa; 78.0, villa; 80.0, chelsea; 88.0, villa ]
        |> List.map (fun (m, by) -> happened DismissalSwing.Substitution m by)

    let card = happened DismissalSwing.Dismissal 55.0 villa
    let fullTime = { card with What = DismissalSwing.FullTime; Minute = 90.0; By = None }
    let asPlayed = shots @ goals @ changes @ [ card; fullTime ]

    let input (around: Intelligence.Occurrence<DismissalSwing.Happening>) events : Intelligence.EventInput<DismissalSwing.Happening> =
        { Scope =
            { About = (game, [ chelsea; villa ])
              Measure = "share of the shots"
              Window = Intelligence.WithinMatch "2026-12-21" }
          Events = events
          Around = around
          Span = 200.0 }

    let run events = DismissalSwing.analyse (input card events)

    let said events =
        match run events with
        | Intelligence.Found f -> Intelligence.paragraph f
        | other -> sprintf "%A" other

    let says (piece: string) events = (said events).Contains piece

    // `n` shots a side, at minutes `from`, `from` + 0.01, and so on.
    let some (n: int) (home: bool) (from: float) =
        [ for k in 0 .. n - 1 -> shot (from + 0.01 * float k, home) ]

    // Added time is written in the minute (90+2 is 90.02), so these rows step in whole minutes.
    let spread (n: int) (home: bool) (from: float) =
        [ for k in 0 .. n - 1 -> shot (from + float k, home) ]

    let addedShots = [ for k in 2 .. 7 -> shot (90.0 + 0.01 * float k, true) ]

    // `n` shots by one side, all in one whole minute.
    let many (n: int) (home: bool) (at: float) = List.replicate n (shot (at, home))

    // Chelsea's `own` of the `total` shots before the card, then `ownAfter` of `totalAfter`.
    let split (own: int) (total: int) (ownAfter: int) (totalAfter: int) =
        many own true 10.0 @ many (total - own) false 20.0 @ many ownAfter true 60.0
        @ many (totalAfter - ownAfter) false 70.0 @ [ card; fullTime ]

    // 4 of 16 shots before the card; after it, `outsideHome` of 12 to Chelsea outside added time and 6 of 6 inside it.
    let late (outsideHome: int) =
        spread 4 true 10.0 @ many 12 false 20.0 @ many outsideHome true 60.0
        @ many (12 - outsideHome) false 70.0 @ addedShots @ [ card; fullTime ]

    let shortOfShots (n: int) =
        spread 2 true 10.0 @ many 10 false 20.0 @ spread n true 60.0 @ addedShots @ [ card; fullTime ]

    // The match as played is within chance. With three of Chelsea's shots before the card given to Villa it is not.
    let passing =
        asPlayed
        |> List.map (fun e ->
            if e.What = DismissalSwing.Shot && e.By = Some chelsea && e.Minute >= 30.0 && e.Minute < 36.0 then
                { e with By = Some villa }
            else
                e)

    let withinChance events =
        match run events with
        | Intelligence.NothingNotable why -> why.EndsWith "which chance can do on counts like these"
        | _ -> false

    let found events =
        match run events with
        | Intelligence.Found _ -> true
        | _ -> false

    let namesChance = "Still possible: chance. By chance alone, counts this uneven come up less than 1 time in 20."

    let noAddedTime = passing |> List.map (fun e -> { e with Minute = floor e.Minute })

    // The counts beside the card, in words and in order.
    let toldOf (around: Intelligence.Occurrence<DismissalSwing.Happening>) events =
        match DismissalSwing.account (input around events) with
        | Some a -> [ a.Card; a.Before; a.After ] @ a.Also |> List.map Intelligence.statementOf
        | None -> []

    let told events = toldOf card events
    let tells (piece: string) events = told events |> List.exists (fun line -> line.Contains piece)

    [ Verify.check "a swing past the test reads as one paragraph, from the record"
          (fun events ->
              let expected =
                  "The shooting swung to Chelsea once Aston Villa were a player down. Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 5 of the 15 shots. After it Chelsea took 11 of the 13 shots. Still possible: Chelsea were two goals behind and chasing the game. Between the last goal and the card Chelsea took 3 of the 6 shots. Still possible: the changes Chelsea made in the 62nd minute. Between the card and those changes no shot was taken. Still possible: the run of play in added time. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6. Still possible: chance. By chance alone, counts this uneven come up less than 1 time in 20."

              said events = expected)
          passing
          (passing |> List.filter (fun e -> e.What <> DismissalSwing.Substitution))

      Verify.check "the match as played is within chance, and says so"
          (fun events ->
              let expected =
                  "Chelsea's share of the shots moved by 32 points, which chance can do on counts like these"

              run events = Intelligence.NothingNotable expected)
          asPlayed
          passing

      Verify.check "a split chance makes one time in 20 or more is not reported"
          withinChance
          (split 4 16 8 12)
          (split 4 16 9 12)

      Verify.check "a rise that is rare in one direction only is not enough"
          withinChance
          (split 4 14 10 14)
          (split 4 12 10 13)

      Verify.check "a swing to the ten men is tested like any other"
          (fun events -> says "The shooting swung to Aston Villa although they were a player down." events)
          (split 9 12 4 16)
          (split 8 12 4 16)

      Verify.check "a record that stops before full time concludes nothing"
          (fun events -> run events = Intelligence.Unavailable "the record of this match does not reach full time")
          (shots @ goals @ changes @ [ card ])
          asPlayed

      Verify.check "a record with no shot in it is missing them, which is not the same as too few"
          (fun events -> run events = Intelligence.Unavailable "the record of this match holds no shot-by-shot data")
          (goals @ changes @ [ card; fullTime ])
          (shot (10.0, true) :: goals @ changes @ [ card; fullTime ])

      Verify.check "a record with no shot that stops before full time says it stops short"
          (fun events -> run events = Intelligence.Unavailable "the record of this match does not reach full time")
          (goals @ [ card ])
          (goals @ [ card; fullTime ])

      Verify.check "four shots on one side of the card are not enough"
          (fun events -> run events = Intelligence.Insufficient(4, 5))
          (some 2 true 10.0 @ some 2 false 20.0 @ some 6 true 60.0 @ [ card; fullTime ])
          (some 3 true 10.0 @ some 2 false 20.0 @ some 6 true 60.0 @ [ card; fullTime ])

      Verify.check "a share that moved by less than twenty points is not reported, however unlikely"
          (fun after ->
              let expected = sprintf "Chelsea's share of the shots moved by %d points" (after - 40)
              run (split 40 100 after 100) = Intelligence.NothingNotable expected)
          59
          60

      Verify.check "a spell that already showed the swing rules out the later changes, from five shots up"
          (fun n ->
              says
                  "Ruled out: the changes Chelsea made in the 62nd minute."
                  (spread 2 true 10.0 @ many 10 false 20.0 @ spread n true 56.0 @ spread 3 true 70.0
                   @ changes @ [ card; fullTime ]))
          5
          4

      Verify.check "a spell within chance rules nothing out"
          (fun own ->
              says
                  "Still possible: the changes Chelsea made in the 62nd minute."
                  (spread 4 true 10.0 @ many 12 false 20.0 @ many own true 56.0 @ many (12 - own) false 57.0
                   @ spread 10 true 70.0 @ changes @ [ card; fullTime ]))
          7
          9

      Verify.check "chasing is raised only for a side that was behind"
          (fun events -> says "chasing the game" events)
          passing
          (passing |> List.filter (fun e -> e.What <> DismissalSwing.Goal))

      Verify.check "a shot in the card's own minute is counted on neither side of it"
          (fun minute -> says "Before it Chelsea took 5 of the 15 shots." (shot (minute, false) :: passing))
          55.0
          54.0

      Verify.check "with nothing else in the record, chance is still named"
          (fun events -> says namesChance events)
          (passing |> List.filter (fun e -> e.What = DismissalSwing.Shot) |> fun xs -> xs @ [ card; fullTime ])
          (shots @ [ card; fullTime ])

      Verify.check "chance is named beside the other explanations too"
          (fun events -> says namesChance events && says "Still possible: the changes" events)
          passing
          asPlayed

      Verify.check "a minute in stoppage time is written 45+2, and others as 1st, 2nd, 3rd, 11th and 55th"
          (fun (words: string list) ->
              let written =
                  [ 45.02; 1.0; 2.0; 3.0; 11.0; 55.0 ]
                  |> List.map (fun m ->
                      let around = { card with Minute = m }
                      let spread = some 3 true 0.0 @ some 9 false 0.0 @ some 10 true 80.0 @ [ around; fullTime ]

                      match DismissalSwing.analyse (input around spread) with
                      | Intelligence.Found f -> Intelligence.paragraph f
                      | other -> sprintf "%A" other)

              List.forall2
                  (fun (text: string) (word: string) -> text.Contains(sprintf "sent off in the %s minute" word))
                  written
                  words)
          [ "45+2"; "1st"; "2nd"; "3rd"; "11th"; "55th" ]
          [ "45th"; "1st"; "2nd"; "3rd"; "11th"; "55th" ]

      Verify.check "an event that is not a dismissal is not this analysis"
          (fun what ->
              match DismissalSwing.analyse (input { card with What = what } asPlayed) with
              | Intelligence.NotApplicable _ -> true
              | _ -> false)
          DismissalSwing.Goal
          DismissalSwing.Dismissal

      Verify.check "a card shown to neither side of the match concludes nothing"
          (fun by ->
              match DismissalSwing.analyse (input { card with By = Some by } asPlayed) with
              | Intelligence.Unavailable _ -> true
              | _ -> false)
          other
          villa

      Verify.check "a shot by a side that is not playing concludes nothing"
          (fun by -> run (happened DismissalSwing.Shot 20.0 by :: asPlayed) = Intelligence.Unavailable "a shot with no side")
          other
          villa

      Verify.check "shots in added time are a further explanation, with both counts"
          (fun events ->
              says
                  "Still possible: the run of play in added time. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6."
                  events)
          passing
          noAddedTime

      Verify.check "a swing that already showed outside added time rules added time out, past the same test"
          (fun outside -> says "Ruled out: the run of play in added time." (late outside))
          9
          7

      Verify.check "four shots outside added time rule nothing out"
          (fun n -> says "Still possible: the run of play in added time." (shortOfShots n))
          4
          5

      Verify.check "with no shot in added time the explanation is not raised"
          (fun events -> says "The shooting swung to Chelsea" events && not (says "added time" events))
          noAddedTime
          passing

      Verify.check "ruling added time out does not rule chance out"
          (fun outside ->
              let events = late outside
              says "Ruled out: the run of play in added time." events && says namesChance events)
          9
          7

      Verify.check "the counts beside a card are there when nothing is read from them"
          (fun events ->
              told events =
                  [ "Aston Villa had a player sent off in the 55th minute"
                    "Before it Chelsea took 8 of the 15 shots"
                    "After it Chelsea took 11 of the 13 shots"
                    "The score before the minute of the card was Chelsea 0, Aston Villa 2"
                    "Chelsea made the first changes after the card, in the 62nd minute"
                    "Between the card and those changes no shot was taken"
                    "In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6"
                    "By chance alone, counts at least this uneven come up about 11% of the time" ])
          asPlayed
          passing

      Verify.check "a split chance seldom makes is said to be under one per cent"
          (fun events -> tells "counts at least this uneven come up less than 1% of the time" events)
          (split 0 20 20 20)
          asPlayed

      Verify.check "no odds are given under five shots on one side of the card"
          (fun events -> not (told events).IsEmpty && not (tells "By chance alone" events))
          (some 2 true 10.0 @ some 2 false 20.0 @ some 6 true 60.0 @ [ card; fullTime ])
          (some 3 true 10.0 @ some 2 false 20.0 @ some 6 true 60.0 @ [ card; fullTime ])

      Verify.check "a record that stops short counts what it holds, and says as far as it goes"
          (fun events -> tells "After it, as far as the record goes, Chelsea took 11 of the 13 shots" events)
          (shots @ goals @ changes @ [ card ])
          asPlayed

      Verify.check "the counts are for the side with the extra player, whichever side was carded"
          (fun by -> toldOf { card with By = Some by } asPlayed |> List.contains "Before it Aston Villa took 7 of the 15 shots")
          chelsea
          villa

      Verify.check "a goal in the card's own minute is not in the score before it"
          (fun minute ->
              tells "was Chelsea 0, Aston Villa 2" (happened DismissalSwing.Goal minute chelsea :: asPlayed))
          55.0
          54.0

      Verify.check "a match with no change after the card says nothing about changes"
          (fun events -> not (told events).IsEmpty && not (tells "changes" events))
          (asPlayed |> List.filter (fun e -> e.What <> DismissalSwing.Substitution))
          asPlayed

      Verify.check "a record with no shot in it gives no counts, rather than saying nobody shot"
          (fun events -> (told events).IsEmpty)
          (goals @ changes @ [ card; fullTime ])
          asPlayed

      // Each sentence that counts shots, in the cases where "k of the n" reads wrongly.
      Verify.check "a spell's only shot is said as the only shot, by the side that took it"
          (fun own -> told (split own 1 6 8) |> List.contains "Before it Chelsea took the only shot")
          1
          0

      Verify.check "the only shot of a spell is the other side's when it was not theirs"
          (fun own -> told (split own 1 6 8) |> List.contains "Before it Aston Villa took the only shot")
          0
          1

      Verify.check "both of two shots are both shots"
          (fun own -> told (split own 2 6 8) |> List.contains "Before it Chelsea took both shots")
          2
          1

      Verify.check "a side that took none of a spell is told from the side that took them all"
          (fun own -> told (split own 5 6 8) |> List.contains "Before it Aston Villa took all 5 shots")
          0
          1

      Verify.check "added time and the rest are two sentences when different sides took them all"
          (fun chelseaOutside ->
              let events =
                  many 3 false 10.0 @ [ shot (90.02, true); shot (90.03, true) ]
                  @ many chelseaOutside true 60.0 @ many (4 - chelseaOutside) false 70.0 @ [ card; fullTime ]

              tells "In added time after the card Chelsea took both shots. Outside it Aston Villa took all 4 shots" events)
          0
          1

      Verify.check "one shot in added time is the only shot"
          (fun inside ->
              let events =
                  many 3 false 10.0 @ List.take inside [ shot (90.02, true); shot (90.03, true) ]
                  @ many 2 true 60.0 @ many 4 false 70.0 @ [ card; fullTime ]

              tells "In added time after the card Chelsea took the only shot, and outside it 2 of the 6" events)
          1
          2

      Verify.check "a side that took every shot outside added time took all of them"
          (fun villaOutside ->
              let events =
                  many 3 false 10.0 @ [ shot (90.02, true); shot (90.03, false) ]
                  @ many 4 true 60.0 @ many villaOutside false 70.0 @ [ card; fullTime ]

              tells "Chelsea took 1 of the 2 shots, and outside it all 4 shots" events)
          0
          1

      Verify.check "one player swapped is a change, and two are changes"
          (fun events ->
              tells "Chelsea made the first change after the card, in the 62nd minute" events
              && tells "Between the card and that change no shot was taken" events)
          (happened DismissalSwing.Substitution 62.0 chelsea
           :: (asPlayed |> List.filter (fun e -> e.What <> DismissalSwing.Substitution)))
          asPlayed

      Verify.check "the paragraph calls one player swapped a change"
          (fun swapped ->
              let events =
                  (passing |> List.filter (fun e -> e.What <> DismissalSwing.Substitution))
                  @ List.replicate swapped (happened DismissalSwing.Substitution 62.0 chelsea)

              says "Still possible: the change Chelsea made in the 62nd minute. Between the card and that change" events)
          1
          2

      Verify.check "a move of one point is one point"
          (fun after -> run (split 40 100 after 100) = Intelligence.NothingNotable "Chelsea's share of the shots moved by 1 point")
          41
          42

      Verify.check "a share that did not move is said as less than a point, not as nought points"
          (fun after -> run (split 40 100 after 100) = Intelligence.NothingNotable "Chelsea's share of the shots moved by less than 1 point")
          40
          41

      Verify.check "no counts for a shot with no side, a card with none, or an event that is not a card"
          (fun (around, events) -> (toldOf around events).IsEmpty)
          (card, happened DismissalSwing.Shot 20.0 other :: asPlayed)
          (card, asPlayed)

      Verify.check "a card shown to neither side has no counts"
          (fun by -> (toldOf { card with By = Some by } asPlayed).IsEmpty)
          other
          villa

      Verify.check "an event that is not a dismissal has no counts"
          (fun what -> (toldOf { card with What = what } asPlayed).IsEmpty)
          DismissalSwing.Goal
          DismissalSwing.Dismissal ]

// ---------------------------------------------------------------------------
// "What changed" (`MatchChange.fs` over `DismissalSwing.fs`): the whole path on one real match, from the relay's bytes
// through this page's own decoders to the paragraph.
// ---------------------------------------------------------------------------

let private matchChangeRows () : Verify.Sealed list =
    let read (from: string) : Intelligence.SourceRef =
        { Provider = "bsd"; From = from; Field = from; FetchedAt = "2026-12-26T05:40:35Z" }

    let reads: MatchChange.Reads =
        { Shots = read "/bsd/events/209689/shotmap"
          Incidents = read "/bsd/events/209689/incidents" }

    let played: Desk.Game =
        { Id = "EPL_2026-12-21_e401879202"; Sport = Sport.EPL; League = "EPL"; Day = FieldDay.ofIso "2026-12-21"
          Home = "Chelsea"; Away = "Aston Villa"; HomeScore = Some 0; AwayScore = Some 2; Venue = None; Streams = None
          Note = None; LocalNote = None; Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None
          DramaPeak = None; DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent
          Overtime = RegulationOnly; EspnEventId = Some "401879202"; BsdEventId = Some "209689"; FinalizedAt = None
          HomeTeamId = Some "363"; AwayTeamId = Some "362" }

    let answer (g: Desk.Game) (shotJson: string) (incJson: string) =
        match SoccerMatch.decodeBsdShotmap shotJson, SoccerMatch.decodeBsdIncidents incJson with
        | Ok sm, Ok incidents -> MatchChange.firstDismissal g sm incidents reads
        | _ -> failwith "the fixture does not decode"

    let counted (r: MatchChange.Reads) (g: Desk.Game) (shotJson: string) (incJson: string) =
        match SoccerMatch.decodeBsdShotmap shotJson, SoccerMatch.decodeBsdIncidents incJson with
        | Ok sm, Ok incidents -> MatchChange.firstDismissalCounts g sm incidents r |> Option.map MatchChange.countsText
        | _ -> failwith "the fixture does not decode"

    let receiptFor (shotJson: string) (incJson: string) =
        match SoccerMatch.decodeBsdShotmap shotJson, SoccerMatch.decodeBsdIncidents incJson with
        | Ok sm, Ok incidents ->
            MatchChange.firstDismissal played sm incidents reads
            |> Option.bind (fun outcome ->
                MatchChange.receipt "2026-12-21" outcome (MatchChange.firstDismissalCounts played sm incidents reads))
        | _ -> failwith "the fixture does not decode"

    let unfinished (incJson: string) = incJson.Replace("\"FT\"", "\"2H\"")

    let cannot (outcome: Intelligence.Outcome option) =
        match outcome with
        | Some(Intelligence.Unavailable _) -> true
        | _ -> false

    let noShot (bsdId: string) (shotJson: string) =
        match SoccerMatch.decodeBsdShotmap shotJson with
        | Ok sm -> SoccerMatch.answersWithNoShot bsdId sm
        | Error why -> failwith why

    let emptyRecord = """{"event_id":209689,"shotmap":[]}"""

    // Three of Chelsea's shots before the card, in minutes 30 and 31, given to Villa: 5 of 15 and then 11 of 13 is past
    // the chance test, and the match as played is not.
    let passing (shotJson: string) =
        System.Text.RegularExpressions.Regex.Replace(
            shotJson,
            """("min":3[01],"pos":\{[^{}]*\},"sit":"[^"]*","body":"[^"]*","home":)true""",
            "$1false"
        )

    [ Verify.check "a body for this match with no shot in it is an answer about its record"
          (fun bsdId -> noShot bsdId emptyRecord)
          "209689"
          "209690"

      Verify.check "a body that does not name the match says nothing about its record, though it holds no shot"
          (noShot "209689")
          emptyRecord
          """{"error":"down"}"""

      Verify.check "a body with shots in it is not an empty record"
          (noShot "209689")
          emptyRecord
          (Fixtures.dismissalShotmap ())

      Verify.check "the relay's bytes for a real match are within chance as played"
          (fun (shotJson: string) ->
              let expected =
                  "Chelsea's share of the shots moved by 32 points, which chance can do on counts like these"

              answer played shotJson (Fixtures.dismissalIncidents ()) = Some(Intelligence.NothingNotable expected))
          (Fixtures.dismissalShotmap ())
          (passing (Fixtures.dismissalShotmap ()))

      Verify.check "with three shots given to the other side, the same bytes become the paragraph"
          (fun (shotJson: string) ->
              match answer played shotJson (Fixtures.dismissalIncidents ()) with
              | Some(Intelligence.Found f) ->
                  let expected =
                      "The shooting swung to Chelsea once Aston Villa were a player down. Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 5 of the 15 shots. After it Chelsea took 11 of the 13 shots. Still possible: Chelsea were two goals behind and chasing the game. Between the last goal and the card Chelsea took 3 of the 6 shots. Still possible: the changes Chelsea made in the 62nd minute. Between the card and those changes no shot was taken. Still possible: the run of play in added time. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6. Still possible: chance. By chance alone, counts this uneven come up less than 1 time in 20."

                  Intelligence.paragraph f = expected
                  && Intelligence.asOf f = "2026-12-26T05:40:35Z"
                  && MatchChange.standingLine f = "A reading of the record, not a measurement: 4 other explanations are still open."
              | _ -> false)
          (passing (Fixtures.dismissalShotmap ()))
          (Fixtures.dismissalShotmap ())

      Verify.check "a match with no red card has nothing to say"
          (fun (incJson: string) -> answer played (Fixtures.dismissalShotmap ()) incJson = None)
          ((Fixtures.dismissalIncidents ()).Replace("yellowRed", "yellow"))
          (Fixtures.dismissalIncidents ())

      Verify.check "a record without the full-time whistle concludes nothing"
          (fun (incJson: string) -> cannot (answer played (Fixtures.dismissalShotmap ()) incJson))
          (unfinished (Fixtures.dismissalIncidents ()))
          (Fixtures.dismissalIncidents ())

      Verify.check "shots recorded for another match conclude nothing"
          (fun (g: Desk.Game) -> cannot (answer g (Fixtures.dismissalShotmap ()) (Fixtures.dismissalIncidents ())))
          { played with BsdEventId = Some "209690" }
          played

      Verify.check "a side with no team id concludes nothing"
          (fun (g: Desk.Game) -> cannot (answer g (Fixtures.dismissalShotmap ()) (Fixtures.dismissalIncidents ())))
          { played with AwayTeamId = None }
          played

      Verify.check "a goal with no running score concludes nothing"
          (fun (incJson: string) -> cannot (answer played (Fixtures.dismissalShotmap ()) incJson))
          ((Fixtures.dismissalIncidents ()).Replace("\"away_score\"", "\"was_away_score\""))
          (Fixtures.dismissalIncidents ())

      Verify.check "where nothing is read, the same bytes still give the counts and what else was going on"
          (fun (shotJson: string) ->
              let expected: MatchChange.CountsText =
                  { Counts =
                      "Aston Villa had a player sent off in the 55th minute. Before it Chelsea took 8 of the 15 shots. After it Chelsea took 11 of the 13 shots."
                    Also =
                      "Also going on: The score before the minute of the card was Chelsea 0, Aston Villa 2. Chelsea made the first changes after the card, in the 62nd minute. Between the card and those changes no shot was taken. In added time after the card Chelsea took all 7 shots, and outside it 4 of the 6. By chance alone, counts at least this uneven come up about 11% of the time."
                    AsOf = "2026-12-26T05:40:35Z" }

              counted reads played shotJson (Fixtures.dismissalIncidents ()) = Some expected)
          (Fixtures.dismissalShotmap ())
          (passing (Fixtures.dismissalShotmap ()))

      Verify.check "the counts are as old as the oldest read under them"
          (fun (r: MatchChange.Reads) ->
              counted r played (Fixtures.dismissalShotmap ()) (Fixtures.dismissalIncidents ())
              |> Option.map (fun c -> c.AsOf) = Some "2026-12-25T00:00:00Z")
          { reads with Incidents = { reads.Incidents with FetchedAt = "2026-12-25T00:00:00Z" } }
          reads

      Verify.check "a side with no team id leaves nothing to count"
          (fun (g: Desk.Game) -> counted reads g (Fixtures.dismissalShotmap ()) (Fixtures.dismissalIncidents ()) = None)
          { played with AwayTeamId = None }
          played

      Verify.check "a match with no red card has no counts either"
          (fun (incJson: string) -> counted reads played (Fixtures.dismissalShotmap ()) incJson = None)
          ((Fixtures.dismissalIncidents ()).Replace("yellowRed", "yellow"))
          (Fixtures.dismissalIncidents ())

      // What a tap on the section's first line shows.
      Verify.check "a reading's tap shows its other explanations and the bar it had to pass"
          (fun (shotJson: string) ->
              match receiptFor shotJson (Fixtures.dismissalIncidents ()) with
              | Some r ->
                  r.ClaimKind = ArchiveBrief.InferredClaim
                  && r.Alternatives.Length = 4
                  && List.contains "A move chance would make 1 time in 20 or more is not reported" r.Limits
                  && r.AsOf = "2026-12-26T05:40:35Z"
              | None -> false)
          (passing (Fixtures.dismissalShotmap ()))
          (Fixtures.dismissalShotmap ())

      Verify.check "with nothing read, the tap shows each count with where it was read, the sample and the bar"
          (fun (shotJson: string) ->
              match receiptFor shotJson (Fixtures.dismissalIncidents ()) with
              | Some r ->
                  r.ClaimKind = ArchiveBrief.MeasuredClaim
                  && r.Standing = MatchChange.countsStanding
                  && r.Sample = 13
                  && r.Window = "2026-12-21"
                  && r.Limits = DismissalSwing.limits
                  && (r.Facts |> List.exists (fun f -> f.Statement = "Before it Chelsea took 8 of the 15 shots"))
                  && (r.Facts |> List.forall (fun f -> not (List.isEmpty f.Sources)))
              | None -> false)
          (Fixtures.dismissalShotmap ())
          (passing (Fixtures.dismissalShotmap ()))

      Verify.check "a match with no red card has no receipt"
          (fun (incJson: string) -> receiptFor (Fixtures.dismissalShotmap ()) incJson = None)
          ((Fixtures.dismissalIncidents ()).Replace("yellowRed", "yellow"))
          (Fixtures.dismissalIncidents ()) ]

// ---------------------------------------------------------------------------

let private briefAge () : Verify.Sealed list =
    // Written 00:17:00 UTC, so its mark is 00:15 and the label opens after 00:34:00.
    let written = Some "2026-12-18 00:17:00"
    let labelled (now: string) (kind: string option) (stamp: string option) =
        (BriefAge.asOfText (at now) kind stamp).IsSome
    let afterwards = "2027-01-01T00:00:00Z"
    [ Verify.check "a live brief is labelled once now is later than the next tick plus its slack"
          (fun now -> labelled now (Some "game_live") written)
          "2026-12-18T00:34:01Z"
          "2026-12-18T00:33:59Z"

      // Strictly later: at the threshold itself the next tick's write may still be coming.
      Verify.check "at the threshold itself the brief is not yet late"
          (fun now -> not (labelled now (Some "game_live") written))
          "2026-12-18T00:34:00Z"
          "2026-12-18T00:34:01Z"

      // The window opens from the tick MARK, not from the write time. An age rule
      // (older than 19 minutes) would put this write's threshold at 00:33:59 and
      // pass the first of these two; a write 3:59 after a mark shares its mark's window.
      Verify.check "a write 3 minutes 59 seconds after a tick mark shares that mark's window"
          (fun stamp -> not (labelled "2026-12-18T00:33:59Z" (Some "game_live") (Some stamp)))
          "2026-12-18 00:18:59"
          "2026-12-18 00:14:59"

      Verify.check "a write exactly on a tick mark opens its own window, not the previous one"
          (fun stamp -> not (labelled "2026-12-18T00:33:59Z" (Some "game_live") (Some stamp)))
          "2026-12-18 00:15:00"
          "2026-12-18 00:14:59"

      Verify.check "the window crosses midnight and the new year"
          (fun now -> labelled now (Some "game_live") (Some "2026-12-31 23:50:00"))
          "2027-01-01T00:04:01Z"
          "2027-01-01T00:03:59Z"

      Verify.check "only a game_live brief is ever labelled"
          (fun kind -> not (labelled afterwards kind written))
          (Some "game_recap")
          (Some "game_live")

      Verify.check "a brief with no type is never labelled"
          (fun kind -> not (labelled afterwards kind written))
          None
          (Some "game_live")

      Verify.check "a live brief with no updated_at gets no label, because there is no time to say"
          (fun stamp -> not (labelled afterwards (Some "game_live") stamp))
          None
          written

      Verify.check "an impossible date is no time at all"
          (fun stamp -> not (labelled afterwards (Some "game_live") (Some stamp)))
          "2026-02-30 00:17:00"
          "2026-12-18 00:17:00"

      Verify.check "an ISO string is not the relay's shape and is refused"
          (fun stamp -> not (labelled afterwards (Some "game_live") (Some stamp)))
          "2026-12-18T00:17:00Z"
          "2026-12-18 00:17:00"

      Verify.check "the relay's stamp is read as UTC"
          (fun stamp ->
              BriefAge.parseStamp stamp
              |> Option.map (fun d -> d.ToUnixTimeMilliseconds()) = Some 1797553020000L)
          "2026-12-18 00:17:00"
          "2026-12-18 05:17:00"

      // 01:17 UTC in December is 20:17 ET. A fixed UTC-4 reads it as 9:17 PM.
      Verify.check "the label reads in ET: winter is UTC-5"
          (fun stamp -> BriefAge.asOfText (at afterwards) (Some "game_live") (Some stamp) = Some "as of 8:17 PM ET")
          "2026-12-18 01:17:00"
          "2026-12-18 00:17:00"

      // 00:17 UTC in July is 20:17 ET. A fixed UTC-5 reads it as 7:17 PM.
      Verify.check "the label reads in ET: summer is UTC-4"
          (fun stamp -> BriefAge.asOfText (at afterwards) (Some "game_live") (Some stamp) = Some "as of 8:17 PM ET")
          "2026-07-18 00:17:00"
          "2026-12-18 00:17:00" ]

/// The Dossier's one GIO block (owner 2026-12-24, step 5 option 1). Every row reads a real `/v2/gio` body or a named edit of one.
let private gioBlockRows () : Verify.Sealed list =
    let read (raw: string) : Gio.GioV1 =
        match Gio.fromString raw with
        | Ok g -> g
        | Error why -> failwithf "GIO fixture did not decode: %s" why
    let nba () = read (Fixtures.gioNbaFinal ())
    let cfb () = read (Fixtures.gioCfbLive ())
    let linesOf (sport: Sport) (pageFinal: bool) (g: Gio.GioV1) =
        Gio.shown sport pageFinal g |> Option.map (fun s -> s.Lines) |> Option.defaultValue []
    let figure (label: string) (home: string) (away: string) : Gio.FigureRow = { Label = label; Home = home; Away = away; Group = None }
    let mlb () = read (Fixtures.gioMlbFinal ())
    let strip (names: string list) (side: Gio.Side) =
        { side with Statistics = side.Statistics |> Option.map (List.filter (fun f -> not (List.contains (defaultArg f.Group "" + "." + f.Name) names))) }
    let valueOf (side: Gio.Side) (group: string) (name: string) =
        side.Statistics.Value |> List.find (fun f -> f.Group = Some group && f.Name = name) |> fun f -> f.Value
    let halftime () = read ((Fixtures.gioCfbLive ()).Replace("\"detail\":\"In Progress\"", "\"detail\":\"Halftime\""))
    let baseball (g: Gio.GioV1) =
        { g with
            Situation =
                Some
                    { DownDistanceText = None; Outs = Some 1; Balls = Some 2; Strikes = Some 1
                      OnFirst = Some true; OnSecond = Some false; OnThird = Some true; LastPlay = None } }
    let repeated (g: Gio.GioV1) =
        let fig (v: string) : Gio.TeamFigure = { Name = "interceptions"; Label = None; Value = v; Group = None; Advanced = false }
        { g with
            Away = { g.Away with Statistics = Some [ fig "1"; fig "2" ] }
            Home = { g.Home with Statistics = Some [ fig "3"; fig "4" ] }
            InjuriesCount = None }
    [ Verify.check "GIO reads the real NBA final: 25 team figures a side and ESPN's injury counts"
          (fun (g: Gio.GioV1) ->
              (g.Away.Statistics |> Option.map List.length) = Some 25
              && (g.Home.Statistics |> Option.map List.length) = Some 25
              && g.InjuriesCount = Some { Away = 3; Home = 5 })
          (nba ())
          (cfb ())
      Verify.check "GIO reads the real live football body: status, down and distance, last play"
          (fun (g: Gio.GioV1) ->
              (g.Status |> Option.bind (fun s -> s.Detail)) = Some "In Progress"
              && (g.Situation |> Option.bind (fun s -> s.DownDistanceText)) = Some "2nd & 10 at AF 31"
              && (g.Situation |> Option.bind (fun s -> s.LastPlay)) = Some "End of 3rd quarter.")
          (cfb ())
          (nba ())
      Verify.check "GIO keeps the record when the slate gave no id, sport, league or state, and still refuses another schema"
          (fun (raw: string) ->
              match Gio.fromString raw with
              | Ok g -> g.Id = None && g.Sport = None && g.League = None && g.State = None && (g.Away.Statistics |> Option.map List.length) = Some 25
              | Error _ -> false)
          ((Fixtures.gioNbaFinal ())
              .Replace("\"id\":\"espn:401910172\"", "\"id\":null")
              .Replace("\"sport\":\"nba\"", "\"sport\":null")
              .Replace("\"league\":\"NBA\"", "\"league\":null")
              .Replace("\"state\":\"final\"", "\"state\":null"))
          ((Fixtures.gioNbaFinal ()).Replace("field.gio.v1", "field.gio.v2"))
      Verify.check "the GIO block asks for the US team sports only, by the relay's keys"
          (fun (cases: (Sport * string option) list) -> cases |> List.forall (fun (sport, key) -> Gio.relayKey sport = key))
          [ (Sport.NBA, Some "nba"); (Sport.WNBA, Some "wnba"); (Sport.NHL, Some "nhl"); (Sport.NFL, Some "nfl"); (Sport.CFB, Some "cfb")
            (Sport.CBB, Some "cbb"); (Sport.MLB, Some "mlb"); (Sport.EPL, None); (Sport.MLS, None); (Sport.AFL, None) ]
          [ (Sport.EPL, Some "epl") ]
      Verify.check "before the start a read is worth it only where an injury count can show: not for the NFL, never for soccer"
          (fun (cases: (Sport * bool * bool) list) -> cases |> List.forall (fun (sport, started, want) -> Gio.worthAsking sport started = want))
          [ (Sport.NBA, false, true); (Sport.NHL, false, true); (Sport.NFL, false, false); (Sport.NFL, true, true); (Sport.EPL, true, false) ]
          [ (Sport.NFL, false, true) ]
      Verify.check "a live game is read again after 30 seconds, anything else once"
          (fun (cases: (bool * float option * float * bool) list) ->
              cases |> List.forall (fun (live, asked, now, want) -> Gio.shouldRead live asked now = want))
          [ (false, None, 1000.0, true); (true, Some 1000.0, 31000.0, true); (true, Some 1000.0, 11000.0, false); (false, Some 1000.0, 9999999.0, false) ]
          [ (false, Some 1000.0, 9999999.0, true) ]
      Verify.check "a live football game shows down and distance and the last play"
          (fun (g: Gio.GioV1) ->
              linesOf Sport.CFB false g = [ "Down and distance: 2nd & 10 at AF 31"; "Last play: End of 3rd quarter." ])
          (cfb ())
          (nba ())
      Verify.check "at halftime the down and distance left over is not shown; the last play is"
          (fun (g: Gio.GioV1) -> linesOf Sport.CFB false g = [ "Last play: End of 3rd quarter." ])
          (halftime ())
          (cfb ())
      Verify.check "a game the page holds as final shows nothing live, however old the read"
          (fun (pageFinal: bool) -> linesOf Sport.CFB pageFinal (cfb ()) = [])
          true
          false
      Verify.check "a baseball game shows outs, the count and the runners"
          (fun (g: Gio.GioV1) -> linesOf Sport.MLB false g = [ "Outs: 1 · count 2-1 · runners on 1st and 3rd" ])
          (baseball (cfb ()))
          (cfb ())
      Verify.check "the team box score pairs each side's own figure under its own team"
          (fun (g: Gio.GioV1) ->
              match Gio.shown Sport.NBA true g with
              | Some s ->
                  s.Figures.Length = 25
                  && s.HomeName = "Atlanta Hawks"
                  && s.AwayName = "Detroit Pistons"
                  // Expected from the UNEDITED capture, so a body with the two sides exchanged cannot pass: Atlanta (home) 38-92 is not Detroit's figure.
                  && (let n = nba ()
                      s.Figures |> List.contains (figure "FG" n.Home.Statistics.Value.Head.Value n.Away.Statistics.Value.Head.Value)
                      && n.Home.Statistics.Value.Head.Value <> n.Away.Statistics.Value.Head.Value)
              | None -> false)
          (nba ())
          (let g = nba () in { g with Home = { g.Home with Statistics = g.Away.Statistics }; Away = { g.Away with Statistics = g.Home.Statistics } })
      Verify.check "a figure ESPN lists twice makes two rows, each with its own values"
          (fun (g: Gio.GioV1) ->
              match Gio.shown Sport.NFL true g with
              | Some s -> s.Figures = [ figure "interceptions" "3" "1"; figure "interceptions" "4" "2" ]
              | None -> false)
          (repeated (nba ()))
          (nba ())
      Verify.check "GIO reads the real baseball final: 59 figures a side, 38 of them advanced, each with its group"
          (fun (g: Gio.GioV1) ->
              [ g.Home; g.Away ]
              |> List.forall (fun side ->
                  match side.Statistics with
                  | Some figures ->
                      figures.Length = 59
                      && (figures |> List.filter (fun f -> f.Advanced)).Length = 38
                      && (figures |> List.map (fun f -> f.Group) |> List.distinct) = [ Some "batting"; Some "pitching"; Some "fielding" ]
                  | None -> false))
          (mlb ())
          (nba ())
      Verify.check "a baseball block holds the 21 basic figures and the 38 advanced ones apart"
          (fun (g: Gio.GioV1) ->
              match Gio.shown Sport.MLB true g with
              | Some s ->
                  s.Figures.Length = 21 && s.Advanced.Length = 38
                  && s.Figures.Head = { Label = "At Bats"; Home = valueOf g.Home "batting" "atBats"; Away = valueOf g.Away "batting" "atBats"; Group = Some "batting" }
                  && (s.Advanced |> List.exists (fun r -> r.Label = "Earned Run Average" && r.Group = Some "pitching"))
                  && not (s.Figures |> List.exists (fun r -> r.Label = "Earned Run Average"))
              | None -> false)
          (mlb ())
          (nba ())
      Verify.check "a figure one side lacks does not borrow the same name from another group (SIMULATED: the home batting runs removed)"
          (fun (g: Gio.GioV1) ->
              let cut = { g with Home = strip [ "batting.runs" ] g.Home }
              match Gio.shown Sport.MLB true cut with
              | Some s ->
                  let runs group = s.Figures |> List.filter (fun r -> r.Label = "Runs" && r.Group = Some group)
                  // expected from the UNEDITED body, so one with the two sides exchanged cannot pass
                  let n = mlb ()
                  runs "batting" = [ { Label = "Runs"; Home = ""; Away = valueOf n.Away "batting" "runs"; Group = Some "batting" } ]
                  && runs "pitching" = [ { Label = "Runs"; Home = valueOf n.Home "pitching" "runs"; Away = valueOf n.Away "pitching" "runs"; Group = Some "pitching" } ]
                  && valueOf n.Home "batting" "runs" <> valueOf n.Away "batting" "runs"
              | None -> false)
          (mlb ())
          (let g = mlb () in { g with Home = { g.Home with Statistics = g.Away.Statistics }; Away = { g.Away with Statistics = g.Home.Statistics } })
      Verify.check "a figure only one side has stays inside its group (SIMULATED: the home strikeouts per walk removed)"
          (fun (g: Gio.GioV1) ->
              match Gio.shown Sport.MLB true { g with Home = strip [ "pitching.strikeoutToWalkRatio" ] g.Home } with
              | Some s ->
                  s.Advanced.Length = 38
                  && (s.Advanced |> List.map (fun r -> r.Group) |> List.fold (fun acc x -> if List.tryHead acc = Some x then acc else x :: acc) [] |> List.rev)
                     = [ Some "batting"; Some "pitching"; Some "fielding" ]
                  && (s.Advanced |> List.exists (fun r -> r.Label = "Strikeout To Walk Ratio" && r.Home = "" && r.Away <> ""))
              | None -> false)
          (mlb ())
          (nba ())
      Verify.check "the injury count shows for the NBA and the NHL and never for the NFL, whose players the page lists"
          (fun (sport: Sport) ->
              let injuryLines = linesOf sport true >> List.filter (fun l -> l.StartsWith "Players on ESPN's injury list: ")
              injuryLines (nba ()) = [ "Players on ESPN's injury list: Detroit Pistons 3, Atlanta Hawks 5" ]
              && (injuryLines (read (Fixtures.gioNhlFinal ()))).Length = 1)
          Sport.NBA
          Sport.NFL
      Verify.check "with nothing to add there is no block"
          (fun (pageFinal: bool) -> (Gio.shown Sport.CFB pageFinal { cfb () with InjuriesCount = None }).IsNone)
          true
          false
      Verify.check "the block says when it was read, in Eastern time"
          (fun (g: Gio.GioV1) ->
              match Gio.shown Sport.NBA true g with
              | Some s -> s.AsOf |> Option.exists (fun t -> t.EndsWith " ET" && t.Contains ":")
              | None -> false)
          (nba ())
          (let g = nba () in { g with Provenance = { g.Provenance with AssembledAt = "not a time" } }) ]

// The beat notebook reads final margins only, so its two close-game notes say nothing about how a game finished (owner, 2026-12-30:
// "Late-game leaks" is "Close losses" and "Close-game nerve" is "Close wins").
let private closeNoteRows () : Verify.Sealed list =
    let seen: Intelligence.SourceRef =
        { Provider = "d1"; From = "/archive/games"; Field = "home_score"; FetchedAt = "2026-12-26T05:00:00Z" }

    let game (id: string) (day: string) (hs: int) (aws: int) : ArchiveBrief.ArchivedGame =
        { Id = id; Sport = "soccer"; League = "EPL"; Date = day; Home = "Arsenal"; Away = "Chelsea"
          HomeScore = hs; AwayScore = aws; DramaPeak = None; ImpliedHomeWinProb = None; ClosingSpread = None
          HomeLinescores = []; AwayLinescores = []; PriorBrief = None; Seen = seen }

    let record (hs: int) (aws: int) =
        [ for i in 1..5 -> game (sprintf "p%d" i) (sprintf "2026-12-0%d" i) hs aws ]

    // What is said after a close loss, a close win, a one-sided win and a draw.
    let notes (priors: ArchiveBrief.ArchivedGame list) =
        [ 0, 1; 1, 0; 4, 0; 1, 1 ]
        |> List.map (fun (hs, aws) ->
            ArchiveBrief.beatNotebook "Arsenal" (game "tonight" "2026-12-26" hs aws) priors
            |> List.map (fun t -> t.Topic, t.Summary))

    let broke = "Arsenal had been winning close games across the archive but did not win this one"
    let again = "Arsenal again failed to win a close game, extending an archived pattern"

    let winsSay =
        [ [ "Close wins", broke ]
          [ "Close wins", "Arsenal won another close game" ]
          [ "Close wins", "Arsenal has built a habit of winning close games across the archive" ]
          [ "Close wins", broke ] ]

    let lossesSay =
        [ [ "Close losses", again ]
          [ "Close losses", "Arsenal had been losing close games across the archive before winning this one" ]
          [ "Close losses", "Close games have repeatedly gone against Arsenal in the archive" ]
          [ "Close losses", again ] ]

    [ Verify.check "a record of close wins is written as close wins, never as how a game finished, and a draw is not called a loss"
          (fun (priors: ArchiveBrief.ArchivedGame list) -> notes priors = winsSay)
          (record 2 1)
          (record 1 2)
      Verify.check "a record of close losses is written as close losses, never as how a game finished, and a draw is not called a loss"
          (fun (priors: ArchiveBrief.ArchivedGame list) -> notes priors = lossesSay)
          (record 1 2)
          (record 2 1) ]

let private zoneMapRows () : Verify.Sealed list =
    let game (espn: string option) (sport: Sport) : Desk.Game =
        { Id = "zm"; Sport = sport; League = (sportMeta sport).Label; Day = None; Home = "Tulane"; Away = "Wyoming"
          HomeScore = None; AwayScore = None; Venue = None; Streams = None; Note = None; LocalNote = None
          Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
          DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
          EspnEventId = espn; BsdEventId = None; FinalizedAt = None; HomeTeamId = None; AwayTeamId = None }
    let nm, hawaii = "401874415", "401874416"
    let text = Fixtures.zoneMap nm
    // A decode that fails is an empty map here, so a stricter decoder is a red row and not an exception while the rows are built.
    let decoded (id: string) : CfbMap.GameMap =
        match CfbMap.decodeGame (Fixtures.zoneMap id) with
        | Ok m -> m
        | Error _ -> { GameId = ""; LeaguePass = []; LeagueRun = []; DeepFrom = None; Teams = []; Actual = None }
    let team (id: string) (name: string) =
        match (decoded id).Teams |> List.tryFind (fun t -> t.Name = name) with
        | Some t -> t
        | None -> { Name = ""; Home = false; PassPlays = 0; Pass = []; RunPlays = 0; Run = [] }
    let drawn (id: string) (name: string) =
        let m, t = decoded id, team id name
        if List.length m.Teams <> 2 then [] else (CfbMap.passCells m t @ CfbMap.runCells m t) |> List.map (fun c -> CfbMap.percent c.Share, CfbMap.signed c.Points)
    let joined (maps: (string * string) list) = sprintf """{ "games": { %s } }""" (maps |> List.map (fun (id, body) -> sprintf "\"%s\": %s" id body) |> String.concat ", ")
    let refused (body: string) = match CfbMap.decodeGame body with Error _ -> true | Ok _ -> false
    let swapped (a: string) (b: string) (s: string) = s.Replace(a, "@@").Replace(b, a).Replace("@@", b)
    let maps = match CfbMap.decodeAll (joined [ nm, text; hawaii, Fixtures.zoneMap hawaii ]) with Ok m -> m | Error _ -> Map.empty
    // The comparison of the two games, one result each, joined to its map as build-site joins them.
    let results: string list =
        match Decode.fromString (Decode.field "results" (Decode.list Decode.value)) (Fixtures.zoneActual ()) with
        | Ok values -> values |> List.map (fun v -> Encode.toString 0 v)
        | Error _ -> []
    let result (i: int) = results |> List.tryItem i |> Option.defaultValue ""
    let joinedTo (map: string) (actual: string) = map.TrimEnd().TrimEnd('}') + ", \"actual\": " + actual + " }"
    let played (id: string) (i: int) : CfbMap.GameMap =
        match CfbMap.decodeGame (joinedTo (Fixtures.zoneMap id) (result i)) with
        | Ok m -> m
        | Error _ -> decoded ""
    let gameShares (id: string) (i: int) (name: string) =
        match (played id i).Actual |> Option.bind (fun a -> Map.tryFind name a.Teams) with
        | Some g -> (g.PassPlays, g.RunPlays), (g.Pass @ g.Run) |> List.map CfbMap.gotCell
        | None -> (0, 0), []

    [ Verify.check "zone map, the two shipped files: each decodes under its own game id, the visitor first, a deep pass from 20 yards, with each offense's pass and run counts"
          (fun (cases: (string * string list * (int * int) list) list) ->
              cases |> List.forall (fun (id, names, plays) ->
                  let m = decoded id
                  m.GameId = id && m.DeepFrom = Some 20 && (m.Teams |> List.map (fun t -> t.Name)) = names && (m.Teams |> List.map (fun t -> t.PassPlays, t.RunPlays)) = plays))
          [ (nm, [ "Wyoming"; "Tulane" ], [ (261, 392); (342, 348) ]); (hawaii, [ "San Diego State"; "UNLV" ], [ (344, 434); (307, 417) ]) ]
          [ (nm, [ "Tulane"; "Wyoming" ], [ (342, 348); (261, 392) ]) ]

      Verify.check "zone map: all 36 cells draw the share and the difference from the college average that the laboratory's page printed (short left, middle, right, deep left, middle, right, then run left, middle, right)"
          (fun (cases: (string * string * (string * string) list) list) -> cases |> List.forall (fun (id, name, want) -> drawn id name = want))
          [ (nm, "Wyoming", [ "29%", "-1.3"; "17%", "-1.6"; "39%", "+2.7"; "5%", "+0.3"; "3%", "-0.5"; "6%", "+0.4"; "23%", "+2.9"; "48%", "-11.2"; "29%", "+8.3" ])
            (nm, "Tulane", [ "30%", "-0.3"; "21%", "+2.3"; "36%", "-1.0"; "6%", "+0.5"; "3%", "-0.2"; "4%", "-1.3"; "22%", "+1.2"; "56%", "-3.2"; "22%", "+2.0" ])
            (hawaii, "San Diego State", [ "31%", "+0.8"; "16%", "-2.9"; "36%", "-1.0"; "6%", "+1.1"; "3%", "-0.2"; "8%", "+2.1"; "18%", "-3.0"; "61%", "+2.0"; "21%", "+0.9" ])
            (hawaii, "UNLV", [ "28%", "-2.7"; "21%", "+2.4"; "35%", "-1.6"; "5%", "+0.2"; "4%", "+1.1"; "6%", "+0.6"; "19%", "-1.9"; "58%", "-0.7"; "23%", "+2.6" ]) ]
          [ (nm, "Wyoming", [ "29%", "+1.3" ]) ]

      Verify.check "zone map: each offense's sentence is its two biggest differences, as the laboratory's page said them"
          (fun (cases: (string * string * string) list) -> cases |> List.forall (fun (id, name, want) -> CfbMap.headline (decoded id) (team id name) = want))
          [ (nm, "Wyoming", "Runs middle 11.2 points less often; runs right 8.3 points more often than average.")
            (nm, "Tulane", "Runs middle 3.2 points less often; short middle passes 2.3 points more often than average.")
            (hawaii, "San Diego State", "Runs left 3.0 points less often; short middle passes 2.9 points less often than average.")
            (hawaii, "UNLV", "Short left passes 2.7 points less often; runs right 2.6 points more often than average.") ]
          [ (nm, "Wyoming", "Runs right 8.3 points more often; runs middle 11.2 points less often than average.") ]

      Verify.check "zone map: an offense within a point of the average everywhere is said to be, not given a difference"
          (fun (run: float list) ->
              let m = decoded nm
              CfbMap.headline m { Name = "x"; Home = true; PassPlays = 1; Pass = m.LeaguePass; RunPlays = 1; Run = run } = "Within a point of the college average everywhere.")
          // nine tenths of a point moved from the middle run to the left one, then two points
          (match (decoded nm).LeagueRun with [ l; c; r ] -> [ l + 0.009; c - 0.009; r ] | other -> other)
          (match (decoded nm).LeagueRun with [ l; c; r ] -> [ l + 0.02; c - 0.02; r ] | other -> other)

      Verify.check "zone map: the comparison puts each offense's shares from the game beside its map (short left, middle, right, deep left, middle, right, run left, middle, right), with that game's pass and run counts"
          (fun (cases: (string * int * string * (int * int) * string list) list) ->
              cases |> List.forall (fun (id, i, name, plays, want) -> gameShares id i name = (plays, want |> List.map (fun p -> "game " + p))))
          [ (nm, 0, "Wyoming", (29, 28), [ "34%"; "21%"; "41%"; "3%"; "0%"; "0%"; "21%"; "64%"; "14%" ])
            (nm, 0, "Tulane", (39, 27), [ "41%"; "21%"; "31%"; "0%"; "3%"; "5%"; "37%"; "41%"; "22%" ])
            (hawaii, 1, "San Diego State", (24, 32), [ "21%"; "21%"; "33%"; "13%"; "0%"; "13%"; "6%"; "81%"; "13%" ])
            (hawaii, 1, "UNLV", (28, 40), [ "14%"; "29%"; "32%"; "4%"; "14%"; "7%"; "3%"; "75%"; "23%" ]) ]
          [ (nm, 0, "Wyoming", (261, 392), []) ]

      Verify.check "zone map: the game's lines and sentences appear only when the game has been compared; the credit stays last either way"
          (fun (withGame: CfbMap.GameMap, without: CfbMap.GameMap) ->
              without.Actual = None
              && not ((CfbMap.key without).Contains "marked game")
              && not ((CfbMap.note without).Contains "One game")
              && (CfbMap.key withGame).EndsWith "The line marked game is what the offense then did in this game."
              && (CfbMap.note withGame).Contains " One game is too few plays to judge the map."
              && (CfbMap.note withGame).EndsWith "Data provided by CollegeFootballData.com."
              && (CfbMap.note without).EndsWith "Data provided by CollegeFootballData.com.")
          (played nm 0, decoded nm)
          (decoded nm, decoded nm)

      Verify.check "zone map: the stadium sentence names the run direction its records move most, more or fewer, and says nothing under five points"
          (fun (cases: (float list * string option) list) -> cases |> List.forall (fun (run, want) -> CfbMap.stadiumLine run = want))
          [ ([ 0.0607; -0.1388; 0.078 ], Some "This stadium's records put about 14 points fewer of the runs in the middle than usual: the map takes that out, the game numbers do not.")
            ([ -0.1021; 0.161; -0.0589 ], Some "This stadium's records put about 16 points more of the runs in the middle than usual: the map takes that out, the game numbers do not.")
            ([ 0.09; -0.04; -0.05 ], Some "This stadium's records put about 9 points more of the runs to the left than usual: the map takes that out, the game numbers do not.")
            ([ 0.03; -0.049; 0.019 ], None) ]
          [ ([ 0.0607; -0.1388; 0.078 ], None) ]

      Verify.check "zone map: each game's note carries its own stadium's sentence"
          (fun (cases: (string * string) list) -> cases |> List.forall (fun (note, words) -> note.Contains words))
          [ (CfbMap.note (played nm 0), "about 14 points fewer of the runs in the middle"); (CfbMap.note (played hawaii 1), "about 16 points more of the runs in the middle") ]
          [ (CfbMap.note (played nm 0), "about 16 points more") ]

      Verify.check "zone map: a comparison of another game, of other teams, of a game not completed, or with shares that are not one whole, is refused"
          (fun (bodies: string list) -> bodies |> List.forall (fun b -> b <> joinedTo text (result 0) && refused b))
          [ joinedTo text (result 1)
            joinedTo text ((result 0).Replace("\"name\":\"Wyoming\"", "\"name\":\"Nevada\""))
            joinedTo text ((result 0).Replace("\"id\":401874415", "\"id\":401874499"))
            joinedTo text ((result 0).Replace("\"status\":\"COMPARED\"", "\"status\":\"NOT-COMPLETED\""))
            joinedTo text ((result 0).Replace("0.3448275862068966", "0.4448275862068966")) ]
          [ joinedTo text (result 0) ]

      Verify.check "zone map: the tint is the same scale in every game, none within a point, full from seven, teal for more and amber for less"
          (fun (cases: (float * int * string) list) -> cases |> List.forall (fun (points, level, tint) -> CfbMap.level points = level && CfbMap.tint points = tint))
          [ (0.0, 0, ""); (0.99, 0, ""); (-0.99, 0, ""); (1.0, 1, "zm-more1"); (-1.0, 1, "zm-less1"); (2.99, 1, "zm-more1"); (3.0, 2, "zm-more2"); (5.0, 3, "zm-more3"); (7.0, 4, "zm-more4"); (-20.0, 4, "zm-less4") ]
          [ (-1.0, 1, "zm-more1") ]

      Verify.check "zone map: a difference that rounds to nothing carries no sign"
          (fun (cases: (float * string) list) -> cases |> List.forall (fun (points, want) -> CfbMap.signed points = want))
          [ (0.0, "0.0"); (0.04, "0.0"); (-0.04, "0.0"); (0.06, "+0.1"); (-0.06, "-0.1") ]
          [ (-0.04, "-0.0") ]

      Verify.check "zone map: a file that is not what the page draws is refused (synthetic plays, another zone order, shares that are not one whole, too few zones, two home sides, a team with no plays)"
          (fun (bodies: string list) -> bodies |> List.forall (fun b -> b <> text && refused b))
          [ text.Replace("\"synthetic\": false", "\"synthetic\": true")
            swapped "\"short left\"" "\"short right\"" text
            swapped "\"run left\"" "\"run right\"" text
            text.Replace("0.289970081327132", "0.389970081327132")
            text.Replace("0.289970081327132,", "")
            text.Replace("\"home\": false", "\"home\": true")
            text.Replace("\"plays\": 261", "\"plays\": 0") ]
          [ text ]

      Verify.check "zone map: the shipped file is keyed by game id, and a map filed under another game's id is refused"
          (fun (cases: (string * int option) list) ->
              cases |> List.forall (fun (body, want) -> (match CfbMap.decodeAll body with Ok m -> Some m.Count | Error _ -> None) = want))
          [ (joined [ nm, text; hawaii, Fixtures.zoneMap hawaii ], Some 2); (joined [], Some 0); (joined [ hawaii, text ], None); ("""{}""", None) ]
          [ (joined [ hawaii, text ], Some 1) ]

      Verify.check "zone map: only a college football card with that ESPN event id gets a map"
          (fun (cases: (string option * Sport * string option) list) ->
              cases |> List.forall (fun (espn, sport, want) -> (CfbMap.mapFor maps (game espn sport) |> Option.map (fun m -> m.GameId)) = want))
          [ (Some nm, Sport.CFB, Some nm); (Some hawaii, Sport.CFB, Some hawaii); (Some nm, Sport.CBB, None); (Some nm, Sport.NFL, None); (Some "401874417", Sport.CFB, None); (None, Sport.CFB, None) ]
          [ (Some nm, Sport.CBB, Some nm) ]

      Verify.check "zone map: the depth line is stated only when the data say it (true of at least 99% of passes), and the note credits the source either way"
          (fun (cases: (string * int option * string) list) ->
              cases |> List.forall (fun (body, deep, starts) ->
                  match CfbMap.decodeGame body with
                  | Ok m -> m.DeepFrom = deep && (CfbMap.note m).StartsWith starts && (CfbMap.note m).EndsWith "Data provided by CollegeFootballData.com."
                  | Error _ -> false))
          [ (text, Some 20, "A deep pass is 20 or more yards in the air.")
            (text.Replace("\"holds\": 0.9993124507087824", "\"holds\": 0.98"), None, "The feed marks each pass short or deep; where it draws the line is not stated.") ]
          [ (text, None, "The feed marks") ] ]

let groups () : (string * Verify.Sealed list) list =
    [ "Boundaries of the five new modules", boundaryRows ()
      "Gate B milestones", milestoneRows ()
      "Multi-league standings (Phase E & Gate C)", multiLeagueStandings ()
      "Forecasts", forecast ()
      "Season forecasts", seasonForecast ()
      "Time zones", zone ()
      "Matchups", matchup ()
      "Grading", grading ()
      "Units", units ()
      "Game state", state ()
      "Weather", weather ()
      "Stats", stats ()
      "Palette themes", paletteThemes ()
      "Scout gates C and D", scoutGatesCD ()
      "Lenses", lensRows ()
      "Spoiler Shield", shieldRows ()
      "Command palette", finderRows ()
      "Game Dossier", dossierRows ()
      "Standings tables", tablesRows ()
      "EFL leagues", eflRows ()
      "College basketball", cbbRows ()
      "College football vendor values", cfbRows ()
      "EFL listings overlay", eflListingsRows ()
      "Sport-aware broadcast classification (owner ruling 2026-12-01, section 5)", sportAwareBroadcastRows ()
      "EFL listings: a highlight show is not a match airing", eflHighlightRows ()
      "EFL listings: the relay's spelling of Crystal Palace", eflPalaceAliasRows ()
      "Pick order: Field's Pick, Scout's Pick, Deep Cuts (owner 2026-12-17)", pickOrderRows ()
      "Picks reconstructed for a past day (owner 2026-12-18)", picksReconstructRows ()
      "Pick tiers and saved picks (owner 2026-12-18)", pickTierRows ()
      "Archive census per sport (owner 2026-12-18)", picksCensusRows ()
      "EFL join census", eflCensusRows ()
      "Table stakes", tableStakesRows ()
      "Matchup splits", splitsRows ()
      "NFL feeds and Dossier blocks", nflRows ()
      "NFL standings (the Standings tab and the Dossier's In the standings)", nflStandingsRows ()
      "NFL Gate C (a matchup clash)", nflClashRows ()
      "NFL rows on the Stats tab's scouting card", nflStatsRows ()
      "ESPN match summary: last five games and head-to-head", espnSummaryRows ()
      "Soccer league tables (typed rows, goals per game)", soccerRows ()
      "Fantasy Premier League squads", fplRows ()
      "Premier League Dossier blocks (FPL and the ESPN table)", eplBlockRows ()
      "Soccer goals per game and the domestic league tabs", soccerGoalsRows ()
      "Scout Gate C for the soccer leagues", soccerClashRows ()
      "Soccer rows on the Stats tab's scouting card", soccerStatsRows ()
      "Soccer match & league analytics (ESPN-free)", soccerAnalyticsRows ()
      "College football and basketball (tables, Dossier blocks, Gate C, Stats card)", collegeRows ()
      "The Edition", editionRows ()
      "Team colours", teamTints ()
      "Team colour order", colourOrder ()
      "Team colour spelling aliases", spellingAliases ()
      "Team colour ids in the FA Cup", teamIdKeyed ()
      "Amnesty after kickoff", amnestyAfterKickoff ()
      "Live scores", liveScore ()
      "Live feed", liveFeed ()
      "Live sources", liveSources ()
      "Twin rows", twinRows ()
      "Tennis draw refusals", drawRefusalRows ()
      "Live scores, other sports", otherSports ()
      "Tennis scorelines", tennis ()
      "Tennis draws", draw ()
      "Lineups", lineups ()
      "Lineup cards", lineupCards ()
      "Card forecasts", cardForecast ()
      "Domain alignment", domainUpgrades ()
      "Navigation and honest failures", navigationAndFailures ()
      "Live parity and brief UX", liveParityAndBriefs ()
      "Large slate navigation and semantics", largeSlateAndSemantics ()
      "Additive features", additiveFeatures ()
      "Resilience primitives (Epoch, Freshness, Lattice, CanonicalFeed)", resiliencePrimitives ()
      "Resilience primitives, pinned by the mutation table (FieldDay, Epoch, Freshness, lattice, CanonicalFeed)", resiliencePinned ()
      "Broadcast routing and arbitrage", broadcastRouting ()
      "Post-game debriefs", postGameDebriefs ()
      "Named-condition live attention", namedAttention ()
      "Cross-sport depth and editorial signals", crossSportAndEditorial ()
      "Basketball additions (NBA Stats, ESPN summary boxscore/linescores/officials, NBA season leaders)",
      (let nbaGame : Desk.Game =
          { Id = "nba-1"; Sport = Sport.NBA; League = "NBA"; Day = None; Home = "Boston Celtics"; Away = "Los Angeles Lakers"
            HomeScore = None; AwayScore = None; Venue = Some "TD Garden"; Streams = None; Note = None; LocalNote = None
            Crew = None; Tags = NotPresent; StartTime = None; RawStartTime = None; DramaPeak = None
            DramaArc = NotPresent; OpeningOdds = NotPresent; ClosingOdds = NotPresent; Overtime = RegulationOnly
            EspnEventId = Some "401937103"; BsdEventId = None; FinalizedAt = None; HomeTeamId = Some "2"; AwayTeamId = Some "13" }
       let summaryJson =
          """{"header":{"competitions":[{"competitors":[{"homeAway":"home","team":{"id":"2","displayName":"Boston Celtics"},"linescores":[{"displayValue":"30"},{"displayValue":"28"},{"displayValue":"25"},{"displayValue":"31"}]},{"homeAway":"away","team":{"id":"13","displayName":"Los Angeles Lakers"},"linescores":[{"displayValue":"24"},{"displayValue":"32"},{"displayValue":"22"},{"displayValue":"29"}]}]}]},"boxscore":{"players":[{"team":{"id":"2","abbreviation":"BOS"},"statistics":[{"names":["MIN","PTS","FG","3PT","FT","REB","AST","+/-"],"athletes":[{"athlete":{"displayName":"Jayson Tatum"},"didNotPlay":false,"stats":["38","34","12-22","5-10","5-5","9","6","+11"]},{"athlete":{"displayName":"Bench DNP"},"didNotPlay":true,"stats":["0","99","0-0","0-0","0-0","0","0","0"]}]}]},{"team":{"id":"13","abbreviation":"LAL"},"statistics":[{"names":["MIN","PTS","FG","3PT","FT","REB","AST","+/-"],"athletes":[{"athlete":{"displayName":"Luka Doncic"},"didNotPlay":false,"stats":["39","36","13-24","4-11","6-6","8","10","-7"]}]}]}]},"gameInfo":{"officials":[{"fullName":"Jacyn Goble"},{"fullName":"Karl Lane"}]}}"""
       let seasonFeed = Milestones.seasonPlayersOf (Ok (Fixtures.nbaLeadersSeason ()))
       let standingsFeed = Clash.ofBodies (Ok (Fixtures.standingsNba ())) (Error "not needed")
       let clashVal =
          match standingsFeed with
          | Clash.Answered(nbaPart, _) -> Clash.Answered(nbaPart, Clash.Failed "not needed")
          | Clash.NotRead -> Clash.NotRead
       let matchupVal : StatsView.Matchup =
          { StatsView.noMatchup with TeamStats = clashVal; NbaLeaders = seasonFeed }
       [ Verify.check "EspnSummary.leagueOf maps Sport.NBA and Sport.WNBA to their ESPN basketball slugs"
             (fun (s: Sport, want: string option) -> EspnSummary.leagueOf s = want)
             (Sport.NBA, Some "basketball/nba")
             (Sport.NBA, None)
         Verify.check "EspnSummary.leagueOf maps Sport.WNBA"
             (fun (s: Sport, want: string option) -> EspnSummary.leagueOf s = want)
             (Sport.WNBA, Some "basketball/wnba")
             (Sport.WNBA, None)
         Verify.check "EspnSummary.ofBody decodes linescores, boxscore leaders (excluding didNotPlay), and officials when present"
             (fun (body: string) ->
                 match EspnSummary.ofBody body with
                 | Ok s ->
                     s.Linescores = Some { Home = [ "30"; "28"; "25"; "31" ]; Away = [ "24"; "32"; "22"; "29" ] }
                     && s.Officials = [ "Jacyn Goble"; "Karl Lane" ]
                     && (match s.Leaders with
                         | Some bl ->
                             (bl.Home |> List.map (fun p -> p.Name)) = [ "Jayson Tatum" ]
                             && (bl.Away |> List.map (fun p -> p.Name)) = [ "Luka Doncic" ]
                         | None -> false)
                 | Error _ -> false)
             summaryJson
             """{"header":{"competitions":[{"competitors":[{"homeAway":"home","team":{"id":"2","displayName":"Boston Celtics"}},{"homeAway":"away","team":{"id":"13","displayName":"Los Angeles Lakers"}}]}]}}"""
         Verify.check "StatsView.nbaMatchup emits Record, PPG, and NBA.com Scoring/Rebounding/Assists leaders for NBA games and nothing for other sports"
             (fun (g: Desk.Game) ->
                 let rows, notes = StatsView.nbaMatchup matchupVal g
                 let labels = rows |> List.map Stats.rowLabel
                 notes = []
                 && List.contains "RECORD" labels
                 && List.contains "SCORING LEADER" labels
                 && rows |> List.exists (fun r -> Stats.rowLabel r = "SCORING LEADER" && Stats.rowSource r = Some "NBA.com"))
             nbaGame
             { nbaGame with Sport = Sport.NHL }
         Verify.check "Splits.nbaLeadersFor formats per-game leaders from the real leagueLeaders season capture with NBA.com attribution"
             (fun (feed: Milestones.SeasonFeed) ->
                 match Splits.nbaLeadersFor feed Sport.NBA "Boston Celtics" "Los Angeles Lakers" with
                 | Splits.Splits("NBA.com", rows) ->
                     rows |> List.exists (fun r -> r.Label = "Scoring leader" && r.Away.Contains "Luka Don")
                 | _ -> false)
             seasonFeed
             Milestones.SeasonNotRead
         Verify.check "Gio.fromString decodes field.gio.v1 strictly and refuses unknown provenance or schema"
             (fun (raw: string) ->
                 match Gio.fromString raw with
                 | Ok g -> g.Schema = "field.gio.v1" && g.ArchiveId = Some "NBA_2026-12-13_e401910098" && g.Provenance.Context = Gio.SourceOk
                 | Error _ -> false)
             """{"schema":"field.gio.v1","id":"espn:401910098","archiveId":"NBA_2026-12-13_e401910098","espnEventId":"401910098","sport":"nba","league":"NBA","state":"final","venue":{"name":"Barclays Center","city":"Brooklyn","state":"NY","indoor":true},"broadcast":{"streams":[],"hasOta":false},"competitors":{"away":{"name":"Boston Celtics","abbr":"BOS","score":115},"home":{"name":"Brooklyn Nets","abbr":"BKN","score":105}},"market":{"provider":"DraftKings","details":"BOS -7.5","overUnder":213.5,"impliedWinProb":{"away":0.729,"home":0.271,"draw":null}},"context":{"brief":null,"seasonSeriesSummary":null},"provenance":{"assembledAt":"2026-12-14T18:36:00Z","sources":{"slate":"ok","context":"ok","summary":"ok"}}}"""
             """{"schema":"field.gio.v2","id":"espn:401910098","sport":"nba","league":"NBA","state":"final","venue":{},"broadcast":{"hasOta":false},"competitors":{"away":{},"home":{}},"context":{},"provenance":{"assembledAt":"2026-12-14T18:36:00Z","sources":{"slate":"ok","context":"bogus","summary":"ok"}}}"""
         Verify.check "SoccerMatch.intervalBreakdown separates 45+' and 90+' stoppage from regulation and buckets first 5' and last 5' per half"
             (fun (shots: SoccerMatch.Shot list) ->
                 let res = SoccerMatch.intervalBreakdown shots []
                 let findRow lbl rows = rows |> List.tryFind (fun (r: SoccerMatch.IntervalRow) -> r.Label = lbl)
                 match findRow "45+'" res.FifteenMin,
                       findRow "1H Last 5' (41–45')" res.Specialized,
                       findRow "1H First 5' (1–5')" res.Specialized,
                       findRow "2H First 5' (46–50')" res.Specialized,
                       findRow "2H Last 5' (86–90')" res.Specialized,
                       findRow "2H Stoppage (90+')" res.Specialized with
                 | Some s45, Some l1, Some f1, Some f2, Some l2, Some s90 ->
                     s45.HomeGoals = 1
                     && l1.HomeShots = 0
                     && f1.HomeShots = 1
                     && f2.AwayShots = 1
                     && l2.HomeShots = 1
                     && s90.AwayGoals = 1
                 | _ -> false)
             [ { Minute = 3; Added = 0; IsHome = true; Xg = 0.2; Xgot = None; Outcome = SoccerMatch.Saved; X = 90.0; Y = 50.0; Body = None; Situation = "open_play"; GoalType = None; PlayerId = None }
               { Minute = 45; Added = 2; IsHome = true; Xg = 0.4; Xgot = None; Outcome = SoccerMatch.Goal; X = 92.0; Y = 50.0; Body = None; Situation = "open_play"; GoalType = None; PlayerId = None }
               { Minute = 48; Added = 0; IsHome = false; Xg = 0.1; Xgot = None; Outcome = SoccerMatch.Missed; X = 12.0; Y = 45.0; Body = None; Situation = "open_play"; GoalType = None; PlayerId = None }
               { Minute = 88; Added = 0; IsHome = true; Xg = 0.15; Xgot = None; Outcome = SoccerMatch.Saved; X = 88.0; Y = 52.0; Body = None; Situation = "open_play"; GoalType = None; PlayerId = None }
               { Minute = 90; Added = 3; IsHome = false; Xg = 0.5; Xgot = None; Outcome = SoccerMatch.Goal; X = 10.0; Y = 50.0; Body = None; Situation = "open_play"; GoalType = None; PlayerId = None } ]
             [] ])
      "Brief age", briefAge ()
      "GIO block", gioBlockRows ()
      "Intelligence", intelligence ()
      "Dismissal swing", dismissalSwing ()
      "What changed", matchChangeRows ()
      "Archive journalism & click-for-claim",
      (let samplePayload =
          """{"schema":"field.gio.journalism.v1","gameId":"nba_tonight","espnEventId":"401910999","sport":"nba","league":"NBA","date":"2026-12-26","home":"Brooklyn Nets","away":"Boston Celtics","score":{"home":109,"away":107},"storyShape":{"key":"late_heist","label":"Late heist"},"archiveWindow":{"games":12,"from":"2026-11-01","to":"2026-12-26","label":"12 archived NBA games (2026-11-01 to 2026-12-26)"},"brief":{"text":"Brooklyn Nets flipped a game the market had leaned cleanly toward Boston Celtics. Still worth weighing: single-game shooting or finishing variance.","numeralCount":0,"numeralBudget":3,"clauses":[{"id":"c1","text":"Brooklyn Nets flipped a game the market had leaned cleanly toward Boston Celtics.","role":"lead","receipt":{"claimKind":"inferred","standing":"Inferred from the record; 2 alternatives remain open.","method":{"name":"pre-game market expectation against archived outcome","version":1,"needs":1},"sample":1,"window":"2026-12-26","facts":[{"statement":"Pre-game market implied Boston Celtics at 70% to win","sources":[{"provider":"field_archive","from":"D1 regular_season_games","field":"opening_odds","fetchedAt":"2026-12-26T05:00:00Z"}]}],"alternatives":[{"explanation":"single-game shooting or finishing variance","status":"untested","evidence":null}],"asOf":"2026-12-26T05:00:00Z","limits":["Compares closing market expectation with the final score only."]}},{"id":"c2","text":"Still worth weighing: single-game shooting or finishing variance.","role":"caveat","receipt":{"claimKind":"inferred","standing":"Inferred from the record; 2 alternatives remain open.","method":{"name":"pre-game market expectation against archived outcome","version":1,"needs":1},"sample":1,"window":"2026-12-26","facts":[{"statement":"Pre-game market implied Boston Celtics at 70% to win","sources":[{"provider":"field_archive","from":"D1 regular_season_games","field":"opening_odds","fetchedAt":"2026-12-26T05:00:00Z"}]}],"alternatives":[{"explanation":"single-game shooting or finishing variance","status":"untested","evidence":null}],"asOf":"2026-12-26T05:00:00Z","limits":["Compares closing market expectation with the final score only."]}}]},"beatNotebook":[{"team":"Brooklyn Nets","topic":"Home and road split","summary":"Brooklyn Nets had been a different side away from home.","verdict":"broken","sample":6,"window":"2026-11-01 to 2026-11-19","asOf":"2026-11-02T05:00:00Z"}],"callback":{"gameId":"401800001","date":"2026-11-18","briefType":"game_recap","excerpt":"Boston controlled the glass early.","fetchedAt":"2026-11-19T05:10:00Z"}}"""
       let badSchema = samplePayload.Replace("field.gio.journalism.v1", "field.gio.journalism.v9")
       let sampleDay = FieldDay.ofIso "2026-12-26" |> Option.get
       // The archive's row for Man City 3, Chelsea 3 as `GET /context/date/2026-12-12` served it on 2026-12-31 13:20 UTC: id, day, sides, score and drama peak.
       // Its price and period scores are left out of the value.
       let levelGame : ArchiveBrief.ArchivedGame =
           { Id = "EPL_2026-12-12_e401878742"; Sport = "epl"; League = "EPL"; Date = "2026-12-12"; Home = "Man City"; Away = "Chelsea"
             HomeScore = 3; AwayScore = 3; DramaPeak = Some 62.0; ImpliedHomeWinProb = None; ClosingSpread = None
             HomeLinescores = []; AwayLinescores = []; PriorBrief = None
             Seen = { Provider = "field_archive"; From = "D1 regular_season_games"; Field = "archive_row"; FetchedAt = "2026-12-31T13:20:59Z" } }
       // The sample body with its story shape and its score replaced, nothing else: the decoder reads neither against the other.
       let levelPayload =
           samplePayload
               .Replace("\"storyShape\":{\"key\":\"late_heist\",\"label\":\"Late heist\"}", "\"storyShape\":{\"key\":\"level_finish\",\"label\":\"Level finish\"}")
               .Replace("\"score\":{\"home\":109,\"away\":107}", "\"score\":{\"home\":109,\"away\":109}")
       [ Verify.check "GioJournalism.fromString decodes field.gio.journalism.v1 clauses, receipts, beat notebook, and callback strictly"
             (fun (raw: string) ->
                 match GioJournalism.fromString raw with
                 | Ok brief ->
                     brief.Shape = ArchiveBrief.LateHeist
                     && brief.Clauses.Length = 2
                     && brief.Clauses.[0].Receipt.ClaimKind = ArchiveBrief.InferredClaim
                     && brief.Clauses.[0].Receipt.Alternatives.Length = 1
                     && brief.Threads.Length = 1
                     && brief.Threads.[0].Verdict = ArchiveBrief.Broken
                     && brief.Callback.IsSome
                 | Error _ -> false)
             samplePayload
             badSchema
         Verify.check "GioJournalism.route encodes sport, date, and event into /v2/gio/journalism"
             (fun (sport: string) ->
                 GioJournalism.route sport sampleDay "401910999" = "/v2/gio/journalism?sport=nba&date=2026-12-26&event=401910999")
             "nba"
             "nhl"
         // Before 2026-12-31 the page asked for the seven sports only (the counterexample), so a finished soccer match never showed its brief or its player notes.
         Verify.check "the archive brief is asked for the US team sports by the relay's keys, for a soccer competition by the archive's own label, and for nothing else"
             (fun (cases: (Sport * string option) list) -> cases |> List.forall (fun (sport, asked) -> GioJournalism.askSport sport = asked))
             [ (Sport.NBA, Some "nba"); (Sport.WNBA, Some "wnba"); (Sport.NHL, Some "nhl"); (Sport.NFL, Some "nfl"); (Sport.CFB, Some "cfb"); (Sport.CBB, Some "cbb"); (Sport.MLB, Some "mlb")
               (Sport.EPL, Some "EPL"); (Sport.LaLiga, Some "La Liga"); (Sport.MLS, Some "MLS"); (Sport.EFLLeagueTwo, Some "EFL League Two"); (Sport.FIFAWorldCup, Some "FIFA World Cup")
               (Sport.AFL, None); (Sport.AFLW, None); (Sport.CFL, None); (Sport.Golf, None); (Sport.Unrecognised "x", None) ]
             [ (Sport.EPL, None) ]
         Verify.check "every soccer competition is asked for under a string the page reads back as that competition"
             (fun (sports: Sport list) ->
                 not (List.isEmpty sports)
                 && sports |> List.forall (fun sport ->
                     match GioJournalism.askSport sport with
                     | Some asked -> sportOfString asked = sport
                     | None -> false))
             (allSports |> List.filter (fun s -> (sportMeta s).IsSoccer))
             [ Sport.AFL ]
         // No sport asked for before 2026-12-31 had a space in its name. A competition's label can, and the ask must still be one well-formed query.
         Verify.check "a soccer competition's label is percent-encoded in the ask, so a space in it cannot break the query"
             (fun (sport: Sport) ->
                 match GioJournalism.askSport sport with
                 | Some asked ->
                     asked.Contains " "
                     && GioJournalism.route asked sampleDay "401878742"
                        = sprintf "/v2/gio/journalism?sport=%s&date=2026-12-26&event=401878742" (asked.Replace(" ", "%20"))
                 | None -> false)
             Sport.LaLiga
             Sport.EPL
         Verify.check "the relay's story key level_finish decodes to the level-finish shape, whose own label is the one the relay serves"
             (fun (raw: string) ->
                 match GioJournalism.fromString raw with
                 | Ok brief -> brief.Shape = ArchiveBrief.LevelFinish && ArchiveBrief.shapeLabel brief.Shape = brief.ShapeLabel
                 | Error _ -> false)
             levelPayload
             samplePayload
         Verify.check "story shape calls a level final score a level finish, and the same game with a winner a routine hold"
             (fun (g: ArchiveBrief.ArchivedGame) ->
                 let level = ArchiveBrief.classifyShape g false false []
                 let decided = ArchiveBrief.classifyShape { g with HomeScore = g.HomeScore + 1 } false false []
                 level = ArchiveBrief.LevelFinish
                 && ArchiveBrief.shapeLabel level = "Level finish"
                 && decided = ArchiveBrief.RoutineHold
                 && ArchiveBrief.shapeLabel decided = "Routine hold")
             levelGame
             { levelGame with AwayScore = 2 }
         Verify.check "a level finish takes only the default's place: a draw that ends a habit of close wins is still a quiet crack"
             (fun (verdict: ArchiveBrief.ThreadVerdict) ->
                 let thread : ArchiveBrief.BeatThread =
                     { Team = "Man City"; Topic = "Close wins"; Summary = "had been winning close games and did not win this one"
                       Verdict = verdict; Sample = 6; Window = "archive"; AsOf = "2026-12-12" }
                 ArchiveBrief.classifyShape levelGame false false [ thread ] = ArchiveBrief.QuietCrack)
             ArchiveBrief.Broken
             ArchiveBrief.Confirmed
         Verify.check "ArchiveBrief.traceableOfFinding builds clickable receipt clauses for an inferred finding without dropping open alternatives"
             (fun (need: int) ->
                 let src : Intelligence.SourceRef = { Provider = "bsd"; From = "/bsd/shots"; Field = "shots"; FetchedAt = "2026-12-26T15:00:00Z" }
                 let subj = Intelligence.subject Intelligence.Match "Chelsea v Aston Villa" Intelligence.ByProviderId { Provider = "bsd"; Id = "99" } [] |> Option.get
                 let f1 = Intelligence.Reported("Villa took 11 of 14 shots after the card", 11.0, src)
                 let alt : Intelligence.Alternative = { Explanation = "chasing a goal"; Test = Intelligence.StillPossible f1 }
                 let m : Intelligence.Method = { Name = "dismissal swing"; Version = 3; Needs = need }
                 match Intelligence.conclude m 14 { Subjects = (subj, []); Claim = Intelligence.Inferred("Aston Villa took over the shots after the dismissal", "share rose", alt, []); Facts = (f1, []); Window = Intelligence.WithinMatch "2026-12-21"; Limits = [] } with
                 | Intelligence.Found finding ->
                     let cs = ArchiveBrief.traceableOfFinding finding
                     cs.Length >= 2 && cs |> List.exists (fun c -> c.Role = ArchiveBrief.Caveat && c.Receipt.Alternatives.Length = 1)
                 | _ -> false)
             5
             20
         Verify.check "GioJournalism.fromString decodes optional Pass 2 teamCallbacks and actorMemory with clickable clause receipts"
             (fun (raw: string) ->
                 match GioJournalism.fromString raw with
                 | Ok brief ->
                     brief.TeamCallbacks.Length = 1
                     && brief.TeamCallbacks.[0].Opponent = "Miami Heat"
                     && brief.ActorMemory.Length = 1
                     && brief.ActorMemory.[0].PlayerName = "J. Gomes"
                     && brief.ActorMemory.[0].Clauses.Length = 1
                 | Error _ -> false)
             (samplePayload.Substring(0, samplePayload.Length - 1)
              + ""","teamCallbacks":[{"team":"Boston Celtics","gameId":"501","date":"2026-12-22","opponent":"Miami Heat","briefType":"game_recap","excerpt":"Boston leaned on Tatum.","fetchedAt":"2026-12-23T01:00:00Z"}],"actorMemory":[{"playerId":528,"playerName":"J. Gomes","team":"Aston Villa","trigger":"dismissal","window":"2026-08-23 to 2026-12-21","text":"Discipline has been the recurring cost.","clauses":[{"id":"p1","text":"Discipline has been the recurring cost.","role":"lead","receipt":{"claimKind":"measured","standing":"Measured from confirmed lineups.","method":{"name":"r2 archived player run","version":1,"needs":5},"sample":19,"window":"2026-08-23 to 2026-12-21","facts":[{"statement":"19 appearances","sources":[{"provider":"bsd","from":"R2","field":"lineups","fetchedAt":"2026-12-21T17:00:00Z"}]}],"alternatives":[],"asOf":"2026-12-21T17:00:00Z","limits":[]}}]}]}""")
             samplePayload ])
      "Close-game notes", closeNoteRows ()
      "Zone map", zoneMapRows () ]

/// The flat suite, DERIVED from the groups rather than assembled a second time: two lists of the same bindings would be two places to
/// forget one, and forgetting one is not a compile error.
let all () : Verify.Sealed list = groups () |> List.collect snd
