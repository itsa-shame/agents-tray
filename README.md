# Agents tray

A tray icon for coding agents — Claude Code, OpenAI Codex CLI and Google Antigravity CLI — on
Windows, macOS and Linux: start agents, watch subscription limits and every active session.
Built with .NET MAUI.

> [!WARNING]
> **A fully vibe-coded product.** Every line of code, every script and this README were written by
> AI coding agents under a human's direction; no person has reviewed the code line by line. It is
> used daily on Windows; the macOS and Linux versions build and install in CI but have not been run
> on a desktop yet. Use it at your own risk: it comes without any warranty (see [License](#license)).

<p>
  <img src="docs/screenshots/card-dark.png" alt="The card in dark mode" width="380">
  <img src="docs/screenshots/card-light.png" alt="The card in light mode" width="380">
</p>

<img src="docs/screenshots/history-dark.png" alt="The session history window with a tab per project folder" width="720">

<sub>Screenshots use made-up data (`agents-tray --screenshots <folder>`). Claude, Codex and
Antigravity are trademarks of their owners and only name the agent they belong to. The Claude mark
comes from Simple Icons (CC0); the Codex and Antigravity marks are drawn for this project.</sub>

## What it does

**Click** the icon to open a card next to it (click elsewhere to close it, or press Esc on Windows):

- The title strip shows how many sessions are working and idle.
- **New agent** opens a terminal with the selected tile's agent (`claude` on that subscription,
  `codex` or `agy`) in the default folder; the line next to it names both (a pin marks a pinned
  folder). The default folder is the pinned one, else the folder the last new agent started in,
  else your home folder. The arrow next to it
  opens a menu of the default (bold), last and recent folders and "Choose folder…" for the same agent;
  its "Default folder" submenu pins one of them or another chosen folder, or goes back to "Last used".
- **Subscriptions** are tiles: one per Claude subscription and one for each signed-in Codex and
  Antigravity CLI, the agent's mark inside two rings that fill with the limits — outer 5-hour,
  inner weekly, or monthly where the plan has only that (Codex's free plan) (accent, yellow from
  80 %, red from 95 %; Antigravity's busier model pool). A click
  selects a tile — "New agent" starts its agent — and shows its details below (the card keeps its
  height while you switch): plan, every limit window with its percentage and time until it resets,
  and remove. A dot marks the default tile (chosen in the settings): the agent the tray menu's
  "New agent" starts and the tile selected when the app starts; for Claude also the subscription
  "Resume" of Claude sessions uses. "+" asks which agent the subscription is
  for: Claude adds a `claude setup-token` subscription; Codex and Antigravity open a terminal to sign
  in (`codex login`, or `agy`, which asks on start) and are greyed out in that menu once signed in,
  since each has one login per machine.
- **Active sessions** lists every running session of every agent, not only the ones started from
  the tray: description, agent, working / idle / needs approval, context fill, folder. A click
  brings its terminal forward; on hover there are "Go to window", "Open folder" and "Stop".
- **Recent** lists the last finished sessions with a "Resume" button (`claude --resume`,
  `codex resume`, `agy --conversation`, in the folder the session started in). "…" under them opens
  the session history in a window centred on the screen (on macOS and Linux, for now, in place of
  the card): every finished session of every agent, filtered as you type by title, folder, prompts
  (Claude's first and last, Codex's first) and agent, with a tab per project folder (newest first,
  with the number of matches). Esc closes it.
- The **gear** at the bottom opens the settings (below).

**Right click** opens a menu: new agent (one entry per installed agent), new agent in a folder, add
subscription, settings, language (English / Русский), data folder, exit.

The icon is a robot head with big antennas. While sessions run, a badge with their number takes the
place of the right antenna's ball: accent-coloured when any session is working, grey when all of
them wait (on macOS, where menu-bar icons are monochrome: a filled disc or a ring).

<img src="docs/screenshots/tray-icons.png" alt="Tray icon states at 16, 24 and 32 px on light and dark panels" width="480">

## Platforms

| | Windows 10/11 | macOS 14+ | Linux |
|---|---|---|---|
| UI | .NET MAUI, WinUI 3 | .NET MAUI, Mac Catalyst | .NET MAUI, [GTK4 backend](https://learn.microsoft.com/dotnet/maui/developer-tools/platform-backends/linux-gtk4) (experimental) |
| Icon | notification area | menu bar | StatusNotifierItem: Waybar, KDE Plasma, GNOME with the AppIndicator extension |
| Card | flyout next to the tray, acrylic | window under the menu-bar icon | window where the compositor puts it (see [Linux](#linux)) |
| Terminal | Windows Terminal | Terminal.app | `xdg-terminal-exec`, `$TERMINAL` or a known terminal |
| Go to a session's window | Windows Terminal tab (UI Automation) | Terminal.app or iTerm2 tab (AppleScript) | Hyprland (`hyprctl`) |
| Subscription tokens | DPAPI | AES-GCM, key in the Keychain | AES-GCM, key in the Secret Service |
| Status | tested | builds and installs in CI; not yet run on a Mac | builds and installs in CI; not yet run on a Linux desktop |

## Install

Download the archive for your system from this repository's **Releases** page, check it against its
`.sha256` file, unpack it and run the install script inside. The script installs the app and its
helper `agents-tray-cli` for the current user (no administrator rights), points Claude Code's status
line at the helper — and the Antigravity CLI's, when that is installed — (backing up each
`settings.json` as `settings.json.bak-agents-tray-*`) and starts the app. Running the script of a newer
archive updates the installed copy, also while agents started from the tray are running.

| Archive | System | Needs |
|---|---|---|
| `agents-tray-<version>-win-x64.zip` | Windows 10/11, x64 | the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (`winget install Microsoft.DotNet.DesktopRuntime.10`) |
| `agents-tray-<version>-macos-arm64.tar.gz` | macOS 14+, Apple silicon | nothing else |
| `agents-tray-<version>-linux-x64.tar.gz` | Linux, x64 | GTK 4 and a tray (see [Linux](#linux)); no .NET |

| Option | Windows (`install.ps1`) | macOS / Linux (`install.sh`) |
|---|---|---|
| Start with the session (login) | `-Autostart` | `--autostart` |
| Leave Claude Code's and Antigravity's `settings.json` alone | `-NoStatusLine` | `--no-statusline` |
| Do not start the app afterwards | `-NoStart` | `--no-start` |

### Windows

```powershell
# in the folder with the downloaded archive
Get-FileHash .\agents-tray-<version>-win-x64.zip -Algorithm SHA256   # compare with the .sha256 file
Expand-Archive .\agents-tray-<version>-win-x64.zip .\agents-tray
powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-tray\install.ps1
```

Installs into `%LOCALAPPDATA%\Programs\AgentsTray` (about 170 MB: the app carries the Windows App
SDK). New agents open in Windows Terminal. `install.ps1 -Uninstall` removes it again (see
[Uninstall](#uninstall)).

Windows 11 hides new tray icons under `^` at first. To keep the icon next to the others:
Settings → Personalization → Taskbar → Other system tray icons → agents-tray → On.

### macOS

```bash
shasum -a 256 -c agents-tray-<version>-macos-arm64.tar.gz.sha256
tar -xzf agents-tray-<version>-macos-arm64.tar.gz
bash agents-tray-<version>-macos-arm64/install.sh
```

Installs `~/Applications/Agents Tray.app` and the helper into
`~/Library/Application Support/AgentsTray/bin`. The app has no Developer ID: it is signed ad hoc and
the script takes the download's quarantine mark off, so Gatekeeper lets it start. It lives in the
menu bar only (no Dock icon). macOS asks once whether Agents Tray may control Terminal (or iTerm2):
that is "Go to window".

### Linux

Needs GTK 4 (Debian/Ubuntu: `sudo apt install libgtk-4-1`, Fedora: `sudo dnf install gtk4`,
Arch: `sudo pacman -S gtk4`) and, for subscriptions, `secret-tool` with a Secret Service such as
GNOME Keyring or KWallet (`libsecret-tools` / `libsecret`). The archive carries its own .NET runtime.

```bash
sha256sum -c agents-tray-<version>-linux-x64.tar.gz.sha256
tar -xzf agents-tray-<version>-linux-x64.tar.gz
bash agents-tray-<version>-linux-x64/install.sh
```

Installs into `~/.local/lib/agents-tray/current` and adds a desktop entry. The tray icon needs a
StatusNotifierItem host: Waybar's `tray` module, KDE Plasma, or GNOME with the AppIndicator
extension. The GTK4 backend is experimental (dotnet/maui-labs) and not supported by Microsoft.

Wayland leaves window placement to the compositor. On Hyprland, let the card float in the
top-right corner and start the app with the session — `hyprctl clients` shows the card's class:

```ini
# ~/.config/hypr/hyprland.conf
windowrule = float, class:^(app\.agentstray\.tray)$
windowrule = move 100%-w-12 48, class:^(app\.agentstray\.tray)$
exec-once = ~/.local/lib/agents-tray/current/agents-tray
```

New agents start in the terminal from `xdg-terminal-exec` (the freedesktop default-terminal
launcher), else `$TERMINAL`, else the first known terminal found; `terminalApp` in `config.json`
overrides that. "Go to window" works under Hyprland.

### From source

The source installers build the app and install it the same way (same options). They need the
[.NET 10 SDK](https://dotnet.microsoft.com/download) and a clone of this repository.

```powershell
# Windows
dotnet workload install maui     # once, from an administrator terminal
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

```bash
# macOS: also the maui-maccatalyst workload and the Xcode it asks for (Xcode 27.2 for SDK 10.0.404)
sudo dotnet workload install maui-maccatalyst     # once
bash scripts/install-macos.sh

# Linux: no workload
bash scripts/install-linux.sh
```

## Subscriptions

The main subscription is Claude Code's own login (`~/.claude`). Others are long-lived tokens:

1. "+" in the card → "Get a token…" opens a terminal running `claude setup-token`.
2. Sign in with the other account in the browser (a private window keeps your main login).
3. Copy the token from the terminal, paste it into the form and give it a name.

The token is stored encrypted and readable only by your user account: DPAPI on Windows, AES-GCM with
a key in the macOS Keychain or the Linux Secret Service elsewhere. It reaches `claude` only through
the `CLAUDE_CODE_OAUTH_TOKEN` environment variable, never on a command line. A Claude Code
limitation: such a token can only make model requests (no Remote Control, no claude.ai connectors).

<img src="docs/screenshots/add-subscription-dark.png" alt="Adding a subscription" width="380">

## Codex and Antigravity

Both are picked up when their CLI is installed (its executable is found, or its data folder exists);
each runs on its own login, so there is one row per agent under Subscriptions.

- **Codex CLI** needs nothing configured. Every interactive `codex` process is a session, matched to
  the session file Codex writes (`~/.codex/sessions/…/rollout-*.jsonl`, or under `CODEX_HOME`) by
  folder and start time. Title (`/rename` name, else the first prompt), context fill, working / idle
  and the 5-hour and weekly limits come from those files. Codex writes no record of a pending
  approval, and its session file appears only after the first prompt — until then the row shows
  the folder.
- **Antigravity CLI** (`agy`) reports through a status-line command, the documented extension point:
  the installer adds `agents-tray-cli statusline --agent antigravity` to
  `~/.gemini/antigravity-cli/settings.json` with `stack_with_default`, so the CLI's own status line
  stays. From it come title, working / idle / needs approval, context fill and the quota of both
  pools. An `agy` started without it is listed with its folder only.
- **Gemini CLI** is not supported: since June 2026 it serves Gemini Code Assist Standard/Enterprise
  only, and personal Google accounts (free, AI Pro, AI Ultra) use the Antigravity CLI.

## Where the limits come from

From what each agent itself reports — no requests of the app's own, no tokens read:

- **Claude Code:** its status line. The installer sets `statusLine` in `~/.claude/settings.json` to
  `agents-tray-cli statusline`. After every reply Claude Code passes it the `rate_limits` and the
  context fill; the helper saves them and prints nothing, so the status line stays empty.
- **Codex:** the `rate_limits` Codex writes into its session files after each model response.
- **Antigravity:** the `quota` the CLI passes to its status-line command on every change of state.

The numbers therefore update while a session runs on that login; between sessions the card shows
the last values and the reset time.

## Settings

"Settings…" in the tray menu or the gear in the card opens them in a window centred on the screen
(on macOS and Linux, for now, in place of the card, the pages as tabs); Esc closes it. The pages are
listed on the left under a search box: typing keeps the pages that have a match and marks it (labels,
options and keywords, in English and Russian whatever the interface language).

- **General**: language; the data folder, with "Open".
- **Agents**: a tree of the installed agents (collapsible), each with its subscriptions — Claude's
  with name and plan, Codex's and Antigravity's single login with its plan; the marked one is the
  default. "+" on Claude opens a new subscription's form inside the group (a name and a
  `claude setup-token` token; "Get a token" opens a terminal for it). Claude subscriptions are renamed
  in place (✎; Enter saves, Esc cancels) and removed (all but the main one). Codex and Antigravity
  show "Sign in" while installed but not signed in.
- **Folders**: the default folder, "Last used" (the folder the last new agent started in) or "Always
  this folder" (the current one, or another via "Choose folder…").
- **Terminal** (Windows): new agents and resumed sessions in a new Windows Terminal window or in a
  tab of the last one.
- **Keyboard shortcuts** (Windows): open or close the card, start a new agent (the selected tile's,
  in the default folder) and open the session history. Click a shortcut's box and press the keys
  (Ctrl, Alt or Win with a letter, digit, F-key, arrow, Space, Home/End, PageUp/PageDown,
  Insert/Delete or `` ` ``); Esc cancels, × clears. A shortcut another app holds is marked. On Linux
  bind `agents-tray --show` in the compositor instead.

<img src="docs/screenshots/settings-dark.png" alt="The settings window: a search and the pages on the left, the agents page on the right" width="760">

`config.json` in the data folder (written when you change a setting or start a new agent; can be edited by hand):

```json
{ "language": "en", "defaultFolder": "/home/user/Projects", "lastFolder": "/home/user/Projects/site", "terminal": "newWindow", "terminalApp": "foot", "defaultAgent": "codex", "hotkeys": { "toggleCard": "Win+Alt+A", "newAgent": "Win+Alt+N" } }
```

- `defaultFolder`: the pinned folder new agents start in (the settings and "Default folder" in the
  folder menu set and clear it). Without it they start in `lastFolder`, the folder the last new
  agent started in (resumed sessions and sign-ins do not count), else in the home folder.

- `defaultAgent`: `claude`, `codex` or `antigravity` — the default agent; the settings set it
  together with the default Claude subscription.

- `hotkeys` (Windows): `toggleCard`, `newAgent`, `history`, each like `Win+Ctrl+Alt+Shift+A`.

- `terminal` (Windows Terminal): `newWindow` opens each new agent in its own window, `newTab` in a tab.
- `terminalApp` (Linux): the terminal emulator for new agents.

| | Data folder (settings, subscriptions, status-line records, logs) |
|---|---|
| Windows | `%LOCALAPPDATA%\AgentsTray` |
| macOS | `~/Library/Application Support/AgentsTray` |
| Linux | `$XDG_DATA_HOME/AgentsTray`, else `~/.local/share/AgentsTray` |

The card's language follows the menu (English / Русский):

<img src="docs/screenshots/card-ru.png" alt="The card in Russian" width="380">

## Uninstall

Remove the status lines first, then the app. The data folder (above) is kept unless you delete it.
On Windows, the archive's installer does all of it:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-tray\install.ps1 -Uninstall
```

By hand:

```powershell
# Windows
& "$env:LOCALAPPDATA\Programs\AgentsTray\agents-tray-cli.exe" uninstall-statusline
& "$env:LOCALAPPDATA\Programs\AgentsTray\agents-tray-cli.exe" uninstall-statusline --agent antigravity
& "$env:LOCALAPPDATA\Programs\AgentsTray\agents-tray.exe" --exit
Remove-Item -Recurse "$env:LOCALAPPDATA\Programs\AgentsTray"
```

```bash
# macOS
"$HOME/Library/Application Support/AgentsTray/bin/agents-tray-cli" uninstall-statusline
"$HOME/Library/Application Support/AgentsTray/bin/agents-tray-cli" uninstall-statusline --agent antigravity
"$HOME/Applications/Agents Tray.app/Contents/MacOS/agents-tray" --exit
rm -rf "$HOME/Applications/Agents Tray.app" ~/Library/LaunchAgents/app.agentstray.tray.plist

# Linux
~/.local/lib/agents-tray/current/agents-tray-cli uninstall-statusline --command-path ~/.local/lib/agents-tray/current/agents-tray-cli
~/.local/lib/agents-tray/current/agents-tray-cli uninstall-statusline --agent antigravity --command-path ~/.local/lib/agents-tray/current/agents-tray-cli
~/.local/lib/agents-tray/current/agents-tray --exit
rm -rf ~/.local/lib/agents-tray ~/.local/share/applications/agents-tray.desktop ~/.config/autostart/agents-tray.desktop
```

## Development

```powershell
dotnet test tests\AgentsTray.Core.Tests                                    # Core: logic, files, commands per OS
dotnet build src\AgentsTray.App -f net10.0-windows10.0.19041.0             # Windows head
dotnet build src\AgentsTray.App -f net10.0-maccatalyst                     # macOS head (compiles on Windows too)
dotnet build src\AgentsTray.App.Linux                                      # Linux head (no workload)
agents-tray --screenshots docs\screenshots                                 # the README images, made-up data
agents-tray --render-icons <folder>                                        # every tray icon state
scripts\package-windows.ps1 -OutDir <folder>                               # the Windows release archive
```

```bash
bash scripts/package-linux.sh <folder> x64       # the Linux release archive (builds on any OS)
bash scripts/package-macos.sh <folder> arm64     # the macOS release archive (on a Mac)
```

Architecture, decisions and the traps found so far are in `AGENTS.md`.

## Releases

GitHub Actions (`.github/workflows/ci.yml`, GitHub-hosted runners) builds a release archive per
platform, each in its own job, and installs it into a scratch home as a smoke test: Windows (with the
Core tests) and Linux on every push to the default branch and every pull request, macOS on tags and
manual runs. The .NET SDK with the MAUI workload is cached between runs. Each archive is a run
artifact; the repository keeps only the newest one per platform. A tag `vX.Y.Z` equal to `<Version>`
in `Directory.Build.props` attaches the archives, each with a `.sha256`, to the release of that tag:

```powershell
# after setting <Version>0.4.0</Version> and committing
git tag v0.4.0
git push origin v0.4.0
```

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md): use, change and share the code for any noncommercial
purpose — personal use, study, research, hobby projects, and noncommercial organisations; commercial
use needs the licensor's permission. The software comes as is, without any warranty, and its authors
are not liable for any damage from its use. Claude, Codex and Antigravity are trademarks of their
owners and are not covered by this license.
