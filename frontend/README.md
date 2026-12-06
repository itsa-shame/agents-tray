# frontend

The clients, each talking to the backend through the protocol in `common/`:

- `maui/`: today's cross-platform MAUI client. `src/` holds the UI library, the test engine, the three heads
  (Windows, macOS, Linux) and `AgentsTray.App.props`, what the heads share; `tests/` their tests.
- The native clients, one per OS, come beside it (see `docs/native-clients/PLAN.md`).

`AgentsTray.Frontend.slnx` is the clients' solution: the MAUI client and the projects it builds on (`common/` without
its tests, Domain and Core, the CLI and the backend process that a Debug build copies beside the app, the e2e
sandbox). The backend's own solution is `backend/AgentsTray.Backend.slnx`.
