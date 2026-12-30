"""Each agent's master subscription (the Windows client's Common/Shell/AgentActions.cs, its master part): its name as
the forms show it, making a subscription the master, and the sync with it (a preview, then the mirror). Failures come
back as texts for the page to show.

The C# partial class is a base class here: MasterActions derives from FolderActions, AgentActions from it.
"""

from __future__ import annotations

import logging
from collections.abc import Mapping, Sequence
from dataclasses import dataclass

from agents_toolkit.domain import accounts
from agents_toolkit.presentation.shell.agent_actions_folders import FolderActions
from agents_toolkit.protocol.models import (
    Account,
    AgentKind,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    SeedItem,
    SyncDirection,
    SyncReport,
    ToolkitChangeInfo,
    ToolkitHistoryPageInfo,
    ToolkitInfo,
    ToolkitMergeResult,
    ToolkitPreviewInfo,
    ToolkitUndoResult,
    is_local_machine,
)
from agents_toolkit.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


@dataclass(frozen=True, slots=True)
class SyncAnswer:
    """A sync's or its preview's answer: the report, or the error text."""

    report: SyncReport | None
    error: str | None


class MasterActions(FolderActions):
    def master_name(self, machine_id: str | None, agent: AgentKind) -> str:
        """The agent's master on the machine (None = this computer), as the forms name it; "" when none is listed."""
        master = accounts.master_on(self._state.accounts, machine_id, agent)
        return self._texts.account_name(master) if master is not None else ""

    async def set_master(self, machine_id: str | None, account_id: str) -> str | None:
        """Makes the subscription its agent's master; the error text, or None when it is the master now."""
        try:
            result = await self._backend.subscriptions.set_master(machine_id, account_id)
        except BackendError as error:
            _log.exception("accounts: could not change the master")
            return f"{self._texts.action_error}: {error.message}"
        return None if result.error is None else self._texts.error_text(result.error)

    async def sync_preview(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem] | None
    ) -> SyncAnswer:
        """What a sync with the master would change (`items` None: every item of the agent)."""
        try:
            chosen = None if items is None else tuple(items)
            report = await self._backend.subscriptions.sync_preview(machine_id, account_id, direction, chosen)
        except BackendError as error:
            _log.exception("accounts: could not compare with the master")
            return SyncAnswer(None, f"{self._texts.action_error}: {error.message}")
        return SyncAnswer(report, None)

    async def sync(
        self, machine_id: str | None, account_id: str, direction: SyncDirection, items: Sequence[SeedItem]
    ) -> SyncAnswer:
        """Mirrors the chosen items between the subscription and the master."""
        try:
            report = await self._backend.subscriptions.sync(machine_id, account_id, direction, tuple(items))
        except BackendError as error:
            _log.exception("accounts: could not sync with the master")
            return SyncAnswer(None, f"{self._texts.action_error}: {error.message}")
        return SyncAnswer(report, None)

    async def set_shared_memory(self, machine_id: str | None, account_id: str, connected: bool) -> str | None:
        """A subscription's Connect to common memory; the error text, or None when it is as asked."""
        try:
            result = await self._backend.subscriptions.set_shared_memory(machine_id, account_id, connected)
        except BackendError as error:
            _log.exception("accounts: could not change a subscription's shared memory switch")
            return f"{self._texts.action_error}: {error.message}"
        return None if result.error is None else self._texts.error_text(result.error)

    def subscriptions_on(self, machine_id: str | None) -> tuple[Account, ...]:
        """The machine's subscriptions (None: this computer's), as the backend last published them."""
        wanted = None if is_local_machine(machine_id) else machine_id
        return tuple(account for account in self._state.accounts.accounts if account.machine_id == wanted)

    def toolkit_enabled(self) -> bool:
        """The shared toolkit is on here: a new subscription is offered its switch."""
        return self._state.config.shared_toolkit

    async def toolkit_info(self) -> ToolkitInfo:
        """The shared toolkit as the last pass left it; a refusal is the page's to word."""
        return await self._backend.toolkit.info()

    async def toolkit_preview(
        self, machine_id: str | None, joining: str | None, choices: Mapping[str, str] | None
    ) -> ToolkitPreviewInfo:
        """What a merge would do: the first one (no `joining`), or a subscription joining."""
        return await self._backend.toolkit.merge_preview(machine_id, joining, choices)

    async def enable_toolkit(self, choices: Mapping[str, str]) -> ToolkitMergeResult:
        """The first merge with the choices, then the setting."""
        return await self._backend.toolkit.enable(choices)

    async def disable_toolkit(self) -> ToolkitInfo:
        """The setting off; the folders keep what they hold."""
        return await self._backend.toolkit.disable()

    async def resolve_toolkit(self, choices: Mapping[str, str]) -> ToolkitInfo:
        """The open conflicts settled."""
        return await self._backend.toolkit.resolve(choices)

    async def set_shared_toolkit(
        self, machine_id: str | None, account_id: str, connected: bool, choices: Mapping[str, str] | None = None
    ) -> str | None:
        """A subscription connected (joining as a merge with the choices) or taken off; the refusal in words."""
        result = await self._backend.subscriptions.set_shared_toolkit(machine_id, account_id, connected, choices)
        return None if result.error is None else self._texts.error_text(result.error)

    async def toolkit_history(self, before: str | None, limit: int, key: str | None = None) -> ToolkitHistoryPageInfo:
        """A page of the toolkit's history, the newest change first; a refusal is the page's to word."""
        return await self._backend.toolkit.history(before, limit, key)

    async def toolkit_change(self, record_id: str) -> ToolkitChangeInfo:
        """One change with each entry's diff."""
        return await self._backend.toolkit.change(record_id)

    async def restore_toolkit(self, record_id: str, key: str) -> ToolkitInfo:
        """The entry's value after the change, back in every connected folder."""
        return await self._backend.toolkit.restore(record_id, key)

    async def undo_toolkit(self, record_id: str) -> ToolkitUndoResult:
        """The values before the change, back where nothing changed them since."""
        return await self._backend.toolkit.undo(record_id)

    async def clear_toolkit_history(self) -> ToolkitInfo:
        """The history forgotten; it starts again from the present set."""
        return await self._backend.toolkit.clear_history()

    async def memory_info(self) -> MemoryInfo:
        """The shared memory's store as it stands, with its data folder's size; a refusal is the page's to word."""
        return await self._backend.memory.info()

    async def set_memory_enabled(self, enabled: bool) -> MemoryInfo:
        """The setting saved and the store started or stopped."""
        return await self._backend.memory.set_enabled(enabled)

    async def clean_memory(self) -> MemoryInfo | None:
        """Asks whether everything in the shared memory may go, and removes it; None when the answer was no."""
        texts = self._texts
        if not await self._confirm(texts.memory_clean_title, texts.memory_clean_text, texts.memory_clean_accept):
            return None
        return await self._backend.memory.clear()

    async def memory_import_preview(self) -> tuple[MemoryImportGroup, ...]:
        """What the agents' own memory here holds, by project and type."""
        return await self._backend.memory.import_preview()

    async def import_memory(self, choices: Sequence[MemoryImportChoice]) -> MemoryImportResult:
        """The notes of the chosen groups written into the store."""
        return await self._backend.memory.import_notes(tuple(choices))
