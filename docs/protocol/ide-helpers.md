# IDE helpers

How the backend starts an agent in an IDE's integrated terminal. Neither IDE family can be told from outside to run a
command in its terminal (VS Code's CLI only opens folders and files; a JetBrains IDE's only opens projects), so the tray
ships a helper for each, a project of its own with its tests: a VS Code extension (`plugins/vscode`, TypeScript, for
every VS Code build), a JetBrains plugin (`plugins/jetbrains`, Kotlin on the IntelliJ Platform Gradle Plugin) and a
LazyVim plugin (`plugins/nvim`, Lua; Neovim set up with LazyVim only, agents in Snacks terminals). A
helper talks to the backend over JSON-RPC on the backend's local channel, as runners do ([runner.md](runner.md)).
Clients do not speak this; they see the result as a launch method ([types.md](types.md#launchapp)) and its helper's
state. Both helpers carry the version of `IdeHelpers.Version` (2.1.0); an older one counts as outdated, and the Method
page offers to update it.

## The channel

The backend's own channel, the one clients and runners use: JSON-RPC 2.0, one message per line of UTF-8 (`\n`; a `\r`
before it is ignored), requests both ways on one connection.

| System | Endpoint |
|---|---|
| Windows | the named pipe `\\.\pipe\AgentsToolkit-<hex>`: `<hex>` is the first 8 bytes, lower-case hex, of SHA-256 over the UTF-8 of the full path of `<data>\backend` without a trailing separator, upper-cased (`NamedPipeTransport.NameFor`) |
| macOS, Linux | the Unix domain socket `<data>/backend/backend.sock` |

`<data>` is the tray's data folder (`%LOCALAPPDATA%\AgentsToolkit`, `~/Library/Application Support/AgentsToolkit`,
`$XDG_DATA_HOME/AgentsToolkit` or `~/.local/share/AgentsToolkit`); a helper takes `AGENTS_TOOLKIT_DATA` instead when the IDE's
environment has it. The backend runs while the tray does; a helper that finds no backend (or loses it) tries again every
2 s, quietly. A helper's connection does not keep an idle backend alive.

Every VS Code window is a helper of its own (its extension host); a JetBrains IDE is one helper for all its projects;
every Neovim (LazyVim) is one, its `folders` its global working folder, its tabs' (`getcwd(-1, tab)`) and the project
root of each tab's current window (`LazyVim.root.get`).

## Messages

### `ide.attach` (helper → backend, request)

The helper's first message on a connection: who it is and what it has open. Until it is answered the backend sends it
nothing.

```json
{"jsonrpc":"2.0","id":1,"method":"ide.attach","params":{"protocol":1,"app":"vscode","pid":4242,"plugin":"2.1.0","ide":"1.149.1","folders":["C:\\Users\\user\\Projects\\site"],"launches":[]}}
```

| Parameter | Type | Meaning |
|---|---|---|
| `protocol` | integer | this contract's version, now 1 |
| `app` | string | the launch method's code of this IDE ([LaunchApp](types.md#launchapp) `id`: `vscode`, `vscode-insiders`, `vscodium`, `cursor`; a JetBrains product's code mapped as `LaunchAppIds.JetBrains`: `rider`, `idea`, `webstorm`, …, else `jetbrains-<code>`) |
| `pid` | integer | the helper's process (VS Code: its extension host; JetBrains: the IDE) |
| `plugin` | string | the helper's own version |
| `ide` | string | the IDE's version |
| `folders` | string[] | the folders open in it: a VS Code window's workspace folders, a JetBrains IDE's open projects' base paths |
| `launches` | string[] | the launches whose tabs it still runs (after the backend restarted, so it can route focus and close again) |

Result: `{"protocol": 1, "pid": <the backend's process>, "build": "<its build>"}`. A `protocol` it does not speak is
refused with `invalidArgument` (the helper logs it once and tries again only after the IDE restarts).

### `ide.folders` (helper → backend, notification)

`{"folders": [...]}`: the whole list again whenever a folder opens or closes (a window's workspace changed, a project
opened or closed).

### `ide.tabClosed` (helper → backend, notification)

`{"launch": "<id>"}`: the tab of a launch closed (its process ended, or the user closed it). The backend forgets that
the helper runs it.

### `ide.open` (backend → helper, request)

Opens the agent's terminal tab. 30 s to answer.

```json
{"jsonrpc":"2.0","id":3,"method":"ide.open","params":{"launch":"0123456789abcdef0123456789abcdef","folder":"C:\\Users\\user\\Projects\\site","title":"Claude","command":["C:\\Users\\user\\AppData\\Local\\Programs\\AgentsToolkit\\agents-toolkit-cli.exe","run","--cwd","C:\\Users\\user\\Projects\\site","--launch","0123456789abcdef0123456789abcdef"]}}
```

| Parameter | Meaning |
|---|---|
| `launch` | 32 lower-case hex digits: the launch's id, also in `command` (`run --launch`) |
| `folder` | the folder the agent starts in: one of the helper's `folders` |
| `title` | the tab's title |
| `command` | the program (the tray's CLI) and its arguments, run directly (no shell) |

The helper checks that `folder` is open in it (case aside on Windows and macOS) and that `command` is the tray's CLI
(`agents-toolkit-cli` or `agents-toolkit-cli.exe`, an absolute path) with `run`, then opens a terminal tab titled `title` in
the folder's window (VS Code: this window; JetBrains: that project's), in `folder`, running `command`, and shows it. The
tab closes when the process ends, and it is never kept for the IDE's next start (VS Code: a transient terminal; JetBrains:
the classic terminal with a runner that is not persistent, or from 2026.3 the reworked terminal's builder with
`restoreOnProjectReopen(false)`; 2026.1 and 2026.2 cannot keep a reworked tab out of the saved state, so the classic
terminal draws it there). VS Code first asks whether the folder may be trusted when it is not yet (a terminal runs code),
and shows the tab again while a fresh window lays itself out (the welcome page, the trust question), for up to 30 s or
until the user works in another terminal.

Result: `{"opened": true}` once the tab exists (the JetBrains plugin: once its process started, at most 15 s; a
terminal tab there starts its process only when first shown otherwise, which lost a tab when several opened at once),
else `{"opened": false, "reason": "<reason>", "message": "<text>"}`:

| `reason` | Meaning |
|---|---|
| `folderNotOpen` | `folder` is not open in this helper (any more); the backend keeps the launch for another helper or a later `ide.folders` |
| `refused` | `command` is not the tray's CLI with `run`, or `launch` is not an id |
| `failed` | the IDE could not open the terminal; `message` says why |

### `ide.focus` (backend → helper, request)

`{"launch": "<id>"}`: selects that launch's tab and shows the terminal (JetBrains also brings the project's window
forward). Result `{"shown": true}`, or `false` for a launch it does not run. 3 s to answer.

### `ide.close` (backend → helper, request)

`{"launch": "<id>"}`: closes the window that holds that launch's tab (a Stop with the setting `closeWindow`,
[StopAction](types.md#stopaction)). The helper answers `{"closing": true}` first (closing a VS Code window ends its
extension host and the connection with it), or `false` for a launch it does not run, then closes: VS Code disposes the
tab if it is still open (ending its process) and closes its own window (`workbench.action.closeWindow`; unsaved files
are asked about first, and the window may stay); a JetBrains IDE closes that project as File › Close Project does
(`ProjectManager.closeAndDispose`), the tab with it (closing a running terminal tab on its own would ask first), and may
then show its welcome screen; LazyVim closes the agent's Snacks terminal and quits (`:qa`) when no buffer has unsaved
changes,
which closes the terminal window it ran in. Every agent in that window ends with it. VS Code's extension runs the command named in
`AGENTS_TOOLKIT_TEST_CLOSE_COMMAND` instead when VS Code's environment has it (its integration tests). 5 s to answer.

## A launch

1. `launch.launch` on a subscription whose method is an IDE: the backend checks that the IDE has the helper (else
   `helperMissing`), keeps the launch waiting, writes its pass (below), then runs the IDE's own launcher on the folder:
   `Code.exe --new-window <folder>` (Windows, Linux: the build's command), `open -a <bundle> <folder>` (macOS), the
   JetBrains launcher (`bin/<ide>64.exe`, `bin/<ide>`, `Contents/MacOS/<ide>`) `<folder>`. A running IDE opens the
   folder's window or brings it forward; a closed one starts with it. Neovim runs in a terminal: when an attached
   LazyVim has the folder open (a working folder or a project root) the launch goes to it as it is, else the system's terminal (Launch › Terminal on
   Linux) opens a new window running `nvim` in the folder.
2. The backend sends `ide.open` to an attached helper of that `app` whose `folders` hold the folder: at once, or when
   one attaches or reports the folder. The helper that opened it runs the launch from then on (focus and close go to
   it) until its `ide.tabClosed` or its connection closes.
3. A launch no helper opened within 3 minutes (an IDE's first start shows its own screens before its helper runs) is
   dropped, its pass with it, and the backend tells the clients (`launch.helperSilent`): no helper of that IDE attached
   (it is disabled, or a JetBrains IDE was not restarted after the plugin went in), or none had the folder open, or the
   helper refused or failed (logged with its message).

The command carries `run --cwd <folder> --launch <id>`; the runner reports `launch` in its attach. With the launch the
backend writes its pass, `<data>/ide/launches/<id>`, and `run --launch <id>` uses it up before it starts anything:
without it, or with one older than the pick-up time and a minute, the CLI says that the terminal was restored from an
earlier launch and ends with 0, so an IDE that restores an old tab and runs its command again starts no second agent,
and the tab closes. Writing a pass sweeps the stale ones.

An agent on a server comes the same way, with nothing new for the helpers: the command is still the tray's CLI with
`run`, its launch id is the server session's (`run --cwd <folder> --launch <id> --machine <server> [--new --server-cwd
<folder>]`, [runner.md](runner.md#a-servers-session)), and the runner in the IDE's terminal attaches to that session
through ssh. Focus and Stop work as for an agent of this computer.

`sessions.focus` of a session whose runner came from an IDE launch sends `ide.focus` to the helper that runs it; the
backend also runs the IDE's launcher on the folder and asks the runner for the window (its nearest ancestor's window
titled with the folder), which `sessions.focus` returns: the client, which has the user's click, brings it forward
(Windows gives the foreground to no one else). `sessions.stop` with `closeWindow` sends `ide.close` first (up to 5 s),
then the runner ends the agent if it still runs.

## Installing a helper

`launch.installHelper` with an IDE's code:

The packages are built by the plugins' projects (`npm run package` in `plugins/vscode`, `gradlew buildPlugin` in
`plugins/jetbrains`) and travel beside the backend: `plugins/agents-toolkit-launcher.vsix` and
`plugins/agents-toolkit-launcher.zip` (the macOS bundle: `Contents/Resources/plugins`). A build without one cannot install
that plugin and says so.

- VS Code builds: the backend runs the build's `--install-extension <vsix> --force` with the .vsix it carries (Windows:
  the build's executable running its `resources/app/out/cli.js` with `ELECTRON_RUN_AS_NODE=1`, as `code.cmd` does;
  macOS: the bundle's `Contents/Resources/app/bin/<command>`; Linux: the build's command). Open windows load it at once.
  Installed = a folder `agentstoolkit.agents-toolkit-launcher-<version>` in the build's extensions folder that its
  `.obsolete` does not list.
- JetBrains IDEs: the ZIP it carries (top folder `agents-toolkit-launcher/`, its jar in `lib/`) is unpacked beside the old
  plugin, then put in place of `<plugins>/agents-toolkit-launcher/` (a jar the running IDE holds open on Windows fails that
  until the IDE is closed; the old plugin stays), where `<plugins>` is the IDE's plugins folder
  (`%APPDATA%\JetBrains\<dataDirectoryName>\plugins`, `~/Library/Application Support/JetBrains/<dataDirectoryName>/plugins`,
  `~/.local/share/JetBrains/<dataDirectoryName>`; `dataDirectoryName` from the install's `product-info.json`). The IDE
  loads it at its next start. Installed = a jar in `<plugins>/agents-toolkit-launcher/lib/` whose `META-INF/plugin.xml`
  names the plugin, with the backend's version there (the jar's own name carries a version too).
- Neovim (offered as LazyVim, only when Neovim's config folder holds `lazyvim.json` or `<data>/lazy/LazyVim` exists:
  the plugin works in LazyVim only): the plugin's folder it carries (`plugins/agents-toolkit-launcher.nvim`: `plugin/`,
  `lua/`, `loader/`, `doc/`,
  `VERSION`) is copied beside, then put in place of, `<data>/site/pack/agents-toolkit/start/agents-toolkit-launcher/`, where
  `<data>` is Neovim's `stdpath("data")` (`%LOCALAPPDATA%\nvim-data`, else `$XDG_DATA_HOME/nvim` or
  `~/.local/share/nvim`; an `NVIM_APPNAME` is not read), and its `loader/agents-toolkit-launcher.lua` is copied to
  `<data>/site/plugin/agents-toolkit-launcher.lua`. The loader adds the package to `runtimepath` and loads it where a
  plugin manager leaves the package folders out: lazy.nvim (LazyVim) resets `packpath`, but keeps `<data>/site` on
  `runtimepath` and runs its `plugin/` files. Neovim loads it at its next start. Installed = that folder with the
  backend's version in its `VERSION` file and the loader in place (without the loader: outdated, so the Method page
  offers the update).
