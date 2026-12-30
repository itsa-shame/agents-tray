# Decisions

Why the product and the code are the way they are: each entry is the decision in bold, then the reason. A changed
decision gets its entry rewritten. The remote agents' own decisions are numbered in
[remote-agents/PLAN.md](remote-agents/PLAN.md).

## Clients

- **A native client per OS; the MAUI UI library stays as their reference.** Every MAUI head fought its framework: the
  Windows one was the heaviest process, the experimental GTK backend needed a workaround for nearly every control, and
  Mac Catalyst brought scenes and iPad scaling. The clients port the library's view models, texts and marks
  ([native-clients/PLAN.md](native-clients/PLAN.md)).
- **Windows: WinUI 3 without MAUI, published with NativeAOT.** 72 MB private working set at rest against 128 MB with
  MAUI and the JIT. NativeAOT asks for x:Bind only, source-generated JSON, UI Automation through COM and partial
  classes for whatever reaches WinRT ([traps](traps.md)).
- **macOS: Swift with AppKit and SwiftUI, not Mac Catalyst.** A native panel, menus and windows; 17–18 MB against
  99–101 MB. Cost: the protocol, texts, marks and launch rules are written again in Swift.
- **Linux: Python on GTK 4 + libadwaita through PyGObject.** GTK is the desktop's own toolkit, `Gio.DBus` serves the
  tray, and asyncio runs on GLib's loop. Qt, Tk, wxPython, Toga, Kivy and web views lacked a tray or a placed borderless
  panel, or were heavy. Each module ports a named C# file with its numbers and test cases.
- **Linux: distribution packages only at run time (Python ≥ 3.12, PyGObject ≥ 3.50, GTK 4, libadwaita, pycairo).**
  Nothing to build at install, updates come with the system, no PyPI supply chain; the launcher runs `python3 -E -s`.
  Cost: Ubuntu 26.04 or later (24.04's PyGObject is too old).
- **The protocol is written down in `docs/protocol` and implemented by hand in each client.** The generators cost
  more than the code they wrote: the .NET SDK beside Python and Swift, and breakage whenever C#'s JSON changed. The
  samples' JSON, which C# tests pin and the clients' fixtures copy, and the e2e suite show a mismatch.
- **Platform code behind each client's shell; pure parts in Core, the UI library or plain modules.** Command
  builders, parsers and placement math stay unit-testable on any OS.
- **The tray icon is rasterized in Core** (4×4 supersampling, digits drawn as strokes). The same pixels on Windows and
  Linux (ported) with no graphics stack per platform; the Swift client draws its own template image.
- **One client per user and data folder: a lock file plus a local channel** (a named pipe on Windows with
  `CurrentUserOnly` and `FirstPipeInstance`; a 0600 Unix socket in a 0700 folder). One mechanism with a per-user
  boundary on every OS; `--show` and `--exit` travel over it.
- **The Windows client has its own `Program.Main`**: a second start hands over its message and leaves before any XAML
  loads.
- **Linux: a NON_UNIQUE GApplication with the app's own lock.** GTK's uniqueness hands a second start to whoever owns
  the id on the session bus; the lock is per data folder (each e2e sandbox has its own) and sees the .NET client's lock.
- **Linux: GTK's cairo renderer unless `GSK_RENDERER` is set**, not passed on to the backend. The card needs no GPU:
  91 MB PSS with cairo against 172 MB with the GL renderer.
- **Linux: tile tooltips in the card's own tip layer.** GTK 4 puts a tall widget's tooltip at the pointer, on top of
  the tile's name.
- **Linux on GNOME runs on X11 (XWayland), so the card opens under the tray icon.** Wayland gives a window no
  position and GNOME has no layer-shell. The card sets `USPosition` before it maps and moves once more when Mutter has
  taken it, before its first frame. Only on a GNOME Wayland session with `DISPLAY` and no `GDK_BACKEND` of the user's.
  Cost: softer text on a fractionally scaled screen, X11 focus rules.
- **The Swift test engine speaks the MAUI engine's protocol**, so the e2e specs, page objects and journal drive every
  client unchanged.
- **The UI library uses the MAUI Controls package without `UseMaui`**: it builds without the MAUI workload, so its
  tests run on any runner.

## Storage

- **Domain references nothing; Core builds on it; the database is Persistence's.** One place for the values' rules;
  Core stays free of EF Core and saves through one port (`ISettingsStore`). An entity converts itself
  (`To<Model>()` checks each value with Domain's `ValueChecks`, `From(<model>)` writes it).
- **Settings and subscriptions in SQLite through EF Core 10 with migrations, behind repositories.** One store for the
  backend and the CLI, all-or-nothing saves, a schema that evolves by migrations. Cost: about 5.5 MB plus a native
  SQLite, and EF Core's start in a CLI process (next entries).
- **The settings database is encrypted as a whole, its key in the system's key store.** It holds no sign-in of an agent
  (those are the agents' own files), but a launch configuration's variables may be keys. It protects a copy of the
  file, a backup or a lost disk, not from a program that runs as the user. SQLite3 Multiple Ciphers (MIT) in place of
  the plain SQLite build: the SQLCipher bundle for .NET is deprecated. The key itself is random, so nothing is derived
  at each opening (0.7 ms, as before). The file has a new name, because an older version takes an encrypted file for a
  damaged one and starts over; after a downgrade that version starts with empty settings of its own.
- **The CLI skips EF Core's migration step when `user_version` equals `SchemaVersion`.** An unconditional migrate
  cost about 360 ms on every agent start.
- **`run` asks the running backend for the launch's settings (`launch.settings`)** and reads the database only when
  no backend answers within 1 s or the backend runs without its database. Answered from memory, `run` loads no EF Core:
  about 120 ms against 400 ms. The answer passes the same checks as a database row.
- **No EF Core compiled model.** It saved about 65 ms only where `run` reads the database itself and had to be
  regenerated with every schema change.
- **The 0.8.0 JSON files are imported once and renamed, not deleted.** Renaming them back returns to 0.8.0; a file
  that comes back later is ignored.

## Agents and subscriptions

- **A Claude subscription besides the main one is a folder of its own** (`<data>/claude/<id>` as
  `CLAUDE_CONFIG_DIR`, signed in with `claude auth login`); no setup tokens (schema 8 turned each stored one into a
  folder). A setup token is inference-only: Remote Control, Claude in Chrome and cloud sessions refuse it. Sessions are
  never copied between folders: a transcript belongs to its account.
- **A Codex subscription is a Codex folder (`CODEX_HOME`)**, the main one Codex's own. Codex has no per-process token;
  its login lives in the folder. The card merges every folder's sessions and history.
- **An Antigravity subscription is a folder (`--gemini_dir`) with `SSH_CONNECTION` set.** agy keeps one login per OS
  user in the credential store and keeps it in a file in its folder only when it detects SSH. Cost: undocumented, agy
  sees an SSH session, and the add form states the risk to the Google account. Patching agy or hooking its credential
  calls was ruled out.
- **One master subscription per agent and machine; a new folder copies the ticked items from it, later syncs run by
  hand** after a preview, with a backup of what they replace. No continuous sync: one reference, changed on purpose.
  Skills synced from claude.ai, `skills/.trash` and Codex's `skills/.system` are never copied.
- **Folders start with plain copies, not links.** Codex replaces `config.toml` when it writes it, Windows symlinks
  need Developer Mode, and Codex's SQLite state cannot be shared.
- **Removing a Codex or Antigravity subscription asks whether to keep its folder**, which holds its sign-in and
  history; the same name picks them up again.
- **A Codex session's subscription comes from `CODEX_HOME` in the process's environment.** Folder and start time
  alone mix up two subscriptions working in one folder. The value is never logged.
- **A browser profile per subscription (Chrome or Edge); a Claude subscription with one starts with
  `CLAUDE_CODE_ENABLE_CFC=1`.** Claude in Chrome pairs with the session of the account its extension is signed in to,
  and a profile has one sign-in ([chrome-profiles/PLAN.md](chrome-profiles/PLAN.md)).
- **Limits come from what the agents write: Claude's status line, Codex's rollouts, Antigravity's status-line
  command.** Documented inputs, no tokens read, nothing polled. Antigravity's FAQ forbids wrapping `agy`, so the app
  never runs it in the background. Cost: data only while a session runs on that account.
- **Codex sessions from processes and rollouts, no hooks.** Nothing to configure or approve. A question to the user is a
  call of `request_user_input` without its answer. Cost: a command that waits for an approval looks like one that runs,
  and the status lags a rollout write.
- **"Waiting for you" is what the agent says of itself**: Claude Code's session file (`status` `waiting`, for a question
  and a permission alike; `shell` is a finished turn that left a command in the background), the Antigravity CLI's status
  line, Codex's rollout. Nothing is guessed from silence.
- **The tray icon tells more than a count**: a surprised face and a yellow lamp for a waiting agent, a green lamp for a
  turn that ended unseen. Sessions are scanned every 3 s while an agent works or waits (10 s otherwise), so a question
  shows soon after it was asked; the scan costs the backend about 0.1 s of one core.
- **No Gemini CLI**: enterprise-only since 2026-06-18; personal accounts moved to the Antigravity CLI.
- **An agent counts as installed when its executable is found, and only installed agents get tiles**, so a tile
  always starts something. Their subscriptions stay stored and return with a new install.
- **An installed agent's main tile shows before it is signed in**; the agent asks for its sign-in itself, and "+"
  signs it in.
- **macOS and Linux keep inherited `CLAUDE_CODE_*` variables.** Agents start in a new terminal with a fresh login
  shell, where the profile's settings look the same as inherited ones. Windows drops them ([traps](traps.md)).

## Card and windows

- **Subscriptions are tiles with the limit rings around the agent's mark**: every login's limits at a glance.
- **Three subscription views (tiles, icons, a searchable list), switched once when a limit is crossed**; tiles past
  four turn pages, icons past sixteen scroll, and the block keeps its size. With several subscriptions per agent the
  row outgrew the card; some people want one view whatever the number.
- **Tiles can be hidden and given a background, per subscription.** Not every subscription needs watching, and
  colours tell same-named ones apart. Hiding is the card's only.
- **The card is cut into sections with their actions in the headers, spaced on a golden scale**: one left edge for
  every text, one right edge for every button.
- **The card's order follows the tray's edge**: the gear next to the tray icon, "New agent" at the far end. Windows
  keeps the title strip on top: the window caption takes no clicks there ([traps](traps.md)).
- **The arrow next to "New agent" opens a menu**: picking a folder must not resize the card.
- **Card menus: drawn by the app on Linux, WinUI's MenuFlyout on Windows, AppKit's menus on macOS; the tray menu is
  native everywhere.** GTK's menus grew past the screen, ignored Esc and flattened submenus.
- **Questions are dialogs inside the card or the active settings window** (WinUI ContentDialogs, libadwaita alerts;
  the system's alerts on macOS), so the card stays open while one is up.
- **Default folder: the pinned one, else the last new agent's, else home.** Resumes and sign-ins do not move it.
- **"New agent" starts the selected tile; the settings set the default**, which drives the tray menu, "Resume" and
  the tile selected at start.
- **Settings and history open in windows of their own on every system**: more room, and the history stays open while
  terminals come and go.
- **Settings laid out like an IDE's: pages on the left and a search that marks hits.** Every term must appear in one
  entry, in either language, case and ё/е aside.
- **Subscriptions are managed in Settings › Subscriptions, a table per agent: add, rename, remove, sign in**; the card
  keeps "+" for quick adding, and both open the Add subscription window. Typing never rebuilds the table.
- **A settings form that acts on a row opens in a sheet with steps over the settings window; a page keeps its tables
  and single choices** ([settings-sheets/PLAN.md](settings-sheets/PLAN.md)). Forms under the tables pushed the page
  past the window and needed scrolling to reach; a sheet stays with the settings, cannot fall behind another window,
  and its Cancel takes back what it drafted.
- **No setting under a table that grows.** Each new block put at the end of a page left the window again (Stop's choice
  and the MCP server's boxes on Method, telemetry on Configurations, the conflicts on Shared toolkit), so a test measures
  every page.
- **"Add subscription" is a window for one agent: the machine, the agent's install where it is missing, a new
  server's setup, then the subscription** ([remote-agents/ui.md](remote-agents/ui.md)).
- **Global shortcuts with RegisterHotKey, recorded through a low-level keyboard hook**: recording must see Win+…
  combinations and keep them from the shell wherever the focus is.
- **History in pages of 30; project folders pinned to the front or hidden**, per folder. Hiding is the history's
  only; Recent keeps them.
- **Session rows show a tip of their own; in the history a click on a row resumes it.** A row has room for one line,
  and the platforms' tooltips are plain text. The card keeps a play button: a click there is easy to make by accident.
- **Sessions can be pinned to the top of Recent**, with what resuming needs, so an old session stays one click away.
- **The history search reads every session once per opening and filters in memory**: typing stays instant.
  Antigravity keeps its prompts in internal SQLite, so only its titles are searched.
- **`--screenshots` renders made-up data off-screen** (Windows, macOS): README images without personal data. The
  Linux card is a capture of the client on a backend started with `--demo`.
- **Agent marks: Claude's from Simple Icons (CC0), Codex's and Antigravity's drawn for this project, all simplified
  to absolute `M L C Z` paths.** No third-party licence or notice duty; arcs become cubic curves because XAML parsers
  read compact SVG differently and Direct2D fails on some arcs ([traps](traps.md)).

## Launching and sessions

- **`agents-toolkit-cli run` is the session's runner, attached to the backend while the agent runs.** The process that
  started the agent knows its console, window and process tree. The open connection is the heartbeat; a runner never
  starts or retires a backend.
- **Launch methods: a terminal or an IDE per subscription, else the default, else the system's terminal.** Only apps
  the scan finds are offered, with the system's own icons: no logos in the repository
  ([launch-methods/PLAN.md](launch-methods/PLAN.md)).
- **An IDE runs the agent in its own terminal through a helper of ours** (VS Code extension, JetBrains plugin,
  LazyVim plugin) on the backend's channel ([protocol/ide-helpers.md](protocol/ide-helpers.md)). No IDE can be told
  from outside to run a command in its terminal. The CLI stays the runner, so focus and stop work as in a terminal.
- **The IDE plugins use each family's standard tooling and real tests** (a real VS Code, a headless IntelliJ, the
  plugin verifier): compile-only stubs once hid an API missing in 2024.3. A build without Node or a JDK leaves that
  plugin out with a warning.
- **Saving the settings waits while a chosen IDE lacks the plugin**: a launch there would open the IDE and nothing
  else.
- **Focus in an IDE: the helper shows its tab, the runner names the IDE's window, the client brings it forward.** On
  Windows only the process with the user's last input may take the foreground.
- **Stop on Windows through the runner's job object; `run` then exits 0.** The job holds the agent and everything it
  started, orphans too; Windows Terminal keeps a tab whose program exited non-zero.
- **Stop on macOS and Linux through the runner's process group; on macOS the backend closes Terminal's window of a
  run that ended with 0.** A failed run keeps its window and output.
- **A session without a runner is stopped as its process tree from one snapshot**, after a confirmation, sparing the
  tray. .NET's `Kill(entireProcessTree)` left a shell command running.
- **To find a tab whose title others share, the console takes a unique title for a moment.** Every Claude tab is
  called "✳ Claude Code".
- **Linux terminals run the CLI directly (`run --cwd`)**: no shell quoting.
- **Launch configurations per agent, chosen per subscription, passed as `run --config <id>`.** The CLI reads them from
  the database and checks them again, so no flag travels through wt or osascript quoting.
- **Known flags come from each CLI's `--help`; other flags are allowed; the tray's own flags and shell characters are
  refused.** An npm `.cmd` launcher re-parses the line in cmd.exe.
- **Presets fill an agent's configurations until it has its own**; an emptied list stays empty.
- **The tray's own variables are shown read-only** on the configurations page: a configuration cannot set them.
- **What agents may do with other agents say the user's tokens, one per subscription; the backend checks them at every
  call.** Two boxes for the whole computer gave every agent the same rights. The entry in an agent's settings only names
  the tools, so a deleted token stops at once. A token is no wall between agents of one user, who can read each other's
  files; it says who asks. [The plan](mcp-tokens/PLAN.md).
- **The skill about the tray's server is offered with the token and kept by the tray.** It names tools and limits of the
  running build, so a copy left to itself would go stale. A line in its frontmatter marks it as the tray's; a skill
  without that line is never touched.
- **Enter is typed only for an agent that may send, on a prompt that has stood on the screen for 3 s.** Codex 0.178 put its
  hooks' review over the input 0.4 s after it showed; Enter on its update menu would start an install.

## Installations and versions

- **Every install an agent's documentation describes is found, its version read from the installer's files.** Agents
  get installed several ways at once. Only the Antigravity CLI and unknown binaries are run with `--version`, once per
  file.
- **Version lists come from public feeds when the page opens, cached an hour.** Nothing runs in the background.
- **Install, switch and uninstall run the method's own command in a visible terminal through `agents-toolkit-cli`.**
  Questions, progress and errors stay in sight, and the app asks for no administrator rights. The CLI scans again and
  acts only on an install it finds; an own installer's files are removed only inside home, links but never their
  targets.
- **Antigravity CLI versions are switched by swapping its binary** (winget-pkgs URLs, hash checked, the old binary
  kept). Google publishes no way to pick a version.
- **Freezing updates uses each agent's documented switch**: `DISABLE_AUTOUPDATER` for Claude Code (`autoUpdates:
  false` is ignored by native installs), Codex's update check and its daemon's updater, `AGY_CLI_DISABLE_AUTO_UPDATE`
  also in the user environment.

## Remote agents

- **Protocol 3: whatever belongs to a machine carries a `machineId`, absent for this computer.** The clients talk to
  the local backend only. A call the backend cannot route is refused with `machineUnavailable` before anything runs.
- **Protocol 4: the local backend merges the servers' data into its answers and routes calls to them; settings name a
  subscription by its key (`<machineId>/<id>` on a server).** Ids are unique per machine only. An answer about this
  computer never waits for a server.
- **A server is reached by the system's `ssh` running `agents-toolkit-cli relay`, with the tray's own SSH
  configuration**: a Host entry per server, then `Match all` and an `Include` of `~/.ssh/config`. No port is opened to
  the network, and the relay, terminals and Mutagen share one description; the user's files are never written.
- **A server runs `agents-toolkit-server` (the machine protocol over MachineHost), not the backend in a server mode.**
  One mode per program, and the machine code is the same on both sides.
- **A server's sign-ins and CLI installs run in a terminal here through `ssh -t`, with the server's own command.**
  Its CLIs need a person at a terminal, and an SSH login lacks `~/.local/bin` on PATH.
- **Servers are added, updated and cleaned through the backend's API, each run reporting typed steps.** The clients
  stay free of ssh and word the reasons themselves.
- **The setup password reaches ssh through `SSH_ASKPASS`: the CLI asks the backend by a random reference.** It stays
  off command lines, disks and logs, and is forgotten after the setup or 30 minutes.
- **A server's host key is read through ssh itself, not ssh-keyscan**: the Windows ssh-keyscan gets no key from
  current servers.
- **One root step is one ssh call**: a fixed wrapper checks the script's size and SHA-256 and feeds the password line
  to `sudo -k -S` only. Measured on Debian and Ubuntu with sudo and sudo-rs.
- **Long steps run as detached jobs; a step whose session was lost is tried again up to 3 times.** Windows ssh
  sessions sometimes end early, apt must not stop halfway, and every step is idempotent.
- **The install record names this install and every package it added; a clean purges exactly those.** Nothing the
  installer did not add is removed or downgraded.
- **The server part's archive comes from this computer**, sent over ssh's stdin: no download and no project address
  in the product. Cost: about 77 MB more per package.
- **Servers and folder mappings are stored with the settings but kept off the wire.**
- **Remote screens: Settings › Machines, a Machine select on the existing pages, and windows for setup, clean and a
  folder's review** ([remote-agents/ui.md](remote-agents/ui.md)).

## Shared memory

The plan with every decision and what was measured: [shared-memory/PLAN.md](shared-memory/PLAN.md).

- **The store is ai-memory, a program of its own, on the user's computer.** One binary, Markdown pages in a git
  history with a full-text index in SQLite, hooks and an MCP server for the three agents. It runs without a model:
  the tray's configuration sets no embedding provider and no backfill.
- **Downloaded when shared memory is first turned on, not bundled**: about 30 MB that most installs would never run.
  The version is pinned and the archive checked against its SHA-256, as Mutagen's is.
- **Off at first for the computer, on at first for each subscription.** Turning it on downloads and starts a
  program, so it is asked for; once it is on, a subscription left out would be the surprise.
- **The tray writes the agents' entries with editors of its own, never the store's installers** (`setup` is never
  run). The entries name the store's program and data folder, with no address and no token in an agent's settings;
  an entry of the user's own under the same name is left alone.
- **Every agent reaches the store through its stdio bridge.** The bridge outlives the store: a tool call fails in
  seconds and works again later, where an HTTP entry would leave Claude Code asking for a reconnect.
- **A server reaches the store through a loopback forward on the relay's `ssh`, with a key of its own.** Nothing
  listens on the network; the key is issued per machine and revoked with it, and the store's root token never
  leaves this computer. The store is away while the link is, by design: the hooks queue what they record.
- **A folder's copy on a server is filed under its local folder's project**, through routes in the service user's
  home, so one project has one memory wherever its agent ran.
- **The agents' own memories stay as they are.** Claude Code's notes, Codex's memories and Antigravity's knowledge
  items are imported by hand, by agent, project and type: old notes are a point in time, and importing all of them
  would feed stale facts to every agent.
- **Clean all empties the three folders the store's own `reset` empties (`db`, `wiki`, `raw`), itself.** The command
  refuses while any other process of the store runs, and every open session of a connected agent keeps one, its MCP
  bridge (measured on ai-memory 3.7.5); ending the bridges would leave those sessions without the memory. The store is
  stopped for it; the configuration, the port and the root token stay, and the servers' keys go with the index, so the
  tray forgets their ids and issues new ones. The store's version is pinned: a new one means looking at `reset` again.
  An import that went wrong is undone this way: the import itself never removes a page.
- **One reader's interface for every agent's own memory.** Each agent hands out the reader of its files, so the
  import knows no agent's layout, and an agent that gets a memory of its own later needs only its reader.
- **A note about no project goes to the store's `_global` project.** A page there is found from every project,
  which is what Codex's handbook and a knowledge item are; a session's summary of Codex names its working folder
  and goes to that folder's project.

## Shared toolkit

The plan with every decision: [shared-toolkit/PLAN.md](shared-toolkit/PLAN.md).

- **One set kept in step both ways, after a first merge the user settles.** A copy on demand left every folder
  drifting; once the first merge has a variant chosen for each difference, every later change in a connected folder
  is carried to the others without asking.
- **A conflict is A or B, and nothing of it is written until one is chosen.** The same holds for a folder that loses
  many entries at once: a mistaken delete must not spread to every agent.
- **Each entry is kept in a form no agent owns and written in each agent's own.** An entry one agent will not honour,
  or a stdio MCP server whose program belongs to another OS, is simply not there; it is not converted into something
  else.
- **Off at first for the computer, on at first for each subscription**, as the shared memory. Turning it off or
  unticking a subscription leaves the folders as they are: the user's files are never taken back.
- **Servers take part from the start, each following one computer's toolkit** (the first that links it while its
  toolkit is on, until that toolkit is turned off): two computers with sets of their own would undo each other's
  writes. A look before the toolkit is on (the first merge's preview) writes nothing on a server.
- **Instructions files are not shared, and v1 has no per-entry exclusions.** `CLAUDE.md`, `AGENTS.md` and `GEMINI.md`
  are a subscription's own; everything else of the four kinds is shared or the subscription is left out.
- **The toolkit replaces the copy to another agent and a new folder's sources.** With the folders kept in step, a
  one-time copy had nothing left to do; a master sync and a new folder's copy leave the toolkit's kinds alone in a
  connected folder, so a mirror from an unconnected master cannot remove what the toolkit carries.
- **The history is a journal of the tray's own, without git** ([toolkit-history/PLAN.md](toolkit-history/PLAN.md)).
  Git as the set's store would bring a dependency not every machine has, the user's global git settings and
  `index.lock` into every pass, and its one gain, a remote shared by computers, is not planned. The sync itself never
  was a candidate: one entry has three native forms, an agent's folder cannot be a working tree, and a text merge
  inside JSON or TOML can break a config the A-or-B rule keeps whole.
- **A restore is a change of the set, written by an ordinary pass.** The planner needs no new path, a folder edited
  meanwhile meets the restored value as a conflict, and the backups cover what it replaces. An undo leaves an entry
  changed again later as it is and says so.
- **Records are kept 30 days and outlive turning the toolkit off; an MCP server's values are masked on the page.** The
  journal keeps the values in plain text, as the set and the agents' configs do; the diff shows a variable's name and
  a short hash of its value, and an agent's own text of a server only as a hash.

## Releases and CI

- **Releases are archives on one GitHub release per version**: Windows and Linux with the app and its install script,
  macOS with the app only; no package feed. Installing needs no SDK, clone, package manager or administrator rights.
- **The macOS archive holds only `Agents Toolkit.app`.** The app copies its CLI to `<data>/bin` and writes the status
  lines after a copy, so dragging it into Applications is the whole install. Cost: an ad-hoc signature, so macOS may
  ask about Terminal again after an update.
- **Windows: the client NativeAOT, the CLI and backend framework-dependent (.NET 10 Runtime); Linux and macOS
  self-contained.** Windows installs the runtime with one command; the others have no standard runtime package.
- **Builds only from tags `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`, all into one release `vX.Y.Z`.** A push never
  becomes a release, and a fix for one OS ships alone.
- **CI on GitHub-hosted runners, for tags and manual runs only, a build → package chain per OS, the OSes
  independent; the tests by hand.** The tests run on the developer's machines before a tag.
- **The .NET SDK's folder is cached, NuGet packages are not**: 12 s instead of 65 s; restoring NuGet from the cache
  took as long as downloading.
- **macOS CI on the `xcode-27` image**: its toolchain builds the Swift client.
- **Every package job installs its archive into a scratch home as a smoke test.**
- **Only GitHub's own actions**: the repository's Actions policy refuses any other.
- **CI keeps the newest artifact per platform**: storage is limited in a private repository.
- **Uninstall removes the Startup shortcut only when it points at that install.**

## macOS install from source

- **The app goes into `/Applications`, with sudo only when the folder or an older bundle is not the user's**; the
  script refuses to run as root.
- **The installer asks macOS's Terminal question right away** (`--request-automation`, started through `open`). The
  question otherwise came in the middle of work.
- **The source install signs with a self-signed identity of its own, "Agents Toolkit Local Signing".** TCC keeps the
  Terminal grant per designated requirement; an ad-hoc signature's changes with every build, a certificate's does not.
  Any failure falls back to ad hoc with a warning. Cost: a program running as the user could sign itself with that key.

## Licence

- **PolyForm Noncommercial 1.0.0**: noncommercial use, change and sharing are free; commercial use needs the
  licensor's permission.
