# Changelog

A version is built per OS (tags `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`) and published as one GitHub release,
`vX.Y.Z`, with the three archives; its notes here cover all three, and the release shows its version's section.

## Unreleased

### Agents Tray is now Agents Toolkit

- The app, its programs and the IDE plugins have the new name: `agents-toolkit`, `agents-toolkit-cli`. The icon is new too.
- The installer stops and removes Agents Tray and keeps its autostart. Settings, subscriptions and sign-ins stay: the
  data folder of an existing install is used further under its old name, `AgentsTray`; a new install makes
  `AgentsToolkit`.
- Agents that run during the update go on. The folder of the old program stays while they use it.
- Servers that are set up already keep their user `agents-tray`; press **Update** on Settings › Machines once. New
  servers get the user `agents-toolkit`.
- The IDE plugins are offered as an update on Settings › Launch › Method; the old one is removed with it.
- macOS asks once more for the permission to control Terminal, since it sees a new app.
- Scripts that call `agents-tray-cli` need the new name.

### The tray icon shows what the agents do

- The robot rolls its eyes while an agent works and keeps a neutral face while all are idle.
- **An agent that waits for you** (a question, a permission) makes a surprised face, and a yellow lamp pulses on the left
  antenna. It shows within about three seconds, also while other agents work. The tooltip counts the waiting ones, and
  the session on the card reads **waiting for you**. Claude Code, the Antigravity CLI and Codex's questions are
  recognised; Codex does not tell when it waits for the approval of a command.
- A green lamp says that an agent has finished since you last opened the card.
- With animations turned off in the system the icon stands still.

### Settings: nothing hides below the window

- The MCP server and telemetry have pages of their own: Settings › Agents › **MCP server** and **Telemetry**.
- Launch › Method: what Stop closes is a list over the table.
- Configurations: a list picks the subscription, and the table's radio sets its configuration.
- Tiles: the view is a list, the colours stand over the table. Shared toolkit: conflicts come first, the history last.
- The window opens wider and taller, so the tree shows every page and a table's texts fit their columns; on a small
  screen it stays within the screen.

### Agents work with other agents

- An agent can open a session of another one: any agent, subscription and folder, in the subscription's launch method,
  with a prompt already in its input. You read it, change it and send it. A prompt that did not get into the input is
  offered to copy.
- An agent you allow it can send that prompt too, so the work starts without you in an open terminal. Enter is pressed
  only on a prompt that has stood in the input for three seconds, never on a question the agent asks first.
- An agent can run another one without a terminal and get its answer back. Such a run is on the card among the
  sessions, marked **no terminal**, and **Stop** ends it.
- All of it is off until you make a token on Settings › Agents › MCP server: a name, what an agent with it may do, and the
  subscriptions that have it. The tray writes the token into their settings itself, so different subscriptions can have
  different rights. A deleted token stops working at once.
- With the token its subscriptions can get a skill that tells the agents when to open or run another agent, how to write
  the prompt and what to do when a call is refused. It is ticked in a new token; the app keeps it up to date and removes
  it with the token. A skill of your own named `agents-toolkit` is left alone.
- A token can be copied for another program, alone or as a ready `mcpServers` entry.
- On a connected server too. An agent here can open and run agents there in a folder that has its copy on the server.
  An agent on a server can open and run others on that server only; its sessions wait on the card.

### Servers get only what you give them

- **Changed:** nothing of this computer's goes to a connected server by itself any more. Until 0.13.0 the shared toolkit
  wrote every MCP server into the server's subscriptions with its keys, and the shared memory gave each server a key.
- Starting an agent on a server asks what the server may have: each MCP server on its own, with a word on those that hold
  a key, the skills and rules, the shared memory, opening other agents. The last answer is ticked.
- What you gave is removed from the server when the session it was given for has ended, without a backup that would keep
  the key.
- What is changed on a server does not come into this computer's subscriptions any more.
- After the update the entries an older version left on your servers are removed at the next connection. Backups it made
  there (`~/.local/share/AgentsTray/sync-backups`) and other copies may still hold keys: replace the keys that were on a
  server you do not trust.

### Settings

- The settings database is encrypted, its key kept by the system: Windows for your account, macOS's Keychain, Linux's
  key ring, or a file only you can read where there is none. The first start converts the settings and deletes the
  plain file. After going back to an older version the tray starts with empty settings.
- `agents-toolkit-cli settings-export <file>` writes a plain copy for a look with `sqlite3`.

## 0.13.0 — 2026-12-26

### Shared memory

- **Browse the memory…** on Settings › Agents › Memory opens the shared memory in a window of its own: every
  page of every project with who added and who changed it, and when; a search in titles and texts, filters by project,
  type and author, five orders; a page's text, as Markdown or as written, and what each of its versions changed.
- A page's text can be edited there. A page an agent changed meanwhile is not replaced unasked, and every version stays
  in the page's history. A session's summary can be edited too; if the session goes on, the store writes it anew and the
  edit stays among its versions.
- The buttons of Settings › Agents › Memory stand in one row above the store's facts, in sight without scrolling.
- The store's own reports are listed only while **Show the store's upkeep** is ticked.
- The tray now records which agent and subscription wrote a page: an agent's `ai-memory` entry runs through
  `agents-tray-cli memory-bridge`. Pages written before show "author not recorded", except session summaries and
  imported notes, whose origin is known.
- Fixed: **Clean all…** was refused while any agent had an open session with the shared memory, and did not say why.
- Fixed: with a server connected to the shared memory the store did not start again after the tray restarted.

### Remote agents

- **Delete the copy** deletes a folder's copy on the server only after its synchronization has ended for sure. When it
  has not, the copy is kept and the tray says so: the deletion could have reached the files on this computer.

## 0.12.0 — 2026-12-18

### Shared memory

- Optional, off at first: one memory for every subscription and agent, so what an agent wrote down in one session
  another finds in the next. Settings › Agents › Memory turns it on. The tray then downloads the store
  ([ai-memory](https://github.com/akitaonrails/ai-memory), a pinned version, about 30 MB, checked against its SHA-256)
  and runs it on this computer on a loopback port while the tray runs. The page shows the store's state, version,
  program, data folder with its size and address; a download that fails is told there with **Try again**.
- Each subscription has **Connect to common memory** in its sheet on Settings › Subscriptions, ticked at first
  (this computer's subscriptions). While shared memory is on, the tray keeps the store's MCP server and hooks in a
  connected subscription's folder and takes them out when the box is unticked or shared memory is turned off. The
  entries hold no address and no token; an `ai-memory` entry of your own is left alone. Codex asks to review new
  hooks once (`/hooks`).
- A server's agents use this computer's store: the store's Linux build is sent to the server, the tray's connection
  to it carries a forward between two loopback ports, and the server gets a key of its own, revoked when shared
  memory is turned off or the server is removed. A folder's copy on the server is filed under the same project as
  the local folder. The memory answers only while the server is connected; Settings › Machines shows its state for
  each server.
- **Clean all…** on the same page empties the shared memory after a question: every page, session and
  observation of every agent and project, also for the servers that use it (each gets a new key). The agents' own
  files stay, and what was imported can be imported again.
- The agents' built-in memories can be imported into the shared memory from the same page: Claude Code's notes
  (`projects/<project>/memory/`), the memories Codex generates while its memory feature is on (`memories/`: the
  handbook, the summary, a summary per session) and Antigravity's knowledge items (`knowledge/<topic>/`).
  **Scan for built-in memories…** lists them by agent, project and type with a filter and **Select all**, and the
  ticked groups are written as pages of their project, or for all projects when they are about none. The agents'
  files are not changed, and a note imported before is written again only when it changed.

### Shared toolkit

- Optional, off at first: one set of skills, rules, subagents and MCP servers for every subscription connected to it,
  of Claude Code, Codex and Antigravity, on this computer and on its servers. Settings › Agents › Shared toolkit turns
  it on. The first merge reads every connected folder, lists what differs and waits for one variant of each to be
  chosen, then shows what each folder will get; nothing is written before **Turn on**.
- From then on a change in a connected folder reaches the others within seconds (a server's at the next minute, and
  what changed there while it was away when it connects again), written in each agent's own form: Claude Code's rule
  files become the marked block of Codex's `AGENTS.md`, a server becomes a table of `config.toml`, a subagent a
  Markdown or TOML file. An entry another agent cannot have, or an MCP server whose program belongs to another OS,
  is left out there, and the merge's preview says why.
- An entry changed differently in two folders at once, or a folder that loses many entries at once, waits for a
  choice: the page lists it with **Resolve…**, and a dot follows the page in the settings tree. What a pass replaces
  or removes goes to `sync-backups/toolkit-<time>/` first, kept 30 days.
- Each subscription has its own box on that page, ticked at first; ticking one while the toolkit is on merges its
  folder in a sheet. The Add subscription window has **Connect to shared toolkit**; a connected folder gets the
  toolkit's kinds from the toolkit rather than as a copy of the master's. Turning the toolkit off, or unticking a
  box, leaves every folder as it is. Instructions files (`CLAUDE.md`, `AGENTS.md`, `GEMINI.md`) are not shared.
- A server follows one computer's toolkit: the first that connects it while its toolkit is on, until that computer
  turns it off. The page says when a server follows another computer.
- History: every change of the set is kept 30 days, also after the toolkit is turned off. The page lists the newest
  five with the subscription each came from; **All changes…** opens them all in a sheet with each change's entries
  and the diff of the chosen one. **Restore this version** puts an entry's value back in every connected folder,
  **Undo this change** takes back a whole change except the entries changed again since (and names them), **Only this
  entry** lists one entry's changes. An MCP server's variables and headers show as changed, never their values.
  **Clear history…** starts it again from the present set.

### Claude subscriptions in folders of their own

- A Claude subscription besides the main one has a Claude Code folder of its own (`CLAUDE_CONFIG_DIR` in the app's
  data folder) with a full sign-in: **Add and sign in** runs `claude auth login` there. Unlike a setup token, it works
  with Remote Control, Claude in Chrome and cloud sessions. Its sessions, history and plan are read from its folder,
  and Resume runs there.
- **Setup-token subscriptions are gone.** One added earlier keeps its name, default, tile colour and launch method and
  becomes a folder subscription: its tile reads **Not signed in** until **New agent** on it signs in. The token is
  dropped with its encrypted copy (the settings database is compacted after the upgrade); it stays valid at Anthropic
  until it expires.
- A subscription can have a browser profile (Chrome or Edge), chosen on its sheet and opened from there or from the
  tile's menu (**Open browser**); **New profile** makes one. A Claude subscription with a profile starts Claude Code
  with the browser tools on (`CLAUDE_CODE_ENABLE_CFC=1`); for Codex and Antigravity the profile is only opened.
- Each agent has a **master** subscription, the main one at first. A new subscription's folder copies the ticked items
  from it, and Settings › Subscriptions has **Make master**, **Take from master** and **Give to master**; what a sync
  replaces or removes is copied to `sync-backups` in the data folder first.

### Smaller changes in the look

- Settings: the forms that sat under a table open in a sheet over the settings window, with the steps across the top,
  Back, the step's action and Cancel / Close (Esc closes it), so a page fits the window's first size without
  scrolling. Sheets: the memory import, a launch configuration, a subscription's name, browser profile and memory, the
  sync with the master, Install / Switch version / Uninstall, a server's Update, a folder's own patterns. "+" on
  Subscriptions opens the Add subscription window for the page's agent and machine.
- A sheet grows when dragged by its corner (on macOS by its edges), up to the settings window, and keeps that size
  until the app quits.
- **Apply** no longer shows the old value for a moment before the new one (the default subscription's radio jumped
  back and forth): the page keeps the drafted value until the saved settings arrive.
- The card's subscription details have no remove button: a subscription is removed in Settings › Subscriptions.
- Windows: four tiles fit the card's row without a scroll bar, which shows from the fifth. Removing a subscription
  with a folder, and unmapping a folder, ask with options (keep the folder or the copy; delete it) above **Remove** /
  **Stop** and **Cancel**, instead of a row of long buttons the narrow card cut.

### Refactoring

- The copy of skills, rules and MCP servers between agents gave way to the shared toolkit's engine. The backend's
  protocol is version 5 (`subscriptions.transferPreview` and `subscriptions.transfer` are gone); the settings database
  goes from schema 7 to 12 by itself on the first start.
- The setup-token code is gone with the token's encryption and its key in the Keychain or the Secret Service;
  `secret-tool` is no longer needed on Linux.
- The import of the agents' own memories reads each agent through one interface (`IAgent.OwnMemory`), so a new agent
  only adds its reader.
- `AGENTS.md` keeps only what every change needs; the details moved to `docs/`.

## 0.11.1 — 2026-12-13

### Agents on a server

- What an agent on a server finds in its instructions is shorter: how to install system packages and what `sudo`
  does there, without the lines about the server's account and about the tray, between marker lines that name no
  product. A server gets it with **Update**; the block an earlier version wrote is replaced at the agent's next
  launch.

## 0.11.0 — 2026-12-13

### Adding a subscription

- "+" on the card and the tray menu's **Add subscription ▸** list Claude, Codex and Antigravity, installed or not, and
  open the **Add subscription** window: first the machine — this computer, a server, or a new server, whose setup
  (Add machine's steps) runs in the same window with the agent ticked — then, where the agent is missing, its install
  in a terminal, then the subscription there: Claude's setup token, another Codex or Antigravity folder, or the main
  subscription's sign-in, which the window waits to see. The form that took the card's place is gone.
- The main subscription's sign-in asks for its name in the tray: a Codex or Antigravity subscription signed in on a
  server (or here) no longer has to be called "Main". Left empty, the name it has stays.

### Folders on a server

- Windows and macOS: a server's folders moved from Settings › Machines to a page of their own, **Machines › Folder
  sync**, reached from the server's **Folders on …** link and from a session's conflict mark. Each folder says when
  its files were last synchronized and from which side (this computer, the server, both), and when its branches and
  tags last moved and from which side. On Linux the folders stay under the server on Machines.
- Windows and macOS: **Machines › Mutagen** shows the tray's own Mutagen: its version, whether it is downloaded, its
  program and data folder, whether its daemon runs, and its sessions with what each side counted. Nothing there
  changes Mutagen.

### Agents on a server: packages and sudo

- Agents install the system packages they need after asking you (their own request to leave the sandbox), without a
  root password: the tray's helper on the server installs packages from the server's repositories for them, and each
  agent finds how in its instructions. **Add machine** can also let the agents use `sudo` without a password, for a
  server that serves agents only (off by default). A server set up before gets this with **Add machine** on it again.
- Codex on a server starts in its sandbox and asks before it leaves it, unless its subscription has a configuration.

### Launching and settings

- The agents' telemetry is off by default. The bottom of Settings › Agents › **Configurations** lists what the tray turns
  off at each launch, ticked: Claude Code's usage telemetry (`DISABLE_TELEMETRY`) and error reports
  (`DISABLE_ERROR_REPORTING`), Codex's analytics (`-c analytics.enabled=false`). Unticking one leaves it on. The
  Antigravity CLI keeps this choice with the account, so its page says to use the CLI's `/config`. Agents on a server
  always start with it off.
- **New agent in** (the arrow beside **New agent**) has a search box, and each folder but the default one an eye to
  hide it from the list. Settings › Launch › **Folders** lists those folders in a table: shown or hidden, the folder,
  when an agent last started there; it is searched and sorted by a header's click.
- A launch can be cancelled from the card (✕ beside **New agent**) while its agent is on its way. On a server, during
  the folder's first copy, cancelling also stops that copy and drops the folder's mapping (what was copied stays on the
  server); a terminal opened for the launch starts nothing.
- A launch on a server shows the first copy's progress under its note, with the note's whole text in its tooltip.
- A setup's, update's or clean's output fills the window's height, colours errors, warnings and successes, and has copy
  buttons for the output and the error.
- On macOS **New agent in** opens as a popover of its own (a native menu has no search box); its submenus stay menus.

### Windows

- A sign-in, `claude setup-token` or an install on a server no longer leaves its tab open with "press Enter to restart"
  after it worked: Windows' own ssh crashes as it exits, and the tray now reads the server's exit code from ssh's log.
  The same crash made an agent's tab on a server report a lost connection when the agent ended.

### Agents on a server

- An agent can run on a Debian 12+ or Ubuntu 22.04+ server (x64, arm64) reached over SSH: its CLI, its sign-in and
  every request it makes stay on the server, and this computer shows its session in a terminal and on the card.
  Settings › **Machines** lists this computer and the servers, each with its connection (connecting, connected,
  unreachable with the reason, needs an update).
- **Add machine** sets a server up from its address and a login: root or a user with `sudo`, by password, key file or
  as in your SSH configuration. It shows the server's host key to confirm, lets you pick the key the tray uses from
  then on (or makes a new pair in `~/.ssh`) and the agents to install, checks the server (system, architecture,
  `sudo`, space, a part already there) and installs in steps you can follow, retry or cancel. The password serves this
  setup only and is never stored. Afterwards everything belongs to the account `agents-tray` on the server, which runs
  the agents; a root helper with one `sudoers` rule does updates and cleaning without a password.
- A part left by an older build of this tray is updated in place; one of another install is cleaned first. **Update**
  on the Machines page brings a server to the tray's build; **Clean** removes what the tray installed, with check
  boxes for the sign-ins, transcripts and project copies (all ticked: the account goes too); **Remove** only forgets
  the server. Each archive carries the server part (about 77 MB more per archive).
- A server has its own subscriptions, installs and launch configurations: Subscriptions and Installations have a
  **Machine** select. Signing in runs the agent's own sign-in on the server in a terminal here
  through `ssh -t`; no token or sign-in folder travels between machines. A server's tiles name their machine, fade
  while it cannot be reached and say why on **New agent**.
- **New agent** on a server's tile starts the agent there in a local folder: the first time, a review shows what stays
  on this computer (what git ignores, your own patterns) and asks about CRLF line endings, then copies the folder.
  Files are kept in step both ways by Mutagen (downloaded on the first copy, 102 MB, its SHA-256 pinned; not shipped
  with the tray), branches and tags by git. Changes made on both sides are shown, file by file and branch by branch,
  with "keep this computer's" and "keep the server's"; the tray never merges or deletes them. **Sync now**, the
  patterns and **Stop keeping in step** (keeping or deleting the copy) are beside the folder in the settings (see
  Folders on a server above).
- The session runs in tmux on the server: closing its terminal or losing the connection detaches it (the row says
  so) and **Attach** opens a terminal on it again; **Stop**, Focus, every launch method, Recent and Resume work as for
  a local agent. In Windows Terminal and VTE's terminals (GNOME Terminal, Ptyxis) the session keeps curly and coloured
  underlines; other terminals show that text without them.
- The Add machine form says that a server is for your own agents and that the providers' terms apply there as they do
  on this computer.
- Folder copies are safer: removing a server ends its folders' synchronization even when the tray has not reached it
  since it started, every folder mapped again gets a new copy on the server, and a first copy that takes most of the
  local folder's files away is paused and shown as halted instead of going on. Before, a server removed and set up
  again could empty a local folder it had been keeping in step.

### All systems

- A client learns a server's agents and plan as soon as the server answers, without waiting for its next scan.
- With a server picked, **+** on Settings › Subscriptions for Codex or Antigravity runs the sign-in there until that
  server says the agent is signed in, and **New agent** on such a server's main tile runs the sign-in first (Codex's
  device sign-in through `ssh -t`).

## 0.10.0 — 2026-12-10

### Launch methods

- Agents can start in other terminals and in IDEs. Settings › Launch › Method lists what the computer has: Windows
  Terminal, the console window, WezTerm, Alacritty on Windows; Terminal, iTerm2, Ghostty, WezTerm, kitty, Alacritty on
  macOS; the terminal emulators found on Linux; and on every system VS Code (also Insiders, VSCodium, Cursor), JetBrains
  IDEs (IntelliJ IDEA included) and LazyVim. One method is the default; a subscription can have its own (the page's
  table, or **Launch in ▸** in a tile's menu and the arrow next to **New agent**). Without a choice agents start where
  they did before.
- Each tile shows its launch method's icon in its top-right corner (the app's own icon), and its tooltip names it.
- In VS Code or a JetBrains IDE the agent runs in the IDE's own terminal, in a tab of the folder's window: the tray
  opens the folder in the IDE and a small plugin of the tray (2.1.0) starts the agent there. **Install Plugin** on the
  page installs it: VS Code loads it at once; a JetBrains IDE loads it after a restart, and until then the page shows a
  yellow **Restart needed** sign (an agent launched meanwhile opens once the IDE is back). While a chosen IDE lacks the
  plugin, OK and Apply wait. Clicking the session in the card brings the IDE forward with the agent's tab; **Stop** ends
  it and closes the tab.
- The plugins talk to Agents Tray over a local connection on this computer (nothing over the network). An IDE does not
  start old agents' tabs again at its next start, and several launches that reach a JetBrains IDE at once each get
  their agent. The plugins' pages in the IDEs (VS Code's Details, a JetBrains IDE's Settings › Plugins) say what the
  plugin does and how Agents Tray talks to it.
- **When Stop ends an agent** (Settings › Launch › Method): close its tab, as before, or the whole window that holds
  it: the IDE's window or Windows Terminal's window with all its tabs (Windows Terminal asks first when other tabs are
  open). Other terminals give each agent a window of its own.
- A method that is gone, an IDE without its plugin and an IDE launch the plugin did not pick up within three minutes are
  each told in a message with the way to the Method page.
- **LazyVim** is a launch method too (Neovim set up with LazyVim; a Neovim without it is not offered): the agent
  runs in a Snacks terminal in the bottom panel, the one Ctrl+/ opens, beside the shell terminal there. The tray's
  plugin, which **Install Plugin** copies into Neovim's package folder with a small loader (lazy.nvim leaves package
  folders out), adds a picker of the agents, keys in the AI group (`<leader>a`), the agents' count in the status line,
  and takes the project's root as the folder it has open. A LazyVim that has the folder open takes the agent;
  otherwise a terminal opens with Neovim in the folder. Clicking the session brings the agent's terminal back (also
  after Ctrl+/ hid it), and **Stop** closes it (or quits Neovim when nothing is unsaved).
- **New agent** turns a small ring in place of its **+** until the agent has opened (its runner reached Agents Tray),
  since an IDE can take a while to start; its tooltip says the agent is opening. It stays clickable. The backend tells
  the apps when a launch has come out (`launch.settled`), or gives up on it after a minute (a terminal) or three and a
  half (an IDE).
- A folder reached through a link (macOS's `/tmp` and `/var` are links to `/private/…`) counts as the same folder for
  the IDEs that have it open.

### macOS

- The card's **Default** mark beside the selected subscription's configuration is semibold, so it reads on the
  translucent card (Liquid Glass on macOS 26).

## 0.9.0 — 2026-12-08

### Apps

- Each system has a native app now (see Windows, macOS and Linux below), and all three get their data from a backend,
  `agents-tray-backend`: a process the app starts while it runs and that goes with it.

### Settings storage

- The settings and the subscriptions are kept in one SQLite database, `agents-tray.db` in the data folder, instead of
  `config.json` and `accounts.json`. A save is all or nothing; a database file that is damaged is moved aside
  (`agents-tray.db.corrupt-<time>`) and the settings start over.
- The first start after the update imports `config.json` and `accounts.json` and renames them to `*.imported`: nothing
  to do by hand. To go back to 0.8.0, rename them back.
- Linux: the terminal emulator agents start in is set in Settings → Launch → Terminal (it was `terminalApp` in
  `config.json`); empty, the field names the terminal picked automatically.
- An agent started from the tray starts as fast as before: `agents-tray-cli run` asks the running app for the
  subscription, the chosen install and the configuration. Run by hand while the app is not running, it reads them from
  the database (about 0.3 s longer).
- The app talks to a second start and to the CLI over a named pipe on Windows (open to your user only) and over a
  socket only your user can open on macOS and Linux.

### Card

- Windows: an opened card follows its sessions every 2 s from the start; until now its first update could wait up to
  10 s (a session that started working showed as idle meanwhile).
- Windows: Stop closes the agent's terminal tab; it used to stay open with "[process exited with code 4294967295]". It
  also ends what the agent left running after its parent process ended (a dev server started in the background).
- Windows: clicking a session brings forward its own tab even when several tabs carry the same title (every Claude tab
  is "Claude Code"); the first such tab was selected before. A session started from the tray is found by the
  `agents-tray-cli` that runs it in its tab, which now stays connected to the app while the agent runs.
- macOS: an agent's Terminal window closes once the agent ends normally or is stopped; Terminal's default profile kept
  it with "[Process completed]". A window whose agent failed stays, with its last output.
- macOS and Linux: Stop also ends what the agent left running after its parent process ended.
- macOS: the app's icon shows the robot mark again; it was an empty square with a tiny mark in its corner (Finder,
  Spotlight, the Dock).

### Windows

- The Windows app is a new native client on WinUI 3, published with NativeAOT, in place of the .NET MAUI app. The card,
  its menus and tips, the session history and the settings look and work as before, with the same data folder,
  settings and logs.
- It needs the .NET 10 Runtime (`winget install Microsoft.DotNet.Runtime.10`) instead of the .NET 10 Desktop Runtime:
  the app carries its own code, and the helper and the backend run on .NET.
- Memory at rest is 72 MB (private working set) instead of 128 MB, and 82 MB instead of 136 MB with the card open.

### macOS

- The macOS app is a new native client in Swift (AppKit and SwiftUI) in place of the Mac Catalyst app. The card under
  the menu bar, its menus and tips, the session history and the settings look and work as before, with the same data
  folder, settings and logs.
- Memory at rest is 17 MB instead of 101 MB.

### Linux

- The Linux app is a new native client: Python on the desktop's own GTK 4 and libadwaita, in place of the .NET MAUI
  app on the experimental GTK backend. The card, its menus and tips, the session history and the settings look and
  work as before, and it uses the same data folder, settings and logs, so nothing needs to be set up again.
- New requirements: Python 3.12+, PyGObject 3.50+, GTK 4, libadwaita and pycairo from the distribution (Ubuntu 26.04
  and later; Debian/Ubuntu: `sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1`). The installer
  checks them and, when one is missing, prints the install command for apt, dnf or pacman and stops; nothing is
  installed with pip. The helper and the backend in the archive still need no .NET.
- Memory with the card open is about a third of what it was (91 MB instead of 287 MB on GNOME): the client draws with
  GTK's software renderer unless `GSK_RENDERER` says otherwise, and agents' terminals do not inherit that setting.
- Esc in the card backs out of an open menu (a submenu first) or the add form, then closes the card.
- On GNOME the card no longer shows up in the dock or the window switcher.
- A subscription's tooltip shows under its tile in a card of its own; it lay over the tile's name, which showed through.
- `--screenshots` is not available on Linux yet.

## 0.8.0 — 2026-11-29

### macOS archive (re-released 2026-11-30)

- The release archive holds only `Agents Tray.app`: no `install.sh` and no `agents-tray-cli` beside it any more. Move
  the app into Applications and open it; to update, replace it.
- The app carries its helper inside the bundle and installs it itself: at every start it copies the helper to
  `~/Library/Application Support/AgentsTray/bin` (the same place as before) when it is missing there or older, and
  each time it does (the first start, the first after an update) it points Claude Code's status line at it, and the
  Antigravity CLI's when that is installed. A status line of your own is left alone; `app.log` says what was done.
- The archive's app is signed ad hoc: a download from a browser needs **Open Anyway** once, and macOS may ask about
  Terminal again after an update (README, macOS). Installing from source (`scripts/install-macos.sh`) still signs
  with the local identity and asks about Terminal at install time; it no longer takes `--no-statusline`.

### Linux (first run on a desktop: Ubuntu 26.04, GNOME on Wayland)

- The tray icon appears: the session bus no longer drops the app when the panel reads the icon, and the icon is drawn
  light on GNOME's dark top bar. Its menu works; on GNOME a double click on the icon opens the card.
- `--exit`, the menu's Exit and the installer end the running app (it used to stay, with its bus name and its card).
- Installing again keeps the new install and the previous one (it used to delete the one just installed).
- The card shows its tiles with rings, the selected tile's details, Active sessions and Recent, at its full size, and
  its buttons, tiles, menus and settings take clicks and show hover.
- The desktop entry has the app's icon, also in the dock while the card is open.
- On GNOME the card opens under the tray icon instead of in the middle of the screen: the app runs on X11 (XWayland)
  there, where a window can choose its place; `GDK_BACKEND=wayland` keeps it on Wayland.
- The tray menu starts with "Open card": GNOME's tray opens the menu on a click, so the card was only a double click
  away. The card appears at its place at once, without first showing in the middle of the screen.
- The settings and the session history open in windows of their own in the middle of the screen, sized for them,
  instead of inside the card; Esc, OK and Cancel close them. Both have a frame like GNOME's apps: a header in the
  page's colour and round corners at the bottom too.
- The icons are drawn right: the clock (History, Recent), the cog and the magnifier lost their circles, and the Codex
  mark was a black square.
- The settings window lays every page out the first time it is shown (a page could show its labels piled up at the
  top left, a word per line), and its breadcrumbs no longer overlap or wrap.
- Long labels end in "…" instead of being cut off or wrapping a last word; the agents' marks in the settings and the
  card's icons view are whole, and the colour swatches are round.
- The tray menu's submenus (New agent, New agent in, Language) stay open on GNOME, and the menu no longer mixes up
  its items after it changed.

### macOS (first run on a Mac)

- A click on the menu-bar icon opens the card under the icon, as a panel without window buttons; it hides when you
  click elsewhere, press Esc or click the icon again, and Cmd+W / Cmd+M do nothing.
- The installer puts `Agents Tray.app` into `/Applications` (asking for your password only when that folder is not
  writable for you) and removes the copy an earlier version put into `~/Applications`; `install.sh --uninstall`
  removes the app.
- An update copies the new app next to the installed one and swaps them, so a failed copy or an interrupted install
  leaves the earlier app in place; another app at the same path (a different bundle identifier) is never replaced or
  removed.
- Right after installing, macOS asks whether Agents Tray may control Terminal, instead of at the first "New agent".
  The installer signs the app with a code-signing identity of its own, made once in your login keychain (a password
  dialog the first time), so updates keep that answer; `install.sh --remove-signing-identity` removes it. It shows
  what macOS answered and starts the app again after an update.
- When macOS does not let Agents Tray control Terminal (the question declined or left unanswered), "New agent", a
  sign-in or a version switch says so and where to allow it, instead of doing nothing.
- The settings open in a window of their own, centred on the screen, like on Windows (Esc, Cmd+W or its close button
  close it).
- The session history opens in a window of its own too, centred on the screen, as on Windows and Linux, instead of in
  place of the card.
- After a click on the desktop hid the card ("Click wallpaper to reveal desktop"), it opens under its icon again
  instead of above the menu bar.
- The empty band above the card's title strip is gone, and the card no longer adjusts its height several times a
  second after it opens.
- The Terminal window of an install, an uninstall or a version switch closes after Enter, as it says, instead of
  staying behind as "[Process completed]".

### Installations (all systems)

- Settings › Agents › CLI Control is now called **Installations**.
- An agent that is not installed can be installed from there: pick a method (its own installer, recommended, npm,
  Homebrew on macOS or WinGet on Windows) and "Install…" runs it in a terminal that shows the command first; the page
  picks the new install up by itself. The agent select lists every agent, the missing ones marked "not installed".
- "Uninstall…" removes the install selected in the table, after asking: its package manager's command, or the files of
  the agent's own installer. Settings, sign-ins and sessions stay.
- With no agent installed at all, the card shows neither tiles nor "New agent", only a button to Installations.
- Only installed agents have tiles, Claude too: an agent counts as installed when its program is found. An installed
  Codex or Antigravity shows its main tile before it is signed in; "+" and the tray's "New agent" list installed agents
  only, and "New agent" without a tile starts an installed one when the default agent is missing.

### Helper

- On macOS and Linux, `agents-tray-cli` no longer puts terminal escape sequences (`ESC[?1h ESC=`) in front of what it
  prints, such as the installer's status-line lines.
- `agents-tray-cli install --agent <agent> --method <method>` installs an agent (what "Install…" runs), and
  `agents-tray-cli uninstall --agent <agent> --install <path>` removes an install (what "Uninstall…" runs).

### Card (all systems)

- Under a tray at the top of the screen (macOS's menu bar, GNOME's top bar, a Windows taskbar moved to the top) the
  card opens downward, mirrored: the gear first, next to the tray, "New agent" last and the title strip at the bottom,
  its mark at the right end (on Windows the title strip stays on top). Under a tray at the bottom it stays as it was.
- Windows: paths are cut in the middle, so the folder's own name stays readable (the launch line, the folder menu, the
  settings), instead of at their end.
- Stop ends everything the session started, also a shell command it ran (Windows left those running).
- Linux: a menu's last row no longer turns blank after coming back from a submenu or when a history tab's menu opens
  a second time; `agents-tray --show` starting the app shows the card, with the app's icon in the dock; typing in a
  launch configuration's variable no longer hangs the settings window after it was opened a second time, nor does
  renaming a subscription in the settings; rows added to the configuration editor appear under the others, and a menu's
  last row is drawn at once instead of after the pointer passed over it.
- macOS: opening the history or the settings window again hides the card, as the first time; closing the settings with
  their close button or Cmd+W drops unsaved changes, like Cancel, and the focus goes back to the app you came from.
- The card's menus ("+", the arrow next to "New agent", the view button, a tile's menu, a history tab's) are the app's
  own: at the pointer, inside the card and in its style on every system; submenus open in place with a way back, Esc
  goes back or closes, long lists scroll. On macOS they used to run across the screen as one row of buttons, on Linux
  past the bottom of the screen.
- Long subscription names and configuration names end in "…" instead of running over their neighbours, also in
  Russian. The configuration button reads "No configuration" when none is chosen.
- Docs: manual test plans for Windows, macOS and Linux in `docs/testing/`.

## 0.7.0 — 2026-11-28

### Agent versions (Settings → Agents → CLI Control)

- Finds every install of Claude Code, Codex and the Antigravity CLI the agents' documentation describes (native
  installer, npm, bun, Homebrew, WinGet, apt / dnf / apk, Codex's standalone installer, agy's install script) and
  shows how each was installed, its version and its path; PATH marks the one a terminal runs.
- Choose which install the tray starts.
- Switch an install to another version in a terminal that shows the command first (`claude install`, npm, bun,
  WinGet, Codex's installer). The versions come from the npm registry, Codex's releases and the Antigravity CLI's
  manifest. Antigravity builds are downloaded, checked against their hash and swapped, the replaced binary kept so
  going back needs no download.
- Freeze an agent's updates (Claude Code's `DISABLE_AUTOUPDATER`, Codex's update check and its daemon's updater in every
  Codex folder, `AGY_CLI_DISABLE_AUTO_UPDATE` for agy); a frozen agent that moved on anyway is flagged.

### Launch configurations (Settings → Agents → Configurations)

- Named sets of flags and environment variables per agent, like an IDE's run configurations: the agent's known flags
  with descriptions (or any other), checked before use, and the command line they add.
- Ready-made configurations for every agent (Plan, Accept edits, Auto, Remote Control, read-only sandbox, web
  search…); none is used until you pick it.
- A configuration per subscription: a tile shows a mark when it starts with one, its details name it, and its menu,
  the arrow next to "New agent" and the settings change it. New agents and resumes use it.
- The variables the tray sets itself (the subscription's token, `CODEX_HOME`, agy's `SSH_CONNECTION`, the update freeze)
  are listed, marked as lasting only the session.

### Settings

- "Agents" is a section: Subscriptions, CLI Control, Configurations.
- Long select lists scroll and open where there is room; a select's list can be wider than the select.

### CLI

- `agents-tray-cli switch`, `agents-tray-cli versions`, and `run --config <id>`.

## 0.6.0 — 2026-11-28

### Card

- Cut into sections (launch, subscriptions, active sessions, recent, footer), each with its actions in its header,
  on one spacing scale; every text starts and every button ends on the same lines.
- A subscription tile can be hidden (right-click the tile, the view menu, or Settings → Tiles) and given a colour for
  the disc inside its rings. Hidden tiles leave the card only; "Show hidden tiles" in the view menu brings them back.
- More than four tiles turn pages (dots and arrows under them) instead of scrolling; a page slides in.
- Antigravity's model pools stand side by side in a tile's details, so the details no longer leave a gap.
- Resting the pointer on a session shows its card: full title, subscription and state, context bar, prompts, model,
  when it started or was last active, folder. Finished sessions keep the context they ended with.
- Recent: pin a session (the pin on hover) to keep it on top. The resume button is a bar and a play triangle.

### Session history

- Pages of 30, with page numbers.
- Pin a project's tab (it comes right after "All") or hide a folder (it leaves the history with its sessions): right-
  click a tab, or Settings → Session history.
- A click on a session resumes it.

### Settings

- New pages: Tiles (the view; per subscription whether its tile shows and its colour) and Session history (pinned and
  hidden project folders).

### config.json

- New keys: `tiles`, `history`, `pinnedSessions` (see README.md).

## 0.5.0 — 2026-11-27

- Several Codex subscriptions (a Codex folder each, `CODEX_HOME`) and Antigravity subscriptions (`--gemini_dir`), each
  agent with a default subscription. Adding one offers what to copy from the main folder; removing one asks whether to
  keep or delete its folder.
- Settings laid out like an IDE's: a search, a tree of pages, OK / Cancel / Apply, a table of subscriptions per agent,
  a keymap.
- Subscriptions as square tiles, icons in two rows or a searchable list, chosen in the view menu; reaching four or
  sixteen subscriptions switches the view once.
- The card's scroll bar under the tiles is drawn by the app and stays visible.
