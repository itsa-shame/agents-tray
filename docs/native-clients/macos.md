# Stage 3 — the macOS client (Swift)

The Mac Catalyst head reached AppKit through `objc_msgSend` to get a menu-bar icon, a borderless card and windows of
its own. Stage 3 replaced it with a client written for macOS: Swift, AppKit for the menu-bar icon, the menus and the
windows, SwiftUI for what is drawn inside them. It talks to the backend over the protocol of stage 1.2 like every other
client. The Catalyst head is removed (`frontend/maui/src/AgentsToolkit.App.Mac`, its CI jobs and its traps).

## Decided

- **Swift, AppKit + SwiftUI** in `frontend/macos`, a Swift package (`Package.swift`): built and tested with `swift build`
  and `swift test` on a Mac (Xcode's toolchain), no Xcode project. The app bundle is put together by a script (the
  executable, `Info.plist`, the icon, the backend and the CLI in `Contents/Helpers`), as today's `package-macos.sh` does.
- macOS 14 or later (the Catalyst head's floor), Apple silicon, as today's release. Swift 6 language mode: the UI on
  the main actor, view models `@Observable`, models immutable value types.
- **The protocol's models** follow `docs/protocol` (names, enums as strings, nulls left out, computed properties
  skipped, Domain's collections in their wire shapes, closed hierarchies with a `"kind"`, the API's methods with their
  parameter names). They were first generated from the C# types by a C# tool; since the merge of the three clients
  (2026-12) they are kept by hand. The protocol's samples (`docs/protocol/samples.md`) are fixtures the Swift tests
  decode and write back, so both ends read each other's JSON.
- The client's own JSON-RPC: a Unix socket in `<data>/backend/backend.sock`, one message per line, the `hello` first; the
  backend started from `Contents/Helpers/agents-toolkit-backend --cli <data>/bin/agents-toolkit-cli` when the socket does not
  answer; a backend of another protocol or build told to exit and started again; the connection made again when it is
  lost (`common/AgentsToolkit.Client`'s rules).
- The view models, the card's rows, formatting and texts are written again in Swift from `frontend/maui/src/AgentsToolkit.UI`
  (the MAUI client stays as it is for Linux until stage 2 ends). Texts: English and Russian, picked by the app's language
  setting, not the system's; `Texts.swift` holds them by the keys of `Strings.resx` / `Strings.ru.resx`, kept in step
  by hand.
- The end-to-end suite keeps its protocol: a test build of the Swift app carries an engine with the same JSON-RPC methods,
  window names and AutomationIds (accessibility identifiers here), so the specs run against it unchanged.

## Layout

```
frontend/macos/
  Package.swift
  Sources/
    AgentsToolkitProtocol/     the protocol: Models/, Api/ (method names, typed API), the JSON-RPC connection, the
                            Unix socket, the connector (start, hello, restart, reconnect), the state mirror
    AgentsToolkitPresentation/ view models, rows, formatting, texts, the drawing math (palette, rings, marks): no AppKit
    AgentsToolkitApp/          AppKit + SwiftUI: the app delegate, the status item, menus, the card panel, the history and
                            settings windows, the helper's setup, Automation consent, terminal focus, shortcuts
    agents-toolkit/            the executable (main.swift)
  Tests/                    one test target per library; Fixtures/ (the JSON the C# samples write)
  scripts/                  build the bundle (app + helpers), run it from a build
```

## Steps

| Step | What | State |
|---|---|---|
| M0 | The package, the generated protocol and its fixtures, the JSON-RPC client and connector, the status item connected to the backend (sessions scanned on a timer), the bundle script; tests green on the Mac | done |
| M1 | The card: a borderless panel under the status item, sessions, subscription tiles with their limit rings, recent sessions, the actions; the menu-bar icon drawn from the sessions; texts in both languages. Then memory against the Catalyst head | done; clicks and placement by hand still to check (Open) |
| M2 | The card's menus, the session tips, the history window, dialogs, the folder picker | done (menus native, from the shared menu model) |
| M3 | The settings window | done: the tree, the search, the breadcrumbs, OK / Cancel / Apply over one draft, every page |
| M4 | macOS integration: the CLI and status lines installed from the bundle, Automation consent, terminal focus, single instance with `--show` / `--exit`, theme and accent | done; global shortcuts left out, as in the Catalyst head (Open) |
| M5 | The test engine in Swift; the e2e suite green on the Mac | done: 43 passed, 3 skipped by the specs themselves (no global shortcuts on macOS; two Windows-only cases) |
| M6 | Package, install and CI build the Swift app; the Catalyst head and its CI jobs removed; README, AGENTS.md | done; CI not run yet; the wiki not updated |

## Memory after M1

Each app alone on the same Mac (Apple silicon, macOS 26), a home of its own without agents, 25 s after the start:

| Process | phys_footprint | RSS |
|---|---|---|
| Catalyst client, idle / with the card (`--show`) | 101 / 99 MB | 210 / 208 MB |
| Swift client, idle / with the card (`--show`) | 17 / 18 MB | 55 / 56 MB |
| Swift client after drawing three full demo cards (`--screenshots`) | 45 MB | 88 MB |
| The backend (the same process for both) | 78–83 MB | 110–114 MB |

## The end-to-end suite on the Swift client

The harness builds the test app with `frontend/macos/scripts/build-app.sh` (`AGENTS_TOOLKIT_TEST_BUILD=1`: debug, the test
engine compiled in, no helpers in the bundle) and the test CLI and backend as before. Run on the Mac in its logged-in
session: 43 passed, 3 skipped (SET-42: no global shortcuts; VER-38 with WinGet and VER-21: Windows only), 5.7 minutes.
What the Swift engine had to match in the MAUI engine's behaviour:

- The card is listed as a window for the app's life, hidden or not, and its controls count as shown by their own views:
  specs click the card's controls after a settings window hid it.
- A window opened again is a new instance: controls of one closed before (SwiftUI may keep them registered for a moment)
  are not its own.
- Texts of buttons (`text`), tooltips (`tooltip`), every key of a row's `model` the specs read (`Row.HasPercent`, …), and
  a select's options re-registered when they change.
- Only opening the history or the settings hides the card; a launch from it does not (a terminal taking the focus does).

## Package

`scripts/package-macos.sh` (through `publish-macos.sh` and `build-app.sh`) built the release archive on the Mac: only
`Agents Toolkit.app` inside, 176 MB (the backend and the CLI, self-contained single files, are 85 MB each), a sealed ad-hoc
signature; started with a scratch home it ran the backend from the bundle with its own build string, installed the CLI
into the data folder, set the status line and quit on `--exit` (59 MB RSS for the app).

`build-app.sh` also builds the JetBrains plugin (launch methods, `docs/protocol/ide-helpers.md`) with the first JDK 21+
it finds (`JAVAC`, `JAVA_HOME`, a JetBrains IDE's own `jbr` in `/Applications` or `~/Applications`, `/Library/Java`) and
puts the jar into `Contents/Resources/helpers`, which the bundle's signature seals; the backend looks for it there.
Without a JDK the bundle is built without it (a JetBrains IDE then cannot get the plugin from that build).

## Open

- A pass through `docs/testing/macos/` by hand: the e2e engine calls the controls' actions, so real clicks, the card's
  place under the icon on each screen and Spaces were not checked; nor the open issues of `docs/testing/KNOWN-ISSUES.md`'s
  macOS section, found on the Catalyst head.
- Global shortcuts (Carbon hot keys) and their recorder: none, as in the Catalyst head; the settings tree leaves the page
  out on macOS.
- CI's macOS chain and the e2e workflow's mac job have not run on GitHub yet; the wiki still describes the Catalyst app.
- The texts and the marks' paths are copies of `frontend/maui/src/AgentsToolkit.UI`'s, kept in step by hand.

## Found on the way

- The backend cannot listen when `<home>/Library/Application Support/AgentsToolkit/backend/backend.sock` is longer than
  104 bytes (macOS's limit for a Unix socket path): it ends with ArgumentOutOfRangeException, so every client fails to
  start. A long home (a test run's) hits it; a socket folder under a short path (`$TMPDIR`) would not.
- A Catalyst app refuses a second instance of its bundle id, so the Swift app and the installed Catalyst one cannot run
  side by side (same id `app.agentstoolkit.tray`, on purpose: the Swift app replaces it).
