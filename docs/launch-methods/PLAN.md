# Launch methods — plan

An agent can start in more places than the system's terminal: another terminal emulator, or the integrated terminal
of an IDE (VS Code and its builds, JetBrains IDEs). One method is the default, and a subscription can have one of its
own, as it can have a launch configuration. Settings › Launch › Method picks them. Each tile shows its method's icon in
its top-right corner.

## Decisions

| Decision | Why |
|---|---|
| A launch method is an installed app: a terminal or an IDE, found by a scan at the backend (`launch.apps`) | Only what the machine has is offered. The scan reads files, as the installs scan does |
| One default method plus an optional method per subscription (agent + subscription id), stored like the launch configurations' choices | A tile's icon tells something only when tiles can differ |
| No default stored = the system's terminal: Windows Terminal, macOS Terminal, the Linux terminal of Launch › Terminal (automatic or typed) | Existing settings and launches keep working as before |
| An IDE runs the agent's CLI in its own integrated terminal, not the agents' IDE plugins | The CLI stays the session's runner (focus, stop, subscriptions, configurations) |
| An IDE gets the launch from a small helper of ours: a VS Code extension and a JetBrains plugin, installed by the tray from the Method page | Neither IDE can start a command in its terminal from outside: VS Code's CLI has no such option (the only hook is a task with `runOn: folderOpen`, off by default, and it needs a workspace file); a JetBrains IDE's CLI only opens a project |
| The helper reads launch requests from files in the data folder (`<data>/ide/requests/`), claims one by renaming it, and opens a terminal tab with the request's command in the window of the request's folder | Works for a window already open and for one the launch opens; no ports, no URL schemes; the same contract for both helpers |
| The backend opens the folder with the IDE's own launcher first (`code <folder>`, `<ide>64.exe <folder>`), then the helper picks the request up | A running IDE focuses or opens the folder's window itself |
| The VS Code extension is plain JavaScript, its .vsix written by the backend from embedded files and installed with `code --install-extension` | No Node toolchain in the build; one source for every VS Code build (Code, Insiders, VSCodium, Cursor) |
| The JetBrains plugin is Java compiled with `javac` against compile-only stubs of the few platform types it uses (`--release 21`); the jar ships beside the app and the tray copies it into the IDE's plugins folder (the IDE needs a restart) | Any JDK builds it, on every CI runner, without the platform's 1 GB download |
| Choosing an IDE (as the default or a subscription's method) on the Method page shows "Install plugin" next to it, and OK / Apply stay disabled while a chosen IDE lacks the helper (missing or older) | A launch there would open the IDE and nothing else |
| A tile's icon is the app's own icon, read from the system (exe, .app, the IDE's SVG, the icon theme); a glyph of our own when there is none | Recognisable; no logos in the repository |

## Stages

| Stage | What | State |
|---|---|---|
| L1 | Domain + persistence + protocol: `LaunchApp`, `LaunchMethods` (default + per subscription) in `AppConfig` and the draft, schema 2 (`general_settings.launch_app`, `launch_methods`), `launch.apps`, `settings.setSubscriptionLaunch`, docs/protocol | done |
| L2 | Backend launches: the apps scan per OS, a command per terminal, IDE requests, outcomes (app missing, helper missing), the runner's launch id, focus of a session in another terminal or an IDE | done |
| L3 | Helpers: `plugins/vscode` (extension, a TypeScript project with unit and integration tests), `plugins/jetbrains` (plugin, a Gradle project with unit and platform tests; first `helpers/` with stubs and a build script), install from the backend, docs/protocol/ide-helpers.md | done; VS Code and WebStorm checked live on Windows |
| L4 | Windows client: Launch › Method page, the tile's icon, "Launch in ▸" in the tile's and the arrow's menus | done |
| L5 | macOS client: the same | done (built and tested on a Mac; launches in IDEs there not run yet) |
| L6 | Linux client: the same | |
| L7 | Tests (unit, the sandbox's stand-ins, e2e), AGENTS.md, test plans, CHANGELOG, wiki | unit tests, AGENTS.md, plans, CHANGELOG done; e2e specs and wiki open |

## Apps per OS

| OS | Terminals | IDEs |
|---|---|---|
| Windows | Windows Terminal (`wt.exe`), Console (`conhost.exe`), WezTerm (`wezterm-gui start --cwd`), Alacritty (`--working-directory … -e`) | VS Code (+ Insiders, VSCodium, Cursor), JetBrains IDEs (`product-info.json` of each install) |
| macOS | Terminal (AppleScript, as today), iTerm2 (AppleScript), Ghostty, WezTerm, kitty, Alacritty (through the user's login shell) | the same, from `/Applications` and `~/Applications` |
| Linux | the emulators of `LinuxTerminals.Preferred` found on PATH, plus "Automatic" (Launch › Terminal) | the same, from PATH, `/opt`, `/usr/share`, snap, Toolbox |

## IDE launch requests

```
backend: <data>/ide/requests/<id>.json   (written whole: temp file + rename)
  { "version": 1, "id": "<32 hex>", "app": "vscode", "folder": "<full path>", "title": "Claude · Work",
    "command": ["<cli>", "run", …, "--launch", "<id>"], "created": "<ISO 8601 UTC>" }
backend: <ide launcher> <folder>
helper (the window whose folder it is, of the app named): rename <id>.json -> <id>.claimed, open a terminal tab
  titled "title" in "folder" running "command", delete <id>.claimed
backend: a request still there after 3 minutes -> deleted, and the clients told (launch.helperSilent)
focus: <data>/ide/focus/<id>.json -> the helper shows the tab of that launch; the client brings the IDE's window forward
```

The helper only runs a command whose program is the tray's CLI (`agents-toolkit-cli`, `agents-toolkit-cli.exe`) with `run`.
