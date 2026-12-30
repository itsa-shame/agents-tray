# Agents Toolkit — the Linux client

Python on GTK 4 and libadwaita through PyGObject; the plan is `docs/native-clients/linux.md`. The client talks to the
backend (`agents-toolkit-backend`, C#) over JSON-RPC on a Unix socket and shows what it sends: the tray icon and its menu
(StatusNotifierItem + DBusMenu), the card, the history and settings windows. It replaces the MAUI head
`frontend/maui/src/AgentsToolkit.App.Linux` and copies its behaviour from the MAUI client (`frontend/maui/src/AgentsToolkit.UI`).

## Running and checking

```
python -m venv .venv && .venv/bin/pip install pytest pyright ruff && .venv/bin/pip install --no-deps pygobject-stubs
.venv/bin/python -m pytest              # unit tests (pure modules run on any OS; GTK and D-Bus ones skip without gi)
.venv/bin/python -m pyright             # strict
.venv/bin/python -m ruff check && .venv/bin/python -m ruff format --check
PYTHONPATH=src python3 -m agents_toolkit   # the client, with the system's PyGObject (needs agents-toolkit-backend: see below)
```

At run time the client needs only the distribution's packages: Python ≥ 3.12, PyGObject ≥ 3.50, GTK ≥ 4.14,
libadwaita ≥ 1.5, pycairo (Ubuntu: `python3-gi python3-gi-cairo gir1.2-gtk-4.0 gir1.2-adw-1`).

## Layout (`src/agents_toolkit`)

| Package | What | Imports gi |
|---|---|---|
| `protocol/` | `models/` (one module per area: enums, accounts, launch, installs, sessions, machines, config; every type importable from `protocol.models`) and `api.py`: the types and methods of `docs/protocol`, kept in step with the C# types, `_wire.py` (their JSON), `rpc.py` (JSON-RPC 2.0, a line per message), `connector.py` (start the backend, hello, retire one of another build), `backend.py` (the API's areas, the state mirror, the notifications) | no |
| `domain/` | the C# Domain's rules over the protocol's models (AgentKinds, AccountsState, TileLooks, HistoryFolders, launch configurations, hotkeys, versions…) | no |
| `presentation/` | what the MAUI client's `AgentsToolkit.UI` computes without drawing: texts (en, ru), formatting, view models of the card, the history, the settings, the menus, the tips | no |
| `design/` | colours, tints, ring arcs, agent marks and icons as paths, the tray icon's pixels | no |
| `ui/` | GTK widgets and windows: the card, the history, the settings, the menu layer, the tips | yes |
| `tray/` | StatusNotifierItem + DBusMenu over `Gio.DBus` | yes |
| `platform/` | the card's place (X11 on GNOME, layer-shell on wlroots), the panel's colour, theme, focusing a terminal | partly |
| `instance/` | one client per user and data folder: `<data>/instance/app.lock`, `app.sock`, the words `show` / `exit` | no |
| `testengine/` | the e2e harness's engine (protocol 1), only with `--ui-test-control` | yes |

`app.py` wires them; `__main__.py` starts it. Tests mirror the packages under `tests/`.

## Conventions

- **Port, don't redesign.** Each Python module names the C# file it comes from in its docstring
  (`"""… (UI/Common/Text/Formatting.cs)."""`) and keeps its behaviour, its numbers and its tests' cases. Where C#
  needed a workaround for MAUI or its GTK backend (the code comments in `frontend/maui/src/AgentsToolkit.UI` say
  which), Python does without it.
- **Names:** Python's spelling of the C# ones: `TileLooks.For(id)` → `tile_looks.look_for(tiles, id)`,
  `AccountsState.DefaultFor(agent)` → `accounts.default_for(state, agent)`, enum members in UPPER_SNAKE
  (`AgentKind.CLAUDE`). Modules in snake_case, one subject each, 200–400 lines, 800 at most.
- **Immutable data.** The protocol's models are frozen dataclasses with tuples and read-only mappings; a change is a new
  value (`dataclasses.replace`, a new tuple or dict). Domain functions take a value and return a new one. View models
  hold state and replace it whole.
- **Types:** `from __future__ import annotations`, full annotations, pyright strict with no errors; PEP 695 generics.
- **No gi below `ui/`, `tray/`, `platform/`, `app.py`:** `protocol/`, `domain/`, `presentation/`, `design/` and
  `instance/` stay plain Python, so their tests run anywhere.
- **Asynchrony:** asyncio on GLib's main loop (PyGObject's `GLibEventLoopPolicy`); everything runs on the main thread.
  A view model starts work with `presentation.tasks.spawn(coroutine, logger, what)`, which logs a failure instead of
  losing it. No threads, except where a library blocks.
- **View models:** `presentation.observable.Observable` (`changed(name)` callbacks) and `Event[T]` replace
  INotifyPropertyChanged and C# events; commands are plain methods. A view model never imports gi.
- **Texts:** `presentation.texts.texts_for(language)` gives the `Texts` of a language (C#'s `state.Texts`); the strings
  are the tables in `presentation/strings_en.py` / `strings_ru.py`, by the keys of the MAUI UI's `Strings.resx` /
  `Strings.ru.resx`.
- **The protocol:** `protocol/models/`, `api.py` and `tests/fixtures/protocol.json` follow `docs/protocol`; a change
  there is made here in the same change.
- **Errors:** a backend call that fails raises `protocol.rpc.BackendError` (its `code` is C#'s `BackendErrorCode`);
  the caller logs it with `logging` and tells the user where the C# client did.
- **Logging:** `logging`, one logger per module (`logging.getLogger(__name__)`); the file and its format are set in
  `logs.py` (`<data>/logs/app-YYYYMMDD.log`, as the MAUI client's Serilog file).
