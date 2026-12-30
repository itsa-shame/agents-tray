"""What the folder screens ask of the shell (the Windows client's Components/Folders/ViewModels/IFoldersActions.cs; the
shell's AgentActions over the backend's `folders.*`). A failure is told by the shell in a dialog, except where a method
returns the error text for the screen to show. Main loop.

C#'s UnmapAsync, SetIgnoresAsync, ResolveAsync and ExchangeAsync are `unmap_folder`, `set_folder_ignores`,
`resolve_folder` and `exchange_folder` here (one class implements the settings' actions too).
"""

from __future__ import annotations

from collections.abc import Sequence
from typing import Protocol

from agents_toolkit.protocol.models import FolderResolution, FolderState


class FoldersActions(Protocol):
    async def map_folder(self, machine_id: str) -> None:
        """Picks a local folder, reviews it in the review window and maps it to the server."""
        ...

    async def unmap_folder(self, folder: FolderState) -> None:
        """After a question (keep the copy or delete it), ends the mapping."""
        ...

    async def set_folder_ignores(self, folder: FolderState, ignores: Sequence[str]) -> str | None:
        """The mapping's own patterns replaced; the error text, or None when they were saved."""
        ...

    async def resolve_folder(self, folder: FolderState, resolution: FolderResolution) -> None: ...

    async def exchange_folder(self, folder: FolderState) -> None:
        """The files flushed and the history exchanged now."""
        ...

    def open_folder(self, folder: str | None) -> None:
        """A local folder in the file manager."""
        ...
