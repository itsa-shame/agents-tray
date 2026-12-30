# Agents Toolkit Launcher (JetBrains plugin)

Opens Agents Toolkit's agents in a JetBrains IDE's own terminal. The plugin keeps a connection to the tray's backend on
its local channel (a named pipe on Windows, a Unix domain socket on macOS and Linux) and speaks JSON-RPC there: it
attaches with the IDE's open projects, reports projects that open or close and agent tabs that close, and serves the
backend's requests to open an agent's tab, show it, or close its project's window. The contract is
[docs/protocol/ide-helpers.md](../../docs/protocol/ide-helpers.md).

- Plugin id `app.agentstoolkit.launcher`, folder `agents-toolkit-launcher`; version and since-build in `gradle.properties`.
- Kotlin on the IntelliJ Platform Gradle Plugin. The Kotlin stdlib, kotlinx.coroutines and kotlinx.serialization (its
  JSON tree, no compiler plugin) come from the IDE; the plugin's jar carries only its own classes.
- Works in every JetBrains IDE from 2024.3 (build 243) on that has the bundled Terminal plugin: IntelliJ IDEA (Community
  and Ultimate up to 2025.2, the single IntelliJ IDEA from 2025.3; the tray's launch method `idea`), WebStorm, PyCharm,
  Rider, CLion, GoLand and the others.
- The agent's tab runs the command directly (no shell), closes when the process ends, and is never restored when the
  project opens again, so a restart does not start the agent a second time: the classic terminal with a runner that is
  not persistent, or from 2026.3 the reworked terminal's builder with `restoreOnProjectReopen(false)`.
- The tab's process starts at once, not when the tab is first shown, which both terminals do by default: of several
  agents opened at once (launches that waited for the IDE to start), each tab taking the focus from the one before, a
  tab that never got on screen would not start its agent until clicked. The classic runner starts its sessions with
  `deferSessionStartUntilUiShown` off, the reworked builder is given `deferSessionStartUntilUiShown(false)`.
- `ide.open` is answered `opened` once the tab's process started (the classic widget's connection to it, the reworked
  view's session), up to 15 s; else `failed` with why (the backend then drops the launch and its pass, so a tab that
  starts later ends at once). A project that is still setting up its tool windows is tried again every 250 ms, up to
  40 times. A second `ide.open` of a launch joins its tab instead of opening another.
- Without a backend (the tray not running) the plugin tries the channel every 2 s, quietly. A backend that refuses its
  protocol is logged once and not tried again until the IDE restarts.

## Build

Gradle runs on any JDK 17 or later; a JetBrains IDE's bundled runtime works too
(`JAVA_HOME=C:\Users\user\AppData\Local\Programs\Rider\jbr`). The plugin compiles with JDK 21: Gradle uses an installed
one or downloads it into its own cache. The first build also downloads IntelliJ IDEA Community 2024.3, which the plugin
compiles and runs its tests against. Kotlin compiles with API and language version 2.0, the Kotlin that 2024.3 bundles;
Kotlin 2.3 is the newest compiler that still takes 2.0.

```sh
./gradlew buildPlugin        # Windows: .\gradlew.bat buildPlugin
```

The result is `build/distributions/agents-toolkit-launcher.zip`:

```
agents-toolkit-launcher/
  lib/
    agents-toolkit-launcher.jar   (classes, META-INF/plugin.xml with the version, META-INF/pluginIcon.svg)
```

To install it by hand, use Settings > Plugins > Install Plugin from Disk with the ZIP, or unpack it into the IDE's
plugins folder (for example `C:\Users\user\AppData\Roaming\JetBrains\WebStorm2026.3\plugins`), then restart the IDE.
Agents Toolkit installs it the same way from its settings.

## Test

```sh
./gradlew test
```

- Unit tests: the JSON-RPC peer (framing, ids, requests both ways, errors, timeouts) and the link (attach, reconnect,
  refusal, `ide.open` reasons, focus, close answered before closing) over an in-memory connection with a stand-in
  backend; the channel's name (the contract's vector); the data folder per OS; the command check.
- Transport tests: the Unix socket transport against a server in the test's JVM (Windows 10 and later have such
  sockets too), and on Windows the named pipe transport against a throwaway pipe server in Windows PowerShell, which
  answers only after it read the client's line, so a client whose writes waited for its pending read would hang.
- Platform tests: the IDE's side in a headless IDE with a test project: its folders, opening, showing and closing tabs,
  several opens at once (each in its own tab, each answered once its own tab's process started, a terminal not ready
  yet, a process that does not start), with stand-ins for the terminal and for closing windows (the test project stays
  open); how a reworked tab is built, through stand-ins for the reworked terminal's classes (the platform the tests run
  on has none).

Checks of the project setup and of the built plugin:

```sh
./gradlew verifyPluginProjectConfiguration verifyPluginStructure
./gradlew verifyPlugin -PverifyIdes=C:/Users/user/AppData/Local/Programs/WebStorm
```

`verifyPlugin` runs the IntelliJ Plugin Verifier against IntelliJ IDEA Community 2024.3 (the platform it compiles
against), IntelliJ IDEA `verifyIdeaVersion` from `gradle.properties` (the newest release; its first run downloads about
1.8 GB into Gradle's cache, and `-PverifyIdeaVersion=` leaves it out), and the IDE folders given in `verifyIdes`
(comma-separated). It only reads those IDEs.

## Run in a sandbox IDE

```sh
AGENTS_TOOLKIT_DATA=/tmp/agents-toolkit ./gradlew runIde
```

This starts IntelliJ IDEA Community with the plugin, in a sandbox under `.intellijPlatform/`. The plugin connects to the
backend of the data folder it finds: without `AGENTS_TOOLKIT_DATA`, the tray's real one, as an `idea` helper beside any
installed IntelliJ IDEA. With a folder of its own and no backend there, it waits quietly. The IDE's log
(Help > Show Log) has the plugin's lines, prefixed `Agents Toolkit:`.

## Layout

| Package / file | Role |
|---|---|
| `rpc/JsonRpcPeer`, `LineDecoder`, `RpcErrors` | JSON-RPC 2.0, one message per line, requests both ways |
| `rpc/Endpoint`, `Connector` | the backend's channel: the pipe's name, the socket file |
| `rpc/PipeTransport` | Windows named pipe through overlapped I/O (AsynchronousFileChannel): reads and writes at once |
| `rpc/UnixSocketTransport` | Unix domain socket (SocketChannel) |
| `link/TrayLink` | the connection's life: attach, reconnect, notifications, `ide.open`, `ide.focus`, `ide.close` |
| `link/LaunchHost` | what the link needs from the IDE (a test's stand-in in the unit tests) |
| `IdeLaunchHost` | the IDE's side: folders, the agents' tabs, the UI thread |
| `TrayLinkService`, `LauncherStartup` | the application service that runs the link; started with the IDE's first window |
| `TerminalOpener`, `ReworkedTerminal`, `ClassicTerminal` | the two terminal APIs |
| `TabStart` | an opened tab and the wait for its process; how long `ide.open` waits |
| `ProjectWindows` | closes a project's window as File \| Close Project does |
| `TrayFolders`, `HostOs`, `TrayCommand` | the data folder, the IDE's code in the tray, what the tray may run |

What the IDE shows on the plugin's page (Settings > Plugins) is the description and change notes in
`src/main/resources/META-INF/plugin.xml`, written for the IDE's user, and `META-INF/pluginIcon.svg` beside it: the app's
icon (`assets/appicon.svg`) at 40x40. This README is for developers and is not shown there.
