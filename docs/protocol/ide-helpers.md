# IDE helpers

How the backend starts an agent in an IDE's integrated terminal. Neither IDE family can be told from outside to run a
command in its terminal (VS Code's CLI only opens folders and files; a JetBrains IDE's only opens projects), so the tray
ships a helper for each: a VS Code extension (`helpers/vscode`, plain JavaScript, for every VS Code build) and a
JetBrains plugin (`helpers/jetbrains`, Java). They read requests from files in the tray's data folder. Clients do not
speak this; they see the result as a launch method ([types.md](types.md#launchapp)) and its helper's state.

## Where

`<data>` is the tray's data folder (`%LOCALAPPDATA%\AgentsTray`, `~/Library/Application Support/AgentsTray`,
`$XDG_DATA_HOME/AgentsTray` or `~/.local/share/AgentsTray`); a helper takes `AGENTS_TRAY_DATA` instead when the IDE's
environment has it.

| Path | Who writes it | Holds |
|---|---|---|
| `<data>/ide/requests/<id>.json` | the backend | a launch request, until a helper claims it or the backend withdraws it |
| `<data>/ide/requests/<id>.claimed` | the helper that took it | the same file, renamed while the helper opens the terminal; deleted then |
| `<data>/ide/focus/<id>.json` | the backend | "show the terminal of launch `<id>`"; deleted by the helper that runs it |
| `<data>/ide/agents-tray-launcher-<version>.vsix` | the backend | the extension it installs with the build's `--install-extension` |

Every file is written whole: a temporary file renamed into place.

## A launch

1. `launch.launch` on a subscription whose method is an IDE: the backend checks that the IDE has the helper (else
   `helperMissing`), writes the request, then runs the IDE's own launcher on the folder: `Code.exe --new-window
   <folder>` (Windows, Linux: the build's command), `open -a <bundle> <folder>` (macOS), the JetBrains launcher
   (`bin/<ide>64.exe`, `bin/<ide>`, `Contents/MacOS/<ide>`) `<folder>`. A running IDE opens the folder's window or
   brings it forward; a closed one starts with it.
2. Each helper (every VS Code window; one watcher per JetBrains IDE) looks at `requests/` every second. It takes a
   request whose `app` is its own code and whose `folder` is open in it (a VS Code window's workspace folder, a
   JetBrains project's base path; case aside on Windows and macOS), written less than 3 minutes ago, and whose command is
   the tray's CLI (`agents-tray-cli` or `agents-tray-cli.exe`, an absolute path) with `run`. It claims it by renaming
   `<id>.json` to `<id>.claimed`: the rename that succeeds wins, so two windows of one folder never both start it.
3. The helper opens a terminal tab titled `title`, in `folder`, running `command` directly (no shell), focused (VS Code
   first asks whether the folder may be trusted when it is not yet: a terminal runs code); the tab
   closes when the process ends (JetBrains: the reworked terminal's builder, else the classic manager's session and a
   termination callback; VS Code closes a terminal whose process ended with 0). Then it deletes `<id>.claimed`.
4. A request still there after 3 minutes (an IDE's first start shows its own screens before its helper runs) is
   withdrawn by the backend, which tells the clients (`launch.helperSilent`): the
   helper is disabled, the JetBrains IDE was not restarted after the plugin went in, or the folder opened elsewhere.

The command carries `run --cwd <folder> --launch <id>`; the runner reports `launch` in its attach
([runner.md](runner.md)).

## The request

```json
{
  "version": 1,
  "id": "0123456789abcdef0123456789abcdef",
  "app": "rider",
  "folder": "/home/user/Projects/site",
  "title": "Claude",
  "command": ["/opt/agents-tray/agents-tray-cli", "run", "--cwd", "/home/user/Projects/site", "--launch",
    "0123456789abcdef0123456789abcdef", "--account", "work"],
  "created": "2026-11-17T09:23:20.000Z"
}
```

| Field | Meaning |
|---|---|
| `version` | the contract's version, now 1; a helper skips a request of a version above its own |
| `id` | 32 lower-case hex digits: the file's name and `run --launch` |
| `app` | the launch method's code ([LaunchApp](types.md#launchapp) `id`): which IDE takes it |
| `folder` | the folder the agent starts in: the window or project that takes it |
| `title` | the terminal tab's title |
| `command` | the program (the tray's CLI) and its arguments |
| `created` | when the backend wrote it (UTC) |

## Focus

`sessions.focus` of a session whose runner came from an IDE launch: the backend writes `focus/<id>.json`
(`{"version": 1, "id": …, "created": …}`); the helper that runs launch `<id>` deletes it, selects the tab and shows the
terminal (JetBrains also brings the project's window forward); one that does not run it leaves it alone. A focus
request older than 10 s is deleted by any helper. The backend also runs the IDE's launcher on the folder and asks the
runner for the window (its nearest ancestor's window titled with the folder), which `sessions.focus` returns: the
client, which has the user's click, brings it forward (Windows gives the foreground to no one else).

## Installing a helper

`launch.installHelper` with an IDE's code:

- VS Code builds: the backend writes the .vsix from the extension's files it carries (embedded in Core) and runs the
  build's `--install-extension <vsix> --force` (Windows: the build's executable running its `resources/app/out/cli.js`
  with `ELECTRON_RUN_AS_NODE=1`, as `code.cmd` does; macOS: the bundle's `Contents/Resources/app/bin/<command>`; Linux:
  the build's command). Open windows load it at once. Installed = a folder
  `agentstray.agents-tray-launcher-<version>` in the build's extensions folder that its `.obsolete` does not list.
- JetBrains IDEs: the jar beside the backend (`helpers/agents-tray-launcher.jar`, built by `helpers/jetbrains/build.py`)
  is copied to `<plugins>/agents-tray-launcher/lib/agents-tray-launcher.jar`, where `<plugins>` is the IDE's plugins
  folder (`%APPDATA%\JetBrains\<dataDirectoryName>\plugins`, `~/Library/Application Support/JetBrains/<dataDirectoryName>/plugins`,
  `~/.local/share/JetBrains/<dataDirectoryName>`; `dataDirectoryName` from the install's `product-info.json`). The IDE
  loads it at its next start. Installed = that jar, with the backend's version in its `META-INF/plugin.xml`.
