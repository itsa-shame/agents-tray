"""What the Memory page asks of the shell (the Windows client's Components/Memory/ViewModels/IMemoryActions.cs): the
calls over the backend's `memory.*`, which raise the backend's `BackendError` for the page to word. Implemented by
presentation.shell.agent_actions.AgentActions; called on the main loop."""

from __future__ import annotations

from collections.abc import Sequence
from typing import Protocol

from agents_toolkit.protocol.models import MemoryImportChoice, MemoryImportGroup, MemoryImportResult, MemoryInfo


class MemoryActions(Protocol):
    async def memory_info(self) -> MemoryInfo:
        """The shared memory's store as it stands, with its data folder's size (memory.info)."""
        ...

    async def set_memory_enabled(self, enabled: bool) -> MemoryInfo:
        """The setting saved and the store started or stopped (memory.setEnabled)."""
        ...

    async def clean_memory(self) -> MemoryInfo | None:
        """Asks whether everything in the shared memory may go, and removes it (memory.clear); None when the
        answer was no."""
        ...

    def open_memory_browser(self) -> None:
        """Opens the memory browser in its window, or brings it forward (docs/memory-browser/PLAN.md)."""
        ...

    async def memory_import_preview(self) -> tuple[MemoryImportGroup, ...]:
        """What the agents' own memory here holds, by project and type (memory.importPreview)."""
        ...

    async def import_memory(self, choices: Sequence[MemoryImportChoice]) -> MemoryImportResult:
        """The notes of the chosen groups written into the store (memory.import)."""
        ...
