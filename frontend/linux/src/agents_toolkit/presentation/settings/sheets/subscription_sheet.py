"""A subscription's sheet (docs/settings-sheets/PLAN.md; the Windows client's
Components/Settings/ViewModels/Sheets/SubscriptionSheetViewModel.cs), opened by ✎ or a double click on its row: its
name and, for one of this computer, its browser profile and its switch of the common memory. Save renames it and sets
the switch at once; the profile is drafted like the rest of the page, and Cancel takes back a profile picked here."""

from __future__ import annotations

import logging
from collections.abc import Awaitable, Callable

from agents_toolkit.domain import agents
from agents_toolkit.presentation.card.models import AccountRow
from agents_toolkit.presentation.settings.vm_support import start
from agents_toolkit.presentation.sheets.sheet_view_model import SheetViewModel
from agents_toolkit.presentation.texts import Texts

_log = logging.getLogger(__name__)

Save = Callable[[str | None, bool | None], Awaitable[str | None]]


class SubscriptionSheet(SheetViewModel):
    def __init__(
        self,
        tile: AccountRow,
        texts: Texts,
        save: Save,
        cancel: Callable[[], None],
        memory_help: Callable[[bool], str],
    ) -> None:
        """`save` saves a new name and a new switch (None: unchanged) and answers the refusal in words, or None;
        `cancel` takes back the browser profile picked in the sheet; `memory_help` words the switch as ticked."""
        super().__init__(texts)
        self._tile = tile
        self._name = tile.name
        self._connect_memory = tile.shared_memory
        self._save = save
        self._cancel = cancel
        self._memory_help = memory_help
        self._error: str | None = None
        self._saving = False
        self._saved = False

    @property
    def tile(self) -> AccountRow:
        return self._tile

    @property
    def name(self) -> str:
        """The name as typed."""
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        if value != self._name:
            self._name = value
            self.changed("name")
            self.raise_frame()

    @property
    def can_rename(self) -> bool:
        """The agent has subscriptions of its own: the name can change."""
        return agents.has_subscriptions(self._tile.agent)

    @property
    def is_local(self) -> bool:
        """This computer's subscription: a browser runs where the user sits, and the common memory is here."""
        return self._tile.machine_id is None

    @property
    def connect_memory(self) -> bool:
        return self._connect_memory

    @property
    def memory_help(self) -> str:
        return self._memory_help(self._connect_memory)

    @property
    def error(self) -> str | None:
        """Why the rename or the switch was refused; None otherwise."""
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None

    @property
    def id(self) -> str:
        return "subscription"

    @property
    def title(self) -> str:
        return self.t.format_with(
            self.t.subscription_sheet_title, self._tile.name, agents.display_name(self._tile.agent)
        )

    @property
    def primary_text(self) -> str | None:
        return self.t.save_button

    @property
    def primary_id(self) -> str:
        return "subscription-save"

    @property
    def can_primary(self) -> bool:
        return not self._saving and (not self.can_rename or len(self._name.strip()) > 0)

    def toggle_memory(self) -> None:
        self._connect_memory = not self._connect_memory
        self.changed("connect_memory", "memory_help")

    def _primary(self) -> None:
        start(self.save(), _log, "saving a subscription")

    def _on_closing(self) -> None:
        if not self._saved:
            self._cancel()

    async def save(self) -> None:
        """What changed is saved; a refusal keeps the sheet open with the reason."""
        name = self._name.strip()
        new_name = name if self.can_rename and name != self._tile.name else None
        memory = self._connect_memory if self.is_local and self._connect_memory != self._tile.shared_memory else None
        self._saving = True
        self._set_error(None)
        self.raise_frame()
        try:
            self._set_error(await self._save(new_name, memory))
        finally:
            self._saving = False
            self.raise_frame()
        if self._error is not None:
            return
        self._saved = True
        self.close()

    def _set_error(self, error: str | None) -> None:
        if error != self._error:
            self._error = error
            self.changed("error", "has_error")
