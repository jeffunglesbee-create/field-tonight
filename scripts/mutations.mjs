// The mutation table. Each entry breaks one claim in one shipped source file; the F# suite (node build/VerifyMain.js) must go red.
// `origin: 'field-laboratory'`: 197 entries copied from the laboratory's scripts/mutation-check.mjs table (the ones whose expectation there is the F# suite and whose file
// and anchor exist here, anchor unique here). `origin: 'field-tonight'`: 8 written here, each with `caughtBy`, a substring a failing row must carry, so the suite
// objects for the stated reason. Dropped from the laboratory's table because the anchor no longer occurs exactly once here: 1 (listed in outbox/mutation-port-dropped.txt).
export const MUTATIONS = [
 {
  "id": "venue-table-loses-anfield",
  "file": "src/Venues.fs",
  "claim": "a venue added for a real slate stays accounted for",
  "find": "      at \"Anfield\" 53.4308 -2.9608 OpenAir \"Europe/London\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-us-bank-stadium-row-deleted",
  "file": "src/Venues.fs",
  "claim": "the 2026-11-09 slate keeps a table row",
  "find": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 Dome \"America/Chicago\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-us-bank-stadium-roof-open",
  "file": "src/Venues.fs",
  "claim": "U.S. Bank Stadium is a fixed-roof row",
  "find": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 Dome \"America/Chicago\"\n",
  "replace": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 OpenAir \"America/Chicago\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-us-bank-stadium-moved",
  "file": "src/Venues.fs",
  "claim": "U.S. Bank Stadium is at the point its evidence gives",
  "find": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 Dome \"America/Chicago\"\n",
  "replace": "      at \"U.S. Bank Stadium\" 44.9839 -93.2581 Dome \"America/Chicago\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-us-bank-stadium-zone-changed",
  "file": "src/Venues.fs",
  "claim": "U.S. Bank Stadium is declared in the zone its point lies in",
  "find": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 Dome \"America/Chicago\"\n",
  "replace": "      at \"U.S. Bank Stadium\" 44.9739 -93.2581 Dome \"America/Denver\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-manadon-row-deleted",
  "file": "src/Venues.fs",
  "claim": "the 2026-11-09 slate keeps its Manadon Sports Hub row",
  "find": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 OpenAir \"Europe/London\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-manadon-roof-covered",
  "file": "src/Venues.fs",
  "claim": "Manadon Sports Hub is an open-air row",
  "find": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 OpenAir \"Europe/London\"\n",
  "replace": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 Dome \"Europe/London\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-manadon-moved",
  "file": "src/Venues.fs",
  "claim": "Manadon Sports Hub is at the point its evidence gives",
  "find": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 OpenAir \"Europe/London\"\n",
  "replace": "      at \"Manadon Sports Hub\" 50.4091 -4.1463 OpenAir \"Europe/London\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-manadon-zone-changed",
  "file": "src/Venues.fs",
  "claim": "Manadon Sports Hub is declared in the zone its point lies in",
  "find": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 OpenAir \"Europe/London\"\n",
  "replace": "      at \"Manadon Sports Hub\" 50.4091 -4.1453 OpenAir \"Europe/Paris\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-hand-row-deleted",
  "file": "src/Venues.fs",
  "claim": "the hand rows of 2026-11-12 keep their Allianz Stadium row",
  "find": "      at \"Allianz Stadium\" 45.1095 7.6416 OpenAir \"Europe/Rome\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-hand-row-roof-covered",
  "file": "src/Venues.fs",
  "claim": "Allianz Stadium is an open-air row",
  "find": "      at \"Allianz Stadium\" 45.1095 7.6416 OpenAir \"Europe/Rome\"\n",
  "replace": "      at \"Allianz Stadium\" 45.1095 7.6416 Dome \"Europe/Rome\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-hand-row-moved",
  "file": "src/Venues.fs",
  "claim": "Allianz Stadium is at the point its evidence gives",
  "find": "      at \"Allianz Stadium\" 45.1095 7.6416 OpenAir \"Europe/Rome\"\n",
  "replace": "      at \"Allianz Stadium\" 45.1095 7.6426 OpenAir \"Europe/Rome\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-hand-row-zone-changed",
  "file": "src/Venues.fs",
  "claim": "Allianz Stadium is declared in the zone its point lies in",
  "find": "      at \"Allianz Stadium\" 45.1095 7.6416 OpenAir \"Europe/Rome\"\n",
  "replace": "      at \"Allianz Stadium\" 45.1095 7.6416 OpenAir \"Europe/Paris\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-sourced-slate-row-deleted",
  "file": "src/Venues.fs",
  "claim": "a sourced venue from a real slate stays accounted for",
  "find": "      at \"Parc des Princes\" 48.8414 2.2531 OpenAir \"Europe/Paris\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-reading-serves-only-its-own-name",
  "file": "src/Venues.fs",
  "claim": "a reading for one alias fills the card that says the other",
  "find": "List.contains cardVenue (namesAt readingVenue)",
  "replace": "readingVenue = cardVenue",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-names-at-ignores-coordinate",
  "file": "src/Venues.fs",
  "claim": "namesAt returns every name at the same place",
  "find": "entries |> List.filter (fun e -> coordKey e.Where = key) |> List.map (fun e -> e.Name)",
  "replace": "entries |> List.filter (fun e -> e.Name = name) |> List.map (fun e -> e.Name)",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-red-bull-arena-back-in-new-jersey",
  "file": "src/Venues.fs",
  "claim": "Red Bull Arena is Leipzig, not the New Jersey ground",
  "find": "at \"Red Bull Arena\" 51.3458 12.3481 OpenAir \"Europe/Berlin\"",
  "replace": "at \"Red Bull Arena\" 40.7367 -74.1503 OpenAir \"America/New_York\"",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-cfb-slate-row-deleted",
  "file": "src/Venues.fs",
  "claim": "every venue on the 2026-10-24 college football slate stays in the table",
  "find": "      at \"Ryan Field\" 42.0654 -87.6915 OpenAir \"America/Chicago\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "venue-exeter-at-newcastle",
  "file": "src/Venues.fs",
  "claim": "Exeter's St James Park is not at Newcastle's St. James' Park",
  "find": "at \"St James Park\" 50.7307 -3.5212 OpenAir \"Europe/London\"",
  "replace": "at \"St James Park\" 54.9755 -1.6218 OpenAir \"Europe/London\"",
  "origin": "field-laboratory"
 },
 {
  "id": "indoor-arena-unrecorded",
  "file": "src/Venues.fs",
  "claim": "an NHL/NBA arena on a real slate is recorded as indoor",
  "find": "          \"Bell Centre\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "tiebreak-not-distinguished",
  "file": "src/Tennis.fs",
  "claim": "an illegal tiebreak on a legal set score is reported as a tiebreak",
  "find": "    | Some(x, y), Some _ -> IllegalTiebreak(i, a, b, x, y)",
  "replace": "    | Some(x, y), Some _ -> IllegalCompletedSet(i, a, b)",
  "origin": "field-laboratory"
 },
 {
  "id": "everything-a-tiebreak",
  "file": "src/Tennis.fs",
  "claim": "an illegal set score with no tiebreak stays a set-score refusal",
  "find": "    | _ -> IllegalCompletedSet(i, a, b)",
  "replace": "    | _ -> IllegalTiebreak(i, a, b, 0, 0)",
  "origin": "field-laboratory"
 },
 {
  "id": "lineup-cards-null-read-as-an-id",
  "file": "src/Desk.fs",
  "claim": "a null or missing bsd_event_id is NOT JOINED, never an empty id",
  "find": "          BsdEventId = get.Optional.Field \"bsd_event_id\" Decode.string\n",
  "replace": "          BsdEventId = Some(get.Optional.Field \"bsd_event_id\" Decode.string |> Option.defaultValue \"\")\n",
  "origin": "field-laboratory"
 },
 {
  "id": "lineup-cards-pinned-page-uses-the-network",
  "file": "src/LineupsView.fs",
  "claim": "a pinned page makes no request for an event it holds no capture of",
  "find": "        | None -> NoCaptureHere eventId",
  "replace": "        | None -> FromRelay(sprintf \"%s%s/lineups\" RELAY_EVENTS eventId)",
  "origin": "field-laboratory"
 },
 {
  "id": "lineup-cards-id-goes-into-the-url-unchecked",
  "file": "src/LineupsView.fs",
  "claim": "an id that is not ASCII digits is never put in a URL",
  "find": "    if eventId = \"\" || not (eventId |> Seq.forall (fun c -> c >= '0' && c <= '9')) then",
  "replace": "    if eventId = \"\" then",
  "origin": "field-laboratory"
 },
 {
  "id": "lineups-unrecognised-falls-through",
  "file": "src/Lineups.fs",
  "claim": "an unrecognised lineup_status is never resolved to a sheet of a known kind",
  "find": "                | Some other -> SheetOfUnknownKind(other, home, away)",
  "replace": "                | Some _ -> Sheet(Standing.Predicted, home, away)",
  "origin": "field-laboratory"
 },
 {
  "id": "lineups-empty-is-absent",
  "file": "src/Lineups.fs",
  "claim": "an empty lineups object stays distinct from a missing one",
  "find": "            | FillEmpty -> ServedEmpty",
  "replace": "            | FillEmpty -> NotInPayload",
  "origin": "field-laboratory"
 },
 {
  "id": "lineups-mark-says-one-thing",
  "file": "src/Lineups.fs",
  "claim": "a predicted sheet and a confirmed one carry different marks on every row",
  "find": "    | Announced -> \"confirmed\"",
  "replace": "    | Announced -> \"predicted\"",
  "origin": "field-laboratory"
 },
 {
  "id": "flow-kickoff-needs-two-days",
  "file": "src/Desk.fs",
  "claim": "the kickoff witness needs two FIELD days, not one (ruling 2(b))",
  "find": "if fieldDayIsBefore (fieldDayAt kickoff) (fieldDayShift -1 (fieldDayAt now)) then",
  "replace": "if fieldDayIsBefore (fieldDayAt kickoff) (fieldDayShift 0 (fieldDayAt now)) then",
  "caughtBy": "amnesty zone after a kickoff",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-final-draws",
  "file": "src/CardForecast.fs",
  "claim": "a Final card carries no forecast: the table already holds its result",
  "find": "        | Final _ -> NoLine\n        | Scheduled ->\n",
  "replace": "        | Final _ | Scheduled ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-in-play-draws",
  "file": "src/CardForecast.fs",
  "claim": "a card in play carries no forecast",
  "find": "        | InProgress _ -> NoLine\n        | Final _ -> NoLine\n        | Scheduled ->\n",
  "replace": "        | Final _ -> NoLine\n        | InProgress _ | Scheduled ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-kickoff-guard-dropped",
  "file": "src/CardForecast.fs",
  "claim": "a Scheduled card draws a forecast only while kickoff is still ahead of now",
  "find": "            | Some _ when not (notYetStartedAt now game) -> NoLine\n",
  "replace": "            // (kickoff guard removed)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-unknown-kickoff-is-silent",
  "file": "src/CardForecast.fs",
  "claim": "a Scheduled card with no kickoff time says so, by name",
  "find": "            | None -> NoModelLine KickoffUnknown\n",
  "replace": "            | None -> NoLine\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-sport-guard-dropped",
  "file": "src/CardForecast.fs",
  "claim": "only a modelled sport (EPL or UEFA league-phase) card is modelled",
  "find": "    if not (isModelledSport game.Sport) then NoLine\n",
  "replace": "    if false then NoLine\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-away-club-not-named",
  "file": "src/CardForecast.fs",
  "claim": "a refusal for a missing away club names the away club",
  "find": "    | Some _, None -> NoModelLine(ClubsNotInTable [ game.Away ])\n",
  "replace": "    | Some _, None -> NoModelLine(ClubsNotInTable [ game.Home ])\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-home-club-not-named",
  "file": "src/CardForecast.fs",
  "claim": "a refusal for a missing home club names the home club",
  "find": "    | None, Some _ -> NoModelLine(ClubsNotInTable [ game.Home ])\n",
  "replace": "    | None, Some _ -> NoModelLine(ClubsNotInTable [ game.Away ])\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-join-ignores-case",
  "file": "src/CardForecast.fs",
  "claim": "a club joins to the table by exact name, never by a normaliser the client invented",
  "find": "    rows |> List.tryFind (fun r -> r.Team = name)\n",
  "replace": "    rows |> List.tryFind (fun r -> String.Equals(r.Team, name, StringComparison.OrdinalIgnoreCase))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-join-trims",
  "file": "src/CardForecast.fs",
  "claim": "a club joins to the table by exact name: a stray space makes a different name",
  "find": "    rows |> List.tryFind (fun r -> r.Team = name)\n",
  "replace": "    rows |> List.tryFind (fun r -> r.Team = name.Trim())\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-away-deduction-unchecked",
  "file": "src/CardForecast.fs",
  "claim": "a points deduction on EITHER club refuses the forecast",
  "find": "        match deductionsUnsettled [ home; away ] with\n",
  "replace": "        match deductionsUnsettled [ home ] with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-home-deduction-unchecked",
  "file": "src/CardForecast.fs",
  "claim": "a points deduction on the hosting club refuses the forecast",
  "find": "        match deductionsUnsettled [ home; away ] with\n",
  "replace": "        match deductionsUnsettled [ away ] with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-away-unplayed-unchecked",
  "file": "src/CardForecast.fs",
  "claim": "a club that has played nothing is named, whichever side it is on",
  "find": "                match [ home; away ] |> List.filter (fun r -> Option.isNone (rating r)) |> List.map (fun r -> r.Team) with\n",
  "replace": "                match [ home ] |> List.filter (fun r -> Option.isNone (rating r)) |> List.map (fun r -> r.Team) with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-home-unplayed-unchecked",
  "file": "src/CardForecast.fs",
  "claim": "a hosting club that has played nothing is named, not modelled",
  "find": "                match [ home; away ] |> List.filter (fun r -> Option.isNone (rating r)) |> List.map (fun r -> r.Team) with\n",
  "replace": "                match [ away ] |> List.filter (fun r -> Option.isNone (rating r)) |> List.map (fun r -> r.Team) with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-home-shows-away-share",
  "file": "src/CardForecast.fs",
  "claim": "the home club's figure is the home club's probability",
  "find": "            game.Home (pc (Market.threeWayHome m.Market))\n",
  "replace": "            game.Home (pc (Market.threeWayAway m.Market))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-draw-shows-home-share",
  "file": "src/CardForecast.fs",
  "claim": "the draw figure is the draw probability",
  "find": "            (pc (Market.threeWayDraw m.Market))\n",
  "replace": "            (pc (Market.threeWayHome m.Market))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-provenance-dropped",
  "file": "src/CardForecast.fs",
  "claim": "a modelled line carries the tag of the model that produced it",
  "find": "        sprintf \"model %s — %s %.0f%% · draw %.0f%% · %s %.0f%%\"\n            tag\n",
  "replace": "        sprintf \"model %s — %s %.0f%% · draw %.0f%% · %s %.0f%%\"\n            \"\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-refusal-drops-provenance",
  "file": "src/CardForecast.fs",
  "claim": "a refusal is labelled by the model it is a refusal from",
  "find": "    | NoModelLine r -> sprintf \"model %s — %s\" tag (reasonText r)\n",
  "replace": "    | NoModelLine r -> reasonText r\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-refusal-unclipped",
  "file": "src/CardForecast.fs",
  "claim": "a decoder's failure is cut to what a card has room for",
  "find": "    if why.Length <= 80 then why else why.Substring(0, 80) + \"…\"\n",
  "replace": "    why\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-clip-boundary",
  "file": "src/CardForecast.fs",
  "claim": "a failure reason of exactly 80 characters is shown whole, not cut",
  "find": "    if why.Length <= 80 then why else why.Substring(0, 80) + \"…\"\n",
  "replace": "    if why.Length < 80 then why else why.Substring(0, 80) + \"…\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-card-rounds-to-tenths",
  "file": "src/CardForecast.fs",
  "claim": "the forecast rounds exactly as the market line does, to whole percent",
  "find": "        sprintf \"model %s — %s %.0f%% · draw %.0f%% · %s %.0f%%\"\n",
  "replace": "        sprintf \"model %s — %s %.1f%% · draw %.1f%% · %s %.1f%%\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-missing-stat-is-zero",
  "file": "src/Standings.fs",
  "claim": "a stat the payload did not send is an error, never a zero",
  "find": "    | None -> Error(sprintf \"stat \\\"%s\\\" is missing\" name)\n",
  "replace": "    | None -> Ok 0\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-fraction-is-rounded",
  "file": "src/Standings.fs",
  "claim": "a count that is not whole is an error",
  "find": "        if v = System.Math.Floor v && abs v < 1000000.0 then Ok(int v)\n",
  "replace": "        if abs v < 1000000.0 then Ok(int v)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-duplicate-allowed",
  "file": "src/Standings.fs",
  "claim": "two rows answering to one club name make the table unusable",
  "find": "        | _, names -> Decode.fail (sprintf \"more than one row answers to: %s\" (String.concat \", \" names)))\n",
  "replace": "        | _, _ -> Decode.succeed rows)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-empty-allowed",
  "file": "src/Standings.fs",
  "claim": "a table with no entries is an error",
  "find": "        | [], _ -> Decode.fail \"the table has no entries\"\n",
  "replace": "        | [], _ -> Decode.succeed rows\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-deductions-ignored",
  "file": "src/Standings.fs",
  "claim": "deductions are read from the payload, so a club carrying one is refused",
  "find": "    stat \"deductions\" |> Result.map (fun deductions ->\n",
  "replace": "    Ok 0 |> Result.map (fun deductions ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-long-name-read",
  "file": "src/Standings.fs",
  "claim": "the club is read by ESPN's shortDisplayName, the name the archive copies",
  "find": "        get.Required.At [ \"team\"; \"shortDisplayName\" ] Decode.string,\n",
  "replace": "        get.Required.At [ \"team\"; \"displayName\" ] Decode.string,\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-points-read-from-rank",
  "file": "src/Standings.fs",
  "claim": "points are read from the points stat",
  "find": "    stat \"points\" |> Result.bind (fun points ->\n",
  "replace": "    stat \"rank\" |> Result.bind (fun points ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-standings-goals-swapped",
  "file": "src/Standings.fs",
  "claim": "goals for and goals against are read from pointsFor and pointsAgainst, in that order",
  "find": "    stat \"pointsFor\" |> Result.bind (fun goalsFor ->\n    stat \"pointsAgainst\" |> Result.bind (fun goalsAgainst ->\n",
  "replace": "    stat \"pointsAgainst\" |> Result.bind (fun goalsFor ->\n    stat \"pointsFor\" |> Result.bind (fun goalsAgainst ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-source-line-on-every-sport",
  "file": "src/Desk.fs",
  "claim": "no sport but AFLW has a source line",
  "find": "    if sport = Sport.AFLW then Some aflwSourceLine else None\n",
  "replace": "    Some aflwSourceLine\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-source-line-on-the-mens-afl",
  "file": "src/Desk.fs",
  "claim": "the men's AFL card, whose data is not read from aflapi, has no source line",
  "find": "    if sport = Sport.AFLW then Some aflwSourceLine else None\n",
  "replace": "    if sport = Sport.AFLW || sport = Sport.AFL then Some aflwSourceLine else None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-source-line-claims-more",
  "file": "src/Desk.fs",
  "claim": "the source line names a source and claims nothing more (Rule 45.1)",
  "find": "let aflwSourceLine = \"Data: AFL\"\n",
  "replace": "let aflwSourceLine = \"Official data of the AFL\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-draw-share-falls-with-the-gap",
  "file": "src/Forecast.fs",
  "claim": "the draw share is one number, the same for every fixture",
  "find": "    let pDraw = DRAW_SHARE\n",
  "replace": "    let pDraw = DRAW_SHARE * exp (-(abs d) / 1.10)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-draw-share-moved",
  "file": "src/Forecast.fs",
  "claim": "the draw share is the declared 0.27",
  "find": "let private DRAW_SHARE = 0.27\n",
  "replace": "let private DRAW_SHARE = 0.28\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-home-advantage-moved",
  "file": "src/Forecast.fs",
  "claim": "the home edge is the declared 0.42",
  "find": "let private HOME_ADVANTAGE = 0.42\n",
  "replace": "let private HOME_ADVANTAGE = 0.43\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-scale-moved",
  "file": "src/Forecast.fs",
  "claim": "the logistic scale is the declared 1.14",
  "find": "let private SCALE = 1.14\n",
  "replace": "let private SCALE = 1.15\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-goal-difference-weight-moved",
  "file": "src/Forecast.fs",
  "claim": "a club's rating weighs goal difference per game at the declared 0.25",
  "find": "              + 0.25 * (float (r.GoalsFor - r.GoalsAgainst) / n)\n",
  "replace": "              + 0.26 * (float (r.GoalsFor - r.GoalsAgainst) / n)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-goals-for-weight-moved",
  "file": "src/Forecast.fs",
  "claim": "a club's rating weighs goals for per game at the declared 0.10",
  "find": "              + 0.10 * (float r.GoalsFor / n))\n",
  "replace": "              + 0.11 * (float r.GoalsFor / n))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-statement-drifts-from-the-constants",
  "file": "src/Forecast.fs",
  "claim": "the method statement is the one the pre-registered fit printed",
  "find": "home +0.42, scale 1.14, draw 0.27 for every match\"\n",
  "replace": "home +0.43, scale 1.14, draw 0.27 for every match\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "forecast-model-tag-drifts-from-the-statement",
  "file": "src/Forecast.fs",
  "claim": "the tag a card prints and the statement a row carries name the same model",
  "find": "let METHOD_TAG = \"table-v2\"\n",
  "replace": "let METHOD_TAG = \"table-v3\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stats-soccer-comeback-line-ungated",
  "file": "src/Stats.fs",
  "claim": "a soccer match in progress carries no comeback line (its words are runs and innings)",
  "find": "    if (sportMeta sport).IsSoccer then None else liveMargin state\n",
  "replace": "    liveMargin state\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stats-comeback-gate-drops-baseball",
  "file": "src/Stats.fs",
  "claim": "a baseball game in progress keeps its comeback line, so the soccer gate is not 'always none'",
  "find": "    if (sportMeta sport).IsSoccer then None else liveMargin state\n",
  "replace": "    None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "status-started-row-still-reads-scheduled",
  "file": "src/Scoreboard.fs",
  "claim": "a Scheduled row whose start time has passed says the start time passed, not 'Scheduled <time>'",
  "find": "    | Scheduled when startTimePassed -> \"Start time passed, no score served\"\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "status-pre-kickoff-text-moves",
  "file": "src/Scoreboard.fs",
  "claim": "the pre-kickoff status string, which the 2026-11-21 forecast probe parses, does not change",
  "find": "        | Some raw, Some parsed -> sprintf \"Scheduled %s (parsed %s)\" raw (parsed.ToString \"HH:mm\")\n",
  "replace": "        | Some raw, Some parsed -> sprintf \"Scheduled at %s (parsed %s)\" raw (parsed.ToString \"HH:mm\")\n",
  "origin": "field-laboratory"
 },
 {
  "id": "status-passed-guard-reaches-in-progress-and-final",
  "file": "src/Scoreboard.fs",
  "claim": "only a Scheduled row reads the start time; In progress and Final are the same whatever it says",
  "find": "    | Scheduled when startTimePassed -> \"Start time passed, no score served\"\n",
  "replace": "    | _ when startTimePassed -> \"Start time passed, no score served\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "start-time-passed-excludes-the-instant",
  "file": "src/Desk.fs",
  "claim": "the start time has passed at the instant it names, not only after it",
  "find": "    | Some start -> now >= start\n",
  "replace": "    | Some start -> now > start\n",
  "origin": "field-laboratory"
 },
 {
  "id": "start-time-passed-reads-absent-as-passed",
  "file": "src/Desk.fs",
  "claim": "an absent start time is not evidence that the start time has passed",
  "find": "    | Some start -> now >= start\n    | None -> false\n",
  "replace": "    | Some start -> now >= start\n    | None -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-window-excludes-the-start",
  "file": "src/LiveScore.fs",
  "claim": "the live window includes the start time itself",
  "find": "    | Some start -> now >= start && now <= start + liveWindowFor g.Sport\n",
  "replace": "    | Some start -> now > start && now <= start + liveWindowFor g.Sport\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-window-excludes-the-end",
  "file": "src/LiveScore.fs",
  "claim": "the live window includes its last instant, three hours after the start",
  "find": "    | Some start -> now >= start && now <= start + liveWindowFor g.Sport\n",
  "replace": "    | Some start -> now >= start && now < start + liveWindowFor g.Sport\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-keys-not-distinct",
  "file": "src/LiveScore.fs",
  "claim": "one feed key per sport, however many cards it has",
  "find": "    |> List.distinct\n\n/// May the poll",
  "replace": "\n/// May the poll",
  "origin": "field-laboratory"
 },
 {
  "id": "live-work-ahead-counts-non-soccer",
  "file": "src/LiveScore.fs",
  "claim": "a slate with no soccer card has no live work ahead",
  "find": "        (liveSportKey g.Sport).IsSome\n        && (match gameStateAt now g with",
  "replace": "        true\n        && (match gameStateAt now g with",
  "origin": "field-laboratory"
 },
 {
  "id": "live-reading-beats-archive-final",
  "file": "src/LiveScore.fs",
  "claim": "the archive's Final is never taken back by a reading",
  "find": "    | Final _ -> archive\n",
  "replace": "    | Final _ when false -> archive\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-full-time-becomes-final",
  "file": "src/LiveScore.fs",
  "claim": "a full-time reading keeps the card in progress, never final",
  "find": "        | LiveNow(h, a, _)\n        | HalfTime(h, a)\n        | FullTime(h, a)\n        | GameOver(h, a)\n        | LiveStopped(h, a) -> InProgress(h, a)\n",
  "replace": "        | LiveNow(h, a, _)\n        | HalfTime(h, a)\n        | GameOver(h, a)\n        | LiveStopped(h, a) -> InProgress(h, a)\n        | FullTime(h, a) -> Final(h, a, false)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-unavailable-reads-as-in-progress",
  "file": "src/LiveScore.fs",
  "claim": "an unavailable reading leaves the archive's own answer",
  "find": "        | NoReading\n        | LiveUnavailable _ -> archive\n",
  "replace": "        | NoReading -> archive\n        | LiveUnavailable _ -> InProgress(0, 0)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-key-for-epl-is-wrong",
  "file": "src/LiveScore.fs",
  "claim": "the EPL feed key is the relay's: epl",
  "find": "    | Sport.EPL -> Some \"epl\"\n",
  "replace": "    | Sport.EPL -> Some \"premier\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-full-time-note-reads-final",
  "file": "src/LiveScore.fs",
  "claim": "full time is worded Full time",
  "find": "    | FullTime _ -> \"Full time\"\n",
  "replace": "    | FullTime _ -> \"Final\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-tournaments-not-counted",
  "file": "src/LiveSources.fs",
  "claim": "a live tournament carries how many of its matches are in play",
  "find": "        |> List.countBy (fun pair -> pair)\n        |> List.map (fun ((tid, name), n) -> (tid, name, n))",
  "replace": "        |> List.distinct\n        |> List.map (fun (tid, name) -> (tid, name, 1))",
  "origin": "field-laboratory"
 },
 {
  "id": "draw-line-words-swapped",
  "file": "src/LiveSources.fs",
  "claim": "the draw panel's state word for a match in play is live",
  "find": "    | DrawLive n -> (\"live\",",
  "replace": "    | DrawLive n -> (\"not-live\",",
  "origin": "field-laboratory"
 },
 {
  "id": "live-sources-tennis-unknown-word-reads-as-live",
  "file": "src/LiveSources.fs",
  "claim": "a tennis status word not seen before is a named unknown, never live",
  "find": "          Liveness = (if status = \"live\" then Live else UnknownWord status)\n",
  "replace": "          Liveness = Live\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-sources-failed-feed-reads-as-nothing-live",
  "file": "src/LiveSources.fs",
  "claim": "a feed that could not be read is Unavailable, never an empty answer",
  "find": "    | Error why -> Unavailable why\n",
  "replace": "    | Error _ -> Answered []\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-sources-draw-unreadable-feed-reads-as-not-live",
  "file": "src/LiveSources.fs",
  "claim": "an unreadable tennis feed makes the draw UNKNOWN, never not-live",
  "find": "    | Unavailable why -> DrawUnknown why\n",
  "replace": "    | Unavailable _ -> DrawNotLive\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-sources-draw-joined-by-any-tournament",
  "file": "src/LiveSources.fs",
  "claim": "a draw is live only when a live match carries ITS tournament id",
  "find": "items |> List.filter (fun i -> i.TournamentId = Some tournamentId)",
  "replace": "items |> List.filter (fun i -> i.TournamentId.IsSome)",
  "origin": "field-laboratory"
 },
 {
  "id": "live-sources-text-hides-an-unreadable-feed",
  "file": "src/LiveSources.fs",
  "claim": "the Live now text names an unreadable feed as unknown, never as zero live",
  "find": "    | Unavailable why -> sprintf \"%s: unknown (%s)\" (sourceName source) why\n",
  "replace": "    | Unavailable _ -> sprintf \"%s: 0 live\" (sourceName source)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-join-takes-the-first-game",
  "file": "src/LiveFeed.fs",
  "claim": "a card joins its feed game by ESPN event id, not by position",
  "find": "        | Some id -> feed |> List.tryFind (fun f -> f.EspnEventId = Some id)\n",
  "replace": "        | Some _ -> feed |> List.tryHead\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-pre-game-reads-its-score",
  "file": "src/LiveFeed.fs",
  "claim": "a game the feed says is pre is no reading, whatever score it reports",
  "find": "        | \"pre\" -> NoReading\n",
  "replace": "        | \"pre\" -> (match f.HomeScore, f.AwayScore with | Some h, Some a -> LiveNow(h, a, None) | _ -> NoReading)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-final-reads-as-live",
  "file": "src/LiveFeed.fs",
  "claim": "a final game is full time, not live",
  "find": "            | Some h, Some a -> if (sportMeta game.Sport).IsSoccer then FullTime(h, a) else GameOver(h, a)\n",
  "replace": "            | Some h, Some a -> LiveNow(h, a, None)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-unknown-state-reads-as-nothing",
  "file": "src/LiveFeed.fs",
  "claim": "a state word the page does not read is named, not guessed",
  "find": "        | other -> LiveUnavailable(sprintf \"the feed says %s, a state this page does not read\" other)\n",
  "replace": "        | _ -> NoReading\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-missing-games-is-an-empty-slate",
  "file": "src/LiveFeed.fs",
  "claim": "a body with no games list is an error, never an empty slate",
  "find": "    Decode.fromString (Decode.field \"games\" (Decode.list feedGameDecoder)) text\n",
  "replace": "    Decode.fromString (Decode.oneOf [ Decode.field \"games\" (Decode.list feedGameDecoder); Decode.succeed [] ]) text\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-card-without-an-id-reads-nothing",
  "file": "src/LiveFeed.fs",
  "claim": "a card with no ESPN event id says it cannot be joined",
  "find": "    | None -> LiveUnavailable \"the card carries no ESPN event id to join the feed on\"\n",
  "replace": "    | None -> NoReading\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-empty-clock-is-a-clock",
  "file": "src/LiveFeed.fs",
  "claim": "an empty clock is no clock",
  "find": "    let clock = f.Clock |> Option.filter (fun c -> c <> \"\")\n",
  "replace": "    let clock = f.Clock\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-live-without-a-score-reads-zero",
  "file": "src/LiveFeed.fs",
  "claim": "a live game with no score is unavailable, not 0-0",
  "find": "            | _ -> LiveUnavailable \"the feed says live and carries no score\"\n",
  "replace": "            | _ -> LiveNow(0, 0, None)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-path-drops-the-day",
  "file": "src/LiveFeed.fs",
  "claim": "the path asks for the ET day",
  "find": "sprintf \"/v2/games?sport=%s&date=%s\" sportKey etDay",
  "replace": "sprintf \"/v2/games?sport=%s\" sportKey",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-decoder-swaps-home-and-away",
  "file": "src/LiveFeed.fs",
  "claim": "a live body reads home first and away second (an asymmetric score shows a swap)",
  "find": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          HomeScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n          AwayScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-null-home-score-decodes-as-zero",
  "file": "src/LiveFeed.fs",
  "claim": "a live game whose score is null on one side is unavailable, never a zero",
  "find": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n",
  "replace": "          HomeScore = (get.Optional.At [ \"home\"; \"score\" ] wholeScore |> Option.orElse (Some 0))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-final-without-a-score-reads-full-time",
  "file": "src/LiveFeed.fs",
  "claim": "a final game with no score is unavailable, never a fabricated 0-0 full time",
  "find": "            | _ -> LiveUnavailable \"the feed says final and carries no score\"\n",
  "replace": "            | _ -> FullTime(0, 0)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-final-with-one-side-reads-full-time",
  "file": "src/LiveFeed.fs",
  "claim": "a final game with a score on one side only is unavailable, never half a score",
  "find": "            | Some h, Some a -> if (sportMeta game.Sport).IsSoccer then FullTime(h, a) else GameOver(h, a)\n",
  "replace": "            | Some h, a -> FullTime(h, defaultArg a 0)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-score-becomes-required",
  "file": "src/LiveFeed.fs",
  "claim": "a null or absent score decodes as no score, not as a failed feed",
  "find": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n",
  "replace": "          HomeScore = (get.Required.At [ \"home\"; \"score\" ] wholeScore |> Some)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-clock-becomes-required",
  "file": "src/LiveFeed.fs",
  "claim": "an absent clock is no clock, not an error",
  "find": "          Clock = get.Optional.Field \"clock\" Decode.string\n",
  "replace": "          Clock = (get.Required.Field \"clock\" Decode.string |> Some)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-state-becomes-optional",
  "file": "src/LiveFeed.fs",
  "claim": "a game with no state is an error, never a read",
  "find": "          State = get.Required.Field \"state\" Decode.string\n",
  "replace": "          State = (get.Optional.Field \"state\" Decode.string |> Option.defaultValue \"pre\")\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-float-score-is-truncated",
  "file": "src/LiveFeed.fs",
  "claim": "a score that is not a whole number is an error naming the field",
  "find": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n",
  "replace": "          HomeScore = (get.Optional.At [ \"home\"; \"score\" ] Decode.float |> Option.map int)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-numeric-clock-is-accepted",
  "file": "src/LiveFeed.fs",
  "claim": "a clock that is not text is an error naming the field",
  "find": "          Clock = get.Optional.Field \"clock\" Decode.string\n",
  "replace": "          Clock = get.Optional.Field \"clock\" (Decode.oneOf [ Decode.string; Decode.int |> Decode.map string ])\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-one-bad-game-is-skipped",
  "file": "src/LiveFeed.fs",
  "claim": "one malformed game fails the whole feed rather than being skipped",
  "find": "    Decode.fromString (Decode.field \"games\" (Decode.list feedGameDecoder)) text\n",
  "replace": "    Decode.fromString (Decode.field \"games\" (Decode.list (Decode.oneOf [ feedGameDecoder |> Decode.map Some; Decode.succeed None ]) |> Decode.map (List.choose id))) text\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-string-score-is-coerced",
  "file": "src/LiveFeed.fs",
  "claim": "a score served as a numeric string is an error naming the field, not a coerced number",
  "find": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] wholeScore\n",
  "replace": "          HomeScore = get.Optional.At [ \"home\"; \"score\" ] Decode.int\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-score-range-is-not-checked",
  "file": "src/LiveFeed.fs",
  "claim": "a score outside the int32 range is an error naming the field",
  "find": "        if n = System.Math.Floor n && n >= 0.0 && n <= 2147483647.0 then\n",
  "replace": "        if n = System.Math.Floor n then\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-work-ahead-stops-at-kickoff",
  "file": "src/LiveScore.fs",
  "claim": "the poll's timer keeps running while a match is in play",
  "find": "            | Some start -> now <= start + liveWindowFor g.Sport\n",
  "replace": "            | Some start -> now <= start\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-work-ahead-ends-before-the-last-instant",
  "file": "src/LiveScore.fs",
  "claim": "work is ahead at the last instant of the window, as the window itself includes it",
  "find": "            | Some start -> now <= start + liveWindowFor g.Sport\n",
  "replace": "            | Some start -> now < start + liveWindowFor g.Sport\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-key-facup-mistyped",
  "file": "src/LiveScore.fs",
  "claim": "the FA Cup asks the relay for facup",
  "find": "    | Sport.FACup -> Some \"facup\"\n",
  "replace": "    | Sport.FACup -> Some \"fa\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-key-uefa-qualifying-mistyped",
  "file": "src/LiveScore.fs",
  "claim": "the UEFA Champions League qualifying rounds ask for uclqual",
  "find": "    | Sport.UEFAChampionsLeagueQualifying -> Some \"uclqual\"\n",
  "replace": "    | Sport.UEFAChampionsLeagueQualifying -> Some \"uclq\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-key-world-cup-mistyped",
  "file": "src/LiveScore.fs",
  "claim": "the World Cup asks for wc26",
  "find": "    | Sport.FIFAWorldCup -> Some \"wc26\"\n",
  "replace": "    | Sport.FIFAWorldCup -> Some \"wc2026\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "poll-answer-told-every-league-seen-by-the-suite",
  "file": "src/LiveScore.fs",
  "claim": "an answer for a key is told the cards of that key's sport and no other league's",
  "find": "    liveSportKey g.Sport = Some key && inLiveWindowAt now g\n",
  "replace": "    inLiveWindowAt now g\n",
  "origin": "field-laboratory"
 },
 {
  "id": "poll-deadline-shorter-than-the-period",
  "file": "src/LiveScore.fs",
  "claim": "a poll request's deadline is longer than the period and at most three periods",
  "find": "let LivePollTimeoutMs = 90000\n",
  "replace": "let LivePollTimeoutMs = 15000\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-why-for-a-finalised-card",
  "file": "src/LiveScore.fs",
  "claim": "a game the archive has finalised carries no reason, as it carries no live note",
  "find": "    | Final _, _ -> \"\"\n    | _, LiveUnavailable why -> why\n",
  "replace": "    | _, LiveUnavailable why -> why\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-keys-ask-for-a-finalised-card",
  "file": "src/LiveScore.fs",
  "claim": "a card the archive has finalised is not asked about",
  "find": "    inLiveWindowAt now g\n    && (match gameStateAt now g with\n        | Final _ -> false\n",
  "replace": "    inLiveWindowAt now g\n    && (match gameStateAt now g with\n        | Final _ -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-work-ahead-for-a-finalised-card",
  "file": "src/LiveScore.fs",
  "claim": "no live work is ahead when the only soccer card is finalised",
  "find": "        && (match gameStateAt now g with\n            | Final _ -> false\n",
  "replace": "        && (match gameStateAt now g with\n            | Final _ -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-work-ahead-for-a-start-less-row",
  "file": "src/LiveScore.fs",
  "claim": "a soccer row with no start time has no live work ahead",
  "find": "            | None -> false))",
  "replace": "            | None -> true))",
  "origin": "field-laboratory"
 },
 {
  "id": "live-keys-ask-before-the-kickoff",
  "file": "src/LiveScore.fs",
  "claim": "a card is asked about from its kickoff and not before it (the Suite)",
  "find": "    inLiveWindowAt now g\n    && (match gameStateAt now g with\n        | Final _ -> false\n",
  "replace": "    (match g.StartTime with Some s -> now <= s + liveWindowFor g.Sport | None -> false)\n    && (match gameStateAt now g with\n        | Final _ -> false\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-answer-told-before-the-kickoff",
  "file": "src/LiveScore.fs",
  "claim": "an answer is told a card from its kickoff and not before it (the Suite)",
  "find": "    liveSportKey g.Sport = Some key && inLiveWindowAt now g\n",
  "replace": "    liveSportKey g.Sport = Some key && (match g.StartTime with Some s -> now <= s + liveWindowFor g.Sport | None -> false)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-negative-score-is-accepted",
  "file": "src/LiveFeed.fs",
  "claim": "a negative score is an error naming the field, not a score drawn as -1",
  "find": "        if n = System.Math.Floor n && n >= 0.0 && n <= 2147483647.0 then\n",
  "replace": "        if n = System.Math.Floor n && n >= -2147483648.0 && n <= 2147483647.0 then\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-score-lower-bound-is-one",
  "file": "src/LiveFeed.fs",
  "claim": "a score of zero decodes, so the lower bound is 0 and not 1",
  "find": "        if n = System.Math.Floor n && n >= 0.0 && n <= 2147483647.0 then\n",
  "replace": "        if n = System.Math.Floor n && n >= 1.0 && n <= 2147483647.0 then\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-null-away-score-decodes-as-zero",
  "file": "src/LiveFeed.fs",
  "claim": "a live game whose away score is null is unavailable, never a zero",
  "find": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          AwayScore = (get.Optional.At [ \"away\"; \"score\" ] wholeScore |> Option.orElse (Some 0))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-away-score-becomes-required",
  "file": "src/LiveFeed.fs",
  "claim": "an away team with no score decodes as no score, not as a failed feed",
  "find": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          AwayScore = (get.Required.At [ \"away\"; \"score\" ] wholeScore |> Some)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-away-float-score-is-truncated",
  "file": "src/LiveFeed.fs",
  "claim": "an away score that is not a whole number is an error naming the away field",
  "find": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          AwayScore = (get.Optional.At [ \"away\"; \"score\" ] Decode.float |> Option.map int)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-away-string-score-is-coerced",
  "file": "src/LiveFeed.fs",
  "claim": "an away score served as a numeric string is an error naming the away field, not a coerced number",
  "find": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] Decode.int\n",
  "origin": "field-laboratory"
 },
 {
  "id": "feed-away-score-range-is-not-checked",
  "file": "src/LiveFeed.fs",
  "claim": "an away score outside the int32 range or below zero is an error naming the away field (the range check lives in one decoder both sides share; here the away side reads a bare float)",
  "find": "          AwayScore = get.Optional.At [ \"away\"; \"score\" ] wholeScore\n",
  "replace": "          AwayScore = (get.Optional.At [ \"away\"; \"score\" ] Decode.float |> Option.map (fun n -> if n = System.Math.Floor n then int n else 0))\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-why-for-an-extra-time-final",
  "file": "src/LiveScore.fs",
  "claim": "a game the archive has finalised carries no reason, in regulation or after extra time",
  "find": "    | Final _, _ -> \"\"\n    | _, LiveUnavailable why -> why\n",
  "replace": "    | Final(_, _, false), _ -> \"\"\n    | _, LiveUnavailable why -> why\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-why-for-full-time",
  "file": "src/LiveScore.fs",
  "claim": "a clock, full time or no reading carries no reason",
  "find": "    | _, LiveUnavailable why -> why\n    | _ -> \"\"",
  "replace": "    | _, LiveUnavailable why -> why\n    | _, FullTime _ -> \"full time\"\n    | _ -> \"\"",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-flag-not-read",
  "file": "src/LiveFeed.fs",
  "claim": "a live game whose feed says half time is read as half time, not as its clock",
  "find": "            | Some h, Some a when f.IsHalftime -> HalfTime(h, a)\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-flag-decoder-ignored",
  "file": "src/LiveFeed.fs",
  "claim": "the half-time flag is decoded from situation.isHalftime (the Suite)",
  "find": "IsHalftime = get.Optional.At [ \"situation\"; \"isHalftime\" ] Decode.bool |> Option.defaultValue false })",
  "replace": "IsHalftime = false })",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-flag-reads-anything",
  "file": "src/LiveFeed.fs",
  "claim": "a half-time flag that is not a boolean is an error naming the field, not read as false",
  "find": "Decode.bool |> Option.defaultValue false })",
  "replace": "(Decode.oneOf [ Decode.bool; Decode.succeed false ]) |> Option.defaultValue false })",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-read-from-a-finished-game",
  "file": "src/LiveFeed.fs",
  "claim": "the half-time flag is read from a live game only: a finished game that carries it is still full time",
  "find": "            | Some h, Some a -> if (sportMeta game.Sport).IsSoccer then FullTime(h, a) else GameOver(h, a)\n",
  "replace": "            | Some h, Some a when f.IsHalftime -> HalfTime(h, a)\n            | Some h, Some a -> if (sportMeta game.Sport).IsSoccer then FullTime(h, a) else GameOver(h, a)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-read-from-a-game-not-started",
  "file": "src/LiveFeed.fs",
  "claim": "the half-time flag is read from a live game only: a game not started that carries it is still no reading",
  "find": "        | \"pre\" -> NoReading\n",
  "replace": "        | \"pre\" -> (match f.HomeScore, f.AwayScore with | Some h, Some a when f.IsHalftime -> HalfTime(h, a) | _ -> NoReading)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-note-says-full-time",
  "file": "src/LiveScore.fs",
  "claim": "half time and full time are different words",
  "find": "    | HalfTime _ -> \"Half time\"\n",
  "replace": "    | HalfTime _ -> \"Full time\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-folds-to-final",
  "file": "src/LiveScore.fs",
  "claim": "a half-time reading keeps the card in progress with its score, never final",
  "find": "        | HalfTime(h, a)\n        | FullTime(h, a)\n        | GameOver(h, a)\n        | LiveStopped(h, a) -> InProgress(h, a)\n",
  "replace": "        | FullTime(h, a)\n        | GameOver(h, a)\n        | LiveStopped(h, a) -> InProgress(h, a)\n        | HalfTime(h, a) -> Final(h, a, false)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-flag-from-stoppage",
  "file": "src/LiveFeed.fs",
  "claim": "a game in added time with the ball in play is read as its clock, never as half time (the Suite)",
  "find": "IsHalftime = get.Optional.At [ \"situation\"; \"isHalftime\" ] Decode.bool |> Option.defaultValue false })",
  "replace": "IsHalftime = ((get.Optional.At [ \"situation\"; \"isHalftime\" ] Decode.bool |> Option.defaultValue false) || (get.Optional.At [ \"situation\"; \"isStoppage\" ] Decode.bool |> Option.defaultValue false)) })",
  "origin": "field-laboratory"
 },
 {
  "id": "live-halftime-flag-read-from-any-game",
  "file": "src/LiveFeed.fs",
  "claim": "the half-time flag belongs to its own game: of two live games in one feed only the one at the break reads half time",
  "find": "            | Some h, Some a when f.IsHalftime -> HalfTime(h, a)\n",
  "replace": "            | Some h, Some a when (feed |> List.exists (fun g -> g.IsHalftime)) -> HalfTime(h, a)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-fold-lets-half-time-take-back-final",
  "file": "src/LiveScore.fs",
  "claim": "a card the archive has finalised is never taken back by a half-time reading (the Suite)",
  "find": "    | Final _ -> archive\n    | _ ->\n        match reading with\n",
  "replace": "    | Final _ when (match reading with HalfTime _ -> false | _ -> true) -> archive\n    | _ ->\n        match reading with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "live-fold-lets-full-time-take-back-final",
  "file": "src/LiveScore.fs",
  "claim": "a card the archive has finalised is never taken back by a full-time reading (the Suite)",
  "find": "    | Final _ -> archive\n    | _ ->\n        match reading with\n",
  "replace": "    | Final _ when (match reading with FullTime _ -> false | _ -> true) -> archive\n    | _ ->\n        match reading with\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-subset-becomes-equality",
  "file": "src/Desk.fs",
  "claim": "a short club name is the same club as its long name: the match is a subset test, not equality",
  "find": "        Set.isSubset small big\n",
  "replace": "        small = big\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-short-words-count",
  "file": "src/Desk.fs",
  "claim": "FC, SC and CF identify no club: only words of three letters or more are compared",
  "find": "    |> Array.filter (fun w -> w.Length > 2)\n",
  "replace": "    |> Array.filter (fun w -> w.Length > 0)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-accents-kept",
  "file": "src/Desk.fs",
  "claim": "an accent does not separate a club from itself",
  "find": "let plain = System.Text.RegularExpressions.Regex.Replace(name.Normalize(System.Text.NormalizationForm.FormD), \"[\\u0300-\\u036f]\", \"\")\n",
  "replace": "let plain = name\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-one-club-is-enough",
  "file": "src/Desk.fs",
  "claim": "two rows are one fixture only when BOTH clubs match",
  "find": "    (sameTeam x.Home y.Home && sameTeam x.Away y.Away) || (sameTeam x.Home y.Away && sameTeam x.Away y.Home)\n",
  "replace": "    (sameTeam x.Home y.Home || sameTeam x.Away y.Away) || (sameTeam x.Home y.Away && sameTeam x.Away y.Home)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-orientation-dropped",
  "file": "src/Desk.fs",
  "claim": "a home and away flip between two writers is still one fixture",
  "find": "    (sameTeam x.Home y.Home && sameTeam x.Away y.Away) || (sameTeam x.Home y.Away && sameTeam x.Away y.Home)\n",
  "replace": "    (sameTeam x.Home y.Home && sameTeam x.Away y.Away)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-day-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub is matched only to a row on its own day",
  "find": "                    && t.Day = g.Day\n",
  "replace": "                    && true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-sport-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub is matched only to a row of its own sport",
  "find": "                    && t.Sport = g.Sport\n",
  "replace": "                    && true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-reused",
  "file": "src/Desk.fs",
  "claim": "one row with an ESPN id takes one stub: a second stub for the same match stays drawn",
  "find": "                    && not (List.contains t.Id used)\n                    && t.Sport = g.Sport\n",
  "replace": "                    && t.Sport = g.Sport\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-espn-row-droppable",
  "file": "src/Desk.fs",
  "claim": "a row with an ESPN event id and a start time is never dropped",
  "find": "            if not (isStub g) || not (isContest g) || g.Day.IsNone then None\n",
  "replace": "            if not (isContest g) || g.Day.IsNone then None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-golf-matched",
  "file": "src/Desk.fs",
  "claim": "an event that is not a contest between two clubs is never matched",
  "find": "        | NotAContest _ -> false\n",
  "replace": "        | NotAContest _ -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-unreadable-day-matches",
  "file": "src/Desk.fs",
  "claim": "a row whose day could not be read matches nothing",
  "find": "            if not (isStub g) || not (isContest g) || g.Day.IsNone then None\n",
  "replace": "            if not (isStub g) || not (isContest g) then None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-scored-stub-dropped",
  "file": "src/Desk.fs",
  "claim": "a stub with a score its twin lacks stays drawn",
  "find": "                    && (scored t || not (scored g))\n",
  "replace": "                    && true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-brief-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub a brief joins to stays drawn, because the brief would go with the card",
  "find": "        | Some t when Map.isEmpty (briefsByGame [ g ] briefs) || not (Map.isEmpty (briefsByGame [ t ] briefs)) -> (t.Id :: used, drawn, g :: notDrawn)\n",
  "replace": "        | Some t -> (t.Id :: used, drawn, g :: notDrawn)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-not-drawn-list-empty",
  "file": "src/Desk.fs",
  "claim": "the rows not drawn are returned, so the page can say how many",
  "find": "    List.rev drawn, List.rev notDrawn\n",
  "replace": "    List.rev drawn, []\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-order-reversed",
  "file": "src/Desk.fs",
  "claim": "the rows that are drawn keep the order they came in",
  "find": "    List.rev drawn, List.rev notDrawn\n",
  "replace": "    drawn, notDrawn\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-odds-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub that has odds its twin lacks stays drawn, so the card that is left does not read \"no odds\"",
  "find": "                    && (hasOdds t || not (hasOdds g)))\n",
  "replace": "                    && true)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-initials-dropped",
  "file": "src/Desk.fs",
  "claim": "an abbreviation is the same club: NYCFC is New York City Football Club",
  "find": "    subset || isInitialsOf a b || isInitialsOf b a\n",
  "replace": "    subset\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-initials-one-direction",
  "file": "src/Desk.fs",
  "claim": "the initials are read from either side of the pair",
  "find": "    subset || isInitialsOf a b || isInitialsOf b a\n",
  "replace": "    subset || isInitialsOf a b\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-initials-two-letters",
  "file": "src/Desk.fs",
  "claim": "initials of two letters are too few to identify a club",
  "find": "s.Length = 1 && s.[0].Length >= 3 &&",
  "replace": "s.Length = 1 && s.[0].Length >= 2 &&",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-initials-prefix",
  "file": "src/Desk.fs",
  "claim": "initials must be those of EVERY word of the long name, not a prefix of them",
  "find": "|> String.concat \"\") = s.[0]\n",
  "replace": "|> String.concat \"\").StartsWith s.[0]\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-no-start-not-a-stub",
  "file": "src/Desk.fs",
  "claim": "a row with an id and no start time is a stub: the lowercase NHL rows of 2026-11-21 are not drawn",
  "find": "    let isStub (g: Game) = g.EspnEventId.IsNone || not (hasStart g)\n",
  "replace": "    let isStub (g: Game) = g.EspnEventId.IsNone\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-id-stub-twin-start-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub that has an id needs a twin that has a start time, so two real games with starts are never one another's stub",
  "find": "                    (g.EspnEventId.IsNone || hasStart t)\n",
  "replace": "                    true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-brief-twin-ignored",
  "file": "src/Desk.fs",
  "claim": "a stub whose twin has a brief too loses no brief and is not drawn",
  "find": " || not (Map.isEmpty (briefsByGame [ t ] briefs)) -> (t.Id :: used, drawn, g :: notDrawn)\n",
  "replace": " -> (t.Id :: used, drawn, g :: notDrawn)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "twin-start-is-the-parsed-one",
  "file": "src/Desk.fs",
  "claim": "a start time is the raw one: a row whose time did not parse still has one",
  "find": "    let hasStart (g: Game) = g.RawStartTime.IsSome\n",
  "replace": "    let hasStart (g: Game) = g.StartTime.IsSome\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-window-end-inclusive",
  "file": "src/LiveScore.fs",
  "claim": "a card's window has not ended at its last instant",
  "find": "    | Some start -> now > start + liveWindowFor g.Sport\n",
  "replace": "    | Some start -> now >= start + liveWindowFor g.Sport\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-no-start-has-a-window",
  "file": "src/LiveScore.fs",
  "claim": "a row with no start time has no window to end",
  "find": "    | Some start -> now > start + liveWindowFor g.Sport\n    | None -> false\n",
  "replace": "    | Some start -> now > start + liveWindowFor g.Sport\n    | None -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-from-drops-the-score",
  "file": "src/LiveScore.fs",
  "claim": "a live answer keeps its score when the window ends",
  "find": "    | LiveNow(h, a, _)\n    | HalfTime(h, a) -> LiveStopped(h, a)\n",
  "replace": "    | LiveNow(h, a, _)\n    | HalfTime(h, a) -> LiveStopped(0, 0)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-from-leaves-half-time",
  "file": "src/LiveScore.fs",
  "claim": "half time becomes stopped too",
  "find": "    | LiveNow(h, a, _)\n    | HalfTime(h, a) -> LiveStopped(h, a)\n",
  "replace": "    | LiveNow(h, a, _) -> LiveStopped(h, a)\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-from-stops-full-time",
  "file": "src/LiveScore.fs",
  "claim": "full time is left as the feed said it",
  "find": "    | other -> other\n",
  "replace": "    | FullTime(h, a) -> LiveStopped(h, a)\n    | other -> other\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-fold-not-in-progress",
  "file": "src/LiveScore.fs",
  "claim": "a stopped card keeps its score and stays In progress",
  "find": "        | FullTime(h, a)\n        | GameOver(h, a)\n        | LiveStopped(h, a) -> InProgress(h, a)\n",
  "replace": "        | FullTime(h, a)\n        | GameOver(h, a) -> InProgress(h, a)\n        | LiveStopped _ -> archive\n",
  "origin": "field-laboratory"
 },
 {
  "id": "stopped-note-wording",
  "file": "src/LiveScore.fs",
  "claim": "a stopped card says live updates stopped",
  "find": "    | LiveStopped _ -> \"live updates stopped\"\n",
  "replace": "    | LiveStopped _ -> \"live score unavailable\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-nba-has-no-key",
  "file": "src/LiveScore.fs",
  "claim": "the NBA is asked about: its key is nba",
  "find": "    | Sport.NBA -> Some \"nba\"\n",
  "replace": "    | Sport.NBA -> None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-nfl-window-is-soccers",
  "file": "src/LiveScore.fs",
  "claim": "an NFL card stays in its window for four hours",
  "find": "    | Sport.NFL -> TimeSpan.FromHours 4.0\n",
  "replace": "    | Sport.NFL -> TimeSpan.FromHours 3.0\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-post-is-not-over",
  "file": "src/LiveFeed.fs",
  "claim": "`post`, the relay's final word for every ESPN sport but NBA, ends a game",
  "find": "        | \"final\"\n        | \"post\" ->\n",
  "replace": "        | \"final\" ->\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-soccer-says-game-over",
  "file": "src/LiveFeed.fs",
  "claim": "a soccer game that is over keeps the approved word Full time",
  "find": "if (sportMeta game.Sport).IsSoccer then FullTime(h, a) else GameOver(h, a)",
  "replace": "GameOver(h, a)",
  "origin": "field-laboratory"
 },
 {
  "id": "other-name-join-flips-sides",
  "file": "src/LiveFeed.fs",
  "claim": "the NHL join is home to home and away to away",
  "find": "| Some h, Some a -> sameTeam game.Home h && sameTeam game.Away a",
  "replace": "| Some h, Some a -> sameTeam game.Home a && sameTeam game.Away h",
  "origin": "field-laboratory"
 },
 {
  "id": "other-name-join-guesses",
  "file": "src/LiveFeed.fs",
  "claim": "two feed games for one card are an error, not a guess",
  "find": "        | _ :: _ :: _ -> LiveUnavailable \"the feed has more than one game for these two clubs\"\n",
  "replace": "        | f :: _ :: _ -> read f\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-no-id-join",
  "file": "src/LiveFeed.fs",
  "claim": "a game is found by its ESPN event id first",
  "find": "        | Some id -> feed |> List.tryFind (fun f -> f.EspnEventId = Some id)\n",
  "replace": "        | Some _ -> None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-note-drops-the-period",
  "file": "src/LiveFeed.fs",
  "claim": "the note names the period beside the clock",
  "find": "        | Some l, Some c -> Some(l + \" \" + c)\n",
  "replace": "        | Some _, Some c -> Some c\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-baseball-has-a-clock",
  "file": "src/LiveFeed.fs",
  "claim": "baseball has no clock: its note is the inning alone",
  "find": "        | Some l, _ when sport = Sport.MLB -> Some l\n",
  "replace": "",
  "origin": "field-laboratory"
 },
 {
  "id": "other-game-over-says-full-time",
  "file": "src/LiveScore.fs",
  "claim": "a game that is over says Game over",
  "find": "    | GameOver _ -> \"Game over\"\n",
  "replace": "    | GameOver _ -> \"Full time\"\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-game-over-is-not-settled",
  "file": "src/LiveScore.fs",
  "claim": "a game the feed says is over is settled and not asked about again",
  "find": "    | FullTime _\n    | GameOver _ -> true\n",
  "replace": "    | FullTime _ -> true\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-id-less-game-accepted",
  "file": "src/LiveFeed.fs",
  "claim": "a feed game with neither an ESPN id nor both club names is refused",
  "find": "        if g.EspnEventId.IsNone && (g.HomeName.IsNone || g.AwayName.IsNone) then\n",
  "replace": "        if false then\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-work-ahead-uses-the-soccer-window",
  "file": "src/LiveScore.fs",
  "claim": "the timer is kept alive for an NBA card for its own window, 3.5 h, not soccer's 3 h (the Suite)",
  "find": "            | Some start -> now <= start + liveWindowFor g.Sport\n",
  "replace": "            | Some start -> now <= start + liveWindowAfterStart\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-window-end-uses-the-soccer-window",
  "file": "src/LiveScore.fs",
  "claim": "a card's window has ended at its own window's end, 3.5 h for NBA, not soccer's 3 h (the Suite)",
  "find": "    | Some start -> now > start + liveWindowFor g.Sport\n",
  "replace": "    | Some start -> now > start + liveWindowAfterStart\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-live-key-missing",
  "file": "src/LiveScore.fs",
  "claim": "AFLW has its own feed key, aflw (the Suite)",
  "find": "    | Sport.AFLW -> Some \"aflw\"\n",
  "replace": "    | Sport.AFLW -> None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-window-is-the-afls",
  "file": "src/LiveScore.fs",
  "claim": "AFLW's window is 3 h, not the AFL's 3.5 h (the Suite)",
  "find": "    | Sport.AFLW -> TimeSpan.FromHours 3.0\n",
  "replace": "    | Sport.AFLW -> TimeSpan.FromHours 3.5\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-label-folded-into-afl",
  "file": "src/Desk.fs",
  "claim": "the label AFLW is its own sport, not the AFL (the Suite: the twin rule is per sport)",
  "find": "    | \"AFLW\" -> Sport.AFLW\n",
  "replace": "    | \"AFLW\" -> Sport.AFL\n",
  "origin": "field-laboratory"
 },
 {
  "id": "aflw-names-the-away-side-first",
  "file": "src/Desk.fs",
  "claim": "AFLW names the home side first, as the AFL does (the Suite)",
  "find": "    | Sport.AFLW -> { Label = \"AFLW\"; Matchup = HomeVersusAway;",
  "replace": "    | Sport.AFLW -> { Label = \"AFLW\"; Matchup = AwayAtHome;",
  "origin": "field-laboratory"
 },
 {
  "id": "other-name-join-either-club",
  "file": "src/LiveFeed.fs",
  "claim": "an id-less game is joined only when BOTH club names match (the Suite)",
  "find": "                    | Some h, Some a -> sameTeam game.Home h && sameTeam game.Away a\n",
  "replace": "                    | Some h, Some a -> sameTeam game.Home h || sameTeam game.Away a\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-period-without-clock-dropped",
  "file": "src/LiveFeed.fs",
  "claim": "a period with no clock is the period alone, not nothing (the Suite)",
  "find": "        | Some l, None -> Some l\n",
  "replace": "        | Some _, None -> None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "other-clock-without-period-dropped",
  "file": "src/LiveFeed.fs",
  "claim": "a clock with no period label is the clock alone, not nothing (the Suite)",
  "find": "        | None, c -> c\n",
  "replace": "        | None, _ -> None\n",
  "origin": "field-laboratory"
 },
 {
  "id": "tonight-feedtext-names-unknown-word",
  "file": "src/LiveSources.fs",
  "claim": "the Live now text names an unseen status word, not only counts it",
  "find": "live endedText unknown (String.concat \", \" words)",
  "replace": "live endedText unknown \"\"",
  "caughtBy": "NAMED",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-finished-is-ended",
  "file": "src/LiveSources.fs",
  "claim": "a soccer row the feed calls finished is Ended, not an unknown",
  "find": "\"finished\" -> Ended",
  "replace": "\"finished\" -> UnknownWord \"finished\"",
  "caughtBy": "finished",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-marginof-sign",
  "file": "src/Stats.fs",
  "claim": "the comeback line reads the size of the gap, whichever side leads",
  "find": "let marginOf ({ Leader = l; Trailer = t }) = l - t",
  "replace": "let marginOf ({ Leader = l; Trailer = t }) = t - l",
  "caughtBy": "comeback line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-colour-order",
  "file": "src/TeamColours.fs",
  "claim": "a club's colours come primary first",
  "find": "if alt = \"\" then [ hex ] else [ hex; alt ]",
  "replace": "if alt = \"\" then [ hex ] else [ alt; hex ]",
  "caughtBy": "PRIMARY FIRST",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lineups-mark-direction",
  "file": "src/Lineups.fs",
  "claim": "a predicted sheet is Unannounced and a confirmed one Announced",
  "find": "    | Sheet(Standing.Predicted, _, _) -> Some Unannounced\n    | Sheet(Standing.Confirmed, _, _) -> Some Announced",
  "replace": "    | Sheet(Standing.Predicted, _, _) -> Some Announced\n    | Sheet(Standing.Confirmed, _, _) -> Some Unannounced",
  "caughtBy": "Unannounced",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-draw-complete-needs-winner",
  "file": "src/Draw.fs",
  "claim": "a scheduled final does not make a draw complete",
  "find": "n.Round = Final && n.WinnerId.IsSome",
  "replace": "n.Round = Final",
  "caughtBy": "scheduled final",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-compass-offset",
  "file": "src/Weather.fs",
  "claim": "the compass rounds to the nearest point",
  "find": "points.[((normalised + 22) / 45) % 8]",
  "replace": "points.[((normalised + 0) / 45) % 8]",
  "caughtBy": "compass",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-issettled-game-over",
  "file": "src/LiveScore.fs",
  "claim": "a game the feed says is over is settled",
  "find": "    | FullTime _\n    | GameOver _ -> true",
  "replace": "    | FullTime _ -> true",
  "caughtBy": "settled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pricetext-home-first-on-away-at-home",
  "file": "src/Scoreboard.fs",
  "claim": "the moneyline pair orders through presentByMatchup rather than always printing home first",
  "find": "    | Some h, Some a ->\n        match presentByMatchup sport h a with",
  "replace": "    | Some h, Some a ->\n        match Contest(h, a) with",
  "caughtBy": "moneyline pair",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lines-pricing-home-first-on-away-at-home",
  "file": "src/Scoreboard.fs",
  "claim": "the spread pricing pair orders through presentByMatchup rather than always printing home first",
  "find": "        | Some _, BothPriced(h, a) ->\n            match presentByMatchup sport h a with",
  "replace": "        | Some _, BothPriced(h, a) ->\n            match Contest(h, a) with",
  "caughtBy": "spread pricing pair",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-winprob-home-first-on-away-at-home",
  "file": "src/Desk.fs",
  "claim": "the two-way win probability line orders through presentByMatchup rather than always printing home first",
  "find": "        match presentByMatchup g.Sport (g.Home, pc (Market.twoWayHome tw)) (g.Away, pc (Market.twoWayAway tw)) with",
  "replace": "        match Contest((g.Home, pc (Market.twoWayHome tw)), (g.Away, pc (Market.twoWayAway tw))) with",
  "caughtBy": "win probability line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-weather-date-gate-allows-past-day",
  "file": "src/Weather.fs",
  "claim": "live Open-Meteo conditions apply only when the slate date equals today",
  "find": "    if slateIso <> \"\" && slateIso = todayIso then CurrentApplies",
  "replace": "    if slateIso <> \"\" then CurrentApplies",
  "caughtBy": "eligibilityFor",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-weather-cache-ignores-stored-readings",
  "file": "src/WeatherView.fs",
  "claim": "partitionCached serves a fresh reading from Weather.Cache across venue aliases",
  "find": "            match tryGet (coordKey v.Where) now cache with",
  "replace": "            match None with",
  "caughtBy": "partitionCached",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-deepcuts-unmodelled-called-non-contest",
  "file": "src/DeepCuts.fs",
  "claim": "DeepCuts reports an unmodelled sport as unmodelled sport, not as a non-contest",
  "find": "    | Some _ when not meta.Modelled -> Error UnmodelledSport",
  "replace": "    | Some _ when not meta.Modelled -> Error NotAContestHere",
  "caughtBy": "unmodelled sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-notstarted-is-unknown",
  "file": "src/LiveSources.fs",
  "claim": "a soccer row the feed calls notstarted is NotStarted, not an unknown",
  "find": "\"notstarted\" -> NotStarted",
  "replace": "\"notstarted\" -> UnknownWord \"notstarted\"",
  "caughtBy": "notstarted",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-mnmt2-local",
  "file": "src/Scout.fs",
  "claim": "MNMT2 is classified as a local outlet in Scout's broadcast registry",
  "find": "      \"MNMT2\" ]",
  "replace": "      ]",
  "caughtBy": "MNMT2",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-query-exact-key-substring",
  "file": "src/Desk.fs",
  "claim": "queryParamFrom matches exact keys rather than substring suffixes",
  "find": "    |> List.tryPick (fun (k, v) -> if k = name && v <> \"\" then Some(decodedQueryValue v) else None)",
  "replace": "    |> List.tryPick (fun (k, v) -> if k.EndsWith name && v <> \"\" then Some(decodedQueryValue v) else None)",
  "caughtBy": "queryParamFrom",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-with-query-clobbers-other-params",
  "file": "src/Desk.fs",
  "claim": "withQueryParam preserves other query parameters when updating one",
  "find": "    let updated =\n        if exists then pairs |> List.map (fun (k, v) -> if k = name then (k, value) else (k, v))\n        else pairs @ [ (name, value) ]",
  "replace": "    let updated = [ (name, value) ]",
  "caughtBy": "withQueryParam",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-without-query-keeps-removed-param",
  "file": "src/Desk.fs",
  "claim": "withoutQueryParam drops the requested query key",
  "find": "    |> List.filter (fun (k, _) -> k <> name)",
  "replace": "    |> List.filter (fun (k, _) -> k = name)",
  "caughtBy": "withoutQueryParam",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-has-sport-always-true",
  "file": "src/Desk.fs",
  "claim": "Desk.hasSport returns false when the slate has no games of that sport",
  "find": "let hasSport (sport: Sport) (games: Game list) : bool =\n    games |> List.exists (fun g -> g.Sport = sport)",
  "replace": "let hasSport (_sport: Sport) (_games: Game list) : bool =\n    true",
  "caughtBy": "Desk.hasSport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pick-error-collapses-to-no-section",
  "file": "src/Pick.fs",
  "claim": "Pick.resolveFetchOutcome reports network failures as PickUnavailable instead of NoPickSection",
  "find": "    | Error why -> PickUnavailable why",
  "replace": "    | Error _ -> NoPickSection",
  "caughtBy": "network error",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pick-bad-json-collapses-to-no-section",
  "file": "src/Pick.fs",
  "claim": "Pick.resolveFetchOutcome reports unreadable JSON as PickUnavailable instead of NoPickSection",
  "find": "        | Error _ ->\n            match decodeBundle body with\n            | Ok outcome -> outcome\n            | Error err -> PickUnavailable(\"unreadable — \" + err)",
  "replace": "        | Error _ ->\n            match decodeBundle body with\n            | Ok outcome -> outcome\n            | Error _ -> NoPickSection",
  "caughtBy": "unreadable JSON",
  "origin": "field-tonight"
 },
 {
  "id": "bc-bundle-covers-itself",
  "file": "src/Broadcast.fs",
  "claim": "holding a service covers that same service",
  "find": "if held = needed then true\n    else",
  "replace": "if held = needed then false\n    else",
  "origin": "field-tonight"
 },
 {
  "id": "bc-peacock-carries-nbc",
  "file": "src/Broadcast.fs",
  "claim": "Peacock carries NBC simulcasts",
  "find": "| Peacock, NBC -> true",
  "replace": "| Peacock, NBC -> false",
  "origin": "field-tonight"
 },
 {
  "id": "bc-sling-has-no-nbc",
  "file": "src/Broadcast.fs",
  "claim": "Sling does not carry NBC (exact carriage rules, no conflation)",
  "find": "| Sling, (ESPN | FS1 | TNT | TBS | USANet) -> true",
  "replace": "| Sling, (ESPN | FS1 | TNT | TBS | USANet | NBC) -> true",
  "origin": "field-tonight"
 },
 {
  "id": "bc-outlet-is-trimmed",
  "file": "src/Broadcast.fs",
  "claim": "an outlet is matched after trimming",
  "find": "    let s = raw.Trim()\n    match Map.tryFind s exactServiceOutlets with",
  "replace": "    let s = raw\n    match Map.tryFind s exactServiceOutlets with",
  "origin": "field-tonight"
 },
 {
  "id": "bc-regional-stays-regional",
  "file": "src/Broadcast.fs",
  "claim": "a listed regional outlet parses as Regional",
  "find": "if Set.contains s regionalOutlets then Regional s",
  "replace": "if Set.contains s regionalOutlets then Unmapped s",
  "origin": "field-tonight"
 },
 {
  "id": "bc-empty-outlets-dropped",
  "file": "src/Broadcast.fs",
  "claim": "empty entries of the streams column are dropped",
  "find": "|> Array.filter (fun s -> s <> \"\")",
  "replace": "|> Array.filter (fun s -> true)",
  "origin": "field-tonight"
 },
 {
  "id": "bc-free-pass-first",
  "file": "src/Broadcast.fs",
  "claim": "a free OTA outlet wins the resolution",
  "find": "match knowns |> List.tryFind (fun s -> (serviceInfo s).IsFreeOTA) with",
  "replace": "match knowns |> List.tryFind (fun s -> not (serviceInfo s).IsFreeOTA) with",
  "origin": "field-tonight"
 },
 {
  "id": "bc-covered-label-names-the-bundle",
  "file": "src/Broadcast.fs",
  "claim": "a bundle-covered outlet reads \"X via Y\", a directly held one just \"X\"",
  "find": "if held = needed then neededInfo.Label\n                    else",
  "replace": "if held <> needed then neededInfo.Label\n                    else",
  "origin": "field-tonight"
 },
 {
  "id": "bc-cheapest-first",
  "file": "src/Broadcast.fs",
  "claim": "the add-on offered for a game is the cheapest known service",
  "find": "| Some usd -> (0, usd)",
  "replace": "| Some usd -> (0, -usd)",
  "origin": "field-tonight"
 },
 {
  "id": "bc-best-add-per-dollar",
  "file": "src/Broadcast.fs",
  "claim": "the best service to add ranks by games covered PER dollar",
  "find": "(float r.GamesCovered / r.MonthlyUsd, r.GamesCovered, -r.MonthlyUsd)",
  "replace": "(float r.GamesCovered * r.MonthlyUsd, r.GamesCovered, -r.MonthlyUsd)",
  "origin": "field-tonight"
 },
 {
  "id": "bc-total-counts-broadcast-games",
  "file": "src/Broadcast.fs",
  "claim": "the total counts games with a broadcast, not all games",
  "find": "TotalWithBroadcast = List.length resolved }",
  "replace": "TotalWithBroadcast = List.length games }",
  "origin": "field-tonight"
 },
 {
  "id": "bc-stored-key-trimmed",
  "file": "src/Broadcast.fs",
  "claim": "a stored service token is matched after trimming",
  "find": "Array.choose (fun tok -> Map.tryFind (tok.Trim()) serviceByKey)",
  "replace": "Array.choose (fun tok -> Map.tryFind tok serviceByKey)",
  "origin": "field-tonight"
 },
 {
  "id": "cal-nfl-block-is-longer",
  "file": "src/Calendar.fs",
  "claim": "a football block is 210 minutes",
  "find": "| Sport.NFL | Sport.CFB | Sport.CFL | Sport.UFL -> 210",
  "replace": "| Sport.NFL | Sport.CFB | Sport.CFL | Sport.UFL -> 150",
  "origin": "field-tonight"
 },
 {
  "id": "cal-soccer-block",
  "file": "src/Calendar.fs",
  "claim": "a soccer block is 120 minutes",
  "find": "if (sportMeta sport).IsSoccer then 120",
  "replace": "if (sportMeta sport).IsSoccer then 150",
  "origin": "field-tonight"
 },
 {
  "id": "cal-comma-escaped",
  "file": "src/Calendar.fs",
  "claim": "a comma in a TEXT value is escaped",
  "find": ".Replace(\",\", \"\\\\,\")",
  "replace": ".Replace(\",\", \",\")",
  "origin": "field-tonight"
 },
 {
  "id": "cal-backslash-escaped",
  "file": "src/Calendar.fs",
  "claim": "a backslash in a TEXT value is escaped",
  "find": ".Replace(\"\\\\\", \"\\\\\\\\\")",
  "replace": ".Replace(\"\\\\\", \"\\\\\")",
  "origin": "field-tonight"
 },
 {
  "id": "cal-fold-at-75",
  "file": "src/Calendar.fs",
  "claim": "a line of exactly 75 characters is not folded",
  "find": "if line.Length <= 75 then line",
  "replace": "if line.Length <= 76 then line",
  "origin": "field-tonight"
 },
 {
  "id": "cal-fold-continuation-space",
  "file": "src/Calendar.fs",
  "claim": "a folded continuation line begins with one space",
  "find": "sb.Append(\"\\r\\n \").Append(",
  "replace": "sb.Append(\"\\r\\n\").Append(",
  "origin": "field-tonight"
 },
 {
  "id": "cal-fold-continuation-length",
  "file": "src/Calendar.fs",
  "claim": "a continuation line carries 74 characters plus its space",
  "find": "let len = min 74 (line.Length - pos)",
  "replace": "let len = min 75 (line.Length - pos)",
  "origin": "field-tonight"
 },
 {
  "id": "cal-no-start-no-file",
  "file": "src/Calendar.fs",
  "claim": "a game with no parsed kickoff yields no calendar event (nothing is fabricated)",
  "find": "    | None -> None\n    | Some start ->\n        let finish",
  "replace": "    | None -> Some [ \"BEGIN:VCALENDAR\" ]\n    | Some start ->\n        let finish",
  "origin": "field-tonight"
 },
 {
  "id": "cal-end-is-not-start",
  "file": "src/Calendar.fs",
  "claim": "DTEND is the start plus the sport block",
  "find": "yield sprintf \"DTEND:%s\" (fmtUtc finish)",
  "replace": "yield sprintf \"DTEND:%s\" (fmtUtc start)",
  "origin": "field-tonight"
 },
 {
  "id": "cal-final-crlf",
  "file": "src/Calendar.fs",
  "claim": "the calendar ends with a CRLF",
  "find": "|> fun body -> body + \"\\r\\n\"",
  "replace": "|> fun body -> body",
  "origin": "field-tonight"
 },
 {
  "id": "cal-blank-venue-no-location",
  "file": "src/Calendar.fs",
  "claim": "a blank venue produces no LOCATION line",
  "find": "| Some v when v.Trim() <> \"\" ->",
  "replace": "| Some v ->",
  "origin": "field-tonight"
 },
 {
  "id": "cal-uid-from-game-id",
  "file": "src/Calendar.fs",
  "claim": "the UID comes from the game id",
  "find": "let uid = sprintf \"%s@field-tonight\" (slugify g.Id)",
  "replace": "let uid = sprintf \"%s@field-tonight\" (slugify g.Home)",
  "origin": "field-tonight"
 },
 {
  "id": "db-late-capture-no-story",
  "file": "src/Debrief.fs",
  "claim": "an opening captured late tells no odds story",
  "find": "| Decoded o, Some hs, Some as_ when not (openingCapturedLate o) ->",
  "replace": "| Decoded o, Some hs, Some as_ ->",
  "origin": "field-tonight"
 },
 {
  "id": "db-favourite-is-lower-moneyline",
  "file": "src/Debrief.fs",
  "claim": "the favourite is the side with the lower moneyline",
  "find": "let homeFav = hml < aml",
  "replace": "let homeFav = hml > aml",
  "origin": "field-tonight"
 },
 {
  "id": "db-upset-is-the-underdog-winning",
  "file": "src/Debrief.fs",
  "claim": "an upset is the underdog winning",
  "find": "if not favWon then Upset",
  "replace": "if favWon then Upset",
  "origin": "field-tonight"
 },
 {
  "id": "db-sweat-margin",
  "file": "src/Debrief.fs",
  "claim": "a favourite win by one point or less is a sweat",
  "find": "elif margin <= 1 || g.Overtime = WentToOvertime then Sweat",
  "replace": "elif margin <= 2 || g.Overtime = WentToOvertime then Sweat",
  "origin": "field-tonight"
 },
 {
  "id": "db-sweat-overtime",
  "file": "src/Debrief.fs",
  "claim": "a favourite win in overtime is a sweat",
  "find": "elif margin <= 1 || g.Overtime = WentToOvertime then Sweat",
  "replace": "elif margin <= 1 || false then Sweat",
  "origin": "field-tonight"
 },
 {
  "id": "db-draw-is-draw",
  "file": "src/Debrief.fs",
  "claim": "level scores are a draw",
  "find": "if hs = as_ then Draw",
  "replace": "if hs = as_ then Chalk",
  "origin": "field-tonight"
 },
 {
  "id": "db-movement-direction",
  "file": "src/Debrief.fs",
  "claim": "a line that shortened for the home side moved toward home",
  "find": "Shifted(oh, ch, deltaPts, float shift > 0.0)",
  "replace": "Shifted(oh, ch, deltaPts, float shift < 0.0)",
  "origin": "field-tonight"
 },
 {
  "id": "db-movement-points",
  "file": "src/Debrief.fs",
  "claim": "the shift is reported in percentage points",
  "find": "let deltaPts = abs (float shift * 100.0)",
  "replace": "let deltaPts = abs (float shift * 10.0)",
  "origin": "field-tonight"
 },
 {
  "id": "db-american-plus",
  "file": "src/Debrief.fs",
  "claim": "a positive moneyline prints with a plus sign",
  "find": "if n > 0 then sprintf \"+%d\" n else string n",
  "replace": "if n > 0 then sprintf \"%d\" n else string n",
  "origin": "field-tonight"
 },
 {
  "id": "db-late-capture-finite",
  "file": "src/Debrief.fs",
  "claim": "a non-finite lateness is not a late capture",
  "find": "| Some n when not (Double.IsNaN n) && not (Double.IsInfinity n) -> true",
  "replace": "| Some n -> true",
  "origin": "field-tonight"
 },
 {
  "id": "db-high-tension-needs-a-minute",
  "file": "src/Debrief.fs",
  "claim": "high-tension minutes are shown only from one minute",
  "find": "if m >= 1 then Some m else None",
  "replace": "if m >= 0 then Some m else None",
  "origin": "field-tonight"
 },
 {
  "id": "db-hidden-movement-layer",
  "file": "src/Debrief.fs",
  "claim": "a movement with no text is not a layer",
  "find": "if (movementText mv).IsSome then",
  "replace": "if true then",
  "origin": "field-tonight"
 },
 {
  "id": "at-soon-window",
  "file": "src/Attention.fs",
  "claim": "the Coming Up window is 90 minutes",
  "find": "let SOON_WINDOW_MINUTES = 90.0",
  "replace": "let SOON_WINDOW_MINUTES = 60.0",
  "origin": "field-tonight"
 },
 {
  "id": "at-nba-close-margin",
  "file": "src/Attention.fs",
  "claim": "a close NBA game is within 5 in Q4 or overtime",
  "find": "margin <= 5 && (upper.StartsWith \"Q4\"",
  "replace": "margin <= 6 && (upper.StartsWith \"Q4\"",
  "origin": "field-tonight"
 },
 {
  "id": "at-nfl-close-margin",
  "file": "src/Attention.fs",
  "claim": "a close football game is within 8",
  "find": "margin <= 8 && (upper.StartsWith \"Q4\"",
  "replace": "margin <= 9 && (upper.StartsWith \"Q4\"",
  "origin": "field-tonight"
 },
 {
  "id": "at-nhl-close-margin",
  "file": "src/Attention.fs",
  "claim": "a close NHL game is within 1 in the third or overtime",
  "find": "margin <= 1 && (upper.StartsWith \"P3\"",
  "replace": "margin <= 2 && (upper.StartsWith \"P3\"",
  "origin": "field-tonight"
 },
 {
  "id": "at-soccer-late-minute",
  "file": "src/Attention.fs",
  "claim": "a close soccer game is late from the 75th minute",
  "find": "| Some minute -> minute >= 75",
  "replace": "| Some minute -> minute >= 70",
  "origin": "field-tonight"
 },
 {
  "id": "at-soccer-close-margin",
  "file": "src/Attention.fs",
  "claim": "a close soccer game is within one goal",
  "find": "if margin > 1 then false",
  "replace": "if margin > 2 then false",
  "origin": "field-tonight"
 },
 {
  "id": "at-mlb-late-inning",
  "file": "src/Attention.fs",
  "claim": "a close baseball game is late from the 8th inning",
  "find": "| Some inn -> inn >= 8",
  "replace": "| Some inn -> inn >= 7",
  "origin": "field-tonight"
 },
 {
  "id": "at-mlb-close-margin",
  "file": "src/Attention.fs",
  "claim": "a close baseball game is within 2 runs",
  "find": "if margin > 2 then false\n                else\n                    match parseInning clk with",
  "replace": "if margin > 3 then false\n                else\n                    match parseInning clk with",
  "origin": "field-tonight"
 },
 {
  "id": "at-overtime-clock-words",
  "file": "src/Attention.fs",
  "claim": "ET (extra time) and SO (shootout) clocks are overtime",
  "find": "|| u = \"ET\" || u.StartsWith \"ET \" || u = \"SO\" || u.StartsWith \"SO \"",
  "replace": "|| u = \"SO\" || u.StartsWith \"SO \"",
  "origin": "field-tonight"
 },
 {
  "id": "at-added-time-plus",
  "file": "src/Attention.fs",
  "claim": "a soccer clock with a plus is added time",
  "find": "(clkOpt |> Option.exists (fun c -> c.Contains \"+\"))",
  "replace": "(clkOpt |> Option.exists (fun c -> c.Contains \"-\"))",
  "origin": "field-tonight"
 },
 {
  "id": "at-game-seven-tag",
  "file": "src/Attention.fs",
  "claim": "a game-7 tag is an elimination",
  "find": "l = \"game 7\" ||",
  "replace": "l = \"game 8\" ||",
  "origin": "field-tonight"
 },
 {
  "id": "at-fire-most-conditions-first",
  "file": "src/Attention.fs",
  "claim": "the game with the most named conditions leads the banner",
  "find": "(-(List.length conds),",
  "replace": "((List.length conds),",
  "origin": "field-tonight"
 },
 {
  "id": "at-scheduled-must-be-future",
  "file": "src/Attention.fs",
  "claim": "a game starting this instant is not future",
  "find": "| Scheduled, Some st when st > now ->",
  "replace": "| Scheduled, Some st when st >= now ->",
  "origin": "field-tonight"
 },
 {
  "id": "at-coming-up-boundary",
  "file": "src/Attention.fs",
  "claim": "a game exactly at the window edge is in Coming Up",
  "find": "if mins <= SOON_WINDOW_MINUTES then",
  "replace": "if mins < SOON_WINDOW_MINUTES then",
  "origin": "field-tonight"
 },
 {
  "id": "at-minutes-round-up",
  "file": "src/Attention.fs",
  "claim": "minutes until a game round up",
  "find": "Some(g, max 1 (int (Math.Ceiling mins)))",
  "replace": "Some(g, max 1 (int mins))",
  "origin": "field-tonight"
 },
 {
  "id": "ed-stayup-evening-start",
  "file": "src/Editorial.fs",
  "claim": "Stay Up opens at 19:00 ET",
  "find": "if etHour < PRIME_START_ET_HOUR && etHour >= 4 then None",
  "replace": "if etHour < 18 && etHour >= 4 then None",
  "origin": "field-tonight"
 },
 {
  "id": "ed-stayup-morning-end",
  "file": "src/Editorial.fs",
  "claim": "Stay Up closes at 04:00 ET",
  "find": "if etHour < PRIME_START_ET_HOUR && etHour >= 4 then None",
  "replace": "if etHour < PRIME_START_ET_HOUR && etHour >= 5 then None",
  "origin": "field-tonight"
 },
 {
  "id": "ed-coin-flip-window",
  "file": "src/Editorial.fs",
  "claim": "a scheduled coin-flip game counts within 3 hours of its start",
  "find": "(st - nowUtc).TotalHours <= 3.0",
  "replace": "(st - nowUtc).TotalHours <= 4.0",
  "origin": "field-tonight"
 },
 {
  "id": "ed-skim-high",
  "file": "src/Editorial.fs",
  "claim": "three live games make the slate high urgency",
  "find": "if playoffCount > 0 || liveCount >= 3 then High",
  "replace": "if playoffCount > 0 || liveCount >= 4 then High",
  "origin": "field-tonight"
 },
 {
  "id": "ed-skim-moderate",
  "file": "src/Editorial.fs",
  "claim": "six games make the slate moderate urgency",
  "find": "elif liveCount > 0 || total >= 6 then Moderate",
  "replace": "elif liveCount > 0 || total >= 7 then Moderate",
  "origin": "field-tonight"
 },
 {
  "id": "ed-skim-one-sport",
  "file": "src/Editorial.fs",
  "claim": "a one-sport slate names the sport",
  "find": "if sportCount = 1 then",
  "replace": "if sportCount <= 2 then",
  "origin": "field-tonight"
 },
 {
  "id": "ed-first-leg-is-stakes",
  "file": "src/Editorial.fs",
  "claim": "a first-leg game counts as cup stakes",
  "find": "|| hay.Contains \"1st leg\"",
  "replace": "|| hay.Contains \"1st leg!\"",
  "origin": "field-tonight"
 },
 {
  "id": "ed-second-leg-label",
  "file": "src/Editorial.fs",
  "claim": "a second-leg game is labelled 2nd Leg",
  "find": "if combined.Contains \"2nd leg\" then Some \"2nd Leg\"",
  "replace": "if combined.Contains \"2nd leg\" then Some \"1st Leg\"",
  "origin": "field-tonight"
 },
 {
  "id": "ed-finalized-is-not-a-final",
  "file": "src/Editorial.fs",
  "claim": "\"finalized\" in a note is not a final",
  "find": "elif combined.Contains \"final\" && not (combined.Contains \"finalized\") then Some \"Final\"",
  "replace": "elif combined.Contains \"final\" then Some \"Final\"",
  "origin": "field-tonight"
 },
 {
  "id": "ed-aggregate-cut",
  "file": "src/Editorial.fs",
  "claim": "an aggregate note is cut at the next separator",
  "find": "let cut = slice.IndexOfAny([| '·'; '|'; ';' |])",
  "replace": "let cut = slice.IndexOfAny([| '|'; ';' |])",
  "origin": "field-tonight"
 },
 {
  "id": "ed-aggregate-case",
  "file": "src/Editorial.fs",
  "claim": "the aggregate marker is found in any case",
  "find": "note.IndexOf(\"Agg:\", StringComparison.OrdinalIgnoreCase)",
  "replace": "note.IndexOf(\"Agg:\", StringComparison.Ordinal)",
  "origin": "field-tonight"
 },
 {
  "id": "ed-all-final-label",
  "file": "src/Editorial.fs",
  "claim": "all games final reads NO",
  "find": "Some { Verdict = StayUpNo; VerdictLabel = \"NO\"; Reason = \"All games are final. Get some sleep.\" }",
  "replace": "Some { Verdict = StayUpNo; VerdictLabel = \"MAYBE\"; Reason = \"All games are final. Get some sleep.\" }",
  "origin": "field-tonight"
 },
 {
  "id": "ms-season-edge",
  "file": "src/Milestones.fs",
  "claim": "a season total counts from 95% of the next threshold",
  "find": "let SEASON_PERMILLE = 950",
  "replace": "let SEASON_PERMILLE = 900",
  "origin": "field-tonight"
 },
 {
  "id": "ms-career-edge",
  "file": "src/Milestones.fs",
  "claim": "a career total counts from 98.5% of the next threshold",
  "find": "let CAREER_PERMILLE = 985",
  "replace": "let CAREER_PERMILLE = 950",
  "origin": "field-tonight"
 },
 {
  "id": "ms-career-assist-cap",
  "file": "src/Milestones.fs",
  "claim": "a career assist milestone must be within 18 assists",
  "find": "    | Assists -> 18",
  "replace": "    | Assists -> 40",
  "origin": "field-tonight"
 },
 {
  "id": "ms-career-points-cap",
  "file": "src/Milestones.fs",
  "claim": "a career points milestone must be within 60 points",
  "find": "    | Points -> 60",
  "replace": "    | Points -> 120",
  "origin": "field-tonight"
 },
 {
  "id": "ms-career-rebound-cap",
  "file": "src/Milestones.fs",
  "claim": "a career rebound milestone must be within 22 rebounds",
  "find": "    | Rebounds -> 22",
  "replace": "    | Rebounds -> 60",
  "origin": "field-tonight"
 },
 {
  "id": "ms-edge-is-inclusive",
  "file": "src/Milestones.fs",
  "claim": "a total exactly on the edge counts",
  "find": "if total * 1000 >= next * permille then Some(next, next - total) else None",
  "replace": "if total * 1000 > next * permille then Some(next, next - total) else None",
  "origin": "field-tonight"
 },
 {
  "id": "ms-no-rows-is-an-error",
  "file": "src/Milestones.fs",
  "claim": "an answer with no rows is an error, not an empty list",
  "find": "if List.isEmpty rs.Rows then Error \"the feed answered with no rows\" else Ok rs",
  "replace": "Ok rs",
  "origin": "field-tonight"
 },
 {
  "id": "ms-empty-join-is-an-error",
  "file": "src/Milestones.fs",
  "claim": "a join that matches nobody is an error",
  "find": "        if List.isEmpty joined then\n            Error \"no season player matched a career row on PLAYER_ID\"",
  "replace": "        if false then\n            Error \"no season player matched a career row on PLAYER_ID\"",
  "origin": "field-tonight"
 },
 {
  "id": "ms-team-matches-the-end",
  "file": "src/Milestones.fs",
  "claim": "a team name matches by the whole nickname at its end",
  "find": "n = k || n.EndsWith(\" \" + k)",
  "replace": "n = k || n.EndsWith k",
  "origin": "field-tonight"
 },
 {
  "id": "ms-october-starts-the-season",
  "file": "src/Milestones.fs",
  "claim": "October starts the new NBA season",
  "find": "let start = if month >= 10 then year else year - 1",
  "replace": "let start = if month >= 11 then year else year - 1",
  "origin": "field-tonight"
 },
 {
  "id": "ms-career-speaks-first",
  "file": "src/Milestones.fs",
  "claim": "a career milestone speaks before a season one",
  "find": "(match m.Scope with CareerTotal -> 0 | SeasonTotal -> 1), m.Gap, m.Player",
  "replace": "(match m.Scope with CareerTotal -> 1 | SeasonTotal -> 0), m.Gap, m.Player",
  "origin": "field-tonight"
 },
 {
  "id": "ms-season-sentence",
  "file": "src/Milestones.fs",
  "claim": "a season sentence says this season",
  "find": "from %s %s this season (NBA.com)",
  "replace": "from %s %s (NBA.com)",
  "origin": "field-tonight"
 },
 {
  "id": "ms-away-team-counts",
  "file": "src/Milestones.fs",
  "claim": "the away team's players count too",
  "find": "ms |> List.filter (fun m -> teamMatches m.Team home || teamMatches m.Team away)",
  "replace": "ms |> List.filter (fun m -> teamMatches m.Team home)",
  "origin": "field-tonight"
 },
 {
  "id": "ms-join-on-player-id",
  "file": "src/Milestones.fs",
  "claim": "career rows join season rows on PLAYER_ID",
  "find": "let careerById =\n            career.Rows\n            |> List.choose (fun r -> numAt r c.[\"PLAYER_ID\"] |> Option.map (fun id -> id, r))",
  "replace": "let careerById =\n            career.Rows\n            |> List.choose (fun r -> numAt r c.[\"PLAYER_ID\"] |> Option.map (fun id -> id + 1, r))",
  "origin": "field-tonight"
 },
 {
  "id": "gate-b-nba-only",
  "file": "src/Scout.fs",
  "claim": "Gate B asks about NBA games only",
  "find": "    if game.Sport <> Sport.NBA then",
  "replace": "    if false then",
  "origin": "field-tonight"
 },
 {
  "id": "gate-b-failed-scope-is-not-a-no",
  "file": "src/Scout.fs",
  "claim": "a scope that could not be read is not a no",
  "find": "                | Milestones.Loaded _, Milestones.Loaded _ ->\n                    { Name = name; Answer = DoesNotQualify \"no player of either team",
  "replace": "                | _ ->\n                    { Name = name; Answer = DoesNotQualify \"no player of either team",
  "origin": "field-tonight"
 },
 {
  "id": "gate-b-reads-both-scopes",
  "file": "src/Scout.fs",
  "claim": "Gate B reads the career scope as well as the season",
  "find": "                [ for part in [ season; career ] do",
  "replace": "                [ for part in [ season ] do",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-is-the-field-zone-not-utc",
  "file": "src/FieldDay.fs",
  "claim": "a FIELD day is the New York day: a late-evening UTC instant belongs to the day before",
  "find": "timeZone: 'America/New_York',",
  "replace": "timeZone: 'UTC',",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-names-the-zone-not-an-offset",
  "file": "src/FieldDay.fs",
  "claim": "the zone is named, so the same wall-clock hour is a different UTC hour in summer and in winter",
  "find": "timeZone: 'America/New_York',",
  "replace": "timeZone: 'Etc/GMT+5',",
  "caughtBy": "FieldDay.at follows daylight saving",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-reads-the-instant-it-is-given",
  "file": "src/FieldDay.fs",
  "claim": "at is a function of the instant it is given, not of the clock",
  "find": ".formatToParts(new Date($0));",
  "replace": ".formatToParts(new Date());",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-orders-year-month-day",
  "file": "src/FieldDay.fs",
  "claim": "a day is written year, month, day",
  "find": "${g('year')}-${g('month')}-${g('day')}",
  "replace": "${g('year')}-${g('day')}-${g('month')}",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-today-is-the-day-of-now",
  "file": "src/FieldDay.fs",
  "claim": "today is the FIELD day of the instant it is called",
  "find": "let today () : FieldDay = at DateTimeOffset.UtcNow",
  "replace": "let today () : FieldDay = at (DateTimeOffset.Parse \"2000-01-01T00:00:00Z\")",
  "caughtBy": "FieldDay.today",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-is-ten-characters",
  "file": "src/FieldDay.fs",
  "claim": "a string with anything after the day is not a day",
  "find": "iso.Length = 10",
  "replace": "iso.Length >= 10",
  "caughtBy": "FieldDay.ofIso refuses",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-year-separator-is-a-hyphen",
  "file": "src/FieldDay.fs",
  "claim": "the year is followed by a hyphen",
  "find": "iso.[4] = '-'",
  "replace": "iso.Length > 4",
  "caughtBy": "FieldDay.ofIso refuses",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-month-separator-is-a-hyphen",
  "file": "src/FieldDay.fs",
  "claim": "the month is followed by a hyphen",
  "find": "iso.[7] = '-'",
  "replace": "iso.Length > 7",
  "caughtBy": "FieldDay.ofIso refuses",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-checks-the-calendar",
  "file": "src/FieldDay.fs",
  "claim": "a date that does not exist (February 30) is not a day",
  "find": "if dt.Year = y && dt.Month = m && dt.Day = d then Some(FieldDay iso) else None",
  "replace": "Some(FieldDay iso)",
  "caughtBy": "FieldDay.ofIso accepts valid calendar dates",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-shift-direction",
  "file": "src/FieldDay.fs",
  "claim": "shifting by +1 is the next day",
  "find": ".AddDays(float days)",
  "replace": ".AddDays(float (-days))",
  "caughtBy": "FieldDay.shift",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-shift-pads-month-and-day",
  "file": "src/FieldDay.fs",
  "claim": "a shifted day keeps two-digit months and days",
  "find": "sprintf \"%04d-%02d-%02d\" shifted.Year shifted.Month shifted.Day",
  "replace": "sprintf \"%04d-%d-%d\" shifted.Year shifted.Month shifted.Day",
  "caughtBy": "FieldDay.shift",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-shift-orders-month-and-day",
  "file": "src/FieldDay.fs",
  "claim": "a shifted day is written year, month, day",
  "find": "shifted.Year shifted.Month shifted.Day",
  "replace": "shifted.Year shifted.Day shifted.Month",
  "caughtBy": "FieldDay.shift",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-isbefore-is-strict",
  "file": "src/FieldDay.fs",
  "claim": "a day is not before itself",
  "find": "let isBefore (FieldDay a) (FieldDay b) : bool = a < b",
  "replace": "let isBefore (FieldDay a) (FieldDay b) : bool = a <= b",
  "caughtBy": "FieldDay.isBefore",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-isbefore-direction",
  "file": "src/FieldDay.fs",
  "claim": "the earlier day is before the later one",
  "find": "let isBefore (FieldDay a) (FieldDay b) : bool = a < b",
  "replace": "let isBefore (FieldDay a) (FieldDay b) : bool = a > b",
  "caughtBy": "FieldDay.isBefore",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-commit-needs-the-active-epoch",
  "file": "src/Epoch.fs",
  "claim": "an epoch id that is not the active one cannot commit",
  "find": "    if epochId = g.CurrentId && not (Set.contains epochId g.Disposed) then",
  "replace": "    if not (Set.contains epochId g.Disposed) then",
  "caughtBy": "EpochGuard commits only",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-commit-refuses-a-disposed-epoch",
  "file": "src/Epoch.fs",
  "claim": "the active epoch cannot commit once it has been disposed",
  "find": "    if epochId = g.CurrentId && not (Set.contains epochId g.Disposed) then",
  "replace": "    if epochId = g.CurrentId then",
  "caughtBy": "EpochGuard commits only",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-commit-accepts-any-epoch",
  "file": "src/Epoch.fs",
  "claim": "a stale epoch cannot commit",
  "find": "    if epochId = g.CurrentId && not (Set.contains epochId g.Disposed) then",
  "replace": "    if true then",
  "caughtBy": "EpochGuard",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-next-records-the-previous-as-disposed",
  "file": "src/Epoch.fs",
  "claim": "opening an epoch marks the previous one disposed",
  "find": "        if g.CurrentId > 0 then Set.add g.CurrentId g.Disposed\n        else g.Disposed",
  "replace": "        g.Disposed",
  "caughtBy": "EpochGuard.nextGuard",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-next-opens-a-new-id",
  "file": "src/Epoch.fs",
  "claim": "opening an epoch gives it an id the previous one did not have",
  "find": "    let nextId = g.CurrentId + 1",
  "replace": "    let nextId = g.CurrentId",
  "caughtBy": "EpochGuard",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-dispose-records-the-id",
  "file": "src/Epoch.fs",
  "claim": "disposing an epoch id records it",
  "find": "    { g with Disposed = Set.add epochId g.Disposed }",
  "replace": "    g",
  "caughtBy": "EpochGuard commits only",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-commit-applies-the-update",
  "file": "src/Epoch.fs",
  "claim": "a commit by the active epoch changes the state",
  "find": "        { g with State = update g.State }",
  "replace": "        g",
  "caughtBy": "EpochGuard",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-dispose-runs-cleanups-last-in-first-out",
  "file": "src/Epoch.fs",
  "claim": "disposing an epoch runs its cleanups in reverse order of registration",
  "find": "        for i = e.Cleanups.Count - 1 downto 0 do\n            e.Cleanups.[i] ()",
  "replace": "        for i = 0 to e.Cleanups.Count - 1 do\n            e.Cleanups.[i] ()",
  "caughtBy": "Epoch.dispose runs",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-dispose-runs-the-cleanups",
  "file": "src/Epoch.fs",
  "claim": "disposing an epoch runs every registered cleanup",
  "find": "            e.Cleanups.[i] ()",
  "replace": "            ignore i",
  "caughtBy": "Epoch.dispose runs",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-dispose-aborts-the-controller",
  "file": "src/Epoch.fs",
  "claim": "disposing an epoch aborts its signal",
  "find": "        abortController e.Controller",
  "replace": "        ()",
  "caughtBy": "Epoch.dispose marks",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-dispose-marks-the-epoch-disposed",
  "file": "src/Epoch.fs",
  "claim": "a disposed epoch says so",
  "find": "        e.DisposedRef.Value <- true",
  "replace": "        ()",
  "caughtBy": "Epoch.dispose marks",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-dispose-runs-the-cleanups-once",
  "file": "src/Epoch.fs",
  "claim": "disposing an epoch twice runs each cleanup once",
  "find": "    if not e.DisposedRef.Value then\n        e.DisposedRef.Value <- true\n        abortController e.Controller\n        for i = e.Cleanups.Count - 1 downto 0 do\n            e.Cleanups.[i] ()\n        e.Cleanups.Clear ()",
  "replace": "    if true then\n        e.DisposedRef.Value <- true\n        abortController e.Controller\n        for i = e.Cleanups.Count - 1 downto 0 do\n            e.Cleanups.[i] ()",
  "caughtBy": "Epoch.dispose runs",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-ondispose-after-dispose-runs-at-once",
  "file": "src/Epoch.fs",
  "claim": "a cleanup registered on a disposed epoch runs immediately",
  "find": "        cleanup ()\n    else\n        e.Cleanups.Add cleanup",
  "replace": "        ()\n    else\n        e.Cleanups.Add cleanup",
  "caughtBy": "Epoch.onDispose",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-ondispose-registers-the-cleanup",
  "file": "src/Epoch.fs",
  "claim": "a cleanup registered on a live epoch is kept for its disposal",
  "find": "        e.Cleanups.Add cleanup",
  "replace": "        ()",
  "caughtBy": "Epoch.dispose runs",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-commit-skips-a-disposed-epoch",
  "file": "src/Epoch.fs",
  "claim": "a disposed epoch commits nothing",
  "find": "    if not e.DisposedRef.Value then action ()",
  "replace": "    action ()",
  "caughtBy": "Epoch.dispose marks",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-signal-is-the-epochs-own",
  "file": "src/Epoch.fs",
  "claim": "the signal of an epoch aborts when that epoch is disposed",
  "find": "AbortSignal.any([$0.signal, AbortSignal.timeout($1)])",
  "replace": "AbortSignal.any([new AbortController().signal, AbortSignal.timeout($1)])",
  "caughtBy": "Epoch.dispose marks",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-isdisposed-reads-the-flag",
  "file": "src/Epoch.fs",
  "claim": "isDisposed reports whether the epoch was disposed",
  "find": "let isDisposed (e: Epoch) : bool = e.DisposedRef.Value",
  "replace": "let isDisposed (e: Epoch) : bool = false",
  "caughtBy": "Epoch.dispose marks",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-age-is-subtracted",
  "file": "src/Freshness.fs",
  "claim": "the source time is the Date header minus the Age header",
  "find": "Some(dt.AddSeconds(-ageSecs))",
  "replace": "Some(dt.AddSeconds(ageSecs))",
  "caughtBy": "Freshness.sourceTimeFromHeaders",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-negative-age-is-ignored",
  "file": "src/Freshness.fs",
  "claim": "a negative Age header does not move the source time",
  "find": "if okAge && secs >= 0.0 then secs else 0.0",
  "replace": "if okAge then secs else 0.0",
  "caughtBy": "Freshness.sourceTimeFromHeaders",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-unparseable-date-is-none",
  "file": "src/Freshness.fs",
  "claim": "a Date header that does not parse gives no source time",
  "find": "        if not ok then\n            None",
  "replace": "        if false then\n            None",
  "caughtBy": "Freshness.sourceTimeFromHeaders",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-missing-date-is-none",
  "file": "src/Freshness.fs",
  "claim": "no Date header gives no source time",
  "find": "    match dateHeader with\n    | None -> None",
  "replace": "    match dateHeader with\n    | None -> Some(DateTimeOffset.Parse \"2000-01-01T00:00:00Z\")",
  "caughtBy": "Freshness.sourceTimeFromHeaders",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-effective-time-prefers-the-source",
  "file": "src/Freshness.fs",
  "claim": "a reading is as old as its source says, not as old as its arrival",
  "find": "    s.SourceTime |> Option.defaultValue s.ReceivedAt",
  "replace": "    s.ReceivedAt",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-effective-time-falls-back-to-receipt",
  "file": "src/Freshness.fs",
  "claim": "with no source time a reading is as old as its arrival",
  "find": "Option.defaultValue s.ReceivedAt",
  "replace": "Option.defaultValue (DateTimeOffset.Parse \"2000-01-01T00:00:00Z\")",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-age-is-never-negative",
  "file": "src/Freshness.fs",
  "claim": "a source time ahead of the clock reads as age zero",
  "find": "    if diff < TimeSpan.Zero then TimeSpan.Zero else diff",
  "replace": "    diff",
  "caughtBy": "Freshness.ageAt",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-stale-boundary-is-inclusive",
  "file": "src/Freshness.fs",
  "claim": "a reading exactly as old as the stale threshold is stale",
  "find": "    if age >= staleAfter then Stale age",
  "replace": "    if age > staleAfter then Stale age",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-aging-boundary-is-inclusive",
  "file": "src/Freshness.fs",
  "claim": "a reading exactly as old as the aging threshold is aging",
  "find": "    elif age >= agingAfter then Aging age",
  "replace": "    elif age > agingAfter then Aging age",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-aging-is-not-fresh",
  "file": "src/Freshness.fs",
  "claim": "a reading between the thresholds is aging",
  "find": "    elif age >= agingAfter then Aging age",
  "replace": "    elif age >= agingAfter then Fresh",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-stamp-keeps-the-etag",
  "file": "src/Freshness.fs",
  "claim": "a stamped reading keeps the ETag it was given",
  "find": "      ETag = etag }",
  "replace": "      ETag = None }",
  "caughtBy": "Freshness.stamp",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-stamp-keeps-the-source-time",
  "file": "src/Freshness.fs",
  "claim": "a stamped reading keeps the source time it was given",
  "find": "    { Value = value\n      SourceTime = sourceTime",
  "replace": "    { Value = value\n      SourceTime = None",
  "caughtBy": "Freshness.stamp",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-stamp-keeps-the-receipt-time",
  "file": "src/Freshness.fs",
  "claim": "a stamped reading keeps the receipt time it was given",
  "find": "      ReceivedAt = receivedAt\n      ETag = etag }",
  "replace": "      ReceivedAt = DateTimeOffset.Parse \"2000-01-01T00:00:00Z\"\n      ETag = etag }",
  "caughtBy": "Freshness.stamp",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-unavailable-ranks-with-no-reading",
  "file": "src/LiveScore.fs",
  "claim": "a feed failure is no higher than no reading",
  "find": "    | LiveUnavailable _ -> 0",
  "replace": "    | LiveUnavailable _ -> 1",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-no-reading-ranks-lowest",
  "file": "src/LiveScore.fs",
  "claim": "no reading is the lowest rank",
  "find": "    | NoReading -> 0",
  "replace": "    | NoReading -> 1",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-half-time-outranks-live",
  "file": "src/LiveScore.fs",
  "claim": "half time ranks above a live clock",
  "find": "    | HalfTime _ -> 2",
  "replace": "    | HalfTime _ -> 1",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stopped-ranks-with-half-time",
  "file": "src/LiveScore.fs",
  "claim": "stopped updates rank with half time, below full time",
  "find": "    | LiveStopped _ -> 2",
  "replace": "    | LiveStopped _ -> 3",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stopped-outranks-live",
  "file": "src/LiveScore.fs",
  "claim": "stopped updates rank above a live clock",
  "find": "    | LiveStopped _ -> 2",
  "replace": "    | LiveStopped _ -> 1",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-full-time-is-the-top",
  "file": "src/LiveScore.fs",
  "claim": "full time and game over rank above every other phase",
  "find": "    | FullTime _\n    | GameOver _ -> 3",
  "replace": "    | FullTime _\n    | GameOver _ -> 2",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-higher-rank-wins",
  "file": "src/LiveScore.fs",
  "claim": "a reading of a higher phase replaces the current one",
  "find": "    if rInc > rCur then\n        incoming",
  "replace": "    if rInc < rCur then\n        incoming",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-lower-rank-is-ignored",
  "file": "src/LiveScore.fs",
  "claim": "a reading of a lower phase never replaces the current one",
  "find": "    elif rInc < rCur then\n        current",
  "replace": "    elif rInc < rCur then\n        incoming",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-lower-score-is-ignored",
  "file": "src/LiveScore.fs",
  "claim": "a live reading with a lower score total is an out-of-order packet and is ignored",
  "find": "if h2 + a2 < h1 + a1 && not allowCorrection then current else incoming",
  "replace": "incoming",
  "caughtBy": "LiveScore.mergeReading ignores",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-equal-score-takes-the-newer-clock",
  "file": "src/LiveScore.fs",
  "claim": "a live reading with the same score total and a later clock replaces the current one",
  "find": "if h2 + a2 < h1 + a1 && not allowCorrection then",
  "replace": "if h2 + a2 <= h1 + a1 && not allowCorrection then",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-correction-lets-a-lower-score-through",
  "file": "src/LiveScore.fs",
  "claim": "a lower score is accepted when the source time says it is newer",
  "find": "if h2 + a2 < h1 + a1 && not allowCorrection then",
  "replace": "if h2 + a2 < h1 + a1 then",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-half-time-to-stopped-keeps-the-larger-score",
  "file": "src/LiveScore.fs",
  "claim": "half time followed by a stop keeps the larger of the two scores",
  "find": "LiveStopped(max h1 h2, max a1 a2)",
  "replace": "LiveStopped(min h1 h2, min a1 a2)",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stopped-does-not-return-to-half-time",
  "file": "src/LiveScore.fs",
  "claim": "a stop is not undone by a later half-time reading",
  "find": "    | LiveStopped _, HalfTime _ -> current",
  "replace": "    | LiveStopped _, HalfTime _ -> incoming",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-first-full-time-stands",
  "file": "src/LiveScore.fs",
  "claim": "a second full-time reading does not replace the first",
  "find": "    | FullTime _, FullTime _ -> current",
  "replace": "    | FullTime _, FullTime _ -> incoming",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-first-game-over-stands",
  "file": "src/LiveScore.fs",
  "claim": "a second game-over reading does not replace the first",
  "find": "    | GameOver _, GameOver _ -> current",
  "replace": "    | GameOver _, GameOver _ -> incoming",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-plain-merge-allows-no-correction",
  "file": "src/LiveScore.fs",
  "claim": "the plain merge never lets a lower score through",
  "find": "    mergeReadingWith false current incoming",
  "replace": "    mergeReadingWith true current incoming",
  "caughtBy": "LiveScore.mergeReading ignores",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-newer-source-allows-correction",
  "file": "src/LiveScore.fs",
  "claim": "a newer source time lets a corrected score through",
  "find": "let merged = mergeReadingWith newerSource current.Value incoming.Value",
  "replace": "let merged = mergeReadingWith false current.Value incoming.Value",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-equal-source-is-not-newer",
  "file": "src/LiveScore.fs",
  "claim": "an equal source time is not newer",
  "find": "            | Some t1, Some t2 -> t2 > t1",
  "replace": "            | Some t1, Some t2 -> t2 >= t1",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-older-source-is-ignored",
  "file": "src/LiveScore.fs",
  "claim": "a reading from an older source time never replaces the current one",
  "find": "        if olderSource then\n            current\n        else",
  "replace": "        if false then\n            current\n        else",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-first-reading-stands",
  "file": "src/LiveScore.fs",
  "claim": "the first stamped reading is taken as it is",
  "find": "    match currentOpt with\n    | None -> incoming",
  "replace": "    match currentOpt with\n    | None -> { incoming with Value = NoReading }",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-keeps-the-current-stamp-when-nothing-changes",
  "file": "src/LiveScore.fs",
  "claim": "when the merge keeps the current reading it keeps the current stamp",
  "find": "            if merged = current.Value && merged <> incoming.Value then\n                current",
  "replace": "            if merged = current.Value && merged <> incoming.Value then\n                incoming",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-merged-value-carries-the-incoming-stamp",
  "file": "src/LiveScore.fs",
  "claim": "a merged reading carries the stamp of the packet it came from",
  "find": "                { incoming with Value = merged }",
  "replace": "                { current with Value = merged }",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-pre",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word pre is Pre",
  "find": "    | \"pre\" -> Pre",
  "replace": "    | \"pre\" -> Postponed",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-live-keeps-the-clock",
  "file": "src/CanonicalFeed.fs",
  "claim": "a live v2 game keeps its clock",
  "find": "        else InPlay clock",
  "replace": "        else InPlay None",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-live-halftime",
  "file": "src/CanonicalFeed.fs",
  "claim": "a live v2 game flagged halftime is a Halftime break",
  "find": "        if isHalftime then Break Halftime",
  "replace": "        if isHalftime then Break Intermission",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-post-is-final",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word post is a finished game",
  "find": "    | \"final\"\n    | \"post\" -> Finished Regulation",
  "replace": "    | \"final\" -> Finished Regulation",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-delayed",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word delayed is a weather delay",
  "find": "    | \"delayed\" -> Break WeatherDelay",
  "replace": "    | \"delayed\" -> Break Suspended",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-suspended",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word suspended is a suspension",
  "find": "    | \"suspended\" -> Break Suspended\n    | \"postponed\" -> Postponed",
  "replace": "    | \"suspended\" -> Break WeatherDelay\n    | \"postponed\" -> Postponed",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-postponed",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word postponed is Postponed",
  "find": "    | \"suspended\" -> Break Suspended\n    | \"postponed\" -> Postponed",
  "replace": "    | \"suspended\" -> Break Suspended\n    | \"postponed\" -> Cancelled",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-canceled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "both spellings of cancelled are Cancelled",
  "find": "    | \"cancelled\"\n    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(source, other)",
  "replace": "    | \"cancelled\" -> Cancelled\n    | other -> Unrecognized(source, other)",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-unseen-word-is-not-coerced",
  "file": "src/CanonicalFeed.fs",
  "claim": "an unseen v2 word is Unrecognized, never coerced to a phase",
  "find": "    | other -> Unrecognized(source, other)",
  "replace": "    | other -> Pre",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-live",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD tennis word live is in play",
  "find": "    | \"live\" -> InPlay None",
  "replace": "    | \"live\" -> Pre",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-notstarted",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD tennis word notstarted is Pre",
  "find": "    | \"notstarted\" -> Pre\n    | \"retired\" -> Finished Retired",
  "replace": "    | \"notstarted\" -> Postponed\n    | \"retired\" -> Finished Retired",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-retired",
  "file": "src/CanonicalFeed.fs",
  "claim": "a retirement is a Retired finish",
  "find": "    | \"retired\" -> Finished Retired",
  "replace": "    | \"retired\" -> Finished Regulation",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-walkover",
  "file": "src/CanonicalFeed.fs",
  "claim": "a walkover is a Walkover finish",
  "find": "    | \"walkover\" -> Finished Walkover",
  "replace": "    | \"walkover\" -> Finished Retired",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-unseen-word-is-not-coerced",
  "file": "src/CanonicalFeed.fs",
  "claim": "an unseen BSD tennis word is Unrecognized",
  "find": "    | other -> Unrecognized(BsdTennis, other)",
  "replace": "    | other -> Pre",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-halftime",
  "file": "src/CanonicalFeed.fs",
  "claim": "BSD soccer in progress with the halftime period is a Halftime break",
  "find": "        | Some \"halftime\" -> Break Halftime",
  "replace": "        | Some \"halftime\" -> InPlay None",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-inprogress",
  "file": "src/CanonicalFeed.fs",
  "claim": "BSD soccer in progress in any other period is in play",
  "find": "        | _ -> InPlay None",
  "replace": "        | _ -> Pre",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-interrupted",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer word interrupted is a suspension",
  "find": "    | \"interrupted\"\n    | \"suspended\" -> Break Suspended",
  "replace": "    | \"suspended\" -> Break Suspended",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-canceled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "both spellings of cancelled are Cancelled for BSD soccer",
  "find": "    | \"canceled\" -> Cancelled\n    | \"interrupted\"",
  "replace": "    | \"canceled\" -> Postponed\n    | \"interrupted\"",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-unseen-word-is-not-coerced",
  "file": "src/CanonicalFeed.fs",
  "claim": "an unseen BSD soccer word is Unrecognized",
  "find": "    | other -> Unrecognized(BsdSoccer, other)",
  "replace": "    | other -> Pre",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-pre-is-no-reading",
  "file": "src/CanonicalFeed.fs",
  "claim": "a game that has not started has no reading",
  "find": "    | Pre -> NoReading",
  "replace": "    | Pre -> LiveUnavailable \"pre\"",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-live-keeps-the-score-order",
  "file": "src/CanonicalFeed.fs",
  "claim": "a live reading is home score first",
  "find": "        | Some h, Some a -> LiveNow(h, a, clock)",
  "replace": "        | Some h, Some a -> LiveNow(a, h, clock)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-live-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "a live game with no score is unavailable, not empty",
  "find": "        | _ -> LiveUnavailable \"the feed says live and carries no score\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-halftime",
  "file": "src/CanonicalFeed.fs",
  "claim": "a halftime break reads as half time with the score home first",
  "find": "        | Some h, Some a -> HalfTime(h, a)",
  "replace": "        | Some h, Some a -> HalfTime(a, h)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-intermission-is-live",
  "file": "src/CanonicalFeed.fs",
  "claim": "an intermission reads as live with the word Intermission",
  "find": "LiveNow(h, a, Some \"Intermission\")",
  "replace": "LiveNow(h, a, None)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-delay-is-live",
  "file": "src/CanonicalFeed.fs",
  "claim": "a weather delay reads as live with the word Delayed",
  "find": "LiveNow(h, a, Some \"Delayed\")",
  "replace": "HalfTime(h, a)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-suspended-is-stopped",
  "file": "src/CanonicalFeed.fs",
  "claim": "a suspension reads as live updates stopped",
  "find": "        | Some h, Some a -> LiveStopped(h, a)",
  "replace": "        | Some h, Some a -> LiveNow(h, a, None)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-soccer-final-is-full-time",
  "file": "src/CanonicalFeed.fs",
  "claim": "a finished soccer game is full time and any other sport is game over",
  "find": "if (sportMeta sport).IsSoccer then FullTime(h, a) else GameOver(h, a)",
  "replace": "if (sportMeta sport).IsSoccer then GameOver(h, a) else FullTime(h, a)",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-postponed",
  "file": "src/CanonicalFeed.fs",
  "claim": "a postponed game is unavailable with its reason",
  "find": "    | Postponed -> LiveUnavailable \"the feed says postponed\"",
  "replace": "    | Postponed -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-cancelled-says-cancelled",
  "file": "src/CanonicalFeed.fs",
  "claim": "a cancelled game says cancelled",
  "find": "\"the feed says cancelled\"",
  "replace": "\"the feed says postponed\"",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-unrecognised-names-the-word",
  "file": "src/CanonicalFeed.fs",
  "claim": "an unrecognised word is named in the reason",
  "find": "LiveUnavailable(sprintf \"the feed says %s, a state this page does not read\" rawWord)",
  "replace": "LiveUnavailable \"the feed says something, a state this page does not read\"",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-unrecognized-words-are-distinct",
  "file": "src/CanonicalFeed.fs",
  "claim": "each unseen word is listed once",
  "find": "    |> List.distinct",
  "replace": "    |> id",
  "caughtBy": "CanonicalFeed.unrecognizedWords",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-unrecognized-words-keep-the-word",
  "file": "src/CanonicalFeed.fs",
  "claim": "an unseen word is listed with its source and its text",
  "find": "        | Unrecognized(src, word) -> Some(src, word)",
  "replace": "        | Unrecognized(src, word) -> Some(src, \"\")",
  "caughtBy": "CanonicalFeed.unrecognizedWords",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-unrecognized-words-skip-known-phases",
  "file": "src/CanonicalFeed.fs",
  "claim": "a known phase is not listed",
  "find": "        | Pre | InPlay _ | Break _ | Finished _ | Postponed | Cancelled -> None)",
  "replace": "        | Pre | InPlay _ | Break _ | Finished _ | Postponed | Cancelled -> Some(NhleV2, \"known\"))",
  "caughtBy": "CanonicalFeed.unrecognizedWords",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-ignores-case",
  "file": "src/CanonicalFeed.fs",
  "claim": "club names compare without case",
  "find": "        |> fun s -> s.ToLowerInvariant()",
  "replace": "        |> fun s -> s",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-keeps-digits",
  "file": "src/CanonicalFeed.fs",
  "claim": "digits are part of a club name",
  "find": "Char.IsLetterOrDigit c then c else",
  "replace": "Char.IsLetter c then c else",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-drops-suffixes",
  "file": "src/CanonicalFeed.fs",
  "claim": "a club suffix is dropped",
  "find": "        |> Array.filter (fun t -> not (Set.contains t droppedSuffixes))",
  "replace": "        |> Array.filter (fun _ -> true)",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-resolves-aliases",
  "file": "src/CanonicalFeed.fs",
  "claim": "a short name resolves to the full name",
  "find": "    let resolved = Map.tryFind joined clubAliases |> Option.defaultValue joined",
  "replace": "    let resolved = joined",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-strips-accents",
  "file": "src/CanonicalFeed.fs",
  "claim": "accents do not distinguish clubs",
  "find": "[<Fable.Core.Emit(\"$0.normalize('NFD').replace(/[\\\\u0300-\\\\u036f]/g, '')\")>]",
  "replace": "[<Fable.Core.Emit(\"$0\")>]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-man-utd",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"man utd\" resolves to \"manchester united\"",
  "find": "(\"man utd\", \"manchester united\")",
  "replace": "(\"man utd\", \"manchester united x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-man-united",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"man united\" resolves to \"manchester united\"",
  "find": "(\"man united\", \"manchester united\")",
  "replace": "(\"man united\", \"manchester united x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-man-city",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"man city\" resolves to \"manchester city\"",
  "find": "(\"man city\", \"manchester city\")",
  "replace": "(\"man city\", \"manchester city x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-wolves",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"wolves\" resolves to \"wolverhampton wanderers\"",
  "find": "(\"wolves\", \"wolverhampton wanderers\")",
  "replace": "(\"wolves\", \"wolverhampton wanderers x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-spurs",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"spurs\" resolves to \"tottenham hotspur\"",
  "find": "(\"spurs\", \"tottenham hotspur\")",
  "replace": "(\"spurs\", \"tottenham hotspur x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-psg",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"psg\" resolves to \"paris saint germain\"",
  "find": "(\"psg\", \"paris saint germain\")",
  "replace": "(\"psg\", \"paris saint germain x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-lafc",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"lafc\" resolves to \"los angeles\"",
  "find": "(\"lafc\", \"los angeles\")",
  "replace": "(\"lafc\", \"los angeles x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-nycfc",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"nycfc\" resolves to \"new york city\"",
  "find": "(\"nycfc\", \"new york city\")",
  "replace": "(\"nycfc\", \"new york city x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-nyc",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"nyc\" resolves to \"new york city\"",
  "find": "(\"nyc\", \"new york city\")",
  "replace": "(\"nyc\", \"new york city x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-nottm-forest",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"nottm forest\" resolves to \"nottingham forest\"",
  "find": "(\"nottm forest\", \"nottingham forest\")",
  "replace": "(\"nottm forest\", \"nottingham forest x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-alias-brighton",
  "file": "src/CanonicalFeed.fs",
  "claim": "the short name \"brighton\" resolves to \"brighton hove albion\"",
  "find": "(\"brighton\", \"brighton hove albion\")",
  "replace": "(\"brighton\", \"brighton hove albion x\")",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-fc-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"fc\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-sc-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"sc\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-afc-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"afc\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-cf-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"cf\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-ac-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"ac\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-bc-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"bc\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"fk\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-fk-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"fk\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"sk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-sk-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"sk\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sv\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-suffix-sv-is-dropped",
  "file": "src/CanonicalFeed.fs",
  "claim": "the club suffix \"sv\" is dropped",
  "find": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\"; \"sv\" ]",
  "replace": "let private droppedSuffixes = set [ \"fc\"; \"sc\"; \"afc\"; \"cf\"; \"ac\"; \"bc\"; \"fk\"; \"sk\" ]",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-by-id",
  "file": "src/CanonicalFeed.fs",
  "claim": "a card whose ESPN id is in the feed joins by id",
  "find": "        | Some hit -> JoinedById hit",
  "replace": "        | Some hit -> JoinedByClubPair hit",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-unknown-id-is-unmatched",
  "file": "src/CanonicalFeed.fs",
  "claim": "a card whose ESPN id is not in the feed is unmatched, never guessed by name",
  "find": "        | None -> Unmatched \"the feed has no game for this card\"",
  "replace": "        | None -> Ambiguous 0",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-by-pair-skips-entries-with-an-id",
  "file": "src/CanonicalFeed.fs",
  "claim": "a club-pair join only considers feed entries that carry no ESPN id",
  "find": "                (espnIdOf c).IsNone\n                && (match namesOf c with",
  "replace": "                true\n                && (match namesOf c with",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-needs-both-clubs",
  "file": "src/CanonicalFeed.fs",
  "claim": "a club-pair join needs the home and the away club to match",
  "find": "(canonicalClub h = wantHome && canonicalClub a = wantAway)",
  "replace": "(canonicalClub h = wantHome || canonicalClub a = wantAway)",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-keeps-the-orientation",
  "file": "src/CanonicalFeed.fs",
  "claim": "a club-pair join keeps home as home",
  "find": "        let wantHome = canonicalClub card.Home\n        let wantAway = canonicalClub card.Away",
  "replace": "        let wantHome = canonicalClub card.Away\n        let wantAway = canonicalClub card.Home",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-falls-back-to-same-team",
  "file": "src/CanonicalFeed.fs",
  "claim": "a club-pair join also accepts names that are the same team by word",
  "find": "\n                        || (sameTeam card.Home h && sameTeam card.Away a)",
  "replace": "",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-by-pair",
  "file": "src/CanonicalFeed.fs",
  "claim": "one club-pair match joins by club pair",
  "find": "        | [ single ] -> JoinedByClubPair single",
  "replace": "        | [ single ] -> JoinedById single",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-ambiguous",
  "file": "src/CanonicalFeed.fs",
  "claim": "several club-pair matches are ambiguous, never picked",
  "find": "        | many when many.Length > 1 -> Ambiguous many.Length",
  "replace": "        | many when many.Length > 1 -> Ambiguous 0",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-no-id-no-match-is-unmatched",
  "file": "src/CanonicalFeed.fs",
  "claim": "no club-pair match is unmatched",
  "find": "        | _ -> Unmatched \"the card carries no ESPN event id to join the feed on\"",
  "replace": "        | _ -> Ambiguous 0",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-pads-the-month",
  "file": "src/FieldDay.fs",
  "claim": "a one-digit month keeps its leading zero",
  "find": "month: '2-digit'",
  "replace": "month: 'numeric'",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-pads-the-day",
  "file": "src/FieldDay.fs",
  "claim": "a one-digit day keeps its leading zero",
  "find": "day: '2-digit'",
  "replace": "day: 'numeric'",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-year-is-four-digits",
  "file": "src/FieldDay.fs",
  "claim": "the year is written in four digits",
  "find": "year: 'numeric'",
  "replace": "year: '2-digit'",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-at-reads-milliseconds",
  "file": "src/FieldDay.fs",
  "claim": "the instant is handed to Intl in milliseconds",
  "find": "float (instant.ToUnixTimeMilliseconds())",
  "replace": "float (instant.ToUnixTimeMilliseconds() / 1000L)",
  "caughtBy": "FieldDay.at",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-iso-unwraps-the-day",
  "file": "src/FieldDay.fs",
  "claim": "iso gives back the day it was made from",
  "find": "let iso (FieldDay s) : string = s",
  "replace": "let iso (FieldDay s) : string = \"\"",
  "caughtBy": "FieldDay.shift",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-starts-with-no-active-epoch",
  "file": "src/Epoch.fs",
  "claim": "a new guard has no active epoch: the first one opened is number 1",
  "find": "    { CurrentId = 0",
  "replace": "    { CurrentId = 1",
  "caughtBy": "EpochGuard",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-guard-first-epoch-has-no-predecessor",
  "file": "src/Epoch.fs",
  "claim": "opening the first epoch disposes nothing",
  "find": "        if g.CurrentId > 0 then Set.add g.CurrentId g.Disposed",
  "replace": "        if g.CurrentId >= 0 then Set.add g.CurrentId g.Disposed",
  "caughtBy": "EpochGuard.nextGuard",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-map-keeps-the-source-time",
  "file": "src/Freshness.fs",
  "claim": "mapping the value keeps the source time",
  "find": "    { Value = f s.Value\n      SourceTime = s.SourceTime",
  "replace": "    { Value = f s.Value\n      SourceTime = None",
  "caughtBy": "Freshness.map",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-map-keeps-the-receipt-time",
  "file": "src/Freshness.fs",
  "claim": "mapping the value keeps the arrival time",
  "find": "      ReceivedAt = s.ReceivedAt\n      ETag = s.ETag }",
  "replace": "      ReceivedAt = DateTimeOffset.Parse \"2000-01-01T00:00:00Z\"\n      ETag = s.ETag }",
  "caughtBy": "Freshness.map",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-map-keeps-the-etag",
  "file": "src/Freshness.fs",
  "claim": "mapping the value keeps the ETag",
  "find": "      ETag = s.ETag }",
  "replace": "      ETag = None }",
  "caughtBy": "Freshness.map",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-touch-sets-the-receipt-time",
  "file": "src/Freshness.fs",
  "claim": "touching a reading gives it the new arrival time",
  "find": "    { s with ReceivedAt = receivedAt }",
  "replace": "    { s with ReceivedAt = s.ReceivedAt }",
  "caughtBy": "Freshness.touch",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-touch-keeps-the-source-time",
  "file": "src/Freshness.fs",
  "claim": "touching a reading changes nothing but the arrival time",
  "find": "    { s with ReceivedAt = receivedAt }",
  "replace": "    { s with ReceivedAt = receivedAt; SourceTime = None }",
  "caughtBy": "Freshness.touch",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-fresh-text",
  "file": "src/Freshness.fs",
  "claim": "a fresh reading says it was updated less than a minute ago",
  "find": "    | Fresh -> sprintf \"%s updated <1m ago\" label",
  "replace": "    | Fresh -> sprintf \"%s updated just now\" label",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-aging-text",
  "file": "src/Freshness.fs",
  "claim": "an aging reading says how many minutes ago it was updated",
  "find": "        sprintf \"%s updated %dm ago\" label mins",
  "replace": "        sprintf \"%s updated %d minutes ago\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-stale-text",
  "file": "src/Freshness.fs",
  "claim": "a stale reading says it is stale and how many minutes ago it was updated",
  "find": "        sprintf \"%s stale (%dm ago)\" label mins",
  "replace": "        sprintf \"%s is stale (%dm ago)\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-aging-minutes-are-whole",
  "file": "src/Freshness.fs",
  "claim": "the minutes of an aging note are whole minutes",
  "find": "        let mins = max 1 (int age.TotalMinutes)\n        sprintf \"%s updated %dm ago\" label mins",
  "replace": "        let mins = max 1 (int age.TotalSeconds)\n        sprintf \"%s updated %dm ago\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-stale-minutes-are-whole",
  "file": "src/Freshness.fs",
  "claim": "the minutes of a stale note are whole minutes",
  "find": "        let mins = max 1 (int age.TotalMinutes)\n        sprintf \"%s stale (%dm ago)\" label mins",
  "replace": "        let mins = max 1 (int age.TotalSeconds)\n        sprintf \"%s stale (%dm ago)\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-aging-has-a-one-minute-floor",
  "file": "src/Freshness.fs",
  "claim": "an aging note never says less than one minute",
  "find": "        let mins = max 1 (int age.TotalMinutes)\n        sprintf \"%s updated %dm ago\" label mins",
  "replace": "        let mins = int age.TotalMinutes\n        sprintf \"%s updated %dm ago\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-note-stale-has-a-one-minute-floor",
  "file": "src/Freshness.fs",
  "claim": "a stale note never says less than one minute",
  "find": "        let mins = max 1 (int age.TotalMinutes)\n        sprintf \"%s stale (%dm ago)\" label mins",
  "replace": "        let mins = int age.TotalMinutes\n        sprintf \"%s stale (%dm ago)\" label mins",
  "caughtBy": "Freshness.formatNote",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-older-source-direction",
  "file": "src/LiveScore.fs",
  "claim": "a reading is older when its source time is earlier than the current one",
  "find": "            | Some t1, Some t2 -> t2 < t1",
  "replace": "            | Some t1, Some t2 -> t2 > t1",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-newer-source-direction",
  "file": "src/LiveScore.fs",
  "claim": "a reading is newer when its source time is later than the current one",
  "find": "            | Some t1, Some t2 -> t2 > t1",
  "replace": "            | Some t1, Some t2 -> t2 < t1",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-missing-source-time-is-not-newer",
  "file": "src/LiveScore.fs",
  "claim": "with no source time on a side a reading is not known to be newer, so no correction is let through",
  "find": "            | Some t1, Some t2 -> t2 > t1\n            | _ -> false",
  "replace": "            | Some t1, Some t2 -> t2 > t1\n            | _ -> true",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-stamped-missing-source-time-is-not-older",
  "file": "src/LiveScore.fs",
  "claim": "with no source time on a side a reading is not known to be older, so it is merged and not dropped",
  "find": "            | Some t1, Some t2 -> t2 < t1\n            | _ -> false",
  "replace": "            | Some t1, Some t2 -> t2 < t1\n            | _ -> true",
  "caughtBy": "LiveScore.mergeStampedReading",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-same-phase-takes-the-newer-reading",
  "file": "src/LiveScore.fs",
  "claim": "two readings of the same phase that no other rule names: the newer one stands",
  "find": "        | GameOver _, GameOver _ -> current\n        | _ -> incoming",
  "replace": "        | GameOver _, GameOver _ -> current\n        | _ -> current",
  "caughtBy": "LiveScore.mergeReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-source-name-espn",
  "file": "src/CanonicalFeed.fs",
  "claim": "the ESPN feed is quoted with its route and sport key",
  "find": "    | EspnV2 key -> sprintf \"ESPN /v2/games (%s)\" key",
  "replace": "    | EspnV2 key -> sprintf \"ESPN (%s)\" key",
  "caughtBy": "CanonicalFeed.feedSourceName",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-source-name-nhle",
  "file": "src/CanonicalFeed.fs",
  "claim": "the NHLE feed is quoted with its route",
  "find": "    | NhleV2 -> \"NHLE /v2/games (nhl)\"",
  "replace": "    | NhleV2 -> \"NHLE\"",
  "caughtBy": "CanonicalFeed.feedSourceName",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-source-name-aflw",
  "file": "src/CanonicalFeed.fs",
  "claim": "the AFLW feed is quoted with its route",
  "find": "    | AflwV2 -> \"AFLW /v2/games (aflw)\"",
  "replace": "    | AflwV2 -> \"AFLW\"",
  "caughtBy": "CanonicalFeed.feedSourceName",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-source-name-bsd-tennis",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD tennis feed is named as tennis",
  "find": "    | BsdTennis -> \"BSD tennis\"",
  "replace": "    | BsdTennis -> \"BSD\"",
  "caughtBy": "CanonicalFeed.feedSourceName",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-source-name-bsd-soccer",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer feed is named as soccer",
  "find": "    | BsdSoccer -> \"BSD soccer\"",
  "replace": "    | BsdSoccer -> \"BSD\"",
  "caughtBy": "CanonicalFeed.feedSourceName",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-value-is-the-canonical-name",
  "file": "src/CanonicalFeed.fs",
  "claim": "canonicalClubValue gives back the name a club is compared by",
  "find": "let canonicalClubValue (CanonicalClub s) : string = s",
  "replace": "let canonicalClubValue (CanonicalClub s) : string = \"\"",
  "caughtBy": "CanonicalFeed.canonicalClubValue",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-ambiguous-from-two",
  "file": "src/CanonicalFeed.fs",
  "claim": "two club-pair matches are already ambiguous",
  "find": "        | many when many.Length > 1 -> Ambiguous many.Length",
  "replace": "        | many when many.Length > 2 -> Ambiguous many.Length",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-halftime-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "a halftime break with no score is unavailable, never a reading",
  "find": "        | _ -> LiveUnavailable \"the feed says halftime and carries no score\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-intermission-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "an intermission with no score is unavailable, never a reading",
  "find": "        | _ -> LiveUnavailable \"the feed says intermission and carries no score\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-delay-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "a delayed game with no score is unavailable, never a reading",
  "find": "        | _ -> LiveUnavailable \"the game is delayed\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-suspension-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "a suspended game with no score is unavailable, never a reading",
  "find": "        | _ -> LiveUnavailable \"the game is suspended\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-reading-final-without-a-score",
  "file": "src/CanonicalFeed.fs",
  "claim": "a finished game with no score is unavailable, never a reading",
  "find": "        | _ -> LiveUnavailable \"the feed says final and carries no score\"",
  "replace": "        | _ -> NoReading",
  "caughtBy": "CanonicalFeed.toLiveReading",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-finished",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD tennis word finished is a regulation finish",
  "find": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> Pre\n    | \"retired\" -> Finished Retired",
  "replace": "    | \"finished\" -> Finished Retired\n    | \"notstarted\" -> Pre\n    | \"retired\" -> Finished Retired",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-postponed",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD tennis word postponed is Postponed",
  "find": "    | \"walkover\" -> Finished Walkover\n    | \"postponed\" -> Postponed",
  "replace": "    | \"walkover\" -> Finished Walkover\n    | \"postponed\" -> Cancelled",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-cancelled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "the spelling cancelled is Cancelled for BSD tennis",
  "find": "    | \"cancelled\"\n    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(BsdTennis, other)",
  "replace": "    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(BsdTennis, other)",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-tennis-canceled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "the spelling canceled is Cancelled for BSD tennis",
  "find": "    | \"cancelled\"\n    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(BsdTennis, other)",
  "replace": "    | \"cancelled\" -> Cancelled\n    | other -> Unrecognized(BsdTennis, other)",
  "caughtBy": "CanonicalFeed.phaseOfBsdTennis",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-finished",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer word finished is a regulation finish",
  "find": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> Pre\n    | \"postponed\" -> Postponed",
  "replace": "    | \"finished\" -> Pre\n    | \"notstarted\" -> Pre\n    | \"postponed\" -> Postponed",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-notstarted",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer word notstarted is Pre",
  "find": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> Pre\n    | \"postponed\" -> Postponed",
  "replace": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> InPlay None\n    | \"postponed\" -> Postponed",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-postponed",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer word postponed is Postponed",
  "find": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> Pre\n    | \"postponed\" -> Postponed",
  "replace": "    | \"finished\" -> Finished Regulation\n    | \"notstarted\" -> Pre\n    | \"postponed\" -> Cancelled",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-cancelled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "the spelling cancelled is Cancelled for BSD soccer",
  "find": "    | \"cancelled\"\n    | \"canceled\" -> Cancelled\n    | \"interrupted\"",
  "replace": "    | \"canceled\" -> Cancelled\n    | \"interrupted\"",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-soccer-suspended",
  "file": "src/CanonicalFeed.fs",
  "claim": "the BSD soccer word suspended is a suspension",
  "find": "    | \"interrupted\"\n    | \"suspended\" -> Break Suspended\n    | other -> Unrecognized(BsdSoccer, other)",
  "replace": "    | \"interrupted\" -> Break Suspended\n    | other -> Unrecognized(BsdSoccer, other)",
  "caughtBy": "CanonicalFeed.phaseOfBsdSoccer",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-cancelled-spelling",
  "file": "src/CanonicalFeed.fs",
  "claim": "the spelling cancelled is Cancelled for the v2 feeds",
  "find": "    | \"cancelled\"\n    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(source, other)",
  "replace": "    | \"canceled\" -> Cancelled\n    | other -> Unrecognized(source, other)",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-final-is-final",
  "file": "src/CanonicalFeed.fs",
  "claim": "the v2 word final is a finished game",
  "find": "    | \"final\"\n    | \"post\" -> Finished Regulation",
  "replace": "    | \"post\" -> Finished Regulation",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-v2-halftime-flag-is-honoured",
  "file": "src/CanonicalFeed.fs",
  "claim": "a live v2 game is at halftime when the flag says so and not when it does not",
  "find": "        if isHalftime then Break Halftime",
  "replace": "        if not isHalftime then Break Halftime",
  "caughtBy": "CanonicalFeed.phaseOfV2",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-ignores-punctuation-gaps",
  "file": "src/CanonicalFeed.fs",
  "claim": "runs of spaces and punctuation collapse: empty tokens are dropped",
  "find": "        cleaned.Split([| ' ' |], StringSplitOptions.RemoveEmptyEntries)",
  "replace": "        cleaned.Split([| ' ' |], StringSplitOptions.None)",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-joins-tokens-with-a-space",
  "file": "src/CanonicalFeed.fs",
  "claim": "the tokens of a club name are joined with one space",
  "find": "    let joined = String.concat \" \" tokens",
  "replace": "    let joined = String.concat \"\" tokens",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-club-punctuation-is-a-space",
  "file": "src/CanonicalFeed.fs",
  "claim": "punctuation inside a club name separates words like a space",
  "find": "Char.IsLetterOrDigit c then c else ' '",
  "replace": "Char.IsLetterOrDigit c then c else c",
  "caughtBy": "CanonicalFeed.canonicalClub",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-by-id-matches-the-id",
  "file": "src/CanonicalFeed.fs",
  "claim": "a card joins the feed entry whose ESPN id equals its own",
  "find": "candidates |> List.tryFind (fun c -> espnIdOf c = Some id)",
  "replace": "candidates |> List.tryFind (fun c -> espnIdOf c <> Some id)",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-same-team-needs-both-clubs",
  "file": "src/CanonicalFeed.fs",
  "claim": "the same-team fallback needs the home and the away club to be the same team",
  "find": "(sameTeam card.Home h && sameTeam card.Away a)",
  "replace": "(sameTeam card.Home h || sameTeam card.Away a)",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "canonical-join-same-team-keeps-the-orientation",
  "file": "src/CanonicalFeed.fs",
  "claim": "the same-team fallback keeps home as home",
  "find": "(sameTeam card.Home h && sameTeam card.Away a)",
  "replace": "(sameTeam card.Home a && sameTeam card.Away h)",
  "caughtBy": "CanonicalFeed.joinCard",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-no-age-is-zero-age",
  "file": "src/Freshness.fs",
  "claim": "with no Age header the source time is the Date header itself",
  "find": "                | None -> 0.0",
  "replace": "                | None -> 60.0",
  "caughtBy": "Freshness.sourceTimeFromHeaders",
  "origin": "field-tonight"
 },
 {
  "id": "freshness-below-aging-is-fresh",
  "file": "src/Freshness.fs",
  "claim": "a reading younger than the aging threshold is fresh",
  "find": "    else Fresh",
  "replace": "    else Aging age",
  "caughtBy": "Freshness.evaluate",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-create-starts-undisposed",
  "file": "src/Epoch.fs",
  "claim": "a new epoch is not disposed",
  "find": "      DisposedRef = ref false",
  "replace": "      DisposedRef = ref true",
  "caughtBy": "Epoch.",
  "origin": "field-tonight"
 },
 {
  "id": "epoch-ondispose-checks-the-flag",
  "file": "src/Epoch.fs",
  "claim": "a cleanup is run at once only on an epoch that is already disposed, and kept otherwise",
  "find": "    if e.DisposedRef.Value then\n        cleanup ()",
  "replace": "    if not e.DisposedRef.Value then\n        cleanup ()",
  "caughtBy": "Epoch.",
  "origin": "field-tonight"
 },
 {
  "id": "lattice-live-ranks-between-unavailable-and-half-time",
  "file": "src/LiveScore.fs",
  "claim": "a live reading ranks above a feed failure and below half time",
  "find": "    | LiveNow _ -> 1",
  "replace": "    | LiveNow _ -> 2",
  "caughtBy": "LiveScore.readingRank",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-year-is-four-digits",
  "file": "src/FieldDay.fs",
  "claim": "the year is four characters, not three",
  "find": "Int32.TryParse(iso.Substring(0, 4))",
  "replace": "Int32.TryParse(iso.Substring(0, 3))",
  "caughtBy": "FieldDay.ofIso",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-month-is-two-digits",
  "file": "src/FieldDay.fs",
  "claim": "the month is two characters, not one",
  "find": "Int32.TryParse(iso.Substring(5, 2))",
  "replace": "Int32.TryParse(iso.Substring(5, 1))",
  "caughtBy": "FieldDay.ofIso",
  "origin": "field-tonight"
 },
 {
  "id": "fieldday-ofiso-day-is-two-digits",
  "file": "src/FieldDay.fs",
  "claim": "the day is two characters, not one",
  "find": "Int32.TryParse(iso.Substring(8, 2))",
  "replace": "Int32.TryParse(iso.Substring(8, 1))",
  "caughtBy": "FieldDay.ofIso",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-daylight-tint-starts-high",
  "file": "src/Palette.fs",
  "claim": "Daylight keeps a dark brand colour at its own lightness",
  "find": "Some(Token(darken (min l0 0.65)))",
  "replace": "Some(Token(darken (max l0 0.65)))",
  "caughtBy": "left exactly alone",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-evening-lift-stops-early",
  "file": "src/Palette.fs",
  "claim": "the Evening lift runs until the tint clears 4.5",
  "find": "                | _ when l >= 0.97 -> hex\n                | _ -> lift (l + 0.01)",
  "replace": "                | _ when l >= 0.36 -> hex\n                | _ -> lift (l + 0.01)",
  "caughtBy": "clears AA ON THE CARD",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-tint-measures-bg-not-card2",
  "file": "src/Palette.fs",
  "claim": "a tint is measured against the card it sits on, not the page",
  "find": "        let surface = Option.get (hexToRgb (cssValue (groundOf theme).Card2))\n        // MEASURED AFTER",
  "replace": "        let surface = Option.get (hexToRgb (cssValue (groundOf theme).Bg))\n        // MEASURED AFTER",
  "caughtBy": "clears AA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-cap-from-one-theme",
  "file": "src/Palette.fs",
  "claim": "the saturation cap is the minimum across BOTH themes",
  "find": "    [ for theme in allThemes do\n        for sem in [ Semantic.Must;",
  "replace": "    [ for theme in [ Daylight ] do\n        for sem in [ Semantic.Must;",
  "caughtBy": "saturation cap is below every chromatic semantic",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-choosepair-one-theme",
  "file": "src/Palette.fs",
  "claim": "a pair must hold on every theme",
  "find": "        allThemes\n        |> List.forall (fun th ->\n            let tx, ty",
  "replace": "        [ Daylight ]\n        |> List.forall (fun th ->\n            let tx, ty",
  "caughtBy": "holds on Daylight but collides on Evening",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-daylight-edge-too-light",
  "file": "src/Palette.fs",
  "claim": "edge-strong clears 3.0 on every surface of Daylight",
  "find": "          EdgeStrong = Token \"#908266\"",
  "replace": "          EdgeStrong = Token \"#b9af9c\"",
  "caughtBy": "edge-strong, dim and quiet clear 3.0",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-evening-dimtext-too-dark",
  "file": "src/Palette.fs",
  "claim": "DimText is text and clears 4.5 on Evening",
  "find": "          DimText = Token \"#968f83\"",
  "replace": "          DimText = Token \"#6f6a60\"",
  "caughtBy": "every colour read as TEXT clears 4.5",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-indigo-returns",
  "file": "src/Palette.fs",
  "claim": "the indigo is retired: Evening's ground is warm",
  "find": "        { Bg = Token \"#121210\"",
  "replace": "        { Bg = Token \"#060514\"",
  "caughtBy": "warm hue, not the retired indigo",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-daylight-must-undarkened",
  "file": "src/Palette.fs",
  "claim": "Daylight's must clears 4.5 as text on card2",
  "find": "    | Daylight, Semantic.Must -> Token \"#8b5d00\"",
  "replace": "    | Daylight, Semantic.Must -> Token \"#9a6700\"",
  "caughtBy": "every colour read as TEXT clears 4.5",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-stored-garbage-is-daylight",
  "file": "src/Palette.fs",
  "claim": "a stored value that is not a theme is not a theme",
  "find": "    | \"dark\" -> Some Evening\n    | _ -> None",
  "replace": "    | \"dark\" -> Some Evening\n    | _ -> Some Daylight",
  "caughtBy": "NOT a theme",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-palette-themeattr-swapped",
  "file": "src/Palette.fs",
  "claim": "Daylight is the attribute 'light'",
  "find": "    | Daylight -> \"light\"",
  "replace": "    | Daylight -> \"dark\"",
  "caughtBy": "attribute 'light'",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-editorial-prime-hour-moved",
  "file": "src/Editorial.fs",
  "claim": "the Prime cut and the Stay Up gate open at 19:00 ET",
  "find": "let [<Literal>] PRIME_START_ET_HOUR = 19",
  "replace": "let [<Literal>] PRIME_START_ET_HOUR = 20",
  "caughtBy": "the 7 PM cut",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-editorial-early-evening-hour-moved",
  "file": "src/Editorial.fs",
  "claim": "Afternoon ends at 17:00 ET",
  "find": "let [<Literal>] EARLY_EVENING_ET_HOUR = 17",
  "replace": "let [<Literal>] EARLY_EVENING_ET_HOUR = 18",
  "caughtBy": "the 5 PM cut",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-editorial-night-owl-hour-moved",
  "file": "src/Editorial.fs",
  "claim": "Late Night starts at 21:00 ET",
  "find": "let [<Literal>] NIGHT_OWL_ET_HOUR = 21",
  "replace": "let [<Literal>] NIGHT_OWL_ET_HOUR = 22",
  "caughtBy": "the 9 PM cut",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scoreboard-window-prime-edge-lte",
  "file": "src/Scoreboard.fs",
  "claim": "the 7 PM hour is Prime, not Early Evening",
  "find": "        elif h < Editorial.PRIME_START_ET_HOUR then earlyEveningLabel",
  "replace": "        elif h <= Editorial.PRIME_START_ET_HOUR then earlyEveningLabel",
  "caughtBy": "the 7 PM cut",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scoreboard-window-order-swapped",
  "file": "src/Scoreboard.fs",
  "claim": "the By Window buckets are listed earliest first",
  "find": "let timeWindowOrder = [ afternoonLabel; earlyEveningLabel; primeLabel; lateNightLabel; noKickoffLabel ]",
  "replace": "let timeWindowOrder = [ earlyEveningLabel; afternoonLabel; primeLabel; lateNightLabel; noKickoffLabel ]",
  "caughtBy": "the By Window order",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scoreboard-window-label-offset",
  "file": "src/Scoreboard.fs",
  "claim": "a bucket's name states the hour its cut uses",
  "find": "let private pm (hour: int) = hour - 12",
  "replace": "let private pm (hour: int) = hour - 11",
  "caughtBy": "Scoreboard.timeWindowOf",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-top-n-is-six",
  "file": "src/Clash.fs",
  "claim": "the top band is 5",
  "find": "let [<Literal>] TOP_N = 5",
  "replace": "let [<Literal>] TOP_N = 6",
  "caughtBy": "the FIFTH-best",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-min-games-lowered",
  "file": "src/Clash.fs",
  "claim": "a clash needs 10 games on both teams unless one is an outlier",
  "find": "let [<Literal>] MIN_GAMES = 10",
  "replace": "let [<Literal>] MIN_GAMES = 3",
  "caughtBy": "fewer than 10 games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-sigma-lowered",
  "file": "src/Clash.fs",
  "claim": "an outlier is 1.5 standard deviations out",
  "find": "let [<Literal>] SIGMA = 1.5",
  "replace": "let [<Literal>] SIGMA = 0.5",
  "caughtBy": "outlier",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-guard-and-to-or",
  "file": "src/Clash.fs",
  "claim": "the guard needs BOTH teams past the game count",
  "find": "        (gp a >= MIN_GAMES && gp d >= MIN_GAMES)",
  "replace": "        (gp a >= MIN_GAMES || gp d >= MIN_GAMES)",
  "caughtBy": "BOTH teams past 10 games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-bottom-band-off-by-one",
  "file": "src/Clash.fs",
  "claim": "the 26th of 30 defenses is bottom-5 and the 25th is not",
  "find": "    let defenceBottom = worse defenceHigher defence rows d < TOP_N",
  "replace": "    let defenceBottom = worse defenceHigher defence rows d <= TOP_N",
  "caughtBy": "the 26th of 30",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-one-direction-only",
  "file": "src/Clash.fs",
  "claim": "the clash is read in both directions (NBA)",
  "find": "        match best (List.choose id [ go h a; go a h ]) with\n        | Some text -> Clash text\n        | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "replace": "        match best (List.choose id [ go h a ]) with\n        | Some text -> Clash text\n        | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "caughtBy": "BOTH directions",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-nhl-penalty-kill-ascending",
  "file": "src/Clash.fs",
  "claim": "a HIGHER penalty-kill percentage is better",
  "find": "(fun (r: NhlSummaryRow) -> r.PowerPlayPct) (fun (r: NhlSummaryRow) -> r.PenaltyKillPct) true true",
  "replace": "(fun (r: NhlSummaryRow) -> r.PowerPlayPct) (fun (r: NhlSummaryRow) -> r.PenaltyKillPct) true false",
  "caughtBy": "penalty kill",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-notread-is-a-no",
  "file": "src/Clash.fs",
  "claim": "a feed that was not read is CANNOT TELL, never a no (NBA)",
  "find": "        | NotRead -> Cannot \"NBA team stats (ESPN standings via the relay; not read yet)\"",
  "replace": "        | NotRead -> NoClash \"NBA team stats (ESPN standings via the relay; not read yet)\"",
  "caughtBy": "CANNOT TELL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-season-id-off-by-one",
  "file": "src/Clash.fs",
  "claim": "the NHL season id is the start year then the end year",
  "find": "        | true, start -> Some(sprintf \"%d%d\" start (start + 1))",
  "replace": "        | true, start -> Some(sprintf \"%d%d\" start start)",
  "caughtBy": "NHL season id",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-gate-d-nba-no-note-is-a-no",
  "file": "src/Scout.fs",
  "claim": "an NBA game with no note is CANNOT TELL",
  "find": "        | None -> { Name = name; Answer = Unanswerable(sprintf \"the game's note (not served on /context/date yet; %s)\" why) }",
  "replace": "        | None -> { Name = name; Answer = DoesNotQualify(sprintf \"the game's note (not served on /context/date yet; %s)\" why) }",
  "caughtBy": "CANNOT TELL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-gate-d-marker-case-sensitive",
  "file": "src/Scout.fs",
  "claim": "the NBA Cup marker is found whatever the case",
  "find": "note.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0",
  "replace": "note.IndexOf(m, StringComparison.Ordinal) >= 0",
  "caughtBy": "whatever the case",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-gate-d-league-fixture-qualifies",
  "file": "src/Scout.fs",
  "claim": "a regular-season league fixture is a defined no",
  "find": "        { Name = name; Answer = DoesNotQualify(sprintf \"a regular-season league fixture (%s)\" competition) }",
  "replace": "        { Name = name; Answer = Qualifies(sprintf \"a regular-season league fixture (%s)\" competition) }",
  "caughtBy": "regular-season",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-shortcut-works-in-fields",
  "file": "src/Lens.fs",
  "claim": "a digit typed in a field is not a lens key",
  "find": "    if inField || modifier || drawerOpen then None",
  "replace": "    if modifier || drawerOpen then None",
  "caughtBy": "owns the key",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-shortcut-ignores-modifier",
  "file": "src/Lens.fs",
  "claim": "Ctrl-2 and Cmd-2 are the browser's tab keys",
  "find": "    if inField || modifier || drawerOpen then None",
  "replace": "    if inField || drawerOpen then None",
  "caughtBy": "modifier held",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-shortcut-works-with-drawer-open",
  "file": "src/Lens.fs",
  "claim": "with the game drawer open the digits are left alone",
  "find": "    if inField || modifier || drawerOpen then None",
  "replace": "    if inField || modifier then None",
  "caughtBy": "drawer open",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-default-is-edition",
  "file": "src/Lens.fs",
  "claim": "the default lens is the Board",
  "find": "|> Option.defaultValue Board",
  "replace": "|> Option.defaultValue Edition",
  "caughtBy": "Board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-shortcut-zero-based",
  "file": "src/Lens.fs",
  "claim": "the keys are 1-4, not 0-3",
  "find": "|> List.findIndex ((=) l) |> (+) 1 |> string",
  "replace": "|> List.findIndex ((=) l) |> (+) 0 |> string",
  "caughtBy": "Lens.shortcut",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-board-loses-draw",
  "file": "src/Lens.fs",
  "claim": "the draw is a Board section",
  "find": "    | Board -> [ \"panel-attention\"; \"my-slate\"; \"panel-draw\"; \"panel-scoreboard\" ]",
  "replace": "    | Board -> [ \"panel-attention\"; \"my-slate\"; \"panel-scoreboard\" ]",
  "caughtBy": "exactly one lens",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-key-renamed",
  "file": "src/Lens.fs",
  "claim": "the URL value for Pick'em & Intel is pickem",
  "find": "    | PickemIntel -> \"pickem\"",
  "replace": "    | PickemIntel -> \"pickemintel\"",
  "caughtBy": "URL values",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-lens-unknown-section-is-board",
  "file": "src/Lens.fs",
  "claim": "an id in no lens names no lens",
  "find": "let lensOfSection (id: string) : Lens option = all |> List.tryFind (fun l -> sections l |> List.contains id)",
  "replace": "let lensOfSection (id: string) : Lens option = all |> List.tryFind (fun l -> sections l |> List.contains id) |> Option.orElse (Some Board)",
  "caughtBy": "in no lens",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-shield-any-stored-value-is-on",
  "file": "src/Shield.fs",
  "claim": "only the exact word on is on",
  "find": "let parseStored (raw: string) : bool = raw = \"on\"",
  "replace": "let parseStored (raw: string) : bool = raw <> \"\"",
  "caughtBy": "is off",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-shield-encode-swapped",
  "file": "src/Shield.fs",
  "claim": "encode writes on for on",
  "find": "let encode (on: bool) : string = if on then \"on\" else \"off\"",
  "replace": "let encode (on: bool) : string = if on then \"off\" else \"on\"",
  "caughtBy": "Shield.encode writes",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-shield-button-text-swapped",
  "file": "src/Shield.fs",
  "claim": "the button says the state in words",
  "find": "let buttonText (on: bool) : string = if on then \"Shield: ON\" else \"Shield: Off\"",
  "replace": "let buttonText (on: bool) : string = if on then \"Shield: Off\" else \"Shield: ON\"",
  "caughtBy": "buttonText",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-shield-ribbon-loses-the-reassurance",
  "file": "src/Shield.fs",
  "claim": "the ribbon says what stays visible",
  "find": "One to Watch and where to watch stay visible.\"",
  "replace": "One to Watch stays visible.\"",
  "caughtBy": "Shield.ribbonText",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-any-word-matches",
  "file": "src/Finder.fs",
  "claim": "every word of the query must match",
  "find": "        words |> List.forall (fun w -> hay.Contains w))",
  "replace": "        words |> List.exists (fun w -> hay.Contains w))",
  "caughtBy": "every word",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-ota-keyword-dropped",
  "file": "src/Finder.fs",
  "claim": "a free-OTA game is found by OTA",
  "find": "[ \"ota\"; \"free\"; \"free ota\"; \"antenna\" ]",
  "replace": "[ \"free\"; \"antenna\" ]",
  "caughtBy": "OTA finds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-max-results-raised",
  "file": "src/Finder.fs",
  "claim": "at most 12 rows",
  "find": "let [<Literal>] MAX_RESULTS = 12",
  "replace": "let [<Literal>] MAX_RESULTS = 13",
  "caughtBy": "MAX_RESULTS",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-games-latest-first",
  "file": "src/Finder.fs",
  "claim": "games are listed by kickoff, earliest first",
  "find": "              |> List.sortBy (fun g -> g.StartTime |> Option.defaultValue System.DateTimeOffset.MaxValue)",
  "replace": "              |> List.sortByDescending (fun g -> g.StartTime |> Option.defaultValue System.DateTimeOffset.MinValue)",
  "caughtBy": "by kickoff",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-venue-not-searched",
  "file": "src/Finder.fs",
  "claim": "a venue finds its game",
  "find": "; (sportMeta g.Sport).Label; defaultArg g.Venue \"\"; defaultArg g.Streams \"\" ]",
  "replace": "; (sportMeta g.Sport).Label; defaultArg g.Streams \"\" ]",
  "caughtBy": "venue finds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-network-not-searched",
  "file": "src/Finder.fs",
  "claim": "a network finds its games",
  "find": "; (sportMeta g.Sport).Label; defaultArg g.Venue \"\"; defaultArg g.Streams \"\" ]",
  "replace": "; (sportMeta g.Sport).Label; defaultArg g.Venue \"\" ]",
  "caughtBy": "network finds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-shield-row-label-swapped",
  "file": "src/Finder.fs",
  "claim": "the shield row says which way it will flip",
  "find": "    | ShieldItem on -> if on then \"Turn the Spoiler Shield off\" else \"Turn the Spoiler Shield on\"",
  "replace": "    | ShieldItem on -> if on then \"Turn the Spoiler Shield on\" else \"Turn the Spoiler Shield off\"",
  "caughtBy": "which way",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-finder-draw-name-not-searched",
  "file": "src/Finder.fs",
  "claim": "a tennis draw is found by its tournament name",
  "find": "        | DrawItem(_, name) -> [ name; \"tennis\"; \"draw\" ]",
  "replace": "        | DrawItem(_, _) -> [ \"tennis\"; \"draw\" ]",
  "caughtBy": "tournament name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-filter-watchable-ignores-services",
  "file": "src/Scoreboard.fs",
  "claim": "a game on a service the viewer has is watchable",
  "find": "            | Broadcast.FreeOTA _ | Broadcast.CoveredBy _ -> true",
  "replace": "            | Broadcast.FreeOTA _ -> true\n            | Broadcast.CoveredBy _ -> false",
  "caughtBy": "service the viewer HAS",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-filter-watchable-drops-free",
  "file": "src/Scoreboard.fs",
  "claim": "a free over-the-air game is watchable with no services",
  "find": "            | Broadcast.FreeOTA _ | Broadcast.CoveredBy _ -> true",
  "replace": "            | Broadcast.CoveredBy _ -> true\n            | Broadcast.FreeOTA _ -> false",
  "caughtBy": "free over-the-air game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-filter-watchable-counts-add-ons",
  "file": "src/Scoreboard.fs",
  "claim": "a game that needs a service the viewer lacks is not watchable",
  "find": "            | Broadcast.RequiresAddOn _ | Broadcast.RegionalOnly _ | Broadcast.UnmappedOnly _ | Broadcast.NoBroadcast -> false",
  "replace": "            | Broadcast.RegionalOnly _ | Broadcast.UnmappedOnly _ | Broadcast.NoBroadcast -> false\n            | Broadcast.RequiresAddOn _ -> true",
  "caughtBy": "needs a service",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-filter-myslate-matches-everything",
  "file": "src/Scoreboard.fs",
  "claim": "a pinned game matches and an unpinned one does not",
  "find": "        | FilterMySlate -> Set.contains g.Id ctx.Pinned",
  "replace": "        | FilterMySlate -> true",
  "caughtBy": "pinned game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-market-tab-always",
  "file": "src/Dossier.fs",
  "claim": "Market & Model is offered only when there is something to show",
  "find": "      if f.HasMarket then yield Market",
  "replace": "      yield Market",
  "caughtBy": "Market & Model is offered only",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-lineups-needs-both",
  "file": "src/Dossier.fs",
  "claim": "Lineups & Venue needs a lineup OR a venue",
  "find": "      if f.HasLineup || f.HasVenue || f.HasAvailability then yield LineupsVenue",
  "replace": "      if f.HasLineup && f.HasVenue || f.HasAvailability then yield LineupsVenue",
  "caughtBy": "hidden only when a game has NEITHER",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-lineups-ignores-lineup",
  "file": "src/Dossier.fs",
  "claim": "a lineup alone is enough",
  "find": "      if f.HasLineup || f.HasVenue || f.HasAvailability then yield LineupsVenue",
  "replace": "      if f.HasVenue || f.HasAvailability then yield LineupsVenue",
  "caughtBy": "lineup alone",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-step-no-wrap",
  "file": "src/Dossier.fs",
  "claim": "Prev and Next wrap",
  "find": "    if count <= 0 then 0 else (((index + delta) % count) + count) % count",
  "replace": "    if count <= 0 then 0 else max 0 (min (count - 1) (index + delta))",
  "caughtBy": "wraps",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-position-zero-based",
  "file": "src/Dossier.fs",
  "claim": "the position counts from one",
  "find": "let positionText (index: int) (count: int) : string = sprintf \"%d / %d\" (index + 1) count",
  "replace": "let positionText (index: int) (count: int) : string = sprintf \"%d / %d\" index count",
  "caughtBy": "counts from one",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-close-keeps-game",
  "file": "src/Dossier.fs",
  "claim": "closing clears ?game=",
  "find": "let closedSearch (search: string) : string = Desk.withoutQueryParam search \"game\"",
  "replace": "let closedSearch (search: string) : string = search",
  "caughtBy": "removes ?game=",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-deeplink-keeps-lens",
  "file": "src/Dossier.fs",
  "claim": "the deep link is the date and the game",
  "find": "    Desk.withQueryParam (if slateDate = \"\" then \"\" else \"?date=\" + slateDate) \"game\" gameId",
  "replace": "    Desk.withQueryParam (if slateDate = \"\" then \"\" else \"?date=\" + slateDate + \"&lens=board\") \"game\" gameId",
  "caughtBy": "nothing else",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-sealed-note-drops-final",
  "file": "src/Dossier.fs",
  "claim": "the sealed note names when the debrief opens",
  "find": "let sealedNote : string = \"The post-game debrief and drama trace open when this game is final. Until then they stay sealed.\"",
  "replace": "let sealedNote : string = \"The post-game debrief and drama trace stay sealed.\"",
  "caughtBy": "until the game is final",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-ucl-cut-moved",
  "file": "src/Tables.fs",
  "claim": "the UEFA lines are after 8, 16 and 24, where the feed's own notes change (re-anchored 2026-12-05 for the owner ruling \"Zones from the feed\"; it moved the hard-coded 8 and 24, it now moves the lines the feed's notes drew)",
  "find": "ofUcl games cut rows",
  "replace": "ofUcl games (cut |> List.map (fun r -> r + 1)) rows",
  "caughtBy": "dashed lines after 8, 16 and 24",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-epl-lines-dropped",
  "file": "src/Tables.fs",
  "claim": "the Premier League table is drawn without the lines its own zone notes give (4, 5 and 17)",
  "find": "ofEpl games cut rows",
  "replace": "ofEpl games [] rows",
  "caughtBy": "Tables.build EPL: the dashed lines are after 4, 5 and 17",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-zone-line-below-the-change",
  "file": "src/Tables.fs",
  "claim": "a zone line falls under the first place of the next zone instead of after the last place of the one above it (Stakes.linesOf's Above read as Below)",
  "find": "Stakes.linesOf zones |> List.map (fun l -> l.Above.Rank)",
  "replace": "Stakes.linesOf zones |> List.map (fun l -> l.Below.Rank)",
  "caughtBy": "Tables.build EPL: the dashed lines are after 4, 5 and 17",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-zone-lines-ignored",
  "file": "src/Tables.fs",
  "claim": "a soccer table decodes its zone notes and then draws no line from them",
  "find": "| Ok zones -> Ok(rows, Stakes.linesOf zones |> List.map (fun l -> l.Above.Rank))",
  "replace": "| Ok _ -> Ok(rows, [])",
  "caughtBy": "Tables.build EPL: the dashed lines are after 4, 5 and 17",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-zone-decode-swallowed",
  "file": "src/Tables.fs",
  "claim": "a soccer body whose zone notes cannot be read is drawn as a table with its lines quietly missing, instead of a named refusal",
  "find": "match zonesFromString body with\n        | Error why -> Error(sprintf \"zone notes: %s\" why)",
  "replace": "match zonesFromString body with\n        | Error _ -> Ok(rows, [])",
  "caughtBy": "a soccer body whose zone notes cannot be read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-order-check-counts-only",
  "file": "src/Tables.fs",
  "claim": "the check that the table's order and its ranks name the same clubs in the same places compares only how many there are",
  "find": "| Ok zones when (zones |> List.map (fun z -> z.Team)) <> (rows |> List.map (fun r -> r.Team)) ->",
  "replace": "| Ok zones when List.length zones <> List.length rows ->",
  "caughtBy": "a soccer body whose order and ranks disagree",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-nhl-sort-ascending",
  "file": "src/Tables.fs",
  "claim": "NHL rows are ordered by points, highest first",
  "find": "            |> List.sortBy (fun r -> (-r.Points, r.GamesPlayed, r.Team))",
  "replace": "            |> List.sortBy (fun r -> (r.Points, r.GamesPlayed, r.Team))",
  "caughtBy": "ordered by points",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-nba-sorted-backwards",
  "file": "src/Tables.fs",
  "claim": "NBA rows run from seed 1",
  "find": "Columns = [ \"W-L\"; \"PCT\"; \"GB\"; \"DIFF\"; \"L10\" ]\n          CutlineAfter = []\n          Rows =\n            rs\n            |> List.sortBy (fun r -> r.Seed)",
  "replace": "Columns = [ \"W-L\"; \"PCT\"; \"GB\"; \"DIFF\"; \"L10\" ]\n          CutlineAfter = []\n          Rows =\n            rs\n            |> List.sortByDescending (fun r -> r.Seed)",
  "caughtBy": "ranked by seed from 1",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-team-match-is-substring",
  "file": "src/Tables.fs",
  "claim": "a team name matches by whole word, not substring",
  "find": "    g <> \"\" && r <> \"\" && (g = r || r.EndsWith(\" \" + g) || g.EndsWith(\" \" + r) || r.StartsWith(g + \" \") || g.StartsWith(r + \" \"))",
  "replace": "    g <> \"\" && (g = r || r.Contains g || g.Contains r)",
  "caughtBy": "whole-word suffix",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-tonight-ignores-league",
  "file": "src/Tables.fs",
  "claim": "a Tonight pill is a game of that league",
  "find": "    match games |> List.filter (fun g -> g.Sport = sportOf league && (names g.Home || names g.Away)) with",
  "replace": "    match games |> List.filter (fun g -> (names g.Home || names g.Away)) with",
  "caughtBy": "game of THAT league",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-tonight-picks-first-of-two",
  "file": "src/Tables.fs",
  "claim": "a team named by two games has no pill",
  "find": "    | [ g ] -> Some g.Id\n    | _ -> None",
  "replace": "    | g :: _ -> Some g.Id\n    | [] -> None",
  "caughtBy": "two of the slate's games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-default-league-ucl",
  "file": "src/Tables.fs",
  "claim": "with no game at all the first tab is the NBA",
  "find": "    all |> List.tryFind (fun l -> games |> List.exists (fun g -> g.Sport = sportOf l)) |> Option.defaultValue Nba",
  "replace": "    all |> List.tryFind (fun l -> games |> List.exists (fun g -> g.Sport = sportOf l)) |> Option.defaultValue Ucl",
  "caughtBy": "no game at all",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-gd-unsigned",
  "file": "src/Tables.fs",
  "claim": "the goal difference is signed",
  "find": "let private signed (n: int) = if n > 0 then sprintf \"+%d\" n else string n",
  "replace": "let private signed (n: int) = string n",
  "caughtBy": "signed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nba-empty-accepted",
  "file": "src/Standings.fs",
  "claim": "an NBA table with no entries is an error, never an empty table",
  "find": "        | [], _ -> Decode.fail \"the NBA table has no entries\"",
  "replace": "        | [], _ -> Decode.succeed []",
  "caughtBy": "NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nba-duplicates-accepted",
  "file": "src/Standings.fs",
  "claim": "two NBA rows answering to one name fail the whole table",
  "find": "        | _, names -> Decode.fail (sprintf \"more than one NBA row answers to: %s\" (String.concat \", \" names)))",
  "replace": "        | _, _ -> Decode.succeed rows)",
  "caughtBy": "NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nhl-empty-accepted",
  "file": "src/Standings.fs",
  "claim": "an NHL table with no entries is an error",
  "find": "        | [], _ -> Decode.fail \"the NHL table has no entries\"",
  "replace": "        | [], _ -> Decode.succeed []",
  "caughtBy": "NHL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nhl-duplicates-accepted",
  "file": "src/Standings.fs",
  "claim": "two NHL rows answering to one name fail the whole table",
  "find": "        | _, names -> Decode.fail (sprintf \"more than one NHL row answers to: %s\" (String.concat \", \" names)))",
  "replace": "        | _, _ -> Decode.succeed rows)",
  "caughtBy": "NHL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nhl-summary-empty-accepted",
  "file": "src/Standings.fs",
  "claim": "an NHL team summary with no entries is an error",
  "find": "        | [], _ -> Decode.fail \"the NHL team summary has no entries\"",
  "replace": "        | [], _ -> Decode.succeed []",
  "caughtBy": "summary",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-nhl-summary-duplicates-accepted",
  "file": "src/Standings.fs",
  "claim": "two NHL summary rows answering to one name fail the whole table",
  "find": "        | _, names -> Decode.fail (sprintf \"more than one NHL summary row answers to: %s\" (String.concat \", \" names)))",
  "replace": "        | _, _ -> Decode.succeed rows)",
  "caughtBy": "summary",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-mls-empty-accepted",
  "file": "src/Standings.fs",
  "claim": "an MLS table with no entries is an error",
  "find": "        | [], _ -> Decode.fail \"the MLS table has no entries\"",
  "replace": "        | [], _ -> Decode.succeed []",
  "caughtBy": "MLS",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-mls-duplicates-accepted",
  "file": "src/Standings.fs",
  "claim": "two MLS rows answering to one name fail the whole table",
  "find": "        | _, names -> Decode.fail (sprintf \"more than one MLS row answers to: %s\" (String.concat \", \" names)))",
  "replace": "        | _, _ -> Decode.succeed rows)",
  "caughtBy": "MLS",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-standings-missing-stat-is-zero",
  "file": "src/Standings.fs",
  "claim": "a missing stat is an error naming the stat, never zero (rich decoder)",
  "find": "    | None -> Error(sprintf \"stat \\\"%s\\\" is missing\" name)",
  "replace": "    | None -> Ok 0",
  "caughtBy": "missing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-named-condition-not-first",
  "file": "src/Edition.fs",
  "claim": "a live game in a named late-game state leads over a plain live game",
  "find": "Some(if c.NamedCondition then (1, LiveNamedCondition) else (2, LiveGame))",
  "replace": "Some(2, LiveGame)",
  "caughtBy": "Edition.chooseLead: a live game in a named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-final-leads-without-debrief",
  "file": "src/Edition.fs",
  "claim": "a final with nothing to say can lead",
  "find": "if c.HasDebrief then Some(4, RecentFinal) else None",
  "replace": "Some(4, RecentFinal)",
  "caughtBy": "Edition.chooseLead: a final leads only",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-upcoming-above-live",
  "file": "src/Edition.fs",
  "claim": "an upcoming game outranks a live one",
  "find": "| Scheduled -> Some(3, UpcomingGame)",
  "replace": "| Scheduled -> Some(1, UpcomingGame)",
  "caughtBy": "Edition.chooseLead: a live game beats an upcoming",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-national-before-free",
  "file": "src/Edition.fs",
  "claim": "national TV is asked before free over the air",
  "find": "(not c.FreeOta, not c.NationalTv, start c.Game, c.Game.Id)",
  "replace": "(not c.NationalTv, not c.FreeOta, start c.Game, c.Game.Id)",
  "caughtBy": "Edition.chooseLead: inside a tier",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-no-id-tiebreak",
  "file": "src/Edition.fs",
  "claim": "two games at the same hour have no deterministic order",
  "find": "start c.Game, c.Game.Id))",
  "replace": "start c.Game, \"\"))",
  "caughtBy": "Edition.chooseLead: inside a tier",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-finals-oldest-first",
  "file": "src/Edition.fs",
  "claim": "the oldest final leads",
  "find": "compare (defaultArg b.Game.FinalizedAt \"\") (defaultArg a.Game.FinalizedAt \"\")",
  "replace": "compare (defaultArg a.Game.FinalizedAt \"\") (defaultArg b.Game.FinalizedAt \"\")",
  "caughtBy": "Edition.chooseLead: a final leads only",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-desk-filter-adds-briefs",
  "file": "src/Edition.fs",
  "claim": "the Desk & Night Owl pill also shows the reader",
  "find": "        | DeskNightOwl -> [ \"panel-desk-note\" ]",
  "replace": "        | DeskNightOwl -> [ \"panel-desk-note\"; \"panel-briefs\" ]",
  "caughtBy": "Edition.shownSections: each filter shows exactly",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-hero-on-debriefs",
  "file": "src/Edition.fs",
  "claim": "the lead story shows on the debriefs pill",
  "find": "let heroShown (f: Filter) : bool = f = Full || f = LeadPicks",
  "replace": "let heroShown (f: Filter) : bool = f = Full || f = LeadPicks || f = Debriefs",
  "caughtBy": "Edition.heroShown",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-heading-not-always",
  "file": "src/Edition.fs",
  "claim": "the heading and pills are not in every filter",
  "find": "    \"panel-edition\"\n    :: (match f with",
  "replace": "    (match f with",
  "caughtBy": "Edition.shownSections",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-phase-live-says-final",
  "file": "src/Edition.fs",
  "claim": "a live game is labelled Final",
  "find": "    | InProgress _ -> \"Live\"\n    | Scheduled -> \"Upcoming\"",
  "replace": "    | InProgress _ -> \"Final\"\n    | Scheduled -> \"Upcoming\"",
  "caughtBy": "Edition.phaseLabel",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-reader-smallest-sport-first",
  "file": "src/Edition.fs",
  "claim": "the reader leads with the sport with the fewest briefs",
  "find": "(-(Map.find label counts), label,",
  "replace": "((Map.find label counts), label,",
  "caughtBy": "Edition.readerOrder",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-reader-filter-inverted",
  "file": "src/Edition.fs",
  "claim": "the sport filter keeps every sport but the chosen one",
  "find": "| Some label -> items |> List.filter (fun i -> (sportMeta i.Game.Sport).Label = label)",
  "replace": "| Some label -> items |> List.filter (fun i -> (sportMeta i.Game.Sport).Label <> label)",
  "caughtBy": "Edition.readerFilter",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-sport-pills-repeat",
  "file": "src/Edition.fs",
  "claim": "a sport appears once per brief in the filter pills",
  "find": "readerOrder items |> List.map (fun i -> (sportMeta i.Game.Sport).Label) |> List.distinct",
  "replace": "readerOrder items |> List.map (fun i -> (sportMeta i.Game.Sport).Label)",
  "caughtBy": "Edition.readerSports",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-two-pills-one-key",
  "file": "src/Edition.fs",
  "claim": "two pills share a key",
  "find": "    | Debriefs -> \"debriefs\"",
  "replace": "    | Debriefs -> \"briefs\"",
  "caughtBy": "Edition.filters",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-allowed-reads-scored",
  "file": "src/Splits.fs",
  "claim": "the NBA's PPG allowed row shows points scored",
  "find": "row \"PPG allowed\" (fun r -> sprintf \"%.1f\" r.AvgPointsAgainst)",
  "replace": "row \"PPG allowed\" (fun r -> sprintf \"%.1f\" r.AvgPointsFor)",
  "caughtBy": "Splits NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nhl-pk-reads-pp",
  "file": "src/Splits.fs",
  "claim": "the NHL's penalty-kill row shows the power play",
  "find": "sprintf \"%.1f%%\" (r.PenaltyKillPct * 100.0)",
  "replace": "sprintf \"%.1f%%\" (r.PowerPlayPct * 100.0)",
  "caughtBy": "Splits NHL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-credited-to-nhl",
  "file": "src/Splits.fs",
  "claim": "the NBA block is credited to the wrong source",
  "find": "\"ESPN\",",
  "replace": "\"NHL.com\",",
  "caughtBy": "Splits NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-not-read-is-silent",
  "file": "src/Splits.fs",
  "claim": "a feed not yet read draws no note",
  "find": "| Clash.NotRead -> Cannot \"NBA team stats (not read yet)\"",
  "replace": "| Clash.NotRead -> NotApplicable",
  "caughtBy": "was not read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-failed-table-is-silent",
  "file": "src/Splits.fs",
  "claim": "a failed NBA table draws no note",
  "find": "| Clash.Answered(Clash.Failed why, _) -> Cannot(sprintf \"NBA team stats (%s)\" why)",
  "replace": "| Clash.Answered(Clash.Failed _, _) -> NotApplicable",
  "caughtBy": "a table that failed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-other-sports-claim-a-block",
  "file": "src/Splits.fs",
  "claim": "a sport with no feed gets a block that says nothing",
  "find": "        | Clash.Answered(_, Clash.Loaded rows) -> nhl rows home away\n    | _ -> NotApplicable",
  "replace": "        | Clash.Answered(_, Clash.Loaded rows) -> nhl rows home away\n    | _ -> Cannot \"no feed\"",
  "caughtBy": "no decoded team-stat feed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-record-reversed",
  "file": "src/Splits.fs",
  "claim": "the NBA record is printed losses-wins",
  "find": "sprintf \"%d-%d\" r.Wins r.Losses",
  "replace": "sprintf \"%d-%d\" r.Losses r.Wins",
  "caughtBy": "Splits NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-nba-diff-unsigned",
  "file": "src/Splits.fs",
  "claim": "the point difference loses its sign",
  "find": "sprintf \"%+.1f\" r.Diff",
  "replace": "sprintf \"%.1f\" r.Diff",
  "caughtBy": "Splits NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-tap-at-1024-opens",
  "file": "src/Dossier.fs",
  "claim": "a tap opens the Dossier at 1024 px too",
  "find": "viewportWidth < TAP_OPENS_BELOW_PX &&",
  "replace": "viewportWidth <= TAP_OPENS_BELOW_PX &&",
  "caughtBy": "Dossier.tapOpens: a plain tap",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-tap-ignores-interactive",
  "file": "src/Dossier.fs",
  "claim": "a tap on a button also opens the Dossier",
  "find": "&& not onInteractive &&",
  "replace": "&&",
  "caughtBy": "Dossier.tapOpens: a tap on a link",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-tap-ignores-selection",
  "file": "src/Dossier.fs",
  "claim": "a tap that ends a selection opens the Dossier",
  "find": "&& not selectingText",
  "replace": "",
  "caughtBy": "Dossier.tapOpens: a tap that ends",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-tap-never-narrow",
  "file": "src/Dossier.fs",
  "claim": "a tap never opens it on a narrow screen",
  "find": "viewportWidth < TAP_OPENS_BELOW_PX &&",
  "replace": "viewportWidth > TAP_OPENS_BELOW_PX &&",
  "caughtBy": "Dossier.tapOpens",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-dossier-tap-threshold-1280",
  "file": "src/Dossier.fs",
  "claim": "the tap threshold is 1280",
  "find": "let [<Literal>] TAP_OPENS_BELOW_PX = 1024.0",
  "replace": "let [<Literal>] TAP_OPENS_BELOW_PX = 1280.0",
  "caughtBy": "Dossier.TAP_OPENS_BELOW_PX",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-calendar-slate-counts-skipped-as-written",
  "file": "src/Calendar.fs",
  "claim": "the slate file counts games it left out as written",
  "find": "Some(wrapCalendar (List.concat events), List.length events, List.length games - List.length events)",
  "replace": "Some(wrapCalendar (List.concat events), List.length events, 0)",
  "caughtBy": "Calendar.toIcsSlate: a game with no kickoff",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-calendar-slate-empty-is-a-file",
  "file": "src/Calendar.fs",
  "claim": "nothing with a kickoff still produces a file",
  "find": "    if events.IsEmpty then None\n    else Some(wrapCalendar",
  "replace": "    if false then None\n    else Some(wrapCalendar",
  "caughtBy": "Calendar.toIcsSlate: nothing with a kickoff",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-calendar-slate-drops-last-event",
  "file": "src/Calendar.fs",
  "claim": "the slate file drops its last event",
  "find": "(List.concat events), List.length events",
  "replace": "(List.concat (List.truncate (max 1 (List.length events - 1)) events)), List.length events",
  "caughtBy": "Calendar.toIcsSlate: one VCALENDAR",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-lede-abbreviation-ends-sentence",
  "file": "src/Edition.fs",
  "claim": "an abbreviation ends the sentence",
  "find": "&& (t.[i] <> '.' || wordBefore i >= 3 || (i > 0 && not (System.Char.IsLetter t.[i - 1])))",
  "replace": "&& true",
  "caughtBy": "Edition.splitLede: an abbreviation",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-lede-ignores-question-marks",
  "file": "src/Edition.fs",
  "claim": "a question mark does not end a sentence",
  "find": "(t.[i] = '.' || t.[i] = '!' || t.[i] = '?')",
  "replace": "(t.[i] = '.' || t.[i] = '!')",
  "caughtBy": "Edition.splitLede: a question",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-lede-loses-its-full-stop",
  "file": "src/Edition.fs",
  "claim": "the lede loses its final punctuation",
  "find": "Some i -> (t.Substring(0, i + 1), t.Substring(i + 2).Trim())",
  "replace": "Some i -> (t.Substring(0, i), t.Substring(i + 2).Trim())",
  "caughtBy": "Edition.splitLede: the first sentence",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-edition-lede-no-ending-drops-text",
  "file": "src/Edition.fs",
  "claim": "a brief with no sentence end has an empty lede",
  "find": "    | None -> (t, \"\")",
  "replace": "    | None -> (\"\", t)",
  "caughtBy": "Edition.splitLede: one sentence",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-gives-nba-a-block",
  "file": "src/Splits.fs",
  "claim": "the NBA also gets a second standings block",
  "find": "Tables.sportOf l = sport && l <> Tables.Nba",
  "replace": "Tables.sportOf l = sport",
  "caughtBy": "Splits.standingsFor: the NBA",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-source-always-espn",
  "file": "src/Splits.fs",
  "claim": "the NHL standings are credited to ESPN",
  "find": "match sport with Sport.NHL -> \"NHL.com\" | _ -> \"ESPN\"",
  "replace": "\"ESPN\"",
  "caughtBy": "Splits.standingsFor NHL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-place-without-conference",
  "file": "src/Splits.fs",
  "claim": "a conference table's rank loses its conference",
  "find": "if sections.Length > 1 then sprintf",
  "replace": "if false then sprintf",
  "caughtBy": "Splits.standingsFor NHL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-failed-reason-lost",
  "file": "src/Splits.fs",
  "claim": "a failed table's own reason is dropped",
  "find": "| StandingsFailed why -> Cannot(sprintf \"%s standings (%s)\" (Tables.label league) why)",
  "replace": "| StandingsFailed _ -> Cannot(sprintf \"%s standings\" (Tables.label league))",
  "caughtBy": "Splits.standingsFor: a failed table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-unknown-team-unnamed",
  "file": "src/Splits.fs",
  "claim": "an unknown team is not named in the reason",
  "find": "| [] -> Error(sprintf \"%s is not in the table\" team)",
  "replace": "| [] -> Error \"not in the table\"",
  "caughtBy": "Splits.standingsFor: an unknown team",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-teammatches-no-short-name",
  "file": "src/Tables.fs",
  "claim": "a slate's full club name no longer finds the table's short name",
  "find": " || g.StartsWith(r + \" \"))",
  "replace": ")",
  "caughtBy": "Tables.teamMatches: the slate's full club name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-teammatches-prefix-without-word-break",
  "file": "src/Tables.fs",
  "claim": "a club matches any name it merely starts with",
  "find": "|| g.StartsWith(r + \" \"))",
  "replace": "|| g.StartsWith r)",
  "caughtBy": "Tables.teamMatches: the slate's full club name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-soccer-goals-reversed",
  "file": "src/Tables.fs",
  "claim": "a soccer table's goals are printed against-for",
  "find": "signed (r.GoalsFor - r.GoalsAgainst); string r.Points; sprintf \"%d-%d\" r.GoalsFor r.GoalsAgainst ]",
  "replace": "signed (r.GoalsFor - r.GoalsAgainst); string r.Points; sprintf \"%d-%d\" r.GoalsAgainst r.GoalsFor ]",
  "caughtBy": "Splits.standingsFor EPL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-championship-convention-flipped",
  "file": "src/Desk.fs",
  "claim": "the EFL Championship is written away first with an @",
  "find": "    | Sport.EFLChampionship -> { Label = \"EFL Championship\"; Matchup = HomeVersusAway;",
  "replace": "    | Sport.EFLChampionship -> { Label = \"EFL Championship\"; Matchup = AwayAtHome;",
  "caughtBy": "read home first, with a v",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-league-one-label-resolves-wrong",
  "file": "src/Desk.fs",
  "claim": "the relay's \"EFL League One\" resolves to the League Two case",
  "find": "    | \"EFL League One\" -> Sport.EFLLeagueOne",
  "replace": "    | \"EFL League One\" -> Sport.EFLLeagueTwo",
  "caughtBy": "each resolve to their own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-league-two-not-soccer",
  "file": "src/Desk.fs",
  "claim": "the EFL League Two is not flagged as football",
  "find": "    | Sport.EFLLeagueTwo -> { Label = \"EFL League Two\"; Matchup = HomeVersusAway; IsSoccer = true;",
  "replace": "    | Sport.EFLLeagueTwo -> { Label = \"EFL League Two\"; Matchup = HomeVersusAway; IsSoccer = false;",
  "caughtBy": "each resolve to their own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-live-key-mistyped",
  "file": "src/LiveScore.fs",
  "claim": "the EFL Championship asks the relay for its name lower-cased",
  "find": "    | Sport.EFLChampionship -> Some \"eflchamp\"",
  "replace": "    | Sport.EFLChampionship -> Some \"eflchampionship\"",
  "caughtBy": "ask for the relay's keys",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-colours-only-league-one",
  "file": "src/TeamColours.fs",
  "claim": "only League One reads the EFL registry",
  "find": "    | \"EFL Championship\" | \"EFL League One\" | \"EFL League Two\" -> \"EFL Cup\"",
  "replace": "    | \"EFL League One\" -> \"EFL Cup\"",
  "caughtBy": "all three EFL leagues",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-colours-registry-leaks",
  "file": "src/TeamColours.fs",
  "claim": "every league reads the EFL registry",
  "find": "    | other -> other",
  "replace": "    | _ -> \"EFL Cup\"",
  "caughtBy": "does not borrow",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-league-is-a-tournament",
  "file": "src/Scout.fs",
  "claim": "an EFL league fixture is a tournament match",
  "find": "    | Sport.FACup | Sport.EFLCup | Sport.EFLTrophy | Sport.FIFAWorldCup\n",
  "replace": "    | Sport.FACup | Sport.EFLCup | Sport.EFLTrophy | Sport.FIFAWorldCup | Sport.EFLChampionship\n",
  "caughtBy": "Gate D: the three EFL leagues each answer no",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-golazo-key-collides",
  "file": "src/Broadcast.fs",
  "claim": "Golazo's key is another service's",
  "find": "Key = \"golazo\"; Label = \"CBS Sports Golazo\"",
  "replace": "Key = \"tubi\"; Label = \"CBS Sports Golazo\"",
  "caughtBy": "Golazo is a free service",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-golazo-not-free",
  "file": "src/Broadcast.fs",
  "claim": "Golazo is priced as a subscription service",
  "find": "WatchUrl = \"https://www.cbs.com/live-tv/stream/golazo/\"; IsFreeOTA = true",
  "replace": "WatchUrl = \"https://www.cbs.com/live-tv/stream/golazo/\"; IsFreeOTA = false",
  "caughtBy": "Golazo is a free service",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-golazo-bare-name-unmapped",
  "file": "src/Broadcast.fs",
  "claim": "the bare outlet name Golazo is not recognised",
  "find": "          \"Golazo\", Golazo\n",
  "replace": "",
  "caughtBy": "\"Golazo\" and \"CBS Sports Network\" resolve",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbs-sports-network-unmapped",
  "file": "src/Broadcast.fs",
  "claim": "CBS Sports Network is not recognised as CBSSN",
  "find": "          \"CBS Sports Network\", CBSSN\n",
  "replace": "",
  "caughtBy": "\"Golazo\" and \"CBS Sports Network\" resolve",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-golazo-full-name-unmapped",
  "file": "src/Broadcast.fs",
  "claim": "CBS Sports Golazo is not recognised",
  "find": "          \"CBS Sports Golazo\", Golazo\n",
  "replace": "",
  "caughtBy": "the exact spellings",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-wolves-missing",
  "file": "src/EflListings.fs",
  "claim": "Wolves is not the same club as Wolverhampton Wanderers",
  "find": "          \"Wolves\", \"Wolverhampton Wanderers\"\n",
  "replace": "",
  "caughtBy": "Wolves / Wolverhampton / Wolverhampton Wanderers are one club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-wrexham-missing",
  "file": "src/EflListings.fs",
  "claim": "Wrexham is not the same club as Wrexham AFC",
  "find": "          \"Wrexham\", \"Wrexham AFC\"\n",
  "replace": "",
  "caughtBy": "Wrexham / Wrexham AFC",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-barnet-missing",
  "file": "src/EflListings.fs",
  "claim": "Barnet F.C. is not Barnet",
  "find": "          \"Barnet F.C.\", \"Barnet\"\n",
  "replace": "",
  "caughtBy": "Barnet F.C. (World Soccer Talk's spelling) is Barnet",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-unlisted-defaults-to-paramount",
  "file": "src/EflListings.fs",
  "claim": "a match no source lists is given Paramount+",
  "find": "    | [] -> g\n    | added ->",
  "replace": "    | [] -> { g with Streams = Some PARAMOUNT }\n    | added ->",
  "caughtBy": "returned unchanged",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-wst-any-service-is-paramount",
  "file": "src/EflListings.fs",
  "claim": "a WST row with any service is read as Paramount+",
  "find": "if List.contains \"Paramount+\" services then yield PARAMOUNT",
  "replace": "if not services.IsEmpty then yield PARAMOUNT",
  "caughtBy": "vMVPD services",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-snapshot-never-stale",
  "file": "src/EflListings.fs",
  "claim": "a snapshot never goes stale",
  "find": "(now - at).TotalHours <= MAX_AGE_HOURS",
  "replace": "(now - at).TotalHours <= 100000.0",
  "caughtBy": "older than 48 hours",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-snapshot-from-the-future-believed",
  "file": "src/EflListings.fs",
  "claim": "a snapshot from the future is believed",
  "find": " && (at - now).TotalHours <= 1.0",
  "replace": "",
  "caughtBy": "from the future",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-day-exact-only",
  "file": "src/EflListings.fs",
  "claim": "a listing matches only its own day",
  "find": "let near = [ FieldDay.shift -1 day; day; FieldDay.shift 1 day ]",
  "replace": "let near = [ day ]",
  "caughtBy": "the day it names and the day either side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-cbs-null-tv-adds-paramount",
  "file": "src/EflListings.fs",
  "claim": "a CBS listing with no tv adds Paramount+",
  "find": "if (match e.Tv with Some t -> t.Trim() <> \"\" | None -> false) then",
  "replace": "if true then",
  "caughtBy": "CBS Sports' tv decides",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-golazo-constant-wrong",
  "file": "src/EflListings.fs",
  "claim": "Roku and Pluto add the wrong outlet",
  "find": "let [<Literal>] GOLAZO = \"Golazo\"",
  "replace": "let [<Literal>] GOLAZO = \"Paramount+\"",
  "caughtBy": "Roku or Pluto programme",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-channel-order-reversed",
  "file": "src/EflListings.fs",
  "claim": "the outlets are listed Golazo first",
  "find": "let private order = [ CBSSN; PARAMOUNT; GOLAZO ]",
  "replace": "let private order = [ GOLAZO; PARAMOUNT; CBSSN ]",
  "caughtBy": "overlays both, in the order CBSSN, Paramount+",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-home-away-interchangeable",
  "file": "src/EflListings.fs",
  "claim": "home and away are interchangeable",
  "find": "l.Home = home && l.Away = away && List.contains l.Day near",
  "replace": "((l.Home = home && l.Away = away) || (l.Home = away && l.Away = home)) && List.contains l.Day near",
  "caughtBy": "home and away are not interchangeable",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-applies-to-every-sport",
  "file": "src/EflListings.fs",
  "claim": "the overlay applies to every sport",
  "find": "    | _ -> false\n\nlet private order",
  "replace": "    | _ -> true\n\nlet private order",
  "caughtBy": "only the EFL competitions are touched",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-relay-outlets-dropped",
  "file": "src/EflListings.fs",
  "claim": "the overlay replaces what the relay served",
  "find": "let merged = existing @ (added |> List.filter (fun a -> not (List.contains a existing)))",
  "replace": "let merged = added",
  "caughtBy": "withStreams adds the outlets AFTER",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-golazo-pluto-dropped",
  "file": "src/EflListings.fs",
  "claim": "Pluto's Golazo guide adds nothing (only Roku's is read)",
  "find": "for e in roku @ pluto do",
  "replace": "for e in roku do",
  "caughtBy": "17 rows with both teams",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-preston-missing",
  "file": "src/EflListings.fs",
  "claim": "Preston is not the same club as Preston North End",
  "find": "          \"Preston\", \"Preston North End\"\n",
  "replace": "",
  "caughtBy": "Burnley v Preston (Dec 6)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-swapped-never-named",
  "file": "src/EflCensus.fs",
  "claim": "home and away exchanged is never named: it falls through to the name checks",
  "find": "elif efl |> List.exists (joins { l with Home = l.Away; Away = l.Home }) then",
  "replace": "elif false then",
  "caughtBy": "home and away exchanged is Swapped",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-no-slate-day-judged",
  "file": "src/EflCensus.fs",
  "claim": "a day the slate does not reach is judged as a miss",
  "find": "if not reaches then",
  "replace": "if false then",
  "caughtBy": "a day the slate does not reach is NoSlateForDay",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-other-sport-is-joined",
  "file": "src/EflCensus.fs",
  "claim": "a Serie A programme with the same clubs counts as an EFL join",
  "find": "| Some g -> OtherSport g.Sport",
  "replace": "| Some g -> Joined g.Sport",
  "caughtBy": "is OtherSport, left alone",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-listings-counted-per-capture",
  "file": "src/EflCensus.fs",
  "claim": "the same fixture in every capture is counted again",
  "find": "listings |> List.distinct |> List.map (fun l -> { Listing = l; Outcome = classify games l })",
  "replace": "listings |> List.map (fun l -> { Listing = l; Outcome = classify games l })",
  "caughtBy": "is ONE listing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-one-name-names-the-wrong-club",
  "file": "src/EflCensus.fs",
  "claim": "the unknown name reported is the other club's",
  "find": "| true, false -> OneNameUnknown l.Away",
  "replace": "| true, false -> OneNameUnknown l.Home",
  "caughtBy": "is OneNameUnknown and names the listing's spelling",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-no-slate-needs-action",
  "file": "src/EflCensus.fs",
  "claim": "a day past the slate counts as needing action",
  "find": "| Joined _ | OtherSport _ | NoSlateForDay | BothKnownNotPaired | NeitherKnown | RepeatAiring _ | OtherCompetition _ -> false",
  "replace": "| NoSlateForDay -> true\n    | Joined _ | OtherSport _ | BothKnownNotPaired | NeitherKnown | RepeatAiring _ | OtherCompetition _ -> false",
  "caughtBy": "a day, an orientation or a name that disagrees needs action",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-rematch-is-a-reschedule",
  "file": "src/EflCensus.fs",
  "claim": "the same two clubs on another day count as a date that disagrees even where the slate does not reach the listing's day",
  "find": "let reaches = efl |> List.exists (fun g -> joins { l with Home = EflListings.canonicalClub g.Home; Away = EflListings.canonicalClub g.Away } g)",
  "replace": "let reaches = efl |> List.exists (fun g -> joins { l with Home = EflListings.canonicalClub g.Home; Away = EflListings.canonicalClub g.Away } g) || not (List.isEmpty samePair)",
  "caughtBy": "REAL (Walsall v Crawley Town",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-golazo-counted",
  "file": "src/EflCensus.fs",
  "claim": "Golazo's Roku and Pluto guides (every sport) count as clubs the listings name",
  "find": "|> List.filter (fun l -> l.Channel = EflListings.PARAMOUNT || l.Channel = EflListings.CBSSN)",
  "replace": "|> List.filter (fun _ -> true)",
  "caughtBy": "Golazo's guides carry every sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-not-on-relay-inverted",
  "file": "src/EflCensus.fs",
  "claim": "NotOnRelay lists the listed clubs the relay HAS",
  "find": "NotOnRelay = listed |> List.filter (fun c -> not (List.contains c relay))",
  "replace": "NotOnRelay = listed |> List.filter (fun c -> List.contains c relay)",
  "caughtBy": "a club a Paramount+ listing names and no EFL game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-clubs-never-listed-wrong-side",
  "file": "src/EflCensus.fs",
  "claim": "NeverListed is the listed clubs that are not on the relay, not the relay clubs nobody lists",
  "find": "NeverListed = relay |> List.filter (fun c -> not (List.contains c listed))",
  "replace": "NeverListed = listed |> List.filter (fun c -> not (List.contains c relay))",
  "caughtBy": "is NeverListed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-pro-class-drops-nhl",
  "file": "src/Scout.fs",
  "claim": "the NHL is not one of the US major pro leagues",
  "find": "| Sport.NFL | Sport.NBA | Sport.WNBA | Sport.MLB | Sport.NHL -> UsMajorPro",
  "replace": "| Sport.NFL | Sport.NBA | Sport.WNBA | Sport.MLB -> UsMajorPro",
  "caughtBy": "in the US major pro leagues (NFL, NBA, WNBA, MLB, NHL) Paramount+",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-soccer-class-lost",
  "file": "src/Scout.fs",
  "claim": "no sport is soccer",
  "find": "| _ when (sportMeta sport).IsSoccer -> Soccer",
  "replace": "| _ when false -> Soccer",
  "caughtBy": "in all soccer Peacock",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-paramount-pro-streaming-only",
  "file": "src/Scout.fs",
  "claim": "Paramount+ is streaming-only in the US major pro leagues too",
  "find": "| UsMajorPro -> streamingOnlyOutlets |> List.filter (fun o -> o <> \"Paramount+\")",
  "replace": "| UsMajorPro -> streamingOnlyOutlets",
  "caughtBy": "Paramount+ is a national streaming package",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-max-not-national",
  "file": "src/Scout.fs",
  "claim": "Max is not a national streaming package in the US major pro leagues",
  "find": "| UsMajorPro -> nationalOutlets @ usProStreamingNational",
  "replace": "| UsMajorPro -> nationalOutlets @ [ \"Paramount+\" ]",
  "caughtBy": "Max is a national streaming package",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-peacock-national-in-soccer",
  "file": "src/Scout.fs",
  "claim": "Peacock is national in soccer",
  "find": "let private soccerStreamingOnly = [ \"Peacock\"; \"Apple TV\";",
  "replace": "let private soccerStreamingOnly = [ \"Apple TV\";",
  "caughtBy": "in all soccer Peacock",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-sport-ignored",
  "file": "src/Scout.fs",
  "claim": "the classifier ignores the sport it is given and classifies every game as soccer",
  "find": "let streamingOnly, national = streamingOnlyFor sport, nationalFor sport",
  "replace": "let streamingOnly, national = streamingOnlyFor Sport.EPL, nationalFor Sport.EPL",
  "caughtBy": "in the US major pro leagues (NFL, NBA, WNBA, MLB, NHL) Paramount+",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-unmodelled-forgets-max",
  "file": "src/Scout.fs",
  "claim": "the sentinel names Max as an unmodelled outlet",
  "find": "&& not (usProStreamingNational |> List.exists ((=) o)))",
  "replace": "&& true)",
  "caughtBy": "Max and the soccer streaming outlets are modelled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-gate-ignores-sport",
  "file": "src/Scout.fs",
  "claim": "Gate 0 classifies every game as soccer",
  "find": "        match broadcastOf sport streams with",
  "replace": "        match broadcastOf Sport.EPL streams with",
  "caughtBy": "the sport reaches Scout's Gate 0",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-paramount-not-streaming",
  "file": "src/Scout.fs",
  "claim": "Paramount+ drops out of the streaming-only list",
  "find": "[ \"Paramount+\"; \"Golazo\"; \"CBS Sports Golazo\" ]",
  "replace": "[ \"Golazo\"; \"CBS Sports Golazo\" ]",
  "caughtBy": "an outlet list that is only streaming",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-golazo-not-streaming",
  "file": "src/Scout.fs",
  "claim": "Golazo drops out of the streaming-only list",
  "find": "[ \"Paramount+\"; \"Golazo\"; \"CBS Sports Golazo\" ]",
  "replace": "[ \"Paramount+\"; \"CBS Sports Golazo\" ]",
  "caughtBy": "Golazo and CBS Sports Golazo and both",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-streaming-counted-with-the-rest",
  "file": "src/Scout.fs",
  "claim": "streaming outlets take part in the national question",
  "find": "match outlets |> List.filter (fun o -> not (isStreaming o)) with",
  "replace": "match outlets with",
  "caughtBy": "an outlet list that is only streaming",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-streaming-only-disqualifies",
  "file": "src/Scout.fs",
  "claim": "a streaming-only game is disqualified as easy to find",
  "find": "        | StreamingOnly outlets -> Qualifies(sprintf",
  "replace": "        | StreamingOnly outlets -> DoesNotQualify(sprintf",
  "caughtBy": "a streaming-only game qualifies",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-cbs-sports-network-not-national",
  "file": "src/Scout.fs",
  "claim": "CBS Sports Network is not a national outlet",
  "find": "\"CBSSN\"; \"CBS Sports Network\"; \"USA Net\"",
  "replace": "\"CBSSN\"; \"USA Net\"",
  "caughtBy": "CBS Sports Network alone is national",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-streaming-outlets-unmodelled",
  "file": "src/Scout.fs",
  "claim": "the sentinel names Paramount+ and Golazo as unmodelled",
  "find": "            && not (streamingOnlyOutlets |> List.exists ((=) o))\n",
  "replace": "",
  "caughtBy": "Paramount+ and Golazo are modelled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-local-ignored-beside-streaming",
  "file": "src/Scout.fs",
  "claim": "a regional outlet beside a streaming service is not local",
  "find": "            if others |> List.exists isLocal then LocalAvailable",
  "replace": "            if false then LocalAvailable",
  "caughtBy": "a streaming service beside a regional outlet",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-within-seven",
  "file": "src/Stakes.fs",
  "claim": "a club seven points from a line counts",
  "find": "let [<Literal>] WITHIN_POINTS = 6",
  "replace": "let [<Literal>] WITHIN_POINTS = 7",
  "caughtBy": "six points from a line is within it",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-within-five",
  "file": "src/Stakes.fs",
  "claim": "a club six points from a line does not count",
  "find": "let [<Literal>] WITHIN_POINTS = 6",
  "replace": "let [<Literal>] WITHIN_POINTS = 5",
  "caughtBy": "six points from a line is within it",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-only-the-club-above",
  "file": "src/Stakes.fs",
  "claim": "a line is measured to the club above it only",
  "find": "min (abs (club.Points - l.Above.Points)) (abs (club.Points - l.Below.Points))",
  "replace": "abs (club.Points - l.Above.Points)",
  "caughtBy": "six points from a line is within it",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-case-sensitive-zones",
  "file": "src/Standings.fs",
  "claim": "ESPN's two spellings of one zone make two zones",
  "find": "let private zoneKey (r: ZoneRow) = r.Zone |> Option.map (fun z -> z.ToLowerInvariant())",
  "replace": "let private zoneKey (r: ZoneRow) = r.Zone",
  "caughtBy": "the lines of the four English tables",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-needs-both-clubs",
  "file": "src/Stakes.fs",
  "claim": "both clubs must be within six points, not either",
  "find": "                        match near with\n                        | [] ->",
  "replace": "                        match (if List.length near = 2 then near else []) with\n                        | [] ->",
  "caughtBy": "either club being within six points is enough",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-no-lines-is-no",
  "file": "src/Stakes.fs",
  "claim": "a table with no zone says no instead of cannot tell",
  "find": "                | [] -> Cannot(sprintf \"the %s table states no zone, so there is no line\" league)",
  "replace": "                | [] -> NoStakes \"no line\"",
  "caughtBy": "a table that states no zone has no lines",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-unread-is-no",
  "file": "src/Stakes.fs",
  "claim": "an unread table says no",
  "find": "        | NotRead -> Cannot(sprintf \"the %s table (not read yet)\" league)",
  "replace": "        | NotRead -> NoStakes \"not read\"",
  "caughtBy": "a table not read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-reads-every-sport",
  "file": "src/Stakes.fs",
  "claim": "the gate reads every sport",
  "find": "    | _ -> None\n\n/// A table that was read",
  "replace": "    | _ -> Some \"eng.1\"\n\n/// A table that was read",
  "caughtBy": "a sport the gate does not read is a defined no",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stakes-ordinal-wrong",
  "file": "src/Stakes.fs",
  "claim": "the place is written 22th",
  "find": "        | _, 2 -> \"nd\"",
  "replace": "        | _, 2 -> \"th\"",
  "caughtBy": "the same rule on the real League One table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-zones-ranks-not-checked",
  "file": "src/Standings.fs",
  "claim": "a table with a repeated rank is accepted",
  "find": "    | _ when (ordered |> List.map (fun r -> r.Rank)) <> [ 1 .. List.length ordered ] -> Decode.fail \"the ranks are not 1..n, each once\"\n",
  "replace": "",
  "caughtBy": "the zones decoder accepts places 1 and 2",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-zones-note-ignored",
  "file": "src/Standings.fs",
  "claim": "the zone ESPN names is dropped",
  "find": "            |> Option.map (fun d -> d.Trim())\n            |> Option.filter (fun d -> d <> \"\")",
  "replace": "            |> Option.map (fun _ -> \"\")\n            |> Option.filter (fun d -> d <> \"\")",
  "caughtBy": "the zones decoder reads each English league's entries",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-gate-f-no-stakes-qualifies",
  "file": "src/Scout.fs",
  "claim": "a game with no stakes qualifies",
  "find": "        | Stakes.NoStakes why -> DoesNotQualify why",
  "replace": "        | Stakes.NoStakes why -> Qualifies why",
  "caughtBy": "Gate F: no stakes does not qualify",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-gate-f-cannot-is-no",
  "file": "src/Scout.fs",
  "claim": "a table not read is a no",
  "find": "        | Stakes.Cannot missing -> Unanswerable missing }",
  "replace": "        | Stakes.Cannot missing -> DoesNotQualify missing }",
  "caughtBy": "Gate F: no stakes does not qualify",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-gate-e-three-way-needs-draw-in",
  "file": "src/Scout.fs",
  "claim": "the draw is counted in the three-way share",
  "find": "            let share = home / (home + away)",
  "replace": "            let share = home / (home + away + draw)",
  "caughtBy": "a three-way market is read with the draw aside",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-gate-e-three-way-always-level",
  "file": "src/Scout.fs",
  "claim": "every three-way market qualifies",
  "find": "            if share >= COIN_FLIP_LOW && share <= COIN_FLIP_HIGH then\n                Qualifies(sprintf \"the market could not split",
  "replace": "            if true then\n                Qualifies(sprintf \"the market could not split",
  "caughtBy": "a three-way market with a favourite does not qualify",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-clash-sameteam-no-prefix",
  "file": "src/Clash.fs",
  "claim": "a slate's longer club name no longer finds the table's short name",
  "find": " || r.StartsWith(g + \" \") || g.StartsWith(r + \" \"))",
  "replace": ")",
  "caughtBy": "a slate name longer than the table's short name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-label-resolves-to-ncaam",
  "file": "src/Desk.fs",
  "claim": "the relay's label CBB is not the one the page resolves (ESPN's NCAAM is)",
  "find": "    | \"CBB\" -> Sport.CBB",
  "replace": "    | \"NCAAM\" -> Sport.CBB",
  "caughtBy": "the relay's label CBB resolves",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-convention-flipped",
  "file": "src/Desk.fs",
  "claim": "college basketball is written home first with a v",
  "find": "    | Sport.CBB -> { Label = \"CBB\"; Matchup = AwayAtHome;",
  "replace": "    | Sport.CBB -> { Label = \"CBB\"; Matchup = HomeVersusAway;",
  "caughtBy": "the relay's label CBB resolves",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-live-key-wrong",
  "file": "src/LiveScore.fs",
  "claim": "a CBB card asks the relay for a key it does not serve",
  "find": "    | Sport.CBB -> Some \"cbb\"",
  "replace": "    | Sport.CBB -> Some \"ncaam\"",
  "caughtBy": "a CBB card asks the relay's cbb board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-live-window-long",
  "file": "src/LiveScore.fs",
  "claim": "a CBB card is asked about for four and a half hours, the football window",
  "find": "    | Sport.CBB -> TimeSpan.FromHours 3.0",
  "replace": "    | Sport.CBB -> TimeSpan.FromHours 4.5",
  "caughtBy": "a CBB card asks the relay's cbb board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-poll-rank-99-kept",
  "file": "src/Cbb.fs",
  "claim": "ESPN's 99 (unranked) is read as a poll rank",
  "find": "          PollRank = poll |> Option.filter (fun n -> n >= 1 && n <= 25)",
  "replace": "          PollRank = poll",
  "caughtBy": "Cbb.decode reads an attached board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-missing-cbbd-key-tolerated",
  "file": "src/Cbb.fs",
  "claim": "an attached board whose side has no cbbd key reads as a side the vendor has no team for",
  "find": "            if attached then get.Required.Field \"cbbd\" (Decode.option sideValues)\n            else get.Optional.Field \"cbbd\" sideValues",
  "replace": "            get.Optional.Field \"cbbd\" sideValues",
  "caughtBy": "Cbb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-fractional-rank-truncated",
  "file": "src/Cbb.fs",
  "claim": "a fractional net rank is truncated to a whole one instead of refused",
  "find": "          NetRank = get.Required.Field \"netRank\" (Decode.option LiveFeed.wholeScore)\n",
  "replace": "          NetRank = get.Required.Field \"netRank\" (Decode.option (Decode.float |> Decode.map int))\n",
  "caughtBy": "Cbb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-empty-credit-accepted",
  "file": "src/Cbb.fs",
  "claim": "an attached block with an empty credit line is accepted",
  "find": "Attached(get.Required.Field \"credit\" words, get.Optional.Field \"at\" Decode.string)",
  "replace": "Attached(get.Required.Field \"credit\" Decode.string, get.Optional.Field \"at\" Decode.string)",
  "caughtBy": "Cbb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-duplicate-event-kept",
  "file": "src/Cbb.fs",
  "claim": "one event listed twice silently keeps the second",
  "find": "                if List.length (List.distinct ids) <> List.length ids then",
  "replace": "                if false then",
  "caughtBy": "Cbb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-set-loses-wcc",
  "file": "src/Cbb.fs",
  "claim": "the owner's conference set loses the WCC",
  "find": "\"Mountain West\"; \"WCC\"; \"MVC\" ]",
  "replace": "\"Mountain West\"; \"MVC\" ]",
  "caughtBy": "the conference set is exactly",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-both-sides-required",
  "file": "src/Cbb.fs",
  "claim": "a game is drawn only when BOTH sides are in the set",
  "find": "let isShown (v: GameValues) : bool = sideShown v.Home || sideShown v.Away",
  "replace": "let isShown (v: GameValues) : bool = sideShown v.Home && sideShown v.Away",
  "caughtBy": "Cbb.applyToSlate draws a CBB game when EITHER side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-unlisted-board-game-drawn",
  "file": "src/Cbb.fs",
  "claim": "a CBB game the board does not list is drawn",
  "find": "                | Some v -> isShown v\n                | None -> false",
  "replace": "                | Some v -> isShown v\n                | None -> true",
  "caughtBy": "Cbb.applyToSlate draws a CBB game when EITHER side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-load-failure-draws-all",
  "file": "src/Cbb.fs",
  "claim": "when the board did not load every CBB game is drawn",
  "find": "        | Error why -> none (sprintf \"the board did not load (%s)\" why)",
  "replace": "        | Error _ -> games, \"\"",
  "caughtBy": "when the vendor's values cannot be read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-not-attached-draws-all",
  "file": "src/Cbb.fs",
  "claim": "when the relay attached nothing every CBB game is drawn",
  "find": "        | Ok { Block = NotAttached why } -> none (sprintf \"the relay attached no conference data (%s)\" why)",
  "replace": "        | Ok { Block = NotAttached _ } -> games, \"\"",
  "caughtBy": "the same holds when the relay says it attached nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-rating-two-decimals",
  "file": "src/Cbb.fs",
  "claim": "the net rating is shown to two decimals",
  "find": "(if r >= 0.0 then \"+\" else \"\") + r.ToString(\"F1\")",
  "replace": "(if r >= 0.0 then \"+\" else \"\") + r.ToString(\"F2\")",
  "caughtBy": "a card's values line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-rating-unsigned",
  "file": "src/Cbb.fs",
  "claim": "a positive net rating is shown without its sign",
  "find": "(if r >= 0.0 then \"+\" else \"\")",
  "replace": "\"\"",
  "caughtBy": "a card's values line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-line-sides-swapped",
  "file": "src/Cbb.fs",
  "claim": "the values line names the home side first",
  "find": "    match List.choose id [ sideText game.Away v.Away; sideText game.Home v.Home ] with",
  "replace": "    match List.choose id [ sideText game.Home v.Home; sideText game.Away v.Away ] with",
  "caughtBy": "a card's values line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-poll-rank-not-shown",
  "file": "src/Cbb.fs",
  "claim": "ESPN's poll rank is dropped from the values line",
  "find": "                  side.PollRank |> Option.map (sprintf \"No. %d\") ]",
  "replace": "                  None ]",
  "caughtBy": "a card's values line",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-credit-without-values",
  "file": "src/Cbb.fs",
  "claim": "the credit line is served when no values were attached",
  "find": "    | Attached(credit, _) -> Some credit\n    | NotAttached _ | NotServed -> None",
  "replace": "    | Attached(credit, _) -> Some credit\n    | NotAttached _ | NotServed -> Some \"Data provided by CollegeBasketballData.com.\"",
  "caughtBy": "the credit line is the relay",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-values-joined-to-event-1",
  "file": "src/Cbb.fs",
  "claim": "every card is given the first event's values",
  "find": "    game.EspnEventId |> Option.bind (fun id -> Map.tryFind id overlay.ByEventId)",
  "replace": "    Map.tryFind \"1\" overlay.ByEventId",
  "caughtBy": "a card whose game has no ESPN event id",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-draw-refusal-reads-error-field",
  "file": "src/Draw.fs",
  "claim": "the relay's `error` field is no longer read",
  "find": "Decode.field \"error\" Decode.string",
  "replace": "Decode.field \"message\" Decode.string",
  "caughtBy": "a refused draw shows the relay's own error text",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-draw-refusal-empty-reason",
  "file": "src/Draw.fs",
  "claim": "an empty error string is shown as a reason",
  "find": "why.Trim() <> \"\"",
  "replace": "true",
  "caughtBy": "an empty error string is not shown as a reason",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-draw-refusal-no-status-zero",
  "file": "src/Draw.fs",
  "claim": "a body is explained even when no response arrived",
  "find": "status > 0 && why",
  "replace": "true && why",
  "caughtBy": "no response at all (status 0) keeps the network's message",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-draw-refusal-double-stop",
  "file": "src/Draw.fs",
  "claim": "the reason's own trailing full stop is doubled",
  "find": "why.Trim().TrimEnd('.')",
  "replace": "why.Trim()",
  "caughtBy": "the reason's own trailing full stop is not doubled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-alias-la-dropped",
  "file": "src/Nfl.fs",
  "claim": "LA is no longer read as LAR",
  "find": "let private aliases = [ \"LA\", \"LAR\"; \"WAS\", \"WSH\" ]",
  "replace": "let private aliases = [ \"WAS\", \"WSH\" ]",
  "caughtBy": "Nfl.canonicalCode spells every club ESPN's way",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-alias-la-to-lac",
  "file": "src/Nfl.fs",
  "claim": "LA is read as the wrong club",
  "find": "let private aliases = [ \"LA\", \"LAR\"; \"WAS\", \"WSH\" ]",
  "replace": "let private aliases = [ \"LA\", \"LAC\"; \"WAS\", \"WSH\" ]",
  "caughtBy": "Nfl.canonicalCode spells every club ESPN's way",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-finite-guard-dropped",
  "file": "src/Nfl.fs",
  "claim": "a value that is not finite is accepted",
  "find": "if System.Double.IsNaN v || System.Double.IsInfinity v then Decode.fail (sprintf \"%s is not finite\" label)",
  "replace": "if false then Decode.fail (sprintf \"%s is not finite\" label)",
  "caughtBy": "refuses a value that is not finite",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-count-fraction-allowed",
  "file": "src/Nfl.fs",
  "claim": "a count that is not whole is accepted",
  "find": "if v = System.Math.Floor v && v >= 0.0 && v < 1000000.0 then",
  "replace": "if v >= 0.0 && v < 1000000.0 then",
  "caughtBy": "refuses a play count that is not whole",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-count-negative-allowed",
  "file": "src/Nfl.fs",
  "claim": "a negative count is accepted",
  "find": "if v = System.Math.Floor v && v >= 0.0 && v < 1000000.0 then",
  "replace": "if v = System.Math.Floor v && v < 1000000.0 then",
  "caughtBy": "refuses a negative play count",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-season-key-vs-team-dropped",
  "file": "src/Nfl.fs",
  "claim": "a team_epa row that says it is another club than its key is accepted",
  "find": "team <> key) with\n        | Some(key, (team, _)) -> Error(sprintf \"team_epa: the row keyed",
  "replace": "false) with\n        | Some(key, (team, _)) -> Error(sprintf \"team_epa: the row keyed",
  "caughtBy": "refuses a row that says it is another club than its key",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-recent-key-vs-team-dropped",
  "file": "src/Nfl.fs",
  "claim": "a team_epa_recent row that says it is another club than its key is accepted",
  "find": "team <> key) with\n        | Some(key, (team, _)) -> Error(sprintf \"team_epa_recent: the row keyed",
  "replace": "false) with\n        | Some(key, (team, _)) -> Error(sprintf \"team_epa_recent: the row keyed",
  "caughtBy": "refuses a row that says it is another club than its key",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-duplicate-club-allowed",
  "file": "src/Nfl.fs",
  "claim": "one club under two spellings is accepted",
  "find": "if Map.containsKey code m then Error(sprintf \"%s: %s appears twice (as %s and as its alias)\" what code key)",
  "replace": "if false then Error(sprintf \"%s: %s appears twice (as %s and as its alias)\" what code key)",
  "caughtBy": "refuses one club twice",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-club-count-dropped",
  "file": "src/Nfl.fs",
  "claim": "a table of fewer than 32 clubs is accepted",
  "find": "| Ok m when Map.count m <> List.length clubs ->",
  "replace": "| Ok m when false ->",
  "caughtBy": "refuses 31 clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-empty-players-allowed",
  "file": "src/Nfl.fs",
  "claim": "an empty Next Gen Stats file is accepted",
  "find": "| [] -> Error(sprintf \"%s has no players\" what)",
  "replace": "| [] -> Ok []",
  "caughtBy": "refuse an empty player list",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-passer-tiebreak-dropped",
  "file": "src/Nfl.fs",
  "claim": "a tie in attempts is broken by the order of the file",
  "find": "let leadPasser (rows: Passer list) (club: string) : Passer option =\n    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Attempts, p.Name)",
  "replace": "let leadPasser (rows: Passer list) (club: string) : Passer option =\n    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Attempts)",
  "caughtBy": "a tie in volume is broken by name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-receiver-lead-by-fewest",
  "file": "src/Nfl.fs",
  "claim": "the lead receiver is the one with the fewest targets",
  "find": "List.sortBy (fun p -> -p.Targets, p.Name)",
  "replace": "List.sortBy (fun p -> p.Targets, p.Name)",
  "caughtBy": "the lead of every club is the player with the most",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-rusher-lead-by-fewest",
  "file": "src/Nfl.fs",
  "claim": "the lead rusher is the one with the fewest carries",
  "find": "let leadRusher (rows: Rusher list) (club: string) : Rusher option =\n    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> -p.Attempts",
  "replace": "let leadRusher (rows: Rusher list) (club: string) : Rusher option =\n    rows |> List.filter (fun p -> p.Club = club) |> List.sortBy (fun p -> p.Attempts",
  "caughtBy": "ngs-rushing.json decodes to 70 rushers",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-rank-direction-flipped",
  "file": "src/Nfl.fs",
  "claim": "rank 1 goes to the lowest value when higher is better",
  "find": "if higherIsBetter then v > value else v < value",
  "replace": "if higherIsBetter then v < value else v > value",
  "caughtBy": "Nfl.rankOf ranks 1 on the highest",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-rank-counts-itself",
  "file": "src/Nfl.fs",
  "claim": "a value is ranked behind itself",
  "find": "if higherIsBetter then v > value else v < value",
  "replace": "if higherIsBetter then v >= value else v <= value",
  "caughtBy": "Nfl.rankOf ranks 1 on the highest",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-club-code-not-canonical",
  "file": "src/Nfl.fs",
  "claim": "a Next Gen Stats club is held under the file's own spelling",
  "find": "        | Ok code -> Decode.succeed code",
  "replace": "        | Ok _ -> Decode.succeed raw",
  "caughtBy": "ngs-passing.json decodes to 59 passers",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-window-reversed-allowed",
  "file": "src/Nfl.fs",
  "claim": "a window that ends before it starts is accepted",
  "find": "r.Window.ToWeek < r.Window.FromWeek || r.Window.Games = 0",
  "replace": "r.Window.Games = 0",
  "caughtBy": "refuses a window that ends before it starts",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-window-no-games-allowed",
  "file": "src/Nfl.fs",
  "claim": "a window over no games is accepted",
  "find": "r.Window.ToWeek < r.Window.FromWeek || r.Window.Games = 0",
  "replace": "r.Window.ToWeek < r.Window.FromWeek",
  "caughtBy": "refuses a window over no games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-recent-source-reads-season",
  "file": "src/Nfl.fs",
  "claim": "the recent table is decoded from the season body",
  "find": "RecentEpa = go recentFromString recent",
  "replace": "RecentEpa = go recentFromString season",
  "caughtBy": "each file is decoded on its own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-pinned-reads-a-file",
  "file": "src/Nfl.fs",
  "claim": "a pinned page claims to have read a file",
  "find": "Passing = why; Rushing = why; Receiving = why; Injuries = why }",
  "replace": "Passing = why; Rushing = Ok []; Receiving = why; Injuries = why }",
  "caughtBy": "a page pinned to a capture reads nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-defense-rank-direction",
  "file": "src/Splits.fs",
  "claim": "a defense is ranked on the highest EPA allowed",
  "find": "row \"Defense EPA/play allowed\" (fun e -> e.DefEpaPerPlay) false signedEpa",
  "replace": "row \"Defense EPA/play allowed\" (fun e -> e.DefEpaPerPlay) true signedEpa",
  "caughtBy": "Tonight's matchup (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-success-not-a-percentage",
  "file": "src/Splits.fs",
  "claim": "a success rate is drawn as a fraction",
  "find": "(fun v -> sprintf \"%.1f%%\" (v * 100.0))",
  "replace": "(fun v -> sprintf \"%.1f%%\" v)",
  "caughtBy": "Tonight's matchup (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-home-and-away-swapped",
  "file": "src/Splits.fs",
  "claim": "the home column shows the away club",
  "find": "Home = cell f higherIsBetter fmt he; Away = cell f higherIsBetter fmt ae",
  "replace": "Home = cell f higherIsBetter fmt ae; Away = cell f higherIsBetter fmt he",
  "caughtBy": "Tonight's matchup (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-stamp-day-short",
  "file": "src/Splits.fs",
  "claim": "the updated day is cut short",
  "find": "stamp.Substring(0, 10)",
  "replace": "stamp.Substring(0, 9)",
  "caughtBy": "Tonight's matchup (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-recent-order",
  "file": "src/Splits.fs",
  "claim": "the recent figure and the season figure trade places",
  "find": "(signedEpa last) (signedEpa season) (signedEpa delta)",
  "replace": "(signedEpa season) (signedEpa last) (signedEpa delta)",
  "caughtBy": "Recent weeks (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-recent-success-delta-unscaled",
  "file": "src/Splits.fs",
  "claim": "the success-rate delta is drawn as a fraction",
  "find": "(r.Delta.OffSuccess * 100.0)",
  "replace": "r.Delta.OffSuccess",
  "caughtBy": "Recent weeks (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-ryoe-decimals",
  "file": "src/Splits.fs",
  "claim": "rushing yards over expected is drawn to a decimal",
  "find": "RYOE %+.0f (%+.2f/att)",
  "replace": "RYOE %+.1f (%+.2f/att)",
  "caughtBy": "Key players (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-players-lead-swapped",
  "file": "src/Splits.fs",
  "claim": "each club is given the other club's leader",
  "find": "match lead rows h.Code, lead rows a.Code with",
  "replace": "match lead rows a.Code, lead rows h.Code with",
  "caughtBy": "Key players (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-not-listed-blank",
  "file": "src/Splits.fs",
  "claim": "a club NGS does not list is shown as a blank cell",
  "find": "let notListed = \"not on the NGS list\"",
  "replace": "let notListed = \"\"",
  "caughtBy": "a club that Next Gen Stats does not list",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-all-files-failed-silent",
  "file": "src/Splits.fs",
  "claim": "three failed Next Gen Stats files draw nothing and say nothing",
  "find": "| [], _ -> Cannot(sprintf \"NFL Next Gen Stats (%s)\" (String.concat \"; \" failures))",
  "replace": "| [], _ -> NotApplicable",
  "caughtBy": "when every Next Gen Stats file failed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-neither-club-listed-silent",
  "file": "src/Splits.fs",
  "claim": "a game neither club of which is on any NGS list draws nothing and says nothing",
  "find": "| [], [] -> Cannot \"NFL Next Gen Stats (neither club is on any of the three lists)\"",
  "replace": "| [], [] -> NotApplicable",
  "caughtBy": "when neither club is on any of the three Next Gen Stats lists",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-failed-file-unnamed",
  "file": "src/Splits.fs",
  "claim": "a failed Next Gen Stats file is not named beside the rows that loaded",
  "find": "| _, _ -> Splits(sprintf \"nflverse Next Gen Stats, the club's leader by attempts or targets; unavailable: %s\" (String.concat \"; \" failures), rows))",
  "replace": "| _, _ -> Splits(\"nflverse Next Gen Stats, the club's leader by attempts or targets\", rows))",
  "caughtBy": "a Next Gen Stats file that failed is named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-sport-guard-widened",
  "file": "src/Splits.fs",
  "claim": "the NFL blocks draw for a basketball game",
  "find": "    | Sport.NFL ->\n        match feed with",
  "replace": "    | Sport.NFL | Sport.NBA ->\n        match feed with",
  "caughtBy": "the three NFL blocks draw nothing for a game of any other sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-club-failure-unnamed",
  "file": "src/Splits.fs",
  "claim": "a club the 32 do not place is not named",
  "find": "            | Ok loaded ->\n                match nflClubs home away with\n                | Error why -> Cannot(sprintf \"%s (%s)\" what why)",
  "replace": "            | Ok loaded ->\n                match nflClubs home away with\n                | Error _ -> Cannot what",
  "caughtBy": "a club the 32 do not place",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-source-failure-unnamed",
  "file": "src/Splits.fs",
  "claim": "a failed source's reason does not reach its block",
  "find": "            | Error why -> Cannot(sprintf \"%s (%s)\" what why)\n            | Ok loaded ->",
  "replace": "            | Error _ -> Cannot what\n            | Ok loaded ->",
  "caughtBy": "a failed source's own reason reaches its block",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-not-read-silent",
  "file": "src/Splits.fs",
  "claim": "a feed not yet read draws nothing and says nothing",
  "find": "| Nfl.NotRead -> Cannot(sprintf \"%s (not read yet)\" what)",
  "replace": "| Nfl.NotRead -> NotApplicable",
  "caughtBy": "a feed not yet read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-season-missing-home-names-away",
  "file": "src/Splits.fs",
  "claim": "a season table missing the home club names the away club",
  "find": "| None, _ -> Cannot(sprintf \"NFL team EPA (%s is not in the table)\" h.Name)",
  "replace": "| None, _ -> Cannot(sprintf \"NFL team EPA (%s is not in the table)\" a.Name)",
  "caughtBy": "a season table that lacks the home club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-season-missing-away-names-home",
  "file": "src/Splits.fs",
  "claim": "a season table missing the away club names the home club",
  "find": "| _, None -> Cannot(sprintf \"NFL team EPA (%s is not in the table)\" a.Name))",
  "replace": "| _, None -> Cannot(sprintf \"NFL team EPA (%s is not in the table)\" h.Name))",
  "caughtBy": "a season table that lacks a club makes the block Cannot",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-recent-missing-home-names-away",
  "file": "src/Splits.fs",
  "claim": "a recent table missing the home club names the away club",
  "find": "| None, _ -> Cannot(sprintf \"NFL recent EPA (%s is not in the table)\" h.Name)",
  "replace": "| None, _ -> Cannot(sprintf \"NFL recent EPA (%s is not in the table)\" a.Name)",
  "caughtBy": "a recent table that lacks the home club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-splits-recent-missing-away-names-home",
  "file": "src/Splits.fs",
  "claim": "a recent table missing the away club names the home club",
  "find": "| _, None -> Cannot(sprintf \"NFL recent EPA (%s is not in the table)\" a.Name))",
  "replace": "| _, None -> Cannot(sprintf \"NFL recent EPA (%s is not in the table)\" h.Name))",
  "caughtBy": "a recent table that lacks the away club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-status-unknown-accepted",
  "file": "src/Nfl.fs",
  "claim": "a status that is none of the three is read as no designation",
  "find": "| other -> Decode.fail (sprintf \"status \\\"%s\\\" is none of Out, Doubtful, Questionable or empty\" other))",
  "replace": "| _ -> Decode.succeed None)",
  "caughtBy": "refuses a status that is none of Out, Doubtful",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-doubtful-read-as-questionable",
  "file": "src/Nfl.fs",
  "claim": "a Doubtful status is read as Questionable",
  "find": "| \"Doubtful\" -> Decode.succeed (Some Doubtful)",
  "replace": "| \"Doubtful\" -> Decode.succeed (Some Questionable)",
  "caughtBy": "nfl-injuries.json reads every status",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-out-read-as-none",
  "file": "src/Nfl.fs",
  "claim": "an Out status is read as no designation",
  "find": "| \"Out\" -> Decode.succeed (Some Out)",
  "replace": "| \"Out\" -> Decode.succeed None",
  "caughtBy": "nfl-injuries.json reads every status",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-week-zero-allowed",
  "file": "src/Nfl.fs",
  "claim": "week 0 is accepted",
  "find": "if w >= 1 then Decode.succeed w",
  "replace": "if w >= 0 then Decode.succeed w",
  "caughtBy": "refuses week 0 and a week that is not whole",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-blank-name-allowed",
  "file": "src/Nfl.fs",
  "claim": "a player with no name is accepted",
  "find": "if v.Trim() = \"\" then Decode.fail (sprintf \"%s is empty\" label)",
  "replace": "if false then Decode.fail (sprintf \"%s is empty\" label)",
  "caughtBy": "refuses a player with no name",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-empty-report-allowed",
  "file": "src/Nfl.fs",
  "claim": "a report with no players is accepted",
  "find": "| [] -> Error \"nfl-injuries has no players\"",
  "replace": "| [] -> Ok { Updated = updated; Season = season; Rows = [] }",
  "caughtBy": "refuses an empty report",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-club-earliest-week",
  "file": "src/Nfl.fs",
  "claim": "a club is read at its earliest report week",
  "find": "let latestWeek = mine |> List.map (fun r -> r.Week) |> List.max",
  "replace": "let latestWeek = mine |> List.map (fun r -> r.Week) |> List.min",
  "caughtBy": "Chiefs: week 13",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-older-rows-kept",
  "file": "src/Nfl.fs",
  "claim": "a player who has left the report is still on it",
  "find": "let latest = mine |> List.filter (fun r -> r.Week = latestWeek) |> List.sortBy (fun r -> r.Name)",
  "replace": "let latest = mine |> List.sortBy (fun r -> r.Name)",
  "caughtBy": "a player whose only row is older",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-file-order-decides",
  "file": "src/Nfl.fs",
  "claim": "the names come out in the file's order",
  "find": "|> List.filter (fun r -> r.Week = latestWeek) |> List.sortBy (fun r -> r.Name)",
  "replace": "|> List.filter (fun r -> r.Week = latestWeek)",
  "caughtBy": "a club the report does not list has no availability",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-not-designated-counts-designated",
  "file": "src/Nfl.fs",
  "claim": "the count of others is the count of designated players",
  "find": "NotDesignated = latest |> List.filter (fun r -> r.Designation.IsNone) |> List.length }",
  "replace": "NotDesignated = latest |> List.filter (fun r -> r.Designation.IsSome) |> List.length }",
  "caughtBy": "Chiefs: week 13",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-doubtful-list-reads-out",
  "file": "src/Nfl.fs",
  "claim": "the Doubtful list holds the Out players",
  "find": "Doubtful = by Doubtful",
  "replace": "Doubtful = by Out",
  "caughtBy": "Chiefs: week 13",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-questionable-list-reads-out",
  "file": "src/Nfl.fs",
  "claim": "the Questionable list holds the Out players",
  "find": "Questionable = by Questionable",
  "replace": "Questionable = by Out",
  "caughtBy": "Chiefs: week 13",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-out-list-reads-questionable",
  "file": "src/Nfl.fs",
  "claim": "the Out list holds the Questionable players",
  "find": "Out = by Out\n",
  "replace": "Out = by Questionable\n",
  "caughtBy": "Chiefs: week 13",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-empty-rows-always-drawn",
  "file": "src/Splits.fs",
  "claim": "a designation row neither club has is drawn",
  "find": "|> List.filter (fun (_, pick) -> not (List.isEmpty (pick hv)) || not (List.isEmpty (pick av)))",
  "replace": "|> List.filter (fun (_, pick) -> true)",
  "caughtBy": "Unavailable / Injury Watch (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-no-none-row",
  "file": "src/Splits.fs",
  "claim": "two clubs with no designation draw no row saying so",
  "find": "let designationRows = if List.isEmpty designated then [ row \"Out, doubtful or questionable\" (fun _ -> \"none\") ] else designated",
  "replace": "let designationRows = designated",
  "caughtBy": "when neither club has a designation one row says none",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-week-hidden",
  "file": "src/Splits.fs",
  "claim": "the report's week is not shown",
  "find": "[ row \"Report\" (fun v -> sprintf \"week %d\" v.Week) ]",
  "replace": "[]",
  "caughtBy": "Unavailable / Injury Watch (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-others-count-wrong",
  "file": "src/Splits.fs",
  "claim": "the count of others is the count of Out players",
  "find": "sprintf \"%d, no game designation\" v.NotDesignated",
  "replace": "sprintf \"%d, no game designation\" (List.length v.Out)",
  "caughtBy": "Unavailable / Injury Watch (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-cause-dropped",
  "file": "src/Splits.fs",
  "claim": "the cause is not printed beside the name",
  "find": "else sprintf \"%s (%s) · %s\" p.Name p.Position p.Injury",
  "replace": "else sprintf \"%s (%s)\" p.Name p.Position",
  "caughtBy": "Unavailable / Injury Watch (Rams v Chiefs)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-dangling-separator",
  "file": "src/Splits.fs",
  "claim": "a player with no cause is printed with a trailing separator",
  "find": "if p.Injury.Trim() = \"\" then sprintf \"%s (%s)\" p.Name p.Position else",
  "replace": "if false then sprintf \"%s (%s)\" p.Name p.Position else",
  "caughtBy": "a designated player whose report gives no cause",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-missing-home-names-away",
  "file": "src/Splits.fs",
  "claim": "a report missing the home club names the away club",
  "find": "            )\n        | None, _ -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" h.Name)",
  "replace": "            )\n        | None, _ -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" a.Name)",
  "caughtBy": "a report that does not list the home club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-splits-missing-away-names-home",
  "file": "src/Splits.fs",
  "claim": "a report missing the away club names the home club",
  "find": "            )\n        | None, _ -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" h.Name)\n        | _, None -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" a.Name))",
  "replace": "            )\n        | None, _ -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" h.Name)\n        | _, None -> Cannot(sprintf \"NFL injury report (%s is not in the report)\" h.Name))",
  "caughtBy": "a report that does not list a club makes the block Cannot",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-doubtful-row-reads-questionable",
  "file": "src/Splits.fs",
  "claim": "the Doubtful row shows the Questionable players",
  "find": "\"Doubtful\", (fun (v: Nfl.Availability) -> v.Doubtful)",
  "replace": "\"Doubtful\", (fun (v: Nfl.Availability) -> v.Questionable)",
  "caughtBy": "a Doubtful player is drawn in his own row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-inj-facts-availability-ignored",
  "file": "src/Dossier.fs",
  "claim": "an availability report does not give a game the Lineups & Venue tab",
  "find": "if f.HasLineup || f.HasVenue || f.HasAvailability then yield LineupsVenue",
  "replace": "if f.HasLineup || f.HasVenue then yield LineupsVenue",
  "caughtBy": "an availability report alone gives a game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-count-not-checked",
  "file": "src/Standings.fs",
  "claim": "a table of 31 clubs is accepted",
  "find": "| _, [] when List.length rows <> 32 -> Decode.fail",
  "replace": "| _, [] when false -> Decode.fail",
  "caughtBy": "refuses a table that is not 32 clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-seeds-not-checked",
  "file": "src/Standings.fs",
  "claim": "a conference whose seeds repeat is accepted",
  "find": "if seeds = [ 1 .. List.length rs ] then None",
  "replace": "if true then None",
  "caughtBy": "refuses a conference whose seeds are not 1 to its size",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-duplicates-not-detected",
  "file": "src/Standings.fs",
  "claim": "one club under two rows is accepted when the seeds differ",
  "find": "match rows, duplicatedBy (fun r -> r.Team) rows with\n        | [], _ -> Decode.fail \"the NFL table has no entries\"",
  "replace": "match rows, duplicatedBy (fun r -> r.Team + string r.Seed) rows with\n        | [], _ -> Decode.fail \"the NFL table has no entries\"",
  "caughtBy": "refuses one club under two rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-negative-count-allowed",
  "file": "src/Standings.fs",
  "claim": "a count below zero is accepted",
  "find": "if n < 0 then Error(sprintf \"stat \\\"%s\\\" is %d, below zero\" name n) else Ok n",
  "replace": "if false then Error(sprintf \"stat \\\"%s\\\" is %d, below zero\" name n) else Ok n",
  "caughtBy": "refuses a count below zero",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-home-reads-lowercase",
  "file": "src/Standings.fs",
  "claim": "Home is read by a lower-case name",
  "find": "richDisplay stats \"Home\"",
  "replace": "richDisplay stats \"home\"",
  "caughtBy": "reads Home by its capitalised NAME",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-road-reads-home",
  "file": "src/Standings.fs",
  "claim": "a club's road record is its home record",
  "find": "richDisplay stats \"Road\"",
  "replace": "richDisplay stats \"Home\"",
  "caughtBy": "for the Rams, as the file says them",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-games-played-ignores-ties",
  "file": "src/Standings.fs",
  "claim": "games played leaves the ties out",
  "find": "GamesPlayed = wins + losses + ties",
  "replace": "GamesPlayed = wins + losses",
  "caughtBy": "a club with a tie carries it in its record",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-diff-reads-points-for",
  "file": "src/Standings.fs",
  "claim": "the point difference is the points for",
  "find": "richWhole stats \"pointDifferential\" |> Result.bind (fun diff ->",
  "replace": "richWhole stats \"pointsFor\" |> Result.bind (fun diff ->",
  "caughtBy": "a club's point difference is the feed's own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-streak-reads-pct",
  "file": "src/Standings.fs",
  "claim": "the streak is the win percentage text",
  "find": "richDisplay stats \"streak\"",
  "replace": "richDisplay stats \"winPercent\"",
  "caughtBy": "for the Rams, as the file says them",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-seed-from-wins",
  "file": "src/Standings.fs",
  "claim": "a club's seed is its win count",
  "find": "richWhole stats \"playoffSeed\" |> Result.bind (fun seed ->\n            count \"wins\"",
  "replace": "richWhole stats \"wins\" |> Result.bind (fun seed ->\n            count \"wins\"",
  "caughtBy": "the real capture is 32 clubs in two conferences of 16",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-order-by-team",
  "file": "src/Standings.fs",
  "claim": "the clubs come out in name order, not seed order",
  "find": "Decode.succeed (rows |> List.sortBy (fun r -> r.Conference, r.Seed))\n            | bad -> Decode.fail (String.concat \"; \" bad))",
  "replace": "Decode.succeed (rows |> List.sortBy (fun r -> r.Conference, r.Team))\n            | bad -> Decode.fail (String.concat \"; \" bad))",
  "caughtBy": "the real capture is 32 clubs in two conferences of 16",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-record-always-three",
  "file": "src/Tables.fs",
  "claim": "a club with no ties still shows a tie count",
  "find": "if r.Ties = 0 then sprintf \"%d-%d\" r.Wins r.Losses else",
  "replace": "if false then sprintf \"%d-%d\" r.Wins r.Losses else",
  "caughtBy": "a club's cells are ESPN's own text",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-record-drops-ties",
  "file": "src/Tables.fs",
  "claim": "a club with a tie shows no tie in its record",
  "find": "else sprintf \"%d-%d-%d\" r.Wins r.Losses r.Ties",
  "replace": "else sprintf \"%d-%d\" r.Wins r.Losses",
  "caughtBy": "a club with a tie shows it in the record",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-diff-unsigned",
  "file": "src/Tables.fs",
  "claim": "the point difference is drawn without its sign",
  "find": "string r.PointsAgainst; signed r.Diff; r.Streak ]",
  "replace": "string r.PointsAgainst; string r.Diff; r.Streak ]",
  "caughtBy": "a club's cells are ESPN's own text",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-home-road-swapped",
  "file": "src/Tables.fs",
  "claim": "the home and road columns hold each other's record",
  "find": "Cells = [ record; r.WinPct; r.Home; r.Road;",
  "replace": "Cells = [ record; r.WinPct; r.Road; r.Home;",
  "caughtBy": "a club's cells are ESPN's own text",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-sorted-by-team",
  "file": "src/Tables.fs",
  "claim": "the NFL rows are in name order, not seed order",
  "find": "Columns = [ \"W-L-T\"; \"PCT\"; \"HOME\"; \"ROAD\"; \"PF\"; \"PA\"; \"DIFF\"; \"STRK\" ]\n          CutlineAfter = []\n          Rows =\n            rs\n            |> List.sortBy (fun r -> r.Seed)",
  "replace": "Columns = [ \"W-L-T\"; \"PCT\"; \"HOME\"; \"ROAD\"; \"PF\"; \"PA\"; \"DIFF\"; \"STRK\" ]\n          CutlineAfter = []\n          Rows =\n            rs\n            |> List.sortBy (fun r -> r.Team)",
  "caughtBy": "two conferences of 16 in seed order",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-tonight-wrong-league",
  "file": "src/Tables.fs",
  "claim": "an NFL row finds its game among the NBA's",
  "find": "Tonight = tonightGame Nfl games teams r.Team",
  "replace": "Tonight = tonightGame Nba games teams r.Team",
  "caughtBy": "carry its Tonight pill",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-route-without-params",
  "file": "src/Tables.fs",
  "claim": "the NFL table is asked for without the capture's query parameters",
  "find": "| Nfl -> \"/espn-standings/football/nfl/standings?region=us&lang=en&contentorigin=espn&type=0&level=2&sort=playoffseed:asc\"",
  "replace": "| Nfl -> \"/espn-standings/football/nfl/standings\"",
  "caughtBy": "the NFL is a tab of its own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-tab-last",
  "file": "src/Tables.fs",
  "claim": "the NFL tab is last, not after the NHL",
  "find": "let all = [ Nba; Nhl; Nfl; Mls; Epl; Ucl; Uel; Uecl; Championship; LaLiga; Bundesliga; SerieA; Ligue1 ]",
  "replace": "let all = [ Nba; Nhl; Mls; Epl; Ucl; Uel; Uecl; Championship; LaLiga; Bundesliga; SerieA; Ligue1; Nfl ]",
  "caughtBy": "the NFL is a tab of its own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-sport-of-nhl",
  "file": "src/Tables.fs",
  "claim": "the NFL tab is the NHL's games",
  "find": "| Nfl -> Sport.NFL",
  "replace": "| Nfl -> Sport.NHL",
  "caughtBy": "the NFL is a tab of its own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-label-wrong",
  "file": "src/Tables.fs",
  "claim": "the NFL tab is labelled with another name",
  "find": "| Nfl -> \"NFL\"",
  "replace": "| Nfl -> \"National Football\"",
  "caughtBy": "the NFL is a tab of its own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-tables-build-reads-nba",
  "file": "src/Tables.fs",
  "claim": "the NFL tab decodes the NBA's table",
  "find": "| Nfl -> nflFromString body |> Result.map (ofNfl games)",
  "replace": "| Nfl -> nbaFromString body |> Result.map (ofNba games)",
  "caughtBy": "an NFL body is the NFL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-splits-pf-pa-labels-swapped",
  "file": "src/Splits.fs",
  "claim": "points for is labelled points against",
  "find": "| \"PF\" -> \"Points for\"",
  "replace": "| \"PF\" -> \"Points against\"",
  "caughtBy": "Splits.standingsFor NFL: seed in the conference",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-std-splits-record-label-missing",
  "file": "src/Splits.fs",
  "claim": "the NFL record column keeps its terse head in the block",
  "find": "| \"W-L\" | \"W-L-OT\" | \"W-D-L\" | \"W-L-T\" -> \"Record\"",
  "replace": "| \"W-L\" | \"W-L-OT\" | \"W-D-L\" -> \"Record\"",
  "caughtBy": "Splits.standingsFor NFL: seed in the conference",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-defence-higher-is-better",
  "file": "src/Clash.fs",
  "claim": "the best defense is the one that allows the MOST EPA per play",
  "find": "(fun (t: NflTeam) -> t.OffEpa) (fun (t: NflTeam) -> t.DefEpa) true false (fun (t: NflTeam) -> t.Played)",
  "replace": "(fun (t: NflTeam) -> t.OffEpa) (fun (t: NflTeam) -> t.DefEpa) true true (fun (t: NflTeam) -> t.Played)",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-attack-lowest-is-best",
  "file": "src/Clash.fs",
  "claim": "the best offense is the one with the LOWEST EPA per play",
  "find": "(fun (t: NflTeam) -> t.OffEpa) (fun (t: NflTeam) -> t.DefEpa) true false (fun (t: NflTeam) -> t.Played)",
  "replace": "(fun (t: NflTeam) -> t.OffEpa) (fun (t: NflTeam) -> t.DefEpa) false false (fun (t: NflTeam) -> t.Played)",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-offence-and-defence-swapped",
  "file": "src/Clash.fs",
  "claim": "a club's offense EPA is read from its defense column and the reverse",
  "find": "OffEpa = e.OffEpaPerPlay; DefEpa = e.DefEpaPerPlay; Played = g }",
  "replace": "OffEpa = e.DefEpaPerPlay; DefEpa = e.OffEpaPerPlay; Played = g }",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-defence-prints-offense",
  "file": "src/Clash.fs",
  "claim": "the defense's printed EPA is its offense EPA",
  "find": "(possessive def.Who.Name) dRank def.DefEpa)",
  "replace": "(possessive def.Who.Name) dRank def.OffEpa)",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-clash-text-drops-source",
  "file": "src/Clash.fs",
  "claim": "the clash line does not credit nflverse",
  "find": "EPA/play allowed) (nflverse)\"",
  "replace": "EPA/play allowed)\"",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-no-clash-text-drops-source",
  "file": "src/Clash.fs",
  "claim": "the no-clash line does not credit nflverse",
  "find": "in this matchup (nflverse)\"",
  "replace": "in this matchup\"",
  "caughtBy": "no top-5 offense against a top-5 or bottom-5 defense is a defined NO",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-one-direction-only",
  "file": "src/Clash.fs",
  "claim": "only the home side's offense is tried against the visitor's defense",
  "find": "match best (List.choose id [ go h a; go a h ]) with\n        | Some text -> Clash text\n        | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (nflverse)\"",
  "replace": "match best (List.choose id [ go h a ]) with\n        | Some text -> Clash text\n        | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (nflverse)\"",
  "caughtBy": "Rams v Chiefs is the Chiefs' #5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-played-ignores-ties",
  "file": "src/Clash.fs",
  "claim": "games played leaves the ties out",
  "find": "Result.map (fun code -> code, r.GamesPlayed))",
  "replace": "Result.map (fun code -> code, r.Wins + r.Losses))",
  "caughtBy": "games played counts ties",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-played-always-high",
  "file": "src/Clash.fs",
  "claim": "every club has played enough games",
  "find": "Played = g }",
  "replace": "Played = 99 }",
  "caughtBy": "a clash between clubs with fewer than 10 games and no outlier is NOT reported",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-duplicate-club-allowed",
  "file": "src/Clash.fs",
  "claim": "two standings rows for one club are resolved by position",
  "find": "|> List.filter (fun (_, n) -> n > 1) |> List.map fst with",
  "replace": "|> List.filter (fun (_, n) -> n > 2) |> List.map fst with",
  "caughtBy": "two standings rows for one club are Cannot and named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-unknown-abbrev-not-refused",
  "file": "src/Clash.fs",
  "claim": "a standings abbreviation that is no club of the 32 is skipped",
  "find": "match keyed |> List.tryPick (function Error why -> Some why | Ok _ -> None) with",
  "replace": "match (None: string option) with",
  "caughtBy": "a standings abbreviation that is none of the 32 is Cannot and named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-missing-epa-is-zero",
  "file": "src/Clash.fs",
  "claim": "a club missing from the EPA table is a row of zeros",
  "find": "| None, _ -> Error(sprintf \"%s is not in the EPA table\" c.Name)",
  "replace": "| None, _ -> Ok { Who = c; OffEpa = 0.0; DefEpa = 0.0; Played = 0 }",
  "caughtBy": "a club missing from the EPA table is Cannot and named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-missing-standings-is-zero",
  "file": "src/Clash.fs",
  "claim": "a club missing from the standings has played no games",
  "find": "| _, None -> Error(sprintf \"%s is not in the standings\" c.Name))",
  "replace": "| _, None -> Ok { Who = c; OffEpa = 0.0; DefEpa = 0.0; Played = 0 })",
  "caughtBy": "a club missing from the standings is Cannot and named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-unknown-club-is-no-clash",
  "file": "src/Clash.fs",
  "claim": "a club the 32 cannot place is a no-clash",
  "find": "Cannot(sprintf \"the NFL club table (%s)\" why)",
  "replace": "NoClash(sprintf \"the NFL club table (%s)\" why)",
  "caughtBy": "a club the 32 cannot place is named",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-not-read-is-no-clash",
  "file": "src/Clash.fs",
  "claim": "nothing read yet is a no-clash",
  "find": "| NflNotRead -> Cannot \"NFL team stats",
  "replace": "| NflNotRead -> NoClash \"NFL team stats",
  "caughtBy": "nothing read yet is Cannot, not a no",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-epa-failure-reason-lost",
  "file": "src/Clash.fs",
  "claim": "the reason an EPA file failed is not carried",
  "find": "Cannot(sprintf \"NFL team EPA (%s)\" e)",
  "replace": "Cannot(sprintf \"NFL team EPA (%s)\" \"failed\")",
  "caughtBy": "an EPA file that failed is Cannot and carries its reason",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-standings-failure-reason-lost",
  "file": "src/Clash.fs",
  "claim": "the reason the standings failed is not carried",
  "find": "Cannot(sprintf \"NFL standings, for games played (%s)\" st)",
  "replace": "Cannot(sprintf \"NFL standings, for games played (%s)\" \"failed\")",
  "caughtBy": "standings that failed are Cannot",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-both-failures-one-reason",
  "file": "src/Clash.fs",
  "claim": "when both failed only the EPA reason is carried",
  "find": "Cannot(sprintf \"NFL team stats (EPA: %s; standings: %s)\" e st)",
  "replace": "Cannot(sprintf \"NFL team stats (EPA: %s; standings: %s)\" e e)",
  "caughtBy": "when both failed, both reasons are carried",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-scout-nfl-branch-dropped",
  "file": "src/Scout.fs",
  "claim": "an NFL game is judged by the NBA/NHL feed, not its own",
  "find": "| Sport.NFL -> Clash.nflClashFor nfl game.Home game.Away",
  "replace": "| Sport.NFL -> Clash.clashFor feed game.Sport game.Home game.Away",
  "caughtBy": "an NFL game reads the NFL feed and qualifies",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-scout-every-game-is-nfl",
  "file": "src/Scout.fs",
  "claim": "every game is judged by the NFL feed",
  "find": "match game.Sport with\n        | Sport.NFL -> Clash.nflClashFor nfl game.Home game.Away",
  "replace": "match Sport.NFL with\n        | Sport.NFL -> Clash.nflClashFor nfl game.Home game.Away",
  "caughtBy": "an NFL game is not judged by the NBA and NHL feeds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-nofeeds-nfl-answered",
  "file": "src/Scout.fs",
  "claim": "a caller that predates the NFL feed gets an answered, failed feed",
  "find": "NflClash = Clash.NflNotRead; Soccer",
  "replace": "NflClash = Clash.NflAnswered(Clash.Failed \"x\", Clash.Failed \"x\"); Soccer",
  "caughtBy": "Scout.noFeeds reads nothing for the NFL either",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-gateswith-drops-nfl-feed",
  "file": "src/Scout.fs",
  "claim": "the gate list is built without the NFL feed",
  "find": "gateClashFor feeds.Clash feeds.NflClash feeds.Soccer feeds.College game",
  "replace": "gateClashFor feeds.Clash Clash.NflNotRead feeds.Soccer feeds.College game",
  "caughtBy": "the NFL feed in the Feeds record reaches Gate C",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-tableof-ok-is-failed",
  "file": "src/Clash.fs",
  "claim": "tableOf says a value failed",
  "find": "match r with\n    | Ok v -> Loaded v\n    | Error why -> Failed why",
  "replace": "match r with\n    | Ok v -> Failed (string v)\n    | Error why -> Failed why",
  "caughtBy": "tableOf: a value is Loaded with that value",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-clash-tableof-error-is-loaded",
  "file": "src/Clash.fs",
  "claim": "tableOf says an error loaded",
  "find": "match r with\n    | Ok v -> Loaded v\n    | Error why -> Failed why",
  "replace": "match r with\n    | Ok v -> Loaded v\n    | Error _ -> Loaded Unchecked.defaultof<_>",
  "caughtBy": "tableOf: an error is Failed with its reason, never Loaded",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-streak-not-kept",
  "file": "src/StatsView.fs",
  "claim": "the streak is left off the card",
  "find": "let private standingsKept = [ \"Table\"; \"Record\"; \"Home\"; \"Road\"; \"Points for\"; \"Points against\"; \"Streak\" ]",
  "replace": "let private standingsKept = [ \"Table\"; \"Record\"; \"Home\"; \"Road\"; \"Points for\"; \"Points against\" ]",
  "caughtBy": "where the clubs stand is ESPN",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-win-pct-kept",
  "file": "src/StatsView.fs",
  "claim": "the win percentage joins the card's rows",
  "find": "let private standingsKept = [ \"Table\"; \"Record\"; \"Home\"; \"Road\"; \"Points for\"; \"Points against\"; \"Streak\" ]",
  "replace": "let private standingsKept = [ \"Table\"; \"Record\"; \"Win pct\"; \"Home\"; \"Road\"; \"Points for\"; \"Points against\"; \"Streak\" ]",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-standings-filter-open",
  "file": "src/StatsView.fs",
  "claim": "every standings column is drawn on the card",
  "find": "(fun l -> List.contains l standingsKept)",
  "replace": "(fun _ -> true)",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-guard-removed",
  "file": "src/StatsView.fs",
  "claim": "a game that is not the NFL gets the NFL rows",
  "find": "if game.Sport <> Sport.NFL then\n        [], []",
  "replace": "if false then\n        [], []",
  "caughtBy": "a game that is not the NFL gets no matchup row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-cannot-has-no-note",
  "file": "src/StatsView.fs",
  "claim": "a feed that did not load leaves no note",
  "find": "| Splits.Cannot why -> [], [ \"Unavailable: \" + why ]",
  "replace": "| Splits.Cannot why -> [], []",
  "caughtBy": "with nothing read yet the card has no matchup row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-side-has-no-colon",
  "file": "src/StatsView.fs",
  "claim": "a figure is not tied to its club by a colon",
  "find": "let side (name: string) (value: string) = sprintf \"%s: %s\" name value",
  "replace": "let side (name: string) (value: string) = sprintf \"%s %s\" name value",
  "caughtBy": "the season rows name the VISITOR first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-sides-reversed",
  "file": "src/StatsView.fs",
  "claim": "the two clubs are named in the wrong order",
  "find": "| Contest(first, second) -> sprintf \"%s | %s\" first second",
  "replace": "| Contest(first, second) -> sprintf \"%s | %s\" second first",
  "caughtBy": "the season rows name the VISITOR first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-every-label-kept",
  "file": "src/StatsView.fs",
  "claim": "the filter keeps every row of every block",
  "find": "if keep r.Label then",
  "replace": "if true then",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-rows-before-payload",
  "file": "src/StatsView.fs",
  "claim": "the matchup rows come before the payload's own",
  "find": "{ report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "replace": "{ report with Rows = nflRows @ soccerRows @ collegeRows @ nbaRows @ report.Rows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "caughtBy": "the payload's own rows come first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-payload-rows-dropped",
  "file": "src/StatsView.fs",
  "claim": "the payload's own rows are replaced by the matchup rows",
  "find": "{ report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "replace": "{ report with Rows = nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "caughtBy": "the payload's own rows come first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-players-before-season",
  "file": "src/StatsView.fs",
  "claim": "the key players are drawn before the season EPA",
  "find": "[ matchupRows game (fun _ -> true) (Splits.nflSeasonFor m.Nfl game.Sport game.Home game.Away)\n              matchupRows game (fun _ -> true) (Splits.nflPlayersFor m.Nfl game.Sport game.Home game.Away)",
  "replace": "[ matchupRows game (fun _ -> true) (Splits.nflPlayersFor m.Nfl game.Sport game.Home game.Away)\n              matchupRows game (fun _ -> true) (Splits.nflSeasonFor m.Nfl game.Sport game.Home game.Away)",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-no-matchup-is-pinned",
  "file": "src/StatsView.fs",
  "claim": "a card with no matchup read says it was pinned to a capture",
  "find": "let noMatchup : Matchup = { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }",
  "replace": "let noMatchup : Matchup = { Nfl = Nfl.pinned; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }",
  "caughtBy": "with nothing read yet the card has no matchup row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-no-matchup-standings-failed",
  "file": "src/StatsView.fs",
  "claim": "a card with no matchup read says its standings failed",
  "find": "let noMatchup : Matchup = { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }",
  "replace": "let noMatchup : Matchup = { Nfl = Nfl.NotRead; Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsFailed \"x\" }",
  "caughtBy": "with nothing read yet the card has no matchup row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-label-not-upper",
  "file": "src/Stats.fs",
  "claim": "a matchup row's label is not upper case",
  "find": "| MatchupRow(label, _, _) -> label.ToUpper()",
  "replace": "| MatchupRow(label, _, _) -> label",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-value-is-label",
  "file": "src/Stats.fs",
  "claim": "a matchup row's value is its label",
  "find": "| MatchupRow(_, text, _) -> text",
  "replace": "| MatchupRow(label, _, _) -> label",
  "caughtBy": "the season rows name the VISITOR first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-source-always-none",
  "file": "src/Stats.fs",
  "claim": "a matchup row has no source",
  "find": "| MatchupRow(_, _, source) -> Some source",
  "replace": "| MatchupRow(_, _, source) -> None",
  "caughtBy": "each row carries its publisher's own source text",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-tag-keeps-comma",
  "file": "src/Stats.fs",
  "claim": "the source tag keeps a trailing comma",
  "find": "| Some word -> word.TrimEnd(',')",
  "replace": "| Some word -> word",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-tag-is-last-word",
  "file": "src/Stats.fs",
  "claim": "the source tag is the last word",
  "find": "match source.Split(' ') |> Array.tryHead with",
  "replace": "match source.Split(' ') |> Array.tryLast with",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-injury-out-counts-doubtful",
  "file": "src/Splits.fs",
  "claim": "the injury row counts the doubtful as out",
  "find": "(List.length v.Out) (List.length v.Doubtful) (List.length v.Questionable) v.Week",
  "replace": "(List.length v.Doubtful) (List.length v.Doubtful) (List.length v.Questionable) v.Week",
  "caughtBy": "the injury row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-injury-week-is-zero",
  "file": "src/Splits.fs",
  "claim": "the injury row's week is always zero",
  "find": "(List.length v.Out) (List.length v.Doubtful) (List.length v.Questionable) v.Week",
  "replace": "(List.length v.Out) (List.length v.Doubtful) (List.length v.Questionable) 0",
  "caughtBy": "the injury row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-injury-label-renamed",
  "file": "src/Splits.fs",
  "claim": "the injury row is labelled Injury",
  "find": "{ Label = \"Injuries\"; Home = counts hv; Away = counts av }",
  "replace": "{ Label = \"Injury\"; Home = counts hv; Away = counts av }",
  "caughtBy": "has fourteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-injury-sides-swapped",
  "file": "src/Splits.fs",
  "claim": "the injury counts of the two clubs are swapped",
  "find": "{ Label = \"Injuries\"; Home = counts hv; Away = counts av }",
  "replace": "{ Label = \"Injuries\"; Home = counts av; Away = counts hv }",
  "caughtBy": "the injury row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-nfl-stats-injury-source-unstamped",
  "file": "src/Splits.fs",
  "claim": "the injury source shows the whole timestamp, not the day",
  "find": "(stampDay report.Updated), [ { Label = \"Injuries\"",
  "replace": "report.Updated, [ { Label = \"Injuries\"",
  "caughtBy": "the standings rows are credited to ESPN, the players to Next Gen Stats",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-away-score-from-home-side",
  "file": "src/EspnSummary.fs",
  "claim": "an away club's for and against are read from the wrong sides",
  "find": "Some(OnRoad, r.RAwayScore, r.RHomeScore, r.RHomeId)",
  "replace": "Some(OnRoad, r.RHomeScore, r.RAwayScore, r.RHomeId)",
  "caughtBy": "each game's for and against come from the home and away scores",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-home-score-from-away-side",
  "file": "src/EspnSummary.fs",
  "claim": "a home club's for and against are read from the wrong sides",
  "find": "Some(AtHome, r.RHomeScore, r.RAwayScore, r.RAwayId)",
  "replace": "Some(AtHome, r.RAwayScore, r.RHomeScore, r.RAwayId)",
  "caughtBy": "each game's for and against come from the home and away scores",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-markof-reversed",
  "file": "src/EspnSummary.fs",
  "claim": "a bigger score is a loss",
  "find": "if mine > theirs then Won elif mine < theirs then Lost else Drawn",
  "replace": "if mine > theirs then Lost elif mine < theirs then Won else Drawn",
  "caughtBy": "each game's for and against come from the home and away scores",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-result-letter-disagreement-ignored",
  "file": "src/EspnSummary.fs",
  "claim": "ESPN's result letter may disagree with the scores it sent",
  "find": "| Some m when m <> markOf mine theirs ->",
  "replace": "| Some m when (m <> markOf mine theirs) && false ->",
  "caughtBy": "a result letter that disagrees with the scores is an Error",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-unknown-letter-accepted",
  "file": "src/EspnSummary.fs",
  "claim": "a result letter that is not W, D or L is read as a draw",
  "find": "| \"L\" -> Some Lost\n                | _ -> None",
  "replace": "| \"L\" -> Some Lost\n                | _ -> Some Drawn",
  "caughtBy": "a result letter that is not W, D or L",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-atvs-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "atVs \"@\" may be written for the club's home side",
  "find": "| \"@\", _ -> Error(sprintf \"event %s: atVs is \\\"@\\\" but team %s is the home side\" r.RId teamId)",
  "replace": "| \"@\", _ -> Ok OnRoad",
  "caughtBy": "atVs` that disagrees",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-opponent-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "the opponent id may differ from the game's other side",
  "find": "| Ok _ when r.ROpponentId <> opponentId -> Decode.fail",
  "replace": "| Ok _ when false -> Decode.fail",
  "caughtBy": "an opponent id that is not the game's other side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-event-of-another-club-read-as-away",
  "file": "src/EspnSummary.fs",
  "claim": "an event that is not the club's is read as an away game",
  "find": "            else None\n        match side with",
  "replace": "            else Some(OnRoad, r.RAwayScore, r.RHomeScore, r.RHomeId)\n        match side with",
  "caughtBy": "an event that is not a game of the club it is listed under",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-five-game-cap-removed",
  "file": "src/EspnSummary.fs",
  "claim": "a club may have any number of recent games",
  "find": "if List.length r.Games > 5 then",
  "replace": "if List.length r.Games > 500 then",
  "caughtBy": "more than five games for one club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-games-not-sorted",
  "file": "src/EspnSummary.fs",
  "claim": "the games stay in the order the payload sent them",
  "find": "|> Decode.map (fun r -> { r with Games = r.Games |> List.sortBy (fun g -> g.Date, g.Id) })",
  "replace": "|> Decode.map (fun r -> r)",
  "caughtBy": "games are put oldest first by date",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-clubs-matched-by-position",
  "file": "src/EspnSummary.fs",
  "claim": "the two entries of lastFiveGames are the home and away clubs in that order",
  "find": "match teams |> List.tryFind (fun t -> t.TeamId = home.Id), teams |> List.tryFind (fun t -> t.TeamId = away.Id) with",
  "replace": "match List.tryItem 0 teams, List.tryItem 1 teams with",
  "caughtBy": "an entry list that names the AWAY club first still gives each club its own games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-extra-club-allowed",
  "file": "src/EspnSummary.fs",
  "claim": "lastFiveGames may carry a third club",
  "find": "| Some h, Some a when List.length teams = 2 -> Ok",
  "replace": "| Some h, Some a -> Ok",
  "caughtBy": "lastFiveGames that does not hold exactly the home and away clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-away-club-not-required",
  "file": "src/EspnSummary.fs",
  "claim": "lastFiveGames may omit the away club",
  "find": "| Some h, Some a when List.length teams = 2 -> Ok { HomeRecent = h; AwayRecent = a }",
  "replace": "| Some h, _ when List.length teams = 2 -> Ok { HomeRecent = h; AwayRecent = h }",
  "caughtBy": "lastFiveGames that does not hold exactly the home and away clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-sides-swapped",
  "file": "src/EspnSummary.fs",
  "claim": "the header's home club is named as the away club",
  "find": "Decode.succeed (h, a, ls)",
  "replace": "Decode.succeed (a, h, ls)",
  "caughtBy": "the home and away clubs are the header's own",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-third-competitor-allowed",
  "file": "src/EspnSummary.fs",
  "claim": "a header may hold a third competitor",
  "find": "when List.length cs = 2 ->\n            let ls : Linescores option =",
  "replace": "->\n            let ls : Linescores option =",
  "caughtBy": "a header with a third competitor",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-meeting-third-side-allowed",
  "file": "src/EspnSummary.fs",
  "claim": "a meeting may hold a third side",
  "find": "| [ h ], [ a ] when List.length cs = 2 ->",
  "replace": "| [ h ], [ a ] ->",
  "caughtBy": "a meeting with a third side is an Error",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-meeting-home-name-from-away",
  "file": "src/EspnSummary.fs",
  "claim": "a meeting's home side is named from the away competitor",
  "find": "HomeName = h.CName",
  "replace": "HomeName = a.CName",
  "caughtBy": "ESPN's own sentence and its five meetings",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-meeting-home-score-from-away",
  "file": "src/EspnSummary.fs",
  "claim": "a meeting's home score is the away competitor's",
  "find": "HomeScore = h.CScore",
  "replace": "HomeScore = a.CScore",
  "caughtBy": "ESPN's own sentence and its five meetings",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-series-first-entry",
  "file": "src/EspnSummary.fs",
  "claim": "the head-to-head is the first entry whatever its type",
  "find": "match entries |> List.filter (fun (t, _) -> t = \"head-to-head\") with",
  "replace": "match entries |> List.truncate 1 with",
  "caughtBy": "the entry is chosen by its `type`",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-several-head-to-heads-allowed",
  "file": "src/EspnSummary.fs",
  "claim": "the first of several head-to-head entries is read",
  "find": "| _ -> Error \"seasonseries has more than one head-to-head entry\")",
  "replace": "| (_, raw) :: _ -> Decode.fromValue \"$.seasonseries[head-to-head]\" (Decode.object (fun get -> { Summary = get.Required.Field \"summary\" Decode.string; Meetings = get.Required.Field \"events\" (Decode.list meetingDecoder) })) raw)",
  "caughtBy": "two head-to-head entries are an Error",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-no-lastfive-is-empty-form",
  "file": "src/EspnSummary.fs",
  "claim": "an absent lastFiveGames reads as two clubs with no games",
  "find": "| None -> Error \"ESPN's summary carries no lastFiveGames\"",
  "replace": "| None -> Ok { HomeRecent = { TeamId = home.Id; Team = home.Name; Games = [] }; AwayRecent = { TeamId = away.Id; Team = away.Name; Games = [] } }",
  "caughtBy": "an absent lastFiveGames is an ANSWER in words",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-no-seasonseries-is-empty-series",
  "file": "src/EspnSummary.fs",
  "claim": "an absent seasonseries reads as a series with no meetings",
  "find": "| None -> Error \"ESPN's summary carries no seasonseries\"",
  "replace": "| None -> Ok { Summary = \"\"; Meetings = [] }",
  "caughtBy": "an absent seasonseries is an answer in words",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-series-depends-on-form",
  "file": "src/EspnSummary.fs",
  "claim": "a malformed lastFiveGames takes the head-to-head down with it",
  "find": "| Some v -> seriesOf v)",
  "replace": "| Some v -> (match p.LastFive with Some l when (formOf home away l |> Result.isError) -> Error \"form failed\" | _ -> seriesOf v))",
  "caughtBy": "a malformed lastFiveGames does not take the head-to-head down",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-route-path-shortened",
  "file": "src/EspnSummary.fs",
  "claim": "the relay route drops the sports segment",
  "find": "\"/espn-summary/sports/%s/summary?event=%s\"",
  "replace": "\"/espn-summary/%s/summary?event=%s\"",
  "caughtBy": "the relay route is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-score-cap-removed",
  "file": "src/EspnSummary.fs",
  "claim": "a score may have any number of digits",
  "find": "if s <> \"\" && s |> Seq.forall System.Char.IsDigit && s.Length <= 3 then",
  "replace": "if s <> \"\" && s |> Seq.forall System.Char.IsDigit then",
  "caughtBy": "a score of more than three digits is an Error",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-score-negative-accepted",
  "file": "src/EspnSummary.fs",
  "claim": "a score may carry a minus sign",
  "find": "if s <> \"\" && s |> Seq.forall System.Char.IsDigit && s.Length <= 3 then",
  "replace": "if s <> \"\" && s |> Seq.forall (fun c -> System.Char.IsDigit c || c = '-') && s.Length <= 3 then",
  "caughtBy": "a score that is not whole digits",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-stamp-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "a date may be any text",
  "find": "if System.Text.RegularExpressions.Regex.IsMatch(s, @\"^\\d{4}-\\d{2}-\\d{2}\") then",
  "replace": "if true then",
  "caughtBy": "does not open with a day",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-record-soccer-wdl-order",
  "file": "src/Splits.fs",
  "claim": "a soccer record reads wins, losses, draws",
  "find": "elif (sportMeta sport).IsSoccer then sprintf \"%d-%d-%d\" w d l",
  "replace": "elif (sportMeta sport).IsSoccer then sprintf \"%d-%d-%d\" w l d",
  "caughtBy": "a soccer draw reads W-D-L",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-record-nfl-tie-hidden",
  "file": "src/Splits.fs",
  "claim": "a tie in another sport is left out of the record",
  "find": "elif d > 0 then sprintf \"%d-%d-%d\" w l d",
  "replace": "elif false then sprintf \"%d-%d-%d\" w l d",
  "caughtBy": "a draw in another sport is counted after the losses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-scored-conceded-swapped",
  "file": "src/Splits.fs",
  "claim": "scored and conceded are read the wrong way round",
  "find": "sprintf \"%d-%d\" (r.Games |> List.sumBy (fun g -> g.For)) (r.Games |> List.sumBy (fun g -> g.Against))",
  "replace": "sprintf \"%d-%d\" (r.Games |> List.sumBy (fun g -> g.Against)) (r.Games |> List.sumBy (fun g -> g.For))",
  "caughtBy": "Dossier, last five games, soccer",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-results-newest-first",
  "file": "src/Splits.fs",
  "claim": "the results are listed newest first",
  "find": "r.Games |> List.map (fun g -> EspnSummary.markLetter g.Mark) |> String.concat \" \"",
  "replace": "r.Games |> List.rev |> List.map (fun g -> EspnSummary.markLetter g.Mark) |> String.concat \" \"",
  "caughtBy": "the results run oldest first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-latest-game-is-the-oldest",
  "file": "src/Splits.fs",
  "claim": "the latest game is the first listed",
  "find": "match List.tryLast r.Games with",
  "replace": "match List.tryHead r.Games with",
  "caughtBy": "Dossier, last five games, soccer",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-latest-venue-word-swapped",
  "file": "src/Splits.fs",
  "claim": "a home game is shown with the road word",
  "find": "(match g.Played with EspnSummary.AtHome | EspnSummary.NeutralSite -> \"vs\" | EspnSummary.OnRoad -> \"@\")",
  "replace": "(match g.Played with EspnSummary.AtHome | EspnSummary.NeutralSite -> \"@\" | EspnSummary.OnRoad -> \"vs\")",
  "caughtBy": "Dossier, last five games, NFL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-recent-source-relabelled",
  "file": "src/Splits.fs",
  "claim": "the last five games are credited to ESPN with no mention of the match summary",
  "find": "\"ESPN match summary\",\n                [ row \"Results (oldest first)\" resultsText",
  "replace": "\"ESPN\",\n                [ row \"Results (oldest first)\" resultsText",
  "caughtBy": "the block is credited to the ESPN match summary",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-unprobed-sport-is-cannot",
  "file": "src/Splits.fs",
  "claim": "a sport with no probed summary draws a Cannot",
  "find": "| None -> notApplicable",
  "replace": "| None -> cannot \"ESPN match summary (no route)\"",
  "caughtBy": "a sport with no probed summary is NotApplicable",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-pending-says-not-read",
  "file": "src/Splits.fs",
  "claim": "a read in flight says it has not been read",
  "find": "| EspnSummary.Pending -> cannot \"ESPN match summary (reading it now)\"",
  "replace": "| EspnSummary.Pending -> cannot \"ESPN match summary (not read yet)\"",
  "caughtBy": "nothing read yet, a read in flight",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-failed-reason-dropped",
  "file": "src/Splits.fs",
  "claim": "a failed read does not say why",
  "find": "| EspnSummary.Failed why -> cannot (sprintf \"ESPN match summary (%s)\" why)",
  "replace": "| EspnSummary.Failed _ -> cannot \"ESPN match summary (failed)\"",
  "caughtBy": "nothing read yet, a read in flight",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-none-listed-blank",
  "file": "src/Splits.fs",
  "claim": "a club with no games has a blank results row",
  "find": "if List.isEmpty r.Games then \"none listed\" else r.Games |> List.map (fun g -> EspnSummary.markLetter g.Mark)",
  "replace": "if List.isEmpty r.Games then \"\" else r.Games |> List.map (fun g -> EspnSummary.markLetter g.Mark)",
  "caughtBy": "a club with no games listed reads",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-meeting-competition-dropped",
  "file": "src/Splits.fs",
  "claim": "a meeting line leaves out its competition",
  "find": "(match m.Competition with Some c -> \" · \" + c | None -> \"\")",
  "replace": "\"\"",
  "caughtBy": "Dossier, head-to-head: the five meetings",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-meetings-oldest-first",
  "file": "src/Splits.fs",
  "claim": "the meetings are listed oldest first",
  "find": "h.Meetings |> List.map line",
  "replace": "h.Meetings |> List.rev |> List.map line",
  "caughtBy": "Dossier, head-to-head: the five meetings",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-series-error-is-not-applicable",
  "file": "src/Splits.fs",
  "claim": "a head-to-head that cannot be read draws nothing and says nothing",
  "find": "MeetingsCannot(sprintf \"ESPN match summary (%s)\" why)",
  "replace": "MeetingsNotApplicable",
  "caughtBy": "an absent seasonseries (the NFL captures carry none)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-form-error-is-not-applicable",
  "file": "src/Splits.fs",
  "claim": "last five games that cannot be read draw nothing and say nothing",
  "find": "| Error why -> Cannot(sprintf \"ESPN match summary (%s)\" why)\n        | Ok f ->",
  "replace": "| Error _ -> NotApplicable\n        | Ok f ->",
  "caughtBy": "an absent lastFiveGames (a finished NFL game)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-guard-ids-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "a summary is read whichever clubs it is about",
  "find": "if s.Home.Id = h && s.Away.Id = a then Ok s",
  "replace": "if true then Ok s",
  "caughtBy": "a summary of the clubs the other way round, or of another game, is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-guard-away-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "a summary is read when only its home club is the slate row's",
  "find": "if s.Home.Id = h && s.Away.Id = a then Ok s",
  "replace": "if s.Home.Id = h then Ok s",
  "caughtBy": "a summary of the clubs the other way round, or of another game, is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-guard-home-unchecked",
  "file": "src/EspnSummary.fs",
  "claim": "a summary is read when only its away club is the slate row's",
  "find": "if s.Home.Id = h && s.Away.Id = a then Ok s",
  "replace": "if s.Away.Id = a then Ok s",
  "caughtBy": "a summary of the clubs the other way round, or of another game, is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-no-ids-read-anyway",
  "file": "src/EspnSummary.fs",
  "claim": "a slate row with no team ids has its summary read unchecked",
  "find": "    | _ -> Error noTeamIds",
  "replace": "    | _ -> ofBody body",
  "caughtBy": "a slate row with no team ids",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-slate-home-id-from-away-key",
  "file": "src/Desk.fs",
  "claim": "the slate's home team id is read from the away key",
  "find": "HomeTeamId = get.Optional.Field \"home_team_id\" Decode.string",
  "replace": "HomeTeamId = get.Optional.Field \"away_team_id\" Decode.string",
  "caughtBy": "Slate row: home_team_id and away_team_id decode",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-slate-away-id-from-home-key",
  "file": "src/Desk.fs",
  "claim": "the slate's away team id is read from the home key",
  "find": "AwayTeamId = get.Optional.Field \"away_team_id\" Decode.string",
  "replace": "AwayTeamId = get.Optional.Field \"home_team_id\" Decode.string",
  "caughtBy": "Slate row: home_team_id and away_team_id decode",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-slate-null-id-is-empty",
  "file": "src/Desk.fs",
  "claim": "a null team id is read as an empty id",
  "find": "HomeTeamId = get.Optional.Field \"home_team_id\" Decode.string",
  "replace": "HomeTeamId = Some(get.Optional.Field \"home_team_id\" Decode.string |> Option.defaultValue \"\")",
  "caughtBy": "a null or an absent team id is None",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-first-child-only",
  "file": "src/Standings.fs",
  "claim": "a league table is read from its first conference or group only",
  "find": "    Decode.field \"children\" (Decode.list (Decode.at [ \"standings\"; \"entries\" ] (Decode.list soccerEntryDecoder)))\n    |> Decode.map List.concat\n",
  "replace": "    Decode.field \"children\" (Decode.index 0 (Decode.at [ \"standings\"; \"entries\" ] (Decode.list soccerEntryDecoder)))\n",
  "caughtBy": "conferences are ONE list of clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-id-from-abbreviation",
  "file": "src/Standings.fs",
  "claim": "a club's team id is read from its abbreviation",
  "find": "t.Required.Field \"id\" Decode.string, t.Required.Field \"shortDisplayName\" Decode.string, t.Required.Field \"abbreviation\" Decode.string))\n        club, get.Required.Field \"stats\" (Decode.list richStatDecoder))\n    |> Decode.andThen (fun ((id, team, abbrev), stats) ->\n        let c",
  "replace": "t.Required.Field \"abbreviation\" Decode.string, t.Required.Field \"shortDisplayName\" Decode.string, t.Required.Field \"abbreviation\" Decode.string))\n        club, get.Required.Field \"stats\" (Decode.list richStatDecoder))\n    |> Decode.andThen (fun ((id, team, abbrev), stats) ->\n        let c",
  "caughtBy": "the Premier League's first club is Arsenal",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-played-from-points",
  "file": "src/Standings.fs",
  "claim": "games played is read from the points stat",
  "find": "                count \"gamesPlayed\" |> Result.bind (fun played ->\n",
  "replace": "                count \"points\" |> Result.bind (fun played ->\n",
  "caughtBy": "the Premier League's first club is Arsenal",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-goals-swapped",
  "file": "src/Standings.fs",
  "claim": "goals for and goals against are read from each other's stat",
  "find": "                count \"pointsFor\" |> Result.bind (fun goalsFor ->\n                count \"pointsAgainst\" |> Result.map (fun goalsAgainst ->\n",
  "replace": "                count \"pointsAgainst\" |> Result.bind (fun goalsFor ->\n                count \"pointsFor\" |> Result.map (fun goalsAgainst ->\n",
  "caughtBy": "the Premier League's first club is Arsenal",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-negative-count-accepted",
  "file": "src/Standings.fs",
  "claim": "a count below zero is read as a count",
  "find": "if n >= 0 then Ok n else Error(sprintf \"stat \\\"%s\\\" is %d, below zero\" name n))\n",
  "replace": "Ok n)\n",
  "caughtBy": "a payload that is not a table is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-blank-id-accepted",
  "file": "src/Standings.fs",
  "claim": "a blank team id is a team id",
  "find": "if id.Trim() = \"\" then Error \"the team id is blank\"\n            else",
  "replace": "if false then Error \"the team id is blank\"\n            else",
  "caughtBy": "a payload that is not a table is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-duplicate-ids-accepted",
  "file": "src/Standings.fs",
  "claim": "two rows under one team id are a table",
  "find": "            | ids -> Decode.fail (sprintf \"more than one row answers to team id: %s\" (String.concat \", \" ids)))\n\n/// Every club of a soccer league table (all conferences or groups together), or the reason there are none.",
  "replace": "            | _ -> Decode.succeed rows)\n\n/// Every club of a soccer league table (all conferences or groups together), or the reason there are none.",
  "caughtBy": "a payload that is not a table is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-table-empty-accepted",
  "file": "src/Standings.fs",
  "claim": "a table with no entries is a table",
  "find": "        match rows with\n        | [] -> Decode.fail \"the table has no entries\"\n        | _ ->\n            match duplicatedBy (fun (r: SoccerRow) -> r.Id) rows with",
  "replace": "        match rows with\n        | [] -> Decode.succeed rows\n        | _ ->\n            match duplicatedBy (fun (r: SoccerRow) -> r.Id) rows with",
  "caughtBy": "a payload that is not a table is refused",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-league-la-liga-is-serie-a",
  "file": "src/Soccer.fs",
  "claim": "La Liga is read through Serie A's table",
  "find": "    | Sport.LaLiga -> Some \"esp.1\"",
  "replace": "    | Sport.LaLiga -> Some \"ita.1\"",
  "caughtBy": "the sports whose tables are read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-league-europa-league-read",
  "file": "src/Soccer.fs",
  "claim": "the Europa League is read through the Champions League table",
  "find": "    | Sport.UEFAChampionsLeague -> Some \"uefa.champions\"\n    | _ -> None",
  "replace": "    | Sport.UEFAChampionsLeague -> Some \"uefa.champions\"\n    | Sport.UEFAEuropaLeague -> Some \"uefa.champions\"\n    | _ -> None",
  "caughtBy": "the sports whose tables are read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-route-path-changed",
  "file": "src/Soccer.fs",
  "claim": "the route is not the one the Standings tab pulls",
  "find": "sprintf \"/espn-standings/soccer/%s/standings\" key",
  "replace": "sprintf \"/espn-standings/soccer/%s/table\" key",
  "caughtBy": "the route is the one the Standings tab already pulls",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rows-not-asked-is-empty-table",
  "file": "src/Soccer.fs",
  "claim": "a table that was not asked for is an empty table",
  "find": "            | None -> Error(sprintf \"the %s table (not asked for)\" key)",
  "replace": "            | None -> Ok []",
  "caughtBy": "a sport's table is Ok when read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rows-failed-reason-lost",
  "file": "src/Soccer.fs",
  "claim": "a failed table's reason is replaced by a generic one",
  "find": "            | Some(Failed why) -> Error(sprintf \"the %s table (%s)\" key why)",
  "replace": "            | Some(Failed _) -> Error(sprintf \"the %s table (%s)\" key \"unreadable\")",
  "caughtBy": "a sport's table is Ok when read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-tableof-failed-pull-is-empty",
  "file": "src/Soccer.fs",
  "claim": "a failed pull is an empty table",
  "find": "    | Error why -> Failed why\n    | Ok text ->",
  "replace": "    | Error _ -> Loaded []\n    | Ok text ->",
  "caughtBy": "a body read from the relay becomes a Loaded table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-tableof-undecodable-is-empty",
  "file": "src/Soccer.fs",
  "claim": "a body that does not decode is an empty table",
  "find": "        | Ok rows -> Loaded rows\n        | Error why -> Failed why",
  "replace": "        | Ok rows -> Loaded rows\n        | Error _ -> Loaded []",
  "caughtBy": "a body read from the relay becomes a Loaded table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clubs-same-id-both-sides-allowed",
  "file": "src/Soccer.fs",
  "claim": "a slate row naming one club on both sides is read",
  "find": "    | Some h, Some a when h = a -> Error(sprintf \"the slate row names team id %s on both sides\" h)\n",
  "replace": "",
  "caughtBy": "a game's clubs are placed by the slate row's ESPN team ids",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clubs-home-away-swapped",
  "file": "src/Soccer.fs",
  "claim": "the home club is returned second",
  "find": "        | Ok hr, Ok ar -> Ok(hr, ar)",
  "replace": "        | Ok hr, Ok ar -> Ok(ar, hr)",
  "caughtBy": "a game's clubs are placed by the slate row's ESPN team ids",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clubs-no-ids-reason-lost",
  "file": "src/Soccer.fs",
  "claim": "a slate row with no ids is refused without saying why",
  "find": "    | _ -> Error noTeamIds\n\n/// One club",
  "replace": "    | _ -> Error \"no ids\"\n\n/// One club",
  "caughtBy": "a game's clubs are placed by the slate row's ESPN team ids",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rates-on-totals",
  "file": "src/Soccer.fs",
  "claim": "goals per game is the season total",
  "find": "let perGame goals (r: SoccerRow) = float goals / float r.Played",
  "replace": "let perGame goals (r: SoccerRow) = float goals",
  "caughtBy": "goals per game are goals over games PLAYED",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rates-zero-played-not-refused",
  "file": "src/Soccer.fs",
  "claim": "a club with no games has a rate",
  "find": "    if club.Played = 0 then",
  "replace": "    if club.Played < 0 then",
  "caughtBy": "a club that has played no games has no rate",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rates-attack-ties-not-shared",
  "file": "src/Soccer.fs",
  "claim": "clubs level on goals for per game do not share a rank",
  "find": "forOf r > forOf club",
  "replace": "forOf r >= forOf club",
  "caughtBy": "goals per game and the ranks of the clubs that have played",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rates-defence-reversed",
  "file": "src/Soccer.fs",
  "claim": "the most goals against per game is the best defence",
  "find": "againstOf r < againstOf club",
  "replace": "againstOf r > againstOf club",
  "caughtBy": "goals per game and the ranks of the clubs that have played",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-rates-unplayed-clubs-ranked",
  "file": "src/Soccer.fs",
  "claim": "a club with no games is ranked among the rest",
  "find": "let played = rows |> List.filter (fun r -> r.Played > 0)",
  "replace": "let played = rows",
  "caughtBy": "a club that has played no games has no rate",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-decimal-exponent-accepted",
  "file": "src/Fpl.fs",
  "claim": "a number written with an exponent is a plain decimal",
  "find": "Regex(\"^-?[0-9]+(\\\\.[0-9]+)?$\")",
  "replace": "Regex(\"^-?[0-9]+(\\\\.[0-9]+)?([eE][0-9]+)?$\")",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-negative-decimal-accepted",
  "file": "src/Fpl.fs",
  "claim": "an expected value below zero is read",
  "find": "if v >= 0.0 then Decode.succeed v",
  "replace": "if v >= -1000.0 then Decode.succeed v",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-negative-count-accepted",
  "file": "src/Fpl.fs",
  "claim": "a count below zero is read",
  "find": "if n >= 0 then Decode.succeed n else Decode.fail (sprintf \"%s is %d, below zero\" label n)",
  "replace": "Decode.succeed n",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-position-3-is-forward",
  "file": "src/Fpl.fs",
  "claim": "a midfielder is read as a forward",
  "find": "| 3 -> Decode.succeed Midfielder",
  "replace": "| 3 -> Decode.succeed Forward",
  "caughtBy": "the players FPL flags",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-status-u-is-available",
  "file": "src/Fpl.fs",
  "claim": "a player who has left is available",
  "find": "| \"u\" -> Decode.succeed Left",
  "replace": "| \"u\" -> Decode.succeed Available",
  "caughtBy": "a player who has left (status u)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-status-n-is-available",
  "file": "src/Fpl.fs",
  "claim": "a player not available is available",
  "find": "| \"n\" -> Decode.succeed NotAvailable",
  "replace": "| \"n\" -> Decode.succeed Available",
  "caughtBy": "doubtful, injured, not available and suspended",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-status-unknown-accepted",
  "file": "src/Fpl.fs",
  "claim": "a status FPL does not use is read as available",
  "find": "| other -> Decode.fail (sprintf \"%s has status \\\"%s\\\", not one of a, d, i, n, s, u\" label other))",
  "replace": "| _ -> Decode.succeed Available)",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-club-count-unchecked",
  "file": "src/Fpl.fs",
  "claim": "a table of any number of clubs is FPL's",
  "find": "if List.length clubs <> CLUBS then",
  "replace": "if false then",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-club-id-repeat-accepted",
  "file": "src/Fpl.fs",
  "claim": "two clubs under one id are accepted",
  "find": "repeated (fun (c: Club) -> c.Id) clubs",
  "replace": "repeated (fun (c: Club) -> c.Id) (List.truncate 0 clubs)",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-club-short-repeat-accepted",
  "file": "src/Fpl.fs",
  "claim": "two clubs under one short name are accepted",
  "find": "repeated (fun (c: Club) -> c.Short) clubs",
  "replace": "repeated (fun (c: Club) -> c.Short) (List.truncate 0 clubs)",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-player-id-repeat-accepted",
  "file": "src/Fpl.fs",
  "claim": "two players under one id are accepted",
  "find": "repeated (fun (p: Player) -> p.Id) players with",
  "replace": "repeated (fun (p: Player) -> p.Id) (List.truncate 0 players) with",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-stranger-player-accepted",
  "file": "src/Fpl.fs",
  "claim": "a player on no club of the table is accepted",
  "find": "let strangers = players |> List.filter (fun p -> not (Set.contains p.Club ids))",
  "replace": "let strangers = players |> List.filter (fun p -> false)",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-no-players-accepted",
  "file": "src/Fpl.fs",
  "claim": "a body with no players is FPL's",
  "find": "| [], _ -> Decode.fail \"FPL lists no players\"",
  "replace": "| [], _ -> Decode.succeed { Clubs = clubs; Players = players }",
  "caughtBy": "a body that is not FPL's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-abbrev-city-pair-lost",
  "file": "src/Fpl.fs",
  "claim": "ESPN's MNC is not joined to FPL's MCI",
  "find": "[ (\"MNC\", \"MCI\"); (\"MAN\", \"MUN\") ]",
  "replace": "[ (\"MAN\", \"MUN\") ]",
  "caughtBy": "an ESPN abbreviation names its FPL club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-abbrev-united-pair-lost",
  "file": "src/Fpl.fs",
  "claim": "ESPN's MAN is not joined to FPL's MUN",
  "find": "[ (\"MNC\", \"MCI\"); (\"MAN\", \"MUN\") ]",
  "replace": "[ (\"MNC\", \"MCI\") ]",
  "caughtBy": "an ESPN abbreviation names its FPL club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-abbrev-unplaced-guessed",
  "file": "src/Fpl.fs",
  "claim": "an abbreviation that names no club is given the first club",
  "find": "| None -> Error(sprintf \"ESPN's abbreviation %s names no FPL club\" abbrev)",
  "replace": "| None -> Ok(List.head b.Clubs)",
  "caughtBy": "an ESPN abbreviation names its FPL club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-xg-truncated-not-rounded",
  "file": "src/Fpl.fs",
  "claim": "expected goals are cut to hundredths instead of rounded",
  "find": "int (System.Math.Round(value p * 100.0))",
  "replace": "int (value p * 100.0)",
  "caughtBy": "each club's expected goals",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-xg-rank-ascending",
  "file": "src/Fpl.fs",
  "claim": "the club with the least expected goals ranks first",
  "find": "xgOf c > xgOf club",
  "replace": "xgOf c < xgOf club",
  "caughtBy": "each club's expected goals",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-xg-rank-ties-not-shared",
  "file": "src/Fpl.fs",
  "claim": "clubs level on expected goals do not share a rank",
  "find": "xgOf c > xgOf club",
  "replace": "xgOf c >= xgOf club",
  "caughtBy": "each club's expected goals",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-goals-rank-ascending",
  "file": "src/Fpl.fs",
  "claim": "the club with the fewest goals ranks first",
  "find": "goalsOf c > goalsOf club",
  "replace": "goalsOf c < goalsOf club",
  "caughtBy": "each club's expected goals",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-goals-without-left",
  "file": "src/Fpl.fs",
  "claim": "a departed player's goals are not the club's",
  "find": "let goalsOf (c: Club) = ofClub c |> List.sumBy (fun p -> p.Goals)",
  "replace": "let goalsOf (c: Club) = ofClub c |> List.filter (fun p -> p.Status <> Left) |> List.sumBy (fun p -> p.Goals)",
  "caughtBy": "a player who has left (status u)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-xg-without-left",
  "file": "src/Fpl.fs",
  "claim": "a departed player's expected goals are not the club's",
  "find": "let xgOf (c: Club) = hundredths (fun p -> p.Xg) (ofClub c)",
  "replace": "let xgOf (c: Club) = hundredths (fun p -> p.Xg) (ofClub c |> List.filter (fun p -> p.Status <> Left))",
  "caughtBy": "a player who has left (status u)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-leaders-include-left",
  "file": "src/Fpl.fs",
  "claim": "a player who has left can lead his old club",
  "find": "let here = mine |> List.filter (fun p -> p.Status <> Left)",
  "replace": "let here = mine",
  "caughtBy": "a player who has left (status u)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-standout-zero-allowed",
  "file": "src/Fpl.fs",
  "claim": "a player on zero can lead a measure",
  "find": "List.filter (fun p -> value p > 0.0)",
  "replace": "List.filter (fun p -> value p >= 0.0)",
  "caughtBy": "a measure no player of the club is above zero on has no leader",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-standout-tie-first-only",
  "file": "src/Fpl.fs",
  "claim": "a tie at the top names one player",
  "find": "candidates |> List.filter (fun p -> value p = top) |> List.sortBy (fun p -> -p.Minutes, p.Name)",
  "replace": "candidates |> List.filter (fun p -> value p = top) |> List.sortBy (fun p -> -p.Minutes, p.Name) |> List.truncate 1",
  "caughtBy": "a tie at the top is named whole",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-standout-tie-fewest-minutes-first",
  "file": "src/Fpl.fs",
  "claim": "a tie is ordered fewest minutes first",
  "find": "candidates |> List.filter (fun p -> value p = top) |> List.sortBy (fun p -> -p.Minutes, p.Name)",
  "replace": "candidates |> List.filter (fun p -> value p = top) |> List.sortBy (fun p -> p.Minutes, p.Name)",
  "caughtBy": "a tie at the top is named whole",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-unavailable-fewest-minutes-first",
  "file": "src/Fpl.fs",
  "claim": "the flagged players are ordered fewest minutes first",
  "find": "        |> List.filter (fun p -> p.Status = Doubtful || p.Status = Injured || p.Status = NotAvailable || p.Status = Suspended)\n        |> List.sortBy (fun p -> -p.Minutes, p.Name)",
  "replace": "        |> List.filter (fun p -> p.Status = Doubtful || p.Status = Injured || p.Status = NotAvailable || p.Status = Suspended)\n        |> List.sortBy (fun p -> p.Minutes, p.Name)",
  "caughtBy": "doubtful, injured, not available and suspended are flagged",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-unavailable-drops-suspended",
  "file": "src/Fpl.fs",
  "claim": "a suspended player is not flagged",
  "find": " || p.Status = NotAvailable || p.Status = Suspended)",
  "replace": " || p.Status = NotAvailable)",
  "caughtBy": "doubtful, injured, not available and suspended are flagged",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-unavailable-drops-doubtful",
  "file": "src/Fpl.fs",
  "claim": "a doubtful player is not flagged",
  "find": "p.Status = Doubtful || p.Status = Injured",
  "replace": "p.Status = Injured",
  "caughtBy": "doubtful, injured, not available and suspended are flagged",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-unavailable-includes-available",
  "file": "src/Fpl.fs",
  "claim": "an available player is flagged",
  "find": "p.Status = Doubtful || p.Status = Injured",
  "replace": "p.Status = Available || p.Status = Doubtful || p.Status = Injured",
  "caughtBy": "doubtful, injured, not available and suspended are flagged",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-threat-from-xg-only",
  "file": "src/Fpl.fs",
  "claim": "the top threat is the expected goals alone",
  "find": "Threat = standout (fun p -> p.Xgi) here",
  "replace": "Threat = standout (fun p -> p.Xg) here",
  "caughtBy": "the top threat (expected goals + assists)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-creator-from-involvements",
  "file": "src/Fpl.fs",
  "claim": "the top creator is the expected goal involvements",
  "find": "Creator = standout (fun p -> p.Xa) here",
  "replace": "Creator = standout (fun p -> p.Xgi) here",
  "caughtBy": "the top threat (expected goals + assists)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-inform-from-xg",
  "file": "src/Fpl.fs",
  "claim": "the in-form player is read from expected goals",
  "find": "InForm = standout (fun p -> p.Form) here",
  "replace": "InForm = standout (fun p -> p.Xg) here",
  "caughtBy": "the top threat (expected goals + assists)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-pinned-is-not-read",
  "file": "src/Fpl.fs",
  "claim": "a pinned page reads as not asked",
  "find": "let pinned : Feed = Answered(Error \"not fetched on a pinned capture\")",
  "replace": "let pinned : Feed = NotRead",
  "caughtBy": "a page pinned to a capture has read nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-xg-rank-column-wrong",
  "file": "src/Splits.fs",
  "claim": "the squad xG is printed with the goals rank",
  "find": "sprintf \"%.2f (#%d)\" s.Xg s.XgRank",
  "replace": "sprintf \"%.2f (#%d)\" s.Xg s.GoalsRank",
  "caughtBy": "EPL Dossier, squad numbers",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-also-championship",
  "file": "src/Splits.fs",
  "claim": "the Championship is given Premier League blocks",
  "find": "    match g.Sport with\n    | Sport.EPL ->\n        match fpl with",
  "replace": "    match g.Sport with\n    | Sport.EPL | Sport.EFLChampionship ->\n        match fpl with",
  "caughtBy": "a game that is not the Premier League draws nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-not-read-is-not-applicable",
  "file": "src/Splits.fs",
  "claim": "an unread FPL feed draws nothing",
  "find": "| Fpl.NotRead -> Cannot(sprintf \"%s (not read yet)\" what)",
  "replace": "| Fpl.NotRead -> NotApplicable",
  "caughtBy": "a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-fpl-reason-lost",
  "file": "src/Splits.fs",
  "claim": "FPL's refusal reason is replaced by a generic one",
  "find": "| Fpl.Answered(Error why) -> Cannot(sprintf \"%s (%s)\" what why)",
  "replace": "| Fpl.Answered(Error _) -> Cannot(sprintf \"%s (unavailable)\" what)",
  "caughtBy": "a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-placing-reason-lost",
  "file": "src/Splits.fs",
  "claim": "the reason the clubs could not be placed is lost",
  "find": "| Error why -> Cannot(sprintf \"%s (placing the clubs: %s)\" what why)",
  "replace": "| Error _ -> Cannot(sprintf \"%s (placing the clubs)\" what)",
  "caughtBy": "a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-abbrev-reason-lost",
  "file": "src/Splits.fs",
  "claim": "the reason an abbreviation placed no FPL club is lost",
  "find": "                | Error why, _\n                | _, Error why -> Cannot(sprintf \"%s (%s)\" what why)",
  "replace": "                | Error _, _\n                | _, Error _ -> Cannot(sprintf \"%s (no FPL club)\" what)",
  "caughtBy": "a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "the home club's squad is set in the away column",
  "find": "| Ok hc, Ok ac -> build (Fpl.squadFor b hc) (Fpl.squadFor b ac)",
  "replace": "| Ok hc, Ok ac -> build (Fpl.squadFor b ac) (Fpl.squadFor b hc)",
  "caughtBy": "EPL Dossier",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-suspended-flag-lost",
  "file": "src/Splits.fs",
  "claim": "a suspended player is not marked in the cell",
  "find": "| Fpl.Suspended -> \" — suspended\"",
  "replace": "| Fpl.Suspended -> \"\"",
  "caughtBy": "EPL Dossier, key players",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-tie-first-only",
  "file": "src/Splits.fs",
  "claim": "a tie is named by its first player in the cell",
  "find": "let who = top.Who |> List.map (fun p ->",
  "replace": "let who = top.Who |> List.truncate 1 |> List.map (fun p ->",
  "caughtBy": "EPL Dossier, key players",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-none-above-zero-blank",
  "file": "src/Splits.fs",
  "claim": "a club with no leader is a blank cell",
  "find": "| None -> \"none above 0\"",
  "replace": "| None -> \"\"",
  "caughtBy": "the words the real capture never needs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-no-reason-blank",
  "file": "src/Splits.fs",
  "claim": "a flagged player with no news has no reason shown",
  "find": "(if p.News.Trim() = \"\" then \"no reason given\" else p.News.Trim())",
  "replace": "(p.News.Trim())",
  "caughtBy": "the words the real capture never needs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-fpl-epl-none-flagged-blank",
  "file": "src/Splits.fs",
  "claim": "a club with no one flagged is a blank cell",
  "find": "if List.isEmpty s.Unavailable then \"none flagged by FPL\"",
  "replace": "if List.isEmpty s.Unavailable then \"\"",
  "caughtBy": "EPL Dossier, availability",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-not-applicable-lost",
  "file": "src/Splits.fs",
  "claim": "a sport with no table read is given a Cannot instead of nothing",
  "find": "match Soccer.leagueOf g.Sport with\n    | None -> NotApplicable\n    | Some _ ->\n        let placed",
  "replace": "match Soccer.leagueOf g.Sport with\n    | None -> Cannot \"no table\"\n    | Some _ ->\n        let placed",
  "caughtBy": "Goals per game: a sport no table is read for draws nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "the home club's rates are set in the away column",
  "find": "match Soccer.ratesOf rows h, Soccer.ratesOf rows a with\n            | Ok hr, Ok ar ->",
  "replace": "match Soccer.ratesOf rows a, Soccer.ratesOf rows h with\n            | Ok hr, Ok ar ->",
  "caughtBy": "Goals per game, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-placing-reason-lost",
  "file": "src/Splits.fs",
  "claim": "the reason the clubs could not be placed is replaced by a generic one",
  "find": "        | Error why -> Cannot(sprintf \"Goals per game (%s)\" why)\n        | Ok(rows, h, a) ->",
  "replace": "        | Error _ -> Cannot \"Goals per game (unavailable)\"\n        | Ok(rows, h, a) ->",
  "caughtBy": "Goals per game: a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-rate-reason-lost",
  "file": "src/Splits.fs",
  "claim": "the reason a club has no rate is replaced by a generic one",
  "find": "            | Error why, _\n            | _, Error why -> Cannot(sprintf \"Goals per game (%s)\" why)\n",
  "replace": "            | Error _, _\n            | _, Error _ -> Cannot \"Goals per game (no rate)\"\n",
  "caughtBy": "Goals per game: a block that cannot be drawn says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-for-uses-against-rank",
  "file": "src/Splits.fs",
  "claim": "the goals-for row prints the goals-against rank",
  "find": "rateCell r.ForPerGame r.ForRank r.Of)\n                      row \"Goals against / game\" (fun r -> rateCell r.AgainstPerGame r.AgainstRank r.Of) ]",
  "replace": "rateCell r.ForPerGame r.AgainstRank r.Of)\n                      row \"Goals against / game\" (fun r -> rateCell r.AgainstPerGame r.AgainstRank r.Of) ]",
  "caughtBy": "Goals per game, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-against-uses-for-rate",
  "file": "src/Splits.fs",
  "claim": "the goals-against row prints the goals-for rate",
  "find": "rateCell r.AgainstPerGame r.AgainstRank r.Of) ]\n                )",
  "replace": "rateCell r.ForPerGame r.AgainstRank r.Of) ]\n                )",
  "caughtBy": "Goals per game, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-denominator-off-by-one",
  "file": "src/Splits.fs",
  "claim": "the number of clubs ranked is printed one too many",
  "find": "sprintf \"%.2f (#%d of %d)\" value rank ofClubs",
  "replace": "sprintf \"%.2f (#%d of %d)\" value rank (ofClubs + 1)",
  "caughtBy": "Goals per game, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-one-decimal",
  "file": "src/Splits.fs",
  "claim": "the rate is printed to one place",
  "find": "sprintf \"%.2f (#%d of %d)\" value rank ofClubs",
  "replace": "sprintf \"%.1f (#%d of %d)\" value rank ofClubs",
  "caughtBy": "Goals per game, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-laliga-sport-is-serie-a",
  "file": "src/Tables.fs",
  "claim": "the La Liga tab is the Serie A sport",
  "find": "    | LaLiga -> Sport.LaLiga\n",
  "replace": "    | LaLiga -> Sport.SerieA\n",
  "caughtBy": "Tables: the five domestic soccer leagues are tabs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-ligue1-route-is-bundesliga",
  "file": "src/Tables.fs",
  "claim": "the Ligue 1 tab pulls the Bundesliga table",
  "find": "| Ligue1 -> \"/espn-standings/soccer/fra.1/standings\"",
  "replace": "| Ligue1 -> \"/espn-standings/soccer/ger.1/standings\"",
  "caughtBy": "Tables: the five domestic soccer leagues are tabs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-championship-label-changed",
  "file": "src/Tables.fs",
  "claim": "the Championship tab is labelled otherwise",
  "find": "| Championship -> \"EFL Championship\"\n    | LaLiga -> \"La Liga\"",
  "replace": "| Championship -> \"Championship\"\n    | LaLiga -> \"La Liga\"",
  "caughtBy": "Tables: the five domestic soccer leagues are tabs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-domestic-cutline-invented",
  "file": "src/Tables.fs",
  "claim": "a domestic league is drawn a line its feed does not state (a hard-coded place in place of the feed's own; re-anchored 2026-12-05 for the owner ruling \"Zones from the feed\")",
  "find": "ofDomestic Ligue1 \"Ligue 1\" games cut rows",
  "replace": "ofDomestic Ligue1 \"Ligue 1\" games [ 4 ] rows",
  "caughtBy": "Tables.build, the domestic leagues: each real capture is one table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-serie-a-heading-wrong",
  "file": "src/Tables.fs",
  "claim": "the Serie A table is headed otherwise",
  "find": "ofDomestic SerieA \"Serie A\" games",
  "replace": "ofDomestic SerieA \"Serie B\" games",
  "caughtBy": "Tables.build, the domestic leagues: each real capture is one table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-goals-tab-order-changed",
  "file": "src/Tables.fs",
  "claim": "Ligue 1 comes before Serie A in tab order",
  "find": "Bundesliga; SerieA; Ligue1 ]",
  "replace": "Bundesliga; Ligue1; SerieA ]",
  "caughtBy": "Tables.defaultLeague: a slate of only a Bundesliga game opens",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-attack-from-goals-against",
  "file": "src/Clash.fs",
  "claim": "a club's attack is its goals against per game",
  "find": "Attack = float r.GoalsFor / float r.Played;",
  "replace": "Attack = float r.GoalsAgainst / float r.Played;",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-defence-from-goals-for",
  "file": "src/Clash.fs",
  "claim": "a club's defense is its goals for per game",
  "find": "Defence = float r.GoalsAgainst / float r.Played }",
  "replace": "Defence = float r.GoalsFor / float r.Played }",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-attack-on-totals",
  "file": "src/Clash.fs",
  "claim": "a club's attack is its season total of goals for",
  "find": "Attack = float r.GoalsFor / float r.Played;",
  "replace": "Attack = float r.GoalsFor;",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-defence-higher-is-better",
  "file": "src/Clash.fs",
  "claim": "the best defense is the one that concedes the MOST",
  "find": "(fun (t: SoccerTeam) -> t.Defence) true false",
  "replace": "(fun (t: SoccerTeam) -> t.Defence) true true",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-attack-lower-is-better",
  "file": "src/Clash.fs",
  "claim": "the best attack is the one that scores the FEWEST",
  "find": "(fun (t: SoccerTeam) -> t.Defence) true false",
  "replace": "(fun (t: SoccerTeam) -> t.Defence) false false",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-unplayed-ranked-as-zero",
  "file": "src/Clash.fs",
  "claim": "a club with no games is ranked on a rate of zero",
  "find": "let team (r: SoccerRow) = { Club = r; Attack = float r.GoalsFor / float r.Played; Defence = float r.GoalsAgainst / float r.Played }\n            soccerClash (rows |> List.filter (fun r -> r.Played > 0) |> List.map team) (team h) (team a)",
  "replace": "let team (r: SoccerRow) = { Club = r; Attack = (if r.Played = 0 then 0.0 else float r.GoalsFor / float r.Played); Defence = (if r.Played = 0 then 0.0 else float r.GoalsAgainst / float r.Played) }\n            soccerClash (rows |> List.map team) (team h) (team a)",
  "caughtBy": "a club that has played no games is left out of the ranking",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-unplayed-club-is-no-clash",
  "file": "src/Clash.fs",
  "claim": "a club with no games is a defined no",
  "find": "        | Error why, _\n        | _, Error why -> Cannot(sprintf \"soccer goals per game (%s)\" why)\n        | Ok _, Ok _ ->",
  "replace": "        | Error _, _\n        | _, Error _ -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"\n        | Ok _, Ok _ ->",
  "caughtBy": "a gate that cannot be answered says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-placing-reason-lost",
  "file": "src/Clash.fs",
  "claim": "the reason the clubs could not be placed is replaced by a generic one",
  "find": "    | Error why -> Cannot(sprintf \"soccer goals per game (%s)\" why)\n    | Ok(rows, h, a) ->",
  "replace": "    | Error _ -> Cannot \"soccer goals per game (unavailable)\"\n    | Ok(rows, h, a) ->",
  "caughtBy": "a gate that cannot be answered says why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-no-clash-text-changed",
  "file": "src/Clash.fs",
  "claim": "the defined no is worded otherwise",
  "find": "    | None -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "replace": "    | None -> NoClash \"no clash\"",
  "caughtBy": "a matchup with no top-5 attack meeting",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-possessive-dropped",
  "file": "src/Clash.fs",
  "claim": "the attacker is named without its possessive",
  "find": "(possessive att.Club.Team) aRank att.Attack",
  "replace": "att.Club.Team aRank att.Attack",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-one-decimal",
  "file": "src/Clash.fs",
  "claim": "the attack is printed to one place",
  "find": "%s #%d attack (%.2f goals a game)",
  "replace": "%s #%d attack (%.1f goals a game)",
  "caughtBy": "Gate C, soccer, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-only-home-direction",
  "file": "src/Clash.fs",
  "claim": "only the home side's attack is tried",
  "find": "best (List.choose id [ go home away; go away home ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "replace": "best (List.choose id [ go home away ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "caughtBy": "when both directions qualify the stronger kind wins",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-away-direction-first",
  "file": "src/Clash.fs",
  "claim": "the away side's attack is tried first, so it wins a tie",
  "find": "best (List.choose id [ go home away; go away home ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "replace": "best (List.choose id [ go away home; go home away ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 attack meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "caughtBy": "two clubs level on every rate tie",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-dispatch-lost",
  "file": "src/Scout.fs",
  "claim": "a soccer game is judged by the NBA/NHL dispatcher",
  "find": "        | sport when (Soccer.leagueOf sport).IsSome -> Clash.soccerClashFor soccer game\n",
  "replace": "",
  "caughtBy": "Scout.gateClashFor: a soccer game reads the soccer feed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-soccer-feed-dropped",
  "file": "src/Scout.fs",
  "claim": "the Feeds record's soccer feed is not passed to Gate C",
  "find": "gateClashFor feeds.Clash feeds.NflClash feeds.Soccer feeds.College game",
  "replace": "gateClashFor feeds.Clash feeds.NflClash Soccer.NotRead feeds.College game",
  "caughtBy": "the soccer feed in the Feeds record reaches Gate C",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-soccer-clash-nofeeds-soccer-answered",
  "file": "src/Scout.fs",
  "claim": "noFeeds has read an empty set of soccer tables",
  "find": "Soccer = Soccer.NotRead; College = College.NotRead; Stakes",
  "replace": "Soccer = Soccer.Answered Map.empty; College = College.NotRead; Stakes",
  "caughtBy": "Scout.noFeeds reads nothing for soccer either",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-gate-lost",
  "file": "src/StatsView.fs",
  "claim": "a sport the page reads no table for is given soccer rows",
  "find": "    match Soccer.leagueOf game.Sport with\n    | None -> [], []\n    | Some _ ->\n        let parts =\n            [ matchupRows game (fun l -> List.contains l soccerStandingsKept)",
  "replace": "    match Some \"x\" with\n    | None -> [], []\n    | Some _ ->\n        let parts =\n            [ matchupRows game (fun l -> List.contains l soccerStandingsKept)",
  "caughtBy": "Stats tab: a sport the page reads no table for gets no soccer row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-played-dropped",
  "file": "src/StatsView.fs",
  "claim": "the table's Played column is left out of the soccer card",
  "find": "\"Table\"; \"Played\"; \"Goal diff\"; \"Points\"; \"Goals for-against\" ]",
  "replace": "\"Table\"; \"Goal diff\"; \"Points\"; \"Goals for-against\" ]",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-record-kept",
  "file": "src/StatsView.fs",
  "claim": "the soccer card keeps every column the table prints (MLS Record)",
  "find": "(fun l -> List.contains l soccerStandingsKept)",
  "replace": "(fun _ -> true)",
  "caughtBy": "Stats tab, MLS: the table's Record column is left out",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-kept-is-the-nfl-list",
  "file": "src/StatsView.fs",
  "claim": "the soccer card keeps the NFL's columns",
  "find": "(fun l -> List.contains l soccerStandingsKept)",
  "replace": "(fun l -> List.contains l standingsKept)",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-standings-dropped",
  "file": "src/StatsView.fs",
  "claim": "the table rows are not drawn on the soccer card",
  "find": "            [ matchupRows game (fun l -> List.contains l soccerStandingsKept) (Splits.standingsFor m.Standings game.Sport game.Home game.Away)\n",
  "replace": "            [ \n",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-goals-dropped",
  "file": "src/StatsView.fs",
  "claim": "the goals per game rows are not drawn on the soccer card",
  "find": "              matchupRows game (fun _ -> true) (Splits.soccerGoalsFor m.Soccer game)\n",
  "replace": "",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-squad-dropped",
  "file": "src/StatsView.fs",
  "claim": "the squad rows are not drawn on the soccer card",
  "find": "              matchupRows game (fun _ -> true) (Splits.eplSquadFor m.Fpl m.Soccer game)\n",
  "replace": "",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-players-dropped",
  "file": "src/StatsView.fs",
  "claim": "the key players rows are not drawn on the soccer card",
  "find": "              matchupRows game (fun _ -> true) (Splits.eplPlayersFor m.Fpl m.Soccer game)\n",
  "replace": "",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flags-dropped",
  "file": "src/StatsView.fs",
  "claim": "the FPL flag counts are not drawn on the soccer card",
  "find": "              matchupRows game (fun _ -> true) (Splits.eplAvailabilityCountsFor m.Fpl m.Soccer game) ]",
  "replace": "              ]",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flags-are-the-names",
  "file": "src/StatsView.fs",
  "claim": "the card carries the full flagged list rather than a count",
  "find": "(Splits.eplAvailabilityCountsFor m.Fpl m.Soccer game)",
  "replace": "(Splits.eplAvailabilityFor m.Fpl m.Soccer game)",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-goals-before-table",
  "file": "src/StatsView.fs",
  "claim": "the goals rows come before the table rows",
  "find": "            [ matchupRows game (fun l -> List.contains l soccerStandingsKept) (Splits.standingsFor m.Standings game.Sport game.Home game.Away)\n              matchupRows game (fun _ -> true) (Splits.soccerGoalsFor m.Soccer game)\n",
  "replace": "            [ matchupRows game (fun _ -> true) (Splits.soccerGoalsFor m.Soccer game)\n              matchupRows game (fun l -> List.contains l soccerStandingsKept) (Splits.standingsFor m.Standings game.Sport game.Home game.Away)\n",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-notes-dropped",
  "file": "src/StatsView.fs",
  "claim": "a soccer game's notes do not come back with its report",
  "find": "{ report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "replace": "{ report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ collegeNotes @ nbaNotes",
  "caughtBy": "StatsView.reportWith: the notes for a soccer game's unread feeds come back",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-rows-dropped",
  "file": "src/StatsView.fs",
  "claim": "a soccer game's rows do not follow the payload's in its report",
  "find": "{ report with Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "replace": "{ report with Rows = report.Rows @ nflRows @ collegeRows @ nbaRows }, nflNotes @ soccerNotes @ collegeNotes @ nbaNotes",
  "caughtBy": "StatsView.reportWith: for a Premier League game the payload's own rows come first",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-nomatchup-soccer-answered",
  "file": "src/StatsView.fs",
  "claim": "nothing read is an empty answer from the tables",
  "find": "Soccer = Soccer.NotRead; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }",
  "replace": "Soccer = Soccer.Answered Map.empty; College = College.NotRead; Cbb = Cbb.notServed; Cfb = Cfb.notServed; Fpl = Fpl.NotRead; TeamStats = Clash.NotRead; NbaLeaders = Milestones.SeasonNotRead; MlsMetrics = SoccerIntel.MlsNotRead; Standings = fun _ -> Splits.StandingsNotRead }",
  "caughtBy": "Stats tab, Premier League: with nothing read yet the card has no matchup row and five notes",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-note-prefix-lost",
  "file": "src/StatsView.fs",
  "claim": "a note does not say it is unavailable",
  "find": "| Splits.Cannot why -> [], [ \"Unavailable: \" + why ]",
  "replace": "| Splits.Cannot why -> [], [ why ]",
  "caughtBy": "Stats tab, Premier League: with nothing read yet the card has no matchup row and five notes",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flag-injured-counts-doubtful",
  "file": "src/Splits.fs",
  "claim": "the injured count is the doubtful count",
  "find": "(n Fpl.Injured) (n Fpl.Doubtful) (n Fpl.Suspended) (n Fpl.NotAvailable)",
  "replace": "(n Fpl.Doubtful) (n Fpl.Doubtful) (n Fpl.Suspended) (n Fpl.NotAvailable)",
  "caughtBy": "Stats tab, Premier League: the flag row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flag-suspended-counts-unavailable",
  "file": "src/Splits.fs",
  "claim": "the suspended count is the not-available count",
  "find": "(n Fpl.Injured) (n Fpl.Doubtful) (n Fpl.Suspended) (n Fpl.NotAvailable)",
  "replace": "(n Fpl.Injured) (n Fpl.Doubtful) (n Fpl.NotAvailable) (n Fpl.NotAvailable)",
  "caughtBy": "Stats tab, Premier League: the flag row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flag-counts-everyone",
  "file": "src/Splits.fs",
  "claim": "every count is the number of flagged players, whatever their status",
  "find": "List.filter (fun p -> p.Status = status) |> List.length\n            sprintf \"%d injured",
  "replace": "List.filter (fun _ -> true) |> List.length\n            sprintf \"%d injured",
  "caughtBy": "Stats tab, Premier League: the flag row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flag-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "the flag counts of the two clubs are given the wrong way round",
  "find": "Splits(fplSource, [ { Label = \"Flagged by FPL\"; Home = counts h; Away = counts a } ])",
  "replace": "Splits(fplSource, [ { Label = \"Flagged by FPL\"; Home = counts a; Away = counts h } ])",
  "caughtBy": "Stats tab, Premier League: the flag row COUNTS each club",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-flag-label-changed",
  "file": "src/Splits.fs",
  "claim": "the flag row is labelled as the Dossier's names block",
  "find": "{ Label = \"Flagged by FPL\"; Home = counts h; Away = counts a }",
  "replace": "{ Label = \"Flagged\"; Home = counts h; Away = counts a }",
  "caughtBy": "Stats tab, Premier League: a game with every feed read has thirteen matchup rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-statssoccer-fpl-source-leads-with-fantasy",
  "file": "src/Splits.fs",
  "claim": "the FPL source text starts with a word that is not the publisher's name",
  "find": "let private fplSource = \"FPL (Fantasy Premier League), season to date\"",
  "replace": "let private fplSource = \"Fantasy Premier League (FPL), season to date\"",
  "caughtBy": "Stats tab, Premier League: the squad rows are credited to FPL",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-cfb-home-away-swapped",
  "file": "src/Standings.fs",
  "claim": "the football table's home record is read from the away split and the away record from the home split",
  "find": "{ HomeType = \"homerecord\"; AwayType = \"awayrecord\"; CrossChecked = false }",
  "replace": "{ HomeType = \"awayrecord\"; AwayType = \"homerecord\"; CrossChecked = false }",
  "caughtBy": "College football table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-cbb-home-road-swapped",
  "file": "src/Standings.fs",
  "claim": "the basketball table's home record is read from the road split and the away record from the home split",
  "find": "{ HomeType = \"home\"; AwayType = \"road\"; CrossChecked = true }",
  "replace": "{ HomeType = \"road\"; AwayType = \"home\"; CrossChecked = true }",
  "caughtBy": "College basketball table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-cbb-crosschecks-off",
  "file": "src/Standings.fs",
  "claim": "the basketball table's own losses and per-game averages are checked against the record and points",
  "find": "{ HomeType = \"home\"; AwayType = \"road\"; CrossChecked = true }",
  "replace": "{ HomeType = \"home\"; AwayType = \"road\"; CrossChecked = false }",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-cfb-crosschecks-on",
  "file": "src/Standings.fs",
  "claim": "the football table is not held to basketball's losses and averages stats, which it does not carry",
  "find": "{ HomeType = \"homerecord\"; AwayType = \"awayrecord\"; CrossChecked = false }",
  "replace": "{ HomeType = \"homerecord\"; AwayType = \"awayrecord\"; CrossChecked = true }",
  "caughtBy": "College football table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stat-twice-takes-first",
  "file": "src/Standings.fs",
  "claim": "a stat of one type stated twice is refused, not read as whichever comes first",
  "find": "    | _ -> Error(sprintf \"more than one stat of type \\\"%s\\\"\" ty)",
  "replace": "    | first :: _ -> Ok first",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stat-read-by-name",
  "file": "src/Standings.fs",
  "claim": "a stat is found by ESPN's type, not by its name (which repeats under every split)",
  "find": "match stats |> List.filter (fun s -> s.Type = Some ty) with",
  "replace": "match stats |> List.filter (fun s -> s.Name = ty) with",
  "caughtBy": "College football table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-record-regex-open-end",
  "file": "src/Standings.fs",
  "claim": "a record is exactly two whole numbers joined by a hyphen",
  "find": "@\"^(\\d{1,3})-(\\d{1,3})$\"",
  "replace": "@\"^(\\d{1,3})-(\\d{1,3})\"",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-streak-unchecked",
  "file": "src/Standings.fs",
  "claim": "a streak is W or L and a number",
  "find": "if System.Text.RegularExpressions.Regex.IsMatch(text, @\"^[WL]\\d{1,3}$\") then Ok text",
  "replace": "if true then Ok text",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-wins-vs-record-unchecked",
  "file": "src/Standings.fs",
  "claim": "ESPN's wins stat must agree with the record text",
  "find": "do! agree (sprintf \"stat of type \\\"wins\\\" is %d but the record \\\"%s\\\" has %d\" statWins overall wins) statWins wins",
  "replace": "do! Ok()",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-diff-vs-points-unchecked",
  "file": "src/Standings.fs",
  "claim": "ESPN's point difference must be points for minus points against",
  "find": "do! agree (sprintf \"stat of type \\\"pointdifferential\\\" is %d but points for %d minus points against %d is %d\" diff pf pa (pf - pa)) diff (pf - pa)",
  "replace": "do! Ok()",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-no-games-allowed",
  "file": "src/Standings.fs",
  "claim": "a team that has played no games is refused (it has no per-game rate)",
  "find": "do! (if wins + losses = 0 then Error \"the team has played no games\" else Ok())",
  "replace": "do! Ok()",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-blank-id-allowed",
  "file": "src/Standings.fs",
  "claim": "a team with a blank id is refused (the join is by id)",
  "find": "do! (if id.Trim() = \"\" then Error \"the team id is blank\" else Ok())",
  "replace": "do! Ok()",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-duplicate-ids-allowed",
  "file": "src/Standings.fs",
  "claim": "two teams under one id are refused (a join by id would pick one)",
  "find": "| ids -> Decode.fail (sprintf \"more than one row answers to team id: %s\" (String.concat \", \" ids)))\n\n/// Every team of the college football table (every conference and division together), or the reason there are none.",
  "replace": "| _ -> Decode.succeed rows)\n\n/// Every team of the college football table (every conference and division together), or the reason there are none.",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-empty-table-allowed",
  "file": "src/Standings.fs",
  "claim": "a table with no teams is an error, not an empty answer",
  "find": "        | [] -> Decode.fail \"the table has no entries\"\n        | _ ->\n            match duplicatedBy (fun (r: CollegeRow) -> r.Id) rows with",
  "replace": "        | [] -> Decode.succeed rows\n        | _ ->\n            match duplicatedBy (fun (r: CollegeRow) -> r.Id) rows with",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-third-level-dropped",
  "file": "src/Standings.fs",
  "claim": "a third level of groups is refused, not silently dropped (a short table must not pass as a whole one)",
  "find": "| Some(_ :: _) -> Decode.fail \"a standings group is nested more than two levels deep\"",
  "replace": "| Some(_ :: _) -> Decode.succeed (defaultArg own [])",
  "caughtBy": "College tables: a team ESPN says anything inconsistent",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-conference-reads-top25",
  "file": "src/Standings.fs",
  "claim": "the record against the conference is read from the conference split",
  "find": "let! vsConf = recordText stats \"vsconf\"",
  "replace": "let! vsConf = recordText stats \"vsaprankedteams\"",
  "caughtBy": "College football table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-played-is-wins",
  "file": "src/Standings.fs",
  "claim": "games played are wins plus losses",
  "find": "Played = wins + losses; Overall = overall",
  "replace": "Played = wins; Overall = overall",
  "caughtBy": "College football table, real capture",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-route-cfb-changed",
  "file": "src/College.fs",
  "claim": "the football table is read from the college-football standings route",
  "find": "| \"cfb\" -> \"/espn-standings/football/college-football/standings\"",
  "replace": "| \"cfb\" -> \"/espn-standings/football/nfl/standings\"",
  "caughtBy": "College.tableKeyOf and College.route",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-route-cbb-is-football",
  "file": "src/College.fs",
  "claim": "the basketball table is read from the men's college basketball standings route",
  "find": "| \"cbb\" -> \"/espn-standings/basketball/mens-college-basketball/standings\"",
  "replace": "| \"cbb\" -> \"/espn-standings/football/college-football/standings\"",
  "caughtBy": "College.tableKeyOf and College.route",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-key-cbb-reads-cfb",
  "file": "src/College.fs",
  "claim": "a college basketball game reads the basketball table",
  "find": "| Sport.CBB -> Some \"cbb\"",
  "replace": "| Sport.CBB -> Some \"cfb\"",
  "caughtBy": "College.tableKeyOf and College.route",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-key-nfl-reads-cfb",
  "file": "src/College.fs",
  "claim": "a sport with no college table reads none",
  "find": "    | Sport.CBB -> Some \"cbb\"\n    | _ -> None",
  "replace": "    | Sport.CBB -> Some \"cbb\"\n    | Sport.NFL -> Some \"cfb\"\n    | _ -> None",
  "caughtBy": "College.tableKeyOf and College.route",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-tableof-one-decoder",
  "file": "src/College.fs",
  "claim": "each sport's body is decoded by its own decoder",
  "find": "let decoded = if key = \"cfb\" then cfbFromString text else cbbFromString text",
  "replace": "let decoded = cfbFromString text",
  "caughtBy": "College.tableOf:",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-rowsfor-failed-is-empty",
  "file": "src/College.fs",
  "claim": "a table that failed is a named failure, not an empty table",
  "find": "| Some(Failed why) -> Error(sprintf \"the %s standings (%s)\" (key.ToUpperInvariant()) why)",
  "replace": "| Some(Failed _) -> Ok []",
  "caughtBy": "College.rowsFor:",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-rowsfor-not-read-says-not-asked",
  "file": "src/College.fs",
  "claim": "a table not read yet says so in its own words",
  "find": "| NotRead -> Error(sprintf \"the %s standings (not read yet)\" (key.ToUpperInvariant()))",
  "replace": "| NotRead -> Error(sprintf \"the %s standings (not asked for)\" (key.ToUpperInvariant()))",
  "caughtBy": "College.rowsFor:",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-teamsof-same-id-allowed",
  "file": "src/College.fs",
  "claim": "a slate row naming one team id on both sides is refused",
  "find": "| Some h, Some a when h = a ->",
  "replace": "| Some h, Some a when false ->",
  "caughtBy": "College.teamsOf places",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-teamsof-home-away-swapped",
  "file": "src/College.fs",
  "claim": "the two teams come back home first",
  "find": "| Ok hr, Ok ar -> Ok(hr, ar)",
  "replace": "| Ok hr, Ok ar -> Ok(ar, hr)",
  "caughtBy": "College.teamsOf places",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-teamsof-missing-without-id",
  "file": "src/College.fs",
  "claim": "a team the table does not hold is named with its team id",
  "find": "| [] -> Error(sprintf \"%s (team id %s) is not in the table\" name id)",
  "replace": "| [] -> Error(sprintf \"%s is not in the table\" name)",
  "caughtBy": "College.teamsOf places",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-rank-for-backwards",
  "file": "src/College.fs",
  "claim": "the most points for per game is rank 1",
  "find": "(played |> List.filter (fun r -> forOf r > forOf team) |> List.length)",
  "replace": "(played |> List.filter (fun r -> forOf r < forOf team) |> List.length)",
  "caughtBy": "College.ratesOf: points per game over games played",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-rank-against-backwards",
  "file": "src/College.fs",
  "claim": "the fewest points against per game is rank 1",
  "find": "(played |> List.filter (fun r -> againstOf r < againstOf team) |> List.length)",
  "replace": "(played |> List.filter (fun r -> againstOf r > againstOf team) |> List.length)",
  "caughtBy": "College.ratesOf: points per game over games played",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-rate-over-wins",
  "file": "src/College.fs",
  "claim": "points per game are over games played, not over wins",
  "find": "float points / float r.Played",
  "replace": "float points / float r.Wins",
  "caughtBy": "College.ratesOf: points per game over games played",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-unplayed-counted-in-rank",
  "file": "src/College.fs",
  "claim": "a team with no games is left out of the ranking",
  "find": "let played = rows |> List.filter (fun r -> r.Played > 0)",
  "replace": "let played = rows",
  "caughtBy": "College.ratesOf: teams level on a rate",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ties-rank-apart",
  "file": "src/College.fs",
  "claim": "teams level on a rate share a rank",
  "find": "(played |> List.filter (fun r -> forOf r > forOf team) |> List.length)",
  "replace": "(played |> List.filter (fun r -> forOf r >= forOf team) |> List.length)",
  "caughtBy": "College.ratesOf: teams level on a rate",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-unplayed-team-rated",
  "file": "src/College.fs",
  "claim": "a team with no games has no points per game",
  "find": "    if team.Played = 0 then",
  "replace": "    if false then",
  "caughtBy": "College.ratesOf: teams level on a rate",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-standings-top25-shows-conference",
  "file": "src/Splits.fs",
  "claim": "the versus-the-AP-Top-25 row shows the record against ranked teams",
  "find": "row \"vs AP Top 25\" (fun r -> r.VsTop25)",
  "replace": "row \"vs AP Top 25\" (fun r -> r.VsConf)",
  "caughtBy": "In the standings (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-standings-away-shows-home",
  "file": "src/Splits.fs",
  "claim": "the away row shows the away record",
  "find": "row \"Away\" (fun r -> r.Away)",
  "replace": "row \"Away\" (fun r -> r.Home)",
  "caughtBy": "In the standings (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-standings-source-shortened",
  "file": "src/Splits.fs",
  "claim": "the standings block names ESPN's standings and the season to date as its source",
  "find": "let private collegeSource = \"ESPN standings, season to date\"",
  "replace": "let private collegeSource = \"ESPN\"",
  "caughtBy": "In the standings (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-points-totals-for-both-sports",
  "file": "src/Splits.fs",
  "claim": "only football shows season totals and the difference (basketball's rows are the per-game figures)",
  "find": "if g.Sport = Sport.CFB then",
  "replace": "if true then",
  "caughtBy": "Points per game (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-points-diff-unsigned",
  "file": "src/Splits.fs",
  "claim": "the point difference carries its sign",
  "find": "if r.Team.Diff = 0 then \"0\" else sprintf \"%+d\" r.Team.Diff",
  "replace": "if r.Team.Diff = 0 then \"0\" else sprintf \"%d\" r.Team.Diff",
  "caughtBy": "Points per game (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-points-against-shows-for-rank",
  "file": "src/Splits.fs",
  "claim": "points against per game is ranked by points against",
  "find": "rateCell r.AgainstPerGame r.AgainstRank r.Of) ]\n                let totals =",
  "replace": "rateCell r.AgainstPerGame r.ForRank r.Of) ]\n                let totals =",
  "caughtBy": "Points per game (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-points-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "each rate sits under the team it belongs to",
  "find": "let row label (f: College.Rates -> string) = { Label = label; Home = f hr; Away = f ar }",
  "replace": "let row label (f: College.Rates -> string) = { Label = label; Home = f ar; Away = f hr }",
  "caughtBy": "Points per game (college), real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-standings-cannot-loses-its-lead",
  "file": "src/Splits.fs",
  "claim": "a college standings block that cannot be drawn names the block",
  "find": "| Error why -> Cannot(sprintf \"College standings (%s)\" why)",
  "replace": "| Error why -> Cannot why",
  "caughtBy": "The college blocks that cannot be drawn",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-standings-not-applicable-gone",
  "file": "src/Splits.fs",
  "claim": "a sport with no college table draws no college standings block",
  "find": "let collegeStandingsFor (feed: College.Feed) (g: Game) : Outcome =\n    match College.tableKeyOf g.Sport with\n    | None -> NotApplicable",
  "replace": "let collegeStandingsFor (feed: College.Feed) (g: Game) : Outcome =\n    match College.tableKeyOf g.Sport with\n    | None -> Cannot \"no\"",
  "caughtBy": "The college blocks draw nothing for a sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-absences-collapsed",
  "file": "src/Splits.fs",
  "claim": "a value the vendor did not send is not said to be a team the vendor lacks",
  "find": "| None -> \"not in the vendor's ratings\"\n                | Some x -> f x |> Option.defaultValue \"not sent\"",
  "replace": "| None -> \"not in the vendor's ratings\"\n                | Some x -> f x |> Option.defaultValue \"not in the vendor's ratings\"",
  "caughtBy": "Ratings and poll (college basketball)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-unranked-word",
  "file": "src/Splits.fs",
  "claim": "a side with no poll rank is unranked",
  "find": "| None -> \"unranked\") ]",
  "replace": "| None -> \"-\") ]",
  "caughtBy": "Ratings and poll (college basketball)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-source-not-credit",
  "file": "src/Splits.fs",
  "claim": "the vendor's credit line is the ratings block's source",
  "find": "            Splits(\n                credit,\n                [ row \"Conference\"",
  "replace": "            Splits(\n                \"CollegeBasketballData.com\",\n                [ row \"Conference\"",
  "caughtBy": "Ratings and poll (college basketball)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-rank-unmarked",
  "file": "src/Splits.fs",
  "claim": "a national net rank is printed with its hash",
  "find": "x.NetRank |> Option.map (sprintf \"#%d\")",
  "replace": "x.NetRank |> Option.map (sprintf \"%d\")",
  "caughtBy": "Ratings and poll (college basketball)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-unattached-is-silent",
  "file": "src/Splits.fs",
  "claim": "a board the relay attached no ratings to says so",
  "find": "| None, _ -> Cannot \"College basketball ratings (the relay attached none to this board)\"",
  "replace": "| None, _ -> NotApplicable",
  "caughtBy": "Ratings and poll cannot be drawn",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-ratings-football-not-excluded",
  "file": "src/Splits.fs",
  "claim": "the ratings block is for basketball only",
  "find": "    if g.Sport <> Sport.CBB then\n        NotApplicable",
  "replace": "    if g.Sport = Sport.NFL then\n        NotApplicable",
  "caughtBy": "Ratings and poll cannot be drawn",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-defence-direction",
  "file": "src/Clash.fs",
  "claim": "the best defense is the one that allows the fewest points",
  "find": "direction (fun (t: CollegeTeam) -> t.Attack) (fun (t: CollegeTeam) -> t.Defence) true false",
  "replace": "direction (fun (t: CollegeTeam) -> t.Attack) (fun (t: CollegeTeam) -> t.Defence) true true",
  "caughtBy": "Gate C, college, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-guard-off",
  "file": "src/Clash.fs",
  "claim": "the early-season guard applies to college teams (both at ten games, or an outlier)",
  "find": "(fun (t: CollegeTeam) -> t.Team.Played) teams att def",
  "replace": "(fun (t: CollegeTeam) -> 99) teams att def",
  "caughtBy": "Gate C, college: no top-5 offense",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-attack-is-points-against",
  "file": "src/Clash.fs",
  "claim": "a team's attack is its points for per game",
  "find": "Attack = float r.PointsFor / float r.Played; Defence",
  "replace": "Attack = float r.PointsAgainst / float r.Played; Defence",
  "caughtBy": "Gate C, college, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-defence-is-points-for",
  "file": "src/Clash.fs",
  "claim": "a team's defense is its points against per game",
  "find": "Defence = float r.PointsAgainst / float r.Played }",
  "replace": "Defence = float r.PointsFor / float r.Played }",
  "caughtBy": "Gate C, college, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-home-attack-only",
  "file": "src/Clash.fs",
  "claim": "both directions of the matchup are considered",
  "find": "best (List.choose id [ go home away; go away home ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "replace": "best (List.choose id [ go away home ]) with\n    | Some text -> Clash text\n    | None -> NoClash \"no top-5 offense meets a top-5 or bottom-5 defense in this matchup (ESPN)\"",
  "caughtBy": "Gate C, college, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-text-shows-defence-figure",
  "file": "src/Clash.fs",
  "claim": "the clash text prints the attacker's own points per game",
  "find": "(possessive att.Team.Team) aRank att.Attack",
  "replace": "(possessive att.Team.Team) aRank att.Defence",
  "caughtBy": "Gate C, college, real captures",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-gate-cannot-is-no",
  "file": "src/Clash.fs",
  "claim": "a college gate that cannot be answered is not a no",
  "find": "    | Error why -> Cannot(sprintf \"college points per game (%s)\" why)\n    | Ok(rows, h, a) ->",
  "replace": "    | Error why -> NoClash why\n    | Ok(rows, h, a) ->",
  "caughtBy": "Gate C, college: a gate that cannot be answered",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-scout-college-branch-removed",
  "file": "src/Scout.fs",
  "claim": "Gate C asks the college feed about a college game",
  "find": "        | sport when (College.tableKeyOf sport).IsSome -> Clash.collegeClashFor college game\n",
  "replace": "",
  "caughtBy": "Scout.gateClashFor: a college game",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-scout-gates-drop-college-feed",
  "file": "src/Scout.fs",
  "claim": "the college feed in the Feeds record reaches Gate C",
  "find": "gateClashFor feeds.Clash feeds.NflClash feeds.Soccer feeds.College game",
  "replace": "gateClashFor feeds.Clash feeds.NflClash feeds.Soccer College.NotRead game",
  "caughtBy": "Scout.gatesWith: the college feed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-scout-nofeeds-college-answered",
  "file": "src/Scout.fs",
  "claim": "a caller with no feeds reads no college table",
  "find": "College = College.NotRead; Stakes = Stakes.NotRead }",
  "replace": "College = College.Answered Map.empty; Stakes = Stakes.NotRead }",
  "caughtBy": "Scout.noFeeds reads nothing for the college",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-college-ratings-dropped",
  "file": "src/StatsView.fs",
  "claim": "a college basketball card carries the ratings rows",
  "find": "matchupRows game (fun _ -> true) (Splits.cbbValuesFor m.Cbb game)",
  "replace": "([], [])",
  "caughtBy": "Stats card, college basketball",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-college-standings-dropped",
  "file": "src/StatsView.fs",
  "claim": "a college card carries the standings rows",
  "find": "matchupRows game (fun _ -> true) (Splits.collegeStandingsFor m.College game)",
  "replace": "([], [])",
  "caughtBy": "Stats card, college football",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-college-points-dropped",
  "file": "src/StatsView.fs",
  "claim": "a college card carries the points-per-game rows",
  "find": "matchupRows game (fun _ -> true) (Splits.collegePointsFor m.College game)",
  "replace": "([], [])",
  "caughtBy": "Stats card, college football",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-non-college-gets-a-note",
  "file": "src/StatsView.fs",
  "claim": "a game that is not a college game gets no college row and no note",
  "find": "let collegeMatchup (m: Matchup) (game: Game) : Row list * string list =\n    match College.tableKeyOf game.Sport with\n    | None -> [], []",
  "replace": "let collegeMatchup (m: Matchup) (game: Game) : Row list * string list =\n    match College.tableKeyOf game.Sport with\n    | None -> [], [ \"not a college game\" ]",
  "caughtBy": "Stats card, college: Harvard at Duke",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-report-drops-college-rows",
  "file": "src/StatsView.fs",
  "claim": "a game's report carries the college rows after the others",
  "find": "Rows = report.Rows @ nflRows @ soccerRows @ collegeRows @ nbaRows }",
  "replace": "Rows = report.Rows @ nflRows @ soccerRows @ nbaRows }",
  "caughtBy": "Stats card: a college game's whole report",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-stats-report-drops-college-notes",
  "file": "src/StatsView.fs",
  "claim": "a game's report carries the college notes",
  "find": ", nflNotes @ soccerNotes @ collegeNotes",
  "replace": ", nflNotes @ soccerNotes",
  "caughtBy": "Stats card: a college game's whole report",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-credit-tag-is-data",
  "file": "src/Stats.fs",
  "claim": "a vendor's credit line is tagged with its first word, \"Data\"",
  "find": "    if vendor <> \"\" then\n        vendor",
  "replace": "    if false then\n        vendor",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-credit-tag-keeps-period",
  "file": "src/Stats.fs",
  "claim": "the vendor tag keeps the credit's closing period",
  "find": "source.Substring(credit.Length).TrimEnd('.')",
  "replace": "source.Substring(credit.Length)",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-credit-prefix-off-by-one",
  "file": "src/Stats.fs",
  "claim": "the vendor tag starts one character early, at the space before the vendor",
  "find": "source.Substring(credit.Length).TrimEnd('.')",
  "replace": "source.Substring(credit.Length - 1).TrimEnd('.')",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-college-credit-blank-vendor-is-tag",
  "file": "src/Stats.fs",
  "claim": "a credit that names no vendor is tagged with the empty string",
  "find": "    if vendor <> \"\" then\n        vendor",
  "replace": "    if source.StartsWith credit then\n        vendor",
  "caughtBy": "Stats.sourceTag: the first word of the source",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-college-football-route-dropped",
  "file": "src/EspnSummary.fs",
  "claim": "college football's summary route is gone, so its Dossier asks for nothing",
  "find": "    | Sport.CFB -> Some \"football/college-football\"\n",
  "replace": "",
  "caughtBy": "the sports it is read for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-college-basketball-route-dropped",
  "file": "src/EspnSummary.fs",
  "claim": "men's college basketball's summary route is gone, so its Dossier asks for nothing",
  "find": "    | Sport.CBB -> Some \"basketball/mens-college-basketball\"\n",
  "replace": "",
  "caughtBy": "the sports it is read for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-college-football-league-unhyphenated",
  "file": "src/EspnSummary.fs",
  "claim": "college football's league is spelled without its hyphen (the form the relay refused with a 403 until field-relay-nba a83179e)",
  "find": "Some \"football/college-football\"",
  "replace": "Some \"football/collegefootball\"",
  "caughtBy": "the sports it is read for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-college-basketball-womens",
  "file": "src/EspnSummary.fs",
  "claim": "the college basketball summary is read through the women's league",
  "find": "Some \"basketball/mens-college-basketball\"",
  "replace": "Some \"basketball/womens-college-basketball\"",
  "caughtBy": "the sports it is read for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-college-basketball-under-football",
  "file": "src/EspnSummary.fs",
  "claim": "the college basketball summary is read under the football sport segment",
  "find": "Some \"basketball/mens-college-basketball\"",
  "replace": "Some \"football/mens-college-basketball\"",
  "caughtBy": "the sports it is read for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-vs-away-refused",
  "file": "src/EspnSummary.fs",
  "claim": "a \"vs\" game with the club listed as the away side is refused (the decoder as it was until 2026-12-04: Duke v Harvard lost all ten games to it)",
  "find": "| \"vs\", _ -> Ok NeutralSite",
  "replace": "| \"vs\", _ -> Error(sprintf \"event %s: atVs is \\\"vs\\\" but team %s is the away side\" r.RId teamId)",
  "caughtBy": "for a club ESPN lists as the AWAY side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-vs-away-is-road",
  "file": "src/EspnSummary.fs",
  "claim": "a neutral-site game is read as a road game",
  "find": "| \"vs\", _ -> Ok NeutralSite",
  "replace": "| \"vs\", _ -> Ok OnRoad",
  "caughtBy": "for a club ESPN lists as the AWAY side",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-vs-home-is-neutral",
  "file": "src/EspnSummary.fs",
  "claim": "a \"vs\" game with the club listed home is no longer told apart from a neutral-site one",
  "find": "                | \"vs\", AtHome -> Ok AtHome\n",
  "replace": "",
  "caughtBy": "stays AtHome",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-at-away-is-neutral",
  "file": "src/EspnSummary.fs",
  "claim": "a road game (\"@\" with the club listed away) is read as a neutral-site game",
  "find": "| \"@\", OnRoad -> Ok OnRoad",
  "replace": "| \"@\", OnRoad -> Ok NeutralSite",
  "caughtBy": "stays OnRoad",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-espn-summary-atvs-unknown-word-accepted",
  "file": "src/EspnSummary.fs",
  "claim": "an atVs word that is neither \"vs\" nor \"@\" is accepted",
  "find": "| other, _ -> Error(sprintf \"event %s: atVs is \\\"%s\\\", not \\\"vs\\\" or \\\"@\\\"\" r.RId other)",
  "replace": "| _ -> Ok played",
  "caughtBy": "that is neither",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-neutral-shown-as-road",
  "file": "src/Splits.fs",
  "claim": "a neutral-site game is shown with the road word",
  "find": "(match g.Played with EspnSummary.AtHome | EspnSummary.NeutralSite -> \"vs\" | EspnSummary.OnRoad -> \"@\")",
  "replace": "(match g.Played with EspnSummary.AtHome -> \"vs\" | EspnSummary.NeutralSite | EspnSummary.OnRoad -> \"@\")",
  "caughtBy": "a latest game ESPN writes as",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-placeamong-exact-ignored",
  "file": "src/Tables.fs",
  "claim": "an exact name no longer beats the whole-word rule, so \"Milan\" names both Serie A rows again",
  "find": "    | exact -> exact",
  "replace": "    | _ -> candidates |> List.filter (fun c -> teamMatches slateName (nameOf c))",
  "caughtBy": "Tables.placeAmong: a name equal to a candidate's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-placeamong-exact-is-case-sensitive",
  "file": "src/Tables.fs",
  "claim": "the exact comparison no longer trims and folds case on the candidate side, so a real \"Milan\" row is no longer an exact match for the slate's \"Milan\"",
  "find": "g = (nameOf c).Trim().ToLowerInvariant()",
  "replace": "g = nameOf c",
  "caughtBy": "Tables.placeAmong: a name equal to a candidate's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-placeamong-empty-name-places",
  "file": "src/Tables.fs",
  "claim": "an empty slate name equals an empty table name and places there",
  "find": "g <> \"\" && g = (nameOf c)",
  "replace": "g = (nameOf c)",
  "caughtBy": "Tables.placeAmong: a name equal to a candidate's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-tonight-claims-by-partial-match",
  "file": "src/Tables.fs",
  "claim": "a Tonight pill is claimed by the whole-word rule alone again, so Milan's row takes Inter Milan's game",
  "find": "let names (side: string) = placeAmong id tableTeams side |> List.contains team",
  "replace": "let names (side: string) = teamMatches side team",
  "caughtBy": "Tables, the Serie A tab",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-soccer-pill-sees-only-itself",
  "file": "src/Tables.fs",
  "claim": "a soccer row is given only its own name as the table, so it cannot see that a slate side is another row's exact name",
  "find": "Tonight = tonightGame league games teams r.Team",
  "replace": "Tonight = tonightGame league games [ r.Team ] r.Team",
  "caughtBy": "Tables, the Serie A tab",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-splits-standings-partial-only",
  "file": "src/Splits.fs",
  "claim": "the standings block finds a club by the whole-word rule alone again, so \"Milan\" and \"Inter Milan\" are refused as naming two rows",
  "find": "match Tables.placeAmong (fun (_, r: Tables.Row) -> r.Team) [ for s in sections do for r in s.Rows -> (s, r) ] team with",
  "replace": "match [ for s in sections do for r in s.Rows do if Tables.teamMatches team r.Team then yield (s, r) ] with",
  "caughtBy": "Splits.standingsFor Serie A",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-desk-queryparam-not-decoded",
  "file": "src/Desk.fs",
  "claim": "a query value is returned still percent-encoded, so a game id with a space never matches a card",
  "find": "Some(decodedQueryValue v)",
  "replace": "Some v",
  "caughtBy": "queryParamFrom returns the value decoded",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-desk-queryparam-malformed-dropped",
  "file": "src/Desk.fs",
  "claim": "a malformed percent escape drops the parameter, so a bad date silently shows today",
  "find": "Some(decodedQueryValue v)",
  "replace": "(try Some(decodeUriComponent v) with _ -> None)",
  "caughtBy": "queryParamFrom returns a malformed escape as written",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-desk-queryparam-decoded-twice",
  "file": "src/Desk.fs",
  "claim": "a value is decoded twice, so an escaped percent sign is read as the escape it spells",
  "find": "try decodeUriComponent raw with _ -> raw",
  "replace": "try decodeUriComponent (decodeUriComponent raw) with _ -> raw",
  "caughtBy": "queryParamFrom decodes once",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-missing-cfbd-key-tolerated",
  "file": "src/Cfb.fs",
  "claim": "an attached board whose side has no cfbd key reads as a side the vendor has no team for",
  "find": "        if attached then get.Required.Field \"cfbd\" (Decode.option sideValues)\n        else get.Optional.Field \"cfbd\" sideValues)",
  "replace": "        get.Optional.Field \"cfbd\" sideValues)",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-fractional-rank-truncated",
  "file": "src/Cfb.fs",
  "claim": "a fractional SP+ rank is truncated to a whole one instead of refused",
  "find": "SpRank = get.Required.Field \"spRank\" (Decode.option LiveFeed.wholeScore)",
  "replace": "SpRank = get.Required.Field \"spRank\" (Decode.option (Decode.float |> Decode.map int))",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-empty-credit-accepted",
  "file": "src/Cfb.fs",
  "claim": "an attached block with an empty credit line is accepted",
  "find": "Attached(get.Required.Field \"credit\" words, get.Optional.Field \"at\" Decode.string)",
  "replace": "Attached(get.Required.Field \"credit\" Decode.string, get.Optional.Field \"at\" Decode.string)",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-duplicate-event-kept",
  "file": "src/Cfb.fs",
  "claim": "one event listed twice silently keeps the second",
  "find": "                if List.length (List.distinct ids) <> List.length ids then",
  "replace": "                if false then",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-elo-shown-with-a-decimal",
  "file": "src/Cfb.fs",
  "claim": "an Elo is printed with a decimal instead of as a whole number",
  "find": "let elo (n: float) : string = n.ToString(\"F0\")",
  "replace": "let elo (n: float) : string = n.ToString(\"F1\")",
  "caughtBy": "Ratings (college football): the vendor's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-positive-sign-dropped",
  "file": "src/Cfb.fs",
  "claim": "an SP+ rating or FPI above zero is printed without its plus sign",
  "find": "let signed (n: float) : string = (if n >= 0.0 then \"+\" else \"\") + n.ToString(\"F1\")",
  "replace": "let signed (n: float) : string = n.ToString(\"F1\")",
  "caughtBy": "Ratings (college football): the vendor's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-rows-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "the Dossier's ratings rows put the visitor's number under the home team",
  "find": "let row label (f: Cfb.SideValues option -> string) = { Label = label; Home = f v.Home; Away = f v.Away }",
  "replace": "let row label (f: Cfb.SideValues option -> string) = { Label = label; Home = f v.Away; Away = f v.Home }",
  "caughtBy": "Ratings (college football): the vendor's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-no-team-said-not-sent",
  "file": "src/Splits.fs",
  "claim": "a side the vendor has no team for says \"not sent\" instead of \"not in the vendor's ratings\"",
  "find": "                let vendor (f: Cfb.SideValues -> string option) (s: Cfb.SideValues option) =\n                    match s with\n                    | None -> \"not in the vendor's ratings\"",
  "replace": "                let vendor (f: Cfb.SideValues -> string option) (s: Cfb.SideValues option) =\n                    match s with\n                    | None -> \"not sent\"",
  "caughtBy": "Ratings (college football): the vendor's",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-reason-dropped",
  "file": "src/Splits.fs",
  "claim": "the relay's reason for attaching no ratings is dropped from the note",
  "find": "        | Cfb.NotAttached why -> Cannot(sprintf \"College football ratings (the relay attached none to this board: %s)\" why)",
  "replace": "        | Cfb.NotAttached _ -> Cannot \"College football ratings (the relay attached none to this board)\"",
  "caughtBy": "Ratings (college football) cannot be drawn",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-ratings-on-a-basketball-game",
  "file": "src/Splits.fs",
  "claim": "a basketball game is given football ratings",
  "find": "    if g.Sport <> Sport.CFB then\n        NotApplicable",
  "replace": "    if false then\n        NotApplicable",
  "caughtBy": "Stats card, college football: the four ratings rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-stats-row-omitted",
  "file": "src/StatsView.fs",
  "claim": "the Stats card draws no football ratings rows",
  "find": "              matchupRows game (fun _ -> true) (Splits.cfbValuesFor m.Cfb game)\n",
  "replace": "",
  "caughtBy": "Stats card, college football: the four ratings rows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-load-failure-said-attached-none",
  "file": "src/Splits.fs",
  "claim": "a college football board the page could not read is reported as 'the relay attached none', hiding that the page never read the relay's answer",
  "find": "        | Cfb.NotLoaded why -> Cannot(sprintf \"College football ratings (the board did not load: %s)\" why)\n",
  "replace": "        | Cfb.NotLoaded _ -> Cannot \"College football ratings (the relay attached none to this board)\"\n",
  "caughtBy": "Ratings (college football) cannot be drawn without saying why",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-lines-dropped",
  "file": "src/Tables.fs",
  "claim": "MLS draws no line though its feed states where its zones change",
  "find": "CutlineAfter = Stakes.linesOf zs |> List.map (fun l -> l.Above.Rank)",
  "replace": "CutlineAfter = []",
  "caughtBy": "Tables.build MLS: each conference's dashed lines are after 7",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-zone-line-below-the-change",
  "file": "src/Tables.fs",
  "claim": "an MLS line falls after the first place of the new zone instead of after the last place of the one above",
  "find": "CutlineAfter = Stakes.linesOf zs |> List.map (fun l -> l.Above.Rank)",
  "replace": "CutlineAfter = Stakes.linesOf zs |> List.map (fun l -> l.Below.Rank)",
  "caughtBy": "Tables.build MLS: each conference's dashed lines are after 7",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-conference-by-position",
  "file": "src/Tables.fs",
  "claim": "a conference's notes are taken from the first table the feed lists, not from the table of that conference's name",
  "find": "match zones |> List.tryFind (fun (name, _) -> name = conf) with",
  "replace": "match zones |> List.tryHead with",
  "caughtBy": "each conference's lines come from that conference's own notes",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-club-check-removed",
  "file": "src/Tables.fs",
  "claim": "MLS's lines are drawn from notes that name other clubs than the rows they are drawn under",
  "find": "| Some(_, zs) when (zs |> List.map (fun z -> z.Team)) = (ranked |> List.map (fun r -> r.Team)) ->",
  "replace": "| Some(_, zs) ->",
  "caughtBy": "Tables.ofMls, zone notes that do not name a conference's clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-club-check-counts-only",
  "file": "src/Tables.fs",
  "claim": "MLS's notes are accepted when they have as many clubs as the rows, whichever clubs those are",
  "find": "| Some(_, zs) when (zs |> List.map (fun z -> z.Team)) = (ranked |> List.map (fun r -> r.Team)) ->",
  "replace": "| Some(_, zs) when List.length zs = List.length ranked ->",
  "caughtBy": "Tables.ofMls, zone notes that do not name a conference's clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-bad-conference-dropped",
  "file": "src/Tables.fs",
  "claim": "a conference whose notes do not match its rows is left off the page instead of refused",
  "find": "| Some why -> Error why\n    | None -> Ok(built |> List.choose (function Ok section -> Some section | Error _ -> None))",
  "replace": "| Some _ -> Ok(built |> List.choose (function Ok section -> Some section | Error _ -> None))\n    | None -> Ok(built |> List.choose (function Ok section -> Some section | Error _ -> None))",
  "caughtBy": "Tables.ofMls, zone notes that do not name a conference's clubs",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-tables-mls-zone-notes-unnamed",
  "file": "src/Tables.fs",
  "claim": "an MLS body whose notes cannot be read is refused in the decoder's raw words, not named as the zone notes",
  "find": "| Error why -> Error(sprintf \"zone notes: %s\" why)\n            | Ok zones -> ofMls games zones rows",
  "replace": "| Error why -> Error why\n            | Ok zones -> ofMls games zones rows",
  "caughtBy": "an MLS body whose zone notes cannot be read",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-zone-tables-validation-dropped",
  "file": "src/Standings.fs",
  "claim": "a conference table is accepted whatever its entries (none, a repeated or skipped rank, a repeated club): only its order by rank is kept",
  "find": "Decode.at [ \"standings\"; \"entries\" ] (Decode.list zoneEntryDecoder)\n            |> Decode.andThen zoneTableDecoder\n",
  "replace": "Decode.at [ \"standings\"; \"entries\" ] (Decode.list zoneEntryDecoder)\n            |> Decode.map (List.sortBy (fun r -> r.Rank))\n",
  "caughtBy": "refuses a feed with no table, a table with no entries",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-zone-tables-first-table-only",
  "file": "src/Standings.fs",
  "claim": "only the first table of a feed of several is read, so the second conference has no notes",
  "find": "Decode.field \"children\" (Decode.list table)",
  "replace": "Decode.field \"children\" (Decode.list table |> Decode.map (List.truncate 1))",
  "caughtBy": "reads each table under the name the feed gives it",
  "origin": "field-tonight"
 },
 {
  "id": "uefa-knockout-final-is-priced",
  "file": "src/Forecast.fs",
  "claim": "a final stage is refused: the pre-registered verdict covered two-legged ties and reported the three finals apart",
  "find": "    | KnockoutFinal -> NoForecast KnockoutTie\n    | LeaguePhase | KnockoutLeg ->\n",
  "replace": "    | LeaguePhase | KnockoutLeg | KnockoutFinal ->\n",
  "caughtBy": "UEFA final stage is refused with KnockoutTie",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-knockout-leg-carries-the-league-method",
  "file": "src/Forecast.fs",
  "claim": "a knockout leg's row carries the knockout method statement, so a stored line says which table it was priced from",
  "find": "        let methodText = if stage = KnockoutLeg then UEFA_KNOCKOUT_METHOD else UEFA_METHOD\n",
  "replace": "        let methodText = UEFA_METHOD\n",
  "caughtBy": "UEFA knockout leg row carries the knockout method statement",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-knockout-method-drops-the-ninety-minutes",
  "file": "src/Forecast.fs",
  "claim": "the knockout method statement says the line is 90 minutes of one leg, not who advances",
  "find": "    + \": knockout leg, 90 minutes of this leg only, frozen end-of-league-phase table,",
  "replace": "    + \": knockout leg, frozen end-of-league-phase table,",
  "caughtBy": "UEFA knockout method statement keeps the uefa-table-v1 tag",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-knockout-home-advantage-moved",
  "file": "src/Forecast.fs",
  "claim": "a leg is priced at the pre-registered home edge 1.34, the same constant as the league phase",
  "find": "let private UEFA_HOME_ADVANTAGE = 1.34\n",
  "replace": "let private UEFA_HOME_ADVANTAGE = 1.35\n",
  "caughtBy": "UEFA knockout leg three-way for worked fixtures",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-final-note-is-priced",
  "file": "src/CardForecast.fs",
  "claim": "a card whose note names the final carries no line",
  "find": "                if isUefaLeaguePhaseSport game.Sport && hasFinalNote game then\n",
  "replace": "                if isUefaLeaguePhaseSport game.Sport && hasFinalNote game && false then\n",
  "caughtBy": "UEFA card with a final note is refused as KnockoutTie",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-semi-final-is-a-final",
  "file": "src/CardForecast.fs",
  "claim": "a semi-final is a two-legged round and is priced; only the final is refused by its note",
  "find": "        s.Contains \"final\" && not (s.Contains \"semi\") && not (s.Contains \"quarter\")\n",
  "replace": "        s.Contains \"final\" && not (s.Contains \"quarter\")\n",
  "caughtBy": "a semi-final note is priced",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-quarter-final-is-a-final",
  "file": "src/CardForecast.fs",
  "claim": "a quarter-final is a two-legged round and is priced; only the final is refused by its note",
  "find": "        s.Contains \"final\" && not (s.Contains \"semi\") && not (s.Contains \"quarter\")\n",
  "replace": "        s.Contains \"final\" && not (s.Contains \"semi\")\n",
  "caughtBy": "a quarter-final there is priced",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-leg-priced-past-the-finished-table",
  "file": "src/CardForecast.fs",
  "claim": "a leg is priced from EXACTLY the finished league-phase table: more matches played means the feed moved past it",
  "find": "                let finished (r: TableRow) = r.Played = maxLeagueMatches\n",
  "replace": "                let finished (r: TableRow) = r.Played >= maxLeagueMatches\n",
  "caughtBy": "UEFA card past the finished table",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-mixed-pair-is-priced-as-a-leg",
  "file": "src/CardForecast.fs",
  "claim": "a leg needs BOTH clubs on the finished table; one finished and one short is not the pair the rule priced",
  "find": "                    if finished home && finished away then Some KnockoutLeg\n",
  "replace": "                    if finished home || finished away then Some KnockoutLeg\n",
  "caughtBy": "UEFA pair with one club on the finished count",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-knockout-note-on-a-mid-league-table-is-priced",
  "file": "src/CardForecast.fs",
  "claim": "a knockout note on a table still mid-league-phase is refused, not priced as a league-phase match",
  "find": "                    elif midLeague home && midLeague away && not (hasKnockoutNote game) then Some LeaguePhase\n",
  "replace": "                    elif midLeague home && midLeague away then Some LeaguePhase\n",
  "caughtBy": "UEFA card with a knockout note on a table still mid-league-phase",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-leg-is-staged-as-league-phase",
  "file": "src/CardForecast.fs",
  "claim": "a finished-table pair is staged as a knockout leg, which is what makes its row carry the leg method",
  "find": "                    if finished home && finished away then Some KnockoutLeg\n",
  "replace": "                    if finished home && finished away then Some LeaguePhase\n",
  "caughtBy": "UEFA knockout leg carries the knockout method statement in data-method",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-leg-text-drops-the-ninety-minutes",
  "file": "src/CardForecast.fs",
  "claim": "a leg's card text says the line is 90 minutes of this leg, so three percentages on a tie are not read as who advances",
  "find": "        if m.Method = UEFA_KNOCKOUT_METHOD then \" · 90 min, this leg only\" else \"\"\n",
  "replace": "        \"\"\n",
  "caughtBy": "says it is 90 minutes of this leg",
  "origin": "field-laboratory"
 },
 {
  "id": "uefa-card-league-phase-text-claims-a-leg",
  "file": "src/CardForecast.fs",
  "claim": "a league-phase card does not say it is one leg of a tie",
  "find": "        if m.Method = UEFA_KNOCKOUT_METHOD then \" · 90 min, this leg only\" else \"\"\n",
  "replace": "        \" · 90 min, this leg only\"\n",
  "caughtBy": "UEFA knockout leg (both clubs on the finished count)",
  "origin": "field-laboratory"
 },
 {
  "id": "verify-run-lets-a-throw-escape",
  "file": "src/Verify.fs",
  "claim": "a predicate that raises is a Threw verdict on its row and does not end the suite",
  "find": "    try\n        judge c\n    with ex ->\n        Threw ex.Message\n",
  "replace": "    judge c\n",
  "caughtBy": "a predicate that raises on the input that must hold is THREW",
  "origin": "field-laboratory"
 },
 {
  "id": "verify-a-throw-counts-as-held",
  "file": "src/Verify.fs",
  "claim": "a predicate that raises is a failure, never a pass",
  "find": "        Threw ex.Message\n",
  "replace": "        Held\n",
  "caughtBy": "is THREW, with its message",
  "origin": "field-laboratory"
 },
 {
  "id": "verify-threw-drops-the-exception-message",
  "file": "src/Verify.fs",
  "claim": "a Threw verdict carries the exception's own message",
  "find": "        Threw ex.Message\n",
  "replace": "        Threw \"\"\n",
  "caughtBy": "is THREW, with its message",
  "origin": "field-laboratory"
 },
 {
  "id": "verify-threw-is-labelled-as-a-pass",
  "file": "src/Verify.fs",
  "claim": "a Threw verdict prints its own label, THREW, and never PASS",
  "find": "    | Threw _ -> \"THREW\"\n",
  "replace": "    | Threw _ -> \"PASS\"\n",
  "caughtBy": "THREW has its own label",
  "origin": "field-laboratory"
 },
 {
  "id": "verify-threw-detail-drops-the-message",
  "file": "src/Verify.fs",
  "claim": "the detail line of a Threw verdict names the exception's message",
  "find": "instead of answering: %s\" message\n",
  "replace": "instead of answering: %s\" \"\"\n",
  "caughtBy": "THREW has its own label",
  "origin": "field-laboratory"
 },
 {
  "id": "tonight-cbb-hex-length-loosened",
  "file": "src/Cbb.fs",
  "claim": "a colour of six or more characters is accepted, so an eight-character RGBA string reaches the tint",
  "find": "s.Length = 6 && s |> Seq.forall",
  "replace": "s.Length >= 6 && s |> Seq.forall",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-hex-letters-loosened",
  "file": "src/Cbb.fs",
  "claim": "letters past f count as hex digits, so a word of six letters reaches the tint",
  "find": "(c >= 'a' && c <= 'f')",
  "replace": "(c >= 'a' && c <= 'z')",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-hex-uppercase-dropped",
  "file": "src/Cbb.fs",
  "claim": "an upper-case hex digit is not a hex digit, so a colour written A-F is dropped",
  "find": " || (c >= 'A' && c <= 'F')",
  "replace": "",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-hex-case-kept",
  "file": "src/Cbb.fs",
  "claim": "a colour is kept in the case the vendor wrote it instead of lower-cased",
  "find": "Some (\"#\" + s.ToLowerInvariant())",
  "replace": "Some (\"#\" + s)",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-hex-hash-dropped",
  "file": "src/Cbb.fs",
  "claim": "a colour is returned without its leading #, which is not a CSS colour",
  "find": "Some (\"#\" + s.ToLowerInvariant())",
  "replace": "Some (s.ToLowerInvariant())",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-colours-order-swapped",
  "file": "src/Cbb.fs",
  "claim": "a side offers its alternate colour before its primary, so the pair choice leads with the wrong one",
  "find": "[ s.Color; s.AlternateColor ]",
  "replace": "[ s.AlternateColor; s.Color ]",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-alternate-colour-unread",
  "file": "src/Cbb.fs",
  "claim": "the alternate colour is never read from the board",
  "find": "AlternateColor = hexColor6 (get.Optional.Field \"alternateColor\" Decode.string) })",
  "replace": "AlternateColor = None })",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-colour-reads-the-alternate-key",
  "file": "src/Cbb.fs",
  "claim": "the primary colour is read from the alternateColor key",
  "find": "Color = hexColor6 (get.Optional.Field \"color\" Decode.string)",
  "replace": "Color = hexColor6 (get.Optional.Field \"alternateColor\" Decode.string)",
  "caughtBy": "Cbb.decode reads 6-hex color",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-decode-swaps-home-and-away",
  "file": "src/Cbb.fs",
  "claim": "the home side is read from the away key and the away side from the home key",
  "find": "{ Home = get.Required.Field \"home\" (side attached)\n          Away = get.Required.Field \"away\" (side attached) }",
  "replace": "{ Home = get.Required.Field \"away\" (side attached)\n          Away = get.Required.Field \"home\" (side attached) }",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-attention-cbb-branch-dropped",
  "file": "src/Attention.fs",
  "claim": "college basketball has no close-late window, so it falls to the default of never",
  "find": "            | Sport.CBB ->\n                margin <= 5 && (upper.StartsWith \"H2\" || isOvertimeClock clk)\n",
  "replace": "",
  "caughtBy": "Attention treats a CBB game as close late",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-attention-cbb-margin-widened",
  "file": "src/Attention.fs",
  "claim": "a college basketball game is close late at a margin of eight, football's window",
  "find": "margin <= 5 && (upper.StartsWith \"H2\"",
  "replace": "margin <= 8 && (upper.StartsWith \"H2\"",
  "caughtBy": "Attention treats a CBB game as close late",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-attention-cbb-overtime-dropped",
  "file": "src/Attention.fs",
  "claim": "a college basketball overtime is not late",
  "find": "margin <= 5 && (upper.StartsWith \"H2\" || isOvertimeClock clk)",
  "replace": "margin <= 5 && upper.StartsWith \"H2\"",
  "caughtBy": "Attention treats a CBB game as close late",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-attention-cbb-first-half",
  "file": "src/Attention.fs",
  "claim": "the first half of a college basketball game counts as late",
  "find": "(upper.StartsWith \"H2\" ||",
  "replace": "(upper.StartsWith \"H1\" ||",
  "caughtBy": "Attention treats a CBB game as close late",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-stats-cbb-falls-to-the-default",
  "file": "src/Stats.fs",
  "claim": "college basketball gets the generic Margin of N text instead of the basketball wording",
  "find": "        | Sport.NBA | Sport.WNBA | Sport.CBB ->",
  "replace": "        | Sport.NBA | Sport.WNBA ->",
  "caughtBy": "Stats.comebackTextFor gives college basketball",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-odds-not-a-sequence-wording-restored",
  "file": "src/Scoreboard.fs",
  "claim": "an open/close pair that is not a sequence prints its two timestamps and the words NOT SEQUENCED on the card face again",
  "find": "            sprintf \"%s ML %s%s\"\n                o.Source (priceText g.Sport c) (linesText g.Sport c)\n        | Unmoved c",
  "replace": "            sprintf \"%s ML %s%s \u2014 open/close NOT SEQUENCED (%s vs %s)\"\n                o.Source (priceText g.Sport c) (linesText g.Sport c)\n                (defaultArg o.RawCapturedAt \"?\") (defaultArg c.RawCapturedAt \"?\")\n        | Unmoved c",
  "caughtBy": "Scoreboard.oddsText: an open/close pair that is not a sequence",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-lookup-ignores-aliases",
  "file": "src/TeamColours.fs",
  "claim": "an aliased spelling is looked up as served, so it has no colours",
  "find": "|> List.tryPick (fun (l, spelling, held) -> if l = league && spelling = team then Some held else None)\n    |> Option.defaultValue team",
  "replace": "|> List.tryPick (fun (l, spelling, held) -> if false then Some held else None)\n    |> Option.defaultValue team",
  "caughtBy": "an aliased spelling has exactly the colours of the spelling the table holds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-crosses-leagues",
  "file": "src/TeamColours.fs",
  "claim": "an alias applies in every league, not only the one it was written for",
  "find": "if l = league && spelling = team then Some held else None",
  "replace": "if spelling = team then Some held else None",
  "caughtBy": "an alias does not cross leagues",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-matches-any-case",
  "file": "src/TeamColours.fs",
  "claim": "an alias matches the served spelling without regard to case",
  "find": "if l = league && spelling = team then Some held else None",
  "replace": "if l = league && System.String.Equals(spelling, team, System.StringComparison.OrdinalIgnoreCase) then Some held else None",
  "caughtBy": "an alias is an exact spelling",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-target-misspelt",
  "file": "src/TeamColours.fs",
  "claim": "the EPL alias names a spelling the table does not hold",
  "find": "\"EPL\", \"Man Utd\", \"Man United\"",
  "replace": "\"EPL\", \"Man Utd\", \"Man Unitd\"",
  "caughtBy": "every alias names a club the table holds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-champions-league-dropped",
  "file": "src/TeamColours.fs",
  "claim": "the Champions League alias for Man Utd is not in the table",
  "find": "    \"UEFA Champions League\", \"Man Utd\", \"Man United\"\n",
  "replace": "",
  "caughtBy": "the Champions League's Man Utd is aliased too",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-nhl-accent-dropped",
  "file": "src/TeamColours.fs",
  "claim": "the NHL alias for the accented Montréal Canadiens is not in the table",
  "find": "    \"NHL\", \"Montréal Canadiens\", \"Montreal Canadiens\"\n",
  "replace": "",
  "caughtBy": "the NHL's accented Montréal Canadiens",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-brand-ignores-aliases",
  "file": "src/TeamColours.fs",
  "claim": "the brand colour of an aliased spelling is looked up as served",
  "find": "    let team = heldAs league team\n    entries\n    |> List.tryPick (fun (l, n, hex, _) -> if l = registry && n = team then Some hex else None)",
  "replace": "    entries\n    |> List.tryPick (fun (l, n, hex, _) -> if l = registry && n = team then Some hex else None)",
  "caughtBy": "the brand colour follows the alias too",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-alias-colours-ignore-aliases",
  "file": "src/TeamColours.fs",
  "claim": "the colour list of an aliased spelling is looked up as served",
  "find": "    let team = heldAs league team\n    entries\n    |> List.tryPick (fun (l, n, hex, alt) ->",
  "replace": "    entries\n    |> List.tryPick (fun (l, n, hex, alt) ->",
  "caughtBy": "an aliased spelling has exactly the colours of the spelling the table holds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-fa-cup-not-keyed",
  "file": "src/TeamColours.fs",
  "claim": "the FA Cup is read by spelling like every other league, so a card there has no id-keyed colours",
  "find": "let private keyedById : string list = [ \"FA Cup\" ]",
  "replace": "let private keyedById : string list = [ ]",
  "caughtBy": "in the FA Cup, an id the table holds reads that club's colours (307 is Plymouth Argyle)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-fa-cup-name-fallback",
  "file": "src/TeamColours.fs",
  "claim": "a side with no recognised id falls back to a search of the EFL and EPL tables by name (the refuted design: two clubs are spelled Plymouth)",
  "find": "        | None -> []\n    else tryColours league team",
  "replace": "        | None ->\n            [ \"EFL Championship\"; \"EFL League One\"; \"EFL League Two\"; \"EPL\" ]\n            |> List.tryPick (fun l -> match tryColours l team with [] -> None | c -> Some c)\n            |> Option.defaultValue []\n    else tryColours league team",
  "caughtBy": "in the FA Cup, a side with no id has no colours, even when its name is one the table holds",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-contest-swaps-ids",
  "file": "src/Desk.fs",
  "claim": "each side's colours are read with the OTHER side's id",
  "find": "Some(TeamColours.cardColours league first firstId, TeamColours.cardColours league second secondId)",
  "replace": "Some(TeamColours.cardColours league first secondId, TeamColours.cardColours league second firstId)",
  "caughtBy": "an FA Cup card pairs each side's id with its own name: the home side is named first and takes the first colours",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-contest-ignores-sport-order",
  "file": "src/Desk.fs",
  "claim": "an away-at-home sport lists the home side first, so its colours go to the wrong names",
  "find": "    match presentByMatchup sport (home, homeId) (away, awayId) with\n    | Contest((first, firstId), (second, secondId))",
  "replace": "    match presentByMatchup (match sport with Sport.NBA -> Sport.FACup | s -> s) (home, homeId) (away, awayId) with\n    | Contest((first, firstId), (second, secondId))",
  "caughtBy": "an away-at-home sport lists the away side first, and its colours go with it",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-contest-event-has-sides",
  "file": "src/Desk.fs",
  "claim": "an event (golf) is given two empty colour lists as if it had two sides",
  "find": "    | Event _ -> None\n\nlet matchupText",
  "replace": "    | Event _ -> Some([], [])\n\nlet matchupText",
  "caughtBy": "an event has no two sides to colour",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-other-leagues-keyed",
  "file": "src/TeamColours.fs",
  "claim": "the EPL is read by id as well, so a spelling the table holds loses its colours when the row's id is not in the table",
  "find": "let private keyedById : string list = [ \"FA Cup\" ]",
  "replace": "let private keyedById : string list = [ \"FA Cup\"; \"EPL\" ]",
  "caughtBy": "every other league reads by name and ignores the id",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-table-wrong-club",
  "file": "src/TeamIds.fs",
  "claim": "id 307 names Barnet instead of Plymouth Argyle",
  "find": "\"307\", \"EFL League One\", \"Plymouth\"",
  "replace": "\"307\", \"EFL League Two\", \"Barnet\"",
  "caughtBy": "in the FA Cup, an id the table holds reads that club's colours (307 is Plymouth Argyle)",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-table-duplicate-id",
  "file": "src/TeamIds.fs",
  "claim": "Barnet's row carries Plymouth Argyle's id, so an id is held twice",
  "find": "\"280\", \"EFL League Two\", \"Barnet\"",
  "replace": "\"307\", \"EFL League Two\", \"Barnet\"",
  "caughtBy": "every id in the snapshot is held once, and its club has colours in the table",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-decode-swaps-ids",
  "file": "src/Desk.fs",
  "claim": "the decoder reads the home side's id from `away_team_id`",
  "find": "HomeTeamId = get.Optional.Field \"home_team_id\" Decode.string",
  "replace": "HomeTeamId = get.Optional.Field \"away_team_id\" Decode.string",
  "caughtBy": "a decoded row's `home_team_id` goes with `home` and `away_team_id` with `away`",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-game-colours-swaps-ids",
  "file": "src/Desk.fs",
  "claim": "a card's colours are read with the sides' ids crossed",
  "find": "(game.Home, game.HomeTeamId) (game.Away, game.AwayTeamId)",
  "replace": "(game.Home, game.AwayTeamId) (game.Away, game.HomeTeamId)",
  "caughtBy": "a decoded row's `home_team_id` goes with `home` and `away_team_id` with `away`",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-id-game-colours-drops-ids",
  "file": "src/Desk.fs",
  "claim": "a card's colours are read with no ids at all",
  "find": "(game.Home, game.HomeTeamId) (game.Away, game.AwayTeamId)",
  "replace": "(game.Home, None) (game.Away, None)",
  "caughtBy": "a decoded row's `home_team_id` goes with `home` and `away_team_id` with `away`",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-null-leaf-refused",
  "file": "src/VendorTree.fs",
  "claim": "a null the vendor sent is a leaf (not sent), not a refusal of the whole row",
  "find": "              Decode.nil (Value NotSent)\n",
  "replace": "",
  "caughtBy": "VendorTree.decode walks a vendor row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-boolean-refused",
  "file": "src/VendorTree.fs",
  "claim": "a boolean the relay forwards is a leaf, not a refusal of the whole row",
  "find": "              Decode.bool |> Decode.map (Flag >> Value)\n",
  "replace": "",
  "caughtBy": "VendorTree.decode walks a vendor row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-path-loses-parents",
  "file": "src/VendorTree.fs",
  "claim": "a leaf's path keeps every object above it",
  "find": "flatten (prefix @ [ key ]) inner",
  "replace": "flatten [ key ] inner",
  "caughtBy": "VendorTree.decode walks a vendor row",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-number-four-decimals",
  "file": "src/VendorTree.fs",
  "claim": "a vendor number is printed with at most three decimals",
  "find": "n.ToString(\"F3\")",
  "replace": "n.ToString(\"F4\")",
  "caughtBy": "VendorTree.number prints",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-number-negative-zero",
  "file": "src/VendorTree.fs",
  "claim": "a number that rounds to zero is printed 0, never -0",
  "find": "if trimmed = \"-0\" then \"0\" else trimmed",
  "replace": "trimmed",
  "caughtBy": "VendorTree.number prints",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-number-keeps-zeros",
  "file": "src/VendorTree.fs",
  "claim": "trailing zeros of a printed number are dropped",
  "find": "fixedThree.TrimEnd('0').TrimEnd('.')",
  "replace": "fixedThree",
  "caughtBy": "VendorTree.number prints",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-words-not-split",
  "file": "src/VendorTree.fs",
  "claim": "a camelCase key is read as separate words",
  "find": "if i > 0 && System.Char.IsUpper c && not (System.Char.IsUpper key.[i - 1])",
  "replace": "if false && System.Char.IsUpper c && not (System.Char.IsUpper key.[i - 1])",
  "caughtBy": "VendorTree.number prints",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-vendor-tree-null-printed-blank",
  "file": "src/VendorTree.fs",
  "claim": "the vendor's null is printed as not sent, never blank",
  "find": "    | NotSent -> \"not sent\"",
  "replace": "    | NotSent -> \"\"",
  "caughtBy": "Splits.cfbRatingsFor",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-adjusted-key-optional",
  "file": "src/Cbb.fs",
  "claim": "a cbbd object with no adjusted key is refused, not read as no row",
  "find": "Adjusted = get.Required.Field \"adjusted\" (Decode.option VendorTree.decode) })",
  "replace": "Adjusted = (get.Optional.Field \"adjusted\" (Decode.option VendorTree.decode) |> Option.flatten) })",
  "caughtBy": "Cbb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cbb-adjusted-row-dropped",
  "file": "src/Cbb.fs",
  "claim": "the vendor's adjusted row is kept on the side, not discarded",
  "find": "Adjusted = get.Required.Field \"adjusted\" (Decode.option VendorTree.decode) })",
  "replace": "Adjusted = None })",
  "caughtBy": "Cbb.decode reads an attached board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-ratings-key-optional",
  "file": "src/Cfb.fs",
  "claim": "a cfbd object with no ratings key is refused, not read as six empty files",
  "find": "Ratings = get.Required.Field \"ratings\" ratings })",
  "replace": "Ratings = (get.Optional.Field \"ratings\" ratings |> Option.defaultValue { Elo = None; Srs = None; Sp = None; Fpi = None; Core = None; Wepa = None }) })",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-wepa-file-key-optional",
  "file": "src/Cfb.fs",
  "claim": "a ratings object missing the wepa file is refused",
  "find": "Wepa = get.Required.Field \"wepa\" (Decode.option VendorTree.decode) })",
  "replace": "Wepa = get.Optional.Field \"wepa\" VendorTree.decode })",
  "caughtBy": "Cfb.decode refuses",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-wepa-read-from-sp",
  "file": "src/Cfb.fs",
  "claim": "the wepa file is read from its own key",
  "find": "Wepa = get.Required.Field \"wepa\" (Decode.option VendorTree.decode) })",
  "replace": "Wepa = get.Required.Field \"sp\" (Decode.option VendorTree.decode) })",
  "caughtBy": "Cfb.decode reads an attached board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-cfb-conference-dropped",
  "file": "src/Cfb.fs",
  "claim": "the team table's conference is kept on the side",
  "find": "Conference = get.Required.Field \"conference\" (Decode.option words)",
  "replace": "Conference = None",
  "caughtBy": "Cfb.decode reads an attached board",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-away-only-paths-dropped",
  "file": "src/Splits.fs",
  "claim": "a path only the visitor's row has still gets a row",
  "find": "let paths = pathsOf home @ (pathsOf away |> List.filter (fun p -> not (List.contains p (pathsOf home)))) |> List.distinct",
  "replace": "let paths = pathsOf home |> List.distinct",
  "caughtBy": "Splits.ratingFile groups",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-label-is-the-path",
  "file": "src/Splits.fs",
  "claim": "a row is labelled by its key read as words",
  "find": "Label = VendorTree.words (List.last path)",
  "replace": "Label = VendorTree.pathText path",
  "caughtBy": "Splits.cbbRatingsFor shows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-home-away-swapped",
  "file": "src/Splits.fs",
  "claim": "each side's value sits in its own column",
  "find": "          Home = cell home homeAbsent path\n          Away = cell away awayAbsent path }",
  "replace": "          Home = cell away awayAbsent path\n          Away = cell home homeAbsent path }",
  "caughtBy": "Splits.cbbRatingsFor shows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-missing-path-blank",
  "file": "src/Splits.fs",
  "claim": "a path one side lacks says so",
  "find": " | None -> \"not in this row\"",
  "replace": " | None -> \"\"",
  "caughtBy": "Splits.ratingFile groups",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-cbb-absences-merged",
  "file": "src/Splits.fs",
  "claim": "no row in a file and no vendor team are said differently",
  "find": "let absent (s: Cbb.Side) = if Option.isNone s.Values then \"not in the vendor's ratings\" else \"no row in this file\"",
  "replace": "let absent (s: Cbb.Side) = \"not in the vendor's ratings\"",
  "caughtBy": "Splits.cbbRatingsFor reads a side whose",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-cfb-srs-reads-sp",
  "file": "src/Splits.fs",
  "claim": "the SRS file shows the SRS row",
  "find": "file \"srs\" \"SRS\" (fun r -> r.Srs)",
  "replace": "file \"srs\" \"SRS\" (fun r -> r.Sp)",
  "caughtBy": "Splits.cfbRatingsFor shows every leaf",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-cfb-shown-with-no-team",
  "file": "src/Splits.fs",
  "claim": "a game whose two sides the vendor has no team for gets no all-fields block",
  "find": "        | Cfb.Attached(credit, _), Some v when Option.isSome v.Home || Option.isSome v.Away ->",
  "replace": "        | Cfb.Attached(credit, _), Some v ->",
  "caughtBy": "Splits.cfbRatingsFor says nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-cbb-shown-with-no-team",
  "file": "src/Splits.fs",
  "claim": "a basketball game whose two sides the vendor has no team for gets no all-fields block",
  "find": "            if Option.isNone v.Home.Values && Option.isNone v.Away.Values then\n                NoRatings\n            else\n",
  "replace": "            if false then\n                NoRatings\n            else\n",
  "caughtBy": "Splits.cbbRatingsFor says nothing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-ratings-sections-not-grouped",
  "file": "src/Splits.fs",
  "claim": "a file groups its rows by the object they sit in",
  "find": "    let parents = paths |> List.map (fun p -> List.take (List.length p - 1) p) |> List.distinct",
  "replace": "    let parents = [ [] ]",
  "caughtBy": "Splits.ratingFile groups",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-filter-removed",
  "file": "src/EflListings.fs",
  "claim": "a Roku or Pluto highlight show with both teams is not a match airing",
  "find": "                  if isMatchSlot e.Minutes then\n                      match listing e.Fx e.Day GOLAZO e.Competition with Some l -> yield l | None -> () ]",
  "replace": "                  match listing e.Fx e.Day GOLAZO e.Competition with Some l -> yield l | None -> () ]",
  "caughtBy": "appear in the 2026-12-13 02:09Z capture only as highlight shows",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-bound-exclusive",
  "file": "src/EflListings.fs",
  "claim": "a slot of exactly the minimum length is a match airing",
  "find": "    | Some m -> m >= MIN_MATCH_MINUTES",
  "replace": "    | Some m -> m > MIN_MATCH_MINUTES",
  "caughtBy": "a slot of 90 minutes is a match airing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-bound-low",
  "file": "src/EflListings.fs",
  "claim": "the bound sits above the longest highlight show and below the shortest match",
  "find": "let MIN_MATCH_MINUTES = 90.0",
  "replace": "let MIN_MATCH_MINUTES = 61.0",
  "caughtBy": "a slot of 90 minutes is a match airing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-bound-high",
  "file": "src/EflListings.fs",
  "claim": "the bound sits below the shortest match slot",
  "find": "let MIN_MATCH_MINUTES = 90.0",
  "replace": "let MIN_MATCH_MINUTES = 121.0",
  "caughtBy": "a 120-minute match is a listing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-no-stop-is-a-match",
  "file": "src/EflListings.fs",
  "claim": "a row whose slot length cannot be read is not a match airing",
  "find": "    | None -> false\n\ntype private Prog",
  "replace": "    | None -> true\n\ntype private Prog",
  "caughtBy": "a row with no readable stop is not a listing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-slot-reversed",
  "file": "src/EflListings.fs",
  "claim": "the slot is stop minus start",
  "find": "Some (b - a).TotalMinutes",
  "replace": "Some (a - b).TotalMinutes",
  "caughtBy": "a 120-minute match is a listing",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-highlight-census-count-zero",
  "file": "src/EflListings.fs",
  "claim": "the census counts the rows the decoder leaves out",
  "find": "teamed |> List.filter (fun e -> not (isMatchSlot e.Minutes)) |> List.length)",
  "replace": "0)",
  "caughtBy": "the census counts what the decoder leaves out",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-c-palace-removed",
  "file": "src/EflListings.fs",
  "claim": "the relay spelling \"C Palace\" is the club Roku calls Crystal Palace",
  "find": "          \"C Palace\", \"Crystal Palace\"\n",
  "replace": "",
  "caughtBy": "are one club: the EFL Cup quarterfinal C Palace v Sunderland",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-alias-c-palace-misspelt",
  "file": "src/EflListings.fs",
  "claim": "the alias target is the club exactly as the listings spell it",
  "find": "          \"C Palace\", \"Crystal Palace\"\n",
  "replace": "          \"C Palace\", \"Crystal Palac\"\n",
  "caughtBy": "are one club: the EFL Cup quarterfinal C Palace v Sunderland",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-repeat-airing-is-a-date-clash",
  "file": "src/EflCensus.fs",
  "claim": "a played game on an earlier day is a repeat airing, not a date that disagrees",
  "find": "                | first :: _ -> RepeatAiring first",
  "replace": "                | first :: _ -> DayOutside [ first ]",
  "caughtBy": "on an earlier day is a RepeatAiring",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-repeat-airing-direction",
  "file": "src/EflCensus.fs",
  "claim": "a repeat airs after the game was played, never before",
  "find": "|> List.filter (fun d -> d < listed)",
  "replace": "|> List.filter (fun d -> d > listed)",
  "caughtBy": "on an earlier day is a RepeatAiring",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-repeat-airing-unplayed",
  "file": "src/EflCensus.fs",
  "claim": "only a game with a final score can be repeated",
  "find": "samePair |> List.filter (fun g -> g.HomeScore.IsSome && g.AwayScore.IsSome)",
  "replace": "samePair |> List.filter (fun g -> true)",
  "caughtBy": "with no score it is a date that disagrees",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-other-competition-dropped",
  "file": "src/EflCensus.fs",
  "claim": "a listing the guide gives another competition is labelled by it",
  "find": "          | Some c when not (List.contains c EflListings.EFL_COMPETITIONS) -> OtherCompetition c",
  "replace": "          | Some c when false -> OtherCompetition c",
  "caughtBy": "is OtherCompetition, naming it",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-competition-carabao-dropped",
  "file": "src/EflListings.fs",
  "claim": "the EFL Cup is an EFL competition as Roku spells it",
  "find": "[ \"Sky Bet Championship\"; \"Carabao Cup\"; \"EFL Cup\" ]",
  "replace": "[ \"Sky Bet Championship\"; \"EFL Cup\" ]",
  "caughtBy": "is not another competition: the same listing is judged as before",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-repeat-airing-needs-action",
  "file": "src/EflCensus.fs",
  "claim": "a repeat airing and another competition are not for action",
  "find": "    | DayOutside _ | Swapped | OneNameUnknown _ -> true\n    | Joined _ | OtherSport _ | NoSlateForDay | BothKnownNotPaired | NeitherKnown | RepeatAiring _ | OtherCompetition _ -> false",
  "replace": "    | DayOutside _ | Swapped | OneNameUnknown _ | RepeatAiring _ -> true\n    | Joined _ | OtherSport _ | NoSlateForDay | BothKnownNotPaired | NeitherKnown | OtherCompetition _ -> false",
  "caughtBy": "RepeatAiring and OtherCompetition are not for action",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-census-tally-omits-new-verdicts",
  "file": "src/EflCensus.fs",
  "claim": "the tally names every verdict for every outlet, zeros included",
  "find": "; \"neither-known\"; \"repeat-airing\"; \"other-competition\" ]",
  "replace": "; \"neither-known\" ]",
  "caughtBy": "the tally names the two new verdicts",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-efl-listing-competition-not-read",
  "file": "src/EflListings.fs",
  "claim": "the decoder carries the competition the guide names",
  "find": "          Competition = optString get \"competition\" })))",
  "replace": "          Competition = None })))",
  "caughtBy": "the decoder carries the competition a Roku or Pluto row names",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-excluded-games-still-candidates",
  "file": "src/Scout.fs",
  "claim": "a game a higher tier took is not a candidate for Scout's Pick",
  "find": "    let games = games |> List.filter (fun g -> not (Set.contains g.Id excluded))\n",
  "replace": "",
  "caughtBy": "Scout's Pick leaves out a game a higher tier has taken",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-exclusion-inverted",
  "file": "src/Scout.fs",
  "claim": "only the excluded games are candidates when the exclusion is inverted",
  "find": "fun g -> not (Set.contains g.Id excluded))",
  "replace": "fun g -> Set.contains g.Id excluded)",
  "caughtBy": "Scout's Pick leaves out a game a higher tier has taken",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-scout-at-with-excludes-something",
  "file": "src/Scout.fs",
  "claim": "chooseScoutAtWith is the choice with nothing excluded",
  "find": "    chooseScoutExcludingAtWith Set.empty feeds now games seriesEntries",
  "replace": "    chooseScoutExcludingAtWith (Set.ofList [ \"s1\" ]) feeds now games seriesEntries",
  "caughtBy": "chooseScoutAtWith keeps its meaning",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-deepcuts-ignores-exclusion",
  "file": "src/DeepCuts.fs",
  "claim": "Deep Cuts leaves out the games higher tiers took",
  "find": "Scout.chooseScoutExcludingAtWith excluded feeds now gs seriesEntries",
  "replace": "Scout.chooseScoutExcludingAtWith Set.empty feeds now gs seriesEntries",
  "caughtBy": "Deep Cuts: a game stays placed in its window",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-deepcuts-exclusion-unplaces-game",
  "file": "src/DeepCuts.fs",
  "claim": "an excluded game keeps its window: every game is in one window or named not placed",
  "find": "        games\n        |> List.map (fun g -> g, placeable g)",
  "replace": "        games\n        |> List.filter (fun g -> not (Set.contains g.Id excluded))\n        |> List.map (fun g -> g, placeable g)",
  "caughtBy": "Deep Cuts: a game stays placed in its window",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-keeps-the-result",
  "file": "src/PicksReconstruct.fs",
  "claim": "a finished game is put back as it stood before it began",
  "find": "    { g with HomeScore = None; AwayScore = None; FinalizedAt = None; Overtime = RegulationOnly; ClosingOdds = NotPresent }",
  "replace": "    g",
  "caughtBy": "preSlate puts a finished game back",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-keeps-finalised",
  "file": "src/PicksReconstruct.fs",
  "claim": "the finalised stamp is cleared with the score",
  "find": "HomeScore = None; AwayScore = None; FinalizedAt = None;",
  "replace": "HomeScore = None; AwayScore = None;",
  "caughtBy": "preSlate puts a finished game back",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-keeps-closing-line",
  "file": "src/PicksReconstruct.fs",
  "claim": "the closing line (written at kickoff) is not part of a pre-slate pick",
  "find": "Overtime = RegulationOnly; ClosingOdds = NotPresent }",
  "replace": "Overtime = RegulationOnly }",
  "caughtBy": "preSlate puts a finished game back",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-field-not-excluded",
  "file": "src/PicksReconstruct.fs",
  "claim": "Field's Pick is excluded from Scout's Pick",
  "find": "    let fieldExcluded = fieldId |> Option.toList |> Set.ofList",
  "replace": "    let fieldExcluded = Set.empty",
  "caughtBy": "a day that is over is reconstructed as its pre-slate picks",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-scout-not-excluded-from-deep",
  "file": "src/PicksReconstruct.fs",
  "claim": "Scout's Pick is excluded from Deep Cuts",
  "find": "Set.union fieldExcluded (chosenId scout |> Option.toList |> Set.ofList)",
  "replace": "fieldExcluded",
  "caughtBy": "a day that is over is reconstructed as its pre-slate picks",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-not-marked-reconstructed",
  "file": "src/PicksReconstruct.fs",
  "claim": "the record says it is reconstructed",
  "find": "\"reconstructed\", Encode.bool true",
  "replace": "\"reconstructed\", Encode.bool false",
  "caughtBy": "the record says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-feeds-unnamed",
  "file": "src/PicksReconstruct.fs",
  "claim": "the record names the feeds a past date cannot give",
  "find": "[ \"milestones (Gate B)\"; \"clash (Gate C)\"; \"table stakes (Gate F)\" ]",
  "replace": "[ \"milestones (Gate B)\"; \"clash (Gate C)\" ]",
  "caughtBy": "the record says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-reconstruct-duplicates-miscounted",
  "file": "src/PicksReconstruct.fs",
  "claim": "a game named once is not a duplicate",
  "find": "List.filter (fun (_, n) -> n > 1) |> List.map fst",
  "replace": "List.filter (fun (_, n) -> n > 0) |> List.map fst",
  "caughtBy": "duplicates names a game ids more than once",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picktier-field-loses-to-scout",
  "file": "src/PickTier.fs",
  "claim": "a game named by two tiers has the higher one",
  "find": "    match fieldId with\n    | Some id -> Map.add id FieldPick m\n    | None -> m",
  "replace": "    m",
  "caughtBy": "a game named by two tiers has the HIGHER one",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picktier-scout-loses-to-deep",
  "file": "src/PickTier.fs",
  "claim": "a game that is Scout's Pick and a Deep Cut is Scout's Pick",
  "find": "    let m = match scoutId with Some id -> Map.add id ScoutPick m | None -> m\n",
  "replace": "    let m = m\n",
  "caughtBy": "the same game as Scout's Pick and a Deep Cut is Scout's Pick",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picktier-deep-without-window",
  "file": "src/PickTier.fs",
  "claim": "a Deep Cut chip names its window",
  "find": "    | DeepCut w -> \"Deep Cut · \" + w",
  "replace": "    | DeepCut _ -> \"Deep Cut\"",
  "caughtBy": "the chip words",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picktier-window-label-lost",
  "file": "src/PickTier.fs",
  "claim": "a window id is read as the label the page prints",
  "find": "|> Option.map (fun w -> w.Label) |> Option.defaultValue windowId",
  "replace": "|> Option.map (fun w -> w.Id) |> Option.defaultValue windowId",
  "caughtBy": "a window id is read as the label the page prints",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-recorded-reads-last-record",
  "file": "src/PicksArchive.fs",
  "claim": "the pre-slate record is the first one of a recorded day, which a later run never replaces",
  "find": "Decode.index 0 record",
  "replace": "Decode.index 1 record",
  "caughtBy": "a recorded day's file with two records is read as its FIRST",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-reconstructed-reads-recorded-kind",
  "file": "src/PicksArchive.fs",
  "claim": "a reconstruction is labelled as one",
  "find": "{ Kind = Reconstructed",
  "replace": "{ Kind = Recorded",
  "caughtBy": "REAL (the reconstructed day 2026-12-12): Kind Reconstructed",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-empty-window-dropped-wrongly",
  "file": "src/PicksArchive.fs",
  "claim": "a window that chose nothing has no tier",
  "find": "match id with Some g -> yield PickTier.windowLabel w, g | None -> ()",
  "replace": "match id with Some g -> yield PickTier.windowLabel w, g | None -> yield PickTier.windowLabel w, \"\"",
  "caughtBy": "a saved day's tiers name every game once",
  "origin": "field-tonight"
 },
 {
  "id": "brief-age-no-slack",
  "file": "src/BriefAge.fs",
  "claim": "the label waits for the next tick's write to land: a brief is not called late the moment the next mark passes",
  "find": "let private slackMs = 4.0 * 60.0 * 1000.0",
  "replace": "let private slackMs = 0.0 * 60.0 * 1000.0",
  "caughtBy": "a live brief is labelled once now is later than the next tick plus its slack",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-no-next-tick",
  "file": "src/BriefAge.fs",
  "claim": "the label opens a whole tick after the mark that opens the write, not at the mark itself",
  "find": "DateTimeOffset.FromUnixTimeMilliseconds(int64 (tickOpen + tickMs + slackMs))",
  "replace": "DateTimeOffset.FromUnixTimeMilliseconds(int64 (tickOpen + slackMs))",
  "caughtBy": "a live brief is labelled once now is later than the next tick plus its slack",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-from-write-time",
  "file": "src/BriefAge.fs",
  "claim": "the window opens from the tick mark, not from the write time (an age rule is a different rule)",
  "find": "DateTimeOffset.FromUnixTimeMilliseconds(int64 (tickOpen + tickMs + slackMs))",
  "replace": "DateTimeOffset.FromUnixTimeMilliseconds(int64 (ms + tickMs + slackMs))",
  "caughtBy": "a write 3 minutes 59 seconds after a tick mark shares that mark's window",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-inclusive-threshold",
  "file": "src/BriefAge.fs",
  "claim": "the label needs now strictly later than the threshold",
  "find": "        | Some written when now > labelFrom written ->",
  "replace": "        | Some written when now >= labelFrom written ->",
  "caughtBy": "at the threshold itself the brief is not yet late",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-labels-every-type",
  "file": "src/BriefAge.fs",
  "claim": "only a game_live brief is ever labelled",
  "find": "    | Some \"game_live\", Some stamp ->",
  "replace": "    | _, Some stamp ->",
  "caughtBy": "only a game_live brief is ever labelled",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-label-in-utc",
  "file": "src/BriefAge.fs",
  "claim": "the label reads in FIELD's zone, America/New_York, with EST and EDT from the platform's rules",
  "find": "const p = new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York',\n    hour: 'numeric'",
  "replace": "const p = new Intl.DateTimeFormat('en-US', { timeZone: 'UTC',\n    hour: 'numeric'",
  "caughtBy": "the label reads in ET: winter is UTC-5",
  "origin": "field-laboratory"
 },
 {
  "id": "brief-age-impossible-date-accepted",
  "file": "src/BriefAge.fs",
  "claim": "an impossible date is no time at all",
  "find": "d > DateTime.DaysInMonth(y, mo) then",
  "replace": "d > 31 then",
  "caughtBy": "an impossible date is no time at all",
  "origin": "field-laboratory"
 },
 {
  "id": "tonight-picks-census-streams-counted-blank",
  "file": "src/PicksCensus.fs",
  "claim": "a blank streams string is not a broadcast",
  "find": "Some s when s.Trim() <> \"\" -> true",
  "replace": "Some s -> true",
  "caughtBy": "the census counts only the games that HAVE streams",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-census-streams-all-games",
  "file": "src/PicksCensus.fs",
  "claim": "withStreams counts only the games that have streams",
  "find": "(countBy sportKey (slate |> List.filter hasStreams))",
  "replace": "(countBy sportKey slate)",
  "caughtBy": "the census counts only the games that HAVE streams",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-census-held-called-qualifying",
  "file": "src/PicksCensus.fs",
  "claim": "a game whose broadcast cannot be told is held, not qualifying",
  "find": "| Scout.BroadcastUnknown _ -> \"held\"",
  "replace": "| Scout.BroadcastUnknown _ -> \"qualifying\"",
  "caughtBy": "the census puts a game with no readable broadcast under held",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-census-sport-count-dropped",
  "file": "src/PicksCensus.fs",
  "claim": "games are counted per sport",
  "find": "\"games\", counts (countBy sportKey slate)",
  "replace": "\"games\", counts (countBy sportKey (slate |> List.truncate 1))",
  "caughtBy": "the census counts the games of each sport",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-reaches-other-sports",
  "file": "src/PicksReconstruct.fs",
  "claim": "the fill is for MLB games only",
  "find": "if g.Sport <> Sport.MLB || not (isBlank g.Streams) then g, false",
  "replace": "if not (isBlank g.Streams) then g, false",
  "caughtBy": "the fill leaves an NBA game with no streams as it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-replaces-archive-streams",
  "file": "src/PicksReconstruct.fs",
  "claim": "the fill never replaces the archive's own streams",
  "find": "if g.Sport <> Sport.MLB || not (isBlank g.Streams) then g, false",
  "replace": "if g.Sport <> Sport.MLB then g, false",
  "caughtBy": "the fill never touches a game the archive gave streams for",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-blank-not-a-gap",
  "file": "src/PicksReconstruct.fs",
  "claim": "a blank streams string is a gap",
  "find": "Some v -> String.IsNullOrWhiteSpace v",
  "replace": "Some v -> v = \"\"",
  "caughtBy": "a blank streams string is a gap too",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-national-stand-in-local",
  "file": "src/PicksReconstruct.fs",
  "claim": "a national verdict is a national outlet for Gate 0",
  "find": "let private STAND_IN_NATIONAL = \"ESPN\"",
  "replace": "let private STAND_IN_NATIONAL = \"MLB.TV\"",
  "caughtBy": "a verdict fills an MLB game with no streams",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-regional-stand-in-national",
  "file": "src/PicksReconstruct.fs",
  "claim": "a regional verdict is a local outlet for Gate 0",
  "find": "let private STAND_IN_REGIONAL = \"MLB.TV\"",
  "replace": "let private STAND_IN_REGIONAL = \"ESPN\"",
  "caughtBy": "a regional verdict is the one that qualifies",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-not-applied",
  "file": "src/PicksReconstruct.fs",
  "claim": "the fill is applied before the picks are made",
  "find": "g |> applyFill fill |> fst |> preSlate",
  "replace": "g |> preSlate",
  "caughtBy": "with the fill, Scout can choose among MLB games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-method-v1",
  "file": "src/PicksReconstruct.fs",
  "claim": "a filled record says it is v2",
  "find": "    build METHOD_V2\n",
  "replace": "    build METHOD\n",
  "caughtBy": "v2 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-count-zero",
  "file": "src/PicksReconstruct.fs",
  "claim": "the record counts the games it filled",
  "find": "\"filled\", Encode.int (List.length applied)",
  "replace": "\"filled\", Encode.int 0",
  "caughtBy": "v2 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-fill-records-unfilled-ids",
  "file": "src/PicksReconstruct.fs",
  "claim": "the record names only the games actually filled",
  "find": "let ids = filledIds fill games",
  "replace": "let ids = fill |> Map.toList |> List.map fst",
  "caughtBy": "v2 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-filled-defaults-to-one",
  "file": "src/PicksArchive.fs",
  "claim": "a file without a fill count reads as no fill",
  "find": "Filled = get.Optional.Field \"filled\" Decode.int |> Option.defaultValue 0",
  "replace": "Filled = get.Optional.Field \"filled\" Decode.int |> Option.defaultValue 1",
  "caughtBy": "a v1 file reads back as filling no games",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-filled-not-read",
  "file": "src/PicksArchive.fs",
  "claim": "a v2 file's fill count is read",
  "find": "get.Optional.Field \"filled\" Decode.int |> Option.defaultValue 0",
  "replace": "0",
  "caughtBy": "a v2 file reads back with the number of games it filled",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pickview-note-silent-on-fill",
  "file": "src/PickView.fs",
  "claim": "the panel says when games were given a derived verdict",
  "find": "        if a.Filled > 0 then",
  "replace": "        if false then",
  "caughtBy": "the panel's note says when games were given a derived verdict",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pickview-note-claims-fill-always",
  "file": "src/PickView.fs",
  "claim": "a note claims a fill only when there was one",
  "find": "        if a.Filled > 0 then",
  "replace": "        if true then",
  "caughtBy": "a v1 note does not claim a fill",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-v3-method-named-v1",
  "file": "src/PicksReconstruct.fs",
  "claim": "a v3 record says it is v3",
  "find": "let METHOD_V3 = \"pre-slate-v3\"",
  "replace": "let METHOD_V3 = \"pre-slate-v1\"",
  "caughtBy": "v3 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-v3-built-as-v1",
  "file": "src/PicksReconstruct.fs",
  "claim": "reconstructV3 writes the v3 method",
  "find": "    build METHOD_V3 [] Map.empty day asOf",
  "replace": "    build METHOD [] Map.empty day asOf",
  "caughtBy": "v3 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picks-v3-built-as-v2",
  "file": "src/PicksReconstruct.fs",
  "claim": "reconstructV3 carries no fill of its own",
  "find": "    build METHOD_V3 [] Map.empty day asOf builtAt fieldId fieldNote seriesEntries games",
  "replace": "    build METHOD_V3 [ \"filled\", Encode.int 0 ] Map.empty day asOf builtAt fieldId fieldNote seriesEntries games",
  "caughtBy": "v3 says what it is",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-picksarchive-method-not-read",
  "file": "src/PicksArchive.fs",
  "claim": "a reconstruction file's method is read",
  "find": "Method = get.Optional.Field \"method\" Decode.string |> Option.defaultValue \"\" }))",
  "replace": "Method = \"\" }))",
  "caughtBy": "a v3 file reads back with its method",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pickview-v3-note-missing",
  "file": "src/PickView.fs",
  "claim": "the panel says when a day was built after the backfill",
  "find": "if a.Method = \"pre-slate-v3\" then basis +",
  "replace": "if false then basis +",
  "caughtBy": "a v3 file reads back with its method",
  "origin": "field-tonight"
 },
 {
  "id": "tonight-pickview-v3-note-always",
  "file": "src/PickView.fs",
  "claim": "a note about the backfill only for v3",
  "find": "if a.Method = \"pre-slate-v3\" then basis +",
  "replace": "if true then basis +",
  "caughtBy": "a v1 note does not say the archive was backfilled",
  "origin": "field-tonight"
 },
 {
 "id": "tonight-mls-playoffs-label-unmapped",
 "file": "src/TeamColours.fs",
 "claim": "the MLS Cup Playoffs label reads its own rows, which hold no club, so every playoff card is plain again",
 "find": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"",
 "replace": "    | \"Major League Soccer - Cup Playoffs\" -> \"Major League Soccer - Cup Playoffs\"",
 "caughtBy": "an MLS Cup Playoffs club has exactly the colours the MLS table holds for it (the playoff cards were untinted)",
 "origin": "field-tonight"
},
 {
 "id": "tonight-mls-playoffs-wrong-registry",
 "file": "src/TeamColours.fs",
 "claim": "the MLS Cup Playoffs label reads another competition's club rows",
 "find": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"",
 "replace": "    | \"Major League Soccer - Cup Playoffs\" -> \"EFL Cup\"",
 "caughtBy": "an MLS Cup Playoffs club has exactly the colours the MLS table holds for it (the playoff cards were untinted)",
 "origin": "field-tonight"
},
 {
 "id": "tonight-mls-us-open-cup-borrows-mls",
 "file": "src/TeamColours.fs",
 "claim": "the U.S. Open Cup, which draws clubs from outside MLS, reads the MLS registry by spelling",
 "find": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"",
 "replace": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"\n    | \"U.S. Open Cup\" -> \"MLS\"",
 "caughtBy": "the other cups an MLS row can carry (U.S. Open Cup, TELUS Canadian Championship) do not borrow the MLS registry",
 "origin": "field-tonight"
},
 {
 "id": "tonight-mls-canadian-championship-borrows-mls",
 "file": "src/TeamColours.fs",
 "claim": "the TELUS Canadian Championship, which draws clubs from outside MLS, reads the MLS registry by spelling",
 "find": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"",
 "replace": "    | \"Major League Soccer - Cup Playoffs\" -> \"MLS\"\n    | \"TELUS Canadian Championship\" -> \"MLS\"",
 "caughtBy": "the other cups an MLS row can carry (U.S. Open Cup, TELUS Canadian Championship) do not borrow the MLS registry",
 "origin": "field-tonight"
},
 {
 "id": "tonight-mls-registry-misses-one-playoff-club",
 "file": "src/TeamColours.fs",
 "claim": "one playoff participant is spelled differently in the MLS table, so only that club's cards stay plain",
 "find": "    \"MLS\", \"Orlando City\", \"#60269e\", \"#f0d283\"",
 "replace": "    \"MLS\", \"Orlando City SC\", \"#60269e\", \"#f0d283\"",
 "caughtBy": "every club spelling the MLS Cup Playoffs rows carry reads the MLS registry, not only the first",
 "origin": "field-tonight"
},
 {
  "id": "db-brief-cut-again",
  "file": "src/Debrief.fs",
  "claim": "the debrief shows the brief whole",
  "find": "if trimmed = \"\" then None else Some trimmed",
  "replace": "if trimmed = \"\" then None elif trimmed.Length > 300 then Some(trimmed.Substring(0, 297).TrimEnd() + \"\u2026\") else Some trimmed",
  "caughtBy": "Debrief: a brief of any length is kept whole",
  "origin": "field-tonight"
 },
 {
  "id": "db-brief-cut-at-301",
  "file": "src/Debrief.fs",
  "claim": "a brief of 301 characters is not cut",
  "find": "if trimmed = \"\" then None else Some trimmed",
  "replace": "if trimmed = \"\" then None elif trimmed.Length > 300 then Some(trimmed.Substring(0, 300)) else Some trimmed",
  "caughtBy": "Debrief: a brief of 301 characters is not cut to 297",
  "origin": "field-tonight"
 },
 {
  "id": "db-brief-not-trimmed",
  "file": "src/Debrief.fs",
  "claim": "the brief is trimmed",
  "find": "let trimmed = raw.Trim()",
  "replace": "let trimmed = raw",
  "caughtBy": "Debrief: a brief's surrounding whitespace is trimmed",
  "origin": "field-tonight"
 },
 {
  "id": "db-brief-blank-kept",
  "file": "src/Debrief.fs",
  "claim": "a blank brief is none",
  "find": "if trimmed = \"\" then None else Some trimmed",
  "replace": "Some trimmed",
  "caughtBy": "Debrief: a blank brief is none",
  "origin": "field-tonight"
 },
 {
  "id": "dossier-excerpt-capped",
  "file": "src/DossierView.fs",
  "claim": "the rail preview is not cut at 160 characters",
  "find": "let excerpt (text: string) : string = fst (Edition.splitLede text)",
  "replace": "let excerpt (text: string) : string = (let f = fst (Edition.splitLede text) in if f.Length <= 160 then f else f.Substring(0, 157).TrimEnd() + \"\u2026\")",
  "caughtBy": "the rail preview keeps a first sentence longer than 160 characters whole",
  "origin": "field-tonight"
 },
 {
  "id": "dossier-excerpt-naive-split",
  "file": "src/DossierView.fs",
  "claim": "an abbreviation does not end the preview",
  "find": "let excerpt (text: string) : string = fst (Edition.splitLede text)",
  "replace": "let excerpt (text: string) : string = (let t = text.Trim() in let cut = t.IndexOf \". \" in if cut > 0 then t.Substring(0, cut + 1) else t)",
  "caughtBy": "the rail preview is the brief's first sentence WHOLE",
  "origin": "field-tonight"
 },
 {
  "id": "dossier-excerpt-whole-text",
  "file": "src/DossierView.fs",
  "claim": "the preview is the first sentence, not the whole brief",
  "find": "let excerpt (text: string) : string = fst (Edition.splitLede text)",
  "replace": "let excerpt (text: string) : string = text.Trim()",
  "caughtBy": "the rail preview is the brief's first sentence WHOLE",
  "origin": "field-tonight"
 },
 {
   "id": "gio-id-required",
   "file": "src/Gio.fs",
   "claim": "a slate that gives no id does not lose the whole record",
   "find": "Id = get.Optional.Field \"id\" Decode.string",
   "replace": "Id = Some (get.Required.Field \"id\" Decode.string)",
   "caughtBy": "GIO keeps the record when the slate gave no id",
   "origin": "field-tonight"
 },
 {
   "id": "gio-statistics-not-read",
   "file": "src/Gio.fs",
   "claim": "the team box score is read",
   "find": "Statistics = get.Optional.Field \"statistics\" (Decode.list teamFigureDecoder) })",
   "replace": "Statistics = None })",
   "caughtBy": "GIO reads the real NBA final",
   "origin": "field-tonight"
 },
 {
   "id": "gio-injuries-not-read",
   "file": "src/Gio.fs",
   "claim": "ESPN's injury counts are read",
   "find": "InjuriesCount = get.Optional.At [ \"context\"; \"injuriesCount\" ] perSideDecoder",
   "replace": "InjuriesCount = None",
   "caughtBy": "GIO reads the real NBA final",
   "origin": "field-tonight"
 },
 {
   "id": "gio-halftime-down-shown",
   "file": "src/Gio.fs",
   "claim": "a down and distance left over at halftime is not shown",
   "find": "let down = if halftime then None else s.DownDistanceText |> Option.map",
   "replace": "let down = s.DownDistanceText |> Option.map",
   "caughtBy": "at halftime the down and distance left over is not shown",
   "origin": "field-tonight"
 },
 {
   "id": "gio-final-drawn-as-live",
   "file": "src/Gio.fs",
   "claim": "a game the page holds as final shows nothing live",
   "find": "if g.State = Some \"live\" && not pageFinal then",
   "replace": "if g.State = Some \"live\" then",
   "caughtBy": "a game the page holds as final shows nothing live",
   "origin": "field-tonight"
 },
 {
   "id": "gio-nfl-injury-count-doubled",
   "file": "src/Gio.fs",
   "claim": "NFL injuries are not counted beside the page's own list",
   "find": "let private countsInjuries (sport: Desk.Sport) : bool = sport <> Desk.Sport.NFL",
   "replace": "let private countsInjuries (sport: Desk.Sport) : bool = true",
   "caughtBy": "never for the NFL",
   "origin": "field-tonight"
 },
 {
   "id": "gio-soccer-asked",
   "file": "src/Gio.fs",
   "claim": "soccer is not asked: the page has BSD for it",
   "find": "| Desk.Sport.MLB -> Some \"mlb\"\n    | _ -> None",
   "replace": "| Desk.Sport.MLB -> Some \"mlb\"\n    | Desk.Sport.EPL -> Some \"epl\"\n    | _ -> None",
   "caughtBy": "the GIO block asks for the US team sports only",
   "origin": "field-tonight"
 },
 {
   "id": "gio-live-never-read-again",
   "file": "src/Gio.fs",
   "claim": "a live game is read again after 30 seconds",
   "find": "| Some asked -> live && nowMs - asked >= 30000.0",
   "replace": "| Some asked -> false",
   "caughtBy": "a live game is read again after 30 seconds",
   "origin": "field-tonight"
 },
 {
   "id": "gio-figure-sides-swapped",
   "file": "src/Gio.fs",
   "claim": "each side's figure sits under its own team",
   "find": "Home = valueIn home key\n          Away = valueIn away key\n",
   "replace": "Home = valueIn away key\n          Away = valueIn home key\n",
   "caughtBy": "the team box score pairs each side's own figure",
   "origin": "field-tonight"
 },
 {
   "id": "gio-repeated-figure-collapsed",
   "file": "src/Gio.fs",
   "claim": "a figure name ESPN lists twice keeps both values",
   "find": "|> List.mapi (fun i f -> (f.Group, f.Name, figures |> List.take i |> List.filter (fun p -> p.Group = f.Group && p.Name = f.Name) |> List.length), f)",
   "replace": "|> List.mapi (fun i f -> (f.Group, f.Name, 0), f)",
   "caughtBy": "a figure ESPN lists twice makes two rows",
   "origin": "field-tonight"
 },
 {
   "id": "gio-runners-list-reworded",
   "file": "src/Gio.fs",
   "claim": "the runners read as a sentence",
   "find": "| many -> Some(\"runners on \" + String.concat \" and \" many)",
   "replace": "| many -> Some(\"runners on \" + String.concat \", \" many)",
   "caughtBy": "a baseball game shows outs",
   "origin": "field-tonight"
 },
 {
   "id": "gio-read-time-dropped",
   "file": "src/Gio.fs",
   "claim": "the block says when it was read",
   "find": "| true, at -> Some(BriefAge.etClock at)",
   "replace": "| true, at -> None",
   "caughtBy": "the block says when it was read",
   "origin": "field-tonight"
 },
 {
  "id": "zone-map-tint-scale-changes",
  "file": "src/CfbMap.fs",
  "claim": "the tint scale is full from seven points",
  "find": "min 4 (int ((abs points + 1.0) / 2.0))",
  "replace": "min 4 (int (abs points / 2.0))",
  "caughtBy": "zone map: the tint is the same scale",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-tint-colours-swapped",
  "file": "src/CfbMap.fs",
  "claim": "teal is more often and amber less often",
  "find": "(if points > 0.0 then \"more\" else \"less\") n",
  "replace": "(if points > 0.0 then \"less\" else \"more\") n",
  "caughtBy": "zone map: the tint is the same scale",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-difference-reversed",
  "file": "src/CfbMap.fs",
  "claim": "the difference is the team less the college average",
  "find": "Points = 100.0 * (share - average)",
  "replace": "Points = 100.0 * (average - share)",
  "caughtBy": "zone map: all 36 cells",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-sentence-takes-three",
  "file": "src/CfbMap.fs",
  "claim": "the sentence names the two biggest differences",
  "find": "|> List.truncate 2\n    match top with",
  "replace": "|> List.truncate 3\n    match top with",
  "caughtBy": "zone map: each offense's sentence",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-sentence-counts-small-ones",
  "file": "src/CfbMap.fs",
  "claim": "a difference under a point is not a difference worth saying",
  "find": "abs points >= 1.0)",
  "replace": "abs points >= 0.0)",
  "caughtBy": "zone map: an offense within a point",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-synthetic-accepted",
  "file": "src/CfbMap.fs",
  "claim": "a map made from synthetic plays is never shown",
  "find": "if synthetic then Decode.fail",
  "replace": "if false then Decode.fail",
  "caughtBy": "zone map: a file that is not what the page draws is refused",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-shares-need-not-be-one-whole",
  "file": "src/CfbMap.fs",
  "claim": "the shares of a team are parts of one whole",
  "find": " || abs (List.sum xs - 1.0) > 0.001 then",
  "replace": " then",
  "caughtBy": "zone map: a file that is not what the page draws is refused",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-zone-order-unchecked",
  "file": "src/CfbMap.fs",
  "claim": "a file that orders its zones differently is refused",
  "find": "if names = expected then",
  "replace": "if true then",
  "caughtBy": "zone map: a file that is not what the page draws is refused",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-home-side-drawn-first",
  "file": "src/CfbMap.fs",
  "claim": "the visitor is drawn first, as the card names them",
  "find": "Decode.succeed [ visitor; home ]",
  "replace": "Decode.succeed [ home; visitor ]",
  "caughtBy": "zone map, the two shipped files",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-filed-under-another-game",
  "file": "src/CfbMap.fs",
  "claim": "a map filed under another game id is refused",
  "find": "(fun (id, m) -> id <> m.GameId)",
  "replace": "(fun (id, m) -> false)",
  "caughtBy": "keyed by game id",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-on-any-sport",
  "file": "src/CfbMap.fs",
  "claim": "only a college football card gets a map",
  "find": "if game.Sport <> Sport.CFB then None",
  "replace": "if false then None",
  "caughtBy": "only a college football card",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-depth-stated-regardless",
  "file": "src/CfbMap.fs",
  "claim": "the depth line is stated only when the data say it",
  "find": "if holds >= 0.99 then Some yards else None",
  "replace": "if holds >= 0.0 then Some yards else None",
  "caughtBy": "zone map: the depth line",
  "origin": "field-tonight"
 },
 {
  "id": "gio-group-not-read",
  "file": "src/Gio.fs",
  "claim": "a baseball figure's group is read",
  "find": "Group = get.Optional.Field \"group\" Decode.string",
  "replace": "Group = None",
  "caughtBy": "GIO reads the real baseball final",
  "origin": "field-tonight"
 },
 {
  "id": "gio-advanced-not-read",
  "file": "src/Gio.fs",
  "claim": "the advanced mark is read",
  "find": "Advanced = get.Optional.Field \"advanced\" Decode.bool |> Option.defaultValue false })",
  "replace": "Advanced = false })",
  "caughtBy": "GIO reads the real baseball final",
  "origin": "field-tonight"
 },
 {
  "id": "gio-figures-keyed-without-group",
  "file": "src/Gio.fs",
  "claim": "batting and pitching figures of one name stay apart",
  "find": "List.filter (fun p -> p.Group = f.Group && p.Name = f.Name) |> List.length), f)",
  "replace": "List.filter (fun p -> p.Name = f.Name) |> List.length), f)\n    |> List.map (fun ((_, name, nth), f) -> (None, name, nth), f)",
  "caughtBy": "does not borrow the same name from another group",
  "origin": "field-tonight"
 },
 {
  "id": "gio-one-sided-figure-leaves-its-group",
  "file": "src/Gio.fs",
  "claim": "a figure only one side has stays inside its group",
  "find": "    |> List.groupBy (fun r -> r.Group)\n    |> List.collect snd\n",
  "replace": "",
  "caughtBy": "stays inside its group",
  "origin": "field-tonight"
 },
 {
  "id": "gio-advanced-shown-as-basic",
  "file": "src/Gio.fs",
  "claim": "the advanced figures are held apart from the basic ones",
  "find": "List.filter (fun f -> f.Advanced = advanced)",
  "replace": "List.filter (fun _ -> not advanced)",
  "caughtBy": "holds the 21 basic figures",
  "origin": "field-tonight"
 },
 {
  "id": "dossier-tables-home-first-everywhere",
  "file": "src/Dossier.fs",
  "claim": "a Dossier table lists the away team first for every sport but soccer",
  "find": "    if (sportMeta sport).IsSoccer then home, away else away, home\n",
  "replace": "    home, away\n",
  "caughtBy": "list the away team first for a sport that is not soccer",
  "origin": "field-tonight"
 },
 {
  "id": "dossier-tables-away-first-everywhere",
  "file": "src/Dossier.fs",
  "claim": "a soccer Dossier table still lists the home team first",
  "find": "    if (sportMeta sport).IsSoccer then home, away else away, home\n",
  "replace": "    away, home\n",
  "caughtBy": "the home team first for soccer",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-comparison-of-another-game",
  "file": "src/CfbMap.fs",
  "claim": "a comparison of another game is refused",
  "find": "| Some a when a.GameId <> m.GameId ->",
  "replace": "| Some a when false ->",
  "caughtBy": "comparison of another game",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-comparison-of-other-teams",
  "file": "src/CfbMap.fs",
  "claim": "a comparison naming other teams is refused",
  "find": "<> (m.Teams |> List.map (fun t -> t.Name) |> List.sort) ->",
  "replace": "<> (a.Teams |> Map.toList |> List.map fst) ->",
  "caughtBy": "comparison of another game",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-unfinished-comparison-accepted",
  "file": "src/CfbMap.fs",
  "claim": "only a completed game is shown",
  "find": "if status = \"COMPARED\" then",
  "replace": "if status <> \"\" then",
  "caughtBy": "comparison of another game",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-game-shares-need-not-be-one-whole",
  "file": "src/CfbMap.fs",
  "claim": "the game's shares must be parts of one whole",
  "find": "Pass = get.Required.At [ \"pass\"; \"share\" ] (shares 6)\n          RunPlays = get.Required.At [ \"run\"; \"n\" ] plays",
  "replace": "Pass = get.Required.At [ \"pass\"; \"share\" ] (Decode.list Decode.float)\n          RunPlays = get.Required.At [ \"run\"; \"n\" ] plays",
  "caughtBy": "comparison of another game",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-stadium-takes-first-direction",
  "file": "src/CfbMap.fs",
  "claim": "the stadium sentence names the direction moved most",
  "find": "|> List.maxBy (fun (_, x) -> abs x)",
  "replace": "|> List.head",
  "caughtBy": "stadium sentence names",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-stadium-more-and-fewer-swapped",
  "file": "src/CfbMap.fs",
  "claim": "more and fewer are said the right way round",
  "find": "(if effect > 0.0 then \"more\" else \"fewer\")",
  "replace": "(if effect > 0.0 then \"fewer\" else \"more\")",
  "caughtBy": "stadium sentence names",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-stadium-says-small-effects",
  "file": "src/CfbMap.fs",
  "claim": "nothing is said under five points",
  "find": "if abs effect < 0.05 then None",
  "replace": "if abs effect < 0.0 then None",
  "caughtBy": "stadium sentence names",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-stadium-not-read",
  "file": "src/CfbMap.fs",
  "claim": "each game's note carries its stadium's sentence",
  "find": "StadiumRun = venues |> List.tryPick id })",
  "replace": "StadiumRun = None })",
  "caughtBy": "note carries its own stadium",
  "origin": "field-tonight"
 },
 {
  "id": "zone-map-game-key-said-without-comparison",
  "file": "src/CfbMap.fs",
  "claim": "a map not compared says nothing about a game",
  "find": "| None -> season\n    | Some _ ->",
  "replace": "| None -> season + \" The line marked game is what the offense then did in this game.\"\n    | Some _ ->",
  "caughtBy": "appear only when the game has been compared",
  "origin": "field-tonight"
 },
 {
   "id": "swing-reads-a-partial-record",
   "file": "src/DismissalSwing.fs",
   "claim": "a record that stops before full time concludes nothing",
   "find": "elif not (input.Events |> List.exists (fun e -> e.What = FullTime)) then",
   "replace": "elif false then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-compares-too-few-shots",
   "file": "src/DismissalSwing.fs",
   "claim": "five shots either side is the fewest compared",
   "find": "      Needs = 5 }",
   "replace": "      Needs = 1 }",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-reports-any-move",
   "file": "src/DismissalSwing.fs",
   "claim": "a move under twenty points is not reported",
   "find": "            if abs moved < points then",
   "replace": "            if abs moved < 0 then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-counts-the-card-minute",
   "file": "src/DismissalSwing.fs",
   "claim": "a shot in the card minute is on neither side of it",
   "find": "let before = shots |> List.filter (fun s -> s.Minute < at)",
   "replace": "let before = shots |> List.filter (fun s -> s.Minute <= at)",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-never-rules-out",
   "file": "src/DismissalSwing.fs",
   "claim": "a spell that already showed the swing rules out the changes",
   "find": "Test = (if already then RuledOut fact else StillPossible fact) } ]",
   "replace": "Test = StillPossible fact } ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-rules-out-on-any-spell",
   "file": "src/DismissalSwing.fs",
   "claim": "the changes are ruled out only by a spell that clears the bar",
   "find": "let already = shows gainer spell",
   "replace": "let already = not (List.isEmpty spell)",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-raises-chasing-for-a-side-ahead",
   "file": "src/DismissalSwing.fs",
   "claim": "chasing is raised only for a side that was behind",
   "find": "if behind <= 0 then",
   "replace": "if behind <= -9 then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-names-no-alternative-but-chance",
   "file": "src/DismissalSwing.fs",
   "claim": "the explanations in the record are named",
   "find": "chasing @ changes @ added @ [ chance ]",
   "replace": "added @ [ chance ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-forgets-added-time",
   "file": "src/DismissalSwing.fs",
   "claim": "added time is named as an explanation",
   "find": "chasing @ changes @ added @ [ chance ]",
   "replace": "chasing @ changes @ [ chance ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-sees-no-added-time",
   "file": "src/DismissalSwing.fs",
   "claim": "a fraction in the minute means added time",
   "find": "e.Minute - floor e.Minute > 0.001",
   "replace": "e.Minute - floor e.Minute > 1.0",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-always-rules-added-time-out",
   "file": "src/DismissalSwing.fs",
   "claim": "added time is ruled out only by the shots outside it",
   "find": "Test = (if without then RuledOut fact else StillPossible fact) } ]",
   "replace": "Test = RuledOut fact } ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-never-rules-added-time-out",
   "file": "src/DismissalSwing.fs",
   "claim": "a swing that shows without added time rules it out",
   "find": "Test = (if without then RuledOut fact else StillPossible fact) } ]",
   "replace": "Test = StillPossible fact } ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-rules-added-time-out-on-few-shots",
   "file": "src/DismissalSwing.fs",
   "claim": "added time is ruled out only by shots that clear the bar",
   "find": "let without = shows gainer outside",
   "replace": "let without = not (List.isEmpty outside)",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-names-chance-only-alone",
   "file": "src/DismissalSwing.fs",
   "claim": "chance is named beside the other explanations, not instead of them",
   "find": "chasing @ changes @ added @ [ chance ]",
   "replace": "(match chasing @ changes with [] -> added @ [ chance ] | found -> found @ added)",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-reports-what-chance-does",
   "file": "src/DismissalSwing.fs",
   "claim": "a swing chance often makes is not reported",
   "find": "elif chanceOf opponent after >= odds then",
   "replace": "elif false then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-loosens-the-odds",
   "file": "src/DismissalSwing.fs",
   "claim": "the line is 1 time in 20",
   "find": "let private odds = 0.05",
   "replace": "let private odds = 0.2",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-tests-one-direction",
   "file": "src/DismissalSwing.fs",
   "claim": "a split is as rare as both directions make it",
   "find": "[ max 0 (own - after) .. min before own ]",
   "replace": "[ max 0 (own - after) .. ownBefore ]",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-drops-equal-splits",
   "file": "src/DismissalSwing.fs",
   "claim": "the split seen counts towards how often chance does it",
   "find": "p <= seen * (1.0 + 1e-9)",
   "replace": "p < seen * (1.0 - 1e-9)",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-shows-within-chance",
   "file": "src/DismissalSwing.fs",
   "claim": "a spell within chance rules nothing out",
   "find": "                && chanceOf side spell < odds\n",
   "replace": "                && true\n",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-shows-on-too-few-shots",
   "file": "src/DismissalSwing.fs",
   "claim": "a spell of under five shots rules nothing out",
   "find": "List.length spell >= swingMethod.Needs\n                && ",
   "replace": "List.length spell >= 1\n                && ",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-reads-any-event",
   "file": "src/DismissalSwing.fs",
   "claim": "only a dismissal is this analysis",
   "find": "if input.Around.What <> Dismissal then",
   "replace": "if false then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-ignores-unattributed-shots",
   "file": "src/DismissalSwing.fs",
   "claim": "a shot by a side not playing concludes nothing",
   "find": "if shots |> List.exists (fun s -> s.By <> Some carded && s.By <> Some opponent) then",
   "replace": "if false then",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-loses-stoppage-time",
   "file": "src/DismissalSwing.fs",
   "claim": "45+2 is written 45+2",
   "find": "if added > 0 then sprintf \"%d+%d\" whole added else",
   "replace": "if added > 99 then sprintf \"%d+%d\" whole added else",
   "origin": "field-laboratory"
 },
 {
   "id": "account-counts-the-other-side",
   "file": "src/DismissalSwing.fs",
   "claim": "the counts are for the side with the extra player",
   "find": "let opponent = if carded = a then b else a",
   "replace": "let opponent = if carded = a then a else b",
   "caughtBy": "the counts are for the side with the extra player, whichever side was carded",
   "origin": "field-laboratory"
 },
 {
   "id": "account-counts-the-card-minute-goal",
   "file": "src/DismissalSwing.fs",
   "claim": "a goal in the card minute is not in the score before it",
   "find": "let scored = input.Events |> List.filter (fun e -> e.What = Goal && e.Minute < at)",
   "replace": "let scored = input.Events |> List.filter (fun e -> e.What = Goal && e.Minute <= at)",
   "caughtBy": "a goal in the card's own minute is not in the score before it",
   "origin": "field-laboratory"
 },
 {
   "id": "account-odds-on-any-sample",
   "file": "src/DismissalSwing.fs",
   "claim": "no odds are given under five shots on one side",
   "find": "if min (List.length shotsBefore) (List.length shotsAfter) < swingMethod.Needs then",
   "replace": "if min (List.length shotsBefore) (List.length shotsAfter) < 0 then",
   "caughtBy": "no odds are given under five shots on one side of the card",
   "origin": "field-laboratory"
 },
 {
   "id": "account-hides-a-short-record",
   "file": "src/DismissalSwing.fs",
   "claim": "a record that stops short says so in the count after the card",
   "find": "\"After it, as far as the record goes,\"",
   "replace": "\"After it\"",
   "caughtBy": "a record that stops short counts what it holds, and says as far as it goes",
   "origin": "field-laboratory"
 },
 {
   "id": "account-says-zero-per-cent",
   "file": "src/DismissalSwing.fs",
   "claim": "under one per cent is not written as zero",
   "find": "| 0 -> \"less than 1%\"",
   "replace": "| 0 -> \"about 0%\"",
   "caughtBy": "a split chance seldom makes is said to be under one per cent",
   "origin": "field-laboratory"
 },
 {
   "id": "account-counts-an-unsided-shot",
   "file": "src/DismissalSwing.fs",
   "claim": "no counts where a shot has no side",
   "find": "elif shots |> List.exists (fun s -> s.By <> Some a && s.By <> Some b) then",
   "replace": "elif false then",
   "caughtBy": "no counts for a shot with no side, a card with none, or an event that is not a card",
   "origin": "field-laboratory"
 },
 {
   "id": "account-takes-any-card-side",
   "file": "src/DismissalSwing.fs",
   "claim": "a card shown to neither side has no counts",
   "find": "Some carded when carded = a || carded = b ->",
   "replace": "Some carded ->",
   "caughtBy": "a card shown to neither side has no counts",
   "origin": "field-laboratory"
 },
 {
   "id": "account-takes-any-event",
   "file": "src/DismissalSwing.fs",
   "claim": "only a dismissal has counts",
   "find": "    | Dismissal, [ a; b ], Some carded when carded = a || carded = b ->",
   "replace": "    | _, [ a; b ], Some carded when carded = a || carded = b ->",
   "caughtBy": "an event that is not a dismissal has no counts",
   "origin": "field-laboratory"
 },
 {
   "id": "match-change-dates-the-counts-by-the-newest-read",
   "file": "src/MatchChange.fs",
   "claim": "the counts are as old as the oldest read under them",
   "find": "|> List.map (fun s -> s.FetchedAt) |> List.min }",
   "replace": "|> List.map (fun s -> s.FetchedAt) |> List.max }",
   "caughtBy": "the counts are as old as the oldest read under them",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-counts-without-the-card",
   "file": "src/MatchChange.fs",
   "claim": "the counts name who was sent off",
   "find": "{ Counts = said [ a.Card; a.Before; a.After ]",
   "replace": "{ Counts = said [ a.Before; a.After ]",
   "caughtBy": "where nothing is read, the same bytes still give the counts and what else was going on",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-drops-what-else-was-going-on",
   "file": "src/MatchChange.fs",
   "claim": "all of what else was going on is said",
   "find": "Also = \"Also going on: \" + said a.Also",
   "replace": "Also = \"Also going on: \" + said [ List.head a.Also ]",
   "caughtBy": "where nothing is read, the same bytes still give the counts and what else was going on",
   "origin": "field-tonight"
 },
 {
   "id": "account-counts-an-empty-record",
   "file": "src/DismissalSwing.fs",
   "claim": "a record with no shot in it gives no counts",
   "find": "if List.isEmpty shots then",
   "replace": "if false then",
   "caughtBy": "a record with no shot in it gives no counts, rather than saying nobody shot",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-one-of-the-one",
   "file": "src/DismissalSwing.fs",
   "claim": "a spell with one shot says the only shot",
   "find": "| 1 -> \"the only shot\"",
   "replace": "| 1 -> \"1 of the 1 shots\"",
   "caughtBy": "a spell's only shot is said as the only shot, by the side that took it",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-two-as-count",
   "file": "src/DismissalSwing.fs",
   "claim": "two of two shots are both shots",
   "find": "| 2 -> \"both shots\"",
   "replace": "| 2 -> \"all 2 shots\"",
   "caughtBy": "both of two shots are both shots",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-none-of-them",
   "file": "src/DismissalSwing.fs",
   "claim": "a side that took none is told from the other side",
   "find": "elif own > 0 then",
   "replace": "elif own >= 0 then",
   "caughtBy": "a side that took none of a spell is told from the side that took them all",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-two-sides-one-sentence",
   "file": "src/DismissalSwing.fs",
   "claim": "two sides in added time get two sentences",
   "find": "if whoOut <> whoIn then",
   "replace": "if false then",
   "caughtBy": "added time and the rest are two sentences when different sides took them all",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-outside-all-as-count",
   "file": "src/DismissalSwing.fs",
   "claim": "every shot outside added time is said as all of them",
   "find": "elif ownOut > 0 && ownOut < List.length outside then",
   "replace": "elif true then",
   "caughtBy": "a side that took every shot outside added time took all of them",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-one-change-plural",
   "file": "src/DismissalSwing.fs",
   "claim": "one player swapped is a change",
   "find": "if made = 1 then \"change\" else \"changes\"",
   "replace": "if false then \"change\" else \"changes\"",
   "caughtBy": "one player swapped is a change, and two are changes",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-that-change-plural",
   "file": "src/DismissalSwing.fs",
   "claim": "one change is called that change",
   "find": "if made = 1 then \"that change\" else \"those changes\"",
   "replace": "if false then \"that change\" else \"those changes\"",
   "caughtBy": "one player swapped is a change, and two are changes",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-one-point-plural",
   "file": "src/DismissalSwing.fs",
   "claim": "one point is singular",
   "find": "| 1 -> \"moved by 1 point\"",
   "replace": "| 1 -> \"moved by 1 points\"",
   "caughtBy": "a move of one point is one point",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-words-no-move-as-nought",
   "file": "src/DismissalSwing.fs",
   "claim": "a share that did not move is not nought points",
   "find": "| 0 -> \"moved by less than 1 point\"",
   "replace": "| 0 -> \"moved by 0 points\"",
   "caughtBy": "a share that did not move is said as less than a point, not as nought points",
   "origin": "field-laboratory"
 },
 {
   "id": "swing-reads-a-missing-record-as-too-few",
   "file": "src/DismissalSwing.fs",
   "claim": "a record with no shot is missing them, not short of them",
   "find": "elif not (input.Events |> List.exists (fun e -> e.What = Shot)) then",
   "replace": "elif false then",
   "caughtBy": "a record with no shot in it is missing them, which is not the same as too few",
   "origin": "field-laboratory"
 },
 {
   "id": "shots-read-takes-any-empty-body",
   "file": "src/SoccerMatch.fs",
   "claim": "only a body naming the match is an answer about its record",
   "find": "List.isEmpty shotmap.Shots && shotmap.EventId |> Option.map string = Some bsdEventId",
   "replace": "List.isEmpty shotmap.Shots",
   "caughtBy": "a body that does not name the match says nothing about its record, though it holds no shot",
   "origin": "field-tonight"
 },
 {
   "id": "shots-read-calls-a-full-record-empty",
   "file": "src/SoccerMatch.fs",
   "claim": "a body with shots is not an empty record",
   "find": "List.isEmpty shotmap.Shots && shotmap.EventId |> Option.map string = Some bsdEventId",
   "replace": "shotmap.EventId |> Option.map string = Some bsdEventId",
   "caughtBy": "a body with shots in it is not an empty record",
   "origin": "field-tonight"
 },
 {
   "id": "intelligence-concludes-on-too-little",
   "file": "src/Intelligence.fs",
   "claim": "a method that has not seen enough concludes nothing",
   "find": "    if sample < need then\n",
   "replace": "    if sample < 0 then\n",
   "origin": "field-laboratory"
 },
 {
   "id": "intelligence-still-possible-reads-as-ruled-out",
   "file": "src/Intelligence.fs",
   "claim": "an explanation still possible keeps a claim open",
   "find": "                | Untested\n                | StillPossible _ -> true)",
   "replace": "                | Untested -> true\n                | StillPossible _ -> false)",
   "origin": "field-laboratory"
 },
 {
   "id": "intelligence-age-of-the-newest-input",
   "file": "src/Intelligence.fs",
   "claim": "a finding is as fresh as its oldest input",
   "find": "    |> List.min\n",
   "replace": "    |> List.max\n",
   "origin": "field-laboratory"
 },
 {
   "id": "intelligence-age-skips-the-tests",
   "file": "src/Intelligence.fs",
   "claim": "the facts that tested an alternative count toward the age",
   "find": "    (fst f.Evidence.Facts :: snd f.Evidence.Facts) @ tested\n",
   "replace": "    (fst f.Evidence.Facts :: snd f.Evidence.Facts)\n",
   "origin": "field-laboratory"
 },
 {
   "id": "intelligence-one-test-marks-every-alternative",
   "file": "src/Intelligence.fs",
   "claim": "testing an alternative changes that one and no other",
   "find": "if a.Explanation = explanation then",
   "replace": "if true then",
   "origin": "field-laboratory"
 },
 {
   "id": "intelligence-a-blank-id-is-a-subject",
   "file": "src/Intelligence.fs",
   "claim": "a subject with a blank provider id is refused",
   "find": "if blank name || (first :: rest) |> List.exists (fun p -> blank p.Provider || blank p.Id) then",
   "replace": "if blank name then",
   "origin": "field-laboratory"
 },
 {
   "id": "match-change-reads-a-yellow-as-a-red",
   "file": "src/MatchChange.fs",
   "claim": "only a red or second yellow is a dismissal",
   "find": "c = \"red\" || c = \"yellowred\"",
   "replace": "c <> \"\"",
   "caughtBy": "a match with no red card has nothing to say",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-takes-any-whistle-for-full-time",
   "file": "src/MatchChange.fs",
   "claim": "only the FT whistle ends a record",
   "find": "when text.Trim().ToLowerInvariant() = \"ft\" ->",
   "replace": "when text.Length > 0 ->",
   "caughtBy": "a record without the full-time whistle concludes nothing",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-skips-the-event-id",
   "file": "src/MatchChange.fs",
   "claim": "shots of another match are refused",
   "find": "when shotmap.EventId |> Option.map string = Some bsd ->",
   "replace": "when true ->",
   "caughtBy": "shots recorded for another match conclude nothing",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-skips-a-goal-it-cannot-place",
   "file": "src/MatchChange.fs",
   "claim": "a goal with no running score stops the analysis",
   "find": "            | _ -> None)\n        (Some(0, 0, []))",
   "replace": "            | _ -> acc)\n        (Some(0, 0, []))",
   "caughtBy": "a goal with no running score concludes nothing",
   "origin": "field-tonight"
 },
 {
   "id": "match-change-calls-a-reading-counted",
   "file": "src/MatchChange.fs",
   "claim": "a reading is never labelled a count",
   "find": "    | Open n -> sprintf \"A reading of the record, not a measurement: %d other explanations are still open.\" n",
   "replace": "    | Open _ -> \"Counted from the record.\"",
   "caughtBy": "with three shots given to the other side, the same bytes become the paragraph",
   "origin": "field-tonight"
 },
 {
  "id": "cleared-off-the-line-not-on-target",
  "file": "src/SoccerMatch.fs",
  "claim": "a ball cleared off the line is on target",
  "find": "    | Goal | Saved | ClearedOffLine -> true\n    | Missed | Blocked | Post | Other _ -> false",
  "replace": "    | Goal | Saved -> true\n    | ClearedOffLine | Missed | Blocked | Post | Other _ -> false",
  "caughtBy": "a ball cleared off the line is a shot on target and is listed among the outcomes",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-reads-team-callbacks-from-the-wrong-key",
  "file": "src/GioJournalism.fs",
  "claim": "the page reads `teamCallbacks` from the key the relay serves it under",
  "find": "get.Optional.Field \"teamCallbacks\" (Decode.list teamCallbackDecoder)",
  "replace": "get.Optional.Field \"teamCallback\" (Decode.list teamCallbackDecoder)",
  "caughtBy": "decodes optional Pass 2 teamCallbacks and actorMemory",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-reads-actor-memory-from-the-wrong-key",
  "file": "src/GioJournalism.fs",
  "claim": "the page reads `actorMemory` from the key the relay serves it under",
  "find": "get.Optional.Field \"actorMemory\" (Decode.list actorMemoryDecoder)",
  "replace": "get.Optional.Field \"actorMemories\" (Decode.list actorMemoryDecoder)",
  "caughtBy": "decodes optional Pass 2 teamCallbacks and actorMemory",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-team-callback-opponent-is-the-team",
  "file": "src/GioJournalism.fs",
  "claim": "a team callback's opponent is the field the relay serves as `opponent`, not the team itself",
  "find": "Opponent = get.Required.Field \"opponent\" Decode.string",
  "replace": "Opponent = get.Required.Field \"team\" Decode.string",
  "caughtBy": "decodes optional Pass 2 teamCallbacks and actorMemory",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-actor-name-is-the-team",
  "file": "src/GioJournalism.fs",
  "claim": "an actor note's player name is the field the relay serves as `playerName`",
  "find": "PlayerName = get.Required.Field \"playerName\" Decode.string",
  "replace": "PlayerName = get.Required.Field \"team\" Decode.string",
  "caughtBy": "decodes optional Pass 2 teamCallbacks and actorMemory",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-actor-clauses-dropped",
  "file": "src/GioJournalism.fs",
  "claim": "an actor note keeps the receipts of its clauses",
  "find": "Clauses = get.Required.Field \"clauses\" (Decode.list clauseDecoder) })",
  "replace": "Clauses = [] })",
  "caughtBy": "decodes optional Pass 2 teamCallbacks and actorMemory",
  "origin": "field-tonight"
 },
 {
  "id": "match-change-receipt-drops-the-bar",
  "file": "src/MatchChange.fs",
  "claim": "the counts are shown with the bar a reading has to pass",
  "find": "              Limits = DismissalSwing.limits }",
  "replace": "              Limits = [] }",
  "caughtBy": "with nothing read, the tap shows each count with where it was read, the sample and the bar",
  "origin": "field-tonight"
 },
 {
  "id": "match-change-receipt-drops-the-sources",
  "file": "src/MatchChange.fs",
  "claim": "each count says where it was read",
  "find": "Sources = sourcesOf d })",
  "replace": "Sources = [] })",
  "caughtBy": "with nothing read, the tap shows each count with where it was read, the sample and the bar",
  "origin": "field-tonight"
 },
 {
  "id": "match-change-receipt-drops-the-reading",
  "file": "src/MatchChange.fs",
  "claim": "a reading keeps its own receipt behind the tap",
  "find": "        ArchiveBrief.traceableOfFinding f |> List.tryHead |> Option.map (fun clause -> clause.Receipt)",
  "replace": "        None",
  "caughtBy": "a reading's tap shows its other explanations and the bar it had to pass",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-ask-leaves-soccer-out",
  "file": "src/GioJournalism.fs",
  "claim": "a finished soccer match is asked for (before 2026-12-31 none was)",
  "find": "        if meta.IsSoccer then Some meta.Label else None",
  "replace": "        if meta.IsSoccer then None else None",
  "caughtBy": "the archive brief is asked for the US team sports by the relay's keys, for a soccer competition by the archive's own label, and for nothing else",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-ask-soccer-under-a-made-up-key",
  "file": "src/GioJournalism.fs",
  "claim": "a soccer competition is asked for under the archive's own label, not a key of the page's making",
  "find": "        if meta.IsSoccer then Some meta.Label else None",
  "replace": "        if meta.IsSoccer then Some \"soccer\" else None",
  "caughtBy": "every soccer competition is asked for under a string the page reads back as that competition",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-ask-every-sport",
  "file": "src/GioJournalism.fs",
  "claim": "a sport that is neither one of the seven with a relay key nor soccer is not asked for",
  "find": "        if meta.IsSoccer then Some meta.Label else None",
  "replace": "        Some meta.Label",
  "caughtBy": "the archive brief is asked for the US team sports by the relay's keys, for a soccer competition by the archive's own label, and for nothing else",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-ask-us-sport-under-its-label",
  "file": "src/GioJournalism.fs",
  "claim": "the seven US team sports are still asked for under the relay's keys",
  "find": "    | Some key -> Some key",
  "replace": "    | Some _ -> Some (Desk.sportMeta sport).Label",
  "caughtBy": "the archive brief is asked for the US team sports by the relay's keys, for a soccer competition by the archive's own label, and for nothing else",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-route-sport-not-encoded",
  "file": "src/GioJournalism.fs",
  "claim": "the sport is percent-encoded in the ask",
  "find": "        (Fable.Core.JS.encodeURIComponent sport)\n",
  "replace": "        sport\n",
  "caughtBy": "a soccer competition's label is percent-encoded in the ask, so a space in it cannot break the query",
  "origin": "field-tonight"
 },
 {
  "id": "gio-journalism-level-finish-key-not-read",
  "file": "src/GioJournalism.fs",
  "claim": "the relay's key `level_finish` is read as its own shape, not as the default",
  "find": "    | \"level_finish\" -> LevelFinish\n",
  "replace": "",
  "caughtBy": "the relay's story key level_finish decodes to the level-finish shape, whose own label is the one the relay serves",
  "origin": "field-tonight"
 },
 {
  "id": "story-shape-level-finish-is-a-routine-hold-again",
  "file": "src/ArchiveBrief.fs",
  "claim": "a level final score is a level finish, not a routine hold",
  "find": "    elif margin = 0 then LevelFinish\n",
  "replace": "",
  "caughtBy": "story shape calls a level final score a level finish, and the same game with a winner a routine hold",
  "origin": "field-laboratory"
 },
 {
  "id": "story-shape-a-one-goal-game-is-a-level-finish",
  "file": "src/ArchiveBrief.fs",
  "claim": "only a margin of nothing is level",
  "find": "elif margin = 0 then LevelFinish",
  "replace": "elif margin <= 1 then LevelFinish",
  "caughtBy": "story shape calls a level final score a level finish, and the same game with a winner a routine hold",
  "origin": "field-laboratory"
 },
 {
  "id": "story-shape-level-finish-reads-routine-hold",
  "file": "src/ArchiveBrief.fs",
  "claim": "the level finish has its own words",
  "find": "    | LevelFinish -> \"Level finish\"",
  "replace": "    | LevelFinish -> \"Routine hold\"",
  "caughtBy": "story shape calls a level final score a level finish, and the same game with a winner a routine hold",
  "origin": "field-laboratory"
 },
 {
  "id": "story-shape-level-finish-outranks-a-quiet-crack",
  "file": "src/ArchiveBrief.fs",
  "claim": "the level finish takes only the default's place",
  "find": "    elif brokenThread && margin <= 6 then QuietCrack",
  "replace": "    elif margin = 0 then LevelFinish\n    elif brokenThread && margin <= 6 then QuietCrack",
  "caughtBy": "a level finish takes only the default's place: a draw that ends a habit of close wins is still a quiet crack",
  "origin": "field-laboratory"
 }
]
