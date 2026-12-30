"""The app's own folders on Linux (backend/src/AgentsToolkit.Core/Paths/AppPaths.cs).

$XDG_DATA_HOME/AgentsToolkit (an absolute XDG_DATA_HOME only), else ~/.local/share/AgentsToolkit. The client reads
only the folders it uses itself: the instance lock and channel, the logs, the backend's channel.
"""

from __future__ import annotations

import os
import posixpath
from dataclasses import dataclass
from pathlib import Path

FOLDER_NAME = "AgentsToolkit"
OLD_FOLDER_NAME = "AgentsTray"
"""The folder's name until 0.13.0: one an older version made is used further (AppPaths.In says why)."""


@dataclass(frozen=True, slots=True)
class AppPaths:
    data_dir: Path

    @property
    def log_dir(self) -> Path:
        return self.data_dir / "logs"

    @property
    def instance_dir(self) -> Path:
        """The single-instance lock and the socket a second start talks to the running app through."""
        return self.data_dir / "instance"

    @property
    def backend_dir(self) -> Path:
        """The backend's lock and channel (BackendProtocol.InstanceFolder)."""
        return self.data_dir / "backend"

    @property
    def bin_dir(self) -> Path:
        return self.data_dir / "bin"

    @staticmethod
    def for_home(home: Path, xdg_data_home: str | None) -> AppPaths:
        base = (
            Path(xdg_data_home) if xdg_data_home and xdg_data_home.strip() and posixpath.isabs(xdg_data_home) else None
        )
        place = base or home / ".local" / "share"
        folder, old = place / FOLDER_NAME, place / OLD_FOLDER_NAME
        return AppPaths(old if not folder.is_dir() and old.is_dir() else folder)

    @staticmethod
    def default() -> AppPaths:
        return AppPaths.for_home(Path.home(), os.environ.get("XDG_DATA_HOME"))
