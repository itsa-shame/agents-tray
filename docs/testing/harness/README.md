# End-to-end harness

Playwright tests that start a **test build** of the app in a **sandbox** and drive it through the **test engine** compiled
into it. The plan and what is still to come: [PLAN.md](PLAN.md). The controls' ids: [ui-ids.md](ui-ids.md). Remote agents'
servers in the sandbox (ssh, tmux and Mutagen stand-ins, fake servers): [remote.md](remote.md).

## Run

Needs the .NET 10 SDK (no workload) and Node 24 with pnpm; on macOS also Swift 6 from Xcode or its Command Line Tools
for the Swift client; on Linux the Python client's distribution packages: Python 3 with PyGObject 3.50+, GTK 4 and
libadwaita, on Debian/Ubuntu `python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1`.

```powershell
cd e2e
pnpm install
pnpm test                      # builds the test build first (scripts/build-app.mjs), then runs every spec
$env:E2E_SKIP_BUILD='1'; pnpm test   # reuse the last test build
pnpm report                    # the HTML report of the last run
pnpm test:smoke                # the tests of the P1 cases (--grep @P1); test:regression: P1 and P2
pnpm exec playwright test --grep '@SES-09'   # the tests of one case
pnpm cases                     # which cases of this OS's plan the specs check (runs nothing)
```

On Linux from any OS with Docker: `node scripts/linux-docker.mjs [playwright arguments]` builds the image
(`e2e/docker/linux`: Ubuntu 26.04 as on GitHub's runners, the Python client's packages, Xvfb, D-Bus, Node 24,
`dotnet-stack`), copies the
working tree into one kept container, builds there and runs the specs under Xvfb in a D-Bus session; the results come
back to `test-results-linux/` (`--shell` opens a shell instead). On a Linux desktop or a Mac, `pnpm test` as above; on
macOS start it from a terminal of the logged-in session (an app started over SSH cannot reach the WindowServer). CI:
`.github/workflows/e2e.yml`, run by hand only (Actions → e2e → Run workflow, or `gh workflow run e2e.yml -f os=win`):
any of the three OSes or all; hosted runners' minutes are billed, macOS's at about ten times Linux's. GitHub offers the
manual run once the workflow is on the default branch.

`AGENTS_TOOLKIT_E2E_APP=<path to agents-toolkit[.exe]>` runs a test build from elsewhere (a published one). Tests run one at a
time: each starts its own app, but the tray, the windows and the focus belong to one desktop. The app shows its tray
icon and windows while a test runs; the first start after a rebuild takes longer on Windows (new files are scanned).

A test's sandbox is removed after it, and the run's folder at exit (what a failure needs is copied first). Each test's
folder in `test-results/` keeps `engine/ui-actions.jsonl` (the journal), `engine/sink.jsonl` (what reached
the hub), `engine/app-output.log`, the app's logs (attached to the report) and, on failure, `engine/trees.json` and
`engine/data/` (the sandbox's data folder).

## Layout

The specs say what is checked; page objects drive the app's windows; services drive everything around the app;
helpers are plain functions; fixtures put them together for each test.

| Folder | Holds |
|---|---|
| `specs/NN-<area>/` | the tests of one area of the manual plans (`docs/testing/<os>/NN-<area>.md`: `01-install` … `10-robustness`), a spec file per feature; `specs/harness/` the harness's own tests (record mode) |
| `fixtures/` | `test` and `expect` for the specs (`fixtures/index.ts`): the harness's fixtures (`hub`, `sandbox`, `app`; the options `agents`, `tools`, `signedOut`, `remote`; for remote agents `server`, `backend` and `api`, [remote.md](remote.md)), the page objects (`card`, `history`, `settings`, `installations`, `configurations`, `subscriptions`, `machines`, `addMachine`, `cleanMachine`, `folderReview`), and what a test keeps afterwards |
| `pages/` | page objects of the app's windows: `card/` (the card and its Claude form), `history/`, `settings/` (the window with its tree, search, breadcrumbs, OK / Apply / Cancel and the small pages; Installations, Configurations, Subscriptions and Machines on their own), remote agents' `machines/` (Add machine, Clean, a run's steps) and `folders/` (a folder's review) — locators by the ids of [ui-ids.md](ui-ids.md) and the actions a person takes there |
| `services/` | what the tests drive besides the UI: `engine/` (protocol 1: the JSON-RPC client, its locators and values), `clients/` (the app under test, one module per OS: see Clients below), `hub/` (the hub and the emulators' handles; `net/` its copy of the internet: `backends/` the agents' model APIs, `sources/` the install sources, replay, the emulator builds), `sandbox/` (the folder tree, its environment, the package managers, the terminal and key-store stand-ins, what a person runs in a terminal), `agents/` (the agent specs, the installs, sessions started by hand), `remote/` (fake servers, the remote stand-ins in the sandbox, the API helpers), `backend/` (the backend alone as a JSON-RPC client) |
| `helpers/` | plain functions over files and processes: the settings database, logs, status records, the hub's net records, this OS's paths and command lines, waits, the plans' case catalog (`cases.ts`, `plan-catalog.ts`) |
| `data/` | test data: the launch presets, Claude's status-line state |
| `reporters/` | `cases-coverage.ts`: the plans' cases the specs check (`pnpm cases`) |
| `setup/`, `scripts/`, `record/`, `recorded/`, `docker/` | the global setup (builds the test build), the build and container scripts, record mode, the live recordings, the Linux image |

## Test build

`dotnet build <head> -p:TestEngine=true` (see `common/Directory.Build.props`) defines `AGENTS_TOOLKIT_TEST_ENGINE`, adds
`frontend\maui\src\AgentsToolkit.TestEngine` to the head and builds into `bin\test-engine` / `obj\test-engine`, apart from the ordinary
build. The CLI must be restored with the same property first; `e2e/scripts/build-app.mjs` does both and publishes
the sandbox's stand-ins (`e2e\sandbox\AgentsToolkit.Sandbox`) as one single-file executable into `e2e/.build/sandbox`. A Debug
build of the Windows and Linux heads copies the CLI beside the app (`CopyCliNextToApp` in `frontend/maui/src/AgentsToolkit.App.props`);
the Mac bundle carries no helper in Debug, so on macOS the script also publishes the test CLI (`e2e/.build/cli`)
and the harness installs it into each sandbox's `<data>/bin`, where the app's helper setup puts it. Without
`--ui-test-control` a test build runs like a release one; a release build has neither the engine nor the sandbox.

The Linux client is Python (`frontend/linux`) and its engine is the package `agents_toolkit/testengine`, a port of the C#
one (same protocol, methods and journal). `scripts/stage-linux-client.sh --test-engine e2e/.build/linux-app` copies the
client with that package; a release (`package-linux.sh`, `install-linux.sh`) stages it without, and a client without the
package started with `--ui-test-control` logs a warning and runs undriven. `build-app.mjs` then publishes the CLI and the
backend with `-p:TestEngine=true` (Debug, framework-dependent) into the same folder, so the test build is
`e2e/.build/linux-app/agents-toolkit`, the CLI beside it.

## Sandbox

`e2e/services/sandbox/sandbox.ts` makes one folder per test under the temp folder (on macOS under `/private/tmp/at-e2e` with short
names: a Unix socket's path is limited to 104 bytes there, and the app's instance socket lies deep in the data folder): `home` (with `AppData\Local` and
`AppData\Roaming`), `programs`, `tmp`, `bin` (first on `PATH`; the harness's stand-ins go there), `c` (the engine's
control folder), `sandbox.json` and `user-environment.json`. The app starts with an environment built from scratch: the
few system variables a GUI process needs, the sandbox's folders, `PATH` of `bin`, the tools' folders and the system
folders, and `AGENTS_TOOLKIT_SANDBOX=<sandbox.json>`. What variables cannot redirect, Core reads from that file through
`Machine` (`backend\src\AgentsToolkit.Core\Platform\Machine.cs`, `SandboxFile.cs`):

| Key | Stands in for |
|---|---|
| `home`, `localAppData`, `appData`, `programFiles` | the known folders (Windows' `GetFolderPath` ignores the environment) |
| `userEnvironment` | HKCU\Environment, `~/.zprofile`, `environment.d` (Settings › Freeze updates) |
| `urls` + `blockOtherUrls` | the feeds, downloads and install scripts: prefixes mapped to local stand-ins, every other URL refused |
| `programs` | absolute program paths: macOS `/usr/bin/osascript`, mapped to the stand-ins in `bin` |
| `systemRoot` | `/` for the system-wide folders the app looks into on macOS and Linux (`/usr/local/bin`, `/opt/homebrew`, `/var/lib/dpkg`): the sandbox's empty `system` folder, so a real agent or package manager there stays out |
| `urls` from the harness | `https://` → `<hub>net/`: every HTTPS call of the app reaches the hub under its own host |
| — | registry reads are off; only processes with the same `AGENTS_TOOLKIT_SANDBOX` count as agents |

On macOS and Linux the sandbox's `PATH` keeps the system folders (`/usr/bin`, `/bin`, `/usr/sbin`, `/sbin`): what a
machine has there — a distribution's `npm` in `/usr/bin` — the app finds too. A step that needs such a program missing
checks `systemProgram(name)` (`helpers/platform.ts`) and is left out with a `not checked` annotation where it is there
(VER-37 on a desktop Ubuntu with the distribution's Node.js). Windows' sandbox `PATH` has only `System32`.

`user-environment.json` is the user's own variables, as Windows keeps them in HKCU\Environment: what an installer adds
(`Path`) and what a freeze writes (`AGY_CLI_DISABLE_AUTO_UPDATE`). A process the harness starts later — the app, an
installer, npm — gets them the way a process started from the desktop does: the user's variables over the machine's, the
user's `Path` after the machine's `PATH` (`processEnv`); a process already running keeps its own.

Package managers a test asks for (`test.use({ tools: ['npm', 'winget'] })`, or implied by its agents) are put in place by
`services/sandbox/tools.ts`:

| Tool | In the sandbox | Notes |
|---|---|---|
| npm | the real npm: a copy of the Node.js the harness runs on (made once per run), `<programs>\nodejs` a junction to it, `%APPDATA%\npm` the global prefix | `~/.npmrc` makes the hub its registry (`<hub>net/registry.npmjs.org/`) and turns the update check off; cache and logs in the sandbox's app data |
| WinGet | the sandbox emulator as `%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe`, `…\WinGet\Links` on PATH | the real WinGet cannot be kept in a sandbox: it installs into the user's own profile and registry, and a source of one's own needs administrator rights and HTTPS |

## Hub

`e2e/services/hub/hub.ts`: one local HTTP server per test (the `hub` fixture), reached by every program in the sandbox
through `AGENTS_TOOLKIT_HUB`. It keeps every request in `records` (secret headers left out) and writes them to
`sink.jsonl` after the test.

| Route | Who calls it | What for |
|---|---|---|
| `POST /control/agents` | an emulator as it starts | registers it (kind, pid, session id, folder, arguments, subscription, whether a token was given, its executable, its environment with variables named like secrets — `TOKEN`, `KEY`, `SECRET`, `PASSWORD`, `CREDENTIAL`, `COOKIE` — read as `<set>`; never a token); answers its id and the steps queued for its kind |
| `GET /control/agents/<id>/commands` | the emulator, in a loop | the next steps (held up to 15 s; 204 when none) |
| `POST /control/agents/<id>/events` | the emulator | `done` for each step, with its result |
| `POST /sink/<kind>` | a stand-in | something sent outward: `terminal` (the command line the app gave `wt.exe`), `input` (what was typed into an emulated agent's session: a paste's text, or an Enter) |
| `/net/<host>/<path>` | the app, the stand-ins, npm, the install scripts | the hub's copy of the internet: `https://H/P` goes to `/net/H/P` (the sandbox's URL rewrite for the app, `Cloud` in the stand-ins, `~/.npmrc` for npm). `services/hub/net/sources`: the install sources — the agents' installers and downloads (`installs.ts`, `installScripts.ts`), the npm registry (`npm.ts`), WinGet's source (`winget.ts`), GitHub (`github.ts`: Codex's tags and assets, winget-pkgs); `services/hub/net/backends`: the agents' backends (`anthropic.ts`, `openai.ts`, `google.ts`); anything else is a recorded 404 |

What each agent installs from and sends, and what of it is reproduced: [agents.md](agents.md).

In a test: `hub.waitForAgent('claude')` → an `AgentHandle` (`info`, `events`, `send(step)` waits for `done`,
`post(step)` does not), `hub.queueFor(kind, steps)` before the agent starts, `hub.sink('terminal')`,
`hub.net(host?, pathPrefix?)` for what reached the internet (`helpers/net.ts`: `netCalls`, `netBodies`),
`hub.terminalRequests()` for the command lines the app gave the terminal, and
`hub.backends` — the limits, quota, plan, and the versions each channel publishes (`latestVersion`, Claude's
`stableVersion`, `versions`) — to change at any time.

Every agent download is the sandbox emulator, and each version is told apart the way real builds are: `hub.builds`
(`services/hub/net/emulator-builds.ts`) appends a little padding and `#sandbox-emulator version=<v>` to the build for a version,
and the stand-in reads its version from its own last bytes (`EmulatorVersion`). So a binary a switch put in place, a
build WinGet unpacked or a kept copy all tell the right version, and two versions differ in size as real builds do.

## Record mode

What the stand-ins and `/net` send and answer should follow what the real agents do. Record mode keeps samples of the
real exchanges; it is opt-in and never runs in CI (the agent talks to the real service with the person's own sign-in).
There are two ways to record: through Burp Suite, which sees all of an agent's traffic (the way the fixtures in
`e2e/recorded` were made), and through the harness's own reverse proxy, which sees only the model backends.
Record on a test machine whose agents are signed in, not on a workstation: Claude Code puts the `CLAUDE.md` files and
rules of the home folder and of every folder above the working one into its requests, and the raw recording holds the
credentials.

### Recording through Burp

Burp Suite Community Edition (free; the extension API, Montoya, is available in it) runs headless as an HTTPS proxy
with its own CA. `record/burp/AgentsToolkitRecorder.java` is a Burp extension: every 2 s and when Burp unloads it, it
appends each HTTP exchange of the proxy's history that has its response, and each WebSocket session when it closes, to
a raw JSON-lines file (`AGENTS_TOOLKIT_RECORD_RAW`). It reads the history rather than intercepting responses: a streamed
answer (a model turn) passes straight through to the client, and only its stored copy in the history holds it. An
exchange that never gets its response (a dropped connection) is skipped without holding back the ones after it.

Setup, once per machine:

1. Install Burp Suite Community (Windows: per user under `%LOCALAPPDATA%\Programs\BurpSuiteCommunity` or per machine
   under `%ProgramFiles%\BurpSuiteCommunity`; Linux `~/BurpSuiteCommunity`; macOS the app bundle). Its own JRE is used.
2. Build the extension: `node scripts/build-burp-extension.mjs` (compiles against the Montoya API from Maven Central in
   an `eclipse-temurin:21-jdk` container) → `record/burp/build/agents-toolkit-recorder.jar`.
3. Build the importer: `pnpm exec tsc -p tsconfig.record.json` → `.build/record/import.js` (needs only Node).

On a machine without the checkout, copy these files in the same layout: `record/burp/record.{sh,ps1}`,
`record/burp/project-options.json`, `record/burp/build/agents-toolkit-recorder.jar`, `.build/record/*.js`.

Then, one agent per run, from a folder of its own (nothing of the checkout gets into its prompt) and with a neutral
prompt:

```bash
record/burp/record.sh claude claude -p 'Reply with exactly one word: ready' --model haiku
record/burp/record.sh codex codex exec --skip-git-repo-check 'Reply with exactly one word: ready'
record/burp/record.sh agy agy -p 'Reply with exactly one word: ready'
```

```powershell
powershell -ExecutionPolicy Bypass -File record\burp\record.ps1 claude claude -p 'Reply with exactly one word: ready' --model haiku
powershell -ExecutionPolicy Bypass -File record\burp\record.ps1 codex codex exec --skip-git-repo-check 'Reply with exactly one word: ready'
```

The script starts Burp headless (`-Djava.awt.headless=true`, `--disable-auto-update`; a first start reads "y" for the
licence on its input) with the extension in a user config of its own, so Burp's saved user settings stay as they are,
and the project settings of `record/burp/project-options.json`. It fetches Burp's CA from `http://burp/cert` through
the proxy and runs the agent with `HTTPS_PROXY` / `HTTP_PROXY` on `127.0.0.1:8080` and the CA trusted the way each agent
reads it:

| Agent | Trusts Burp's CA through |
|---|---|
| Claude Code (Bun) | `NODE_EXTRA_CA_CERTS` (the CA alone, on top of its own roots) |
| Codex (Rust) | `SSL_CERT_FILE`: a bundle of the system's roots and the CA (on Windows, the roots of the machine's and the user's certificate stores) |
| Antigravity CLI (Go) | Linux and macOS: `SSL_CERT_FILE`, the same bundle. Windows: only the Windows certificate store, so the CA would have to be trusted there; the scripts do not change it |

After the agent exits, the script waits for the extension's last write, stops Burp and imports the raw file into
`$RECORD_DIR/<name>.jsonl` (default `~/agents-toolkit-recordings`), deleting the raw file. Settings: `BURP_HOME`,
`BURP_PORT`, `RECORD_DIR`, `RECORDER_JAR`, `RECORD_TIMEOUT` (default 180 s); `RECORD_KEEP_RAW=1` keeps the raw file next
to the fixture for checking the scrubbing (it holds credentials: delete it). When the agent fails or nothing is
recorded, Burp's own log is kept as `<name>.burp.log`.

Burp's project settings for recording (Settings → Network → HTTP; in `project-options.json`):

| Setting | Value | Why |
|---|---|---|
| HTTP/2 → Default to HTTP/2 if the server supports it | off | With HTTP/2 to the server, a streamed answer reached HTTP/1.1 clients with an `HTTP/2` status line: Go failed with `malformed HTTP version "HTTP/2"`, Bun dropped the stream |
| Streaming responses → Strip chunked encoding metadata in streaming responses | on (Burp's default) | Off, Claude Code on Windows got `ECONNRESET` before the first event of every stream (on Linux it worked either way) |
| Streaming responses → Store streaming responses | on | The history then holds the streamed answer, which the extension reads |
| Streaming responses → Treat `text/event-stream` responses as streaming | on | Model turns and MCP calls stream as server-sent events |

![Burp settings: Network › HTTP › HTTP/2, "Default to HTTP/2 if the server supports it" unchecked](images/burp-http2.png)

In the Burp window the same settings come from the start screen's "Load from configuration file" with
`project-options.json`, or by hand on that settings page; a temporary project forgets them when Burp closes.

Agent specifics met while recording:

- Antigravity CLI looks for a file token instead of the desktop keyring when `SSH_CONNECTION` is set; `record.sh`
  unsets the SSH variables and passes the desktop session's D-Bus, so a run over SSH uses the desktop sign-in.
- On Windows the Antigravity CLI keeps its sign-in in Windows Credential Manager, which an SSH session cannot read: run
  it in the desktop session (and trust Burp's CA in the Windows store, see above). Claude Code and Codex keep a file
  (`.credentials.json`, `auth.json`) and record over SSH.
- Codex's model turn is a WebSocket session (`GET chatgpt.com/backend-api/codex/responses`, upgraded), which a
  base-URL proxy does not carry: Codex refuses an HTTP `chatgpt_base_url`.

`record/import.ts` turns a raw file into a fixture: lines in time order; chunk sizes removed and gzip, deflate, Brotli or
zstd undone; streams split into events; the upgrade request carried with its WebSocket session (`messages`, both ways);
bodies and messages over 32 KB (system prompts, model lists, telemetry batches) kept only by size (`omittedBytes`), as
are binary bodies (a protobuf log reply sent as `text/plain`). Then everything goes through `record/scrub.ts` as below,
and answers that describe the account — the profile, account settings, the claude.ai connectors and their MCP calls,
plugins and skills, Codex's account check, Code Assist's `loadCodeAssist` / `fetchUserInfo`, `fetchLicenses` — keep
their structure and numbers with every string redacted (keys that are data, such as a tool id with its server, too); the
attributes sent for feature flags (plan, tier, dates) lose every value. The machine's user name and host name are removed
unless generic (`user`, `ubuntu`…).

```bash
node .build/record/import.js <raw.jsonl> <fixture.jsonl> [--home <path>] [--extra <value>]… [--max-body <bytes>] [--keep-raw]
```

Read a fixture through before it goes into `e2e/recorded`: search it for the names, addresses and ids of the
person and the machine, and for the plan.

### Recording through the reverse proxy

```powershell
cd e2e
pnpm record                    # or: pnpm record --out <file.jsonl> --port <n>
```

`record/cli.ts` starts `record/recorder.ts`, a reverse proxy on 127.0.0.1: `http://127.0.0.1:<port>/<host>/<path>` goes
to `https://<host>/<path>` for the agents' backends only (`api.anthropic.com`, `chatgpt.com`, `api.openai.com`,
`cloudcode-pa.googleapis.com`, `generativelanguage.googleapis.com`; any other host is refused). It prints how to point
each agent at it through its own base-URL setting — Claude Code `ANTHROPIC_BASE_URL`, Codex `chatgpt_base_url` /
`openai_base_url`, the Antigravity CLI `CODE_ASSIST_ENDPOINT` (as Gemini CLI reads it) — and records until Ctrl+C.
Calls an agent makes elsewhere (telemetry, sign-in, updates) do not pass through it. The answer streams back to the agent
as it comes; once it ends, the exchange is scrubbed (`record/scrub.ts`: credential headers, the values of secret-looking
JSON keys, tokens by their shape, emails, the home folder and the user name) and appended to the fixture, one JSON object
per line (`record/fixture.ts`: request and response, a stream event by event). Recordings go to `e2e/.recordings`
(not committed); read one through before it moves to `e2e/recorded`, and record with neutral prompts.

### Replay

`hub.replay(<fixture>)` replays a fixture ahead of every other route (`services/hub/net/replay.ts`): a request gets the next
recorded answer for its method, host and path (the query aside; the last one repeats), with the recorded status, headers
— the limit headers too — and body or stream; what was not recorded is served as before. A body kept only by size is
answered empty; WebSocket sessions are not replayed yet. `specs/harness/record.spec.ts` records a Messages API turn through the
recorder (a local stand-in for the backend) and replays it to the Claude stand-in: the agent gets the recorded reply,
and the recorded limits reach the app through the status line; it also replays the live recording
`e2e/recorded/claude.jsonl` the same way (reply `ready`, the recorded weekly limit). `specs/harness/record-import.spec.ts`
checks the importer on a raw file built in the test.

`e2e/recorded` holds one live recording per agent, made through Burp on Linux (December 2026: Claude Code
2.1.332, Codex 0.172.0, Antigravity CLI 1.5.25), each the prompt `Reply with exactly one word: ready`. What they show
about the agents' channels, sign-in and device identification is in [agents.md](agents.md#what-a-live-recording-shows).

## Stand-ins

`e2e\sandbox\AgentsToolkit.Sandbox` (`sandbox-emulator`): one executable that plays the program its file is named after — the
agents (`claude…`, `codex…`, `agy…` / `antigravity…` / `cli_…`; `Emulators/Agents`) and the tools the app drives around
them (`wt`, `xdg-terminal-exec`, `osascript`, `winget`; `Emulators/Tools`), with their logic
in `Services`, the files they keep in `Storage` and the hub and the network in `Clients`. The remote agents' stand-ins (`ssh`,
`ssh-keygen`, `tmux`, `mutagen`) and the fake servers they reach: [remote.md](remote.md). It takes the solution's
infrastructure (Domain, Core's logging, files, platform) but none of the app's knowledge of the agents: it writes the
agents' formats as the agents do (a unit test checks that it uses no Core service). It refuses to run without
`AGENTS_TOOLKIT_SANDBOX`, writes only under the sandbox's home (`USERPROFILE` / `HOME`), and is never part of a release.

What a stand-in prints is the real program's output, as the app reads it back: on stdout and stderr through Serilog,
the text alone. Every line also goes to `<sandbox>/logs/emulator-<role>-yyyyMMdd.log` (the app's log format), with the
stand-in's own trace at Debug — the program's start and exit code, the hub registration, each step and its failure
with the stack, a hub that stopped answering, the status-line runs — and without the secrets a program prints (a
token). A failed test carries these files as `emulator-logs/…` attachments.

`services/agents/installer.ts` installs the agents before the app starts, named in `test.use({ agents: [...] })` as
`<agent>[:<how>][@<version>]`: `claude` (its own installer, the latest version), `claude@2.0.8`, `codex:npm@0.171.0`,
`agy:winget`. Each way walks the same chain of downloads and leaves the same files as the real one: the agent's own
install script served by the hub, the real npm, or WinGet's stand-in. The folder an agent's own installer runs it from
joins the user's `Path` (Codex's and agy's installers add it, Claude's tells the person to). The specs are strings
because Playwright reads an option array whose second item is an object as a `[value, options]` pair. After the
install each agent is set up as a person leaves it: Codex and agy signed in, Claude and agy with the app's status line;
`test.use({ signedOut: ['codex', 'agy'] })` leaves them installed but signed out, for the sign-in cases.

A session in a terminal has an input (`AgentInput`): a bracketed paste shows on the terminal's screen, as the CLI's
runner looks for it, and goes into the hub's `input` sink with its text; an Enter goes there too, so a spec can tell that
nothing was sent. While the session's folder holds a file `.sandbox-question`, the agent asks a question first and
swallows what is typed. `claude --print` is a run without a terminal: it registers with its prompt (`info.headless`),
and at `exit` prints the text of an `answer` step as Claude Code's JSON result. `services/agents/tray-tools.ts` is the
agent's side of the tray's MCP server.

| Name | Installed by | Plays |
|---|---|---|
| `claude` | `claude.ai/install.ps1` → bootstrap → `claude install`: `~/.local/bin/claude(.exe)`, `~/.local/share/claude/versions/<v>`; or npm (`%APPDATA%\npm\claude.cmd`), or WinGet; the status line through `agents-toolkit-cli install-statusline` | `--version`; `install [stable\|latest\|<version>]` (fetches the version, checks its sha256, keeps it, replaces even a running launcher); `auth login` / `auth status` (login takes a code on its input from the hub's `platform.claude.com`); the background updater of a native install at the start of a session (off with `DISABLE_AUTOUPDATER` in the environment or the settings' `env`); a session in the current folder (`--resume <id>` keeps an id): `sessions/<pid>.json` (pid, `procStart` on Windows, `idle` / `busy`), the transcript `projects/<folder>/<session>.jsonl`, `history.jsonl`; the Messages API, whose limit headers go to the status line; the telemetry; the status-line command from `settings.json` |
| `codex` | `chatgpt.com/codex/install.ps1` → releases → package: `CODEX_HOME/packages/standalone/releases/<v>`, `current`, `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin`; `auth.json` as `codex login` leaves it (unless `signedOut`) | `--version`; `login` (the hub's `auth.openai.com` token exchange, `auth.json` in CODEX_HOME); the TUI (`resume <id>`): the update check, the rollout `sessions/YYYY/MM/DD/rollout-…-<thread>.jsonl` (meta, turn, `task_started` / `task_complete`, `token_count` with the backend's limits), `session_index.jsonl` names; the Responses API; analytics and OTLP metrics |
| `agy` | `antigravity.google/cli/install.ps1` → manifest → build → `agy install`: `%LOCALAPPDATA%\agy\bin\agy.exe`; the sign-in token file (unless `signedOut`); the status line | `--version`; `install`; a session (`--conversation`, `--gemini_dir`), signed in first when its folder has no token file (the hub's `oauth2.googleapis.com`): the update check, `loadCodeAssist`, every state change to the status-line command through `cmd /c` / `sh -c`, `history.jsonl`, the conversation, `last_conversations.json`; `streamGenerateContent` and `retrieveUserQuota`; usage statistics to Clearcut |
| `wt` | copied to `<sandbox>/bin/wt.exe` (Windows; first on `PATH`) | Windows Terminal: parses `-w … new-tab -d <folder> <program> <args…>`, records it in `/sink/terminal`, starts the program in that folder with no window and its input closed (a command that waits for Enter at its end sees it pressed), returns at once |
| `xdg-terminal-exec` | copied to `<sandbox>/bin` (Linux; first on `PATH`, so the app prefers it) | the freedesktop terminal launcher: `<program> <args…>` started in the folder it runs in, recorded in `/sink/terminal` like `wt` |
| `osascript` | copied to `<sandbox>/bin`, mapped from `/usr/bin/osascript` (macOS) | Terminal's `do script` with the shell command as its argument: recorded (the `cd` folder, program and arguments) and run by `/bin/sh -c` with no window; the variant that closes its window waits for the command; the automation probe answers `granted`; other scripts go to `/sink/osascript` |
| `winget` | copied to `%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe` (`tools: ['winget']`) | WinGet for portable packages: `install --id <id> [--version v] [--force]` reads the version list and the merged manifest from the hub's copy of its CDN, downloads the installer it names, checks its sha256, puts it in `WinGet\Packages\<id>_Microsoft.Winget.Source_8wekyb3d8bbwe` (a zip unpacked), links the command in `WinGet\Links` and adds that folder to the user's `Path`; `uninstall --id <id>`; WinGet's messages and exit codes |

Steps (`AgentHandle.send` / `post`):
- every agent: `{type: 'prompt', text, reply?, workMs?, contextTokens?, contextWindow?, model?, title?}` — a turn of
  at least `workMs`, its reply and context reported by the hub's backend (the emulator passes them along in its own
  `x-emulator-*` headers) — and `{type: 'exit', code?}`;
- Claude: `{type: 'status', value: 'busy' | 'idle'}`, `{type: 'statusline', limits?}`, `{type: 'rename', name}`; its
  `prompt` answers with the reply text the backend streamed (`reply`, `apiStatus`);
- Codex: `{type: 'rename', name}`;
- agy: `{type: 'status', value}` (an `agent_state`), `{type: 'confirm'}` (a tool confirmation pending).

Without a hub an emulator stays an idle session until stopped and sends nothing; when the hub goes away it ends its
session.

## Clients

The app under test is one client per OS — the MAUI heads on Windows and macOS, a Python client on Linux
(`frontend/linux`), all over the one backend — and the tests reach each through `e2e/services/clients`:

| Module | Holds |
|---|---|
| `types.ts` | `ClientTarget`: what a client is to the tests — its test build and CLI, its data folder, the OS programs it drives (stand-ins and the absolute paths mapped to them), what it prepares before its first start, how it is launched, and what it offers that differs per OS (tray kind, global shortcuts, settings pages, the OS's install method, the `run` arguments and install-script command line it shows, its open issues) |
| `windows/`, `macos/`, `linux/` | one `ClientTarget` per OS (`windowsClient`, `macosClient`, `linuxClient`) |
| `tray-client.ts` | `TrayClient`: a running client driven through the engine's protocol 1 (tray, shortcuts, dialogs, picker, windows, journal); every client launches it today |
| `index.ts` | `CLIENT`: the client of the OS the tests run on, and `installMethodOptions` |

The fixtures launch `CLIENT` (`app`), and call its `prepare` and its data folder and shell tools when they build a
sandbox. A client whose engine or launch comes to differ gets its own `TrayClient` subclass or code in its folder,
without touching the specs; a spec that checks something one client does differently asks `CLIENT` for it.

## Engine protocol

JSON-RPC 2.0, one JSON object per line, on the named pipe (Windows) or Unix socket (macOS, Linux) whose address the
engine writes to `<control folder>/engine.json` once it listens (`{"protocol": 1, "pid", "address", "methods"}`).
`e2e/services/engine/engine-client.ts` is the client, `protocol.ts` its values; `services/engine/locator.ts` and
`services/clients/tray-client.ts` wrap it, and the page objects (`pages/`) are built on them.

A **target** is `{"window": "settings", "path": ["subscription:work", "rename"]}` (each id looked up inside the control
the previous one found; `window` optional) or just `"settings-ok"`. Where several controls match and exactly one is
shown, that one is meant; otherwise none or several is an error whose `data` holds the window trees. An id that ends in
`*` matches every id that starts with the rest: `queryAll` of `["versions-installs", "install:*"]` lists a table's rows.

| Method | Params | Result |
|---|---|---|
| `hello` | — | protocol, pid, os, version, artifacts, journal file, whether the UI started and whether its first refresh is applied (`loaded`: tiles, the agents in menus, New agent's subscription; the harness waits for both), window names |
| `windows` | — | `[{name, title, page, width, height}]` (`card`, `history`, `settings`; the settings also tell `hiddenHeight` and `hiddenNavHeight`, the pixels of the open page and of the tree outside the window until they are scrolled); a panel window the system closed while the UI still lists it is left out, as everywhere the engine looks; the card is listed while the app runs, shown or hidden |
| `query` / `queryAll` | `target` | the control's properties (null / `[]` when none) |
| `tree` | `window?` or `target?`, `hidden?` | the visual tree: type, id, text, visible, enabled, bounds, children |
| `click` | `target`, `button?` (`primary` / `secondary`), `taps?` (1 / 2) | properties after |
| `hover` | `target`, `leave?` | properties after: the nearest control at or above the target that reacts to the pointer (`HoverBehavior`) goes to its hovered state, so a session row shows its buttons |
| `fill` | `target`, `text`, `submit?` | properties after |
| `toggle` | `target`, `value?` | properties after |
| `select` | `target`, `value` (an option's value, e.g. `Ru`) | properties after (opens the app's select and taps the option's row) |
| `waitFor` | `target`, `state?` (`attached`, `detached`, `visible`, `hidden`, `enabled`, `disabled`, `actionable` = shown and enabled), `text?`, `contains?`, `match?` (`{"model.Row.Working": true}`), `timeoutMs?` | properties when reached; the harness's `click`, `fill`, `toggle` and `select` wait for `actionable` first, as Playwright's actions do |
| `screenshot` | `window` or `target`, `name?` | `{path}` under `<artifacts>/screenshots` |
| `window.close` | `window` | — (what the title bar's close button does: the window may ask first and stay; not journaled) |
| `tray.activate` / `tray.menu` / `tray.invoke` | — / — / `path` (entry texts, submenus first) | — / the menu's entries / — |
| `tray.state` | — | what the icon shows: `tooltip`, the `sessions`, `working`, `waiting` and `finished` ones it counts, the robot's `face` (`mark`, `neutral`, `rolling`, `surprised`), the `lamp` (`yellow`, `green`, null without one), the badge's label (`badge`, null without one; `9+` from ten), and `drawn`: whether the icon handed to the tray is the one drawn for that state |
| `hotkey.press` / `hotkey.record` | `action` / `modifiers` + `key`, or `cancel` | — / `{delivered}` |
| `picker.answer` / `dialog.answer` | `folder` (null cancels) / `button` (its text) | `{delivered}` (kept for the next request when none waits) |
| `pending` | — | the dialog (`{dialog, title, message, buttons}`), folder pick or shortcut recording waiting for an answer |
| `note` | `text` | the journal entry (a mark between a test's phases) |
| `exit` | — | asks the app to quit, as `agents-toolkit --exit` does |

A control's **properties**: `type`, `id`, `path`, `window`, `visible`, `enabled`, `bounds`, `text`, `texts` (the labels
shown inside it), the state properties it has (`isChecked`, `selectedValue`, `placeholder`…), a select's `options`
(`[{value, text}]`, the values `select` takes), and for an identified control `model`: the plain values of the item it
is bound to and of the records that item holds (a session row: `Row.Title`, `Row.Working`, `Row.PercentText`,
`Row.Details`…; an install row: `Executable`, `Method`, `Version`, `IsTray`, `IsOnPath`, `IsSelected`).

Errors: `-32001` not found, `-32002` ambiguous, `-32003` not actionable (hidden, disabled, wrong kind of control),
`-32004` timeout, `-32005` wrong state, and JSON-RPC's own codes.

While the engine drives (no `--ui-test-native`), the tray menu is recorded instead of shown (a native popup menu would
block the UI thread), dialogs, the folder picker and shortcut recording wait for the client's answer, global shortcuts
are not registered and sessions are not focused. The tray icon, the windows, their chrome and places are the head's
own.

## Journal

`ui-actions.jsonl` in the artifacts folder, also streamed to the client as `journal` notifications. One object per line:
`seq`, `time`, `origin` (`user` — a person's input caught from the controls' own events; `engine`; `app`), `kind`
(`action`, `window`, `menu`, `dialog`, `picker`, `hotkey`, `shell`, `note`), `action`, `window`, `target` (the id path),
`elementType`, `args`, `before` and `after` (the control's properties). A session driven by hand in a test build with
`--ui-test-control <folder> --ui-test-native` reads like a script of the same methods.

## Writing a test

```ts
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { savedLanguage } from '../../helpers/db';

test('SET-01 · a language chosen is saved on OK', cases('SET-01'), async ({ sandbox, settings }) => {
  await settings.open('Language');
  await settings.language.select.select('Ru');
  await settings.ok.click();
  await expect.poll(() => savedLanguage(sandbox)).toBe('ru');
});
```

With an agent:

```ts
test.use({ agents: ['claude'] });

test('SES-01 · a session goes working, then idle', cases('SES-01'), async ({ card, hub }) => {
  await card.open();
  await card.newAgent.click();                         // wt → agents-toolkit-cli run → claude
  const claude = await hub.waitForAgent('claude');
  const row = card.session(claude.info.sessionId!);
  claude.post({ type: 'prompt', text: 'Explain the build', workMs: 6_000, contextTokens: 80_000 });
  await row.waitFor({ match: { 'model.Row.Working': true } });
  await row.waitFor({ match: { 'model.Row.Working': false, 'model.Row.PercentText': '40%' } });
});
```

- Every test names the plan cases it checks with `cases(...)` (`helpers/cases.ts`). The first is the case the test is
  about and starts its title (`SES-01 · …`); the others are checked along the way. Each id becomes a tag (`@SES-01`),
  so do the cases' priorities (`@P1`), and each case an annotation in the report with its title, priority, effects and
  plan file. The ids are read from `docs/testing/<os>/` when the spec loads, this OS's plan first: an id no plan has
  fails the load, so a renumbered case shows at once. A test of the harness itself takes `harness(...)` (`@harness`).
- A test that checks several cases, or a case's several steps, splits into `test.step('SUB-26: …')`, so the report
  shows which part failed.
- `pnpm cases` lists, per area and priority, the cases of this OS's plan the specs check, the P1 cases left manual, the
  tests skipped on this OS and the tests that name no case (`E2E_PLAN=linux pnpm cases` for another OS's plan). It runs
  nothing; PLAN.md quotes its counts.
- Specs act through page objects and services, not through raw ids or engine calls: a control a test needs gets an id
  first ([ui-ids.md](ui-ids.md)), then a locator in its page object. A spec keeps only the helpers no other spec needs.
- Prefer files (the settings database through `helpers/db.ts`, the data folder) and the journal
  (`app.journal({ action: 'card-hidden' })`) as evidence over screenshots.

Where things are:

- Sessions a test needs before the app looks: `services/agents/sessions.ts` — `startByHand` (an agent started in a
  person's own terminal, not from the tray) and `finishedClaudeSession` (one prompt with a title, then exit: its
  transcript makes the Recent row and the history's). The Claude stand-in's `shell` step runs a long `!` command (a
  shell with a program under it) for stopping a session's whole tree.
- What a person runs in a terminal of their own: `services/sandbox/commands.ts` — `runCli(sandbox, args, input?)`,
  `runTool(sandbox, 'npm' | 'winget', args)`; project folders: `workFolder(sandbox, name)`
  (`services/sandbox/sandbox.ts`).
- The hub: `hub.terminalRequests()` (every command line the app gave the terminal), `hub.agentsOf(kind)`,
  `hub.nthAgent(kind, i)`; `helpers/net.ts` — `netCalls`, `netBodies`.
- Files: `helpers/db.ts` (`generalSettings`, `agentVersion`, `defaultConfig`, `account(s)`, `savedHotkey`,
  `settingsDump`), `helpers/logs.ts` (`waitForLog(sandbox, 'app' | 'cli', text)` over the messages of `<data>/logs`),
  `helpers/status-records.ts`, `services/sandbox/environment.ts` (`userEnvironment`: the user's variables).
- The client: `CLIENT` (`services/clients`) — what the app under test does on this OS (its settings pages, global
  shortcuts, the OS's install method, the install script and `run` command lines it shows, its open
  issues): ask it, not `isWindows`, when the difference is the client's.
- This OS: `helpers/platform.ts` (where each agent's files are, WinGet's and npm's, the downloads); `helpers/paths.ts`
  (`isWindows`, `isMac`, the stand-ins' build).
- The app: `app.tray` (`activate`, `menu`, `invoke`, `state`), `app.hotkeys`, `app.dialogs.waitFor()` /
  `app.dialogs.answer(button)`, `app.windowNames()`, `app.note(text)` for a mark in the journal.
