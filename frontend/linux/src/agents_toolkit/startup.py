"""What runs before GTK starts (UI/StartupOptions.cs, UI/Startup.cs).

Decides whether this process becomes the tray app, hands --show / --exit to a running one, and keeps the
single-instance lock. Plain Python: no gi, so it decides before GTK opens its display.
"""

from __future__ import annotations

import logging
import os
from collections.abc import Sequence
from dataclasses import dataclass
from pathlib import Path
from typing import TYPE_CHECKING

from agents_toolkit.instance.protocol import InstanceMessage
from agents_toolkit.paths import AppPaths

if TYPE_CHECKING:
    from agents_toolkit.instance.single_instance import SingleInstance

_log = logging.getLogger(__name__)

APPLICATION_ID = "app.agentstoolkit.tray"
"""The GTK application id: the Wayland app_id and X11 class the installer's desktop entry names (StartupWMClass)."""


@dataclass(frozen=True, slots=True)
class StartupOptions:
    """The tray app's command line.

    show_card: --show: open the card right away (a second start sends this to the running app).
    exit: --exit: tell the running app to quit (the installers use it).
    screenshot_folder: --screenshots <folder>: render the card with made-up data into PNGs and quit.
    icon_folder: --render-icons <folder>: write the tray icon's states as PNGs and quit.
    test_control: --ui-test-control <folder>: a test build driven by the e2e harness's engine.
    test_artifacts: --ui-test-artifacts-dir <folder>: the engine's journal and screenshots.
    test_native: --ui-test-native: the engine keeps the native tray menu, folder picker and dialogs (a person driving a
        test build by hand); otherwise the harness answers them.
    """

    show_card: bool = False
    exit: bool = False
    screenshot_folder: Path | None = None
    icon_folder: Path | None = None
    test_control: Path | None = None
    test_artifacts: Path | None = None
    test_native: bool = False

    @property
    def is_screenshot_run(self) -> bool:
        return self.screenshot_folder is not None

    @property
    def test_artifacts_dir(self) -> Path | None:
        """Where the engine writes, None without --ui-test-control: the folder given, else `<control>/artifacts`."""
        if self.test_control is None:
            return None
        return self.test_artifacts if self.test_artifacts is not None else self.test_control / "artifacts"

    @staticmethod
    def parse(args: Sequence[str]) -> StartupOptions:
        def value_after(name: str) -> Path | None:
            for index, arg in enumerate(args[:-1]):
                if arg == name and args[index + 1]:
                    return Path(os.path.abspath(args[index + 1]))
            return None

        return StartupOptions(
            show_card="--show" in args,
            exit="--exit" in args,
            screenshot_folder=value_after("--screenshots"),
            icon_folder=value_after("--render-icons"),
            test_control=value_after("--ui-test-control"),
            test_artifacts=value_after("--ui-test-artifacts-dir"),
            test_native="--ui-test-native" in args,
        )


def prepare(options: StartupOptions, paths: AppPaths) -> tuple[bool, SingleInstance | None]:
    """(go on, the instance lock): False when this process should quit at once, because another instance runs and was
    told what to do, or --exit found nothing running. A screenshot run takes no lock."""
    if options.is_screenshot_run:
        return True, None
    # Here, not at the top: flock and Unix sockets exist only on Linux, and parse is tested anywhere.
    from agents_toolkit.instance.single_instance import SingleInstance, signal  # noqa: PLC0415

    instance = SingleInstance.try_acquire(paths.instance_dir)
    if instance is None:
        message = InstanceMessage.EXIT if options.exit else InstanceMessage.SHOW
        signal(paths.instance_dir, message)
        _log.info("instance: another app runs, told it %s", message.value)
        return False, None
    if options.exit:
        # Nothing was running; nothing to stop.
        instance.close()
        return False, None
    return True, instance
