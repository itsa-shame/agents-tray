# Agents Toolkit Launcher: development

How the extension is built, tested and packaged. `README.md` is the user-facing page: VS Code shows it on the
extension's Details page, so it says nothing about code. This file is not in the .vsix (`.vscodeignore`).

## The contract

The spec is `docs/protocol/ide-helpers.md` in the Agents Toolkit repository. In short:

- **The channel.** The backend's local channel, JSON-RPC 2.0, one message per line of UTF-8 (`\n`; a `\r` before it is
  dropped), requests both ways on one connection.
  - Windows: the named pipe `\\.\pipe\AgentsToolkit-<hex>`. `<hex>` is the first 8 bytes, lower-case hex, of SHA-256 over
    the UTF-8 of the upper-cased full path of `<data>\backend` with no trailing separator.
    Example: `C:\Users\user\AppData\Local\AgentsToolkit\backend` gives `AgentsToolkit-515a30192c7c1ccc`.
  - macOS and Linux: the Unix socket `<data>/backend/backend.sock`.
  - `<data>` is `AGENTS_TOOLKIT_DATA` when that is set. Otherwise it is `%LOCALAPPDATA%\AgentsToolkit`,
    `~/Library/Application Support/AgentsToolkit`, `$XDG_DATA_HOME/AgentsToolkit` (when absolute) or
    `~/.local/share/AgentsToolkit`.
- **Attach.** Each window (its extension host) connects and sends `ide.attach`
  `{protocol: 1, app, pid, plugin, ide, folders, launches}`. `launches` lists the agent tabs it still runs, so a
  restarted backend can route focus and close again.
  - No backend, or a lost connection: it tries again every 2 s, logged once per outage.
  - An attach refused with `data.kind` `invalidArgument` (a protocol the backend does not speak): logged once, and not
    tried again until the extension restarts.
  - Another error answer to the attach (an older backend): tried again after 30 s.
  - The attach must be answered within 10 s.
- **The helper reports:** `ide.folders` `{folders}` whenever the workspace folders change, and `ide.tabClosed`
  `{launch}` when an agent's tab closes. Changes made while an attach was on its way are reported right after it.
- **The backend asks:**
  - `ide.open` `{launch, folder, title, command}` answers `{opened: true}` or
    `{opened: false, reason, message}`:
    - `folderNotOpen`: the folder is not one of this window's;
    - `refused`: the command is not `agents-toolkit-cli(.exe)` by an absolute path with `run`, or `launch` is not 32
      lower-case hex digits;
    - `failed`: VS Code could not open the terminal.

    A second `ide.open` for a launch already open here shows its tab again.
  - `ide.focus` `{launch}` answers `{shown}`.
  - `ide.close` `{launch}` answers `{closing}` first. Then it disposes the tab and runs `workbench.action.closeWindow`,
    once at a time.

Terminals are created with `isTransient: true`, so VS Code never persists or revives them. A new terminal is shown at
once, and shown again after 1 s and 3 s, and once each when the window gets focus, the folder is trusted and the process
starts, all within 30 s. This stops as soon as the user picks another terminal or types into this one.

## Layout

- `src/core/`: the logic, with no VS Code import.
  - `rpc/`: the JSON-RPC peer: line framing, message classification, ids, timeouts, error answers.
  - `ide/`: the helper: attach parameters, `ide.open`/`ide.focus`/`ide.close`, notifications, and the connector, which
    reconnects.
  - The rest: data folder and endpoint naming, paths, the CLI check, the launch registry, terminal options and the
    reveal policy.
- `src/host/`: the adapters for Node's sockets (`net`) and VS Code's API.
- `src/extension.ts`: the code that connects the two. esbuild bundles it into `dist/extension.js`.
- `test/unit/`: mocha tests of `src/core` with in-memory fakes: a clock, terminals, a workspace, and a pair of in-memory
  connections. One file runs the socket transport over a real named pipe or Unix socket. They need no VS Code.
- `test/integration/`: tests in a real VS Code, run by `@vscode/test-cli` (`.vscode-test.mjs`), against a fake backend.
- `media/icon.png`: the icon, rendered from the app's `assets/appicon.svg` by `scripts/render-icon.mjs`.

## Build, test, package

You need Node.js 22 or newer.

```sh
npm ci                    # install the locked dependencies
npm run build             # type-check (tsc) and bundle (esbuild) into dist/extension.js
npm test                  # unit tests: fast, no VS Code
npm run test:integration  # downloads VS Code into .vscode-test/ and runs the extension tests in it
npm run package           # build/agents-toolkit-launcher.vsix
npm run render-icon       # re-renders media/icon.png (256x256) after the app's icon changed
```

The .vsix holds `package.json`, `README.md`, `media/icon.png` and `dist/extension.js`.

## Integration tests

`.vscode-test.mjs` makes these before VS Code starts:

- a temporary data folder, passed as `AGENTS_TOOLKIT_DATA`;
- a temporary workspace, which the test VS Code opens;
- a fake `agents-toolkit-cli`, a hard link or copy of the Node binary. Run as `agents-toolkit-cli run ...` in the workspace,
  it loads the workspace's `run.js`, which just waits.

The tests start a fake backend on the real channel of that data folder: a named pipe on Windows, a Unix socket
elsewhere. It computes the channel's name on its own and shares no code with the extension's JSON-RPC peer. The tests
then check:

- the attach;
- `ide.open` (opened, `folderNotOpen`, `refused`) and the transient terminal it shows;
- `ide.focus`;
- `ide.tabClosed`;
- `ide.close` (the answer, the disposed tab, the close command run once);
- a re-attach after the connection drops, which reports the launch again.

Closing the window would end the run. So the run sets `AGENTS_TOOLKIT_TEST_CLOSE_COMMAND=agentsToolkitTest.closeWindow`, a
command the tests register to count calls. The extension runs that command instead of `workbench.action.closeWindow`.
Only VS Code's environment can set it.

## Trying a build by hand

```sh
code --install-extension build/agents-toolkit-launcher.vsix --force
```

The extension writes what it does to its output channel, **Agents Toolkit Launcher**: connecting, attaching, each tab it
opens or refuses, a lost connection.
