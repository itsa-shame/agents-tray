# Shared memory

Settings › Agents › Memory: one memory for every subscription and agent (`docs/shared-memory/PLAN.md`). The tray
downloads the store (ai-memory) when shared memory is first turned on and runs it on this computer in
`<data>\memory`: the build in `<data>\memory\<version>\`, the store's data in `<data>\memory\data\`. The switch saves
at once; it is no part of the settings' draft ([06-settings.md](06-settings.md)).

The cases need the internet the first time (about 30 MB from github.com). To repeat the first download, turn shared
memory off and delete `<data>\memory`.

## The page

### MEM-01 · Off at first
`P1` · `safe`

**Needs:** a data folder in which shared memory was never turned on (no `<data>\memory`).

1. Open the settings, **Agents › Memory**.

**Expect:**
- The page is the last under **Agents**, after **Configurations**.
- **Shared memory on this computer** is unticked.
- **State:** `off`; **Version:** the store's version followed by `(downloaded when shared memory is turned on)`;
  **Program:** and **Data folder:** are paths inside `<data>\memory`. No **Address:** line.
- `<data>\memory` does not exist, and no `ai-memory.exe` runs.

### MEM-02 · Turning it on downloads and starts the store; turning it off stops it
`P1` · `config` `net`

1. On **Agents › Memory**, tick **Shared memory on this computer**.
2. Wait for **State:** `running`. Run `Get-Process ai-memory` and
   `Get-Content <data>\memory\data\config.toml | Select-String '^(bind|embedding_provider|backfill_on_start)'`.
3. Untick the switch. Run `Get-Process ai-memory` again.

**Expect:**
- After step 1 the tick shows at once; **State:** reads `downloading, <done> of <size>` with a bar under it, then
  `starting`, then `running`. The settings' **Apply** stays greyed out.
- After step 2: **Version:** is the version alone; **Size:** shows a size; **Address:** is `http://127.0.0.1:<port>`.
  One `ai-memory.exe` runs, its path in `<data>\memory\<version>\`. The configuration has
  `bind = "127.0.0.1:<port>"` with the same port, `embedding_provider = "none"` and `backfill_on_start = false`.
- `<data>\memory\home` exists and is empty; the agents' own settings are as they were (the store wired none).
- After step 3: **State:** `off`, no **Address:**, no `ai-memory.exe` runs; `<data>\memory` and the store's data stay.
- Ticked again, the store runs within seconds, without a download.

### MEM-03 · A download that fails is told and tried again
`P2` · `config` `net`

**Needs:** MEM-01's state, and github.com unreachable (the network off, or blocked for the backend).

1. Tick **Shared memory on this computer** and wait.
2. Bring the network back and press **Try again**.

**Expect:**
- After step 1: **State:** `not running`, in the critical colour; a line under the switch starts with
  `The download failed; what came is kept, and the next try goes on from there.` and ends with the system's own words;
  **Try again** shows. The switch stays ticked.
- After step 2 the line and **Try again** go away, and the store downloads and runs as in MEM-02.

## The subscriptions

### MEM-05 · A connected subscription gets the store's entries, an unticked one loses them
`P1` · `config`

**Needs:** Claude Code and Codex installed (their folders `<home>\.claude` and `<home>\.codex` exist), shared memory
off.

1. Open **Agents › Subscriptions**, choose **Codex**, select its main subscription and press ✎. Press **Cancel**.
2. Open **Agents › Memory**, tick **Shared memory on this computer** and wait for `running`.
3. Run `Select-String ai-memory <home>\.claude.json, <home>\.claude\settings.json, <home>\.codex\config.toml, <home>\.codex\hooks.json -List`.
4. On **Agents › Subscriptions** open Codex's main subscription's sheet (✎), untick **Connect to common memory**
   and press **Save**. Run step 3's command again.
5. On **Agents › Memory**, untick the switch. Run step 3's command again.

**Expect:**
- After step 1 the subscription's sheet shows **Connect to common memory** ticked, and the line under it ends with
  `Shared memory is off on this computer (Agents › Memory): nothing is written until it is turned on.`
- After step 3 all four files are listed: `.claude.json` has the MCP server `ai-memory` (a `stdio` server whose
  command is `<data>\memory\<version>\ai-memory.exe` with `mcp-bridge --data-dir <data>\memory\data`),
  `settings.json` a hook of that program for twelve events, `config.toml` the table `[mcp_servers.ai-memory]`,
  `hooks.json` a hook for eight events. No address and no token is in any of them.
- Whatever these files held before is still there (other MCP servers, other hooks, the status line).
- In step 4 the line under the switch stops mentioning Codex's `/hooks` as soon as it is unticked; nothing is
  written before **Save**. After **Save** the sheet closes and only the two Claude files are listed.
- After step 5 none is listed.
- An agent that is not installed (no folder of its own) gets no folder and no file.

### MEM-04 · The store comes back with the tray
`P2` · `config`

**Needs:** MEM-02 done, shared memory on.

1. Quit the tray (the icon's **Quit**). Run `Get-Process ai-memory`.
2. Start the tray, open **Agents › Memory**.

**Expect:**
- After step 1 no `ai-memory.exe` runs.
- After step 2 the switch is ticked and **State:** reaches `running` on the same address as before.

### MEM-06 · A server's agents use this computer's store
`P2` · `config` `agent`

**Needs:** a server set up and connected (REM-07), with Codex signed in there (REM-12); MEM-02 done on this
computer; a folder kept in step with the server (REM-15).

1. With shared memory off, open **Machines** and select the server. Read **Shared memory**.
2. On **Agents › Memory** tick **Shared memory on this computer**, wait for `running`, go back to **Machines**. Then start
   an agent on the server from the card and tick **Shared memory** in the window that asks (REM-32); leave it running.
3. On the server, as the service user: `ls -l ~/.local/share/AgentsToolkit/memory/data`, `cat ~/.ai-memory.toml`,
   `grep -c ai-memory ~/.codex/config.toml ~/.codex/hooks.json`.
4. Start an agent on the server's Codex subscription in the mapped folder and ask it to call `memory_query` for
   something a session on this computer wrote down. Ask it to write a page.
5. Unplug the network for a minute, then plug it in again. Ask the agent to query again.
6. On **Agents › Memory** untick the switch. Repeat step 3.
7. Tick it again, then remove the machine (**−**, keep the server's data). On this computer run
   `<data>\memory\<version>\ai-memory.exe --data-dir <data>\memory\data api-key list`.

**Expect:**
- Step 1: "not set up" (or "not connected" on a server that had it before).
- Step 2: nothing changes on the server before the agent is started; after it, within a minute or two **Shared memory** reads "connected (store <version>)": the Linux build was sent
  there, and the server got its own key. `<data>\memory\servers.json` names the server with a port and a
  credential id, and no key.
- Step 3: `auth-token` and `auth-header` with mode `-rw-------`, `config.toml` with
  `server_url = "http://127.0.0.1:<port>"`; `~/.ai-memory.toml` has a `[routes.path."<the copy>"]` table whose
  `route_project` is the name this computer's store has for the mapped folder; both Codex files name `ai-memory`.
  The key there starts with `aim_` and is not the token in `<data>\memory\data\auth-token` here.
- Step 4: the query answers with the page from this computer; the page the server's agent wrote shows up under the
  same project here (`<data>\memory\data\wiki\…`), not under a project named after the copy.
- Step 5: while the network is away the agent's tool call answers an error within seconds and the session goes on;
  afterwards **Shared memory** is "connected" again without a click and the query answers.
- Step 6: "not connected"; the three files of step 3 are gone from `…/memory/data`, the routes file is gone, and
  neither Codex file names `ai-memory`. The build in `…/memory/<version>/` stays.
- Step 7: the server's key is not listed any more.
- A server's subscription with **Connect to common memory** unticked there has no entry in its folder at any point.

## Agents' built-in memories

### MEM-07 · Claude Code's notes are imported by project and type
`P2` · `config`

**Needs:** MEM-02 done, shared memory on. Claude Code that has written notes for at least one project
(`<home>\.claude\projects\<project>\memory\*.md` besides `MEMORY.md`), with notes of two types among them.

1. Open **Agents › Memory**. Press **Scan for built-in memories…**.
2. Tick one group and press **Import**.
3. Run `Get-ChildItem -Recurse <data>\memory\data\wiki -Filter *.md | Where-Object FullName -Match 'imported\\claude'`
   and open one of the files.
4. Press **Back**, tick the same group again and press **Import**.
5. Close the sheet. Change the text of one note file of that group, press **Scan for built-in memories…**, tick the
   group and press **Import**.
6. Close the sheet and untick **Shared memory on this computer**.

**Expect:**
- Step 1: a sheet `Agents' built-in memories` opens over the settings with the steps `Find`, `Choose`, `Import`;
  it reads the folders at once and goes on to `Choose`: one check box per agent, project and type, none ticked, each
  reading
  `Claude · <project> · <type> · notes: <n>, new: <n>` with both numbers equal the first time; **Import** is greyed out until
  a box is ticked. The project is the name the store uses for that working folder (the folder's name, or the
  repository's `owner-name` when it has a remote), not Claude Code's folder name with dashes.
- Step 2: the sheet goes to `Import`; while the notes are written a line with a spinner reads `Importing the
  ticked notes…` (an import writes a note at a time: hundreds take minutes); then a line reads
  `Imported: written <n>, unchanged 0.` and the sheet offers **Back** and **Close**. After **Back** the group's row
  shows `new: 0` and is unticked. A note with text outside ASCII (Cyrillic, a dash) has it on its page as it was.
- Step 3: one page per note under the project's `imported\claude\`, named after the note file; it holds the note's
  description and text and ends with `Imported from Claude Code's memory (<type>), written <date>.` The note files
  and `MEMORY.md` under `<home>\.claude\projects` are as they were.
- Step 4: `Imported: written 0, unchanged <n>.`
- Step 5: the row shows `new: 1`; the import writes 1 and leaves the others, and the page has the new text.
- Step 6: the section goes away with the store (an open import's sheet closes with it).
- The rows fill the sheet and scroll inside it however many there are. Words typed
  into the filter (an agent, a project, a type, in any order and letter case) leave the rows that hold them all.
  **Select all** ticks the rows shown and then reads **Clear selection**; `Ticked: <n> of <m>` counts the ticked
  rows the filter hides too, and **Import** takes them all.
- Without any note of any agent, the sheet stays on `Find` with `No built-in memories found on this computer.`
  and **Close**.
- **Cancel**, **Close** and Esc close the sheet; nothing is imported unless **Import** was pressed.

### MEM-09 · Clean all empties the shared memory
`P2` · `config`

**Needs:** MEM-07 done: the store runs and holds imported pages. A session of a connected agent is open.

1. Open **Agents › Memory** and press **Clean all…** under the store's facts. Answer **Cancel**.
2. Press **Clean all…** again and answer **Clean all**.
3. Press **Scan for built-in memories…**.

**Expect:**
- Step 1: a question `Clean the shared memory?` says that every page, session and observation of every agent
  and project goes, also for the servers that use this memory, and that the agents' own files stay. After
  **Cancel** nothing changed.
- Step 2: the state goes through `starting` back to `running`, a line reads `The shared memory is empty.`,
  **Size** drops, `<data>\memory\data\wiki` holds no page and `<data>\memory\imports.json` is gone.
  The address and the port are the ones before. A connected server shows its memory as connected again a
  moment later (it got a new key).
- Step 3: every group reads `new` equal to `notes` again.
- With shared memory off (the store installed), **Clean all…** works the same and the store stays off.

### MEM-08 · Codex's memories and Antigravity's knowledge are imported
`P2` · `config`

**Needs:** MEM-02 done, shared memory on. Codex with its memory feature on (`[features] memories = true` in
`config.toml`) that has generated memories (`<home>\.codex\memories\MEMORY.md`, files in
`rollout_summaries\`), or a made-up folder of that shape; a knowledge item of Antigravity
(`<home>\.gemini\antigravity-cli\knowledge\<topic>\` with `metadata.json` and
`artifacts\*.md`), or a made-up one.

1. Open **Agents › Memory**. Press **Scan for built-in memories…**.
2. Tick Codex's `handbook` and `session` rows and Antigravity's `knowledge` row and press **Import**.
3. Run `Get-ChildItem -Recurse <data>\memory\data\wiki -Filter *.md | Where-Object FullName -Match 'imported'`
   and open the new files.
4. Press **Back** in the sheet.

**Expect:**
- Step 1: rows `Codex · all projects · summary`, `Codex · all projects · handbook`, a row
  `Codex · <project> · session` per working folder the session summaries name, and
  `Antigravity · all projects · knowledge`, each with its counts. `raw_memories.md` is not counted.
- Step 2: a line reads `Imported: written <n>, unchanged 0.`
- Step 3: the handbook is `imported\codex\memory.md` and the knowledge item
  `imported\antigravity\<topic>.md` under the store's `_global` project; a session's summary is under the
  project of its working folder, without its first lines (`thread_id`, `cwd` and the others). Each page ends
  with `Imported from Codex's memory (<type>), written <date>.` or `… Antigravity's memory (knowledge) …`.
  The agents' own files are as they were.
- Step 4: the imported rows show `new: 0`.
- An agent in any project finds a page of `_global` (ask one for a word of the handbook).

### MEM-10 · The browser shows every page, who wrote it and when
`P1` · `config`

**Needs:** MEM-07 done: the store runs and holds imported pages. A connected Claude Code subscription.

1. On **Agents › Memory**, press **Browse the memory…**.
2. Type a part of a word that only one note's text has. Clear the field.
3. Choose **By title**, then turn the order with the arrow. Choose a project, then a type, then an author.
4. In a new session of Claude Code ask it to remember a fact in the shared memory, then to change it. Click the
   browser's window.
5. Open the new page, then its versions one after another.
6. Close the settings; press **Esc** in the browser.
7. Open the browser again; tick **Show the store's upkeep**, then untick it.

**Expect:**
- Step 1: a window **Shared memory** opens beside the settings. Each row has the title, the project and type, and
  `added` or `changed` with the date, the time and the author; the newest change is first. Pressed again, the button
  brings the same window forward.
- Step 2: the list narrows a moment after the last key and shows the text around the match; `1 of <n> pages`.
- Step 3: the order and the list follow each choice at once; the count follows.
- Step 4: without Refresh the new page is on top, its author `Claude · <the subscription's name>`.
- Step 5: **Added** and **Changed** name the author with the date; the versions are listed, and one shows its added
  lines in green and its removed ones in red. **The page now** shows the text again.
- Step 6: the browser stays when the settings close, and Esc closes it.
- Step 7: the box is empty at first. Ticked, the store's reports (one per project, once the store has written
  them) join the list and the count; unticked, they leave both.

### MEM-11 · A page is read as Markdown and edited
`P1` · `config`

**Needs:** MEM-10's window, open on a page an agent wrote (headings, a list, `code`).

1. Look at the page, press **Show the source text**, then **Show as Markdown**.
2. Press **Edit**, change a line, press **Save**.
3. Press **Edit**, change a line and click another page in the list; answer **Cancel**. Press Esc; answer **Drop**.
4. Press **Edit** and change a line. Ask an agent to change the same page, then press **Save**, then **Save over it**.
5. Open the summary of a session that ended, edit and save it. Tick **Show the store's upkeep** and open a
   **Lint report**.

**Expect:**
- Step 1: headings, lists, bold and code have their look, a table's columns line up; the source shows the marks. The
  choice stays for the next page opened. A web link opens in the browser; no other link leads anywhere.
- Step 2: **Save** is grey until the text differs. The page keeps its title, type and tags; **Changed** says
  `<now> · you`, and the versions show the line changed.
- Step 3: `Drop the changes?` both times; after Cancel the edit is still there. The window's close button asks too.
- Step 4: nothing is saved at first: a line says the page was changed meanwhile, the edited text stays. After
  **Save over it** the agent's version is in the list of versions.
- Step 5: while it is edited a line says what becomes of the edit when the session goes on. After **Save** the
  version is yours, and the older versions still name the agent. The report has no **Edit**; a line says why.
