"""The GTK application: the theme, the card window, the shell and the controller, all on one main loop.

The application id is the desktop entry's StartupWMClass; uniqueness is the app's own (instance/), not GApplication's.
A test build started with --ui-test-control also starts the e2e harness's engine (the `testengine` package, which a
release archive does not carry): it takes the dialogs and the platform actions before the controller builds its
actions, and watches the controller once it exists.
"""

from __future__ import annotations

import logging
from typing import TYPE_CHECKING

from gi.repository import Adw, Gio

from agents_toolkit.instance.protocol import InstanceMessage
from agents_toolkit.paths import AppPaths
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.startup import APPLICATION_ID, StartupOptions
from agents_toolkit.ui.card_window import CardWindow
from agents_toolkit.ui.controller import TrayController
from agents_toolkit.ui.shell import LinuxShell
from agents_toolkit.ui.theme import Theme

if TYPE_CHECKING:
    from agents_toolkit.instance.single_instance import SingleInstance
    from agents_toolkit.testengine.gtk.hosting import TestEngineHost

_log = logging.getLogger(__name__)

_ENGINE_PACKAGE = "agents_toolkit.testengine"


class TrayApplication(Adw.Application):
    def __init__(self, options: StartupOptions, paths: AppPaths, instance: SingleInstance | None) -> None:
        super().__init__(application_id=APPLICATION_ID, flags=Gio.ApplicationFlags.NON_UNIQUE)
        self._options = options
        self._paths = paths
        self._instance = instance
        self._controller: TrayController | None = None
        self.connect("activate", self._on_activate)

    def _on_activate(self, _application: Adw.Application) -> None:
        if self._controller is not None:
            return
        # The tray app has no window most of the time: it runs until it is told to exit.
        self.hold()
        shell = LinuxShell(CardWindow(self, "Agents"))
        theme = Theme(shell.read_theme())
        try:
            engine = self._start_test_engine(shell)
        except OSError:
            _log.exception("test engine: the control channel could not open; the app stops")
            self.quit()
            return
        if engine is None:
            controller = TrayController(self, shell, theme, self._options, self._paths)
        else:
            controller = TrayController(
                self, shell, theme, self._options, self._paths, dialogs=engine.dialogs, platform=engine.platform
            )
            engine.attach(controller)
        self._controller = controller
        spawn(self._start(controller), _log, "start")

    def _start_test_engine(self, shell: LinuxShell) -> TestEngineHost | None:
        """The engine when the app was started for a test and this build carries it; a socket it cannot take stops
        the app (a test build started for a test must not run undriven)."""
        if self._options.test_control is None:
            return None
        try:
            from agents_toolkit.testengine.gtk import hosting  # noqa: PLC0415
        except ModuleNotFoundError as error:
            if error.name is None or not error.name.startswith(_ENGINE_PACKAGE):
                raise
            _log.warning("--ui-test-control: this build has no test engine; it runs without one")
            return None
        return hosting.start(self, shell, self._options, self._paths)

    async def _start(self, controller: TrayController) -> None:
        if not await controller.start():
            self.quit()
            return
        if self._instance is not None:
            await self._instance.serve(self._on_instance_message)

    def _on_instance_message(self, message: InstanceMessage) -> None:
        if self._controller is None:
            return
        if message is InstanceMessage.EXIT:
            spawn(self._controller.exit(), _log, "exit")
        else:
            self._controller.show_card()

    def shutdown_instance(self) -> None:
        if self._instance is not None:
            self._instance.close()
            self._instance = None
