module Freshness

open System

/// Envelope wrapping a decoded value with its observed freshness metadata.
/// Views and reducers receive `Stamped<'T>` rather than bare `'T` so staleness
/// is explicit across every live surface.
type Stamped<'T> =
    { Value: 'T
      /// Timestamp reported by the upstream source (payload `ts` / `last_updated`,
      /// or HTTP `Date` minus `Age`), when present and parseable.
      SourceTime: DateTimeOffset option
      /// Local UTC instant when this response was received (or revalidated via 304).
      ReceivedAt: DateTimeOffset
      /// Optional HTTP ETag for conditional `If-None-Match` revalidation.
      ETag: string option }

/// Honest freshness classification derived from `nowUtc - effectiveTime`.
type FreshnessState =
    | Fresh
    | Aging of age: TimeSpan
    | Stale of age: TimeSpan

/// Construct a stamped value.
let stamp (receivedAt: DateTimeOffset) (sourceTime: DateTimeOffset option) (etag: string option) (value: 'T) : Stamped<'T> =
    { Value = value
      SourceTime = sourceTime
      ReceivedAt = receivedAt
      ETag = etag }

/// Map the inner value while preserving freshness provenance.
let map (f: 'A -> 'B) (s: Stamped<'A>) : Stamped<'B> =
    { Value = f s.Value
      SourceTime = s.SourceTime
      ReceivedAt = s.ReceivedAt
      ETag = s.ETag }

/// Refresh `ReceivedAt` when a conditional `If-None-Match` probe returns 304 Not Modified.
let touch (receivedAt: DateTimeOffset) (s: Stamped<'T>) : Stamped<'T> =
    { s with ReceivedAt = receivedAt }

/// Derive an upstream timestamp from HTTP `Date` and `Age` headers when present.
let sourceTimeFromHeaders (dateHeader: string option) (ageHeader: string option) : DateTimeOffset option =
    match dateHeader with
    | None -> None
    | Some raw when String.IsNullOrWhiteSpace raw -> None
    | Some raw ->
        let ok, dt = DateTimeOffset.TryParse raw
        if not ok then
            None
        else
            let ageSecs =
                match ageHeader with
                | Some a ->
                    let okAge, secs = Double.TryParse a
                    if okAge && secs >= 0.0 then secs else 0.0
                | None -> 0.0
            Some(dt.AddSeconds(-ageSecs))

/// Effective timestamp of a stamped reading: prefers `SourceTime` when available,
/// otherwise falls back to `ReceivedAt`.
let effectiveTime (s: Stamped<'T>) : DateTimeOffset =
    s.SourceTime |> Option.defaultValue s.ReceivedAt

/// Age of a stamped reading at `nowUtc`, clamped to non-negative to absorb minor client clock skew.
let ageAt (nowUtc: DateTimeOffset) (s: Stamped<'T>) : TimeSpan =
    let diff = nowUtc - effectiveTime s
    if diff < TimeSpan.Zero then TimeSpan.Zero else diff

/// Evaluate freshness against explicit `agingAfter` and `staleAfter` thresholds.
let evaluate (nowUtc: DateTimeOffset) (agingAfter: TimeSpan) (staleAfter: TimeSpan) (s: Stamped<'T>) : FreshnessState =
    let age = ageAt nowUtc s
    if age >= staleAfter then Stale age
    elif age >= agingAfter then Aging age
    else Fresh

/// Human-readable freshness summary for a labelled source.
let formatNote (label: string) (state: FreshnessState) : string =
    match state with
    | Fresh -> sprintf "%s updated <1m ago" label
    | Aging age ->
        let mins = max 1 (int age.TotalMinutes)
        sprintf "%s updated %dm ago" label mins
    | Stale age ->
        let mins = max 1 (int age.TotalMinutes)
        sprintf "%s stale (%dm ago)" label mins
