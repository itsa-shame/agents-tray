<div align="center">

<img src="assets/appicon.svg" alt="" width="96">

# Agents Toolkit

**Claude Code, Codex CLI and Antigravity CLI in your system tray.**<br>
Start agents, watch every subscription's limits, see every running session.

[![Release](https://img.shields.io/github/v/release/itsa-shame/agents-toolkit?label=release)](../../releases/latest)
![Platforms](https://img.shields.io/badge/platforms-Windows%20%7C%20macOS%20%7C%20Linux-informational)
[![License](https://img.shields.io/badge/license-PolyForm%20Noncommercial-blue)](LICENSE.md)

[Install](#install) · [Wiki](../../wiki) · [Changelog](CHANGELOG.md)

</div>

<table align="center">
  <tr><th>Windows</th><th>macOS</th><th>Linux (GNOME)</th></tr>
  <tr>
    <td><img src="docs/screenshots/card-light.png" alt="The card on Windows" width="260"></td>
    <td><img src="docs/screenshots/macos-card-light.png" alt="The card on macOS" width="260"></td>
    <td><img src="docs/screenshots/linux-card-dark.png" alt="The card on Linux" width="260"></td>
  </tr>
</table>

> [!WARNING]
> **A fully vibe-coded product.** Every line of code, every script and this README were written by AI coding agents
> under a human's direction; no person has reviewed the code line by line. Use it at your own risk: it comes without
> any warranty.

## What it does

| Feature | What you get |
|---|---|
| **Start agents** | A new agent on the subscription you pick, in the default, the last or a chosen folder, with that subscription's [flags and variables](../../wiki/Launch-configurations). It opens in your terminal, or in VS Code, a JetBrains IDE or LazyVim ([launch methods](../../wiki/Launch-methods)) |
| **Several subscriptions** | A tile per account, its rings filled with the 5-hour and weekly limits. Accounts of one agent work side by side, each chosen per process ([subscriptions](../../wiki/Subscriptions)) |
| **Sessions** | Every running session of every agent, also the ones started by hand: title, state, context fill. A click brings its terminal forward, Stop ends it. Finished ones are searchable and resume with a click |
| **Tray icon** | The robot rolls its eyes while an agent works. A yellow lamp says that one waits for your answer, a green one that a turn has ended ([the icon](../../wiki/Using-the-card#tray-icon)) |
| **Agents that work together** (off until you allow it) | An agent hands work to another one: it opens a session with the prompt ready in its input, or runs the agent without a terminal and gets the answer back, for a second opinion or a review. Tokens say what each subscription's agents may do ([agents and other agents](../../wiki/Agents-and-other-agents)) |
| **Installations** | Every install of each agent, which one the tray starts, switching versions, freezing updates ([installations](../../wiki/Installations)) |
| **Agents on a server** | An agent runs on your Debian or Ubuntu server over SSH; the card shows its session, and a local folder is kept in step with its copy there. The server gets only the MCP servers, skills and memory you tick for that launch ([remote agents](../../wiki/Remote-agents)) |
| **Shared memory** (optional) | What one agent wrote down another finds later; a window to browse, search and edit it ([shared memory](../../wiki/Shared-memory)) |
| **Shared toolkit** (optional) | One set of skills, rules, subagents and MCP servers for every subscription, with its history ([shared toolkit](../../wiki/Shared-toolkit)) |

Limits and state come from what the agents already write or report: the app sends no requests of its own to get them.
Its settings are kept in an encrypted database, the key in the system's key store.
It is a native app on each system (WinUI 3, Swift, GTK 4) over one .NET backend, in English and Russian.

<details>
<summary><b>More screenshots</b></summary>
<br>

| | |
|---|---|
| <img src="docs/screenshots/history-dark.png" alt="The session history with a tab per project folder"><br>Session history | <img src="docs/screenshots/memory-browser-dark.png" alt="The shared memory's browser with a page open"><br>Shared memory |
| <img src="docs/screenshots/settings-dark.png" alt="Settings: subscriptions"><br>Subscriptions | <img src="docs/screenshots/settings-versions-dark.png" alt="Settings: an agent's installations"><br>Installations |
| <img src="docs/screenshots/settings-configuration-sheet-dark.png" alt="Settings: a launch configuration's flags"><br>A launch configuration | <img src="docs/screenshots/settings-method-dark.png" alt="Settings: launch methods, terminals and IDEs"><br>Launch methods |
| <img src="docs/screenshots/remote-machines-dark.png" alt="Settings: machines, a server selected"><br>Machines | <img src="docs/screenshots/settings-toolkit-history-dark.png" alt="The shared toolkit's history, a change open with its diff"><br>Shared toolkit history |
| <img src="docs/screenshots/settings-mcp-dark.png" alt="Settings: the tokens of the app's MCP server"><br>What agents may do with others | <img src="docs/screenshots/settings-token-sheet-dark.png" alt="Settings: a token's rights and subscriptions"><br>A token |

<img src="docs/screenshots/card-dark.png" alt="The card on Windows in dark mode" width="240"> <img src="docs/screenshots/macos-card-dark.png" alt="The card on macOS in dark mode" width="240"> <img src="docs/screenshots/linux-card-light.png" alt="The card on Linux in light mode" width="240">

</details>

<sub>Screenshots use made-up data.</sub>

## Install

Download the archive for your system from [Releases](../../releases/latest) and check it against its `.sha256` file.

| System | Archive | Needs |
|---|---|---|
| Windows 10/11, x64 | `agents-toolkit-<version>-win-x64.zip` | [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0): `winget install Microsoft.DotNet.Runtime.10` |
| macOS 14+, Apple silicon | `agents-toolkit-<version>-macos-arm64.tar.gz` | nothing else |
| Linux, x64 | `agents-toolkit-<version>-linux-x64.tar.gz` | Python 3.12+, PyGObject 3.50+, GTK 4 and libadwaita from the distribution (Ubuntu 26.04 and later); a tray |

**Windows**

```powershell
Expand-Archive .\agents-toolkit-<version>-win-x64.zip .\agents-toolkit
powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-toolkit\install.ps1
```

**macOS**: unpack the archive, drag `Agents Toolkit.app` into Applications and open it. The app has no Developer ID, so
macOS refuses the first open until System Settings → Privacy & Security → **Open Anyway**.

**Linux**

```bash
tar -xzf agents-toolkit-<version>-linux-x64.tar.gz
bash agents-toolkit-<version>-linux-x64/install.sh   # names the packages to install when one is missing
```

The app installs for your user only and points Claude Code's and the Antigravity CLI's status line at its helper, with a
backup of each `settings.json`. A newer archive updates an install. Options, updating, uninstalling and notes per
desktop: [Install](../../wiki/Install) in the wiki.

Up to 0.13.0 the app was called **Agents Tray**. The Windows and Linux installers replace it and keep your settings,
subscriptions and sign-ins; on macOS see [Update](../../wiki/Install#update).

## Documentation

- **Using it**: the [wiki](../../wiki), from [the card](../../wiki/Using-the-card) to
  [troubleshooting](../../wiki/Troubleshooting).
- **How it works**: [where sessions, limits and accounts come from](../../wiki/How-it-works).
- **Inside**: [the architecture in pictures](docs/architecture/README.md), [the backend's protocol](docs/protocol/README.md),
  [decisions](docs/decisions.md), [traps](docs/traps.md), [known issues](docs/testing/KNOWN-ISSUES.md).

## Building it yourself

Needs a clone and the [.NET 10 SDK](https://dotnet.microsoft.com/download). The scripts build the app and install it like
the archives.

| System | Script | Also needs |
|---|---|---|
| Windows | `scripts\install.ps1` | Visual Studio's C++ build tools (NativeAOT) |
| macOS | `scripts/install-macos.sh` | Swift 6: Xcode 16 or later, or its Command Line Tools |
| Linux | `scripts/install-linux.sh` | the packages listed under Install |

[`AGENTS.md`](AGENTS.md) has the layout, the build and test commands, the conventions and how a release is made;
[`docs/testing`](docs/testing/README.md) the test plans and the end-to-end harness.

Found a bug or miss something? Open an [issue](../../issues). Pull requests are closed; you are welcome to fork the
project under its license.

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md): use, change and share the code for any noncommercial purpose; commercial use
needs the licensor's permission. The software comes as is, without any warranty.

Claude, Codex and Antigravity are trademarks of their owners, name only the agent they belong to, and are not covered by
this license. The Claude mark comes from Simple Icons (CC0); the Codex and Antigravity marks are drawn for this project.
This project is not affiliated with Anthropic, OpenAI or Google.
