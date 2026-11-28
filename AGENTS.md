# AGENTS.md — Agents tray

Guide for agents (and people) changing this repository. User-facing documentation, including
installation, is `README.md`; both files and the code comments are English (the app's texts are
English and Russian).

## What this is

A tray app for coding agents — Claude Code, OpenAI Codex CLI and Google Antigravity CLI — on
Windows, macOS and Linux: an agents panel (launch agents, subscriptions with 5-hour/weekly limits)
and a list of every active session of every agent (title, working/idle, context fill).

```
src\AgentsTray.Core       net10.0, pure logic + file access, fully unit-tested
  Platform\               HostOs, home folder, full-path rules per OS; MenuBarPlacement (the macOS card under its icon,
                          AppKit coordinates, the iPad idiom's scale)
  Agents\                 AgentKind (claude | codex | antigravity): codes, names, login ids; AgentLogins (signed in?)
  Sessions\               Claude: session files, transcripts, context math, scanner, process probes (Windows / portable)
    Codex\                rollout reader (meta, first prompt, tail facts, rate limits), rollout files, thread names, scanner
    Antigravity\          status-line parser, record store, scanner (records + agy processes + last_conversations.json)
    Processes\            working folder / arguments / parent / environment variables of another process
                          (PEB | /proc | libproc+sysctl), process lister, TUI-vs-background filter, ancestry
                          (the agent behind a helper)
  Usage\                  status-line input parser, per-session status store, per-account aggregation
  Accounts\               subscriptions (Claude, Codex, Antigravity; a default per agent), token protection: DPAPI |
                          AES-GCM + Keychain / Secret Service key, subscription folders (CodexHomes, AntigravityHomes;
                          FolderSeed with CodexHomeSeed / AgyHomeSeed: create with copies from the main folder, delete)
  Launch\                 claude / codex / agy locators, agent commands (resume flags, a launch configuration's flags and
                          variables), terminal commands per OS (wt / osascript+Terminal / Linux terminals; run, setup-token,
                          switch), session focus helpers (macOS tty + AppleScript, Hyprland), shell quoting; launch
                          configurations (LaunchConfig, per agent and per subscription), KnownFlags (each CLI's --help flags,
                          documented variables, reserved ones), LaunchConfigRules (checks, command line), LaunchPresets,
                          TrayVariables (what the tray sets itself); AutomationConsent (--request-automation: macOS's
                          Terminal / iTerm2 permission per target, read, asked once if undecided, osascript fallback)
  Versions\               InstallScanner (every documented install method per agent, versions from files) + InstallFinders,
                          CachedVersionProbe (--version once per file), VersionFeeds (npm / GitHub tags / agy manifest +
                          winget-pkgs, an hour), SwitchPlans (each method's command), AgyBinarySwap (download, hash, backup,
                          swap), UpdateFreeze (+ FreezeEditors, UserEnvironment), LaunchChoice, AgentVersions (wiring)
  Presentation\           CardRows (texts/values the card shows), CardDataLoader (+ History for the search),
                          SessionSearch (query terms, folder tabs, results), SettingsSearch (settings pages, index,
                          matches), DemoData (screenshots)
  Design\                 Palette (theme + accent -> tokens), RobotMark, AgentMarks + SvgPathData/SvgPathSimplifier, RingArc (tiles),
                          RowFit (widths of a row that must not grow past its space: ShrinkRow),
                          TrayIconRaster, PngEncoder, IconPreview
  Instance\               single instance: lock file + Unix domain socket (show / exit)
  Config\                 AppConfig (config.json), AppState (settings + subscriptions, save-then-publish),
                          FolderChoices (folder menu lists), Hotkey (shortcuts: parse/format, Windows key codes, checks),
                          AgentVersionPrefs + VersionChoices (versions page), LaunchConfigsJson
  Text\                   en/ru texts, plurals, durations, token counts
src\AgentsTray.Cli        agents-tray-cli: statusline [--agent antigravity] | run [--agent …] [--sign-in] [--config <id>] |
                          switch --agent … --install <path> --to <version> | versions | install-statusline |
                          uninstall-statusline (both with [--agent antigravity])
src\AgentsTray.UI         net10.0 MAUI library (Controls package, no UseMaui) shared by all heads:
                          card XAML (CardPage; SubscriptionsView, SearchView, SettingsView, RecentRowView, LimitView),
                          HistoryPage + SettingsPage (panel windows) + view models (CardViewModel, SessionSearchViewModel,
                          SettingsViewModel + .Search, .Hotkeys, .Versions, .Configurations), controls (LimitRings, AgentMarkView,
                          RadioMark, RadioRow, ShrinkRow (a row whose marked labels end in "…" instead of overflowing),
                          MatchLabel…), theme resources,
                          TrayController (+ .History, .Settings, .Sizing, .Screenshots), AgentActions,
                          IPlatformShell (what each head implements), Startup (switches --show, --exit, --screenshots,
                          --render-icons, --request-automation; single instance)
src\AgentsTray.App        MAUI head: net10.0-windows10.0.19041.0 (Platforms\Windows) + net10.0-maccatalyst (Platforms\MacCatalyst;
                          AutomationRequest: --request-automation through AEDeterminePermissionToAutomateTarget)
src\AgentsTray.App.Linux  MAUI head on the GTK4 backend (net10.0): GTK shell, StatusNotifierItem + DBusMenu over D-Bus,
                          workarounds for the backend's gaps (gesture bridge, Border sizes, card surface layout, Quit)
tests\AgentsTray.Core.Tests   xUnit (net10.0; Windows-only checks return early elsewhere)
scripts\install.ps1 | install-macos.sh | install-linux.sh   build from this clone, then deploy
scripts\publish-windows.ps1 | publish-macos.sh   dotnet publish of the app + CLI into one folder (Linux publishes inline)
scripts\deploy.ps1 | deploy-macos.sh | deploy-linux.sh   install a published folder (default: app\ beside the script);
                          the release archives carry them as install.ps1 / install.sh; deploy.ps1 and
                          deploy-macos.sh also uninstall; deploy-macos.sh puts the app into /Applications (sudo only
                          for the bundle, when needed), removes 0.7.0's ~/Applications copy, signs the bundle with the
                          local identity "Agents Tray Local Signing" (made once in the login keychain; ad hoc without
                          it; --ad-hoc, --remove-signing-identity) and has macOS ask about Terminal (open … --args
                          --request-automation) before it starts the app
scripts\package-windows.ps1 | package-macos.sh | package-linux.sh   release archives: app + install script
scripts\publish-release.ps1  CI only (PowerShell 7): archives + .sha256 -> the GitHub release of the tag (its text: the
                          version's section of CHANGELOG.md, then a line about the archive)
scripts\prune-artifacts.ps1  CI only: the repository keeps only the newest artifact of each platform
.github\workflows\ci.yml  tags win/X.Y.Z | linux/X.Y.Z | mac/X.Y.Z (and manual runs) only: select picks the OS, then its
                          chain build -> tests -> package (archive + smoke install) on GitHub-hosted runners; publish
                          attaches the archive to the tag's release
docs\screenshots\         README images, made with --screenshots (made-up data)
```

## Data flow

```
claude (any terminal) --writes--> ~/.claude/sessions/<pid>.json   (pid, sessionId, cwd, status busy|idle, name, procStart)
                      --writes--> ~/.claude/projects/<cwd-as-dashes>/<sessionId>.jsonl   (ai-title, usage, cwd)
                      --runs----> agents-tray-cli statusline  (stdin JSON: rate_limits, context_window, session_id)
                                     --> <data>/status/<sessionId>.json

codex (TUI process) --writes--> <CODEX_HOME>/sessions/YYYY/MM/DD/rollout-<time>-<threadId>.jsonl
                      (session_meta: id, cwd; turn_context: model; event_msg: task_started/task_complete,
                       token_count with last_token_usage, model_context_window and rate_limits; item_completed
                       UserMessage = prompts) and session_index.jsonl (/rename names); CODEX_HOME is ~/.codex
                       (or the user's CODEX_HOME) for the main Codex subscription, <data>/codex/<id> for the others
agy (TUI process)     --runs----> cmd /c | sh -c  agents-tray-cli statusline --agent antigravity  (stdin JSON:
                      conversation_id/title, cwd, agent_state, tool_confirmation_pending, context_window, quota)
                                     --> <data>/antigravity/<conversationId>.json  (+ pid of the agy ancestor and its
                                         --gemini_dir: <data>/agy/<id> for a subscription besides the main one)

tray "New agent" -> terminal running: agents-tray-cli run [--cwd <folder>] (--account <id> | --agent codex [--account <id>] |
                    --agent antigravity) [--resume <sid>]
   Windows: wt.exe -w new new-tab -d <folder> <cli> run …
   macOS:   osascript (Terminal.app "do script" with argv) "cd '<folder>' && exec '<cli>' 'run' …"
   Linux:   <terminal> [-e|--|…] <cli> run --cwd <folder> …   (no shell in between)
   run: drops inherited agent-session variables (Windows), finds the agent (AgentLocator); Claude: sets
        CLAUDE_CODE_OAUTH_TOKEN (non-main) and AGENTS_TRAY_ACCOUNT, writes launches/<claudePid>.json;
        Codex: `codex [resume <id>]`, with CODEX_HOME=<data>/codex/<id> for a subscription besides the main
        one (`codex login` with --sign-in); Antigravity: `agy [--conversation <id>]`, with --gemini_dir=<data>/agy/<id>
        and SSH_CONNECTION (login kept in a file there) for a subscription besides the main one; waits

TrayController every 10 s (2 s while the card is open), loading on a background thread:
   CardDataLoader -> SessionScanner (live session files + process probe + transcript facts + status record
                     + launch marker), CodexSessionScanner (codex processes ↔ rollouts, per Codex folder:
                     CodexHomes from the subscriptions), AgySessionScanner (per folder: live status records + other agy
                     processes) -> UsageAggregator (Claude records, Codex rate_limits per subscription,
                     Antigravity quota per subscription); card open: recent sessions of all three + RecentFolders
   -> CardViewModel (rows) and the tray icon (TrayIconRaster -> IPlatformShell.UpdateTray)

"History" in the Recent header -> its own window (Windows; in the card elsewhere) + CardDataLoader.History once, on a background thread (up to 500 finished sessions per
   agent, without the active ones; Claude title + first/last prompt, Codex name or first prompt, Antigravity
   title) -> SessionSearchViewModel; typing, tabs and pages filter in memory (SessionSearch): hidden project folders
   (config history) left out, pinned ones' tabs right after "All", pages of 30 (Pager: the ends, the current page and
   its neighbours, gaps as "…")
Recent = RecentList.Compose(the newest finished sessions, config pinnedSessions, the running ids): pins first, in
   the places of the others; a pin not among the newest shows what it remembers (title, folder, agent, subscription)

startup (background) -> InstallScanner.ScanAll -> app.log ("versions: …"); the card counts a found agent as installed
Settings › Agents › CLI Control -> scan every 5 s while shown + VersionFeeds (cached an hour) -> VersionsPage (Core)
   "Switch…" -> terminal: agents-tray-cli switch --agent … --install <path> --to <version> (the CLI scans again and
                only moves an install it finds; prints the method's command, runs it, reads the version back, waits)
   OK / Apply with a freeze -> UpdateFreeze (off the UI thread) -> config versions.<agent>.pinned
Launch -> LaunchRequest.ConfigId = the subscription's configuration (its own, else the agent's default) -> run --config
   <id> -> the CLI looks it up in config.json, checks it again (LaunchConfigRules) and adds its flags and variables
   (AgentCommand.For; Codex: resume <flags> <id>); the chosen install (config versions.<agent>.install) when it exists
```

Account of a session: launch marker > status record (AGENTS_TRAY_ACCOUNT) > main (Claude); Codex: the
subscription whose folder is the process's CODEX_HOME (read from its environment; without the variable
~/.codex; an unreadable environment counts as the main subscription; a folder of no subscription: no
account, no threads); Antigravity: the subscription whose folder is the agent's --gemini_dir (in its status record,
else on its command line; none = the main subscription; a folder of no subscription = no account).
Codex process ↔ thread, within the process's Codex folder: `codex resume <id>` on the command line > the
newest process of the thread's folder that started before the thread > for a process left without one,
the newest thread of its folder written since it started (resumed from the picker). No thread yet (no
prompt): a `codex-<pid>` row. Recent and history merge every Codex folder; each row keeps its
subscription, and Resume runs there.
Title: user-set session name > ai-title > first line of last prompt > derived name > folder.
Resume folder: the first `cwd` of the transcript (read from its first 2 MB), else the newest one.
Context: status line (exact) > transcript estimate (last main-thread usage / model window).
Alive: Windows compares procStart (a FILETIME) with the process start; macOS/Linux, where procStart's
format is unknown, require the process to have started before the session (`startedAt`).

State outside the repository (never commit, never reset without asking). `<data>` is
`%LOCALAPPDATA%\AgentsTray`, `~/Library/Application Support/AgentsTray` or `~/.local/share/AgentsTray`:

| Path | Holds |
|---|---|
| `<data>/config.json` | language, defaultFolder (pinned; absent = last), lastFolder, newWindow/newTab, terminalApp (Linux), defaultAgent, hotkeys (Windows), subscriptionView (tiles / icons / list; absent = by number), tiles (per subscription id: hidden, color), history (pinned / hidden project folders), pinnedSessions (id, agent, account, title, folder, lastActivity), versions (per agent: install, pinned), launchConfigs (per agent: items, default, subscriptions; an agent not listed gets the presets, an empty list stays empty) |
| `<data>/versions/` | feeds.json (version lists, an hour; Antigravity builds seen), probes.json (`--version` answers by file size and time), staging/ (downloads), antigravity/<version>/ (replaced agy binaries, five kept) |
| `~/.claude/settings.json` `env.DISABLE_AUTOUPDATER` | written by "Freeze updates" for Claude Code (backup `settings.json.bak-agents-tray-*`, one a day) |
| every Codex folder's `config.toml` `check_for_update_on_startup`, `app-server-daemon/settings.json` `updater.autoUpdateEnabled` | written by "Freeze updates" for Codex (the daemon's only where its package is installed) |
| `AGY_CLI_DISABLE_AUTO_UPDATE` in HKCU\Environment / `~/.config/environment.d/agents-tray.conf` / a marked block in `~/.zprofile` | written by "Freeze updates" for the Antigravity CLI |
| `<data>/accounts.json` | subscriptions (`agent` claude, the default when absent, or codex), `defaultAccountId` (Claude) and `defaultCodexAccountId`; Claude tokens DPAPI-encrypted (Windows) or `v1:` AES-GCM (macOS/Linux) |
| `<data>/codex/<id>/` | the Codex folder (CODEX_HOME) of a Codex subscription besides the main one: its sign-in, sessions, history, copied config; deleted only when the subscription is removed with "delete folder" |
| Keychain / Secret Service item `AgentsTray` / `token-key` | the AES key (macOS/Linux) |
| `<data>/status/`, `launches/` | status-line records (pruned after 14 days), launch markers |
| `<data>/instance/` | single-instance lock and socket |
| `<data>/logs/app.log`, `cli.log` | logs (1 MB, one rotation); never tokens |
| `<data>/bin/agents-tray-cli` | the CLI on macOS (the .app bundle stays sealed) |
| `<data>/antigravity/` | Antigravity status-line records, one per conversation (pruned after 14 days) |
| `<data>/agy/<id>/` | the folder (--gemini_dir) of an Antigravity subscription besides the main one: its login (`antigravity-cli/antigravity-oauth-token`), conversations, settings with the status line; deleted only when the subscription is removed with "delete folder" |
| `~/.claude/settings.json` | `statusLine` = this CLI (installer; backup `settings.json.bak-agents-tray-*`) |
| `~/.gemini/antigravity-cli/settings.json` | `statusLine` = this CLI `statusline --agent antigravity`, `stack_with_default` (installer, when agy is installed; backup as above) |
| login keychain: identity `Agents Tray Local Signing` (self-signed certificate; non-exportable key named "Imported Private Key" by `security import`, whose access list lets codesign use it) + its user trust setting for code signing | written once by deploy-macos.sh (macOS), reused by every install, kept on uninstall; `install.sh --remove-signing-identity` or `security delete-identity -t -c "Agents Tray Local Signing"` removes it |
| macOS TCC: Automation of Terminal / iTerm2 by `app.agentstray.tray` | macOS's own (System Settings → Privacy & Security → Automation), stored with the designated requirement of the signature it was granted to; `tccutil reset AppleEvents app.agentstray.tray` forgets it |

## Platform shells

`IPlatformShell` (AgentsTray.UI/Platform) is everything that differs per desktop. TrayController and
AgentActions only talk to it.

| | Windows (`WindowsShell`) | macOS (`MacShell`) | Linux (`LinuxShell`) |
|---|---|---|---|
| Tray | `Shell_NotifyIcon` v4 on a hidden top-level Win32 window (also gets theme broadcasts) | NSStatusItem via objc_msgSend, template image | StatusNotifierItem + DBusMenu (Tmds.DBus.Protocol), introspectable; registers again when the watcher appears (NameOwnerChanged); takes the panel's xdg-activation token for the card |
| Menu | Win32 `TrackPopupMenuEx`, uxtheme #135/#136 for dark mode | NSMenu attached for one `performClick:` | DBusMenu; the panel draws it, AboutToShow asks the controller for a fresh one; GNOME's AppIndicator extension opens it on a click and sends Activate (the card) on a double click |
| Card | AppWindow: no title bar, not in switchers, always on top, DWM round corners, DesktopAcrylicBackdrop | a panel (`CardPanel`): the scene's title bar hidden (again before every show), the NSWindow found by its `uiWindows` once Catalyst has made it (looked for every 100 ms after start), floating level, no window buttons, not closable / minimizable / movable, MoveToActiveSpace + Transient + FullScreenAuxiliary; shown with `makeKeyAndOrderFront:` + `orderFrontRegardless`, hidden with `orderOut:` (then `NSApp hide:` while the app is active, so the focus goes back); hidden when `NSApplicationDidResignActiveNotification` arrives (`CardDeactivated`) and on Esc (a `UIKeyCommand` on the app delegate) | undecorated, non-resizable GTK window sized through the card's surface (`CardSurfaceLayout`); the compositor places it |
| History, settings | panel windows: second MAUI windows, centred in the work area of the tray's monitor, dark caption per theme, Esc closes | inside the card (a second Catalyst scene is untested) | inside the card (a second GTK window is untested) |
| Shortcuts | RegisterHotKey on the tray's hidden window (WM_HOTKEY, `GlobalHotkeys`); recorded with a low-level keyboard hook (`HotkeyRecorder`) | none (Carbon hot keys untested) | none (Wayland): bind `agents-tray --show` in the compositor |
| Card menus ("+", the arrow's folders) | Win32 popup menu at the pointer, owned by the card | MAUI action sheet of the choosable entries | MAUI action sheet of the choosable entries |
| No maximize | card and panel windows subclassed (`NoMaximize`): non-client double clicks and SC_MAXIMIZE swallowed | size restrictions min = max; closable and minimizable taken out of the style mask (Cmd+W, Cmd+M and a title-bar double click do nothing) | — |
| Place | work-area corner next to the tray (`Shell_NotifyIconGetRect`) | size through UIKit (size restrictions + a geometry request that keeps the scene's origin), place through AppKit: `setFrameTopLeftPoint:` under the status item's window, on the screen of its menu bar (`MenuBarPlacement`), again after every `NSWindowDidResizeNotification` | none (Wayland) |
| Theme | registry: AppsUseLightTheme, EnableTransparency, DWM AccentColor, SystemUsesLightTheme | RequestedTheme + NSColor.controlAccentColor | RequestedTheme; the panel by desktop (`LinuxPanels`: GNOME's top bar is always dark) |
| Focus | AttachConsole → host window, UIA selects the WT tab | `ps -o tty=` → AppleScript over Terminal/iTerm2 tabs | ancestors of the pid ∩ `hyprctl clients` → `focuswindow pid:` |
| Permissions | none | TCC Automation for Terminal (new agents) and iTerm2 (focus): asked by install.sh right after installing (`--request-automation`, `AutomationRequest`), kept across updates by the local signing identity | none |

## Design code

Windows 11 look on WinUI tokens: Segoe UI Variable Text (caption 12, body 14, subtitle 20; strong
text in Segoe UI Semibold), 4 px grid, radius 4 for controls and 2 for bars, 4 px meters, 28 px icon
buttons, WinUI text/control/stroke colours for light and dark. The accent comes from the desktop,
shaded like the Windows 11 palette and softened toward the surface by `AccentSoftness` 0.25.
Colours come from `Core/Design/Palette.cs` and are published by `UI/Design/ThemeResources.cs` as
`<Token>Color` / `<Token>Brush` resources; XAML uses `DynamicResource` only. Sizes and text styles:
`UI/Design/Styles.xaml`. Never hard-code colours or sizes in views; add a token.

Controls are drawn by the app (CardButton, Meter, Glyph): native buttons and progress bars look too
different on WinUI, Catalyst and GTK. Icons are 12×12 stroke paths (`UI/Design/Icons.cs`).

The card is cut into sections by dividers across its whole width: the launch line, subscriptions, active sessions,
recent sessions and a footer with the gear. Each section header carries its section's actions on the right
(subscriptions: the view menu and "+"; active sessions: their number; recent: "History"). Spacings follow a golden
scale, 4 · 6 · 10 · 16 · 26 (twice the Fibonacci numbers, each about φ times the one before): rows sit 6 in from the
card's edge with their content 10 further in, and headers, the launch line, the tiles and the details take the same
10, so every text starts and every button ends on one line 16 from each edge (content width 348). Splits within it
follow φ too: a limit's label and percentage take 133 (348 / φ²), 82 : 51 between them; model pools sit in two
columns of 166, label and percentage taking 103 (166 / φ). The tokens are in `Styles.xaml` ("the card's grid").

Subscriptions are 76 px square tiles (`SubscriptionsView`): the agent's 22 px mark (`AgentMarkView`) inside
two 3 px rings in a 48 px square (`LimitRings`; outer 5-hour, inner weekly or else monthly; track in TrackFill, fill
in accent / caution / critical, round caps, clockwise from the top; under a 40 px box the rings get 2 px and the gap
1 px, so the mark keeps room). The view is chosen in the view menu of the section header or on the settings' tiles
page (tiles, icons, list or by number; config `subscriptionView`); by number `TileLayout` (Core, tested) picks up to 4
tiles, 5 to 16 square 37 px icons in two rows (8 fit a row, the longer first; 30 px rings, no name, the default's dot
in the corner), more a search box over a list. When the number grows past a limit of the current view (tiles past 4,
tiles or icons past 16) the card switches to the next view once and saves it; a view chosen afterwards stays until a
limit is crossed again. Tiles and icons are spread across the 348 width (gaps 14 and 7). Tiles past 4 turn pages of
4: dots (the current one in the accent) between two arrows under them; the page stays where it was turned and moves
to the selected tile's page only when the selection or the view changes. Icons past 16 scroll sideways under
`ScrollStrip`, the app's own 8 px scroll bar in a 14 px row that takes the pointer (a drag anywhere moves the thumb, a
click beside it pages; WinUI hides its own bar until the pointer comes near). The pages and the scroll bar share that
row, kept in every view, so the block keeps its size: the tile area is 76 + 14 high, and the list takes the height
of the tiles and the details together, the details staying in the layout unseen (mark, name, plan, both rings'
percentages; the search wants every word in the name, agent or plan). Names that do not fit end in "…": rows of a
name with its marks or plan are `ShrinkRow`s (the marked labels give way, the last first), and the details header keeps
the configuration button to `ConfigButtonMaxWidth`, so in Russian too the name keeps at least 83 of the 348.

A tile can be hidden and given a background (config `tiles`, by subscription id: `TileLooks`, Core, tested): from its
menu (right click: hide, background, tile settings) or the settings' tiles page (a table of every subscription with a
check box and a background swatch; the selected row's colours under it). A hidden tile leaves the card only: the
settings, the sessions and the tray menu keep its subscription; the view menu offers "Show hidden tiles (n)". The
colour fills a disc up to the tile's (or icon's) outer ring, under the inner ring and the agent's mark
(`LimitRings.Tint`); a list line puts the same disc behind its mark, and the settings' swatches are circles. The
colours are Windows' accent hues at a partial alpha (`TileColors`: 72 on light, 96 on dark), published as
`TileTint<Colour>Brush` and set from code as resources (`TileTint.Color` / `.Fill`), never on an element with hover or
selection triggers (a value set from code would outrank them). Turning a page slides the new tiles in by 26 from the
side it was turned to while they fade in (180 ms, `SubscriptionsView`). Claude's mark keeps its own colour (`AgentMarks`,
published as a resource like the palette), Codex and Antigravity use the text colour, so they turn white on dark and
black on light. A 6 px accent dot marks the default tile; the selected tile (the one "New agent" starts) and the
selected history tab get a 16×3 accent bar, which stays in the layout transparent so nothing shifts. The selected
tile's details list each window as label, percentage and reset time (`LimitView`, no bar: the rings are the bars);
model pools (Antigravity) stand side by side, each with its name and the time to the reset alone, so its details are
about as tall as one pool's. Every tile's details sit in one grid cell, only the selected one opaque and taking input,
so the area is as tall as the longest and switching tiles never resizes the card.

The settings window follows an IDE's (JetBrains): on the left a search box and the pages (12 px icon,
title, a 3×16 accent bar and strong text on the selected one, hover fill), a divider, on the right the
page under its title (subtitle size). Choices are `RadioRow`s (hover row, a radio mark drawn like
WinUI's — `RadioMark`: accent ring and dot when checked — text and an optional middle-truncated
detail); a search marks hits with the accent area behind the words (`MatchLabel`, start-aligned so the
mark hugs the text). A shortcut is a standard button showing its keys (accent while recording) with ×
beside it, kept in the layout when hidden so the boxes line up. In the card (narrow) the pages become
tabs above the page (`SettingsView.InWindow`).

The tree's Agents section has three pages: Subscriptions (below), CLI Control (the installs table with the tray's
radio and a PATH mark, the version select with "Switch…" and the line saying what it runs or why it cannot, the
freeze; built in Core by `VersionsPage`) and Configurations (the configurations table with the default's radio, the
subscriptions with their own choice, the selected configuration's name, flags and variables as rows whose editors
live across refreshes, so typing never rebuilds a row, the command line it adds, its problems, and the variables the
tray sets itself, read-only, tagged "session only"). A select can show a placeholder ("Add flag…") and a list wider
than itself; a long list scrolls and opens where there is more room.

The agents page is an IDE's table setting: a select picks the agent type, then a bordered table with a
toolbar ("+ − ✎"), column headers (default, name, plan) and rows (the default's `RadioMark`, a selection
fill under the hover fill; a double click renames). A rename turns the row into a text box with Save and
Cancel (the caret goes in, `FocusOnShowBehavior`); a new subscription's form is a control-filled box with a
hairline (`TreeForm`) under the table — Claude's (name, token) or Codex's (name, then a check box per item
to copy from the main Codex folder: `RadioRow` with `IsCheckBox`, drawn by `CheckMark` like WinUI's). A form
that opens is scrolled into sight as a whole once laid out (`ScrollReveal`), only when it opens: the
view models raise their flags on every refresh.

CardButton takes every colour from resources, "no fill" included: `HitFillBrush` (black at 1/255)
is invisible yet makes the whole box take the pointer, and a resource never outranks the hover fill
the way a value set from code does (that kept icon and text buttons from showing any hover).

The card is 380 wide, sized to its content up to the screen height. Its top is a 32 px title strip
drawn like a Windows 11 title bar (16 px mark, title in caption size, the session summary right;
nothing clickable: the window caption on Windows, see Traps); every panel starts below it. Under it
the launch line: what "New agent" starts and the default folder (a pin when pinned), then the buttons.
The mark is a robot head with big
antennas: `Core/Design/RobotMark` holds its geometry, both as XAML path data (header) and as the
inside test the tray icon rasterizer uses. In the tray icon the session-count badge takes the place
of the right antenna's ball (a badge in the bottom-right corner hid an eye at 16 px), separated by a
transparent ring; digits are drawn as rounded strokes (no font). Preview every state with
`agents-tray --render-icons <folder>`.

## Decisions

| Decision | Why |
|---|---|
| .NET MAUI, three heads over one UI library | One XAML card for every OS. MAUI targets Windows and Mac Catalyst; Linux runs on the GTK4 backend from dotnet/maui-labs (experimental, own head on plain net10.0). |
| UI library without UseMaui (Controls package only) | The Linux head consumes it and it builds without the MAUI workload. |
| Platform code behind `IPlatformShell`; pure parts in Core | MAUI has no tray API and no window placement on Linux; the command builders and parsers stay unit-testable on any OS. |
| Tray icon rasterized in Core (4×4 supersampling, stroke digits) | Same pixels everywhere: HICON on Windows, PNG template on macOS, ARGB32 IconPixmap for StatusNotifierItem. No graphics stack per platform. |
| Single instance via lock file + Unix domain socket | One mechanism on all three OSes (named events do not exist on Unix); `--show` and `--exit` travel over it. |
| Subscriptions as `claude setup-token` tokens via `CLAUDE_CODE_OAUTH_TOKEN` | One shared `~/.claude`; official env var; no swapping of credential files. |
| macOS/Linux tokens: AES-GCM, key in Keychain (`security`) / Secret Service (`secret-tool`) | The key reaches the store over stdin (`security -i`, `secret-tool store`), never a command line; the security tool creates the item, so app and CLI read it without a prompt. |
| Limits from the status line, not `/api/oauth/usage` | Documented input, no token handling, no extra requests. Cost: data only while a session runs on that account. |
| Codex: processes + rollouts, no hooks | Nothing to configure and no hook trust to approve (Codex silently skips untrusted user hooks until `/hooks` approves them). Cost: no "needs approval" state (Codex does not persist approval requests), status lags a rollout write. |
| Codex limits from rollouts, not `codex app-server` / `wham/usage` | The same documented-input rule as Claude: nothing runs in the background, no tokens read. |
| Antigravity: its status-line command | The only official feed of state, title, context and quota; its session files are internal SQLite/protobuf. Its FAQ forbids wrapping `agy` in third-party apps, so the app never runs `agy` in the background (no `agy -p /usage`). |
| Codex subscriptions as a Codex folder (`CODEX_HOME`) each: the main one is Codex's own, the others `<data>/codex/<id>` | Codex has no per-process token like `CLAUDE_CODE_OAUTH_TOKEN`: its login lives in its folder's `auth.json` (or a keyring entry keyed by that folder), and `codex login --with-access-token` writes that file, so a folder per subscription is the only way to run several at once. Cost: sessions, history and config are per subscription — the card merges sessions and history, and the config is copied once when the subscription is added. |
| A new subscription folder starts with plain copies the user ticks (Codex: config.toml, AGENTS.md, skills without `.system`, prompts, rules; Antigravity: settings.json, mcp_config.json, plus the status line always) | Codex rewrites config.toml by replacing the file (a project's trust, `/model`), which turns a link into a copy without a word; Windows symlinks need Developer Mode; Codex's SQLite state cannot be shared at all. A folder kept from a removed subscription keeps its own items. |
| A Codex session's subscription comes from CODEX_HOME in the process's environment | Folder and start time alone give a thread to the wrong process when two subscriptions work in one folder, and sessions started by hand count too. The environment is read like the folder and command line (PEB, /proc, KERN_PROCARGS2); only the asked variable is kept, and its value is never logged. |
| Removing a Codex or Antigravity subscription asks: keep its folder or delete it | The folder holds the subscription's sign-in and session history; keeping it lets the same name pick them up again. Deleting touches only `<data>/codex/<id>` or `<data>/agy/<id>` (a link loses the link only). |
| Antigravity subscriptions as a folder each (`--gemini_dir`, `<data>/agy/<id>`) with `SSH_CONNECTION` set | agy keeps its login in one credential-store entry per OS user (`gemini:antigravity`, not tied to its folder) and has no setting for another; it keeps the login in a file in its folder when it detects an SSH session (`SSH_CONNECTION`/`SSH_CLIENT`/`SSH_TTY`), and `--gemini_dir` (parsed, not in its help) moves that folder. Tested on Windows: the second login landed in the file, the main entry was not written. Cost: undocumented (an update may break it); agy and the commands it runs see an SSH session; a folder opened by hand without the variable may migrate its login into the shared entry. Patching agy or hooking its credential calls was weighed and left out (an unsigned binary that its updater replaces; DLL injection that antivirus software flags). The add form states the risk to the Google account. |
| No Gemini CLI | Enterprise-only since 2026-06-18; personal accounts moved to the Antigravity CLI. |
| An agent counts as installed when its executable or data folder exists | Agents not installed stay out of the card, the menu and the agent switch. |
| Linux terminals run the CLI directly (`run --cwd`) | No shell quoting at all; each terminal only differs in how it takes a command (`-e`, `--`, `start --`). |
| macOS/Linux do not drop CLAUDE_CODE_* variables | Agents start in a new terminal with a fresh login shell; settings from the shell profile look the same as inherited ones. |
| Card dialogs are alerts and an in-card panel, not extra windows | One window per platform (Catalyst scenes, GTK windows); the card stays open while a dialog or picker is up. |
| Subscriptions as tiles with limit rings around the agent's mark | Limits at a glance for every login; the mark tells the agent apart. The separate agent page this replaced was dropped. |
| Subscription views: square tiles in a row, square icons in two rows, a searchable list; any view for any number (the view menu, the settings' tiles page), switched once when a limit is reached; tiles past four turn pages, icons past sixteen scroll; the block keeps its size | With several subscriptions per agent the row outgrew the card. Tiles while four fit, icons for up to sixteen, then a list with a search, where finding one beats scrolling; some prefer a view whatever the number, so it is a choice, and reaching a limit changes it once instead of on every refresh. Pages keep the big tiles whole and say how many there are; a thin scroll bar was hard to grab. |
| Hidden tiles and tile backgrounds, per subscription (config `tiles`) | Not every subscription needs watching, and colours tell same-named ones apart ("Main" of three agents). Hiding is only the card's: the settings list every subscription, so a hidden one comes back there or from the view menu. The colour fills the disc inside the outer ring, not the whole tile: it marks the tile without competing with the rings, and the hue at a partial alpha sits on acrylic in either theme. |
| The card in sections, actions in their headers, spacing on a golden scale | One right edge for every button and number, one left edge for every text, and dividers between sections replace the loose "+" column, the margin differences and the footer that ran into the list. |
| The arrow next to "New agent" opens a menu, not an in-card panel | Picking a folder must not resize the card; the same native menu as the tray's (`TrayMenus.Folders`). |
| Default folder = pinned (`defaultFolder`), else the last new agent's folder (`lastFolder`), else home | Starting where one last worked needs no setting; a pin keeps one project fixed. The pin keeps the documented `defaultFolder` key, so a hand-set value stays pinned. Resumes and sign-ins do not move the last folder (their folder was not chosen); a last folder that is gone is forgotten on load, a pinned one is kept (starting there says it is gone). The lists come from `FolderChoices` (Core, tested); where the card has no menu the action sheet flattens the "Default folder" submenu. |
| "New agent" starts the selected tile; the settings set the default | Picking what to start is one click on its tile; the default (config `defaultAgent` + default subscription) still drives the tray menu, "Resume" of Claude sessions and the tile selected at start, and is chosen rarely, so it moved from a "Use" button on the tiles to the settings. The request comes from `AccountRow.NewAgentRequest`. |
| Settings in a panel window (Windows), in the card elsewhere; opened from the tray menu and a gear in the card's footer | The same pattern as the history (`IPlatformShell.PanelsInWindows`); the gear sits outside the card's scrolling, beside "…", since the title strip cannot take clicks. |
| Settings laid out like an IDE's: pages on the left, a search that keeps pages with a hit and marks it | Room for more settings than one scrolling page holds; the search finds a setting without knowing its page. Every term must appear in one entry (label, help, options and keywords in both languages, so either language finds it), case and ё/е aside; the index and the matching are in Core (`SettingsSearch`), tested. The page with a hit is selected only when the current one has none, and the page is shown whole, with the hits marked, as IDEs do. |
| Subscriptions are managed on the settings' agents page, a table per agent type: rename, remove, add, sign in | One place for the default and the names; the select shows which agent a subscription belongs to and "+" what adding means there (Claude: a token; Codex and Antigravity: the main sign-in, then another folder). Rows bind to shared editor objects (`RenameEditor`, `AddSubscriptionEditor`, `AddFolderEditor`) held by their items, so the rename happens in the row and the forms sit under the table without cross-scope bindings, and typing never rebuilds the table; every subscription has a name of its own; Esc stops an edit before it closes the window; confirmations and errors go to the settings window while it is the active one (`ICardHost.DialogPage`), not to the card. The card keeps "+" and remove for quick use. |
| The settings also show the language, the data folder and the Windows Terminal target | They existed only in the tray menu or in config.json; the pages give them a place. Linux's `terminalApp` stays in config.json (no Linux page tested). |
| Global shortcuts with RegisterHotKey; recording through a low-level keyboard hook | RegisterHotKey is the documented API and reports a shortcut another app holds. Recording must see Win+… combinations and keep them from the shell (Start menu, Win+E) and from other apps, wherever the focus is, which the window's key events cannot; the hook swallows every key while recording, ends on the first non-modifier key (Esc alone cancels), stops after 15 s or when the settings window loses focus, and after the chord waits at most 2 s for the modifiers' key-ups. Shortcuts need Ctrl, Alt or Win; the action ↔ id mapping and the key names are in Core (`Hotkey`, `HotkeyKeys`), tested. |
| Agent marks: Claude's from Simple Icons (CC0, taken from claude.ai), Codex's and Antigravity's drawn for this project; all simplified to absolute `M L C Z` in Core | Nothing in the repository carries a third-party licence or notice duty: Simple Icons is CC0, and OpenAI and Google publish their logos under brand rules, not a licence. The drawn marks are plain shapes (a rounded square with a `>_` prompt, a rising arch) that only name the agent. One path each in a 24×24 box, no image files per theme. Exported SVG uses the compact grammar (`4.7174-2.6471.079`, arc flags written together as in `013.046`) that XAML path parsers do not all read alike, and MAUI draws some arcs wrong (see Traps); `SvgPathData` parses it and `SvgPathSimplifier` resolves relative and shorthand commands and turns arcs into cubic curves, all unit-tested. |
| PolyForm Noncommercial 1.0.0 licence | Anyone may use, change and share the code for noncommercial purposes; commercial use needs the licensor's permission; the software comes as is and the licensor is not liable for its use. The text is the official one (SPDX `PolyForm-Noncommercial-1.0.0`); the licensor is the person named in its `Required Notice` line. |
| The main Codex and Antigravity tiles only once signed in; "+" signs in until then; their other subscriptions always show | Signed in = `auth.json` in Codex's own folder; for Antigravity its history, conversations, summaries or token file exist (its keyring entry is not read); either way limit data seen counts too. "+" opens `codex login` / `agy` in a terminal, then adds subscriptions (the settings' form). A subscription besides the main one was added on purpose, so its tile shows before its first limits arrive. |
| The card corrects its height from the laid-out page | AppWindow's client-size readback right after a resize is off by the caption height in some states, and MAUI's title bar can take 32 px; comparing the page's real height with the wanted one and resizing once by the difference works whatever ate the pixels (`TrayController.Sizing`, also used for screenshots). |
| Session history in its own centred window on Windows, in the card elsewhere | Room for the folder tabs and long titles, and it stays open while terminals come and go. macOS and Linux keep the in-card panel (fixed height 560, or the screen's) until a second window is tested there. |
| History in pages of 30; project folders pinned (tab first) or hidden (out of the history) per folder (config `history`), from a tab's menu or the settings' history page | A long history scrolled too far and its counter said only "N more"; pages say where you are. Some folders deserve a fixed place, others (scratch folders, experiments) only clutter the tabs and the results; hiding is the history's alone, Recent keeps them. |
| Session rows show a tip of their own on hover; the history resumes a session with a click on its row | A row has room for one line of details. MAUI's tooltip is plain text of any width, so the app draws its own (`SessionTipView` on a `TipLayer` over the page, shown by `HoverTip` after 0.5 s): a fixed 320 wide card in sections (the title in strong text, agent · subscription · state, the context with a real bar, the prompts, labelled facts, the folder), every field cut to its lines with "…". The layer asks for no room, so a tip never makes the card taller, and a tip is placed from its laid-out size (MAUI measures a view that has just been made visible again wrongly). The content comes from Core (`SessionTooltips`, tested); finished sessions carry their last context and model from the transcript, rollout or status record. In the history window resuming is what a row is for, so the whole row does it and the play button goes; the card keeps its button (bar and play triangle), since a click there is easy to make by accident. |
| Sessions pinned to the top of Recent (config `pinnedSessions`, with title, folder, agent and subscription) | A session one returns to often should not sink under newer ones. The pin keeps what resuming needs, so an old session stays one click away without reading the whole history; pins take the places of other sessions, so the card keeps its height unless there are more pins than places. |
| The search reads every session once per opening and filters in memory | Typing stays instant; the reading reuses the transcript and rollout caches. Prompts beyond the first and last (Claude) or the first (Codex) would mean reading whole transcripts; Antigravity keeps its prompts in internal SQLite, so only its title is searched. |
| `--screenshots` renders DemoData off-screen | README images without personal data and without driving the desktop. |
| Right click = menu; session actions: go to window, open folder, stop, resume | Platform conventions; the management a running session needs without switching to it. |
| Stop = Kill(entireProcessTree) after a confirm and an alive check | No PID reuse accidents; MCP servers and shells go with the session. |
| Releases are archives attached to GitHub releases, one per platform, each with the published app and the platform's deploy script as `install.ps1` / `install.sh`; no package feed | Installing needs no SDK, clone, package manager or administrator rights (macOS: only to write `/Applications`, see below), and a release costs no package storage. One deploy script per platform serves both the archive and the source installer, so there is one install path (parking or versioned folders, status line, start) to maintain. Updating = running a newer archive's script. |
| Windows archive framework-dependent (needs the .NET 10 Desktop Runtime, checked by `deploy.ps1`); Linux and macOS archives self-contained | The Windows Desktop runtime is a common, one-command install (winget); Linux distributions and macOS have no such standard runtime package, so those archives carry their own. |
| Releases only from tags, one OS per tag: `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z`, the version equal to `<Version>`; each tag gets its own release | A pushed commit never becomes a release by itself, and a fix for one OS ships without building (and paying for) the others. A release per tag always matches its tag's commit. The `select` job checks the tag before any build starts. |
| CI: the Linux build and the Windows chain (tests, package, publish) do not depend on each other | A Windows release does not wait for the Linux runner, and a broken Linux head does not hold it back. |
| CI on GitHub-hosted runners, only for tags (and manual runs); per OS a chain of jobs build -> tests -> package, the OSes independent | No own machine has to be up for a release, and pushes cost no runner minutes. Separate jobs show which stage of which OS broke and can be re-run alone; one OS never waits for another. |
| The SDK + workload folder cached; a chain's build job saves it, its tests and package jobs restore it; NuGet packages not cached | A hosted runner starts empty, so the SDK goes into its own folder that is restored whole (keyed by the SDK and workload set versions): measured on Windows, 12 s instead of 65 s. A tag run reads only its own and the default branch's caches, so the build job fills it for the rest of the chain. Restoring the 1.2 GB NuGet set from the cache took as long as downloading it. |
| macOS on the `xcode-27` preview image with Xcode 27.2 | The maui-maccatalyst workload of SDK 10.0.404 (Mac Catalyst SDK 27.2) needs Xcode 27.2, which no GA image carries yet; move to a GA image once one does. macOS minutes cost ten times Linux ones in a private repository, another reason to run CI only for tags. |
| Every platform job installs its archive into a scratch home (`HOME` / `-Target`) as a smoke test | Catches a broken archive or install script before a release; the GUI is not started (no display, no GTK on the runner). |
| CI keeps one artifact per platform, the newest; older ones are deleted after each upload | Artifacts count against the account's storage in a private repository; every release keeps its files. Artifacts of runs still in progress and of failed tag runs stay, so a publish job can still download (or re-run with) its own. |
| The macOS app goes to `/Applications`; sudo only for the steps that write the bundle there, and only when the folder or an older bundle is not the user's; the script refuses to run as root | Where Finder, Spotlight and Launchpad users look for an app. An administrator can usually write `/Applications` without a password; otherwise one prompt covers replacing the bundle (its quarantine mark and signature are dealt with as the user in a temporary copy first, see below). The CLI, the status lines, the login item and the app's process stay the user's (as root, HOME would be root's). 0.7.0's `~/Applications` copy is quit and removed and its login item repointed, so one copy remains. `--apps <folder>` keeps CI's smoke install inside its scratch home. |
| Uninstall removes the Startup shortcut only when it points at that install's exe | A test install into another `-Target` once took the real autostart shortcut with it. |
| macOS asks about Terminal right after installing: install.sh starts `open -n -W -g <app> --args --request-automation --answers <file>` before the app itself, then waits until that instance has gone before it opens the app | The question ("wants access to control Terminal") came at the first "New agent" or "Go to window", in the middle of work; granting it silently needs MDM. The switch is handled before the single instance (works while the app runs, never shows the card). It calls AEDeterminePermissionToAutomateTarget in the app's own process, first without asking (granted, denied, undecided, not running), then with `askUserIfNeeded` only for an undecided target: macOS names the app (started through LaunchServices it is its own responsible process), no Apple event reaches the terminal, and the answer is exact. Only running targets can be asked; Terminal is not started for it (that opens a window), iTerm2 only when installed. Where the function cannot be loaded or gives an unexpected status, an osascript child sends `count windows` (attributed to the app the same way). Answers go to app.log and, a line per target, into install.sh's `--answers` file (the app's stdout cannot carry them, see Traps); install.sh says "if macOS asks", since only the app knows whether it will. Not over SSH or without a terminal: nobody may see the question. When an agent's osascript later fails anyway (refused, or the question timed out), the app follows it to its end and says so (`AutomationConsent.FromLaunchFailure`). |
| The local install signs with a self-signed identity of its own, "Agents Tray Local Signing", made once in the login keychain; the release archive stays ad hoc | TCC keeps the Terminal grant with the designated requirement of the signature it was given to. An ad-hoc signature's requirement is its cdhash, so every update asked again. codesign's implicit requirement for a non-Apple certificate whose subject has no Organization is `identifier "app.agentstray.tray" and certificate leaf = H"<SHA-1 of the certificate>"` (Security's DRMaker: the leaf's hash; with an O and a one-certificate chain it says `certificate root`, the same certificate): no cdhash, identical for every signing with it, so updates keep the grant. Creation: LibreSSL (`/usr/bin/openssl`: RSA 2048, CN only, digitalSignature, codeSigning, CA:FALSE, 3650 days, a PKCS#12 that `security import` reads) in a `mktemp -d` folder under `umask 077`, removed on exit; `security import -x -T /usr/bin/codesign` (the key's access list then lets codesign use it without asking, and it gets no partition list: verified on macOS 26, so no `set-key-partition-list` and no keychain password); `add-trusted-cert -r trustRoot -p codeSign` for the user (a password dialog, once). Signing happens as the user in a temporary copy, by the identity's SHA-1 (no ambiguity), `--timestamp=none`, then sudo copies it into /Applications (sudo cannot use the user's keychain); the copy is verified and signed ad hoc where it lives if it does not verify. Any failure (SSH, a cancelled dialog, no login keychain) signs ad hoc with a warning and never fails the install; an identity that is not valid any more is replaced. Cost: codesign may use the key without a prompt, so a program running as the user could run codesign to sign itself as the app and inherit its Terminal grant, as with any signing key kept on the machine. CI has no identity. |
| Every install an agent's documentation describes is found at start, versions read from the installers' files | Agents get installed several ways at once (native and npm, standalone and npm, a WinGet copy) and only one runs from a terminal; the tray shows them all and lets one be the tray's. Reading files costs nothing; only the Antigravity CLI (no version anywhere on disk) and unknown binaries are run with `--version`, once per file, with the updaters off. |
| Version lists from public feeds when the page opens, an hour in a cache | A switch needs versions the disk does not hold. npm for Claude Code (with its channels), Codex's GitHub tag refs (650 KB; its npm document is 5.8 MB, its releases list 16 MB), the Antigravity CLI's manifest (latest only) plus winget-pkgs. Nothing runs in the background. |
| A switch runs the install method's own command in a visible terminal, through `agents-tray-cli switch` | The documented command for each method, its questions (sudo, UAC, consent) and errors in sight; the CLI scans again and moves only an install it finds, so a path from the app cannot be anything else. |
| Antigravity CLI versions switched by swapping its binary: winget-pkgs URLs and seen manifests, hash checked, the old binary kept | Google publishes no way to pick a version (its script refuses a reinstall, the manifest names the latest only). The user chose this unofficial path; a kept binary makes going back download-free. |
| Freeze = `DISABLE_AUTOUPDATER` (Claude), the update check and the daemon's updater (Codex), `AGY_CLI_DISABLE_AUTO_UPDATE` (agy, also in the user environment); the state is read back from those places | The documented switches. `DISABLE_UPDATES` would block `claude install` too; `autoUpdates: false` in `~/.claude.json` is ignored on native installs (the installer writes it with `autoUpdatesProtectedForNative`). agy has no setting, so a run from the user's own terminal needs the variable in the user environment. |
| Launch configurations per agent, chosen per subscription, run with `run --config <id>` | Like an IDE's run configurations: several named sets, one the agent's default, a subscription free to use another. The CLI reads them from config.json, so no flag or value travels through wt/osascript quoting, and checks them again before use. |
| Known flags from each CLI's `--help`, other flags allowed; flags the tray sets and shell characters refused | The help texts give descriptions and value kinds (a switch, a value, a choice, an optional value joined with `=`); an npm `.cmd` launcher re-parses the line in cmd.exe, so `" & \| < > ^ % !` cannot reach it. |
| Presets fill an agent's configurations until it has its own; none is the default | Useful sets are there from the start without changing any launch; an agent's emptied list is kept, so they do not come back. |
| The tray's own variables shown read-only on the configurations page | A configuration cannot set them, and the Antigravity CLI's `SSH_CONNECTION` changes how agy behaves: the page says what each is for and that it lasts only the session. |

## Traps found

- **Inherited session environment (Windows).** A process started from inside a Claude Code session
  carries `CLAUDECODE`, `CLAUDE_PID`, `CLAUDE_CODE_SESSION_ID`, `CLAUDE_CODE_CHILD_SESSION`… A claude
  started with them believes it is a child session ("Transcript saving is off", no session file).
  Codex sets `CODEX_THREAD_ID`, `CODEX_SANDBOX`… for its tools, Antigravity `ANTIGRAVITY_*` and
  `PLUGIN_ROOT`/`PLUGIN_DATA`. Windows Terminal passes the caller's environment to the new tab.
  `ClaudeCommand.VariablesToDrop` removes them all (unless set persistently) in the CLI and the app;
  the installer starts the app through `explorer.exe`.
- **Codex rollouts are paginated since 0.169:** no `user_message`/`agent_message` events; prompts are
  `event_msg` `item_completed` with a `UserMessage` item (whose text may carry a "## My request:"
  preamble). `token_count.rate_limits` holds the last limit family Codex heard of — keep only
  `limit_id` `codex`; tell windows apart by `window_minutes` (under a day 5-hour, under 20 days weekly,
  longer monthly: the free plan has only a 43200-minute window); `used_percent` can pass 100. A rollout is
  created lazily (first prompt); old ones may become `.jsonl.zst` (skipped). Day folders use local time.
- **npm's codex on Windows** is `codex.cmd` → `node codex.js` → `codex.exe` (a child; node stays). The
  scanner lists `codex.exe`; `run` starts the shim (ids are checked, so the .cmd re-parse is safe).
- **A process's folder on Windows** is only in its PEB: `WindowsProcessInspector` reads
  `RTL_USER_PROCESS_PARAMETERS` (CurrentDirectory 0x38, CommandLine 0x70, Environment 0x80 with
  EnvironmentSize 0x3F0) with query-limited + VM-read rights. The folder ends with `\` (trimmed). The
  environment is the one the process started with (UTF-16 `NAME=value` entries; `=C:=C:\…` entries have no
  name). 32-bit targets are skipped.
- **macOS KERN_PROCARGS2** carries the environment after the arguments, up to an empty string (Apple's
  own `executable_path=…` strings follow it); untested on a Mac — an unreadable environment counts as the
  main Codex subscription.
- **Antigravity runs the status-line command through `cmd /c` (Windows) / `sh -c`**, at most every
  300 ms, killed after 5 s, disabled after 30 failures; the helper finds `agy` as the first ancestor
  of that name. `agy` also runs as `--bg-updater`, `--hub` (IDE), `acp`, `remote-control` and in print
  mode — `AgentProcessFilter` drops those. Homebrew's cask runs it as `antigravity`.
- **agy's login store** is one credential entry per OS user: Windows Credential Manager
  `gemini:antigravity` (user `antigravity`), the macOS Keychain and the Secret Service the same pair. A file
  (`<gemini dir>/antigravity-cli/antigravity-oauth-token`) is used when agy detects SSH, WSL, a container,
  Termux or no D-Bus session — the log says "Using file-based token storage because SSH session detected".
  `agy --version` returns before flags are parsed (an unknown flag passes); check a flag with `agy <flag> help`.
  agys, a third-party profile switcher for macOS/Linux, strips the SSH variables because in SSH mode agy probes
  the terminal and escape sequences can leak into the output.
- **MAUI's title bar on Windows.** MAUI draws its own title bar (`AppTitleBarContainer`, 32 px) and
  keeps the page's NavigationView `ContentGrid` 32 px below it, even with the presenter's title bar
  off. `WindowRoot.HideMauiTitleBar` collapses the one and zeroes the other's margin, and watches
  both properties: MAUI sets them again later (activation, resizing), which left an empty strip
  above the card and its bottom scrolled out of view.
- **AppWindow.ResizeClient without a title bar** makes the client 31 px taller than asked (it still
  counts a caption); `WindowsShell.Place` measures and takes the difference back off.
- **MAUI activates its first window on Windows.** The card is moved off-screen when it is styled,
  then hidden on the first activation, so nothing flashes at startup.
- **Acrylic needs transparent WinUI backgrounds** down to the page; stop at MAUI's `ContentPanel`, or
  the card's own veil disappears.
- **Semibold:** WinUI does not resolve "Segoe UI Variable Text Semibold" and MAUI has no 600 weight;
  strong text uses the Segoe UI Semibold family.
- **Name clashes in WinUI code:** MAUI's global usings bring `Border`, `Brush`, `Visibility`,
  `PropertyCondition`…; use aliases. A namespace `…Platforms.Windows` would hide WinRT's `Windows.*`,
  hence `AgentsTray.App.WinUI` / `.Mac`.
- **Shapes.Path is sealed**; Glyph, MarkView and AgentMarkView wrap one in a ContentView.
- **Arcs on Windows:** MAUI flattens an SVG arc whose radius is a hair too small for its end point
  (the spec says to scale it up) into NaN; Direct2D then fails with `D2DERR_BAD_NUMBER` (0x88990011)
  and the app dies with 0xC000027B in Microsoft.UI.Xaml.dll. An earlier Codex mark had such an arc,
  hence `SvgPathData.Simplify` (arcs become cubic curves before MAUI sees them); keep it for any mark.
- **A value set from code outranks a DynamicResource** (MAUI's setter specificity): after
  `Fill = brush`, a later `SetDynamicResource(Fill…)` changes nothing. AgentMarkView fills from
  resources only (`ThemeResources.MarkFillKey`).
- **Multi-targeted publish with a RID** restores every target (Mac Catalyst wants a win-x64 Mono
  runtime); installers pass `-p:AgentsTrayTargets=<one TFM>`, which only the app project reads
  (a global `TargetFrameworks` would leak into Core and UI).
- **GTK backend:** no `Window.X/Y` (Wayland), no `CaptureAsync`, no Essentials unless its package is
  added — use the window's dispatcher, not `MainThread`.
- **GTK4 backend gaps (maui-labs 0.1.0-preview.14), worked around in the Linux head:**
  - No gesture recognizer reaches GTK: no handler calls `GtkGestureExtensions.AttachGestures`, and that would only run the
    recognizers' commands (no `Tapped`/`Pointer*` events, no secondary button, no double tap, no pan), so the card ignored
    every click and hover. `GtkGestureBridge` hooks every handler through `ViewHandler.ViewMapper` and raises what MAUI's
    platform gesture managers raise (its internal `Send*` methods via `UnsafeAccessor`, `IPanGestureController`); the
    innermost view takes a click, as on Windows.
  - The Border handler returns its content's measure: `WidthRequest`/`HeightRequest`/min/max never applied (32 px buttons
    shrank to their text, 76 px tiles to their rings). `SizedBorderHandler` resolves them like the ContentView handler.
  - A ScrollView asks for at most 50 px whatever its content, so the card sized from its measure showed one section
    header and nothing under it. `CardPage.DesiredHeight` adds what the scroll area asked for less than its content.
  - The page handler never measures the page's content, and a page places a content with an explicit size at its last
    measured size: the card came out 0×0, or as wide as its text (the blank strip at the card's right edge), and a
    change inside the card that did not resize it (a settings page switched) was laid out with stale sizes.
    `CardSurfaceLayout` sizes the card's surface, measures and arranges it after each resize and after any change
    inside it; the card measures what is inside the surface, so the surface's size never feeds back.
  - `Application.Quit` invokes the handler command `Terminate`, which the backend does not map: `--exit` logged "exit"
    and the process stayed (its bus name, its card, after an uninstall a deleted executable). `LinuxQuit` maps it to
    quitting the GTK application.
  - With an app icon in `hicolor/` the backend writes its own `<application id>.desktop` with the resolved, timestamped
    folder; `Program.CreateDesktopEntry` is off, the installer writes the entry.
- **Tmds.DBus.Protocol's `MessageWriter` is a mutable ref struct.** Passed by value (an `Action<MessageWriter>`, a helper
  parameter) the callee writes into a copy: the bytes land in the buffer while the caller's position stays, the next
  value overwrites them, and dbus-daemon disconnects the app for a body that does not match its signature — gnome-shell's
  `GetAll` on the item ended the tray icon at once. Writers go by `ref` (`ValueWriter`, `DBusValues`).
- **Tmds' `NameOwnerWatcher.GetOwnerChangedCancellationToken`** (0.95.2, also 0.95.3) leaves an internal task that faults
  unobserved when the connection closes ("unobserved task exception … Connection closed by peer"); the item follows the
  bus's `NameOwnerChanged` with its own match rule instead.
- **GNOME's AppIndicator extension** reads the item's methods from `Introspect` (without `Activate` there it never
  activates), opens the menu on a click, sends `Activate` on a double click and `SecondaryActivate` on a middle click, and
  hands an xdg-activation token over first (`ProvideXdgActivationToken`; the card passes it to GTK so it may take the
  focus). GNOME's top bar is dark in the light style too: a mark drawn for the app theme was invisible.
- **GTK remote activation.** A start that finds the app's GTK application id (`app.agentstray.tray`) still owned on the
  session bus hands itself to that process (`org.gtk.Application.Activate`), which runs the backend's startup there again,
  and exits. The installer waits until the old process has gone before it starts the new one.
- **Reinstall pruning (Linux).** `cp -a` gives every timestamped install folder the archive's mtime, so pruning by time
  removed the folder just installed; the installer keeps the two newest by name and never the one `current` points at.
- **Archives packed on Windows** (GNU tar in Git Bash) lose the ELF executables' mode bits; `install.sh` sets them.
- **Linux CLI path:** `Environment.ProcessPath` resolves the `current` symlink; the installer passes
  `--command-path` so the status line survives later installs.
- **Maximize on Windows.** A double click on the card's top edge maximized it although the presenter
  says IsMaximizable = false (MAUI's caption region or the top border take it as a title-bar double
  click). `NoMaximize` subclasses the card and the panel windows and swallows WM_NCLBUTTONDBLCLK and
  SC_MAXIMIZE.
- **Caption strip over the card's top (Windows).** MAUI extends AppWindow's title bar, and Windows
  App SDK keeps a child window (class `InputNonClientPointerSource`, "Non Client Input Sink Window")
  over the top 32 px of the client, with or without a title bar; it answers HTCAPTION, so the upper
  half of "New agent" and its arrow (then at y 16–48) ignored clicks — on the 36 px arrow that was
  half the button. Tried without effect on real clicks: `TitleBarHeightOption.Collapsed` (hides only
  the caption buttons), an empty Caption region, a Passthrough region over the whole client (the sink
  keeps its 364×32 window region; MAUI also clears Passthrough while its title bar is hidden), and
  subclassing the sink to answer HTTRANSPARENT (WM_NCHITTEST probes then say -1, clicks still drag).
  Turning `AppWindow.TitleBar.ExtendsContentIntoTitleBar` off brings back a 31 px system caption with
  a close button. So the card's top is a 32 px title strip (`CaptionHeight`: mark and title, nothing
  clickable) that also drags the card; everything that takes clicks starts below it.
- **Running from bin\Debug.** The app starts agents through `agents-tray-cli` next to it, which the
  app project never built: a copy left there from an older build answered "Unexpected argument:
  --agent". A Debug build of the Windows head now builds the CLI and copies it beside the app
  (`CopyCliNextToApp` in AgentsTray.App.csproj); releases get both from `publish-windows.ps1`.
- **`$PSScriptRoot` is empty in parameter defaults** under Windows PowerShell 5.1 (`deploy.ps1`
  `-Source` defaulted to a broken path); set such defaults in the script body.
- **`dotnet publish -o` for Mac Catalyst** (with `CreatePackage=false`) splits the bundle: the publish
  folder gets `Users/…/Agents Tray.app/Contents/MonoBundle` under the full source path, bin/ keeps an
  `.app` without `MacOS` and `MonoBundle`. `publish-macos.sh` takes the bundle from a Release
  `dotnet build` in bin/ and checks that its Info.plist executable exists.
- **GNU tar in Git Bash** reads `C:/…` as `host:path`; give it `/c/…` paths when running the package
  scripts on Windows.
- **Reinstall while agents run.** Each agent keeps `agents-tray-cli` (and its DLLs) loaded. Windows
  parks files in use in `.replaced\`; Linux installs into a new folder and moves the `current`
  symlink; macOS replaces the single-file CLI by rename.
- **Foreground lock (Windows).** Only the foreground process may activate windows. A tray click grants
  it; a second start calls `AllowSetForegroundWindow(ASFW_ANY)` before it signals; focusing a session
  retries `SetForegroundWindow` after an empty `SendInput`. A `--show` started from a background
  process cannot bring the card to the front.
- **New tray icons start in the overflow** (`^`) on Windows; the app does not promote its own icon.
- PowerShell 5.1 `Start-Process -Wait` can hang on a GUI app; use `-PassThru` and `WaitForExit(timeout)`.
- C# raw interpolated strings: n `$` allow at most n-1 consecutive literal braces.
- `TreatWarningsAsErrors` is on for every project; MAUI XAML uses the SourceGen inflator.
- **Core tests on Linux and macOS:** tests whose data uses Windows paths such as `D:\Projects\site`
  fail there (session files, transcripts, recent sessions, session search: 36 of 461). They carry
  `[Trait("Paths", "Windows")]`; CI runs everything on Windows and `--filter "Paths!=Windows"` on Linux
  and macOS. Making their data OS-neutral would let them run everywhere. A new test with Windows paths
  in its data needs the trait too.
- **Unix domain socket paths** may have 104 characters at most on macOS, and its temp folder is long;
  `TempDir` keeps its folder name short (`att-` + 12 hex digits).
- **Setting a Windows user variable blocks.** `Environment.SetEnvironmentVariable(…, User)` broadcasts
  WM_SETTINGCHANGE to every top-level window and waits; on the UI thread the settings froze for seconds, showed the old
  freeze state and took the next click on it as a second freeze. Freezes are written off the UI thread, and the page
  shows the applied state at once, kept over scans that race the write (`VersionsSnapshot.WithFreezes`).
- **Claude Code's `autoUpdates: false`** in `~/.claude.json` does not stop a native install: the native installer writes
  it together with `autoUpdatesProtectedForNative: true` to turn the old npm updater off. Only `DISABLE_AUTOUPDATER`
  (or `DISABLE_UPDATES`, which also blocks `claude install`) stops it.
- **Codex's app-server daemon updates itself** (`~/.codex/packages/app-server-daemon`, hourly on the latest channel)
  even when the CLI comes from npm and never does; its own settings switch it off.
- **The Antigravity CLI's install script refuses to reinstall** and has no version parameter; its update manifest names
  the latest build only, and its updater writes into the folder its executable lives in, a package manager's copy too.
- **A Windows Terminal process owns several windows**: a tool that drives them must pick one by its exact title.
- **The macOS card in 0.7.0** (a tester's report; the causes are reasoned from the code and Apple's documentation, not
  yet confirmed on a Mac): a click on the icon activated the app but showed no card, and the card that did show was a
  plain window with traffic lights over an empty strip that stayed on screen when it lost the focus. Causes found:
  the NSWindow tweaks ran from `Window.Created`, before Catalyst creates the NSWindow (it appears after the scene
  connects), so they never applied; the card was shown and hidden only through `NSApp unhide:` / `hide:`, which brings
  back whatever was visible on the Space the window was made on (a window without a collection behaviour stays on
  that Space, so on another Space or over a full-screen app the click only switched the focus); the place mixed AppKit
  points (screen and status-item frames) with the scene's own points; and hiding relied on MAUI's `Deactivated`.
- **MAUI 10 pads layouts by the safe area** (`SafeAreaEdges` Container for every Layout), and a Mac Catalyst window with
  a hidden title bar counts the window-control strip at its top as unsafe: the card's root grid was pushed down under
  an empty strip with the traffic lights. Styles.xaml sets SafeAreaEdges None for every Layout; a layout with an
  explicit Style does not get that implicit one.
- **MAUI's Catalyst window controller** (`WindowViewController`, created with the window's content) sets the scene's
  title visible when the window has no MAUI TitleBar; the shell hides it again before every show.
- **Mac Catalyst's iPad idiom scales the app to 77 %**: a 380-point card is about 293 AppKit points wide. NSScreen and
  NSWindow frames are AppKit points; the scene's sizes and MAUI's are the app's own. `MenuBarPlacement.AppKitPerPoint`
  measures the ratio (NSWindow width over UIWindow width) and falls back to 0.77 (1 for the Mac idiom).
- **Cmd+W closes a Catalyst scene for good** (and with it the card) if the NSWindow is closable; Catalyst's menu has
  Close even in a menu-bar app. A new NSWindow style mask also rebuilds the title-bar buttons, so they are hidden after it.
- **HorizontalStackLayout measures every child with unlimited width** and Grid measures Auto columns the same way, so a
  label there never truncates, whatever its LineBreakMode: it runs under its neighbours. Labels that must end in "…"
  sit in a star column, a `ShrinkRow`, or carry a MaximumWidthRequest (iOS clamps the measure with it).
- **The GTK4 backend maps no LineBreakMode** (0.1.0-preview.14): labels never ellipsize on Linux, they only get clipped.
- **TCC Automation, ad-hoc signatures and SSH (macOS).** Verified on a Mac (macOS 26.6). macOS stores "may control Terminal" with the designated requirement of the
  signature it was granted to; an ad-hoc signature's requirement is its cdhash, so every new build asked again (System
  Settings still lists the app, but the entry no longer matches). TCC charges a process to its
  responsible process: the app run straight from a shell in Terminal counts as Terminal (Terminal does not disclaim its
  children), so install.sh starts `--request-automation` with `open`, never as `"<app>/Contents/MacOS/agents-tray"`.
  AEDeterminePermissionToAutomateTarget returns -600 for a target that is not running and -1744 when it would have to
  ask; osascript reports a refusal as `(-1743)`. Over SSH the login keychain belongs to another security session ("User
  interaction is not allowed" for import, key use and unlock), trust settings need a GUI authorization, and a question
  appears on a screen nobody may watch: install.sh then creates no identity and asks nothing (an identity made earlier
  is still used; when its key cannot be reached it signs ad hoc). With the screen locked, codesign in Terminal waits for
  a keychain dialog nobody can answer: the install hangs until someone unlocks the Mac.
- **The key of an imported PKCS#12 (macOS).** `security import` names it "Imported Private Key" whatever the bag's
  friendly name (only the certificate gets that name), with the public key's hash as its label attribute; `-T
  /usr/bin/codesign` puts codesign into its access list, and on macOS 26 it gets no partition list, so codesign uses it
  without asking (tried over SSH, where a prompt cannot appear). `set-key-partition-list -l "<identity>"` finds nothing
  ("SecItemCopyMatching: The specified item could not be found"), `-a` takes no hash, and `-l "Imported Private Key"`
  would change every key imported that way; the installer sets no partition list.
  `security find-certificate -c` matches part of a name (`-c "Apple Root CA"` also finds "Apple Root CA - G3"), so the
  script compares the exact label. A PKCS#12 from OpenSSL 3 (AES, PBKDF2) is refused by some `security import`
  versions; `/usr/bin/openssl` is LibreSSL, whose defaults (3DES, RC2-40, SHA-1 MAC) it reads. `codesign --force`
  drops the old signature's entitlements: the installed app has none, which is fine without the hardened runtime.
- **Console output of the Mac Catalyst app goes to the system log**, not to its stdout, so `open --stdout <file>` got
  nothing ("No answer came back"); `--request-automation` writes its answers into the file named by `--answers`.
- **.NET's console on macOS and Linux** sends the terminal's keypad_xmit (`ESC[?1h ESC=`, from terminfo) before its
  first write and never takes it back: installer lines printed by the CLI started with it. The CLI's printing commands
  write to the raw descriptors (`PlainConsole`); `run` and `switch` keep System.Console.
- **LaunchServices right after an app's exit (macOS).** `open "<app>"` just after `open -n -W` returned (or after
  `--exit`) can be handed to the exiting instance: `_LSOpenURLsWithCompletionHandler() failed with error -600` and no
  app runs. install.sh waits until no process runs the app's executable, then opens it and checks that it runs, five
  tries.

## Testing and verification

```powershell
dotnet test tests\AgentsTray.Core.Tests --collect:"XPlat Code Coverage"
dotnet build src\AgentsTray.App -f net10.0-windows10.0.19041.0
dotnet build src\AgentsTray.App -f net10.0-maccatalyst      # type-checks the macOS shell on Windows
dotnet build src\AgentsTray.App.Linux
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\install.ps1 -Target <scratch> -NoStatusLine -NoStart
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1 -Uninstall -Target <scratch>
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package-windows.ps1 -OutDir <scratch>   # Windows archive
bash scripts/package-linux.sh /c/<scratch> x64                                              # Linux archive (any OS)
agents-tray --show                                           # open the card of the running app
agents-tray --screenshots docs\screenshots                   # regenerate the README images
```

```bash
# macOS, in Terminal on the Mac
open -n -W "/Applications/Agents Tray.app" --args --request-automation   # the Terminal question; answers in app.log
codesign -d -r- "/Applications/Agents Tray.app"          # identifier + certificate leaf = H"…" (ad hoc: cdhash H"…")
security find-identity -v -p codesigning                 # "Agents Tray Local Signing" listed = valid
tccutil reset AppleEvents app.agentstray.tray            # forget the grant, to see the question again
```

- Manual test plans, one per OS, for a person or an agent with computer use: `docs/testing/` (`windows/`, `macos/`,
  `linux/`; case format and run rules in its README). A feature change updates its cases in all three plans.
- The macOS head compiles on Windows against the real Mac Catalyst bindings, but only a Mac can
  bundle, sign and run it; the Linux head needs GTK 4 and a StatusNotifierItem host to run (run on Ubuntu 26.04,
  GNOME on Wayland, with its AppIndicator extension).
- Status line by hand: pipe a JSON with `session_id` into `agents-tray-cli statusline`; the record
  appears in `status/`. For Antigravity pipe the documented example payload (with `conversation_id`
  and `cwd`) into `agents-tray-cli statusline --agent antigravity`; it lands in `antigravity/`. Both
  print nothing and always exit 0.
- Tests that drive the desktop (mouse, focus, full-screen screenshots) interfere with whoever is
  using the machine; ask first and capture only the card's region. `--screenshots` keeps the window
  off-screen but takes the focus for a few seconds.
- Test data uses neutral names and paths (`C:\Users\user`, `/home/user`, `D:\Projects\site`, made-up
  session ids); keep personal names, machine names and real ids out of the repository.

## Conventions

- Commit only when asked; no AI attribution lines.
- Ask before changing system or Claude Code settings beyond the status line (autostart, tray promotion).
- Keep `README.md` and this file in step with the code.
- Before a release tag, add the version's section to `CHANGELOG.md` (what changed, for users); the release shows it.
