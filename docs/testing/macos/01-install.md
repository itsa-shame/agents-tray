# Install, update, uninstall, start switches

The release archive (only `Agents Toolkit.app`, its helper inside), what the app sets up itself at start (the helper in
`<data>/bin`, the status lines), updating by replacing the app, uninstalling by hand; the source installer
`scripts/install-macos.sh` with `scripts/deploy-macos.sh` (`/Applications`, sudo, the local signing identity, the
Terminal question at install time, `--uninstall`); the single instance and the app's own switches (`--show`,
`--exit`, `--screenshots`, `--render-icons`). The status-line commands themselves are checked in
[09-cli.md](09-cli.md); the menu-bar icon in [02-tray.md](02-tray.md).

Most cases change the installed app or the agents' settings (`system`): run them on a test Mac, or with the person's
OK, after the backup in the [Preparation](README.md#preparation).

`deploy-macos.sh` installs any folder holding `Agents Toolkit.app`: `scripts/install-macos.sh` builds one from the clone,
and the cases below pass the unpacked archive's folder with `--source` instead, which tests the same script without a
build. Run from Terminal on the Mac (not over SSH), it signs the app with a local code-signing identity, "Agents Toolkit
Local Signing", created once in the login keychain (INS-36), and has macOS ask right away whether Agents Toolkit may
control Terminal (INS-35). Over SSH it asks nothing and signs ad hoc unless the identity already exists.

## The archive and the app's own setup

### INS-01 · The archive matches its .sha256 and holds only the app
`P2` · `safe`

**Needs:** `<archive>` and `<archive>.sha256` downloaded from the release into an empty folder.

1. `shasum -a 256 -c agents-toolkit-<version>-macos-arm64.tar.gz.sha256`
2. `tar -xzf agents-toolkit-<version>-macos-arm64.tar.gz`; `ls -A`
3. `ls -l "Agents Toolkit.app/Contents/Helpers"`; `codesign --verify --deep --strict "Agents Toolkit.app" && echo verified`

**Expect:**
- Step 1 prints `agents-toolkit-<version>-macos-arm64.tar.gz: OK`.
- Step 2 lists the archive, its `.sha256` and `Agents Toolkit.app`, nothing else: no `install.sh`, no `agents-toolkit-cli`
  beside the app.
- Step 3: `agents-toolkit-cli`, executable (`-rwxr-xr-x`); `verified`.

### INS-02 · A fresh install from the archive
`P1` · `system`

**Needs:** the app not installed (`<bundle>` absent, no 0.7.0 copy in `~/Applications`), no `<cli>`; Claude Code
installed; INS-01 done in a folder of the user's.

1. `mv "Agents Toolkit.app" /Applications/` (or drag it there in Finder).
2. Open it: Spotlight "Agents Toolkit", or `open "<bundle>"`. Wait 5 s.
3. `grep -E 'started on|helper:' "<data>/logs"/app-*.log`

**Expect:**
- No password prompt, no Terminal window, no question from the app.
- The robot head appears in the menu bar; no Dock icon appears (`lsappinfo info -only ApplicationType "Agents Toolkit"`
  says `UIElement`).
- `app-*.log`: `started on MacOS`, `helper: installed <cli>` and `helper: status line set in
  <home>/.claude/settings.json` (Claude Code's settings file is created when there is none).

### INS-03 · What the app leaves on disk
`P2` · `safe`

**Needs:** INS-02 done.

1. `ls -ld "<bundle>"`; `ls -l "<cli>"`; `cmp "<bundle>/Contents/Helpers/agents-toolkit-cli" "<cli>" && echo same`
2. `xattr -l "<cli>"`; `stat -f '%Sm' "<bundle>/Contents/Helpers/agents-toolkit-cli" "<cli>"`
3. `/usr/libexec/PlistBuddy -c 'Print :LSUIElement' "<bundle>/Contents/Info.plist"`;
   `codesign --verify --deep --strict "<bundle>" && echo verified`
4. `"<cli>" versions | head -3`
5. `ls -A "<data>/bin"`; `ls -l "<data>/settings.db"`

**Expect:**
- `<bundle>` is in `/Applications` and belongs to the user. `<cli>` is `-rwxr-xr-x`, belongs to the user and is the
  bundled file byte for byte (`same`). Nothing is left in `~/Applications`.
- Step 5: `<data>/bin` holds `agents-toolkit-cli` only (one file; it carries the native SQLite library inside, no library
  beside it); `<data>/settings.db` exists from the first start (empty tables, no `general_settings` row until a
  setting changes: `sqlite3 "<data>/settings.db" "select count(*) from general_settings"` prints `0`).
- Step 2: no `com.apple.quarantine` on `<cli>`; both files show the same modification time.
- Step 3 prints `true` and `verified` (the app's start changed nothing inside the bundle).
- Step 4 runs without a Gatekeeper prompt and prints the agents' installs.

### INS-04 · Claude Code's status line is set, with a backup
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` exists without a `statusLine` key (Claude Code's native installer writes
none: make one with the README's recipe; INS-02 covers the missing file); the app quit; no `<cli>` (`rm -f "<cli>"`).

1. Open the app; wait 5 s.
2. Open `<home>/.claude/settings.json`.

**Expect:**
- `"statusLine": { "type": "command", "command": "\"/Users/<user>/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli\" statusline" }`:
  the path in double quotes, since it holds a space.
- Every other key is unchanged; a `settings.json.bak-agents-toolkit-<yyyyMMdd-HHmmss>` file holds the old content.

### INS-05 · The Antigravity status line is set only when agy is installed
`P2` · `system`

**Needs:** two runs: one with the Antigravity CLI installed (`<home>/.gemini/antigravity-cli` exists, or `agy` in one
of the places the app looks: `<home>/.local/bin`, Homebrew, PATH), one on a home without any of them. For the second, a
scratch home keeps the real install alone: `s=~/agents-toolkit-test/scratch-home; mkdir -p "$s"`; the real app quit.

1. With agy installed: quit the app, `rm -f "<cli>"`, open the app; open `<home>/.gemini/antigravity-cli/settings.json`.
2. Without agy: `HOME="$s" PATH=/usr/bin:/bin:/usr/sbin:/sbin "<app>" &`; wait 5 s; `ls -A "$s"`;
   `grep helper: "$s/Library/Application Support/AgentsToolkit/logs"/app-*.log`; then `HOME="$s" "<app>" --exit`. Remove
   `$s` afterwards.

**Expect:**
- Step 1: `statusLine` is `{ "type": "command", "command": "'/Users/<user>/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli' statusline --agent antigravity", "stack_with_default": true }`
  (single quotes: agy runs it through `sh -c`); a backup exists when the file existed before.
- Step 2: `$s` gets `.claude` and `Library`, no `.gemini`; `app-*.log` names only Claude Code's settings file.

### INS-06 · Another status line is left alone
`P2` · `system`

**Needs:** `<home>/.claude/settings.json` with `"statusLine": { "type": "command", "command": "my-own-statusline" }`;
the app quit; `rm -f "<cli>"`.

1. Open the app; wait 5 s; `grep -h helper: "<data>/logs"/app-*.log | tail -3`

**Expect:**
- `helper: installed <cli>`, then `helper: <home>/.claude/settings.json has another status line; left it unchanged`;
  the app runs as usual.
- `statusLine` still runs `my-own-statusline`; no backup was written for this start.

### INS-07 · A start with a current helper changes nothing
`P2` · `system`

**Needs:** INS-02 done; note `ls -i "<cli>"` and the list of `settings.json.bak-agents-toolkit-*` files.

1. Quit the app (its menu › Exit); open it again; wait 5 s.

**Expect:**
- `ls -i "<cli>"` shows the same inode; no new `helper:` line in `app-*.log`; no new backup.

### INS-38 · A removed status line comes back only with the next copy of the helper
`P2` · `system`

**Needs:** INS-02 done.

1. `"<cli>" uninstall-statusline`; quit the app and open it again.
2. Check `<home>/.claude/settings.json`.
3. Quit the app; `rm "<cli>"`; open the app; check the file again.

**Expect:**
- Step 2: no `statusLine` (a start with a current helper leaves the settings alone).
- Step 3: the helper is installed again and the status line is back, with a new backup.

### INS-39 · A helper that cannot be written does not stop the app
`P3` · `system`

**Needs:** INS-02 done; no agent running.

1. Quit the app; `rm "<cli>"`; `chmod a-w "<data>/bin"`; open the app.
2. On the card: **New agent**.
3. Quit the app; `chmod u+w "<data>/bin"`; open the app.

**Expect:**
- Step 1: the app starts with its icon; `app-*.log` has `helper: could not install <cli>` with the reason (the
  exception's lines follow); no status line was written.
- Step 2 reports the missing helper with its path (CARD-24), no crash.
- Step 3: `helper: installed <cli>` and the status line as in INS-02.

### INS-12 · A browser download: Gatekeeper's first open, then a clean helper
`P2` · `system`

**Needs:** the archive downloaded with a browser (quarantined: `xattr -l <archive>` shows `com.apple.quarantine`), or
marked so with the README's recipe; the app not installed; no `<cli>`.

1. Unpack it (Finder or `tar`: both pass the mark on to the bundle's files); move the app into `/Applications`
   (Finder, or `mv`: see the last point); `xattr -l "<bundle>" | grep quarantine`.
2. Open it from Finder by double click.
3. System Settings → Privacy & Security → **Open Anyway** for Agents Toolkit; confirm.
4. `xattr -l "<cli>"`; start an agent from the card (**New agent**).

**Expect:**
- Step 1 shows the mark; step 2 is refused ("Apple could not verify “Agents Toolkit”…" or "cannot be opened"), and nothing
  is installed yet.
- After step 3 the app starts and installs its helper (`helper: installed` in `app-*.log`).
- Step 4: no `com.apple.quarantine` on `<cli>` (macOS adds `com.apple.provenance` to what an app from a quarantined
  download writes; Gatekeeper asks nothing about it); the agent's terminal starts it without any Gatekeeper prompt.
- The same with `xattr -dr com.apple.quarantine "<bundle>"` before the first open instead of step 3: it opens at once.
- Moved with `mv` in Terminal, the approved app runs from a temporary copy (`ps -o command= -p "$(pgrep -x agents-toolkit)"`
  shows `…/AppTranslocation/…/Agents Toolkit.app`) and still installs the helper; moved in Finder, it runs from `<bundle>`.
  The process stays stopped (no `app-*.log` line) while the refusal of step 2 is on screen.

### INS-14 · Updating by replacing the app
`P1` · `system`

**Needs:** an older version installed and running (or the same version for a same-version check) that already uses the
settings database (for the 0.8.0 JSON files see INS-30); some settings in it (change one first, for example Settings →
Tiles → **Icons** → **OK**) and a changed subscription (rename one in the settings), so `general_settings` and `accounts`
have rows. The newer archive unpacked.

1. `sqlite3 "<data>/settings.db" "select * from general_settings; select account_id, name from accounts"` and keep
   the output; note `ls -i "<cli>"`.
2. Quit the app (its menu › Exit) and copy `<data>/settings.db` aside (the quit folds `-wal` into it); move the
   new `Agents Toolkit.app` into `/Applications` (Finder: **Replace**; or `rm -rf "<bundle>"` and `mv`); open it.

**Expect:**
- One menu-bar icon, one `agents-toolkit` process.
- `/usr/libexec/PlistBuddy -c 'Print :CFBundleShortVersionString' "<bundle>/Contents/Info.plist"` is the new version.
- `app-*.log`: `helper: installed <cli>` and the status-line lines; `ls -i "<cli>"` shows a new inode; `cmp` with the
  new bundle's helper says the same.
- The settings and subscriptions are unchanged: the same `sqlite3` query prints the same output.
- An archive app is signed ad hoc: the first **New agent** after the update may bring macOS's Terminal question back
  (INS-35); answer Allow.

### INS-15 · Updating while an agent started from the tray runs
`P2` · `system` `agent`

**Needs:** **Terminal control** (README); Claude signed in and past its first-run screens in Terminal (on a Mac where
it never ran there: theme, security notes, an offer to change Terminal's Option-as-Meta setting, which Esc declines,
folder trust); a Claude session started from the tray in `<work>/site-a` and still open; a newer (or the same,
rebuilt) archive unpacked.

1. Quit the app; replace the bundle as in INS-14; open it.
2. In the running session, send a one-word prompt.
3. Start another agent from the tray (menu or card).

**Expect:**
- The helper is replaced by rename (`ls -i "<cli>"` shows a new inode; the running session keeps the old file), with no
  error in `app-*.log`.
- The running session keeps working; its reply writes a new record into `<data>/status/`.
- The new agent starts normally with the new helper.

### INS-30 · Upgrading from 0.8.0: the JSON files move into the database
`P1` · `system`

**Needs:** 0.8.0 installed and used: `<data>/config.json` with some settings (language Русский, **Icons** view, a pinned
default folder, a hidden tile with a colour, a pinned session) and `<data>/accounts.json` (a renamed subscription or a
second one); no `<data>/settings.db` yet (0.8.0 never made one; otherwise rename it away); the new archive unpacked.
Note the pinned folder, the tile id and the subscription names.

1. Quit 0.8.0. Copy `config.json` and `accounts.json` aside. Replace the bundle as in INS-14; open the new app. Wait 10 s.
2. `ls -A "<data>"`; `grep 'settings:' "<data>"/logs/app-*.log`
3. `sqlite3 "<data>/settings.db" "select language, terminal, default_agent, pinned_folder, subscription_view from
   general_settings; select * from tile_looks; select account_id, name, is_main from accounts; select * from
   history_folders; select session_id, title from pinned_sessions"`
4. Open the card and the settings.
5. Quit the app. Put a `config.json` that differs (copy the saved one, change `"language"`) into `<data>`; start the app.
6. Quit the app. To go back to 0.8.0: rename `config.json.imported` and `accounts.json.imported` back to `config.json` and
   `accounts.json` (replace the file of step 5), put 0.8.0's bundle back, open it.

**Expect:**
- Step 2: `config.json.imported` and `accounts.json.imported` exist (renamed, content as copied in step 1; `accounts.json`
  only if there was one), the originals are gone, `settings.db` is there. `app-*.log` has
  `settings: imported config.json into the database` and `settings: imported accounts.json into the database`.
- Step 3: the rows hold the values noted before (`language` `ru`, `subscription_view` `icons`, `pinned_folder`, the
  tile's `hidden` and `color`, the subscriptions with their names (a Claude setup-token entry is a folder subscription
  now, its token not kept: `accounts.json.imported` has no `protectedToken` either), the pinned session).
- Step 4: the card and the settings show the same state as under 0.8.0, no alert.
- Step 5: the new `config.json` is not imported while the database has settings: it stays where it is, unrenamed, and
  the language stays as in the database.
- Step 6: 0.8.0 starts with its old settings and subscriptions.

### INS-42 · Uninstall by hand
`P2` · `system`

**Needs:** the app installed from the archive; status lines set for Claude Code and Antigravity; no agent running.

1. Run, from the README's Uninstall section:

   ```bash
   "<cli>" uninstall-statusline
   "<cli>" uninstall-statusline --agent antigravity
   "<app>" --exit
   rm -rf "/Applications/Agents Toolkit.app"          # sudo rm -rf when the bundle is not yours
   rm -rf "$HOME/Applications/Agents Toolkit.app"     # where 0.7.0 put it
   rm -f "<cli>"
   ```

**Expect:**
- The first two print `Status line removed from …`; each file gets a backup and has no `statusLine` any more.
- `--exit` removes the menu-bar icon; no `agents-toolkit` process is left.
- `<data>` stays with `settings.db` (settings and subscriptions) and the logs (its `bin/` is now empty); delete it
  by hand only when wanted.

## The source installer (`deploy-macos.sh`)

### INS-21 · The source installer
`P3` · `system`

**Needs:** a clone, the .NET 10 SDK and Swift 6 (Xcode 16 or later, or its Command Line Tools).

1. `bash scripts/install-macos.sh`
2. `ls "<bundle>/Contents/Helpers"`; `grep -h helper: "<data>/logs"/app-*.log | tail -3`

**Expect:**
- It builds the app, installs `<bundle>` (the backend and the helper inside, the bundle verifies with `codesign --verify --deep
  --strict`), asks about Terminal (INS-35) and starts the app; the temporary build folder is gone afterwards.
- Its last lines say that the app copies its helper to `<cli>` and sets the status lines up when it starts.
- Step 2: `agents-toolkit-cli`; the started app installed it: `helper: installed <cli>`.

### INS-40 · A fresh install with deploy-macos.sh
`P1` · `system`

**Needs:** the app not installed; `<clone>` (any checkout of this version); INS-01 done in `<folder>`.

1. `bash <clone>/scripts/deploy-macos.sh --source <folder>`

**Expect:**
- It prints `Signed with "Agents Toolkit Local Signing".` (or the ad hoc warning), `Installed Agents Toolkit:
  /Applications/Agents Toolkit.app`, `When it starts, the app copies its helper … to <cli> and sets the status lines up.`,
  `Started. It lives in the menu bar …` and `To open it later: …`, and ends without an error (exit code 0).
- No line starts with terminal escape sequences: run it as `script -q <log> bash …/deploy-macos.sh …` and `cat -v
  <log>` shows no `^[[?1h^[=`.
- The app starts by itself and installs `<cli>` and the status lines (`app-*.log`, as in INS-02).
- No password prompt on an account that can write `/Applications`.

### INS-09 · --no-start installs without starting
`P2` · `system`

1. Quit the app; `rm -f "<cli>"`; `bash <clone>/scripts/deploy-macos.sh --source <folder> --no-start`

**Expect:**
- The script prints `Not started (--no-start).`; no `agents-toolkit` process runs afterwards (`pgrep -l agents-toolkit`
  prints nothing); no menu-bar icon; no `<cli>` yet.
- `open "<bundle>"` afterwards starts it, and it installs `<cli>`.

### INS-10 · --autostart starts the app at login
`P2` · `system`

**Needs:** no `~/Library/LaunchAgents/app.agentstoolkit.tray.plist`; a test Mac for step 3 (logging out ends everything
the person has open).

1. `bash <clone>/scripts/deploy-macos.sh --source <folder> --autostart`
2. `cat ~/Library/LaunchAgents/app.agentstoolkit.tray.plist`
3. Log out and log in again.

**Expect:**
- The script prints `Autostart: <home>/Library/LaunchAgents/app.agentstoolkit.tray.plist`.
- The plist has `Label` `app.agentstoolkit.tray`, `ProgramArguments` `/usr/bin/open -a /Applications/Agents Toolkit.app` and
  `RunAtLoad` true.
- After logging in, the menu-bar icon appears without starting the app by hand.

### INS-18 · Uninstall with deploy-macos.sh
`P2` · `system`

**Needs:** the app installed with `--autostart`; status lines set for Claude Code and Antigravity; no agent running.

1. `bash <clone>/scripts/deploy-macos.sh --uninstall`
2. Check `<home>/.claude/settings.json`, `<home>/.gemini/antigravity-cli/settings.json`, `<bundle>`, `<cli>`,
   `~/Library/LaunchAgents/app.agentstoolkit.tray.plist` and `<data>`.

**Expect:**
- The app quits (icon gone, no `agents-toolkit` process). The script prints `Status line removed from …` for both files,
  `Removed /Applications/Agents Toolkit.app` and `Agents Toolkit is uninstalled. Its settings and logs stay in <data>; …`.
- Neither `settings.json` has a `statusLine` any more; each got a `settings.json.bak-agents-toolkit-*` backup.
- `<bundle>`, `<cli>` and the LaunchAgent are gone; `<data>` is still there with `settings.db`
  unchanged (`shasum -a 256` before and after, the app quit).
- No password prompt (the bundle was the user's; a root-owned one: INS-32).
- The same works for an app installed from the archive (moved into `/Applications` by hand).

### INS-22 · A missing source or an unknown option is refused
`P3` · `safe`

1. `bash <clone>/scripts/deploy-macos.sh; echo $?`
2. `bash <clone>/scripts/deploy-macos.sh --source <folder> --autostrat; echo $?`
3. `bash <clone>/scripts/deploy-macos.sh --source <folder> --no-statusline; echo $?`

**Expect:**
- Step 1: `Which build to install: --source <folder with "Agents Toolkit.app"> …` on stderr, exit code 2.
- Steps 2 and 3: `Unknown option: …` on stderr, exit code 2 (the app sets the status lines up itself, so the option is
  gone).
- Nothing was installed or stopped.

### INS-35 · macOS asks about Terminal right after a source install
`P1` · `system`

**Needs:** Terminal open (the installer runs in it); the Automation grant forgotten: `tccutil reset AppleEvents
app.agentstoolkit.tray`; the person at the Mac to answer the dialog.

1. In Terminal: `bash <clone>/scripts/deploy-macos.sh --source <folder>`.
2. It prints `Checking whether Agents Toolkit may control Terminal … If macOS asks, answer Allow (OK).`; when the dialog
   appears, the person answers **Allow** (OK).
3. Read the installer's output and `<data>/logs/app-*.log`.
4. Start an agent from the card (**New agent**).

**Expect:**
- The dialog names **Agents Toolkit** (not Terminal) and its text says the app opens Terminal to start agents and brings a
  session's tab to the front.
- The installer prints `Terminal: allowed` (and an iTerm2 line only if iTerm2 is installed), then starts the app; no
  Terminal window was opened by the question.
- `app-*.log` has the answer of the `--request-automation` run (`automation: Terminal (com.apple.Terminal): granted,
  asked, …`), and no `helper:` line from that run (only the started app installs the helper).
- Step 4 opens the agent's Terminal window at once, without another question.
- Answering **Don't Allow** instead (on a second try after `tccutil reset`) still completes the install and prints the
  refusal (`Terminal: not allowed; to allow it later: System Settings > …`); the first New agent then shows "Agents
  Tray may not control Terminal" with where to allow it, not a hang (`app-*.log`: `osascript ended with 1: … (-1743)`).
- Leaving a question unanswered at the first New agent (after `tccutil reset`, an app installed from the archive)
  ends, after about 2 minutes, in "Agents Toolkit may not control Terminal" or "No answer to macOS's question".

### INS-36 · The local signing identity keeps the Terminal grant across updates
`P1` · `system`

**Needs:** Terminal open; no identity yet (`security find-identity -v -p codesigning` does not list "Agents Toolkit Local
Signing"); the person at the Mac (screen unlocked) for the trust dialog.

1. Run `deploy-macos.sh --source <folder>`; confirm the trust dialog with your password.
2. `security find-identity -v -p codesigning`; `codesign -d -r- "<bundle>"`;
   `codesign -dvv "<bundle>/Contents/Helpers/agents-toolkit-cli" 2>&1 | grep Authority`.
3. Answer the Terminal question with **Allow** (INS-35). Run the same command again (an update).
4. `codesign -d -r- "<bundle>"` again; start an agent from the card.

**Expect:**
- Step 1 prints `Creating the code-signing identity…` and `Signed with "Agents Toolkit Local Signing".`; it asks for no
  keychain password in the terminal, prints no `SecItemCopyMatching` error, and codesign asks nothing.
- Step 2: the identity is listed as valid; the designated requirement reads `identifier "app.agentstoolkit.tray" and
  certificate leaf = H"…"` (no cdhash); the helper inside is signed by `Authority=Agents Toolkit Local Signing` too.
- Step 3's second install creates no new identity, asks for no password, prints `Terminal: already allowed`; the
  started app copies the re-signed helper (`helper: installed`).
- Step 4: the same requirement as in step 2; the agent starts without a new Terminal question.

### INS-37 · Ad hoc signing and removing the identity
`P2` · `system`

**Needs:** INS-36 done.

1. Run `deploy-macos.sh --source <folder> --ad-hoc`; `codesign -dvv "<bundle>" 2>&1 | grep -E 'Signature|Authority'`.
2. Run `deploy-macos.sh --uninstall --remove-signing-identity`; `security find-identity -v -p codesigning`.
3. Run `deploy-macos.sh --uninstall` on a fresh install (without the option).

**Expect:**
- Step 1: `Signature=adhoc`, no `Authority=` line; the install otherwise completes.
- Step 2: the app is removed and "Agents Toolkit Local Signing" is no longer listed.
- Step 3 keeps the identity and prints how to remove it (`security delete-identity …` or `--remove-signing-identity`).

### INS-31 · --apps puts the app into another folder
`P3` · `system`

Run it with a scratch `HOME` too: the login item belongs to the home, and `--uninstall` removes it.

**Needs:** `s=~/agents-toolkit-test/scratch-home; mkdir -p "$s"`; the real install as it is (note `ls -l "<cli>"` and
the `shasum` of both real `settings.json` files).

1. `HOME="$s" bash <clone>/scripts/deploy-macos.sh --source <folder> --apps "$s/Applications" --no-start`
2. `ls "$s/Applications"`; `ls -ld "<bundle>"`
3. `HOME="$s" bash <clone>/scripts/deploy-macos.sh --uninstall --apps "$s/Applications"`

**Expect:**
- Step 1 prints `Installed Agents Toolkit: <s>/Applications/Agents Toolkit.app` and `Not started (--no-start).`; no password
  prompt; the running app (if any) keeps running.
- Step 2: the bundle is inside `$s`; the real `<bundle>`, `<cli>` and both real `settings.json` files are unchanged.
- Step 3 prints `Removed <s>/Applications/Agents Toolkit.app`; `$s/Applications` no longer holds the app; the real install
  is untouched. Remove `$s` afterwards.

### INS-32 · /Applications not writable: sudo for the bundle only
`P3` · `system`

**Needs:** a test Mac; the app installed; its bundle made root's: `sudo chown -R root:wheel "<bundle>"` (the person
enters the password). The person enters every password in this case.

1. Run `deploy-macos.sh --source <folder>`; when it asks, let the person enter the password.
2. `ls -ld "<bundle>"`; `ls -l "<cli>"`; `ps -o user= -p "$(pgrep -x agents-toolkit)"`; `xattr -lr "<bundle>" | grep quarantine`
3. `sudo -k` (sudo remembers a password for a few minutes); run the installer again and give a wrong password three
   times.
4. `sudo -k`; `bash <clone>/scripts/deploy-macos.sh --uninstall` (the person enters the password).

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
running; this version's archive unpacked in `<folder>`.

1. Run `deploy-macos.sh --source <folder>` (without `--autostart`).
2. `ls ~/Applications`; `cat ~/Library/LaunchAgents/app.agentstoolkit.tray.plist`; `pgrep -l agents-toolkit`

**Expect:**
- The running 0.7.0 app quits; the script prints `Removed the older copy <home>/Applications/Agents Toolkit.app` and
  `Autostart: …` (the login item is written again although `--autostart` was not given).
- `~/Applications` no longer holds `Agents Toolkit.app`; the LaunchAgent's `ProgramArguments` now name
  `/Applications/Agents Toolkit.app`.
- One app runs, from `/Applications`; one menu-bar icon; `settings.db` is unchanged (the settings and subscriptions are as before).

### INS-34 · The installer refuses to run as root
`P3` · `safe`

1. `sudo bash <clone>/scripts/deploy-macos.sh --source <folder>; echo $?` (the person enters the password).

**Expect:**
- `Run this script as yourself, not with sudo: it asks for administrator rights only for /Applications.` on stderr,
  exit code 1; nothing was installed, stopped or written into root's home.

## The single instance and the switches

### INS-23 · A second start opens the running app's card
`P1` · `safe`

**Needs:** the app running, the card closed.

1. `"<app>" &` (start the executable itself; `open` would only activate the running app).

**Expect:**
- The running app's card opens under its menu-bar icon; no second icon; `pgrep -l agents-toolkit` lists one process after
  a moment.

### INS-24 · --show opens the card
`P2` · `safe`

1. With the app running and the card closed: `"<app>" --show`
2. Quit the app; `"<app>" --show &`

**Expect:**
- Step 1: the card opens.
- Step 2: the app starts and opens its card right away, once the first scan is in (`app-*.log`:
  `card: shown at …, visible True`).

### INS-25 · --exit quits the running app
`P2` · `safe`

1. With the app running: `"<app>" --exit`
2. Run it again with nothing running.

**Expect:**
- Step 1: the menu-bar icon goes away; no `agents-toolkit` process remains; `app-*.log` ends with `exit`. Agents started
  from the tray keep running.
- Step 2: returns at once; no app starts.

### INS-26 · --render-icons writes every icon state
`P3` · `safe`

1. `"<app>" --render-icons ~/agents-toolkit-test/icons`

**Expect:**
- `~/agents-toolkit-test/icons/tray-icons.png`: seven columns (no sessions; 3 idle; 3 with 1 working at three moments of
  the rolling eyes; 12 with one that works and one that waits, a yellow lamp; a finished turn, a green lamp) at one, two
  and three times the menu bar's size, light panel above, dark below.
- The process ends by itself; a running app keeps its icon; no `helper:` line in `app-*.log` from it.

### INS-27 · --screenshots renders the README images from made-up data
`P3` · `safe`

1. `"<app>" --screenshots ~/agents-toolkit-test/shots` (the card shows on screen while it captures).

**Expect:**
- The folder gets `tray-icons.png`, `card-dark.png`, `card-light.png`, `card-tip-*.png`, `card-antigravity-*.png`,
  `history-*.png` (the history window), `settings-*.png`, `add-subscription-*.png` and `card-ru.png`, or, if
  the capture fails, `app-*.log` says `screenshots failed` with the reason (record it).
- The images show made-up data only; the process quits by itself; `<data>/settings.db` is unchanged (`shasum -a 256` before and after); it installs no
  helper and writes no status line.
- The card images show it as it opens from the menu bar: the gear at the top, **New agent** at the bottom (CARD-38).

### INS-28 · The startup log names the OS and every agent install
`P2` · `safe`

1. Start the app; wait 10 s; open the newest `<data>/logs/app-*.log` (`ls -t "<data>/logs"/app-*.log | head -1`).

**Expect:**
- A line `started on MacOS`.
- Three lines `versions: claude: …`, `versions: codex: …`, `versions: antigravity: …`, each `not installed` or
  `<Method> <version> <path>` per install, separated by `; ` (Homebrew installs show as `Homebrew`).
