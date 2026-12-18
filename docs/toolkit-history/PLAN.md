# Shared toolkit history: every change of the set kept, shown and undone

The shared toolkit ([shared-toolkit/PLAN.md](../shared-toolkit/PLAN.md)) keeps only the present set:
`<data>/toolkit/state.json` and an `items/<hash>.json` per entry. What a pass replaced or removed in a folder lands in
the pass's backup (`sync-backups/toolkit-<time>/`, K8, 30 days), which nothing shows and nothing restores. This plan
adds a journal of the set: every change of it is a record with the entries' values before and after, the Toolkit page
lists the records and shows what each changed, and an entry's older version can be put back or a whole change undone.

The sync stays as it is, and the history needs no program of its own: no git, no database. The journal is files in
the data folder, written by Core.

Every stage below is done ([State of the stages](#state-of-the-stages)).

## Decisions

### Made by the user (2026-12-18, question menu)


| # | Decision |
|---|----------|
| H0 | The history is a journal of the tray's own, without git. Git as the set's store was weighed and dropped: it would bring a dependency (git is not on every machine), the user's global git settings and `index.lock` into every pass, and its one gain, a remote shared by computers, is not planned. |
| H-U1 | Records are kept **30 days**, as the backups (K8), pruned at the backend's start; **Clear history** empties the journal at once. |
| H-U2 | What can be put back: **an entry's version** (its value after a chosen change) and **a whole change undone** (every entry it touched back to its value before it). The whole set to a point in time is not in this plan. |
| H-U3 | **The history outlives the toolkit being turned off** (K9 forgets the set and the ledger): turning off is a record of its own, and the next enable's first merge is recorded after it. |
| H-U4 | MCP servers' variables and headers (tokens among them) are **masked in the diffs**: the name and "changed", never the value. The journal keeps the values, as the set and the agents' configs already do. |

### Technical, proposed with this plan

| # | Decision | Why |
|---|----------|-----|
| T1 | The journal lives in `<data>/toolkit-history/`, beside the set and outside it: `records/` (a JSON file per change, named by its time and a counter, so the names sort), `values/` (an entry's value as the set stores it, a JSON file named by the hash of its content, written once), `head.json` (each key's value hash at the newest record). | K9 removes `<data>/toolkit` when the toolkit is turned off; H-U3 keeps the history. Values by hash store an entry that did not change once, however many records name it. |
| T2 | A record: id, time (UTC), cause (`started`, `pass`, `merge`, `join`, `resolve`, `restore`, `undo`, `off`), origin (folder id, subscription name and machine at that time), and per entry its key, its change (added, changed, removed) and the hashes of its value before and after. | Core returns values and kinds (AGENTS.md), the clients word them; a subscription renamed or removed later still shows its name of that time. |
| T3 | A record is the difference between `head.json` and the set as saved, written under the pass's lock right after the set: values first, the record next, `head.json` last, each file replaced atomically. A pass that moved only ledger marks writes none. A record lost to a crash is not lost as a change: the next record holds it too. | The record always matches the set, whatever happened between two records. |
| T4 | With the journal empty and a set present (the first start after the update, or after Clear history), a `started` record holds every entry as added. | Every present value can be put back, the first one included. |
| T5 | A restore is a change of the set made by the user: under the pass's lock the older value (or its absence) goes into the set, a `restore` record is written, then an ordinary pass writes every folder with backups (K8). A folder edited since its last pass meets the restored value as an A/B conflict: `KeyOptions` already makes one when a folder's base differs from the set. A removal the user asked for is not held by the mass-removal guard (K5), which watches folders. | The planner needs no new path: a restored value is what a settled conflict already is, a value of the set the folders do not hold yet. |
| T6 | An undo restores each entry of the change whose value is still the one the change left; an entry changed again later is listed and left as it is. | Undoing an old change must not silently drop newer edits. |
| T7 | Diffs are made in the backend: each value is shown as named texts (a skill's files; a rule's body and its settings; an agent's instructions and its settings, then each agent's own text of it; a server's settings, one line per field) and the texts that differ are compared line by line (Myers, written in Core with tests, no package). A binary file shows as "binary, N → M bytes". The clients draw the lines in the theme's colours and hold no diff code. | Three clients in three languages: one diff, made once. An edit of a Claude agent's `model` lives only in its own text, so the own texts are shown too, else that record would show nothing. |
| T8 | A server's own texts (`.claude.json`, `config.toml`, `mcp_config.json` parts) are not shown, as they hold the variables' values: each is a `HiddenNative` text, `••••` and 8 hex of its SHA-256, so a change only there still shows as "<agent>'s own settings changed". Variables and headers show their names and `••••` with 4 hex of the value's SHA-256 (H-U4): a changed value is a changed line, the value never appears. | The page must not put a token on the screen. |
| T9 | `toolkit.history` pages by 50 records with a cursor (a record id) and filters by key. | The journal of a busy set grows by many records a day. |
| T10 | Pruning (H-U1) removes records older than the limit, then the values no record and no `head.json` names. Clear history removes everything and starts again with T4. | The values of a pruned record are not needed by any other. |
| T11 | Servers change nothing: their folders follow this computer's set (K13), and a change that came from a server's folder shows that server and subscription as its origin. | One computer's set, one journal. |

Layout (T1):

```
<data>/toolkit-history/
  head.json                         key → value hash at the newest record
  records/<yyyyMMdd-HHmmss-fff>-<n>.json
  values/<sha256>.json              an entry's value with its own texts, as items/ holds it
```

## What the user sees

- **Settings › Agents › Toolkit**: a **History** part under the counts with the newest five changes: time, cause
  (a subscription's edit with its name and machine, the first merge, a conflict settled, a restore, off or on) and the
  entries with added / changed / removed. **All changes…** opens the history sheet.
- **History sheet** over the settings window (as `docs/settings-sheets`): the changes, newest first, paged; a filter by
  entry name. Selecting a change shows its entries; selecting an entry shows its diff.
- Buttons on a change: **Restore this version** (the selected entry's value after this change) and **Undo this
  change** (T6: lists what it would leave as it is before applying). Both say that every connected folder gets the
  value.
- **Clear history…** with a confirmation.

## Protocol

Added to version 5 without a version change (new methods, `docs/protocol/README.md`).

| Call | What |
|---|---|
| `toolkit.history` (`cursor`, `limit`, `key`) | records: id, time, cause, origin (folder id, subscription name, machine), entries (key, change); the next cursor |
| `toolkit.change` (`id`) | one record with each entry's diff (T7, T8), and for each entry whether it can be restored and whether an undo would take it |
| `toolkit.restore` (`id`, `key`) | the entry's value after change `id` back into the set, then a pass (T5) |
| `toolkit.undo` (`id`) | T6, then a pass; returns the entries left as they are |
| `toolkit.clearHistory` | T10 |
| `toolkit.changed` | sent as now after each pass; the clients reload the History part from it |

## Stages

Windows first with the backend, then the macOS and Linux clients, as the shared toolkit. A commit per finished stage,
local; nothing is pushed until asked.

| Stage | What | Done when |
|---|---|---|
| H1 | Core: the journal (T1–T4), pruning and clearing (T10), off and on (H-U3). | Unit tests: a pass that changed the set makes one record with the right entries and origin; a pass of marks only makes none; a record lost between the set and the journal shows in the next one; an unchanged value is stored once; pruning keeps what newer records name; Cyrillic names and texts, binary skill files. |
| H2 | Core: reading (paging, filter by key), the line diff and the texts of each kind (T7, T8), restore (T5), undo (T6). | Unit tests: the diff on known cases (empty, all new, moved lines, CRLF against LF); masked values; restoring a changed, a removed and an added entry reaches every folder; a folder edited since meets a conflict; an undo leaves an entry changed later. |
| H3 | Backend: the API, the endpoints, `docs/protocol`, the samples and the clients' fixtures. | Backend tests with scratch agent folders: an edit in one folder becomes a record with its origin; a restore through the API reaches the other folders in a pass. |
| H4 | Windows client: the History part, the history sheet with diffs, restore, undo, clear; e2e cases in area 14 (KIT-08…), the Windows manual plan. | WinUI tests; e2e 14 green on the win11 VM; screenshots of the part and the sheet. |
| M | macOS client: the same, ported (Swift). | `swift test`, e2e 14 green on the Mac. |
| L | Linux client: the same, ported (Python, GTK 4). | pytest, pyright, ruff; e2e 14 green on the Ubuntu VM. |
| D | README, AGENTS.md (`<data>/toolkit-history`), `docs/architecture` and `data-flow.md`, `docs/decisions.md` (the Shared toolkit section), CHANGELOG (Unreleased), the three manual plans. | — |

## State of the stages

**H1: done.**

- Domain: `ToolkitHistoryCause`, `ToolkitHistoryChange`. Core `Services/Toolkit/History/`: `ToolkitJournal` (start,
  record, mark, records, value, prune, clear), `JournalValues` (values by the SHA-256 of their text), `RecordJson`
  (records and the head); models `HistoryRecord`, `HistoryEntry`, `FolderLabel`. The set's item JSON moved from
  `ToolkitFiles` into `Helpers/ToolkitItemFile`, which the values share; `ToolkitPlan.RemovedBy` names the folders a
  removal came from.
- `ToolkitSync` takes an optional journal: a `Started` record of the set before the first change of a history (T4),
  a record after the set is saved when the plan changed it, cause given or taken from the pass (merge, resolve,
  pass); `Disable` (an `Off` record, then the set forgotten), `PruneHistory`, `ClearHistory`, `StartHistory`. A
  history that cannot be written is logged; the pass goes on.
- A head behind its records (a write cut off after the record) is brought up from the records at the next load, so
  no change is recorded twice. Record ids stay in order when the clock goes back.
- Tests: 14 on the journal, 8 on passes with it (merge and edit, an agent carried into another kind makes no record,
  a removal's origin, a settled conflict, off and a new merge, a set older than the history, start and clear, a
  history that cannot be written); Core 1343 green.

**H2: done.**

- Domain: `ToolkitTextKind`, `ToolkitDiffLineKind`, `ToolkitDiffLine`, `ToolkitDiffHunk`, `ToolkitTextDiff`; Core
  builds them and the protocol will carry them as they are.
- Core helpers: `LineDiff` (Myers over the part between the common start and end, 3 lines of context, past 1000
  edits the middle removed and added whole), `EntryTexts` (an entry's parts per kind, servers masked by T8; parts
  compared by the SHA-256 of their bytes, so a binary file of the same size still differs), `EntryDiff`.
- `ToolkitSync.History.cs`: `History` (pages by cursor, filter by key), `Change` (each entry's diff, whether it can be
  restored, whether an undo takes it), `Restore` and `Undo` (T5, T6: the values into the set, a `Restore` or `Undo`
  record, then an ordinary pass); `Run`'s body is `RunLocked`, shared with them. An undo of the history's start or of
  turning off is refused; nothing is put back while the toolkit is off.
- Tests: line diff (same lines whatever their endings, all new, all removed, context, a moved line, two hunks and
  one, numbering at the end, past the edit limit, hunks applied give the new text), entry diff (a rule's body, a new
  entry, a server's variable masked with the token nowhere in the lines, binary files by size and by content, line
  endings only), restore and undo over three passes each (back into every folder, a removal restored and undone, a
  folder edited meanwhile meets a conflict, an undo leaves an entry changed again, an addition undone, refusals,
  diffs, pages and the filter); Core 1370 green.

**H3: done.**

- Domain wire types: `ToolkitHistoryPageInfo`, `ToolkitHistoryRecordInfo`, `ToolkitHistoryEntryInfo`,
  `ToolkitHistoryFolder`, `ToolkitChangeInfo`, `ToolkitEntryChangeInfo`, `ToolkitUndoResult`; `ToolkitInfo.LastChange`
  (the newest record's id, so a client reloads the history only when it changed). Four enums registered with the
  protocol's camel-case converters.
- Protocol: the five constants, `IToolkitApi`'s five methods, the C# client's calls (`RemoteToolkitApi`), the JSON
  context. Backend: `ToolkitLabels` (a folder's subscription and server names from the settings), `ToolkitHistoryMap`,
  `ToolkitHost.History.cs` (limit 1–200, keys checked, Core's refusals as `invalidArgument`, a restore or an undo runs
  under the passes' lock and is told as a pass), five endpoints; the host records `Off` when turned off and `Join` when
  a subscription joins, prunes the history and starts it (T4) at its first client; the journal is
  `AppPaths.ToolkitHistoryDir`.
- `docs/protocol`: methods (a History part under Toolkit), types (seven objects, four enums, `lastChange`), README
  (added to 5 without a version change). The macOS and Linux clients' fixtures for the new types come with their
  models in M and L: the methods are new, so clients without them never meet them, and `lastChange` is an optional
  field they leave out.
- Tests: Protocol 39 (a round trip of the history's types), Backend 170 (an edit recorded with its subscription's name
  and a restore reaching both folders, an undo removing an added entry, turning off and clearing, refusals).

**H4: done on Windows.**

- `IToolkitActions` and `AgentActions.Toolkit` carry the five calls. The page's History part
  (`ToolkitViewModel.History.cs`): the newest five changes, read again only when `ToolkitInfo.LastChange` moves (and
  when the language changes), shown also while the toolkit is off; a row opens the sheet at its change; All changes…
  and Clear history…. `ToolkitHistorySheetViewModel`: records with Older changes, the change's entries, the chosen
  entry's diff (`ToolkitHistoryWords.Lines`: headings, `+ ` / `− ` lines in the theme's success and critical brushes,
  `⋯` between hunks, a binary file's sizes, line endings), Restore this version, Only this entry / All entries, what an
  undo puts back and leaves, Undo this change as the sheet's action (`toolkit-undo`); after a restore or an undo the
  same change and entry stay open. `ToolkitClearSheetViewModel` asks before clearing. 43 texts in English and Russian
  ("общий инструментарий", "резервная копия", as the other texts say); `HistoryListWidth` token; `Ui.DiffLine`.
- Found by the e2e run and fixed: an answer for a change that came after another change was chosen replaced it (a
  click while the sheet still opened the newest); answers now carry a ticket and only the last one shows. A refused
  page no longer opens a change that would clear its error. Ids: page rows `toolkit-history-row:<id>`, sheet rows
  `toolkit-change:<id>` (the page stays in the tree under the sheet).
- Screenshots: `--screenshots` shows a made-up history (`DemoToolkitHistory`) on the page and in the sheet.
- Tests: WinUI 491 (11 on the history: reads per newest change, row words and ids, the sheet's first open, diff
  lines, undo text, restore keeping the open change, undo's note, narrowing, more and a refusal, clear, agents' own
  texts, a late answer dropped). e2e area 14 on the win11 VM: KIT-01..07 and KIT-11 in the full run, then
  `history.spec.ts` (KIT-08..12) green after the fixes. The Windows manual plan has KIT-08..12; `ui-ids.md` the new ids.

**M: done.**

- Swift protocol: `ToolkitHistory.swift` (the four enums and seven models, written as C# writes them),
  `ToolkitInfo.lastChange`, `WireTypes`, the five `BackendMethod` names and `ToolkitAPI` calls; fixtures
  `ToolkitHistoryPageInfo.1`, `ToolkitChangeInfo.1`, `ToolkitUndoResult.1`, `lastChange` in `ToolkitInfo.1`.
- Presentation: `ToolkitActions` with the five calls; `ToolkitModel+History.swift` (rows, read per newest change, open
  the sheet, Clear); `ToolkitHistorySheet` and `ToolkitClearSheet` (as the Windows view models, the late answer for a
  change dropped by a ticket from the start); texts in `ToolkitHistoryTexts.swift` (English, Russian) and their
  accessors; words in `Texts+ToolkitHistoryWords.swift`. App: the page's History part, `ToolkitHistorySheetView`
  (the change's view split into small views: one big expression stopped the type checker), the sheet mapping, the
  screenshots' made-up history (`DemoToolkitHistory`) and a `settings-toolkit-history-dark.png` render.
- Checks on the Mac: `swift test` 59 + 246 green (8 new on the history, the new fixtures read and write back), e2e
  `history.spec.ts` (KIT-08..12) green at the first run. The macOS manual plan has KIT-08..12.

**L: done.**

- Python protocol: the four enums, `protocol/models/toolkit_history.py`, `ToolkitInfo.last_change`, the five calls of
  `ToolkitApi`; samples `toolkit_history`, `toolkit_change`, `toolkit_undo` in `tests/fixtures/protocol.json` (the
  macOS fixtures' JSON) and `lastChange` in the full `toolkit` sample.
- Presentation: the five calls in `ToolkitActions`, the shell's actions and `AgentActions`; texts in the string tables
  (copied from the Swift tables) with `ToolkitHistoryTexts` (a `ToolkitTexts` with the history's words);
  `history_rows.py`, `history_sheet.py`, `clear_sheet.py`; the page's History part in `ToolkitViewModel`, which reads
  the history only on the running loop. GTK: the History part of `pages_toolkit.py`, `toolkit_history_sheet.py`, the
  sheets' bodies.
- Checks on the App Sandbox Ubuntu VM: pytest green (12 new on the history, the calls and the samples' round trips),
  pyright 0 errors, ruff check and format clean; e2e `history.spec.ts` (KIT-08..12) 5 passed. The Linux manual plan has
  KIT-08..12.

**D: done.**

- README (the feature's history and a third toolkit screenshot), AGENTS.md (the history in the data folder),
  `docs/architecture/README.md` (a row for the history) and `data-flow.md` (`<data>/toolkit-history/`),
  `docs/decisions.md` (no git, a restore as a change of the set, 30 days and masked values), `docs/traps.md` (the
  engine's button text, the screenshots' reads, a late answer, SwiftUI's type checker), CHANGELOG (Unreleased).

## To settle inside the stages

- A skill's value holds all its files: a skill with large binaries stores them again at every edit of any file. Not
  measured on a real set yet; if such skills are common, a skill's files become values of their own.
- A rename is a removal and an addition (keys are names); the history shows it so. A pair of them in one record could
  read as "renamed" later.
- Long texts in a diff: settled in H2 and H4 as three lines of context around each change and `⋯` between hunks; the
  sheet folds nothing else.

## Limits, by decision

- The history is per computer, as the set: a server follows one computer's set, a second computer has its own.
- The history records the set, not each folder: an edit still in an open conflict becomes a record once settled, and
  edits within one pass's wait (2 s) are one record.
- The journal keeps MCP servers' variables and headers in plain text for its time limit, as the set and the agents'
  configs keep them; only the page masks them.
- The backups (K8) stay: they hold the folders' native files as they were, including what sits beside an entry and is
  not the set's.
