# Shared toolkit

Settings › Agents › Shared toolkit: one set of skills, rules, subagents and MCP servers kept in step across the
subscriptions connected to it (`docs/shared-toolkit/PLAN.md`). The toolkit is off at first; the first time it is turned
on, the connected subscriptions' folders are merged, and an entry that differs between them waits for a choice of one
variant. After that every change in a connected folder reaches the others at the next pass (within seconds of the
change; a server's folders every minute). The switch and the subscriptions' boxes save at once; they are no part of the
settings' draft ([06-settings.md](06-settings.md)).

What the toolkit keeps of each agent:

| Agent | Skills | Rules | Subagents | MCP servers |
|---|---|---|---|---|
| Claude Code | `<folder>\skills\<name>\` | `<folder>\rules\**\*.md` | `<folder>\agents\**\*.md` | `mcpServers` of `.claude.json` |
| Codex | `<folder>\skills\<name>\` | the tray's block in `AGENTS.md` | `<folder>\agents\*.toml` | `[mcp_servers.*]` of `config.toml` |
| Antigravity | `<folder>\config\skills\<name>\` | `<folder>\config\rules\*.md` | `<folder>\config\agents\` | `mcp_config.json` |

A main subscription's `<folder>` is `<home>\.claude`, `<home>\.codex` or `<home>\.gemini`; a subscription with a folder
of its own has it in `<data>\<agent>\<name>`. Instructions files (`CLAUDE.md`, `AGENTS.md` outside the block,
`GEMINI.md`) are not part of the toolkit. Before an entry is replaced or removed, its old files go to
`<data>\sync-backups\toolkit-<date>-<time>\`, kept 30 days.

**Needs for every case:** Claude Code and Codex installed (`<home>\.claude` and `<home>\.codex` exist), each with its
main subscription. Back up both folders and `<home>\.claude.json` first: the cases write into them.

## The page

### KIT-01 · Off at first
`P1` · `safe`

**Needs:** a data folder in which the toolkit was never turned on (no `<data>\toolkit`).

1. Open the settings, **Agents › Shared toolkit**.

**Expect:**
- The page is under **Agents**, after **Memory**.
- **Share skills, rules, agents and MCP servers** is unticked; no **In the toolkit** and **Last checked** lines.
- **Connected subscriptions** lists every subscription of this computer and of each server as `<name> (<agent>)`, a
  server's with ` · <server>` after it, each ticked.
- `<data>\toolkit` does not exist; the agents' folders are as they were.

### KIT-02 · Turning it on merges the folders after a choice for each difference
`P1` · `system`

**Needs:** KIT-01's state, and in the folders:
- `<home>\.claude\skills\review\SKILL.md` and `<home>\.codex\skills\review\SKILL.md`, both with the frontmatter `name:
  review` and `description: Review a change`, but different text under it;
- `<home>\.claude\skills\notes\SKILL.md` (Claude only);
- in `<home>\.claude.json`, `"mcpServers": { "files": { "type": "stdio", "command": "npx", "args": ["-y",
  "server-files"] } }`.

1. On **Agents › Shared toolkit**, tick the switch.
2. In the sheet, on **Conflicts**, choose **From Main (Claude)** under **skill review**; press **Next**.
3. Read **Changes**, then press **Turn on**.
4. Open `<home>\.codex\skills\review\SKILL.md`, `<home>\.codex\config.toml` and `Get-ChildItem <home>\.codex\skills`.

**Expect:**
- After step 1 a sheet opens over the settings window, titled **Turn on the shared toolkit**, with the steps
  **Conflicts** and **Changes**. **skill review** lists **From Main (Claude)** and **From Main (Codex)**; the text of
  the chosen one shows under them. **Next** is greyed out until a variant is chosen.
- **Changes** names `Main (Codex)` with `replaced · skill review`, `added · skill notes` and `added · MCP server files`.
  Main (Claude) is not named: nothing changes there.
- After step 3 the sheet closes; the switch is ticked; **In the toolkit** reads `skills: 2 · rules: 0 · agents: 0 · MCP
  servers: 1`; **Last checked** shows a time.
- After step 4 Codex's `review` holds Claude's text, `notes` is there, and `config.toml` has the table
  `[mcp_servers.files]` with `command = "npx"`. `<data>\sync-backups\toolkit-*\local-codex\` holds the old `review`.
- **Cancel** in step 2 or 3 instead closes the sheet and leaves the switch unticked and the folders as they were.

## Keeping in step

### KIT-03 · A change in one folder reaches the others
`P1` · `system`

**Needs:** KIT-02's state.

1. Make `<home>\.codex\skills\tests\SKILL.md` (frontmatter `name: tests`, `description: Write tests`). Wait 10 s.
2. Change the text of `<home>\.claude\skills\notes\SKILL.md`. Wait 10 s.
3. Delete `<home>\.codex\skills\notes`. Wait 10 s.

**Expect:**
- After step 1 `<home>\.claude\skills\tests\SKILL.md` exists with the same text; **In the toolkit** counts 3 skills.
- After step 2 Codex's `notes` holds the new text.
- After step 3 `<home>\.claude\skills\notes` is gone, and its last text is in `<data>\sync-backups\toolkit-*\`.
- **Last checked** moves on after each step; no conflict shows.

### KIT-04 · A conflict after the merge waits for a choice
`P2` · `system`

**Needs:** KIT-02's state.

1. Within a second, change the text of `<home>\.claude\skills\review\SKILL.md` and, differently, of
   `<home>\.codex\skills\review\SKILL.md`. Wait 10 s.
2. Press **Resolve…**, choose **From Main (Codex)**, press **Apply**.

**Expect:**
- After step 1 **Conflicts** shows `skill review` with **Resolve…**; a dot follows **Shared toolkit** in the settings
  tree (and **Agents** while that section is closed). Both files keep their own text.
- In step 2 the sheet has no steps; **Apply** is greyed out until the choice.
- After step 2 both files hold Codex's text; **Conflicts** and the dot go away.

### KIT-05 · A subscription taken off and connected again
`P2` · `system`

**Needs:** KIT-02's state.

1. On **Agents › Shared toolkit**, untick **Main (Codex)**.
2. Make `<home>\.claude\skills\late\SKILL.md`. Wait 10 s.
3. Tick **Main (Codex)** again. In the sheet press **Next**, read **Changes**, press **Connect**.

**Expect:**
- After step 1 the box is unticked at once; `<home>\.codex` keeps every entry it had.
- After step 2 `<home>\.codex\skills\late` does not exist.
- In step 3 the sheet is titled **Connect Main (Codex)**; **Conflicts** reads `Nothing differs: every entry has one
  value.`; **Changes** has `added · skill late`. After **Connect** the box is ticked and
  `<home>\.codex\skills\late\SKILL.md` exists.

### KIT-06 · Turning it off leaves every folder as it is
`P2` · `system`

**Needs:** KIT-02's state.

1. On **Agents › Shared toolkit**, untick the switch.
2. Make `<home>\.claude\skills\after\SKILL.md`. Wait 10 s.

**Expect:**
- After step 1 the switch is unticked at once, without a question; the **In the toolkit** and **Last checked** lines go
  away.
- Both folders keep every entry they had; after step 2 `<home>\.codex\skills\after` does not exist.
- Ticked again, the sheet of KIT-02 opens again.

## A new subscription

### KIT-07 · The Add subscription window connects a new folder
`P2` · `system` `account`

**Needs:** KIT-02's state.

1. On the card click "+", choose **Claude**, press **Next** with this computer chosen.
2. On the folder form, read what is offered for copying from the master. Untick **Connect to shared toolkit**, read the
   list again, and tick the box again.
3. Name it `Team` and press **Add**; finish or skip the rest.

**Expect:**
- In step 2 **Connect to shared toolkit** shows, ticked; with the toolkit off it does not show.
- While it is ticked, `skills`, `rules`, `agents` and the MCP servers are not offered for copying (the toolkit brings
  them); unticked, the master's `skills` is offered again.
- After step 3 `<data>\claude\team\skills` gets `review` and `notes` from the toolkit within seconds, and **Agents ›
  Shared toolkit** lists **Team (Claude)**, ticked. Added with the box unticked instead, the folder gets only what was
  ticked for copying, and the page shows it unticked.

## The history

Every change of the toolkit's set is kept 30 days in `<data>\toolkit-history\` (`docs/toolkit-history/PLAN.md`): an
edit, addition or removal carried from a folder, the first merge, a subscription joining, a settled conflict, a version
put back, an undo, and turning the toolkit off. The page's **History** shows the newest five; **All changes…** opens
them all in a sheet, with each change's entries and the chosen entry's diff.

### KIT-08 · Every change is listed, newest first, with its diff
`P2` · `system`

**Needs:** KIT-01's state, and `<home>\.claude\skills\review\SKILL.md` with the line `Review the diff.`.

1. Open **Agents › Shared toolkit** and read **History**. Turn the toolkit on (KIT-02).
2. Change the line to `Review the diff twice.`. Wait 10 s.
3. Press **All changes…**. Press **Only this entry**, then **All entries**.

**Expect:**
- In step 1 **History** reads `No changes recorded yet.`; after the merge it lists `First merge · from Main (Claude)`
  with `skill review — added` under it.
- After step 2 the newest row reads `Changed in a subscription · from Main (Claude)` with `skill review — changed`
  under it, above the merge.
- In step 3 the sheet opens the newest change: `skill review — changed` chosen, the diff headed `SKILL.md — changed`
  with `− Review the diff.` in red and `+ Review the diff twice.` in green, and `Undo puts back: skill review` under
  it. **Only this entry** shows `Changes of skill review` over the two changes of the skill; **All entries** lists
  every change again.
- Choosing another change or entry moves the highlight; no row flashes. A change of more entries than fit (a first
  merge of many) scrolls its own list, and the diff stays in view under it.

### KIT-09 · A version put back reaches every folder
`P2` · `system`

**Needs:** KIT-08's state after step 2.

1. In **All changes…** choose `First merge`, then press **Restore this version**.

**Expect:**
- The diff of `First merge` shows the skill's lines with `+`.
- After step 1 `Restored in every connected folder.` shows; `<home>\.claude\skills\review\SKILL.md` and
  `<home>\.codex\skills\review\SKILL.md` read `Review the diff.` again; the replaced text is in
  `<data>\sync-backups\toolkit-*\`; the newest change is `Version restored`, and `First merge` stays chosen.

### KIT-10 · An undo leaves what changed again
`P2` · `system`

**Needs:** the toolkit on, with the skills `review` and `notes` in both folders.

1. Within a second, change the text of `<home>\.claude\skills\review\SKILL.md` and of
   `<home>\.claude\skills\notes\SKILL.md`. Wait 10 s.
2. Change `<home>\.codex\skills\review\SKILL.md` again. Wait 10 s.
3. In **All changes…** choose the change of step 1 and read the lines under the diff. Press **Undo this change**.

**Expect:**
- In step 3 the change lists `skill notes — changed` and `skill review — changed`; under the diff: `Undo puts back:
  skill notes` and `Changed again later, left as it is: skill review`.
- After **Undo this change**: `Undone. Left as they are: skill review`; both folders hold `notes` as it was before
  step 1 and `review` as step 2 left it; the newest change is `Change undone`.

### KIT-11 · An MCP server's variables never show their values
`P2` · `system`

**Needs:** the toolkit on, with a stdio MCP server `files` in `mcpServers` of `<home>\.claude.json` whose `env` has
`API_KEY` set to a token.

1. Change the token in `<home>\.claude.json`. Wait 10 s.
2. In **All changes…** read the newest change's diff.

**Expect:**
- The change is `MCP server files — changed`. Under `settings — changed` the old and the new line of `API_KEY` show
  `••••` and four characters each; no token appears anywhere in the sheet.
- `Claude's own settings (values hidden) — changed` shows only `••••` and eight characters on each side.

### KIT-12 · Turning off keeps the history; clearing it empties the list
`P3` · `system`

**Needs:** the toolkit on with a history.

1. Untick the switch. Read **History**, then open **All changes…** and choose `First merge`. Close the sheet.
2. Press **Clear history…**, read the sheet, press **Clear history**.

**Expect:**
- After step 1 the newest row reads `Toolkit turned off`; in the sheet **Restore this version** and **Undo this change**
  are greyed out.
- In step 2 the sheet says that every recorded change is forgotten and that the folders and their backups stay. After
  it **History** reads `No changes recorded yet.` and `<data>\toolkit-history\` holds no records. With the toolkit on,
  clearing leaves one change instead: `History started`.
