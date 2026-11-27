# field-tonight

What is on tonight, and what is live right now, as one page. A separate website: https://field-tonight.jeffunglesbee.workers.dev

**Status: scaffold.** The page says so; it serves no data yet. The deploy path is built and waits for one secret
(`CLOUDFLARE_API_TOKEN`, see `CLAUDE.md`, "Deploy").

- Stack: F# compiled with Fable (decided 2026-11-27; the measurements are in `outbox/cc-session-2026-11-27-scaffold-and-language.md`).
- Governance: similar to field-laboratory (`CLAUDE.md`).
- Data: the FIELD relay, `field-relay-nba`, pull only.

```
npm run build     # site/ -> public/, stamped with the commit
npm run check     # the scaffold's own checks (self-test, build, properties)
```
