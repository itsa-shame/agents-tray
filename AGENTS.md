# AGENTS.md — Agents Toolkit

What every change in this repository needs. Details live in `docs/` ([Further reading](#further-reading)); user
documentation and installation in `README.md`. Docs and code comments are English; the app speaks English and Russian.

## What this is

A tray app for coding agents (Claude Code, OpenAI Codex CLI, Google Antigravity CLI) on Windows, macOS and Linux. It
launches agents under several subscriptions, shows each subscription's 5-hour and weekly limits and lists every
running session. Agents can also run on a Debian or Ubuntu server reached over SSH.

| Process | What it does |
|---|---|
| Client, one per OS | Tray icon, card, history and settings windows; no logic of its own. Windows: WinUI 3 with NativeAOT; macOS: Swift (AppKit, SwiftUI); Linux: Python on GTK 4 + libadwaita |
| `agents-toolkit-backend` | One per user and data folder, started by a client, gone seconds after its last client. Sessions, subscriptions, installs, launches, settings (SQLite). Clients talk to it in JSON-RPC over a named pipe or a Unix socket |
| `agents-toolkit-cli` | The agents' status line; `run`, the session's runner in its terminal tab; install, switch and uninstall of an agent; `relay` and `attach` on a server; `mcp`, the MCP server through which an agent opens sessions of others ([docs/open-session](docs/open-session/PLAN.md)) |
| `agents-toolkit-server` | A server's part, started there by `relay` over ssh |
| IDE plugins | VS Code, JetBrains and LazyVim helpers that open an agent in the IDE's terminal |
| `ai-memory` | Not ours: the shared memory's store, downloaded when shared memory is turned on and run by the backend on a loopback port; a server runs its Linux build as a client ([docs/shared-memory](docs/shared-memory/PLAN.md)) |

Pictures: [docs/architecture](docs/architecture/README.md); the wire: [docs/protocol](docs/protocol/README.md).

## Layout

```
backend\      src\: Domain (models, no references) <- Core (logic, a service per feature) <- Persistence (SQLite,
              EF Core); MachineHost (one machine's work, here or on a server); Backend + BackendHost (the backend);
              ServerHost (agents-toolkit-server); Cli. tests\. AgentsToolkit.Backend.slnx
common\       Transport (local channels), Protocol (the API and its JSON-RPC), Client (the C# client of the backend);
              Directory.Build.props: build properties and the product's <Version>
frontend\     windows\, macos\, linux\: the clients; maui\: the retired MAUI UI library, the reference the clients
              port; AgentsToolkit.Frontend.slnx
e2e\          Playwright specs driving each client in a sandbox; sandbox\: stand-ins for the agents and tools
plugins\      vscode\, jetbrains\, nvim\: each a project with its own tests and README
scripts\      build, publish, package, install and deploy per OS
docs\         protocol, architecture, decisions, traps, design, plans, test plans, the e2e harness
```

Every .NET project is in one of the two solutions (shared ones in both); CI and scripts build projects by path.

## Build and test

```powershell
dotnet test backend\tests\AgentsToolkit.Domain.Tests              # also Core, Persistence, Backend, Cli
dotnet test common\AgentsToolkit.Protocol.Tests
dotnet test frontend\windows\tests\AgentsToolkit.WinUI.Tests -p:Platform=x64
dotnet test frontend\maui\tests\AgentsToolkit.UI.Tests            # also TestEngine.Tests
dotnet test e2e\sandbox\AgentsToolkit.Sandbox.Tests
dotnet test backend\tests\AgentsToolkit.Cli.IntegrationTests      # Docker
dotnet test backend\tests\AgentsToolkit.Remote.IntegrationTests   # Docker + OpenSSH, ~65 min
dotnet build frontend\windows\src\AgentsToolkit.WinUI -p:Platform=x64
cd e2e; pnpm install; pnpm test                                # end-to-end
```

```bash
(cd frontend/linux && .venv/bin/python -m pytest && .venv/bin/python -m pyright)
(cd frontend/linux && .venv/bin/python -m ruff check && .venv/bin/python -m ruff format --check)
swift test --package-path frontend/macos                       # on the Mac
bash frontend/macos/scripts/build-app.sh <folder> debug        # AGENTS_TOOLKIT_TEST_BUILD=1: the e2e build
(cd plugins/vscode && npm ci && npm test && npm run test:integration)   # Node 22+
(cd plugins/jetbrains && ./gradlew test buildPlugin)                    # JDK 17+ as JAVA_HOME
(cd plugins/nvim && nvim --headless --clean -l tests/run.lua)           # Neovim 0.10+
```

Installs, packages, screenshots and remote agents from a Debug run:
[docs/testing/development.md](docs/testing/development.md).

- The macOS client builds only on a Mac; the Linux client's GTK parts run only on Linux.
- Tests with Windows paths in their data carry `[Trait("Paths", "Windows")]`; Linux and macOS run Core, Persistence
  and UI tests with `--filter "Paths!=Windows"`.
- Tests that run real processes get generous limits (30 s); a time window uses a fake `TimeProvider`.
- Test data uses neutral names and paths (`C:\Users\user`, `/home/user`, `D:\Projects\site`, made-up ids).
- Ask before tests that drive the desktop (mouse, focus, full-screen screenshots); capture only the card.
- A feature change updates its cases in all three manual test plans (`docs/testing/<os>/`).
- A settings schema change adds a migration and raises `AppDatabase.SchemaVersion` to the number of migrations:

  ```powershell
  dotnet tool restore
  dotnet ef migrations add <Name> --project backend/src/AgentsToolkit.Persistence --startup-project backend/src/AgentsToolkit.Persistence --output-dir Migrations
  ```

## Conventions

- Commit only when asked; no AI attribution lines. Ask before changing system or Claude Code settings beyond the
  status line.
- Keep `README.md`, `docs/` and this file in step with the code. This file stays short: details go to `docs/`,
  decisions to `docs/decisions.md`, traps to `docs/traps.md`.
- `TreatWarningsAsErrors` is on for every .NET project.
- One top-level type per file, named after it; the namespace follows the folder.
- Member order: properties, fields (constants and statics with them), constructors, finalizer / `Dispose`, methods.
  Files are brought to this order when touched.
- Core: a feature lives in `Services\<Feature>\` (service and interface at the top, `Abstractions\`, `Models\`,
  `Helpers\`, a folder per group of the rest); platform, paths, IO, processes, instance and logging stay at Core's
  top. What differs per agent is a part the agent hands out (`IAgent`), so no service branches on the agent's kind.
  Core returns values and kinds; the clients word them. Tests mirror the folders.
- Core reads the machine through `Machine.Current` wherever an environment variable cannot redirect the read (known
  folders, registry, URLs, absolute program paths, the process list), or the e2e sandbox leaks onto the real machine.
- Backend: a feature folder in `AgentsToolkit.Backend` holds its API class, its server part (`ServerMachine<Feature>`)
  and what only it uses. What a machine does is `AgentsToolkit.MachineHost`'s; a new contract call goes into the
  interface, `Local\`, `MachineProtocol` with its endpoint, `Remote\` and `docs/protocol/relay.md`.
- A JSON-RPC method is an endpoint class in its feature's `Endpoints\`, named after the protocol constant
  (`SubscriptionsRename` → `SubscriptionsRenameEndpoint`), reading its parameters by name and making one call; found
  by reflection. A new client method: the constant, the API method, the endpoint, the client's call, `docs/protocol`.
- A protocol change updates the C# side, `docs/protocol` and the macOS and Linux clients (models, fixtures) in the
  same change. Texts, marks and launch rules the Swift and Python clients copy are kept in step by hand.
- MAUI UI library and Windows client: a window or shared layer is a component in `Components\<Component>\` (views,
  `ViewModels\`, `Models\`, `Helpers\`); shared parts in `Common\`, the look in `Design\`, texts and styles in
  `Resources\`; one XAML prefix per namespace. Colours and sizes are tokens, never written into a view.
- The Linux client follows `frontend/linux/README.md`: port, don't redesign; immutable data; pyright strict; no gi
  below `ui/`, `tray/`, `platform/` and `app.py`.
- A control tests or the journal need carries an `AutomationId` by `docs/testing/harness/ui-ids.md`; renaming one
  changes the specs in the same commit.
- An IDE plugin change raises its version and `IdeHelpers.Version` together.
- Releases: tags `win/X.Y.Z`, `linux/X.Y.Z`, `mac/X.Y.Z` equal to `<Version>` build into one GitHub release
  `vX.Y.Z`. CI runs only for tags and manual runs; tests run locally before a tag. Add the version's section to
  `CHANGELOG.md` first: the release shows it.

## State outside the repository

`<data>` is `%LOCALAPPDATA%\AgentsToolkit`, `~/Library/Application Support/AgentsToolkit` or `~/.local/share/AgentsToolkit`
(`AgentsTray` where Agents Tray was installed before: [traps](docs/traps.md#the-old-name)):
the settings database, logs, subscription folders, status records, the shared memory's store, the shared toolkit's set,
its history and backups. The app also writes the agents' settings (status line, update freezes, the shared memory's MCP server and
hooks), the connected subscriptions' skills, rules, subagents and MCP servers while the shared toolkit is on, and, on
a server it set up, a service user and a root helper. A test must never reach the real agent folders: an in-process backend takes scratch
ones through `BackendOptions.Agents`. Never commit any of it; never
reset it without asking. Full list: [data-flow.md](docs/architecture/data-flow.md#files-outside-the-repository).

## Traps

Full list: [docs/traps.md](docs/traps.md).

- A Debug build of the Windows client copies the CLI, the backend and Mutagen's ssh shims beside the app; a stale CLI
  there answers "Unexpected argument".
- WinUI with NativeAOT: whatever reaches WinRT is a partial, non-generic class of the project (lists through
  `controls:Ui.Items`, commands `RelayCommand`); x:Bind binds static properties, not constants.
- XAML resources keep their types: a column width is a `GridLength` resource, not an `x:Double`.
- Marks and icons go through `SvgPathData.Simplify`: an SVG arc a hair short of its radius crashes Direct2D.
- `Machine` exists twice (Core's platform `Machine`, Domain's server `Machine`): alias one.
- Source-generated JSON and positional records: an init-only property missing from the JSON arrives as null.
- Windows OpenSSH may crash at exit and lose the exit code: commands that matter print it (`RemoteCommand.Reporting`).
- The Linux client settles GTK's backend and renderer before anything imports `Gtk`.
- Git Bash: GNU tar needs `/c/…` paths; `/…` arguments to Windows programs need `MSYS_NO_PATHCONV=1`.
- Windows PowerShell 5.1: `$PSScriptRoot` is empty in parameter defaults.

## Further reading

| Where | What |
|---|---|
| `docs/architecture/` | the parts in pictures, the data flow and files outside the repository, each client's shell |
| `docs/protocol/` | the backend's JSON-RPC, the runner, the relay to a server, the IDE helpers |
| `docs/decisions.md`, `docs/traps.md`, `docs/design.md` | why things are so, what cost time once, the look |
| `docs/testing/` | manual test plans per OS, the e2e harness, `development.md`, `KNOWN-ISSUES.md` |
| `docs/<change>/PLAN.md` | plans and measurements of the larger changes |
| `frontend/linux/README.md`, `plugins/*/` | the Linux client's and the plugins' own setup and conventions |
