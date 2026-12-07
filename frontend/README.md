# frontend

The clients, each talking to the backend through the protocol in `common/`:

- `maui/`: the MAUI client for Windows and Linux. `src/` holds the UI library, the test engine, the two heads and
  `AgentsTray.App.props`, what the heads share; `tests/` their tests.
- `macos/`: the macOS client, a Swift package (AppKit and SwiftUI): `Sources/` the protocol client, the presentation
  (texts, the card's and the settings' builders) and the app with its test engine (debug builds only); `Tests/` their
  tests; `codegen/` the C# tool that writes the Swift protocol models, texts and marks from the C# sources, and its
  tests; `scripts/` the bundle (`build-app.sh`), the icon and the code generation (`docs/native-clients/macos.md`).
- The other native clients, one per OS, come beside them (see `docs/native-clients/PLAN.md`).

`AgentsTray.Frontend.slnx` is the clients' solution: the MAUI client and the projects it builds on (`common/` without
its tests, Domain and Core, the CLI and the backend process that a Debug build copies beside the app, the e2e
sandbox), and the macOS client's code generator (the Swift package itself builds with `swift build`). The backend's
own solution is `backend/AgentsTray.Backend.slnx`.
