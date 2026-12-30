"""The test engine's switches (Services/Models/EngineOptions.cs), from the app's command line (startup.py)."""

from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path

from agents_toolkit.startup import StartupOptions


@dataclass(frozen=True, slots=True)
class EngineOptions:
    """control_dir: --ui-test-control: the folder whose socket the engine listens on and where it announces itself.
    artifacts_dir: --ui-test-artifacts-dir: the journal and screenshots; by default `<control>/artifacts`.
    native: --ui-test-native: keep the native tray menu, folder picker and dialogs (a person driving a test build by
        hand); otherwise the client answers them."""

    control_dir: Path
    artifacts_dir: Path
    native: bool

    @staticmethod
    def from_startup(options: StartupOptions) -> EngineOptions | None:
        """The engine's options, or None when the app was not started for a test (no control folder)."""
        artifacts = options.test_artifacts_dir
        if options.test_control is None or artifacts is None:
            return None
        return EngineOptions(options.test_control, artifacts, options.test_native)
