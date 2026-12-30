# frontend

The clients, each talking to the backend through the protocol in `common/`:

- `windows/`: the Windows client, WinUI 3 without MAUI, published with NativeAOT. `src/AgentsToolkit.WinUI` (with its
  test engine under `TestEngine/`, compiled only with `-p:TestEngine=true`), `tests/AgentsToolkit.WinUI.Tests`.
- `macos/`: the macOS client, a Swift package (AppKit and SwiftUI): `Sources/` the protocol client, the presentation
  (texts, the card's and the settings' builders) and the app with its test engine (debug builds only); `Tests/` their
  tests and their fixtures; `scripts/` the bundle (`build-app.sh`) and the icon (`docs/native-clients/macos.md`).
- `linux/`: the Linux client, Python on GTK 4 + libadwaita through PyGObject: its code and tests (`linux/README.md`,
  `docs/native-clients/linux.md`).
- `maui/`: the MAUI UI library, its test engine and their tests. No MAUI head is left (each OS has its native client,
  `docs/native-clients/PLAN.md`); the clients port its view models, texts and marks.

Each client implements the backend's protocol by hand from `docs/protocol`; nothing is generated.

`AgentsToolkit.Frontend.slnx` is the clients' solution: the Windows client, the MAUI UI library and the projects they build on (`common/` without
its tests, Domain and Core, the CLI and the backend process that a Debug build copies beside the app, the e2e
sandbox); the Swift package builds with `swift build`, the Linux client needs no build. The backend's
own solution is `backend/AgentsToolkit.Backend.slnx`.
