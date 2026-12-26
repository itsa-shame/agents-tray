# Agents tray

A tray icon for coding agents — Claude Code, OpenAI Codex CLI and Google Antigravity CLI — on Windows, macOS and
Linux: start agents, watch every subscription's limits and every running session. A native app on each system
(WinUI 3 on Windows, Swift on macOS, GTK 4 and libadwaita on Linux) over one .NET backend.

> [!WARNING]
> **A fully vibe-coded product.** Every line of code, every script and this README were written by
> AI coding agents under a human's direction; no person has reviewed the code line by line. Use it at
> your own risk: it comes without any warranty (see [License](#license)).

<table>
  <tr><th>Windows</th><th>macOS</th><th>Linux (GNOME)</th></tr>
  <tr>
    <td><img src="docs/screenshots/card-dark.png" alt="The card on Windows" width="260"></td>
    <td><img src="docs/screenshots/macos-card-dark.png" alt="The card on macOS" width="260"></td>
    <td><img src="docs/screenshots/linux-card-dark.png" alt="The card on Linux" width="260"></td>
  </tr>
</table>

## What it does

- **New agent** opens a terminal with Claude Code, Codex or Antigravity on the subscription you picked, in the
  default, the last or a chosen folder, with that subscription's launch configuration (flags, model, variables).
- **Launch methods**: the agent starts in the terminal you choose (Windows Terminal, the console, WezTerm, iTerm2,
  Ghostty, kitty, any Linux emulator…) or in the integrated terminal of VS Code, a JetBrains IDE or LazyVim (through a small
  plugin the tray installs) — one default, and per subscription if you like; each tile shows its method's icon.
- **Subscriptions**: a tile per Claude, Codex and Antigravity account, whose rings fill with its 5-hour and weekly
  limits. Several accounts of one agent work side by side, each chosen per process: no credential files are swapped.
  "+" on the card asks for the agent and the machine (this computer, a server, or a new server set up on the way),
  installs the agent there if it is missing, then gives the subscription a folder of its own (with what to copy from
  the agent's master: skills and rules ticked) and runs its sign-in. Settings › Subscriptions marks each agent's master
  and syncs a subscription with it either way, after showing what changes.
- **Shared memory** (optional): one memory for every subscription and agent, so what an agent wrote down in one
  session another finds in the next. Settings › Agents › Memory turns it on: the tray downloads the store
  ([ai-memory](https://github.com/akitaonrails/ai-memory), about 30 MB, checked against a pinned SHA-256) and runs it
  on this computer, on a loopback port. Each subscription has **Connect to common memory**, ticked at first; the same
  page imports the agents' own memory (Claude Code's notes, Codex's memories, Antigravity's knowledge items) by
  agent, project and type. **Browse the memory…** opens every page with who added or changed it and when,
  with a search and sorting; a page can be edited there.
- **Shared toolkit** (optional): one set of skills, rules, subagents and MCP servers for every subscription connected
  to it, of any agent and on any machine. Settings › Agents › Shared toolkit turns it on: the first merge lists what
  differs between the folders and waits for one variant of each to be chosen; from then on a change in a connected
  folder reaches the others within seconds, written in each agent's own form (Claude Code's rules become a block of
  Codex's `AGENTS.md`, and so on). An entry changed differently in two folders at once, or a folder that loses many
  entries at once, waits on that page for a choice. Each subscription has its own box there; what a pass replaces or
  removes is backed up first. Instructions files (`CLAUDE.md`, `AGENTS.md`, `GEMINI.md`) are not shared. The page
  keeps a history of the set's changes for 30 days: each change with the subscription it came from and the diff of
  every entry it touched; **Restore this version** puts an entry's older value back in every folder, **Undo this
  change** takes a whole change back. An MCP server's variables and headers show as changed, never their values.
- **Active sessions**: every running session of every agent, also the ones started by hand, with its title, state
  (working, idle, waiting for approval) and context fill. A click brings its terminal tab forward; Stop ends it with
  everything it started.
- **History**: every finished session, searched by title, folder or prompt, a tab per project folder; a click
  resumes it.
- **Installations**: every install of each agent, which one the tray starts, switching versions, freezing updates.
- **Agents on a server**: an agent can run on a Debian or Ubuntu server reached over SSH, with its own sign-in there,
  while the card shows its session and a local folder is kept in step with its copy on the server
  ([below](#agents-on-a-server)).
- The icon counts the running sessions. Limits and state come from what the agents already write or report: the app
  sends no requests of its own.

<img src="docs/screenshots/history-dark.png" alt="The session history with a tab per project folder" width="720">

<details>
<summary>More screenshots</summary>

<img src="docs/screenshots/card-light.png" alt="The card on Windows in light mode" width="260">
<img src="docs/screenshots/macos-card-light.png" alt="The card on macOS in light mode" width="260">
<img src="docs/screenshots/linux-card-light.png" alt="The card on Linux in light mode" width="260">
<img src="docs/screenshots/card-ru.png" alt="The card in Russian" width="300">
<img src="docs/screenshots/add-subscription-dark.png" alt="Adding a subscription: the machine it is for" width="480">
<img src="docs/screenshots/settings-dark.png" alt="Settings: subscriptions" width="720">
<img src="docs/screenshots/settings-tiles-dark.png" alt="Settings: tiles" width="720">
<img src="docs/screenshots/settings-versions-dark.png" alt="Settings: an agent's installations" width="720">
<img src="docs/screenshots/settings-configurations-dark.png" alt="Settings: launch configurations" width="720">
<img src="docs/screenshots/settings-configuration-sheet-dark.png" alt="Settings: a launch configuration in its sheet, on its flags" width="720">
<img src="docs/screenshots/settings-method-dark.png" alt="Settings: launch methods, terminals and IDEs" width="720">
<img src="docs/screenshots/settings-toolkit-dark.png" alt="Settings: the shared toolkit with a conflict waiting for a choice" width="720">
<img src="docs/screenshots/settings-toolkit-sheet-dark.png" alt="Settings: a toolkit conflict in its sheet, a variant chosen" width="720">
<img src="docs/screenshots/settings-toolkit-history-dark.png" alt="Settings: the toolkit's history, a change open with its diff" width="720">
<img src="docs/screenshots/tray-icons.png" alt="Tray icon states at 16, 24 and 32 px on light and dark panels" width="480">

</details>

<sub>Screenshots use made-up data. Claude, Codex and Antigravity are trademarks of their owners and only name the
agent they belong to. The Claude mark comes from Simple Icons (CC0); the Codex and Antigravity marks are drawn for
this project.</sub>

## Agents on a server

The agent's CLI, its sign-in and every request it makes stay on the server; this computer runs the terminal you see
it in and the tray. Its session lives in tmux there, so closing the terminal, a lost connection or a sleeping laptop
only detaches it.

<img src="docs/screenshots/remote-machines-dark.png" alt="Settings › Machines with a server selected" width="480">
<img src="docs/screenshots/remote-card-dark.png" alt="A server's subscription and session on the card" width="260">

**The server** runs Debian 12+ or Ubuntu 22.04+ on x64 or arm64, with 2 GiB free under `/home`, and you can log in to
it over SSH as root or as a user with `sudo`. Setting it up installs `tmux`, `git`, `bubblewrap`, `ca-certificates`,
`curl`, `procps` and `libssl3` (and `sudo` when it is missing), creates the account `agents-tray` that owns
everything and runs the agents, and adds a root helper with one `sudoers` rule for updates and cleaning. The server
part (the tray's backend and CLI for Linux) travels inside the tray's own archive, about 77 MB of each. Nothing on
the server listens on the network; this computer needs OpenSSH's client (built into Windows 10/11 and macOS).

**Adding one**: Settings › Machines › **+**. Type the address, port and login, with a password, a key file, or "as in
my SSH configuration"; confirm the server's host key; choose the key the tray will use from now on (one of
`~/.ssh/*.pub`, or a new pair it makes there) and the agents to install; **Check**, then **Set up**. The password is
used for this setup only and is never stored; after it, every connection is the account `agents-tray` with your key.
Update appears when the server part is of another build than the tray; Clean removes what the tray installed, with
check boxes for the sign-ins, transcripts and project copies; Remove only makes the tray forget the server.

<img src="docs/screenshots/remote-add-check-dark.png" alt="Add machine: what the check found on the server" width="480">

**Signing in** happens on the server, with each agent's own sign-in, in a terminal here through `ssh -t`: "+" on the
card with the server chosen as the machine, **+** on Settings › Subscriptions with the server picked in **Machine**, or
**New agent** on the server's tile of an agent not
signed in there yet (`claude auth login`, `codex login --device-auth`; Antigravity asks on its first start). A server has its own subscriptions; the tray copies no token or sign-in folder between
machines. The server is for your own agents: the providers' terms, including who may use an account and from where,
apply there as they do on this computer.

**Folders**: **New agent** on a server's tile starts in a local folder. The first time, a review shows what stays on
this computer (what git ignores, and your own patterns) and how line endings are handled, then the folder is copied to
`~/projects/` of the server account. From then on files go both ways, well under a second on a local network
(Mutagen, downloaded on the first copy, 102 MB, checked against its pinned SHA-256), and branches and tags go by git;
the index, stashes and worktrees stay on each side. A file or branch changed on both sides is shown on the card and
in Settings › Machines › Folder sync (on Linux, under the server in Settings › Machines) with "keep this computer's"
and "keep the server's"; the tray never merges. On Windows and macOS that page also says when a folder's files and its
git history last moved and from which side, and Settings › Machines › Mutagen shows the tool's version, daemon and
sessions.

**Shared memory**: with it turned on here, a server's agents use this computer's store too. The Linux build of the
store goes to the server, the connection the tray keeps to it carries a forward from a loopback port there to the store
here, and the server gets a key of its own, revoked when shared memory is turned off or the server is removed. A
folder's copy is filed under the same project as the local folder. The memory answers only while the server is
connected; Settings › Machines shows how it stands for each server.

**Shared toolkit**: a server's connected subscriptions take part while the server is connected, and what changed there
meanwhile arrives with the next connection. A server follows one computer's toolkit: the first one that connects it
while its toolkit is on, until that computer turns the toolkit off; the Shared toolkit page says when a server follows
another computer. An MCP server whose program belongs to another OS is not written there.

**Limits**: the agent on the server cannot reach this computer's other MCP servers, browser, clipboard images or the
ports of a dev server it starts. A `Host` alias of your `~/.ssh/config` is not resolved as the address: type the server's host
name or IP address (your configuration's options for it still apply). In Windows Terminal and GNOME's terminals
Shift+Enter sends the prompt inside the session's tmux; a new line is Ctrl+J (or `\` before Enter).

**macOS Terminal**: the session takes the mouse, so Terminal's own selection does not work while mouse reporting is
on. ⌘R (View › Allow Mouse Reporting) switches it off: a drag then selects and ⌘C copies; ⌘R again gives the mouse
back to the agent (the wheel too). Option-drag does not select, and nothing reaches the Mac's clipboard from the
session by itself (Terminal has no OSC 52). A new line in a prompt is Ctrl+J (or `\` before Enter): Shift+Enter
sends the prompt, and Option+Enter adds no line (with "Use Option as Meta key" off it arrives as Enter, with it on it
sends nothing). With that setting off, Terminal's default, Option+f and Option+b type `ƒ` and `∫` and Option+Backspace
is a plain Backspace; with it on, Option+letter reaches the agent as an Alt key.

More in the wiki: [Remote agents](../../wiki/Remote-agents).

## Install

Download the archive for your system from **Releases** and check it against its `.sha256` file.

| Archive | System | Needs |
|---|---|---|
| `agents-tray-<version>-win-x64.zip` | Windows 10/11, x64 | the [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (`winget install Microsoft.DotNet.Runtime.10`) |
| `agents-tray-<version>-macos-arm64.tar.gz` | macOS 14+, Apple silicon | nothing else |
| `agents-tray-<version>-linux-x64.tar.gz` | Linux, x64 | Python 3.12+, PyGObject 3.50+, GTK 4, libadwaita and pycairo from the distribution (Ubuntu 26.04 and later); a tray (StatusNotifierItem) |

```powershell
# Windows: installs into %LOCALAPPDATA%\Programs\AgentsTray and starts it (-Autostart: also at login)
Expand-Archive .\agents-tray-<version>-win-x64.zip .\agents-tray
powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-tray\install.ps1
```

```bash
# macOS: the archive holds Agents Tray.app; drag it into /Applications and open it
tar -xzf agents-tray-<version>-macos-arm64.tar.gz

# Linux: installs into ~/.local/lib/agents-tray and starts it (--autostart: also at login)
sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1   # Debian/Ubuntu; the installer names the others
tar -xzf agents-tray-<version>-linux-x64.tar.gz
bash agents-tray-<version>-linux-x64/install.sh
```

The install scripts, and the macOS app at its first start, put the helper `agents-tray-cli` in place and point Claude
Code's status line at it (and the Antigravity CLI's), backing up each `settings.json`. A newer archive's script
updates an install, also while agents started from the tray run.

- Windows 11 hides new tray icons under `^`: Settings → Personalization → Taskbar → Other system tray icons →
  agents-tray → On.
- macOS: the app has no Developer ID, so macOS refuses the first open of a browser download until System Settings →
  Privacy & Security → **Open Anyway**. Answer **Allow** when it asks to control Terminal.
- Linux: on GNOME the tray needs the AppIndicator extension (Ubuntu has it); Waybar and KDE Plasma have a tray of
  their own.

Options, updating, uninstalling, the macOS signature and where the card opens on each desktop:
[Install](../../wiki/Install) in the wiki.

## Documentation

The [wiki](../../wiki) has the details:

| Page | What's there |
|---|---|
| [Using the card](../../wiki/Using-the-card) | The card, the tray menu, sessions, history, settings |
| [Subscriptions](../../wiki/Subscriptions) | Several Claude, Codex and Antigravity accounts side by side |
| [Installations](../../wiki/Installations) | Every install of each agent, which one the tray starts, versions, updates |
| [Launch configurations](../../wiki/Launch-configurations) | Flags and variables per agent and per subscription, presets |
| [Remote agents](../../wiki/Remote-agents) | Agents on a Debian or Ubuntu server: setup, sign-in, folders, sessions, cleaning |
| [How it works](../../wiki/How-it-works) | Where sessions, limits and accounts come from; how agents are started and stopped |
| [What agents send](../../wiki/What-agents-send) | The agents' own network traffic: hosts, sign-in, device ids |
| [Configuration](../../wiki/Configuration) | The data folder, the command line |
| [Troubleshooting](../../wiki/Troubleshooting) | Common problems and fixes |

In the repository: [the architecture in two pictures](docs/architecture/README.md) (one computer, and an agent on a
server) and [the backend's protocol](docs/protocol/README.md).

## From source

The source installers build the app and install it like the archives (same options). They need the
[.NET 10 SDK](https://dotnet.microsoft.com/download) and a clone of this repository.

```powershell
# Windows; NativeAOT needs Visual Studio's C++ build tools ("Desktop development with C++")
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

```bash
bash scripts/install-macos.sh   # macOS; Swift 6 (Xcode 16 or later, or its Command Line Tools); signs with a local certificate
bash scripts/install-linux.sh   # Linux; the packages listed under Install
```

## Development

[`AGENTS.md`](AGENTS.md) has the layout, the commands and the conventions; [`docs/decisions.md`](docs/decisions.md)
the decisions and [`docs/traps.md`](docs/traps.md) the traps found; [`docs/protocol`](docs/protocol) the backend's
JSON-RPC protocol that every client implements; [`docs/testing`](docs/testing) the manual test plans and the
end-to-end harness; [`frontend/linux/README.md`](frontend/linux/README.md) the Linux client's setup.

```powershell
dotnet test backend\tests\AgentsTray.Core.Tests                          # and Domain, Persistence, Backend, Cli
dotnet test common\AgentsTray.Protocol.Tests                             # the protocol's models and JSON-RPC
dotnet test frontend\windows\tests\AgentsTray.WinUI.Tests -p:Platform=x64  # the Windows client
agents-tray --screenshots docs\screenshots                               # the Windows screenshots, made-up data
```

```bash
swift test --package-path frontend/macos           # the macOS client (on a Mac)
cd frontend/linux && .venv/bin/python -m pytest    # the Linux client (pyright and ruff too: frontend/linux/README.md)
```

## Releases

A tag `win/X.Y.Z`, `linux/X.Y.Z` or `mac/X.Y.Z` makes GitHub Actions build, test and package that system and add its
archive to the release `vX.Y.Z`, whose text is the version's section of [CHANGELOG.md](CHANGELOG.md). The version must
equal `<Version>` in `common/Directory.Build.props`.

```powershell
git tag -a win/X.Y.Z -m "Agents tray X.Y.Z (Windows)"   # and linux/X.Y.Z, mac/X.Y.Z
git push origin win/X.Y.Z
```

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md): use, change and share the code for any noncommercial
purpose — personal use, study, research, hobby projects, and noncommercial organisations; commercial
use needs the licensor's permission. The software comes as is, without any warranty, and its authors
are not liable for any damage from its use. Claude, Codex and Antigravity are trademarks of their
owners and are not covered by this license.
