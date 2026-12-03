module Epoch

open System
open Fable.Core
open Fable.Core.JsInterop
open Fetch

// ── Pure testable epoch guard ───────────────────────────────────────────────
// No browser APIs: used by Suite.fs to prove that interleaved/disposed epochs
// can never commit stale state.

type EpochGuard<'State> =
    { CurrentId: int
      Disposed: Set<int>
      State: 'State }

let createGuard (initial: 'State) : EpochGuard<'State> =
    { CurrentId = 0
      Disposed = Set.empty
      State = initial }

/// Start a new epoch, atomically marking the previous epoch as disposed.
let nextGuard (g: EpochGuard<'State>) : int * EpochGuard<'State> =
    let nextId = g.CurrentId + 1
    let disposed =
        if g.CurrentId > 0 then Set.add g.CurrentId g.Disposed
        else g.Disposed
    nextId, { g with CurrentId = nextId; Disposed = disposed }

/// Dispose a specific epoch id without starting a new one.
let disposeGuard (epochId: int) (g: EpochGuard<'State>) : EpochGuard<'State> =
    { g with Disposed = Set.add epochId g.Disposed }

/// Commit a state transition ONLY if `epochId` is still the active, non-disposed epoch.
let commitGuard (epochId: int) (update: 'State -> 'State) (g: EpochGuard<'State>) : EpochGuard<'State> =
    if epochId = g.CurrentId && not (Set.contains epochId g.Disposed) then
        { g with State = update g.State }
    else
        g

// ── Browser-scoped pull epoch ───────────────────────────────────────────────

[<Emit("new AbortController()")>]
let private newAbortController () : obj = Util.jsNative

[<Emit("$0.abort()")>]
let private abortController (ctrl: obj) : unit = Util.jsNative

[<Emit("AbortSignal.any([$0.signal, AbortSignal.timeout($1)])")>]
let private combinedSignal (ctrl: obj) (ms: int) : AbortSignal = Util.jsNative

[<Emit("($0 && $0.headers && typeof $0.headers.get === 'function') ? ($0.headers.get($1) ?? null) : null")>]
let private rawHeader (res: Response) (name: string) : string = Util.jsNative

let private tryHeader (res: Response) (name: string) : string option =
    let v = rawHeader res name
    if isNull v || String.IsNullOrWhiteSpace v then None else Some v

/// One HTTP text answer with its freshness/revalidation headers preserved.
type HttpText =
    { Body: string
      SourceTime: DateTimeOffset option
      ReceivedAt: DateTimeOffset
      ETag: string option }

/// A fetch that did not produce a body to decode: the status (0 when no response arrived), the same one-line message `fetchText` has always
/// returned, and whatever body the server sent with it (the relay answers a refusal with JSON that says why).
type HttpFailure =
    { Status: int
      Message: string
      Body: string }

/// Outcome of a conditional (`If-None-Match`) fetch.
type ConditionalFetch =
    | Modified of HttpText
    | NotModified of receivedAt: DateTimeOffset
    | FetchFailed of why: string

/// An immutable handle to one navigation / draw lifecycle.
/// Disposing the epoch atomically aborts its `AbortController` and runs every
/// registered cleanup callback (Solid root disposal, timer cleanup, listeners).
type Epoch =
    private
        { Id: int
          Controller: obj
          DisposedRef: bool ref
          Cleanups: ResizeArray<unit -> unit> }

let mutable private nextEpochId = 0

/// Create a fresh active epoch.
let create () : Epoch =
    nextEpochId <- nextEpochId + 1
    { Id = nextEpochId
      Controller = newAbortController ()
      DisposedRef = ref false
      Cleanups = ResizeArray<unit -> unit>() }

/// True once `dispose` has been called on this epoch.
let isDisposed (e: Epoch) : bool = e.DisposedRef.Value

/// Register a cleanup action (e.g. `clearInterval`, `removeEventListener`, Solid root dispose)
/// to run when this epoch is disposed. If the epoch is already disposed, runs immediately.
let onDispose (e: Epoch) (cleanup: unit -> unit) : unit =
    if e.DisposedRef.Value then
        cleanup ()
    else
        e.Cleanups.Add cleanup

/// Atomically abort all in-flight fetches in this epoch and run all registered cleanups.
let dispose (e: Epoch) : unit =
    if not e.DisposedRef.Value then
        e.DisposedRef.Value <- true
        abortController e.Controller
        for i = e.Cleanups.Count - 1 downto 0 do
            e.Cleanups.[i] ()
        e.Cleanups.Clear ()

/// Run `action` ONLY if `e` has not been disposed.
let commit (e: Epoch) (action: unit -> unit) : unit =
    if not e.DisposedRef.Value then action ()

/// Combined `AbortSignal` that aborts when either `e` is disposed or `timeoutMs` elapses.
let signal (e: Epoch) (timeoutMs: int) : AbortSignal =
    combinedSignal e.Controller timeoutMs

/// Like `fetchText`, but a failure keeps the status and the server's body, so a caller can show the server's own reason.
let fetchTextOrFailure (e: Epoch) (timeoutMs: int) (url: string) : JS.Promise<Result<HttpText, HttpFailure>> =
    promise {
        if e.DisposedRef.Value then
            return Error { Status = 0; Message = "epoch disposed"; Body = "" }
        else
            try
                let! res = fetchUnsafe url [ Signal(signal e timeoutMs) ]
                let receivedAt = DateTimeOffset.UtcNow
                if not res.Ok then
                    let! failBody = promise { try return! res.text () with _ -> return "" }
                    return
                        Error
                            { Status = res.Status
                              Message = sprintf "%d %s for URL %s" res.Status res.StatusText url
                              Body = failBody }
                else
                    let! body = res.text ()
                    let sourceTime = Freshness.sourceTimeFromHeaders (tryHeader res "date") (tryHeader res "age")
                    return
                        Ok
                            { Body = body
                              SourceTime = sourceTime
                              ReceivedAt = receivedAt
                              ETag = tryHeader res "etag" }
            with ex ->
                return Error { Status = 0; Message = ex.Message; Body = "" }
    }

/// Fetch text inside `e` with hard deadline `timeoutMs`, returning response headers alongside body.
let fetchText (e: Epoch) (timeoutMs: int) (url: string) : JS.Promise<Result<HttpText, string>> =
    promise {
        let! r = fetchTextOrFailure e timeoutMs url
        return r |> Result.mapError (fun f -> f.Message)
    }

/// Conditional fetch inside `e`: sends `If-None-Match` when an `ETag` is supplied,
/// returning `NotModified` on HTTP 304 so callers can refresh `ReceivedAt` without re-decoding.
let fetchConditional (e: Epoch) (timeoutMs: int) (etag: string option) (url: string) : JS.Promise<ConditionalFetch> =
    promise {
        if e.DisposedRef.Value then
            return FetchFailed "epoch disposed"
        else
            try
                let props : RequestProperties list =
                    match etag with
                    | Some tag when not (String.IsNullOrWhiteSpace tag) ->
                        [ Signal(signal e timeoutMs)
                          requestHeaders [ HttpRequestHeaders.IfNoneMatch tag ] ]
                    | _ -> [ Signal(signal e timeoutMs) ]
                let! res = fetchUnsafe url props
                let receivedAt = DateTimeOffset.UtcNow
                if res.Status = 304 then
                    return NotModified receivedAt
                elif not res.Ok then
                    return FetchFailed(sprintf "%d %s for URL %s" res.Status res.StatusText url)
                else
                    let! body = res.text ()
                    let sourceTime = Freshness.sourceTimeFromHeaders (tryHeader res "date") (tryHeader res "age")
                    return
                        Modified
                            { Body = body
                              SourceTime = sourceTime
                              ReceivedAt = receivedAt
                              ETag = tryHeader res "etag" }
            with ex ->
                return FetchFailed ex.Message
    }
