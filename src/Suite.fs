module Suite

open System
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
          FinalizedAt = finalized }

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
          FinalizedAt = None }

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
          ("efltrophy", "2026-11-11")
          ("efltrophy", "2026-11-10")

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

let groups () : (string * Verify.Sealed list) list =
    [ "Live scores", liveScore ()
      "Live feed", liveFeed ()
      "Live sources", liveSources ()
      "Twin rows", twinRows ()
      "Live scores, other sports", otherSports () ]

/// The flat suite, DERIVED from the groups rather than assembled a second time: two lists of the same bindings would be two places to
/// forget one, and forgetting one is not a compile error.
let all () : Verify.Sealed list = groups () |> List.collect snd
