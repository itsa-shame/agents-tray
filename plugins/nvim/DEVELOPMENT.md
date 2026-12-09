# Agents Tray Launcher for Neovim: development

How the plugin is laid out and tested. `README.md` and `doc/agents-tray.txt` are the user-facing pages. The plugin is
plain Lua for Neovim 0.10 or newer, with no dependencies and nothing to build.

## The contract

The spec is `docs/protocol/ide-helpers.md` in the Agents Tray repository; the VS Code extension (`plugins/vscode`) is
the reference implementation of the same contract. In short:

- **The channel.** The backend's local channel, JSON-RPC 2.0, one message per line of UTF-8 (`\n`; a `\r` before it is
  dropped), requests both ways on one connection, integer ids.
  - Windows: the named pipe `\\.\pipe\AgentsTray-<hex>`. `<hex>` is the first 8 bytes, lower-case hex, of SHA-256 over
    the UTF-8 of the upper-cased full path of `<data>\backend` with no trailing separator.
    Example: `C:\Users\user\AppData\Local\AgentsTray\backend` gives `AgentsTray-d7a08559b0909364`.
  - macOS and Linux: the Unix socket `<data>/backend/backend.sock`.
  - `<data>` is `AGENTS_TRAY_DATA` when that is set. Otherwise it is `%LOCALAPPDATA%\AgentsTray`,
    `~/Library/Application Support/AgentsTray`, `$XDG_DATA_HOME/AgentsTray` (when absolute) or
    `~/.local/share/AgentsTray`.
  - Upper-casing follows .NET's `ToUpperInvariant`: ASCII by hand, other characters one by one with
    `vim.fn.toupper`, except `ß` and `ı`, which .NET keeps and Neovim maps (to `ẞ` and `I`). Over all Unicode scalars
    this matches .NET 10 on Windows (ICU) except 55 letters added in Unicode 16, which that ICU does not know yet;
    `tests/unit/endpoint_spec.lua` holds pipe names .NET computed for non-ASCII and UNC paths.
- **Attach.** On startup each Neovim with a UI connects and sends `ide.attach`
  `{protocol: 1, app: "neovim", pid, plugin: "2.0.0", ide: "<major.minor.patch>", folders, launches}`.
  - `folders`: the global working folder and every tab page's (`getcwd(-1, tab)`), full paths, each once.
  - `launches`: the agent terminals it still runs, so a restarted backend can route focus and close again.
  - No backend, or a lost connection: it tries again every 2 s, logged once per outage.
  - An attach refused with `data.kind` `invalidArgument`: logged and shown once, not tried again until Neovim restarts.
  - Another error answer to the attach: tried again after 30 s. The attach must be answered within 10 s.
- **The helper reports:** `ide.folders` `{folders}` when the list changed (DirChanged, TabNew, TabClosed), and
  `ide.tabClosed` `{launch}` when an agent's terminal closed (its process ended, or its buffer was deleted). Changes
  made while an attach was on its way are reported right after it.
- **The backend asks:**
  - `ide.open` `{launch, folder, title, command}` answers `{opened: true}` or `{opened: false, reason, message}`:
    - `folderNotOpen`: the folder is not one of this Neovim's;
    - `refused`: the command is not `agents-tray-cli(.exe)` by an absolute path with `run`, or `launch` is not 32
      lower-case hex digits;
    - `failed`: Neovim could not open the terminal (`:tcd` or the job failed).

    It starts the command as a terminal job (`jobstart(cmd, {term = true})` from 0.11, `termopen()` on 0.10) in a
    window placed by `setup()`'s `position` (below). A second `ide.open` for a launch already open shows it again.
  - `ide.focus` `{launch}` answers `{shown}`: it goes to a window showing the agent, or, when its window was closed
    (the agent kept running), docks it again in its folder's tab page.
  - `ide.close` `{launch}` answers `{closing}` first (false for a launch it does not run). Then it closes the agent
    (its windows, then the buffer, whose wipe ends the job) and runs `:qa` (never `:qa!`) unless a buffer has unsaved
    changes, in which case Neovim stays and the user is told why.

Placement (`core/placement.lua` has the rules, `host/dock.lua` the windows), set by
`require('agents_tray').setup({position, size})`:

- The tab page: the current one when its working folder (`getcwd(-1, tab)`) is the launch's, else the first tab page
  with that folder of its own (`haslocaldir(-1, tab)`), else (only the global folder matches) the current one. No new
  tab page; a dock window whose tab page works elsewhere gets `:lcd` to the folder.
- `bottom` (default): `:botright {N}new`, N = `size` of the editor's height (default 0.4 as LazyVim's Snacks terminal,
  at least 10 lines), with
  `winfixheight` and the window variable `w:agents_tray_dock`. A second agent: `:rightbelow vertical new` from the
  rightmost dock window of that tab page, so the agents sit side by side.
- `right`: `:botright vertical {N}new` (at least 40 columns, `winfixwidth`); a second agent goes below the first.
- `tab`: `$tabnew` and `:tcd` to the folder (the 1.x behaviour).
- `size`: a fraction (0 < size < 1) or a number of lines or columns; a wrong value is reported and replaced.
- Ex commands rather than `nvim_open_win` splits, whose top-level split (`win = -1`) Neovim 0.10 may not have.

The agent's buffer: renamed `agents-tray://<title>` (` (2)`, ` (3)` when taken), the `term://` alternate buffer that
the rename leaves is wiped, unlisted, `bufhidden=hide` (closing its window hides the agent; it keeps running). When
the process ends or the buffer is deleted, its windows close (a tab page's last window keeps an empty buffer; with
`tab` the tab page closes) and it is wiped (no `[Process exited]`).

No `jobstop` before the wipe: on Neovim 0.12.7 (Windows), `jobstop` and then the wipe of a terminal buffer right after
another terminal's window closed beside it crashes Neovim (a segfault, reproduced with plain API calls; it does not
happen without the `jobstop`, and a forced wipe ends the job anyway). `jobstop` runs only when a job still runs after
the wipe. The integration tests run that sequence (an agent that ends beside another, then `ide.close`).

Sessions: Neovim has no SessionWritePre, so the plugin cannot drop windows before a session is written. A session can
only hold `edit agents-tray://<title>` (no `term://` name, no command, no `badd`); reading such a name makes an inert
placeholder, which is closed and wiped after SessionLoadPost (the session's `doautoall` forbids closing windows inside
the event, so the cleanup is scheduled). VimLeavePre stops every agent and wipes its buffer.

Startup: `plugin/agents_tray.lua` connects after VimEnter (at once when Neovim has already started), only with a UI
attached (else on the first UIEnter), not when `$NVIM` is set (inside another Neovim's terminal), and not when
`g:agents_tray_autostart` is false.

## Layout

- `plugin/agents_tray.lua`: the entry: `:AgentsTrayLog`, autostart.
- `loader/agents-tray-launcher.lua`: the loader the tray installs as `<data>/site/plugin/agents-tray-launcher.lua`.
- `lua/agents_tray/version.lua`: the version (2.0.0) and the protocol (1). `VERSION` holds the same version for the
  backend to read; a test checks that they agree.
- `lua/agents_tray/core/`: the logic, with no terminal, window or socket in it (`placement.lua`: where agents open).
  - `rpc/`: line framing, message classification, errors, the peer (ids, timeouts, error answers, after-send actions).
  - `ide/`: the request parameters, the CLI check, the launch registry, `ide.open`, the helper (answers and
    notifications) and the connector (attach, retries).
  - The rest: constants, paths of every OS, the data folder, the endpoint, JSON helpers, the log.
- `lua/agents_tray/host/`: Neovim and libuv behind the interfaces the core uses: the transport (`vim.uv` pipes), the
  clock (`vim.uv` timers), the agent terminals and their dock windows, the workspace folders, the session guard, the
  log view.
- `lua/agents_tray/init.lua`: wiring; `setup()`, `start()`, `stop()`, `status()`, `show_log()`.
- `lua/agents_tray/autostart.lua`, `lua/agents_tray/health.lua` (`:checkhealth agents_tray`).
- `doc/agents-tray.txt` and `doc/tags` (regenerate with `nvim --headless --clean -c "helptags doc" -c q`; a test
  checks that they agree).
- `tests/`: the runner, a small harness, fakes, `unit/` and `integration/`.

The tray installs the plugin into Neovim's `stdpath("data")`:

```
<data>/site/pack/agents-tray/start/agents-tray-launcher/   plugin/, lua/, doc/, loader/, VERSION (the package)
<data>/site/plugin/agents-tray-launcher.lua                a copy of loader/agents-tray-launcher.lua
```

Nothing at run time needs other files (a test checks every `require`; the loader requires nothing).

The loader exists for lazy.nvim: its `performance.reset_packpath` sets `'packpath'` to `$VIMRUNTIME`, so start
packages never load, while its reset `'runtimepath'` keeps `<data>/site` and lazy sources every entry's `plugin/`
files. The loader returns at once when `g:loaded_agents_tray` is set, returns quietly when the package is missing,
adds the package to `'runtimepath'` when it is not there (compared with `/` separators, case aside on Windows), and
sources the package's `plugin/agents_tray.lua`. In plain Neovim `site/plugin` runs before `packloadall`, which then
finds the package on `'runtimepath'` already and its entry stops at the loaded guard.

`require('agents_tray').setup(options)` takes `position` and `size` (user-facing, read at every open) and, for tests,
`quit` (what `ide.close` runs instead of `:qa`), `notify` (instead of `vim.notify`), `endpoint`, `connect`, `clock`
(read at `start()`).

## Tests

They run inside headless Neovim and download nothing:

```sh
nvim --headless --clean -l tests/run.lua                # unit tests, then the integration tests in a new Neovim
nvim --headless --clean -l tests/run.lua unit           # unit tests only (fast)
nvim --headless --clean -l tests/run.lua integration    # integration tests only
nvim --headless --clean -l tests/run.lua unit peer      # tests whose name contains "peer"
```

The exit code is 0 when every test passed, else 1.

- **Unit tests** (`tests/unit/`) load the plugin from this folder and drive the core with fakes: a clock, a
  transport, a terminal host and a workspace (`tests/fakes.lua`). Some use Neovim itself but start no process: tab
  pages, the session placeholder, the log view, and `dock_spec.lua`, which drives the real terminal host with fake
  jobs (bottom dock, a second agent beside the first, the folder's tab page, a hidden agent docked again, a process end
  closing only its window, a tab page's last window, the right dock, the `tab` position, sizes).
- **Integration tests** (`tests/integration/`) run in a Neovim of their own. They copy the plugin as the tray does into
  a temporary pack folder and load it from there; set `AGENTS_TRAY_DATA` to a temporary folder; start a fake backend
  on that folder's real channel (a named pipe or a Unix socket), which names the channel and frames lines with its own
  code; and drive `ide.open`, `ide.focus`, `ide.close`, a dropped connection, a session and VimLeavePre against the
  real plugin, and check the dock (no new tab page, full width, 10 lines, a second agent beside the first).
  `loader_spec.lua` runs child Neovims with homes of their own (`XDG_*`), the plugin installed as the tray does: a
  lazy.nvim-like startup (`vim.loader` on, plugins off, `'packpath'` = `$VIMRUNTIME`, lazy's `'runtimepath'`, every
  entry's `plugin/` sourced) loads the plugin through the loader and it attaches to a fake backend; plain Neovim
  (`-u NORC`) loads it once with the package on `'runtimepath'` once; a loader without the package does nothing; and a
  lazy.nvim-like startup without the loader never loads the package. The fake
  `agents-tray-cli` is a shell script that writes its folder and sleeps (macOS, Linux), or a
  copy of the running `nvim.exe` with its DLLs, run headless (Windows). `:qa` is replaced through `setup({quit})`.
  On Windows the copied `nvim` prints `Caught deadly signal 'SIGHUP'` when the plugin stops it; that is its output, not
  a failure.

## CI on Linux

`scripts/ci-linux.sh [version] [run.lua arguments]` downloads an official Neovim release for Linux (x86_64 or arm64)
into `.tests/` (git-ignored) and runs the tests with it:

```sh
sh scripts/ci-linux.sh              # the latest stable release
sh scripts/ci-linux.sh v0.10.4      # the oldest supported line
sh scripts/ci-linux.sh v0.11.7
```

A GitHub Actions step for the `plugins` job:

```yaml
      - name: Neovim plugin   # unit and integration tests in headless Neovim (0.10 and the latest stable)
        working-directory: plugins/nvim
        run: |
          sh scripts/ci-linux.sh v0.10.4
          sh scripts/ci-linux.sh stable
```
