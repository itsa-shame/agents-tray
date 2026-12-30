# Remote agents

Agents on a Debian or Ubuntu server (docs/remote-agents/PLAN.md; the screens in docs/remote-agents/ui.md): Settings ›
Machines, Add machine, the server's subscriptions and agents' CLIs, a server's tiles and sessions on the card, folder
mappings (the review, the first copy, conflicts), connection states, update, clean and remove.

Add machine, Clean and the folder review open in windows of their own (`add-machine`, `clean-machine`,
`folder-review`), centred on the screen, with a normal macOS title bar that has only the close button; Esc, Cmd+W or
the close button closes them, except Add machine while a setup runs: Esc does nothing then, and the close button closes
the window while the run goes on in the backend. Questions (Remove, Stop keeping in step, Stop session) are the system's
alerts; the folder pickers and the key-file picker are the system's open panel. The Machines page's tables have the
toolbar "+ − ✎" above them, as Subscriptions has (SUB-33).

**Needs** of every case here, unless it says otherwise:

- **server**: a Debian 12+ or Ubuntu 22.04+ machine with systemd reachable from this Mac over SSH as `<server>`
  (an address), port 22, with a login `<login>` that may use `sudo` and its password `<password>` (a throwaway login
  made for the run: `sudo useradd -m -s /bin/bash -G sudo <login>` and a random password; removed after the run).
  The server must not carry another tray's server part (no account `agents-toolkit`). Note its state first (accounts,
  `dpkg -l | wc -l`, `/etc/sudoers.d`, `/usr/local/lib`): REM-23 compares.
- **set-up server**: the server set up by REM-07 and connected (Settings › Machines says **connected**).
- **repo**: `<work>/remote-repo`, a small git repository with a `.gitignore` (`bin/`, `.env`), a `bin/app.dll`, a `.env`
  and a few text files, committed and checked out with CRLF endings. macOS's git converts nothing by default, and the
  review counts only files git stores with LF and has with CRLF in the tree (`git ls-files --eol`: `i/lf w/crlf`, what
  Git for Windows' `core.autocrlf=true` makes), so the repository gets its own `core.autocrlf=true` and is checked out
  again:

  ```bash
  r=~/agents-toolkit-test/remote-repo; mkdir -p "$r/bin" && cd "$r" && git init -q -b main
  git config user.name Tester; git config user.email tester@example.com
  printf 'bin/\n.env\n' > .gitignore; printf 'TOKEN=test\n' > .env; head -c 4096 /dev/urandom > bin/app.dll
  printf '# remote-repo\n' > README.md; printf 'one\ntwo\n' > notes.txt; printf 'base\n' > conflict.txt
  git add -A && git commit -qm 'First commit'
  git config core.autocrlf true && git rm -r -q --cached . && git reset -q --hard
  git ls-files --eol; git status --short
  ```

  `git ls-files --eol` lists the four text files as `i/lf w/crlf`; `git status --short` prints nothing.
- Launches on a server open the subscription's launch method's terminal (Terminal.app unless Settings › Launch › Method
  says otherwise), sign-ins and CLI switches Terminal.app, each running `ssh -t` to the server; they need the README's
  **Terminal control**. With a sandboxed test build (the e2e harness's macOS sandbox: its own home, data folder and
  keys) keep **Terminal** as the method.

Effects: `system` here also means the server (packages, the `agents-toolkit` account); `net`: the server downloads the
agents' installers and packages, and this Mac downloads Mutagen (about 100 MB) on the first mapping.

**Automated** in the end-to-end harness (`e2e/specs/12-remote-agents/`, tags `@REM-NN`; docs/testing/harness/remote.md):
the cases against the sandbox's fake server and its stand-ins (ssh, tmux, Mutagen). On macOS this build's real
server-mode backend serves the fake server, so the sign-in command, the server's installs and Freeze run here too
(Windows skips them). What stays for a person is what only a real server, a real terminal or the eye shows.

| Case | e2e (spec) | Left to a person or a real server |
|---|---|---|
| REM-01 | ✅ `machines-page` | — |
| REM-02 | ✅ `add-machine` | the dots of the password box (seen) |
| REM-03 | ✅ `add-machine` (main path) | comparing with `ssh-keygen -lf` on a real server |
| REM-04 | ✅ `add-machine` (main path) | — |
| REM-05 | ✅ `add-machine` (main path), `add-machine-refusals` | a real server's system and free space |
| REM-06 | ✅ `add-machine-refusals`: a wrong password, and each typed refusal (unreachable, no sudo, a login sudo refuses, an unsupported system) | — |
| REM-07 | ✅ `add-machine` (main path) | apt's and the installers' real output, minutes of a real setup |
| REM-08 | ✅ `add-machine-existing` | a step that goes on on a real server after Cancel |
| REM-09 | ✅ `add-machine-existing` | — |
| REM-10 | ✅ `add-machine-existing`, `clean` | — |
| REM-11 | ✅ `add-machine` (main path), `add-machine-refusals` (the wrong password too) | memory of the running processes |
| REM-12 | ✅ `server-settings`: the Machine select, the server's agents and note; "+" for an agent the server has not signed in runs its sign-in there through `ssh -t` | a person's sign-in |
| REM-13 | ✅ `server-settings`: the Machine select and label, the server's installs with their versions, Freeze written there | a switch's download on a real server |
| REM-14 | ✅ `card` | the mark as drawn |
| REM-15 | ✅ `card` | a real agent's screen in Terminal.app |
| REM-16 | ✅ `card` | the agent's screen in the attached terminal |
| REM-17 | ✅ `card` (Open folder: the folder it opens, not Finder itself) | Finder opening |
| REM-18 | ✅ `folders`: six conflicts, each shape kept each way, a diverged branch, the card's mark and Resolve | Mutagen's agent on a real server |
| REM-19 | ✅ `folders`, `card` | — |
| REM-20 | ✅ `machines-page` (the server cut, not sshd stopped) | sshd stopped on a real server |
| REM-21 | ✅ `machines-page` | an older release's real server part |
| REM-22 | ✅ `machines-page` | — |
| REM-23 | ✅ `clean` | the real server's snapshot (accounts, packages, sudoers.d) |
| REM-24 | ✅ `machines-page` | — |
| REM-25 | ✅ `language` (Russian on the main path) | the dark and light appearances, text cut or overlapping |
| REM-26 | ✅ `add-subscription`: the server's row, the install path, Claude's folder form there and the subscription added there | a person's own sign-in on the server |
| REM-27 | ✅ `add-subscription` | a real server's setup through the window |
| REM-29 | ✅ `folders` (REM-18's test): the row's and the details' time and side after edits both ways, the history's side after a branch kept | each side told apart on a real server, the marks after a restart |
| REM-30 | ✅ `folders` (REM-18's test): the version, the daemon, the folder's session | a real Mutagen; the page without a mapping |

## Settings › Machines

### REM-01 · The page with this computer only
`P1` · `safe`

1. Open the settings, **Machines**.

**Expect:**
- The page sits after **Agents** in the tree; its help says agents run here or on a Debian or Ubuntu server.
- Above the table the toolbar "+ − ✎"; the table (Name · Address · State) lists one row, **This computer (<host>)**
  (`<host>`: the Mac's local host name, `hostname -s`), address empty, state `—`, selected; under it the help says
  where this computer's subscriptions and CLIs are.
- **+** is enabled; **−** and **✎** are disabled.
- Searching the settings for `ssh` or `сервер` keeps the Machines page.
- Settings › Agents › Subscriptions and Installations show no **Machine:** select.

### REM-02 · The server step checks its fields
`P2` · `safe`

1. On the page click **+**: the **Add machine** window opens, centred, on **Server**.
2. Leave Address empty, click **Next**. Type `-oProxyCommand=x`, **Next**. Type `<server>`, Port `70000`, **Next**.
   Port `22`, Login empty, **Next**. Login `<login>`, choose **Key file**, **Next**. Click **Browse…**, then **Cancel**
   in the panel.
3. Choose **Password** again.

**Expect:**
- The header reads `1 Server  2 Host key  3 Access  4 Check  5 Install`, **Server** strong.
- Each Next stays on Server with, in red: **Enter a host name or an IP address.**, the same, **A port is a number from 1
  to 65535.**, **Enter the login name.**, **Choose the private key file.**
- With Key file the password's label reads **sudo password (if sudo asks for one):** and a key path with **Browse…**
  shows; Browse… opens the system's open panel in `~/.ssh` with hidden files shown. With Password the label reads
  **Password:**. The box is a secure text field: dots only, no reveal button.

### REM-03 · The host key is shown and trusted
`P1` · `config`

**Needs:** server.

1. In Add machine: Address `<server>`, Login `<login>`, **Password**, type `<password>`. Click **Next**.
2. Compare the fingerprint with `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub` run on the server.
3. Click **Trust and continue**.

**Expect:**
- "Reading the server's host key…" shows briefly, then **Host key** with the type (`ssh-ed25519`) and the fingerprint
  (`SHA256:…`), equal to the server's own; the text says how to compare.
- After Trust the window is on **Access**; `<data>/ssh/known_hosts` has a line for `<server>`; `~/.ssh/known_hosts` is
  unchanged.
- Back from Access shows the key as **This key is trusted already.** and the button reads **Next**.

### REM-04 · Access: name, key and agents
`P1` · `config`

**Needs:** REM-03 done in the open window.

1. Read the step. Open the key select. Click **New key pair**.
2. Tick Codex if it is not ticked.

**Expect:**
- **Name in the tray:** holds `<server>`.
- The select lists `~/.ssh/*.pub` as `<file> · <type> · SHA256:…`, an ed25519 key chosen when there is one; without any
  key the text **No key in ~/.ssh yet: make a new pair.** shows.
- New key pair runs `ssh-keygen` in `~/.ssh`: it adds `id_ed25519_agents_toolkit` and `id_ed25519_agents_toolkit.pub` (no
  file overwritten) and chooses it.
- **Agents to install:** lists Claude, Codex, Antigravity; the ones installed on this Mac are ticked.
- The note in a box says the server is for your own agents and the providers' terms apply there.

### REM-05 · Check: what a fresh server has and gets
`P1` · `config`

**Needs:** REM-04 in the open window; the name set to `build box`.

1. Click **Check the server**.

**Expect:**
- "Checking the server…", then **Check** lists **System:** (e.g. `Ubuntu 26.04 LTS (x86_64)`), **Administrator rights:**
  **sudo with the password**, **Free in /home:** (a size), **Will install:** the missing packages (e.g. `tmux`), the
  tray's server part and the agents ticked.
- The password box (Back to Server) is empty.
- **Set up** is enabled; no "A server part is there already" box.
- `<data>/logs/app-*.log` and `backend-*.log` contain no `<password>`.

### REM-06 · A refused login goes back to Server
`P2` · `config`

**Needs:** server.

1. Add machine with `<server>`, `<login>`, a wrong password; Next, trust, name, **Check the server**.

**Expect:**
- The window returns to **Server** with **The login or the password was not accepted. Check them and try again.** and,
  under it, ssh's own words; **Enter the password again to retry.** in the caution colour.
- Typing `<password>` and going on reaches Check without reading the host key's question again (the key is trusted).

### REM-07 · The setup runs and the server appears connected
`P1` · `config` `system` `net`

**Needs:** REM-05 on Check.

1. Click **Set up**. While Packages runs press Esc, then click **Show output**.
2. Wait for the end (a few minutes). Click **Close**.

**Expect:**
- Esc leaves the window open while the setup runs.
- **Install** shows the steps: Prepare, Packages, Agents' account and key, Keep running after logout, Maintenance helper,
  Server part, Install Claude / Codex / Antigravity (the ones ticked), Install record, Check the connection; the running
  one with a ring and strong, the done ones ticked, skipped ones "nothing to do".
- The output box shows apt's and the installers' lines, scrolled to the end.
- At the end: **build box is set up.** in green; Close closes the window; the settings show **Machines** with build box
  selected, its state **connected**, its address `agents-toolkit@<server>`, its key the chosen file, **Server part:** this
  tray's build.
- On the card the server's tiles appear (see REM-14).

### REM-08 · Cancel, then Retry
`P2` · `config` `system` `net`

**Needs:** server without a server part (after REM-23's full clean, or before REM-07).

1. Add machine through Check, **Set up**; while Packages runs click **Cancel**.
2. When it says it stopped, click **Retry**. Type `<password>` on Server, go on to Check, **Set up**.

**Expect:**
- After Cancel: "Stopping…", then **Cancelled. A step already started on the server runs to its end; the next run picks
  it up.**; **Retry** shows.
- Retry goes to **Server** with **Enter the password again to retry.**; the second setup ends with "set up".

### REM-09 · An older server part is updated in place
`P2` · `config` `system`

**Needs:** set-up server whose part was made to look older (on the server: `sudo sed -i 's/^build=.*/build=0.9.0+old/'
/var/lib/agents-toolkit-remote/install.json`).

1. Add machine with the same `<server>` through **Check the server**.

**Expect:**
- The box **A server part is there already** says it is this tray's, of an older build (`0.9.0+old`), and that
  subscriptions, sign-ins and copies stay.
- The button reads **Update in place**; **Clean first…** shows beside it.
- Update in place runs the setup's steps and ends "set up"; the server keeps its subscriptions.

### REM-10 · Another install's server part is cleaned first
`P3` · `config` `system`

**Needs:** set-up server; then on the server change the record's owner (`sudo sed -i 's/^owner=.*/owner=other/'
/var/lib/agents-toolkit-remote/install.json`).

1. Add machine with `<server>` through Check.
2. Click **Clean first…**, then **Clean build box**. When it is clean, click **Set up**.

**Expect:**
- Check shows "This server cannot be set up as it is" with the foreign install's reason, the box says it belongs to
  another tray install, **Set up** is disabled.
- The clean's three boxes are ticked; its steps run; "The server is clean. Continue with the setup." shows and **Set up**
  becomes enabled; the setup ends "set up".

### REM-11 · The password stays secret
`P1` · `safe`

**Needs:** REM-07 done.

1. Search the logs, the tray's SSH folder and the database for `<password>`:
   `grep -rlF -- '<password>' "<data>/logs" "<data>/ssh"`;
   `sqlite3 "<data>/settings.db" .dump | grep -cF -- '<password>'`.
2. Look for a login Keychain item naming the server: `security dump-keychain | grep -c -- '<server>'` (attributes only,
   no secrets), compared with the count before REM-03.

**Expect:**
- No match anywhere (grep lists no file, the count is 0); the machine's row in `machines` holds address, port,
  `agents-toolkit`, the identity file path, no password and no key content.
- The login Keychain has no new item for `<server>`.

## A server's subscriptions and CLIs

### REM-12 · The server's subscriptions and a sign-in
`P1` · `config` `agent` `account`

**Needs:** set-up server with Codex.

1. Settings › Machines › build box › **Subscriptions on build box**.
2. With **Machine:** = build box and **Agent:** = Codex, click **+** (Sign in) in the toolbar.

**Expect:**
- Subscriptions shows **Machine:** set to build box; the agent select lists the agents installed there.
- Sign in opens a Terminal.app window running Codex's device sign-in on the server through `ssh -t` (a link and a
  one-time code). A person signs in; afterwards the table lists Codex's main row and the card a Codex tile of build box.
- Switching **Machine:** to **This computer (<host>)** shows this Mac's rows unchanged.

### REM-13 · The server's CLIs
`P2` · `system` `net`

**Needs:** set-up server.

1. Settings › Machines › build box › **Agents' CLIs on build box**.
2. Choose Claude; pick another version in **Switch the selected install to:**, **Switch…**.

**Expect:**
- Installations shows **Machine:** build box, "Found on build box:" and the server's installs
  (`/home/agents-toolkit/.local/bin/claude`, its version).
- Switch opens a Terminal.app window running the switch on the server through `ssh -t`; after it, the table shows the
  new version.
- Ticking **Freeze updates** and **OK** writes the freeze there (the server's `~/.config/environment.d`; this Mac's
  `~/.zprofile` is unchanged) and the page shows it frozen.

## The card

### REM-14 · A server's tiles
`P1` · `safe`

**Needs:** set-up server, signed in (REM-12).

1. Open the card. Hover a tile of build box; select it.

**Expect:**
- The server's tiles come after this computer's, each with the server mark (a small rack symbol) in its top-left
  corner; the launch method's icon stays in the top-right one.
- The tooltip has **Runs on build box**; the details' plan line ends with `· build box`; the launch line reads
  `Codex · Main · build box`.

### REM-15 · New agent on a server: the review, the first copy, the agent
`P1` · `config` `agent` `net`

**Needs:** set-up server; repo; Terminal as the method.

1. Select build box's tile; from **New agent**'s arrow choose **Choose folder…** and pick `<work>/remote-repo` in the
   open panel.
2. Read the **Copy folder to build box** window; keep **Switch this repository to LF (recommended)**; add `*.tmp` to the
   patterns; click **Copy and start**.

**Expect:**
- The review lists git's rules (`/bin/`, `/.env`) and what git ignores now (`bin/`, `.env`), the patterns box, and the
  line-ending question with the file count (4); with uncommitted changes LF is disabled and Keep CRLF chosen.
- After Copy and start the tile shows a bar and the launch line "Copying to build box: files: …" until the copy is done;
  then a Terminal.app window shows the agent on the server (a sign-in screen is enough when it is not signed in).
- The session appears in Active sessions with the server mark and `build box` first in its details once the agent
  has written its transcript (after its first prompt); an agent still on its sign-in or first-run screen has no
  row yet, on a server as here.
- On the server `~agents-toolkit/projects/remote-repo-*` has the files but `bin/` and `.env`, and `git status` there is
  clean. Here `git ls-files --eol` lists the text files as `w/lf`.

### REM-16 · Detached, Attach, Stop
`P1` · `agent`

**Needs:** REM-15's session running.

1. Close the agent's Terminal window (confirm Terminal's question if it asks). Wait for the next refresh.
2. Right-click the row; press Esc. Hover the row; click the console symbol (**Attach a terminal**).
3. On the row click **Stop**, then **Stop** in the alert.

**Expect:**
- The row gets the detached mark (a cord pulled apart) and `detached` last in its details; Go to window is replaced by
  Attach. The right-click menu offers the same entries as the hover buttons: **Attach a terminal**, **Open folder**,
  **Stop**.
- After Attach the row shows a ring until a Terminal.app window shows the same agent screen; then the mark goes.
- The alert reads **Stop session?**; Stop ends the agent there; the window closes; the row goes.

### REM-17 · Open folder and Resume of a server's session
`P2` · `agent`

**Needs:** a server session in repo's copy; a finished one in Recent.

1. Hover the running row, click **Open folder**.
2. In Recent, click a server session's resume.
3. Stop keeping the folder in step (REM-19's −, keep the copy); in Recent, click the session's resume again.

**Expect:**
- Finder opens `<work>/remote-repo` (the local folder), not the server's path.
- The Recent row reads `build box · remote-repo · …` (the server, then the local folder's name).
- Resume opens the agent on the server in that folder, the same session.
- Without the mapping Resume launches nothing; an alert says the folder is no longer kept in step with one here.

## Folders

### REM-18 · Edits both ways, a conflict and a diverged branch resolved
`P1` · `config` `agent`

**Needs:** REM-15's mapping in step.

1. Edit `README.md` here; on the server (`ssh` as the tray does: `ssh -F "<data>/ssh/config" agents-tray-build-box`)
   read it.
2. Stop the server's sync agent (`pkill -STOP -f '[m]utagen-agent'`), change `conflict.txt` on both sides
   differently, resume it (`pkill -CONT …`).
3. Settings › Machines › Folder sync (or **Folders on build box** on Machines › build box): select the folder.
   Click **Keep this computer's** on the conflict.
4. Commit here and, differently, in the copy on the server on the same branch; click **Sync now**; resolve the branch
   with **Keep the server's**.

**Expect:**
- The edit arrives within seconds.
- The folder's state reads `1 conflict` in red; the card's session row carries `files: conflicts` right after
  `build box`, and **Resolve…** (the warning symbol; also in the row's right-click menu) opens the settings window on
  this page with the folder selected; the conflict lists `conflict.txt` "changed on both sides". A diverged branch
  counts with the conflicts (`2 conflicts`).
- After Keep this computer's the server has this computer's text and its own version under
  `~/.local/share/AgentsToolkit/folders/aside/`.
- The branch shows "main moved on both sides…"; after Keep the server's both sides' `main` point at the server's commit
  and the local value is kept under `refs/agents-tray/kept/`.

### REM-19 · Patterns, Sync now, stop keeping in step
`P2` · `config`

**Needs:** REM-15's mapping.

1. Under the folder's facts read **Own patterns: 0** and click **Own patterns…**. Add `*.log`, **Save patterns**. Open the
   sheet again, type `[broken` on a new line, **Save patterns**, then **Cancel**.
2. Click **−** above the folders table; in the alert click **Keep the copy**. Map the folder again from **+** (the open
   panel, then **Copy** in the review), then **−** with **Delete the copy**.

**Expect:**
- The sheet holds the patterns one a line, how they read and, for a repository, git's rules. Saving `*.log` closes
  it, the line reads **Own patterns: 1**, and a new `.log` file here stays here; `[broken` is refused with **Not a
  pattern: [broken** and the sheet stays open; **Cancel** drops it.
- The alert offers **Delete the copy**, **Keep the copy** and **Cancel**.
- Keep the copy: the row goes, the copy stays on the server; Delete the copy: the copy is gone; the local folder is
  untouched both times.

## Connection, update, clean, remove

### REM-20 · An unreachable server
`P1` · `safe`

**Needs:** set-up server with tiles on the card.

1. On the server stop sshd (`sudo systemctl stop ssh`; on Ubuntu 22.10+ `sudo systemctl stop ssh.socket ssh`, else the
   socket starts it again at the next connection); wait a minute.
2. Look at the card and Settings › Machines. Select a build box tile; try **New agent**.
3. Start sshd again (`sudo systemctl start ssh`; on Ubuntu 22.10+ `sudo systemctl start ssh.socket`); wait a minute.

**Expect:**
- The machine's state turns **unreachable** (red) with "The server does not answer… (tries again at HH:MM:SS)".
- build box's tiles are faint (45 %); selecting one disables **New agent**, whose tooltip and the line under the launch
  line say **build box is not connected: unreachable**; this computer's tiles and New agent work as before.
- After sshd is back the state returns to **connected** and the tiles to normal.

### REM-21 · Update offered for an older build
`P2` · `system`

**Needs:** set-up server whose server part is another build (an older tray's, or the record and `current` changed as in
REM-09).

1. Settings › Machines › build box. Click **Update…**, then **Update** in its sheet.
2. Close the sheet while the steps run; click **Update…** again. Click **Update…**, then **Update** in its sheet.
2. Close the sheet while the steps run; click **Update…** again.

**Expect:**
- The state reads **needs update**; the text names both builds; **Update…** is the accent button.
- The sheet "Update build box" says what Update does and why it is needed, then runs four steps and ends "build box is
  updated."; the state returns to **connected**.
- Step 2: the run goes on without the sheet; **Update…** opens it again on the same run.

### REM-22 · Rename a server
`P3` · `config`

1. Double-click build box's name: a text field with **Save** and **Cancel**. Type `builder`, press Return.
2. Select it, click **✎**, empty the name, press Return; then press Esc.

**Expect:**
- The row, the tiles' marks and the sessions' details read `builder`; the address and the id (`agents-tray-build-box` in
  `<data>/ssh/config`) stay.
- An empty name is refused with **A name is 1 to 40 characters on one line.**; Esc drops the rename (the name stays
  `builder`) and the settings window stays open.

### REM-23 · Clean with data kept, set up again, clean fully
`P1` · `system`

**Needs:** set-up server.

1. Settings › Machines › build box › **Clean…**. Untick **Copies of local folders (~/projects)**. Click **Clean build
   box**.
2. Add machine with `<server>` again through Check.
3. Set up, then **Clean…** with every box ticked.

**Expect:**
- The Clean window says what goes; all three boxes start ticked; with one unticked a note says what stays.
- The clean ends **build box is clean. The tray has forgotten it.**, packages something else needs listed as kept;
  the machine leaves the table and its tiles the card.
- Add machine's Check shows this install's part left half-way and **Set up again**.
- After the full clean the server's accounts, packages, `/etc/sudoers.d`, `/usr/local/lib` and linger match the note
  taken in **Needs**.

### REM-24 · Remove forgets the server only
`P2` · `config`

**Needs:** set-up server.

1. Select build box, click **−**; read the alert; click **Remove**.

**Expect:**
- The alert **Remove build box?** says nothing on the server changes and points to Clean….
- The machine, its tiles, its sessions and its folders leave the tray; on the server the `agents-toolkit` account and the
  copies stay (clean them with REM-23's Add machine route).

## Add subscription with servers

### REM-26 · A stored server in the Add subscription window
`P2` · `account` `config`

**Needs:** set-up server with Claude only (REM-07 with Codex unticked); the server's Claude account may stay signed out.

1. Open the card; "+" → **Codex…**. Read build box's row; choose it.
2. **Cancel**. "+" → **Claude…**; choose build box; **Next**. Read the step; name the subscription `Team`, click
   **Add and sign in**.
3. Make build box unreachable (stop its `sshd`, REM-20) and open "+" → **Claude…** again; then start `sshd`.

**Expect:**
- Step 1: build box's row reads "<login>@<server> · Codex is not installed: the next step installs it"; chosen, the
  header shows "Machine, Install Codex, Subscription".
- Step 2: Claude shows its folder form there, as on this computer: the help, **Name**, and what the server's master
  Claude subscription has to copy ("Copy from <master>, the master Claude subscription:"), **Add and sign in**. The
  subscription is kept on build box, in the server's own list. **Add and sign in** closes the window and opens a
  terminal that runs the sign-in on the server through `ssh -t` (`run --sign-in`, Claude's `auth login`). A
  tile "build box/team" with the server mark appears on the card; Settings › Subscriptions on build box lists it; this computer's
  `accounts` has no `team` row.
- Step 3: build box's row is greyed with "build box is not connected: unreachable" and cannot be chosen.

### REM-27 · A new server set up from the Add subscription window
`P2` · `system` `net` `config`

**Needs:** **server** (not set up yet); Codex not signed in anywhere on it.

1. Open the menu of the menu-bar icon, **Add subscription ▸ Codex…** (with no agent on this computer the card offers only
   Installations); choose **A new server…**; **Next**.
2. Go through Server, Host key and Access (REM-02…REM-04), reading the agents; **Check the server**; **Set up**.
3. When "build box is set up." shows, click **Next**.

**Expect:**
- The window's header lists "Machine, Server, Host key, Access, Check, Install, Subscription" and marks each step as it
  goes; Add machine's own header is not shown; **Back** on Server returns to the machine step.
- Access: **Codex** is ticked and greyed, with "Codex stays ticked: the new subscription needs it."; the other agents as
  Add machine ticks them.
- The setup installs Codex (its step in the run); Settings › Machines does not open by itself.
- **Next** shows the Subscription step: "Waiting for build box to connect…" briefly, then "Codex is not signed in on
  build box yet: …" with **Sign in**, which runs the sign-in on the server through `ssh -t` (REM-12).

### REM-29 · When a folder last moved and from which side
`P2` · `config` `agent`

**Needs:** REM-15's mapping in step, a repository.

1. Settings › Machines › Folder sync. Read the folder's row and, under it, **Files** and **Git history**.
2. Edit a file on the server (as REM-18's step 1 reaches it); read them again. Then edit a file here.
3. Commit here, click **Sync now**. Then commit in the copy on the server, click **Sync now**.
4. Quit the tray and start it again; open the page.

**Expect:**
- The row's **Synchronized** cell and the **Files** line carry the time of the last pass that moved something (the date
  too when it was not today) and its side: **from the server** after step 2's first edit, **from this computer** after
  its second.
- **Git history** reads "… branches and tags came from this computer; checked … ago" after the first commit and
  "… from the server" after the second; a folder without a repository says only its files are kept in step.
- After the restart the times and sides are the same as before it.

### REM-30 · The Mutagen page
`P3` · `safe`

**Needs:** REM-15's mapping.

1. Settings › Machines › Mutagen.
2. Stop keeping the folder in step (REM-19's −, keep the copy), click the refresh button; map it again, refresh.

**Expect:**
- **Version** is the tray's pinned Mutagen, **Daemon** reads running, **Program** and **Data folder** are under the
  tray's data folder.
- The sessions table has a row for the folder: its path, **build box**, `watching`, a growing number of cycles, and
  under it the session's name and id with what each side counted.
- Without a mapping the table says there are no sessions and the daemon is not running; with the mapping back the row
  returns. Nothing on the page starts, stops or changes Mutagen.

### REM-31 · Agents open sessions on a server
`P2` · `agent` `config`

**Needs:** a connected server with Claude Code signed in, a folder with its copy there (REM-15), LCH-17's boxes ticked,
**Opening and running other agents** ticked when the agent starts on the server (REM-32).

1. In a Claude Code session on this computer, in that folder, ask: "Open a Claude Code session on the server <its name>
   in this folder with the prompt 'List the largest files, change nothing'." Allow `open_session`.
2. Start a Claude Code session on the server from the tray and ask it for a new session with the same prompt.
3. Ask the session on the server for a second opinion by `run_headless`.
4. Untick both boxes, **OK**. On the server look at `~/.claude.json`.

**Expect:**
- Step 1: a terminal opens here attached to the server's session, the prompt in its input and not sent.
- Step 2: no window opens here; the card shows a new detached session of the server; a click opens its terminal with
  the prompt in the input.
- Step 3: the row on the card carries the server's mark and **no terminal**; the answer comes back into the session.
- Step 4: the entry `agents-toolkit` is gone there within seconds.

### REM-32 · What a server may have
`P1` · `config` `agent`

**Needs:** a connected server with Claude Code signed in, a folder with its copy there (REM-15); the shared toolkit on
(KIT-02) with a skill `review`, an MCP server `docs` without variables and one `tracker` whose `env` has a made-up key.

1. On the server look at `~/.claude.json` and `~/.claude/skills`.
2. Choose the server's tile, **New agent** in the folder. Read the window, then **Cancel**.
3. **New agent** again: tick `tracker` only, **Start**. On the server look at the same two places.
4. With LCH-17's box ticked here and **Opening and running other agents** ticked at the start, ask the agent there to
   open another session.
5. **New agent** once more, read the boxes, **Cancel**. Change the skill `review` on the server's side if it is there.
6. Stop every session of that server. A minute later, on the server: `grep -r <the made-up key> ~`.

**Expect:**
- Step 1: neither MCP server and no skill of this computer's.
- Step 2: **What <server> may have**; nothing is ticked; `tracker` says it holds a key, `docs` does not; under **Also**
  the skills, rules and subagents with their number, and the shared memory and the sessions while they are on here.
  Cancel starts nothing.
- Step 3: `tracker` is in `~/.claude.json` when the agent starts; `docs` and the skill are not there.
- Step 4: no question; the new session has what the server has already.
- Step 5: `tracker` is ticked, nothing else. Nothing changed on the server comes to this computer.
- Step 6: `tracker` is gone and the key is in no file, backups included.

## Look

### REM-25 · Russian, appearances and scale
`P2` · `safe`

1. Switch the language to **Русский** (menu-bar icon's menu → **Language**); open Settings › Машины, Add machine's
   steps, Clean, the review, the Remove alert (then cancel it).
2. Switch light / dark (System Settings › Appearance); look on a Retina display, then at a second scale (a non-Retina
   external display, or Displays › **More Space**).

**Expect:**
- Every text is Russian, the alerts' too; no text is cut or overlaps (long ones wrap); the step header fits the window.
- Both appearances read well (state colours, the output box); at either scale nothing is cut.
