# Test harness — plan

Automated end-to-end tests of the real app, the way the manual plans (`docs/testing/<os>/`) check it, but run by
Playwright against a test build, in a sandbox, with emulated agents and a local stand-in for the internet. The unit
tests keep covering the logic; the harness covers what only the running app shows and does.

## Goals

- **Isolated.** A run touches no real agent, account, network service or user file: every path, environment
  variable, URL, process and terminal the app uses comes from the sandbox.
- **Observable.** Every UI action — a person's or the engine's — is journaled with the control and its properties
  before and after; so is everything the app and the agents send outward (HTTP, the status-line command, launches,
  installs).
- **Automatable.** One action vocabulary drives the app: a Playwright test, a script, or an agent at the keyboard of a
  live test build.
- **Same build on every OS.** The engine lives in shared code (MAUI's visual tree), not in a head, so the Windows,
  Linux and macOS heads are driven alike.

## Parts

```
e2e  (Playwright, TypeScript)                       test build of the app (-p:TestEngine=true)
  specs ── fixtures: sandbox, app, hub, agents              ┌──────────────────────────────────────────┐
             │              │                               │ AgentsTray.TestEngine                    │
             │              └── JSON-RPC over pipe/socket ──┤  locators, actions, waits, journal,      │
             │                                              │  tree dump, screenshots, shell decorator │
             │                                              │ Core reads the machine from the sandbox  │
             ▼                                              └───────┬──────────────────────────────────┘
  hub (Node HTTP, one per test) ◄── feeds, installs, downloads ─────┤ (versions page, install, switch)
   /net      the hub's copy of the internet:                        │
             install sources and backends (services/hub/net)         │ starts through the sandbox terminal (wt)
   /sink     every request recorded, queryable by tests             ▼
   /control  the stand-ins' scripts ◄─────────────────────────  sandbox-emulator as claude / codex / agy,
                                                               wt, winget (e2e/sandbox/AgentsTray.Sandbox): write the
                                                               files the real ones write, call the status-line
                                                               command, talk to /net; the real npm uses /net
                                                               as its registry
```

### 1. Test engine — `frontend/maui/src/AgentsTray.TestEngine`

Compiled only into test builds (`-p:TestEngine=true`, which defines `AGENTS_TRAY_TEST_ENGINE`); a release build carries
none of it. The heads add it with `builder.UseTestEngine()` next to `UseAgentsTray`.

- **Locators**: a window (`card`, `history`, `settings`, `dialog`, `menu`) and an `AutomationId` inside it; repeated rows
  take the domain key (`tile:<subscription-id>`, `session:<id>`). A locator that matches nothing or more than one
  element fails with the window's tree in the error.
- **Actions**: `click` (primary / secondary, double), `fill`, `toggle`, `select`, `hover`, `scroll`, `key`; the tray
  (`tray.activate`, `tray.menu`, `tray.invoke <entry>`, `tray.state`), dialogs (`dialog.answer`), the folder picker
  (`picker.answer`), shortcut recording (`hotkey.record`, `hotkey.press`). A click runs what the control's own tap
  runs (its `TapGestureRecognizer` command or handler), on the UI thread, and is refused while the control is disabled
  or hidden, like a real click.
- **Queries and waits**: an element's properties (text, enabled, visible, selected, bounds, binding context type), the
  window list, the app state (settings and subscriptions as the app holds them, the card's snapshot), `waitFor` a
  locator state or a state predicate, with a timeout, evaluated on the UI thread.
- **Journal**: `ui-actions.jsonl` in the run's artifacts and streamed to the client. One line per action: sequence,
  time, origin (`user` | `engine`), window, `AutomationId`, element type, action, arguments, properties before and
  after; plus window opened / closed, menu shown (with its entries), dialog shown / answered, launch requested. Real
  input is caught by subscribing to the controls' own events (taps, text, toggles, selections) as elements join the
  visual tree, so a session recorded by hand reads like a script.
- **Diagnostics**: tree dump of a window (types, ids, texts, visibility, bounds), screenshots of a window (the
  `--screenshots` capture), the app's log lines since a mark.
- **Shell decorator**: wraps the head's `IPlatformShell` so the native parts become drivable and journaled: the tray
  menu's entries are recorded and invoked instead of shown, the folder picker and shortcut recording take the
  engine's answer, `FocusSession` is recorded. Dialogs go through an `IDialogs` port (today three calls to
  `DisplayAlertAsync` / `DisplayActionSheetAsync` in `AgentActions`) that the engine answers.
- **Control channel**: JSON-RPC 2.0, one JSON object per line, on a named pipe (Windows) or a Unix socket (macOS,
  Linux) given by `--ui-test-control <address>`; requests, answers, and journal notifications on one connection.

Switches: `--ui-test-control <folder>` (the engine listens on that folder's channel and announces its address in
`engine.json` there), `--ui-test-artifacts-dir <folder>`, `--ui-test-native` (keep the native menu, picker, dialogs and
shortcuts, for a person driving a test build). Scenarios live in the Playwright project; the app has no built-in
scenario list.

### 2. Sandbox

One folder per test. What environment variables can redirect, the harness sets in the app's environment: `HOME`,
`USERPROFILE`, `LOCALAPPDATA`, `APPDATA`, `XDG_*`, `TEMP`, and a `PATH` of the sandbox's `bin`, the tools a test asks for
(npm, WinGet) and the system folders, then the user's `Path` from the sandbox's user environment file, as Windows
composes it for a new process (no `CLAUDE_CONFIG_DIR`, `CODEX_HOME` or other variable of the real user). The rest comes from `sandbox.json`,
named by `AGENTS_TRAY_SANDBOX`, which processes started from the app inherit (the CLI that a status line runs, the
agents): the known folders (Windows' `GetFolderPath` ignores the environment), the user environment store (a file
instead of HKCU / shell profiles), URL prefixes redirected to the hub with every other URL blocked (feeds, downloads,
install scripts), absolute program paths started as stand-ins (macOS' `/usr/bin/osascript`), and no registry reads.
Agent processes count only when they carry `AGENTS_TRAY_SANDBOX` with the same value, so the scanner never sees a real
agent session on the machine.

The seam is `Machine` in Core (`Platform\Machine.cs`): `Host.HomeDirectory`, `AppPaths`, `LocatorFolders`,
`InstallEnvironment`, `UserEnvironments`, `SystemProcessLister`, `HttpText`, the install plans, `ProcessLauncher` and
`ProcessCommandRunner` read `Machine.Current`. It is this machine in every build; only a test build reads the sandbox
file (`SandboxFile`). The terminal needs no seam on Windows and Linux (`wt.exe` and `$TERMINAL` come from `PATH`); on
macOS `/usr/bin/osascript` is mapped. The token key store (Keychain / Secret Service through `security` /
`secret-tool`) is mapped the same way when the macOS and Linux runs need it.

### 3. Stand-ins — `e2e/sandbox/AgentsTray.Sandbox`

One .NET executable (`sandbox-emulator`, never in a release), copied as `claude`, `codex`, `agy`, `wt` or `winget` (its
personality from its file name), so the app finds, probes, starts and inspects real processes with the real names. The
tools: `wt` plays Windows Terminal (records the command line, starts the program without a window, input closed;
`xdg-terminal-exec` and `osascript` do the same on Linux and macOS and start the program as the leader of its own
process group, as a real terminal does: `setsid`, perl's `setpgrp` on macOS, so the CLI's runner stops its session);
`winget` plays WinGet for portable packages from the hub's copy of its source (the real one installs into the user's
own profile and registry). npm is the real one, with the hub as its registry. Each agent:

- answers `--version` from its own file: every build the hub serves ends with its version (`--help` is not needed,
  `KnownFlags` is the app's own table); installs itself and other versions as its installer does (`claude install
  <version>`, `agy install`), and updates itself where the real agent does (Claude's background updater, with its
  switches);
- signs in the way the app expects (`claude setup-token`, Codex's `auth.json`, agy's folder) without a browser;
- in a session, writes what the real agent writes and the app reads: Claude's `sessions/<pid>.json` with its own pid
  and start time (the app probes that the pid lives and started then) and its transcript
  `projects/<folder>/<session>.jsonl`; Codex's rollouts with rate limits (Codex is found by its process name, working
  folder, arguments and `CODEX_HOME`); agy's status records and `last_conversations.json` (agy also by process name);
  calls the status-line command from its settings like the real agent; and sends its "model" requests to `/cloud`,
  whose replies carry the limit headers;
- registers with `/control` (kind, pid, cwd, arguments, environment) and follows the script it gets: work for N s,
  go idle, set the context fill, rename the thread, exit.

### 4. Hub — `e2e/services/hub`

A Node HTTP server per test (the `hub` fixture):

- `/net/<host>/<path>`, the hub's copy of the internet. The install sources (`services/hub/net/sources`): the agents' install
  scripts and their downloads, the npm registry's documents and tarballs, WinGet's CDN source, GitHub's tag refs,
  release assets and winget-pkgs files; every download a build of the stand-in for the version asked for. The
  backends (`services/hub/net/backends`): Anthropic messages, the Codex responses API, agy's endpoints, with scripted replies,
  usage and limit headers.
- `/sink`: every request to the hub recorded (method, route, headers with secrets removed, body), queryable by tests
  and written to `sink.jsonl`.
- `/control`: the stand-in agents' registry and scripts.
- **Record mode** (opt-in, never in CI): a proxy in front of the real backends for real agents (`ANTHROPIC_BASE_URL`,
  Codex's base URL settings, an HTTPS proxy with the hub's own CA for the rest) that saves exchanges with secrets
  removed as fixtures, so the stand-ins and `/net` follow what the real agents send.

### 5. Playwright project — `e2e`

pnpm, `@playwright/test`, Node 24 (its built-in `node:sqlite` reads `agents-tray.db`; its npm is copied into sandboxes).
Global setup builds the test build and the stand-ins; fixtures give each test its own hub, a fresh sandbox with the
tools and agents it asks for, the app started in it with a connected engine client, and the hub's view of that
sandbox. Specs follow the manual plans' areas and IDs: `specs/NN-<area>/` holds the tests of
`docs/testing/<os>/NN-<area>.md`, each test tagged with its cases (`cases('SES-09')` → `@SES-09`, `@P1`); page
objects in `pages/`, the app under test as one client per OS (`services/clients`), the drivers of the hub, sandbox,
engine and agents in `services/`, plain functions in `helpers/`
(layout: [README.md](README.md#layout)). Each test keeps its artifacts: app and CLI logs, `ui-actions.jsonl`,
`sink.jsonl`, screenshots, and on failure the window trees and the sandbox's data folder.

## UI rules

Every control a test or the journal needs carries a stable `AutomationId`: lowercase kebab-case, named after its role,
never after translated text, a counter or a list index; repeated rows take the domain key. Renaming an id changes the
specs in the same commit. The ids and their windows are listed in `docs/testing/harness/ui-ids.md`.

## Phases

| Phase | Scope | Done when |
|---|---|---|
| 1 ✓ | Sandbox seam (`Machine`); engine: channel, locators, click / fill / toggle / select, waits, journal, input recorder, tree dump, screenshots, shell decorator, dialogs port; ids in the settings window; Playwright project, fixtures | `settings.spec.ts`: choose a language, OK, the database holds it; the journal lists every step and the window opened / closed; Windows |
| 2 ✓ | Claude emulator, `/control` + `/sink`, the `wt` stand-in, process scope; status line through the real CLI | `sessions.spec.ts`: New agent → wt → `agents-tray-cli run` → claude; the session appears on the card, goes working → idle, title and 40 % context show, the status record is saved, exit removes it (found and fixed: an opened card's first refresh waited for the closed card's 10 s tick) |
| 3 ✓ | `/net` (every HTTPS call of the app, the stand-ins and npm to the hub under its host), the three own-installer chains, the real npm with the hub as its registry, WinGet's stand-in and source, the versions page's feeds, builds that carry their version, Claude's `install <version>` and updater; ids on the versions page; the sandbox's user environment (installers' `Path`, freezes). Homebrew moves to phase 6 | `versions.*.spec.ts`: P1 `VER-01, 05, 12, 19, 36, 39` and P2 `VER-08, 09, 20, 21, 22, 25, 26, 27, 28, 29, 33, 34, 37, 38, 40` pass without network (found and fixed: the Codex stand-in read only quoted config values) |
| 4 ✓ | The backends' model calls with limits (Claude headers, Codex headers + `codex.rate_limits`, agy quota), telemetry recorded; sign-in: `claude setup-token`, `codex login`, agy's sign-in on start, with the hub's token endpoints; several subscriptions (token, Codex and agy folders); launch configurations reaching the agent's arguments and environment (registrations carry the environment, secrets hidden); ids on the card, its menus, the subscriptions and configurations pages and Recent | `subscriptions.spec.ts`, `configurations.spec.ts`: P1 `SUB-01, 09, 14, 26, 30, 33`, `CFG-01, 02, 09, 27` and P2 `SUB-24, 27, 28, 29, 32`, `CFG-28, 29, 30` pass |
| 5 ✓ | Codex and agy emulators, installed through their own scripts; each emulator sends what its agent sends ([agents.md](agents.md)) | `sessions.spec.ts`, `codex.spec.ts`, `agy.spec.ts`: each agent started from the card goes working → idle with its title and context; its install chain, model call, limits and telemetry are in the hub's records |
| 6 ✓ | Linux and macOS heads; CI job on the hosted runners: the stand-ins `xdg-terminal-exec`, `osascript`, `security`, `secret-tool`; the sandbox's `systemRoot` (no real `/usr/local`, `/opt/homebrew` in a test); macOS sandboxes under `/private/tmp` (socket path limit) and the test CLI in the data folder; the engine's `loaded` (first refresh) and `actionable` waits, system-closed windows left out; specs per OS (`lib/platform.ts`); the Linux container (`scripts/linux-docker.mjs`); `.github/workflows/e2e.yml` (not yet run on GitHub); sandboxes removed after use. Found and fixed: the Linux CLI was not copied beside a Debug build, the configuration editor's name bounced between GTK's entry and the view model, Claude's kept build was not recognised by its path, real machine folders reached the sandbox. Open: KNOWN-ISSUES L13 (CFG-28 on Linux), Antigravity's older builds off Windows (VER-21, 22) | Windows 30/30; Linux 27 + 3 skipped; macOS 28 + 2 skipped: every P1 case passes on all three |
| 7 ✓ | Record mode for real agents' traffic; fixtures from it: `pnpm record` (a reverse proxy on 127.0.0.1 the agents use as their base URL, streaming through, exchanges scrubbed into `.jsonl` fixtures); recording through headless Burp Suite Community with the recorder extension (`record/burp`: `record.sh`, `record.ps1`, the project settings) and `record/import.ts` (decoding, WebSocket sessions, account data redacted); `hub.replay(<fixture>)` ahead of every route; live recordings of the three agents in `e2e/recorded` (Linux; Claude Code and Codex also checked on Windows); their channels, sign-in and device identification in `agents.md` | `tests/record.spec.ts`: the scrubbing rules; a turn recorded through the recorder; a recorded exchange and the live Claude recording replay through `/net` to the Claude stand-in (reply and limits). `tests/record-import.spec.ts`: the importer |
| 8 ✓ | The manual plans' P1 cases that the harness can drive: the tests that already checked a case name it (`SES-01, 06, 09`, `CARD-04`, `CLI-02, 07`, `SET-01`); ids on the card's session actions, session count and Recent header, the session history (query, tabs, rows), the settings' breadcrumbs, Tiles, Folders, Session history and Keyboard shortcuts pages; the engine's `hover` and `tray.state` (the badge the icon shows); the Claude stand-in's `shell` step (a shell with a program under it); `lib/sessions.ts` (agents started by hand, finished sessions); specs for stopping and resuming a session, the history, the settings tree, search, OK, Cancel and shortcut recording, a second start, the import from 0.8.0, the badge. Found and fixed in the harness: a restarted app read the previous start's announcement; agents still running kept their sandbox from being removed; CFG-01 read the previous agent's table. Left manual: installing, updating and removing the app itself (`INS-02, 14`) and what only the OS shell shows — the icon in the notification area, the card's place and closing on a click elsewhere (`TRAY-01, 08, 09`, `CARD-01, 02`). P1: 35 of 42 automated | P1 `SES-18, 23`, `HIS-01, 05`, `SET-10, 14, 23, 25, 42`, `INS-23, 30`, `TRAY-03` pass: Windows 46/46, Linux 42 + 4 skipped (SET-42, the WinGet and older-Antigravity cases, CFG-28 for L13); macOS not run yet |
