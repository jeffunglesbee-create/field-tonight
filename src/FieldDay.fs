module FieldDay

open System
open Fable.Core

/// Canonical FIELD-zone day (America/New_York, YYYY-MM-DD).
///
/// Opaque by construction so a raw string, a UTC date string, or a browser-local
/// date cannot be passed to URL builders, weather eligibility gates, or storage
/// keys without passing through `at`, `today`, or `ofIso`.
type FieldDay = private FieldDay of string

/// The FIELD-zone day containing a given instant, via `Intl` with an IANA zone
/// name rather than a fixed offset so EST/EDT transitions follow platform rules.
[<Emit("""(() => {
  const p = new Intl.DateTimeFormat('en-US', { timeZone: 'America/New_York',
    year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date($0));
  const g = t => p.find(x => x.type === t).value;
  return `${g('year')}-${g('month')}-${g('day')}`;
})()""")>]
let private dayInFieldZone (epochMs: float) : string = jsNative

/// The FIELD-zone day for an arbitrary instant. Pure, and therefore testable.
let at (instant: DateTimeOffset) : FieldDay =
    FieldDay(dayInFieldZone (float (instant.ToUnixTimeMilliseconds())))

/// Today in FIELD's zone. The only impure entry point, and a one-liner over `at`.
let today () : FieldDay = at DateTimeOffset.UtcNow

/// Lifts a validated YYYY-MM-DD string into the canonical zone.
let ofIso (iso: string) : FieldDay option =
    if not (String.IsNullOrEmpty iso) && iso.Length = 10 && iso.[4] = '-' && iso.[7] = '-' then
        match Int32.TryParse(iso.Substring(0, 4)), Int32.TryParse(iso.Substring(5, 2)), Int32.TryParse(iso.Substring(8, 2)) with
        | (true, y), (true, m), (true, d) when m >= 1 && m <= 12 && d >= 1 && d <= 31 ->
            try
                let dt = DateTime(y, m, d)
                if dt.Year = y && dt.Month = m && dt.Day = d then Some(FieldDay iso) else None
            with _ -> None
        | _ -> None
    else
        None

/// Unwrap ONLY at wire boundaries (URL serialization, `<time datetime=...>`, localStorage key).
let iso (FieldDay s) : string = s

/// Whole-day arithmetic, built from the three integer parts rather than parsed.
/// A bare parse of a date-only string is read in the runtime's LOCAL zone, so
/// stepping a day could drift; integers cannot.
let shift (days: int) (FieldDay s) : FieldDay =
    match s.Split('-') with
    | [| y; m; d |] ->
        match Int32.TryParse y, Int32.TryParse m, Int32.TryParse d with
        | (true, yy), (true, mm), (true, dd) ->
            let shifted = DateTime(yy, mm, dd).AddDays(float days)
            FieldDay(sprintf "%04d-%02d-%02d" shifted.Year shifted.Month shifted.Day)
        | _ -> FieldDay s
    | _ -> FieldDay s

/// ISO-8601 days compare correctly as plain strings when both are in the same zone.
let isBefore (FieldDay a) (FieldDay b) : bool = a < b
