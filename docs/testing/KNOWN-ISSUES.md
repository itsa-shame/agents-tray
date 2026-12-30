# Known issues

Open problems found by the manual test runs (Windows 11, Ubuntu 26.04 GNOME on Wayland, macOS 26): the first of 0.7.0
and of the fixes that followed it, the second of 0.8.0 before its release. Each entry names the plan's case IDs, so a person or an agent can reproduce it with the
plan of that OS. When an issue is fixed, move it to "Fixed" with the commit, and keep the case's expectation in the plan.

Builds: **0.7.0** = that release; **0.8.0** = this release (the Linux and macOS fixes, then the second run's).

## Windows

Seen on the MAUI Windows head (0.7.0, 0.8.0). The WinUI client that replaced it (frontend/windows, after 0.8.0) keeps
W2's picker code and W8's script; W3, W5, W6 and W7 need a run on the new client before they are closed or kept.

| # | Cases | Build | Problem | Cause / where | Severity |
|---|---|---|---|---|---|
| W2 | CARD-18 | 0.7.0, 0.8.0 | "Choose folder…" never opens the picker in the default folder: the first time at "This PC", later in the folder last picked in that dialog (Windows remembers it per app). | `WindowsShell.PickFolderAsync` takes `initialFolder` but sets `SuggestedStartLocation = ComputerFolder` and never uses it. | low |
| W3 | SUB-35 | 0.7.0 | Entering rename mode (double click or ✎) puts no caret in the text box; text typed right away is lost until the box is clicked. | `FocusOnShowBehavior` does not take effect on WinUI. | medium |
| W5 | SUB-01 | 0.7.0 | A 32-character subscription name is clipped mid-letter on the tile and runs over the plan and the configuration button in the details. | Labels in `HorizontalStackLayout`s never truncate. **fixes:** `ShrinkRow` should fix it — verify on Windows. | medium |
| W6 | — | 0.7.0 | `agents-toolkit.exe --exit` started from a non-interactive session (SSH) crashes with 0xC000027B; the running app stays. From the desktop it works. | not investigated | low |
| W7 | INS-02 | 0.7.0 | The first start after installing takes about 47 s until the icon appears (later starts about 2 s). | not investigated (first-run JIT / Windows App SDK init?) | low |
| W8 | INS-20 | 0.7.0 | `deploy.ps1 -Target <scratch>` sends `--exit` through the single instance, which is per data folder, so installing or uninstalling a test copy also quits the real running app. | `scripts/deploy.ps1` (the `--exit` call before replacing files) | low |

## Linux (0.8.0)

Found on 0.8.0's MAUI GTK head. The Linux app is now the Python client (`frontend/linux`, GTK 4 + libadwaita): the entries it was re-checked against moved to "Fixed after 0.8.0"; the ones left say whether they were re-checked.

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| L2 | CARD-09, SUB-01, SUB-09, SUB-12 | Tooltips: the launch-line folder and **New agent** show none; a tile's tooltip never updates while the app runs (limits, plan, pools stay as at start; correct only after a restart). | MAUI head: the GTK4 backend's tooltip mapping (set once, never refreshed); not re-checked on the Python client. | medium |
| L4 | CARD-28 | At 1280×720 the card runs past the bottom of the screen; the footer with the gear is unreachable (fine at 1920×1080). | The card's height was not capped by the screen on Linux (no work-area query). The Python client caps it by the monitor's work area on X11 (GNOME); not yet re-tested at 1280×720, still open on Wayland. | medium |
| L6 | — | Cosmetic, not re-checked on the Python client: in Russian "Claude · Max 5x" wrapped onto three lines on the MAUI head. | not investigated | low |
| L8 | SET-54 | About 3 of 10 openings put the settings window at 178,182 instead of centred. | Mutter's placement of a new X11 window; not investigated. | low |
| L12 | SUB-22 | An agent whose executable disappears while the app runs (uninstalled outside the tray) keeps its tile and its **New agent** entries until a restart, also after Settings › Installations has scanned again; an agent that appears gets its tile within a minute. | The installed-agent check of the card and the tray menu; not investigated. | low |
| L14 | CARD-01 | While the card is open and focused, the Ubuntu Dock shows the app's icon (without the running dot); it goes when the card hides. The card's window carries `_NET_WM_STATE_SKIP_TASKBAR` and `SKIP_PAGER` (xprop) and Alt+Tab does not list it. | The dock's handling of a focused skip-taskbar window; not investigated. | low |

GNOME's AppIndicator host shows no tray tooltips at all and opens the menu on a single click (the card needs a double
click or the menu's **Open card**): those are the host's behaviour, not the app's.

## macOS (0.8.0)

Seen on the Mac Catalyst head (0.8.0). The Swift client that replaced it (frontend/macos, after 0.8.0) shares none of
its UI code; each row needs a run on the new client before it is closed or kept.

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| M3 | SET-* | In Settings › Tiles the Name and Agent columns run together ("MainClaude") — also on Linux. | Column layout of the tiles table. | low |
| M10 | CARD-*, SUB-* | **New agent** for an agent that is not installed (no `claude` / `codex` anywhere) opens Terminal, where the CLI reports `… was not found in its install folder or on PATH`; the card itself says nothing, unlike on Windows and Linux. | `AgentActions.Launch` skips the agent check on macOS (the app's minimal PATH); look in the CLI's install folders and the login shell's PATH there too, or report the CLI's answer back. Narrowed: only agents whose executable is found have tiles (looked up once a minute), and "New agent" without a tile falls back to an installed agent; left is the minute after an uninstall, while the tile still shows. | low |
| M13 | SUB-35 | Entering rename mode puts no caret in the text box (typed text goes to the settings search), as W3 on Windows. | `FocusOnShowBehavior` on Catalyst. | medium |
| M14 | ROB-20 | A live dark/light switch leaves the card in the old theme until the app restarts (the MAUI Linux head had it too, L5). | Theme change handling for the card on Catalyst; not investigated. | medium |

## All systems

| # | Cases | Problem | Cause / where | Severity |
|---|---|---|---|---|
| A1 | HIS-12 | The **History** button sits in the Recent header, which is hidden when Recent is empty; older history can then not be opened from the card (only the Windows shortcut opens it). | `CardPage.xaml` (Recent header visibility) | medium |
| A2 | CARD-25 | When every tile is hidden nothing is selected, so **New agent** and its arrow silently do nothing; the hint says the view button is "under +", but it sits next to it. | `CardViewModel` selection; `AllTilesHidden` text | low |
| A4 | CFG-* | The first settings change writes every preset launch configuration into the settings database, so later preset updates never reach that user. | `AppConfigMapper` / `AppConfig.Defaults` | medium |
| A5 | CFG-* | A configuration saved with an empty name is dropped on the next load without a word; the 40-character name limit is enforced only by the entry box and by cutting on load (`LaunchConfigRules.MaxNameLength` is never checked). | `EfLaunchConfigRepository` (load), `LaunchConfigRules` | low |
| A6 | CFG-18 | A flag written as `--resume=abc` gets "not a flag" instead of "the tray sets this itself". | `LaunchConfigRules.CheckArgument` checks the pattern before the reserved list | low |
| A7 | VER-12 | `SwitchSameVersion` ("The selected install already has this version.") is never shown; **Switch…** just greys out. | `VersionsPage` returns an empty line | low |
| A8 | VER-09, VER-13 | The Antigravity switch help says older builds come from winget-pkgs on every OS; on macOS and Linux only the manifest's latest and builds already seen are offered. | `SwitchAgyHelp` text vs `VersionFeeds` | low |
| A9 | TRAY-12, CARD-17 | The tray menu's recent folders come only from Claude's prompt history, the card's arrow adds every agent's recent sessions: the two lists differ. | `TrayController.ShowTrayMenu` vs `CardData` | low |
| A11 | INS-31 | macOS `install.sh --uninstall --apps <folder>` without a scratch HOME also removes the real install's helper, status lines and login item (they are per user, not per folder). | `scripts/deploy-macos.sh` | low |
| A12 | — | macOS and Linux: agents that write to the shared memory at the same moment lose a line of the authors' journal, so a page shows "author not recorded". The test `Writers_at_the_same_time_lose_no_line` fails there. | Likely `MemoryWriteJournal.Append`: .NET takes `FileShare.Read` as a shared lock on Unix, so several writers get in and write at the same place. | low |

Documentation mismatches found on the way (fixed in the plans, README still to check): Claude sessions never show
"needs approval" (only the Antigravity CLI reports it). Since 68832e6 every command reports a bad argument by name
(`--cwd: '…' is not the full path of an existing folder.`) and exits 2; `run`, `switch`, `install` and `uninstall`
wait for Enter first, and only an unknown command (or none) prints the usage.

## Fixed after 0.8.0

| Found in | Problem | Fix |
|---|---|---|
| Linux CFG-28 (L13, e2e on Xvfb) | Settings › Configurations › Antigravity: a click on a configuration's default radio hung the app (100 % CPU in the GTK 4 backend's `EntryHandler.MapText`). | Python client: CFG-28 passes in the e2e runs on the Ubuntu VM and in the Docker image; the case is no longer marked fixme |
| Linux SUB-35 (L11) | Double-clicking a subscription name put no caret in the rename box (typing went to the settings search), and Enter did not save. | Python client: the box opens with its text selected and the caret in it, Enter saves; verified in the VM (a double click 150 ms apart on an unselected row) |
| Linux SET-17 (L9) | The settings search `language english` kept the Language page but marked nothing on it. | Python client: the search marks the Language select with the accent ring; verified in the VM |
| Linux CARD-29 (L5) | A light/dark switch while the app ran left the card unchanged and see-through; after a restart under dark it stayed translucent. | The Python client (`frontend/linux`) replaced the MAUI GTK head: it follows libadwaita's style manager and restyles the card at once; verified in the VM (light → dark → light with the card open, opaque throughout) |
| CLI-* (A10) | `agents-toolkit-cli statusline --agent agy` printed the usage (only `antigravity` matched), while `run`, `switch` and `install-statusline` accepted `agy`. | 68832e6: every command reads `--agent` through `Arguments.Agent`, which takes the same codes everywhere — verified on Windows (`statusline --agent agy` goes the Antigravity way) |
| macOS smoke 2026-12-04 (S-M2) | The app with the settings database did not start: first it hung (no menu-bar icon, no log, an empty `agents-tray.db`, the main thread in `Thread.Join` under `AppDatabase.Migrate`); with that out of the way it quit at once with `Design-time DbContext operations are not supported when publishing with NativeAOT` (and, without the compiled model, `Model building is not supported when publishing with NativeAOT`). | A Release Mac Catalyst build runs Mono with AOT only, without dynamic code, which EF Core needs to build its model, migrate and run its queries; the CLI and the other heads run on CoreCLR and were fine. The hang came from EF Core's compiled model (its static constructor joins a thread of its own), now removed. The Mac head turns on Mono's interpreter for run-time code only (`MtouchInterpreter` `-all`); verified on a Mac: a first start from 0.8.0's `config.json` migrates, imports and opens the card |

## Fixed in 0.8.0

| Found in | Problem | Fix |
|---|---|---|
| macOS CARD-* (M11) | After each show the card's height correction swung by a point (`card: height off by -1 … correction now -2`, `… off by 1 … now -1`, about 6 times a second) before it settled. | Catalyst lays a resized window out with a point of rounding either way; on macOS an error under 1.5 pt is left alone (`TrayController.HeightTolerance`) — verified on a Mac: one correction per show |
| macOS SET-08 (M12), HIS-01/09 | Closing the settings window with its close button or Cmd+W kept the unsaved draft; the closed window stayed counted as open (the card did not give the focus back) and came back instead of a new one. | Catalyst raises no Destroying for a scene its close button or Cmd+W closes: `MacShell` follows `NSWindowWillCloseNotification` of the panel windows, forgets the window (`PanelWindows.Forget`) and raises `PanelWindowClosed`, which the controller treats like Destroying (`OnSettingsWindowGone`, `OnHistoryWindowGone`); verified on a Mac (draft gone, `panel window: closed by the system`, focus back to the previous app) |
| Linux SUB-35 | Typing in a subscription's rename box hung the settings window at 100 % CPU with memory growing. | Every row of the table had the (hidden) rename box bound to the one shared name, and GTK's boxes traded its text without end; now only the row being renamed holds the editor (`SubscriptionRow.Editor`); verified in the VM |
| Linux CARD-17, SUB-04, CFG-* (L10) | A menu's last row stayed blank until hovered (the arrow menu, the view menu's `Tile settings…` in 1 to 3 of 5 openings), and a variable row added on Agents › Configurations was drawn over the first row. | A view added to a laid-out layout was arranged by MAUI before it became the backend panel's child, so the panel never got its bounds and GTK allocated it 1×1 (measured in the VM). `AddedChildLayout` (Linux head) follows MAUI's DescendantAdded on the card and the panel windows and hands the parent panel the view's frame again (`GtkLayoutPanel.ArrangeChild`), then asks for an allocation and a redraw, on the next turn and 100 ms later; verified: the view menu 12 of 12, the arrow menu and its submenu, stacked variable rows |
| Windows SES-18 (W4) | **Stop** ended the agent but left a shell command it had started running (powershell, its conhost, ping). | The tree is taken from one process snapshot before anything ends (`ProcessTree.KillOrder`: parent ids, a child started no earlier than its parent, the tray itself spared), then each process is ended; verified: `stop: terminated pid … and 4 of 4 processes it started` |
| Linux CFG-* (L7) | The settings window hung at 100 % CPU when a variable's value was typed on Agents › Configurations in a settings window opened a second time. | A closed panel window's page stayed alive with its bindings, and its text box traded the text with the new window's box on the same property without end. Closing a panel window now detaches its page from the view model (`TrayController.ReleasePanelPage`); reproduced and verified in the VM. When the layout guard trips, the log also names the busiest invalidating views |
| Linux INS-24 | An app started with `--show` had the window class "--show", so the dock showed a generic icon. | GTK gets no arguments (`Program.Main`): GLib took the first one as the program name; now the program is named after the application id, as the desktop entry expects |
| Windows CARD-09, CARD-20 (W1), CARD-34 | The launch line, the folder menu and every other label meant to cut a path in the middle cut it at its end (`C:\Users\user\projects…`), so the folder's own name never showed. | WinUI has no middle ellipsis: the Windows head fits such a label's TextBlock text to the label's width with "…" in the middle (`MiddleEllipsisLabels`, `MiddleEllipsis` in Core, keeping two thirds from the end) |
| Linux CARD-34, HIS-06 | After coming back from a submenu, or in a menu shown a second time in one history window, the menu's last row was blank and took no click. | The menu's list gets its exact height (`MenuLayer`): the scroll view kept the previous content's size on GTK |
| macOS HIS-01, HIS-09, CARD-27 (F1) | From the second time on, opening the history or the settings window left the card on screen beside it, also after the window closed. | A window brought forward again hides the card too (`TrayController`), and macOS orders the card out again when it comes back while hidden (`MacShell.KeepCardHidden`, logged) |
| Linux INS-24 | `--show` on an app that was not running logged the card's place but showed no card. | The start shows the card half a second later, after the new window's own activation and deactivation (`StartupShowDelay`); a hide by focus loss is logged |
| macOS CARD-01 (M1) | An empty band of about 30 pt above the card's title strip; every show logged `card: height off by 40 after resizing, correction now 40`. | The card's page takes no safe-area padding (`SafeAreaEdges="None"` on `CardPage`): Catalyst counted the hidden title bar's strip as unsafe; the correction is now about 1 (checked on a Mac) |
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
| macOS INS-15 | Automation consent asked mid-work and again after every update; outdated consent text. | `--request-automation` at install, local signing identity, new usage text — verified on a Mac (INS-35, INS-36: asked once by Agents Toolkit; after an update the same `certificate leaf` requirement, no new question); see M5–M9 below |
| macOS INS-24 (M4) | Starting with `--show` logged no `card: shown at …` line although the card appeared. | The panel found after the start is shown through the same path as every other show, which logs it — verified on a Mac |
| macOS INS-35 (M5) | Before the install-time question, the first **New agent** waited up to 2 minutes for the Automation consent with no feedback, then did nothing. | The app follows osascript to its end; a refusal (-1743) or a timed-out question (-1712) shows "Agents Toolkit may not control Terminal" / "No answer to macOS's question" with what to do, other errors osascript's text (`AutomationConsent.FromLaunchFailure`) — compiled and unit-tested, the refusal not yet replayed on a Mac |
| macOS INS-36, INS-14 (M6) | After an update `install.sh` printed `_LSOpenURLsWithCompletionHandler() failed with error -600` and no app ran. | `deploy-macos.sh` waits until no process runs the app (also after `--exit`), then opens it and checks that it runs, five tries — verified on a Mac (update while running: `Started.`, new process) |
| macOS INS-36 (M7) | `set-key-partition-list … -l "Agents Toolkit Local Signing"` failed (`SecItemCopyMatching: The specified item could not be found`). | `security import` names the key "Imported Private Key"; its access list (`-T /usr/bin/codesign`) already lets codesign use it and it has no partition list, so the step (and its keychain password) is gone — verified on a scratch keychain (codesign signed over SSH, where no prompt can appear) |
| macOS INS-35, INS-36 (M8) | "No answer came back" although the app answered, and "macOS now asks…" on updates where nothing was asked. | Mac Catalyst sends Console output to the system log: the app writes the answers into `--answers <file>`; the installer says "If macOS asks" — verified on a Mac (`Terminal: already allowed`) |
| macOS INS-02 (M9) | The CLI's lines started with `ESC[?1h ESC=`. | .NET's console init sends terminfo's keypad_xmit; the CLI's printing commands write to the raw descriptors (`PlainConsole`), also on Linux — verified on a Mac and in a Linux pty |
| macOS CARD-17 (M2), Linux CARD-17 (L3) | Card menus were MAUI action sheets: on macOS one row of buttons wider than the card, on Linux taller than the screen, without scrolling or Esc; submenus flattened. | The card's menus are the app's own (`MenuLayer`) on every system: at the pointer inside the card, submenus in place with a way back, Esc, scrolling — the look checked on a Mac; clicks after going into a submenu and back (and in the settings' select lists, same fix) not yet confirmed; Linux and Windows not run yet |
| macOS (tester) | After a click on the desktop hid the card, the next show put it above the menu bar. | "Click wallpaper to reveal desktop" sweeps `Transient` windows past the screen's edge; the card is `Stationary` now — verified on a Mac |
| macOS (tester) | The settings replaced the card's content. | A settings window of its own (a second Catalyst scene), centred, the system's title bar — verified on a Mac |
