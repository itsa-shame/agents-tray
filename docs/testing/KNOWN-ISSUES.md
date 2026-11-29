# Known issues

Open problems found by the first manual test run (Windows 11, Ubuntu 26.04 GNOME on Wayland, macOS 26) of 0.7.0 and
of the fixes that followed it. Each entry names the plan's case IDs, so a person or an agent can reproduce it with the
plan of that OS. When an issue is fixed, move it to "Fixed" with the commit, and keep the case's expectation in the plan.

Builds: **0.7.0** = the release; **fixes** = 0.7.0 plus the Linux and macOS fixes of the same branch as this file.

## Windows

| # | Cases | Build | Problem | Cause / where | Severity |
|---|---|---|---|---|---|
| W1 | CARD-09, CARD-20 | 0.7.0 | The launch line cuts the folder at its end (`C:\Users\user\projects…`), so the folder's own name never shows; only the tip has it. | `CardPage.xaml` sets `LineBreakMode="MiddleTruncation"` on that label; WinUI draws an end ellipsis. | medium |
| W2 | CARD-18 | 0.7.0 | "Choose folder…" always opens the picker at "This PC", not in the default folder. | `WindowsShell.PickFolderAsync` takes `initialFolder` but sets `SuggestedStartLocation = ComputerFolder` and never uses it. | low |
| W3 | SUB-35 | 0.7.0 | Entering rename mode (double click or ✎) puts no caret in the text box; text typed right away is lost until the box is clicked. | `FocusOnShowBehavior` does not take effect on WinUI. | medium |
| W4 | SES-18 | 0.7.0 | **Stop** ends the agent and its direct child but leaves grandchildren running (a shell command started from Claude's `!` mode: powershell, conhost, ping stayed). | `Process.Kill(entireProcessTree: true)` in `AgentActions`; the tree is walked after the parent died, or orphans are missed. | high |
| W5 | SUB-01 | 0.7.0 | A 32-character subscription name is clipped mid-letter on the tile and runs over the plan and the configuration button in the details. | Labels in `HorizontalStackLayout`s never truncate. **fixes:** `ShrinkRow` should fix it — verify on Windows. | medium |
| W6 | — | 0.7.0 | `agents-tray.exe --exit` started from a non-interactive session (SSH) crashes with 0xC000027B; the running app stays. From the desktop it works. | not investigated | low |
| W7 | INS-02 | 0.7.0 | The first start after installing takes about 47 s until the icon appears (later starts about 2 s). | not investigated (first-run JIT / Windows App SDK init?) | low |
| W8 | INS-20 | 0.7.0 | `deploy.ps1 -Target <scratch>` sends `--exit` through the single instance, which is per data folder, so installing or uninstalling a test copy also quits the real running app. | `scripts/deploy.ps1` (the `--exit` call before replacing files) | low |

## Linux (fixes build)

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| L2 | CARD-09, SUB-01, SUB-09, SUB-12 | Tooltips: the launch-line folder and **New agent** show none; a tile's tooltip never updates while the app runs (limits, plan, pools stay as at start; correct only after a restart). | GTK4 backend tooltip mapping (set once, never refreshed). | medium |
| L4 | CARD-28 | At 1280×720 the card runs past the bottom of the screen; the footer with the gear is unreachable (fine at 1920×1080). | The card's height was not capped by the screen on Linux (no work-area query). On X11 (GNOME) it is now capped by the monitor's work area; not yet re-tested at 1280×720, still open on Wayland. | medium |
| L5 | CARD-29 | A light/dark switch while the app runs leaves the card unchanged and makes it see-through; after a restart under dark it stays translucent. | Theme change handling on the GTK backend. | medium |
| L6 | — | Cosmetic, not re-checked since the label and shape fixes below: in Russian "Claude · Max 5x" wrapped onto three lines; in the in-card settings' Tiles the Name and Agent columns ran together ("MainClaude"; the settings window shows them apart). | backend gaps | low |

GNOME's AppIndicator host shows no tray tooltips at all and opens the menu on a single click (the card needs a double
click or the menu's **Open card**): those are the host's behaviour, not the app's.

## macOS (fixes build)

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| M1 | CARD-01 | An empty band of about 30 pt remains between the card's top edge and its title strip; every show logs `card: height off by 40 after resizing, correction now 40`. | Window/safe-area sizing in `MacShell` / `TrayController.Sizing`. | medium |
| M3 | SET-* | In Settings › Tiles the Name and Agent columns run together ("MainClaude") — also on Linux. | Column layout of the tiles table. | low |
| M10 | CARD-*, SUB-* | **New agent** for an agent that is not installed (no `claude` / `codex` anywhere) opens Terminal, where the CLI reports `… was not found in its install folder or on PATH`; the card itself says nothing, unlike on Windows and Linux. | `AgentActions.Launch` skips the agent check on macOS (the app's minimal PATH); look in the CLI's install folders and the login shell's PATH there too, or report the CLI's answer back. Narrowed: only agents whose executable is found have tiles (looked up once a minute), and "New agent" without a tile falls back to an installed agent; left is the minute after an uninstall, while the tile still shows. | low |
| M11 | CARD-* | After the card is shown, its height correction swings between 40 and 41 several times (`card: height off by -1 … correction now 40`, `… off by 1 … now 41`, about 6 Hz) before it settles. | `TrayController.Sizing` on Catalyst: a 1-point rounding difference feeds back; seen with the in-card menus build. | low |

## All systems

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| A1 | HIS-12 | The **History** button sits in the Recent header, which is hidden when Recent is empty; older history can then not be opened from the card (only the Windows shortcut opens it). | `CardPage.xaml` (Recent header visibility) | medium |
| A2 | CARD-25 | When every tile is hidden nothing is selected, so **New agent** and its arrow silently do nothing; the hint says the view button is "under +", but it sits next to it. | `CardViewModel` selection; `AllTilesHidden` text | low |
| A4 | CFG-* | The first settings change writes every preset launch configuration into `config.json`, so later preset updates never reach that user. | `LaunchConfigsJson` / `AppConfig.Defaults` | medium |
| A5 | CFG-* | A configuration saved with an empty name is dropped on the next load without a word; the 40-character name limit is enforced only by the entry box (`LaunchConfigRules.MaxNameLength` is never checked). | `LaunchConfigsJson.cs` (load), `LaunchConfigRules` | low |
| A6 | CFG-18 | A flag written as `--resume=abc` gets "not a flag" instead of "the tray sets this itself". | `LaunchConfigRules.CheckArgument` checks the pattern before the reserved list | low |
| A7 | VER-12 | `SwitchSameVersion` ("The selected install already has this version.") is never shown; **Switch…** just greys out. | `VersionsPage` returns an empty line | low |
| A8 | VER-09, VER-13 | The Antigravity switch help says older builds come from winget-pkgs on every OS; on macOS and Linux only the manifest's latest and builds already seen are offered. | `SwitchAgyHelp` text vs `VersionFeeds` | low |
| A9 | TRAY-12, CARD-17 | The tray menu's recent folders come only from Claude's prompt history, the card's arrow adds every agent's recent sessions: the two lists differ. | `TrayController.ShowTrayMenu` vs `CardData` | low |
| A10 | CLI-* | `agents-tray-cli statusline --agent agy` prints the usage (only `antigravity` matches), while `run`, `switch` and `install-statusline` accept `agy`. | `src/AgentsTray.Cli/Program.cs` | low |
| A11 | INS-31 | macOS `install.sh --uninstall --apps <folder>` without a scratch HOME also removes the real install's helper, status lines and login item (they are per user, not per folder). | `scripts/deploy-macos.sh` | low |

Documentation mismatches found on the way (fixed in the plans, README still to check): Claude sessions never show
"needs approval" (only the Antigravity CLI reports it); `run` with a bad argument prints `Unexpected argument`, waits for
Enter and exits 1 (only an unknown command prints the usage and exits 2).

## Fixed in this branch

| Found in | Problem | Fix |
|---|---|---|
| Linux TRAY-11/12/15 (L1) | On GNOME a tray submenu closed about 28 ms after it opened, and after the menu had changed it showed items in the wrong places (a separator as "Language ›", a check mark on "Add subscription…"). | The menu is rebuilt only when its root is about to show, not for a submenu, and an item's id stands for one item with one set of properties (the host merges updates by id and keeps old properties) |
| Linux settings window | A page that was hidden when the window opened showed every label at the top left, a word per line; a breadcrumb added to the row covered the first; one-line labels wrapped their last word and none ended in "…"; agent marks showed their top left corner; colour swatches were squares. | The window's content is laid out again after changes inside it; the breadcrumbs are two fixed places; LineBreakMode is mapped to GTK; paths are fitted to their box in code; circles are half-size rounded squares |
| Linux CARD-01, CARD-27 | The card opened in the middle of the screen on GNOME, the settings inside the card; the clock, cog and magnifier icons lost their circles and the Codex mark was a black square. | GNOME: the app runs on X11 (XWayland) and the card asks for its place under the icon; the settings in a window of their own; arcs turned into curves before drawing, Codex's holes wound against its square |
| SUB-28 (A3) | The card's **+** offered Codex and Antigravity also when they were not installed. | "+" lists the installed agents only; tiles too, Claude's included (an agent counts as installed when its executable is found) |
| Linux INS-02/28 | No tray icon: the bus dropped the app right after the panel's `GetAll`. | D-Bus writers passed by `ref`, introspection, own `NameOwnerChanged` watch, light mark on GNOME's top bar |
| Linux INS-18/25 | `--exit` left the process running. | `Terminate` mapped to quitting the GTK application (`LinuxQuit`) |
| Linux INS-14 | Reinstalling deleted the folder just installed. | `deploy-linux.sh` keeps the two newest folders by name, never the one `current` points at |
| Linux CLI-03/08 | The card showed no tiles, details or Recent. | Card surface layout, sized Border, scroll height correction |
| Linux CLI-23 | The card ignored every click and hover. | `GtkGestureBridge` |
| Linux | Desktop entry without icon, outdated comment. | Icon shipped and referenced; comment updated |
| macOS (tester) | Left click showed nothing; the card was a plain window with traffic lights that stayed on screen. | `CardPanel`: panel under the icon, hides on focus loss / Esc / second click; Cmd+W / Cmd+M inert |
| macOS (tester) | Russian text overflowed the tile details header. | `ShrinkRow`, capped configuration button |
| macOS (tester) | App installed into `~/Applications`. | `/Applications`, sudo only when needed; `--uninstall`, `--apps` |
| macOS INS-15 | Automation consent asked mid-work and again after every update; outdated consent text. | `--request-automation` at install, local signing identity, new usage text — verified on a Mac (INS-35, INS-36: asked once by Agents Tray; after an update the same `certificate leaf` requirement, no new question); see M5–M9 below |
| macOS INS-24 (M4) | Starting with `--show` logged no `card: shown at …` line although the card appeared. | The panel found after the start is shown through the same path as every other show, which logs it — verified on a Mac |
| macOS INS-35 (M5) | Before the install-time question, the first **New agent** waited up to 2 minutes for the Automation consent with no feedback, then did nothing. | The app follows osascript to its end; a refusal (-1743) or a timed-out question (-1712) shows "Agents Tray may not control Terminal" / "No answer to macOS's question" with what to do, other errors osascript's text (`AutomationConsent.FromLaunchFailure`) — compiled and unit-tested, the refusal not yet replayed on a Mac |
| macOS INS-36, INS-14 (M6) | After an update `install.sh` printed `_LSOpenURLsWithCompletionHandler() failed with error -600` and no app ran. | `deploy-macos.sh` waits until no process runs the app (also after `--exit`), then opens it and checks that it runs, five tries — verified on a Mac (update while running: `Started.`, new process) |
| macOS INS-36 (M7) | `set-key-partition-list … -l "Agents Tray Local Signing"` failed (`SecItemCopyMatching: The specified item could not be found`). | `security import` names the key "Imported Private Key"; its access list (`-T /usr/bin/codesign`) already lets codesign use it and it has no partition list, so the step (and its keychain password) is gone — verified on a scratch keychain (codesign signed over SSH, where no prompt can appear) |
| macOS INS-35, INS-36 (M8) | "No answer came back" although the app answered, and "macOS now asks…" on updates where nothing was asked. | Mac Catalyst sends Console output to the system log: the app writes the answers into `--answers <file>`; the installer says "If macOS asks" — verified on a Mac (`Terminal: already allowed`) |
| macOS INS-02 (M9) | The CLI's lines started with `ESC[?1h ESC=`. | .NET's console init sends terminfo's keypad_xmit; the CLI's printing commands write to the raw descriptors (`PlainConsole`), also on Linux — verified on a Mac and in a Linux pty |
| macOS CARD-17 (M2), Linux CARD-17 (L3) | Card menus were MAUI action sheets: on macOS one row of buttons wider than the card, on Linux taller than the screen, without scrolling or Esc; submenus flattened. | The card's menus are the app's own (`MenuLayer`) on every system: at the pointer inside the card, submenus in place with a way back, Esc, scrolling — the look checked on a Mac; clicks after going into a submenu and back (and in the settings' select lists, same fix) not yet confirmed; Linux and Windows not run yet |
| macOS (tester) | After a click on the desktop hid the card, the next show put it above the menu bar. | "Click wallpaper to reveal desktop" sweeps `Transient` windows past the screen's edge; the card is `Stationary` now — verified on a Mac |
| macOS (tester) | The settings replaced the card's content. | A settings window of its own (a second Catalyst scene), centred, the system's title bar — verified on a Mac |
