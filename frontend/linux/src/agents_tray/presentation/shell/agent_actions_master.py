"""Each agent's master subscription (the Windows client's Common/Shell/AgentActions.cs, its master part): its name as
the forms show it, making a subscription the master, and the sync with it (a preview, then the mirror). Failures come
back as texts for the page to show.

The C# partial class is a base class here: MasterActions derives from FolderActions, AgentActions from it.
"""

from __future__ import annotations

import logging
from collections.abc import Sequence
from dataclasses import dataclass

from agents_tray.domain import accounts
from agents_tray.presentation.shell.agent_actions_folders import FolderActions
from agents_tray.protocol.models import (
    Account,
    AgentKind,
    MemoryImportChoice,
    MemoryImportGroup,
    MemoryImportResult,
    MemoryInfo,
    SeedItem,
    SyncDirection,
    SyncReport,
    TransferKind,
    TransferReport,
    is_local_machine,
)
from agents_tray.protocol.rpc import BackendError

_log = logging.getLogger(__name__)


@dataclass(frozen=True, slots=True)
class SyncAnswer:
    """A sync's or its preview's answer: the report, or the error text."""

    report: SyncReport | None
    error: str | None


@dataclass(frozen=True, slots=True)
class TransferAnswer:
    """A copy between agents or its preview: the report, or the error text."""

    report: TransferReport | None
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

    async def transfer_preview(
        self,
        machine_id: str | None,
        account_id: str | None,
        agent: AgentKind,
        sources: Sequence[str],
        kinds: Sequence[TransferKind],
    ) -> TransferAnswer:
        """What a copy from the sources would write into the subscription, or into a new folder of `agent` when
        `account_id` is None; nothing is written."""
        try:
            report = await self._backend.subscriptions.transfer_preview(
                machine_id, account_id, agent, tuple(sources), tuple(kinds)
            )
        except BackendError as error:
            _log.exception("accounts: could not compare with another agent's subscription")
            return TransferAnswer(None, f"{self._texts.action_error}: {error.message}")
        return TransferAnswer(report, None)

    async def transfer(
        self, machine_id: str | None, account_id: str, sources: Sequence[str], kinds: Sequence[TransferKind]
    ) -> TransferAnswer:
        """Copies the kinds from the sources into the subscription: added and replaced, never removed."""
        try:
            report = await self._backend.subscriptions.transfer(machine_id, account_id, tuple(sources), tuple(kinds))
        except BackendError as error:
            _log.exception("accounts: could not copy from another agent's subscription")
            return TransferAnswer(None, f"{self._texts.action_error}: {error.message}")
        return TransferAnswer(report, None)

    def subscriptions_on(self, machine_id: str | None) -> tuple[Account, ...]:
        """The machine's subscriptions (None: this computer's), as the backend last published them."""
        wanted = None if is_local_machine(machine_id) else machine_id
        return tuple(account for account in self._state.accounts.accounts if account.machine_id == wanted)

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
