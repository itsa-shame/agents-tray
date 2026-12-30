"""What the memory browser asks of the shell (docs/memory-browser/PLAN.md; the Windows client's
Components/Memory/ViewModels/IMemoryBrowserActions.cs): the calls over the backend's `memory.*`, which raise the
backend's `BackendError` for the window to word. Implemented by presentation.shell.agent_actions.AgentActions."""

from __future__ import annotations

from typing import Protocol

from agents_toolkit.protocol.models import (
    MemoryDiffLine,
    MemoryPageInfo,
    MemoryPageText,
    MemorySaveOutcome,
    MemoryWriter,
)


class MemoryBrowserActions(Protocol):
    async def memory_pages(self, query: str) -> tuple[MemoryPageInfo, ...]:
        """The pages that match the query, every page for an empty one (memory.pages)."""
        ...

    async def memory_page(self, page: MemoryPageInfo) -> MemoryPageText:
        """A page's text and versions (memory.page)."""
        ...

    async def memory_page_diff(self, page: MemoryPageInfo, version_id: str) -> tuple[MemoryDiffLine, ...]:
        """What a version changed (memory.pageDiff)."""
        ...

    async def save_memory_page(self, page: MemoryPageInfo, version_id: str, body: str) -> MemorySaveOutcome:
        """The page's edited text over the version it was made from (memory.savePage)."""
        ...

    async def drop_memory_edit(self) -> bool:
        """Asks whether an edit that was not saved may be dropped."""
        ...

    def memory_writer_name(self, writer: MemoryWriter) -> str:
        """Who wrote it, with the subscription's and the server's names as they are now."""
        ...
