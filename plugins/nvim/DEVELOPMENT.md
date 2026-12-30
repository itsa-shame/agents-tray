# Agents Toolkit Launcher for LazyVim: development

How the plugin is laid out and tested. `README.md` and `doc/agents-toolkit.txt` are the user-facing pages. The plugin is
plain Lua for LazyVim (lazy.nvim, snacks.nvim) on Neovim 0.10 or newer, with no other dependency and nothing to build.

## The contract

The spec is `docs/protocol/ide-helpers.md` in the Agents Toolkit repository; the VS Code extension (`plugins/vscode`) is
the reference implementation of the same contract. In short:

- **The channel.** The backend's local channel, JSON-RPC 2.0, one message per line of UTF-8 (`\n`; a `\r` before it is
  dropped), requests both ways on one connection, integer ids.
  - Windows: the named pipe `\\.\pipe\AgentsToolkit-<hex>`. `<hex>` is the first 8 bytes, lower-case hex, of SHA-256 over
    the UTF-8 of the upper-cased full path of `<data>\backend` with no trailing separator.
    Example: `C:\Users\user\AppData\Local\AgentsToolkit\backend` gives `AgentsToolkit-515a30192c7c1ccc`.
  - macOS and Linux: the Unix socket `<data>/backend/backend.sock`.
  - `<data>` is `AGENTS_TOOLKIT_DATA` when that is set. Otherwise it is `%LOCALAPPDATA%\AgentsToolkit`,
    `~/Library/Application Support/AgentsToolkit`, `$XDG_DATA_HOME/AgentsToolkit` (when absolute) or
    `~/.local/share/AgentsToolkit`.
  - Upper-casing follows .NET's `ToUpperInvariant`: ASCII by hand, other characters one by one with `vim.fn.toupper`,
    except `ß` and `ı`, which .NET keeps and Neovim maps (to `ẞ` and `I`). Over all Unicode scalars this matches
    .NET 10 on Windows (ICU) except 55 letters added in Unicode 16, which that ICU does not know yet;
    `tests/unit/endpoint_spec.lua` holds pipe names .NET computed for non-ASCII and UNC paths.
- **Attach.** `ide.attach` `{protocol: 1, app: "neovim", pid, plugin: "2.1.0", ide: "<major.minor.patch>", folders,
  launches}`.
  - `folders`: the global working folder, every tab page's (`getcwd(-1, tab)`) and the project root LazyVim gives each
    tab page's current window (`LazyVim.root.get({ buf })`), full paths, each once (`host/tabs.lua`).
  - `launches`: the agent terminals it still runs, so a restarted backend can route focus and close again.
  - No backend, or a lost connection: it tries again every 2 s, logged once per outage.
  - An attach refused with `data.kind` `invalidArgument`: logged and shown once, not tried again until Neovim restarts.
  - Another error answer to the attach: tried again after 30 s. The attach must be answered within 10 s.
- **The helper reports:** `ide.folders` `{folders}` when the list changed (DirChanged, TabNew, TabClosed, BufEnter,
  WinEnter, LspAttach), and `ide.tabClosed` `{launch}` when an agent's terminal closed (its process ended, or its buffer
  was deleted). Changes made while an attach was on its way are reported right after it.
- **The backend asks:**
  - `ide.open` `{launch, folder, title, command}` answers `{opened: true}` or `{opened: false, reason, message}`:
    - `folderNotOpen`: the folder is not one of this Neovim's (working folders and project roots);
    - `refused`: the command is not `agents-toolkit-cli(.exe)` by an absolute path with `run`, or `launch` is not 32
      lower-case hex digits;
    - `failed`: Snacks could not open the terminal or the command did not start.

    A second `ide.open` for a launch already open shows it again.
  - `ide.focus` `{launch}` answers `{shown}`: it goes to the agent's window, or shows a hidden agent again.
  - `ide.close` `{launch}` answers `{closing}` first (false for a launch it does not run). Then it closes the agent's
    Snacks terminal (window, then buffer, whose wipe ends the job) and runs `:qa` (never `:qa!`) unless a buffer has
    unsaved changes, in which case Neovim stays and the user is told why.

## LazyVim only

The plugin works in LazyVim and nowhere else (`host/lazyvim.lua`): it needs the `LazyVim` global (its project root)
and Snacks with its terminal module. Without them it does not attach: the log says why once, `:checkhealth agents_toolkit`
explains it, and the first of its commands run tells the user once.

Startup (`autostart.lua`, `plugin/agents_toolkit.lua`): after `User VeryLazy` (at once when `vim.g.did_very_lazy` says it
fired already), only with a UI (lazy.nvim fires VeryLazy after UIEnter; a headless LazyVim never starts the helper),
not when `$NVIM` is set (inside another Neovim's terminal), not when `g:agents_toolkit_autostart` is false.

### Agents as Snacks terminals (`host/terminal.lua`)

- The tab page (`host/tabs.lua`, `core/placement.lua`): the current one when its working folder or project root is the
  launch's folder; else the first tab page with that folder as its own (`:tcd`, or its project root); else (only the
  global working folder matches) the current one.
- `Snacks.terminal.open(command, { cwd, count, interactive = true, auto_close = false, start_insert, win })`:
  - `win` = `{ position = "bottom", height = 0.4, stack = true }` by default (`setup({ position, size })`; left and
    right take `width`): the panel of LazyVim's `<C-/>`, a second terminal stacked beside the first;
  - `count`: past every Snacks terminal's `b:snacks_terminal.id`, at least 2 (1 is the `<C-/>` shell), so the winbar
    reads `2: <title>`; `b:term_title` is set to the title until the agent sets one;
  - `auto_close = false`: Snacks keeps a terminal whose process failed open; the plugin closes it on any exit
    (TermClose) and sends `ide.tabClosed`;
  - `start_insert` only from Normal or Terminal mode; afterwards Snacks' `auto_insert` applies (entering the
    terminal starts Terminal mode).
- A failed start (Snacks raised, or the buffer is no running terminal) closes every Snacks terminal the open created.
- The agent's window gets a Snacks terminal's window options (`WINDOW_OPTIONS`: no number, relativenumber, cursorline,
  sign or fold column, statuscolumn, spell, list) and Snacks' winbar (`N: %{get(b:, 'term_title', '')}`) when it has
  none, at the open, at every show and on BufWinEnter of its buffer, so it never shows the user's line numbers.
- `ide.open` waits while Neovim cannot take a window (`host.ready()`: a prompt, modes `r`, `rm`, `r?`; the
  command-line or its window; a blocking half command): the helper answers later (`peer.later`), polling every 100 ms,
  for at most 25 s (the backend waits 30 s), and opens nothing when the connection ended meanwhile. So an agent that
  arrives during LazyVim's "Press ENTER" after a startup error opens after it, in the final layout, and its job starts
  at the size its window keeps (Snacks starts the job in its sized window). On Windows, ConPTY redraws a resized
  terminal and an agent's TUI can then repeat lines, so a resize right after the agent printed is worth avoiding.
- Hidden (`q`, the toggle): the job keeps running; `ide.focus` and the picker run `show()` and `focus()` in its
  folder's tab page.
- No `jobstop` before the wipe: on Neovim 0.12.7 (Windows), `jobstop` and then the wipe of a terminal buffer right after
  another terminal's window closed beside it crashes Neovim (a segfault, reproduced with plain API calls; it does not
  happen without the `jobstop`, and a forced wipe ends the job anyway). `jobstop` runs only when a job still runs after
  the wipe. The integration tests run that sequence (an agent that ends beside another, then `ide.close`).

### Keys, picker, lualine

- Keys (`host/keys.lua`): `<leader>aT` group "agents tray" (which-key), `t` toggle, `p` pick, `l` log. LazyVim's AI
  extras (avante, claudecode, codeium, copilot-chat, copilot, sidekick, supermaven, tabnine) use `<leader>a` with a, b,
  C, c, d, e, f, h, m, n, p, q, r, s, t, v and x. `setup({ keys = false })` leaves them out.
- Picker (`host/picker.lua`): `Snacks.picker.pick({ source = "agents_toolkit", finder, format, layout = { preset =
  "select" }, confirm, actions, win })`; `<CR>` shows and focuses, `<C-x>` stops (`host.close`, so `ide.tabClosed`).
- lualine (`host/lualine.lua`): `{ fn, cond, agents_toolkit = true }`, the robot icon and the count; added to the front of
  `lualine_x` with `lualine.get_config()` and `lualine.setup()` at start, or on `User LazyLoad` of lualine.nvim;
  `require('agents_toolkit').lualine()` returns it; `setup({ lualine = false })` leaves it out (or takes it out).

### Sessions

The agent's buffer is renamed `agents-toolkit://<title>` (` (2)`, ` (3)` when taken) and the `term://` alternate buffer
the rename leaves is wiped; Snacks finds its terminals by `b:snacks_terminal` and its own table, not by name. LazyVim's
`'sessionoptions'` leave terminals out. With `terminal` in them a session can only hold `edit agents-toolkit://<title>`
(no command); reading such a name makes an inert placeholder, closed and wiped after SessionLoadPost. VimLeavePre
closes every agent. The tray's CLI also refuses a restored `run --launch`.

## Layout

- `plugin/agents_toolkit.lua`: the entry: `:AgentsToolkitLog`, `:AgentsToolkitPick`, `:AgentsToolkitToggle`, autostart.
- `loader/agents-toolkit-launcher.lua`: the loader the tray installs as `<data>/site/plugin/agents-toolkit-launcher.lua`.
- `lua/agents_toolkit/version.lua`: the version (2.1.0) and the protocol (1). `VERSION` holds the same version for the
  backend to read; a test checks that they agree.
- `lua/agents_toolkit/core/`: the logic, with no terminal, window or socket in it.
  - `rpc/`: line framing, message classification, errors, the peer (ids, timeouts, error answers, after-send actions).
  - `ide/`: the request parameters, the CLI check, the launch registry, `ide.open`, the helper (answers and
    notifications) and the connector (attach, retries).
  - The rest: constants, paths of every OS, the data folder, the endpoint, JSON helpers, the log, `placement.lua`.
- `lua/agents_toolkit/host/`: Neovim, LazyVim, Snacks and libuv behind the interfaces the core uses: `lazyvim.lua`,
  `tabs.lua`, `terminal.lua`, `workspace.lua`, `picker.lua`, `keys.lua`, `lualine.lua`, `session.lua`, `log_view.lua`,
  `transport.lua` (`vim.uv` pipes), `clock.lua` (`vim.uv` timers).
- `lua/agents_toolkit/init.lua`: wiring; `setup()`, `start()`, `stop()`, `status()`, `toggle()`, `pick()`, `count()`,
  `lualine()`, `show_log()`.
- `lua/agents_toolkit/autostart.lua`, `lua/agents_toolkit/health.lua` (`:checkhealth agents_toolkit`).
- `doc/agents-toolkit.txt` and `doc/tags` (regenerate with `nvim --headless --clean -c "helptags doc" -c q`; a test
  checks that they agree).
- `tests/`: the runner, a small harness, fakes (`fakes.lua`, `fake_snacks.lua`), `unit/` and `integration/`.

The tray installs the plugin into Neovim's `stdpath("data")`:

```
<data>/site/pack/agents-toolkit/start/agents-toolkit-launcher/   plugin/, lua/, doc/, loader/, VERSION (the package)
<data>/site/plugin/agents-toolkit-launcher.lua                a copy of loader/agents-toolkit-launcher.lua
```

Nothing at run time needs other files (a test checks every `require`; the loader requires nothing). The loader exists
for lazy.nvim: its `performance.reset_packpath` sets `'packpath'` to `$VIMRUNTIME`, so start packages never load, while
its reset `'runtimepath'` keeps `<data>/site` and lazy sources every entry's `plugin/` files. The loader returns at once
when `g:loaded_agents_toolkit` is set, returns quietly when the package is missing, adds the package to `'runtimepath'`
when it is not there (compared with `/` separators, case aside on Windows), and sources the package's
`plugin/agents_toolkit.lua`.

`require('agents_toolkit').setup(options)` takes `position`, `size`, `keys`, `lualine` (user-facing) and, for tests,
`quit` (what `ide.close` runs instead of `:qa`), `notify`, `endpoint`, `connect`, `clock`, `snacks` and `root` (with
both, `start()` runs without LazyVim).

## Tests

They run inside headless Neovim. The integration tests use real snacks.nvim from `.tests/snacks.nvim` (git-ignored):
`scripts/ci-linux.sh` clones it at `e620d0144be6c3fba16026e94a98d4a56d56f1d1` (the "stable" tag LazyVim pins, v2.32.0);
on a machine with LazyVim a copy of its own checkout works too
(`git -C <stdpath data>/lazy/snacks.nvim archive e620d01 | tar -x -C .tests/snacks.nvim`). Without it the Snacks steps
are skipped, and say so.

```sh
nvim --headless --clean -l tests/run.lua                # unit tests, then the integration tests in a new Neovim
nvim --headless --clean -l tests/run.lua unit           # unit tests only (fast)
nvim --headless --clean -l tests/run.lua integration    # integration tests only
nvim --headless --clean -l tests/run.lua unit picker    # tests whose name contains "picker"
```

The exit code is 0 when every test passed, else 1.

- **Unit tests** (`tests/unit/`) load the plugin from this folder and drive the core with fakes: a clock, a
  transport, a terminal host and a workspace (`tests/fakes.lua`). `snacks_spec.lua` drives the real terminal host on a
  fake Snacks (`tests/fake_snacks.lua`: the API of that commit, real windows and buffers, made-up jobs); `lazyvim_spec.lua`
  covers detection, project roots, the picker, the keys and lualine with a fake LazyVim, which-key and lualine.
- **Integration tests** (`tests/integration/`) run in a Neovim of their own.
  - `backend_spec.lua` copies the plugin as the tray does into a temporary pack folder and loads it from there, with real
    snacks.nvim and a fake `LazyVim` global (`support.FAKE_LAZYVIM`, per-buffer roots); sets `AGENTS_TOOLKIT_DATA` to a
    temporary folder; starts a fake backend on that folder's real channel, which names the channel and frames lines with
    its own code; opens a `<C-/>`-like shell terminal (`Snacks.terminal.focus(nil, { shell })`); and drives `ide.open`
    (into the panel beside the shell, with a Snacks terminal's window options although the editor has LazyVim's line
    numbers; a second agent beside the first), an `ide.open` during a prompt (answered after it), `ide.focus` after
    `hide()`, the picker,
    project roots in `ide.folders`, a dropped connection, a process that ends, `ide.close`, a session and VimLeavePre.
    The fake `agents-toolkit-cli` is a shell script that writes its folder and sleeps (macOS, Linux), or a copy of the
    running `nvim.exe` with its DLLs, run headless (Windows). `:qa` is replaced through `setup({ quit })`. On Windows the
    copied `nvim` prints `Caught deadly signal 'SIGHUP'` when the plugin stops it: its output, not a failure; the TUI
    step is skipped there (a headless Neovim on Windows passes a terminal job's output to its console).
  - `loader_spec.lua` runs child Neovims with homes of their own (`XDG_*`), the plugin installed as the tray does: a
    lazy.nvim-like startup (`vim.loader` on, plugins off, `'packpath'` = `$VIMRUNTIME`, lazy's `'runtimepath'` with
    snacks.nvim, the LazyVim global, every entry's `plugin/` sourced) loads the plugin through the loader and it
    attaches to a fake backend; plain Neovim (`-u NORC`) loads it once with the package on `'runtimepath'` once; a
    loader without the package does nothing; a lazy.nvim-like startup without the loader never loads the package.

## CI on Linux

`scripts/ci-linux.sh [version] [run.lua arguments]` downloads an official Neovim release for Linux (x86_64 or arm64)
into `.tests/`, clones snacks.nvim into `.tests/snacks.nvim` and runs the tests:

```sh
sh scripts/ci-linux.sh              # the latest stable release
sh scripts/ci-linux.sh v0.10.4      # the oldest supported line
```

A GitHub Actions step for the `plugins` job:

```yaml
      - name: Neovim plugin   # unit and integration tests in headless Neovim (0.10 and the latest stable)
        working-directory: plugins/nvim
        run: |
          sh scripts/ci-linux.sh v0.10.4
          sh scripts/ci-linux.sh stable
```
