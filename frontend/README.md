# frontend

The clients, each talking to the backend through the protocol in `common/`:

- `windows/`: the Windows client, WinUI 3 without MAUI, published with NativeAOT. `src/AgentsTray.WinUI` (with its
  test engine under `TestEngine/`, compiled only with `-p:TestEngine=true`), `tests/AgentsTray.WinUI.Tests`.
- `macos/`: the macOS client, a Swift package (AppKit and SwiftUI): `Sources/` the protocol client, the presentation
  (texts, the card's and the settings' builders) and the app with its test engine (debug builds only); `Tests/` their
  tests; `codegen/` the C# tool that writes the Swift protocol models, texts and marks from the C# sources, and its
  tests; `scripts/` the bundle (`build-app.sh`), the icon and the code generation (`docs/native-clients/macos.md`).
- `linux/`: the Linux client, Python on GTK 4 + libadwaita through PyGObject: its code, tests, the C# generator of its
  protocol models and the text tables (`linux/README.md`, `docs/native-clients/linux.md`).
- `maui/`: the MAUI UI library, its test engine and their tests. No MAUI head is left (each OS has its native client,
  `docs/native-clients/PLAN.md`); the clients port its view models, and the Swift and Python generators read its texts
  and marks.

`AgentsTray.Frontend.slnx` is the clients' solution: the Windows client, the MAUI UI library and the projects they build on (`common/` without
its tests, Domain and Core, the CLI and the backend process that a Debug build copies beside the app, the e2e
sandbox), and the macOS client's code generator (the Swift package itself builds with `swift build`). The backend's
own solution is `backend/AgentsTray.Backend.slnx`.
