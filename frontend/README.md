# frontend

The clients, each talking to the backend through the protocol in `common/`:

- `windows/`: the Windows client, WinUI 3 without MAUI, published with NativeAOT. `src/AgentsTray.WinUI` (with its
  test engine under `TestEngine/`, compiled only with `-p:TestEngine=true`), `tests/AgentsTray.WinUI.Tests`.
- `maui/`: the MAUI client for macOS and Linux. `src/` holds the UI library, the test engine, the two heads and
  `AgentsTray.App.props`, what the heads share; `tests/` their tests.
- The native macOS and Linux clients come beside them (see `docs/native-clients/PLAN.md`).

`AgentsTray.Frontend.slnx` is the clients' solution: the Windows and MAUI clients and the projects they build on (`common/` without
its tests, Domain and Core, the CLI and the backend process that a Debug build copies beside the app, the e2e
sandbox). The backend's own solution is `backend/AgentsTray.Backend.slnx`.
