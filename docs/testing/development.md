# Development checks

What goes beyond the everyday commands in [`AGENTS.md`](../../AGENTS.md).

## Commands

```powershell
dotnet test backend\tests\AgentsToolkit.Core.Tests --collect:"XPlat Code Coverage"
cd e2e; pnpm exec playwright test specs/harness/remote-server.spec.ts   # the remote stand-ins through the backend's API
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\install.ps1 -Target <scratch> -NoStatusLine -NoStart
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\deploy.ps1 -Uninstall -Target <scratch>
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\package-windows.ps1 -OutDir <scratch>   # Windows archive
bash scripts/package-linux.sh /c/<scratch> x64           # Linux archive (any OS)
bash scripts/package-linux-server.sh /c/<scratch> x64    # the server part (any OS); x64 or arm64
agents-toolkit --show                                       # open the running app's card
agents-toolkit --screenshots docs\screenshots               # the Windows README images (off-screen, takes the focus)
```

```bash
# the Linux client from source, on Linux, in frontend/linux
AGENTS_TOOLKIT_BIN=<folder with agents-toolkit-cli and agents-toolkit-backend> PYTHONPATH=src python3 -m agents_toolkit
# from the repository's root: the client with its e2e engine (what e2e/scripts/build-app.mjs does)
bash scripts/stage-linux-client.sh --test-engine <folder>
```

```bash
# macOS, in Terminal on the Mac
open -n -W "/Applications/Agents Toolkit.app" --args --request-automation   # the Terminal question; answers in app-*.log
codesign -d -r- "/Applications/Agents Toolkit.app"          # certificate leaf = H"…" (ad hoc: cdhash H"…")
security find-identity -v -p codesigning                 # "Agents Toolkit Local Signing" listed = valid
tccutil reset AppleEvents app.agentstoolkit.tray            # forget the grant, to be asked again
```

The macOS screenshots run into a scratch folder; its `card-*.png` are kept as `macos-card-*.png`.

## Remote integration tests

`dotnet test backend\tests\AgentsToolkit.Remote.IntegrationTests` needs Docker with Linux containers and OpenSSH's client
and takes about 65 minutes. It publishes the linux-x64 server part once (or takes `AGENTS_TOOLKIT_SERVER_PACKAGES`),
runs the relay on 4 images and setup on 5, and on Windows only the sessions (a pseudo console) and the folder sync
(Mutagen from `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES`, else downloaded). `AGENTS_TOOLKIT_TEST_AGENTS=1` adds the vendors'
installers: 1.1 GB of downloads and about 8 minutes more.

## Remote agents from a Debug run

- **Server archives.** A Debug backend has no `server/` beside it, so `machines.setUp` fails with `archiveMissing`.
  Build the archives from the same checkout (`bash scripts/package-linux-server.sh <folder> x64`, and `arm64`) and
  set `AGENTS_TOOLKIT_SERVER_PACKAGES=<folder>` for the client or the backend; a running backend keeps its old
  environment, so exit it first. The build strings must match: for a macOS bundle set `AGENTS_TOOLKIT_BUILD` to its
  `AgentsToolkitBuild` (Info.plist), or setup fails with `buildMismatch`.
- **Mutagen.** The first mapping downloads it (102 MB) into `<data>/mutagen`; `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES=<folder>`
  names a folder with the pinned `mutagen_<os>_<arch>_v0.18.1.tar.gz` instead (its SHA-256 is still checked). The
  backend's daemon runs only while a mapping exists, under its own data folder.
- **The screens by hand on Windows** (`windows/12-remote-agents.md`): a test build (`-p:TestEngine=true`) with
  `AGENTS_TOOLKIT_SANDBOX`, `AGENTS_TOOLKIT_SERVER_PACKAGES` and `AGENTS_TOOLKIT_MUTAGEN_ARCHIVES`, the launch method **Console
  window** (Windows Terminal starts its tabs outside the sandbox) and a throwaway sudo login on the server.
- **The screens by hand on Linux** (`linux/12-remote-agents.md`): a test build from `e2e/scripts/build-app.mjs` in
  the harness's sandbox, and a terminal that keeps the caller's environment (Ptyxis on Ubuntu). This computer can be
  the server through `localhost`; dropping SSH on the loopback (`iptables` and `ip6tables`) makes it unreachable.
- A server's session gets a row only once its agent has written a transcript.
- **In the e2e harness** ([harness/remote.md](harness/remote.md)): `test.use({ remote: true })` puts the ssh,
  ssh-keygen and Mutagen stand-ins into the sandbox; the `server` fixture is a fake server, `backend` the sandbox's
  backend as a JSON-RPC client. The screens' specs are `specs/12-remote-agents/`; on Windows the server's part is
  played, so its sign-in, install and freeze tests skip.

## Other notes

- **IDE plugins.** `scripts/build-ide-plugins.ps1` / `.sh` build them before the backend's publish, which carries the
  packages (`plugins/` beside the backend; in the macOS bundle `Contents/Resources/plugins`). The VS Code integration
  tests download VS Code into `.vscode-test/`; the JetBrains build compiles with JDK 21 and downloads the IDE
  platform (about 1 GB) into `~/.gradle` once; `sh scripts/ci-linux.sh` in `plugins/nvim` downloads a Neovim on Linux.
- **The settings database** is encrypted: `agents-toolkit-cli settings-export <file>` writes a plain copy for `sqlite3`.
  Delete the copy afterwards.
- **A status line by hand**: pipe a JSON with `session_id` into `agents-toolkit-cli statusline` (the record appears in
  `status/`), or the documented Antigravity payload into `agents-toolkit-cli statusline --agent antigravity` (it lands in
  `antigravity/`). Both print nothing and exit 0.
- **The Linux client's GTK parts** need Linux with the client's packages and a StatusNotifierItem host (tested on
  Ubuntu 26.04, GNOME on Wayland, with the AppIndicator extension).
