# Test plan: Windows

The plan for Windows 10/11 (x64). Case format, effect tags, runs and the rules for an agent are in the
[common README](../README.md); this file resolves the placeholders, prepares the machine and lists the fixtures.

Windows is the platform the app has been run on most; a release run is usually **Smoke**, a run after changes in
several areas **Regression**.

> The settings database is encrypted. Wherever a case looks into `settings.db`, look into a plain copy:
> `agents-toolkit-cli settings-export $env:TEMP\settings-copy.db`, then `sqlite3 $env:TEMP\settings-copy.db "…"`.
> Make a new copy for each look and delete it afterwards.

## Files

[01-install](01-install.md) · [02-tray](02-tray.md) · [03-card](03-card.md) · [04-subscriptions](04-subscriptions.md) ·
[05-sessions](05-sessions.md) · [06-settings](06-settings.md) · [07-installations](07-installations.md) ·
[08-launch-configurations](08-launch-configurations.md) · [09-cli](09-cli.md) · [10-robustness](10-robustness.md) ·
[11-launch-methods](11-launch-methods.md) · [12-remote-agents](12-remote-agents.md) ·
[13-shared-memory](13-shared-memory.md) · [14-shared-toolkit](14-shared-toolkit.md)

## Placeholders

| Placeholder | Value |
|---|---|
| `<data>` | `%LOCALAPPDATA%\AgentsToolkit` |
| `<install>` | `%LOCALAPPDATA%\Programs\AgentsToolkit` (default `-Target` of `install.ps1`) |
| `<app>` | `<install>\agents-toolkit.exe` |
| `<cli>` | `<install>\agents-toolkit-cli.exe` |
| `<home>` | `%USERPROFILE%` |
| `<work>` | `<home>\agents-toolkit-test` (made in Preparation) |
| `<archive>` | `agents-toolkit-<version>-win-x64.zip` with its `.sha256` |
| `<server>`, `<login>`, `<password>` | a Debian or Ubuntu test server's address, a throwaway sudo login made for the run and its password ([12-remote-agents](12-remote-agents.md)) |

Shell for the steps: Windows PowerShell 5.1 (`powershell -NoProfile`) unless a step says otherwise.

## What is particular to Windows

- The icon lives in the notification area; Windows 11 puts a new icon under `^` first and the app never promotes itself.
- The card is a flyout next to the tray with an acrylic background; Esc closes it.
- Settings and the session history open in their own windows, centred on the tray's monitor.
- The tray menu is a native Win32 popup menu. The card's menus ("+", the view button, the folder arrow, tiles, the
  configuration button in a tile's details) and the history window's tab menus are drawn by the app at the pointer,
  inside the card or the window, the same on every OS (CARD-34).
- New agents open in Windows Terminal: a new window or a tab of the last one (Settings → Launch → Terminal).
- **Go to window** selects the session's Windows Terminal tab (UI Automation).
- Global keyboard shortcuts exist (Settings → Keyboard shortcuts).
- The archive needs the .NET 10 Runtime (for the CLI and the backend; the client itself is NativeAOT); the installer checks for it.

## Preparation

Once per run, before any `config` case:

1. Quit the app: tray menu → **Exit**, or `& "$env:LOCALAPPDATA\Programs\AgentsToolkit\agents-toolkit.exe" --exit`.
2. Back up the app's data (it holds the settings database `settings.db`; copy it with the app quit, so its `-wal` is
   folded in) and the agents' settings. Reading the database needs `sqlite3` (`winget install SQLite.SQLite` once, then a
   new terminal), e.g. `sqlite3 "$env:LOCALAPPDATA\AgentsToolkit\settings.db" "select language, terminal from general_settings"`:

   ```powershell
   $b = "$env:USERPROFILE\agents-toolkit-backup-$(Get-Date -Format yyyyMMdd-HHmm)"
   New-Item -ItemType Directory $b | Out-Null
   if (Test-Path "$env:LOCALAPPDATA\AgentsToolkit") { Copy-Item -Recurse "$env:LOCALAPPDATA\AgentsToolkit" "$b\data" }
   foreach ($f in "$env:USERPROFILE\.claude\settings.json", "$env:USERPROFILE\.gemini\antigravity-cli\settings.json",
                  "$env:USERPROFILE\.codex\config.toml") { if (Test-Path $f) { Copy-Item $f "$b\$(Split-Path $f -Leaf).$((Split-Path (Split-Path $f) -Leaf))" } }
   [Environment]::GetEnvironmentVariable('AGY_CLI_DISABLE_AUTO_UPDATE', 'User') | Set-Content "$b\agy-env.txt"
   ```

3. Make the test folders:

   ```powershell
   $w = "$env:USERPROFILE\agents-toolkit-test"
   'site-a', 'site-b', 'folder with spaces', 'проект' | ForEach-Object { New-Item -ItemType Directory -Force "$w\$_" | Out-Null }
   ```

4. Write down the versions under test: the archive name, `claude --version`, `codex --version`, `agy --version`,
   `[Environment]::OSVersion.Version`, `wt --version` (or the Windows Terminal version in Settings → Apps).
5. Make the icon reachable: Settings → Personalization → Taskbar → Other system tray icons → agents-toolkit → On
   (`system`), or set **Open or close the card** in Settings → Keyboard shortcuts and use it.
6. Start the app: `explorer.exe "$env:LOCALAPPDATA\Programs\AgentsToolkit\agents-toolkit.exe"` (through Explorer, so it does
   not inherit the shell's environment). The installer adds no Start menu entry; `-Autostart` adds a Startup shortcut.

After the run: quit the app, copy `$b\data` back over `<data>` (remove `<data>` first), put the settings files back,
restore `AGY_CLI_DISABLE_AUTO_UPDATE` from `agy-env.txt`, put `<home>\.claude\history.jsonl` back if a recipe below
changed it, start the app.

Agents' first starts change their own files too: Claude's onboarding and folder trust (`<home>\.claude.json`), Codex's
sandbox question on Windows (`config.toml`, backed up above), agy's trusted folders. Note them in the run log.

## Recipes

**Prompt history** (Claude prompts in a few folders, for the folder menus): back up `<home>\.claude\history.jsonl`,
then append made-up lines; the newest line is the last, and the menus list the folders newest first.

```powershell
$h = "$env:USERPROFILE\.claude\history.jsonl"; $w = "$env:USERPROFILE\agents-toolkit-test"
if (Test-Path $h) { Copy-Item $h "$b\claude-history.jsonl" }
$utf8 = New-Object Text.UTF8Encoding $false
foreach ($f in 'site-b', 'missing-folder', 'folder with spaces', 'проект', 'site-b', 'site-a') {
  $line = @{ display = 'test'; timestamp = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds(); project = "$w\$f" } | ConvertTo-Json -Compress
  [IO.File]::AppendAllText($h, $line + "`n", $utf8) }
```

`missing-folder` is never made (the menus skip it) and `site-b` comes twice (the menus list it once). Type the
lines into the console, or save them as UTF-8 **with** BOM: Windows PowerShell 5.1 reads a script without a BOM as
ANSI and garbles `проект`. For the 8-folder cap, add more folders (`<work>\extra\x1` … `x9`, made first). Afterwards
put the copy back (or delete the file if there was none).

**Light or dark mode without the Settings app** (Personalization → Colors is locked on a Windows that is not
activated): set the registry values the Settings app sets and broadcast the change, from a shell in the desktop
session (not over SSH). `SystemUsesLightTheme` is the Windows (taskbar) mode, `AppsUseLightTheme` the app mode;
1 = light, 0 = dark.

```powershell
$k = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
Set-ItemProperty $k SystemUsesLightTheme 0; Set-ItemProperty $k AppsUseLightTheme 0
Add-Type -Namespace W -Name U -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, UIntPtr w, string l, uint f, uint t, out UIntPtr r);'
$r = [UIntPtr]::Zero; [void][W.U]::SendMessageTimeout([IntPtr]0xffff, 0x1A, [UIntPtr]::Zero, 'ImmersiveColorSet', 2, 5000, [ref]$r)
```

The same page's transparency (`EnableTransparency` under the same key, 1/0) and accent colour
(`HKCU:\Software\Microsoft\Windows\DWM` `AccentColor`, a DWORD in 0xAABBGGRR order) are locked too: set them the same
way and send the same broadcast. Note the old values first and put them back after the case.

**Sign out and in on a VM**: an agent driving a VM through an in-session helper loses control at the sign-out, and
autologon signs in only at boot. Use a reboot instead: autologon signs in and the Startup folder runs as at a sign-in.

**Settings file without a status line** (a fresh Claude Code writes no `<home>\.claude\settings.json`):
`'{"$schema":"https://json.schemastore.org/claude-code-settings.json","cleanupPeriodDays":30}' | Set-Content -Encoding ascii "$env:USERPROFILE\.claude\settings.json"`

## Notes for an agent on Windows

- Run the app and its switches (`--show`, `--exit`) from the desktop session: a terminal on the desktop, or a
  scheduled task that runs only when the user is signed in. From a non-interactive session (SSH) a GUI start fails or
  crashes, and `--exit` may not reach the app.
- Windows 11 cannot move the taskbar and shows the tray only on the main display; a VM usually has one display.
- Codex on Windows may ask its sandbox question (admin / non-admin / quit) at every start until it is answered;
  answering writes `config.toml`.

## Fixtures

| Fixture | How to reach it |
|---|---|
| **clean data** | app quit, `<data>` renamed away, app started: the first-run state (a new `settings.db` with empty tables: no `general_settings` row until a setting changes, no subscription rows until a subscription changes). The agents' own files stay: Recent and the folder menus still show their finished sessions and prompts |
| **three agents** | Claude Code, Codex CLI and the Antigravity CLI installed as their documentation describes, each main login signed in (`claude`, `codex login`, `agy`) and past its first-run screens; the card shows three main tiles, and Settings → Agents → Subscriptions lists each agent's main row (Codex's only once it is signed in) |
| **claude only** | only Claude Code found: on a test machine uninstall the others, or rename their executables and data folders (`~\.codex`, `~\.gemini`) away for the case |
| **second Claude subscription** | a Claude subscription added with "+" in a folder of its own (SUB-43), signed in with a second account |
| **second Codex subscription** | a Codex subscription besides the main one, signed in: `<data>\codex\<id>\auth.json` exists |
| **second Antigravity subscription** | an Antigravity subscription besides the main one, signed in: `<data>\agy\<id>\antigravity-cli\antigravity-oauth-token` exists |
| **live sessions** | from the tray: one idle Claude session in `<work>\site-a`, one Codex session with one prompt sent in `<work>\site-b`, one idle `agy` session in `<work>\folder with spaces` |
| **finished sessions** | at least 3 finished sessions per agent across `site-a`, `site-b` and `folder with spaces`, some with a one-word prompt (Claude and Codex keep a session only once it had a prompt) |
| **prompt history** | Claude prompts in `site-a`, `site-b`, `folder with spaces`, `проект` and a missing folder, without spending quota: see the recipe above |
| **many subscriptions** | 17 or more subscriptions in total (Claude folder subscriptions can repeat under different names) |
| **server** | a Debian 12+ or Ubuntu 22.04+ machine with systemd, reachable over SSH, with a throwaway sudo login (`<login>`, `<password>`) and no other tray's server part; [12-remote-agents](12-remote-agents.md) sets it up and cleans it back |
| **demo data** | `& <app> --screenshots <folder>` renders the README images from made-up data: a visual reference for layout cases (takes the focus for a few seconds) |

Limits and states can be fed without spending quota: [09-cli.md](09-cli.md#payloads) has status-line payloads to pipe
into `<cli> statusline`; the records they write make tiles and sessions show the given numbers.

## Evidence on Windows

| What | Where / how |
|---|---|
| a process's command line | `Get-CimInstance Win32_Process -Filter "Name='codex.exe'" \| Select ProcessId, CommandLine` |
| a user variable | `[Environment]::GetEnvironmentVariable('<NAME>', 'User')` |
| the Startup shortcut (autostart) | `shell:startup` → `Agents Toolkit.lnk` |
| the app's logs | `<data>\logs\app-*.log` (the app), `<data>\logs\cli-*.log` (the helper): `app-<yyyyMMdd>.log`, then `app-<yyyyMMdd>_001.log`… past 1 MB, the last 7 of each kind kept; a line is `<yyyy-MM-dd HH:mm:ss.fff zzz> <INF\|WRN\|ERR> <class>: <message>`, an error's stack below it; the newest file: `Get-ChildItem "<data>\logs\app-*.log" \| Sort-Object LastWriteTime \| Select-Object -Last 1 \| Get-Content -Tail 5` |
