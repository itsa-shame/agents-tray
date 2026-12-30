# Native clients — plan

Agents Toolkit was one MAUI app with three heads (WinUI 3, Mac Catalyst, GTK 4 through a community backend); each OS now
has a native client: WinUI 3 without MAUI on Windows (stage W), Python on GTK 4 on Linux (stage 2), Swift on macOS
(stage 3). Each head fought the framework for tray icons, borderless panels, placement and focus (`docs/traps.md`).
The plan:
keep the logic in one .NET backend, and give each OS a native client that talks to the backend through one protocol.

```
frontend/linux (GTK 4)     frontend/macos (AppKit)     frontend/windows
          \                         |                         /
           +--- client library (common/): protocol client, C ABI: .so / .dylib / .dll + header
                                    |
                     local socket: named pipe (Windows) | Unix socket (macOS, Linux), one per user
                                    |
backend: per-user process — Domain + Core + Persistence: scans, history, subscriptions, settings, installations,
         launches; owns the data folder, the database and the single-instance lock
agents-toolkit-cli: statusline, run, switch, install, uninstall — asks the backend where it asks the app today
```

## Stages

| Stage | What | State |
|---|---|---|
| 1.1 | Repository layout: `backend/` (the backend's projects and tests), `frontend/` (the clients: `maui/` today's MAUI client, after 1.2 talks to the backend only through `common/`), `common/` (Transport, Protocol, Client), `e2e/` (Playwright + the sandbox), `docs/`; one solution each for `backend/` and `frontend/` | done |
| 1.2 | The backend as a process of its own; the protocol and its client library in `common/` | done, except the schema file and the C library (with the first native client) |
| 1.3 | Tests that pin the backend's behaviour through the protocol | after 1.2's API |
| 2 | Linux client on native libraries, the GTK head retired | done: Python, PyGObject on GTK 4 + libadwaita (`frontend/linux`), see `linux.md` (its e2e run on the test VM still open) |
| 3 | macOS client on native libraries, the Catalyst head retired | done: Swift, AppKit + SwiftUI (`frontend/macos`), see `macos.md` |
| W | Windows client on WinUI 3 without MAUI (`frontend/windows`), the MAUI Windows head retired | done, see below |

## 1.2 — the backend process (proposal)

### What moves into the backend

Everything the UI asks of Core today, plus the loops it runs over it:

- the sessions scan (TrayController: every 10 s, every 2 s while the card is open) — the backend scans and pushes
  a snapshot when it changes; a client says when its card is open;
- history (recent sessions, recent folders, the history window's list), pins;
- subscriptions (add with a token or a folder, rename, default, remove, delete a folder, seed choices);
- settings (`AppState`, every `ISettingsService` change, the draft's Apply), saved before they are published;
- installations (snapshot, scans, feeds, plans, freeze);
- launches (terminals: run, setup-token, install, switch, uninstall, open a folder) and stopping a session;
- single instance and the instance channel the CLI asks (`launch`), housekeeping, logs (`backend-*.log`).

What stays in a client: windows, the tray icon (drawn from the sessions the backend sends), menus, global shortcuts,
the OS's dialogs, bringing a session's terminal forward (UI Automation, AppleScript, the compositor: the desktop's
business), and the texts it shows (the backend sends domain data).

### Process model

The backend runs as the user, never as a system service: it opens terminals in the user's session and reads the
user's HKCU, DPAPI keys, Keychain and Secret Service. Decided: `agents-toolkit-backend`, an executable of its own, started
by the tray app when its channel is not there (one per user and data folder: `<data>/backend/backend.lock`, its
channel beside it), ended when the tray asks on its exit or a few seconds after its last client went. The CLI never
starts it: without one, `run` reads the database as before. An OS user agent (Task Scheduler, a LaunchAgent, a systemd
user unit) can start the same executable later without a change to it.

### Protocol (recommendation)

JSON-RPC 2.0 over the transports the app already had (now `common/AgentsToolkit.Transport`: a named pipe open to the current
user on Windows, a 0600 Unix socket on macOS/Linux), one message per line:

- requests for actions and reads (`subscriptions.rename`, `settings.apply`, `installations.planSwitch`, …);
- server notifications for state (`state.changed` with the settings and subscriptions, `launch.scriptFailed`);
  the sessions are asked for (`sessions.scan`) on the client's own timer, as the card does today;
- `hello` first: protocol version and capabilities, so an older client meets a newer backend with a clear error;
- the schema in `common/protocol` (JSON Schema / OpenRPC) is the source of truth; the C# models and the client
  library's headers come from it, and a test fails when the backend's handlers and the schema disagree.

Why not gRPC: a strong schema and code generation, but HTTP/2 over pipes, large native dependencies for a GTK client
and a C ABI that would wrap C++ anyway. The test engine already speaks JSON-RPC over these transports.

### Client library

The C# client (transport, framing, request/response matching, notifications, reconnect) compiled with NativeAOT into
`libagents_toolkit_client.so` / `.dylib` / `agents_toolkit_client.dll` with a C header: open, call (JSON in, JSON out),
subscribe (callback), close, free. A C# client (a WinUI one, today's MAUI app, the CLI, the tests) uses the managed
assembly directly.

### Steps

1. **API in-process** (done). A backend facade the UI uses instead of the services: the same calls the protocol will
   carry, with serializable models only (no `IAgent`, `Stream`, `ILogger`, `AppPaths` across it). The UI keeps
   running in one process; unit tests and e2e stay green. Most of the work is here.
2. **Backend host** (done). `backend/src/AgentsToolkit.BackendHost` (`agents-toolkit-backend`): the API behind a JSON-RPC
   server (`Backend/Rpc`) on a local channel (`common/AgentsToolkit.Transport`, moved out of Core); the CLI's `launch`
   question moved into it (`launch.settings`), the app's instance channel keeps show / exit.
3. **Protocol and client** (done, but the schema and the C library). `common/AgentsToolkit.Protocol`: the method names,
   the JSON of every model (round-trip tests), the RPC connection; `common/AgentsToolkit.Client`: `RemoteBackend`, the
   backend started on demand, a backend of another protocol or build restarted, a lost connection made again. The
   schema file (OpenRPC / JSON Schema) and the NativeAOT library with its header come with the first native client.
4. **Today's app as a client** (done). The MAUI app talks to the backend through the client only; a screenshot run
   starts a made-up backend (`--demo`) in a folder of its own.
5. **The CLI through the backend** (done): `run` asks `launch.settings`, the database when no backend answers.

### Step 1 in detail — the API in-process

Projects:

- `common/AgentsToolkit.Protocol` (net10.0, references Domain only): the API the clients see. One interface per area —
  `ISessionsApi`, `ISubscriptionsApi`, `ISettingsApi`, `IInstallationsApi`, `ILaunchApi`, `IAppApi` — and
  `IBackendState` (the settings and subscriptions as last published, with `Changed`); `BackendException` with an error
  code (storage, token protection, network, not found, refused) in place of Core's exceptions; the protocol's JSON
  options. Every call is asynchronous (a remote call must not block the UI thread); the state is read synchronously
  from the mirror the backend keeps up to date.
- `backend/src/AgentsToolkit.Backend` (a library now, the process in step 2): the API over Core's services and the
  database — opening the state, the services' wiring, error translation; the made-up backend of a `--screenshots`
  run (today's `DemoData`, `DemoVersions`, `DemoInstallationService`), so screenshots go through the same API.
- Domain takes the models the API carries (sessions, usage, recent sessions, installs, feeds, plans as the client
  shows them, launch requests and outcomes, seed items, the settings draft) and the pure rules a client applies
  while editing (launch configuration checks and known flags, folder and version choices).

Sessions stay pulled in step 1: the UI's timer (10 s, 2 s with the card open) asks `sessions.scan`; the scan itself,
recent folders, history, stopping a session (the process tree) and housekeeping are the backend's. The UI ends with
no reference to `AgentsToolkit.Core.Services.*` or Persistence: an architecture test in UI.Tests checks it (Core's
platform, paths, logging and instance code stay allowed until step 2 moves the instance channel).

## W — the Windows client (WinUI 3, no MAUI)

Why: the MAUI head is the heaviest process of the app (about 340 MB private, 190 MB private working set with the card
closed: WinUI's XAML, the GPU stack, MAUI's own layer, the JIT and the .NET runtime). A WinUI 3 app without MAUI,
published with NativeAOT, keeps WinUI and drops MAUI, the JIT and most of the runtime.

Decided:

- `frontend/windows/src/AgentsToolkit.WinUI` (`agents-toolkit.exe`; not `AgentsToolkit.Windows`, which would hide WinRT's
  `Windows.*`), tests in `frontend/windows/tests`, both in
  `AgentsToolkit.Frontend.slnx`. Windows App SDK 2.x, unpackaged (`WindowsPackageType=None`), the SDK carried in the app
  (`WindowsAppSDKSelfContained`), x64.
- The client copies what it needs from `frontend/maui/src/AgentsToolkit.UI` (view models, texts, formatting, the drawing
  math of `Design`, the menu model) instead of sharing a library with it: the MAUI client keeps serving macOS and Linux
  unchanged until stages 2 and 3 replace it, and the copy is free to drop MAUI's types (`Command`, `Window`, `Page`,
  `Dispatcher`) for its own.
- From the Windows head it takes the plain Win32 and WinUI code: the tray icon, the popup menu, global hotkeys and the
  recorder, terminal focus, screen geometry, theme, DWM styling.
- NativeAOT: the trim and AOT analyzers are on from the first commit (warnings are errors), `PublishAot` comes as soon
  as the tray and the card work, and the memory is measured against the MAUI head before the rest is written. This
  needs the protocol's JSON on source generation (a `JsonSerializerContext`, named parameter records instead of
  anonymous objects) and UI Automation through COM interfaces instead of the managed `System.Windows.Automation`.
- Bindings are `x:Bind` only (compiled, no reflection); MAUI's triggers become view-model properties or visual states.
- The test engine keeps its protocol (methods, locators by AutomationId, window names, the journal) so the e2e specs run
  unchanged against the new client.

| Step | What | State |
|---|---|---|
| W1 | Project, backend connection, single instance, tray icon and menu, hotkeys, the card; the protocol on source-generated JSON; `PublishAot`; memory measured against the MAUI head | done: 72 MB private working set at rest against MAUI's 128 (82 against 136 with the card open), same machine, fresh starts |
| W2 | Card menus, tips, the history window, dialogs, the folder picker | done (card menus are WinUI menu flyouts) |
| W3 | The settings window | done |
| W4 | The test engine for WinUI; the e2e suite green on Windows (host and VM) | done on the host (46 of 46); not run on a VM |
| W5 | Publish, package, deploy and CI build the new client; the MAUI Windows head removed; docs | done; CI not run yet |

## 1.3 — tests

- contract tests per method: the backend in-process behind a real socket, the C# client against it;
- the C library from a small C program (open, call, subscribe) on each OS in CI;
- the e2e suite green on Windows, macOS and Linux with the app as a client of the backend.

## Decided

- Protocol: JSON-RPC 2.0 over the instance transports.
- The backend sends domain data; each client words and formats it (today's MAUI app keeps its `CardRows`,
  `SessionTooltips`, `Formatting`, `Texts`).
- Stage 1 keeps the three MAUI heads: they only start talking to the backend over JSON-RPC.

## Open questions

1. The native clients' languages (stages 2 and 3): a garbage-collected stack is wanted; options to compare when
   stage 2 starts.
