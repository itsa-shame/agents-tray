"""The agents page's master subscription (UI/Components/Settings/ViewModels/SettingsViewModel.Master.cs).

Each agent's master on the machine shown is marked in the table; the toolbar makes the selected subscription the master,
or syncs it with the master either way (Take from / Give to) in the form under the table, which lists what the ticked
items change before anything is written. A Claude token has no folder: it is never the master nor synced.
"""

from __future__ import annotations

import logging

from agents_tray.presentation.card.models import AccountRow
from agents_tray.presentation.settings.sync_editor import SyncEditor
from agents_tray.presentation.settings.vm_base import SettingsBase
from agents_tray.presentation.settings.vm_support import start
from agents_tray.protocol.models import SyncDirection

_log = logging.getLogger(__name__)


class MasterPart(SettingsBase):
    _sync_key: str | None
    _sync_direction: SyncDirection
    _subscriptions_error: str | None
    _sync: SyncEditor

    def _init_master(self) -> None:
        self._sync_key = None
        self._sync_direction = SyncDirection.FROM_MASTER
        self._subscriptions_error = None
        self._sync = SyncEditor(self._t, self._confirm_sync, self._cancel_sync)

    @property
    def can_make_master(self) -> bool:
        """The selected subscription can be the master and is not: it can become one or be synced with it."""
        tile = self._selected_tile
        return tile is not None and tile.can_be_master and not tile.is_master and self._sync_key is None

    @property
    def can_sync(self) -> bool:
        return self.can_make_master

    @property
    def show_sync_form(self) -> bool:
        return self._sync_key is not None

    @property
    def _syncing(self) -> bool:
        return self._sync_key is not None

    @property
    def sync(self) -> SyncEditor:
        """The sync with the master under the table."""
        return self._sync

    @property
    def subscriptions_error(self) -> str | None:
        """Why the last master change was refused; None otherwise."""
        return self._subscriptions_error

    @property
    def has_subscriptions_error(self) -> bool:
        return self._subscriptions_error is not None

    def make_master(self) -> None:
        """The toolbar's Make master."""
        tile = self._selected_tile
        if tile is not None and tile.can_be_master and not tile.is_master:
            start(self._make_master_async(tile), _log, "changing the master")

    def take_from_master(self) -> None:
        self._start_sync(SyncDirection.FROM_MASTER)

    def give_to_master(self) -> None:
        self._start_sync(SyncDirection.TO_MASTER)

    async def _make_master_async(self, tile: AccountRow) -> None:
        self._set_subscriptions_error(await self._actions.set_master(tile.machine_id, tile.id))

    def _start_sync(self, direction: SyncDirection) -> None:
        """Opens the sync of the selected subscription with its master and asks the backend what it would change."""
        tile = self._selected_tile
        if tile is None or not tile.can_be_master or tile.is_master:
            return
        self._stop_subscription_edits()
        self._set_subscriptions_error(None)
        self._sync_key = tile.key
        self._sync_direction = direction
        t = self._t
        master = self._actions.master_name(tile.machine_id, tile.agent)
        if direction == SyncDirection.FROM_MASTER:
            title = t.format_with(t.sync_title_from, master, tile.name)
            target, source = tile.name, master
        else:
            title = t.format_with(t.sync_title_to, tile.name, master)
            target, source = master, tile.name
        self._sync.open(t, title, t.format_with(t.sync_help, target, source))
        self._update_subscriptions()
        start(self._preview_sync_async(tile.key), _log, "comparing with the master")

    async def _preview_sync_async(self, key: str) -> None:
        tile = self._tile(key)
        if tile is None:
            return
        self._sync.busy = True
        try:
            answer = await self._actions.sync_preview(tile.machine_id, tile.id, self._sync_direction, None)
            # The form was closed or another sync opened meanwhile.
            if self._sync_key != key:
                return
            if answer.report is not None:
                self._sync.show(answer.report)
            else:
                self._sync.fail(answer.error or self._t.action_error)
        finally:
            self._sync.busy = False

    async def _confirm_sync(self) -> None:
        key = self._sync_key
        tile = self._tile(key) if key is not None else None
        if key is None or tile is None or not self._sync.can_apply:
            return
        self._sync.busy = True
        try:
            answer = await self._actions.sync(tile.machine_id, tile.id, self._sync_direction, self._sync.chosen)
            if self._sync_key != key:
                return
            if answer.report is not None:
                self._sync.finish(answer.report)
            else:
                self._sync.fail(answer.error or self._t.action_error)
        finally:
            self._sync.busy = False

    def _cancel_sync(self) -> None:
        if self._sync_key is None:
            return
        self._sync_key = None
        self._update_subscriptions()

    def _set_subscriptions_error(self, error: str | None) -> None:
        if self._set("subscriptions_error", error):
            self.changed("has_subscriptions_error")

    def _raise_master(self) -> None:
        self.changed("can_make_master", "can_sync", "show_sync_form")

    def _show_master_texts(self) -> None:
        """The language changed: an open sync closes (its title and lines are in the old language)."""
        self._cancel_sync()
