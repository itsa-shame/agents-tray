# End-to-end harness

Playwright tests that start a **test build** of the app in a **sandbox** and drive it through the **test engine** compiled
into it. The plan and what is still to come: [PLAN.md](PLAN.md). The controls' ids: [ui-ids.md](ui-ids.md).

## Run

Needs the .NET 10 SDK with the head's workload (Windows: the MAUI workload) and Node 24 with pnpm.

```powershell
cd tests\e2e
pnpm install
pnpm test                      # builds the test build first (scripts/build-app.mjs), then runs every spec
$env:E2E_SKIP_BUILD='1'; pnpm test   # reuse the last test build
pnpm report                    # the HTML report of the last run
```

`AGENTS_TRAY_E2E_APP=<path to agents-tray[.exe]>` runs a test build from elsewhere (a published one). Tests run one at a
time: each starts its own app, but the tray, the windows and the focus belong to one desktop. The app shows its tray
icon and windows while a test runs; the first start after a rebuild takes longer on Windows (new files are scanned).

Each test's folder in `test-results/` keeps `engine/ui-actions.jsonl` (the journal), `engine/sink.jsonl` (what reached
the hub), `engine/app-output.log`, the app's logs (attached to the report) and, on failure, `engine/trees.json` and
`engine/data/` (the sandbox's data folder).

## Test build

`dotnet build <head> -p:TestEngine=true` (see `Directory.Build.props`) defines `AGENTS_TRAY_TEST_ENGINE`, adds
`src\AgentsTray.TestEngine` to the head and builds into `bin\test-engine` / `obj\test-engine`, apart from the ordinary
build. The CLI must be restored with the same property first; `tests/e2e/scripts/build-app.mjs` does both and publishes
the emulators (`tests\AgentsTray.Emulators`) as one single-file executable into `tests/e2e/.build/emulators`. Without
`--ui-test-control` a test build runs like a release one; a release build has neither the engine nor the sandbox.

## Sandbox

`tests/e2e/lib/sandbox.ts` makes one folder per test under the temp folder: `home` (with `AppData\Local` and
`AppData\Roaming`), `programs`, `tmp`, `bin` (first on `PATH`; the harness's stand-ins go there), `c` (the engine's
control folder), `sandbox.json` and `user-environment.json`. The app starts with an environment built from scratch: the
few system variables a GUI process needs, the sandbox's folders, `PATH` of `bin` and the system folders, and
`AGENTS_TRAY_SANDBOX=<sandbox.json>`. What variables cannot redirect, Core reads from that file through `Machine`
(`src\AgentsTray.Core\Platform\Machine.cs`, `SandboxFile.cs`):

| Key | Stands in for |
|---|---|
| `home`, `localAppData`, `appData`, `programFiles` | the known folders (Windows' `GetFolderPath` ignores the environment) |
| `userEnvironment` | HKCU\Environment, `~/.zprofile`, `environment.d` (Settings › Freeze updates) |
| `urls` + `blockOtherUrls` | the feeds, downloads and install scripts: prefixes mapped to local stand-ins, every other URL refused |
| `programs` | absolute program paths (macOS `/usr/bin/osascript`) |
| `urls` from the harness | `https://` → `<hub>net/`: every HTTPS call of the app reaches the hub under its own host |
| — | registry reads are off; only processes with the same `AGENTS_TRAY_SANDBOX` count as agents |

## Hub

`tests/e2e/lib/hub.ts`: one local HTTP server per test (the `hub` fixture), reached by every program in the sandbox
through `AGENTS_TRAY_HUB`. It keeps every request in `records` (secret headers left out) and writes them to
`sink.jsonl` after the test.

| Route | Who calls it | What for |
|---|---|---|
| `POST /control/agents` | an emulator as it starts | registers it (kind, pid, session id, folder, arguments, subscription, whether a token was given — never the token); answers its id and the steps queued for its kind |
| `GET /control/agents/<id>/commands` | the emulator, in a loop | the next steps (held up to 15 s; 204 when none) |
| `POST /control/agents/<id>/events` | the emulator | `done` for each step, with its result |
| `POST /sink/<kind>` | a stand-in | something sent outward: `terminal` (the command line the app gave `wt.exe`) |
| `/net/<host>/<path>` | the app, the emulators, the install scripts | the hub's copy of the internet: `https://H/P` goes to `/net/H/P` (the sandbox's URL rewrite for the app, `Cloud` in the emulators). `lib/net`: the agents' install sources (`installs.ts`, `installScripts.ts`) and backends (`anthropic.ts`, `openai.ts`, `google.ts`); anything else is a recorded 404 |

What each agent installs from and sends, and what of it is reproduced: [agents.md](agents.md).

In a test: `hub.waitForAgent('claude')` → an `AgentHandle` (`info`, `events`, `send(step)` waits for `done`,
`post(step)` does not), `hub.queueFor(kind, steps)` before the agent starts, `hub.sink('terminal')`,
`hub.net(host?, pathPrefix?)` for what reached the internet (`lib/expectNet.ts`: `netCalls`, `netBodies`), and
`hub.backends` — the limits, quota, plan and latest versions the backends report — to change at any time.

## Emulators

`tests\AgentsTray.Emulators`: one executable that plays the program its file is named after (`claude…`, `codex…`,
`agy…` / `antigravity…` / `cli_…`, `wt`). It shares no code with the app (it writes the agents' formats as the agents
do), refuses to run without `AGENTS_TRAY_SANDBOX`, and writes only under the sandbox's home (`USERPROFILE` / `HOME`).
`lib/agents.ts` installs the agents through their own install scripts served by the hub — the same chain of downloads
and the same files as the real installers — and `test.use({ agents: ['claude', 'codex', 'agy'] })` does it before the
app starts. An install's version is the one the hub's release channel names (`hub.backends.*.latestVersion`).

| Name | Installed by | Plays |
|---|---|---|
| `claude` | `claude.ai/install.ps1` → bootstrap → `claude install`: `~/.local/bin/claude(.exe)`, `~/.local/share/claude/versions/<v>`; the status line through `agents-tray-cli install-statusline` | `--version`; `install`; a session in the current folder (`--resume <id>` keeps an id): `sessions/<pid>.json` (pid, `procStart` on Windows, `idle` / `busy`), the transcript `projects/<folder>/<session>.jsonl`, `history.jsonl`; the Messages API, whose limit headers go to the status line; the telemetry; the status-line command from `settings.json` |
| `codex` | `chatgpt.com/codex/install.ps1` → releases → package: `CODEX_HOME/packages/standalone/releases/<v>`, `current`, `%LOCALAPPDATA%\Programs\OpenAI\Codex\bin`; `auth.json` as `codex login` leaves it | `--version`; the TUI (`resume <id>`): the update check, the rollout `sessions/YYYY/MM/DD/rollout-…-<thread>.jsonl` (meta, turn, `task_started` / `task_complete`, `token_count` with the backend's limits), `session_index.jsonl` names; the Responses API; analytics and OTLP metrics |
| `agy` | `antigravity.google/cli/install.ps1` → manifest → build → `agy install`: `%LOCALAPPDATA%\agy\bin\agy.exe`; the sign-in token file; the status line | `--version`; `install`; a session (`--conversation`, `--gemini_dir`): the update check, `loadCodeAssist`, every state change to the status-line command through `cmd /c` / `sh -c`, `history.jsonl`, the conversation, `last_conversations.json`; `streamGenerateContent` and `retrieveUserQuota`; usage statistics to Clearcut |
| `wt` | copied to `<sandbox>/bin/wt.exe` (Windows; first on `PATH`) | Windows Terminal: parses `-w … new-tab -d <folder> <program> <args…>`, records it in `/sink/terminal`, starts the program in that folder with no window, returns at once |

Steps (`AgentHandle.send` / `post`):
- every agent: `{type: 'prompt', text, reply?, workMs?, contextTokens?, contextWindow?, model?, title?}` — a turn of
  at least `workMs`, its reply and context reported by the hub's backend (the emulator passes them along in its own
  `x-emulator-*` headers) — and `{type: 'exit', code?}`;
- Claude: `{type: 'status', value: 'busy' | 'idle'}`, `{type: 'statusline', limits?}`, `{type: 'rename', name}`;
- Codex: `{type: 'rename', name}`;
- agy: `{type: 'status', value}` (an `agent_state`), `{type: 'confirm'}` (a tool confirmation pending).

Without a hub an emulator stays an idle session until stopped and sends nothing; when the hub goes away it ends its
session.

## Engine protocol

JSON-RPC 2.0, one JSON object per line, on the named pipe (Windows) or Unix socket (macOS, Linux) whose address the
engine writes to `<control folder>/engine.json` once it listens (`{"protocol": 1, "pid", "address", "methods"}`).
`tests/e2e/lib/engineClient.ts` is the client; `lib/app.ts` and `lib/locator.ts` wrap it.

A **target** is `{"window": "settings", "path": ["subscription:work", "rename"]}` (each id looked up inside the control
the previous one found; `window` optional) or just `"settings-ok"`. Where several controls match and exactly one is
shown, that one is meant; otherwise none or several is an error whose `data` holds the window trees.

| Method | Params | Result |
|---|---|---|
| `hello` | — | protocol, pid, os, version, artifacts, journal file, whether the UI started, window names |
| `windows` | — | `[{name, title, page, width, height}]` (`card`, `history`, `settings`) |
| `query` / `queryAll` | `target` | the control's properties (null / `[]` when none) |
| `tree` | `window?` or `target?`, `hidden?` | the visual tree: type, id, text, visible, enabled, bounds, children |
| `click` | `target`, `button?` (`primary` / `secondary`), `taps?` (1 / 2) | properties after |
| `fill` | `target`, `text`, `submit?` | properties after |
| `toggle` | `target`, `value?` | properties after |
| `select` | `target`, `value` (an option's value, e.g. `Ru`) | properties after (opens the app's select and taps the option's row) |
| `waitFor` | `target`, `state?` (`attached`, `detached`, `visible`, `hidden`, `enabled`, `disabled`), `text?`, `contains?`, `match?` (`{"model.Row.Working": true}`), `timeoutMs?` | properties when reached |
| `screenshot` | `window` or `target`, `name?` | `{path}` under `<artifacts>/screenshots` |
| `tray.activate` / `tray.menu` / `tray.invoke` | — / — / `path` (entry texts, submenus first) | — / the menu's entries / — |
| `hotkey.press` / `hotkey.record` | `action` / `modifiers` + `key`, or `cancel` | — / `{delivered}` |
| `picker.answer` / `dialog.answer` | `folder` (null cancels) / `button` (its text) | `{delivered}` (kept for the next request when none waits) |
| `pending` | — | the dialog, folder pick or shortcut recording waiting for an answer |
| `note` | `text` | the journal entry (a mark between a test's phases) |
| `exit` | — | asks the app to quit, as `agents-tray --exit` does |

A control's **properties**: `type`, `id`, `path`, `window`, `visible`, `enabled`, `bounds`, `text`, `texts` (the labels
shown inside it), the state properties it has (`isChecked`, `selectedValue`, `placeholder`…), and for an identified
control `model`: the plain values of the item it is bound to and of the records that item holds (a session row:
`Row.Title`, `Row.Working`, `Row.PercentText`, `Row.Details`…).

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
import { savedLanguage } from '../lib/db';
import { expect, test } from '../lib/fixtures';

test('SET: language saved on OK', async ({ app, sandbox }) => {
  await app.tray.menu();
  await app.tray.invoke(['Settings…']);
  const settings = await app.waitForWindow('settings');
  await settings.byId('settings-nav:Language').click();
  await settings.byId('settings-language').select('Ru');
  await settings.byId('settings-ok').click();
  await expect.poll(() => savedLanguage(sandbox)).toBe('ru');
});
```

With an agent:

```ts
test.use({ agents: ['claude'] });

test('SES: a session goes working, then idle', async ({ app, hub }) => {
  await app.tray.activate();
  const card = await app.waitForWindow('card');
  await card.byId('card-new-agent').click();          // wt → agents-tray-cli run → claude
  const claude = await hub.waitForAgent('claude');
  const row = card.byId(`session:${claude.info.sessionId}`);
  claude.post({ type: 'prompt', text: 'Explain the build', workMs: 6_000, contextTokens: 80_000 });
  await row.waitFor({ match: { 'model.Row.Working': true } });
  await row.waitFor({ match: { 'model.Row.Working': false, 'model.Row.PercentText': '40%' } });
});
```

Name tests after the manual plans' case ids (`SET-…`, `CARD-…`) where one exists. Prefer files (the settings database
through `lib/db.ts`, the data folder) and the journal as evidence over screenshots. A control a test needs gets an id
first ([ui-ids.md](ui-ids.md)).
