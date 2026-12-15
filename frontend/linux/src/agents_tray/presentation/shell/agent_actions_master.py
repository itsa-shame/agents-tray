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
from agents_tray.protocol.models import AgentKind, SeedItem, SyncDirection, SyncReport
from agents_tray.protocol.rpc import BackendError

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
