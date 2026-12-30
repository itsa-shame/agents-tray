"""The folder mappings as the backend last told them (docs/protocol/README.md, Folders): `folders.list` once connected
and again after a reconnect, replaced whole by each `folders.changed`.

A `folders.changed` that comes while a list is on its way is the newer state: that list's answer is dropped. A backend
that cannot list them (one without folder mappings, or gone) leaves the last ones, logged.
"""

from __future__ import annotations

import logging

from agents_toolkit.events import Signal
from agents_toolkit.presentation.tasks import spawn
from agents_toolkit.protocol.backend import RemoteBackend
from agents_toolkit.protocol.models import FoldersChange, FolderState
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


class FolderMappings:
    """Every mapping, read without a call; `changed` fires when they are replaced by different ones."""

    def __init__(self, backend: RemoteBackend) -> None:
        self._backend = backend
        self._folders: tuple[FolderState, ...] = ()
        self._changes = 0
        self.changed = Signal()
        backend.folders_changed.connect(self._on_change)
        backend.reconnected.connect(self.reload)

    @property
    def folders(self) -> tuple[FolderState, ...]:
        return self._folders

    def reload(self) -> None:
        """Lists the mappings again (the backend was connected again: its notifications in between are lost)."""
        spawn(self.load(), _log, "folders: list")

    async def load(self) -> None:
        """Lists the mappings; kept unless a `folders.changed` came meanwhile."""
        changes = self._changes
        try:
            listed = await self._backend.folders.list()
        except BackendError as error:
            _log.warning("folders: the mappings could not be listed: %s", error.message)
            return
        if changes == self._changes:
            self._replace(listed)

    def _on_change(self, change: FoldersChange) -> None:
        self._changes += 1
        self._replace(change.folders)

    def _replace(self, folders: tuple[FolderState, ...]) -> None:
        if folders != self._folders:
            self._folders = folders
            self.changed.emit()
