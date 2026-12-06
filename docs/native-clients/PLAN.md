# Native clients — plan

Today Agents tray is one MAUI app with three heads (WinUI 3, Mac Catalyst, GTK 4 through a community backend). Each
head fights the framework for tray icons, borderless panels, placement and focus (`AGENTS.md`, Traps). The plan:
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
agents-tray-cli: statusline, run, switch, install, uninstall — asks the backend where it asks the app today
```

## Stages

| Stage | What | State |
|---|---|---|
| 1.1 | Repository layout: `backend/` (every project of today's app and its tests), `frontend/` (empty), `common/` (empty), `e2e/` (Playwright + the sandbox), `docs/` | done |
| 1.2 | The backend as a process of its own; the protocol and its client library in `common/` | step 1 (the API in-process) done; next: the backend host |
| 1.3 | Tests that pin the backend's behaviour through the protocol | after 1.2's API |
| 2 | Linux client on native libraries, the GTK head retired | — |
| 3 | macOS client on native libraries, the Catalyst head retired | — |
| — | Windows: keep the MAUI head as a client of the backend, or a native WinUI client | open, after 3 |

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
user's HKCU, DPAPI keys, Keychain and Secret Service. How it starts is decided in 1.2 (the stage's own question):

- started by the client when it is not running (one process per user, found through the lock and the socket), and
  ended by it or kept running; or
- an OS user agent: Task Scheduler at logon / a Run key (Windows), a LaunchAgent (macOS), a systemd user unit
  (Linux), so the CLI's `run` and the status lines find it without a client.

### Protocol (recommendation)

JSON-RPC 2.0 over the transports the app already has (`Core/Instance/Transports`: a named pipe open to the current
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
`libagents_tray_client.so` / `.dylib` / `agents_tray_client.dll` with a C header: open, call (JSON in, JSON out),
subscribe (callback), close, free. A C# client (a WinUI one, today's MAUI app, the CLI, the tests) uses the managed
assembly directly.

### Steps

1. **API in-process** (done). A backend facade the UI uses instead of the services: the same calls the protocol will
   carry, with serializable models only (no `IAgent`, `Stream`, `ILogger`, `AppPaths` across it). The UI keeps
   running in one process; unit tests and e2e stay green. Most of the work is here.
2. **Backend host.** `backend/src/AgentsTray.Backend` (an executable): the facade behind a JSON-RPC server on the
   instance transport; single instance and the CLI's `launch` move into it.
3. **Protocol and client.** `common/`: the schema, the C# client, the NativeAOT library and its header.
4. **Today's app as a client.** The MAUI app talks to the backend through the client; it is the first client and
   proves the protocol with the UI and the e2e suite unchanged.
5. **The CLI through the backend** (`run`'s launch settings), with its database fallback kept.

### Step 1 in detail — the API in-process

Projects:

- `common/AgentsTray.Protocol` (net10.0, references Domain only): the API the clients see. One interface per area —
  `ISessionsApi`, `ISubscriptionsApi`, `ISettingsApi`, `IInstallationsApi`, `ILaunchApi`, `IAppApi` — and
  `IBackendState` (the settings and subscriptions as last published, with `Changed`); `BackendException` with an error
  code (storage, token protection, network, not found, refused) in place of Core's exceptions; the protocol's JSON
  options. Every call is asynchronous (a remote call must not block the UI thread); the state is read synchronously
  from the mirror the backend keeps up to date.
- `backend/src/AgentsTray.Backend` (a library now, the process in step 2): the API over Core's services and the
  database — opening the state, the services' wiring, error translation; the made-up backend of a `--screenshots`
  run (today's `DemoData`, `DemoVersions`, `DemoInstallationService`), so screenshots go through the same API.
- Domain takes the models the API carries (sessions, usage, recent sessions, installs, feeds, plans as the client
  shows them, launch requests and outcomes, seed items, the settings draft) and the pure rules a client applies
  while editing (launch configuration checks and known flags, folder and version choices).

Sessions stay pulled in step 1: the UI's timer (10 s, 2 s with the card open) asks `sessions.scan`; the scan itself,
recent folders, history, stopping a session (the process tree) and housekeeping are the backend's. The UI ends with
no reference to `AgentsTray.Core.Services.*` or Persistence: an architecture test in UI.Tests checks it (Core's
platform, paths, logging and instance code stay allowed until step 2 moves the instance channel).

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

1. How the backend starts and ends (above).
2. The native clients' languages (stages 2 and 3): a garbage-collected stack is wanted; options to compare when
   stage 2 starts.
