"""Puts the engine into the app (TestEngineHosting.cs, EngineStarter.cs).

`start` runs while the application activates, before the controller exists: it opens the journal, binds the control
socket (an OSError stops the app: a test build started for a test must not run undriven), makes the shell's and the
dialogs' stand-ins — the shell's observer, the controller's dialogs and platform actions — and serves the socket on
the main loop. `TestEngineHost.attach` hands it the controller once it is built: the tray's handlers, the icon's
state, whether the first refresh is applied.
"""

from __future__ import annotations

import asyncio
import logging

from gi.repository import Gtk

from traika_client.design.tray_icon_state import TrayIconState
from traika_client.instance.protocol import InstanceMessage
from traika_client.instance.single_instance import signal
from traika_client.paths import AppPaths
from traika_client.presentation.tasks import spawn
from traika_client.protocol.models import HotkeyAction
from traika_client.startup import StartupOptions
from traika_client.testengine import commands_app, commands_shell, commands_ui
from traika_client.testengine.command_table import CommandTable
from traika_client.testengine.dialogs import EngineDialogs
from traika_client.testengine.engine import PROTOCOL_VERSION, Engine
from traika_client.testengine.gtk.driver import GtkDriver
from traika_client.testengine.gtk.recorder import InputRecorder
from traika_client.testengine.gtk.tree import GtkTree
from traika_client.testengine.journal import ActionJournal, JournalEntry, JournalOrigin
from traika_client.testengine.options import EngineOptions
from traika_client.testengine.server import ControlServer
from traika_client.testengine.shell import EngineShell
from traika_client.ui.controller import TrayController
from traika_client.ui.dialogs import AdwDialogs
from traika_client.ui.shell import LinuxShell

_log = logging.getLogger(__name__)


class _App:
    """The app as the commands see it (AppPort), the controller attached once it exists."""

    def __init__(self, paths: AppPaths) -> None:
        self._paths = paths
        self.controller: TrayController | None = None

    @property
    def started(self) -> bool:
        return self.controller is not None

    @property
    def loaded(self) -> bool:
        return self.controller is not None and self.controller.last is not None

    @property
    def version(self) -> str | None:
        return None

    def icon_state(self) -> TrayIconState | None:
        return self.controller.icon_state if self.controller is not None else None

    async def exit(self) -> bool:
        """Over the app's own instance channel, the way a second start with --exit does."""
        return await asyncio.to_thread(signal, self._paths.instance_dir, InstanceMessage.EXIT)


class _Tray:
    """The tray's and the shortcuts' handlers, raised as the panel and the desktop would (TrayPort)."""

    def __init__(self, shell: LinuxShell, controller: TrayController) -> None:
        self._shell = shell
        self._controller = controller

    def activate(self) -> None:
        self._shell.tray_activated.emit()

    def request_menu(self) -> None:
        self._shell.tray_menu_requested.emit()

    def press_hotkey(self, action: HotkeyAction) -> None:
        self._controller.on_hotkey(action)


class TestEngineHost:
    """What the application gets: the controller's dialogs and platform actions, and `attach` for the controller."""

    def __init__(self, engine: Engine[Gtk.Widget], shell: LinuxShell, app: _App) -> None:
        self._engine = engine
        self._shell = shell
        self._app = app

    @property
    def dialogs(self) -> EngineDialogs:
        return self._engine.dialogs

    @property
    def platform(self) -> EngineShell:
        return self._engine.shell

    def attach(self, controller: TrayController) -> None:
        self._app.controller = controller
        self._engine.shell.attach(_Tray(self._shell, controller))


def start(application: Gtk.Application, shell: LinuxShell, options: StartupOptions, paths: AppPaths) -> TestEngineHost:
    """Starts the engine for a test build run with --ui-test-control; raises OSError when the socket cannot open."""
    engine_options = EngineOptions.from_startup(options)
    if engine_options is None:
        raise ValueError("the test engine starts only with --ui-test-control")
    journal = ActionJournal(engine_options.artifacts_dir)
    engine_shell = EngineShell(shell, journal, engine_options.native)
    dialogs = EngineDialogs(AdwDialogs(), journal, engine_options.native)
    tree = GtkTree(application)
    app = _App(paths)
    engine = Engine(engine_options, journal, GtkDriver(tree), engine_shell, dialogs, app)
    commands = CommandTable()
    commands_app.register(commands, engine)
    commands_ui.register(commands, engine)
    commands_shell.register(commands, engine)
    server = ControlServer(engine_options.control_dir, commands, journal, PROTOCOL_VERSION)
    server.bind()
    shell.observer = engine_shell
    journal.append(
        JournalEntry(
            origin=JournalOrigin.APP,
            kind="shell",
            action="engine-started",
            args={"address": server.address, "native": engine_options.native},
        )
    )
    InputRecorder(application, tree, journal, lambda: engine.acting).start()

    async def serve() -> None:
        try:
            await server.serve()
        except OSError:
            _log.exception("test engine: the control channel could not open; the app stops")
            application.quit()

    def stop(_application: Gtk.Application) -> None:
        server.close()
        engine_shell.close()
        dialogs.close()
        journal.close()

    application.connect("shutdown", stop)
    spawn(serve(), _log, "test engine")
    return TestEngineHost(engine, shell, app)
