"""The memory browser's part of the shell's actions (docs/memory-browser/PLAN.md; the Windows client's
Common/Shell/AgentActions.Memory.cs): the pages over the backend's `memory.*` and the names of who wrote them. A refusal
goes back to the window, which words it."""

from __future__ import annotations

from collections.abc import Callable

from agents_toolkit.presentation.memory.browser_words import writer_name
from agents_toolkit.presentation.shell.agent_actions_master import MasterActions
from agents_toolkit.protocol.models import (
    MemoryDiffLine,
    MemoryPageInfo,
    MemoryPageText,
    MemorySaveOutcome,
    MemoryWriter,
)


def _no_window() -> None:
    """Before the shell sets the window's opener there is none to open."""


class MemoryPageActions(MasterActions):
    open_memory_browser_window: Callable[[], None] = staticmethod(_no_window)
    """Opens the memory browser's window (the shell sets it)."""

    def open_memory_browser(self) -> None:
        self.open_memory_browser_window()

    async def memory_pages(self, query: str) -> tuple[MemoryPageInfo, ...]:
        return await self._backend.memory.pages(query)

    async def memory_page(self, page: MemoryPageInfo) -> MemoryPageText:
        return await self._backend.memory.page(page.workspace, page.project, page.path)

    async def memory_page_diff(self, page: MemoryPageInfo, version_id: str) -> tuple[MemoryDiffLine, ...]:
        return await self._backend.memory.page_diff(page.workspace, page.project, page.path, version_id)

    async def save_memory_page(self, page: MemoryPageInfo, version_id: str, body: str) -> MemorySaveOutcome:
        return await self._backend.memory.save_page(page.workspace, page.project, page.path, version_id, body)

    async def drop_memory_edit(self) -> bool:
        texts = self._texts
        return await self._confirm(texts.memory_drop_title, texts.memory_drop_text, texts.memory_drop_accept)

    def memory_writer_name(self, writer: MemoryWriter) -> str:
        texts = self._texts

        def account(account_id: str) -> str | None:
            accounts = self._state.accounts.accounts
            found = next((item for item in accounts if item.machine_id is None and item.id == account_id), None)
            return texts.account_name(found) if found is not None else None

        return writer_name(texts, writer, account, self.name_of_machine)
