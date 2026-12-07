# Agents tray

A tray icon for coding agents — Claude Code, OpenAI Codex CLI and Google Antigravity CLI — on
Windows, macOS and Linux: start agents, watch subscription limits and every active session.
A native client on each system: WinUI 3 on Windows (.NET, published with NativeAOT), Swift with AppKit and SwiftUI
on macOS, Python on GTK 4 and libadwaita on Linux; one .NET backend under all three.

> [!WARNING]
> **A fully vibe-coded product.** Every line of code, every script and this README were written by
> AI coding agents under a human's direction; no person has reviewed the code line by line. Use it at
> your own risk: it comes without any warranty (see [License](#license)).

<p>
  <img src="docs/screenshots/card-dark.png" alt="The card in dark mode" width="380">
  <img src="docs/screenshots/card-light.png" alt="The card in light mode" width="380">
</p>

<img src="docs/screenshots/history-dark.png" alt="The session history window with a tab per project folder" width="720">

<sub>Screenshots use made-up data (`agents-tray --screenshots <folder>`). Claude, Codex and
Antigravity are trademarks of their owners and only name the agent they belong to. The Claude mark
comes from Simple Icons (CC0); the Codex and Antigravity marks are drawn for this project.</sub>

## What it does

**Click** the icon to open a card next to it (click elsewhere to close it, or press Esc). The card is cut
into sections, each with its actions in its header. They are listed here as they come under a tray at the bottom of
the screen; under a tray at the top (macOS's menu bar, GNOME's top bar, a taskbar moved to the top) the card opens
downward and is mirrored: the gear first, "New agent" last and the title strip at the very bottom (on Windows the title
strip stays on top, where the window's caption is).

- The title strip shows how many sessions are working and idle.
- **New agent** opens a terminal with the selected tile's agent (`claude` or `codex` on that
  subscription, or `agy`) in the default folder; the line next to it names both (a pin marks a pinned
  folder). The default folder is the pinned one, else the folder the last new agent started in,
  else your home folder. The arrow next to it
  opens a menu of the default (bold), last and recent folders and "Choose folder…" for the same agent;
  its "Default folder" submenu pins one of them or another chosen folder, or goes back to "Last used".
- **Subscriptions** are tiles, one per Claude, Codex and Antigravity subscription (square tiles, icons in two
  rows, or a list with a search, chosen with the view button in the section's header or in the settings; until you
  choose, up to four tiles, up to sixteen icons, then the list, and reaching a limit switches once; more than four
  tiles turn pages, more than sixteen icons scroll; the card keeps its size), the agent's mark
  inside two rings that fill with the limits — outer 5-hour,
  inner weekly, or monthly where the plan has only that (Codex's free plan) (accent, yellow from
  80 %, red from 95 %; Antigravity's busier model pool). A sliders mark next to a tile's name says it starts with a
  [launch configuration](#launch-configurations) (its name is in the tooltip and the details). A right click opens the
  tile's menu: its configuration, hide it, give it a colour (a disc inside its outer ring, behind the mark), or open
  the tiles settings; "Show hidden tiles" in the view menu brings hidden ones back. A click
  selects a tile — "New agent" starts its agent — and shows its details below (the card keeps its
  height while you switch): plan, its configuration (a click changes it), every limit window with its percentage and
  time until it resets, and remove. A dot marks the default tile (chosen in the settings): the agent the tray menu's
  "New agent" starts and the tile selected when the app starts; each agent keeps a default
  subscription, and Claude's is the one "Resume" of Claude sessions uses. "+" asks which agent the
  subscription is for: Claude adds a `claude setup-token` subscription; Codex and Antigravity sign
  their main subscription in (`codex login`, or `agy`, which asks on start) and then add more (a form
  in the settings, see [Codex subscriptions](#codex-subscriptions) and
  [Antigravity subscriptions](#antigravity-subscriptions)).
- **Active sessions** lists every running session of every agent, not only the ones started from
  the tray: description, agent, working / idle / needs approval, context fill, folder. A click
  brings its terminal forward; on hover there are "Go to window", "Open folder" and "Stop", and resting the pointer
  on a row shows its card: the full title, the context as a bar with its tokens, the model, when it started, the
  subscription and the folder.
- **Recent** lists the last finished sessions with a "Resume" button (`claude --resume`,
  `codex resume` on the Codex subscription the session ran on, `agy --conversation`, in the folder the
  session started in; the button is a bar and a play triangle). Resting the pointer on it shows the full title, the
  context it ended with, the first and last prompts and when it was last active. The pin on a row (on hover) keeps a session at the top of Recent. "History" in the section's
  header opens the session history in a window centred on the screen: every finished session of every agent, filtered as you type by title, folder, prompts
  (Claude's first and last, Codex's first) and agent, in pages of 30, with a tab per project folder (the pinned
  folders right after "All", then the others newest first, with the number of matches); a click on a session
  resumes it in a terminal. A right click on a tab pins
  it or hides its folder from the history; the settings' "Session history" page brings hidden folders back. Esc
  closes it.
- The **gear** at the end next to the tray opens the settings (below).

**Right click** opens a menu: new agent (one entry per installed agent), new agent in a folder, add
subscription, settings, language (English / Русский), data folder, exit.

The icon is a robot head with big antennas. While sessions run, a badge with their number takes the
place of the right antenna's ball: accent-coloured when any session is working, grey when all of
them wait (on macOS, where menu-bar icons are monochrome: a filled disc or a ring).

<img src="docs/screenshots/tray-icons.png" alt="Tray icon states at 16, 24 and 32 px on light and dark panels" width="480">

## Platforms

| | Windows 10/11 | macOS 14+ | Linux |
|---|---|---|---|
| UI | WinUI 3 (Windows App SDK), NativeAOT | Swift: AppKit and SwiftUI (`frontend/macos`) | Python, PyGObject: GTK 4 + libadwaita |
| Icon | notification area | menu bar | StatusNotifierItem: Waybar, KDE Plasma, GNOME with the AppIndicator extension |
| Card | flyout next to the tray, acrylic | panel under the menu-bar icon, no title bar; hides on Esc, a second click or when another app becomes active | GNOME: under the tray icon (the app runs on X11 there); elsewhere where the compositor puts it (see [Linux](#linux)) |
| Terminal | Windows Terminal | Terminal.app | `xdg-terminal-exec`, `$TERMINAL` or a known terminal |
| Go to a session's window | Windows Terminal tab (UI Automation) | Terminal.app or iTerm2 tab (AppleScript) | Hyprland (`hyprctl`) |
| Subscription tokens | DPAPI | AES-GCM, key in the Keychain | AES-GCM, key in the Secret Service |
| Status | tested | run on macOS 26 (Apple silicon), the end-to-end suite green there; builds in CI (bundle, signature and helpers checked) | run on Ubuntu 26.04 (GNOME on Wayland); builds and installs in CI |

## Install

Download the archive for your system from this repository's **Releases** page, check it against its
`.sha256` file and unpack it. On Windows and Linux, run the install script inside: it installs the app,
its helper `agents-tray-cli` and its backend `agents-tray-backend` (a process the app starts while it runs and that
goes with it) for the current user (no administrator rights), points Claude Code's status
line at the helper — and the Antigravity CLI's, when that is installed — (backing up each `settings.json` as
`settings.json.bak-agents-tray-*`) and starts the app. Running the script of a newer archive updates the
installed copy, also while agents started from the tray are running. The macOS archive holds only the app,
which sets up its helper and the status lines itself when it starts (see [macOS](#macos)).

| Archive | System | Needs |
|---|---|---|
| `agents-tray-<version>-win-x64.zip` | Windows 10/11, x64 | the [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (`winget install Microsoft.DotNet.Runtime.10`) |
| `agents-tray-<version>-macos-arm64.tar.gz` | macOS 14+, Apple silicon | nothing else |
| `agents-tray-<version>-linux-x64.tar.gz` | Linux, x64 | Python 3.12+, PyGObject 3.50+, GTK 4 and libadwaita from the distribution, and a tray (see [Linux](#linux)); no .NET |

| Option | Windows (`install.ps1`) | Linux (`install.sh`) |
|---|---|---|
| Start with the session (login) | `-Autostart` | `--autostart` |
| Leave Claude Code's and Antigravity's `settings.json` alone | `-NoStatusLine` | `--no-statusline` |
| Do not start the app afterwards | `-NoStart` | `--no-start` |
| Remove the app again (see [Uninstall](#uninstall)) | `-Uninstall` | — |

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
tar -xzf agents-tray-<version>-macos-arm64.tar.gz      # Agents Tray.app, nothing else
```

Drag `Agents Tray.app` into `/Applications` in Finder and open it (Spotlight or Launchpad: "Agents Tray"). There is no install script: at every start the app checks its helper
`agents-tray-cli`, which it carries inside the bundle, and copies it to
`~/Library/Application Support/AgentsTray/bin` when it is missing there or older. Terminals and the agents'
settings files name that path, which stays the same when the app is moved or replaced. Each time it copies the
helper (the first start and the first after an update) it points Claude Code's status line at it — and the
Antigravity CLI's, when that is installed — backing up each `settings.json` as `settings.json.bak-agents-tray-*`. A
status line of your own stays: the app writes its block only where there is none or where it is already the
helper's. What it did is in `~/Library/Application Support/AgentsTray/logs/app-*.log` (one file a day; lines with
`helper:`).

To update, quit the app (its menu › Exit), replace `Agents Tray.app` with the newer one and open it; agents started
from the tray keep running. To start it at login: System Settings → General → Login Items → add Agents Tray.

The app has no Developer ID. An archive downloaded with a browser carries macOS's quarantine mark, which the
unpacked app inherits, so macOS refuses to open it the first time ("Apple could not verify “Agents Tray”…"). Allow it
once in System Settings → Privacy & Security → **Open Anyway**, or take the mark off before opening it:
`xattr -dr com.apple.quarantine "/Applications/Agents Tray.app"`. An archive fetched with `curl` or
`gh release download` has no mark. Moved with `mv` in Terminal while it still has the mark, the app runs from a
temporary read-only copy after **Open Anyway** (App Translocation); it works, but take the mark off or move it in
Finder to have it run from `/Applications`.

The app opens new agents in Terminal and brings a session's tab in Terminal or iTerm2 to the front ("Go to window"),
and macOS asks whether it may: "“Agents Tray” wants access to control “Terminal”": answer **Allow** (OK). It asks the
first time the app uses that terminal; `open -n -W "/Applications/Agents Tray.app" --args --request-automation` asks
right away, for the terminals that are running. macOS keeps the answer for the app's signature, and the archive's app
is signed ad hoc, a new signature with every build, so it may ask again after an update. Installing
[from source](#from-source) signs the app with a certificate of your own, which keeps the answer across updates. A
"Don't Allow" can be changed in System Settings → Privacy & Security → Automation → Agents Tray; until then "New
agent" says that Agents Tray may not control Terminal and where to allow it.

It lives in the menu bar only (no Dock icon): a click on its icon opens the card under it, which hides again on Esc,
a second click or when you switch to another app.

### Linux

The app is Python on the distribution's GTK 4 and libadwaita: it needs Python 3.12+, PyGObject 3.50+ (Ubuntu 26.04
and later; Ubuntu 24.04's is too old), GTK 4, libadwaita and pycairo, all from the distribution's packages (nothing
from pip):

```bash
sudo apt install python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1   # Debian/Ubuntu
sudo dnf install python3-gobject gtk4 libadwaita                         # Fedora
sudo pacman -S python-gobject python-cairo gtk4 libadwaita              # Arch
```

The installer checks them and, when one is missing, prints that command and stops. For subscriptions it also needs
`secret-tool` with a Secret Service such as GNOME Keyring or KWallet (`libsecret-tools` / `libsecret`). The helper
and the backend in the archive carry their own .NET runtime.

```bash
sha256sum -c agents-tray-<version>-linux-x64.tar.gz.sha256
tar -xzf agents-tray-<version>-linux-x64.tar.gz
bash agents-tray-<version>-linux-x64/install.sh
```

Installs into `~/.local/lib/agents-tray/current` (keeping the previous install, for agents still
running from it) and adds a desktop entry with the app's icon. The tray icon needs a
StatusNotifierItem host: Waybar's `tray` module, KDE Plasma, or GNOME with the AppIndicator
extension (Ubuntu's default). On GNOME a click on the icon opens its menu (the extension decides
that), so the menu starts with **Open card**; a double or a middle click opens the card directly.

Wayland gives an app no say in where its window goes, and GNOME has no layer-shell. On a GNOME
Wayland session the app therefore runs on X11 through XWayland: the card opens under the tray icon
(the top-right corner when it was opened another way), and the settings and the session history open
in windows of their own in the middle of the screen. `GDK_BACKEND=wayland` keeps it on Wayland, where GNOME puts the card
in the middle of the screen too. On a fractionally scaled screen an X11 window may look softer.

Elsewhere on Wayland the compositor places the card. On Hyprland, let the card float in the
top-right corner and start the app with the session — `hyprctl clients` shows the card's class:

```ini
# ~/.config/hypr/hyprland.conf
windowrule = float, class:^(app\.agentstray\.tray)$
windowrule = move 100%-w-12 48, class:^(app\.agentstray\.tray)$
exec-once = ~/.local/lib/agents-tray/current/agents-tray
```

New agents start in the terminal from `xdg-terminal-exec` (the freedesktop default-terminal
launcher), else `$TERMINAL`, else the first known terminal found; Settings → Launch → Terminal
sets another one. "Go to window" works under Hyprland.

### From source

The source installers build the app and install it (on Windows and Linux the same way as the archives'
scripts, with the same options). They need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a clone
of this repository; on Linux also the packages listed under [Linux](#linux); on macOS also Swift 6 (Xcode 16 or
later, or its Command Line Tools: `xcode-select --install`).

```powershell
# Windows: no workload; the client is published with NativeAOT, which needs Visual Studio's C++ build tools
# (the "Desktop development with C++" workload)
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

```bash
# macOS: no workload (the app is Swift; the SDK builds its backend and helper)
bash scripts/install-macos.sh

# Linux: no workload; copies the Python client and builds the helper and the backend
bash scripts/install-linux.sh
```

On macOS, `scripts/install-macos.sh` builds `Agents Tray.app` (its backend and helper inside, as in the archive) and installs it
with `scripts/deploy-macos.sh`. Run it in Terminal on the Mac (not over SSH): on the first install macOS asks a few
questions, described below. Run it as yourself, not with `sudo`: when `/Applications` is not writable for you (or an
older copy there belongs to root), it says so and asks for your password once, and uses `sudo` only to put the bundle
there; the login item and the app itself stay yours. A copy that 0.7.0 put into `~/Applications` is quit and removed,
and a login item from it now starts the new copy. The app then installs its helper and the status lines when it
starts, as above.

The script signs the app on your Mac with a certificate of your own, made once: **Agents Tray Local Signing**, a
self-signed code-signing certificate (10 years) whose key stays in your login keychain and can only be used, not
exported. Every later install signs with the same certificate, so updates keep the answer to the Terminal question.
Creating it asks once, in a dialog: your password to trust the certificate for code signing, for your user only. Only
`codesign` may use the key without asking. Without it (over SSH, where macOS cannot show those dialogs, a cancelled
dialog, or `--ad-hoc`) the app is signed ad hoc, like the archive's, and the script says so. Right after installing,
before the app starts, the script has macOS ask about Terminal (while Terminal runs, which it does when you install
from it) and about iTerm2 when it is installed and running: answer **Allow** (OK). Over SSH it does not ask.

| Option (`install-macos.sh`; `deploy-macos.sh --source <folder>`) | |
|---|---|
| `--apps <folder>` | put the app into another folder (default `/Applications`) |
| `--autostart` | start at login (a launch agent) |
| `--no-start` | do not start the app afterwards (it installs its helper at its first start) |
| `--ad-hoc` | sign ad hoc, without the local signing identity |

`bash scripts/deploy-macos.sh --uninstall` removes such an install (see [Uninstall](#uninstall)); uninstalling keeps
the certificate for the next install, and `--remove-signing-identity` (alone or with `--uninstall`) removes it and its
trust setting, as does `security delete-identity -t -c "Agents Tray Local Signing"`.

## Subscriptions

Claude's main subscription is Claude Code's own login (`~/.claude`). Others are long-lived tokens:

1. "+" in the card → "Get a token…" opens a terminal running `claude setup-token`.
2. Sign in with the other account in the browser (a private window keeps your main login).
3. Copy the token from the terminal, paste it into the form and give it a name.

The token is stored encrypted and readable only by your user account: DPAPI on Windows, AES-GCM with
a key in the macOS Keychain or the Linux Secret Service elsewhere. It reaches `claude` only through
the `CLAUDE_CODE_OAUTH_TOKEN` environment variable, never on a command line. A Claude Code
limitation: such a token can only make model requests (no Remote Control, no claude.ai connectors).

<img src="docs/screenshots/add-subscription-dark.png" alt="Adding a subscription" width="380">

### Codex subscriptions

Codex has no per-session token like Claude Code's: its login lives in its folder (`CODEX_HOME`).
So the main Codex subscription is the Codex CLI's own folder (`~/.codex`, or `CODEX_HOME` when you
set it), and every other one gets a Codex folder of its own in the data folder,
`<data>/codex/<id>`, with its own sign-in, sessions and history.

1. Settings → Agents → Codex → "+" (or "+" in the card → Codex, once the main one is signed in).
2. Name it and tick what its folder starts with, copied once from the main folder: `config.toml`
   (model, MCP servers, trusted projects), `AGENTS.md`, `skills`, `prompts`, `rules` (only what the
   main folder has is offered). These are plain copies: Codex rewrites `config.toml` by replacing the
   file, which would quietly turn a link into a copy.
3. "Add and sign in" opens a terminal with `codex login` for that folder: sign in with the other
   ChatGPT account in the browser (a private window keeps your main login; the terminal shows the
   link).

New agents on it run `codex` with `CODEX_HOME` set to its folder; resuming a session runs it in the
folder that holds the session. The card tells which subscription a running `codex` belongs to from
the `CODEX_HOME` in that process's environment, so sessions started by hand count too. Codex's own
`/resume` picker shows only the sessions of the subscription it runs on; the card's history shows all.
Removing a Codex subscription asks whether to keep its folder (adding one with the same name later
picks up its sign-in and history) or to delete it with its sign-in and history.

### Antigravity subscriptions

The Antigravity CLI keeps its Google login in one entry of the system's credential store
(`gemini:antigravity`), shared by every `agy` of your user account, and has no setting for a second
one. It does keep the login in a file in its folder when it runs over SSH, and it takes its folder
from a flag it does not list in its help, `--gemini_dir`. So the main Antigravity subscription is the
CLI's own login and folder (`~/.gemini`), and every other one gets a folder of its own in the data
folder, `<data>/agy/<id>`: new agents on it run `agy --gemini_dir=<folder>` with
`SSH_CONNECTION=127.0.0.1 0 127.0.0.1 22`, and its login, conversations and settings stay there.

1. Settings → Agents → Antigravity → "+" (or "+" in the card → Antigravity, once the main one is
   signed in). The form states the risk to your Google account; adding is your decision.
2. Name it and tick what its folder starts with, copied from the main folder: `settings.json`
   (trusted folders, model) and the MCP servers (`mcp_config.json`). Its `settings.json` gets the
   status line either way, so the card shows its state and limits.
3. "Add and sign in" opens a terminal with `agy` on that folder: sign in with the other Google account
   in the browser (a private window keeps your main login).

What follows from the way it works:

- `agy` and the commands it runs see `SSH_CONNECTION`; some tools behave as over SSH (no browser
  opened, prompts in the terminal), and `agy` may print terminal escape sequences it would not
  otherwise.
- Start such a subscription only from the tray: opened by hand without `SSH_CONNECTION`, `agy` may move
  the login from the file into the shared entry and replace your main login there.
- `--gemini_dir` and the SSH detection are not documented and may change with an Antigravity update.
- The card tells which subscription a running `agy` belongs to from the `--gemini_dir` on its command
  line, which the status line records too. Removing one asks whether to keep its folder or delete it
  with its sign-in and conversations.

## Codex and Antigravity

Both are picked up when their CLI is installed (its executable is found, or its data folder exists),
and both can run on several subscriptions (above).

- **Codex CLI** needs nothing configured. Every interactive `codex` process is a session, matched to
  the session file Codex writes (`sessions/…/rollout-*.jsonl` in its subscription's folder) by
  folder and start time. Title (`/rename` name, else the first prompt), context fill, working / idle
  and the 5-hour and weekly limits come from those files. Codex writes no record of a pending
  approval, and its session file appears only after the first prompt — until then the row shows
  the folder.
- **Antigravity CLI** (`agy`) reports through a status-line command, the documented extension point:
  the installer adds `agents-tray-cli statusline --agent antigravity` to
  `~/.gemini/antigravity-cli/settings.json` with `stack_with_default`, so the CLI's own status line
  stays. From it come title, working / idle / needs approval, context fill and the quota of both
  pools. An `agy` started without it is listed with its folder only. A subscription's own folder gets
  the same status line when it is added.
- **Gemini CLI** is not supported: since June 2026 it serves Gemini Code Assist Standard/Enterprise
  only, and personal Google accounts (free, AI Pro, AI Ultra) use the Antigravity CLI.

## Where the limits come from

From what each agent itself reports — no requests of the app's own, no tokens read:

- **Claude Code:** its status line. The installer sets `statusLine` in `~/.claude/settings.json` to
  `agents-tray-cli statusline`. After every reply Claude Code passes it the `rate_limits` and the
  context fill; the helper saves them and prints nothing, so the status line stays empty.
- **Codex:** the `rate_limits` Codex writes into its session files after each model response, read
  per subscription from its own folder.
- **Antigravity:** the `quota` the CLI passes to its status-line command on every change of state,
  kept per subscription by the folder `agy` runs on.

The numbers therefore update while a session runs on that login; between sessions the card shows
the last values and the reset time.

## Settings

"Settings…" in the tray menu or the gear in the card opens them in a window centred on the screen;
Esc closes it (on macOS also Cmd+W). The pages are
listed on the left under a search box: typing keeps the pages that have a match and marks it (labels,
options and keywords, in English and Russian whatever the interface language).

- **Appearance & Behavior**: language; **Tiles** (how the card shows the subscriptions, and a table of every
  subscription with a check box to show its tile and its background colour); system settings (the data folder, with
  "Open").
- **Agents › Subscriptions**: pick an installed agent; the table lists its subscriptions with name and plan; the
  marked one is the default. "+" on Claude opens a new subscription's form under the table (a name and
  a `claude setup-token` token; "Get a token" opens a terminal for it); on Codex and Antigravity it signs
  the main subscription in, then opens the form for another one (a name and what to copy from the main
  folder; for Antigravity also the risk). Subscriptions are renamed in place (✎ or a double click;
  Enter saves, Esc cancels) and removed (all but the main one).
- **Agents › Installations**: every install of the agent, its version, which one the tray starts, switching versions and
  freezing updates, and installing an agent that is missing (see [Agent versions](#agent-versions)).
- **Agents › Configurations**: named launch configurations — flags and environment variables — per agent and per
  subscription (see [Launch configurations](#launch-configurations)).
- **Folders**: the default folder, "Last used" (the folder the last new agent started in) or "Always
  this folder" (the current one, or another via "Choose folder…").
- **Terminal** (Windows): new agents and resumed sessions in a new Windows Terminal window or in a
  tab of the last one. On Linux: the terminal emulator they open in (a name on PATH or a full path); empty, the hint
  names the one picked automatically.
- **Session history**: the project folders, each with a check box to pin its tab and one to show it in the history
  (unticked, the folder and its sessions leave the history); "Add folder…" adds one the history has not read yet.
- **Keyboard shortcuts** (Windows): open or close the card, start a new agent (the selected tile's,
  in the default folder) and open the session history. Click a shortcut's box and press the keys
  (Ctrl, Alt or Win with a letter, digit, F-key, arrow, Space, Home/End, PageUp/PageDown,
  Insert/Delete or `` ` ``); Esc cancels, × clears. A shortcut another app holds is marked. On Linux
  bind `agents-tray --show` in the compositor instead.

<img src="docs/screenshots/settings-dark.png" alt="The settings window: a search and the pages on the left, the agents page on the right" width="760">

<img src="docs/screenshots/settings-tiles-dark.png" alt="The tiles page: the view, and every subscription with a check box and a background colour" width="760">

The settings and the subscriptions are kept in `agents-tray.db` in the data folder, a SQLite database the app's
backend (`agents-tray-backend`, started by the app) writes; change them in the app. `agents-tray-cli run` asks the
running backend for what a launch needs and reads the database itself only when the app is not running. A save is all or nothing; a file that turns out not to be a
database is moved aside (`agents-tray.db.corrupt-<time>`) and the settings start over. To look inside:
`sqlite3 agents-tray.db "select * from general_settings"` (macOS has `sqlite3`; `winget install SQLite.SQLite`,
`apt install sqlite3`), with the app quit before editing anything.

| Table | Holds |
|---|---|
| `general_settings` | the language, the Windows Terminal target (`newWindow` / `newTab`), the Linux terminal emulator, the default agent, the pinned folder new agents start in (none: the last folder, else home), the last folder (resumed sessions and sign-ins do not count), the subscription view (`tiles`, `icons`, `list`; none: by their number) |
| `hotkeys` | the global shortcuts (Windows): `toggleCard`, `newAgent`, `history`, each like `Win+Ctrl+Alt+Shift+A` |
| `tile_looks` | each subscription tile's look that differs from the default: hidden, colour (`red`, `orange`, `yellow`, `green`, `teal`, `blue`, `purple`, `pink`, `gray`) |
| `history_folders` | the session history's pinned and hidden project folders |
| `pinned_sessions` | the sessions pinned to the top of Recent, with what resuming needs |
| `agent_versions` | per agent, the install the tray starts and the version its updates were frozen at |
| `launch_agents`, `launch_configs`, `launch_arguments`, `launch_variables`, `launch_choices` | the launch configurations: each agent's default, the configurations with their flags and variables (plain text: keep tokens out), each subscription's own choice |
| `accounts`, `default_accounts` | the subscriptions (Claude tokens encrypted: DPAPI on Windows, AES-GCM with the key in the Keychain / Secret Service on macOS / Linux) and each agent's default |

Updating from 0.8.0 or earlier imports `config.json` and `accounts.json` once, at the first start, and renames them to
`config.json.imported` and `accounts.json.imported`; to go back to 0.8.0, rename them back.

| | Data folder (settings, subscriptions, status-line records, logs) |
|---|---|
| Windows | `%LOCALAPPDATA%\AgentsTray` |
| macOS | `~/Library/Application Support/AgentsTray` |
| Linux | `$XDG_DATA_HOME/AgentsTray`, else `~/.local/share/AgentsTray` |

The card's language follows the menu (English / Русский):

<img src="docs/screenshots/card-ru.png" alt="The card in Russian" width="380">

## Agent versions

Settings → Agents → Installations. At start the tray looks for every install each agent's documentation describes:
Claude Code's native installer, npm, Homebrew (`claude-code`, `claude-code@latest`), WinGet, apt / dnf / apk and the old
`~/.claude/local`; Codex's standalone installer, npm, bun, Homebrew and WinGet; the Antigravity CLI's install script,
Homebrew (`antigravity-cli`) and WinGet; anything else on PATH counts as "other". Versions are read from the
installers' files (only the Antigravity CLI and unknown binaries are asked with `--version`, its updater off).

- **Found on this computer**: the table shows how each was installed, its version and its path; the radio picks the
  one the tray starts, PATH marks the one a terminal runs.
- **Install**: an agent without installs (marked "not installed" in the agent select) can be installed from here with
  one of the methods its documentation gives: its own installer (recommended; `curl -fsSL https://claude.ai/install.sh
  | bash`, Codex's `install.sh | sh`, the Antigravity CLI's `install.sh | bash`, or their `install.ps1` in PowerShell on
  Windows), npm (Claude Code, Codex), Homebrew (macOS) or WinGet (Windows). "Install…" opens a terminal that shows the
  command first, runs it and says what it found; the page shows the new install a few seconds later. When no agent is
  installed at all, the card shows no tiles and no "New agent", only "Open Installations".
- **Uninstall**: "Uninstall…" removes the install selected in the table, after asking: a package manager's own
  command (`npm uninstall --global`, `bun remove --global`, `brew uninstall --cask`, `winget uninstall`) in a terminal,
  or, for an agent's own installer, exactly its files (Claude Code: `~/.local/bin/claude` and `~/.local/share/claude`;
  Codex: `~/.codex/packages/standalone` and its `codex` link; the Antigravity CLI: its `agy`, on Windows
  `%LOCALAPPDATA%\agy`). The line above the button says which. Settings, sign-ins and sessions stay; a distribution
  package (apt, dnf, apk) is left to its package manager.
- **Version**: the selected install moves to another version in a terminal that shows the command first:
  `claude install <version>`, `npm install --global --prefix <its prefix> <package>@<version>`, `bun add --global`,
  `winget install --version`, or Codex's own installer with `--release`. Homebrew keeps only a cask's newest version
  and distribution packages pick theirs in their package manager, so those say so. The list comes from the npm
  registry (Claude Code, with its latest and stable channels), Codex's GitHub release tags and the Antigravity CLI's
  manifest, fetched when the page opens and kept for an hour. The Antigravity CLI publishes no way to pick a
  version: its older builds come from the winget-pkgs manifests (Windows) and from builds the tray has seen; the tray
  downloads the build, checks its hash, keeps the replaced binary (the five newest, in `<data>/versions/antigravity`)
  and swaps it, so going back needs no download.
- **Updates**: "Freeze updates" writes `DISABLE_AUTOUPDATER=1` into `~/.claude/settings.json` (Claude Code stops
  updating itself; `claude install` keeps working), `check_for_update_on_startup = false` into every Codex folder's
  `config.toml` plus the app-server daemon's updater switch, or `AGY_CLI_DISABLE_AUTO_UPDATE=true` into your user
  environment (Windows user variables, `~/.config/environment.d/agents-tray.conf` on Linux, a marked block in
  `~/.zprofile` on macOS) and into every agent the tray starts. A frozen agent that moved on anyway is flagged, with
  "Switch back" and "Keep".

`agents-tray-cli versions` prints what the page sees; `agents-tray-cli install --agent <agent> --method <method>` is what
"Install…" runs, `agents-tray-cli uninstall --agent <agent> --install <path>` what "Uninstall…" runs;
`agents-tray-cli --help` lists every command.

<img src="docs/screenshots/settings-versions-dark.png" alt="Installations: the installs of Claude Code, the version to switch to and the freeze" width="760">

## Launch configurations

Settings → Agents → Configurations, like an IDE's run configurations. Each agent has named configurations: flags
(picked from the agent's own `--help`, with descriptions, or any other flag) and environment variables (Claude Code's
documented ones, or any other), the command line they add shown under them. Every agent starts with ready-made
configurations (Plan, Accept edits, Auto, Remote Control, read-only sandbox, web search…), none of them used until
you pick one; "New configuration…" adds an empty one or another copy of a preset.

The radio marks the agent's default; a subscription can start with a configuration of its own (the table under it,
a tile's right click, the configuration in a tile's details, or the arrow next to "New agent"). New agents and
resumes run with it (`agents-tray-cli run --config <id>`); sign-ins never do. Flags the tray sets itself (resume,
print mode, the folder, the subscription's folder) and values with characters a terminal would read (`" & | < > ^ % !`)
are refused.

The page also lists what the tray sets in the agent's process itself — Claude's subscription token and id, Codex's
`CODEX_HOME`, the Antigravity CLI's `SSH_CONNECTION` (which makes a subscription besides the main one keep its sign-in
in a file of its folder) and its update freeze. They exist only in that session's process and are gone when it ends.

<img src="docs/screenshots/settings-configurations-dark.png" alt="Configurations: Claude's configurations, the default's radio and each subscription's own" width="760">

## Uninstall

Remove the status lines first, then the app. The data folder (above) is kept unless you delete it.
On Windows the archive's installer does all of it. On macOS the source installer's `deploy-macos.sh` does, also for
an app installed from the archive (it asks for `sudo` when `/Applications` needs it); or remove it by hand, below.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\agents-tray\install.ps1 -Uninstall
```

```bash
bash scripts/deploy-macos.sh --uninstall
bash scripts/deploy-macos.sh --uninstall --remove-signing-identity   # a source install's signing certificate too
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
"/Applications/Agents Tray.app/Contents/MacOS/agents-tray" --exit
rm -rf "/Applications/Agents Tray.app"           # with sudo when the bundle is not yours
rm -rf "$HOME/Applications/Agents Tray.app"       # where 0.7.0 put it
rm -f "$HOME/Library/Application Support/AgentsTray/bin/agents-tray-cli"
rm -f ~/Library/LaunchAgents/app.agentstray.tray.plist        # a source install's login item (--autostart)
security delete-identity -t -c "Agents Tray Local Signing"   # a source install's signing certificate, key, trust setting

# Linux
~/.local/lib/agents-tray/current/agents-tray-cli uninstall-statusline --command-path ~/.local/lib/agents-tray/current/agents-tray-cli
~/.local/lib/agents-tray/current/agents-tray-cli uninstall-statusline --agent antigravity --command-path ~/.local/lib/agents-tray/current/agents-tray-cli
~/.local/lib/agents-tray/current/agents-tray --exit
rm -rf ~/.local/lib/agents-tray ~/.local/share/applications/agents-tray.desktop ~/.config/autostart/agents-tray.desktop
```

## Development

```powershell
dotnet test backend\tests\AgentsTray.Core.Tests                            # Core: logic, files, commands per OS
dotnet test backend\tests\AgentsTray.Cli.Tests                             # the CLI, unit and as a process
dotnet test backend\tests\AgentsTray.Cli.IntegrationTests                  # the CLI's download, needs Docker
dotnet build frontend\windows\src\AgentsTray.WinUI -p:Platform=x64              # Windows client (WinUI 3)
dotnet test frontend\windows\tests\AgentsTray.WinUI.Tests -p:Platform=x64       # its unit tests
dotnet test frontend\macos\codegen\AgentsTray.SwiftGen.Tests                     # the generated Swift is up to date
agents-tray --screenshots docs\screenshots                                 # the README images, made-up data (Windows, macOS)
agents-tray --render-icons <folder>                                        # every tray icon state
scripts\package-windows.ps1 -OutDir <folder>                               # the Windows release archive
```

The Linux client is Python (`frontend/linux`, its conventions in `frontend/linux/README.md`). Its checks run on any
OS with Python 3.12+; the client itself on Linux, with the system's PyGObject and a helper and backend built beside it:

```bash
cd frontend/linux
python3 -m venv .venv && .venv/bin/pip install pytest pyright ruff && .venv/bin/pip install --no-deps pygobject-stubs
.venv/bin/python -m pytest                       # unit tests (the GTK ones skip without PyGObject)
.venv/bin/python -m pyright                      # strict types
.venv/bin/python -m ruff check && .venv/bin/python -m ruff format --check
.venv/bin/python tools/gen_models.py --check     # the protocol models match the C# types (needs the .NET SDK)
.venv/bin/python tools/gen_texts.py --check      # the text tables match the MAUI client's Strings*.resx
# run it from source on Linux: the helper and the backend in <bin>, then the client with the system's python3
dotnet publish ../../backend/src/AgentsTray.Cli -c Release -r linux-x64 --self-contained false -o <bin>
dotnet publish ../../backend/src/AgentsTray.BackendHost -c Release -r linux-x64 --self-contained false -o <bin>
AGENTS_TRAY_BIN=<bin> PYTHONPATH=src python3 -m agents_tray
```

```bash
bash scripts/package-linux.sh <folder> x64       # the Linux release archive (builds on any OS)
bash scripts/package-macos.sh <folder> arm64     # the macOS release archive (on a Mac)
swift build --package-path frontend/macos        # macOS client (on a Mac; swift test runs its tests)
bash frontend/macos/scripts/build-app.sh <folder> debug   # macOS: Agents Tray.app from the package, helpers inside
bash frontend/macos/scripts/generate-protocol.sh # macOS: the Swift protocol models and texts again from the C# sources
open -n -W "/Applications/Agents Tray.app" --args --request-automation   # macOS: the Terminal question (answers in app-*.log)
codesign -d -r- "/Applications/Agents Tray.app"  # macOS: the requirement that permission is tied to
```

Architecture, decisions and the traps found so far are in `AGENTS.md`.

## Releases

GitHub Actions (`.github/workflows/ci.yml`, GitHub-hosted runners) runs only for tags, one OS per tag:
`win/X.Y.Z`, `linux/X.Y.Z` or `mac/X.Y.Z` (and on demand, with the OS picked from a list). For that OS
it runs build → Core tests → package (the release archive, installed into a scratch home as a smoke
test; on macOS the bundle, its signature and helper are checked), then puts the archive with its `.sha256`
into the version's one release, `vX.Y.Z` ("Agents tray X.Y.Z"). The first OS of a version creates that
release, which tags its run's commit `vX.Y.Z`; the others add their archives, and an archive of the same
name is replaced (a tag moved to a new build). The release's text is the version's section of
[CHANGELOG.md](CHANGELOG.md) and a table of the three archives, written again at every publish
(`scripts/publish-release.ps1 -NotesFor X.Y.Z` shows it). The version in the tag must equal `<Version>` in
`common/Directory.Build.props`:

```powershell
# after setting <Version>0.8.0</Version>, adding "## 0.8.0" to CHANGELOG.md and committing
git tag -a win/0.8.0 -m "Agents tray 0.8.0 (Windows)"          # or linux/0.8.0, mac/0.8.0
git push origin win/0.8.0
```

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md): use, change and share the code for any noncommercial
purpose — personal use, study, research, hobby projects, and noncommercial organisations; commercial
use needs the licensor's permission. The software comes as is, without any warranty, and its authors
are not liable for any damage from its use. Claude, Codex and Antigravity are trademarks of their
owners and are not covered by this license.
