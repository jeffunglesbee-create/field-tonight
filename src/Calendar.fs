module Calendar

open System
open Browser
open Desk

// RFC 5545 (.ics) calendar export for individual games.
//
// Pure generator (`toIcsEvent`) + client-side Blob download (`downloadEvent`).
// Refuses games with no parsed kickoff time (`StartTime = None`) rather than
// fabricating a start time.

/// Sport-appropriate calendar block duration in minutes.
let durationMinutes (sport: Sport) : int =
    if (sportMeta sport).IsSoccer then 120
    else
        match sport with
        | Sport.NFL | Sport.CFB | Sport.CFL | Sport.UFL -> 210
        | Sport.MLB -> 180
        | Sport.NBA | Sport.WNBA | Sport.NHL | Sport.AFL | Sport.AFLW -> 150
        | _ -> 150

/// RFC 5545 TEXT escaping (`\`, `;`, `,`, and newlines).
let escapeIcsText (raw: string) : string =
    raw
        .Replace("\\", "\\\\")
        .Replace(";", "\\;")
        .Replace(",", "\\,")
        .Replace("\r\n", "\\n")
        .Replace("\n", "\\n")
        .Replace("\r", "\\n")

/// RFC 5545 75-character line folding with CRLF + single-space continuation.
let foldLine (line: string) : string =
    if line.Length <= 75 then line
    else
        let sb = Text.StringBuilder()
        sb.Append(line.Substring(0, 75)) |> ignore
        let mutable pos = 75
        while pos < line.Length do
            let len = min 74 (line.Length - pos)
            sb.Append("\r\n ").Append(line.Substring(pos, len)) |> ignore
            pos <- pos + len
        sb.ToString()

let private fmtUtc (dt: DateTimeOffset) : string =
    let u = dt.ToUniversalTime()
    sprintf "%04d%02d%02dT%02d%02d%02dZ" u.Year u.Month u.Day u.Hour u.Minute u.Second

let private slugify (raw: string) : string =
    raw
    |> Seq.map (fun c -> if Char.IsLetterOrDigit c then Char.ToLowerInvariant c else '-')
    |> Seq.toArray
    |> String
    |> fun s ->
        let parts = s.Split([| '-' |], StringSplitOptions.RemoveEmptyEntries)
        String.concat "-" parts

let fileName (g: Game) : string =
    let baseSlug = slugify (matchupText g.Sport g.Home g.Away)
    sprintf "field-%s.ics" (if baseSlug = "" then "game" else baseSlug)

/// The VEVENT lines for one game, or None when the game has no parsed `StartTime`
/// (never an invented kickoff). `toIcsEvent` wraps one of these; `toIcsSlate` wraps many.
let private veventLines (userServices: Set<Broadcast.Service>) (g: Game) : string list option =
    match g.StartTime with
    | None -> None
    | Some start ->
        let finish = start.AddMinutes(float (durationMinutes g.Sport))
        let summary = matchupText g.Sport g.Home g.Away
        let target = Broadcast.resolveGame userServices g
        let descParts =
            [ yield sprintf "Sport: %s" (sportMeta g.Sport).Label
              if target.Label <> "" then
                  yield sprintf "Watch: %s%s" (if target.IsFreeOTA then "Free OTA — " else "") target.Label
              match target.Url with
              | Some url -> yield sprintf "Link: %s" url
              | None -> () ]
        let uid = sprintf "%s@field-tonight" (slugify g.Id)
        Some
            [ yield "BEGIN:VEVENT"
              yield sprintf "UID:%s" uid
              yield sprintf "DTSTAMP:%s" (fmtUtc start)
              yield sprintf "DTSTART:%s" (fmtUtc start)
              yield sprintf "DTEND:%s" (fmtUtc finish)
              yield sprintf "SUMMARY:%s" (escapeIcsText summary)
              match g.Venue with
              | Some v when v.Trim() <> "" -> yield sprintf "LOCATION:%s" (escapeIcsText (v.Trim()))
              | _ -> ()
              yield sprintf "DESCRIPTION:%s" (escapeIcsText (String.concat "\n" descParts))
              yield "END:VEVENT" ]

let private wrapCalendar (events: string list) : string =
    [ yield "BEGIN:VCALENDAR"
      yield "VERSION:2.0"
      yield "PRODID:-//FIELD Tonight//EN"
      yield "CALSCALE:GREGORIAN"
      yield! events
      yield "END:VCALENDAR" ]
    |> List.map foldLine
    |> String.concat "\r\n"
    |> fun body -> body + "\r\n"

let toIcsEvent (userServices: Set<Broadcast.Service>) (g: Game) : string option =
    veventLines userServices g |> Option.map wrapCalendar

/// ONE calendar file holding every game that has a kickoff (a pinned slate). Games with no parsed start time are left out, and counted: the caller says how many, so a file that is
/// shorter than the list is never a surprise. None when no game has a kickoff.
let toIcsSlate (userServices: Set<Broadcast.Service>) (games: Game list) : (string * int * int) option =
    let events = games |> List.choose (veventLines userServices)
    if events.IsEmpty then None
    else Some(wrapCalendar (List.concat events), List.length events, List.length games - List.length events)

let slateFileName = "field-my-slate.ics"

[<Fable.Core.Emit("""(() => {
  const blob = new Blob([$0], { type: 'text/calendar;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = $1;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
})()""")>]
let private triggerDownloadJs (_content: string) (_filename: string) : unit = Fable.Core.Util.jsNative

/// Download the pinned slate as one file. Returns (events written, games left out for want of a kickoff); (0, n) when there is nothing to write.
let downloadSlate (userServices: Set<Broadcast.Service>) (games: Game list) : int * int =
    match toIcsSlate userServices games with
    | Some(body, written, skipped) ->
        triggerDownloadJs body slateFileName
        (written, skipped)
    | None -> (0, List.length games)

let downloadEvent (userServices: Set<Broadcast.Service>) (g: Game) : unit =
    match toIcsEvent userServices g with
    | Some body -> triggerDownloadJs body (fileName g)
    | None -> ()
