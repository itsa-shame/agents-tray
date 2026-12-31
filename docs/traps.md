# Traps found

Behaviour of the platforms, tools and agents that cost time once, and what the code does about it. A new trap gets an
entry here; the few that bite while changing the code are also named in `AGENTS.md`.

## The old name

The app was Agents Tray until 0.13.0. These names live outside the repository and are still used or recognised:

- **An existing data folder stays `AgentsTray`**, and its pipes `AgentsTray-<hash>`. Claude Code keeps a login by its
  folder's path, so moving the folder would sign the subscriptions out. The rule is written in `AppPaths` of the backend
  and of the macOS and Linux clients, and in the three IDE plugins; change them together.
- **A server set up before has the user, folders and root helper of the old name** (`ServerNames`, chosen by the stored
  login). An update leaves links with the old program names in the new build's folder.
- **Kept as they are, since a new name would not find what is there**: `refs/agents-tray/` in repositories, the labels
  of Mutagen's sessions, the ssh aliases `agents-tray-<id>`, the memory store's users `agents-tray-<id>`, the freeze's
  marks and `agents-tray.conf`, `agents-tray.db` (the plain database a first start converts).

The source was called Agents Toolkit for a few days before 0.14.0. No release carried that name, so nothing recognises it: a
build of those days is uninstalled by hand before this one is installed.

## The agents

- **Inherited session variables (Windows).** A process started inside a Claude Code session carries `CLAUDECODE`,
  `CLAUDE_CODE_SESSION_ID`… and a claude started with them thinks it is a child session (no transcript). Codex and
  Antigravity set their own. Windows Terminal passes the caller's environment on, so `ClaudeCommand.VariablesToDrop`
  removes them all, and the installer starts the app through `explorer.exe`.
- **Claude Code's `autoUpdates: false`** in `~/.claude.json` does not stop a native install; only
  `DISABLE_AUTOUPDATER` (or `DISABLE_UPDATES`, which also blocks `claude install`) does.
- **Codex rollouts since 0.169**: prompts are `event_msg` `item_completed` with a `UserMessage` item;
  `token_count.rate_limits` holds the last limit family heard, so only `limit_id` `codex` counts; windows are told by
  `window_minutes` (the free plan has only a monthly one); `used_percent` can pass 100. A rollout appears with the
  first prompt, old ones may become `.jsonl.zst` (skipped), and day folders use local time.
- **npm's codex on Windows** is `codex.cmd` → `node codex.js` → `codex.exe`: the scanner lists `codex.exe`, `run`
  starts the shim.
- **Codex's app-server daemon updates itself** hourly even when the CLI comes from npm; its own settings switch it off.
- **Antigravity runs its status-line command through `cmd /c` / `sh -c`**, at most every 300 ms, kills it after 5 s
  and disables it after 30 failures; the helper finds `agy` as its first ancestor of that name. `agy` also runs as an
  updater, hub, `acp` and in print mode, which the scanners drop; Homebrew's cask names it `antigravity`.
- **agy's login is one credential-store entry per OS user** (`gemini:antigravity`). It uses a file in its folder only
  when it detects SSH, WSL, a container or no D-Bus session. `agy --version` returns before flags are parsed: check a
  flag with `agy <flag> help`.
- **The Antigravity CLI's install script refuses to reinstall** and takes no version; its manifest names the latest
  build only, and its updater writes into the folder of its executable, a package manager's copy too.

## Processes and the OS

- **A process's folder on Windows is only in its PEB**: `WindowsProcessInspector` reads
  `RTL_USER_PROCESS_PARAMETERS` (folder, command line, environment); 32-bit targets are skipped.
- **macOS `KERN_PROCARGS2`** carries the environment after the arguments. Not tested on a Mac: an unreadable
  environment counts as the main Codex subscription.
- **Foreground lock (Windows)**: only the foreground process may activate windows. A second start calls
  `AllowSetForegroundWindow(ASFW_ANY)` before it signals; focusing a session retries after an empty `SendInput`.
- **A Windows Terminal process owns several windows**: pick one by its exact title.
- **Setting a Windows user variable blocks** while `WM_SETTINGCHANGE` goes to every window; freezes are written off
  the UI thread.
- **New tray icons start in the overflow (`^`) on Windows**; the app does not promote its own.
- **Reinstall while agents run**: each agent keeps the CLI loaded. Windows parks files in use in `.replaced\`, Linux
  installs into a new folder and moves the `current` link, macOS replaces the CLI by rename.
- **Unix socket paths** have at most 104 characters on macOS, whose temp folder is long: `TempDir` uses `att-` + 12
  hex digits.
- **A named pipe lingers after its server in the same process**: a test that starts a second backend on the same
  folder gives it another channel.
- **A `Process` raises `Exited` under a lock of its own**, and `WaitForExit` and `Dispose` take that lock too. A handler
  that takes the lock the stopping code holds while it waits never returns: the stop of the shared memory's store hung
  until `MemoryServer` took the process out under its lock and ended it outside.
- **ai-memory's wiki is a git repository**: its objects are read-only files, so a folder holding a store's data is not
  deleted before their attributes are cleared (Windows).
- **.NET's console on macOS and Linux** writes the terminal's keypad_xmit before its first output: printing commands
  write to the raw descriptors (`PlainConsole`).

- **A child's standard input is in the console's code page on Windows** unless `StandardInputEncoding` says UTF-8:
  text written there loses every character outside that code page, and the program may refuse the bytes as no
  UTF-8. `ProcessCommandRunner` sets it; a test with a fake runner or with ASCII text does not see the difference.

## SSH and servers

- **Windows OpenSSH (9.5) crashes now and then at exit** (0xC0000005, 0xC0000374) after the output arrived, and the
  exit code is lost. Commands whose result matters print it as their last line (`RemoteCommand.Reporting`), and every
  ssh child is killed after a timeout. Seen once: it printed its closing message and did not exit at all, so the call
  waited its whole limit.
- **The exit line must start a line.** A command whose output ends without a line break (`cat` of a key file, of a
  JSON file) takes the exit line into its last line, and the run counts as one that reported no exit. End such
  output with `echo`.
- **`pkill -f` matches the shell that runs it** when the pattern, or another word of the same command line, spells
  the name out. Write the pattern so that it does not match itself (`rela[y]`), and keep the name out of the rest of
  the line.
- **Windows ssh-keyscan (9.5) gets no key from current servers** (an unsupported key exchange); host keys are read
  through ssh (`HostKeyScanner`).
- **A backend started by `relay` must not inherit relay's standard streams** (`DetachStdio`): they are the SSH channel,
  and holding them keeps the session open.
- **Process streams used through `BaseStream` are not closed by `Process.Dispose`**: `SshProcess` closes them itself.
- **The root helper's job is a copy of the script that started it**: the arguments line put in place of `# @args`
  must leave a `--job` run alone, or the job starts itself again.
- **A process's ancestry ends at sshd's listener**: a full clean waits only for the service user's own processes.
- **A login while the account goes away** has its processes stopped or keeps the account in use; the helper expires
  the account first and tries `userdel` again.
- **apt raises the version of packages already there** when something it installs needs it; a clean does not
  downgrade them.
- **Test images**: Debian 11's mirrors are gone (the unsupported-OS case fakes `/etc/os-release` on Debian 12), apt
  mirrors sometimes answer "Hash Sum mismatch" (five tries), and test classes publishing the server part at once
  collide in `obj` (`ServerCollection`).

## Mutagen and git

- **Mutagen starts a daemon from any command** with that command's environment and reads `~/.mutagen.yml`: the tray
  sets `MUTAGEN_DISABLE_AUTOSTART=1` and `--no-global-configuration`.
- **`--ignore-vcs` skips `.git` folders, not `.git` files** (submodules, worktrees): the pattern `.git` comes first.
- **Git's ignored paths are not git's rules**: a build folder made later would be copied, so Mutagen gets git's rules
  translated.
- **Mutagen copies Windows files 0600 without the executable bit**: the server's copy gives git's 100755 files their
  bit after each exchange.
- **Git for Windows checks out CRLF by default**, so most Windows repositories ask the line-ending question; the
  server's git with `core.autocrlf=true` reads them as clean.

## Windows client (WinUI)

- **Caption over the card's top.** Windows App SDK keeps a non-client input window over the top 32 px that answers
  `HTCAPTION`, so buttons there ignored clicks; nothing tried removed it. The card's top is a 32 px title strip with
  nothing clickable.
- **A double click on the top edge maximized the card** despite `IsMaximizable = false`: `NoMaximize` swallows
  `WM_NCLBUTTONDBLCLK` and `SC_MAXIMIZE`.
- **`AppWindow.ResizeClient` without a title bar** makes the client 31 px taller; `CardWindow.ResizeClientExactly`
  takes it back off.
- **A namespace `Traika.Windows`** would hide WinRT's `Windows.*`, hence the root namespace `Traika.WinUI`.
- **SVG arcs with a radius a hair short** turn into NaN, Direct2D fails with `D2DERR_BAD_NUMBER` and the app dies:
  every mark goes through `SvgPathData.Simplify` (arcs become cubic curves).
- **NativeAOT and WinRT**: an `ItemsSource` set to a generic .NET list fails (E_INVALIDARG), and any object handed to
  WinRT needs a partial, non-generic class of the project: lists go through `controls:Ui.Items`, commands are
  `RelayCommand`.
- **`AppWindow.Presenter is OverlappedPresenter` is false under NativeAOT**: the windows create and set their own.
- **NativeAOT publish** finds the linker through vswhere on PATH: `publish-windows.ps1` adds the Visual Studio
  Installer folder.
- **An unpackaged WinUI publish needs `EnableMsixTooling`**, or `traika.pri` is missing and the first window
  fails with "XAML parsing failed"; WinRT's real message is in `Exception.Data["RestrictedDescription"]`, which App
  logs.
- **Acrylic follows the window's activation**: a card shown without the focus looked dimmed, so `FlyoutAcrylic` keeps
  `IsInputActive` true. The theme is set once the view exists.
- **x:Bind binds static properties, not constants**; **XAML resources keep their types** (a column width is a
  `GridLength`, not an `x:Double`); **two attached properties of one name on an element** break the XAML compiler.
- **A nested view whose x:Bind getter throws without a view model** must get it before its first layout: make the
  view in code with its view model.
- **WinUI builds what a change showed in the next layout pass**, and a removed control throws on every property: the
  test engine runs `UpdateLayout` first and reports such a control as detached.
- **WinUI cannot raise Tapped from code**: clicks on non-buttons are `controls:Tap.Command` (Enter:
  `Submit.Command`); buttons are clicked through UI Automation peers.
- **WinUI has no middle ellipsis**: paths use `controls:Ellipsis.Middle`.
- **`Path` in WinUI code** also means `System.IO.Path`: the controls alias it.
- **The test project gets the Windows App SDK's start-up sources twice** (CS0436): they are turned off there.
- **A Debug build** copies the CLI, the backend and `mutagen-ssh\ssh.exe` + `scp.exe` beside the app; a stale CLI
  there answered "Unexpected argument". The build, the CLI's publish and `publish-windows.ps1` fail when a shim is
  missing.
- **A library copied beside the app only when missing goes stale.** SQLite's package was replaced by another whose
  `SQLitePCLRaw.batteries_v2.dll` has the same name; the old file stayed beside the Debug app and the backend died at its
  start (`provider.e_sqlite3` not found, only in the Windows event log). The copy now follows every build for all
  libraries the app does not bring itself.
- **The test engine's `text` of a Button is its string content, not its `AutomationProperties.Name`**: a row button
  with text blocks inside has no `text`; a spec reads its `texts` (the shown text blocks in visual order).
- **`--screenshots` and a page's own reads**: a page that reads the demo backend when it comes up can answer after the
  made-up facts were shown and replace them. The capture waits for the page's reads before it shows its facts.
- **A sheet that opens a list's first item while the user may click another**: the later answer must not win. The
  toolkit history's sheet gives each request a ticket and shows only the last one's answer.

## MAUI UI library

- **MAUI 10 pads every layout by the safe area**, and Mac Catalyst counted the hidden title bar as unsafe:
  `Styles.xaml` sets `SafeAreaEdges` None for layouts and the card page.
- **A value set from code outranks a DynamicResource**: `AgentMarkView` fills from resources only.
- **HorizontalStackLayout and Auto grid columns measure with unlimited width**, so labels never truncate: use a star
  column, a `ShrinkRow` or `MaximumWidthRequest`.
- **`Shapes.Path` is sealed**: the marks wrap one in a ContentView.

## Linux client

- **PyGObject initializes GTK when `Gtk` is imported**: the display backend and `GSK_RENDERER` are settled in
  `app.main` first, and the single instance even earlier, without a display.
- **GLib names the program after `argv[0]` (`python3`)**, which breaks `StartupWMClass`: `app.main` sets the program
  name to the application id.
- **The process name is `python3`**: match the command line (`pgrep -f traika.py`).
- **GNOME's AppIndicator extension** needs `Activate` in `Introspect`, opens the menu on a click and sends `Activate`
  on a double click, and merges a new menu layout into its items by id. Ids are kept stable per item
  (`tray/layout.py`), and only the root is rebuilt. Its top bar is dark in the light style too.
- **A start with `--show`** lost the card to the window's first activation and deactivation: it shows 500 ms later.
- **GTK selects a selectable label whole when the focus passes through it**: such labels stay out of the focus chain.
- **`Gtk.WidgetPaintable` starts where the widget first draws**: the test engine draws the window and cuts it.
- **A `Gtk.Entry` ignores `gtk_widget_activate`**: the engine emits the entry's own `activate`.
- **asyncio on GLib's loop** needs `GLibEventLoopPolicy`, deprecated in Python 3.14 and due to go in 3.16.
- **Reinstall pruning**: `cp -a` gives every install folder the archive's time, so the installer keeps the two newest
  by name and never the one `current` points at. Archives packed on Windows lose the executable bits: `install.sh`
  sets them. `Environment.ProcessPath` resolves `current`, so the installer passes `--command-path`.

## macOS

- **TCC keeps "may control Terminal" per designated requirement**, which is the cdhash for an ad-hoc signature, so a
  new build may be asked again. The app run from a shell counts as Terminal: start it with `open`. Over SSH the login
  keychain and trust settings are out of reach, and a locked screen makes codesign wait for a dialog nobody sees.
- **An imported PKCS#12's key is named "Imported Private Key"**; `-T /usr/bin/codesign` lets codesign use it without
  a partition list. `security find-certificate -c` matches part of a name, and some `security import` versions refuse
  OpenSSL 3's PKCS#12: the installer uses LibreSSL (`/usr/bin/openssl`).
- **`open` right after the app quit** can go to the exiting instance (error -600): the installer waits until the
  app's process is gone, then retries up to five times.
- **`NSApp.terminate` from a main-actor task hangs**: the app quits through `perform(…, afterDelay: 0)`.
- **SwiftUI in a window that is not drawn** holds back updates: the test engine lays out every listed window before it
  reads the registry.
- **A control registers again only when its snapshot changes**: whatever the engine reads must be in the snapshot.
- **SwiftUI's `.sheet` on the settings window outlived its binding**: after the model dropped the sheet, its view stayed
  alive and its controls stayed registered (the e2e waited in vain for `<name>-sheet` to hide). The settings present
  their sheet with AppKit's `beginSheet` / `endSheet` (`SettingsSheetPresenter`), and a sheet's frame draws nothing
  once the model no longer holds it.
- **"Click wallpaper to reveal desktop"** sweeps a `Transient` window off-screen and leaves it there: the card is
  `Stationary`.
- **"failed to produce diagnostic for expression"**: a SwiftUI body with ternaries over untyped closures (an action
  that is nil while a button is off) is too much for the type checker. Give the closures their type
  (`(@MainActor () -> Void)?`) and split the body into small views.
- **The runtime pack's files come out of NuGet 0755**, and macOS's bash is 3.2 (no `mapfile`; empty arrays need
  `${a[@]+"${a[@]}"}` under `set -u`): `package-linux-server.sh` sets each mode itself.

## Build, scripts and C#

- **System.Text.Json source generation and positional records**: an init-only property the JSON leaves out arrives
  as null (coalesce it in `init`), and removing a property from the type info unbinds the constructor: `WireOmissions`
  switches it off instead.
- **C# raw interpolated strings**: n `$` allow at most n-1 consecutive literal braces.
- **A backend opened in a test's own process uses the real agents' folders** (`~/.claude`, `~/.codex`, `~/.gemini`):
  a scratch data folder redirects only the tray's own files. A test that makes the backend write into an agent's
  folder (the shared memory's entries, a status line) gives `BackendOptions.Agents` scratch folders and checks that
  the entries landed there. The e2e sandbox is another matter: its backend is a process of its own with another home.
- **A failed assertion hidden by the cleanup**: a `using` whose `Dispose` throws (a scratch folder that holds a
  store's read-only files) replaces the test's own failure. Make the folder deletable in a `finally` first.
- **ai-memory scopes an MCP call by the session's project**: a tool call made before any session of that folder
  exists goes to the fallback project (`scratch`), and the same call after a session start is about the folder's
  project. A check that writes and queries through the bridge sends a session-start hook first, as an agent does.
- **Tests with Windows paths in their data** fail on Linux and macOS: they carry `[Trait("Paths", "Windows")]`.
- **Git Bash**: GNU tar reads `C:/…` as `host:path` (give it `/c/…`); an argument that starts with `/` is converted for
  a Windows program (`MSYS_NO_PATHCONV=1`); file modes follow the name (every `.dll` executable, an ELF file not), so
  `package-linux-server.sh` sets each entry's mode by name.
- **Windows PowerShell 5.1**: `$PSScriptRoot` is empty in parameter defaults (set them in the body), and
  `Start-Process -Wait` can hang on a GUI app (use `-PassThru` and `WaitForExit(timeout)`).
