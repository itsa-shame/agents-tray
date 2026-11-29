# Install, update, uninstall, start switches

The release archive and its `install.sh` (in the repository `scripts/deploy-macos.sh`), the source installer
`scripts/install-macos.sh`, the status lines the installer writes, updating, uninstalling (`install.sh --uninstall` and
by hand), the single instance and the app's own switches (`--show`, `--exit`, `--screenshots`, `--render-icons`). The
status-line commands themselves are checked in [09-cli.md](09-cli.md); the menu-bar icon in [02-tray.md](02-tray.md).

Most cases change the installed app or the agents' settings (`system`): run them on a test Mac, or with the person's
OK, after the backup in the [Preparation](README.md#preparation). The installer puts the app into `/Applications` as
the user and asks for an administrator password only when that folder or an older bundle there is not the user's
(INS-32); an administrator account can usually write `/Applications` without one.

Run from Terminal on the Mac (not over SSH), the installer also signs the app with a local code-signing identity,
"Agents Tray Local Signing", created once in the login keychain (INS-36), and has macOS ask right away whether Agents
Tray may control Terminal (INS-35). Over SSH it asks nothing and signs ad hoc unless the identity already exists.

### INS-01 · The archive matches its .sha256 and holds the installer and the app
`P2` · `safe`

**Needs:** `<archive>` and `<archive>.sha256` downloaded from the release into an empty folder.

1. `shasum -a 256 -c agents-tray-<version>-macos-arm64.tar.gz.sha256`
2. `tar -xzf agents-tray-<version>-macos-arm64.tar.gz`; `ls -R agents-tray-<version>-macos-arm64 | head`

**Expect:**
- Step 1 prints `agents-tray-<version>-macos-arm64.tar.gz: OK`.
- The folder holds `install.sh` and `app/`; `app/` holds `Agents Tray.app` and `agents-tray-cli`.

### INS-02 · A fresh install with the defaults
`P1` · `system`

**Needs:** the app not installed (`<bundle>` absent, no 0.7.0 copy in `~/Applications`); Claude Code installed;
INS-01 done.

1. `bash agents-tray-<version>-macos-arm64/install.sh`

**Expect:**
- Among its lines the script prints `Status line added to <home>/.claude/settings.json: …` (it creates the file when
  there is none), `Installed Agents Tray: /Applications/Agents Tray.app`, `Helper (status line, agents): <cli>`,
  `Started. It lives in the menu bar …` and `To open it later: …`, and ends without an error (exit code 0).
- No line starts with terminal escape sequences: run it as `script -q <log> bash …/install.sh` and `cat -v <log>`
  shows no `^[[?1h^[=`.
- The app starts by itself: the robot head appears in the menu bar; no Dock icon appears
  (`lsappinfo info -only ApplicationType "Agents Tray"` says `UIElement`).
- `<data>/logs/app.log` gets a line `started on MacOS`.

### INS-03 · What the install leaves on disk
`P2` · `safe`

**Needs:** INS-02 done.

1. `ls -ld "<bundle>"`; `ls "<bundle>/Contents/MacOS"`; `ls -l "<cli>"`
2. `/usr/libexec/PlistBuddy -c 'Print :LSUIElement' "<bundle>/Contents/Info.plist"`
3. `codesign --verify --deep --strict "<bundle>" && echo verified`

**Expect:**
- `<bundle>` is in `/Applications` and belongs to the user (installed without sudo where `/Applications` is
  writable); it holds the app's executable. `<cli>` is executable and lives in `<data>/bin`, outside the bundle, which
  stays sealed. Nothing is left in `~/Applications`.
- Step 2 prints `true` (a menu-bar app without a Dock icon). Step 3 prints `verified`.
- No password prompt appeared during the install on an account that can write `/Applications`.

### INS-04 · Claude Code's status line is set, with a backup
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` exists without a `statusLine` key (Claude Code's native installer writes
none: make one with the README's recipe; INS-02 covers the missing file); the app not installed.

1. Run the installer as in INS-02.
2. Open `<home>/.claude/settings.json`.

**Expect:**
- `"statusLine": { "type": "command", "command": "\"/Users/<user>/Library/Application Support/AgentsTray/bin/agents-tray-cli\" statusline" }`:
  the path in double quotes, since it holds a space.
- Every other key is unchanged; a `settings.json.bak-agents-tray-<yyyyMMdd-HHmmss>` file holds the old content.

### INS-05 · The Antigravity status line is set only when agy is installed
`P2` · `system`

**Needs:** two runs: one with the Antigravity CLI installed (`<home>/.gemini/antigravity-cli` exists, or
`<home>/.local/bin/agy`, or `agy` on PATH), one on an account without any of them. For the second, a scratch home
keeps the real install alone: `s=~/agents-tray-test/scratch-home; mkdir -p "$s"`.

1. With agy installed: run the installer; open `<home>/.gemini/antigravity-cli/settings.json`.
2. Without agy: `HOME="$s" PATH=/usr/bin:/bin:/usr/sbin:/sbin bash agents-tray-<version>-macos-arm64/install.sh --apps "$s/Applications" --no-start`;
   look for `$s/.gemini`. Remove `$s` afterwards.

**Expect:**
- Step 1: `statusLine` is `{ "type": "command", "command": "'/Users/<user>/Library/Application Support/AgentsTray/bin/agents-tray-cli' statusline --agent antigravity", "stack_with_default": true }`
  (single quotes: agy runs it through `sh -c`); a backup exists when the file existed before.
- Step 2: nothing about Antigravity is printed and no `$s/.gemini` folder is created.

### INS-06 · Another status line is left alone
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` with `"statusLine": { "type": "command", "command": "my-own-statusline" }`.

1. Run the installer.

**Expect:**
- It prints `… already has another statusLine; left it unchanged.` and `The status line was not installed (exit code 3).`;
  the install itself finishes and the app starts.
- `statusLine` still runs `my-own-statusline`; no backup was written for this run.

### INS-07 · Running the installer again changes no status line
`P3` · `system`

**Needs:** INS-02 done.

1. Run the same installer again.

**Expect:**
- It prints `Status line already set in <home>/.claude/settings.json` (and the same for Antigravity where installed).
- No new `settings.json.bak-agents-tray-*` file appears.

### INS-08 · --no-statusline leaves the agents' settings alone
`P2` · `system`

**Needs:** the app not installed; note `shasum` of both `settings.json` files.

1. `bash agents-tray-<version>-macos-arm64/install.sh --no-statusline`

**Expect:**
- Both files have the same checksum as before; no backup appears. The app is installed and started.

### INS-09 · --no-start installs without starting
`P2` · `system`

1. Quit the app; `bash agents-tray-<version>-macos-arm64/install.sh --no-start`

**Expect:**
- The script prints `Not started (--no-start).`; no `agents-tray` process runs afterwards (`pgrep -l agents-tray`
  prints nothing); no menu-bar icon.
- `open "<bundle>"` afterwards starts it.

### INS-10 · --autostart starts the app at login
`P2` · `system`

**Needs:** no `~/Library/LaunchAgents/app.agentstray.tray.plist`; a test Mac for step 3 (logging out ends everything
the person has open).

1. Install with `--autostart`.
2. `cat ~/Library/LaunchAgents/app.agentstray.tray.plist`
3. Log out and log in again.

**Expect:**
- The script prints `Autostart: <home>/Library/LaunchAgents/app.agentstray.tray.plist`.
- The plist has `Label` `app.agentstray.tray`, `ProgramArguments` `/usr/bin/open -a /Applications/Agents Tray.app` and
  `RunAtLoad` true.
- After logging in, the menu-bar icon appears without starting the app by hand.

### INS-12 · The downloaded app starts without a Gatekeeper prompt
`P2` · `system`

**Needs:** the archive downloaded with a browser (quarantined: `xattr -l <archive>` shows `com.apple.quarantine`), or
marked so with the README's recipe; the app not installed.

1. Unpack (`tar` passes the mark on to `install.sh`, the CLI and the bundle's files) and install as in INS-02.
2. `xattr -lr "<bundle>" | grep quarantine`; `xattr -l "<cli>"`; `codesign -dvv "<bundle>" 2>&1 | grep -E 'Signature|Authority'`
3. Quit the app; open `<bundle>` from Finder by double click (or `open "<bundle>"`, the same LaunchServices path).

**Expect:**
- Step 2: no `com.apple.quarantine` on the bundle or the CLI; the bundle is signed by
  `Authority=Agents Tray Local Signing` (or `Signature=adhoc` when installed over SSH or with `--ad-hoc`).
- Neither the install's start nor step 3 shows "cannot be opened because the developer cannot be verified".

### INS-14 · Updating while the app runs
`P1` · `system`

**Needs:** an older version installed and running (or the same version for a same-version check); `<data>/config.json`
with some settings (change one first, for example Settings → Tiles → **Icons** → **OK**); and `<data>/accounts.json`,
which exists only once a subscription changed (rename one in the settings). Without it, check `config.json` alone.

1. Copy `<data>/config.json` and `<data>/accounts.json` aside.
2. Run the newer archive's `install.sh`.

**Expect:**
- The running app quits (its icon goes away) and the new one starts; one menu-bar icon only, one `agents-tray`
  process. The installer prints `Started. …`, never `_LSOpenURLsWithCompletionHandler() failed with error -600`.
- `/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "<bundle>/Contents/Info.plist"` is the new version.
- `config.json` and `accounts.json` are unchanged.

### INS-15 · Updating while an agent started from the tray runs
`P2` · `system` `agent`

**Needs:** **Terminal control** (README); Claude signed in and past its first-run screens in Terminal (on a Mac where
it never ran there: theme, security notes, an offer to change Terminal's Option-as-Meta setting, which Esc declines,
folder trust); a Claude session started from the tray in `<work>/site-a` and still open.

1. Run the archive's installer again.
2. In the running session, send a one-word prompt.
3. Start another agent from the tray (menu or card).

**Expect:**
- The install finishes without an error about a busy file: the CLI is replaced by rename (`ls -i "<cli>"` shows a new
  inode; the running session keeps the old file).
- The running session keeps working; its reply writes a new record into `<data>/status/`.
- The new agent starts normally with the new CLI.

### INS-18 · Uninstall
`P2` · `system`

**Needs:** the app installed with `--autostart`; status lines set for Claude Code and Antigravity; no agent running.

1. `bash agents-tray-<version>-macos-arm64/install.sh --uninstall`
2. Check `<home>/.claude/settings.json`, `<home>/.gemini/antigravity-cli/settings.json`, `<bundle>`, `<cli>`,
   `~/Library/LaunchAgents/app.agentstray.tray.plist` and `<data>`.

**Expect:**
- The app quits (icon gone, no `agents-tray` process). The script prints `Status line removed from …` for both files,
  `Removed /Applications/Agents Tray.app` and `Agents tray is uninstalled. Its settings and logs stay in <data>; …`.
- Neither `settings.json` has a `statusLine` any more; each got a `settings.json.bak-agents-tray-*` backup.
- `<bundle>`, `<cli>` and the LaunchAgent are gone; `<data>` is still there with `config.json` and `accounts.json`
  (where they existed) unchanged.
- No password prompt (the bundle was the user's; a root-owned one: INS-32).

### INS-21 · The source installer
`P3` · `system`

**Needs:** a clone, the .NET 10 SDK, the `maui-maccatalyst` workload (`sudo dotnet workload install maui-maccatalyst`)
and the Xcode version it asks for.

1. `bash scripts/install-macos.sh --no-statusline`

**Expect:**
- It builds the app, installs `<bundle>` and `<cli>` exactly as the archive does and starts the app; the temporary
  build folder is gone afterwards.

### INS-22 · An unknown installer option is refused
`P3` · `safe`

1. `bash agents-tray-<version>-macos-arm64/install.sh --autostrat; echo $?`

**Expect:**
- `Unknown option: --autostrat` on stderr, exit code 2; nothing was installed or stopped.

### INS-35 · macOS asks about Terminal right after installing
`P1` · `system`

**Needs:** Terminal open (the installer runs in it); the Automation grant forgotten: `tccutil reset AppleEvents
app.agentstray.tray`; the person at the Mac to answer the dialog.

1. In Terminal run the archive's `install.sh`.
2. It prints `Checking whether Agents Tray may control Terminal … If macOS asks, answer Allow (OK).`; when the dialog
   appears, the person answers **Allow** (OK).
3. Read the installer's output and `<data>/logs/app.log`.
4. Start an agent from the card (**New agent**).

**Expect:**
- The dialog names **Agents Tray** (not Terminal) and its text says the app opens Terminal to start agents and brings a
  session's tab to the front.
- The installer prints `Terminal: allowed` (and an iTerm2 line only if iTerm2 is installed), then starts the app; no
  Terminal window was opened by the question.
- `app.log` has the answer of the `--request-automation` run.
- Step 4 opens the agent's Terminal window at once, without another question.
- Answering **Don't Allow** instead (on a second try after `tccutil reset`) still completes the install and prints the
  refusal (`Terminal: not allowed; to allow it later: System Settings > …`); the first New agent then shows "Agents
  Tray may not control Terminal" with where to allow it, not a hang (`app.log`: `osascript ended with 1: … (-1743)`).
- Leaving a question unanswered at the first New agent (after `tccutil reset`, before any install-time question) ends,
  after about 2 minutes, in "Agents Tray may not control Terminal" or "No answer to macOS's question".

### INS-36 · The local signing identity keeps the Terminal grant across updates
`P1` · `system`

**Needs:** Terminal open; no identity yet (`security find-identity -v -p codesigning` does not list "Agents Tray Local
Signing"); the person at the Mac (screen unlocked) for the trust dialog.

1. Run `install.sh`; confirm the trust dialog with your password.
2. `security find-identity -v -p codesigning`; `codesign -d -r- "<bundle>"`.
3. Answer the Terminal question with **Allow** (INS-35). Run the same `install.sh` again (an update).
4. `codesign -d -r- "<bundle>"` again; start an agent from the card.

**Expect:**
- Step 1 prints `Creating the code-signing identity…` and `Signed with "Agents Tray Local Signing".`; it asks for no
  keychain password in the terminal, prints no `SecItemCopyMatching` error, and codesign asks nothing.
- Step 2: the identity is listed as valid; the designated requirement reads `identifier "app.agentstray.tray" and
  certificate leaf = H"…"` (no cdhash).
- Step 3's second install creates no new identity, asks for no password, prints `Terminal: already allowed`.
- Step 4: the same requirement as in step 2; the agent starts without a new Terminal question.

### INS-37 · Ad hoc signing and removing the identity
`P2` · `system`

**Needs:** INS-36 done.

1. Run `install.sh --ad-hoc`; `codesign -dvv "<bundle>" 2>&1 | grep -E 'Signature|Authority'`.
2. Run `install.sh --uninstall --remove-signing-identity`; `security find-identity -v -p codesigning`.
3. Run `install.sh --uninstall` on a fresh install (without the option).

**Expect:**
- Step 1: `Signature=adhoc`, no `Authority=` line; the install otherwise completes.
- Step 2: the app is removed and "Agents Tray Local Signing" is no longer listed.
- Step 3 keeps the identity and prints how to remove it (`security delete-identity …` or `--remove-signing-identity`).

### INS-23 · A second start opens the running app's card
`P1` · `safe`

**Needs:** the app running, the card closed.

1. `"<app>" &` (start the executable itself; `open` would only activate the running app).

**Expect:**
- The running app's card opens under its menu-bar icon; no second icon; `pgrep -l agents-tray` lists one process after
  a moment.

### INS-24 · --show opens the card
`P2` · `safe`

1. With the app running and the card closed: `"<app>" --show`
2. Quit the app; `"<app>" --show &`

**Expect:**
- Step 1: the card opens.
- Step 2: the app starts and opens its card right away (`app.log`: `card: shown with the app; its NSWindow is not
  there yet`, then `card: NSWindow found after … ms` and `card: shown at …, visible True`).

### INS-25 · --exit quits the running app
`P2` · `safe`

1. With the app running: `"<app>" --exit`
2. Run it again with nothing running.

**Expect:**
- Step 1: the menu-bar icon goes away; no `agents-tray` process remains; `app.log` ends with `exit`. Agents started from
  the tray keep running.
- Step 2: returns at once; no app starts.

### INS-26 · --render-icons writes every icon state
`P3` · `safe`

1. `"<app>" --render-icons ~/agents-tray-test/icons`

**Expect:**
- `~/agents-tray-test/icons/tray-icons.png`: six columns (no sessions; 3 idle; 3 with 1 working; 12 with 2 working; and
  the two monochrome template states this Mac uses: a filled badge disc while one works, a ring while all wait) at
  16, 24 and 32 px, light panel above, dark below.
- The process ends by itself; a running app keeps its icon.

### INS-27 · --screenshots renders the README images from made-up data
`P3` · `safe`

1. `"<app>" --screenshots ~/agents-tray-test/shots` (the card shows on screen while it captures).

**Expect:**
- The folder gets `tray-icons.png`, `card-dark.png`, `card-light.png`, `card-tip-*.png`, `card-antigravity-*.png`,
  `history-*.png` (the history window), `settings-*.png`, `add-subscription-*.png` and `card-ru.png`, or, if
  the capture fails, `app.log` says `screenshots failed` with the reason (record it).
- The images show made-up data only; the process quits by itself; `<data>/config.json` is unchanged.
- The card images show it as it opens from the menu bar: the gear at the top, **New agent** at the bottom (CARD-38).

### INS-28 · The startup log names the OS and every agent install
`P2` · `safe`

1. Start the app; wait 10 s; open `<data>/logs/app.log`.

**Expect:**
- A line `started on MacOS`.
- Three lines `versions: claude: …`, `versions: codex: …`, `versions: antigravity: …`, each `not installed` or
  `<Method> <version> <path>` per install, separated by `; ` (Homebrew installs show as `Homebrew`).

### INS-30 · Uninstall by hand
`P3` · `system`

**Needs:** as INS-18.

1. Run, from the README's Uninstall section:

   ```bash
   "<cli>" uninstall-statusline
   "<cli>" uninstall-statusline --agent antigravity
   "<app>" --exit
   rm -rf "/Applications/Agents Tray.app"          # sudo rm -rf when the bundle is not yours
   rm -rf "$HOME/Applications/Agents Tray.app"     # where 0.7.0 put it
   rm -f ~/Library/LaunchAgents/app.agentstray.tray.plist "<cli>"
   ```

**Expect:**
- The first two print `Status line removed from …`; each file gets a backup and has no `statusLine` any more.
- `--exit` removes the menu-bar icon; no `agents-tray` process is left.
- `<data>` stays with `config.json`, `accounts.json` and the logs (its `bin/` is now empty); delete it by hand only
  when wanted.

### INS-31 · --apps puts the app into another folder
`P3` · `system`

The way CI's smoke install keeps everything in a scratch home. Run it with a scratch `HOME` too: the helper, the
status lines and the login item belong to the home, and `--uninstall` removes them.

**Needs:** `s=~/agents-tray-test/scratch-home; mkdir -p "$s"`; the real install as it is (note `ls -l "<cli>"` and
the `shasum` of both real `settings.json` files).

1. `HOME="$s" bash agents-tray-<version>-macos-arm64/install.sh --apps "$s/Applications" --no-start`
2. `ls "$s/Applications" "$s/Library/Application Support/AgentsTray/bin"`; `ls -ld "<bundle>"`
3. `HOME="$s" bash agents-tray-<version>-macos-arm64/install.sh --uninstall --apps "$s/Applications"`

**Expect:**
- Step 1 prints `Installed Agents Tray: <s>/Applications/Agents Tray.app` and `Not started (--no-start).`; no password
  prompt; the running app (if any) keeps running.
- Step 2: the bundle and the CLI are inside `$s`; the real `<bundle>`, `<cli>` and both real `settings.json` files are
  unchanged.
- Step 3 prints `Removed <s>/Applications/Agents Tray.app`; `$s/Applications` and `$s/…/bin` no longer hold the app
  or the CLI; the real install is untouched. Remove `$s` afterwards.

### INS-32 · /Applications not writable: sudo for the bundle only
`P3` · `system`

**Needs:** a test Mac; the app installed; its bundle made root's: `sudo chown -R root:wheel "<bundle>"` (the person
enters the password). The person enters every password in this case.

1. Run the archive's installer; when it asks, let the person enter the password.
2. `ls -ld "<bundle>"`; `ls -l "<cli>"`; `ps -o user= -p "$(pgrep -x agents-tray)"`; `xattr -lr "<bundle>" | grep quarantine`
3. `sudo -k` (sudo remembers a password for a few minutes); run the installer again and give a wrong password three
   times.
4. `sudo -k`; `bash agents-tray-<version>-macos-arm64/install.sh --uninstall` (the person enters the password).

**Expect:**
- Step 1 prints `Installing into /Applications needs administrator rights: sudo asks for your password.` before the
  password prompt, then installs and starts the app as usual.
- Step 2: the bundle belongs to root (copied with sudo) and verifies with `codesign --verify --deep "<bundle>"`; `<cli>`,
  the status lines and the app's process belong to the user; no quarantine mark.
- Step 3: `No administrator rights, so nothing was changed in /Applications.`, exit code 1; `<bundle>` is still the one
  from step 1 (the running app was asked to quit before the prompt: start it again with `open`).
- Step 4 prints `Removing the app from /Applications needs administrator rights: …`, then removes the bundle as in
  INS-18.

### INS-33 · Updating from 0.7.0's copy in ~/Applications
`P2` · `system`

**Needs:** 0.7.0 installed with `--autostart` (its bundle in `~/Applications`, its LaunchAgent pointing there) and
running; this version's archive unpacked.

1. Run this version's `install.sh` (without `--autostart`).
2. `ls ~/Applications`; `cat ~/Library/LaunchAgents/app.agentstray.tray.plist`; `pgrep -l agents-tray`

**Expect:**
- The running 0.7.0 app quits; the script prints `Removed the older copy <home>/Applications/Agents Tray.app` and
  `Autostart: …` (the login item is written again although `--autostart` was not given).
- `~/Applications` no longer holds `Agents Tray.app`; the LaunchAgent's `ProgramArguments` now name
  `/Applications/Agents Tray.app`.
- One app runs, from `/Applications`; one menu-bar icon; `config.json` and `accounts.json` are unchanged.

### INS-34 · The installer refuses to run as root
`P3` · `safe`

1. `sudo bash agents-tray-<version>-macos-arm64/install.sh; echo $?` (the person enters the password).

**Expect:**
- `Run this script as yourself, not with sudo: it asks for administrator rights only for /Applications.` on stderr,
  exit code 1; nothing was installed, stopped or written into root's home.
