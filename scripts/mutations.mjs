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
  "find": "    |> List.tryPick (fun (k, v) -> if k = name && v <> \"\" then Some v else None)",
  "replace": "    |> List.tryPick (fun (k, v) -> if k.EndsWith name && v <> \"\" then Some v else None)",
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
  "replace": "    | None -> Some \"BEGIN:VCALENDAR\"\n    | Some start ->\n        let finish",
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
  "find": "|> fun body -> Some(body + \"\\r\\n\")",
  "replace": "|> fun body -> Some body",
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
  "id": "db-brief-limit",
  "file": "src/Debrief.fs",
  "claim": "a brief longer than 300 characters is cut",
  "find": "elif trimmed.Length <= 300 then Some trimmed",
  "replace": "elif trimmed.Length <= 400 then Some trimmed",
  "origin": "field-tonight"
 },
 {
  "id": "db-brief-ellipsis",
  "file": "src/Debrief.fs",
  "claim": "a cut brief ends with an ellipsis",
  "find": "Some(trimmed.Substring(0, 297).TrimEnd() + \"…\")",
  "replace": "Some(trimmed.Substring(0, 297).TrimEnd())",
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
  "find": "if etHour < 19 && etHour >= 4 then None",
  "replace": "if etHour < 18 && etHour >= 4 then None",
  "origin": "field-tonight"
 },
 {
  "id": "ed-stayup-morning-end",
  "file": "src/Editorial.fs",
  "claim": "Stay Up closes at 04:00 ET",
  "find": "if etHour < 19 && etHour >= 4 then None",
  "replace": "if etHour < 19 && etHour >= 5 then None",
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
 }
]
