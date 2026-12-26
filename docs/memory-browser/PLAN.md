# The shared memory's browser: every page, with who wrote it and when

The shared memory ([shared-memory/PLAN.md](../shared-memory/PLAN.md)) had no view: Settings › Agents › Memory shows the
store's state and size, never what is in it. This plan adds a window that lists every page of every project, searches
and sorts them, opens a page with its versions, says who added and who changed it, and when, and lets the user edit a page's text.

## Decisions

| # | Decision | Why |
|---|----------|-----|
| B1 | The browser is a window of its own (`memory-browser`), opened by **Browse the memory…** on the Memory page while the store runs. It stays when the settings close. | It is read beside the work, and needs more room than a sheet over the settings. |
| B2 | The backend reads the store over its own read-only JSON API (`/api/v1`): the store is started with `--enable-api`, on the same loopback port and behind the same token. Not its SQLite file. The store's web pages (`--enable-web`) stay off. | The API is documented and answers pages, versions and diffs; the database's layout is the store's own and changes with its version. |
| B3 | Nothing is cached: a list reads every page. | Measured on a store of 417 pages: 130 to 200 ms for the list with the writers, 105 ms for a search. |
| B4 | The search is the backend's own: every word must be somewhere in the title, the text, the project or the path, in any case, also inside a longer word. | The store's search finds whole words only (`wiz` does not find `wizard`) and answers a hundred pages at most. |
| B5 | Filters (project, type, writer) and the order work in the client on the list it has; the search asks the backend. | No round trip for a click. |
| B6 | Who wrote an agent's page is recorded by the tray. An agent's MCP entry runs `agents-tray-cli memory-bridge`, which runs the store's bridge, carries its lines unchanged and, when a write is answered, appends the version's id with the agent, the subscription and (Claude Code) the session to `<data>/memory/writes.jsonl`. | The store keeps no author for what is written with its own token (measured: `author_username` is null, `generated.by` is the store, its hooks keep neither the tool's name nor the page's path, and an admission webhook gets an empty `actor`). |
| B7 | A key per subscription, which would make the store itself keep the author, was weighed and dropped. | A handoff begun with a user's key belongs to that user; and see [Found on the way](#found-on-the-way). |
| B8 | A server's agents keep running the store's bridge themselves: what they write carries the server's key, so the browser names the server, not the subscription. | The record is a file of this computer. |
| B9 | An edit is saved with the store's `memory_write_pages_batch` and the version it was made from. A page changed meanwhile is refused; the edited text stays, and **Save over it** writes it over the newer version, which the history keeps. | It is the one write of the store that names the version it replaces (measured: a stale one is refused with `precondition_failed`, nothing changed). |
| B10 | The page's frontmatter goes back with the text. | Measured: written without it, a page loses its title, kind and tags. |
| B11 | The store's reports are read-only. A session's summary can be edited; while it is, a line says that the store rewrites the page if the session goes on. | The reports are written anew every day. A summary is written anew only when its session goes on, and the edit stays in the page's versions (measured). |
| B13 | Before a summary is edited, who wrote its versions goes into `writes.jsonl`. | The store's tool does not take the page's `session_id` and `agent` (measured: they are gone after the write, and back when the store writes the page itself), and the browser names the summary's writer by them. |
| B14 | The store's reports (`_lint/…`) are listed and counted only while **Show the store's upkeep** is ticked; it is off whenever the window opens. | There is one per project, written anew every day, so together they stood above what the agents wrote. |
| B12 | The text shows as Markdown first, or as written. The tray reads the Markdown itself: headings, lists, quotes, code, tables, links; HTML stays text, and only web links lead anywhere. | No package and no web view for a page of notes; an agent's text is not trusted to run or open anything. |

## Who wrote it

From the surest to the least, per version (`MemoryWriters`):

| What there is | What is shown |
|---|---|
| the version is in `writes.jsonl` | the agent, its subscription, its session; or the user, for an edit in the browser |
| a session's summary (`sessions/<id>.md`) | the agent and session the store names; the subscription whose folder holds the session's file |
| the store's user is a server's | the server |
| `imported/<agent>/…` | the import of that agent's notes |
| `_lint/…` | the store's upkeep |
| none of these | "author not recorded": written before the record was kept, or past it |

## Found on the way

**ai-memory 3.7.5 does not start again once it has a user.** Reproduced on an empty store: `init`, `serve`,
`user add-human`, stop, `serve` ends with `human authentication is enabled but no recoverable root user exists; set
[auth].recovery_token to rebuild root via POST /auth/recovery`. The same steps without `user add-human` start again.
`MemoryKeys.Issue` makes such a user for every server connected to the shared memory, so a store with a server did not
come back after the tray restarted.

Fixed: the tray starts the store with `AI_MEMORY_AUTH__RECOVERY_TOKEN`, 32 random bytes, new at every start and kept
nowhere (`MemoryVariables.ForServer`). Measured with it: the store starts with and without users, the root token and a
server's key are taken, and a call without a token or with a wrong one is still answered 401. A store that already
refused to start comes back too.

## State

Done on Windows, Linux and macOS; the backend's and the CLI's parts are shared. MEM-10 passes on the three systems
with the stand-in store. The dialog that asks about an unsaved edit when the window closes is checked by hand (MEM-11).
