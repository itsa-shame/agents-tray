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
- **Active sessions**: every running session of every agent, also the ones started by hand, with its title, state
  (working, idle, waiting for approval) and context fill. A click brings its terminal tab forward; Stop ends it with
  everything it started.
- **History**: every finished session, searched by title, folder or prompt, a tab per project folder; a click
  resumes it.
- **Installations**: every install of each agent, which one the tray starts, switching versions, freezing updates.
- The icon counts the running sessions. Limits and state come from what the agents already write or report: the app
  sends no requests of its own.

<img src="docs/screenshots/history-dark.png" alt="The session history with a tab per project folder" width="720">

<details>
<summary>More screenshots</summary>

<img src="docs/screenshots/card-light.png" alt="The card on Windows in light mode" width="260">
<img src="docs/screenshots/macos-card-light.png" alt="The card on macOS in light mode" width="260">
<img src="docs/screenshots/linux-card-light.png" alt="The card on Linux in light mode" width="260">
<img src="docs/screenshots/card-ru.png" alt="The card in Russian" width="300">
<img src="docs/screenshots/add-subscription-dark.png" alt="Adding a subscription" width="300">
<img src="docs/screenshots/settings-dark.png" alt="Settings: subscriptions" width="720">
<img src="docs/screenshots/settings-tiles-dark.png" alt="Settings: tiles" width="720">
<img src="docs/screenshots/settings-versions-dark.png" alt="Settings: an agent's installations" width="720">
<img src="docs/screenshots/settings-configurations-dark.png" alt="Settings: launch configurations" width="720">
<img src="docs/screenshots/settings-method-dark.png" alt="Settings: launch methods, terminals and IDEs" width="720">
<img src="docs/screenshots/tray-icons.png" alt="Tray icon states at 16, 24 and 32 px on light and dark panels" width="480">

</details>

<sub>Screenshots use made-up data. Claude, Codex and Antigravity are trademarks of their owners and only name the
agent they belong to. The Claude mark comes from Simple Icons (CC0); the Codex and Antigravity marks are drawn for
this project.</sub>

## Install

Download the archive for your system from **Releases** and check it against its `.sha256` file.

| Archive | System | Needs |
|---|---|---|
| `agents-tray-<version>-win-x64.zip` | Windows 10/11, x64 | the [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (`winget install Microsoft.DotNet.Runtime.10`) |
| `agents-tray-<version>-macos-arm64.tar.gz` | macOS 14+, Apple silicon | nothing else |
| `agents-tray-<version>-linux-x64.tar.gz` | Linux, x64 | Python 3.12+, PyGObject 3.50+, GTK 4, libadwaita and pycairo from the distribution (Ubuntu 26.04 and later); a tray (StatusNotifierItem); `secret-tool` with a Secret Service for subscriptions |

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

[`AGENTS.md`](AGENTS.md) has the architecture, the decisions and the conventions; [`docs/protocol`](docs/protocol) the
backend's JSON-RPC protocol that every client implements; [`docs/testing`](docs/testing) the manual test plans and
the end-to-end harness; [`frontend/linux/README.md`](frontend/linux/README.md) the Linux client's setup.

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
