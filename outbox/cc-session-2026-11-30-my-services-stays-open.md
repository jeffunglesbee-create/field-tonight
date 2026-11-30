# Session 2026-11-30: `My services` stays open (and keeps focus) after a toggle

**The finding it closes:** recorded in `outbox/cc-session-2026-11-30-pick-watch-follows-services.md` as measured on the code before that change too: after one service is toggled, the `My services` `<details>` in `#panel-watch-free` is closed again and the checkbox is gone from view, because `BroadcastView.render` rewrites the whole mount. Switching on a second service meant reopening the section.

**A second thing the same redraw drops, found by asking what else a full rewrite loses:** keyboard focus. After a toggle `document.activeElement` is the body, so a keyboard user loses their place after every checkbox.

**Reproduced first (real Chromium, render-check section Q, the workaround removed):** after switching Sling on, `details.open` is `false` and the focused `data-service` is `null`; with no reopening, the second toggle cannot be made, which also turned the two later checks red. 58/61.

**Change (`src/BroadcastView.fs`, `render`):** before the mount is cleared, read whether `details.wf-services` has the `open` attribute and which `data-service` checkbox (if any) is the active element inside the mount; after the section is rebuilt, set `open` again and focus the matching checkbox. The redraw is otherwise unchanged. (`HTMLDetailsElement` is not in this Fable binding, so the attribute is read, which the browser keeps in step with the section's state.)

**Verified (commands run):** render-check 61/61 (was 58/61 with the workaround removed). Rule 90: dropping the open restore left `open: false`; dropping the focus restore left `open: true, focus: null`; each turned the same new check red, and each was restored and rebuilt. `dotnet build`: 0 warnings.

**Not verified:** a screen reader announcing the redrawn checkbox (the DOM node is replaced, so an announcement may repeat; not measured); touch devices; the deployed page.
