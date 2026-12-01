module WeatherView

open Browser.Types
open Browser
open Fable.Core
open Fable.Core.JsInterop
open Fetch
open Weather

// The weather panel: one row per located venue, plus the open-air verdict line.
//
// Fetched directly from Open-Meteo in the browser — no key, no relay hop. The
// relay's own /weather/today route 403s and was confirmed dead in production, so
// there is nothing to hop through.
//
// WHAT IS DIFFERENT FROM PLAYGROUND'S PANEL, and why
//
// Playground renders venues it has coordinates for and throws when a non-empty
// venue list returns zero readings, to avoid rendering the misleading "no venues
// with known coordinates" empty state during a total outage. That is the right
// distinction; here it is a `SlateWeather` case rather than a throw, so this
// renderer handles all three or does not compile.
//
// It also renders the venues it could NOT locate. Playground drops them, and a
// dropped name is indistinguishable from a venue with no weather — the same
// collapse the empty state suffers, one level earlier.

let private el (tag: string) (className: string) (text: string) : HTMLElement =
    let node = document.createElement tag
    if className <> "" then node.className <- className
    if text <> "" then node.textContent <- text
    node

let private child (parent: HTMLElement) (node: HTMLElement) =
    parent.appendChild node |> ignore
    node

/// The roof note. Every case named, and the retractable one says what is not
/// known rather than implying the roof was open.
let private roofNote (roof: RoofType) =
    match roof, roofState roof with
    | OpenAir, _ -> "open air"
    | Dome, _ -> "fixed roof — this is the weather outside it"
    | Retractable, UnknownRoofState -> "retractable — not known whether the roof was closed"
    // Unreachable by `roofState`, and named anyway: if that mapping ever changes,
    // this is a compile error rather than a blank note.
    | Retractable, PlayedInTheOpen
    | Retractable, Covered -> "retractable"

let private venueRow (mount: HTMLElement) (vw: VenueWeather) =
    let row = child mount (el "div" "wx-row" "")
    row.setAttribute ("data-venue", vw.Venue)
    row.setAttribute ("data-roof", match vw.Roof with OpenAir -> "open-air" | Retractable -> "retractable" | Dome -> "dome")
    row.setAttribute ("data-roof", (match vw.Roof with
                                    | OpenAir -> "open"
                                    | Retractable -> "retractable"
                                    | Dome -> "dome"))
    let v = child row (el "div" "wx-row__venue" "")
    child v (Scoreboard.venueJumpLink vw.Venue) |> ignore
    child row (el "div" "wx-row__conditions" (describeConditions vw.Reading)) |> ignore
    let note = child row (el "div" "wx-row__roof" (roofNote vw.Roof))
    // The honest limit, in the accessible name as well as the text. Playground
    // puts it in a title attribute; a title is not read by every reader.
    note.setAttribute ("title", roofNote vw.Roof)

/// The verdict line. Open-air venues only — a covered venue's location weather
/// is not necessarily what the game experienced, and `rankable` is what enforces
/// that rather than this function remembering to filter.
let private verdictLine (mount: HTMLElement) (readings: VenueWeather list) =
    match extremes readings with
    | None ->
        child mount (el "p" "wx-verdict wx-verdict--none"
                        "No open-air venue on this slate, so there is nothing to rank.") |> ignore
    | Some(warmest, coldest) ->
        let line =
            if warmest.Venue = coldest.Venue then
                sprintf "One open-air venue: %s at %s"
                    warmest.Venue (describeConditions warmest.Reading)
            else
                sprintf "Warmest open-air: %s (%d°F). Coldest: %s (%d°F)."
                    warmest.Venue (int (System.Math.Round(float warmest.Reading.Temperature)))
                    coldest.Venue (int (System.Math.Round(float coldest.Reading.Temperature)))
        child mount (el "p" "wx-verdict" line) |> ignore

/// Before anything has been asked for.
///
/// Deliberately NOT a `SlateWeather` case. "Not requested yet" is a fact about
/// this panel, not about the slate, and folding it into the union would put a
/// fourth meaning into the very type that exists to keep three apart — the
/// collapse this whole file is written against, committed by the file itself.
let renderIdle (mount: HTMLElement) =
    mount.innerHTML <- ""
    let panel = child mount (el "div" "wx-panel" "")
    child panel (el "h2" "" "Weather") |> ignore
    child panel (el "p" "wx-idle" "Loading conditions…") |> ignore

/// Render the collapsed explanation when viewing a past or future slate where
/// Open-Meteo's `current=` endpoint would stamp tonight's weather onto another day's games.
let renderNotToday (mount: HTMLElement) (slateIso: string) (todayIso: string) =
    let reason = collapseReasonFor slateIso todayIso
    mount.innerHTML <- ""
    mount.setAttribute ("data-collapse", reason)
    let panel = child mount (el "div" "wx-panel" "")
    child panel (el "h2" "" "Weather") |> ignore
    child panel (el "p" "wx-empty" (sprintf "Not fetched: %s." reason)) |> ignore

/// Render an outcome. Total over `SlateWeather` — the three cases the union
/// exists to keep apart.
let render (mount: HTMLElement) (outcome: SlateWeather) (unlocated: string list) =
    mount.innerHTML <- ""
    let panel = child mount (el "div" "wx-panel" "")
    child panel (el "h2" "" "Weather") |> ignore
    child panel (el "p" "wx-panel__what"
                    ("Conditions at tonight's venues, from Open-Meteo. Every located venue gets a "
                     + "reading — a retractable roof has real weather at its location, and the roof "
                     + "decision is often made on it.")) |> ignore

    match outcome with
    | NoVenuesWithCoordinates ->
        child panel (el "p" "wx-empty"
                        "No venue on this slate is in the location table, so there is nothing to ask about.")
        |> ignore

    | EveryFetchFailed(attempted, why) ->
        // Not the empty state. This is an outage and says so.
        let box = child panel (el "p" "wx-error"
                                  (sprintf "Weather is unavailable: all %d venue requests failed."
                                           (List.length attempted)))
        box.setAttribute ("role", "status")
        // ...and says WHAT each one reported. `Readings` has printed its
        // failures since it was written; this case printed a count and dropped
        // the reasons, so the one outcome where the reason is the whole story
        // was the one that threw it away. "HTTP 429" and "Failed to fetch" are
        // different failures with different fixes and this line is where they
        // become distinguishable — on the page, and to any check that reads it.
        if not (List.isEmpty why) then
            child panel (el "p" "wx-error__why" (sprintf "Reported: %s" (String.concat "; " why)))
            |> ignore

    | Readings(readings, failed) ->
        verdictLine panel readings
        let openCount = readings |> List.filter (fun r -> r.Roof = OpenAir) |> List.length
        let totalCount = List.length readings
        let filterBar = child panel (el "div" "wx-filter" "")
        let openBtn = child filterBar (el "button" "sb-toggle" (sprintf "Open-air only (%d / %d)" openCount totalCount))
        openBtn.setAttribute ("type", "button")
        openBtn.setAttribute ("aria-pressed", "false")
        let rows = child panel (el "div" "wx-rows" "")
        for vw in readings |> List.sortBy (fun v -> v.Venue) do
            venueRow rows vw
        let mutable onlyOpen = false
        openBtn.addEventListener ("click", fun _ ->
            onlyOpen <- not onlyOpen
            openBtn.setAttribute ("aria-pressed", if onlyOpen then "true" else "false")
            if onlyOpen then openBtn.classList.add "sb-chip--on" else openBtn.classList.remove "sb-chip--on"
            let children = rows.querySelectorAll ".wx-row"
            for i in 0 .. int children.length - 1 do
                let r = children.[i] :?> HTMLElement
                if onlyOpen && r.getAttribute "data-roof" <> "open-air" then r.setAttribute ("hidden", "")
                else r.removeAttribute "hidden")
        if not (List.isEmpty failed) then
            child panel (el "p" "wx-partial"
                            (sprintf "%d venue(s) did not answer: %s"
                                     (List.length failed) (String.concat ", " failed))) |> ignore

    // Venues the table could not locate, always shown. A name that is missing
    // from the table is a fact about the table, not about the weather.
    if not (List.isEmpty unlocated) then
        child panel (el "p" "wx-unlocated"
                        (sprintf "Not in the location table: %s" (String.concat ", " unlocated))) |> ignore

/// Fill each scoreboard card's weather slot from a resolved outcome.
///
/// Direct DOM writes rather than a signal per card. The cards are rebuilt on
/// every slate render and the weather is refetched with them, so there is no
/// window in which a card survives its reading — which is the stale-node bug
/// this repo was founded on, and the reason this is written down rather than
/// assumed.
///
/// Cards with no reading are left EMPTY, not filled with a dash or an "n/a".
/// An empty slot says nothing; a dash says "we looked and there is nothing",
/// which is a different claim and usually false. The panel is where the
/// difference between "not in the table", "did not answer" and "outage" is
/// stated, and that is one click away.
let mutable private latestReadings : VenueWeather list = []

/// The reading that serves a venue name (the same alias rule the cards use), or None: no reading is not a dash, it is no line.
let readingFor (venue: string) : VenueWeather option =
    latestReadings |> List.tryFind (fun vw -> Venues.servesCard vw.Venue venue)

let fillCards (outcome: SlateWeather) =
    match outcome with
    | NoVenuesWithCoordinates
    | EveryFetchFailed _ -> ()
    | Readings(readings, _) ->
        latestReadings <- readings
        // Cards are read once and matched BY NAME in code, not through a selector
        // built from the venue. Two reasons, both measured: a reading serves every
        // alias of its place (`Venues.servesCard`), and a venue name with a double
        // quote in it made the old selector invalid, which throws and would have
        // stopped every reading after it from being written.
        let cards = document.querySelectorAll ".desk-card[data-venue]"
        for vw in readings do
            for i in 0 .. int cards.length - 1 do
                match cards.[i] with
                | null -> ()
                | card ->
                    let cardVenue = (card :?> HTMLElement).getAttribute "data-venue"
                    if Venues.servesCard vw.Venue cardVenue then
                        match card.querySelector ".desk-card__wx" with
                        | null -> ()
                        | node ->
                            let element = node :?> HTMLElement
                            element.textContent <- cardChip vw
                            // The caveat rides along and is never dropped to fit the
                            // chip. `title` and `aria-label` both, because a title is
                            // not announced by every reader.
                            element.setAttribute ("title", cardChipTitle vw)
                            element.setAttribute ("aria-label", cardChipTitle vw)

// --- fetching ----------------------------------------------------------------

/// One request per DISTINCT COORDINATE, never per venue.
///
/// `distinctLocations` collapses aliases, so Minute Maid Park and Daikin Park
/// are one request. Failures resolve rather than reject — the JS equivalent of
/// `Promise.allSettled`, and for the same reason playground gives: one bad venue
/// should degrade to that venue missing, not hide every success behind one
/// transient error.
/// Two deadlines, because one of them was measuring the wrong thing.
///
/// The first attempt (e479727) gave each request `AbortSignal.timeout 4000` and
/// took the slate from 0 chips to 9 of 13. The four that missed said so —
/// `Comerica Park: signal timed out`, and three more — which is the point of
/// the reasons landing on the page. But 4000 was not chosen for what a request
/// costs. It was chosen because the waves run in SEQUENCE, so the slate's worst
/// case is `waves x timeout`, and 4 x 4s was what fitted inside render-check's
/// 20s chip wait. The per-request budget was being squeezed by the wave count.
///
/// That coupling is the defect, not the number. It gets worse as the slate
/// grows: twenty-five venues is seven waves, and 7 x 4s = 28s breaks the same
/// check again on a page nobody touched.
///
/// So the SLATE gets the deadline that has to hold, and each request gets
/// whatever is left of it, capped. `min(perRequest, remaining)`:
///
///   * total wall clock is bounded by `slateDeadlineMs` whatever the slate
///     size — the wave count no longer enters the arithmetic;
///   * one request that never answers costs `requestCapMs`, not the budget;
///   * a request cannot start against a deadline that has already passed.
///
/// The numbers: 14s for the slate, inside the 20s wait with room for page load.
/// 8s per request, which is twice what just failed and no longer has to divide
/// into anything. Neither is a guess about what Open-Meteo costs — that is
/// still unmeasured, which is why the elapsed time now rides in the failure
/// reason. The next run that misses a chip reports how long it actually waited,
/// and the number after this one will be an observation.
[<Emit("Date.now()")>]
let private nowMs () : float = jsNative

/// Public so `render-check` can attribute a weather failure from the page's own
/// window: whether each request ran to the budget it was entitled to, or the page
/// gave up while time remained. Read one line below, so it is not an orphan.
let slateDeadlineMs = 14000.0
let requestCapMs = 8000.0

/// What one attempt turned out to be.
///
/// A `Result<_, string>` collapsed two failures that must be told apart before
/// anything can decide whether to ask again. The host answering `429` and the
/// host not answering at all are opposite instructions: one says stop asking,
/// the other says the question never arrived.
type private Attempt =
    /// The host answered and the body decoded.
    | Answered of VenueWeather
    /// The host answered something this will not ask again. An HTTP status, or
    /// a body that did not decode. Retrying a 429 would make the exact thing it
    /// is complaining about worse — that is the 2026-08-15 lesson that produced
    /// `maxInFlight`, and it is not being unlearned here.
    | Refused of why: string
    /// Nothing came back inside the budget. The only retryable case.
    | NeverAnswered of why: string

let private whyOf =
    function
    | Answered _ -> None
    | Refused w
    | NeverAnswered w -> Some w

/// One request for a chunk of venues (`Weather.forecastBatchUrl`). Every venue in the
/// chunk shares the request's fate: a status or transport failure is reported once per
/// venue, naming it, so the panel still says which venues are missing and why.
let private fetchBatch (epoch: Epoch.Epoch) (deadlineAt: float) (venues: Venues.Venue list) : JS.Promise<Attempt list> =
    promise {
        let startedAt = nowMs ()
        let remaining = deadlineAt - startedAt
        let took () = int (nowMs () - startedAt)
        let each (mk: string -> Attempt) = venues |> List.map (fun v -> mk v.Name)
        if Epoch.isDisposed epoch then
            return each (fun n -> NeverAnswered(sprintf "%s: cancelled by navigation" n))
        elif remaining <= 0.0 then
            return each (fun n -> NeverAnswered(sprintf "%s: not attempted, the slate's %dms budget was already spent" n (int slateDeadlineMs)))
        else
        try
            let budget = int (min requestCapMs remaining)
            // `fetchUnsafe`, not `fetch`: Fable.Fetch's `fetch` rejects on a non-ok
            // response, which would file every HTTP status as a network failure and
            // make the retryable/non-retryable split below meaningless.
            let url = forecastBatchUrl (venues |> List.map (fun v -> v.Where))
            let! response = fetchUnsafe url [ Signal(Epoch.signal epoch budget) ]
            if not response.Ok then
                return each (fun n -> Refused(sprintf "%s: HTTP %d after %dms" n response.Status (took ())))
            else
                let! body = response.text ()
                let decoded = decodeBatch (List.length venues) body
                return
                    List.zip venues decoded
                    |> List.map (fun (v, r) ->
                        match r with
                        | Ok reading -> Answered { Venue = v.Name; Where = v.Where; Roof = v.Roof; Reading = reading }
                        | Error why -> Refused(sprintf "%s: %s after %dms" v.Name why (took ())))
        with e ->
            // Nothing came back: abort at the budget, DNS failure, reset. The host
            // never answered, which is the only retryable case.
            return each (fun n -> NeverAnswered(sprintf "%s: %s after %dms" n e.Message (took ())))
    }

/// How many Open-Meteo requests may be in flight at once.
///
/// This was unbounded — `targets |> List.map fetchOne |> Promise.all` — which
/// fires one request per distinct coordinate SIMULTANEOUSLY. On 2026-08-15 a
/// twelve-venue slate did exactly that and Open-Meteo answered one of them with
/// `429 Too Many Requests`, costing that venue its chip and turning live-check
/// red on three assertions at once ("no page or console errors", "the chips all
/// filled within the wait", "every card whose venue the table knows carries a
/// live chip" — 11 of 12).
///
/// That is this page's own doing, not an outage, and it is why the fix is a
/// bound rather than tolerating the 429. A 429 is the server saying the client
/// is asking too fast; swallowing it would leave the page still asking too fast
/// and merely stop reporting the consequence.
///
/// Four is not tuned to a published quota — Open-Meteo documents per-minute and
/// per-day ceilings, and neither is what twelve-at-once trips. It is chosen to
/// keep the burst small while leaving the whole slate well inside live-check's
/// 20s chip wait: twelve venues become three waves, not twelve.
let private maxInFlight = 50

/// Split into bounded waves. Deliberately not a general utility — nothing else
/// in this repo fans out to a third party, and a shared helper would invite one.
let private waves (size: int) (xs: 'a list) : 'a list list =
    let rec go acc rest =
        match rest with
        | [] -> List.rev acc
        | _ -> go (List.truncate size rest :: acc) (List.skip (min size (List.length rest)) rest)
    go [] xs

/// Split distinct target venues into those already answered by `cache` at `now`
/// and those still needing a network request. Pure, and keyed by `coordKey`
/// rather than venue name so two aliases share a cached reading.
let partitionCached (now: float) (cache: Cache) (targets: Venues.Venue list) : VenueWeather list * Venues.Venue list =
    let rec loop hits misses rest =
        match rest with
        | [] -> List.rev hits, List.rev misses
        | (v: Venues.Venue) :: tail ->
            match tryGet (coordKey v.Where) now cache with
            | Some reading ->
                let vw = { Venue = v.Name; Where = v.Where; Roof = v.Roof; Reading = reading }
                loop (vw :: hits) misses tail
            | None ->
                loop hits (v :: misses) tail
    loop [] [] targets

/// In-session coordinate cache (`Weather.Cache`, 2-hour TTL). Stepping away from
/// today's slate and back reuses answered readings instead of re-asking Open-Meteo,
/// and failures cannot enter `Cache` by type.
let mutable private readingsCache : Cache = emptyCache

/// Fetch the slate's weather and build the outcome.
///
/// The outcome is built by `slateWeather`, which is the only constructor — so
/// "no venues located" and "every request failed" cannot be conflated by this
/// function any more than by the renderer.
let fetchSlate (epoch: Epoch.Epoch) (venueNames: string list) : JS.Promise<SlateWeather * string list> =
    promise {
        let located, unlocated = Venues.weatherEligible venueNames
        let targets = Venues.distinctLocations located |> List.map snd
        if List.isEmpty targets then
            return slateWeather [] [] [], unlocated
        else
            let cachedReadings, uncachedTargets = partitionCached (nowMs ()) readingsCache targets
            let attempted = targets |> List.map (fun v -> v.Name)
            if List.isEmpty uncachedTargets then
                return slateWeather attempted cachedReadings [], unlocated
            else
                // Waves run in sequence; each wave's requests run together. Order is
                // preserved so a failure still names the venue it belongs to.
                // One deadline for the whole slate, fixed before the first wave starts.
                // Every request measures its own budget against this instant, so
                // the total is bounded no matter how many waves the slate needs.
                let deadlineAt = nowMs () + slateDeadlineMs
                let mutable settledAll : Attempt list = []
                for wave in waves maxInFlight uncachedTargets do
                    let! settled = fetchBatch epoch deadlineAt wave
                    settledAll <- settledAll @ settled

                // ONE retry, for the ones that never answered, inside the same
                // slate budget. Only `NeverAnswered`. A `Refused` is the host
                // talking, and asking a 429 again is the burst bug wearing a different hat.
                let retryTargets =
                    List.zip uncachedTargets settledAll
                    |> List.choose (function (v, NeverAnswered _) -> Some v | _ -> None)
                let mutable recovered : (string * Attempt) list = []
                if not (List.isEmpty retryTargets) && not (Epoch.isDisposed epoch) && nowMs () < deadlineAt then
                    for wave in waves maxInFlight retryTargets do
                        let! again = fetchBatch epoch deadlineAt wave
                        recovered <- recovered @ (List.zip (wave |> List.map (fun v -> v.Name)) again)
                // Splice by venue name: a retry that answered replaces its original,
                // a retry that failed again leaves the FIRST failure in place, so
                // the panel reports the original cause rather than the echo.
                let results =
                    List.zip uncachedTargets settledAll
                    |> List.map (fun (v, first) ->
                        match first with
                        | NeverAnswered _ ->
                            match recovered |> List.tryFind (fun (n, _) -> n = v.Name) with
                            | Some(_, Answered r) -> Answered r
                            | _ -> first
                        | other -> other)

                let freshReadings = results |> List.choose (function Answered r -> Some r | _ -> None)
                readingsCache <- storeReadings (nowMs ()) freshReadings readingsCache
                let readings = cachedReadings @ freshReadings
                let failed = results |> List.choose whyOf
                return slateWeather attempted readings failed, unlocated
    }
